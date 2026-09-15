using System;
using System.Collections.Generic;

namespace LGH.Core
{
    /// <summary>
    /// The shop items a child has bought, one per profile. Buying is permanent
    /// (ECONOMY.md §7.4), so there is no way to remove one.
    ///
    /// Same shape rule as Inventory: public List, JsonUtility-ready, stored on
    /// the profile as SaveData.OwnedTools since schema v3.
    /// </summary>
    [Serializable]
    public class OwnedTools
    {
        public List<string> ItemIds = new List<string>();

        public bool Owns(string itemId) => !string.IsNullOrEmpty(itemId) && ItemIds.Contains(itemId);
    }
}
