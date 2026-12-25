using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Core;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const float CaptiveHold = 1f, CaptiveBeat = 0.5f, SweepHurt = 40f, SweepTierHurt = 14f, SweepSmite = 100f, SweepTierSmite = 30f;

        private static readonly StatType[] BloodStats = { StatType.ATT, StatType.DEF, StatType.DEX, StatType.SPD };

        private readonly Dictionary<int, List<EnemyBrain>> captives = new Dictionary<int, List<EnemyBrain>>();
        private float nextCaptiveBeat;

        private void ResetMechanicRooms()
        {
            captives.Clear();
            floods.Clear();
            bowls.Clear();
            kennels.Clear();
            boiling.Clear();
            ResetTeamrooms();
        }

        private void SetupMechanicRoom(DungeonLayout.Room room)
        {
            var spots = room.FeatureSpots;
            if (spots.Count == 0) return;
            switch (room.Feature)
            {
                case RoomFeature.FloodgateLock: case RoomFeature.GibbetCages: case RoomFeature.AlchemistWorkshop: case RoomFeature.GhoulKennel: case RoomFeature.OssuaryLift: case RoomFeature.WardingBell: case RoomFeature.ScryingPool: case RoomFeature.PressureVault:
                    SetupWorkroom(room);
                    break;
                case RoomFeature.PilloryYard when spots.Count >= 4 && sideShrinePrefab != null:
                    SpawnCaptives(room.Id, spots.GetRange(1, 3), room.Center);
                    SpawnShrine(SideShrine.Kind.Pillory, room, spots[0], 0, room.Id);
                    break;
                case RoomFeature.CollapsedMine when spots.Count >= 2 && sideShrinePrefab != null:
                    SpawnShrine(SideShrine.Kind.OreCart, room, spots[0], 0, room.Id, Quaternion.LookRotation(spots[1] - spots[0])).RollEnd.Value = spots[1];
                    break;
                case RoomFeature.OssuaryMaze when sideShrinePrefab != null:
                    SpawnShrine(SideShrine.Kind.Pedestal, room, spots[0], (int)Relics.Random(), room.Id);
                    break;
                case RoomFeature.BloodwellAltar when sideShrinePrefab != null:
                    SpawnShrine(SideShrine.Kind.Bloodwell, room, spots[0], (int)BloodStats[Mathf.Abs(room.DecorSeed) % BloodStats.Length], room.Id);
                    break;
                case RoomFeature.ClockworkHall when chestPrefab != null:
                {
                    var face = room.Center - spots[0];
                    face.y = 0f;
                    var rot = face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : Quaternion.identity;
                    var chest = Spawn(chestPrefab, DropSpots.ClearForChest(spots[0], room), rot);
                    chest.GetComponent<Chest>().SetLootPrefab(lootPrefab);
                    spawned.Add(chest);
                    break;
                }
            }
        }

        private List<EnemyBrain> SpawnCaptives(int id, List<Vector3> spots, Vector3 faceTo)
        {
            var list = new List<EnemyBrain>();
            if (ghoulPrefab == null || Layout == null) return list;
            int players = Mathf.Max(1, NetworkManager.ConnectedClientsIds.Count);
            foreach (var spot in spots)
            {
                var face = faceTo - spot;
                face.y = 0f;
                var obj = Spawn(ghoulPrefab, spot, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : Quaternion.identity);
                var brain = obj.GetComponent<EnemyBrain>();
                brain.ServerScale(players, Layout.Depth);
                brain.NoLoot = true;
                brain.ServerStun(CaptiveHold);
                obj.GetComponent<Health>().DamagedServer += (lost, by) => ReleaseCaptives(id, false);
                spawned.Add(obj);
                list.Add(brain);
            }
            captives[id] = list;
            return list;
        }

        public void ServerFreePrisoner(int id) => ReleaseCaptives(id, true);

        private void ReleaseCaptives(int id, bool reward)
        {
            if (!captives.TryGetValue(id, out var list)) return;
            captives.Remove(id);
            var prisoner = list.Count > 1 ? list[1] : null;
            if (reward && prisoner != null && prisoner.IsSpawned && !prisoner.IsDead)
            {
                var at = prisoner.transform.position;
                int tier = Mathf.RoundToInt(Tier(Layout != null ? Layout.Depth : 0));
                for (int i = 0; i < 3; i++)
                    ServerDropLoot(at + Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.9f + Vector3.up * 0.4f, LootKind.Gold, 25 + 10 * tier);
                ServerDropLoot(at + Vector3.up * 0.4f, LootKind.PotionHP, 2);
                PrisonerFreedRpc(at);
                prisoner.NetworkObject.Despawn();
            }
            foreach (var b in list)
                if (b != null && b.IsSpawned && !b.IsDead) b.ServerAggroNearest();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PrisonerFreedRpc(Vector3 at)
        {
            Art.Sfx.Play(Art.Sound.Chain, at, 1f, 0.9f);
            Art.Sfx.Play(Art.Sound.Growl, at, 0.8f, 1.3f);
            UI.GameHud.ShowCombo(at + Vector3.up * 1.8f, "FREED", new Color(0.95f, 0.85f, 0.5f));
        }

        public int CaptiveCount(int id) => captives.TryGetValue(id, out var l) ? l.FindAll(b => b != null && b.IsSpawned && !b.IsDead).Count : 0;

        private void TickMechanicRooms()
        {
            if (Layout == null) return;
            if (captives.Count > 0 && Time.time >= nextCaptiveBeat)
            {
                nextCaptiveBeat = Time.time + CaptiveBeat;
                foreach (var list in captives.Values)
                    foreach (var b in list)
                        if (b != null && b.IsSpawned && !b.IsDead) b.ServerStun(CaptiveHold);
            }
            TickClockwork();
            TickKennels();
        }

        private void TickClockwork()
        {
            double now = Pendulum.Clock;
            foreach (var room in Layout.Rooms)
            {
                if (room.Feature != RoomFeature.ClockworkHall || room.FeatureSpots.Count < 4 || !Occupied(room)) continue;
                for (int i = 1; i < room.FeatureSpots.Count; i++)
                {
                    if (!ClockworkHall.Sweeping(i, now)) continue;
                    var pillar = room.FeatureSpots[i];
                    foreach (var h in Health.All)
                    {
                        if (h == null || !h.IsAlive || h.Team == Team.Props || !ClockworkHall.Hits(pillar, i, now, h.Center)) continue;
                        if (bladeHitAt.TryGetValue(h, out float t) && Time.time - t < 0.9f) continue;
                        bladeHitAt[h] = Time.time;
                        var push = ClockworkHall.Push(pillar, h.Center);
                        float tier = Tier(Layout.Depth);
                        if (h.Team == Team.Players)
                        {
                            h.Unavoidable().ServerDamage(TrapHurt(SweepHurt + SweepTierHurt * tier), h.Center);
                            if (h.TryGetComponent<KnockbackReceiver>(out var k)) k.KnockbackRpc(push * 11f + Vector3.up * 3f);
                        }
                        else
                        {
                            h.ServerDamage(SweepSmite + SweepTierSmite * tier, h.Center);
                            if (h.TryGetComponent<ICrowdControl>(out var cc)) cc.ServerKnockback(push * 8f);
                            if (!h.IsAlive) EnvKillRpc(h.Center, 0);
                        }
                        BladeHitFxRpc(h.Center);
                    }
                }
            }
        }

        public List<EnemyBrain> ServerDebugCaptives(int id, Vector3 at, Vector3 faceTo)
        {
            var spots = new List<Vector3> { at + Vector3.left * 3f, at, at + Vector3.right * 3f };
            return SpawnCaptives(id, spots, faceTo);
        }
    }
}
