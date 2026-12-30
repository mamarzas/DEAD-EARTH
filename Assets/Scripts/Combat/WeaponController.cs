using System;
using UnityEngine;
using DeadEarth.Input;
using DeadEarth.Characters;
using DeadEarth.Audio;

namespace DeadEarth.Combat
{
    [DefaultExecutionOrder(-300)]
    [DisallowMultipleComponent]
    public sealed class WeaponController : MonoBehaviour
    {
        [Header("Weapon")]
        [SerializeField] private WeaponDefinition weapon;
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform muzzle;
        [SerializeField, Min(0)] private int reserveAmmo = 120;
        [SerializeField] private LayerMask ownerLayers;
        [SerializeField] private Transform ownerRoot;

        [Header("Feedback")]
        [SerializeField] private Transform recoilPivot;
        [SerializeField] private ParticleSystem muzzleFlash;
        [SerializeField] private ParticleSystem impactEffectPrefab;
        [SerializeField] private DeadEarth.Utilities.ObjectPool impactPool;
        [SerializeField] private AudioSource shotAudio;
        [SerializeField] private AudioSource reloadAudio;
        [SerializeField] private LineRenderer tracer;
        [SerializeField, Min(0.01f)] private float tracerDuration = 0.045f;
        [SerializeField, Min(0f)] private float recoilReturnSpeed = 18f;

        private readonly RaycastHit[] raycastBuffer = new RaycastHit[32];
        private int magazineAmmo;
        private float nextShotTime;
        private float currentSpreadBloom;
        private float spreadRecoveryVelocity;
        private float nextTracerHideTime;
        private bool triggerWasHeld;
        private float survivalFatigue;
        private bool reloading;
        private float reloadStartedAt;
        private float reloadDuration;
        private float reloadCommitPoint;
        private bool reloadShellByShell;
        private bool reloadAmmoCommitted;
        private int reloadShellCount;
        private int reloadShellsCommitted;
        private Quaternion recoilBaseRotation;
        private Vector3 recoilBasePosition;
        private Vector3 recoilPositionOffset;
        private Vector3 recoilPositionVelocity;
        private Vector3 recoilRotationOffset;
        private Vector3 recoilRotationVelocity;
        private Vector3 cameraMotionTarget;
        private Vector3 cameraMotionOffset;
        private Vector3 cameraMotionVelocity;
        private Quaternion lastCameraRotation;
        private bool hasCameraRotation;
        private Transform presentationPivot;
        private WeaponMechanicalAnimator mechanicalAnimator;
        private ActorEmbodiment ownerEmbodiment;
        private CharacterAudioEmitter audioEmitter;

        public bool LastShotAudioHandled { get; private set; }
        public bool LastReloadAudioHandled { get; private set; }
        public int MagazineAmmo => magazineAmmo;
        public int ReserveAmmo => reserveAmmo;
        public bool IsReloading => reloading;
        public bool IsAiming { get; private set; }
        public WeaponDefinition CurrentWeapon => weapon;
        public Vector3 AudioOriginPosition => muzzle
            ? muzzle.position
            : transform.position + transform.forward * 0.38f + Vector3.up * 1.28f;
        public void BlockUntil(float time) => nextShotTime = Mathf.Max(nextShotTime, time);
        public void SetSurvivalFatigue(float normalized) => survivalFatigue = Mathf.Clamp01(normalized);
        public event Action<int, int> AmmoChanged;
        public event Action<RaycastHit> HitConfirmed;
        public event Action Fired;
        public event Action ReloadStarted;
        public event Action ReloadFinished;

