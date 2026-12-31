using UnityEngine;
using UnityEngine.AI;
using DeadEarth.Combat;
using DeadEarth.Input;
using DeadEarth.World;
using DeadEarth.Progression;
using DeadEarth.Survival;
using DeadEarth.Inventory;
using System;

namespace DeadEarth.Characters
{
    public sealed class FieldActor : MonoBehaviour
    {
        [SerializeField] string modelName;
        [SerializeField] ActorSpecies actorSpecies = ActorSpecies.Auto;
        [SerializeField] WeaponDefinition rifle,sidearm;
        public HealthComponent Health {get;private set;}
        public WeaponController Weapon {get;private set;}
        public EnemyCombatBrain Brain {get;private set;}
        public InteractionProbe Probe {get;private set;}
        public InventoryService Inventory { get; private set; }
        public SurvivalSystem Survival { get; private set; }
        public FieldInventoryPanel InventoryPanel { get; private set; }
        public ActorEmbodiment Embodiment => embodiment;

        /// <summary>Fills only missing authored references on a runtime fallback actor template.</summary>
        public void ConfigureFallback(string fallbackModelName, WeaponDefinition fallbackPrimary,
            WeaponDefinition fallbackSidearm)
        {
            if (string.IsNullOrWhiteSpace(modelName))
                modelName = string.IsNullOrWhiteSpace(fallbackModelName) ? "Ajax" : fallbackModelName;
            if (!rifle) rifle = fallbackPrimary;
            if (!sidearm) sidearm = fallbackSidearm;
        }

        /// <summary>Configures an isolated, in-memory loadout for a non-campaign encounter sandbox.</summary>
        public void ConfigureEncounterSandbox(
            WeaponDefinition primary, WeaponDefinition fallbackSidearm, string fallbackModelName = "Airman")
        {
            if (actorInitialized)
                throw new InvalidOperationException("Encounter sandbox configuration must happen before Player().");
            if (!primary || !fallbackSidearm)
                throw new ArgumentNullException(!primary ? nameof(primary) : nameof(fallbackSidearm));

            persistCampaignState = false;
            runtimeSaveOverride = new AdventureSaveData
            {
                hasLoadout = true,
                rifleEquipped = true,
                vitality = 100f,
                selectedPrimaryWeaponId = primary.Id,
                unlockedWeaponIds = new[] { primary.Id, fallbackSidearm.Id },
                rifleClip = primary.MagazineSize,
                rifleReserve = 180,
                pistolClip = fallbackSidearm.MagazineSize,
                pistolReserve = 48,
                inventoryItemIds = new[] { "field-medkit", "water-ration", "food-ration" },
                inventoryQuantities = new[] { 2, 2, 2 }
            };
            ConfigureFallback(fallbackModelName, primary, fallbackSidearm);
        }

        /// <summary>Prevents a sandbox hostile from writing a campaign patrol-clear record.</summary>
        public void ConfigureEncounterHostile()
        {
            if (actorInitialized)
                throw new InvalidOperationException("Encounter hostile configuration must happen before Enemy().");
            persistCampaignState = false;
        }

        public void TriggerBodyAction(ActorAction action, float duration)
        {
            if (embodiment)
                embodiment.TriggerAction(action, duration);
        }

        public bool HasKit => Inventory != null && Inventory.Has("field-medkit", 1);
        Animation rig;
        Animator animatorRig;
        Transform skeletonRoot;
        string playing;
        EnemyAnimatorRig enemyAnimatorRig;
        RuntimeAnimatorController cachedEnemyController;
        AnimatorCullingMode originalEnemyCullingMode = AnimatorCullingMode.AlwaysAnimate;
        bool enemyCullingCaptured;
        float nextEnemyAnimatorLodAt;
        float useUntil,hitUntil,landUntil,swapUntil,fireUntil,stepDistance,interactionUntil;
        bool interactionIsPickup;
        float footstepPan=.15f;
        ThirdPersonExplorer movement;
        GameObject ar,handgun;
        CharacterController body;
        readonly Collider[] standCheckHits = new Collider[24];
        NavMeshAgent agent;
        Transform mount;
        FieldAudio bus;
        Camera view;
        FieldModels modelLibrary;
        WeaponDefinition primaryWeapon;
        LineRenderer tracer;
        EnemyHitZone enemyHitZone;
        ActorEmbodiment embodiment;
        WeaponHandlingRig weaponHandlingRig;
        WeaponMechanicalAnimator npcWeaponAnimator;
        ActorEnvironmentProbe environmentProbe;
        float tracerOff;
        bool actorInitialized;
        bool actorEventsSubscribed;
        bool isEnemyActor;
        bool persistCampaignState = true;
        AdventureSaveData runtimeSaveOverride;
        Collider enemyHitCollider;
        string enemyPatrolId = string.Empty;
        AdventureSaveData save => runtimeSaveOverride ??
            (AdventureSaveSystem.Instance ? AdventureSaveSystem.Instance.Current : null);

        private void OnEnable()
        {
            SubscribeRuntimeEvents();
            if (Brain)
            {
                Brain.Shot -= OnEnemyShot;
                Brain.Shot += OnEnemyShot;
            }
        }

