using UnityEngine;
using static Deepbound.Art.Dressing;

namespace Deepbound.Art
{
    public static partial class ActGarb
    {
        private static void Drowned(HumanoidRig rig, CharacterArt.SkeletonKind kind, System.Random r)
        {
            switch (kind)
            {
                case CharacterArt.SkeletonKind.Warrior: DiverWarrior(rig, r); break;
                case CharacterArt.SkeletonKind.Archer: WhalerArcher(rig); break;
                case CharacterArt.SkeletonKind.Ghoul: AnglerGhoul(rig, r); break;
                case CharacterArt.SkeletonKind.Brute: AnchorBrute(rig, r); break;
                case CharacterArt.SkeletonKind.Shieldbearer: TidewardShieldbearer(rig, r); break;
                case CharacterArt.SkeletonKind.Necromancer: CoralNecromancer(rig, r); break;
            }
        }

        private static void DiverWarrior(HumanoidRig rig, System.Random r)
        {
            Bones(rig, DrownedBone);
            BareHead(rig);
            StripKit(rig);
            var h = rig.Head;
            Wear(h, MeshKit.Ball(0.175f, 12, 10), Mat.Gold, Brass, new Vector3(0f, 0.14f, 0f), default, new Vector3(1f, 1.05f, 1f));
            Wear(h, MeshKit.Cylinder(0.07f, 0.07f, 0.012f, 14), Mat.Dark, new Color(0.04f, 0.1f, 0.1f), new Vector3(0f, 0.13f, 0.166f), new Vector3(90f, 0f, 0f));
            Wear(h, Ring(0.075f, 0.016f), Mat.Gold, Brass * 1.2f, new Vector3(0f, 0.13f, 0.172f), new Vector3(90f, 0f, 0f));
            foreach (float x in Sides)
                Wear(h, MeshKit.Box(new Vector3(0.008f, 0.14f, 0.008f)), Mat.Steel, Brass, new Vector3(x * 0.025f, 0.13f, 0.184f));
            Wear(h, MeshKit.Box(new Vector3(0.14f, 0.008f, 0.008f)), Mat.Steel, Brass, new Vector3(0f, 0.13f, 0.184f));
            foreach (float x in Sides)
            {
                Wear(h, MeshKit.Cylinder(0.045f, 0.045f, 0.01f, 10), Mat.Dark, new Color(0.04f, 0.1f, 0.1f), new Vector3(x * 0.168f, 0.15f, 0f), new Vector3(0f, 0f, 90f));
                Wear(h, Ring(0.048f, 0.012f), Mat.Gold, Brass * 1.2f, new Vector3(x * 0.172f, 0.15f, 0f), new Vector3(0f, 0f, 90f));
            }
            Wear(h, MeshKit.Cylinder(0.04f, 0.03f, 0.05f, 8), Mat.Gold, Brass, new Vector3(0f, 0.32f, -0.02f));
            Wear(h, MeshKit.Cylinder(0.03f, 0.03f, 0.06f, 8), Mat.Gold, Brass, new Vector3(0f, 0.2f, -0.17f), new Vector3(-70f, 0f, 0f));
            Eyes(rig, new Vector3(-0.028f, 0.13f, 0.176f), new Vector3(0.028f, 0.13f, 0.176f), 1.4f);

            var t = rig.Torso;
            Wear(t, MeshKit.Lathe("garbCorselet", new[] { new Vector2(0.25f, 0.48f), new Vector2(0.24f, 0.56f), new Vector2(0.19f, 0.62f), new Vector2(0.12f, 0.66f) }, 12), Mat.Gold, Brass, Vector3.zero, default, new Vector3(1f, 1f, 0.85f));
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f * Mathf.Deg2Rad;
                Wear(t, MeshKit.Ball(0.016f, 6, 4), Mat.Steel, Iron, new Vector3(Mathf.Sin(a) * 0.245f, 0.5f, Mathf.Cos(a) * 0.245f * 0.85f));
            }
            var hose = new[] { new Vector3(0f, 0.68f, -0.17f), new Vector3(0.08f, 0.6f, -0.26f), new Vector3(0.15f, 0.42f, -0.25f), new Vector3(0.17f, 0.24f, -0.18f) };
            for (int k = 1; k < hose.Length; k++) Rod(t, hose[k - 1], hose[k], 0.028f, 0.028f, Mat.Leather, new Color(0.17f, 0.15f, 0.13f), 8);
            Wear(t, MeshKit.Cylinder(0.036f, 0.036f, 0.04f, 8), Mat.Gold, Brass, hose[3]);

