using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Classes;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private static readonly CharacterArt.SkeletonKind[] GarbKinds =
        {
            CharacterArt.SkeletonKind.Warrior, CharacterArt.SkeletonKind.Archer, CharacterArt.SkeletonKind.Ghoul,
            CharacterArt.SkeletonKind.Brute, CharacterArt.SkeletonKind.Shieldbearer, CharacterArt.SkeletonKind.Necromancer,
        };

        private static List<(string label, System.Func<Transform, HumanoidRig> build)> BestiaryEntries()
        {
            var list = new List<(string, System.Func<Transform, HumanoidRig>)>();
            HumanoidRig Foe(Transform t, CharacterArt.SkeletonKind k)
            {
                CharacterArt.SkeletonVariant = 7;
                var rig = CharacterArt.BuildSkeleton(t, k);
                rig.Gait = HumanoidRig.GaitFor(k);
                return rig;
            }
            foreach (CharacterArt.SkeletonKind k in System.Enum.GetValues(typeof(CharacterArt.SkeletonKind)))
            {
                // Only BossArt dresses these two; they are among the boss_ rows.
                if (k == CharacterArt.SkeletonKind.King || k == CharacterArt.SkeletonKind.Gravewarden) continue;
                var kind = k;
                list.Add(("foe_" + kind, t => Foe(t, kind)));
            }
            foreach (var k in GarbKinds)
                for (int act = 1; act <= 4; act++)
                {
                    var kind = k;
                    int a = act;
                    list.Add(("garb_" + kind + "_act" + a, t =>
                    {
                        var rig = Foe(t, kind);
                        ActGarb.Dress(rig, kind, a, 7);
                        return rig;
                    }));
                }
            HumanoidRig Devil(Transform t, CharacterArt.SkeletonKind k, CharacterArt.DevilLook look, float scale)
            {
                var rig = Foe(t, k);
                rig.transform.localScale *= scale;
                CharacterArt.Bedevil(rig, look);
                return rig;
            }
            list.Add(("devil_Imp", t => Devil(t, CharacterArt.SkeletonKind.Ghoul, new CharacterArt.DevilLook { Horns = 0.8f, Wings = true, Tail = true, Eyes = new Color(1f, 0.75f, 0.2f) }, 0.72f)));
            list.Add(("devil_Fiend", t => Devil(t, CharacterArt.SkeletonKind.Ghoul, new CharacterArt.DevilLook { Horns = 1.15f, Tail = true, Seams = true }, 1f)));
            list.Add(("devil_Sunderer", t => Devil(t, CharacterArt.SkeletonKind.Brute, new CharacterArt.DevilLook { Horns = 1.5f, Tail = true, Seams = true, Hide = new Color(0.3f, 0.09f, 0.07f) }, 1f)));
            list.Add(("devil_Tormentor", t => Devil(t, CharacterArt.SkeletonKind.Necromancer, new CharacterArt.DevilLook { Horns = 1.3f, Tail = true, Eyes = new Color(0.8f, 0.4f, 1f), Hide = new Color(0.34f, 0.08f, 0.1f) }, 1f)));
            HumanoidRig Boss(Transform t, CharacterArt.SkeletonKind k, System.Action<HumanoidRig> dress)
            {
                var rig = Foe(t, k);
                dress(rig);
                return rig;
            }
            list.Add(("boss_HollowKing", t => Boss(t, CharacterArt.SkeletonKind.King, BossArt.HollowKing)));
            list.Add(("boss_HollowKingLast", t => Boss(t, CharacterArt.SkeletonKind.King, r => { BossArt.HollowKing(r); BossArt.TakeCrown(r, true); })));
            list.Add(("boss_Gravewarden", t => Boss(t, CharacterArt.SkeletonKind.Gravewarden, BossArt.Gravewarden)));
            list.Add(("boss_GravewardenGuard", t => Boss(t, CharacterArt.SkeletonKind.Gravewarden, r => { BossArt.Gravewarden(r); r.Blocking = true; })));
            list.Add(("boss_GravewardenLast", t => Boss(t, CharacterArt.SkeletonKind.Gravewarden, r => { BossArt.Gravewarden(r); BossArt.OpenVault(r, true); })));
            list.Add(("boss_Choirmaster", t => Boss(t, CharacterArt.SkeletonKind.Hexer, BossArt.Choirmaster)));
            list.Add(("boss_ChoirmasterLast", t => Boss(t, CharacterArt.SkeletonKind.Hexer, r => { BossArt.Choirmaster(r); BossArt.SingAlone(r, true); })));
            var marrow = new Color(0.95f, 0.88f, 0.7f);
            list.Add(("boss_TwiceCrowned", t => Boss(t, CharacterArt.SkeletonKind.King, BossArt.TwiceCrowned)));
            list.Add(("boss_TwiceCrownedLast", t => Boss(t, CharacterArt.SkeletonKind.King, r => { BossArt.TwiceCrowned(r); BossArt.JoinAsOne(r, new Color(0.2f, 0.18f, 0.28f)); })));
            list.Add(("boss_MotherMarrow", t => Boss(t, CharacterArt.SkeletonKind.WitheringHag, r => BossArt.MotherMarrow(r, marrow))));
            list.Add(("boss_MotherMarrowLast", t => Boss(t, CharacterArt.SkeletonKind.WitheringHag, r => { BossArt.MotherMarrow(r, marrow); BossArt.Unknit(r, true); })));
            list.Add(("boss_LanternFisher", t => Boss(t, CharacterArt.SkeletonKind.FrostWight, r => BossArt.LanternFisher(r))));
            list.Add(("boss_LanternFisherLast", t => Boss(t, CharacterArt.SkeletonKind.FrostWight, r => { BossArt.LanternFisher(r); BossArt.LightSpots(r, true); })));
            list.Add(("boss_MotherVeyle", t => Boss(t, CharacterArt.SkeletonKind.ChoirAcolyte, BossArt.MotherVeyle)));
            list.Add(("boss_MotherVeyleLast", t => Boss(t, CharacterArt.SkeletonKind.ChoirAcolyte, r => { BossArt.MotherVeyle(r); BossArt.BreakMirror(r, true); })));
            foreach (ClassId c in System.Enum.GetValues(typeof(ClassId)))
            {
                var cls = c;
                list.Add(("class_" + cls, t => Player.NetworkPlayer.BuildBody(cls, t, new Color(0.62f, 0.12f, 0.12f), 0)));
            }
            return list;
        }

        private IEnumerator BestiaryShots(string dir)
        {
            var stage = new GameObject("BestiaryStage").transform;
            stage.position = new Vector3(0f, 700f, 0f);
            var floor = MeshKit.Part(stage, "Floor", MeshKit.Cylinder(6f, 6f, 0.2f, 32), Mat.Flagstone, new Vector3(0f, -0.2f, 0f));
            ArtLibrary.Tint(floor.GetComponent<Renderer>(), new Color(0.42f, 0.4f, 0.38f));
            var back = MeshKit.Part(stage, "Backdrop", MeshKit.Box(new Vector3(16f, 10f, 0.2f)), Mat.Dark, new Vector3(0f, 5f, -3.5f));
            ArtLibrary.Tint(back.GetComponent<Renderer>(), new Color(0.17f, 0.16f, 0.18f));

            void Lamp(string name, Vector3 at, float intensity, Color color, float range, bool shadows)
            {
                var l = new GameObject(name).AddComponent<Light>();
                l.transform.SetParent(stage, false);
                l.transform.localPosition = at;
                l.type = LightType.Point;
                l.range = range;
                l.intensity = intensity;
                l.color = color;
                l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            }
            Lamp("Key", new Vector3(1.2f, 2.6f, 4.2f), 3.2f, new Color(1f, 0.95f, 0.88f), 14f, true);
            Lamp("Front", new Vector3(-0.6f, 1.3f, 4.6f), 2.6f, new Color(0.94f, 0.95f, 1f), 14f, false);
            Lamp("Low", new Vector3(0f, 0.35f, 3.4f), 1.1f, new Color(0.9f, 0.9f, 0.95f), 9f, false);
            Lamp("Rim", new Vector3(-0.8f, 3.2f, -2.2f), 1.8f, new Color(0.85f, 0.85f, 1f), 9f, false);

            var cam = new GameObject("BestiaryCam").AddComponent<Camera>();
            cam.depth = 61f;
            cam.fieldOfView = 28f;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.07f, 0.08f);
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;

            var cl = System.Environment.GetCommandLineArgs();
            int only = System.Array.IndexOf(cl, "-bestonly");
            var wanted = only >= 0 && only + 1 < cl.Length ? cl[only + 1].Split(',') : null;
            var lodTris = new Dictionary<string, (int full, int reduced)>();
            foreach (var (label, build) in BestiaryEntries())
            {
                if (wanted != null && System.Array.FindIndex(wanted, w => label.StartsWith(w)) < 0) continue;
                var holder = new GameObject("Model_" + label).transform;
                holder.SetParent(stage, false);
                HumanoidRig rig = null;
                var clock = System.Diagnostics.Stopwatch.StartNew();
                try { rig = build(holder); }
                catch (System.Exception e) { Debug.LogError("[Bestiary] " + label + " failed: " + e); }
                if (rig == null) { Object.Destroy(holder.gameObject); continue; }
                double buildMs = clock.Elapsed.TotalMilliseconds;
                var parts = new System.Collections.Generic.Dictionary<string, int>();
                foreach (var mf in holder.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null) continue;
                    var n = System.Text.RegularExpressions.Regex.Replace(mf.name, "[0-9LR]+$", "");
                    parts.TryGetValue(n, out int had);
                    parts[n] = had + (int)mf.sharedMesh.GetIndexCount(0) / 3;
                }
                var heavy = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, int>>(parts);
                heavy.Sort((x, y) => y.Value.CompareTo(x.Value));
                clock.Restart();
                MeshKit.MergeRig(rig);
                double mergeMs = clock.Elapsed.TotalMilliseconds;
                var lod = RigLod.Build(rig);
                yield return null;
                while (lod != null && !lod.Ready) yield return null;
                int tris = lod != null ? lod.FullTriangles : 0;
                if (lod != null) lodTris[label] = (lod.FullTriangles, lod.ReducedTriangles);
                var shown = holder.GetComponentsInChildren<Renderer>();
                var mats = new System.Collections.Generic.HashSet<Material>();
                var perPivot = new System.Collections.Generic.Dictionary<string, int>();
                foreach (var r in shown)
                {
                    if (r == null) continue;
                    mats.Add(r.sharedMaterial);
                    var pivot = r.transform.parent != null ? r.transform.parent.name : "-";
                    perPivot.TryGetValue(pivot, out int had);
                    perPivot[pivot] = had + 1;
                }
                var busy = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, int>>(perPivot);
                busy.Sort((x, y) => y.Value.CompareTo(x.Value));
                Debug.Log("[Bestiary] " + label + " tris=" + tris + " lod1=" + (lod != null ? lod.ReducedTriangles : 0) + " renderers=" + shown.Length + " materials=" + mats.Count + " build=" + buildMs.ToString("F1") + "ms merge=" + mergeMs.ToString("F1") + "ms"
                    + " pivots " + string.Join(", ", busy.GetRange(0, Mathf.Min(8, busy.Count)).ConvertAll(kv => kv.Key + " " + kv.Value)) + " heaviest " + string.Join(", ", heavy.GetRange(0, Mathf.Min(40, heavy.Count)).ConvertAll(kv => kv.Key + " " + kv.Value)));
                yield return Views(holder, holder, label, lod, RigViews);
            }
            foreach (var (label, build) in FolkEntries())
            {
                if (wanted != null && System.Array.FindIndex(wanted, w => label.StartsWith(w)) < 0) continue;
                var holder = new GameObject("Model_" + label).transform;
                holder.SetParent(stage, false);
                Transform figure = null;
                try { figure = build(holder); }
                catch (System.Exception e) { Debug.LogError("[Bestiary] " + label + " failed: " + e); }
                if (figure == null) { Object.Destroy(holder.gameObject); continue; }
                foreach (var idle in figure.GetComponentsInChildren<FolkIdle>()) idle.enabled = false;
                yield return null;
                yield return Views(holder, figure, label, null, FolkViews);
            }
            var room = new[] { "foe_Warrior", "foe_Warrior", "foe_Archer", "foe_Archer", "foe_Ghoul", "foe_Brute", "foe_Shieldbearer", "foe_Necromancer" };
            int roomFull = 0, roomReduced = 0;
            bool whole = true;
            foreach (var foe in room)
            {
                if (!lodTris.TryGetValue(foe, out var t)) { whole = false; continue; }
                roomFull += t.full;
                roomReduced += t.reduced;
            }
            if (whole) Debug.Log("[Bestiary] room8 lod0=" + roomFull + " lod1=" + roomReduced + " main thread " + RigLod.MainThreadMs.ToString("F0") + " ms over " + RigLod.Cached + " meshes");
            RenderSettings.fog = fog;
            Object.Destroy(cam.gameObject);
            Object.Destroy(stage.gameObject);

            IEnumerator Views(Transform holder, Transform subject, string label, RigLodSwitch lod, (float yaw, string tag, float top)[] views)
            {
                foreach (var (yaw, tag, top) in views)
                {
                    holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    if (lod != null) lod.Force(tag.StartsWith("lod1") ? RigLodSwitch.Far : RigLodSwitch.Near);
                    yield return null;
                    var head = top < 0.3f ? subject.Find("Neck") : null;
                    var frame = head != null ? head : subject;
                    bool any = false;
                    var b = new Bounds(frame.position, Vector3.zero);
                    foreach (var r in frame.GetComponentsInChildren<Renderer>())
                    {
                        if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || !r.enabled) continue;
                        if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                    }
                    if (!any) continue;
                    float h = b.size.y * (head != null ? 1.25f : top);
                    var focus = new Vector3(b.center.x, b.max.y - h * 0.5f, b.center.z);
                    float span = Mathf.Max(h, Mathf.Max(b.size.x, b.size.z) * 0.62f * top + 0.2f);
                    float dist = span * 0.56f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) + Mathf.Max(b.extents.x, b.extents.z);
                    var from = focus + new Vector3(0f, h * 0.08f, dist);
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(focus - from));
                    cam.enabled = true;
                    yield return new WaitForSeconds(0.25f);
                    yield return Shot(dir, "E_" + label + "_" + tag);
                }
                cam.enabled = false;
                Object.Destroy(holder.gameObject);
                yield return null;
            }
        }

        private static readonly (float yaw, string tag, float top)[] RigViews = { (0f, "front", 1f), (35f, "quarter", 1f), (90f, "side", 1f), (180f, "back", 1f), (20f, "bust", 0.42f), (35f, "lod1", 1f), (150f, "lod1back", 1f) };
        private static readonly (float yaw, string tag, float top)[] FolkViews = { (0f, "front", 1f), (35f, "quarter", 1f), (15f, "face", 0.17f), (-70f, "profile", 0.17f) };

        private static List<(string label, System.Func<Transform, Transform> build)> FolkEntries()
        {
            var list = new List<(string, System.Func<Transform, Transform>)>();
            foreach (World.Props.Folk f in System.Enum.GetValues(typeof(World.Props.Folk)))
            {
                var folk = f;
                list.Add(("folk_" + folk, t => World.Props.Townsfolk(t, t.position, t.position + t.forward * 3f, folk)));
            }
            list.Add(("folk_Silas", t =>
            {
                World.Props.Merchant(t, t.position, t.position + t.forward * 3f, new MeshKit.Batcher());
                var wares = t.Find("SilasWares");
                if (wares != null) Object.Destroy(wares.gameObject);
                return t.Find("Merchant");
            }));
            return list;
        }
    }
}
