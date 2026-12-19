using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class CardinalBrain : BossBrain
    {
        public override string DisplayName => "The Pale Cardinal";
        public override string Epithet => "Last Voice of the Black Cathedral";
        public override string LastWords => "The hymn... ends... and so... they wake...";
        public override string Hint => "Stand where the light is golden.";
        public override Progression.Deeds.Deed Deed => Progression.Deeds.Deed.Cardinal;
        protected override byte EntranceStyle => 4;
        protected override DashStyle Dash => DashStyle.Leap;
        protected override float[] PhaseGates => CardinalGates;
        private static readonly BossTactics CardinalTactics = new BossTactics { Move = MoveStyle.Strafe, MoveEvery = 10f, Role = RoleKind.Intercept, RoleName = "PENITENT CANDLES", RoleEvery = 26f, RoleHit = 0.8f, RoleAilment = Deepbound.Player.Ailment.Scorched, AilmentSeconds = 5f, Gimmick = GimmickKind.ClosingWalls, GimmickName = "THE NAVE NARROWS", GimmickGate = 1, GimmickEvery = 34f, GimmickHit = 1f, GimmickAilment = Deepbound.Player.Ailment.Scorched, Tint = new Color(1f, 0.65f, 0.3f) };
        protected override BossTactics Tactics => CardinalTactics;
        protected override string DesperationName => "THE BELL TOLLS";
        protected override string DesperationLine => "Let the bell light every stone. Hide, if you can.";
        public const float DesperationPillarRing = 6.5f, DesperationShadow = 8f, DesperationShadowWidth = 3f;
        private static readonly List<Vector3> bellPillars = new List<Vector3>();

        protected override bool BeginDesperation() => CastZones(DesperationName, Gold, DesperationHit, Ailment.Scorched, RigAction.Cataclysm, DesperationLead, (show, start) =>
        {
            var c = DesperationArena(out var half);
            var director = World.DungeonDirector.Instance;
            var me = transform.position;
            float yaw = Random.Range(0f, 90f);
            bellPillars.Clear();
            for (int k = 0; k < 4 && director != null; k++)
            {
                var rot = Quaternion.Euler(0f, yaw + k * 90f, 0f);
                var at = me + rot * Vector3.forward * DesperationPillarRing;
                at.x = Mathf.Clamp(at.x, c.x - half.x, c.x + half.x);
                at.z = Mathf.Clamp(at.z, c.z - half.y, c.z + half.y);
                if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
                if (director.ServerSpawnMasonry(at, rot) != null) bellPillars.Add(at);
            }
            if (bellPillars.Count == 0) return;
            AddZone(show, start, ZoneShape.Rect, c - Vector3.right * half.x, Vector3.right, half.x * 2f, half.y * 2f);
            foreach (var p in bellPillars)
            {
                var away = p - me;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) continue;
                away.Normalize();
                AddZone(show, start, ZoneShape.Rect, p + away * 0.6f, away, DesperationShadow, DesperationShadowWidth, 0f, true);
            }
        });
        protected override ProjectileKind? QuickKind => ProjectileKind.Smite;
        protected override Color ShockwaveColor => Gold;
        protected override bool Hunts => false;
        protected override bool LanceFans => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override bool AutoDash => true;
        protected override float FuryAfter => 375f;

        public static readonly Color Gold = new Color(1f, 0.8f, 0.35f);
        private static readonly Color HolyTint = new Color(1f, 0.72f, 0.25f, 0.32f), HolyFill = new Color(1f, 0.7f, 0.25f, 0.28f);
        private static readonly float[] CardinalGates = { 0.7f, 0.4f, 0.12f };

        public const float LatticeCell = 4.4f, LatticeEmpty = 0.2f, LatticeEmptyLate = 0.15f, LatticeCast = 0.9f, LatticeTell = 1.3f, LatticeHit = 1.1f;
        public const float LatticeEvery = 7.5f, LatticeEveryLate = 5f, LatticeFirst = 5f, LatticeFallback = 22f;
        public const float PealEvery = 11f, PealEveryLate = 8f, PealFirst = 8f, PealTell = 1.1f, PealSettle = 0.1f, PealGap = 0.85f, PealSpeed = 9f, PealReach = 18f;
        public const float PealRadius = 2.5f, PealHit = 0.8f, PealPunish = 0.6f, PealAfterLattice = 0.6f;
        public const int PealTolls = 3;
        public const float RiteFarAt = 5f, RiteReach = 12f, RitePunish = 1.5f, LashLength = 9f, LashCooldown = 6f, LashRecover = 0.9f;
        public const float ProcessionEvery = 12f, ProcessionCast = 1.1f, RowEvery = 0.9f, RowTell = 1f, RowFirst = 3f, RowSpacing = 3f, RowHit = 1f;
        public const float PillarRadius = 1.1f, PillarStep = 2.2f, RowGap = 4f, GapShift = 3f, RowInset = 0.5f, RowReach = 12f;
        public const int RowsMin = 5, RowsMax = 7;
        public const float BrandCooldown = 15f, BrandSeconds = 4.5f, BrandRadius = 4.5f, BrandCast = 0.8f, BrandBearerHit = 0.3f, BrandCaughtHit = 1.2f;
        public const float HolyFireSeconds = 6f, HolyFireRadius = 2.6f, HolyFireTick = 0.5f, HolyFireHit = 0.15f;
        public const float LeapPunish = 1.4f, DescentTell = 1f, DescentAir = 1.1f, DescentRadius = 4f, DescentHit = 1.5f, DescentPunish = 1.6f;
        public const float HymnSeconds = 10f, RoseFirst = 0.4f, RoseEvery = 1.4f, RoseTell = 1f, RoseHit = 0.9f, RoseWedge = 45f, RoseTurn = 22.5f, RosePealDelay = 0.7f, RoseFallback = 14f;
        public const float LastRitesPace = 0.9f;

        private enum Rite : byte { Sermon, Excommunication, LastRites, FinalHymn }

        private sealed class Row { public Vector3 At, Right; public float Lo, Hi, Gap, WarnAt, FallAt; public bool Warned; }
        private sealed class RoseWave { public float Yaw, At; public bool Peals; }
        private struct HolyFire { public Vector3 At; public float Until; }

        private static readonly List<Vector3> spots = new List<Vector3>();
        private readonly List<Row> rows = new List<Row>();
        private readonly List<RoseWave> roseWaves = new List<RoseWave>();
        private readonly List<HolyFire> fires = new List<HolyFire>();
        private readonly HashSet<Health> struck = new HashSet<Health>();

        private Rite rite;
        protected override bool HoldsGround => tollsLeft > 0 || brandBurstsAt >= 0f || pealQueuedAt >= 0f || roseUntil > Time.time || rosePealAt >= 0f;

        private float nextLattice, nextPeal, nextProcession, nextBrand, brandBurstsAt = -1f;
        private float pealAt, pealQueuedAt = -1f, nextFireTick;
        private int tollsLeft;
        private Vector3 pealFrom;
        private bool leapPending;
        private float roseUntil = -1f, nextRose, roseYaw, roseRadius, rosePealAt = -1f;
        private int roseWave;
        private Vector3 roseCentre;
        private PlayerLife branded;

        public int LatticesCast { get; private set; }
        public int LastLatticeEmpty { get; private set; }
        public int LastLatticeCells { get; private set; }
        public int PealsCast { get; private set; }
        public int TollsRung { get; private set; }
        public int ProcessionsCast { get; private set; }
        public int LastProcessionRows { get; private set; }
        public int RowsFallen { get; private set; }
        public int RoseWaves { get; private set; }
        public int HolyDescents { get; private set; }
        public int LeapPunishes { get; private set; }
        public int HolyFires { get; private set; }
        public int BrandsBurst { get; private set; }
        public int LastBrandCaught { get; private set; }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            nextLattice = Time.time + LatticeFirst;
            nextPeal = Time.time + PealFirst;
        }

        protected override void BuildKit(byte form)
        {
            var lash = Lane(RigAction.Lash, RigAction.Lash, 0.7f, LashLength, 1.4f, 1f);
            var swing = Cut(RigAction.Windup, RigAction.Swing, 0.5f, 120f, 4f, 1f);
            swing.Far = new[] { lash };
            swing.FarAt = RiteFarAt;
            var plant = Area(RigAction.Plant, RigAction.Plant, 0.7f, PealRadius, 0f, PealHit, 0.3f);
            plant.OnRelease = (origin, dir) => Toll(origin, RiteReach);
            var thrust = Lane(RigAction.Thrust, RigAction.Thrust, 0.6f, 5.5f, 1.4f, 1f);
            Kit.Add(new ComboString
            {
                Steps = form == 0
                    ? new[] { thrust, swing, plant }
                    : new[] { thrust, swing, Cut(RigAction.Backhand, RigAction.Backhand, 0.5f, 130f, 4f, 0.9f), plant },
                Weight = 1f, MinRange = 0f, MaxRange = 5f, Punish = RitePunish,
            });
            Kit.Add(new ComboString { Steps = new[] { lash }, Weight = 1f, MinRange = 4f, MaxRange = LashLength, Recover = LashRecover, Cooldown = LashCooldown, RecoverPose = RigAction.Recover });
        }

        protected override void OnPhaseGate(int index)
        {
            if (index == 0)
            {
                rite = Rite.Excommunication;
                Transition("Excommunication", "You are cast out. All of you.", 1.6f, () =>
                {
                    nextBrand = Time.time + 4f;
                    nextProcession = Time.time + 2f;
                }, RigAction.Roar);
                return;
            }
            if (index == 1)
            {
                rite = Rite.LastRites;
                ArenaShiftNow(1);
                ChangeForm("Last Rites", "The hymn is broken... no matter. I am the hymn.", 1, 2.8f, () =>
                {
                    nextLattice = Time.time + 1f;
                    nextPeal = Time.time;
                    PacePhase = LastRitesPace;
                });
                return;
            }
            rite = Rite.FinalHymn;
            CancelPeal();
            Survive("Final Hymn", "Kneel. Kneel, and burn.", null, HymnSeconds, () => Taunt("Still standing? Then come and end it."));
            PlayHeldRpc(RigAction.Pray, 1.6f, 0.2f, HymnSeconds - 1.6f);
            HymnRpc(transform.position);
            BeginRose(HymnSeconds);
        }

        protected override void OnBroken() => CancelPeal();

        public override void ServerStun(float seconds)
        {
            if (IsServer) CancelPeal();
            base.ServerStun(seconds);
        }

        private void CancelPeal()
        {
            tollsLeft = 0;
            pealQueuedAt = -1f;
        }

        protected override void ClearForDesperation()
        {
            base.ClearForDesperation();
            CancelPeal();
            roseUntil = -1f;
            rosePealAt = -1f;
            brandBurstsAt = -1f;
            castUntil = Mathf.Min(castUntil, Time.time);
        }

        public override bool ServerBossDash()
        {
            if (Form.Value >= 1) return HolyDescent();
            if (!base.ServerBossDash()) return false;
            leapPending = true;
            return true;
        }

        private bool HolyDescent()
        {
            if (target == null) target = PickTarget();
            if (target == null || !target.TryGetComponent<PlayerLife>(out var p)) return false;
            var at = PredictedFeet(p, Tell(DescentTell) + DescentAir);
            if (!LeapSlam(at, DescentTell, DescentAir, DescentRadius, DescentHit, DescentPunish, () => Toll(at, PealReach))) return false;
            bossDashReadyAt = Time.time + BossDashCooldown;
            HolyDescents++;
            DescentRpc(transform.position);
            return true;
        }

        private void TickLeapLanding()
        {
            if (!leapPending || Dashing) return;
            leapPending = false;
            if (IsStunned || Immune) return;
            OpenPunish(LeapPunish);
            LeapPunishes++;
        }

        protected override void Update()
        {
            if (IsServer && !IsDead)
            {
                TickBrand();
                TickHolyFire();
                TickRows();
                TickRose();
                TickPeal();
                TickLeapLanding();
            }
            if (HeldByStun()) return;
            if (IsServer && !IsDead) TickQueuedPeal();
            base.Update();
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (InSurvival || tollsLeft > 0) return false;
            if (rite >= Rite.Excommunication && brandBurstsAt < 0f && Time.time >= nextBrand && Brand()) return true;
            if (rite == Rite.Excommunication && Time.time >= nextProcession && Procession()) return true;
            if (pealQueuedAt < 0f && Time.time >= nextLattice)
            {
                CastJudgement();
                return true;
            }
            if (rite < Rite.LastRites && Time.time >= nextPeal) return BeginPeal();
            return base.ChooseSpecialAttack(distanceToTarget);
        }

        private int CastJudgement()
        {
            ArenaBounds(out var centre, out var size);
            if (size.x < LatticeCell || size.y < LatticeCell) size = new Vector2(LatticeFallback, LatticeFallback);
            bool late = rite >= Rite.LastRites;
            int empty = CastLattice(centre, size, LatticeCell, late ? LatticeEmptyLate : LatticeEmpty, LatticeCast, LatticeTell, LatticeHit);
            float resolves = Time.time + LatticeCast + Tell(LatticeTell);
            LastLatticeCells = Mathf.Clamp(Mathf.FloorToInt(size.x / LatticeCell), 1, LatticeMax) * Mathf.Clamp(Mathf.FloorToInt(size.y / LatticeCell), 1, LatticeMax);
            LastLatticeEmpty = empty;
            LatticesCast++;
            nextLattice = Time.time + (late ? LatticeEveryLate : LatticeEvery);
            if (late && pealQueuedAt < 0f && resolves + PealAfterLattice >= nextPeal) pealQueuedAt = resolves + PealAfterLattice;
            LatticeTollRpc(transform.position);
            return empty;
        }

        private bool BeginPeal()
        {
            float tell = Tell(PealTell);
            pealFrom = transform.position;
            pealAt = Time.time + tell;
            tollsLeft = PealTolls;
            castUntil = pealAt + PealGap * (PealTolls - 1) + 0.2f;
            busyUntil = Mathf.Max(busyUntil, castUntil);
            nextPeal = Time.time + (rite >= Rite.LastRites ? PealEveryLate : PealEvery);
            PealsCast++;
            PlayActionRpc(RigAction.Plant, tell + PealSettle);
            CircleTelegraphRpc(pealFrom, PealRadius, tell, false);
            PealTellRpc(pealFrom);
            return true;
        }

        private void TickQueuedPeal()
        {
            if (pealQueuedAt < 0f || Time.time < pealQueuedAt || tollsLeft > 0 || ComboRunning || Dashing || attacking || Casting || Immune || Dormant) return;
            pealQueuedAt = -1f;
            BeginPeal();
        }

        private void TickPeal()
        {
            if (tollsLeft <= 0 || Time.time < pealAt) return;
            Toll(pealFrom, PealReach);
            if (--tollsLeft > 0)
            {
                pealAt += PealGap;
                PlayActionRpc(RigAction.Plant, PealGap);
                return;
            }
            OpenPunish(PealPunish, RigAction.Plant);
        }

        private void Toll(Vector3 at, float reach)
        {
            LaunchShockwave(at, PealSpeed, reach, Hit(PealHit));
            TollsRung++;
            TollRpc(at);
        }

        private bool Procession()
        {
            nextProcession = Time.time + ProcessionEvery;
            if (target == null) target = PickTarget();
            if (target == null) return false;
            var from = transform.position;
            var dir = target.transform.position - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = new Vector3(transform.forward.x, 0f, transform.forward.z);
            dir.Normalize();
            var right = new Vector3(dir.z, 0f, -dir.x);
            int count = Mathf.RoundToInt(Mathf.Lerp(RowsMin, RowsMax, Mathf.InverseLerp(CardinalGates[0], CardinalGates[1], health.Fraction)));
            float gap = Random.Range(-RowGap / 2f, RowGap / 2f), sign = Random.value < 0.5f ? -1f : 1f, tell = Tell(RowTell);
            int made = 0;
            for (int k = 0; k < count; k++)
            {
                var at = from + dir * (RowFirst + k * RowSpacing);
                if (!Span(at, right, out float lo, out float hi) || hi - lo < RowGap + PillarStep) continue;
                if (made > 0) gap += sign * GapShift;
                float min = lo + RowGap / 2f, max = hi - RowGap / 2f;
                if (gap > max) { gap = Mathf.Max(min, 2f * max - gap); sign = -1f; }
                else if (gap < min) { gap = Mathf.Min(max, 2f * min - gap); sign = 1f; }
                float warn = Time.time + made * RowEvery;
                rows.Add(new Row { At = at, Right = right, Lo = lo, Hi = hi, Gap = gap, WarnAt = warn, FallAt = warn + tell });
                made++;
            }
            if (made == 0) return false;
            castUntil = Time.time + ProcessionCast;
            busyUntil = Mathf.Max(busyUntil, castUntil);
            PlayHeldRpc(RigAction.Point, 0.5f, 0.6f, ProcessionCast - 0.5f);
            ProcessionRpc(from, dir);
            ProcessionsCast++;
            LastProcessionRows = made;
            return true;
        }

        private bool Span(Vector3 at, Vector3 right, out float lo, out float hi)
        {
            lo = -RowReach;
            hi = RowReach;
            if (!ArenaBounds(out var c, out var size)) return true;
            float hx = size.x / 2f - RowInset, hz = size.y / 2f - RowInset;
            if (Mathf.Abs(at.x - c.x) > hx || Mathf.Abs(at.z - c.z) > hz) return false;
            return Clip(at.x - c.x, right.x, hx, ref lo, ref hi) && Clip(at.z - c.z, right.z, hz, ref lo, ref hi);
        }

        private static bool Clip(float offset, float step, float half, ref float lo, ref float hi)
        {
            if (Mathf.Abs(step) < 0.0001f) return Mathf.Abs(offset) <= half;
            float a = (-half - offset) / step, b = (half - offset) / step;
            lo = Mathf.Max(lo, Mathf.Min(a, b));
            hi = Mathf.Min(hi, Mathf.Max(a, b));
            return hi > lo;
        }

        private static void RowSpots(Vector3 at, Vector3 right, float lo, float hi, float gap, List<Vector3> into)
        {
            into.Clear();
            for (float s = lo + PillarRadius; s <= hi - PillarRadius + 0.01f; s += PillarStep)
                if (Mathf.Abs(s - gap) >= RowGap / 2f + PillarRadius) into.Add(at + right * s);
        }

        private void TickRows()
        {
            for (int i = rows.Count - 1; i >= 0; i--)
            {
                var r = rows[i];
                if (!r.Warned && Time.time >= r.WarnAt)
                {
                    r.Warned = true;
                    RowWarnRpc(r.At, r.Right, r.Lo, r.Hi, r.Gap, Mathf.Max(0.1f, r.FallAt - Time.time));
                }
                if (Time.time < r.FallAt) continue;
                rows.RemoveAt(i);
                RowSpots(r.At, r.Right, r.Lo, r.Hi, r.Gap, spots);
                struck.Clear();
                foreach (var s in spots)
                    foreach (var v in CombatQuery.Circle(s + Vector3.up * 0.9f, PillarRadius, Team.Players))
                        if (struck.Add(v)) v.ServerDamage(Hit(RowHit), s + Vector3.up, NetworkObjectId);
                RowsFallen++;
                RowFallsRpc(r.At, r.Right, r.Lo, r.Hi, r.Gap);
            }
        }

        private void BeginRose(float seconds)
        {
            ArenaBounds(out roseCentre, out var size);
            roseRadius = size.x > 1f && size.y > 1f ? size.magnitude / 2f : RoseFallback;
            roseYaw = Random.Range(0f, RoseWedge);
            roseWave = 0;
            nextRose = Time.time + RoseFirst;
            roseUntil = Time.time + seconds;
            rosePealAt = -1f;
        }

        private void TickRose()
        {
            if (roseUntil > 0f && Time.time >= nextRose)
            {
                float tell = Tell(RoseTell);
                if (Time.time + tell > roseUntil) roseUntil = -1f;
                else
                {
                    float yaw = roseYaw + (roseWave / 2) * RoseTurn + (roseWave % 2) * RoseWedge;
                    roseWaves.Add(new RoseWave { Yaw = yaw, At = Time.time + tell, Peals = roseWave % 2 == 0 });
                    RoseWaveRpc(roseCentre, yaw, roseRadius, tell);
                    roseWave++;
                    nextRose += RoseEvery;
                }
            }
            for (int i = roseWaves.Count - 1; i >= 0; i--)
            {
                var w = roseWaves[i];
                if (Time.time < w.At) continue;
                roseWaves.RemoveAt(i);
                foreach (var p in Standing())
                {
                    var d = p.transform.position - roseCentre;
                    d.y = 0f;
                    float dist = d.magnitude;
                    if (dist > roseRadius + p.Health.BodyRadius) continue;
                    float slack = dist > 0.1f ? Mathf.Atan2(p.Health.BodyRadius, dist) * Mathf.Rad2Deg : RoseWedge;
                    if (dist > 0.5f && Mathf.Repeat(Mathf.DeltaAngle(w.Yaw, YawOf(d)) + RoseWedge / 2f + slack, 90f) > RoseWedge + 2f * slack) continue;
                    p.Health.ServerDamage(Hit(RoseHit), roseCentre + Vector3.up, NetworkObjectId);
                }
                RoseWaves++;
                RoseFallsRpc(roseCentre, w.Yaw, roseRadius);
                if (w.Peals) rosePealAt = Time.time + RosePealDelay;
            }
            if (rosePealAt > 0f && Time.time >= rosePealAt)
            {
                rosePealAt = -1f;
                Toll(transform.position, PealReach);
            }
        }

        private bool Brand()
        {
            PlayerLife pick = null;
            int bestCrowd = -1;
            foreach (var p in Standing())
            {
                int crowd = 0;
                foreach (var q in Standing())
                    if (q != p && Vector3.Distance(q.transform.position, p.transform.position) < BrandRadius * 1.5f) crowd++;
                if (crowd > bestCrowd || (crowd == bestCrowd && Random.value < 0.5f)) { bestCrowd = crowd; pick = p; }
            }
            if (pick == null) return false;
            branded = pick;
            float seconds = Tell(BrandSeconds);
            brandBurstsAt = Time.time + seconds;
            nextBrand = Time.time + BrandCooldown * (rite >= Rite.LastRites ? 0.75f : 1f) / Cadence;
            castUntil = Time.time + BrandCast;
            busyUntil = Mathf.Max(busyUntil, castUntil);
            PlayActionRpc(RigAction.Point, BrandCast);
            GatherRpc(BrandCast, 0.7f);
            BrandRpc(pick.NetworkObjectId, BrandRadius, seconds);
            Taunt(StandingParty > 1 ? "You. You are cast out. Take your sin away from them." : "I cast you out. Burn alone.");
            return true;
        }

        private void TickBrand()
        {
            if (brandBurstsAt < 0f || Time.time < brandBurstsAt) return;
            brandBurstsAt = -1f;
            if (branded == null) return;
            if (!branded.Targetable) { branded = null; return; }
            var at = branded.transform.position;
            int caught = 0;
            foreach (var victim in CombatQuery.Circle(at, BrandRadius, Team.Players))
            {
                bool bearer = victim == branded.Health;
                victim.ServerDamage(Hit(bearer ? BrandBearerHit : BrandCaughtHit), at + Vector3.up, NetworkObjectId);
                if (!bearer) caught++;
            }
            BrandsBurst++;
            LastBrandCaught = caught;
            BrandBurstRpc(at, BrandRadius);
            AddHolyFire(at);
            branded = null;
        }

        private void AddHolyFire(Vector3 at)
        {
            if (fires.Count == 0) nextFireTick = Mathf.Max(nextFireTick, Time.time + HolyFireTick);
            fires.Add(new HolyFire { At = at, Until = Time.time + HolyFireSeconds });
            HolyFires++;
            HolyFireRpc(at, HolyFireRadius, HolyFireSeconds);
        }

        private void TickHolyFire()
        {
            if (fires.Count == 0 || Time.time < nextFireTick) return;
            nextFireTick = Time.time + HolyFireTick;
            fires.RemoveAll(f => Time.time >= f.Until);
            foreach (var p in Standing())
            {
                var at = p.transform.position;
                foreach (var f in fires)
                {
                    var d = at - f.At;
                    if (Mathf.Abs(d.y) > 2f) continue;
                    d.y = 0f;
                    if (d.magnitude > HolyFireRadius + p.Health.BodyRadius) continue;
                    p.Health.ServerDamage(Hit(HolyFireHit), f.At + Vector3.up, NetworkObjectId);
                    break;
                }
            }
        }

        public bool ServerDebugBrand()
        {
            if (!IsServer || IsDead) return false;
            brandBurstsAt = -1f;
            return Brand();
        }

        public int ServerDebugLattice() => IsServer && !IsDead ? CastJudgement() : 0;

        public bool ServerDebugPeal() => IsServer && !IsDead && tollsLeft == 0 && BeginPeal();

        public bool ServerDebugProcession() => IsServer && !IsDead && Procession();

        public bool ServerDebugDescent() => IsServer && !IsDead && HolyDescent();

        public bool ServerDebugRose()
        {
            if (!IsServer || IsDead) return false;
            BeginRose(RoseEvery * 3f);
            return true;
        }

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            if (form == 0 || rig.Torso == null || rig.Torso.Find("LightWing") != null) return;
            var added = new List<Renderer>();
            foreach (float s in new[] { -1f, 1f })
            {
                var wing = MeshKit.Pivot(rig.Torso, "LightWing", new Vector3(s * 0.16f, 0.5f, -0.24f), new Vector3(-12f, s * 28f, 0f));
                added.Add(GlowPart(MeshKit.Part(wing, "Pane", MeshKit.Box(new Vector3(1f, 1.3f, 0.012f)), Mat.Glow, new Vector3(s * 0.55f, 0.2f, 0f), new Vector3(0f, 0f, s * -16f)), Gold * 0.7f));
                for (int i = 0; i < 4; i++)
                    added.Add(GlowPart(MeshKit.Part(wing, "Feather", MeshKit.Box(new Vector3(0.07f, 1.25f - i * 0.2f, 0.02f)), Mat.Glow,
                        new Vector3(s * (0.2f + i * 0.26f), 0.1f - i * 0.12f, -0.012f), new Vector3(0f, 0f, s * (-8f - i * 14f))), Gold * 1.6f));
            }
            Transform orb = null;
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                if (t.name == "Orb") { orb = t; break; }
            if (orb != null)
            {
                orb.localScale = Vector3.one * 1.5f;
                if (orb.TryGetComponent<Renderer>(out var orbRenderer)) ArtLibrary.SetGlow(orbRenderer, Gold * 1.6f);
                for (int i = 0; i < 3; i++)
                    added.Add(GlowPart(MeshKit.Part(orb.parent, "CrozierFlame", MeshKit.Cylinder(0.05f - i * 0.012f, 0f, 0.32f + i * 0.08f, 6), Mat.Glow,
                        orb.localPosition + Vector3.up * (0.2f + i * 0.04f), new Vector3(0f, i * 40f, (i - 1) * 12f)), Gold * 1.6f));
            }
            foreach (var r in added) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rig.GlowColor = Gold * 1.6f;
            rig.RefreshGlow();
        }

        private static Renderer GlowPart(GameObject part, Color glow)
        {
            var r = part.GetComponent<Renderer>();
            ArtLibrary.SetGlow(r, glow);
            return r;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LatticeTollRpc(Vector3 at) => Sfx.Play(Sound.Toll, at + Vector3.up * 3f, 0.8f, 1.25f);

        [Rpc(SendTo.ClientsAndHost)]
        private void PealTellRpc(Vector3 at)
        {
            Sfx.Play(Sound.Toll, at + Vector3.up * 3f, 0.9f, 0.7f);
            Vfx.Embers(at + Vector3.up * 2.5f, 8, Gold, 2f, 0.06f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void TollRpc(Vector3 at)
        {
            Sfx.Play(Sound.Toll, at + Vector3.up * 2f, 1f, 0.85f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, PealRadius, Gold, 0.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ProcessionRpc(Vector3 at, Vector3 dir)
        {
            Sfx.Play(Sound.Toll, at + Vector3.up * 3f, 1f, 1.1f);
            Vfx.Embers(at + Vector3.up * 2f + dir, 12, Gold, 3f, 0.06f, 0.7f);
            Gather(ProcessionCast, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RowWarnRpc(Vector3 at, Vector3 right, float lo, float hi, float gap, float seconds)
        {
            RowSpots(at, right, lo, hi, gap, spots);
            foreach (var s in spots) Telegraph.Show(s, PillarRadius, seconds, null, HolyTint);
            var lane = at + right * gap;
            Telegraph.ShowSafe(lane, RowGap / 2f - 0.2f, seconds, null);
            Sfx.Play(Sound.Toll, lane + Vector3.up, 0.35f, 1.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RowFallsRpc(Vector3 at, Vector3 right, float lo, float hi, float gap)
        {
            RowSpots(at, right, lo, hi, gap, spots);
            foreach (var s in spots)
            {
                var floor = Vfx.Floor(s);
                Vfx.Fireball(floor + Vector3.up * 0.6f, 1.1f, Gold);
                Vfx.Fireball(floor + Vector3.up * 1.6f, 0.8f, Gold);
                Vfx.Embers(floor, 4, Gold, 4f, 0.06f, 0.6f);
            }
            Vfx.Flash(at + Vector3.up * 2f, Gold, 5f, 10f, 0.4f);
            Sfx.Play(Sound.Fire, at + Vector3.up, 0.8f, 1.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HymnRpc(Vector3 at)
        {
            Sfx.Play(Sound.Toll, at + Vector3.up * 3f, 1f, 0.6f);
            Vfx.Flash(at + Vector3.up * 3f, Gold, 8f, 16f, 0.8f);
            Vfx.Embers(at + Vector3.up * 2f, 24, Gold, 4f, 0.07f, 1.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RoseWaveRpc(Vector3 centre, float yaw, float radius, float seconds)
        {
            for (int k = 0; k < 4; k++)
                Telegraph.ShowCone(centre, Quaternion.Euler(0f, yaw + k * 90f, 0f) * Vector3.forward, RoseWedge, radius, seconds, null, HolyTint);
            Sfx.Play(Sound.Toll, centre + Vector3.up * 3f, 0.6f, 1.2f);
            Gather(seconds, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RoseFallsRpc(Vector3 centre, float yaw, float radius)
        {
            for (int k = 0; k < 4; k++)
            {
                var dir = Quaternion.Euler(0f, yaw + k * 90f, 0f) * Vector3.forward;
                for (int j = 1; j <= 3; j++) Vfx.Fireball(Vfx.Floor(centre + dir * radius * j / 4f) + Vector3.up * 0.8f, 1.2f, Gold);
            }
            Vfx.Flash(centre + Vector3.up * 3f, Gold, 6f, radius, 0.5f);
            Sfx.Play(Sound.Fire, centre + Vector3.up, 1f, 0.9f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DescentRpc(Vector3 at)
        {
            Sfx.Play(Sound.Toll, at + Vector3.up * 3f, 1f, 0.8f);
            Vfx.Embers(at + Vector3.up * 1.5f, 16, Gold, 5f, 0.07f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BrandRpc(ulong playerObject, float radius, float seconds)
        {
            if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(playerObject, out var obj)) return;
            FollowRing.Attach(obj.transform, radius, seconds, Telegraph.Accessible(new Color(Telegraph.Harm.r, Telegraph.Harm.g, Telegraph.Harm.b)) * 1.4f);
            Sfx.Play(Sound.Toll, obj.transform.position + Vector3.up * 2f, 0.7f, 1.3f);
            var label = obj.transform.position + Vector3.up * 2.4f;
            if (obj.IsOwner) UI.GameHud.ShowCombo(label, UI.GameHud.FirstTime("excommunicated") ? "BRANDED: MOVE AWAY FROM ALLIES" : "BRANDED", Gold);
            else UI.GameHud.ShowCombo(label, UI.GameHud.FirstTime("branded") ? "BRANDED: STAND CLEAR" : "BRANDED", Gold);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BrandBurstRpc(Vector3 at, float radius)
        {
            Vfx.Ring(at + Vector3.up * 0.05f, radius, Gold, 0.5f);
            Vfx.Flash(at + Vector3.up * 1.5f, Gold, 7f, radius + 4f, 0.5f);
            Sfx.Play(Sound.Fire, at + Vector3.up, 0.8f, 1.2f);
            for (int i = 0; i < 6; i++) Vfx.Fireball(at + Vector3.up * (0.5f + i * 0.7f), 1.4f - i * 0.12f, Gold);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HolyFireRpc(Vector3 at, float radius, float seconds) => StartCoroutine(HolyFireVisual(at, radius, seconds));

        private IEnumerator HolyFireVisual(Vector3 at, float radius, float seconds)
        {
            at = Vfx.Floor(at) + Vector3.up * 0.04f;
            var root = new GameObject("HolyFire").transform;
            root.position = at;
            var fill = MeshKit.Part(root, "Fill", MeshKit.Cylinder(1f, 1f, 0.01f, 24), Mat.Telegraph, Vector3.zero, Vector3.zero, new Vector3(radius, 1f, radius)).GetComponent<Renderer>();
            ArtLibrary.Tint(fill, HolyFill);
            fill.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(root.gameObject, seconds);
            Sfx.Play(Sound.Fire, at, 0.8f, 1.1f);
            float end = Time.time + seconds;
            while (Time.time < end && root != null)
            {
                Vfx.Fireball(at + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(0f, radius) + Vector3.up * 0.3f, 0.35f, Gold);
                yield return new WaitForSeconds(0.15f);
            }
        }
    }
}
