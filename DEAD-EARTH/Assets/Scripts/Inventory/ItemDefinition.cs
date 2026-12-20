using UnityEngine;

namespace DeadEarth.Inventory
{
    [CreateAssetMenu(menuName = "Dead Earth/Inventory/Item", fileName = "Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string itemId;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField, Min(1)] private int maxStack = 20;
        [SerializeField] private Sprite icon;

        public string Id => itemId;
        public string DisplayName => displayName;
        public string Description => description;
        public int MaxStack => Mathf.Max(1, maxStack);
        public Sprite Icon => icon;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(itemId)) itemId = name.Trim().ToLowerInvariant().Replace(" ", "-");
            maxStack = Mathf.Max(1, maxStack);
        }
    }
}