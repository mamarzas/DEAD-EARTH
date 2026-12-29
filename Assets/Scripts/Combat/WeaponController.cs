using System;
using System.Collections;
using UnityEngine;
using DeadEarth.Input;
using DeadEarth.Characters;
using DeadEarth.Audio;

namespace DeadEarth.Combat
{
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
        private float reloadDurationSeconds;
        private Coroutine reloadRoutine;
        private bool reloadAudioStarted;
        private AudioSource reloadAudioVoice;
        private AudioClip reloadAudioClip;
        private Quaternion recoilBaseRotation;
        private Vector2 recoilOffset;
        private Vector2 recoilVelocity;
        private ActorEmbodiment ownerEmbodiment;
        private CharacterAudioEmitter audioEmitter;
        private WeaponMechanicsAudioRuntime mechanicsRuntime;
        private ThirdPersonExplorer movementOwner;
        private Vector3 recoilBaseLocalPosition;
        private Vector3 inertialPositionOffset;
        private Vector3 inertialPositionVelocity;
        private Vector3 inertialRotationOffset;
        private Vector3 inertialRotationVelocity;
        private Vector3 previousPlanarVelocity;
        private Quaternion previousAimRotation;
        private bool hasInertialSample;

        public bool LastShotAudioHandled { get; private set; }
        public bool LastReloadAudioHandled { get; private set; }
        public int MagazineAmmo => magazineAmmo;
        public int ReserveAmmo => reserveAmmo;
        public bool IsReloading => reloading;
        public float ReloadDurationSeconds => Mathf.Max(0.01f, reloadDurationSeconds);
        public float ReloadProgress => reloading
            ? Mathf.Clamp01((Time.time - reloadStartedAt) / Mathf.Max(0.01f, reloadDurationSeconds))
            : 0f;
        public bool ReloadAudioStarted => reloadAudioStarted;
        public bool IsAiming { get; private set; }
        public WeaponDefinition CurrentWeapon => weapon;
        public Transform WeaponVisualRoot => recoilPivot;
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
                recoilBaseRotation = recoilPivot.localRotation;
                recoilBaseLocalPosition = recoilPivot.localPosition;
            }
            movementOwner = GetComponentInParent<ThirdPersonExplorer>();
            previousAimRotation = aimCamera ? aimCamera.transform.rotation : Quaternion.identity;
            previousPlanarVelocity = movementOwner ? movementOwner.PlanarVelocity : Vector3.zero;
            if (tracer) tracer.enabled = false;
            PublishAmmo();
        }

        private void Update()
        {
            if (mechanicsRuntime && Time.timeScale > 0f)
                mechanicsRuntime.UpdateMechanicsMotion(Time.deltaTime);

            if (reloading && mechanicsRuntime && Time.timeScale > 0f)
                mechanicsRuntime.UpdateFallback(Time.time, AudioSettings.dspTime);

            if (Time.timeScale == 0f) return;
            MobileInputService input = MobileInputService.Instance;
            if (!input || !weapon || !aimCamera) return;

            IsAiming = input.AimHeld;
            if (input.ConsumeReload()) BeginReload();

            bool held = input.FireHeld;
            if (held && (!triggerWasHeld || weapon.Mode == FireMode.Automatic))
                TryFire();
            triggerWasHeld = held;

            currentSpreadBloom = Mathf.SmoothDamp(currentSpreadBloom, 0f,
                ref spreadRecoveryVelocity, Mathf.Max(0.03f, weapon.SpreadRecoverySeconds));
        }

        private void LateUpdate()
        {
            if (tracer && tracer.enabled && Time.time >= nextTracerHideTime)
                tracer.enabled = false;

            if (!recoilPivot) return;

            float deltaTime = Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
            UpdateProceduralInertia(deltaTime);

            recoilOffset.x = Mathf.SmoothDamp(recoilOffset.x, 0f, ref recoilVelocity.x,
                1f / Mathf.Max(1f, recoilReturnSpeed));
            recoilOffset.y = Mathf.SmoothDamp(recoilOffset.y, 0f, ref recoilVelocity.y,
                1f / Mathf.Max(1f, recoilReturnSpeed));

            recoilPivot.localPosition = recoilBaseLocalPosition + inertialPositionOffset;
            recoilPivot.localRotation = recoilBaseRotation *
                Quaternion.Euler(inertialRotationOffset) *
                Quaternion.Euler(recoilOffset.x, recoilOffset.y, 0f);
        }

        /// <summary>
        /// Camera-relative weapon inertia. Actual actor acceleration and angular
        /// velocity create bounded local targets; a closed-form critically-damped
        /// spring keeps the response stable across frame rates without competing
        /// with Animator hand IK or the weapon's moving internal mesh nodes.
        /// </summary>
        private void UpdateProceduralInertia(float deltaTime)
        {
            if (deltaTime <= 0.00001f)
                return;

            Transform reference = recoilPivot.parent ? recoilPivot.parent : transform;
            Vector3 planarVelocity = movementOwner ? movementOwner.PlanarVelocity : Vector3.zero;
            Vector3 worldAcceleration = Vector3.zero;

            if (hasInertialSample)
                worldAcceleration = (planarVelocity - previousPlanarVelocity) / deltaTime;
            previousPlanarVelocity = planarVelocity;

            Vector3 localAcceleration = reference.InverseTransformDirection(worldAcceleration);
            localAcceleration.y = 0f;
            localAcceleration = Vector3.ClampMagnitude(localAcceleration, 28f);

            Vector3 localAngularVelocity = Vector3.zero;
            if (aimCamera)
            {
                Quaternion currentAimRotation = aimCamera.transform.rotation;
                if (hasInertialSample)
                {
                    Quaternion delta = currentAimRotation * Quaternion.Inverse(previousAimRotation);
                    delta.ToAngleAxis(out float angleDegrees, out Vector3 axis);
                    if (angleDegrees > 180f) angleDegrees -= 360f;
                    if (!float.IsNaN(angleDegrees) && !float.IsInfinity(angleDegrees) &&
                        axis.sqrMagnitude > 0.000001f)
                    {
                        Vector3 worldAngularVelocity = axis.normalized * (angleDegrees / deltaTime);
                        localAngularVelocity = reference.InverseTransformDirection(worldAngularVelocity);
                    }
                }
                previousAimRotation = currentAimRotation;
            }

            hasInertialSample = true;
            localAngularVelocity = Vector3.ClampMagnitude(localAngularVelocity, 720f);

            Vector3 targetPosition = new Vector3(
                Mathf.Clamp(-localAcceleration.x * 0.00070f, -0.020f, 0.020f),
                Mathf.Clamp(-localAcceleration.z * 0.00038f, -0.012f, 0.012f),
                Mathf.Clamp(localAcceleration.z * 0.00025f, -0.010f, 0.010f));

            Vector3 targetRotation = new Vector3(
                Mathf.Clamp(-localAngularVelocity.x * 0.010f -
                    localAcceleration.z * 0.035f, -1.35f, 1.35f),
                Mathf.Clamp(-localAngularVelocity.y * 0.010f, -1.40f, 1.40f),
                Mathf.Clamp(-localAngularVelocity.z * 0.010f -
                    localAcceleration.x * 0.030f, -0.95f, 0.95f));

            EvaluateSpringVector(
                inertialPositionOffset, inertialPositionVelocity,
                targetPosition, deltaTime, 13f,
                out inertialPositionOffset, out inertialPositionVelocity);
            EvaluateSpringVector(
                inertialRotationOffset, inertialRotationVelocity,
                targetRotation, deltaTime, 16f,
                out inertialRotationOffset, out inertialRotationVelocity);
        }

        private static void EvaluateSpringVector(
            Vector3 current,
            Vector3 velocity,
            Vector3 target,
            float deltaTime,
            float angularFrequency,
            out Vector3 next,
            out Vector3 nextVelocity)
        {
            WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
                current.x, velocity.x, target.x, deltaTime, angularFrequency,
                out float x, out float vx);
            WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
                current.y, velocity.y, target.y, deltaTime, angularFrequency,
                out float y, out float vy);
            WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
                current.z, velocity.z, target.z, deltaTime, angularFrequency,
                out float z, out float vz);
            next = new Vector3(x, y, z);
            nextVelocity = new Vector3(vx, vy, vz);
        }


        public void Configure(WeaponDefinition definition, Camera cameraOverride = null)
        {
            if (mechanicsRuntime)
                mechanicsRuntime.CancelAndReset();
            CancelPendingReloadAudio();
            if (reloadRoutine != null) StopCoroutine(reloadRoutine);
            reloadRoutine = null;
            reloading = false;
            reloadStartedAt = 0f;
            reloadDurationSeconds = 0f;
            reloadAudioStarted = false;
            LastReloadAudioHandled = false;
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

            mechanicsRuntime = weaponRoot.GetComponent<WeaponMechanicsAudioRuntime>();
            if (!mechanicsRuntime)
                mechanicsRuntime = weaponRoot.gameObject.AddComponent<WeaponMechanicsAudioRuntime>();
            mechanicsRuntime.Configure(weaponRoot, weapon ? weapon.Id : string.Empty);

            recoilPivot = weaponRoot;
            recoilBaseRotation = weaponRoot.localRotation;
            recoilBaseLocalPosition = weaponRoot.localPosition;
            recoilOffset = Vector2.zero;
            recoilVelocity = Vector2.zero;
            inertialPositionOffset = Vector3.zero;
            inertialPositionVelocity = Vector3.zero;
            inertialRotationOffset = Vector3.zero;
            inertialRotationVelocity = Vector3.zero;
            movementOwner = GetComponentInParent<ThirdPersonExplorer>();
            previousPlanarVelocity = movementOwner ? movementOwner.PlanarVelocity : Vector3.zero;
            previousAimRotation = aimCamera ? aimCamera.transform.rotation : Quaternion.identity;
            hasInertialSample = false;
            if (tracerOverride) tracer = tracerOverride;
            if (tracer) tracer.enabled = false;

            muzzle = FindMuzzle(weaponRoot);
            if (!muzzle)
            {
                Transform fallback = weaponRoot.Find("RuntimeMuzzle");
                if (!fallback)
                {
                    GameObject marker = new GameObject("RuntimeMuzzle");
                    fallback = marker.transform;
                    fallback.SetParent(weaponRoot, false);
                }

                float forwardOffset = weapon && weapon.MuzzleForwardOffset > 0f
                    ? weapon.MuzzleForwardOffset
                    : weapon && weapon.Id == "K9" ? 0.34f : 0.62f;
                fallback.localPosition = new Vector3(0f, 0f, forwardOffset);
                fallback.localRotation = Quaternion.identity;
                muzzle = fallback;
            }

            muzzleFlash = weaponRoot.GetComponentInChildren<ParticleSystem>(true);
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
            if (!weapon || reloading || magazineAmmo >= weapon.MagazineSize || reserveAmmo <= 0) return;
            reloadDurationSeconds = 0f;
            reloadAudioStarted = false;
            LastReloadAudioHandled = false;
            reloadRoutine = StartCoroutine(ReloadRoutine());
        }

        private IEnumerator ReloadRoutine()
        {
            reloading = true;
            LastReloadAudioHandled = false;
            reloadAudioStarted = false;
            ActorPhysiologySnapshot bodyState = ownerEmbodiment
                ? ownerEmbodiment.Physiology : default;
            float reloadPenalty = bodyState.RightArmInjury * 0.55f +
                bodyState.LeftArmInjury * 0.28f + bodyState.MuscleFatigue * 0.14f +
                survivalFatigue * 0.24f;
            reloadDurationSeconds = NaisTemporalMath.QuantizeSeconds(
                Mathf.Max(0.01f, weapon.ReloadSeconds * (1f + reloadPenalty)));
            if (reloadDurationSeconds <= 0f)
                reloadDurationSeconds = 0.01f;
            reloadStartedAt = Time.time;
            if (mechanicsRuntime)
                mechanicsRuntime.BeginReload(
                    reloadDurationSeconds, reloadStartedAt, AudioSettings.dspTime);
            if (ReloadStarted != null)
                ReloadStarted.Invoke();
            else if (!StartReloadAudio() && reloadAudio)
            {
                reloadAudio.Play();
                LastReloadAudioHandled = true;
            }
            yield return new WaitForSeconds(reloadDurationSeconds);
            if (!weapon)
            {
                CancelPendingReloadAudio();
                if (mechanicsRuntime)
                    mechanicsRuntime.CancelAndReset();
                reloading = false;
                reloadStartedAt = 0f;
                reloadDurationSeconds = 0f;
                reloadRoutine = null;
                yield break;
            }
            if (mechanicsRuntime)
                mechanicsRuntime.CompleteReload();
            int loaded = Mathf.Min(weapon.MagazineSize - magazineAmmo, reserveAmmo);
            magazineAmmo += loaded;
            reserveAmmo -= loaded;
            reloading = false;
            reloadStartedAt = 0f;
            reloadDurationSeconds = 0f;
            reloadAudioStarted = false;
            reloadAudioVoice = null;
            reloadAudioClip = null;
            reloadRoutine = null;
            PublishAmmo();
            ReloadFinished?.Invoke();
        }

        private void CancelPendingReloadAudio()
        {
            if (reloadAudioVoice && reloadAudioClip)
                NaisTemporalAudioScheduler.Cancel(reloadAudioVoice, reloadAudioClip, transform);
            reloadAudioVoice = null;
            reloadAudioClip = null;
        }

        public void ReportReloadAnimationProgress(
            float normalizedPhase, float phaseRate, double dspTime)
        {
            if (reloading && mechanicsRuntime)
                mechanicsRuntime.ReportAnimationProgress(
                    normalizedPhase, phaseRate, dspTime);
        }

        public bool StartReloadAudio(double targetDspTime = double.NaN)
        {
            if (!reloading || reloadAudioStarted) return LastReloadAudioHandled;
            if (mechanicsRuntime && mechanicsRuntime.HasCompleteReloadSequence)
            {
                // A verified five-marker magazine/bolt sequence replaces the single broad reload cue.
                // Incomplete mechanisms such as the tube-fed Breach12 retain the legacy reload Foley.
                reloadAudioStarted = true;
                LastReloadAudioHandled = true;
                return true;
            }
            reloadAudioStarted=true;
            Vector3 position=transform.position+transform.forward*0.22f+Vector3.up*1.25f;
            float volume=reloadAudio?Mathf.Clamp01(reloadAudio.volume):1f;
            float pitch=reloadAudio?Mathf.Clamp(reloadAudio.pitch,0.1f,3f):1f;
            AudioClip clip=reloadAudio?reloadAudio.clip:null;
            AudioSource voice=clip
                ? NaisTemporalAudioScheduler.ScheduleClip3D(clip,position,AudioBusId.PLAYER_FOLEY,
                    volume,0.3f,22f,AudioSoundProfile.Interaction,transform,pitch,targetDspTime)
                : NaisTemporalAudioScheduler.ScheduleManifest3D("sfx_reload",position,AudioBusId.PLAYER_FOLEY,
                    volume,0.3f,22f,AudioSoundProfile.Interaction,transform,pitch,targetDspTime);
            reloadAudioVoice = voice;
            reloadAudioClip = voice ? voice.clip : null;
            LastReloadAudioHandled=voice!=null;
            return LastReloadAudioHandled;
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
            float baseSpread = IsAiming ? weapon.AimSpread : weapon.HipSpread;
            float neuromotorSpread = ownerEmbodiment
                ? WeaponAccuracyTuning.ApplyAimStability(
                    baseSpread, ownerEmbodiment.AimStability, IsAiming)
                : baseSpread;
            float spread = neuromotorSpread + currentSpreadBloom + injurySpread;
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
            if (mechanicsRuntime)
                mechanicsRuntime.TriggerShotMechanics(AudioSettings.dspTime);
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
            recoilOffset.x = Mathf.Clamp(recoilOffset.x - pitch, -weapon.MaximumRecoil, weapon.MaximumRecoil);
            recoilOffset.y = Mathf.Clamp(recoilOffset.y + yaw, -weapon.MaximumRecoil, weapon.MaximumRecoil);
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
            if (mechanicsRuntime)
                mechanicsRuntime.CancelAndReset();
            CancelPendingReloadAudio();
            if (reloadRoutine != null) StopCoroutine(reloadRoutine);
            reloadRoutine = null;
            reloading = false;
            reloadStartedAt = 0f;
            reloadDurationSeconds = 0f;
            reloadAudioStarted = false;
            LastReloadAudioHandled = false;
            triggerWasHeld = false;
            if (tracer) tracer.enabled = false;
            if (reloadAudio && reloadAudio.isPlaying) reloadAudio.Stop();
            inertialPositionOffset = Vector3.zero;
            inertialPositionVelocity = Vector3.zero;
            inertialRotationOffset = Vector3.zero;
            inertialRotationVelocity = Vector3.zero;
            hasInertialSample = false;
            if (recoilPivot)
            {
                recoilPivot.localPosition = recoilBaseLocalPosition;
                recoilPivot.localRotation = recoilBaseRotation;
            }
        }
    }
}