        private void Awake()
        {
            reserveAmmo = Mathf.Clamp(reserveAmmo, 0, 9999);
            if (!aimCamera) aimCamera = Camera.main;
            ownerEmbodiment = GetComponent<ActorEmbodiment>();
            audioEmitter = CharacterAudioEmitter.Ensure(gameObject);
            if (!ownerRoot) ownerRoot = transform.root;
            if (weapon) magazineAmmo = weapon.MagazineSize;
            if (recoilPivot)
            {
                recoilBasePosition = recoilPivot.localPosition;
                recoilBaseRotation = recoilPivot.localRotation;
            }
            if (tracer) tracer.enabled = false;
            PublishAmmo();
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float dt = Time.deltaTime;
            MobileInputService input = MobileInputService.Instance;
            if (input && weapon && aimCamera)
            {
                IsAiming = input.AimHeld;
                if (mechanicalAnimator)
                {
                    mechanicalAnimator.SetAiming(IsAiming);
                    mechanicalAnimator.SetLocomotionSpeed(ownerEmbodiment ? ownerEmbodiment.GroundSpeed : 0f);
                }
                UpdateCameraMotion(dt);
                if (input.ConsumeReload()) BeginReload();

                bool held = input.FireHeld;
                if (held && (!triggerWasHeld || weapon.Mode == FireMode.Automatic))
                    TryFire();
                triggerWasHeld = held;

                currentSpreadBloom = Mathf.SmoothDamp(currentSpreadBloom, 0f,
                    ref spreadRecoveryVelocity, Mathf.Max(0.03f, weapon.SpreadRecoverySeconds));
            }
            else
            {
                IsAiming = false;
                if (mechanicalAnimator)
                {
                    mechanicalAnimator.SetAiming(false);
                    mechanicalAnimator.SetLocomotionSpeed(ownerEmbodiment ? ownerEmbodiment.GroundSpeed : 0f);
                }
                triggerWasHeld = false;
                UpdateCameraMotion(dt);
            }

            // All transform-driving channels update before MechanicalAnimator (-200),
            // WeaponHandlingRig (-100), and RigBuilder's default Update synchronization.
            AdvanceReloadTimeline();
            AdvanceHandlingDynamics(dt);
        }

        private void AdvanceHandlingDynamics(float dt)
        {
            if (!recoilPivot || dt <= 0f) return;
            recoilPositionOffset = WeaponHandlingMath.StepSecondOrder(
                recoilPositionOffset, Vector3.zero, ref recoilPositionVelocity, 6.2f, 0.82f, dt);
            recoilRotationOffset = WeaponHandlingMath.StepSecondOrder(
                recoilRotationOffset, Vector3.zero, ref recoilRotationVelocity, 4.8f, 0.68f, dt);
            cameraMotionOffset = WeaponHandlingMath.StepSecondOrder(
                cameraMotionOffset, cameraMotionTarget, ref cameraMotionVelocity, 7.2f, 0.88f, dt);

            if (weapon)
            {
                recoilRotationOffset.x = Mathf.Clamp(recoilRotationOffset.x,
                    -weapon.MaximumRecoil, weapon.MaximumRecoil);
                recoilRotationOffset.y = Mathf.Clamp(recoilRotationOffset.y,
                    -weapon.MaximumRecoil, weapon.MaximumRecoil);
            }

            recoilPivot.localPosition = recoilBasePosition + recoilPositionOffset;
            recoilPivot.localRotation = recoilBaseRotation *
                Quaternion.Euler(recoilRotationOffset + cameraMotionOffset);
        }

        private void LateUpdate()
        {
            if (tracer && tracer.enabled && Time.time >= nextTracerHideTime)
                tracer.enabled = false;
        }

