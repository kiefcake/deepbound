using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        public static readonly Color GaolerIron = new Color(1f, 0.7f, 0.3f);
        private static readonly Color GaolerShirt = new Color(0.2f, 0.19f, 0.2f), GaolerHide = new Color(0.3f, 0.2f, 0.13f);

        private static void BuildChainCoil(Transform grip, float scale)
        {
            MeshKit.Part(grip, "Handle", MeshKit.Cylinder(0.024f * scale, 0.028f * scale, 0.2f * scale, 7), Mat.Leather, Vector3.zero);
            MeshKit.Part(grip, "Pommel", MeshKit.Ball(0.035f * scale, 6, 4), Mat.Steel, new Vector3(0f, -0.11f * scale, 0f));
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                MeshKit.Part(grip, "Coil" + i, MeshKit.Box(new Vector3(0.04f, 0.055f, 0.014f) * scale), Mat.Steel,
                    new Vector3(Mathf.Cos(a) * 0.13f * scale, 0.1f * scale + Mathf.Sin(a) * 0.13f * scale, 0.02f * scale), new Vector3(0f, i % 2 * 90f, a * Mathf.Rad2Deg + 90f));
            }
            MeshKit.Part(grip, "Hook", MeshKit.Lathe("gaolHook", new[] { new Vector2(0.04f, 0f), new Vector2(0.02f, 0.1f), new Vector2(0f, 0.2f) }, 5), Mat.Steel, new Vector3(0f, 0.26f * scale, 0f), Vector3.zero, Vector3.one * scale);
            MeshKit.Part(grip, "Barb", MeshKit.Lathe("gaolBarb", new[] { new Vector2(0.025f, 0f), new Vector2(0f, 0.1f) }, 4), Mat.Steel, new Vector3(0.04f * scale, 0.32f * scale, 0f), new Vector3(0f, 0f, -140f), Vector3.one * scale);
        }

        private static void BuildKeyRing(Transform grip, float scale)
        {
            MeshKit.Part(grip, "KeyRing", Ring(0.07f * scale, 0.01f * scale), Mat.Steel, Vector3.zero, new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 5; i++)
            {
                var key = MeshKit.Pivot(grip, "Key" + i, new Vector3(0f, -0.06f * scale, 0f), new Vector3(0f, 0f, (i - 2) * 16f));
                MeshKit.Part(key, "Shaft", MeshKit.Box(new Vector3(0.012f, 0.14f, 0.012f) * scale), Mat.Gold, new Vector3(0f, -0.07f * scale, 0f));
                MeshKit.Part(key, "Bit", MeshKit.Box(new Vector3(0.04f, 0.03f, 0.012f) * scale), Mat.Gold, new Vector3(0.02f * scale, -0.14f * scale, 0f));
            }
        }

        public static HumanoidRig BuildGaoler(Transform root, Color teamColor)
        {
            var visual = MeshKit.Pivot(root, "GaolerVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.95f, 0f));
            BuildLegs(rig, 0.12f, 0.95f, Mat.Leather, Mat.Cloth, 0.17f);
            var apronLow = MeshKit.Part(rig.Hips, "ApronSkirt", MeshKit.Box(new Vector3(0.42f, 0.62f, 0.03f)), Mat.Leather, new Vector3(0f, -0.3f, 0.2f));
            ArtLibrary.Tint(apronLow.GetComponent<Renderer>(), GaolerHide);

            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            var shirt = MeshKit.Part(rig.Torso, "Shirt", MeshKit.Lathe("gaolShirt", new[]
            {
                new Vector2(0.2f, 0f), new Vector2(0.24f, 0.2f), new Vector2(0.27f, 0.42f), new Vector2(0.24f, 0.55f), new Vector2(0.1f, 0.62f),
            }, 10), Mat.Cloth, Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 0.82f));
            ArtLibrary.Tint(shirt.GetComponent<Renderer>(), GaolerShirt);
            var apron = MeshKit.Part(rig.Torso, "Apron", MeshKit.Box(new Vector3(0.36f, 0.58f, 0.03f)), Mat.Leather, new Vector3(0f, 0.28f, 0.215f));
            ArtLibrary.Tint(apron.GetComponent<Renderer>(), GaolerHide);
            foreach (float s in new[] { -1f, 1f })
                MeshKit.Part(rig.Torso, "Strap", MeshKit.Box(new Vector3(0.05f, 0.34f, 0.02f)), Mat.Leather, new Vector3(0.13f * s, 0.5f, 0.2f), new Vector3(0f, 0f, -s * 12f));
            for (int k = 0; k < 9; k++)
                MeshKit.Part(rig.Torso, "ChainLink", MeshKit.Box(new Vector3(0.04f, 0.055f, 0.016f)), Mat.Steel, new Vector3(-0.17f + k * 0.043f, 0.12f + k * 0.055f, -0.215f), new Vector3(0f, k % 2 * 90f, 40f));
            var pauldron = MeshKit.Part(rig.Torso, "Pauldron", MeshKit.Cylinder(0.14f, 0.17f, 0.12f, 9), Mat.Steel, new Vector3(-0.28f, 0.55f, 0f));
            ArtLibrary.Tint(pauldron.GetComponent<Renderer>(), new Color(0.4f, 0.4f, 0.44f));
            MeshKit.Part(rig.Hips, "Belt", MeshKit.Cylinder(0.215f, 0.215f, 0.07f, 10), Mat.Leather, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(1f, 1f, 0.82f));
            var ring = MeshKit.Pivot(rig.Hips, "BeltKeys", new Vector3(0.22f, -0.04f, 0.06f));
            BuildKeyRing(ring, 0.9f);
            var cape = teamColor * 0.35f;
            cape.a = 1f;
            GothicKit.Cloak(rig.Torso, cape, 1f, 0.16f, teamColor * 0.7f);

            rig.Head = MeshKit.Pivot(rig.Torso, "Head", new Vector3(0f, 0.62f, 0.02f));
            var helm = MeshKit.Part(rig.Head, "Mask", MeshKit.Ball(0.14f, 10, 8), Mat.Steel, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(1f, 1.08f, 1f));
            ArtLibrary.Tint(helm.GetComponent<Renderer>(), new Color(0.32f, 0.33f, 0.37f));
            MeshKit.Part(rig.Head, "Brow", MeshKit.Box(new Vector3(0.24f, 0.04f, 0.06f)), Mat.Steel, new Vector3(0f, 0.19f, 0.11f));
            var eyeL = MeshKit.Part(rig.Head, "EyeL", MeshKit.Box(new Vector3(0.05f, 0.012f, 0.02f)), Mat.Glow, new Vector3(-0.05f, 0.16f, 0.13f));
            var eyeR = MeshKit.Part(rig.Head, "EyeR", MeshKit.Box(new Vector3(0.05f, 0.012f, 0.02f)), Mat.Glow, new Vector3(0.05f, 0.16f, 0.13f));
            for (int i = -1; i <= 1; i++)
                MeshKit.Part(rig.Head, "Bar", MeshKit.Box(new Vector3(0.012f, 0.07f, 0.02f)), Mat.Dark, new Vector3(i * 0.035f, 0.07f, 0.125f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                MeshKit.Part(rig.Head, "Rivet", MeshKit.Ball(0.014f, 5, 3), Mat.Gold, new Vector3(Mathf.Sin(a) * 0.12f, 0.24f, Mathf.Cos(a) * 0.12f));
            }
            MeshKit.Part(rig.Head, "Crest", MeshKit.Box(new Vector3(0.025f, 0.05f, 0.24f)), Mat.Steel, new Vector3(0f, 0.28f, 0f));

            rig.ArmR = BuildSleeveArm(rig.Torso, "ArmR", 1f, GaolerShirt);
            rig.ArmL = BuildSleeveArm(rig.Torso, "ArmL", -1f, GaolerShirt);
            foreach (var arm in new[] { rig.ArmR, rig.ArmL })
                MeshKit.Part(arm, "Bracer", MeshKit.Cylinder(0.085f, 0.075f, 0.16f, 8), Mat.Steel, new Vector3(0f, -0.52f, 0f));
            var grip = MeshKit.Pivot(rig.ArmR, "Grip", new Vector3(0f, -0.6f, 0.02f), new Vector3(80f, 0f, 0f));
            BuildChainCoil(grip, 1f);
            var keys = MeshKit.Pivot(rig.ArmL, "Keys", new Vector3(0f, -0.64f, 0.04f), new Vector3(20f, 0f, 0f));
            BuildKeyRing(keys, 0.8f);

            rig.GlowColor = GaolerIron;
            rig.GlowRenderers = new[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
            rig.StrideLength = 1.5f;
            return rig;
        }

        private static Transform GaolerHand(Transform root, string name, Vector3 pos, Vector3 euler, Color teamColor)
        {
            var hand = MeshKit.Pivot(root, name, pos, euler);
            MeshKit.Part(hand, "Gauntlet", MeshKit.Ball(0.066f, 8, 6), Mat.Leather, Vector3.zero, Vector3.zero, new Vector3(1f, 0.85f, 1.25f));
            MeshKit.Part(hand, "Bracer", MeshKit.Cylinder(0.07f, 0.08f, 0.3f, 8), Mat.Steel, new Vector3(0f, -0.06f, -0.14f), new Vector3(-100f, 0f, 0f));
            var sleeve = MeshKit.Part(hand, "Sleeve", MeshKit.Cylinder(0.09f, 0.1f, 0.3f, 8), Mat.Cloth, new Vector3(0f, -0.11f, -0.38f), new Vector3(-100f, 0f, 0f));
            ArtLibrary.Tint(sleeve.GetComponent<Renderer>(), Color.Lerp(GaolerShirt, teamColor, 0.25f));
            return hand;
        }

        public static ViewModel BuildGaolerViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var right = GaolerHand(root, "ChainHand", new Vector3(0.38f, -0.46f, 0.6f), new Vector3(-24f, -10f, 16f), teamColor);
            var grip = MeshKit.Pivot(right, "Grip", new Vector3(0f, 0.02f, 0.02f), new Vector3(-10f, 0f, 0f));
            BuildChainCoil(grip, 0.8f);
            var tip = MeshKit.Pivot(grip, "TipMark", new Vector3(0f, 0.34f, 0f));
            var edge = MeshKit.Pivot(grip, "EdgeMark", new Vector3(0f, 0.2f, 0f));
            var left = GaolerHand(root, "KeyHand", new Vector3(-0.42f, -0.48f, 0.62f), new Vector3(-30f, 20f, 8f), teamColor);
            var keys = MeshKit.Pivot(left, "Keys", new Vector3(0f, 0.02f, 0.04f), new Vector3(-150f, 0f, 0f));
            BuildKeyRing(keys, 0.8f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new ViewModel { Root = root, SwordPivot = right, ShieldPivot = left, TipR = tip, EdgeR = edge };
        }

        public static ViewModel BuildGrapnelViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var right = GaolerHand(root, "GrapnelHand", new Vector3(0.38f, -0.46f, 0.6f), new Vector3(-24f, -10f, 16f), teamColor);
            var grip = MeshKit.Pivot(right, "Grip", new Vector3(0f, 0.02f, 0.02f), new Vector3(-10f, 0f, 0f));
            MeshKit.Part(grip, "Haft", MeshKit.Cylinder(0.022f, 0.026f, 0.5f, 7), Mat.Wood, new Vector3(0f, 0.14f, 0f));
            MeshKit.Part(grip, "Collar", MeshKit.Cylinder(0.04f, 0.035f, 0.05f, 8), Mat.Steel, new Vector3(0f, 0.4f, 0f));
            for (int i = 0; i < 4; i++)
            {
                var prong = MeshKit.Pivot(grip, "Prong" + i, new Vector3(0f, 0.42f, 0f), new Vector3(0f, i * 90f, 28f));
                MeshKit.Part(prong, "Tine", MeshKit.Lathe("grapTine", new[] { new Vector2(0.025f, 0f), new Vector2(0.012f, 0.14f), new Vector2(0f, 0.22f) }, 5), Mat.Steel, Vector3.zero);
                MeshKit.Part(prong, "Barb", MeshKit.Lathe("grapBarb", new[] { new Vector2(0.015f, 0f), new Vector2(0f, 0.06f) }, 4), Mat.Steel, new Vector3(0.012f, 0.16f, 0f), new Vector3(0f, 0f, -140f));
            }
            var glow = MeshKit.Part(grip, "Glint", MeshKit.Ball(0.02f, 6, 4), Mat.Glow, new Vector3(0f, 0.46f, 0f));
            ArtLibrary.SetGlow(glow.GetComponent<Renderer>(), GaolerIron);
            for (int i = 0; i < 4; i++)
                MeshKit.Part(grip, "Link" + i, MeshKit.Box(new Vector3(0.035f, 0.05f, 0.012f)), Mat.Steel, new Vector3(0.05f + i * 0.02f, -0.12f - i * 0.05f, 0f), new Vector3(0f, i % 2 * 90f, 0f));
            var tip = MeshKit.Pivot(grip, "TipMark", new Vector3(0f, 0.62f, 0f));
            var edge = MeshKit.Pivot(grip, "EdgeMark", new Vector3(0f, 0.42f, 0f));
            var left = GaolerHand(root, "KeyHand", new Vector3(-0.42f, -0.48f, 0.62f), new Vector3(-30f, 20f, 8f), teamColor);
            var keys = MeshKit.Pivot(left, "Keys", new Vector3(0f, 0.02f, 0.04f), new Vector3(-150f, 0f, 0f));
            BuildKeyRing(keys, 0.8f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new ViewModel { Root = root, SwordPivot = right, ShieldPivot = left, TipR = tip, EdgeR = edge };
        }
    }
}