            var from = new Vector3(-0.19f, 0.58f, 0.18f);
            var to = new Vector3(0.17f, 0.06f, 0.18f);
            Strap(t, from, to, 0.03f, 0.012f, Mat.Cloth, Rope);
            var along = (to - from).normalized;
            for (int i = 0; i < 5; i++)
                Wear(t, MeshKit.Cylinder(0.034f, 0.034f, 0.07f, 8), Mat.Wood, Cork, Vector3.Lerp(from, to, 0.12f + i * 0.19f) + new Vector3(0f, 0f, 0.025f), Quaternion.FromToRotation(Vector3.up, along).eulerAngles);

            var grip = Grip(rig);
            if (grip != null)
            {
                Rod(grip, new Vector3(0f, -0.4f, 0f), new Vector3(0f, 1.1f, 0f), 0.022f, 0.02f, Mat.Wood, Rotwood, 6);
                Wear(grip, MeshKit.Lathe("garbHarpoon", new[] { new Vector2(0.03f, 0f), new Vector2(0.026f, 0.06f), new Vector2(0f, 0.24f) }, 4), Mat.Steel, Rust, new Vector3(0f, 1.1f, 0f));
                foreach (float x in Sides)
                    Wear(grip, MeshKit.Box(new Vector3(0.012f, 0.13f, 0.02f)), Mat.Steel, Rust, new Vector3(x * 0.04f, 1.16f, 0f), new Vector3(0f, 0f, x * 32f));
                for (int k = 0; k < 3; k++)
                    Wear(grip, Ring(0.05f, 0.012f), Mat.Cloth, Rope, new Vector3(0f, -0.18f + k * 0.022f, 0f));
                Rod(grip, new Vector3(0.025f, 1.08f, 0f), new Vector3(0.05f, -0.16f, 0f), 0.004f, 0.004f, Mat.Cloth, Rope, 4);
                Barnacles(grip, new Vector3(0f, 0.5f, 0.02f), Vector3.forward, 0.04f, 3, r);
            }

            var arm = rig.ArmL;
            Wear(arm, Ring(0.045f, 0.013f), Mat.Steel, Iron, new Vector3(0f, -0.56f, 0f));
            Chain(arm, new Vector3(0f, -0.6f, 0.02f), new Vector3(0f, -1.08f, 0.05f), 0.022f, Mat.Steel, Iron);
            Wear(arm, MeshKit.Ball(0.1f, 10, 8), Mat.Steel, Iron, new Vector3(0f, -1.17f, 0.05f));
            Barnacles(arm, new Vector3(0f, -1.12f, 0.12f), new Vector3(0.2f, 0.4f, 1f), 0.05f, 4, r);
        }