        private void OnDisable()
        {
            UnsubscribeRuntimeEvents();
            if (Brain) Brain.Shot -= OnEnemyShot;
        }

        private void OnDestroy()
        {
            UnsubscribeRuntimeEvents();
        }

        private void SubscribeRuntimeEvents()
        {
            if (!actorInitialized || actorEventsSubscribed || !isActiveAndEnabled)
                return;

            if (Health)
            {
                Health.Damaged += OnHealthDamaged;
                if (isEnemyActor) Health.Died += OnEnemyDied;
            }
            if (Inventory) Inventory.Changed += PersistInventory;
            if (movement)
            {
                movement.Stepped += OnMovementStepped;
                movement.Jumped += OnMovementJumped;
                movement.Landed += OnMovementLanded;
            }
            if (Probe) Probe.Interacted += OnProbeInteracted;
            if (Weapon)
            {
                Weapon.Fired += OnWeaponFired;
                Weapon.ReloadStarted += OnWeaponReloadStarted;
                Weapon.ReloadFinished += Snapshot;
            }
            if (Brain) Brain.Shot += OnBrainShot;

            actorEventsSubscribed = true;
        }

        private void UnsubscribeRuntimeEvents()
        {
            if (!actorEventsSubscribed)
                return;

            if (Health)
            {
                Health.Damaged -= OnHealthDamaged;
                if (isEnemyActor) Health.Died -= OnEnemyDied;
            }
            if (Inventory) Inventory.Changed -= PersistInventory;
            if (movement)
            {
                movement.Stepped -= OnMovementStepped;
                movement.Jumped -= OnMovementJumped;
                movement.Landed -= OnMovementLanded;
            }
            if (Probe) Probe.Interacted -= OnProbeInteracted;
            if (Weapon)
            {
                Weapon.Fired -= OnWeaponFired;
                Weapon.ReloadStarted -= OnWeaponReloadStarted;
                Weapon.ReloadFinished -= Snapshot;
            }
            if (Brain) Brain.Shot -= OnBrainShot;

            actorEventsSubscribed = false;
        }

        void Rig(FieldModels models, FieldAudio sound, WeaponDefinition playerPrimary = null)
        {
            bus=sound;
            modelLibrary=models;
            primaryWeapon=playerPrimary;
            int qualityLevel = Settings.GameSettings.Current.qualityLevel;
            string source = modelName;
            if (string.Equals(modelName, "Ajax", StringComparison.OrdinalIgnoreCase))
            {
                // Ajax quality derivatives are optional native prefabs. The original model
                // remains the highest tier and is never modified by runtime quality changes.
                source = qualityLevel <= 0 ? modelName + "Low" :
                    qualityLevel == 1 ? modelName + "Medium" : modelName;
            }
            else if (qualityLevel == 0)
            {
                // Preserve the established mobile-variant convention for the rest of the roster.
                source = modelName + "Mobile";
            }
            GameObject visual = models.Spawn(source, transform);
            animatorRig = visual.GetComponentInChildren<Animator>(true);
            rig = animatorRig ? null : visual.GetComponentInChildren<Animation>(true);
            skeletonRoot = animatorRig ? animatorRig.transform :
                rig ? rig.transform : visual.transform;
            mount = ResolveWeaponMount(skeletonRoot, animatorRig);
            ar=models.Spawn(playerPrimary ? VisualName(playerPrimary) : VisualName(rifle),mount);
            ApplyVisualCalibration(ar,playerPrimary ? playerPrimary : rifle);
            Health=gameObject.AddComponent<HealthComponent>();
            embodiment=GetComponent<ActorEmbodiment>();
            if(!embodiment) embodiment=gameObject.AddComponent<ActorEmbodiment>();
            embodiment.Bind(skeletonRoot,null,null,null,Health,modelName,actorSpecies);
            environmentProbe = GetComponent<ActorEnvironmentProbe>();
            if (!environmentProbe) environmentProbe = gameObject.AddComponent<ActorEnvironmentProbe>();
            environmentProbe.Bind(embodiment);

            // The binder is inert for legacy/temporary models and activates only
            // when an imported skin material has an explicit SkinSSS variant.
            CharacterSkinEnvironmentBinder skinBinder =
                visual.GetComponent<CharacterSkinEnvironmentBinder>();
            if (!skinBinder)
                skinBinder = visual.AddComponent<CharacterSkinEnvironmentBinder>();
            skinBinder.Bind(environmentProbe);

            tracer=gameObject.AddComponent<LineRenderer>();
            tracer.sharedMaterial=models.Surface;tracer.positionCount=2;tracer.useWorldSpace=true;
            tracer.startColor=tracer.endColor=new Color(1,.45f,.08f);tracer.widthMultiplier=.018f;tracer.enabled=false;
        }

