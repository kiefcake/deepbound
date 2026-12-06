using System.Collections.Generic;
using UnityEngine;
using static Deepbound.Art.Dressing;

namespace Deepbound.Art
{
    public static class ActGarb
    {
        private static readonly float[] Sides = { -1f, 1f };

        private static readonly Color DrownedBone = new Color(0.58f, 0.65f, 0.57f), CourtBone = new Color(0.8f, 0.72f, 0.55f),
            AshBone = new Color(0.88f, 0.86f, 0.8f), VoidBone = new Color(0.72f, 0.7f, 0.8f),
            Weed = new Color(0.16f, 0.3f, 0.18f), Shell = new Color(0.78f, 0.76f, 0.68f), Verdigris = new Color(0.36f, 0.5f, 0.42f),
            Rust = new Color(0.5f, 0.33f, 0.22f), Iron = new Color(0.3f, 0.29f, 0.31f), Rotwood = new Color(0.34f, 0.27f, 0.2f), Ebony = new Color(0.16f, 0.12f, 0.1f),
            Velvet = new Color(0.42f, 0.07f, 0.1f), Tarnish = new Color(0.82f, 0.66f, 0.38f), Brass = new Color(0.62f, 0.46f, 0.24f),
            Linen = new Color(0.86f, 0.83f, 0.74f), Parchment = new Color(0.85f, 0.79f, 0.62f), Crimson = new Color(0.55f, 0.06f, 0.07f),
            Rope = new Color(0.6f, 0.5f, 0.35f), Cord = new Color(0.55f, 0.5f, 0.38f), Hide = new Color(0.26f, 0.18f, 0.12f),
            VoidShell = new Color(0.2f, 0.14f, 0.3f), VoidSkin = new Color(0.24f, 0.18f, 0.32f), ClawDark = new Color(0.24f, 0.22f, 0.17f);

        private static readonly Color VoidFire = new Color(0.62f, 0.35f, 1f) * 1.1f,
            HolyFire = new Color(1f, 0.8f, 0.45f) * 0.8f, SeaFire = new Color(0.3f, 1f, 0.8f) * 1.1f;

        public static void Dress(HumanoidRig rig, CharacterArt.SkeletonKind kind, int act, int variant)
        {
            if (rig == null || rig.Head == null || rig.Torso == null || act < 1 || act > 4) return;
            var r = new System.Random(variant * 31 + act);
            switch (kind)
            {
                case CharacterArt.SkeletonKind.Warrior: Warrior(rig, act, r); break;
                case CharacterArt.SkeletonKind.Archer: Archer(rig, act, r); break;
                case CharacterArt.SkeletonKind.Ghoul: Ghoul(rig, act, r); break;
                case CharacterArt.SkeletonKind.Brute: Brute(rig, act, r); break;
                case CharacterArt.SkeletonKind.Shieldbearer: Shieldbearer(rig, act, r); break;
                case CharacterArt.SkeletonKind.Necromancer: Necromancer(rig, act, r); break;
            }
        }

