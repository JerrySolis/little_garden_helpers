using System.Collections.Generic;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// The rules "Who is playing?" and teacher mode call (v4-B1): when a cold
    /// start asks, which tiles offer Remove, the add tile, the avatar grid and
    /// a gardener card's Save. docs/UI.md §6.11, docs/PROFILES.md §2-§6.
    /// </summary>
    public class ProfilePickerRulesTests
    {
        private const string IdA = "0123456789abcdef0123456789abcdef";
        private const string IdB = "fedcba9876543210fedcba9876543210";
        private const string IdC = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

        private static ProfileSummary Readable(string id, long created, string avatar = "") => new ProfileSummary
        {
            FileName = id + ".json", ProfileId = id, Readable = true, CreatedAtUnix = created, AvatarId = avatar
        };

        private static ProfileSummary Unreadable(string id) => new ProfileSummary
        {
            FileName = id + ".json", ProfileId = id, Readable = false
        };

        // --- Cold start (UI.md §6.11, "Where it sits in the loop") ---

        [Test]
        public void ColdStart_NoProfiles_CreatesTheFirst()
        {
            Assert.AreEqual(ColdStartAction.CreateFirst, ProfileRoster.ColdStart(new List<ProfileSummary>()));
            Assert.AreEqual(ColdStartAction.CreateFirst, ProfileRoster.ColdStart(null));
        }

        [Test]
        public void ColdStart_OneReadable_OpensItWithoutAsking()
        {
            Assert.AreEqual(ColdStartAction.OpenFirst,
                ProfileRoster.ColdStart(new List<ProfileSummary> { Readable(IdA, 1) }));
        }

        [Test]
        public void ColdStart_TwoOrMore_Asks_EvenWhenOneOfThemIsUnreadable()
        {
            Assert.AreEqual(ColdStartAction.Ask,
                ProfileRoster.ColdStart(new List<ProfileSummary> { Readable(IdA, 1), Readable(IdB, 2) }));
            Assert.AreEqual(ColdStartAction.Ask,
                ProfileRoster.ColdStart(new List<ProfileSummary> { Readable(IdA, 1), Unreadable(IdB) }));
        }

        /// <summary>
        /// A picker of only "Ask your teacher" tiles has no tile that opens and
        /// no close disc on a cold start - a dead end. Create a gardener instead;
        /// the unreadable files are left where they are.
        /// </summary>
        [Test]
        public void ColdStart_OnlyUnreadableProfiles_CreatesAGardener_NotADeadEnd()
        {
            Assert.AreEqual(ColdStartAction.CreateFirst,
                ProfileRoster.ColdStart(new List<ProfileSummary> { Unreadable(IdA) }));
            Assert.AreEqual(ColdStartAction.CreateFirst,
                ProfileRoster.ColdStart(new List<ProfileSummary> { Unreadable(IdA), Unreadable(IdB) }));
        }

        // --- Remove (UI.md §6.11, "The last gardener cannot be removed") ---

        [Test]
        public void CanRemoveGardener_NotTheLastReadable()
        {
            var one = new List<ProfileSummary> { Readable(IdA, 1) };
            var two = new List<ProfileSummary> { Readable(IdA, 1), Readable(IdB, 2) };

            Assert.IsFalse(ProfileRoster.CanRemoveGardener(one, IdA));
            Assert.IsTrue(ProfileRoster.CanRemoveGardener(two, IdA));
            Assert.IsFalse(ProfileRoster.CanRemoveGardener(two, IdC), "not on the tablet");
        }

        [Test]
        public void CanRemoveGardener_AnUnreadableTileCounts_ButNeverAsTheLastGardener()
        {
            var profiles = new List<ProfileSummary> { Readable(IdA, 1), Unreadable(IdB) };

            Assert.IsFalse(ProfileRoster.CanRemoveGardener(profiles, IdA), "the only gardener that opens");
            Assert.IsTrue(ProfileRoster.CanRemoveGardener(profiles, IdB), "an unreadable tile opens nothing");
        }

        [TestCase(0, 1)]
        [TestCase(1, 2)]
        [TestCase(7, 8)]
        [TestCase(8, 8)]
        [TestCase(9, 8)]
        public void TeacherSlots_AddTileUntilEight(int count, int slots)
        {
            Assert.AreEqual(slots, ProfileRoster.TeacherSlots(count));
        }

        // --- Avatars on the gardener card (PROFILES.md §6) ---

        [Test]
        public void Avatars_IndexOf()
        {
            Assert.AreEqual(0, AvatarAssignment.IndexOf("reward_star"));
            Assert.AreEqual(7, AvatarAssignment.IndexOf("tool_glove"));
            Assert.AreEqual(-1, AvatarAssignment.IndexOf("tomato_3_ripe"));
            Assert.AreEqual(-1, AvatarAssignment.IndexOf(null));
        }

        [Test]
        public void Avatars_TakenByOthers_ResolvesEmptyAtPosition_AndSkipsSelfAndUnreadable()
        {
            var sorted = new List<ProfileSummary>
            {
                Readable(IdA, 1, "tool_glove"),
                Readable(IdB, 2, ""),
                Unreadable(IdC)
            };

            CollectionAssert.AreEqual(new[] { "tool_glove", "reward_heart" }, AvatarAssignment.TakenByOthers(sorted, null));
            CollectionAssert.AreEqual(new[] { "reward_heart" }, AvatarAssignment.TakenByOthers(sorted, IdA));
            Assert.AreEqual(0, AvatarAssignment.TakenByOthers(null, IdA).Count);
        }

        [Test]
        public void Avatars_CellState()
        {
            var taken = new List<string> { "reward_heart" };

            Assert.AreEqual(AvatarCell.Own, AvatarAssignment.CellFor("reward_star", "reward_star", taken));
            Assert.AreEqual(AvatarCell.Taken, AvatarAssignment.CellFor("reward_heart", "reward_star", taken));
            Assert.AreEqual(AvatarCell.Free, AvatarAssignment.CellFor("butterfly", "reward_star", taken));
            Assert.AreEqual(AvatarCell.Free, AvatarAssignment.CellFor("butterfly", "reward_star", null));
        }

        // --- Save on the gardener card ---

        [Test]
        public void Edit_ValidName_IsTidiedAndWrittenWithTheAvatar()
        {
            SaveData profile = SaveData.NewProfile("Gardener", 1);

            Assert.IsTrue(ProfileEdit.Apply(profile, "  Juan   Niño ", "butterfly"));

            Assert.AreEqual("Juan Niño", profile.PlayerName);
            Assert.AreEqual("butterfly", profile.AvatarId);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("Maria Angelica1")]
        public void Edit_InvalidName_ChangesNothing(string raw)
        {
            SaveData profile = SaveData.NewProfile("Ana", 1);

            Assert.IsFalse(ProfileEdit.Apply(profile, raw, "butterfly"));

            Assert.AreEqual("Ana", profile.PlayerName);
            Assert.AreEqual("reward_star", profile.AvatarId);
        }

        [Test]
        public void Edit_AnAvatarNotOnTheList_ChangesNothing()
        {
            SaveData profile = SaveData.NewProfile("Ana", 1);

            Assert.IsFalse(ProfileEdit.Apply(profile, "Ben", "tomato_3_ripe"));
            Assert.IsFalse(ProfileEdit.Apply(null, "Ben", "butterfly"));
            Assert.AreEqual("Ana", profile.PlayerName);
        }

        [Test]
        public void Files_RemovedDirectory()
        {
            Assert.AreEqual("removed", ProfileFiles.RemovedDirectoryName);
        }
    }
}
