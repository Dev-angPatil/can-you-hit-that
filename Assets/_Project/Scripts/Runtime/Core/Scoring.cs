using System;

namespace CanYouHitThat.Core
{
    public readonly struct ShotOutcome
    {
        public readonly bool Fired;
        public readonly bool Hit;
        public readonly double ReactionSeconds;   // GO → shot
        public readonly double DeviationDegrees;  // crosshair vs target centre at the shot

        public ShotOutcome(bool hit, double reactionSeconds, double deviationDegrees)
        {
            Fired = true;
            Hit = hit;
            ReactionSeconds = reactionSeconds;
            DeviationDegrees = deviationDegrees;
        }

        public static ShotOutcome NoShot => default;
    }

    public readonly struct ScoringParams
    {
        public readonly double ProSeconds;          // full speed points at/below this
        public readonly double MaxSeconds;          // zero speed points at/above this (also the attempt timeout)
        public readonly double MaxDeviationDegrees; // zero precision points at/above this

        public ScoringParams(double proSeconds, double maxSeconds, double maxDeviationDegrees)
        {
            ProSeconds = proSeconds;
            MaxSeconds = maxSeconds;
            MaxDeviationDegrees = maxDeviationDegrees;
        }
    }

    public readonly struct ScoreBreakdown
    {
        public readonly int Execution;
        public readonly int Speed;
        public readonly int Precision;
        public int Total => Execution + Speed + Precision;

        public ScoreBreakdown(int execution, int speed, int precision)
        {
            Execution = execution;
            Speed = speed;
            Precision = precision;
        }
    }

    /// <summary>1000 points per attempt: 50% hit, 25% speed, 25% precision (PLAN.md §4).</summary>
    public static class Scoring
    {
        public const int ExecutionPoints = 500;
        public const int SpeedPoints = 250;
        public const int PrecisionPoints = 250;
        public const double MissPrecisionFactor = 0.5;

        public static ScoreBreakdown Score(in ShotOutcome shot, in ScoringParams p)
        {
            if (!shot.Fired) return default;

            int execution = shot.Hit ? ExecutionPoints : 0;

            int speed = 0;
            if (shot.Hit)
            {
                double span = p.MaxSeconds - p.ProSeconds;
                double f = span <= 0 ? (shot.ReactionSeconds <= p.ProSeconds ? 1 : 0)
                                     : (p.MaxSeconds - shot.ReactionSeconds) / span;
                speed = (int)Math.Round(SpeedPoints * Clamp01(f), MidpointRounding.AwayFromZero);
            }

            double precisionF = p.MaxDeviationDegrees <= 0 ? 0 : 1.0 - shot.DeviationDegrees / p.MaxDeviationDegrees;
            double precision = PrecisionPoints * Clamp01(precisionF);
            if (!shot.Hit) precision *= MissPrecisionFactor;

            return new ScoreBreakdown(execution, speed, (int)Math.Round(precision, MidpointRounding.AwayFromZero));
        }

        static double Clamp01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }
}
