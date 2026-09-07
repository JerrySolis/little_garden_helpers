using System;
using System.IO;
using LGH.Core;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// The Data Tier: the player profile as a JSON file in persistentDataPath.
    ///
    /// Writes go to a temporary file first and only then replace the live save,
    /// with the previous save kept as a backup. A tablet losing power mid-save
    /// therefore costs at most the last session, never the whole garden.
    /// </summary>
    public class FileSaveStore
    {
        private const string FileName = "profile.json";
        private const string BackupName = "profile.bak.json";
        private const string TempName = "profile.tmp.json";

        private readonly string _directory;

        public FileSaveStore(string directory = null)
        {
            _directory = directory ?? Application.persistentDataPath;
        }

        private string Path(string name) => System.IO.Path.Combine(_directory, name);

        public bool Exists() => File.Exists(Path(FileName));

        /// <summary>Loads the profile, falling back to the backup if the main file is unreadable.</summary>
        public SaveData Load()
        {
            SaveData data = TryRead(Path(FileName));
            if (data == null)
            {
                data = TryRead(Path(BackupName));
                if (data != null) Debug.LogWarning("[Save] Main save unreadable; recovered from backup.");
            }

            return data == null ? null : SaveMigrator.Migrate(data);
        }

        private SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Failed to read {path}: {e.Message}");
                return null;
            }
        }

        public bool Save(SaveData data, long nowUnix)
        {
            if (data == null) return false;

            data.SchemaVersion = SaveData.CurrentSchemaVersion;
            data.LastSavedAtUnix = nowUnix;

            try
            {
                Directory.CreateDirectory(_directory);

                string temp = Path(TempName);
                File.WriteAllText(temp, JsonUtility.ToJson(data, prettyPrint: true));

                string live = Path(FileName);
                if (File.Exists(live)) File.Copy(live, Path(BackupName), overwrite: true);

                File.Copy(temp, live, overwrite: true);
                File.Delete(temp);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Failed to write profile: {e.Message}");
                return false;
            }
        }
    }
}
