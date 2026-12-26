using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static readonly Color VoidGlow = new Color(0.62f, 0.32f, 1f), EmberGlow = new Color(1f, 0.45f, 0.14f);

        private static void VoidObelisk(Spot s)
        {
            string stone = Tinted(Mat.Voidstone, new Color(0.24f, 0.21f, 0.28f)), shard = Tinted(Mat.Obsidian, new Color(0.18f, 0.15f, 0.22f));
            for (int k = 0; k < 3; k++) s.Box(stone, 0f, 0.08f + k * 0.16f, 0.15f, 1.5f - k * 0.35f, 0.16f, 1.5f - k * 0.35f, 0f, k * 8f, 0f);
            var body = MeshKit.Lathe("obeliskBody", new[] { new Vector2(0.42f, 0f), new Vector2(0.36f, 2.4f), new Vector2(0.3f, 2.62f) }, 4);
            s.Put(body, shard, new Vector3(0f, 0.48f, 0.15f), new Vector3(0f, 45f, 0f), Vector3.one);
            for (int face = 0; face < 4; face++)
            {
                var dir = Quaternion.Euler(0f, face * 90f, 0f) * Vector3.forward;
                if (Vector3.Dot(dir, Vector3.back) > 0.9f) continue;
                for (int g = 0; g < 6; g++)
                {
                    float y = 0.75f + g * 0.34f, inset = Mathf.Lerp(0.3f, 0.26f, (y - 0.48f) / 2.4f);
                    var at = new Vector3(0f, y, 0.15f) + dir * (inset + 0.005f);
                    var glyph = s.Glow(MeshKit.Box(new Vector3(g % 2 == 0 ? 0.14f : 0.05f, g % 3 == 0 ? 0.05f : 0.18f, 0.012f)), VoidGlow * (0.7f + g * 0.06f), at.x, at.y, at.z);
                    glyph.transform.rotation = s.Q(0f, face * 90f, g % 2 == 0 ? 0f : 18f);
                }
            }
            var tip = new Vector3(0f, 3.4f, 0.15f);
            for (int i = 0; i < 4; i++)
            {
                var off = new Vector3(Mathf.Sin(i * 1.7f) * 0.22f, i * 0.32f, Mathf.Cos(i * 1.7f) * 0.18f);
                s.Put(MeshKit.Lathe("obeliskChip", new[] { new Vector2(0f, -0.12f), new Vector2(0.14f - i * 0.02f, 0f), new Vector2(0f, 0.2f) }, 4), shard, tip + off, new Vector3(s.R(-30f, 30f), s.R(0f, 90f), s.R(-30f, 30f)), Vector3.one);
            }
            s.Glow(MeshKit.Ball(0.12f, 8, 6), VoidGlow * 1.2f, tip.x, tip.y - 0.25f, tip.z, new Vector3(1f, 0.5f, 1f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                s.Put(MeshKit.Lathe("obeliskShardLow", new[] { new Vector2(0f, 0f), new Vector2(0.08f, 0.05f), new Vector2(0f, 0.45f) }, 5), shard, new Vector3(Mathf.Sin(a) * 0.95f, 0f, 0.15f + Mathf.Cos(a) * 0.95f), new Vector3(s.R(-25f, 25f), s.R(0f, 90f), s.R(-25f, 25f)), Vector3.one * s.R(0.7f, 1.4f));
            }
        }

        private static void HangingRunestones(Spot s)
        {
            string stone = Tinted(Mat.Voidstone, new Color(0.38f, 0.35f, 0.42f)), iron = Tinted(Mat.Steel, new Color(0.2f, 0.18f, 0.24f));
            const float k = 1.55f;
            float top = Mathf.Min(s.Ceiling, 6f);
            var slab = MeshKit.Lathe("runeSlab", new[] { new Vector2(0f, -0.35f), new Vector2(0.18f, -0.3f), new Vector2(0.22f, 0f), new Vector2(0.16f, 0.3f), new Vector2(0f, 0.36f) }, 6);
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3(-1.2f + i * 0.6f + s.R(-0.06f, 0.06f), 0f, 0.4f + (i % 2) * 0.45f);
                float y = 1.35f + Mathf.Abs(Mathf.Sin(i * 1.7f + 0.4f)) * 1.3f;
                float yaw = s.R(-35f, 35f);
                var rot = Quaternion.Euler(0f, yaw, s.R(-5f, 5f));
                var centre = new Vector3(at.x, y, at.z);
                s.Put(slab, stone, centre, rot, new Vector3(k, k, 0.5f));
                var crown = centre + rot * new Vector3(0f, 0.36f * k, 0f);
                s.Put(MeshKit.Box(new Vector3(0.3f, 0.07f, 0.16f)), iron, crown + rot * new Vector3(0f, -0.08f, 0f), rot, Vector3.one);
                var ring = crown + Vector3.up * 0.34f;
                foreach (float side in new[] { -1f, 1f })
                    Chain(s, iron, crown + rot * new Vector3(side * 0.13f, -0.04f, 0f), ring, 0f, 0.07f);
                s.Put(RingMesh(0.05f, 0.014f, 10), iron, ring + Vector3.up * 0.03f, rot * Quaternion.Euler(90f, 0f, 0f), Vector3.one);
                s.Line(iron, ring + Vector3.up * 0.08f, new Vector3(ring.x, top, ring.z), 0.022f, 6);
                var front = s.P(centre.x, centre.y, centre.z) + s.Face * (rot * Vector3.forward) * 0.108f;
                var face = s.Face * rot;
                int pattern = i % 4;
                for (int g = 0; g < 3; g++)
                {
                    var size = pattern switch
                    {
                        0 => g == 1 ? new Vector3(0.18f, 0.025f, 0.01f) : new Vector3(0.025f, 0.22f, 0.01f),
                        1 => new Vector3(0.025f, 0.14f, 0.01f),
                        2 => g == 0 ? new Vector3(0.025f, 0.3f, 0.01f) : new Vector3(0.12f, 0.025f, 0.01f),
                        _ => new Vector3(0.025f, 0.18f, 0.01f),
                    };
                    var off = pattern switch
                    {
                        0 => new Vector3((g - 1) * 0.07f, 0f, 0f),
                        1 => new Vector3((g - 1) * 0.05f, (g - 1) * 0.04f, 0f),
                        2 => g == 0 ? Vector3.zero : new Vector3(g == 1 ? 0.06f : -0.06f, g == 1 ? 0.08f : -0.08f, 0f),
                        _ => Vector3.zero,
                    };
                    float twist = pattern == 1 ? 30f : pattern == 3 ? (g - 1) * 60f : 0f;
                    Spot.GlowOn(s.Lights, MeshKit.Box(size), VoidGlow * 0.9f, front + face * (off * k), (face * Quaternion.Euler(0f, 0f, twist)).eulerAngles, new Vector3(k, k, 1f) * (pattern == 3 && g > 0 ? 0.9f : 1f));
                }
            }
        }

        private static void GraspingGrowth(Spot s)
        {
            string flesh = Tinted(Mat.Leather, new Color(0.24f, 0.16f, 0.26f)), pale = Tinted(Mat.Leather, new Color(0.55f, 0.45f, 0.52f)), stone = Tinted(Mat.Voidstone, new Color(0.3f, 0.27f, 0.34f));
            var c = new Vector3(0f, 0f, 0.3f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f * Mathf.Deg2Rad;
                s.Put(MeshKit.Box(new Vector3(0.36f, 0.12f, 0.24f)), stone, c + new Vector3(Mathf.Sin(a) * 0.68f, 0.04f, Mathf.Cos(a) * 0.55f), new Vector3(s.R(-25f, 25f), a * Mathf.Rad2Deg, s.R(-20f, 20f)), Vector3.one);
            }
            s.Glow(MeshKit.Ball(0.55f, 10, 4), VoidGlow * 0.6f, c.x, 0.03f, c.z, new Vector3(1.1f, 0.05f, 0.85f));
            s.Put(MeshKit.Ball(0.55f, 10, 4), Mat.Dark, c + Vector3.down * 0.02f, Vector3.zero, new Vector3(1.0f, 0.04f, 0.75f));
            var segment = MeshKit.Lathe("tentacleSeg", new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.88f, 1f), new Vector2(0f, 1f) }, 8, false);
            for (int t = 0; t < 5; t++)
            {
                float baseA = t * 72f * Mathf.Deg2Rad + 0.3f;
                var p = c + new Vector3(Mathf.Sin(baseA) * 0.35f, 0f, Mathf.Cos(baseA) * 0.25f);
                var dir = (Vector3.up + new Vector3(Mathf.Sin(baseA), 0f, Mathf.Cos(baseA)) * 0.25f).normalized;
                float radius = 0.13f - (t % 2) * 0.025f, len = 0.2f;
                int segs = 11 - (t % 3) * 2;
                var curl = Vector3.Cross(dir, Vector3.right).normalized;
                if (curl.sqrMagnitude < 0.1f) curl = Vector3.forward;
                for (int k = 0; k < segs; k++)
                {
                    var rot = Quaternion.FromToRotation(Vector3.up, dir);
                    s.Put(segment, flesh, p, rot, new Vector3(radius, len, radius));
                    if (k % 2 == 1)
                        foreach (float side in new[] { -1f, 1f })
                        {
                            var sucker = p + dir * len * 0.5f + rot * new Vector3(side * radius * 0.6f, 0f, radius * 0.75f);
                            s.Put(MeshKit.Ball(0.5f, 6, 4), pale, sucker, Vector3.zero, Vector3.one * radius * 0.45f);
                        }
                    p += dir * len;
                    radius *= 0.86f;
                    len *= 0.97f;
                    dir = Quaternion.AngleAxis((14f + t * 3f) * (t % 2 == 0 ? 1f : -1f), curl) * dir;
                }
                s.Put(MeshKit.Lathe("tentacleTip", new[] { new Vector2(1f, 0f), new Vector2(0f, 2.5f) }, 6), flesh, p, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one * radius);
            }
            for (int i = 0; i < 6; i++)
            {
                var m = c + new Vector3(s.R(-0.5f, 0.5f), 0.02f, s.R(-0.35f, 0.4f));
                s.Glow(MeshKit.Ball(0.025f, 5, 4), VoidGlow * 0.8f, m.x, m.y + s.R(0.1f, 0.9f), m.z);
            }
        }

        private static readonly Vector2[] CocoonProfile =
        {
            new Vector2(0f, 0f), new Vector2(0.12f, 0.06f), new Vector2(0.24f, 0.25f), new Vector2(0.3f, 0.55f), new Vector2(0.31f, 0.9f), new Vector2(0.28f, 1.18f),
            new Vector2(0.31f, 1.33f), new Vector2(0.25f, 1.5f), new Vector2(0.17f, 1.58f), new Vector2(0.19f, 1.7f), new Vector2(0.15f, 1.85f), new Vector2(0.06f, 1.95f), new Vector2(0f, 1.97f),
        };

        private static float CocoonRadius(float y)
        {
            for (int i = 1; i < CocoonProfile.Length; i++)
                if (y <= CocoonProfile[i].y)
                    return Mathf.Lerp(CocoonProfile[i - 1].x, CocoonProfile[i].x, Mathf.InverseLerp(CocoonProfile[i - 1].y, CocoonProfile[i].y, y));
            return 0f;
        }

        private static void Strand(Spot s, string mat, Vector3 a, Vector3 b, float from, float to)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.001f) return;
            s.PutLoose(MeshKit.Cylinder(from, to, len, 5), mat, a, Quaternion.FromToRotation(Vector3.up, d / len), Vector3.one);
        }

        private static void VoidCocoons(Spot s)
        {
            string silk = Tinted(Mat.Cloth, new Color(0.72f, 0.68f, 0.74f)), dark = Tinted(Mat.Cloth, new Color(0.4f, 0.35f, 0.43f));
            var cocoon = MeshKit.Lathe("voidCocoonBody", CocoonProfile, 14, false);
            var wrap = MeshKit.Lathe("cocoonWrap", new[] { new Vector2(1f, -0.05f), new Vector2(1.06f, 0f), new Vector2(1f, 0.05f) }, 14, false);
            var web = MeshKit.Lathe("cocoonWeb", new[] { new Vector2(0.03f, 0f), new Vector2(0.1f, 0.3f), new Vector2(0.28f, 0.52f), new Vector2(0.5f, 0.6f) }, 10, false);
            float top = Mathf.Min(s.Ceiling, 5.5f);
            var hung = new[] { (at: new Vector3(-0.55f, 0.85f, 0.25f), scale: 1f, yaw: 20f), (at: new Vector3(0.62f, 1.2f, 0.45f), scale: 0.86f, yaw: -35f) };
            foreach (var (at, scale, yaw) in hung)
            {
                var shape = new Vector3(scale, scale, scale * 0.85f);
                var turn = Quaternion.Euler(s.R(-4f, 4f), yaw, s.R(-5f, 5f));
                s.Put(cocoon, silk, at, turn, shape);
                for (int w = 0; w < 9; w++)
                {
                    float y = 0.14f + w * 0.2f;
                    float r = CocoonRadius(y) * 1.01f;
                    s.Put(wrap, dark, at + turn * new Vector3(0f, y * scale, 0f), turn * Quaternion.Euler(s.R(-16f, 16f), 0f, s.R(-16f, 16f)), new Vector3(r * scale, scale, r * scale * 0.85f));
                }
                var front = turn * Vector3.forward;
                var seam = at + turn * new Vector3(0f, 0.95f * scale, CocoonRadius(0.95f) * scale * 0.83f);
                Spot.GlowOn(s.Lights, MeshKit.Ball(0.5f, 10, 8), VoidGlow * 0.75f, s.P(seam.x, seam.y, seam.z), (s.Face * turn).eulerAngles, new Vector3(0.07f, 0.72f * scale, 0.04f));
                var crown = at + Vector3.up * 1.95f * scale;
                var anchor = new Vector3(at.x + s.R(-0.25f, 0.25f), top, at.z + s.R(-0.15f, 0.1f));
                Strand(s, silk, crown + Vector3.down * 0.05f, anchor + Vector3.down * 0.5f, 0.06f * scale, 0.035f);
                s.PutLoose(web, silk, anchor + Vector3.down * 0.6f, Quaternion.identity, Vector3.one);
                Strand(s, silk, at + Vector3.up * 1.45f * scale, new Vector3(at.x * 0.5f - 0.2f, at.y + 1.6f, -0.85f), 0.035f, 0.015f);
                Strand(s, silk, at + Vector3.up * 0.7f * scale, new Vector3(at.x * 0.7f + 0.25f, at.y + 0.5f, -0.85f), 0.03f, 0.012f);
                Strand(s, silk, at + Vector3.up * 0.04f, new Vector3(at.x + 0.35f, 0.01f, at.z + 0.55f), 0.03f, 0.01f);
                Strand(s, silk, at + Vector3.up * 0.1f, at + front * 0.4f + new Vector3(-0.3f, -at.y + 0.01f, 0f), 0.025f, 0.01f);
            }
            var hand = hung[0].at + Quaternion.Euler(0f, hung[0].yaw, 0f) * new Vector3(0.27f, 1.05f, 0.12f);
            s.Bone(hand, hand + new Vector3(0.16f, -0.12f, 0.08f), 0.7f);
            for (int f = 0; f < 3; f++)
                s.Bone(hand + new Vector3(0.16f, -0.12f, 0.08f), hand + new Vector3(0.24f + f * 0.01f, -0.2f - f * 0.02f, 0.06f + f * 0.035f), 0.3f);
            var torn = new Vector3(0.1f, 0f, 1.05f);
            s.Put(cocoon, silk, torn + new Vector3(-0.75f, 0.22f, 0f), Quaternion.Euler(0f, 25f, -84f), new Vector3(0.9f, 0.55f, 0.62f));
            for (int k = 0; k < 7; k++)
                s.Box(silk, torn.x + 0.25f + s.R(-0.15f, 0.2f), 0.18f + s.R(0f, 0.2f), torn.z + s.R(-0.2f, 0.2f), 0.18f, 0.26f, 0.012f, s.R(-40f, 40f), s.R(0f, 180f), s.R(-40f, 40f));
            s.SkullAt(torn + new Vector3(0.45f, 0.08f, 0.12f), 140f, 0.8f, 15f);
            s.Put(MeshKit.Ball(0.18f, 8, 6), Tinted(Mat.Water, new Color(0.45f, 0.25f, 0.6f)), torn + new Vector3(0.75f, 0.01f, 0.15f), Vector3.zero, new Vector3(1.8f, 0.04f, 1.3f));
        }

        private static void HollowGate(Spot s)
        {
            string stone = Tinted(Mat.Voidstone, new Color(0.42f, 0.4f, 0.46f)), dark = Tinted(Mat.Voidstone, new Color(0.25f, 0.23f, 0.28f));
            var c = new Vector3(0f, 0f, 0.35f);
            const float span = 0.95f, rise = 2.3f;
            for (int k = 0; k < 4; k++)
            {
                s.Box(stone, c.x - span - 0.2f, 0.3f + k * 0.55f, c.z, 0.42f, 0.53f, 0.5f, 0f, k * 3f - 3f, 0f);
                if (k < 3) s.Box(stone, c.x + span + 0.2f, 0.3f + k * 0.55f, c.z, 0.42f, 0.53f, 0.5f, 0f, 2f - k * 2f, 0f);
            }
            for (int i = 0; i <= 8; i++)
            {
                if (i >= 6) continue;
                float a = Mathf.Lerp(180f, 0f, i / 8f) * Mathf.Deg2Rad;
                var p = new Vector3(c.x + Mathf.Cos(a) * (span + 0.2f), rise + Mathf.Sin(a) * 0.9f, c.z);
                s.Box(i % 2 == 0 ? stone : dark, p.x, p.y, p.z, 0.4f, 0.34f, 0.5f, 0f, 0f, a * Mathf.Rad2Deg - 90f);
            }
            for (int i = 0; i < 5; i++)
                s.Box(stone, c.x + span + s.R(-0.2f, 0.6f), 0.12f, c.z + s.R(0.3f, 0.9f), s.R(0.25f, 0.42f), s.R(0.18f, 0.3f), s.R(0.25f, 0.4f), s.R(-15f, 15f), s.R(0f, 90f), s.R(-15f, 15f));
            const float midY = 1.55f, rx = span * 0.9f, ry = 1.44f;
            s.Glow(MeshKit.Ball(1f, 16, 10), new Color(0.08f, 0.03f, 0.16f) * 0.5f, c.x, midY, c.z, new Vector3(span * 0.95f, 1.5f, 0.03f));
            var rimStone = MeshKit.Box(new Vector3(0.17f, 0.035f, 0.045f));
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f * Mathf.PI * 2f;
                float tangent = Mathf.Atan2(Mathf.Cos(a) * ry, -Mathf.Sin(a) * rx) * Mathf.Rad2Deg;
                var g = s.Glow(rimStone, VoidGlow * (i % 3 == 0 ? 1f : 0.62f), c.x + Mathf.Cos(a) * rx, midY + Mathf.Sin(a) * ry, c.z);
                g.transform.rotation = s.Q(0f, 0f, tangent);
            }
            for (int arm = 0; arm < 3; arm++)
                for (int k = 0; k < 8; k++)
                {
                    float t = k / 8f;
                    float a = arm * Mathf.PI * 2f / 3f + t * 4.4f, reach = 0.92f - t * 0.8f;
                    var g = s.Glow(MeshKit.Box(new Vector3(0.13f * (1f - t * 0.55f), 0.028f, 0.045f)), VoidGlow * (0.7f - t * 0.3f), c.x + Mathf.Cos(a) * rx * reach, midY + Mathf.Sin(a) * ry * reach, c.z);
                    g.transform.rotation = s.Q(0f, 0f, a * Mathf.Rad2Deg + 115f);
                }
            s.Glow(MeshKit.Ball(0.07f, 8, 6), VoidGlow * 0.9f, c.x, midY, c.z, new Vector3(1f, 1f, 0.6f));
            s.Box(dark, c.x, 0.04f, c.z, span * 2f + 0.6f, 0.08f, 0.7f);
        }

        private static void CrystallisedDelver(Spot s)
        {
            string stone = Tinted(Mat.Marble, new Color(0.46f, 0.44f, 0.5f)), leather = Tinted(Mat.Leather, new Color(0.3f, 0.28f, 0.33f));
            var hip = new Vector3(-0.1f, 0.2f, 0.45f);
            s.Put(MeshKit.Ball(0.22f, 10, 6), stone, hip, new Vector3(0f, 0f, 90f), new Vector3(0.8f, 1.2f, 0.7f));
            var chest = hip + new Vector3(0.48f, 0.04f, 0.05f);
            s.Put(MeshKit.Ball(0.26f, 10, 6), stone, chest, new Vector3(0f, 0f, 90f), new Vector3(0.75f, 1.25f, 0.8f));
            s.Put(MeshKit.Ball(0.13f, 10, 8), stone, chest + new Vector3(0.38f, 0.05f, 0.08f), new Vector3(0f, 20f, 0f), Vector3.one);
            s.Rod(stone, chest + new Vector3(0.1f, 0.05f, 0.22f), chest + new Vector3(0.55f, 0.02f, 0.62f), 0.065f);
            s.Rod(stone, chest + new Vector3(0.55f, 0.02f, 0.62f), chest + new Vector3(0.95f, 0.02f, 0.68f), 0.055f);
            for (int f = 0; f < 4; f++) s.Rod(stone, chest + new Vector3(0.95f, 0.02f, 0.68f), chest + new Vector3(1.08f, 0.02f, 0.62f + f * 0.04f), 0.014f, 4);
            s.Rod(stone, chest + new Vector3(0.05f, 0.02f, -0.2f), chest + new Vector3(0.25f, 0.02f, -0.5f), 0.06f);
            foreach (float side in new[] { -0.1f, 0.1f })
            {
                s.Rod(stone, hip + new Vector3(-0.1f, 0f, side), hip + new Vector3(-0.55f, -0.08f, side * 2.2f), 0.08f);
                s.Rod(stone, hip + new Vector3(-0.55f, -0.08f, side * 2.2f), hip + new Vector3(-0.95f, -0.12f, side * 2.6f), 0.065f);
            }
            s.Box(leather, chest.x - 0.05f, chest.y + 0.24f, chest.z, 0.42f, 0.18f, 0.3f, 0f, 0f, 5f);
            var lamp = chest + new Vector3(1.25f, -0.1f, 0.4f);
            s.Box(Tinted(Mat.Steel, Hue.Iron), lamp.x, lamp.y + 0.11f, lamp.z, 0.12f, 0.02f, 0.12f, 0f, 0f, 70f);
            s.Put(MeshKit.Ball(0.06f, 8, 6), Tinted(Mat.Water, new Color(0.5f, 0.45f, 0.55f)), lamp, Vector3.zero, Vector3.one);
            var crystal = MeshKit.Lathe("delverCrystal", new[] { new Vector2(0f, 0f), new Vector2(0.09f, 0.1f), new Vector2(0.08f, 0.55f), new Vector2(0f, 0.75f) }, 6);
            for (int i = 0; i < 9; i++)
            {
                var root = Vector3.Lerp(hip, chest, s.R(0f, 1.1f)) + new Vector3(0f, 0.18f, s.R(-0.12f, 0.12f));
                float k = s.R(0.6f, 1.6f);
                var g = s.Glow(crystal, VoidGlow * s.R(0.55f, 0.9f), root.x, root.y, root.z, Vector3.one * k);
                g.transform.rotation = s.Q(s.R(-35f, 35f), s.R(0f, 360f), s.R(-35f, 35f));
            }
            for (int i = 0; i < 4; i++)
            {
                var root = new Vector3(s.R(-1.1f, 1.4f), 0f, s.R(0.1f, 1f));
                var g = s.Glow(crystal, VoidGlow * 0.6f, root.x, root.y, root.z, Vector3.one * s.R(0.4f, 0.8f));
                g.transform.rotation = s.Q(s.R(-30f, 30f), s.R(0f, 360f), s.R(-30f, 30f));
            }
        }

        private static void ChainedCauldron(Spot s)
        {
            string iron = Tinted(Mat.Steel, new Color(0.2f, 0.18f, 0.17f)), basalt = Tinted(Mat.Basalt, new Color(0.3f, 0.26f, 0.24f));
            var c = new Vector3(0f, 0f, 0.35f);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 60f) * Mathf.Deg2Rad;
                s.Rod(iron, c + new Vector3(Mathf.Sin(a) * 0.95f, 0f, Mathf.Cos(a) * 0.8f), c + Vector3.up * 2.4f, 0.04f);
            }
            s.Put(MeshKit.Ball(0.07f, 8, 6), iron, c + Vector3.up * 2.42f, Vector3.zero, Vector3.one);
            for (int k = 0; k < 9; k++)
            {
                float y = 2.35f - k * 0.1f;
                s.Box(iron, c.x, y, c.z, 0.05f, 0.1f, 0.018f, 0f, k % 2 == 0 ? 0f : 90f, 0f);
            }
            var pot = MeshKit.Lathe("hellCauldron", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.25f, 0.02f), new Vector2(0.45f, 0.15f), new Vector2(0.55f, 0.38f), new Vector2(0.52f, 0.6f), new Vector2(0.46f, 0.68f), new Vector2(0.52f, 0.72f), new Vector2(0.44f, 0.72f), new Vector2(0.4f, 0.6f), new Vector2(0f, 0.55f),
            }, 16);
            var potAt = c + Vector3.up * 0.65f;
            s.Put(pot, iron, potAt, Vector3.zero, Vector3.one);
            foreach (float side in new[] { -1f, 1f })
                s.Rod(iron, potAt + new Vector3(side * 0.5f, 0.68f, 0f), c + Vector3.up * 1.45f, 0.012f, 4);
            s.Glow(MeshKit.Cylinder(0.43f, 0.43f, 0.02f, 16), EmberGlow * 0.9f, potAt.x, potAt.y + 0.6f, potAt.z);
            for (int i = 0; i < 5; i++)
                s.Glow(MeshKit.Ball(0.05f, 6, 4), EmberGlow * 1.3f, potAt.x + s.R(-0.3f, 0.3f), potAt.y + 0.62f, potAt.z + s.R(-0.3f, 0.3f), new Vector3(1f, 0.5f, 1f));
            s.Bone(potAt + new Vector3(0.15f, 0.55f, 0.1f), potAt + new Vector3(0.35f, 0.95f, 0.22f), 0.9f);
            s.SkullAt(potAt + new Vector3(-0.2f, 0.66f, -0.05f), 30f, 0.9f, -25f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                s.Put(MeshKit.Ball(0.13f, 6, 4), basalt, c + new Vector3(Mathf.Sin(a) * 0.4f, 0.06f, Mathf.Cos(a) * 0.4f), new Vector3(s.R(0f, 40f), s.R(0f, 360f), 0f), new Vector3(1.2f, 0.7f, 1f));
            }
            for (int i = 0; i < 6; i++)
                s.Glow(MeshKit.Ball(0.06f, 6, 4), EmberGlow * 1.5f, c.x + s.R(-0.25f, 0.25f), 0.08f, c.z + s.R(-0.25f, 0.25f), new Vector3(1f, 0.6f, 1f));
            s.Fire(c + Vector3.up * 0.08f, 1.5f, EmberGlow, 1.3f, 5f);
            foreach (float side in new[] { -1f, 1f })
                s.Fire(c + new Vector3(side * 0.17f, 0.06f, side * 0.08f), 0.9f, EmberGlow);
        }

        private static void IronMaiden(Spot s)
        {
            string iron = Tinted(Mat.Steel, new Color(0.3f, 0.27f, 0.26f)), rust = Tinted(Mat.Steel, Hue.Rust * 0.8f), spike = Tinted(Mat.Steel, new Color(0.58f, 0.56f, 0.56f));
            var body = MeshKit.Lathe("maidenBody", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.32f, 0f), new Vector2(0.36f, 0.4f), new Vector2(0.38f, 1.0f), new Vector2(0.4f, 1.35f), new Vector2(0.34f, 1.55f), new Vector2(0.22f, 1.66f),
                new Vector2(0.23f, 1.82f), new Vector2(0.21f, 1.98f), new Vector2(0.14f, 2.06f), new Vector2(0f, 2.08f),
            }, 12, true, 180f);
            s.Put(body, iron, new Vector3(0f, 0.08f, -0.15f), new Vector3(0f, -90f, 0f), new Vector3(1f, 1f, 0.9f));
            s.Box(iron, 0f, 0.04f, -0.15f, 0.9f, 0.08f, 0.6f);
            var hinge = new Vector3(0.36f, 0f, -0.12f);
            var door = Quaternion.Euler(0f, -105f, 0f);
            s.Put(body, rust, hinge + door * new Vector3(-0.36f, 0.08f, 0f), door * Quaternion.Euler(0f, 90f, 0f), new Vector3(1f, 1f, 0.9f));
            var doorFace = hinge + door * new Vector3(-0.36f, 0f, 0f);
            var outward = door * Vector3.forward;
            var inward = -outward;
            for (int r = 0; r < 6; r++)
                for (int k = 0; k < 3; k++)
                {
                    var p = doorFace + door * new Vector3((k - 1) * 0.18f, 0.35f + r * 0.27f, 0f) + inward * 0.02f;
                    s.Put(MeshKit.Lathe("maidenSpike", new[] { new Vector2(0.025f, 0f), new Vector2(0f, 0.2f) }, 5), spike, p, Quaternion.FromToRotation(Vector3.up, inward), Vector3.one);
                }
            var faceAt = doorFace + door * new Vector3(0f, 1.85f, 0f) + outward * 0.18f;
            s.Put(MeshKit.Ball(0.17f, 10, 8), rust, faceAt, door, new Vector3(1f, 1.15f, 0.55f));
            foreach (float side in new[] { -1f, 1f })
                s.Put(MeshKit.Ball(0.03f, 6, 4), Mat.Dark, faceAt + door * new Vector3(side * 0.06f, 0.03f, 0.08f), Vector3.zero, new Vector3(1.3f, 0.6f, 1f));
            s.Put(MeshKit.Box(new Vector3(0.09f, 0.02f, 0.02f)), Mat.Dark, faceAt + door * new Vector3(0f, -0.08f, 0.09f), door, Vector3.one);
            for (int r = 0; r < 4; r++)
                for (int k = 0; k < 2; k++)
                    s.Put(MeshKit.Lathe("maidenSpike", new[] { new Vector2(0.025f, 0f), new Vector2(0f, 0.2f) }, 5), spike, new Vector3((k - 0.5f) * 0.3f, 0.45f + r * 0.38f, -0.38f), new Vector3(-90f, 0f, 0f), Vector3.one);
            foreach (float y in new[] { 0.5f, 1.4f })
                s.Put(MeshKit.Lathe("maidenBand" + y, new[] { new Vector2(0.39f, -0.03f), new Vector2(0.4f, 0.03f) }, 12, false, 180f), rust, new Vector3(0f, y + 0.08f, -0.15f), new Vector3(0f, -90f, 0f), new Vector3(1.02f, 1f, 0.92f));
            s.Box(Tinted(Mat.Cloth, new Color(0.3f, 0.03f, 0.03f)), 0f, 0.085f, 0.25f, 0.5f, 0.005f, 0.4f, 0f, 20f, 0f);
        }

        private static void SpikedRack(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.24f, 0.15f, 0.1f)), iron = Tinted(Mat.Steel, new Color(0.28f, 0.25f, 0.24f));
            foreach (float x in new[] { -1.05f, 1.05f })
                foreach (float z in new[] { -0.05f, 0.65f })
                    s.Box(wood, x, 0.4f, z, 0.12f, 0.8f, 0.12f);
            foreach (float z in new[] { -0.05f, 0.65f }) s.Box(wood, 0f, 0.72f, z, 2.3f, 0.12f, 0.12f);
            for (int i = 0; i < 8; i++) s.Box(wood, -0.85f + i * 0.24f, 0.75f, 0.3f, 0.14f, 0.05f, 0.64f);
            foreach (float x in new[] { -1.15f, 1.15f })
            {
                s.Put(MeshKit.Cylinder(0.1f, 0.1f, 0.85f, 10), wood, new Vector3(x, 0.85f, -0.13f), new Vector3(90f, 0f, 0f), Vector3.one);
                for (int k = 0; k < 4; k++) s.Box(wood, x, 0.85f, 0.75f, 0.05f, 0.5f, 0.05f, k * 45f, 0f, 0f);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 60f * Mathf.Deg2Rad;
                    s.Put(MeshKit.Lathe("rackSpike", new[] { new Vector2(0.02f, 0f), new Vector2(0f, 0.1f) }, 4), iron, new Vector3(x, 0.85f + Mathf.Sin(a) * 0.1f, 0.3f + Mathf.Cos(a) * 0.1f - 0.05f), Quaternion.FromToRotation(Vector3.up, new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a))), Vector3.one);
                }
            }
            string rope = Tinted(Mat.Cloth, new Color(0.5f, 0.42f, 0.3f));
            foreach (float z in new[] { 0.15f, 0.45f })
            {
                s.Rod(rope, new Vector3(-1.1f, 0.88f, z), new Vector3(-0.6f, 0.8f, z), 0.012f, 4);
                s.Rod(rope, new Vector3(1.1f, 0.88f, z), new Vector3(0.6f, 0.8f, z), 0.012f, 4);
                s.Put(MeshKit.Lathe("rackCuff", new[] { new Vector2(0.05f, -0.025f), new Vector2(0.065f, 0f), new Vector2(0.05f, 0.025f) }, 8, false), iron, new Vector3(-0.58f, 0.8f, z), new Vector3(0f, 0f, 90f), Vector3.one);
                s.Put(MeshKit.Lathe("rackCuff", new[] { new Vector2(0.05f, -0.025f), new Vector2(0.065f, 0f), new Vector2(0.05f, 0.025f) }, 8, false), iron, new Vector3(0.58f, 0.8f, z), new Vector3(0f, 0f, 90f), Vector3.one);
            }
            for (int r = 0; r < 3; r++)
                for (int k = 0; k < 6; k++)
                    s.Put(MeshKit.Lathe("rackSpike", new[] { new Vector2(0.02f, 0f), new Vector2(0f, 0.1f) }, 4), iron, new Vector3(-0.35f + k * 0.14f, 0.775f, 0.12f + r * 0.18f), Vector3.zero, Vector3.one);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 0.7f;
                var p = new Vector3(0.8f + Mathf.Cos(a) * 0.22f, 0.03f + (i / 7) * 0.05f, 1.05f + Mathf.Sin(a) * 0.16f);
                s.Put(MeshKit.Lathe("anchorLink", new[] { new Vector2(0.045f, -0.015f), new Vector2(0.065f, -0.015f), new Vector2(0.065f, 0.015f), new Vector2(0.045f, 0.015f) }, 8, false), iron, p, new Vector3(i % 2 == 0 ? 0f : 90f, a * Mathf.Rad2Deg, 0f), new Vector3(0.7f, 0.7f, 1f));
            }
            s.Box(Tinted(Mat.Cloth, new Color(0.3f, 0.03f, 0.03f)), 0f, 0.012f, 0.35f, 0.7f, 0.006f, 0.5f, 0f, 15f, 0f);
        }

        private static void BrimstoneBrazier(Spot s)
        {
            string iron = Tinted(Mat.Steel, new Color(0.18f, 0.15f, 0.14f)), basalt = Tinted(Mat.Basalt, new Color(0.26f, 0.22f, 0.2f)), bone = Tinted(Mat.Bone, new Color(0.62f, 0.55f, 0.45f));
            var c = new Vector3(0f, 0f, 0.3f);
            s.Put(MeshKit.Lathe("brimBase", new[] { new Vector2(0f, 0.25f), new Vector2(0.4f, 0.22f), new Vector2(0.5f, 0.1f), new Vector2(0.52f, 0f) }, 6), basalt, c, Vector3.zero, Vector3.one);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                var q = Quaternion.Euler(0f, a, 0f);
                for (int k = 0; k < 8; k++)
                {
                    float t0 = k / 8f, t1 = (k + 1) / 8f;
                    Vector3 Leg(float t) => c + q * new Vector3(0f, 0.25f + t * 1.0f, 0.3f - Mathf.Sin(t * Mathf.PI) * 0.18f + t * 0.1f);
                    s.Rod(iron, Leg(t0), Leg(t1), 0.035f, 5);
                }
                var curl = c + q * new Vector3(0f, 0.55f, 0.42f);
                for (int k = 0; k < 6; k++)
                {
                    float b0 = k * 0.9f, b1 = (k + 1) * 0.9f;
                    float r0 = 0.12f - k * 0.016f, r1 = 0.12f - (k + 1) * 0.016f;
                    s.Rod(iron, curl + q * new Vector3(0f, Mathf.Sin(b0) * r0, Mathf.Cos(b0) * r0), curl + q * new Vector3(0f, Mathf.Sin(b1) * r1, Mathf.Cos(b1) * r1), 0.014f, 4);
                }
                var horn = c + q * new Vector3(0f, 1.42f, 0.5f);
                for (int k = 0; k < 6; k++)
                {
                    float t0 = k / 6f, t1 = (k + 1) / 6f;
                    Vector3 Horn(float t) => horn + q * new Vector3(0f, t * 0.55f, t * 0.25f - t * t * 0.45f);
                    s.Rod(bone, Horn(t0), Horn(t1), 0.06f * (1f - t0 * 0.85f), 6);
                }
            }
            var bowl = MeshKit.Lathe("brimBowl", new[] { new Vector2(0f, 0f), new Vector2(0.3f, 0.02f), new Vector2(0.52f, 0.16f), new Vector2(0.58f, 0.3f), new Vector2(0.52f, 0.28f), new Vector2(0f, 0.2f) }, 10);
            s.Put(bowl, iron, c + Vector3.up * 1.22f, Vector3.zero, Vector3.one);
            for (int i = 0; i < 12; i++)
            {
                var p = c + new Vector3(s.R(-0.35f, 0.35f), 1.48f + s.R(0f, 0.08f), s.R(-0.35f, 0.35f));
                bool hot = i % 3 != 0;
                if (hot) s.Glow(MeshKit.Ball(0.08f, 6, 4), EmberGlow * s.R(1.1f, 1.6f), p.x, p.y, p.z, new Vector3(1f, 0.7f, 1f));
                else s.Put(MeshKit.Ball(0.09f, 6, 4), basalt, p, new Vector3(s.R(0f, 360f), 0f, 0f), new Vector3(1f, 0.7f, 1f));
            }
            var fire = new Color(1f, 0.5f, 0.15f);
            s.Fire(c + Vector3.up * 1.46f, 2.4f, fire, 1.6f, 7f);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 40f) * Mathf.Deg2Rad;
                s.Fire(c + new Vector3(Mathf.Sin(a) * 0.24f, 1.45f, Mathf.Cos(a) * 0.24f), 1.3f, fire);
            }
            s.SkullAt(c + new Vector3(0f, 1.42f, 0.58f), 0f, 1.3f, -8f);
            s.Glow(MeshKit.Ball(0.022f, 5, 4), EmberGlow * 2f, c.x - 0.04f, 1.42f, c.z + 0.66f);
            s.Glow(MeshKit.Ball(0.022f, 5, 4), EmberGlow * 2f, c.x + 0.04f, 1.42f, c.z + 0.66f);
            for (int i = 0; i < 5; i++)
                s.Put(MeshKit.Ball(0.07f, 6, 4), Tinted(Mat.Leather, new Color(0.85f, 0.72f, 0.2f)), c + new Vector3(s.R(-0.7f, 0.7f), 0.04f, s.R(0.4f, 0.9f)), new Vector3(s.R(0f, 360f), 0f, 0f), new Vector3(1f, 0.6f, 1.2f));
        }

        private static void HornedAltar(Spot s)
        {
            string stone = Tinted(Mat.Basalt, new Color(0.28f, 0.24f, 0.22f)), bone = Tinted(Mat.Bone, new Color(0.72f, 0.64f, 0.5f)), wax = Tinted(Mat.Cloth, new Color(0.12f, 0.1f, 0.1f));
            var c = new Vector3(0f, 0f, 0.2f);
            s.Box(stone, c.x, 0.1f, c.z, 2.1f, 0.2f, 1.3f);
            s.Box(stone, c.x, 0.55f, c.z, 1.6f, 0.7f, 0.85f);
            s.Box(stone, c.x, 0.95f, c.z, 1.8f, 0.12f, 1.0f);
            s.Glow(MeshKit.Box(new Vector3(0.06f, 0.012f, 0.9f)), new Color(0.75f, 0.06f, 0.04f) * 0.9f, c.x, 1.012f, c.z);
            s.Glow(MeshKit.Box(new Vector3(0.04f, 0.6f, 0.012f)), new Color(0.75f, 0.06f, 0.04f) * 0.7f, c.x, 0.6f, c.z + 0.43f);
            var skull = c + new Vector3(0f, 1.18f, -0.2f);
            s.Put(MeshKit.Ball(0.2f, 10, 8), bone, skull, new Vector3(-10f, 0f, 0f), new Vector3(0.85f, 0.9f, 1.2f));
            s.Put(MeshKit.Box(new Vector3(0.18f, 0.16f, 0.34f)), bone, skull + new Vector3(0f, -0.08f, 0.2f), new Vector3(15f, 0f, 0f), Vector3.one);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Put(MeshKit.Ball(0.05f, 6, 4), Mat.Dark, skull + new Vector3(side * 0.09f, 0.03f, 0.13f), Vector3.zero, new Vector3(1f, 0.7f, 0.6f));
                var root = skull + new Vector3(side * 0.13f, 0.12f, -0.02f);
                var dir = new Vector3(side * 0.6f, 0.5f, -0.3f).normalized;
                float r = 0.065f;
                for (int k = 0; k < 10; k++)
                {
                    var next = root + dir * 0.13f;
                    s.Rod(bone, root, next, r, 6);
                    root = next;
                    r *= 0.88f;
                    dir = Quaternion.AngleAxis(side * 22f, Vector3.forward) * Quaternion.AngleAxis(-12f, Vector3.right) * dir;
                }
            }
            foreach (var p in new[] { new Vector3(-0.7f, 1.01f, 0.35f), new Vector3(0.7f, 1.01f, 0.35f), new Vector3(-0.75f, 1.01f, -0.2f), new Vector3(0.72f, 1.01f, -0.25f), new Vector3(0.45f, 1.01f, 0.05f) })
            {
                float h = s.R(0.12f, 0.32f);
                s.Put(MeshKit.Cylinder(0.03f, 0.028f, h, 8), wax, c + p, Vector3.zero, Vector3.one);
                s.Glow(MeshKit.Ball(0.018f, 6, 4), new Color(1f, 0.35f, 0.12f) * 1.6f, c.x + p.x, p.y + h + 0.03f, c.z + p.z, new Vector3(0.8f, 1.7f, 0.8f));
            }
            var ring = MeshKit.Lathe("altarRing", new[] { new Vector2(1.45f, 0f), new Vector2(1.5f, 0f), new Vector2(1.5f, 0.006f), new Vector2(1.45f, 0.006f) }, 32, false);
            s.Glow(ring, new Color(0.7f, 0.08f, 0.04f) * 0.6f, c.x, 0.012f, c.z + 0.5f);
            for (int i = 0; i < 5; i++)
            {
                float a0 = i * 144f * Mathf.Deg2Rad, a1 = (i + 1) * 144f * Mathf.Deg2Rad;
                var p0 = new Vector3(Mathf.Sin(a0) * 1.45f, 0.013f, c.z + 0.5f + Mathf.Cos(a0) * 1.45f);
                var p1 = new Vector3(Mathf.Sin(a1) * 1.45f, 0.013f, c.z + 0.5f + Mathf.Cos(a1) * 1.45f);
                var mid = (p0 + p1) / 2f;
                var line = s.Glow(MeshKit.Box(new Vector3(0.035f, 0.004f, (p1 - p0).magnitude)), new Color(0.7f, 0.08f, 0.04f) * 0.5f, mid.x, mid.y, mid.z);
                line.transform.rotation = s.Face * Quaternion.LookRotation(p1 - p0);
            }
        }

        private static void FlayedBanner(Spot s)
        {
            string wood = Tinted(Mat.Wood, new Color(0.2f, 0.13f, 0.09f)), hide = Tinted(Mat.Leather, new Color(0.62f, 0.42f, 0.33f)), iron = Tinted(Mat.Steel, new Color(0.22f, 0.2f, 0.2f));
            var foot = new Vector3(0f, 0f, 0.1f);
            s.Rod(wood, foot, foot + Vector3.up * 3.3f, 0.06f);
            s.Rod(wood, foot + new Vector3(-0.75f, 2.85f, 0f), foot + new Vector3(0.75f, 2.85f, 0f), 0.04f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                s.Rod(wood, foot + new Vector3(Mathf.Sin(a) * 0.45f, 0f, Mathf.Cos(a) * 0.45f), foot + Vector3.up * 0.7f, 0.035f);
            }
            s.SkullAt(foot + Vector3.up * 3.42f, 0f, 1.3f);
            for (int k = 0; k < 3; k++)
                s.Put(MeshKit.Lathe("bannerSpike", new[] { new Vector2(0.03f, 0f), new Vector2(0f, 0.32f) }, 5), iron, foot + new Vector3((k - 1) * 0.13f, 3.55f, 0f), new Vector3(0f, 0f, (k - 1) * -22f), Vector3.one);
            const int cols = 6, rows = 8;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    float u = (c + 0.5f) / cols, v = (r + 0.5f) / rows;
                    float edge = Mathf.Abs(u - 0.5f) * 2f;
                    if (r == rows - 1 && (c == 0 || c == cols - 1)) continue;
                    if (r == rows - 2 && c == 2) continue;
                    float x = (u - 0.5f) * 1.35f * (1f - v * 0.25f);
                    float y = 2.8f - v * 1.85f - (r == rows - 1 ? (c % 2) * 0.12f : 0f);
                    float wave = Mathf.Sin(u * 5f + v * 2f) * 0.035f;
                    s.Box(hide, x, y, foot.z + 0.05f + wave, 1.35f / cols * (1f - v * 0.25f) + 0.01f, 1.85f / rows + 0.01f, 0.012f, 0f, wave * 120f, edge * 2f);
                }
            string stitch = Tinted(Mat.Cloth, new Color(0.18f, 0.08f, 0.06f));
            for (int i = 0; i < 10; i++) s.Box(stitch, -0.02f, 2.6f - i * 0.15f, foot.z + 0.07f, 0.09f, 0.015f, 0.01f, 0f, 0f, i % 2 == 0 ? 35f : -35f);
            for (int i = 0; i < 6; i++) s.Box(stitch, -0.4f + i * 0.16f, 2.0f, foot.z + 0.07f, 0.015f, 0.09f, 0.01f, 0f, 0f, i % 2 == 0 ? 35f : -35f);
            var mark = MeshKit.Lathe("bannerMark", new[] { new Vector2(0.22f, -0.006f), new Vector2(0.26f, -0.006f), new Vector2(0.26f, 0.006f), new Vector2(0.22f, 0.006f) }, 16, false);
            s.Put(mark, Tinted(Mat.Cloth, new Color(0.35f, 0.04f, 0.03f)), foot + new Vector3(0f, 1.75f, 0.075f), new Vector3(90f, 0f, 0f), Vector3.one);
            s.Put(MeshKit.Lathe("bannerHorns", new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0.02f), new Vector2(0f, 0.22f) }, 4), Tinted(Mat.Cloth, new Color(0.35f, 0.04f, 0.03f)), foot + new Vector3(-0.1f, 1.95f, 0.075f), new Vector3(0f, 0f, 25f), new Vector3(1f, 1f, 0.1f));
            s.Put(MeshKit.Lathe("bannerHorns", new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0.02f), new Vector2(0f, 0.22f) }, 4), Tinted(Mat.Cloth, new Color(0.35f, 0.04f, 0.03f)), foot + new Vector3(0.1f, 1.95f, 0.075f), new Vector3(0f, 0f, -25f), new Vector3(1f, 1f, 0.1f));
            foreach (float x in new[] { -0.6f, -0.2f, 0.2f, 0.6f })
            {
                s.Rod(iron, foot + new Vector3(x, 2.85f, 0.02f), foot + new Vector3(x, 2.78f, 0.05f), 0.008f, 4);
                s.Put(MeshKit.Lathe("anchorLink", new[] { new Vector2(0.045f, -0.015f), new Vector2(0.065f, -0.015f), new Vector2(0.065f, 0.015f), new Vector2(0.045f, 0.015f) }, 8, false), iron, foot + new Vector3(x, 2.8f, 0.05f), new Vector3(90f, 0f, 0f), Vector3.one * 0.6f);
            }
        }
    }
}
