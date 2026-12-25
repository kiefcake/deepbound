using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        public static readonly Color DevilHide = new Color(0.46f, 0.1f, 0.07f), DevilChar = new Color(0.13f, 0.07f, 0.06f), DevilHorn = new Color(0.16f, 0.12f, 0.1f), DevilEmber = new Color(1f, 0.42f, 0.1f);

        public struct DevilLook
        {
            public float Horns;
            public bool Wings, Tail, Seams;
            public Color Eyes, Hide;
        }

        public static void Bedevil(HumanoidRig rig, DevilLook look)
        {
            if (rig == null) return;
            var hide = look.Hide.a > 0f ? look.Hide : DevilHide;
            int i = 0;
            foreach (var r in rig.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterial != null && !ArtLibrary.Is(r.sharedMaterial, Mat.Glow))
                    ArtLibrary.Tint(r, Color.Lerp(hide, DevilChar, (i++ % 3) * 0.3f));
            if (look.Horns > 0f && rig.Head != null) DevilHorns(rig.Head, look.Horns);
            if (look.Tail && rig.Hips != null) DevilTail(rig.Hips);
            if (look.Wings && rig.Torso != null) DevilWings(rig.Torso);
            if (look.Seams && rig.Torso != null) DevilSeams(rig.Torso);
            rig.GlowColor = look.Eyes.a > 0f ? look.Eyes : DevilEmber;
            rig.RefreshGlow();
        }

        private static void DevilHorns(Transform head, float size)
        {
            float curl = 50f + 70f * size, length = 0.24f + 0.2f * size;
            foreach (float sx in BothSides)
            {
                var at = MeshKit.Pivot(head, "DevilHorn", new Vector3(sx * 0.075f * Mathf.Min(size, 1.2f), 0.215f, 0.035f), new Vector3(-8f, sx * 18f, -sx * (38f + 8f * size)));
                BeastKit.Put(at, "Horn", BeastKit.Horn(length, 0.034f + 0.012f * size, curl, sx * (20f + 20f * size), 6, 8, 16), Mat.Bone, DevilHorn, Vector3.zero);
                BeastKit.Put(at, "HornRoot", BeastKit.Egg(new Vector3(0.036f + 0.01f * size, 0.018f, 0.036f + 0.01f * size), 8, 5), Mat.Bone, DevilChar, new Vector3(0f, 0.004f, 0f));
            }
            if (size >= 1.1f)
                foreach (float sx in BothSides)
                    for (int k = 0; k < 2; k++)
                        BeastKit.Put(head, "DevilSpur", BeastKit.Horn(0.05f - k * 0.015f, 0.011f, 30f, 0f, 0, 5, 4), Mat.Bone, DevilHorn,
                            new Vector3(sx * (0.095f - k * 0.01f), 0.1f - k * 0.04f, 0.05f - k * 0.02f), new Vector3(-70f, 0f, -sx * 80f));
        }

        private static void DevilTail(Transform hips)
        {
            var root = MeshKit.Pivot(hips, "DevilTail", new Vector3(0f, 0.02f, -0.13f));
            root.gameObject.AddComponent<DevilSway>().Degrees = 18f;
            var path = BeastKit.Curve(14, Vector3.zero, new Vector3(0f, -0.2f, -0.22f), new Vector3(0.02f, -0.62f, -0.36f), new Vector3(0.1f, -0.66f, -0.78f), new Vector3(0.14f, -0.42f, -0.92f));
            var r = BeastKit.Taper(14, 0.048f, 0.011f, 0.9f);
            BeastKit.Put(root, "Tail", BeastKit.Sweep("devilTail", path, r, r, 8), Mat.Leather, DevilChar, Vector3.zero);
            for (int k = 1; k < 9; k++)
            {
                var dir = (path[k + 1] - path[k - 1]).normalized;
                BeastKit.Put(root, "TailRidge", BeastKit.Horn(0.035f - k * 0.002f, r[k] * 0.45f, -20f, 0f, 0, 4, 3), Mat.Bone, DevilHorn, path[k] + Vector3.Cross(Vector3.right, dir).normalized * r[k] * 0.8f,
                    Quaternion.LookRotation(dir, Vector3.Cross(Vector3.right, dir)).eulerAngles);
            }
            var end = path[13];
            var endDir = (path[13] - path[12]).normalized;
            BeastKit.Put(root, "Spade", BeastKit.Extrude("devilSpade", new[]
            {
                new Vector2(0f, -0.01f), new Vector2(0.035f, 0.01f), new Vector2(0.07f, -0.015f), new Vector2(0.06f, 0.05f), new Vector2(0.03f, 0.11f), new Vector2(0f, 0.17f),
                new Vector2(-0.03f, 0.11f), new Vector2(-0.06f, 0.05f), new Vector2(-0.07f, -0.015f), new Vector2(-0.035f, 0.01f),
            }, 0.012f, 0.004f), Mat.Bone, DevilHorn, end, Quaternion.FromToRotation(Vector3.up, endDir).eulerAngles);
        }

        private static void DevilWings(Transform torso)
        {
            var membraneTint = new Color(0.3f, 0.06f, 0.05f);
            foreach (float s in BothSides)
            {
                var wing = MeshKit.Pivot(torso, s < 0 ? "DevilWingL" : "DevilWingR", new Vector3(s * 0.12f, 0.45f, -0.14f), new Vector3(0f, s * 30f, s * -20f));
                var flap = wing.gameObject.AddComponent<DevilSway>();
                flap.Axis = Vector3.forward; flap.Degrees = 22f * s; flap.Speed = 7f;
                var shoulder = Vector3.zero;
                var elbow = new Vector3(s * 0.26f, 0.17f, -0.03f);
                var wrist = new Vector3(s * 0.52f, 0.3f, -0.06f);
                var tips = new[] { new Vector3(s * 0.98f, 0.16f, -0.09f), new Vector3(s * 0.86f, -0.24f, -0.08f), new Vector3(s * 0.58f, -0.46f, -0.06f) };
                var body = new Vector3(s * 0.06f, -0.36f, -0.02f);
                BeastKit.Put(wing, "Spar", BeastKit.Sweep("devilArm" + s, BeastKit.Curve(6, shoulder, elbow + new Vector3(0f, 0.03f, 0f), wrist), BeastKit.Taper(6, 0.026f, 0.016f), BeastKit.Taper(6, 0.026f, 0.016f), 6), Mat.Bone, DevilHorn, Vector3.zero);
                BeastKit.Put(wing, "Spar", BeastKit.Egg(new Vector3(0.026f, 0.022f, 0.022f), 7, 5), Mat.Bone, DevilHorn, wrist);
                BeastKit.Put(wing, "Thumb", BeastKit.Claw(0.08f, 0.012f, 60f, 0.7f, 5, 5), Mat.Bone, DevilHorn, wrist, new Vector3(0f, 0f, -s * 20f));
                for (int k = 0; k < 3; k++)
                {
                    var mid = Vector3.Lerp(wrist, tips[k], 0.5f) + new Vector3(0f, 0.04f - k * 0.01f, -0.015f);
                    BeastKit.Put(wing, "Finger", BeastKit.Sweep("devilFinger" + k + s, BeastKit.Curve(6, wrist, mid, tips[k]), BeastKit.Taper(6, 0.015f, 0.005f), BeastKit.Taper(6, 0.015f, 0.005f), 5), Mat.Bone, DevilHorn, Vector3.zero);
                }
                Vector3 Inner(float u) => u < 0.18f ? Vector3.Lerp(shoulder, elbow, u / 0.18f) : u < 0.36f ? Vector3.Lerp(elbow, wrist, (u - 0.18f) / 0.18f) : wrist;
                Vector3 Outer(float u)
                {
                    var pts = new[] { body, tips[2], tips[1], tips[0] };
                    float f = Mathf.Clamp(u, 0f, 0.9999f) * 3f;
                    int i = Mathf.FloorToInt(f);
                    float frac = f - i;
                    var p = Vector3.Lerp(pts[i], pts[i + 1], frac);
                    return Vector3.Lerp(p, wrist, 0.22f * Mathf.Sin(frac * Mathf.PI));
                }
                BeastKit.Put(wing, "Membrane", BeastKit.Patch("devilMembrane" + s, 24, 6, (u, v) =>
                {
                    var p = Vector3.Lerp(Inner(u), Outer(u), v);
                    p.z -= 0.035f * Mathf.Sin(v * Mathf.PI) * Mathf.Sin(u * Mathf.PI);
                    return p;
                }, 0.004f, new Vector3(0f, 0f, 0.3f)), Mat.Leather, membraneTint, Vector3.zero);
            }
        }

        private static void DevilSeams(Transform torso)
        {
            var rng = new System.Random(torso.GetInstanceID());
            for (int k = 0; k < 4; k++)
            {
                float x = ((float)rng.NextDouble() - 0.5f) * 0.24f, y = 0.18f + (float)rng.NextDouble() * 0.3f;
                var pts = new Vector3[5];
                for (int i = 0; i < 5; i++)
                {
                    float px = x + (i - 2) * 0.012f + ((float)rng.NextDouble() - 0.5f) * 0.03f, py = y + (i - 2) * 0.04f;
                    pts[i] = new Vector3(px, py, 0.155f - 1.2f * px * px);
                }
                BeastKit.Lit(torso, "Seam", BeastKit.Sweep("devilSeam" + k + BeastKit.K(x, y), pts, BeastKit.Taper(5, 0.006f, 0.003f), BeastKit.Taper(5, 0.006f, 0.003f), 4), DevilEmber * 1.4f, Vector3.zero);
            }
        }
    }
}
