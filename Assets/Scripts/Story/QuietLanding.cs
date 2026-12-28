using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DeadEarth.App;
using DeadEarth.Characters;
using DeadEarth.Combat;
using DeadEarth.Input;
using DeadEarth.Settings;
using DeadEarth.UI;
using DeadEarth.World;
using DeadEarth.Survival;
using static DeadEarth.UI.FieldUI;

namespace DeadEarth.Story
{
    public sealed class QuietLanding : MonoBehaviour, IInteractable, IActorEmbodimentCue
    {
        [SerializeField] TextAsset layout, communications;
        [SerializeField] FieldActor ajax, sentry, warden;
        [SerializeField] EchoTraceDefinition coastal, perimeter;
        enum Page { Loading, Play, Pause, Settings, Journal, Trace, Evidence, Choice, Film, Debrief }
        Page page;
        FieldUI ui;
        FieldAudio audioBus;
        MobileHudLayoutController hudLayout;
        LandingData level;
        LandingIsland island;
        FieldActor player;
        Camera view;
        Text objective, marker, status, subtitle, alert, subtitleSpeaker, hudProfileStatus;
        Text healthReadout;
        Image healthFill;
        float healthFillWidth;
        Image subtitleBackdrop;
        Button action;
        readonly List<FieldActor> hostiles=new List<FieldActor>();
        readonly List<string> hostileIds=new List<string>();
        readonly List<Mission0101EvidenceClue> evidenceClues =
            new List<Mission0101EvidenceClue>(4);
        readonly Dictionary<string, GameObject> objectiveObjects =
            new Dictionary<string, GameObject>(StringComparer.Ordinal);
        readonly List<Text> warnings=new List<Text>();
        GameObject scientist;
        ActorEmbodiment scientistBody;
        bool embodiedCueValid;
        Transform embodiedFocusTarget;
        string currentObjectiveId = string.Empty;
        int frequency;
        float nextUi,smokeUntil;
        bool ready;
        bool runtimeEventsInitialized;
        bool runtimeEventsSubscribed;
        bool ownsCommunications, ownsCoastalTrace, ownsPerimeterTrace;
        bool ownsAjaxTemplate, ownsSentryTemplate, ownsWardenTemplate;
        WeaponDefinition runtimeFallbackRifle, runtimeFallbackSidearm;
        string choice;
        string weaponUnlockNotice;
        string hudEditStatus = "";
        float weaponUnlockUntil;
        RawImage caller;
        string lastVoice;
        string pendingEndingId = string.Empty;
        string pendingFinalObjectiveDialogueId = string.Empty;
        Coroutine sequence;
        Action afterFilm;
        readonly Queue<string> calls=new Queue<string>();
        readonly Queue<PendingRadioCaption> radioCaptions=new Queue<PendingRadioCaption>();
        readonly HashSet<string> queuedRadioActionIds=new HashSet<string>();
        readonly Queue<EnemyCallout> enemyCalls=new Queue<EnemyCallout>();
        string pendingRadioActionId = string.Empty;

        readonly struct PendingRadioCaption
        {
            public readonly string Text;
            public readonly string ActionId;
            public readonly string Speaker;
            public PendingRadioCaption(string text, string actionId, string speaker = "RADIO")
            {
                Text = text ?? string.Empty;
                ActionId = actionId ?? string.Empty;
                Speaker = string.IsNullOrWhiteSpace(speaker) ? "RADIO" : speaker;
            }
        }
        EnemySquadCoordinator enemySquad;
        EnemyCharacterProfileBook enemyProfiles;
        CampaignDirector Director => CampaignDirector.Instance;
        AdventureSaveSystem Save => AdventureSaveSystem.Instance;
        GameFlowController Flow => GameFlowController.Instance;
        MobileInputService Controls => MobileInputService.Instance;
        LandingData.Task Target => FindObjectiveTarget(currentObjectiveId) ??
            (level != null && level.targets != null && level.targets.Length > 0 ? level.targets[0] : null);
        EchoTraceDefinition Clip => Target != null && Target.id == "shore.reach_relay" ? coastal : perimeter;
        float Range
        {
            get
            {
                if (player == null || Target == null) return float.PositiveInfinity;
                GameObject targetObject = FindObjectiveObject(Target.id);
                Vector3 targetPosition = targetObject
                    ? targetObject.transform.position
                    : ResolveGroundPosition(island != null
                        ? island.MapPosition(Target.Location)
                        : Target.Location);
                return Vector3.Distance(player.transform.position, targetPosition);
            }
        }
        public ActorAction EmbodiedAction { get; private set; } = ActorAction.Interact;
        public float EmbodiedDuration { get; private set; } = 1.1f;
        public bool EmbodiedCueValid => embodiedCueValid;
        public Transform EmbodiedFocusTarget => embodiedFocusTarget;