        static Transform ResolveWeaponMount(Transform skeletonRoot, Animator animator)
        {
            if (skeletonRoot)
            {
                foreach (Transform child in skeletonRoot.GetComponentsInChildren<Transform>(true))
                {
                    string key = ActorAnatomyRig.Normalize(child.name);
                    if (key == "mount" || key == "weaponmount" || key == "riflemount" || key == "weaponr")
                        return child;
                }
            }

            Transform hand = animator && animator.isHuman
                ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (!hand && skeletonRoot)
            {
                foreach (Transform child in skeletonRoot.GetComponentsInChildren<Transform>(true))
                {
                    string key = ActorAnatomyRig.Normalize(child.name);
                    if (key == "righthand" || key == "handr" || key == "rhand")
                    {
                        hand = child;
                        break;
                    }
                }
            }

            Transform parent = hand ? hand : skeletonRoot;
            if (!parent) return null;
            Transform mount = parent.Find("WeaponMount");
            if (!mount)
            {
                mount = new GameObject("WeaponMount").transform;
                mount.SetParent(parent, false);
                if (!hand) mount.localPosition = new Vector3(.24f, 1.28f, .22f);
            }
            return mount;
        }

        void EnsureEnemyAnimatorBinding()
        {
            if (!animatorRig) return;
            if (cachedEnemyController == animatorRig.runtimeAnimatorController &&
                enemyAnimatorRig.Animator == animatorRig) return;
            enemyAnimatorRig = EnemyAnimatorBinding.Cache(animatorRig);
            cachedEnemyController = animatorRig.runtimeAnimatorController;
            if (!enemyCullingCaptured)
            {
                originalEnemyCullingMode = enemyAnimatorRig.OriginalCullingMode;
                enemyCullingCaptured = true;
            }
        }

        string ResolveAnimatorState(string requested)
        {
            EnsureEnemyAnimatorBinding();
            return EnemyAnimatorBinding.ResolveState(enemyAnimatorRig.StateMask, requested);
        }

        void OnEnemyShot(Vector3 endpoint)
        {
            EnsureEnemyAnimatorBinding();
            EnemyAnimatorBinding.TriggerFire(ref enemyAnimatorRig);
        }

        void UpdateEnemyAnimatorLod()
        {
            if (!Brain || !animatorRig || Time.time < nextEnemyAnimatorLodAt) return;
            nextEnemyAnimatorLodAt = Time.time + 0.2f;
            if (!enemyCullingCaptured)
            {
                originalEnemyCullingMode = animatorRig.cullingMode;
                enemyCullingCaptured = true;
            }
            animatorRig.cullingMode = Brain.PlayerDistance > 28f
                ? AnimatorCullingMode.CullUpdateTransforms : originalEnemyCullingMode;
        }

        static string VisualName(WeaponDefinition definition) =>
            definition && !string.IsNullOrWhiteSpace(definition.VisualModelName)
                ? definition.VisualModelName : definition ? definition.Id : string.Empty;

        static void ApplyVisualCalibration(GameObject instance, WeaponDefinition definition)
        {
            if (!instance || !definition) return;
            instance.transform.localPosition = definition.VisualLocalPosition;
            instance.transform.localRotation = Quaternion.Euler(definition.VisualLocalEuler);
            instance.transform.localScale = definition.VisualLocalScale;
        }

        void Line(Vector3 target)
        {
            tracer.enabled=true;tracerOff=Time.time+.067f;
            tracer.SetPosition(0,mount.position);tracer.SetPosition(1,target);
        }

        public void Player(FieldModels models,FieldAudio sound,Camera camera)
        {
            if (save == null)
                throw new InvalidOperationException("Player actor requires an initialized save owner or a sandbox-local save payload.");
            view=camera;gameObject.tag="Player";gameObject.layer=8;
            primaryWeapon=WeaponProgression.GetSelectedPrimary(save,rifle);
            Rig(models,sound,primaryWeapon);

            Inventory = gameObject.AddComponent<InventoryService>();
            Inventory.RegisterDefinition("field-medkit", 3, 0.72f);
            Inventory.RegisterDefinition("water-ration", 6, 0.55f);
            Inventory.RegisterDefinition("battery-cell", 6, 0.16f);
            Inventory.RegisterDefinition("field-notes", 12, 0.28f);
            Inventory.RegisterDefinition("food-ration", 6, 0.48f);
            Inventory.RegisterDefinition("bandage", 8, 0.12f);
            Inventory.RegisterDefinition("painkillers", 6, 0.08f);
            Inventory.RegisterDefinition("energy-bar", 8, 0.09f);
            Inventory.Restore(save.inventoryItemIds, save.inventoryQuantities);
            if (persistCampaignState)
            {
                MigrateLegacyMedicalChoiceToPhysicalInventory();
                Survival = gameObject.AddComponent<SurvivalSystem>();
                Survival.Bind(this, Inventory, Health, embodiment);
                InventoryPanel = gameObject.AddComponent<FieldInventoryPanel>();
                InventoryPanel.Bind(this);
            }

            ar.SetActive(false);
            handgun=models.Spawn(VisualName(sidearm),mount);ApplyVisualCalibration(handgun,sidearm);handgun.SetActive(false);
            body=gameObject.AddComponent<CharacterController>();body.radius=.32f;body.height=1.87f;body.center=Vector3.up*.94f;
            movement=gameObject.AddComponent<ThirdPersonExplorer>();movement.SetCamera(camera.transform);
            embodiment.Bind(skeletonRoot,body,null,movement,Health,modelName,actorSpecies);
            if (!GetComponent<NeuroBodyAudio>()) gameObject.AddComponent<NeuroBodyAudio>();
            embodiment.SetLookTarget(view.transform);
            if (string.Equals(modelName, "Ajax", StringComparison.OrdinalIgnoreCase))
                embodiment.SetNarrativeTone(0.16f, 0.82f);
            Probe=gameObject.AddComponent<InteractionProbe>();Probe.SetView(view);
            Weapon=gameObject.AddComponent<WeaponController>();
            weaponHandlingRig = gameObject.GetComponent<WeaponHandlingRig>();
            if (!weaponHandlingRig) weaponHandlingRig = gameObject.AddComponent<WeaponHandlingRig>();
            ActorAnatomyRig handlingAnatomy = ActorAnatomyRig.Build(
                skeletonRoot, animatorRig, actorSpecies, modelName);
            weaponHandlingRig.Initialize(animatorRig, handlingAnatomy, embodiment);
            RefreshNeuroBodyInputs();
            if (persistCampaignState)
                gameObject.AddComponent<PlayerCheckpointController>();
            if(save.hasLoadout)
            {
                Equip(save.rifleEquipped && primaryWeapon != null);
                if(save.vitality>0 && save.vitality<Health.MaximumHealth)
                    Health.ApplyDamage(new DamageInfo(Health.MaximumHealth-save.vitality,Vector3.zero,Vector3.zero,null));
            }
            actorInitialized = true;
            SubscribeRuntimeEvents();
        }

