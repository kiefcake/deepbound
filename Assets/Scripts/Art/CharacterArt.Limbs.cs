using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static void BuildLegs(HumanoidRig rig, float spacing, float hipHeight, string armour, string under, float width)
        {
            bool plate = armour == Mat.Steel;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var hip = MeshKit.Pivot(rig.Hips, i == 0 ? "LegL" : "LegR", new Vector3(spacing * side, 0f, 0f));
                float w = width * 0.5f;
                MeshKit.Part(hip, "Thigh", Muscle("limbThigh" + BeastKit.K(w), new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.44f, 0.01f), new[] { w * 1.22f, w * 1.2f, w * 1.08f, w * 0.94f, w * 0.82f }, 0.92f, 0.18f), under, Vector3.zero);
                if (plate)
                {
                    MeshKit.Part(hip, "Cuisse", BeastKit.Shell("limbCuisse" + BeastKit.K(w), new Vector3(w * 1.25f, 0.2f, w * 1.2f), -70f, 60f, -110f, 110f, 0.006f, 12, 6), armour, new Vector3(0f, -0.22f, 0.012f));
                    MeshKit.Part(hip, "Knee", BeastKit.Shell("limbPoleyn", new Vector3(0.068f, 0.062f, 0.06f), -60f, 80f, -120f, 120f, 0.006f, 12, 6), armour, new Vector3(0f, -0.46f, 0.035f));
                    foreach (float s in BothSides)
                        MeshKit.Part(hip, "KneeWing", BeastKit.Shell("limbKneeWing", new Vector3(0.05f, 0.045f, 0.012f), -80f, 80f, -90f, 90f, 0.004f, 8, 5), armour, new Vector3(s * 0.058f, -0.46f, 0.03f), new Vector3(0f, s * 80f, 0f));
                    MeshKit.Part(hip, "Greave", BeastKit.Drape("limbGreave", new[] { new Vector2(0.074f, -0.49f), new Vector2(0.082f, -0.6f), new Vector2(0.074f, -0.74f), new Vector2(0.066f, -0.84f), new Vector2(0.08f, -0.88f) }, 0f, 360f, 0, 0f, 0f, 0, 0.92f, 0.006f, 18, 5), armour, Vector3.zero);
                    MeshKit.Part(hip, "GreaveRidge", BeastKit.Sweep("limbGreaveRidge", BeastKit.Curve(6, new Vector3(0f, -0.5f, 0.07f), new Vector3(0f, -0.62f, 0.081f), new Vector3(0f, -0.84f, 0.066f)), BeastKit.Fill(6, 0.006f), BeastKit.Fill(6, 0.004f), 4), armour, Vector3.zero);
                }
                else
                {
                    MeshKit.Part(hip, "Knee", BeastKit.Blob("limbKneePad", new Vector3(0.062f, 0.058f, 0.04f), 9, 6, p => { p.z = Mathf.Max(p.z, -0.01f); return p; }), armour, new Vector3(0f, -0.46f, 0.04f));
                    MeshKit.Part(hip, "Greave", Muscle("limbCalf", new Vector3(0f, -0.47f, 0f), new Vector3(0f, -0.86f, -0.005f), new[] { 0.068f, 0.076f, 0.07f, 0.06f, 0.056f }, 0.95f, -0.25f), armour, Vector3.zero);
                }
                MeshKit.Part(hip, "BootCuff", BeastKit.Drape("limbBootCuff", new[] { new Vector2(0.09f, -0.62f), new Vector2(0.095f, -0.66f), new Vector2(0.08f, -0.7f) }, 0f, 360f, 5, 0.006f, 0f, 2, 1.05f, 0.006f, 16, 2), under, Vector3.zero);
                MeshKit.Part(hip, "Boot", BeastKit.Blob("limbBoot", new Vector3(0.066f, 0.075f, 0.1f), 12, 8, p =>
                {
                    float f = Mathf.Clamp01(p.z / 0.1f);
                    p.y = Mathf.Max(p.y, -0.045f) - 0.035f * f * Mathf.Clamp01((p.y + 0.075f) / 0.15f);
                    p.x *= 1f - 0.18f * Mathf.Clamp01(-p.z / 0.1f);
                    return p;
                }), under, new Vector3(0f, -0.9f, 0.02f));
                MeshKit.Part(hip, "Boot", Muscle("limbShaft", new Vector3(0f, -0.88f, 0f), new Vector3(0f, -0.66f, 0f), new[] { 0.068f, 0.066f, 0.07f, 0.08f }, 1f, 0f), under, Vector3.zero);
                MeshKit.Part(hip, "Toe", BeastKit.Blob("limbToe", new Vector3(0.058f, 0.04f, 0.06f), 10, 6, p => { p.y = Mathf.Max(p.y, -0.03f); return p; }), under, new Vector3(0f, -0.915f, 0.1f));
                var sole = MeshKit.Part(hip, "Sole", BeastKit.Block(new Vector3(0.12f, 0.022f, 0.25f), 0.008f), Mat.Leather, new Vector3(0f, -0.94f, 0.045f));
                ArtLibrary.Tint(sole.GetComponent<Renderer>(), new Color(0.12f, 0.09f, 0.07f));
                MeshKit.Part(hip, "Heel", BeastKit.Block(new Vector3(0.09f, 0.03f, 0.06f), 0.006f), Mat.Leather, new Vector3(0f, -0.935f, -0.05f));
                var strap = MeshKit.Part(hip, "BootStrap", BeastKit.Sweep("limbBootStrap", BeastKit.Ellipse(new Vector3(0f, -0.84f, 0.01f), new Vector3(0.072f, 0f, 0f), new Vector3(0f, -0.012f, 0.075f), 14), BeastKit.Fill(14, 0.0045f), BeastKit.Fill(14, 0.009f), 4, Vector3.up, false, true), Mat.Leather, Vector3.zero);
                ArtLibrary.Tint(strap.GetComponent<Renderer>(), new Color(0.18f, 0.12f, 0.08f));
                MeshKit.Part(hip, "BootBuckle", ItemKit.Torus(0.011f, 0.0028f, 10, 4), Mat.Gold, new Vector3(side * 0.06f, -0.846f, 0.045f), new Vector3(0f, side * 50f, 90f));
                if (i == 0) rig.LegL = hip; else rig.LegR = hip;
            }
        }

        private static void TintBoots(HumanoidRig rig, Color c)
        {
            foreach (var leg in new[] { rig.LegL, rig.LegR })
                foreach (Transform part in leg)
                    if (part.name == "Boot" || part.name == "Toe" || part.name == "BootCuff") ArtLibrary.Tint(part.GetComponent<Renderer>(), c);
        }

        private static void GlovedHand(Transform arm, float side, string mat, float y, float size = 1f)
        {
            MeshKit.Part(arm, "Hand", BeastKit.Blob("limbPalm" + BeastKit.K(size), new Vector3(0.036f, 0.045f, 0.028f) * size, 9, 6, p => { p.x *= 1f - 0.15f * Mathf.Clamp01(p.y / (0.045f * size)); return p; }), mat, new Vector3(0f, y, 0.008f));
            for (int f = 0; f < 4; f++)
            {
                var k = new Vector3(side * (0.008f - f * 0.004f) * size, y - 0.04f * size, (0.024f - f * 0.016f) * size);
                var tip = k + new Vector3(0f, -0.012f, 0.03f) * size;
                MeshKit.Part(arm, "Finger", BeastKit.Sweep("limbFinger" + f + "_" + side + BeastKit.K(size), BeastKit.Curve(4, k, k + new Vector3(0f, -0.03f, 0.004f) * size, tip), BeastKit.Fill(4, 0.0105f * size), BeastKit.Fill(4, 0.0105f * size), 5), mat, Vector3.zero);
            }
            MeshKit.Part(arm, "Thumb", BeastKit.Sweep("limbThumb" + side + BeastKit.K(size), BeastKit.Curve(4, new Vector3(-side * 0.026f, y + 0.005f, 0.022f), new Vector3(-side * 0.03f, y - 0.025f, 0.04f), new Vector3(-side * 0.012f, y - 0.04f, 0.05f)), BeastKit.Taper(4, 0.012f * size, 0.009f * size), BeastKit.Taper(4, 0.012f * size, 0.009f * size), 5), mat, Vector3.zero);
        }

        private static Transform BuildSleeveArm(Transform torso, string name, float side, Color robe)
        {
            var shoulder = MeshKit.Pivot(torso, name, new Vector3(0.25f * side, 0.5f, 0f));
            var upper = MeshKit.Part(shoulder, "Sleeve", BeastKit.Drape("limbSleeve", new[] { new Vector2(0.078f, 0.04f), new Vector2(0.074f, -0.16f), new Vector2(0.082f, -0.34f), new Vector2(0.1f, -0.48f), new Vector2(0.108f, -0.52f) }, 0f, 360f, 6, 0.012f, 0.012f, 3, 1f, 0.007f, 18, 7), Mat.Cloth, Vector3.zero);
            ArtLibrary.Tint(upper.GetComponent<Renderer>(), robe);
            ArtLibrary.Tint(MeshKit.Part(shoulder, "Shoulder", BeastKit.Egg(new Vector3(0.085f, 0.07f, 0.08f), 10, 7), Mat.Cloth, new Vector3(0.01f * side, 0f, 0f)).GetComponent<Renderer>(), robe);
            var cuff = MeshKit.Part(shoulder, "Cuff", BeastKit.Sweep("limbCuff", BeastKit.Ellipse(new Vector3(0f, -0.5f, 0f), new Vector3(0.104f, 0f, 0f), new Vector3(0f, 0f, 0.104f), 16), BeastKit.Fill(16, 0.012f), BeastKit.Fill(16, 0.022f), 5, Vector3.up, false, true), Mat.Cloth, Vector3.zero);
            ArtLibrary.Tint(cuff.GetComponent<Renderer>(), robe * 0.6f);
            MeshKit.Part(shoulder, "Wrist", BeastKit.Rod(new Vector3(0f, -0.48f, 0f), new Vector3(0f, -0.575f, 0.006f), 0.03f, 0.027f, 7), Mat.Leather, Vector3.zero);
            GlovedHand(shoulder, side, Mat.Leather, -0.6f);
            return shoulder;
        }

        private static Transform BuildKnightArm(Transform torso, string name, float side)
        {
            var shoulder = MeshKit.Pivot(torso, name, new Vector3(0.29f * side, 0.5f, 0f));
            var tilt = new Vector3(0f, 0f, -18f * side);
            MeshKit.Part(shoulder, "Pauldron", BeastKit.Shell("limbPauldron", new Vector3(0.165f, 0.13f, 0.15f), -35f, 90f, -180f, 180f, 0.008f, 20, 7), Mat.Steel, new Vector3(0.03f * side, -0.02f, 0f), tilt);
            for (int k = 0; k < 2; k++)
                MeshKit.Part(shoulder, "PauldronLame", BeastKit.Shell("limbLame" + k, new Vector3(0.16f - k * 0.012f, 0.06f, 0.145f - k * 0.01f), -50f, 15f, -150f, 150f, 0.006f, 18, 3), Mat.Steel, new Vector3(0.035f * side, -0.09f - k * 0.045f, 0f), tilt);
            var trim = BeastKit.Sweep("limbPauldronTrim", BeastKit.Latitude(new Vector3(0.165f, 0.13f, 0.15f), -35f, -180f, 180f, 24, 0.004f), BeastKit.Fill(24, 0.008f), BeastKit.Fill(24, 0.006f), 5, Vector3.up, false, true);
            MeshKit.Part(shoulder, "PauldronTrim", trim, Mat.Gold, new Vector3(0.03f * side, -0.02f, 0f), tilt);
            MeshKit.Part(shoulder, "PauldronRidge", BeastKit.Sweep("limbPauldronRidge" + side, BeastKit.Meridian(new Vector3(0.165f, 0.13f, 0.15f), 90f * side, -20f, 88f, 8, 0.006f), BeastKit.Fill(8, 0.007f), BeastKit.Fill(8, 0.012f), 4), Mat.Steel, new Vector3(0.03f * side, -0.02f, 0f), tilt);
            MeshKit.Part(shoulder, "UpperArm", Muscle("limbUpperArm", new Vector3(0f, -0.05f, 0f), new Vector3(0f, -0.34f, 0f), new[] { 0.066f, 0.07f, 0.064f, 0.058f }, 0.95f, 0.2f), Mat.Leather, Vector3.zero);
            MeshKit.Part(shoulder, "Elbow", BeastKit.Shell("limbCouter", new Vector3(0.056f, 0.06f, 0.055f), -70f, 70f, 90f, 270f, 0.006f, 10, 6), Mat.Steel, new Vector3(0f, -0.35f, -0.006f));
            MeshKit.Part(shoulder, "ElbowFan", BeastKit.Shell("limbCouterFan", new Vector3(0.05f, 0.05f, 0.012f), -80f, 80f, -90f, 90f, 0.004f, 8, 5), Mat.Steel, new Vector3(side * 0.048f, -0.35f, -0.01f), new Vector3(0f, side * 90f, 0f));
            MeshKit.Part(shoulder, "Bracer", BeastKit.Drape("limbVambrace", new[] { new Vector2(0.058f, -0.38f), new Vector2(0.064f, -0.44f), new Vector2(0.056f, -0.53f), new Vector2(0.05f, -0.56f) }, 0f, 360f, 0, 0f, 0f, 0, 0.95f, 0.006f, 16, 4), Mat.Steel, Vector3.zero);
            MeshKit.Part(shoulder, "Gauntlet", BeastKit.Drape("limbGauntletCuff", new[] { new Vector2(0.056f, -0.53f), new Vector2(0.066f, -0.555f), new Vector2(0.076f, -0.585f) }, 0f, 360f, 0, 0f, 0f, 0, 0.95f, 0.006f, 16, 3), Mat.Steel, Vector3.zero);
            GlovedHand(shoulder, side, Mat.Steel, -0.625f, 1.08f);
            MeshKit.Part(shoulder, "Knuckles", BeastKit.Shell("limbKnuckle", new Vector3(0.04f, 0.016f, 0.034f), -30f, 70f, -100f, 100f, 0.004f, 10, 3), Mat.Steel, new Vector3(0f, -0.665f, 0.012f));
            return shoulder;
        }
    }
}