        private static void WhalerArcher(HumanoidRig rig)
        {
            Bones(rig, DrownedBone);
            BareHead(rig);
            StripKit(rig);
            var t = rig.Torso;
            Recolour(t, Oilskin * 0.8f, "Mantle");

            var hat = Hat(rig);
            var brim = MeshKit.Pivot(hat, "Souwester", new Vector3(0f, 0.18f, -0.03f), new Vector3(-10f, 0f, 0f));
            Wear(brim, MeshKit.Lathe("garbSouBrim", new[] { new Vector2(0.25f, -0.05f), new Vector2(0.21f, -0.01f), new Vector2(0.15f, 0.01f) }, 14), Mat.Cloth, Oilskin, Vector3.zero, default, new Vector3(1f, 1f, 1.3f));
            Wear(brim, MeshKit.Lathe("garbSouCrown", new[] { new Vector2(0.15f, 0f), new Vector2(0.15f, 0.07f), new Vector2(0.12f, 0.12f), new Vector2(0f, 0.14f) }, 12), Mat.Cloth, Oilskin * 1.08f, Vector3.zero);
            foreach (float x in Sides)
                Strap(hat, new Vector3(x * 0.13f, 0.17f, 0.03f), new Vector3(x * 0.07f, -0.01f, 0.08f), 0.014f, 0.006f, Mat.Leather, Hide);

            var bow = Bow(rig);
            if (bow != null)
            {
                const float radius = 0.52f, step = 14f;
                Vector3 Along(float deg) => new Vector3(0f, Mathf.Sin(deg * Mathf.Deg2Rad) * radius, -(1f - Mathf.Cos(deg * Mathf.Deg2Rad)) * radius);
                for (int i = -3; i <= 3; i++)
                {
                    Wear(bow, MeshKit.Box(new Vector3(0.042f, 0.13f, 0.05f)), Mat.Bone, Whalebone, Along(i * step), new Vector3(-i * step, 0f, 0f));
                    if (i != 0) Wear(bow, MeshKit.Ball(0.034f, 8, 6), Mat.Bone, Whalebone * 0.9f, Along(i * step + step * 0.5f * Mathf.Sign(i)), default, new Vector3(1.2f, 0.55f, 1.2f));
                }
                foreach (float s in Sides)
                {
                    float d = 3.5f * step * Mathf.Deg2Rad;
                    var tangent = new Vector3(0f, s * Mathf.Cos(d), -Mathf.Sin(d) * 1.6f).normalized;
                    Wear(bow, Cone("garbWhaleTip", 0.024f, 0.09f), Mat.Bone, Whalebone, Along(s * 3.5f * step), Quaternion.FromToRotation(Vector3.up, tangent).eulerAngles);
                }
                Wear(bow, MeshKit.Cylinder(0.034f, 0.034f, 0.12f, 8), Mat.Cloth, Rope, Vector3.zero);
                float half = Along(3.5f * step).y;
                Wear(bow, MeshKit.Box(new Vector3(0.006f, half * 2f, 0.006f)), Mat.Cloth, Cord, new Vector3(0f, 0f, Along(3.5f * step).z));
            }

            var creel = MeshKit.Pivot(t, "Creel", new Vector3(0f, 0.34f, -0.27f), new Vector3(-6f, 0f, 0f));
            Wear(creel, MeshKit.Lathe("garbCreel", new[] { new Vector2(0.11f, -0.22f), new Vector2(0.15f, 0.1f), new Vector2(0.145f, 0.14f) }, 8), Mat.Wood, Wicker, Vector3.zero, new Vector3(0f, 22.5f, 0f), new Vector3(1.3f, 1f, 0.75f));
            for (int k = 0; k < 4; k++)
                Wear(creel, MeshKit.Cylinder(0.125f + k * 0.008f, 0.125f + k * 0.008f, 0.018f, 8), Mat.Wood, Wicker * 0.7f, new Vector3(0f, -0.17f + k * 0.09f, 0f), new Vector3(0f, 22.5f, 0f), new Vector3(1.32f, 1f, 0.77f));
            Wear(creel, MeshKit.Box(new Vector3(0.36f, 0.025f, 0.2f)), Mat.Wood, Wicker * 0.85f, new Vector3(0f, 0.16f, 0.04f), new Vector3(-25f, 0f, 0f));
            for (int i = 0; i < 4; i++)
            {
                var foot = new Vector3(-0.09f + i * 0.06f, 0.05f, -0.02f + (i % 2) * 0.03f);
                var tipAt = foot + new Vector3(-0.04f + i * 0.03f, 0.36f + (i % 2) * 0.06f, -0.06f);
                Rod(creel, foot, tipAt, 0.009f, 0.009f, Mat.Wood, Rotwood, 4);
                Wear(creel, Cone("garbBarb", 0.02f, 0.07f), Mat.Steel, Iron, tipAt, Quaternion.FromToRotation(Vector3.up, tipAt - foot).eulerAngles);
            }
            foreach (float x in Sides)
            {
                Strap(t, new Vector3(x * 0.12f, 0.5f, -0.24f), new Vector3(x * 0.13f, 0.64f, 0f), 0.035f, 0.012f, Mat.Leather, Hide);
                Strap(t, new Vector3(x * 0.13f, 0.64f, 0f), new Vector3(x * 0.11f, 0.32f, 0.17f), 0.035f, 0.012f, Mat.Leather, Hide);
            }

            var net = Net(t, new Vector3(0f, 0.46f, 0.18f), new Vector3(-8f, 0f, 0f), 0.42f, 0.26f, 5, 3, -0.04f);
            for (int i = 0; i < 4; i++)
                Wear(net, MeshKit.Cylinder(0.024f, 0.024f, 0.05f, 6), Mat.Wood, Cork, new Vector3(-0.15f + i * 0.1f, -0.14f, 0.03f), new Vector3(0f, 0f, 90f));
        }

