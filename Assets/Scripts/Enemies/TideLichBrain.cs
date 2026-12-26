using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public class TideLichBrain : BossBrain
    {
        private const float PreferredRange = 6f, CloseInRange = 4.5f, CrowdRange = 3.5f, StunCap = 0.6f;
        private const float VolleyCooldown = 3.6f, VolleyWindup = 0.9f, VolleyRecover = 0.6f, VolleySpeed = 16f, VolleyRange = 24f, VolleyLaneWidth = 1.1f, VolleyLaneSpread = 10f, VolleyHeight = 1.3f;
        private const int VolleyLanes = 5, LastTideLanes = 7, RebukeLanes = 3;
        private const float BoltHit = 0.5f, FanHit = 0.4f, PoolHit = 0.9f, EbbHit = 0.6f, EyeHit = 0.3f, WhirlHit = 0.3f, FloodHit = 0.7f, RebukeHit = 0.8f;
        private const float PoolCooldown = 9f, PoolFirst = 7f, PoolWindup = 1.6f, PoolCast = 0.9f, PoolRadius = 2.6f, PoolLinger = 6f, PoolTick = 0.5f, PoolFrost = 1f;
        private const float FanArc = 60f, FanInterval = 0.3f, FanRest = 4.5f, FanSpeed = 10f, FanWarn = 0.6f, FanCueLead = 0.5f, FanCueReach = 9f, Forever = 999f;
        private const int FanArms = 7, FanBurst = 3, LastTideBurst = 4;
        private const float EbbCooldown = 12f, LastTideEbbCooldown = 10f, EbbTell = 0.6f, EbbRadius = 3f, EbbKnock = 7f, EbbMin = 6f, EbbMax = 8f, EbbClear = 6f, EbbPunish = 3f, EbbReach = 4f, EbbAfterReach = 1.2f;
        private const float MaelstromEvery = 18f, LastTideMaelstromEvery = 12f, MaelstromFirst = 3f, MaelstromSeconds = 6f, MaelstromRise = 0.5f, MaelstromRadius = 13f, EyeRadius = 2.2f, EyeTick = 0.5f;
        private const float MaxPull = 2f, EdgePull = 0.6f, PullSwirl = 0.6f, PullTick = 0.3f;
        private const float WhirlInterval = 0.12f, LastTideWhirlInterval = 0.16f, WhirlSpin = 14f, WhirlSpeed = 11f, WhirlHeight = 1.2f, WhirlAhead = 0.5f;
        private const float DeepSeconds = 11f, DeepShiftHold = 12f, FloodBand = 4f, FloodFlip = 1.6f, FloodTell = 1f, FloodFrost = 1f, FloodLead = 0.4f;
        private const int FloodBands = 5, DeepShifts = 2;
        private const float DeepShiftEvery = 4f;
        private const float RebukeWindup = 0.6f, RebukeArc = 100f, RebukeReach = 3f, RebukeKnock = 7f, RebukeRecover = 0.6f, RebukeFar = 4f, HopDistance = 1.6f, HopSeconds = 0.3f;
        private const float DripEvery = 0.12f, RippleEvery = 1.2f;

        private static readonly float[] TideGates = { 0.7f, 0.4f, 0.15f };
        private static readonly Color Tide = new Color(0.2f, 0.95f, 0.9f);
        private static readonly Color PoolTint = new Color(0.2f, 0.75f, 0.85f, 0.3f);
        private static readonly Color EyeTint = new Color(0.1f, 0.5f, 0.6f, 0.55f);

        public override string DisplayName => "The Tide Lich";
        public override string Epithet => "Who Drowned the Vaults";
        protected override byte EntranceStyle => 2;
        public override string LastWords => "The water... finally... collects.";
        public override Progression.Deeds.Deed Deed => Progression.Deeds.Deed.TideLich;
        public override string Hint => "He cannot cast and flee at once.";

        protected override DashStyle Dash => DashStyle.Blink;
        protected override bool AutoDash => true;
        protected override bool Hunts => false;
        protected override bool LanceFans => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override float HugLimit => 2.5f;
        protected override float FuryAfter => 255f;
        protected override ProjectileKind? QuickKind => ProjectileKind.Frostbolt;
        protected override float[] PhaseGates => TideGates;
        private static readonly BossTactics TideLichTactics = new BossTactics { Move = MoveStyle.Retreat, MoveEvery = 9f, Role = RoleKind.TetherFar, RoleName = "FROST BOND", RoleEvery = 26f, RoleHit = 0.9f, RoleAilment = Deepbound.Player.Ailment.Frostbitten, AilmentSeconds = 2f, Tint = new Color(0.5f, 0.85f, 1f) };
        protected override BossTactics Tactics => TideLichTactics;
        protected override string DesperationName => "THE FLOOD";
        protected override string DesperationLine => "The whole hall drowns. Find the stone.";
        public const float DesperationIsland = 2.6f, DesperationIslandSpread = 0.55f;

        protected override bool BeginDesperation() => CastZones(DesperationName, new Color(0.35f, 0.75f, 1f), DesperationHit, Ailment.Drenched, RigAction.Cataclysm, DesperationLead, (show, start) =>
        {
            var c = DesperationArena(out var half);
            AddZone(show, start, ZoneShape.Rect, c - Vector3.right * half.x, Vector3.right, half.x * 2f, half.y * 2f);
            AddZone(show, start, ZoneShape.Circle, c, Vector3.forward, DesperationIsland, 0f, 0f, true);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    AddZone(show, start, ZoneShape.Circle, c + new Vector3(sx * half.x * DesperationIslandSpread, 0f, sz * half.y * DesperationIslandSpread), Vector3.forward, DesperationIsland, 0f, 0f, true);
        });

        public int TidalFanBursts { get; private set; }
        public int TidalVolleys { get; private set; }
        public int RebukeVolleys { get; private set; }
        public int PoolsCast { get; private set; }
        public int Ebbs { get; private set; }
        public int Maelstroms { get; private set; }
        public int FloodsRisen { get; private set; }
        public int LastTideWhirls { get; private set; }
        public bool LastTide { get; private set; }

        private struct Pool { public Vector3 Center; public float At, Until, NextTick; public bool Landed; }
        private readonly List<Pool> pools = new List<Pool>();

        private Pattern fan;
        private int fanCuedAt = -1;
        private float nextVolley, nextPool, nextEbb, nextMaelstrom = float.MaxValue;
        private float volleyAt = -1f;
        private int volleyCount;
        private Vector3 volleyAim;
        private float rebukeForkAt = -1f;
        private float crowdedFor;
        private float ebbAt = -1f;
        private bool ebbWaiting;
        private float maelstromUntil = -1f, maelstromLive, nextPull, nextEye;
        private Vector3 maelstromAt;
        private bool deepActive;
        private float deepStart, nextFlood, floodStrikeAt = -1f;
        private int floodSet, strikeSet, deepShiftsDone;
        private Vector3 floodCentre;
        private float nextDrip, nextRipple;
        private Coroutine maelstromFx;

        private float EbbEvery => LastTide ? LastTideEbbCooldown : EbbCooldown;
        protected override bool HoldsGround => volleyAt >= 0f || ebbAt >= 0f || ebbWaiting || rebukeForkAt >= 0f || deepActive || floodStrikeAt >= 0f || maelstromUntil > Time.time;

        private Vector3 OrbOrigin => transform.position + Vector3.up * WhirlHeight + transform.forward * WhirlAhead;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            nextVolley = Time.time + 2.5f;
            nextPool = Time.time + PoolFirst;
            nextEbb = Time.time;
        }

        protected override void BuildKit(byte form)
        {
            var rebuke = Cut(RigAction.Bash, RigAction.Bash, RebukeWindup, RebukeArc, RebukeReach, RebukeHit);
            rebuke.Knock = RebukeKnock;
            rebuke.OnRelease = OnRebuke;
            Kit.Add(new ComboString { Steps = new[] { rebuke }, Weight = 1f, MinRange = 0f, MaxRange = RebukeReach, Recover = RebukeRecover, RecoverPose = RigAction.HopBack });
        }

        private void OnRebuke(Vector3 origin, Vector3 dir)
        {
            StartCoroutine(HopBack(dir));
            rebukeForkAt = Time.time + ComboGap + RebukeRecover * Pace;
        }

        private IEnumerator HopBack(Vector3 dir)
        {
            yield return new WaitForSeconds(ComboGap);
            for (float t = 0f; t < HopSeconds && !IsDead && !IsStunned && !Immune && !Broken.Value; t += Time.deltaTime)
            {
                if (agent.enabled && agent.isOnNavMesh) agent.Move(-dir * (HopDistance / HopSeconds * Time.deltaTime));
                yield return null;
            }
        }

        protected override void OnPhaseGate(int index)
        {
            switch (index)
            {
                case 0:
                    ChangeForm("The Tide Turns", "The water remembers.", 1, 2.6f);
                    nextMaelstrom = Time.time + 2.6f + MaelstromFirst;
                    break;
                case 1:
                    BeginDeep();
                    break;
                default:
                    Transition("Last Tide", "Then let the whole sea come.", 1.4f, BeginLastTide, RigAction.Roar);
                    break;
            }
        }

        private void BeginLastTide()
        {
            if (LastTide) return;
            LastTide = true;
            nextMaelstrom = Mathf.Min(nextMaelstrom, Time.time + LastTideMaelstromEvery * 0.5f);
            if (fan != null) fan.Burst = LastTideBurst;
            StartPattern(Whirl(LastTideWhirlInterval, Forever, true, null));
            LastTideWhirls++;
            Debug.Log("[Boss] Tide Lich last tide");
        }

        private Pattern Whirl(float interval, float seconds, bool persistent, System.Func<bool> alive) => new Pattern
        {
            Arms = 2, Interval = interval, Spin = WhirlSpin, Speed = WhirlSpeed, Damage = Hit(WhirlHit), Kind = ProjectileKind.Frostbolt,
            Duration = seconds, Persistent = persistent, Alive = alive, Origin = _ => OrbOrigin,
        };

        private void EnsureFan()
        {
            if (fan != null || target == null || Dormant || InEntrance || Immune) return;
            fan = StartPattern(new Pattern
            {
                Arms = FanArms, Arc = FanArc, AimAt = () => target != null ? target.transform.position : transform.position + transform.forward,
                Interval = FanInterval, Burst = LastTide ? LastTideBurst : FanBurst, BurstRest = FanRest, Speed = FanSpeed, Damage = Hit(FanHit),
                Kind = ProjectileKind.Frostbolt, WarnSeconds = FanWarn, Persistent = true, Duration = Forever, Alive = () => !Dormant,
                Origin = _ => OrbOrigin,
            });
            fanCuedAt = -1;
        }

        private void TickFanCue()
        {
            if (fan == null || Immune || Broken.Value || fan.Burst <= 0) return;
            if (fan.Volleys == fanCuedAt || fan.Volleys % fan.Burst != 0 || fan.NextAt - Time.time > FanCueLead) return;
            fanCuedAt = fan.Volleys;
            TidalFanBursts++;
            var aim = target != null ? target.transform.position - transform.position : transform.forward;
            aim.y = 0f;
            if (!attacking && !Casting && !ComboRunning && volleyAt < 0f && ebbAt < 0f) PlayActionRpc(RigAction.Fan, FanCueLead + 0.3f);
            FanCueRpc(transform.position, aim.sqrMagnitude > 0.01f ? aim.normalized : transform.forward, Mathf.Max(0.1f, fan.NextAt - Time.time));
        }

        protected override void Update()
        {
            TickDrips();
            if (IsServer && !IsDead)
            {
                ResolvePools();
                TickDeep();
                TickMaelstrom();
            }
            if (HeldByStun()) return;
            if (IsServer && !IsDead)
            {
                EnsureFan();
                TickFanCue();
                TickEbb();
                TickRebukeFork();
                var near = NearestStanding(transform.position);
                crowdedFor = near != null && FlatDistance(near.transform.position) < CrowdRange ? crowdedFor + Time.deltaTime : 0f;
                if (volleyAt > 0f)
                {
                    if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
                    if (Time.time >= volleyAt) FireVolley();
                    return;
                }
                if (ebbAt > 0f) return;
            }
            base.Update();
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            agent.stoppingDistance = distanceToTarget < CloseInRange ? attackRange * SlotStop : PreferredRange;
            if (crowdedFor >= HugLimit && Time.time >= nextEbb)
            {
                BeginEbb();
                return true;
            }
            if (Form.Value >= 1 && Time.time >= nextMaelstrom)
            {
                BeginMaelstrom();
                return true;
            }
            if (Time.time >= nextPool)
            {
                CastPools();
                return true;
            }
            if (Time.time >= nextVolley && CombatQuery.ClearLine(transform.position + Vector3.up * 1.8f, target))
            {
                nextVolley = Time.time + VolleyCooldown;
                BeginVolley(LastTide ? LastTideLanes : VolleyLanes);
                return true;
            }
            return base.ChooseSpecialAttack(distanceToTarget);
        }

        private void BeginVolley(int lanes)
        {
            if (target == null) return;
            float tell = Tell(VolleyWindup);
            var origin = transform.position + Vector3.up * VolleyHeight;
            volleyAim = AimDir(origin, VolleySpeed);
            volleyAim.y = 0f;
            if (volleyAim.sqrMagnitude < 0.01f) volleyAim = transform.forward;
            volleyAim.Normalize();
            transform.rotation = Quaternion.LookRotation(volleyAim);
            volleyCount = lanes;
            volleyAt = Time.time + tell;
            busyUntil = volleyAt + VolleyRecover;
            PlayActionRpc(RigAction.Fan, tell);
            VolleyTellRpc(transform.position, volleyAim, lanes, VolleyLaneSpread * (lanes - 1), tell);
        }

        private void FireVolley()
        {
            volleyAt = -1f;
            var origin = transform.position + Vector3.up * VolleyHeight + volleyAim * 0.6f;
            FireFan(origin, volleyAim, volleyCount, VolleyLaneSpread * (volleyCount - 1), VolleySpeed, Hit(BoltHit), ProjectileKind.Frostbolt, VolleyRange);
            VolleyReleaseRpc(origin);
            TidalVolleys++;
            Debug.Log("[Boss] Tide Lich volley x" + volleyCount);
        }

        private void TickRebukeFork()
        {
            if (rebukeForkAt < 0f || Time.time < rebukeForkAt) return;
            rebukeForkAt = -1f;
            if (target == null || !target.IsAlive || Immune || volleyAt > 0f || ebbAt > 0f || FlatDistance(target.transform.position) <= RebukeFar) return;
            BeginVolley(RebukeLanes);
            RebukeVolleys++;
        }

        private void CastPools()
        {
            nextPool = Time.time + PoolCooldown;
            castUntil = Time.time + PoolCast;
            busyUntil = castUntil;
            PlayActionRpc(RigAction.Summon, PoolCast);
            PoolCastRpc(transform.position);
            float pw = Tell(PoolWindup);
            foreach (var p in Standing())
            {
                var c = PredictedFeet(p, pw);
                pools.Add(new Pool { Center = c, At = Time.time + pw });
                CircleTelegraphRpc(c, PoolRadius, pw, false);
            }
            PoolsCast++;
        }

        private void ResolvePools()
        {
            for (int i = pools.Count - 1; i >= 0; i--)
            {
                var pool = pools[i];
                if (Time.time < pool.At) continue;
                if (!pool.Landed)
                {
                    foreach (var victim in CombatQuery.Circle(pool.Center + Vector3.up, PoolRadius, Team.Players))
                        victim.ServerDamage(Hit(PoolHit), pool.Center + Vector3.up, NetworkObjectId);
                    PoolFxRpc(pool.Center);
                    pool.Landed = true;
                    pool.Until = Time.time + PoolLinger;
                    pool.NextTick = Time.time + PoolTick;
                }
                if (Time.time >= pool.Until) { pools.RemoveAt(i); continue; }
                if (Time.time >= pool.NextTick)
                {
                    pool.NextTick = Time.time + PoolTick;
                    foreach (var p in Standing())
                    {
                        var d = p.transform.position - pool.Center;
                        d.y = 0f;
                        if (d.magnitude <= PoolRadius + p.Health.BodyRadius && p.TryGetComponent<PlayerDebuffs>(out var debuffs)) debuffs.ServerFrostbite(PoolFrost);
                    }
                }
                pools[i] = pool;
            }
        }

        private void BeginEbb()
        {
            AbortCombo();
            volleyAt = -1f;
            rebukeForkAt = -1f;
            nextEbb = Time.time + EbbEvery;
            crowdedFor = 0f;
            float tell = Tell(EbbTell);
            ebbAt = Time.time + tell;
            castUntil = ebbAt;
            busyUntil = ebbAt;
            PlayActionRpc(RigAction.Vanish, tell);
            EbbTellRpc(transform.position, tell);
        }

        private void TickEbb()
        {
            if (ebbAt > 0f && Time.time >= ebbAt) ResolveEbb();
            if (!ebbWaiting) return;
            if (!Punished) { ebbWaiting = false; return; }
            var near = NearestStanding(transform.position);
            if (near == null || FlatDistance(near.transform.position) > EbbReach) return;
            ebbWaiting = false;
            ShortenPunish(EbbAfterReach);
        }

        private void ResolveEbb()
        {
            ebbAt = -1f;
            var from = transform.position;
            foreach (var v in CombatQuery.Circle(from + Vector3.up * 0.9f, EbbRadius, Team.Players))
            {
                v.ServerDamage(Hit(EbbHit), from, NetworkObjectId);
                var away = v.transform.position - from;
                away.y = 0f;
                KnockPlayer(v, (away.sqrMagnitude > 0.01f ? away.normalized : transform.forward) * EbbKnock + Vector3.up * EbbKnock * 0.4f);
            }
            var to = EbbDestination();
            if (agent.enabled) agent.Warp(to);
            if (TryGetComponent<NetworkTransform>(out var nt)) nt.Teleport(to, transform.rotation, transform.localScale);
            var near = NearestStanding(to);
            if (near != null)
            {
                var face = near.transform.position - to;
                face.y = 0f;
                if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);
            }
            EbbFxRpc(from, to);
            Ebbs++;
            OpenPunish(EbbPunish, RigAction.Recover);
            ebbWaiting = true;
            Debug.Log("[Boss] Tide Lich ebbed " + Vector3.Distance(from, to).ToString("F1") + "m");
        }

        private Vector3 EbbDestination()
        {
            bool bounded = ArenaBounds(out var centre, out var size);
            var best = transform.position;
            float bestClear = -1f;
            for (int i = 0; i < 16; i++)
            {
                var p = transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(EbbMin, EbbMax);
                if (bounded)
                {
                    p.x = Mathf.Clamp(p.x, centre.x - size.x * 0.5f + 1.5f, centre.x + size.x * 0.5f - 1.5f);
                    p.z = Mathf.Clamp(p.z, centre.z - size.y * 0.5f + 1.5f, centre.z + size.y * 0.5f - 1.5f);
                }
                if (!NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) continue;
                var near = NearestStanding(hit.position);
                float clear = near != null ? Vector3.Distance(near.transform.position, hit.position) : float.MaxValue;
                if (clear >= EbbClear) return hit.position;
                if (clear > bestClear) { bestClear = clear; best = hit.position; }
            }
            return best;
        }

        private void BeginMaelstrom()
        {
            nextMaelstrom = Time.time + (LastTide ? LastTideMaelstromEvery : MaelstromEvery);
            maelstromAt = transform.position;
            maelstromLive = Time.time + MaelstromRise;
            maelstromUntil = Time.time + MaelstromSeconds;
            nextPull = maelstromLive;
            nextEye = maelstromLive;
            castUntil = maelstromUntil;
            busyUntil = castUntil;
            PlayHeldRpc(RigAction.Channel, 1.6f, 0.3f, 4.4f);
            HushPatterns(Time.time, maelstromUntil);
            var whirl = Whirl(WhirlInterval, MaelstromSeconds - MaelstromRise, false, () => maelstromUntil > Time.time);
            whirl.StartDelay = MaelstromRise;
            StartPattern(whirl);
            MaelstromRpc(maelstromAt, MaelstromSeconds);
            Maelstroms++;
            Debug.Log("[Boss] Tide Lich maelstrom");
        }

        private void EndMaelstrom()
        {
            if (maelstromUntil < 0f) return;
            maelstromUntil = -1f;
            MaelstromEndRpc();
        }

        private void TickMaelstrom()
        {
            if (maelstromUntil < 0f) return;
            if (Time.time >= maelstromUntil) { maelstromUntil = -1f; return; }
            if (Time.time < maelstromLive) return;
            bool pull = Time.time >= nextPull, eye = Time.time >= nextEye;
            if (!pull && !eye) return;
            if (pull) nextPull = Time.time + PullTick;
            if (eye) nextEye = Time.time + EyeTick;
            foreach (var p in Standing())
            {
                var to = maelstromAt - p.transform.position;
                to.y = 0f;
                float d = to.magnitude;
                if (d > MaelstromRadius) continue;
                if (eye && d < EyeRadius + p.Health.BodyRadius) p.Health.ServerDamage(Hit(EyeHit), maelstromAt, NetworkObjectId);
                if (!pull || d < 0.1f) continue;
                var inward = to / d;
                var v = inward * Mathf.Lerp(MaxPull, EdgePull, d / MaelstromRadius) + Vector3.Cross(Vector3.up, inward) * PullSwirl;
                KnockPlayer(p.Health, Vector3.ClampMagnitude(v, MaxPull));
            }
        }

        private void BeginDeep()
        {
            EndMaelstrom();
            volleyAt = -1f;
            ebbAt = -1f;
            rebukeForkAt = -1f;
            Survive("The Drowning Deep", "Breathe while you still can.", null, DeepSeconds, () => Taunt("Still breathing? Then drown slowly."));
            PlayHeldRpc(RigAction.Channel, 1.6f, 0.2f, 9.4f);
            HoldArenaShifts(DeepShiftHold);
            HushPatterns(Time.time, Time.time + DeepSeconds);
            ArenaBounds(out floodCentre, out _);
            deepActive = true;
            deepStart = Time.time;
            nextFlood = Time.time + FloodLead;
            floodStrikeAt = -1f;
            floodSet = 0;
            deepShiftsDone = 0;
            Debug.Log("[Boss] Tide Lich drowning deep");
        }

        private void TickDeep()
        {
            if (!deepActive) return;
            if (!InSurvival) { deepActive = false; floodStrikeAt = -1f; return; }
            float tell = Tell(FloodTell);
            if (Time.time >= nextFlood && Time.time + tell < deepStart + DeepSeconds)
            {
                nextFlood += FloodFlip;
                strikeSet = floodSet;
                floodSet ^= 1;
                floodStrikeAt = Time.time + tell;
                FloodTellRpc(floodCentre, (byte)strikeSet, tell);
            }
            if (floodStrikeAt > 0f && Time.time >= floodStrikeAt)
            {
                floodStrikeAt = -1f;
                Flood(strikeSet);
            }
            if (deepShiftsDone < DeepShifts && Time.time >= deepStart + DeepShiftEvery * (deepShiftsDone + 1))
            {
                deepShiftsDone++;
                ArenaShiftNow(1);
            }
        }

        private void Flood(int set)
        {
            foreach (var p in Standing())
            {
                var d = p.transform.position - floodCentre;
                d.y = 0f;
                int band = Mathf.FloorToInt(d.magnitude / FloodBand);
                if (band >= FloodBands || band % 2 != set) continue;
                p.Health.ServerDamage(Hit(FloodHit), floodCentre, NetworkObjectId);
                if (p.TryGetComponent<PlayerDebuffs>(out var debuffs)) debuffs.ServerFrostbite(FloodFrost);
            }
            FloodStrikeRpc(floodCentre, (byte)set);
            FloodsRisen++;
        }

        protected override void ClearForDesperation()
        {
            base.ClearForDesperation();
            volleyAt = -1f;
            ebbAt = -1f;
            ebbWaiting = false;
            rebukeForkAt = -1f;
            EndMaelstrom();
        }

        protected override void OnBroken()
        {
            volleyAt = -1f;
            ebbAt = -1f;
            rebukeForkAt = -1f;
            EndMaelstrom();
        }

        public override void ServerStun(float seconds)
        {
            volleyAt = -1f;
            ebbAt = -1f;
            rebukeForkAt = -1f;
            if (maelstromUntil > 0f)
            {
                EndMaelstrom();
                castUntil = Time.time;
                busyUntil = Time.time;
            }
            base.ServerStun(Mathf.Min(seconds, StunCap));
        }

        public bool ServerDebugTidalFan()
        {
            if (!IsServer || IsDead || Immune) return false;
            if (target == null) target = PickTarget();
            EnsureFan();
            if (fan == null) return false;
            fan.NextAt = Mathf.Min(fan.NextAt, Time.time + FanCueLead);
            fanCuedAt = -1;
            if (fan.Burst > 0) fan.Volleys -= fan.Volleys % fan.Burst;
            return true;
        }

        public bool ServerDebugMaelstrom()
        {
            if (!IsServer || IsDead || Immune || maelstromUntil > 0f) return false;
            AbortCombo();
            volleyAt = -1f;
            BeginMaelstrom();
            return true;
        }

        public bool ServerDebugFloods()
        {
            if (!IsServer || IsDead || Immune) return false;
            AbortCombo();
            BeginDeep();
            return true;
        }

        public bool ServerDebugLastTide()
        {
            if (!IsServer || IsDead || LastTide) return false;
            BeginLastTide();
            return true;
        }

        public bool ServerDebugEbb()
        {
            if (!IsServer || IsDead || Immune || ebbAt > 0f) return false;
            BeginEbb();
            return true;
        }

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            if (form == 0 || rig.Hips == null || rig.Head == null || rig.Hips.Find("TideHem") != null) return;
            var added = new List<Renderer>();
            var hem = MeshKit.Part(rig.Hips, "TideHem", MeshKit.Lathe("tideHem", new[]
            {
                new Vector2(0.34f, -0.62f), new Vector2(0.44f, -0.82f), new Vector2(0.53f, -0.96f), new Vector2(0.4f, -0.95f),
            }, 12), Mat.Water, Vector3.zero);
            ArtLibrary.Tint(hem.GetComponent<Renderer>(), Tide * 0.6f);
            for (int i = 0; i < 8; i++)
            {
                var outward = Quaternion.Euler(0f, i * 45f + 22.5f, 0f) * Vector3.forward;
                var strand = MeshKit.Part(rig.Hips, "TideStrand", MeshKit.Cylinder(0.035f, 0.006f, 0.28f + (i % 3) * 0.07f, 5), Mat.Glow, outward * 0.47f + Vector3.down * 0.9f, new Vector3(180f, 0f, 0f));
                ArtLibrary.SetGlow(strand.GetComponent<Renderer>(), Tide * 0.9f);
                added.Add(strand.GetComponent<Renderer>());
            }
            foreach (float s in new[] { -1f, 0f, 1f })
            {
                var tine = MeshKit.Part(rig.Head, "TideCoral", MeshKit.Cylinder(0.032f, 0f, 0.42f + (s == 0f ? 0.14f : 0f), 5), Mat.Bone, new Vector3(s * 0.08f, 0.24f, -0.06f), new Vector3(-38f, 0f, s * -24f));
                ArtLibrary.Tint(tine.GetComponent<Renderer>(), new Color(0.95f, 0.45f, 0.45f));
                var tip = MeshKit.Part(tine.transform, "TideCoralTip", MeshKit.Ball(0.03f, 6, 4), Mat.Glow, Vector3.up * (0.42f + (s == 0f ? 0.14f : 0f)));
                ArtLibrary.SetGlow(tip.GetComponent<Renderer>(), Tide * 1.4f);
                added.Add(tip.GetComponent<Renderer>());
            }
            var ripple = MeshKit.Part(rig.transform, "TideRipple", MeshKit.Lathe("tideRipple", new[] { new Vector2(1.05f, 0f), new Vector2(1.2f, 0.015f), new Vector2(1.35f, 0f) }, 28, false), Mat.Glow, Vector3.up * 0.03f);
            ArtLibrary.SetGlow(ripple.GetComponent<Renderer>(), Tide * 0.5f);
            added.Add(ripple.GetComponent<Renderer>());
            var inner = MeshKit.Part(rig.transform, "TideRippleInner", MeshKit.Lathe("tideRippleInner", new[] { new Vector2(0.62f, 0f), new Vector2(0.72f, 0.012f), new Vector2(0.82f, 0f) }, 24, false), Mat.Glow, Vector3.up * 0.03f);
            ArtLibrary.SetGlow(inner.GetComponent<Renderer>(), Tide * 0.35f);
            added.Add(inner.GetComponent<Renderer>());
            var orb = rig.GetComponentInChildren<WeakPoint>();
            if (orb != null) orb.Glow = Tide;
            foreach (var r in added) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void TickDrips()
        {
            if (Application.isBatchMode || !IsSpawned || Form.Value == 0 || Rig == null || Rig.Hips == null || IsDead) return;
            float scale = Rig.Hips.lossyScale.y;
            if (Time.time >= nextDrip)
            {
                nextDrip = Time.time + DripEvery;
                var side = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 0.5f * scale;
                Vfx.Speck(Rig.Hips.position + side + Vector3.down * 0.95f * scale, Tide);
            }
            if (Time.time >= nextRipple)
            {
                nextRipple = Time.time + RippleEvery;
                Vfx.Ring(Vfx.Floor(transform.position) + Vector3.up * 0.03f, 1.6f * scale, Tide * 0.4f, 0.9f);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FanCueRpc(Vector3 at, Vector3 dir, float seconds)
        {
            Telegraph.ShowCone(Vfx.Floor(at) + Vector3.up * 0.02f, dir, FanArc, FanCueReach, seconds, null);
            Vfx.Flash(OrbOrigin, Tide, 2.5f, 5f, seconds);
            Sfx.Play(Sound.Splash, at + Vector3.up * 2f, 0.6f, 1.25f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void VolleyTellRpc(Vector3 at, Vector3 aim, int lanes, float spread, float seconds)
        {
            var start = Vfx.Floor(at) + Vector3.up * 0.02f;
            for (int i = 0; i < lanes; i++)
            {
                float yaw = lanes > 1 ? -spread * 0.5f + i * spread / (lanes - 1) : 0f;
                Telegraph.ShowLine(start, Quaternion.Euler(0f, yaw, 0f) * aim, VolleyRange, VolleyLaneWidth, seconds, null, new Color(1f, 0.15f, 0.05f, 0.12f));
            }
            Gather(seconds, 0.8f);
            Sfx.Play(Sound.Splash, at + Vector3.up * 2f, 0.8f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void VolleyReleaseRpc(Vector3 at)
        {
            Vfx.Embers(at, 8, Tide, 3f, 0.05f, 0.4f);
            Sfx.Play(Sound.Splash, at, 0.9f, 1.1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PoolCastRpc(Vector3 at)
        {
            Vfx.Embers(at + Vector3.up * 1.6f, 10, Tide, 2f, 0.05f, 0.6f);
            Sfx.Play(Sound.Frost, at + Vector3.up * 2f, 0.7f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PoolFxRpc(Vector3 at)
        {
            Telegraph.Show(at, PoolRadius, PoolLinger, null, PoolTint, true);
            Vfx.Ring(at, PoolRadius, Tide, 0.5f);
            Sfx.Play(Sound.Splash, at, 0.8f, 0.9f);
            Sfx.Play(Sound.Frost, at, 0.5f, 1.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void EbbTellRpc(Vector3 at, float seconds)
        {
            Telegraph.Show(at, EbbRadius, seconds, this);
            Gather(seconds, 1f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, EbbRadius, Tide * 0.7f, seconds);
            Sfx.Play(Sound.Splash, at + Vector3.up, 0.9f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void EbbFxRpc(Vector3 from, Vector3 to)
        {
            Vfx.Ring(Vfx.Floor(from) + Vector3.up * 0.05f, EbbRadius, Tide, 0.5f);
            Vfx.Embers(from + Vector3.up, 18, Tide, 5f, 0.07f, 0.7f);
            Sfx.Play(Sound.Splash, from + Vector3.up, 1f, 0.7f);
            Vfx.Ring(Vfx.Floor(to) + Vector3.up * 0.05f, 1.8f, Tide, 0.6f);
            Vfx.Embers(to + Vector3.up * 0.4f, 12, Tide, 2.5f, 0.06f, 0.8f);
            Sfx.Play(Sound.Splash, to + Vector3.up, 0.8f, 1.1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MaelstromRpc(Vector3 at, float seconds)
        {
            Telegraph.Show(at, EyeRadius, seconds, transform, EyeTint, true);
            Gather(MaelstromRise, 1f);
            Sfx.Play(Sound.Splash, at + Vector3.up, 1f, 0.5f);
            if (maelstromFx != null) StopCoroutine(maelstromFx);
            maelstromFx = StartCoroutine(MaelstromFx(at, seconds));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MaelstromEndRpc()
        {
            Telegraph.Cancel(transform);
            if (maelstromFx != null) StopCoroutine(maelstromFx);
            maelstromFx = null;
        }

        private IEnumerator MaelstromFx(Vector3 at, float seconds)
        {
            var c = new Color(0.25f, 0.85f, 0.75f);
            var wait = new WaitForSeconds(0.35f);
            for (float t = 0f; t < seconds; t += 0.35f)
            {
                Vfx.Ring(at, MaelstromRadius * (1f - (t % 1.05f) / 1.05f) + 1f, c * 0.6f, 0.35f);
                for (int i = 0; i < 4; i++)
                {
                    float a = t * 3f + i * Mathf.PI / 2f;
                    Vfx.Speck(at + new Vector3(Mathf.Cos(a), 0.2f, Mathf.Sin(a)) * (EyeRadius + 1.5f), c);
                }
                if ((int)(t / 0.35f) % 3 == 0) Sfx.Play(Sound.Splash, at, 0.5f, 0.6f);
                yield return wait;
            }
            maelstromFx = null;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FloodTellRpc(Vector3 centre, byte set, float seconds)
        {
            for (int band = set; band < FloodBands; band += 2)
                Telegraph.ShowRing(centre, band * FloodBand, (band + 1) * FloodBand, seconds, this);
            Gather(seconds, 1f);
            Sfx.Play(Sound.Splash, transform.position + Vector3.up * 2f, 0.9f, 0.55f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FloodStrikeRpc(Vector3 centre, byte set)
        {
            var floor = Vfx.Floor(centre) + Vector3.up * 0.05f;
            for (int band = set; band < FloodBands; band += 2)
                Vfx.Ring(floor, (band + 0.5f) * FloodBand, Tide, 0.6f);
            Sfx.Play(Sound.Splash, centre + Vector3.up, 1f, 0.75f);
            Sfx.Play(Sound.Frost, centre + Vector3.up, 0.6f, 0.9f);
        }
    }
}
