using UnityEngine;
using static Deepbound.Art.Dressing;

namespace Deepbound.Art
{
    public static partial class ActGarb
    {
        private static void Court(HumanoidRig rig, CharacterArt.SkeletonKind kind, System.Random r)
        {
            switch (kind)
            {
                case CharacterArt.SkeletonKind.Warrior: KnightWarrior(rig); break;
                case CharacterArt.SkeletonKind.Archer: CavalierArcher(rig); break;
                case CharacterArt.SkeletonKind.Ghoul: JesterGhoul(rig); break;
                case CharacterArt.SkeletonKind.Brute: HeadsmanBrute(rig, r); break;
                case CharacterArt.SkeletonKind.Shieldbearer: PaviseShieldbearer(rig); break;
                case CharacterArt.SkeletonKind.Necromancer: AstrologerNecromancer(rig); break;
            }
        }

        private static void KnightWarrior(HumanoidRig rig)
        {
            Bones(rig, CourtBone);
            BareHead(rig);
            StripKit(rig);
            var h = rig.Head;
            Wear(h, MeshKit.Lathe("garbArmet", new[] { new Vector2(0.15f, 0.01f), new Vector2(0.162f, 0.12f), new Vector2(0.142f, 0.22f), new Vector2(0.08f, 0.285f), new Vector2(0f, 0.3f) }, 12), Mat.Steel, Silver, Vector3.zero);
            Wear(h, MeshKit.Lathe("garbVisor", new[] { new Vector2(0.11f, 0f), new Vector2(0f, 0.12f) }, 4), Mat.Steel, Silver * 0.92f, new Vector3(0f, 0.1f, 0.12f), new Vector3(90f, 45f, 0f), new Vector3(1.15f, 1f, 0.7f));
            Wear(h, MeshKit.Box(new Vector3(0.17f, 0.02f, 0.03f)), Mat.Dark, Pitch, new Vector3(0f, 0.185f, 0.15f));
            Wear(h, MeshKit.Cylinder(0.165f, 0.165f, 0.022f, 12), Mat.Gold, Tarnish, new Vector3(0f, 0.02f, 0f));
            Wear(h, MeshKit.Box(new Vector3(0.022f, 0.16f, 0.25f)), Mat.Gold, Tarnish, new Vector3(0f, 0.25f, -0.01f));
            Eyes(rig, new Vector3(-0.04f, 0.185f, 0.162f), new Vector3(0.04f, 0.185f, 0.162f));
            var plume = MeshKit.Pivot(Hat(rig), "Plume", new Vector3(0f, 0.31f, -0.05f), new Vector3(-30f, 0f, 0f));
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 13f;
                Wear(plume, MeshKit.Box(new Vector3(0.05f, 0.4f - Mathf.Abs(i - 3) * 0.05f, 0.014f)), Mat.Cloth, i % 2 == 0 ? Velvet * 1.3f : Linen,
                    Quaternion.Euler(-a * 0.4f, 0f, a) * new Vector3(0f, 0.19f, 0f), new Vector3(-a * 0.4f, 0f, a));
            }
            Wear(plume, MeshKit.Cylinder(0.03f, 0.025f, 0.06f, 8), Mat.Gold, Tarnish, Vector3.zero);

            var t = rig.Torso;
            Wear(t, MeshKit.Lathe("garbCuirass", new[] { new Vector2(0.18f, 0.12f), new Vector2(0.225f, 0.28f), new Vector2(0.25f, 0.46f), new Vector2(0.22f, 0.6f), new Vector2(0.12f, 0.66f) }, 12), Mat.Steel, Silver, Vector3.zero, default, new Vector3(1f, 1f, 0.85f));
            Wear(t, MeshKit.Box(new Vector3(0.03f, 0.46f, 0.03f)), Mat.Gold, Tarnish, new Vector3(0f, 0.38f, 0.2f), new Vector3(-6f, 0f, 0f));
            for (int k = 0; k < 3; k++)
                Wear(t, MeshKit.Lathe("garbFauld" + k, new[] { new Vector2(0.2f + k * 0.02f, 0f), new Vector2(0.23f + k * 0.02f, -0.07f) }, 12), Mat.Steel, k == 0 ? Tarnish : Silver, new Vector3(0f, 0.13f - k * 0.06f, 0f), default, new Vector3(1f, 1f, 0.85f));
            foreach (float side in Sides)
            {
                var arm = Arm(rig, side);
                Wear(arm, MeshKit.Lathe("pauldron", new[] { new Vector2(0.17f, -0.1f), new Vector2(0.16f, 0f), new Vector2(0.12f, 0.08f), new Vector2(0f, 0.11f) }, 8), Mat.Steel, Silver, new Vector3(side * 0.02f, 0.02f, 0f), new Vector3(0f, 0f, -18f * side), Vector3.one * 0.85f);
                Wear(arm, MeshKit.Cylinder(0.146f, 0.146f, 0.02f, 8), Mat.Gold, Tarnish, new Vector3(side * 0.01f, -0.065f, 0f), new Vector3(0f, 0f, -18f * side));
            }