        private static void AnglerGhoul(HumanoidRig rig, System.Random r)
        {
            Skin(rig, new Color(0.4f, 0.56f, 0.5f), new Color(0.18f, 0.31f, 0.29f), ClawDark);
            BareHead(rig);
            var crab = new Color(0.66f, 0.24f, 0.14f);
            Strip(rig.ArmR, "Claw0", "Claw1", "Claw2");
            var shell = new Vector3(0f, -0.56f, 0f);
            var fore = Forearm(rig.ArmR, shell);
            Wear(fore, MeshKit.Cylinder(0.055f, 0.075f, 0.24f, 8), Mat.Leather, crab * 0.85f, shell);
            var pincer = MeshKit.Pivot(fore, "Pincer", new Vector3(0f, -0.64f, 0.02f), new Vector3(180f, 0f, 0f));
            Wear(pincer, MeshKit.Ball(0.1f, 10, 8), Mat.Leather, crab, new Vector3(0f, 0.08f, 0f), default, new Vector3(0.85f, 1.35f, 0.6f));
            var finger = MeshKit.Lathe("garbPincer", new[] { new Vector2(0.05f, 0f), new Vector2(0.055f, 0.06f), new Vector2(0.035f, 0.16f), new Vector2(0f, 0.25f) }, 6);
            Wear(pincer, finger, Mat.Leather, crab, new Vector3(-0.035f, 0.18f, 0f), new Vector3(0f, 0f, 10f), new Vector3(0.9f, 1f, 0.55f));
            Wear(pincer, finger, Mat.Leather, crab * 1.1f, new Vector3(0.045f, 0.16f, 0f), new Vector3(0f, 0f, -32f), new Vector3(0.7f, 0.9f, 0.5f));
            for (int k = 0; k < 4; k++)
                Wear(pincer, Cone("garbCrabNub", 0.012f, 0.03f), Mat.Leather, ClawDark, new Vector3(-0.07f + (k % 2) * 0.02f, 0.05f + k * 0.05f, 0.02f), new Vector3(0f, 0f, 70f));
            CharacterArt.Flatten(pincer);
            CharacterArt.Flatten(fore);

            var hat = Hat(rig);
            var lure = new[] { new Vector3(0f, 0.18f, 0.1f), new Vector3(0f, 0.3f, 0.13f), new Vector3(0f, 0.38f, 0.21f), new Vector3(0f, 0.38f, 0.3f), new Vector3(0f, 0.32f, 0.36f) };
            for (int k = 1; k < lure.Length; k++) Rod(hat, lure[k - 1], lure[k], 0.016f - k * 0.002f, 0.014f - k * 0.002f, Mat.Leather, new Color(0.3f, 0.42f, 0.38f), 5);
            Glow(hat, MeshKit.Ball(0.04f, 8, 6), SeaFire, lure[lure.Length - 1] + new Vector3(0f, -0.04f, 0f));
            Wear(hat, Cone("garbLureCap", 0.03f, 0.03f), Mat.Leather, new Color(0.3f, 0.42f, 0.38f), lure[lure.Length - 1] + new Vector3(0f, -0.01f, 0f));
            foreach (float x in Sides)
                Wear(hat, MeshKit.Box(new Vector3(0.004f, 0.08f, 0.1f)), Mat.Leather, new Color(0.3f, 0.5f, 0.45f), new Vector3(x * 0.12f, 0.12f, -0.02f), new Vector3(0f, x * 30f, x * -20f));

            var t = rig.Torso;
            var fin = new Color(0.3f, 0.52f, 0.47f);
            for (int k = 0; k < 6; k++)
            {
                float y = 0.68f - k * 0.085f, h = 0.26f - k * 0.03f;
                Wear(t, MeshKit.Box(new Vector3(0.01f, h, 0.012f)), Mat.Bone, new Color(0.55f, 0.6f, 0.52f), new Vector3(0f, y + h * 0.4f, -0.28f + k * 0.012f), new Vector3(-30f, 0f, 0f));
                Wear(t, MeshKit.Box(new Vector3(0.004f, h * 0.85f, 0.09f)), Mat.Leather, fin, new Vector3(0f, y + h * 0.35f, -0.3f + k * 0.012f), new Vector3(-30f, 0f, 0f));
            }
            foreach (float side in Sides)
            {
                var arm = Arm(rig, side);
                Wear(arm, MeshKit.Box(new Vector3(0.004f, 0.16f, 0.09f)), Mat.Leather, fin, new Vector3(side * 0.035f, -0.43f, -0.05f), new Vector3(-20f, 0f, side * 10f));
                Barnacles(t, new Vector3(side * 0.2f, 0.62f, 0.02f), new Vector3(side * 0.4f, 1f, 0.2f), 0.04f, 4, r);
            }
            Kelp(t, new Vector3(-0.13f, 0.58f, 0.12f), 0.36f, 5f);
        }

