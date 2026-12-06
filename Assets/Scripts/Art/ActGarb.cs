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

        private static void Spikes(Transform p, Vector3 centre, float radius, int count, float length, string mat, Color tint)
        {
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count, ring = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
                var dir = new Vector3(Mathf.Cos(a) * ring, y, Mathf.Sin(a) * ring);
                Wear(p, Cone("garbSpike" + Mathf.RoundToInt(length * 1000f), 0.025f * length / 0.1f, length), mat, tint, centre + dir * radius * 0.85f, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
            }
        }

        private static void Tendril(Transform p, Vector3 at, Vector3 dir, Vector3 curlAxis, float curl, int segments, float length, float radius)
        {
            float step = length / segments;
            dir.Normalize();
            for (int k = 0; k < segments; k++)
            {
                var next = at + dir * step;
                Rod(p, at, next, radius * (1f - (float)k / segments) + 0.004f, radius * (1f - (k + 1f) / segments) + 0.004f, Mat.Leather, VoidSkin, 5);
                at = next;
                dir = Quaternion.AngleAxis(curl, curlAxis) * dir;
            }
            Glow(p, MeshKit.Ball(0.016f, 6, 4), VoidFire, at);
        }

        private static void Kelp(Transform p, Vector3 at, float length, float lean)
        {
            var dir = Vector3.down;
            float seg = length / 3f;
            for (int k = 0; k < 3; k++)
            {
                dir = Quaternion.Euler(lean, 0f, lean * 0.7f) * dir;
                var next = at + dir * seg;
                Wear(p, MeshKit.Box(new Vector3(0.03f - k * 0.007f, seg + 0.01f, 0.006f)), Mat.Cloth, Weed, (at + next) * 0.5f, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
                at = next;
            }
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
            for (int c = 0; c <= cols; c++)
                Wear(n, MeshKit.Box(new Vector3(0.006f, h, 0.006f)), Mat.Cloth, Cord, new Vector3(-w / 2f + w * c / cols, 0f, -belly * Mathf.Sin(Mathf.PI * c / cols)));
            for (int k = 0; k <= rows; k++)
                Wear(n, MeshKit.Box(new Vector3(w, 0.006f, 0.006f)), Mat.Cloth, Cord, new Vector3(0f, -h / 2f + h * k / rows, -belly * 0.6f));
            return n;
        }

        private static void Shard(Transform p, Vector3 at, Vector3 euler, float size, bool lit)
        {
            if (lit) Glow(p, ShardMesh, VoidFire * 0.8f, at, euler, Vector3.one * size);
            else Wear(p, ShardMesh, Mat.Obsidian, VoidShell, at, euler, Vector3.one * size);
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

        private static Mesh ShardMesh => MeshKit.Lathe("garbShard", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0.035f), new Vector2(0.022f, 0.15f), new Vector2(0f, 0.21f) }, 4);
        private static Mesh SpineMesh => MeshKit.Lathe("garbSpine", new[] { new Vector2(0.028f, 0f), new Vector2(0.014f, 0.07f), new Vector2(0f, 0.15f) }, 4);
        private static Mesh CrownPoint => Cone("garbPoint", 0.03f, 0.1f);
        private static Mesh BarnacleMesh => MeshKit.Lathe("garbBarnacle", new[] { new Vector2(0.03f, 0f), new Vector2(0.024f, 0.022f), new Vector2(0.012f, 0.034f), new Vector2(0.006f, 0.026f), new Vector2(0f, 0.02f) }, 6);
    }
}
