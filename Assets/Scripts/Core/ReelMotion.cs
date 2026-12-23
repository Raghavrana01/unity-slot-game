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
        // Share of the spin time spent speeding up.
        private const double SpeedUpShare = 0.15;

        private readonly double _start;
        private readonly double _distance;
        private readonly double _slowDownShare;

        public double Duration { get; }

        /// <param name="start">Current position of the reel.</param>
        /// <param name="targetStop">Stop the reel must land on.</param>
        /// <param name="stopCount">Number of stops on the strip.</param>
        /// <param name="fullTurns">Whole turns to make before landing.</param>
        /// <param name="duration">Length of the spin in seconds.</param>
        /// <param name="slowDownShare">Share of the spin time spent slowing down. More of it builds suspense.</param>
        public ReelMotion(
            double start, int targetStop, int stopCount, int fullTurns, double duration, double slowDownShare = 0.4)
        {
            if (stopCount <= 0 || duration <= 0)
            {
                throw new ArgumentException("A reel needs at least one stop and a spin time above zero.");
            }

            if (slowDownShare <= 0 || slowDownShare > 1 - SpeedUpShare)
            {
                throw new ArgumentOutOfRangeException(nameof(slowDownShare));
            }

            double stepsToTarget = (targetStop - start) % stopCount;
            if (stepsToTarget < 0)
            {
                stepsToTarget += stopCount;
            }

            _start = start;
            _distance = stepsToTarget + fullTurns * stopCount;
            Duration = duration;
            _slowDownShare = slowDownShare;
        }

        public double PositionAt(double time)
        {
            return _start + _distance * Progress(Math.Max(0, Math.Min(1, time / Duration)));
        }

        // Distance covered (0 to 1) after a share of the time (0 to 1). This is the area under a
        // speed graph shaped like a trapezium: a ramp up, a flat top and a ramp down.
        private double Progress(double t)
        {
            // The whole area must equal 1, which fixes the height of the flat top.
            double topSpeed = 1 / (1 - SpeedUpShare / 2 - _slowDownShare / 2);

            if (t < SpeedUpShare)
            {
                return topSpeed * t * t / (2 * SpeedUpShare);
            }

            if (t < 1 - _slowDownShare)
            {
                return topSpeed * (t - SpeedUpShare / 2);
            }

            double timeLeft = 1 - t;
            return 1 - topSpeed * timeLeft * timeLeft / (2 * _slowDownShare);
        }
    }
}
