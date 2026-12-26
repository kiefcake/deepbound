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

        private static void Strip(Transform root, params string[] prefixes)
        {
            var doomed = new List<GameObject>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                foreach (var p in prefixes)
                    if (t != root && t.name.StartsWith(p)) { doomed.Add(t.gameObject); break; }
            foreach (var g in doomed) if (g != null) Object.DestroyImmediate(g);
        }

        private static void Reclothe(HumanoidRig rig, Color robe, Color light)
        {
            Strip(rig.Head, "HagHat");
            Strip(rig.Torso, "Shawl");
            var cord = Color.Lerp(robe, new Color(0.75f, 0.65f, 0.45f), 0.6f);
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
            {
                var n = r.name;
                if (ArtLibrary.Is(r.sharedMaterial, Mat.Glow)) ArtLibrary.SetGlow(r, light * 0.9f);
                else if (n == "RobeCord") ArtLibrary.Tint(r, cord);
                else if (n.StartsWith("Robe")) ArtLibrary.Tint(r, robe);
                else if (n.StartsWith("Sleeve")) ArtLibrary.Tint(r, robe * 0.9f);
                else if (n.StartsWith("Mantle")) ArtLibrary.Tint(r, robe * 0.8f);
                else if (n.StartsWith("Hood")) ArtLibrary.Tint(r, robe * 0.7f);
            }
            foreach (var l in rig.GetComponentsInChildren<Light>(true))
            {
                l.color = light;
                l.intensity = 1.2f;
                l.range = 3.5f;
            }
            rig.GlowColor = light * 0.8f;
        }

        private static void Thaw(HumanoidRig rig, Color blade)
        {
            var root = rig.Hips != null ? rig.Hips : rig.Torso;
            Strip(root, "IceShard", "IceGrowth", "RagIcicle", "ArmIcicle", "Crust", "Beard");
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                if (r.name == "IceBlade") ArtLibrary.SetGlow(r, blade);
        }

        private static void Horn(Transform parent, string name, Vector3 at, Vector3 euler, float length, float root, float curl, Color c, string mat)
        {
            var a = MeshKit.Pivot(parent, name, at, euler);
            Tint(MeshKit.Part(a, name + "A", BeastKit.Horn(length * 2.8f, root, -curl * 2.2f, 0f, 5, 8, 12), mat, Vector3.zero), c);
            Tint(MeshKit.Part(a, name + "Root", BeastKit.Egg(new Vector3(root * 1.15f, root * 0.5f, root * 1.15f), 8, 5), mat, Vector3.zero), c * 0.8f);
        }

        private static void BoneSkull(Transform parent, string name, Vector3 at, Vector3 euler, float scale, Color bone, Color fire, List<Renderer> glow)
        {
            var s = MeshKit.Pivot(parent, name, at, euler);
            s.localScale = Vector3.one * scale;
            Tint(MeshKit.Part(s, name + "Cranium", BeastKit.Blob("gkSkullCranium", new Vector3(0.09f, 0.085f, 0.1f), 10, 7, p =>
            {
                if (p.z > 0.02f && p.y < 0f) p.x *= 0.82f;
                if (p.y > 0.05f) p.z -= 0.012f;
                return p;
            }), Mat.Bone, Vector3.zero), bone);
            Tint(MeshKit.Part(s, name + "Muzzle", BeastKit.Blob("gkSkullMuzzle", new Vector3(0.055f, 0.04f, 0.05f), 8, 5), Mat.Bone, new Vector3(0f, -0.045f, 0.07f)), bone * 0.94f);
            Tint(MeshKit.Part(s, name + "Brow", BeastKit.Sweep("gkSkullBrow", BeastKit.Curve(5, new Vector3(-0.07f, 0.025f, 0.065f), new Vector3(0f, 0.035f, 0.095f), new Vector3(0.07f, 0.025f, 0.065f)), BeastKit.Fill(5, 0.012f), BeastKit.Fill(5, 0.01f), 5), Mat.Bone, Vector3.zero), bone * 1.05f);
            foreach (float x in new[] { -0.035f, 0.035f })
            {
                MeshKit.Part(s, name + "Socket", BeastKit.Egg(new Vector3(0.024f, 0.02f, 0.012f), 7, 4), Mat.Dark, new Vector3(x, 0.005f, 0.088f));
                Glow(MeshKit.Part(s, name + "Eye", BeastKit.Egg(new Vector3(0.008f, 0.007f, 0.005f), 5, 3), Mat.Glow, new Vector3(x, 0.004f, 0.094f)), fire, glow);
            }
            MeshKit.Part(s, name + "Nasal", BeastKit.Egg(new Vector3(0.012f, 0.016f, 0.008f), 5, 3), Mat.Dark, new Vector3(0f, -0.028f, 0.112f));
            for (int i = 0; i < 4; i++)
                Tint(MeshKit.Part(s, name + "Tooth", BeastKit.Claw(0.022f, 0.006f, 8f, 0.7f, 4, 3), Mat.Bone, new Vector3(-0.027f + i * 0.018f, -0.07f, 0.1f), new Vector3(180f, 0f, 0f)), bone);
        }

        public static void Colossus(HumanoidRig rig)
        {
            var t = rig.Torso; var head = rig.Head;
            if (t == null || head == null) return;
            var glow = new List<Renderer>();
            var bone = new Color(0.78f, 0.7f, 0.56f);
            var old = new Color(0.58f, 0.5f, 0.4f);
            var fire = new Color(1f, 0.45f, 0.12f);

            Tint(MeshKit.Part(t, "BoneHump", BeastKit.Blob("colossusHump", new Vector3(0.38f, 0.36f, 0.26f), 18, 12, p =>
            {
                float lump = 0.018f * Mathf.Sin(p.x * 31f + 1.3f) * Mathf.Sin(p.y * 27f) + 0.012f * Mathf.Sin(p.z * 41f + p.y * 13f);
                p += p.normalized * lump;
                if (p.z > 0f) p.z *= 0.45f;
                if (p.y < 0f) p.x *= 1f - 0.18f * Mathf.Clamp01(-p.y / 0.36f);
                return p;
            }), Mat.Bone, new Vector3(0f, 0.46f, -0.16f), new Vector3(-14f, 0f, 0f)), old);
            for (int i = 0; i < 4; i++)
                Tint(MeshKit.Part(t, "HumpPlate", BeastKit.Shell("colossusScute" + i, new Vector3(0.3f - i * 0.035f, 0.2f, 0.2f - i * 0.02f), 10f, 90f, -70f, 70f, 0.02f, 14, 5, 0.25f), Mat.Bone,
                    new Vector3(0f, 0.2f + i * 0.14f, -0.24f - i * 0.01f), new Vector3(-100f + i * 8f, 0f, 0f)), i % 2 == 0 ? bone : old * 1.08f);
            var spine = BeastKit.Curve(8, new Vector3(0f, 0.12f, -0.42f), new Vector3(0f, 0.5f, -0.44f), new Vector3(0f, 0.76f, -0.26f));
            for (int i = 0; i < spine.Length; i++)
            {
                var dir = new Vector3(0f, 0.35f + i * 0.08f, -1f).normalized;
                Tint(MeshKit.Part(t, "HumpSpine", BeastKit.Horn(0.09f + 0.06f * Mathf.Sin(i / 7f * Mathf.PI), 0.024f, 10f, 0f, 2, 5, 4), Mat.Bone, spine[i], Quaternion.FromToRotation(Vector3.up, dir).eulerAngles), i % 2 == 0 ? bone : old);
                Tint(MeshKit.Part(t, "HumpSpine", BeastKit.Blob("colossusVert", new Vector3(0.05f, 0.03f, 0.04f), 8, 5), Mat.Bone, spine[i] - dir * 0.01f), old * 1.1f);
            }

            Glow(MeshKit.Part(t, "ChestFire", BeastKit.Blob("colossusEmber", new Vector3(0.055f, 0.045f, 0.035f), 9, 6, p => p + p.normalized * 0.008f * Mathf.Sin(p.x * 90f + p.y * 70f)), Mat.Glow, new Vector3(0f, 0.27f, 0.09f)), fire * 0.9f, glow);
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2f) * 0.032f;
                float h = 0.12f + 0.08f * (1f - Mathf.Abs(i - 2f) / 2f);
                var tongue = BeastKit.Curve(7, new Vector3(x, 0.27f, 0.09f), new Vector3(x * 1.2f + 0.012f * Mathf.Sin(i * 2.1f), 0.27f + h * 0.5f, 0.1f), new Vector3(x * 0.7f - 0.015f * Mathf.Sin(i * 1.3f), 0.27f + h, 0.095f));
                Glow(MeshKit.Part(t, "ChestFlame", BeastKit.Sweep("colossusFlame" + i, tongue, BeastKit.Taper(7, 0.03f, 0.002f, 0.8f), BeastKit.Taper(7, 0.018f, 0.002f, 0.8f), 5), Mat.Glow, Vector3.zero), fire * (0.65f + 0.1f * (i % 2)), glow);
            }
            Tint(MeshKit.Part(t, "ChestFire", BeastKit.Blob("colossusCavity", new Vector3(0.17f, 0.2f, 0.06f), 10, 6), Mat.Dark, new Vector3(0f, 0.37f, 0.06f)), new Color(0.06f, 0.03f, 0.02f));
            var keel = BeastKit.Curve(7, new Vector3(0f, 0.6f, 0.24f), new Vector3(0f, 0.4f, 0.3f), new Vector3(0f, 0.16f, 0.25f));
            Tint(MeshKit.Part(t, "Keel", BeastKit.Sweep("colossusKeel", keel, BeastKit.Taper(7, 0.04f, 0.026f), BeastKit.Fill(7, 0.022f), 6, Vector3.forward), Mat.Bone, Vector3.zero), bone);
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 5; i++)
                {
                    var front = keel[1 + i];
                    float w = 0.26f + Mathf.Sin((i + 0.5f) / 5f * Mathf.PI) * 0.07f;
                    var rib = BeastKit.Curve(9, front + new Vector3(s * 0.02f, 0f, 0f), new Vector3(s * w * 0.7f, front.y + 0.02f, 0.24f), new Vector3(s * w, front.y - 0.03f, 0.02f), new Vector3(s * w * 0.8f, front.y + 0.04f, -0.2f));
                    Tint(MeshKit.Part(t, "GreatRib", BeastKit.Sweep("colossusRib" + i + s, rib, BeastKit.Taper(9, 0.022f, 0.028f), BeastKit.Taper(9, 0.016f, 0.02f), 5), Mat.Bone, Vector3.zero), i % 2 == 0 ? bone : bone * 0.92f);
                }

            foreach (float s in new[] { -1f, 1f })
                for (int k = 0; k < 3; k++)
                {
                    var at = new Vector3(s * (0.28f + k * 0.045f), 0.66f - k * 0.06f, -0.06f + k * 0.08f);
                    BoneSkull(t, "ShoulderSkull", at, new Vector3(-10f + k * 10f, s * (35f + k * 25f), s * -10f), 0.95f - k * 0.1f, k == 1 ? old : bone, fire * 1.2f, glow);
                }

            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                if (arm == null) continue;
                float s = arm == rig.ArmL ? -1f : 1f;
                Tint(MeshKit.Part(arm, "UpperMass", BeastKit.Sweep("colossusUpper", BeastKit.Curve(6, new Vector3(0f, -0.08f, 0f), new Vector3(0.012f, -0.24f, 0.02f), new Vector3(0f, -0.4f, 0f)), new[] { 0.1f, 0.12f, 0.125f, 0.11f, 0.095f, 0.085f }, new[] { 0.095f, 0.11f, 0.115f, 0.1f, 0.09f, 0.08f }, 9), Mat.Bone, Vector3.zero), old);
                var club = MeshKit.Pivot(arm, "BoneClub", new Vector3(0f, -0.4f, 0f), new Vector3(180f, 0f, 0f));
                Tint(MeshKit.Part(club, "BoneClub", BeastKit.Blob("colossusClub", new Vector3(0.15f, 0.17f, 0.14f), 14, 10, p =>
                {
                    float y = (p.y + 0.17f) / 0.34f;
                    float taper = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(y * 1.6f));
                    p.x *= taper; p.z *= taper;
                    p += p.normalized * 0.016f * Mathf.Sin(p.x * 37f) * Mathf.Sin(p.z * 33f + p.y * 21f);
                    return p;
                }), Mat.Bone, new Vector3(0f, 0.17f, 0f)), bone);
                foreach (float y in new[] { 0.06f, 0.15f })
                    Tint(MeshKit.Part(club, "BoneClub", BeastKit.Sweep("colossusClubBand" + y, BeastKit.Ellipse(new Vector3(0f, y, 0f), new Vector3(0.1f + y * 0.35f, 0f, 0f), new Vector3(0f, 0f, 0.095f + y * 0.33f), 14), BeastKit.Fill(14, 0.016f), BeastKit.Fill(14, 0.014f), 5, null, false, true), Mat.Bone, Vector3.zero), old * 1.05f);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 60f + 30f;
                    var dir = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.25f + (k % 2) * 0.35f, 1f);
                    Tint(MeshKit.Part(club, "Spur", BeastKit.Horn(0.13f + (k % 2) * 0.04f, 0.028f, 12f, 0f, 2, 5, 5), Mat.Bone, new Vector3(0f, 0.2f + (k % 2) * 0.06f, 0f) + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.12f), Quaternion.FromToRotation(Vector3.up, dir).eulerAngles), old);
                }
                Tint(MeshKit.Part(arm, "Elbow", BeastKit.Horn(0.2f, 0.04f, 18f, 0f, 3, 6, 6), Mat.Bone, new Vector3(0f, -0.36f, -0.08f), new Vector3(-120f, 0f, 0f)), bone);
                Tint(MeshKit.Part(arm, "Elbow", BeastKit.Blob("colossusElbowCap", new Vector3(0.07f, 0.06f, 0.06f), 8, 6), Mat.Bone, new Vector3(0f, -0.37f, -0.05f)), old * 1.1f);
                Tint(MeshKit.Part(arm, "ShoulderKnot", BeastKit.Blob("colossusKnot", new Vector3(0.14f, 0.11f, 0.13f), 12, 8, p => p + p.normalized * 0.012f * Mathf.Sin(p.x * 45f + p.z * 30f)), Mat.Bone, new Vector3(0.02f * s, -0.02f, 0f)), old);
            }

            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                if (leg == null) continue;
                Tint(MeshKit.Part(leg, "ThighMass", BeastKit.Sweep("colossusThigh", BeastKit.Curve(6, new Vector3(0f, -0.24f, 0f), new Vector3(0f, -0.42f, 0.03f), new Vector3(0f, -0.58f, 0.01f)), new[] { 0.13f, 0.135f, 0.125f, 0.11f, 0.095f, 0.085f }, new[] { 0.12f, 0.13f, 0.12f, 0.105f, 0.09f, 0.08f }, 9), Mat.Bone, Vector3.zero), old);
                Tint(MeshKit.Part(leg, "ThighMass", BeastKit.Blob("colossusKnee", new Vector3(0.075f, 0.07f, 0.06f), 8, 6), Mat.Bone, new Vector3(0f, -0.6f, 0.07f)), bone);
                Tint(MeshKit.Part(leg, "ShinMass", BeastKit.Sweep("colossusShin", BeastKit.Curve(6, new Vector3(0f, -0.64f, 0f), new Vector3(0f, -0.8f, -0.015f), new Vector3(0f, -0.94f, 0f)), new[] { 0.1f, 0.105f, 0.098f, 0.088f, 0.08f, 0.085f }, new[] { 0.095f, 0.1f, 0.092f, 0.082f, 0.075f, 0.08f }, 8), Mat.Bone, Vector3.zero), bone);
                var hoof = MeshKit.Pivot(leg, "Hoof", new Vector3(0f, -0.92f, 0.04f));
                foreach (float x in new[] { -0.042f, 0.042f })
                    Tint(MeshKit.Part(hoof, "Hoof", BeastKit.Blob("colossusHoof", new Vector3(0.05f, 0.05f, 0.11f), 10, 6, p =>
                    {
                        if (p.y < -0.025f) p.y = -0.025f - (p.y + 0.025f) * 0.2f;
                        p.y -= p.z * 0.25f;
                        return p;
                    }), Mat.Bone, new Vector3(x, 0f, 0.02f), new Vector3(0f, x * -120f, 0f)), old * 0.85f);
                Tint(MeshKit.Part(hoof, "Hoof", BeastKit.Sweep("colossusFetlock", BeastKit.Ellipse(new Vector3(0f, 0.04f, -0.01f), new Vector3(0.09f, 0f, 0f), new Vector3(0f, 0f, 0.085f), 12), BeastKit.Fill(12, 0.02f), BeastKit.Fill(12, 0.016f), 5, null, false, true), Mat.Bone, Vector3.zero), old);
                foreach (float x in new[] { -0.05f, 0.05f })
                    Tint(MeshKit.Part(hoof, "Hoof", BeastKit.Claw(0.05f, 0.014f, 30f, 0.7f, 4, 3), Mat.Bone, new Vector3(x, 0.03f, -0.08f), new Vector3(150f, 0f, 0f)), old * 0.9f);
            }

            Tint(MeshKit.Part(head, "BeastSkull", BeastKit.Blob("colossusSkull", new Vector3(0.155f, 0.14f, 0.18f), 16, 11, p =>
            {
                if (p.y > 0.06f) p.x *= 1f - 0.2f * (p.y - 0.06f) / 0.08f;
                if (p.z > 0.04f && p.y < 0.02f) p.x *= 0.85f;
                if (p.y < -0.06f) p.y = -0.06f + (p.y + 0.06f) * 0.5f;
                return p;
            }), Mat.Bone, new Vector3(0f, 0.15f, 0.02f), new Vector3(-8f, 0f, 0f)), bone);
            var snout = BeastKit.Curve(6, new Vector3(0f, 0.11f, 0.1f), new Vector3(0f, 0.09f, 0.18f), new Vector3(0f, 0.07f, 0.25f));
            Tint(MeshKit.Part(head, "Snout", BeastKit.Sweep("colossusSnout", snout, new[] { 0.1f, 0.095f, 0.088f, 0.08f, 0.074f, 0.07f }, new[] { 0.075f, 0.07f, 0.064f, 0.058f, 0.054f, 0.05f }, 10, Vector3.up), Mat.Bone, Vector3.zero), old);
            Tint(MeshKit.Part(head, "Snout", BeastKit.Sweep("colossusBrow", BeastKit.Curve(7, new Vector3(-0.13f, 0.2f, 0.12f), new Vector3(0f, 0.22f, 0.2f), new Vector3(0.13f, 0.2f, 0.12f)), BeastKit.Fill(7, 0.028f), BeastKit.Fill(7, 0.022f), 6, Vector3.up), Mat.Bone, Vector3.zero), bone * 1.05f);
            foreach (float x in new[] { -0.022f, 0.022f })
                MeshKit.Part(head, "Maw", BeastKit.Egg(new Vector3(0.014f, 0.01f, 0.01f), 6, 4), Mat.Dark, new Vector3(x, 0.09f, 0.315f));
            MeshKit.Part(head, "Maw", BeastKit.Blob("colossusMaw", new Vector3(0.07f, 0.02f, 0.06f), 10, 5), Mat.Dark, new Vector3(0f, 0.025f, 0.24f));
            Tint(MeshKit.Part(head, "Maw", BeastKit.Blob("colossusJaw", new Vector3(0.085f, 0.03f, 0.1f), 10, 6, p => { if (p.y > 0f) p.y *= 0.4f; return p; }), Mat.Bone, new Vector3(0f, 0f, 0.2f), new Vector3(6f, 0f, 0f)), old * 0.92f);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.06f + i * 0.024f;
                float len = Mathf.Abs(x) > 0.04f ? 0.055f : 0.038f;
                Tint(MeshKit.Part(head, "Fang", BeastKit.Claw(len, 0.011f, 10f, 0.75f, 5, 4), Mat.Bone, new Vector3(x, 0.05f, 0.27f - Mathf.Abs(x) * 0.6f), new Vector3(175f, 0f, 0f)), bone);
                Tint(MeshKit.Part(head, "Fang", BeastKit.Claw(len * 0.7f, 0.009f, 10f, 0.75f, 4, 3), Mat.Bone, new Vector3(x + 0.012f, 0.012f, 0.26f - Mathf.Abs(x) * 0.6f), Vector3.zero), old);
            }
            foreach (float x in new[] { -0.058f, 0.058f })
            {
                MeshKit.Part(head, "DeepSocket", BeastKit.Egg(new Vector3(0.036f, 0.028f, 0.02f), 8, 5), Mat.Dark, new Vector3(x, 0.17f, 0.18f));
                Glow(MeshKit.Part(head, "SocketFire", BeastKit.Egg(new Vector3(0.013f, 0.01f, 0.006f), 6, 4), Mat.Glow, new Vector3(x, 0.168f, 0.195f)), fire * 1.6f, glow);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Horn(head, "Tusk", new Vector3(s * 0.08f, 0.04f, 0.22f), new Vector3(70f, 0f, s * -20f), 0.08f, 0.025f, -35f, bone, Mat.Bone);
                Horn(head, "RamHorn", new Vector3(s * 0.13f, 0.24f, -0.02f), new Vector3(-20f, 0f, s * -80f), 0.14f, 0.05f, -55f, old, Mat.Bone);
            }
            rig.StrideLength = 1.5f;
            AddGlow(rig, glow);
        }

        public static void Drowned(HumanoidRig rig)
        {
            var t = rig.Torso; var head = rig.Head;
            if (t == null || head == null) return;
            Strip(head, "IceShard");
            Strip(t, "FrostMantle");
            var sea = new Color(0.3f, 0.95f, 0.85f);
            Thaw(rig, sea * 0.3f);
            var glow = PlateKit.Armour(rig, new PlateKit.Look { Plate = new Color(0.3f, 0.4f, 0.36f), Trim = new Color(0.52f, 0.4f, 0.2f), Glow = sea, ClosedHelm = true });
            GothicKit.Cloak(t, new Color(0.1f, 0.2f, 0.15f), 1.2f, 0.32f, new Color(0.3f, 0.32f, 0.2f), true);

            var rng = new System.Random(7);
            foreach (var part in new[] { t, rig.ArmL, rig.ArmR, rig.LegL, rig.LegR, head })
            {
                if (part == null) continue;
                for (int i = 0; i < 6; i++)
                {
                    float a = (float)rng.NextDouble() * 360f;
                    bool body = part == t;
                    var at = body ? new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.22f, 0.1f + (float)rng.NextDouble() * 0.45f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.18f)
                        : part == head ? new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.16f, 0.02f + (float)rng.NextDouble() * 0.22f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.16f)
                        : new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.09f, -0.2f - (float)rng.NextDouble() * 0.6f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.09f);
                    Tint(MeshKit.Part(part, "Barnacle", BeastKit.Sweep("gkBarnacle", new[] { Vector3.zero, new Vector3(0f, 0.016f, 0f), new Vector3(0f, 0.028f, 0f), new Vector3(0f, 0.031f, 0f) }, new[] { 0.03f, 0.024f, 0.015f, 0.009f }, new[] { 0.03f, 0.024f, 0.015f, 0.009f }, 7, null, false), Mat.Rubble,
                        at, Quaternion.LookRotation(new Vector3(at.x, 0f, at.z).normalized + Vector3.up * 0.01f).eulerAngles + new Vector3(90f, 0f, 0f)), new Color(0.72f, 0.7f, 0.6f));
                }
            }

            for (int i = 0; i < 14; i++)
            {
                float a = i * 360f / 14f;
                var at = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.25f, 0.18f + i * 0.02f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.21f);
                Tint(MeshKit.Part(t, "ChainLink", ItemKit.Torus(0.022f, 0.006f, 10, 4), Mat.Steel, at, new Vector3(90f, a + 90f, i % 2 == 0 ? 0f : 90f), new Vector3(1.4f, 1f, 1f)), new Color(0.32f, 0.26f, 0.2f));
            }
            if (rig.Hips != null)
            {
                var anchor = MeshKit.Pivot(rig.Hips, "Anchor", new Vector3(0.24f, -0.2f, -0.05f), new Vector3(0f, 0f, 8f));
                var iron = new Color(0.3f, 0.36f, 0.32f);
                var rust = new Color(0.42f, 0.28f, 0.18f);
                Tint(MeshKit.Part(anchor, "Ring", ItemKit.Torus(0.04f, 0.011f, 14, 5), Mat.Steel, new Vector3(0f, 0.03f, 0f)), rust);
                Tint(MeshKit.Part(anchor, "Shank", BeastKit.Sweep("anchorShank", new[] { new Vector3(0f, -0.01f, 0f), new Vector3(0f, -0.2f, 0f), new Vector3(0f, -0.4f, 0f) }, new[] { 0.016f, 0.02f, 0.026f }, new[] { 0.016f, 0.02f, 0.026f }, 8), Mat.Steel, Vector3.zero), iron);
                Tint(MeshKit.Part(anchor, "Stock", BeastKit.Sweep("anchorStock", new[] { new Vector3(0f, -0.06f, -0.17f), new Vector3(0f, -0.06f, 0f), new Vector3(0f, -0.06f, 0.17f) }, new[] { 0.012f, 0.018f, 0.012f }, new[] { 0.012f, 0.018f, 0.012f }, 7), Mat.Wood, Vector3.zero), new Color(0.26f, 0.2f, 0.14f));
                foreach (float z in new[] { -0.17f, 0.17f })
                    Tint(MeshKit.Part(anchor, "Stock", BeastKit.Egg(new Vector3(0.018f, 0.018f, 0.014f), 6, 4), Mat.Steel, new Vector3(0f, -0.06f, z)), rust);
                Tint(MeshKit.Part(anchor, "Crown", BeastKit.Blob("anchorCrown", new Vector3(0.04f, 0.035f, 0.032f), 8, 6), Mat.Steel, new Vector3(0f, -0.41f, 0f)), iron);
                foreach (float s in new[] { -1f, 1f })
                {
                    var arm = BeastKit.Curve(7, new Vector3(0f, -0.41f, 0f), new Vector3(s * 0.12f, -0.4f, 0f), new Vector3(s * 0.19f, -0.3f, 0f), new Vector3(s * 0.2f, -0.2f, 0f));
                    Tint(MeshKit.Part(anchor, "Fluke", BeastKit.Sweep("anchorArm" + s, arm, BeastKit.Taper(7, 0.024f, 0.014f), BeastKit.Taper(7, 0.022f, 0.012f), 7), Mat.Steel, Vector3.zero), iron);
                    var palm = MeshKit.Pivot(anchor, "Fluke", arm[4], new Vector3(0f, 90f, s * -40f));
                    Tint(MeshKit.Part(palm, "Fluke", BeastKit.Extrude("anchorPalm", new[] { new Vector2(-0.045f, -0.03f), new Vector2(0.045f, -0.03f), new Vector2(0.03f, 0.04f), new Vector2(0f, 0.08f), new Vector2(-0.03f, 0.04f) }, 0.012f, 0.004f), Mat.Steel, Vector3.zero), iron * 0.95f);
                    Tint(MeshKit.Part(anchor, "Fluke", BeastKit.Claw(0.05f, 0.012f, 12f, 0.6f, 5, 3), Mat.Steel, arm[6], new Vector3(0f, 0f, s * 20f)), iron * 1.1f);
                }
                for (int i = 0; i < 5; i++)
                {
                    var at = new Vector3((i % 2 == 0 ? 0.02f : -0.02f), -0.12f - i * 0.06f, 0f);
                    Tint(MeshKit.Part(anchor, "Barnacle", BeastKit.Egg(new Vector3(0.016f, 0.012f, 0.016f), 6, 3), Mat.Rubble, at + new Vector3(0f, 0f, 0.018f), new Vector3(90f, 0f, 0f)), new Color(0.72f, 0.7f, 0.6f));
                }
                var weed = BeastKit.Curve(7, new Vector3(0f, -0.2f, 0.02f), new Vector3(0.05f, -0.3f, 0.04f), new Vector3(0.02f, -0.46f, 0.05f), new Vector3(0.06f, -0.56f, 0.04f));
                Tint(MeshKit.Part(anchor, "Weed", BeastKit.Sweep("anchorWeed", weed, BeastKit.Taper(7, 0.014f, 0.004f), BeastKit.Fill(7, 0.0025f), 4, Vector3.forward), Mat.Cloth, Vector3.zero), new Color(0.16f, 0.3f, 0.18f));
            }

            for (int i = 0; i < 4; i++)
            {
                float x = -0.045f + i * 0.03f;
                var run = BeastKit.Curve(6, new Vector3(x, 0.12f, 0.165f), new Vector3(x * 1.1f, 0.06f, 0.175f), new Vector3(x * 1.2f, -0.02f - 0.02f * (i % 2), 0.16f));
                Glow(MeshKit.Part(head, "Spill", BeastKit.Sweep("drownedSpill" + i, run, BeastKit.Taper(6, 0.007f, 0.003f), BeastKit.Taper(6, 0.004f, 0.002f), 4), Mat.Glow, Vector3.zero), sea * 0.35f, glow);
                Glow(MeshKit.Part(head, "Spill", BeastKit.Egg(new Vector3(0.005f, 0.008f, 0.005f), 5, 3), Mat.Glow, run[5] + Vector3.down * 0.008f), sea * 0.4f, glow);
            }
            AddGlow(rig, glow);
            rig.GlowColor = sea;
            rig.StrideLength = 1.4f;
        }

        public static void HollowKing(HumanoidRig rig)
        {
            var t = rig.Torso;
            if (t == null || rig.Head == null) return;
            var cold = new Color(0.4f, 0.75f, 1f);
            var glow = PlateKit.Armour(rig, new PlateKit.Look { Plate = new Color(0.17f, 0.17f, 0.2f), Trim = new Color(0.82f, 0.62f, 0.25f), Glow = cold, NoHelm = true });

            var plate = new Color(0.17f, 0.17f, 0.2f);
            var gold = new Color(0.82f, 0.62f, 0.25f);
            Tint(MeshKit.Part(t, "HollowPit", BeastKit.Blob("hollowPit", new Vector3(0.115f, 0.135f, 0.05f), 12, 7), Mat.Dark, new Vector3(0f, 0.4f, 0.17f)), new Color(0.02f, 0.02f, 0.03f));
            Glow(MeshKit.Part(t, "Hollow", BeastKit.Blob("hollowFlame", new Vector3(0.05f, 0.075f, 0.035f), 10, 7, p =>
            {
                float up = Mathf.Clamp01(p.y / 0.075f);
                p.x *= 1f - 0.55f * up;
                p.z *= 1f - 0.4f * up;
                p.x += 0.012f * Mathf.Sin(p.y * 60f) * up;
                return p;
            }), Mat.Glow, new Vector3(0f, 0.39f, 0.19f)), cold * 1.4f, glow);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f + 20f * Mathf.Sin(i * 2.3f);
                float len = 0.05f + 0.035f * Mathf.Abs(Mathf.Sin(i * 1.7f));
                var petal = MeshKit.Pivot(t, "TornEdge", new Vector3(0f, 0.4f, 0.2f) + Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.12f, 0f), new Vector3(-28f, 0f, a + 180f));
                Tint(MeshKit.Part(petal, "TornEdge", BeastKit.Extrude("hollowPetal" + i, new[] { new Vector2(-0.026f, 0f), new Vector2(0.024f, 0f), new Vector2(0.012f, len * 0.6f), new Vector2(0.004f, len), new Vector2(-0.006f, len * 0.7f), new Vector2(-0.016f, len * 0.45f) }, 0.008f, 0.002f), Mat.Steel, Vector3.zero), plate * (0.9f + 0.2f * Mathf.Abs(Mathf.Sin(i * 3.1f))));
            }
            Tint(MeshKit.Part(t, "HollowRim", BeastKit.Sweep("hollowRim", BeastKit.Ellipse(new Vector3(0f, 0.4f, 0.198f), new Vector3(0.126f, 0f, 0f), new Vector3(0f, 0.146f, 0f), 18), BeastKit.Fill(18, 0.009f), BeastKit.Fill(18, 0.007f), 4, Vector3.forward, false, true), Mat.Gold, Vector3.zero), gold * 0.8f);

            var collar = MeshKit.Pivot(t, "HighCollar", new Vector3(0f, 0.58f, -0.02f));
            Tint(MeshKit.Part(collar, "HighCollar", BeastKit.Sweep("kingCollarBack", BeastKit.Ellipse(Vector3.zero, new Vector3(0.18f, 0f, 0f), new Vector3(0f, 0f, -0.16f), 15, -10f, 190f), BeastKit.Fill(15, 0.012f), BeastKit.Fill(15, 0.012f), 4), Mat.Steel, Vector3.zero), plate);
            for (int i = 0; i < 4; i++)
            {
                float y = i * 0.07f, r = 0.18f + i * 0.028f;
                Tint(MeshKit.Part(collar, "HighCollar", BeastKit.Shell("kingCollar" + i, new Vector3(r, 0.08f, r * 0.92f), -30f, 40f, 95f, 265f, 0.012f, 16, 3), Mat.Steel, new Vector3(0f, y, 0f)), plate * (1f + i * 0.06f));
                Tint(MeshKit.Part(collar, "HighCollar", BeastKit.Sweep("kingCollarTrim" + i, BeastKit.Latitude(new Vector3(r, 0.08f, r * 0.92f), 40f, 95f, 265f, 14, 0.004f), BeastKit.Fill(14, 0.006f), BeastKit.Fill(14, 0.006f), 4), Mat.Gold, new Vector3(0f, y, 0f)), gold);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = -60f + i * 30f;
                var dir = Quaternion.Euler(0f, a + 180f, 0f) * new Vector3(0f, 1f, 0.45f);
                Tint(MeshKit.Part(t, "CollarSpike", BeastKit.Horn(0.16f + (i == 2 ? 0.05f : 0f), 0.022f, 8f, 0f, 3, 6, 6), Mat.Gold, new Vector3(0f, 0.84f, 0f) + Quaternion.Euler(0f, a + 180f, 0f) * new Vector3(0f, 0f, 0.22f), Quaternion.FromToRotation(Vector3.up, dir).eulerAngles), gold);
                Tint(MeshKit.Part(t, "CollarSpike", BeastKit.Egg(new Vector3(0.026f, 0.016f, 0.026f), 7, 4), Mat.Gold, new Vector3(0f, 0.84f, 0f) + Quaternion.Euler(0f, a + 180f, 0f) * new Vector3(0f, 0f, 0.22f)), gold * 0.85f);
            }
            AddGlow(rig, glow);
            rig.StrideLength = 1.5f;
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

        public static void Marrow(HumanoidRig rig, Color light)
        {
            var t = rig.Torso; var head = rig.Head;
            if (t == null || head == null) return;
            var glow = new List<Renderer>();
            var bone = new Color(0.8f, 0.74f, 0.62f);
            var old = new Color(0.6f, 0.54f, 0.44f);
            var wool = new Color(0.22f, 0.18f, 0.15f);
            Reclothe(rig, new Color(0.27f, 0.23f, 0.2f), light);

            var basket = MeshKit.Pivot(t, "BoneBasket", new Vector3(0f, 0.16f, -0.26f), new Vector3(-18f, 0f, 0f));
            var staves = new Vector3[9][];
            for (int i = 0; i < 9; i++)
            {
                float a = (90f + i * 22.5f) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a) * 0.8f);
                staves[i] = BeastKit.Curve(7, d * 0.15f, d * 0.27f + Vector3.up * 0.16f, d * 0.3f + Vector3.up * 0.36f, d * 0.26f + Vector3.up * 0.54f);
                Tint(MeshKit.Part(basket, "BasketStave", BeastKit.Sweep("marrowStave" + i, staves[i], BeastKit.Taper(7, 0.018f, 0.014f), BeastKit.Taper(7, 0.012f, 0.01f), 5), Mat.Bone, Vector3.zero), i % 2 == 0 ? bone : old);
                Tint(MeshKit.Part(basket, "BasketStave", BeastKit.Egg(new Vector3(0.022f, 0.02f, 0.02f), 6, 4), Mat.Bone, staves[i][6]), old * 1.1f);
            }
            for (int k = 0; k < 4; k++)
            {
                int row = 1 + k * 5 / 3;
                var hoop = new Vector3[9];
                for (int i = 0; i < 9; i++) hoop[i] = staves[i][row] + new Vector3(0f, 0.012f * ((i + k) % 2 == 0 ? 1f : -1f), 0f);
                Tint(MeshKit.Part(basket, "BasketRib", BeastKit.Sweep("marrowHoop" + k, BeastKit.Curve(17, hoop), BeastKit.Fill(17, 0.012f), BeastKit.Fill(17, 0.009f), 4), Mat.Bone, Vector3.zero), k % 2 == 0 ? bone * 0.95f : old);
            }
            Tint(MeshKit.Part(basket, "BasketRib", BeastKit.Blob("marrowBasketBase", new Vector3(0.17f, 0.04f, 0.13f), 12, 4), Mat.Bone, new Vector3(0f, 0.01f, -0.02f)), old * 0.9f);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.17f + i * 0.068f;
                var root = new Vector3(x, 0.3f, -0.08f - 0.03f * Mathf.Sin(i * 1.9f));
                var tip = root + new Vector3((i - 2.5f) * 0.05f, 0.34f + 0.08f * Mathf.Sin(i * 2.7f), -0.1f - 0.04f * (i % 2));
                Tint(MeshKit.Part(basket, "BasketBone", BeastKit.Sweep("marrowLong" + i, BeastKit.Curve(5, root, (root + tip) * 0.5f + Vector3.right * 0.01f, tip), BeastKit.Fill(5, 0.015f), BeastKit.Fill(5, 0.013f), 5), Mat.Bone, Vector3.zero), i % 3 == 0 ? old : bone);
                foreach (float k in new[] { -0.012f, 0.012f })
                    Tint(MeshKit.Part(basket, "BasketBone", BeastKit.Egg(new Vector3(0.017f, 0.02f, 0.017f), 6, 4), Mat.Bone, tip + new Vector3(k, 0.006f, 0f)), bone * 1.05f);
            }
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(-0.1f + i * 0.1f, 0.5f + (i == 1 ? 0.04f : 0f), -0.04f);
                Tint(MeshKit.Part(basket, "BasketSkull", BeastKit.Blob("marrowPileSkull", new Vector3(0.06f, 0.055f, 0.066f), 9, 6, p => { if (p.z > 0.02f && p.y < 0f) p.x *= 0.8f; return p; }), Mat.Bone, at, new Vector3(-30f + i * 20f, 160f + i * 25f, 0f)), i == 1 ? bone : old);
                foreach (float x in new[] { -0.02f, 0.02f })
                    MeshKit.Part(basket, "BasketSkull", BeastKit.Egg(new Vector3(0.014f, 0.012f, 0.008f), 5, 3), Mat.Dark, at + Quaternion.Euler(-30f + i * 20f, 160f + i * 25f, 0f) * new Vector3(x, 0.005f, 0.058f));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var strap = BeastKit.Curve(7, new Vector3(s * 0.14f, 0.62f, 0.08f), new Vector3(s * 0.2f, 0.66f, -0.06f), new Vector3(s * 0.18f, 0.5f, -0.24f), new Vector3(s * 0.15f, 0.2f, -0.28f));
                Tint(MeshKit.Part(t, "BasketStrap", BeastKit.Sweep("marrowStrap" + s, strap, BeastKit.Fill(7, 0.02f), BeastKit.Fill(7, 0.006f), 4), Mat.Leather, Vector3.zero), new Color(0.28f, 0.2f, 0.14f));
            }

            BeastKit.Put(t, "Shawl", BeastKit.Drape("marrowShawl", new[] { new Vector2(0.15f, 0.62f), new Vector2(0.27f, 0.54f), new Vector2(0.33f, 0.4f), new Vector2(0.34f, 0.26f) }, 0f, 360f, 11, 0.022f, 0.08f, 3, 0.9f, 0.01f, 36, 6), Mat.Cloth, wool, Vector3.zero);
            BeastKit.Put(t, "Shawl", BeastKit.Drape("marrowShawlUnder", new[] { new Vector2(0.27f, 0.42f), new Vector2(0.31f, 0.3f), new Vector2(0.33f, 0.16f) }, 0f, 360f, 9, 0.02f, 0.06f, 8, 0.9f, 0.008f, 32, 4), Mat.Cloth, wool * 0.8f, Vector3.zero);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                var at = new Vector3(Mathf.Sin(a) * 0.33f, 0.24f - 0.03f * Mathf.Abs(Mathf.Sin(i * 2.1f)), Mathf.Cos(a) * 0.3f);
                Tint(MeshKit.Part(t, "ShawlTassel", BeastKit.Rod(at, at + new Vector3(0f, -0.06f, 0f), 0.006f, 0.003f, 4), Mat.Cloth, Vector3.zero), wool * 0.7f);
            }

            var crown = MeshKit.Pivot(head, "FingerCrown", new Vector3(0f, 0.14f, -0.07f));
            Tint(MeshKit.Part(crown, "FingerBand", BeastKit.Sweep("marrowCrownBand", BeastKit.Ellipse(Vector3.zero, new Vector3(0.12f, 0f, 0f), new Vector3(0f, 0.02f, 0.1f), 16, -110f, 110f), BeastKit.Fill(16, 0.016f), BeastKit.Fill(16, 0.012f), 5), Mat.Bone, Vector3.zero), old);
            for (int i = 0; i < 9; i++)
            {
                float a = -72f + i * 18f;
                float len = 0.42f + (i % 2 == 0 ? 0.14f : 0f) - Mathf.Abs(a) / 72f * 0.12f;
                var finger = MeshKit.Pivot(head, "FingerBone", new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.11f, 0.14f, -0.07f), new Vector3(-14f, 0f, -a * 0.75f));
                float l0 = len * 0.42f, l1 = len * 0.32f, l2 = len * 0.26f;
                var j1 = new Vector3(0f, l0, 0f);
                var j2 = j1 + Quaternion.Euler(-14f, 0f, 0f) * new Vector3(0f, l1, 0f);
                var j3 = j2 + Quaternion.Euler(-30f, 0f, 0f) * new Vector3(0f, l2, 0f);
                Tint(MeshKit.Part(finger, "Phalanx", BeastKit.Sweep("marrowPhalanxA" + i, new[] { Vector3.zero, j1 * 0.5f, j1 }, new[] { 0.017f, 0.012f, 0.015f }, new[] { 0.016f, 0.011f, 0.014f }, 6), Mat.Bone, Vector3.zero), bone);
                Tint(MeshKit.Part(finger, "Knuckle", BeastKit.Egg(new Vector3(0.019f, 0.017f, 0.018f), 6, 4), Mat.Bone, j1), old);
                Tint(MeshKit.Part(finger, "Phalanx", BeastKit.Sweep("marrowPhalanxB" + i, new[] { j1, (j1 + j2) * 0.5f, j2 }, new[] { 0.013f, 0.0095f, 0.012f }, new[] { 0.012f, 0.009f, 0.011f }, 6), Mat.Bone, Vector3.zero), bone);
                Tint(MeshKit.Part(finger, "Knuckle", BeastKit.Egg(new Vector3(0.015f, 0.013f, 0.014f), 6, 4), Mat.Bone, j2), old);
                Tint(MeshKit.Part(finger, "Phalanx", BeastKit.Claw(l2 + 0.02f, 0.011f, 24f, 0.7f, 5, 4), Mat.Bone, j2, new Vector3(-30f, 0f, 0f)), bone * 1.04f);
            }

            foreach (float side in new[] { -1f, 1f })
                for (int k = 0; k < 3; k++)
                {
                    var root = new Vector3(side * (0.12f + k * 0.03f), 0.56f + k * 0.03f, -0.08f - k * 0.05f);
                    var rib = BeastKit.Curve(8, root, root + new Vector3(side * 0.16f, 0.12f - k * 0.02f, 0.02f), root + new Vector3(side * 0.3f, 0.06f - k * 0.04f, 0.06f), root + new Vector3(side * 0.34f, -0.06f - k * 0.05f, 0.1f));
                    Tint(MeshKit.Part(t, "ShoulderRib", BeastKit.Sweep("marrowShoulderRib" + k + side, rib, BeastKit.Taper(8, 0.02f, 0.008f), BeastKit.Taper(8, 0.013f, 0.006f), 5), Mat.Bone, Vector3.zero), k == 1 ? old : bone);
                }

            for (int i = 0; i < 8; i++)
            {
                float a = (-100f + i * 28.5f) * Mathf.Deg2Rad;
                var top = new Vector3(Mathf.Sin(a) * 0.34f, 0.26f, Mathf.Cos(a) * 0.31f);
                int beads = 3 + i % 3;
                var cord = BeastKit.Curve(beads * 2 + 1, top, top + new Vector3(0.01f, -0.05f * beads * 0.5f, 0.012f), top + new Vector3(0f, -0.055f * beads, 0.02f));
                Tint(MeshKit.Part(t, "Strand", BeastKit.Sweep("marrowCord" + beads, System.Array.ConvertAll(cord, c => c - top), BeastKit.Fill(cord.Length, 0.003f), BeastKit.Fill(cord.Length, 0.003f), 3), Mat.Cloth, top), new Color(0.3f, 0.24f, 0.18f));
                for (int k = 0; k < beads; k++)
                {
                    var at = cord[k * 2 + 1];
                    var m = (i + k) % 3 == 0 ? BeastKit.Blob("marrowVertBead", new Vector3(0.022f, 0.014f, 0.02f), 8, 4, p => p + new Vector3(0f, 0f, p.z < 0f ? -0.012f : 0f)) : (i + k) % 3 == 1 ? BeastKit.Sweep("marrowKnuckleBead", new[] { new Vector3(0f, -0.018f, 0f), Vector3.zero, new Vector3(0f, 0.018f, 0f) }, new[] { 0.011f, 0.007f, 0.011f }, new[] { 0.01f, 0.006f, 0.01f }, 5) : BeastKit.Claw(0.03f, 0.008f, 20f, 0.7f, 4, 3);
                    Tint(MeshKit.Part(t, "Strand", m, Mat.Bone, at, new Vector3(0f, a * Mathf.Rad2Deg + k * 40f, (i + k) % 3 == 2 ? 180f : 0f)), k % 2 == 0 ? bone : old);
                }
            }

            var cradle = MeshKit.Pivot(t, "Cradle", new Vector3(0f, 0.28f, 0.2f), new Vector3(10f, 0f, 0f));
            Tint(MeshKit.Part(cradle, "Cradle", BeastKit.Shell("marrowCradle", new Vector3(0.2f, 0.1f, 0.13f), -90f, 0f, -180f, 180f, 0.014f, 18, 5), Mat.Bone, new Vector3(0f, 0.09f, 0f)), old);
            for (int i = 0; i < 7; i++)
            {
                float a = (i / 6f - 0.5f) * 170f * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * 0.2f, 0.09f, Mathf.Cos(a) * 0.13f);
                Tint(MeshKit.Part(cradle, "Cradle", BeastKit.Sweep("marrowCradleRib" + i, BeastKit.Curve(5, at, at * 1.08f + Vector3.up * 0.05f, at * 0.95f + Vector3.up * 0.08f), BeastKit.Taper(5, 0.012f, 0.006f), BeastKit.Taper(5, 0.009f, 0.005f), 4), Mat.Bone, Vector3.zero), bone);
            }
            Tint(MeshKit.Part(cradle, "Cradle", BeastKit.Sweep("marrowCradleLip", BeastKit.Ellipse(new Vector3(0f, 0.09f, 0f), new Vector3(0.2f, 0f, 0f), new Vector3(0f, 0f, 0.13f), 20), BeastKit.Fill(20, 0.012f), BeastKit.Fill(20, 0.01f), 4, null, false, true), Mat.Bone, Vector3.zero), bone * 0.95f);
            Tint(MeshKit.Part(cradle, "Swaddle", BeastKit.Blob("marrowSwaddle", new Vector3(0.17f, 0.05f, 0.1f), 12, 5, p => p + Vector3.up * 0.008f * Mathf.Sin(p.x * 50f)), Mat.Cloth, new Vector3(0f, 0.085f, 0f)), new Color(0.5f, 0.44f, 0.36f));
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(-0.08f + i * 0.08f, 0.36f + (i == 1 ? 0.03f : 0f), 0.22f);
                var tilt = new Vector3(-8f, (i - 1) * 22f, (i - 1) * -10f);
                Tint(MeshKit.Part(t, "BabySkull", BeastKit.Blob("marrowBabySkull", new Vector3(0.05f, 0.048f, 0.052f), 10, 7, p =>
                {
                    if (p.y > 0.01f) { p.x *= 1.06f; p.z *= 1.04f; }
                    if (p.z > 0.02f && p.y < -0.01f) p.x *= 0.78f;
                    return p;
                }), Mat.Bone, at, tilt), bone);
                Tint(MeshKit.Part(t, "BabySkull", BeastKit.Blob("marrowBabyJaw", new Vector3(0.028f, 0.012f, 0.022f), 7, 4), Mat.Bone, at + Quaternion.Euler(tilt) * new Vector3(0f, -0.042f, 0.026f), tilt), old);
                foreach (float x in new[] { -0.018f, 0.018f })
                {
                    MeshKit.Part(t, "BabySocket", BeastKit.Egg(new Vector3(0.013f, 0.012f, 0.006f), 6, 4), Mat.Dark, at + Quaternion.Euler(tilt) * new Vector3(x, 0.002f, 0.045f), tilt);
                    Glow(MeshKit.Part(t, "BabyEye", BeastKit.Egg(new Vector3(0.006f, 0.006f, 0.004f), 5, 3), Mat.Glow, at + Quaternion.Euler(tilt) * new Vector3(x, 0.002f, 0.049f)), light * 1.2f, glow);
                }
            }
            AddGlow(rig, glow);
        }

        public static void Fisher(HumanoidRig rig)
        {
            var t = rig.Torso;
            if (t == null) return;
            Thaw(rig, new Color(0.3f, 0.9f, 0.95f) * 0.3f);
            var hide = new Color(0.16f, 0.22f, 0.2f);
            var fin = new Color(0.3f, 0.4f, 0.36f);
            var rust = new Color(0.36f, 0.24f, 0.16f);
            var spineTint = new Color(0.7f, 0.68f, 0.58f);

            Tint(MeshKit.Part(t, "Hump", BeastKit.Blob("fisherHump", new Vector3(0.34f, 0.26f, 0.28f), 18, 12, p =>
            {
                if (p.z > 0f) p.z *= 0.5f;
                float a = Mathf.Atan2(p.x, p.z);
                p += p.normalized * (0.012f * Mathf.Sin(p.y * 40f) + 0.008f * Mathf.Sin(a * 7f));
                return p;
            }), Mat.Leather, new Vector3(0f, 0.52f, -0.16f)), hide);
            for (int i = 0; i < 12; i++)
            {
                float a = (i * 47f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * 0.26f, 0.42f + 0.18f * BeastKit.Hash(i), -0.16f - Mathf.Abs(Mathf.Cos(a)) * 0.2f);
                Tint(MeshKit.Part(t, "Hump", BeastKit.Egg(new Vector3(0.022f, 0.016f, 0.022f), 6, 4), Mat.Leather, at), hide * 1.35f);
            }

            var bases = new Vector3[6];
            var tips = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                float y = 0.75f - i * 0.11f, len = 0.36f - Mathf.Abs(i - 1.5f) * 0.05f;
                bases[i] = new Vector3(0f, y, -0.36f + i * 0.02f);
                tips[i] = bases[i] + Quaternion.Euler(-60f + i * 6f, 0f, 0f) * Vector3.up * len;
                Tint(MeshKit.Part(t, "FinSpine", BeastKit.Sweep("fisherSpine" + i, BeastKit.Curve(6, bases[i], Vector3.Lerp(bases[i], tips[i], 0.5f) + Vector3.back * 0.02f, tips[i]), BeastKit.Taper(6, 0.016f, 0.002f), BeastKit.Taper(6, 0.014f, 0.002f), 5), Mat.Bone, Vector3.zero), spineTint);
            }
            Tint(MeshKit.Part(t, "FinWeb", BeastKit.Patch("fisherFin", 20, 6, (u, v) =>
            {
                float f = u * 5f;
                int i = Mathf.Min(4, Mathf.FloorToInt(f));
                float k = f - i;
                var b = Vector3.Lerp(bases[i], bases[i + 1], k);
                var tip = Vector3.Lerp(tips[i], tips[i + 1], k);
                float scallop = 1f - 0.28f * Mathf.Sin(k * Mathf.PI);
                return Vector3.Lerp(b, tip, v * scallop) + Vector3.right * 0.004f * Mathf.Sin(u * 40f);
            }, 0.004f, new Vector3(0.1f, 0.5f, -0.3f)), Mat.Cloth, Vector3.zero), fin);

            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                if (arm == null) continue;
                float s = arm == rig.ArmL ? -1f : 1f;
                var path = BeastKit.Curve(8, new Vector3(0f, -0.1f, 0f), new Vector3(0f, -0.34f, 0.02f), new Vector3(0f, -0.64f, 0.01f));
                Tint(MeshKit.Part(arm, "ArmHide", BeastKit.Sweep("fisherArm", path, new[] { 0.075f, 0.072f, 0.066f, 0.06f, 0.062f, 0.058f, 0.052f, 0.048f }, new[] { 0.07f, 0.068f, 0.062f, 0.056f, 0.058f, 0.054f, 0.048f, 0.045f }, 8), Mat.Leather, Vector3.zero), hide);
                Tint(MeshKit.Part(arm, "ArmWeb", BeastKit.Patch("fisherArmWeb", 10, 4, (u, v) =>
                {
                    float y = Mathf.Lerp(-0.08f, -0.55f, u);
                    float reach = 0.16f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.15f, 1f, u)) * (1f - 0.25f * Mathf.Sin(u * Mathf.PI * 4f) * v);
                    return new Vector3(0f, y + v * 0.03f, -0.05f - reach * v);
                }, 0.004f, new Vector3(0.05f, -0.3f, -0.08f)), Mat.Cloth, Vector3.zero), fin);
                for (int k = 0; k < 4; k++)
                    Tint(MeshKit.Part(arm, "ArmWeb", BeastKit.Rod(new Vector3(0f, -0.12f - k * 0.13f, -0.06f), new Vector3(0f, -0.1f - k * 0.13f, -0.06f - 0.13f * Mathf.Sin(Mathf.PI * (0.25f + k * 0.22f))), 0.006f, 0.002f, 4), Mat.Bone, Vector3.zero), spineTint);
                for (int k = 0; k < 3; k++)
                    Tint(MeshKit.Part(arm, "HookClaw", BeastKit.Claw(0.14f, 0.016f, 70f, 0.6f, 5, 6), Mat.Bone, new Vector3((k - 1) * 0.03f, -0.66f, 0.03f), new Vector3(170f, 0f, (k - 1) * 12f)), spineTint);
                Tint(MeshKit.Part(arm, "HookClaw", BeastKit.Blob("fisherKnuckles", new Vector3(0.06f, 0.035f, 0.05f), 9, 5), Mat.Leather, new Vector3(0f, -0.65f, 0.02f)), hide * 1.1f);
            }

            var belt = rig.Hips != null ? rig.Hips : t;
            Tint(MeshKit.Part(belt, "NetLink", BeastKit.Sweep("fisherNetRope", BeastKit.Ellipse(new Vector3(0f, -0.04f, 0f), new Vector3(0.23f, 0f, 0f), new Vector3(0f, 0f, 0.2f), 20, -100f, 100f), BeastKit.Fill(20, 0.014f), BeastKit.Fill(20, 0.014f), 5), Mat.Wood, Vector3.zero), rust * 1.3f);
            const int cols = 9, rows = 5;
            Vector3 Knot(int c, int r)
            {
                float a = (-80f + c * 20f) * Mathf.Deg2Rad;
                float sag = r * 0.075f + 0.01f * Mathf.Sin(c * 1.7f + r);
                float bulge = 1f + 0.06f * r - 0.012f * r * r;
                return new Vector3(Mathf.Sin(a) * 0.23f * bulge, -0.05f - sag, Mathf.Cos(a) * 0.2f * bulge);
            }
            for (int c = 0; c < cols; c++)
            {
                var strand = new Vector3[rows];
                for (int r = 0; r < rows; r++) strand[r] = Knot(c, r);
                Tint(MeshKit.Part(belt, "NetLink", BeastKit.Sweep("fisherNetCol" + c, strand, BeastKit.Fill(rows, 0.004f), BeastKit.Fill(rows, 0.004f), 3), Mat.Cloth, Vector3.zero), new Color(0.42f, 0.38f, 0.3f));
            }
            for (int r = 1; r < rows; r++)
            {
                var strand = new Vector3[cols];
                for (int c = 0; c < cols; c++) strand[c] = Knot(c, r);
                Tint(MeshKit.Part(belt, "NetLink", BeastKit.Sweep("fisherNetRow" + r, BeastKit.Curve(cols * 2, strand), BeastKit.Fill(cols * 2, 0.004f), BeastKit.Fill(cols * 2, 0.004f), 3), Mat.Cloth, Vector3.zero), new Color(0.4f, 0.36f, 0.28f));
            }
            for (int c = 0; c < cols; c += 2)
            {
                var at = Knot(c, rows - 1);
                Tint(MeshKit.Part(belt, "NetHook", BeastKit.Horn(0.09f, 0.008f, -160f, 0f, 1, 5, 8), Mat.Steel, at, new Vector3(180f, (-80f + c * 20f), 0f)), rust);
                Tint(MeshKit.Part(belt, "NetHook", BeastKit.Egg(new Vector3(0.022f, 0.016f, 0.022f), 7, 4), Mat.Wood, Knot(c + 1 < cols ? c + 1 : c, 2), Vector3.zero), new Color(0.55f, 0.4f, 0.26f));
            }
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(24f, -5f, 4f),
                Head = new Vector3(-30f, 7f, -2f),
                ArmR = new Vector3(-26f, -4f, 10f),
                ArmL = new Vector3(-18f, 6f, -13f),
                LegR = new Vector3(-6f, 0f, 4f),
                LegL = new Vector3(6f, 0f, -4f),
                Hips = new Vector3(0f, 0f, -0.03f),
            };
        }

        public static void Rot(HumanoidRig rig)
        {
            var t = rig.Torso; var head = rig.Head;
            if (t == null || head == null) return;
            Strip(t, "Belly", "Pustule", "Stitch", "Strap", "Buckle", "Tap", "Vein", "WeakPoint");
            var glow = new List<Renderer>();
            var flesh = new Color(0.46f, 0.5f, 0.34f);
            var dark = new Color(0.3f, 0.32f, 0.22f);
            var bile = new Color(0.5f, 0.95f, 0.2f);
            var gutAt = new Vector3(0f, 0.1f, 0.12f);
            var gutR = new Vector3(0.38f, 0.34f, 0.34f);

            head.localScale *= 1.4f;
            head.localPosition += new Vector3(0f, 0.04f, 0.06f);
            Tint(MeshKit.Part(t, "Gut", BeastKit.Blob("rotGut", gutR, 24, 16, p =>
            {
                float low = Mathf.Clamp01(-p.y / 0.34f);
                p.z *= p.z > 0f ? 1f + 0.12f * low : 0.8f;
                p.y -= 0.06f * low * low;
                p.x *= 1f + 0.08f * low;
                p += p.normalized * 0.012f * Mathf.Sin(p.y * 26f + Mathf.Atan2(p.x, p.z) * 3f);
                return p;
            }), Mat.Bone, gutAt), flesh);
            MeshKit.Part(t, "Gut", BeastKit.Egg(new Vector3(0.018f, 0.024f, 0.01f), 6, 4), Mat.Dark, gutAt + new Vector3(0f, -0.06f, 0.375f));
            Tint(MeshKit.Part(t, "GutFold", BeastKit.Sweep("rotGutFold", BeastKit.Ellipse(gutAt + new Vector3(0f, -0.2f, 0.02f), new Vector3(0.36f, 0f, 0f), new Vector3(0f, -0.02f, 0.33f), 24), BeastKit.Fill(24, 0.05f), BeastKit.Fill(24, 0.04f), 6, Vector3.up, false, true), Mat.Bone, Vector3.zero), dark);
            Tint(MeshKit.Part(t, "GutFold", BeastKit.Sweep("rotChestFold", BeastKit.Ellipse(new Vector3(0f, 0.32f, 0.04f), new Vector3(0.33f, 0f, 0f), new Vector3(0f, 0f, 0.3f), 22, -80f, 260f), BeastKit.Fill(22, 0.04f), BeastKit.Fill(22, 0.03f), 6, Vector3.up), Mat.Bone, Vector3.zero), flesh * 0.9f);
            Tint(MeshKit.Part(t, "Chest", BeastKit.Blob("rotChest", new Vector3(0.37f, 0.25f, 0.28f), 18, 12, p =>
            {
                if (p.y > 0.12f) p.x *= 1f - 0.25f * (p.y - 0.12f) / 0.13f;
                return p;
            }), Mat.Bone, new Vector3(0f, 0.46f, 0f)), flesh);
            foreach (float s in new[] { -1f, 1f })
                Tint(MeshKit.Part(t, "Chest", BeastKit.Blob("rotMoob", new Vector3(0.12f, 0.09f, 0.06f), 10, 7, p => { if (p.y < 0f) p.z *= 1f + 0.3f * -p.y / 0.09f; return p; }), Mat.Bone, new Vector3(s * 0.13f, 0.4f, 0.21f), new Vector3(10f, s * 18f, 0f)), flesh * 0.96f);

            var wound = MeshKit.Pivot(t, "Wound", Vector3.zero);
            Vector3 OnGut(float deg, float y) => gutAt + new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * gutR.x * 0.97f, y, Mathf.Cos(deg * Mathf.Deg2Rad) * gutR.z * 1.05f);
            var gash = new Vector3[9];
            for (int i = 0; i < gash.Length; i++)
            {
                float a = -42f + i * 10.5f;
                gash[i] = OnGut(a, 0.04f + 0.03f * Mathf.Sin(i * 0.9f));
            }
            Glow(MeshKit.Part(wound, "WoundGlow", BeastKit.Sweep("rotGash", gash, BeastKit.Fill(9, 0.008f), new[] { 0.004f, 0.012f, 0.018f, 0.022f, 0.024f, 0.022f, 0.018f, 0.012f, 0.004f }, 5, Vector3.forward), Mat.Glow, Vector3.zero), bile * 0.8f, glow);
            foreach (float s in new[] { -1f, 1f })
            {
                var lip = System.Array.ConvertAll(gash, g => g + new Vector3(0f, s * 0.022f, 0.006f));
                Tint(MeshKit.Part(wound, "WoundLip", BeastKit.Sweep("rotGashLip" + s, lip, BeastKit.Taper(9, 0.014f, 0.014f), new[] { 0.004f, 0.01f, 0.014f, 0.016f, 0.017f, 0.016f, 0.014f, 0.01f, 0.004f }, 5), Mat.Bone, Vector3.zero), new Color(0.5f, 0.3f, 0.26f));
            }
            for (int i = 1; i < gash.Length - 1; i++)
                foreach (float s in new[] { -1f, 1f })
                    Tint(MeshKit.Part(wound, "WoundStitch", BeastKit.Rod(gash[i] + new Vector3(-0.012f * s, 0.04f, 0.01f), gash[i] + new Vector3(0.012f * s, -0.04f, 0.01f), 0.0035f, 0.0035f, 4), Mat.Leather, Vector3.zero), new Color(0.15f, 0.1f, 0.06f));
            for (int i = 0; i < 4; i++)
            {
                var drip = gash[2 + i * 2 - (i > 2 ? 1 : 0)];
                Glow(MeshKit.Part(wound, "WoundGlow", BeastKit.Sweep("rotDrip" + i, BeastKit.Curve(5, drip, drip + new Vector3(0f, -0.04f - 0.02f * i, 0.012f), drip + new Vector3(0.004f, -0.08f - 0.03f * (i % 2), 0.01f)), BeastKit.Taper(5, 0.008f, 0.004f), BeastKit.Taper(5, 0.006f, 0.003f), 4), Mat.Glow, Vector3.zero), bile * 0.7f, glow);
            }

            CharacterArt.StripFleshLimbs(rig);
            foreach (var (arm, s) in new[] { (rig.ArmL, -1f), (rig.ArmR, 1f) })
                if (arm != null) RotArm(rig.Torso, arm, s, flesh, dark);
            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                if (leg == null) continue;
                float s = leg == rig.LegL ? -1f : 1f;
                Tint(MeshKit.Part(leg, "FatLeg", BeastKit.Sweep("rotThigh", BeastKit.Curve(6, new Vector3(0f, -0.2f, 0f), new Vector3(0f, -0.4f, 0.02f), new Vector3(0f, -0.6f, 0.01f)), new[] { 0.14f, 0.15f, 0.145f, 0.13f, 0.115f, 0.1f }, new[] { 0.135f, 0.145f, 0.14f, 0.125f, 0.11f, 0.095f }, 10), Mat.Bone, Vector3.zero), flesh);
                Tint(MeshKit.Part(leg, "FatLeg", BeastKit.Blob("rotKneeFold", new Vector3(0.1f, 0.03f, 0.1f), 10, 4), Mat.Bone, new Vector3(0f, -0.6f, 0.012f)), dark);
                Tint(MeshKit.Part(leg, "FatShin", BeastKit.Sweep("rotShin", BeastKit.Curve(6, new Vector3(0f, -0.62f, 0f), new Vector3(0f, -0.74f, -0.02f), new Vector3(0f, -0.84f, 0f)), new[] { 0.11f, 0.12f, 0.112f, 0.1f, 0.092f, 0.095f }, new[] { 0.105f, 0.115f, 0.108f, 0.095f, 0.088f, 0.09f }, 9), Mat.Bone, Vector3.zero), dark);
                Tint(MeshKit.Part(leg, "FatShin", BeastKit.Blob("rotAnkleFold", new Vector3(0.105f, 0.03f, 0.105f), 10, 4), Mat.Bone, new Vector3(0f, -0.82f, 0f)), flesh * 0.9f);
                Tint(MeshKit.Part(leg, "FatFoot", BeastKit.Blob("rotFoot", new Vector3(0.1f, 0.05f, 0.16f), 12, 6, p =>
                {
                    p.y = Mathf.Max(p.y, -0.03f);
                    if (p.z > 0f) p.x *= 1f + 0.18f * p.z / 0.16f;
                    return p;
                }), Mat.Bone, new Vector3(s * 0.008f, -0.85f, 0.06f)), flesh * 0.92f);
                for (int k = 0; k < 3; k++)
                    Tint(MeshKit.Part(leg, "FatFoot", BeastKit.Claw(0.05f, 0.016f, 40f, 0.6f, 5, 4), Mat.Bone, new Vector3(s * 0.008f + (k - 1) * 0.05f, -0.865f, 0.2f - Mathf.Abs(k - 1) * 0.02f), new Vector3(84f, (k - 1) * 14f, 0f)), new Color(0.25f, 0.23f, 0.17f));
            }

            Tint(MeshKit.Part(head, "TornJaw", BeastKit.Blob("rotJaw", new Vector3(0.09f, 0.03f, 0.08f), 12, 6, p =>
            {
                if (p.y > 0f) p.y *= 0.4f;
                p.x *= 1f - 0.3f * Mathf.Clamp01(p.z / 0.08f);
                return p;
            }), Mat.Bone, new Vector3(0f, -0.05f, 0.1f), new Vector3(28f, 0f, 0f)), new Color(0.62f, 0.62f, 0.45f));
            Tint(MeshKit.Part(head, "TornJaw", BeastKit.Blob("rotJawFlesh", new Vector3(0.095f, 0.035f, 0.07f), 12, 6), Mat.Bone, new Vector3(0f, -0.06f, 0.07f), new Vector3(28f, 0f, 0f)), flesh * 0.85f);
            Tint(MeshKit.Part(head, "Gullet", BeastKit.Blob("rotMouthPit", new Vector3(0.07f, 0.045f, 0.03f), 10, 6), Mat.Dark, new Vector3(0f, 0.01f, 0.115f)), new Color(0.05f, 0.04f, 0.02f));
            Glow(MeshKit.Part(head, "Gullet", BeastKit.Blob("rotGullet", new Vector3(0.04f, 0.025f, 0.02f), 9, 5), Mat.Glow, new Vector3(0f, 0.005f, 0.105f)), bile * 0.9f, glow);
            Tint(MeshKit.Part(head, "Lip", BeastKit.Sweep("rotUpperLip", BeastKit.Curve(7, new Vector3(-0.08f, 0.02f, 0.1f), new Vector3(0f, 0.05f, 0.15f), new Vector3(0.08f, 0.02f, 0.1f)), BeastKit.Fill(7, 0.016f), BeastKit.Fill(7, 0.012f), 5, Vector3.up), Mat.Bone, Vector3.zero), new Color(0.48f, 0.34f, 0.28f));
            for (int i = 0; i < 7; i++)
            {
                float x = -0.06f + i * 0.02f;
                float a = (x / 0.08f) * 50f * Mathf.Deg2Rad;
                Tint(MeshKit.Part(head, "Tooth", BeastKit.Claw(0.028f + 0.012f * BeastKit.Hash(i), 0.008f, 12f, 0.75f, 4, 3), Mat.Bone, new Vector3(x, 0.04f, 0.1f + Mathf.Cos(a) * 0.045f), new Vector3(175f + 15f * BeastKit.Hash(i + 3), 0f, 10f * (BeastKit.Hash(i + 7) - 0.5f))), new Color(0.75f, 0.72f, 0.5f));
            }
            for (int i = 0; i < 5; i++)
            {
                float x = -0.045f + i * 0.0225f;
                Tint(MeshKit.Part(head, "Tooth", BeastKit.Claw(0.024f, 0.007f, 10f, 0.75f, 4, 3), Mat.Bone, new Vector3(x, -0.03f, 0.15f - Mathf.Abs(x) * 0.4f), new Vector3(-30f, 0f, 0f)), new Color(0.7f, 0.66f, 0.46f));
            }

            for (int h = 0; h < 3; h++)
            {
                var at = new Vector3(-0.16f + h * 0.16f, 0.5f - (h % 2) * 0.12f, -0.27f);
                var hook = MeshKit.Pivot(t, "Hook", at, new Vector3(0f, 0f, (h - 1) * 12f));
                Tint(MeshKit.Part(hook, "HookCurve", BeastKit.Horn(0.24f, 0.016f, -150f, 0f, 1, 6, 10), Mat.Steel, new Vector3(0f, -0.02f, -0.02f), new Vector3(180f, 90f, 0f)), new Color(0.35f, 0.25f, 0.2f));
                Tint(MeshKit.Part(hook, "HookCurve", BeastKit.Blob("rotHookPierce", new Vector3(0.03f, 0.022f, 0.016f), 8, 5), Mat.Bone, Vector3.zero), new Color(0.5f, 0.26f, 0.22f));
                for (int k = 0; k < 6; k++)
                    Tint(MeshKit.Part(hook, "HookChain", ItemKit.Torus(0.018f, 0.005f, 10, 4), Mat.Steel, new Vector3(0f, -0.12f - k * 0.04f, -0.12f - k * 0.012f), new Vector3(0f, k % 2 == 0 ? 0f : 90f, 90f), new Vector3(1f, 1f, 1.5f)), new Color(0.3f, 0.24f, 0.2f));
            }
            AddGlow(rig, glow);
            rig.Rest = new HumanoidRig.Stance
            {
                Torso = new Vector3(-7f, 5f, 4f),
                Head = new Vector3(7f, -6f, -5f),
                ArmR = new Vector3(-16f, -12f, 14f),
                ArmL = new Vector3(-8f, 14f, -17f),
                LegR = new Vector3(-5f, 0f, 6f),
                LegL = new Vector3(4f, 0f, -7f),
                Hips = new Vector3(0.025f, 0f, 0.04f),
            };
            rig.StrideLength = 1.35f;
        }

        private static void RotArm(Transform torso, Transform arm, float s, Color flesh, Color dark)
        {
            arm.localPosition = new Vector3(s * 0.34f, 0.62f, -0.02f);
            var crease = dark * 0.85f;
            Tint(MeshKit.Part(torso, "Trapezius", BeastKit.Sweep("rotTrap" + s, BeastKit.Curve(5, new Vector3(s * 0.08f, 0.76f, -0.04f), new Vector3(s * 0.2f, 0.74f, -0.05f), new Vector3(s * 0.33f, 0.66f, -0.03f)),
                new[] { 0.07f, 0.1f, 0.12f, 0.12f, 0.11f }, new[] { 0.08f, 0.11f, 0.12f, 0.12f, 0.11f }, 10), Mat.Bone, Vector3.zero), flesh);
            Tint(MeshKit.Part(arm, "Deltoid", BeastKit.Blob("rotDeltoid" + s, new Vector3(0.15f, 0.15f, 0.155f), 14, 10, p =>
            {
                float low = Mathf.Clamp01(-p.y / 0.15f);
                p.x *= 1f - 0.2f * low * (p.x * s < 0f ? 1f : 0.3f);
                p.y -= 0.03f * low * low;
                p += p.normalized * 0.006f * Mathf.Sin(p.y * 40f + p.z * 22f);
                return p;
            }), Mat.Bone, new Vector3(s * 0.025f, -0.03f, 0f)), flesh);
            Tint(MeshKit.Part(arm, "Deltoid", BeastKit.Sweep("rotShoulderRoll" + s, BeastKit.Ellipse(new Vector3(s * 0.02f, -0.14f, 0f), new Vector3(s * 0.125f, -0.012f, 0f), new Vector3(0f, 0f, 0.13f), 11, -105f, 105f),
                BeastKit.Taper(11, 0.026f, 0.026f), BeastKit.Taper(11, 0.02f, 0.02f), 6), Mat.Bone, Vector3.zero), crease);
            Tint(MeshKit.Part(arm, "UpperArm", BeastKit.Sweep("rotUpper", BeastKit.Curve(6, new Vector3(0f, -0.1f, 0f), new Vector3(0f, -0.26f, -0.012f), new Vector3(0f, -0.42f, 0f)),
                new[] { 0.118f, 0.122f, 0.118f, 0.108f, 0.098f, 0.09f }, new[] { 0.112f, 0.118f, 0.112f, 0.102f, 0.092f, 0.086f }, 11), Mat.Bone, Vector3.zero), flesh);
            Tint(MeshKit.Part(arm, "UpperArm", BeastKit.Blob("rotBicep", new Vector3(0.075f, 0.11f, 0.06f), 10, 7), Mat.Bone, new Vector3(0f, -0.22f, 0.06f)), flesh);
            Tint(MeshKit.Part(arm, "UpperArm", BeastKit.Blob("rotWing", new Vector3(0.085f, 0.15f, 0.075f), 11, 8, p =>
            {
                float low = Mathf.Clamp01(-p.y / 0.15f);
                p.z -= 0.03f * low;
                p.x *= 1f + 0.15f * low;
                return p;
            }), Mat.Bone, new Vector3(-s * 0.035f, -0.27f, -0.07f)), flesh);
            foreach (var (y, a, r) in new[] { (-0.16f, 40f, 0.026f), (-0.3f, 130f, 0.02f), (-0.24f, -70f, 0.018f) })
                Tint(MeshKit.Part(arm, "Boil", BeastKit.Egg(new Vector3(r, r * 0.8f, r), 7, 5), Mat.Bone, new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.118f * s, y, Mathf.Cos(a * Mathf.Deg2Rad) * 0.112f)), new Color(0.56f, 0.5f, 0.32f));
            Tint(MeshKit.Part(arm, "Elbow", BeastKit.Sweep("rotElbowCrease", BeastKit.Ellipse(new Vector3(0f, -0.43f, 0.005f), new Vector3(0.094f, 0f, 0f), new Vector3(0f, 0f, 0.09f), 14), BeastKit.Fill(14, 0.016f), BeastKit.Fill(14, 0.014f), 5, Vector3.up, false, true), Mat.Bone, Vector3.zero), crease);
            Tint(MeshKit.Part(arm, "Elbow", BeastKit.Egg(new Vector3(0.05f, 0.055f, 0.045f), 8, 6), Mat.Bone, new Vector3(0f, -0.44f, -0.06f)), flesh);

            var fore = MeshKit.Pivot(arm, "Forearm", new Vector3(0f, -0.44f, 0f), new Vector3(-26f, 0f, 0f));
            var grip = arm.Find("Grip");
            if (grip != null)
            {
                grip.SetParent(fore, false);
                grip.localPosition -= fore.localPosition;
            }
            Tint(MeshKit.Part(fore, "FatFore", BeastKit.Sweep("rotFore", BeastKit.Curve(6, new Vector3(0f, 0f, 0f), new Vector3(0f, -0.15f, 0.012f), new Vector3(0f, -0.3f, 0f)),
                new[] { 0.098f, 0.104f, 0.094f, 0.08f, 0.068f, 0.062f }, new[] { 0.09f, 0.092f, 0.082f, 0.07f, 0.06f, 0.054f }, 10), Mat.Bone, Vector3.zero), dark);
            Tint(MeshKit.Part(fore, "FatFore", BeastKit.Blob("rotFlexor", new Vector3(0.05f, 0.11f, 0.045f), 9, 7), Mat.Bone, new Vector3(-s * 0.035f, -0.1f, 0.035f), new Vector3(0f, 0f, s * 8f)), dark);
            Tint(MeshKit.Part(fore, "FatFore", BeastKit.Sweep("rotWristFold", BeastKit.Ellipse(new Vector3(0f, -0.3f, 0f), new Vector3(0.066f, 0f, 0f), new Vector3(0f, 0f, 0.058f), 12), BeastKit.Fill(12, 0.014f), BeastKit.Fill(12, 0.012f), 5, Vector3.up, false, true), Mat.Bone, Vector3.zero), flesh * 0.9f);
            Tint(MeshKit.Part(fore, "Hand", BeastKit.Blob("rotPalm", new Vector3(0.072f, 0.075f, 0.036f), 10, 7, p =>
            {
                if (p.y < 0f) p.x *= 1f + 0.12f * -p.y / 0.075f;
                return p;
            }), Mat.Bone, new Vector3(0f, -0.37f, 0.01f)), flesh);
            var nail = new Color(0.25f, 0.23f, 0.17f);
            for (int f = 0; f < 4; f++)
            {
                var root = new Vector3((-0.045f + f * 0.03f) * s, -0.43f, 0.012f);
                float len = f == 1 || f == 2 ? 0.1f : 0.085f;
                var finger = BeastKit.Curve(5, root, root + new Vector3(0f, -len * 0.5f, 0.012f), root + new Vector3(0f, -len * 0.85f, 0.035f), root + new Vector3(0f, -len, 0.06f));
                Tint(MeshKit.Part(fore, "Hand", BeastKit.Sweep("rotFinger" + BeastKit.K(len, s, f), finger, BeastKit.Taper(finger.Length, 0.02f, 0.015f), BeastKit.Taper(finger.Length, 0.018f, 0.014f), 6), Mat.Bone, Vector3.zero), flesh * 0.9f);
                Tint(MeshKit.Part(fore, "Hand", BeastKit.Claw(0.045f, 0.012f, -50f, 0.6f, 5, 4), Mat.Bone, finger[finger.Length - 1],
                    Quaternion.FromToRotation(Vector3.up, (finger[finger.Length - 1] - finger[finger.Length - 2]).normalized).eulerAngles), nail);
            }
            var thumb = BeastKit.Curve(5, new Vector3(-s * 0.06f, -0.37f, 0.03f), new Vector3(-s * 0.08f, -0.41f, 0.06f), new Vector3(-s * 0.065f, -0.45f, 0.08f));
            Tint(MeshKit.Part(fore, "Hand", BeastKit.Sweep("rotThumb" + s, thumb, BeastKit.Taper(thumb.Length, 0.024f, 0.017f), BeastKit.Taper(thumb.Length, 0.022f, 0.016f), 6), Mat.Bone, Vector3.zero), flesh * 0.9f);
            CharacterArt.Flatten(fore);
        }
    }
}
