using UnityEngine;
using UnityEngine.Rendering;

namespace CanYouHitThat.Game
{
    /// <summary>
    /// Builds a clean, abstract "training range" from primitives: light grid floor, off-white walls,
    /// teal accent strips, a few low blocks and distant pillars as spatial landmarks.
    /// Works in Built-in RP and URP (uses each primitive's default material and only sets colour/texture).
    /// Layout keeps eye-height sight lines (camera at origin) clear for targets up to ~45 m.
    /// </summary>
    public static class ArenaBuilder
    {
        public static readonly Color Sky = new Color(0.70f, 0.78f, 0.85f);

        static readonly Color FloorColor = new Color(0.74f, 0.75f, 0.77f);
        static readonly Color WallColor = new Color(0.88f, 0.86f, 0.82f);
        static readonly Color AccentColor = new Color(0.18f, 0.70f, 0.65f);
        static readonly Color BlockColor = new Color(0.42f, 0.45f, 0.50f);
        static readonly Color WarmColor = new Color(0.90f, 0.50f, 0.25f);

        const float Half = 55f;       // room half-size (m)
        const float WallHeight = 14f;

        static Texture2D _grid;

        public static void Build(Transform root)
        {
            var arena = new GameObject("Arena").transform;
            arena.SetParent(root, false);

            SetupLighting(arena);

            // Floor (top at y = 0)
            Box(arena, "Floor", new Vector3(0, -0.1f, 0), new Vector3(Half * 2, 0.2f, Half * 2), FloorColor, 1f);

            // Walls
            Box(arena, "Wall N", new Vector3(0, WallHeight / 2, Half), new Vector3(Half * 2, WallHeight, 0.5f), WallColor, 2f);
            Box(arena, "Wall S", new Vector3(0, WallHeight / 2, -Half), new Vector3(Half * 2, WallHeight, 0.5f), WallColor, 2f);
            Box(arena, "Wall E", new Vector3(Half, WallHeight / 2, 0), new Vector3(0.5f, WallHeight, Half * 2), WallColor, 2f);
            Box(arena, "Wall W", new Vector3(-Half, WallHeight / 2, 0), new Vector3(0.5f, WallHeight, Half * 2), WallColor, 2f);

            // Accent strips on the walls at ~1 m (reads as a horizon line, helps judge pitch)
            float inset = Half - 0.3f;
            Box(arena, "Strip N", new Vector3(0, 1f, inset), new Vector3(Half * 2, 0.25f, 0.1f), AccentColor);
            Box(arena, "Strip S", new Vector3(0, 1f, -inset), new Vector3(Half * 2, 0.25f, 0.1f), AccentColor);
            Box(arena, "Strip E", new Vector3(inset, 1f, 0), new Vector3(0.1f, 0.25f, Half * 2), AccentColor);
            Box(arena, "Strip W", new Vector3(-inset, 1f, 0), new Vector3(0.1f, 0.25f, Half * 2), AccentColor);

            // Spawn pad under the shooter
            Box(arena, "Spawn Pad", new Vector3(0, 0.01f, 0), new Vector3(2.5f, 0.02f, 2.5f), AccentColor);

            // Low blocks (0.9 m, below eye line) as mid-range landmarks
            Box(arena, "Block A", new Vector3(8, 0.45f, 14), new Vector3(2, 0.9f, 2), BlockColor, 1f);
            Box(arena, "Block B", new Vector3(-12, 0.45f, 9), new Vector3(3, 0.9f, 1.5f), BlockColor, 1f);
            Box(arena, "Block C", new Vector3(18, 0.45f, -4), new Vector3(1.5f, 0.9f, 4), WarmColor, 1f);
            Box(arena, "Block D", new Vector3(-6, 0.45f, 26), new Vector3(4, 0.9f, 1.5f), WarmColor, 1f);
            Box(arena, "Block E", new Vector3(-20, 0.45f, -14), new Vector3(2, 0.9f, 2), BlockColor, 1f);

            // Tall pillars near the walls (far landmarks, outside target range)
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f + 0.13f;
                var p = new Vector3(Mathf.Sin(a) * 48f, 5f, Mathf.Cos(a) * 48f);
                Box(arena, $"Pillar {i}", p, new Vector3(2f, 10f, 2f), i % 3 == 0 ? WarmColor : BlockColor, 1f);
            }
        }

        static void SetupLighting(Transform parent)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(parent, false);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.82f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.65f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.41f, 0.40f);
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
        }

        /// <param name="gridTileMetres">0 = flat colour, otherwise grid texture with tiles of this size.</param>
        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Color color, float gridTileMetres = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.isStatic = true;

            var mat = go.GetComponent<Renderer>().material;
            mat.color = color;
            mat.SetFloat("_Glossiness", 0.08f); // Built-in Standard
            mat.SetFloat("_Smoothness", 0.08f); // URP Lit
            if (gridTileMetres > 0f)
            {
                mat.mainTexture = GridTexture();
                // Cube UVs are 0..1 per face: tile using the two largest dimensions.
                float u = Mathf.Max(size.x, size.z), v = size.y > 1f ? size.y : Mathf.Min(size.x, size.z);
                mat.mainTextureScale = new Vector2(u / gridTileMetres, v / gridTileMetres);
            }
            return go;
        }

        static Texture2D GridTexture()
        {
            if (_grid != null) return _grid;
            const int n = 128;
            _grid = new Texture2D(n, n, TextureFormat.RGBA32, true)
            {
                name = "Grid", wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear, anisoLevel = 8,
            };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool major = x < 2 || y < 2;
                bool minor = x == n / 2 || y == n / 2;
                byte v = major ? (byte)200 : minor ? (byte)232 : (byte)255;
                px[y * n + x] = new Color32(v, v, v, 255);
            }
            _grid.SetPixels32(px);
            _grid.Apply(true);
            return _grid;
        }
    }
}
