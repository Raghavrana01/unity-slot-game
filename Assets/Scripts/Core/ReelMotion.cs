using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Where a reel is at any moment of a spin. The reel speeds up, runs at a steady speed,
    /// then slows down, and always ends exactly on its target stop.
    /// Positions are measured in stops, so 2.5 means halfway between stops 2 and 3.
    /// </summary>
    public readonly struct ReelMotion
    {
        // Share of the spin time spent speeding up and slowing down.
        private const double SpeedUpShare = 0.15;
        private const double SlowDownShare = 0.40;

        private readonly double _start;
        private readonly double _distance;

        public double Duration { get; }

        /// <param name="start">Current position of the reel.</param>
        /// <param name="targetStop">Stop the reel must land on.</param>
        /// <param name="stopCount">Number of stops on the strip.</param>
        /// <param name="fullTurns">Whole turns to make before landing.</param>
        /// <param name="duration">Length of the spin in seconds.</param>
        public ReelMotion(double start, int targetStop, int stopCount, int fullTurns, double duration)
        {
            if (stopCount <= 0 || duration <= 0)
            {
                throw new ArgumentException("A reel needs at least one stop and a spin time above zero.");
            }

            double stepsToTarget = (targetStop - start) % stopCount;
            if (stepsToTarget < 0)
            {
                stepsToTarget += stopCount;
            }

            _start = start;
            _distance = stepsToTarget + fullTurns * stopCount;
            Duration = duration;
        }

        public double PositionAt(double time)
        {
            return _start + _distance * Progress(Math.Max(0, Math.Min(1, time / Duration)));
        }

        // Distance covered (0 to 1) after a share of the time (0 to 1). This is the area under a
        // speed graph shaped like a trapezium: a ramp up, a flat top and a ramp down.
        private static double Progress(double t)
        {
            // The whole area must equal 1, which fixes the height of the flat top.
            const double TopSpeed = 1 / (1 - SpeedUpShare / 2 - SlowDownShare / 2);

            if (t < SpeedUpShare)
            {
                return TopSpeed * t * t / (2 * SpeedUpShare);
            }

            if (t < 1 - SlowDownShare)
            {
                return TopSpeed * (t - SpeedUpShare / 2);
            }

            double timeLeft = 1 - t;
            return 1 - TopSpeed * timeLeft * timeLeft / (2 * SlowDownShare);
        }
    }
}
