using System.Collections.Generic;
using CanYouHitThat.Environment.Sets;
using UnityEngine;

namespace CanYouHitThat.Environment
{
    public struct SetLighting
    {
        public Vector3 SunEuler;
        public Color SunColor;
        public float SunIntensity;
        public Color Sky;
        public Color AmbientSky, AmbientEquator, AmbientGround;

        public static SetLighting Default => new SetLighting
        {
            SunEuler = new Vector3(52f, -35f, 0f),
            SunColor = new Color(1f, 0.96f, 0.9f),
            SunIntensity = 1.1f,
            Sky = new Color(0.70f, 0.78f, 0.85f),
            AmbientSky = new Color(0.78f, 0.82f, 0.88f),
            AmbientEquator = new Color(0.66f, 0.65f, 0.62f),
            AmbientGround = new Color(0.42f, 0.41f, 0.40f),
        };
    }

    /// <summary>
    /// One recreated location (a slice of map around a flick). Build only what the shooter can see.
    /// The shooter's eye is placed by the challenge (usually origin, 1.6 m), looking along +Z at yaw 0.
    /// </summary>
    public abstract class FlickSet
    {
        public abstract string Id { get; }
        public virtual Palette Palette => Palette.Default;
        public virtual SetLighting Lighting => SetLighting.Default;
        public abstract void Build(Transform root);
    }

    public static class FlickSets
    {
        public const string Range = "range";

        static readonly Dictionary<string, FlickSet> All = new Dictionary<string, FlickSet>();

        static FlickSets()
        {
            Register(new RangeSet());
            Register(new DemoCourtyardSet());
            // Register new sets here (one class per recreated flick).
        }

        static void Register(FlickSet s) => All[s.Id] = s;

        public static FlickSet Get(string id)
        {
            if (!string.IsNullOrEmpty(id) && All.TryGetValue(id, out var s)) return s;
            if (!string.IsNullOrEmpty(id)) Debug.LogWarning($"[CanYouHitThat] Unknown flick set '{id}', using '{Range}'.");
            return All[Range];
        }

        public static IEnumerable<string> Ids => All.Keys;
    }
}
