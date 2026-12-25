using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private struct Cloth
        {
            public Vector2[] Profile;
            public float Centre, Arc, FoldDepth, Tear, DepthZ, Widen;
            public int Folds, Seed;
        }

        private static Vector3 ClothPoint(in Cloth c, float u, float v)
        {
            float th = (c.Centre + (u - 0.5f) * c.Arc) * Mathf.Deg2Rad;
            var pr = BeastKit.Sample(c.Profile, v);
            float phase = th * c.Folds * 0.5f + c.Seed * 0.37f;
            float crease = 2f * Mathf.Abs(Mathf.Sin(phase)) - 1f;
            float vary = 0.7f + 0.3f * Mathf.Sin(th * 3f + c.Seed);
            float r = pr.x + c.FoldDepth * Mathf.Lerp(0.15f, 1f, v * v) * vary * crease;
            float side = Mathf.Sin(th);
            float x = side * r * (1f + c.Widen * side * side);
            float z = Mathf.Cos(th) * r * c.DepthZ;
            float hem = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, v));
            float y = pr.y - hem * (c.Tear * BeastKit.Tatter(Mathf.Repeat(u, 1f), 18, c.Seed) + 0.35f * c.FoldDepth * (1f - Mathf.Abs(Mathf.Sin(phase))));
            return new Vector3(x, y, z);
        }

        private static Mesh ClothMesh(string key, Cloth c, int nu, int nv, float thick)
        {
            bool wrap = c.Arc >= 359.9f;
            var inside = new Vector3(0f, BeastKit.Sample(c.Profile, 0.5f).y, 0f);
            return BeastKit.Patch("cl" + key, nu, nv, (u, v) => ClothPoint(c, u, v), thick, inside, wrap);
        }

        private static Mesh HemTrim(string key, Cloth c, float v, float width, float thick, int count = 40)
        {
            bool wrap = c.Arc >= 359.9f;
            var pts = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float u = wrap ? i / (float)count : i / (count - 1f);
                var p = ClothPoint(c, u, v);
                var flat = new Vector3(p.x, 0f, p.z);
                pts[i] = p + (flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.forward) * thick;
            }
            return BeastKit.Sweep("trim" + key, pts, BeastKit.Fill(count, thick), BeastKit.Fill(count, width), 4, Vector3.up, !wrap, wrap);
        }

        private static GameObject RobeSkirt(Transform hips, string name, Color tint, float hem, float waist, int seed, float tear = 0.06f, Color? trim = null)
        {
            var c = new Cloth
            {
                Profile = new[] { new Vector2(waist * 0.84f, 0.36f), new Vector2(waist * 0.86f, 0.22f), new Vector2(waist, 0.07f), new Vector2(waist + 0.025f, -0.08f), new Vector2(waist + 0.07f, -0.34f), new Vector2(waist + 0.12f, -0.62f), new Vector2(hem, -0.92f) },
                Centre = 0f, Arc = 360f, Folds = 11, FoldDepth = 0.062f, Tear = tear, Seed = seed, DepthZ = 0.9f, Widen = 0.04f,
            };
            string key = "robe" + BeastKit.K(hem, waist, seed, tear);
            var robe = Tinted(hips, name, ClothMesh(key, c, 52, 9, 0.008f), Mat.Cloth, tint, Vector3.zero);
            var trimTint = trim ?? Color.Lerp(tint, new Color(0.78f, 0.64f, 0.36f), 0.55f);
            Tinted(hips, name + "Trim", HemTrim(key, c, 0.985f, 0.018f, 0.006f, 48), Mat.Cloth, trimTint, Vector3.zero);
            Tinted(hips, name + "Trim", HemTrim(key + "b", c, 0.93f, 0.006f, 0.005f, 48), Mat.Gold, trimTint, Vector3.zero);
            return robe;
        }

        private static GameObject ShoulderCape(Transform torso, string name, Color tint, float bottom, int folds, int seed)
        {
            var outer = new Cloth
            {
                Profile = new[] { new Vector2(0.1f, 0.65f), new Vector2(0.19f, 0.615f), new Vector2(0.245f, 0.56f), new Vector2(0.258f, 0.48f), new Vector2(0.27f, bottom) },
                Centre = 0f, Arc = 360f, Folds = folds + 4, FoldDepth = 0.034f, Tear = 0.035f, Seed = seed, DepthZ = 0.74f, Widen = 0.14f,
            };
            string key = "cape" + BeastKit.K(bottom, folds, seed);
            var cape = Tinted(torso, name, ClothMesh(key, outer, 44, 7, 0.006f), Mat.Cloth, tint, Vector3.zero);
            var collar = new Cloth
            {
                Profile = new[] { new Vector2(0.095f, 0.665f), new Vector2(0.18f, 0.635f), new Vector2(0.245f, 0.585f), new Vector2(0.262f, 0.545f) },
                Centre = 0f, Arc = 360f, Folds = folds, FoldDepth = 0.014f, Tear = 0f, Seed = seed + 5, DepthZ = 0.76f, Widen = 0.15f,
            };
            var collarTint = tint * 0.82f;
            collarTint.a = 1f;
            Tinted(torso, name + "Collar", ClothMesh(key + "c", collar, 36, 4, 0.006f), Mat.Cloth, collarTint, new Vector3(0f, 0.004f, 0f));
            var trimTint = Color.Lerp(tint, new Color(0.78f, 0.64f, 0.36f), 0.5f);
            Tinted(torso, name + "Trim", HemTrim(key + "c", collar, 0.98f, 0.012f, 0.005f, 36), Mat.Cloth, trimTint, Vector3.zero);
            Tinted(torso, name + "Trim", HemTrim(key + "n", collar, 0f, 0.016f, 0.008f, 28), Mat.Cloth, trimTint, Vector3.zero);
            return cape;
        }

        private static readonly string[] RobedHidden = { "Pelvis", "IliacCrest", "Pubis", "Sacrum", "Socket", "Symphysis", "ilium", "crest", "Rib", "Sternum", "Costal", "Scapula", "Clavicle" };

        private static void StripRobedBones(HumanoidRig rig)
        {
            var doomed = new System.Collections.Generic.List<GameObject>();
            foreach (var leg in new[] { rig.LegL, rig.LegR })
                if (leg != null)
                    foreach (var mf in leg.GetComponentsInChildren<MeshFilter>(true)) doomed.Add(mf.gameObject);
            foreach (var mf in rig.Hips.GetComponentsInChildren<MeshFilter>(true))
            {
                var n = mf.name;
                bool vertebra = n.StartsWith("Vertebra") && int.TryParse(n.Substring(8), out int k) && k < 10;
                if (vertebra || System.Array.Exists(RobedHidden, h => n.StartsWith(h))) doomed.Add(mf.gameObject);
            }
            foreach (var go in doomed) Object.DestroyImmediate(go);
        }

        private static void RobeSleeves(HumanoidRig rig, Color tint, int seed)
        {
            var c = new Cloth
            {
                Profile = new[] { new Vector2(0.06f, 0.04f), new Vector2(0.066f, -0.14f), new Vector2(0.08f, -0.3f), new Vector2(0.108f, -0.44f), new Vector2(0.125f, -0.5f) },
                Centre = 0f, Arc = 360f, Folds = 7, FoldDepth = 0.016f, Tear = 0.012f, Seed = seed, DepthZ = 0.95f, Widen = 0f,
            };
            string key = "sleeve" + seed;
            var cuff = Color.Lerp(tint, new Color(0.78f, 0.64f, 0.36f), 0.5f);
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                if (arm == null) continue;
                Tinted(arm, "Sleeve", ClothMesh(key, c, 24, 7, 0.006f), Mat.Cloth, tint, Vector3.zero);
                Tinted(arm, "SleeveCuff", HemTrim(key, c, 0.97f, 0.016f, 0.006f, 24), Mat.Cloth, cuff, Vector3.zero);
            }
        }
    }
}
