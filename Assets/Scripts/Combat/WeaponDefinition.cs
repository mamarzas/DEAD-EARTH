using UnityEngine;

namespace DeadEarth.Combat
{
    public enum FireMode { SemiAutomatic, Automatic }
    public enum WeaponSlot { Primary, Sidearm }

    [CreateAssetMenu(menuName = "Dead Earth/Combat/Weapon Definition", fileName = "Weapon_")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [SerializeField] private string weaponId = "weapon_rifle";

        [Header("Visual")]
        [SerializeField] private string visualModelName;
        [SerializeField] private Vector3 visualLocalPosition;
        [SerializeField] private Vector3 visualLocalEuler;
        [SerializeField] private Vector3 visualLocalScale = Vector3.one;
        [SerializeField, Min(0f)] private float muzzleForwardOffset;
        [SerializeField] private string displayName = "";
        [SerializeField] private string displayNameFa = "";
        [SerializeField, TextArea(1, 3)] private string description = "";
        [SerializeField, TextArea(1, 3)] private string descriptionFa = "";
        [SerializeField] private WeaponSlot slot = WeaponSlot.Primary;
        [SerializeField, Min(0)] private int progressionTier = 0;
        [SerializeField] private string unlockAfterMissionId = "";
        [SerializeField] private FireMode fireMode = FireMode.Automatic;
        [SerializeField, Min(1f)] private float damage = 24f;
        [SerializeField, Range(60f, 1200f)] private float roundsPerMinute = 600f;
        [SerializeField, Min(1f)] private float range = 120f;
        [SerializeField, Min(0f)] private float noiseRadius = 38f;
        [SerializeField] private bool suppressed;
        [SerializeField, Min(0f)] private float suppressedNoiseRadius = 5.5f;
        [SerializeField, Min(1)] private int magazineSize = 30;
        [SerializeField, Min(0f)] private float reloadSeconds = 1.8f;
        [SerializeField, Min(0f)] private float weightKg = 3.2f;

        [Header("Accuracy")]
        [SerializeField, Range(0f, 12f)] private float hipSpreadDegrees = 2.2f;
        [SerializeField, Range(0f, 8f)] private float aimSpreadDegrees = 0.45f;
        [SerializeField, Range(0f, 3f)] private float spreadBloomPerShot = 0.18f;
        [SerializeField, Range(0f, 6f)] private float maximumSpreadBloom = 1.25f;
        [SerializeField, Min(0.03f)] private float spreadRecoverySeconds = 0.42f;

        [Header("Recoil")]
        [SerializeField, Min(0f)] private float recoilDegrees = 0.8f;
        [SerializeField, Range(0f, 15f)] private float maximumRecoil = 5f;
        [SerializeField] private LayerMask hitMask = ~0;

        public string Id => weaponId;
        public string VisualModelName => visualModelName;
        public Vector3 VisualLocalPosition => visualLocalPosition;
        public Vector3 VisualLocalEuler => visualLocalEuler;
        public Vector3 VisualLocalScale => visualLocalScale;
        public float MuzzleForwardOffset => muzzleForwardOffset;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? weaponId : displayName;
        public string DisplayNameFa => string.IsNullOrWhiteSpace(displayNameFa) ? DisplayName : displayNameFa;
        public string Description => description ?? string.Empty;
        public string DescriptionFa => string.IsNullOrWhiteSpace(descriptionFa) ? Description : descriptionFa;
        public WeaponSlot Slot => slot;
        public int ProgressionTier => progressionTier;
        public string UnlockAfterMissionId => unlockAfterMissionId;
        public FireMode Mode => fireMode;
        public float Damage => damage;
        public float SecondsPerShot => 60f / Mathf.Max(60f, roundsPerMinute);
        public float Range => range;
        public float NoiseRadius => noiseRadius;
        public bool IsSuppressed => suppressed;
        public float AudibleNoiseRadius => suppressed ? suppressedNoiseRadius : noiseRadius;
        public int MagazineSize => magazineSize;
        public float ReloadSeconds => reloadSeconds;
        public float WeightKg => Mathf.Max(0f, weightKg);
        public float HipSpread => hipSpreadDegrees;
        public float AimSpread => aimSpreadDegrees;
        public float SpreadBloomPerShot => spreadBloomPerShot;
        public float MaximumSpreadBloom => maximumSpreadBloom;
        public float SpreadRecoverySeconds => spreadRecoverySeconds;
        public float Recoil => recoilDegrees;
        public float MaximumRecoil => maximumRecoil;
        public LayerMask HitMask => hitMask;

        /// <summary>Initializes a runtime-only weapon definition when authored weapon assets are absent.</summary>
        public void ConfigureRuntimeFallback(string id, string modelName, WeaponSlot weaponSlot,
            FireMode mode, float baseDamage, int magazine, float effectiveRange)
        {
            weaponId = string.IsNullOrWhiteSpace(id) ? "fallback-weapon" : id;
            visualModelName = string.IsNullOrWhiteSpace(modelName) ? "AR4" : modelName;
            displayName = weaponId;
            displayNameFa = "سلاح موقت";
            slot = weaponSlot;
            fireMode = mode;
            damage = Mathf.Clamp(baseDamage, 1f, 250f);
            magazineSize = Mathf.Clamp(magazine, 1, 200);
            range = Mathf.Clamp(effectiveRange, 1f, 500f);
            roundsPerMinute = mode == FireMode.Automatic ? 600f : 360f;
            noiseRadius = 32f;
            reloadSeconds = 1.8f;
            weightKg = weaponSlot == WeaponSlot.Primary ? 3.1f : 0.9f;
        }

        private void OnValidate()
        {
            roundsPerMinute = Mathf.Clamp(roundsPerMinute, 60f, 1200f);
            magazineSize = Mathf.Max(1, magazineSize);
            visualLocalScale = new Vector3(Mathf.Max(0.001f, Mathf.Abs(visualLocalScale.x)),
                Mathf.Max(0.001f, Mathf.Abs(visualLocalScale.y)), Mathf.Max(0.001f, Mathf.Abs(visualLocalScale.z)));
            suppressedNoiseRadius = Mathf.Clamp(suppressedNoiseRadius, 0f, 12f);
            progressionTier = Mathf.Max(0, progressionTier);
            reloadSeconds = Mathf.Max(0f, reloadSeconds);
            if (float.IsNaN(weightKg) || float.IsInfinity(weightKg)) weightKg = 3.2f;
            weightKg = Mathf.Max(0f, weightKg);
            aimSpreadDegrees = Mathf.Min(aimSpreadDegrees, hipSpreadDegrees);
            maximumRecoil = Mathf.Max(recoilDegrees, maximumRecoil);
        }
    }
}