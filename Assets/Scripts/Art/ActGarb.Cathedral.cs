using UnityEngine;
using static Deepbound.Art.Dressing;

namespace Deepbound.Art
{
    public static partial class ActGarb
    {
        private static void Cathedral(HumanoidRig rig, CharacterArt.SkeletonKind kind)
        {
            switch (kind)
            {
                case CharacterArt.SkeletonKind.Warrior: TemplarWarrior(rig); break;
                case CharacterArt.SkeletonKind.Archer: WitchHunterArcher(rig); break;
                case CharacterArt.SkeletonKind.Ghoul: PenitentGhoul(rig); break;
                case CharacterArt.SkeletonKind.Brute: CenserBrute(rig); break;
                case CharacterArt.SkeletonKind.Shieldbearer: TriptychShieldbearer(rig); break;
                case CharacterArt.SkeletonKind.Necromancer: BishopNecromancer(rig); break;
            }
        }

        private static void TemplarWarrior(HumanoidRig rig)
        {
            Bones(rig, AshBone);
            BareHead(rig);
            StripKit(rig);
            var h = rig.Head;
            Wear(h, MeshKit.Cylinder(0.158f, 0.15f, 0.3f, 12), Mat.Steel, Silver * 0.92f, new Vector3(0f, -0.02f, 0f), default, new Vector3(0.95f, 1f, 1.05f));
            Wear(h, MeshKit.Cylinder(0.15f, 0.15f, 0.02f, 12), Mat.Steel, Silver * 0.85f, new Vector3(0f, 0.28f, 0f), default, new Vector3(0.95f, 1f, 1.05f));
            Wear(h, MeshKit.Box(new Vector3(0.2f, 0.024f, 0.03f)), Mat.Dark, Pitch, new Vector3(0f, 0.15f, 0.152f));
            Wear(h, MeshKit.Box(new Vector3(0.026f, 0.13f, 0.03f)), Mat.Dark, Pitch, new Vector3(0f, 0.09f, 0.152f));
            Wear(h, MeshKit.Box(new Vector3(0.024f, 0.28f, 0.016f)), Mat.Gold, Brass, new Vector3(0.06f, 0.12f, 0.158f));
            Wear(h, MeshKit.Box(new Vector3(0.024f, 0.28f, 0.016f)), Mat.Gold, Brass, new Vector3(-0.06f, 0.12f, 0.158f));
            Eyes(rig, new Vector3(-0.05f, 0.15f, 0.163f), new Vector3(0.05f, 0.15f, 0.163f));

            var t = rig.Torso;
            foreach (float face in Sides)
            {
                var tab = MeshKit.Pivot(t, "Surcoat", new Vector3(0f, 0.18f, face * 0.165f), new Vector3(face * 4f, 0f, 0f));
                Wear(tab, MeshKit.Box(new Vector3(0.28f, 0.7f, 0.02f)), Mat.Cloth, Linen, Vector3.zero);
                Wear(tab, MeshKit.Box(new Vector3(0.05f, 0.36f, 0.012f)), Mat.Cloth, Crimson, new Vector3(0f, 0.09f, face * 0.014f));
                Wear(tab, MeshKit.Box(new Vector3(0.22f, 0.05f, 0.012f)), Mat.Cloth, Crimson, new Vector3(0f, 0.16f, face * 0.014f));
            }
            Wear(t, MeshKit.Cylinder(0.19f, 0.19f, 0.035f, 10), Mat.Cloth, Rope, new Vector3(0f, 0.02f, 0f), default, new Vector3(1f, 1f, 0.95f));
            Wear(t, MeshKit.Box(new Vector3(0.025f, 0.22f, 0.02f)), Mat.Cloth, Rope, new Vector3(0.08f, -0.09f, 0.19f), new Vector3(0f, 0f, 6f));
            var cross = MeshKit.Pivot(t, "PenitentCross", new Vector3(0.02f, 0.42f, -0.24f), new Vector3(-8f, 0f, 9f));
            Wear(cross, MeshKit.Box(new Vector3(0.07f, 0.95f, 0.05f)), Mat.Wood, Rotwood, Vector3.zero);
            Wear(cross, MeshKit.Box(new Vector3(0.5f, 0.07f, 0.05f)), Mat.Wood, Rotwood, new Vector3(0f, 0.22f, 0f));
            foreach (float y in new[] { 0.06f, 0.3f })
                Wear(cross, MeshKit.Box(new Vector3(0.09f, 0.03f, 0.07f)), Mat.Cloth, Rope, new Vector3(0f, y - 0.25f, 0f));

            var grip = Grip(rig);
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -0.18f, 0f), new Vector3(0f, 0.6f, 0f), 0.022f, 0.026f, Mat.Wood, Rotwood, 6);
            Wear(grip, MeshKit.Ball(0.03f, 6, 4), Mat.Steel, Iron, new Vector3(0f, -0.2f, 0f));
            Wear(grip, MeshKit.Cylinder(0.032f, 0.032f, 0.06f, 8), Mat.Steel, Iron, new Vector3(0f, 0.56f, 0f));
            Wear(grip, MeshKit.Ball(0.09f, 10, 8), Mat.Steel, Iron, new Vector3(0f, 0.7f, 0f));
            Spikes(grip, new Vector3(0f, 0.7f, 0f), 0.09f, 14, 0.08f, Mat.Steel, Iron);
        }

        private static void WitchHunterArcher(HumanoidRig rig)
        {
            Bones(rig, AshBone);
            BareHead(rig);
            StripKit(rig);
            var t = rig.Torso;
            var coat = new Color(0.16f, 0.14f, 0.13f);
            Recolour(t, coat * 0.8f, "Mantle");
            var hat = MeshKit.Pivot(Hat(rig), "Capotain", new Vector3(0f, 0.2f, -0.01f), new Vector3(-4f, 0f, 3f));
            Wear(hat, MeshKit.Cylinder(0.25f, 0.25f, 0.016f, 16), Mat.Cloth, Pitch * 1.5f, Vector3.zero);
            Wear(hat, MeshKit.Lathe("garbCapotain", new[] { new Vector2(0.135f, 0f), new Vector2(0.125f, 0.24f), new Vector2(0.115f, 0.26f), new Vector2(0f, 0.27f) }, 12), Mat.Cloth, Pitch * 1.8f, Vector3.zero);
            Wear(hat, MeshKit.Cylinder(0.137f, 0.135f, 0.04f, 12), Mat.Leather, Hide, new Vector3(0f, 0.03f, 0f));
            Wear(hat, MeshKit.Box(new Vector3(0.05f, 0.05f, 0.012f)), Mat.Steel, Silver, new Vector3(0f, 0.05f, 0.136f));
            Wear(hat, MeshKit.Box(new Vector3(0.03f, 0.03f, 0.014f)), Mat.Dark, Pitch, new Vector3(0f, 0.05f, 0.137f));

            Wear(t, MeshKit.Lathe("garbLongCoat", new[] { new Vector2(0.16f, 0.62f), new Vector2(0.23f, 0.5f), new Vector2(0.22f, 0.2f), new Vector2(0.27f, -0.2f), new Vector2(0.31f, -0.62f) }, 12, true, 300f), Mat.Cloth, coat, Vector3.zero, new Vector3(0f, 30f, 0f), new Vector3(1f, 1f, 0.9f));
            Wear(t, MeshKit.Lathe("garbCoatCollar", new[] { new Vector2(0.15f, 0f), new Vector2(0.19f, 0.14f) }, 10, true, 240f), Mat.Cloth, coat * 0.85f, new Vector3(0f, 0.6f, 0f), new Vector3(0f, 60f, 0f));
            Wear(t, MeshKit.Box(new Vector3(0.1f, 0.1f, 0.01f)), Mat.Cloth, Linen, new Vector3(0f, 0.55f, 0.16f), new Vector3(0f, 0f, 45f));
            var from = new Vector3(-0.18f, 0.6f, 0.14f);
            var to = new Vector3(0.18f, 0.08f, 0.18f);
            Strap(t, from, to, 0.045f, 0.014f, Mat.Leather, Hide);
            for (int i = 0; i < 6; i++)
            {
                var at = Vector3.Lerp(from, to, 0.1f + i * 0.16f) + new Vector3(0f, 0f, 0.03f);
                Rod(t, at + new Vector3(0f, 0.07f, 0f), at - new Vector3(0f, 0.08f, 0f), 0.014f, 0.014f, Mat.Wood, Parchment * 0.8f, 5);
                Wear(t, Cone("garbStake", 0.014f, 0.06f, 5), Mat.Wood, Parchment * 0.8f, at - new Vector3(0f, 0.08f, 0f), new Vector3(180f, 0f, 0f));
            }

            var bow = Bow(rig);
            if (bow == null) return;
            const float radius = 0.5f, step = 13f;
            Vector3 Along(float deg) => new Vector3(0f, Mathf.Sin(deg * Mathf.Deg2Rad) * radius, -(1f - Mathf.Cos(deg * Mathf.Deg2Rad)) * radius);
            for (int i = -3; i <= 3; i++)
                Wear(bow, MeshKit.Box(new Vector3(0.03f, 0.13f, 0.035f)), Mat.Wood, Ebony, Along(i * step), new Vector3(-i * step, 0f, 0f));
            foreach (float s in Sides)
                Wear(bow, Cone("garbNock", 0.022f, 0.07f), Mat.Steel, Silver, Along(s * 3.6f * step), new Vector3(s > 0 ? -3.6f * step : 180f + 3.6f * step, 0f, 0f));
            Wear(bow, MeshKit.Cylinder(0.026f, 0.026f, 0.1f, 8), Mat.Leather, Hide, Vector3.zero);
            var top = Along(3.5f * step);
            Wear(bow, MeshKit.Box(new Vector3(0.006f, top.y * 2f, 0.006f)), Mat.Cloth, Cord, new Vector3(0f, 0f, top.z));
        }

        private static void PenitentGhoul(HumanoidRig rig)
        {
            Skin(rig, new Color(0.66f, 0.64f, 0.6f), new Color(0.3f, 0.28f, 0.26f), ClawDark);
            BareHead(rig);
            Recolour(rig.Hips, Linen * 0.8f, "Rags");
            var h = rig.Head;
            var c = new Vector3(0f, 0.13f, 0f);
            Wear(h, Ring(0.158f, 0.012f), Mat.Steel, Iron, c + new Vector3(0f, -0.04f, 0f), default, new Vector3(0.95f, 1f, 1.1f));
            Wear(h, Ring(0.158f, 0.012f), Mat.Steel, Iron, c, new Vector3(0f, 0f, 90f), new Vector3(1f, 1.05f, 1.1f));
            Wear(h, Ring(0.158f, 0.012f), Mat.Steel, Iron, c, new Vector3(90f, 0f, 0f), new Vector3(0.95f, 1.05f, 1f));
            Wear(h, MeshKit.Box(new Vector3(0.07f, 0.014f, 0.1f)), Mat.Steel, Iron, new Vector3(0f, 0.05f, 0.14f), new Vector3(8f, 0f, 0f));
            Wear(h, MeshKit.Box(new Vector3(0.035f, 0.08f, 0.012f)), Mat.Steel, Iron, new Vector3(0f, 0.08f, 0.175f));
            foreach (float x in Sides)
                Wear(h, MeshKit.Box(new Vector3(0.012f, 0.08f, 0.05f)), Mat.Steel, Iron, new Vector3(x * 0.17f, 0.2f, 0f), new Vector3(0f, 0f, -x * 20f));
            Wear(h, MeshKit.Lathe("garbBridleBell", new[] { new Vector2(0.012f, 0.06f), new Vector2(0.032f, 0.04f), new Vector2(0.045f, 0f) }, 10), Mat.Steel, Iron * 1.3f, new Vector3(0f, 0.31f, 0f));
            Wear(h, MeshKit.Ball(0.014f, 6, 4), Mat.Steel, Iron, new Vector3(0f, 0.3f, 0f));

            var t = rig.Torso;
            var cross = MeshKit.Pivot(t, "BackCross", new Vector3(0f, 0.52f, -0.3f), new Vector3(-12f, 0f, 7f));
            Wear(cross, MeshKit.Box(new Vector3(0.085f, 1.05f, 0.065f)), Mat.Wood, Rotwood, Vector3.zero);
            Wear(cross, MeshKit.Box(new Vector3(0.6f, 0.085f, 0.065f)), Mat.Wood, Rotwood, new Vector3(0f, 0.24f, 0f));
            Strap(t, new Vector3(-0.16f, 0.62f, 0.05f), new Vector3(0.16f, 0.2f, 0.17f), 0.035f, 0.012f, Mat.Cloth, Rope);
            Strap(t, new Vector3(0.16f, 0.62f, 0.05f), new Vector3(-0.16f, 0.2f, 0.17f), 0.035f, 0.012f, Mat.Cloth, Rope);
            foreach (float side in Sides)
            {
                var arm = Arm(rig, side);
                for (int k = 0; k < 3; k++)
                    Wear(arm, MeshKit.Cylinder(0.048f, 0.044f, 0.035f, 8), Mat.Cloth, Linen * 0.8f, new Vector3(0f, -0.28f - k * 0.07f, 0f), new Vector3(k * 7f - 7f, 0f, k * 5f));
            }

            Strip(rig.ArmR, "Claw0", "Claw1", "Claw2");
            var grip = Grip(rig);
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -0.08f, 0f), new Vector3(0f, 0.2f, 0f), 0.018f, 0.018f, Mat.Wood, Rotwood, 6);
            Wear(grip, MeshKit.Cylinder(0.026f, 0.026f, 0.03f, 6), Mat.Steel, Iron, new Vector3(0f, 0.19f, 0f));
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 0.05f;
                var end = new Vector3(a, 0.3f + Mathf.Abs(i - 2) * 0.02f, 0.3f);
                Rod(grip, new Vector3(0f, 0.21f, 0f), end, 0.006f, 0.005f, Mat.Leather, Hide, 4);
                for (int k = 1; k <= 3; k++)
                    Wear(grip, MeshKit.Ball(0.012f, 5, 3), Mat.Leather, Hide * 0.8f, Vector3.Lerp(new Vector3(0f, 0.21f, 0f), end, k / 3f));
            }
        }

        private static void CenserBrute(HumanoidRig rig)
        {
            Bones(rig, AshBone);
            var t = rig.Torso;
            var slab = MeshKit.Pivot(t, "Slab", new Vector3(0f, 0.98f, -0.3f), new Vector3(-6f, 0f, 0f));
            var stone = new Color(0.72f, 0.7f, 0.66f);
            Wear(slab, MeshKit.Box(new Vector3(0.5f, 0.5f, 0.1f)), Mat.Marble, stone, Vector3.zero);
            Wear(slab, MeshKit.Cylinder(0.25f, 0.25f, 0.1f, 14), Mat.Marble, stone, new Vector3(0f, 0.25f, -0.05f), new Vector3(90f, 0f, 0f));
            Wear(slab, MeshKit.Box(new Vector3(0.07f, 0.44f, 0.03f)), Mat.Marble, stone * 0.75f, new Vector3(0f, 0.08f, -0.06f));
            Wear(slab, MeshKit.Box(new Vector3(0.28f, 0.07f, 0.03f)), Mat.Marble, stone * 0.75f, new Vector3(0f, 0.2f, -0.06f));
            Wear(t, MeshKit.Box(new Vector3(0.06f, 0.4f, 0.06f)), Mat.Wood, Rotwood, new Vector3(0f, 0.62f, -0.3f), new Vector3(-6f, 0f, 0f));
            foreach (float side in Sides)
            {
                Chain(t, new Vector3(side * 0.2f, 0.8f, -0.3f), new Vector3(side * 0.15f, 0.66f, 0.02f), 0.024f, Mat.Steel, Iron);
                var arm = Arm(rig, side);
                Strip(arm, "Spike0", "Spike1", "Spike2");
                Wear(arm, MeshKit.Ball(0.08f, 8, 6), Mat.Cloth, Wax, new Vector3(side * 0.03f, 0.09f, 0f), default, new Vector3(1f, 0.35f, 1f));
                Candle(arm, new Vector3(side * 0.02f, 0.1f, 0.04f), 0.18f, 0.024f);
                Candle(arm, new Vector3(side * 0.07f, 0.08f, -0.04f), 0.12f, 0.022f);
                Candle(arm, new Vector3(-side * 0.03f, 0.1f, -0.06f), 0.14f, 0.02f);
                for (int k = 0; k < 3; k++)
                    Wear(arm, MeshKit.Box(new Vector3(0.012f, 0.05f + k * 0.02f, 0.012f)), Mat.Cloth, Wax, new Vector3(side * (0.12f + k * 0.015f), 0.02f - k * 0.03f, -0.03f + k * 0.03f));
            }

            var grip = Grip(rig);
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -0.3f, 0f), new Vector3(0f, 0.56f, 0f), 0.03f, 0.028f, Mat.Wood, Ebony, 6);
            Wear(grip, MeshKit.Cylinder(0.04f, 0.04f, 0.05f, 8), Mat.Gold, Brass, new Vector3(0f, 0.56f, 0f));
            Chain(grip, new Vector3(0f, 0.6f, 0f), new Vector3(0f, 0.66f, 0.3f), 0.026f, Mat.Gold, Brass);
            var pot = MeshKit.Pivot(grip, "Censer", new Vector3(0f, 0.67f, 0.48f), new Vector3(-90f, 0f, 0f));
            Wear(pot, MeshKit.Lathe("garbCenser", new[] { new Vector2(0f, -0.17f), new Vector2(0.14f, -0.13f), new Vector2(0.17f, 0f), new Vector2(0.12f, 0.09f), new Vector2(0.06f, 0.15f), new Vector2(0f, 0.17f) }, 12), Mat.Gold, Brass, Vector3.zero);
            Wear(pot, MeshKit.Cylinder(0.172f, 0.172f, 0.025f, 12), Mat.Gold, Tarnish, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                Glow(pot, MeshKit.Box(new Vector3(0.02f, 0.05f, 0.012f)), Fire * 0.7f, new Vector3(0f, 0.06f, 0f) + dir * 0.13f, new Vector3(-25f, i * 45f, 0f));
            }
            Wear(pot, Ring(0.03f, 0.008f), Mat.Gold, Brass, new Vector3(0f, 0.18f, 0f), new Vector3(90f, 0f, 0f));
            Wear(pot, Cone("garbCenserFoot", 0.05f, 0.06f, 8), Mat.Gold, Brass, new Vector3(0f, -0.17f, 0f), new Vector3(180f, 0f, 0f));
        }

        private static void TriptychShieldbearer(HumanoidRig rig)
        {
            Bones(rig, AshBone);
            BareHead(rig);
            var h = rig.Head;
            Wear(h, MeshKit.Lathe("garbSallet", new[] { new Vector2(0.175f, 0f), new Vector2(0.165f, 0.07f), new Vector2(0.155f, 0.17f), new Vector2(0.11f, 0.25f), new Vector2(0f, 0.28f) }, 12), Mat.Steel, Silver, Vector3.zero, default, new Vector3(0.95f, 1f, 1.05f));
            Wear(h, MeshKit.Box(new Vector3(0.24f, 0.05f, 0.14f)), Mat.Steel, Silver * 0.9f, new Vector3(0f, 0.03f, -0.2f), new Vector3(-18f, 0f, 0f));
            Wear(h, MeshKit.Box(new Vector3(0.19f, 0.022f, 0.03f)), Mat.Dark, Pitch, new Vector3(0f, 0.13f, 0.168f));
            Eyes(rig, new Vector3(-0.045f, 0.13f, 0.172f), new Vector3(0.045f, 0.13f, 0.172f));
            Wear(h, MeshKit.Cylinder(0.09f, 0.08f, 0.02f, 10), Mat.Gold, Brass, new Vector3(0f, 0.28f, 0f));
            Wear(h, MeshKit.Ball(0.08f, 8, 6), Mat.Cloth, Wax, new Vector3(0f, 0.29f, 0f), default, new Vector3(1f, 0.3f, 1f));
            var hat = Hat(rig);
            Candle(hat, new Vector3(0f, 0.3f, 0f), 0.16f, 0.024f);
            Candle(hat, new Vector3(0.05f, 0.3f, -0.03f), 0.1f, 0.02f);
            Candle(hat, new Vector3(-0.05f, 0.3f, 0.02f), 0.12f, 0.02f);

            var shield = Shield(rig);
            if (shield != null)
            {
                Panel(shield, Vector3.zero, Vector3.zero, 0.5f, 0.9f, true);
                foreach (float side in Sides)
                {
                    var wing = MeshKit.Pivot(shield, "Wing", new Vector3(side * 0.26f, -0.04f, 0.01f), new Vector3(0f, -side * 35f, 0f));
                    Panel(wing, new Vector3(side * 0.13f, 0f, 0f), Vector3.zero, 0.26f, 0.72f, false);
                }
            }

            var grip = Grip(rig);
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -0.6f, 0f), new Vector3(0f, 1.2f, 0f), 0.02f, 0.02f, Mat.Wood, Ebony, 6);
            for (int k = 0; k < 3; k++)
                Wear(grip, MeshKit.Cylinder(0.028f, 0.028f, 0.03f, 8), Mat.Gold, Tarnish, new Vector3(0f, 0.2f + k * 0.4f, 0f));
            Wear(grip, MeshKit.Box(new Vector3(0.036f, 0.34f, 0.036f)), Mat.Gold, Tarnish, new Vector3(0f, 1.34f, 0f));
            Wear(grip, MeshKit.Box(new Vector3(0.24f, 0.036f, 0.036f)), Mat.Gold, Tarnish, new Vector3(0f, 1.4f, 0f));
            foreach (var end in new[] { new Vector3(0f, 1.51f, 0f), new Vector3(0.12f, 1.4f, 0f), new Vector3(-0.12f, 1.4f, 0f) })
                Wear(grip, MeshKit.Ball(0.026f, 6, 4), Mat.Gold, Tarnish, end);
            Glow(grip, MeshKit.Ball(0.03f, 8, 6), HolyFire, new Vector3(0f, 1.4f, 0f));
            Wear(grip, MeshKit.Box(new Vector3(0.006f, 0.2f, 0.18f)), Mat.Cloth, Crimson, new Vector3(0f, 1.24f, 0.11f));
        }

        private static void Panel(Transform p, Vector3 at, Vector3 euler, float w, float hgt, bool arch)
        {
            var frame = MeshKit.Pivot(p, "Panel", at, euler);
            Wear(frame, MeshKit.Box(new Vector3(w, hgt, 0.05f)), Mat.Wood, Ebony, Vector3.zero);
            Wear(frame, MeshKit.Box(new Vector3(w - 0.07f, hgt - 0.08f, 0.012f)), Mat.Gold, Tarnish, new Vector3(0f, 0f, 0.028f));
            Wear(frame, MeshKit.Box(new Vector3(w * 0.4f, hgt * 0.5f, 0.012f)), Mat.Cloth, arch ? Linen : Crimson, new Vector3(0f, -hgt * 0.1f, 0.036f));
            Wear(frame, MeshKit.Ball(w * 0.1f, 8, 6), Mat.Bone, AshBone, new Vector3(0f, hgt * 0.22f, 0.04f), default, new Vector3(1f, 1f, 0.5f));
            Wear(frame, Ring(w * 0.16f, 0.008f), Mat.Gold, Brass, new Vector3(0f, hgt * 0.22f, 0.038f), new Vector3(90f, 0f, 0f));
            if (!arch) return;
            Wear(frame, CrownPoint, Mat.Wood, Ebony, new Vector3(0f, hgt * 0.5f, 0f), default, new Vector3(w * 8f, 2.4f, 0.8f));
            Wear(frame, MeshKit.Ball(0.03f, 6, 4), Mat.Gold, Tarnish, new Vector3(0f, hgt * 0.5f + 0.25f, 0f));
        }

        private static void BishopNecromancer(HumanoidRig rig)
        {
            Bones(rig, AshBone);
            Robes(rig, Linen * 0.9f, Crimson * 0.9f, Linen);
            BareHead(rig);
            var hat = Hat(rig);
            Wear(hat, MeshKit.Cylinder(0.15f, 0.14f, 0.07f, 12), Mat.Gold, Tarnish, new Vector3(0f, 0.2f, 0.01f));
            foreach (float side in Sides)
            {
                var plate = MeshKit.Pivot(hat, side > 0 ? "MitreFront" : "MitreBack", new Vector3(0f, 0.26f, 0.01f + side * 0.05f), new Vector3(-side * 7f, 0f, 0f));
                Wear(plate, MeshKit.Box(new Vector3(0.26f, 0.2f, 0.02f)), Mat.Cloth, Linen, new Vector3(0f, 0.1f, 0f));
                Wear(plate, MeshKit.Box(new Vector3(0.15f, 0.15f, 0.02f)), Mat.Cloth, Linen, new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0f, 45f));
                Wear(plate, MeshKit.Box(new Vector3(0.03f, 0.28f, 0.024f)), Mat.Gold, Tarnish, new Vector3(0f, 0.14f, 0f));
                if (side > 0) Wear(plate, MeshKit.Box(new Vector3(0.12f, 0.03f, 0.026f)), Mat.Gold, Tarnish, new Vector3(0f, 0.17f, 0.002f));
                Wear(hat, MeshKit.Box(new Vector3(0.045f, 0.28f, 0.012f)), Mat.Cloth, Crimson, new Vector3(side * 0.06f, 0.06f, -0.16f), new Vector3(10f, 0f, 0f));
            }

            var t = rig.Torso;
            Wear(t, MeshKit.Lathe("garbCope", new[] { new Vector2(0.17f, 0.62f), new Vector2(0.27f, 0.5f), new Vector2(0.33f, 0.1f), new Vector2(0.4f, -0.4f) }, 12, true, 290f), Mat.Cloth, Crimson * 0.85f, Vector3.zero, new Vector3(0f, 35f, 0f), new Vector3(1f, 1f, 0.9f));
            foreach (float side in Sides)
                Wear(t, MeshKit.Box(new Vector3(0.05f, 0.85f, 0.014f)), Mat.Gold, Tarnish, new Vector3(side * 0.13f, 0.18f, 0.26f), new Vector3(-8f, side * 10f, 0f));
            Wear(t, MeshKit.Box(new Vector3(0.035f, 0.14f, 0.02f)), Mat.Gold, Tarnish, new Vector3(0f, 0.42f, 0.24f));
            Wear(t, MeshKit.Box(new Vector3(0.09f, 0.03f, 0.02f)), Mat.Gold, Tarnish, new Vector3(0f, 0.45f, 0.24f));
            var book = MeshKit.Pivot(rig.Hips, "Grimoire", new Vector3(-0.32f, 0.32f, 0.26f), new Vector3(-35f, 25f, 0f));
            foreach (float side in Sides)
            {
                var tilt = new Vector3(0f, 0f, -side * 10f);
                Wear(book, MeshKit.Box(new Vector3(0.13f, 0.012f, 0.2f)), Mat.Leather, new Color(0.3f, 0.06f, 0.06f), new Vector3(side * 0.07f, 0f, 0f), tilt);
                Wear(book, MeshKit.Box(new Vector3(0.12f, 0.025f, 0.185f)), Mat.Cloth, Parchment, new Vector3(side * 0.066f, 0.016f, 0f), tilt);
            }
            Chain(rig.Hips, new Vector3(-0.15f, 0.08f, 0.15f), new Vector3(-0.31f, 0.3f, 0.24f), 0.016f, Mat.Steel, Iron);

            var grip = Grip(rig, "Orb");
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -1.3f, 0f), new Vector3(0f, 0.85f, 0f), 0.024f, 0.022f, Mat.Gold, Tarnish, 6);
            Wear(grip, MeshKit.Ball(0.045f, 8, 6), Mat.Gold, Tarnish, new Vector3(0f, 0.8f, 0f), default, new Vector3(1f, 0.8f, 1f));
            var centre = new Vector3(0f, 0.85f, -0.13f);
            Vector3 prev = new Vector3(0f, 0.85f, 0f);
            for (int k = 1; k <= 11; k++)
            {
                float a = k * 25f * Mathf.Deg2Rad, rad = 0.13f - k * 0.004f;
                var p = centre + new Vector3(0f, Mathf.Sin(a) * rad, Mathf.Cos(a) * rad);
                Rod(grip, prev, p, 0.022f - k * 0.0008f, 0.021f - k * 0.0008f, Mat.Gold, Tarnish, 6);
                if (k % 2 == 0 && k < 10) Wear(grip, Cone("garbCrocket", 0.014f, 0.045f), Mat.Gold, Tarnish, p + (p - centre).normalized * 0.016f, Quaternion.FromToRotation(Vector3.up, (p - centre).normalized).eulerAngles);
                prev = p;
            }
            Wear(grip, MeshKit.Ball(0.026f, 6, 4), Mat.Gold, Tarnish, prev);
            var orb = grip.Find("Orb");
            if (orb != null)
            {
                orb.localPosition = centre + new Vector3(0f, -0.04f, 0f);
                orb.localScale = Vector3.one * 0.5f;
            }
        }
    }
}