        public void Collect()
        {
            if(save.hasLoadout)return;
            save.hasLoadout=true;
            save.pistolClip=sidearm.MagazineSize;save.pistolReserve=48;

            // The first cache supplies the sidearm. Primary ammunition is granted only
            // when a campaign reward has actually unlocked a primary weapon.
            if(primaryWeapon != null)
            {
                save.rifleClip=primaryWeapon.MagazineSize;
                save.rifleReserve=120;
                Equip(true);
            }
            else
            {
                save.rifleClip=save.rifleReserve=0;
                Equip(false);
            }
            if (persistCampaignState)
                AdventureSaveSystem.SaveCurrentImmediate();
        }

        public void Switch()
        {
            if (!save.hasLoadout || !Health.IsAlive || Time.time < swapUntil) return;
            bool nextPrimary = !save.rifleEquipped;
            if (nextPrimary)
            {
                RefreshUnlockedWeapons();
                if (primaryWeapon == null) return;
            }
            Snapshot();
            Equip(nextPrimary);
            swapUntil=Time.time+.38f;
            Weapon.BlockUntil(swapUntil);
            bus.Fx("Equip");
        }

        /// <summary>Refreshes the active primary after a mission reward or armory selection.</summary>
        public WeaponDefinition RefreshUnlockedWeapons()
        {
            WeaponDefinition selected = WeaponProgression.GetSelectedPrimary(save,rifle);
            bool primaryChanged = selected != primaryWeapon;
            if (selected != primaryWeapon)
            {
                string selectedVisual = VisualName(selected);
                if (selected != null && (!ar || ar.name != selectedVisual))
                {
                    if (ar) modelLibrary.Despawn(ar);
                    ar = modelLibrary.Spawn(selectedVisual,mount);
                }
                ApplyVisualCalibration(ar,selected);
                primaryWeapon = selected;
                if (ar) ar.SetActive(false);
            }

            // A newly unlocked rifle is issued with one magazine and field reserve ammo.
            // Existing ammunition is preserved when the player simply changes selection.
            if (save.hasLoadout && primaryWeapon != null && (primaryChanged || !save.rifleEquipped))
            {
                if (primaryChanged)
                {
                    save.rifleClip=primaryWeapon.MagazineSize;
                    save.rifleReserve=Mathf.Max(save.rifleReserve,120);
                }
                else if (save.rifleClip <= 0 && save.rifleReserve <= 0)
                {
                    save.rifleClip=primaryWeapon.MagazineSize;
                    save.rifleReserve=120;
                }
                Equip(true);
                if (persistCampaignState)
                    AdventureSaveSystem.SaveCurrentImmediate();
            }
            return primaryChanged ? selected : null;
        }

        void Equip(bool primary)
        {
            primary = primary && primaryWeapon != null &&
                WeaponProgression.IsUnlocked(primaryWeapon,save);
            save.rifleEquipped=primary;
            if (ar) ar.SetActive(primary);
            if (handgun) handgun.SetActive(!primary);
            if(primary)Weapon.Equip(primaryWeapon,view,save.rifleClip,save.rifleReserve);
            else Weapon.Equip(sidearm,view,save.pistolClip,save.pistolReserve);
            Weapon.BindVisuals(primary ? ar.transform : handgun.transform, tracer);
            Weapon.PlayEquipAnimation();
            RefreshNeuroBodyInputs();
        }

