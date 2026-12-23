using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color GhoulSkin = new Color(0.46f, 0.52f, 0.42f);
        private static readonly Color GhoulEye = new Color(0.85f, 1f, 0.45f);
        private static readonly Color HoarderSkin = new Color(0.66f, 0.56f, 0.42f);
        private static readonly Color HoarderGold = new Color(1f, 0.82f, 0.3f);

        private static void BuildGhoul(HumanoidRig rig)
        {
            FleshBody(rig, new FleshLook { Skin = GhoulSkin, Girth = 0.78f, Limb = 0.88f, Reach = 1.28f, Claws = true });
            var hide = GhoulSkin * 0.72f;
            var tooth = new Color(0.72f, 0.68f, 0.5f);
            var t = rig.Torso;

            for (int k = 0; k < 5; k++)
                foreach (float side in new[] { -1f, 1f })
                    Tinted(t, "Rib", MeshKit.Box(new Vector3(0.1f - k * 0.008f, 0.016f, 0.02f)), Mat.Bone, GhoulSkin * 1.12f,
                        new Vector3(side * 0.07f, 0.44f - k * 0.055f, 0.118f - k * 0.004f), new Vector3(0f, side * -18f, side * (14f + k * 4f)));
            Tinted(t, "Hump", MeshKit.Ball(0.16f, 10, 8), Mat.Bone, hide, new Vector3(0f, 0.54f, -0.12f), Vector3.zero, new Vector3(1.4f, 1f, 1f));
            for (int k = 0; k < 7; k++)
                Tinted(t, "SpineKnob", MeshKit.Ball(0.03f - k * 0.002f, 6, 4), Mat.Bone, GhoulSkin * 1.2f, new Vector3(0f, 0.62f - k * 0.085f, -0.2f + k * 0.018f));
            Tinted(t, "Gut", MeshKit.Ball(0.1f, 9, 7), Mat.Bone, hide * 1.1f, new Vector3(0f, 0.08f, 0.05f), Vector3.zero, new Vector3(1f, 0.7f, 0.8f));

            var head = rig.Head;
            Tinted(head, "Skull", MeshKit.Ball(0.12f, 10, 8), Mat.Bone, GhoulSkin, new Vector3(0f, 0.14f, -0.03f), Vector3.zero, new Vector3(0.9f, 1.05f, 1.25f));
            Tinted(head, "Snout", MeshKit.Box(new Vector3(0.15f, 0.09f, 0.14f)), Mat.Bone, GhoulSkin * 0.92f, new Vector3(0f, 0.07f, 0.1f), new Vector3(8f, 0f, 0f));
            Tinted(head, "Jaw", MeshKit.Box(new Vector3(0.14f, 0.04f, 0.15f)), Mat.Bone, hide, new Vector3(0f, -0.01f, 0.09f), new Vector3(22f, 0f, 0f));
            Tinted(head, "Maw", MeshKit.Box(new Vector3(0.13f, 0.05f, 0.04f)), Mat.Dark, new Color(0.12f, 0.03f, 0.03f), new Vector3(0f, 0.025f, 0.165f), new Vector3(12f, 0f, 0f));
            for (int i = 0; i < 7; i++)
            {
                float x = -0.054f + i * 0.018f;
                Tinted(head, "Fang", MeshKit.Lathe("ghoulFang", new[] { new Vector2(0.007f, 0f), new Vector2(0f, 0.04f) }, 4), Mat.Bone, tooth, new Vector3(x, 0.05f, 0.168f), new Vector3(180f, 0f, x * 60f));
                Tinted(head, "LowFang", MeshKit.Lathe("ghoulFang", new[] { new Vector2(0.007f, 0f), new Vector2(0f, 0.035f) }, 4), Mat.Bone, tooth, new Vector3(x, 0.0f, 0.17f), new Vector3(10f, 0f, -x * 60f));
            }
            Tinted(head, "Brow", MeshKit.Box(new Vector3(0.17f, 0.03f, 0.05f)), Mat.Bone, hide, new Vector3(0f, 0.19f, 0.1f), new Vector3(-10f, 0f, 0f));
            var eyeL = Lit(head, "EyeL", MeshKit.Ball(0.014f, 5, 4), GhoulEye * 0.9f, new Vector3(-0.04f, 0.165f, 0.115f));
            var eyeR = Lit(head, "EyeR", MeshKit.Ball(0.014f, 5, 4), GhoulEye * 0.9f, new Vector3(0.04f, 0.165f, 0.115f));
            foreach (float side in new[] { -1f, 1f })
                Tinted(head, "Ear", MeshKit.Lathe("ghoulEar", new[] { new Vector2(0.03f, 0f), new Vector2(0.015f, 0.06f), new Vector2(0f, 0.11f) }, 4), Mat.Bone, GhoulSkin * 0.9f,
                    new Vector3(side * 0.1f, 0.15f, -0.02f), new Vector3(-30f, 0f, side * -70f), new Vector3(1f, 1f, 0.4f));
            for (int k = 0; k < 9; k++)
            {
                float a = (-100f + k * 25f) * Mathf.Deg2Rad;
                Tinted(head, "Hair", MeshKit.Box(new Vector3(0.016f, 0.2f + (k % 3) * 0.07f, 0.01f)), Mat.Cloth, new Color(0.09f, 0.09f, 0.08f),
                    new Vector3(Mathf.Sin(a) * 0.09f, 0.1f - (k % 3) * 0.03f, -Mathf.Cos(a) * 0.1f - 0.05f), new Vector3(-14f, 0f, Mathf.Sin(a) * 9f));
            }

            Tinted(rig.Hips, "Rags", MeshKit.Lathe("ghoulRags", new[] { new Vector2(0.17f, -0.32f), new Vector2(0.16f, 0f), new Vector2(0.14f, 0.06f) }, 7), Mat.Cloth, new Color(0.25f, 0.22f, 0.18f), Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f + 15f;
                Tinted(rig.Hips, "RagStrip", MeshKit.Box(new Vector3(0.06f, 0.22f + (i % 2) * 0.1f, 0.01f)), Mat.Cloth, new Color(0.2f, 0.18f, 0.15f),
                    Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.4f, 0.16f), new Vector3(6f, a, 0f));
            }

            rig.GlowRenderers = new[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
            rig.Torso.localRotation = Quaternion.Euler(30f, 0f, 0f) * rig.Torso.localRotation;
            rig.Head.localRotation = Quaternion.Euler(-24f, 0f, 0f) * rig.Head.localRotation;
            rig.StrideLength = 1.0f;
        }

        private static void BuildHoarder(HumanoidRig rig)
        {
            FleshBody(rig, new FleshLook { Skin = HoarderSkin, Girth = 1.35f, Belly = 1.3f, Limb = 1.05f });
            var jowl = HoarderSkin * 0.88f;
            var cloth = new Color(0.32f, 0.12f, 0.1f);
            var t = rig.Torso;

            Tinted(rig.Hips, "Breeches", MeshKit.Lathe("hoarderBreeches", new[] { new Vector2(0.24f, -0.3f), new Vector2(0.23f, 0f), new Vector2(0.2f, 0.08f) }, 10), Mat.Cloth, cloth * 0.8f, Vector3.zero);
            Tinted(rig.Hips, "Belt", MeshKit.Cylinder(0.25f, 0.25f, 0.05f, 10), Mat.Leather, new Color(0.3f, 0.2f, 0.12f), new Vector3(0f, 0.08f, 0.01f), Vector3.zero, new Vector3(1f, 1f, 0.95f));
            Tinted(rig.Hips, "Buckle", MeshKit.Box(new Vector3(0.07f, 0.06f, 0.02f)), Mat.Gold, HoarderGold, new Vector3(0f, 0.08f, 0.25f));
            for (int i = 0; i < 4; i++)
            {
                float a = (-70f + i * 46f) * Mathf.Deg2Rad;
                Tinted(rig.Hips, "Purse", MeshKit.Ball(0.055f, 7, 5), Mat.Leather, new Color(0.38f, 0.26f, 0.14f) * (0.9f + 0.05f * i),
                    new Vector3(Mathf.Sin(a) * 0.26f, -0.02f, Mathf.Cos(a) * 0.24f), Vector3.zero, new Vector3(1f, 1.3f, 0.9f));
            }
            Tinted(t, "Vest", MeshKit.Lathe("hoarderVest", new[] { new Vector2(0.27f, 0.05f), new Vector2(0.3f, 0.25f), new Vector2(0.27f, 0.42f), new Vector2(0.17f, 0.56f) }, 10, true, 240f),
                Mat.Cloth, cloth, Vector3.zero, new Vector3(0f, 60f, 0f), new Vector3(1f, 1f, 0.8f));
            for (int i = 0; i < 3; i++)
                Tinted(t, "Chain", MeshKit.Cylinder(0.12f - i * 0.02f, 0.12f - i * 0.02f, 0.015f, 10), Mat.Gold, HoarderGold, new Vector3(0f, 0.5f - i * 0.05f, 0.05f + i * 0.02f), new Vector3(-55f + i * 8f, 0f, 0f));

            var sack = MeshKit.Pivot(t, "SackRoot", new Vector3(0.05f, 0.55f, -0.36f), new Vector3(10f, 0f, 15f));
            Tinted(sack, "Sack", MeshKit.Ball(0.42f, 11, 9), Mat.Cloth, new Color(0.45f, 0.32f, 0.16f), Vector3.zero, Vector3.zero, new Vector3(1f, 1.15f, 0.9f));
            for (int i = 0; i < 4; i++)
                Tinted(sack, "Patch", MeshKit.Box(new Vector3(0.12f, 0.1f, 0.02f)), Mat.Cloth, new Color(0.36f, 0.26f, 0.14f), Quaternion.Euler(0f, 150f + i * 22f, i * 25f) * new Vector3(0f, 0.04f * i, 0.4f), new Vector3(0f, 150f + i * 22f, 0f));
            Tinted(sack, "SackTie", MeshKit.Cylinder(0.08f, 0.06f, 0.15f, 6), Mat.Leather, new Color(0.3f, 0.2f, 0.12f), new Vector3(0.06f, 0.46f, 0.05f), new Vector3(20f, 0f, 10f));
            for (int i = 0; i < 9; i++)
                MeshKit.Part(sack, "Coin" + i, MeshKit.Cylinder(0.05f, 0.05f, 0.012f, 8), Mat.Gold, new Vector3(-0.16f + (i % 5) * 0.075f, 0.42f + (i % 2) * 0.05f, 0.04f - (i / 5) * 0.08f), new Vector3(70f, i * 30f, 0f));
            WeakPoint.Add(t, new Vector3(0.05f, 0.62f, -0.5f), 0.12f, HoarderGold);
            foreach (float side in new[] { -1f, 1f })
                Tinted(t, "Strap", MeshKit.Box(new Vector3(0.05f, 0.5f, 0.02f)), Mat.Leather, new Color(0.3f, 0.2f, 0.12f), new Vector3(side * 0.13f, 0.38f, 0.2f), new Vector3(-8f, 0f, side * 10f));

            var head = rig.Head;
            Tinted(head, "Pate", MeshKit.Ball(0.14f, 10, 8), Mat.Bone, HoarderSkin, new Vector3(0f, 0.13f, 0f), Vector3.zero, new Vector3(1.05f, 0.95f, 1f));
            Tinted(head, "Jowls", MeshKit.Ball(0.13f, 10, 7), Mat.Bone, jowl, new Vector3(0f, 0.03f, 0.03f), Vector3.zero, new Vector3(1.35f, 0.75f, 1f));
            Tinted(head, "Nose", MeshKit.Lathe("hoarderNose", new[] { new Vector2(0.035f, 0f), new Vector2(0.03f, 0.05f), new Vector2(0f, 0.09f) }, 6), Mat.Bone, HoarderSkin * 1.05f,
                new Vector3(0f, 0.12f, 0.12f), new Vector3(70f, 0f, 0f));
            Tinted(head, "Mouth", MeshKit.Box(new Vector3(0.1f, 0.015f, 0.02f)), Mat.Dark, new Color(0.1f, 0.04f, 0.03f), new Vector3(0f, 0.05f, 0.155f));
            Tinted(head, "GoldTooth", MeshKit.Box(new Vector3(0.016f, 0.02f, 0.01f)), Mat.Gold, HoarderGold, new Vector3(0.022f, 0.052f, 0.162f));
            var eyeL = Lit(head, "EyeL", MeshKit.Ball(0.012f, 5, 4), HoarderGold * 0.8f, new Vector3(-0.045f, 0.16f, 0.125f));
            var eyeR = Lit(head, "EyeR", MeshKit.Ball(0.012f, 5, 4), HoarderGold * 0.8f, new Vector3(0.045f, 0.16f, 0.125f));
            foreach (float side in new[] { -1f, 1f })
                Tinted(head, "Ear", MeshKit.Ball(0.04f, 7, 5), Mat.Bone, jowl, new Vector3(side * 0.14f, 0.12f, -0.01f), Vector3.zero, new Vector3(0.4f, 1f, 0.7f));
            Tinted(head, "Cap", MeshKit.Lathe("hoarderCap", new[] { new Vector2(0.15f, 0f), new Vector2(0.14f, 0.05f), new Vector2(0.09f, 0.12f), new Vector2(0.03f, 0.2f), new Vector2(0f, 0.2f) }, 9),
                Mat.Cloth, cloth, new Vector3(0f, 0.2f, -0.01f), new Vector3(-14f, 0f, 10f));
            Tinted(head, "Circlet", MeshKit.Cylinder(0.15f, 0.15f, 0.03f, 10), Mat.Gold, HoarderGold, new Vector3(0f, 0.21f, -0.01f), new Vector3(-14f, 0f, 10f));
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
                for (int i = 0; i < 2; i++)
                    Tinted(arm, "Ring", MeshKit.Cylinder(0.02f, 0.02f, 0.014f, 6), Mat.Gold, HoarderGold, new Vector3(-0.02f + i * 0.03f, -0.71f, 0.01f));
            Tinted(rig.ArmR, "Pouch", MeshKit.Ball(0.1f, 7, 5), Mat.Leather, new Color(0.38f, 0.26f, 0.14f), new Vector3(0f, -0.76f, 0.05f), Vector3.zero, new Vector3(1f, 1.25f, 1f));

            rig.GlowRenderers = new[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
            rig.Torso.localRotation = Quaternion.Euler(22f, 0f, 0f) * rig.Torso.localRotation;
            rig.Head.localRotation = Quaternion.Euler(-16f, 0f, 0f) * rig.Head.localRotation;
            rig.StrideLength = 1.3f;
        }
    }
}
