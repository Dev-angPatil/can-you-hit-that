using System;

namespace CanYouHitThat.Core
{
    /// <summary>
    /// VALORANT-equivalent mouse sensitivity and FOV math.
    /// Pure C# (no UnityEngine) so it is trivially unit-testable.
    /// </summary>
    public static class SensitivityMath
    {
        /// <summary>VALORANT yaw: degrees turned per mouse count at sensitivity 1.0.</summary>
        public const double YawDegreesPerCount = 0.07;

        /// <summary>VALORANT uses a fixed 103° horizontal FOV (hip-fire).</summary>
        public const double HipHorizontalFov = 103.0;

        const double CmPerInch = 2.54;

        /// <summary>
        /// Degrees of rotation per raw mouse count.
        /// When zoomed, VALORANT scales sensitivity by the zoom factor (so the
        /// "scoped multiplier = 1" case keeps on-screen motion consistent) and then by the
        /// player's scoped multiplier. TODO: verify against the real game with a 360 test.
        /// </summary>
        public static double DegreesPerCount(double sensitivity, double scopedMultiplier = 1.0, double zoom = 1.0)
        {
            double deg = sensitivity * YawDegreesPerCount;
            if (zoom > 1.0) deg *= scopedMultiplier / zoom;
            return deg;
        }

        /// <summary>Physical mouse travel (cm) for a full 360° turn.</summary>
        public static double CmPer360(double dpi, double degreesPerCount)
        {
            if (dpi <= 0 || degreesPerCount <= 0) return double.PositiveInfinity;
            return 360.0 / (dpi * degreesPerCount) * CmPerInch;
        }

        /// <summary>Horizontal FOV after applying a magnification factor (zoom = 2.5 means 2.5x).</summary>
        public static double ZoomedHorizontalFov(double hipHorizontalFov, double zoom)
        {
            if (zoom <= 1.0) return hipHorizontalFov;
            return RadToDeg(2.0 * Math.Atan(Math.Tan(DegToRad(hipHorizontalFov) * 0.5) / zoom));
        }

        /// <summary>Unity cameras take a vertical FOV; convert from horizontal for the given aspect (w/h).</summary>
        public static double HorizontalToVerticalFov(double horizontalFov, double aspect)
        {
            return RadToDeg(2.0 * Math.Atan(Math.Tan(DegToRad(horizontalFov) * 0.5) / aspect));
        }

        public static double DegToRad(double d) => d * Math.PI / 180.0;
        public static double RadToDeg(double r) => r * 180.0 / Math.PI;
    }
}
