using LGH.Core;
using LGH.Runtime;
using UnityEditor;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// Moves the garden forward in time so a whole growth cycle can be shown in
    /// a defence without anyone waiting for it.
    ///
    /// Growth is measured against the wall clock, from each plant's
    /// LastTickUnix to now, so the way to skip forward is to move LastTickUnix
    /// *backwards*: a plant whose last tick was six hours ago is a plant that
    /// has been alone for six hours. Nothing here touches the device clock or
    /// the simulator - the rules in LGH.Core run exactly as they do in a build.
    ///
    /// That also means a skip is a skip of NEGLECT. Water drains and weeds
    /// sprout across the skipped hours as well, so a crop that comes back dry,
    /// weedy and short of ripe is the game working. The demo to show a panel is
    /// water, skip, water, skip, harvest.
    ///
    /// EDITOR ONLY, and it stays that way: this file lives in LGH.Editor, whose
    /// asmdef is "includePlatforms": ["Editor"], so the assembly is never
    /// compiled into an Android or Windows player. [MenuItem] is UnityEditor
    /// API besides, which does not exist in a build. A child cannot reach it.
    /// </summary>
    public static class DebugTimeSkip
    {
        private const int SecondsPerHour = 3600;

        [MenuItem("Little Garden Helpers/Debug/Skip Ahead 1 Hour", priority = 60)]
        public static void SkipOneHour() => SkipHours(1);

        [MenuItem("Little Garden Helpers/Debug/Skip Ahead 6 Hours", priority = 61)]
        public static void SkipSixHours() => SkipHours(6);

        [MenuItem("Little Garden Helpers/Debug/Skip Ahead 1 Day", priority = 62)]
        public static void SkipOneDay() => SkipHours(24);

        /// <summary>
        /// Ages every plant in the loaded profile by <paramref name="hours"/>.
        /// Public so it can also be driven headlessly with -executeMethod.
        /// </summary>
        public static void SkipHours(int hours)
        {
            if (hours <= 0) return;
            long seconds = (long)hours * SecondsPerHour;

            if (Application.isPlaying) SkipWhilePlaying(seconds, hours);
            else SkipOnDisk(seconds, hours);
        }

        /// <summary>
        /// In Play mode the live profile is the truth, not the file. Age it,
        /// run the same catch-up the game runs when it returns from the
        /// background, then save. The garden redraws itself within half a
        /// second - PlotManager polls - so nothing here touches a view.
        /// </summary>
        private static void SkipWhilePlaying(long seconds, int hours)
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.Profile == null)
            {
                Debug.LogWarning("[LGH] Nothing to skip: no profile is loaded yet.");
                return;
            }

            int plants = Age(game.Profile, seconds);
            game.CatchUpAllPlants();
            game.SaveNow();
            Report(plants, hours, "in play mode");
        }

        /// <summary>
        /// Out of Play mode there is no GameManager, so every saved profile is
        /// edited directly - there is no "current" gardener on disk. No
        /// catch-up is needed: the game advances every plant to the present
        /// the next time it loads. A pre-v4 profile.json is not touched; Play
        /// once to import it.
        /// </summary>
        private static void SkipOnDisk(long seconds, int hours)
        {
            var store = new FileSaveStore();
            long now = new SystemClock().UtcNowUnix;
            int profiles = 0;
            int plants = 0;

            foreach (ProfileSummary summary in store.ListProfiles())
            {
                SaveData profile = summary.Readable ? store.Load(summary.ProfileId) : null;
                if (profile == null) continue;

                plants += Age(profile, seconds);
                store.Save(profile, now);
                profiles++;
            }

            if (profiles == 0)
            {
                Debug.LogWarning("[LGH] Nothing to skip: no saved profile in " +
                                 store.ProfilesDirectory + ". Press Play and plant something first.");
                return;
            }

            Report(plants, hours, $"in {profiles} saved profile(s)");
        }

        private static int Age(SaveData profile, long seconds)
        {
            foreach (PlantState plant in profile.Plants) plant.LastTickUnix -= seconds;
            return profile.Plants.Count;
        }

        private static void Report(int plants, int hours, string where)
        {
            Debug.Log($"[LGH] Skipped {hours}h {where}: {plants} plant(s) aged. " +
                      "They were unwatered and unweeded for those hours, so expect dry soil and weeds.");
        }
    }
}
