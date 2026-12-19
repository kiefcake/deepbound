using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        public static readonly Color StalkerHeart = new Color(0.95f, 0.32f, 0.18f);
        private static readonly Color StalkerBone = new Color(0.46f, 0.43f, 0.38f);
        private static readonly Color StalkerPitch = new Color(0.1f, 0.09f, 0.09f);

        private static void BuildStalker(HumanoidRig rig, Renderer eyeL, Renderer eyeR)
        {
            foreach (var r in rig.GetComponentsInChildren<Renderer>())
                if (ArtLibrary.Is(r.sharedMaterial, Mat.Bone)) ArtLibrary.Tint(r, StalkerBone);

            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                arm.localScale = new Vector3(0.82f, 1.7f, 0.82f);
                var knuckles = MeshKit.Part(arm, "Knuckles", MeshKit.Ball(0.058f, 6, 4), Mat.Bone, new Vector3(0f, -0.64f, 0.01f), Vector3.zero, new Vector3(1.5f, 0.6f, 1.2f));
                ArtLibrary.Tint(knuckles.GetComponent<Renderer>(), StalkerBone * 0.8f);
                for (int i = 0; i < 4; i++)
                    MeshKit.Part(arm, "Talon", MeshKit.Lathe("stalkerTalon", new[] { new Vector2(0.012f, 0f), new Vector2(0f, 0.11f) }, 4), Mat.Bone,
                        new Vector3(-0.024f + i * 0.016f, -0.67f, 0.02f), new Vector3(165f, 0f, (i - 1.5f) * 6f));
            }

            for (int i = 0; i < 7; i++)
            {
                float y = 0.06f + i * 0.082f;
                float r = 0.2f + 0.05f * Mathf.Sin(i / 6f * Mathf.PI);
                var rib = MeshKit.Part(rig.Torso, "CageRib", MeshKit.Lathe("stalkerRib" + i, new[]
                {
                    new Vector2(r, 0f), new Vector2(r + 0.02f, 0.02f), new Vector2(r, 0.04f),
                }, 9, true, 320f), Mat.Bone, new Vector3(0f, y, 0f), new Vector3(0f, 200f, 0f), new Vector3(1f, 1f, 0.78f));
                ArtLibrary.Tint(rib.GetComponent<Renderer>(), StalkerBone * 1.1f);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                var bar = MeshKit.Part(rig.Torso, "CageBar", MeshKit.Box(new Vector3(0.022f, 0.64f, 0.022f)), Mat.Bone, new Vector3(side * 0.13f, 0.34f, 0.19f), new Vector3(0f, 0f, side * -6f));
                ArtLibrary.Tint(bar.GetComponent<Renderer>(), StalkerBone);
            }

            var heart = MeshKit.Part(rig.Torso, "StalkerHeart", MeshKit.Ball(0.07f, 8, 6), Mat.Glow, new Vector3(0f, 0.32f, 0.03f), Vector3.zero, new Vector3(0.9f, 1.15f, 0.9f));
            ArtLibrary.SetGlow(heart.GetComponent<Renderer>(), StalkerHeart * 0.75f);
            heart.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            for (int v = 0; v < 6; v++)
            {
                var spur = MeshKit.Part(rig.Torso, "SpineSpur", MeshKit.Lathe("stalkerSpur", new[] { new Vector2(0.03f, 0f), new Vector2(0f, 0.1f) }, 4), Mat.Bone,
                    new Vector3(0f, 0.1f + v * 0.1f, -0.12f), new Vector3(-110f, 0f, 0f));
                ArtLibrary.Tint(spur.GetComponent<Renderer>(), StalkerBone * 0.85f);
            }

            var neck = MeshKit.Part(rig.Head, "LongNeck", MeshKit.Cylinder(0.028f, 0.034f, 0.26f, 5), Mat.Bone, new Vector3(0f, -0.14f, 0.02f), new Vector3(8f, 0f, 0f));
            ArtLibrary.Tint(neck.GetComponent<Renderer>(), StalkerBone);
            var shroud = MeshKit.Part(rig.Torso, "Shroud", MeshKit.Lathe("stalkerShroud", new[]
            {
                new Vector2(0.3f, 0.52f), new Vector2(0.22f, 0.3f), new Vector2(0.2f, 0.02f), new Vector2(0.16f, -0.32f),
            }, 8, true, 200f), Mat.Cloth, new Vector3(0f, 0f, -0.02f), new Vector3(0f, 170f, 0f), new Vector3(1f, 1f, 0.7f));
            ArtLibrary.Tint(shroud.GetComponent<Renderer>(), StalkerPitch);

            rig.GlowColor = StalkerHeart;
            rig.GlowRenderers = new[] { eyeL, eyeR, heart.GetComponent<Renderer>() };
            rig.StrideLength = 1.7f;
        }
    }
}
