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
        [SerializeField, Min(1)] private int hostileCount = 4;

        private readonly List<FieldActor> hostiles = new List<FieldActor>(4);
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

            Vector3 relayPosition = new Vector3(0f, 0f, 41f);
            Vector3 detaineePosition = new Vector3(-14f, 0f, 51f);
            Vector3 extractionPosition = new Vector3(0f, 0f, 68f);

            if (!TrySample(new Vector3(0f, 0f, -76f), out playerSpawn))
                throw new InvalidOperationException("The insertion point is not connected to the encounter NavMesh.");

            ValidateCriticalRoute(playerSpawn, relayPosition, detaineePosition, extractionPosition);
            CreatePlayer();
            CreateObjectives(relayPosition, detaineePosition, extractionPosition);
            CreateHostiles();
            CreateHud();

            initialized = true;
            RefreshObjectiveState();
            RefreshHud();
            Debug.Log(
                "Quarantine Docks Encounter Lab initialized: " +
                hostiles.Count + " hostiles, NavMesh validated, campaign persistence disabled.",
                this);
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

        private void CreateHostiles()
        {
            Vector3[] starts =
            {
                new Vector3(15f, 0f, 3f),
                new Vector3(-27f, 0f, 25f),
                new Vector3(34f, 0f, 27f),
                new Vector3(-1f, 0f, 59f)
            };
            Vector3[] patrolB =
            {
                new Vector3(9f, 0f, 15f),
                new Vector3(-18f, 0f, 34f),
                new Vector3(25f, 0f, 39f),
                new Vector3(12f, 0f, 61f)
            };

            int count = Mathf.Clamp(hostileCount, 1, starts.Length);
            for (int i = 0; i < count; i++)
            {
                bool heavy = i == 2;
                string model = heavy ? "Warden" : "Sentry";
                string patrolId = "qd-encounter-lab-hostile-" + (i + 1).ToString("00");

                if (!TrySample(starts[i], out Vector3 spawn))
                    throw new InvalidOperationException("Hostile spawn " + patrolId + " has no NavMesh sample.");

                // FieldActor.Enemy starts at the first patrol post. Use the already sampled
                // spawn as post zero so the AI agent never teleports to another lane.
                if (!TrySample(patrolB[i], out Vector3 secondPost))
                    throw new InvalidOperationException("Second patrol post is not walkable for " + patrolId + ".");

                LandingData.Patrol patrol = new LandingData.Patrol
                {
                    id = patrolId,
                    model = model,
                    x = spawn.x,
                    y = spawn.y,
                    z = spawn.z,
                    x2 = secondPost.x,
                    y2 = secondPost.y,
                    z2 = secondPost.z
                };

                GameObject hostileObject = new GameObject(
                    "Encounter Lab Hostile " + (i + 1).ToString("00") + " - " + model);
                hostileObject.transform.SetParent(transform, true);
                runtimeObjects.Add(hostileObject);
                hostileObject.transform.position = spawn;

                FieldActor hostile = hostileObject.AddComponent<FieldActor>();
                hostile.ConfigureFallback(model, primaryWeapon, sidearm);
                hostile.ConfigureEncounterHostile();
                hostile.Enemy(models, audioBus, player.transform, patrol, squad, null, 1);
                hostiles.Add(hostile);
            }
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

            QuarantineDocksLabObjective current = GetCurrentObjective();
            bool inRange = current &&
                Vector3.Distance(player.transform.position, current.transform.position) <= InteractionRange;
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
                case 2: return AliveHostileCount == 0 ? extractionObjective : null;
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
                relayObjective.gameObject.SetActive(false);
            }
            else if (phase == 1 && objective == detaineeObjective)
            {
                phase = 2;
                detaineeObjective.gameObject.SetActive(false);
            }
            else if (phase == 2 && objective == extractionObjective)
            {
                if (AliveHostileCount > 0)
                    return;
                phase = 3;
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
                extractionObjective.SetAvailable(phase == 2 && AliveHostileCount == 0);
        }

        private void RefreshHud()
        {
            if (!objectiveLabel || !statusLabel)
                return;

            string objective = phase switch
            {
                0 => FieldUI.L("Disable the signal relay", "رلهٔ مخابراتی را خاموش کن"),
                1 => FieldUI.L("Release the detainee", "گروگان را آزاد کن"),
                2 when AliveHostileCount > 0 =>
                    FieldUI.L("Neutralize remaining hostiles", "تهدیدهای باقی‌مانده را از بین ببر"),
                2 => FieldUI.L("Extract at the riverside", "در ساحل رودخانه تخلیه شو"),
                _ => FieldUI.L("Encounter complete", "برخورد با موفقیت پایان یافت")
            };

            objectiveLabel.text = FieldUI.L("QUARANTINE DOCKS | ENCOUNTER LAB", "اسکلهٔ قرنطینه | آزمایش برخورد");
            statusLabel.text = objective + "   |   " +
                FieldUI.L("Hostiles: ", "دشمنان: ") +
                AliveHostileCount.ToString() + "/" + HostileCount.ToString();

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
            CleanupRuntime();
        }

        private void CleanupRuntime()
        {
            if (cleanedUp) return;
            cleanedUp = true;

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
