using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    public class LoadProgressTests
    {
        private const int Steps = 5;
        private const float Ready = LoadProgress.SceneCeiling;

        /// <summary>
        /// The reason the two-phase bar exists. A bar that fills on scene
        /// deserialisation alone hits 100% with the whole content load still
        /// queued behind it.
        /// </summary>
        [Test]
        public void SceneDoneButContentNotLoaded_IsNotFull()
        {
            float fill = LoadProgress.Combine(0, Steps, Ready);

            Assert.Less(fill, 1f);
            Assert.AreEqual(1f - LoadProgress.ResourceShare, fill, 1e-5f);
            Assert.IsFalse(LoadProgress.IsReady(0, Steps, Ready));
        }

        [Test]
        public void ContentLoadedButSceneNotReady_IsNotFull()
        {
            float fill = LoadProgress.Combine(Steps, Steps, 0f);

            Assert.Less(fill, 1f);
            Assert.AreEqual(LoadProgress.ResourceShare, fill, 1e-5f);
            Assert.IsFalse(LoadProgress.IsReady(Steps, Steps, 0f));
        }

        [Test]
        public void BothFinished_IsFullAndReady()
        {
            Assert.AreEqual(1f, LoadProgress.Combine(Steps, Steps, Ready), 1e-5f);
            Assert.IsTrue(LoadProgress.IsReady(Steps, Steps, Ready));
        }

        /// <summary>
        /// The 0.9 ceiling, from the other side. progress never passes 0.9
        /// while allowSceneActivation is false, so the scene phase has to treat
        /// 0.9 as its 100% or the bar stalls a tenth short on every launch.
        /// </summary>
        [Test]
        public void SceneProgressAtCeiling_CountsAsWholeScenePhase()
        {
            float half = LoadProgress.Combine(0, Steps, Ready / 2f);

            Assert.AreEqual((1f - LoadProgress.ResourceShare) / 2f, half, 1e-5f);
        }

        [Test]
        public void FillNeverGoesBackwards_AsEitherPhaseAdvances()
        {
            float previous = -1f;
            for (int done = 0; done <= Steps; done++)
            {
                for (int tenth = 0; tenth <= 10; tenth++)
                {
                    float fill = LoadProgress.Combine(done, Steps, Ready * tenth / 10f);
                    Assert.GreaterOrEqual(fill, previous - 1e-5f,
                        $"Fill fell going from the previous state to {done}/{Steps}, scene {tenth}/10.");
                }

                previous = LoadProgress.Combine(done, Steps, 0f);
            }
        }

        /// <summary>
        /// A clone with no content assets under Resources/ still gets a bar
        /// that fills and a game it can reach. Stuck at zero forever is the
        /// worse failure - a stall is recoverable, a dead end is not.
        /// </summary>
        [Test]
        public void NoStepsToRun_CountsAsLoaded()
        {
            Assert.AreEqual(1f, LoadProgress.Combine(0, 0, Ready), 1e-5f);
            Assert.IsTrue(LoadProgress.IsReady(0, 0, Ready));
        }

        /// <summary>
        /// The gate on activation must not hang on a float that came back a
        /// hair under the documented 0.9. A game that never starts is a worse
        /// failure than one that activates a microsecond early.
        /// </summary>
        [Test]
        public void SceneProgressAHairUnderCeiling_IsStillReady()
        {
            Assert.IsTrue(LoadProgress.IsReady(Steps, Steps, 0.89999998f));
            Assert.IsFalse(LoadProgress.IsReady(Steps, Steps, 0.88f));
        }

        [Test]
        public void OutOfRangeInputs_AreClamped()
        {
            Assert.AreEqual(1f, LoadProgress.Combine(99, Steps, 1f), 1e-5f);
            Assert.AreEqual(0f, LoadProgress.Combine(-3, Steps, -1f), 1e-5f);
        }

        /// <summary>
        /// Both phases run at once - the scene load starts before the first
        /// content step - so a half-and-half state is a real one, not a
        /// transition between two sequential bars.
        /// </summary>
        [Test]
        public void PhasesAdvanceIndependently()
        {
            float contentOnly = LoadProgress.Combine(Steps, Steps, 0f);
            float sceneOnly = LoadProgress.Combine(0, Steps, Ready);

            Assert.AreEqual(1f, contentOnly + sceneOnly, 1e-5f);
        }
    }
}
