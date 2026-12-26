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
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(20f, 6f, -3f),
                Head = new Vector3(-24f, -12f, 8f),
                ArmR = new Vector3(-24f, -6f, 12f),
                ArmL = new Vector3(-14f, 8f, -16f),
                LegR = new Vector3(-7f, 0f, 5f),
                LegL = new Vector3(6f, 0f, -5f),
                Hips = new Vector3(0.015f, 0f, -0.03f),
            };
            rig.StrideLength = 1.7f;
        }

        private static void StalkerHips(Transform hips)
        {
            Tinted(hips, "Pelvis", BeastKit.Blob("stalkerPelvis", new Vector3(0.15f, 0.08f, 0.1f), 12, 8, p => { if (p.y < 0f) p.x *= 0.8f; return p; }), Mat.Bone, StalkerBruise, new Vector3(0f, 0.01f, -0.01f));
            foreach (float side in BothSides)
                Tinted(hips, "Pelvis", BeastKit.Egg(new Vector3(0.03f, 0.05f, 0.05f), 7, 5), Mat.Bone, StalkerSkin * 1.1f, new Vector3(side * 0.13f, 0.05f, 0f), new Vector3(0f, 0f, side * -20f));
            for (int i = 0; i < 6; i++)
            {
                float a = -75f + i * 30f;
                var dir = Quaternion.Euler(0f, a, 0f);
                Tinted(hips, "LoinRag" + i, BeastKit.Patch("stalkerRag" + i, 2, 6, (u, v) => dir * new Vector3((u - 0.5f) * 0.07f * (1f - 0.5f * v), -0.02f - v * (0.26f + (i % 3) * 0.08f), 0.12f + 0.04f * v + 0.01f * Mathf.Sin(v * 6f + i)), 0.004f, Vector3.zero),
                    Mat.Cloth, StalkerPitch, Vector3.zero);
            }
        }

        private static Renderer StalkerTorso(Transform torso)
        {
            Tinted(torso, "Waist", BeastKit.Sweep("stalkerWaist", new[] { new Vector3(0f, 0f, -0.02f), new Vector3(0f, 0.1f, -0.03f), new Vector3(0f, 0.2f, -0.02f) }, new[] { 0.1f, 0.075f, 0.1f }, new[] { 0.075f, 0.055f, 0.07f }, 10, null, false),
                Mat.Bone, StalkerSkin * 0.92f, Vector3.zero);
            Tinted(torso, "Chest", BeastKit.Blob("stalkerChest", new Vector3(0.2f, 0.24f, 0.13f), 14, 11, p =>
            {
                float y = p.y / 0.24f;
                p.x *= Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, (y + 1f) * 0.6f));
                if (p.z > 0f) p.z *= Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(y + 0.4f));
                if (p.z < 0f) p.z += 0.015f * Mathf.Exp(-Mathf.Pow(p.x / 0.02f, 2f));
                return p;
            }), Mat.Bone, StalkerSkin, new Vector3(0f, 0.4f, -0.02f));

            for (int i = 0; i < 6; i++)
                foreach (float side in BothSides)
                {
                    float y = 0.27f + i * 0.05f;
                    float w = 0.19f - Mathf.Abs(i - 2.2f) * 0.012f;
                    var rib = BeastKit.Curve(6, new Vector3(side * 0.025f, y + 0.015f, 0.105f), new Vector3(side * w * 0.75f, y + 0.005f, 0.095f), new Vector3(side * w, y - 0.02f, 0.02f), new Vector3(side * (w - 0.02f), y - 0.03f, -0.09f));
                    Tinted(torso, "RibRidge" + i, BeastKit.Sweep("stalkerRib" + i + side, rib, BeastKit.Fill(6, 0.011f), BeastKit.Fill(6, 0.007f), 5, Vector3.up), Mat.Bone, StalkerSkin * 1.12f, Vector3.zero);
                }

            Tinted(torso, "Wound", BeastKit.Egg(new Vector3(0.032f, 0.12f, 0.02f), 8, 7), Mat.Dark, StalkerPitch, new Vector3(0f, 0.38f, 0.112f), new Vector3(-6f, 0f, 0f));
            foreach (float side in BothSides)
            {
                var lip = BeastKit.Curve(7, new Vector3(0f, 0.5f, 0.118f), new Vector3(side * 0.045f, 0.38f, 0.13f), new Vector3(0f, 0.26f, 0.115f));
                Tinted(torso, "WoundLip", BeastKit.Sweep("stalkerLip" + side, lip, BeastKit.Taper(7, 0.006f, 0.006f), BeastKit.Fill(7, 0.012f), 5), Mat.Bone, StalkerBruise, Vector3.zero);
                for (int k = 0; k < 4; k++)
                    Tinted(torso, "WoundLip", BeastKit.Claw(0.03f, 0.004f, 20f, 0.8f, 4, 3), Mat.Bone, new Color(0.86f, 0.82f, 0.7f), lip[k + 1], new Vector3(0f, 0f, side * 90f));
            }
            var heartR = BeastKit.Lit(torso, "StalkerHeart", BeastKit.Blob("stalkerHeartMesh", new Vector3(0.042f, 0.07f, 0.042f), 10, 8, p =>
            {
                p.x += 0.006f * Mathf.Sin(p.y * 90f);
                return p;
            }), StalkerHeart * 1.6f, new Vector3(0f, 0.39f, 0.1f));
            var ember = new GameObject("HeartLight").AddComponent<Light>();
            ember.transform.SetParent(heartR.transform, false);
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
                Tinted(torso, "Spine" + v, BeastKit.Horn(len, 0.022f, 35f, 0f, 2, 5, 5), Mat.Bone, new Color(0.8f, 0.76f, 0.66f),
                    new Vector3(0f, 0.04f + v * 0.068f, -0.13f + Mathf.Sin(t * Mathf.PI) * -0.02f), new Vector3(-120f + t * 25f, 0f, 0f));
            }

            foreach (float side in BothSides)
            {
                Tinted(torso, "ShoulderKnob", BeastKit.Egg(new Vector3(0.075f, 0.062f, 0.068f), 9, 6), Mat.Bone, StalkerSkin * 1.05f, new Vector3(side * 0.22f, 0.6f, -0.02f));
                var clav = BeastKit.Curve(5, new Vector3(side * 0.02f, 0.6f, 0.1f), new Vector3(side * 0.11f, 0.625f, 0.085f), new Vector3(side * 0.2f, 0.63f, 0.02f));
                Tinted(torso, "Collarbone", BeastKit.Sweep("stalkerClav" + side, clav, BeastKit.Fill(5, 0.013f), BeastKit.Fill(5, 0.011f), 6), Mat.Bone, StalkerSkin * 1.15f, Vector3.zero);
            }
            return heartR;
        }

        private static Renderer StalkerHead(Transform head)
        {
            Tinted(head, "Neck", Muscle("stalkerNeck", new Vector3(0f, -0.16f, -0.06f), new Vector3(0f, 0.06f, -0.02f), new[] { 0.042f, 0.032f, 0.03f, 0.034f }, 0.9f, 0f), Mat.Bone, StalkerSkin * 0.95f, Vector3.zero);
            Tinted(head, "Skull", BeastKit.Blob("stalkerSkull", new Vector3(0.095f, 0.1f, 0.19f), 14, 10, p =>
            {
                float z = p.z / 0.19f;
                p.x *= Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(z));
                p.y *= Mathf.Lerp(1.05f, 0.5f, Mathf.Clamp01(z));
                if (p.y > 0f) p.y += 0.02f * Mathf.Exp(-Mathf.Pow(p.x / 0.02f, 2f)) * Mathf.Clamp01(-z + 0.3f);
                return p;
            }), Mat.Bone, StalkerSkin, new Vector3(0f, 0.12f, 0.02f));
            foreach (float side in BothSides)
            {
                var brow = BeastKit.Curve(5, new Vector3(side * 0.01f, 0.2f, 0.1f), new Vector3(side * 0.05f, 0.205f, 0.06f), new Vector3(side * 0.085f, 0.18f, -0.02f));
                Tinted(head, "BrowRidge", BeastKit.Sweep("stalkerBrow" + side, brow, BeastKit.Taper(5, 0.016f, 0.008f), BeastKit.Taper(5, 0.012f, 0.006f), 5), Mat.Bone, StalkerSkin * 1.12f, Vector3.zero);
                Tinted(head, "BrowRidge", BeastKit.Egg(new Vector3(0.024f, 0.012f, 0.012f), 7, 5), Mat.Dark, StalkerPitch, new Vector3(side * 0.045f, 0.175f, 0.085f), new Vector3(0f, side * 25f, 0f));
            }
            Tinted(head, "Jaw", BeastKit.Blob("stalkerJaw", new Vector3(0.06f, 0.025f, 0.17f), 12, 7, p =>
            {
                float z = p.z / 0.17f;
                p.x *= Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(z));
                if (p.y > 0f) p.y *= 0.4f;
                return p;
            }), Mat.Bone, StalkerBruise, new Vector3(0f, 0.04f, 0.05f), new Vector3(14f, 0f, 0f));
            Tinted(head, "MawDark", BeastKit.Egg(new Vector3(0.04f, 0.025f, 0.14f), 8, 6), Mat.Dark, StalkerPitch, new Vector3(0f, 0.07f, 0.08f), new Vector3(8f, 0f, 0f));
            var maw = BeastKit.Lit(head, "MawGlow", BeastKit.Egg(new Vector3(0.015f, 0.009f, 0.09f), 6, 5), StalkerHeart * 0.9f, new Vector3(0f, 0.065f, 0.07f), new Vector3(8f, 0f, 0f));
            for (int k = 0; k < 7; k++)
                foreach (float side in BothSides)
                {
                    float z = 0.02f + k * 0.03f;
                    Tinted(head, "Tooth", BeastKit.Claw(0.045f - k * 0.002f, 0.0065f, 15f, 0.8f, 4, 3), Mat.Bone, new Color(0.86f, 0.82f, 0.7f), new Vector3(side * (0.038f - k * 0.0035f), 0.09f - k * 0.004f, z), new Vector3(180f - k * 2f, 0f, side * 8f));
                    Tinted(head, "Tooth", BeastKit.Claw(0.035f - k * 0.002f, 0.006f, -12f, 0.8f, 4, 3), Mat.Bone, new Color(0.8f, 0.76f, 0.64f), new Vector3(side * (0.032f - k * 0.003f), 0.045f + k * 0.004f, z + 0.012f), new Vector3(12f, 0f, side * -8f));
                }
            return maw;
        }

        private static void StalkerArm(Transform shoulder, float side)
        {
            Tinted(shoulder, "UpperArm", Muscle("stalkerUpper", new Vector3(0f, -0.04f, 0f), new Vector3(0f, -0.54f, -0.01f), new[] { 0.048f, 0.044f, 0.036f, 0.032f, 0.036f }, 0.85f, 0.2f), Mat.Bone, StalkerSkin, Vector3.zero);
            Tinted(shoulder, "Elbow", BeastKit.Blob("stalkerElbow", new Vector3(0.042f, 0.05f, 0.045f), 8, 6, p => { if (p.z < 0f) p.z *= 1.4f; return p; }), Mat.Bone, StalkerSkin * 1.1f, new Vector3(0f, -0.55f, -0.012f));
            Tinted(shoulder, "Forearm", Muscle("stalkerFore", new Vector3(0f, -0.56f, -0.01f), new Vector3(0f, -1.04f, 0.005f), new[] { 0.04f, 0.038f, 0.03f, 0.024f, 0.026f }, 0.75f, 0.15f), Mat.Bone, StalkerSkin * 0.94f, Vector3.zero);
            var palm = new Vector3(0f, -1.08f, 0.005f);
            Tinted(shoulder, "Palm", BeastKit.Blob("stalkerPalm", new Vector3(0.05f, 0.05f, 0.018f), 8, 6, p => { if (p.y < 0f) p.x *= 1.12f; return p; }), Mat.Bone, StalkerBruise, palm);
            for (int f = 0; f < 4; f++)
            {
                float x = -0.036f + f * 0.024f;
                float spread = (f - 1.5f) * 5f;
                var knuckle = palm + new Vector3(x, -0.045f, 0.004f);
                var tip = knuckle + Quaternion.Euler(-10f, 0f, spread) * new Vector3(0f, -0.2f, 0f);
                var finger = BeastKit.Curve(6, knuckle, Vector3.Lerp(knuckle, tip, 0.5f) + new Vector3(0f, 0f, 0.012f), tip + new Vector3(0f, 0f, 0.02f));
                Tinted(shoulder, "Finger" + f, BeastKit.Sweep("stalkerFinger" + f, finger, BeastKit.Taper(6, 0.012f, 0.009f), BeastKit.Taper(6, 0.012f, 0.009f), 6), Mat.Bone, StalkerSkin * 0.9f, Vector3.zero);
                Tinted(shoulder, "Knuckle" + f, BeastKit.Egg(new Vector3(0.014f, 0.012f, 0.014f), 6, 4), Mat.Bone, StalkerSkin * 1.1f, knuckle);
                Tinted(shoulder, "Knuckle" + f, BeastKit.Egg(new Vector3(0.012f, 0.012f, 0.012f), 6, 4), Mat.Bone, StalkerSkin * 1.05f, finger[3]);
                Tinted(shoulder, "Talon" + f, BeastKit.Claw(0.15f, 0.011f, -60f, 0.6f, 5, 6), Mat.Bone, StalkerClaw, finger[5], new Vector3(180f, 0f, spread));
            }
            var thumb = BeastKit.Curve(5, palm + new Vector3(0.045f * side, 0f, 0.012f), palm + new Vector3(0.07f * side, -0.06f, 0.03f), palm + new Vector3(0.06f * side, -0.12f, 0.04f));
            Tinted(shoulder, "Thumb", BeastKit.Sweep("stalkerThumb" + side, thumb, BeastKit.Taper(5, 0.012f, 0.008f), BeastKit.Taper(5, 0.012f, 0.008f), 6), Mat.Bone, StalkerSkin * 0.9f, Vector3.zero);
            Tinted(shoulder, "Thumb", BeastKit.Claw(0.08f, 0.008f, -50f, 0.6f, 5, 4), Mat.Bone, StalkerClaw, thumb[4], new Vector3(180f, 0f, -side * 20f));
        }

        private static void StalkerLeg(Transform hip, float side)
        {
            Tinted(hip, "Thigh", Muscle("stalkerThigh", new Vector3(0f, -0.01f, 0.005f), new Vector3(0f, -0.45f, 0.012f), new[] { 0.06f, 0.055f, 0.046f, 0.038f, 0.036f }, 0.9f, 0.3f), Mat.Bone, StalkerSkin * 0.92f, Vector3.zero);
            Tinted(hip, "Knee", BeastKit.Egg(new Vector3(0.04f, 0.045f, 0.045f), 7, 5), Mat.Bone, StalkerSkin * 1.1f, new Vector3(0f, -0.46f, 0.025f));
            Tinted(hip, "Shin", Muscle("stalkerShin", new Vector3(0f, -0.47f, 0.005f), new Vector3(0f, -0.86f, -0.01f), new[] { 0.034f, 0.036f, 0.028f, 0.022f, 0.022f }, 0.95f, -0.5f), Mat.Bone, StalkerSkin * 0.88f, Vector3.zero);
            Tinted(hip, "Foot", BeastKit.Blob("stalkerFoot", new Vector3(0.034f, 0.024f, 0.11f), 9, 6, p =>
            {
                if (p.y < 0f) p.y *= 0.4f;
                if (p.z > 0f) p.y *= 1f - 0.5f * p.z / 0.11f;
                return p;
            }), Mat.Bone, StalkerBruise, new Vector3(0f, -0.892f, 0.07f));
            for (int t = 0; t < 3; t++)
                Tinted(hip, "ToeClaw" + t, BeastKit.Claw(0.08f, 0.009f, 50f, 0.6f, 5, 4), Mat.Bone, StalkerClaw, new Vector3(-0.02f + t * 0.02f, -0.9f, 0.17f), new Vector3(85f, (t - 1) * 10f, 0f));
            Tinted(hip, "HeelSpur", BeastKit.Horn(0.09f, 0.012f, -30f, 0f, 0, 5, 4), Mat.Bone, StalkerClaw, new Vector3(0f, -0.86f, -0.04f), new Vector3(-120f, 0f, side * 6f));
        }
    }
}
