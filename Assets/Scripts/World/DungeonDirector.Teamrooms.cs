using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const float LiftRiders = 2.2f, LiftWaveRing = 5.5f, WardStun = 4f, WardDelay = 3f, WardDoorInset = 1.8f, WardReach = 14f, ScryRise = 1.4f;

        public static readonly float[] LiftWaveMarks = { 0.15f, 0.5f, 0.8f };

        private sealed class LiftSite
        {
            public SideShrine Crank;
            public Vector3 Winch, Deck, Alcove;
            public readonly List<EnemyBrain> Foes = new List<EnemyBrain>();
            public int Waves;
            public bool Descended, Rousing;
        }

        private sealed class WardSite
        {
            public Breakable Bell;
            public SideShrine Rope;
            public Vector3 Centre;
            public List<Vector3> Doors;
            public readonly List<EnemyBrain> Wave = new List<EnemyBrain>();
            public bool Rung, Paid;
        }

        public readonly NetworkVariable<bool> Scried = new NetworkVariable<bool>();

        private readonly Dictionary<int, LiftSite> lifts = new Dictionary<int, LiftSite>();
        private readonly Dictionary<int, WardSite> wards = new Dictionary<int, WardSite>();
        private readonly Dictionary<int, List<EnemyBrain>> scried = new Dictionary<int, List<EnemyBrain>>();
        private int roomEpoch;

        private void ResetTeamrooms()
        {
            roomEpoch++;
            lifts.Clear();
            wards.Clear();
            scried.Clear();
            vaults.Clear();
        }

        private void SetupLift(DungeonLayout.Room room)
        {
            var spots = room.FeatureSpots;
            if (spots.Count >= 3 && sideShrinePrefab != null) SpawnLift(room.Id, spots[0], spots[1], spots[2]);
        }

        private void SetupWardingBell(DungeonLayout.Room room)
        {
            var spots = room.FeatureSpots;
            if (spots.Count >= 2 && sideShrinePrefab != null && breakablePrefab != null) SpawnWardingBell(room.Id, spots[0], spots[1], DoorPoints(room), room.Center);
        }

        private void SetupScrying(DungeonLayout.Room room)
        {
            if (room.FeatureSpots.Count >= 1 && sideShrinePrefab != null) SpawnScrying(room.Id, room.FeatureSpots[0]);
        }

        private SideShrine SpawnTeamShrine(SideShrine.Kind kind, Vector3 at, int group, Quaternion rot)
        {
            var obj = Instantiate(sideShrinePrefab, at, rot);
            var shrine = obj.GetComponent<SideShrine>();
            obj.Spawn(destroyWithScene: true);
            shrine.Type.Value = kind;
            shrine.Group.Value = group;
            spawned.Add(obj);
            return shrine;
        }

        private static Quaternion Face(Vector3 from, Vector3 to)
        {
            var d = to - from;
            d.y = 0f;
            return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : Quaternion.identity;
        }

        private static List<Vector3> DoorPoints(DungeonLayout.Room room)
        {
            var list = new List<Vector3>();
            for (int s = 0; s < 4; s++)
            {
                if (!room.Doors[s]) continue;
                var d = DungeonLayout.Dir[s];
                float half = (d.y != 0 ? room.Size.y : room.Size.x) / 2f;
                list.Add(room.Center + new Vector3(d.x, 0f, d.y) * (half - WardDoorInset));
            }
            return list;
        }

        public SideShrine SpawnLift(int group, Vector3 winchAt, Vector3 deckAt, Vector3 alcoveAt)
        {
            var room = RoomOf(group);
            var site = new LiftSite { Winch = winchAt, Deck = deckAt, Alcove = alcoveAt };
            lifts[group] = site;
            site.Crank = SpawnTeamShrine(SideShrine.Kind.Winch, winchAt, group, Face(winchAt, deckAt));
            SpawnTeamShrine(SideShrine.Kind.LiftDeck, deckAt, group, room != null ? Quaternion.LookRotation(new DungeonLayout.RoomFrame(room).Back) : Quaternion.identity);
            SpawnAlcove(site);
            return site.Crank;
        }

        private void SpawnAlcove(LiftSite site)
        {
            float half = DungeonLayout.LiftAlcove / 2f - 1.2f;
            var c = site.Alcove;
            int tier = Mathf.RoundToInt(Layout != null ? Tier(Layout.Depth) : 0f);
            if (chestPrefab != null)
            {
                var at = c + new Vector3(-half, 0f, half);
                var chest = Spawn(chestPrefab, at, Quaternion.LookRotation(c - at));
                chest.GetComponent<Chest>().SetLootPrefab(lootPrefab);
                spawned.Add(chest);
            }
            for (int i = 0; i < 5; i++) ServerDropLoot(c + new Vector3(half, 0.3f, half - i * 0.45f), LootKind.Gold, 14 + 6 * tier, settle: false);
            ServerDropLoot(c + new Vector3(half, 0.3f, -half), LootKind.Sigil, 1, settle: false);
            if (cellarHatchPrefab == null) return;
            var exit = site.Deck - site.Winch;
            exit.y = 0f;
            if (exit.sqrMagnitude < 0.01f) exit = Vector3.forward;
            var rope = Instantiate(cellarHatchPrefab, c + new Vector3(-half, 0f, -half), Quaternion.identity);
            rope.GetComponent<CellarHatch>().Prepare(CellarHatch.Mode.Rope, site.Deck + exit.normalized * (LiftRiders + 0.6f));
            rope.Spawn(destroyWithScene: true);
            spawned.Add(rope);
        }

        public void ServerLiftBegin(int group)
        {
            if (!lifts.TryGetValue(group, out var site) || site.Descended || site.Rousing) return;
            site.Rousing = true;
            StartCoroutine(LiftWaves(site));
        }

        private IEnumerator LiftWaves(LiftSite site)
        {
            int size = Mathf.Clamp(1 + Mathf.Max(1, NetworkManager.ConnectedClientsIds.Count) / 2, 1, 3);
            float start = Random.Range(0f, 360f);
            while (site.Crank != null && site.Crank.IsSpawned && site.Crank.ChannelStart.Value >= 0 && site.Waves < LiftWaveMarks.Length)
            {
                if (site.Crank.CrankFraction >= LiftWaveMarks[site.Waves])
                {
                    var want = site.Deck + Quaternion.Euler(0f, start + site.Waves * 137f, 0f) * Vector3.forward * LiftWaveRing;
                    var raised = ServerSpawnPackList(DropSpots.Stand(site.Deck, want), size, false);
                    foreach (var b in raised) b.ServerAggroNearest();
                    site.Foes.AddRange(raised);
                    site.Waves++;
                }
                yield return null;
            }
            site.Rousing = false;
        }

        public int LiftWavesRaised(int group) => lifts.TryGetValue(group, out var site) ? site.Waves : 0;

        public List<EnemyBrain> LiftFoes(int group) => lifts.TryGetValue(group, out var site) ? site.Foes : null;

        public bool ServerLiftDescend(int group, PlayerLife cranker)
        {
            if (!lifts.TryGetValue(group, out var site) || site.Descended) return false;
            var riders = new List<NetworkPlayer>();
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable || !p.TryGetComponent<NetworkPlayer>(out var np)) continue;
                var flat = p.transform.position - site.Deck;
                float dy = Mathf.Abs(flat.y);
                flat.y = 0f;
                if (p == cranker || (flat.magnitude <= LiftRiders && dy < 2f)) riders.Add(np);
            }
            if (riders.Count == 0) return false;
            site.Descended = true;
            for (int i = 0; i < riders.Count; i++)
                riders[i].RescueRpc(site.Alcove + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * (i == 0 ? 0f : 1.2f) + Vector3.up * 0.15f);
            foreach (var s in SideShrine.All)
                if (s != null && s.IsSpawned && s.Type.Value == SideShrine.Kind.LiftDeck && s.Group.Value == group) s.Spent.Value = true;
            LiftDropRpc(site.Deck, site.Alcove);
            return true;
        }

        public bool LiftDescended(int group) => lifts.TryGetValue(group, out var site) && site.Descended;

        [Rpc(SendTo.ClientsAndHost)]
        private void LiftDropRpc(Vector3 deck, Vector3 alcove)
        {
            var dust = new Color(0.8f, 0.75f, 0.65f);
            Sfx.Play(Sound.Slam, deck, 1f, 0.5f);
            Sfx.Play(Sound.Chain, deck + Vector3.up, 1f, 0.7f);
            Vfx.Smoke(deck + Vector3.up * 0.2f, 6, 1.6f, 2f);
            Vfx.Embers(deck + Vector3.up * 0.3f, 18, dust, 3f, 0.05f, 0.8f);
            Sfx.Play(Sound.Slam, alcove, 1f, 0.7f);
            Vfx.Smoke(alcove + Vector3.up * 0.3f, 6, 1.4f, 2f);
            Vfx.Embers(alcove + Vector3.up * 0.4f, 18, dust, 3f, 0.05f, 0.8f);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, alcove) < 10f) local.AddShake(0.4f);
            UI.GameHud.Feed("The deck drops into the ossuary", new Color(0.9f, 0.85f, 0.7f));
        }

        public SideShrine ServerDebugLift(Vector3 winchAt, Vector3 deckAt, Vector3 alcoveAt) => SpawnLift(9990, winchAt, deckAt, alcoveAt);

        public Breakable SpawnWardingBell(int group, Vector3 bellAt, Vector3 ropeAt, List<Vector3> doors, Vector3 centre)
        {
            var site = new WardSite { Centre = centre, Doors = doors };
            wards[group] = site;
            var obj = Instantiate(breakablePrefab, bellAt, Face(bellAt, centre));
            var bell = obj.GetComponent<Breakable>();
            bell.Type.Value = Breakable.Kind.WardBell;
            bell.WorkGroup = group;
            obj.Spawn(destroyWithScene: true);
            spawned.Add(obj);
            site.Bell = bell;
            site.Rope = SpawnTeamShrine(SideShrine.Kind.WardRope, ropeAt, group, Face(ropeAt, bellAt));
            return bell;
        }

        public void ServerRingWard(int group)
        {
            if (!wards.TryGetValue(group, out var site) || site.Rung) return;
            site.Rung = true;
            if (site.Rope != null && site.Rope.IsSpawned) site.Rope.Spent.Value = true;
            if (site.Bell != null && site.Bell.IsSpawned) site.Bell.Cage.Value++;
            var room = RoomOf(group);
            foreach (var b in EnemyBrain.All)
            {
                if (b == null || !b.IsSpawned || b.IsDead || b is BossBrain) continue;
                bool inside = room != null ? room.Contains(b.transform.position, 3f) : (b.transform.position - site.Centre).magnitude < WardReach;
                if (inside) b.ServerStun(WardStun);
            }
            WardRingRpc(site.Bell != null ? site.Bell.transform.position : site.Centre, site.Doors.ToArray());
            StartCoroutine(WardWave(site, roomEpoch));
        }

        private IEnumerator WardWave(WardSite site, int epoch)
        {
            yield return new WaitForSeconds(WardDelay);
            if (Layout == null || site.Doors.Count == 0 || epoch != roomEpoch) yield break;
            int players = Mathf.Max(1, NetworkManager.ConnectedClientsIds.Count);
            int total = 2 + players + (Layout.Depth >= 6 ? 1 : 0);
            int each = Mathf.Max(2, Mathf.CeilToInt(total / (float)site.Doors.Count));
            for (int i = 0; i < site.Doors.Count; i++)
            {
                var raised = ServerSpawnPackList(site.Doors[i], each, i == 0 && Layout.Depth >= 3);
                foreach (var b in raised) b.ServerAggroNearest();
                site.Wave.AddRange(raised);
            }
            var wait = new WaitForSeconds(0.4f);
            while (epoch == roomEpoch && AnyStanding(site.Wave)) yield return wait;
            if (site.Paid || epoch != roomEpoch) yield break;
            site.Paid = true;
            float tier = Tier(Layout.Depth);
            var at = (site.Bell != null ? site.Bell.transform.position : site.Centre) + Vector3.up * 0.5f;
            for (int i = 0; i < 5; i++) ServerDropLoot(at + Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 1.4f, LootKind.Gold, 20 + 8 * (int)tier);
            ServerDropLoot(at, LootKind.Sigil, 1);
            ServerFeedAll("The bell falls quiet", new Color(0.65f, 0.9f, 0.95f));
        }

        private static bool AnyStanding(List<EnemyBrain> foes)
        {
            foreach (var b in foes) if (b != null && b.IsSpawned && !b.IsDead) return true;
            return false;
        }

        public List<EnemyBrain> WardWaveFoes(int group) => wards.TryGetValue(group, out var site) ? site.Wave : null;

        public bool WardPaid(int group) => wards.TryGetValue(group, out var site) && site.Paid;

        [Rpc(SendTo.ClientsAndHost)]
        private void WardRingRpc(Vector3 bell, Vector3[] doors)
        {
            var ward = new Color(0.55f, 0.9f, 0.95f);
            Sfx.Play(Sound.Toll, bell, 1f, 0.7f);
            Sfx.Play(Sound.Toll, bell, 0.8f, 0.5f);
            Vfx.Ring(bell - Vector3.up * 1.2f, 9f, ward, 0.9f);
            Vfx.Flash(bell, ward, 6f, 12f, 0.6f);
            foreach (var d in doors) Telegraph.Show(d, 2.4f, WardDelay, null);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, bell) < 16f) local.AddShake(0.35f);
            UI.GameHud.Feed("The bell tolls. The doorways answer", ward);
        }

        public Breakable ServerDebugWard(Vector3 bellAt, Vector3 ropeAt, List<Vector3> doors) => SpawnWardingBell(9989, bellAt, ropeAt, doors, bellAt);

        public SideShrine SpawnScrying(int group, Vector3 at)
        {
            var room = RoomOf(group);
            return SpawnTeamShrine(SideShrine.Kind.ScryBasin, at, group, room != null ? FacingRoom(group, at) : Quaternion.identity);
        }

        public void ServerScry(int group, Vector3 basin)
        {
            Scried.Value = true;
            foreach (var p in PlayerLife.All)
                if (p != null && p.TryGetComponent<PlayerProgress>(out var prog)) prog.MapRevealed.Value = true;
            var prefab = lampreyPrefab != null ? lampreyPrefab : ghoulPrefab;
            var raised = new List<EnemyBrain>();
            scried[group] = raised;
            if (prefab == null || Layout == null)
            {
                ScryRpc(basin, new Vector3[0]);
                return;
            }
            int players = Mathf.Max(1, NetworkManager.ConnectedClientsIds.Count);
            int count = players >= 3 ? 2 : 1;
            var points = new Vector3[count];
            float start = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                var want = basin + Quaternion.Euler(0f, start + i * 180f, 0f) * Vector3.forward * 1.9f;
                var at = DropSpots.Stand(basin, want, 0.3f, 0.8f);
                var obj = Instantiate(prefab, at, Face(at, basin));
                var brain = obj.GetComponent<EnemyBrain>();
                brain.PrepareEntrance(EnemyBrain.EntranceKind.Floor, at);
                obj.Spawn(destroyWithScene: true);
                brain.ServerScale(players, Layout.Depth);
                if (i == 0) brain.ServerMakeElite();
                brain.ServerStun(EnemyBrain.RiseSeconds + ScryRise);
                brain.ServerAggroNearest();
                spawned.Add(obj);
                raised.Add(brain);
                points[i] = at;
            }
            ScryRpc(basin, points);
        }

        public List<EnemyBrain> ScryAmbushers(int group) => scried.TryGetValue(group, out var list) ? list : null;

        [Rpc(SendTo.ClientsAndHost)]
        private void ScryRpc(Vector3 basin, Vector3[] rises)
        {
            var water = new Color(0.5f, 0.85f, 0.95f);
            Sfx.Play(Sound.Whisper, basin + Vector3.up, 1f, 0.55f);
            Sfx.Play(Sound.Splash, basin + Vector3.up * 0.5f, 0.9f, 0.7f);
            Vfx.Ring(basin + Vector3.up * 0.7f, 2.6f, water, 0.9f);
            Vfx.Flash(basin + Vector3.up, water, 5f, 10f, 0.7f);
            foreach (var p in rises)
            {
                Telegraph.Show(p, 1.1f, ScryRise, null);
                Vfx.Smoke(p + Vector3.up * 0.2f, 3, 0.8f, 1.4f);
            }
            UI.GameHud.Feed("The pool shows the whole floor. Something stirs beneath it", water);
        }

        public SideShrine ServerDebugScry(Vector3 at) => SpawnScrying(9988, at);
    }
}
