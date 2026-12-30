using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using DeadEarth.App;
using DeadEarth.Characters;
using DeadEarth.Combat;
using DeadEarth.Input;
using DeadEarth.UI;
using DeadEarth.World;

namespace DeadEarth.Encounters
{
    /// <summary>
    /// Standalone, non-campaign combat laboratory for the Quarantine Docks blockout.
    /// The scene is intentionally excluded from campaign progression and Build Settings.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class QuarantineDocksEncounterLab : MonoBehaviour
    {
        private const float AgentSampleRadius = 4f;
        private const float InteractionRange = 2.8f;

        [SerializeField] private NavMeshData navigationData;
        private QuarantineDocksEncounterScenario scenario;
        private readonly List<FieldActor> hostiles = new List<FieldActor>(8);
        private readonly HashSet<string> triggeredWaves = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> wavesInProgress = new HashSet<string>(StringComparer.Ordinal);
        private QuarantineDocksAlertDirectorState alertDirectorState =
            QuarantineDocksAlertDirectorState.CreateInitial();
        private readonly List<GameObject> runtimeObjects = new List<GameObject>(12);
        private readonly List<Material> ownedMaterials = new List<Material>(4);
        private NavMeshDataInstance navigationInstance;
        private FieldModels models;
        private FieldAudio audioBus;
        private FieldUI ui;
        private FieldActor player;
        private EnemySquadCoordinator squad;
        private WeaponDefinition primaryWeapon;
        private WeaponDefinition sidearm;
        private TextAsset emptyCommunications;
        private Camera gameplayCamera;
        private QuarantineDocksLabObjective relayObjective;
        private QuarantineDocksLabObjective detaineeObjective;
        private QuarantineDocksLabObjective extractionObjective;
        private Text objectiveLabel;
        private Text statusLabel;
        private Text promptLabel;
        private Vector3 playerSpawn;
        private int phase;
        private float nextUiRefresh;
        private bool initialized;
        private bool cleanedUp;
        private float alertLevel;
        private Coroutine respawnRoutine;

        public int Phase => phase;
        public int HostileCount => hostiles.Count;
        public int AliveHostileCount
        {
            get
            {
                int alive = 0;
                for (int i = 0; i < hostiles.Count; i++)
                {
                    FieldActor actor = hostiles[i];
                    if (actor && actor.Health && actor.Health.IsAlive)
                        alive++;
                }
                return alive;
            }
        }

        internal void SetNavigationData(NavMeshData value)
        {
            navigationData = value;
        }

        private void Start()
        {
            try
            {
                InitializeEncounter();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                enabled = false;
                CleanupRuntime();
            }
        }

        private void InitializeEncounter()
        {
            if (!navigationData)
                throw new InvalidOperationException(
                    "The Encounter Lab has no baked NavMeshData. Run the Quarantine Docks Encounter Lab builder first.");

            GameRoot.Ensure();
            if (!GameFlowController.Instance)
                throw new InvalidOperationException("GameRoot could not initialize the application services.");

            GameFlowController.Instance.GoTo(GameFlowState.Gameplay);
            TextAsset scenarioAsset = Resources.Load<TextAsset>("Encounters/QuarantineDocksEncounterLab");
            if (!scenarioAsset)
                throw new InvalidOperationException("Missing Resource Encounters/QuarantineDocksEncounterLab.json.");
            scenario = QuarantineDocksEncounterScenario.Parse(scenarioAsset.text);

            navigationInstance = NavMesh.AddNavMeshData(navigationData);
            if (!navigationInstance.valid)
                throw new InvalidOperationException("The Quarantine Docks NavMeshData could not be activated.");

            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            if (triangulation.vertices == null || triangulation.vertices.Length < 3)
                throw new InvalidOperationException("The Quarantine Docks NavMesh contains no walkable polygons.");

            models = new FieldModels();
            emptyCommunications = new TextAsset("{\"lines\":[]}");
            audioBus = new FieldAudio(gameObject, emptyCommunications);
            CreateRuntimeWeapons();

            if (!TrySample(scenario.playerSpawn.Position, out playerSpawn))
                throw new InvalidOperationException("The scenario insertion point is not connected to the encounter NavMesh.");

            ValidateScenarioNavigation();
            CreatePlayer();
            CreateObjectives(scenario.signalRelay.Position, scenario.detainee.Position, scenario.extraction.Position);
            SpawnWave("on_start");
            if (squad)
                squad.CalloutRaised += HandleSquadCallout;
            CreateHud();

            initialized = true;
            RefreshObjectiveState();
            RefreshHud();
            Debug.Log(
                "Quarantine Docks Encounter Lab initialized: " + scenario.scenarioId +
                " | wave count: " + scenario.waves.Length +
                " | profiles: " + scenario.profiles.Length +
                " | initial hostiles: " + hostiles.Count +
                " | shared squad: qd-perimeter / quarantine-ops" +
                " | NavMesh validated | campaign persistence disabled.", this);
        }

        private void CreateRuntimeWeapons()
        {
            primaryWeapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            primaryWeapon.name = "EncounterLab_AR4_Runtime";
            primaryWeapon.ConfigureRuntimeFallback(
                "encounter-lab-ar4", "AR4", WeaponSlot.Primary,
                FireMode.Automatic, 22f, 30, 95f);

            sidearm = ScriptableObject.CreateInstance<WeaponDefinition>();
            sidearm.name = "EncounterLab_K9_Runtime";
            sidearm.ConfigureRuntimeFallback(
                "encounter-lab-k9", "K9", WeaponSlot.Sidearm,
                FireMode.SemiAutomatic, 29f, 12, 48f);
        }

        private void CreatePlayer()
        {
            GameObject cameraObject = new GameObject("Encounter Lab Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(transform, true);
            runtimeObjects.Add(cameraObject);
            cameraObject.transform.position = playerSpawn + new Vector3(0f, 2.2f, -4.6f);
            gameplayCamera = cameraObject.AddComponent<Camera>();
            gameplayCamera.nearClipPlane = 0.08f;
            gameplayCamera.farClipPlane = 260f;
            gameplayCamera.fieldOfView = 62f;
            gameplayCamera.allowHDR = true;
            cameraObject.AddComponent<AudioListener>();

            GameObject actorObject = new GameObject("Encounter Lab Player - Airman");
            actorObject.transform.SetParent(transform, true);
            runtimeObjects.Add(actorObject);
            actorObject.transform.position = playerSpawn;
            player = actorObject.AddComponent<FieldActor>();
            player.ConfigureEncounterSandbox(primaryWeapon, sidearm, "Airman");
            player.Player(models, audioBus, gameplayCamera);

            OrbitCamera orbit = cameraObject.AddComponent<OrbitCamera>();
            orbit.SetTarget(actorObject.transform);
            orbit.Exclude(actorObject.layer);

            squad = gameObject.AddComponent<EnemySquadCoordinator>();
        }

        private void SpawnWave(string trigger)
        {
            QuarantineDocksEncounterWave wave = scenario.FindWave(trigger);
            if (wave == null)
                throw new InvalidOperationException("Encounter scenario has no wave for trigger '" + trigger + "'.");
            if (triggeredWaves.Contains(wave.id) || !wavesInProgress.Add(wave.id))
                return;

            var profiles = new EnemyCharacterProfile[wave.hostiles.Length];
            var patrols = new LandingData.Patrol[wave.hostiles.Length];
            var spawnPositions = new Vector3[wave.hostiles.Length];
            var spawnedObjects = new List<GameObject>(wave.hostiles.Length);

            try
            {
                // Preflight every identity and route before creating the first actor.
                for (int i = 0; i < wave.hostiles.Length; i++)
                {
                    QuarantineDocksEncounterHostileSpawn spawnSpec = wave.hostiles[i];
                    EnemyCharacterProfile profile = scenario.FindProfile(spawnSpec.profileId);
                    if (profile == null)
                        throw new InvalidOperationException("Missing runtime profile " + spawnSpec.profileId + ".");
                    if (string.IsNullOrWhiteSpace(profile.squadId) ||
                        string.IsNullOrWhiteSpace(profile.commandGroupId))
                        throw new InvalidOperationException(
                            "Profile " + profile.id + " has no tactical squad or command-group identity.");

                    if (!TrySample(spawnSpec.spawn.Position, out Vector3 spawn))
                        throw new InvalidOperationException("Hostile spawn " + spawnSpec.patrolId + " has no NavMesh sample.");
                    if (!TrySample(spawnSpec.patrolEnd.Position, out Vector3 patrolEnd))
                        throw new InvalidOperationException("Patrol endpoint " + spawnSpec.patrolId + " has no NavMesh sample.");

                    profiles[i] = profile;
                    spawnPositions[i] = spawn;
                    patrols[i] = new LandingData.Patrol
                    {
                        id = spawnSpec.patrolId,
                        model = spawnSpec.model,
                        x = spawn.x,
                        y = spawn.y,
                        z = spawn.z,
                        x2 = patrolEnd.x,
                        y2 = patrolEnd.y,
                        z2 = patrolEnd.z
                    };
                }

                var spawnedActors = new FieldActor[wave.hostiles.Length];
                for (int i = 0; i < wave.hostiles.Length; i++)
                {
                    QuarantineDocksEncounterHostileSpawn spawnSpec = wave.hostiles[i];
                    EnemyCharacterProfile profile = profiles[i];
                    GameObject hostileObject = new GameObject(
                        "Encounter Lab Hostile - " + profile.callSign + " - " + spawnSpec.model);
                    spawnedObjects.Add(hostileObject);
                    runtimeObjects.Add(hostileObject);
                    hostileObject.transform.SetParent(transform, true);
                    hostileObject.transform.position = spawnPositions[i];

                    FieldActor hostile = hostileObject.AddComponent<FieldActor>();
                    spawnedActors[i] = hostile;
                    hostile.ConfigureFallback(spawnSpec.model, primaryWeapon, sidearm);
                    hostile.ConfigureEncounterHostile();
                    hostile.Enemy(models, audioBus, player.transform, patrols[i], squad, profile, 1);
                }

                // Commit wave membership only after every actor has initialized successfully.
                hostiles.AddRange(spawnedActors);
                triggeredWaves.Add(wave.id);
            }
            catch
            {
                // A failed wave is retryable; never leave a partial reinforcement cell in the scene.
                for (int i = spawnedObjects.Count - 1; i >= 0; i--)
                {
                    GameObject spawned = spawnedObjects[i];
                    runtimeObjects.Remove(spawned);
                    if (spawned)
                        Destroy(spawned);
                }
                throw;
            }
            finally
            {
                wavesInProgress.Remove(wave.id);
            }

            Debug.Log(
                "Encounter wave dispatched: " + wave.id + " | hostiles: " +
                wave.hostiles.Length + " | squad: qd-perimeter.", this);
        }

        private void ValidateScenarioNavigation()
        {
            ValidatePath(scenario.playerSpawn.Position, scenario.signalRelay.Position, "Insertion → signal relay");
            ValidatePath(scenario.signalRelay.Position, scenario.detainee.Position, "Signal relay → detainee");
            ValidatePath(scenario.detainee.Position, scenario.extraction.Position, "Detainee → extraction");

            for (int waveIndex = 0; waveIndex < scenario.waves.Length; waveIndex++)
            {
                QuarantineDocksEncounterWave wave = scenario.waves[waveIndex];
                for (int hostileIndex = 0; hostileIndex < wave.hostiles.Length; hostileIndex++)
                {
                    QuarantineDocksEncounterHostileSpawn hostile = wave.hostiles[hostileIndex];
                    string label = wave.id + "/" + hostile.patrolId;
                    ValidatePath(hostile.spawn.Position, hostile.patrolEnd.Position, label + " patrol");
                    if (!TrySample(hostile.spawn.Position, out _))
                        throw new InvalidOperationException(label + " spawn is outside the NavMesh.");
                    if (!TrySample(hostile.patrolEnd.Position, out _))
                        throw new InvalidOperationException(label + " patrol endpoint is outside the NavMesh.");
                }
            }
        }

        private void ValidatePath(Vector3 requestedStart, Vector3 requestedEnd, string label)
        {
            if (!TrySample(requestedStart, out Vector3 start))
                throw new InvalidOperationException(label + " start is outside the NavMesh.");
            if (!TrySample(requestedEnd, out Vector3 end))
                throw new InvalidOperationException(label + " destination is outside the NavMesh.");

            NavMeshPath path = new NavMeshPath();
            if (!NavMesh.CalculatePath(start, end, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete ||
                path.corners == null || path.corners.Length < 2)
                throw new InvalidOperationException(label + " is disconnected; the encounter cannot safely spawn.");
        }

        private void HandleSquadCallout(EnemyCallout callout)
        {
            float gain = callout.Kind switch
            {
                EnemyCalloutKind.Suspicion => 4f,
                EnemyCalloutKind.Contact => 16f,
                EnemyCalloutKind.Wounded => 7f,
                EnemyCalloutKind.Lost => 2f,
                _ => 0f
            };
            if (float.IsNaN(gain) || float.IsInfinity(gain))
                return;
            alertLevel = Mathf.Clamp(alertLevel + gain, 0f, 100f);
        }

        private void CreateObjectives(Vector3 relayPosition, Vector3 detaineePosition, Vector3 extractionPosition)
        {
            GameObject relay = CreateMarker(
                "Objective - Disable Signal Relay", PrimitiveType.Cube,
                relayPosition + Vector3.up * 0.72f,
                new Vector3(0.9f, 1.44f, 0.72f),
                new Color(0.82f, 0.39f, 0.13f));
            relayObjective = relay.AddComponent<QuarantineDocksLabObjective>();
            relayObjective.Initialize(this, QuarantineDocksObjectiveKind.SignalRelay,
                "Disable the signal relay", "خاموش‌کردن رلهٔ مخابراتی");

            GameObject detainee = models.Spawn("Eldraski", transform);
            if (detainee) runtimeObjects.Add(detainee);
            if (!detainee)
            {
                detainee = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                detainee.name = "Objective - Detainee Placeholder";
                detainee.transform.SetParent(transform, true);
            }
            detainee.name = "Objective - Release Detainee";
            detainee.transform.position = detaineePosition;
            if (!detainee.GetComponent<Collider>())
            {
                CapsuleCollider capsule = detainee.AddComponent<CapsuleCollider>();
                capsule.height = 1.8f;
                capsule.radius = 0.36f;
                capsule.center = Vector3.up * 0.9f;
            }
            detaineeObjective = detainee.AddComponent<QuarantineDocksLabObjective>();
            detaineeObjective.Initialize(this, QuarantineDocksObjectiveKind.Detainee,
                "Release the detainee", "آزادکردن گروگان");

            GameObject extraction = CreateMarker(
                "Objective - Riverside Extraction", PrimitiveType.Cylinder,
                extractionPosition + Vector3.up * 0.35f,
                new Vector3(2.1f, 0.7f, 2.1f),
                new Color(0.10f, 0.56f, 0.57f));
            extractionObjective = extraction.AddComponent<QuarantineDocksLabObjective>();
            extractionObjective.Initialize(this, QuarantineDocksObjectiveKind.Extraction,
                "Reach the extraction point", "رسیدن به نقطهٔ تخلیه");
        }

        private GameObject CreateMarker(
            string objectName, PrimitiveType shape, Vector3 position, Vector3 scale, Color color)
        {
            GameObject marker = GameObject.CreatePrimitive(shape);
            marker.name = objectName;
            marker.transform.SetParent(transform, true);
            marker.transform.position = position;
            marker.transform.localScale = scale;

            Renderer renderer = marker.GetComponent<Renderer>();
            if (renderer)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) shader = Shader.Find("Standard");
                if (shader)
                {
                    Material material = new Material(shader);
                    material.color = color;
                    renderer.sharedMaterial = material;
                    ownedMaterials.Add(material);
                }
            }
            return marker;
        }

        private void CreateHud()
        {
            ui = new FieldUI(transform);
            float width = ui.Width;
            float height = ui.Height;

            objectiveLabel = ui.Label(
                FieldUI.L("QUARANTINE DOCKS | ENCOUNTER LAB", "اسکلهٔ قرنطینه | آزمایش برخورد"),
                24f, height - 72f, width - 48f, 36f, 22, true);
            statusLabel = ui.Label("", 26f, height - 112f, width - 52f, 34f, 18, true);
            promptLabel = ui.Label("", width * 0.5f - 230f, height * 0.55f,
                460f, 42f, 20, true);

            MobileInputService controls = MobileInputService.Instance;
            if (!controls)
                throw new InvalidOperationException("MobileInputService was not initialized by GameRoot.");

            bool touch = Application.isMobilePlatform || UnityEngine.Input.touchSupported;
            if (touch)
            {
                FieldPad look = ui.Pad(
                    "", 0f, 0f, width, height,
                    held => { if (!held) controls.ReleaseLookControl(); },
                    controls.AddLookDelta, true);
                look.Look = true;

                float leftX = 30f;
                float rightX = width - 120f;
                // FieldUI uses upper-left safe-area coordinates. Anchor controls from the
                // bottom edge so touch targets remain under thumbs on 720p and tall phones.
                ui.HudPad(
                    FieldUI.L("MOVE", "حرکت"), FieldHudGraphic.IconKind.Move,
                    leftX, height - 230f, 164f,
                    held => { if (!held) controls.ReleaseMoveControl(); },
                    controls.SetMove, true);

                ui.HudPad(FieldUI.L("SPRINT", "دویدن"), FieldHudGraphic.IconKind.Sprint,
                    leftX + 6f, height - 138f, 76f, controls.SetSprint);
                ui.HudAction(FieldUI.L("CROUCH", "خیز"), FieldHudGraphic.IconKind.Crouch,
                    leftX + 92f, height - 138f, 76f, controls.ToggleCrouch);

                ui.HudPad(FieldUI.L("JUMP", "پرش"), FieldHudGraphic.IconKind.Jump,
                    rightX, height - 206f, 78f, controls.SetJump);
                ui.HudPad(FieldUI.L("AIM", "نشانه"), FieldHudGraphic.IconKind.Aim,
                    rightX - 88f, height - 118f, 70f, controls.SetAim);
                ui.HudPad(FieldUI.L("FIRE", "شلیک"), FieldHudGraphic.IconKind.Fire,
                    rightX, height - 118f, 84f, controls.SetFire);
                ui.HudAction(FieldUI.L("RELOAD", "خشاب"), FieldHudGraphic.IconKind.Reload,
                    rightX - 88f, height - 28f, 70f, controls.PressReload);
                ui.HudAction(FieldUI.L("SWAP", "تعویض"), FieldHudGraphic.IconKind.Swap,
                    rightX, height - 28f, 70f, player.Switch);
            }

            ui.HudAction(FieldUI.L("INTERACT", "تعامل"), FieldHudGraphic.IconKind.Interact,
                width * 0.5f - 46f, height * 0.64f, 92f,
                () =>
                {
                    if (player && player.Probe)
                        player.Probe.InteractNow();
                }, true);
        }

        private void Update()
        {
            if (!initialized || !player)
                return;

            alertLevel = Mathf.MoveTowards(alertLevel, 0f, Time.unscaledDeltaTime * 0.55f);
            QuarantineDocksLabObjective current = GetCurrentObjective();
            bool inRange = current &&
                Vector3.Distance(player.transform.position, current.transform.position) <= InteractionRange;
            if (phase == 2 && AliveHostileCount == 0)
            {
                phase = 3;
                RefreshObjectiveState();
                RefreshHud();
            }

            if (scenario != null && QuarantineDocksAlertDirector.Tick(
                    ref alertDirectorState, phase, alertLevel,
                    scenario.highAlertThreshold, scenario.highAlertHoldSeconds, Time.unscaledTime))
            {
                try
                {
                    SpawnWave("high_alert");
                    QuarantineDocksAlertDirector.MarkDispatched(ref alertDirectorState);
                    RefreshHud();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                    enabled = false;
                    CleanupRuntime();
                    return;
                }
            }

            InteractionProbe interactionProbe = player.Probe;
            if (interactionProbe)
                interactionProbe.Nearby = inRange ? current : null;

            if (!player.Health || !player.Health.IsAlive)
            {
                if (respawnRoutine == null)
                    respawnRoutine = StartCoroutine(RespawnPlayer());
            }

            if (Time.unscaledTime >= nextUiRefresh)
            {
                nextUiRefresh = Time.unscaledTime + 0.12f;
                RefreshHud();
                RefreshObjectiveState();
            }
        }

        private IEnumerator RespawnPlayer()
        {
            yield return new WaitForSecondsRealtime(2f);
            if (player && player.Health)
            {
                CharacterController controller = player.GetComponent<CharacterController>();
                if (controller) controller.enabled = false;
                player.transform.SetPositionAndRotation(playerSpawn, Quaternion.identity);
                if (controller) controller.enabled = true;

                ThirdPersonExplorer movement = player.GetComponent<ThirdPersonExplorer>();
                if (movement) movement.ResetMotion();
                player.Health.RestoreFull();
            }
            respawnRoutine = null;
        }

        private bool TrySample(Vector3 requested, out Vector3 sampled, float radius = AgentSampleRadius)
        {
            if (NavMesh.SamplePosition(requested, out NavMeshHit hit, radius, NavMesh.AllAreas))
            {
                sampled = hit.position;
                return true;
            }

            sampled = Vector3.zero;
            return false;
        }

        private void ValidateCriticalRoute(
            Vector3 start, Vector3 relay, Vector3 detainee, Vector3 extraction)
        {
            Vector3[] checkpoints = { relay, detainee, extraction };
            Vector3 previous = start;
            for (int i = 0; i < checkpoints.Length; i++)
            {
                if (!TrySample(checkpoints[i], out Vector3 destination))
                    throw new InvalidOperationException("Encounter objective " + i + " is outside the NavMesh.");

                NavMeshPath path = new NavMeshPath();
                if (!NavMesh.CalculatePath(previous, destination, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete ||
                    path.corners == null || path.corners.Length < 2)
                    throw new InvalidOperationException(
                        "Encounter route " + i + " is disconnected. NavMesh path must be complete before play.");

                previous = destination;
            }
        }

        private QuarantineDocksLabObjective GetCurrentObjective()
        {
            switch (phase)
            {
                case 0: return relayObjective;
                case 1: return detaineeObjective;
                case 3: return extractionObjective;
                default: return null;
            }
        }

        internal void InteractObjective(QuarantineDocksLabObjective objective, GameObject actor)
        {
            if (!initialized || !objective || !actor || actor != player.gameObject)
                return;

            if (phase == 0 && objective == relayObjective)
            {
                phase = 1;
                alertLevel = Mathf.Max(alertLevel, 18f);
                relayObjective.gameObject.SetActive(false);
            }
            else if (phase == 1 && objective == detaineeObjective)
            {
                // Commit the objective transition only after the transactional wave spawn succeeds.
                // If actor initialization fails, SpawnWave rolls back every partial actor and this
                // objective remains available so the player can retry instead of skipping the wave.
                try
                {
                    SpawnWave("detainee_released");
                }
                catch (Exception exception)
                {
                    Debug.LogWarning(
                        "Detainee-release reinforcement wave failed. The objective remains active for retry.",
                        this);
                    Debug.LogException(exception, this);
                    RefreshObjectiveState();
                    RefreshHud();
                    return;
                }

                phase = 2;
                alertLevel = Mathf.Max(alertLevel, 42f);
                detaineeObjective.gameObject.SetActive(false);
            }
            else if (phase == 3 && objective == extractionObjective)
            {
                if (AliveHostileCount > 0)
                    return;
                phase = 4;
                extractionObjective.gameObject.SetActive(false);
                Debug.Log("Quarantine Docks Encounter Lab completed. No campaign state was modified.", this);
            }

            RefreshObjectiveState();
            RefreshHud();
        }

        private void RefreshObjectiveState()
        {
            if (relayObjective)
                relayObjective.SetAvailable(phase == 0);
            if (detaineeObjective)
                detaineeObjective.SetAvailable(phase == 1);
            if (extractionObjective)
                extractionObjective.SetAvailable(phase == 3 && AliveHostileCount == 0);
        }

        private void RefreshHud()
        {
            if (!objectiveLabel || !statusLabel)
                return;

            string objective = phase switch
            {
                0 => FieldUI.L("Disable the signal relay", "رلهٔ مخابراتی را خاموش کن"),
                1 => FieldUI.L("Release the detainee", "گروگان را آزاد کن"),
                2 => FieldUI.L("Hold the docks - reinforcements incoming", "اسکله را حفظ کن - نیروی کمکی در راه است"),
                3 => FieldUI.L("Extract at the riverside", "در ساحل رودخانه تخلیه شو"),
                _ => FieldUI.L("Encounter complete", "برخورد با موفقیت پایان یافت")
            };

            objectiveLabel.text = FieldUI.L("QUARANTINE DOCKS | ENCOUNTER LAB", "اسکلهٔ قرنطینه | آزمایش برخورد");
            string alertResponse = alertDirectorState.HighAlertDispatched
                ? FieldUI.L("INTERDICTION CELL DEPLOYED", "تیم رهگیری دشمن اعزام شد")
                : alertDirectorState.IsHolding
                    ? FieldUI.L("BLACKTIDE INTERDICTION SIGNAL BUILDING", "سیگنال رهگیری بلک‌تاید در حال تکمیل")
                    : string.Empty;
            statusLabel.text = objective + "   |   " +
                FieldUI.L("Hostiles: ", "دشمنان: ") + AliveHostileCount.ToString() + "/" + HostileCount.ToString() +
                "   |   " + FieldUI.L("Alert: ", "هشدار: ") + Mathf.RoundToInt(alertLevel).ToString() + "%" +
                (string.IsNullOrEmpty(alertResponse) ? string.Empty : "   |   " + alertResponse);

            if (promptLabel)
            {
                string prompt = player && player.Probe ? player.Probe.CurrentPrompt : string.Empty;
                promptLabel.text = string.IsNullOrEmpty(prompt)
                    ? FieldUI.L("WASD / Mouse / E", "حرکت / نگاه / تعامل")
                    : prompt;
            }
        }

        private void OnDestroy()
        {
            if (squad)
                squad.CalloutRaised -= HandleSquadCallout;
            CleanupRuntime();
        }

        private void CleanupRuntime()
        {
            if (cleanedUp) return;
            cleanedUp = true;

            if (squad)
                squad.CalloutRaised -= HandleSquadCallout;
            if (navigationInstance.valid)
                navigationInstance.Remove();

            if (MobileInputService.Instance)
                MobileInputService.Instance.ResetInputs();

            if (ui != null)
            {
                ui.Clear();
                ui = null;
            }

            for (int i = runtimeObjects.Count - 1; i >= 0; i--)
                if (runtimeObjects[i]) Destroy(runtimeObjects[i]);
            runtimeObjects.Clear();

            for (int i = 0; i < ownedMaterials.Count; i++)
                if (ownedMaterials[i]) Destroy(ownedMaterials[i]);
            ownedMaterials.Clear();

            if (audioBus != null)
            {
                audioBus.Dispose();
                audioBus = null;
            }

            if (models != null)
            {
                models.Dispose();
                models = null;
            }

            if (primaryWeapon)
                Destroy(primaryWeapon);
            if (sidearm)
                Destroy(sidearm);
            if (emptyCommunications)
                Destroy(emptyCommunications);

            primaryWeapon = null;
            sidearm = null;
            emptyCommunications = null;
        }
    }
}