        private static void AnchorBrute(HumanoidRig rig, System.Random r)
        {
            Bones(rig, new Color(0.55f, 0.6f, 0.52f));
            var grip = Grip(rig);
            if (grip != null) Anchor(grip, r);
            foreach (float side in Sides)
            {
                var arm = Arm(rig, side);
                Strip(arm, "Pad", "Spike0", "Spike1", "Spike2");
                for (int k = 0; k < 3; k++)
                    Wear(arm, Ring(0.11f - k * 0.012f, 0.024f), Mat.Cloth, Rope * (1f - k * 0.06f), new Vector3(side * 0.02f, 0.05f + k * 0.035f, 0f), new Vector3(0f, 0f, -side * 18f));
            }
            var t = rig.Torso;
            Strip(t, "Belt");
            Wear(t, MeshKit.Lathe("garbBarrel", new[] { new Vector2(0.23f, 0f), new Vector2(0.28f, 0.16f), new Vector2(0.3f, 0.3f), new Vector2(0.28f, 0.44f), new Vector2(0.23f, 0.58f) }, 12, true, 290f),
                Mat.Wood, Rotwood, Vector3.zero, new Vector3(0f, -145f, 0f), new Vector3(1f, 1f, 0.85f));
            foreach (float y in new[] { 0.04f, 0.2f, 0.4f, 0.54f })
            {
                float rad = y < 0.1f || y > 0.5f ? 0.245f : 0.3f;
                Wear(t, MeshKit.Lathe("garbHoop" + Mathf.RoundToInt(rad * 1000f), new[] { new Vector2(rad + 0.012f, -0.02f), new Vector2(rad + 0.012f, 0.02f) }, 12, true, 290f),
                    Mat.Steel, Rust, new Vector3(0f, y, 0f), new Vector3(0f, -145f, 0f), new Vector3(1f, 1f, 0.85f));
            }
            Wear(t, MeshKit.Cylinder(0.06f, 0.06f, 0.03f, 10), Mat.Wood, Rotwood * 0.7f, new Vector3(0.09f, 0.3f, 0.25f), new Vector3(90f, 0f, 0f));
            foreach (float side in Sides)
            {
                Strap(t, new Vector3(side * 0.15f, 0.56f, 0.2f), new Vector3(side * 0.15f, 0.7f, 0f), 0.04f, 0.015f, Mat.Cloth, Rope);
                Strap(t, new Vector3(side * 0.15f, 0.7f, 0f), new Vector3(side * 0.15f, 0.56f, -0.2f), 0.04f, 0.015f, Mat.Cloth, Rope);
            }
            Starfish(t, new Vector3(-0.12f, 0.36f, 0.25f), new Vector3(0f, 0f, 20f));
            Barnacles(t, new Vector3(0.18f, 0.12f, 0.2f), new Vector3(0.5f, 0f, 1f), 0.07f, 6, r);
            Kelp(t, new Vector3(-0.2f, 0.56f, 0.15f), 0.4f, 6f);
        }

