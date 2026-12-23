using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private struct FleshLook
        {
            public Color Skin;
            public float Girth;
            public float Belly;
            public float Limb;
            public float Reach;
            public bool Claws;
        }

        private static void StripBones(HumanoidRig rig)
        {
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(r.gameObject);
        }

        private static void FleshBody(HumanoidRig rig, FleshLook look)
        {
            StripBones(rig);
            var skin = look.Skin;
            var shade = skin * 0.82f;
            float g = look.Girth;
            Tinted(rig.Hips, "Pelvis", MeshKit.Ball(0.15f, 9, 6), Mat.Bone, shade, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(1.2f * g, 0.7f, 0.9f * g));
            Tinted(rig.Torso, "Waist", MeshKit.Cylinder(0.12f * g, 0.13f * g, 0.2f, 10), Mat.Bone, shade, Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 0.8f));
            Tinted(rig.Torso, "Chest", MeshKit.Lathe("fleshChest" + g, new[]
            {
                new Vector2(0.13f * g, 0f), new Vector2(0.17f * g, 0.12f), new Vector2(0.2f * g, 0.26f), new Vector2(0.2f * g, 0.36f), new Vector2(0.15f * g, 0.44f), new Vector2(0.07f, 0.48f),
            }, 12), Mat.Bone, skin, new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(1f, 1f, 0.72f));
            if (look.Belly > 0.01f)
                Tinted(rig.Torso, "Belly", MeshKit.Ball(0.16f * g, 10, 7), Mat.Bone, skin * 0.95f, new Vector3(0f, 0.2f, 0.05f), Vector3.zero, new Vector3(1f + 0.25f * look.Belly, 0.9f + 0.3f * look.Belly, 0.8f + 0.5f * look.Belly));
            Tinted(rig.Torso, "Neck", MeshKit.Cylinder(0.05f * g, 0.045f * g, 0.12f, 7), Mat.Bone, shade, new Vector3(0f, 0.6f, 0f));
            foreach (float side in new[] { -1f, 1f })
                Tinted(rig.Torso, "Shoulder", MeshKit.Ball(0.07f * g, 8, 6), Mat.Bone, skin, new Vector3(side * 0.2f * Mathf.Max(1f, g * 0.9f), 0.58f, 0f), Vector3.zero, new Vector3(1.1f, 0.85f, 1f));

            float reach = look.Reach > 0f ? look.Reach : 1f;
            foreach (var (arm, side) in new[] { (rig.ArmL, -1f), (rig.ArmR, 1f) })
            {
                float l = look.Limb;
                Tinted(arm, "UpperArm", MeshKit.Cylinder(0.04f * l, 0.055f * l, 0.3f * reach, 7), Mat.Bone, skin, new Vector3(0f, -0.31f * reach, 0f));
                Tinted(arm, "Elbow", MeshKit.Ball(0.042f * l, 7, 5), Mat.Bone, skin, new Vector3(0f, -0.32f * reach, -0.01f));
                Tinted(arm, "Forearm", MeshKit.Cylinder(0.032f * l, 0.044f * l, 0.27f * reach, 7), Mat.Bone, shade, new Vector3(0f, -0.6f * reach, 0f));
                Tinted(arm, "Hand", MeshKit.Box(new Vector3(0.075f * l, 0.08f, 0.03f * l)), Mat.Bone, shade, new Vector3(0f, -0.64f * reach, 0f));
                for (int f = 0; f < 4; f++)
                {
                    float x = -0.027f * l + f * 0.018f * l;
                    if (look.Claws)
                        Tinted(arm, "Claw" + f, MeshKit.Lathe("fleshClaw", new[] { new Vector2(0.009f, 0f), new Vector2(0.005f, 0.06f), new Vector2(0f, 0.12f) }, 4), Mat.Bone, new Color(0.2f, 0.19f, 0.16f),
                            new Vector3(x, -0.68f * reach, 0.012f), new Vector3(165f, 0f, (f - 1.5f) * 5f));
                    else
                        Tinted(arm, "Finger" + f, MeshKit.Box(new Vector3(0.013f * l, 0.07f, 0.014f * l)), Mat.Bone, shade, new Vector3(x, -0.7f * reach, 0.008f), new Vector3(14f + f * 3f, 0f, 0f));
                }
                Tinted(arm, "Thumb", MeshKit.Box(new Vector3(0.013f * l, 0.05f, 0.014f * l)), Mat.Bone, shade, new Vector3(0.04f * side * l, -0.65f * reach, 0.016f), new Vector3(0f, 0f, side * 30f));
            }

            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                float l = look.Limb;
                Tinted(leg, "Thigh", MeshKit.Cylinder(0.05f * l, 0.07f * l, 0.42f, 8), Mat.Bone, skin, new Vector3(0f, -0.44f, 0f));
                Tinted(leg, "Knee", MeshKit.Ball(0.048f * l, 7, 5), Mat.Bone, skin, new Vector3(0f, -0.45f, 0.015f));
                Tinted(leg, "Shin", MeshKit.Cylinder(0.035f * l, 0.05f * l, 0.4f, 7), Mat.Bone, shade, new Vector3(0f, -0.86f, 0f));
                Tinted(leg, "Foot", MeshKit.Box(new Vector3(0.08f * l, 0.04f, 0.17f)), Mat.Bone, shade, new Vector3(0f, -0.88f, 0.05f), new Vector3(4f, 0f, 0f));
            }
        }
    }
}
