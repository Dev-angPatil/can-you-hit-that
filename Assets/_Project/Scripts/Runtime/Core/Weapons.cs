namespace CanYouHitThat.Core
{
    /// <summary>Generic weapon classes (no trademarked names).</summary>
    public enum WeaponKind
    {
        Pistol,       // one-tap sidearm, no zoom
        Rifle,        // assault rifle, light ADS
        Marksman,     // semi-auto DMR, medium ADS
        LightSniper,  // bolt-action, high zoom
        Sniper,       // heavy sniper, scope overlay
    }

    public readonly struct WeaponSpec
    {
        public readonly string DisplayName;
        public readonly double Zoom;           // magnification when scoped/ADS
        public readonly bool ScopeOverlay;     // full black scope vignette

        public WeaponSpec(string displayName, double zoom, bool scopeOverlay)
        {
            DisplayName = displayName;
            Zoom = zoom;
            ScopeOverlay = scopeOverlay;
        }
    }

    public static class Weapons
    {
        // Zoom values approximate the reference game's classes. TODO: verify each one.
        public static WeaponSpec Get(WeaponKind kind) => kind switch
        {
            WeaponKind.Pistol => new WeaponSpec("Pistol", 1.0, false),
            WeaponKind.Rifle => new WeaponSpec("Rifle", 1.25, false),
            WeaponKind.Marksman => new WeaponSpec("Marksman", 1.5, false),
            WeaponKind.LightSniper => new WeaponSpec("Light Sniper", 3.5, true),
            WeaponKind.Sniper => new WeaponSpec("Sniper", 2.5, true),
            _ => new WeaponSpec(kind.ToString(), 1.0, false),
        };
    }
}