        void MigrateLegacyMedicalChoiceToPhysicalInventory()
        {
            if (!persistCampaignState)
                return;

            AdventureSaveSystem saveSystem = AdventureSaveSystem.Instance;
            if (!saveSystem ||
                saveSystem.HasCompletedWorldAction("mission.0101.medkit_choice_committed") ||
                save.campaignChoiceIds == null ||
                Array.IndexOf(save.campaignChoiceIds, "choice.medkit") < 0)
                return;

            // Older builds represented option B as a hidden, second medical charge.
            // Migrate that legacy state into the same physical inventory item. Older
            // option A saves also consume the world pickup if it remained unspent.
            bool choseTreatment = save.campaignOptionAIds != null &&
                Array.IndexOf(save.campaignOptionAIds, "choice.medkit") >= 0;
            bool worldPickupCollected =
                saveSystem.HasCollectedWorldLoot("chapter01.fieldkit.001");

            if (choseTreatment && worldPickupCollected &&
                Inventory.Has("field-medkit", 1))
            {
                Inventory.Remove("field-medkit", 1);
            }
            else if (!choseTreatment && !save.medicalUsed && !worldPickupCollected)
            {
                // Convert the legacy hidden B-choice charge into the one physical
                // inventory item, then mark the old world pickup as the same charge.
                // If inventory capacity prevents migration, leave the pickup available
                // so the player can still secure the resource later.
                bool hasMigratedItem = Inventory.Has("field-medkit", 1) ||
                    Inventory.Add("field-medkit", 1);
                if (hasMigratedItem)
                    saveSystem.TryCollectWorldLoot("chapter01.fieldkit.001");
            }

            saveSystem.TryCompleteWorldAction("mission.0101.medkit_choice_committed");
            // Event subscriptions are attached only after Player setup completes; capture
            // this one-time legacy migration explicitly before its durable commit.
            Inventory.Capture(out save.inventoryItemIds, out save.inventoryQuantities);
            saveSystem.SaveImmediate();
        }

        void PersistInventory()
        {
            if (!persistCampaignState || Inventory == null || AdventureSaveSystem.Instance == null)
                return;

            // Inventory changes are a commit boundary: include the matching health,
            // weapon/ammo and inventory snapshot before the single durable file write.
            Snapshot();
            Inventory.Capture(out save.inventoryItemIds, out save.inventoryQuantities);
            AdventureSaveSystem.SaveCurrentImmediate();
            RefreshNeuroBodyInputs();
        }

        private void RefreshNeuroBodyInputs()
        {
            if (!environmentProbe)
                return;

            float carriedWeight = Inventory != null ? Inventory.TotalWeightKg : 0f;
            if (Weapon && Weapon.CurrentWeapon)
                carriedWeight += Weapon.CurrentWeapon.WeightKg;
            environmentProbe.SetCarriedLoadKg(carriedWeight);
        }

        public void Snapshot()
        {
            if ((!persistCampaignState && runtimeSaveOverride == null) || Health == null || !Health.IsAlive)
                return;

            AdventureSaveData data = save;
            if (data == null)
                return;
            data.vitality = Health.CurrentHealth;
            if (!data.hasLoadout || Weapon == null)
                return;

            if (data.rifleEquipped)
            {
                data.rifleClip = Weapon.MagazineAmmo;
                data.rifleReserve = Weapon.ReserveAmmo;
            }
            else
            {
                data.pistolClip = Weapon.MagazineAmmo;
                data.pistolReserve = Weapon.ReserveAmmo;
            }
        }
        public void Heal()
        {
            bool hasLocalizedInjury = embodiment &&
                embodiment.Physiology.OverallInjury > 0.01f;
            bool needsTreatment = Health &&
                (Health.CurrentHealth < Health.MaximumHealth || hasLocalizedInjury);
            if (!HasKit || !Health.IsAlive || !needsTreatment)
                return;

            if (Survival != null)
            {
                // Survival.Use heals and updates needs before its single Inventory.Changed
                // notification, which commits the complete player snapshot.
                if (!Survival.Use("field-medkit")) return;
            }
            else
            {
                if (Inventory == null || !Inventory.RemoveSilently("field-medkit", 1)) return;
                Health.Heal(55f);
                if (embodiment) embodiment.RecoverInjuries(0.62f);
                // Notify only after health/injury state has been updated so the shared
                // inventory owner performs one atomic save rather than two disk writes.
                Inventory.NotifyChanged();
            }

            Use();
            if (bus != null) bus.Fx("Health");
        }
        public void Use()=>useUntil=Time.time+.86f;