        private static void TidewardShieldbearer(HumanoidRig rig, System.Random r)
        {
            Bones(rig, DrownedBone);
            BareHead(rig);
            var conchCol = new Color(0.88f, 0.76f, 0.66f);
            var conch = MeshKit.Pivot(rig.Head, "Conch", new Vector3(0f, 0.17f, -0.02f), new Vector3(-14f, 0f, 0f));
            Wear(conch, MeshKit.Lathe("garbConch", new[] { new Vector2(0.155f, 0f), new Vector2(0.15f, 0.06f), new Vector2(0.12f, 0.14f), new Vector2(0.075f, 0.24f), new Vector2(0.03f, 0.33f), new Vector2(0f, 0.37f) }, 12), Mat.Marble, conchCol, Vector3.zero);
            for (int k = 0; k < 14; k++)
            {
                float y = 0.03f + k * 0.022f, rad = Mathf.Lerp(0.155f, 0.04f, y / 0.33f), a = k * 75f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Wear(conch, Cone("garbConchKnob", 0.022f, 0.06f - k * 0.0025f), Mat.Marble, conchCol * 0.85f, new Vector3(0f, y, 0f) + dir * rad, Quaternion.FromToRotation(Vector3.up, (dir + Vector3.up * 0.5f).normalized).eulerAngles);
            }
            Wear(conch, MeshKit.Lathe("garbConchLip", new[] { new Vector2(0.05f, 0f), new Vector2(0.09f, 0.03f), new Vector2(0.11f, 0.08f) }, 10, true, 120f), Mat.Marble, new Color(0.95f, 0.62f, 0.55f), new Vector3(0f, -0.02f, 0.02f), new Vector3(0f, -60f, 0f));

            var shield = Shield(rig);
            if (shield != null)
            {
                var hinge = new Vector3(0f, -0.5f, 0.03f);
                var fan = MeshKit.Pivot(shield, "ShellPlate", hinge + new Vector3(0f, 0f, -0.04f), new Vector3(0f, 0f, 128f));
                Wear(fan, MeshKit.Lathe("garbShellPlate", new[] { new Vector2(0f, 0f), new Vector2(0.96f, 0f), new Vector2(0.96f, 0.03f), new Vector2(0f, 0.03f) }, 12, true, 104f), Mat.Marble, conchCol * 0.7f, Vector3.zero, new Vector3(90f, 0f, 0f));
                for (int i = 0; i < 9; i++)
                {
                    float a = -46f + i * 11.5f;
                    var dir = Quaternion.Euler(0f, 0f, -a) * Vector3.up;
                    var col = i % 2 == 0 ? conchCol : conchCol * 0.82f;
                    Wear(shield, MeshKit.Box(new Vector3(0.11f, 0.98f, 0.04f + (i % 2) * 0.02f)), Mat.Marble, col, hinge + dir * 0.49f, new Vector3(0f, 0f, -a));
                    Wear(shield, MeshKit.Ball(0.06f, 8, 6), Mat.Marble, col, hinge + dir * 0.98f, default, new Vector3(1f, 0.7f, 0.5f));
                }
                foreach (float x in Sides)
                    Wear(shield, MeshKit.Box(new Vector3(0.12f, 0.1f, 0.05f)), Mat.Marble, conchCol * 0.75f, hinge + new Vector3(x * 0.1f, 0.02f, 0f), new Vector3(0f, 0f, x * 20f));
                Barnacles(shield, new Vector3(0.18f, 0.1f, 0.06f), Vector3.forward, 0.09f, 6, r);
                Barnacles(shield, new Vector3(-0.2f, 0.25f, 0.06f), Vector3.forward, 0.06f, 4, r);
                Kelp(shield, new Vector3(-0.05f, -0.45f, 0.06f), 0.3f, 4f);
            }

            var grip = Grip(rig);
            if (grip != null)
            {
                Rod(grip, new Vector3(0f, -0.55f, 0f), new Vector3(0f, 1.02f, 0f), 0.02f, 0.02f, Mat.Wood, Rotwood, 6);
                Wear(grip, MeshKit.Box(new Vector3(0.26f, 0.035f, 0.03f)), Mat.Steel, Verdigris, new Vector3(0f, 1.02f, 0f));
                foreach (float x in new[] { -0.115f, 0f, 0.115f })
                {
                    float len = x == 0f ? 0.3f : 0.22f;
                    Wear(grip, MeshKit.Box(new Vector3(0.022f, len, 0.022f)), Mat.Steel, Verdigris, new Vector3(x, 1.02f + len * 0.5f, 0f));
                    Wear(grip, Cone("garbTine", 0.024f, 0.08f), Mat.Steel, Verdigris, new Vector3(x, 1.02f + len, 0f));
                    Wear(grip, MeshKit.Box(new Vector3(0.012f, 0.05f, 0.012f)), Mat.Steel, Verdigris, new Vector3(x - 0.018f, 1.02f + len - 0.02f, 0f), new Vector3(0f, 0f, -35f));
                }
                for (int k = 0; k < 3; k++)
                    Wear(grip, MeshKit.Cylinder(0.03f, 0.03f, 0.022f, 6), Mat.Cloth, Rope, new Vector3(0f, 0.86f + k * 0.03f, 0f));
            }
        }

