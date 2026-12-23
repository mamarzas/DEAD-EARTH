using System;
using UnityEngine;
using DeadEarth.Characters;
using DeadEarth.Combat;
using DeadEarth.Inventory;

namespace DeadEarth.Survival
{
    public enum SupplyArchetype { Medical, Rations, Ammunition, FieldUtility, Mixed }

    /// <summary>
    /// Deterministic, scarcity-aware loot director. Same cache ID + campaign seed produces
    /// the same manifest, so save/load and multiplayer-ready replication remain predictable.
    /// </summary>
    public sealed class AdaptiveLootDirector : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float scarcity = 0.42f;
        [SerializeField, Range(0f, 1f)] float generosity = 0.35f;
        [SerializeField, Min(1)] int maximumDrops = 3;
        public float Scarcity => scarcity;

        public void Configure(float scarcityLevel, float generosityLevel)
        {
            scarcity = Mathf.Clamp01(scarcityLevel);
            generosity = Mathf.Clamp01(generosityLevel);
        }

        public LootEntry[] Roll(string stableCacheId, SupplyArchetype archetype,
            InventoryService inventory, SurvivalSystem survival, WeaponController weapon)
        {
            int seed = StableHash(stableCacheId + "|" +
                (AdventureSaveSystem.Instance ? AdventureSaveSystem.Instance.Current.campaignMissionId : "01-01"));
            System.Random rng = new System.Random(seed);
            float thirst = survival ? 1f - survival.HydrationNormalized : 0f;
            float hunger = survival ? 1f - survival.NutritionNormalized : 0f;
            float lowAmmo = weapon && weapon.ReserveAmmo < 35 ? 1f : 0f;
            float lowMedical = inventory && inventory.Count("field-medkit") == 0 ? 1f : 0f;
            float need = Mathf.Clamp01(thirst * .28f + hunger * .22f + lowAmmo * .28f + lowMedical * .22f);
            int count = 1 + (rng.NextDouble() < Mathf.Clamp01(generosity * (1f - scarcity) + need * 0.16f) ? 1 : 0);
            if (rng.NextDouble() < generosity * .24f) count++;
            count = Mathf.Clamp(count, 1, maximumDrops);
            LootEntry[] result = new LootEntry[count];
            for (int i = 0; i < count; i++)
            {
                float roll = (float)rng.NextDouble();
                string id;
                int quantity;
                if (archetype == SupplyArchetype.Medical || (archetype == SupplyArchetype.Mixed && roll < .25f + lowMedical * .18f))
                {
                    id = roll < .72f ? "field-medkit" : "bandage";
                    quantity = id == "field-medkit" ? 1 : 1 + rng.Next(2);
                }
                else if (archetype == SupplyArchetype.Rations || (archetype == SupplyArchetype.Mixed && roll < .56f + thirst * .12f + hunger * .12f))
                {
                    id = roll < .52f ? "water-ration" : "food-ration";
                    quantity = 1 + rng.Next(1 + (int)(generosity * 2f));
                }
                else if (archetype == SupplyArchetype.Ammunition || (archetype == SupplyArchetype.Mixed && roll < .83f + lowAmmo * .12f))
                {
                    id = "ammo-current";
                    quantity = 18 + rng.Next(19);
                }
                else
                {
                    string[] utility = { "battery-cell", "painkillers", "energy-bar", "field-notes" };
                    id = utility[rng.Next(utility.Length)];
                    quantity = id == "field-notes" ? 1 : 1 + (rng.NextDouble() < .18 ? 1 : 0);
                }
                result[i] = new LootEntry(id, quantity);
            }
            return result;
        }

        static int StableHash(string value)
        {
            unchecked { int hash = 23; for (int i = 0; i < value.Length; i++) hash = hash * 31 + value[i]; return hash; }
        }
    }

    [Serializable]
    public struct LootEntry
    {
        public string itemId;
        public int quantity;
        public LootEntry(string id, int count) { itemId = id; quantity = count; }
    }
}
