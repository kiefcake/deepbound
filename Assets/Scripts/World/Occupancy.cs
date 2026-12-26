using System.Collections.Generic;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.World
{
    public static class Occupancy
    {
        public enum Hold : byte { Solid, Spot, Hub, Prop }

        [System.Flags]
        public enum Rule : byte
        {
            None = 0, Spots = 1, Hubs = 2, Doors = 4, Lava = 8, Foes = 16, Things = 32,
            Fixed = Hubs | Doors | Lava | Foes | Things, Loose = Spots | Fixed, Enemy = Lava | Foes | Things, Seat = Enemy | Spots
        }

        private struct Foot
        {
            public Vector3 At;
            public float Radius;
            public Hold Hold;
        }

        public const float Gap = 0.08f, DoorMouth = 1.5f, Storey = 2f, Step = 0.45f, Lift = 0.22f, FoeRadius = 0.45f;
        private const int Rings = 16;
        private const float FountainFoot = 1.9f, Column = 1.8f;
        private static readonly Quaternion Diagonal = Quaternion.Euler(0f, 45f, 0f);

        private static readonly List<Foot> feet = new List<Foot>(512);
        private static readonly List<Props.Footprint> boxes = new List<Props.Footprint>(512);
        private static readonly List<int> clusters = new List<int>(512);
        private static int cluster;
        private static readonly List<(Props.Footprint Piece, string Against)> refused = new List<(Props.Footprint, string)>();
        private static readonly Collider[] hits = new Collider[32];
        private static readonly Dictionary<System.Type, float> typeRadius = new Dictionary<System.Type, float>();
        private static readonly Dictionary<EnemyBrain, float> foeSize = new Dictionary<EnemyBrain, float>();
        private static readonly Dictionary<DungeonLayout.Room, List<Vector3>> entries = new Dictionary<DungeonLayout.Room, List<Vector3>>();
        private static readonly float[] EntryInsets = { 1.5f, 2.5f, 3.5f };
        private static NavMeshPath joinPath;
        private static bool joining;
        private const float EntrySnap = 0.8f, EntryLevel = 0.5f;

        public static int JoinRefusals { get; private set; }
        public static readonly List<string> Unjoined = new List<string>();

        public static int Count => feet.Count;
        public static IReadOnlyList<Props.Footprint> Pieces => boxes;
        public static IReadOnlyList<(Props.Footprint Piece, string Against)> Refused => refused;

        public static void Reset(DungeonLayout layout)
        {
            feet.Clear();
            boxes.Clear();
            clusters.Clear();
            cluster = 0;
            refused.Clear();
            foeSize.Clear();
            entries.Clear();
            joining = false;
            JoinRefusals = 0;
            Unjoined.Clear();
            if (layout == null) return;
            foreach (var room in layout.Rooms)
            {
                float hub = Centrepieces.Radius(Centrepieces.Of(room));
                if (hub > 0f) Add(room.Center, hub + 0.3f, Hold.Hub);
                float spot = room.Feature == RoomFeature.Crypt ? 1.25f : room.Feature == RoomFeature.Annex ? AnnexChestFoot : 0.9f;
                foreach (var s in room.FeatureSpots) Add(s, spot, Hold.Spot);
                if (room.Feature == RoomFeature.Fountain && room.FeatureSpots.Count > 0) Add(room.FeatureSpots[0], FountainFoot, Hold.Hub);
                foreach (var hole in room.Holes) Add(room.HoleFace(hole) - DungeonLayout.Room.HoleOutward(hole) * 0.9f, WallHole.Width / 2f + 0.2f, Hold.Hub);
                if (room.Cellar) Add(room.HatchSpot, 1.4f, Hold.Hub);
                ReservePuzzle(room);
                ReserveMasonry(room);
            }
            foreach (var wall in layout.RubbleWalls) Add(wall.At, DungeonLayout.CorridorWidth / 2f, Hold.Hub);
            Add(layout.PlayerSpawn, 2.2f, Hold.Hub);
            if (layout.PeddlerSpot.HasValue) Add(layout.PeddlerSpot.Value, 1.2f, Hold.Hub);
        }

        private const float PlatePad = 0.15f, PostReach = 0.55f, PostFoot = 0.35f, StatueFoot = 0.8f, SigilFoot = 1.3f, PanPad = 0.3f, MirrorFoot = 0.6f;
        private const int MirrorRows = 2;
        private const float AnnexChestFoot = 1.1f;
        private const float CofferFoot = 1.2f, BrazierFoot = 0.9f, SlideStep = 0.9f;

        // One cluster a room: walls, posts and corners meet each other by design.
        private const float Moulding = 0.15f;

        private static void ReserveMasonry(DungeonLayout.Room room)
        {
            cluster++;
            foreach (var m in room.Stonework)
            {
                if (m.Low >= DungeonLayout.HeadRoom) continue;
                var foot = m.Footprint;
                if (m.Kind == DungeonLayout.MasonryKind.Pier || m.Kind == DungeonLayout.MasonryKind.Column) foot.Half += Vector2.one * Moulding;
                boxes.Add(foot);
                clusters.Add(cluster);
            }
        }

        private static void ReservePuzzle(DungeonLayout.Room room)
        {
            if (room.FeatureSpots.Count < 2) return;
            var centre = room.FeatureSpots[1];
            var d = room.FeatureSpots[0] - centre;
            var axisB = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : new Vector3(0f, 0f, d.z >= 0f ? 1f : -1f);
            var axisA = Vector3.Cross(Vector3.up, axisB);
            switch (room.Feature)
            {
                case RoomFeature.Statues:
                    Add(centre, SigilFoot, Hold.Hub);
                    for (int i = 0; i < 4; i++) Add(centre + PuzzleRoom.Axis(i) * PuzzleRoom.StatueRing, StatueFoot, Hold.Hub);
                    break;
                case RoomFeature.Chimes:
                    for (int i = 0; i < 4; i++)
                    {
                        Add(centre + PuzzleRoom.Axis(i) * PuzzleRoom.PlateRing, PuzzleRoom.PlateRadius + PlatePad, Hold.Hub);
                        Add(centre + PuzzleRoom.Axis(i) * (PuzzleRoom.PlateRing + PuzzleRoom.PlateRadius + PostReach), PostFoot, Hold.Hub);
                    }
                    break;
                case RoomFeature.Scales:
                    Add(centre, PuzzleRoom.PanRadius + PanPad, Hold.Hub);
                    foreach (float s in new[] { -1f, 1f }) Add(centre + axisA * (s * PuzzleRoom.PanOffset), PuzzleRoom.PanRadius + PanPad, Hold.Hub);
                    break;
                case RoomFeature.PressureVault when room.FeatureSpots.Count >= 4:
                    Add(room.FeatureSpots[0], CofferFoot, Hold.Hub);
                    Add(room.FeatureSpots[3], BrazierFoot, Hold.Hub);
                    for (int i = 1; i <= 2; i++)
                    {
                        Add(room.FeatureSpots[i], SideShrine.VaultPlateRadius, Hold.Hub);
                        var from = room.FeatureSpots[3];
                        var span = room.FeatureSpots[i] - from;
                        int steps = Mathf.CeilToInt(span.magnitude / SlideStep);
                        for (int k = 1; k < steps; k++) Add(from + span * (k / (float)steps), BrazierFoot, Hold.Hub);
                    }
                    break;
                case RoomFeature.Mirrors:
                    for (int x = -PuzzleRoom.GridEdge; x <= PuzzleRoom.GridEdge; x++)
                        for (int r = -MirrorRows; r <= MirrorRows; r++)
                            Add(centre + axisA * (x * PuzzleRoom.MirrorCell) + axisB * (r * PuzzleRoom.MirrorCell), MirrorFoot, Hold.Hub);
                    break;
            }
        }

        public static void Add(Vector3 at, float radius, Hold hold = Hold.Solid) => feet.Add(new Foot { At = at, Radius = radius, Hold = hold });

        public static int ClusterOf(int piece) => clusters[piece];

        public static int LastCluster => cluster;

        public static void Put(Props.Footprint piece)
        {
            boxes.Add(piece);
            clusters.Add(++cluster);
        }

        public static void Refuse(string what, Vector3 at, float radius, float height, string against) =>
            refused.Add((new Props.Footprint { At = at, Half = new Vector2(radius, radius), Height = height, What = what }, against));

        public static bool Take(Props.Footprint piece, Rule rule = Rule.Spots | Rule.Hubs)
        {
            if (!FreeBox(piece, rule, out var against))
            {
                refused.Add((piece, against));
                return false;
            }
            Put(piece);
            return true;
        }

        public static bool Take(Rule rule, params Props.Footprint[] pieces)
        {
            foreach (var piece in pieces)
                if (!FreeBox(piece, rule, out var against))
                {
                    refused.Add((piece, against));
                    return false;
                }
            cluster++;
            foreach (var piece in pieces)
            {
                boxes.Add(piece);
                clusters.Add(cluster);
            }
            return true;
        }

        public static bool FreeBox(Props.Footprint piece, Rule rule, out string against)
        {
            foreach (var f in feet)
                if (Counts(f.Hold, rule) && f.At.y < piece.At.y + piece.Height + Storey && f.At.y > piece.At.y - Storey && Within(piece, f.At, f.Radius + Gap))
                {
                    against = f.Hold.ToString();
                    return false;
                }
            foreach (var b in boxes)
                if (Props.Overlap(piece, b, -Gap))
                {
                    against = b.What;
                    return false;
                }
            if ((rule & Rule.Things) != 0)
                foreach (var i in Interactable.All)
                    if (Counted(i) && Mathf.Abs(i.transform.position.y - piece.At.y) < Storey
                        && (BodyOf(i, out var body) ? Props.Overlap(piece, body, -Gap) : Within(piece, i.transform.position, RadiusOf(i) + Gap)))
                    {
                        against = i.GetType().Name;
                        return false;
                    }
            against = null;
            return true;
        }

        private static bool Within(Props.Footprint piece, Vector3 at, float radius)
        {
            float dx = at.x - piece.At.x, dz = at.z - piece.At.z, reach = piece.Half.x + piece.Half.y + radius;
            if (dx * dx + dz * dz > reach * reach) return false;
            float r = piece.Yaw * Mathf.Deg2Rad, cos = Mathf.Cos(r), sin = Mathf.Sin(r);
            float u = dx * cos - dz * sin, v = dx * sin + dz * cos;
            u -= Mathf.Clamp(u, -piece.Half.x, piece.Half.x);
            v -= Mathf.Clamp(v, -piece.Half.y, piece.Half.y);
            return u * u + v * v < radius * radius;
        }

        private static bool Shelters(Props.Footprint piece, Vector3 at, float radius) =>
            at.y < piece.At.y + piece.Height - 0.05f && at.y + Column > piece.At.y && Within(piece, at, radius);

        private static bool Counts(Hold hold, Rule rule) => hold switch
        {
            Hold.Spot => (rule & Rule.Spots) != 0,
            Hold.Hub => (rule & Rule.Hubs) != 0,
            _ => true
        };

        private static bool Meets(Vector3 a, Vector3 b, float reach)
        {
            if (Mathf.Abs(a.y - b.y) > Storey) return false;
            float dx = a.x - b.x, dz = a.z - b.z;
            return dx * dx + dz * dz < reach * reach;
        }

        private static bool Under(Vector3 a, Vector3 b, float reach)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return dx * dx + dz * dz < reach * reach;
        }

        public static bool Free(Vector3 at, float radius, Rule rule = Rule.Loose, EnemyBrain self = null)
        {
            foreach (var f in feet)
                if (Counts(f.Hold, rule) && Meets(f.At, at, f.Radius + radius + Gap)) return false;
            foreach (var b in boxes)
                if (Shelters(b, at, radius + Gap)) return false;
            if ((rule & Rule.Foes) != 0)
                foreach (var e in EnemyBrain.All)
                {
                    if (e == null || e == self || !e.IsSpawned || e.IsDead || e is BossBrain) continue;
                    float reach = SizeOf(e) + radius + Gap;
                    if (e is LurkerBrain ? Under(e.transform.position, at, reach) : Meets(e.transform.position, at, reach)) return false;
                }
            if ((rule & Rule.Things) == 0) return true;
            foreach (var i in Interactable.All)
                if (Counted(i) && (BodyOf(i, out var body) ? Shelters(body, at, radius + Gap) : Meets(i.transform.position, at, RadiusOf(i) + radius + Gap))) return false;
            return true;
        }

        private static bool Counted(Interactable i) => i != null && i.IsSpawned && !(i is GearDrop) && !(i is Carryable);

        private static bool BodyOf(Interactable i, out Props.Footprint body)
        {
            if (!i.TryGetComponent<BoxCollider>(out var box) || box.isTrigger)
            {
                body = default;
                return false;
            }
            var tr = i.transform;
            var size = Vector3.Scale(box.size, tr.lossyScale);
            var centre = tr.TransformPoint(box.center);
            body = new Props.Footprint
            {
                At = new Vector3(centre.x, centre.y - Mathf.Abs(size.y) / 2f, centre.z),
                Half = new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.z)) / 2f,
                Yaw = tr.eulerAngles.y,
                Height = Mathf.Abs(size.y)
            };
            return true;
        }

        public static bool Walled(Vector3 at, float radius, float height)
        {
            float core = Mathf.Max(0.12f, radius * 0.8f), top = Mathf.Max(Lift + 0.2f, height);
            var centre = at + Vector3.up * ((Lift + top) / 2f);
            var half = new Vector3(core, (top - Lift) / 2f, core);
            return Solid(Physics.OverlapBoxNonAlloc(centre, half, hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                || Solid(Physics.OverlapBoxNonAlloc(centre, half, hits, Diagonal, ~0, QueryTriggerInteraction.Ignore));
        }

        private static bool Solid(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var c = hits[i];
                if (c == null || c.GetComponentInParent<NetworkPlayer>() != null || c.GetComponentInParent<EnemyBrain>() != null) continue;
                var owner = c.GetComponentInParent<NetworkObject>();
                if (owner != null && !owner.IsSpawned) continue;
                return true;
            }
            return false;
        }

        public static bool Grounded(Vector3 at) => Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, 0.9f, ~0, QueryTriggerInteraction.Ignore);

        public static bool Fits(Vector3 at, float radius, float height, DungeonLayout.Room room, Rule rule = Rule.Loose, EnemyBrain self = null)
        {
            if (!Free(at, radius, rule, self)) return false;
            if ((rule & Rule.Lava) != 0 && (DungeonDirector.InLava(at) || DungeonLayout.InLavaPool(room, at))) return false;
            if ((rule & Rule.Doors) != 0 && room != null && DungeonLayout.NearDoor(room, at, radius + DoorMouth)) return false;
            return !Walled(at, radius, height) && Grounded(at);
        }

        private static string Blame(Vector3 at, float radius, float height, DungeonLayout.Room room, Rule rule, EnemyBrain self)
        {
            if (!Free(at, radius, rule & ~Rule.Foes, self)) return "props";
            if (!Free(at, radius, rule, self)) return "foes";
            if ((rule & Rule.Lava) != 0 && (DungeonDirector.InLava(at) || DungeonLayout.InLavaPool(room, at))) return "lava";
            if (Walled(at, radius, height)) return "walls";
            return Grounded(at) ? "door" : "void";
        }

        // A spot on a navmesh island the room's doors cannot reach (a pocket between blocks and rubble) would strand a foe or loot.
        // Only the server has a navmesh, and only once the floor is baked; dressing placed during the build must stay identical on every peer.
        public static void NavMeshReady()
        {
            entries.Clear();
            joining = true;
        }

        private static bool Joined(DungeonLayout.Room room, Vector3 at)
        {
            if (room == null || !joining) return true;
            var doors = Entries(room);
            if (doors.Count == 0) return true;
            joinPath ??= new NavMeshPath();
            foreach (var door in doors)
                if (NavMesh.CalculatePath(door, at, NavMesh.AllAreas, joinPath) && joinPath.status == NavMeshPathStatus.PathComplete) return true;
            JoinRefusals++;
            return false;
        }

        public static List<Vector3> Entries(DungeonLayout.Room room)
        {
            if (!entries.TryGetValue(room, out var doors)) entries[room] = doors = EntriesOf(room);
            return doors;
        }

        private static List<Vector3> EntriesOf(DungeonLayout.Room room)
        {
            var doors = new List<Vector3>(4);
            for (int side = 0; side < 4; side++)
            {
                if (!room.Doors[side]) continue;
                var d = DungeonLayout.Dir[side];
                float half = (side == 0 || side == 2 ? room.Size.y : room.Size.x) / 2f;
                foreach (float inset in EntryInsets)
                {
                    var at = room.Center + new Vector3(d.x, 0f, d.y) * (half - inset);
                    if (!NavMesh.SamplePosition(at, out var hit, EntrySnap, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - at.y) > EntryLevel) continue;
                    doors.Add(hit.position);
                    break;
                }
            }
            return doors;
        }

        private static string EntryNote(DungeonLayout.Room room)
        {
            if (!entries.TryGetValue(room, out var doors) || doors.Count == 0) return "no door entry";
            return string.Join(" ", doors.ConvertAll(d => d.ToString("F1"))) + ", floor y " + room.Center.y.ToString("F1");
        }

        public static Vector3 Place(Vector3 want, float radius, DungeonLayout.Room room = null, float height = 1.2f, Rule rule = Rule.Loose, EnemyBrain self = null)
        {
            room ??= RoomOf(want, 0.5f);
            bool joined = Joined(room, want);
            if (joined && Fits(want, radius, height, room, rule, self)) return want;
            // A want on a cut-off island (the top of a plinth) searches the room floor instead of the island's height.
            var level = joined || room == null ? want : new Vector3(want.x, room.Center.y, want.z);
            if (Search(want, level, radius, height, room, rule, self, out var near)) return near;
            if (room != null && Search(room.Center, level, radius, height, room, rule, self, out var inRoom)) return inRoom;
            var relaxed = rule & (Rule.Doors | Rule.Lava | Rule.Foes | Rule.Things);
            if (relaxed != rule && Search(want, level, radius, height, room, relaxed, self, out var loose)) return loose;
            // A foe grown too wide for the terrace or sunken court it stands in moves to the room's main floor.
            if (room != null && Mathf.Abs(level.y - room.Center.y) > 0.6f)
            {
                var main = new Vector3(want.x, room.Center.y, want.z);
                if (Search(want, main, radius, height, room, rule, self, out var ground) || Search(room.Center, main, radius, height, room, rule, self, out ground)) return ground;
            }
            var bare = rule & (Rule.Lava | Rule.Things);
            if (bare != relaxed && Search(want, level, radius, height, room, bare, self, out var last)) return last;
            if (room != null && joining)
            {
                joining = false;
                bool apart = Search(want, want, radius, height, room, bare, self, out var cut) || Search(room.Center, level, radius, height, room, bare, self, out cut);
                joining = true;
                if (apart)
                {
                    Unjoined.Add("room " + room.Id + " " + room.Feature + " at " + cut.ToString("F1") + " (" + EntryNote(room) + ")");
                    return cut;
                }
            }
            Refuse("Place", want, radius, height, "no free spot");
            return want;
        }

        public static void Settle(EnemyBrain e, DungeonLayout.Room room = null)
        {
            if (!TrySettle(e, room, out string blame)) Refuse(e.GetType().Name, e.transform.position, FoeRadiusOf(e), FoeHeightOf(e), "settle: " + blame);
        }

        public static bool TrySettle(EnemyBrain e, DungeonLayout.Room room, out string blame)
        {
            blame = null;
            if (e == null || e is BossBrain || e is LurkerBrain) return true;
            var at = e.transform.position;
            float height = FoeHeightOf(e), radius = FoeRadiusOf(e);
            room ??= RoomOf(at, 0.5f);
            var to = Place(at, radius, room, height, Rule.Seat, e);
            if ((to - at).sqrMagnitude >= 0.0001f)
            {
                if (e.TryGetComponent<NavMeshAgent>(out var agent) && agent.enabled && agent.isOnNavMesh) agent.Warp(to);
                else e.transform.position = to;
            }
            if (Fits(to, radius, height, room, Rule.Enemy, e)) return true;
            blame = Blame(to, radius, height, room, Rule.Enemy, e);
            return false;
        }

        public static void Resettle(EnemyBrain e, DungeonLayout.Room room = null)
        {
            if (e == null) return;
            foeSize.Remove(e);
            Settle(e, room);
        }

        public static bool TryResettle(EnemyBrain e, DungeonLayout.Room room, out string blame)
        {
            blame = null;
            if (e == null) return true;
            foeSize.Remove(e);
            return TrySettle(e, room, out blame);
        }

        public static bool Seat(EnemyBrain e, Vector3 want, DungeonLayout.Room room, int rings, out Vector3 at)
        {
            float height = FoeHeightOf(e), radius = FoeRadiusOf(e);
            if (NavMesh.SamplePosition(want, out var hit, 1f, NavMesh.AllAreas)) want = hit.position;
            at = want;
            return (Fits(want, radius, height, room, Rule.Seat, e) && Joined(room, want)) || Search(want, want, radius, height, room, Rule.Seat, e, out at, rings);
        }

        public static DungeonLayout.Room RoomOf(Vector3 at, float margin = 0f)
        {
            var room = DungeonDirector.Layout?.RoomAt(at, margin);
            return room != null && Mathf.Abs(at.y - room.Center.y) < DungeonLayout.CellarDrop / 2f ? room : null;
        }

        public static Vector3 Claim(Vector3 want, float radius, DungeonLayout.Room room = null, float height = 1.2f, Rule rule = Rule.Loose)
        {
            var at = Place(want, radius, room, height, rule);
            Add(at, radius);
            return at;
        }

        public static Vector3 Foe(Vector3 want, DungeonLayout.Room room, float radius = FoeRadius) => Place(want, radius, room, 1.8f, Rule.Seat);

        public static bool TryFoe(Component prefab, Vector3 want, DungeonLayout.Room room, out Vector3 at)
        {
            float radius = FoeRadiusOf(prefab), height = FoeHeightOf(prefab);
            at = Place(want, radius, room, height, Rule.Seat);
            if (Fits(at, radius, height, room, Rule.Enemy)) return true;
            Refuse(prefab.name, at, radius, height, "left out: " + Blame(at, radius, height, room, Rule.Enemy, null));
            return false;
        }

        public static bool Perch(Vector3 want, DungeonLayout.Room room, float radius, out Vector3 at)
        {
            at = want;
            return (Fits(want, radius, 1.8f, room, Rule.Seat) && Joined(room, want)) || Search(want, want, radius, 1.8f, room, Rule.Seat, null, out at);
        }

        public const float TallestFoe = 4f, FoeHeadroom = 0.8f;

        public static float RoofAt(Vector3 at)
        {
            var layout = DungeonDirector.Layout;
            if (layout != null && layout.InCellar(at)) return Mathf.Min(TallestFoe, DungeonLayout.CellarHeight - FoeHeadroom);
            var room = RoomOf(at, 0.5f);
            return room != null ? Mathf.Min(TallestFoe, room.Height - FoeHeadroom) : TallestFoe;
        }

        public static float FoeHeightOf(Component body) =>
            body != null && body.TryGetComponent<CapsuleCollider>(out var cap) ? cap.height * body.transform.lossyScale.y : 1.8f;

        public static float FoeRadiusOf(Component body) =>
            body != null && body.TryGetComponent<CapsuleCollider>(out var cap) ? Mathf.Max(FoeRadius, cap.radius * body.transform.lossyScale.x + 0.1f) : FoeRadius;

        private static bool Search(Vector3 from, Vector3 level, float radius, float height, DungeonLayout.Room room, Rule rule, EnemyBrain self, out Vector3 found, int rings = Rings)
        {
            float margin = -(radius + 0.35f);
            for (int ring = 1; ring <= rings; ring++)
            {
                int around = 8 + ring * 2;
                float twist = ring * 0.37f;
                for (int k = 0; k < around; k++)
                {
                    float a = twist + k * Mathf.PI * 2f / around;
                    var p = from + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (ring * Step);
                    p.y = level.y;
                    if (room != null && !room.Contains(p, margin)) continue;
                    if (!NavMesh.SamplePosition(p, out var hit, 0.7f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - level.y) > 0.6f) continue;
                    if (!Fits(hit.position, radius, height, room, rule, self) || !Joined(room, hit.position)) continue;
                    found = hit.position;
                    return true;
                }
            }
            found = from;
            return false;
        }

        public static float Height(Breakable.Kind kind) => kind switch
        {
            Breakable.Kind.GreatUrn => 1.9f,
            Breakable.Kind.HealPylon => 2.8f,
            Breakable.Kind.CrackedPillar => 4.4f,
            Breakable.Kind.FireBowl => 1.3f,
            Breakable.Kind.WarBanner => 2.2f,
            _ => 1.2f
        };

        public static float Radius(Breakable.Kind kind) => kind switch
        {
            Breakable.Kind.Urn => 0.36f,
            Breakable.Kind.PowderBarrel => 0.42f,
            Breakable.Kind.RitualBrazier => 0.5f,
            Breakable.Kind.SoulLantern => 0.36f,
            Breakable.Kind.HealPylon => 0.6f,
            Breakable.Kind.GreatUrn => 0.64f,
            Breakable.Kind.OilJar => 0.32f,
            // The corner of its square base, so it clears a pier it stands diagonally from.
            Breakable.Kind.CrackedPillar => 0.8f,
            Breakable.Kind.FireBowl => 0.45f,
            Breakable.Kind.Crate => 0.5f,
            Breakable.Kind.Cask => 0.45f,
            Breakable.Kind.BoneHeap => 0.72f,
            Breakable.Kind.WarBanner => 0.45f,
            Breakable.Kind.GibbetChain => 0.5f,
            Breakable.Kind.AlchemyBowl => 0.8f,
            Breakable.Kind.WardBell => 0.62f,
            Breakable.Kind.BilePod => 0.55f,
            _ => 0.45f
        };

        public static float Radius(NetworkObject prefab) => prefab == null ? 0.5f : Measure(prefab.gameObject);

        private static float SizeOf(EnemyBrain e)
        {
            if (!foeSize.TryGetValue(e, out var r)) foeSize[e] = r = FoeRadiusOf(e);
            return r;
        }

        private static float RadiusOf(Interactable i)
        {
            var type = i.GetType();
            if (!typeRadius.TryGetValue(type, out var r)) typeRadius[type] = r = Measure(i.gameObject);
            return r;
        }

        public const float FlatMesh = 0.02f;

        public static bool Looks(GameObject go, string what, out Props.Footprint body)
        {
            var root = go.transform;
            var frame = Matrix4x4.TRS(root.position, Quaternion.Euler(0f, root.eulerAngles.y, 0f), Vector3.one).inverse;
            Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh.bounds;
                if (mesh.size.y < FlatMesh) continue;
                var m = frame * mf.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var corner = m.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f)));
                    lo = Vector3.Min(lo, corner);
                    hi = Vector3.Max(hi, corner);
                }
            }
            body = default;
            if (lo.x > hi.x) return false;
            var face = Quaternion.Euler(0f, root.eulerAngles.y, 0f);
            var at = root.position + face * new Vector3((lo.x + hi.x) / 2f, 0f, (lo.z + hi.z) / 2f);
            at.y = root.position.y + lo.y;
            body = new Props.Footprint
            {
                At = at,
                Half = new Vector2(hi.x - lo.x, hi.z - lo.z) / 2f,
                Yaw = root.eulerAngles.y,
                Height = Mathf.Max(0.1f, hi.y - lo.y),
                What = what
            };
            return true;
        }

        private static float Measure(GameObject go)
        {
            if (go.TryGetComponent<BoxCollider>(out var box) && !box.isTrigger) return 0.5f * Mathf.Max(box.size.x, box.size.z) + 0.04f;
            if (go.TryGetComponent<CapsuleCollider>(out var cap) && !cap.isTrigger) return cap.radius + 0.05f;
            if (go.TryGetComponent<Triptych>(out _)) return 0.62f;
            if (go.TryGetComponent<Reliquary>(out _)) return 0.9f;
            if (go.TryGetComponent<ReliquaryGate>(out _)) return 1.3f;
            if (go.TryGetComponent<ExpeditionRemains>(out _)) return 0.9f;
            if (go.TryGetComponent<PrisonerCage>(out _)) return 0.7f;
            if (go.TryGetComponent<Lever>(out _) || go.TryGetComponent<Chandelier>(out _) || go.TryGetComponent<CellarHatch>(out _)) return 0.3f;
            return 0.5f;
        }
    }
}
