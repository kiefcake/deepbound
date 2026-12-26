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

        private const float SpaceSpread = 1.6f;

        private static readonly List<Bounds> spaceLooks = new List<Bounds>();

        // A compact thing is judged by the same box the game placed it with; a wide one by each of its meshes.
        private static void SpaceLook(Transform root, List<Props.Footprint> bodies, out Props.Footprint whole)
        {
            bodies.Clear();
            if (!Occupancy.Looks(root.gameObject, "", out whole)) return;
            if (Mathf.Max(whole.Half.x, whole.Half.y) <= SpaceSpread)
            {
                bodies.Add(SpaceShrink(whole));
                return;
            }
            spaceLooks.Clear();
            var frame = Matrix4x4.TRS(root.position, Quaternion.Euler(0f, root.eulerAngles.y, 0f), Vector3.one).inverse;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh.bounds;
                if (mesh.size.y < Occupancy.FlatMesh) continue;
                var m = frame * mf.transform.localToWorldMatrix;
                var look = new Bounds(m.MultiplyPoint3x4(mesh.center - mesh.extents), Vector3.zero);
                for (int k = 1; k < 8; k++)
                    look.Encapsulate(m.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f))));
                spaceLooks.Add(look);
            }
            var face = Quaternion.Euler(0f, root.eulerAngles.y, 0f);
            foreach (var look in spaceLooks)
            {
                var centre = root.position + face * new Vector3(look.center.x, 0f, look.center.z);
                centre.y = root.position.y + look.min.y;
                bodies.Add(SpaceShrink(new Props.Footprint { At = centre, Half = new Vector2(look.extents.x, look.extents.z), Yaw = face.eulerAngles.y, Height = look.size.y }));
            }
        }

        private static Props.Footprint SpaceShrink(Props.Footprint body)
        {
            body.Half = new Vector2(Mathf.Max(0f, body.Half.x - SpaceLookShrink), Mathf.Max(0f, body.Half.y - SpaceLookShrink));
            return body;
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
                        else if (t.Role != SpaceRole.Mounted && !inGeometry && !(t.Role == SpaceRole.Enemy && h.GetComponentInParent<SpikeGauntlet>() != null))
                        {
                            inGeometry = true;
                            faults.Add(new SpaceFault(t.Name + " inside " + GeometryName(h) + SpaceFoeBody(t.Root, h), at, t.Role == SpaceRole.Enemy));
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
            SpaceParts(faults);
            var bodies = new List<Props.Footprint>();
            foreach (var t in things)
            {
                if (t.Role != SpaceRole.Solid) continue;
                SpaceLook(t.Root, bodies, out var whole);
                var root = t.Root.position;
                bool hit = false;
                for (int p = 0; p < pieces.Count && !hit; p++)
                {
                    var piece = pieces[p];
                    if (SpaceSame(piece, whole) || new Vector2(piece.At.x - root.x, piece.At.z - root.z).sqrMagnitude < 0.0025f) continue;
                    foreach (var body in bodies)
                        if (Props.Overlap(body, piece, SpacePieceSlack)) { faults.Add(new SpaceFault(t.Name + " inside " + piece.What + SpacePieceWhy(whole, pieces, p), root)); hit = true; break; }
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

        private const float SpaceRest = 0.03f;

        private static void SpaceParts(List<SpaceFault> faults)
        {
            var parts = DungeonBuilder.Parts;
            for (int i = 0; i < parts.Count; i++)
            {
                var a = parts[i].Part;
                bool raised = false, held = false;
                for (int j = 0; j < parts.Count; j++)
                {
                    if (i == j || parts[i].Cluster != parts[j].Cluster) continue;
                    var b = parts[j].Part;
                    if (j > i && Props.Overlap(a, b, SpacePieceSlack)) faults.Add(new SpaceFault(a.What + " inside " + b.What + " (group)", a.At));
                    if (Mathf.Abs(a.At.y - (b.At.y + b.Height)) < SpaceRest)
                    {
                        raised = true;
                        if (SpaceOver(b, a.At)) held = true;
                    }
                }
                if (raised && !held) faults.Add(new SpaceFault(a.What + " off the edge (group)", a.At));
            }
        }

        private static bool SpaceOver(Props.Footprint support, Vector3 at)
        {
            float r = support.Yaw * Mathf.Deg2Rad, cos = Mathf.Cos(r), sin = Mathf.Sin(r);
            float dx = at.x - support.At.x, dz = at.z - support.At.z;
            float u = dx * cos - dz * sin, v = dx * sin + dz * cos;
            return Mathf.Abs(u) <= support.Half.x && Mathf.Abs(v) <= support.Half.y;
        }

        private static IEnumerator SpaceFloor(DungeonDirector dd, int depth, int seed, List<SpaceFault> atSpawn = null)
        {
            int was = DungeonDirector.ForcedSeed;
            DungeonDirector.ForcedSeed = seed;
            Random.InitState(seed);
            DungeonBuilder.Recording = true;
            dd.ServerDebugStartFloor(depth);
            DungeonBuilder.Recording = false;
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
                var unsettled = new List<(Props.Footprint Piece, string Against)>();
                foreach (var r in Occupancy.Refused) if (r.Against.StartsWith("settle")) unsettled.Add(r);
                faults.AddRange(SpacingScan().FindAll(f => !f.Foe));
                total += faults.Count;
                why += "floor " + (depth + 1) + ": " + faults.Count + (faults.Count > 0 ? " (" + SpaceSummary(faults, 4) + "; unsettled foes" + SpaceRefusals(unsettled) + ")" : "") + ", ";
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

        private const int SpaceClearShots = 10, SpaceReproShots = 4;

        private static List<(DungeonLayout.Room Room, Sarcophagus Keep, Vector3 Drop)> SpaceCoffins(string label, ref int oldPairs, ref int nowPairs)
        {
            var pairs = new List<(DungeonLayout.Room, Sarcophagus, Vector3)>();
            var coffins = FindObjectsByType<Sarcophagus>(FindObjectsSortMode.None);
            foreach (var room in DungeonDirector.Layout.Rooms)
            {
                if (room.Feature != RoomFeature.Crypt) continue;
                var old = DungeonLayout.CoffinSpots(room, 0f);
                int was = 0, now = 0, slid = 0, inRoom = 0;
                for (int i = 0; i < old.Count; i++)
                    for (int j = i + 1; j < old.Count; j++)
                    {
                        if (!Props.Overlap(DungeonDirector.CoffinFoot(old[i], DungeonDirector.CoffinFacing(room, old[i])), DungeonDirector.CoffinFoot(old[j], DungeonDirector.CoffinFacing(room, old[j])), 0f)) continue;
                        was++;
                        bool firstKept = room.FeatureSpots.Exists(f => Flat3(f - old[i]).sqrMagnitude < 0.01f);
                        var kept = firstKept ? old[i] : old[j];
                        var drop = firstKept ? old[j] : old[i];
                        var keep = System.Array.Find(coffins, c => c != null && Flat3(c.transform.position - kept).sqrMagnitude < 2.25f);
                        if (keep != null && !room.FeatureSpots.Exists(f => Flat3(f - drop).sqrMagnitude < 0.01f)) pairs.Add((room, keep, drop));
                    }
                var mine = new List<Sarcophagus>();
                foreach (var c in coffins)
                    if (c != null && c.IsSpawned && Occupancy.RoomOf(c.transform.position, 0.5f) == room) mine.Add(c);
                foreach (var c in mine)
                {
                    inRoom++;
                    if (!room.FeatureSpots.Exists(f => Flat3(f - c.transform.position).sqrMagnitude < 0.0025f)) slid++;
                }
                for (int i = 0; i < mine.Count; i++)
                    for (int j = i + 1; j < mine.Count; j++)
                        if (Props.Overlap(DungeonDirector.CoffinFoot(mine[i].transform.position, mine[i].transform.rotation), DungeonDirector.CoffinFoot(mine[j].transform.position, mine[j].transform.rotation), 0f)) now++;
                oldPairs += was;
                nowPairs += now;
                Debug.Log("[Gallery] coffins floor " + label + "room " + room.Id + " old spots " + old.Count + " (" + was + " overlapping pairs), spots " + room.FeatureSpots.Count
                    + ", spawned " + inRoom + " (" + slid + " slid, " + (room.FeatureSpots.Count - inRoom) + " skipped), overlapping pairs now " + now);
            }
            return pairs;
        }

        private static string SpaceGroups(SortedDictionary<string, int> total)
        {
            var floor = new SortedDictionary<string, int>();
            foreach (var (part, _) in DungeonBuilder.Parts)
                floor[part.What] = floor.TryGetValue(part.What, out int n) ? n + 1 : 1;
            var sb = new System.Text.StringBuilder();
            foreach (var kv in floor)
            {
                sb.Append(sb.Length > 0 ? ", " : "").Append(kv.Key).Append(' ').Append(kv.Value);
                total[kv.Key] = total.TryGetValue(kv.Key, out int n) ? n + kv.Value : kv.Value;
            }
            return sb.Length > 0 ? sb.ToString() : "none";
        }

        private static bool SpaceSame(Props.Footprint a, Props.Footprint b) => new Vector2(a.At.x - b.At.x, a.At.z - b.At.z).sqrMagnitude < 0.0025f;

        private static string SpacePieceWhy(Props.Footprint body, IReadOnlyList<Props.Footprint> pieces, int hit)
        {
            int own = -1;
            for (int i = 0; i < pieces.Count && own < 0; i++)
                if (SpaceSame(pieces[i], body)) own = i;
            bool meets = Props.Overlap(body, pieces[hit], -Occupancy.Gap);
            return " (piece #" + hit + ", own box " + (own < 0 ? "none" : "#" + own) + " of " + pieces.Count + ", game test " + (meets ? "meets" : "clear") + ")";
        }

        private static string SpaceFoeBody(Transform root, Collider hit)
        {
            if (!root.TryGetComponent<EnemyBrain>(out var e)) return "";
            var room = Occupancy.RoomOf(root.position, 0.5f);
            return " (body " + Occupancy.FoeRadiusOf(e).ToString("F2") + " x " + Occupancy.FoeHeightOf(e).ToString("F2") + " m" + (room != null ? ", room height " + room.Height.ToString("F1") : "")
                + (e.Elite.Value ? ", elite" : "") + (e.IsCore ? ", core" : "") + (e.Title.Value.Length > 0 ? ", champion" : "")
                + ", hit " + hit.bounds.min.y.ToString("F1") + ".." + hit.bounds.max.y.ToString("F1") + " over feet " + root.position.y.ToString("F1")
                + ", walled now " + Occupancy.Walled(root.position, Occupancy.FoeRadiusOf(e), Occupancy.FoeHeightOf(e)) + ")";
        }

        private static int SpaceFoeCount()
        {
            int n = 0;
            foreach (var e in EnemyBrain.All) if (e != null && e.IsSpawned && !e.IsDead) n++;
            return n;
        }

        private static string SpaceRefusals(List<(Props.Footprint Piece, string Against)> list)
        {
            var sb = new System.Text.StringBuilder().Append(list.Count);
            for (int i = 0; i < list.Count && i < 40; i++)
                sb.Append(i > 0 ? "; " : " - ").Append(list[i].Piece.What).Append(" vs ").Append(list[i].Against).Append(" @").Append(list[i].Piece.At.x.ToString("F1")).Append(',').Append(list[i].Piece.At.z.ToString("F1")).Append(' ').Append(SpaceWhere(list[i].Piece.At));
            return sb.ToString();
        }

        private static GameObject SpaceGhost(Component source, Vector3 at, Quaternion rot)
        {
            var ghost = new GameObject("SpaceGhost");
            ghost.transform.SetPositionAndRotation(at, rot);
            var block = new MaterialPropertyBlock();
            var toLocal = source.transform.worldToLocalMatrix;
            foreach (var mr in source.GetComponentsInChildren<MeshRenderer>())
            {
                if (!mr.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                var local = toLocal * mr.transform.localToWorldMatrix;
                var part = new GameObject(mr.name);
                part.transform.SetParent(ghost.transform, false);
                part.transform.localPosition = local.GetColumn(3);
                part.transform.localRotation = local.rotation;
                part.transform.localScale = local.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = part.AddComponent<MeshRenderer>();
                r.sharedMaterials = mr.sharedMaterials;
                mr.GetPropertyBlock(block);
                r.SetPropertyBlock(block);
            }
            return ghost;
        }

        private static GameObject SpaceGhost(DungeonBuilder.Ghost g)
        {
            var ghost = new GameObject("SpaceGhost");
            var batch = new Art.MeshKit.Batcher();
            g.Build(batch, ghost.transform);
            batch.Build(ghost.transform, "Ghost", collide: false);
            return ghost;
        }

        private static readonly float[] SpaceLookReach = { 1f, 1.4f, 0.7f };

        private static IEnumerator SpaceLookAt(FirstPersonMotor motor, Light lamp, Vector3 c, float back, float pitch)
        {
            var room = Occupancy.RoomOf(c, 0.5f);
            var at = room != null && UnityEngine.AI.NavMesh.SamplePosition(Vector3.MoveTowards(c, room.Center, back), out var inward, 2f, UnityEngine.AI.NavMesh.AllAreas) ? inward.position : c;
            bool found = false;
            foreach (float reach in SpaceLookReach)
            {
                for (int k = 0; k < 16 && !found; k++)
                {
                    var cand = c + Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * (back * reach);
                    cand.y = c.y;
                    if (room != null && !room.Contains(cand, -0.5f)) continue;
                    if (Physics.Linecast(c + Vector3.up * 0.8f, cand + Vector3.up * 1.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(cand + Vector3.up * 1f, Vector3.down, out var floor, 2.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.CheckCapsule(floor.point + Vector3.up * 0.6f, floor.point + Vector3.up * 1.6f, 0.4f, ~0, QueryTriggerInteraction.Ignore) || !Occupancy.Free(floor.point, 0.4f, Occupancy.Rule.Things)) continue;
                    at = floor.point;
                    found = true;
                }
                if (found) break;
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
            var groups = new SortedDictionary<string, int>();
            int shots = 0, all = 0, born = 0, clear = 0, refusedAll = 0, breakSkipped = 0, breakKept = 0, unsettledAll = 0, leftOutAll = 0, oldPairs = 0, nowPairs = 0, repro = 0;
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
                    var refused = new List<(Props.Footprint Piece, string Against)>();
                    var unsettled = new List<(Props.Footprint Piece, string Against)>();
                    var leftOut = new List<(Props.Footprint Piece, string Against)>();
                    int skipped = 0;
                    foreach (var r in Occupancy.Refused)
                    {
                        if (r.Piece.What.StartsWith("Breakable.")) skipped++;
                        if (r.Against.StartsWith("settle")) unsettled.Add(r);
                        else if (r.Against.StartsWith("left out")) leftOut.Add(r);
                        else refused.Add(r);
                    }
                    refusedAll += refused.Count;
                    unsettledAll += unsettled.Count;
                    leftOutAll += leftOut.Count;
                    Debug.Log("[Gallery] dressing refused floor " + label + SpaceRefusals(refused));
                    Debug.Log("[Gallery] unsettled foes floor " + label + SpaceRefusals(unsettled));
                    Debug.Log("[Gallery] foes left out floor " + label + SpaceRefusals(leftOut) + " (of " + (leftOut.Count + SpaceFoeCount()) + ")");
                    Debug.Log("[Gallery] door network floor " + label + Occupancy.JoinRefusals + " spots refused, " + Occupancy.Unjoined.Count + " placed off it"
                        + (Occupancy.Unjoined.Count > 0 ? " - " + string.Join("; ", Occupancy.Unjoined) : ""));
                    Debug.Log("[Gallery] group parts floor " + label + SpaceGroups(groups));
                    var faults = new List<SpaceFault>(spawn);
                    faults.AddRange(settled.FindAll(f => !f.Foe));
                    for (int i = 0; i < faults.Count && i < 2 && shots < 16; i++)
                    {
                        yield return SpaceLookAt(motor, lamp, faults[i].At, 3f, 28f);
                        yield return Shot(dir, "O_f" + (depth + 1) + "_" + seed + "_" + i + "_" + faults[i].What.Replace(" ", "_").Replace("/", "-"));
                        shots++;
                    }
                    int kept = FindObjectsByType<Breakable>(FindObjectsSortMode.None).Length;
                    breakSkipped += skipped;
                    breakKept += kept;
                    Debug.Log("[Gallery] breakables floor " + label + kept + " placed, " + skipped + " skipped");
                    var pairs = SpaceCoffins(label, ref oldPairs, ref nowPairs);
                    if (DungeonDirector.Act(depth) != 0) continue;
                    string tag = "f" + (depth + 1) + "_" + seed;
                    for (int i = 0; i < pairs.Count && repro < SpaceReproShots; i++, repro++)
                    {
                        var (room, keep, drop) = pairs[i];
                        var ghost = SpaceGhost(keep, drop, DungeonDirector.CoffinFacing(room, drop));
                        yield return SpaceLookAt(motor, lamp, (keep.transform.position + drop) / 2f + Vector3.up * 0.4f, 4.2f, 22f);
                        yield return Shot(dir, "O_was_coffins_" + tag + "_room" + room.Id);
                        Destroy(ghost);
                        yield return new WaitForSeconds(0.2f);
                        yield return Shot(dir, "O_now_coffins_" + tag + "_room" + room.Id);
                    }
                    var seen = new HashSet<int>();
                    foreach (var g in DungeonBuilder.Ghosts)
                    {
                        var room = Occupancy.RoomOf(g.At, 0.5f);
                        if (clear >= SpaceClearShots || room == null || !seen.Add(room.Id) || seen.Count > 2) continue;
                        var ghost = SpaceGhost(g);
                        yield return SpaceLookAt(motor, lamp, g.At + Vector3.up * 0.4f, 3.6f, 18f);
                        string what = g.What.Replace(" ", "_");
                        yield return Shot(dir, "O_was_" + what + "_" + tag + "_room" + room.Id);
                        Destroy(ghost);
                        yield return new WaitForSeconds(0.2f);
                        yield return Shot(dir, "O_now_" + what + "_" + tag + "_room" + room.Id);
                        clear++;
                    }
                }
            DungeonDirector.TestMode = true;
            DungeonBuilder.Parts.Clear();
            DungeonBuilder.Ghosts.Clear();
            dd.ServerDebugCamp();
            yield return new WaitForSeconds(3f);
            var camp = SpacingScan();
            all += camp.Count;
            Debug.Log("[Gallery] overlaps camp: " + camp.Count + (camp.Count > 0 ? " - " + SpaceSummary(camp, 60) : ""));
            Debug.Log("[Gallery] overlaps total: " + all);
            Debug.Log("[Gallery] spawn overlaps total: " + born);
            Debug.Log("[Gallery] dressing refused total: " + refusedAll);
            Debug.Log("[Gallery] unsettled foes total: " + unsettledAll);
            Debug.Log("[Gallery] foes left out total: " + leftOutAll);
            Debug.Log("[Gallery] group parts total: " + string.Join(", ", System.Linq.Enumerable.Select(groups, kv => kv.Key + " " + kv.Value)));
            Debug.Log("[Gallery] breakables total: " + breakKept + " placed, " + breakSkipped + " skipped");
            Debug.Log("[Gallery] coffin pairs overlapping total: old spots " + oldPairs + ", now " + nowPairs);
            bool hubs = Centrepieces.Off;
            Centrepieces.Off = true;
            yield return SpaceSmoke(dd, (total, why) => Debug.Log("[Gallery] overlaps smoke floors: " + total + " - " + why));
            Centrepieces.Off = hubs;
            motor.SetPitch(0f);
            Destroy(lamp.gameObject);
        }
    }
}
