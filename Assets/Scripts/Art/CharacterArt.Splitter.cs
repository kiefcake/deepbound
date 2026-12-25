using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color SplitterFlesh = new Color(0.1f, 0.06f, 0.17f);

        private static Vector3 SplitterLobe(Vector3 p, float side)
        {
            float a = Mathf.Atan2(p.z, p.x * side);
            float knob = 0.06f * Mathf.Sin(a * 4f + p.y * 9f) + 0.04f * Mathf.Sin(a * 9f - p.y * 14f + side);
            float inner = Mathf.Clamp01(-p.x * side / 0.5f);
            p *= 1f + knob * (1f - inner);
            p.x += side * inner * inner * 0.1f;
            p.y = Mathf.Max(p.y, -0.6f);
            return p;
        }

        private static HumanoidRig BuildAbyssalSplitter(Transform root)
        {
            var visual = MeshKit.Pivot(root, "SplitterVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = VoidViolet;
            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.78f, 0f));
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", new Vector3(0f, -0.78f, 0f));
            rig.LegL = MeshKit.Pivot(rig.Hips, "LegL", new Vector3(-0.3f, -0.6f, 0f));
            rig.LegR = MeshKit.Pivot(rig.Hips, "LegR", new Vector3(0.3f, -0.6f, 0f));
            var t = rig.Torso;
            var glows = new List<Renderer>();

            foreach (float side in BothSides)
            {
                var tint = SplitterFlesh * (side > 0f ? 1f : 1.2f);
                BeastKit.Put(t, "Lobe", BeastKit.Blob("splitterLobe" + side, new Vector3(0.5f, 0.62f, 0.56f), 22, 14, p => SplitterLobe(p, side)), Mat.Voidstone, tint, new Vector3(side * 0.36f, 0.6f, 0f));
                for (int k = 0; k < 4; k++)
                {
                    float lat = -20f + k * 22f;
                    float lon = side * (60f + 25f * Hash01(k + (side > 0 ? 10 : 20)));
                    var at = BeastKit.ShellPoint(new Vector3(0.5f, 0.62f, 0.56f), lat, lon) + new Vector3(side * 0.36f, 0.6f, 0f);
                    BeastKit.Put(t, "Lobe", BeastKit.Blob("splitterBoil", new Vector3(0.11f, 0.09f, 0.11f), 10, 6), Mat.Voidstone, tint * 1.1f, at, new Vector3(0f, lon, 0f));
                }
                for (int c = 0; c < 4; c++)
                {
                    float lon = side * (40f + c * 28f);
                    var path = BeastKit.Meridian(new Vector3(0.5f, 0.62f, 0.56f), lon, -30f + 12f * Hash01(c), 40f + 15f * Hash01(c + 5), 7, 0.012f);
                    for (int q = 0; q < path.Length; q++) path[q] += new Vector3(side * 0.36f, 0.6f, 0f) + Vector3.right * side * 0.02f * Mathf.Sin(q * 2.1f + c);
                    BeastKit.Lit(t, "Crack", BeastKit.Sweep("splitterCrack" + side + c, path, BeastKit.Taper(7, 0.012f, 0.004f), BeastKit.Taper(7, 0.012f, 0.004f), 4), VoidViolet * 0.35f, Vector3.zero);
                }
                for (int i = 0; i < 3; i++)
                {
                    var at = new Vector3(side * (0.32f + i * 0.08f), 1.02f - i * 0.1f, -0.3f - i * 0.04f);
                    var dir = new Vector3(side * 0.35f, 0.7f, -0.6f).normalized;
                    BeastKit.Put(t, "Spike", BeastKit.Horn(0.42f + 0.14f * (i % 2), 0.065f, -25f, side * 10f, 3, 6, 7), Mat.Obsidian, SplitterFlesh * 1.6f, at, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
                }
            }

            var seamFront = new Vector3[11];
            var seamBack = new Vector3[11];
            for (int i = 0; i < seamFront.Length; i++)
            {
                float y = 0.12f + i * 0.1f;
                float x = (i % 2 == 0 ? 1f : -1f) * 0.025f;
                float z = 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((y - 0.6f) / 0.66f, 2f)));
                seamFront[i] = new Vector3(x, y, z);
                seamBack[i] = new Vector3(-x, y, -z);
            }
            BeastKit.Lit(t, "Seam", BeastKit.Sweep("splitterSeamF", seamFront, BeastKit.Fill(11, 0.018f), BeastKit.Fill(11, 0.03f), 5), VoidViolet * 0.45f, Vector3.zero);
            BeastKit.Lit(t, "SeamBack", BeastKit.Sweep("splitterSeamB", seamBack, BeastKit.Fill(11, 0.018f), BeastKit.Fill(11, 0.03f), 5), VoidViolet * 0.45f, Vector3.zero);
            for (int i = 1; i < 10; i += 2)
                foreach (float z in new[] { 1f, -1f })
                {
                    var mid = z > 0 ? seamFront[i] : seamBack[i];
                    var a = mid + new Vector3(-0.08f, 0.02f, -z * 0.02f);
                    var b = mid + new Vector3(0.08f, -0.03f, -z * 0.02f);
                    BeastKit.Put(t, "Sinew", BeastKit.Sweep("splitterSinew" + i + z, BeastKit.Curve(5, a, mid + new Vector3(0f, -0.03f, z * 0.03f), b), BeastKit.Taper(5, 0.012f, 0.012f), BeastKit.Taper(5, 0.008f, 0.008f), 4), Mat.Leather, new Color(0.32f, 0.12f, 0.3f), Vector3.zero);
                }

            var weak = WeakPoint.Add(t, new Vector3(0f, 0.7f, 0.52f), 0.12f, VoidViolet * 0.45f);
            weak.GetComponent<MeshFilter>().sharedMesh = BeastKit.Blob("splitterHeart", new Vector3(0.02f, 0.06f, 0.018f), 10, 7, p => { p.x *= 1f + 0.4f * Mathf.Sin(p.y * 60f); return p; });

            rig.Head = MeshKit.Pivot(t, "Head", new Vector3(0f, 0.92f, 0.42f));
            foreach (float side in BothSides)
            {
                var jaw = new Vector3[6];
                for (int i = 0; i < jaw.Length; i++) jaw[i] = new Vector3(side * 0.07f, 0.1f - i * 0.07f, 0.04f - i * 0.012f);
                BeastKit.Put(rig.Head, "Maw", BeastKit.Sweep("splitterLip" + side, jaw, BeastKit.Fill(6, 0.03f), BeastKit.Fill(6, 0.022f), 5), Mat.Leather, new Color(0.24f, 0.08f, 0.2f), Vector3.zero);
                for (int i = 0; i < 6; i++)
                    BeastKit.Put(rig.Head, "Tooth", BeastKit.Claw(0.045f + 0.015f * (i % 2), 0.008f, 10f, 0.7f, 4, 3), Mat.Bone, new Color(0.7f, 0.64f, 0.72f), jaw[i] + new Vector3(-side * 0.015f, 0f, 0.012f), new Vector3(0f, 0f, side * 90f));
            }
            BeastKit.Put(rig.Head, "Gullet", BeastKit.Blob("splitterGullet", new Vector3(0.05f, 0.2f, 0.04f), 8, 6), Mat.Dark, new Color(0.05f, 0.02f, 0.06f), new Vector3(0f, -0.08f, -0.005f));
            for (int i = 0; i < 5; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                float r = 0.03f + (i == 0 ? 0.02f : 0f);
                var at = new Vector3(s * (0.12f + i * 0.04f), 0.14f - i * 0.06f, 0.03f - i * 0.025f);
                var eye = BeastKit.Lit(rig.Head, "Eye", BeastKit.Ball(r, 10, 7), VoidViolet * 0.9f, at);
                glows.Add(eye);
                BeastKit.Put(rig.Head, "EyeLid", BeastKit.Shell("splitterLid", Vector3.one * 1.25f, 15f, 90f, 0f, 360f, 0.2f, 12, 4), Mat.Voidstone, SplitterFlesh * 1.4f, at, new Vector3(-28f, s * 20f, 0f), Vector3.one * r);
                BeastKit.Put(rig.Head, "EyeLid", BeastKit.Shell("splitterLid", Vector3.one * 1.25f, 15f, 90f, 0f, 360f, 0.2f, 12, 4), Mat.Voidstone, SplitterFlesh * 1.4f, at, new Vector3(208f, s * 20f, 0f), Vector3.one * r);
            }

            rig.ArmL = MeshKit.Pivot(t, "ArmL", new Vector3(-0.72f, 0.7f, 0f));
            rig.ArmR = MeshKit.Pivot(t, "ArmR", new Vector3(0.72f, 0.7f, 0f));
            foreach (var limb in new[] { rig.ArmL, rig.ArmR, rig.LegL, rig.LegR })
            {
                bool leg = limb == rig.LegL || limb == rig.LegR;
                float s = limb == rig.ArmL || limb == rig.LegL ? -1f : 1f;
                float len = leg ? 0.62f : 0.74f;
                var pts = BeastKit.Curve(10, new Vector3(-s * 0.06f, 0.04f, 0f), new Vector3(s * 0.08f, -len * 0.4f, leg ? 0f : 0.08f), new Vector3(s * (leg ? 0.04f : 0.02f), -len, leg ? 0.06f : 0.16f));
                var r = BeastKit.Taper(10, leg ? 0.16f : 0.13f, 0.025f, 0.85f);
                BeastKit.Put(limb, "Tendril", BeastKit.Sweep("splitterLimb" + (leg ? "L" : "A") + s, pts, r, r, 8), Mat.Voidstone, SplitterFlesh * 1.3f, Vector3.zero);
                for (int k = 2; k < 8; k += 2)
                    BeastKit.Put(limb, "Tendril", BeastKit.Sweep("splitterRing" + (leg ? "L" : "A") + k, BeastKit.Ellipse(Vector3.zero, Vector3.right * r[k], Vector3.forward * r[k], 10), BeastKit.Fill(10, 0.012f), BeastKit.Fill(10, 0.012f), 4, null, false, true), Mat.Voidstone, SplitterFlesh * 1.7f, pts[k]);
                BeastKit.Put(limb, "Hook", BeastKit.Claw(leg ? 0.12f : 0.2f, 0.03f, 40f, 0.7f, 5, 5), Mat.Obsidian, SplitterFlesh * 1.8f, pts[9], new Vector3(180f, 0f, 0f));
            }

            rig.GlowRenderers = glows.ToArray();
            rig.StrideLength = 0.6f;
            rig.Soft = true;
            return rig;
        }
    }
}
