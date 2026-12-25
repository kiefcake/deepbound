using Deepbound.Classes;
using UnityEngine;
using A = Deepbound.Art.ArmoryKit;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color PaleSkin = new Color(0.78f, 0.66f, 0.58f);
        public static readonly Color PlagueGreen = new Color(0.55f, 1f, 0.35f);

        public static HumanoidRig BuildFlagellant(Transform root, Color teamColor)
        {
            var visual = MeshKit.Pivot(root, "FlagellantVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            var sack = Color.Lerp(teamColor, new Color(0.35f, 0.28f, 0.2f), 0.6f);
            sack.a = 1f;

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.94f, 0f));
            BuildLegs(rig, 0.12f, 0.94f, Mat.Leather, Mat.Cloth, 0.18f);
            TintBoots(rig, new Color(0.3f, 0.24f, 0.18f));
            var (eyeL, eyeR) = FlagellantBody(rig, teamColor, sack);

            rig.ArmR = BuildBareArm(rig.Torso, "ArmR", 1f);
            rig.ArmL = BuildBareArm(rig.Torso, "ArmL", -1f);
            int path = PathOf(root);
            FlagellantFlail(MeshKit.Pivot(rig.ArmR, "Grip", new Vector3(0f, -0.6f, 0.02f), new Vector3(80f, 0f, 0f)), 1f, path);
            FlagellantScourge(MeshKit.Pivot(rig.ArmL, "Scourge", new Vector3(0f, -0.62f, 0.02f), new Vector3(20f, 0f, 0f)), 1f, path);

            rig.GlowColor = new Color(1f, 0.35f, 0.2f);
            rig.GlowRenderers = new[] { eyeL, eyeR };
            rig.StrideLength = 1.45f;
            WeaponPulse.Attach(rig);
            return rig;
        }

        private static Transform BuildBareArm(Transform torso, string name, float side)
        {
            var shoulder = MeshKit.Pivot(torso, name, new Vector3(0.27f * side, 0.5f, 0f));
            Tinted(shoulder, "Upper", BeastKit.Egg(new Vector3(0.07f, 0.062f, 0.068f), 10, 7), Mat.Marble, PaleSkin, new Vector3(0.004f * side, -0.02f, 0f));
            Tinted(shoulder, "Upper", Muscle("bareUpper", new Vector3(0f, -0.04f, 0f), new Vector3(0f, -0.33f, 0.005f), new[] { 0.058f, 0.056f, 0.052f, 0.046f, 0.042f }, 0.9f, 0.22f), Mat.Marble, PaleSkin, Vector3.zero);
            Tinted(shoulder, "Upper", BeastKit.Egg(new Vector3(0.032f, 0.062f, 0.026f), 8, 6), Mat.Marble, PaleSkin * 0.98f, new Vector3(0f, -0.2f, 0.034f));
            Tinted(shoulder, "Upper", BeastKit.Egg(new Vector3(0.036f, 0.03f, 0.034f), 8, 5), Mat.Marble, PaleSkin * 0.96f, new Vector3(0f, -0.34f, -0.008f));
            Tinted(shoulder, "Fore", Muscle("bareFore", new Vector3(0f, -0.35f, 0f), new Vector3(0f, -0.57f, 0.008f), new[] { 0.044f, 0.047f, 0.041f, 0.034f, 0.03f }, 0.85f, 0.15f), Mat.Marble, PaleSkin * 0.95f, Vector3.zero);
            var wrap = new Vector3[25];
            for (int i = 0; i < wrap.Length; i++)
            {
                float a = i / 24f * Mathf.PI * 2f * 3f;
                wrap[i] = new Vector3(Mathf.Sin(a) * 0.04f, -0.5f - i * 0.0028f, Mathf.Cos(a) * 0.038f + 0.006f);
            }
            Tinted(shoulder, "Wrap", BeastKit.Sweep("bareWrap", wrap, BeastKit.Fill(25, 0.005f), BeastKit.Fill(25, 0.012f), 4, Vector3.up), Mat.Leather, new Color(0.3f, 0.22f, 0.16f), Vector3.zero);
            Tinted(shoulder, "Wrap", BeastKit.Sweep("bareWrapTail", BeastKit.Curve(4, wrap[24], wrap[24] + new Vector3(side * 0.02f, -0.03f, -0.01f), wrap[24] + new Vector3(side * 0.03f, -0.07f, -0.02f)), BeastKit.Taper(4, 0.012f, 0.008f), BeastKit.Fill(4, 0.003f), 4, Vector3.forward), Mat.Leather, new Color(0.28f, 0.2f, 0.15f), Vector3.zero);
            for (int k = 0; k < 3; k++)
                Tinted(shoulder, "Spike", BeastKit.Horn(0.045f, 0.01f, 0f, 0f, 2, 4, 3), Mat.Steel, new Color(0.5f, 0.5f, 0.52f), new Vector3(0.046f * side, -0.51f - k * 0.025f, -0.012f), new Vector3(0f, 0f, -90f * side));
            GlovedHand(shoulder, side, Mat.Marble, -0.6f);
            foreach (Transform c in shoulder)
                if (c.name == "Hand" || c.name == "Finger" || c.name == "Thumb") ArtLibrary.Tint(c.GetComponent<Renderer>(), PaleSkin * 0.9f);
            return shoulder;
        }

        public static ViewModel BuildFlagellantViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            int path = PathOf(camera);
            var right = MeshKit.Pivot(root, "FlailHand", new Vector3(0.38f, -0.46f, 0.6f), new Vector3(-24f, -10f, 16f));
            A.Forearm(right, HandStyle.Bare, PaleSkin, teamColor);
            var grip = MeshKit.Pivot(right, "Grip", new Vector3(0f, 0.02f, 0.02f), new Vector3(-10f, 0f, 0f));
            var tip = FlagellantFlail(grip, 0.75f, path);
            A.Fist(grip, HandStyle.Bare, 0.0205f * 0.75f, 180f);
            var edge = MeshKit.Pivot(tip.parent, "EdgeMark", new Vector3(0f, 0.4f, 0f));

            var left = MeshKit.Pivot(root, "ScourgeHand", new Vector3(-0.42f, -0.48f, 0.62f), new Vector3(-30f, 20f, 8f));
            A.Forearm(left, HandStyle.Bare, PaleSkin, teamColor);
            A.Fist(left, HandStyle.Bare, 0.016f * 0.8f, 0f);
            FlagellantScourge(MeshKit.Pivot(left, "Scourge", Vector3.zero), 0.8f, path);

            FinishViewModel(root, right, left);
            return new ViewModel { Root = root, SwordPivot = right, ShieldPivot = left, TipR = tip, EdgeR = edge };
        }

        public static HumanoidRig BuildPlagueDoctor(Transform root, Color teamColor)
        {
            var visual = MeshKit.Pivot(root, "PlagueDoctorVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            var coat = new Color(0.16f, 0.14f, 0.12f);

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.95f, 0f));
            BuildLegs(rig, 0.11f, 0.95f, Mat.Leather, Mat.Leather, 0.15f);
            var (lensL, lensR) = PlagueDoctorBody(rig, teamColor, coat);

            rig.ArmR = BuildSleeveArm(rig.Torso, "ArmR", 1f, coat);
            rig.ArmL = BuildSleeveArm(rig.Torso, "ArmL", -1f, coat);
            int path = PathOf(root);
            var grip = MeshKit.Pivot(rig.ArmR, "Grip", new Vector3(0f, -0.6f, 0.02f), new Vector3(80f, 0f, 0f));
            PlagueCane(MeshKit.Pivot(grip, "CaneMount", new Vector3(0f, 0f, -0.035f), new Vector3(-90f, 0f, 0f)), 1f, path, 0.74f);
            PlagueVial(MeshKit.Pivot(rig.ArmL, "HeldVial", new Vector3(0f, -0.7f, 0.05f)), 1f, path);

            rig.GlowColor = PlagueGreen;
            rig.GlowRenderers = new[] { lensL, lensR };
            rig.StrideLength = 1.4f;
            WeaponPulse.Attach(rig);
            return rig;
        }

        public static ViewModel BuildPlagueDoctorViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            int path = PathOf(camera);
            var coat = SleeveOf(ClassId.PlagueDoctor, teamColor);
            var trim = TrimOf(ClassId.PlagueDoctor, teamColor);
            var caneHand = MeshKit.Pivot(root, "CaneHand", new Vector3(0.36f, -0.42f, 0.62f), new Vector3(16f, -8f, -12f));
            A.Forearm(caneHand, HandStyle.Glove, coat, trim);
            A.Fist(caneHand, HandStyle.Glove, 0.013f, 180f);
            PlagueCane(MeshKit.Pivot(caneHand, "Knob", new Vector3(0f, 0.25f, 0f)), 1f, path, 0.9f);

            var vialHand = MeshKit.Pivot(root, "VialHand", new Vector3(-0.38f, -0.39f, 0.58f), new Vector3(-30f, 24f, 12f));
            A.Forearm(vialHand, HandStyle.Glove, coat, trim);
            A.Palm(MeshKit.Pivot(vialHand, "Open", new Vector3(0f, -0.07f, 0f)), HandStyle.Glove);
            var glass = PlagueVial(MeshKit.Pivot(vialHand, "Flask", new Vector3(0.005f, 0.025f, 0.03f)), 1f, path);

            var map = FinishViewModel(root, caneHand, vialHand);
            return new ViewModel { Root = root, SwordPivot = caneHand, ShieldPivot = vialHand, SpellGlow = Remap(map, glass) };
        }
    }
}
