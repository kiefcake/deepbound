using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Enemies;
using UnityEngine;

namespace Deepbound.Art
{
    public class EnemyOutline : MonoBehaviour
    {
        public const float Width = 0.0013f, EliteWidth = 0.0019f, ChampionWidth = 0.0023f, BossWidth = 0.0017f;
        public const float Tone = 0.38f, MarkedTone = 0.7f;
        public static readonly Color EliteColor = new Color(1f, 0.8f, 0.25f);
        public static readonly Color ChampionColor = new Color(1f, 0.35f, 0.95f);
        public static readonly Color BossColor = new Color(1f, 0.15f, 0.1f);
        public static readonly Color DefaultColor = new Color(0.95f, 0.88f, 0.7f);

        private static readonly Dictionary<string, Color> Roles = new Dictionary<string, Color>
        {
            { "EnemyBrain", DefaultColor },
            { "ArcherBrain", new Color(0.25f, 0.85f, 1f) },
            { "ShieldbearerBrain", new Color(0.45f, 0.55f, 1f) },
            { "GhoulBrain", new Color(0.55f, 1f, 0.2f) },
            { "BruteBrain", new Color(1f, 0.55f, 0.1f) },
            { "NecromancerBrain", new Color(0.15f, 1f, 0.55f) },
            { "WraithBrain", new Color(0.65f, 0.4f, 1f) },
            { "HexerBrain", new Color(1f, 0.3f, 0.85f) },
            { "PlaguebearerBrain", new Color(0.85f, 1f, 0.15f) },
            { "FrostWightBrain", new Color(0.6f, 0.92f, 1f) },
            { "GargoyleBrain", new Color(0.72f, 0.8f, 0.86f) },
            { "MimicBrain", new Color(1f, 0.78f, 0.15f) },
            { "HoarderBrain", new Color(1f, 0.86f, 0.35f) },
            { "MournerBrain", new Color(0.92f, 0.92f, 1f) },
            { "EntlingBrain", new Color(0.35f, 0.8f, 0.25f) },
            { "OrbweaverBrain", new Color(1f, 0.6f, 0.15f) },
            { "ChoirAcolyteBrain", new Color(1f, 0.85f, 0.45f) },
            { "AbyssEyeBrain", new Color(0.8f, 0.3f, 1f) },
            { "BonePiperBrain", new Color(0.25f, 1f, 0.85f) },
            { "CantorBrain", new Color(0.75f, 0.72f, 1f) },
            { "RimeMagusBrain", new Color(0.4f, 0.75f, 1f) },
            { "InkLampreyBrain", new Color(0.25f, 0.35f, 1f) },
            { "WitheringHagBrain", new Color(0.75f, 0.8f, 0.25f) },
            { "BellringerBrain", new Color(1f, 0.65f, 0.3f) },
            { "SirenHuskBrain", new Color(0.4f, 1f, 0.85f) },
            { "StandardBearerBrain", new Color(1f, 0.78f, 0.25f) },
            { "FlagellantBrain", new Color(1f, 0.25f, 0.15f) },
            { "AbyssalSplitterBrain", new Color(0.45f, 0.15f, 0.85f) },
            { "LanternwightBrain", new Color(0.9f, 1f, 0.6f) },
            { "ChainWardenBrain", new Color(0.75f, 0.5f, 0.3f) },
            { "SlimeBrain", new Color(0.35f, 1f, 0.4f) },
            { "LurkerBrain", new Color(0.6f, 0.9f, 0.5f) },
            { "LanternFisherBrain", new Color(0.3f, 0.95f, 1f) },
            { "MirrorNunBrain", new Color(0.85f, 0.95f, 1f) },
            { "ImpBrain", new Color(1f, 0.45f, 0.1f) },
            { "FiendBrain", new Color(1f, 0.32f, 0.05f) },
            { "SundererBrain", new Color(1f, 0.58f, 0.25f) },
            { "TormentorBrain", new Color(1f, 0.25f, 0.4f) },
            { "StalkerBrain", new Color(0.8f, 0.3f, 0.2f) },
        };

        private static readonly string[] SkipMaterials = { Mat.Glow, Mat.Telegraph, Mat.Smoke, Mat.Flame, Mat.Water };
        private static readonly Dictionary<(int, int, int, int), Material> Materials = new Dictionary<(int, int, int, int), Material>();
        private static readonly Dictionary<Vector3Int, List<int>> Groups = new Dictionary<Vector3Int, List<int>>();

        private readonly List<Renderer> shells = new List<Renderer>();
        private readonly List<Mesh> owned = new List<Mesh>();
        private EnemyBrain brain;
        private Health health;
        private Color role;
        private Material current;
        private bool shown = true;
        private float nextCheck;

