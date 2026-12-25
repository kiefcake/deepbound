using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color RoyalGold = new Color(0.86f, 0.66f, 0.28f), RoyalPurple = new Color(0.3f, 0.07f, 0.34f), Ermine = new Color(0.86f, 0.83f, 0.76f);

        private static void DressKing(HumanoidRig rig, Transform grip, Renderer eyeL, Renderer eyeR)
        {
            var glow = new List<Renderer> { eyeL, eyeR };
            var head = rig.Head;
            var gem = new Color(0.45f, 0.75f, 1f);
            Tinted(head, "CrownBand", BeastKit.Drape("kingBand", new[] { new Vector2(0.128f, 0.245f), new Vector2(0.126f, 0.21f), new Vector2(0.124f, 0.18f) }, 0f, 360f, 0, 0f, 0f, 0, 1.14f, 0.007f, 28, 2), Mat.Gold, RoyalGold, new Vector3(0f, 0f, -0.012f));
            foreach (float y in new[] { 0.18f, 0.245f })
                Tinted(head, "Crown", BeastKit.Sweep("kingRim" + y, BeastKit.Ellipse(new Vector3(0f, y, -0.012f), new Vector3(0.133f, 0f, 0f), new Vector3(0f, 0f, 0.152f), 24), BeastKit.Fill(24, 0.006f), BeastKit.Fill(24, 0.005f), 5, Vector3.up, false, true), Mat.Gold, RoyalGold * 0.9f, Vector3.zero);
            var fleur = BeastKit.Extrude("kingFleur", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.022f, 0f), new Vector2(0.018f, 0.02f), new Vector2(0.034f, 0.034f), new Vector2(0.03f, 0.06f), new Vector2(0.014f, 0.046f),
                new Vector2(0.008f, 0.07f), new Vector2(0f, 0.1f), new Vector2(-0.008f, 0.07f), new Vector2(-0.014f, 0.046f), new Vector2(-0.03f, 0.06f), new Vector2(-0.034f, 0.034f), new Vector2(-0.018f, 0.02f), new Vector2(-0.022f, 0f),
            }, 0.008f, 0.002f);
            for (int i = 0; i < 5; i++)
            {
                float a = (i * 72f + 36f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * 0.132f, 0.24f, Mathf.Cos(a) * 0.15f - 0.012f);
                var tine = MeshKit.Pivot(head, "Tine" + i, at, new Vector3(0f, i * 72f + 36f, 0f));
                Tinted(tine, "TineBlade", BeastKit.Horn(0.17f, 0.016f, -18f, 0f, 0, 5, 6), Mat.Gold, RoyalGold, Vector3.zero);
                Tinted(head, "TineBall" + i, BeastKit.Ball(0.014f, 7, 5), Mat.Gold, RoyalGold * 1.05f, at + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.05f + Vector3.up * 0.16f);
                float b = i * 72f * Mathf.Deg2Rad;
                Tinted(head, "CrownPoint" + i, fleur, Mat.Gold, RoyalGold, new Vector3(Mathf.Sin(b) * 0.134f, 0.238f, Mathf.Cos(b) * 0.153f - 0.012f), new Vector3(-6f, i * 72f, 0f));
                if (i == 0) continue;
                var g = Lit(head, "Gem" + i, BeastKit.Egg(new Vector3(0.012f, 0.014f, 0.007f), 8, 5), i == 0 ? gem : new Color(0.9f, 0.2f, 0.25f), new Vector3(Mathf.Sin(b) * 0.137f, 0.212f, Mathf.Cos(b) * 0.156f - 0.012f), new Vector3(0f, i * 72f, 0f));
                if (i % 2 == 0) glow.Add(g.GetComponent<Renderer>());
                Tinted(head, "Crown", ItemKit.Torus(0.016f, 0.003f, 12, 4), Mat.Gold, RoyalGold * 0.85f, new Vector3(Mathf.Sin(b) * 0.135f, 0.212f, Mathf.Cos(b) * 0.154f - 0.012f), new Vector3(90f, i * 72f, 0f));
            }
            SetGem(head, new Vector3(0f, 0.212f, 0.146f), Vector3.forward, 0.05f, gem, RoyalGold, false);

            GothicKit.Cloak(rig.Torso, RoyalPurple, 1.15f, 0.28f, RoyalGold, true);
            ShoulderCape(rig.Torso, "Mantle", Ermine, 0.4f, 12, 7);
            for (int i = 0; i < 14; i++)
            {
                float a = i * (360f / 14f) * Mathf.Deg2Rad;
                float y = 0.47f + (i % 2) * 0.05f;
                float r = Mathf.Lerp(0.255f, 0.262f, Mathf.InverseLerp(0.54f, 0.46f, y)) + 0.006f;
                Tinted(rig.Torso, "Ermine" + i, BeastKit.Blob("ermineTail", new Vector3(0.011f, 0.024f, 0.006f), 6, 5, p => { p.x *= 1f - 0.6f * Mathf.Clamp01(-p.y / 0.024f); return p; }), Mat.Cloth, new Color(0.06f, 0.05f, 0.05f), new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r * 0.8f), new Vector3(0f, i * (360f / 14f), 0f));
            }
            var links = BeastKit.Ellipse(new Vector3(0f, 0.6f, 0.01f), new Vector3(0.16f, 0f, 0f), new Vector3(0f, -0.06f, 0.15f), 15, -90f, 90f);
            for (int i = 0; i < links.Length; i++)
                Tinted(rig.Torso, "OfficeChain", ItemKit.Torus(0.013f, 0.0032f, 10, 4), Mat.Gold, RoyalGold, links[i], new Vector3(0f, (i - 7) * 12f, i % 2 == 0 ? 0f : 90f));
            Tinted(rig.Torso, "OfficePendant", BeastKit.Extrude("kingPendant", new[] { new Vector2(0f, 0.035f), new Vector2(0.03f, 0f), new Vector2(0f, -0.04f), new Vector2(-0.03f, 0f) }, 0.009f, 0.003f), Mat.Gold, RoyalGold, new Vector3(0f, 0.5f, 0.17f), new Vector3(-12f, 0f, 0f));
            glow.Add(Lit(rig.Torso, "PendantGem", BeastKit.Egg(new Vector3(0.012f, 0.014f, 0.006f), 7, 5), gem, new Vector3(0f, 0.5f, 0.177f), new Vector3(-12f, 0f, 0f)).GetComponent<Renderer>());

            Tinted(grip, "Pommel", BeastKit.Blob("kingPommel", new Vector3(0.026f, 0.03f, 0.026f), 9, 7, p => { p.y += 0.008f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 4f) * Mathf.Clamp01(p.y / 0.03f); return p; }), Mat.Gold, RoyalGold, new Vector3(0f, -0.29f, 0f));
            Tinted(grip, "Handle", WrappedGrip("kingSword", -0.27f, 0.02f, 0.017f, 8), Mat.Leather, new Color(0.25f, 0.06f, 0.08f), Vector3.zero);
            var guard = BeastKit.Curve(9, new Vector3(-0.2f, 0.085f, 0f), new Vector3(-0.1f, 0.03f, 0f), new Vector3(0.1f, 0.03f, 0f), new Vector3(0.2f, 0.085f, 0f));
            Tinted(grip, "Guard", BeastKit.Sweep("kingGuard", guard, new[] { 0.008f, 0.011f, 0.013f, 0.016f, 0.02f, 0.016f, 0.013f, 0.011f, 0.008f }, new[] { 0.008f, 0.01f, 0.012f, 0.014f, 0.018f, 0.014f, 0.012f, 0.01f, 0.008f }, 6), Mat.Gold, RoyalGold, Vector3.zero);
            foreach (float s in BothSides)
                Tinted(grip, "Guard", BeastKit.Horn(0.06f, 0.011f, -50f, 0f, 0, 5, 5), Mat.Gold, RoyalGold, new Vector3(s * 0.2f, 0.085f, 0f), new Vector3(0f, 0f, -s * 45f));
            Tinted(grip, "Guard", BeastKit.Blob("kingRicasso", new Vector3(0.04f, 0.03f, 0.016f), 8, 6), Mat.Gold, RoyalGold, new Vector3(0f, 0.045f, 0f));
            glow.Add(Lit(grip, "GuardGem", BeastKit.Egg(new Vector3(0.012f, 0.014f, 0.006f), 7, 5), gem, new Vector3(0f, 0.045f, 0.016f)).GetComponent<Renderer>());
            Tinted(grip, "Blade", BeastKit.Blade("kingBlade", new[] { 0.06f, 0.12f, 0.9f, 1.12f, 1.22f }, new[] { 0.042f, 0.046f, 0.036f, 0.02f, 0.001f }, new[] { 0.008f, 0.0075f, 0.0062f, 0.004f, 0.0006f }), Mat.Steel, new Color(0.6f, 0.62f, 0.68f), Vector3.zero);
            foreach (float z in new[] { 0.0068f, -0.0068f })
                glow.Add(Lit(grip, "Rune", BeastKit.Block(new Vector3(0.008f, 0.82f, 0.0014f), 0.0005f), gem, new Vector3(0f, 0.53f, z)).GetComponent<Renderer>());
            rig.GlowRenderers = glow.ToArray();
            rig.StrideLength = 1.4f;
        }

        private static HumanoidRig BuildWraith(Transform root)
        {
            var visual = MeshKit.Pivot(root, "WraithVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = new Color(0.45f, 0.75f, 1f);
            var shroud = new Color(0.16f, 0.2f, 0.3f, 0.55f);
            var bone = new Color(0.75f, 0.85f, 0.95f);

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.95f, 0f));
            rig.LegL = MeshKit.Pivot(rig.Hips, "LegL", new Vector3(-0.1f, 0f, 0f));
            rig.LegR = MeshKit.Pivot(rig.Hips, "LegR", new Vector3(0.1f, 0f, 0f));
            BeastKit.Put(rig.Hips, "Shroud", BeastKit.Drape("wraithShroud", new[] { new Vector2(0.19f, 0.08f), new Vector2(0.25f, -0.12f), new Vector2(0.33f, -0.42f), new Vector2(0.31f, -0.66f), new Vector2(0.22f, -0.8f) }, 0f, 360f, 9, 0.045f, 0.22f, 4, 0.9f, 0.01f, 36, 8), Mat.Smoke, shroud, Vector3.zero);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * 0.24f, -0.72f, Mathf.Cos(a) * 0.22f);
                BeastKit.Put(rig.Hips, "Tatter" + i, KelpStrand("wraithTatter" + i, Vector3.zero, 0.22f + Hash01(i * 7) * 0.2f, 0.07f, 0.04f, i), Mat.Smoke, shroud * (0.85f + 0.1f * (i % 3)), at, new Vector3(0f, i * 40f + 90f, 0f));
            }

            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            BuildRibcage(rig.Torso);
            rig.Head = MeshKit.Pivot(rig.Torso, "Head", new Vector3(0f, 0.68f, 0f));
            BuildSpine(rig.Torso, rig.Head);
            BuildSkull(rig.Head);
            BeastKit.Put(rig.Torso, "Robe", BeastKit.Drape("wraithRobe", new[] { new Vector2(0.1f, 0.66f), new Vector2(0.21f, 0.6f), new Vector2(0.255f, 0.44f), new Vector2(0.245f, 0.22f), new Vector2(0.2f, 0.02f) }, 180f, 250f, 8, 0.02f, 0.03f, 6, 0.8f, 0.008f, 28, 7), Mat.Smoke, shroud, Vector3.zero);
            BeastKit.Put(rig.Torso, "Mantle", BeastKit.Drape("wraithMantle", new[] { new Vector2(0.12f, 0.67f), new Vector2(0.26f, 0.6f), new Vector2(0.33f, 0.44f), new Vector2(0.35f, 0.2f) }, 180f, 300f, 10, 0.03f, 0.2f, 9, 0.85f, 0.008f, 32, 6), Mat.Smoke, shroud * 0.85f, Vector3.zero);
            foreach (var r in rig.Torso.GetComponentsInChildren<Renderer>())
                if (ArtLibrary.Is(r.sharedMaterial, Mat.Bone)) ArtLibrary.Tint(r, bone);

            var eyeL = BeastKit.Lit(rig.Head, "EyeL", BeastKit.Egg(new Vector3(0.016f, 0.013f, 0.008f), 7, 5), rig.GlowColor, new Vector3(-0.045f, 0.128f, 0.118f));
            var eyeR = BeastKit.Lit(rig.Head, "EyeR", BeastKit.Egg(new Vector3(0.016f, 0.013f, 0.008f), 7, 5), rig.GlowColor, new Vector3(0.045f, 0.128f, 0.118f));
            var hood = DeepHood(rig.Head, "Hood", new Color(0.1f, 0.12f, 0.18f, 0.75f), new Vector3(0.19f, 0.2f, 0.2f), new Vector3(0f, 0.15f, -0.03f), 34f, 5, 0.09f);
            hood.GetComponent<Renderer>().sharedMaterial = ArtLibrary.Get(Mat.Smoke);
            ArtLibrary.Tint(hood.GetComponent<Renderer>(), new Color(0.1f, 0.12f, 0.18f, 0.75f));

            rig.ArmR = BuildBoneArm(rig.Torso, "ArmR", 1f);
            rig.ArmL = BuildBoneArm(rig.Torso, "ArmL", -1f);
            foreach (var arm in new[] { rig.ArmR, rig.ArmL })
            {
                float s = arm == rig.ArmR ? 1f : -1f;
                BeastKit.Put(arm, "Sleeve", BeastKit.Drape("wraithSleeve", new[] { new Vector2(0.06f, 0.03f), new Vector2(0.08f, -0.2f), new Vector2(0.12f, -0.4f), new Vector2(0.15f, -0.5f) }, 0f, 360f, 5, 0.014f, 0.1f, 3, 1f, 0.006f, 16, 6), Mat.Smoke, shroud, Vector3.zero);
                for (int f = 0; f < 4; f++)
                {
                    var k = new Vector3((f - 1.5f) * 0.016f, -0.64f, 0.012f);
                    BeastKit.Put(arm, "Claw" + f, BeastKit.Claw(0.3f - Mathf.Abs(f - 1.5f) * 0.04f, 0.007f, 40f, 0.8f, 5, 7), Mat.Bone, bone, k, new Vector3(180f, 0f, (f - 1.5f) * 8f * s));
                }
            }

            var light = new GameObject("WraithGlow").AddComponent<Light>();
            light.transform.SetParent(visual, false);
            light.transform.localPosition = new Vector3(0f, 1.6f, 0.3f);
            light.type = LightType.Point;
            light.color = new Color(0.45f, 0.7f, 1f);
            light.range = 3.5f;
            light.intensity = 1.2f;
            light.shadows = LightShadows.None;
            rig.GlowRenderers = new[] { eyeL, eyeR };
            rig.StrideLength = 1.4f;
            return rig;
        }

        private static void BuildGravewarden(HumanoidRig rig, Transform grip, Renderer eyeL, Renderer eyeR)
        {
            var rust = new Color(0.47f, 0.43f, 0.41f);
            var dark = rust * 0.7f;
            dark.a = 1f;
            Tinted(rig.Torso, "Breastplate", BeastKit.Blob("wardenCuirass", new Vector3(0.235f, 0.27f, 0.18f), 16, 10, p =>
            {
                float y = p.y / 0.27f;
                p.x *= 0.88f + 0.12f * Mathf.Clamp01(y + 0.4f);
                if (p.z > 0f) p.z *= 1.04f + 0.1f * Mathf.Exp(-p.x * p.x / 0.005f);
                return p;
            }), Mat.Steel, rust, new Vector3(0f, 0.4f, 0f));
            Tinted(rig.Torso, "Breastplate", BeastKit.Sweep("wardenKeel", BeastKit.Curve(7, new Vector3(0f, 0.18f, 0.185f), new Vector3(0f, 0.4f, 0.21f), new Vector3(0f, 0.6f, 0.16f)), BeastKit.Fill(7, 0.01f), BeastKit.Fill(7, 0.007f), 4), Mat.Steel, rust * 0.9f, Vector3.zero);
            for (int k = 0; k < 2; k++)
                Tinted(rig.Torso, "Breastplate", BeastKit.Drape("wardenPlackart" + k, new[] { new Vector2(0.205f + k * 0.01f, 0.2f - k * 0.07f), new Vector2(0.215f + k * 0.01f, 0.12f - k * 0.07f) }, 0f, 360f, 0, 0f, 0f, 0, 0.82f, 0.008f, 22, 1), Mat.Steel, rust * (0.95f - k * 0.05f), Vector3.zero);
            BeastKit.Studs(rig.Torso, "Breastplate", BeastKit.Every(BeastKit.Latitude(new Vector3(0.235f, 0.27f, 0.19f), -38f, -100f, 100f, 11, 0.004f), 1), 0.008f, Mat.Steel, dark);
            for (int k = 0; k < 3; k++)
                Tinted(rig.Hips, "Tassets", BeastKit.Drape("wardenTasset" + k, new[] { new Vector2(0.2f + k * 0.014f, 0.1f - k * 0.08f), new Vector2(0.22f + k * 0.016f, 0.0f - k * 0.08f) }, 0f, 300f, 0, 0f, 0f, 0, 0.82f, 0.008f, 22, 1), Mat.Steel, rust * (1f - k * 0.06f), Vector3.zero);
            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                if (leg == null) continue;
                Tinted(leg, "Cuisse", BeastKit.Shell("wardenCuisse", new Vector3(0.095f, 0.22f, 0.095f), -80f, 70f, -120f, 120f, 0.008f, 12, 6), Mat.Steel, rust, new Vector3(0f, -0.2f, 0.01f));
                Tinted(leg, "KneeCop", BeastKit.Shell("wardenPoleyn", new Vector3(0.075f, 0.068f, 0.062f), -60f, 80f, -130f, 130f, 0.008f, 12, 6), Mat.Steel, rust * 0.9f, new Vector3(0f, -0.45f, 0.03f));
                Tinted(leg, "KneeCop", BeastKit.Horn(0.05f, 0.014f, 0f, 0f, 0, 5, 3), Mat.Steel, dark, new Vector3(0f, -0.44f, 0.09f), new Vector3(80f, 0f, 0f));
                Tinted(leg, "Greave", BeastKit.Drape("wardenGreave", new[] { new Vector2(0.072f, -0.48f), new Vector2(0.084f, -0.6f), new Vector2(0.074f, -0.76f), new Vector2(0.068f, -0.84f) }, 0f, 360f, 0, 0f, 0f, 0, 0.95f, 0.008f, 18, 4), Mat.Steel, rust, Vector3.zero);
                Tinted(leg, "Sabaton", BeastKit.Blob("wardenSabaton", new Vector3(0.065f, 0.045f, 0.12f), 12, 7, p => { p.y = Mathf.Max(p.y, -0.03f); p.y -= 0.025f * Mathf.Clamp01(p.z / 0.12f); return p; }), Mat.Steel, rust * 0.85f, new Vector3(0f, -0.885f, 0.05f));
                for (int k = 0; k < 3; k++)
                    Tinted(leg, "Sabaton", BeastKit.Shell("wardenLame" + k, new Vector3(0.068f, 0.03f, 0.03f), 0f, 90f, -90f, 90f, 0.005f, 10, 3), Mat.Steel, rust * 0.8f, new Vector3(0f, -0.875f - k * 0.004f, 0.06f + k * 0.035f));
            }

            Tinted(rig.Head, "Helm", BeastKit.Blob("wardenGreatHelm", new Vector3(0.155f, 0.19f, 0.165f), 14, 10, p =>
            {
                float y = p.y / 0.19f;
                float sq = Mathf.Clamp01(1f - Mathf.Abs(y) * 0.6f);
                p.x *= 1f + 0.06f * sq;
                if (p.z > 0f) p.z = Mathf.Lerp(p.z, Mathf.Min(p.z, 0.13f), 0.8f);
                if (y > 0.6f) p.y = Mathf.Lerp(p.y, 0.6f * 0.19f + (p.y - 0.6f * 0.19f) * 0.4f, 1f);
                return p;
            }), Mat.Steel, rust, new Vector3(0f, 0.15f, 0f));
            Tinted(rig.Head, "Helm", BeastKit.Sweep("wardenHelmCross", BeastKit.Curve(6, new Vector3(0f, 0.25f, 0.13f), new Vector3(0f, 0.15f, 0.142f), new Vector3(0f, 0.0f, 0.13f)), BeastKit.Fill(6, 0.012f), BeastKit.Fill(6, 0.008f), 4), Mat.Steel, rust * 0.85f, Vector3.zero);
            Tinted(rig.Head, "Helm", BeastKit.Sweep("wardenHelmBrow", BeastKit.Latitude(new Vector3(0.16f, 0.19f, 0.14f), 0f, -80f, 80f, 10, 0.006f), BeastKit.Fill(10, 0.012f), BeastKit.Fill(10, 0.008f), 4), Mat.Steel, rust * 0.85f, new Vector3(0f, 0.2f, 0f));
            Tinted(rig.Head, "Slit", BeastKit.Block(new Vector3(0.2f, 0.022f, 0.03f), 0.004f), Mat.Dark, Color.black, new Vector3(0f, 0.13f, 0.128f));
            for (int i = 0; i < 4; i++)
                foreach (float s in BothSides)
                    Tinted(rig.Head, "Slit", BeastKit.Egg(new Vector3(0.007f, 0.007f, 0.01f), 5, 3), Mat.Dark, Color.black, new Vector3(s * (0.03f + i * 0.022f), 0.06f, 0.128f - i * 0.005f));
            BeastKit.Studs(rig.Head, "Helm", BeastKit.Every(BeastKit.Latitude(new Vector3(0.156f, 0.19f, 0.166f), -55f, -170f, 170f, 14, 0.003f), 1), 0.007f, Mat.Steel, dark);

            eyeL.transform.localPosition = new Vector3(-0.04f, 0.13f, 0.135f);
            eyeR.transform.localPosition = new Vector3(0.04f, 0.13f, 0.135f);

            for (int i = 0; i < 2; i++)
            {
                var arm = i == 0 ? rig.ArmL : rig.ArmR;
                float s = i == 0 ? -1f : 1f;
                var tilt = new Vector3(0f, 0f, -18f * s);
                Tinted(arm, "Pauldron", BeastKit.Shell("wardenPauldron", new Vector3(0.15f, 0.12f, 0.14f), -35f, 90f, -180f, 180f, 0.009f, 18, 7), Mat.Steel, rust, new Vector3(0.02f * s, 0f, 0f), tilt);
                for (int k = 0; k < 2; k++)
                    Tinted(arm, "Pauldron", BeastKit.Shell("wardenLameA" + k, new Vector3(0.145f - k * 0.012f, 0.055f, 0.135f - k * 0.01f), -50f, 15f, -150f, 150f, 0.007f, 16, 3), Mat.Steel, rust * 0.9f, new Vector3(0.025f * s, -0.07f - k * 0.042f, 0f), tilt);
                Tinted(arm, "Pauldron", BeastKit.Horn(0.11f, 0.026f, 25f, 0f, 2, 5, 5), Mat.Steel, dark, new Vector3(0.05f * s, 0.1f, 0f), new Vector3(0f, 0f, -s * 30f));
            }

            var mount = MeshKit.Pivot(rig.ArmL, "ShieldMount", new Vector3(-0.06f, -0.4f, 0.12f), new Vector3(0f, -90f, 0f));
            Tinted(mount, "Board", BeastKit.Patch("wardenShield", 8, 12, (u, v) =>
            {
                float x = (u - 0.5f) * 0.56f, y = (v - 0.5f) * 1.0f;
                return new Vector3(x, y, 0.06f - 0.35f * x * x);
            }, 0.04f, new Vector3(0f, 0f, -1f)), Mat.Wood, new Color(0.42f, 0.32f, 0.22f), Vector3.zero);
            Tinted(mount, "Face", BeastKit.Patch("wardenShieldFace", 8, 12, (u, v) =>
            {
                float x = (u - 0.5f) * 0.5f, y = (v - 0.5f) * 0.94f;
                return new Vector3(x, y, 0.072f - 0.35f * x * x);
            }, 0.006f, new Vector3(0f, 0f, -1f)), Mat.Steel, rust, Vector3.zero);
            Tinted(mount, "Boss", BeastKit.Shell("wardenBoss", new Vector3(0.08f, 0.08f, 0.05f), 0f, 90f, -180f, 180f, 0.008f, 14, 5), Mat.Steel, rust * 1.05f, new Vector3(0f, 0.05f, 0.072f), new Vector3(-90f, 0f, 0f));
            for (int i = 0; i < 3; i++)
            {
                var band = new Vector3[7];
                for (int k = 0; k < 7; k++) { float x = Mathf.Lerp(-0.285f, 0.285f, k / 6f); band[k] = new Vector3(x, -0.4f + i * 0.4f, 0.08f - 0.35f * x * x); }
                Tinted(mount, "Band" + i, BeastKit.Sweep("wardenBand" + i, band, BeastKit.Fill(7, 0.022f), BeastKit.Fill(7, 0.008f), 4, Vector3.forward), Mat.Steel, dark, Vector3.zero);
                BeastKit.Studs(mount, "Band" + i, BeastKit.Every(band, 2), 0.01f, Mat.Steel, rust);
            }
            Tinted(mount, "Emblem", BeastKit.Blob("wardenSkull", new Vector3(0.06f, 0.07f, 0.03f), 10, 7, p => { if (p.y < -0.02f) p.x *= 0.7f; return p; }), Mat.Bone, new Color(0.85f, 0.8f, 0.68f), new Vector3(0f, 0.28f, 0.08f));
            foreach (float s in BothSides)
                Tinted(mount, "Emblem", BeastKit.Egg(new Vector3(0.016f, 0.014f, 0.01f), 6, 4), Mat.Dark, Color.black, new Vector3(s * 0.022f, 0.29f, 0.106f));

            Tinted(grip, "Haft", Haft("wardenHaft", -0.4f, 0.5f, 0.026f, 0.022f, 0.004f), Mat.Wood, WornWood, Vector3.zero);
            Bands(grip, "Haft", new[] { -0.36f, -0.3f, -0.24f, 0.45f }, 0.028f, 0.006f, Mat.Steel, dark);
            Tinted(grip, "Head", BeastKit.Blob("wardenMaceHead", new Vector3(0.055f, 0.09f, 0.055f), 10, 8), Mat.Steel, rust, new Vector3(0f, 0.56f, 0f));
            var flange = BeastKit.Extrude("wardenFlange", new[] { new Vector2(0f, -0.08f), new Vector2(0.05f, -0.05f), new Vector2(0.075f, 0.02f), new Vector2(0.05f, 0.08f), new Vector2(0f, 0.095f) }, 0.014f, 0.004f);
            for (int i = 0; i < 6; i++)
                Tinted(grip, "Flange" + i, flange, Mat.Steel, rust * 0.95f, new Vector3(0f, 0.56f, 0f), new Vector3(0f, i * 60f - 90f, 0f));
            Tinted(grip, "Head", BeastKit.Horn(0.07f, 0.02f, 0f, 0f, 0, 5, 3), Mat.Steel, dark, new Vector3(0f, 0.64f, 0f));

            rig.GlowRenderers = new[] { eyeL, eyeR };
            rig.StrideLength = 2.6f;
        }
    }
}
