using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color SlimeJelly = new Color(0.36f, 0.78f, 0.26f, 0.55f);
        private static readonly Color SlimeCore = new Color(0.55f, 1f, 0.35f);

        private static HumanoidRig BuildSlime(Transform root)
        {
            var visual = MeshKit.Pivot(root, "SlimeVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = SlimeCore;
            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.56f, 0f));
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", new Vector3(0f, -0.56f, 0f));
            rig.LegL = MeshKit.Pivot(rig.Hips, "LegL", new Vector3(-0.3f, -0.5f, 0f));
            rig.LegR = MeshKit.Pivot(rig.Hips, "LegR", new Vector3(0.3f, -0.5f, 0f));

            var blob = MeshKit.Part(rig.Torso, "Jelly", MeshKit.Lathe("slimeDome", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.62f, 0.02f), new Vector2(0.74f, 0.16f), new Vector2(0.72f, 0.42f),
                new Vector2(0.62f, 0.7f), new Vector2(0.44f, 0.92f), new Vector2(0.22f, 1.04f), new Vector2(0f, 1.08f),
            }, 18, false), Mat.Water, Vector3.zero);
            var jelly = blob.GetComponent<Renderer>();
            ArtLibrary.Tint(jelly, SlimeJelly);
            jelly.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var skin = MeshKit.Part(rig.Torso, "Skin", MeshKit.Lathe("slimeSkin", new[]
            {
                new Vector2(0f, 0.01f), new Vector2(0.58f, 0.03f), new Vector2(0.68f, 0.17f), new Vector2(0.66f, 0.4f),
                new Vector2(0.57f, 0.66f), new Vector2(0.4f, 0.86f), new Vector2(0.2f, 0.97f), new Vector2(0f, 1f),
            }, 14, false), Mat.Glow, Vector3.zero, default, Vector3.one * 0.55f);
            ArtLibrary.SetGlow(skin.GetComponent<Renderer>(), SlimeCore * 0.12f);

            rig.Head = MeshKit.Pivot(rig.Torso, "Skull", new Vector3(0.08f, 0.5f, 0.12f));
            MeshKit.Part(rig.Head, "Cranium", MeshKit.Ball(0.15f, 10, 8), Mat.Bone, Vector3.zero, new Vector3(-20f, 25f, 10f), new Vector3(1f, 0.9f, 1.15f));
            MeshKit.Part(rig.Head, "Jaw", MeshKit.Box(new Vector3(0.16f, 0.05f, 0.1f)), Mat.Bone, new Vector3(0f, -0.12f, 0.07f), new Vector3(-30f, 25f, 10f));
            foreach (float s in new[] { -1f, 1f })
                MeshKit.Part(rig.Head, "Socket", MeshKit.Ball(0.04f, 6, 4), Mat.Dark, new Vector3(s * 0.055f, 0.02f, 0.13f));

            foreach (var (pos, euler, len) in new[]
            {
                (new Vector3(-0.25f, 0.3f, -0.1f), new Vector3(20f, 40f, 70f), 0.5f),
                (new Vector3(0.22f, 0.22f, -0.2f), new Vector3(-35f, 10f, 30f), 0.42f),
                (new Vector3(-0.05f, 0.62f, -0.28f), new Vector3(60f, -20f, 15f), 0.36f),
            })
            {
                var bone = MeshKit.Part(rig.Torso, "Bone", MeshKit.Cylinder(0.035f, 0.03f, len, 6), Mat.Bone, pos, euler);
                foreach (float e in new[] { 0f, 1f })
                    MeshKit.Part(bone.transform, "Knob", MeshKit.Ball(0.05f, 6, 4), Mat.Bone, new Vector3(0f, e * len, 0f));
            }

            var core = MeshKit.Part(rig.Torso, "Core", MeshKit.Ball(0.11f, 10, 8), Mat.Glow, new Vector3(-0.12f, 0.36f, 0.05f));
            var coreRenderer = core.GetComponent<Renderer>();
            ArtLibrary.SetGlow(coreRenderer, SlimeCore * 0.9f);
            WeakPoint.Add(rig.Torso, new Vector3(-0.12f, 0.36f, 0.05f), 0.16f, SlimeCore);

            rig.ArmL = MeshKit.Pivot(rig.Torso, "ArmL", new Vector3(-0.58f, 0.45f, 0f));
            rig.ArmR = MeshKit.Pivot(rig.Torso, "ArmR", new Vector3(0.58f, 0.45f, 0f));
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                var pod = MeshKit.Part(arm, "Pseudopod", MeshKit.Lathe("slimePod", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.15f, -0.06f), new Vector2(0.13f, -0.3f), new Vector2(0.08f, -0.5f), new Vector2(0f, -0.58f),
                }, 10, false), Mat.Water, Vector3.zero);
                var podRenderer = pod.GetComponent<Renderer>();
                ArtLibrary.Tint(podRenderer, SlimeJelly);
                podRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            rig.GlowRenderers = new[] { coreRenderer };
            rig.StrideLength = 0.5f;
            rig.Soft = true;
            return rig;
        }
    }
}
