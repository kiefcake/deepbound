using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color UnsungBone = new Color(0.62f, 0.6f, 0.66f);
        private static readonly Color UnsungViolet = new Color(0.6f, 0.3f, 1f);

        private static HumanoidRig BuildUnsung(Transform root)
        {
            var visual = MeshKit.Pivot(root, "UnsungVisual", Vector3.zero);
            visual.localScale = Vector3.one * 2.1f;
            var rig = visual.gameObject.AddComponent<HumanoidRig>();
            rig.GlowColor = UnsungViolet;
            var dark = UnsungBone * 0.72f;
            dark.a = 1f;

            rig.Hips = MeshKit.Pivot(visual, "Hips", new Vector3(0f, 0.9f, 0f));
            for (int i = 0; i < 7; i++)
            {
                float s = 1.3f - i * 0.1f;
                var v = Tinted(rig.Hips, "Vertebra" + i, VertebraMesh(s, i % 2 == 0), Mat.Bone, UnsungBone, new Vector3(0f, -0.1f - i * 0.12f, -0.02f * i), new Vector3(8f, 0f, 0f));
                Tinted(v.transform, "Disc", BeastKit.Blob("unsungDisc", new Vector3(0.03f, 0.008f, 0.026f), 8, 3), Mat.Leather, new Color(0.26f, 0.16f, 0.24f), new Vector3(0f, -0.05f, 0f), Vector3.zero, Vector3.one * s);
                Tinted(v.transform, "Tail", BeastKit.Claw(0.08f * s, 0.012f * s, 30f, 0.8f, 4, 3), Mat.Bone, dark, new Vector3(0f, -0.01f, -0.05f * s), new Vector3(150f, 0f, 0f));
            }
            rig.LegL = MeshKit.Pivot(rig.Hips, "LegL", new Vector3(-0.1f, 0f, 0f));
            rig.LegR = MeshKit.Pivot(rig.Hips, "LegR", new Vector3(0.1f, 0f, 0f));
            rig.Torso = MeshKit.Pivot(rig.Hips, "Torso", new Vector3(0f, 0.05f, 0f));
            var t = rig.Torso;

            var spine = MeshKit.Pivot(t, "Spine", new Vector3(0f, 0f, -0.14f));
            for (int i = 0; i < 9; i++)
                Tinted(spine, "SpineBone", VertebraMesh(1.15f - i * 0.03f, true), Mat.Bone, i % 2 == 0 ? UnsungBone : UnsungBone * 0.92f, new Vector3(0f, 0.04f + i * 0.082f, -0.004f * i), new Vector3(10f, 0f, 0f));
            Tinted(spine, "SpineCord", BeastKit.Sweep("unsungCord", new[] { new Vector3(0f, 0f, 0.03f), new Vector3(0f, 0.37f, 0.034f), new Vector3(0f, 0.74f, 0.03f) }, BeastKit.Fill(3, 0.022f), BeastKit.Fill(3, 0.02f), 6), Mat.Leather, new Color(0.24f, 0.14f, 0.22f), Vector3.zero);

            var sternum = new[] { new Vector3(0f, 0.6f, 0.17f), new Vector3(0f, 0.45f, 0.2f), new Vector3(0f, 0.3f, 0.2f), new Vector3(0f, 0.18f, 0.17f) };
            Tinted(t, "Sternum", BeastKit.Sweep("unsungSternum", sternum, new[] { 0.05f, 0.042f, 0.036f, 0.016f }, new[] { 0.016f, 0.014f, 0.013f, 0.01f }, 6, Vector3.forward), Mat.Bone, UnsungBone, Vector3.zero);
            foreach (float s in BothSides)
            {
                var clav = BeastKit.Curve(6, new Vector3(s * 0.03f, 0.62f, 0.17f), new Vector3(s * 0.14f, 0.66f, 0.12f), new Vector3(s * 0.25f, 0.67f, 0.01f));
                Tinted(t, "Clavicle", BeastKit.Sweep("unsungClavicle" + s, clav, BeastKit.Taper(6, 0.02f, 0.024f), BeastKit.Taper(6, 0.016f, 0.02f), 6), Mat.Bone, UnsungBone, Vector3.zero);
            }

            var heart = MeshKit.Part(t, "Heart", BeastKit.Blob("unsungHeart", new Vector3(0.075f, 0.085f, 0.065f), 14, 10, p =>
            {
                float lobe = p.y > 0f ? 1f + 0.18f * Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.x, p.z) * 1f)) : 1f - 0.35f * (-p.y / 0.085f);
                p.x *= lobe;
                if (p.y < 0f) p.z *= 1f - 0.2f * (-p.y / 0.085f);
                return p;
            }), Mat.Glow, new Vector3(0f, 0.4f, 0.02f), new Vector3(0f, 0f, 14f));
            var heartRenderer = heart.GetComponent<Renderer>();
            ArtLibrary.SetGlow(heartRenderer, UnsungViolet * 1.1f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 15f;
                var dir = Quaternion.Euler(-30f + 50f * Hash01(i + 4), a, 0f) * Vector3.forward;
                var from = new Vector3(0f, 0.4f, 0.02f) + dir * 0.06f;
                var to = new Vector3(0f, 0.4f + 0.08f * Mathf.Sign(dir.y + 0.2f), 0.02f) + dir * 0.2f;
                Tinted(t, "HeartVessel", BeastKit.Sweep("unsungVessel" + i, BeastKit.Curve(6, from, Vector3.Lerp(from, to, 0.5f) + Vector3.up * 0.03f, to), BeastKit.Taper(6, 0.016f, 0.006f), BeastKit.Taper(6, 0.016f, 0.006f), 5), Mat.Leather, new Color(0.3f, 0.12f, 0.26f), Vector3.zero);
            }
            var weak = WeakPoint.Add(t, new Vector3(0f, 0.4f, 0.04f), 0.07f, UnsungViolet);
            weak.GetComponent<MeshFilter>().sharedMesh = ItemKit.Gem(0.022f, 0.03f, 8);
            weak.transform.localPosition = new Vector3(0f, 0.41f, 0.085f);
            weak.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            rig.Head = MeshKit.Pivot(t, "Head", new Vector3(0f, 0.84f, 0.04f));
            var skull = MeshKit.Pivot(rig.Head, "Skull", new Vector3(0f, -0.09f, -0.01f));
            skull.localScale = Vector3.one * 1.38f;
            BuildSkull(skull);
            foreach (var r in skull.GetComponentsInChildren<Renderer>()) if (ArtLibrary.Is(r.sharedMaterial, Mat.Bone)) ArtLibrary.Tint(r, UnsungBone);
            var eyes = new List<Renderer>();
            foreach (var (at, r) in new[] { (new Vector3(-0.061f, 0.086f, 0.146f), 0.018f), (new Vector3(0.061f, 0.086f, 0.146f), 0.018f), (new Vector3(0f, 0.2f, 0.152f), 0.014f) })
                eyes.Add(Lit(rig.Head, "Eye", BeastKit.Egg(new Vector3(r, r * 0.8f, r * 0.6f), 8, 5), UnsungViolet * 0.7f, at).GetComponent<Renderer>());
            Tinted(rig.Head, "Socket", BeastKit.Blob("unsungThirdSocket", new Vector3(0.024f, 0.02f, 0.012f), 10, 6), Mat.Dark, new Color(0.03f, 0.02f, 0.04f), new Vector3(0f, 0.2f, 0.144f));

            foreach (float s in BothSides)
            {
                var arm = MeshKit.Pivot(t, s < 0 ? "ArmL" : "ArmR", new Vector3(s * 0.26f, 0.66f, 0f));
                Tinted(arm, "Joint", BeastKit.Egg(new Vector3(0.07f, 0.07f, 0.07f), 10, 7), Mat.Bone, UnsungBone, Vector3.zero);
                var humerus = BeastKit.Curve(8, new Vector3(0f, -0.04f, 0f), new Vector3(s * 0.02f, -0.26f, -0.01f), new Vector3(0f, -0.5f, 0.01f));
                Tinted(arm, "UpperBone", BeastKit.Sweep("unsungHumerus" + s, humerus, new[] { 0.06f, 0.045f, 0.036f, 0.033f, 0.033f, 0.036f, 0.045f, 0.058f }, new[] { 0.055f, 0.04f, 0.032f, 0.03f, 0.03f, 0.032f, 0.04f, 0.05f }, 7), Mat.Bone, UnsungBone, Vector3.zero);
                Tinted(arm, "Elbow", BeastKit.Egg(new Vector3(0.06f, 0.055f, 0.06f), 9, 6), Mat.Bone, dark, new Vector3(0f, -0.53f, 0.02f));
                Tinted(arm, "Elbow", BeastKit.Horn(0.1f, 0.03f, -20f, 0f, 2, 5, 4), Mat.Bone, dark, new Vector3(0f, -0.53f, -0.04f), new Vector3(-120f, 0f, 0f));
                foreach (float k in BothSides)
                {
                    var fore = BeastKit.Curve(7, new Vector3(k * 0.022f, -0.55f, 0.03f), new Vector3(k * 0.03f, -0.78f, 0.04f), new Vector3(k * 0.02f, -1f, 0.05f));
                    Tinted(arm, "ForeBone", BeastKit.Sweep("unsungFore" + s + k, fore, BeastKit.Taper(7, 0.028f, 0.03f), BeastKit.Taper(7, 0.024f, 0.026f), 6), Mat.Bone, UnsungBone * (k > 0f ? 1f : 0.94f), Vector3.zero);
                }
                Tinted(arm, "Knuckles", BeastKit.Blob("unsungCarpal", new Vector3(0.07f, 0.04f, 0.045f), 10, 6, p => { p.y += 0.01f * Mathf.Sin(p.x * 80f); return p; }), Mat.Bone, dark, new Vector3(0f, -1.03f, 0.06f));
                for (int f = 0; f < 4; f++)
                {
                    float x = (f - 1.5f) * 0.032f;
                    var knuckle = new Vector3(x, -1.06f, 0.075f);
                    Tinted(arm, "Claw" + f, BeastKit.Rod(knuckle, knuckle + new Vector3(x * 0.3f, -0.08f, 0.02f), 0.012f, 0.01f, 5), Mat.Bone, UnsungBone, Vector3.zero);
                    Tinted(arm, "Claw" + f, BeastKit.Egg(new Vector3(0.013f, 0.013f, 0.013f), 6, 4), Mat.Bone, dark, knuckle + new Vector3(x * 0.3f, -0.08f, 0.02f));
                    Tinted(arm, "Claw" + f, BeastKit.Claw(0.22f - Mathf.Abs(f - 1.5f) * 0.03f, 0.011f, 45f, 0.75f, 5, 6), Mat.Bone, UnsungBone * 1.05f, knuckle + new Vector3(x * 0.3f, -0.085f, 0.022f), new Vector3(180f, 0f, (f - 1.5f) * 8f));
                }
                if (s < 0) rig.ArmL = arm; else rig.ArmR = arm;
            }

            foreach (var (name, r, y, count) in new[] { ("BoneRingA", 0.62f, 0.45f, 14), ("BoneRingB", 0.78f, 0.25f, 16) })
            {
                var ring = MeshKit.Pivot(visual, name, new Vector3(0f, 0.9f + y, 0f));
                for (int i = 0; i < count; i++)
                {
                    float a = i * Mathf.PI * 2f / count;
                    var bone = MeshKit.Pivot(ring, "Bone" + i, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), new Vector3(90f, -a * Mathf.Rad2Deg, 0f));
                    Tinted(bone, "Bone", BeastKit.Rod(new Vector3(0f, -0.07f, 0f), new Vector3(0f, 0.07f, 0f), 0.014f, 0.014f, 5), Mat.Bone, UnsungBone, Vector3.zero);
                    foreach (float e in BothSides)
                        Tinted(bone, "Bone", BeastKit.Egg(new Vector3(0.024f, 0.02f, 0.02f), 6, 4), Mat.Bone, UnsungBone * 0.95f, new Vector3(0f, e * 0.08f, 0f));
                }
            }
            var glow = new GameObject("UnsungLight").AddComponent<Light>();
            glow.transform.SetParent(visual, false);
            glow.transform.localPosition = new Vector3(0f, 1.3f, 0.5f);
            glow.color = UnsungViolet;
            glow.range = 11f;
            glow.intensity = 3.2f;
            glow.shadows = LightShadows.None;
            rig.GlowRenderers = eyes.ToArray();
            rig.StrideLength = 2f;

            GuardianKit.Unsung(rig);
            return rig;
        }
    }
}
