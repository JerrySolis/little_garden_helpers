namespace LGH.Core
{
    /// <summary>
    /// Turns "how much content is loaded" and "how far has the garden scene
    /// deserialised" into the one number the loading bar draws.
    ///
    /// This is a rule, not glue, which is why it is here and under test rather
    /// than sitting as arithmetic inside LoadingScreen. The rule is:
    ///
    ///   the bar reaches 1 when, and only when, BOTH phases are finished.
    ///
    /// That is the whole point of the two-phase split. A bar that fills on
    /// scene deserialisation alone reaches 100% with the content load still
    /// queued behind it, and the freeze that follows reads to a child as "it
    /// broke" - which is the one thing this screen exists to prevent.
    ///
    /// Engine-free on purpose: it is float arithmetic with edge cases, so it
    /// can be checked in milliseconds by the EditMode suite instead of by
    /// watching a tablet boot. See docs/UI.md §6.2.
    /// </summary>
    public static class LoadProgress
    {
        /// <summary>
        /// How much of the bar the resource phase owns.
        ///
        /// Weighted where the bytes are, not picked round. The content phase pulls
        /// eight ScriptableObjects whose references reach 54 further assets,
        /// including the 20 clips of a 12 MB audio pack; the scene phase is one
        /// already-built scene. Neither has been profiled, so if a cold start on
        /// the floor device shows the split is wrong, this is the one number to
        /// change - and the tests pin the behaviour, not the value.
        ///
        /// Note the two phases run at once, not one after the other: the scene
        /// load is started before the first content step. So this is a weight,
        /// not a running order, and the bar can be fed by either phase at any
        /// moment.
        /// </summary>
        public const float ResourceShare = 0.6f;

        /// <summary>
        /// AsyncOperation.progress stops here while allowSceneActivation is
        /// false; the last tenth is the activation itself. Divide by this or
        /// the bar visibly stalls at 90% on every launch.
        /// </summary>
        public const float SceneCeiling = 0.9f;

        /// <summary>
        /// The fill the bar should be moving towards.
        ///
        /// Both phases advance at once - the scene load is started before the
        /// first content step runs - so this is a weighted sum rather than a
        /// sequence. Whichever finishes first simply stops contributing.
        /// </summary>
        /// <param name="stepsDone">Content load steps finished.</param>
        /// <param name="stepCount">
        /// Content load steps in total. Zero or fewer means there is nothing to
        /// load, which counts as loaded: a bar stuck at zero because a clone has
        /// no content is worse than a bar that fills over an empty game.
        /// </param>
        /// <param name="sceneProgress">AsyncOperation.progress, unmapped.</param>
        public static float Combine(int stepsDone, int stepCount, float sceneProgress)
        {
            float resource = stepCount <= 0 ? 1f : Clamp01((float)stepsDone / stepCount);
            float scene = Clamp01(sceneProgress / SceneCeiling);

            return Clamp01(resource * ResourceShare + scene * (1f - ResourceShare));
        }

        /// <summary>
        /// True when there is genuinely nothing left to wait for.
        ///
        /// Asked separately from <see cref="Combine"/> rather than inferred from
        /// it reaching 1, because float arithmetic reaching exactly 1 is not
        /// something to hang a scene activation on.
        /// </summary>
        public static bool IsReady(int stepsDone, int stepCount, float sceneProgress) =>
            (stepCount <= 0 || stepsDone >= stepCount) &&
            sceneProgress >= SceneCeiling - ReadyEpsilon;

        /// <summary>
        /// How near the ceiling counts as "ready".
        ///
        /// AsyncOperation.progress is documented to sit at exactly 0.9 once a
        /// scene can be activated, and comparing a float to the number it is
        /// documented to equal is how an app hangs forever on the one device
        /// where it comes back 0.89999998. This comparison is the gate on
        /// activation, so its failure mode is a game that never starts - which
        /// is worth one tolerance.
        /// </summary>
        private const float ReadyEpsilon = 1e-4f;

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            return value > 1f ? 1f : value;
        }
    }
}
