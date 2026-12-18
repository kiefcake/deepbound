using UnityEngine;
using static Deepbound.Art.Dressing;

namespace Deepbound.Art
{
    public static class TrinketArt
    {
        public const int Count = 27;

        public enum Slot { Belt, Back, Shoulder, Chest }

        private static readonly Slot[] MerchSlots = { Slot.Belt, Slot.Back, Slot.Chest };

        public static Slot SlotOf(int index) => index <= 12 ? Slot.Belt : index <= 18 ? Slot.Back : index <= 20 ? Slot.Shoulder : index <= 24 ? Slot.Chest : MerchSlots[Mathf.Min(index - 25, MerchSlots.Length - 1)];
        public static bool OnBack(int index) => SlotOf(index) == Slot.Back;

        private static readonly Color Gilt = new Color(1f, 0.82f, 0.45f), Bronze = new Color(0.62f, 0.44f, 0.24f), Iron = new Color(0.32f, 0.31f, 0.33f),
            BoneCol = new Color(0.88f, 0.84f, 0.72f), Tan = new Color(0.5f, 0.34f, 0.2f), DarkLeather = new Color(0.2f, 0.13f, 0.09f),
            Cord = new Color(0.55f, 0.45f, 0.32f), RedCord = new Color(0.55f, 0.1f, 0.08f), WoodCol = new Color(0.42f, 0.3f, 0.2f), DarkWood = new Color(0.24f, 0.17f, 0.12f),
            Straw = new Color(0.82f, 0.7f, 0.42f), Parchment = new Color(0.85f, 0.79f, 0.62f), Crimson = new Color(0.55f, 0.06f, 0.07f),
            Horn = new Color(0.4f, 0.34f, 0.26f), Ink = new Color(0.05f, 0.04f, 0.04f), Night = new Color(0.07f, 0.07f, 0.1f), Abyss = new Color(0.12f, 0.08f, 0.16f);

        private static readonly Color HolyFire = new Color(1f, 0.8f, 0.45f) * 0.9f, VoidFire = new Color(0.62f, 0.35f, 1f);

        private static readonly System.Action<Transform>[] Builders =
        {
            ReliquaryVial, SkullLantern, GamblersBones, Hourglass, GraveBell, GaolersKeys,
            ChainedLedger, Scallop, Poppet, VialBandolier, RosaryOfTeeth, FatPurse,
            OrderPennon, LanternPole, BoneTotem, ScrollCase, Spade, ShrineBell,
            Epaulette, ShoulderShrine, RavenCharm, AbyssalEye, Sunburst, FangNecklace,
            TallyDoll, TallySticks, LedgerLantern,
        };

        private static readonly Color TallyCoat = new Color(0.13f, 0.15f, 0.13f), TallyLinen = new Color(0.5f, 0.44f, 0.34f), LanternGreen = new Color(0.45f, 1f, 0.55f);

        public static void Build(Transform mount, int index)
        {
            if (index > 0 && index <= Count) Builders[index - 1](mount);
        }

        public static void Dress(HumanoidRig rig, int index)
        {
            if (rig == null || rig.Torso == null || index <= 0 || index > Count) return;
            var t = rig.Torso;
            Measure(t, out float front, out float waistX, out float waistZ);
            var root = MeshKit.Pivot(t, "Trinket", Vector3.zero);
            var mount = SlotOf(index) switch
            {
                Slot.Belt => MeshKit.Pivot(root, "Belt", new Vector3(-waistX * 0.82f, 0.05f, waistZ * 0.57f + 0.012f), new Vector3(0f, -55f, 0f)),
                Slot.Back => MeshKit.Pivot(root, "Back", new Vector3(0f, 0f, -0.26f)),
                Slot.Shoulder => MeshKit.Pivot(root, "Shoulder", new Vector3(-0.25f, 0.56f, 0f)),
                _ => MeshKit.Pivot(root, "Chest", new Vector3(0f, 0.38f, front + 0.012f)),
            };
            Builders[index - 1](mount);
        }

        private static void Measure(Transform torso, out float front, out float waistX, out float waistZ)
        {
            front = 0f; waistX = 0f; waistZ = 0f;
            foreach (Transform child in torso)
            {
                var mf = child.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var r = child.GetComponent<Renderer>();
                if (r == null || ArtLibrary.Is(r.sharedMaterial, Mat.Glow)) continue;
                var b = mf.sharedMesh.bounds;
                float lowY = float.MaxValue, highY = float.MinValue, maxX = 0f, maxZ = 0f;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = torso.InverseTransformPoint(child.TransformPoint(corner));
                    lowY = Mathf.Min(lowY, p.y); highY = Mathf.Max(highY, p.y);
                    maxX = Mathf.Max(maxX, Mathf.Abs(p.x)); maxZ = Mathf.Max(maxZ, p.z);
                }
                if (highY > 0.3f && lowY < 0.45f) front = Mathf.Max(front, maxZ);
                if (lowY <= 0.05f && highY >= 0.05f) { waistX = Mathf.Max(waistX, maxX); waistZ = Mathf.Max(waistZ, maxZ); }
            }
            front = Mathf.Clamp(front, 0.15f, 0.26f);
            waistX = Mathf.Clamp(waistX, 0.17f, 0.25f);
            waistZ = Mathf.Clamp(waistZ, 0.14f, 0.21f);
        }

        private static void ReliquaryVial(Transform p)
        {
            Chain(p, Vector3.zero, new Vector3(0f, -0.065f, 0f), 0.01f, Mat.Gold, Gilt);
            Wear(p, MeshKit.Cylinder(0.026f, 0.017f, 0.022f, 8), Mat.Gold, Gilt, new Vector3(0f, -0.09f, 0f));
            Wear(p, MeshKit.Cylinder(0.017f, 0.026f, 0.022f, 8), Mat.Gold, Gilt, new Vector3(0f, -0.232f, 0f));
            Wear(p, Cone("tFinial", 0.016f, 0.04f, 6), Mat.Gold, Gilt, new Vector3(0f, -0.232f, 0f), new Vector3(180f, 0f, 0f));
            for (int i = 0; i < 4; i++)
            {
                var d = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * 0.023f;
                Rod(p, d + new Vector3(0f, -0.21f, 0f), d + new Vector3(0f, -0.09f, 0f), 0.004f, 0.004f, Mat.Gold, Gilt, 4);
            }
            Wear(p, MeshKit.Box(new Vector3(0.011f, 0.08f, 0.011f)), Mat.Bone, BoneCol, new Vector3(0f, -0.15f, 0f), new Vector3(0f, 0f, 8f));
            Wear(p, MeshKit.Ball(0.009f, 6, 4), Mat.Bone, BoneCol, new Vector3(-0.005f, -0.112f, 0f));
            Wear(p, MeshKit.Ball(0.009f, 6, 4), Mat.Bone, BoneCol, new Vector3(0.006f, -0.19f, 0f));
            Glow(p, MeshKit.Ball(0.009f, 6, 4), HolyFire, new Vector3(0f, -0.125f, 0.012f));
        }

