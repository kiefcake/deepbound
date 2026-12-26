using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    // What the townsfolk ask for. The same model is carried on the floor and kept in camp afterwards.
    public static partial class CampKit
    {
        public delegate void GlowSink(Mesh mesh, Color glow, Vector3 at, Quaternion rotation);

        private static readonly Color Gilt = new Color(1f, 0.78f, 0.36f), DullGilt = new Color(0.72f, 0.52f, 0.24f);
        public const float StandardTop = 2.02f;

        public static Transform QuestGood(Transform parent, FolkId who)
        {
            var root = MeshKit.Pivot(parent, "QuestGood", Vector3.zero);
            QuestGood(Into(root, "Part"), GlowInto(root), who);
            if (who == FolkId.Brann) SquadBanner(Into(MeshKit.Pivot(root, "Banner", Vector3.up * StandardTop), "Cloth"));
            MeshKit.MergeParts(root);
            return root;
        }

        private static GlowSink GlowInto(Transform parent) => (mesh, glow, at, rotation) => PropKit.Glow(parent, "Glow", mesh, glow, at, rotation.eulerAngles);

        public static void QuestGood(Sink put, GlowSink glow, FolkId who)
        {
            switch (who)
            {
                case FolkId.Hobb: ForgeHammer(put); break;
                case FolkId.Silas: MerchantStrongbox(put); break;
                case FolkId.Marta: DeepcellarCask(put); break;
                case FolkId.Vey: SilkBolt(put, glow); break;
                case FolkId.Corwin: CoachLamp(put, glow); break;
                case FolkId.Aldric: Reliquary(put, glow); break;
                case FolkId.Brann: StandardPole(put); break;
                case FolkId.Ysolde: SingingStone(put, glow); break;
            }
        }

        // Stands on its head, the haft up.
        private static void ForgeHammer(Sink put)
        {
            var upright = Quaternion.identity;
            put(PropKit.Bevel(new Vector3(0.24f, 0.15f, 0.15f), 0.022f), Mat.Steel, DarkIron, new Vector3(0f, 0.1f, 0f), upright);
            put(PropKit.Bevel(new Vector3(0.1f, 0.19f, 0.19f), 0.028f), Mat.Steel, Iron, new Vector3(-0.165f, 0.1f, 0f), upright);
            put(PropKit.Extrude("hammerPeen", new[] { new Vector2(-0.085f, -0.085f), new Vector2(0.085f, -0.085f), new Vector2(0.085f, 0.085f), new Vector2(-0.085f, 0.085f) }, 0.05f), Mat.Steel, Iron, new Vector3(0.14f, 0.1f, 0f), upright);
            put(PropKit.Extrude("hammerWedge", new[] { new Vector2(-0.03f, 0f), new Vector2(0.03f, 0f), new Vector2(0f, 0.13f) }, 0.16f), Mat.Steel, Iron, new Vector3(0.165f, 0.1f, 0f), Quaternion.Euler(0f, 0f, -90f) * Quaternion.Euler(0f, 90f, 0f));
            put(MeshKit.Lathe("hammerHaft", new[] { new Vector2(0f, 0f), new Vector2(0.034f, 0f), new Vector2(0.03f, 0.2f), new Vector2(0.026f, 0.45f), new Vector2(0.031f, 0.72f), new Vector2(0.034f, 0.84f), new Vector2(0.024f, 0.88f), new Vector2(0f, 0.885f) }, 10, false), Mat.Wood, Oak, new Vector3(0f, 0.16f, 0f), upright);
            put(PropKit.Bevel(new Vector3(0.1f, 0.03f, 0.1f), 0.01f), Mat.Steel, DarkIron, new Vector3(0f, 0.185f, 0f), upright);
            for (int i = 0; i < 7; i++)
                put(ItemKit.Torus(0.031f, 0.0085f, 12, 5), Mat.Leather, Color.white, new Vector3(0f, 0.72f + i * 0.026f, 0f), Quaternion.Euler(i % 2 == 0 ? 7f : -7f, 0f, 5f));
            foreach (float side in new[] { -1f, 1f })
            {
                put(PropKit.Bevel(new Vector3(0.1f, 0.085f, 0.008f), 0.003f), Mat.Gold, DullGilt, new Vector3(0f, 0.1f, side * 0.077f), upright);
                put(PropKit.Bevel(new Vector3(0.012f, 0.055f, 0.006f), 0.002f), Mat.Dark, Color.white, new Vector3(-0.02f, 0.1f, side * 0.0815f), upright);
                put(PropKit.Bevel(new Vector3(0.012f, 0.055f, 0.006f), 0.002f), Mat.Dark, Color.white, new Vector3(0.02f, 0.1f, side * 0.0815f), upright);
                put(PropKit.Bevel(new Vector3(0.04f, 0.012f, 0.006f), 0.002f), Mat.Dark, Color.white, new Vector3(0f, 0.1f, side * 0.0815f), upright);
            }
        }

        private static void MerchantStrongbox(Sink put)
        {
            var upright = Quaternion.identity;
            put(MeshKit.Box(new Vector3(0.52f, 0.27f, 0.35f)), Mat.Dark, Color.white, new Vector3(0f, 0.165f, 0f), upright);
            for (int i = 0; i < 3; i++)
                put(PropKit.Bevel(new Vector3(0.54f, 0.086f, 0.37f), 0.01f), Mat.Wood, i == 1 ? Oak : DarkOak, new Vector3(0f, 0.073f + i * 0.091f, 0f), upright);
            put(PropKit.Bevel(new Vector3(0.57f, 0.05f, 0.4f), 0.014f), Mat.Wood, Oak, new Vector3(0f, 0.325f, 0f), upright);
            put(PropKit.Bevel(new Vector3(0.5f, 0.03f, 0.33f), 0.012f), Mat.Wood, DarkOak, new Vector3(0f, 0.36f, 0f), upright);
            foreach (float x in new[] { -0.17f, 0.17f })
            {
                put(PropKit.Bevel(new Vector3(0.055f, 0.012f, 0.35f), 0.004f), Mat.Steel, Iron, new Vector3(x, 0.379f, 0f), upright);
                put(PropKit.Bevel(new Vector3(0.055f, 0.062f, 0.424f), 0.006f), Mat.Steel, Iron, new Vector3(x, 0.327f, 0f), upright);
                put(PropKit.Bevel(new Vector3(0.055f, 0.27f, 0.392f), 0.006f), Mat.Steel, Iron, new Vector3(x, 0.16f, 0f), upright);
                foreach (float y in new[] { 0.06f, 0.15f, 0.24f }) put(PropKit.Rivet(0.012f), Mat.Steel, DarkIron, new Vector3(x, y, 0.197f), Quaternion.Euler(90f, 0f, 0f));
            }
            foreach (float x in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -1f, 1f })
                {
                    put(PropKit.Bevel(new Vector3(0.05f, 0.05f, 0.05f), 0.012f), Mat.Steel, DarkIron, new Vector3(x * 0.255f, 0.025f, z * 0.17f), upright);
                    put(PropKit.Bevel(new Vector3(0.05f, 0.056f, 0.05f), 0.012f), Mat.Steel, DarkIron, new Vector3(x * 0.265f, 0.325f, z * 0.18f), upright);
                }
                put(PropKit.Bevel(new Vector3(0.012f, 0.05f, 0.14f), 0.004f), Mat.Steel, Iron, new Vector3(x * 0.276f, 0.21f, 0f), upright);
                put(ItemKit.Torus(0.05f, 0.009f, 16, 5, 180f), Mat.Steel, DarkIron, new Vector3(x * 0.288f, 0.205f, 0f), Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f));
            }
            put(PropKit.Bevel(new Vector3(0.12f, 0.15f, 0.016f), 0.006f), Mat.Gold, DullGilt, new Vector3(0f, 0.235f, 0.192f), upright);
            put(PropKit.Bevel(new Vector3(0.05f, 0.1f, 0.018f), 0.006f), Mat.Steel, Iron, new Vector3(0f, 0.3f, 0.208f), upright);
            put(MeshKit.Cylinder(0.013f, 0.013f, 0.006f, 10), Mat.Dark, Color.white, new Vector3(0f, 0.215f, 0.199f), Quaternion.Euler(90f, 0f, 0f));
            put(PropKit.Bevel(new Vector3(0.01f, 0.03f, 0.006f), 0.002f), Mat.Dark, Color.white, new Vector3(0f, 0.195f, 0.202f), upright);
        }

        private static void DeepcellarCask(Sink put)
        {
            var upright = Quaternion.identity;
            Cask(put, new Vector3(0f, 0.235f, 0f), 0.2f, 0.52f, true);
            foreach (float x in new[] { -0.15f, 0.15f })
                put(PropKit.Extrude("caskCradle", new[] { new Vector2(-0.19f, 0f), new Vector2(0.19f, 0f), new Vector2(0.17f, 0.12f), new Vector2(0.09f, 0.055f), new Vector2(-0.09f, 0.055f), new Vector2(-0.17f, 0.12f) }, 0.05f), Mat.Wood, DarkOak, new Vector3(x, 0f, 0f), upright);
            foreach (float side in new[] { -1f, 1f })
            {
                put(MeshKit.Cylinder(0.158f, 0.158f, 0.012f, 20), Mat.Wood, DarkOak, new Vector3(side * 0.243f - 0.006f, 0.235f, 0f), Quaternion.Euler(0f, 0f, -90f));
                put(PropKit.Bevel(new Vector3(0.016f, 0.3f, 0.05f), 0.004f), Mat.Wood, Oak, new Vector3(side * 0.254f, 0.235f, 0f), upright);
            }
            put(WaxSeal(), Mat.Leather, new Color(0.72f, 0.12f, 0.1f), new Vector3(0f, 0.436f, 0.01f), Quaternion.Euler(-90f, 0f, 0f));
            foreach (float side in new[] { -1f, 1f })
                put(PropKit.Bevel(new Vector3(0.03f, 0.12f, 0.004f), 0.001f), Mat.Cloth, new Color(0.62f, 0.1f, 0.1f), new Vector3(side * 0.022f, 0.405f, 0.09f), Quaternion.Euler(-48f, 0f, side * 9f));
        }

        // Lies along x, the loose end hanging in front.
        private static void SilkBolt(Sink put, GlowSink glow)
        {
            var lie = Quaternion.Euler(0f, 0f, -90f);
            var silk = new Color(0.3f, 0.13f, 0.5f);
            var centre = new Vector3(0f, 0.13f, 0f);
            put(MeshKit.Lathe("silkRod", new[] { new Vector2(0f, -0.56f), new Vector2(0.03f, -0.56f), new Vector2(0.04f, -0.53f), new Vector2(0.028f, -0.5f), new Vector2(0.028f, 0.5f), new Vector2(0.04f, 0.53f), new Vector2(0.03f, 0.56f), new Vector2(0f, 0.56f) }, 12, false), Mat.Gold, DullGilt, centre, lie);
            put(PropKit.Surface("silkRoll", (u, v) =>
            {
                float a = u * Mathf.PI * 2f, x = Mathf.Lerp(-0.45f, 0.45f, v);
                float r = 0.118f + 0.006f * Mathf.Sin(a * 3f + x * 5f) + 0.004f * Mathf.Sin(x * 31f);
                return new Vector3(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }, 24, 12, true), Mat.Cloth, silk, centre, Quaternion.identity);
            foreach (float side in new[] { -1f, 1f })
                for (int ring = 0; ring < 3; ring++)
                    put(PropKit.Arc(0.028f + ring * 0.03f, 0.054f + ring * 0.03f, 0f, 360f, 0.012f, 20), Mat.Cloth, ring % 2 == 0 ? silk : silk * 0.7f, centre + Vector3.right * side * (0.447f - ring * 0.004f), Quaternion.identity);
            put(PropKit.Surface("silkFall", (u, v) =>
            {
                float x = Mathf.Lerp(-0.43f, 0.43f, u), fold = Mathf.Sin(u * 22f) * 0.014f * v;
                float over = Mathf.Min(v / 0.35f, 1f) * Mathf.PI * 0.5f, drop = Mathf.Max(0f, v - 0.35f) / 0.65f;
                return new Vector3(x * (1f - 0.05f * drop), Mathf.Cos(over) * 0.134f - drop * (0.115f + 0.02f * Mathf.Sin(u * 7f)), Mathf.Sin(over) * 0.134f + fold + drop * 0.02f);
            }, 30, 10, true), Mat.Cloth, silk * 1.15f, centre, Quaternion.identity);
            foreach (float x in new[] { -0.3f, 0.3f })
                glow(PropKit.Arc(0.136f, 0.143f, -4f, 82f, 0.02f, 12), new Color(0.5f, 0.3f, 0.9f) * 0.7f, centre + Vector3.right * x, Quaternion.identity);
        }

        private static void CoachLamp(Sink put, GlowSink glow)
        {
            const float size = 1.25f;
            var glass = Vector3.up * 0.285f;
            Lantern(put, glass, size);
            glow(MeshKit.Lathe("coachGlass", new[] { new Vector2(0f, -0.16f), new Vector2(0.1f, -0.16f), new Vector2(0.124f, -0.025f), new Vector2(0.129f, 0.06f), new Vector2(0.12f, 0.15f), new Vector2(0f, 0.15f) }, 12, false), new Color(1f, 0.75f, 0.4f) * 1.2f, glass, Quaternion.identity);
            put(ItemKit.Torus(0.19f, 0.009f, 22, 5, 180f), Mat.Gold, DullGilt, glass + Vector3.up * 0.2f, Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(18f, 0f, 0f));
            foreach (float side in new[] { -1f, 1f })
                put(PropKit.Bevel(new Vector3(0.05f, 0.05f, 0.03f), 0.008f), Mat.Gold, DullGilt, glass + new Vector3(side * 0.058f, 0.205f, side * 0.18f), Quaternion.identity);
        }

        private static void Reliquary(Sink put, GlowSink glow)
        {
            var upright = Quaternion.identity;
            put(PropKit.Bevel(new Vector3(0.46f, 0.045f, 0.28f), 0.014f), Mat.Gold, DullGilt, new Vector3(0f, 0.055f, 0f), upright);
            put(PropKit.Bevel(new Vector3(0.42f, 0.03f, 0.24f), 0.01f), Mat.Gold, Gilt, new Vector3(0f, 0.09f, 0f), upright);
            foreach (float x in new[] { -0.19f, 0.19f })
                foreach (float z in new[] { -0.1f, 0.1f })
                {
                    put(ItemKit.Orb(0.03f, 10, 7), Mat.Gold, DullGilt, new Vector3(x, 0.025f, z), upright);
                    put(MeshKit.Lathe("shrineColumn", new[] { new Vector2(0f, 0f), new Vector2(0.024f, 0f), new Vector2(0.024f, 0.015f), new Vector2(0.014f, 0.03f), new Vector2(0.014f, 0.155f), new Vector2(0.024f, 0.17f), new Vector2(0.024f, 0.185f), new Vector2(0f, 0.185f) }, 10, false), Mat.Gold, Gilt, new Vector3(x, 0.105f, z), upright);
                }
            foreach (float x in new[] { -0.16f, 0.16f }) put(PropKit.Bevel(new Vector3(0.05f, 0.17f, 0.17f), 0.01f), Mat.Gold, DullGilt, new Vector3(x, 0.19f, 0f), upright);
            put(PropKit.Bevel(new Vector3(0.27f, 0.035f, 0.14f), 0.012f), Mat.Cloth, new Color(0.45f, 0.06f, 0.08f), new Vector3(0f, 0.12f, 0f), upright);
            for (int i = 0; i < 3; i++)
                put(PropKit.LongBone(0.2f, 0.012f), Mat.Bone, Color.white, new Vector3(-0.1f, 0.155f + i * 0.022f, (i - 1) * 0.035f), Quaternion.Euler(0f, (i - 1) * 13f, -90f));
            glow(PropKit.Bevel(new Vector3(0.24f, 0.012f, 0.1f), 0.004f), new Color(1f, 0.82f, 0.45f) * 1.1f, new Vector3(0f, 0.272f, 0f), upright);
            put(PropKit.Bevel(new Vector3(0.46f, 0.028f, 0.27f), 0.01f), Mat.Gold, DullGilt, new Vector3(0f, 0.3f, 0f), upright);
            put(PropKit.Extrude("shrineRoof", new[] { new Vector2(-0.14f, 0f), new Vector2(0.14f, 0f), new Vector2(0f, 0.15f) }, 0.44f), Mat.Gold, Gilt, new Vector3(0f, 0.313f, 0f), upright);
            for (int i = 0; i < 5; i++)
                put(ItemKit.Orb(0.015f, 8, 6), Mat.Gold, DullGilt, new Vector3(-0.18f + i * 0.09f, 0.47f, 0f), upright);
            foreach (float side in new[] { -1f, 1f })
                put(ItemKit.Torus(0.032f, 0.007f, 14, 5), Mat.Gold, DullGilt, new Vector3(side * 0.223f, 0.365f, 0f), Quaternion.Euler(0f, 0f, 90f));
            put(PropKit.Bevel(new Vector3(0.018f, 0.13f, 0.018f), 0.005f), Mat.Gold, Gilt, new Vector3(0f, 0.535f, 0f), upright);
            put(PropKit.Bevel(new Vector3(0.08f, 0.018f, 0.018f), 0.005f), Mat.Gold, Gilt, new Vector3(0f, 0.555f, 0f), upright);
        }

        private static void StandardPole(Sink put)
        {
            var upright = Quaternion.identity;
            put(MeshKit.Lathe("standardPole", new[] { new Vector2(0f, 0f), new Vector2(0.012f, 0.02f), new Vector2(0.026f, 0.12f), new Vector2(0.024f, 2.1f), new Vector2(0f, 2.1f) }, 10, false), Mat.Wood, DarkOak, Vector3.zero, upright);
            put(MeshKit.Lathe("standardFerrule", new[] { new Vector2(0f, -0.02f), new Vector2(0.018f, 0.04f), new Vector2(0.032f, 0.12f), new Vector2(0.032f, 0.16f), new Vector2(0.024f, 0.165f) }, 10, false), Mat.Steel, Iron, Vector3.zero, upright);
            put(MeshKit.Lathe("standardSocket", new[] { new Vector2(0.032f, 0f), new Vector2(0.036f, 0.03f), new Vector2(0.024f, 0.09f), new Vector2(0.03f, 0.115f), new Vector2(0f, 0.12f) }, 10, false), Mat.Gold, DullGilt, Vector3.up * 2.07f, upright);
            put(Loft("standardBlade", new[] { new Row(0f, 0.018f, 0.012f), new Row(0.06f, 0.055f, 0.014f), new Row(0.12f, 0.042f, 0.012f), new Row(0.27f, 0.002f, 0.002f) }, 8, 2, 1f), Mat.Steel, new Color(0.52f, 0.51f, 0.52f), Vector3.up * 2.18f, upright);
            put(MeshKit.Lathe("standardYard", new[] { new Vector2(0f, -0.4f), new Vector2(0.022f, -0.38f), new Vector2(0.015f, -0.355f), new Vector2(0.015f, 0.355f), new Vector2(0.022f, 0.38f), new Vector2(0f, 0.4f) }, 8, false), Mat.Wood, DarkOak, new Vector3(0f, StandardTop, 0.035f), Quaternion.Euler(0f, 0f, 90f));
            for (int i = -1; i <= 1; i++)
                put(ItemKit.Torus(0.034f, 0.007f, 12, 4), Mat.Leather, Color.white, new Vector3(0f, StandardTop + i * 0.016f, 0.016f), Quaternion.Euler(i * 14f, 0f, 0f));
        }

        // Hangs from the crossbar; its origin is where the cloth is tied.
        private static void SquadBanner(Sink put)
        {
            const float width = 0.66f, height = 0.95f;
            float Fall(float u, float v) => 0.05f + Mathf.Sin(u * 13f + 0.7f) * 0.022f * (0.25f + v) + Mathf.Sin(v * 6f) * 0.012f;
            // Two tails and a notch between them, both frayed.
            float Length(float u) => height * (0.72f + 0.28f * Mathf.Abs(u * 2f - 1f) + 0.03f * Mathf.Sin(u * 47f));
            Mesh Cloth(string key, float u0, float u1, float v0, float v1, float lift, int nu, int nv) => PropKit.Surface(key, (u, v) =>
            {
                float a = Mathf.Lerp(u0, u1, u), b = Mathf.Lerp(v0, v1, v);
                return new Vector3((a - 0.5f) * width, -b * Length(a), Fall(a, b) + lift);
            }, nu, nv, lift == 0f);
            var red = new Color(0.55f, 0.1f, 0.1f);
            put(Cloth("squadCloth", 0f, 1f, 0f, 1f, 0f, 28, 12), Mat.Cloth, red, Vector3.zero, Quaternion.identity);
            foreach (float turn in new[] { 0f, 180f })
            {
                // The back shows the same folds, so its gold is laid on the mirrored side.
                float lift = turn == 0f ? 0.004f : -0.004f;
                Mesh Gold(string key, float u0, float u1, float v0, float v1, int nu, int nv) => turn == 0f
                    ? Cloth(key + "F", u1, u0, v0, v1, lift, nu, nv)
                    : Cloth(key + "B", u0, u1, v0, v1, lift, nu, nv);
                put(Gold("squadHem", 0f, 1f, 0.03f, 0.075f, 24, 1), Mat.Cloth, DullGilt, Vector3.zero, Quaternion.identity);
                put(Gold("squadEdgeL", 0.03f, 0.075f, 0.075f, 0.93f, 1, 10), Mat.Cloth, DullGilt, Vector3.zero, Quaternion.identity);
                put(Gold("squadEdgeR", 0.925f, 0.97f, 0.075f, 0.93f, 1, 10), Mat.Cloth, DullGilt, Vector3.zero, Quaternion.identity);
                put(Gold("squadStaff", 0.47f, 0.53f, 0.2f, 0.72f, 2, 6), Mat.Cloth, Gilt, Vector3.zero, Quaternion.identity);
                put(Gold("squadArm", 0.32f, 0.68f, 0.32f, 0.4f, 8, 1), Mat.Cloth, Gilt, Vector3.zero, Quaternion.identity);
            }
            for (int i = 0; i < 6; i++)
                put(ItemKit.Torus(0.024f, 0.005f, 10, 4), Mat.Leather, Color.white, new Vector3((i / 5f - 0.5f) * width * 0.94f, 0.004f, 0.035f), Quaternion.Euler(0f, 0f, 90f));
        }

        private static void SingingStone(Sink put, GlowSink glow)
        {
            var blue = new Color(0.45f, 0.7f, 1f);
            put(Loft("singingStone", new[] { new Row(0f, 0.17f, 0.13f), new Row(0.1f, 0.185f, 0.14f), new Row(0.34f, 0.16f, 0.12f, 0.01f), new Row(0.5f, 0.13f, 0.1f, 0.03f), new Row(0.56f, 0.05f, 0.05f, 0.045f), new Row(0.565f, 0.001f, 0.001f, 0.045f) }, 7, 1, 0.75f), Mat.StoneWall, Color.white, Vector3.zero, Quaternion.identity);
            foreach (float side in new[] { -1f, 1f })
            {
                var face = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f);
                void Stroke(float x, float y, float length, float lean) =>
                    glow(PropKit.Bevel(new Vector3(0.02f, length, 0.05f), 0.004f), blue * 1.3f, new Vector3(0f, y, 0f) + face * new Vector3(x, 0f, 0.115f - (y - 0.1f) * 0.05f), face * Quaternion.Euler(-4f, 0f, lean));
                Stroke(-0.03f, 0.27f, 0.24f, 0f);
                Stroke(0.012f, 0.34f, 0.12f, -42f);
                Stroke(0.012f, 0.25f, 0.12f, -42f);
            }
            var chip = PropKit.Shard(0.022f, 0.1f, 5);
            for (int i = 0; i < 4; i++)
            {
                var around = Quaternion.Euler(0f, 40f + i * 90f, 0f);
                glow(chip, blue * 1.1f, around * Vector3.forward * 0.27f + Vector3.up * (0.2f + (i % 2) * 0.16f), around * Quaternion.Euler(14f, 0f, 9f));
            }
        }
    }
}
