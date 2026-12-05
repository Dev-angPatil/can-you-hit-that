using System;

namespace CanYouHitThat.Core
{
    /// <summary>Shot geometry in double precision (float acos is too coarse near 0°).</summary>
    public static class AimMath
    {
        /// <summary>Angle in degrees between two direction vectors (need not be normalized).</summary>
        public static double AngleBetween(double ax, double ay, double az, double bx, double by, double bz)
        {
            double cx = ay * bz - az * by;
            double cy = az * bx - ax * bz;
            double cz = ax * by - ay * bx;
            double cross = Math.Sqrt(cx * cx + cy * cy + cz * cz);
            double dot = ax * bx + ay * by + az * bz;
            return SensitivityMath.RadToDeg(Math.Atan2(cross, dot));
        }

        /// <summary>
        /// Does a ray from the eye hit a sphere, given the angle between the aim direction and the
        /// direction to the sphere centre, and the distance to the centre?
        /// </summary>
        public static bool RayHitsSphere(double deviationDegrees, double distanceToCentre, double radius)
        {
            if (distanceToCentre <= radius) return true;           // eye inside the sphere
            if (deviationDegrees >= 90.0) return false;            // sphere behind us
            double perpendicular = distanceToCentre * Math.Sin(SensitivityMath.DegToRad(deviationDegrees));
            return perpendicular <= radius;
        }

        /// <summary>Angular radius (degrees) of a sphere seen from a distance.</summary>
        public static double AngularRadius(double radius, double distance)
        {
            if (distance <= radius) return 90.0;
            return SensitivityMath.RadToDeg(Math.Asin(radius / distance));
        }
    }
}
