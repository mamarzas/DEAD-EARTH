using UnityEngine;

namespace DeadEarth.Combat
{
    public enum FireMode { SemiAutomatic, Automatic }

    [CreateAssetMenu(menuName = "Dead Earth/Combat/Weapon Definition", fileName = "Weapon_")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [SerializeField] private string weaponId = "weapon_rifle";
        [SerializeField] private FireMode fireMode = FireMode.Automatic;
        [SerializeField, Min(1f)] private float damage = 24f;
        [SerializeField, Min(1f)] private float roundsPerMinute = 600f;
        [SerializeField, Min(1f)] private float range = 120f;
        [SerializeField, Min(1)] private int magazineSize = 30;
        [SerializeField, Min(0f)] private float reloadSeconds = 1.8f;
        [SerializeField, Range(0f, 12f)] private float hipSpreadDegrees = 2.2f;
        [SerializeField, Range(0f, 8f)] private float aimSpreadDegrees = 0.45f;
        [SerializeField, Min(0f)] private float recoilDegrees = 0.8f;
        [SerializeField] private LayerMask hitMask = ~0;

        public string Id => weaponId;
        public FireMode Mode => fireMode;
        public float Damage => damage;
        public float SecondsPerShot => 60f / roundsPerMinute;
        public float Range => range;
        public int MagazineSize => magazineSize;
        public float ReloadSeconds => reloadSeconds;
        public float HipSpread => hipSpreadDegrees;
        public float AimSpread => aimSpreadDegrees;
        public float Recoil => recoilDegrees;
        public LayerMask HitMask => hitMask;
    }
}