        private static void CoralNecromancer(HumanoidRig rig, System.Random r)
        {
            Bones(rig, DrownedBone);
            Robes(rig, new Color(0.12f, 0.24f, 0.26f), new Color(0.1f, 0.2f, 0.22f), new Color(0.08f, 0.16f, 0.17f));
            Strip(rig.Head, "Horn");
            var hat = Hat(rig);
            foreach (float side in Sides)
                CoralBranch(hat, new Vector3(side * 0.09f, 0.26f, -0.03f), new Vector3(side * 0.55f, 1f, -0.25f).normalized, 0.17f, 0.026f, 3, side, r);

            var t = rig.Torso;
            var front = Net(t, new Vector3(0f, 0.5f, 0.2f), new Vector3(-22f, 0f, 0f), 0.48f, 0.26f, 6, 3, -0.04f);
            var back = Net(t, new Vector3(0f, 0.48f, -0.2f), new Vector3(20f, 0f, 0f), 0.5f, 0.3f, 6, 3, 0.04f);
            for (int i = 0; i < 3; i++)
                Glow(front, MeshKit.Ball(0.045f, 8, 6), SeaFire * 0.35f, new Vector3(-0.16f + i * 0.16f, -0.15f, 0.04f));
            for (int i = 0; i < 2; i++)
                Wear(front, MeshKit.Cylinder(0.024f, 0.024f, 0.05f, 6), Mat.Wood, Cork, new Vector3(-0.08f + i * 0.16f, -0.15f, 0.04f), new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 4; i++)
                Wear(back, MeshKit.Cylinder(0.024f, 0.024f, 0.05f, 6), Mat.Wood, Cork, new Vector3(-0.18f + i * 0.12f, -0.16f, -0.03f), new Vector3(0f, 0f, 90f));

            var grip = Grip(rig, "Orb");
            if (grip == null) return;
            var drift = new Color(0.52f, 0.48f, 0.42f);
            var staff = new[] { new Vector3(0f, -1.3f, 0f), new Vector3(0.03f, -0.6f, 0.01f), new Vector3(-0.02f, 0.1f, 0f), new Vector3(0.02f, 0.8f, 0f), new Vector3(0f, 0.96f, -0.05f), new Vector3(0f, 1.05f, -0.14f), new Vector3(0f, 1.02f, -0.25f), new Vector3(0f, 0.95f, -0.29f) };
            for (int k = 1; k < staff.Length; k++)
                Rod(grip, staff[k - 1], staff[k], 0.032f - k * 0.0025f, 0.03f - k * 0.0025f, Mat.Wood, drift, 6);
            Barnacles(grip, new Vector3(0.02f, 0.5f, 0.02f), Vector3.forward, 0.04f, 4, r);
            Chain(grip, new Vector3(0f, 0.95f, -0.28f), new Vector3(0f, 0.95f, -0.19f), 0.014f, Mat.Steel, Verdigris);
            Wear(grip, MeshKit.Cylinder(0.065f, 0.035f, 0.03f, 8), Mat.Steel, Verdigris, new Vector3(0f, 0.95f, -0.17f), new Vector3(-90f, 0f, 0f));
            Wear(grip, MeshKit.Cylinder(0.06f, 0.06f, 0.02f, 8), Mat.Steel, Verdigris, new Vector3(0f, 0.95f, -0.01f), new Vector3(-90f, 0f, 0f));
            for (int i = 0; i < 4; i++)
                Wear(grip, MeshKit.Box(new Vector3(0.01f, 0.01f, 0.15f)), Mat.Steel, Verdigris, new Vector3(0f, 0.95f, -0.09f) + Quaternion.Euler(0f, 0f, 45f + i * 90f) * Vector3.up * 0.055f);
            var orb = grip.Find("Orb");
            if (orb != null)
            {
                orb.localPosition = new Vector3(0f, 0.95f, -0.14f);
                orb.localRotation = Quaternion.Euler(90f, 0f, 0f);
                orb.localScale = Vector3.one * 0.6f;
            }
        }