        public void Enemy(FieldModels models,FieldAudio sound,Transform target,LandingData.Patrol setup,EnemySquadCoordinator squad = null,EnemyCharacterProfile profile = null,int missionStage = 1)
        {
            Rig(models,sound);
            isEnemyActor = true;
            enemyPatrolId = setup != null ? setup.id : string.Empty;
            enemyHitCollider = gameObject.AddComponent<CapsuleCollider>();
            enemyHitCollider.height = 1.86f;
            enemyHitCollider.radius = .38f;
            enemyHitCollider.center = Vector3.up * .93f;
            enemyHitZone = gameObject.AddComponent<EnemyHitZone>();
            enemyHitZone.Configure(Health, enemyHitCollider);
            Transform Point(Vector3 pos)
            {
                var p=new GameObject(setup.id+" post").transform;
                // Prefer the navmesh close to the resolved ground/cave-floor height.
                // The wider fallback preserves compatibility with older layouts that
                // only authored X/Z and therefore have zero-valued Y/Y2 fields.
                NavMeshHit sample;
                bool found = NavMesh.SamplePosition(pos, out sample, 1.25f, NavMesh.AllAreas);
                if (!found)
                    found = NavMesh.SamplePosition(pos, out sample, 4f, NavMesh.AllAreas);
                p.position = found ? sample.position : pos;
                return p;
            }
            var posts = new[]
            {
                Point(new Vector3(setup.x, setup.y, setup.z)),
                Point(new Vector3(setup.x2, setup.y2, setup.z2))
            };
            transform.position=posts[0].position;
            agent=gameObject.AddComponent<NavMeshAgent>();agent.speed=1.63f;agent.stoppingDistance=.45f;agent.radius=.35f;
            embodiment.Bind(skeletonRoot,null,agent,null,Health,modelName,actorSpecies);

            // NPCs use the same weapon-specific mechanical profiles and support-hand IK
            // as the player. EnemyCombatBrain remains the authority for AI shot timing.
            weaponHandlingRig = gameObject.GetComponent<WeaponHandlingRig>();
            if (!weaponHandlingRig)
                weaponHandlingRig = gameObject.AddComponent<WeaponHandlingRig>();
            ActorAnatomyRig enemyAnatomy = ActorAnatomyRig.Build(
                skeletonRoot, animatorRig, actorSpecies, modelName);
            weaponHandlingRig.Initialize(animatorRig, enemyAnatomy, embodiment);

            if (ar && rifle)
            {
                npcWeaponAnimator = ar.GetComponent<WeaponMechanicalAnimator>();
                if (!npcWeaponAnimator)
                    npcWeaponAnimator = ar.AddComponent<WeaponMechanicalAnimator>();
                npcWeaponAnimator.Configure(ar.transform, rifle.Id, false);
                weaponHandlingRig.BindWeapon(npcWeaponAnimator.ActionRoot, rifle.Id);
            }

            embodiment.SetLookTarget(target);
            Brain=gameObject.AddComponent<EnemyCombatBrain>();
            var barrel=new GameObject("Barrel").transform;barrel.SetParent(transform,false);barrel.localPosition=new Vector3(.21f,1.39f,.62f);
            Brain.Configure(target,posts,barrel,modelName=="Warden",squad,setup.id,profile,missionStage);
            EnsureEnemyAnimatorBinding();
            Brain.Shot -= OnEnemyShot;
            Brain.Shot += OnEnemyShot;
            actorInitialized = true;
            SubscribeRuntimeEvents();
        }

        void OnHealthDamaged(float current, float maximum, DamageInfo damage)
        {
            float duration = enemyHitZone ? enemyHitZone.LastHitRegion switch
            {
                EnemyHitRegion.Head => .38f,
                EnemyHitRegion.Leg => .31f,
                EnemyHitRegion.Arm => .27f,
                _ => .22f
            } : .22f;
            hitUntil = Time.time + duration;

            Vector3 impactPosition = damage.Point.sqrMagnitude > 0.001f
                ? damage.Point : transform.position + Vector3.up * 1.1f;
            if (bus != null)
                bus.FxAt(body ? "Hurt" : "Impact", impactPosition, 48f, transform);
        }

        void OnMovementStepped()
        {
            if (!movement || bus == null) return;
            footstepPan = -footstepPan;
            MobileInputService input = MobileInputService.Instance;
            bus.Footfall(transform.position, movement.GroundSpeed,
                input && input.Crouch, footstepPan, false, transform);
        }

        void OnMovementJumped()
        {
            if (bus != null) bus.FxAt("Jump", transform.position, 24f, transform);
        }

        void OnMovementLanded()
        {
            landUntil = Time.time + .24f;
            if (bus != null) bus.FxAt("Land", transform.position, 24f, transform);
        }

        void OnProbeInteracted(IInteractable target)
        {
            if (target == null) return;
            IActorEmbodimentCue cue = target as IActorEmbodimentCue;
            if (cue != null && !cue.EmbodiedCueValid) return;

            ActorAction bodyAction = cue != null ? cue.EmbodiedAction :
                target is WorldLootPickup ? ActorAction.Pickup : ActorAction.Interact;
            float duration = cue != null ? cue.EmbodiedDuration :
                bodyAction == ActorAction.Pickup ? .52f : .38f;

            interactionIsPickup = bodyAction == ActorAction.Pickup;
            interactionUntil = Time.time + duration;
            Transform focusTarget = cue != null ? cue.EmbodiedFocusTarget : null;
            if (embodiment) embodiment.TriggerAction(bodyAction, duration, focusTarget);
        }

