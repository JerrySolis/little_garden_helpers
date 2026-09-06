using System.Collections.Generic;
using LGH.Core;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Every badge the game can award, authored in the Inspector.
    ///
    /// Holds LGH.Core's AchievementDefinition directly rather than a Unity-side
    /// copy, so there is no second list to keep in step with the one the rules
    /// are evaluated against.
    /// </summary>
    [CreateAssetMenu(menuName = "Little Garden Helpers/Achievement Catalogue", fileName = "Achievements")]
    public class AchievementCatalogueAsset : ScriptableObject
    {
        [Tooltip("Shown in this order on the badges screen. Put the quickest " +
                 "to earn first so a child sees progress early.")]
        public List<AchievementDefinition> achievements = new List<AchievementDefinition>();

        public AchievementDefinition Find(string id)
        {
            foreach (AchievementDefinition definition in achievements)
            {
                if (definition != null && definition.Id == id) return definition;
            }
            return null;
        }
    }
}
