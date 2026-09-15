using LGH.Runtime;
using NUnit.Framework;

namespace LGH.Tests.Content
{
    /// <summary>
    /// The picker card's heights against docs/UI.md §6.11's tables, and
    /// Settings' four-row card against §6.9's 942. The card sizes itself from
    /// the count at runtime, so a wrong constant would only show on a tablet.
    /// </summary>
    public class ProfilePickerLayoutTests
    {
        [TestCase(1, 636f)]
        [TestCase(2, 636f)]
        [TestCase(3, 948f)]
        [TestCase(4, 948f)]
        [TestCase(5, 1260f)]
        [TestCase(6, 1260f)]
        [TestCase(7, 1572f)]
        [TestCase(8, 1572f)]
        public void ChildCard_IsThe611Table(int profiles, float card)
        {
            Assert.AreEqual(card, ProfilePickerScreen.CardHeightFor(profiles, teacher: false));
        }

        [Test]
        public void TeacherCard_AtEightSlots_Is1736_TheTallestCardInTheGame()
        {
            Assert.AreEqual(1232f, ProfilePickerScreen.GridHeightFor(8));
            Assert.AreEqual(1736f, ProfilePickerScreen.CardHeightFor(LGH.Core.ProfileRoster.TeacherSlots(7), teacher: true));
            Assert.AreEqual(1736f, ProfilePickerScreen.CardHeightFor(LGH.Core.ProfileRoster.TeacherSlots(8), teacher: true));
        }

        [Test]
        public void GardenerCard_EditAndNew()
        {
            Assert.AreEqual(1128f, ProfilePickerScreen.EditCardHeight);
            Assert.AreEqual(940f, ProfilePickerScreen.NewCardHeight);
        }

        [Test]
        public void SettingsCard_FourRows_Is942()
        {
            Assert.AreEqual(510f, SettingsScreen.GridHeightFor(4));
            Assert.AreEqual(942f, SettingsScreen.CardHeightFor(4));
        }
    }
}
