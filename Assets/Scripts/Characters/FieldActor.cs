using UnityEngine;
using UnityEngine.AI;
using DeadEarth.Combat;
using DeadEarth.Input;
using DeadEarth.World;
using DeadEarth.Progression;
using DeadEarth.Survival;
using DeadEarth.Inventory;
using DeadEarth.Audio;
using System;

namespace DeadEarth.Characters
{
    public sealed class FieldActor : MonoBehaviour
    {
        private static readonly int GroundSpeedParameter = Animator.StringToHash("GroundSpeed");
        private static readonly int LocomotionPhaseParameter = Animator.StringToHash("LocomotionPhase");
        private static readonly int LocomotionStateHash = Animator.StringToHash("Locomotion");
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
        float useUntil,hitUntil,landUntil,swapUntil,fireUntil,stepDistance,interactionUntil;
        bool interactionIsPickup;
        float footstepPan=.15f;
        bool leftFootContactNext = true;
        bool reloadCuePending;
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
        ActorEnvironmentProbe environmentProbe;
        float tracerOff;
        bool actorInitialized;
        bool actorEventsSubscribed;
        bool isEnemyActor;
        Collider enemyHitCollider;
        string enemyPatrolId = string.Empty;
        AdventureSaveData save => AdventureSaveSystem.Instance.Current;

