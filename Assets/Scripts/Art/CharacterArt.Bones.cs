using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly float[] BothSides = { -1f, 1f };
        private static readonly Color BoneShade = new Color(0.82f, 0.77f, 0.66f), BoneTooth = new Color(0.94f, 0.9f, 0.76f), SocketBlack = new Color(0.03f, 0.025f, 0.025f);
        private static readonly float[] ShaftT = { 0f, 0.05f, 0.17f, 0.5f, 0.83f, 0.95f, 1f };
        private static readonly float[] ShaftR = { 0.36f, 0.52f, 0.3f, 0.22f, 0.3f, 0.52f, 0.36f };

        private static GameObject BonePart(Transform p, string name, Mesh m, Vector3 at, Vector3 euler = default, Vector3? scale = null) =>
            MeshKit.Part(p, name, m, Mat.Bone, at, euler, scale);

        private static Mesh BoneShaft(Vector3 a, Vector3 b, float thick, int sides = 5)
        {
            var pts = new Vector3[ShaftT.Length];
            var r = new float[ShaftT.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                pts[i] = Vector3.Lerp(a, b, ShaftT[i]);
                r[i] = ShaftR[i] * thick;
            }
            return BeastKit.Sweep("shaft" + BeastKit.K(a.x, a.y, a.z, b.x, b.y, b.z, thick, sides), pts, r, r, sides);
        }

        private static Mesh SkullCranium => BeastKit.Blob("cranium2", new Vector3(0.1f, 0.112f, 0.125f), 16, 11, p =>
        {
            if (p.y < -0.055f) p.y = -0.055f + (p.y + 0.055f) * 0.62f;
            float front = Mathf.Clamp01(p.z / 0.125f), band = 1f - Mathf.Clamp01(Mathf.Abs(p.y + 0.01f) / 0.1f);
            p.x *= 1f - 0.13f * front * band;
            if (p.z > 0.075f) p.z = 0.075f + (p.z - 0.075f) * 0.8f;
            if (p.z < -0.06f && p.y < 0.02f) p.z -= 0.012f * Mathf.Clamp01((-0.06f - p.z) / 0.06f) * Mathf.Clamp01((0.02f - p.y) / 0.05f);
            return p;
        });

        private static Mesh SkullMaxilla => BeastKit.Blob("maxilla2", new Vector3(0.052f, 0.038f, 0.044f), 12, 8, p =>
        {
            if (p.z > 0.015f) p.z = 0.015f + (p.z - 0.015f) * 0.62f;
            if (p.y < -0.016f) p.y = -0.016f + (p.y + 0.016f) * 0.55f;
            p.x *= 1f - 0.22f * Mathf.Clamp01(p.z / 0.044f) * Mathf.Clamp01(-p.y / 0.038f);
            return p;
        });

        private static Mesh SocketMesh => BeastKit.Egg(new Vector3(0.029f, 0.025f, 0.02f), 8, 6);

        private static Mesh NoseHole => BeastKit.Blob("nasalHole", new Vector3(0.0125f, 0.019f, 0.008f), 8, 6, p =>
        {
            p.x *= Mathf.Lerp(1f, 0.4f, Mathf.Clamp01((p.y + 0.004f) / 0.019f));
            return p;
        });

        private static Mesh OrbitRim(float s)
        {
            var pts = BeastKit.Ellipse(new Vector3(s * 0.044f, 0.128f, 0.113f), new Vector3(0.031f, 0f, 0f), new Vector3(0f, 0.027f, 0f), 12);
            for (int i = 0; i < pts.Length; i++)
            {
                float outer = Mathf.Max(0f, (pts[i].x - s * 0.044f) * s) / 0.031f;
                float top = Mathf.Max(0f, pts[i].y - 0.128f) / 0.027f;
                pts[i].z += -0.014f * outer + 0.004f * top;
            }
            return BeastKit.Sweep("orbit" + s, pts, BeastKit.Fill(12, 0.0055f), BeastKit.Fill(12, 0.0062f), 5, Vector3.forward, false, true);
        }

        private static Mesh BrowRidge
        {
            get
            {
                var half = new[] { new Vector3(-0.086f, 0.149f, 0.08f), new Vector3(-0.07f, 0.158f, 0.104f), new Vector3(-0.046f, 0.163f, 0.119f), new Vector3(-0.021f, 0.158f, 0.122f) };
                var pts = new Vector3[9];
                for (int i = 0; i < 4; i++)
                {
                    pts[i] = half[i];
                    pts[8 - i] = new Vector3(-half[i].x, half[i].y, half[i].z);
                }
                pts[4] = new Vector3(0f, 0.155f, 0.123f);
                var w = new[] { 0.007f, 0.009f, 0.0105f, 0.0095f, 0.009f, 0.0095f, 0.0105f, 0.009f, 0.007f };
                var h = new[] { 0.006f, 0.0075f, 0.0085f, 0.0075f, 0.0068f, 0.0075f, 0.0085f, 0.0075f, 0.006f };
                return BeastKit.Sweep("brow2", pts, w, h, 6, Vector3.up);
            }
        }

        private static Mesh Arch(float s) => BeastKit.Sweep("zygo" + s, new[] { new Vector3(s * 0.078f, 0.099f, 0.062f), new Vector3(s * 0.091f, 0.095f, 0.034f), new Vector3(s * 0.086f, 0.093f, -0.012f) },
            new[] { 0.0075f, 0.0065f, 0.007f }, new[] { 0.0075f, 0.0065f, 0.007f }, 5, Vector3.up);

        private static Mesh ToothMesh(int k, bool lower)
        {
            int d = Mathf.Min(k, 9 - k);
            float w = d <= 1 ? 0.0054f : d == 2 ? 0.0042f : 0.0046f;
            float h = (d == 2 ? 0.0098f : d <= 1 ? 0.0072f : 0.0085f) * (lower ? 0.9f : 1f);
            return BeastKit.Egg(new Vector3(w, h, 0.0038f), 4, 3);
        }

        private static void BuildSkull(Transform head)
        {
            BonePart(head, "Cranium", SkullCranium, new Vector3(0f, 0.163f, -0.01f));
            BonePart(head, "Face", SkullMaxilla, new Vector3(0f, 0.068f, 0.074f));
            BonePart(head, "Brow", BrowRidge, Vector3.zero);
            foreach (float s in BothSides)
            {
                Tinted(head, "Cheek", BeastKit.Egg(new Vector3(0.025f, 0.02f, 0.028f), 7, 5), Mat.Bone, BoneShade, new Vector3(s * 0.065f, 0.1f, 0.07f), new Vector3(0f, s * 28f, 0f));
                Tinted(head, "Arch", Arch(s), Mat.Bone, BoneShade, Vector3.zero);
                BonePart(head, "Orbit", OrbitRim(s), Vector3.zero);
                Tinted(head, s < 0 ? "SocketL" : "SocketR", SocketMesh, Mat.Dark, SocketBlack, new Vector3(s * 0.044f, 0.127f, 0.098f));
            }
            Tinted(head, "Nose", NoseHole, Mat.Dark, SocketBlack, new Vector3(0f, 0.087f, 0.105f));
            BonePart(head, "NasalBone", BeastKit.Rod(new Vector3(0f, 0.113f, 0.119f), new Vector3(0f, 0.1f, 0.117f), 0.0055f, 0.0042f, 5), Vector3.zero);
            for (int k = 0; k < 10; k++)
            {
                float x = (k - 4.5f) * 0.0088f;
                Tinted(head, "ToothU" + k, ToothMesh(k, false), Mat.Bone, BoneTooth, new Vector3(x, 0.032f, 0.106f - 10f * x * x), new Vector3(0f, Mathf.Atan(20f * x) * Mathf.Rad2Deg, 0f));
            }

            var hinge = MeshKit.Pivot(head, "JawHinge", new Vector3(0f, 0.06f, 0f));
            var body = new[]
            {
                new Vector3(-0.071f, -0.049f, -0.006f), new Vector3(-0.066f, -0.055f, 0.025f), new Vector3(-0.054f, -0.058f, 0.058f), new Vector3(-0.036f, -0.06f, 0.085f), new Vector3(-0.017f, -0.061f, 0.1f),
                new Vector3(0f, -0.062f, 0.104f), new Vector3(0.017f, -0.061f, 0.1f), new Vector3(0.036f, -0.06f, 0.085f), new Vector3(0.054f, -0.058f, 0.058f), new Vector3(0.066f, -0.055f, 0.025f), new Vector3(0.071f, -0.049f, -0.006f),
            };
            BonePart(hinge, "Jaw", BeastKit.Sweep("mandible2", body, BeastKit.Fill(11, 0.0065f), new[] { 0.011f, 0.0115f, 0.012f, 0.012f, 0.0125f, 0.013f, 0.0125f, 0.012f, 0.012f, 0.0115f, 0.011f }, 6, Vector3.up), Vector3.zero);
            BonePart(hinge, "Chin", BeastKit.Egg(new Vector3(0.017f, 0.011f, 0.007f), 7, 4), new Vector3(0f, -0.064f, 0.103f));
            foreach (float s in BothSides)
            {
                BonePart(hinge, "Ramus", BeastKit.Sweep("ramus" + s, new[] { new Vector3(s * 0.073f, -0.002f, -0.014f), new Vector3(s * 0.072f, -0.027f, -0.012f), new Vector3(s * 0.071f, -0.05f, -0.006f) },
                    new[] { 0.0062f, 0.0052f, 0.0058f }, new[] { 0.0085f, 0.012f, 0.012f }, 5, Vector3.forward), Vector3.zero);
                BonePart(hinge, "Coronoid", BeastKit.Rod(new Vector3(s * 0.07f, -0.03f, -0.006f), new Vector3(s * 0.066f, -0.009f, 0.012f), 0.006f, 0.0032f, 4), Vector3.zero);
            }
            for (int k = 0; k < 10; k++)
            {
                float x = (k - 4.5f) * 0.0084f;
                Tinted(hinge, "ToothL" + k, ToothMesh(k, true), Mat.Bone, BoneTooth, new Vector3(x, -0.043f, 0.1f - 10f * x * x), new Vector3(0f, Mathf.Atan(20f * x) * Mathf.Rad2Deg, 0f));
            }
            hinge.gameObject.AddComponent<JawChatter>();
        }

        private static Mesh VertebraMesh(float s, bool wings)
        {
            var bodyMesh = BeastKit.Egg(new Vector3(0.024f, 0.012f, 0.019f) * s, 7, 3);
            var spine = BeastKit.Sweep("spinous" + BeastKit.K(s), new[] { new Vector3(0f, 0.002f, -0.016f) * s, new Vector3(0f, -0.008f, -0.034f) * s, new Vector3(0f, -0.019f, -0.048f) * s },
                new[] { 0.0062f * s, 0.0048f * s, 0.0022f * s }, new[] { 0.0062f * s, 0.0048f * s, 0.0022f * s }, 4, Vector3.right);
            if (!wings) return BeastKit.Combine("vertebra" + BeastKit.K(s), (bodyMesh, Matrix4x4.identity), (spine, Matrix4x4.identity));
            var trans = BeastKit.Sweep("transverse" + BeastKit.K(s), new[] { new Vector3(-0.035f, 0.002f, -0.017f) * s, new Vector3(0f, 0.004f, -0.012f) * s, new Vector3(0.035f, 0.002f, -0.017f) * s },
                new[] { 0.0045f * s, 0.006f * s, 0.0045f * s }, new[] { 0.0045f * s, 0.006f * s, 0.0045f * s }, 4, Vector3.forward);
            return BeastKit.Combine("lumbar" + BeastKit.K(s), (bodyMesh, Matrix4x4.identity), (spine, Matrix4x4.identity), (trans, Matrix4x4.identity));
        }

        private static void BuildSpine(Transform torso, Transform head)
        {
            float[] ly = { 0.035f, 0.088f, 0.141f, 0.194f, 0.247f }, lz = { -0.05f, -0.045f, -0.046f, -0.052f, -0.06f };
            for (int i = 0; i < 5; i++) BonePart(torso, "Vertebra" + i, VertebraMesh(1f, true), new Vector3(0f, ly[i], lz[i]), new Vector3(-6f + i * 4f, 0f, 0f));
            float[] ty = { 0.3f, 0.355f, 0.41f, 0.465f, 0.52f }, tz = { -0.07f, -0.078f, -0.083f, -0.083f, -0.079f };
            for (int i = 0; i < 5; i++) BonePart(torso, "Vertebra" + (5 + i), VertebraMesh(0.85f, false), new Vector3(0f, ty[i], tz[i]), new Vector3(10f, 0f, 0f));
            BonePart(torso, "Vertebra10", VertebraMesh(0.86f, true), new Vector3(0f, 0.572f, -0.07f), new Vector3(4f, 0f, 0f));
            BonePart(torso, "Vertebra11", VertebraMesh(0.82f, false), new Vector3(0f, 0.618f, -0.056f));
            BonePart(head, "Neck", VertebraMesh(0.8f, false), new Vector3(0f, -0.004f, -0.042f), new Vector3(-6f, 0f, 0f));
            BonePart(head, "Neck", VertebraMesh(0.76f, false), new Vector3(0f, 0.034f, -0.034f), new Vector3(-10f, 0f, 0f));
        }

        private static void BuildRibcage(Transform torso)
        {
            float[] ys = { 0.53f, 0.485f, 0.44f, 0.395f, 0.35f, 0.305f };
            float[] wide = { 0.105f, 0.132f, 0.15f, 0.158f, 0.16f, 0.155f };
            float[] deep = { 0.088f, 0.095f, 0.1f, 0.102f, 0.101f, 0.098f };
            float[] ends = { 2.95f, 2.88f, 2.78f, 2.66f, 2.45f, 2.05f };
            float[] drops = { 0.03f, 0.055f, 0.075f, 0.09f, 0.095f, 0.09f };
            float[] joins = { 0.505f, 0.47f, 0.43f, 0.39f, 0.355f, 0f };
            for (int i = 0; i < 6; i++)
                foreach (float s in BothSides)
                {
                    bool cartilage = joins[i] > 0f;
                    int bony = 7, n = bony + (cartilage ? 2 : 0);
                    var pts = new Vector3[n];
                    var w = new float[n];
                    var h = new float[n];
                    for (int k = 0; k < bony; k++)
                    {
                        float t = k / (bony - 1f), phi = Mathf.Lerp(0.24f, ends[i], t);
                        pts[k] = new Vector3(s * Mathf.Sin(phi) * wide[i], ys[i] + 0.012f * Mathf.Sin(t * Mathf.PI * 0.7f) - drops[i] * Mathf.Pow(t, 1.5f), -0.085f + deep[i] * (1f - Mathf.Cos(phi)));
                        w[k] = 0.0042f;
                        h[k] = Mathf.Lerp(0.0068f, 0.0098f, Mathf.Sin(t * Mathf.PI * 0.9f));
                    }
                    if (cartilage)
                    {
                        var end = pts[bony - 1];
                        var join = new Vector3(s * 0.021f, joins[i], 0.113f - (joins[i] - 0.35f) * 0.09f);
                        pts[bony] = Vector3.Lerp(end, join, 0.55f) + new Vector3(0f, 0.006f, 0.008f);
                        pts[bony + 1] = join;
                        w[bony] = w[bony + 1] = 0.0045f;
                        h[bony] = 0.0072f;
                        h[bony + 1] = 0.0062f;
                    }
                    BonePart(torso, "Rib" + i, BeastKit.Sweep("rib2_" + i + "_" + s, pts, w, h, 5, Vector3.up, false), Vector3.zero);
                }
            BonePart(torso, "Sternum", BeastKit.Blob("sternum2", new Vector3(0.018f, 0.105f, 0.0085f), 6, 7, p =>
            {
                float t = (p.y + 0.105f) / 0.21f;
                p.x *= t > 0.72f ? 1f + 0.75f * (t - 0.72f) / 0.28f : t < 0.18f ? 0.55f + 0.45f * t / 0.18f : 1f;
                return p;
            }), new Vector3(0f, 0.435f, 0.112f), new Vector3(-8f, 0f, 0f));
            foreach (float s in BothSides)
                BonePart(torso, "Clavicle", BeastKit.Sweep("clavicle" + s, new[] { new Vector3(s * 0.025f, 0.545f, 0.1f), new Vector3(s * 0.08f, 0.566f, 0.092f), new Vector3(s * 0.14f, 0.58f, 0.048f), new Vector3(s * 0.19f, 0.592f, 0.004f) },
                    new[] { 0.0085f, 0.0075f, 0.0072f, 0.008f }, new[] { 0.0085f, 0.0075f, 0.0072f, 0.008f }, 5), Vector3.zero);
        }

        private static void BuildPelvis(Transform hips)
        {
            foreach (float s in BothSides)
            {
                var at = new Vector3(s * 0.1f, 0.04f, -0.014f);
                var rot = Quaternion.Euler(15f, s * 48f, 0f);
                BonePart(hips, "Pelvis", BeastKit.Blob("ilium2", new Vector3(0.084f, 0.068f, 0.011f), 9, 5, p =>
                {
                    p.z -= 0.014f * (p.x * p.x) / (0.084f * 0.084f);
                    return p;
                }), at, rot.eulerAngles);
                var crest = new Vector3[7];
                for (int i = 0; i < 7; i++)
                {
                    float a = Mathf.Lerp(165f, 15f, i / 6f) * Mathf.Deg2Rad;
                    var local = new Vector3(Mathf.Cos(a) * 0.084f, Mathf.Sin(a) * 0.068f, -0.014f * Mathf.Cos(a) * Mathf.Cos(a));
                    crest[i] = at + rot * local;
                }
                BonePart(hips, "IliacCrest", BeastKit.Sweep("crest2" + s, crest, BeastKit.Fill(7, 0.0085f), BeastKit.Fill(7, 0.0085f), 5), Vector3.zero);
                var n = new Vector3(s * 0.5f, 0f, 0.87f);
                var loop = BeastKit.Ellipse(new Vector3(s * 0.058f, -0.06f, 0.034f), new Vector3(0.87f, 0f, -0.5f * s) * 0.021f, new Vector3(0f, 0.03f, 0f), 10);
                BonePart(hips, "Pubis", BeastKit.Sweep("pubis2" + s, loop, BeastKit.Fill(10, 0.0065f), BeastKit.Fill(10, 0.0075f), 5, n, false, true), Vector3.zero);
                BonePart(hips, "Socket", ItemKit.Torus(0.026f, 0.0075f, 10, 4), new Vector3(s * 0.1f, -0.035f, 0f), new Vector3(0f, 0f, 90f));
            }
            BonePart(hips, "Sacrum", BeastKit.Blob("sacrum", new Vector3(0.042f, 0.058f, 0.016f), 8, 6, p =>
            {
                p.x *= Mathf.Lerp(0.35f, 1f, (p.y + 0.058f) / 0.116f);
                p.z -= 0.01f * (p.x * p.x) / (0.042f * 0.042f);
                return p;
            }), new Vector3(0f, 0.004f, -0.07f), new Vector3(30f, 0f, 0f));
            BonePart(hips, "Symphysis", BeastKit.Egg(new Vector3(0.012f, 0.02f, 0.01f), 6, 4), new Vector3(0f, -0.052f, 0.05f));
        }

        private static Transform BuildBoneArm(Transform torso, string name, float side)
        {
            var shoulder = MeshKit.Pivot(torso, name, new Vector3(0.21f * side, 0.58f, 0f));
            BonePart(shoulder, "Joint", BeastKit.Ball(0.034f, 7, 5), Vector3.zero);
            BonePart(shoulder, "Scapula", BeastKit.Blob("scapula", new Vector3(0.044f, 0.066f, 0.006f), 7, 5, p =>
            {
                p.x *= 0.4f + 0.6f * Mathf.Clamp01((p.y + 0.066f) / 0.11f);
                return p;
            }), new Vector3(-0.058f * side, -0.07f, -0.082f), new Vector3(0f, side * -22f, side * 6f));
            BonePart(shoulder, "ScapulaSpine", BeastKit.Sweep("scapSpine" + side, new[] { new Vector3(-0.1f * side, -0.04f, -0.088f), new Vector3(-0.05f * side, -0.026f, -0.09f), new Vector3(-0.008f * side, 0.012f, -0.05f) },
                new[] { 0.004f, 0.0065f, 0.008f }, new[] { 0.004f, 0.0065f, 0.008f }, 4), Vector3.zero);
            BonePart(shoulder, "Humerus", BoneShaft(new Vector3(0f, -0.02f, 0f), new Vector3(0f, -0.31f, -0.004f), 0.044f), Vector3.zero);
            BonePart(shoulder, "Elbow", BeastKit.Egg(new Vector3(0.027f, 0.014f, 0.017f), 7, 4), new Vector3(0f, -0.318f, 0f));
            BonePart(shoulder, "Olecranon", BeastKit.Egg(new Vector3(0.013f, 0.02f, 0.013f), 6, 4), new Vector3(0f, -0.332f, -0.018f));
            BonePart(shoulder, "Radius", BoneShaft(new Vector3(0f, -0.33f, 0.009f), new Vector3(0.002f * side, -0.588f, 0.011f), 0.027f), Vector3.zero);
            BonePart(shoulder, "Ulna", BoneShaft(new Vector3(0f, -0.336f, -0.012f), new Vector3(0f, -0.59f, -0.006f), 0.024f), Vector3.zero);
            BuildBoneHand(shoulder, side);
            return shoulder;
        }

        private static void BuildBoneHand(Transform arm, float s)
        {
            BonePart(arm, "Hand", BeastKit.Egg(new Vector3(0.019f, 0.012f, 0.02f), 6, 4), new Vector3(0f, -0.598f, 0.003f));
            float[] zs = { 0.016f, 0.0055f, -0.005f, -0.0155f }, ls = { 1f, 1.08f, 1f, 0.8f };
            for (int f = 0; f < 4; f++)
            {
                var k = new Vector3(s * 0.007f, -0.638f, zs[f] * 1.12f);
                BonePart(arm, "Metacarpal", BeastKit.Rod(new Vector3(s * 0.004f, -0.604f, zs[f]), k, 0.0045f, 0.0038f, 4), Vector3.zero);
                var p1 = k + Curl(s, 18f) * 0.024f * ls[f];
                var p2 = p1 + Curl(s, 45f) * 0.016f * ls[f];
                var p3 = p2 + Curl(s, 75f) * 0.012f * ls[f];
                BonePart(arm, "Finger" + f, BeastKit.Sweep("finger" + f + "_" + s, new[] { k, p1, p2, p3 }, new[] { 0.0046f, 0.0039f, 0.0033f, 0.0023f }, new[] { 0.0046f, 0.0039f, 0.0033f, 0.0023f }, 4), Vector3.zero);
            }
            var t0 = new Vector3(-s * 0.004f, -0.603f, 0.016f);
            var t1 = t0 + new Vector3(-s * 0.006f, -0.014f, 0.012f);
            var t2 = t1 + new Vector3(-s * 0.008f, -0.012f, 0.008f);
            var t3 = t2 + new Vector3(-s * 0.007f, -0.009f, 0.002f);
            BonePart(arm, "Thumb", BeastKit.Sweep("thumb" + s, new[] { t0, t1, t2, t3 }, new[] { 0.0048f, 0.0042f, 0.0035f, 0.0024f }, new[] { 0.0048f, 0.0042f, 0.0035f, 0.0024f }, 4), Vector3.zero);
        }

        private static Vector3 Curl(float s, float deg)
        {
            float a = deg * Mathf.Deg2Rad;
            return new Vector3(-s * Mathf.Sin(a), -Mathf.Cos(a), 0f);
        }

        private static void BuildBoneLegs(HumanoidRig rig)
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var hip = MeshKit.Pivot(rig.Hips, i == 0 ? "LegL" : "LegR", new Vector3(0.1f * s, -0.04f, 0f));
                BonePart(hip, "FemurHead", BeastKit.Ball(0.026f, 7, 5), Vector3.zero);
                BonePart(hip, "FemurNeck", BeastKit.Rod(Vector3.zero, new Vector3(s * 0.03f, -0.03f, 0f), 0.014f, 0.017f, 5, false), Vector3.zero);
                BonePart(hip, "Trochanter", BeastKit.Egg(new Vector3(0.015f, 0.02f, 0.017f), 6, 4), new Vector3(s * 0.034f, -0.028f, -0.004f));
                BonePart(hip, "Femur", BoneShaft(new Vector3(s * 0.026f, -0.04f, 0f), new Vector3(0f, -0.425f, 0.01f), 0.05f), Vector3.zero);
                BonePart(hip, "Condyles", BeastKit.Egg(new Vector3(0.029f, 0.021f, 0.025f), 7, 5), new Vector3(0f, -0.432f, 0.008f));
                BonePart(hip, "Knee", BeastKit.Egg(new Vector3(0.016f, 0.02f, 0.008f), 6, 4), new Vector3(0f, -0.43f, 0.038f));
                BonePart(hip, "Plateau", BeastKit.Egg(new Vector3(0.029f, 0.013f, 0.025f), 7, 4), new Vector3(s * 0.002f, -0.456f, 0.006f));
                BonePart(hip, "Tibia", BoneShaft(new Vector3(s * 0.002f, -0.46f, 0.008f), new Vector3(0f, -0.832f, 0.002f), 0.044f), Vector3.zero);
                BonePart(hip, "Fibula", BoneShaft(new Vector3(s * 0.024f, -0.468f, -0.008f), new Vector3(s * 0.022f, -0.842f, -0.004f), 0.02f, 4), Vector3.zero);
                BonePart(hip, "Ankle", BeastKit.Egg(new Vector3(0.019f, 0.015f, 0.024f), 6, 4), new Vector3(0f, -0.86f, 0.005f));
                BonePart(hip, "Heel", BeastKit.Egg(new Vector3(0.017f, 0.019f, 0.03f), 6, 4), new Vector3(0f, -0.895f, -0.022f));
                BonePart(hip, "Foot", BeastKit.Egg(new Vector3(0.027f, 0.013f, 0.022f), 6, 4), new Vector3(0f, -0.881f, 0.036f));
                float[] xs = { -0.02f, -0.009f, 0f, 0.009f, 0.017f }, reach = { 1.15f, 1f, 0.92f, 0.84f, 0.74f };
                for (int t = 0; t < 5; t++)
                {
                    float x = xs[t] * s, r = t == 0 ? 0.0066f : 0.005f;
                    var a = new Vector3(x, -0.885f, 0.05f);
                    var b = new Vector3(x * 1.28f, -0.905f, 0.108f);
                    BonePart(hip, "Metatarsal", BeastKit.Rod(a, b, r, r * 0.8f, 4), Vector3.zero);
                    var c = b + new Vector3(x * 0.04f, -0.005f, 0.019f * reach[t]);
                    var d = c + new Vector3(x * 0.02f, -0.004f, 0.016f * reach[t]);
                    BonePart(hip, "Toe" + t, BeastKit.Sweep("toe" + t + "_" + s, new[] { b, c, d }, new[] { r * 0.85f, r * 0.7f, r * 0.55f }, new[] { r * 0.85f, r * 0.7f, r * 0.55f }, 4), Vector3.zero);
                }
                if (i == 0) rig.LegL = hip; else rig.LegR = hip;
            }
        }
    }
}
