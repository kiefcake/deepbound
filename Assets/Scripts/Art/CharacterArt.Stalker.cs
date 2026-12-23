using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        public static readonly Color StalkerHeart = new Color(0.95f, 0.32f, 0.18f);
        private static readonly Color StalkerSkin = new Color(0.62f, 0.6f, 0.55f);
        private static readonly Color StalkerBruise = new Color(0.4f, 0.37f, 0.37f);
        private static readonly Color StalkerClaw = new Color(0.22f, 0.2f, 0.18f);
        private static readonly Color StalkerPitch = new Color(0.08f, 0.07f, 0.07f);

        private static void BuildStalker(HumanoidRig rig)
        {
            StripBones(rig);
            foreach (Transform child in rig.ArmR) if (child.name == "Grip") child.localPosition = new Vector3(0f, -1.04f, 0f);

            StalkerHips(rig.Hips);
            var heart = StalkerTorso(rig.Torso);
            var maw = StalkerHead(rig.Head);
            StalkerArm(rig.ArmL, -1f);
            StalkerArm(rig.ArmR, 1f);
            StalkerLeg(rig.LegL, -1f);
            StalkerLeg(rig.LegR, 1f);

            rig.GlowColor = StalkerHeart;
            rig.GlowRenderers = new[] { heart, maw };
            rig.StrideLength = 1.7f;
        }

        private static void StalkerHips(Transform hips)
        {
            Tinted(hips, "Pelvis", MeshKit.Ball(0.13f, 9, 6), Mat.Bone, StalkerBruise, new Vector3(0f, 0.01f, -0.01f), Vector3.zero, new Vector3(1.25f, 0.62f, 0.85f));
            for (int i = 0; i < 6; i++)
            {
                float a = (-75f + i * 30f) * Mathf.Deg2Rad;
                Tinted(hips, "LoinRag" + i, MeshKit.Box(new Vector3(0.06f, 0.26f + (i % 3) * 0.08f, 0.012f)), Mat.Cloth, StalkerPitch,
                    new Vector3(Mathf.Sin(a) * 0.15f, -0.13f - (i % 3) * 0.04f, Mathf.Cos(a) * 0.1f), new Vector3(Mathf.Cos(a) * 8f, i * 30f - 75f, (i % 2 == 0 ? 5f : -6f)));
            }
        }

        private static Renderer StalkerTorso(Transform torso)
        {
            Tinted(torso, "Waist", MeshKit.Cylinder(0.075f, 0.1f, 0.2f, 8), Mat.Bone, StalkerSkin * 0.92f, Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 0.75f));
            Tinted(torso, "Chest", MeshKit.Lathe("stalkerChest", new[]
            {
                new Vector2(0.1f, 0f), new Vector2(0.16f, 0.1f), new Vector2(0.2f, 0.22f), new Vector2(0.21f, 0.32f), new Vector2(0.17f, 0.42f), new Vector2(0.09f, 0.46f),
            }, 12), Mat.Bone, StalkerSkin, new Vector3(0f, 0.17f, -0.02f), Vector3.zero, new Vector3(1f, 1f, 0.68f));

            for (int i = 0; i < 6; i++)
            {
                float y = 0.27f + i * 0.05f;
                float r = 0.2f - Mathf.Abs(i - 2.2f) * 0.012f;
                Tinted(torso, "RibRidge" + i, MeshKit.Lathe("stalkerRibRidge" + i, new[]
                {
                    new Vector2(r, 0f), new Vector2(r + 0.014f, 0.01f), new Vector2(r, 0.02f),
                }, 10, true, 150f), Mat.Bone, StalkerSkin * 1.12f, new Vector3(0f, y, -0.02f), new Vector3(0f, 105f, 0f), new Vector3(1f, 1f, 0.7f));
            }

            Tinted(torso, "Wound", MeshKit.Box(new Vector3(0.07f, 0.24f, 0.03f)), Mat.Dark, StalkerPitch, new Vector3(0f, 0.38f, 0.125f), new Vector3(-6f, 0f, 0f));
            foreach (float side in new[] { -1f, 1f })
                Tinted(torso, "WoundLip", MeshKit.Box(new Vector3(0.018f, 0.25f, 0.03f)), Mat.Bone, StalkerBruise, new Vector3(side * 0.042f, 0.38f, 0.13f), new Vector3(-6f, side * 18f, side * 4f));
            var heart = Tinted(torso, "StalkerHeart", MeshKit.Ball(0.055f, 8, 6), Mat.Glow, Color.white, new Vector3(0f, 0.39f, 0.1f), Vector3.zero, new Vector3(0.8f, 1.3f, 0.8f));
            ArtLibrary.SetGlow(heart.GetComponent<Renderer>(), StalkerHeart * 1.6f);
            heart.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ember = new GameObject("HeartLight").AddComponent<Light>();
            ember.transform.SetParent(heart.transform, false);
            ember.transform.localPosition = new Vector3(0f, 0f, 0.3f);
            ember.type = LightType.Point;
            ember.color = StalkerHeart;
            ember.range = 3f;
            ember.intensity = 0.8f;
            ember.shadows = LightShadows.None;

            for (int v = 0; v < 9; v++)
            {
                float t = v / 8f;
                float len = 0.07f + 0.16f * Mathf.Sin(t * Mathf.PI * 0.85f);
                Tinted(torso, "Spine" + v, MeshKit.Lathe("stalkerSpine", new[] { new Vector2(0.024f, 0f), new Vector2(0.014f, 0.5f), new Vector2(0f, 1f) }, 5), Mat.Bone, new Color(0.8f, 0.76f, 0.66f),
                    new Vector3(0f, 0.04f + v * 0.068f, -0.15f + Mathf.Sin(t * Mathf.PI) * -0.02f), new Vector3(-120f + t * 25f, 0f, 0f), new Vector3(1f, len, 1f));
            }

            foreach (float side in new[] { -1f, 1f })
            {
                Tinted(torso, "ShoulderKnob", MeshKit.Ball(0.07f, 8, 6), Mat.Bone, StalkerSkin * 1.05f, new Vector3(side * 0.22f, 0.6f, -0.02f), Vector3.zero, new Vector3(1.1f, 0.9f, 1f));
                Tinted(torso, "Collarbone", MeshKit.Box(new Vector3(0.2f, 0.025f, 0.03f)), Mat.Bone, StalkerSkin * 1.15f, new Vector3(side * 0.11f, 0.61f, 0.07f), new Vector3(0f, side * -12f, side * -8f));
            }
            return heart.GetComponent<Renderer>();
        }

        private static Renderer StalkerHead(Transform head)
        {
            Tinted(head, "Neck", MeshKit.Cylinder(0.035f, 0.028f, 0.2f, 6), Mat.Bone, StalkerSkin * 0.95f, new Vector3(0f, -0.08f, -0.02f), new Vector3(28f, 0f, 0f));
            Tinted(head, "Skull", MeshKit.Lathe("stalkerSkull", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.08f, 0.02f), new Vector2(0.11f, 0.08f), new Vector2(0.1f, 0.16f), new Vector2(0.07f, 0.25f), new Vector2(0.04f, 0.31f), new Vector2(0f, 0.34f),
            }, 10), Mat.Bone, StalkerSkin, new Vector3(0f, 0.11f, -0.1f), new Vector3(90f, 0f, 0f), new Vector3(0.95f, 1f, 1.15f));
            Tinted(head, "BrowRidge", MeshKit.Box(new Vector3(0.13f, 0.025f, 0.2f)), Mat.Bone, StalkerSkin * 1.12f, new Vector3(0f, 0.19f, 0.08f), new Vector3(-8f, 0f, 0f));
            Tinted(head, "Jaw", MeshKit.Lathe("stalkerJaw", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.05f, 0.05f), new Vector2(0.055f, 0.15f), new Vector2(0.035f, 0.28f), new Vector2(0f, 0.33f),
            }, 8), Mat.Bone, StalkerBruise, new Vector3(0f, 0.03f, -0.04f), new Vector3(135f, 0f, 0f), new Vector3(0.85f, 0.95f, 0.6f));
            Tinted(head, "MawDark", MeshKit.Box(new Vector3(0.07f, 0.05f, 0.24f)), Mat.Dark, StalkerPitch, new Vector3(0f, 0.06f, 0.1f), new Vector3(14f, 0f, 0f));
            var maw = Tinted(head, "MawGlow", MeshKit.Box(new Vector3(0.03f, 0.02f, 0.16f)), Mat.Glow, Color.white, new Vector3(0f, 0.06f, 0.09f), new Vector3(14f, 0f, 0f));
            ArtLibrary.SetGlow(maw.GetComponent<Renderer>(), StalkerHeart * 0.9f);
            for (int k = 0; k < 7; k++)
                foreach (float side in new[] { -1f, 1f })
                    Tinted(head, "Tooth", MeshKit.Lathe("stalkerTooth", new[] { new Vector2(0.008f, 0f), new Vector2(0f, 0.045f) }, 4), Mat.Bone, new Color(0.86f, 0.82f, 0.7f),
                        new Vector3(side * 0.03f, 0.085f - k * 0.004f, 0.02f + k * 0.035f), new Vector3(180f - k * 2f, 0f, side * 8f));
            return maw.GetComponent<Renderer>();
        }

        private static void StalkerArm(Transform shoulder, float side)
        {
            Tinted(shoulder, "UpperArm", MeshKit.Cylinder(0.034f, 0.046f, 0.52f, 7), Mat.Bone, StalkerSkin, new Vector3(0f, -0.53f, 0f));
            Tinted(shoulder, "Elbow", MeshKit.Ball(0.042f, 7, 5), Mat.Bone, StalkerSkin * 1.1f, new Vector3(0f, -0.55f, -0.012f), Vector3.zero, new Vector3(1f, 1.2f, 1.1f));
            Tinted(shoulder, "Forearm", MeshKit.Cylinder(0.028f, 0.04f, 0.46f, 7), Mat.Bone, StalkerSkin * 0.94f, new Vector3(0f, -1.02f, 0f));
            Tinted(shoulder, "Palm", MeshKit.Box(new Vector3(0.1f, 0.09f, 0.035f)), Mat.Bone, StalkerBruise, new Vector3(0f, -1.07f, 0.005f));
            for (int f = 0; f < 4; f++)
            {
                float x = -0.036f + f * 0.024f;
                float spread = (f - 1.5f) * 5f;
                Tinted(shoulder, "Finger" + f, MeshKit.Cylinder(0.009f, 0.012f, 0.2f, 5), Mat.Bone, StalkerSkin * 0.9f, new Vector3(x, -1.31f, 0.02f), new Vector3(-10f, 0f, spread));
                Tinted(shoulder, "Knuckle" + f, MeshKit.Ball(0.014f, 5, 4), Mat.Bone, StalkerSkin * 1.1f, new Vector3(x, -1.12f, 0.008f));
                Tinted(shoulder, "Talon" + f, MeshKit.Lathe("stalkerTalon", new[] { new Vector2(0.011f, 0f), new Vector2(0.006f, 0.07f), new Vector2(0f, 0.15f) }, 4), Mat.Bone, StalkerClaw,
                    new Vector3(x + Mathf.Sin(spread * Mathf.Deg2Rad) * 0.2f, -1.31f, 0.055f), new Vector3(150f, 0f, spread));
            }
            Tinted(shoulder, "Thumb", MeshKit.Cylinder(0.008f, 0.011f, 0.13f, 5), Mat.Bone, StalkerSkin * 0.9f, new Vector3(0.055f * side, -1.17f, 0.02f), new Vector3(-20f, 0f, side * 35f));
        }

        private static void StalkerLeg(Transform hip, float side)
        {
            Tinted(hip, "Thigh", MeshKit.Cylinder(0.036f, 0.055f, 0.44f, 7), Mat.Bone, StalkerSkin * 0.92f, new Vector3(0f, -0.45f, 0f));
            Tinted(hip, "Knee", MeshKit.Ball(0.045f, 7, 5), Mat.Bone, StalkerSkin * 1.1f, new Vector3(0f, -0.46f, 0.02f), Vector3.zero, new Vector3(1f, 1f, 1.2f));
            Tinted(hip, "Shin", MeshKit.Cylinder(0.025f, 0.034f, 0.4f, 6), Mat.Bone, StalkerSkin * 0.88f, new Vector3(0f, -0.87f, -0.01f));
            Tinted(hip, "Foot", MeshKit.Box(new Vector3(0.06f, 0.03f, 0.2f)), Mat.Bone, StalkerBruise, new Vector3(0f, -0.885f, 0.07f), new Vector3(4f, 0f, 0f));
            for (int t = 0; t < 3; t++)
                Tinted(hip, "ToeClaw" + t, MeshKit.Lathe("stalkerToe", new[] { new Vector2(0.009f, 0f), new Vector2(0f, 0.08f) }, 4), Mat.Bone, StalkerClaw,
                    new Vector3(-0.02f + t * 0.02f, -0.895f, 0.17f), new Vector3(95f, 0f, (t - 1) * 10f));
            Tinted(hip, "HeelSpur", MeshKit.Lathe("stalkerSpur", new[] { new Vector2(0.012f, 0f), new Vector2(0f, 0.09f) }, 4), Mat.Bone, StalkerClaw,
                new Vector3(0f, -0.86f, -0.04f), new Vector3(-120f, 0f, side * 6f));
        }
    }
}
