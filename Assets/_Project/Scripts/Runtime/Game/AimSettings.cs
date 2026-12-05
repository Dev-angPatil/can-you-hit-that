using UnityEngine;

namespace CanYouHitThat.Game
{
    /// <summary>Player mouse settings, remembered between runs (PlayerPrefs).</summary>
    public class AimSettings
    {
        // Kiosk hardware is fixed: set the booth mouse's DPI here.
        public const int KioskDefaultDpi = 800;
        public const float DefaultSensitivity = 0.4f;
        public const float DefaultScopedMultiplier = 1.0f;

        const string Prefix = "cyht.";

        public int Dpi = KioskDefaultDpi;
        public float Sensitivity = DefaultSensitivity;
        public float ScopedMultiplier = DefaultScopedMultiplier;

        public static AimSettings Load() => new AimSettings
        {
            Dpi = PlayerPrefs.GetInt(Prefix + "dpi", KioskDefaultDpi),
            Sensitivity = PlayerPrefs.GetFloat(Prefix + "sens", DefaultSensitivity),
            ScopedMultiplier = PlayerPrefs.GetFloat(Prefix + "scoped", DefaultScopedMultiplier),
        };

        public void Save()
        {
            PlayerPrefs.SetInt(Prefix + "dpi", Dpi);
            PlayerPrefs.SetFloat(Prefix + "sens", Sensitivity);
            PlayerPrefs.SetFloat(Prefix + "scoped", ScopedMultiplier);
            PlayerPrefs.Save();
        }

        public void ResetToDefaults()
        {
            Dpi = KioskDefaultDpi;
            Sensitivity = DefaultSensitivity;
            ScopedMultiplier = DefaultScopedMultiplier;
        }
    }
}