        private static void Warrior(HumanoidRig rig, int act, System.Random r)
        {
            var hat = MeshKit.Pivot(rig.Head, "Garb", Vector3.zero);
            var t = rig.Torso;
            bool kettle = rig.Head.Find("KettleHelm") != null;
            float top = kettle ? 0.33f : rig.Head.Find("BrokenHelm") != null ? 0.29f : 0.27f;
            switch (act)
            {
                case 1:
                    Bones(rig, DrownedBone);
                    Recolour(rig.Head, Verdigris, "KettleHelm", "BrokenHelm");
                    Barnacles(hat, new Vector3(-0.05f, top - 0.05f, -0.06f), new Vector3(-0.4f, 1f, -0.5f), 0.07f, 6, r);
                    foreach (float side in Sides)
                    {
                        Barnacles(t, new Vector3(side * 0.19f, 0.6f, 0f), new Vector3(side * 0.4f, 1f, 0f), 0.06f, 4, r);
                        Kelp(side < 0 ? rig.ArmL : rig.ArmR, new Vector3(side * 0.04f, -0.05f, 0.03f), 0.42f, side * 8f);
                    }
                    Kelp(t, new Vector3(-0.11f, 0.55f, 0.11f), 0.48f, 6f);
                    Kelp(t, new Vector3(0.07f, 0.47f, 0.13f), 0.36f, -5f);
                    Kelp(t, new Vector3(0.13f, 0.42f, -0.1f), 0.44f, 9f);
                    Chain(t, new Vector3(-0.17f, 0.6f, 0.15f), new Vector3(0.16f, 0.06f, 0.16f), 0.024f, Mat.Steel, Rust);
                    Chain(t, new Vector3(-0.17f, 0.6f, -0.15f), new Vector3(0.16f, 0.06f, -0.16f), 0.024f, Mat.Steel, Rust);
                    Starfish(hat, new Vector3(0.095f, 0.17f, 0.08f), new Vector3(0f, 50f, 0f));
                    break;
                case 2:
                    Bones(rig, CourtBone);
                    Recolour(rig.Head, Tarnish, "KettleHelm", "BrokenHelm");
                    var plume = MeshKit.Pivot(hat, "Plume", new Vector3(0f, top - 0.02f, -0.03f), new Vector3(-38f, 0f, 0f));
                    Wear(plume, MeshKit.Ball(0.03f, 8, 6), Mat.Gold, Tarnish, Vector3.zero);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (i - 2) * 11f;
                        Wear(plume, MeshKit.Box(new Vector3(0.045f, 0.3f - Mathf.Abs(i - 2) * 0.04f, 0.012f)), Mat.Cloth, i % 2 == 0 ? Velvet : Velvet * 1.35f,
                            Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.14f, 0f), new Vector3(0f, 0f, a));
                    }
                    Wear(t, MeshKit.Lathe("garbGorget", new[] { new Vector2(0.17f, 0.54f), new Vector2(0.165f, 0.6f), new Vector2(0.11f, 0.66f) }, 10), Mat.Gold, Tarnish, Vector3.zero, default, new Vector3(1f, 1f, 0.85f));
                    GothicKit.Cloak(t, Velvet, 0.85f, 0.14f, Tarnish, tattered: true);
                    break;
                case 3:
                    Bones(rig, AshBone);
                    Strip(t, "Tabard", "TabardBack");
                    foreach (float face in Sides)
                    {
                        var tab = MeshKit.Pivot(t, "Surcoat", new Vector3(0f, 0.18f, face * 0.165f), new Vector3(face * 4f, 0f, 0f));
                        Wear(tab, MeshKit.Box(new Vector3(0.26f, 0.64f, 0.02f)), Mat.Cloth, Linen, Vector3.zero);
                        Wear(tab, MeshKit.Box(new Vector3(0.05f, 0.34f, 0.012f)), Mat.Cloth, Crimson, new Vector3(0f, 0.09f, face * 0.014f));
                        Wear(tab, MeshKit.Box(new Vector3(0.2f, 0.05f, 0.012f)), Mat.Cloth, Crimson, new Vector3(0f, 0.16f, face * 0.014f));
                    }
                    Wear(t, MeshKit.Cylinder(0.19f, 0.19f, 0.035f, 10), Mat.Cloth, Rope, new Vector3(0f, 0.02f, 0f), default, new Vector3(1f, 1f, 0.95f));
                    Wear(t, MeshKit.Box(new Vector3(0.025f, 0.22f, 0.02f)), Mat.Cloth, Rope, new Vector3(0.08f, -0.09f, 0.19f), new Vector3(0f, 0f, 6f));
                    Wear(t, MeshKit.Cylinder(0.035f, 0.035f, 0.012f, 10), Mat.Cloth, Crimson * 0.9f, new Vector3(-0.07f, 0.44f, 0.18f), new Vector3(90f, 0f, 0f));
                    Wear(t, MeshKit.Box(new Vector3(0.028f, 0.15f, 0.004f)), Mat.Cloth, Parchment, new Vector3(-0.085f, 0.36f, 0.19f), new Vector3(0f, 0f, 8f));
                    Wear(t, MeshKit.Box(new Vector3(0.028f, 0.13f, 0.004f)), Mat.Cloth, Parchment, new Vector3(-0.055f, 0.37f, 0.19f), new Vector3(0f, 0f, -5f));
                    var halo = MeshKit.Pivot(hat, "Halo", new Vector3(0f, 0.15f, kettle ? -0.27f : -0.2f), new Vector3(90f, 0f, 0f));
                    Wear(halo, Ring(0.2f, 0.012f), Mat.Gold, Tarnish, Vector3.zero);
                    Glow(halo, Ring(0.17f, 0.005f), HolyFire, Vector3.zero);
                    for (int i = 0; i < 12; i++)
                    {
                        float len = i % 2 == 0 ? 0.07f : 0.045f;
                        Wear(halo, MeshKit.Box(new Vector3(0.012f, 0.006f, len)), Mat.Gold, Tarnish, Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * (0.21f + len * 0.5f), new Vector3(0f, i * 30f, 0f));
                    }
                    break;
                default:
                    Bones(rig, VoidBone);
                    Shard(t, new Vector3(-0.07f, 0.5f, -0.14f), new Vector3(-55f, 0f, 25f), 1.5f, true);
                    Shard(t, new Vector3(0.08f, 0.47f, -0.14f), new Vector3(-60f, 0f, -30f), 1.2f, false);
                    Shard(t, new Vector3(0f, 0.36f, -0.13f), new Vector3(-70f, 0f, 5f), 1.7f, false);
                    Shard(t, new Vector3(-0.1f, 0.26f, -0.12f), new Vector3(-75f, 0f, 35f), 1f, true);
                    Shard(t, new Vector3(0.11f, 0.22f, -0.12f), new Vector3(-80f, 0f, -40f), 1.1f, false);
                    foreach (float side in Sides)
                    {
                        var arm = side < 0 ? rig.ArmL : rig.ArmR;
                        Shard(arm, new Vector3(side * 0.03f, 0.05f, -0.01f), new Vector3(10f, 0f, -side * 28f), 1.1f, side > 0);
                        Shard(arm, new Vector3(side * 0.05f, 0.02f, 0.03f), new Vector3(30f, 0f, -side * 50f), 0.7f, side < 0);
                    }
                    Glow(hat, MeshKit.Box(new Vector3(0.01f, 0.09f, 0.01f)), VoidFire, new Vector3(0.055f, 0.125f, 0.118f), new Vector3(0f, 0f, -15f));
                    break;
            }
        }

        private static void Archer(HumanoidRig rig, int act, System.Random r)
        {
            var hat = MeshKit.Pivot(rig.Head, "Garb", Vector3.zero);
            var t = rig.Torso;
            switch (act)
            {
                case 1:
                    Bones(rig, DrownedBone);
                    Recolour(rig.Head, new Color(0.2f, 0.27f, 0.25f), "Hood");
                    Recolour(t, new Color(0.22f, 0.3f, 0.27f), "Mantle", "Scarf");
                    var net = Net(t, new Vector3(-0.08f, 0.36f, -0.27f), new Vector3(8f, 0f, 0f), 0.28f, 0.44f, 4, 4, 0.03f);
                    for (int i = 0; i < 4; i++)
                        Wear(net, MeshKit.Cylinder(0.022f, 0.022f, 0.045f, 6), Mat.Wood, new Color(0.7f, 0.55f, 0.35f), new Vector3(-0.15f + i * 0.095f, -0.23f, -0.02f), new Vector3(0f, 0f, 90f));
                    var bow = rig.ArmL.Find("BowGrip");
                    if (bow != null)
                    {
                        Barnacles(bow, new Vector3(0f, 0.2f, -0.02f), Vector3.forward, 0.04f, 3, r);
                        Barnacles(bow, new Vector3(0f, -0.24f, -0.03f), Vector3.forward, 0.04f, 3, r);
                    }
                    Fishbone(rig.Hips, new Vector3(0.15f, -0.08f, 0.1f), new Vector3(0f, 0f, 8f));
                    Kelp(t, new Vector3(-0.2f, 0.4f, 0.1f), 0.4f, 5f);
                    break;
                case 2:
                    Bones(rig, CourtBone);
                    Recolour(rig.Head, Velvet, "Hood");
                    Recolour(t, Velvet * 1.15f, "Mantle", "Scarf");
                    var feather = MeshKit.Pivot(hat, "Feather", new Vector3(0.12f, 0.19f, -0.05f), new Vector3(-28f, 0f, -24f));
                    Wear(feather, MeshKit.Box(new Vector3(0.026f, 0.46f, 0.006f)), Mat.Cloth, new Color(0.65f, 0.45f, 0.22f), new Vector3(0f, 0.23f, 0f));
                    for (int i = 0; i < 4; i++)
                        Wear(feather, MeshKit.Box(new Vector3(0.028f, 0.014f, 0.008f)), Mat.Cloth, new Color(0.25f, 0.15f, 0.08f), new Vector3(0f, 0.1f + i * 0.09f, 0f));
                    Strap(t, new Vector3(0.17f, 0.6f, 0.15f), new Vector3(-0.15f, 0.04f, 0.17f), 0.035f, 0.012f, Mat.Leather, Hide);
                    var horn = MeshKit.Pivot(rig.Hips, "HuntingHorn", new Vector3(-0.2f, -0.02f, 0.1f), new Vector3(0f, -20f, 0f));
                    Vector3 prev = Vector3.zero;
                    for (int k = 0; k <= 5; k++)
                    {
                        float a = (200f + k * 28f) * Mathf.Deg2Rad;
                        var p = new Vector3(Mathf.Cos(a) * 0.13f, Mathf.Sin(a) * 0.13f, 0f);
                        if (k > 0) Rod(horn, prev, p, 0.012f + (k - 1) * 0.0046f, 0.012f + k * 0.0046f, Mat.Bone, new Color(0.9f, 0.85f, 0.7f));
                        if (k == 1 || k == 4) Wear(horn, MeshKit.Ball(0.022f + k * 0.003f, 8, 6), Mat.Gold, Tarnish, p, default, new Vector3(1f, 0.5f, 1f));
                        prev = p;
                    }
                    float end = 340f * Mathf.Deg2Rad;
                    Rod(horn, prev, prev + new Vector3(-Mathf.Sin(end), Mathf.Cos(end), 0f) * 0.05f, 0.035f, 0.056f, Mat.Gold, Tarnish, 10);
                    Wear(t, MeshKit.Ball(0.032f, 8, 6), Mat.Gold, Tarnish, new Vector3(0f, 0.58f, 0.18f), default, new Vector3(1f, 1f, 0.5f));
                    break;
                case 3:
                    Bones(rig, AshBone);
                    Recolour(rig.Head, Linen * 0.85f, "Hood");
                    Recolour(t, Linen * 0.95f, "Mantle", "Scarf");
                    foreach (float side in Sides)
                    {
                        Strap(t, new Vector3(side * 0.06f, 0.62f, 0.13f), new Vector3(side * 0.08f, 0.05f, 0.17f), 0.05f, 0.012f, Mat.Cloth, Crimson);
                        Wear(t, MeshKit.Box(new Vector3(0.04f, 0.012f, 0.014f)), Mat.Gold, Tarnish, new Vector3(side * 0.08f, 0.1f, 0.18f));
                    }
                    var bundle = MeshKit.Pivot(t, "Votives", new Vector3(-0.1f, 0.42f, -0.26f), new Vector3(-12f, 0f, 14f));
                    for (int i = 0; i < 3; i++)
                        Candle(bundle, new Vector3(-0.035f + i * 0.035f, 0f, (i % 2) * 0.02f), 0.26f + i * 0.06f);
                    Wear(bundle, MeshKit.Cylinder(0.075f, 0.075f, 0.03f, 8), Mat.Leather, Hide, new Vector3(0f, 0.06f, 0.01f), default, new Vector3(1f, 1f, 0.6f));
                    Wear(bundle, MeshKit.Ball(0.014f, 6, 4), Mat.Cloth, Wax, new Vector3(-0.02f, 0.2f, 0.016f), default, new Vector3(1f, 1.6f, 1f));
                    break;
                default:
                    Bones(rig, VoidBone);
                    Recolour(rig.Head, new Color(0.13f, 0.09f, 0.19f), "Hood");
                    Recolour(t, new Color(0.16f, 0.11f, 0.22f), "Mantle", "Scarf");
                    var spines = new[] { new Vector3(0f, 0.31f, -0.04f), new Vector3(0f, 0.28f, -0.09f), new Vector3(0f, 0.24f, -0.14f), new Vector3(0f, 0.17f, -0.17f) };
                    for (int k = 0; k < spines.Length; k++)
                        Wear(hat, SpineMesh, Mat.Obsidian, VoidShell, spines[k], new Vector3(-40f - k * 20f, 0f, 0f), Vector3.one * (1.25f - k * 0.18f));
                    Glow(hat, MeshKit.Ball(0.022f, 6, 4), VoidFire, new Vector3(0f, 0.205f, 0.13f), default, new Vector3(1f, 0.7f, 0.6f));
                    Strip(t, "Fletch0", "Fletch1", "Fletch2", "Fletch3", "Fletch4", "Fletch5");
                    for (int i = 0; i < 6; i++)
                    {
                        var tip = new Vector3(0.12f + (i % 3) * 0.025f, 0.62f + (i / 3) * 0.03f, -0.24f + (i % 2) * 0.02f);
                        Glow(t, MeshKit.Box(new Vector3(0.012f, 0.1f, 0.04f)), VoidFire * 0.7f, tip + new Vector3(0.05f, 0.18f, -0.02f), new Vector3(-15f, i * 30f, 20f));
                    }
                    break;
            }
        }

        private static void Ghoul(HumanoidRig rig, int act, System.Random r)
        {
            var hat = MeshKit.Pivot(rig.Head, "Garb", Vector3.zero);
            var t = rig.Torso;
            switch (act)
            {
                case 1:
                    Skin(rig, new Color(0.4f, 0.56f, 0.5f), new Color(0.18f, 0.31f, 0.29f), ClawDark);
                    Recolour(rig.Head, Weed, "Hair");
                    foreach (float side in Sides)
                    {
                        Kelp(t, new Vector3(side * 0.15f, 0.6f, 0.08f), 0.34f, -5f);
                        Barnacles(t, new Vector3(side * 0.2f, 0.62f, 0.02f), new Vector3(side * 0.4f, 1f, 0.2f), 0.04f, 4, r);
                    }
                    Kelp(hat, new Vector3(0.03f, -0.07f, 0.1f), 0.18f, -4f);
                    Starfish(t, new Vector3(0.07f, 0.42f, 0.15f), new Vector3(0f, 0f, 15f));
                    var hump = new Vector3(0f, 0.56f, -0.12f);
                    var radii = new Vector3(0.24f, 0.18f, 0.17f);
                    foreach (var d in new[] { new Vector3(0f, 0.5f, -0.85f), new Vector3(-0.6f, 0.45f, -0.65f), new Vector3(0.55f, 0.6f, -0.6f) })
                        Barnacles(t, hump + Vector3.Scale(d.normalized, radii), d, 0.06f, 5, r);
                    foreach (float side in Sides)
                        for (int k = 0; k < 3; k++)
                            Wear(t, MeshKit.Box(new Vector3(0.006f, 0.012f, 0.06f)), Mat.Leather, new Color(0.3f, 0.06f, 0.07f), new Vector3(side * 0.172f, 0.44f + k * 0.035f, 0.03f), new Vector3(0f, side * 12f, 0f));
                    var net = Net(t, new Vector3(0f, 0.3f, -0.21f), new Vector3(-10f, 0f, 0f), 0.26f, 0.3f, 3, 3, 0.02f);
                    Kelp(net, new Vector3(-0.08f, -0.15f, 0f), 0.22f, 5f);
                    Kelp(net, new Vector3(0.09f, -0.15f, 0f), 0.16f, -6f);
                    var hookAt = new Vector3(0.035f, -0.26f, 0.03f);
                    Wear(rig.ArmR, MeshKit.Box(new Vector3(0.006f, 0.05f, 0.006f)), Mat.Steel, Rust, hookAt);
                    Wear(rig.ArmR, MeshKit.Box(new Vector3(0.024f, 0.006f, 0.006f)), Mat.Steel, Rust, hookAt + new Vector3(0.009f, -0.025f, 0f));
                    Wear(rig.ArmR, MeshKit.Box(new Vector3(0.006f, 0.02f, 0.006f)), Mat.Steel, Rust, hookAt + new Vector3(0.02f, -0.016f, 0f));
                    Wear(rig.ArmR, MeshKit.Box(new Vector3(0.003f, 0.2f, 0.003f)), Mat.Cloth, Cord, hookAt + new Vector3(0f, 0.12f, 0.005f), new Vector3(0f, 0f, 10f));
                    break;
                case 2:
                    Skin(rig, new Color(0.62f, 0.6f, 0.48f), new Color(0.36f, 0.32f, 0.24f), ClawDark);
                    Wear(hat, MeshKit.Cylinder(0.13f, 0.125f, 0.05f, 10), Mat.Cloth, Velvet, new Vector3(0f, 0.15f, -0.01f), default, new Vector3(0.95f, 1f, 1.12f));
                    Wear(hat, MeshKit.Ball(0.12f, 10, 8), Mat.Cloth, Velvet, new Vector3(0f, 0.2f, -0.01f), default, new Vector3(0.95f, 0.6f, 1.1f));
                    foreach (float side in Sides)
                    {
                        var col = side < 0 ? Velvet * 1.2f : new Color(0.75f, 0.6f, 0.2f);
                        var pts = new[] { new Vector3(side * 0.07f, 0.25f, -0.01f), new Vector3(side * 0.17f, 0.33f, -0.03f), new Vector3(side * 0.27f, 0.33f, -0.05f), new Vector3(side * 0.33f, 0.25f, -0.06f), new Vector3(side * 0.34f, 0.16f, -0.05f) };
                        for (int k = 1; k < pts.Length; k++) Rod(hat, pts[k - 1], pts[k], 0.048f - (k - 1) * 0.009f, 0.048f - k * 0.009f + 0.002f, Mat.Cloth, col, 8);
                        Wear(hat, MeshKit.Ball(0.028f, 8, 6), Mat.Gold, Tarnish, pts[pts.Length - 1] - new Vector3(0f, 0.03f, 0f));
                    }
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i * 360f / 14f;
                        Wear(t, MeshKit.Box(new Vector3(0.05f, 0.035f, 0.1f)), Mat.Cloth, new Color(0.82f, 0.78f, 0.66f),
                            new Vector3(0f, 0.62f, 0f) + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.15f, new Vector3(i % 2 == 0 ? 20f : -20f, a, 0f));
                    }
                    Chain(t, new Vector3(-0.12f, 0.6f, 0.13f), new Vector3(0f, 0.46f, 0.19f), 0.018f, Mat.Gold, Tarnish);
                    Chain(t, new Vector3(0f, 0.46f, 0.19f), new Vector3(0.12f, 0.6f, 0.13f), 0.018f, Mat.Gold, Tarnish);
                    Wear(t, MeshKit.Cylinder(0.04f, 0.04f, 0.012f, 10), Mat.Gold, Tarnish, new Vector3(0f, 0.42f, 0.19f), new Vector3(90f, 0f, 0f));
                    break;
                case 3:
                    Skin(rig, new Color(0.66f, 0.64f, 0.6f), new Color(0.3f, 0.28f, 0.26f), ClawDark);
                    Recolour(rig.Hips, Linen * 0.8f, "Rags");
                    var crown = MeshKit.Pivot(hat, "Thorns", new Vector3(0f, 0.2f, -0.01f), Vector3.zero);
                    crown.localScale = new Vector3(0.95f, 1f, 1.12f);
                    Wear(crown, Ring(0.12f, 0.012f), Mat.Wood, new Color(0.25f, 0.2f, 0.14f), Vector3.zero);
                    Wear(crown, Ring(0.124f, 0.009f), Mat.Wood, new Color(0.3f, 0.24f, 0.16f), new Vector3(0f, 0.008f, 0f), new Vector3(8f, 0f, 6f));
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 36f + (i % 2) * 10f;
                        Wear(crown, ThornMesh, Mat.Wood, new Color(0.25f, 0.2f, 0.14f), Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.124f, new Vector3(60f + (i % 3) * 8f, a, 0f));
                    }
                    Wear(t, MeshKit.Cylinder(0.11f, 0.11f, 0.06f, 10), Mat.Steel, Iron, new Vector3(0f, 0.57f, 0f));
                    Chain(t, new Vector3(0f, 0.58f, 0.12f), new Vector3(0.02f, 0.3f, 0.2f), 0.022f, Mat.Steel, Iron);
                    foreach (float side in Sides)
                    {
                        var arm = side < 0 ? rig.ArmL : rig.ArmR;
                        for (int k = 0; k < 3; k++)
                            Wear(arm, MeshKit.Cylinder(0.048f, 0.044f, 0.035f, 8), Mat.Cloth, Linen * 0.8f, new Vector3(0f, -0.28f - k * 0.07f, 0f), new Vector3(k * 7f - 7f, 0f, k * 5f));
                        Wear(arm, MeshKit.Box(new Vector3(0.03f, 0.2f, 0.005f)), Mat.Cloth, Linen * 0.72f, new Vector3(side * 0.02f, -0.5f, -0.04f), new Vector3(10f, 0f, -side * 8f));
                    }
                    break;
                default:
                    Skin(rig, new Color(0.5f, 0.46f, 0.58f), new Color(0.22f, 0.18f, 0.3f), new Color(0.16f, 0.12f, 0.22f));
                    Recolour(rig.Head, new Color(0.12f, 0.08f, 0.18f), "Hair");
                    Wear(t, Ring(0.055f, 0.018f), Mat.Leather, new Color(0.3f, 0.1f, 0.15f), new Vector3(0f, 0.56f, -0.28f), new Vector3(90f, 0f, 0f));
                    Glow(t, MeshKit.Ball(0.048f, 10, 8), VoidFire * 0.9f, new Vector3(0f, 0.56f, -0.275f), default, new Vector3(1f, 1f, 0.6f));
                    Wear(t, MeshKit.Ball(0.018f, 6, 4), Mat.Dark, new Color(0.05f, 0.02f, 0.06f), new Vector3(0f, 0.56f, -0.305f), default, new Vector3(1f, 1.4f, 0.6f));
                    Tendril(t, new Vector3(-0.12f, 0.66f, -0.15f), new Vector3(-0.3f, 1f, -0.5f), Vector3.forward, -16f, 5, 0.42f, 0.03f);
                    Tendril(t, new Vector3(0.02f, 0.72f, -0.18f), new Vector3(0.05f, 1f, -0.4f), Vector3.right, -14f, 5, 0.5f, 0.032f);
                    Tendril(t, new Vector3(0.13f, 0.64f, -0.14f), new Vector3(0.35f, 1f, -0.5f), Vector3.forward, 16f, 5, 0.4f, 0.028f);
                    break;
            }
        }

        private static void Brute(HumanoidRig rig, int act, System.Random r)
        {
            var t = rig.Torso;
            var grip = rig.ArmR.Find("Grip");
            switch (act)
            {
                case 1:
                    Bones(rig, new Color(0.55f, 0.6f, 0.52f));
                    if (grip != null)
                    {
                        Strip(grip, "Haft", "Head", "Band", "MaulHead", "HaftWrap0", "HaftWrap1", "HaftWrap2", "HaftWrap3");
                        Anchor(grip, r);
                    }
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * 22.5f * Mathf.Deg2Rad;
                        var at = new Vector3(Mathf.Sin(a) * 0.22f, 0.3f + Mathf.Sin(a) * 0.06f, Mathf.Cos(a) * 0.18f);
                        Link(t, at, new Vector3(Mathf.Cos(a) * 0.22f, Mathf.Cos(a) * 0.06f, -Mathf.Sin(a) * 0.18f), 0.028f, i % 2 == 1, Mat.Steel, Rust);
                    }
                    Chain(t, new Vector3(0.21f, 0.3f, 0.08f), new Vector3(0.23f, -0.15f, 0.13f), 0.028f, Mat.Steel, Rust);
                    foreach (float side in Sides)
                    {
                        var arm = side < 0 ? rig.ArmL : rig.ArmR;
                        Barnacles(arm, new Vector3(side * 0.06f, 0.09f, 0f), new Vector3(side * 0.5f, 1f, 0f), 0.07f, 5, r);
                        Kelp(arm, new Vector3(side * 0.14f, -0.03f, 0.05f), 0.4f, side * 6f);
                    }
                    break;
                case 2:
                    Bones(rig, new Color(0.75f, 0.66f, 0.5f));
                    var th = MeshKit.Pivot(t, "Throne", new Vector3(0f, 0.42f, -0.27f), new Vector3(-8f, 0f, 0f));
                    Wear(th, MeshKit.Box(new Vector3(0.46f, 0.7f, 0.05f)), Mat.Cloth, Velvet, Vector3.zero);
                    for (int i = 0; i < 6; i++)
                        Wear(th, MeshKit.Ball(0.016f, 6, 4), Mat.Gold, Tarnish, new Vector3(-0.12f + (i % 3) * 0.12f, i < 3 ? 0.13f : -0.12f, -0.028f));
                    Wear(th, MeshKit.Box(new Vector3(0.52f, 0.06f, 0.08f)), Mat.Gold, Tarnish, new Vector3(0f, 0.37f, 0f));
                    Wear(th, MeshKit.Box(new Vector3(0.52f, 0.05f, 0.08f)), Mat.Gold, Tarnish, new Vector3(0f, -0.36f, 0f));
                    Wear(th, MeshKit.Cylinder(0.035f, 0.035f, 0.95f, 8), Mat.Wood, Ebony, new Vector3(-0.27f, -0.5f, 0f));
                    Wear(th, MeshKit.Ball(0.05f, 8, 6), Mat.Gold, Tarnish, new Vector3(-0.27f, 0.47f, 0f));
                    Wear(th, CrownPoint, Mat.Gold, Tarnish, new Vector3(-0.27f, 0.51f, 0f), default, new Vector3(1f, 0.9f, 1f));
                    Wear(th, MeshKit.Cylinder(0.035f, 0.032f, 0.78f, 8), Mat.Wood, Ebony, new Vector3(0.27f, -0.5f, 0f));
                    Wear(th, MeshKit.Box(new Vector3(0.022f, 0.08f, 0.018f)), Mat.Wood, Ebony, new Vector3(0.262f, 0.31f, 0.008f), new Vector3(0f, 0f, 14f));
                    Wear(th, MeshKit.Box(new Vector3(0.018f, 0.06f, 0.016f)), Mat.Wood, Ebony, new Vector3(0.282f, 0.3f, -0.01f), new Vector3(0f, 0f, -18f));
                    for (int i = -1; i <= 1; i++)
                    {
                        float h = i == 0 ? 1.6f : 1f;
                        Wear(th, CrownPoint, Mat.Gold, Tarnish, new Vector3(i * 0.09f, 0.4f, 0f), default, new Vector3(1f, h, 1f));
                        Wear(th, MeshKit.Ball(0.018f, 6, 4), Mat.Cloth, Crimson * 1.3f, new Vector3(i * 0.09f, 0.42f + h * 0.1f, 0f));
                    }
                    Wear(th, MeshKit.Box(new Vector3(0.46f, 0.05f, 0.2f)), Mat.Wood, Ebony, new Vector3(0f, -0.4f, -0.12f));
                    foreach (float side in Sides)
                    {
                        Strap(t, new Vector3(side * 0.14f, 0.55f, -0.24f), new Vector3(side * 0.14f, 0.66f, 0f), 0.05f, 0.015f, Mat.Leather, Hide);
                        Strap(t, new Vector3(side * 0.14f, 0.66f, 0f), new Vector3(side * 0.13f, 0.3f, 0.15f), 0.05f, 0.015f, Mat.Leather, Hide);
                        var arm = side < 0 ? rig.ArmL : rig.ArmR;
                        var pad = MeshKit.Pivot(arm, "PadRim", Vector3.zero, new Vector3(0f, 0f, -side * 18f));
                        Wear(pad, MeshKit.Cylinder(0.176f, 0.172f, 0.025f, 8), Mat.Gold, Tarnish, new Vector3(0f, -0.105f, 0f));
                    }
                    break;
                case 3:
                    Bones(rig, AshBone);
                    var slab = MeshKit.Pivot(t, "Slab", new Vector3(0f, 0.36f, -0.3f), new Vector3(-6f, 0f, 0f));
                    var stone = new Color(0.72f, 0.7f, 0.66f);
                    Wear(slab, MeshKit.Box(new Vector3(0.5f, 0.7f, 0.1f)), Mat.Marble, stone, Vector3.zero);
                    Wear(slab, MeshKit.Cylinder(0.25f, 0.25f, 0.1f, 14), Mat.Marble, stone, new Vector3(0f, 0.35f, -0.05f), new Vector3(90f, 0f, 0f));
                    Wear(slab, MeshKit.Box(new Vector3(0.07f, 0.5f, 0.03f)), Mat.Marble, stone * 0.75f, new Vector3(0f, 0.08f, -0.06f));
                    Wear(slab, MeshKit.Box(new Vector3(0.3f, 0.07f, 0.03f)), Mat.Marble, stone * 0.75f, new Vector3(0f, 0.22f, -0.06f));
                    Wear(slab, MeshKit.Box(new Vector3(0.012f, 0.22f, 0.012f)), Mat.Dark, new Color(0.1f, 0.1f, 0.1f), new Vector3(0.16f, -0.18f, -0.052f), new Vector3(0f, 0f, 24f));
                    foreach (float side in Sides)
                    {
                        Chain(t, new Vector3(side * 0.2f, 0.7f, -0.27f), new Vector3(side * 0.15f, 0.66f, 0.02f), 0.024f, Mat.Steel, Iron);
                        Chain(t, new Vector3(side * 0.15f, 0.64f, 0.04f), new Vector3(side * 0.12f, 0.28f, 0.16f), 0.024f, Mat.Steel, Iron);
                        var arm = side < 0 ? rig.ArmL : rig.ArmR;
                        Wear(arm, MeshKit.Ball(0.07f, 8, 6), Mat.Cloth, Wax, new Vector3(side * 0.03f, 0.085f, 0f), default, new Vector3(1f, 0.3f, 1f));
                        Candle(arm, new Vector3(side * 0.02f, 0.09f, 0.04f), 0.14f, 0.022f);
                        Candle(arm, new Vector3(side * 0.06f, 0.07f, -0.03f), 0.09f, 0.02f);
                        Candle(arm, new Vector3(-side * 0.03f, 0.09f, -0.05f), 0.11f, 0.02f);
                    }
                    break;
                default:
                    Bones(rig, VoidBone);
                    Glow(t, MeshKit.Ball(0.07f, 10, 8), VoidFire, new Vector3(0f, 0.4f, 0f));
                    Shard(t, new Vector3(-0.12f, 0.52f, -0.14f), new Vector3(-45f, 0f, 30f), 2.6f, false);
                    Shard(t, new Vector3(0.1f, 0.55f, -0.13f), new Vector3(-40f, 0f, -25f), 2.2f, true);
                    Shard(t, new Vector3(0f, 0.45f, -0.14f), new Vector3(-60f, 0f, 0f), 2.4f, true);
                    Shard(t, new Vector3(-0.08f, 0.32f, -0.13f), new Vector3(-75f, 0f, 30f), 1.6f, false);
                    Shard(t, new Vector3(0.12f, 0.3f, -0.12f), new Vector3(-70f, 0f, -40f), 1.8f, false);
                    Shard(t, new Vector3(0.02f, 0.62f, -0.1f), new Vector3(-20f, 0f, -10f), 1.5f, false);
                    if (grip != null)
                    {
                        Recolour(grip, new Color(0.28f, 0.2f, 0.4f), "Head");
                        for (int i = 0; i < 5; i++)
                        {
                            float a = i * 72f;
                            Shard(grip, new Vector3(0f, 0.85f, 0f) + Quaternion.Euler(0f, a, 0f) * new Vector3(0.12f, 0.04f, 0f), new Vector3(0f, a, -60f), 0.9f, i % 2 == 0);
                        }
                    }
                    foreach (float side in Sides)
                        Shard(side < 0 ? rig.ArmL : rig.ArmR, new Vector3(side * 0.08f, 0.08f, 0f), new Vector3(0f, 0f, -side * 40f), 1.3f, true);
                    break;
            }
        }

        private static void Shieldbearer(HumanoidRig rig, int act, System.Random r)
        {
            var hat = MeshKit.Pivot(rig.Head, "Garb", Vector3.zero);
            var shield = Seek(rig.transform, "TowerShield");
            var grip = rig.ArmR.Find("Grip");
            switch (act)
            {
                case 1:
                    Bones(rig, DrownedBone);
                    Recolour(rig.Head, Verdigris, "Helm");
                    Barnacles(hat, new Vector3(0.05f, 0.25f, -0.04f), new Vector3(0.3f, 1f, -0.3f), 0.06f, 5, r);
                    if (shield != null)
                    {
                        Strip(shield, "SigilV", "SigilH", "Boss");
                        for (int i = 0; i < 4; i++)
                            Wear(shield, MeshKit.Box(new Vector3(0.125f, 1f, 0.02f)), Mat.Wood, i % 2 == 0 ? Rotwood : Rotwood * 1.15f, new Vector3(-0.195f + i * 0.13f, 0f, 0.032f));
                        foreach (float y in Sides)
                            Wear(shield, MeshKit.Box(new Vector3(0.56f, 0.05f, 0.03f)), Mat.Steel, Rust, new Vector3(0f, y * 0.35f, 0.044f));
                        Wear(shield, Ring(0.1f, 0.022f), Mat.Gold, Brass, new Vector3(0f, 0.08f, 0.05f), new Vector3(90f, 0f, 0f));
                        Glow(shield, MeshKit.Cylinder(0.09f, 0.09f, 0.01f, 14), SeaFire * 0.55f, new Vector3(0f, 0.08f, 0.04f), new Vector3(90f, 0f, 0f));
                        for (int i = 0; i < 8; i++)
                            Wear(shield, MeshKit.Ball(0.012f, 6, 4), Mat.Gold, Brass, new Vector3(0f, 0.08f, 0.066f) + Quaternion.Euler(0f, 0f, i * 45f) * Vector3.up * 0.128f);
                        Barnacles(shield, new Vector3(0.15f, -0.3f, 0.04f), Vector3.forward, 0.1f, 6, r);
                        Barnacles(shield, new Vector3(-0.18f, 0.4f, 0.04f), Vector3.forward, 0.07f, 4, r);
                        Kelp(shield, new Vector3(-0.1f, -0.5f, 0.04f), 0.3f, 4f);
                        Kelp(shield, new Vector3(0.12f, -0.5f, 0.03f), 0.22f, -6f);
                    }
                    if (grip != null)
                    {
                        foreach (float side in Sides)
                            Wear(grip, ThornMesh, Mat.Steel, Rust, new Vector3(side * 0.03f, 1.02f, 0f), new Vector3(0f, 0f, 180f + side * 35f), new Vector3(1.6f, 1.6f, 1.6f));
                        for (int k = 0; k < 3; k++)
                            Wear(grip, MeshKit.Cylinder(0.03f, 0.03f, 0.022f, 6), Mat.Cloth, Rope, new Vector3(0f, 0.84f + k * 0.03f, 0f));
                    }
                    break;
                case 2:
                    Bones(rig, CourtBone);
                    Wear(hat, MeshKit.Cylinder(0.152f, 0.152f, 0.025f, 10), Mat.Gold, Tarnish, new Vector3(0f, 0.13f, 0f));
                    Wear(hat, MeshKit.Box(new Vector3(0.025f, 0.09f, 0.3f)), Mat.Cloth, Velvet, new Vector3(0f, 0.3f, -0.01f));
                    Strap(hat, new Vector3(0f, 0.31f, -0.15f), new Vector3(0f, 0.04f, -0.28f), 0.035f, 0.03f, Mat.Cloth, Velvet * 0.8f);
                    if (shield != null)
                    {
                        Strip(shield, "SigilV", "SigilH");
                        Recolour(shield, Velvet * 1.2f, "Face");
                        foreach (float s in Sides)
                        {
                            Wear(shield, MeshKit.Box(new Vector3(0.5f, 0.035f, 0.012f)), Mat.Gold, Tarnish, new Vector3(0f, s * 0.47f, 0.03f));
                            Wear(shield, MeshKit.Box(new Vector3(0.035f, 0.97f, 0.012f)), Mat.Gold, Tarnish, new Vector3(s * 0.24f, 0f, 0.03f));
                        }
                        Wear(shield, MeshKit.Box(new Vector3(0.24f, 0.05f, 0.02f)), Mat.Gold, Tarnish, new Vector3(0f, 0.18f, 0.035f));
                        for (int i = -1; i <= 1; i++)
                        {
                            float h = i == 0 ? 1.2f : 0.8f;
                            Wear(shield, CrownPoint, Mat.Gold, Tarnish, new Vector3(i * 0.09f, 0.205f, 0.035f), default, new Vector3(1f, h, 0.5f));
                            Wear(shield, MeshKit.Ball(0.016f, 6, 4), Mat.Cloth, Crimson * 1.3f, new Vector3(i * 0.09f, 0.215f + h * 0.1f, 0.04f));
                        }
                        Wear(shield, MeshKit.Box(new Vector3(0.05f, 0.6f, 0.012f)), Mat.Gold, Tarnish, new Vector3(0f, -0.17f, 0.03f), new Vector3(0f, 0f, 35f));
                    }
                    if (grip != null)
                    {
                        Wear(grip, MeshKit.Box(new Vector3(0.2f, 0.17f, 0.014f)), Mat.Steel, new Color(0.8f, 0.78f, 0.75f), new Vector3(0.1f, 0.93f, 0f), new Vector3(0f, 0f, -6f));
                        Wear(grip, ThornMesh, Mat.Steel, new Color(0.8f, 0.78f, 0.75f), new Vector3(-0.02f, 0.95f, 0f), new Vector3(0f, 0f, 90f), new Vector3(2.2f, 2.2f, 2.2f));
                        Wear(grip, MeshKit.Cylinder(0.03f, 0.03f, 0.04f, 8), Mat.Gold, Tarnish, new Vector3(0f, 0.83f, 0f));
                        Wear(grip, MeshKit.Box(new Vector3(0.03f, 0.12f, 0.03f)), Mat.Cloth, Velvet, new Vector3(0f, 0.76f, 0.03f));
                    }
                    break;
                case 3:
                    Bones(rig, AshBone);
                    Strip(rig.Head, "Helm");
                    var silver = new Color(0.75f, 0.74f, 0.72f);
                    var shell = new Vector3(0.95f, 1f, 1.08f);
                    Wear(rig.Head, MeshKit.Cylinder(0.158f, 0.15f, 0.28f, 12), Mat.Steel, silver, new Vector3(0f, -0.01f, 0f), default, shell);
                    Wear(rig.Head, MeshKit.Cylinder(0.15f, 0.1f, 0.035f, 12), Mat.Steel, silver, new Vector3(0f, 0.27f, 0f), default, shell);
                    Wear(rig.Head, MeshKit.Cylinder(0.162f, 0.162f, 0.025f, 12), Mat.Gold, Tarnish, new Vector3(0f, -0.01f, 0f), default, shell);
                    Wear(rig.Head, MeshKit.Box(new Vector3(0.18f, 0.02f, 0.012f)), Mat.Dark, new Color(0.04f, 0.04f, 0.04f), new Vector3(0f, 0.13f, 0.168f));
                    Wear(rig.Head, MeshKit.Box(new Vector3(0.022f, 0.12f, 0.012f)), Mat.Dark, new Color(0.04f, 0.04f, 0.04f), new Vector3(0f, 0.065f, 0.17f));
                    Wear(rig.Head, MeshKit.Box(new Vector3(0.02f, 0.07f, 0.012f)), Mat.Gold, Tarnish, new Vector3(0f, 0.2f, 0.166f));
                    Wear(rig.Head, MeshKit.Box(new Vector3(0.06f, 0.02f, 0.012f)), Mat.Gold, Tarnish, new Vector3(0f, 0.215f, 0.166f));
                    foreach (float side in Sides)
                    {
                        var eye = rig.Head.Find(side < 0 ? "EyeL" : "EyeR");
                        if (eye != null) eye.localPosition = new Vector3(side * 0.045f, 0.13f, 0.172f);
                    }
                    if (shield != null)
                    {
                        Strip(shield, "SigilV", "SigilH", "Boss");
                        Recolour(shield, new Color(0.82f, 0.8f, 0.74f), "Face");
                        Wear(shield, MeshKit.Ball(0.06f, 8, 6), Mat.Gold, Tarnish, new Vector3(0f, 0.1f, 0.03f), default, new Vector3(1f, 1f, 0.5f));
                        Glow(shield, MeshKit.Cylinder(0.04f, 0.04f, 0.012f, 12), HolyFire, new Vector3(0f, 0.1f, 0.052f), new Vector3(90f, 0f, 0f));
                        for (int i = 0; i < 12; i++)
                        {
                            float a = i * 30f, len = i % 2 == 0 ? 0.2f : 0.13f;
                            var dir = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad), 0f);
                            Wear(shield, MeshKit.Box(new Vector3(0.022f, len, 0.012f)), Mat.Gold, Tarnish, new Vector3(0f, 0.1f, 0.032f) + dir * (0.07f + len * 0.5f), new Vector3(0f, 0f, -a));
                        }
                    }
                    if (grip != null)
                    {
                        Wear(grip, MeshKit.Box(new Vector3(0.006f, 0.12f, 0.16f)), Mat.Cloth, Crimson, new Vector3(0f, 0.88f, -0.09f));
                        Wear(grip, MeshKit.Box(new Vector3(0.006f, 0.045f, 0.1f)), Mat.Cloth, Crimson, new Vector3(0f, 0.92f, -0.2f));
                        Wear(grip, MeshKit.Box(new Vector3(0.006f, 0.045f, 0.1f)), Mat.Cloth, Crimson, new Vector3(0f, 0.84f, -0.2f));
                        Wear(grip, MeshKit.Box(new Vector3(0.008f, 0.1f, 0.02f)), Mat.Cloth, Linen, new Vector3(0f, 0.88f, -0.1f));
                        Wear(grip, MeshKit.Box(new Vector3(0.008f, 0.02f, 0.08f)), Mat.Cloth, Linen, new Vector3(0f, 0.9f, -0.1f));
                    }
                    break;
                default:
                    Bones(rig, VoidBone);
                    Shard(hat, new Vector3(0f, 0.27f, 0.02f), new Vector3(-10f, 0f, 0f), 1.4f, true);
                    Shard(hat, new Vector3(0.05f, 0.25f, -0.04f), new Vector3(-25f, 0f, -25f), 1f, false);
                    Shard(hat, new Vector3(-0.05f, 0.25f, -0.04f), new Vector3(-25f, 0f, 25f), 1f, false);
                    if (shield != null)
                    {
                        Strip(shield, "SigilV", "SigilH");
                        Recolour(shield, new Color(0.16f, 0.12f, 0.22f), "Face");
                        Recolour(shield, new Color(0.22f, 0.16f, 0.3f), "RimTop", "RimBottom", "RimSide");
                        var crack = new[] { new Vector3(-0.1f, 0.42f, 0.028f), new Vector3(0.02f, 0.22f, 0.028f), new Vector3(-0.06f, 0.02f, 0.028f), new Vector3(0.08f, -0.24f, 0.028f), new Vector3(0f, -0.46f, 0.028f) };
                        for (int k = 1; k < crack.Length; k++)
                        {
                            var d = crack[k] - crack[k - 1];
                            Glow(shield, MeshKit.Box(new Vector3(0.014f, d.magnitude + 0.012f, 0.008f)), VoidFire * 0.8f, (crack[k] + crack[k - 1]) * 0.5f, Quaternion.FromToRotation(Vector3.up, d.normalized).eulerAngles);
                        }
                        Shard(shield, new Vector3(-0.18f, 0.54f, 0f), new Vector3(0f, 0f, 20f), 1.6f, true);
                        Shard(shield, new Vector3(-0.05f, 0.55f, 0.01f), new Vector3(5f, 0f, -5f), 2.2f, false);
                        Shard(shield, new Vector3(0.16f, 0.53f, 0f), new Vector3(0f, 0f, -25f), 1.3f, true);
                    }
                    if (grip != null)
                    {
                        Recolour(grip, new Color(0.3f, 0.2f, 0.45f), "Spearhead");
                        Shard(grip, new Vector3(0f, 1.1f, 0f), Vector3.zero, 1.3f, true);
                    }
                    break;
            }
        }

        private static void Necromancer(HumanoidRig rig, int act, System.Random r)
        {
            var hat = MeshKit.Pivot(rig.Head, "Garb", Vector3.zero);
            var t = rig.Torso;
            switch (act)
            {
                case 1:
                    Bones(rig, DrownedBone);
                    Robes(rig, new Color(0.12f, 0.24f, 0.26f), new Color(0.1f, 0.2f, 0.22f), new Color(0.08f, 0.16f, 0.17f));
                    foreach (float side in Sides)
                    {
                        Kelp(hat, new Vector3(side * 0.13f, 0.24f, -0.04f), 0.4f, side * 5f);
                        Barnacles(t, new Vector3(side * 0.22f, 0.48f, 0f), new Vector3(side * 0.6f, 1f, 0f), 0.07f, 5, r);
                    }
                    Kelp(t, new Vector3(-0.2f, 0.38f, 0.12f), 0.35f, 4f);
                    Kelp(t, new Vector3(0.22f, 0.36f, -0.1f), 0.42f, -6f);
                    var lamp = MeshKit.Pivot(rig.ArmL, "DrownedLamp", new Vector3(0f, -0.6f, 0.03f));
                    Chain(lamp, new Vector3(0f, 0f, 0f), new Vector3(0f, -0.09f, 0f), 0.016f, Mat.Steel, Verdigris);
                    Wear(lamp, MeshKit.Cylinder(0.055f, 0.02f, 0.035f, 6), Mat.Steel, Verdigris, new Vector3(0f, -0.135f, 0f));
                    for (int i = 0; i < 4; i++)
                        Wear(lamp, MeshKit.Box(new Vector3(0.01f, 0.12f, 0.01f)), Mat.Steel, Verdigris, new Vector3(0f, -0.195f, 0f) + Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * 0.05f);
                    Wear(lamp, MeshKit.Cylinder(0.055f, 0.055f, 0.02f, 6), Mat.Steel, Verdigris, new Vector3(0f, -0.275f, 0f));
                    Glow(lamp, MeshKit.Ball(0.035f, 8, 6), SeaFire, new Vector3(0f, -0.195f, 0f));
                    Barnacles(lamp, new Vector3(0.03f, -0.27f, 0.02f), new Vector3(0.6f, -1f, 0.4f), 0.02f, 3, r);
                    break;
                case 2:
                    Bones(rig, CourtBone);
                    Robes(rig, Velvet, Velvet * 0.85f, Velvet * 0.7f);
                    Wear(rig.Hips, MeshKit.Cylinder(0.385f, 0.375f, 0.05f, 12), Mat.Gold, Tarnish, new Vector3(0f, -0.92f, 0f));
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (-60f + i * 20f) * Mathf.Deg2Rad;
                        var dir = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
                        var q = Quaternion.LookRotation(dir) * Quaternion.Euler(22f, 0f, 0f);
                        var foot = new Vector3(0f, 0.58f, 0f) + dir * 0.14f;
                        Wear(t, MeshKit.Box(new Vector3(0.085f, 0.4f, 0.014f)), Mat.Cloth, i % 2 == 0 ? Velvet : Velvet * 1.2f, foot + q * new Vector3(0f, 0.2f, 0f), q.eulerAngles);
                        Wear(t, MeshKit.Box(new Vector3(0.09f, 0.02f, 0.022f)), Mat.Gold, Tarnish, foot + q * new Vector3(0f, 0.4f, 0f), q.eulerAngles);
                        Wear(t, MeshKit.Box(new Vector3(0.012f, 0.4f, 0.02f)), Mat.Gold, Tarnish, foot + q * new Vector3(0.045f, 0.2f, 0f), q.eulerAngles);
                    }
                    Chain(t, new Vector3(-0.15f, 0.6f, 0.19f), new Vector3(0f, 0.54f, 0.27f), 0.017f, Mat.Gold, Tarnish);
                    Chain(t, new Vector3(0f, 0.54f, 0.27f), new Vector3(0.15f, 0.6f, 0.19f), 0.017f, Mat.Gold, Tarnish);
                    Wear(t, MeshKit.Cylinder(0.04f, 0.04f, 0.012f, 10), Mat.Gold, Tarnish, new Vector3(0f, 0.53f, 0.27f), new Vector3(90f, 0f, 0f));
                    break;
                case 3:
                    Bones(rig, AshBone);
                    Robes(rig, new Color(0.1f, 0.08f, 0.09f), Crimson * 0.9f, new Color(0.08f, 0.06f, 0.07f));
                    var crown = MeshKit.Pivot(hat, "CandleCrown", new Vector3(0f, 0.31f, -0.02f), Vector3.zero);
                    Wear(crown, Ring(0.09f, 0.015f), Mat.Gold, Tarnish, Vector3.zero);
                    for (int i = 0; i < 5; i++)
                        Candle(crown, Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 0.09f, 0.08f + (i % 3) * 0.025f, 0.017f);
                    var book = MeshKit.Pivot(rig.Hips, "Grimoire", new Vector3(-0.32f, 0.32f, 0.26f), new Vector3(-35f, 25f, 0f));
                    foreach (float side in Sides)
                    {
                        var tilt = new Vector3(0f, 0f, -side * 10f);
                        Wear(book, MeshKit.Box(new Vector3(0.13f, 0.012f, 0.2f)), Mat.Leather, new Color(0.3f, 0.06f, 0.06f), new Vector3(side * 0.07f, 0f, 0f), tilt);
                        Wear(book, MeshKit.Box(new Vector3(0.12f, 0.025f, 0.185f)), Mat.Cloth, Parchment, new Vector3(side * 0.066f, 0.016f, 0f), tilt);
                        Glow(book, MeshKit.Box(new Vector3(0.07f, 0.003f, 0.1f)), new Color(1f, 0.4f, 0.25f) * 0.9f, new Vector3(side * 0.065f, 0.03f, 0f), tilt);
                    }
                    Chain(rig.Hips, new Vector3(-0.15f, 0.08f, 0.15f), new Vector3(-0.31f, 0.3f, 0.24f), 0.016f, Mat.Steel, Iron);
                    break;
                default:
                    Bones(rig, VoidBone);
                    Robes(rig, new Color(0.12f, 0.08f, 0.2f), new Color(0.1f, 0.07f, 0.16f), new Color(0.06f, 0.04f, 0.09f));
                    var halo = MeshKit.Pivot(hat, "ShardHalo", new Vector3(0f, 0.2f, -0.24f), Vector3.zero);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 360f / 7f;
                        Shard(halo, Quaternion.Euler(0f, 0f, -a) * Vector3.up * 0.2f, new Vector3(0f, 0f, -a), 0.9f + (i % 2) * 0.3f, i % 2 == 0);
                    }
                    Glow(hat, MeshKit.Ball(0.024f, 6, 4), VoidFire, new Vector3(0f, 0.205f, 0.13f), default, new Vector3(1f, 0.7f, 0.6f));
                    foreach (float side in Sides)
                    {
                        var arm = side < 0 ? rig.ArmL : rig.ArmR;
                        Tendril(arm, new Vector3(0f, -0.4f, 0.02f), new Vector3(side * 0.3f, -1f, 0.2f), Vector3.forward, side * 14f, 4, 0.3f, 0.018f);
                        Tendril(arm, new Vector3(0f, -0.45f, -0.02f), new Vector3(side * 0.1f, -1f, -0.3f), Vector3.right, 12f, 4, 0.26f, 0.015f);
                    }
                    break;
            }
        }

        private static void Anchor(Transform grip, System.Random r)
        {
            Wear(grip, MeshKit.Cylinder(0.032f, 0.028f, 1.07f, 8), Mat.Steel, Rust, new Vector3(0f, -0.15f, 0f));
            Wear(grip, Ring(0.07f, 0.016f), Mat.Steel, Rust, new Vector3(0f, -0.23f, 0f), new Vector3(0f, 0f, 90f));
            Wear(grip, MeshKit.Box(new Vector3(0.045f, 0.045f, 0.5f)), Mat.Wood, Rotwood, new Vector3(0f, -0.06f, 0f));
            Wear(grip, MeshKit.Ball(0.05f, 8, 6), Mat.Steel, Rust, new Vector3(0f, 0.92f, 0f));
            foreach (float side in Sides)
            {
                var prev = new Vector3(0f, 0.92f, 0f);
                for (int k = 1; k <= 4; k++)
                {
                    float a = k * 22f * Mathf.Deg2Rad;
                    var p = new Vector3(side * Mathf.Sin(a) * 0.3f, 0.92f - (1f - Mathf.Cos(a)) * 0.3f, 0f);
                    Rod(grip, prev, p, 0.036f - k * 0.003f, 0.033f - k * 0.003f, Mat.Steel, Rust, 8);
                    prev = p;
                }
                Wear(grip, MeshKit.Box(new Vector3(0.12f, 0.12f, 0.022f)), Mat.Steel, Rust, prev + new Vector3(side * 0.02f, -0.03f, 0f), new Vector3(0f, 0f, 45f));
            }
            Barnacles(grip, new Vector3(0f, 0.5f, 0.03f), Vector3.forward, 0.05f, 4, r);
            Barnacles(grip, new Vector3(0.1f, 0.88f, 0.03f), Vector3.forward, 0.04f, 3, r);
        }

        private static void Fishbone(Transform p, Vector3 at, Vector3 euler)
        {
            var f = MeshKit.Pivot(p, "Fishbone", at, euler);
            var bone = new Color(0.88f, 0.85f, 0.74f);
            Wear(f, MeshKit.Box(new Vector3(0.004f, 0.05f, 0.004f)), Mat.Cloth, Cord, new Vector3(0f, 0.025f, 0f));
            Wear(f, MeshKit.Box(new Vector3(0.008f, 0.16f, 0.008f)), Mat.Bone, bone, new Vector3(0f, -0.08f, 0f));
            for (int i = 0; i < 5; i++)
                Wear(f, MeshKit.Box(new Vector3(0.05f - i * 0.004f, 0.004f, 0.004f)), Mat.Bone, bone, new Vector3(0f, -0.04f - i * 0.022f, 0f), new Vector3(0f, 0f, 12f));
            Wear(f, MeshKit.Lathe("garbFishHead", new[] { new Vector2(0.022f, 0f), new Vector2(0f, 0.045f) }, 5), Mat.Bone, bone, new Vector3(0f, -0.155f, 0f), new Vector3(180f, 0f, 0f), new Vector3(1f, 1f, 0.5f));
            foreach (float side in Sides)
                Wear(f, MeshKit.Box(new Vector3(0.03f, 0.004f, 0.004f)), Mat.Bone, bone, new Vector3(side * 0.012f, 0.004f, 0f), new Vector3(0f, 0f, side * 40f));
        }

        private static void Starfish(Transform p, Vector3 at, Vector3 euler)
        {
            var s = MeshKit.Pivot(p, "Starfish", at, euler);
            for (int i = 0; i < 5; i++)
                Wear(s, StarArm, Mat.Leather, new Color(0.85f, 0.45f, 0.25f), Vector3.zero, new Vector3(0f, 0f, i * 72f), new Vector3(1f, 1f, 0.45f));
        }

        private static void Skin(HumanoidRig rig, Color skin, Color hide, Color claws)
        {
            Bones(rig, skin);
            Recolour(rig.Torso, hide, "Hide", "Hump", "Gut");
            Recolour(rig.transform, claws, "Claw0", "Claw1", "Claw2");
        }

        private static void Robes(HumanoidRig rig, Color robe, Color mantle, Color hood)
        {
            Recolour(rig.Hips, robe, "Robe");
            Recolour(rig.Torso, mantle, "Mantle");
            Recolour(rig.Head, hood, "Hood");
        }

        private static void Tendril(Transform p, Vector3 at, Vector3 dir, Vector3 curlAxis, float curl, int segments, float length, float radius)
        {
            float step = length / segments;
            dir.Normalize();
            for (int k = 0; k < segments; k++)
            {
                var next = at + dir * step;
                Rod(p, at, next, radius * (1f - (float)k / segments) + 0.004f, radius * (1f - (k + 1f) / segments) + 0.004f, Mat.Leather, VoidSkin, 5);
                at = next;
                dir = Quaternion.AngleAxis(curl, curlAxis) * dir;
            }
            Glow(p, MeshKit.Ball(0.016f, 6, 4), VoidFire, at);
        }

        private static void Kelp(Transform p, Vector3 at, float length, float lean)
        {
            var dir = Vector3.down;
            float seg = length / 3f;
            for (int k = 0; k < 3; k++)
            {
                dir = Quaternion.Euler(lean, 0f, lean * 0.7f) * dir;
                var next = at + dir * seg;
                Wear(p, MeshKit.Box(new Vector3(0.03f - k * 0.007f, seg + 0.01f, 0.006f)), Mat.Cloth, Weed, (at + next) * 0.5f, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
                at = next;
            }
        }

        private static void Barnacles(Transform p, Vector3 at, Vector3 normal, float spread, int count, System.Random r)
        {
            var basis = Quaternion.FromToRotation(Vector3.up, normal.normalized);
            for (int i = 0; i < count; i++)
            {
                float a = Range(r, 0f, Mathf.PI * 2f), d = Mathf.Sqrt((float)r.NextDouble()) * spread;
                var tilt = basis * Quaternion.Euler(Range(r, -18f, 18f), Range(r, 0f, 360f), Range(r, -18f, 18f));
                Wear(p, BarnacleMesh, Mat.Rubble, i % 3 == 0 ? Shell * 0.8f : Shell, at + basis * new Vector3(Mathf.Cos(a) * d, -0.005f, Mathf.Sin(a) * d), tilt.eulerAngles, Vector3.one * Range(r, 0.55f, 1.25f));
            }
        }

        private static Transform Net(Transform p, Vector3 at, Vector3 euler, float w, float h, int cols, int rows, float belly)
        {
            var n = MeshKit.Pivot(p, "Net", at, euler);
            for (int c = 0; c <= cols; c++)
                Wear(n, MeshKit.Box(new Vector3(0.006f, h, 0.006f)), Mat.Cloth, Cord, new Vector3(-w / 2f + w * c / cols, 0f, -belly * Mathf.Sin(Mathf.PI * c / cols)));
            for (int k = 0; k <= rows; k++)
                Wear(n, MeshKit.Box(new Vector3(w, 0.006f, 0.006f)), Mat.Cloth, Cord, new Vector3(0f, -h / 2f + h * k / rows, -belly * 0.6f));
            return n;
        }

        private static void Shard(Transform p, Vector3 at, Vector3 euler, float size, bool lit)
        {
            if (lit) Glow(p, ShardMesh, VoidFire * 0.8f, at, euler, Vector3.one * size);
            else Wear(p, ShardMesh, Mat.Obsidian, VoidShell, at, euler, Vector3.one * size);
        }

        private static void Bones(HumanoidRig rig, Color c)
        {
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
                if (ArtLibrary.Is(r.sharedMaterial, Mat.Bone)) ArtLibrary.Tint(r, c);
        }

        private static void Recolour(Transform root, Color c, params string[] names)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                if (System.Array.IndexOf(names, r.name) >= 0) ArtLibrary.Tint(r, c);
        }

        private static void Strip(Transform root, params string[] names)
        {
            var doomed = new List<GameObject>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && System.Array.IndexOf(names, t.name) >= 0) doomed.Add(t.gameObject);
            foreach (var g in doomed)
                if (g != null) Object.DestroyImmediate(g);
        }

        private static Transform Seek(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static Mesh ShardMesh => MeshKit.Lathe("garbShard", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0.035f), new Vector2(0.022f, 0.15f), new Vector2(0f, 0.21f) }, 4);
        private static Mesh SpineMesh => MeshKit.Lathe("garbSpine", new[] { new Vector2(0.028f, 0f), new Vector2(0.014f, 0.07f), new Vector2(0f, 0.15f) }, 4);
        private static Mesh ThornMesh => Cone("garbThorn", 0.008f, 0.045f);
        private static Mesh CrownPoint => Cone("garbPoint", 0.03f, 0.1f);
        private static Mesh StarArm => Cone("garbStarArm", 0.013f, 0.05f);
        private static Mesh BarnacleMesh => MeshKit.Lathe("garbBarnacle", new[] { new Vector2(0.03f, 0f), new Vector2(0.024f, 0.022f), new Vector2(0.012f, 0.034f), new Vector2(0.006f, 0.026f), new Vector2(0f, 0.02f) }, 6);
    }
}
