using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static Mesh Bell(string key, Vector2[] profile, float thick, int around = 18) => BeastKit.Patch("bell" + key, around, 6, (u, v) =>
        {
            var pr = BeastKit.Sample(profile, v);
            float a = u * Mathf.PI * 2f;
            return new Vector3(Mathf.Sin(a) * pr.x, pr.y, Mathf.Cos(a) * pr.x);
        }, thick, new Vector3(0f, BeastKit.Sample(profile, 0.5f).y, 0f), true);

        private static Mesh Ring(string key, float radius, float thick, float depth, int count = 20) =>
            BeastKit.Sweep("ring" + key, BeastKit.Ellipse(Vector3.zero, new Vector3(radius, 0f, 0f), new Vector3(0f, 0f, radius), count), BeastKit.Fill(count, thick), BeastKit.Fill(count, depth), 5, Vector3.up, false, true);

        private static void CasterHorns(Transform head, Color bone)
        {
            if (head == null) return;
            foreach (float sx in BothSides)
            {
                var at = MeshKit.Pivot(head, "Horn", new Vector3(sx * 0.09f, 0.2f, -0.02f), new Vector3(-30f, 0f, -sx * 28f));
                Tinted(at, "HornSeg", BeastKit.Horn(0.55f, 0.048f, 95f, sx * 35f, 7, 8, 16), Mat.Bone, bone, Vector3.zero);
                Tinted(at, "HornSeg", BeastKit.Egg(new Vector3(0.05f, 0.02f, 0.05f), 8, 5), Mat.Bone, bone * 0.8f, Vector3.zero);
            }
        }

        private static void DressCardinal(HumanoidRig rig)
        {
            var hood = rig.Head.Find("Hood");
            if (hood != null) Object.DestroyImmediate(hood.gameObject);
            var ivory = new Color(0.88f, 0.84f, 0.74f);
            var gold = new Color(0.85f, 0.65f, 0.25f);
            Tinted(rig.Head, "MitreBand", Ring("mitreBand", 0.142f, 0.035f, 0.01f), Mat.Gold, gold, new Vector3(0f, 0.22f, 0.0f));
            var arch = new[] { new Vector2(-0.13f, 0f), new Vector2(0.13f, 0f), new Vector2(0.125f, 0.12f), new Vector2(0.09f, 0.22f), new Vector2(0.04f, 0.3f), new Vector2(0f, 0.34f), new Vector2(-0.04f, 0.3f), new Vector2(-0.09f, 0.22f), new Vector2(-0.125f, 0.12f) };
            for (int side = -1; side <= 1; side += 2)
            {
                var plate = MeshKit.Pivot(rig.Head, side > 0 ? "MitreFront" : "MitreBack", new Vector3(0f, 0.235f, 0.01f + side * 0.05f));
                plate.localRotation = Quaternion.Euler(-side * 7f, 0f, 0f);
                Tinted(plate, "Plate", BeastKit.Extrude("mitrePanel", arch, 0.016f, 0.005f), Mat.Cloth, ivory, Vector3.zero);
                var edge = new Vector3[arch.Length - 1];
                for (int i = 1; i < arch.Length; i++) edge[i - 1] = new Vector3(arch[(i + 1) % arch.Length].x * 0.97f, arch[(i + 1) % arch.Length].y * 0.98f, side * 0.009f);
                Tinted(plate, "Trim", BeastKit.Sweep("mitreTrim" + side, new[] { new Vector3(0.125f, 0.12f, side * 0.009f), new Vector3(0.09f, 0.22f, side * 0.009f), new Vector3(0.04f, 0.3f, side * 0.009f), new Vector3(0f, 0.335f, side * 0.009f), new Vector3(-0.04f, 0.3f, side * 0.009f), new Vector3(-0.09f, 0.22f, side * 0.009f), new Vector3(-0.125f, 0.12f, side * 0.009f) },
                    BeastKit.Fill(7, 0.007f), BeastKit.Fill(7, 0.004f), 5, Vector3.forward), Mat.Gold, gold, Vector3.zero);
                if (side > 0)
                {
                    Tinted(plate, "CrossV", BeastKit.Block(new Vector3(0.026f, 0.15f, 0.008f), 0.003f), Mat.Gold, gold, new Vector3(0f, 0.16f, 0.011f));
                    Tinted(plate, "CrossH", BeastKit.Block(new Vector3(0.1f, 0.026f, 0.008f), 0.003f), Mat.Gold, gold, new Vector3(0f, 0.19f, 0.011f));
                    Tinted(plate, "CrossV", BeastKit.Egg(new Vector3(0.014f, 0.014f, 0.008f), 7, 5), Mat.Glow, new Color(0.7f, 0.1f, 0.12f), new Vector3(0f, 0.19f, 0.018f));
                }
            }
            for (int side = -1; side <= 1; side += 2)
                Tinted(rig.Head, "Lappet", BeastKit.Patch("lappet" + side, 2, 7, (u, v) => new Vector3(side * 0.07f + (u - 0.5f) * 0.05f, 0.18f - v * 0.3f, -0.15f - 0.05f * v + 0.008f * Mathf.Sin(v * 6f)), 0.005f, new Vector3(0f, 0f, 0f)),
                    Mat.Cloth, new Color(0.5f, 0.06f, 0.08f), Vector3.zero);
            Tinted(rig.Torso, "PectoralV", BeastKit.Extrude("pectoral", new[]
            {
                new Vector2(-0.012f, -0.08f), new Vector2(0.012f, -0.08f), new Vector2(0.012f, 0.02f), new Vector2(0.045f, 0.02f), new Vector2(0.045f, 0.044f), new Vector2(0.012f, 0.044f),
                new Vector2(0.012f, 0.075f), new Vector2(-0.012f, 0.075f), new Vector2(-0.012f, 0.044f), new Vector2(-0.045f, 0.044f), new Vector2(-0.045f, 0.02f), new Vector2(-0.012f, 0.02f),
            }, 0.012f, 0.003f), Mat.Gold, gold, new Vector3(0f, 0.42f, 0.235f));
            ItemKit.Chain(rig.Torso, "PectoralH", new Vector3(-0.1f, 0.6f, 0.15f), new Vector3(0f, 0.5f, 0.23f), 0.016f, gold);
            ItemKit.Chain(rig.Torso, "PectoralH", new Vector3(0.1f, 0.6f, 0.15f), new Vector3(0f, 0.5f, 0.23f), 0.016f, gold);
            foreach (float s in BothSides)
                Tinted(rig.Torso, "CardinalStole", BeastKit.Patch("stole" + s, 2, 10, (u, v) => new Vector3(s * (0.06f + (u - 0.5f) * 0.06f + 0.03f * (1f - v)), 0.6f - v * 0.95f, 0.2f + 0.04f * v + 0.03f * Mathf.Sin(v * Mathf.PI) - 0.04f * (1f - v) * (1f - v)), 0.005f, new Vector3(0f, 0.2f, 0f)),
                    Mat.Cloth, gold, Vector3.zero);
            GothicKit.Cloak(rig.Torso, new Color(0.3f, 0.03f, 0.05f), 1.3f, 0.3f, gold, lean: true);
        }

        private static void DressNecromancer(HumanoidRig rig)
        {
            CasterHorns(rig.Head, new Color(0.78f, 0.72f, 0.6f));
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 24f;
                Tinted(rig.Torso, "MantleSpine", BeastKit.Horn(0.42f - Mathf.Abs(i - 2) * 0.07f, 0.024f, 25f, 0f, 4, 6, 6), Mat.Bone, new Color(0.82f, 0.77f, 0.66f),
                    new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.2f, 0.56f, -0.12f - Mathf.Cos(a * Mathf.Deg2Rad) * 0.04f), new Vector3(-28f, 0f, -a * 0.9f));
            }
            foreach (float s in BothSides)
                Tinted(rig.Torso, "MantleSpine", BeastKit.Egg(new Vector3(0.05f, 0.035f, 0.045f), 8, 5), Mat.Bone, new Color(0.82f, 0.77f, 0.66f), new Vector3(s * 0.25f, 0.6f, 0.02f));
        }

        private static void DressHexer(HumanoidRig rig)
        {
            var wood = new Color(0.82f, 0.78f, 0.68f);
            var hex = new Color(0.65f, 0.25f, 0.95f);
            var maskR = new Vector3(0.1f, 0.16f, 0.07f);
            Tinted(rig.Head, "HexMask", BeastKit.Shell("hexMask", maskR, -80f, 80f, -75f, 75f, 0.012f, 12, 12), Mat.Wood, wood, new Vector3(0f, 0.08f, 0.1f), new Vector3(-4f, 0f, 0f));
            foreach (var (x, y) in new[] { (-0.04f, 0.1f), (0.04f, 0.1f), (0f, 0.17f) })
            {
                Tinted(rig.Head, "HexMask", BeastKit.Egg(new Vector3(0.02f, 0.013f, 0.008f), 8, 5), Mat.Dark, new Color(0.04f, 0.03f, 0.03f), new Vector3(x, y, 0.166f));
                BeastKit.Lit(rig.Head, "HexEye", BeastKit.Egg(new Vector3(0.012f, 0.007f, 0.004f), 6, 4), hex * 1.5f, new Vector3(x, y, 0.17f));
            }
            for (int k = 0; k < 4; k++)
                Tinted(rig.Head, "HexMask", BeastKit.Sweep("hexCarve" + k, BeastKit.Curve(5, new Vector3(-0.05f + k * 0.033f, 0.02f, 0.16f), new Vector3(-0.04f + k * 0.027f, -0.03f, 0.155f), new Vector3(-0.03f + k * 0.02f, -0.06f, 0.14f)),
                    BeastKit.Fill(5, 0.0035f), BeastKit.Fill(5, 0.0035f), 4), Mat.Dark, new Color(0.25f, 0.18f, 0.12f), Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = (i - 2.5f) * 22f;
                var twig = MeshKit.Pivot(rig.Head, "Twig", new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.1f, 0.2f, -0.02f), new Vector3(-10f, 0f, -a));
                var stick = BeastKit.Curve(6, Vector3.zero, new Vector3(0.015f * (i % 2 == 0 ? 1f : -1f), 0.12f, -0.01f), new Vector3(-0.01f, 0.3f, 0.01f));
                Tinted(twig, "Stick", BeastKit.Sweep("hexTwig" + i, stick, BeastKit.Taper(6, 0.011f, 0.003f), BeastKit.Taper(6, 0.011f, 0.003f), 5), Mat.Dark, new Color(0.18f, 0.13f, 0.09f), Vector3.zero);
                Tinted(twig, "Fork", BeastKit.Horn(0.11f, 0.006f, i % 2 == 0 ? 30f : -30f, 0f, 0, 4, 4), Mat.Dark, new Color(0.18f, 0.13f, 0.09f), stick[3], new Vector3(0f, 0f, i % 2 == 0 ? 35f : -35f));
            }
        }

        private static void DressOrbweaver(HumanoidRig rig)
        {
            var amber = new Color(1f, 0.62f, 0.2f);
            BeastKit.Lit(rig.ArmL, "OrbInHand", BeastKit.Ball(0.085f, 12, 9), amber * 1.3f, new Vector3(0f, -0.72f, 0.12f));
            BeastKit.Lit(rig.ArmL, "OrbRing", ItemKit.Torus(0.15f, 0.007f, 24, 5), amber, new Vector3(0f, -0.72f, 0.12f), new Vector3(70f, 0f, 0f));
            var arm = MeshKit.Pivot(rig.Torso, "Armillary", new Vector3(0f, 0.72f, -0.22f), Vector3.zero);
            foreach (var (rot, r) in new[] { (new Vector3(90f, 0f, 0f), 0.42f), (new Vector3(90f, 0f, 35f), 0.36f), (new Vector3(90f, 0f, -35f), 0.36f) })
            {
                Tinted(arm, "ArmRing", Ring("armillary" + r, r, 0.009f, 0.016f, 28), Mat.Gold, new Color(0.75f, 0.58f, 0.3f), Vector3.zero, rot);
                for (int k = 0; k < 8; k++)
                {
                    float t = k / 8f * Mathf.PI * 2f;
                    Tinted(arm, "ArmRing", BeastKit.Block(new Vector3(0.006f, 0.03f, 0.012f), 0.002f), Mat.Gold, new Color(0.6f, 0.45f, 0.22f), Quaternion.Euler(rot) * new Vector3(Mathf.Sin(t) * r, 0f, Mathf.Cos(t) * r), rot + new Vector3(0f, k * 45f, 0f));
                }
            }
            for (int i = 0; i < 5; i++)
            {
                float a = (90f + i * 72f) * Mathf.Deg2Rad;
                BeastKit.Lit(arm, "ArmOrb", BeastKit.Ball(0.045f, 10, 7), amber * 1.2f, new Vector3(Mathf.Cos(a) * 0.42f, Mathf.Sin(a) * 0.42f, 0f));
            }
            Tinted(arm, "ArmRing", BeastKit.Egg(new Vector3(0.03f, 0.03f, 0.03f), 8, 6), Mat.Gold, new Color(0.75f, 0.58f, 0.3f), Vector3.zero);
        }

        private static void DressChoir(HumanoidRig rig)
        {
            var gold = new Color(0.8f, 0.62f, 0.3f);
            var censer = MeshKit.Pivot(rig.ArmL, "Censer", new Vector3(0f, -0.66f, 0.08f));
            ItemKit.Chain(censer, "Chain", Vector3.zero, new Vector3(0f, -0.3f, 0f), 0.018f, new Color(0.5f, 0.45f, 0.4f));
            Tinted(censer, "Pot", BeastKit.Blob("censerPot2", new Vector3(0.075f, 0.07f, 0.075f), 14, 9, p =>
            {
                if (p.y > 0f) { p.x *= 1f - 0.4f * p.y / 0.07f; p.z *= 1f - 0.4f * p.y / 0.07f; p.y *= 1.3f; }
                float lobe = 1f + 0.06f * Mathf.Cos(Mathf.Atan2(p.x, p.z) * 6f);
                return new Vector3(p.x * lobe, p.y, p.z * lobe);
            }), Mat.Gold, gold, new Vector3(0f, -0.38f, 0f));
            Tinted(censer, "Pot", Ring("censerLip", 0.072f, 0.006f, 0.008f), Mat.Gold, gold * 0.8f, new Vector3(0f, -0.38f, 0f));
            Tinted(censer, "Pot", BeastKit.Horn(0.04f, 0.012f, 0f, 0f, 0, 6, 2), Mat.Gold, gold, new Vector3(0f, -0.29f, 0f));
            Tinted(censer, "Pot", BeastKit.Sweep("censerFoot", new[] { new Vector3(0f, -0.445f, 0f), new Vector3(0f, -0.465f, 0f) }, new[] { 0.02f, 0.035f }, new[] { 0.02f, 0.035f }, 10), Mat.Gold, gold * 0.85f, Vector3.zero);
            for (int k = 0; k < 6; k++)
            {
                float a = k * 60f * Mathf.Deg2Rad;
                Tinted(censer, "Coal", BeastKit.Egg(new Vector3(0.008f, 0.014f, 0.004f), 5, 3), Mat.Dark, new Color(0.05f, 0.04f, 0.03f), new Vector3(Mathf.Sin(a) * 0.058f, -0.35f, Mathf.Cos(a) * 0.058f), new Vector3(0f, k * 60f, 0f));
            }
            BeastKit.Lit(censer, "Coal", BeastKit.Ball(0.04f, 8, 6), new Color(1f, 0.6f, 0.25f) * 1.4f, new Vector3(0f, -0.36f, 0f));

            Tinted(rig.Torso, "ChoirCollar", BeastKit.Patch("choirRuff", 48, 3, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = Mathf.Lerp(0.15f, 0.27f, v) + 0.018f * Mathf.Sin(a * 22f) * v;
                return new Vector3(Mathf.Sin(a) * r, 0.04f * v + 0.012f * Mathf.Cos(a * 22f) * v, Mathf.Cos(a) * r * 0.92f);
            }, 0.005f, new Vector3(0f, -0.2f, 0f), true), Mat.Cloth, new Color(0.92f, 0.9f, 0.84f), new Vector3(0f, 0.56f, 0f));

            var nimbus = MeshKit.Pivot(rig.Head, "Nimbus", new Vector3(0f, 0.14f, -0.16f));
            Tinted(nimbus, "Ring", Ring("nimbus", 0.225f, 0.012f, 0.008f, 28), Mat.Gold, gold, Vector3.zero, new Vector3(90f, 0f, 0f));
            Tinted(nimbus, "Ring", Ring("nimbusIn", 0.17f, 0.005f, 0.005f, 24), Mat.Gold, gold * 0.85f, Vector3.zero, new Vector3(90f, 0f, 0f));
            var ray = BeastKit.Extrude("nimbusRay", new[] { new Vector2(-0.012f, 0f), new Vector2(0.012f, 0f), new Vector2(0f, 0.1f) }, 0.006f, 0.0015f);
            for (int i = 0; i < 12; i++)
                Tinted(nimbus, "Ray", ray, Mat.Gold, gold * (i % 2 == 0 ? 1f : 0.85f), Quaternion.Euler(0f, 0f, i * 30f) * Vector3.up * 0.235f, new Vector3(0f, 0f, i * 30f), i % 2 == 0 ? Vector3.one : new Vector3(1f, 0.6f, 1f));
        }

        private static void DressRime(HumanoidRig rig)
        {
            var ice = new Color(0.7f, 0.9f, 1f);
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 22f;
                BeastKit.Lit(rig.Head, "IceShard", BeastKit.Horn(0.13f + 0.05f * (3 - Mathf.Abs(i - 3)), 0.024f, 6f, 0f, 0, 4, 3), ice * 0.9f,
                    Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.22f, 0.11f), new Vector3(-12f, a, 0f));
            }
            for (int sx = -1; sx <= 1; sx += 2)
                Tinted(rig.Torso, "Rime", BeastKit.Blob("rimeCrust" + sx, new Vector3(0.12f, 0.045f, 0.1f), 10, 6, p => p * (1f + 0.15f * Mathf.Sin(p.x * 90f + p.z * 70f))), Mat.Cloth, new Color(0.88f, 0.95f, 1f), new Vector3(sx * 0.22f, 0.56f, 0f));
            for (int sx = -1; sx <= 1; sx += 2)
                for (int k = 0; k < 3; k++)
                    BeastKit.Lit(rig.Torso, "ShoulderIce", BeastKit.Horn(0.38f * (1f - k * 0.2f), 0.045f * (1f - k * 0.2f), 8f, 0f, 0, 4, 4), ice * 0.75f,
                        new Vector3(sx * (0.17f + k * 0.05f), 0.56f, -0.04f - k * 0.04f), new Vector3(-10f - k * 8f, 45f, -sx * (18f + k * 16f)));
        }

        private static void DressInk(HumanoidRig rig)
        {
            var mouth = MeshKit.Pivot(rig.Head, "LampreyMouth", new Vector3(0f, 0.02f, 0.15f));
            Tinted(mouth, "Lip", ItemKit.Torus(0.13f, 0.04f, 20, 8), Mat.Leather, new Color(0.62f, 0.32f, 0.36f), Vector3.zero, new Vector3(90f, 0f, 0f));
            Tinted(mouth, "Maw", BeastKit.Shell("lampreyMaw", new Vector3(0.11f, 0.11f, 0.09f), -90f, 90f, 100f, 260f, 0.006f, 12, 10), Mat.Dark, new Color(0.05f, 0.01f, 0.04f), new Vector3(0f, 0f, 0.02f));
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 12; i++)
                {
                    float a = (i * 30f + ring * 15f) * Mathf.Deg2Rad, r = 0.105f - ring * 0.035f;
                    var at = new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0.03f - ring * 0.03f);
                    Tinted(mouth, "Tooth", BeastKit.Claw(0.05f - ring * 0.012f, 0.007f, 25f, 0.8f, 4, 3), Mat.Bone, new Color(0.88f, 0.84f, 0.72f), at, Quaternion.LookRotation(Vector3.forward, -at.normalized).eulerAngles + new Vector3(0f, 0f, 0f));
                }
            var weed = new Color(0.08f, 0.16f, 0.1f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 20f;
                Tinted(rig.Torso, "Weed", KelpStrand("inkWeed" + i, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.42f, 0.22f), 0.5f, 0.05f, 0.04f, i), Mat.Cloth, weed, Vector3.zero);
            }
        }

        private static void DressHag(HumanoidRig rig)
        {
            var hair = new Color(0.62f, 0.62f, 0.58f);
            for (int i = 0; i < 9; i++)
            {
                float x = (i - 4) * 0.035f;
                var root = new Vector3(x, 0.2f, -0.09f - Mathf.Abs(x) * 0.2f);
                var strand = BeastKit.Curve(7, root, root + new Vector3(x * 0.6f, -0.2f, -0.08f), root + new Vector3(x * 0.9f + 0.02f * Mathf.Sin(i), -0.5f, -0.06f), root + new Vector3(x * 1.1f, -0.85f, -0.02f));
                Tinted(rig.Head, "Hair", BeastKit.Sweep("hagHair" + i, strand, BeastKit.Taper(7, 0.018f, 0.004f), BeastKit.Taper(7, 0.008f, 0.002f), 4, Vector3.forward), Mat.Cloth, hair * (0.85f + 0.05f * (i % 3)), Vector3.zero);
            }
            Tinted(rig.Torso, "Shawl", BeastKit.Drape("hagShawl", new[] { new Vector2(0.14f, 0.63f), new Vector2(0.26f, 0.55f), new Vector2(0.33f, 0.42f), new Vector2(0.34f, 0.28f) }, 180f, 300f, 7, 0.016f, 0.08f, 6, 0.9f, 0.006f, 28, 5),
                Mat.Cloth, new Color(0.3f, 0.36f, 0.2f), Vector3.zero);
            var charm = MeshKit.Pivot(rig.ArmL, "Charm", new Vector3(0f, -0.72f, 0.05f));
            Tinted(charm, "Cord", BeastKit.Rod(Vector3.zero, new Vector3(0f, -0.2f, 0f), 0.004f, 0.004f, 4, false), Mat.Leather, new Color(0.3f, 0.2f, 0.12f), Vector3.zero);
            for (int k = 0; k < 3; k++)
            {
                var kb = BeastKit.Blob("knucklebone", new Vector3(0.025f, 0.013f, 0.013f), 8, 5, p => { p.y *= 1f + 0.5f * Mathf.Abs(p.x) / 0.025f; return p; });
                Tinted(charm, "Knucklebone", kb, Mat.Bone, BoneShade, new Vector3(0f, -0.2f - k * 0.04f, 0f), new Vector3(0f, k * 50f, 20f));
            }

            var hat = MeshKit.Pivot(rig.Head, "HagHat", new Vector3(0f, 0.22f, -0.01f), new Vector3(-8f, 0f, 6f));
            hat.localScale = Vector3.one * 1.7f;
            var felt = new Color(0.14f, 0.16f, 0.1f);
            Tinted(hat, "Brim", BeastKit.Patch("hagBrim2", 28, 3, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = Mathf.Lerp(0.13f, 0.36f, v) * (1f + 0.05f * Mathf.Sin(a * 3f + 1f) * v);
                return new Vector3(Mathf.Sin(a) * r, -0.05f * v * v + 0.025f * Mathf.Sin(a * 2f + 0.5f) * v * v, Mathf.Cos(a) * r);
            }, 0.005f, new Vector3(0f, 0.2f, 0f), true), Mat.Cloth, felt, Vector3.zero);
            var crown = BeastKit.Curve(10, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.16f, -0.01f), new Vector3(-0.03f, 0.28f, -0.05f), new Vector3(0.06f, 0.36f, -0.12f), new Vector3(0.1f, 0.3f, -0.16f));
            var cr = new float[10];
            for (int i = 0; i < 10; i++) cr[i] = Mathf.Lerp(0.135f, 0.006f, Mathf.Pow(i / 9f, 0.8f)) * (1f + 0.04f * Mathf.Sin(i * 2.3f));
            Tinted(hat, "Crown", BeastKit.Sweep("hagCrown2", crown, cr, cr, 12), Mat.Cloth, felt * 1.15f, Vector3.zero);
            Tinted(hat, "HatBand", Ring("hagBand", 0.132f, 0.004f, 0.022f), Mat.Leather, new Color(0.25f, 0.18f, 0.1f), new Vector3(0f, 0.02f, 0f));
            Tinted(hat, "HatBand", BeastKit.Block(new Vector3(0.04f, 0.035f, 0.008f), 0.003f), Mat.Steel, new Color(0.5f, 0.48f, 0.4f), new Vector3(0f, 0.02f, 0.134f));
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(14f, 0f, 3f),
                Head = new Vector3(-9f, 0f, -2f),
                ArmR = new Vector3(-10f, 0f, 4f),
                ArmL = new Vector3(-12f, 0f, -4f),
                LegR = new Vector3(-3f, 0f, 0f),
                LegL = new Vector3(3f, 0f, 0f),
            };
        }

        private static void DressBellringer(HumanoidRig rig)
        {
            var wood = new Color(0.34f, 0.24f, 0.16f);
            Tinted(rig.Torso, "Yoke", BeastKit.Sweep("ringerYoke", BeastKit.Curve(9, new Vector3(-0.38f, 0.56f, -0.06f), new Vector3(-0.15f, 0.68f, -0.12f), new Vector3(0.15f, 0.68f, -0.12f), new Vector3(0.38f, 0.56f, -0.06f)),
                BeastKit.Fill(9, 0.032f), BeastKit.Fill(9, 0.045f), 6, Vector3.up), Mat.Wood, wood, Vector3.zero);
            var bell = MeshKit.Pivot(rig.Torso, "BackBell", new Vector3(0f, 1.02f, -0.34f));
            bell.localScale = Vector3.one * 1.35f;
            Tinted(rig.Torso, "BellPost", Haft("bellPost", 0.62f, 1.06f, 0.026f, 0.022f, 0f), Mat.Wood, wood, new Vector3(0f, 0f, -0.3f));
            var big = new[] { new Vector2(0.03f, 0.02f), new Vector2(0.12f, -0.02f), new Vector2(0.17f, -0.14f), new Vector2(0.2f, -0.32f), new Vector2(0.26f, -0.44f), new Vector2(0.28f, -0.47f) };
            Tinted(bell, "Bell", Bell("ringer", big, 0.014f, 20), Mat.Gold, new Color(0.48f, 0.36f, 0.22f), Vector3.zero);
            Tinted(bell, "Bell", Ring("ringerLip", 0.272f, 0.012f, 0.014f, 24), Mat.Gold, new Color(0.42f, 0.31f, 0.18f), new Vector3(0f, -0.455f, 0f));
            Tinted(bell, "Bell", Ring("ringerWaist", 0.19f, 0.007f, 0.01f, 20), Mat.Gold, new Color(0.42f, 0.31f, 0.18f), new Vector3(0f, -0.27f, 0f));
            Tinted(bell, "Crack", BeastKit.Sweep("bellCrack", BeastKit.Curve(6, new Vector3(0.12f, -0.18f, 0.15f), new Vector3(0.14f, -0.3f, 0.165f), new Vector3(0.125f, -0.42f, 0.215f)), BeastKit.Fill(6, 0.005f), BeastKit.Fill(6, 0.005f), 4), Mat.Dark, new Color(0.05f, 0.04f, 0.03f), Vector3.zero);
            Tinted(bell, "BellStrap", ItemKit.Torus(0.035f, 0.01f, 12, 5), Mat.Leather, new Color(0.3f, 0.2f, 0.12f), new Vector3(0f, 0.05f, 0f), new Vector3(90f, 0f, 0f));
            Tinted(bell, "BellStrap", BeastKit.Egg(new Vector3(0.035f, 0.04f, 0.035f), 8, 5), Mat.Steel, new Color(0.3f, 0.29f, 0.3f), new Vector3(0f, -0.4f, 0f));

            var small = new[] { new Vector2(0.02f, 0f), new Vector2(0.055f, -0.025f), new Vector2(0.075f, -0.1f), new Vector2(0.11f, -0.18f), new Vector2(0.12f, -0.2f) };
            foreach (float sx in BothSides)
            {
                var side = MeshKit.Pivot(rig.Torso, "YokeBell", new Vector3(sx * 0.38f, 0.56f, -0.08f));
                Tinted(side, "Rope", BeastKit.Rod(Vector3.zero, new Vector3(0f, -0.1f, 0f), 0.006f, 0.006f, 4, false), Mat.Leather, new Color(0.46f, 0.36f, 0.22f), Vector3.zero);
                Tinted(side, "Cup", Bell("yoke", small, 0.008f, 14), Mat.Gold, new Color(0.66f, 0.5f, 0.28f), new Vector3(0f, -0.1f, 0f));
            }
        }

        private static void DressCantor(HumanoidRig rig)
        {
            var linen = new Color(0.78f, 0.74f, 0.64f);
            var iron = new Color(0.4f, 0.38f, 0.36f);
            var gag = BeastKit.Ellipse(new Vector3(0f, 0.04f, 0.0f), new Vector3(0.105f, 0f, 0f), new Vector3(0f, 0f, 0.12f), 16);
            Tinted(rig.Head, "Gag", BeastKit.Sweep("cantorGag", gag, BeastKit.Fill(16, 0.022f), BeastKit.Fill(16, 0.014f), 6, Vector3.up, false, true), Mat.Cloth, linen, Vector3.zero);
            Tinted(rig.Head, "GagKnot", BeastKit.Egg(new Vector3(0.028f, 0.024f, 0.02f), 7, 5), Mat.Cloth, linen * 0.85f, new Vector3(0f, 0.045f, -0.125f));
            foreach (float s in BothSides)
                Tinted(rig.Head, "GagKnot", KelpStrand("gagTail" + s, new Vector3(s * 0.012f, 0.04f, -0.13f), 0.12f, 0.022f, 0.01f, s > 0 ? 1 : 2), Mat.Cloth, linen * 0.8f, Vector3.zero);

            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var bar = new[] { dir * 0.155f + Vector3.up * -0.07f, dir * 0.168f + Vector3.up * 0.1f, dir * 0.15f + Vector3.up * 0.24f, dir * 0.06f + Vector3.up * 0.33f };
                Tinted(rig.Head, "CageBar", BeastKit.Sweep("cageBar" + i, bar, BeastKit.Fill(4, 0.008f), BeastKit.Fill(4, 0.008f), 5), Mat.Steel, iron, Vector3.zero);
            }
            Tinted(rig.Head, "CageHoop", Ring("cageHoopLow", 0.157f, 0.01f, 0.01f), Mat.Steel, iron * 0.9f, new Vector3(0f, -0.06f, 0f));
            Tinted(rig.Head, "CageHoop", Ring("cageHoopMid", 0.168f, 0.009f, 0.009f), Mat.Steel, iron * 0.9f, new Vector3(0f, 0.1f, 0f));
            Tinted(rig.Head, "CageRing", ItemKit.Torus(0.045f, 0.01f, 12, 5), Mat.Steel, iron, new Vector3(0f, 0.36f, 0f), new Vector3(90f, 0f, 0f));
            BeastKit.Studs(rig.Head, "CageHoop", BeastKit.Ellipse(new Vector3(0f, 0.1f, 0f), new Vector3(0.172f, 0f, 0f), new Vector3(0f, 0f, 0.172f), 8), 0.009f, Mat.Steel, iron * 1.2f);
            foreach (float sx in BothSides)
                Tinted(rig.Torso, "Stole", BeastKit.Patch("cantorStole" + sx, 2, 8, (u, v) => new Vector3(sx * (0.085f + (u - 0.5f) * 0.055f), 0.58f - v * 0.55f, 0.18f + 0.03f * v + 0.005f * Mathf.Sin(v * 8f)), 0.005f, new Vector3(0f, 0.3f, 0f)),
                    Mat.Cloth, new Color(0.62f, 0.62f, 0.72f), Vector3.zero);
            var bell = MeshKit.Pivot(rig.ArmL, "HandBell", new Vector3(0f, -0.7f, 0.06f));
            Tinted(bell, "BellGrip", Haft("cantorBellGrip", 0f, 0.13f, 0.014f, 0.012f, 0f), Mat.Wood, new Color(0.36f, 0.26f, 0.18f), Vector3.zero);
            Tinted(bell, "BellCup", Bell("cantor", new[] { new Vector2(0.018f, 0f), new Vector2(0.045f, -0.03f), new Vector2(0.06f, -0.1f), new Vector2(0.078f, -0.13f) }, 0.006f, 14), Mat.Gold, new Color(0.55f, 0.5f, 0.42f), Vector3.zero);
            Tinted(bell, "Muffle", BeastKit.Egg(new Vector3(0.032f, 0.028f, 0.032f), 7, 5), Mat.Cloth, linen, new Vector3(0f, -0.09f, 0f));
        }
    }
}
