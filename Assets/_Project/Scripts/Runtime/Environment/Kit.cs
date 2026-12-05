using System.Collections.Generic;
using UnityEngine;

namespace CanYouHitThat.Environment
{
    public enum Surface { Floor, Plaster, Stone, Concrete, Trim, Metal, Crate, AccentA, AccentB, Interior }

    /// <summary>Colours for each surface. Each flick set can supply its own (desert, ice, tech...).</summary>
    public class Palette
    {
        public Color Floor = new Color(0.74f, 0.75f, 0.77f);
        public Color Plaster = new Color(0.88f, 0.86f, 0.82f);
        public Color Stone = new Color(0.66f, 0.64f, 0.60f);
        public Color Concrete = new Color(0.55f, 0.57f, 0.60f);
        public Color Trim = new Color(0.30f, 0.32f, 0.36f);
        public Color Metal = new Color(0.42f, 0.45f, 0.50f);
        public Color Crate = new Color(0.62f, 0.48f, 0.32f);
        public Color AccentA = new Color(0.18f, 0.70f, 0.65f);
        public Color AccentB = new Color(0.90f, 0.50f, 0.25f);
        public Color Interior = new Color(0.22f, 0.22f, 0.25f);

        public static readonly Palette Default = new Palette();

        public Color Get(Surface s) => s switch
        {
            Surface.Floor => Floor,
            Surface.Plaster => Plaster,
            Surface.Stone => Stone,
            Surface.Concrete => Concrete,
            Surface.Trim => Trim,
            Surface.Metal => Metal,
            Surface.Crate => Crate,
            Surface.AccentA => AccentA,
            Surface.AccentB => AccentB,
            Surface.Interior => Interior,
            _ => Color.magenta,
        };
    }

    /// <summary>
    /// Modular building kit. Every piece is a bevelled box with a collider, so a set is just a list of
    /// Block / Wall / Floor calls. Positions are metres; +Z is forward from the default view, +X right, +Y up.
    /// </summary>
    public static class Kit
    {
        public const float DefaultBevel = 0.05f;

        public static Palette Palette = Palette.Default;

        static readonly Dictionary<(Surface, Color), Material> Mats = new Dictionary<(Surface, Color), Material>();
        static Material _baseMaterial;
        static Texture2D _grid, _noise;

        // ───────────────────────────── Pieces ─────────────────────────────

        /// <summary>Box by centre and size, optionally rotated around Y.</summary>
        public static GameObject Block(Transform parent, string name, Vector3 center, Vector3 size, Surface surface,
            float yawDegrees = 0f, float bevel = DefaultBevel)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = BevelBoxMesh.Get(size, bevel);
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat(surface);
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        /// <summary>Box resting on the ground (or on baseY) by its footprint centre.</summary>
        public static GameObject Box(Transform parent, string name, float x, float z, Vector3 size, Surface surface,
            float baseY = 0f, float yawDegrees = 0f)
            => Block(parent, name, new Vector3(x, baseY + size.y * 0.5f, z), size, surface, yawDegrees);

        /// <summary>Straight wall between two ground points (x, z). Easiest way to trace a map from a top-down sketch.</summary>
        public static GameObject Wall(Transform parent, string name, Vector2 fromXZ, Vector2 toXZ, float height,
            Surface surface, float thickness = 0.5f, float baseY = 0f)
        {
            Vector2 d = toXZ - fromXZ;
            float len = d.magnitude;
            Vector2 mid = (fromXZ + toXZ) * 0.5f;
            float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; // wall length runs along local Z
            return Block(parent, name, new Vector3(mid.x, baseY + height * 0.5f, mid.y),
                new Vector3(thickness, height, len), surface, yaw);
        }

        /// <summary>Flat floor slab whose top surface is at topY.</summary>
        public static GameObject Floor(Transform parent, string name, Vector2 centerXZ, Vector2 sizeXZ,
            Surface surface = Surface.Floor, float topY = 0f, float thickness = 0.2f)
            => Block(parent, name, new Vector3(centerXZ.x, topY - thickness * 0.5f, centerXZ.y),
                new Vector3(sizeXZ.x, thickness, sizeXZ.y), surface, 0f, 0.02f);