        void OnWeaponFired()
        {
            if (!Weapon) return;
            if (!Weapon.LastShotAudioHandled && bus != null)
                bus.FxAt(save.rifleEquipped ? "Rifle" : "Pistol",
                    Weapon.AudioOriginPosition, 60f, transform);
            fireUntil = Time.time + .16f;
            Snapshot();
        }

        void OnWeaponReloadStarted()
        {
            if (Weapon && !Weapon.LastReloadAudioHandled && bus != null)
                bus.FxAt("Reload", transform.position, 20f, transform);
        }

        void OnBrainShot(Vector3 position)
        {
            Line(position);
            if (npcWeaponAnimator && rifle)
                npcWeaponAnimator.OnShot(rifle.RoundsPerMinute, rifle.Recoil);
            fireUntil = Time.time + .16f;
        }

        void OnEnemyDied()
        {
            if (enemyHitCollider) enemyHitCollider.enabled = false;
            if (agent) agent.enabled = false;
            if (!persistCampaignState)
                return;

            AdventureSaveSystem saveSystem = AdventureSaveSystem.Instance;
            if (!saveSystem || string.IsNullOrWhiteSpace(enemyPatrolId))
                return;

            string[] ids = saveSystem.Current.clearedPatrolIds ?? Array.Empty<string>();
            if (Array.IndexOf(ids, enemyPatrolId) >= 0)
                return;

            Array.Resize(ref ids, ids.Length + 1);
            ids[ids.Length - 1] = enemyPatrolId;
            saveSystem.Current.clearedPatrolIds = ids;
            AdventureSaveSystem.SaveCurrentImmediate();
        }

