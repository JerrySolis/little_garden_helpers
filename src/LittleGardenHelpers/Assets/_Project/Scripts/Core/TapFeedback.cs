namespace LGH.Core
{
    /// <summary>
    /// What the garden screen shows for one tap: which plots pop and splash,
    /// how many weeds rise, and the sentence on the message card. The count is
    /// the channel - four plots watered looks like four splashes and says "4".
    /// docs/TOOLS.md §5.
    ///
    /// Every sentence is a literal, never built with string formatting, so a
    /// tap allocates nothing on the managed heap.
    /// </summary>
    public static class TapFeedback
    {
        public const string Planted = "You planted a seed!";
        public const string WateredOne = "Nice watering!";
        public const string WateredTwo = "You watered 2 plants!";
        public const string WateredThree = "You watered 3 plants!";
        public const string WateredFour = "You watered 4 plants!";
        public const string WeededOne = "Weed pulled!";
        public const string WeededTwo = "2 weeds pulled!";
        public const string Harvested = "Harvested! Well done!";
        public const string StillGrowing = "It is still growing. Come back soon!";

        /// <summary>The message card's line for this tap. Past tense, so the child reads what just happened.</summary>
        public static string Message(in TapResult result)
        {
            switch (result.Action)
            {
                case PlotAction.Planted: return Planted;
                case PlotAction.Watered:
                    switch (result.WateredCount)
                    {
                        case 2: return WateredTwo;
                        case 3: return WateredThree;
                        case 4: return WateredFour;
                        default: return WateredOne;
                    }
                case PlotAction.Weeded: return result.WeedsPulled >= 2 ? WeededTwo : WeededOne;
                case PlotAction.Harvested: return Harvested;
                default: return StillGrowing;
            }
        }

        /// <summary>
        /// True if <paramref name="plot"/> swells this tap. A watering pops every
        /// plot it reached; planting and harvesting pop only the tapped plot;
        /// weeding pops nothing (the rising weed is its feedback).
        /// </summary>
        public static bool Pops(in TapResult result, int tappedPlot, int plot)
        {
            switch (result.Action)
            {
                case PlotAction.Watered: return Splashes(result, plot);
                case PlotAction.Planted:
                case PlotAction.Harvested: return plot == tappedPlot;
                default: return false;
            }
        }

        /// <summary>True if water drops rise off <paramref name="plot"/> this tap.</summary>
        public static bool Splashes(in TapResult result, int plot) =>
            result.Action == PlotAction.Watered && plot >= 0 && plot < 31 && (result.WateredMask & (1 << plot)) != 0;

        /// <summary>
        /// Weeds to send rising off the tapped plot, 0 to 2. None with the economy
        /// off, so the pre-economy build looks exactly as it did.
        /// </summary>
        public static int WeedsToShow(in TapResult result, bool economyEnabled)
        {
            if (!economyEnabled || result.Action != PlotAction.Weeded) return 0;
            return result.WeedsPulled < 2 ? result.WeedsPulled : 2;
        }
    }
}