        private void UpdateCameraMotion(float dt)
        {
            if (!aimCamera || dt <= 0.0001f)
            {
                cameraMotionTarget = Vector3.zero;
                return;
            }

            Quaternion current = aimCamera.transform.rotation;
            if (!hasCameraRotation)
            {
                lastCameraRotation = current;
                hasCameraRotation = true;
                return;
            }

            Quaternion delta = current * Quaternion.Inverse(lastCameraRotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            lastCameraRotation = current;

            Vector3 localAngularVelocity = transform.root.InverseTransformDirection(axis * (angle / dt));
            float aimScale = IsAiming ? 0.42f : 1f;
            cameraMotionTarget = new Vector3(
                -localAngularVelocity.y * 0.014f,
                -localAngularVelocity.x * 0.018f,
                -localAngularVelocity.z * 0.005f) * aimScale;
            cameraMotionTarget.x = Mathf.Clamp(cameraMotionTarget.x, -3.2f, 3.2f);
            cameraMotionTarget.y = Mathf.Clamp(cameraMotionTarget.y, -4.0f, 4.0f);
            cameraMotionTarget.z = Mathf.Clamp(cameraMotionTarget.z, -2.0f, 2.0f);
        }

        public void Configure(WeaponDefinition definition, Camera cameraOverride = null)
        {
            reloading = false;
            reloadDuration = 0f;
            reloadShellCount = reloadShellsCommitted = 0;
            reloadShellByShell = reloadAmmoCommitted = false;
            if (mechanicalAnimator) mechanicalAnimator.CancelReload();
            weapon = definition;
            if (cameraOverride) aimCamera = cameraOverride;
            magazineAmmo = weapon ? weapon.MagazineSize : 0;
            triggerWasHeld = false;
            currentSpreadBloom = 0f;
            PublishAmmo();
        }

        public bool AddReserveAmmo(int amount)
        {
            if (amount <= 0) return false;
            reserveAmmo = Mathf.Min(9999, reserveAmmo + Mathf.Min(amount, 9999));
            PublishAmmo();
            return true;
        }

        public void Equip(WeaponDefinition definition, Camera view, int clip, int reserve)
        {
            Configure(definition, view);
            magazineAmmo = Mathf.Clamp(clip, 0, definition.MagazineSize);
            reserveAmmo = Mathf.Clamp(reserve, 0, 9999);
            PublishAmmo();
        }

        public void BindVisuals(Transform weaponRoot, LineRenderer tracerOverride = null)
        {
            if (!weaponRoot) return;

            presentationPivot = weaponRoot.Find("WeaponPresentationPivot");
            if (!presentationPivot)
            {
                presentationPivot = new GameObject("WeaponPresentationPivot").transform;
                presentationPivot.SetParent(weaponRoot, false);
                for (int i = weaponRoot.childCount - 1; i >= 0; i--)
                {
                    Transform child = weaponRoot.GetChild(i);
                    if (child != presentationPivot)
                        child.SetParent(presentationPivot, true);
                }
            }

            recoilPivot = presentationPivot;
            recoilBasePosition = presentationPivot.localPosition;
            recoilBaseRotation = presentationPivot.localRotation;
            recoilPositionOffset = recoilPositionVelocity = Vector3.zero;
            recoilRotationOffset = recoilRotationVelocity = Vector3.zero;
            cameraMotionOffset = cameraMotionVelocity = cameraMotionTarget = Vector3.zero;
            hasCameraRotation = false;
            if (tracerOverride) tracer = tracerOverride;
            if (tracer) tracer.enabled = false;

            mechanicalAnimator = presentationPivot.GetComponent<WeaponMechanicalAnimator>();
            if (!mechanicalAnimator)
                mechanicalAnimator = presentationPivot.gameObject.AddComponent<WeaponMechanicalAnimator>();
            mechanicalAnimator.Configure(presentationPivot, weapon ? weapon.Id : string.Empty, true);

            WeaponHandlingRig handlingRig = GetComponent<WeaponHandlingRig>();
            if (handlingRig)
                handlingRig.BindWeapon(mechanicalAnimator.ActionRoot, weapon ? weapon.Id : string.Empty);

            muzzle = FindMuzzle(weaponRoot);
            if (!muzzle)
            {
                Transform fallback = weaponRoot.Find("RuntimeMuzzle");
                if (!fallback)
                {
                    GameObject marker = new GameObject("RuntimeMuzzle");
                    fallback = marker.transform;
                    fallback.SetParent(presentationPivot ? presentationPivot : weaponRoot, false);
                }

                float forwardOffset = weapon && weapon.MuzzleForwardOffset > 0f
                    ? weapon.MuzzleForwardOffset
                    : weapon && weapon.Id == "K9" ? 0.34f : 0.62f;
                fallback.localPosition = new Vector3(0f, 0f, forwardOffset);
                fallback.localRotation = Quaternion.identity;
                muzzle = fallback;
            }

            muzzleFlash = weaponRoot.GetComponentInChildren<ParticleSystem>(true);
            if (mechanicalAnimator)
                mechanicalAnimator.SetEquipTarget(1f, 0.38f);
        }

        public void PlayEquipAnimation()
        {
            if (mechanicalAnimator)
                mechanicalAnimator.SetEquipTarget(1f, 0.38f);
        }

        private static Transform FindMuzzle(Transform root)
        {
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                string name = children[i].name.Replace("_", "").Replace("-", "")
                    .ToLowerInvariant();
                if (name.Contains("muzzle") || name == "barrelend" || name == "barreltip")
                    return children[i];
            }
            return null;
        }

