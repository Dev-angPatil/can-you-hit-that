using UnityEngine;

namespace CanYouHitThat.Environment.Sets
{
    /// <summary>
    /// Open training range used by calibration, practice and the placeholder challenges.
    /// Eye-height sight lines from the origin are kept clear out to ~45 m.
    /// </summary>
    public class RangeSet : FlickSet
    {
        public override string Id => FlickSets.Range;

        const float Half = 55f, WallH = 14f;

        public override void Build(Transform root)
        {
            Kit.Floor(root, "Floor", Vector2.zero, new Vector2(Half * 2, Half * 2));

            Kit.Wall(root, "Wall N", new Vector2(-Half, Half), new Vector2(Half, Half), WallH, Surface.Plaster);
            Kit.Wall(root, "Wall S", new Vector2(-Half, -Half), new Vector2(Half, -Half), WallH, Surface.Plaster);
            Kit.Wall(root, "Wall E", new Vector2(Half, -Half), new Vector2(Half, Half), WallH, Surface.Plaster);
            Kit.Wall(root, "Wall W", new Vector2(-Half, -Half), new Vector2(-Half, Half), WallH, Surface.Plaster);

            // Accent strip at ~1 m: a horizon line that helps judge pitch.
            float s = Half - 0.3f;
            Kit.Wall(root, "Strip N", new Vector2(-Half, s), new Vector2(Half, s), 0.25f, Surface.AccentA, 0.1f, 0.9f);
            Kit.Wall(root, "Strip S", new Vector2(-Half, -s), new Vector2(Half, -s), 0.25f, Surface.AccentA, 0.1f, 0.9f);
            Kit.Wall(root, "Strip E", new Vector2(s, -Half), new Vector2(s, Half), 0.25f, Surface.AccentA, 0.1f, 0.9f);
            Kit.Wall(root, "Strip W", new Vector2(-s, -Half), new Vector2(-s, Half), 0.25f, Surface.AccentA, 0.1f, 0.9f);

            Kit.Floor(root, "Spawn Pad", Vector2.zero, new Vector2(2.5f, 2.5f), Surface.AccentA, 0.02f, 0.02f);

            // Low blocks (below eye line) as mid-range landmarks
            Kit.Box(root, "Block A", 8, 14, new Vector3(2, 0.9f, 2), Surface.Concrete);
            Kit.Box(root, "Block B", -12, 9, new Vector3(3, 0.9f, 1.5f), Surface.Concrete);
            Kit.Box(root, "Block C", 18, -4, new Vector3(1.5f, 0.9f, 4), Surface.AccentB);
            Kit.Box(root, "Block D", -6, 26, new Vector3(4, 0.9f, 1.5f), Surface.AccentB);
            Kit.Box(root, "Block E", -20, -14, new Vector3(2, 0.9f, 2), Surface.Concrete);

            // Tall pillars near the walls (far landmarks, outside target range)
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f + 0.13f;
                Kit.Box(root, $"Pillar {i}", Mathf.Sin(a) * 48f, Mathf.Cos(a) * 48f, new Vector3(2f, 10f, 2f),
                    i % 3 == 0 ? Surface.AccentB : Surface.Metal);
            }
        }
    }
}
