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
            Fixed = Hubs | Doors | Lava | Foes | Things, Loose = Spots | Fixed, Enemy = Lava | Foes | Things
        }

        private struct Foot
        {
            public Vector3 At;
            public float Radius;
            public Hold Hold;
        }

        public const float Gap = 0.08f, DoorMouth = 1.5f, Storey = 2f, Step = 0.45f, Lift = 0.22f, FoeRadius = 0.45f;
        private const int Rings = 16;
        private const float FountainFoot = 1.9f, Reach = 4.5f, Column = 1.8f;
        private static readonly Quaternion Diagonal = Quaternion.Euler(0f, 45f, 0f);

        private static readonly List<Foot> feet = new List<Foot>(512);
        private static readonly List<Props.Footprint> boxes = new List<Props.Footprint>(512);
        private static readonly List<int> clusters = new List<int>(512);
        private static int cluster;
        private static readonly List<(Props.Footprint Piece, string Against)> refused = new List<(Props.Footprint, string)>();
        private static readonly Collider[] hits = new Collider[32];
        private static readonly Dictionary<System.Type, float> typeRadius = new Dictionary<System.Type, float>();
        private static readonly Dictionary<EnemyBrain, float> foeSize = new Dictionary<EnemyBrain, float>();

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
            if (layout == null) return;
            foreach (var room in layout.Rooms)
            {
                float hub = Centrepieces.Radius(Centrepieces.Of(room));
                if (hub > 0f) Add(room.Center, hub + 0.3f, Hold.Hub);
                float spot = room.Feature == RoomFeature.Crypt ? 1.25f : 0.9f;
                foreach (var s in room.FeatureSpots) Add(s, spot, Hold.Spot);
                if (room.Feature == RoomFeature.Fountain && room.FeatureSpots.Count > 0) Add(room.FeatureSpots[0], FountainFoot, Hold.Hub);
                foreach (var hole in room.Holes) Add(room.HoleFace(hole) - DungeonLayout.Room.HoleOutward(hole) * 0.9f, WallHole.Width / 2f + 0.2f, Hold.Hub);
                if (room.Cellar) Add(room.HatchSpot, 1.4f, Hold.Hub);
            }
            foreach (var wall in layout.RubbleWalls) Add(wall.At, DungeonLayout.CorridorWidth / 2f, Hold.Hub);
            Add(layout.PlayerSpawn, 2.2f, Hold.Hub);
            if (layout.PeddlerSpot.HasValue) Add(layout.PeddlerSpot.Value, 1.2f, Hold.Hub);
        }

        public static void Add(Vector3 at, float radius, Hold hold = Hold.Solid) => feet.Add(new Foot { At = at, Radius = radius, Hold = hold });

        public static int ClusterOf(int piece) => clusters[piece];

        public static void Put(Props.Footprint piece)
        {
            boxes.Add(piece);
            clusters.Add(++cluster);
        }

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
                    if (i != null && i.IsSpawned && !(i is GearDrop) && !(i is Carryable) && Mathf.Abs(i.transform.position.y - piece.At.y) < Storey && Within(piece, i.transform.position, RadiusOf(i) + Gap))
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
                if (i != null && i.IsSpawned && !(i is GearDrop) && !(i is Carryable) && Meets(i.transform.position, at, RadiusOf(i) + radius + Gap)) return false;
            return true;
        }

        public static bool Walled(Vector3 at, float radius, float height)
        {
            float core = Mathf.Max(0.12f, radius * 0.8f), top = Mathf.Max(Lift + 0.2f, Mathf.Min(height, Reach));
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

        public static Vector3 Place(Vector3 want, float radius, DungeonLayout.Room room = null, float height = 1.2f, Rule rule = Rule.Loose, EnemyBrain self = null)
        {
            room ??= RoomOf(want, 0.5f);
            if (Fits(want, radius, height, room, rule, self)) return want;
            if (Search(want, want, radius, height, room, rule, self, out var near)) return near;
            if (room != null && Search(room.Center, want, radius, height, room, rule, self, out var inRoom)) return inRoom;
            var relaxed = rule & (Rule.Doors | Rule.Lava | Rule.Foes | Rule.Things);
            if (relaxed != rule && Search(want, want, radius, height, room, relaxed, self, out var loose)) return loose;
            var bare = rule & (Rule.Lava | Rule.Things);
            if (bare != relaxed && Search(want, want, radius, height, room, bare, self, out var last)) return last;
            return want;
        }

        public static void Settle(EnemyBrain e, DungeonLayout.Room room = null)
        {
            if (e == null || e is BossBrain || e is LurkerBrain) return;
            var at = e.transform.position;
            float height = e.TryGetComponent<CapsuleCollider>(out var cap) ? cap.height * e.transform.lossyScale.y : 1.8f;
            var to = Place(at, FoeRadiusOf(e), room ?? RoomOf(at, 0.5f), height, Rule.Enemy, e);
            if ((to - at).sqrMagnitude < 0.0001f) return;
            if (e.TryGetComponent<NavMeshAgent>(out var agent) && agent.enabled && agent.isOnNavMesh) agent.Warp(to);
            else e.transform.position = to;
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

        public static Vector3 Foe(Vector3 want, DungeonLayout.Room room, float radius = FoeRadius) => Place(want, radius, room, 1.8f, Rule.Enemy);

        public static float FoeRadiusOf(Component body) =>
            body != null && body.TryGetComponent<CapsuleCollider>(out var cap) ? Mathf.Max(FoeRadius, cap.radius * body.transform.lossyScale.x + 0.1f) : FoeRadius;

        private static bool Search(Vector3 from, Vector3 level, float radius, float height, DungeonLayout.Room room, Rule rule, EnemyBrain self, out Vector3 found)
        {
            float margin = -(radius + 0.35f);
            for (int ring = 1; ring <= Rings; ring++)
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
                    if (!Fits(hit.position, radius, height, room, rule, self)) continue;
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
            Breakable.Kind.CrackedPillar => 2.4f,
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
            Breakable.Kind.CrackedPillar => 0.6f,
            Breakable.Kind.FireBowl => 0.45f,
            Breakable.Kind.Crate => 0.5f,
            Breakable.Kind.Cask => 0.45f,
            Breakable.Kind.BoneHeap => 0.72f,
            Breakable.Kind.WarBanner => 0.45f,
            Breakable.Kind.GibbetChain => 0.5f,
            Breakable.Kind.AlchemyBowl => 0.8f,
            Breakable.Kind.WardBell => 0.62f,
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