        public void BeginReload()
        {
            if (!weapon || reloading || magazineAmmo >= weapon.MagazineSize || reserveAmmo <= 0)
                return;

            reloading = true;
            LastReloadAudioHandled = RouteAudioSource(
                reloadAudio, AudioBusId.PLAYER_FOLEY, AudioSoundProfile.Interaction, 22f,
                transform.position + transform.forward * 0.22f + Vector3.up * 1.25f);
            if (!LastReloadAudioHandled && reloadAudio)
            {
                reloadAudio.Play();
                LastReloadAudioHandled = true;
            }
            ReloadStarted?.Invoke();

            ActorPhysiologySnapshot bodyState = ownerEmbodiment
                ? ownerEmbodiment.Physiology : default;
            float reloadPenalty = bodyState.RightArmInjury * 0.55f +
                bodyState.LeftArmInjury * 0.28f + bodyState.MuscleFatigue * 0.14f +
                survivalFatigue * 0.24f;
            reloadDuration = WeaponHandlingMath.QuantizeCentisecond(
                Mathf.Max(0.10f, weapon.ReloadSeconds * (1f + reloadPenalty)));
            if (!WeaponHandlingMath.IsFinite(reloadDuration) || reloadDuration <= 0f)
                reloadDuration = Mathf.Max(0.10f, weapon.ReloadSeconds);

            reloadShellByShell = mechanicalAnimator && mechanicalAnimator.Profile.ShellByShell;
            reloadShellCount = reloadShellByShell
                ? Mathf.Min(weapon.MagazineSize - magazineAmmo, reserveAmmo) : 0;
            reloadShellsCommitted = 0;
            reloadAmmoCommitted = false;
            reloadCommitPoint = mechanicalAnimator
                ? mechanicalAnimator.Profile.MagazineCommitPoint : 0.82f;
            reloadStartedAt = Time.time;

            if (mechanicalAnimator) mechanicalAnimator.BeginReload(reloadShellCount);
        }

        /// <summary>
        /// Advances reload state in WeaponController.Update so the mechanical animation,
        /// hand IK target and ammo commit share the same frame and centisecond timeline.
        /// This avoids coroutine scheduling after the Animation Rigging scene-sync phase.
        /// </summary>
        private void AdvanceReloadTimeline()
        {
            if (!reloading) return;
            if (!weapon)
            {
                if (mechanicalAnimator) mechanicalAnimator.CancelReload();
                reloading = false;
                return;
            }

            float elapsed = Mathf.Clamp(Time.time - reloadStartedAt, 0f, reloadDuration);
            float eventTime = WeaponHandlingMath.QuantizeCentisecond(elapsed);
            float progress = Mathf.Clamp01(eventTime / Mathf.Max(0.01f, reloadDuration));
            if (mechanicalAnimator)
                mechanicalAnimator.SetReloadProgress(progress, reloadShellCount);

            if (reloadShellByShell)
            {
                while (reloadShellsCommitted < reloadShellCount)
                {
                    // Match each shell's ammunition commit to the insertion phase
                    // of that shell's repeating hand cycle (72% of its local phase).
                    float shellCommitPoint = (reloadShellsCommitted + 0.72f) /
                        Mathf.Max(1f, reloadShellCount);
                    if (progress < shellCommitPoint) break;
                    if (!CommitReloadShell())
                    {
                        reloadShellsCommitted = reloadShellCount;
                        break;
                    }
                    reloadShellsCommitted++;
                }
            }
            else if (!reloadAmmoCommitted && progress >= reloadCommitPoint)
            {
                CommitReloadAmmo();
                reloadAmmoCommitted = true;
            }

            if (elapsed < reloadDuration) return;

            if (reloadShellByShell)
            {
                // Final safety: a frame boundary may have crossed a centisecond marker.
                while (reloadShellsCommitted < reloadShellCount)
                {
                    if (!CommitReloadShell()) break;
                    reloadShellsCommitted++;
                }
            }
            else if (!reloadAmmoCommitted)
            {
                CommitReloadAmmo();
                reloadAmmoCommitted = true;
            }

            if (mechanicalAnimator) mechanicalAnimator.EndReload();
            reloading = false;
            reloadStartedAt = reloadDuration = 0f;
            PublishAmmo();
            ReloadFinished?.Invoke();
        }

