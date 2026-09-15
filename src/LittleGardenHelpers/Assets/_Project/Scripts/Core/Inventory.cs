using System;
using System.Collections.Generic;

namespace LGH.Core
{
    /// <summary>How many of one item the child is holding.</summary>
    [Serializable]
    public class InventoryStack
    {
        public string ItemId = "";
        public int Count;
    }

    /// <summary>
    /// Items held between harvest and sale, one per profile.
    ///
    /// Shaped for JsonUtility - public fields and a List, no Dictionary, no
    /// properties - so it can be added to SaveData as it is. It is deliberately
    /// NOT on SaveData yet: that is a schema bump with a migration, and it
    /// belongs to its own change (LGH-8), not to this one.
    ///
    /// Same refusal rule as Wallet: a request that cannot be met returns false
    /// and leaves every count untouched.
    /// </summary>
    [Serializable]
    public class Inventory
    {
        /// <summary>One entry per item held, in the order first received. Never holds a zero count.</summary>
        public List<InventoryStack> Stacks = new List<InventoryStack>();

        public int CountOf(string itemId) => Find(itemId)?.Count ?? 0;

        /// <summary>Adds items. Returns false for a missing id or a count below one.</summary>
        public bool Add(string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return false;

            InventoryStack stack = Find(itemId);
            if (stack == null)
            {
                Stacks.Add(new InventoryStack { ItemId = itemId, Count = count });
            }
            else
            {
                stack.Count += count;
            }
            return true;
        }

        /// <summary>Removes items only if that many are held. Returns false and changes nothing otherwise.</summary>
        public bool TryRemove(string itemId, int count)
        {
            if (count <= 0) return false;

            InventoryStack stack = Find(itemId);
            if (stack == null || stack.Count < count) return false;

            stack.Count -= count;
            if (stack.Count == 0) Stacks.Remove(stack);
            return true;
        }

        private InventoryStack Find(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;

            foreach (InventoryStack stack in Stacks)
            {
                if (stack.ItemId == itemId) return stack;
            }
            return null;
        }
    }
}
