using System;
using System.Collections;
using UnityEngine;
using DeadEarth.Input;

namespace DeadEarth.Combat
{
    [DisallowMultipleComponent]
    public sealed class WeaponController : MonoBehaviour
    {
        [SerializeField] private WeaponDefinition weapon;
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform muzzle;
        [SerializeField, Min(0)] private int reserveAmmo = 120;
        [SerializeField] private LayerMask ownerLayers;
        [SerializeField] private ParticleSystem muzzleFlash;
        [SerializeField] private AudioSource shotAudio;
        [SerializeField] private AudioSource reloadAudio;

        private int magazineAmmo;
        private float nextShotTime;
        private bool triggerWasHeld;
        private bool reloading;
        private Coroutine reloadRoutine;

        public int MagazineAmmo => magazineAmmo;
        public int ReserveAmmo => reserveAmmo;
        public bool IsReloading => reloading;
        public bool IsAiming { get; private set; }
        public WeaponDefinition CurrentWeapon => weapon;
        public event Action<int, int> AmmoChanged;
        public event Action<RaycastHit> HitConfirmed;
        public event Action Fired;
        public event Action ReloadStarted;
        public event Action ReloadFinished;

        private void Awake()
        {
            if (!aimCamera) aimCamera = Camera.main;
            if (weapon) magazineAmmo = weapon.MagazineSize;
            PublishAmmo();
        }

        private void Update()
        {
            MobileInputService input = MobileInputService.Instance;
            if (!input || !weapon || !aimCamera) return;
            IsAiming = input.AimHeld;
            if (input.ConsumeReload()) BeginReload();
            bool held = input.FireHeld;
            if (held && (!triggerWasHeld || weapon.Mode == FireMode.Automatic)) TryFire();
            triggerWasHeld = held;
        }

        public void Configure(WeaponDefinition definition, Camera cameraOverride = null)
        {
            if (reloading && reloadRoutine != null) StopCoroutine(reloadRoutine);
            reloading = false;
            weapon = definition;
            if (cameraOverride) aimCamera = cameraOverride;
            magazineAmmo = weapon ? weapon.MagazineSize : 0;
            triggerWasHeld = false;
            PublishAmmo();
        }

        public bool AddReserveAmmo(int amount)
        {
            if (amount <= 0) return false;
            reserveAmmo = Mathf.Min(9999, reserveAmmo + amount);
            PublishAmmo();
            return true;
        }

        public void BeginReload()
        {
            if (!weapon || reloading || magazineAmmo >= weapon.MagazineSize || reserveAmmo <= 0) return;
            reloadRoutine = StartCoroutine(ReloadRoutine());
        }

        private IEnumerator ReloadRoutine()
        {
            reloading = true;
            ReloadStarted?.Invoke();
            if (reloadAudio) reloadAudio.Play();
            yield return new WaitForSeconds(weapon.ReloadSeconds);
            int needed = weapon.MagazineSize - magazineAmmo;
            int loaded = Mathf.Min(needed, reserveAmmo);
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
            if (magazineAmmo <= 0) { BeginReload(); return; }
            nextShotTime = Time.time + weapon.SecondsPerShot;
            magazineAmmo--;
            Vector3 origin = aimCamera.transform.position;
            Vector3 direction = aimCamera.transform.forward;
            float spread = IsAiming ? weapon.AimSpread : weapon.HipSpread;
            direction = Quaternion.Euler(UnityEngine.Random.Range(-spread, spread),
                UnityEngine.Random.Range(-spread, spread), 0f) * direction;
            if (Physics.Raycast(origin, direction, out RaycastHit hit, weapon.Range,
                weapon.HitMask, QueryTriggerInteraction.Ignore))
            {
                if (!IsInOwnerHierarchy(hit.collider.transform))
                {
                    IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                    if (damageable != null)
                        damageable.ApplyDamage(new DamageInfo(weapon.Damage, hit.point, direction, gameObject));
                    HitConfirmed?.Invoke(hit);
                }
            }
            if (muzzleFlash) muzzleFlash.Play();
            if (shotAudio) shotAudio.Play();
            Fired?.Invoke();
            PublishAmmo();
        }

        private bool IsInOwnerHierarchy(Transform candidate)
        {
            return candidate == transform || candidate.IsChildOf(transform) ||
                (ownerLayers.value & (1 << candidate.gameObject.layer)) != 0;
        }

        private void PublishAmmo() => AmmoChanged?.Invoke(magazineAmmo, reserveAmmo);

        private void OnDisable()
        {
            if (reloadRoutine != null) StopCoroutine(reloadRoutine);
            reloadRoutine = null;
            reloading = false;
            triggerWasHeld = false;
        }
    }
}