        private static void SkullLantern(Transform p)
        {
            Chain(p, Vector3.zero, new Vector3(0f, -0.05f, 0f), 0.01f, Mat.Steel, Iron);
            Wear(p, Ring(0.018f, 0.004f), Mat.Steel, Iron, new Vector3(0f, -0.062f, 0f), new Vector3(0f, 0f, 90f));
            Wear(p, MeshKit.Ball(0.055f, 10, 8), Mat.Bone, BoneCol, new Vector3(0f, -0.13f, 0f), default, new Vector3(0.9f, 0.85f, 1f));
            Wear(p, MeshKit.Box(new Vector3(0.07f, 0.04f, 0.03f)), Mat.Bone, BoneCol, new Vector3(0f, -0.155f, 0.035f));
            Wear(p, MeshKit.Box(new Vector3(0.058f, 0.018f, 0.05f)), Mat.Bone, BoneCol, new Vector3(0f, -0.185f, 0.018f));
            for (int i = 0; i < 4; i++)
                Wear(p, MeshKit.Box(new Vector3(0.009f, 0.012f, 0.006f)), Mat.Bone, BoneCol * 0.92f, new Vector3(-0.015f + i * 0.01f, -0.173f, 0.05f));
            foreach (float s in new[] { -1f, 1f })
                Glow(p, MeshKit.Ball(0.012f, 6, 4), Fire * 0.8f, new Vector3(s * 0.02f, -0.135f, 0.047f), default, new Vector3(1f, 0.8f, 0.5f));
            Glow(p, Cone("tNose", 0.008f, 0.014f, 3), Fire * 0.6f, new Vector3(0f, -0.162f, 0.05f), new Vector3(0f, 0f, 180f));
            Wear(p, MeshKit.Ball(0.012f, 6, 4), Mat.Cloth, Wax, new Vector3(0.02f, -0.088f, 0.018f), default, new Vector3(1f, 1.5f, 1f));
        }

