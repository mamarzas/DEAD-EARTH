using UnityEngine;

namespace DeadEarth.Combat
{
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Vector3 Point;
        public readonly Vector3 Direction;
        public readonly GameObject Instigator;

        public DamageInfo(float amount, Vector3 point, Vector3 direction, GameObject instigator)
        {
            Amount = float.IsNaN(amount) || float.IsInfinity(amount) ? 0f : Mathf.Max(0f, amount);
            Point = IsFinite(point) ? point : Vector3.zero;
            Direction = IsFinite(direction) && direction.sqrMagnitude > 0.0001f
                ? direction.normalized
                : Vector3.zero;
            Instigator = instigator;
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        void ApplyDamage(DamageInfo damage);
    }
}