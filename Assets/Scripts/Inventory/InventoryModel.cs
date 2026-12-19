using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Inventory
{
    [Serializable] public sealed class InventoryStack
    {
        public string itemId;
        public int count;
    }

    /// <summary>
    /// Legacy scene-local inventory model. New gameplay systems should use InventoryService
    /// so item definitions and stacking rules have one authoritative source.
    /// </summary>
    public sealed class InventoryModel : MonoBehaviour
    {
        [SerializeField, Min(1)] private int capacity = 24;
        [SerializeField] private List<InventoryStack> stacks = new List<InventoryStack>();
        public IReadOnlyList<InventoryStack> Stacks => stacks;
        public event Action Changed;

        public bool TryAdd(string itemId, int count, int maxStack = 20)
        {
            if (string.IsNullOrWhiteSpace(itemId) || count <= 0 || maxStack < 1) return false;

            int existingCapacity = 0;
            for (int i = 0; i < stacks.Count; i++)
                if (stacks[i] != null && stacks[i].itemId == itemId)
                    existingCapacity += Mathf.Max(0, maxStack - stacks[i].count);

            int freeSlots = Mathf.Max(0, capacity - stacks.Count);
            if (existingCapacity + freeSlots * maxStack < count) return false;

            int remaining = count;
            for (int i = 0; i < stacks.Count && remaining > 0; i++)
            {
                InventoryStack stack = stacks[i];
                if (stack == null || stack.itemId != itemId || stack.count >= maxStack) continue;
                int moved = Mathf.Min(remaining, maxStack - stack.count);
                stack.count += moved;
                remaining -= moved;
            }

            while (remaining > 0 && stacks.Count < capacity)
            {
                int moved = Mathf.Min(remaining, maxStack);
                stacks.Add(new InventoryStack { itemId = itemId, count = moved });
                remaining -= moved;
            }

            Changed?.Invoke();
            return true;
        }

        public bool TryRemove(string itemId, int count)
        {
            if (string.IsNullOrWhiteSpace(itemId) || count <= 0) return false;
            int total = 0;
            for (int i = 0; i < stacks.Count; i++)
                if (stacks[i] != null && stacks[i].itemId == itemId) total += stacks[i].count;
            if (total < count) return false;

            int remaining = count;
            for (int i = stacks.Count - 1; i >= 0 && remaining > 0; i--)
            {
                InventoryStack stack = stacks[i];
                if (stack == null || stack.itemId != itemId) continue;
                int removed = Mathf.Min(remaining, stack.count);
                stack.count -= removed;
                remaining -= removed;
                if (stack.count <= 0) stacks.RemoveAt(i);
            }
            Changed?.Invoke();
            return true;
        }
    }
}