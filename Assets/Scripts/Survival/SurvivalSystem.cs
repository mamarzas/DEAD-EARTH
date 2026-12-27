using System;
using UnityEngine;
using DeadEarth.Characters;
using DeadEarth.Combat;
using DeadEarth.Inventory;

namespace DeadEarth.Survival
{
    /// <summary>
    /// Persistent survival simulation. Values are normalized 0..100 and drain in game time.
    /// The system deliberately owns needs; it does not duplicate health, inventory or campaign state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SurvivalSystem : MonoBehaviour
    {
        [Header("Needs")]
        [SerializeField, Range(0f, 100f)] float hydration = 100f;
        [SerializeField, Range(0f, 100f)] float nutrition = 100f;
        [SerializeField, Range(0f, 100f)] float fatigue = 0f;
        [SerializeField, Range(0f, 100f)] float stress = 0f;
        [Header("Simulation rates per real-time minute")]
        [SerializeField, Min(0f)] float hydrationDrain = 1.15f;
        [SerializeField, Min(0f)] float nutritionDrain = 0.62f;
        [SerializeField, Min(0f)] float fatigueGain = 1.65f;
        [SerializeField, Min(0f)] float fatigueRecovery = 3.5f;

        FieldActor actor;
        InventoryService inventory;
        HealthComponent health;
        ActorEmbodiment embodiment;
        float eventTimer;
        float saveTimer;
        bool initialized;
        System.Random random;

        public float Hydration => hydration;
        public float Nutrition => nutrition;
        public float Fatigue => fatigue;
        public float Stress => stress;
        public float HydrationNormalized => hydration / 100f;
        public float NutritionNormalized => nutrition / 100f;
        public event Action Changed;
        public event Action<string, string> FieldEvent;

        public void Bind(FieldActor owner, InventoryService bag, HealthComponent body, ActorEmbodiment physiology)
        {
            actor = owner; inventory = bag; health = body; embodiment = physiology;
            AdventureSaveData save = AdventureSaveSystem.Instance ? AdventureSaveSystem.Instance.Current : null;
            if (save != null && save.hasSurvivalState)
            {
                hydration = Mathf.Clamp(save.survivalHydration, 0f, 100f);
                nutrition = Mathf.Clamp(save.survivalNutrition, 0f, 100f);
                fatigue = Mathf.Clamp(save.survivalFatigue, 0f, 100f);
                stress = Mathf.Clamp(save.survivalStress, 0f, 100f);
            }
            else
            {
                hydration = nutrition = 100f;
                fatigue = stress = 0f;
            }
            random = new System.Random((int)(DateTime.UtcNow.Ticks ^ (long)GetInstanceID()));
            eventTimer = UnityEngine.Random.Range(75f, 145f);
            initialized = true;
            Save(true);
            Changed?.Invoke();
        }

        void Update()
        {
            if (!initialized || Time.timeScale <= 0f || !health || !health.IsAlive) return;
            float dt = Time.deltaTime;
            CharacterController controller = actor ? actor.GetComponent<CharacterController>() : null;
            float movementSpeed = controller ? controller.velocity.magnitude : 0f;
            bool moving = movementSpeed > 0.25f;
            bool sprinting = movementSpeed > 3.2f;
            float activity = sprinting ? 1.8f : moving ? 1.22f : 1f;
            hydration = Mathf.Max(0f, hydration - hydrationDrain * activity * dt / 60f);
            nutrition = Mathf.Max(0f, nutrition - nutritionDrain * dt / 60f);
            if (moving) fatigue = Mathf.Min(100f, fatigue + fatigueGain * (sprinting ? 2.1f : 1f) * dt / 60f);
            else fatigue = Mathf.Max(0f, fatigue - fatigueRecovery * dt / 60f);
            stress = Mathf.MoveTowards(stress, 0f, 0.32f * dt);
            if (actor && actor.Weapon) actor.Weapon.SetSurvivalFatigue(fatigue / 100f);
            if (hydration <= 0f) health.ApplyDamage(new DamageInfo(1.35f * dt, transform.position, Vector3.zero, null));
            if (nutrition <= 0f) health.ApplyDamage(new DamageInfo(0.72f * dt, transform.position, Vector3.zero, null));
            if (hydration < 20f || nutrition < 18f)
            {
                stress = Mathf.Min(100f, stress + 0.12f * dt);
                if (embodiment) embodiment.AddStressImpulse(0.003f * dt);
            }
            eventTimer -= dt;
            if (eventTimer <= 0f) EvaluateAdaptiveEvent();
            saveTimer += dt;
            if (saveTimer >= 12f)
            {
                saveTimer = 0f;
                Save(false);
                if (actor) actor.Snapshot();
                AdventureSaveSystem.SaveCurrent();
            }
        }

        void EvaluateAdaptiveEvent()
        {
            // Lightweight director: event odds react to the player's current needs and recent behavior.
            float danger = (100f - hydration) * 0.34f + (100f - nutrition) * 0.24f + fatigue * 0.22f + stress * 0.20f;
            double roll = random.NextDouble();
            if (danger > 72f && roll < 0.48)
            {
                stress = Mathf.Min(100f, stress + 8f);
                if (embodiment) embodiment.AddStressImpulse(0.32f);
            }
            else if (danger < 24f && roll < 0.18)
            {
                fatigue = Mathf.Max(0f, fatigue - 3f);
            }
            eventTimer = Mathf.Lerp(165f, 70f, Mathf.Clamp01(danger / 100f)) * (0.78f + (float)random.NextDouble() * 0.44f);
            Changed?.Invoke();
            if (danger > 72f && roll < 0.48)
                FieldEvent?.Invoke("warning", "بدن شما تحت فشار است. آب، غذا و استراحت را در اولویت قرار دهید.");
            else if (danger < 24f && roll < 0.18)
                FieldEvent?.Invoke("recovery", "چند دقیقه استراحت، تمرکز شما را بهتر کرده است.");
        }

        public bool Use(string itemId)
        {
            if (!inventory || !health || !health.IsAlive || string.IsNullOrWhiteSpace(itemId)) return false;
            switch (itemId)
            {
                case "water-ration":
                    if (hydration >= 98f || !inventory.RemoveSilently(itemId, 1)) return false;
                    hydration = Mathf.Min(100f, hydration + 38f);
                    stress = Mathf.Max(0f, stress - 4f);
                    break;
                case "food-ration":
                    if (nutrition >= 98f || !inventory.RemoveSilently(itemId, 1)) return false;
                    nutrition = Mathf.Min(100f, nutrition + 34f);
                    fatigue = Mathf.Max(0f, fatigue - 5f);
                    break;
                case "field-medkit":
                    bool injury = embodiment && embodiment.Physiology.OverallInjury > 0.01f;
                    if (health.CurrentHealth >= health.MaximumHealth - 1f && !injury) return false;
                    if (!inventory.RemoveSilently(itemId, 1)) return false;
                    health.Heal(55f);
                    if (embodiment) embodiment.RecoverInjuries(0.62f);
                    break;
                case "bandage":
                    if (health.CurrentHealth >= health.MaximumHealth - 1f &&
                        (!embodiment || embodiment.Physiology.OverallInjury < 0.04f)) return false;
                    if (!inventory.RemoveSilently(itemId, 1)) return false;
                    health.Heal(18f);
                    if (embodiment) embodiment.RecoverInjuries(0.24f);
                    break;
                case "painkillers":
                    if (stress < 8f && (!embodiment || embodiment.Physiology.OverallInjury < 0.08f)) return false;
                    if (!inventory.RemoveSilently(itemId, 1)) return false;
                    stress = Mathf.Max(0f, stress - 24f);
                    if (embodiment) embodiment.RecoverInjuries(0.12f);
                    break;
                case "energy-bar":
                    if (nutrition >= 98f || !inventory.RemoveSilently(itemId, 1)) return false;
                    nutrition = Mathf.Min(100f, nutrition + 19f);
                    fatigue = Mathf.Max(0f, fatigue - 9f);
                    break;
                default: return false;
            }
            Save(false);
            if (actor) actor.Snapshot();
            // Inventory.Changed commits the inventory and the refreshed survival/weapon
            // snapshot in one immediate AdventureSaveSystem write.
            inventory.NotifyChanged();
            Changed?.Invoke();
            return true;
        }

        public bool ConsumeBattery(int amount)
        {
            if (!inventory || amount <= 0 || !inventory.Remove("battery-cell", amount)) return false;
            // Inventory.Remove raises Changed; FieldActor.PersistInventory captures the
            // stack and commits it with the current survival/weapon snapshot exactly once.
            return true;
        }

        public void AddStress(float amount)
        {
            if (!float.IsNaN(amount) && !float.IsInfinity(amount))
            {
                stress = Mathf.Clamp(stress + amount, 0f, 100f);
                if (embodiment) embodiment.AddStressImpulse(amount * 0.025f);
                Changed?.Invoke();
            }
        }

        public void RegisterSprint(float seconds)
        {
            if (seconds > 0f) fatigue = Mathf.Clamp(fatigue + seconds * 0.11f, 0f, 100f);
        }

        void Save(bool immediate)
        {
            if (!AdventureSaveSystem.Instance) return;
            AdventureSaveData data = AdventureSaveSystem.Instance.Current;
            data.hasSurvivalState = true;
            data.survivalHydration = hydration;
            data.survivalNutrition = nutrition;
            data.survivalFatigue = fatigue;
            data.survivalStress = stress;
            if (immediate) AdventureSaveSystem.SaveCurrentImmediate();
        }

        void OnDisable() { if (initialized) Save(true); }
    }
}
