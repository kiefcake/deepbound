using System.Collections.Generic;
using UnityEngine;
using static Deepbound.Art.Dressing;

namespace Deepbound.Art
{
    public static partial class ActGarb
    {
        private static readonly float[] Sides = { -1f, 1f };

        private static readonly Color DrownedBone = new Color(0.58f, 0.65f, 0.57f), CourtBone = new Color(0.8f, 0.72f, 0.55f),
            AshBone = new Color(0.88f, 0.86f, 0.8f), VoidBone = new Color(0.72f, 0.7f, 0.8f),
            Weed = new Color(0.16f, 0.3f, 0.18f), Shell = new Color(0.78f, 0.76f, 0.68f), Verdigris = new Color(0.36f, 0.5f, 0.42f),
            Rust = new Color(0.5f, 0.33f, 0.22f), Iron = new Color(0.3f, 0.29f, 0.31f), Rotwood = new Color(0.34f, 0.27f, 0.2f), Ebony = new Color(0.16f, 0.12f, 0.1f),
            Velvet = new Color(0.42f, 0.07f, 0.1f), Tarnish = new Color(0.82f, 0.66f, 0.38f), Brass = new Color(0.62f, 0.46f, 0.24f),
            Linen = new Color(0.86f, 0.83f, 0.74f), Parchment = new Color(0.85f, 0.79f, 0.62f), Crimson = new Color(0.55f, 0.06f, 0.07f),
            Rope = new Color(0.6f, 0.5f, 0.35f), Cord = new Color(0.55f, 0.5f, 0.38f), Hide = new Color(0.26f, 0.18f, 0.12f),
            VoidShell = new Color(0.2f, 0.14f, 0.3f), VoidSkin = new Color(0.24f, 0.18f, 0.32f), ClawDark = new Color(0.24f, 0.22f, 0.17f),
            Silver = new Color(0.76f, 0.75f, 0.73f), Pitch = new Color(0.07f, 0.06f, 0.06f), Cork = new Color(0.72f, 0.56f, 0.36f),
            Coral = new Color(0.9f, 0.42f, 0.38f), Whalebone = new Color(0.9f, 0.87f, 0.78f), Oilskin = new Color(0.62f, 0.52f, 0.2f),
            Wicker = new Color(0.55f, 0.42f, 0.24f), Azure = new Color(0.12f, 0.16f, 0.4f), Ochre = new Color(0.78f, 0.58f, 0.18f);

        private static readonly Color VoidFire = new Color(0.62f, 0.35f, 1f) * 1.1f,
            HolyFire = new Color(1f, 0.8f, 0.45f) * 0.8f, SeaFire = new Color(0.3f, 1f, 0.8f) * 1.1f;

        public static void Dress(HumanoidRig rig, CharacterArt.SkeletonKind kind, int act, int variant)
        {
            if (rig == null || rig.Head == null || rig.Torso == null || rig.ArmL == null || rig.ArmR == null || act < 1 || act > 4) return;
            var r = new System.Random(variant * 31 + act);
            switch (act)
            {
                case 1: Drowned(rig, kind, r); break;
                case 2: Court(rig, kind, r); break;
                case 3: Cathedral(rig, kind); break;
                default: Abyss(rig, kind); break;
            }
        }

        private static Transform Hat(HumanoidRig rig) => MeshKit.Pivot(rig.Head, "Garb", Vector3.zero);

        private static Transform Grip(HumanoidRig rig, params string[] keep)
        {
            var grip = rig.ArmR.Find("Grip");
            if (grip != null) Clear(grip, keep);
            return grip;
        }

        private static Transform Shield(HumanoidRig rig)
        {
            var shield = rig.ArmL.Find("TowerShield");
            if (shield != null) Clear(shield);
            return shield;
        }

        private static Transform Bow(HumanoidRig rig)
        {
            var bow = rig.ArmL.Find("BowGrip");
            if (bow != null) Clear(bow);
            return bow;
        }

        private static void Clear(Transform root, params string[] keep)
        {
            var doomed = new List<GameObject>();
            foreach (Transform child in root)
                if (System.Array.IndexOf(keep, child.name) < 0) doomed.Add(child.gameObject);
            foreach (var g in doomed) Object.DestroyImmediate(g);
        }

        private static void BareHead(HumanoidRig rig) => Strip(rig.Head, "KettleHelm", "BrokenHelm", "Helm", "Hood", "Horn", "Hair");

        private static void StripKit(HumanoidRig rig) => Strip(rig.Torso, "Pauldron", "RoundShield", "Tabard", "TabardBack", "Quiver", "CloakHang", "Scarf",
            "Shaft0", "Shaft1", "Shaft2", "Shaft3", "Shaft4", "Shaft5", "Fletch0", "Fletch1", "Fletch2", "Fletch3", "Fletch4", "Fletch5");

        private static void Eyes(HumanoidRig rig, Vector3 left, Vector3 right, float scale = 1f)
        {
            var l = rig.Head.Find("EyeL");
            var r = rig.Head.Find("EyeR");
            if (l != null) { l.localPosition = left; l.localScale = Vector3.one * scale; }
            if (r != null) { r.localPosition = right; r.localScale = Vector3.one * scale; }
        }

