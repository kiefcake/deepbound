using System.Collections.Generic;
using Deepbound.Classes;
using UnityEngine;
using A = Deepbound.Art.ArmoryKit;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        public static HumanoidRig BuildKnight(Transform root, Color teamColor)
        {
            var visual = MeshKit.Pivot(root, "KnightVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.95f, 0f));
            BuildLegs(rig, 0.13f, 0.95f, Mat.Steel, Mat.Leather, 0.19f);

            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);

            rig.Head = MeshKit.Pivot(rig.Torso, "Head", new Vector3(0f, 0.62f, 0f));
            KnightBody(rig, teamColor);

            rig.ArmR = BuildKnightArm(rig.Torso, "ArmR", 1f);
            rig.ArmL = BuildKnightArm(rig.Torso, "ArmL", -1f);

            var steel = new Color(0.56f, 0.56f, 0.62f);
            GothicKit.PlateDetails(rig.Torso, rig.Hips, steel);
            var cloakColor = teamColor * 0.45f;
            cloakColor.a = 1f;
            GothicKit.Cloak(rig.Torso, cloakColor, 1.05f, 0.2f, new Color(0.7f, 0.55f, 0.25f));

            GothicKit.BlackenSteel(visual, new Color(0.58f, 0.58f, 0.64f));

            int path = PathOf(root);
            var grip = MeshKit.Pivot(rig.ArmR, "Grip", new Vector3(0f, -0.62f, 0.02f), new Vector3(80f, 0f, 0f));
            KnightSword(grip, 1f, path);
            var shieldMount = MeshKit.Pivot(rig.ArmL, "ShieldMount", new Vector3(-0.08f, -0.42f, 0.04f), new Vector3(0f, -90f, 0f));
            KnightShield(shieldMount, teamColor, 1f, path);
            rig.SetGuardShield(shieldMount, new Vector3(-0.12f, 0.28f, 0.6f), new Vector3(-4f, 12f, 0f));
            rig.StrideLength = 1.5f;
            FinishArms(rig);
            return rig;
        }

        public class ViewModel
        {
            public Transform Root;

            public Transform SwordPivot;

            public Transform ShieldPivot;

            public Renderer SpellGlow;

            public Light SpellLight;

            public Renderer Slash;

            public Transform TipR, EdgeR, TipL, EdgeL;

            public Renderer[] Charges;

            public Transform Orbit;

            public Transform Pendulum;

            public float ChargeLevel { get; private set; }

            public void ShowCharges(float fraction)
            {
                ChargeLevel = Mathf.Clamp01(fraction);
                if (Charges == null) return;
                int lit = Mathf.RoundToInt(ChargeLevel * Charges.Length);
                for (int i = 0; i < Charges.Length; i++)
                    if (Charges[i] != null) Charges[i].enabled = i < lit;
            }
        }

        public static ViewModel BuildKnightViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            int path = PathOf(camera);
            float s = path == 1 ? 0.5f : 0.62f;
            var swordPivot = MeshKit.Pivot(root, "SwordHand", new Vector3(0.4f, -0.47f, 0.62f), new Vector3(-24f, -10f, 16f));
            A.Forearm(swordPivot, HandStyle.Plate, SleeveOf(ClassId.Knight, teamColor), TrimOf(ClassId.Knight, teamColor));
            var grip = MeshKit.Pivot(swordPivot, "Grip", new Vector3(0f, 0.02f, 0.02f), new Vector3(-10f, 0f, 0f));
            var hold = KnightSword(grip, s, path, 50f);
            A.Fist(grip, HandStyle.Plate, 0.0195f * s, 180f);
            var tipR = MeshKit.Pivot(grip, "TipMark", new Vector3(0f, hold.Tip * s, 0f));
            var edgeR = MeshKit.Pivot(grip, "EdgeMark", new Vector3(0f, hold.Edge * s, 0f));

            var shieldPivot = MeshKit.Pivot(root, "ShieldHand", new Vector3(-0.55f, -0.5f, 0.7f), new Vector3(8f, 28f, 6f));
            var mount = MeshKit.Pivot(shieldPivot, "Mount", Vector3.zero, new Vector3(0f, 180f, 0f));
            KnightShield(mount, teamColor, path == PathTriads.Path ? 0.55f : s, path);

            FinishViewModel(root, swordPivot, shieldPivot);
            return new ViewModel { Root = root, SwordPivot = swordPivot, ShieldPivot = shieldPivot, TipR = tipR, EdgeR = edgeR };
        }

        public static HumanoidRig BuildMage(Transform root, Color teamColor)
        {
            var visual = MeshKit.Pivot(root, "MageVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            var robe = Color.Lerp(teamColor, new Color(0.13f, 0.1f, 0.18f), 0.78f);
            robe.a = 1f;

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.95f, 0f));
            BuildLegs(rig, 0.11f, 0.95f, Mat.Leather, Mat.Cloth, 0.16f);
            var (eyeL, eyeR, brow) = MageBody(rig, teamColor, robe);

            rig.ArmR = BuildSleeveArm(rig.Torso, "ArmR", 1f, robe);
            rig.ArmL = BuildSleeveArm(rig.Torso, "ArmL", -1f, robe);

            var grip = MeshKit.Pivot(rig.ArmR, "Grip", new Vector3(0f, -0.6f, 0.02f), new Vector3(80f, 0f, 0f));
            MageStaff(MeshKit.Pivot(grip, "StaffMount", Vector3.zero, new Vector3(0f, 90f, 0f)), 1f, PathOf(root), 0.72f, 0.86f);

            rig.GlowColor = new Color(0.55f, 0.75f, 1f);
            rig.GlowRenderers = new[] { eyeL, eyeR, brow };
            rig.StrideLength = 1.4f;
            FinishArms(rig);
            return rig;
        }

        public static HumanoidRig BuildCleric(Transform root, Color teamColor)
        {
            var visual = MeshKit.Pivot(root, "ClericVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            var white = new Color(0.88f, 0.85f, 0.78f);

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.95f, 0f));
            BuildLegs(rig, 0.11f, 0.95f, Mat.Leather, Mat.Cloth, 0.16f);
            var (eyeL, eyeR) = ClericBody(rig, teamColor, white);

            var robeSleeve = white * 0.95f;
            robeSleeve.a = 1f;
            rig.ArmR = BuildSleeveArm(rig.Torso, "ArmR", 1f, robeSleeve);
            rig.ArmL = BuildSleeveArm(rig.Torso, "ArmL", -1f, robeSleeve);

            var grip = MeshKit.Pivot(rig.ArmR, "Grip", new Vector3(0f, -0.6f, 0.02f), new Vector3(80f, 0f, 0f));
            ClericSceptre(MeshKit.Pivot(grip, "SceptreMount", Vector3.zero, new Vector3(0f, 90f, 0f)), 1f, PathOf(root), 0.3f, 0.55f);

            rig.GlowColor = new Color(1f, 0.85f, 0.45f);
            rig.GlowRenderers = new[] { eyeL, eyeR };
            rig.StrideLength = 1.4f;
            FinishArms(rig);
            return rig;
        }

        public static ViewModel BuildClericViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var white = SleeveOf(ClassId.Cleric, teamColor);
            var trim = TrimOf(ClassId.Cleric, teamColor);

            var hand = MeshKit.Pivot(root, "SceptreHand", new Vector3(0.36f, -0.4f, 0.62f), new Vector3(16f, -8f, -12f));
            A.Forearm(hand, HandStyle.Robe, white, trim);
            A.Fist(hand, HandStyle.Robe, 0.018f, 180f);
            ClericSceptre(hand, 1f, PathOf(camera), 0.6f, 0.4f);

            var castHand = MeshKit.Pivot(root, "CastHand", new Vector3(-0.38f, -0.37f, 0.58f), new Vector3(-30f, 24f, 12f));
            A.Forearm(castHand, HandStyle.Robe, white, trim);
            A.Palm(MeshKit.Pivot(castHand, "Open", new Vector3(0f, -0.07f, 0f)), HandStyle.Robe);
            var glow = PalmFlame(castHand, HolyGlow, out var palmLight);

            var map = FinishViewModel(root, hand, castHand);
            return new ViewModel { Root = root, SwordPivot = hand, ShieldPivot = castHand, SpellGlow = Remap(map, glow), SpellLight = palmLight };
        }

        public static HumanoidRig BuildRogue(Transform root, Color teamColor)
        {
            var visual = MeshKit.Pivot(root, "RogueVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            var leather = new Color(0.32f, 0.27f, 0.24f);

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.93f, 0f));
            BuildLegs(rig, 0.11f, 0.93f, Mat.Leather, Mat.Leather, 0.15f);
            TintLegs(rig, new Color(0.24f, 0.22f, 0.22f), new Color(0.16f, 0.12f, 0.1f));

            var (eyeL, eyeR) = RogueBody(rig, teamColor, leather);

            rig.ArmR = BuildSleeveArm(rig.Torso, "ArmR", 1f, leather);
            rig.ArmL = BuildSleeveArm(rig.Torso, "ArmL", -1f, leather);
            int path = PathOf(root);
            foreach (var arm in new[] { rig.ArmR, rig.ArmL }) RogueDagger(MeshKit.Pivot(arm, "Grip", new Vector3(0f, -0.6f, 0.02f), new Vector3(80f, 0f, 0f)), 1f, path);

            rig.GlowColor = new Color(0.75f, 0.55f, 1f);
            rig.GlowRenderers = new[] { eyeL, eyeR };
            rig.StrideLength = 1.3f;
            FinishArms(rig);
            return rig;
        }

        public static HumanoidRig BuildRanger(Transform root, Color teamColor)
        {
            var visual = MeshKit.Pivot(root, "RangerVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            var green = new Color(0.25f, 0.38f, 0.22f);
            var leather = new Color(0.42f, 0.32f, 0.22f);

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.94f, 0f));
            BuildLegs(rig, 0.11f, 0.94f, Mat.Leather, Mat.Leather, 0.15f);
            TintLegs(rig, new Color(0.32f, 0.36f, 0.22f), new Color(0.3f, 0.2f, 0.12f));
            var (eyeL, eyeR) = RangerBody(rig, teamColor, green, leather);

            rig.ArmR = BuildSleeveArm(rig.Torso, "ArmR", 1f, leather);
            rig.ArmL = BuildSleeveArm(rig.Torso, "ArmL", -1f, leather);
            RangerBracers(rig, leather);

            var bowGrip = MeshKit.Pivot(rig.ArmL, "BowGrip", new Vector3(0f, -0.6f, 0.02f));
            RangerBow(MeshKit.Pivot(bowGrip, "BowMount", new Vector3(-0.03f, 0f, 0f), new Vector3(0f, 90f, 25f)), 1.7f, PathOf(root), 0.34f, 0.08f, -1f, true, out _, out _);
            rig.OffhandItem = bowGrip;

            rig.GlowColor = new Color(0.5f, 1f, 0.5f);
            rig.GlowRenderers = new[] { eyeL, eyeR };
            rig.StrideLength = 1.35f;
            FinishArms(rig);
            return rig;
        }

        public static ViewModel BuildRangerViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            int path = PathOf(camera);
            var leather = SleeveOf(ClassId.Ranger, teamColor);
            var trim = TrimOf(ClassId.Ranger, teamColor);

            var bowHand = MeshKit.Pivot(root, "BowHand", new Vector3(-0.27f, -0.23f, 0.7f), new Vector3(0f, 30f, -20f));
            A.Forearm(bowHand, HandStyle.Glove, leather, trim);
            A.Fist(bowHand, HandStyle.Glove, 0.0205f, 0f);
            RangerBow(bowHand, 1f, path, 0.42f, 0.2f, 1f, false, out var tipTop, out var tipBottom);

            var drawEuler = new Vector3(-28f, -38f, 0f);
            var drawHand = MeshKit.Pivot(root, "DrawHand", new Vector3(-0.235f, -0.235f, 0.57f), drawEuler);
            A.Forearm(drawHand, HandStyle.Glove, leather, trim);
            A.Fist(drawHand, HandStyle.Glove, 0.006f, 180f);
            var arrow = MeshKit.Pivot(drawHand, "NockedArrow", new Vector3(0.012f, 0.02f, 0.02f));
            arrow.localRotation = Quaternion.Inverse(Quaternion.Euler(drawEuler));
            RangerArrows(arrow, path, teamColor);
            var nock = MeshKit.Pivot(drawHand, "StringNock", new Vector3(0.012f, 0.02f, 0.02f));

            var seg = MeshKit.Box(new Vector3(0.004f, 0.004f, 1f));
            var upper = MeshKit.Part(root, "StringUpper", seg, Mat.Bone, Vector3.zero).transform;
            var lower = MeshKit.Part(root, "StringLower", seg, Mat.Bone, Vector3.zero).transform;
            var bs = root.gameObject.AddComponent<BowString>();
            bs.TipTop = tipTop; bs.TipBottom = tipBottom; bs.Nock = nock; bs.Upper = upper; bs.Lower = lower;

            FinishViewModel(root, bowHand, drawHand);
            return new ViewModel { Root = root, SwordPivot = drawHand, ShieldPivot = bowHand };
        }

        public static ViewModel BuildRogueViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            int path = PathOf(camera);
            var leather = SleeveOf(ClassId.Rogue, teamColor);
            var trim = TrimOf(ClassId.Rogue, teamColor);
            Transform Hand(string name, Vector3 pos, Vector3 euler, float yaw)
            {
                var hand = MeshKit.Pivot(root, name, pos, euler);
                A.Forearm(hand, HandStyle.Glove, leather, trim);
                var grip = MeshKit.Pivot(hand, "Grip", new Vector3(0f, 0.01f, 0.02f), new Vector3(-10f, 0f, 0f));
                var hold = RogueDagger(grip, 0.85f, path, pos.x > 0f ? 60f : -60f);
                A.Fist(grip, HandStyle.Glove, 0.0145f * 0.85f, yaw);
                MeshKit.Pivot(grip, "TipMark", new Vector3(0f, hold.Tip * 0.85f, 0f));
                MeshKit.Pivot(grip, "EdgeMark", new Vector3(0f, hold.Edge * 0.85f, 0f));
                return hand;
            }
            var right = Hand("RightHand", new Vector3(0.3f, -0.36f, 0.5f), new Vector3(-25f, -10f, -15f), 180f);
            var left = Hand("LeftHand", new Vector3(-0.3f, -0.36f, 0.5f), new Vector3(-25f, 10f, 15f), 0f);
            FinishViewModel(root, right, left);
            return new ViewModel { Root = root, SwordPivot = right, ShieldPivot = left,
                TipR = right.Find("Grip/TipMark"), EdgeR = right.Find("Grip/EdgeMark"), TipL = left.Find("Grip/TipMark"), EdgeL = left.Find("Grip/EdgeMark") };
        }

        public static ViewModel BuildMageViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var robe = SleeveOf(ClassId.Mage, teamColor);
            var trim = TrimOf(ClassId.Mage, teamColor);

            var staffHand = MeshKit.Pivot(root, "StaffHand", new Vector3(0.36f, -0.4f, 0.62f), new Vector3(16f, -8f, -12f));
            A.Forearm(staffHand, HandStyle.Robe, robe, trim);
            A.Fist(staffHand, HandStyle.Robe, 0.0205f, 180f);
            MageStaff(staffHand, 1f, PathOf(camera), 0.9f, 0.44f);

            var castHand = MeshKit.Pivot(root, "CastHand", new Vector3(-0.38f, -0.37f, 0.58f), new Vector3(-30f, 24f, 12f));
            A.Forearm(castHand, HandStyle.Robe, robe, trim);
            A.Palm(MeshKit.Pivot(castHand, "Open", new Vector3(0f, -0.07f, 0f)), HandStyle.Robe);
            var spell = PalmFlame(castHand, new Color(1f, 0.5f, 0.15f), out var light);

            var map = FinishViewModel(root, staffHand, castHand);
            return new ViewModel { Root = root, SwordPivot = staffHand, ShieldPivot = castHand, SpellGlow = Remap(map, spell), SpellLight = light };
        }

        private static Renderer PalmFlame(Transform hand, Color color, out Light light)
        {
            var at = MeshKit.Pivot(hand, "Flame", new Vector3(0.005f, 0.05f, 0.05f));
            at.localScale = Vector3.one * 0.65f;
            var core = MeshKit.Part(at, "Core", MeshKit.Lathe("vmFlame", new[] { new Vector2(0f, -0.02f), new Vector2(0.026f, 0.0f), new Vector2(0.022f, 0.035f), new Vector2(0.008f, 0.075f), new Vector2(0f, 0.09f) }, 8), Mat.Glow, Vector3.zero);
            ArtLibrary.SetGlow(core.GetComponent<Renderer>(), color * 1.2f);

            foreach (float side in new[] { -1f, 1f })
            {
                var lick = MeshKit.Part(at, "Lick", MeshKit.Lathe("vmFlame", new[] { new Vector2(0f, -0.02f), new Vector2(0.026f, 0.0f), new Vector2(0.022f, 0.035f), new Vector2(0.008f, 0.075f), new Vector2(0f, 0.09f) }, 8), Mat.Glow,
                    new Vector3(side * 0.018f, -0.005f, 0.004f), new Vector3(0f, 0f, -side * 24f), Vector3.one * 0.55f);
                ArtLibrary.SetGlow(lick.GetComponent<Renderer>(), color * 0.9f);
            }

            light = null;
            return core.GetComponent<Renderer>();
        }

        private const float HipHeight = 0.92f;
        internal const string ElbowBend = "ElbowBend";

        internal static void Flatten(Transform pivot, string marker = null)
        {
            var parent = pivot.parent;
            for (int i = pivot.childCount - 1; i >= 0; i--) pivot.GetChild(i).SetParent(parent, true);
            if (marker != null) pivot.name = marker;
            else Object.DestroyImmediate(pivot.gameObject);
        }

        public enum SkeletonKind { Warrior, King, Archer, Gravewarden, Lich, Ghoul, Brute, Necromancer, Wraith, Cardinal, Shieldbearer, Mimic, Hoarder, Gargoyle, Plaguebearer, FrostWight, Hexer, Mourner, Unsung, Entling, Orbweaver, ChoirAcolyte, AbyssEye, BonePiper, Cantor, RimeMagus, InkLamprey, WitheringHag, Bellringer, Slime, SirenHusk, StandardBearer, Flagellant, AbyssalSplitter, Reliquary, Lanternwight, ChainWarden, Stalker }

        public static int SkeletonVariant;

        public static HumanoidRig BuildSkeleton(Transform root, SkeletonKind kind)
        {
            if (kind == SkeletonKind.Wraith) return BuildWraith(root);
            if (kind == SkeletonKind.Mimic) return BuildMimic(root);
            if (kind == SkeletonKind.AbyssEye) return BuildAbyssEye(root);
            if (kind == SkeletonKind.Gargoyle) return BuildGargoyle(root);
            if (kind == SkeletonKind.Mourner) return BuildMourner(root);
            if (kind == SkeletonKind.Unsung) return BuildUnsung(root);
            if (kind == SkeletonKind.Entling) return BuildEntling(root);
            if (kind == SkeletonKind.Slime) return BuildSlime(root);
            if (kind == SkeletonKind.AbyssalSplitter) return BuildAbyssalSplitter(root);
            bool king = kind == SkeletonKind.King;
            float s = king ? 1.75f : kind == SkeletonKind.Gravewarden ? 2.0f : kind == SkeletonKind.Lich ? 1.45f : kind == SkeletonKind.Cardinal ? 1.7f : kind == SkeletonKind.Reliquary ? 1.75f : kind == SkeletonKind.Stalker ? 1.55f
                : kind == SkeletonKind.Brute ? 1.45f : kind == SkeletonKind.ChainWarden ? 1.4f : kind == SkeletonKind.Plaguebearer ? 1.15f : kind == SkeletonKind.Ghoul ? 0.92f : kind == SkeletonKind.Necromancer ? 1.05f : 1f;

            var visual = MeshKit.Pivot(root, "SkeletonVisual", Vector3.zero);
            visual.localScale = Vector3.one * s;
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = king ? new Color(0.4f, 0.75f, 1f)
                : kind == SkeletonKind.Gravewarden ? new Color(1f, 0.55f, 0.15f)
                : kind == SkeletonKind.Lich ? new Color(0.3f, 1f, 0.7f)
                : kind == SkeletonKind.Cardinal ? new Color(0.8f, 0.55f, 0.22f)
                : kind == SkeletonKind.Reliquary ? new Color(1f, 0.82f, 0.4f)
                : kind == SkeletonKind.Ghoul || kind == SkeletonKind.Plaguebearer ? new Color(0.6f, 1f, 0.2f)
                : kind == SkeletonKind.FrostWight ? new Color(0.55f, 0.85f, 1f)
                : kind == SkeletonKind.Hexer ? new Color(0.7f, 0.3f, 1f)
                : kind == SkeletonKind.Orbweaver ? new Color(1f, 0.62f, 0.2f)
                : kind == SkeletonKind.ChoirAcolyte ? new Color(1f, 0.82f, 0.4f)
                : kind == SkeletonKind.BonePiper ? new Color(0.4f, 1f, 0.9f)
                : kind == SkeletonKind.Cantor || kind == SkeletonKind.Bellringer ? new Color(0.78f, 0.78f, 1f)
                : kind == SkeletonKind.RimeMagus ? new Color(0.65f, 0.92f, 1f)
                : kind == SkeletonKind.InkLamprey ? new Color(0.6f, 0.4f, 0.95f)
                : kind == SkeletonKind.WitheringHag ? new Color(0.62f, 0.9f, 0.25f)
                : kind == SkeletonKind.Necromancer ? new Color(0.75f, 0.35f, 1f)
                : kind == SkeletonKind.Brute ? new Color(1f, 0.4f, 0.1f)
                : new Color(1f, 0.25f, 0.1f);

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, HipHeight, 0f));
            BuildPelvis(rig.Hips);
            BuildBoneLegs(rig);

            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);
            BuildRibcage(rig.Torso);
            rig.Head = MeshKit.Pivot(rig.Torso, "Head", new Vector3(0f, 0.66f, 0f));
            BuildSpine(rig.Torso, rig.Head);
            BuildSkull(rig.Head);

            var eyeL = MeshKit.Part(rig.Head, "EyeL", MeshKit.Ball(0.012f, 6, 4), Mat.Glow, new Vector3(-0.045f, 0.128f, 0.118f));
            var eyeR = MeshKit.Part(rig.Head, "EyeR", MeshKit.Ball(0.012f, 6, 4), Mat.Glow, new Vector3(0.045f, 0.128f, 0.118f));

            rig.ArmR = BuildBoneArm(rig.Torso, "ArmR", 1f);
            rig.ArmL = BuildBoneArm(rig.Torso, "ArmL", -1f);

            var grip = MeshKit.Pivot(rig.ArmR, "Grip", new Vector3(0f, -0.6f, 0f), new Vector3(80f, 0f, 0f));

            if (king)
            {
                DressKing(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>());
            }
            else if (kind == SkeletonKind.Hoarder)
            {
                BuildHoarder(rig);
            }
            else if (kind == SkeletonKind.Shieldbearer)
            {
                DressShieldbearer(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>());
            }
            else if (kind == SkeletonKind.Gravewarden)
            {
                BuildGravewarden(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>());

                WeakPoint.Add(rig.Torso, new Vector3(0f, 0.45f, -0.22f), 0.1f, new Color(1f, 0.55f, 0.2f));
            }
            else if (kind == SkeletonKind.Cardinal)
            {
                BuildLich(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), new Color(0.42f, 0.05f, 0.08f), new Color(1f, 0.8f, 0.35f), false);
                DressCardinal(rig);
            }
            else if (kind == SkeletonKind.Lich)
            {
                BuildLich(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), new Color(0.2f, 0.36f, 0.34f), new Color(0.3f, 1f, 0.7f), true);

                var lichHood = rig.Head.Find("Hood");
                if (lichHood != null) Object.DestroyImmediate(lichHood.gameObject);
            }
            else if (kind == SkeletonKind.Necromancer)
            {
                BuildLich(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), new Color(0.24f, 0.12f, 0.3f), new Color(0.75f, 0.35f, 1f), false);
                DressNecromancer(rig);
            }
            else if (kind == SkeletonKind.Plaguebearer)
            {
                BuildGhoul(rig);
                foreach (var r in rig.GetComponentsInChildren<Renderer>())
                    if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("Bone")) ArtLibrary.Tint(r, new Color(0.45f, 0.6f, 0.32f));
                DressPlaguebearer(rig);
            }
            else if (kind == SkeletonKind.FrostWight)
            {
                BuildFrostWight(rig, grip);
            }
            else if (kind == SkeletonKind.Hexer)
            {
                BuildLich(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), new Color(0.14f, 0.2f, 0.1f), new Color(0.65f, 0.25f, 0.95f), false);
                DressHexer(rig);
            }
            else if (kind == SkeletonKind.Orbweaver)
            {
                BuildLich(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), new Color(0.24f, 0.13f, 0.08f), new Color(1f, 0.62f, 0.2f), false);
                DressOrbweaver(rig);
            }
            else if (kind == SkeletonKind.ChoirAcolyte)
            {
                BuildLich(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), new Color(0.62f, 0.58f, 0.48f), new Color(1f, 0.82f, 0.4f), false);
                DressChoir(rig);
            }
            else if (kind == SkeletonKind.RimeMagus)
            {
                BuildLich(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), new Color(0.42f, 0.55f, 0.68f), new Color(0.65f, 0.92f, 1f), false);
                DressRime(rig);
            }
            else if (kind == SkeletonKind.InkLamprey)
            {
                BuildLich(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), new Color(0.06f, 0.07f, 0.09f), new Color(0.6f, 0.4f, 0.95f), false);
                DressInk(rig);
            }
            else if (kind == SkeletonKind.WitheringHag)
            {
                BuildLich(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), new Color(0.22f, 0.27f, 0.16f), new Color(0.62f, 0.9f, 0.25f), false);
                DressHag(rig);
            }
            else if (kind == SkeletonKind.Bellringer)
            {
                BuildLich(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), new Color(0.28f, 0.19f, 0.14f), new Color(0.78f, 0.78f, 1f), false);
                DressBellringer(rig);
            }
            else if (kind == SkeletonKind.Cantor)
            {
                BuildLich(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), new Color(0.22f, 0.22f, 0.27f), new Color(0.78f, 0.78f, 1f), false);
                DressCantor(rig);
            }
            else if (kind == SkeletonKind.BonePiper)
            {
                BuildBonePiper(rig);
            }
            else if (kind == SkeletonKind.SirenHusk)
            {
                BuildSirenHusk(rig);
            }
            else if (kind == SkeletonKind.StandardBearer)
            {
                BuildStandardBearer(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>());
            }
            else if (kind == SkeletonKind.Lanternwight)
            {
                BuildLanternwight(rig, grip);
            }
            else if (kind == SkeletonKind.ChainWarden)
            {
                BuildChainWarden(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>());
            }
            else if (kind == SkeletonKind.Stalker)
            {
                BuildStalker(rig);
            }
            else if (kind == SkeletonKind.Reliquary)
            {
                BuildReliquary(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>());
            }
            else if (kind == SkeletonKind.Flagellant)
            {
                BuildFlagellant(rig, grip);
            }
            else if (kind == SkeletonKind.Ghoul)
            {
                BuildGhoul(rig);
            }
            else if (kind == SkeletonKind.Brute)
            {
                BuildBrute(rig, grip, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>());

                WeakPoint.Add(rig.Torso, new Vector3(0f, 0.4f, -0.24f), 0.13f);
            }
            else if (kind == CharacterArt.SkeletonKind.Archer)
            {
                DressArcher(rig, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>());
            }
            else
            {
                rig.GlowRenderers = new[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };
                DressWarrior(rig, grip, new System.Random(SkeletonVariant));
                rig.StrideLength = 1.2f;
            }

            return rig;
        }

        private static void TintLegs(HumanoidRig rig, Color legs, Color boots)
        {
            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                if (leg == null) continue;
                foreach (var r in leg.GetComponentsInChildren<Renderer>())
                {
                    var n = r.gameObject.name;
                    if (n == "Thigh") ArtLibrary.Tint(r, legs);
                    else if (n == "Boot" || n == "Toe" || n == "BootCuff") ArtLibrary.Tint(r, boots);
                }
            }
        }
    }
}