        private void OnEnable()
        {
            SubscribeRuntimeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeRuntimeEvents();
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
            if (IsAjaxCharacter(modelName))
                AjaxVisualQualityProfile.Apply(visual, qualityLevel);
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

        string ResolveAnimatorState(string requested)
        {
            if (!animatorRig || !animatorRig.runtimeAnimatorController) return null;

            // The currently staged CC0 library contains dedicated pistol handling, not a
            // verified rifle stance. Never drive the primary rifle with pistol pose clips.
            bool sidearmEquipped = !save.rifleEquipped;
            string[] candidates = requested switch
            {
                "Idle" or "Walk" or "Run" or "Sprint" =>
                    new[] { "Locomotion", requested, "Idle", "Walk" },
                "Stalk" => new[] { "Stalk", "Crouch", "Walk", "Idle" },
                "Strafe" => new[] { "Strafe", "Walk", "Idle" },
                "Pickup" => new[] { "Pickup", "Use", "Idle" },
                "Listen" or "Search" => new[] { "Listen", "Search", "Idle", "Walk" },
                "Swap" => new[] { "Equip", "Idle" },
                "Land" => new[] { "Land", "Idle" },
                "Fire" => sidearmEquipped
                    ? new[] { "Fire", "Aim", "Idle" }
                    : new[] { "Idle", "Walk" },
                "Aim" => sidearmEquipped
                    ? new[] { "Aim", "Idle", "Walk" }
                    : new[] { "Idle", "Walk" },
                "Reload" => sidearmEquipped
                    ? new[] { "Reload", "Idle" }
                    : new[] { "Idle" },
                "Low" => new[] { "Crouch", "Low", "Idle" },
                "Fall" => new[] { "Fall", "Death", "Idle" },
                _ => new[] { requested, "Idle", "Walk" }
            };
            foreach (string candidate in candidates)
                if (animatorRig.HasState(0, Animator.StringToHash(candidate))) return candidate;
            return null;
        }

        static bool IsAjaxCharacter(string name)
        {
            return string.Equals(name, "Ajax", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(name, "AjaxRigged", StringComparison.OrdinalIgnoreCase);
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
            MigrateLegacyMedicalChoiceToPhysicalInventory();
            Survival = gameObject.AddComponent<SurvivalSystem>();
            Survival.Bind(this, Inventory, Health, embodiment);
            InventoryPanel = gameObject.AddComponent<FieldInventoryPanel>();
            InventoryPanel.Bind(this);

            ar.SetActive(false);
            handgun=models.Spawn(VisualName(sidearm),mount);ApplyVisualCalibration(handgun,sidearm);handgun.SetActive(false);
            body=gameObject.AddComponent<CharacterController>();body.radius=.32f;body.height=1.87f;body.center=Vector3.up*.94f;
            movement=gameObject.AddComponent<ThirdPersonExplorer>();movement.SetCamera(camera.transform);
            embodiment.Bind(skeletonRoot,body,null,movement,Health,modelName,actorSpecies);
            if (!GetComponent<NeuroBodyAudio>()) gameObject.AddComponent<NeuroBodyAudio>();
            embodiment.SetLookTarget(view.transform);
            if (IsAjaxCharacter(modelName))
                embodiment.SetNarrativeTone(0.16f, 0.82f);
            Probe=gameObject.AddComponent<InteractionProbe>();Probe.SetView(view);
            Weapon=gameObject.AddComponent<WeaponController>();
            RefreshNeuroBodyInputs();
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
            RefreshNeuroBodyInputs();
        }

        void MigrateLegacyMedicalChoiceToPhysicalInventory()
        {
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
            if (Inventory == null || AdventureSaveSystem.Instance == null)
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
            AdventureSaveSystem saveSystem = AdventureSaveSystem.Instance;
            if (saveSystem == null || Health == null || !Health.IsAlive)
                return;

            AdventureSaveData data = saveSystem.Current;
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
            embodiment.SetLookTarget(target);
            Brain=gameObject.AddComponent<EnemyCombatBrain>();
            var barrel=new GameObject("Barrel").transform;barrel.SetParent(transform,false);barrel.localPosition=new Vector3(.21f,1.39f,.62f);
            Brain.Configure(target,posts,barrel,modelName=="Warden",squad,setup.id,profile,missionStage);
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

        private void ConsiderQuadrupedFoot(
            ActorBone bone, ref bool found, ref NaisFootContactSample best)
        {
            Transform foot = embodiment.GetMappedBone(bone);
            if (!NaisFootContactSampler.TrySample(
                transform, foot, ActorSpecies.Quadruped, out NaisFootContactSample candidate))
                return;

            if (!found || candidate.FootToSurfaceMeters < best.FootToSurfaceMeters)
            {
                best = candidate;
                found = true;
            }
        }

        bool TryResolveFootContact(bool preferredLeft, out NaisFootContactSample sample)
        {
            sample = default;
            if (!embodiment) return false;

            if (embodiment.Species == ActorSpecies.Quadruped)
            {
                bool found = false;
                ConsiderQuadrupedFoot(ActorBone.FrontLeftFoot, ref found, ref sample);
                ConsiderQuadrupedFoot(ActorBone.FrontRightFoot, ref found, ref sample);
                ConsiderQuadrupedFoot(ActorBone.HindLeftFoot, ref found, ref sample);
                ConsiderQuadrupedFoot(ActorBone.HindRightFoot, ref found, ref sample);
                return found;
            }

            Transform preferred = embodiment.GetFootBone(preferredLeft);
            Transform alternate = embodiment.GetFootBone(!preferredLeft);
            bool preferredValid = NaisFootContactSampler.TrySample(
                transform, preferred, embodiment.Species, out NaisFootContactSample preferredSample);
            bool alternateValid = NaisFootContactSampler.TrySample(
                transform, alternate, embodiment.Species, out NaisFootContactSample alternateSample);

            if (preferredValid && alternateValid)
                sample = preferredSample.FootToSurfaceMeters <= alternateSample.FootToSurfaceMeters + 0.035f
                    ? preferredSample : alternateSample;
            else if (preferredValid) sample = preferredSample;
            else if (alternateValid) sample = alternateSample;
            else return false;
            return true;
        }

        void EmitFootfall(float speed, bool quiet, bool enemy, float pan)
        {
            bool preferredLeft = leftFootContactNext;
            leftFootContactNext = !leftFootContactNext;
            Vector3 contact = transform.position + Vector3.up * 0.08f;
            string surface = null;
            float loudnessScale = 1f;

            bool hasSemanticFoot = embodiment &&
                (embodiment.GetFootBone(true) || embodiment.GetFootBone(false));
            if (hasSemanticFoot)
            {
                if (!TryResolveFootContact(preferredLeft, out NaisFootContactSample sample))
                    return;
                contact = sample.Position;
                surface = sample.SurfaceId;
                loudnessScale = sample.LoudnessScale;
            }

            ActorPhysiologySnapshot physiology = embodiment ? embodiment.Physiology : default;
            float physiologyEnergyScale = embodiment
                ? NaisFootstepDynamics.FoleyEnergyScale(physiology) : 1f;
            float physiologyHearingScale = embodiment
                ? NaisFootstepDynamics.HearingRadiusScale(physiology) : 1f;
            float foleyLoudnessScale = loudnessScale * physiologyEnergyScale;

            if (bus != null)
                bus.Footfall(contact, speed, quiet, pan, enemy, transform, surface, foleyLoudnessScale);

            float baseRadius = enemy
                ? Mathf.Lerp(2.5f, 13f, Mathf.Clamp01(speed / 4.8f))
                : movement ? movement.FootstepNoiseRadius
                : quiet ? 2f : Mathf.Lerp(7f, 15f, Mathf.Clamp01(speed / 4.8f));
            float audibleRadius = Mathf.Clamp(
                baseRadius * loudnessScale * physiologyHearingScale, 0.5f, 35f);
            PerceptionNoiseBus.Emit(contact, audibleRadius, transform, AcousticStimulusKind.Footstep);
        }

        void OnMovementStepped()
        {
            if (!movement || !movement.IsGrounded) return;
            footstepPan = -footstepPan;
            MobileInputService input = MobileInputService.Instance;
            EmitFootfall(movement.GroundSpeed, input && input.Crouch, false, footstepPan);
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

        private void ResolveReloadCueFallback()
        {
            if (!Weapon)
            {
                reloadCuePending = false;
                return;
            }
            if (!Weapon.StartReloadAudio() && bus != null)
                bus.FxAt("Reload", transform.position, 20f, transform);
            reloadCuePending = false;
        }

        void OnWeaponReloadStarted()
        {
            reloadCuePending = true;
            if (!rig && (!animatorRig || !animatorRig.runtimeAnimatorController))
                ResolveReloadCueFallback();
        }

        void OnWeaponFired()
        {
            if (!Weapon) return;
            if (!Weapon.LastShotAudioHandled && bus != null)
                bus.FxAt(save.rifleEquipped ? "Rifle" : "Pistol",
                    Weapon.AudioOriginPosition, 60f, transform);
            fireUntil = Time.time + .16f;
            if (embodiment)
                embodiment.TriggerAction(ActorAction.Fire, 0.13f);
            Snapshot();
        }

        void OnBrainShot(Vector3 position)
        {
            Line(position);
            fireUntil = Time.time + .16f;
        }

        void OnEnemyDied()
        {
            if (enemyHitCollider) enemyHitCollider.enabled = false;
            if (agent) agent.enabled = false;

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
            if(agent&&Brain&&Brain.enabled&&speed>.1f&&Brain.PlayerDistance<11f)
            {
                stepDistance+=speed*Time.deltaTime;
                float enemyStride = 0.88f * (embodiment
                    ? NaisFootstepDynamics.EffectiveStrideScale(embodiment.Physiology) : 1f);
                if(stepDistance>enemyStride){stepDistance-=enemyStride;EmitFootfall(speed,false,true,Brain.Pan);}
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
                else if(moving)next=control.SprintHeld?(animatorRig?"Sprint":"Run"):"Walk";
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

            if(embodiment)
            {
                ActorAction action = next switch {
                    "Run" or "Sprint" => ActorAction.Run,
                    "Walk" or "Strafe" => ActorAction.Walk,
                    "Stalk" or "Low" => ActorAction.Crouch,
                    "Aim" => ActorAction.Aim,
                    "Listen" => ActorAction.Listen,
                    "Search" => ActorAction.Search,
                    "Fire" => ActorAction.Fire,
                    "Reload" => ActorAction.Reload,
                    "Swap" => ActorAction.Swap,
                    "Pickup" => ActorAction.Pickup,
                    "Use" => ActorAction.Interact,
                    "Jump" => ActorAction.Jump,
                    "Land" => ActorAction.Land,
                    "Hit" => ActorAction.Hit,
                    "Fall" => ActorAction.Dead,
                    _ => ActorAction.Idle
                };
                MobileInputService actionInput = MobileInputService.Instance;
                if (body && actionInput && actionInput.AimHeld &&
                    (!Weapon || !Weapon.IsReloading))
                    action = ActorAction.Aim;
                embodiment.SetWeaponReloadProgress(
                    Weapon && Weapon.IsReloading ? Weapon.ReloadProgress : 0f);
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
                else if (body && IsAjaxCharacter(modelName))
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
                if (state == null)
                {
                    if (next == "Reload" && Weapon && reloadCuePending)
                        ResolveReloadCueFallback();
                    return;
                }
                if(next=="Walk"||next=="Run"||next=="Stalk"||next=="Strafe"||
                    ((next=="Listen"||next=="Search")&&speed>.12f))
                {
                    float stride=movement?movement.Stride:.88f;
                    state.speed=Mathf.Clamp(state.length*speed/(stride*2f),.52f,1.6f);
                }
                if (next == "Reload" && animationName == "Reload" && Weapon && Weapon.CurrentWeapon)
                    state.speed = state.length / Mathf.Max(0.01f, Weapon.ReloadDurationSeconds);
                if (playing != animationName)
                {
                    state.time = 0f;
                    rig.CrossFade(animationName, next == "Fire" || next == "Land" ? 0.05f : 0.14f);
                    playing = animationName;
                }
                if (next == "Reload" && animationName == "Reload" &&
                    Weapon && Weapon.IsReloading && state.length > 0.001f && state.speed > 0.001f)
                {
                    Weapon.ReportReloadAnimationProgress(
                        Mathf.Clamp01(state.time / state.length),
                        state.speed * Time.timeScale / state.length,
                        AudioSettings.dspTime);
                }
                if (next == "Reload" && Weapon && reloadCuePending && !Weapon.ReloadAudioStarted)
                {
                    double targetDspTime = AudioSettings.dspTime;
                    if (animationName == "Reload" && state.length > 0.001f && state.speed > 0.001f)
                    {
                        NaisTemporalMath.TryPredictOneShotMarkerDspTime(
                            Mathf.Clamp01(state.time / state.length),
                            state.speed * Time.timeScale / state.length,
                            0.02f, AudioSettings.dspTime, out targetDspTime);
                    }
                    if (!Weapon.StartReloadAudio(targetDspTime) && bus != null)
                        bus.FxAt("Reload", transform.position, 20f, transform);
                    reloadCuePending = false;
                }
            }
            else if (animatorRig && animatorRig.runtimeAnimatorController)
            {
                string animatorState = ResolveAnimatorState(next);
                if (!string.IsNullOrEmpty(animatorState))
                {
                    if (animatorRig.HasState(0, LocomotionStateHash))
                    {
                        float phase = movement
                            ? movement.LocomotionPhase
                            : embodiment ? embodiment.GaitPhaseNormalized : 0f;
                        float blendSpeed = movement
                            ? movement.MeasuredGroundSpeed
                            : speed;
                        animatorRig.SetFloat(GroundSpeedParameter, Mathf.Max(0f, blendSpeed));
                        animatorRig.SetFloat(LocomotionPhaseParameter, Mathf.Clamp01(phase));
                    }

                    if (animatorState == "Locomotion")
                    {
                        // This state reads an external normalized gait clock. Applying
                        // another Animator speed scale would double-advance the cycle.
                        animatorRig.speed = 1f;
                    }
                    else if (CharacterAnimationTuning.IsLocomotionState(animatorState))
                    {
                        // Keep the Ajax cadence controller live while NAIS adds foot-contact
                        // and DSP timing; never freeze locomotion rate at state-entry time.
                        animatorRig.speed = CharacterAnimationTuning.CalculatePlaybackRate(
                            speed, CharacterAnimationTuning.ReferenceSpeedForState(animatorState));
                    }
                    else if (animatorState == "Reload" && Weapon && Weapon.IsReloading)
                    {
                        AnimatorStateInfo playbackState = animatorRig.IsInTransition(0)
                            ? animatorRig.GetNextAnimatorStateInfo(0)
                            : animatorRig.GetCurrentAnimatorStateInfo(0);
                        float reloadAnimationClockScale =
                            animatorRig.updateMode == AnimatorUpdateMode.UnscaledTime ? Time.timeScale : 1f;
                        animatorRig.speed = playbackState.IsName(animatorState)
                            ? Mathf.Clamp(playbackState.length * reloadAnimationClockScale /
                                Weapon.ReloadDurationSeconds, 0.55f, 1.65f)
                            : 1f;
                    }
                    else
                    {
                        animatorRig.speed = 1f;
                    }

                    if (playing != animatorState)
                    {
                        animatorRig.CrossFadeInFixedTime(animatorState,
                            next == "Fire" || next == "Land" ? 0.05f : 0.14f);
                        playing = animatorState;
                    }

                    if (next == "Reload" &&
                        string.Equals(animatorState, "Reload", StringComparison.OrdinalIgnoreCase) &&
                        Weapon && Weapon.IsReloading)
                    {
                        AnimatorStateInfo reloadPlayback = animatorRig.IsInTransition(0)
                            ? animatorRig.GetNextAnimatorStateInfo(0)
                            : animatorRig.GetCurrentAnimatorStateInfo(0);
                        float dspClockScale =
                            animatorRig.updateMode == AnimatorUpdateMode.UnscaledTime ? 1f : Time.timeScale;
                        if (reloadPlayback.IsName(animatorState) &&
                            reloadPlayback.length > 0.001f && animatorRig.speed > 0.001f)
                        {
                            Weapon.ReportReloadAnimationProgress(
                                Mathf.Clamp01(reloadPlayback.normalizedTime),
                                animatorRig.speed * dspClockScale / reloadPlayback.length,
                                AudioSettings.dspTime);
                        }
                    }
                }

                // Reload animation, weapon transaction and Foley all consume the same
                // injury-adjusted duration. If no authored Reload state exists, the cue
                // safely falls back to the earliest scheduler-owned DSP slot.
                if (next == "Reload" && Weapon && reloadCuePending && !Weapon.ReloadAudioStarted)
                {
                    double targetDspTime = AudioSettings.dspTime;
                    if (string.Equals(animatorState, "Reload", StringComparison.OrdinalIgnoreCase))
                    {
                        AnimatorStateInfo audioState = animatorRig.IsInTransition(0)
                            ? animatorRig.GetNextAnimatorStateInfo(0)
                            : animatorRig.GetCurrentAnimatorStateInfo(0);
                        if (audioState.IsName(animatorState) &&
                            audioState.length > 0.001f && animatorRig.speed > 0.001f)
                        {
                            float dspClockScale =
                                animatorRig.updateMode == AnimatorUpdateMode.UnscaledTime ? 1f : Time.timeScale;
                            NaisTemporalMath.TryPredictOneShotMarkerDspTime(
                                audioState.normalizedTime,
                                animatorRig.speed * dspClockScale / audioState.length,
                                0.02f,
                                AudioSettings.dspTime,
                                out targetDspTime);
                        }
                    }

                    if (!Weapon.StartReloadAudio(targetDspTime) && bus != null)
                        bus.FxAt("Reload", transform.position, 20f, transform);
                    reloadCuePending = false;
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