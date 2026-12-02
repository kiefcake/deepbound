using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class Centrepieces
    {
        private static readonly Color Ember = new Color(1f, 0.38f, 0.08f), MoltenCore = new Color(0.36f, 0.07f, 0.005f), MoltenSkin = new Color(0.3f, 0.04f, 0.01f),
            Iron = new Color(0.22f, 0.19f, 0.18f), Soot = new Color(0.12f, 0.1f, 0.09f), Timber = new Color(0.36f, 0.3f, 0.24f), Kelp = new Color(0.16f, 0.34f, 0.15f),
            SeaMarble = new Color(0.5f, 0.6f, 0.56f), CoralRed = new Color(0.85f, 0.42f, 0.36f), CoralPale = new Color(0.9f, 0.72f, 0.55f), Pearl = new Color(0.75f, 0.9f, 1f);

        private static readonly Kind[] Abyss = { Kind.Forge, Kind.Brimstone, Kind.Spires, Kind.Gibbet };
        private static readonly Kind[] Island = { Kind.Spires, Kind.Gibbet, Kind.Brimstone };
        private static readonly Kind[] Sunken = { Kind.Wreck, Kind.KelpBed, Kind.Shrine, Kind.Clam };

        private static string Tinted(string mat, Color c) => mat + "#" + ColorUtility.ToHtmlStringRGB(c);

        private static Kind Themed(DungeonLayout.Room room, int roll)
        {
            int depth = DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth : 0;
            if (DungeonLayout.Molten(depth))
            {
                if (room.Feature == RoomFeature.Lavafield) return roll < 30 || room.Lava == LavaShape.River ? Kind.None : Island[roll % Island.Length];
                return roll < 15 ? Kind.None : Abyss[roll % Abyss.Length];
            }
            if (DungeonLayout.Flooded(depth) && room.Feature != RoomFeature.Lavafield) return roll < 15 ? Kind.None : Sunken[roll % Sunken.Length];
            return Kind.None;
        }

        private static bool ThemedDepth
        {
            get
            {
                int depth = DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth : 0;
                return DungeonLayout.Molten(depth) || DungeonLayout.Flooded(depth);
            }
        }

        private static void BuildThemed(DungeonLayout.Room room, Kind kind, MeshKit.Batcher b, Transform lights, System.Random rng, Quaternion rot)
        {
            float R() => (float)rng.NextDouble();
            var c = room.Center;
            switch (kind)
            {
                case Kind.Forge:
                {
                    b.AddBox(c + Vector3.up * 0.35f, new Vector3(3.4f, 0.7f, 2.2f), Mat.Basalt, rot);
                    var anvil = c + rot * new Vector3(-0.7f, 0.7f, 0f);
                    b.AddBox(anvil + Vector3.up * 0.3f, new Vector3(0.5f, 0.6f, 0.45f), Tinted(Mat.Steel, Iron), rot);
                    b.AddBox(anvil + Vector3.up * 0.7f, new Vector3(1.3f, 0.22f, 0.55f), Tinted(Mat.Steel, Iron), rot);
                    b.Add(MeshKit.Cylinder(0.26f, 0.02f, 0.55f, 6), Tinted(Mat.Steel, Iron), Matrix4x4.TRS(anvil + Vector3.up * 0.7f + rot * new Vector3(-0.65f, 0f, 0f), rot * Quaternion.Euler(0f, 0f, 90f), Vector3.one));
                    b.AddBox(anvil + Vector3.up * 0.86f + rot * new Vector3(0.2f, 0f, 0f), new Vector3(0.7f, 0.08f, 0.1f), Tinted(Mat.Steel, Iron), rot * Quaternion.Euler(0f, 25f, 0f));
                    var trough = c + rot * new Vector3(1.1f, 0.71f, 0f);
                    b.AddBox(trough, new Vector3(1.0f, 0.12f, 1.8f), Mat.Basalt, rot);
                    var root = new GameObject("ForgeMetal").transform;
                    root.SetParent(lights, false);
                    var pool = MeshKit.Part(root, "Pool", MeshKit.Box(new Vector3(0.7f, 0.02f, 1.5f)), Mat.Glow, trough + Vector3.up * 0.07f, rot.eulerAngles);
                    var crucibleAt = trough + Vector3.up * 2.6f + rot * new Vector3(0f, 0f, 0.5f);
                    var stream = MeshKit.Part(root, "Pour", MeshKit.Box(new Vector3(0.1f, 2.2f, 0.1f)), Mat.Glow, crucibleAt + Vector3.down * 1.25f + rot * new Vector3(0.35f, 0f, 0f), rot.eulerAngles);
                    foreach (var r in new[] { pool.GetComponent<Renderer>(), stream.GetComponent<Renderer>() })
                    {
                        ArtLibrary.Tint(r, MoltenSkin);
                        ArtLibrary.SetGlow(r, MoltenCore * 2.2f);
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    MeshKit.MergeParts(root);
                    b.Add(MeshKit.Cylinder(0.32f, 0.5f, 0.6f, 10), Tinted(Mat.Steel, Soot), Matrix4x4.TRS(crucibleAt, rot * Quaternion.Euler(0f, 0f, -28f), Vector3.one));
                    foreach (float s in new[] { -1f, 1f })
                    {
                        var post = c + rot * new Vector3(1.1f, 0f, s * 1.6f);
                        b.AddBox(post + Vector3.up * 1.9f, new Vector3(0.22f, 3.8f, 0.22f), Tinted(Mat.Steel, Iron), rot);
                    }
                    b.AddBox(c + rot * new Vector3(1.1f, 3.75f, 0f), new Vector3(0.2f, 0.2f, 3.4f), Tinted(Mat.Steel, Iron), rot);
                    b.AddBox(crucibleAt + Vector3.up * 0.85f, new Vector3(0.05f, 1.1f, 0.05f), Tinted(Mat.Steel, Iron), rot);
                    for (int i = 0; i < 3; i++) b.AddBox(c + rot * new Vector3(-1.9f, 0.15f + i * 0.26f, -1.2f + i * 0.1f), new Vector3(0.9f, 0.24f, 0.35f), Tinted(Mat.Steel, Soot), rot * Quaternion.Euler(0f, R() * 20f, 0f));
                    Landmark(lights, trough + Vector3.up * 1.2f, Ember, 8f, 3.5f);
                    break;
                }
                case Kind.Brimstone:
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i / 9f * Mathf.PI * 2f + R() * 0.3f;
                        float r = 1.5f + R() * 0.4f;
                        float s = 0.45f + R() * 0.4f;
                        b.Add(MeshKit.Ball(s, 7, 5), Mat.Basalt, Matrix4x4.TRS(c + new Vector3(Mathf.Cos(a) * r, s * 0.4f, Mathf.Sin(a) * r), Quaternion.Euler(R() * 40f, R() * 360f, R() * 40f), new Vector3(1.3f, 0.9f + R() * 0.5f, 1f)));
                    }
                    b.Add(MeshKit.Cylinder(1.45f, 0.9f, 0.35f, 12), Tinted(Mat.Rubble, new Color(0.55f, 0.48f, 0.2f)), Matrix4x4.TRS(c, rot, Vector3.one));
                    var root = new GameObject("BrimstoneVent").transform;
                    root.SetParent(lights, false);
                    var mouth = MeshKit.Part(root, "Vent", MeshKit.Cylinder(0.8f, 0.6f, 0.04f, 12), Mat.Glow, c + Vector3.up * 0.34f);
                    ArtLibrary.Tint(mouth.GetComponent<Renderer>(), MoltenSkin);
                    ArtLibrary.SetGlow(mouth.GetComponent<Renderer>(), MoltenCore * 2.6f);
                    mouth.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    MeshKit.MergeParts(root);
                    Landmark(lights, c + Vector3.up * 1.1f, Ember, 7f, 3f);
                    break;
                }
                case Kind.Spires:
                {
                    int n = 5 + rng.Next(3);
                    for (int i = 0; i < n; i++)
                    {
                        float a = i / (float)n * Mathf.PI * 2f + R() * 0.5f;
                        float r = i == 0 ? 0f : 0.7f + R() * 1.1f;
                        float h = i == 0 ? 4.2f + R() * 1.5f : 1.2f + R() * 2.6f;
                        float w = i == 0 ? 0.55f : 0.22f + R() * 0.25f;
                        var at = c + new Vector3(Mathf.Cos(a) * r, -0.1f, Mathf.Sin(a) * r);
                        var lean = Quaternion.Euler((R() - 0.5f) * 30f, R() * 360f, (R() - 0.5f) * 30f);
                        b.Add(MeshKit.Cylinder(w, 0.01f, h, 5), Mat.Obsidian, Matrix4x4.TRS(at, lean, Vector3.one));
                    }
                    var root = new GameObject("SpireCore").transform;
                    root.SetParent(lights, false);
                    var core = MeshKit.Part(root, "Core", MeshKit.Ball(0.35f, 8, 6), Mat.Glow, c + Vector3.up * 0.4f);
                    ArtLibrary.SetGlow(core.GetComponent<Renderer>(), MoltenCore * 3f);
                    core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    MeshKit.MergeParts(root);
                    Landmark(lights, c + Vector3.up * 0.8f, Ember, 6.5f, 2.4f);
                    break;
                }
                case Kind.Gibbet:
                {
                    var post = c + rot * new Vector3(-0.6f, 0f, 0f);
                    b.AddBox(post + Vector3.up * 2.6f, new Vector3(0.3f, 5.2f, 0.3f), Tinted(Mat.Steel, Iron), rot);
                    b.AddBox(post + Vector3.up * 0.25f, new Vector3(1.1f, 0.5f, 1.1f), Mat.Basalt, rot);
                    b.AddBox(post + Vector3.up * 5.05f + rot * new Vector3(1.1f, 0f, 0f), new Vector3(2.5f, 0.24f, 0.24f), Tinted(Mat.Steel, Iron), rot);
                    b.AddBox(post + Vector3.up * 4.3f + rot * new Vector3(0.6f, 0f, 0f), new Vector3(0.12f, 1.6f, 0.12f), Tinted(Mat.Steel, Iron), rot * Quaternion.Euler(0f, 0f, -45f));
                    var hang = post + rot * new Vector3(2f, 0f, 0f);
                    for (int k = 0; k < 6; k++) b.AddBox(hang + Vector3.up * (4.85f - k * 0.18f), new Vector3(0.05f, 0.16f, 0.05f), Tinted(Mat.Steel, Iron), Quaternion.Euler(0f, k * 45f, 0f));
                    var cage = hang + Vector3.up * 2.2f;
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i / 8f * Mathf.PI * 2f;
                        b.AddBox(cage + new Vector3(Mathf.Cos(a) * 0.5f, 0.8f, Mathf.Sin(a) * 0.5f), new Vector3(0.05f, 1.6f, 0.05f), Tinted(Mat.Steel, Iron));
                    }
                    b.Add(MeshKit.Cylinder(0.56f, 0.56f, 0.08f, 12), Tinted(Mat.Steel, Iron), Matrix4x4.TRS(cage, Quaternion.identity, Vector3.one));
                    b.Add(MeshKit.Cylinder(0.56f, 0.08f, 0.35f, 12), Tinted(Mat.Steel, Iron), Matrix4x4.TRS(cage + Vector3.up * 1.6f, Quaternion.identity, Vector3.one));
                    Props.BonePile(b, cage + Vector3.up * 0.08f, rng);
                    var coals = new GameObject("GibbetCoals").transform;
                    coals.SetParent(lights, false);
                    for (int i = 0; i < 7; i++)
                    {
                        var at = hang + new Vector3((R() - 0.5f) * 1.4f, 0.06f, (R() - 0.5f) * 1.4f);
                        var coal = MeshKit.Part(coals, "Coal", MeshKit.Ball(0.14f + R() * 0.1f, 6, 4), Mat.Glow, at);
                        ArtLibrary.SetGlow(coal.GetComponent<Renderer>(), MoltenCore * (1.2f + R()));
                        coal.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    MeshKit.MergeParts(coals);
                    b.Add(MeshKit.Cylinder(1f, 0.9f, 0.12f, 10), Mat.Basalt, Matrix4x4.TRS(hang, Quaternion.identity, Vector3.one));
                    Landmark(lights, hang + Vector3.up * 0.8f, Ember, 6f, 2.4f);
                    break;
                }
                case Kind.Wreck:
                {
                    var keel = rot * Vector3.forward;
                    var beam = rot * Vector3.right;
                    var timber = Tinted(Mat.Wood, Timber);
                    var tilt = rot * Quaternion.Euler(0f, 0f, 18f);
                    b.AddBox(c + Vector3.up * 0.25f, new Vector3(0.45f, 0.5f, 6.4f), timber, tilt);
                    for (int i = 0; i < 6; i++)
                    {
                        float z = -2.6f + i * 1.05f;
                        float w = 1.6f - Mathf.Abs(z) * 0.18f;
                        for (int seg = 0; seg < 4; seg++)
                        {
                            float a0 = seg / 4f * Mathf.PI * 0.5f, a1 = (seg + 1) / 4f * Mathf.PI * 0.5f;
                            foreach (float s in new[] { -1f, 1f })
                            {
                                if (s > 0f && i % 2 == 1 && seg >= 2) continue;
                                var p0 = c + keel * z + beam * s * Mathf.Sin(a0) * w + Vector3.up * (0.25f + (1f - Mathf.Cos(a0)) * 2.4f);
                                var p1 = c + keel * z + beam * s * Mathf.Sin(a1) * w + Vector3.up * (0.25f + (1f - Mathf.Cos(a1)) * 2.4f);
                                b.AddBox((p0 + p1) / 2f, new Vector3(0.16f, 0.2f, (p1 - p0).magnitude + 0.05f), timber, Quaternion.LookRotation(p1 - p0, keel));
                            }
                        }
                    }
                    for (int k = 0; k < 5; k++)
                    {
                        float y = 0.6f + k * 0.42f;
                        b.AddBox(c - beam * (1.1f + k * 0.12f) + Vector3.up * y, new Vector3(0.06f, 0.36f, 4.6f - k * 0.5f), timber, rot * Quaternion.Euler(0f, 0f, -20f + k * 6f));
                    }
                    b.Add(MeshKit.Cylinder(0.16f, 0.12f, 5.5f, 8), timber, Matrix4x4.TRS(c + keel * 0.6f + Vector3.up * 0.3f, rot * Quaternion.Euler(52f, 0f, 14f), Vector3.one));
                    b.AddBox(c + keel * 3.4f + Vector3.up * 1.6f, new Vector3(0.3f, 0.3f, 1.6f), timber, rot * Quaternion.Euler(-35f, 0f, 0f));
                    for (int i = 0; i < 3; i++)
                        b.Add(MeshKit.Ball(0.05f, 5, 3), Tinted(Mat.Bone, CoralPale), Matrix4x4.TRS(c + keel * (R() * 4f - 2f) + beam * 1.3f + Vector3.up * (0.8f + R()), Quaternion.identity, Vector3.one));
                    Props.Crate(b, c + keel * -1.8f + beam * 0.4f, 0.7f, R() * 40f);
                    Landmark(lights, c + Vector3.up * 3f, new Color(0.45f, 0.75f, 0.7f), 9f, 2.6f);
                    break;
                }
                case Kind.KelpBed:
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float a = R() * Mathf.PI * 2f, r = R() * 2.6f;
                        b.Add(MeshKit.Ball(0.4f + R() * 0.5f, 7, 5), Tinted(Mat.Rubble, new Color(0.3f, 0.36f, 0.32f)), Matrix4x4.TRS(c + new Vector3(Mathf.Cos(a) * r, 0.1f, Mathf.Sin(a) * r), Quaternion.Euler(R() * 30f, R() * 360f, 0f), new Vector3(1.3f, 0.7f, 1f)));
                    }
                    for (int i = 0; i < 16; i++)
                    {
                        float a = R() * Mathf.PI * 2f, r = 0.4f + R() * 2.6f;
                        var foot = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                        float len = Mathf.Min(room.Height - 0.6f, 2.5f + R() * 3.5f);
                        var strand = MeshKit.Part(lights, "Kelp", MeshKit.Box(new Vector3(0.16f, len, 0.02f)), Mat.Cloth, foot + Vector3.up * len / 2f, new Vector3(0f, R() * 180f, (R() - 0.5f) * 8f));
                        ArtLibrary.Tint(strand.GetComponent<Renderer>(), Kelp * (0.75f + R() * 0.5f));
                        strand.AddComponent<BannerSway>();
                        for (int leaf = 0; leaf < 3; leaf++)
                        {
                            var blade = MeshKit.Part(strand.transform, "Blade", MeshKit.Box(new Vector3(0.28f, 0.5f, 0.015f)), Mat.Cloth, new Vector3(0.12f, (leaf - 1f) * len * 0.28f, 0f), new Vector3(0f, 0f, -35f));
                            ArtLibrary.Tint(blade.GetComponent<Renderer>(), Kelp * 1.1f);
                        }
                    }
                    Landmark(lights, c + Vector3.up * 2.5f, new Color(0.35f, 0.8f, 0.6f), 8f, 2.2f);
                    break;
                }
                case Kind.Shrine:
                {
                    var marble = Tinted(Mat.Marble, SeaMarble);
                    for (int s = 0; s < 3; s++) b.Add(MeshKit.Cylinder(2.4f - s * 0.55f, 2.4f - s * 0.55f, 0.25f, 16), marble, Matrix4x4.TRS(c + Vector3.up * (s * 0.25f), Quaternion.identity, Vector3.one));
                    var foot = c + Vector3.up * 0.75f;
                    b.Add(MeshKit.Cylinder(0.45f, 0.38f, 1.3f, 10), marble, Matrix4x4.TRS(foot, rot, Vector3.one));
                    b.Add(MeshKit.Cylinder(0.55f, 0.3f, 0.9f, 10), marble, Matrix4x4.TRS(foot + Vector3.up * 1.3f, rot, Vector3.one));
                    b.Add(MeshKit.Ball(0.32f, 10, 8), marble, Matrix4x4.TRS(foot + Vector3.up * 2.45f, rot, Vector3.one));
                    b.Add(MeshKit.Cylinder(0.3f, 0.1f, 0.5f, 10), marble, Matrix4x4.TRS(foot + Vector3.up * 2.15f + rot * new Vector3(0f, -0.2f, 0.18f), rot * Quaternion.Euler(30f, 0f, 0f), Vector3.one));
                    var hand = foot + Vector3.up * 2f + rot * new Vector3(0.55f, 0f, 0f);
                    b.AddBox(hand, new Vector3(0.12f, 0.12f, 0.12f), marble, rot);
                    b.AddBox(hand + Vector3.up * 0.5f, new Vector3(0.06f, 2.6f, 0.06f), Tinted(Mat.Gold, new Color(0.5f, 0.55f, 0.36f)), rot);
                    foreach (float t in new[] { -0.2f, 0f, 0.2f }) b.AddBox(hand + Vector3.up * 1.95f + rot * new Vector3(0f, 0f, t), new Vector3(0.05f, 0.45f, 0.05f), Tinted(Mat.Gold, new Color(0.5f, 0.55f, 0.36f)), rot);
                    b.AddBox(hand + Vector3.up * 1.75f, new Vector3(0.06f, 0.06f, 0.5f), Tinted(Mat.Gold, new Color(0.5f, 0.55f, 0.36f)), rot);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i / 5f * Mathf.PI * 2f + R();
                        var at = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.5f + Vector3.up * 0.5f;
                        if (i % 2 == 0) Props.Candles(lights, at, new Color(0.5f, 0.95f, 0.85f));
                        else b.Add(MeshKit.Ball(0.12f, 6, 4), Tinted(Mat.Gold, new Color(0.7f, 0.6f, 0.3f)), Matrix4x4.TRS(at + Vector3.up * 0.05f, Quaternion.identity, new Vector3(1f, 0.4f, 1f)));
                    }
                    Landmark(lights, c + Vector3.up * 3.5f, new Color(0.4f, 0.85f, 0.75f), 9f, 3f);
                    break;
                }
                case Kind.Clam:
                {
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i / 14f * Mathf.PI * 2f + R() * 0.2f;
                        float r = 1.9f + R() * 0.4f;
                        var at = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                        for (int k = 0; k < 3; k++)
                            b.Add(MeshKit.Cylinder(0.1f + R() * 0.08f, 0.02f, 0.5f + R() * 0.9f, 5), Tinted(Mat.Bone, R() < 0.5f ? CoralRed : CoralPale), Matrix4x4.TRS(at + new Vector3((R() - 0.5f) * 0.4f, 0f, (R() - 0.5f) * 0.4f), Quaternion.Euler((R() - 0.5f) * 40f, R() * 360f, (R() - 0.5f) * 40f), Vector3.one));
                    }
                    var shell = Tinted(Mat.Bone, new Color(0.72f, 0.68f, 0.62f));
                    b.Add(MeshKit.Ball(1.2f, 12, 6), shell, Matrix4x4.TRS(c + Vector3.up * 0.35f, rot, new Vector3(1.25f, 0.4f, 1f)));
                    b.Add(MeshKit.Ball(1.2f, 12, 6), shell, Matrix4x4.TRS(c + Vector3.up * 1.05f + rot * new Vector3(0f, 0f, -0.55f), rot * Quaternion.Euler(-40f, 0f, 0f), new Vector3(1.25f, 0.35f, 1f)));
                    for (int ridge = 0; ridge < 7; ridge++) b.AddBox(c + Vector3.up * 0.55f + rot * new Vector3((ridge - 3f) * 0.32f, 0f, 0.6f), new Vector3(0.06f, 0.12f, 0.9f), shell, rot * Quaternion.Euler(0f, (ridge - 3f) * 8f, 0f));
                    var root = new GameObject("ClamPearl").transform;
                    root.SetParent(lights, false);
                    var pearl = MeshKit.Part(root, "Pearl", MeshKit.Ball(0.3f, 10, 8), Mat.Glow, c + Vector3.up * 0.75f);
                    ArtLibrary.SetGlow(pearl.GetComponent<Renderer>(), Pearl * 0.6f);
                    pearl.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    MeshKit.MergeParts(root);
                    Landmark(lights, c + Vector3.up * 1.2f, Pearl, 6f, 2.2f);
                    break;
                }
            }
        }
    }
}
