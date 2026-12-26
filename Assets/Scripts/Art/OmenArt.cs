using System.Collections.Generic;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    // The omens' own shapes: the carved signs of the Omen Stone, and the crystals and hoards they bring to a floor.
    public static class OmenArt
    {
        private static readonly Color Stone = new Color(0.62f, 0.6f, 0.64f), Straw = new Color(0.82f, 0.68f, 0.38f), DeadStraw = new Color(0.52f, 0.44f, 0.29f);

        private static readonly Vector2[] StoneOutline =
        {
            new Vector2(-0.52f, 0f), new Vector2(0.5f, 0f), new Vector2(0.53f, 0.7f), new Vector2(0.46f, 1.62f), new Vector2(0.33f, 2.12f),
            new Vector2(0.12f, 2.3f), new Vector2(-0.1f, 2.46f), new Vector2(-0.31f, 2.2f), new Vector2(-0.45f, 1.7f), new Vector2(-0.49f, 0.8f),
        };

        public const float DialHeight = 1.72f, FaceDepth = 0.24f;

        public static void Monolith(Transform root)
        {
            Tinted(root, "Step", BeastKit.Block(new Vector3(1.5f, 0.16f, 1.1f), 0.03f), Mat.Flagstone, Color.white, new Vector3(0f, 0.08f, 0f));
            Tinted(root, "Plinth", BeastKit.Block(new Vector3(1.22f, 0.16f, 0.82f), 0.03f), Mat.Flagstone, Color.white, new Vector3(0f, 0.24f, 0f));
            Tinted(root, "Stone", BeastKit.Extrude("omenMonolith", StoneOutline, FaceDepth * 2f, 0.07f), Mat.Basalt, Stone, new Vector3(0f, 0.3f, 0f));
            var face = new Vector3(0f, DialHeight, FaceDepth);
            var flat = new Vector3(90f, 0f, 0f);
            MeshKit.Part(root, "Dial", MeshKit.Cylinder(0.31f, 0.31f, 0.02f, 28), Mat.Dark, face, flat);
            MeshKit.Part(root, "Rim", ItemKit.Torus(0.32f, 0.032f, 32, 8), Mat.Steel, face + Vector3.forward * 0.012f, flat);
            for (int i = 0; i < 4; i++)
            {
                var spoke = Quaternion.Euler(0f, 0f, 45f + i * 90f) * Vector3.up;
                MeshKit.Part(root, "Clasp" + i, BeastKit.Block(new Vector3(0.07f, 0.13f, 0.05f), 0.012f), Mat.Steel, face + spoke * 0.33f + Vector3.forward * 0.02f, new Vector3(0f, 0f, 45f + i * 90f));
            }
            MeshKit.MergeParts(root);
        }

        // The sign is lit and stands on the dial; the token at the foot is what that omen will leave on every floor.
        public static Renderer Sign(Transform root, Omen omen)
        {
            var sign = MeshKit.Part(root, "Sign", SignMesh(omen), Mat.Glow, new Vector3(0f, DialHeight, FaceDepth + 0.03f)).GetComponent<Renderer>();
            sign.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Token(root, omen);
            return sign;
        }

        private static Mesh SignMesh(Omen omen) => omen switch
        {
            Omen.BloodMoon => BeastKit.Combine("omenSignMoon", (Crescent(), Matrix4x4.Translate(new Vector3(0.05f, 0.03f, 0f))),
                (Drop(), Matrix4x4.Translate(new Vector3(0.07f, -0.02f, 0f))), (Drop(), Matrix4x4.TRS(new Vector3(0.14f, 0.09f, 0f), Quaternion.identity, Vector3.one * 0.65f))),
            Omen.Famine => Wheat(),
            Omen.GlassBones => BeastKit.Combine("omenSignBone", (BoneHalf(), Matrix4x4.TRS(new Vector3(-0.025f, -0.03f, 0f), Quaternion.Euler(0f, 0f, -38f), Vector3.one)),
                (BoneHalf(), Matrix4x4.TRS(new Vector3(0.035f, 0.02f, 0f), Quaternion.Euler(0f, 0f, 150f), Vector3.one)),
                (Splinter(), Matrix4x4.TRS(new Vector3(-0.1f, 0.06f, 0f), Quaternion.Euler(0f, 0f, 40f), Vector3.one)),
                (Splinter(), Matrix4x4.TRS(new Vector3(0.11f, -0.07f, 0f), Quaternion.Euler(0f, 0f, 205f), Vector3.one * 0.8f))),
            Omen.Avarice => BeastKit.Combine("omenSignCoin", (ItemKit.Torus(0.17f, 0.024f, 28, 6), Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f))),
                (BeastKit.Extrude("omenCoinEye", new[] { new Vector2(-0.12f, 0f), new Vector2(0f, -0.065f), new Vector2(0.12f, 0f), new Vector2(0f, 0.065f) }, 0.04f, 0.012f), Matrix4x4.identity)),
            _ => BeastKit.Combine("omenSignNone", (ItemKit.Torus(0.12f, 0.01f, 24, 6), Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)))),
        };

        // Convex slices side by side: one crescent outline is too deeply notched for Extrude to fill.
        private static Mesh Crescent()
        {
            const int slices = 14;
            Vector2 Outer(int i) { float a = Mathf.Lerp(38f, 322f, i / (float)slices) * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.2f; }
            Vector2 Inner(int i) { float a = Mathf.Lerp(62f, 298f, i / (float)slices) * Mathf.Deg2Rad; return new Vector2(0.075f + Mathf.Cos(a) * 0.15f, Mathf.Sin(a) * 0.15f); }
            var parts = new (Mesh, Matrix4x4)[slices];
            for (int i = 0; i < slices; i++)
                parts[i] = (BeastKit.Extrude("omenMoon" + i, new[] { Outer(i), Outer(i + 1), Inner(i + 1), Inner(i) }, 0.04f, 0f), Matrix4x4.identity);
            return BeastKit.Combine("omenMoon", parts);
        }

        private static Mesh Drop() => MeshKit.Lathe("omenDrop", new[] { new Vector2(0f, -0.045f), new Vector2(0.03f, -0.025f), new Vector2(0.026f, 0.005f), new Vector2(0f, 0.07f) }, 10, false);

        private static Mesh Splinter() => BeastKit.Extrude("omenSplinter", new[] { new Vector2(-0.018f, -0.03f), new Vector2(0.02f, -0.02f), new Vector2(0.004f, 0.05f) }, 0.03f, 0.006f);

        private static Mesh BoneHalf()
        {
            var knob = BeastKit.Ball(0.043f, 10, 7);
            return BeastKit.Combine("omenBoneHalf", (BeastKit.Rod(new Vector3(0f, -0.17f, 0f), new Vector3(0f, -0.045f, 0f), 0.03f, 0.022f, 8), Matrix4x4.identity),
                (BeastKit.Rod(new Vector3(0.006f, -0.05f, 0f), new Vector3(-0.01f, -0.005f, 0f), 0.022f, 0.001f, 5), Matrix4x4.identity),
                (knob, Matrix4x4.Translate(new Vector3(-0.034f, -0.185f, 0f))), (knob, Matrix4x4.Translate(new Vector3(0.034f, -0.185f, 0f))));
        }

        private static Mesh Wheat()
        {
            var grain = BeastKit.Egg(new Vector3(0.024f, 0.052f, 0.02f), 8, 6);
            var parts = new List<(Mesh, Matrix4x4)> { (BeastKit.Rod(new Vector3(0.02f, -0.22f, 0f), new Vector3(0f, 0.1f, 0f), 0.011f, 0.008f, 6), Matrix4x4.identity) };
            for (int i = 0; i < 4; i++)
                foreach (int side in new[] { -1, 1 })
                    parts.Add((grain, Matrix4x4.TRS(new Vector3(side * 0.042f, -0.045f + i * 0.058f, 0f), Quaternion.Euler(0f, 0f, side * -28f), Vector3.one * (1f - i * 0.08f))));
            parts.Add((grain, Matrix4x4.Translate(new Vector3(0f, 0.18f, 0f))));
            parts.Add((grain, Matrix4x4.TRS(new Vector3(0.12f, -0.18f, 0f), Quaternion.Euler(0f, 0f, 70f), Vector3.one * 0.85f)));
            return BeastKit.Combine("omenSignWheat", parts.ToArray());
        }

        private static void Token(Transform root, Omen omen)
        {
            var foot = new Vector3(0.36f, 0.32f, 0.31f);
            switch (omen)
            {
                case Omen.BloodMoon:
                    var pool = MeshKit.Lathe("omenPool", new[] { new Vector2(1f, 0f), new Vector2(0.92f, 0.015f), new Vector2(0f, 0.025f) }, 18);
                    Tinted(root, "Token", pool, Mat.Water, new Color(0.32f, 0.02f, 0.02f), new Vector3(0.1f, 0.325f, 0.33f), new Vector3(0.36f, 1f, 0.07f));
                    Tinted(root, "Token", pool, Mat.Water, new Color(0.32f, 0.02f, 0.02f), new Vector3(0.2f, 0.165f, 0.47f), new Vector3(0.24f, 1f, 0.06f));
                    break;
                case Omen.Famine:
                    HuskClump(root, root.TransformPoint(new Vector3(0.38f, 0.32f, 0.32f)), 5, 0.36f);
                    HuskClump(root, root.TransformPoint(new Vector3(-0.4f, 0.32f, 0.31f)), 2, 0.3f);
                    break;
                case Omen.GlassBones:
                    GlassCluster(root, root.TransformPoint(foot), 3, 0.42f);
                    GlassCluster(root, root.TransformPoint(new Vector3(-0.44f, 0.32f, 0.3f)), 6, 0.3f);
                    break;
                case Omen.Avarice:
                    Hoard(root, root.TransformPoint(new Vector3(0.3f, 0.16f, 0.46f)), 0.3f);
                    break;
            }
        }

        public static void GlassCluster(Transform parent, Vector3 at, int seed, float scale)
        {
            var cluster = new GameObject("GlassCluster").transform;
            cluster.SetParent(parent, false);
            cluster.position = at;
            cluster.localScale = Vector3.one * scale;
            var prism = MeshKit.Lathe("omenPrism", new[] { new Vector2(0.09f, 0f), new Vector2(0.1f, 0.55f), new Vector2(0f, 0.8f) }, 6);
            for (int k = 0; k < 5; k++)
            {
                float yaw = (seed * 37 + k * 71) % 360, lean = 8f + k * 13 % 25, size = 0.55f + 0.25f * ((k * 7 + seed) % 4) / 3f;
                var shard = MeshKit.Part(cluster, "Shard" + k, prism, k == 0 ? Mat.Glow : Mat.Marble, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (k == 0 ? 0f : 0.16f),
                    new Vector3(k == 0 ? 0f : lean, yaw, 0f), Vector3.one * size);
                var skin = shard.GetComponent<Renderer>();
                var tint = DungeonDirector.OmenColor(Omen.GlassBones);
                // Glow is unlit and flattens every facet, so only the middle shard glows and the rest take the room's light.
                if (k == 0) ArtLibrary.SetGlow(skin, tint * 0.4f);
                else ArtLibrary.Tint(skin, tint);
            }
            MeshKit.MergeParts(cluster);
        }

        // Dead wheat: bent stalks with hanging, empty ears.
        public static void HuskClump(Transform parent, Vector3 at, int seed, float scale)
        {
            var clump = new GameObject("HuskClump").transform;
            clump.SetParent(parent, false);
            clump.position = at;
            clump.localScale = Vector3.one * scale;
            var rng = new System.Random(seed * 7919 + 17);
            float R(float lo, float hi) => Mathf.Lerp(lo, hi, (float)rng.NextDouble());
            for (int i = 0; i < 16; i++)
            {
                var stalk = MeshKit.Pivot(clump, "Stalk", Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * (0.06f + 0.022f * i), new Vector3(R(4f, 24f), i * 137.5f + R(-30f, 30f), 0f));
                float tall = R(0.7f, 1.25f);
                var tint = Color.Lerp(Straw, DeadStraw, R(0f, 1f));
                Tinted(stalk, "Stem", BeastKit.Rod(Vector3.zero, new Vector3(0f, 1f, 0f), 0.017f, 0.01f, 5), Mat.Bone, tint, Vector3.zero, new Vector3(1f, tall, 1f));
                if (i % 4 == 3) continue;
                var ear = MeshKit.Pivot(stalk, "Ear", new Vector3(0f, tall, 0f), new Vector3(R(70f, 150f), 0f, 0f));
                Tinted(ear, "Neck", BeastKit.Rod(Vector3.zero, new Vector3(0f, 0.16f, 0f), 0.006f, 0.004f, 5), Mat.Bone, tint, Vector3.zero);
                for (int g = 0; g < 5; g++)
                    Tinted(ear, "Grain", BeastKit.Egg(new Vector3(0.03f, 0.06f, 0.024f), 6, 4), Mat.Bone, tint * 0.9f, new Vector3((g % 2 * 2 - 1) * 0.02f, 0.09f + g * 0.035f, 0f), null, new Vector3(0f, 0f, (g % 2 * 2 - 1) * -28f));
            }
            MeshKit.MergeParts(clump);
        }

        public static GameObject Hoard(Transform parent, Vector3 at, float scale)
        {
            var hoard = new GameObject("GoldHoard").transform;
            hoard.SetParent(parent, false);
            hoard.position = at;
            hoard.localScale = Vector3.one * scale;
            float Slope(float away) => 0.3f * Mathf.Pow(Mathf.Max(0f, 1f - away / 0.62f), 0.8f);
            MeshKit.Part(hoard, "Heap", BeastKit.Blob("omenHeap", new Vector3(0.58f, 0.27f, 0.54f), 22, 14,
                p => new Vector3(p.x, Mathf.Max(0f, p.y * (0.86f + 0.14f * Mathf.Sin(p.x * 19f + 1f) * Mathf.Cos(p.z * 17f))), p.z)), Mat.Gold, Vector3.zero);
            var coin = MeshKit.Lathe("omenCoin", new[] { new Vector2(0.055f, 0f), new Vector2(0.055f, 0.012f), new Vector2(0.044f, 0.012f), new Vector2(0.04f, 0.008f), new Vector2(0f, 0.008f) }, 12);
            var rng = new System.Random(4177);
            float R(float lo, float hi) => Mathf.Lerp(lo, hi, (float)rng.NextDouble());
            for (int i = 0; i < 110; i++)
            {
                float turn = i * 137.5f, away = Mathf.Sqrt((i + 0.5f) / 110f) * 0.78f, up = Slope(away);
                bool loose = away > 0.6f;
                MeshKit.Part(hoard, "Coin" + i, coin, Mat.Gold, Quaternion.Euler(0f, turn, 0f) * Vector3.forward * away + Vector3.up * (loose ? 0.004f : up + 0.012f),
                    new Vector3(loose ? 0f : 26f + R(-24f, 34f), turn + R(-40f, 40f), 0f));
            }
            var goblet = MeshKit.Lathe("omenGoblet", new[]
            {
                new Vector2(0.07f, 0f), new Vector2(0.06f, 0.015f), new Vector2(0.014f, 0.035f), new Vector2(0.014f, 0.1f), new Vector2(0.06f, 0.13f), new Vector2(0.075f, 0.21f), new Vector2(0.066f, 0.21f), new Vector2(0f, 0.14f),
            }, 14);
            MeshKit.Part(hoard, "Goblet", goblet, Mat.Gold, new Vector3(0.2f, 0.19f, 0.24f), new Vector3(58f, 40f, 0f));
            MeshKit.Part(hoard, "GobletStood", goblet, Mat.Steel, new Vector3(-0.2f, 0.2f, 0.1f), new Vector3(8f, 0f, -10f));
            MeshKit.MergeParts(hoard);
            return hoard.gameObject;
        }

        private static void Tinted(Transform root, string name, Mesh mesh, string mat, Color tint, Vector3 at, Vector3? scale = null, Vector3 turn = default) =>
            ArtLibrary.Tint(MeshKit.Part(root, name, mesh, mat, at, turn, scale ?? Vector3.one).GetComponent<Renderer>(), tint);
    }
}
