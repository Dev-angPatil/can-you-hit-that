using CanYouHitThat.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CanYouHitThat.Game
{
    /// <summary>
    /// First-person look driven by raw mouse counts: rotation = counts × sens × 0.07 (× scoped / zoom).
    /// No smoothing, no acceleration, no deltaTime scaling. Yaw/pitch accumulate in double precision.
    /// Ticked explicitly by <see cref="ChallengeRunner"/> so look is applied before the shot is resolved.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PlayerLook : MonoBehaviour
    {
        const double PitchLimit = 89.0;

        Camera _cam;
        AimSettings _settings;

        /// <summary>Unwrapped yaw in degrees (positive = right). Useful for the 360° calibration test.</summary>
        public double Yaw { get; private set; }
        public double Pitch { get; private set; }
        public float Zoom { get; private set; } = 1f;
        public bool InputEnabled { get; set; }
        public Camera Camera => _cam;

        public double DegreesPerCount =>
            SensitivityMath.DegreesPerCount(_settings.Sensitivity, _settings.ScopedMultiplier, Zoom);

        public double CmPer360 => SensitivityMath.CmPer360(_settings.Dpi, DegreesPerCount);

        public void Init(AimSettings settings)
        {
            _settings = settings;
            _cam = GetComponent<Camera>();
            UpdateFov();
        }

        public void SetView(double yaw, double pitch)
        {
            Yaw = yaw;
            Pitch = ClampPitch(pitch);
            ApplyRotation();
        }

        public void SetZoom(float zoom)
        {
            Zoom = Mathf.Max(1f, zoom);
            UpdateFov();
        }

        public void Tick()
        {
            if (InputEnabled && Mouse.current != null)
            {
                Vector2 counts = Mouse.current.delta.ReadValue();
                if (counts.x != 0f || counts.y != 0f)
                {
                    double k = DegreesPerCount;
                    Yaw += counts.x * k;
                    Pitch = ClampPitch(Pitch + counts.y * k);
                    ApplyRotation();
                }
            }
            UpdateFov(); // aspect can change (window resize)
        }

        void ApplyRotation()
        {
            transform.localRotation = Quaternion.Euler((float)-Pitch, (float)(Yaw % 360.0), 0f);
        }

        void UpdateFov()
        {
            double hFov = SensitivityMath.ZoomedHorizontalFov(SensitivityMath.HipHorizontalFov, Zoom);
            _cam.fieldOfView = (float)SensitivityMath.HorizontalToVerticalFov(hFov, _cam.aspect);
        }

        static double ClampPitch(double p) => p > PitchLimit ? PitchLimit : p < -PitchLimit ? -PitchLimit : p;
    }
}
