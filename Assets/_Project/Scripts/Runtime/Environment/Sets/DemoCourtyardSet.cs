using UnityEngine;

namespace CanYouHitThat.Environment.Sets
{
    /// <summary>
    /// DEMO of the per-flick workflow (not a real clip): the shooter holds a long lane from behind a crate;
    /// the enemy swings out of a doorway on the right at ~37°, 18 m.
    ///
    /// Top-down (shooter at origin looking +Z):
    ///
    ///   z=34  ───────────── far wall / platform ─────────────
    ///         |                                 |  interior |
    ///         |         lane                    D  (dark)   |   D = doorway at x=11, z 13.5–16
    ///         |                                 |           |
    ///   z=0   |  [crate] S                      |
    ///   z=-6  ───────────────────────────────────
    ///        x=-8                              x=11
    /// </summary>
    public class DemoCourtyardSet : FlickSet
    {
        public override string Id => "demo-courtyard";

        public override Palette Palette => new Palette
        {
            Floor = new Color(0.80f, 0.72f, 0.60f),
            Plaster = new Color(0.90f, 0.80f, 0.66f),
            Stone = new Color(0.76f, 0.64f, 0.50f),
            Concrete = new Color(0.66f, 0.60f, 0.54f),
            Trim = new Color(0.36f, 0.28f, 0.22f),
            Crate = new Color(0.58f, 0.42f, 0.27f),
            AccentA = new Color(0.16f, 0.58f, 0.62f),
            AccentB = new Color(0.86f, 0.42f, 0.22f),
            Interior = new Color(0.30f, 0.25f, 0.22f),
        };

        public override SetLighting Lighting
        {
            get
            {
                var l = SetLighting.Default;
                l.SunEuler = new Vector3(48f, -120f, 0f);
                l.SunColor = new Color(1f, 0.90f, 0.75f);
                l.SunIntensity = 1.25f;
                l.Sky = new Color(0.62f, 0.78f, 0.92f);
                l.AmbientEquator = new Color(0.72f, 0.64f, 0.55f);
                return l;
            }
        }

        public override void Build(Transform root)
        {
            const float H = 4f;
            Kit.Floor(root, "Ground", new Vector2(4f, 14f), new Vector2(40f, 50f));

            // Perimeter
            Kit.Wall(root, "Left Wall", new Vector2(-8, -6), new Vector2(-8, 34), H, Surface.Plaster);
            Kit.Wall(root, "Back Wall", new Vector2(-8, -6), new Vector2(11, -6), H, Surface.Plaster);
            Kit.Wall(root, "Far Wall", new Vector2(-8, 34), new Vector2(20, 34), H + 2, Surface.Stone);

            // Right wall with the doorway (gap z 13.5–16) the enemy swings from
            Kit.Wall(root, "Right Wall A", new Vector2(11, -6), new Vector2(11, 13.5f), H, Surface.Plaster);
            Kit.Wall(root, "Right Wall B", new Vector2(11, 16), new Vector2(11, 34), H, Surface.Plaster);
            Kit.Block(root, "Door Lintel", new Vector3(11, 2.6f + (H - 2.6f) / 2, 14.75f), new Vector3(0.5f, H - 2.6f, 2.5f), Surface.Stone);
            Kit.Block(root, "Door Frame L", new Vector3(10.7f, 1.3f, 13.4f), new Vector3(0.2f, 2.6f, 0.25f), Surface.Trim);
            Kit.Block(root, "Door Frame R", new Vector3(10.7f, 1.3f, 16.1f), new Vector3(0.2f, 2.6f, 0.25f), Surface.Trim);

            // Dark room behind the doorway so the gap reads as "inside" rather than sky
            Kit.Floor(root, "Room Floor", new Vector2(14f, 14.75f), new Vector2(6f, 8f), Surface.Concrete);
            Kit.Wall(root, "Room Back", new Vector2(17, 10.5f), new Vector2(17, 19), H, Surface.Interior);
            Kit.Wall(root, "Room Side A", new Vector2(11, 10.5f), new Vector2(17, 10.5f), H, Surface.Interior);
            Kit.Wall(root, "Room Side B", new Vector2(11, 19), new Vector2(17, 19), H, Surface.Interior);
            Kit.Block(root, "Room Roof", new Vector3(14, H + 0.15f, 14.75f), new Vector3(6.5f, 0.3f, 9f), Surface.Stone);

            // Base trim along the lane walls
            Kit.Wall(root, "Trim L", new Vector2(-7.7f, -6), new Vector2(-7.7f, 34), 0.3f, Surface.Trim, 0.12f);
            Kit.Wall(root, "Trim R A", new Vector2(10.7f, -6), new Vector2(10.7f, 13.2f), 0.3f, Surface.Trim, 0.12f);
            Kit.Wall(root, "Trim R B", new Vector2(10.7f, 16.3f), new Vector2(10.7f, 34), 0.3f, Surface.Trim, 0.12f);

            // Shooter's cover (below eye height) and lane clutter (kept off the sight line to the door)
            Kit.Box(root, "Cover Crate", -1.3f, 1.8f, new Vector3(1.2f, 1.2f, 1.2f), Surface.Crate);
            Kit.Box(root, "Cover Crate Top", -1.3f, 1.8f, new Vector3(0.8f, 0.35f, 0.8f), Surface.Crate, 1.2f, 15f);
            Kit.Box(root, "Lane Crate A", -4.5f, 12f, new Vector3(1.6f, 1.6f, 1.6f), Surface.Crate);
            Kit.Box(root, "Lane Crate B", 3.5f, 24f, new Vector3(1.4f, 1.4f, 1.4f), Surface.Crate, 0f, 30f);
            Kit.Box(root, "Planter", -6.8f, 20f, new Vector3(1.6f, 0.8f, 5f), Surface.Stone);

            // Raised platform + stairs at the far end of the lane
            Kit.Box(root, "Platform", 4f, 31f, new Vector3(14f, 1.4f, 5.5f), Surface.Stone);
            Kit.Stairs(root, "Platform Stairs", -1.5f, 26.2f, 3f, 1.4f, 5, Surface.Concrete, 0.4f);
            Kit.Box(root, "Platform Rail", 5.5f, 28.4f, new Vector3(7f, 0.25f, 0.15f), Surface.Metal, 1.4f + 0.85f);

            // Accent banners (colour landmarks)
            Kit.Block(root, "Banner Far", new Vector3(4f, 4.2f, 33.65f), new Vector3(3f, 2.2f, 0.1f), Surface.AccentB);
            Kit.Block(root, "Banner Left", new Vector3(-7.65f, 2.6f, 8f), new Vector3(0.1f, 1.6f, 2.4f), Surface.AccentA);
        }
    }
}
