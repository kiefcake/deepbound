using System.Collections.Generic;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const float VaultWall = 1.4f;
        public const int VaultFoeCap = 4;

        private sealed class VaultSite
        {
            public Vector3 Coffer;
            public List<Vector3> Doors;
            public readonly List<EnemyBrain> Foes = new List<EnemyBrain>();
            public int Trickled;
            public bool Opened;
        }

        public static int VaultTrickleBudget(int players) => 2 + 2 * Mathf.Max(1, players);

        private readonly Dictionary<int, VaultSite> vaults = new Dictionary<int, VaultSite>();

        private void SetupVault(DungeonLayout.Room room)
        {
            var spots = room.FeatureSpots;
            if (spots.Count < 4 || sideShrinePrefab == null) return;
            if (!VaultSolvable(room, spots[0], spots[1], spots[2], spots[3], out var coffer, out var plateA, out var plateB, out var brazier, out string why))
            {
                Debug.LogWarning("[Director] pressure vault in room " + room.Id + " left out: " + why);
                return;
            }
            SpawnVault(room.Id, coffer, plateA, plateB, brazier, DoorPoints(room));
        }

        private const float VaultFloor = 0.6f, VaultDrift = 0.3f, VaultBrazierRoam = 1.35f;

        private static bool VaultSolvable(DungeonLayout.Room room, Vector3 cofferWant, Vector3 plateAWant, Vector3 plateBWant, Vector3 brazierWant,
            out Vector3 coffer, out Vector3 plateA, out Vector3 plateB, out Vector3 brazier, out string why)
        {
            bool ok = VaultSpot(room, cofferWant, out coffer) & VaultSpot(room, plateAWant, out plateA) & VaultSpot(room, plateBWant, out plateB);
            brazier = brazierWant;
            if (!ok)
            {
                why = "a plate or the coffer has no walkable floor under it";
                return false;
            }
            if (!Walkable(coffer, plateA) || !Walkable(coffer, plateB))
            {
                why = "a plate cannot be walked to from the coffer";
                return false;
            }
            for (int ring = 0; ring * Occupancy.Step <= VaultBrazierRoam; ring++)
            {
                int around = ring == 0 ? 1 : 8 + ring * 2;
                for (int k = 0; k < around; k++)
                {
                    float a = k * Mathf.PI * 2f / around;
                    var want = brazierWant + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (ring * Occupancy.Step);
                    if (!VaultSpot(room, want, out brazier)) continue;
                    if (!NavMesh.Raycast(brazier, plateA, out _, NavMesh.AllAreas) || !NavMesh.Raycast(brazier, plateB, out _, NavMesh.AllAreas))
                    {
                        why = null;
                        return true;
                    }
                }
            }
            brazier = brazierWant;
            why = "no brazier spot within " + VaultBrazierRoam + " m has a clear slide to a plate";
            return false;
        }

        private static bool Walkable(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        private static bool VaultSpot(DungeonLayout.Room room, Vector3 want, out Vector3 at)
        {
            at = want;
            if (!NavMesh.SamplePosition(want, out var hit, VaultFloor, NavMesh.AllAreas) || !room.Contains(hit.position, -VaultWall)) return false;
            var drift = hit.position - want;
            drift.y = 0f;
            if (drift.sqrMagnitude > VaultDrift * VaultDrift) return false;
            at = new Vector3(want.x, hit.position.y, want.z);
            return true;
        }

        public SideShrine SpawnVault(int group, Vector3 coffer, Vector3 plateA, Vector3 plateB, Vector3 brazier, List<Vector3> doors)
        {
            vaults[group] = new VaultSite { Coffer = coffer, Doors = doors };
            SpawnTeamShrine(SideShrine.Kind.VaultPlate, plateA, group, Face(plateA, coffer));
            SpawnTeamShrine(SideShrine.Kind.VaultPlate, plateB, group, Face(plateB, coffer));
            SpawnTeamShrine(SideShrine.Kind.VaultBrazier, brazier, group, Face(brazier, coffer)).Slide.Value = brazier;
            return SpawnTeamShrine(SideShrine.Kind.VaultCoffer, coffer, group, FacingRoom(group, coffer));
        }

        public bool VaultCanSlide(int group, Vector3 to)
        {
            var room = RoomOf(group);
            if (room != null && !room.Contains(to, -VaultWall)) return false;
            return NavMesh.SamplePosition(to, out _, 1f, NavMesh.AllAreas);
        }

        public EnemyBrain ServerVaultTrickle(int group)
        {
            if (!vaults.TryGetValue(group, out var site) || site.Opened || Layout == null) return null;
            site.Foes.RemoveAll(b => b == null || !b.IsSpawned || b.IsDead);
            int players = Mathf.Max(1, NetworkManager.ConnectedClientsIds.Count);
            int cap = Mathf.Min(VaultFoeCap, 1 + players);
            if (site.Foes.Count >= cap || site.Trickled >= VaultTrickleBudget(players)) return null;
            var door = site.Doors != null && site.Doors.Count > 0 ? site.Doors[Random.Range(0, site.Doors.Count)] : site.Coffer;
            var raised = ServerSpawnPackList(door, 1, false);
            foreach (var b in raised) b.ServerAggroNearest();
            site.Foes.AddRange(raised);
            site.Trickled += raised.Count;
            return raised.Count > 0 ? raised[0] : null;
        }

        public void ServerVaultOpen(int group)
        {
            if (!vaults.TryGetValue(group, out var site) || site.Opened) return;
            site.Opened = true;
            var room = RoomOf(group);
            var face = (room != null ? room.Center : site.Coffer) - site.Coffer;
            face.y = 0f;
            var rot = face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : Quaternion.identity;
            if (chestPrefab != null)
            {
                var chest = Spawn(chestPrefab, DropSpots.Hold(site.Coffer), rot);
                chest.GetComponent<Chest>().SetLootPrefab(lootPrefab);
                spawned.Add(chest);
            }
            var front = site.Coffer + rot * Vector3.forward * 1.8f;
            ServerDropLoot(front, LootKind.Sigil, 1);
            float tier = Tier(Layout != null ? Layout.Depth : 0);
            for (int i = 0; i < 4; i++) ServerDropLoot(front + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.9f, LootKind.Gold, 18 + 8 * (int)tier);
        }

        public bool VaultOccupied(int group, Vector3 coffer, float near)
        {
            var room = RoomOf(group);
            if (room != null) return Occupied(room);
            foreach (var p in PlayerLife.All)
                if (p != null && p.Targetable && (p.transform.position - coffer).sqrMagnitude <= near * near) return true;
            return false;
        }

        public int VaultTrickled(int group) => vaults.TryGetValue(group, out var site) ? site.Trickled : 0;

        public bool VaultOpened(int group) => vaults.TryGetValue(group, out var site) && site.Opened;

        public List<EnemyBrain> VaultFoes(int group) => vaults.TryGetValue(group, out var site) ? site.Foes : null;

        public SideShrine ServerDebugVault(Vector3 coffer, Vector3 plateA, Vector3 plateB, Vector3 brazier, List<Vector3> doors) => SpawnVault(9987, coffer, plateA, plateB, brazier, doors);
    }
}
