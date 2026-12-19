using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const float FlameDelay = 1.1f, AlchemyRadius = 3.4f, AlchemyHurt = 46f, AlchemyTierHurt = 14f, AlchemySmite = 90f, KennelWakeSense = 8f, KennelBeat = 0.3f, PrisonerThanks = 1.2f;
        public const int SiltMin = 2, SiltMax = 3;

        private sealed class FloodSite
        {
            public Vector3 Chest;
            public List<Vector3> Silt;
        }

        private sealed class KennelSite
        {
            public List<EnemyBrain> Ghouls;
            public Vector3 Centre;
            public bool Open, Paid;
            public float CheckedAt;
        }

        private readonly Dictionary<int, FloodSite> floods = new Dictionary<int, FloodSite>();
        private readonly Dictionary<int, Breakable> bowls = new Dictionary<int, Breakable>();
        private readonly Dictionary<int, KennelSite> kennels = new Dictionary<int, KennelSite>();
        private readonly HashSet<int> boiling = new HashSet<int>();
        private float nextKennelBeat;

        public List<EnemyBrain> LastDrowned { get; private set; } = new List<EnemyBrain>();

        private void SetupWorkroom(DungeonLayout.Room room)
        {
            var spots = room.FeatureSpots;
            switch (room.Feature)
            {
                case RoomFeature.FloodgateLock when spots.Count >= 6 && sideShrinePrefab != null:
                    SpawnFloodgate(room.Id, spots[0], spots[2], spots.GetRange(3, 3));
                    break;
                case RoomFeature.GibbetCages when breakablePrefab != null:
                {
                    var rng = new System.Random(room.DecorSeed);
                    var contents = new List<int> { 0, 1, 2 };
                    if (spots.Count > 3) contents.Add(3);
                    var heights = new List<int>();
                    for (int i = 0; i < spots.Count; i++) heights.Add(i);
                    Shuffle(contents, rng);
                    Shuffle(heights, rng);
                    for (int i = 0; i < spots.Count; i++) ServerSpawnGibbet(spots[i], heights[i], contents[i]);
                    break;
                }
                case RoomFeature.AlchemistWorkshop when spots.Count >= 3 && sideShrinePrefab != null && breakablePrefab != null:
                    SpawnWorkshop(room.Id, spots[0], spots[1], spots[2]);
                    break;
                case RoomFeature.OssuaryLift: SetupLift(room); break;
                case RoomFeature.WardingBell: SetupWardingBell(room); break;
                case RoomFeature.ScryingPool: SetupScrying(room); break;
                case RoomFeature.PressureVault: SetupVault(room); break;
                case RoomFeature.GhoulKennel when spots.Count >= 6 && sideShrinePrefab != null && ghoulPrefab != null:
                    SpawnKennel(room.Id, spots[0], spots.GetRange(1, 4), room.Center);
                    if (chestPrefab != null)
                    {
                        var face = room.Center - spots[5];
                        face.y = 0f;
                        var rot = face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : Quaternion.identity;
                        var chest = Spawn(chestPrefab, DropSpots.ClearForChest(spots[5], rot, room), rot);
                        chest.GetComponent<Chest>().SetLootPrefab(lootPrefab);
                        spawned.Add(chest);
                        ServerDropLoot(spots[5] + rot * Vector3.forward * 1.6f + Vector3.up * 0.4f, LootKind.Key, (int)KeyKind.Bone);
                    }
                    break;
            }
        }

        private static void Shuffle<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        public SideShrine SpawnFloodgate(int group, Vector3 valveAt, Vector3 chestAt, List<Vector3> silt)
        {
            floods[group] = new FloodSite { Chest = chestAt, Silt = silt };
            var obj = Instantiate(sideShrinePrefab, valveAt, FacingRoom(group, valveAt));
            var valve = obj.GetComponent<SideShrine>();
            obj.Spawn(destroyWithScene: true);
            valve.Type.Value = SideShrine.Kind.Valve;
            valve.Group.Value = group;
            spawned.Add(obj);
            return valve;
        }

        private Quaternion FacingRoom(int group, Vector3 at)
        {
            var room = RoomOf(group);
            var face = room != null ? room.Center - at : Vector3.zero;
            face.y = 0f;
            return face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : Quaternion.identity;
        }

        private DungeonLayout.Room RoomOf(int group) => Layout != null && group >= 0 && group < Layout.Rooms.Count ? Layout.Rooms[group] : null;

        public void ServerDrain(int group, Vector3 valveAt)
        {
            if (!floods.TryGetValue(group, out var site) || Layout == null) return;
            var room = RoomOf(group);
            var rot = FacingRoom(group, site.Chest);
            if (chestPrefab != null)
            {
                var chest = Spawn(chestPrefab, room != null ? DropSpots.ClearForChest(site.Chest, rot, room) : site.Chest, rot);
                chest.GetComponent<Chest>().SetLootPrefab(lootPrefab);
                spawned.Add(chest);
            }
            LastDrowned = new List<EnemyBrain>();
            if (lampreyPrefab == null) return;
            int players = Mathf.Max(1, NetworkManager.ConnectedClientsIds.Count);
            int count = Mathf.Min(site.Silt.Count, Random.Range(SiltMin, SiltMax + 1));
            var points = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = site.Silt[i];
                var obj = Spawn(lampreyPrefab, site.Silt[i], Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                var brain = obj.GetComponent<EnemyBrain>();
                brain.ServerScale(players, Layout.Depth);
                brain.ServerStun(EnemyBrain.RiseSeconds);
                brain.ServerAggroNearest();
                spawned.Add(obj);
                LastDrowned.Add(brain);
            }
            SiltRiseRpc(points);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SiltRiseRpc(Vector3[] points)
        {
            foreach (var p in points)
            {
                Telegraph.Show(p, 1.1f, 0.5f, null);
                Vfx.Smoke(p + Vector3.up * 0.2f, 3, 0.8f, 1.4f);
            }
            if (points.Length > 0) Sfx.Play(Sound.Slime, points[0], 1f, 0.6f);
        }

        public Breakable ServerSpawnGibbet(Vector3 at, int index, int content)
        {
            var obj = Instantiate(breakablePrefab, at, Quaternion.identity);
            var chain = obj.GetComponent<Breakable>();
            chain.Type.Value = Breakable.Kind.GibbetChain;
            chain.Cage.Value = (byte)(index | (content == 1 ? Breakable.PrisonerFlag : 0));
            chain.CageContent = content;
            chain.SetLootPrefab(lootPrefab);
            obj.Spawn(destroyWithScene: true);
            spawned.Add(obj);
            return chain;
        }

        public void ServerGibbetLand(int content, Vector3 at)
        {
            if (Layout == null) return;
            float tier = Tier(Layout.Depth);
            foreach (var h in Health.All.ToArray())
            {
                if (h == null || !h.IsAlive || h.Team == Team.Props || Mathf.Abs(h.transform.position.y - at.y) > 2f) continue;
                var flat = h.transform.position - at;
                flat.y = 0f;
                if (flat.magnitude > Breakable.GibbetRadius) continue;
                h.ServerDamage(TrapHurt(30f + 10f * tier), at);
            }
            var drop = at + Vector3.up * 0.5f;
            switch (content)
            {
                case 0:
                    LootDrop.ServerSpawnFromTable(lootPrefab, LootTable.Chest, drop, 1f + 0.5f * tier, Difficulty.FixedLootShare(Difficulty.Party));
                    for (int i = 0; i < 3; i++) ServerDropLoot(drop + Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.9f, LootKind.Gold, 14 + 6 * (int)tier);
                    break;
                case 3:
                    for (int i = 0; i < 4; i++) ServerDropLoot(drop + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.9f, LootKind.Gold, 10 + 4 * (int)tier);
                    break;
                case 1:
                    StartCoroutine(ServerThanks(at, tier));
                    break;
                case 2:
                    SpringCageMimic(at);
                    break;
            }
        }

        private IEnumerator ServerThanks(Vector3 at, float tier)
        {
            if (ghoulPrefab == null) yield break;
            var obj = Spawn(ghoulPrefab, at, Quaternion.identity);
            var prisoner = obj.GetComponent<EnemyBrain>();
            prisoner.ServerScale(1, Layout.Depth);
            prisoner.NoLoot = true;
            prisoner.ServerStun(PrisonerThanks + 1f);
            spawned.Add(obj);
            yield return new WaitForSeconds(PrisonerThanks);
            if (prisoner == null || !prisoner.IsSpawned || prisoner.IsDead) yield break;
            for (int i = 0; i < 3; i++) ServerDropLoot(at + Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.9f + Vector3.up * 0.4f, LootKind.Gold, 20 + 8 * (int)tier);
            PrisonerFreedRpc(at);
            prisoner.NetworkObject.Despawn();
        }

        private void SpringCageMimic(Vector3 at)
        {
            if (mimicPrefab == null) return;
            Health victim = null;
            float best = 14f;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                float d = Vector3.Distance(p.transform.position, at);
                if (d < best) { best = d; victim = p.Health; }
            }
            var obj = Spawn(mimicPrefab, at, Quaternion.identity);
            var mimic = obj.GetComponent<MimicBrain>();
            mimic.ServerScale(Mathf.Max(1, NetworkManager.ConnectedClientsIds.Count), Layout.Depth);
            spawned.Add(obj);
            if (victim != null && best < 3f) mimic.ServerAmbush(victim);
            else mimic.ServerAggroNearest();
        }

        public void SpawnWorkshop(int group, Vector3 bowlAt, Vector3 vatA, Vector3 vatB)
        {
            boiling.Remove(group);
            var obj = Instantiate(breakablePrefab, bowlAt, Quaternion.identity);
            var bowl = obj.GetComponent<Breakable>();
            bowl.Type.Value = Breakable.Kind.AlchemyBowl;
            bowl.Cage.Value = (byte)group;
            bowl.WorkGroup = group;
            obj.Spawn(destroyWithScene: true);
            spawned.Add(obj);
            bowls[group] = bowl;
            SpawnVat(vatA, bowlAt, 0, group);
            SpawnVat(vatB, bowlAt, 1, group);
        }

        private SideShrine SpawnVat(Vector3 at, Vector3 bowlAt, int choice, int group)
        {
            var face = bowlAt - at;
            face.y = 0f;
            var obj = Instantiate(sideShrinePrefab, at, Quaternion.LookRotation(face));
            var vat = obj.GetComponent<SideShrine>();
            obj.Spawn(destroyWithScene: true);
            vat.Type.Value = SideShrine.Kind.Vat;
            vat.Choice.Value = choice;
            vat.Group.Value = group;
            vat.Anchor.Value = bowlAt;
            spawned.Add(obj);
            return vat;
        }

        public void ServerAlchemyReward(int group)
        {
            RetireVats(group);
            if (!bowls.TryGetValue(group, out var bowl) || bowl == null || !bowl.IsSpawned) return;
            var at = bowl.transform.position + Vector3.up * 1.4f;
            bowls.Remove(group);
            int roll = Random.Range(0, 4);
            int added = 0;
            if (roll < 2)
            {
                var kind = roll == 0 ? Flasks.Kind.Frost : Flasks.Kind.Holy;
                foreach (var p in PlayerLife.All)
                    if (p != null && p.TryGetComponent<Flasks>(out var flasks)) added += flasks.ServerAdd(kind, 2);
            }
            if (added == 0) ServerDropLoot(at, roll == 2 ? (LootKind)Random.Range((int)LootKind.PotionATT, (int)LootKind.PotionWIS + 1) : LootKind.PotionAll, 1);
            AlchemyDoneRpc(at);
            bowl.NetworkObject.Despawn();
        }

        public void ServerAlchemyBoil(int group)
        {
            if (!bowls.TryGetValue(group, out var bowl) || bowl == null || !bowl.IsSpawned || !boiling.Add(group)) return;
            StartCoroutine(AlchemyBlast(group, bowl));
        }

        private IEnumerator AlchemyBlast(int group, Breakable bowl)
        {
            var at = bowl.transform.position + Vector3.up * 0.8f;
            AlchemyWarnRpc(at);
            yield return new WaitForSeconds(FlameDelay);
            float tier = Layout != null ? Tier(Layout.Depth) : 0f;
            foreach (var h in CombatQuery.Circle(at, AlchemyRadius, Team.Players))
            {
                h.ServerDamage(TrapHurt(AlchemyHurt + AlchemyTierHurt * tier), at);
                var push = h.transform.position - at;
                push.y = 0f;
                if (h.TryGetComponent<KnockbackReceiver>(out var k)) k.KnockbackRpc(push.normalized * 9f + Vector3.up * 4f);
            }
            foreach (var h in CombatQuery.Circle(at, AlchemyRadius, Team.Enemies))
            {
                h.ServerDamage(AlchemySmite + 30f * tier, at);
                if (h.TryGetComponent<ICrowdControl>(out var cc)) cc.ServerKnockback((h.transform.position - at).WithY0().normalized * 8f);
            }
            AlchemyBlastRpc(at);
            RetireVats(group);
            bowls.Remove(group);
            if (bowl != null && bowl.IsSpawned) bowl.NetworkObject.Despawn();
        }

        private void RetireVats(int group)
        {
            foreach (var s in SideShrine.All)
                if (s != null && s.IsSpawned && s.Type.Value == SideShrine.Kind.Vat && s.Group.Value == group) s.Spent.Value = true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void AlchemyWarnRpc(Vector3 at)
        {
            Telegraph.Show(at, AlchemyRadius, FlameDelay, null);
            Sfx.Play(Sound.Fire, at, 1f, 1.8f);
            Vfx.Embers(at, 16, new Color(1f, 0.6f, 0.2f), 3f, 0.05f, FlameDelay);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void AlchemyBlastRpc(Vector3 at)
        {
            var fire = new Color(1f, 0.55f, 0.25f);
            Sfx.Play(Sound.Slam, at, 1f, 1f);
            Sfx.Play(Sound.Shatter, at, 0.8f, 0.8f);
            Vfx.Flash(at, fire, 10f, 10f, 0.6f);
            Vfx.Fireball(at, AlchemyRadius * 0.6f, fire);
            Vfx.Ring(at - Vector3.up * 0.6f, AlchemyRadius, fire, 0.4f);
            Vfx.Smoke(at, 5, 1f, 2f);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < 14f) local.AddShake(0.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void AlchemyDoneRpc(Vector3 at)
        {
            Sfx.Play(Sound.Relic, at, 1f, 1.1f);
            Sfx.Play(Sound.Potion, at, 1f, 0.9f);
            Vfx.Embers(at, 26, new Color(1f, 0.9f, 0.5f), 4f, 0.05f, 1f);
            Vfx.Flash(at, new Color(1f, 0.9f, 0.5f), 4f, 7f, 0.5f);
            UI.GameHud.Feed("The brews settle into a finished draught", new Color(1f, 0.9f, 0.5f));
        }

        public SideShrine SpawnKennel(int group, Vector3 leverAt, List<Vector3> pens, Vector3 faceTo)
        {
            int players = Mathf.Max(1, NetworkManager.ConnectedClientsIds.Count);
            var site = new KennelSite { Ghouls = new List<EnemyBrain>(), Centre = faceTo, CheckedAt = Time.time };
            foreach (var pen in pens)
            {
                var face = faceTo - pen;
                face.y = 0f;
                var obj = Spawn(ghoulPrefab, pen, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : Quaternion.identity);
                var brain = obj.GetComponent<EnemyBrain>();
                brain.ServerScale(players, Layout != null ? Layout.Depth : 0);
                brain.NoLoot = true;
                brain.ServerRest(face, RestPose.Sleep);
                spawned.Add(obj);
                site.Ghouls.Add(brain);
            }
            kennels[group] = site;
            var leverObj = Instantiate(sideShrinePrefab, leverAt, FacingRoom(group, leverAt));
            var lever = leverObj.GetComponent<SideShrine>();
            leverObj.Spawn(destroyWithScene: true);
            lever.Type.Value = SideShrine.Kind.Lever;
            lever.Group.Value = group;
            spawned.Add(leverObj);
            return lever;
        }

        public void ServerKennelOpen(int group)
        {
            if (!kennels.TryGetValue(group, out var site) || site.Open) return;
            site.Open = true;
            foreach (var g in site.Ghouls)
                if (g != null && g.IsSpawned && !g.IsDead) g.ServerAggroNearest();
        }

        public List<EnemyBrain> KennelGhouls(int group) => kennels.TryGetValue(group, out var site) ? site.Ghouls : null;

        private void TickKennels()
        {
            if (kennels.Count == 0 || Time.time < nextKennelBeat) return;
            nextKennelBeat = Time.time + KennelBeat;
            foreach (var site in kennels.Values)
            {
                if (site.Paid) continue;
                bool alive = false, struck = false, asleep = false;
                foreach (var g in site.Ghouls)
                {
                    if (g == null || !g.IsSpawned || g.IsDead) continue;
                    alive = true;
                    asleep |= g.IsResting;
                    struck |= g.TryGetComponent<Health>(out var hurtBody) && hurtBody.LastHurtTime > site.CheckedAt;
                }
                site.CheckedAt = Time.time;
                if (!alive)
                {
                    if (site.Open) PayKennel(site);
                    continue;
                }
                if (!asleep || site.Open) continue;
                var loud = struck ? NearestPlayer(site.Centre) : null;
                foreach (var g in site.Ghouls)
                {
                    if (g == null || !g.IsSpawned || g.IsDead || !g.IsResting) continue;
                    foreach (var p in PlayerLife.All)
                    {
                        if (p == null || !p.Targetable || !p.TryGetComponent<FirstPersonMotor>(out var motor) || !motor.IsSprinting) continue;
                        if (Vector3.Distance(p.transform.position, g.transform.position) < KennelWakeSense) { loud = p.Health; break; }
                    }
                }
                if (loud == null) continue;
                foreach (var g in site.Ghouls)
                    if (g != null && g.IsSpawned && !g.IsDead) g.ServerHear(loud);
                KennelHowlRpc(site.Centre);
            }
        }

        private static Health NearestPlayer(Vector3 at)
        {
            Health best = null;
            float bestDistance = float.MaxValue;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                float d = (p.transform.position - at).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = p.Health; }
            }
            return best;
        }

        private void PayKennel(KennelSite site)
        {
            site.Paid = true;
            float tier = Layout != null ? Tier(Layout.Depth) : 0f;
            var at = site.Centre + Vector3.up * 0.4f;
            for (int i = 0; i < 6; i++) ServerDropLoot(at + Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * 1.4f, LootKind.Gold, 22 + 9 * (int)tier);
            ServerDropLoot(at, LootKind.Sigil, 1);
            ServerDropLoot(at + Vector3.right * 0.8f, LootKind.Key, (int)KeyKind.Iron);
            ServerFeedAll("The kennel falls silent", new Color(0.95f, 0.75f, 0.45f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void KennelHowlRpc(Vector3 at)
        {
            Sfx.Play(Sound.Growl, at + Vector3.up, 1f, 0.7f);
            Sfx.Play(Sound.Chain, at + Vector3.up, 1f, 0.8f);
        }

        public SideShrine ServerDebugKennel(Vector3 leverAt, List<Vector3> pens, Vector3 faceTo) => SpawnKennel(9998, leverAt, pens, faceTo);
    }
}