        private static Transform Arm(HumanoidRig rig, float side) => side < 0f ? rig.ArmL : rig.ArmR;

        private static Transform Forearm(Transform arm, Vector3 at)
        {
            var bend = arm.Find(CharacterArt.ElbowBend);
            return bend == null || at.y > bend.localPosition.y
                ? MeshKit.Pivot(arm, "ForeGarb", Vector3.zero)
                : MeshKit.Pivot(arm, "ForeGarb", bend.localPosition - bend.localRotation * bend.localPosition, bend.localEulerAngles);
        }

        private static void Spikes(Transform p, Vector3 centre, float radius, int count, float length, string mat, Color tint)
        {
            var spike = BeastKit.Horn(length, 0.025f * length / 0.1f, 14f, 0f, 2, 5, 4);
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count, ring = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
                var dir = new Vector3(Mathf.Cos(a) * ring, y, Mathf.Sin(a) * ring);
                Wear(p, spike, mat, tint, centre + dir * radius * 0.85f, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
            }
        }

        private static void Tendril(Transform p, Vector3 at, Vector3 dir, Vector3 curlAxis, float curl, int segments, float length, float radius)
        {
            float step = length / segments;
            dir.Normalize();
            var pts = new Vector3[segments + 1];
            var r = new float[segments + 1];
            pts[0] = at;
            for (int k = 0; k < segments; k++)
            {
                pts[k + 1] = pts[k] + dir * step;
                dir = Quaternion.AngleAxis(curl, curlAxis) * dir;
            }
            for (int k = 0; k <= segments; k++) r[k] = radius * (1f - (float)k / segments) + 0.004f;
            Wear(p, BeastKit.Sweep("garbTendril" + BeastKit.K(at.x, at.y, at.z, curl, segments, length, radius), BeastKit.Curve(segments * 2 + 1, pts), BeastKit.Taper(segments * 2 + 1, r[0], r[segments]), BeastKit.Taper(segments * 2 + 1, r[0], r[segments]), 6), Mat.Leather, VoidSkin, Vector3.zero);
            for (int k = 1; k < segments; k += Mathf.Max(1, segments / 3))
            {
                var side = Vector3.Cross(pts[k + 1] - pts[k - 1], curlAxis).normalized;
                Wear(p, BeastKit.Blob("garbSucker", new Vector3(0.012f, 0.005f, 0.012f), 8, 3), Mat.Leather, VoidSkin * 1.4f, pts[k] + side * r[k], Quaternion.FromToRotation(Vector3.up, side).eulerAngles, Vector3.one * (r[k] / radius + 0.4f));
            }
            Glow(p, BeastKit.Egg(new Vector3(0.012f, 0.018f, 0.012f), 6, 4), VoidFire, pts[segments], Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
        }

        private static void Kelp(Transform p, Vector3 at, float length, float lean)
        {
            const int n = 9;
            var dir = Vector3.down;
            var pts = new Vector3[n];
            pts[0] = at;
            for (int k = 1; k < n; k++)
            {
                dir = Quaternion.Euler(lean / 3f, 0f, lean * 0.7f / 3f) * dir;
                pts[k] = pts[k - 1] + dir * (length / (n - 1)) + Vector3.right * 0.012f * Mathf.Sin(k * 1.9f);
            }
            var width = new float[n];
            for (int k = 0; k < n; k++) width[k] = 0.012f + 0.014f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k / (n - 1f) * 1.3f)) * (1f + 0.25f * Mathf.Sin(k * 2.7f));
            Wear(p, BeastKit.Sweep("garbKelp" + BeastKit.K(length, lean), pts, width, BeastKit.Fill(n, 0.0025f), 4, Vector3.forward), Mat.Cloth, Weed, Vector3.zero);
            Wear(p, BeastKit.Sweep("garbKelpRib" + BeastKit.K(length, lean), pts, BeastKit.Taper(n, 0.004f, 0.0015f), BeastKit.Taper(n, 0.004f, 0.0015f), 3), Mat.Cloth, Weed * 0.75f, new Vector3(0f, 0f, 0.002f));
            foreach (int k in new[] { 3, 6 })
                Wear(p, BeastKit.Egg(new Vector3(0.011f, 0.015f, 0.011f), 6, 4), Mat.Cloth, Weed * 1.25f, pts[k] + Vector3.right * width[k]);
        }

        private static void Barnacles(Transform p, Vector3 at, Vector3 normal, float spread, int count, System.Random r)
        {
            var basis = Quaternion.FromToRotation(Vector3.up, normal.normalized);
            for (int i = 0; i < count; i++)
            {
                float a = Range(r, 0f, Mathf.PI * 2f), d = Mathf.Sqrt((float)r.NextDouble()) * spread;
                var tilt = basis * Quaternion.Euler(Range(r, -18f, 18f), Range(r, 0f, 360f), Range(r, -18f, 18f));
                Wear(p, BarnacleMesh, Mat.Rubble, i % 3 == 0 ? Shell * 0.8f : Shell, at + basis * new Vector3(Mathf.Cos(a) * d, -0.005f, Mathf.Sin(a) * d), tilt.eulerAngles, Vector3.one * Range(r, 0.55f, 1.25f));
            }
        }

