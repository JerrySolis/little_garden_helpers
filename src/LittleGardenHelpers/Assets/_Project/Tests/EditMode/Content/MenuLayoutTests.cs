using LGH.Runtime;
using NUnit.Framework;

namespace LGH.Tests.Content
{
    /// <summary>
    /// The main menu card's vertical budget after Today's Jobs was re-sited
    /// under Play: docs/UI.md §6.3 and §6.10 for the card, docs/GROWTH.md §8.2
    /// for the new row.
    ///
    /// The card sizes and row positions live as constants on
    /// <see cref="MainMenuScreen"/> and the builder reads them, so a number
    /// only exists once. This holds that one copy to the budget - a row moved
    /// without moving the card, or a card grown without moving the rows, is a
    /// gap or an overhang that only shows on a tablet.
    ///
    /// Written in the style of ProfilePickerLayoutTests: the spec table is
    /// restated here, and the shipped constants are asserted to follow from it.
    /// </summary>
    public class MenuLayoutTests
    {
        private const float Margin = 40f;
        private const float RowHeight = 132f;
        private const float PlayHeight = 200f;
        private const float BigGap = 40f;
        private const float TightGap = 32f;

        /// <summary>Where Play's band starts, unchanged since §6.3 put the tip board above it.</summary>
        private const float PlayTop = 832f;

        /// <summary>Top-anchored with a centred pivot, so a row's y is -(top + height / 2).</summary>
        private static float Y(float top, float height) => -(top + height / 2f);

        /// <summary>16:10 budget tablet, 800 x 1280: the floor device, docs/UI.md §2.</summary>
        private const float FloorHalfHeight = 910.8f;

        [Test]
        public void EveryRowY_FollowsTheBudget()
        {
            float playTop = PlayTop;
            float challengeTop = playTop + PlayHeight + BigGap;          //  832 + 200 + 40 = 1072
            float utilityTop = challengeTop + RowHeight + BigGap;         // 1072 + 132 + 40 = 1244
            float makersTop = utilityTop + RowHeight + TightGap;          // 1244 + 132 + 32 = 1408

            Assert.AreEqual(Y(playTop, PlayHeight), MainMenuScreen.PlayY, "Play");
            Assert.AreEqual(Y(challengeTop, RowHeight), MainMenuScreen.ChallengeY, "Today's Jobs");
            Assert.AreEqual(Y(utilityTop, RowHeight), MainMenuScreen.UtilityRowY, "Market | Settings");
            Assert.AreEqual(Y(makersTop, RowHeight), MainMenuScreen.MakersWideY, "Who made this?");
        }

        [Test]
        public void EconomyOnCard_EndsOneMarginBelowTheCreditsRow()
        {
            float makersBottom = -MainMenuScreen.MakersWideY + RowHeight / 2f;   // 1540
            Assert.AreEqual(1540f, makersBottom);
            Assert.AreEqual(makersBottom + Margin, MainMenuScreen.CardHeight);
            Assert.AreEqual(1580f, MainMenuScreen.CardHeight);
        }

        /// <summary>
        /// With the economy off there is no Market, so Makers | Settings is the
        /// last row and the credits never get one of their own.
        /// </summary>
        [Test]
        public void EconomyOffCard_EndsOneMarginBelowTheUtilityRow()
        {
            float utilityBottom = -MainMenuScreen.UtilityRowY + RowHeight / 2f;  // 1376
            Assert.AreEqual(1376f, utilityBottom);
            Assert.AreEqual(utilityBottom + Margin, MainMenuScreen.CardHeightNoMarket);
            Assert.AreEqual(1416f, MainMenuScreen.CardHeightNoMarket);
        }

        /// <summary>
        /// Today's Jobs cost the card 172 units. It still has to fit the floor
        /// device, and it does with more room than the teacher picker - which
        /// is the tallest card the game ships (ProfilePickerLayoutTests).
        /// </summary>
        [Test]
        public void BothCards_ClearTheFloorDevice()
        {
            float on = MainMenuScreen.CardHeight / 2f;
            float off = MainMenuScreen.CardHeightNoMarket / 2f;

            Assert.AreEqual(790f, on);
            Assert.AreEqual(708f, off);
            Assert.Less(on, FloorHalfHeight, "the menu card is taller than the 16:10 tablet");
            Assert.AreEqual(120.8f, FloorHalfHeight - on, 0.01f, "clearance, economy on");
            Assert.AreEqual(202.8f, FloorHalfHeight - off, 0.01f, "clearance, economy off");

            float picker = ProfilePickerScreen.CardHeightFor(LGH.Core.ProfileRoster.TeacherSlots(8), teacher: true) / 2f;
            Assert.Less(on, picker, "the menu must not become the tallest card in the game");
        }

        /// <summary>
        /// Both cards grew by exactly the new row and its gap, and nothing
        /// above Play moved - the tip board's reflow band is unchanged.
        /// </summary>
        [Test]
        public void TheGrowth_IsExactlyOneRowAndOneGap()
        {
            const float was = 1408f;
            const float wasNoMarket = 1244f;

            Assert.AreEqual(RowHeight + BigGap, MainMenuScreen.CardHeight - was);
            Assert.AreEqual(RowHeight + BigGap, MainMenuScreen.CardHeightNoMarket - wasNoMarket);
        }
    }
}
