using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static class GuardianKit
    {
        private static Renderer Tint(GameObject g, Color c) { var r = g.GetComponent<Renderer>(); ArtLibrary.Tint(r, c); return r; }

        private static Renderer Glow(GameObject g, Color c, List<Renderer> into)
        {
            var r = g.GetComponent<Renderer>();
            ArtLibrary.SetGlow(r, c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            into?.Add(r);
            return r;
        }

        private static void AddGlow(HumanoidRig rig, List<Renderer> more)
        {
            var all = new List<Renderer>();
            if (rig.GlowRenderers != null) all.AddRange(rig.GlowRenderers);
            all.AddRange(more);
            rig.GlowRenderers = all.ToArray();
        }

        public static void Unsung(HumanoidRig rig)
        {
            var t = rig.Torso; var head = rig.Head;
            if (t == null || head == null) return;
            var glow = new List<Renderer>();
            var bone = new Color(0.62f, 0.6f, 0.66f);
            var dark = new Color(0.36f, 0.34f, 0.4f);
            var violet = new Color(0.6f, 0.3f, 1f);

            for (int i = 0; i < 6; i++)
            {
                float y = 0.12f + i * 0.09f, w = 0.2f + Mathf.Sin(i / 5f * Mathf.PI) * 0.07f;
                foreach (float s in new[] { -1f, 1f })
                {
                    var rib = BeastKit.Curve(9, new Vector3(s * 0.04f, y + 0.03f, -0.15f), new Vector3(s * w * 1.05f, y + 0.02f, -0.12f), new Vector3(s * w * 1.12f, y - 0.03f, 0.08f), new Vector3(s * 0.05f, y - 0.07f, 0.17f));
                    Tint(BeastKit.Put(t, "GreatRib", BeastKit.Sweep("unsungGreatRib" + i + s, rib, BeastKit.Taper(9, 0.016f, 0.01f), BeastKit.Taper(9, 0.026f, 0.016f), 6), Mat.Bone, bone, Vector3.zero), bone * (1f - (i % 2) * 0.06f));
                }
            }

            foreach (float s in new[] { -1f, 1f })
            {
                var blade = MeshKit.Pivot(t, "Blade", new Vector3(s * 0.17f, 0.56f, -0.2f), new Vector3(10f, s * -20f, s * 8f));
                var outline = new[] { new Vector2(-s * 0.12f, 0.15f), new Vector2(s * 0.1f, 0.16f), new Vector2(s * 0.13f, 0.08f), new Vector2(s * 0.04f, -0.2f), new Vector2(-s * 0.06f, -0.12f), new Vector2(-s * 0.13f, 0.02f) };
                if (s > 0f) System.Array.Reverse(outline);
                Tint(BeastKit.Put(blade, "Blade", BeastKit.Extrude("unsungScapula" + s, outline, 0.03f, 0.008f), Mat.Bone, dark, Vector3.zero), dark);
                Tint(BeastKit.Put(blade, "Blade", BeastKit.Sweep("unsungScapulaSpine" + s, BeastKit.Curve(6, new Vector3(-s * 0.1f, 0.1f, -0.02f), new Vector3(0f, 0.08f, -0.04f), new Vector3(s * 0.11f, 0.11f, -0.02f)), BeastKit.Fill(6, 0.014f), BeastKit.Fill(6, 0.02f), 5), Mat.Bone, bone, Vector3.zero), bone);
                Tint(BeastKit.Put(t, "ShoulderKnob", BeastKit.Blob("unsungAcromion", new Vector3(0.08f, 0.06f, 0.075f), 10, 7, p => { p.y += 0.02f * Mathf.Clamp01(p.x * s / 0.08f); return p; }), Mat.Bone, bone, new Vector3(s * 0.27f, 0.67f, -0.01f)), bone);
            }
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3(-0.16f + i * 0.08f, 0.72f, -0.02f - Mathf.Abs(i - 2) * 0.02f);
                Tint(BeastKit.Put(t, "Collar", BeastKit.Blob("unsungCollar", new Vector3(0.045f, 0.03f, 0.04f), 9, 6, p => { p.y *= 1f - 0.4f * Mathf.Abs(p.x) / 0.045f; return p; }), Mat.Bone, bone, at), bone);
                Tint(BeastKit.Put(t, "Collar", BeastKit.Horn(0.09f + (i == 2 ? 0.06f : 0f), 0.016f, -15f, 0f, 2, 5, 4), Mat.Bone, dark, at + Vector3.up * 0.02f, new Vector3(-20f, 0f, (i - 2) * -12f)), dark);
            }

            var shroud = new Color(0.06f, 0.05f, 0.08f);
            Tint(BeastKit.Put(t, "Shroud", BeastKit.Drape("unsungShroud", new[] { new Vector2(0.26f, 0.68f), new Vector2(0.34f, 0.5f), new Vector2(0.4f, 0.1f), new Vector2(0.46f, -0.35f), new Vector2(0.5f, -0.6f) }, 180f, 160f, 9, 0.04f, 0.28f, 7, 0.7f, 0.008f, 30, 8), Mat.Cloth, shroud, new Vector3(0f, 0f, -0.06f)), shroud);

            var fan = MeshKit.Pivot(t, "PipeFan", new Vector3(0f, 0.5f, -0.3f), new Vector3(-12f, 0f, 0f));
            for (int i = 0; i < 9; i++)
            {
                float k = i - 4f;
                float len = 1.25f - Mathf.Abs(k) * 0.13f;
                float rr = 0.05f - Mathf.Abs(k) * 0.003f;
                var pipe = MeshKit.Pivot(fan, "Pipe" + i, new Vector3(k * 0.1f, 0f, Mathf.Abs(k) * 0.02f), new Vector3(0f, 0f, -k * 9f));
                Tint(MeshKit.Part(pipe, "PipeBody", MeshKit.Cylinder(rr, rr, len, 8), Mat.Steel, Vector3.zero), new Color(0.62f, 0.6f, 0.68f));
                Tint(MeshKit.Part(pipe, "PipeBand", MeshKit.Cylinder(rr * 1.25f, rr * 1.25f, 0.03f, 8), Mat.Gold, new Vector3(0f, len * 0.3f, 0f)), new Color(0.55f, 0.45f, 0.3f));
                MeshKit.Part(pipe, "PipeMouth", MeshKit.Box(new Vector3(rr * 1.2f, rr * 1.4f, 0.01f)), Mat.Dark, new Vector3(0f, len * 0.22f, rr + 0.002f));
                Glow(MeshKit.Part(pipe, "PipeBreath", MeshKit.Box(new Vector3(rr * 1.1f, rr * 1.3f, 0.01f)), Mat.Glow, new Vector3(0f, len * 0.22f, rr + 0.006f)), violet * 1.2f, glow);
                Tint(MeshKit.Part(pipe, "PipeTip", MeshKit.Cylinder(rr, 0f, rr * 3f, 8), Mat.Steel, new Vector3(0f, len, 0f)), new Color(0.62f, 0.6f, 0.68f));
            }

            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                Tint(MeshKit.Part(head, "BellShard", MeshKit.Lathe("bellShard" + (i % 2), new[] { new Vector2(0.03f, 0f), new Vector2(0.005f, 0.14f + (i % 2) * 0.07f) }, 4), Mat.Gold,
                    new Vector3(0f, 0.22f, 0f) + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.14f), new Vector3(18f, a, 0f)), new Color(0.5f, 0.42f, 0.3f));
            }
            AddGlow(rig, glow);
        }
    }
}
