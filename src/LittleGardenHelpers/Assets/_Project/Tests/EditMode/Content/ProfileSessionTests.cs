using System.Collections.Generic;
using System.IO;
using LGH.Core;
using LGH.Runtime;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace LGH.Tests.Content
{
    /// <summary>
    /// ProfileSession on a real temp directory: cold start, switching
    /// gardener, and teacher mode's add, rename and remove. The guarantee these
    /// exist for is that one child's progress is only ever written to that
    /// child's own file, and that a removed gardener stays removed.
    /// docs/UI.md §6.11, docs/PROFILES.md §3-§4, FEATURE_ISSUES D24.2.
    /// </summary>
    public class ProfileSessionTests
    {
        private const long Now = 1_789_600_000L;

        private static readonly PlantDefinition Crop = new PlantDefinition
        {
            Id = "test-crop",
            StageDurationsSeconds = new[] { 100, 100, 100 },
            WaterDecayPerSecond = 1f / 100_000f,
            WeedSpawnIntervalSeconds = 1_000_000,
            MaxWeedsBeforeStall = 3
        };

        private string _root;
        private FileSaveStore _store;
        private ProfileSession _session;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "lgh-profile-session-tests-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _store = new FileSaveStore(_root);
            _session = new ProfileSession(_store, new DictionaryPlantCatalogue(Crop));
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
        }

        private string LiveFile(string id) => Path.Combine(_store.ProfilesDirectory, ProfileFiles.FileNameFor(id));

        private string RemovedDirectory => Path.Combine(_store.ProfilesDirectory, ProfileFiles.RemovedDirectoryName);

        private SaveData Make(string name, long created)
        {
            return _store.CreateProfile(name, created, _store.ListProfiles());
        }

        // --- Cold start (the matrix in the v4-B1 report) ---

        [Test]
        public void ColdStart_FreshInstall_CreatesGardenerAndOpensIt()
        {
            Assert.AreEqual(ColdStartAction.CreateFirst, _session.ColdStart(Now));

            Assert.AreEqual("Gardener", _session.Active.PlayerName);
            Assert.AreEqual(1, _store.ListProfiles().Count);
        }

        [Test]
        public void ColdStart_OneGardener_OpensItAndCatchesItsPlantsUp()
        {
            SaveData ana = Make("Ana", Now);
            ana.Plants.Add(new PlantState { PlotIndex = 0, DefinitionId = Crop.Id, LastTickUnix = Now });
            _store.Save(ana, Now);

            Assert.AreEqual(ColdStartAction.OpenFirst, _session.ColdStart(Now + 150));

            Assert.AreEqual(ana.ProfileId, _session.Active.ProfileId);
            Assert.AreEqual(1, _session.Active.Plants[0].StageIndex, "150 s of a 100 s stage");
        }

        [Test]
        public void ColdStart_TwoGardeners_OpensNobody_AndSavingWritesNothing()
        {
            SaveData ana = Make("Ana", Now);
            Make("Ben", Now + 1);
            byte[] before = File.ReadAllBytes(LiveFile(ana.ProfileId));

            Assert.AreEqual(ColdStartAction.Ask, _session.ColdStart(Now + 60));

            Assert.IsNull(_session.Active);
            Assert.IsFalse(_session.Save(Now + 61), "autosave and the pause save are no-ops while the picker is up");
            _session.CatchUp(Now + 62);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(LiveFile(ana.ProfileId)));
            Assert.AreEqual(2, _store.ListProfiles().Count);
        }

        [Test]
        public void ColdStart_LegacySaveBesideOneProfile_ImportsItAndAsks()
        {
            Make("Ana", Now);
            File.WriteAllText(Path.Combine(_root, ProfileFiles.LegacyFileName), SaveFixtures.V3CapturedProfileJson);

            Assert.AreEqual(ColdStartAction.Ask, _session.ColdStart(Now + 60));
            Assert.AreEqual(2, _store.ListProfiles().Count);
        }

        [Test]
        public void ColdStart_OneReadableOneCorrupt_Asks_AndTheCorruptFileIsUntouched()
        {
            LogAssert.ignoreFailingMessages = true;
            Make("Ana", Now);
            string broken = LiveFile("0123456789abcdef0123456789abcdef");
            File.WriteAllText(broken, "{ not json");

            Assert.AreEqual(ColdStartAction.Ask, _session.ColdStart(Now + 60));
            Assert.AreEqual("{ not json", File.ReadAllText(broken));
        }

        [Test]
        public void ColdStart_OnlyCorruptProfiles_CreatesAGardener_AndLeavesTheCorruptFile()
        {
            LogAssert.ignoreFailingMessages = true;
            Directory.CreateDirectory(_store.ProfilesDirectory);
            string broken = LiveFile("0123456789abcdef0123456789abcdef");
            File.WriteAllText(broken, "{ not json");

            Assert.AreEqual(ColdStartAction.CreateFirst, _session.ColdStart(Now));

            Assert.AreEqual("Gardener", _session.Active.PlayerName);
            Assert.AreEqual("{ not json", File.ReadAllText(broken));
            Assert.AreEqual(ColdStartAction.Ask, new ProfileSession(_store, new DictionaryPlantCatalogue()).ColdStart(Now + 60),
                "the next launch shows both tiles");
        }

        // --- Switching gardener ---

        /// <summary>
        /// UI.md §6.11 SelectProfile, in order: the outgoing child is saved to
        /// their own file first, and nothing of theirs reaches the incoming
        /// child's file - then or on any later save.
        /// </summary>
        [Test]
        public void Select_SavesTheOutgoingGardenerToItsOwnFile_AndNeverIntoTheIncomingOne()
        {
            SaveData ana = Make("Ana", Now);
            SaveData ben = Make("Ben", Now + 1);
            _session.ColdStart(Now + 10);
            Assert.IsTrue(_session.Select(ana.ProfileId, Now + 10));
            byte[] benBefore = File.ReadAllBytes(LiveFile(ben.ProfileId));

            _session.Active.Points = 777;
            Assert.IsTrue(_session.Select(ben.ProfileId, Now + 20));

            Assert.AreEqual(777, _store.Load(ana.ProfileId).Points, "the outgoing gardener was saved on the way out");
            CollectionAssert.AreEqual(benBefore, File.ReadAllBytes(LiveFile(ben.ProfileId)), "selecting writes nothing to the incoming file");
            Assert.AreEqual(ben.ProfileId, _session.Active.ProfileId);
            Assert.AreEqual(0, _session.Active.Points);

            _session.Active.Points = 5;
            _session.Save(Now + 30);
            Assert.AreEqual(777, _store.Load(ana.ProfileId).Points, "a later save of Ben never touches Ana");
            Assert.AreEqual(5, _store.Load(ben.ProfileId).Points);
        }

        [Test]
        public void Select_CatchesTheIncomingGardenersPlantsUp_AndRaisesChanged()
        {
            SaveData ana = Make("Ana", Now);
            SaveData ben = Make("Ben", Now + 1);
            ben.Plants.Add(new PlantState { PlotIndex = 2, DefinitionId = Crop.Id, LastTickUnix = Now });
            _store.Save(ben, Now + 1);
            _session.ColdStart(Now + 2);
            SaveData raised = null;
            _session.Changed += profile => raised = profile;

            Assert.IsTrue(_session.Select(ben.ProfileId, Now + 250));

            Assert.AreSame(_session.Active, raised);
            Assert.AreEqual(2, _session.Active.Plants[0].StageIndex, "250 s of 100 s stages, integrated from LastTickUnix");
            Assert.AreEqual(Now + 250, _session.Active.Plants[0].LastTickUnix);
            Assert.AreNotEqual(ana.ProfileId, _session.Active.ProfileId);
        }

        [Test]
        public void Select_AnUnreadableGardener_KeepsTheOpenOne()
        {
            LogAssert.ignoreFailingMessages = true;
            SaveData ana = Make("Ana", Now);
            _session.ColdStart(Now + 1);
            File.WriteAllText(LiveFile("0123456789abcdef0123456789abcdef"), "{ not json");

            Assert.IsFalse(_session.Select("0123456789abcdef0123456789abcdef", Now + 2));
            Assert.AreEqual(ana.ProfileId, _session.Active.ProfileId);
        }

        // --- Teacher mode: add and rename ---

        [Test]
        public void Create_RefusesAFullTabletAndAnInvalidName()
        {
            for (int i = 0; i < ProfileRoster.MaxProfiles; i++) Make("Child " + i, Now + i);

            Assert.IsNull(_session.Create("Ninth", "reward_star", Now + 100));
            Assert.AreEqual(ProfileRoster.MaxProfiles, _store.ListProfiles().Count);

            _store.RemoveProfile(_store.ListProfiles()[0].ProfileId, Now + 101);
            Assert.IsNull(_session.Create("   ", "reward_star", Now + 102));
            Assert.IsNotNull(_session.Create("  Juan  Niño ", "reward_star", Now + 103));
            Assert.AreEqual("Juan Niño", _store.ListProfiles()[ProfileRoster.MaxProfiles - 1].PlayerName);
        }

        [Test]
        public void Create_ATakenAvatar_IsSwappedForTheFirstFree()
        {
            Make("Ana", Now);

            SaveData ben = _session.Create("Ben", "reward_star", Now + 1);

            Assert.AreEqual("reward_heart", ben.AvatarId);
        }

        /// <summary>
        /// Renaming the open gardener changes the copy in memory: loading the
        /// file, renaming and saving that would be overwritten by the next
        /// autosave of the stale open copy.
        /// </summary>
        [Test]
        public void Edit_TheOpenGardener_SurvivesTheNextAutosave()
        {
            SaveData ana = Make("Ana", Now);
            _session.ColdStart(Now + 1);

            Assert.IsTrue(_session.Edit(ana.ProfileId, "Maria Angelica", "butterfly", Now + 2));
            _session.Save(Now + 3);

            SaveData onDisk = _store.Load(ana.ProfileId);
            Assert.AreEqual("Maria Angelica", onDisk.PlayerName);
            Assert.AreEqual("butterfly", onDisk.AvatarId);
            Assert.AreEqual("Maria Angelica", _session.Active.PlayerName);
        }

        [Test]
        public void Edit_AnotherGardener_WritesOnlyTheirFile_AndRefusesATakenAvatar()
        {
            SaveData ana = Make("Ana", Now);
            SaveData ben = Make("Ben", Now + 1);
            _session.ColdStart(Now + 2);
            _session.Select(ana.ProfileId, Now + 2);
            byte[] anaBefore = File.ReadAllBytes(LiveFile(ana.ProfileId));

            Assert.IsFalse(_session.Edit(ben.ProfileId, "Ben", "reward_star", Now + 3), "Ana's star");
            Assert.IsTrue(_session.Edit(ben.ProfileId, "Benjie", "tool_glove", Now + 3));

            Assert.AreEqual("Benjie", _store.Load(ben.ProfileId).PlayerName);
            CollectionAssert.AreEqual(anaBefore, File.ReadAllBytes(LiveFile(ana.ProfileId)));
            Assert.AreEqual("Ana", _session.Active.PlayerName);
        }

        // --- Teacher mode: remove (D24.2) ---

        [Test]
        public void Remove_MovesLiveAndBackupToRemoved_AndFreesTheSlot()
        {
            SaveData ana = Make("Ana", Now);
            SaveData ben = Make("Ben", Now + 1);
            _store.Save(ben, Now + 2);
            string benJson = File.ReadAllText(LiveFile(ben.ProfileId));
            _session.ColdStart(Now + 3);
            _session.Select(ana.ProfileId, Now + 3);

            Assert.IsTrue(_session.Remove(ben.ProfileId, Now + 4));

            Assert.IsFalse(File.Exists(LiveFile(ben.ProfileId)));
            Assert.IsFalse(File.Exists(Path.Combine(_store.ProfilesDirectory, ProfileFiles.BackupNameFor(ben.ProfileId))));
            Assert.AreEqual(benJson, File.ReadAllText(Path.Combine(RemovedDirectory, ProfileFiles.FileNameFor(ben.ProfileId))));
            Assert.IsTrue(File.Exists(Path.Combine(RemovedDirectory, ProfileFiles.BackupNameFor(ben.ProfileId))));

            List<ProfileSummary> left = _store.ListProfiles();
            Assert.AreEqual(1, left.Count, "removed files are not scanned");
            Assert.AreEqual(ana.ProfileId, left[0].ProfileId);
            Assert.IsTrue(ProfileRoster.CanAdd(left.Count));
        }

        /// <summary>
        /// The open gardener is saved one last time and unloaded before its
        /// files move, so no autosave afterwards can write profiles/&lt;id&gt;.json back.
        /// </summary>
        [Test]
        public void Remove_TheOpenGardener_UnloadsIt_SoASaveCannotBringItBack()
        {
            SaveData ana = Make("Ana", Now);
            Make("Ben", Now + 1);
            _session.ColdStart(Now + 2);
            _session.Select(ana.ProfileId, Now + 2);
            _session.Active.Points = 42;
            bool raisedNull = false;
            _session.Changed += profile => raisedNull = profile == null;

            Assert.IsTrue(_session.Remove(ana.ProfileId, Now + 3));

            Assert.IsNull(_session.Active);
            Assert.IsTrue(raisedNull);
            Assert.IsFalse(_session.Save(Now + 4));
            Assert.IsFalse(File.Exists(LiveFile(ana.ProfileId)), "not resurrected");
            Assert.AreEqual(1, _store.ListProfiles().Count);
            StringAssert.Contains("\"Points\": 42", File.ReadAllText(Path.Combine(RemovedDirectory, ProfileFiles.FileNameFor(ana.ProfileId))),
                "the last play was archived with it");
        }

        [Test]
        public void Remove_TheLastGardenerThatOpens_IsRefused()
        {
            LogAssert.ignoreFailingMessages = true;
            SaveData ana = Make("Ana", Now);
            string broken = LiveFile("0123456789abcdef0123456789abcdef");
            File.WriteAllText(broken, "{ not json");
            _session.ColdStart(Now + 1);

            Assert.IsFalse(_session.Remove(ana.ProfileId, Now + 2));
            Assert.IsTrue(File.Exists(LiveFile(ana.ProfileId)));

            Assert.IsTrue(_session.Remove("0123456789abcdef0123456789abcdef", Now + 3), "an unreadable tile can go");
            Assert.AreEqual("{ not json", File.ReadAllText(Path.Combine(RemovedDirectory, ProfileFiles.FileNameFor("0123456789abcdef0123456789abcdef"))));
        }

        [Test]
        public void Remove_AgainAfterARestore_NeverOverwritesTheFirstCopy()
        {
            SaveData ana = Make("Ana", Now);
            SaveData ben = Make("Ben", Now + 1);
            Assert.IsTrue(_store.RemoveProfile(ben.ProfileId, Now + 2));
            File.Copy(Path.Combine(RemovedDirectory, ProfileFiles.FileNameFor(ben.ProfileId)), LiveFile(ben.ProfileId));

            Assert.IsTrue(_store.RemoveProfile(ben.ProfileId, Now + 3));

            Assert.IsTrue(File.Exists(Path.Combine(RemovedDirectory, ProfileFiles.FileNameFor(ben.ProfileId))));
            Assert.IsTrue(File.Exists(Path.Combine(RemovedDirectory, ben.ProfileId + "-" + (Now + 3) + ".json")));
            Assert.AreEqual(1, _store.ListProfiles().Count);
            Assert.AreEqual(ana.ProfileId, _store.ListProfiles()[0].ProfileId);
        }

        [Test]
        public void RemoveProfile_NothingOnDisk_IsFalse()
        {
            Assert.IsFalse(_store.RemoveProfile("0123456789abcdef0123456789abcdef", Now));
            Assert.IsFalse(_store.RemoveProfile("not-an-id", Now));
        }
    }
}
