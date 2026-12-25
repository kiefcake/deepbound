using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static void FrontSheet(Transform parent, string name, Vector2[] profile, float arc, int folds, float foldDepth, float tear, int seed, string mat, Color tint)
        {
            var c = new Cloth { Profile = profile, Centre = 0f, Arc = arc, Folds = folds, FoldDepth = foldDepth, Tear = tear, Seed = seed, DepthZ = BodiceDepth, Widen = 0.05f };
            Tinted(parent, name, ClothMesh("sheet" + name + seed, c, 20, 6, 0.008f), mat, tint, Vector3.zero);
            Tinted(parent, name + "Edge", HemTrim("sheet" + name + seed, c, 0.99f, 0.008f, 0.005f, 20), mat, tint * 0.7f, Vector3.zero);
        }

        private static void LinkChain(Transform parent, string name, Vector3[] path, float link, Color tint)
        {
            for (int i = 0; i < path.Length; i++)
            {
                var along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                var rot = Quaternion.LookRotation(along) * Quaternion.Euler(0f, 0f, i % 2 == 0 ? 0f : 90f) * Quaternion.Euler(0f, 90f, 0f);
                Tinted(parent, name, ItemKit.Torus(link * 0.5f, link * 0.15f, 10, 4), Mat.Steel, tint, path[i], rot.eulerAngles, new Vector3(1f, 1f, 1.5f));
            }
        }

        private static (Renderer eyeL, Renderer eyeR) GaolerBody(HumanoidRig rig, Color teamColor)
        {
            var iron = new Color(0.36f, 0.36f, 0.4f);
            var brass = new Color(0.55f, 0.45f, 0.28f);
            FrontSheet(rig.Hips, "ApronSkirt", new[] { new Vector2(0.235f, 0.08f), new Vector2(0.25f, -0.15f), new Vector2(0.27f, -0.4f), new Vector2(0.28f, -0.62f) }, 120f, 5, 0.014f, 0.02f, 41, Mat.Leather, GaolerHide);
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            var t = rig.Torso;
            Bodice(t, "Shirt", Mat.Cloth, GaolerShirt, 9, 0.01f, 43);
            FrontSheet(t, "Apron", new[] { new Vector2(0.21f, 0.56f), new Vector2(0.252f, 0.43f), new Vector2(0.246f, 0.22f), new Vector2(0.228f, 0.02f) }, 105f, 4, 0.006f, 0f, 45, Mat.Leather, GaolerHide);
            foreach (float s in BothSides)
            {
                var strap = BeastKit.Curve(7, OnBodice(s * 0.1f, 0.55f, 0.014f), new Vector3(s * 0.14f, 0.66f, 0.05f), new Vector3(s * 0.08f, 0.58f, -0.2f), new Vector3(-s * 0.1f, 0.3f, -0.21f));
                Tinted(t, "Strap", BeastKit.Sweep("gaolerStrap" + s, strap, BeastKit.Fill(7, 0.022f), BeastKit.Fill(7, 0.006f), 4), Mat.Leather, GaolerHide * 0.85f, Vector3.zero);
                Tinted(t, "Strap", BeastKit.Egg(new Vector3(0.01f, 0.01f, 0.006f), 6, 4), Mat.Gold, brass, strap[0] + new Vector3(0f, -0.02f, 0.004f));
            }
            for (int k = 0; k < 3; k++)
                Tinted(t, "ApronPatch", BeastKit.Rod(OnBodice(-0.08f + k * 0.07f, 0.22f + (k % 2) * 0.04f, 0.016f), OnBodice(-0.05f + k * 0.07f, 0.15f + (k % 2) * 0.04f, 0.016f), 0.006f, 0.004f, 4), Mat.Dark, new Color(0.14f, 0.06f, 0.05f), Vector3.zero);

            var chain = BeastKit.Curve(14, new Vector3(0.24f, 0.58f, 0.04f), new Vector3(0.1f, 0.5f, -0.25f), new Vector3(-0.18f, 0.12f, -0.24f), new Vector3(-0.24f, 0.06f, 0.05f));
            LinkChain(t, "ChainLink", chain, 0.045f, iron * 1.1f);

            var pauldron = MeshKit.Pivot(t, "Pauldron", new Vector3(-0.28f, 0.58f, 0f), new Vector3(0f, 0f, 22f));
            Tinted(pauldron, "Pauldron", BeastKit.Shell("gaolerPauldron", new Vector3(0.15f, 0.11f, 0.15f), -10f, 90f, -180f, 180f, 0.012f, 18, 6), Mat.Steel, iron, Vector3.zero);
            for (int k = 0; k < 2; k++)
                Tinted(pauldron, "Pauldron", BeastKit.Shell("gaolerLame" + k, new Vector3(0.155f + k * 0.008f, 0.06f, 0.155f + k * 0.008f), -10f, 40f, -150f, 150f, 0.01f, 16, 3), Mat.Steel, iron * (0.9f - k * 0.08f), new Vector3(0f, -0.04f - k * 0.04f, 0f));
            BeastKit.Studs(pauldron, "Pauldron", BeastKit.Latitude(new Vector3(0.15f, 0.11f, 0.15f), 0f, -160f, 160f, 9, 0.008f), 0.008f, Mat.Gold, brass);
            Tinted(pauldron, "Pauldron", BeastKit.Horn(0.08f, 0.02f, -10f, 0f, 2, 5, 4), Mat.Steel, iron * 0.8f, new Vector3(0f, 0.1f, 0f));

            Girdle(rig.Hips, "Belt", 0.04f, new Vector3(0.226f, 0f, 0.192f), 0.05f, Mat.Leather, GaolerHide * 0.75f);
            Tinted(rig.Hips, "Belt", ItemKit.Torus(0.032f, 0.008f, 14, 5), Mat.Steel, iron, new Vector3(0f, 0.04f, 0.2f), new Vector3(90f, 0f, 0f));
            BeastKit.Studs(rig.Hips, "Belt", BeastKit.Ellipse(new Vector3(0f, 0.04f, 0f), new Vector3(0.232f, 0f, 0f), new Vector3(0f, 0f, 0.198f), 12, 20f, 340f), 0.008f, Mat.Steel, iron * 1.2f);
            var cape = teamColor * 0.35f;
            cape.a = 1f;
            GothicKit.Cloak(t, cape, 1f, 0.16f, teamColor * 0.7f);

            rig.Head = MeshKit.Pivot(t, "Head", new Vector3(0f, 0.62f, 0.02f));
            var head = rig.Head;
            var helmTint = new Color(0.32f, 0.33f, 0.37f);
            Tinted(head, "Mask", BeastKit.Blob("gaolerHelm", new Vector3(0.14f, 0.16f, 0.15f), 18, 12, p =>
            {
                float flat = Mathf.Clamp01(p.z / 0.15f);
                p.x *= 1f + 0.12f * Mathf.Clamp01(-p.y / 0.16f);
                p.z = Mathf.Lerp(p.z, Mathf.Min(p.z, 0.13f), flat);
                return p;
            }), Mat.Steel, helmTint, new Vector3(0f, 0.14f, 0f));
            Tinted(head, "Brow", BeastKit.Sweep("gaolerBrow", BeastKit.Curve(7, new Vector3(-0.13f, 0.19f, 0.07f), new Vector3(0f, 0.2f, 0.16f), new Vector3(0.13f, 0.19f, 0.07f)), BeastKit.Fill(7, 0.018f), BeastKit.Fill(7, 0.014f), 5, Vector3.up), Mat.Steel, helmTint * 1.15f, Vector3.zero);
            var eyeL = Lit(head, "EyeL", BeastKit.Blob("gaolerSlit", new Vector3(0.026f, 0.005f, 0.006f), 8, 4), GaolerIron * 0.7f, new Vector3(-0.05f, 0.16f, 0.138f));
            var eyeR = Lit(head, "EyeR", BeastKit.Blob("gaolerSlit", new Vector3(0.026f, 0.005f, 0.006f), 8, 4), GaolerIron * 0.7f, new Vector3(0.05f, 0.16f, 0.138f));
            Tinted(head, "Bar", BeastKit.Blob("gaolerGrilleBack", new Vector3(0.07f, 0.045f, 0.01f), 10, 5), Mat.Dark, new Color(0.03f, 0.03f, 0.03f), new Vector3(0f, 0.075f, 0.13f));
            for (int i = -2; i <= 2; i++)
                Tinted(head, "Bar", BeastKit.Rod(new Vector3(i * 0.026f, 0.115f, 0.14f), new Vector3(i * 0.024f, 0.035f, 0.128f), 0.0065f, 0.0065f, 5), Mat.Steel, helmTint * 1.2f, Vector3.zero);
            Tinted(head, "Bar", BeastKit.Rod(new Vector3(-0.07f, 0.08f, 0.136f), new Vector3(0.07f, 0.08f, 0.136f), 0.006f, 0.006f, 5), Mat.Steel, helmTint * 1.1f, Vector3.zero);
            BeastKit.Studs(head, "Rivet", BeastKit.Ellipse(new Vector3(0f, 0.24f, 0f), new Vector3(0.122f, 0f, 0f), new Vector3(0f, 0f, 0.125f), 10), 0.01f, Mat.Gold, brass);
            Tinted(head, "Crest", BeastKit.Sweep("gaolerCrest", BeastKit.Curve(9, new Vector3(0f, 0.2f, 0.15f), new Vector3(0f, 0.33f, 0.04f), new Vector3(0f, 0.3f, -0.12f), new Vector3(0f, 0.16f, -0.16f)), BeastKit.Fill(9, 0.008f), BeastKit.Taper(9, 0.02f, 0.012f), 4, Vector3.right), Mat.Steel, helmTint * 1.1f, Vector3.zero);
            Tinted(head, "Mask", BeastKit.Sweep("gaolerGorget", BeastKit.Ellipse(new Vector3(0f, 0.0f, 0f), new Vector3(0.12f, 0f, 0f), new Vector3(0f, 0f, 0.12f), 18), BeastKit.Fill(18, 0.02f), BeastKit.Fill(18, 0.035f), 5, Vector3.up, false, true), Mat.Steel, iron, Vector3.zero);
            return (eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>());
        }

        private static void GaolerBracers(HumanoidRig rig)
        {
            var iron = new Color(0.36f, 0.36f, 0.4f);
            foreach (var arm in new[] { rig.ArmR, rig.ArmL })
            {
                Tinted(arm, "Bracer", BeastKit.Sweep("gaolerBracer", new[] { new Vector3(0f, -0.44f, 0f), new Vector3(0f, -0.52f, 0f), new Vector3(0f, -0.6f, 0f) }, new[] { 0.09f, 0.084f, 0.078f }, new[] { 0.086f, 0.08f, 0.074f }, 10), Mat.Steel, iron, Vector3.zero);
                foreach (float y in new[] { -0.45f, -0.59f })
                    Tinted(arm, "Bracer", BeastKit.Sweep("gaolerBracerRim" + y, BeastKit.Ellipse(new Vector3(0f, y, 0f), new Vector3(0.092f, 0f, 0f), new Vector3(0f, 0f, 0.088f), 14), BeastKit.Fill(14, 0.008f), BeastKit.Fill(14, 0.008f), 4, null, false, true), Mat.Steel, iron * 1.2f, Vector3.zero);
            }
        }

        private static (Renderer eyeL, Renderer eyeR) FlagellantBody(HumanoidRig rig, Color teamColor, Color sack)
        {
            var rope = new Color(0.5f, 0.4f, 0.26f);
            var blood = new Color(0.55f, 0.08f, 0.06f);
            var c = new Cloth
            {
                Profile = new[] { new Vector2(0.21f, 0.06f), new Vector2(0.225f, -0.08f), new Vector2(0.25f, -0.32f), new Vector2(0.29f, -0.6f), new Vector2(0.3f, -0.68f) },
                Centre = 0f, Arc = 360f, Folds = 10, FoldDepth = 0.024f, Tear = 0.12f, Seed = 51, DepthZ = 0.86f, Widen = 0.03f,
            };
            Tinted(rig.Hips, "Sackcloth", ClothMesh("flagSackcloth", c, 36, 7, 0.007f), Mat.Cloth, sack, Vector3.zero);
            Girdle(rig.Hips, "Rope", 0.03f, new Vector3(0.226f, 0f, 0.19f), 0.024f, Mat.Wood, rope);
            var end = BeastKit.Curve(7, new Vector3(0.1f, 0.02f, 0.19f), new Vector3(0.13f, -0.14f, 0.22f), new Vector3(0.11f, -0.34f, 0.23f));
            Tinted(rig.Hips, "RopeEnd", BeastKit.Sweep("flagRopeEnd", end, BeastKit.Fill(7, 0.012f), BeastKit.Fill(7, 0.012f), 5), Mat.Wood, rope, Vector3.zero);
            Tinted(rig.Hips, "RopeKnot", BeastKit.Blob("flagKnot", new Vector3(0.03f, 0.026f, 0.024f), 8, 6), Mat.Wood, rope * 0.9f, new Vector3(0.1f, 0.02f, 0.2f));
            foreach (int k in new[] { 3, 6 }) Tinted(rig.Hips, "RopeKnot", BeastKit.Egg(new Vector3(0.016f, 0.02f, 0.016f), 6, 4), Mat.Wood, rope * 0.85f, end[k]);

            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            var t = rig.Torso;
            var skin = PaleSkin;
            Tinted(t, "Chest", Muscle("flagChest", new Vector3(0f, 0.02f, -0.01f), new Vector3(0f, 0.6f, 0.01f), new[] { 0.2f, 0.21f, 0.235f, 0.255f, 0.24f, 0.12f }, 0.76f, 0.02f), Mat.Marble, skin, Vector3.zero);
            foreach (float s in BothSides)
            {
                Tinted(t, "Chest", BeastKit.Blob("flagPec", new Vector3(0.105f, 0.068f, 0.034f), 10, 7, p => { if (p.y > 0f) p.z *= 1f - 0.6f * p.y / 0.068f; return p; }), Mat.Marble, skin * 0.97f, new Vector3(s * 0.098f, 0.455f, 0.162f), new Vector3(0f, s * 16f, s * -10f));
                for (int k = 0; k < 3; k++)
                    Tinted(t, "Chest", BeastKit.Egg(new Vector3(0.036f, 0.027f, 0.01f), 8, 5), Mat.Marble, skin * 0.97f, new Vector3(s * 0.044f, 0.31f - k * 0.07f, 0.166f - k * 0.004f));
                Tinted(t, "Chest", Muscle("flagTrap" + s, new Vector3(s * 0.04f, 0.6f, -0.03f), new Vector3(s * 0.22f, 0.54f, -0.02f), new[] { 0.06f, 0.05f, 0.035f }, 0.6f, 0f), Mat.Marble, skin * 0.96f, Vector3.zero);
            }
            for (int i = 0; i < 7; i++)
            {
                float y = 0.15f + i * 0.06f;
                float tilt = (i % 2 == 0 ? 1f : -1f) * (0.04f + 0.02f * Hash01(i));
                var welt = new Vector3[7];
                for (int q = 0; q < welt.Length; q++)
                {
                    float a = Mathf.Lerp(130f, 230f, q / 6f) * Mathf.Deg2Rad;
                    float r = 0.245f;
                    welt[q] = new Vector3(Mathf.Sin(a) * r, y + tilt * (q - 3f) / 3f, Mathf.Cos(a) * r * 0.76f - 0.004f);
                }
                Tinted(t, "Welt" + i, BeastKit.Sweep("flagWelt" + i, welt, BeastKit.Taper(7, 0.006f, 0.004f), BeastKit.Taper(7, 0.006f, 0.004f), 4), Mat.Cloth, blood * (0.85f + 0.15f * Hash01(i + 3)), Vector3.zero);
            }
            foreach (float s in BothSides)
            {
                var path = BeastKit.Curve(10, new Vector3(s * 0.2f, 0.58f, 0.02f), new Vector3(s * 0.05f, 0.45f, 0.21f), new Vector3(-s * 0.12f, 0.18f, 0.21f), new Vector3(-s * 0.2f, 0.05f, 0.05f));
                LinkChain(t, "Chain", path, 0.04f, new Color(0.42f, 0.4f, 0.4f));
            }
            Tinted(t, "Collar", BeastKit.Sweep("flagCollar", BeastKit.Ellipse(new Vector3(0f, 0.6f, 0.01f), new Vector3(0.11f, 0f, 0f), new Vector3(0f, 0f, 0.105f), 18), BeastKit.Fill(18, 0.012f), BeastKit.Fill(18, 0.032f), 5, Vector3.up, false, true), Mat.Steel, new Color(0.4f, 0.4f, 0.42f), Vector3.zero);
            BeastKit.Studs(t, "Collar", BeastKit.Ellipse(new Vector3(0f, 0.6f, 0.01f), new Vector3(0.122f, 0f, 0f), new Vector3(0f, 0f, 0.117f), 8), 0.009f, Mat.Steel, new Color(0.5f, 0.5f, 0.52f));
            var plaque = MeshKit.Pivot(t, "Penance", new Vector3(0f, 0.36f, 0.215f), new Vector3(-6f, 0f, 0f));
            Tinted(plaque, "Penance", BeastKit.Extrude("flagPlaque", new[] { new Vector2(-0.07f, 0.1f), new Vector2(0.07f, 0.1f), new Vector2(0.075f, -0.1f), new Vector2(0f, -0.14f), new Vector2(-0.075f, -0.1f) }, 0.01f, 0.003f), Mat.Wood, new Color(0.38f, 0.28f, 0.2f), Vector3.zero);
            Tinted(plaque, "Penance", BeastKit.Extrude("flagPlaqueCloth", new[] { new Vector2(-0.058f, 0.085f), new Vector2(0.058f, 0.085f), new Vector2(0.062f, -0.09f), new Vector2(0f, -0.122f), new Vector2(-0.062f, -0.09f) }, 0.004f, 0.001f), Mat.Cloth, teamColor, new Vector3(0f, 0f, 0.006f));
            Tinted(plaque, "PenanceMark", BeastKit.Block(new Vector3(0.016f, 0.12f, 0.006f), 0.002f), Mat.Gold, new Color(0.75f, 0.58f, 0.3f), new Vector3(0f, -0.01f, 0.01f));
            Tinted(plaque, "PenanceMarkH", BeastKit.Block(new Vector3(0.07f, 0.016f, 0.006f), 0.002f), Mat.Gold, new Color(0.75f, 0.58f, 0.3f), new Vector3(0f, 0.03f, 0.01f));
            foreach (float s in BothSides)
                Tinted(plaque, "Penance", BeastKit.Sweep("flagPlaqueCord" + s, BeastKit.Curve(5, new Vector3(s * 0.06f, 0.1f, 0f), new Vector3(s * 0.08f, 0.2f, -0.06f), new Vector3(s * 0.08f, 0.25f, -0.18f)), BeastKit.Fill(5, 0.005f), BeastKit.Fill(5, 0.005f), 4), Mat.Wood, rope, Vector3.zero);
            var cape = sack * 0.7f;
            cape.a = 1f;
            GothicKit.Cloak(t, cape, 0.95f, 0.14f, teamColor * 0.6f, tattered: true);

            rig.Head = MeshKit.Pivot(t, "Head", new Vector3(0f, 0.62f, 0.03f));
            var head = rig.Head;
            Tinted(head, "Scalp", BeastKit.Blob("flagScalp", new Vector3(0.115f, 0.135f, 0.125f), 16, 12, p =>
            {
                if (p.z > 0.03f && p.y < 0.02f) p.x *= 0.88f;
                if (p.y < -0.06f) p.z += 0.015f;
                return p;
            }), Mat.Marble, skin * 0.95f, new Vector3(0f, 0.14f, 0.01f));
            Tinted(head, "Brow", BeastKit.Sweep("flagBrow", BeastKit.Curve(7, new Vector3(-0.08f, 0.168f, 0.095f), new Vector3(0f, 0.18f, 0.135f), new Vector3(0.08f, 0.168f, 0.095f)), BeastKit.Fill(7, 0.016f), BeastKit.Fill(7, 0.012f), 5, Vector3.up), Mat.Marble, skin * 0.9f, Vector3.zero);
            Tinted(head, "Shadow", BeastKit.Blob("flagSockets", new Vector3(0.075f, 0.022f, 0.02f), 12, 5), Mat.Dark, new Color(0.04f, 0.03f, 0.03f), new Vector3(0f, 0.142f, 0.115f));
            Tinted(head, "Nose", BeastKit.Blob("flagNose", new Vector3(0.016f, 0.03f, 0.022f), 8, 6, p => { if (p.y < 0f) p.x *= 1.3f; return p; }), Mat.Marble, skin * 0.97f, new Vector3(0f, 0.115f, 0.135f), new Vector3(-14f, 0f, 0f));
            var eyeL = Lit(head, "EyeL", BeastKit.Egg(new Vector3(0.012f, 0.008f, 0.006f), 6, 4), new Color(1f, 0.35f, 0.2f) * 0.7f, new Vector3(-0.036f, 0.142f, 0.128f));
            var eyeR = Lit(head, "EyeR", BeastKit.Egg(new Vector3(0.012f, 0.008f, 0.006f), 6, 4), new Color(1f, 0.35f, 0.2f) * 0.7f, new Vector3(0.036f, 0.142f, 0.128f));
            Tinted(head, "Stubble", BeastKit.Blob("flagStubble", new Vector3(0.118f, 0.138f, 0.128f), 16, 12, p =>
            {
                if (p.z > 0.03f && p.y < 0.02f) p.x *= 0.88f;
                if (p.y < -0.06f) p.z += 0.015f;
                float tuck = Mathf.Max(Mathf.Clamp01((p.y + 0.045f) / 0.012f), Mathf.Clamp01(-p.z / 0.03f));
                return p * Mathf.Lerp(1f, 0.9f, tuck);
            }), Mat.Cloth, skin * 0.62f, new Vector3(0f, 0.14f, 0.01f));
            Tinted(head, "Mouth", BeastKit.Sweep("flagLip", BeastKit.Curve(5, new Vector3(-0.024f, 0.08f, 0.121f), new Vector3(0f, 0.077f, 0.13f), new Vector3(0.024f, 0.08f, 0.121f)), new[] { 0.003f, 0.005f, 0.006f, 0.005f, 0.003f }, BeastKit.Fill(5, 0.004f), 4, Vector3.up), Mat.Marble, new Color(0.55f, 0.36f, 0.33f), Vector3.zero);
            Tinted(head, "Mouth", BeastKit.Blob("flagMouth", new Vector3(0.02f, 0.0035f, 0.006f), 8, 4), Mat.Dark, new Color(0.08f, 0.03f, 0.03f), new Vector3(0f, 0.084f, 0.126f));
            var crown = MeshKit.Pivot(head, "Crown", new Vector3(0f, 0.2f, 0f), new Vector3(-6f, 0f, 4f));
            var vine = new Vector3[25];
            for (int i = 0; i < vine.Length; i++)
            {
                float a = i / 24f * Mathf.PI * 2f;
                vine[i] = new Vector3(Mathf.Sin(a) * 0.132f, 0.012f * Mathf.Sin(a * 5f), Mathf.Cos(a) * 0.132f);
            }
            Tinted(crown, "Crown", BeastKit.Sweep("flagThornVine", vine, BeastKit.Fill(25, 0.008f), BeastKit.Fill(25, 0.008f), 4, null, false, true), Mat.Wood, new Color(0.28f, 0.2f, 0.14f), Vector3.zero);
            Tinted(crown, "Crown", BeastKit.Sweep("flagThornVine2", System.Array.ConvertAll(vine, v => new Vector3(v.x * 0.97f, -v.y + 0.01f, v.z * 0.97f)), BeastKit.Fill(25, 0.006f), BeastKit.Fill(25, 0.006f), 4, null, false, true), Mat.Wood, new Color(0.24f, 0.17f, 0.12f), Vector3.zero);
            for (int i = 0; i < 14; i++)
            {
                var at = vine[(i * 7) % 24];
                var outward = new Vector3(at.x, 0.4f * (Hash01(i) - 0.3f), at.z).normalized;
                Tinted(crown, "Thorn", BeastKit.Claw(0.04f + 0.02f * Hash01(i + 5), 0.006f, 20f, 0.8f, 4, 3), Mat.Wood, new Color(0.32f, 0.24f, 0.16f), at, Quaternion.FromToRotation(Vector3.up, outward).eulerAngles);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = (-30f + i * 30f) * Mathf.Deg2Rad;
                Tinted(head, "Welt", BeastKit.Sweep("flagBrowBlood" + i, BeastKit.Curve(4, new Vector3(Mathf.Sin(a) * 0.12f, 0.2f, Mathf.Cos(a) * 0.118f), new Vector3(Mathf.Sin(a) * 0.124f, 0.17f, Mathf.Cos(a) * 0.123f)), BeastKit.Taper(4, 0.004f, 0.002f), BeastKit.Taper(4, 0.002f, 0.0015f), 3), Mat.Cloth, blood, Vector3.zero);
            }
            return (eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>());
        }

        private static (Renderer lensL, Renderer lensR) PlagueDoctorBody(HumanoidRig rig, Color teamColor, Color coat)
        {
            var brass = new Color(0.62f, 0.48f, 0.26f);
            var leather = new Color(0.35f, 0.24f, 0.15f);
            var c = new Cloth
            {
                Profile = new[] { new Vector2(0.205f, 0.06f), new Vector2(0.22f, -0.1f), new Vector2(0.25f, -0.4f), new Vector2(0.3f, -0.72f), new Vector2(0.33f, -0.86f) },
                Centre = 180f, Arc = 326f, Folds = 11, FoldDepth = 0.028f, Tear = 0.02f, Seed = 61, DepthZ = 0.86f, Widen = 0.03f,
            };
            Tinted(rig.Hips, "CoatSkirt", ClothMesh("pdCoatSkirt", c, 40, 8, 0.008f), Mat.Cloth, coat, Vector3.zero);
            Tinted(rig.Hips, "CoatSkirtEdge", HemTrim("pdCoatSkirt", c, 0.985f, 0.01f, 0.006f, 40), Mat.Cloth, coat * 0.7f, Vector3.zero);
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            var t = rig.Torso;
            Bodice(t, "Coat", Mat.Cloth, coat, 7, 0.008f, 63);
            foreach (float s in BothSides)
            {
                var lapel = new[] { OnBodice(s * 0.02f, 0.56f, 0.01f), OnBodice(s * 0.1f, 0.5f, 0.012f), OnBodice(s * 0.07f, 0.32f, 0.008f), OnBodice(s * 0.03f, 0.18f, 0.006f) };
                Tinted(t, "Lapel", BeastKit.Sweep("pdLapel" + s, lapel, new[] { 0.02f, 0.04f, 0.022f, 0.008f }, BeastKit.Fill(4, 0.005f), 4, Vector3.forward), Mat.Leather, coat * 1.25f, Vector3.zero);
            }
            for (int i = 0; i < 5; i++)
                MeshKit.Part(t, "Button" + i, BeastKit.Egg(new Vector3(0.012f, 0.012f, 0.007f), 7, 4), Mat.Gold, OnBodice(0.045f, 0.1f + i * 0.08f, 0.008f));
            var band = BeastKit.Ellipse(new Vector3(0f, 0.33f, 0f), new Vector3(-0.245f, -0.22f, 0f), new Vector3(0f, 0f, 0.216f), 28);
            Tinted(t, "Bandolier", BeastKit.Sweep("pdBandolier", band, BeastKit.Fill(28, 0.007f), BeastKit.Fill(28, 0.03f), 4, Vector3.Cross(new Vector3(-0.245f, -0.22f, 0f), Vector3.forward).normalized, false, true), Mat.Leather, leather, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                var at = band[5 + i * 2] + new Vector3(0f, 0f, 0.018f);
                var holder = MeshKit.Pivot(t, "Vial" + i, at, new Vector3(0f, 0f, -42f));
                Tinted(holder, "VialLoop", BeastKit.Sweep("pdVialLoop", BeastKit.Ellipse(Vector3.zero, new Vector3(0.022f, 0f, 0f), new Vector3(0f, 0f, 0.02f), 10), BeastKit.Fill(10, 0.006f), BeastKit.Fill(10, 0.012f), 4, Vector3.up, false, true), Mat.Leather, leather * 0.8f, Vector3.zero);
                var fill = MeshKit.Part(holder, "VialFill", MeshKit.Lathe("pdVialFill", new[] { new Vector2(0.001f, -0.04f), new Vector2(0.012f, -0.037f), new Vector2(0.014f, -0.02f), new Vector2(0.014f, 0.004f), new Vector2(0.001f, 0.004f) }, 8, true), Mat.Glow, Vector3.zero);
                ArtLibrary.SetGlow(fill.GetComponent<Renderer>(), PlagueGreen * 0.9f);
                fill.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Tinted(holder, "VialGlass", MeshKit.Lathe("pdVialGlass", new[] { new Vector2(0.001f, -0.046f), new Vector2(0.015f, -0.043f), new Vector2(0.018f, -0.03f), new Vector2(0.018f, 0.008f), new Vector2(0.011f, 0.024f), new Vector2(0.008f, 0.03f), new Vector2(0.008f, 0.04f), new Vector2(0.0105f, 0.043f) }, 10, true), Mat.Smoke, new Color(0.75f, 0.9f, 0.78f, 0.3f), Vector3.zero);
                Tinted(holder, "VialCork", BeastKit.Rod(new Vector3(0f, 0.037f, 0f), new Vector3(0f, 0.054f, 0f), 0.0075f, 0.0088f, 7), Mat.Wood, new Color(0.56f, 0.42f, 0.27f), Vector3.zero);
            }
            Girdle(rig.Hips, "Belt", 0.04f, new Vector3(0.214f, 0f, 0.184f), 0.04f, Mat.Leather, leather * 0.85f);
            Buckle(rig.Hips, new Vector3(0f, 0.04f, 0.19f), brass);
            var satchel = MeshKit.Pivot(rig.Hips, "Satchel", new Vector3(-0.25f, -0.08f, 0.04f), new Vector3(0f, -70f, 6f));
            Tinted(satchel, "Satchel", BeastKit.Block(new Vector3(0.18f, 0.15f, 0.08f), 0.02f), Mat.Leather, leather, Vector3.zero);
            Tinted(satchel, "Satchel", BeastKit.Shell("pdSatchelFlap", new Vector3(0.092f, 0.09f, 0.045f), 0f, 90f, -90f, 90f, 0.005f, 10, 4, 0.7f), Mat.Leather, leather * 0.82f, new Vector3(0f, 0.07f, 0f));
            Buckle(satchel, new Vector3(0f, 0.03f, 0.046f), brass);
            Tinted(satchel, "Satchel", BeastKit.Sweep("pdSatchelStrap", BeastKit.Curve(5, new Vector3(-0.09f, 0.05f, 0f), new Vector3(0f, 0.2f, 0f), new Vector3(0.09f, 0.05f, 0f)), BeastKit.Fill(5, 0.004f), BeastKit.Fill(5, 0.016f), 4, Vector3.forward), Mat.Leather, leather * 0.9f, Vector3.zero);
            ShoulderCape(t, "Mantle", teamColor * 0.55f, 0.4f, 9, 65);
            var cape = teamColor * 0.3f;
            cape.a = 1f;
            GothicKit.Cloak(t, cape, 1.25f, 0.2f, teamColor * 0.7f);

            rig.Head = MeshKit.Pivot(t, "Head", new Vector3(0f, 0.62f, 0f));
            var head = rig.Head;
            DeepHood(head, "Coif", coat * 1.2f, new Vector3(0.15f, 0.165f, 0.16f), new Vector3(0f, 0.14f, -0.015f), 52f, 67, 0.02f);
            Tinted(head, "MaskFace", BeastKit.Blob("pdMaskFace", new Vector3(0.112f, 0.12f, 0.085f), 14, 10), Mat.Leather, new Color(0.75f, 0.68f, 0.55f), new Vector3(0f, 0.14f, 0.045f));
            var beak = new Vector3[9];
            for (int i = 0; i < beak.Length; i++)
            {
                float u = i / 8f;
                beak[i] = new Vector3(0f, 0.11f - u * 0.1f - u * u * 0.06f, 0.11f + u * 0.3f);
            }
            var bw = new float[9];
            var bh = new float[9];
            for (int i = 0; i < 9; i++) { float u = i / 8f; bw[i] = Mathf.Lerp(0.06f, 0.006f, Mathf.Pow(u, 0.8f)); bh[i] = Mathf.Lerp(0.055f, 0.006f, Mathf.Pow(u, 0.7f)); }
            Tinted(head, "Beak", BeastKit.Sweep("pdBeak", beak, bw, bh, 10, Vector3.up), Mat.Leather, new Color(0.72f, 0.64f, 0.5f), Vector3.zero);
            Tinted(head, "Beak", BeastKit.Sweep("pdBeakSeam", beak, System.Array.ConvertAll(bw, w => w * 0.12f + 0.002f), System.Array.ConvertAll(bh, h => h + 0.003f), 4, Vector3.up), Mat.Leather, new Color(0.5f, 0.42f, 0.32f), Vector3.zero);
            foreach (float s in BothSides)
                Tinted(head, "Beak", BeastKit.Egg(new Vector3(0.006f, 0.008f, 0.012f), 6, 4), Mat.Dark, new Color(0.05f, 0.04f, 0.03f), beak[2] + new Vector3(s * bw[2] * 0.8f, 0.012f, 0f));
            Tinted(head, "BeakStrap", BeastKit.Sweep("pdBeakStrap", BeastKit.Ellipse(beak[1], new Vector3(0.068f, 0f, 0f), new Vector3(0f, 0.062f, 0.012f), 14), BeastKit.Fill(14, 0.006f), BeastKit.Fill(14, 0.012f), 4, null, false, true), Mat.Leather, leather, Vector3.zero);
            Tinted(head, "BeakStrap", BeastKit.Sweep("pdHeadStrap", BeastKit.Ellipse(new Vector3(0f, 0.15f, -0.01f), new Vector3(0.155f, 0f, 0f), new Vector3(0f, 0f, 0.16f), 18, 70f, 290f), BeastKit.Fill(18, 0.005f), BeastKit.Fill(18, 0.016f), 4, Vector3.up), Mat.Leather, leather, Vector3.zero);
            Renderer Lens(float x)
            {
                var at = new Vector3(x, 0.17f, 0.12f);
                Tinted(head, "Rim", ItemKit.Torus(0.033f, 0.007f, 18, 5), Mat.Gold, brass, at, new Vector3(90f, 0f, 0f));
                Tinted(head, "Rim", BeastKit.Rod(at + Vector3.back * 0.02f, at, 0.034f, 0.033f, 12, false), Mat.Gold, brass * 0.85f, Vector3.zero);
                return Lit(head, x < 0f ? "LensL" : "LensR", BeastKit.Blob("pdLens", new Vector3(0.028f, 0.028f, 0.008f), 12, 5), PlagueGreen * 0.55f, at + Vector3.forward * 0.002f).GetComponent<Renderer>();
            }
            var lensL = Lens(-0.05f);
            var lensR = Lens(0.05f);
            Tinted(head, "Rim", BeastKit.Sweep("pdBridge", BeastKit.Curve(4, new Vector3(-0.02f, 0.172f, 0.13f), new Vector3(0f, 0.182f, 0.134f), new Vector3(0.02f, 0.172f, 0.13f)), BeastKit.Fill(4, 0.004f), BeastKit.Fill(4, 0.004f), 4), Mat.Gold, brass, Vector3.zero);

            var hat = MeshKit.Pivot(head, "Hat", new Vector3(0f, 0.25f, 0f), new Vector3(-4f, 0f, 0f));
            Tinted(hat, "Brim", BeastKit.Blob("pdBrim", new Vector3(0.3f, 0.012f, 0.29f), 28, 4, p =>
            {
                float a = Mathf.Atan2(p.x, p.z);
                p.y += 0.02f * Mathf.Cos(a * 2f) * (new Vector2(p.x, p.z).magnitude / 0.3f) + 0.01f * Mathf.Sin(a * 5f);
                return p;
            }), Mat.Leather, coat * 1.1f, Vector3.zero);
            Tinted(hat, "Crown", BeastKit.Sweep("pdHatCrown", new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.16f, -0.005f) }, new[] { 0.15f, 0.142f, 0.136f }, new[] { 0.146f, 0.138f, 0.13f }, 16, null, true), Mat.Leather, coat * 1.1f, Vector3.zero);
            Tinted(hat, "Band", BeastKit.Sweep("pdHatBand", BeastKit.Ellipse(new Vector3(0f, 0.025f, 0f), new Vector3(0.152f, 0f, 0f), new Vector3(0f, 0f, 0.148f), 20), BeastKit.Fill(20, 0.006f), BeastKit.Fill(20, 0.022f), 4, Vector3.up, false, true), Mat.Cloth, teamColor, Vector3.zero);
            Buckle(hat, new Vector3(0f, 0.025f, 0.152f), brass);
            return (lensL, lensR);
        }
    }
}
