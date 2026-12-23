using DeadEarth.Characters;
using DeadEarth.Input;
using DeadEarth.Inventory;
using DeadEarth.UI;
using UnityEngine;

public sealed class WorldLootPickup : MonoBehaviour, IInteractable, IActorEmbodimentCue
{
    [SerializeField] private string pickupId;
    [SerializeField] private string itemId;
    [SerializeField] private string displayNameEnglish;
    [SerializeField] private string displayNamePersian;
    [SerializeField, Min(1)] private int quantity = 1;

    private bool collected;
    private bool collectedThisInteraction;
    private string pickupAnimationFamily = "Pickup_SmallItem";
    private float embodiedDuration = 0.62f;

    public string PickupId => pickupId;
    public string ItemId => itemId;
    public int Quantity => Mathf.Max(1, quantity);
    public ActorAction EmbodiedAction => pickupAnimationFamily == "Pickup_Evidence"
        ? ActorAction.Inspect : ActorAction.Pickup;
    public float EmbodiedDuration => Mathf.Clamp(embodiedDuration, 0.25f, 1.4f);
    public string PickupAnimationFamily => pickupAnimationFamily;
    public bool EmbodiedCueValid => collectedThisInteraction;
    public Transform EmbodiedFocusTarget => transform;

    public void Configure(string stablePickupId, string inventoryItemId,
        string englishName, string persianName, int amount = 1,
        string animationFamily = "Pickup_SmallItem", float animationDuration = 0.62f)
    {
        pickupId = stablePickupId;
        itemId = inventoryItemId;
        displayNameEnglish = englishName;
        displayNamePersian = persianName;
        quantity = Mathf.Max(1, amount);
        pickupAnimationFamily = string.IsNullOrWhiteSpace(animationFamily)
            ? "Pickup_SmallItem" : animationFamily;
        embodiedDuration = float.IsNaN(animationDuration) || float.IsInfinity(animationDuration)
            ? 0.62f : Mathf.Clamp(animationDuration, 0.25f, 1.4f);
    }

    void Start()
    {
        if (string.IsNullOrWhiteSpace(pickupId) || string.IsNullOrWhiteSpace(itemId))
        {
            Debug.LogWarning("World loot pickup is missing a stable ID or item ID.", this);
            enabled = false;
            return;
        }

        if (AdventureSaveSystem.Instance &&
            AdventureSaveSystem.Instance.HasCollectedWorldLoot(pickupId))
        {
            collected = true;
            gameObject.SetActive(false);
        }
    }

    public string GetPrompt()
    {
        string english = string.IsNullOrWhiteSpace(displayNameEnglish)
            ? itemId : displayNameEnglish;
        string persian = string.IsNullOrWhiteSpace(displayNamePersian)
            ? english : displayNamePersian;

        return FieldUI.L("PICK UP  /  " + english, "برداشتن  /  " + persian);
    }

    public void Interact(GameObject actor)
    {
        collectedThisInteraction = false;
        if (collected || !actor || !AdventureSaveSystem.Instance) return;

        FieldActor owner = actor.GetComponent<FieldActor>();
        if (!owner) owner = actor.GetComponentInParent<FieldActor>();
        if (!owner || !owner.Inventory) return;

        AdventureSaveSystem save = AdventureSaveSystem.Instance;
        if (save.HasCollectedWorldLoot(pickupId))
        {
            collected = true;
            gameObject.SetActive(false);
            return;
        }

        if (!owner.Inventory.CanAdd(itemId, Quantity)) return;

        // Record the stable pickup ID before Inventory.Changed persists the new stack.
        // This keeps the inventory and collected-ID state in the same save snapshot.
        if (!save.TryCollectWorldLoot(pickupId))
        {
            collected = true;
            gameObject.SetActive(false);
            return;
        }

        if (!owner.Inventory.Add(itemId, Quantity))
        {
            save.RemoveCollectedWorldLoot(pickupId);
            save.Save();
            return;
        }

        save.Save();
        MobileInputService.Instance?.HapticPulse();
        collectedThisInteraction = true;
        collected = true;
        gameObject.SetActive(false);
    }
}