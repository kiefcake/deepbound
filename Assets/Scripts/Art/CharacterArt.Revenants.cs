using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color PiperSoul = new Color(0.4f, 1f, 0.9f);
        private static readonly Color PiperSkin = new Color(0.5f, 0.52f, 0.5f);
        private static readonly Color FrostSkin = new Color(0.68f, 0.76f, 0.86f);
        private static readonly Color FrostIce = new Color(0.5f, 0.8f, 1f);

        private static void BuildBonePiper(HumanoidRig rig)
        {
            FleshBody(rig, new FleshLook { Skin = PiperSkin, Girth = 0.8f, Limb = 0.82f, Reach = 1.12f });
            var felt = new Color(0.16f, 0.13f, 0.12f);
            var coat = new Color(0.22f, 0.32f, 0.31f);
            var bone = new Color(0.82f, 0.78f, 0.66f);

            Tinted(rig.Hips, "Coat", MeshKit.Lathe("piperCoat", new[]
            {
                new Vector2(0.4f, -0.88f), new Vector2(0.3f, -0.5f), new Vector2(0.2f, -0.12f), new Vector2(0.17f, 0.08f),
            }, 9, true, 250f), Mat.Cloth, coat, Vector3.zero, new Vector3(0f, 55f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float a = 70f + i * 38f;
                Tinted(rig.Hips, "CoatTail", MeshKit.Box(new Vector3(0.1f, 0.3f + (i % 3) * 0.12f, 0.012f)), Mat.Cloth, coat * 0.8f,
                    Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.95f, 0.38f), new Vector3(6f, a, 0f));
            }
            Tinted(rig.Torso, "CoatBody", MeshKit.Lathe("piperCoatBody", new[]
            {
                new Vector2(0.17f, -0.02f), new Vector2(0.2f, 0.22f), new Vector2(0.21f, 0.46f), new Vector2(0.12f, 0.6f),
            }, 10, true, 270f), Mat.Cloth, coat * 1.1f, Vector3.zero, new Vector3(0f, 45f, 0f), new Vector3(1f, 1f, 0.8f));
            for (int i = 0; i < 4; i++)
                Tinted(rig.Torso, "Toggle", MeshKit.Box(new Vector3(0.05f, 0.016f, 0.016f)), Mat.Bone, bone, new Vector3(0.04f, 0.14f + i * 0.1f, 0.15f));

            var head = rig.Head;
            Tinted(head, "Scalp", MeshKit.Ball(0.12f, 10, 8), Mat.Bone, PiperSkin * 0.9f, new Vector3(0f, 0.13f, -0.02f), Vector3.zero, new Vector3(0.9f, 1.1f, 1f));
            Tinted(head, "SkullMask", MeshKit.Lathe("piperMask", new[]
            {
                new Vector2(0.11f, -0.04f), new Vector2(0.125f, 0.08f), new Vector2(0.12f, 0.2f), new Vector2(0.06f, 0.26f), new Vector2(0f, 0.27f),
            }, 10, true, 170f), Mat.Bone, bone, new Vector3(0f, 0f, 0.01f), new Vector3(0f, 95f, 0f), new Vector3(1f, 1f, 1.1f));
            foreach (float side in new[] { -1f, 1f })
                Tinted(head, "Socket", MeshKit.Ball(0.026f, 6, 4), Mat.Dark, new Color(0.03f, 0.03f, 0.03f), new Vector3(side * 0.042f, 0.15f, 0.12f), Vector3.zero, new Vector3(1.1f, 0.9f, 0.5f));
            var eyeL = Lit(head, "EyeL", MeshKit.Ball(0.01f, 5, 4), PiperSoul * 0.8f, new Vector3(-0.042f, 0.15f, 0.128f));
            var eyeR = Lit(head, "EyeR", MeshKit.Ball(0.01f, 5, 4), PiperSoul * 0.8f, new Vector3(0.042f, 0.15f, 0.128f));
            for (int i = 0; i < 5; i++)
                Tinted(head, "MaskTooth", MeshKit.Box(new Vector3(0.012f, 0.022f, 0.01f)), Mat.Bone, bone * 0.9f, new Vector3(-0.03f + i * 0.015f, 0.05f, 0.128f));
            Tinted(head, "HatBrim", MeshKit.Cylinder(0.3f, 0.3f, 0.018f, 16), Mat.Leather, felt, new Vector3(0f, 0.24f, 0f), new Vector3(-6f, 0f, 4f));
            Tinted(head, "HatCrown", MeshKit.Lathe("piperHat", new[] { new Vector2(0.13f, 0f), new Vector2(0.12f, 0.12f), new Vector2(0.09f, 0.26f), new Vector2(0.03f, 0.34f), new Vector2(0f, 0.34f) }, 10),
                Mat.Leather, felt, new Vector3(0f, 0.25f, 0f), new Vector3(-14f, 0f, 10f));
            Tinted(head, "HatBand", MeshKit.Cylinder(0.132f, 0.128f, 0.025f, 12), Mat.Cloth, new Color(0.15f, 0.45f, 0.42f), new Vector3(0f, 0.27f, 0f), new Vector3(-6f, 0f, 4f));
            Tinted(head, "Feather", MeshKit.Box(new Vector3(0.03f, 0.3f, 0.008f)), Mat.Cloth, new Color(0.88f, 0.9f, 0.86f), new Vector3(0.13f, 0.38f, -0.05f), new Vector3(-25f, 20f, -30f));

            var bag = MeshKit.Pivot(rig.Torso, "PipeBag", new Vector3(-0.22f, 0.38f, 0.08f), new Vector3(0f, 0f, 15f));
            Tinted(bag, "BagHide", MeshKit.Ball(0.18f, 10, 8), Mat.Leather, new Color(0.36f, 0.26f, 0.2f), Vector3.zero, Vector3.zero, new Vector3(0.85f, 1f, 1.15f));
            for (int k = 0; k < 5; k++)
                Tinted(bag, "BagRib", MeshKit.Lathe("piperRib", new[] { new Vector2(0.19f, 0f), new Vector2(0.19f, 0.016f) }, 10, true, 180f), Mat.Bone, bone,
                    new Vector3(0f, -0.12f + k * 0.06f, 0f), new Vector3(0f, -90f, 0f), new Vector3(0.9f, 1f, 1.2f));
            WeakPoint.Add(rig.Torso, new Vector3(-0.24f, 0.38f, 0.16f), 0.08f, PiperSoul);
            var glow = new List<Renderer> { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
            for (int i = 0; i < 3; i++)
            {
                float len = 0.5f + i * 0.14f;
                var drone = MeshKit.Pivot(rig.Torso, "Drone" + i, new Vector3(-0.2f + i * 0.035f, 0.46f, 0.02f - i * 0.03f), new Vector3(-28f - i * 6f, 0f, 12f - i * 6f));
                Tinted(drone, "DroneBone", MeshKit.Cylinder(0.02f, 0.015f, len, 6), Mat.Bone, bone, new Vector3(0f, len * 0.5f, 0f));
                Tinted(drone, "DroneKnob", MeshKit.Ball(0.034f, 6, 4), Mat.Bone, bone, new Vector3(0f, len, 0f));
                glow.Add(Lit(drone, "DroneGlow", MeshKit.Ball(0.02f, 6, 4), PiperSoul * 0.75f, new Vector3(0f, len + 0.028f, 0f)).GetComponent<Renderer>());
            }

            var chanter = MeshKit.Pivot(head, "Chanter", new Vector3(0f, 0.05f, 0.14f), new Vector3(58f, 0f, 0f));
            Tinted(chanter, "ChanterBone", MeshKit.Cylinder(0.016f, 0.024f, 0.36f, 6), Mat.Bone, bone, new Vector3(0f, 0.18f, 0f));
            for (int i = 0; i < 4; i++)
                glow.Add(Lit(chanter, "Hole", MeshKit.Ball(0.009f, 5, 3), PiperSoul * 0.8f, new Vector3(0f, 0.1f + i * 0.055f, 0.02f)).GetComponent<Renderer>());
            Tinted(chanter, "ChanterBell", MeshKit.Cylinder(0.025f, 0.045f, 0.05f, 8), Mat.Bone, bone, new Vector3(0f, 0.37f, 0f));

            rig.GlowColor = PiperSoul * 0.6f;
            rig.GlowRenderers = glow.ToArray();
            rig.Torso.localRotation = Quaternion.Euler(10f, 0f, 0f) * rig.Torso.localRotation;
            rig.StrideLength = 1.05f;
        }

        private static void BuildFrostWight(HumanoidRig rig, Transform grip)
        {
            FleshBody(rig, new FleshLook { Skin = FrostSkin, Girth = 0.95f, Limb = 1f, Claws = true });
            var rime = FrostIce * 0.32f;
            var rag = new Color(0.36f, 0.42f, 0.5f);

            Tinted(rig.Hips, "Shroud", MeshKit.Lathe("wightShroud", new[] { new Vector2(0.24f, -0.5f), new Vector2(0.2f, -0.1f), new Vector2(0.17f, 0.08f) }, 9), Mat.Cloth, rag, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 10f;
                Tinted(rig.Hips, "FrozenRag", MeshKit.Box(new Vector3(0.07f, 0.22f + (i % 3) * 0.08f, 0.014f)), Mat.Cloth, rag * 0.85f,
                    Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.58f, 0.2f), new Vector3(4f, a, 0f));
                Lit(rig.Hips, "RagIcicle", MeshKit.Lathe("icicle", new[] { new Vector2(0.012f, 0f), new Vector2(0f, 0.09f) }, 4), rime,
                    Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.72f - (i % 3) * 0.06f, 0.2f), new Vector3(180f, 0f, 0f));
            }

            var t = rig.Torso;
            var growth = MeshKit.Pivot(t, "IceGrowth", new Vector3(0.18f, 0.6f, -0.04f), new Vector3(0f, 0f, -20f));
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51f;
                float len = 0.22f + (i % 3) * 0.1f;
                Lit(growth, "IceSpur", MeshKit.Lathe("iceSpur", new[] { new Vector2(0.05f, 0f), new Vector2(0.03f, len * 0.5f), new Vector2(0f, len) }, 5), FrostIce * 0.42f,
                    Quaternion.Euler(0f, a, 0f) * new Vector3(0.04f, 0f, 0.02f), new Vector3(-20f - (i % 2) * 18f, a, 0f));
            }
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3((i % 2 == 0 ? -1f : 1f) * (0.06f + (i % 3) * 0.05f), 0.2f + i * 0.06f, -0.15f);
                Tinted(t, "Crust", MeshKit.Box(new Vector3(0.09f, 0.06f, 0.03f)), Mat.Glow, rime, at, new Vector3(0f, 0f, i * 23f));
            }
            Tinted(t, "Cowl", MeshKit.Lathe("wightCowl", new[] { new Vector2(0.2f, 0.42f), new Vector2(0.18f, 0.58f), new Vector2(0.11f, 0.66f) }, 9, true, 260f), Mat.Cloth, rag * 1.1f, Vector3.zero, new Vector3(0f, 50f, 0f));

            var head = rig.Head;
            Tinted(head, "Skull", MeshKit.Ball(0.125f, 10, 8), Mat.Bone, FrostSkin * 0.95f, new Vector3(0f, 0.13f, 0f), Vector3.zero, new Vector3(0.95f, 1.08f, 1.05f));
            Tinted(head, "Cheeks", MeshKit.Box(new Vector3(0.17f, 0.06f, 0.06f)), Mat.Bone, FrostSkin * 0.8f, new Vector3(0f, 0.09f, 0.09f));
            Tinted(head, "Mouth", MeshKit.Box(new Vector3(0.08f, 0.018f, 0.02f)), Mat.Dark, new Color(0.04f, 0.06f, 0.1f), new Vector3(0f, 0.045f, 0.115f));
            var eyeL = Lit(head, "EyeL", MeshKit.Ball(0.014f, 5, 4), FrostIce * 0.6f, new Vector3(-0.042f, 0.15f, 0.11f));
            var eyeR = Lit(head, "EyeR", MeshKit.Ball(0.014f, 5, 4), FrostIce * 0.6f, new Vector3(0.042f, 0.15f, 0.11f));
            for (int i = 0; i < 6; i++)
                Lit(head, "Beard", MeshKit.Lathe("icicle", new[] { new Vector2(0.012f, 0f), new Vector2(0f, 0.09f) }, 4), rime,
                    new Vector3(-0.05f + i * 0.02f, 0.02f, 0.1f), new Vector3(180f, 0f, 0f), new Vector3(1f, 0.8f + (i % 3) * 0.35f, 1f));
            for (int i = 0; i < 5; i++)
            {
                float a = -50f + i * 25f;
                Lit(head, "IceShard" + i, MeshKit.Lathe("iceShard", new[] { new Vector2(0.03f, 0f), new Vector2(0f, 0.18f + (i % 2) * 0.08f) }, 4), FrostIce * 0.36f,
                    new Vector3(0f, 0.24f, 0f) + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.09f), new Vector3(15f, a, 0f));
            }
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
                for (int i = 0; i < 3; i++)
                    Lit(arm, "ArmIcicle", MeshKit.Lathe("icicle", new[] { new Vector2(0.012f, 0f), new Vector2(0f, 0.09f) }, 4), rime,
                        new Vector3(0f, -0.38f - i * 0.08f, -0.04f), new Vector3(150f, 0f, 0f));

            Tinted(grip, "Handle", MeshKit.Cylinder(0.02f, 0.02f, 0.14f, 5), Mat.Leather, new Color(0.25f, 0.2f, 0.16f), new Vector3(0f, -0.05f, 0f));
            Lit(grip, "IceBlade", MeshKit.Box(new Vector3(0.07f, 0.75f, 0.02f)), FrostIce * 0.32f, new Vector3(0f, 0.42f, 0f));

            rig.GlowColor = FrostIce * 0.6f;
            rig.GlowRenderers = new[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
            rig.Torso.localRotation = Quaternion.Euler(8f, 0f, 4f) * rig.Torso.localRotation;
            rig.StrideLength = 1.2f;
        }
    }
}
