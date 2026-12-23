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
        private Coroutine reloadRoutine;
        private Quaternion recoilBaseRotation;
        private Vector2 recoilOffset;
        private Vector2 recoilVelocity;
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
            if (recoilPivot) recoilBaseRotation = recoilPivot.localRotation;
            if (tracer) tracer.enabled = false;
            PublishAmmo();
        }

        private void Update()
        {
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
            recoilOffset.x = Mathf.SmoothDamp(recoilOffset.x, 0f, ref recoilVelocity.x,
                1f / Mathf.Max(1f, recoilReturnSpeed));
            recoilOffset.y = Mathf.SmoothDamp(recoilOffset.y, 0f, ref recoilVelocity.y,
                1f / Mathf.Max(1f, recoilReturnSpeed));
            recoilPivot.localRotation = recoilBaseRotation * Quaternion.Euler(recoilOffset.x, recoilOffset.y, 0f);
        }

        public void Configure(WeaponDefinition definition, Camera cameraOverride = null)
        {
            if (reloadRoutine != null) StopCoroutine(reloadRoutine);
            reloadRoutine = null;
            reloading = false;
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

            recoilPivot = weaponRoot;
            recoilBaseRotation = weaponRoot.localRotation;
            recoilOffset = Vector2.zero;
            recoilVelocity = Vector2.zero;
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
            reloadRoutine = StartCoroutine(ReloadRoutine());
        }

        private IEnumerator ReloadRoutine()
        {
            reloading = true;
            Vector3 reloadPosition = transform.position + transform.forward * 0.22f + Vector3.up * 1.25f;
            LastReloadAudioHandled = PlayWeaponManifest(
                "reload", 2, AudioBusId.PLAYER_FOLEY, AudioSoundProfile.Interaction, 24f, reloadPosition);
            if (!LastReloadAudioHandled)
                LastReloadAudioHandled = RouteAudioSource(
                    reloadAudio, AudioBusId.PLAYER_FOLEY, AudioSoundProfile.Interaction, 22f, reloadPosition);
            if (!LastReloadAudioHandled && reloadAudio)
            {
                reloadAudio.Play();
                LastReloadAudioHandled = true;
            }
            if (!LastReloadAudioHandled)
                LastReloadAudioHandled = PlayLegacyWeaponClip(
                    "Audio/SFX/Reload", AudioBusId.PLAYER_FOLEY,
                    AudioSoundProfile.Interaction, 1f, 24f, reloadPosition);
            ReloadStarted?.Invoke();
            ActorPhysiologySnapshot bodyState = ownerEmbodiment
                ? ownerEmbodiment.Physiology : default;
            float reloadPenalty = bodyState.RightArmInjury * 0.55f +
                bodyState.LeftArmInjury * 0.28f + bodyState.MuscleFatigue * 0.14f +
                survivalFatigue * 0.24f;
            yield return new WaitForSeconds(weapon.ReloadSeconds * (1f + reloadPenalty));

            if (!weapon) { reloading = false; reloadRoutine = null; yield break; }
            int loaded = Mathf.Min(weapon.MagazineSize - magazineAmmo, reserveAmmo);
            magazineAmmo += loaded;
            reserveAmmo -= loaded;
            reloading = false;
            reloadRoutine = null;
            PublishAmmo();
            ReloadFinished?.Invoke();
        }

        private void TryFire()
        {
            if (reloading || Time.time < nextShotTime) return;
            if (magazineAmmo <= 0)
            {
                if (reserveAmmo > 0) BeginReload();
                else PlayEmptyWeaponClick();
                return;
            }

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
            string shotFamily = weapon.IsSuppressed ? "suppressed" : "fire";
            LastShotAudioHandled = PlayWeaponManifest(
                shotFamily, weapon.IsSuppressed ? 2 : 3, AudioBusId.WEAPONS,
                AudioSoundProfile.Weapon, weapon.IsSuppressed ? 180f : 320f, AudioOriginPosition);
            if (!LastShotAudioHandled)
                LastShotAudioHandled = RouteAudioSource(
                    shotAudio, AudioBusId.WEAPONS, AudioSoundProfile.Weapon,
                    weapon && weapon.Id.ToLowerInvariant().Contains("k9") ? 200f : 300f,
                    AudioOriginPosition);
            if (!LastShotAudioHandled && shotAudio)
            {
                shotAudio.Play();
                LastShotAudioHandled = true;
            }
            if (!LastShotAudioHandled)
                LastShotAudioHandled = PlayLegacyWeaponClip(
                    weapon.Slot == WeaponSlot.Sidearm ? "Audio/SFX/Pistol" : "Audio/SFX/Rifle",
                    AudioBusId.WEAPONS, AudioSoundProfile.Weapon, 1f, 300f, AudioOriginPosition);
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

        private bool PlayWeaponManifest(
            string family, int variants, AudioBusId bus, AudioSoundProfile profile,
            float maxDistance, Vector3 position)
        {
            if (!weapon) return false;
            DeadEarthAudioDirector director = DeadEarthAudioDirector.Instance ??
                DeadEarthAudioDirector.EnsureInstance();
            if (!director) return false;

            int variant = UnityEngine.Random.Range(1, Mathf.Max(1, variants) + 1);
            string id = "wep_" + weapon.Id.ToLowerInvariant() + "_" + family + "_" +
                        variant.ToString("00");
            return director.PlayManifest3D(
                id, position, bus, 1f, .8f, maxDistance, transform, profile);
        }

        private void PlayEmptyWeaponClick()
        {
            DeadEarthAudioDirector director = DeadEarthAudioDirector.Instance ??
                DeadEarthAudioDirector.EnsureInstance();
            if (!director) return;
            int variant = UnityEngine.Random.Range(1, 4);
            bool played = director.PlayManifest3D(
                "wep_empty_click_" + variant.ToString("00"),
                AudioOriginPosition, AudioBusId.WEAPONS, .65f, .8f, 9f,
                transform, AudioSoundProfile.Weapon);
            if (!played)
                PlayLegacyWeaponClip("Audio/SFX/Empty", AudioBusId.WEAPONS,
                    AudioSoundProfile.Weapon, .65f, 9f, AudioOriginPosition);
        }

        private bool PlayLegacyWeaponClip(
            string resourcesPath, AudioBusId bus, AudioSoundProfile profile,
            float volume, float maxDistance, Vector3 position)
        {
            AudioClip clip = Resources.Load<AudioClip>(resourcesPath);
            if (!clip) return false;
            DeadEarthAudioDirector director = DeadEarthAudioDirector.Instance ??
                DeadEarthAudioDirector.EnsureInstance();
            return director && director.PlayClip3D(
                clip, position, bus, volume, .8f, maxDistance, profile, transform) != null;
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
            if (reloadRoutine != null) StopCoroutine(reloadRoutine);
            reloadRoutine = null;
            reloading = false;
            triggerWasHeld = false;
            if (tracer) tracer.enabled = false;
            if (reloadAudio && reloadAudio.isPlaying) reloadAudio.Stop();
        }
    }
}