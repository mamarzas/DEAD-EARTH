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
            Amount = Mathf.Max(0f, amount);
            Point = point;
            Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
            Instigator = instigator;
        }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        void ApplyDamage(DamageInfo damage);
    }
}