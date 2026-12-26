using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public enum Omen : byte { None = 0, BloodMoon = 1, Famine = 2, GlassBones = 4, Avarice = 7 }

    public partial class DungeonDirector
    {
        public static readonly Omen[] Omens = { Omen.None, Omen.BloodMoon, Omen.Famine, Omen.GlassBones, Omen.Avarice };

        public const float BloodRiseDelay = 6f, BloodDrainTime = 1.2f, BloodPoolRadius = 1.3f;
        public const int BloodGold = 6, BloodPoolsMax = 8;
        public const float FamineGrace = 10f, FamineDrain = 0.015f, FamineFloor = 0.35f, FamineFeed = 0.08f;
        public const float GlassDamage = 1.5f, ShardRadius = 3.5f, ShardShare = 0.3f, ShardCap = 0.5f, ShardBossCap = 0.02f, ShardDelay = 0.12f;
        public const float HoardRadius = 1.3f, HoardTallySeconds = 25f;
        public const int HoardGold = 20, HoardsMax = 8;

        public readonly NetworkVariable<byte> OmenValue = new NetworkVariable<byte>();
        public readonly NetworkVariable<ulong> HoardsTaken = new NetworkVariable<ulong>();
        public readonly NetworkVariable<ulong> Starving = new NetworkVariable<ulong>();
        public Omen RunOmen => (Omen)OmenValue.Value;
        public static Omen Current => Instance != null ? Instance.RunOmen : Omen.None;

        public static Omen NextOmen(Omen o) => Omens[(System.Array.IndexOf(Omens, o) + 1) % Omens.Length];

        public static string OmenName(Omen o) => o switch
        {
            Omen.BloodMoon => "Blood Moon",
            Omen.Famine => "Famine",
            Omen.GlassBones => "Glass Bones",
            Omen.Avarice => "Avarice",
            _ => "No Omen",
        };

        public static string OmenText(Omen o) => o switch
        {
            Omen.BloodMoon => "more elites; the slain rise as elites unless you stand in their blood, and drained blood pays gold",
            Omen.Famine => "healing is halved and hunger drains you between kills; every kill feeds you; +50% embers",
            Omen.GlassBones => "everyone hits 50% harder; the dead shatter and wound the foes around them",
            Omen.Avarice => "a gold hoard lies in every room; each one taken brings the Tallyman sooner; more foes",
            _ => "",
        };

        public static Color OmenColor(Omen o) => o switch
        {
            Omen.BloodMoon => new Color(0.95f, 0.15f, 0.12f),
            Omen.Famine => new Color(0.75f, 0.6f, 0.3f),
            Omen.GlassBones => new Color(0.7f, 0.95f, 1f),
            Omen.Avarice => new Color(1f, 0.82f, 0.3f),
            _ => new Color(0.6f, 0.62f, 0.7f),
        };

        public static float OmenRenown(Omen o) => o == Omen.None ? 1f : 1.35f;
        public static float OmenElites => Current == Omen.BloodMoon ? 1.5f : 1f;
        public static float OmenCrowd => Current == Omen.Avarice ? 1.25f : 1f;
        public static float OmenEmbers => Current == Omen.Famine ? 1.5f : 1f;

        private struct BloodPool { public int Id; public Vector3 At; public float Born, Drain; }

        private readonly List<BloodPool> bloodPools = new List<BloodPool>();
        private readonly HashSet<ulong> bloodRisen = new HashSet<ulong>();
        private readonly Queue<(Vector3 At, float DeadMax, ulong Killer, float When)> shards = new Queue<(Vector3, float, ulong, float)>();
        private readonly Dictionary<Health, ulong> lastHitBy = new Dictionary<Health, ulong>();
        private readonly Dictionary<ulong, float> lastKill = new Dictionary<ulong, float>();
        private List<Vector3> hoards = new List<Vector3>();
        private int nextPoolId;
        private float famineSince, nextHunger;

        public int BloodPoolCount => bloodPools.Count;
        public int ShardsPending => shards.Count;
        public IReadOnlyList<Vector3> Hoards => hoards;

        public void ServerSetOmen(Omen o)
        {
            if (RunInProgress) return;
            OmenValue.Value = (byte)o;
        }

        public void ServerDebugOmen(Omen o)
        {
            OmenValue.Value = (byte)o;
            ApplyOmen(!InLobby);
        }

        private void ApplyOmen(bool onFloor)
        {
            var o = onFloor ? RunOmen : Omen.None;
            Health.OmenDamageScale = o == Omen.GlassBones ? GlassDamage : 1f;
            Health.OmenPlayerHealScale = o == Omen.Famine ? 0.5f : 1f;
            bloodPools.Clear();
            bloodRisen.Clear();
            shards.Clear();
            lastHitBy.Clear();
            lastKill.Clear();
            famineSince = Time.time;
            hoards = o == Omen.Avarice && Layout != null ? HoardSpots(Layout) : new List<Vector3>();
            if (!IsServer) return;
            HoardsTaken.Value = 0;
            Starving.Value = 0;
        }

        public static List<Vector3> HoardSpots(DungeonLayout layout)
        {
            var spots = new List<Vector3>();
            foreach (var room in layout.Rooms)
            {
                if (spots.Count >= HoardsMax) break;
                if (room.Kind != RoomKind.Combat || room.Peaceful || room.Cellar || room.EnemySpawns.Count == 0) continue;
                spots.Add(room.EnemySpawns[(room.Id * 7) % room.EnemySpawns.Count]);
            }
            return spots;
        }

        public bool HoardTaken(int i) => (HoardsTaken.Value & (1UL << i)) != 0;
        public bool IsStarving(ulong clientId) => (Starving.Value & (1UL << (int)(clientId % 64))) != 0;

        public void ServerOmenDamaged(Health h, float lost, ulong from)
        {
            if (RunOmen == Omen.None || h.Team != Team.Enemies || from == ulong.MaxValue) return;
            lastHitBy[h] = from;
        }

        public void ServerOmenDied(Health h)
        {
            if (RunOmen == Omen.None || InLobby || h.Team != Team.Enemies || !h.TryGetComponent<EnemyBrain>(out var brain)) return;
            bool credited = lastHitBy.TryGetValue(h, out ulong killer);
            lastHitBy.Remove(h);
            bool boss = brain is BossBrain;
            var at = h.transform.position;
            switch (RunOmen)
            {
                case Omen.Famine:
                    if (credited && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(killer, out var no) && no.TryGetComponent<PlayerLife>(out var life)
                        && !life.Downed.Value && life.Health.IsAlive)
                    {
                        var ph = life.Health;
                        ph.Current.Value = Mathf.Min(ph.Max.Value, ph.Current.Value + ph.Max.Value * FamineFeed);
                        lastKill[life.OwnerClientId] = Time.time;
                        FeedRpc(at + Vector3.up, killer);
                    }
                    break;
                case Omen.BloodMoon:
                    if (boss || bloodRisen.Remove(brain.NetworkObjectId) || bloodPools.Count >= BloodPoolsMax) break;
                    var pool = new BloodPool { Id = nextPoolId++, At = at, Born = Time.time };
                    bloodPools.Add(pool);
                    BloodPoolRpc(pool.Id, at);
                    break;
                case Omen.GlassBones:
                    if (!boss) shards.Enqueue((at + Vector3.up * 0.8f, h.Max.Value, credited ? killer : ulong.MaxValue, Time.time + ShardDelay));
                    break;
            }
        }

        public void ServerTickOmen(float dt)
        {
            bool fighting = Phase.Value == RunPhase.Exploring;
            if (!IsServer || (!fighting && Phase.Value != RunPhase.FloorCleared) || Layout == null || RunOmen == Omen.None) return;
            switch (RunOmen)
            {
                case Omen.BloodMoon: TickBloodPools(dt, fighting); break;
                case Omen.Famine: if (fighting) TickHunger(); else Starving.Value = 0; break;
                case Omen.GlassBones: TickShards(); break;
                case Omen.Avarice: TickHoards(); break;
            }
        }

        private static PlayerLife StandingAt(Vector3 at, float radius)
        {
            foreach (var p in PlayerLife.All)
            {
                if (p == null || p.Downed.Value || p.Soul.Value || !p.Health.IsAlive) continue;
                var d = p.transform.position - at;
                if (Mathf.Abs(d.y) < 1.5f && new Vector2(d.x, d.z).sqrMagnitude < radius * radius) return p;
            }
            return null;
        }

        private void TickBloodPools(float dt, bool rise)
        {
            for (int i = bloodPools.Count - 1; i >= 0; i--)
            {
                var pool = bloodPools[i];
                if (StandingAt(pool.At, BloodPoolRadius) != null)
                {
                    pool.Drain += dt / BloodDrainTime;
                    bloodPools[i] = pool;
                    if (pool.Drain < 1f) continue;
                    bloodPools.RemoveAt(i);
                    ServerDropLoot(pool.At + Vector3.up * 0.4f, LootKind.Gold, Difficulty.Gold(BloodGold + 2 * Mathf.Max(0, Layout.Depth)));
                    BloodPoolEndRpc(pool.Id, true);
                    continue;
                }
                if (Time.time - pool.Born < BloodRiseDelay) continue;
                if (!rise) continue;
                bloodPools.RemoveAt(i);
                var foe = ServerDebugSpawn("skeleton", pool.At, true);
                if (foe != null) bloodRisen.Add(foe.NetworkObjectId);
                BloodPoolEndRpc(pool.Id, false);
            }
        }

        private void TickHunger()
        {
            if (Time.time < nextHunger) return;
            const float step = 0.25f;
            nextHunger = Time.time + step;
            ulong mask = 0;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || p.Downed.Value || p.Soul.Value || !p.Health.IsAlive) continue;
                float since = Time.time - (lastKill.TryGetValue(p.OwnerClientId, out var k) ? k : famineSince);
                if (since < FamineGrace) continue;
                mask |= 1UL << (int)(p.OwnerClientId % 64);
                var h = p.Health;
                float floor = h.Max.Value * FamineFloor;
                if (h.Current.Value > floor) h.Current.Value = Mathf.Max(floor, h.Current.Value - h.Max.Value * FamineDrain * step);
            }
            if (Starving.Value != mask) Starving.Value = mask;
        }

        private void TickShards()
        {
            while (shards.Count > 0 && shards.Peek().When <= Time.time)
            {
                var s = shards.Dequeue();
                foreach (var target in CombatQuery.Circle(s.At, ShardRadius, Team.Enemies))
                {
                    if (target == null || target.Team != Team.Enemies || !target.IsAlive) continue;
                    float cap = target.TryGetComponent<BossBrain>(out _) ? ShardBossCap : ShardCap;
                    target.Tag("shatter").ServerDamage(Mathf.Min(s.DeadMax * ShardShare, target.Max.Value * cap), s.At, s.Killer);
                }
                ShatterRpc(s.At);
            }
        }

        private void TickHoards()
        {
            for (int i = 0; i < hoards.Count; i++)
            {
                if (HoardTaken(i)) continue;
                var taker = StandingAt(hoards[i], HoardRadius);
                if (taker == null || !taker.TryGetComponent<Progression.PlayerProgress>(out var prog)) continue;
                HoardsTaken.Value |= 1UL << i;
                prog.ServerAddGold(Difficulty.Gold(HoardGold + 4 * Mathf.Max(0, Layout.Depth)));
                if (TallyStage.Value < 2)
                {
                    float elapsed = (float)(NetworkManager.ServerTime.Time - FloorBegan.Value);
                    TallyArriveAfter.Value = Mathf.Max(elapsed + 30f, TallyArriveAfter.Value - HoardTallySeconds);
                }
                HoardTakenRpc(hoards[i], taker.name);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BloodPoolRpc(int id, Vector3 at) => OmenWorld.AddPool(id, at);

        [Rpc(SendTo.ClientsAndHost)]
        private void BloodPoolEndRpc(int id, bool drained) => OmenWorld.EndPool(id, drained);

        [Rpc(SendTo.ClientsAndHost)]
        private void ShatterRpc(Vector3 at)
        {
            Art.Vfx.IceSpikes(at - Vector3.up * 0.8f, ShardRadius * 0.6f, 10, OmenColor(Omen.GlassBones));
            Art.Vfx.Ring(at - Vector3.up * 0.7f, ShardRadius, OmenColor(Omen.GlassBones));
            Art.Sfx.Play(Art.Sound.Shatter, at, 0.8f, Random.Range(0.9f, 1.15f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FeedRpc(Vector3 from, ulong player)
        {
            Art.Vfx.Embers(from, 8, OmenColor(Omen.Famine), 2.5f, 0.06f, 0.7f);
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(player, out var no))
                Art.Vfx.Embers(no.transform.position + Vector3.up, 10, new Color(0.9f, 0.35f, 0.25f), 1.5f, 0.05f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HoardTakenRpc(Vector3 at, string who)
        {
            Art.Sfx.Play(Art.Sound.Coins, at + Vector3.up * 0.4f, 0.9f, 0.9f);
            Art.Sfx.Play(Art.Sound.Toll, at, 0.35f, 0.7f);
            Art.Vfx.Embers(at + Vector3.up * 0.4f, 16, OmenColor(Omen.Avarice), 3f, 0.05f, 0.8f);
            UI.GameHud.Feed(who + " takes a hoard. The Tallyman draws nearer.", OmenColor(Omen.Avarice));
        }
    }
}
