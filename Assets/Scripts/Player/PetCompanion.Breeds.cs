using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;
using A = Deepbound.Art.ArmoryKit;

namespace Deepbound.Player
{
    public partial class PetCompanion
    {
        private static readonly Dictionary<string, Mesh> Sheets = new Dictionary<string, Mesh>();

        private void BuildBreed(Transform root, Kind k)
        {
            switch (k)
            {
                case Kind.Raven: BuildRaven(root); break;
                case Kind.Rat: BuildRat(root); break;
                case Kind.BoneHound: BuildHound(root); break;
                case Kind.Kitten: BuildKitten(root); break;
                case Kind.Wisp: BuildWisp(root); break;
                case Kind.Bat: BuildBat(root); break;
                case Kind.Toad: BuildToad(root); break;
                case Kind.CandleImp: BuildImp(root); break;
                case Kind.Moth: BuildMoth(root); break;
                case Kind.Salamander: BuildSalamander(root); break;
                case Kind.MimicPup: BuildMimicPup(root); break;
                case Kind.GargoyleWhelp: BuildWhelp(root); break;
                case Kind.Homunculus: BuildHomunculus(root); break;
                case Kind.SkullCrab: BuildSkullCrab(root); break;
                case Kind.VoidJelly: BuildJelly(root); break;
            }
            var moving = new HashSet<Transform>(legs);
            if (head != null) moving.Add(head);
            if (tail != null) moving.Add(tail);
            A.Bake(root, moving);
        }

        private static Mesh Ball(float r) => ItemKit.Orb(r, 16, 10);

        private static Mesh Bead(float r) => ItemKit.Orb(r, 12, 8);

        private static Mesh Fang(float r, float len) =>
            MeshKit.Lathe("petFang" + r.ToString("F4") + "_" + len.ToString("F4"), new[] { new Vector2(0.001f, 0f), new Vector2(r, 0f), new Vector2(r * 0.45f, len * 0.6f), new Vector2(0.001f, len) }, 8, false);

        private static GameObject Put(Transform p, string name, Mesh m, string mat, Color c, Vector3 at, Vector3 euler = default, Vector3? scale = null) =>
            A.Put(p, name, m, mat, c, at, euler, scale);

        private static GameObject Shine(Transform p, Mesh m, Color glow, Vector3 at, Vector3 euler = default, Vector3? scale = null) =>
            A.Glow(p, "Glow", m, glow, at, euler, scale);

        private static Vector3 Face(Vector3 dir) => Quaternion.FromToRotation(Vector3.up, dir.normalized).eulerAngles;

        private static Mesh Body(string key, params Vector4[] prof)
        {
            var rings = new List<Vector3[]>();
            const int sides = 16;
            foreach (var p in prof)
            {
                var ring = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    ring[s] = new Vector3(-Mathf.Cos(a) * p.y, p.w + Mathf.Sin(a) * p.z, p.x);
                }
                rings.Add(ring);
            }
            return A.Loft("petBody" + key, rings, false);
        }

        private static Mesh Sheet(string key, Vector3 hub, Vector3[] outline)
        {
            if (Sheets.TryGetValue(key, out var cached)) return cached;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int n = outline.Length;
            for (int side = 0; side < 2; side++)
            {
                int b = verts.Count;
                verts.Add(hub);
                verts.AddRange(outline);
                for (int i = 0; i < n - 1; i++)
                {
                    if (side == 0) { tris.Add(b); tris.Add(b + 1 + i); tris.Add(b + 2 + i); }
                    else { tris.Add(b); tris.Add(b + 2 + i); tris.Add(b + 1 + i); }
                }
            }
            var mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Sheets[key] = mesh;
            return mesh;
        }

        private static void Eye(Transform head, Vector3 at, Vector3 dir, float r, Color glow, bool slit = false)
        {
            Put(head, "Socket", Ball(r * 1.2f), Mat.Dark, new Color(0.05f, 0.04f, 0.04f), at - dir.normalized * r * 0.35f);
            Shine(head, ItemKit.Cabochon(r, r * 0.75f), glow, at, Face(dir));
            if (slit) Put(head, "Pupil", ItemKit.Slab(new Vector3(r * 0.28f, r * 1.5f, r * 0.3f)), Mat.Dark, new Color(0.03f, 0.03f, 0.03f), at + dir.normalized * r * 0.7f, Quaternion.LookRotation(dir).eulerAngles);
            Shine(head, Bead(r * 0.22f), Color.white * 0.9f, at + dir.normalized * r * 0.72f + new Vector3(r * 0.25f, r * 0.35f, 0f));
        }

        private static void Eyes(Transform head, float x, float y, float z, float r, Color glow, float outward = 0.35f, bool slit = false)
        {
            foreach (float s in new[] { -1f, 1f }) Eye(head, new Vector3(s * x, y, z), new Vector3(s * outward, 0.05f, 1f), r, glow, slit);
        }

