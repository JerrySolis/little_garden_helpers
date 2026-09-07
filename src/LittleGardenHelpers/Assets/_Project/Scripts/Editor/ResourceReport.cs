using System.Text;
using LGH.Runtime;
using UnityEditor;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// Prints what the ResourceSystem can see.
    ///
    /// The one question this answers is "why isn't my new crop showing up?".
    /// Nine times out of ten the asset was saved outside
    /// Assets/_Project/Resources/, which makes it invisible to the game without
    /// any error to notice. Run this and the crop is either in the list or it
    /// is not.
    /// </summary>
    public static class ResourceReport
    {
        [MenuItem("Little Garden Helpers/Log Loaded Resources", priority = 21)]
        public static void Log()
        {
            ResourceSystem.Reload();

            var report = new StringBuilder("[LGH] ResourceSystem sees:\n");

            report.Append("  Crops (").Append(ResourceSystem.AllPlants.Count).Append("): ");
            foreach (PlantDefinitionAsset plant in ResourceSystem.AllPlants)
            {
                report.Append(plant.id).Append(' ');
            }

            QuizAsset quiz = ResourceSystem.Quiz("garden-basics");
            report.Append("\n  Quiz 'garden-basics': ").Append(quiz != null ? quiz.title : "MISSING");

            AchievementCatalogueAsset badges = ResourceSystem.Achievements;
            report.Append("\n  Badge catalogue: ")
                  .Append(badges != null ? badges.achievements.Count + " badges" : "MISSING");

            SoundLibrary sounds = ResourceSystem.Sounds;
            report.Append("\n  Sound library: ");
            if (sounds == null)
            {
                report.Append("MISSING");
            }
            else
            {
                int withClips = 0;
                foreach (SoundEntry entry in sounds.sounds)
                {
                    if (entry != null && entry.clip != null) withClips++;
                }
                report.Append(sounds.Count).Append(" ids, ").Append(withClips).Append(" with clips");
            }

            Debug.Log(report.ToString());
        }
    }
}
