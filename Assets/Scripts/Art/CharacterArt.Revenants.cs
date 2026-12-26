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

        private static Mesh Icicle(float len, float r) => BeastKit.Horn(len, r, 6f, 0f, 2, 4, 4);

        private static void BuildBonePiper(HumanoidRig rig)
        {
            FleshBody(rig, new FleshLook { Skin = PiperSkin, Girth = 0.8f, Limb = 0.82f, Reach = 1.12f });
            var felt = new Color(0.16f, 0.13f, 0.12f);
            var coat = new Color(0.22f, 0.32f, 0.31f);
            var bone = new Color(0.82f, 0.78f, 0.66f);

            Tinted(rig.Hips, "Coat", BeastKit.Drape("piperCoat", new[] { new Vector2(0.18f, 0.08f), new Vector2(0.21f, -0.12f), new Vector2(0.28f, -0.48f), new Vector2(0.38f, -0.86f) },
                200f, 260f, 7, 0.024f, 0.16f, 9, 0.9f, 0.007f, 28, 8), Mat.Cloth, coat, Vector3.zero);
            Tinted(rig.Torso, "CoatBody", BeastKit.Drape("piperCoatBody", new[] { new Vector2(0.135f, 0.62f), new Vector2(0.2f, 0.54f), new Vector2(0.205f, 0.3f), new Vector2(0.17f, 0.06f), new Vector2(0.175f, -0.02f) },
                180f, 300f, 5, 0.008f, 0f, 2, 0.78f, 0.007f, 28, 7), Mat.Cloth, coat * 1.1f, Vector3.zero);
            foreach (float side in BothSides)
            {
                var lapel = BeastKit.Curve(6, new Vector3(side * 0.06f, 0.6f, 0.12f), new Vector3(side * 0.1f, 0.48f, 0.155f), new Vector3(side * 0.08f, 0.3f, 0.162f), new Vector3(side * 0.05f, 0.12f, 0.15f));
                Tinted(rig.Torso, "CoatBody", BeastKit.Sweep("piperLapel" + side, lapel, BeastKit.Fill(6, 0.024f), BeastKit.Fill(6, 0.006f), 4, Vector3.forward), Mat.Cloth, coat * 0.8f, Vector3.zero);
            }
            for (int i = 0; i < 4; i++)
            {
                Tinted(rig.Torso, "Toggle", BeastKit.Sweep("piperToggle", new[] { new Vector3(-0.025f, 0f, 0f), new Vector3(0f, 0.004f, 0.004f), new Vector3(0.025f, 0f, 0f) }, BeastKit.Fill(3, 0.007f), BeastKit.Fill(3, 0.007f), 5), Mat.Bone, bone, new Vector3(0.04f, 0.14f + i * 0.1f, 0.165f));
                Tinted(rig.Torso, "Toggle", ItemKit.Torus(0.012f, 0.0025f, 10, 4), Mat.Leather, felt, new Vector3(-0.01f, 0.14f + i * 0.1f, 0.163f), new Vector3(90f, 0f, 0f));
            }

            var head = rig.Head;
            Tinted(head, "Scalp", BeastKit.Egg(new Vector3(0.108f, 0.132f, 0.12f), 12, 9), Mat.Bone, PiperSkin * 0.9f, new Vector3(0f, 0.13f, -0.02f));
            var maskR = new Vector3(0.12f, 0.14f, 0.14f);
            Tinted(head, "SkullMask", BeastKit.Shell("piperMask", maskR, -50f, 70f, -85f, 85f, 0.01f, 16, 8), Mat.Bone, bone, new Vector3(0f, 0.12f, -0.005f));
            foreach (float side in BothSides)
            {
                Tinted(head, "Socket", BeastKit.Egg(new Vector3(0.028f, 0.022f, 0.012f), 8, 5), Mat.Dark, new Color(0.03f, 0.03f, 0.03f), new Vector3(side * 0.042f, 0.15f, 0.128f), new Vector3(0f, side * 18f, 0f));
                Tinted(head, "SkullMask", BeastKit.Sweep("piperOrbit" + side, BeastKit.Ellipse(new Vector3(side * 0.042f, 0.15f, 0.132f), new Vector3(0.031f, 0f, -side * 0.008f), new Vector3(0f, 0.025f, 0f), 12), BeastKit.Fill(12, 0.0045f), BeastKit.Fill(12, 0.0045f), 4, null, false, true),
                    Mat.Bone, bone * 1.05f, Vector3.zero);
            }
            Tinted(head, "SkullMask", BeastKit.Egg(new Vector3(0.011f, 0.016f, 0.008f), 6, 4), Mat.Dark, new Color(0.03f, 0.03f, 0.03f), new Vector3(0f, 0.105f, 0.14f));
            var eyeL = Lit(head, "EyeL", BeastKit.Ball(0.01f, 5, 4), PiperSoul * 0.8f, new Vector3(-0.042f, 0.15f, 0.132f));
            var eyeR = Lit(head, "EyeR", BeastKit.Ball(0.01f, 5, 4), PiperSoul * 0.8f, new Vector3(0.042f, 0.15f, 0.132f));
            for (int i = 0; i < 5; i++)
                Tinted(head, "MaskTooth", BeastKit.Block(new Vector3(0.012f, 0.024f, 0.01f), 0.003f), Mat.Bone, bone * 0.9f, new Vector3(-0.03f + i * 0.015f, 0.055f, 0.138f - Mathf.Abs(i - 2) * 0.004f));
            var hat = MeshKit.Pivot(head, "HatBrim", new Vector3(0f, 0.245f, 0f), new Vector3(-8f, 0f, 6f));
            Tinted(hat, "HatBrim", BeastKit.Patch("piperBrim", 28, 2, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = Mathf.Lerp(0.12f, 0.3f, v);
                return new Vector3(Mathf.Sin(a) * r, 0.03f * v * v * (1f + Mathf.Cos(a * 2f)) - 0.02f * v * Mathf.Max(0f, Mathf.Cos(a)), Mathf.Cos(a) * r);
            }, 0.008f, new Vector3(0f, 0.3f, 0f), true), Mat.Leather, felt, Vector3.zero);
            Tinted(hat, "HatCrown", BeastKit.Blob("piperCrown", new Vector3(0.12f, 0.17f, 0.12f), 12, 8, p =>
            {
                if (p.y < 0f) return new Vector3(p.x, 0f, p.z) * 1.02f;
                float t = p.y / 0.17f;
                p.x *= Mathf.Lerp(1f, 0.35f, t * t);
                p.z *= Mathf.Lerp(1f, 0.35f, t * t);
                p.z -= 0.08f * t * t;
                p.y *= 1.8f;
                return p;
            }), Mat.Leather, felt, new Vector3(0f, 0.005f, 0f));
            Tinted(hat, "HatBand", BeastKit.Sweep("piperBand", BeastKit.Ellipse(new Vector3(0f, 0.025f, 0f), new Vector3(0.124f, 0f, 0f), new Vector3(0f, 0f, 0.124f), 16), BeastKit.Fill(16, 0.004f), BeastKit.Fill(16, 0.016f), 4, Vector3.up, false, true),
                Mat.Cloth, new Color(0.15f, 0.45f, 0.42f), Vector3.zero);
            Tinted(hat, "Feather", BeastKit.Patch("piperFeather", 3, 10, (u, v) =>
            {
                float w = 0.028f * Mathf.Sin(Mathf.Clamp01(v * 1.05f) * Mathf.PI) + 0.002f;
                return new Vector3((u - 0.5f) * w * 2f, v * 0.32f, -0.06f * v * v + 0.01f * Mathf.Sin(u * 3f + v * 9f));
            }, 0.002f, new Vector3(0f, 0.16f, 0.2f)), Mat.Cloth, new Color(0.88f, 0.9f, 0.86f), new Vector3(0.12f, 0.03f, -0.03f), new Vector3(-30f, 20f, -30f));

            var bag = MeshKit.Pivot(rig.Torso, "PipeBag", new Vector3(-0.22f, 0.38f, 0.08f), new Vector3(0f, 0f, 15f));
            Tinted(bag, "BagHide", BeastKit.Blob("piperBag", new Vector3(0.15f, 0.18f, 0.2f), 12, 9, p => { p.y += 0.02f * Mathf.Sin(p.z * 25f); return p; }), Mat.Leather, new Color(0.36f, 0.26f, 0.2f), Vector3.zero);
            for (int k = 0; k < 5; k++)
            {
                var rib = BeastKit.Ellipse(new Vector3(0f, -0.12f + k * 0.06f, 0f), new Vector3(0.158f * Mathf.Sqrt(1f - Mathf.Pow((-0.12f + k * 0.06f) / 0.19f, 2f)), 0f, 0f), new Vector3(0f, 0f, 0.21f * Mathf.Sqrt(1f - Mathf.Pow((-0.12f + k * 0.06f) / 0.19f, 2f))), 12, -80f, 80f);
                Tinted(bag, "BagRib", BeastKit.Sweep("piperRib" + k, rib, BeastKit.Fill(12, 0.009f), BeastKit.Fill(12, 0.007f), 5), Mat.Bone, bone, Vector3.zero);
            }
            WeakPoint.Add(rig.Torso, new Vector3(-0.24f, 0.38f, 0.16f), 0.08f, PiperSoul);
            var glow = new List<Renderer> { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
            for (int i = 0; i < 3; i++)
            {
                float len = 0.5f + i * 0.14f;
                var drone = MeshKit.Pivot(rig.Torso, "Drone" + i, new Vector3(-0.2f + i * 0.035f, 0.46f, 0.02f - i * 0.03f), new Vector3(-28f - i * 6f, 0f, 12f - i * 6f));
                Tinted(drone, "DroneBone", BonePipe(len), Mat.Bone, bone, Vector3.zero);
                glow.Add(Lit(drone, "DroneGlow", BeastKit.Ball(0.02f, 6, 4), PiperSoul * 0.75f, new Vector3(0f, len + 0.028f, 0f)).GetComponent<Renderer>());
            }

            var chanter = MeshKit.Pivot(head, "Chanter", new Vector3(0f, 0.05f, 0.14f), new Vector3(58f, 0f, 0f));
            Tinted(chanter, "ChanterBone", BonePipe(0.36f), Mat.Bone, bone, Vector3.zero);
            for (int i = 0; i < 4; i++)
                glow.Add(Lit(chanter, "Hole", BeastKit.Egg(new Vector3(0.007f, 0.009f, 0.004f), 5, 3), PiperSoul * 0.8f, new Vector3(0f, 0.1f + i * 0.055f, 0.022f)).GetComponent<Renderer>());
            Tinted(chanter, "ChanterBell", BeastKit.Sweep("chanterBell", new[] { new Vector3(0f, 0.34f, 0f), new Vector3(0f, 0.37f, 0f), new Vector3(0f, 0.395f, 0f) }, new[] { 0.024f, 0.034f, 0.05f }, new[] { 0.024f, 0.034f, 0.05f }, 10, null, false), Mat.Bone, bone, Vector3.zero);

            rig.GlowColor = PiperSoul * 0.6f;
            rig.GlowRenderers = glow.ToArray();
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(10f, 0f, -3f),
                Head = new Vector3(-6f, 0f, 4f),
                ArmR = new Vector3(-8f, 0f, 4f),
                ArmL = new Vector3(-8f, 0f, -4f),
            };
            rig.StrideLength = 1.05f;
        }

        private static Mesh BonePipe(float len)
        {
            var pts = new[] { Vector3.zero, new Vector3(0f, 0.03f, 0f), new Vector3(0f, len * 0.3f, 0.004f), new Vector3(0f, len * 0.7f, 0.004f), new Vector3(0f, len - 0.03f, 0f), new Vector3(0f, len, 0f) };
            var r = new[] { 0.03f, 0.022f, 0.017f, 0.016f, 0.022f, 0.032f };
            return BeastKit.Sweep("bonePipe" + BeastKit.K(len), pts, r, BeastKit.Scale(r, 0.85f), 7);
        }

        private static void BuildFrostWight(HumanoidRig rig, Transform grip)
        {
            FleshBody(rig, new FleshLook { Skin = FrostSkin, Girth = 0.95f, Limb = 1f, Claws = true });
            var rime = FrostIce * 0.32f;
            var rag = new Color(0.36f, 0.42f, 0.5f);

            Tinted(rig.Hips, "Shroud", BeastKit.Drape("wightShroud", new[] { new Vector2(0.16f, 0.08f), new Vector2(0.18f, -0.08f), new Vector2(0.22f, -0.3f), new Vector2(0.25f, -0.5f) },
                0f, 360f, 7, 0.022f, 0.12f, 21, 0.85f, 0.007f, 28, 6), Mat.Cloth, rag, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 10f;
                var dir = Quaternion.Euler(0f, a, 0f);
                Lit(rig.Hips, "RagIcicle", Icicle(0.09f + (i % 3) * 0.03f, 0.012f), rime, dir * new Vector3(0f, -0.48f - (i % 3) * 0.04f, 0.23f), new Vector3(180f, 0f, 0f));
            }

            var t = rig.Torso;
            var growth = MeshKit.Pivot(t, "IceGrowth", new Vector3(0.18f, 0.6f, -0.04f), new Vector3(0f, 0f, -20f));
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51f;
                float len = 0.22f + (i % 3) * 0.1f;
                Lit(growth, "IceSpur", BeastKit.Horn(len, 0.045f, 8f + (i % 2) * 10f, 0f, 0, 5, 4), FrostIce * 0.42f, Quaternion.Euler(0f, a, 0f) * new Vector3(0.04f, 0f, 0.02f), new Vector3(-20f - (i % 2) * 18f, a, 0f));
            }
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3((i % 2 == 0 ? -1f : 1f) * (0.06f + (i % 3) * 0.05f), 0.2f + i * 0.06f, -0.12f);
                Tinted(t, "Crust", BeastKit.Blob("wightCrust" + i, new Vector3(0.05f, 0.035f, 0.02f), 7, 5, p => p * (1f + 0.25f * BeastKit.Hash(Mathf.RoundToInt(p.x * 900f + p.y * 400f + i)))), Mat.Glow, rime, at, new Vector3(0f, 0f, i * 23f));
            }
            Tinted(t, "Cowl", BeastKit.Drape("wightCowl", new[] { new Vector2(0.11f, 0.66f), new Vector2(0.19f, 0.6f), new Vector2(0.23f, 0.5f), new Vector2(0.24f, 0.4f) }, 180f, 290f, 7, 0.012f, 0.06f, 4, 0.85f, 0.006f, 24, 5),
                Mat.Cloth, rag * 1.1f, Vector3.zero);

            var head = rig.Head;
            Tinted(head, "Skull", BeastKit.Blob("wightSkull", new Vector3(0.118f, 0.135f, 0.13f), 14, 10, p =>
            {
                float y = p.y / 0.135f;
                if (y < 0.1f && p.z > 0f) p.x *= 1f - 0.2f * Mathf.Exp(-Mathf.Pow((y + 0.2f) / 0.25f, 2f));
                if (p.y < 0f) p.x *= 0.85f;
                return p;
            }), Mat.Bone, FrostSkin * 0.95f, new Vector3(0f, 0.13f, 0f));
            foreach (float side in BothSides)
            {
                Tinted(head, "Cheeks", BeastKit.Egg(new Vector3(0.03f, 0.02f, 0.028f), 7, 5), Mat.Bone, FrostSkin * 0.8f, new Vector3(side * 0.07f, 0.1f, 0.09f));
                Tinted(head, "Cheeks", BeastKit.Egg(new Vector3(0.026f, 0.018f, 0.01f), 7, 5), Mat.Dark, new Color(0.04f, 0.06f, 0.1f), new Vector3(side * 0.042f, 0.152f, 0.113f), new Vector3(0f, side * 20f, 0f));
                var brow = BeastKit.Curve(5, new Vector3(side * 0.01f, 0.18f, 0.122f), new Vector3(side * 0.045f, 0.176f, 0.12f), new Vector3(side * 0.075f, 0.17f, 0.095f));
                Lit(head, "Beard", BeastKit.Sweep("wightBrow" + side, brow, BeastKit.Taper(5, 0.008f, 0.004f), BeastKit.Taper(5, 0.006f, 0.003f), 4), rime, Vector3.zero);
            }
            Tinted(head, "Mouth", BeastKit.Egg(new Vector3(0.04f, 0.009f, 0.01f), 8, 4), Mat.Dark, new Color(0.04f, 0.06f, 0.1f), new Vector3(0f, 0.05f, 0.12f));
            var eyeL = Lit(head, "EyeL", BeastKit.Ball(0.013f, 6, 4), FrostIce * 0.6f, new Vector3(-0.042f, 0.152f, 0.118f));
            var eyeR = Lit(head, "EyeR", BeastKit.Ball(0.013f, 6, 4), FrostIce * 0.6f, new Vector3(0.042f, 0.152f, 0.118f));
            for (int i = 0; i < 6; i++)
                Lit(head, "Beard", Icicle(0.07f + (i % 3) * 0.03f, 0.011f), rime, new Vector3(-0.05f + i * 0.02f, 0.04f, 0.11f - Mathf.Abs(i - 2.5f) * 0.008f), new Vector3(180f, 0f, (i - 2.5f) * 4f));
            for (int i = 0; i < 5; i++)
            {
                float a = -50f + i * 25f;
                Lit(head, "IceShard" + i, BeastKit.Horn(0.18f + (i % 2) * 0.08f, 0.028f, 10f, 0f, 0, 4, 4), FrostIce * 0.36f, new Vector3(0f, 0.24f, 0f) + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.09f), new Vector3(15f, a, 0f));
            }
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
                for (int i = 0; i < 3; i++)
                    Lit(arm, "ArmIcicle", Icicle(0.08f, 0.011f), rime, new Vector3(0f, -0.38f - i * 0.08f, -0.045f), new Vector3(150f, 0f, 0f));

            Tinted(grip, "Handle", WrappedGrip("wight", -0.12f, 0.02f, 0.017f, 4), Mat.Leather, new Color(0.25f, 0.2f, 0.16f), Vector3.zero);
            Lit(grip, "IceBlade", BeastKit.Blade("iceBlade", new[] { 0.02f, 0.08f, 0.45f, 0.68f, 0.8f }, new[] { 0.022f, 0.036f, 0.03f, 0.016f, 0.001f }, new[] { 0.009f, 0.012f, 0.01f, 0.006f, 0.0008f }, 0.2f), FrostIce * 0.32f, Vector3.zero);
            Lit(grip, "IceBlade", BeastKit.Horn(0.07f, 0.02f, 0f, 0f, 0, 4, 2), FrostIce * 0.32f, new Vector3(0.03f, 0.04f, 0f), new Vector3(0f, 0f, -60f));
            Lit(grip, "IceBlade", BeastKit.Horn(0.07f, 0.02f, 0f, 0f, 0, 4, 2), FrostIce * 0.32f, new Vector3(-0.03f, 0.04f, 0f), new Vector3(0f, 0f, 60f));

            rig.GlowColor = FrostIce * 0.6f;
            rig.GlowRenderers = new[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(8f, 0f, 4f),
                Head = new Vector3(-4f, 0f, -3f),
                ArmR = new Vector3(-6f, 0f, 4f),
                ArmL = new Vector3(-6f, 0f, -6f),
                LegR = new Vector3(-3f, 0f, 0f),
                LegL = new Vector3(3f, 0f, 0f),
            };
            rig.StrideLength = 1.2f;
        }
    }
}
