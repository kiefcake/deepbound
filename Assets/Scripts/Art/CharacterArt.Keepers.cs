using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        public const string LanternStaffName = "LanternStaff", LanternName = "CagedLantern", ChainLinkName = "ChainLink", LampLightName = "LampLight";
        public const int ChainLinkPoints = 5;
        public const float ChainLinkRadius = 0.5f;

        public static readonly Color LampColor = new Color(1f, 0.82f, 0.45f);
        private static readonly Color WightWax = new Color(0.6f, 0.58f, 0.52f);
        private static readonly Color WightCloth = new Color(0.2f, 0.18f, 0.15f);
        private static readonly Color WardenIron = new Color(0.2f, 0.2f, 0.23f);
        private static readonly Color WardenRust = new Color(0.46f, 0.32f, 0.2f);
        private static readonly Color WardenGlow = new Color(1f, 0.55f, 0.18f);

        public static Transform BuildLantern(Transform parent, string name, Vector3 local, Vector3 euler, bool hitbox)
        {
            var lantern = MeshKit.Pivot(parent, name, local, euler);
            MeshKit.Part(lantern, "Ring", MeshKit.Ball(0.028f, 6, 4), Mat.Steel, new Vector3(0f, 0.02f, 0f));
            MeshKit.Part(lantern, "Cap", MeshKit.Lathe("lanternCap", new[] { new Vector2(0.125f, -0.06f), new Vector2(0.105f, -0.03f), new Vector2(0.04f, 0.03f), new Vector2(0f, 0.06f) }, 8), Mat.Steel, Vector3.zero);
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    MeshKit.Part(lantern, "Bar", MeshKit.Box(new Vector3(0.016f, 0.3f, 0.016f)), Mat.Steel, new Vector3(x * 0.088f, -0.21f, z * 0.088f));
            MeshKit.Part(lantern, "Base", MeshKit.Cylinder(0.11f, 0.085f, 0.04f, 8), Mat.Steel, new Vector3(0f, -0.37f, 0f));
            MeshKit.Part(lantern, "Hoop", MeshKit.Cylinder(0.105f, 0.105f, 0.014f, 8), Mat.Steel, new Vector3(0f, -0.2f, 0f));
            if (hitbox) WeakPoint.Add(lantern, new Vector3(0f, -0.2f, 0f), 0.1f, LampColor);
            else
            {
                var flame = MeshKit.Part(lantern, "Flame", MeshKit.Ball(0.075f, 8, 6), Mat.Glow, new Vector3(0f, -0.2f, 0f));
                ArtLibrary.SetGlow(flame.GetComponent<Renderer>(), LampColor * 1.4f);
                flame.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var light = new GameObject(LampLightName).AddComponent<Light>();
            light.transform.SetParent(lantern, false);
            light.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            light.type = LightType.Point;
            light.color = LampColor;
            light.range = 9f;
            light.intensity = 2.4f;
            light.shadows = LightShadows.None;
            return lantern;
        }

        private static void BuildLanternwight(HumanoidRig rig, Transform grip)
        {
            FleshBody(rig, new FleshLook { Skin = WightWax, Girth = 0.82f, Limb = 0.85f, Reach = 1.08f });
            var wax = WightWax;
            var drip = WightWax * 1.08f;
            var seam = new Color(0.16f, 0.1f, 0.08f);
            var thread = new Color(0.3f, 0.2f, 0.14f);

            Tinted(rig.Hips, "WightRobe", MeshKit.Lathe("wightRobe", new[]
            {
                new Vector2(0.44f, -0.95f), new Vector2(0.34f, -0.55f), new Vector2(0.22f, -0.1f), new Vector2(0.17f, 0.08f),
            }, 9, true, 310f), Mat.Cloth, WightCloth, Vector3.zero, new Vector3(0f, 25f, 0f));
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51f + 14f;
                Tinted(rig.Hips, "Rag", MeshKit.Box(new Vector3(0.09f, 0.3f + (i % 3) * 0.12f, 0.012f)), Mat.Cloth, WightCloth * 0.85f,
                    Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.98f, 0.42f), new Vector3(7f, a, 0f));
            }
            Tinted(rig.Torso, "WightMantle", MeshKit.Lathe("wightMantle", new[]
            {
                new Vector2(0.27f, 0.36f), new Vector2(0.24f, 0.52f), new Vector2(0.14f, 0.6f), new Vector2(0.07f, 0.62f),
            }, 10, true, 300f), Mat.Cloth, WightCloth * 1.2f, Vector3.zero, new Vector3(0f, 30f, 0f), new Vector3(1.05f, 1f, 0.95f));
            for (int i = 0; i < 5; i++)
            {
                float x = -0.1f + i * 0.05f;
                Tinted(rig.Torso, "ChestDrip", MeshKit.Box(new Vector3(0.022f, 0.08f + (i % 3) * 0.05f, 0.02f)), Mat.Bone, drip,
                    new Vector3(x, 0.52f - (i % 3) * 0.03f, 0.115f), new Vector3(-8f, 0f, x * 30f));
            }

            var head = rig.Head;
            Tinted(head, "WaxSkull", MeshKit.Lathe("wightSkull", new[]
            {
                new Vector2(0f, -0.04f), new Vector2(0.1f, -0.02f), new Vector2(0.13f, 0.08f), new Vector2(0.135f, 0.2f), new Vector2(0.115f, 0.3f), new Vector2(0.09f, 0.34f),
            }, 12), Mat.Bone, wax, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(1f, 1f, 1.08f));
            Tinted(head, "WaxPool", MeshKit.Cylinder(0.1f, 0.1f, 0.02f, 12), Mat.Bone, drip, new Vector3(0f, 0.34f, 0f), Vector3.zero, new Vector3(1f, 1f, 1.08f));
            Tinted(head, "Brow", MeshKit.Box(new Vector3(0.21f, 0.035f, 0.05f)), Mat.Bone, wax * 0.94f, new Vector3(0f, 0.2f, 0.115f));
            foreach (float side in new[] { -1f, 1f })
            {
                Tinted(head, "SealedLid", MeshKit.Ball(0.033f, 7, 5), Mat.Bone, wax * 0.9f, new Vector3(side * 0.048f, 0.165f, 0.12f), Vector3.zero, new Vector3(1.3f, 0.65f, 0.6f));
                Tinted(head, "LidSeam", MeshKit.Box(new Vector3(0.058f, 0.006f, 0.01f)), Mat.Dark, seam, new Vector3(side * 0.048f, 0.163f, 0.14f), new Vector3(0f, 0f, side * -8f));
                Tinted(head, "Cheek", MeshKit.Ball(0.04f, 7, 5), Mat.Bone, wax * 0.88f, new Vector3(side * 0.08f, 0.09f, 0.09f), Vector3.zero, new Vector3(0.8f, 1.1f, 0.6f));
            }
            Tinted(head, "Nose", MeshKit.Box(new Vector3(0.028f, 0.05f, 0.03f)), Mat.Bone, wax * 0.95f, new Vector3(0f, 0.12f, 0.135f), new Vector3(-12f, 0f, 0f));
            Tinted(head, "MouthSeam", MeshKit.Box(new Vector3(0.085f, 0.008f, 0.012f)), Mat.Dark, seam, new Vector3(0f, 0.055f, 0.125f));
            for (int i = 0; i < 5; i++)
                Tinted(head, "Stitch", MeshKit.Box(new Vector3(0.005f, 0.032f, 0.008f)), Mat.Leather, thread, new Vector3(-0.034f + i * 0.017f, 0.055f, 0.131f), new Vector3(0f, 0f, i % 2 == 0 ? 12f : -12f));
            for (int i = 0; i < 9; i++)
            {
                float a = (i * 40f + 10f) * Mathf.Deg2Rad;
                float len = 0.05f + (i * 0.037f % 0.09f);
                Tinted(head, "Drip", MeshKit.Lathe("waxDrip", new[] { new Vector2(0.012f, 0f), new Vector2(0.009f, 0.6f), new Vector2(0.013f, 0.85f), new Vector2(0f, 1f) }, 5), Mat.Bone, drip,
                    new Vector3(Mathf.Sin(a) * 0.125f, 0.33f, Mathf.Cos(a) * 0.135f), new Vector3(180f, 0f, 0f), new Vector3(1f, len, 1f));
            }

            var flames = new List<Renderer>();
            var candles = new[] { new Vector3(-0.05f, 0f, 0.03f), new Vector3(0.055f, 0f, 0.025f), new Vector3(-0.02f, 0f, -0.05f), new Vector3(0.035f, 0f, -0.045f) };
            for (int i = 0; i < candles.Length; i++)
            {
                float h = 0.09f + i * 0.025f;
                var at = candles[i] + new Vector3(0f, 0.34f, 0f);
                Tinted(head, "Candle", MeshKit.Cylinder(0.019f, 0.022f, h, 7), Mat.Bone, new Color(0.88f, 0.84f, 0.7f), at, new Vector3(candles[i].z * 60f, 0f, -candles[i].x * 60f));
                var tip = at + new Vector3(-candles[i].x * h * 1.05f, h + 0.02f, candles[i].z * h * 1.05f);
                flames.Add(Lit(head, "CandleFlame", MeshKit.Lathe("candleFlame", new[] { new Vector2(0f, 0f), new Vector2(0.014f, 0.012f), new Vector2(0.009f, 0.03f), new Vector2(0f, 0.05f) }, 6),
                    LampColor * 0.9f, tip).GetComponent<Renderer>());
            }

            var staff = MeshKit.Pivot(grip, LanternStaffName, Vector3.zero, new Vector3(-80f, 0f, 0f));
            MeshKit.Part(staff, "Pole", MeshKit.Cylinder(0.03f, 0.024f, 1.85f, 6), Mat.Wood, new Vector3(0f, -0.7f, 0f));
            MeshKit.Part(staff, "Foot", MeshKit.Cylinder(0.035f, 0.045f, 0.1f, 6), Mat.Steel, new Vector3(0f, -0.7f, 0f));
            MeshKit.Part(staff, "Crook", MeshKit.Box(new Vector3(0.036f, 0.036f, 0.56f)), Mat.Wood, new Vector3(0f, 1.15f, 0.26f));
            MeshKit.Part(staff, "CrookTip", MeshKit.Lathe("crookTip", new[] { new Vector2(0.03f, 0f), new Vector2(0.016f, 0.12f), new Vector2(0f, 0.2f) }, 5), Mat.Steel, new Vector3(0f, 1.15f, 0.53f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 3; i++)
                MeshKit.Part(staff, "Chain", MeshKit.Box(new Vector3(0.018f, 0.04f, 0.012f)), Mat.Steel, new Vector3(0f, 1.1f - i * 0.045f, 0.5f), new Vector3(0f, i * 90f, 0f));
            BuildLantern(staff, LanternName, new Vector3(0f, 0.93f, 0.5f), Vector3.zero, true);

            var taper = MeshKit.Pivot(rig.ArmL, "Taper", new Vector3(0f, -0.66f, 0.04f), new Vector3(70f, 0f, 0f));
            Tinted(taper, "Candle", MeshKit.Cylinder(0.018f, 0.016f, 0.2f, 6), Mat.Bone, new Color(0.85f, 0.8f, 0.66f), Vector3.zero);
            flames.Add(Lit(taper, "Wick", MeshKit.Ball(0.016f, 5, 4), LampColor * 0.6f, new Vector3(0f, 0.21f, 0f)).GetComponent<Renderer>());
            for (int i = 0; i < 3; i++)
            {
                float x = -0.14f + i * 0.14f;
                Lit(rig.Hips, "OilFlask", MeshKit.Cylinder(0.035f, 0.03f, 0.13f, 6), LampColor * 0.28f, new Vector3(x, -0.12f, 0.18f - Mathf.Abs(x) * 0.5f), new Vector3(-6f, 0f, x * 40f));
            }
            Tinted(rig.Torso, "Stoop", MeshKit.Ball(0.12f, 6, 4), Mat.Bone, wax * 0.9f, new Vector3(0f, 0.5f, -0.12f), Vector3.zero, new Vector3(1.4f, 1f, 1.1f));

            rig.GlowColor = LampColor;
            rig.GlowRenderers = flames.ToArray();
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(24f, 4f, -3f),
                Head = new Vector3(-18f, -4f, 3f),
                ArmR = new Vector3(-16f, 0f, 4f),
                ArmL = new Vector3(-20f, 0f, -6f),
                LegR = new Vector3(-5f, 0f, 2f),
                LegL = new Vector3(5f, 0f, -2f),
                Hips = new Vector3(0.012f, -0.03f, 0f),
            };
            rig.StrideLength = 1.05f;
        }

        private static void BuildChainWarden(HumanoidRig rig, Transform grip, Renderer eyeL, Renderer eyeR)
        {
            foreach (var r in rig.GetComponentsInChildren<Renderer>())
                if (ArtLibrary.Is(r.sharedMaterial, Mat.Bone)) ArtLibrary.Tint(r, new Color(0.5f, 0.46f, 0.4f));
            Renderer Iron(GameObject g, float k = 1f) { var r = g.GetComponent<Renderer>(); ArtLibrary.Tint(r, WardenIron * k); return r; }
            Renderer Rusted(GameObject g) { var r = g.GetComponent<Renderer>(); ArtLibrary.Tint(r, WardenRust); return r; }

            var chest = MeshKit.Part(rig.Torso, "WardenChest", MeshKit.Lathe("wardenChest", new[]
            {
                new Vector2(0.2f, -0.02f), new Vector2(0.28f, 0.1f), new Vector2(0.32f, 0.32f), new Vector2(0.3f, 0.5f), new Vector2(0.2f, 0.62f), new Vector2(0.1f, 0.66f),
            }, 12), Mat.Leather, Vector3.zero, Vector3.zero, new Vector3(1.15f, 1f, 0.85f));
            ArtLibrary.Tint(chest.GetComponent<Renderer>(), new Color(0.2f, 0.15f, 0.11f));
            Iron(MeshKit.Part(rig.Torso, "Yoke", MeshKit.Box(new Vector3(0.78f, 0.1f, 0.3f)), Mat.Steel, new Vector3(0f, 0.6f, 0f)));
            Rusted(MeshKit.Part(rig.Torso, "YokeBand", MeshKit.Box(new Vector3(0.8f, 0.03f, 0.32f)), Mat.Steel, new Vector3(0f, 0.55f, 0f)));

            foreach (float side in new[] { -1f, 1f })
            {
                for (int i = 0; i < 9; i++)
                {
                    float u = i / 8f;
                    var at = new Vector3(side * (-0.22f + 0.44f * u), 0.08f + 0.5f * u, 0.255f - 0.02f * Mathf.Sin(u * Mathf.PI));
                    Rusted(MeshKit.Part(rig.Torso, "Link", MeshKit.Box(new Vector3(i % 2 == 0 ? 0.08f : 0.034f, 0.034f, i % 2 == 0 ? 0.034f : 0.08f)), Mat.Steel, at, new Vector3(0f, 0f, side * -48f)));
                }
                for (int i = 0; i < 9; i++)
                {
                    float u = i / 8f;
                    var at = new Vector3(side * (0.22f - 0.44f * u), 0.08f + 0.5f * u, -0.255f);
                    Rusted(MeshKit.Part(rig.Torso, "LinkBack", MeshKit.Box(new Vector3(i % 2 == 0 ? 0.08f : 0.034f, 0.034f, i % 2 == 0 ? 0.034f : 0.08f)), Mat.Steel, at, new Vector3(0f, 0f, side * 48f)));
                }
            }
            Iron(MeshKit.Part(rig.Torso, "ChainBoss", MeshKit.Ball(0.07f, 6, 4), Mat.Steel, new Vector3(0f, 0.34f, 0.27f)));

            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                float s = arm == rig.ArmL ? -1f : 1f;
                Iron(MeshKit.Part(arm, "Pauldron", MeshKit.Ball(0.17f, 8, 6), Mat.Steel, new Vector3(0.05f * s, 0.02f, 0f), Vector3.zero, new Vector3(1.1f, 0.8f, 1f)));
                Rusted(MeshKit.Part(arm, "PauldronRing", MeshKit.Cylinder(0.14f, 0.14f, 0.025f, 8), Mat.Steel, new Vector3(0.08f * s, 0.1f, 0f), new Vector3(0f, 0f, -18f * s)));
                Iron(MeshKit.Part(arm, "Brace", MeshKit.Cylinder(0.12f, 0.1f, 0.3f, 8), Mat.Steel, new Vector3(0f, -0.62f, 0f)), 1.15f);
                Rusted(MeshKit.Part(arm, "BraceBand", MeshKit.Cylinder(0.125f, 0.125f, 0.03f, 8), Mat.Steel, new Vector3(0f, -0.5f, 0f)));
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 40f;
                    Rusted(MeshKit.Part(arm, "Coil", MeshKit.Box(new Vector3(0.05f, 0.034f, 0.034f)), Mat.Steel, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.01f, 0.13f) + new Vector3(0f, -0.3f - i * 0.016f, 0f), new Vector3(0f, a + 90f, i % 2 == 0 ? 0f : 90f)));
                }
            }

            var hand = MeshKit.Pivot(grip, "HookHand", new Vector3(0f, 0.02f, 0f));
            Iron(MeshKit.Part(hand, "Shank", MeshKit.Cylinder(0.034f, 0.026f, 0.5f, 6), Mat.Steel, new Vector3(0f, -0.1f, 0f)));
            Rusted(MeshKit.Part(hand, "Eye", MeshKit.Ball(0.05f, 6, 4), Mat.Steel, new Vector3(0f, -0.1f, 0f)));
            Iron(MeshKit.Part(hand, "Bend", MeshKit.Box(new Vector3(0.04f, 0.04f, 0.2f)), Mat.Steel, new Vector3(0f, 0.4f, 0.08f), new Vector3(-30f, 0f, 0f)));
            Iron(MeshKit.Part(hand, "Point", MeshKit.Lathe("wardenHook", new[] { new Vector2(0.034f, 0f), new Vector2(0.02f, 0.14f), new Vector2(0f, 0.28f) }, 5), Mat.Steel, new Vector3(0f, 0.4f, 0.17f), new Vector3(150f, 0f, 0f)));
            var offHook = MeshKit.Pivot(rig.ArmL, "HookHandL", new Vector3(0f, -0.66f, 0.04f), new Vector3(80f, 0f, 0f));
            Iron(MeshKit.Part(offHook, "Shank", MeshKit.Cylinder(0.034f, 0.026f, 0.46f, 6), Mat.Steel, new Vector3(0f, -0.1f, 0f)));
            Iron(MeshKit.Part(offHook, "Bend", MeshKit.Box(new Vector3(0.04f, 0.04f, 0.2f)), Mat.Steel, new Vector3(0f, 0.36f, 0.08f), new Vector3(-30f, 0f, 0f)));
            Iron(MeshKit.Part(offHook, "Point", MeshKit.Lathe("wardenHook", new[] { new Vector2(0.034f, 0f), new Vector2(0.02f, 0.14f), new Vector2(0f, 0.28f) }, 5), Mat.Steel, new Vector3(0f, 0.36f, 0.17f), new Vector3(150f, 0f, 0f)));

            ArtLibrary.Tint(MeshKit.Part(rig.Hips, "Apron", MeshKit.Box(new Vector3(0.38f, 0.56f, 0.03f)), Mat.Leather, new Vector3(0f, -0.3f, 0.2f), new Vector3(-5f, 0f, 0f)).GetComponent<Renderer>(), new Color(0.16f, 0.11f, 0.08f));
            Rusted(MeshKit.Part(rig.Hips, "Belt", MeshKit.Cylinder(0.23f, 0.23f, 0.07f, 12), Mat.Steel, new Vector3(0f, -0.06f, 0f), Vector3.zero, new Vector3(1.05f, 1f, 0.85f)));
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f;
                Rusted(MeshKit.Part(rig.Hips, "KeyRing", MeshKit.Box(new Vector3(0.04f, 0.03f, 0.03f)), Mat.Steel, new Vector3(-0.2f, -0.2f, 0.06f) + Quaternion.Euler(0f, 0f, a) * new Vector3(0.07f, 0f, 0f), new Vector3(0f, 0f, a + 90f)));
            }
            for (int i = 0; i < 3; i++)
            {
                Iron(MeshKit.Part(rig.Hips, "Key", MeshKit.Box(new Vector3(0.025f, 0.2f, 0.02f)), Mat.Steel, new Vector3(-0.2f + (i - 1) * 0.045f, -0.4f, 0.06f), new Vector3(0f, 0f, (i - 1) * 7f)));
                Iron(MeshKit.Part(rig.Hips, "KeyBit", MeshKit.Box(new Vector3(0.07f, 0.04f, 0.02f)), Mat.Steel, new Vector3(-0.2f + (i - 1) * 0.05f + 0.03f, -0.48f, 0.06f)));
            }

            var helm = MeshKit.Part(rig.Head, "CageHelm", MeshKit.Lathe("wardenHelm", new[]
            {
                new Vector2(0.185f, -0.07f), new Vector2(0.2f, 0.1f), new Vector2(0.185f, 0.24f), new Vector2(0.11f, 0.33f), new Vector2(0f, 0.36f),
            }, 12, true, 250f), Mat.Steel, Vector3.zero, new Vector3(0f, 55f, 0f));
            Iron(helm, 1.2f);
            Rusted(MeshKit.Part(rig.Head, "HelmBand", MeshKit.Cylinder(0.205f, 0.205f, 0.03f, 12), Mat.Steel, new Vector3(0f, 0.1f, 0f)));
            for (int i = -2; i <= 2; i++)
                Iron(MeshKit.Part(rig.Head, "Bar", MeshKit.Box(new Vector3(0.016f, 0.34f, 0.016f)), Mat.Steel, new Vector3(i * 0.05f, 0.1f, 0.19f - Mathf.Abs(i) * 0.012f)));
            Iron(MeshKit.Part(rig.Head, "BarCross", MeshKit.Box(new Vector3(0.28f, 0.016f, 0.016f)), Mat.Steel, new Vector3(0f, 0.18f, 0.185f)));
            Iron(MeshKit.Part(rig.Head, "Crest", MeshKit.Box(new Vector3(0.03f, 0.1f, 0.3f)), Mat.Steel, new Vector3(0f, 0.38f, 0f)));

            for (int i = 0; i < ChainLinkPoints; i++)
            {
                var link = WeakPoint.Add(rig.Torso, new Vector3(0f, 0.4f, 0.3f), ChainLinkRadius, WardenGlow);
                link.name = ChainLinkName + i;
                link.GetComponent<Renderer>().enabled = false;
                link.gameObject.SetActive(false);
            }

            rig.GlowColor = WardenGlow;
            rig.GlowRenderers = new[] { eyeL, eyeR };
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(8f, 0f, 0f),
                Head = new Vector3(-4f, 0f, 0f),
                ArmR = new Vector3(-6f, 0f, 4f),
                ArmL = new Vector3(-6f, 0f, -4f),
                LegR = new Vector3(-3f, 0f, 3f),
                LegL = new Vector3(3f, 0f, -3f),
            };
            rig.StrideLength = 1.15f;
        }
    }
}
