using System.Collections.Generic;
using UnityEngine;
using DeadEarth.Characters;
using DeadEarth.Combat;
using DeadEarth.Input;
using DeadEarth.Inventory;
using DeadEarth.UI;

namespace DeadEarth.Survival
{
    /// <summary>World cache that rolls an adaptive, persistent manifest on first opening.</summary>
    public sealed class AdaptiveSupplyCache : MonoBehaviour, IInteractable
    {
        [SerializeField] string stableId = "chapter01.cache.default";
        [SerializeField] SupplyArchetype archetype = SupplyArchetype.Mixed;
        [SerializeField] int maximumManifestEntries = 4;
        [SerializeField, Range(0f, 1f)] float scarcity = .42f;
        [SerializeField, Range(0f, 1f)] float generosity = .35f;
        LootEntry[] manifest;
        bool opened;

        public void Configure(string id, SupplyArchetype type, float scarcityLevel = .42f, float generosityLevel = .35f)
        {
            stableId = id;
            archetype = type;
            scarcity = Mathf.Clamp01(scarcityLevel);
            generosity = Mathf.Clamp01(generosityLevel);
        }

        void Start()
        {
            if (AdventureSaveSystem.Instance && AdventureSaveSystem.Instance.HasCompletedWorldAction(stableId))
            {
                opened = true;
                gameObject.SetActive(false);
            }
            if (!GetComponent<Collider>())
            {
                BoxCollider collider = gameObject.AddComponent<BoxCollider>();
                collider.size = new Vector3(1.1f, .8f, .9f);
                collider.center = new Vector3(0f, .4f, 0f);
            }
        }

        public string GetPrompt() => opened
            ? string.Empty
            : FieldUI.L("SEARCH SUPPLY CACHE", "جست‌وجوی جعبه تدارکات");

        public void Interact(GameObject actorObject)
        {
            if (opened || !actorObject) return;
            FieldActor actor = actorObject.GetComponent<FieldActor>();
            if (!actor) actor = actorObject.GetComponentInParent<FieldActor>();
            if (!actor || !actor.Inventory || !actor.Weapon) return;

            AdaptiveLootDirector director = actor.GetComponent<AdaptiveLootDirector>();
            if (!director) director = actor.gameObject.AddComponent<AdaptiveLootDirector>();
            director.Configure(scarcity, generosity);
            SurvivalSystem survival = actor.GetComponent<SurvivalSystem>();
            if (manifest == null)
                manifest = director.Roll(stableId, archetype, actor.Inventory, survival, actor.Weapon);

            if (AdventureSaveSystem.Instance &&
                AdventureSaveSystem.Instance.HasCompletedWorldAction(stableId))
            {
                opened = true;
                gameObject.SetActive(false);
                return;
            }

            int entryCount = Mathf.Min(manifest.Length, maximumManifestEntries);
            var itemIds = new List<string>();
            var quantities = new List<int>();
            int reserveAmmo = 0;
            for (int i = 0; i < entryCount; i++)
            {
                LootEntry entry = manifest[i];
                if (entry.itemId == "ammo-current")
                    reserveAmmo += entry.quantity;
                else
                {
                    itemIds.Add(entry.itemId);
                    quantities.Add(entry.quantity);
                }
            }

            // Validate the entire transfer before mutating ammo, inventory or save state.
            if (!actor.Inventory.CanAddBatch(itemIds.ToArray(), quantities.ToArray())) return;
            if (AdventureSaveSystem.Instance &&
                !AdventureSaveSystem.Instance.TryCompleteWorldAction(stableId)) return;

            if (reserveAmmo > 0) actor.Weapon.AddReserveAmmo(reserveAmmo);
            actor.Snapshot();
            // One Changed event persists inventory, weapon snapshot and opened-cache ID together.
            if (!actor.Inventory.AddBatch(itemIds.ToArray(), quantities.ToArray()))
                return;
            // AddBatch raises Inventory.Changed once; FieldActor.PersistInventory captures
            // the updated inventory, weapon snapshot and completed cache action together.
            opened = true;
            MobileInputService.Instance?.HapticPulse();
            gameObject.SetActive(false);
        }
    }
}