        private void CommitReloadAmmo()
        {
            if (!weapon) return;
            int loaded = Mathf.Min(weapon.MagazineSize - magazineAmmo, reserveAmmo);
            magazineAmmo += loaded;
            reserveAmmo -= loaded;
            PublishAmmo();
        }

        private bool CommitReloadShell()
        {
            if (!weapon || magazineAmmo >= weapon.MagazineSize || reserveAmmo <= 0) return false;
            magazineAmmo++;
            reserveAmmo--;
            PublishAmmo();
            return true;
        }

        private void TryFire()
        {
            if (reloading || Time.time < nextShotTime) return;
            if (magazineAmmo <= 0) { BeginReload(); return; }

            nextShotTime = Time.time + weapon.SecondsPerShot;
            magazineAmmo--;
            ActorPhysiologySnapshot bodyState = ownerEmbodiment
                ? ownerEmbodiment.Physiology : default;
            float injurySpread = bodyState.RightArmInjury * 2.4f +
                bodyState.LeftArmInjury * 0.75f + bodyState.MuscleFatigue * 0.55f +
                bodyState.Stress * 0.22f + survivalFatigue * 1.25f;
            float spread = (IsAiming ? weapon.AimSpread : weapon.HipSpread) +
                currentSpreadBloom + injurySpread;
            Vector3 origin = aimCamera.transform.position;
            Quaternion spreadRotation = Quaternion.Euler(UnityEngine.Random.Range(-spread, spread),
                UnityEngine.Random.Range(-spread, spread), 0f);
            Vector3 direction = aimCamera.transform.rotation * spreadRotation * Vector3.forward;

            Vector3 endPoint = origin + direction * weapon.Range;
            if (TryGetNonOwnerHit(origin, direction, out RaycastHit hit))
            {
                endPoint = hit.point;
                DamageInfo incoming = new DamageInfo(weapon.Damage, hit.point, direction, gameObject);
                EnemyHitZone hitZone = hit.collider.GetComponentInParent<EnemyHitZone>();
                if (hitZone)
                {
                    hitZone.ApplyDamage(incoming);
                    MobileInputService.Instance?.HapticPulse();
                }
                else
                {
                    IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                    if (damageable != null && damageable.IsAlive)
                    {
                        damageable.ApplyDamage(incoming);
                        MobileInputService.Instance?.HapticPulse();
                    }
                }
                HitConfirmed?.Invoke(hit);
                SpawnImpact(hit);
            }

            ShowTracer(endPoint);
            if (aimCamera) aimCamera.GetComponent<OrbitCamera>()?.AddShake(weapon.Recoil * 0.04f);
            if (muzzleFlash) muzzleFlash.Play();
            LastShotAudioHandled = RouteAudioSource(
                shotAudio, AudioBusId.WEAPONS, AudioSoundProfile.Weapon,
                weapon && weapon.Id.ToLowerInvariant().Contains("k9") ? 200f : 300f,
                AudioOriginPosition);
            if (!LastShotAudioHandled && shotAudio)
            {
                shotAudio.Play();
                LastShotAudioHandled = true;
            }
            ApplyRecoil();
            currentSpreadBloom = Mathf.Min(weapon.MaximumSpreadBloom,
                currentSpreadBloom + weapon.SpreadBloomPerShot);
            PerceptionNoiseBus.Emit(
                muzzle ? muzzle.position : transform.position,
                weapon.AudibleNoiseRadius,
                transform,
                AcousticStimulusKind.Weapon);
            Fired?.Invoke();
            PublishAmmo();
        }

        private bool TryGetNonOwnerHit(Vector3 origin, Vector3 direction, out RaycastHit nearest)
        {
            nearest = default;
            int count = Physics.RaycastNonAlloc(origin, direction, raycastBuffer, weapon.Range,
                weapon.HitMask, QueryTriggerInteraction.Ignore);
            float nearestDistance = float.PositiveInfinity;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = raycastBuffer[i];
                if (candidate.collider == null || IsInOwnerHierarchy(candidate.collider.transform)) continue;
                if (candidate.distance >= nearestDistance) continue;
                nearestDistance = candidate.distance;
                nearest = candidate;
                found = true;
            }
            return found;
        }

