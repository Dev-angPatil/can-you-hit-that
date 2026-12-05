using CanYouHitThat.Core;
using UnityEngine;

namespace CanYouHitThat.Data
{
    /// <summary>
    /// One recreated flick. Target placement is authored as an angular offset from the start view,
    /// which is exactly what you can measure from reference footage (how far the crosshair travelled).
    /// </summary>
    [CreateAssetMenu(menuName = "Can You Hit That/Challenge", fileName = "Challenge")]
    public class ChallengeDefinition : ScriptableObject
    {
        [Header("Info")]
        public int order;
        public string title = "Untitled flick";
        [TextArea] public string reference = "";
        [Range(1, 5)] public int difficulty = 3;

        [Header("Location")]
        [Tooltip("Id of the FlickSet (recreated map slice) to load, e.g. \"range\" or \"demo-courtyard\".")]
        public string environmentId = "range";

        [Header("Weapon")]
        public WeaponKind weapon = WeaponKind.Rifle;
        [Tooltip("Start the attempt already scoped / ADS.")]
        public bool startScoped;

        [Header("Start view")]
        public Vector3 cameraPosition = new Vector3(0f, 1.6f, 0f);
        [Tooltip("Degrees, 0 = +Z, positive = right.")] public float startYaw;
        [Tooltip("Degrees, positive = up.")] public float startPitch;

        [Header("Target (relative to start view)")]
        [Tooltip("Horizontal flick distance in degrees, positive = right.")] public float targetYawOffset = 30f;
        [Tooltip("Vertical flick distance in degrees, positive = up.")] public float targetPitchOffset;
        [Min(1f)] public float targetDistance = 20f;
        [Tooltip("Head-sized sphere radius in metres.")] [Min(0.01f)] public float targetRadius = 0.12f;

        [Header("Target movement (starts at GO)")]
        [Tooltip("Strafe speed m/s, positive = moving right from the shooter's view. 0 = static.")]
        public float strafeSpeed;
        [Tooltip("Strafe travel in metres before reversing. 0 = keep going one way.")]
        public float strafeDistance;

        [Header("Timing benchmarks (seconds)")]
        [Tooltip("Pro's time to shot. At or below = full speed points.")] public float proTime = 0.35f;
        [Tooltip("Attempt timeout. At or above = zero speed points.")] public float maxTime = 1.5f;
        [Tooltip("Deviation (deg) for zero precision points. 0 = auto (2x target angular radius).")]
        public float maxDeviation;

        public WeaponSpec Weapon => Weapons.Get(weapon);
        public float Zoom => startScoped ? (float)Weapon.Zoom : 1f;

        public Vector3 TargetBasePosition()
        {
            var rot = Quaternion.Euler(-(startPitch + targetPitchOffset), startYaw + targetYawOffset, 0f);
            return cameraPosition + rot * Vector3.forward * targetDistance;
        }

        /// <summary>Right-hand strafe axis as seen from the shooter.</summary>
        public Vector3 StrafeAxis() => Quaternion.Euler(0f, startYaw + targetYawOffset, 0f) * Vector3.right;

        public double AngularRadius => AimMath.AngularRadius(targetRadius, targetDistance);

        public ScoringParams GetScoringParams()
        {
            double maxDev = maxDeviation > 0 ? maxDeviation : 2.0 * AngularRadius;
            return new ScoringParams(proTime, maxTime, maxDev);
        }
    }
}
