using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color ReliquaryGold = new Color(1f, 0.82f, 0.4f);
        private static readonly Color ReliquaryIvory = new Color(0.86f, 0.8f, 0.6f);

        private static void BuildReliquary(HumanoidRig rig, Transform grip, Renderer eyeL, Renderer eyeR)
        {
            var skirt = MeshKit.Part(rig.Hips, "Cassock", MeshKit.Lathe("reliquarySkirt", new[]
            {
                new Vector2(0.58f, -0.92f), new Vector2(0.46f, -0.5f), new Vector2(0.3f, -0.08f), new Vector2(0.2f, 0.1f),
            }, 12, true, 340f), Mat.Cloth, Vector3.zero, new Vector3(0f, 10f, 0f));
            ArtLibrary.Tint(skirt.GetComponent<Renderer>(), ReliquaryIvory);
            MeshKit.Part(rig.Hips, "HemBand", MeshKit.Cylinder(0.59f, 0.58f, 0.07f, 12), Mat.Gold, new Vector3(0f, -0.9f, 0f));
            MeshKit.Part(rig.Hips, "WaistBand", MeshKit.Cylinder(0.22f, 0.22f, 0.07f, 10), Mat.Gold, new Vector3(0f, 0.04f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                MeshKit.Part(rig.Hips, "HemStud", MeshKit.Ball(0.04f, 5, 4), Mat.Gold, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.9f, 0.6f));
            }

            MeshKit.Part(rig.Torso, "Breastplate", MeshKit.Box(new Vector3(0.3f, 0.34f, 0.05f)), Mat.Gold, new Vector3(0f, 0.38f, 0.2f));
            MeshKit.Part(rig.Torso, "BreastCrossV", MeshKit.Box(new Vector3(0.04f, 0.2f, 0.03f)), Mat.Bone, new Vector3(0f, 0.38f, 0.24f));
            MeshKit.Part(rig.Torso, "BreastCrossH", MeshKit.Box(new Vector3(0.13f, 0.04f, 0.03f)), Mat.Bone, new Vector3(0f, 0.42f, 0.24f));
            foreach (float side in new[] { -1f, 1f })
            {
                var cap = MeshKit.Part(rig.Torso, "Pauldron", MeshKit.Ball(0.15f, 8, 6), Mat.Gold, new Vector3(side * 0.27f, 0.56f, 0f), Vector3.zero, new Vector3(1.2f, 0.7f, 1f));
                MeshKit.Part(rig.Torso, "PauldronSpike", MeshKit.Lathe("pauldronSpike", new[] { new Vector2(0.04f, 0f), new Vector2(0f, 0.16f) }, 5), Mat.Gold, new Vector3(side * 0.33f, 0.6f, 0f), new Vector3(0f, 0f, -side * 50f));
                cap.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            MeshKit.Part(rig.Head, "DeathMask", MeshKit.Box(new Vector3(0.2f, 0.11f, 0.04f)), Mat.Gold, new Vector3(0f, -0.02f, 0.125f));
            MeshKit.Part(rig.Head, "HaloRing", MeshKit.Cylinder(0.32f, 0.32f, 0.025f, 18), Mat.Gold, new Vector3(0f, 0.12f, -0.2f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f;
                var spoke = MeshKit.Part(rig.Head, "HaloRay", MeshKit.Box(new Vector3(0.025f, 0.2f, 0.02f)), Mat.Gold,
                    new Vector3(0f, 0.12f, -0.2f) + Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.42f, 0f), new Vector3(0f, 0f, a));
                spoke.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            MeshKit.Part(rig.Torso, "RackSpine", MeshKit.Box(new Vector3(0.06f, 1.0f, 0.06f)), Mat.Gold, new Vector3(0f, 0.1f, -0.27f));
            MeshKit.Part(rig.Torso, "RackBar", MeshKit.Box(new Vector3(0.9f, 0.05f, 0.06f)), Mat.Gold, new Vector3(0f, -0.2f, -0.3f));
            foreach (float side in new[] { -1f, 1f })
            {
                MeshKit.Part(rig.Torso, "RackArm", MeshKit.Box(new Vector3(0.05f, 0.05f, 0.24f)), Mat.Gold, new Vector3(side * 0.4f, -0.2f, -0.4f));
                MeshKit.Part(rig.Torso, "CradleSide", MeshKit.Box(new Vector3(0.4f, 0.04f, 0.28f)), Mat.Gold, new Vector3(side * 0.4f, -0.18f, -0.49f));
            }
            MeshKit.Part(rig.Torso, "CradleTop", MeshKit.Box(new Vector3(0.4f, 0.04f, 0.28f)), Mat.Gold, new Vector3(0f, 0.17f, -0.51f));
            MeshKit.Part(rig.Torso, "CradlePost", MeshKit.Box(new Vector3(0.05f, 0.36f, 0.05f)), Mat.Gold, new Vector3(0f, 0.0f, -0.4f));

            var staff = MeshKit.Pivot(grip, "Monstrance", Vector3.zero, new Vector3(-80f, 0f, 0f));
            MeshKit.Part(staff, "Shaft", MeshKit.Cylinder(0.03f, 0.026f, 1.5f, 6), Mat.Gold, new Vector3(0f, -0.2f, 0f));
            MeshKit.Part(staff, "Knop", MeshKit.Ball(0.06f, 6, 4), Mat.Gold, new Vector3(0f, 0.55f, 0f));
            MeshKit.Part(staff, "SunRing", MeshKit.Cylinder(0.2f, 0.2f, 0.03f, 14), Mat.Gold, new Vector3(0f, 0.96f, 0f), new Vector3(90f, 0f, 0f));
            var core = MeshKit.Part(staff, "SunCore", MeshKit.Ball(0.1f, 8, 6), Mat.Glow, new Vector3(0f, 0.96f, 0f));
            ArtLibrary.SetGlow(core.GetComponent<Renderer>(), ReliquaryGold * 1.5f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f;
                MeshKit.Part(staff, "SunRay", MeshKit.Lathe("sunRay", new[] { new Vector2(0.025f, 0f), new Vector2(0f, i % 2 == 0 ? 0.22f : 0.14f) }, 4), Mat.Gold,
                    new Vector3(0f, 0.96f, 0f) + Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0f, a));
            }

            var glow = new List<Renderer> { eyeL, eyeR, core.GetComponent<Renderer>() };
            rig.GlowRenderers = glow.ToArray();
            rig.StrideLength = 1.15f;
        }
    }
}
