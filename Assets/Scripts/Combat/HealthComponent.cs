using System;
using UnityEngine;

namespace DeadEarth.Combat
{
    [DisallowMultipleComponent]
    public sealed class HealthComponent : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float maximumHealth = 100f;
        [SerializeField] private bool destroyOnDeath;

        public float CurrentHealth { get; private set; }
        public float MaximumHealth => maximumHealth;
        public bool IsAlive => CurrentHealth > 0f;
        public float Normalized => maximumHealth <= 0f ? 0f : Mathf.Clamp01(CurrentHealth / maximumHealth);
        public event Action<float, float, DamageInfo> Damaged;
        public event Action Died;
        public event Action<float> Healed;

        private void Awake()
        {
            SanitizeMaximumHealth();
            CurrentHealth = Mathf.Clamp(CurrentHealth <= 0f ? maximumHealth : CurrentHealth, 0f, maximumHealth);
        }

        private void OnValidate() => SanitizeMaximumHealth();

        private void SanitizeMaximumHealth()
        {
            if (float.IsNaN(maximumHealth) || float.IsInfinity(maximumHealth))
                maximumHealth = 100f;
            maximumHealth = Mathf.Max(1f, maximumHealth);
        }

        public void ApplyDamage(DamageInfo damage)
        {
            // Reject invalid external values before they can poison the health state with NaN.
            if (!IsAlive || !IsFinite(damage.Amount) || damage.Amount <= 0f) return;

            float before = CurrentHealth;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - damage.Amount);
            if (CurrentHealth >= before) return;

            Damaged?.Invoke(CurrentHealth, maximumHealth, damage);
            if (CurrentHealth <= 0f)
            {
                Died?.Invoke();
                if (destroyOnDeath) Destroy(gameObject, 2f);
            }
        }

        public float Heal(float amount)
        {
            if (!IsAlive || !IsFinite(amount) || amount <= 0f) return 0f;

            float applied = Mathf.Min(amount, maximumHealth - CurrentHealth);
            if (applied <= 0f) return 0f;
            CurrentHealth += applied;
            Healed?.Invoke(applied);
            return applied;
        }

        public void SetMaximumHealth(float value, bool refill = true)
        {
            if (!IsFinite(value) || value < 1f) return;
            maximumHealth = value;
            CurrentHealth = refill ? maximumHealth : Mathf.Clamp(CurrentHealth, 0f, maximumHealth);
        }

        public void RestoreFull()
        {
            SanitizeMaximumHealth();
            CurrentHealth = maximumHealth;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}