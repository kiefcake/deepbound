using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class Props
    {
        public struct Footprint
        {
            public Vector3 At;
            public Vector2 Half;
            public float Yaw, Height;
            public string What;
        }

        public static System.Collections.Generic.List<Footprint> Recording;

        private static void Record(Vector3 at, Vector2 half, float yaw, float height, string what) =>
            Recording?.Add(new Footprint { At = at, Half = half, Yaw = yaw, Height = height, What = what });

        public static bool Overlap(Footprint a, Footprint b, float margin)
        {
            if (a.At.y >= b.At.y + b.Height - 0.02f || b.At.y >= a.At.y + a.Height - 0.02f) return false;
            var axes = new[] { Axis(a.Yaw, 0f), Axis(a.Yaw, 90f), Axis(b.Yaw, 0f), Axis(b.Yaw, 90f) };
            var d = new Vector2(b.At.x - a.At.x, b.At.z - a.At.z);
            foreach (var n in axes)
            {
                float ra = Reach(a, n), rb = Reach(b, n);
                if (Mathf.Abs(Vector2.Dot(d, n)) >= ra + rb - margin) return false;
            }
            return true;
        }

        private static Vector2 Axis(float yaw, float extra)
        {
            float r = (yaw + extra) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), -Mathf.Sin(r));
        }

        private static float Reach(Footprint f, Vector2 n) =>
            Mathf.Abs(Vector2.Dot(Axis(f.Yaw, 0f), n)) * f.Half.x + Mathf.Abs(Vector2.Dot(Axis(f.Yaw, 90f), n)) * f.Half.y;

        private static readonly Vector2[] PillarProfile =
        {
            new Vector2(0.75f, 0f), new Vector2(0.75f, 0.35f), new Vector2(0.55f, 0.5f),
            new Vector2(0.48f, 0.6f), new Vector2(0.45f, 1f),
        };

        public static void Pillar(MeshKit.Batcher b, Vector3 floor, float height)
        {
            b.Add(MeshKit.Lathe("pillarBase", PillarProfile, 8), Mat.StoneWall, Matrix4x4.Translate(floor));
            b.Add(MeshKit.Cylinder(0.45f, 0.45f, height - 1.6f, 8), Mat.StoneWall, Matrix4x4.Translate(floor + Vector3.up * 0.8f));

            b.Add(MeshKit.Lathe("pillarBase", PillarProfile, 8), Mat.StoneWall,
                Matrix4x4.TRS(floor + Vector3.up * height, Quaternion.Euler(180f, 0f, 0f), Vector3.one));
        }

        public static void Crate(MeshKit.Batcher b, Vector3 floor, float size, float yaw)
        {
            string slug = ((int)(floor.x * 3f + floor.z * 5f) & 1) == 0 ? "wooden_crate_01" : "wooden_crate_02";
            if (b.AddModel(slug, size, floor, yaw))
            {
                if (Recording != null && ModelKit.Size(slug, size, out var dims)) Record(floor, new Vector2(dims.x, dims.z) / 2f, yaw, size, "crate");
                return;
            }
            Record(floor, Vector2.one * size / 2f, yaw, size, "crate");
            var rot = Quaternion.Euler(0f, yaw, 0f);
            var c = floor + Vector3.up * size / 2f;
            b.AddBox(c, Vector3.one * size, Mat.Wood, rot);

            float h = size / 2f, t = size * 0.12f;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1 : 1, sz = (i & 2) == 0 ? -1 : 1;
                b.AddBox(c + rot * new Vector3(sx * (h - t / 2f + 0.01f), 0f, sz * (h - t / 2f + 0.01f)), new Vector3(t, size + 0.01f, t), Mat.Wood, rot);
            }
            b.AddBox(c + Vector3.up * (h - t / 2f + 0.005f), new Vector3(size + 0.02f, t, size + 0.02f) * 1f, Mat.Wood, rot);

            float seam = size * 0.025f;
            for (int f = 0; f < 4; f++)
            {
                var fr = rot * Quaternion.Euler(0f, f * 90f, 0f);
                var face = c + fr * new Vector3(0f, 0f, h + 0.004f);
                for (int k = -1; k <= 1; k += 2)
                    b.AddBox(face + Vector3.up * (k * size * 0.17f), new Vector3(size - 2f * t, seam, 0.01f), Mat.Dark, fr);
                if ((f & 1) == 0)
                    b.AddBox(face + fr * new Vector3(0f, 0f, 0.012f), new Vector3((size - 2f * t) * 1.32f, t * 0.7f, 0.02f), Mat.Wood, fr * Quaternion.Euler(0f, 0f, 45f));
            }
            float cap = t * 1.25f;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1 : 1, sz = (i & 2) == 0 ? -1 : 1;
                b.AddBox(c + rot * new Vector3(sx * (h - cap / 2f + 0.02f), h - cap / 2f + 0.02f, sz * (h - cap / 2f + 0.02f)), Vector3.one * cap, Mat.Steel, rot);
            }
        }

        public static void Barrel(MeshKit.Batcher b, Vector3 floor)
        {
            int seed = (int)(floor.x * 7f + floor.z * 13f);
            float tall = 0.95f + (seed & 3) * 0.04f;
            Record(floor, Vector2.one * 0.36f, 0f, tall, "barrel");
            if (b.AddModel("wine_barrel_01", tall, floor, (seed * 37) % 360)) return;
            StavedBarrel((mesh, mat, pos, yaw) => b.Add(mesh, mat, Matrix4x4.TRS(floor + pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one)),
                1f, 0.32f, 0.42f, new[] { 0.22f, 0.72f }, (int)(floor.x * 7f + floor.z * 13f));
        }

        public static void StavedBarrel(System.Action<Mesh, string, Vector3, float> add, float height, float endR, float bellyR, float[] hoops, int seed)
        {
            const int Staves = 12;
            float step = 360f / Staves;
            var profile = new[]
            {
                new Vector2(endR, 0f), new Vector2(Mathf.Lerp(endR, bellyR, 0.8f), height * 0.3f), new Vector2(bellyR, height * 0.5f),
                new Vector2(Mathf.Lerp(endR, bellyR, 0.8f), height * 0.7f), new Vector2(endR, height),
            };
            string key = "stave" + height.ToString("F2") + endR.ToString("F2") + bellyR.ToString("F2");
            var stave = MeshKit.Lathe(key, profile, 3, false, step - 2.2f);
            var core = new Vector2[profile.Length + 2];
            core[0] = new Vector2(0f, 0.01f);
            for (int i = 0; i < profile.Length; i++) core[i + 1] = new Vector2(profile[i].x * 0.965f, Mathf.Clamp(profile[i].y, 0.01f, height - 0.01f));
            core[core.Length - 1] = new Vector2(0f, height - 0.01f);
            add(MeshKit.Lathe(key + "core", core, 12), Mat.Dark, Vector3.zero, 0f);
            float twist = (seed & 7) * 3.7f;
            for (int i = 0; i < Staves; i++) add(stave, Mat.Wood, Vector3.zero, twist + i * step);
            float RadiusAt(float y)
            {
                for (int i = 0; i < profile.Length - 1; i++)
                    if (y <= profile[i + 1].y) return Mathf.Lerp(profile[i].x, profile[i + 1].x, Mathf.InverseLerp(profile[i].y, profile[i + 1].y, y));
                return endR;
            }
            foreach (float hy in hoops)
            {
                float y = hy * height, r = RadiusAt(y) + 0.012f;
                add(MeshKit.Cylinder(r, r, 0.05f, 16), Mat.Steel, new Vector3(0f, y - 0.025f, 0f), 0f);
                for (int k = 0; k < 4; k++)
                {
                    float a = (twist + 45f + k * 90f) * Mathf.Deg2Rad;
                    add(MeshKit.Box(new Vector3(0.022f, 0.022f, 0.022f)), Mat.Steel, new Vector3(Mathf.Sin(a) * (r + 0.006f), y, Mathf.Cos(a) * (r + 0.006f)), 0f);
                }
            }

            float lidY = height - 0.035f, lidR = endR * 0.93f;
            add(MeshKit.Cylinder(lidR, lidR, 0.02f, 14), Mat.Wood, new Vector3(0f, lidY - 0.01f, 0f), twist);
            for (int k = -1; k <= 1; k += 2)
                add(MeshKit.Box(new Vector3(lidR * 1.8f, 0.012f, 0.012f)), Mat.Dark, new Vector3(0f, lidY + 0.004f, 0f) + Quaternion.Euler(0f, twist, 0f) * new Vector3(0f, 0f, k * lidR * 0.33f), twist);
            add(MeshKit.Cylinder(0.035f, 0.03f, 0.03f, 8), Mat.Wood, new Vector3(lidR * 0.45f, lidY + 0.01f, 0f), 0f);
        }

        public static void BonePile(MeshKit.Batcher b, Vector3 floor, System.Random rng)
        {
            for (int i = 0; i < 6; i++)
            {
                var p = floor + new Vector3((float)rng.NextDouble() - 0.5f, 0.03f, (float)rng.NextDouble() - 0.5f) * 1.2f;
                p.y = floor.y + 0.03f;
                b.AddBox(p, new Vector3(0.05f, 0.05f, 0.3f + (float)rng.NextDouble() * 0.2f), Mat.Bone,
                    Quaternion.Euler(0f, rng.Next(360), rng.Next(-15, 15)));
            }
            b.Add(MeshKit.Ball(0.12f, 8, 6), Mat.Bone, Matrix4x4.TRS(floor + new Vector3(0.2f, 0.1f, 0.1f), Quaternion.Euler(-20f, rng.Next(360), 70f), Vector3.one));
        }

        public static void Rubble(MeshKit.Batcher b, Vector3 floor, System.Random rng)
        {
            for (int i = 0; i < 5; i++)
            {
                float s = 0.25f + (float)rng.NextDouble() * 0.45f;
                var p = floor + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 1.8f;
                b.AddBox(p + Vector3.up * s * 0.3f, new Vector3(s, s * 0.7f, s * 0.9f), Mat.Rubble,
                    Quaternion.Euler(rng.Next(-25, 25), rng.Next(360), rng.Next(-25, 25)));
            }
        }

        public static void Throne(MeshKit.Batcher b, Vector3 floor, Quaternion facing)
        {
            b.AddBox(floor + facing * new Vector3(0f, 0.2f, 0f), new Vector3(6f, 0.4f, 4f), Mat.StoneWall, facing);
            b.AddBox(floor + facing * new Vector3(0f, 0.6f, -0.4f), new Vector3(4.5f, 0.4f, 3f), Mat.StoneWall, facing);
            b.AddBox(floor + facing * new Vector3(0f, 1.3f, -0.6f), new Vector3(2.2f, 1f, 1.6f), Mat.StoneWall, facing);
            b.AddBox(floor + facing * new Vector3(0f, 3.2f, -1.3f), new Vector3(2.4f, 4.8f, 0.4f), Mat.StoneWall, facing);
            b.AddBox(floor + facing * new Vector3(0f, 5.7f, -1.3f), new Vector3(1.4f, 0.4f, 0.45f), Mat.Gold, facing);
            b.AddBox(floor + facing * new Vector3(1.2f, 2.2f, -0.6f), new Vector3(0.3f, 0.9f, 1.6f), Mat.Gold, facing);
            b.AddBox(floor + facing * new Vector3(-1.2f, 2.2f, -0.6f), new Vector3(0.3f, 0.9f, 1.6f), Mat.Gold, facing);
        }

        public static void Merchant(Transform parent, Vector3 floor, Vector3 lookAt, MeshKit.Batcher b)
        {
            var root = new GameObject("Merchant").transform;
            root.SetParent(parent, false);
            root.position = floor;
            var facing = lookAt - floor;
            facing.y = 0f;
            root.rotation = Quaternion.LookRotation(facing);
            MerchantFigure(root);

            var table = root.position + root.forward * 0.9f;
            b.AddBox(table + Vector3.up * 0.85f, new Vector3(1.8f, 0.08f, 0.7f), Mat.Wood, root.rotation);
            b.AddBox(table + root.right * 0.75f + Vector3.up * 0.42f, new Vector3(0.08f, 0.84f, 0.6f), Mat.Wood, root.rotation);
            b.AddBox(table - root.right * 0.75f + Vector3.up * 0.42f, new Vector3(0.08f, 0.84f, 0.6f), Mat.Wood, root.rotation);

            var wares = new GameObject("SilasWares").transform;
            wares.SetParent(root.parent, false);
            wares.SetPositionAndRotation(root.position, root.rotation);

            Vector3 Local(float along) => root.InverseTransformPoint(table + root.right * along + Vector3.up * 0.89f);
            foreach (float along in new[] { -0.65f, -0.4f })
            {
                var flask = MeshKit.Part(wares, "Draught" + along, MeshKit.Lathe("flask", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.08f, 0.02f), new Vector2(0.11f, 0.08f), new Vector2(0.1f, 0.15f),
                    new Vector2(0.04f, 0.2f), new Vector2(0.035f, 0.28f), new Vector2(0f, 0.28f),
                }, 10), Mat.Glow, Local(along));
                ArtLibrary.SetGlow(flask.GetComponent<Renderer>(), new Color(0.95f, 0.15f, 0.15f) * 1.4f);
            }
            MeshKit.Part(wares, "EmberBowl", MeshKit.Lathe("emberBowl", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.14f, 0.01f), new Vector2(0.18f, 0.09f), new Vector2(0f, 0.06f),
            }, 10), Mat.Wood, Local(-0.05f));
            for (int i = 0; i < 4; i++)
            {
                var ember = MeshKit.Part(wares, "BowlEmber" + i, MeshKit.Ball(0.04f, 5, 4), Mat.Glow, Local(-0.05f) + new Vector3(Mathf.Cos(i * 1.6f) * 0.07f, 0.08f, Mathf.Sin(i * 1.6f) * 0.07f));
                ArtLibrary.SetGlow(ember.GetComponent<Renderer>(), Loot.LootInfo.EmberColor * 1.6f);
            }
            MeshKit.Part(wares, "SigilTablet", MeshKit.Box(new Vector3(0.18f, 0.24f, 0.05f)), Mat.StoneWall, Local(0.3f) + new Vector3(0f, 0.12f, 0f), new Vector3(-12f, 0f, 0f));
            var glyph = MeshKit.Part(wares, "SigilGlyph", MeshKit.Box(new Vector3(0.04f, 0.16f, 0.06f)), Mat.Glow, Local(0.3f) + new Vector3(0f, 0.12f, 0.005f), new Vector3(-12f, 0f, 0f));
            ArtLibrary.SetGlow(glyph.GetComponent<Renderer>(), Loot.LootInfo.SigilColor * 1.6f);
            MeshKit.Part(wares, "Charm", MeshKit.Cylinder(0.08f, 0.08f, 0.03f, 12), Mat.Gold, Local(0.6f) + new Vector3(0f, 0.02f, 0f));
            var stone = MeshKit.Part(wares, "CharmStone", MeshKit.Ball(0.05f, 8, 6), Mat.Glow, Local(0.6f) + new Vector3(0f, 0.05f, 0f));
            ArtLibrary.SetGlow(stone.GetComponent<Renderer>(), new Color(0.45f, 0.7f, 1f) * 1.6f);

            var rack = root.InverseTransformPoint(table + root.right * 0.95f + Vector3.up * 0.89f);
            MeshKit.Part(wares, "PendantRackPost", MeshKit.Box(new Vector3(0.03f, 0.45f, 0.03f)), Mat.Wood, rack + new Vector3(0f, 0.22f, 0f));
            MeshKit.Part(wares, "PendantRackBar", MeshKit.Box(new Vector3(0.36f, 0.025f, 0.025f)), Mat.Wood, rack + new Vector3(0f, 0.44f, 0f));
            var gems = new[] { new Color(0.9f, 0.2f, 0.25f), new Color(0.35f, 0.9f, 0.5f), new Color(0.6f, 0.45f, 1f) };
            for (int i = 0; i < 3; i++)
            {
                var hang = rack + new Vector3(-0.13f + i * 0.13f, 0.44f, 0f);
                MeshKit.Part(wares, "PendantChain", MeshKit.Box(new Vector3(0.006f, 0.16f, 0.006f)), Mat.Gold, hang + Vector3.down * 0.08f);
                MeshKit.Part(wares, "PendantSetting", MeshKit.Cylinder(0.03f, 0.03f, 0.012f, 10), Mat.Gold, hang + Vector3.down * 0.17f, new Vector3(90f, 0f, 0f));
                var gem = MeshKit.Part(wares, "PendantGem", MeshKit.Ball(0.018f, 6, 4), Mat.Glow, hang + new Vector3(0f, -0.17f, 0.008f));
                ArtLibrary.SetGlow(gem.GetComponent<Renderer>(), gems[i] * 1.4f);
            }
        }

        public enum Folk { Smith, Priest, Tailor, Driver, Sergeant, Runewright, Barkeep, Lutist, Fiddler, Drummer, Drinker }

        public static void Gargoyle(MeshKit.Batcher b, Vector3 floor, Quaternion facing)
        {
            Matrix4x4 T(Vector3 local, Vector3 euler, Vector3 scale) => Matrix4x4.TRS(floor + facing * local, facing * Quaternion.Euler(euler), scale);
            b.Add(MeshKit.Box(new Vector3(0.9f, 1.1f, 0.9f)), Mat.StoneWall, T(new Vector3(0f, 0.55f, 0f), Vector3.zero, Vector3.one));
            b.Add(MeshKit.Box(new Vector3(1f, 0.12f, 1f)), Mat.StoneWall, T(new Vector3(0f, 1.15f, 0f), Vector3.zero, Vector3.one));
            b.Add(MeshKit.Ball(0.38f, 8, 6), Mat.StoneWall, T(new Vector3(0f, 1.55f, 0f), new Vector3(20f, 0f, 0f), new Vector3(1f, 0.9f, 1.25f)));
            b.Add(MeshKit.Ball(0.2f, 8, 6), Mat.StoneWall, T(new Vector3(0f, 1.92f, 0.28f), Vector3.zero, new Vector3(1f, 0.9f, 1.15f)));
            foreach (float s in new[] { -1f, 1f })
            {
                b.Add(MeshKit.Lathe("gargHorn", new[] { new Vector2(0.05f, 0f), new Vector2(0f, 0.18f) }, 5), Mat.StoneWall, T(new Vector3(0.1f * s, 2.06f, 0.22f), new Vector3(-30f, 0f, -25f * s), Vector3.one));
                b.Add(MeshKit.Box(new Vector3(0.06f, 0.7f, 0.5f)), Mat.StoneWall, T(new Vector3(0.36f * s, 1.75f, -0.15f), new Vector3(-25f, 0f, 22f * s), Vector3.one));
                b.Add(MeshKit.Box(new Vector3(0.14f, 0.3f, 0.16f)), Mat.StoneWall, T(new Vector3(0.22f * s, 1.32f, 0.3f), new Vector3(15f, 0f, 0f), Vector3.one));
            }
        }

        public static void Candelabra(Transform parent, MeshKit.Batcher b, Vector3 floor, Color fire)
        {
            b.Add(MeshKit.Cylinder(0.25f, 0.18f, 0.12f, 8), Mat.Steel, Matrix4x4.Translate(floor));
            b.Add(MeshKit.Cylinder(0.04f, 0.035f, 1.9f, 6), Mat.Steel, Matrix4x4.Translate(floor + Vector3.up * 0.1f));
            b.Add(MeshKit.Cylinder(0.32f, 0.32f, 0.04f, 10), Mat.Steel, Matrix4x4.Translate(floor + Vector3.up * 1.95f));
            for (int i = 0; i < 5; i++)
            {
                var p = floor + Vector3.up * 2f + (i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward * 0.25f);
                b.Add(MeshKit.Cylinder(0.03f, 0.03f, 0.16f + (i == 0 ? 0.06f : 0f), 6), Mat.Bone, Matrix4x4.Translate(p));
                b.Add(MeshKit.Ball(0.025f, 5, 4), Mat.Flame, Matrix4x4.Translate(p + Vector3.up * (0.2f + (i == 0 ? 0.06f : 0f))));
            }
            var l = new GameObject("CandelabraLight").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = floor + Vector3.up * 2.3f;
            l.type = LightType.Point;
            l.color = fire;
            l.range = 5f;
            l.intensity = 1.4f;
            l.shadows = LightShadows.None;
        }

        public static void StainedGlass(Transform parent, MeshKit.Batcher b, Vector3 wallFace, Vector3 inward, float height, int seed)
        {
            var rot = Quaternion.LookRotation(inward);
            var right = rot * Vector3.right;
            var center = wallFace + inward * 0.05f + Vector3.up * height;
            b.AddBox(center - inward * 0.05f, new Vector3(1.5f, 3.4f, 0.12f), Mat.StoneWall, rot);
            b.AddBox(center + Vector3.up * 1.9f + right * -0.35f - inward * 0.05f, new Vector3(0.9f, 0.18f, 0.14f), Mat.StoneWall, rot * Quaternion.Euler(0f, 0f, 38f));
            b.AddBox(center + Vector3.up * 1.9f + right * 0.35f - inward * 0.05f, new Vector3(0.9f, 0.18f, 0.14f), Mat.StoneWall, rot * Quaternion.Euler(0f, 0f, -38f));
            var palette = new[] { new Color(0.75f, 0.12f, 0.12f), new Color(0.15f, 0.25f, 0.8f), new Color(0.85f, 0.65f, 0.15f), new Color(0.2f, 0.55f, 0.3f), new Color(0.5f, 0.2f, 0.65f) };
            var rng = new System.Random(seed);
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 2; x++)
                {
                    var pane = MeshKit.Part(parent, "Pane", MeshKit.Box(new Vector3(0.55f, 0.55f, 0.03f)), Mat.Glow,
                        center + right * (x - 0.5f) * 0.6f + Vector3.up * (-1.25f + y * 0.62f) + inward * 0.03f, rot.eulerAngles);
                    ArtLibrary.SetGlow(pane.GetComponent<Renderer>(), palette[rng.Next(palette.Length)] * 1.1f);
                }
            var top = MeshKit.Part(parent, "PaneTop", MeshKit.Box(new Vector3(0.5f, 0.5f, 0.03f)), Mat.Glow, center + Vector3.up * 1.7f + inward * 0.03f, (rot * Quaternion.Euler(0f, 0f, 45f)).eulerAngles);
            ArtLibrary.SetGlow(top.GetComponent<Renderer>(), palette[rng.Next(palette.Length)] * 1.1f);

            b.AddBox(center + inward * 0.05f, new Vector3(0.05f, 3.2f, 0.04f), Mat.Dark, rot);
            var l = new GameObject("GlassLight").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = center + inward * 1.6f;
            l.type = LightType.Point;
            l.color = palette[rng.Next(palette.Length)];
            l.range = 6f;
            l.intensity = 1.2f;
            l.shadows = LightShadows.None;
        }

        public static void Cobweb(Transform parent, Vector3 corner, Vector3 alongA, Vector3 alongB, float size)
        {
            var web = MeshKit.Pivot(parent, "Cobweb", Vector3.zero);
            parent = web;
            var strand = MeshKit.Box(new Vector3(0.008f, 0.008f, 1f));
            for (int i = 0; i <= 4; i++)
            {
                float t = i / 4f;
                var dir = (alongA * (1f - t) + alongB * t + Vector3.down * 0.6f).normalized;
                var s = MeshKit.Part(parent, "Web", strand, Mat.Smoke, corner + dir * size * 0.5f, Quaternion.LookRotation(dir).eulerAngles, new Vector3(1f, 1f, size));
                ArtLibrary.Tint(s.GetComponent<Renderer>(), new Color(0.75f, 0.75f, 0.72f, 0.45f));
            }
            for (int ring = 1; ring <= 3; ring++)
            {
                float r = size * ring / 3.5f;
                var a = corner + (alongA + Vector3.down * 0.6f).normalized * r;
                var c = corner + (alongB + Vector3.down * 0.6f).normalized * r;
                var mid = (a + c) / 2f;
                var s = MeshKit.Part(parent, "WebRing", strand, Mat.Smoke, mid, Quaternion.LookRotation(c - a).eulerAngles, new Vector3(1f, 1f, Vector3.Distance(a, c)));
                ArtLibrary.Tint(s.GetComponent<Renderer>(), new Color(0.75f, 0.75f, 0.72f, 0.4f));
            }
            MeshKit.MergeParts(web);
        }

        public static void WeaponRack(MeshKit.Batcher b, Vector3 floor, Quaternion facing)
        {
            Matrix4x4 T(Vector3 local, Vector3 euler) => Matrix4x4.TRS(floor + facing * local, facing * Quaternion.Euler(euler), Vector3.one);

            b.Add(MeshKit.Box(new Vector3(2.2f, 0.12f, 0.12f)), Mat.Wood, T(new Vector3(0f, 0.5f, 0f), Vector3.zero));
            b.Add(MeshKit.Box(new Vector3(2.2f, 0.12f, 0.12f)), Mat.Wood, T(new Vector3(0f, 1.5f, -0.1f), Vector3.zero));
            b.Add(MeshKit.Box(new Vector3(0.12f, 1.7f, 0.12f)), Mat.Wood, T(new Vector3(-1.05f, 0.85f, -0.05f), Vector3.zero));
            b.Add(MeshKit.Box(new Vector3(0.12f, 1.7f, 0.12f)), Mat.Wood, T(new Vector3(1.05f, 0.85f, -0.05f), Vector3.zero));
            for (int i = 0; i < 4; i++)
            {
                float x = -0.7f + i * 0.45f;
                b.Add(MeshKit.Box(new Vector3(0.06f, 1.2f, 0.014f)), Mat.Steel, T(new Vector3(x, 1.05f, 0.05f), new Vector3(-6f, 0f, 0f)));
                b.Add(MeshKit.Box(new Vector3(0.22f, 0.035f, 0.045f)), Mat.Gold, T(new Vector3(x, 0.42f, 0.03f), new Vector3(-6f, 0f, 0f)));
            }
            b.Add(MeshKit.Cylinder(0.025f, 0.025f, 2.4f, 6), Mat.Wood, T(new Vector3(0.95f, 0f, 0.15f), new Vector3(-4f, 0f, 0f)));
            b.Add(MeshKit.Lathe("spearTip", new[] { new Vector2(0.05f, 0f), new Vector2(0f, 0.25f) }, 4), Mat.Steel, T(new Vector3(0.95f, 2.4f, 0.32f), new Vector3(-4f, 0f, 0f)));
        }

        public static void Carriage(Transform parent, MeshKit.Batcher b, Vector3 floor, Quaternion facing)
        {
            Matrix4x4 T(Vector3 local, Vector3 euler) => Matrix4x4.TRS(floor + facing * local, facing * Quaternion.Euler(euler), Vector3.one);
            Matrix4x4 TQ(Vector3 local, Quaternion rot) => Matrix4x4.TRS(floor + facing * local, facing * rot, Vector3.one);

            var roof = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(90f, 0f, 0f);

            b.Add(MeshKit.Box(new Vector3(2.2f, 0.15f, 3.8f)), Mat.Wood, T(new Vector3(0f, 1f, 0f), Vector3.zero));
            b.Add(MeshKit.Box(new Vector3(0.1f, 0.6f, 3.8f)), Mat.Wood, T(new Vector3(1.05f, 1.35f, 0f), Vector3.zero));
            b.Add(MeshKit.Box(new Vector3(0.1f, 0.6f, 3.8f)), Mat.Wood, T(new Vector3(-1.05f, 1.35f, 0f), Vector3.zero));
            b.Add(MeshKit.Box(new Vector3(2.2f, 0.6f, 0.1f)), Mat.Wood, T(new Vector3(0f, 1.35f, 1.85f), Vector3.zero));
            b.Add(MeshKit.Box(new Vector3(2.3f, 0.08f, 3.9f)), Mat.Steel, T(new Vector3(0f, 1.66f, 0f), Vector3.zero));

            for (int i = 0; i < 4; i++)
            {
                float z = -1.6f + i * 1.07f;
                b.Add(MeshKit.Lathe("hoop", new[] { new Vector2(1.08f, 0f), new Vector2(1.12f, 0.06f), new Vector2(1.08f, 0.12f) }, 12, true, 180f),
                    Mat.Wood, TQ(new Vector3(0f, 1.66f, z), roof));
            }
            b.Add(MeshKit.Lathe("canvas", new[] { new Vector2(1.06f, -1.8f), new Vector2(1.06f, 1.8f) }, 12, true, 180f),
                Mat.Cloth, TQ(new Vector3(0f, 1.66f, 0f), roof));

            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float z = i < 2 ? 1.2f : -1.2f;
                var hub = new Vector3(1.2f * side, 0.62f, z);
                b.Add(MeshKit.Lathe("wheelRim", new[] { new Vector2(0.62f, -0.06f), new Vector2(0.62f, 0.06f), new Vector2(0.54f, 0.06f), new Vector2(0.54f, -0.06f), new Vector2(0.62f, -0.06f) }, 14),
                    Mat.Wood, T(hub, new Vector3(0f, 0f, 90f)));
                b.Add(MeshKit.Cylinder(0.1f, 0.1f, 0.22f, 8), Mat.Steel, T(hub - new Vector3(0.11f * side, 0f, 0f), new Vector3(0f, 0f, 90f * side)));
                for (int k = 0; k < 6; k++)
                {
                    b.Add(MeshKit.Box(new Vector3(0.05f, 1.1f, 0.05f)), Mat.Wood, T(hub, new Vector3(k * 30f, 0f, 0f)));
                }
            }

            b.Add(MeshKit.Box(new Vector3(0.08f, 0.08f, 2.6f)), Mat.Wood, T(new Vector3(0.5f, 1.05f, 3.1f), new Vector3(-6f, 0f, 0f)));
            b.Add(MeshKit.Box(new Vector3(0.08f, 0.08f, 2.6f)), Mat.Wood, T(new Vector3(-0.5f, 1.05f, 3.1f), new Vector3(-6f, 0f, 0f)));
            b.Add(MeshKit.Box(new Vector3(1.9f, 0.1f, 0.5f)), Mat.Wood, T(new Vector3(0f, 1.9f, 1.75f), Vector3.zero));

            b.Add(MeshKit.Box(new Vector3(1.2f, 0.1f, 0.4f)), Mat.Wood, T(new Vector3(0f, 0.45f, -2.1f), Vector3.zero));

            SkeletalHorse(b, floor + facing * new Vector3(0f, 0f, 4.3f), facing);

            for (int i = 0; i < 2; i++)
            {
                var hook = new GameObject("CarriageLantern").transform;
                hook.SetParent(parent, false);
                hook.position = floor + facing * new Vector3(i == 0 ? 1.15f : -1.15f, 2.3f, 1.8f);
                MeshKit.Part(hook, "Cage", MeshKit.Cylinder(0.09f, 0.08f, 0.22f, 6), Mat.Steel, Vector3.zero);
                AddFlame(hook, new Vector3(0f, 0.04f, 0f), 0.4f, new Color(1f, 0.7f, 0.35f), 4f, 7f, false);
            }
        }

        private static void SkeletalHorse(MeshKit.Batcher b, Vector3 floor, Quaternion facing)
        {
            Matrix4x4 T(Vector3 local, Vector3 euler, float s = 1f) => Matrix4x4.TRS(floor + facing * local, facing * Quaternion.Euler(euler), Vector3.one * s);

            b.Add(MeshKit.Box(new Vector3(0.08f, 0.08f, 1.7f)), Mat.Bone, T(new Vector3(0f, 1.55f, 0f), Vector3.zero));
            for (int i = 0; i < 5; i++)
            {
                b.Add(MeshKit.Lathe("horseRib", new[] { new Vector2(0.32f, 0f), new Vector2(0.34f, 0.03f), new Vector2(0.32f, 0.06f) }, 10, true, 220f),
                    Mat.Bone, Matrix4x4.TRS(floor + facing * new Vector3(0f, 1.55f, 0.45f - i * 0.18f),

                        facing * Quaternion.Euler(0f, 0f, -110f) * Quaternion.Euler(90f, 0f, 0f), Vector3.one));
            }
            b.Add(MeshKit.Box(new Vector3(0.45f, 0.2f, 0.3f)), Mat.Bone, T(new Vector3(0f, 1.5f, -0.85f), Vector3.zero));
            b.Add(MeshKit.Box(new Vector3(0.09f, 0.09f, 0.8f)), Mat.Bone, T(new Vector3(0f, 1.9f, 1.05f), new Vector3(-50f, 0f, 0f)));
            b.Add(MeshKit.Box(new Vector3(0.2f, 0.22f, 0.6f)), Mat.Bone, T(new Vector3(0f, 2.15f, 1.5f), new Vector3(25f, 0f, 0f)));
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? 0.2f : -0.2f;
                float z = i < 2 ? 0.65f : -0.75f;
                b.Add(MeshKit.Box(new Vector3(0.07f, 1.5f, 0.07f)), Mat.Bone, T(new Vector3(side, 0.75f, z), new Vector3(i < 2 ? 4f : -6f, 0f, 0f)));
                b.Add(MeshKit.Box(new Vector3(0.12f, 0.08f, 0.16f)), Mat.Bone, T(new Vector3(side, 0.04f, z + 0.03f), Vector3.zero));
            }

            b.Add(MeshKit.Lathe("collar", new[] { new Vector2(0.18f, 0f), new Vector2(0.22f, 0.05f), new Vector2(0.18f, 0.1f) }, 10), Mat.Leather,
                T(new Vector3(0f, 1.72f, 0.75f), new Vector3(40f, 0f, 0f)));
        }

        public static void BoardingCircle(Transform parent, Vector3 center, float radius)
        {
            var root = new GameObject("BoardingCircle").transform;
            root.SetParent(parent, false);
            root.position = center + Vector3.up * 0.03f;
            var ring = MeshKit.Part(root, "Ring", MeshKit.Lathe("boardRing", new[]
            {
                new Vector2(0.94f, 0f), new Vector2(1f, 0.015f), new Vector2(0.94f, 0.03f),
            }, 48, false), Mat.Glow, Vector3.zero, Vector3.zero, new Vector3(radius, 1f, radius));
            ArtLibrary.SetGlow(ring.GetComponent<Renderer>(), new Color(1f, 0.75f, 0.3f) * 1.6f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                var rune = MeshKit.Part(root, "Rune" + i, MeshKit.Box(new Vector3(0.12f, 0.02f, 0.35f)), Mat.Glow,
                    Quaternion.Euler(0f, a, 0f) * Vector3.forward * (radius * 0.82f), new Vector3(0f, a, 0f));
                ArtLibrary.SetGlow(rune.GetComponent<Renderer>(), new Color(1f, 0.75f, 0.3f) * 1.2f);
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = Vector3.up * 1.2f;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.75f, 0.35f);
            light.range = radius * 2.2f;
            light.intensity = 2f;
        }

        public static void Chandelier(Transform parent, MeshKit.Batcher b, Vector3 at, float chainLength, Color fire)
        {
            b.Add(MeshKit.Cylinder(0.03f, 0.03f, chainLength, 4), Mat.Steel, Matrix4x4.Translate(at));
            b.Add(MeshKit.Lathe("chandelierRing", new[] { new Vector2(1.1f, 0f), new Vector2(1.2f, 0.06f), new Vector2(1.1f, 0.12f) }, 16), Mat.Steel, Matrix4x4.Translate(at));
            var root = new GameObject("Chandelier").transform;
            root.SetParent(parent, false);
            root.position = at;
            for (int i = 0; i < 6; i++)
            {
                var p = Quaternion.Euler(0f, i * 60f, 0f) * new Vector3(0f, 0.12f, 1.15f);
                MeshKit.Part(root, "Candle" + i, MeshKit.Cylinder(0.04f, 0.04f, 0.18f, 6), Mat.Bone, p);
            }
            for (int i = 0; i < 6; i++)
            {
                var wick = MeshKit.Part(root, "Wick" + i, MeshKit.Ball(0.03f, 6, 4), Mat.Glow, Quaternion.Euler(0f, i * 60f, 0f) * new Vector3(0f, 0.33f, 1.15f));
                ArtLibrary.SetGlow(wick.GetComponent<Renderer>(), fire * 1.8f);
            }

            AddFlame(root, new Vector3(0f, 0.2f, 0f), 0.01f, fire, 9f, 16f, false);
        }

        public static void Banner(Transform parent, Vector3 at, Vector3 outward, Color color)
        {
            var root = new GameObject("Banner").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(at, Quaternion.LookRotation(outward));
            MeshKit.Part(root, "Rod", MeshKit.Cylinder(0.03f, 0.03f, 1.45f, 8), Mat.Wood, new Vector3(-0.725f, 0f, 0.1f), new Vector3(0f, 0f, -90f));
            foreach (float s in new[] { -1f, 1f })
            {
                MeshKit.Part(root, "Finial", MeshKit.Ball(0.05f, 8, 6), Mat.Gold, new Vector3(s * 0.74f, 0f, 0.1f));
                var tassel = MeshKit.Part(root, "Tassel", MeshKit.Cylinder(0.03f, 0.012f, 0.28f, 6), Mat.Cloth, new Vector3(s * 0.74f, -0.3f, 0.1f));
                ArtLibrary.Tint(tassel.GetComponent<Renderer>(), new Color(0.85f, 0.65f, 0.25f));
            }

            var hang = MeshKit.Pivot(root, "Hang", new Vector3(0f, 0f, 0.1f));
            var cloth = MeshKit.Part(hang, "Cloth", MeshKit.Box(new Vector3(1.2f, 2.3f, 0.03f)), Mat.Cloth, new Vector3(0f, -1.15f, 0f));
            ArtLibrary.Tint(cloth.GetComponent<Renderer>(), color);

            foreach (float s in new[] { -1f, 1f })
            {
                var tail = MeshKit.Part(hang, "Tail", MeshKit.Box(new Vector3(0.6f, 0.6f, 0.03f)), Mat.Cloth, new Vector3(s * 0.3f, -2.3f, 0f), new Vector3(0f, 0f, 45f));
                tail.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
                ArtLibrary.Tint(tail.GetComponent<Renderer>(), color * 0.95f);
            }
            var gold = new Color(0.9f, 0.7f, 0.3f);
            MeshKit.Part(hang, "TrimTop", MeshKit.Box(new Vector3(1.22f, 0.1f, 0.04f)), Mat.Gold, new Vector3(0f, -0.08f, 0f));
            foreach (float s in new[] { -1f, 1f })
                MeshKit.Part(hang, "TrimSide", MeshKit.Box(new Vector3(0.05f, 2.25f, 0.04f)), Mat.Gold, new Vector3(s * 0.585f, -1.15f, 0f));

            MeshKit.Part(hang, "EmblemSkull", MeshKit.Ball(0.16f, 10, 8), Mat.Gold, new Vector3(0f, -0.95f, 0.025f), default, new Vector3(1f, 1.05f, 0.35f));
            MeshKit.Part(hang, "EmblemJaw", MeshKit.Box(new Vector3(0.16f, 0.07f, 0.04f)), Mat.Gold, new Vector3(0f, -1.13f, 0.025f));
            foreach (float s in new[] { -1f, 1f })
            {
                MeshKit.Part(hang, "EmblemEye", MeshKit.Ball(0.04f, 6, 4), Mat.Dark, new Vector3(s * 0.06f, -0.93f, 0.06f), default, new Vector3(1f, 1f, 0.4f));
                MeshKit.Part(hang, "EmblemBone", MeshKit.Box(new Vector3(0.62f, 0.05f, 0.03f)), Mat.Gold, new Vector3(0f, -1.42f, 0.02f), new Vector3(0f, 0f, s * 32f));
            }
            hang.gameObject.AddComponent<BannerSway>();
        }

        public static void Candles(Transform parent, Vector3 floor, Color fire)
        {
            var root = new GameObject("Candles").transform;
            root.SetParent(parent, false);
            root.position = floor;
            var rng = new System.Random(Mathf.RoundToInt(floor.x * 31f + floor.z * 17f));
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.6f;
                float hgt = 0.14f + (float)rng.NextDouble() * 0.24f;

                MeshKit.Part(root, "Candle" + i, MeshKit.Cylinder(0.05f, 0.055f, hgt, 6), Mat.Bone, p);
                MeshKit.Part(root, "Drip" + i, MeshKit.Cylinder(0.08f, 0.09f, 0.015f, 6), Mat.Bone, p);
                var f = MeshKit.Part(root, "Wick" + i, MeshKit.Ball(0.025f, 6, 4), Mat.Glow, p + Vector3.up * (hgt + 0.03f));
                ArtLibrary.SetGlow(f.GetComponent<Renderer>(), fire * 1.6f);
            }
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = Vector3.up * 0.5f;
            light.type = LightType.Point;
            light.color = fire;
            light.range = 6f;
            light.intensity = 2.2f;
            root.gameObject.AddComponent<Torch>().Light = light;
            root.GetComponent<Torch>().BaseIntensity = 2.2f;
        }

        public static Torch WallTorch(Transform parent, Vector3 wallPoint, Vector3 outward, bool shadows, Color? fire = null)
        {
            var root = new GameObject("Torch").transform;
            root.SetParent(parent, false);
            root.position = wallPoint;
            root.rotation = Quaternion.LookRotation(outward);

            var iron = PropKit.DarkIron * 1.3f;
            PropKit.Put(root, "Plate", PropKit.Extrude("sconcePlate", new[]
            {
                new Vector2(0f, 0.21f), new Vector2(0.065f, 0.13f), new Vector2(0.075f, -0.09f), new Vector2(0f, -0.21f), new Vector2(-0.075f, -0.09f), new Vector2(-0.065f, 0.13f),
            }, 0.022f), Mat.Steel, iron, new Vector3(0f, 0f, 0.011f), new Vector3(0f, 90f, 0f));
            var stud = PropKit.Stud(0.014f, 0.012f);
            foreach (float y in new[] { 0.15f, -0.15f })
                PropKit.Put(root, "Nail", stud, Mat.Steel, iron * 1.3f, new Vector3(0f, y, 0.022f), new Vector3(90f, 0f, 0f));
            var curl = PropKit.Scroll(0.02f, 0.032f, 1.2f, 0.016f, 0.01f, false);
            var curlR = PropKit.Scroll(0.02f, 0.032f, 1.2f, 0.016f, 0.01f, true);
            PropKit.Put(root, "Crest", curl, Mat.Steel, iron, new Vector3(-0.004f, 0.19f, 0.012f), new Vector3(0f, 0f, 90f));
            PropKit.Put(root, "Crest", curlR, Mat.Steel, iron, new Vector3(0.004f, 0.19f, 0.012f), new Vector3(0f, 0f, 90f));

            var dir = Quaternion.Euler(-15f, 0f, 0f) * Vector3.up;
            var cup = new Vector3(0f, 0.11f, 0.3f);
            var collar = cup - dir * 0.07f;
            PropKit.Twist(root, "Arm", new Vector3(0f, -0.05f, 0.02f), collar, 0.026f, Mat.Steel, iron, 2.5f);
            PropKit.Put(root, "Brace", PropKit.Scroll(0.07f, 0.06f, 1.1f, 0.018f, 0.014f, false), Mat.Steel, iron * 0.95f, new Vector3(0.007f, -0.16f, 0.02f), new Vector3(0f, -90f, 0f));
            var tilt = Quaternion.FromToRotation(Vector3.up, dir);
            PropKit.Put(root, "Collar", ItemKit.Torus(0.03f, 0.009f, 10, 4), Mat.Steel, iron * 1.2f, collar, tilt.eulerAngles);
            PropKit.Put(root, "Ring", ItemKit.Torus(0.056f, 0.008f, 12, 4), Mat.Steel, iron * 1.2f, cup + dir * 0.03f, tilt.eulerAngles);
            for (int i = 0; i < 4; i++)
            {
                var spoke = tilt * (Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward);
                PropKit.Bar(root, "Prong", collar + spoke * 0.028f, cup + dir * 0.03f + spoke * 0.056f, 0.011f, Mat.Steel, iron);
                PropKit.Put(root, "Tip", PropKit.Stud(0.008f, 0.03f, 0.1f), Mat.Steel, iron, cup + dir * 0.035f + spoke * 0.058f, (tilt * Quaternion.FromToRotation(Vector3.up, (Vector3.up * 1.4f + Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward).normalized)).eulerAngles);
            }

            var shaftBase = cup - dir * 0.24f;
            PropKit.Put(root, "Shaft", MeshKit.Cylinder(0.019f, 0.027f, 0.42f, 7), Mat.Wood, PropKit.Grain(PropKit.DarkOak, 3), shaftBase, tilt.eulerAngles);
            var rag = new Color(0.17f, 0.13f, 0.1f);
            PropKit.Put(root, "Rag", PropKit.Rock(3, 0.18f), Mat.Cloth, rag, cup + dir * 0.15f, (tilt * Quaternion.Euler(0f, 30f, 0f)).eulerAngles, new Vector3(0.075f, 0.075f, 0.075f));
            PropKit.Put(root, "Rag", PropKit.Rock(7, 0.2f), Mat.Cloth, rag * 0.7f, cup + dir * 0.2f, (tilt * Quaternion.Euler(0f, 100f, 0f)).eulerAngles, new Vector3(0.07f, 0.06f, 0.07f));
            PropKit.Put(root, "Twine", ItemKit.Torus(0.031f, 0.006f, 10, 3), Mat.Cloth, rag * 1.6f, cup + dir * 0.11f, tilt.eulerAngles);

            var torch = Fire(root, cup + dir * 0.22f, 0.72f, fire ?? new Color(1f, 0.62f, 0.32f), 7f, 10f, shadows, 0);
            MeshKit.MergeParts(root);
            return torch;
        }

        public static Torch Brazier(Transform parent, Vector3 floor, Color fire, bool shadows)
        {
            var root = new GameObject("Brazier").transform;
            root.SetParent(parent, false);
            root.position = floor;

            const float bowlY = 0.9f, radius = 0.46f, depth = 0.3f;
            PropKit.Brazier(root, bowlY, radius, depth, 3, PropKit.DarkIron * 1.35f, Mat.Steel, 3);
            Color.RGBToHSV(fire, out float ch, out float cs, out _);
            var ember = Color.HSVToRGB(ch, Mathf.Max(cs, 0.9f), 1f);
            float rim = bowlY + depth;
            var bed = PropKit.Put(root, "Ash", PropKit.Puddle(radius * 0.9f, 5, 0.12f, 18), Mat.Rubble, new Color(0.11f, 0.1f, 0.1f), Vector3.up * (rim - 0.02f));
            bed.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PropKit.Glow(root, "Heart", PropKit.Puddle(radius * 0.46f, 8, 0.07f, 14), ember * 0.9f, Vector3.up * (rim + 0.035f));
            PropKit.Coals(root, Vector3.up * (rim + 0.03f), radius * 0.72f, 18, 7, ember, 2);
            PropKit.Coals(root, Vector3.up * (rim + 0.08f), radius * 0.36f, 7, 11, ember, 2);

            var brazier = Fire(root, new Vector3(0f, rim + 0.09f, 0f), 1.6f, fire, 12f, 14f, shadows, 4);
            MeshKit.MergeParts(root);
            return brazier;
        }

        public static Torch Fire(Transform root, Vector3 at, float size, Color color, float intensity, float range, bool shadows, int licks)
        {
            var flame = MeshKit.Pivot(root, "Flame", at);
            flame.localScale = Vector3.one * size;
            Color.RGBToHSV(color, out float fh, out float fs, out _);
            var hot = Color.HSVToRGB(fh, Mathf.Max(fs, 0.82f), 1f);
            var deep = Color.Lerp(hot, hot * hot, 0.55f);
            var flare = Color.Lerp(hot, deep, 0.45f);
            PropKit.Glow(flame, "Outer", PropKit.Tongue(0.36f, 0.076f, 0.06f, 0.48f, 11, 10, 0.08f), flare * 1.1f, Vector3.zero, new Vector3(0f, 20f, 0f));
            PropKit.Glow(flame, "Inner", PropKit.Tongue(0.27f, 0.05f, -0.08f, 0.5f, 10, 9, -0.06f), Color.Lerp(hot, Color.white, 0.3f) * 1.4f, new Vector3(0f, 0.005f, 0f), new Vector3(0f, 110f, 0f));
            PropKit.Glow(flame, "Core", PropKit.Tongue(0.11f, 0.042f, 0.02f, 0.85f, 8, 9), Color.Lerp(hot, Color.white, 0.45f) * 1.7f, Vector3.zero, new Vector3(0f, 65f, 0f));
            var lick = PropKit.Tongue(0.23f, 0.044f, 0.15f, 0.5f, 10, 8, 0.12f);
            for (int i = 0; i < 3; i++)
            {
                float yaw = i * 120f + 30f;
                var tongue = MeshKit.Pivot(flame, "Tongue" + i, Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.035f, 0f, 0f), new Vector3(0f, yaw, 0f));
                PropKit.Glow(tongue, "Lick", lick, deep * 1.1f, Vector3.zero, new Vector3(0f, 0f, 6f), new Vector3(0.85f + i * 0.1f, 0.8f + i * 0.15f, 0.85f));
            }
            var low = PropKit.Tongue(0.13f, 0.04f, 0.2f, 0.55f, 8, 7, -0.1f);
            for (int i = 0; i < licks; i++)
            {
                float yaw = i * 360f / licks + 75f;
                PropKit.Glow(flame, "Low", low, deep * 0.95f, Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.055f, -0.01f, 0f), new Vector3(0f, yaw, 8f), Vector3.one * (0.8f + (i % 3) * 0.15f));
            }
            return Kindle(root, flame, at, color, intensity, range, shadows);
        }

        private static Torch Kindle(Transform root, Transform flame, Vector3 at, Color color, float intensity, float range, bool shadows)
        {
            var lamp = new GameObject("Light").AddComponent<Light>();
            lamp.transform.SetParent(root, false);
            lamp.transform.localPosition = at + Vector3.up * 0.25f;
            lamp.type = LightType.Point;
            lamp.color = color;
            lamp.range = range;
            lamp.intensity = intensity;
            lamp.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            lamp.shadowNearPlane = 0.3f;
            var torch = root.gameObject.AddComponent<Torch>();
            torch.Light = lamp;
            torch.Flame = flame;
            torch.BaseIntensity = intensity;
            return torch;
        }

        public static Torch Bonfire(Transform parent, Vector3 floor, Color fire)
        {
            var root = new GameObject("Bonfire").transform;
            root.SetParent(parent, false);
            root.position = floor;
            MeshKit.Part(root, "Ash", MeshKit.Cylinder(1.05f, 1.1f, 0.04f, 14), Mat.Rubble, new Vector3(0f, 0.02f, 0f));
            ArtLibrary.Tint(root.Find("Ash").GetComponent<Renderer>(), new Color(0.32f, 0.3f, 0.29f));
            var bed = MeshKit.Part(root, "Embers", MeshKit.Cylinder(0.55f, 0.7f, 0.08f, 12), Mat.Glow, new Vector3(0f, 0.06f, 0f));
            Color.RGBToHSV(fire, out float ch, out float cs, out _);
            ArtLibrary.SetGlow(bed.GetComponent<Renderer>(), Color.HSVToRGB(ch, Mathf.Max(cs, 0.92f), 1f) * 0.5f);
            bed.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            for (int i = 0; i < 7; i++)
            {
                float yaw = i * (360f / 7f) + (i % 2) * 9f;
                var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var foot = dir * 0.72f;
                var top = Vector3.up * 1.05f + dir * 0.06f;
                var mid = (foot + top) * 0.5f;
                var rot = Quaternion.FromToRotation(Vector3.up, (top - foot).normalized) * Quaternion.Euler(0f, yaw, 0f);
                float len = Vector3.Distance(foot, top);
                MeshKit.Part(root, "Log" + i, MeshKit.Cylinder(0.09f, 0.07f + (i % 3) * 0.01f, len, 7), Mat.Wood, foot, rot.eulerAngles);
                MeshKit.Part(root, "Char" + i, MeshKit.Cylinder(0.078f, 0.07f, len * 0.35f, 7), Mat.Dark, Vector3.Lerp(foot, top, 0.65f), rot.eulerAngles);
            }

            for (int i = 0; i < 2; i++)
            {
                var p = new Vector3(i == 0 ? 0.12f : -0.1f, 0.13f, i == 0 ? 0.08f : -0.12f);
                float yaw = i * 70f + 20f;
                MeshKit.Part(root, "Lying" + i, MeshKit.Cylinder(0.1f, 0.1f, 1.2f, 8), Mat.Dark, p + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.6f, 0f, 0f), new Vector3(0f, yaw, 90f));
            }
            var torch = AddFlame(root, new Vector3(0f, 0.12f, 0f), 3.4f, fire, 15f, 18f, true);

            for (int i = 0; i < 3; i++)
            {
                var at = Quaternion.Euler(0f, i * 120f + 40f, 0f) * new Vector3(0f, 0.1f, 0.34f);
                AddFlame(root, at, 1.6f + i * 0.25f, fire, 0f, 1f, false, light: false);
            }
            foreach (Transform c in root)
                if (c.name == "Flame" && c != torch.Flame) c.gameObject.AddComponent<Art.FlameLick>();
            MeshKit.MergeParts(root);
            return torch;
        }

        public static Torch AddFlame(Transform root, Vector3 at, float size, Color color, float intensity, float range, bool shadows, bool light = true)
        {
            var flame = MeshKit.Pivot(root, "Flame", at);
            flame.localScale = Vector3.one * size;

            Color.RGBToHSV(color, out float fh, out float fs, out float fv);
            var hot = Color.HSVToRGB(fh, Mathf.Max(fs, 0.82f), 1f);
            var outer = MeshKit.Part(flame, "Outer", MeshKit.Lathe("flame", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.07f, 0.05f), new Vector2(0.08f, 0.12f), new Vector2(0.04f, 0.24f), new Vector2(0f, 0.32f),
            }, 6, false), Mat.Glow, Vector3.zero);

            ArtLibrary.SetGlow(outer.GetComponent<Renderer>(), hot * 1.25f);
            outer.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var inner = MeshKit.Part(flame, "Inner", MeshKit.Lathe("flameInner", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.04f, 0.04f), new Vector2(0.045f, 0.09f), new Vector2(0f, 0.18f),
            }, 6, false), Mat.Glow, new Vector3(0f, 0.01f, 0f));
            ArtLibrary.SetGlow(inner.GetComponent<Renderer>(), Color.Lerp(hot, Color.white, 0.35f) * 1.6f);
            inner.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            for (int i = 0; i < 3; i++)
            {
                var tongue = MeshKit.Pivot(flame, "Tongue" + i, Quaternion.Euler(0f, i * 120f + 30f, 0f) * new Vector3(0f, 0f, 0.035f), new Vector3(0f, i * 120f + 30f, 0f));
                var lick = MeshKit.Part(tongue, "Lick", MeshKit.Lathe("flame", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.07f, 0.05f), new Vector2(0.08f, 0.12f), new Vector2(0.04f, 0.24f), new Vector2(0f, 0.32f),
                }, 6, false), Mat.Glow, Vector3.zero, new Vector3(14f, 0f, 0f), new Vector3(0.45f, 0.75f, 0.45f));
                ArtLibrary.SetGlow(lick.GetComponent<Renderer>(), Color.Lerp(hot, hot * hot, 0.5f) * 1.2f);
                lick.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            return light ? Kindle(root, flame, at, color, intensity, range, shadows) : null;
        }
    }
}