        /// <summary>Simple stairs rising along +Z from (x, z), total rise in metres.</summary>
        public static void Stairs(Transform parent, string name, float x, float z, float width, float rise, int steps,
            Surface surface, float stepDepth = 0.35f)
        {
            float h = rise / steps;
            for (int i = 0; i < steps; i++)
                Box(parent, $"{name} {i}", x, z + stepDepth * (i + 0.5f), new Vector3(width, h * (i + 1), stepDepth), surface);
        }

        // ───────────────────────────── Materials ─────────────────────────────

        public static Material Mat(Surface s)
        {
            Color c = Palette.Get(s);
            if (Mats.TryGetValue((s, c), out var m) && m != null) return m;

            m = new Material(BaseMaterial()) { name = $"Kit_{s}", color = c };
            m.SetFloat("_Glossiness", s == Surface.Metal ? 0.35f : 0.08f); // Built-in Standard
            m.SetFloat("_Smoothness", s == Surface.Metal ? 0.35f : 0.08f); // URP Lit
            if (s == Surface.Floor)
            {
                m.mainTexture = GridTexture();
                m.mainTextureScale = Vector2.one * 0.5f; // 2 m tiles
            }
            else if (s != Surface.Trim && s != Surface.AccentA && s != Surface.AccentB)
            {
                m.mainTexture = NoiseTexture();
                m.mainTextureScale = Vector2.one * 0.25f; // 4 m tiles of subtle variation
            }
            Mats[(s, c)] = m;
            return m;
        }

        /// <summary>The render pipeline's default lit material (works in Built-in and URP).</summary>
        static Material BaseMaterial()
        {
            if (_baseMaterial != null) return _baseMaterial;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _baseMaterial = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
            Object.Destroy(tmp);
            return _baseMaterial;
        }

        static Texture2D GridTexture()
        {
            if (_grid != null) return _grid;
            const int n = 128;
            _grid = NewTexture("Grid", n);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool major = x < 2 || y < 2;
                bool minor = x == n / 2 || y == n / 2;
                byte v = major ? (byte)205 : minor ? (byte)235 : (byte)255;
                px[y * n + x] = new Color32(v, v, v, 255);
            }
            _grid.SetPixels32(px);
            _grid.Apply(true);
            return _grid;
        }

        /// <summary>Tileable soft value noise (0.86–1.0) for a painted, not-quite-flat look.</summary>
        static Texture2D NoiseTexture()
        {
            if (_noise != null) return _noise;
            const int n = 128;
            _noise = NewTexture("Noise", n);
            var rng = new System.Random(7);
            float[,] lattice4 = Lattice(4, rng), lattice16 = Lattice(16, rng);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = 0.65f * Sample(lattice4, 4, x, y, n) + 0.35f * Sample(lattice16, 16, x, y, n);
                byte b = (byte)(255 * Mathf.Lerp(0.86f, 1f, v));
                px[y * n + x] = new Color32(b, b, b, 255);
            }
            _noise.SetPixels32(px);
            _noise.Apply(true);
            return _noise;
        }

        static float[,] Lattice(int cells, System.Random rng)
        {
            var l = new float[cells, cells];
            for (int i = 0; i < cells; i++)
            for (int j = 0; j < cells; j++) l[i, j] = (float)rng.NextDouble();
            return l;
        }

        static float Sample(float[,] l, int cells, int x, int y, int n)
        {
            float fx = (float)x / n * cells, fy = (float)y / n * cells;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = Mathf.SmoothStep(0, 1, fx - x0), ty = Mathf.SmoothStep(0, 1, fy - y0);
            int x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
            x0 %= cells; y0 %= cells;
            float a = Mathf.Lerp(l[x0, y0], l[x1, y0], tx), b = Mathf.Lerp(l[x0, y1], l[x1, y1], tx);
            return Mathf.Lerp(a, b, ty);
        }

        static Texture2D NewTexture(string name, int n) => new Texture2D(n, n, TextureFormat.RGBA32, true)
        {
            name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8,
        };
    }
}
