using Deepbound.Classes;
using UnityEngine;
using A = Deepbound.Art.ArmoryKit;
using I = Deepbound.Art.ItemKit;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        public static readonly Color GaolerIron = new Color(1f, 0.7f, 0.3f);
        private static readonly Color GaolerShirt = new Color(0.2f, 0.19f, 0.2f), GaolerHide = new Color(0.3f, 0.2f, 0.13f);

        public static HumanoidRig BuildGaoler(Transform root, Color teamColor)
        {
            var visual = MeshKit.Pivot(root, "GaolerVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.95f, 0f));
            BuildLegs(rig, 0.12f, 0.95f, Mat.Leather, Mat.Cloth, 0.17f);
            TintBoots(rig, new Color(0.2f, 0.15f, 0.11f));
            var (eyeL, eyeR) = GaolerBody(rig, teamColor);
            GaolerKeys(MeshKit.Pivot(rig.Hips, "BeltKeys", new Vector3(0.22f, -0.04f, 0.06f)), 0.75f, 0, 3);

            rig.ArmR = BuildSleeveArm(rig.Torso, "ArmR", 1f, GaolerShirt);
            rig.ArmL = BuildSleeveArm(rig.Torso, "ArmL", -1f, GaolerShirt);
            GaolerBracers(rig);
            int path = PathOf(root);
            GaolerChain(MeshKit.Pivot(rig.ArmR, "Grip", new Vector3(0f, -0.6f, 0.02f), new Vector3(80f, 0f, 0f)), 1f, path);
            GaolerKeys(MeshKit.Pivot(rig.ArmL, "Keys", new Vector3(0f, -0.64f, 0.04f), new Vector3(20f, 0f, 0f)), 0.8f, path);

            rig.GlowColor = GaolerIron;
            rig.GlowRenderers = new[] { eyeL, eyeR };
            rig.StrideLength = 1.5f;
            WeaponPulse.Attach(rig);
            return rig;
        }

        private static Transform GaolerKeyHand(Transform root, Color sleeve, Color trim, int path)
        {
            var left = MeshKit.Pivot(root, "KeyHand", new Vector3(-0.38f, -0.41f, 0.6f), new Vector3(-22f, 20f, 8f));
            A.Forearm(left, HandStyle.Plate, sleeve, trim);
            A.Fist(left, HandStyle.Plate, 0.006f, 0f);
            GaolerKeys(MeshKit.Pivot(left, "Keys", new Vector3(0f, 0.02f, 0.04f), new Vector3(-150f, 0f, 0f)), 0.8f, path);
            return left;
        }

        public static ViewModel BuildGaolerViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            int path = PathOf(camera);
            var sleeve = SleeveOf(ClassId.Gaoler, teamColor);
            var trim = TrimOf(ClassId.Gaoler, teamColor);
            var right = MeshKit.Pivot(root, "ChainHand", new Vector3(0.36f, -0.4f, 0.6f), new Vector3(-24f, -10f, 16f));
            A.Forearm(right, HandStyle.Plate, sleeve, trim);
            var grip = MeshKit.Pivot(right, "Grip", new Vector3(0f, 0.02f, 0.02f), new Vector3(-10f, 0f, 0f));
            var hold = GaolerChain(grip, 0.8f, path);
            A.Fist(grip, HandStyle.Plate, 0.022f * 0.8f, 180f);
            var tip = MeshKit.Pivot(grip, "TipMark", new Vector3(0f, hold.Tip * 0.8f, 0f));
            var edge = MeshKit.Pivot(grip, "EdgeMark", new Vector3(0f, hold.Edge * 0.8f, 0f));
            var left = GaolerKeyHand(root, sleeve, trim, path);
            FinishViewModel(root, right, left);
            return new ViewModel { Root = root, SwordPivot = right, ShieldPivot = left, TipR = tip, EdgeR = edge };
        }

        public static ViewModel BuildGrapnelViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var sleeve = SleeveOf(ClassId.Gaoler, teamColor);
            var trim = TrimOf(ClassId.Gaoler, teamColor);
            var right = MeshKit.Pivot(root, "GrapnelHand", new Vector3(0.38f, -0.46f, 0.6f), new Vector3(-24f, -10f, 16f));
            A.Forearm(right, HandStyle.Plate, sleeve, trim);
            var grip = MeshKit.Pivot(right, "Grip", new Vector3(0f, 0.02f, 0.02f), new Vector3(-10f, 0f, 0f));
            A.Fist(grip, HandStyle.Plate, 0.021f, 180f);
            A.Put(grip, "Haft", I.Tube(0.021f, 0.019f, 0.54f, 10), Mat.Wood, new Color(0.26f, 0.18f, 0.12f), new Vector3(0f, -0.13f, 0f));
            A.Wrap(grip, "Wrap", -0.07f, 0.08f, 0.022f, GaolerHide, A.Cord * 0.8f);
            A.Band(grip, "ButtBand", -0.12f, 0.022f, 0.016f, A.DarkIron * 1.5f, 4);
            A.Put(grip, "ButtEye", I.Torus(0.016f, 0.005f, 18, 6), Mat.Steel, A.Iron, new Vector3(0f, -0.145f, 0f), new Vector3(0f, 0f, 90f));
            A.ChainAlong(grip, "Line", A.Curve(new Vector3(0f, -0.16f, 0f), new Vector3(0.05f, -0.3f, -0.02f), new Vector3(0.14f, -0.26f, -0.12f), 10), 0.028f, A.Iron * 0.95f);
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward;
                A.Put(grip, "Langet" + i, I.Slab(new Vector3(0.008f, 0.12f, 0.004f)), Mat.Steel, A.DarkIron * 1.5f, dir * 0.021f + Vector3.up * 0.33f, new Vector3(0f, i * 90f, 0f));
                I.Rivets(grip, "LangetRivet" + i, dir * 0.024f + Vector3.up * 0.3f, dir, 0.0001f, 1, 0.004f, A.Brass);
            }
            A.Put(grip, "Socket", I.Lathe("grapSocket", new[] { new Vector2(0.022f, 0f), new Vector2(0.03f, 0.02f), new Vector2(0.034f, 0.045f), new Vector2(0.03f, 0.06f), new Vector2(0.016f, 0.07f) }, 12), Mat.Steel, A.Iron, new Vector3(0f, 0.38f, 0f));
            var tine = Join(A.Curve(new Vector3(0.014f, 0f, 0f), new Vector3(0.085f, 0.02f, 0f), new Vector3(0.09f, 0.12f, 0f), 9), A.Curve(new Vector3(0.09f, 0.12f, 0f), new Vector3(0.092f, 0.17f, 0f), new Vector3(0.062f, 0.19f, 0f), 6));
            for (int i = 0; i < 4; i++)
            {
                var prong = MeshKit.Pivot(grip, "Prong" + i, new Vector3(0f, 0.42f, 0f), new Vector3(0f, i * 90f + 45f, 0f));
                A.Put(prong, "Tine", A.Sweep("grapTine", tine, 0.0095f, 0.0028f, 8, 1f, true), Mat.Steel, A.Iron * 1.1f, Vector3.zero);
                A.Put(prong, "Barb", I.Thorn(0.006f, 0.03f), Mat.Steel, A.BrightSteel * 0.85f, tine[tine.Length - 1], Toward(new Vector3(-0.7f, -0.7f, 0f)));
                A.Put(prong, "Spur", I.Thorn(0.005f, 0.024f), Mat.Steel, A.Iron * 1.2f, tine[6], Toward(new Vector3(1f, -0.4f, 0f)));
            }
            A.Put(grip, "Spike", I.Thorn(0.013f, 0.14f), Mat.Steel, A.BrightSteel * 0.85f, new Vector3(0f, 0.445f, 0f));
            A.Glow(grip, "Glint", I.Cabochon(0.012f, 0.008f), GaolerIron * 1.3f, new Vector3(0f, 0.41f, 0.033f), new Vector3(90f, 0f, 0f));
            var tip = MeshKit.Pivot(grip, "TipMark", new Vector3(0f, 0.62f, 0f));
            var edge = MeshKit.Pivot(grip, "EdgeMark", new Vector3(0f, 0.42f, 0f));
            var left = GaolerKeyHand(root, sleeve, trim, 0);
            FinishViewModel(root, right, left);
            return new ViewModel { Root = root, SwordPivot = right, ShieldPivot = left, TipR = tip, EdgeR = edge };
        }
    }
}