        void Update()
        {
            if ((!rig && !animatorRig) || Time.timeScale==0) return;
            if (tracer.enabled&&Time.time>tracerOff)tracer.enabled=false;
            if (Brain && animatorRig && animatorRig.runtimeAnimatorController)
            {
                EnsureEnemyAnimatorBinding();
                EnemyAnimatorBinding.Apply(ref enemyAnimatorRig, Brain.Intent,
                    !Health || !Health.IsAlive, Brain.SuppressionIntensity);
                UpdateEnemyAnimatorLod();
            }
            if (Brain && embodiment)
            {
                float threat = Brain.Alerted ? 0.86f :
                    Brain.Suspicious ? 0.42f :
                    Brain.Investigating ? 0.26f : 0f;
                if (threat > 0f)
                    embodiment.SetThreatLevel(threat, 0.35f);
            }
            string next="Idle";
            float speed=movement?movement.GroundSpeed:agent&&agent.enabled?agent.velocity.magnitude:0f;
            if (npcWeaponAnimator)
            {
                npcWeaponAnimator.SetLocomotionSpeed(speed);
                npcWeaponAnimator.SetAiming(Brain && Brain.Alerted);
            }
            if(agent&&Brain&&Brain.enabled&&speed>.1f&&Brain.PlayerDistance<11f)
            {
                stepDistance+=speed*Time.deltaTime;
                if(stepDistance>.88f){stepDistance=0f;bus.Footfall(transform.position,speed,false,Brain.Pan,true,transform);}
            }
            if(!Health.IsAlive)next="Fall";
            else if (Time.time<hitUntil)next="Hit";
            else if (body)
            {
                var control=MobileInputService.Instance;
                bool moving=speed>.23f;
                bool forcedCrouch = !control.CrouchToggle && body.height < 1.8f && !CanStand();
                control.SetForcedCrouch(forcedCrouch);
                bool crouched = control.Crouch;
                body.height = crouched ? 1.23f : 1.87f;
                body.center = Vector3.up * (body.height * .5f + .005f);
                if(Weapon.IsReloading)next="Reload";
                else if(Time.time<swapUntil)next="Swap";
                else if(Time.time<useUntil)next="Use";
                else if(Time.time<interactionUntil)next=interactionIsPickup?"Pickup":"Use";
                else if(!body.isGrounded && Mathf.Abs(body.velocity.y)>.36f)next="Jump";
                else if(Time.time<landUntil)next="Land";
                else if(crouched)next=moving?"Stalk":"Low";
                else if(!moving&&Time.time<fireUntil)next="Fire";
                else if(control.AimHeld||control.FireHeld)next=moving?"Strafe":"Aim";
                else if(moving)next=control.SprintHeld?"Run":"Walk";
            }
            else if(Brain)
            {
                if (Brain.Suppressed) next="Hit";
                else if(Brain.Searching) next="Search";
                else if(Brain.Suspicious || Brain.Investigating) next="Listen";
                else if(Brain.RoutinePaused) next=Brain.RoutineAnimation;
                else next=Brain.InCover&&!Brain.Peeking?(speed>.12f?"Stalk":"Low"):
                    Brain.Alerted?(Brain.MovingTactically||speed>.12f?"Walk":"Aim"):
                    speed>.03f?"Walk":"Look";
            }

            if (Brain && !body && animatorRig && animatorRig.runtimeAnimatorController)
            {
                EnsureEnemyAnimatorBinding();
                next = EnemyAnimatorBinding.ResolveAnimationName(enemyAnimatorRig.StateMask,
                    enemyAnimatorRig.ParameterMask, Brain.Intent, !Health || !Health.IsAlive, Brain.Suppressed,
                    Brain.Searching, Brain.Suspicious, Brain.Investigating,
                    Brain.InCover, Brain.Peeking, Brain.RoutinePaused, Brain.RoutineAnimation);
            }

            if(embodiment)
            {
                ActorAction action = next switch {
                    "Run" => ActorAction.Run,
                    "Walk" or "Strafe" => ActorAction.Walk,
                    "Stalk" or "Low" => ActorAction.Crouch,
                    "Aim" => ActorAction.Alert,
                    "Listen" => ActorAction.Listen,
                    "Search" => ActorAction.Search,
                    "Fire" or "Reload" or "Swap" => ActorAction.Idle,
                    "Pickup" => ActorAction.Pickup,
                    "Use" => ActorAction.Interact,
                    "Jump" => ActorAction.Jump,
                    "Land" => ActorAction.Land,
                    "Hit" => ActorAction.Hit,
                    "Fall" => ActorAction.Dead,
                    _ => ActorAction.Idle
                };
                if (Brain)
                {
                    float awareness = Brain.Alerted ? 0.88f :
                        Brain.Searching ? 0.68f :
                        Brain.Suspicious ? 0.54f :
                        Brain.Investigating ? 0.44f :
                        Brain.InCover ? 0.3f : 0.12f;
                    embodiment.SetNarrativeTone(awareness,
                        Brain.Alerted ? 0.68f : 0.22f);
                }
                else if (body && string.Equals(modelName, "Ajax", StringComparison.OrdinalIgnoreCase))
                {
                    // Ajax gets a restrained, player-driven neuromotor undertone:
                    // exertion and accumulated injury affect posture, not mesh shape.
                    float injury = Health != null
                        ? 1f - Mathf.Clamp01(Health.CurrentHealth / Mathf.Max(1f, Health.MaximumHealth))
                        : 0f;
                    float exertion = Mathf.Clamp01(speed / 4.8f);
                    float tension = Mathf.Clamp01(0.14f + injury * 0.48f + exertion * 0.10f);
                    float confidence = Mathf.Clamp01(0.82f - injury * 0.42f - exertion * 0.06f);
                    embodiment.SetNarrativeTone(tension, confidence);
                }
                embodiment.SetAction(action);
            }

            if (rig)
            {
                string animationName=next;
                AnimationState state=rig[animationName];
                if(state==null)
                {
                    animationName=next=="Run"||next=="Stalk"||next=="Strafe" ? "Walk" :
                        next=="Pickup" ? "Use" :
                        next=="Listen"||next=="Search" ? (speed>.12f?"Walk":"Idle") :
                        next=="Swap"||next=="Land" ? "Idle" :
                        next=="Fire" ? "Aim" : "Idle";
                    state=rig[animationName];
                }
                if(state==null)return;
                if(next=="Walk"||next=="Run"||next=="Stalk"||next=="Strafe"||
                    ((next=="Listen"||next=="Search")&&speed>.12f))
                {
                    float stride=movement?movement.Stride:.88f;
                    state.speed=Mathf.Clamp(state.length*speed/(stride*2f),.52f,1.6f);
                }
                if(next=="Reload"&&Weapon.CurrentWeapon)
                    state.speed=state.length/Mathf.Max(.1f,Weapon.CurrentWeapon.ReloadSeconds);
                if(playing==animationName)return;
                state.time=0f;
                rig.CrossFade(animationName,next=="Fire"||next=="Land"?.05f:.14f);
                playing=animationName;
            }
            else if (animatorRig && animatorRig.runtimeAnimatorController)
            {
                string animatorState = ResolveAnimatorState(next);
                if (!string.IsNullOrEmpty(animatorState) && playing != animatorState)
                {
                    animatorRig.speed = next=="Walk" || next=="Run" || next=="Stalk" || next=="Strafe"
                        ? Mathf.Clamp(speed / (next=="Run" ? 4.8f : 2.2f), .65f, 1.35f)
                        : 1f;
                    animatorRig.CrossFadeInFixedTime(animatorState,
                        next=="Fire"||next=="Land"?.05f:.14f);
                    playing = animatorState;
                }
            }
        }
        bool CanStand()
        {
            if (!body) return true;
            const float standingHeight = 1.87f;
            float radius = Mathf.Max(.05f, body.radius - .02f);
            float halfSegment = Mathf.Max(0f, standingHeight * .5f - radius);
            Vector3 center = transform.position + Vector3.up * (standingHeight * .5f + .005f);
            Vector3 bottom = center - Vector3.up * halfSegment;
            Vector3 top = center + Vector3.up * halfSegment;
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, standCheckHits,
                ~0, QueryTriggerInteraction.Ignore);
            if (count >= standCheckHits.Length) return false;

            for (int i = 0; i < count; i++)
            {
                Collider hit = standCheckHits[i];
                if (!hit || hit == body || hit.transform == transform ||
                    hit.transform.IsChildOf(transform) || hit.isTrigger)
                    continue;
                return false;
            }
            return true;
        }

    }
}