using CanYouHitThat.Core;
using NUnit.Framework;

namespace CanYouHitThat.Tests
{
    public class SensitivityMathTests
    {
        [Test]
        public void GddExample_800Dpi_04Sens_Is40Point8CmPer360()
        {
            double cm = SensitivityMath.CmPer360(800, SensitivityMath.DegreesPerCount(0.4));
            Assert.That(cm, Is.EqualTo(40.82).Within(0.01));
        }

        [Test]
        public void HipFire_IgnoresScopedMultiplier()
        {
            Assert.That(SensitivityMath.DegreesPerCount(0.5, 0.3, 1.0), Is.EqualTo(0.035).Within(1e-12));
        }

        [Test]
        public void Scoped_ScalesByMultiplierOverZoom()
        {
            // 0.4 * 0.07 * (1.0 / 2.5)
            Assert.That(SensitivityMath.DegreesPerCount(0.4, 1.0, 2.5), Is.EqualTo(0.0112).Within(1e-12));
        }

        [Test]
        public void HorizontalFov103_At16By9_IsAbout70Point5Vertical()
        {
            Assert.That(SensitivityMath.HorizontalToVerticalFov(103, 16.0 / 9.0), Is.EqualTo(70.53).Within(0.01));
        }

        [Test]
        public void ZoomedFov_HalvesTangent_At2x()
        {
            double z = SensitivityMath.ZoomedHorizontalFov(90, 2);
            Assert.That(z, Is.EqualTo(2 * System.Math.Atan(0.5) * 180 / System.Math.PI).Within(1e-9));
        }
    }

    public class AimMathTests
    {
        [Test]
        public void AngleBetween_Perpendicular_Is90() =>
            Assert.That(AimMath.AngleBetween(1, 0, 0, 0, 0, 5), Is.EqualTo(90).Within(1e-9));

        [Test]
        public void AngleBetween_TinyAngle_IsPrecise()
        {
            // 0.001 rad offset at distance 1
            double deg = AimMath.AngleBetween(0, 0, 1, 0.001, 0, 1);
            Assert.That(deg, Is.EqualTo(System.Math.Atan(0.001) * 180 / System.Math.PI).Within(1e-9));
        }

        [Test]
        public void RayHitsSphere_EdgeCases()
        {
            double angR = AimMath.AngularRadius(0.12, 20);
            Assert.IsTrue(AimMath.RayHitsSphere(0, 20, 0.12));
            Assert.IsTrue(AimMath.RayHitsSphere(angR * 0.99, 20, 0.12));
            Assert.IsFalse(AimMath.RayHitsSphere(angR * 1.05, 20, 0.12));
            Assert.IsFalse(AimMath.RayHitsSphere(170, 20, 0.12));
        }
    }

    public class ScoringTests
    {
        static readonly ScoringParams P = new ScoringParams(0.3, 1.3, 1.0);

        [Test]
        public void NoShot_ScoresZero() => Assert.AreEqual(0, Scoring.Score(ShotOutcome.NoShot, P).Total);

        [Test]
        public void PerfectHit_AtProTime_Scores1000() =>
            Assert.AreEqual(1000, Scoring.Score(new ShotOutcome(true, 0.3, 0), P).Total);

        [Test]
        public void HalfwayHit_Scores500PlusHalves()
        {
            var s = Scoring.Score(new ShotOutcome(true, 0.8, 0.5), P);
            Assert.AreEqual(500, s.Execution);
            Assert.AreEqual(125, s.Speed);
            Assert.AreEqual(125, s.Precision);
        }

        [Test]
        public void Miss_GetsNoExecutionNoSpeed_HalfPrecision()
        {
            var s = Scoring.Score(new ShotOutcome(false, 0.3, 0.5), P);
            Assert.AreEqual(0, s.Execution);
            Assert.AreEqual(0, s.Speed);
            Assert.AreEqual(63, s.Precision); // 125 * 0.5 = 62.5, rounded half away from zero
        }

        [Test]
        public void SlowerThanMax_GetsZeroSpeed() =>
            Assert.AreEqual(0, Scoring.Score(new ShotOutcome(true, 2.0, 0), P).Speed);
    }
}
