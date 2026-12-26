using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private static readonly Vector3 PropStageAt = new Vector3(6000f, -4000f, 0f);

        private IEnumerator PropShowcase(string dir, FirstPersonMotor motor, DungeonDirector dd)
        {
            var stage = new GameObject("PropStage").transform;
            var floor = new Art.MeshKit.Batcher();
            floor.AddBox(PropStageAt + Vector3.down * 0.1f, new Vector3(14f, 0.2f, 14f), Art.Mat.Flagstone);
            floor.Build(stage, "PropFloor", collide: false);
            var cam = new GameObject("PropCam").AddComponent<Camera>();
            cam.transform.SetParent(stage, false);
            cam.depth = 50f;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.03f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.06f);
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.enabled = false;
            Light Lamp(Color c, bool shadows)
            {
                var l = new GameObject("PropLamp").AddComponent<Light>();
                l.transform.SetParent(stage, false);
                l.type = LightType.Point;
                l.color = c;
                l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
                return l;
            }
            var key = Lamp(new Color(1f, 0.88f, 0.74f), true);
            var fill = Lamp(new Color(0.6f, 0.68f, 1f), false);
            var rim = Lamp(new Color(1f, 0.84f, 0.66f), false);
            void Place(Light l, Vector3 at, Vector3 centre, float strength)
            {
                l.transform.position = at;
                float d = Vector3.Distance(at, centre);
                l.range = d * 2.5f;
                l.intensity = strength * d * d / 12f;
            }
            Bounds BoundsOf(Transform t)
            {
                bool any = false;
                var b = new Bounds(t.position, Vector3.one * 0.2f);
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                    if (any) b.Encapsulate(r.bounds); else b = r.bounds;
                    any = true;
                }
                return b;
            }
            IEnumerator Frame(Bounds focus, string name, float yaw, float pitch)
            {
                float lit = Mathf.Max(0.45f, focus.extents.magnitude);
                var look = Quaternion.Euler(pitch, yaw, 0f);
                var flat = Quaternion.Euler(0f, yaw, 0f);
                var c = focus.center;
                Vector3 forward = look * Vector3.forward, right = look * Vector3.right, up = look * Vector3.up;
                float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanH = tanV * cam.aspect, dist = 0.3f;
                for (int k = 0; k < 8; k++)
                {
                    var o = Vector3.Scale(focus.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f));
                    float depth = Vector3.Dot(o, forward);
                    dist = Mathf.Max(dist, Mathf.Abs(Vector3.Dot(o, right)) / tanH - depth, Mathf.Abs(Vector3.Dot(o, up)) / tanV - depth);
                }
                cam.transform.SetPositionAndRotation(c - forward * dist * 1.1f, look);
                Place(key, c + flat * new Vector3(-lit * 2.2f, lit * 2.4f, -lit * 2.4f), c, 9f);
                Place(fill, c + flat * new Vector3(lit * 2.6f, lit * 0.6f, -lit * 2f), c, 3.5f);
                Place(rim, c + flat * new Vector3(lit, lit * 2.2f, lit * 2.6f), c, 7f);
                cam.enabled = true;
                yield return null;
                yield return Shot(dir, name);
                cam.enabled = false;
            }
            Transform Snap(Transform src)
            {
                var holder = new GameObject("PropShot").transform;
                holder.SetParent(stage, false);
                holder.SetPositionAndRotation(PropStageAt, src.rotation);
                holder.localScale = src.lossyScale;
                var twins = new Dictionary<Transform, Transform>();
                foreach (Transform c in src)
                {
                    if (c.GetComponent<NetworkObject>() != null) continue;
                    twins[c] = Instantiate(c.gameObject, holder, false).transform;
                }
                if (src.TryGetComponent<LODGroup>(out var lods))
                {
                    Renderer Twin(Renderer r)
                    {
                        if (r == null || r.transform == src || !r.transform.IsChildOf(src)) return null;
                        var path = new List<int>();
                        var top = r.transform;
                        for (; top.parent != src; top = top.parent) path.Add(top.GetSiblingIndex());
                        if (!twins.TryGetValue(top, out var at)) return null;
                        for (int k = path.Count - 1; k >= 0; k--) at = at.GetChild(path[k]);
                        return at.GetComponent<Renderer>();
                    }
                    var levels = lods.GetLODs();
                    for (int l = 0; l < levels.Length; l++) levels[l].renderers = levels[l].renderers.Select(Twin).Where(r => r != null).ToArray();
                    var group = holder.gameObject.AddComponent<LODGroup>();
                    group.SetLODs(levels);
                    group.RecalculateBounds();
                }
                foreach (var m in holder.GetComponentsInChildren<Art.MergedMesh>(true)) m.Mesh = null;
                foreach (var col in holder.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                foreach (var mb in holder.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                var b = BoundsOf(holder);
                holder.position += Vector3.up * (PropStageAt.y - b.min.y) + (PropStageAt - new Vector3(b.center.x, PropStageAt.y, b.center.z));
                return holder;
            }
            Transform Backing(Transform holder, Vector3 front)
            {
                var b = BoundsOf(holder);
                var f = new Vector3(front.x, 0f, front.z).normalized;
                float back = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(f.x), 0f, Mathf.Abs(f.z))));
                var wall = Art.MeshKit.Part(stage, "PropWall", Art.MeshKit.Box(new Vector3(5f, 5f, 0.4f)), Art.Mat.StoneWall,
                    new Vector3(b.center.x, PropStageAt.y + 2.5f, b.center.z) - f * (back + 0.2f), Quaternion.LookRotation(f).eulerAngles);
                return wall.transform;
            }
            float Yaw(Vector3 front, float offset)
            {
                var v = -new Vector3(front.x, 0f, front.z);
                return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg + offset;
            }
            IEnumerator Shoot(Transform src, Vector3 front, string name, bool wall = false, System.Action<Transform> pose = null)
            {
                var localFront = Quaternion.Inverse(src.rotation) * front;
                var holder = Snap(src);
                foreach (var t in holder.GetComponentsInChildren<Transform>(true))
                    if (t.name == "BannerRing" || t.name == "Beacon") t.gameObject.SetActive(false);
                if (pose != null) pose(holder);
                var f = holder.rotation * localFront;
                var backing = wall ? Backing(holder, f) : null;
                yield return new WaitForSeconds(0.25f);
                var at = BoundsOf(holder);
                var farOnly = new HashSet<Renderer>();
                foreach (var group in holder.GetComponentsInChildren<LODGroup>())
                {
                    var levels = group.GetLODs();
                    for (int l = 1; l < levels.Length; l++) foreach (var r in levels[l].renderers) farOnly.Add(r);
                    foreach (var r in levels[0].renderers) farOnly.Remove(r);
                }
                int Tris(IEnumerable<Renderer> set) => set.Sum(r => r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0);
                var drawn = holder.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) && !farOnly.Contains(r)).ToList();
                var far = holder.GetComponentsInChildren<LODGroup>().SelectMany(g => g.GetLODs().Last().renderers).Where(r => r != null).Distinct().ToList();
                Debug.Log("[Gallery] tris " + name + " " + Tris(drawn) + " renderers " + drawn.Count + " materials " + drawn.SelectMany(r => r.sharedMaterials).Distinct().Count()
                    + (far.Count > 0 ? " far " + Tris(far) : ""));
                yield return Frame(at, "D_" + name + "_a", Yaw(f, 32f), 16f);
                yield return Frame(at, "D_" + name + "_b", Yaw(f, -48f), 30f);
                Destroy(holder.gameObject);
                if (backing != null) Destroy(backing.gameObject);
            }
            IEnumerator InSitu(Transform door, Vector3 front, string name)
            {
                var b = BoundsOf(door);
                b.Expand(new Vector3(0.6f, 0.8f, 0.6f));
                var f = new Vector3(front.x, 0f, front.z).normalized;
                foreach (float offset in new[] { 18f, -18f, 0f })
                {
                    var look = Quaternion.Euler(12f, Yaw(f, offset), 0f);
                    var eye = b.center - look * Vector3.forward * 6.5f;
                    if (Physics.Linecast(eye, door.position + Vector3.up * 1.5f + f * 0.4f, out _, ~0, QueryTriggerInteraction.Ignore)) continue;
                    cam.fieldOfView = 55f;
                    yield return Frame(b, "D_" + name, Yaw(f, offset), 12f);
                    cam.fieldOfView = 30f;
                    yield break;
                }
                Debug.Log("[Gallery] no clear view of " + name);
            }
            void Gone(NetworkBehaviour nb)
            {
                if (nb != null && nb.NetworkObject != null && nb.NetworkObject.IsSpawned) nb.NetworkObject.Despawn(true);
            }

            dd.ServerDebugStartFloor(1);
            yield return new WaitForSeconds(5f);
            foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) foe.ServerStun(300f);
            var here = motor.transform.position + Flat3(motor.transform.forward).normalized * 4f;

            foreach (var kind in new[] { KeyKind.None, KeyKind.Bone, KeyKind.Iron, KeyKind.Gilded })
            {
                var chest = dd.ServerDebugChest(here, Quaternion.identity);
                if (chest == null) break;
                if (kind != KeyKind.None) chest.ServerSetLock(kind);
                yield return new WaitForSeconds(0.4f);
                yield return Shoot(chest.transform, chest.transform.forward, "chest_" + kind);
                if (kind == KeyKind.None)
                    yield return Shoot(chest.transform, chest.transform.forward, "chest_open", pose: h =>
                    {
                        var lid = h.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.StartsWith("LidHinge"));
                        if (lid != null) lid.localRotation = Quaternion.Euler(-110f, 0f, 0f);
                    });
                Gone(chest);
            }

            var gate = dd.ServerDebugGate(here, here + Vector3.forward * 6f);
            if (gate != null)
            {
                yield return new WaitForSeconds(1.6f);
                yield return Shoot(gate.transform, gate.transform.forward, "portcullis");
                Gone(gate);
            }

            var chandelier = dd.ServerDebugChandelier(here + Vector3.right * 2f + Vector3.up * 1.4f, here + Vector3.up * 3.2f);
            if (chandelier != null)
            {
                yield return new WaitForSeconds(0.6f);
                yield return Shoot(chandelier.transform, Vector3.forward, "chandelier");
                yield return Shoot(chandelier.transform, Vector3.forward, "chandelier_wheel", pose: h =>
                {
                    foreach (Transform t in h) if (!t.name.StartsWith("ChandelierWheel")) t.gameObject.SetActive(false);
                    foreach (var t in h.GetComponentsInChildren<Transform>(true)) if (t.name == "Chain") t.gameObject.SetActive(false);
                });
                Gone(chandelier);
            }

            var vigil = dd.ServerDebugVigil(here);
            if (vigil != null && vigil.Count > 0)
            {
                yield return new WaitForSeconds(0.6f);
                yield return Shoot(vigil[0].transform, vigil[0].transform.forward, "vigil_candle");
                foreach (var v in vigil) Gone(v);
            }

            var plate = dd.ServerDebugSpawnPlate(here);
            if (plate != null)
            {
                yield return new WaitForSeconds(0.4f);
                yield return Shoot(plate.transform, plate.transform.forward, "spike_plate");
                Gone(plate);
            }

            foreach (Breakable.Kind kind in System.Enum.GetValues(typeof(Breakable.Kind)))
            {
                var b = dd.ServerDebugBreakable(kind, here);
                if (b == null) continue;
                yield return new WaitForSeconds(0.4f);
                yield return Shoot(b.transform, b.transform.forward, "breakable_" + kind, wall: kind == Breakable.Kind.WarBanner);
                Gone(b);
            }

            foreach (SideShrine.Kind kind in System.Enum.GetValues(typeof(SideShrine.Kind)))
            {
                var s = dd.ServerDebugShrine(kind, here);
                if (s == null) continue;
                yield return new WaitForSeconds(0.5f);
                yield return Shoot(s.transform, s.transform.forward, "sideshrine_" + kind);
                Gone(s);
            }

            var jetRoot = new GameObject("JetShot").transform;
            jetRoot.position = Vector3.zero;
            var jetBatch = new Art.MeshKit.Batcher();
            float half = DungeonLayout.CorridorWidth / 2f;
            foreach (float sx in new[] { -1f, 1f }) jetBatch.AddBox(jetRoot.position + Vector3.right * sx * (half + 0.2f) + Vector3.up * 1.6f, new Vector3(0.4f, 3.2f, 3f), Art.Mat.StoneWall);
            jetBatch.AddBox(jetRoot.position + Vector3.down * 0.1f, new Vector3(DungeonLayout.CorridorWidth + 0.8f, 0.2f, 3f), Art.Mat.Flagstone);
            FlameJet.Build(jetRoot, new DungeonLayout.FlameTrap { At = jetRoot.position, Across = Vector3.right, Phase = 0 }, jetBatch);
            jetBatch.Build(jetRoot, "JetStatic", collide: false);
            for (float t = 0f; t < 3f && !FlameJet.Lit(0, Pendulum.Clock); t += 0.05f) yield return new WaitForSeconds(0.05f);
            yield return Shoot(jetRoot, Vector3.forward, "flame_jet");
            Destroy(jetRoot.gameObject);

            foreach (var (name, build) in new (string, System.Action<Art.MeshKit.Batcher>)[]
            {
                ("kite_shield", b => DungeonBuilder.LeanArm(b, Vector3.zero, 0)),
                ("laid_table", b => DungeonBuilder.LayTable(b, Vector3.zero, 0f, Vector3.back, Vector3.right, 30f)),
                ("reading_table", b => DungeonBuilder.ReadingTable(b, Vector3.zero, true, 12f)),
            })
            {
                var piece = new GameObject("FurnitureShot").transform;
                var pieceBatch = new Art.MeshKit.Batcher();
                build(pieceBatch);
                pieceBatch.Build(piece, "Furniture", collide: false);
                yield return Shoot(piece, Vector3.back, name);
                Destroy(piece.gameObject);
            }

            foreach (Centrepieces.Kind kind in System.Enum.GetValues(typeof(Centrepieces.Kind)))
            {
                if (kind == Centrepieces.Kind.None) continue;
                var middle = new GameObject("CentreShot").transform;
                middle.position = Vector3.zero;
                if (!BuildCentre(middle, kind))
                {
                    Destroy(middle.gameObject);
                    continue;
                }
                yield return Shoot(middle, Vector3.forward, "centre_" + kind);
                Destroy(middle.gameObject);
            }

            dd.ServerDebugPrisoner(here + Vector3.right * 3f, Quaternion.identity);
            dd.ServerSpawnOil(here - Vector3.right * 3f, false, 0);
            yield return new WaitForSeconds(0.8f);
            var shot = new HashSet<string>();
            foreach (int depth in new[] { 1, 0, 2, 4, 6, 8, 3, 5, 7 })
            {
                if (depth != 1)
                {
                    dd.ServerDebugStartFloor(depth);
                    yield return new WaitForSeconds(5f);
                }
                var finds = new List<(string name, Transform t, Vector3 front, bool wall)>();
                void Add<T>(string name, System.Func<T, Vector3> front, bool wall = false, System.Func<T, bool> pick = null) where T : Component
                {
                    if (shot.Contains(name)) return;
                    var found = FindObjectsByType<T>(FindObjectsSortMode.InstanceID).FirstOrDefault(c => c != null && c.transform.childCount > 0 && (pick == null || pick(c)));
                    if (found != null) finds.Add((name, found.transform, front(found), wall));
                }
                string act = "_act" + DungeonDirector.Act(depth);
                Add<SwingDoor>("door" + act, d => d.transform.Find("Frame") != null ? d.transform.Find("Frame").forward : Vector3.forward);
                Add<Torch>("torch" + act, t => t.transform.forward, true, t => t.name == "Torch");
                var theme = DungeonTheme.ForDepth(depth);
                bool Lit(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.03f;
                Add<Torch>("brazier" + act, t => t.transform.forward, false, t => t.name == "Brazier" && t.Light != null && (Lit(t.Light.color, theme.BrazierColor) || Lit(t.Light.color, theme.TorchColor)));
                Add<Lever>("lever", l => l.transform.forward, true);
                Add<HearthBrazier>("hearth", h => h.transform.forward);
                Add<Shrine>("shrine", s => s.transform.forward);
                Add<Sarcophagus>("sarcophagus", s => s.transform.forward);
                var caged = shot.Contains("prisoner_cage") ? null : FindObjectsByType<PrisonerCage>(FindObjectsSortMode.InstanceID).FirstOrDefault(c => c != null);
                var cageArt = caged != null ? FindObjectsByType<Transform>(FindObjectsSortMode.InstanceID).FirstOrDefault(t => t.name == "PrisonCage" && t.parent == null && (t.position - caged.transform.position).sqrMagnitude < 0.5f) : null;
                if (caged != null && cageArt != null)
                {
                    var both = new GameObject("PrisonerShot").transform;
                    both.SetPositionAndRotation(caged.transform.position, caged.transform.rotation);
                    foreach (Transform c in caged.transform) if (c.GetComponent<NetworkObject>() == null) Instantiate(c.gameObject, both, true);
                    Instantiate(cageArt.gameObject, both, true);
                    Debug.Log("[Gallery] tris prisoner_cage_bars " + cageArt.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh != null).Sum(m => m.sharedMesh.triangles.Length / 3));
                    shot.Add("prisoner_cage");
                    yield return Shoot(both, both.forward, "prisoner_cage");
                    Destroy(both.gameObject);
                }
                Add<MysteryCoffer>("mystery_coffer", c => c.transform.forward);
                Add<Reliquary>("reliquary", r => r.transform.forward);
                Add<Triptych>("triptych", r => r.transform.forward);
                Add<SpikeTrap>("spike_trap", s => s.transform.forward);
                Add<Pendulum>("pendulum", p => p.transform.right);
                Add<OilSlick>("oil_slick", o => o.transform.forward);
                Add<CrumbleFloor>("crumble_floor", c => c.transform.forward);
                foreach (var f in finds)
                {
                    if (f.t == null || !shot.Add(f.name)) continue;
                    yield return Shoot(f.t, f.front, f.name, f.wall);
                    if (f.name.StartsWith("door")) yield return InSitu(f.t, f.front, f.name + "_room");
                }
            }
            Debug.Log("[Gallery] props: " + string.Join(", ", shot));
            Destroy(stage.gameObject);
            dd.ServerDebugCamp();
            yield return new WaitForSeconds(3f);
        }

        private static bool BuildCentre(Transform root, Centrepieces.Kind kind)
        {
            var batch = new Art.MeshKit.Batcher();
            var room = new DungeonLayout.Room { Center = root.position, Size = new Vector2(20f, 20f), Height = 8f, Kind = RoomKind.Combat };
            try
            {
                Centrepieces.Build(room, kind, batch, root, new System.Random(17));
            }
            catch (System.Exception e)
            {
                Debug.Log("[Gallery] centrepiece " + kind + " skipped: " + e.Message);
                return false;
            }
            batch.Build(root, "Centre", collide: false);
            return true;
        }
    }
}
