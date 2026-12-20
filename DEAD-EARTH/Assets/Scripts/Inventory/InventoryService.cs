using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Inventory
{
    [Serializable]
    public sealed class InventorySlot
    {
        public string itemId;
        public int quantity;
        public InventorySlot(string id, int count) { itemId = id; quantity = count; }
    }

    public sealed class InventoryService : MonoBehaviour
    {
        [SerializeField, Min(1)] private int capacity = 24;
        private readonly List<InventorySlot> slots = new List<InventorySlot>();
        private readonly Dictionary<string, ItemDefinition> definitions = new Dictionary<string, ItemDefinition>();
        public IReadOnlyList<InventorySlot> Slots => slots;
        public event Action Changed;

        public void RegisterDefinition(ItemDefinition definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.Id)) return;
            definitions[definition.Id] = definition;
        }

        public int Count(string id)
        {
            int total = 0;
            for (int i = 0; i < slots.Count; i++)
                if (slots[i].itemId == id) total += slots[i].quantity;
            return total;
        }

        public bool Add(string id, int amount)
        {
            if (amount <= 0 || !definitions.TryGetValue(id, out ItemDefinition item)) return false;
            int existingCapacity = 0;
            for (int i = 0; i < slots.Count; i++)
                if (slots[i].itemId == id)
                    existingCapacity += Mathf.Max(0, item.MaxStack - slots[i].quantity);
            int freeSlots = Mathf.Max(0, capacity - slots.Count);
            if (existingCapacity + freeSlots * item.MaxStack < amount) return false;

            int remaining = amount;
            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                InventorySlot slot = slots[i];
                if (slot.itemId != id || slot.quantity >= item.MaxStack) continue;
                int moved = Mathf.Min(remaining, item.MaxStack - slot.quantity);
                slot.quantity += moved; remaining -= moved;
            }
            while (remaining > 0 && slots.Count < capacity)
            {
                int moved = Mathf.Min(remaining, item.MaxStack);
                slots.Add(new InventorySlot(id, moved)); remaining -= moved;
            }
            Changed?.Invoke();
            return true;
        }

        public bool Remove(string id, int amount)
        {
            if (amount <= 0 || Count(id) < amount) return false;
            int remaining = amount;
            for (int i = slots.Count - 1; i >= 0 && remaining > 0; i--)
            {
                if (slots[i].itemId != id) continue;
                int removed = Mathf.Min(remaining, slots[i].quantity);
                slots[i].quantity -= removed; remaining -= removed;
                if (slots[i].quantity <= 0) slots.RemoveAt(i);
            }
            Changed?.Invoke();
            return true;
        }

        public bool Has(string id, int amount) { return amount >= 0 && Count(id) >= amount; }
    }
}