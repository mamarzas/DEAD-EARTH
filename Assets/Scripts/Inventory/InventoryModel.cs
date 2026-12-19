using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Inventory
{
    [CreateAssetMenu(menuName = "Dead Earth/Item", fileName = "Item_")]
    public sealed class ItemDefinition : ScriptableObject
    {
        public string itemId;
        public string displayNameKey;
        [TextArea] public string descriptionKey;
        public Sprite icon;
        [Min(1)] public int maxStack = 20;
    }

    [Serializable] public sealed class InventoryStack
    {
        public string itemId;
        public int count;
    }

    /// <summary>Inventory for notes, provisions, keepsakes and crafting materials.</summary>
    public sealed class InventoryModel : MonoBehaviour
    {
        [SerializeField, Min(1)] private int capacity = 24;
        [SerializeField] private List<InventoryStack> stacks = new List<InventoryStack>();
        public IReadOnlyList<InventoryStack> Stacks => stacks;
        public event Action Changed;

        public bool TryAdd(string itemId, int count, int maxStack = 20)
        {
            if (string.IsNullOrWhiteSpace(itemId) || count <= 0 || maxStack < 1) return false;
            var existing = stacks.Find(s => s.itemId == itemId);
            if (existing != null && existing.count + count <= maxStack) existing.count += count;
            else if (existing == null && stacks.Count < capacity) stacks.Add(new InventoryStack { itemId = itemId, count = count });
            else return false;
            Changed?.Invoke();
            return true;
        }

        public bool TryRemove(string itemId, int count)
        {
            var stack = stacks.Find(s => s.itemId == itemId);
            if (stack == null || count <= 0 || stack.count < count) return false;
            stack.count -= count;
            if (stack.count == 0) stacks.Remove(stack);
            Changed?.Invoke();
            return true;
        }
    }
}