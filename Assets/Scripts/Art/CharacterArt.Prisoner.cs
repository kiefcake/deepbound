using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color PrisonerSkin = new Color(0.64f, 0.54f, 0.46f);
        private static readonly Color PrisonerRag = new Color(0.36f, 0.31f, 0.24f);
        private static readonly Color PrisonerHair = new Color(0.17f, 0.13f, 0.1f);
        private static readonly Color ShackleIron = new Color(0.24f, 0.22f, 0.21f);

        public static HumanoidRig BuildPrisoner(Transform root)
        {
            var visual = MeshKit.Pivot(root, "PrisonerVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.92f, 0f));
            BuildBoneLegs(rig);
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            rig.Head = MeshKit.Pivot(rig.Torso, "Head", new Vector3(0f, 0.66f, 0f));
            rig.ArmR = BuildBoneArm(rig.Torso, "ArmR", 1f);
            rig.ArmL = BuildBoneArm(rig.Torso, "ArmL", -1f);
            FleshBody(rig, new FleshLook { Skin = PrisonerSkin, Girth = 0.8f, Limb = 0.84f, Reach = 1f });
            PrisonerRibs(rig.Torso);
            PrisonerHead(rig.Head);
            PrisonerRags(rig);
            PrisonerIrons(rig);
            rig.StrideLength = 1.2f;
            return rig;
        }

        private static void PrisonerRibs(Transform torso)
        {
            for (int k = 0; k < 4; k++)
                foreach (float side in BothSides)
                {
                    float y = 0.44f - k * 0.05f, w = 0.11f - k * 0.006f;
                    var rib = BeastKit.Curve(5, new Vector3(side * 0.025f, y + 0.008f, 0.118f), new Vector3(side * w * 0.65f, y, 0.114f), new Vector3(side * w, y - 0.028f, 0.06f));
                    Tinted(torso, "Rib", BeastKit.Sweep("prisonerRib" + k + side, rib, BeastKit.Fill(5, 0.007f), BeastKit.Fill(5, 0.005f), 4, Vector3.up), Mat.Bone, PrisonerSkin * 1.06f, Vector3.zero);
                }
        }

        private static void PrisonerHead(Transform head)
        {
            var skin = PrisonerSkin;
            Tinted(head, "Skull", BeastKit.Blob("prisonerSkull", new Vector3(0.086f, 0.11f, 0.102f), 14, 10, p =>
            {
                float low = Mathf.Clamp01(-p.y / 0.11f);
                p.x *= 1f - 0.2f * low * low;
                if (p.z > 0.02f)
                {
                    float cheek = Mathf.Exp(-Mathf.Pow((p.y + 0.03f) / 0.03f, 2f)) * Mathf.Clamp01((Mathf.Abs(p.x) - 0.03f) / 0.04f);
                    p.z -= 0.014f * cheek;
                    float brow = Mathf.Exp(-Mathf.Pow((p.y - 0.035f) / 0.014f, 2f));
                    p.z += 0.008f * brow;
                }
                return p;
            }), Mat.Bone, skin, new Vector3(0f, 0.125f, 0f));
            Tinted(head, "Jaw", BeastKit.Blob("prisonerJaw", new Vector3(0.06f, 0.036f, 0.062f), 10, 6, p =>
            {
                if (p.y < 0f) p.x *= 1f - 0.35f * -p.y / 0.036f;
                return p;
            }), Mat.Bone, skin * 0.95f, new Vector3(0f, 0.045f, 0.03f));
            Tinted(head, "Nose", BeastKit.Sweep("prisonerNose", BeastKit.Curve(4, new Vector3(0f, 0.14f, 0.098f), new Vector3(0f, 0.115f, 0.113f), new Vector3(0f, 0.093f, 0.112f)), new[] { 0.008f, 0.01f, 0.013f, 0.012f }, new[] { 0.007f, 0.01f, 0.012f, 0.011f }, 5), Mat.Bone, skin * 0.93f, Vector3.zero);
            foreach (float side in BothSides)
            {
                float ex = side * 0.035f;
                Tinted(head, "Socket", BeastKit.Egg(new Vector3(0.021f, 0.015f, 0.008f), 8, 5), Mat.Dark, new Color(0.14f, 0.1f, 0.09f), new Vector3(ex, 0.135f, 0.091f));
                Tinted(head, "Eye", BeastKit.Egg(new Vector3(0.011f, 0.008f, 0.006f), 6, 4), Mat.Bone, new Color(0.78f, 0.74f, 0.66f), new Vector3(ex, 0.135f, 0.096f));
                Tinted(head, "Ear", BeastKit.Egg(new Vector3(0.01f, 0.026f, 0.018f), 6, 4), Mat.Bone, skin * 0.9f, new Vector3(side * 0.086f, 0.12f, -0.005f));
            }
            Tinted(head, "Hair", BeastKit.Blob("prisonerHairCap", new Vector3(0.092f, 0.08f, 0.106f), 12, 8, p =>
            {
                if (p.y < 0f && p.z > 0f) p.y *= 0.2f;
                if (p.z > 0.06f) p.y += 0.012f;
                return p;
            }), Mat.Cloth, PrisonerHair, new Vector3(0f, 0.18f, -0.008f));
            for (int k = 0; k < 9; k++)
            {
                float a = Mathf.Lerp(-120f, 120f, k / 8f) * Mathf.Deg2Rad, len = 0.12f + (k % 3) * 0.04f;
                var top = new Vector3(Mathf.Sin(a) * 0.088f, 0.17f, -Mathf.Cos(a) * 0.096f);
                var outward = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a)) * 0.012f;
                var strand = BeastKit.Curve(4, top, top + outward + Vector3.down * len * 0.5f, top + outward * 1.6f + Vector3.down * len);
                Tinted(head, "Lock", BeastKit.Sweep("prisonerLock" + k, strand, BeastKit.Taper(4, 0.016f, 0.004f), BeastKit.Taper(4, 0.008f, 0.003f), 4, new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a))), Mat.Cloth, PrisonerHair * (0.9f + (k % 2) * 0.15f), Vector3.zero);
            }
        }

        private static void PrisonerRags(HumanoidRig rig)
        {
            var rag = PrisonerRag;
            Tinted(rig.Torso, "Tunic", MeshKit.Lathe("prisonerTunic", new[]
            {
                new Vector2(0.17f, -0.06f), new Vector2(0.155f, 0.12f), new Vector2(0.15f, 0.3f), new Vector2(0.165f, 0.48f), new Vector2(0.15f, 0.58f), new Vector2(0.075f, 0.635f),
            }, 12, false, 300f), Mat.Cloth, rag, Vector3.zero, new Vector3(0f, 45f, 0f), new Vector3(1.08f, 1f, 0.82f));
            for (int k = 0; k < 9; k++)
            {
                float a = (k * 33f + 52f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * 0.184f, -0.06f, Mathf.Cos(a) * 0.139f);
                Tinted(rig.Torso, "Tatter", PropKit.Shard(0.035f, 0.07f + (k % 3) * 0.03f, 3, 0.25f), Mat.Cloth, rag * (0.85f + (k % 2) * 0.12f), at, new Vector3(180f + (k % 2) * 8f, k * 33f + 52f, 0f), new Vector3(1f, 1f, 0.25f));
            }
            Tinted(rig.Torso, "Belt", ItemKit.Torus(0.178f, 0.012f, 12, 3), Mat.Cloth, new Color(0.42f, 0.36f, 0.26f), new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(1f, 1f, 0.79f));
            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                Tinted(leg, "Breeches", MeshKit.Lathe("prisonerBreech", new[]
                {
                    new Vector2(0.066f, -0.4f), new Vector2(0.071f, -0.25f), new Vector2(0.08f, -0.08f), new Vector2(0.088f, 0.04f),
                }, 9, false), Mat.Cloth, rag * 0.82f, Vector3.zero);
                for (int k = 0; k < 3; k++)
                {
                    float a = (k * 120f + 30f) * Mathf.Deg2Rad;
                    Tinted(leg, "Tatter", PropKit.Shard(0.03f, 0.05f + k * 0.02f, 3, 0.25f), Mat.Cloth, rag * 0.78f, new Vector3(Mathf.Sin(a) * 0.066f, -0.4f, Mathf.Cos(a) * 0.066f), new Vector3(180f, k * 120f + 30f, 0f), new Vector3(1f, 1f, 0.25f));
                }
            }
        }

        private static void PrisonerIrons(HumanoidRig rig)
        {
            var link = ItemKit.Torus(0.02f, 0.0055f, 8, 3);
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                Tinted(arm, "Shackle", ItemKit.Tube(0.038f, 0.038f, 0.05f, 10), Mat.Steel, ShackleIron, new Vector3(0f, -0.625f, 0f));
                Tinted(arm, "Shackle", PropKit.Stud(0.012f, 0.012f), Mat.Steel, ShackleIron * 1.3f, new Vector3(0f, -0.6f, 0.038f), new Vector3(90f, 0f, 0f));
                for (int k = 0; k < 3; k++)
                    Tinted(arm, "ChainLink", link, Mat.Steel, ShackleIron * 1.1f, new Vector3(0f, -0.645f - k * 0.03f, 0.045f), new Vector3(0f, k % 2 == 0 ? 0f : 90f, 90f), new Vector3(1.5f, 1f, 1f));
            }
            Tinted(rig.Torso, "Collar", ItemKit.Torus(0.068f, 0.016f, 12, 4), Mat.Steel, ShackleIron, new Vector3(0f, 0.6f, 0.005f));
            for (int k = 0; k < 3; k++)
                Tinted(rig.Torso, "ChainLink", link, Mat.Steel, ShackleIron * 1.1f, new Vector3(0f, 0.57f - k * 0.03f, 0.085f + k * 0.004f), new Vector3(0f, k % 2 == 0 ? 0f : 90f, 90f), new Vector3(1.5f, 1f, 1f));
        }
    }
}
