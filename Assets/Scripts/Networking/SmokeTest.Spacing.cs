using System.Collections;
using System.Collections.Generic;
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
        private enum SpaceRole { Solid, Point, Enemy, Mounted }

        private sealed class SpaceThing
        {
            public string Name;
            public Transform Root;
            public SpaceRole Role;
            public readonly List<Collider> Body = new List<Collider>();
            public Bounds Box;
        }

        public readonly struct SpaceFault
        {
            public readonly string What;
            public readonly Vector3 At;
            public readonly bool Foe, Devil;
            public SpaceFault(string what, Vector3 at, bool foe = false, bool devil = false) { What = what; At = at; Foe = foe; Devil = devil; }
        }

        private const float SpaceTallest = 1.6f, SpacePieceSlack = 0.04f, SpaceLookShrink = 0.08f;
        private static readonly Vector3 ChestBody = new Vector3(0.5f, 0.38f, 0.32f);
        private static readonly Collider[] spaceHits = new Collider[64];
        private static readonly RaycastHit[] spaceRays = new RaycastHit[16];

        private static readonly HashSet<string> SpacePassive = new HashSet<string>
        {
            "SpikeTrap", "CrumbleFloor", "Portcullis", "CrackedWall", "OilSlick", "OathPlates", "CellarHatch", "Tallyman",
            "Phoenix", "Chandelier", "NetworkPlayer", "DungeonDirector", "TrainingDummy", "RangeTarget", "CampCat", "CampFolk"
        };

        private static readonly HashSet<string> SpaceDevils = new HashSet<string> { "ImpBrain", "FiendBrain", "SundererBrain", "TormentorBrain" };

        private static readonly HashSet<string> SpaceMounted = new HashSet<string>
        {
            "Lever", "SluiceWheel", "BountyNotice", "EmberRift", "LurkerBrain", "Gong", "Breakable.Rubble", "Breakable.Masonry"
        };

        private static readonly HashSet<string> SpacePoints = new HashSet<string>
        {
            "LootDrop", "GearDrop", "QuestTrinket", "QuestCargo", "HandTorch", "SoulSkull", "ScaleWeight", "ShaftCat", "StatDraught"
        };

        private static string SpaceName(NetworkObject no)
        {
            if (no.TryGetComponent<Breakable>(out var b)) return "Breakable." + b.Type.Value;
            if (no.TryGetComponent<EnemyBrain>(out var e)) return e.GetType().Name;
            if (no.TryGetComponent<Interactable>(out var i)) return i.GetType().Name;
            foreach (var nb in no.GetComponents<NetworkBehaviour>())
            {
                if (nb is Combat.Health || nb is Unity.Netcode.Components.NetworkTransform) continue;
                return nb.GetType().Name;
            }
            return no.name.Replace("(Clone)", "");
        }

        private static List<SpaceThing> SpaceGather(Dictionary<Collider, SpaceThing> owners)
        {
            var list = new List<SpaceThing>();
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.SpawnManager == null) return list;
            foreach (var no in nm.SpawnManager.SpawnedObjectsList)
            {
                if (no == null || !no.isActiveAndEnabled) continue;
                if (no.TryGetComponent<BossBrain>(out _)) continue;
                if (no.TryGetComponent<EnemyBrain>(out var brain) && brain.IsDead) continue;
                string name = SpaceName(no);
                if (SpacePassive.Contains(name)) continue;
                var t = new SpaceThing { Name = name, Root = no.transform };
                t.Role = brain != null && !(brain is LurkerBrain) ? SpaceRole.Enemy : SpaceMounted.Contains(name) ? SpaceRole.Mounted : SpacePoints.Contains(name) ? SpaceRole.Point : SpaceRole.Solid;
                bool any = false;
                foreach (var c in no.GetComponentsInChildren<Collider>())
                {
                    if (!c.enabled || c.isTrigger) continue;
                    if (c.GetComponentInParent<NetworkObject>() != no) continue;
                    t.Body.Add(c);
                    owners[c] = t;
                    t.Box = any ? Encapsulate(t.Box, c.bounds) : c.bounds;
                    any = true;
                }
                if (!any)
                {
                    foreach (var r in no.GetComponentsInChildren<MeshRenderer>())
                    {
                        if (!r.enabled) continue;
                        t.Box = any ? Encapsulate(t.Box, r.bounds) : r.bounds;
                        any = true;
                    }
                    if (!any) t.Box = new Bounds(no.transform.position + Vector3.up * 0.25f, Vector3.one * 0.2f);
                    if (t.Role == SpaceRole.Solid && t.Box.size.y < 0.3f) t.Role = SpaceRole.Point;
                    if (t.Box.size.y > SpaceTallest) t.Box = new Bounds(new Vector3(t.Box.center.x, t.Box.min.y + SpaceTallest / 2f, t.Box.center.z), new Vector3(t.Box.size.x, SpaceTallest, t.Box.size.z));
                }
                list.Add(t);
            }
            return list;
        }

        private static Bounds Encapsulate(Bounds a, Bounds b) { a.Encapsulate(b); return a; }

        private static bool SpaceLook(Transform root, out Props.Footprint body)
        {
            var frame = Matrix4x4.TRS(root.position, Quaternion.Euler(0f, root.eulerAngles.y, 0f), Vector3.one).inverse;
            var look = new Bounds();
            bool any = false;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh.bounds;
                if (mesh.size.y < 0.02f) continue;
                var m = frame * mf.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var w = m.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f)));
                    if (any) look.Encapsulate(w);
                    else { look = new Bounds(w, Vector3.zero); any = true; }
                }
            }
            var face = Quaternion.Euler(0f, root.eulerAngles.y, 0f);
            var centre = root.position + face * new Vector3(look.center.x, 0f, look.center.z);
            centre.y = root.position.y + look.min.y;
            body = new Props.Footprint { At = centre, Half = new Vector2(Mathf.Max(0f, look.extents.x - SpaceLookShrink), Mathf.Max(0f, look.extents.z - SpaceLookShrink)), Yaw = face.eulerAngles.y, Height = look.size.y };
            return any;
        }

        private static int SpaceCore(Collider c, float shrink)
        {
            const float lift = 0.22f;
            switch (c)
            {
                case BoxCollider box:
                {
                    var tr = box.transform;
                    var size = Vector3.Scale(box.size, tr.lossyScale);
                    size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
                    if (size.y < lift * 2f) return 0;
                    var half = new Vector3(size.x * shrink, (size.y - lift) / 2f - 0.04f, size.z * shrink);
                    var centre = tr.TransformPoint(box.center) + Vector3.up * (lift / 2f);
                    return Physics.OverlapBoxNonAlloc(centre, half, spaceHits, tr.rotation, ~0, QueryTriggerInteraction.Ignore);
                }
                case CapsuleCollider cap:
                {
                    var tr = cap.transform;
                    var s = tr.lossyScale;
                    float r = cap.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
                    float h = cap.height * Mathf.Abs(s.y);
                    if (h < lift * 2f) return 0;
                    var centre = tr.TransformPoint(cap.center);
                    float core = r * shrink * 2f;
                    var bottom = centre + Vector3.up * (-h / 2f + lift + core);
                    var top = centre + Vector3.up * Mathf.Max(-h / 2f + lift + core, h / 2f - core);
                    return Physics.OverlapCapsuleNonAlloc(bottom, top, core, spaceHits, ~0, QueryTriggerInteraction.Ignore);
                }
                case CharacterController cc:
                {
                    var tr = cc.transform;
                    var centre = tr.TransformPoint(cc.center);
                    float core = cc.radius * shrink * 2f;
                    var bottom = centre + Vector3.up * (-cc.height / 2f + lift + core);
                    var top = centre + Vector3.up * Mathf.Max(-cc.height / 2f + lift + core, cc.height / 2f - core);
                    return Physics.OverlapCapsuleNonAlloc(bottom, top, core, spaceHits, ~0, QueryTriggerInteraction.Ignore);
                }
                default:
                {
                    var b = c.bounds;
                    if (b.size.y < lift * 2f) return 0;
                    var half = new Vector3(b.extents.x * shrink * 2f, (b.size.y - lift) / 2f - 0.04f, b.extents.z * shrink * 2f);
                    return Physics.OverlapBoxNonAlloc(b.center + Vector3.up * (lift / 2f), half, spaceHits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                }
            }
        }

        private static int SpaceBoxCore(Bounds b)
        {
            if (b.size.y < 0.5f) return 0;
            var half = new Vector3(b.extents.x * 0.72f, (b.size.y - 0.22f) / 2f - 0.04f, b.extents.z * 0.72f);
            return Physics.OverlapBoxNonAlloc(b.center + Vector3.up * 0.11f, half, spaceHits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        }

        private static bool CoresMeet(Bounds a, Bounds b)
        {
            if (a.min.y + 0.22f >= b.max.y || b.min.y + 0.22f >= a.max.y) return false;
            return Mathf.Abs(a.center.x - b.center.x) < (a.extents.x + b.extents.x) * 0.72f && Mathf.Abs(a.center.z - b.center.z) < (a.extents.z + b.extents.z) * 0.72f;
        }

        private static bool Stale(Collider c)
        {
            var no = c.GetComponentInParent<NetworkObject>();
            return no != null && !no.IsSpawned;
        }

        private static string GeometryName(Collider c)
        {
            var t = c.transform;
            return t.parent != null && t.parent.parent != null ? t.parent.name + "/" + t.name : t.name;
        }

        public static List<SpaceFault> SpacingScan()
        {
            Physics.SyncTransforms();
            var faults = new List<SpaceFault>();
            var owners = new Dictionary<Collider, SpaceThing>();
            var things = SpaceGather(owners);
            var pairs = new HashSet<long>();

            void Pair(SpaceThing a, SpaceThing b, Vector3 at)
            {
                int ia = a.Root.GetInstanceID(), ib = b.Root.GetInstanceID();
                long key = ia < ib ? ((long)ia << 32) ^ (uint)ib : ((long)ib << 32) ^ (uint)ia;
                if (pairs.Add(key)) faults.Add(new SpaceFault(a.Name + " inside " + b.Name, at, a.Role == SpaceRole.Enemy || b.Role == SpaceRole.Enemy));
            }

            for (int i = 0; i < things.Count; i++)
                for (int j = i + 1; j < things.Count; j++)
                {
                    var a = things[i];
                    var b = things[j];
                    if (a.Body.Count > 0 && b.Body.Count > 0) continue;
                    if (a.Role == SpaceRole.Point || b.Role == SpaceRole.Point || a.Role == SpaceRole.Enemy || b.Role == SpaceRole.Enemy) continue;
                    if (CoresMeet(a.Box, b.Box)) Pair(a, b, a.Root.position);
                }

            foreach (var t in things)
            {
                var at = t.Root.position;
                if (t.Role == SpaceRole.Point)
                {
                    int n = Physics.OverlapSphereNonAlloc(at + Vector3.up * 0.3f, 0.1f, spaceHits, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++)
                    {
                        var h = spaceHits[i];
                        if (h == null || h.transform.IsChildOf(t.Root) || h.GetComponentInParent<NetworkPlayer>() != null || Stale(h)) continue;
                        if (owners.TryGetValue(h, out var other)) { if (other.Role != SpaceRole.Enemy) Pair(t, other, at); }
                        else if (h.GetComponentInParent<NetworkObject>() == null) { faults.Add(new SpaceFault(t.Name + " inside " + GeometryName(h), at)); break; }
                    }
                    continue;
                }

                bool inGeometry = false;
                int queries = t.Body.Count > 0 ? t.Body.Count : 1;
                for (int q = 0; q < queries; q++)
                {
                    int n = t.Body.Count > 0 ? SpaceCore(t.Body[q], t.Role == SpaceRole.Enemy ? 0.3f : 0.36f) : SpaceBoxCore(t.Box);
                    for (int i = 0; i < n; i++)
                    {
                        var h = spaceHits[i];
                        if (h == null || h.transform.IsChildOf(t.Root) || h.GetComponentInParent<NetworkPlayer>() != null || Stale(h)) continue;
                        if (owners.TryGetValue(h, out var other))
                        {
                            if (other == t || other.Role == SpaceRole.Point) continue;
                            Pair(t, other, at);
                        }
                        else if (h.GetComponentInParent<NetworkObject>() is NetworkObject no)
                        {
                            string nn = SpaceName(no);
                            if (nn == "NetworkPlayer" || nn == "DungeonDirector" || no.TryGetComponent<BossBrain>(out _)) continue;
                            if (pairs.Add(((long)t.Root.GetInstanceID() << 32) ^ (uint)no.GetInstanceID())) faults.Add(new SpaceFault(t.Name + " inside " + nn, at, t.Role == SpaceRole.Enemy || no.TryGetComponent<EnemyBrain>(out _)));
                        }
                        else if (t.Role != SpaceRole.Mounted && !inGeometry)
                        {
                            inGeometry = true;
                            faults.Add(new SpaceFault(t.Name + " inside " + GeometryName(h), at, t.Role == SpaceRole.Enemy));
                        }
                    }
                }

                if (t.Role == SpaceRole.Mounted) continue;
                var foot = new Vector3(t.Box.center.x, t.Box.min.y + 0.3f, t.Box.center.z);
                bool ground = false;
                int rays = Physics.RaycastNonAlloc(foot, Vector3.down, spaceRays, 0.9f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < rays && !ground; i++) ground = spaceRays[i].collider != null && !spaceRays[i].collider.transform.IsChildOf(t.Root);
                if (!ground) faults.Add(new SpaceFault(t.Name + " over the void", at, t.Role == SpaceRole.Enemy));
                var room = Occupancy.RoomOf(at);
                if (DungeonDirector.InLava(at) || (room != null && DungeonLayout.InLavaPool(room, at))) faults.Add(new SpaceFault(t.Name + " in lava", at, t.Role == SpaceRole.Enemy, SpaceDevils.Contains(t.Name)));
                if (t.Role == SpaceRole.Solid && room != null && DungeonLayout.NearDoor(room, at, 1.5f)) faults.Add(new SpaceFault(t.Name + " in a doorway", at));
            }
            var pieces = Occupancy.Pieces;
            for (int i = 0; i < pieces.Count; i++)
                for (int j = i + 1; j < pieces.Count; j++)
                    if (Occupancy.ClusterOf(i) != Occupancy.ClusterOf(j) && Props.Overlap(pieces[i], pieces[j], SpacePieceSlack)) faults.Add(new SpaceFault(pieces[i].What + " inside " + pieces[j].What, pieces[i].At));
            foreach (var t in things)
            {
                if (t.Role != SpaceRole.Solid) continue;
                if (!SpaceLook(t.Root, out var body)) continue;
                var root = t.Root.position;
                foreach (var piece in pieces)
                {
                    if (new Vector2(piece.At.x - root.x, piece.At.z - root.z).sqrMagnitude < 0.0025f) continue;
                    if (Props.Overlap(body, piece, SpacePieceSlack)) { faults.Add(new SpaceFault(t.Name + " inside " + piece.What, root)); break; }
                }
            }
            foreach (var thing in Interactable.All)
            {
                if (!(thing is Chest chest) || !chest.IsSpawned) continue;
                var tr = chest.transform;
                int n = Physics.OverlapBoxNonAlloc(tr.position + Vector3.up * 0.6f, ChestBody, spaceHits, tr.rotation, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var h = spaceHits[i];
                    if (h == null || h.transform.IsChildOf(tr) || Stale(h) || h.GetComponentInParent<Combat.Health>() != null || h.GetComponentInParent<Interactable>() != null || h.GetComponentInParent<CharacterController>() != null) continue;
                    faults.Add(new SpaceFault("Chest against " + GeometryName(h), tr.position));
                    break;
                }
            }
            return faults;
        }

        private static string SpaceWhere(Vector3 at)
        {
            var room = Occupancy.RoomOf(at, 0.5f);
            return room == null ? "corridor" : "room " + room.Id + " " + room.Kind + (room.Feature != RoomFeature.None ? "/" + room.Feature : "") + (room.Under ? " under" : "");
        }

        private static string SpaceSummary(List<SpaceFault> faults, int max)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < faults.Count && i < max; i++)
            {
                if (i > 0) sb.Append("; ");
                var f = faults[i];
                sb.Append(f.What).Append(" @").Append(f.At.x.ToString("F1")).Append(',').Append(f.At.z.ToString("F1")).Append(' ').Append(SpaceWhere(f.At));
            }
            if (faults.Count > max) sb.Append("; +").Append(faults.Count - max).Append(" more");
            return sb.ToString();
        }

        private static IEnumerator SpaceFloor(DungeonDirector dd, int depth, int seed, List<SpaceFault> atSpawn = null)
        {
            int was = DungeonDirector.ForcedSeed;
            DungeonDirector.ForcedSeed = seed;
            Random.InitState(seed);
            dd.ServerDebugStartFloor(depth);
            DungeonDirector.ForcedSeed = was;
            atSpawn?.AddRange(SpacingScan().FindAll(f => f.Foe && !f.Devil));
            yield return null;
            yield return null;
            yield return new WaitForSeconds(0.3f);
        }

        private static readonly (int Depth, int Seed)[] SpaceSmokeFloors = { (1, 51017), (4, 51044), (6, 51066), (8, 51088) };

        private IEnumerator SpaceSmoke(DungeonDirector dd, System.Action<int, string> done)
        {
            int total = 0;
            string why = "";
            foreach (var (depth, seed) in SpaceSmokeFloors)
            {
                var faults = new List<SpaceFault>();
                yield return SpaceFloor(dd, depth, seed, faults);
                faults.AddRange(SpacingScan().FindAll(f => !f.Foe));
                total += faults.Count;
                why += "floor " + (depth + 1) + ": " + faults.Count + (faults.Count > 0 ? " (" + SpaceSummary(faults, 4) + ")" : "") + ", ";
            }
            done(total, why);
        }

        private IEnumerator SpacingChecks(DungeonDirector dd)
        {
            int depthWas = Mathf.Max(0, dd.Floor.Value.y);
            yield return SpaceSmoke(dd, (total, why) => Log("no overlaps", why + "placed chests, props, shrines, loot and freshly spawned foes keep clear of each other, walls, doors and lava", total == 0));
            dd.ServerDebugStartFloor(depthWas);
            yield return new WaitForSeconds(2.5f);
        }

        private const int SpaceClearShots = 10;

        private static IEnumerator SpaceLookAt(FirstPersonMotor motor, Light lamp, Vector3 c, float back, float pitch)
        {
            var at = c + Vector3.back * back;
            for (int k = 0; k < 8; k++)
            {
                var cand = c + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * back;
                cand.y = c.y;
                if (Physics.Linecast(c + Vector3.up * 0.8f, cand + Vector3.up * 1.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(cand + Vector3.up * 1f, Vector3.down, out var floor, 2.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.CheckCapsule(floor.point + Vector3.up * 0.6f, floor.point + Vector3.up * 1.6f, 0.4f, ~0, QueryTriggerInteraction.Ignore) || !Occupancy.Free(floor.point, 0.4f, Occupancy.Rule.Things)) continue;
                at = floor.point;
                break;
            }
            motor.Teleport(at + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(c - at).sqrMagnitude > 0.01f ? Flat3(c - at) : Vector3.forward));
            motor.SetPitch(pitch);
            lamp.transform.position = at + Vector3.up * 2.4f;
            yield return new WaitForSeconds(0.6f);
        }

        private IEnumerator SpacingShots(string dir, FirstPersonMotor motor, DungeonDirector dd)
        {
            var lamp = new GameObject("SpaceLamp").AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 12f;
            lamp.intensity = 2.4f;
            lamp.color = new Color(1f, 0.92f, 0.8f);
            int shots = 0, all = 0, born = 0, clear = 0, refusedAll = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int depth = 0; depth < DungeonDirector.FloorsPerRun; depth++)
                {
                    int seed = 9100 + pass * 100 + depth;
                    DungeonDirector.TestMode = pass == 0;
                    var spawn = new List<SpaceFault>();
                    yield return SpaceFloor(dd, depth, seed, spawn);
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (e != null && e.IsSpawned && !e.IsDead) e.ServerStun(60f);
                    var settled = SpacingScan();
                    all += settled.Count;
                    born += spawn.Count;
                    string label = (depth + 1) + (pass == 0 ? " test" : " live") + " seed " + seed + ": ";
                    Debug.Log("[Gallery] overlaps floor " + label + settled.Count + (settled.Count > 0 ? " - " + SpaceSummary(settled, 60) : ""));
                    Debug.Log("[Gallery] spawn overlaps floor " + label + spawn.Count + (spawn.Count > 0 ? " - " + SpaceSummary(spawn, 60) : ""));
                    var refused = Occupancy.Refused;
                    refusedAll += refused.Count;
                    var sb = new System.Text.StringBuilder();
                    for (int i = 0; i < refused.Count && i < 40; i++)
                        sb.Append(i > 0 ? "; " : "").Append(refused[i].Piece.What).Append(" vs ").Append(refused[i].Against).Append(" @").Append(refused[i].Piece.At.x.ToString("F1")).Append(',').Append(refused[i].Piece.At.z.ToString("F1")).Append(' ').Append(SpaceWhere(refused[i].Piece.At));
                    Debug.Log("[Gallery] dressing refused floor " + label + refused.Count + (refused.Count > 0 ? " - " + sb : ""));
                    var faults = new List<SpaceFault>(spawn);
                    faults.AddRange(settled.FindAll(f => !f.Foe));
                    for (int i = 0; i < faults.Count && i < 2 && shots < 16; i++)
                    {
                        yield return SpaceLookAt(motor, lamp, faults[i].At, 3f, 28f);
                        yield return Shot(dir, "O_f" + (depth + 1) + "_" + seed + "_" + i + "_" + faults[i].What.Replace(" ", "_").Replace("/", "-"));
                        shots++;
                    }
                    if (DungeonDirector.Act(depth) != 0) continue;
                    var seen = new HashSet<int>();
                    for (int i = 0; i < refused.Count && clear < SpaceClearShots; i++)
                    {
                        var room = Occupancy.RoomOf(refused[i].Piece.At, 0.5f);
                        if (room == null || !seen.Add(room.Id) || seen.Count > 2) continue;
                        yield return SpaceLookAt(motor, lamp, refused[i].Piece.At + Vector3.up * 0.4f, 3.4f, 18f);
                        yield return Shot(dir, "O_clear_f" + (depth + 1) + "_" + seed + "_room" + room.Id + "_" + refused[i].Piece.What.Replace(" ", "_") + "_vs_" + refused[i].Against.Replace(" ", "_"));
                        clear++;
                    }
                    foreach (var room in DungeonDirector.Layout.Rooms)
                    {
                        if (room.Feature != RoomFeature.Crypt || clear >= SpaceClearShots) continue;
                        foreach (var spot in room.FeatureSpots)
                        {
                            yield return SpaceLookAt(motor, lamp, spot + Vector3.up * 0.4f, 3.6f, 20f);
                            yield return Shot(dir, "O_crypt_f" + (depth + 1) + "_" + seed + "_room" + room.Id);
                            clear++;
                            break;
                        }
                    }
                }
            DungeonDirector.TestMode = true;
            dd.ServerDebugCamp();
            yield return new WaitForSeconds(3f);
            var camp = SpacingScan();
            all += camp.Count;
            Debug.Log("[Gallery] overlaps camp: " + camp.Count + (camp.Count > 0 ? " - " + SpaceSummary(camp, 60) : ""));
            Debug.Log("[Gallery] overlaps total: " + all);
            Debug.Log("[Gallery] spawn overlaps total: " + born);
            Debug.Log("[Gallery] dressing refused total: " + refusedAll);
            bool hubs = Centrepieces.Off;
            Centrepieces.Off = true;
            yield return SpaceSmoke(dd, (total, why) => Debug.Log("[Gallery] overlaps smoke floors: " + total + " - " + why));
            Centrepieces.Off = hubs;
            motor.SetPitch(0f);
            Destroy(lamp.gameObject);
        }
    }
}
