using System.Collections.Generic;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// The profile rules the picker (v4-B) will call, as data: docs/UI.md
    /// §6.11 "The rules this needs in LGH.Core", from docs/PROFILES.md §2-§6.
    /// Plus which file is which, and the legacy-save decision.
    /// </summary>
    public class ProfileRulesTests
    {
        private const string IdA = "0123456789abcdef0123456789abcdef";
        private const string IdB = "fedcba9876543210fedcba9876543210";

        private static ProfileSummary Readable(string id, long created, string avatar = "") => new ProfileSummary
        {
            FileName = id + ".json", ProfileId = id, Readable = true, CreatedAtUnix = created, AvatarId = avatar
        };

        private static ProfileSummary Unreadable(string id) => new ProfileSummary
        {
            FileName = id + ".json", ProfileId = id, Readable = false
        };

        // --- ProfileRoster (PROFILES.md §2, §4) ---

        [Test]
        public void Roster_HoldsEight()
        {
            Assert.AreEqual(8, ProfileRoster.MaxProfiles);
            Assert.IsTrue(ProfileRoster.CanAdd(0));
            Assert.IsTrue(ProfileRoster.CanAdd(7));
            Assert.IsFalse(ProfileRoster.CanAdd(8));
            Assert.IsFalse(ProfileRoster.CanAdd(9));
        }

        [Test]
        public void Roster_TheLastGardenerCannotBeRemoved()
        {
            Assert.IsFalse(ProfileRoster.CanRemove(0));
            Assert.IsFalse(ProfileRoster.CanRemove(1));
            Assert.IsTrue(ProfileRoster.CanRemove(2));
        }

        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, true)]
        [TestCase(8, true)]
        public void Roster_AsksOnColdStartOnlyAtTwoOrMore(int count, bool asks)
        {
            Assert.AreEqual(asks, ProfileRoster.AskOnColdStart(count));
        }

        [Test]
        public void Roster_WithoutAPicker_OpensTheFirstReadableInOrder()
        {
            var sorted = new List<ProfileSummary> { Unreadable(IdB), Readable(IdA, 100) };
            sorted.Sort(ProfileOrder.Compare);

            Assert.AreEqual(IdA, ProfileRoster.OpenWithoutPicker(sorted).ProfileId);
            Assert.IsNull(ProfileRoster.OpenWithoutPicker(new List<ProfileSummary> { Unreadable(IdA) }));
            Assert.IsNull(ProfileRoster.OpenWithoutPicker(new List<ProfileSummary>()));
            Assert.IsNull(ProfileRoster.OpenWithoutPicker(null));
        }

        /// <summary>PROFILES.md §4 and §8: no "last gardener". A later save does not move a child to the front.</summary>
        [Test]
        public void Roster_WithoutAPicker_IgnoresWhoPlayedLast()
        {
            ProfileSummary first = Readable(IdB, 100);
            first.LastSavedAtUnix = 200;
            ProfileSummary second = Readable(IdA, 150);
            second.LastSavedAtUnix = 9_999;
            var sorted = new List<ProfileSummary> { second, first };
            sorted.Sort(ProfileOrder.Compare);

            Assert.AreEqual(IdB, ProfileRoster.OpenWithoutPicker(sorted).ProfileId);
        }

        // --- ProfileNames (PROFILES.md §5) ---

        [Test]
        public void Names_NormalizeTrimsAndCollapsesSpaces()
        {
            Assert.AreEqual("Maria Luz", ProfileNames.Normalize("  Maria   Luz "));
            Assert.AreEqual("Kim Britney", ProfileNames.Normalize("Kim\tBritney"));
            Assert.AreEqual("", ProfileNames.Normalize(null));
            Assert.AreEqual("", ProfileNames.Normalize("   "));
        }

        [TestCase("Maria Luz", true)]
        [TestCase("  Maria   Luz ", true)]
        [TestCase("Niño", true)]
        [TestCase("Ñora José", true)]
        [TestCase("Maria Angelica", true)]
        [TestCase("Christian A.", true)]
        [TestCase("Jean-Luc O'Neil", false)]
        [TestCase("Jean-Luc O'Ne", true)]
        [TestCase("Grade 3", true)]
        [TestCase("M", true)]
        [TestCase("", false)]
        [TestCase("   ", false)]
        [TestCase(null, false)]
        [TestCase("Maria Angelicas", false)]
        [TestCase("Maria \U0001F600", false)]
        [TestCase("Ana_Luz", false)]
        [TestCase("Ana!", false)]
        public void Names_IsValid(string raw, bool valid)
        {
            Assert.AreEqual(valid, ProfileNames.IsValid(raw));
        }

        [Test]
        public void Names_FourteenCharactersIsTheBudget()
        {
            Assert.AreEqual(14, ProfileNames.MaxLength);
            Assert.IsTrue(ProfileNames.IsValid(new string('a', 14)));
            Assert.IsFalse(ProfileNames.IsValid(new string('a', 15)));
            Assert.IsTrue(ProfileNames.IsValid("  " + new string('a', 14) + "  "), "length is counted after trimming");
        }

        [Test]
        public void Names_NormalizeOrDefault()
        {
            Assert.AreEqual("Maria Luz", ProfileNames.NormalizeOrDefault(" Maria  Luz"));
            Assert.AreEqual("Gardener", ProfileNames.NormalizeOrDefault(""));
            Assert.AreEqual("Gardener", ProfileNames.NormalizeOrDefault("\U0001F331"));
        }

        [Test]
        public void Names_DuplicatesAreAllowed()
        {
            Assert.IsTrue(ProfileNames.IsValid("Maria"));
            Assert.AreEqual(ProfileNames.Normalize("Maria"), ProfileNames.Normalize(" Maria "));
        }

        // --- AvatarAssignment (PROFILES.md §6) ---

        [Test]
        public void Avatars_AreTheEightInListOrder()
        {
            CollectionAssert.AreEqual(new[]
            {
                "reward_star", "reward_heart", "butterfly", "icon_water_drop",
                "tool_watering_can", "tool_basket", "tool_seed_packet", "tool_glove"
            }, AvatarAssignment.List);
        }

        [Test]
        public void Avatars_FirstFree()
        {
            Assert.AreEqual("reward_star", AvatarAssignment.FirstFree(new string[0]));
            Assert.AreEqual("reward_star", AvatarAssignment.FirstFree(null));
            Assert.AreEqual("butterfly", AvatarAssignment.FirstFree(new[] { "reward_star", "reward_heart" }));
            Assert.AreEqual("reward_heart", AvatarAssignment.FirstFree(new[] { "reward_star", "", null, "tool_glove" }));
            Assert.AreEqual("reward_star", AvatarAssignment.FirstFree(AvatarAssignment.List), "all eight taken never throws");
        }

        [Test]
        public void Avatars_EmptyFallsBackToListPosition()
        {
            Assert.AreEqual("tool_glove", AvatarAssignment.Resolve("tool_glove", 0));
            Assert.AreEqual("butterfly", AvatarAssignment.Resolve("", 2));
            Assert.AreEqual("reward_star", AvatarAssignment.Resolve(null, 8));
        }

        // --- ProfileOrder (PROFILES.md §4) ---

        [Test]
        public void Order_CreatedAtAscending()
        {
            var list = new List<ProfileSummary> { Readable(IdA, 300), Readable(IdB, 100) };
            list.Sort(ProfileOrder.Compare);

            Assert.AreEqual(IdB, list[0].ProfileId);
        }

        [Test]
        public void Order_SameSecondPair_IsStableWhicheverWayItIsRead()
        {
            var forward = new List<ProfileSummary> { Readable(IdA, 100), Readable(IdB, 100) };
            var backward = new List<ProfileSummary> { Readable(IdB, 100), Readable(IdA, 100) };
            forward.Sort(ProfileOrder.Compare);
            backward.Sort(ProfileOrder.Compare);

            Assert.AreEqual(IdA, forward[0].ProfileId, "ordinal on ProfileId: '0' before 'f'");
            Assert.AreEqual(IdA, backward[0].ProfileId);
        }

        [Test]
        public void Order_UnreadableLast_ByFileName()
        {
            var list = new List<ProfileSummary>
            {
                Unreadable(IdB), Readable(IdB, 999_999), Unreadable(IdA), Readable(IdA, 5)
            };
            list.Sort(ProfileOrder.Compare);

            Assert.IsTrue(list[0].Readable && list[1].Readable);
            Assert.AreEqual(IdA, list[0].ProfileId);
            Assert.AreEqual(IdA + ".json", list[2].FileName);
            Assert.AreEqual(IdB + ".json", list[3].FileName);
        }

        // --- ProfileFiles (PROFILES.md §3) ---

        [Test]
        public void Files_IdsAre32LowercaseHex()
        {
            Assert.IsTrue(ProfileFiles.IsValidId(IdA));
            Assert.IsTrue(ProfileFiles.IsValidId(ProfileFiles.NewId()));
            Assert.IsFalse(ProfileFiles.IsValidId(IdA.ToUpperInvariant().Replace("0", "A")));
            Assert.IsFalse(ProfileFiles.IsValidId(IdA.Substring(1)));
            Assert.IsFalse(ProfileFiles.IsValidId("0123456789abcdef0123456789abcdeg"));
            Assert.IsFalse(ProfileFiles.IsValidId(""));
            Assert.IsFalse(ProfileFiles.IsValidId(null));
        }

        [Test]
        public void Files_NamesPerProfile()
        {
            Assert.AreEqual("profiles", ProfileFiles.DirectoryName);
            Assert.AreEqual(IdA + ".json", ProfileFiles.FileNameFor(IdA));
            Assert.AreEqual(IdA + ".bak.json", ProfileFiles.BackupNameFor(IdA));
            Assert.AreEqual(IdA + ".tmp.json", ProfileFiles.TempNameFor(IdA));
        }

        [TestCase(IdA + ".json", true)]
        [TestCase(IdA + ".bak.json", false)]
        [TestCase(IdA + ".tmp.json", false)]
        [TestCase("profile.json", false)]
        [TestCase("profile.legacy.json", false)]
        [TestCase(IdA + ".JSON", false)]
        [TestCase(IdA, false)]
        [TestCase(null, false)]
        public void Files_OnlyLiveProfileFilesAreScanned(string fileName, bool isProfile)
        {
            Assert.AreEqual(isProfile, ProfileFiles.TryParseProfileFileName(fileName, out string id));
            Assert.AreEqual(isProfile ? IdA : null, id);
        }

        [Test]
        public void Files_ArchiveNameNeverReusesATakenName()
        {
            Assert.AreEqual("profile.legacy.json", ProfileFiles.ArchiveNameFor(ProfileFiles.LegacyArchiveName, false, 42));
            Assert.AreEqual("profile.legacy-42.json", ProfileFiles.ArchiveNameFor(ProfileFiles.LegacyArchiveName, true, 42));
            Assert.AreEqual("profile.legacy.bak-42.json", ProfileFiles.ArchiveNameFor(ProfileFiles.LegacyArchiveBackupName, true, 42));
        }

        // --- LegacyMigration ---

        private static SaveData Legacy(long created) => new SaveData { SchemaVersion = 3, CreatedAtUnix = created };

        [Test]
        public void Legacy_NoFile_DoesNothing()
        {
            Assert.AreEqual(LegacyAction.None, LegacyMigration.Decide(false, null, new List<ProfileSummary>()));
        }

        [Test]
        public void Legacy_FirstRun_Imports()
        {
            Assert.AreEqual(LegacyAction.Import, LegacyMigration.Decide(true, Legacy(100), new List<ProfileSummary>()));
            Assert.AreEqual(LegacyAction.Import, LegacyMigration.Decide(true, Legacy(100), null));
        }

        [Test]
        public void Legacy_Unreadable_IsLeftUntouched()
        {
            Assert.AreEqual(LegacyAction.KeepUntouched, LegacyMigration.Decide(true, null, new List<ProfileSummary>()));
        }

        /// <summary>A run that wrote the profile and stopped before archiving: finish, never import twice.</summary>
        [Test]
        public void Legacy_AlreadyImported_IsArchivedOnly()
        {
            var profiles = new List<ProfileSummary> { Readable(IdA, 100) };

            Assert.AreEqual(LegacyAction.ArchiveOnly, LegacyMigration.Decide(true, Legacy(100), profiles));
        }

        /// <summary>An older build run again after v4 writes a new profile.json with its own creation time.</summary>
        [Test]
        public void Legacy_ANewerLegacySave_IsImportedAsAnotherProfile()
        {
            var profiles = new List<ProfileSummary> { Readable(IdA, 100), Unreadable(IdB) };

            Assert.AreEqual(LegacyAction.Import, LegacyMigration.Decide(true, Legacy(500), profiles));
        }

        [Test]
        public void Legacy_MatchingAnUnreadableProfile_DoesNotCountAsImported()
        {
            var profiles = new List<ProfileSummary> { Unreadable(IdA) };

            Assert.AreEqual(LegacyAction.Import, LegacyMigration.Decide(true, Legacy(0), profiles));
        }

        [Test]
        public void Legacy_TabletFull_IsLeftUntouched()
        {
            var profiles = new List<ProfileSummary>();
            for (int i = 0; i < ProfileRoster.MaxProfiles; i++) profiles.Add(Readable(ProfileFiles.NewId(), 1_000 + i));

            Assert.AreEqual(LegacyAction.KeepUntouched, LegacyMigration.Decide(true, Legacy(100), profiles));
        }

        [Test]
        public void Legacy_ToProfile_FreshIdFirstFreeAvatarNameAndCreationKept()
        {
            SaveData legacy = SaveMigrationV4Tests.CapturedV3();
            var existing = new List<ProfileSummary> { Readable(IdA, 5, "reward_star") };

            SaveData profile = LegacyMigration.ToProfile(legacy, existing);

            Assert.AreEqual(4, profile.SchemaVersion);
            Assert.IsTrue(ProfileFiles.IsValidId(profile.ProfileId));
            Assert.AreNotEqual(IdA, profile.ProfileId);
            Assert.AreEqual("reward_heart", profile.AvatarId);
            Assert.AreEqual("Gardener", profile.PlayerName);
            Assert.AreEqual(1789053033, profile.CreatedAtUnix);
            Assert.AreEqual(212, profile.Xp.Xp);

            Assert.AreEqual("reward_star", LegacyMigration.ToProfile(SaveMigrationV4Tests.CapturedV3(), null).AvatarId);
        }
    }
}