        private static Transform Net(Transform p, Vector3 at, Vector3 euler, float w, float h, int cols, int rows, float belly)
        {
            var n = MeshKit.Pivot(p, "Net", at, euler);
            Vector3 Knot(int c, int k) => new Vector3(-w / 2f + w * c / cols + 0.006f * Mathf.Sin(k * 2.3f + c), -h / 2f + h * k / rows - 0.01f * Mathf.Sin(Mathf.PI * c / cols), -belly * Mathf.Sin(Mathf.PI * c / cols) * (0.6f + 0.4f * Mathf.Sin(Mathf.PI * k / rows)));
            string key = BeastKit.K(w, h, cols, rows, belly);
            for (int c = 0; c <= cols; c++)
            {
                var strand = new Vector3[rows + 1];
                for (int k = 0; k <= rows; k++) strand[k] = Knot(c, k);
                Wear(n, BeastKit.Sweep("garbNetCol" + key + c, strand, BeastKit.Fill(rows + 1, 0.0035f), BeastKit.Fill(rows + 1, 0.0035f), 3), Mat.Cloth, Cord, Vector3.zero);
            }
            for (int k = 0; k <= rows; k++)
            {
                var strand = new Vector3[cols + 1];
                for (int c = 0; c <= cols; c++) strand[c] = Knot(c, k);
                Wear(n, BeastKit.Sweep("garbNetRow" + key + k, strand, BeastKit.Fill(cols + 1, 0.0035f), BeastKit.Fill(cols + 1, 0.0035f), 3), Mat.Cloth, Cord * 0.92f, Vector3.zero);
            }
            return n;
        }

        private static void Shard(Transform p, Vector3 at, Vector3 euler, float size, bool lit)
        {
            if (lit)
            {
                Glow(p, ShardMesh, VoidFire * 0.8f, at, euler, Vector3.one * size);
                return;
            }
            Wear(p, ShardMesh, Mat.Obsidian, VoidShell, at, euler, Vector3.one * size);
            Wear(p, ShardMesh, Mat.Obsidian, VoidShell * 1.2f, at + Quaternion.Euler(euler) * new Vector3(0.02f, 0f, 0.01f) * size / 0.5f, euler + new Vector3(0f, 40f, 24f), Vector3.one * size * 0.55f);
        }

        private static void Skin(HumanoidRig rig, Color skin, Color hide, Color claws)
        {
            Bones(rig, skin);
            Recolour(rig.Torso, hide, "Hide", "Hump", "Gut");
            Recolour(rig.transform, claws, "Claw0", "Claw1", "Claw2");
        }

        private static void Robes(HumanoidRig rig, Color robe, Color mantle, Color hood)
        {
            Recolour(rig.Hips, robe, "Robe");
            Recolour(rig.Torso, mantle, "Mantle");
            Recolour(rig.Head, hood, "Hood");
        }

        private static void Bones(HumanoidRig rig, Color c)
        {
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
                if (ArtLibrary.Is(r.sharedMaterial, Mat.Bone)) ArtLibrary.Tint(r, c);
        }

        private static void Recolour(Transform root, Color c, params string[] names)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                if (System.Array.IndexOf(names, r.name) >= 0) ArtLibrary.Tint(r, c);
        }

        private static void Strip(Transform root, params string[] names)
        {
            var doomed = new List<GameObject>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && System.Array.IndexOf(names, t.name) >= 0) doomed.Add(t.gameObject);
            foreach (var g in doomed)
                if (g != null) Object.DestroyImmediate(g);
        }

        private static Mesh ShardMesh => BeastKit.Blob("garbShard", new Vector3(0.03f, 0.105f, 0.026f), 6, 5, q =>
        {
            float t = (q.y + 0.105f) / 0.21f;
            float taper = t < 0.18f ? t / 0.18f : 1f - 0.22f * (t - 0.18f) / 0.6f;
            if (t > 0.78f) taper *= Mathf.Clamp01((1f - t) / 0.22f);
            float r = new Vector2(q.x, q.z).magnitude;
            float scale = r > 1e-5f ? taper * 0.03f / Mathf.Max(r, 0.004f) : 0f;
            return new Vector3(q.x * scale, t * 0.21f + (q.x > 0f ? 0.012f : 0f) * Mathf.Clamp01((t - 0.75f) * 4f), q.z * scale * 0.85f);
        });
        private static Mesh SpineMesh => MeshKit.Lathe("garbSpine", new[] { new Vector2(0.028f, 0f), new Vector2(0.014f, 0.07f), new Vector2(0f, 0.15f) }, 4);
        private static Mesh CrownPoint => Cone("garbPoint", 0.03f, 0.1f);
        private static Mesh BarnacleMesh => MeshKit.Lathe("garbBarnacle", new[] { new Vector2(0.03f, 0f), new Vector2(0.024f, 0.022f), new Vector2(0.012f, 0.034f), new Vector2(0.006f, 0.026f), new Vector2(0f, 0.02f) }, 6);
    }
}