        public int ActiveIndex
        {
            get
            {
                if (level == null || level.targets == null) return -1;
                for (int i = 0; i < level.targets.Length; i++)
                    if (level.targets[i] != null &&
                        string.Equals(level.targets[i].id, currentObjectiveId, StringComparison.Ordinal))
                        return i;
                return -1;
            }
        }
        public bool WorldReady => ready;
        public bool IndustrialOutpostLoaded => island != null && island.OutpostLoaded;
        public bool IndustrialOutpostFallbackUsed => island != null && island.OutpostFallbackUsed;
        public int IndustrialOutpostPlacementCount => island != null ? island.OutpostPlacementCount : 0;
        public int IndustrialOutpostMeshCount => island != null ? island.OutpostMeshCount : 0;
        public int IndustrialOutpostColliderCount => island != null ? island.OutpostColliderCount : 0;
        public int ActiveWorldPropCount => island != null ? island.ActivePropCount : 0;
        public int TotalWorldPropCount => island != null ? island.TotalPropCount : 0;
        public int ActiveWorldSectorCount => island != null ? island.ActiveSectorCount : 0;
        public bool PatrolNavigationAvailable => island != null && island.NavigationAvailable;
        public Mission0101Phase ActiveMission0101Phase { get; private set; } =
            Mission0101Phase.Awakening;
        public int PendingRadioCaptionCount => radioCaptions.Count;
        public int DiscoveredEvidenceClueCount
        {
            get
            {
                string[] ids = Save != null ? Save.Current.campaignEvidenceIds : null;
                Mission0101EvidenceDefinition[] definitions = Mission0101EvidenceCatalog.All;
                if (ids == null || definitions == null) return 0;
                int count = 0;
                for (int i = 0; i < definitions.Length; i++)
                    if (definitions[i] != null &&
                        Array.IndexOf(ids, definitions[i].Id) >= 0) count++;
                return count;
            }
        }
        public int AlivePatrolCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < hostiles.Count; i++)
                    if (hostiles[i] && hostiles[i].Health && hostiles[i].Health.IsAlive) count++;
                return count;
            }
        }
        public int ActivePatrolRoutineCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < hostiles.Count; i++)
                    if (hostiles[i] && hostiles[i].Health && hostiles[i].Health.IsAlive &&
                        hostiles[i].Brain && hostiles[i].Brain.isActiveAndEnabled) count++;
                return count;
            }
        }
        public int PerceptivePatrolCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < hostiles.Count; i++)
                    if (hostiles[i] && hostiles[i].Health && hostiles[i].Health.IsAlive &&
                        hostiles[i].Brain && hostiles[i].Brain.isActiveAndEnabled &&
                        hostiles[i].Brain.PerceptionEnabled) count++;
                return count;
            }
        }

        void OnEnable()
        {
            SubscribeRuntimeEvents();
        }

        void OnDisable()
        {
            UnsubscribeRuntimeEvents();
        }

        void SubscribeRuntimeEvents()
        {
            if (!runtimeEventsInitialized || runtimeEventsSubscribed)
                return;

            CampaignDirector director = Director;
            if (director)
            {
                director.ChoiceRequested += OnChoice;
                director.DialogueRequested += OnDialogue;
                director.RadioRequested += OnRadioRequested;
                director.ObjectiveCompleted += OnObjectiveCompleted;
                director.MissionReadyToAdvance += OnComplete;
            }

            if (enemySquad)
                enemySquad.CalloutRaised += OnEnemyCalloutRaised;

            for (int i = 0; i < evidenceClues.Count; i++)
                if (evidenceClues[i])
                    evidenceClues[i].Discovered += OnMission0101EvidenceDiscovered;

            runtimeEventsSubscribed = true;
        }

        void UnsubscribeRuntimeEvents()
        {
            if (!runtimeEventsSubscribed)
                return;

            CampaignDirector director = Director;
            if (director)
            {
                director.ChoiceRequested -= OnChoice;
                director.DialogueRequested -= OnDialogue;
                director.RadioRequested -= OnRadioRequested;
                director.ObjectiveCompleted -= OnObjectiveCompleted;
                director.MissionReadyToAdvance -= OnComplete;
            }

            if (enemySquad)
                enemySquad.CalloutRaised -= OnEnemyCalloutRaised;

            for (int i = 0; i < evidenceClues.Count; i++)
                if (evidenceClues[i])
                    evidenceClues[i].Discovered -= OnMission0101EvidenceDiscovered;

            runtimeEventsSubscribed = false;
        }

        void Awake()
        {
            GameRoot.Ensure();
            if (!communications)
            {
                communications = new TextAsset("{\"lines\":[]}");
                ownsCommunications = true;
            }
            ui=new FieldUI(transform);
            var cameraObject=new GameObject("Shoulder",typeof(Camera),typeof(AudioListener));
            cameraObject.tag="MainCamera";
            view=cameraObject.GetComponent<Camera>();
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=new Color(.44f,.53f,.59f);
            view.nearClipPlane=.05f;view.farClipPlane=113f;view.fieldOfView=54;
            audioBus=new FieldAudio(gameObject,communications);
            ui.Cover(Resources.Load<Texture2D>("Art/Shore"));
            ui.Label("01   /   "+L("THE QUIET LANDING","فرود خاموش"),75,534,970,86,58);
        }

        IEnumerator Start()
        {
            yield return null;
            if (Director.CurrentMission == null)
            {
                Flow.ReturnToMenu();
                yield break;
            }

            // Each mission prefers its own layout. 01-01 keeps the established Landing.json route.
            level = CampaignMissionLayoutLibrary.Find(Director.CurrentMission.id);
            if (level == null)
            {
                level = layout ? JsonUtility.FromJson<LandingData>(layout.text) : null;
                if (level == null) level = new LandingData();
                if (Director.CurrentMission.id != "01-01")
                {
                    level.targets = CampaignFallbackMissionFactory.BuildTargets(Director.CurrentMission);
                    level.props = Array.Empty<LandingData.Site>();
                    level.enemies = Array.Empty<LandingData.Patrol>();
                }
            }

            if (level != null && string.IsNullOrEmpty(level.missionId))
                level.missionId = Director.CurrentMission.id;
            if (level.targets == null || level.targets.Length < 2)
                level.targets = CampaignFallbackMissionFactory.BuildTargets(Director.CurrentMission);

            if (Director.CurrentMission.id != "01-01")
            {
                string[] expectedObjectives = Director.CurrentMission.objectiveIds;
                bool targetsMatch = level.targets.Length == expectedObjectives.Length;
                for (int i = 0; targetsMatch && i < expectedObjectives.Length; i++)
                    targetsMatch = level.targets[i] != null && level.targets[i].id == expectedObjectives[i];
                if (!targetsMatch)
                {
                    Debug.LogError("Mission layout objective order does not match CampaignContent for " +
                        Director.CurrentMission.id + ". Using safe objective fallback.");
                    level.targets = CampaignFallbackMissionFactory.BuildTargets(Director.CurrentMission);
                }
            }
            if (level.targets == null || level.targets.Length < 2)
            {
                Debug.LogError("The current campaign mission has no usable objectives or fallback data.");
                Flow.ReturnToMenu();
                yield break;
            }

            if (!ValidateMissionObjectiveRecords(Director.CurrentMission, level.targets, out string objectiveError))
            {
                Debug.LogError("Mission objective data is invalid for " + Director.CurrentMission.id +
                    ": " + objectiveError + ". Returning to menu rather than entering a partially initialized mission.");
                Flow.ReturnToMenu();
                yield break;
            }

            if (level.props == null) level.props = Array.Empty<LandingData.Site>();
            if (level.enemies == null) level.enemies = Array.Empty<LandingData.Patrol>();

            EnsureRuntimeFallbackAssets();
            TextAsset profilesAsset=Resources.Load<TextAsset>("EnemyProfiles/Chapter01");
            enemyProfiles=EnemyCharacterProfileBook.Parse(profilesAsset?profilesAsset.text:string.Empty);
            if (Director.CurrentMission != null && Director.CurrentMission.chapter == 1 &&
                enemyProfiles.profiles.Length != 50)
                Debug.LogError("Chapter 01 requires exactly 50 authored enemy profiles; found " +
                    enemyProfiles.profiles.Length + ".");
            bool intro=!Save.Current.hasPlayerPosition && Save.Current.campaignMissionId=="01-01";
            island=new LandingIsland(transform,level);
            CampaignMissionPresentation.Apply(Director.CurrentMission.id, island.Models.Surface);
            while (!island.NavigationReady) yield return null;
            island.ActivateNavigation();
            player=Instantiate(ajax,ResolveGroundPosition(new Vector3(0,.02f,0)),Quaternion.identity);
            player.gameObject.SetActive(true);
            player.Player(island.Models,audioBus,view);
            var orbit=view.gameObject.AddComponent<OrbitCamera>();orbit.SetTarget(player.transform);orbit.Exclude(8);
            foreach (var p in level.targets)
            {
                if (p == null)
                {
                    Debug.LogError("Mission layout contains a null objective record; skipping its model.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(p.id))
                {
                    Debug.LogError("Mission objective model is missing its stable objective ID; skipping it.");
                    continue;
                }

                if (objectiveObjects.ContainsKey(p.id))
                {
                    Debug.LogError("Duplicate mission objective model ID: " + p.id +
                        ". The duplicate model was not spawned.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(p.model))
                {
                    Debug.LogError("Mission objective " + p.id + " has no model key; skipping its visual.");
                    continue;
                }

                bool low=GameSettings.Current.qualityLevel==0 && (p.model=="Airman"||p.model=="Eldraski");
                string modelKey = low ? p.model+"Mobile" : p.model;
                var item=island.Models.Spawn(modelKey,transform);
                if (!item)
                {
                    Debug.LogError("Mission objective " + p.id +
                        " could not resolve runtime model key " + modelKey + ".");
                    continue;
                }

                item.transform.position=ResolveGroundPosition(island.MapPosition(p.Location));
                if(item.TryGetComponent<Animation>(out var rig))rig.Play("Low");
                if(p.model=="Eldraski")
                {
                    scientist=item;
                    scientistBody=scientist.GetComponent<ActorEmbodiment>();
                    if(!scientistBody) scientistBody=scientist.AddComponent<ActorEmbodiment>();
                    scientistBody.Bind(scientist.transform,identity:"Eldraski",
                        speciesOverride:ActorSpecies.Human);
                    scientistBody.SetLookTarget(player.transform);
                }

                objectiveObjects.Add(p.id, item);
            }

            SpawnFieldMedkitPickup();
            SpawnAdaptiveFieldSupplies();
            SpawnMission0101EvidenceClues();

            enemySquad = gameObject.AddComponent<EnemySquadCoordinator>();
            foreach(var a in level.enemies)
            {
                if(Array.IndexOf(Save.Current.clearedPatrolIds,a.id)>=0)continue;
                FieldActor enemyTemplate = a.model=="Sentry" ? sentry : warden;
                Vector3 patrolStart = ResolveGroundPosition(island.MapPosition(a.Location));
                Vector3 patrolEnd = ResolveGroundPosition(
                    island.MapPosition(new Vector3(a.x2, 0f, a.z2)));
                LandingData.Patrol mappedPatrol = new LandingData.Patrol
                {
                    id = a.id,
                    model = a.model,
                    x = patrolStart.x,
                    y = patrolStart.y,
                    z = patrolStart.z,
                    x2 = patrolEnd.x,
                    y2 = patrolEnd.y,
                    z2 = patrolEnd.z
                };
                var npc=Instantiate(enemyTemplate,patrolStart,Quaternion.identity);
                npc.gameObject.SetActive(true);
                EnemyCharacterProfile profile = enemyProfiles.Find(a.id);
                if (profile == null)
                    Debug.LogError("Missing BLACKTIDE profile for patrol ID " + a.id +
                        " in mission " + Director.CurrentMission.id + ".");
                npc.Enemy(island.Models,audioBus,player.transform,mappedPatrol,enemySquad,profile,EnemyCampaignScaling.StageForMission(Director.CurrentMission != null ? Director.CurrentMission.id : "01-01"));
                if (!island.NavigationAvailable && npc.Brain)
                    npc.Brain.enabled = false;
                else if (Director.CurrentMission.id == "01-01" && npc.Brain)
                    npc.Brain.SetPerceptionEnabled(false);
                hostiles.Add(npc);
                hostileIds.Add(a.id);
            }
            runtimeEventsInitialized = true;
            SubscribeRuntimeEvents();
            if (Director.CurrentMission.chapter > 1)
            {
                CampaignDialogueBeat[] missionBeats = CampaignContent.Dialogues;
                for (int i = 0; i < missionBeats.Length; i++)
                {
                    if (missionBeats[i] != null &&
                        missionBeats[i].missionId == Director.CurrentMission.id)
                    {
                        Director.RequestDialogueBeat(missionBeats[i].id);
                        break;
                    }
                }
            }
            yield return null; // Let the player restore its independent resume snapshot.
            ready=true;
            Resolve();
            bool weaponsStage = Target.id == "shore.reach_relay" ||
                Target.id.StartsWith("forest.",StringComparison.Ordinal) ||
                Target.id.StartsWith("escape.",StringComparison.Ordinal);
            if(weaponsStage&&!Save.Current.hasLoadout)player.Collect();
            if (Director.AreObjectivesComplete(Director.CurrentMission)) Results();
            else if (intro) Film(new[]{"dlg.open.01","check","grid","loop","mayday","dlg.open.02"},Play);
            else Play();
        }

        void EnsureRuntimeFallbackAssets()
        {
            if (!runtimeFallbackRifle)
            {
                runtimeFallbackRifle = ScriptableObject.CreateInstance<WeaponDefinition>();
                runtimeFallbackRifle.ConfigureRuntimeFallback("fallback-rifle", "AR4",
                    WeaponSlot.Primary, FireMode.Automatic, 22f, 30, 95f);
            }
            if (!runtimeFallbackSidearm)
            {
                runtimeFallbackSidearm = ScriptableObject.CreateInstance<WeaponDefinition>();
                runtimeFallbackSidearm.ConfigureRuntimeFallback("fallback-sidearm", "K9",
                    WeaponSlot.Sidearm, FireMode.SemiAutomatic, 29f, 12, 48f);
            }

            if (!ajax)
            {
                ajax = CreateFallbackActorTemplate("Ajax");
                ownsAjaxTemplate = true;
            }
            if (!sentry)
            {
                sentry = CreateFallbackActorTemplate("Sentry");
                ownsSentryTemplate = true;
            }
            if (!warden)
            {
                warden = CreateFallbackActorTemplate("Warden");
                ownsWardenTemplate = true;
            }

            ajax.ConfigureFallback("Ajax", runtimeFallbackRifle, runtimeFallbackSidearm);
            sentry.ConfigureFallback("Sentry", runtimeFallbackRifle, runtimeFallbackSidearm);
            warden.ConfigureFallback("Warden", runtimeFallbackRifle, runtimeFallbackSidearm);

            if (!coastal)
            {
                coastal = ScriptableObject.CreateInstance<EchoTraceDefinition>();
                coastal.ConfigureRuntimeFallback("echo.coastal.fallback", "Coastal relay trace", "dlg.trace.01");
                ownsCoastalTrace = true;
            }
            if (!perimeter)
            {
                perimeter = ScriptableObject.CreateInstance<EchoTraceDefinition>();
                perimeter.ConfigureRuntimeFallback("echo.perimeter.fallback", "Perimeter trace", "dlg.archive.01");
                ownsPerimeterTrace = true;
            }
        }

        FieldActor CreateFallbackActorTemplate(string actorName)
        {
            GameObject template = new GameObject("Runtime fallback actor - " + actorName);
            FieldActor actor = template.AddComponent<FieldActor>();
            actor.ConfigureFallback(actorName, runtimeFallbackRifle, runtimeFallbackSidearm);
            return actor;
        }

        void SpawnMission0101EvidenceClues()
        {
            if (Director == null || Director.CurrentMission == null ||
                Director.CurrentMission.id != "01-01")
                return;

            Mission0101EvidenceDefinition[] definitions = Mission0101EvidenceCatalog.All;
            if (definitions == null) return;

            for (int i = 0; i < definitions.Length; i++)
            {
                Mission0101EvidenceDefinition definition = definitions[i];
                if (definition == null || string.IsNullOrWhiteSpace(definition.Id) ||
                    string.IsNullOrWhiteSpace(definition.ActionId) ||
                    Save.HasCompletedWorldAction(definition.ActionId))
                    continue;

                // Evidence props use existing bundled world models. Positioning remains
                // in Landing.json's unscaled coastal coordinate system, then flows
                // through LandingIsland.MapPosition just like mission objectives.
                Vector3 position = ResolveGroundPosition(island.MapPosition(definition.Position));
                GameObject visual = island.Models.Spawn(definition.Model, transform);
                visual.transform.position = position;
                visual.transform.rotation = Quaternion.Euler(0f, definition.Yaw, 0f);
                visual.transform.localScale *= Mathf.Max(.1f, definition.Scale);

                Mission0101EvidenceClue clue = visual.GetComponent<Mission0101EvidenceClue>();
                if (!clue) clue = visual.AddComponent<Mission0101EvidenceClue>();
                clue.Configure(definition);
                evidenceClues.Add(clue);
            }
        }

        void OnMission0101EvidenceDiscovered(Mission0101EvidenceDefinition definition)
        {
            if (definition == null || audioBus == null) return;
            string title = L(definition.TitleEn, definition.TitleFa);
            audioBus.Fx("EvidenceSeal");
            // Queue behind current dialogue so an evidence response never overlaps
            // an active recorded line. The full forensic observation lives in Journal.
            radioCaptions.Enqueue(new PendingRadioCaption(title, string.Empty, "Ajax"));
        }

        void SpawnFieldMedkitPickup()
        {
            int targetIndex = Array.FindIndex(level.targets,
                target => target.id == "shore.medkit");
            if (targetIndex < 0) return;

            LandingData.Task medicalSite = level.targets[targetIndex];
            Vector3 position = island.MapPosition(medicalSite.Location) + new Vector3(-1.15f, 0.25f, 0.85f);

            if (Physics.Raycast(position + Vector3.up * 2f, Vector3.down,
                out RaycastHit ground, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                position = ground.point + Vector3.up * 0.015f;
            }
            else
            {
                position.y = island.MapPosition(medicalSite.Location).y + 0.015f;
            }

            RuntimeLootFactory.CreateFieldMedkit(transform, position);
        }

        Vector3 ResolveGroundPosition(Vector3 candidate)
        {
            // The authored 01-01 cave floor is a continuous 4.70 m corridor. Its
            // walkable mesh sits below the surrounding terrain, so a generic
            // downward ray can resolve to the wrong elevation. Use the surveyed
            // floor profile for points inside the cave's safe centerline envelope.
            if (level != null && level.missionId == "01-01" &&
                Mathf.Abs(candidate.x) <= 2f &&
                candidate.z >= 224f && candidate.z <= 256f)
            {
                const float caveStartZ = 224f;
                const float caveStartHeight = 1.05f;
                const float caveGrade = .021875f;
                float floorHeight = caveStartHeight -
                    (candidate.z - caveStartZ) * caveGrade;
                return new Vector3(candidate.x, floorHeight + .02f, candidate.z);
            }

            if (Physics.Raycast(candidate + Vector3.up * 3f, Vector3.down,
                out RaycastHit ground, 10f, ~0, QueryTriggerInteraction.Ignore))
                return ground.point + Vector3.up * .02f;
            return candidate;
        }

        void SpawnAdaptiveFieldSupplies()
        {
            if (level == null || level.targets == null || level.targets.Length == 0) return;
            CampaignMission mission = Director != null ? Director.CurrentMission : null;
            string missionId = mission != null ? mission.id : "01-01";
            int chapter = mission != null ? Mathf.Max(1, mission.chapter) : 1;
            float scarcity = Mathf.Clamp01(.28f + chapter * .075f);
            float generosity = Mathf.Clamp01(.49f - chapter * .045f);

            LandingData.Task first = level.targets[0];
            LandingData.Task last = level.targets[level.targets.Length - 1];
            SupplyArchetype firstType = chapter <= 2 ? SupplyArchetype.Rations : SupplyArchetype.Mixed;
            SupplyArchetype secondType = chapter >= 3
                ? (chapter % 2 == 0 ? SupplyArchetype.Ammunition : SupplyArchetype.Medical)
                : SupplyArchetype.Mixed;

            Vector3 firstCache = ResolveGroundPosition(first.Location + new Vector3(3.2f, 0f, 2.4f));
            Vector3 secondCache = ResolveGroundPosition(last.Location + new Vector3(-3.4f, 0f, 2.1f));
            RuntimeLootFactory.CreateSupplyCache(transform, firstCache,
                "cache." + missionId + ".alpha", firstType, scarcity, generosity);
            RuntimeLootFactory.CreateSupplyCache(transform, secondCache,
                "cache." + missionId + ".omega", secondType,
                Mathf.Clamp01(scarcity + .08f), Mathf.Clamp01(generosity - .04f));

            int radioIndex = Array.FindIndex(level.targets, target => target != null &&
                (target.id.IndexOf("radio", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 target.id.IndexOf("relay", StringComparison.OrdinalIgnoreCase) >= 0));
            if (radioIndex < 0) radioIndex = 0;
            Vector3 radioPosition = ResolveGroundPosition(
                level.targets[radioIndex].Location + new Vector3(-2.8f, 0f, 2.7f));
            RuntimeLootFactory.CreateFieldRadio(transform, radioPosition);
            RuntimeLootFactory.CreateFieldPickup(transform,
                ResolveGroundPosition(radioPosition + new Vector3(1.0f, 0f, .8f)),
                "battery." + missionId + ".radio", "battery-cell",
                "Radio Battery", "باتری رادیو", 2);
        }

        static bool ValidateMissionObjectiveRecords(
            CampaignMission mission,
            LandingData.Task[] targets,
            out string error)
        {
            error = string.Empty;
            if (mission == null)
            {
                error = "campaign mission is missing";
                return false;
            }
            if (targets == null || targets.Length < 2)
            {
                error = "fewer than two objective target records were supplied";
                return false;
            }

            var targetIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < targets.Length; i++)
            {
                LandingData.Task target = targets[i];
                if (target == null)
                {
                    error = "target record at index " + i + " is null";
                    return false;
                }
                if (string.IsNullOrWhiteSpace(target.id))
                {
                    error = "target record at index " + i + " has no stable ID";
                    return false;
                }
                if (!targetIds.Add(target.id))
                {
                    error = "duplicate target ID '" + target.id + "'";
                    return false;
                }
                if (string.IsNullOrWhiteSpace(target.model))
                {
                    error = "target '" + target.id + "' has no model key";
                    return false;
                }
            }

            string[] objectiveIds = mission.objectiveIds ?? Array.Empty<string>();
            if (objectiveIds.Length == 0)
            {
                error = "campaign mission has no objective IDs";
                return false;
            }

            var expectedIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < objectiveIds.Length; i++)
            {
                string objectiveId = objectiveIds[i];
                if (string.IsNullOrWhiteSpace(objectiveId))
                {
                    error = "campaign mission contains a blank objective ID at index " + i;
                    return false;
                }
                if (!expectedIds.Add(objectiveId))
                {
                    error = "campaign mission repeats objective ID '" + objectiveId + "'";
                    return false;
                }
                if (!targetIds.Contains(objectiveId))
                {
                    error = "campaign objective '" + objectiveId + "' has no matching scene target";
                    return false;
                }
            }

            return true;
        }

        LandingData.Task FindObjectiveTarget(string objectiveId)
        {
            if (level == null || level.targets == null || string.IsNullOrWhiteSpace(objectiveId))
                return null;

            for (int i = 0; i < level.targets.Length; i++)
            {
                LandingData.Task candidate = level.targets[i];
                if (candidate != null &&
                    string.Equals(candidate.id, objectiveId, StringComparison.Ordinal))
                    return candidate;
            }

            return null;
        }

        GameObject FindObjectiveObject(string objectiveId)
        {
            if (string.IsNullOrWhiteSpace(objectiveId)) return null;
            return objectiveObjects.TryGetValue(objectiveId, out GameObject value) ? value : null;
        }

        void Resolve()
        {
            CampaignMission currentMission = Director != null ? Director.CurrentMission : null;
            if (currentMission == null || level == null || level.targets == null)
                return;

            string[] missionObjectiveIds = currentMission.objectiveIds ?? Array.Empty<string>();
            currentObjectiveId = string.Empty;
            for (int i = 0; i < missionObjectiveIds.Length; i++)
            {
                string objectiveId = missionObjectiveIds[i];
                if (!Director.IsObjectiveComplete(objectiveId) &&
                    FindObjectiveTarget(objectiveId) != null)
                {
                    currentObjectiveId = objectiveId;
                    break;
                }
            }

            // Keep a deterministic target for debrief/terminal states after every
            // objective in the active mission has been completed.
            if (string.IsNullOrWhiteSpace(currentObjectiveId))
            {
                for (int i = missionObjectiveIds.Length - 1; i >= 0; i--)
                {
                    if (FindObjectiveTarget(missionObjectiveIds[i]) != null)
                    {
                        currentObjectiveId = missionObjectiveIds[i];
                        break;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(currentObjectiveId))
            {
                for (int i = 0; i < level.targets.Length; i++)
                {
                    if (level.targets[i] != null && !string.IsNullOrWhiteSpace(level.targets[i].id))
                    {
                        currentObjectiveId = level.targets[i].id;
                        break;
                    }
                }
            }

            // The opening Red Bay scene contains objective models for the three
            // Chapter 01 missions. Build visibility from the campaign's stable ID
            // sequence, not from assumptions about parallel array positions.
            var visibleObjectiveIds = new HashSet<string>(StringComparer.Ordinal);
            bool reachedCurrentMission = false;
            CampaignMission[] campaignMissions = CampaignContent.Missions ?? Array.Empty<CampaignMission>();
            for (int missionIndex = 0; missionIndex < campaignMissions.Length; missionIndex++)
            {
                CampaignMission mission = campaignMissions[missionIndex];
                if (mission == null || mission.objectiveIds == null) continue;

                if (string.Equals(mission.id, currentMission.id, StringComparison.Ordinal))
                {
                    reachedCurrentMission = true;
                    bool revealRemainingObjectives = false;
                    for (int objectiveIndex = 0; objectiveIndex < mission.objectiveIds.Length; objectiveIndex++)
                    {
                        string objectiveId = mission.objectiveIds[objectiveIndex];
                        if (!revealRemainingObjectives && !Director.IsObjectiveComplete(objectiveId))
                            revealRemainingObjectives = true;
                        if (revealRemainingObjectives)
                            visibleObjectiveIds.Add(objectiveId);
                    }
                    continue;
                }

                if (reachedCurrentMission)
                {
                    for (int objectiveIndex = 0; objectiveIndex < mission.objectiveIds.Length; objectiveIndex++)
                        visibleObjectiveIds.Add(mission.objectiveIds[objectiveIndex]);
                }
            }

            for (int i = 0; i < level.targets.Length; i++)
            {
                LandingData.Task target = level.targets[i];
                if (target == null) continue;

                bool persistentStoryAnchor =
                    target.id == "shore.reach_relay" || target.id == "forest.free_eldraski";
                GameObject targetObject = FindObjectiveObject(target.id);
                if (targetObject)
                    targetObject.SetActive(visibleObjectiveIds.Contains(target.id) || persistentStoryAnchor);
            }
        }
        void OnDialogue(CampaignDialogueBeat beat) => calls.Enqueue(beat.id);
        void OnRadioRequested(string localizedRadioText)
        {
            if (string.IsNullOrWhiteSpace(localizedRadioText)) return;
            radioCaptions.Enqueue(new PendingRadioCaption(
                localizedRadioText, pendingRadioActionId, "RADIO"));
            if (!string.IsNullOrWhiteSpace(pendingRadioActionId))
                queuedRadioActionIds.Add(pendingRadioActionId);
        }
        void RequestMissionRadioOnce(string actionId, string radioId)
        {
            if (string.IsNullOrWhiteSpace(actionId) || string.IsNullOrWhiteSpace(radioId) ||
                Save.HasCompletedWorldAction(actionId + ".played") ||
                queuedRadioActionIds.Contains(actionId))
                return;

            // Two-phase persistence prevents both duplicate playback and lost radio
            // cues. The pending marker survives process exit; the played marker is
            // committed only when the caption actually enters the audio/subtitle bus.
            if (!Save.HasCompletedWorldAction(actionId + ".pending"))
            {
                if (!Save.TryCompleteWorldAction(actionId + ".pending")) return;
                Save.SaveImmediate();
            }

            pendingRadioActionId = actionId;
            Director.RequestRadio(radioId);
            pendingRadioActionId = string.Empty;
        }
        void RemoveQueuedCall(string dialogueId)
        {
            int queued = calls.Count;
            for (int i = 0; i < queued; i++)
            {
                string pending = calls.Dequeue();
                if (!string.Equals(pending, dialogueId, StringComparison.Ordinal))
                    calls.Enqueue(pending);
            }
        }
        void OnObjectiveCompleted(string objectiveId)
        {
            CampaignMission mission = Director != null ? Director.CurrentMission : null;
            if (mission == null || string.IsNullOrWhiteSpace(objectiveId)) return;

            // Keep the final beat for the debrief card. Earlier beats stay in the
            // normal subtitle queue and never delay objective completion.
            if (Director.AreObjectivesComplete(mission))
            {
                pendingFinalObjectiveDialogueId =
                    CampaignStoryScriptLibrary.GetFinalObjectiveDialogueId(mission.id);
                return;
            }

            CampaignStoryScriptLibrary.RequestObjectiveBeats(mission.id, objectiveId, Director);
        }
        void OnEnemyCalloutRaised(EnemyCallout callout) => enemyCalls.Enqueue(callout);
        void OnComplete(CampaignMission mission)
        {
            if (mission.id == "01-03" || IsFinalMission())
                Film(new[]{"evac","proof"},Results);
            else Results();
        }
        void Capture()
        {
            if (!ready || !player || !player.Health || !player.Health.IsAlive || Save == null)
                return;

            string activeScene = SceneManager.GetActiveScene().name;
            if (!CampaignMissionSceneCatalog.IsCampaignScene(activeScene))
                activeScene = CampaignMissionSceneCatalog.SceneNameFor(Director.CurrentMission);
            if (string.IsNullOrWhiteSpace(activeScene)) return;

            player.Snapshot();
            Save.CapturePlayer(player.transform, activeScene);
            Save.SaveImmediate();
        }
        void OnApplicationPause(bool pause) { if (pause&&ready){Capture();if(page==Page.Play)Pause();} }
        void OnApplicationQuit()=>Capture();
        bool IsFinalMission()
        {
            CampaignMission[] missions = CampaignContent.Missions;
            return Director != null && missions != null && missions.Length > 0 &&
                Director.CurrentMission != null &&
                Director.CurrentMission.id == missions[missions.Length - 1].id;
        }

        void OnDestroy()
        {
            UnsubscribeRuntimeEvents();
            evidenceClues.Clear();
            audioBus?.Dispose();
            island?.Dispose();
            if (ownsCommunications && communications) Destroy(communications);
            if (ownsCoastalTrace && coastal) Destroy(coastal);
            if (ownsPerimeterTrace && perimeter) Destroy(perimeter);
            if (ownsAjaxTemplate && ajax) Destroy(ajax.gameObject);
            if (ownsSentryTemplate && sentry) Destroy(sentry.gameObject);
            if (ownsWardenTemplate && warden) Destroy(warden.gameObject);
            if (runtimeFallbackRifle) Destroy(runtimeFallbackRifle);
            if (runtimeFallbackSidearm) Destroy(runtimeFallbackSidearm);
        }

        void Begin(Page next)
        {
            page=next; ui.Clear();audioBus.Stop();audioBus.UpdateVolume();
            player.Probe.Nearby=null;
            Flow.GoTo(next==Page.Play?GameFlowState.Gameplay:next==Page.Settings?GameFlowState.Settings:
                next==Page.Film?GameFlowState.Intro:next==Page.Journal?GameFlowState.Journal:GameFlowState.Pause);
            if(next==Page.Play) audioBus.Fx("QuarantineGate");
        }

        void Film(string[] lines,Action then)
        {
            Begin(Page.Film);afterFilm=then;
            sequence=StartCoroutine(Screening(lines));
        }
        IEnumerator Screening(string[] lines)
        {
            foreach (var key in lines)
            {
                ui.Clear();
                bool crash=key=="loop"||key=="mayday";
                bool endingBeat = key.StartsWith("dlg.ending.", StringComparison.Ordinal);
                string art=endingBeat || Target.id=="escape.extract"?"Egress":Target.id=="forest.free_eldraski"?"Station":crash?"Mayday":key=="dlg.open.02"?"Shore":"Approach";
                var picture=Resources.Load<Texture2D>("Art/"+art);
                ui.Cover(picture);ui.Fill(0,0,ui.Width,44,Color.black);ui.Fill(0,ui.Height-81,ui.Width,81,Color.black);
                if (endingBeat && !string.IsNullOrWhiteSpace(pendingEndingId))
                    ui.Label(Format(CampaignStoryScriptLibrary.GetEndingTitle(
                        pendingEndingId, GameSettings.Current.language == "fa")),88,87,ui.Width-176,66,42,true);
                ui.Action(L("SKIP","رد کردن"),ui.Width-183,61,148,59,SkipFilm);
                audioBus.Score(art=="Station"?"Reveal":art=="Egress"?"Ending":crash?"Mayday":"Insertion",art=="Approach"?"Rotor":"Coast");
                if(key=="loop"){audioBus.Fx("Interference");audioBus.Fx("RadioCarrierLost");}
                if(key=="dlg.open.02")audioBus.Fx("Crash");
                audioBus.Say(key);
                if(GameSettings.Current.subtitlesEnabled)
                {
                    float subtitleY=ui.Height-81;
                    ui.Fill(102,subtitleY,ui.Width-204,74,
                        new Color(.004f,.009f,.018f,GameSettings.Current.subtitleBackgroundOpacity));
                    if(GameSettings.Current.subtitleSpeakerNames)
                        ui.Label(Format(audioBus.Speaker),116,subtitleY+3,ui.Width-232,22,16,true);
                    ui.Label(Format(audioBus.CaptionBody),116,subtitleY+24,ui.Width-232,47,
                        29+GameSettings.Current.subtitleSize*4,true);
                }
                yield return new WaitForSecondsRealtime(Mathf.Max(1,audioBus.VoiceEnd-Time.unscaledTime));
            }
            sequence=null;afterFilm();
        }
        void SkipFilm(){if(sequence!=null)StopCoroutine(sequence);sequence=null;afterFilm();}

        void Play()
        {
            Begin(Page.Play); Resolve();
            island.Show(player.transform.position.z);
            float w=ui.Width,h=ui.Height;
            ui.Pad("",0,0,w,h,hold=>{if(!hold)Controls.ReleaseLookControl();},Controls.AddLookDelta,true).Look=true;
            if(Application.isMobilePlatform||UnityEngine.Input.touchSupported)
            {
                bool left = GameSettings.Current.leftHanded;
                float moveX = left ? w - 208f : 24f;
                float actionX = left ? 24f : w - 208f;
                hudLayout = ui.EnsureHudLayoutController();

                FieldPad movePad = ui.HudPad(L("MOVE","حرکت"), FieldHudGraphic.IconKind.Move,
                    moveX, h - 270f, 180f,
                    hold => { if (!hold) Controls.ReleaseMoveControl(); },
                    Controls.SetMove, true);
                ui.MakeHudEditable(movePad, "move");

                FieldPad sprintPad = ui.HudPad(L("SPRINT","دویدن"), FieldHudGraphic.IconKind.Sprint,
                    moveX, h - 366f, 78f, Controls.SetSprint);
                ui.MakeHudEditable(sprintPad, "sprint");

                Button crouchButton = ui.HudAction(L("CROUCH","نشستن"), FieldHudGraphic.IconKind.Crouch,
                    moveX + 88f, h - 366f, 78f, Controls.ToggleCrouch);
                ui.MakeHudEditable(crouchButton, "crouch");

                FieldPad jumpPad = ui.HudPad(L("JUMP","پرش"), FieldHudGraphic.IconKind.Jump,
                    actionX, h - 166f, 86f, Controls.SetJump);
                ui.MakeHudEditable(jumpPad, "jump");

                if(Save.Current.hasLoadout)
                {
                    FieldPad aimPad = ui.HudPad(L("AIM","نشانه"), FieldHudGraphic.IconKind.Aim,
                        actionX, h - 272f, 78f, Controls.SetAim);
                    ui.MakeHudEditable(aimPad, "aim");

                    FieldPad firePad = ui.HudPad(L("FIRE","شلیک"), FieldHudGraphic.IconKind.Fire,
                        actionX + 92f, h - 272f, 94f, Controls.SetFire);
                    ui.MakeHudEditable(firePad, "fire");

                    Button reloadButton = ui.HudAction(L("RELOAD","خشاب"), FieldHudGraphic.IconKind.Reload,
                        actionX + 92f, h - 166f, 78f, Controls.PressReload);
                    ui.MakeHudEditable(reloadButton, "reload");

                    Button swapButton = ui.HudAction(L("SWAP","تعویض"), FieldHudGraphic.IconKind.Swap,
                        actionX + 92f, h - 366f, 78f, player.Switch);
                    ui.MakeHudEditable(swapButton, "swap");
                }
            }
            ui.Fill(25,23,637,103,Night);ui.Fill(25,23,5,103,Ember);
            objective=ui.Label("",76,29,560,86,30);

            Button journalButton = ui.HudAction(L("JOURNAL","دفتر"),
                FieldHudGraphic.IconKind.Journal,w-174,24,66,Journal);
            Button pauseButton = ui.HudAction(L("PAUSE","مکث"),
                FieldHudGraphic.IconKind.Pause,w-94,24,66,Pause);
            if(Application.isMobilePlatform || UnityEngine.Input.touchSupported)
            {
                ui.MakeHudEditable(journalButton, "journal");
                ui.MakeHudEditable(pauseButton, "pause");
            }

            ui.Fill(24,h-69,323,61,Night);
            status=ui.Label("",41,h-67,289,58,25);

            float healthX = w * .5f - 182f;
            float healthY = h - 82f;
            ui.Fill(healthX,healthY,364,56,Night);
            ui.HudIcon(FieldHudGraphic.IconKind.Health,healthX+10,healthY+9,38);
            healthReadout=ui.Label("",healthX+54,healthY+8,82,40,22);
            healthFill=ui.MeterFill(healthX+142,healthY+17,210,22,
                new Color(.10f,.16f,.18f,.96f),new Color(.31f,.78f,.65f,1f),
                out healthFillWidth);

            if(player.HasKit)
            {
                Button healButton = ui.HudAction(L("HEAL","درمان"),
                    FieldHudGraphic.IconKind.Health,healthX-82,healthY-10,74,player.Heal);
                if(Application.isMobilePlatform || UnityEngine.Input.touchSupported)
                    ui.MakeHudEditable(healButton, "heal");
            }

            ui.Label("+",w/2-22,h/2-22,44,44,36,true);
            marker=ui.Label("",0,0,109,49,30,true);marker.color=Ember;
            alert=ui.Label("",w/2-171,29,342,55,30,true);alert.color=Ember;
            action=ui.HudAction(L("INTERACT","تعامل"),FieldHudGraphic.IconKind.Interact,
                w/2-48,h*.61f,96,()=>player.Probe.InteractNow(),true);
            action.gameObject.SetActive(false);
            if(Application.isMobilePlatform || UnityEngine.Input.touchSupported)
                ui.MakeHudEditable(action, "interact");
            if(Time.unscaledTime<weaponUnlockUntil)
            {
                ui.Fill(w/2-280,116,560,72,new Color(.02f,.075f,.085f,.94f));
                ui.Fill(w/2-280,116,5,72,Ember);
                ui.Label(weaponUnlockNotice,w/2-256,119,512,66,23,true);
            }
            // Keep the subtitle plate above the bottom health meter so the two never cover one another.
            subtitleBackdrop=ui.Fill(w/2-305,h-225,610,123,
                new Color(.004f,.009f,.018f,GameSettings.Current.subtitleBackgroundOpacity));
            subtitleSpeaker=ui.Label("",w/2-290,h-220,580,29,17,false);
            subtitleSpeaker.color=Ember;
            subtitle=ui.Label("",w/2-290,h-190,580,82,28,true);
            caller=ui.ImageAt(Resources.Load<Texture2D>("Art/Portraits/Ajax"),w/2-388,h-221,80,80);
            caller.enabled=false;lastVoice=null;
            warnings.Clear();
            foreach(var npc in hostiles){var label=ui.Label("!",0,0,38,46,44,true);label.color=Ember;warnings.Add(label);}

            if(hudLayout && hudLayout.IsEditing)
            {
                ui.Fill(25,139,760,150,new Color(.012f,.035f,.052f,.97f));
                ui.Fill(25,139,5,150,Ember);
                ui.Label(L("HUD EDITOR  /  DRAG, RESIZE, ADJUST OPACITY OR LOAD A SAVED PROFILE",
                    "ویرایش HUD  /  جابه‌جایی، تغییر اندازه، شفافیت یا بارگذاری چیدمان"),
                    43,143,720,29,17);

                ui.Action(L("SIZE -","کوچک‌تر"),43,178,94,35,
                    ()=>hudLayout.AdjustSelectedScale(-.1f));
                ui.Action(L("SIZE +","بزرگ‌تر"),143,178,94,35,
                    ()=>hudLayout.AdjustSelectedScale(.1f));
                ui.Action(L("OPACITY -","شفاف‌تر"),243,178,94,35,
                    ()=>hudLayout.AdjustSelectedOpacity(-.1f));
                ui.Action(L("OPACITY +","پُررنگ‌تر"),343,178,94,35,
                    ()=>hudLayout.AdjustSelectedOpacity(.1f));
                ui.Action(L("RESET","بازنشانی"),443,178,94,35,ResetHudLayout);
                ui.Action(L("DONE","پایان"),543,178,94,35,FinishHudEdit,true);

                ui.Action(L("SAVE 1","ذخیره ۱"),43,221,90,31,()=>SaveHudProfile(1));
                ui.Action(L("LOAD 1","بارگذاری ۱"),139,221,90,31,()=>LoadHudProfile(1));
                ui.Action(L("SAVE 2","ذخیره ۲"),235,221,90,31,()=>SaveHudProfile(2));
                ui.Action(L("LOAD 2","بارگذاری ۲"),331,221,90,31,()=>LoadHudProfile(2));
                ui.Action(L("SAVE 3","ذخیره ۳"),427,221,90,31,()=>SaveHudProfile(3));
                ui.Action(L("LOAD 3","بارگذاری ۳"),523,221,90,31,()=>LoadHudProfile(3));

                hudProfileStatus=ui.Label(hudEditStatus,43,254,700,25,15);
                hudProfileStatus.color=Ember;
            }
            nextUi=0;
        }

        void Update()
        {
            if(!ready||Flow.State==GameFlowState.Loading)return;
            if(UnityEngine.Input.GetKeyDown(KeyCode.Escape))
            {
                if(page==Page.Play)Pause();
                else if(page==Page.Film)SkipFilm();
                else if(page==Page.Debrief)ContinueMission();
                else if(page==Page.Settings)Pause();
                else Play();
                return;
            }
            if(page!=Page.Play)return;
            UpdateHealthReadout();
            if(Flow.State==GameFlowState.Pause){Pause();return;}
            if(ui.Resize()){Play();return;}
            if(UnityEngine.Input.GetKeyDown(KeyCode.J)){Journal();return;}
            if(UnityEngine.Input.GetKeyDown(KeyCode.H))player.Heal();
            if(UnityEngine.Input.GetKeyDown(KeyCode.Q))player.Switch();
            if(!player.Health.IsAlive){alert.text=Format(L("OPERATOR DOWN","مأمور از پا درآمد"));return;}
            player.Probe.Nearby=Range<=3.25f?this:null;
            Vector3 pos=player.transform.position;
            island.Show(pos.z);
            bool openingMission=Director.CurrentMission.id=="01-01";
            if(openingMission)
            {
                LandingData.Task relayTarget = FindObjectiveTarget("shore.reach_relay");
                float distanceToRelay = relayTarget != null
                    ? Vector3.Distance(pos, island.MapPosition(relayTarget.Location))
                    : float.PositiveInfinity;
                ActiveMission0101Phase=Mission0101EncounterRules.ResolvePhase(
                    Director.IsObjectiveComplete("shore.radio"),
                    Director.IsObjectiveComplete("shore.medkit"),
                    Director.IsObjectiveComplete("shore.cache"),
                    Director.IsObjectiveComplete("shore.reach_relay"),
                    pos.z,distanceToRelay);

                const string firstContactRadio = "mission.0101.radio.first_contact";
                if (Save.HasCompletedWorldAction(firstContactRadio + ".pending") &&
                    !Save.HasCompletedWorldAction(firstContactRadio + ".played"))
                    RequestMissionRadioOnce(firstContactRadio,"radio.first_contact");
            }

            // Story pressure and companion confidence are a persistent undertone, not
            // a replacement for movement or one-shot interaction gestures.
            float teamTrust01 = Mathf.InverseLerp(-5f, 10f, Save.Current.campaignSquadTrust);
            float narrativePressure = Target.id.StartsWith("escape.", StringComparison.Ordinal)
                ? 0.78f : Target.id.StartsWith("forest.", StringComparison.Ordinal) ? 0.58f : 0.36f;
            if(openingMission)
                narrativePressure=Mathf.Lerp(0.22f,0.68f,
                    (int)ActiveMission0101Phase/5f);
            int evidenceCount = Save.Current.campaignEvidenceIds != null
                ? Save.Current.campaignEvidenceIds.Length : 0;
            narrativePressure = Mathf.Clamp01(narrativePressure + Mathf.Min(3, evidenceCount) * 0.04f);
            if (player.Embodiment)
                player.Embodiment.SetNarrativeTone(narrativePressure,
                    Mathf.Lerp(0.28f, 0.76f, teamTrust01));
            if (scientistBody)
                scientistBody.SetNarrativeTone(Mathf.Lerp(0.82f, 0.24f, teamTrust01), teamTrust01);

            if(Target.id=="forest.trace" || Target.id.StartsWith("escape.",StringComparison.Ordinal))
            {
                // Team trust changes only the companion's personal space, not objective
                // timing or movement speed: earned trust makes the escort close ranks.
                float trust01 = teamTrust01;
                float followDistance=Mathf.Lerp(2.4f,1.35f,trust01);
                float sideOffset=Mathf.Lerp(1.5f,.8f,trust01);
                Vector3 point=pos-player.transform.forward*followDistance-
                    player.transform.right*sideOffset;
                var rig=scientist.GetComponent<Animation>();
                bool following=Vector3.Distance(point,scientist.transform.position)>.37f;
                rig.CrossFade(following?"Walk":"Idle",.18f);
                scientist.transform.position=Vector3.Lerp(scientist.transform.position,point,
                    Time.deltaTime*Mathf.Lerp(2.9f,3.7f,trust01));
                scientist.transform.rotation=player.transform.rotation;
                if(scientistBody)
                    scientistBody.SetAction(following?ActorAction.Walk:
                        trust01>=.4f?ActorAction.Escort:ActorAction.Listen);
            }
            else if(scientistBody)
            {
                scientistBody.SetAction(ActorAction.Idle);
            }
            if(Time.unscaledTime<nextUi)return;
            nextUi=Time.unscaledTime+.072f;
            bool spotted=false;
            bool underInvestigation=false;
            for(int i=0;i<hostiles.Count;i++)
            {
                var actor=hostiles[i];bool alive=actor.Health.IsAlive;
                bool enabledNow;
                float distanceSquared=(pos-actor.transform.position).sqrMagnitude;
                if(openingMission)
                {
                    // Every patrol keeps its NavMesh routine alive in 01-01. Only
                    // perception, noise response and squad-intel consumption are
                    // sector-gated, so enemies move with purpose without acquiring
                    // the player outside the active encounter space.
                    enabledNow=Time.time>=smokeUntil && island.NavigationAvailable &&
                        Mission0101EncounterRules.IsPatrolEligible(
                            hostileIds[i],pos.z,distanceSquared,
                            Director.IsObjectiveComplete("shore.cache"),
                            actor.Brain.PerceptionEnabled);
                    if(alive && island.NavigationAvailable && !actor.Brain.enabled)
                    {
                        actor.Brain.enabled=true;
                        actor.Brain.SetPerceptionEnabled(false);
                    }
                    if(alive && actor.Brain.enabled)
                        actor.Brain.SetPerceptionEnabled(enabledNow);
                }
                else
                {
                    bool combatUnlocked=Target.id=="shore.reach_relay" ||
                        Target.id.StartsWith("forest.",StringComparison.Ordinal) ||
                        Target.id.StartsWith("escape.",StringComparison.Ordinal);
                    enabledNow=Time.time>=smokeUntil && combatUnlocked &&
                        distanceSquared<2500f;
                    if(alive&&actor.Brain.enabled!=enabledNow)actor.Brain.enabled=enabledNow;
                }
                bool visible=alive&&enabledNow&&actor.Brain.enabled&&
                    (actor.Brain.Alerted||actor.Brain.Suspicious||
                     actor.Brain.Searching||actor.Brain.Investigating);
                spotted|=alive&&enabledNow&&actor.Brain.enabled&&actor.Brain.Alerted;
                underInvestigation|=alive&&actor.Brain.enabled&&
                    (actor.Brain.Suspicious||actor.Brain.Searching||actor.Brain.Investigating);
                warnings[i].enabled=visible;
                warnings[i].text=actor.Brain.Alerted?"!":"?";
                warnings[i].color=actor.Brain.Alerted?Ember:new Color(1f,.72f,.22f);
                if(visible)PlaceLabel(warnings[i],actor.transform.position+Vector3.up*2.12f);
            }
            string scoreState=spotted?"Combat":
                Controls.Crouch?"Stealth":
                Target.id.StartsWith("escape.",StringComparison.Ordinal)?"Escape":
                openingMission && underInvestigation?"Stealth":
                openingMission && (int)ActiveMission0101Phase >= (int)Mission0101Phase.NorthApproach
                    ? "Canopy" : pos.z<62?"Shore":"Canopy";
            if(openingMission && (underInvestigation || spotted))
                RequestMissionRadioOnce("mission.0101.radio.first_contact","radio.first_contact");
            audioBus.Score(scoreState,
                pos.z>209&&pos.z<239?"Cave":pos.z<60?"Coast":"Jungle");
            alert.text=spotted?Format(L("CONTACT","شناسایی شدید")):"";
            if(Time.unscaledTime>=audioBus.VoiceEnd&&calls.Count>0)
            {
                audioBus.Fx("Radio");
                audioBus.Say(calls.Dequeue());
            }
            else if(Time.unscaledTime>=audioBus.VoiceEnd&&radioCaptions.Count>0)
            {
                PendingRadioCaption announcement=radioCaptions.Dequeue();
                audioBus.Fx("Radio");
                audioBus.SayCaption(announcement.Text,
                    Mathf.Clamp(announcement.Text.Length/15f,2.6f,7f),
                    announcement.Speaker);
                if(!string.IsNullOrWhiteSpace(announcement.ActionId))
                {
                    Save.TryCompleteWorldAction(announcement.ActionId + ".played");
                    Save.SaveImmediate();
                    queuedRadioActionIds.Remove(announcement.ActionId);
                }
            }
            else if(Time.unscaledTime>=audioBus.VoiceEnd&&enemyCalls.Count>0)
            {
                EnemyCallout callout=enemyCalls.Dequeue();
                if(Vector3.Distance(player.transform.position,callout.Position)<=callout.AudibleRange)
                {audioBus.Fx("Radio");audioBus.SayCallout(callout);}
            }
            GameSettingsData playerSettings=GameSettings.Current;
            string tutorial=playerSettings.tutorialHints && Target.id=="shore.radio"
                ? L("Move with stick or WASD. Drag to look. E: interact.",
                    "با دسته حرکت کنید و برای چرخش تصویر را بکشید.")
                : "";
            bool voiceVisible=Time.unscaledTime<audioBus.VoiceEnd && playerSettings.subtitlesEnabled;
            string subtitleBody=voiceVisible?audioBus.CaptionBody:tutorial;
            bool subtitleVisible=!string.IsNullOrWhiteSpace(subtitleBody);
            subtitle.fontSize=Mathf.RoundToInt(
                (24+playerSettings.subtitleSize*4)*Mathf.Clamp(playerSettings.uiScale,.9f,1.25f));
            subtitle.text=Format(subtitleBody);
            subtitleBackdrop.enabled=subtitleVisible;
            subtitleBackdrop.color=new Color(.004f,.009f,.018f,playerSettings.subtitleBackgroundOpacity);
            bool showSpeaker=voiceVisible && playerSettings.subtitleSpeakerNames &&
                !string.IsNullOrWhiteSpace(audioBus.Speaker);
            subtitleSpeaker.text=showSpeaker?Format(audioBus.Speaker):"";
            subtitleSpeaker.enabled=showSpeaker;
            if(lastVoice!=audioBus.Cue)
            {
                lastVoice=audioBus.Cue;
                string name=audioBus.Speaker;
                caller.texture=string.IsNullOrEmpty(name)?null:
                    Resources.Load<Texture2D>("Art/Portraits/"+audioBus.PortraitResource);

                if(!string.IsNullOrEmpty(audioBus.Cue) && Time.unscaledTime<audioBus.VoiceEnd)
                {
                    float remaining=Mathf.Clamp(audioBus.VoiceEnd-Time.unscaledTime,.65f,4.5f);
                    if(!string.IsNullOrEmpty(name) &&
                        name.IndexOf("Eldraski",StringComparison.OrdinalIgnoreCase)>=0)
                    {
                        if(scientistBody) scientistBody.TriggerAction(ActorAction.Signal,Mathf.Min(1.05f,remaining));
                    }
                    else if(!string.IsNullOrEmpty(name) &&
                        name.IndexOf("Ajax",StringComparison.OrdinalIgnoreCase)>=0)
                    {
                        player.TriggerBodyAction(ActorAction.Reflect,Mathf.Min(1.1f,remaining));
                    }
                    else
                    {
                        player.TriggerBodyAction(ActorAction.Listen,remaining);
                        if(scientistBody && Target.id.StartsWith("escape.",StringComparison.Ordinal))
                            scientistBody.TriggerAction(ActorAction.Listen,remaining);
                    }
                }
            }
            caller.enabled=playerSettings.showCallerPortrait && caller.texture && voiceVisible;
            objective.text=Format(Director.CurrentMission.id+"    /    "+L(Target.en,Target.fa));
            var weapon=player.Weapon;
            string ammo=weapon.CurrentWeapon?weapon.CurrentWeapon.Id+"  "+weapon.MagazineAmmo+" / "+weapon.ReserveAmmo:"";
            status.text=weapon.IsReloading ? L("RELOADING","در حال تعویض خشاب") : ammo;
            marker.text="< "+Mathf.CeilToInt(Range)+" m >";
            PlaceLabel(marker,island.MapPosition(Target.Location)+Vector3.up*2.25f);
            string interactionPrompt = player.Probe.CurrentPrompt;
            if (string.IsNullOrEmpty(interactionPrompt))
                interactionPrompt = GetPrompt();

            Text actionLabel = action.GetComponentInChildren<Text>();
            if (actionLabel) actionLabel.text = Format(interactionPrompt);

            action.gameObject.SetActive(
                Range <= 3.25f || !string.IsNullOrEmpty(player.Probe.CurrentPrompt));
            if(Target.id=="shore.reach_relay" && pos.z>39 &&
                !Save.HasCompletedWorldAction("mission.0101.relay_approach"))
            {
                // CampaignDirector persists each dialogue beat idempotently. Request
                // both before sealing the enclosing milestone, so interruption
                // between the two calls cannot permanently discard the second beat.
                Director.RequestDialogueBeat("dlg.contact.02");
                Director.RequestDialogueBeat("dlg.ajax.memory.01");
                if(Save.TryCompleteWorldAction("mission.0101.relay_approach"))
                    Save.SaveImmediate();
            }
        }

        void UpdateHealthReadout()
        {
            if (!healthReadout || !healthFill || !player || !player.Health) return;

            float normalized = Mathf.Clamp01(player.Health.Normalized);
            int current = Mathf.RoundToInt(player.Health.CurrentHealth);
            int maximum = Mathf.RoundToInt(player.Health.MaximumHealth);
            healthReadout.text = Format(current + " / " + maximum);

            RectTransform fillRect = healthFill.rectTransform;
            fillRect.sizeDelta = new Vector2(healthFillWidth * normalized, fillRect.sizeDelta.y);
            healthFill.color = normalized <= .22f
                ? Ember
                : normalized <= .5f ? new Color(1f,.66f,.22f,1f)
                : new Color(.31f,.78f,.65f,1f);
        }

        void PlaceLabel(Text label,Vector3 position)
        {
            var p=view.WorldToViewportPoint(position);
            if(p.z<0)p.x=p.x>.5f?0:1;
            var r=label.rectTransform;
            r.anchoredPosition=new Vector2(Mathf.Clamp(p.x*ui.Width-r.sizeDelta.x/2,5,ui.Width-r.sizeDelta.x),
                -Mathf.Clamp((1-p.y)*ui.Height-37,130,ui.Height-202));
        }

        public string GetPrompt()=>L(Target.action,Target.command);
        public void Interact(GameObject actor)
        {
            embodiedCueValid = false;
            embodiedFocusTarget = null;
            if(page!=Page.Play||!player.Health.IsAlive||Range>3.25f||actor!=player.gameObject)return;
            embodiedCueValid = true;
            GameObject focusedObjective = Target != null ? FindObjectiveObject(Target.id) : null;
            if (focusedObjective)
                embodiedFocusTarget = focusedObjective.transform;

            // Cache the cue before the objective can advance and change Target.
            string interactedObjectiveId = Target.id;
            EmbodiedAction = interactedObjectiveId == "shore.reach_relay" ||
                interactedObjectiveId == "forest.trace" ? ActorAction.Inspect :
                interactedObjectiveId == "forest.free_eldraski" ? ActorAction.Listen :
                ActorAction.Interact;
            EmbodiedDuration = interactedObjectiveId == "shore.reach_relay" ||
                interactedObjectiveId == "forest.trace" ? 1.35f : 0.85f;

            if(interactedObjectiveId=="shore.reach_relay" || interactedObjectiveId=="forest.trace")
            {
                bool coastalTrace=interactedObjectiveId=="shore.reach_relay";
                choice=coastalTrace?"choice.medkit":"choice.eldraski";
                if(Save.HasDiscoveredTrace(Clip.TraceId))Ask();
                else {frequency=coastalTrace?24:73;Trace();}
            }
            else if(interactedObjectiveId=="forest.free_eldraski")
                Film(new[]{"dlg.eldraski.01","dlg.eldraski.02","dlg.eldraski.03","dlg.cypher.doubt.01"},FinishTask);
            else if (TryBeginMissionChoice(interactedObjectiveId)) return;
            else FinishTask();
        }
        bool TryBeginMissionChoice(string objectiveId)
        {
            switch (objectiveId)
            {
                case "convoy.rescue": choice = "choice.convoy"; break;
                case "command.challenge": choice = "choice.cypher"; break;
                case "shadow.choose": choice = "choice.shadow"; break;
                case "signal.upload": choice = "choice.evidence"; break;
                default: return false;
            }

            Ask();
            return true;
        }

        void FinishTask()
        {
            string completedId=Target.id;
            string objectiveId=completedId;
            if (Director.IsObjectiveComplete(objectiveId))return;
            if (completedId == "shore.medkit" &&
                !Save.HasCollectedWorldLoot("chapter01.fieldkit.001"))
            {
                audioBus.Fx("Empty");
                alert.text = Format(L("PICK UP THE FIELD KIT FIRST",
                    "اول کیت درمان را از روی زمین بردار"));
                return;
            }
            player.Use();
            // The physical field kit is the sole medical resource. This objective
            // confirms that Ajax has actually secured the pickup; it does not heal.
            if(completedId=="shore.cache")player.Collect();
            if(completedId=="forest.disruptor")player.Weapon.AddReserveAmmo(30);
            if(completedId=="escape.smoke"){smokeUntil=Time.time+15;audioBus.Fx("Smoke");}
            player.Snapshot();
            Save.SetCheckpoint(player.transform, SceneManager.GetActiveScene().name, objectiveId);
            if(!Director.CompleteObjective(objectiveId))return;
            if (completedId == "escape.smoke")
            {
                Director.RequestDialogueBeat("dlg.escape.01");
                Director.RequestDialogueBeat("dlg.shadow.warning.01");
            }
            audioBus.Fx("Checkpoint");
            if(Director.AreObjectivesComplete(Director.CurrentMission))return;
            Play();
            switch(completedId)
            {
                case "shore.radio":Director.RequestDialogueBeat("dlg.shore.01");break;
                case "shore.medkit":calls.Enqueue("kit");break;
                case "shore.cache":Director.RequestDialogueBeat("dlg.contact.01");break;
                case "forest.map":calls.Enqueue("forest");break;
                case "forest.patrol":calls.Enqueue("patrol");break;
                case "forest.disruptor":calls.Enqueue("breach");break;
                case "escape.smoke":calls.Enqueue("early");break;
                case "escape.cave":calls.Enqueue("locator");break;
                case "escape.scout":calls.Enqueue("exit");break;
            }
        }
        void Trace()
        {
            Begin(Page.Trace);audioBus.Fx("Scanner");audioBus.Fx("ThreeImpulse");audioBus.Score("Blacktide_Pressure","Static");
            ui.Fill(0,0,ui.Width,ui.Height,Night);
            float x=ui.Width/2;
            int aim=Target.id=="shore.reach_relay"?66:37;
            ui.Label(L("ECHO TRACE   /   TUNE THE SIGNAL","پژواک   /   فرکانس را تنظیم کنید"),x-465,68,930,82,52,true);
            ui.Label("RX    /    "+(88+aim*.2f).ToString("0.0")+" MHz",x-266,158,532,50,32,true);
            var value=ui.Label("",x-260,353,520,75,45,true);
            var bars=new Image[59];
            for(int i=0;i<bars.Length;i++)bars[i]=ui.Fill(x-411+i*14,222,5,72,Frost);
            void Adjust(int by)
            {
                frequency=Mathf.Clamp(frequency+by,0,100);
                int error=Mathf.Abs(frequency-aim);
                value.text=(88+frequency*.2f).ToString("0.0")+" MHz    /    "+(error<=3?100:100-error)+"%";
                for(int i=0;i<bars.Length;i++)
                {
                    var rect=bars[i].rectTransform;
                    bars[i].color=error<=3?Color.cyan:Ember;
                    float h=18+97*Mathf.Abs(Mathf.Sin(i*.71f)*Mathf.Cos(i*.122f+error));
                    rect.sizeDelta=new Vector2(5,h);rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,-279+h/2);
                }
                if(by!=0)audioBus.Fx("Select");
            }
            Adjust(0);
            ui.Action("-",x-417,354,106,78,()=>Adjust(-3));
            ui.Action("+",x+311,354,106,78,()=>Adjust(3));
            ui.Action(L("RECONSTRUCT","بازسازی"),x-206,484,412,74,()=>{if(Math.Abs(frequency-aim)<=3)Reconstruct();else audioBus.Fx("Empty");},true);
            ui.Action(L("CANCEL","انصراف"),x-170,590,340,63,Play);
        }
        void PlayRelayPowerOnCue()
        {
            if(page==Page.Evidence && audioBus!=null) audioBus.Fx("RelayPowerOn");
        }

        void Reconstruct()
        {
            player.TriggerBodyAction(ActorAction.Reflect, 1.6f);
            audioBus.Fx("EchoTracePulse");
            Begin(Page.Evidence);audioBus.Fx("Found");audioBus.Say(Clip.TranscriptKey);
            Invoke(nameof(PlayRelayPowerOnCue),.45f);
            ui.Fill(0,0,ui.Width,ui.Height,Night);
            ui.Label(Target.id=="shore.reach_relay"?"04:17:06   /   COASTAL RELAY":"04:21:13   /   FOREST",98,96,1064,77,41);
            ui.Label(audioBus.Caption,98,190,1037,164,37);
            string log=Target.id=="shore.reach_relay"?L("The patrol was dispatched two minutes before impact. Our beacon was off.","دو دقیقه پیش از سقوط گشت اعزام شده بود. فرستنده خاموش بود."):
                L("Our field log describes only a defensive grid. The river trail leads beyond the boundary.","دفتر عملیات از مرز دفاعی می‌گوید. مسیر رودخانه از مرز عبور می‌کند.");
            ui.Label(log,98,359,1037,109,32);
            ui.Action(L("REPLAY","پخش مجدد"),98,515,313,72,()=>audioBus.Say(Clip.TranscriptKey));
            ui.Action(L("ARCHIVE","ثبت مدرک"),433,515,313,72,()=>{
                Save.TryDiscoverTrace(Clip.TraceId);Director.DiscoverEvidence(Clip.TraceId);Save.SaveImmediate();audioBus.Fx("EvidenceSeal");Ask();
            },true);
        }
        void Ask()
        {
            if(Array.IndexOf(Save.Current.campaignChoiceIds,choice)>=0){FinishTask();return;}
            Director.RequestChoice(choice);
        }
        void OnChoice(CampaignChoice c)
        {
            Begin(Page.Choice);
            string voice = c.id switch
            {
                "choice.medkit" => "wounded",
                "choice.convoy" => "dlg.convoy.01",
                "choice.cypher" => "dlg.command.01",
                "choice.shadow" => "dlg.shadow.01",
                "choice.evidence" => "dlg.final.01",
                _ => "dlg.trace.02"
            };
            audioBus.Score("Trust","Jungle");
            audioBus.Say(voice);
            ui.Fill(0,0,ui.Width,ui.Height,Night);
            ui.Label(L("DECISION","تصمیم"),92,82,1000,70,48);
            ui.Label(audioBus.Caption,92,171,1066,91,30);
            ui.Label(Format(c.prompt),92,267,1066,111,33);
            bool medicalChoice = c.id == "choice.medkit";
            bool hasPhysicalMedkit = player.Inventory != null &&
                player.Inventory.Has("field-medkit", 1);
            bool? selected=null;
            var current=ui.Label("",775,391,402,72,27,true);
            void Pick(bool a){selected=a;current.text=Format(a?"A":"B");}
            string optionA = c.optionA;
            string optionB = c.optionB;
            if (medicalChoice && !hasPhysicalMedkit)
            {
                optionA += L("  /  FIELD KIT REQUIRED", "  /  نیازمند کیت درمان");
                optionB = L("Continue without treatment", "ادامه بدون درمان بازمانده");
            }
            Button optionAButton = ui.Action("A   /   "+optionA,92,394,630,74,()=>Pick(true));
            if (medicalChoice && !hasPhysicalMedkit)
                optionAButton.interactable = false;
            ui.Action("B   /   "+optionB,92,480,630,74,()=>Pick(false));
            ui.Action(L("CONFIRM","تأیید"),781,479,390,76,()=>{
                if(!selected.HasValue)return;
                bool consumedMedicalKit = medicalChoice && selected.Value;
                if(consumedMedicalKit && !player.Inventory.RemoveSilently("field-medkit",1))
                {
                    audioBus.Fx("Empty");
                    current.text=Format(L("FIELD KIT IS NO LONGER AVAILABLE",
                        "کیت درمان دیگر در دسترس نیست"));
                    return;
                }
                if (Director.ResolveChoice(c.id,selected.Value))
                {
                    // CampaignDirector first commits the choice with the pre-removal
                    // inventory snapshot. Publishing the silent removal afterwards
                    // makes a crash between those writes recoverable by the legacy
                    // medkit migration instead of losing the item without its choice.
                    if(consumedMedicalKit)
                        player.Inventory.NotifyChanged();
                    if (medicalChoice)
                    {
                        Save.TryCompleteWorldAction("mission.0101.medkit_choice_committed");
                        Save.SaveImmediate();
                    }
                    FinishTask();
                }
                else if(consumedMedicalKit)
                {
                    // Choice resolution is the campaign transaction boundary. Restore
                    // the item if the campaign rejected the choice for any reason.
                    player.Inventory.Add("field-medkit",1);
                }
            },true);
        }
        void Results()
        {
            Begin(Page.Debrief);audioBus.Score("Transition","Coast");
            bool end=IsFinalMission();
            ui.Cover(Resources.Load<Texture2D>(end?"Art/Egress":"Art/Station"));
            ui.Fill(0,0,ui.Width,ui.Height,Night);
            ui.Label(Director.CurrentMission.id+"   /   "+L("MISSION COMPLETE","پایان مأموریت"),83,105,1069,85,56);
            ui.Label(L("Evidence: ","مدرک: ")+Save.Current.campaignEvidenceIds.Length+"     /     "+L("Squad trust: ","اعتماد: ")+Save.Current.campaignSquadTrust,83,202,938,54,28);
            string finalObjectiveBeat = !string.IsNullOrWhiteSpace(pendingFinalObjectiveDialogueId)
                ? pendingFinalObjectiveDialogueId
                : CampaignStoryScriptLibrary.GetFinalObjectiveDialogueId(Director.CurrentMission.id);
            if (!string.IsNullOrWhiteSpace(finalObjectiveBeat))
            {
                // Commit the last objective beat before displaying the debrief. Re-deriving
                // the ID from the saved objective list makes cold-resume debriefs deterministic.
                Director.RequestDialogueBeat(finalObjectiveBeat);
                RemoveQueuedCall(finalObjectiveBeat);
                audioBus.Say(finalObjectiveBeat);
                string finalLine = string.Join(": ", new[] { audioBus.Speaker, audioBus.CaptionBody });
                ui.Label(Format(finalLine),83,268,1069,68,22,true);
            }
            pendingFinalObjectiveDialogueId = string.Empty;
            string debrief = CampaignStoryScriptLibrary.GetMissionDebrief(
                Director.CurrentMission.id, GameSettings.Current.language == "fa");
            if (!string.IsNullOrWhiteSpace(debrief))
                ui.Label(Format(debrief),83,344,1069,92,22);
            ui.Action(end?L("MAIN MENU","منوی اصلی"):L("NEXT MISSION","مأموریت بعدی"),83,459,406,72,ContinueMission,true);
        }
        void ContinueMission()
        {
            if (IsFinalMission())
            {
                Director.RecordCurrentMissionCompletion();
                string endingId = Director.ResolveEnding();
                player.RefreshUnlockedWeapons();
                string[] endingBeats = CampaignStoryScriptLibrary.GetEndingDialogueIds(endingId);
                for (int i = 0; i < endingBeats.Length; i++)
                    Director.RequestDialogueBeat(endingBeats[i]);
                calls.Clear();
                if (endingBeats.Length > 0)
                    Film(endingBeats, () => ShowEndingCard(endingId));
                else
                    Flow.ReturnToMenu();
                return;
            }

            if (!Director.AdvanceMission()) return;
            // A missing chapter scene is routed to Chapter01 by GameFlowController.
            // If the mission stays in the same chapter, explicitly reload the shared
            // greybox so its generated objective set is rebuilt for the next mission.
            if (Flow.State == GameFlowState.Loading) return;

            WeaponDefinition unlocked=player.RefreshUnlockedWeapons();
            if(unlocked)
            {
                weaponUnlockNotice=L("NEW WEAPON UNLOCKED  /  ","سلاح جدید آزاد شد  /  ")+
                    L(unlocked.DisplayName,unlocked.DisplayNameFa);
                weaponUnlockUntil=Time.unscaledTime+6f;
            }

            // AdvanceMission normally starts this scene through CampaignDirector. If the
            // campaign state and active scene ever drift apart, recover to the canonical
            // scene for the new mission instead of forcing the campaign back to Chapter01.
            string nextScene = CampaignMissionSceneCatalog.SceneNameFor(Director.CurrentMission);
            if (!string.IsNullOrWhiteSpace(nextScene))
                Flow.LoadChapter(nextScene);
        }
        void Pause()
        {
            Begin(Page.Pause);
            Capture();
            audioBus.Score("Suspense", "Coast");
            QuietLandingPauseView.Render(
                ui, Play, Journal, SettingsPage, RestartAtCheckpoint, Flow.ReturnToMenu);
        }
        void RestartAtCheckpoint()
        {
            if (Save == null || Flow == null) return;

            AdventureSaveData data = Save.Current;
            string activeScene = SceneManager.GetActiveScene().name;
            string checkpointScene = data.hasCheckpoint ? data.checkpointScene : string.Empty;
            string destinationScene = GameFlowController.ResolveCheckpointScene(
                checkpointScene,
                data.lastScene,
                activeScene,
                "Chapter01",
                sceneName => Application.CanStreamedLevelBeLoaded(sceneName));

            if (string.IsNullOrWhiteSpace(destinationScene))
            {
                Debug.LogError("Checkpoint restart was cancelled because no playable campaign scene is available.");
                return;
            }

            bool checkpointPositionValid = data.hasCheckpoint &&
                !string.IsNullOrWhiteSpace(data.checkpointScene) &&
                data.checkpointPosition != null && data.checkpointPosition.Length == 3 &&
                IsFinite(data.checkpointPosition[0]) &&
                IsFinite(data.checkpointPosition[1]) &&
                IsFinite(data.checkpointPosition[2]);

            bool restoreCheckpoint = checkpointPositionValid &&
                string.Equals(destinationScene, data.checkpointScene, StringComparison.Ordinal);

            if (restoreCheckpoint)
            {
                data.playerPosition = (float[])data.checkpointPosition.Clone();
                data.hasPlayerPosition = true;
            }
            else if (!data.hasPlayerPosition ||
                !string.Equals(data.lastScene, destinationScene, StringComparison.Ordinal))
            {
                // A resume transform is valid only for the scene that authored it. The
                // fact that the fallback happens to be the currently loaded scene does not
                // make coordinates tagged for another mission safe to reuse.
                data.playerPosition = new float[3];
                data.hasPlayerPosition = false;
            }

            data.lastScene = destinationScene;
            data.vitality = 100f;
            Save.SaveImmediate();
            Flow.LoadChapter(destinationScene);
        }

        static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);

        void ShowEndingCard(string endingId)
        {
            pendingEndingId = endingId ?? string.Empty;
            Begin(Page.Debrief);
            QuietLandingDebriefView.Render(
                ui, pendingEndingId, GameSettings.Current.language == "fa", Flow.ReturnToMenu);
        }

        void SettingsPage(){Begin(Page.Settings);ui.Settings(SettingsPage,Pause,BeginHudEdit);}

        void BeginHudEdit()
        {
            hudLayout = ui.EnsureHudLayoutController();
            hudLayout.SetEditMode(true);
            Play();
        }

        void FinishHudEdit()
        {
            if(hudLayout)hudLayout.SetEditMode(false);
            Play();
        }

        void ResetHudLayout()
        {
            if(hudLayout)hudLayout.ResetLayout();
            Play();
        }

        void SaveHudProfile(int slot)
        {
            bool saved=hudLayout && hudLayout.SaveProfile(slot);
            hudEditStatus=saved
                ? L("PROFILE "+slot+" SAVED","چیدمان "+slot+" ذخیره شد")
                : L("PROFILE COULD NOT BE SAVED","ذخیره چیدمان ناموفق بود");
            if(hudProfileStatus)hudProfileStatus.text=Format(hudEditStatus);
        }

        void LoadHudProfile(int slot)
        {
            bool loaded=hudLayout && hudLayout.LoadProfile(slot);
            hudEditStatus=loaded
                ? L("PROFILE "+slot+" LOADED","چیدمان "+slot+" بارگذاری شد")
                : L("PROFILE "+slot+" IS EMPTY OR INVALID","چیدمان "+slot+" خالی یا نامعتبر است");
            Play();
        }
        void Journal()
        {
            Begin(Page.Journal);
            QuietLandingJournalView.Render(
                ui, Director, level, player, Save, coastal, perimeter, Play,
                (trace, note) =>
                {
                    if (audioBus == null || trace == null || note == null) return;
                    audioBus.Say(trace.TranscriptKey);
                    note.text = Format(audioBus.CaptionBody);
                });
        }
    }
}