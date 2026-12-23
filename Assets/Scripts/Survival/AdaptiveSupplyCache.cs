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
        LootEntry[] manifest;
        bool opened;

        public void Configure(string id, SupplyArchetype type)
        {
            stableId = id;
            archetype = type;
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
            SurvivalSystem survival = actor.GetComponent<SurvivalSystem>();
            if (manifest == null)
                manifest = director.Roll(stableId, archetype, actor.Inventory, survival, actor.Weapon);

            int transferred = 0;
            for (int i = 0; i < manifest.Length && transferred < maximumManifestEntries; i++)
            {
                LootEntry entry = manifest[i];
                if (entry.itemId == "ammo-current")
                {
                    actor.Weapon.AddReserveAmmo(entry.quantity);
                    transferred++;
                    continue;
                }
                if (actor.Inventory.CanAdd(entry.itemId, entry.quantity) &&
                    actor.Inventory.Add(entry.itemId, entry.quantity)) transferred++;
            }
            if (transferred == 0) return;
            if (AdventureSaveSystem.Instance)
            {
                AdventureSaveSystem.Instance.TryCompleteWorldAction(stableId);
                AdventureSaveSystem.SaveCurrent();
            }
            opened = true;
            MobileInputService.Instance?.HapticPulse();
            gameObject.SetActive(false);
        }
    }
}