        public static Color RoleOf(EnemyBrain b) =>
            b.Guardian ? BossColor : Roles.TryGetValue(b.GetType().Name, out var c) ? c : DefaultColor;

        public static void Attach(EnemyBrain b)
        {
            if (b == null || b.Rig == null || Application.isBatchMode) return;
            var o = b.gameObject.AddComponent<EnemyOutline>();
            o.brain = b;
            o.health = b.GetComponent<Health>();
            o.role = RoleOf(b);
            o.Build(b.Rig.transform);
            o.Restyle();
        }

        private void Build(Transform root)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            foreach (var f in filters)
            {
                var r = f.GetComponent<MeshRenderer>();
                if (r == null || f.sharedMesh == null || !f.sharedMesh.isReadable || Skip(r)) continue;
                var shell = new GameObject("Outline");
                shell.transform.SetParent(f.transform, false);
                var mesh = Smoothed(f.sharedMesh);
                owned.Add(mesh);
                shell.AddComponent<MeshFilter>().sharedMesh = mesh;
                var sr = shell.AddComponent<MeshRenderer>();
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sr.receiveShadows = false;
                sr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                sr.enabled = r.enabled;
                shells.Add(sr);
            }
        }

        private static bool Skip(Renderer r)
        {
            var m = r.sharedMaterial;
            if (m == null || r.name.Contains("Aura") || r.name.Contains("Weak")) return true;
            foreach (var s in SkipMaterials) if (ArtLibrary.Is(m, s)) return true;
            return m.name.StartsWith("Fx_");
        }

        internal static Mesh Smoothed(Mesh src)
        {
            var v = src.vertices;
            var n = src.normals;
            var smooth = new Vector3[v.Length];
            Groups.Clear();
            for (int i = 0; i < v.Length; i++)
            {
                var key = new Vector3Int(Mathf.RoundToInt(v[i].x * 1000f), Mathf.RoundToInt(v[i].y * 1000f), Mathf.RoundToInt(v[i].z * 1000f));
                if (!Groups.TryGetValue(key, out var list)) Groups[key] = list = new List<int>(4);
                list.Add(i);
            }
            bool hasNormals = n != null && n.Length == v.Length;
            foreach (var list in Groups.Values)
                foreach (int i in list)
                {
                    var self = hasNormals ? n[i] : Vector3.up;
                    var sum = Vector3.zero;
                    foreach (int j in list)
                    {
                        var other = hasNormals ? n[j] : Vector3.up;
                        if (Vector3.Dot(self, other) > -0.2f) sum += other;
                    }
                    smooth[i] = sum.sqrMagnitude > 1e-6f ? sum.normalized : self;
                }
            Groups.Clear();
            var mesh = new Mesh { name = src.name + "_outline", indexFormat = src.indexFormat };
            mesh.vertices = v;
            mesh.normals = smooth;
            mesh.subMeshCount = 1;
            if (src.subMeshCount == 1) mesh.SetTriangles(src.triangles, 0);
            else
            {
                var all = new List<int>();
                for (int s = 0; s < src.subMeshCount; s++) all.AddRange(src.GetTriangles(s));
                mesh.SetTriangles(all, 0);
            }
            mesh.bounds = src.bounds;
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static Material MaterialFor(Color c, float width)
        {
            var key = (Mathf.RoundToInt(c.r * 255f), Mathf.RoundToInt(c.g * 255f), Mathf.RoundToInt(c.b * 255f), Mathf.RoundToInt(width * 100000f));
            if (Materials.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(ArtLibrary.Get(Mat.Outline)) { name = "Outline" };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Width", width);
            Materials[key] = m;
            return m;
        }

        private void Restyle()
        {
            bool champion = brain.Title.Value.Length > 0;
            bool marked = brain.Guardian || champion || brain.Elite.Value;
            var c = (brain.Guardian ? BossColor : champion ? ChampionColor : brain.Elite.Value ? EliteColor : role) * (marked ? MarkedTone : Tone);
            c.a = 1f;
            float w = brain.Guardian ? BossWidth : champion ? ChampionWidth : brain.Elite.Value ? EliteWidth : Width;
            var m = MaterialFor(c, w);
            if (m == current) return;
            current = m;
            foreach (var s in shells) if (s != null) s.sharedMaterial = m;
        }

        private void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.25f;
            if (brain == null || health == null || !health.IsAlive)
            {
                Clear();
                return;
            }
            Restyle();
            bool show = !brain.Disguised;
            if (show == shown) return;
            shown = show;
            foreach (var s in shells) if (s != null) s.enabled = show;
        }

        private void Clear()
        {
            foreach (var s in shells) if (s != null) Destroy(s.gameObject);
            shells.Clear();
            enabled = false;
        }

        private void OnDestroy()
        {
            foreach (var m in owned) if (m != null) Destroy(m);
            owned.Clear();
        }
    }
}