        private static void Whiskers(Transform head, Vector3 at, float len, Color c)
        {
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 3; i++)
                {
                    var from = at + new Vector3(s * 0.012f, -i * 0.006f, 0f);
                    var to = from + new Vector3(s * len, (1 - i) * len * 0.2f, -len * 0.25f);
                    Put(head, "Whisker", A.Sweep("whisker", A.Curve(from, Vector3.Lerp(from, to, 0.5f) + Vector3.up * len * 0.08f, to, 5), 0.0016f, 0.0006f, 4), Mat.Cloth, c, Vector3.zero);
                }
        }

        private void Leg(Transform root, Vector3 hip, float len, float r, string mat, Color c, bool hind, Color paw, float splay = 0f, Color? claw = null)
        {
            var p = Pivot(root, "Hip", hip);
            var s = Pivot(p, "Splay", Vector3.zero);
            s.localRotation = Quaternion.Euler(0f, 0f, splay);
            var foot = new Vector3(0f, -len + r * 0.7f, 0f);
            var bend = hind ? new Vector3(0f, -len * 0.4f, -len * 0.5f) : new Vector3(0f, -len * 0.5f, len * 0.14f);
            Put(s, "Leg", A.Sweep("petLeg", A.Curve(Vector3.zero, bend, foot, 7), r * (hind ? 1.45f : 1.15f), r * 0.72f, 10), mat, c, Vector3.zero);
            Put(s, "Muscle", Ball(r * 1.5f), mat, c, new Vector3(0f, -len * 0.12f, hind ? -len * 0.08f : 0f), default, new Vector3(1f, 1.5f, 1.25f));
            Put(s, "Paw", Ball(r), mat, paw, foot + new Vector3(0f, -r * 0.2f, r * 0.45f), default, new Vector3(1.2f, 0.62f, 1.55f));
            for (int t = 0; t < 3; t++)
            {
                var toe = foot + new Vector3((t - 1) * r * 0.62f, -r * 0.3f, r * 1.25f);
                Put(s, "Toe", Bead(r * 0.42f), mat, paw, toe);
                if (claw.HasValue) Put(s, "Claw", Fang(r * 0.2f, r * 0.75f), Mat.Bone, claw.Value, toe + new Vector3(0f, 0f, r * 0.3f), new Vector3(80f, 0f, 0f));
            }
            legs.Add(p);
        }

        private void BuildRaven(Transform root)
        {
            var black = new Color(0.07f, 0.07f, 0.09f);
            var sheen = new Color(0.12f, 0.13f, 0.2f);
            var beak = new Color(0.16f, 0.15f, 0.14f);
            Put(root, "Body", Body("raven", new Vector4(-0.15f, 0.01f, 0.01f, 0.2f), new Vector4(-0.12f, 0.05f, 0.04f, 0.2f), new Vector4(-0.05f, 0.085f, 0.075f, 0.2f),
                new Vector4(0.04f, 0.095f, 0.09f, 0.21f), new Vector4(0.1f, 0.075f, 0.075f, 0.24f), new Vector4(0.14f, 0.045f, 0.05f, 0.28f), new Vector4(0.15f, 0.01f, 0.01f, 0.29f)), Mat.Cloth, black, Vector3.zero);
            for (int i = 0; i < 5; i++)
                Put(root, "Breast", Fang(0.022f, 0.05f), Mat.Cloth, sheen, new Vector3((i - 2) * 0.022f, 0.18f - (i % 2) * 0.02f, 0.1f), new Vector3(160f, 0f, (i - 2) * 8f));
            foreach (float s in new[] { -1f, 1f })
            {
                var leg = new Vector3(s * 0.035f, 0.13f, 0.02f);
                A.Rod(root, "Shank", leg, new Vector3(s * 0.04f, 0.015f, 0.03f), 0.007f, 0.006f, Mat.Dark, beak);
                for (int t = 0; t < 3; t++)
                    Put(root, "Talon", A.Sweep("ravenTalon", A.Curve(Vector3.zero, new Vector3(0f, 0.004f, 0.025f), new Vector3(0f, -0.01f, 0.04f), 5), 0.004f, 0.0012f, 6), Mat.Dark, beak,
                        new Vector3(s * 0.04f, 0.012f, 0.03f), new Vector3(0f, (t - 1) * 28f, 0f));
                Put(root, "HindTalon", Fang(0.0035f, 0.03f), Mat.Dark, beak, new Vector3(s * 0.04f, 0.012f, 0.025f), new Vector3(-100f, 0f, 0f));
                var wing = Pivot(root, "Wing", new Vector3(s * 0.075f, 0.25f, 0.03f));
                Put(wing, "Covert", Ball(0.06f), Mat.Cloth, black, new Vector3(s * 0.05f, 0f, -0.03f), new Vector3(0f, s * 12f, 0f), new Vector3(1.6f, 0.32f, 1.6f));
                for (int f = 0; f < 6; f++)
                {
                    float len = 0.13f + f * 0.016f;
                    var start = new Vector3(s * (0.02f + f * 0.028f), 0f, 0.01f - f * 0.006f);
                    var dir = Quaternion.Euler(0f, s * (165f - f * 16f), 0f) * Vector3.forward;
                    Put(wing, "Primary", A.Sweep("ravenFeather", A.Curve(Vector3.zero, dir * len * 0.5f + Vector3.up * 0.006f, dir * len, 5), 0.02f, 0.006f, 8, 0.16f), Mat.Cloth,
                        f % 2 == 0 ? black : sheen, start + Vector3.down * f * 0.001f);
                }
                legs.Add(wing);
            }
            head = Pivot(root, "Head", new Vector3(0f, 0.32f, 0.14f));
            Put(head, "Skull", Body("ravenHead", new Vector4(-0.06f, 0.01f, 0.01f, 0f), new Vector4(-0.045f, 0.045f, 0.05f, 0f), new Vector4(0f, 0.058f, 0.06f, 0.005f),
                new Vector4(0.04f, 0.042f, 0.045f, 0f), new Vector4(0.06f, 0.022f, 0.026f, -0.008f), new Vector4(0.066f, 0.008f, 0.008f, -0.01f)), Mat.Cloth, black, Vector3.zero);
            Put(head, "Beak", A.Sweep("ravenBeak", A.Curve(new Vector3(0f, -0.004f, 0.05f), new Vector3(0f, 0.004f, 0.12f), new Vector3(0f, -0.022f, 0.15f), 7), 0.022f, 0.002f, 10, 0.75f), Mat.Dark, beak, Vector3.zero);
            Put(head, "Jaw", A.Sweep("ravenJaw", A.Curve(new Vector3(0f, -0.018f, 0.05f), new Vector3(0f, -0.022f, 0.1f), new Vector3(0f, -0.024f, 0.125f), 5), 0.014f, 0.002f, 8, 0.6f), Mat.Dark, beak * 1.2f, Vector3.zero);
            for (int i = 0; i < 4; i++)
                Put(head, "Hackle", Fang(0.012f, 0.04f), Mat.Cloth, black, new Vector3((i - 1.5f) * 0.018f, -0.05f, 0.0f), new Vector3(150f, 0f, (i - 1.5f) * 12f));
            Eyes(head, 0.04f, 0.018f, 0.035f, 0.011f, new Color(0.9f, 0.72f, 0.3f) * 0.9f, 1.4f);
            tail = Pivot(root, "Tail", new Vector3(0f, 0.2f, -0.13f));
            for (int f = 0; f < 5; f++)
            {
                var dir = Quaternion.Euler(-8f, (f - 2) * 11f, 0f) * Vector3.back;
                Put(tail, "Fan", A.Sweep("ravenTail", A.Curve(Vector3.zero, dir * 0.07f, dir * 0.15f + Vector3.down * 0.01f, 5), 0.016f, 0.012f, 8, 0.15f), Mat.Cloth, f % 2 == 0 ? black : sheen, new Vector3(0f, f % 2 * 0.004f, 0f));
            }
        }

        private void BuildRat(Transform root)
        {
            var fur = new Color(0.32f, 0.29f, 0.26f);
            var pink = new Color(0.78f, 0.52f, 0.52f);
            Put(root, "Torso", Body("rat", new Vector4(-0.17f, 0.01f, 0.01f, 0.1f), new Vector4(-0.14f, 0.07f, 0.06f, 0.11f), new Vector4(-0.06f, 0.085f, 0.075f, 0.12f),
                new Vector4(0.03f, 0.07f, 0.065f, 0.12f), new Vector4(0.1f, 0.05f, 0.05f, 0.12f), new Vector4(0.14f, 0.02f, 0.02f, 0.13f)), Mat.Cloth, fur, Vector3.zero);
            for (int i = 0; i < 6; i++) Put(root, "Tuft", Fang(0.02f, 0.035f), Mat.Cloth, fur * 0.85f, new Vector3(Mathf.Sin(i * 2.1f) * 0.03f, 0.185f, -0.1f + i * 0.035f), new Vector3(-60f, 0f, Mathf.Sin(i * 2.1f) * 20f));
            foreach (var (x, z) in new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) })
                Leg(root, new Vector3(x * 0.055f, 0.09f, z > 0 ? 0.08f : -0.09f), 0.09f, 0.014f, Mat.Cloth, fur, z < 0, pink, x * 12f, new Color(0.9f, 0.85f, 0.75f));
            head = Pivot(root, "Head", new Vector3(0f, 0.13f, 0.13f));
            Put(head, "Skull", Body("ratHead", new Vector4(-0.04f, 0.02f, 0.02f, 0f), new Vector4(-0.02f, 0.05f, 0.048f, 0.005f), new Vector4(0.03f, 0.04f, 0.036f, 0f),
                new Vector4(0.08f, 0.02f, 0.02f, -0.012f), new Vector4(0.1f, 0.008f, 0.008f, -0.015f)), Mat.Cloth, fur, Vector3.zero);
            Put(head, "Nose", Bead(0.011f), Mat.Leather, pink, new Vector3(0f, -0.013f, 0.1f));
            foreach (float s in new[] { -1f, 1f })
            {
                Put(head, "Ear", ItemKit.Lathe("ratEar", new[] { new Vector2(0.001f, 0f), new Vector2(0.03f, 0.004f), new Vector2(0.034f, 0.012f), new Vector2(0.03f, 0.016f), new Vector2(0.001f, 0.008f) }, 10), Mat.Leather, pink,
                    new Vector3(s * 0.035f, 0.04f, -0.01f), new Vector3(-70f, s * -35f, 0f));
                Put(head, "Tooth", ItemKit.Slab(new Vector3(0.006f, 0.014f, 0.004f)), Mat.Bone, new Color(0.95f, 0.85f, 0.55f), new Vector3(s * 0.004f, -0.028f, 0.088f));
            }
            Eyes(head, 0.028f, 0.012f, 0.03f, 0.008f, new Color(0.9f, 0.25f, 0.2f) * 0.7f, 1.2f);
            Whiskers(head, new Vector3(0f, -0.01f, 0.085f), 0.05f, new Color(0.8f, 0.78f, 0.72f));
            tail = Pivot(root, "Tail", new Vector3(0f, 0.11f, -0.16f));
            Put(tail, "Tail", A.Sweep("ratTail", new[] { Vector3.zero, new Vector3(0.02f, -0.03f, -0.06f), new Vector3(0.05f, -0.07f, -0.14f), new Vector3(0.02f, -0.09f, -0.22f), new Vector3(-0.04f, -0.09f, -0.29f), new Vector3(-0.07f, -0.08f, -0.34f) }, 0.012f, 0.002f, 8), Mat.Leather, pink, Vector3.zero);
        }

        private void BuildHound(Transform root)
        {
            var bone = new Color(0.86f, 0.82f, 0.72f);
            var old = bone * 0.82f;
            var spirit = new Color(0.45f, 0.9f, 1f);
            var spine = A.Curve(new Vector3(0f, 0.44f, -0.3f), new Vector3(0f, 0.53f, 0f), new Vector3(0f, 0.5f, 0.28f), 14);
            for (int i = 0; i < spine.Length; i++)
            {
                Put(root, "Vertebra", Bead(0.026f), Mat.Bone, i % 2 == 0 ? bone : old, spine[i], default, new Vector3(1f, 0.8f, 0.9f));
                Put(root, "Process", Fang(0.01f, 0.04f), Mat.Bone, old, spine[i] + Vector3.up * 0.015f, new Vector3(-20f, 0f, 0f));
            }
            for (int i = 0; i < 6; i++)
            {
                float z = 0.18f - i * 0.065f, depth = 0.21f - Mathf.Abs(i - 1.5f) * 0.02f;
                var top = new Vector3(0f, 0.52f - i * 0.004f, z);
                foreach (float s in new[] { -1f, 1f })
                    Put(root, "Rib", A.Sweep("houndRib", A.Curve(Vector3.zero, new Vector3(s * 0.12f, -0.03f, -0.02f), new Vector3(s * 0.03f, -depth, 0.03f), 8), 0.009f, 0.005f, 6, 0.6f), Mat.Bone, i % 2 == 0 ? bone : old, top);
            }
            Put(root, "Sternum", A.Sweep("houndSternum", A.Curve(new Vector3(0f, 0.32f, 0.22f), new Vector3(0f, 0.28f, 0.08f), new Vector3(0f, 0.32f, -0.12f), 7), 0.014f, 0.008f, 8, 0.6f), Mat.Bone, old, Vector3.zero);
            Shine(root, Ball(0.03f), spirit * 1.1f, new Vector3(0f, 0.42f, 0.08f));
            Put(root, "Pelvis", Body("houndPelvis", new Vector4(-0.06f, 0.01f, 0.01f, 0f), new Vector4(-0.04f, 0.07f, 0.035f, 0f), new Vector4(0.03f, 0.08f, 0.03f, 0.01f), new Vector4(0.06f, 0.01f, 0.01f, 0.01f)), Mat.Bone, bone, new Vector3(0f, 0.45f, -0.28f));
            foreach (float s in new[] { -1f, 1f })
                Put(root, "Scapula", ItemKit.Slab(new Vector3(0.012f, 0.11f, 0.08f)), Mat.Bone, bone, new Vector3(s * 0.07f, 0.48f, 0.2f), new Vector3(15f, 0f, s * -18f));
            foreach (var (x, z) in new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) })
            {
                var hip = new Vector3(x * 0.075f, 0.44f, z > 0 ? 0.2f : -0.28f);
                var p = Pivot(root, "Hip", hip);
                bool hind = z < 0;
                var knee = hind ? new Vector3(0f, -0.2f, -0.06f) : new Vector3(0f, -0.2f, 0.02f);
                var ankle = hind ? new Vector3(0f, -0.34f, -0.03f) : new Vector3(0f, -0.37f, 0.01f);
                var foot = new Vector3(0f, -0.43f, 0.03f);
                Put(p, "Femur", A.Sweep("houndFemur", A.Curve(Vector3.zero, (Vector3.zero + knee) * 0.5f + Vector3.forward * 0.01f, knee, 5), 0.024f, 0.016f, 8), Mat.Bone, bone, Vector3.zero);
                Put(p, "Shin", A.Sweep("houndShin", A.Curve(knee, (knee + ankle) * 0.5f, ankle, 5), 0.017f, 0.013f, 8), Mat.Bone, bone, Vector3.zero);
                Put(p, "Cannon", A.Sweep("houndCannon", A.Curve(ankle, (ankle + foot) * 0.5f, foot, 4), 0.013f, 0.011f, 8), Mat.Bone, old, Vector3.zero);
                Put(p, "Joint", Ball(0.032f), Mat.Bone, old, Vector3.zero);
                Put(p, "Knee", Ball(0.024f), Mat.Bone, bone, knee);
                Put(p, "Hock", Bead(0.019f), Mat.Bone, old, ankle);
                for (int t = 0; t < 4; t++)
                    Put(p, "Toe", A.Sweep("houndToe", A.Curve(Vector3.zero, new Vector3(0f, 0.004f, 0.025f), new Vector3(0f, -0.008f, 0.045f), 4), 0.006f, 0.003f, 6), Mat.Bone, bone, foot, new Vector3(0f, (t - 1.5f) * 16f, 0f));
                legs.Add(p);
            }
            head = Pivot(root, "Head", new Vector3(0f, 0.55f, 0.36f));
            Put(head, "Skull", Body("houndSkull", new Vector4(-0.07f, 0.02f, 0.02f, 0.01f), new Vector4(-0.05f, 0.06f, 0.06f, 0.01f), new Vector4(0.01f, 0.07f, 0.058f, 0.005f),
                new Vector4(0.06f, 0.045f, 0.04f, -0.015f), new Vector4(0.14f, 0.03f, 0.028f, -0.03f), new Vector4(0.17f, 0.015f, 0.015f, -0.035f)), Mat.Bone, bone, Vector3.zero);
            Put(head, "Jaw", A.Sweep("houndJaw", A.Curve(new Vector3(0f, -0.05f, -0.02f), new Vector3(0f, -0.08f, 0.07f), new Vector3(0f, -0.065f, 0.16f), 7), 0.022f, 0.01f, 8, 0.5f), Mat.Bone, old, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float z = 0.06f + i * 0.018f;
                foreach (float s in new[] { -1f, 1f })
                {
                    Put(head, "Fang", Fang(0.005f, i == 4 ? 0.034f : 0.018f), Mat.Bone, bone, new Vector3(s * (0.026f - i * 0.002f), -0.045f - i * 0.0025f, z), new Vector3(180f, 0f, 0f));
                    Put(head, "LowFang", Fang(0.004f, i == 3 ? 0.03f : 0.014f), Mat.Bone, old, new Vector3(s * (0.02f - i * 0.002f), -0.065f, z - 0.005f));
                }
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Put(head, "Brow", Ball(0.026f), Mat.Bone, bone, new Vector3(s * 0.04f, 0.045f, 0.035f), default, new Vector3(1.2f, 0.6f, 1f));
                Put(head, "Cheek", A.Sweep("houndCheek", A.Curve(new Vector3(0f, 0f, -0.04f), new Vector3(s * 0.035f, -0.01f, 0f), new Vector3(0f, -0.025f, 0.05f), 6), 0.01f, 0.006f, 6), Mat.Bone, old, new Vector3(s * 0.055f, -0.01f, 0f));
                Put(head, "Horn", A.Sweep("houndHorn", A.Curve(Vector3.zero, new Vector3(s * 0.03f, 0.05f, -0.04f), new Vector3(s * 0.02f, 0.06f, -0.11f), 7), 0.012f, 0.002f, 8), Mat.Bone, old, new Vector3(s * 0.035f, 0.05f, -0.02f));
            }
            Eyes(head, 0.033f, 0.02f, 0.06f, 0.013f, spirit * 1.1f, 0.6f);
            tail = Pivot(root, "Tail", new Vector3(0f, 0.46f, -0.33f));
            var tailPath = A.Curve(Vector3.zero, new Vector3(0f, 0.05f, -0.1f), new Vector3(0f, 0.16f, -0.17f), 9);
            for (int i = 0; i < tailPath.Length; i++) Put(tail, "Vertebra", Bead(0.02f - i * 0.0016f), Mat.Bone, i % 2 == 0 ? bone : old, tailPath[i], default, new Vector3(1f, 0.8f, 1.2f));
        }

        private void BuildKitten(Transform root)
        {
            var fur = new Color(0.42f, 0.38f, 0.34f);
            var stripe = new Color(0.22f, 0.19f, 0.17f);
            var cream = new Color(0.78f, 0.72f, 0.62f);
            var pink = new Color(0.82f, 0.55f, 0.55f);
            Put(root, "Torso", Body("kitten", new Vector4(-0.16f, 0.01f, 0.01f, 0.16f), new Vector4(-0.13f, 0.065f, 0.07f, 0.17f), new Vector4(-0.05f, 0.07f, 0.07f, 0.17f),
                new Vector4(0.04f, 0.072f, 0.078f, 0.18f), new Vector4(0.11f, 0.05f, 0.06f, 0.2f), new Vector4(0.14f, 0.015f, 0.02f, 0.21f)), Mat.Cloth, fur, Vector3.zero);
            Put(root, "Chest", Ball(0.055f), Mat.Cloth, cream, new Vector3(0f, 0.16f, 0.1f), default, new Vector3(0.9f, 1.1f, 0.6f));
            for (int i = 0; i < 4; i++)
                Put(root, "Stripe", ItemKit.Torus(0.072f, 0.006f, 24, 6, 160f), Mat.Cloth, stripe, new Vector3(0f, 0.175f, -0.1f + i * 0.05f), new Vector3(90f, 0f, 10f), new Vector3(1f, 1f, 1.05f));
            foreach (var (x, z) in new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) })
                Leg(root, new Vector3(x * 0.045f, 0.15f, z > 0 ? 0.08f : -0.1f), 0.15f, 0.018f, Mat.Cloth, fur, z < 0, z > 0 ? cream : fur, 0f);
            head = Pivot(root, "Head", new Vector3(0f, 0.25f, 0.15f));
            Put(head, "Skull", Ball(0.07f), Mat.Cloth, fur, Vector3.zero, default, new Vector3(1.08f, 0.95f, 0.95f));
            foreach (float s in new[] { -1f, 1f })
            {
                Put(head, "Cheek", Ball(0.035f), Mat.Cloth, cream, new Vector3(s * 0.04f, -0.025f, 0.035f), default, new Vector3(1.2f, 0.9f, 1f));
                Put(head, "Muzzle", Ball(0.02f), Mat.Cloth, cream, new Vector3(s * 0.014f, -0.03f, 0.062f));
                var ear = MeshKit.Pivot(head, "Ear", new Vector3(s * 0.042f, 0.052f, -0.005f), new Vector3(-8f, 0f, s * -18f));
                Put(ear, "Outer", ItemKit.Lathe("catEar", new[] { new Vector2(0.001f, 0f), new Vector2(0.03f, 0.002f), new Vector2(0.022f, 0.03f), new Vector2(0.004f, 0.06f), new Vector2(0.001f, 0.064f) }, 10), Mat.Cloth, fur, Vector3.zero, default, new Vector3(1f, 1f, 0.45f));
                Put(ear, "Inner", ItemKit.Lathe("catEarIn", new[] { new Vector2(0.001f, 0f), new Vector2(0.02f, 0.004f), new Vector2(0.012f, 0.032f), new Vector2(0.001f, 0.048f) }, 10), Mat.Leather, pink, new Vector3(0f, 0.004f, 0.008f), default, new Vector3(1f, 1f, 0.3f));
                Put(head, "Stripe", ItemKit.Slab(new Vector3(0.008f, 0.004f, 0.04f)), Mat.Cloth, stripe, new Vector3(s * 0.014f, 0.066f, 0.01f), new Vector3(-30f, s * 8f, 0f));
            }
            Put(head, "Nose", ItemKit.Cabochon(0.01f, 0.006f), Mat.Leather, pink, new Vector3(0f, -0.014f, 0.071f), new Vector3(70f, 0f, 0f), new Vector3(1.2f, 1f, 0.8f));
            Eyes(head, 0.028f, 0.008f, 0.058f, 0.015f, new Color(0.75f, 0.9f, 0.3f) * 0.75f, 0.35f, true);
            Whiskers(head, new Vector3(0f, -0.028f, 0.07f), 0.07f, new Color(0.9f, 0.88f, 0.84f));
            tail = Pivot(root, "Tail", new Vector3(0f, 0.19f, -0.15f));
            var tailPath = new[] { Vector3.zero, new Vector3(0f, 0.04f, -0.06f), new Vector3(0.01f, 0.12f, -0.1f), new Vector3(0.03f, 0.2f, -0.09f), new Vector3(0.05f, 0.24f, -0.05f) };
            Put(tail, "Tail", A.Sweep("kittenTail", tailPath, 0.018f, 0.014f, 10), Mat.Cloth, fur, Vector3.zero);
            for (int i = 1; i < 4; i++) Put(tail, "Ring", ItemKit.Torus(0.017f, 0.004f, 20, 6), Mat.Cloth, stripe, tailPath[i], Face(tailPath[i + 1] - tailPath[i - 1]));
            Put(tail, "Tip", Ball(0.015f), Mat.Cloth, stripe, tailPath[4]);
        }

        private void BuildWisp(Transform root)
        {
            var c = new Color(0.6f, 0.85f, 1f);
            head = Pivot(root, "Core", Vector3.zero);
            Shine(head, ItemKit.Lathe("wispFlame", new[] { new Vector2(0.001f, -0.075f), new Vector2(0.045f, -0.06f), new Vector2(0.062f, -0.02f), new Vector2(0.05f, 0.04f), new Vector2(0.02f, 0.1f), new Vector2(0.001f, 0.14f) }, 12), c * 0.9f, Vector3.zero);
            Shine(head, Ball(0.035f), Color.Lerp(c, Color.white, 0.6f) * 1.6f, new Vector3(0f, -0.01f, 0f));
            for (int i = 0; i < 3; i++)
                Shine(head, Fang(0.016f, 0.07f), c * 0.8f, new Vector3(Mathf.Cos(i * 2.1f) * 0.025f, 0.05f, Mathf.Sin(i * 2.1f) * 0.025f), new Vector3(Mathf.Sin(i * 2.1f) * 25f, 0f, -Mathf.Cos(i * 2.1f) * 25f));
            Put(head, "Halo", ItemKit.Torus(0.085f, 0.004f, 36, 6), Mat.Gold, new Color(0.7f, 0.8f, 0.95f), new Vector3(0f, -0.01f, 0f), new Vector3(70f, 0f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Put(head, "Glyph", ItemKit.Slab(new Vector3(0.012f, 0.004f, 0.004f)), Mat.Gold, new Color(0.7f, 0.8f, 0.95f), Quaternion.Euler(70f, 0f, 0f) * new Vector3(Mathf.Cos(a) * 0.085f, 0f, Mathf.Sin(a) * 0.085f) + Vector3.down * 0.01f);
            }
            for (int i = 0; i < 3; i++)
            {
                var p = Pivot(root, "Orbit", Vector3.zero);
                Shine(p, ItemKit.Gem(0.018f, 0.04f, 6), new Color(0.5f, 0.75f, 1f) * 1.2f, new Vector3(0.18f, 0f, 0f));
                for (int k = 1; k < 3; k++) Shine(p, Bead(0.009f - k * 0.002f), new Color(0.5f, 0.75f, 1f) * (0.9f - k * 0.25f), Quaternion.Euler(0f, k * 14f, 0f) * new Vector3(0.18f, 0f, 0f));
                p.localRotation = Quaternion.Euler(i * 60f, i * 120f, 0f);
                legs.Add(p);
            }
        }

        private void BuildBat(Transform root)
        {
            var fur = new Color(0.2f, 0.16f, 0.18f);
            var skin = new Color(0.32f, 0.22f, 0.24f);
            Put(root, "Body", Body("bat", new Vector4(-0.09f, 0.01f, 0.01f, 0.18f), new Vector4(-0.06f, 0.05f, 0.05f, 0.2f), new Vector4(0f, 0.07f, 0.075f, 0.22f), new Vector4(0.05f, 0.06f, 0.065f, 0.24f), new Vector4(0.08f, 0.015f, 0.015f, 0.26f)), Mat.Cloth, fur, Vector3.zero);
            Put(root, "Ruff", Ball(0.05f), Mat.Cloth, fur * 1.25f, new Vector3(0f, 0.27f, 0.04f), default, new Vector3(1.3f, 0.6f, 1.1f));
            foreach (float s in new[] { -1f, 1f })
            {
                Put(root, "Foot", A.Sweep("batFoot", A.Curve(Vector3.zero, new Vector3(0f, -0.04f, -0.01f), new Vector3(0f, -0.06f, 0.02f), 5), 0.008f, 0.003f, 6), Mat.Leather, skin, new Vector3(s * 0.035f, 0.15f, -0.05f));
                var wing = Pivot(root, "Wing", new Vector3(s * 0.06f, 0.25f, 0.02f));
                var wrist = new Vector3(s * 0.13f, 0.035f, 0.03f);
                var tips = new[] { new Vector3(s * 0.31f, 0.01f, -0.01f), new Vector3(s * 0.29f, -0.01f, -0.1f), new Vector3(s * 0.21f, -0.02f, -0.16f), new Vector3(s * 0.11f, -0.02f, -0.15f) };
                Put(wing, "Arm", A.Sweep("batArm", A.Curve(Vector3.zero, new Vector3(s * 0.07f, 0.05f, 0.03f), wrist, 6), 0.011f, 0.007f, 7), Mat.Leather, skin, Vector3.zero);
                Put(wing, "Thumb", Fang(0.005f, 0.03f), Mat.Bone, new Color(0.7f, 0.65f, 0.6f), wrist, new Vector3(-60f, 0f, 0f));
                for (int f = 0; f < 3; f++)
                    Put(wing, "Finger", A.Sweep("batFinger", A.Curve(wrist, Vector3.Lerp(wrist, tips[f], 0.5f) + Vector3.up * 0.012f, tips[f], 6), 0.0055f, 0.0025f, 6), Mat.Leather, skin * 0.8f, Vector3.zero);
                var edge = new List<Vector3> { Vector3.zero, wrist };
                var trail = new[] { tips[0], tips[1], tips[2], tips[3], new Vector3(s * 0.02f, -0.05f, -0.1f) };
                for (int i = 0; i < trail.Length; i++)
                {
                    var prev = i == 0 ? wrist : trail[i - 1];
                    if (i > 0) edge.Add(Vector3.Lerp(prev, trail[i], 0.5f) + (wrist - Vector3.Lerp(prev, trail[i], 0.5f)) * 0.18f);
                    edge.Add(trail[i]);
                }
                Put(wing, "Membrane", Sheet("batWing" + s, new Vector3(s * 0.08f, 0f, -0.04f), edge.ToArray()), Mat.Leather, skin * 0.75f, Vector3.zero);
                legs.Add(wing);
            }
            head = Pivot(root, "Head", new Vector3(0f, 0.32f, 0.06f));
            Put(head, "Skull", Ball(0.058f), Mat.Cloth, fur, Vector3.zero, default, new Vector3(1.05f, 0.95f, 1f));
            Put(head, "Snout", Ball(0.028f), Mat.Leather, skin, new Vector3(0f, -0.014f, 0.05f), default, new Vector3(1.2f, 0.85f, 1f));
            Put(head, "Noseleaf", ItemKit.Lathe("batLeaf", new[] { new Vector2(0.001f, 0f), new Vector2(0.012f, 0.004f), new Vector2(0.008f, 0.02f), new Vector2(0.001f, 0.03f) }, 10), Mat.Leather, skin * 1.2f, new Vector3(0f, -0.004f, 0.074f), new Vector3(-15f, 0f, 0f), new Vector3(1f, 1f, 0.35f));
            foreach (float s in new[] { -1f, 1f })
            {
                var ear = MeshKit.Pivot(head, "Ear", new Vector3(s * 0.038f, 0.04f, -0.005f), new Vector3(-5f, s * -15f, s * -22f));
                Put(ear, "Outer", ItemKit.Lathe("batEar", new[] { new Vector2(0.001f, 0f), new Vector2(0.032f, 0.01f), new Vector2(0.03f, 0.05f), new Vector2(0.012f, 0.1f), new Vector2(0.001f, 0.11f) }, 10), Mat.Leather, skin, Vector3.zero, default, new Vector3(1f, 1f, 0.35f));
                Put(ear, "Inner", ItemKit.Lathe("batEarIn", new[] { new Vector2(0.001f, 0f), new Vector2(0.022f, 0.012f), new Vector2(0.018f, 0.05f), new Vector2(0.001f, 0.085f) }, 10), Mat.Leather, new Color(0.55f, 0.32f, 0.34f), new Vector3(0f, 0.006f, 0.008f), default, new Vector3(1f, 1f, 0.22f));
                Put(head, "Fang", Fang(0.0045f, 0.022f), Mat.Bone, new Color(0.95f, 0.92f, 0.85f), new Vector3(s * 0.012f, -0.03f, 0.065f), new Vector3(180f, 0f, 0f));
            }
            Eyes(head, 0.026f, 0.01f, 0.05f, 0.01f, new Color(1f, 0.2f, 0.15f) * 0.9f, 0.5f);
            tail = Pivot(root, "Tail", new Vector3(0f, 0.16f, -0.08f));
        }

        private void BuildToad(Transform root)
        {
            var hide = new Color(0.4f, 0.52f, 0.22f);
            var belly = new Color(0.82f, 0.78f, 0.55f);
            var wart = new Color(0.55f, 0.48f, 0.2f);
            Put(root, "Torso", Body("toad", new Vector4(-0.14f, 0.02f, 0.02f, 0.1f), new Vector4(-0.11f, 0.12f, 0.07f, 0.1f), new Vector4(-0.03f, 0.15f, 0.085f, 0.1f),
                new Vector4(0.06f, 0.13f, 0.075f, 0.1f), new Vector4(0.12f, 0.08f, 0.05f, 0.09f), new Vector4(0.15f, 0.02f, 0.02f, 0.09f)), Mat.Leather, hide, Vector3.zero);
            Put(root, "Throat", Ball(0.07f), Mat.Leather, belly, new Vector3(0f, 0.05f, 0.08f), default, new Vector3(1.5f, 0.6f, 1.1f));
            var rng = new System.Random(7);
            for (int i = 0; i < 16; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI, z = (float)rng.NextDouble() * 0.2f - 0.1f;
                float w = 0.13f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - z * z * 60f));
                Put(root, "Wart", Bead(0.008f + (float)rng.NextDouble() * 0.01f), Mat.Leather, i % 3 == 0 ? wart * 1.2f : wart, new Vector3(Mathf.Cos(a) * w, 0.1f + Mathf.Sin(a) * 0.08f, z), default, new Vector3(1f, 0.6f, 1f));
            }
            foreach (var (x, z) in new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) })
            {
                bool hind = z < 0;
                Leg(root, new Vector3(x * (hind ? 0.12f : 0.09f), 0.08f, hind ? -0.07f : 0.08f), hind ? 0.08f : 0.075f, hind ? 0.024f : 0.017f, Mat.Leather, hide, hind, belly, x * (hind ? 40f : 22f));
                if (hind) Put(root, "Thigh", Ball(0.05f), Mat.Leather, hide, new Vector3(x * 0.12f, 0.08f, -0.08f), new Vector3(0f, x * 20f, 0f), new Vector3(0.8f, 0.85f, 1.4f));
            }
            head = Pivot(root, "Head", new Vector3(0f, 0.13f, 0.13f));
            Put(head, "Skull", Body("toadHead", new Vector4(-0.05f, 0.08f, 0.05f, -0.03f), new Vector4(0f, 0.1f, 0.05f, -0.03f), new Vector4(0.04f, 0.08f, 0.035f, -0.035f), new Vector4(0.06f, 0.03f, 0.015f, -0.04f)), Mat.Leather, hide, Vector3.zero);
            Put(head, "Mouth", A.Sweep("toadMouth", A.Arc(0.075f, 200f, 340f, 11), 0.0035f, 0.0035f, 6), Mat.Dark, new Color(0.1f, 0.08f, 0.05f), new Vector3(0f, -0.048f, -0.01f), new Vector3(0f, 0f, 0f), new Vector3(1.1f, 1f, 0.85f));
            foreach (float s in new[] { -1f, 1f })
            {
                Put(head, "Dome", Ball(0.03f), Mat.Leather, hide, new Vector3(s * 0.05f, -0.002f, 0.005f));
                Put(head, "Lid", ItemKit.Torus(0.027f, 0.007f, 22, 6, 200f), Mat.Leather, hide * 0.8f, new Vector3(s * 0.05f, 0.006f, 0.01f), new Vector3(-60f, 0f, -10f * s));
                Eye(head, new Vector3(s * 0.054f, 0.004f, 0.022f), new Vector3(s * 0.7f, 0.5f, 0.6f), 0.02f, new Color(1f, 0.75f, 0.2f) * 0.85f, true);
                Put(head, "Gland", Ball(0.022f), Mat.Leather, wart, new Vector3(s * 0.07f, -0.01f, -0.04f), default, new Vector3(1f, 0.6f, 1.6f));
                Put(head, "Nostril", Bead(0.004f), Mat.Dark, new Color(0.05f, 0.05f, 0.03f), new Vector3(s * 0.012f, -0.028f, 0.07f));
            }
        }

        private void BuildImp(Transform root)
        {
            var wax = new Color(0.55f, 0.3f, 0.22f);
            var tallow = new Color(0.95f, 0.9f, 0.78f);
            var horn = new Color(0.9f, 0.85f, 0.7f);
            var flame = new Color(1f, 0.65f, 0.25f);
            var torso = MeshKit.Pivot(root, "Torso", new Vector3(0f, 0.16f, 0f), new Vector3(-35f, 0f, 0f));
            Put(torso, "Belly", Body("impBody", new Vector4(-0.08f, 0.01f, 0.01f, 0f), new Vector4(-0.06f, 0.06f, 0.055f, 0f), new Vector4(0f, 0.07f, 0.065f, 0f), new Vector4(0.06f, 0.055f, 0.05f, 0.01f), new Vector4(0.09f, 0.015f, 0.015f, 0.015f)), Mat.Leather, wax, Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.3f + 0.4f;
                var at = new Vector3(Mathf.Cos(a) * 0.055f, 0.03f + Mathf.Sin(a) * 0.02f, 0.03f - i * 0.02f);
                Put(torso, "Drip", A.Sweep("impDrip", new[] { Vector3.zero, new Vector3(0f, -0.015f, 0f), new Vector3(0f, -0.03f - i * 0.004f, 0.003f) }, 0.009f, 0.006f, 8), Mat.Cloth, tallow, at);
                Put(torso, "Bead", Bead(0.008f), Mat.Cloth, tallow, at + new Vector3(0f, -0.032f - i * 0.004f, 0.003f));
            }
            foreach (var (x, z) in new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) })
                Leg(root, new Vector3(x * 0.05f, z > 0 ? 0.13f : 0.12f, z > 0 ? 0.06f : -0.05f), z > 0 ? 0.11f : 0.12f, 0.014f, Mat.Leather, wax, z < 0, wax * 0.8f, x * 10f, horn);
            head = Pivot(root, "Head", new Vector3(0f, 0.27f, 0.09f));
            Put(head, "Skull", Ball(0.068f), Mat.Leather, wax, new Vector3(0f, 0.03f, 0f), default, new Vector3(1.08f, 0.95f, 1f));
            Put(head, "Brow", Ball(0.04f), Mat.Leather, wax * 0.9f, new Vector3(0f, 0.045f, 0.038f), default, new Vector3(1.6f, 0.45f, 0.8f));
            Shine(head, A.Sweep("impGrin", A.Arc(0.04f, 215f, 325f, 9), 0.004f, 0.004f, 6), flame * 1.2f, new Vector3(0f, 0.008f, 0.075f), new Vector3(90f, 0f, 0f));
            foreach (float s in new[] { -1f, 1f })
            {
                Put(head, "Horn", A.Sweep("impHorn", A.Curve(Vector3.zero, new Vector3(s * 0.04f, 0.04f, -0.01f), new Vector3(s * 0.03f, 0.08f, 0.03f), 7), 0.014f, 0.002f, 8), Mat.Bone, horn, new Vector3(s * 0.045f, 0.075f, -0.005f));
                Put(head, "Ear", ItemKit.Lathe("impEar", new[] { new Vector2(0.001f, 0f), new Vector2(0.018f, 0.005f), new Vector2(0.01f, 0.035f), new Vector2(0.001f, 0.06f) }, 10), Mat.Leather, wax, new Vector3(s * 0.065f, 0.03f, -0.01f), new Vector3(0f, 0f, s * -70f), new Vector3(1f, 1f, 0.4f));
                for (int r = 0; r < 3; r++) Put(head, "HornRing", ItemKit.Torus(0.012f - r * 0.003f, 0.0025f, 16, 5), Mat.Bone, horn * 0.75f, new Vector3(s * (0.045f + r * 0.012f), 0.083f + r * 0.012f, -0.006f), new Vector3(0f, 0f, s * 45f));
            }
            Eyes(head, 0.027f, 0.042f, 0.06f, 0.012f, new Color(1f, 0.85f, 0.3f), 0.4f);
            var candle = MeshKit.Pivot(head, "Candle", new Vector3(0f, 0.09f, -0.01f));
            Put(candle, "Stub", ItemKit.Lathe("impCandle", new[] { new Vector2(0.001f, 0f), new Vector2(0.026f, 0f), new Vector2(0.025f, 0.07f), new Vector2(0.02f, 0.078f), new Vector2(0.012f, 0.074f), new Vector2(0.001f, 0.076f) }, 12), Mat.Cloth, tallow, Vector3.zero);
            Put(candle, "Pool", Ball(0.03f), Mat.Cloth, tallow, new Vector3(0f, 0.004f, 0f), default, new Vector3(1.4f, 0.45f, 1.4f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.57f + 0.3f;
                Put(candle, "Run", A.Sweep("impRun", new[] { Vector3.zero, new Vector3(0f, -0.02f, 0f), new Vector3(0f, -0.035f - (i % 2) * 0.015f, 0f) }, 0.006f, 0.0045f, 7), Mat.Cloth, tallow, new Vector3(Mathf.Cos(a) * 0.025f, 0.072f, Mathf.Sin(a) * 0.025f));
            }
            Put(candle, "Wick", ItemKit.Tube(0.0025f, 0.0015f, 0.018f, 6), Mat.Dark, new Color(0.08f, 0.06f, 0.05f), new Vector3(0f, 0.074f, 0f));
            Shine(candle, ItemKit.Lathe("impFlame", new[] { new Vector2(0.001f, 0f), new Vector2(0.012f, 0.012f), new Vector2(0.01f, 0.03f), new Vector2(0.001f, 0.055f) }, 10), flame * 2f, new Vector3(0f, 0.086f, 0f));
            Shine(candle, Bead(0.006f), new Color(1f, 0.95f, 0.8f) * 2f, new Vector3(0f, 0.095f, 0f));
            var l = new GameObject("ImpCandle").AddComponent<Light>();
            l.transform.SetParent(head, false);
            l.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.7f, 0.4f);
            l.range = 2.6f;
            l.intensity = 0.8f;
            l.shadows = LightShadows.None;
            tail = Pivot(root, "Tail", new Vector3(0f, 0.12f, -0.08f));
            Put(tail, "Tail", A.Sweep("impTail", new[] { Vector3.zero, new Vector3(0f, -0.02f, -0.06f), new Vector3(0.02f, 0.0f, -0.13f), new Vector3(0.0f, 0.05f, -0.16f), new Vector3(-0.02f, 0.08f, -0.13f) }, 0.012f, 0.004f, 8), Mat.Leather, wax, Vector3.zero);
            Put(tail, "Spade", ItemKit.Lathe("impSpade", new[] { new Vector2(0.001f, 0f), new Vector2(0.022f, 0.012f), new Vector2(0.001f, 0.04f) }, 8), Mat.Leather, wax * 0.8f, new Vector3(-0.02f, 0.08f, -0.13f), new Vector3(40f, 0f, 30f), new Vector3(1f, 1f, 0.3f));
        }

        private void BuildMoth(Transform root)
        {
            var dust = new Color(0.85f, 0.8f, 0.65f);
            var umber = new Color(0.45f, 0.36f, 0.26f);
            var ink = new Color(0.15f, 0.1f, 0.08f);
            Put(root, "Thorax", Ball(0.042f), Mat.Cloth, dust * 0.85f, new Vector3(0f, 0.2f, 0.04f), default, new Vector3(1f, 1f, 1.15f));
            Put(root, "Collar", ItemKit.Torus(0.035f, 0.012f, 22, 8), Mat.Cloth, dust, new Vector3(0f, 0.205f, 0.075f), new Vector3(80f, 0f, 0f));
            for (int i = 0; i < 6; i++)
                Put(root, "Abdomen", Ball(0.034f - i * 0.004f), Mat.Cloth, i % 2 == 0 ? dust * 0.75f : umber, new Vector3(0f, 0.19f - i * 0.006f, -0.01f - i * 0.026f), default, new Vector3(1f, 0.95f, 0.8f));
            foreach (float s in new[] { -1f, 1f })
                for (int j = 0; j < 3; j++)
                    Put(root, "Leg", A.Sweep("mothLeg", A.Curve(Vector3.zero, new Vector3(s * 0.04f, 0.01f, (1 - j) * 0.02f), new Vector3(s * 0.055f, -0.06f, (1 - j) * 0.035f), 6), 0.004f, 0.002f, 5), Mat.Cloth, umber, new Vector3(s * 0.02f, 0.18f, 0.06f - j * 0.025f));
            head = Pivot(root, "Head", new Vector3(0f, 0.21f, 0.1f));
            Put(head, "Skull", Ball(0.03f), Mat.Cloth, dust * 0.7f, Vector3.zero);
            foreach (float s in new[] { -1f, 1f })
            {
                Put(head, "EyeBulb", Ball(0.017f), Mat.Dark, new Color(0.12f, 0.1f, 0.12f), new Vector3(s * 0.022f, 0.004f, 0.016f));
                Shine(head, ItemKit.Cabochon(0.012f, 0.006f), new Color(0.8f, 0.55f, 0.3f) * 0.6f, new Vector3(s * 0.03f, 0.006f, 0.022f), Face(new Vector3(s, 0.1f, 0.7f)));
                var stem = A.Curve(Vector3.zero, new Vector3(s * 0.03f, 0.05f, 0.03f), new Vector3(s * 0.065f, 0.07f, 0.02f), 7);
                var ant = MeshKit.Pivot(head, "Antenna", new Vector3(s * 0.012f, 0.025f, 0.02f));
                Put(ant, "Stem", A.Sweep("mothStem", stem, 0.0035f, 0.0015f, 5), Mat.Cloth, umber, Vector3.zero);
                for (int b = 1; b < stem.Length - 1; b++)
                    foreach (float side in new[] { -1f, 1f })
                        Put(ant, "Barb", Fang(0.0025f, 0.022f - b * 0.002f), Mat.Cloth, dust * 0.8f, stem[b], new Vector3(side * 55f, 0f, s * 30f));
                var wing = Pivot(root, "Wing", new Vector3(s * 0.035f, 0.215f, 0.05f));
                var fore = new[] { Vector3.zero, new Vector3(s * 0.08f, 0.004f, 0.04f), new Vector3(s * 0.18f, 0.006f, 0.05f), new Vector3(s * 0.26f, 0.004f, 0.02f), new Vector3(s * 0.27f, 0f, -0.03f), new Vector3(s * 0.2f, 0f, -0.06f), new Vector3(s * 0.08f, 0f, -0.05f), new Vector3(0f, 0f, -0.02f) };
                var hind = new[] { new Vector3(0f, -0.004f, -0.02f), new Vector3(s * 0.12f, -0.004f, -0.05f), new Vector3(s * 0.17f, -0.004f, -0.09f), new Vector3(s * 0.14f, -0.004f, -0.15f), new Vector3(s * 0.06f, -0.004f, -0.14f), new Vector3(0f, -0.004f, -0.08f) };
                Put(wing, "Fore", Sheet("mothFore" + s, new Vector3(s * 0.1f, 0.002f, -0.005f), fore), Mat.Cloth, dust, Vector3.zero);
                Put(wing, "Hind", Sheet("mothHind" + s, new Vector3(s * 0.07f, -0.004f, -0.08f), hind), Mat.Cloth, dust * 0.82f, Vector3.zero);
                Put(wing, "Vein", A.Sweep("mothVein", A.Curve(Vector3.zero, new Vector3(s * 0.12f, 0.006f, 0.05f), new Vector3(s * 0.26f, 0.006f, 0.02f), 7), 0.003f, 0.0012f, 5), Mat.Cloth, umber, Vector3.zero);
                Put(wing, "Band", A.Sweep("mothBand", A.Curve(new Vector3(s * 0.2f, 0.007f, 0.045f), new Vector3(s * 0.2f, 0.007f, 0f), new Vector3(s * 0.17f, 0.007f, -0.055f), 6), 0.004f, 0.004f, 5, 0.3f), Mat.Cloth, umber, Vector3.zero);
                var spot = new Vector3(s * 0.12f, 0.006f, 0f);
                Put(wing, "Ocellus", ItemKit.Cabochon(0.03f, 0.002f), Mat.Cloth, umber, spot);
                Put(wing, "Iris", ItemKit.Cabochon(0.02f, 0.003f), Mat.Cloth, ink, spot);
                Shine(wing, ItemKit.Cabochon(0.008f, 0.004f), new Color(0.9f, 0.75f, 0.4f) * 0.7f, spot);
                Put(wing, "HindSpot", ItemKit.Cabochon(0.018f, 0.002f), Mat.Cloth, ink, new Vector3(s * 0.11f, -0.002f, -0.1f));
                legs.Add(wing);
            }
            tail = Pivot(root, "Tail", new Vector3(0f, 0.2f, -0.1f));
        }

        private void BuildSalamander(Transform root)
        {
            var soot = new Color(0.32f, 0.13f, 0.08f);
            var ember = new Color(1f, 0.45f, 0.12f);
            var belly = new Color(0.55f, 0.25f, 0.1f);
            Put(root, "Torso", Body("salamander", new Vector4(-0.2f, 0.03f, 0.025f, 0.07f), new Vector4(-0.12f, 0.06f, 0.04f, 0.075f), new Vector4(-0.02f, 0.075f, 0.045f, 0.08f),
                new Vector4(0.08f, 0.065f, 0.04f, 0.08f), new Vector4(0.15f, 0.04f, 0.03f, 0.08f)), Mat.Leather, soot, Vector3.zero);
            Put(root, "Belly", Ball(0.06f), Mat.Leather, belly, new Vector3(0f, 0.05f, -0.02f), default, new Vector3(1.05f, 0.35f, 2.4f));
            for (int i = 0; i < 7; i++)
            {
                float z = 0.12f - i * 0.045f;
                Shine(root, ItemKit.Cabochon(0.012f + (i % 3) * 0.003f, 0.006f), ember * 1.4f, new Vector3((i % 2 == 0 ? 0.028f : -0.028f), 0.118f - Mathf.Abs(z) * 0.06f, z), new Vector3(0f, 0f, i % 2 == 0 ? -20f : 20f));
                Put(root, "Ridge", Fang(0.008f, 0.02f), Mat.Leather, soot * 0.7f, new Vector3(0f, 0.122f - Mathf.Abs(z) * 0.05f, z), new Vector3(-30f, 0f, 0f));
            }
            foreach (var (x, z) in new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) })
                Leg(root, new Vector3(x * 0.06f, 0.07f, z > 0 ? 0.08f : -0.11f), 0.07f, 0.014f, Mat.Leather, soot, z < 0, belly, x * 48f, new Color(0.3f, 0.25f, 0.2f));
            head = Pivot(root, "Head", new Vector3(0f, 0.08f, 0.16f));
            Put(head, "Skull", Body("salHead", new Vector4(-0.03f, 0.04f, 0.028f, 0f), new Vector4(0.01f, 0.055f, 0.03f, 0.002f), new Vector4(0.06f, 0.045f, 0.022f, -0.004f), new Vector4(0.09f, 0.02f, 0.012f, -0.008f)), Mat.Leather, soot, Vector3.zero);
            Shine(head, A.Sweep("salMouth", A.Arc(0.05f, 210f, 330f, 9), 0.0025f, 0.0025f, 5), ember * 1.1f, new Vector3(0f, -0.012f, 0.04f), default, new Vector3(1f, 1f, 0.9f));
            foreach (float s in new[] { -1f, 1f }) Eye(head, new Vector3(s * 0.035f, 0.022f, 0.035f), new Vector3(s * 0.8f, 0.6f, 0.5f), 0.011f, ember * 1.3f, true);
            tail = Pivot(root, "Tail", new Vector3(0f, 0.07f, -0.19f));
            var path = new[] { Vector3.zero, new Vector3(0.02f, -0.01f, -0.07f), new Vector3(0.05f, -0.03f, -0.15f), new Vector3(0.03f, -0.045f, -0.23f), new Vector3(-0.02f, -0.05f, -0.29f), new Vector3(-0.05f, -0.05f, -0.33f) };
            Put(tail, "Tail", A.Sweep("salTail", path, 0.03f, 0.004f, 10, 0.8f), Mat.Leather, soot, Vector3.zero);
            for (int i = 1; i < path.Length - 1; i++) Shine(tail, ItemKit.Cabochon(0.01f - i * 0.0012f, 0.005f), ember * 1.3f, path[i] + Vector3.up * (0.024f - i * 0.004f));
            Shine(tail, Fang(0.008f, 0.04f), ember * 1.6f, path[5], Face(path[5] - path[4]));
        }

        private void BuildMimicPup(Transform root)
        {
            var wood = new Color(0.45f, 0.28f, 0.14f);
            var iron = new Color(0.32f, 0.31f, 0.33f);
            var brass = new Color(0.82f, 0.62f, 0.3f);
            var tooth = new Color(0.95f, 0.92f, 0.85f);
            var flesh = new Color(0.55f, 0.12f, 0.16f);
            var box = MeshKit.Pivot(root, "Box", new Vector3(0f, 0.15f, 0f));
            for (int i = 0; i < 4; i++)
                Put(box, "Plank", ItemKit.Slab(new Vector3(0.24f, 0.033f, 0.3f)), Mat.Wood, wood * (0.9f + (i % 2) * 0.12f), new Vector3(0f, -0.052f + i * 0.035f, 0f));
            Put(box, "Floor", ItemKit.Slab(new Vector3(0.226f, 0.004f, 0.286f)), Mat.Leather, flesh, new Vector3(0f, 0.07f, 0f));
            foreach (float z in new[] { -0.1f, 0.1f })
            {
                Put(box, "Band", ItemKit.Slab(new Vector3(0.252f, 0.148f, 0.024f)), Mat.Steel, iron, new Vector3(0f, 0f, z));
                foreach (float x in new[] { -1f, 1f }) Put(box, "Rivet", Bead(0.006f), Mat.Gold, brass, new Vector3(x * 0.126f, 0.03f, z));
            }
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    Put(box, "Corner", ItemKit.Slab(new Vector3(0.03f, 0.152f, 0.03f)), Mat.Gold, brass * 0.8f, new Vector3(x * 0.112f, 0f, z * 0.142f));
            for (int i = 0; i < 6; i++) Put(box, "Tooth", Fang(0.01f, 0.026f), Mat.Bone, tooth, new Vector3(-0.09f + i * 0.036f, 0.072f, 0.135f));
            foreach (float x in new[] { -1f, 1f }) Put(box, "SideTooth", Fang(0.008f, 0.022f), Mat.Bone, tooth, new Vector3(x * 0.105f, 0.072f, 0.06f));
            foreach (float s in new[] { -1f, 1f }) Eye(box, new Vector3(s * 0.06f, 0.06f, 0.13f), new Vector3(0f, 0.3f, 1f), 0.014f, new Color(1f, 0.8f, 0.25f));
            Put(box, "Tongue", A.Sweep("mimicTongue", new[] { new Vector3(0f, 0.07f, 0.05f), new Vector3(0f, 0.08f, 0.14f), new Vector3(0.01f, 0.02f, 0.19f), new Vector3(0.02f, -0.06f, 0.2f), new Vector3(0.025f, -0.1f, 0.18f) }, 0.022f, 0.012f, 10, 0.35f), Mat.Leather, new Color(0.62f, 0.28f, 0.42f), Vector3.zero);
            foreach (var (x, z) in new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) })
                Leg(root, new Vector3(x * 0.09f, 0.09f, z * 0.1f), 0.1f, 0.014f, Mat.Leather, flesh * 0.8f, z < 0, flesh * 0.7f, x * 20f, tooth);
            head = Pivot(root, "Head", new Vector3(0f, 0.22f, -0.14f));
            Put(head, "Lid", ItemKit.Lathe("mimicLid", new[] { new Vector2(0.001f, 0f), new Vector2(0.15f, 0f), new Vector2(0.15f, 0.244f), new Vector2(0.001f, 0.244f) }, 14, true, 180f), Mat.Wood, wood, new Vector3(0.122f, 0f, 0.15f), new Vector3(0f, 0f, 90f), new Vector3(0.5f, 1f, 1f));
            Put(head, "Palate", ItemKit.Slab(new Vector3(0.236f, 0.006f, 0.296f)), Mat.Leather, flesh, new Vector3(0f, 0.001f, 0.15f));
            Put(head, "Rim", ItemKit.Slab(new Vector3(0.246f, 0.02f, 0.3f)), Mat.Wood, wood * 0.8f, new Vector3(0f, 0.005f, 0.15f));
            foreach (float z in new[] { 0.07f, 0.23f })
                Put(head, "LidBand", ItemKit.Torus(0.152f, 0.009f, 24, 6, 180f), Mat.Steel, iron, new Vector3(z - 0.15f, 0f, 0.15f), new Vector3(0f, 0f, 90f), new Vector3(0.5f, 1f, 1f));
            Put(head, "Lock", ItemKit.Slab(new Vector3(0.05f, 0.05f, 0.012f)), Mat.Gold, brass, new Vector3(0f, 0.0f, 0.305f));
            Put(head, "Keyhole", ItemKit.Slab(new Vector3(0.01f, 0.022f, 0.004f)), Mat.Dark, new Color(0.04f, 0.03f, 0.03f), new Vector3(0f, -0.004f, 0.312f));
            Put(head, "Hasp", ItemKit.Torus(0.012f, 0.004f, 16, 6, 200f), Mat.Gold, brass, new Vector3(0f, 0.026f, 0.31f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 6; i++) Put(head, "Tooth", Fang(0.01f, 0.03f), Mat.Bone, tooth, new Vector3(-0.09f + i * 0.036f, -0.005f, 0.285f), new Vector3(180f, 0f, 0f));
        }

        private void BuildWhelp(Transform root)
        {
            var stone = new Color(0.5f, 0.49f, 0.47f);
            var dark = stone * 0.7f;
            var moss = new Color(0.28f, 0.36f, 0.18f);
            Put(root, "Body", Body("whelp", new Vector4(-0.11f, 0.02f, 0.02f, 0.14f), new Vector4(-0.08f, 0.08f, 0.08f, 0.15f), new Vector4(0f, 0.09f, 0.1f, 0.2f), new Vector4(0.06f, 0.07f, 0.08f, 0.27f), new Vector4(0.08f, 0.02f, 0.03f, 0.3f)), Mat.StoneWall, stone, Vector3.zero);
            Put(root, "Chest", Ball(0.06f), Mat.StoneWall, stone * 1.08f, new Vector3(0f, 0.2f, 0.07f), default, new Vector3(1.1f, 1.2f, 0.7f));
            for (int i = 0; i < 3; i++) Put(root, "Ridge", Fang(0.015f, 0.04f), Mat.StoneWall, dark, new Vector3(0f, 0.3f - i * 0.06f, -0.04f - i * 0.03f), new Vector3(-60f - i * 15f, 0f, 0f));
            Put(root, "Moss", Ball(0.03f), Mat.Cloth, moss, new Vector3(0.05f, 0.25f, -0.05f), default, new Vector3(1.4f, 0.4f, 1.2f));
            Put(root, "Moss", Ball(0.022f), Mat.Cloth, moss, new Vector3(-0.07f, 0.06f, -0.06f), default, new Vector3(1.4f, 0.5f, 1.2f));
            foreach (float s in new[] { -1f, 1f })
            {
                Put(root, "Haunch", Ball(0.06f), Mat.StoneWall, stone, new Vector3(s * 0.075f, 0.08f, -0.05f), default, new Vector3(0.9f, 1f, 1.25f));
                Put(root, "Foot", Ball(0.03f), Mat.StoneWall, stone * 0.9f, new Vector3(s * 0.07f, 0.015f, 0.02f), default, new Vector3(1.1f, 0.5f, 1.6f));
                for (int t = 0; t < 3; t++) Put(root, "Talon", Fang(0.007f, 0.025f), Mat.StoneWall, dark, new Vector3(s * 0.07f + (t - 1) * 0.015f, 0.012f, 0.065f), new Vector3(80f, 0f, 0f));
                Put(root, "Arm", A.Sweep("whelpArm", A.Curve(Vector3.zero, new Vector3(s * 0.03f, -0.08f, 0.05f), new Vector3(s * -0.01f, -0.17f, 0.07f), 7), 0.022f, 0.014f, 9), Mat.StoneWall, stone, new Vector3(s * 0.07f, 0.23f, 0.05f));
                for (int t = 0; t < 3; t++) Put(root, "Claw", Fang(0.006f, 0.03f), Mat.StoneWall, dark, new Vector3(s * 0.06f + (t - 1) * 0.012f, 0.05f, 0.13f), new Vector3(120f, 0f, 0f));
                var wing = Pivot(root, "Wing", new Vector3(s * 0.06f, 0.28f, -0.06f));
                var elbow = new Vector3(s * 0.11f, 0.12f, -0.04f);
                var tips = new[] { new Vector3(s * 0.28f, 0.06f, -0.06f), new Vector3(s * 0.27f, -0.05f, -0.08f), new Vector3(s * 0.19f, -0.12f, -0.08f), new Vector3(s * 0.08f, -0.12f, -0.06f) };
                Put(wing, "Spar", A.Sweep("whelpSpar", A.Curve(Vector3.zero, new Vector3(s * 0.04f, 0.1f, -0.02f), elbow, 6), 0.02f, 0.014f, 8), Mat.StoneWall, stone * 0.85f, Vector3.zero);
                Put(wing, "Knuckle", Ball(0.018f), Mat.StoneWall, dark, elbow);
                Put(wing, "Hook", Fang(0.01f, 0.04f), Mat.StoneWall, dark, elbow, new Vector3(0f, 0f, s * -30f));
                for (int f = 0; f < 3; f++) Put(wing, "Finger", A.Sweep("whelpFinger", A.Curve(elbow, Vector3.Lerp(elbow, tips[f], 0.5f) + Vector3.up * 0.02f, tips[f], 6), 0.01f, 0.004f, 7), Mat.StoneWall, stone * 0.8f, Vector3.zero);
                var edge = new List<Vector3> { Vector3.zero, elbow };
                for (int i = 0; i < tips.Length; i++)
                {
                    var prev = i == 0 ? elbow : tips[i - 1];
                    if (i > 0) edge.Add(Vector3.Lerp(prev, tips[i], 0.5f) + (elbow - Vector3.Lerp(prev, tips[i], 0.5f)) * 0.2f);
                    edge.Add(tips[i]);
                }
                edge.Add(new Vector3(0f, -0.08f, -0.04f));
                Put(wing, "Membrane", Sheet("whelpWing" + s, new Vector3(s * 0.1f, 0.02f, -0.05f), edge.ToArray()), Mat.StoneWall, stone * 0.68f, Vector3.zero);
                legs.Add(wing);
            }
            head = Pivot(root, "Head", new Vector3(0f, 0.36f, 0.07f));
            Put(head, "Skull", Body("whelpHead", new Vector4(-0.06f, 0.02f, 0.02f, 0.01f), new Vector4(-0.04f, 0.07f, 0.06f, 0.01f), new Vector4(0.02f, 0.075f, 0.06f, 0f), new Vector4(0.07f, 0.05f, 0.04f, -0.02f), new Vector4(0.1f, 0.02f, 0.02f, -0.03f)), Mat.StoneWall, stone, Vector3.zero);
            Put(head, "Brow", Ball(0.04f), Mat.StoneWall, dark * 1.2f, new Vector3(0f, 0.035f, 0.045f), default, new Vector3(1.8f, 0.4f, 0.7f));
            Put(head, "Jaw", A.Sweep("whelpJaw", A.Curve(new Vector3(0f, -0.04f, -0.01f), new Vector3(0f, -0.06f, 0.05f), new Vector3(0f, -0.045f, 0.1f), 6), 0.035f, 0.016f, 9, 0.45f), Mat.StoneWall, stone * 0.95f, Vector3.zero);
            Put(head, "Grin", A.Sweep("whelpGrin", A.Arc(0.05f, 215f, 325f, 9), 0.004f, 0.004f, 6), Mat.Dark, new Color(0.05f, 0.04f, 0.04f), new Vector3(0f, -0.032f, 0.06f), default, new Vector3(1f, 1f, 0.8f));
            foreach (float s in new[] { -1f, 1f })
            {
                Put(head, "Horn", A.Sweep("whelpHorn", A.Curve(Vector3.zero, new Vector3(s * 0.04f, 0.04f, -0.04f), new Vector3(s * 0.03f, 0.0f, -0.1f), 8), 0.016f, 0.002f, 8), Mat.StoneWall, dark, new Vector3(s * 0.045f, 0.045f, -0.01f));
                Put(head, "Ear", ItemKit.Lathe("whelpEar", new[] { new Vector2(0.001f, 0f), new Vector2(0.02f, 0.006f), new Vector2(0.012f, 0.04f), new Vector2(0.001f, 0.07f) }, 10), Mat.StoneWall, stone, new Vector3(s * 0.07f, 0.01f, -0.01f), new Vector3(0f, 0f, s * -75f), new Vector3(1f, 1f, 0.4f));
                Put(head, "Fang", Fang(0.006f, 0.024f), Mat.Bone, new Color(0.85f, 0.82f, 0.75f), new Vector3(s * 0.025f, -0.03f, 0.08f), new Vector3(180f, 0f, 0f));
            }
            Eyes(head, 0.032f, 0.015f, 0.065f, 0.012f, new Color(1f, 0.62f, 0.2f) * 1.1f, 0.45f);
            tail = Pivot(root, "Tail", new Vector3(0f, 0.1f, -0.12f));
            var path = new[] { Vector3.zero, new Vector3(0f, -0.06f, -0.08f), new Vector3(0.03f, -0.07f, -0.17f), new Vector3(0.02f, -0.02f, -0.24f) };
            Put(tail, "Tail", A.Sweep("whelpTail", path, 0.024f, 0.008f, 9), Mat.StoneWall, stone, Vector3.zero);
            Put(tail, "Spade", ItemKit.Lathe("whelpSpade", new[] { new Vector2(0.001f, 0f), new Vector2(0.032f, 0.02f), new Vector2(0.001f, 0.065f) }, 8), Mat.StoneWall, dark, path[3], Face(path[3] - path[2]), new Vector3(1f, 1f, 0.3f));
        }

        private void BuildHomunculus(Transform root)
        {
            var brass = new Color(0.72f, 0.55f, 0.28f);
            var skin = new Color(0.86f, 0.74f, 0.68f);
            var amber = new Color(1f, 0.68f, 0.32f);
            var jar = MeshKit.Pivot(root, "Jar", new Vector3(0f, 0.12f, 0f));
            Put(jar, "Base", ItemKit.Lathe("homBase", new[] { new Vector2(0.001f, 0f), new Vector2(0.12f, 0f), new Vector2(0.126f, 0.012f), new Vector2(0.118f, 0.03f), new Vector2(0.108f, 0.036f), new Vector2(0.001f, 0.036f) }, 14), Mat.Gold, brass, Vector3.zero);
            Shine(jar, ItemKit.Lathe("homFluid", new[] { new Vector2(0.001f, 0.035f), new Vector2(0.1f, 0.035f), new Vector2(0.104f, 0.12f), new Vector2(0.1f, 0.16f), new Vector2(0.001f, 0.16f) }, 14), amber * 0.4f, Vector3.zero);
            Put(jar, "Glass", ItemKit.Lathe("homGlass", new[] { new Vector2(0.106f, 0.034f), new Vector2(0.112f, 0.1f), new Vector2(0.11f, 0.17f), new Vector2(0.094f, 0.205f), new Vector2(0.066f, 0.225f), new Vector2(0.062f, 0.25f) }, 14), Mat.Smoke, new Color(0.9f, 0.8f, 0.6f, 0.3f), Vector3.zero);
            Put(jar, "Hoop", ItemKit.Torus(0.114f, 0.007f, 32, 6), Mat.Gold, brass, new Vector3(0f, 0.17f, 0f));
            Put(jar, "Neck", ItemKit.Torus(0.066f, 0.008f, 28, 6), Mat.Gold, brass, new Vector3(0f, 0.235f, 0f));
            for (int k = 0; k < 5; k++)
            {
                var path = A.Curve(new Vector3(0f, 0.035f, 0.118f), new Vector3(0f, 0.14f, 0.13f), new Vector3(0f, 0.23f, 0.07f), 8);
                Put(jar, "Strap", A.Sweep("homStrap", path, 0.0045f, 0.0045f, 6), Mat.Gold, brass, Vector3.zero, new Vector3(0f, k * 72f + 36f, 0f));
                Put(jar, "Stud", Bead(0.007f), Mat.Gold, brass * 1.15f, Quaternion.Euler(0f, k * 72f + 36f, 0f) * new Vector3(0f, 0.17f, 0.12f));
            }
            Put(jar, "Cork", ItemKit.Tube(0.056f, 0.062f, 0.05f, 12), Mat.Wood, new Color(0.62f, 0.46f, 0.3f), new Vector3(0f, 0.24f, 0f));
            Put(jar, "Wax", ItemKit.Lathe("homWax", new[] { new Vector2(0.001f, 0f), new Vector2(0.068f, 0f), new Vector2(0.07f, 0.01f), new Vector2(0.05f, 0.022f), new Vector2(0.001f, 0.026f) }, 12), Mat.Cloth, new Color(0.55f, 0.08f, 0.06f), new Vector3(0f, 0.286f, 0f));
            Put(jar, "Seal", ItemKit.Cabochon(0.022f, 0.008f), Mat.Gold, brass, new Vector3(0f, 0.31f, 0f));
            Put(jar, "Dribble", A.Sweep("homDribble", new[] { Vector3.zero, new Vector3(0.004f, -0.02f, 0f), new Vector3(0f, -0.04f, 0.002f) }, 0.008f, 0.005f, 7), Mat.Cloth, new Color(0.55f, 0.08f, 0.06f), new Vector3(0.066f, 0.29f, 0f));
            var babe = MeshKit.Pivot(jar, "Babe", new Vector3(0f, 0.1f, 0.01f), new Vector3(20f, 0f, 0f));
            Put(babe, "Body", Ball(0.04f), Mat.Cloth, skin, Vector3.zero, default, new Vector3(1f, 1.15f, 0.9f));
            Put(babe, "Head", Ball(0.042f), Mat.Cloth, skin, new Vector3(0f, 0.065f, 0.01f));
            Put(babe, "Cord", A.Sweep("homCord", A.Curve(new Vector3(0f, -0.02f, 0.03f), new Vector3(0.05f, -0.04f, 0.05f), new Vector3(0.07f, -0.06f, -0.02f), 7), 0.005f, 0.004f, 6), Mat.Leather, new Color(0.7f, 0.4f, 0.4f), Vector3.zero);
            foreach (float s in new[] { -1f, 1f })
            {
                Put(babe, "Knee", Ball(0.018f), Mat.Cloth, skin, new Vector3(s * 0.022f, -0.015f, 0.03f));
                Put(babe, "Fist", Bead(0.012f), Mat.Cloth, skin, new Vector3(s * 0.016f, 0.035f, 0.04f));
                Put(babe, "Lid", Ball(0.008f), Mat.Cloth, skin * 0.85f, new Vector3(s * 0.016f, 0.07f, 0.045f), default, new Vector3(1.3f, 0.6f, 1f));
                Shine(babe, Bead(0.006f), new Color(0.2f, 0.9f, 0.6f) * 0.8f, new Vector3(s * 0.016f, 0.066f, 0.048f));
            }
            for (int i = 0; i < 4; i++) Shine(jar, Bead(0.006f + (i % 2) * 0.003f), amber * 0.9f, new Vector3(Mathf.Cos(i * 1.9f) * 0.06f, 0.06f + i * 0.025f, Mathf.Sin(i * 1.9f) * 0.06f));
            foreach (float s in new[] { -1f, 1f })
            {
                var leg = Pivot(root, "Leg", new Vector3(s * 0.05f, 0.13f, 0f));
                var knee = new Vector3(s * 0.015f, -0.07f, 0.025f);
                var ankle = new Vector3(s * 0.015f, -0.12f, 0f);
                Put(leg, "Leg", A.Sweep("homLeg", A.Curve(Vector3.zero, knee, ankle, 6), 0.012f, 0.008f, 8), Mat.Cloth, skin, Vector3.zero);
                Put(leg, "Foot", Ball(0.016f), Mat.Cloth, skin * 0.92f, ankle + new Vector3(0f, -0.002f, 0.012f), default, new Vector3(1f, 0.55f, 1.6f));
                for (int t = 0; t < 3; t++) Put(leg, "Toe", Bead(0.005f), Mat.Cloth, skin * 0.9f, ankle + new Vector3((t - 1) * 0.008f, -0.004f, 0.035f));
                legs.Add(leg);
                Put(jar, "Arm", A.Sweep("homArm", A.Curve(new Vector3(s * 0.1f, 0.12f, 0f), new Vector3(s * 0.16f, 0.1f, 0.02f), new Vector3(s * 0.17f, 0.04f, 0.05f), 6), 0.01f, 0.007f, 8), Mat.Cloth, skin, Vector3.zero);
                Put(jar, "Hand", Ball(0.014f), Mat.Cloth, skin, new Vector3(s * 0.17f, 0.035f, 0.05f), default, new Vector3(1f, 1.2f, 0.9f));
                Put(jar, "Cuff", ItemKit.Torus(0.012f, 0.004f, 16, 6), Mat.Gold, brass, new Vector3(s * 0.106f, 0.12f, 0f), new Vector3(0f, 0f, 90f));
            }
            head = Pivot(jar, "Head", new Vector3(0f, 0.17f, 0.02f));
            tail = Pivot(root, "Tail", new Vector3(0f, 0.12f, -0.1f));
        }

        private void BuildSkullCrab(Transform root)
        {
            var bone = new Color(0.86f, 0.82f, 0.7f);
            var shell = new Color(0.72f, 0.26f, 0.14f);
            var dark = new Color(0.05f, 0.04f, 0.04f);
            var skull = Pivot(root, "Skull", new Vector3(0f, 0.12f, -0.02f));
            Put(skull, "Cranium", ItemKit.Lathe("crabCranium", new[] { new Vector2(0.001f, 0.12f), new Vector2(0.06f, 0.11f), new Vector2(0.1f, 0.075f), new Vector2(0.115f, 0.02f), new Vector2(0.1f, -0.03f), new Vector2(0.07f, -0.05f) }, 14), Mat.Bone, bone, new Vector3(0f, -0.02f, -0.02f), default, new Vector3(0.9f, 1f, 1.05f));
            Put(skull, "Face", Body("crabFace", new Vector4(-0.02f, 0.07f, 0.05f, 0f), new Vector4(0.04f, 0.072f, 0.055f, -0.01f), new Vector4(0.08f, 0.055f, 0.045f, -0.03f), new Vector4(0.1f, 0.03f, 0.02f, -0.05f)), Mat.Bone, bone, new Vector3(0f, -0.01f, 0.02f));
            Put(skull, "Crack", A.Sweep("crabCrack", new[] { new Vector3(0.02f, 0.1f, -0.03f), new Vector3(0.035f, 0.08f, 0.02f), new Vector3(0.02f, 0.06f, 0.06f), new Vector3(0.04f, 0.04f, 0.085f) }, 0.003f, 0.002f, 5), Mat.Dark, dark, Vector3.zero);
            foreach (float s in new[] { -1f, 1f })
            {
                Put(skull, "Socket", Ball(0.03f), Mat.Dark, dark, new Vector3(s * 0.04f, 0.0f, 0.085f), default, new Vector3(1f, 0.85f, 0.6f));
                Put(skull, "Stalk", A.Sweep("crabStalk", A.Curve(Vector3.zero, new Vector3(0f, 0.02f, 0.03f), new Vector3(s * 0.01f, 0.05f, 0.04f), 6), 0.007f, 0.005f, 7), Mat.Leather, shell, new Vector3(s * 0.04f, 0f, 0.08f));
                Put(skull, "EyeBulb", Ball(0.013f), Mat.Leather, shell * 0.8f, new Vector3(s * 0.05f, 0.05f, 0.12f));
                Shine(skull, ItemKit.Cabochon(0.009f, 0.006f), new Color(0.3f, 0.9f, 1f) * 0.9f, new Vector3(s * 0.05f, 0.054f, 0.13f), Face(new Vector3(0f, 0.4f, 1f)));
                Put(skull, "Cheekbone", A.Sweep("crabCheek", A.Curve(Vector3.zero, new Vector3(s * 0.02f, -0.01f, -0.03f), new Vector3(s * 0.01f, -0.005f, -0.065f), 5), 0.01f, 0.007f, 6), Mat.Bone, bone * 0.9f, new Vector3(s * 0.06f, -0.03f, 0.08f));
            }
            Put(skull, "Nose", ItemKit.Lathe("crabNose", new[] { new Vector2(0.001f, 0f), new Vector2(0.012f, 0.004f), new Vector2(0.008f, 0.025f), new Vector2(0.001f, 0.03f) }, 8), Mat.Dark, dark, new Vector3(0f, -0.04f, 0.11f), new Vector3(-80f, 0f, 0f), new Vector3(1f, 1f, 0.3f));
            for (int i = 0; i < 6; i++) Put(skull, "Tooth", ItemKit.Slab(new Vector3(0.012f, 0.022f, 0.01f)), Mat.Bone, bone * (i % 2 == 0 ? 0.95f : 0.85f), Quaternion.Euler(0f, (i - 2.5f) * 14f, 0f) * new Vector3(0f, -0.075f, 0.1f));
            var rng = new System.Random(11);
            for (int i = 0; i < 7; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, h = (float)rng.NextDouble() * 0.6f + 0.2f;
                var at = new Vector3(Mathf.Cos(a) * 0.095f * (1f - h * 0.5f), 0.02f + h * 0.09f, Mathf.Sin(a) * 0.1f * (1f - h * 0.5f) - 0.04f);
                Put(skull, "Barnacle", ItemKit.Lathe("barnacle", new[] { new Vector2(0.001f, 0f), new Vector2(0.012f, 0f), new Vector2(0.01f, 0.012f), new Vector2(0.005f, 0.014f), new Vector2(0.004f, 0.008f) }, 10), Mat.Bone, new Color(0.65f, 0.62f, 0.55f), at, Face(at - new Vector3(0f, 0f, -0.04f)));
            }
            for (int p = 0; p < 3; p++)
            {
                float z = Mathf.Lerp(0.02f, -0.08f, p / 2f);
                foreach (float s in new[] { -1f, 1f })
                {
                    var hip = Pivot(root, "Hip", new Vector3(s * 0.04f, 0.07f, z));
                    hip.localRotation = Quaternion.Euler(0f, s * Mathf.Lerp(-40f, 40f, p / 2f), 0f);
                    var swing = Pivot(hip, "Swing", Vector3.zero);
                    var knee = new Vector3(s * 0.08f, 0.07f, 0f);
                    var foot = new Vector3(s * 0.17f, -0.065f, 0f);
                    Put(swing, "Femur", A.Sweep("crabFemur", A.Curve(Vector3.zero, new Vector3(s * 0.035f, 0.05f, 0f), knee, 5), 0.011f, 0.009f, 7), Mat.Leather, shell, Vector3.zero);
                    Put(swing, "Joint", Bead(0.011f), Mat.Leather, shell * 0.8f, knee);
                    Put(swing, "Tibia", A.Sweep("crabTibia", A.Curve(knee, new Vector3(s * 0.14f, 0.03f, 0f), foot, 6), 0.009f, 0.0015f, 7), Mat.Leather, shell * 1.1f, Vector3.zero);
                    for (int b = 0; b < 2; b++) Put(swing, "Spine", Fang(0.003f, 0.012f), Mat.Leather, shell * 0.7f, Vector3.Lerp(knee, foot, 0.25f + b * 0.25f), new Vector3(0f, 0f, s * -20f));
                    legs.Add(swing);
                }
            }
            head = Pivot(root, "Head", new Vector3(0f, 0.05f, 0.12f));
            foreach (float s in new[] { -1f, 1f })
            {
                float big = s > 0f ? 1.3f : 0.85f;
                Put(head, "ClawArm", A.Sweep("crabClawArm", A.Curve(new Vector3(s * 0.04f, 0f, -0.03f), new Vector3(s * 0.09f, 0.03f, 0f), new Vector3(s * 0.08f, 0.015f, 0.06f), 6), 0.012f, 0.01f, 7), Mat.Leather, shell, Vector3.zero);
                var claw = MeshKit.Pivot(head, "Claw", new Vector3(s * 0.08f, 0.015f, 0.08f));
                Put(claw, "Palm", Ball(0.03f * big), Mat.Leather, shell, Vector3.zero, default, new Vector3(0.85f, 0.7f, 1.35f));
                Put(claw, "Finger", A.Sweep("crabFinger" + big, A.Curve(new Vector3(0f, 0.005f, 0.03f * big), new Vector3(s * 0.012f, 0.02f * big, 0.06f * big), new Vector3(0f, 0.004f, 0.085f * big), 6), 0.012f * big, 0.002f, 7), Mat.Leather, shell * 1.15f, Vector3.zero);
                Put(claw, "Thumb", A.Sweep("crabThumb" + big, A.Curve(new Vector3(0f, -0.008f, 0.03f * big), new Vector3(s * -0.008f, -0.016f * big, 0.055f * big), new Vector3(0f, -0.004f, 0.07f * big), 6), 0.009f * big, 0.002f, 7), Mat.Leather, shell * 0.9f, Vector3.zero);
                for (int t = 0; t < 3; t++) Put(claw, "Nub", Bead(0.004f), Mat.Bone, bone, new Vector3(0f, -0.002f, (0.045f + t * 0.01f) * big));
            }
            tail = Pivot(root, "Tail", new Vector3(0f, 0.05f, -0.15f));
        }

        private void BuildJelly(Transform root)
        {
            var bellGlow = new Color(0.55f, 0.32f, 1f);
            var frill = new Color(0.75f, 0.55f, 0.9f);
            head = Pivot(root, "Bell", Vector3.up * 0.3f);
            Shine(head, ItemKit.Lathe("jellyBell", new[] { new Vector2(0.001f, 0.15f), new Vector2(0.07f, 0.14f), new Vector2(0.13f, 0.1f), new Vector2(0.16f, 0.03f), new Vector2(0.165f, -0.015f), new Vector2(0.15f, -0.03f), new Vector2(0.12f, -0.012f), new Vector2(0.06f, 0.02f), new Vector2(0.001f, 0.035f) }, 16), bellGlow * 0.32f, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var path = A.Curve(new Vector3(0f, 0.15f, 0f), new Vector3(0f, 0.12f, 0.1f), new Vector3(0f, 0.02f, 0.16f), 7);
                Put(head, "Rib", A.Sweep("jellyRib", path, 0.004f, 0.003f, 5), Mat.Cloth, frill * 0.9f, new Vector3(0f, 0.002f, 0f), new Vector3(0f, i * 45f + 22.5f, 0f));
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f;
                Shine(head, ItemKit.Torus(0.028f, 0.008f, 18, 6), new Color(1f, 0.6f, 0.9f) * 0.85f, new Vector3(Mathf.Sin(a) * 0.055f, 0.045f, Mathf.Cos(a) * 0.055f), new Vector3(0f, i * 90f, 0f), new Vector3(1f, 1f, 1.4f));
            }
            Shine(head, Ball(0.045f), bellGlow * 1.1f, new Vector3(0f, 0.06f, 0f), default, new Vector3(1.2f, 0.75f, 1.2f));
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                Put(head, "Scallop", Bead(0.013f), Mat.Cloth, frill, new Vector3(Mathf.Sin(a) * 0.158f, -0.025f, Mathf.Cos(a) * 0.158f), default, new Vector3(1.3f, 0.6f, 1.3f));
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var p = Pivot(head, "Tendril", new Vector3(Mathf.Sin(a) * 0.14f, -0.02f, Mathf.Cos(a) * 0.14f));
                float len = i % 2 == 0 ? 0.34f : 0.24f;
                var wave = new[] { Vector3.zero, new Vector3(0.012f, -len * 0.25f, 0f), new Vector3(-0.012f, -len * 0.5f, 0.006f), new Vector3(0.01f, -len * 0.75f, -0.004f), new Vector3(0f, -len, 0f) };
                Shine(p, A.Sweep("jellyTendril" + (i % 2), wave, 0.0055f, 0.0015f, 6), bellGlow * 0.55f, Vector3.zero);
                legs.Add(p);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var arm = Pivot(head, "Arm", new Vector3(s * 0.03f, -0.01f, 0f));
                var path = new[] { Vector3.zero, new Vector3(s * 0.015f, -0.08f, 0.01f), new Vector3(-s * 0.01f, -0.17f, 0f), new Vector3(s * 0.012f, -0.26f, -0.01f), new Vector3(0f, -0.33f, 0f) };
                Put(arm, "Ribbon", A.Sweep("jellyArm", path, 0.018f, 0.005f, 8, 0.3f), Mat.Cloth, frill, Vector3.zero);
                for (int k = 0; k < 4; k++) Put(arm, "Frill", Bead(0.012f - k * 0.002f), Mat.Cloth, frill * 1.1f, path[k + 1] * 0.92f + new Vector3(s * 0.012f, 0f, 0f), default, new Vector3(1.4f, 0.7f, 0.5f));
                legs.Add(arm);
            }
        }
    }
}
