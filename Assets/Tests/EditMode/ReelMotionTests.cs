using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public class ReelMotionTests
    {
        private const int StopCount = 16;

        [Test]
        public void EverySpin_EndsExactlyOnTheTargetStop()
        {
            for (int start = 0; start < StopCount; start++)
            {
                for (int target = 0; target < StopCount; target++)
                {
                    var motion = new ReelMotion(start, target, StopCount, fullTurns: 2, duration: 1.5);

                    Assert.That(motion.PositionAt(0), Is.EqualTo(start));
                    Assert.That(motion.PositionAt(1.5) % StopCount, Is.EqualTo(target).Within(1e-6));
                }
            }
        }

        [TestCase(0.4)]
        [TestCase(0.75)]
        public void Reel_NeverJumpsOrRunsBackwards(double slowDownShare)
        {
            const int Frames = 600;
            var motion = new ReelMotion(3, 9, StopCount, fullTurns: 2, duration: 2, slowDownShare);
            double previous = motion.PositionAt(0);
            double previousStep = 0;

            for (int frame = 1; frame <= Frames; frame++)
            {
                double position = motion.PositionAt(2.0 * frame / Frames);
                double step = position - previous;

                Assert.That(step, Is.GreaterThanOrEqualTo(0));
                // Speed changes a little each frame. A jump would show up as a sudden large change.
                Assert.That(step - previousStep, Is.EqualTo(0).Within(0.002));
                previous = position;
                previousStep = step;
            }
        }
    }
}