            var grip = Grip(rig);
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -0.6f, 0f), new Vector3(0f, 1.16f, 0f), 0.02f, 0.02f, Mat.Wood, Ebony, 6);
            Wear(grip, MeshKit.Box(new Vector3(0.26f, 0.2f, 0.014f)), Mat.Steel, Silver, new Vector3(0.13f, 0.98f, 0f));
            Wear(grip, MeshKit.Box(new Vector3(0.05f, 0.3f, 0.016f)), Mat.Steel, Silver * 1.08f, new Vector3(0.26f, 0.98f, 0f));
            foreach (float y in Sides)
                Wear(grip, MeshKit.Box(new Vector3(0.09f, 0.04f, 0.015f)), Mat.Steel, Silver, new Vector3(0.24f, 0.98f + y * 0.13f, 0f), new Vector3(0f, 0f, y * 30f));
            Wear(grip, Cone("garbBeak", 0.025f, 0.15f), Mat.Steel, Silver, new Vector3(-0.02f, 0.98f, 0f), new Vector3(0f, 0f, 90f));
            Wear(grip, MeshKit.Lathe("garbHalberdTop", new[] { new Vector2(0.03f, 0f), new Vector2(0.025f, 0.08f), new Vector2(0f, 0.3f) }, 4), Mat.Steel, Silver, new Vector3(0f, 1.1f, 0f));
            Wear(grip, MeshKit.Cylinder(0.03f, 0.03f, 0.08f, 8), Mat.Gold, Tarnish, new Vector3(0f, 0.86f, 0f));
            Wear(grip, MeshKit.Box(new Vector3(0.05f, 0.03f, 0.14f)), Mat.Cloth, Velvet * 1.2f, new Vector3(0f, 0.84f, 0.08f));
        }

        private static void CavalierArcher(HumanoidRig rig)
        {
            Bones(rig, CourtBone);
            BareHead(rig);
            StripKit(rig);
            var t = rig.Torso;
            Strip(t, "Mantle");
            var felt = new Color(0.12f, 0.1f, 0.1f);
            var hat = MeshKit.Pivot(Hat(rig), "Cavalier", new Vector3(0f, 0.21f, -0.01f), new Vector3(-6f, 0f, 0f));
            var half = MeshKit.Lathe("garbHalfBrim", new[] { new Vector2(0.3f, 0f), new Vector2(0.13f, 0.01f) }, 10, true, 180f);
            Wear(hat, half, Mat.Cloth, felt, Vector3.zero, new Vector3(0f, 0f, 62f));
            Wear(hat, half, Mat.Cloth, felt, Vector3.zero, new Vector3(0f, 180f, 6f));
            Wear(hat, MeshKit.Lathe("garbCavCrown", new[] { new Vector2(0.14f, 0f), new Vector2(0.145f, 0.1f), new Vector2(0.12f, 0.16f), new Vector2(0f, 0.17f) }, 12), Mat.Cloth, felt * 1.2f, Vector3.zero);
            Wear(hat, MeshKit.Cylinder(0.147f, 0.147f, 0.03f, 12), Mat.Gold, Tarnish, new Vector3(0f, 0.02f, 0f));
            var plume = MeshKit.Pivot(hat, "Plume", new Vector3(-0.12f, 0.08f, 0f), new Vector3(-50f, 0f, 35f));
            for (int k = 0; k < 4; k++)
                Wear(plume, MeshKit.Box(new Vector3(0.08f - k * 0.012f, 0.16f, 0.012f)), Mat.Cloth, k % 2 == 0 ? Linen : Ochre, new Vector3(-k * 0.035f, 0.08f + k * 0.14f, -k * 0.01f), new Vector3(0f, 0f, k * 14f));

            Wear(t, MeshKit.Lathe("garbRuff", new[] { new Vector2(0.06f, 0f), new Vector2(0.22f, 0.02f), new Vector2(0.07f, 0.045f), new Vector2(0.22f, 0.07f), new Vector2(0.06f, 0.095f) }, 18), Mat.Cloth, Linen, new Vector3(0f, 0.58f, 0f), default, new Vector3(1f, 1f, 0.9f));
            Wear(t, MeshKit.Lathe("garbDoublet", new[] { new Vector2(0.16f, 0.05f), new Vector2(0.2f, 0.22f), new Vector2(0.215f, 0.42f), new Vector2(0.17f, 0.57f) }, 12), Mat.Cloth, Velvet * 0.9f, Vector3.zero, default, new Vector3(1f, 1f, 0.85f));
            for (int k = 0; k < 5; k++)
                Wear(t, MeshKit.Ball(0.016f, 6, 4), Mat.Gold, Tarnish, new Vector3(0f, 0.12f + k * 0.09f, 0.178f + Mathf.Sin(k * 0.7f) * 0.01f));
            Strap(t, new Vector3(-0.17f, 0.56f, 0.12f), new Vector3(0.16f, 0.06f, 0.15f), 0.04f, 0.012f, Mat.Gold, Tarnish);
            foreach (float side in Sides)
            {
                var arm = Arm(rig, side);
                Wear(arm, MeshKit.Ball(0.09f, 10, 8), Mat.Cloth, Velvet, new Vector3(side * 0.01f, -0.12f, 0f), default, new Vector3(1f, 1.35f, 1f));
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 60f;
                    Wear(arm, MeshKit.Box(new Vector3(0.014f, 0.17f, 0.012f)), Mat.Cloth, Ochre, new Vector3(side * 0.01f, -0.12f, 0f) + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.088f, new Vector3(0f, a, 0f));
                }
                Wear(arm, MeshKit.Lathe("garbCuff", new[] { new Vector2(0.04f, 0f), new Vector2(0.085f, 0.05f) }, 10), Mat.Cloth, Linen, new Vector3(0f, -0.6f, 0f));
            }

            var bow = Bow(rig);
            if (bow == null) return;
            const float radius = 0.46f, step = 13f;
            Vector3 Along(float deg) => new Vector3(0f, Mathf.Sin(deg * Mathf.Deg2Rad) * radius, -(1f - Mathf.Cos(deg * Mathf.Deg2Rad)) * radius);
            for (int i = -3; i <= 3; i++)
            {
                Wear(bow, MeshKit.Box(new Vector3(0.03f, 0.12f, 0.035f)), Mat.Wood, Ebony, Along(i * step), new Vector3(-i * step, 0f, 0f));
                if (i != 0) Wear(bow, MeshKit.Cylinder(0.024f, 0.024f, 0.02f, 8), Mat.Gold, Tarnish, Along(i * step + step * 0.5f * Mathf.Sign(i)), new Vector3(-(i * step + step * 0.5f * Mathf.Sign(i)), 0f, 0f));
            }
            foreach (float s in Sides)
            {
                var end = Along(s * 3.5f * step);
                Wear(bow, MeshKit.Box(new Vector3(0.026f, 0.12f, 0.03f)), Mat.Wood, Ebony, end + new Vector3(0f, s * 0.045f, 0.035f), new Vector3(s * 40f, 0f, 0f));
                Wear(bow, MeshKit.Ball(0.024f, 6, 4), Mat.Gold, Tarnish, end + new Vector3(0f, s * 0.09f, 0.075f));
            }
            Wear(bow, MeshKit.Cylinder(0.03f, 0.03f, 0.1f, 8), Mat.Gold, Tarnish, Vector3.zero);
            var top = Along(3.5f * step);
            Wear(bow, MeshKit.Box(new Vector3(0.006f, top.y * 2f, 0.006f)), Mat.Cloth, Linen, new Vector3(0f, 0f, top.z));
        }

        private static void JesterGhoul(HumanoidRig rig)
        {
            Skin(rig, new Color(0.62f, 0.6f, 0.48f), new Color(0.36f, 0.32f, 0.24f), ClawDark);
            BareHead(rig);
            Recolour(rig.Torso, Velvet * 0.8f, "Hide", "Hump");
            var h = rig.Head;
            var cap = MeshKit.Lathe("garbCapHalf", new[] { new Vector2(0.15f, 0f), new Vector2(0.15f, 0.06f), new Vector2(0.12f, 0.15f), new Vector2(0f, 0.2f) }, 8, true, 180f);
            Wear(h, cap, Mat.Cloth, Velvet, new Vector3(0f, 0.11f, -0.01f), default, new Vector3(0.95f, 1f, 1.1f));
            Wear(h, cap, Mat.Cloth, Ochre, new Vector3(0f, 0.11f, -0.01f), new Vector3(0f, 180f, 0f), new Vector3(0.95f, 1f, 1.1f));
            Wear(h, MeshKit.Cylinder(0.152f, 0.152f, 0.03f, 12), Mat.Gold, Tarnish, new Vector3(0f, 0.12f, -0.01f), default, new Vector3(0.95f, 1f, 1.1f));
            var hat = Hat(rig);
            var tips = new[] { (dir: -1f, col: Velvet * 1.2f), (dir: 0f, col: Linen), (dir: 1f, col: Ochre) };
            foreach (var (dir, col) in tips)
            {
                var pts = dir == 0f
                    ? new[] { new Vector3(0f, 0.27f, -0.03f), new Vector3(0f, 0.39f, -0.1f), new Vector3(0f, 0.42f, -0.22f), new Vector3(0f, 0.35f, -0.3f), new Vector3(0f, 0.25f, -0.31f) }
                    : new[] { new Vector3(dir * 0.07f, 0.26f, -0.01f), new Vector3(dir * 0.17f, 0.36f, -0.03f), new Vector3(dir * 0.28f, 0.37f, -0.05f), new Vector3(dir * 0.35f, 0.28f, -0.06f), new Vector3(dir * 0.36f, 0.18f, -0.05f) };
                for (int k = 1; k < pts.Length; k++) Rod(hat, pts[k - 1], pts[k], 0.05f - (k - 1) * 0.01f, 0.05f - k * 0.01f + 0.003f, Mat.Cloth, col, 8);
                var bell = pts[pts.Length - 1] - new Vector3(0f, 0.03f, 0f);
                Wear(hat, MeshKit.Ball(0.03f, 8, 6), Mat.Gold, Tarnish, bell);
                Wear(hat, MeshKit.Box(new Vector3(0.04f, 0.006f, 0.032f)), Mat.Dark, Pitch, bell - new Vector3(0f, 0.012f, 0f));
            }

            var t = rig.Torso;
            var tunic = MeshKit.Lathe("garbMotley", new[] { new Vector2(0.17f, -0.02f), new Vector2(0.2f, 0.18f), new Vector2(0.21f, 0.4f), new Vector2(0.17f, 0.56f), new Vector2(0.1f, 0.62f) }, 8, true, 180f);
            Wear(t, tunic, Mat.Cloth, Ochre, Vector3.zero, default, new Vector3(1.05f, 1f, 0.95f));
            Wear(t, tunic, Mat.Cloth, Velvet, Vector3.zero, new Vector3(0f, 180f, 0f), new Vector3(1.05f, 1f, 0.95f));
            for (int row = 0; row < 3; row++)
                for (int col = -1; col <= 1; col++)
                    Wear(t, MeshKit.Box(new Vector3(0.07f, 0.07f, 0.01f)), Mat.Cloth, (row + col) % 2 == 0 ? Velvet * 1.2f : Ochre * 1.1f, new Vector3(col * 0.09f, 0.18f + row * 0.11f, 0.205f - Mathf.Abs(col) * 0.02f), new Vector3(0f, col * 18f, 45f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f;
                Wear(t, Cone("garbDag", 0.04f, 0.1f), Mat.Cloth, i % 2 == 0 ? Velvet : Ochre, new Vector3(0f, -0.01f, 0f) + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.18f, new Vector3(180f, a, 0f), new Vector3(1f, 1f, 0.4f));
            }
            for (int i = 0; i < 14; i++)
            {
                float a = i * 360f / 14f;
                Wear(t, MeshKit.Box(new Vector3(0.05f, 0.035f, 0.1f)), Mat.Cloth, Linen, new Vector3(0f, 0.62f, 0f) + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.15f, new Vector3(i % 2 == 0 ? 20f : -20f, a, 0f));
            }

            Strip(rig.ArmR, "Claw0", "Claw1", "Claw2");
            var grip = Grip(rig);
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -0.12f, 0f), new Vector3(0f, 0.44f, 0f), 0.014f, 0.014f, Mat.Wood, Ebony, 6);
            Wear(grip, MeshKit.Ball(0.055f, 8, 6), Mat.Bone, CourtBone, new Vector3(0f, 0.52f, 0f), default, new Vector3(0.9f, 1f, 1f));
            Wear(grip, MeshKit.Lathe("garbMiniRuff", new[] { new Vector2(0.02f, 0f), new Vector2(0.07f, 0.01f), new Vector2(0.02f, 0.025f) }, 12), Mat.Cloth, Linen, new Vector3(0f, 0.45f, 0f));
            foreach (float x in Sides)
            {
                Rod(grip, new Vector3(x * 0.02f, 0.56f, 0f), new Vector3(x * 0.08f, 0.6f, 0f), 0.02f, 0.012f, Mat.Cloth, x < 0 ? Velvet : Ochre, 6);
                Wear(grip, MeshKit.Ball(0.016f, 6, 4), Mat.Gold, Tarnish, new Vector3(x * 0.09f, 0.6f, 0f));
            }
            Wear(grip, MeshKit.Ball(0.01f, 5, 3), Mat.Dark, Pitch, new Vector3(-0.02f, 0.53f, -0.05f));
            Wear(grip, MeshKit.Ball(0.01f, 5, 3), Mat.Dark, Pitch, new Vector3(0.02f, 0.53f, -0.05f));
        }

        private static void HeadsmanBrute(HumanoidRig rig, System.Random r)
        {
            Bones(rig, new Color(0.75f, 0.66f, 0.5f));
            var h = rig.Head;
            Wear(h, MeshKit.Lathe("garbHeadsman", new[] { new Vector2(0.165f, -0.06f), new Vector2(0.168f, 0.1f), new Vector2(0.135f, 0.22f), new Vector2(0.07f, 0.34f), new Vector2(0f, 0.43f) }, 12), Mat.Cloth, Pitch, Vector3.zero, new Vector3(-6f, 0f, 0f));
            Eyes(rig, new Vector3(-0.045f, 0.13f, 0.172f), new Vector3(0.045f, 0.13f, 0.172f), 1.2f);
            var t = rig.Torso;
            Wear(t, MeshKit.Lathe("garbHoodCape", new[] { new Vector2(0.31f, 0.42f), new Vector2(0.27f, 0.54f), new Vector2(0.15f, 0.64f), new Vector2(0.08f, 0.68f) }, 12), Mat.Cloth, Pitch * 1.4f, Vector3.zero, default, new Vector3(1.05f, 1f, 0.9f));
            foreach (float side in Sides) Recolour(Arm(rig, side), Iron, "Pad");
            var apron = MeshKit.Pivot(t, "Apron", new Vector3(0f, 0.18f, 0.2f), new Vector3(4f, 0f, 0f));
            Wear(apron, MeshKit.Box(new Vector3(0.38f, 0.82f, 0.02f)), Mat.Leather, Hide, Vector3.zero);
            for (int i = 0; i < 4; i++)
                Wear(apron, MeshKit.Box(new Vector3(Range(r, 0.05f, 0.12f), Range(r, 0.05f, 0.2f), 0.004f)), Mat.Leather, new Color(0.24f, 0.04f, 0.04f), new Vector3(Range(r, -0.13f, 0.13f), Range(r, -0.3f, 0.25f), 0.012f), new Vector3(0f, 0f, Range(r, -20f, 20f)));
            Strap(t, new Vector3(-0.12f, 0.59f, 0.21f), new Vector3(0f, 0.68f, 0.05f), 0.03f, 0.01f, Mat.Leather, Hide);
            Strap(t, new Vector3(0.12f, 0.59f, 0.21f), new Vector3(0f, 0.68f, 0.05f), 0.03f, 0.01f, Mat.Leather, Hide);

            var grip = Grip(rig);
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -0.38f, 0f), new Vector3(0f, 1.02f, 0f), 0.032f, 0.03f, Mat.Wood, Ebony, 6);
            Wear(grip, MeshKit.Box(new Vector3(0.4f, 0.34f, 0.018f)), Mat.Steel, Iron, new Vector3(0.21f, 0.84f, 0f));
            Wear(grip, MeshKit.Box(new Vector3(0.035f, 0.42f, 0.02f)), Mat.Steel, Silver, new Vector3(0.42f, 0.84f, 0f));
            Wear(grip, MeshKit.Box(new Vector3(0.16f, 0.05f, 0.018f)), Mat.Steel, Iron, new Vector3(0.34f, 0.62f, 0f), new Vector3(0f, 0f, 28f));
            Wear(grip, MeshKit.Box(new Vector3(0.1f, 0.16f, 0.022f)), Mat.Leather, new Color(0.28f, 0.03f, 0.03f), new Vector3(0.36f, 0.76f, 0.004f), new Vector3(0f, 0f, 8f));
            Wear(grip, MeshKit.Box(new Vector3(0.08f, 0.14f, 0.06f)), Mat.Steel, Iron, new Vector3(-0.03f, 0.86f, 0f));
            Wear(grip, MeshKit.Ball(0.04f, 8, 6), Mat.Steel, Iron, new Vector3(0f, 1.04f, 0f));
            for (int w = 0; w < 4; w++)
                Wear(grip, MeshKit.Cylinder(0.04f, 0.04f, 0.03f, 6), Mat.Leather, Hide, new Vector3(0f, -0.25f + w * 0.07f, 0f));
        }

        private static void PaviseShieldbearer(HumanoidRig rig)
        {
            Bones(rig, CourtBone);
            BareHead(rig);
            var h = rig.Head;
            Wear(h, MeshKit.Cylinder(0.16f, 0.155f, 0.3f, 12), Mat.Steel, Silver, new Vector3(0f, -0.02f, 0f), default, new Vector3(0.95f, 1f, 1.05f));
            Wear(h, MeshKit.Cylinder(0.155f, 0.15f, 0.02f, 12), Mat.Steel, Silver * 0.9f, new Vector3(0f, 0.28f, 0f), default, new Vector3(0.95f, 1f, 1.05f));
            foreach (float x in Sides)
                Wear(h, MeshKit.Box(new Vector3(0.075f, 0.018f, 0.03f)), Mat.Dark, Pitch, new Vector3(x * 0.048f, 0.14f, 0.155f));
            Wear(h, MeshKit.Box(new Vector3(0.024f, 0.26f, 0.02f)), Mat.Gold, Tarnish, new Vector3(0f, 0.11f, 0.165f));
            for (int k = 0; k < 6; k++)
                Wear(h, MeshKit.Ball(0.006f, 4, 3), Mat.Dark, Pitch, new Vector3(0.03f + (k % 2) * 0.02f, 0.03f + (k / 2) * 0.022f, 0.163f));
            Eyes(rig, new Vector3(-0.048f, 0.14f, 0.165f), new Vector3(0.048f, 0.14f, 0.165f));
            Wear(h, MeshKit.Cylinder(0.12f, 0.12f, 0.045f, 12), Mat.Gold, Tarnish, new Vector3(0f, 0.31f, 0f));
            for (int i = 0; i < 5; i++)
            {
                var dir = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward;
                Wear(h, CrownPoint, Mat.Gold, Tarnish, new Vector3(0f, 0.33f, 0f) + dir * 0.11f, default, new Vector3(1f, 1.2f, 1f));
                Wear(h, MeshKit.Ball(0.018f, 6, 4), Mat.Cloth, Crimson * 1.3f, new Vector3(0f, 0.32f, 0f) + dir * 0.123f);
            }

            var shield = Shield(rig);
            if (shield != null)
            {
                Wear(shield, MeshKit.Box(new Vector3(0.62f, 1.02f, 0.05f)), Mat.Wood, Azure, new Vector3(0f, -0.05f, 0f));
                Wear(shield, MeshKit.Cylinder(0.31f, 0.31f, 0.05f, 18), Mat.Wood, Azure, new Vector3(0f, 0.46f, 0f), new Vector3(90f, 0f, 0f), new Vector3(1f, 1f, 0.55f));
                Wear(shield, MeshKit.Box(new Vector3(0.12f, 1.2f, 0.09f)), Mat.Gold, Tarnish, new Vector3(0f, 0.02f, 0.03f));
                foreach (float x in Sides)
                {
                    Wear(shield, MeshKit.Box(new Vector3(0.035f, 1.02f, 0.06f)), Mat.Gold, Tarnish, new Vector3(x * 0.31f, -0.05f, 0.01f));
                    Wear(shield, Cone("garbPaviseFoot", 0.035f, 0.14f), Mat.Steel, Iron, new Vector3(x * 0.22f, -0.56f, 0f), new Vector3(180f, 0f, 0f));
                    Wear(shield, MeshKit.Box(new Vector3(0.05f, 0.26f, 0.012f)), Mat.Gold, Tarnish, new Vector3(x * 0.15f, 0.12f, 0.03f), new Vector3(0f, 0f, x * 45f));
                }
                Wear(shield, MeshKit.Box(new Vector3(0.62f, 0.035f, 0.06f)), Mat.Gold, Tarnish, new Vector3(0f, -0.56f, 0.01f));
                for (int i = -1; i <= 1; i++)
                    Wear(shield, CrownPoint, Mat.Gold, Tarnish, new Vector3(i * 0.1f, 0.5f, 0.04f), default, new Vector3(1f, i == 0 ? 1.4f : 0.9f, 0.4f));
                Wear(shield, MeshKit.Box(new Vector3(0.3f, 0.04f, 0.012f)), Mat.Gold, Tarnish, new Vector3(0f, 0.47f, 0.04f));
            }

            var grip = Grip(rig);
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -0.6f, 0f), new Vector3(0f, 1.02f, 0f), 0.02f, 0.02f, Mat.Wood, Ebony, 6);
            Wear(grip, MeshKit.Cylinder(0.03f, 0.026f, 0.1f, 8), Mat.Gold, Tarnish, new Vector3(0f, 0.98f, 0f));
            Wear(grip, MeshKit.Box(new Vector3(0.08f, 0.5f, 0.014f)), Mat.Steel, Silver, new Vector3(0.025f, 1.3f, 0f));
            Wear(grip, MeshKit.Box(new Vector3(0.06f, 0.16f, 0.014f)), Mat.Steel, Silver, new Vector3(0.045f, 1.6f, 0f), new Vector3(0f, 0f, -22f));
            Wear(grip, Cone("garbGlaiveHook", 0.02f, 0.09f), Mat.Steel, Silver, new Vector3(-0.015f, 1.12f, 0f), new Vector3(0f, 0f, 70f));
            Wear(grip, MeshKit.Box(new Vector3(0.04f, 0.14f, 0.03f)), Mat.Cloth, Azure * 1.5f, new Vector3(0f, 0.9f, 0.05f));
        }

        private static void AstrologerNecromancer(HumanoidRig rig)
        {
            Bones(rig, CourtBone);
            Robes(rig, Azure, Azure * 0.8f, Azure * 0.7f);
            BareHead(rig);
            var hat = Hat(rig);
            Wear(hat, MeshKit.Cylinder(0.23f, 0.23f, 0.016f, 16), Mat.Cloth, Azure * 0.8f, new Vector3(0f, 0.2f, 0f));
            var cone = MeshKit.Pivot(hat, "TallHat", new Vector3(0f, 0.2f, 0f), new Vector3(-5f, 0f, 0f));
            Wear(cone, MeshKit.Lathe("garbStarHat", new[] { new Vector2(0.14f, 0f), new Vector2(0.105f, 0.2f), new Vector2(0.06f, 0.42f), new Vector2(0.025f, 0.56f) }, 12), Mat.Cloth, Azure, Vector3.zero);
            var tip = MeshKit.Pivot(cone, "HatTip", new Vector3(0f, 0.55f, 0f), new Vector3(-38f, 0f, 0f));
            Wear(tip, Cone("garbHatTip", 0.026f, 0.16f, 8), Mat.Cloth, Azure, Vector3.zero);
            Wear(cone, MeshKit.Cylinder(0.142f, 0.142f, 0.03f, 12), Mat.Gold, Tarnish, new Vector3(0f, 0.02f, 0f));
            Wear(cone, MeshKit.Lathe("garbCrescent", new[] { new Vector2(0.05f, -0.008f), new Vector2(0.065f, 0f), new Vector2(0.05f, 0.008f) }, 12, true, 220f), Mat.Gold, Tarnish, new Vector3(0f, 0.16f, 0.13f), new Vector3(90f, 0f, 0f));
            var stars = new[] { new Vector3(0.09f, 0.28f, 0.06f), new Vector3(-0.07f, 0.36f, 0.05f), new Vector3(0.03f, 0.44f, 0.05f), new Vector3(-0.1f, 0.12f, 0.09f) };
            foreach (var s in stars) Star(cone, s, 0.03f);

            var t = rig.Torso;
            var robeStars = new[] { new Vector3(0.1f, 0.4f, 0.24f), new Vector3(-0.12f, 0.3f, 0.25f), new Vector3(0.04f, 0.2f, 0.25f), new Vector3(-0.05f, 0.5f, 0.22f) };
            foreach (var s in robeStars) Star(t, s, 0.035f);
            Wear(t, MeshKit.Lathe("garbStarCollar", new[] { new Vector2(0.17f, 0f), new Vector2(0.27f, 0.08f), new Vector2(0.26f, 0.11f) }, 14, true, 300f), Mat.Gold, Tarnish, new Vector3(0f, 0.55f, 0f), new Vector3(0f, 30f, 0f));

            var grip = Grip(rig, "Orb");
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -1.3f, 0f), new Vector3(0f, 0.82f, 0f), 0.026f, 0.022f, Mat.Wood, Ebony, 6);
            for (int k = 0; k < 3; k++)
                Wear(grip, MeshKit.Cylinder(0.03f, 0.03f, 0.03f, 8), Mat.Gold, Tarnish, new Vector3(0f, -0.4f + k * 0.5f, 0f));
            var sphere = MeshKit.Pivot(grip, "Armillary", new Vector3(0f, 1f, 0f), Vector3.zero);
            foreach (var (euler, rad) in new[] { (new Vector3(90f, 0f, 0f), 0.17f), (new Vector3(90f, 0f, 60f), 0.155f), (new Vector3(90f, 0f, -60f), 0.155f), (new Vector3(0f, 0f, 23f), 0.17f) })
                Wear(sphere, Ring(rad, 0.008f), Mat.Gold, Tarnish, Vector3.zero, euler);
            Wear(sphere, MeshKit.Cylinder(0.008f, 0.008f, 0.4f, 6), Mat.Gold, Tarnish, new Vector3(0f, -0.2f, 0f));
            foreach (var p in new[] { new Vector3(0.17f, 0f, 0f), new Vector3(-0.08f, 0.13f, 0.06f), new Vector3(0.05f, -0.15f, 0.04f) })
                Wear(sphere, MeshKit.Ball(0.022f, 6, 4), Mat.Gold, Ochre, p);
            var orb = grip.Find("Orb");
            if (orb != null)
            {
                orb.localPosition = new Vector3(0f, 0.93f, 0f);
                orb.localScale = Vector3.one * 0.75f;
            }
        }

        private static void Star(Transform p, Vector3 at, float size)
        {
            Wear(p, MeshKit.Box(new Vector3(size * 0.25f, size * 2f, 0.006f)), Mat.Gold, Tarnish, at);
            Wear(p, MeshKit.Box(new Vector3(size * 2f, size * 0.25f, 0.006f)), Mat.Gold, Tarnish, at);
            Wear(p, MeshKit.Box(new Vector3(size * 0.2f, size * 1.2f, 0.006f)), Mat.Gold, Tarnish, at, new Vector3(0f, 0f, 45f));
            Wear(p, MeshKit.Box(new Vector3(size * 0.2f, size * 1.2f, 0.006f)), Mat.Gold, Tarnish, at, new Vector3(0f, 0f, -45f));
        }
    }
}