        private static void CoralBranch(Transform p, Vector3 at, Vector3 dir, float length, float radius, int depth, float side, System.Random r)
        {
            var end = at + dir * length;
            Rod(p, at, end, radius, radius * 0.75f, Mat.Bone, Coral, 5);
            Wear(p, MeshKit.Ball(radius * 0.8f, 6, 4), Mat.Bone, Coral, end);
            if (depth == 0) return;
            foreach (float turn in new[] { -1f, 1f })
            {
                var next = Quaternion.Euler(Range(r, -20f, 10f), 0f, turn * Range(r, 22f, 38f) * side) * dir;
                CoralBranch(p, end, next.normalized, length * 0.72f, radius * 0.7f, depth - 1, side, r);
            }
        }

        private static void Anchor(Transform grip, System.Random r)
        {
            Wear(grip, MeshKit.Cylinder(0.032f, 0.028f, 1.07f, 8), Mat.Steel, Rust, new Vector3(0f, -0.15f, 0f));
            Wear(grip, Ring(0.07f, 0.016f), Mat.Steel, Rust, new Vector3(0f, -0.23f, 0f), new Vector3(0f, 0f, 90f));
            Wear(grip, MeshKit.Box(new Vector3(0.045f, 0.045f, 0.5f)), Mat.Wood, Rotwood, new Vector3(0f, -0.06f, 0f));
            Wear(grip, MeshKit.Ball(0.05f, 8, 6), Mat.Steel, Rust, new Vector3(0f, 0.92f, 0f));
            foreach (float side in Sides)
            {
                var prev = new Vector3(0f, 0.92f, 0f);
                for (int k = 1; k <= 4; k++)
                {
                    float a = k * 22f * Mathf.Deg2Rad;
                    var p = new Vector3(side * Mathf.Sin(a) * 0.3f, 0.92f - (1f - Mathf.Cos(a)) * 0.3f, 0f);
                    Rod(grip, prev, p, 0.036f - k * 0.003f, 0.033f - k * 0.003f, Mat.Steel, Rust, 8);
                    prev = p;
                }
                Wear(grip, MeshKit.Box(new Vector3(0.12f, 0.12f, 0.022f)), Mat.Steel, Rust, prev + new Vector3(side * 0.02f, -0.03f, 0f), new Vector3(0f, 0f, 45f));
            }
            Barnacles(grip, new Vector3(0f, 0.5f, 0.03f), Vector3.forward, 0.05f, 4, r);
            Barnacles(grip, new Vector3(0.1f, 0.88f, 0.03f), Vector3.forward, 0.04f, 3, r);
        }

        private static void Starfish(Transform p, Vector3 at, Vector3 euler)
        {
            var s = MeshKit.Pivot(p, "Starfish", at, euler);
            for (int i = 0; i < 5; i++)
                Wear(s, Cone("garbStarArm", 0.013f, 0.05f), Mat.Leather, new Color(0.85f, 0.45f, 0.25f), Vector3.zero, new Vector3(0f, 0f, i * 72f), new Vector3(1f, 1f, 0.45f));
        }
    }
}
