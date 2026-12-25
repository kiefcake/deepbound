using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color AbyssViolet = new Color(0.62f, 0.35f, 1f);
        private static readonly Color AbyssFlesh = new Color(0.36f, 0.24f, 0.3f);
        private static readonly Color AbyssSclera = new Color(0.8f, 0.74f, 0.7f);
        private static readonly Color AbyssVein = new Color(0.55f, 0.08f, 0.1f);

        private static void AbyssTendril(Transform pivot, string key, Vector3 root, Vector3 sway, float length, float girth, int seed)
        {
            const int n = 12;
            var pts = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                float wave = Mathf.Sin(t * 5.5f + seed) * 0.06f * t;
                pts[i] = root + new Vector3(sway.x * t * t + wave, -length * t, sway.z * t * t + wave * 0.6f) + Vector3.forward * (0.1f * t * t * t);
            }
            var r = BeastKit.Taper(n, girth, girth * 0.12f, 0.8f);
            BeastKit.Put(pivot, "Tendril", BeastKit.Sweep("abyssTendril" + key, pts, r, r, 7), Mat.Leather, AbyssFlesh, Vector3.zero);
            for (int i = 2; i < n - 2; i += 2)
            {
                var along = (pts[i + 1] - pts[i - 1]).normalized;
                var inward = Vector3.Cross(along, Vector3.right).normalized;
                BeastKit.Put(pivot, "Sucker", BeastKit.Blob("abyssSucker", new Vector3(0.016f, 0.006f, 0.016f), 8, 3), Mat.Leather, AbyssFlesh * 1.35f, pts[i] + inward * r[i] * 0.9f, Quaternion.FromToRotation(Vector3.up, inward).eulerAngles, Vector3.one * (r[i] / girth + 0.3f));
            }
        }

        private static HumanoidRig BuildAbyssEye(Transform root)
        {
            var visual = MeshKit.Pivot(root, "EyeVisual", Vector3.zero);
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = AbyssViolet * 0.42f;
            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 1.75f, 0f));
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", Vector3.zero);

            rig.LegL = MeshKit.Pivot(rig.Hips, "LegL", new Vector3(-0.15f, -0.35f, 0f));
            rig.LegR = MeshKit.Pivot(rig.Hips, "LegR", new Vector3(0.15f, -0.35f, 0f));
            rig.ArmL = MeshKit.Pivot(rig.Torso, "ArmL", new Vector3(-0.42f, -0.1f, 0f));
            rig.ArmR = MeshKit.Pivot(rig.Torso, "ArmR", new Vector3(0.42f, -0.1f, 0f));
            foreach (var (pivot, n, s) in new[] { (rig.LegL, 3, -1f), (rig.LegR, 3, 1f), (rig.ArmL, 2, -1f), (rig.ArmR, 2, 1f) })
                for (int i = 0; i < n; i++)
                {
                    float off = (i - (n - 1) / 2f) * 0.1f;
                    bool arm = n == 2;
                    AbyssTendril(pivot, (arm ? "a" : "l") + i, new Vector3(off, 0.05f, off * 0.6f - (arm ? 0f : 0.08f)), new Vector3(s * (arm ? 0.28f : 0.12f), 0f, arm ? 0.18f : -0.1f + i * 0.08f), (arm ? 0.75f : 0.85f) + i * 0.16f, arm ? 0.055f : 0.065f, i * 3 + (s > 0 ? 1 : 0));
                }

            rig.Head = MeshKit.Pivot(rig.Torso, "Eye", Vector3.zero);
            var head = rig.Head;
            var radii = new Vector3(0.45f, 0.43f, 0.45f);
            BeastKit.Put(head, "Ball", BeastKit.Blob("abyssSclera", radii, 28, 18), Mat.Bone, AbyssSclera, Vector3.zero);

            for (int v = 0; v < 9; v++)
            {
                float lon = 180f + (v - 4) * 34f + 9f * Hash01(v);
                var path = BeastKit.Meridian(radii, lon, -55f + 22f * Hash01(v + 5), 50f - 20f * Hash01(v + 9), 9, 0.004f);
                for (int k = 0; k < path.Length; k++)
                {
                    var tangent = Vector3.Cross(path[k].normalized, Vector3.up).normalized;
                    path[k] += tangent * 0.03f * Mathf.Sin(k * 1.3f + v);
                }
                var r = BeastKit.Taper(path.Length, 0.011f, 0.004f);
                BeastKit.Put(head, "Vein", BeastKit.Sweep("abyssVein" + v, path, r, r, 4), Mat.Leather, AbyssVein, Vector3.zero);
                var forkFrom = path[4];
                var forkTo = BeastKit.ShellPoint(radii * 1.008f, Mathf.Asin(forkFrom.y / radii.y) * Mathf.Rad2Deg + 18f, lon + 22f);
                BeastKit.Put(head, "Vein", BeastKit.Sweep("abyssFork" + v, BeastKit.Curve(5, forkFrom, Vector3.Lerp(forkFrom, forkTo, 0.5f) * 1.01f, forkTo), BeastKit.Taper(5, 0.006f, 0.002f), BeastKit.Taper(5, 0.006f, 0.002f), 4), Mat.Leather, AbyssVein * 1.1f, Vector3.zero);
            }
            for (int v = 0; v < 6; v++)
            {
                float lon = (v - 2.5f) * 24f;
                var path = BeastKit.Meridian(radii, lon, v % 2 == 0 ? -30f : 30f, v % 2 == 0 ? -12f : 12f, 5, 0.003f);
                BeastKit.Put(head, "Vein", BeastKit.Sweep("abyssCapillary" + v, path, BeastKit.Taper(5, 0.005f, 0.0015f), BeastKit.Taper(5, 0.005f, 0.0015f), 4), Mat.Leather, AbyssVein * 1.2f, Vector3.zero);
            }

            var front = MeshKit.Pivot(head, "IrisMount", Vector3.zero, new Vector3(90f, 0f, 0f));
            var irisR = new Vector3(0.452f, 0.452f, 0.452f);
            var iris = BeastKit.Lit(front, "Iris", BeastKit.Shell("abyssIris", irisR, 64f, 90f, 0f, 360f, 0.004f, 28, 5), AbyssViolet * 0.55f, Vector3.zero);
            BeastKit.Put(front, "IrisRim", BeastKit.Sweep("abyssIrisRim", BeastKit.Latitude(irisR, 64f, 0f, 360f, 32, 0.004f), BeastKit.Fill(32, 0.009f), BeastKit.Fill(32, 0.009f), 4, null, false, true), Mat.Dark, new Color(0.12f, 0.05f, 0.16f), Vector3.zero);
            var fibre = BeastKit.Sweep("abyssFibre", BeastKit.Meridian(irisR, 0f, 66f, 83f, 4, 0.004f), BeastKit.Fill(4, 0.0045f), BeastKit.Fill(4, 0.0045f), 3);
            for (int k = 0; k < 18; k++)
                BeastKit.Lit(front, "IrisFibre", fibre, Color.Lerp(AbyssViolet, Color.white, 0.12f) * (0.8f + 0.3f * Hash01(k)), Vector3.zero, new Vector3(0f, k * 20f + 6f * Hash01(k + 30), 0f));
            BeastKit.Put(front, "Pupil", BeastKit.Blob("abyssPupil", new Vector3(0.026f, 0.006f, 0.1f), 12, 4), Mat.Dark, new Color(0.02f, 0.01f, 0.03f), new Vector3(0f, 0.455f, 0f));
            BeastKit.Put(front, "Cornea", BeastKit.Shell("abyssCornea", new Vector3(0.468f, 0.48f, 0.468f), 62f, 90f, 0f, 360f, 0.002f, 24, 5), Mat.Water, new Color(0.8f, 0.75f, 1f, 0.35f), Vector3.zero);

            var weak = WeakPoint.Add(head, new Vector3(0f, 0f, 0.458f), 0.12f, AbyssViolet);
            weak.GetComponent<MeshFilter>().sharedMesh = ItemKit.Torus(0.05f, 0.006f, 24, 4);
            weak.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            weak.transform.localScale = new Vector3(0.62f, 1f, 2.1f);

            var lidR = new Vector3(0.475f, 0.465f, 0.475f);
            foreach (float s in new[] { 1f, -1f })
            {
                var lid = MeshKit.Pivot(head, s > 0 ? "LidTop" : "LidBottom", Vector3.zero, new Vector3(s > 0 ? -32f : 212f, 0f, 0f));
                BeastKit.Put(lid, "LidSkin", BeastKit.Shell("abyssLid", lidR, 28f, 90f, 0f, 360f, 0.03f, 26, 7), Mat.Leather, AbyssFlesh * 0.85f, Vector3.zero);
                BeastKit.Put(lid, "LidRim", BeastKit.Sweep("abyssLidRim", BeastKit.Latitude(lidR, 28f, 0f, 360f, 30, 0.012f), BeastKit.Fill(30, 0.02f), BeastKit.Fill(30, 0.026f), 6, null, false, true), Mat.Leather, AbyssFlesh * 0.7f, Vector3.zero);
                for (int f = 0; f < 3; f++)
                    BeastKit.Put(lid, "LidFold", BeastKit.Sweep("abyssLidFold" + f, BeastKit.Latitude(lidR * 1.04f, 40f + f * 12f, -70f + f * 10f, 70f - f * 10f, 12, 0.008f), BeastKit.Fill(12, 0.008f), BeastKit.Fill(12, 0.012f), 5), Mat.Leather, AbyssFlesh * (0.78f - f * 0.04f), Vector3.zero);
                var rim = BeastKit.Latitude(lidR, 28f, -75f, 75f, 11, 0.01f);
                for (int k = 0; k < rim.Length; k++)
                {
                    var outward = rim[k].normalized;
                    var dir = (outward + Vector3.down * 0.9f).normalized;
                    float len = 0.07f + 0.05f * Mathf.Sin(k / (rim.Length - 1f) * Mathf.PI);
                    BeastKit.Put(lid, "Lash", BeastKit.Claw(len, 0.008f, 40f, 0.8f, 4, 4), Mat.Bone, new Color(0.62f, 0.56f, 0.5f), rim[k], Quaternion.LookRotation(Vector3.Cross(dir, Vector3.right), dir).eulerAngles);
                }
            }

            BeastKit.Put(head, "Mass", BeastKit.Blob("abyssMass", new Vector3(0.36f, 0.34f, 0.3f), 20, 12, p =>
            {
                float a = Mathf.Atan2(p.x, p.y);
                return p * (1f + 0.08f * Mathf.Sin(a * 5f) + 0.05f * Mathf.Sin(p.z * 20f));
            }), Mat.Leather, AbyssFlesh * 0.9f, new Vector3(0f, -0.04f, -0.32f));
            var nerve = BeastKit.Curve(8, new Vector3(0f, -0.02f, -0.5f), new Vector3(0f, 0.08f, -0.7f), new Vector3(0.05f, -0.06f, -0.88f));
            BeastKit.Put(head, "Nerve", BeastKit.Sweep("abyssNerve", nerve, BeastKit.Taper(8, 0.11f, 0.03f), BeastKit.Taper(8, 0.1f, 0.025f), 8), Mat.Leather, AbyssFlesh * 0.75f, Vector3.zero);
            var glows = new System.Collections.Generic.List<Renderer> { iris };
            for (int i = 0; i < 5; i++)
            {
                var at = BeastKit.ShellPoint(new Vector3(0.38f, 0.36f, 0.32f), -20f + 50f * Hash01(i + 12), 150f + i * 15f) + new Vector3(0f, -0.04f, -0.32f);
                var outward = (at - new Vector3(0f, -0.04f, -0.32f)).normalized;
                float r = 0.035f + 0.02f * Hash01(i + 3);
                BeastKit.Put(head, "SmallEye", BeastKit.Ball(r, 10, 7), Mat.Bone, AbyssSclera * 0.9f, at);
                glows.Add(BeastKit.Lit(head, "SmallIris", BeastKit.Blob("abyssSmallIris", new Vector3(0.6f, 0.15f, 0.6f), 10, 4), AbyssViolet * 0.8f, at + outward * r * 0.9f, Quaternion.FromToRotation(Vector3.up, outward).eulerAngles, Vector3.one * r));
                BeastKit.Put(head, "SmallLid", BeastKit.Shell("abyssSmallLid", Vector3.one * 1.12f, 20f, 90f, 0f, 360f, 0.12f, 12, 4), Mat.Leather, AbyssFlesh * 0.8f, at, Quaternion.LookRotation(outward).eulerAngles + new Vector3(-40f, 0f, 0f), Vector3.one * r);
            }

            rig.GlowRenderers = glows.ToArray();
            rig.StrideLength = 0.9f;
            rig.Soft = true;
            return rig;
        }
    }
}
