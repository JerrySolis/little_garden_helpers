using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// Builds the Android APK.
    ///
    /// There is no command-line switch that builds a Unity player - the only
    /// way in is -executeMethod calling BuildPipeline.BuildPlayer - so an APK
    /// that anyone but the person at the keyboard can produce needs this file
    /// to exist. That matters here: the manuscript's Alpha Testing table is
    /// written as if an APK had been installed on real tablets, and until the
    /// build is one repeatable command it is nobody's job.
    ///
    ///   Unity.exe -batchmode -nographics -projectPath &lt;project&gt; \
    ///             -buildTarget Android \
    ///             -executeMethod LGH.EditorTools.BuildAndroid.Apk \
    ///             -logFile &lt;log&gt;
    ///
    /// Output goes to Builds/ at the repository root, which .gitignore already
    /// covers. An APK must never be committed - it is 30-odd MB of derived
    /// bytes that Git LFS would carry forever.
    /// </summary>
    public static class BuildAndroid
    {
        [MenuItem("Little Garden Helpers/Build Android APK", priority = 40)]
        public static void Apk()
        {
            var scenes = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled) scenes.Add(scene.path);
            }

            if (scenes.Count == 0)
            {
                Fail("no enabled scenes in Build Settings - add Assets/_Project/Scenes/Garden.unity.");
                return;
            }

            // Switching platform reimports every asset in the project, which is
            // minutes on the i3 / 4 GB floor. Say so rather than looking hung.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.Log($"[LGH] Switching active build target from " +
                          $"{EditorUserBuildSettings.activeBuildTarget} to Android. This reimports " +
                          "the whole project once and takes minutes on a 4 GB machine.");

                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Android, BuildTarget.Android))
                {
                    Fail("could not switch the active build target to Android. Is Android Build " +
                         "Support installed for this editor?");
                    return;
                }
            }

            // An APK, not an App Bundle: this is side-loaded onto borrowed
            // tablets, and .aab cannot be installed with adb.
            EditorUserBuildSettings.buildAppBundle = false;

            string outputDir = Path.Combine(RepositoryRoot(), "Builds");
            Directory.CreateDirectory(outputDir);

            string apk = Path.Combine(outputDir,
                $"{SanitisedProductName()}-{PlayerSettings.bundleVersion}.apk");

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Fail($"build {summary.result} with {summary.totalErrors} error(s) after " +
                     $"{summary.totalTime.TotalSeconds:F0}s. See the log above.");
                return;
            }

            // summary.totalSize is the uncompressed content, which on this
            // project reads about four times the file Android actually
            // installs. The number that belongs in the manuscript is the one on
            // disk, so report that first and keep the other for contrast.
            long onDisk = new FileInfo(apk).Length;

            Debug.Log($"[LGH] APK built: {apk}\n" +
                      $"  {onDisk / (1024f * 1024f):F1} MB on disk " +
                      $"({summary.totalSize / (1024f * 1024f):F1} MB uncompressed), " +
                      $"{summary.totalTime.TotalSeconds:F0}s, " +
                      $"backend {PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)}, " +
                      $"architectures {PlayerSettings.Android.targetArchitectures}, " +
                      $"min SDK {(int)PlayerSettings.Android.minSdkVersion}, " +
                      $"target SDK {(int)PlayerSettings.Android.targetSdkVersion}");

            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        /// <summary>
        /// The repo root, three levels above Assets/ (Assets -&gt;
        /// LittleGardenHelpers -&gt; src -&gt; repo). Builds/ lives outside the
        /// Unity project so Unity never tries to import an APK.
        /// </summary>
        private static string RepositoryRoot() =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));

        private static string SanitisedProductName()
        {
            var clean = new System.Text.StringBuilder();
            foreach (char c in PlayerSettings.productName)
            {
                clean.Append(char.IsLetterOrDigit(c) ? c : '-');
            }

            return clean.ToString().Trim('-');
        }

        /// <summary>
        /// Batch mode returns 0 on a failed -executeMethod unless the method
        /// says otherwise, so this exits explicitly. Nothing that reads a build
        /// log should have to grep it to find out whether the build worked.
        /// </summary>
        private static void Fail(string message)
        {
            Debug.LogError("[LGH] APK build failed: " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
