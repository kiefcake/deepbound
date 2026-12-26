using System.Linq;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private struct FleshLook
        {
            public Color Skin;
            public float Girth;
            public float Belly;
            public float Limb;
            public float Reach;
            public bool Claws;
            public float Elbow;
            public float Knee;
            public float Thrust;
        }

        private static void StripBones(HumanoidRig rig)
        {
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(r.gameObject);
        }

        private static Mesh Muscle(string key, Vector3 a, Vector3 b, float[] r, float flat, float forward)
        {
            int n = r.Length;
            var pts = new Vector3[n];
            var rx = new float[n];
            var rz = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                pts[i] = Vector3.Lerp(a, b, t) + Vector3.forward * forward * Mathf.Sin(t * Mathf.PI) * r[i];
                rx[i] = r[i];
                rz[i] = r[i] * flat;
            }
            return BeastKit.Sweep("mu" + key, pts, rx, rz, 9, Vector3.forward);
        }

        private static Mesh FleshTorso(float g, float belly) => BeastKit.Blob("fleshTorso" + BeastKit.K(g, belly), new Vector3(0.19f * g, 0.27f, 0.125f * g), 16, 12, p =>
        {
            float y = p.y / 0.27f;
            float waist = Mathf.Lerp(0.68f, 1f, Mathf.SmoothStep(0f, 1f, (y + 1f) * 0.7f));
            float shoulders = 1f + 0.12f * Mathf.Clamp01((y - 0.35f) * 2.5f);
            p.x *= waist * shoulders;
            if (p.z > 0f)
            {
                float pec = Mathf.Exp(-Mathf.Pow((y - 0.42f) / 0.22f, 2f)) * Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x) - 0.075f * g) / (0.07f * g), 2f));
                float gut = belly * Mathf.Exp(-Mathf.Pow((y + 0.35f) / 0.45f, 2f));
                p.z *= 1f + 0.22f * pec + 0.55f * gut;
                p.z -= 0.012f * Mathf.Exp(-Mathf.Pow(p.x / 0.012f, 2f)) * Mathf.Clamp01(y + 0.6f);
            }
            else
            {
                p.z *= 0.92f;
                p.z += 0.02f * Mathf.Exp(-Mathf.Pow(p.x / 0.018f, 2f));
                p.z -= 0.025f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x) - 0.09f * g) / (0.05f * g), 2f)) * Mathf.Clamp01(y + 0.2f);
            }
            if (y > 0.75f) p.y -= (y - 0.75f) * 0.06f;
            return p;
        });

        private static void FleshBody(HumanoidRig rig, FleshLook look)
        {
            StripBones(rig);
            var skin = look.Skin;
            var shade = skin * 0.82f;
            var nail = new Color(0.2f, 0.19f, 0.16f);
            float g = look.Girth, l = look.Limb;
            float reach = look.Reach > 0f ? look.Reach : 1f;

            Tinted(rig.Hips, "Pelvis", BeastKit.Blob("fleshPelvis" + BeastKit.K(g), new Vector3(0.165f * g, 0.11f, 0.12f * g), 12, 8, p =>
            {
                if (p.z < 0f) p.z *= 1.12f;
                if (p.y < 0f) p.x *= 1f - 0.25f * (-p.y / 0.11f);
                return p;
            }), Mat.Bone, shade, new Vector3(0f, 0.01f, -0.005f));
            Tinted(rig.Torso, "Chest", FleshTorso(g, look.Belly), Mat.Bone, skin, new Vector3(0f, 0.33f, 0f));
            Tinted(rig.Torso, "Waist", BeastKit.Sweep("fleshWaist" + BeastKit.K(g), new[] { new Vector3(0f, 0.01f, 0f), new Vector3(0f, 0.1f, 0.004f), new Vector3(0f, 0.19f, 0f) },
                new[] { 0.145f * g, 0.13f * g, 0.14f * g }, new[] { 0.105f * g, 0.095f * g, 0.1f * g }, 12, null, false), Mat.Bone, shade, Vector3.zero);
            if (look.Belly > 0.01f)
                Tinted(rig.Torso, "Belly", BeastKit.Egg(new Vector3(0.17f * g * (1f + 0.2f * look.Belly), 0.15f * g * (1f + 0.25f * look.Belly), 0.13f * g * (1f + 0.45f * look.Belly)), 12, 9), Mat.Bone, skin,
                    new Vector3(0f, 0.18f, 0.05f + 0.03f * look.Belly));
            if (look.Thrust > 0f) rig.Head.localPosition += new Vector3(0f, -0.45f * look.Thrust, look.Thrust);
            var nape = rig.Head.localPosition + new Vector3(0f, 0.04f, 0.015f);
            Tinted(rig.Torso, "Neck", Muscle("neck" + BeastKit.K(g, look.Thrust), new Vector3(0f, 0.53f, -0.01f), nape, new[] { 0.07f * g, 0.055f * g, 0.048f * g, 0.046f * g }, 0.9f, 0f),
                Mat.Bone, shade, Vector3.zero);
            foreach (float side in BothSides)
            {
                Tinted(rig.Torso, "Shoulder", Muscle("trap" + side + BeastKit.K(g), new Vector3(side * 0.03f, 0.64f, -0.03f), new Vector3(side * 0.19f * Mathf.Max(1f, g * 0.9f), 0.585f, -0.01f),
                    new[] { 0.03f, 0.045f * g, 0.05f * g, 0.04f * g }, 0.75f, 0f), Mat.Bone, skin, Vector3.zero);
                Tinted(rig.Torso, "Shoulder", BeastKit.Egg(new Vector3(0.026f, 0.012f, 0.012f), 6, 4), Mat.Bone, shade, new Vector3(side * 0.085f * g, 0.6f, 0.1f * g), new Vector3(0f, 0f, side * 12f));
            }

            foreach (var (arm, side) in new[] { (rig.ArmL, -1f), (rig.ArmR, 1f) })
            {
                Tinted(arm, "Deltoid", BeastKit.Egg(new Vector3(0.062f * l, 0.075f * l, 0.062f * l), 9, 7), Mat.Bone, skin, new Vector3(side * 0.012f, -0.03f, 0f));
                Tinted(arm, "UpperArm", Muscle("upperArm" + BeastKit.K(l, reach), new Vector3(0f, -0.04f, 0f), new Vector3(0f, -0.31f * reach, -0.01f),
                    new[] { 0.05f * l, 0.056f * l, 0.054f * l, 0.046f * l, 0.04f * l }, 0.88f, 0.35f), Mat.Bone, skin, Vector3.zero);
                Tinted(arm, "Elbow", BeastKit.Egg(new Vector3(0.038f * l, 0.04f * l, 0.04f * l), 7, 5), Mat.Bone, shade, new Vector3(0f, -0.325f * reach, -0.018f));
                var elbowAt = look.Elbow > 0f ? new Vector3(0f, -0.325f * reach, -0.01f) : Vector3.zero;
                var fore = look.Elbow > 0f ? MeshKit.Pivot(arm, "Forearm", elbowAt, new Vector3(-look.Elbow, 0f, 0f)) : arm;
                var grip = fore != arm ? arm.Find("Grip") : null;
                if (grip != null)
                {
                    grip.SetParent(fore, false);
                    grip.localPosition -= elbowAt;
                }
                Tinted(fore, "Forearm", Muscle("forearm" + BeastKit.K(l, reach, look.Elbow), new Vector3(0f, -0.33f * reach, -0.005f) - elbowAt, new Vector3(0f, -0.6f * reach, 0.005f) - elbowAt,
                    new[] { 0.042f * l, 0.046f * l, 0.04f * l, 0.032f * l, 0.026f * l }, 0.75f, 0.15f), Mat.Bone, shade, Vector3.zero);
                var palmAt = new Vector3(0f, -0.645f * reach, 0.004f) - elbowAt;
                string bent = look.Elbow > 0f ? "e" : "";
                Tinted(fore, "Hand", BeastKit.Blob("fleshPalm" + BeastKit.K(l), new Vector3(0.036f * l, 0.046f, 0.017f * l), 8, 6, p =>
                {
                    if (p.y < 0f) p.x *= 1.1f;
                    return p;
                }), Mat.Bone, shade, palmAt);
                for (int f = 0; f < 4; f++)
                {
                    float x = (-0.024f + f * 0.016f) * l;
                    float len = (f == 1 || f == 2 ? 0.075f : 0.062f) * (look.Claws ? 1.1f : 1f);
                    var root = palmAt + new Vector3(x, -0.04f, 0.002f);
                    var knuckle = FingerCurve(root, len, 0.012f * l, side);
                    if (look.Claws)
                    {
                        Tinted(fore, "Claw" + f, BeastKit.Sweep("fleshFinger" + BeastKit.K(l, len, side) + bent, knuckle, BeastKit.Taper(knuckle.Length, 0.0085f * l, 0.006f * l), BeastKit.Taper(knuckle.Length, 0.0085f * l, 0.006f * l), 6),
                            Mat.Bone, shade, Vector3.zero);
                        Tinted(fore, "Claw" + f, BeastKit.Claw(0.05f, 0.0065f * l, -55f, 0.6f, 5, 5), Mat.Bone, nail, knuckle[knuckle.Length - 1],
                            Quaternion.FromToRotation(Vector3.up, (knuckle[knuckle.Length - 1] - knuckle[knuckle.Length - 2]).normalized).eulerAngles);
                    }
                    else
                        Tinted(fore, "Finger" + f, BeastKit.Sweep("fleshFinger" + BeastKit.K(l, len, side) + bent, knuckle, BeastKit.Taper(knuckle.Length, 0.0085f * l, 0.0065f * l), BeastKit.Taper(knuckle.Length, 0.0085f * l, 0.0065f * l), 6),
                            Mat.Bone, shade, Vector3.zero);
                }
                var thumb = BeastKit.Curve(5, palmAt + new Vector3(side * -0.028f * l, -0.005f, 0.012f), palmAt + new Vector3(side * -0.04f * l, -0.035f, 0.03f), palmAt + new Vector3(side * -0.028f * l, -0.06f, 0.04f));
                Tinted(fore, "Thumb", BeastKit.Sweep("fleshThumb" + BeastKit.K(l, side) + bent, thumb, BeastKit.Taper(5, 0.011f * l, 0.0075f * l), BeastKit.Taper(5, 0.011f * l, 0.0075f * l), 6), Mat.Bone, shade, Vector3.zero);
                if (fore != arm) Flatten(fore, ElbowBend);
            }

            var hipFold = Quaternion.Euler(-look.Knee, 0f, 0f);
            var kneeFold = Quaternion.Euler(look.Knee, 0f, 0f);
            var kneeAt = new Vector3(0f, -0.45f, 0f);
            Vector3 Leg(Vector3 q) => q.y > kneeAt.y ? hipFold * q : hipFold * kneeAt + kneeFold * (q - kneeAt);
            if (look.Knee > 0f) rig.Hips.localPosition += Vector3.up * (-0.905f - Leg(new Vector3(0f, -0.905f, 0f)).y);
            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                Tinted(leg, "Thigh", Muscle("thigh" + BeastKit.K(l, g, look.Knee), Leg(new Vector3(0f, -0.01f, 0.005f)), Leg(new Vector3(0f, -0.44f, 0.012f)),
                    new[] { 0.078f * Mathf.Max(l, g * 0.8f), 0.074f * l, 0.066f * l, 0.056f * l, 0.046f * l }, 0.9f, 0.3f), Mat.Bone, skin, Vector3.zero);
                Tinted(leg, "Knee", BeastKit.Egg(new Vector3(0.036f * l, 0.04f, 0.03f * l), 7, 5), Mat.Bone, skin, Leg(new Vector3(0f, -0.449f, 0.035f)), new Vector3(-look.Knee * 0.5f, 0f, 0f));
                Tinted(leg, "Shin", Muscle("shin" + BeastKit.K(l, look.Knee), Leg(new Vector3(0f, -0.47f, 0.005f)), Leg(new Vector3(0f, -0.86f, 0f)),
                    new[] { 0.046f * l, 0.05f * l, 0.042f * l, 0.032f * l, 0.026f * l }, 0.95f, -0.45f), Mat.Bone, shade, Vector3.zero);
                Tinted(leg, "Foot", BeastKit.Blob("fleshFoot" + BeastKit.K(l), new Vector3(0.042f * l, 0.03f, 0.1f), 9, 6, p =>
                {
                    if (p.y < 0f) p.y *= 0.4f;
                    if (p.z > 0f) { p.y *= 1f - 0.5f * p.z / 0.1f; p.x *= 1f + 0.25f * p.z / 0.1f; }
                    return p;
                }), Mat.Bone, shade, Leg(new Vector3(0f, -0.895f, 0f)) + new Vector3(0f, 0f, 0.05f));
                if (look.Claws)
                    for (int t = 0; t < 3; t++)
                        Tinted(leg, "Foot", BeastKit.Claw(0.045f, 0.007f, 50f, 0.6f, 5, 4), Mat.Bone, nail, Leg(new Vector3(0f, -0.905f, 0f)) + new Vector3((t - 1) * 0.024f * l, 0f, 0.14f), new Vector3(80f, (t - 1) * 12f, 0f));
            }
        }

        internal static void StripFleshLimbs(HumanoidRig rig)
        {
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                var bend = arm.Find(ElbowBend);
                var grip = bend != null ? arm.Find("Grip") : null;
                if (grip != null)
                {
                    var undo = Quaternion.Inverse(bend.localRotation);
                    grip.localPosition = bend.localPosition + undo * (grip.localPosition - bend.localPosition);
                    grip.localRotation = undo * grip.localRotation;
                }
                Strip(arm, ElbowBend, "Deltoid", "UpperArm", "Elbow", "Forearm", "Hand", "Thumb", "Claw0", "Claw1", "Claw2", "Claw3", "Finger0", "Finger1", "Finger2", "Finger3");
            }
            foreach (var leg in new[] { rig.LegL, rig.LegR })
                Strip(leg, "Thigh", "Knee", "Shin", "Foot");
            var hips = rig.Hips.localPosition;
            rig.Hips.localPosition = new Vector3(hips.x, HipHeight, hips.z);
        }

        private static void Strip(Transform root, params string[] names)
        {
            foreach (Transform child in root.Cast<Transform>().ToArray())
                if (System.Array.IndexOf(names, child.name) >= 0) Object.DestroyImmediate(child.gameObject);
        }

        private static Vector3[] FingerCurve(Vector3 root, float len, float bend, float side)
        {
            return BeastKit.Curve(5, root, root + new Vector3(0f, -len * 0.55f, bend * 0.4f), root + new Vector3(-side * 0.002f, -len * 0.85f, bend * 1.6f), root + new Vector3(-side * 0.003f, -len, bend * 3f));
        }
    }
}
