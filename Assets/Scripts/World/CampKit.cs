using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.World
{
    public static partial class CampKit
    {
        public static readonly Color Iron = new Color(0.3f, 0.29f, 0.3f), DarkIron = new Color(0.17f, 0.165f, 0.175f);
        private static readonly Color Oak = new Color(0.5f, 0.36f, 0.24f), DarkOak = new Color(0.34f, 0.23f, 0.15f);
        private static readonly Color Bronze = new Color(0.56f, 0.42f, 0.21f), DarkBronze = new Color(0.26f, 0.18f, 0.09f), WornBronze = new Color(0.82f, 0.66f, 0.36f);

        public delegate void Sink(Mesh mesh, string material, Color tint, Vector3 at, Quaternion rotation);

        // Every distinct material and tint is one more renderer, so the kit keeps to a few shared tints.
        public static Sink Into(MeshKit.Batcher d) => (mesh, material, tint, at, rotation) => d.Add(mesh, BatchKey(material, tint), Matrix4x4.TRS(at, rotation, Vector3.one));

        public static Sink IntoDecor(MeshKit.Batcher d) => (mesh, material, tint, at, rotation) => d.AddDecor(mesh, BatchKey(material, tint), Matrix4x4.TRS(at, rotation, Vector3.one));

        private static string BatchKey(string material, Color tint) =>
            tint == Color.white || tint == BatchTint(material) ? material : material + "#" + ColorUtility.ToHtmlStringRGB(tint);

        public static Sink Into(Transform parent, string name) => (mesh, material, tint, at, rotation) =>
            PropKit.Put(parent, name, mesh, material, tint, at, rotation.eulerAngles);

        // The baked Steel albedo is near white, so any part left untinted blows out under camp lamps.
        public static Color BatchTint(string material) => material == Mat.Steel ? Iron : Color.white;

        public readonly struct Row
        {
            public readonly Vector3 Centre;
            public readonly float HalfX, HalfZ;
            public Row(float y, float halfX, float halfZ, float x = 0f, float z = 0f) { Centre = new Vector3(x, y, z); HalfX = halfX; HalfZ = halfZ; }
        }

        // square 1 gives an ellipse, towards 0 a sharp box. The ends are open: every use seats them against another part or closes them with a cap.
        public static Mesh Loft(string key, Row[] rows, int sides = 20, int steps = 2, float square = 0.35f, bool lined = false)
        {
            int spans = rows.Length - 1;
            Vector3 At(float u, float v)
            {
                float f = Mathf.Clamp(v * spans, 0f, spans);
                int i = Mathf.Min((int)f, spans - 1);
                var a = rows[i]; var b = rows[i + 1];
                float t = f - i, angle = -u * Mathf.PI * 2f;
                float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                var p = Vector3.Lerp(a.Centre, b.Centre, t);
                p.x += Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), square) * Mathf.Lerp(a.HalfX, b.HalfX, t);
                p.z += Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), square) * Mathf.Lerp(a.HalfZ, b.HalfZ, t);
                return p;
            }
            return PropKit.Surface("camp" + key, At, sides, spans * steps, lined);
        }

        private static void Rod(Sink put, Vector3 a, Vector3 b, float thick, string material, Color tint)
        {
            var d = b - a;
            put(PropKit.Bevel(new Vector3(thick, d.magnitude + thick * 0.4f, thick), thick * 0.24f), material, tint, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d.normalized));
        }

        // For bars too thin or too high up to show Rod's bevelled edges: 12 triangles instead of 44.
        private static void Bar(Sink put, Vector3 a, Vector3 b, float thick, Color tint)
        {
            var d = b - a;
            put(MeshKit.Box(new Vector3(thick, d.magnitude + thick * 0.4f, thick)), Mat.Steel, tint, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d.normalized));
        }

        // at is the centre of the glass; the hanging ring sits 0.31 m above it at size 1.
        public static void Lantern(Sink put, Vector3 at, float size)
        {
            var upright = Quaternion.identity;
            string key = size.ToString("F2");
            put(MeshKit.Lathe("campLanternBase" + key, Scaled(size, (0f, -0.225f), (0.022f, -0.215f), (0.03f, -0.19f), (0.06f, -0.175f), (0.125f, -0.165f), (0.13f, -0.145f), (0.1f, -0.13f), (0f, -0.13f)), 12, false),
                Mat.Steel, DarkIron, at, upright);
            put(MeshKit.Lathe("campLanternRoof" + key, Scaled(size, (0f, 0.12f), (0.165f, 0.115f), (0.17f, 0.13f), (0.12f, 0.16f), (0.075f, 0.205f), (0.05f, 0.215f), (0.052f, 0.24f), (0.025f, 0.26f), (0f, 0.265f)), 12, false),
                Mat.Steel, DarkIron, at, upright);
            for (int i = 0; i < 6; i++)
            {
                var side = Quaternion.Euler(0f, i * 60f + 30f, 0f) * Vector3.forward;
                Bar(put, at + (side * 0.096f + Vector3.down * 0.14f) * size, at + (side * 0.122f + Vector3.up * 0.125f) * size, 0.014f * size, Iron);
            }
            put(ItemKit.Torus(0.112f * size, 0.007f * size, 12, 3), Mat.Steel, Iron, at, upright);
            put(ItemKit.Torus(0.026f * size, 0.007f * size, 8, 3), Mat.Steel, Iron, at + Vector3.up * 0.285f * size, Quaternion.Euler(90f, 0f, 0f));
        }

        public static Renderer LanternGlass(Transform lights, string name, Vector3 at, float size, Color glow)
        {
            var glass = MeshKit.Lathe("campLanternGlass" + size.ToString("F2"), Scaled(size, (0f, -0.13f), (0.08f, -0.13f), (0.099f, -0.02f), (0.103f, 0.05f), (0.096f, 0.12f), (0f, 0.12f)), 12, false);
            var r = MeshKit.Part(lights, name, glass, Mat.Glow, at).GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            ArtLibrary.SetGlow(r, glow);
            return r;
        }

        private static Vector2[] Scaled(float size, params (float r, float y)[] profile)
        {
            var o = new Vector2[profile.Length];
            for (int i = 0; i < o.Length; i++) o[i] = new Vector2(profile[i].r, profile[i].y) * size;
            return o;
        }

        // Returns where the lantern hangs. arm is a flat unit direction.
        public static Vector3 LampPost(Sink put, Vector3 foot, Vector3 arm)
        {
            var facing = Quaternion.LookRotation(arm);
            var side = Quaternion.LookRotation(Vector3.Cross(arm, Vector3.up), Vector3.up);
            put(PropKit.Bevel(new Vector3(0.46f, 0.16f, 0.46f), 0.03f), Mat.StoneWall, Color.white, foot + Vector3.up * 0.08f, facing);
            put(PropKit.Bevel(new Vector3(0.34f, 0.12f, 0.34f), 0.03f), Mat.StoneWall, Color.white, foot + Vector3.up * 0.22f, facing);
            put(MeshKit.Lathe("campLampShaft", new[]
            {
                new Vector2(0.125f, 0.27f), new Vector2(0.125f, 0.31f), new Vector2(0.085f, 0.36f), new Vector2(0.062f, 0.52f), new Vector2(0.078f, 0.55f), new Vector2(0.078f, 0.59f), new Vector2(0.05f, 0.63f),
                new Vector2(0.042f, 1.6f), new Vector2(0.06f, 1.63f), new Vector2(0.06f, 1.68f), new Vector2(0.041f, 1.71f), new Vector2(0.036f, 2.78f), new Vector2(0.058f, 2.81f), new Vector2(0.058f, 2.87f),
                new Vector2(0.03f, 2.91f), new Vector2(0.026f, 2.98f), new Vector2(0.045f, 3.03f), new Vector2(0.036f, 3.08f), new Vector2(0f, 3.2f),
            }, 12, false), Mat.Steel, DarkIron, foot, facing);

            const int bends = 5;
            var from = foot + Vector3.up * 2.72f;
            for (int i = 1; i <= bends; i++)
            {
                float a = i / (float)bends * Mathf.PI * 0.5f;
                var to = foot + Vector3.up * (2.72f + Mathf.Sin(a) * 0.3f) + arm * (1f - Mathf.Cos(a)) * 0.6f;
                Bar(put, from, to, 0.036f, DarkIron);
                from = to;
            }
            put(PropKit.Scroll(0.1f, 0.075f, 1.3f, 0.026f, 0.022f, true), Mat.Steel, DarkIron, foot + Vector3.up * 2.8f + arm * 0.05f - side * Vector3.forward * 0.011f, side * Quaternion.Euler(0f, 0f, 20f));
            var hang = foot + arm * 0.55f + Vector3.up * 2.62f;
            Bar(put, hang + Vector3.up * 0.3f, new Vector3(hang.x, foot.y + 3f, hang.z), 0.016f, Iron);
            Lantern(put, hang, 1f);
            return hang;
        }

        public static void Anvil(Transform root)
        {
            var visual = MeshKit.Pivot(root, "Visual", Vector3.zero);
            var put = Into(visual, "Part");
            var upright = Quaternion.identity;

            put(MeshKit.Lathe("campStump", new[]
            {
                new Vector2(0.37f, 0f), new Vector2(0.33f, 0.07f), new Vector2(0.3f, 0.2f), new Vector2(0.29f, 0.38f), new Vector2(0.295f, 0.48f), new Vector2(0.275f, 0.51f), new Vector2(0f, 0.51f),
            }, 18, false), Mat.Wood, DarkOak, Vector3.zero, upright);
            foreach (float y in new[] { 0.14f, 0.41f })
            {
                float r = y < 0.3f ? 0.322f : 0.3f;
                put(MeshKit.Lathe("campStumpBand" + y.ToString("F2"), new[] { new Vector2(r - 0.02f, -0.026f), new Vector2(r, -0.024f), new Vector2(r, 0.024f), new Vector2(r - 0.02f, 0.026f) }, 24, false), Mat.Steel, DarkIron, Vector3.up * y, upright);
                for (int i = 0; i < 6; i++)
                {
                    var n = Quaternion.Euler(0f, i * 60f + y * 100f, 0f) * Vector3.forward;
                    put(PropKit.Rivet(0.013f), Mat.Steel, Iron, Vector3.up * y + n * (r - 0.001f), Quaternion.FromToRotation(Vector3.up, n));
                }
            }

            put(Loft("AnvilBody", new[]
            {
                new Row(0.505f, 0.235f, 0.165f), new Row(0.545f, 0.23f, 0.16f), new Row(0.585f, 0.165f, 0.115f), new Row(0.635f, 0.125f, 0.082f), new Row(0.685f, 0.13f, 0.082f),
                new Row(0.735f, 0.19f, 0.1f, 0.02f), new Row(0.775f, 0.27f, 0.115f, 0.05f), new Row(0.815f, 0.3f, 0.12f, 0.07f),
            }, 28), Mat.Steel, DarkIron, Vector3.zero, upright);
            put(PropKit.Bevel(new Vector3(0.6f, 0.085f, 0.25f), 0.012f), Mat.Steel, Iron, new Vector3(0.1f, 0.85f, 0f), upright);
            put(PropKit.Bevel(new Vector3(0.1f, 0.06f, 0.21f), 0.01f), Mat.Steel, Iron, new Vector3(-0.235f, 0.835f, 0f), upright);
            put(Loft("AnvilHorn", new[]
            {
                new Row(0f, 0.052f, 0.1f), new Row(0.1f, 0.052f, 0.094f, 0.002f), new Row(0.2f, 0.044f, 0.076f, 0.008f), new Row(0.3f, 0.03f, 0.048f, 0.018f), new Row(0.37f, 0.014f, 0.02f, 0.028f), new Row(0.39f, 0.003f, 0.004f, 0.03f),
            }, 20, 2, 1f), Mat.Steel, Iron, new Vector3(-0.27f, 0.812f, 0f), Quaternion.Euler(0f, 0f, 90f));
            put(PropKit.Bevel(new Vector3(0.034f, 0.006f, 0.034f), 0.002f), Mat.Dark, new Color(0.03f, 0.03f, 0.03f), new Vector3(0.335f, 0.892f, 0.05f), upright);
            put(MeshKit.Cylinder(0.011f, 0.011f, 0.004f, 10), Mat.Dark, new Color(0.03f, 0.03f, 0.03f), new Vector3(0.335f, 0.892f, -0.055f), upright);

            var lie = Quaternion.Euler(0f, 24f, 0f);
            var head = new Vector3(0.12f, 0.935f, 0.02f);
            put(PropKit.Bevel(new Vector3(0.1f, 0.082f, 0.082f), 0.016f), Mat.Steel, Iron, head, lie);
            put(PropKit.Bevel(new Vector3(0.03f, 0.088f, 0.088f), 0.01f), Mat.Steel, Iron, head + lie * new Vector3(-0.06f, 0f, 0f), lie);
            put(Loft("HammerPeen", new[] { new Row(0f, 0.038f, 0.038f), new Row(0.05f, 0.016f, 0.036f), new Row(0.06f, 0.006f, 0.032f) }, 16), Mat.Steel, Iron, head + lie * new Vector3(0.048f, 0f, 0f), lie * Quaternion.Euler(0f, 0f, -90f));
            put(MeshKit.Lathe("campHammerHaft", new[]
            {
                new Vector2(0f, -0.055f), new Vector2(0.013f, -0.052f), new Vector2(0.014f, 0.05f), new Vector2(0.017f, 0.16f), new Vector2(0.014f, 0.24f), new Vector2(0.019f, 0.33f), new Vector2(0.016f, 0.36f), new Vector2(0f, 0.365f),
            }, 10, false), Mat.Wood, Oak, head, lie * Quaternion.Euler(97f, 0f, 0f));
            MeshKit.MergeParts(visual);

            var brazier = MeshKit.Pivot(root, "Brazier", new Vector3(1.05f, 0f, -0.15f));
            PropKit.Brazier(brazier, 0.5f, 0.29f, 0.17f, 3, Iron, Mat.Steel, 1);
            foreach (var r in brazier.GetComponentsInChildren<Renderer>()) ArtLibrary.Tint(r, Iron);
            CoalBed(Into(brazier, "Coal"), brazier, new Vector3(0f, 0.6f, 0f), new Vector2(0.23f, 0.23f), 22, 5);
            MeshKit.MergeParts(brazier);
        }

        // One tint for the coals and one for the embers, so a bed merges to two renderers whatever its size.
        private static void CoalBed(Sink put, Transform glows, Vector3 centre, Vector2 half, int count, int seed)
        {
            var rng = new System.Random(seed);
            var embers = MeshKit.Pivot(glows, "Embers", centre);
            float lump = Mathf.Min(half.x, half.y) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble());
                float size = lump * (0.8f + (float)rng.NextDouble() * 0.6f);
                var at = new Vector3(Mathf.Cos(a) * r * half.x, size * 0.3f * (1.4f - r), Mathf.Sin(a) * r * half.y);
                var turn = Quaternion.Euler((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, 0f);
                if (i % 3 == 1) PropKit.Glow(embers, "Ember", PropKit.Rock(i + seed), new Color(1f, 0.27f, 0.04f) * 0.65f, at, turn.eulerAngles, Vector3.one * size * 0.9f);
                else put(Lump(i + seed, size), Mat.Rubble, new Color(0.15f, 0.13f, 0.12f), centre + at, turn);
            }
            MeshKit.MergeParts(embers);
        }

        private static Mesh Lump(int variant, float size)
        {
            int step = Mathf.Clamp(Mathf.RoundToInt(size / 0.03f), 1, 12);
            float r = step * 0.015f;
            return PropKit.Bevel(new Vector3(r * 2f, r * (1.3f + variant % 3 * 0.2f), r * 1.6f), r * 0.55f);
        }

        private const float GongRadius = 1.15f;

        private static float GongDepth(float r)
        {
            float boss = r < 0.32f ? 0.1f * Mathf.SmoothStep(0f, 1f, 1f - r / 0.32f) : 0f;
            float ridge = 0.016f * Mathf.Exp(-Mathf.Pow((r - 0.4f) / 0.025f, 2f));
            float turned = r > 0.98f ? (r - 0.98f) * (r - 0.98f) * 3.4f : 0f;
            return boss + ridge - turned;
        }

        private static readonly Dictionary<string, Mesh> Sheets = new Dictionary<string, Mesh>();

        private static Mesh GongSheet(string key, float inner, float outer, int rings)
        {
            if (Sheets.TryGetValue(key, out var made) && made != null) return made;
            Vector3 At(float u, float v)
            {
                float a = -u * Mathf.PI * 2f, r = Mathf.Lerp(inner, outer, v);
                float x = Mathf.Cos(a) * r, y = Mathf.Sin(a) * r;
                float hammered = (Mathf.PerlinNoise(x * 9f + 30f, y * 9f + 30f) - 0.5f) * 0.024f;
                return new Vector3(x, y, GongDepth(r) + hammered);
            }
            var sheet = Object.Instantiate(PropKit.Surface(key, At, 64, rings, true));
            // The metal textures' long streaks read as planks on a disc this wide: shrink the UVs to one plain patch and let the hammering show.
            var uv = sheet.uv;
            for (int i = 0; i < uv.Length; i++) uv[i] = uv[i] * 0.02f + new Vector2(0.3f, 0.62f);
            sheet.uv = uv;
            Sheets[key] = sheet;
            return sheet;
        }

        public static void Gong(Transform hang)
        {
            var centre = new Vector3(0f, -1.6f, 0f);
            var upright = Quaternion.Euler(90f, 0f, 0f);
            var put = Into(hang, "Part");
            put(GongSheet("campGongFace", 0.3f, GongRadius, 20), Mat.Steel, Bronze, centre, Quaternion.identity);
            put(GongSheet("campGongBoss", 0.045f, 0.3f, 7), Mat.Steel, WornBronze, centre, Quaternion.identity);
            put(PropKit.Rivet(0.075f), Mat.Steel, WornBronze, centre + Vector3.forward * (GongDepth(0.06f) - 0.004f), upright);
            put(ItemKit.Torus(GongRadius, 0.042f, 48, 8), Mat.Steel, DarkBronze, centre + Vector3.forward * GongDepth(GongRadius), upright);
            put(ItemKit.Torus(0.88f, 0.013f, 48, 5), Mat.Steel, DarkBronze, centre + Vector3.forward * 0.004f, upright);
            put(ItemKit.Torus(0.66f, 0.013f, 48, 5), Mat.Steel, DarkBronze, centre + Vector3.forward * 0.004f, upright);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                put(PropKit.Rivet(0.036f), Mat.Steel, WornBronze, centre + new Vector3(Mathf.Cos(a) * 0.77f, Mathf.Sin(a) * 0.77f, 0f), upright);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var eye = centre + new Vector3(s * 0.64f, 0.955f, GongDepth(GongRadius));
                put(ItemKit.Torus(0.05f, 0.014f, 14, 6), Mat.Steel, Iron, eye + Vector3.up * 0.04f, Quaternion.Euler(0f, 0f, 90f));
                PropKit.Links(hang, "Part", new Vector3(s * 0.64f, 0.06f, 0f), eye + Vector3.up * 0.07f, 0.07f, Iron);
            }
            MeshKit.MergeParts(hang);
        }

        // The frame stands across the z axis with the disc hanging between its posts.
        public static void GongFrame(MeshKit.Batcher d, Vector3 at)
        {
            var put = Into(d);
            var upright = Quaternion.identity;
            foreach (float s in new[] { -1f, 1f })
            {
                var foot = at + Vector3.forward * s * 1.5f;
                put(PropKit.Bevel(new Vector3(1.3f, 0.18f, 0.3f), 0.035f), Mat.Wood, DarkOak, foot + Vector3.up * 0.09f, upright);
                put(Loft("GongPost", new[] { new Row(0.16f, 0.15f, 0.15f), new Row(1.2f, 0.125f, 0.125f), new Row(3.52f, 0.11f, 0.11f) }, 20, 1, 0.3f), Mat.Wood, Oak, foot, upright);
                foreach (float x in new[] { -1f, 1f })
                    Rod(put, foot + new Vector3(x * 0.52f, 0.16f, 0f), foot + new Vector3(x * 0.08f, 0.92f, 0f), 0.1f, Mat.Wood, DarkOak);
                foreach (float y in new[] { 0.98f, 3.36f })
                    put(PropKit.Bevel(new Vector3(0.29f, 0.07f, 0.29f), 0.015f), Mat.Steel, DarkIron, foot + Vector3.up * y, upright);
                Rod(put, foot + new Vector3(0f, 3.02f, -s * 0.08f), foot + new Vector3(0f, 3.5f, -s * 0.5f), 0.09f, Mat.Wood, DarkOak);
            }
            put(PropKit.Bevel(new Vector3(0.2f, 0.22f, 3.7f), 0.03f), Mat.Wood, Oak, at + Vector3.up * 3.63f, upright);
            var crown = new Row[9];
            for (int i = 0; i < crown.Length; i++)
            {
                float y = (i / 4f - 1f) * 2.1f;
                crown[i] = new Row(y, 0.17f, 0.075f, 0f, -0.05f * y * y);
            }
            put(Loft("GongCrown", crown, 20, 1, 0.3f), Mat.Wood, DarkOak, at + Vector3.up * 3.82f, Quaternion.Euler(90f, 0f, 0f));
            foreach (float s in new[] { -1f, 1f })
                put(PropKit.Bevel(new Vector3(0.37f, 0.18f, 0.09f), 0.02f), Mat.Steel, DarkIron, at + new Vector3(0f, 4.035f, s * 2.1f), Quaternion.Euler(-s * 12f, 0f, 0f));

            var hook = at + new Vector3(-0.16f, 1.95f, -1.5f);
            Rod(put, hook + new Vector3(0.05f, 0.02f, 0f), hook + new Vector3(-0.09f, 0.02f, 0f), 0.022f, Mat.Steel, DarkIron);
            put(MeshKit.Lathe("campMallet", new[]
            {
                new Vector2(0f, -0.95f), new Vector2(0.022f, -0.94f), new Vector2(0.018f, -0.6f), new Vector2(0.016f, 0.02f), new Vector2(0f, 0.02f),
            }, 10, false), Mat.Wood, Oak, hook + Vector3.left * 0.05f, upright);
            put(MeshKit.Lathe("campMalletHead", new[]
            {
                new Vector2(0f, -0.13f), new Vector2(0.075f, -0.125f), new Vector2(0.1f, -0.08f), new Vector2(0.105f, 0f), new Vector2(0.1f, 0.08f), new Vector2(0.075f, 0.125f), new Vector2(0f, 0.13f),
            }, 16, false), Mat.Leather, Hide, hook + new Vector3(-0.07f, -0.92f, 0f), Quaternion.Euler(90f, 0f, 0f));
            foreach (float z in new[] { -0.075f, 0.075f })
                put(ItemKit.Torus(0.1f, 0.009f, 18, 5), Mat.Leather, Rope, hook + new Vector3(-0.07f, -0.92f, z), Quaternion.Euler(90f, 0f, 0f));
        }
    }
}
