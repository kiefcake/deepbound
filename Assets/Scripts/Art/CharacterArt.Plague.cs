using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color PlagueSkin = new Color(0.4f, 0.47f, 0.26f);
        private static readonly Color PlagueBile = new Color(0.5f, 0.95f, 0.2f);
        private static readonly Vector3 PlagueSackRadii = new Vector3(0.31f, 0.31f, 0.29f);
        private static readonly Vector3 PlagueSackAt = new Vector3(0f, 0.17f, 0.14f);

        private static Vector3 PlagueSackShape(Vector3 p)
        {
            float low = Mathf.Clamp01(-p.y / PlagueSackRadii.y);
            float high = Mathf.Clamp01(p.y / PlagueSackRadii.y);
            float a = Mathf.Atan2(p.x, p.z);
            float swell = 1f + 0.14f * low - 0.12f * high * high + 0.025f * Mathf.Sin(a * 5f + p.y * 12f);
            p.x *= swell;
            p.z *= swell * (p.z < 0f ? 0.7f : 1.05f);
            p.y -= 0.05f * low * low;
            return p;
        }

        private static Vector3 PlagueSackPoint(float lat, float lon, float lift = 0f)
        {
            var p = PlagueSackShape(BeastKit.ShellPoint(PlagueSackRadii, lat, lon));
            return PlagueSackAt + p + p.normalized * lift;
        }

        private static void DressPlaguebearer(HumanoidRig rig)
        {
            var t = rig.Torso;
            var leather = new Color(0.3f, 0.26f, 0.18f);
            var brass = new Color(0.62f, 0.48f, 0.26f);
            var vein = new Color(0.26f, 0.2f, 0.24f);

            Tinted(t, "Belly", BeastKit.Blob("plagueSack", PlagueSackRadii, 22, 16, PlagueSackShape), Mat.Bone, PlagueSkin, PlagueSackAt);

            for (int v = 0; v < 7; v++)
            {
                float lon = -75f + v * 25f + 8f * Hash01(v + 3);
                var path = new Vector3[7];
                for (int k = 0; k < path.Length; k++)
                    path[k] = PlagueSackPoint(-45f + k * 15f + 6f * Hash01(v * 7 + k), lon + 10f * Mathf.Sin(k * 1.4f + v), 0.004f);
                var r = BeastKit.Taper(7, 0.011f, 0.004f);
                Tinted(t, "Vein", BeastKit.Sweep("plagueVein" + v, path, r, r, 4), Mat.Leather, vein, Vector3.zero);
            }

            var seam = new Vector3[9];
            for (int k = 0; k < seam.Length; k++) seam[k] = PlagueSackPoint(52f - k * 12f, 4f * Mathf.Sin(k * 1.7f), 0.003f);
            Tinted(t, "Stitch", BeastKit.Sweep("plagueSeam", seam, BeastKit.Fill(9, 0.012f), BeastKit.Fill(9, 0.006f), 4), Mat.Dark, new Color(0.16f, 0.05f, 0.05f), Vector3.zero);
            for (int k = 1; k < seam.Length - 1; k++)
            {
                var across = Vector3.Cross(seam[k + 1] - seam[k - 1], seam[k] - PlagueSackAt).normalized;
                var lift = (seam[k] - PlagueSackAt).normalized * 0.006f;
                Tinted(t, "Stitch", BeastKit.Rod(seam[k] - across * 0.035f + lift, seam[k] + across * 0.035f + lift + Vector3.up * (k % 2 == 0 ? 0.012f : -0.012f), 0.004f, 0.004f, 4), Mat.Cloth, new Color(0.18f, 0.14f, 0.1f), Vector3.zero);
            }

            var sling = new Vector3[18];
            for (int k = 0; k < sling.Length; k++)
            {
                float lon = k * 20f;
                sling[k] = PlagueSackPoint(-18f + 14f * Mathf.Cos(lon * Mathf.Deg2Rad), lon, 0.012f);
            }
            Tinted(t, "Strap", BeastKit.Sweep("plagueSling", sling, BeastKit.Fill(18, 0.008f), BeastKit.Fill(18, 0.032f), 4, null, false, true), Mat.Leather, leather, Vector3.zero);
            foreach (float s in BothSides)
            {
                var hook = sling[s > 0f ? 4 : 14];
                var strap = BeastKit.Curve(7, hook, new Vector3(s * 0.2f, 0.5f, 0.2f), new Vector3(s * 0.13f, 0.66f, -0.02f), new Vector3(s * 0.08f, 0.45f, -0.16f));
                Tinted(t, "Strap", BeastKit.Sweep("plagueStrap" + s, strap, BeastKit.Fill(7, 0.026f), BeastKit.Fill(7, 0.007f), 4, Vector3.up), Mat.Leather, leather * 0.9f, Vector3.zero);
                Tinted(t, "Buckle", ItemKit.Torus(0.02f, 0.005f, 12, 4), Mat.Gold, brass, hook + Vector3.up * 0.03f, Quaternion.LookRotation((hook - PlagueSackAt).normalized).eulerAngles + new Vector3(90f, 0f, 0f));
            }

            var tap = PlagueSackPoint(-20f, -62f, 0f);
            var outward = (tap - PlagueSackAt).normalized;
            var spigot = MeshKit.Pivot(t, "Tap", tap, Quaternion.FromToRotation(Vector3.up, outward).eulerAngles);
            Tinted(spigot, "Tap", BeastKit.Blob("plagueTapCollar", new Vector3(0.04f, 0.012f, 0.04f), 10, 4), Mat.Gold, brass * 0.8f, Vector3.zero);
            Tinted(spigot, "Tap", BeastKit.Rod(Vector3.zero, new Vector3(0f, 0.09f, 0f), 0.014f, 0.012f, 8), Mat.Gold, brass, Vector3.zero);
            Tinted(spigot, "Tap", BeastKit.Rod(new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.09f, -0.05f), 0.01f, 0.008f, 6), Mat.Gold, brass, Vector3.zero);
            Tinted(spigot, "Tap", ItemKit.Torus(0.024f, 0.004f, 12, 4), Mat.Gold, brass * 1.1f, new Vector3(0f, 0.06f, 0f));
            Tinted(spigot, "Tap", BeastKit.Rod(new Vector3(-0.024f, 0.06f, 0f), new Vector3(0.024f, 0.06f, 0f), 0.003f, 0.003f, 4), Mat.Gold, brass, Vector3.zero);
            Lit(spigot, "TapDrip", BeastKit.Blob("plagueDrip", new Vector3(0.009f, 0.014f, 0.009f), 6, 4, q => { q.x *= 1f - 0.5f * Mathf.Clamp01(q.y / 0.014f); q.z *= 1f - 0.5f * Mathf.Clamp01(q.y / 0.014f); return q; }), PlagueBile * 0.8f, new Vector3(0f, 0.08f, -0.064f));

            for (int i = 0; i < 9; i++)
            {
                float lat = -30f + 55f * Hash01(i + 11);
                float lon = -100f + i * 25f + 10f * Hash01(i + 21);
                var at = PlagueSackPoint(lat, lon, -0.006f);
                var n = (at - PlagueSackAt).normalized;
                float r = 0.022f + 0.018f * Hash01(i + 31);
                var rot = Quaternion.FromToRotation(Vector3.up, n).eulerAngles;
                Tinted(t, "Pustule" + i, BeastKit.Sweep("plaguePustRim", BeastKit.Ellipse(Vector3.zero, Vector3.right, Vector3.forward, 10), BeastKit.Fill(10, 0.18f), BeastKit.Fill(10, 0.14f), 4, null, false, true), Mat.Bone, PlagueSkin * 1.1f, at, rot, Vector3.one * r);
                Lit(t, "Pustule" + i, BeastKit.Blob("plaguePust", new Vector3(0.9f, 0.6f, 0.9f), 8, 5, q => { q.y = Mathf.Max(q.y, -0.1f); return q; }), PlagueBile * 0.7f, at, rot, Vector3.one * r);
            }

            var weak = WeakPoint.Add(t, new Vector3(0f, 0.2f, 0.448f), 0.11f, new Color(0.55f, 1f, 0.2f));
            weak.GetComponent<MeshFilter>().sharedMesh = BeastKit.Blob("plagueRupture", new Vector3(0.03f, 0.026f, 0.016f), 10, 6, q => { float a = Mathf.Atan2(q.x, q.y); return q * (1f + 0.25f * Mathf.Sin(a * 5f)); });
            Tinted(t, "Stitch", BeastKit.Sweep("plagueRuptureLip", BeastKit.Ellipse(new Vector3(0f, 0.2f, 0.45f), new Vector3(0.036f, 0f, 0f), new Vector3(0f, 0.032f, 0f), 12), BeastKit.Fill(12, 0.009f), BeastKit.Fill(12, 0.009f), 4, null, false, true), Mat.Leather, new Color(0.42f, 0.2f, 0.16f), Vector3.zero);
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(8f, -6f, 5f),
                Head = new Vector3(-16f, 9f, -4f),
                ArmR = new Vector3(-22f, -6f, 22f),
                ArmL = new Vector3(-14f, 8f, -24f),
                LegR = new Vector3(-3f, 0f, 7f),
                LegL = new Vector3(4f, 0f, -7f),
                Hips = new Vector3(-0.015f, 0f, 0.02f),
            };
        }
    }
}