        private static void GamblersBones(Transform p)
        {
            Strap(p, Vector3.zero, new Vector3(0f, -0.045f, 0f), 0.008f, 0.006f, Mat.Leather, DarkLeather);
            Wear(p, MeshKit.Cylinder(0.026f, 0.02f, 0.02f, 8), Mat.Leather, DarkLeather, new Vector3(0f, -0.06f, 0f));
            Wear(p, MeshKit.Ball(0.045f, 10, 8), Mat.Leather, Tan, new Vector3(0f, -0.105f, 0f), default, new Vector3(1f, 1.15f, 0.8f));
            Wear(p, MeshKit.Box(new Vector3(0.05f, 0.03f, 0.012f)), Mat.Leather, DarkLeather, new Vector3(0f, -0.075f, 0.03f), new Vector3(-15f, 0f, 0f));
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.024f : 0.028f, drop = i == 0 ? 0.07f : 0.09f;
                Strap(p, new Vector3(x, -0.13f, 0.02f), new Vector3(x, -0.13f - drop, 0.02f), 0.004f, 0.004f, Mat.Cloth, Cord);
                var die = MeshKit.Pivot(p, "Die", new Vector3(x, -0.145f - drop, 0.02f), new Vector3(10f + i * 15f, 25f - i * 50f, 8f));
                Wear(die, MeshKit.Box(new Vector3(0.026f, 0.026f, 0.026f)), Mat.Bone, BoneCol, Vector3.zero);
                var pips = i == 0 ? new[] { Vector2.zero } : new[] { new Vector2(-0.006f, 0.006f), new Vector2(0.006f, -0.006f) };
                foreach (var pip in pips)
                    Wear(die, MeshKit.Box(new Vector3(0.006f, 0.006f, 0.002f)), Mat.Dark, Ink, new Vector3(pip.x, pip.y, 0.013f));
                Wear(die, MeshKit.Box(new Vector3(0.002f, 0.006f, 0.006f)), Mat.Dark, Ink, new Vector3(0.013f, 0f, 0f));
            }
        }

        private static void Hourglass(Transform p)
        {
            Strap(p, Vector3.zero, new Vector3(0f, -0.06f, 0f), 0.006f, 0.006f, Mat.Cloth, Cord);
            var h = MeshKit.Pivot(p, "Hourglass", new Vector3(0f, -0.135f, 0f));
            Wear(h, MeshKit.Cylinder(0.042f, 0.042f, 0.012f, 8), Mat.Gold, Bronze, new Vector3(0f, 0.062f, 0f));
            Wear(h, MeshKit.Cylinder(0.042f, 0.042f, 0.012f, 8), Mat.Gold, Bronze, new Vector3(0f, -0.074f, 0f));
            Wear(h, Ring(0.012f, 0.003f), Mat.Gold, Bronze, new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 3; i++)
            {
                var d = Quaternion.Euler(0f, i * 120f + 30f, 0f) * Vector3.forward * 0.036f;
                Rod(h, d + new Vector3(0f, -0.062f, 0f), d + new Vector3(0f, 0.062f, 0f), 0.005f, 0.005f, Mat.Wood, DarkWood, 5);
            }
            var bulb = MeshKit.Lathe("tBulb", new[] { new Vector2(0.004f, 0f), new Vector2(0.028f, 0.03f), new Vector2(0.026f, 0.05f), new Vector2(0f, 0.058f) }, 10);
            Glow(h, bulb, new Color(0.6f, 0.72f, 0.78f) * 0.28f, new Vector3(0f, 0.002f, 0f));
            Wear(h, bulb, Mat.Gold, new Color(0.86f, 0.7f, 0.4f), new Vector3(0f, -0.002f, 0f), new Vector3(180f, 0f, 0f));
            Wear(h, MeshKit.Box(new Vector3(0.003f, 0.012f, 0.003f)), Mat.Gold, new Color(0.86f, 0.7f, 0.4f), Vector3.zero);
        }

        private static void GraveBell(Transform p)
        {
            Strap(p, Vector3.zero, new Vector3(0f, -0.03f, 0f), 0.006f, 0.006f, Mat.Cloth, Cord);
            Wear(p, Ring(0.012f, 0.004f), Mat.Steel, Iron, new Vector3(0f, -0.036f, 0f), new Vector3(0f, 0f, 90f));
            Wear(p, MeshKit.Cylinder(0.012f, 0.015f, 0.07f, 6), Mat.Wood, WoodCol, new Vector3(0f, -0.115f, 0f));
            Wear(p, BellMesh, Mat.Gold, Bronze, new Vector3(0f, -0.2f, 0f));
            Wear(p, Ring(0.05f, 0.006f), Mat.Gold, Bronze * 0.85f, new Vector3(0f, -0.198f, 0f));
            Rod(p, new Vector3(0f, -0.12f, 0f), new Vector3(0f, -0.2f, 0f), 0.003f, 0.003f, Mat.Steel, Iron, 4);
            Wear(p, MeshKit.Ball(0.014f, 6, 4), Mat.Steel, Iron, new Vector3(0f, -0.205f, 0f));
        }

        private static void GaolersKeys(Transform p)
        {
            Strap(p, Vector3.zero, new Vector3(0f, -0.01f, 0f), 0.008f, 0.006f, Mat.Leather, DarkLeather);
            var bright = new Color(0.62f, 0.6f, 0.62f);
            Wear(p, Ring(0.044f, 0.007f), Mat.Steel, bright, new Vector3(0f, -0.052f, 0f), new Vector3(90f, 0f, 0f));
            float[] angles = { -24f, 3f, 28f };
            for (int i = 0; i < 3; i++)
            {
                var key = MeshKit.Pivot(p, "Key", new Vector3(0f, -0.088f, 0.004f * i), new Vector3(0f, 0f, angles[i]));
                var metal = i == 1 ? Bronze * 1.25f : bright;
                string mat = i == 1 ? Mat.Gold : Mat.Steel;
                Wear(key, Ring(0.016f, 0.004f), mat, metal, new Vector3(0f, -0.018f, 0f), new Vector3(90f, 0f, 0f));
                Wear(key, MeshKit.Box(new Vector3(0.008f, 0.1f, 0.008f)), mat, metal, new Vector3(0f, -0.084f, 0f));
                Wear(key, MeshKit.Box(new Vector3(0.024f, 0.008f, 0.006f)), mat, metal, new Vector3(0.012f, -0.128f, 0f));
                Wear(key, MeshKit.Box(new Vector3(0.006f + i * 0.005f, 0.008f, 0.006f)), mat, metal, new Vector3(0.006f + i * 0.003f, -0.11f, 0f));
            }
        }

        private static void ChainedLedger(Transform p)
        {
            Chain(p, Vector3.zero, new Vector3(0f, -0.07f, 0f), 0.012f, Mat.Steel, Iron);
            var book = MeshKit.Pivot(p, "Ledger", new Vector3(0.01f, -0.16f, 0.006f), new Vector3(0f, 0f, -8f));
            book.localScale = Vector3.one * 1.3f;
            foreach (float s in new[] { -1f, 1f })
                Wear(book, MeshKit.Box(new Vector3(0.1f, 0.13f, 0.008f)), Mat.Leather, Crimson * 1.1f, new Vector3(0f, 0f, s * 0.017f));
            Wear(book, MeshKit.Box(new Vector3(0.012f, 0.13f, 0.042f)), Mat.Leather, DarkLeather, new Vector3(-0.05f, 0f, 0f));
            Wear(book, MeshKit.Box(new Vector3(0.092f, 0.122f, 0.026f)), Mat.Cloth, Parchment, new Vector3(0.003f, 0f, 0f));
            Wear(book, MeshKit.Box(new Vector3(0.03f, 0.016f, 0.046f)), Mat.Gold, Gilt, new Vector3(0.05f, 0f, 0f));
            foreach (float y in new[] { -1f, 1f })
                Wear(book, MeshKit.Box(new Vector3(0.016f, 0.016f, 0.01f)), Mat.Gold, Gilt, new Vector3(0.043f, y * 0.058f, 0.02f));
            Wear(book, MeshKit.Cylinder(0.018f, 0.018f, 0.004f, 8), Mat.Gold, Gilt, new Vector3(0f, 0.005f, 0.021f), new Vector3(90f, 0f, 0f));
        }

        private static void Scallop(Transform p)
        {
            Strap(p, Vector3.zero, new Vector3(0f, -0.05f, 0f), 0.008f, 0.004f, Mat.Cloth, RedCord);
            var shell = MeshKit.Pivot(p, "Scallop", new Vector3(0f, -0.055f, 0.004f));
            for (int i = 0; i < 9; i++)
            {
                float a = -60f + i * 15f;
                Wear(shell, MeshKit.Box(new Vector3(0.018f, 0.085f, 0.006f)), Mat.Bone, i % 2 == 0 ? new Color(0.94f, 0.86f, 0.72f) : new Color(0.86f, 0.74f, 0.6f),
                    Quaternion.Euler(0f, 0f, a) * new Vector3(0f, -0.045f, 0f) + new Vector3(0f, 0f, -Mathf.Abs(i - 4) * 0.002f), new Vector3(0f, 0f, a));
            }
            foreach (float s in new[] { -1f, 1f })
                Wear(shell, MeshKit.Box(new Vector3(0.022f, 0.016f, 0.006f)), Mat.Bone, new Color(0.86f, 0.74f, 0.6f), new Vector3(s * 0.016f, -0.004f, 0f));
        }

        private static void Poppet(Transform p)
        {
            Strap(p, Vector3.zero, new Vector3(0f, -0.04f, 0f), 0.004f, 0.004f, Mat.Cloth, Cord);
            var d = MeshKit.Pivot(p, "Poppet", new Vector3(0f, -0.04f, 0.006f), new Vector3(0f, 0f, 6f));
            Wear(d, MeshKit.Ball(0.026f, 8, 6), Mat.Cloth, Straw, new Vector3(0f, -0.026f, 0f));
            Wear(d, MeshKit.Cylinder(0.013f, 0.013f, 0.008f, 6), Mat.Cloth, DarkLeather, new Vector3(0f, -0.054f, 0f));
            Wear(d, MeshKit.Cylinder(0.028f, 0.02f, 0.075f, 8), Mat.Cloth, Straw, new Vector3(0f, -0.13f, 0f));
            Wear(d, MeshKit.Cylinder(0.024f, 0.024f, 0.008f, 8), Mat.Cloth, DarkLeather, new Vector3(0f, -0.1f, 0f));
            Wear(d, MeshKit.Box(new Vector3(0.09f, 0.012f, 0.012f)), Mat.Cloth, Straw, new Vector3(0f, -0.07f, 0f), new Vector3(0f, 0f, -4f));
            foreach (float s in new[] { -1f, 1f })
            {
                Wear(d, MeshKit.Box(new Vector3(0.006f, 0.016f, 0.016f)), Mat.Cloth, DarkLeather, new Vector3(s * 0.038f, -0.07f, 0f));
                Wear(d, MeshKit.Box(new Vector3(0.012f, 0.05f, 0.012f)), Mat.Cloth, Straw, new Vector3(s * 0.01f, -0.155f, 0f), new Vector3(0f, 0f, s * 6f));
                Wear(d, MeshKit.Ball(0.005f, 5, 4), Mat.Dark, Ink, new Vector3(s * 0.009f, -0.022f, 0.024f));
            }
            Wear(d, MeshKit.Box(new Vector3(0.014f, 0.002f, 0.002f)), Mat.Dark, Ink, new Vector3(0f, -0.035f, 0.025f));
            for (int i = 0; i < 3; i++)
                Wear(d, MeshKit.Box(new Vector3(0.004f, 0.022f, 0.004f)), Mat.Cloth, Straw * 0.9f, new Vector3(-0.008f + i * 0.008f, 0.002f, 0f), new Vector3(0f, 0f, (i - 1) * 22f));
            Rod(d, new Vector3(0.04f, -0.06f, 0.03f), new Vector3(0.008f, -0.08f, 0.006f), 0.002f, 0.002f, Mat.Steel, new Color(0.75f, 0.75f, 0.78f), 4);
            Wear(d, MeshKit.Ball(0.007f, 6, 4), Mat.Cloth, Crimson * 1.4f, new Vector3(0.04f, -0.06f, 0.03f));
            Rod(d, new Vector3(-0.03f, -0.01f, 0.03f), new Vector3(-0.006f, -0.024f, 0.008f), 0.002f, 0.002f, Mat.Steel, new Color(0.75f, 0.75f, 0.78f), 4);
            Wear(d, MeshKit.Ball(0.007f, 6, 4), Mat.Cloth, Crimson * 1.4f, new Vector3(-0.03f, -0.01f, 0.03f));
        }

        private static void VialBandolier(Transform p)
        {
            Wear(p, MeshKit.Box(new Vector3(0.15f, 0.03f, 0.012f)), Mat.Leather, DarkLeather, new Vector3(0f, -0.012f, 0.004f));
            var colours = new[] { new Color(1f, 0.25f, 0.2f), new Color(0.3f, 0.5f, 1f), new Color(0.4f, 1f, 0.35f) };
            var vial = MeshKit.Lathe("tVial", new[] { new Vector2(0f, 0f), new Vector2(0.016f, 0.004f), new Vector2(0.017f, 0.04f), new Vector2(0.008f, 0.05f), new Vector2(0.007f, 0.065f), new Vector2(0f, 0.065f) }, 8);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 0.046f;
                Glow(p, vial, colours[i + 1] * 0.55f, new Vector3(x, -0.035f, 0.018f));
                Wear(p, MeshKit.Cylinder(0.008f, 0.009f, 0.014f, 6), Mat.Wood, new Color(0.62f, 0.45f, 0.3f), new Vector3(x, 0.03f, 0.018f));
                Wear(p, MeshKit.Box(new Vector3(0.04f, 0.012f, 0.006f)), Mat.Leather, DarkLeather, new Vector3(x, -0.012f, 0.037f));
            }
            foreach (float s in new[] { -1f, 1f })
                Wear(p, MeshKit.Box(new Vector3(0.012f, 0.012f, 0.008f)), Mat.Gold, Bronze, new Vector3(s * 0.075f, -0.012f, 0.012f));
        }

        private static void RosaryOfTeeth(Transform p)
        {
            var tooth = Cone("tTooth", 0.008f, 0.026f, 4);
            var bead = MeshKit.Ball(0.0065f, 6, 4);
            const int beads = 15;
            for (int i = 0; i < beads; i++)
            {
                float t = i / (float)(beads - 1);
                var at = new Vector3(Mathf.Lerp(-0.045f, 0.045f, t), -0.115f * Mathf.Sin(t * Mathf.PI), 0.006f);
                Wear(p, bead, Mat.Wood, DarkWood, at);
                if (i % 2 == 0) Wear(p, tooth, Mat.Bone, BoneCol, at + new Vector3(0f, -0.004f, 0.002f), new Vector3(180f, 0f, (t - 0.5f) * 40f));
            }
            Strap(p, new Vector3(0f, -0.12f, 0.006f), new Vector3(0f, -0.14f, 0.006f), 0.003f, 0.003f, Mat.Cloth, Cord);
            var cross = MeshKit.Pivot(p, "Cross", new Vector3(0f, -0.14f, 0.006f));
            Wear(cross, MeshKit.Box(new Vector3(0.012f, 0.06f, 0.008f)), Mat.Bone, BoneCol, new Vector3(0f, -0.03f, 0f));
            Wear(cross, MeshKit.Box(new Vector3(0.036f, 0.012f, 0.008f)), Mat.Bone, BoneCol, new Vector3(0f, -0.016f, 0f));
        }

        private static void FatPurse(Transform p)
        {
            Strap(p, Vector3.zero, new Vector3(0f, -0.045f, 0f), 0.01f, 0.006f, Mat.Leather, DarkLeather);
            Wear(p, MeshKit.Cylinder(0.018f, 0.027f, 0.026f, 8), Mat.Leather, Tan, new Vector3(0f, -0.07f, 0f));
            Wear(p, Ring(0.019f, 0.004f), Mat.Leather, DarkLeather, new Vector3(0f, -0.068f, 0f));
            Wear(p, MeshKit.Ball(0.06f, 10, 8), Mat.Leather, Tan, new Vector3(0f, -0.125f, 0f), default, new Vector3(1f, 1.1f, 0.85f));
            Wear(p, MeshKit.Box(new Vector3(0.004f, 0.1f, 0.004f)), Mat.Leather, DarkLeather, new Vector3(0f, -0.13f, 0.051f), new Vector3(-8f, 0f, 0f));
            for (int i = 0; i < 3; i++)
                Wear(p, MeshKit.Cylinder(0.014f, 0.014f, 0.004f, 8), Mat.Gold, Gilt, new Vector3(-0.01f + i * 0.01f, -0.043f + (i % 2) * 0.005f, 0.004f * i), new Vector3(70f, i * 40f, 0f));
            foreach (float s in new[] { -1f, 1f })
            {
                Wear(p, MeshKit.Box(new Vector3(0.006f, 0.035f, 0.006f)), Mat.Gold, Gilt, new Vector3(s * 0.012f, -0.205f, 0f), new Vector3(0f, 0f, s * 8f));
                Wear(p, MeshKit.Ball(0.008f, 6, 4), Mat.Gold, Gilt, new Vector3(s * 0.01f, -0.186f, 0f));
            }
        }

        private static void OrderPennon(Transform p)
        {
            Rod(p, new Vector3(0.1f, 0f, -0.02f), new Vector3(0.12f, 1.22f, -0.06f), 0.012f, 0.011f, Mat.Wood, DarkWood);
            Wear(p, Cone("tFinialTall", 0.018f, 0.07f, 4), Mat.Gold, Gilt, new Vector3(0.12f, 1.22f, -0.06f));
            Wear(p, MeshKit.Ball(0.017f, 6, 4), Mat.Gold, Gilt, new Vector3(0.12f, 1.22f, -0.06f));
            Wear(p, MeshKit.Box(new Vector3(0.3f, 0.016f, 0.016f)), Mat.Wood, DarkWood, new Vector3(0.12f, 1.16f, -0.06f));
            Wear(p, MeshKit.Box(new Vector3(0.26f, 0.36f, 0.008f)), Mat.Cloth, Crimson, new Vector3(0.12f, 0.97f, -0.068f));
            Wear(p, MeshKit.Box(new Vector3(0.26f, 0.03f, 0.011f)), Mat.Gold, Gilt, new Vector3(0.12f, 1.11f, -0.068f));
            foreach (float s in new[] { -1f, 1f })
            {
                Wear(p, MeshKit.Box(new Vector3(0.12f, 0.09f, 0.008f)), Mat.Cloth, Crimson, new Vector3(0.12f + s * 0.065f, 0.75f, -0.068f), new Vector3(0f, 0f, s * 7f));
                Wear(p, MeshKit.Box(new Vector3(0.026f, 0.13f, 0.004f)), Mat.Gold, Gilt, new Vector3(0.12f, 0.97f, -0.068f + s * 0.006f));
                Wear(p, MeshKit.Box(new Vector3(0.09f, 0.026f, 0.004f)), Mat.Gold, Gilt, new Vector3(0.12f, 1f, -0.068f + s * 0.006f));
            }
            Wear(p, MeshKit.Box(new Vector3(0.05f, 0.025f, 0.05f)), Mat.Leather, DarkLeather, new Vector3(0.102f, 0.25f, -0.025f));
        }

        private static void LanternPole(Transform p)
        {
            Rod(p, new Vector3(0.16f, -0.05f, -0.02f), new Vector3(-0.2f, 1.1f, -0.08f), 0.013f, 0.012f, Mat.Wood, DarkWood);
            var hook = new[] { new Vector3(-0.2f, 1.1f, -0.08f), new Vector3(-0.25f, 1.17f, -0.08f), new Vector3(-0.32f, 1.18f, -0.08f), new Vector3(-0.37f, 1.13f, -0.08f) };
            for (int i = 1; i < hook.Length; i++) Rod(p, hook[i - 1], hook[i], 0.009f, 0.008f, Mat.Steel, Iron, 5);
            Wear(p, MeshKit.Box(new Vector3(0.05f, 0.025f, 0.05f)), Mat.Leather, DarkLeather, new Vector3(0.07f, 0.24f, -0.035f), new Vector3(0f, 0f, 17f));
            var lamp = MeshKit.Pivot(p, "Lantern", hook[hook.Length - 1]);
            lamp.gameObject.AddComponent<RegaliaSwing>();
            Chain(lamp, Vector3.zero, new Vector3(0f, -0.06f, 0f), 0.009f, Mat.Steel, Iron);
            Wear(lamp, Ring(0.015f, 0.004f), Mat.Steel, Iron, new Vector3(0f, -0.068f, 0f), new Vector3(0f, 0f, 90f));
            Wear(lamp, MeshKit.Cylinder(0.05f, 0.02f, 0.03f, 6), Mat.Steel, Iron, new Vector3(0f, -0.105f, 0f));
            for (int i = 0; i < 4; i++)
                Wear(lamp, MeshKit.Box(new Vector3(0.008f, 0.1f, 0.008f)), Mat.Steel, Iron, new Vector3(0f, -0.155f, 0f) + Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * 0.042f);
            Wear(lamp, MeshKit.Cylinder(0.05f, 0.05f, 0.015f, 6), Mat.Steel, Iron, new Vector3(0f, -0.22f, 0f));
            Glow(lamp, MeshKit.Ball(0.032f, 8, 6), Fire * 0.7f, new Vector3(0f, -0.155f, 0f), default, new Vector3(1f, 1.3f, 1f));
        }

        private static void BoneTotem(Transform p)
        {
            Rod(p, new Vector3(-0.1f, 0.05f, -0.02f), new Vector3(-0.14f, 1.16f, -0.06f), 0.014f, 0.011f, Mat.Wood, new Color(0.6f, 0.52f, 0.4f));
            var skull = MeshKit.Pivot(p, "RamSkull", new Vector3(-0.14f, 1.2f, -0.06f));
            Wear(skull, MeshKit.Ball(0.05f, 10, 8), Mat.Bone, BoneCol, new Vector3(0f, 0.02f, 0f), default, new Vector3(0.85f, 0.9f, 1.1f));
            Wear(skull, MeshKit.Box(new Vector3(0.04f, 0.03f, 0.07f)), Mat.Bone, BoneCol, new Vector3(0f, -0.01f, 0.05f), new Vector3(12f, 0f, 0f));
            foreach (float s in new[] { -1f, 1f })
            {
                Wear(skull, MeshKit.Ball(0.012f, 6, 4), Mat.Dark, Ink, new Vector3(s * 0.025f, 0.03f, 0.038f));
                var horn = new[] { new Vector3(s * 0.035f, 0.05f, -0.01f), new Vector3(s * 0.08f, 0.075f, -0.04f), new Vector3(s * 0.115f, 0.035f, -0.05f), new Vector3(s * 0.115f, -0.02f, -0.02f), new Vector3(s * 0.085f, -0.045f, 0.02f) };
                for (int k = 1; k < horn.Length; k++) Rod(skull, horn[k - 1], horn[k], 0.02f - (k - 1) * 0.003f, 0.02f - k * 0.003f, Mat.Bone, Horn, 6);
            }
            for (int i = 0; i < 3; i++)
            {
                var top = new Vector3(-0.04f + i * 0.04f, -0.04f, 0f);
                Strap(skull, top, top + new Vector3(0f, -0.06f, 0f), 0.003f, 0.003f, Mat.Cloth, Cord);
                Wear(skull, MeshKit.Box(new Vector3(0.022f, 0.09f, 0.004f)), Mat.Cloth, Night, top + new Vector3(0f, -0.105f, 0f), new Vector3(0f, 0f, (i - 1) * 8f));
                Wear(skull, MeshKit.Ball(0.008f, 6, 4), Mat.Cloth, i == 1 ? Crimson * 1.3f : BoneCol, top + new Vector3(0f, -0.058f, 0f));
            }
            for (int i = 0; i < 4; i++)
                Wear(p, MeshKit.Ball(0.016f, 6, 4), i % 2 == 0 ? Mat.Bone : Mat.Cloth, i % 2 == 0 ? BoneCol : Crimson, new Vector3(-0.126f - i * 0.002f, 0.82f + i * 0.04f, -0.05f), default, new Vector3(1f, 0.7f, 1f));
        }

        private static void ScrollCase(Transform p)
        {
            var a = new Vector3(0.18f, 0.12f, -0.04f);
            var b = new Vector3(-0.2f, 0.68f, -0.04f);
            var dir = (b - a).normalized;
            Rod(p, a, b, 0.05f, 0.05f, Mat.Leather, Tan, 10);
            Rod(p, a - dir * 0.01f, a + dir * 0.04f, 0.055f, 0.055f, Mat.Gold, Gilt, 10);
            Rod(p, b - dir * 0.05f, b + dir * 0.01f, 0.055f, 0.055f, Mat.Gold, Gilt, 10);
            Wear(p, MeshKit.Ball(0.022f, 8, 6), Mat.Gold, Gilt, b + dir * 0.012f);
            foreach (float f in new[] { 0.3f, 0.7f })
            {
                var at = Vector3.Lerp(a, b, f);
                Rod(p, at - dir * 0.014f, at + dir * 0.014f, 0.056f, 0.056f, Mat.Leather, DarkLeather, 10);
            }
            Strap(p, b + dir * 0.012f, b + dir * 0.012f + new Vector3(0.01f, -0.08f, -0.02f), 0.006f, 0.006f, Mat.Cloth, RedCord);
        }

        private static void Spade(Transform p)
        {
            var bottom = new Vector3(-0.16f, -0.22f, -0.04f);
            var top = new Vector3(0.2f, 0.86f, -0.06f);
            var dir = (top - bottom).normalized;
            var perp = Vector3.Cross(dir, Vector3.forward).normalized;
            var haft = new Color(0.58f, 0.44f, 0.3f);
            Rod(p, bottom, top, 0.017f, 0.015f, Mat.Wood, haft);
            Rod(p, top - perp * 0.06f, top + perp * 0.06f, 0.015f, 0.015f, Mat.Wood, haft);
            Rod(p, bottom - dir * 0.01f, bottom + dir * 0.05f, 0.022f, 0.02f, Mat.Steel, Iron);
            var euler = Quaternion.FromToRotation(Vector3.up, dir).eulerAngles;
            Wear(p, MeshKit.Box(new Vector3(0.17f, 0.21f, 0.012f)), Mat.Steel, new Color(0.6f, 0.57f, 0.53f), bottom - dir * 0.11f, euler);
            Wear(p, MeshKit.Box(new Vector3(0.13f, 0.035f, 0.014f)), Mat.Steel, new Color(0.5f, 0.32f, 0.2f), bottom - dir * 0.21f, euler);
            Wear(p, MeshKit.Box(new Vector3(0.05f, 0.025f, 0.05f)), Mat.Leather, DarkLeather, Vector3.Lerp(bottom, top, 0.45f), euler);
        }

        private static void ShrineBell(Transform p)
        {
            Rod(p, new Vector3(0f, 0.3f, -0.02f), new Vector3(0f, 1.08f, -0.05f), 0.014f, 0.012f, Mat.Wood, DarkWood);
            var arch = new[] { new Vector3(-0.1f, 1f, -0.05f), new Vector3(-0.075f, 1.1f, -0.05f), new Vector3(0f, 1.135f, -0.05f), new Vector3(0.075f, 1.1f, -0.05f), new Vector3(0.1f, 1f, -0.05f) };
            for (int i = 1; i < arch.Length; i++) Rod(p, arch[i - 1], arch[i], 0.012f, 0.012f, Mat.Wood, DarkWood);
            Wear(p, MeshKit.Box(new Vector3(0.22f, 0.014f, 0.014f)), Mat.Wood, DarkWood, new Vector3(0f, 1f, -0.05f));
            foreach (float s in new[] { -1f, 1f })
                Wear(p, MeshKit.Box(new Vector3(0.15f, 0.012f, 0.09f)), Mat.Wood, WoodCol, new Vector3(s * 0.06f, 1.17f, -0.05f), new Vector3(0f, 0f, -s * 25f));
            Wear(p, MeshKit.Box(new Vector3(0.008f, 0.05f, 0.008f)), Mat.Gold, Gilt, new Vector3(0f, 1.225f, -0.05f));
            Wear(p, MeshKit.Box(new Vector3(0.028f, 0.008f, 0.008f)), Mat.Gold, Gilt, new Vector3(0f, 1.232f, -0.05f));
            var bell = MeshKit.Pivot(p, "Bell", new Vector3(0f, 1.11f, -0.05f));
            bell.gameObject.AddComponent<RegaliaSwing>();
            Wear(bell, BellMesh, Mat.Gold, Bronze, new Vector3(0f, -0.1f, 0f), default, Vector3.one * 0.95f);
            Wear(bell, Ring(0.048f, 0.006f), Mat.Gold, Bronze * 0.85f, new Vector3(0f, -0.1f, 0f));
            Strap(bell, new Vector3(0f, -0.09f, 0f), new Vector3(0f, -0.17f, 0f), 0.006f, 0.006f, Mat.Cloth, RedCord);
            Wear(bell, MeshKit.Ball(0.014f, 6, 4), Mat.Cloth, Crimson, new Vector3(0f, -0.178f, 0f), default, new Vector3(1f, 1.4f, 1f));
        }

        private static void Epaulette(Transform p)
        {
            Wear(p, MeshKit.Ball(0.08f, 10, 6), Mat.Leather, DarkLeather, Vector3.zero, new Vector3(0f, 0f, 20f), new Vector3(1.2f, 0.45f, 1.1f));
            for (int i = 0; i < 6; i++)
            {
                float z = -0.07f + i * 0.028f;
                var dir = new Vector3(-0.85f, -0.35f - Mathf.Abs(i - 2.5f) * 0.05f, (i - 2.5f) * 0.1f).normalized;
                var from = new Vector3(-0.02f, 0.03f, z);
                Rod(p, from, from + dir * 0.13f, 0.011f, 0.009f, Mat.Bone, BoneCol, 5);
                Wear(p, MeshKit.Ball(0.013f, 6, 4), Mat.Bone, BoneCol, from + dir * 0.13f);
            }
            Wear(p, MeshKit.Ball(0.04f, 8, 6), Mat.Bone, BoneCol, new Vector3(-0.03f, 0.06f, 0f), default, new Vector3(0.9f, 0.9f, 1.05f));
            foreach (float s in new[] { -1f, 1f })
                Wear(p, MeshKit.Ball(0.009f, 6, 4), Mat.Dark, Ink, new Vector3(-0.064f, 0.064f, s * 0.014f));
            Wear(p, MeshKit.Box(new Vector3(0.012f, 0.012f, 0.024f)), Mat.Bone, BoneCol * 0.9f, new Vector3(-0.065f, 0.038f, 0f));
        }

        private static void ShoulderShrine(Transform p)
        {
            var s = MeshKit.Pivot(p, "Shrine", new Vector3(0f, 0.05f, 0f));
            Wear(s, MeshKit.Box(new Vector3(0.1f, 0.015f, 0.08f)), Mat.Wood, DarkWood, Vector3.zero);
            Wear(s, MeshKit.Box(new Vector3(0.1f, 0.13f, 0.012f)), Mat.Wood, WoodCol, new Vector3(0f, 0.07f, -0.035f));
            foreach (float side in new[] { -1f, 1f })
            {
                Wear(s, MeshKit.Box(new Vector3(0.012f, 0.13f, 0.07f)), Mat.Wood, WoodCol, new Vector3(side * 0.05f, 0.07f, 0f));
                Wear(s, MeshKit.Box(new Vector3(0.075f, 0.012f, 0.09f)), Mat.Wood, DarkWood, new Vector3(side * 0.028f, 0.152f, 0f), new Vector3(0f, 0f, -side * 35f));
            }
            Wear(s, MeshKit.Box(new Vector3(0.008f, 0.035f, 0.008f)), Mat.Gold, Gilt, new Vector3(0f, 0.19f, 0f));
            Wear(s, MeshKit.Box(new Vector3(0.022f, 0.008f, 0.008f)), Mat.Gold, Gilt, new Vector3(0f, 0.196f, 0f));
            var stone = new Color(0.86f, 0.84f, 0.8f);
            Wear(s, MeshKit.Cylinder(0.02f, 0.014f, 0.07f, 8), Mat.Marble, stone, new Vector3(-0.01f, 0.008f, -0.012f));
            Wear(s, MeshKit.Ball(0.012f, 6, 4), Mat.Marble, stone, new Vector3(-0.01f, 0.088f, -0.012f));
            Wear(s, Ring(0.016f, 0.0025f), Mat.Gold, Gilt, new Vector3(-0.01f, 0.094f, -0.022f), new Vector3(90f, 0f, 0f));
            Wear(s, MeshKit.Cylinder(0.007f, 0.006f, 0.035f, 6), Mat.Cloth, Wax, new Vector3(0.028f, 0.008f, 0.02f));
            Glow(s, MeshKit.Ball(0.008f, 6, 4), Fire, new Vector3(0.028f, 0.054f, 0.02f), default, new Vector3(0.8f, 1.6f, 0.8f));
            Wear(p, MeshKit.Box(new Vector3(0.03f, 0.012f, 0.2f)), Mat.Leather, DarkLeather, new Vector3(0.02f, 0.035f, 0f));
        }

        private static void RavenCharm(Transform chest)
        {
            var c = MeshKit.Pivot(chest, "Raven", new Vector3(-0.1f, 0.1f, -0.012f), new Vector3(0f, 0f, 10f));
            for (int i = 0; i < 4; i++)
            {
                float a = -30f + i * 20f;
                var q = Quaternion.Euler(0f, 0f, a);
                Wear(c, MeshKit.Box(new Vector3(0.018f, 0.1f, 0.004f)), Mat.Cloth, Night, q * new Vector3(0f, 0.05f, 0f) + new Vector3(0f, 0.01f, -0.006f), new Vector3(0f, 0f, a));
            }
            Wear(c, MeshKit.Ball(0.022f, 8, 6), Mat.Bone, BoneCol, Vector3.zero, default, new Vector3(0.9f, 0.9f, 1.2f));
            Wear(c, Cone("tBeak", 0.012f, 0.06f, 4), Mat.Bone, BoneCol, new Vector3(0f, -0.008f, 0.018f), new Vector3(150f, 0f, 0f), new Vector3(1f, 1f, 0.7f));
            foreach (float s in new[] { -1f, 1f })
                Wear(c, MeshKit.Ball(0.006f, 5, 4), Mat.Dark, Ink, new Vector3(s * 0.014f, 0.005f, 0.012f));
            Wear(c, MeshKit.Ball(0.008f, 6, 4), Mat.Cloth, Crimson * 1.4f, new Vector3(0f, -0.03f, 0.004f));
            Strap(c, new Vector3(0f, 0.02f, -0.004f), new Vector3(0.02f, 0.11f, -0.02f), 0.004f, 0.004f, Mat.Cloth, Cord);
        }

        private static void AbyssalEye(Transform chest)
        {
            foreach (float s in new[] { -1f, 1f })
                Strap(chest, new Vector3(s * 0.085f, 0.2f, -0.06f), new Vector3(0f, 0.005f, 0f), 0.004f, 0.004f, Mat.Cloth, Night);
            Wear(chest, Ring(0.008f, 0.002f), Mat.Obsidian, Abyss, new Vector3(0f, 0.002f, 0f), new Vector3(90f, 0f, 0f));
            Wear(chest, Ring(0.032f, 0.008f), Mat.Obsidian, Abyss, new Vector3(0f, -0.04f, 0f), new Vector3(90f, 0f, 0f));
            Glow(chest, MeshKit.Ball(0.026f, 10, 8), VoidFire * 0.9f, new Vector3(0f, -0.04f, 0f), default, new Vector3(1f, 1f, 0.55f));
            Wear(chest, MeshKit.Box(new Vector3(0.006f, 0.03f, 0.004f)), Mat.Dark, Ink, new Vector3(0f, -0.04f, 0.015f));
            var claw = Cone("tClaw", 0.006f, 0.024f, 4);
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f;
                var dir = Quaternion.Euler(0f, 0f, a) * Vector3.up;
                Wear(chest, claw, Mat.Obsidian, Abyss, new Vector3(0f, -0.04f, 0.006f) + dir * 0.042f, new Vector3(0f, 0f, a + 180f));
            }
        }

        private static void Sunburst(Transform chest)
        {
            foreach (float s in new[] { -1f, 1f })
                Chain(chest, new Vector3(s * 0.085f, 0.2f, -0.06f), new Vector3(0f, 0.005f, 0f), 0.008f, Mat.Gold, Gilt);
            var centre = new Vector3(0f, -0.035f, 0f);
            Wear(chest, MeshKit.Cylinder(0.035f, 0.035f, 0.008f, 12), Mat.Gold, Gilt, centre, new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f, len = i % 2 == 0 ? 0.035f : 0.022f;
                var dir = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad), 0f);
                Wear(chest, MeshKit.Box(new Vector3(0.008f, len, 0.004f)), Mat.Gold, Gilt, centre + new Vector3(0f, 0f, 0.004f) + dir * (0.035f + len * 0.5f), new Vector3(0f, 0f, -a));
            }
            Glow(chest, MeshKit.Cylinder(0.016f, 0.016f, 0.004f, 10), HolyFire, centre + new Vector3(0f, 0f, 0.008f), new Vector3(90f, 0f, 0f));
        }

        private static void FangNecklace(Transform chest)
        {
            var a = new Vector3(-0.12f, 0.18f, -0.07f);
            var mid = new Vector3(0f, 0.02f, 0.01f);
            var b = new Vector3(0.12f, 0.18f, -0.07f);
            Vector3 At(float t) => (1f - t) * (1f - t) * a + 2f * (1f - t) * t * mid + t * t * b;
            const int segments = 10;
            for (int i = 0; i < segments; i++) Rod(chest, At(i / (float)segments), At((i + 1f) / segments), 0.003f, 0.003f, Mat.Cloth, DarkLeather, 4);
            var fang = Cone("tFang", 0.01f, 0.05f, 4);
            for (int i = 1; i <= 9; i++)
            {
                float t = i / 10f;
                var at = At(t);
                float size = i == 5 ? 1.45f : 1f - Mathf.Abs(i - 5) * 0.06f;
                Wear(chest, fang, Mat.Bone, BoneCol, at, new Vector3(180f, 0f, (t - 0.5f) * 40f), Vector3.one * size);
                if (i % 2 == 0) Wear(chest, MeshKit.Ball(0.007f, 6, 4), Mat.Cloth, Crimson * 1.3f, At(t + 0.05f));
            }
        }

        private static void TallyDoll(Transform p)
        {
            Strap(p, Vector3.zero, new Vector3(0f, -0.04f, 0f), 0.006f, 0.006f, Mat.Cloth, Cord);
            Wear(p, Cone("tDollCoat", 0.036f, 0.1f, 8), Mat.Cloth, TallyCoat, new Vector3(0f, -0.165f, 0f));
            Wear(p, MeshKit.Cylinder(0.024f, 0.024f, 0.008f, 8), Mat.Cloth, Crimson, new Vector3(0f, -0.11f, 0f));
            Wear(p, MeshKit.Ball(0.018f, 8, 6), Mat.Bone, BoneCol, new Vector3(0f, -0.062f, 0f));
            Wear(p, MeshKit.Ball(0.022f, 8, 6), Mat.Cloth, TallyLinen, new Vector3(0f, -0.047f, -0.002f), default, new Vector3(1f, 0.78f, 1f));
            Wear(p, MeshKit.Ball(0.005f, 5, 3), Mat.Gold, Gilt, new Vector3(0f, -0.046f, 0.021f));
            Wear(p, Cone("tDollBeard", 0.011f, 0.03f, 5), Mat.Cloth, new Color(0.6f, 0.58f, 0.52f), new Vector3(0f, -0.072f, 0.012f), new Vector3(180f, 0f, 0f));
            foreach (float s in new[] { -1f, 1f })
                Glow(p, MeshKit.Ball(0.0035f, 5, 3), LanternGreen * 1.6f, new Vector3(s * 0.007f, -0.061f, 0.016f));
            Rod(p, new Vector3(0.02f, -0.1f, 0f), new Vector3(0.042f, -0.135f, 0.004f), 0.005f, 0.004f, Mat.Cloth, TallyCoat, 4);
            Wear(p, MeshKit.Cylinder(0.009f, 0.009f, 0.004f, 6), Mat.Steel, Iron, new Vector3(0.044f, -0.14f, 0.004f));
            Glow(p, MeshKit.Ball(0.008f, 6, 4), LanternGreen * 1.2f, new Vector3(0.044f, -0.152f, 0.004f), default, new Vector3(1f, 1.3f, 1f));
        }

        private static void TallySticks(Transform p)
        {
            for (int i = 0; i < 7; i++)
            {
                float x = -0.06f + i * 0.02f, lean = (i - 3) * 0.012f, top = 0.72f + (i % 3) * 0.035f;
                var a = new Vector3(x, 0.16f, -0.03f - (i % 2) * 0.012f);
                var b = new Vector3(x + lean, top, -0.05f - (i % 2) * 0.012f);
                Rod(p, a, b, 0.009f, 0.008f, Mat.Wood, i % 2 == 0 ? WoodCol : Straw * 0.8f, 5);
                for (int n = 0; n < 4; n++)
                {
                    float t = 0.45f + n * 0.12f;
                    Wear(p, MeshKit.Box(new Vector3(0.019f, 0.004f, 0.004f)), Mat.Dark, Ink, Vector3.Lerp(a, b, t) + new Vector3(0f, 0f, -0.009f));
                }
            }
            foreach (float y in new[] { 0.3f, 0.58f })
                Wear(p, MeshKit.Box(new Vector3(0.17f, 0.022f, 0.045f)), Mat.Leather, DarkLeather, new Vector3(0f, y, -0.045f));
            Strap(p, new Vector3(0.02f, 0.58f, -0.07f), new Vector3(0.03f, 0.5f, -0.075f), 0.004f, 0.004f, Mat.Cloth, RedCord);
            Wear(p, MeshKit.Box(new Vector3(0.05f, 0.065f, 0.004f)), Mat.Cloth, Parchment, new Vector3(0.032f, 0.46f, -0.077f), new Vector3(0f, 0f, -8f));
            Wear(p, MeshKit.Box(new Vector3(0.03f, 0.004f, 0.002f)), Mat.Dark, Ink, new Vector3(0.032f, 0.47f, -0.08f), new Vector3(0f, 0f, -8f));
            Strap(p, new Vector3(-0.16f, 0.62f, 0.02f), new Vector3(0.16f, 0.12f, 0.02f), 0.022f, 0.008f, Mat.Leather, DarkLeather);
        }

        private static void LedgerLantern(Transform chest)
        {
            foreach (float s in new[] { -1f, 1f })
                Chain(chest, new Vector3(s * 0.085f, 0.2f, -0.06f), new Vector3(0f, 0.01f, 0f), 0.008f, Mat.Steel, Iron);
            var lamp = MeshKit.Pivot(chest, "Lantern", new Vector3(0f, -0.005f, 0.012f));
            Wear(lamp, Ring(0.01f, 0.003f), Mat.Steel, Iron, new Vector3(0f, 0.004f, 0f), new Vector3(0f, 0f, 90f));
            Wear(lamp, MeshKit.Cylinder(0.032f, 0.012f, 0.02f, 6), Mat.Steel, Iron, new Vector3(0f, -0.022f, 0f));
            for (int i = 0; i < 4; i++)
                Wear(lamp, MeshKit.Box(new Vector3(0.005f, 0.06f, 0.005f)), Mat.Steel, Iron, new Vector3(0f, -0.055f, 0f) + Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * 0.026f);
            Wear(lamp, MeshKit.Cylinder(0.032f, 0.032f, 0.01f, 6), Mat.Steel, Iron, new Vector3(0f, -0.09f, 0f));
            Glow(lamp, MeshKit.Ball(0.02f, 8, 6), LanternGreen * 1.1f, new Vector3(0f, -0.055f, 0f), default, new Vector3(1f, 1.3f, 1f));
            Wear(lamp, MeshKit.Box(new Vector3(0.03f, 0.04f, 0.006f)), Mat.Leather, DarkLeather, new Vector3(0.04f, -0.07f, 0.004f), new Vector3(0f, 0f, 12f));
        }

        private static Mesh BellMesh => MeshKit.Lathe("tBell", new[] { new Vector2(0.05f, 0f), new Vector2(0.045f, 0.012f), new Vector2(0.034f, 0.04f), new Vector2(0.03f, 0.07f), new Vector2(0.018f, 0.085f), new Vector2(0f, 0.088f) }, 10);
    }
}
