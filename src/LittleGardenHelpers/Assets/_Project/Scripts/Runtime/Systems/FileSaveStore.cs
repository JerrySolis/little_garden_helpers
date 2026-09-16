using System;
using System.Collections.Generic;
using System.IO;
using LGH.Core;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// The Data Tier: one JSON file per child under persistentDataPath/profiles/,
    /// named by ProfileId (docs/PROFILES.md §3). The directory is the index.
    ///
    /// Writes go to a temporary file first and only then replace the live save,
    /// with the previous save kept as a backup. A tablet losing power mid-save
    /// therefore costs at most the last session, never the whole garden.
    ///
    /// This class reads, writes and moves files. Which file is which, the
    /// order, and what to do with a pre-v4 profile.json are LGH.Core rules
    /// (ProfileFiles, ProfileOrder, ProfileRoster, LegacyMigration).
    /// </summary>
    public class FileSaveStore
    {
        private readonly string _root;

        /// <param name="directory">The save root. Null means Application.persistentDataPath; tests pass a temp directory.</param>
        public FileSaveStore(string directory = null)
        {
            _root = directory ?? Application.persistentDataPath;
        }

        public string ProfilesDirectory => Path.Combine(_root, ProfileFiles.DirectoryName);

        private string RootFile(string name) => Path.Combine(_root, name);

        private string ProfileFile(string name) => Path.Combine(ProfilesDirectory, name);

        /// <summary>
        /// Startup with no picker: import a pre-v4 profile.json if there is
        /// one, then open the first readable profile in PROFILES.md §4 order,
        /// or create profile #1 ("Gardener", reward_star) if none can be
        /// opened. Never returns null. The game itself starts through
        /// <see cref="ProfileSession.ColdStart"/>, which asks at two or more.
        /// </summary>
        public SaveData LoadStartupProfile(long nowUnix)
        {
            MigrateLegacySave(nowUnix);

            List<ProfileSummary> profiles = ListProfiles();
            ProfileSummary chosen = ProfileRoster.OpenWithoutPicker(profiles);
            SaveData profile = chosen != null ? Load(chosen.ProfileId) : null;

            return profile ?? CreateProfile(ProfileNames.DefaultName, nowUnix, profiles);
        }

        /// <summary>
        /// Every profile file, readable or not, in PROFILES.md §4 order.
        /// Reads each one (falling back to its backup); at eight small files
        /// that is the whole cost of the scan.
        /// </summary>
        public List<ProfileSummary> ListProfiles()
        {
            var profiles = new List<ProfileSummary>();
            if (!Directory.Exists(ProfilesDirectory)) return profiles;

            foreach (string path in Directory.GetFiles(ProfilesDirectory, "*.json"))
            {
                string fileName = Path.GetFileName(path);
                if (!ProfileFiles.TryParseProfileFileName(fileName, out string id)) continue;

                profiles.Add(ProfileSummary.From(fileName, id, ReadWithBackup(id)));
            }

            profiles.Sort(ProfileOrder.Compare);
            return profiles;
        }

        /// <summary>
        /// Loads one profile, falling back to its backup if the main file is
        /// unreadable, and migrates it. The file name is the id: a ProfileId
        /// inside the JSON that disagrees (a file copied by hand) is corrected.
        /// </summary>
        public SaveData Load(string profileId)
        {
            if (!ProfileFiles.IsValidId(profileId)) return null;

            SaveData data = ReadWithBackup(profileId);
            if (data == null) return null;

            data = SaveMigrator.Migrate(data);
            data.ProfileId = profileId;
            return data;
        }

        /// <summary>A new, saved profile with the first avatar nobody on the tablet holds.</summary>
        public SaveData CreateProfile(string playerName, long nowUnix, IReadOnlyList<ProfileSummary> existing)
        {
            var taken = new List<string>();
            if (existing != null)
            {
                foreach (ProfileSummary summary in existing)
                {
                    if (summary != null && summary.Readable) taken.Add(summary.AvatarId);
                }
            }

            return CreateProfile(playerName, AvatarAssignment.FirstFree(taken), nowUnix);
        }

        /// <summary>A new, saved profile with the avatar the teacher chose on the gardener card.</summary>
        public SaveData CreateProfile(string playerName, string avatarId, long nowUnix)
        {
            SaveData profile = SaveData.NewProfile(ProfileNames.NormalizeOrDefault(playerName), nowUnix);
            profile.AvatarId = avatarId;

            Save(profile, nowUnix);
            return profile;
        }

        /// <summary>
        /// Teacher mode's Remove: moves profiles/&lt;id&gt;.json and its backup
        /// into profiles/removed/, never deleting either (FEATURE_ISSUES D24.2).
        /// A name already taken there gets the time as a suffix, so removing a
        /// restored profile again never overwrites the first copy. The backup
        /// moves first and the live file last: the live move is the commit, and
        /// a run killed before it leaves the gardener on the tablet.
        /// </summary>
        public bool RemoveProfile(string profileId, long nowUnix)
        {
            if (!ProfileFiles.IsValidId(profileId)) return false;
            if (!File.Exists(ProfileFile(ProfileFiles.FileNameFor(profileId)))) return false;

            try
            {
                string removed = Path.Combine(ProfilesDirectory, ProfileFiles.RemovedDirectoryName);
                Directory.CreateDirectory(removed);

                MoveInto(removed, ProfileFiles.TempNameFor(profileId), nowUnix);
                MoveInto(removed, ProfileFiles.BackupNameFor(profileId), nowUnix);
                MoveInto(removed, ProfileFiles.FileNameFor(profileId), nowUnix);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Could not move profile {profileId} to {ProfileFiles.RemovedDirectoryName}/: {e.Message}");
                return false;
            }
        }

        private void MoveInto(string directory, string fileName, long nowUnix)
        {
            string from = ProfileFile(fileName);
            if (!File.Exists(from)) return;

            string target = ProfileFiles.ArchiveNameFor(fileName, File.Exists(Path.Combine(directory, fileName)), nowUnix);
            File.Move(from, Path.Combine(directory, target));
        }

        /// <summary>Writes the profile to profiles/&lt;ProfileId&gt;.json atomically, keeping the previous file as .bak.json.</summary>
        public bool Save(SaveData data, long nowUnix)
        {
            if (data == null) return false;
            if (!ProfileFiles.IsValidId(data.ProfileId))
            {
                Debug.LogError($"[Save] Refusing to write a profile with no valid id ('{data.ProfileId}').");
                return false;
            }

            data.SchemaVersion = SaveData.CurrentSchemaVersion;
            data.LastSavedAtUnix = nowUnix;

            try
            {
                Directory.CreateDirectory(ProfilesDirectory);

                string temp = ProfileFile(ProfileFiles.TempNameFor(data.ProfileId));
                File.WriteAllText(temp, JsonUtility.ToJson(data, prettyPrint: true));

                string live = ProfileFile(ProfileFiles.FileNameFor(data.ProfileId));
                if (File.Exists(live)) File.Copy(live, ProfileFile(ProfileFiles.BackupNameFor(data.ProfileId)), overwrite: true);

                File.Copy(temp, live, overwrite: true);
                File.Delete(temp);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Failed to write profile {data.ProfileId}: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// Moves a pre-v4 root profile.json into profiles/ as its own profile,
        /// once. The order is what makes it safe to be killed at any point: the
        /// new profile is written and read back before the legacy pair is
        /// renamed, and the rename is the commit. Nothing is ever deleted.
        /// Returns what LegacyMigration decided (KeepUntouched if the write
        /// could not be verified).
        /// </summary>
        public LegacyAction MigrateLegacySave(long nowUnix)
        {
            string legacyPath = RootFile(ProfileFiles.LegacyFileName);
            if (!File.Exists(legacyPath)) return LegacyAction.None;

            SaveData legacy = TryRead(legacyPath) ?? TryRead(RootFile(ProfileFiles.LegacyBackupName));
            List<ProfileSummary> profiles = ListProfiles();
            LegacyAction action = LegacyMigration.Decide(true, legacy, profiles);

            switch (action)
            {
                case LegacyAction.Import:
                    SaveData profile = LegacyMigration.ToProfile(legacy, profiles);
                    if (!Save(profile, nowUnix) || Load(profile.ProfileId)?.CreatedAtUnix != profile.CreatedAtUnix)
                    {
                        Debug.LogError("[Save] Could not write the imported profile; profile.json is kept and will be tried again.");
                        return LegacyAction.KeepUntouched;
                    }
                    ArchiveLegacy(nowUnix);
                    Debug.Log($"[Save] Imported profile.json as {ProfileFiles.DirectoryName}/{ProfileFiles.FileNameFor(profile.ProfileId)}.");
                    return action;

                case LegacyAction.ArchiveOnly:
                    ArchiveLegacy(nowUnix);
                    return action;

                case LegacyAction.KeepUntouched:
                    Debug.LogError(legacy == null
                        ? "[Save] profile.json and its backup are unreadable; both left untouched."
                        : "[Save] This tablet already holds the most gardeners it can; profile.json left untouched.");
                    return action;

                default:
                    return action;
            }
        }

        private void ArchiveLegacy(long nowUnix)
        {
            MoveAside(ProfileFiles.LegacyFileName, ProfileFiles.LegacyArchiveName, nowUnix);
            MoveAside(ProfileFiles.LegacyBackupName, ProfileFiles.LegacyArchiveBackupName, nowUnix);
        }

        /// <summary>A rename, never over an existing file. A failure leaves the file in place for the next launch.</summary>
        private void MoveAside(string fromName, string archiveName, long nowUnix)
        {
            string from = RootFile(fromName);
            try
            {
                if (!File.Exists(from)) return;

                string target = ProfileFiles.ArchiveNameFor(archiveName, File.Exists(RootFile(archiveName)), nowUnix);
                File.Move(from, RootFile(target));
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Could not archive {fromName}: {e.Message}");
            }
        }

        private SaveData ReadWithBackup(string profileId)
        {
            SaveData data = TryRead(ProfileFile(ProfileFiles.FileNameFor(profileId)));
            if (data != null) return data;

            data = TryRead(ProfileFile(ProfileFiles.BackupNameFor(profileId)));
            if (data != null) Debug.LogWarning($"[Save] Profile {profileId} unreadable; recovered from backup.");
            return data;
        }

        private static SaveData TryRead(string path)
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
    }
}
