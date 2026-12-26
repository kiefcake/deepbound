using System.Collections.Generic;
using Deepbound.Enemies;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public enum CoreKind { Necromancer, Bearer, Ringer, Shield, Caster, Elite }

        public const float CoreBackInset = 2.2f, CoreScreenGap = 3.2f, CoreScreenSpacing = 1.7f, CoreFlankGap = 2.2f;
        public const int CoreScreenMax = 5;
        private const int ScreenSlack = 3;

        private static readonly CoreKind[] CoreKinds = { CoreKind.Necromancer, CoreKind.Bearer, CoreKind.Ringer, CoreKind.Shield, CoreKind.Caster, CoreKind.Elite };

        private NetworkObject CasterPrefab(int depth)
        {
            if (Act(depth) < 1) return plaguebearerPrefab;
            switch (UnityEngine.Random.Range(0, 3))
            {
                case 0: return hexerPrefab != null ? hexerPrefab : frostWightPrefab;
                case 1: return frostWightPrefab != null ? frostWightPrefab : hexerPrefab;
                default: return magusPrefab != null ? magusPrefab : hexerPrefab;
            }
        }

        private bool CoreAvailable(CoreKind kind, int depth)
        {
            int act = Act(depth);
            switch (kind)
            {
                case CoreKind.Necromancer: return necromancerPrefab != null && act >= 1;
                case CoreKind.Bearer: return bearerPrefab != null && act >= 2;
                case CoreKind.Ringer: return ringerPrefab != null && act >= 3;
                case CoreKind.Shield: return shieldbearerPrefab != null;
                case CoreKind.Caster: return plaguebearerPrefab != null || hexerPrefab != null;
                default: return skeletonPrefab != null;
            }
        }

        private CoreKind RollCore(int depth)
        {
            var open = new List<CoreKind>(CoreKinds.Length);
            foreach (var k in CoreKinds) if (CoreAvailable(k, depth)) open.Add(k);
            return open[UnityEngine.Random.Range(0, open.Count)];
        }

        private NetworkObject CorePrefab(CoreKind kind, int depth)
        {
            switch (kind)
            {
                case CoreKind.Necromancer: return necromancerPrefab;
                case CoreKind.Bearer: return bearerPrefab;
                case CoreKind.Ringer: return ringerPrefab;
                case CoreKind.Shield: return shieldbearerPrefab;
                case CoreKind.Caster: return CasterPrefab(depth);
                default: return Act(depth) >= 1 && brutePrefab != null ? brutePrefab : skeletonPrefab;
            }
        }

        private EnemyBrain SpawnCore(DungeonLayout layout, DungeonLayout.Room room, List<EnemyBrain> fodder, int players, bool arrange, Vector3 entry, CoreKind? forced = null)
        {
            int depth = layout.Depth;
            var kind = forced ?? RollCore(depth);
            var prefab = CorePrefab(kind, depth);
            if (prefab == null) return null;

            var front = entry - room.Center;
            front.y = 0f;
            front = front.sqrMagnitude < 1f ? Vector3.back : front.normalized;
            var right = Vector3.Cross(Vector3.up, front);
            float inset = Mathf.Max(1.5f, Mathf.Min(room.Size.x, room.Size.y) / 2f - CoreBackInset);
            var back = room.Center - front * inset;
            if (NavMesh.SamplePosition(back, out var hit, 3f, NavMesh.AllAreas)) back = hit.position;

            var obj = Spawn(prefab, back, Quaternion.LookRotation(front));
            var core = obj.GetComponent<EnemyBrain>();
            core.ServerScale(players, depth);
            if (core is NecromancerBrain necro) necro.SetMinionPrefab(skeletonPrefab);
            if (kind == CoreKind.Elite) core.ServerMakeElite();
            spawned.Add(obj);

            core.ServerMakeCore(fodder);
            if (seating && !Occupancy.TryResettle(core, room, out string blame))
            {
                LeaveOut(core, blame);
                return null;
            }
            NoteSpawnRoom(core, room);
            if (arrange) ArrangeScreen(room, fodder, core.transform.position, front, right);
            return core;
        }

        private static void ArrangeScreen(DungeonLayout.Room room, List<EnemyBrain> fodder, Vector3 back, Vector3 front, Vector3 right)
        {
            var melee = new List<EnemyBrain>();
            var flank = new List<EnemyBrain>();
            foreach (var f in fodder)
            {
                if (f == null || f.IsDead) continue;
                (f.AttackReach <= 3.5f && melee.Count < CoreScreenMax ? melee : flank).Add(f);
            }
            for (int i = 0; i < melee.Count; i++)
            {
                float k = i - (melee.Count - 1) * 0.5f;
                Place(melee[i], room, back + front * (CoreScreenGap + Mathf.Abs(k) * 0.25f) + right * k * CoreScreenSpacing, front);
            }
            for (int i = 0; i < flank.Count; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Place(flank[i], room, back + right * side * (CoreFlankGap + i / 2 * 1.4f) + front * 0.8f, front);
            }
        }

        private static void Place(EnemyBrain who, DungeonLayout.Room room, Vector3 at, Vector3 facing)
        {
            if (Occupancy.Seat(who, at, room, ScreenSlack, out var seat)) who.ServerDebugPlace(seat);
            who.transform.rotation = Quaternion.LookRotation(facing);
        }

        public EnemyBrain ServerDebugRoomCore(CoreKind kind, Vector3 entry, List<EnemyBrain> fodder)
        {
            if (!IsServer || Layout == null) return null;
            var room = Layout.RoomAt(entry) ?? Layout.Rooms[Mathf.Min(1, Layout.Rooms.Count - 1)];
            return SpawnCore(Layout, room, fodder, Mathf.Max(1, NetworkManager.ConnectedClientsIds.Count), true, entry, kind);
        }
    }
}
