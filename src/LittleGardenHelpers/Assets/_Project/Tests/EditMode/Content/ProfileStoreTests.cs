using System.Collections.Generic;
using System.IO;
using LGH.Core;
using LGH.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LGH.Tests.Content
{
    /// <summary>
    /// FileSaveStore on a real temp directory: profiles/&lt;id&gt;.json, the
    /// one-time import of a pre-v4 profile.json, and startup without a picker.
    /// docs/PROFILES.md §3-§4. The decisions are Core's (ProfileRulesTests);
    /// these prove the files end up where the decisions say.
    /// </summary>
    public class ProfileStoreTests
    {
        private const long Now = 1_789_600_000L;

        private string _root;
        private FileSaveStore _store;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "lgh-profile-store-tests-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _store = new FileSaveStore(_root);
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
        }

        private string RootFile(string name) => Path.Combine(_root, name);

        private string ProfileFile(string name) => Path.Combine(_store.ProfilesDirectory, name);

        private void WriteLegacy(string json) => File.WriteAllText(RootFile(ProfileFiles.LegacyFileName), json);

        private string[] ProfileFileNames()
        {
            if (!Directory.Exists(_store.ProfilesDirectory)) return new string[0];

            var names = new List<string>();
            foreach (string path in Directory.GetFiles(_store.ProfilesDirectory)) names.Add(Path.GetFileName(path));
            names.Sort(System.StringComparer.Ordinal);
            return names.ToArray();
        }

        // --- Fresh install (UI.md §6.11, "The zero-profile state") ---

        [Test]
        public void FreshInstall_CreatesAndSavesProfileOne()
        {
            SaveData opened = _store.LoadStartupProfile(Now);

            Assert.AreEqual("Gardener", opened.PlayerName);
            Assert.AreEqual("reward_star", opened.AvatarId);
            Assert.AreEqual(Now, opened.CreatedAtUnix);
            Assert.AreEqual(SaveData.CurrentSchemaVersion, opened.SchemaVersion);
            CollectionAssert.AreEqual(new[] { ProfileFiles.FileNameFor(opened.ProfileId) }, ProfileFileNames());
            Assert.IsFalse(File.Exists(RootFile(ProfileFiles.LegacyFileName)), "no root save is written any more");
        }

        [Test]
        public void SecondLaunch_OpensTheSameProfile_AndCreatesNothing()
        {
            string id = _store.LoadStartupProfile(Now).ProfileId;

            SaveData again = new FileSaveStore(_root).LoadStartupProfile(Now + 60);

            Assert.AreEqual(id, again.ProfileId);
            Assert.AreEqual(1, _store.ListProfiles().Count);
        }

        // --- Legacy import: first run, second run, crash, corrupt ---

        [Test]
        public void LegacyImport_FirstRun_WritesProfileOneThenArchivesBoth()
        {
            WriteLegacy(SaveFixtures.V3CapturedProfileJson);
            File.WriteAllText(RootFile(ProfileFiles.LegacyBackupName), SaveFixtures.V2CapturedProfileJson);

            Assert.AreEqual(LegacyAction.Import, _store.MigrateLegacySave(Now));

            List<ProfileSummary> profiles = _store.ListProfiles();
            Assert.AreEqual(1, profiles.Count);
            Assert.IsTrue(profiles[0].Readable);
            Assert.AreEqual(1789053033, profiles[0].CreatedAtUnix);
            Assert.AreEqual("reward_star", profiles[0].AvatarId);

            Assert.IsFalse(File.Exists(RootFile(ProfileFiles.LegacyFileName)));
            Assert.IsFalse(File.Exists(RootFile(ProfileFiles.LegacyBackupName)));
            Assert.AreEqual(SaveFixtures.V3CapturedProfileJson, File.ReadAllText(RootFile(ProfileFiles.LegacyArchiveName)));
            Assert.AreEqual(SaveFixtures.V2CapturedProfileJson, File.ReadAllText(RootFile(ProfileFiles.LegacyArchiveBackupName)));
        }

        [Test]
        public void LegacyImport_SecondRun_DoesNothingAndOpensTheImportedProfile()
        {
            WriteLegacy(SaveFixtures.V3CapturedProfileJson);
            string id = _store.LoadStartupProfile(Now).ProfileId;

            Assert.AreEqual(LegacyAction.None, _store.MigrateLegacySave(Now + 60));
            SaveData again = _store.LoadStartupProfile(Now + 60);

            Assert.AreEqual(id, again.ProfileId);
            Assert.AreEqual(212, again.Xp.Xp);
            Assert.AreEqual(1, _store.ListProfiles().Count);
            Assert.AreEqual(ProfileFiles.LegacyArchiveName, Path.GetFileName(Directory.GetFiles(_root, "profile*")[0]));
        }

        /// <summary>
        /// Killed after the profile was written, before the rename: the next
        /// launch finds both, recognises the import by CreatedAtUnix, and only
        /// finishes the archive. No second profile, and play since then is kept.
        /// </summary>
        [Test]
        public void LegacyImport_CrashBeforeArchive_IsFinishedWithoutADuplicate()
        {
            WriteLegacy(SaveFixtures.V3CapturedProfileJson);
            SaveData imported = LegacyMigration.ToProfile(JsonUtility.FromJson<SaveData>(SaveFixtures.V3CapturedProfileJson), null);
            imported.Points = 5_000;
            Assert.IsTrue(_store.Save(imported, Now), "precondition: the profile half of the import landed");

            SaveData opened = _store.LoadStartupProfile(Now + 60);

            Assert.AreEqual(imported.ProfileId, opened.ProfileId);
            Assert.AreEqual(5_000, opened.Points, "the imported profile is not overwritten from the legacy file");
            Assert.AreEqual(1, _store.ListProfiles().Count);
            Assert.IsFalse(File.Exists(RootFile(ProfileFiles.LegacyFileName)));
            Assert.IsTrue(File.Exists(RootFile(ProfileFiles.LegacyArchiveName)));
        }

        /// <summary>Killed mid-write of the import: only a .tmp.json exists, which the scan ignores, so the import runs again.</summary>
        [Test]
        public void LegacyImport_CrashDuringTheWrite_ImportsAgain()
        {
            WriteLegacy(SaveFixtures.V3CapturedProfileJson);
            Directory.CreateDirectory(_store.ProfilesDirectory);
            File.WriteAllText(ProfileFile(ProfileFiles.TempNameFor("0123456789abcdef0123456789abcdef")), "{ \"SchemaVer");

            SaveData opened = _store.LoadStartupProfile(Now);

            Assert.AreEqual(1789053033, opened.CreatedAtUnix);
            Assert.AreEqual(1, _store.ListProfiles().Count);
            Assert.IsTrue(File.Exists(RootFile(ProfileFiles.LegacyArchiveName)));
        }

        [Test]
        public void LegacyImport_UnreadableMainFile_ImportsFromItsBackup()
        {
            LogAssert.ignoreFailingMessages = true;
            WriteLegacy("{ this is not json");
            File.WriteAllText(RootFile(ProfileFiles.LegacyBackupName), SaveFixtures.V3CapturedProfileJson);

            SaveData opened = _store.LoadStartupProfile(Now);

            Assert.AreEqual(1789053033, opened.CreatedAtUnix);
            Assert.AreEqual(212, opened.Xp.Xp);
            Assert.AreEqual("{ this is not json", File.ReadAllText(RootFile(ProfileFiles.LegacyArchiveName)), "the broken file is kept too");
        }

        /// <summary>
        /// Both legacy files unreadable: nothing is renamed or deleted, a fresh
        /// profile #1 opens so the game still starts, and every later launch
        /// tries the import again without creating anything more.
        /// </summary>
        [Test]
        public void LegacyImport_CorruptLegacy_IsLeftUntouched_AndTheGameStillStarts()
        {
            LogAssert.ignoreFailingMessages = true;
            WriteLegacy("{ \"SchemaVersion\": 3, \"Pla");
            File.WriteAllText(RootFile(ProfileFiles.LegacyBackupName), "");

            SaveData opened = _store.LoadStartupProfile(Now);

            Assert.AreEqual("Gardener", opened.PlayerName);
            Assert.AreEqual(Now, opened.CreatedAtUnix, "a fresh profile, not a guess at the broken one");
            Assert.AreEqual("{ \"SchemaVersion\": 3, \"Pla", File.ReadAllText(RootFile(ProfileFiles.LegacyFileName)));
            Assert.IsTrue(File.Exists(RootFile(ProfileFiles.LegacyBackupName)));
            Assert.IsFalse(File.Exists(RootFile(ProfileFiles.LegacyArchiveName)));

            Assert.AreEqual(LegacyAction.KeepUntouched, _store.MigrateLegacySave(Now + 60));
            Assert.AreEqual(opened.ProfileId, _store.LoadStartupProfile(Now + 60).ProfileId);
            Assert.AreEqual(1, _store.ListProfiles().Count);
        }

        /// <summary>An older build run after v4 writes a new root save. It becomes a second profile; the first archive is not overwritten.</summary>
        [Test]
        public void LegacyImport_ANewerLegacySave_BecomesASecondProfile_AndTheArchiveIsNotOverwritten()
        {
            WriteLegacy(SaveFixtures.V3CapturedProfileJson);
            SaveData first = _store.LoadStartupProfile(Now);

            WriteLegacy(SaveFixtures.V2CapturedProfileJson.Replace("1789053033", "1789599999"));
            SaveData opened = _store.LoadStartupProfile(Now + 60);

            List<ProfileSummary> profiles = _store.ListProfiles();
            Assert.AreEqual(2, profiles.Count);
            Assert.AreEqual(first.ProfileId, opened.ProfileId, "§4 order: the older profile still opens first");
            Assert.AreEqual("reward_heart", profiles[1].AvatarId, "the second import takes the first free avatar");
            Assert.AreEqual(SaveFixtures.V3CapturedProfileJson, File.ReadAllText(RootFile(ProfileFiles.LegacyArchiveName)));
            Assert.IsTrue(File.Exists(RootFile("profile.legacy-" + (Now + 60) + ".json")));
        }

        // --- Per-profile files ---

        [Test]
        public void Save_WritesOnlyThatProfilesFiles_WithABackup()
        {
            SaveData profile = _store.CreateProfile("Maria Luz", Now, null);
            profile.Points = 10;
            Assert.IsTrue(_store.Save(profile, Now + 1));

            string id = profile.ProfileId;
            CollectionAssert.AreEqual(new[] { ProfileFiles.BackupNameFor(id), ProfileFiles.FileNameFor(id) }, ProfileFileNames());
            Assert.AreEqual(10, _store.Load(id).Points);
        }

        [Test]
        public void Save_RefusesAProfileWithNoId()
        {
            LogAssert.ignoreFailingMessages = true;
            var anonymous = new SaveData { ProfileId = "" };

            Assert.IsFalse(_store.Save(anonymous, Now));
            Assert.AreEqual(0, ProfileFileNames().Length);
        }

        [Test]
        public void Load_AnUnreadableProfile_FallsBackToItsBackup_AndIsListedEitherWay()
        {
            LogAssert.ignoreFailingMessages = true;
            SaveData profile = _store.CreateProfile("Ana", Now, null);
            profile.Points = 42;
            _store.Save(profile, Now + 1);
            File.WriteAllText(ProfileFile(ProfileFiles.FileNameFor(profile.ProfileId)), "garbage");

            Assert.AreEqual(0, _store.Load(profile.ProfileId).Points, "the backup is the save before the last");
            Assert.IsTrue(_store.ListProfiles()[0].Readable);

            File.WriteAllText(ProfileFile(ProfileFiles.BackupNameFor(profile.ProfileId)), "garbage");
            List<ProfileSummary> listed = _store.ListProfiles();
            Assert.AreEqual(1, listed.Count, "PROFILES.md §3: an unreadable profile is still a tile");
            Assert.IsFalse(listed[0].Readable);
            Assert.IsTrue(File.Exists(ProfileFile(ProfileFiles.FileNameFor(profile.ProfileId))), "and its file is never deleted");
        }

        [Test]
        public void Load_TheFileNameIsTheId()
        {
            SaveData profile = _store.CreateProfile("Ana", Now, null);
            string path = ProfileFile(ProfileFiles.FileNameFor(profile.ProfileId));
            File.WriteAllText(path, File.ReadAllText(path).Replace(profile.ProfileId, "ffffffffffffffffffffffffffffffff"));

            Assert.AreEqual(profile.ProfileId, _store.Load(profile.ProfileId).ProfileId);
        }

        [Test]
        public void ListProfiles_IgnoresBackupsTempsAndStrangers_InPickerOrder()
        {
            SaveData later = _store.CreateProfile("Ben", Now + 100, null);
            SaveData earlier = _store.CreateProfile("Ana", Now, _store.ListProfiles());
            _store.Save(later, Now + 200);
            File.WriteAllText(ProfileFile("notes.json"), "{}");
            File.WriteAllText(ProfileFile(ProfileFiles.TempNameFor(later.ProfileId)), "{}");

            List<ProfileSummary> profiles = _store.ListProfiles();

            Assert.AreEqual(2, profiles.Count);
            Assert.AreEqual(earlier.ProfileId, profiles[0].ProfileId, "CreatedAtUnix ascending, not who saved last");
            Assert.AreEqual("reward_heart", profiles[0].AvatarId, "created second, so the second avatar");
            Assert.AreEqual(earlier.ProfileId, _store.LoadStartupProfile(Now + 300).ProfileId);
        }

        /// <summary>Settings' "Start a new garden" (#28) clears the open child's plots and nobody else's.</summary>
        [Test]
        public void ResetGarden_OnOneProfile_LeavesTheOtherProfilesFileUntouched()
        {
            SaveData ana = _store.CreateProfile("Ana", Now, null);
            SaveData ben = _store.CreateProfile("Ben", Now + 1, _store.ListProfiles());
            ana.Plants.Add(new PlantState { PlotIndex = 0, DefinitionId = "pechay", LastTickUnix = Now });
            ben.Plants.Add(new PlantState { PlotIndex = 1, DefinitionId = "okra", LastTickUnix = Now });
            _store.Save(ana, Now + 2);
            _store.Save(ben, Now + 2);
            string benPath = ProfileFile(ProfileFiles.FileNameFor(ben.ProfileId));
            byte[] benBefore = File.ReadAllBytes(benPath);

            Assert.IsTrue(GardenService.ResetGarden(ana));
            _store.Save(ana, Now + 3);

            Assert.AreEqual(0, _store.Load(ana.ProfileId).Plants.Count);
            CollectionAssert.AreEqual(benBefore, File.ReadAllBytes(benPath));
            Assert.AreEqual(1, _store.Load(ben.ProfileId).Plants.Count);
        }
    }
}
