using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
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
    }
}
