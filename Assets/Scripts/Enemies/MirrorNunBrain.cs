using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public class MirrorNunBrain : LairBrain
    {
        public override string DisplayName => "Mother Veyle";
        public override string Epithet => "The Mirror-Nun";
        public override string LastWords => "Look... at me... no, at ME...";
        public override string Hint => "The true nun casts a shadow.";
        protected override float VisualScale => 1.4f;
        protected override float[] PhaseGates => IsEcho ? System.Array.Empty<float>() : NunGates;
        private static readonly BossTactics MirrorNunTactics = new BossTactics { Move = MoveStyle.Blink, MoveEvery = 12f, Role = RoleKind.TetherFar, RoleName = "REFLECTION", RoleEvery = 24f, RoleHit = 0.8f, RoleAilment = Deepbound.Player.Ailment.Confused, AilmentSeconds = 3f, Tint = new Color(0.8f, 0.9f, 1f) };
        protected override BossTactics Tactics => IsEcho ? default : MirrorNunTactics;
        protected override bool Hunts => false;
        protected override bool Dooms => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override bool LanceFans => false;
        protected override bool AutoDash => false;
        protected override ProjectileKind? QuickKind => null;

        public static readonly Color Holy = new Color(1f, 0.92f, 0.7f), Glass = new Color(0.8f, 0.75f, 1f);
        private static readonly float[] NunGates = { 0.5f, 0.25f };
        private const string MirrorName = "HandMirror";

        public const byte ShatteredForm = 1;
        public const int GlassCopies = 3, PaneCopies = 4, PairsPerPenance = 2;
        public const float RingRadius = 5f, ConfessionSeconds = 7f, ConfessionTaken = 1.4f, ConfessionReach = 2.5f, ScaldHit = 0.35f, ScaldEvery = 0.5f;
        public const float GlassSeconds = 14f, GlintEvery = 2f, WarpVanish = 0.5f, CopySpread = 0.6f;
        public const float BeamFirst = 3f, BeamEvery = 7f, BeamWind = 0.9f, BeamHoldAt = 0.7f, BeamHold = 0.3f, BeamLength = 16f, BeamWidth = 1.4f, BeamHit = 1.1f;
        public const float PenanceSeconds = 6.4f, PrayRise = 1.6f, PrayHoldAt = 0.2f, PairGap = 3.2f, PairGapLate = 2.8f;
        public const float CorridorWidth = 3.2f, WallSpeed = 7f, WallHit = 0.4f, WallWarn = 0.8f, CrossingInset = 2f, CrossingAway = 2.5f;
        public const float BacklashRadius = 3.2f, BacklashTell = 0.45f, ShatterSeconds = 2.4f, MirrorBreakAt = 0.55f;
        public const float ShardRadius = 2.4f, ShardOrbit = 70f, ShardHit = 0.3f;
        public const float BoltEvery = 4.2f, BoltSpread = 12f, BoltSpeed = 11f, BoltHit = 0.45f;

        public enum Stage : byte { Glass, Penance, Confession }

        private struct BeamLane
        {
            public MirrorNunBrain Caster;
            public Vector3 From, Dir;
        }

        private Stage stage;
        private bool settled, cracking, pairNorthSouth, held;
        private float stageEnds, nextBeam, nextGlint, nextPair, nextScald, nextBolt;
        private int copies = GlassCopies, pairsLeft, warpToken, beamToken;
        private Vector3 crossing, ringAt;
        private PlayerLife confessor;
        private Pattern shardOrbit;

        public Stage CurrentStage => stage;
        public bool StageSettled => settled;
        public Vector3 Crossing => crossing;
        public int Shattered { get; private set; }
        public int LoopsDone { get; private set; }
        public int BacklashTells { get; private set; }
        public int BeamsFired { get; private set; }
        public int EchoBeams { get; private set; }
        public int Penances { get; private set; }
        public int CorridorPairs { get; private set; }
        public int Confessions { get; private set; }
        public int ShardOrbits { get; private set; }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer) health.IncomingModifiers.Add(ConfessionModifier);
        }

        private float ConfessionModifier(float dmg, Vector3 from) =>
            dmg < KillDamage && stage == Stage.Confession && confessor != null && Vector3.Distance(from, confessor.transform.position) < ConfessionReach ? dmg * ConfessionTaken : dmg;

        protected override void OnEngaged()
        {
            PhaseName.Value = "Glass";
            NextLoop();
        }

        protected override void OnPhaseGate(int index)
        {
            if (index == 0)
            {
                copies = PaneCopies;
                Transition("Five Panes", "See how many of me there are? All of them are sorry.", 1.4f, null, RigAction.Roar);
                return;
            }
            warpToken++;
            settled = false;
            confessor = null;
            stage = Stage.Penance;
            ClearCopies();
            StartCoroutine(BreakMirror(MirrorBreakAt * ShatterSeconds));
            ChangeForm("Shattered Glass", "Look upon what you broke.", ShatteredForm, ShatterSeconds, () =>
            {
                BeginShards();
                BeginPenance();
            });
        }

        protected override void OnBroken()
        {
            base.OnBroken();
            beamToken++;
        }

        private IEnumerator BreakMirror(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (IsSpawned && !IsDead) MirrorBreakRpc();
        }

        private void NextLoop()
        {
            if (Form.Value == ShatteredForm) BeginPenance();
            else BeginGlass();
        }

        private void EnterStage(Stage next)
        {
            stage = next;
            settled = false;
            beamToken++;
        }

        private void ClearCopies()
        {
            foreach (var e in echoes.ToArray()) if (e != null) e.Shatter(false);
        }

        private void GlassWarp(Vector3 to, System.Action arrive)
        {
            AbortCombo();
            int token = ++warpToken;
            castUntil = Mathf.Max(castUntil, Time.time + WarpVanish);
            busyUntil = Mathf.Max(busyUntil, castUntil);
            PlayActionRpc(RigAction.Vanish, WarpVanish);
            WarpTellRpc(transform.position + Vector3.up, to, WarpVanish);
            StartCoroutine(WarpAfter(token, to, arrive));
        }

        private IEnumerator WarpAfter(int token, Vector3 to, System.Action arrive)
        {
            yield return new WaitForSeconds(WarpVanish);
            if (token != warpToken || IsDead || !IsSpawned) yield break;
            Warp(to);
            PlayActionRpc(RigAction.HopBack, 0.45f);
            settled = true;
            arrive();
        }

        private void BeginGlass()
        {
            EnterStage(Stage.Glass);
            var spots = new List<Vector3>();
            for (int i = 0; i <= copies; i++)
                spots.Add(RoomCenter + Quaternion.Euler(0f, i * 360f / (copies + 1) + Random.Range(-15f, 15f), 0f) * Vector3.forward * RoomRadius * CopySpread);
            for (int i = spots.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (spots[i], spots[j]) = (spots[j], spots[i]); }
            GlassWarp(spots[0], () =>
            {
                for (int i = 1; i < spots.Count; i++) SpawnEcho(2, spots[i]);
                stageEnds = Time.time + GlassSeconds;
                nextBeam = Time.time + BeamFirst;
                nextGlint = Time.time + GlintEvery;
            });
        }

        private void BeginPenance()
        {
            ClearCopies();
            EnterStage(Stage.Penance);
            Penances++;
            var centre = NavMesh.SamplePosition(RoomCenter, out var h, 3f, NavMesh.AllAreas) ? h.position : RoomCenter;
            GlassWarp(centre, () =>
            {
                stageEnds = Time.time + PenanceSeconds;
                castUntil = stageEnds;
                busyUntil = stageEnds;
                PrayFor(PenanceSeconds);
                Taunt("Kneel, children.");
                crossing = PickCrossing();
                pairNorthSouth = true;
                pairsLeft = PairsPerPenance;
                nextPair = Time.time;
            });
        }

        private void PrayFor(float seconds) => PlayHeldRpc(RigAction.Pray, PrayRise, PrayHoldAt, Mathf.Max(0f, seconds - PrayRise));

        private void ResumePrayer()
        {
            if (stage == Stage.Penance && settled) PrayFor(stageEnds - Time.time);
        }

        private Vector3 PickCrossing()
        {
            float hx = Mathf.Max(CrossingAway, RoomSize.x / 2f - CrossingInset), hz = Mathf.Max(CrossingAway, RoomSize.y / 2f - CrossingInset);
            float x = Random.Range(CrossingAway, hx) * (Random.value < 0.5f ? -1f : 1f);
            float z = Random.Range(CrossingAway, hz) * (Random.value < 0.5f ? -1f : 1f);
            return new Vector3(RoomCenter.x + x, transform.position.y, RoomCenter.z + z);
        }

        private void FirePair()
        {
            var axis = pairNorthSouth ? Vector3.forward : Vector3.right;
            float length = pairNorthSouth ? RoomSize.y : RoomSize.x, width = pairNorthSouth ? RoomSize.x : RoomSize.y;
            float half = length / 2f - WallInset, warn = Tell(WallWarn), dmg = Hit(WallHit);
            var mid = new Vector3(RoomCenter.x, transform.position.y, RoomCenter.z);
            for (int side = -1; side <= 1; side += 2)
            {
                var from = mid + axis * (side * half);
                var dir = -axis * side;
                float gapAt = Vector3.Dot(crossing - from, Vector3.Cross(Vector3.up, dir));
                FireWall(from, dir, width, gapAt, CorridorWidth, WallSpeed, dmg, ProjectileKind.Smite, half * 2f, warn);
            }
            HushPatterns(Time.time, Time.time + warn);
            PenanceTollRpc(transform.position);
            CorridorPairs++;
            pairNorthSouth = !pairNorthSouth;
            pairsLeft--;
            nextPair = Time.time + (copies == PaneCopies ? PairGapLate : PairGap);
        }

        private void BeginConfession()
        {
            confessor = NearestStanding(transform.position);
            if (confessor == null) { NextLoop(); return; }
            EnterStage(Stage.Confession);
            Confessions++;
            ringAt = confessor.transform.position;
            stageEnds = Time.time + ConfessionSeconds;
            SafeCircleRpc(ringAt, RingRadius, ConfessionSeconds);
            ConfessRpc(ringAt);
            Taunt(StandingParty > 1 ? "You. Confess. The others may watch." : "Confess, child.");
            var to = ringAt + Flat(transform.position - ringAt) * 2f;
            if (NavMesh.SamplePosition(to, out var h, 2f, NavMesh.AllAreas)) to = h.position;
            GlassWarp(to, () =>
            {
                if (confessor == null) return;
                target = confessor.Health;
                transform.rotation = Quaternion.LookRotation(Flat(confessor.transform.position - transform.position));
                PlayActionRpc(RigAction.Point, 0.8f);
                busyUntil = Mathf.Max(busyUntil, Time.time + 0.6f);
            });
        }

        private void BeginShards()
        {
            if (shardOrbit != null) StopPattern(shardOrbit);
            ShardOrbits++;
            shardOrbit = StartPattern(new Pattern
            {
                Origin = Orbit(ShardRadius, ShardOrbit), Arms = 4, Interval = 0.5f, Spin = 20f, Speed = 9f, AimedEvery = 2f,
                Damage = Hit(ShardHit), Kind = ProjectileKind.Glint, Persistent = true, Duration = float.PositiveInfinity,
                Alive = () => !IsDead,
            });
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        protected override void Update()
        {
            if (IsServer && IsSpawned && !IsDead)
            {
                if (IsEcho && (Master == null || !Master.IsSpawned)) { Shatter(false); return; }
                if (!IsEcho && Engaged.Value) TickStage();
            }
            base.Update();
        }

        private void TickStage()
        {
            if (CurrentStance == Stance.Transition || Broken.Value)
            {
                float dt = Time.deltaTime;
                stageEnds += dt;
                nextBeam += dt;
                nextPair += dt;
                nextGlint += dt;
                held = true;
                return;
            }
            if (held)
            {
                held = false;
                ResumePrayer();
            }
            if (!settled) return;
            switch (stage)
            {
                case Stage.Glass:
                    if (Time.time >= nextGlint) { nextGlint = Time.time + GlintEvery; GlintRpc(); }
                    if (Time.time >= stageEnds || echoes.Count == 0) BeginPenance();
                    break;
                case Stage.Penance:
                    castUntil = Mathf.Max(castUntil, stageEnds);
                    busyUntil = Mathf.Max(busyUntil, castUntil);
                    if (pairsLeft > 0 && Time.time >= nextPair) FirePair();
                    if (Time.time >= stageEnds) BeginConfession();
                    break;
                case Stage.Confession:
                    TickConfession();
                    break;
            }
        }

        private void TickConfession()
        {
            if (confessor != null && confessor.Targetable && Time.time >= nextScald)
            {
                var off = confessor.transform.position - ringAt;
                off.y = 0f;
                if (off.magnitude > RingRadius)
                {
                    nextScald = Time.time + ScaldEvery;
                    confessor.Health.ServerDamage(Hit(ScaldHit), ringAt, NetworkObjectId);
                }
            }
            if (Time.time < stageEnds && confessor != null && confessor.Targetable) return;
            confessor = null;
            LoopsDone++;
            NextLoop();
        }

        protected override Health PickTarget() =>
            !IsEcho && stage == Stage.Confession && confessor != null && confessor.Targetable ? confessor.Health : base.PickTarget();

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (target == null || cracking) return false;
            if (IsEcho) return CopyBolts();
            if (stage == Stage.Glass && settled && Time.time >= nextBeam) return ReflectionBeam();
            return base.ChooseSpecialAttack(distanceToTarget);
        }

        private bool CopyBolts()
        {
            if (Time.time < nextBolt) return false;
            nextBolt = Time.time + BoltEvery / Cadence;
            var origin = transform.position + Vector3.up * 1.8f;
            var dir = AimDir(origin, BoltSpeed);
            PlayActionRpc(RigAction.Cast, 0.5f);
            for (int i = -1; i <= 1; i++)
            {
                var d = Quaternion.AngleAxis(i * BoltSpread, Vector3.up) * dir;
                Arrows.ServerFire(origin, d, Hit(BoltHit), Team.Players, NetworkObjectId, BoltSpeed, null, false, 24f);
                BoltFxRpc(origin, d);
            }
            CastFxRpc(origin);
            return true;
        }

        private bool ReflectionBeam()
        {
            if (target == null) return false;
            nextBeam = Time.time + BeamEvery;
            BeamsFired++;
            var aim = Flat(target.transform.position - transform.position);
            float wind = Mathf.Max(MinWindup, Tell(BeamWind) * Pace), total = wind + BeamHold;
            var cast = new List<BeamLane> { new BeamLane { Caster = this, From = transform.position, Dir = aim } };
            var mine = transform.position - RoomCenter;
            mine.y = 0f;
            foreach (var e in echoes)
            {
                if (!(e is MirrorNunBrain copy) || !copy.IsSpawned || copy.cracking || copy.attacking) continue;
                var theirs = copy.transform.position - RoomCenter;
                theirs.y = 0f;
                float turn = mine.sqrMagnitude > 0.01f && theirs.sqrMagnitude > 0.01f ? Vector3.SignedAngle(mine, theirs, Vector3.up) : 180f;
                cast.Add(new BeamLane { Caster = copy, From = copy.transform.position, Dir = Quaternion.Euler(0f, turn, 0f) * aim });
                EchoBeams++;
            }
            foreach (var lane in cast)
            {
                float grace = OffscreenGrace(lane.From + Vector3.up, target);
                if (grace <= 0f) continue;
                wind += grace;
                total += grace;
                break;
            }
            foreach (var lane in cast) lane.Caster.BeamWindup(lane.From, lane.Dir, wind, total);
            StartCoroutine(BeamRelease(++beamToken, cast, total));
            return true;
        }

        private void BeamWindup(Vector3 from, Vector3 dir, float wind, float total)
        {
            transform.rotation = Quaternion.LookRotation(dir);
            castUntil = Mathf.Max(castUntil, Time.time + total + 0.15f);
            busyUntil = Mathf.Max(busyUntil, castUntil);
            PlayHeldRpc(RigAction.Point, wind, BeamHoldAt, BeamHold);
            LineTelegraphRpc(from, dir, BeamLength, BeamWidth, total);
            BeamChargeRpc(total);
        }

        private IEnumerator BeamRelease(int token, List<BeamLane> cast, float total)
        {
            float until = Time.time + total;
            while (Time.time < until)
            {
                yield return null;
                if (token == beamToken && !IsDead && IsSpawned) continue;
                foreach (var lane in cast) if (lane.Caster != null && lane.Caster.IsSpawned) lane.Caster.CancelTelegraphRpc();
                yield break;
            }
            var struck = new HashSet<PlayerLife>();
            var lift = Vector3.up * 0.9f;
            foreach (var lane in cast)
            {
                if (lane.Caster == null || !lane.Caster.IsSpawned || lane.Caster.cracking) continue;
                LaneHit(lane.From + lift, lane.From + lift + lane.Dir * BeamLength, BeamWidth * 0.5f, Hit(BeamHit), struck);
                lane.Caster.PlayActionRpc(RigAction.Point, 0.35f);
                lane.Caster.BeamFxRpc(lane.From + Vector3.up * 1.6f, lane.Dir);
            }
        }

        protected override void BuildKit(byte form)
        {
            var beam = Lane(RigAction.Point, RigAction.Point, BeamWind, BeamLength, BeamWidth, BeamHit, 0f, BeamHold);
            beam.Track = true;
            beam.OnRelease = (origin, dir) =>
            {
                BeamsFired++;
                BeamFxRpc(origin + Vector3.up * 1.6f, dir);
            };
            var backhand = Cut(RigAction.Backhand, RigAction.Backhand, 0.45f, 140f, 3.2f, 0.9f);
            backhand.Track = true;
            backhand.Far = new[] { beam };
            backhand.FarAt = 4f;
            var flash = Lane(RigAction.Point, RigAction.Point, 0.6f, 8f, 1.2f, 1.1f, 0f, 0.3f);
            flash.Track = true;
            flash.OnRelease = (origin, dir) => MirrorFlashRpc(origin + dir * 0.8f + Vector3.up * 1.6f);
            Kit.Add(new ComboString
            {
                Steps = new[] { Cut(RigAction.Windup, RigAction.Swing, 0.6f, 140f, 3.2f, 1f), backhand, flash },
                Weight = 1f, MaxRange = 6f, Punish = 1.2f,
            });
        }

        protected override void EchoHit(float dmg, Vector3 from)
        {
            if (cracking) return;
            cracking = true;
            var master = Master as MirrorNunBrain;
            if (master != null)
            {
                master.Shattered++;
                master.BacklashTells++;
            }
            float tell = master != null ? master.Tell(BacklashTell) : Tell(BacklashTell);
            AbortCombo();
            castUntil = Time.time + tell + 0.1f;
            busyUntil = castUntil;
            PlayActionRpc(RigAction.Stagger, BacklashTell);
            CancelTelegraphRpc();
            CircleTelegraphRpc(transform.position, BacklashRadius, tell, true);
            CrackRpc(transform.position + Vector3.up * 1.2f);
            StartCoroutine(Backlash(tell));
        }

        private IEnumerator Backlash(float tell)
        {
            yield return new WaitForSeconds(tell);
            if (IsSpawned) Shatter(true);
        }

        public bool ServerDebugBeam()
        {
            if (!IsServer || IsEcho || IsDead) return false;
            if (target == null) target = PickTarget();
            return ReflectionBeam();
        }

        public bool ServerDebugPenance()
        {
            if (!IsServer || IsEcho || IsDead) return false;
            BeginPenance();
            return true;
        }

        public bool ServerDebugConfession()
        {
            if (!IsServer || IsEcho || IsDead) return false;
            BeginConfession();
            return stage == Stage.Confession;
        }

        public bool ServerDebugShards()
        {
            if (!IsServer || IsEcho || IsDead) return false;
            BeginShards();
            return true;
        }

        private Vector3 MirrorPoint()
        {
            var mirror = Rig != null && Rig.ArmL != null ? Rig.ArmL.Find(MirrorName) : null;
            return mirror != null && mirror.gameObject.activeInHierarchy ? mirror.position : transform.position + Vector3.up * 1.6f;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CastFxRpc(Vector3 at) => Sfx.Play(Sound.Whisper, at, 0.7f, 1.4f);

        [Rpc(SendTo.ClientsAndHost)]
        private void BoltFxRpc(Vector3 origin, Vector3 dir) => Arrows.SpawnVisual(origin, dir, ProjectileKind.Smite, BoltSpeed, 24f);

        [Rpc(SendTo.ClientsAndHost)]
        private void WarpTellRpc(Vector3 from, Vector3 to, float seconds)
        {
            Sfx.Play(Sound.Shatter, from, 0.6f, 1.6f);
            Vfx.Embers(from, 12, Glass, 3f, 0.05f, 0.5f);
            Vfx.Flash(to + Vector3.up * 1.5f, Holy, 3f, 6f, seconds);
            Vfx.Embers(to + Vector3.up, 6, Holy, 1.5f, 0.05f, seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GlintRpc()
        {
            var at = MirrorPoint();
            Vfx.Flash(at, Holy, 2.5f, 4f, 0.25f);
            Vfx.Embers(at, 4, Holy, 1.2f, 0.04f, 0.35f);
            Sfx.Play(Sound.Shatter, at, 0.25f, 2.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BeamChargeRpc(float seconds)
        {
            var at = MirrorPoint();
            Vfx.Flash(at, Holy, 3f, 6f, seconds);
            Vfx.Embers(at, 8, Glass, 1.5f, 0.05f, seconds);
            Sfx.Play(Sound.Toll, at, 0.5f, 1.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BeamFxRpc(Vector3 from, Vector3 dir)
        {
            AbilityFx.Streak(from, from + dir * BeamLength, Holy, BeamWidth, 0.5f);
            Vfx.Flash(from, Holy, 4f, 8f, 0.2f);
            Sfx.Play(Sound.Shatter, from, 0.6f, 1.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MirrorFlashRpc(Vector3 at)
        {
            Vfx.Flash(at, Holy, 4f, 8f, 0.2f);
            Vfx.Embers(at, 10, Glass, 3f, 0.05f, 0.4f);
            Sfx.Play(Sound.Shatter, at, 0.5f, 2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PenanceTollRpc(Vector3 at)
        {
            Sfx.Play(Sound.Toll, at + Vector3.up * 2f, 0.9f, 0.8f);
            Vfx.Flash(at + Vector3.up * 2f, Holy, 4f, 10f, 0.4f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, 2.5f, Holy, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ConfessRpc(Vector3 at)
        {
            Sfx.Play(Sound.Toll, at + Vector3.up * 2f, 0.7f, 1.5f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, RingRadius, Holy, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrackRpc(Vector3 at)
        {
            Sfx.Play(Sound.Shatter, at, 0.9f, 0.6f);
            Vfx.Embers(at, 8, Glass, 2f, 0.05f, 0.45f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MirrorBreakRpc()
        {
            var at = MirrorPoint();
            Sfx.Play(Sound.Shatter, at, 1f, 0.7f);
            Vfx.Flash(at, Glass, 5f, 10f, 0.4f);
            Vfx.Embers(at, 24, Glass, 5f, 0.07f, 0.9f);
        }

        protected override void OnRoleChanged()
        {
            if (Role.Value != 2) return;
            if (IsServer) Kit.Clear();
            if (Rig == null) return;
            foreach (var r in Rig.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        protected override void DressRig(HumanoidRig rig)
        {
            if (rig.Head == null || rig.Torso == null) return;

            foreach (var part in new[] { rig.Head.Find("Hood"), rig.Head.Find("Nimbus"), rig.Torso.Find("ChoirCollar"), rig.ArmL != null ? rig.ArmL.Find("Censer") : null })
                if (part != null) DestroyImmediate(part.gameObject);
            var linen = new Color(0.9f, 0.88f, 0.84f);
            var habit = new Color(0.08f, 0.07f, 0.09f);
            TintPart(MeshKit.Part(rig.Head, "Wimple", MeshKit.Box(new Vector3(0.34f, 0.12f, 0.3f)), Mat.Cloth, new Vector3(0f, -0.12f, 0f)), linen);
            TintPart(MeshKit.Part(rig.Head, "Coif", MeshKit.Cylinder(0.17f, 0.07f, 0.34f, 10), Mat.Cloth, new Vector3(0f, 0.12f, -0.03f)), habit);
            TintPart(MeshKit.Part(rig.Head, "Veil", MeshKit.Box(new Vector3(0.42f, 0.95f, 0.03f)), Mat.Cloth, new Vector3(0f, -0.3f, -0.17f), new Vector3(8f, 0f, 0f)), habit);
            var halo = MeshKit.Pivot(rig.Head, "Shards", new Vector3(0f, 0.47f, -0.05f));
            halo.gameObject.AddComponent<Spin>().DegreesPerSecond = 30f;
            for (int i = 0; i < 8; i++)
            {
                var c = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 0.36f;
                GlowPart(MeshKit.Part(halo, "Shard", MeshKit.Box(new Vector3(0.07f, 0.16f, 0.01f)), Mat.Glow, c, new Vector3(0f, i * 45f, 15f)), Glass * 0.8f);
            }

            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith("Robe") || r.name.StartsWith("Mantle")) ArtLibrary.Tint(r, habit);
            TintPart(MeshKit.Part(rig.Torso, "Collar", MeshKit.Cylinder(0.25f, 0.17f, 0.08f, 12), Mat.Cloth, new Vector3(0f, 0.56f, 0f)), linen);
            TintPart(MeshKit.Part(rig.Torso, "Scapular", MeshKit.Box(new Vector3(0.18f, 1.1f, 0.02f)), Mat.Cloth, new Vector3(0f, 0.0f, 0.2f), new Vector3(-3f, 0f, 0f)), new Color(0.12f, 0.1f, 0.13f));
            if (rig.Hips != null)
                TintPart(MeshKit.Part(rig.Hips, "Habit", MeshKit.Lathe("nunHabit", new[] { new Vector2(0.5f, -0.98f), new Vector2(0.37f, -0.55f), new Vector2(0.27f, -0.1f), new Vector2(0.23f, 0.06f) }, 12), Mat.Cloth, Vector3.zero), habit);
            if (rig.ArmL == null) return;
            var mirror = ModelKit.Place("ornate_mirror_01", rig.ArmL, new Vector3(0f, -1f, 0.14f), 0f, 0.95f, false);
            if (mirror != null) mirror.name = MirrorName;
        }

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            if (rig.Head == null) return;
            bool broken = form == ShatteredForm;
            var mirror = rig.ArmL != null ? rig.ArmL.Find(MirrorName) : null;
            if (mirror != null) mirror.gameObject.SetActive(!broken);
            var halo = rig.Head.Find("Shards");
            if (halo != null) halo.localScale = Vector3.one * (broken ? 1.6f : 1f);
            if (!broken || rig.Head.Find("FaceCrack") != null) return;
            var crack = MeshKit.Pivot(rig.Head, "FaceCrack", new Vector3(0.03f, 0.03f, 0.14f));
            for (int i = 0; i < 4; i++)
                GlowPart(MeshKit.Part(crack, "Crack", MeshKit.Box(new Vector3(0.012f, 0.07f + 0.03f * (i % 2), 0.006f)), Mat.Glow, new Vector3(i * 0.018f - 0.03f, -i * 0.035f, 0f), new Vector3(0f, 0f, i * 35f - 50f)), Glass * 1.6f);
            rig.GlowColor = Glass * 1.6f;
            rig.RefreshGlow();
        }
    }
}