        private void ApplyRecoil()
        {
            if (!recoilPivot) return;
            ActorPhysiologySnapshot bodyState = ownerEmbodiment
                ? ownerEmbodiment.Physiology : default;
            float recoilPenalty = 1f + bodyState.RightArmInjury * 0.42f +
                bodyState.LeftArmInjury * 0.16f + bodyState.MuscleFatigue * 0.18f;
            float pitch = weapon.Recoil * 0.35f * recoilPenalty *
                UnityEngine.Random.Range(0.82f, 1.18f);
            float yaw = weapon.Recoil * 0.25f * recoilPenalty *
                UnityEngine.Random.Range(-0.32f, 0.32f);
            recoilRotationVelocity += new Vector3(-pitch * 34f, yaw * 40f,
                UnityEngine.Random.Range(-yaw, yaw) * 7f);
            recoilPositionVelocity += new Vector3(0f, pitch * 0.018f, -pitch * 0.095f);
            if (mechanicalAnimator)
                mechanicalAnimator.OnShot(weapon.RoundsPerMinute, weapon.Recoil);
        }

        private void ShowTracer(Vector3 endPoint)
        {
            if (!tracer || !muzzle) return;
            tracer.enabled = true;
            tracer.positionCount = 2;
            tracer.SetPosition(0, muzzle.position);
            tracer.SetPosition(1, endPoint);
            nextTracerHideTime = Time.time + tracerDuration;
        }

        private void SpawnImpact(RaycastHit hit)
        {
            if (!impactEffectPrefab && !impactPool) return;
            Quaternion rotation = Quaternion.LookRotation(hit.normal);
            ParticleSystem effect = impactPool
                ? impactPool.Get(hit.point + hit.normal * 0.015f, rotation)?.GetComponent<ParticleSystem>()
                : Instantiate(impactEffectPrefab, hit.point + hit.normal * 0.015f, rotation);
            if (!effect) return;

            effect.transform.SetPositionAndRotation(hit.point + hit.normal * 0.015f, rotation);
            effect.Play(true);
            float lifetime = Mathf.Max(1f, effect.main.duration + effect.main.startLifetime.constantMax);
            if (impactPool) impactPool.ReleaseAfter(effect.gameObject, lifetime);
            else Destroy(effect.gameObject, lifetime);
        }

        public void SetOwner(Transform value)
        {
            ownerRoot = value ? value.root : transform.root;
        }

        private bool IsInOwnerHierarchy(Transform candidate)
        {
            bool belongsToOwner = ownerRoot &&
                (candidate == ownerRoot || candidate.IsChildOf(ownerRoot));
            return belongsToOwner ||
                (ownerLayers.value & (1 << candidate.gameObject.layer)) != 0;
        }

        private bool RouteAudioSource(
            AudioSource authoredSource,
            AudioBusId bus,
            AudioSoundProfile profile,
            float maxDistance,
            Vector3? worldPosition = null)
        {
            if (!authoredSource || !authoredSource.clip) return false;
            if (!audioEmitter) audioEmitter = CharacterAudioEmitter.Ensure(gameObject);
            AudioSource routed = audioEmitter
                ? audioEmitter.PlaySource(authoredSource, bus, profile, maxDistance, worldPosition)
                : null;
            return routed != null;
        }

        private void PublishAmmo() => AmmoChanged?.Invoke(magazineAmmo, reserveAmmo);

        private void OnDisable()
        {
            reloading = false;
            reloadStartedAt = reloadDuration = 0f;
            reloadShellByShell = false;
            reloadAmmoCommitted = false;
            reloadShellCount = reloadShellsCommitted = 0;
            reloadCommitPoint = 0.82f;
            triggerWasHeld = false;
            if (tracer) tracer.enabled = false;
            if (reloadAudio && reloadAudio.isPlaying) reloadAudio.Stop();
            if (mechanicalAnimator) mechanicalAnimator.CancelReload();
            if (recoilPivot)
            {
                recoilPositionOffset = recoilPositionVelocity = Vector3.zero;
                recoilRotationOffset = recoilRotationVelocity = Vector3.zero;
                cameraMotionOffset = cameraMotionVelocity = cameraMotionTarget = Vector3.zero;
                recoilPivot.localPosition = recoilBasePosition;
                recoilPivot.localRotation = recoilBaseRotation;
            }
        }
    }
}