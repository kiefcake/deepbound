using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class VharothBrain : BossBrain
    {
        public override string DisplayName => "Vharoth";
        public override string Epithet => "The Ember Archon";
        public override string LastWords => "The fire... does not... need me...";
        public override string Hint => "Every flame is drawn in first.";
        public override Progression.Deeds.Deed Deed => Progression.Deeds.Deed.PitLord;
        protected override float VisualScale => 1.8f;
        protected override float[] PhaseGates => VharothGates;
        private static readonly BossTactics VharothTactics = new BossTactics { Move = MoveStyle.Leap, MoveEvery = 14f, Role = RoleKind.Spread, RoleName = "EMBER BRANDS", RoleEvery = 24f, RoleRadius = 3f, RoleHit = 0.9f, RoleAilment = Deepbound.Player.Ailment.Scorched, AilmentSeconds = 4f, PoolSeconds = 8f, Gimmick = GimmickKind.Quadrants, GimmickName = "THE FURNACE WHEEL", GimmickGate = 1, GimmickEvery = 34f, GimmickHit = 1f, GimmickAilment = Deepbound.Player.Ailment.Scorched, Tint = new Color(1f, 0.45f, 0.1f) };
        protected override BossTactics Tactics => VharothTactics;
        protected override ProjectileKind? QuickKind => null;
        protected override bool Hunts => false;
        protected override bool LanceFans => false;
        protected override bool AutoDash => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override float FuryAfter => 360f;
        public static readonly Color Fire = new Color(1f, 0.45f, 0.12f), Cinder = new Color(1f, 0.75f, 0.3f);
        private static readonly Color BurnFill = new Color(1f, 0.32f, 0.08f, 0.3f), Soot = new Color(0.12f, 0.1f, 0.1f);

        public enum Stage : byte { Striding, Kindling, Ember, Seekers, Bellows }

        private static readonly float[] VharothGates = { 0.66f, 0.33f };
        private static readonly Stage[] ForgeOrder = { Stage.Striding, Stage.Kindling, Stage.Ember, Stage.Seekers };
        private static readonly Stage[] BellowsOrder = { Stage.Striding, Stage.Kindling, Stage.Bellows, Stage.Ember, Stage.Seekers };
        private static readonly float[] StageSeconds = { 12f, 10f, 9f, 9f, 10f };
        private static readonly float[] StageSize = { 1f, 0.72f, 0.5f, 0.72f, 1f };

        public const float FanTell = 0.6f, FanRecover = 0.5f, FanSpeed = 13f, FanSpread = 20f, FanHit = 0.4f, HurlRelease = 0.7f;
        public const float RingTell = 0.6f, RingEvery = 2.6f, RingSpeed = 8f, RingHit = 0.4f, KindleGap = 40f;
        public const int KindleBolts = 24;
        public const float KindleRoar = 1f, KindleSummonCast = 0.8f;
        public const float BellowsWarn = 1.2f, BellowsStream = 2.4f, BellowsTurn = 40f, BellowsRest = 1f, BellowsHit = 0.35f;
        public const float SpokeWarn = 1.2f, SpokeSeconds = 8.6f, SpokeHit = 0.4f, FurnaceSeconds = 9f;
        public const float SkidOvershoot = 3f, SkidSpeed = 18f, SkidTell = 1f, SkidWidth = 2.4f, SkidHit = 1.3f, SkidPunish = 1.6f, SkidGrow = 0.6f;
        public const float BurnSeconds = 4f, BurnTick = 0.5f, ClawBurnRadius = 2.5f, ClawBurnHit = 0.15f, TrailBurnHit = 0.2f;
        public const float WardRadius = 2.6f, WardHeight = 1.6f, WardSpin = 110f, WardHit = 0.35f;
        public const int WardCount = 4, MaxSeekers = 8;

        public readonly NetworkVariable<byte> StageValue = new NetworkVariable<byte>();
        public readonly NetworkVariable<float> Size = new NetworkVariable<float>(1f);
        public Stage CurrentStage => (Stage)StageValue.Value;
        private Stage[] Order => Form.Value >= 1 ? BellowsOrder : ForgeOrder;
        public int StageCount => Order.Length;

        public int StagesEntered { get; private set; }
        public int SeekersBurst { get; private set; }
        public int FanVolleys { get; private set; }
        public int KindleRings { get; private set; }
        public float LastKindleGap { get; private set; }
        public int BellowsBreaths { get; private set; }
        public int FurnaceSpokes { get; private set; }
        public int EmberSkids { get; private set; }
        public int EmberPatches { get; private set; }

        private int stageIndex = -1;
        private float stageEnds, nextVolley, nextRing, nextSeeker, nextBreath, pace = 1f;
        private float fanAt = -1f, ringAt = -1f, ringGap, summonAt = -1f, exhaleAt = -1f, streamEnds = -1f, skidGoAt = -1f;
        private bool furnace, skidded, skidding;
        private Vector3 fanDir, skidFrom, arena;
        private float circleAngle;
        private Pattern wardShots, stream;
        private readonly List<EnemyBrain> minions = new List<EnemyBrain>();

        private struct Burn { public Vector3 A, B; public float Radius, Until, Damage; }
        private readonly List<Burn> burns = new List<Burn>();
        private float nextBurnTick;
        private readonly List<GameObject> burnFx = new List<GameObject>();

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            arena = World.DungeonDirector.Layout != null && World.DungeonDirector.Layout.BossRoom != null ? World.DungeonDirector.Layout.BossRoom.Center : transform.position;
        }

        protected override bool HoldsGround => fanAt >= 0f || ringAt >= 0f || summonAt >= 0f || exhaleAt >= 0f || streamEnds >= 0f || skidGoAt >= 0f || skidding || CurrentStage == Stage.Ember || CurrentStage == Stage.Bellows;

        protected override float SpeedScale => CurrentStage == Stage.Ember ? 2.1f : CurrentStage == Stage.Striding ? 0.85f : 1f;

        protected override void BuildKit(byte form)
        {
            var stomp = Area(RigAction.Stomp, RigAction.Stomp, 0.7f, 3f, 0f, 1.1f);
            stomp.OnRelease = (origin, dir) => AddBurn(origin, origin, ClawBurnRadius, Hit(ClawBurnHit));
            Kit.Add(new ComboString
            {
                Steps = new[]
                {
                    Cut(RigAction.Windup, RigAction.Swing, 0.6f, 150f, 3.9f, 1f),
                    Cut(RigAction.Backhand, RigAction.Backhand, 0.45f, 140f, 3.9f, 0.9f),
                    stomp,
                },
                Weight = 1f, MinRange = 0f, MaxRange = 4.5f, Punish = 1.2f,
            });
        }

        protected override void OnPhaseGate(int index)
        {
            CancelPending();
            if (index == 0)
            {
                ChangeForm("The Bellows Roar", "Up, my bellows. Breathe!", 1, 2.4f, () =>
                {
                    pace = 0.85f;
                    EnterStage(System.Array.IndexOf(BellowsOrder, Stage.Bellows));
                });
                return;
            }
            StopPatterns(true);
            wardShots = null;
            Survive("The Furnace Heart", "The furnace was here before your gods.", null, FurnaceSeconds, () =>
            {
                pace = 0.7f;
                PacePhase = 0.85f;
                furnace = true;
                StartWards();
            });
            PlayHeldRpc(RigAction.Roar, 1.6f, 0.3f, 7.4f);
            FurnaceRpc(transform.position);
            StartSpokes();
        }

        protected override void OnBroken() => CancelPending();

        public override void ServerStun(float seconds)
        {
            if (IsServer) CancelPending();
            base.ServerStun(seconds);
        }

        private void CancelPending()
        {
            fanAt = ringAt = summonAt = exhaleAt = streamEnds = -1f;
            if (stream != null) { StopPattern(stream); stream = null; }
        }

        private void EnterStage(int index)
        {
            foreach (var m in minions) if (m != null && m.IsSpawned && !m.IsDead) { BurnOutRpc(m.transform.position); m.NetworkObject.Despawn(); }
            minions.Clear();
            CancelPending();
            var order = Order;
            stageIndex = ((index % order.Length) + order.Length) % order.Length;
            var s = order[stageIndex];
            StageValue.Value = (byte)s;
            Size.Value = StageSize[(int)s];
            float seconds = StageSeconds[(int)s] * pace / Cadence;
            stageEnds = Time.time + seconds;
            skidded = skidding = false;
            StagesEntered++;
            StageFxRpc((byte)s, transform.position);
            StopPatterns();
            StartWards();
            switch (s)
            {
                case Stage.Striding:
                    nextVolley = Time.time + 1.5f;
                    break;
                case Stage.Kindling:
                    castUntil = Time.time + KindleRoar;
                    busyUntil = Mathf.Max(busyUntil, castUntil);
                    PlayActionRpc(RigAction.Roar, KindleRoar);
                    KindleRoarRpc(transform.position);
                    summonAt = Time.time + KindleRoar;
                    nextRing = Time.time + 2.5f;
                    nextSeeker = Time.time + 1.5f;
                    break;
                case Stage.Ember:
                    circleAngle = Mathf.Atan2(transform.position.z - arena.z, transform.position.x - arena.x) * Mathf.Rad2Deg;
                    busyUntil = stageEnds;
                    StartPattern(new Pattern { Arms = 5, Interval = 0.5f, Speed = 6.5f, Spin = 11f, Damage = Hit(0.4f), Kind = ProjectileKind.Firebolt, Duration = seconds, Range = 20f });
                    break;
                case Stage.Seekers:
                    nextSeeker = Time.time + 0.8f;
                    break;
                case Stage.Bellows:
                    busyUntil = stageEnds;
                    nextBreath = Time.time + 0.8f;
                    break;
            }
        }

        private void StartWards()
        {
            if (wardShots != null) StopPattern(wardShots);
            int ward = 0;
            wardShots = StartPattern(new Pattern
            {
                Arms = 1, Arc = 0f, AimAt = TargetPoint, Interval = 99f, Speed = 10.5f, Spin = 0f,
                AimedEvery = (StandingParty <= 1 ? 2.4f : 1.9f) * pace / WardCount, Damage = Hit(WardHit),
                Kind = ProjectileKind.Firebolt, Duration = 600f, Range = 22f, Persistent = true, Origin = _ => WardPoint(ward++),
            });
        }

        private float WardSpinNow => IsSpawned ? (float)(NetworkManager.ServerTime.Time * WardSpin % 360.0) : Time.time * WardSpin;

        private Vector3 WardPoint(int k) =>
            transform.position + transform.rotation * Quaternion.Euler(0f, WardSpinNow + (k % WardCount) * 360f / WardCount, 0f) * Vector3.forward * WardRadius + Vector3.up * WardHeight;

        private Vector3 TargetPoint() => target != null ? target.transform.position : transform.position + transform.forward * 10f;

        private Vector3 Mouth => transform.position + Vector3.up * 2.4f * Size.Value + transform.forward * 0.8f * Size.Value;

        protected override void Update()
        {
            if (IsServer && !IsDead) TickBurns();
            if (HeldByStun()) { UpdateLook(); return; }
            if (IsServer && !IsDead && !Dormant && !InEntrance)
            {
                if (stageIndex < 0) EnterStage(0);
                else if (Time.time >= stageEnds && !Immune && !Dashing && !ComboRunning && !Casting) AdvanceStage();
                if (!Immune)
                {
                    TickPending();
                    TickStage();
                }
                TickSeekers();
            }
            base.Update();
            UpdateLook();
        }

        private void AdvanceStage()
        {
            if (CurrentStage == Stage.Ember && !skidded && StartSkid()) return;
            EnterStage(stageIndex + 1);
        }

        private void TickPending()
        {
            if (fanAt > 0f && Time.time >= fanAt)
            {
                fanAt = -1f;
                var origin = transform.position + Vector3.up * 2.4f * Size.Value;
                FireFan(origin, fanDir, 3, FanSpread, FanSpeed, Hit(FanHit), ProjectileKind.Firebolt, 26f);
                FanVolleys++;
                HurlFxRpc(origin);
            }
            if (ringAt > 0f && Time.time >= ringAt)
            {
                ringAt = -1f;
                var origin = transform.position + Vector3.up * 1.2f;
                FireRing(origin, KindleBolts, RingSpeed, Hit(RingHit), ProjectileKind.Firebolt, ringGap, KindleGap, 22f);
                KindleRings++;
                LastKindleGap = ringGap;
                PlayActionRpc(RigAction.Roar, 0.6f);
                RingFxRpc(origin);
            }
            if (summonAt > 0f && Time.time >= summonAt)
            {
                summonAt = -1f;
                minions.AddRange(Summon(1 + scaledPlayers, 4f, KindleSummonCast));
            }
            if (exhaleAt > 0f && Time.time >= exhaleAt)
            {
                exhaleAt = -1f;
                PlayHeldRpc(RigAction.Roar, 0.3f, 0.5f, BellowsStream);
                ExhaleRpc(Mouth);
            }
            if (streamEnds > 0f)
            {
                if (Time.time >= streamEnds) { streamEnds = -1f; stream = null; }
                else if (exhaleAt < 0f && stream != null) transform.rotation = Quaternion.Euler(0f, stream.AimYaw, 0f);
            }
        }

        private void TickStage()
        {
            switch (CurrentStage)
            {
                case Stage.Kindling:
                    if (ringAt < 0f && summonAt < 0f && Time.time >= nextRing && !Casting && !ComboRunning) Kindle();
                    if (furnace && Time.time >= nextSeeker && !Casting && !ComboRunning)
                    {
                        nextSeeker = Time.time + 3.2f * pace;
                        LooseSeekers();
                    }
                    break;
                case Stage.Ember:
                    if (skidding)
                    {
                        if (Time.time >= skidGoAt)
                        {
                            float grown = Mathf.Lerp(StageSize[(int)Stage.Ember], 1f, (Time.time - skidGoAt) / SkidGrow);
                            if (!Mathf.Approximately(grown, Size.Value)) Size.Value = grown;
                        }
                        break;
                    }
                    if (skidded || Dashing || agent == null || !agent.enabled || !agent.isOnNavMesh) break;
                    circleAngle += 70f * Time.deltaTime;
                    var r = 7f;
                    if (World.DungeonDirector.Layout != null && World.DungeonDirector.Layout.BossRoom != null)
                        r = Mathf.Max(4f, Mathf.Min(World.DungeonDirector.Layout.BossRoom.Size.x, World.DungeonDirector.Layout.BossRoom.Size.y) / 2f - 3f);
                    agent.isStopped = false;
                    agent.SetDestination(arena + new Vector3(Mathf.Cos(circleAngle * Mathf.Deg2Rad), 0f, Mathf.Sin(circleAngle * Mathf.Deg2Rad)) * r);
                    break;
                case Stage.Seekers:
                    if (Time.time >= nextSeeker && seekers.Count < MaxSeekers && !Casting && !ComboRunning)
                    {
                        nextSeeker = Time.time + 2.4f * pace;
                        LooseSeekers();
                    }
                    break;
                case Stage.Bellows:
                    if (exhaleAt < 0f && streamEnds < 0f && Time.time >= nextBreath && !Casting && !ComboRunning)
                    {
                        Breathe();
                        nextBreath = castUntil + BellowsRest * pace;
                    }
                    break;
            }
        }

        private void Kindle()
        {
            float tell = Tell(RingTell);
            ringAt = Time.time + tell;
            ringGap = Random.Range(0f, 360f);
            nextRing = ringAt + RingEvery * pace - tell;
            castUntil = Mathf.Max(castUntil, ringAt + 0.2f);
            busyUntil = Mathf.Max(busyUntil, castUntil);
            PlayHeldRpc(RigAction.Channel, tell, 0.9f, 0f);
            KindleFlareRpc(transform.position, Quaternion.Euler(0f, ringGap, 0f) * Vector3.forward, tell);
        }

        private void Breathe()
        {
            float warn = Tell(BellowsWarn);
            var face = TargetPoint() - transform.position;
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);
            stream = StartPattern(new Pattern
            {
                Arms = 5, Arc = 30f, AimAt = TargetPoint, TurnRate = BellowsTurn, Interval = 0.12f, Spin = 0f, Speed = 12f,
                Damage = Hit(BellowsHit), Kind = ProjectileKind.Firebolt, Duration = BellowsStream, WarnSeconds = BellowsWarn, Range = 22f, Origin = _ => Mouth,
            });
            exhaleAt = Time.time + warn;
            streamEnds = exhaleAt + BellowsStream;
            castUntil = Mathf.Max(castUntil, streamEnds + 0.3f);
            busyUntil = Mathf.Max(busyUntil, castUntil);
            BellowsBreaths++;
            PlayActionRpc(RigAction.Siphon, warn);
            InhaleRpc(Mouth, warn);
        }

        private void StartSpokes()
        {
            var p = StartPattern(new Pattern
            {
                Arms = 6, Interval = 0.1f, Spin = 1.2f, FlipEvery = 4.5f, Speed = 13f, Damage = Hit(SpokeHit),
                Kind = ProjectileKind.Firebolt, Duration = SpokeSeconds, WarnSeconds = SpokeWarn, Range = 26f,
            });
            FurnaceSpokes++;
            SpokeWedgesRpc(transform.position, p.Angle, Tell(SpokeWarn));
        }

        private bool StartSkid()
        {
            if (target == null) target = PickTarget();
            if (target == null) return false;
            var from = transform.position;
            var dir = target.transform.position - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return false;
            float run = (dir.magnitude + SkidOvershoot) / SkidSpeed;
            dir.Normalize();
            if (!DashTo(target.transform.position + dir * SkidOvershoot, SkidSpeed, SkidTell, SkidWidth, SkidHit, RigAction.Charge, 0f, SkidLanded)) return false;
            StopPatterns();
            skidFrom = from;
            skidGoAt = castUntil - run;
            skidded = skidding = true;
            EmberSkids++;
            SkidCueRpc(from);
            return true;
        }

        private void SkidLanded()
        {
            skidding = false;
            Size.Value = 1f;
            AddBurn(skidFrom, transform.position, SkidWidth / 2f, Hit(TrailBurnHit));
            SkidStopRpc(transform.position);
            OpenPunish(SkidPunish);
        }

        private void LooseSeekers()
        {
            PlayActionRpc(RigAction.Hurl, 0.5f);
            HurlFxRpc(transform.position + Vector3.up * 2f);
            foreach (var p in PlayerLife.All)
                if (p != null && p.Targetable && seekers.Count < MaxSeekers)
                    seekers.Add(new Seeker { Pos = transform.position + Vector3.up * 1.4f + Random.insideUnitSphere * 0.8f, Born = Time.time, Fuse = -1f });
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (CurrentStage != Stage.Striding || Time.time < nextVolley || target == null || fanAt > 0f || ComboRunning) return false;
            nextVolley = Time.time + 2.2f * pace / Cadence;
            float tell = Tell(FanTell);
            var origin = transform.position + Vector3.up * 2.4f * Size.Value;
            fanDir = AimDir(origin, FanSpeed);
            fanDir.y = 0f;
            if (fanDir.sqrMagnitude < 0.01f) fanDir = transform.forward;
            fanDir.Normalize();
            transform.rotation = Quaternion.LookRotation(fanDir);
            fanAt = Time.time + tell;
            castUntil = fanAt + FanRecover;
            busyUntil = Mathf.Max(busyUntil, castUntil);
            PlayActionRpc(RigAction.Hurl, tell / HurlRelease);
            FanTellRpc(transform.position, fanDir, tell);
            return true;
        }

        private void AddBurn(Vector3 a, Vector3 b, float radius, float dmg)
        {
            if (burns.Count == 0) nextBurnTick = Mathf.Max(nextBurnTick, Time.time + BurnTick);
            burns.Add(new Burn { A = a, B = b, Radius = radius, Until = Time.time + BurnSeconds, Damage = dmg });
            EmberPatches++;
            BurnRpc(a, b, radius, BurnSeconds);
        }

        private void TickBurns()
        {
            if (burns.Count == 0 || Time.time < nextBurnTick) return;
            nextBurnTick = Time.time + BurnTick;
            for (int i = burns.Count - 1; i >= 0; i--) if (Time.time >= burns[i].Until) burns.RemoveAt(i);
            if (burns.Count == 0) return;
            foreach (var p in Standing())
            {
                var at = p.transform.position;
                float worst = 0f;
                foreach (var b in burns)
                    if (Mathf.Abs(at.y - b.A.y) < 2f && FlatSegmentDistance(at, b.A, b.B) <= b.Radius + p.Health.BodyRadius) worst = Mathf.Max(worst, b.Damage);
                if (worst > 0f) p.Health.ServerDamage(worst, at, NetworkObjectId);
            }
        }

        private static float FlatSegmentDistance(Vector3 p, Vector3 a, Vector3 b)
        {
            p.y = a.y = b.y = 0f;
            var ab = b - a;
            float len = ab.sqrMagnitude;
            float t = len > 0.0001f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / len) : 0f;
            return Vector3.Distance(p, a + ab * t);
        }

        public bool ServerDebugStage(int index)
        {
            if (!IsServer || IsDead) return false;
            EnterStage(index);
            return true;
        }

        public bool ServerDebugKindle()
        {
            if (!IsServer || IsDead || ringAt > 0f) return false;
            Kindle();
            return true;
        }

        public bool ServerDebugBellows()
        {
            if (!IsServer || IsDead || streamEnds > 0f) return false;
            Breathe();
            return true;
        }

        public bool ServerDebugFurnace()
        {
            if (!IsServer || IsDead) return false;
            StartSpokes();
            return true;
        }

        public bool ServerDebugSkid() => IsServer && !IsDead && StartSkid();

        private struct Seeker { public Vector3 Pos; public float Born, Fuse; }
        private readonly List<Seeker> seekers = new List<Seeker>();
        public const float SeekerSpeed = 3.1f, SeekerReach = 1.5f, SeekerBurst = 2.2f, SeekerFuse = 0.55f, SeekerLife = 8f, SeekerHit = 0.9f;
        private float nextSeekerSync;

        private void TickSeekers()
        {
            if (seekers.Count == 0) return;
            for (int i = seekers.Count - 1; i >= 0; i--)
            {
                var s = seekers[i];
                PlayerLife near = null; float nd = float.MaxValue;
                foreach (var p in PlayerLife.All)
                {
                    if (p == null || !p.Targetable) continue;
                    float d = Vector3.Distance(p.transform.position + Vector3.up, s.Pos);
                    if (d < nd) { nd = d; near = p; }
                }
                if (s.Fuse < 0f)
                {
                    if (near != null) s.Pos = Vector3.MoveTowards(s.Pos, near.transform.position + Vector3.up, SeekerSpeed * Time.deltaTime);
                    if (nd < SeekerReach) { s.Fuse = Time.time + SeekerFuse; SeekerLitRpc(s.Pos); }
                    else if (Time.time - s.Born > SeekerLife) { seekers.RemoveAt(i); SeekerFizzleRpc(s.Pos); continue; }
                }
                else if (Time.time >= s.Fuse)
                {
                    foreach (var v in CombatQuery.Circle(s.Pos - Vector3.up, SeekerBurst, Team.Players)) v.ServerDamage(Hit(SeekerHit), s.Pos, NetworkObjectId);
                    SeekersBurst++;
                    SeekerBurstRpc(s.Pos);
                    seekers.RemoveAt(i);
                    continue;
                }
                seekers[i] = s;
            }
            if (Time.time >= nextSeekerSync)
            {
                nextSeekerSync = Time.time + 0.1f;
                var pos = new Vector3[seekers.Count];
                var lit = new bool[seekers.Count];
                for (int i = 0; i < seekers.Count; i++) { pos[i] = seekers[i].Pos; lit[i] = seekers[i].Fuse > 0f; }
                SeekersRpc(pos, lit);
            }
        }

        public void ServerDebugSeeker(Vector3 at) => seekers.Add(new Seeker { Pos = at, Born = Time.time, Fuse = -1f });

        [Rpc(SendTo.ClientsAndHost)]
        private void SeekersRpc(Vector3[] positions, bool[] lit)
        {
            for (int i = 0; i < seekerOrbs.Count; i++) seekerOrbs[i].gameObject.SetActive(i < positions.Length);
            while (seekerOrbs.Count < positions.Length)
            {
                var orb = MeshKit.Part(null, "Seeker", MeshKit.Ball(0.28f, 10, 8), Mat.Glow, Vector3.zero).transform;
                orb.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                seekerOrbs.Add(orb);
            }
            for (int i = 0; i < positions.Length; i++)
            {
                seekerTargets[i] = positions[i];
                ArtLibrary.SetGlow(seekerOrbs[i].GetComponent<Renderer>(), lit[i] ? new Color(1f, 0.95f, 0.7f) * 3f : Fire * 1.8f);
                seekerOrbs[i].localScale = lit[i] ? Vector3.one * (1f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 30f))) : Vector3.one;
            }
        }

        private readonly List<Transform> seekerOrbs = new List<Transform>();
        private readonly Vector3[] seekerTargets = new Vector3[16];

        [Rpc(SendTo.ClientsAndHost)]
        private void SeekerBurstRpc(Vector3 at)
        {
            Sfx.Play(Sound.Fire, at, 1f, 0.8f);
            Vfx.Fireball(at, SeekerBurst, Fire);
            Vfx.Ring(at - Vector3.up * 1.2f, SeekerBurst, Fire, 0.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SeekerLitRpc(Vector3 at)
        {
            Telegraph.Show(at - Vector3.up, SeekerBurst, SeekerFuse, null, Telegraph.Harm);
            Sfx.Play(Sound.Fire, at, 0.7f, 1.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SeekerFizzleRpc(Vector3 at) => Vfx.Smoke(at, 2, 0.3f, 1f);

        [Rpc(SendTo.ClientsAndHost)]
        private void HurlFxRpc(Vector3 at) => Sfx.Play(Sound.Fire, at, 0.8f, 1.3f);

        [Rpc(SendTo.ClientsAndHost)]
        private void FanTellRpc(Vector3 feet, Vector3 dir, float seconds)
        {
            var tint = new Color(1f, 0.15f, 0.05f, 0.12f);
            for (int i = -1; i <= 1; i++)
                Telegraph.ShowLine(feet, Quaternion.AngleAxis(i * FanSpread / 2f, Vector3.up) * dir, 26f, 1f, seconds, null, tint);
            Gather(seconds, 0.8f);
            Sfx.Play(Sound.Fire, feet + Vector3.up * 2.4f, 0.7f, 0.6f);
            Vfx.Embers(feet + Vector3.up * 2.4f + dir * 0.6f, 8, Fire, 1.5f, 0.06f, seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void KindleRoarRpc(Vector3 at)
        {
            Sfx.Play(Sound.Roar, at + Vector3.up * 2f, 0.9f, 0.8f);
            Vfx.Embers(at + Vector3.up * 1.4f, 20, Fire, 5f, 0.07f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void KindleFlareRpc(Vector3 at, Vector3 gapDir, float seconds)
        {
            var chest = at + Vector3.up * 1.2f;
            Gather(seconds, 1f);
            Vfx.Flash(chest, Fire, 3f, 6f, seconds);
            Vfx.Embers(chest, 14, Cinder, 2f, 0.06f, seconds);
            Sfx.Play(Sound.Fire, chest, 0.9f, 0.5f);
            Telegraph.ShowSafeCone(Vfx.Floor(at), gapDir, KindleGap, PatternWarnRadius, seconds + Telegraph.SafeFade, null);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RingFxRpc(Vector3 origin)
        {
            Sfx.Play(Sound.Fire, origin, 0.9f, 1.1f);
            Vfx.Ring(Vfx.Floor(origin) + Vector3.up * 0.05f, 2.5f, Fire, 0.35f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void InhaleRpc(Vector3 mouth, float seconds)
        {
            Sfx.Play(Sound.Whisper, mouth, 1f, 0.35f);
            Sfx.Play(Sound.Fire, mouth, 0.6f, 0.4f);
            Vfx.Smoke(mouth + transform.forward * 1.5f, 4, 1.2f, seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ExhaleRpc(Vector3 mouth)
        {
            Sfx.Play(Sound.Fire, mouth, 1f, 0.7f);
            Vfx.Flash(mouth, Fire, 4f, 8f, 0.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FurnaceRpc(Vector3 at)
        {
            Sfx.Play(Sound.Roar, at + Vector3.up * 2f, 1f, 0.6f);
            Vfx.Flash(at + Vector3.up * 1.5f, Fire, 6f, 14f, 0.6f);
            Vfx.Embers(at + Vector3.up * 1.4f, 30, Fire, 7f, 0.08f, 1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SpokeWedgesRpc(Vector3 at, float baseYaw, float seconds)
        {
            var feet = Vfx.Floor(at);
            for (int k = 0; k < 6; k++)
                Telegraph.ShowSafeCone(feet, Quaternion.Euler(0f, baseYaw + 30f + k * 60f, 0f) * Vector3.forward, 36f, 7f, seconds + Telegraph.SafeFade, null);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SkidCueRpc(Vector3 at)
        {
            Sfx.Play(Sound.Growl, at + Vector3.up * 1.2f, 0.8f, 1.3f);
            Sfx.Play(Sound.Fire, at, 0.9f, 1.4f);
            Vfx.Embers(at + Vector3.up * 0.6f, 14, Cinder, 3f, 0.06f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SkidStopRpc(Vector3 at)
        {
            Sfx.Play(Sound.Slam, at, 0.9f, 0.8f);
            Vfx.Smoke(at, 5, 1.4f, 1.4f);
            Vfx.Embers(at + Vector3.up * 0.4f, 18, Fire, 4.5f, 0.07f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BurnRpc(Vector3 a, Vector3 b, float radius, float seconds) => StartCoroutine(BurnVisual(a, b, radius, seconds));

        private IEnumerator BurnVisual(Vector3 a, Vector3 b, float radius, float seconds)
        {
            a = Vfx.Floor(a) + Vector3.up * 0.04f;
            var along = b - a;
            along.y = 0f;
            float len = along.magnitude;
            var root = new GameObject("EmberBurn").transform;
            root.position = a;
            if (len > 0.1f) root.rotation = Quaternion.LookRotation(along);
            burnFx.Add(root.gameObject);
            var disc = MeshKit.Cylinder(1f, 1f, 0.01f, 24);
            ArtLibrary.Tint(MeshKit.Part(root, "Fill", disc, Mat.Telegraph, Vector3.zero, Vector3.zero, new Vector3(radius, 1f, radius)).GetComponent<Renderer>(), BurnFill);
            if (len > 0.1f)
            {
                ArtLibrary.Tint(MeshKit.Part(root, "Strip", MeshKit.Box(new Vector3(1f, 0.01f, 1f)), Mat.Telegraph, new Vector3(0f, 0f, len / 2f), Vector3.zero, new Vector3(radius * 2f, 1f, len)).GetComponent<Renderer>(), BurnFill);
                ArtLibrary.Tint(MeshKit.Part(root, "Fill", disc, Mat.Telegraph, new Vector3(0f, 0f, len), Vector3.zero, new Vector3(radius, 1f, radius)).GetComponent<Renderer>(), BurnFill);
            }
            var cracks = new List<Renderer>();
            int count = 4 + Mathf.RoundToInt(len / 1.2f);
            var crackMesh = MeshKit.Box(new Vector3(0.08f, 0.02f, 1f));
            for (int i = 0; i < count; i++)
            {
                var c = MeshKit.Part(root, "Crack", crackMesh, Mat.Glow, new Vector3(Random.Range(-0.6f, 0.6f) * radius, 0.01f, Random.Range(-0.4f * radius, len + 0.4f * radius)),
                    new Vector3(0f, Random.Range(0f, 180f), 0f), new Vector3(1f, 1f, radius * Random.Range(0.4f, 0.9f))).GetComponent<Renderer>();
                ArtLibrary.SetGlow(c, Fire * 1.4f);
                cracks.Add(c);
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Sfx.Play(Sound.Fire, a, 0.8f, 0.7f);
            float end = Time.time + seconds;
            while (Time.time < end && root != null)
            {
                Vfx.Embers(root.TransformPoint(new Vector3(Random.Range(-0.7f, 0.7f) * radius, 0.1f, Random.Range(0f, len))), 2, Fire, 1.6f, 0.05f, 0.7f);
                float left = end - Time.time;
                if (left < 0.6f) foreach (var c in cracks) ArtLibrary.SetGlow(c, Fire * 1.4f * Mathf.Clamp01(left / 0.6f));
                yield return new WaitForSeconds(0.2f);
            }
            if (root == null) yield break;
            burnFx.Remove(root.gameObject);
            Destroy(root.gameObject);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void StageFxRpc(byte stage, Vector3 at)
        {
            bool bright = stage == (byte)Stage.Ember || stage == (byte)Stage.Bellows;
            Sfx.Play(Sound.Fire, at + Vector3.up, 1f, bright ? 1.5f : 0.7f);
            Vfx.Embers(at + Vector3.up * 1.4f, 26, bright ? Cinder : Fire, 6f, 0.07f, 0.9f);
            Vfx.Flash(at + Vector3.up * 1.5f, Fire, 4f, 10f, 0.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BurnOutRpc(Vector3 at)
        {
            Vfx.Smoke(at + Vector3.up * 0.5f, 3, 0.5f, 1.2f);
            Vfx.Embers(at + Vector3.up * 0.6f, 10, Fire, 3f, 0.05f, 0.6f);
        }

        protected override void OnDied(Health h)
        {
            base.OnDied(h);
            if (!IsServer) return;
            seekers.Clear();
            burns.Clear();
            SeekersRpc(new Vector3[0], new bool[0]);
            foreach (var m in minions) if (m != null && m.IsSpawned && !m.IsDead) m.NetworkObject.Despawn();
        }

        private Vector3 baseRigScale;
        private float shownSize = 1f, capsuleH, capsuleR, capsuleY;
        private CapsuleCollider capsule;
        private Transform wards;

        private void UpdateLook()
        {
            for (int i = 0; i < seekerOrbs.Count; i++)
                if (seekerOrbs[i].gameObject.activeSelf) seekerOrbs[i].position = Vector3.Lerp(seekerOrbs[i].position, seekerTargets[i], Time.deltaTime * 12f);
            if (Rig == null) return;
            if (baseRigScale == Vector3.zero)
            {
                baseRigScale = Rig.transform.localScale;
                if (TryGetComponent(out capsule)) { capsuleH = capsule.height; capsuleR = capsule.radius; capsuleY = capsule.center.y; }
            }
            shownSize = Mathf.MoveTowards(shownSize, IsDead ? shownSize : Size.Value, Time.deltaTime * 1.2f);
            Rig.transform.localScale = baseRigScale * shownSize;

            if (capsule != null) { capsule.height = capsuleH * shownSize; capsule.radius = capsuleR * shownSize; capsule.center = new Vector3(0f, capsuleY * shownSize, 0f); }
            if (wards == null)
            {
                wards = new GameObject("CinderWards").transform;
                wards.SetParent(transform, false);
                for (int w = 0; w < WardCount; w++)
                {
                    var c = MeshKit.Part(wards, "Ward", MeshKit.Ball(0.22f, 8, 6), Mat.Glow, Quaternion.Euler(0f, w * 360f / WardCount, 0f) * Vector3.forward * WardRadius + Vector3.up * WardHeight);
                    ArtLibrary.SetGlow(c.GetComponent<Renderer>(), Cinder * 2f);
                    c.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            wards.gameObject.SetActive(!IsDead && !Dormant);
            wards.localRotation = Quaternion.Euler(0f, WardSpinNow, 0f);

            Rig.GlowColor = CurrentStage == Stage.Ember ? Cinder : Fire;
        }

        public override void OnNetworkDespawn()
        {
            foreach (var o in seekerOrbs) if (o != null) Destroy(o.gameObject);
            seekerOrbs.Clear();
            foreach (var b in burnFx) if (b != null) Destroy(b);
            burnFx.Clear();
            base.OnNetworkDespawn();
        }

        protected override void DressRig(HumanoidRig rig)
        {
            if (rig.Head == null || rig.Torso == null) return;

            foreach (float s in new[] { -1f, 1f })
                ArtLibrary.Tint(MeshKit.Part(rig.Head, "Horn", MeshKit.Cylinder(0.05f, 0f, 0.42f, 6), Mat.Steel, new Vector3(s * 0.11f, 0.2f, -0.02f), new Vector3(-25f, 0f, s * -28f)).GetComponent<Renderer>(), Soot);
            for (int i = 0; i < 6; i++)
            {
                var flame = MeshKit.Part(rig.Head, "Flame", MeshKit.Cylinder(0.035f, 0f, 0.22f, 5), Mat.Glow, Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * 0.12f + Vector3.up * 0.26f);
                ArtLibrary.SetGlow(flame.GetComponent<Renderer>(), Fire * 2f);
            }
            for (int i = 0; i < 5; i++)
            {
                var crack = MeshKit.Part(rig.Torso, "FireCrack", MeshKit.Box(new Vector3(0.02f, 0.22f, 0.01f)), Mat.Glow, new Vector3(-0.12f + i * 0.06f, 0.25f + (i % 2) * 0.08f, 0.2f), new Vector3(0f, 0f, i * 23f - 40f));
                ArtLibrary.SetGlow(crack.GetComponent<Renderer>(), Fire * 1.6f);
            }
        }

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            if (form == 0 || rig.Head == null || rig.Torso == null || rig.Torso.Find("BellowsVent") != null) return;
            var added = new List<Renderer>();
            foreach (float s in new[] { -1f, 1f })
            {
                var horn = MeshKit.Part(rig.Head, "HornFlare", MeshKit.Cylinder(0.075f, 0f, 0.64f, 6), Mat.Steel, new Vector3(s * 0.13f, 0.2f, -0.03f), new Vector3(-32f, 0f, s * -36f));
                ArtLibrary.Tint(horn.GetComponent<Renderer>(), Soot);
                var tip = MeshKit.Part(horn.transform, "HornFire", MeshKit.Cylinder(0.045f, 0f, 0.3f, 5), Mat.Glow, Vector3.up * 0.5f);
                ArtLibrary.SetGlow(tip.GetComponent<Renderer>(), Fire * 1.8f);
                added.Add(horn.GetComponent<Renderer>());
                added.Add(tip.GetComponent<Renderer>());

                var vent = MeshKit.Part(rig.Torso, "BellowsVent", MeshKit.Cylinder(0.1f, 0.06f, 0.2f, 8), Mat.Steel, new Vector3(s * 0.2f, 0.42f, -0.12f), new Vector3(-20f, 0f, s * -15f));
                ArtLibrary.Tint(vent.GetComponent<Renderer>(), Soot);
                var plume = MeshKit.Part(vent.transform, "VentFire", MeshKit.Cylinder(0.07f, 0f, 0.4f, 6), Mat.Glow, Vector3.up * 0.16f);
                ArtLibrary.SetGlow(plume.GetComponent<Renderer>(), Fire * 1.8f);
                added.Add(vent.GetComponent<Renderer>());
                added.Add(plume.GetComponent<Renderer>());
            }
            for (int i = 0; i < 8; i++)
            {
                var outward = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                var flame = MeshKit.Part(rig.Head, "Crown", MeshKit.Cylinder(0.05f, 0f, 0.33f, 5), Mat.Glow, outward * 0.15f + Vector3.up * 0.26f, new Vector3(outward.z * 12f, 0f, -outward.x * 12f));
                ArtLibrary.SetGlow(flame.GetComponent<Renderer>(), Fire * 1.8f);
                added.Add(flame.GetComponent<Renderer>());
            }
            for (int i = 0; i < 7; i++)
            {
                bool back = i >= 4;
                float x = back ? -0.09f + (i - 4) * 0.09f : -0.15f + i * 0.1f;
                var crack = MeshKit.Part(rig.Torso, "BellowsCrack", MeshKit.Box(new Vector3(0.025f, 0.3f, 0.012f)), Mat.Glow, new Vector3(x, 0.2f + (i % 2) * 0.1f, back ? -0.2f : 0.21f), new Vector3(0f, 0f, i * 31f - 50f));
                ArtLibrary.SetGlow(crack.GetComponent<Renderer>(), Fire * 1.8f);
                added.Add(crack.GetComponent<Renderer>());
            }
            foreach (var r in added) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
