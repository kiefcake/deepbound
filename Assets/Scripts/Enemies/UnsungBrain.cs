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
    public partial class UnsungBrain : BossBrain
    {
        public override string DisplayName => "The Unsung";
        public override string Epithet => "That Which the Hymn Was For";
        protected override byte EntranceStyle => 5;
        public override string LastWords => "So this... is what a song is for.";
        public override Progression.Deeds.Deed Deed => Progression.Deeds.Deed.Unsung;
        public override string Hint => "Every dirge leaves a gap.";

        protected override float[] PhaseGates => UnsungGates;
        protected override DashStyle Dash => DashStyle.Blink;
        protected override bool Hunts => false;
        protected override bool LanceFans => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override bool AutoDash => false;
        protected override ProjectileKind? QuickKind => null;
        protected override float FuryAfter => 450f;
        protected override bool WeakPointStartsOpen => Form.Value < 2;

        private static readonly float[] UnsungGates = { 0.8f, 0.6f, 0.4f, 0.2f };
        private static readonly float[] SilenceJumps = { 35f, 35f, -35f, -35f };
        private static readonly BossTactics UnsungTactics = new BossTactics { Move = MoveStyle.Blink, MoveEvery = 14f, Tint = new Color(0.6f, 0.3f, 1f) };
        protected override BossTactics Tactics => UnsungTactics;
        private static readonly Color Violet = new Color(0.6f, 0.3f, 1f), Gold = new Color(1f, 0.85f, 0.45f), BoneTint = new Color(0.62f, 0.6f, 0.66f);
        private static readonly string[] EchoNames = { "THE GRAVEWARDEN", "THE TIDE LICH", "THE HOLLOW KING", "THE PALE CARDINAL" };
        private static readonly Color[] EchoColors = { new Color(0.85f, 0.8f, 0.7f), new Color(0.45f, 0.8f, 1f), new Color(1f, 0.8f, 0.3f), new Color(1f, 0.65f, 0.3f) };

        public const float DirgeEvery = 4.2f, DirgeWarn = 0.7f, DirgeSpeed = 9f, DirgeGap = 60f, DirgeSpin = 20f, DirgeHit = 0.5f, DirgeRoar = 0.6f, DirgeHold = 0.6f;
        public const float TwinDelay = 1f, TwinOffset = 30f, RingRange = 30f, SafeReach = 10f;
        public const int DirgeArms = 20;
        public const float GraspEvery = 9f, GraspTell = 1.5f, GraspRadius = 2.6f, GraspHit = 1.3f, GraspMania = 2f, GraspCast = 0.9f;
        public const float CallRange = 14f, CallEvery = 13f, CallFirst = 9f;
        public const float BladeWindup = 0.7f, BladeArc = 220f, BladeReach = 4.6f, FanWindup = 0.8f, FanHold = 0.5f, FanSpread = 60f, FanSpeed = 11f, FanHit = 0.5f, FanLaneWidth = 1f;
        public const float BladePunish = 1.5f, BladeFarAt = 5f, BladeMaxRange = 5.5f;
        public const int FanBolts = 5;
        public const float EchoCooldown = 11f, EchoCooldownLate = 8f, EchoToll = 0.8f, EchoSpacing = 0.6f, EchoPunish = 0.8f, EchoHush = 0.3f;
        public const float LatticeCell = 4.4f, LatticeEmpty = 0.2f, LatticeCast = 0.9f, LatticeTell = 1.3f, LatticeHit = 1.1f, LatticeFallback = 22f, DecreeRadius = 9f;
        public const float RushSpeed = 16f, RushTell = 0.9f, RushWidth = 2.6f, RushHit = 1.1f, RushOver = 2f, VanishTell = 0.65f;
        public const float SilenceSeconds = 12f, SilenceFirst = 1.2f, SilenceRingEvery = 2f, SilenceGap = 45f, SilenceSpeed = 9f, SilenceHit = 0.4f;
        public const float SilenceShotEvery = 1.6f, SilenceShotFirst = 2f, SilenceShotLead = 0.6f, SilenceShotSpeed = 13f, SilenceWarn = 1f, SilenceLane = 1f;
        public const int SilenceArms = 30;
        public const float EclipseEvery = 10f, EclipseWarning = 4.5f, DawnRadius = 2.8f, EclipseHit = 2.1f, EclipseRoar = 1f;
        public const float FormSpin = 1.5f, GlowLift = 1.6f, SpineStretch = 1.15f;

        private enum Verse { Dirge, Wardens, Echoes, Silence, Morning }
        private Verse verse;

        private struct Grasp { public Vector3 At; public float When; }
        private readonly List<Grasp> grasps = new List<Grasp>();

        private struct PendingRing { public Vector3 Origin; public float At, Gap, Width, Speed, Damage; public int Count; public bool Dirge; public float[] Gaps; }
        private readonly List<PendingRing> rings = new List<PendingRing>();

        private List<EnemyBrain> wardens = new List<EnemyBrain>();
        private readonly List<Vector3> dawnPools = new List<Vector3>();

        private float nextDirge, nextGrasp, nextCall, nextEcho, nextEclipse, eclipseAt = -1f, pairEndsAt = -1f, hushUntil = -1f;
        private float silenceRingAt, silenceGap, silenceShotAt;
        private int silenceStep, echoToken, pairIndex;
        private bool dirgeFlip, twinFlip, shotWarned;
        private readonly List<Vector3> shotAims = new List<Vector3>();

        public int EchoesSung { get; private set; }
        public int EchoPairs { get; private set; }
        public int EclipsesFallen { get; private set; }
        public int DirgeRings { get; private set; }
        public int SilenceRings { get; private set; }
        public Vector3 LastDirgeOrigin { get; private set; }
        public IReadOnlyList<Vector3> DawnPools => dawnPools;

        private Transform ringA, ringB, ringC, crown, heart;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (!IsServer) return;
            PhaseName.Value = "Dirge";
            CrescentSpawn();
            nextDirge = Time.time + 3f;
            nextGrasp = Time.time + 7f;
            nextCall = Time.time + CallFirst;
        }

        protected override void BuildKit(byte form)
        {
            Kit.Add(RingBlades(false));
            if (form >= 2) Kit.Add(RingBlades(true));
        }

        private ComboString RingBlades(bool four)
        {
            var sweep = Cut(RigAction.WindSweep, RigAction.SweepStrike, BladeWindup, BladeArc, BladeReach, 1f);
            var pulse = Cut(RigAction.Roar, RigAction.Roar, DirgeRoar, 10f, 0.1f, 0f);
            pulse.OnRelease = (_, _) => { DirgePulse(); ExposeHeart(); };
            var backhand = Cut(RigAction.Backhand, RigAction.Backhand, 0.5f, 140f, 4f, 0.9f);
            backhand.Far = new[] { pulse };
            backhand.FarAt = BladeFarAt;
            backhand.OnRelease = FanLanes;
            var fan = Cut(RigAction.Fan, RigAction.Fan, FanWindup, FanSpread, 3f, 0.6f, 0f, FanHold);
            fan.OnRelease = (origin, dir) =>
            {
                FireFan(origin + Vector3.up * 1.3f, dir, FanBolts, FanSpread, FanSpeed, Hit(FanHit), ProjectileKind.Glint);
                ExposeHeart();
            };
            var steps = four
                ? new[] { sweep, Cut(RigAction.WindSweep, RigAction.SweepStrike, 0.6f, 140f, BladeReach, 1f), backhand, fan }
                : new[] { sweep, backhand, fan };
            return new ComboString { Steps = steps, Weight = 1f, MinRange = 0f, MaxRange = BladeMaxRange, Punish = BladePunish, RecoverPose = RigAction.Kneel };
        }

        private void FanLanes(Vector3 origin, Vector3 dir)
        {
            float seconds = ComboGap + Mathf.Max(MinWindup, Tell(FanWindup) * Pace) + FanHold;
            for (int i = 0; i < FanBolts; i++)
            {
                var lane = Quaternion.Euler(0f, -FanSpread / 2f + i * FanSpread / (FanBolts - 1), 0f) * dir;
                FreeLineTelegraphRpc(origin + Vector3.up * 0.05f, lane, LanceReach(origin, lane), FanLaneWidth, seconds);
            }
        }

        private void ExposeHeart() => ExposeWeakPoint(BladePunish + ComboGap);

        protected override void OnPhaseGate(int index)
        {
            ReleaseAll();
            switch (index)
            {
                case 0:
                    verse = Verse.Wardens;
                    wardens = guardPrefab != null ? SummonOf(guardPrefab, 2, 6f, 1.6f) : new List<EnemyBrain>();
                    InvulnerableWhile("The Seal Wardens", "You broke my seals. Then meet the ones who kept them.",
                        "Its Mourners ward it: keep one player watching them while the others break them", new List<EnemyBrain>(wardens), 28f,
                        () => Taunt("No more keepers. Then I will sing them myself: every one you killed."));
                    break;
                case 1:
                    verse = Verse.Echoes;
                    grasps.Clear();
                    nextEcho = Time.time + 5.3f;
                    ChangeForm("Echoes", "Sing with me. You know the words.", 1, 2.8f, () => nextEcho = Time.time + 2.5f);
                    break;
                case 2:
                    verse = Verse.Silence;
                    AbortEchoes();
                    rings.Clear();
                    Survive("The Silence", "Hear it? Neither do I. Not one note.", null, SilenceSeconds, EndSilence);
                    SilenceRpc(SilenceSeconds);
                    PlayHeldRpc(RigAction.Channel, 1.6f, 0.2f, SilenceSeconds - 1.6f);
                    silenceRingAt = Time.time + SilenceFirst;
                    silenceGap = YawOf(TargetFeet() - transform.position);
                    silenceStep = 0;
                    silenceShotAt = Time.time + SilenceShotFirst;
                    shotWarned = false;
                    break;
                default:
                    verse = Verse.Morning;
                    nextEclipse = Time.time + 5f;
                    nextEcho = Time.time + 7f;
                    ChangeForm("The Last Morning", "Then let it end in light.", 2, 3f, () =>
                    {
                        WeakOpen.Value = WeakPointStartsOpen;
                        nextEclipse = Time.time + 2f;
                        nextEcho = Time.time + 4f;
                    });
                    break;
            }
        }

        private void EndSilence()
        {
            if (verse != Verse.Silence) return;
            verse = Verse.Echoes;
            PhaseName.Value = "Echoes";
            nextEcho = Time.time + 3f;
            nextDirge = Time.time + 1.5f;
            Taunt("Still here. Still small.");
        }

        protected override void OnBroken()
        {
            ReleaseAll();
            AbortEchoes();
            CancelDecree();
            rings.Clear();
        }

        private void AbortEchoes()
        {
            echoToken++;
            pairEndsAt = -1f;
            hushUntil = -1f;
        }

        protected override void Update()
        {
            AnimateHalo();
            if (IsServer && !IsDead && !Dormant)
            {
                ResolveGrasps();
                TickCrescent();
                TickRings();
                TickDirge();
                TickSilence();
                TickEclipse();
            }
            TickCrescentView();
            if (HeldByStun()) return;
            base.Update();
        }

        private void AnimateHalo()
        {
            if (Rig == null) return;
            var lp = Rig.transform.localPosition;
            Rig.transform.localPosition = new Vector3(lp.x, 0.6f + Mathf.Sin(Time.time * 1.1f) * 0.25f, lp.z);
            float spin = Time.time * (Form.Value >= 1 ? FormSpin : 1f);
            if (ringA != null) ringA.localRotation = Quaternion.Euler(20f, spin * 40f, 0f);
            if (ringB != null) ringB.localRotation = Quaternion.Euler(-25f, -spin * 28f, 10f);
            if (ringC != null) ringC.localRotation = Quaternion.Euler(12f, spin * 52f, -18f);
            if (crown != null) crown.localRotation = Quaternion.Euler(0f, Time.time * 30f, 0f);
        }

        private bool BodyFree => !ComboRunning && !attacking && !Casting && !Dashing && !Punished && !Broken.Value;

        private Vector3 TargetFeet() => target != null ? target.transform.position : transform.position + transform.forward * 5f;

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (InSurvival) return false;
            if ((verse == Verse.Echoes || verse == Verse.Morning) && Time.time >= nextEcho && eclipseAt < 0f)
            {
                SingPair();
                return true;
            }
            if (TryCrescent()) return true;
            if ((verse == Verse.Dirge || verse == Verse.Wardens) && Time.time >= nextGrasp && rings.Count == 0)
            {
                GraspingDark();
                return true;
            }
            if (TryCallHome()) return true;
            return base.ChooseSpecialAttack(distanceToTarget);
        }

        private void GraspingDark()
        {
            nextGrasp = Time.time + GraspEvery / Cadence;
            float tell = Tell(GraspTell);
            foreach (var p in Standing())
            {
                var at = PredictedFeet(p, tell);
                grasps.Add(new Grasp { At = at, When = Time.time + tell });
                GraspWarnRpc(at, GraspRadius, tell);
            }
            nextDirge = Mathf.Max(nextDirge, Time.time + tell + 0.4f);
            PlayActionRpc(RigAction.Summon, GraspCast);
            castUntil = Time.time + GraspCast;
            busyUntil = castUntil;
        }

        private void ResolveGrasps()
        {
            for (int i = grasps.Count - 1; i >= 0; i--)
            {
                if (Time.time < grasps[i].When) continue;
                var at = grasps[i].At;
                grasps.RemoveAt(i);
                foreach (var v in CombatQuery.Circle(at, GraspRadius, Team.Players))
                {
                    v.ServerDamage(Hit(GraspHit), at + Vector3.up, NetworkObjectId);
                    if (v.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerMania(GraspMania);
                }
                GraspFxRpc(at);
            }
        }

        private bool TryCallHome()
        {
            if (Time.time < nextCall || Immune || Punished || ComboRunning) return false;
            PlayerLife far = null;
            float best = CallRange;
            foreach (var p in Standing())
            {
                float d = FlatDistance(p.transform.position);
                if (d > best && CombatQuery.ClearLine(transform.position + Vector3.up * 1.2f, p.Health)) { best = d; far = p; }
            }
            if (far == null) { nextCall = Time.time + 2f; return false; }
            nextCall = Time.time + CallEvery;
            ServerReach(far);
            return true;
        }

        private void TickDirge()
        {
            if (verse == Verse.Silence || target == null || IsStunned || InEntrance || Broken.Value || CurrentStance == Stance.Transition || InSurvival) return;
            if (Time.time < nextDirge) return;
            if (Time.time + Tell(DirgeWarn) <= hushUntil) { nextDirge = hushUntil + 0.05f; return; }
            nextDirge = Time.time + DirgeEvery;
            SingDirge(verse == Verse.Morning);
        }

        private void DirgePulse()
        {
            SingDirge(false);
            nextDirge = Mathf.Max(nextDirge, Time.time + DirgeEvery * 0.5f);
        }

        private void SingDirge(bool twin)
        {
            var origin = transform.position + Vector3.up * 1.3f;
            float warn = Tell(DirgeWarn);
            float gap = DirgeAim(origin, out bool anchored);
            var gaps = DawnGaps(origin, gap);
            QueueRing(origin, warn, gap, DirgeGap, DirgeArms, DirgeSpeed, Hit(DirgeHit), true, gaps);
            if (gaps != null) twin = false;
            if (twin)
            {
                twinFlip = !twinFlip;
                QueueRing(origin, warn + TwinDelay, anchored ? gap : gap + (twinFlip ? TwinOffset : -TwinOffset), DirgeGap, DirgeArms, DirgeSpeed, Hit(DirgeHit), true);
            }
            HeartPulseRpc(Form.Value >= 2 ? Gold : Violet, warn);
            if (!BodyFree) return;
            float hold = warn + (twin ? TwinDelay : 0f) + DirgeHold;
            PlayHeldRpc(RigAction.Roar, DirgeRoar, 0.5f, Mathf.Max(0f, hold - DirgeRoar));
            castUntil = Time.time + hold;
            busyUntil = Mathf.Max(busyUntil, castUntil);
        }

        private float DirgeAim(Vector3 origin, out bool anchored)
        {
            anchored = true;
            var feet = TargetFeet();
            if (eclipseAt >= 0f && dawnPools.Count > 0) return YawOf(NearestPool(feet) - origin);
            if (verse == Verse.Wardens && NearestWarden(feet, out var ward)) return YawOf(ward - origin);
            anchored = false;
            dirgeFlip = !dirgeFlip;
            return YawOf(feet - origin) + (dirgeFlip ? DirgeSpin : -DirgeSpin);
        }

        private float[] DawnGaps(Vector3 origin, float first)
        {
            if (eclipseAt < 0f || dawnPools.Count < 2) return null;
            var gaps = new float[dawnPools.Count];
            gaps[0] = first;
            int n = 1;
            foreach (var pool in dawnPools)
            {
                float yaw = YawOf(pool - origin);
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, first)) < 1f || n >= gaps.Length) continue;
                gaps[n++] = yaw;
            }
            if (n < gaps.Length) System.Array.Resize(ref gaps, n);
            return gaps;
        }

        private Vector3 NearestPool(Vector3 from)
        {
            var best = dawnPools[0];
            foreach (var pool in dawnPools) if ((pool - from).sqrMagnitude < (best - from).sqrMagnitude) best = pool;
            return best;
        }

        private bool NearestWarden(Vector3 from, out Vector3 at)
        {
            at = from;
            float bd = float.MaxValue;
            foreach (var w in wardens)
            {
                if (w == null || w.IsDead) continue;
                float d = (w.transform.position - from).sqrMagnitude;
                if (d < bd) { bd = d; at = w.transform.position; }
            }
            return bd < float.MaxValue;
        }

        private void QueueRing(Vector3 origin, float delay, float gap, float width, int count, float speed, float dmg, bool dirge, float[] gaps = null)
        {
            rings.Add(new PendingRing { Origin = origin, At = Time.time + delay, Gap = gap, Width = width, Count = count, Speed = speed, Damage = dmg, Dirge = dirge, Gaps = gaps });
            var apex = new Vector3(origin.x, transform.position.y, origin.z);
            if (gaps == null) SafeConeRpc(apex, Quaternion.Euler(0f, gap, 0f) * Vector3.forward, width, SafeReach, delay);
            else foreach (float g in gaps) SafeConeRpc(apex, Quaternion.Euler(0f, g, 0f) * Vector3.forward, width, SafeReach, delay);
        }

        private void TickRings()
        {
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i];
                if (Time.time < r.At) continue;
                rings.RemoveAt(i);
                if (r.Gaps != null) FireGappedRing(r.Origin, r.Count, r.Speed, r.Damage, ProjectileKind.ShadowBolt, r.Gaps, r.Width, RingRange);
                else FireRing(r.Origin, r.Count, r.Speed, r.Damage, ProjectileKind.ShadowBolt, r.Gap, r.Width, RingRange);
                if (!r.Dirge) { SilenceRings++; continue; }
                DirgeRings++;
                LastDirgeOrigin = r.Origin;
            }
        }

        private void TickSilence()
        {
            if (verse != Verse.Silence || !InSurvival) return;
            float warn = Mathf.Max(Tell(DirgeWarn), SilenceWarn);
            if (Time.time >= silenceRingAt - warn)
            {
                var origin = transform.position + Vector3.up * 1.3f;
                QueueRing(origin, Mathf.Max(0f, silenceRingAt - Time.time), silenceGap, SilenceGap, SilenceArms, SilenceSpeed, Hit(SilenceHit), false);
                HeartPulseRpc(Violet, warn);
                silenceGap += SilenceJumps[silenceStep++ % SilenceJumps.Length];
                silenceRingAt += SilenceRingEvery;
            }
            var from = transform.position + Vector3.up * 1.3f;
            if (!shotWarned && Time.time >= silenceShotAt - SilenceShotLead)
            {
                shotWarned = true;
                shotAims.Clear();
                var ground = new Vector3(from.x, transform.position.y + 0.05f, from.z);
                foreach (var p in Standing())
                {
                    var aim = Aim.Lead(p.Health, from, SilenceShotSpeed, LeadSkill) - from;
                    aim.y = 0f;
                    if (aim.sqrMagnitude < 0.01f) continue;
                    shotAims.Add(aim.normalized);
                    FreeLineTelegraphRpc(ground, aim.normalized, LanceReach(ground, aim.normalized), SilenceLane, SilenceShotLead);
                }
                HeartPulseRpc(Violet, SilenceShotLead);
            }
            if (Time.time < silenceShotAt) return;
            silenceShotAt += SilenceShotEvery;
            shotWarned = false;
            foreach (var aim in shotAims)
                FireFan(from, aim, 1, 0f, SilenceShotSpeed, Hit(SilenceHit), ProjectileKind.ShadowBolt, RingRange);
            shotAims.Clear();
        }

        private void SingPair()
        {
            EchoPairs++;
            nextEcho = Time.time + (verse == Verse.Morning ? EchoCooldownLate : EchoCooldown) / Cadence;
            int token = ++echoToken;
            StartCoroutine(pairIndex++ % 2 == 0 ? JudgementPair(token) : GraveTidePair(token));
        }

        private bool EchoLive(int token) => token == echoToken && IsSpawned && !IsDead;

        private IEnumerator JudgementPair(int token)
        {
            float latticeAt = SingLattice();
            float decreeCast = Mathf.Max(Time.time + LatticeCast, latticeAt + EchoToll - Tell(DecreeWarning));
            float decreeAt = decreeCast + Tell(DecreeWarning);
            pairEndsAt = decreeAt;
            hushUntil = decreeAt + EchoHush;
            while (Time.time < decreeCast)
            {
                yield return null;
                if (!EchoLive(token)) yield break;
            }
            SingDecree();
            while (Time.time < decreeAt)
            {
                yield return null;
                if (!EchoLive(token)) yield break;
            }
            EchoPunishNow();
        }

        private IEnumerator GraveTidePair(int token)
        {
            float vanish = Tell(VanishTell) + OffscreenExtra + BlinkNovaDelay + EchoHush;
            float run = SingRush();
            pairEndsAt = Time.time + run + vanish;
            hushUntil = pairEndsAt + EchoHush;
            while (Dashing)
            {
                yield return null;
                if (!EchoLive(token)) yield break;
            }
            if (!SingVanish()) yield break;
            pairEndsAt = Time.time + vanish;
            hushUntil = pairEndsAt + EchoHush;
            while (Dashing)
            {
                yield return null;
                if (!EchoLive(token)) yield break;
            }
            EchoPunishNow();
        }

        private void EchoPunishNow()
        {
            if (ComboRunning) return;
            OpenPunish(EchoPunish, RigAction.Recover);
            ExposeWeakPoint(EchoPunish);
        }

        private void SingEcho(int which)
        {
            switch (which)
            {
                case 0:
                    float run = SingRush();
                    hushUntil = Mathf.Max(hushUntil, Time.time + run + EchoHush);
                    break;
                case 1:
                    SingVanish();
                    hushUntil = Mathf.Max(hushUntil, Time.time + Tell(VanishTell) + OffscreenExtra + BlinkNovaDelay + EchoHush);
                    break;
                case 2:
                    SingDecree();
                    hushUntil = Mathf.Max(hushUntil, Time.time + Tell(DecreeWarning) + EchoHush);
                    break;
                default:
                    hushUntil = Mathf.Max(hushUntil, SingLattice() + EchoHush);
                    break;
            }
        }

        private void Announce(int which)
        {
            EchoesSung++;
            EchoRpc((byte)which);
            Debug.Log("[Boss] Unsung echo " + EchoNames[which]);
        }

        private float SingRush()
        {
            Announce(0);
            if (target == null) target = PickTarget();
            if (target == null) return 0f;
            var from = transform.position;
            var to = target.transform.position - from;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return 0f;
            var end = target.transform.position + to.normalized * RushOver;
            if (NavMesh.Raycast(from, end, out var hit, NavMesh.AllAreas)) end = hit.position;
            var lane = end - from;
            lane.y = 0f;
            return DashTo(end, RushSpeed, RushTell, RushWidth, RushHit) ? Tell(RushTell) + OffscreenExtra + lane.magnitude / RushSpeed : 0f;
        }

        private bool SingVanish()
        {
            Announce(1);
            if (target == null) target = PickTarget();
            if (!ServerBossDash()) return false;
            PlayActionRpc(RigAction.Vanish, Tell(VanishTell) + BlinkNovaDelay);
            return true;
        }

        private void SingDecree()
        {
            Announce(2);
            float hold = Tell(DecreeWarning);
            CastDecree(Decree.BeStill, DecreeRadius);
            castUntil = Mathf.Max(castUntil, Time.time + hold);
            busyUntil = Mathf.Max(busyUntil, castUntil);
            PlayHeldRpc(RigAction.Point, 1f, 0.3f, Mathf.Max(0f, hold - 1f));
        }

        private float SingLattice()
        {
            Announce(3);
            ArenaBounds(out var centre, out var size);
            if (size.x < LatticeCell || size.y < LatticeCell) size = new Vector2(LatticeFallback, LatticeFallback);
            float at = Time.time + LatticeCast + Tell(LatticeTell);
            CastLattice(centre, size, LatticeCell, LatticeEmpty, LatticeCast, LatticeTell, LatticeHit);
            return at;
        }

        public void ServerDebugEcho(int which) => SingEcho(Mathf.Clamp(which, 0, 3));

        private void TickEclipse()
        {
            if (eclipseAt >= 0f)
            {
                if (Time.time >= eclipseAt) ResolveEclipse();
                return;
            }
            if (verse != Verse.Morning || InSurvival || CurrentStance == Stance.Transition || Time.time < nextEclipse || crescentLiftAt >= 0f || crescentEndsAt >= 0f) return;
            if (Time.time + EclipseWarning < pairEndsAt + EchoSpacing) return;
            BeginEclipse();
        }

        private void BeginEclipse()
        {
            dawnPools.Clear();
            ArenaBounds(out var centre, out _);
            int pools = Mathf.Clamp(StandingParty, 2, 3);
            float startAngle = Random.Range(0f, 360f);
            for (int i = 0; i < pools; i++)
                dawnPools.Add(World.DropSpots.Stand(centre, centre + Quaternion.Euler(0f, startAngle + i * 360f / pools, 0f) * Vector3.forward * Random.Range(5f, 8.5f), 0f, 2f));
            eclipseAt = Time.time + EclipseWarning;
            foreach (var at in dawnPools) SafeCircleRpc(at, DawnRadius, EclipseWarning);
            DawnRpc(dawnPools.ToArray(), DawnRadius, EclipseWarning);
            HeartPulseRpc(Gold, EclipseRoar);
            if (BodyFree) PlayActionRpc(RigAction.Roar, EclipseRoar);
            Taunt(EclipsesFallen == 0 ? "Go on. Stand in your little morning." : "Again. The dark is patient.");
        }

        private void ResolveEclipse()
        {
            eclipseAt = -1f;
            nextEclipse = Time.time + EclipseEvery / Cadence;
            EclipsesFallen++;
            var struck = new List<Vector3>();
            foreach (var p in Standing())
            {
                bool safe = false;
                foreach (var pool in dawnPools)
                {
                    var d = p.transform.position - pool;
                    d.y = 0f;
                    if (d.magnitude <= DawnRadius + 0.3f) { safe = true; break; }
                }
                if (safe) continue;
                p.Health.ServerDamage(Hit(EclipseHit), p.transform.position + Vector3.up, NetworkObjectId);
                struck.Add(p.transform.position);
            }
            EclipseRpc(struck.ToArray());
            Debug.Log("[Boss] Unsung eclipse struck " + struck.Count);
        }

        public void ServerDebugEclipse()
        {
            if (eclipseAt < 0f) BeginEclipse();
        }

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            var root = rig.transform;
            ringA = root.Find("BoneRingA");
            ringB = root.Find("BoneRingB");
            ringC = root.Find("BoneRingC");
            crown = rig.Head != null ? rig.Head.Find("DawnCrown") : null;
            heart = rig.Torso != null ? rig.Torso.Find("Heart") : null;
            if (form == 0) return;
            if (ringC == null) ringC = BuildRing(root, "BoneRingC", 0.94f, 0.95f);
            Stretch(rig);
            bool dawn = form >= 2;
            if (ringA != null) ringA.gameObject.SetActive(!dawn);
            if (ringB != null) ringB.gameObject.SetActive(!dawn);
            ringC.gameObject.SetActive(!dawn);
            if (dawn && crown == null && rig.Head != null) crown = BuildCrown(rig.Head);
            if (dawn && heart != null && heart.TryGetComponent<Renderer>(out var glow)) ArtLibrary.SetGlow(glow, Gold * 1.4f);
            rig.GlowColor = (dawn ? Gold : Violet) * GlowLift;
            rig.RefreshGlow();
            if (health != null) HitZones.Forget(health);
        }

        private static Transform BuildRing(Transform root, string name, float radius, float height)
        {
            var ring = MeshKit.Pivot(root, name, new Vector3(0f, height, 0f));
            for (int i = 0; i < 18; i++)
            {
                float a = i * Mathf.PI * 2f / 18f;
                var bone = MeshKit.Part(ring, "Bone" + i, MeshKit.Cylinder(0.018f, 0.018f, 0.16f, 5), Mat.Bone, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius), new Vector3(90f, -a * Mathf.Rad2Deg, 0f));
                ArtLibrary.Tint(bone.GetComponent<Renderer>(), BoneTint);
            }
            return ring;
        }

        private static void Stretch(HumanoidRig rig)
        {
            if (rig.Hips == null) return;
            for (int i = 0; i < 7; i++)
            {
                var v = rig.Hips.Find("Vertebra" + i);
                if (v != null) v.localPosition = new Vector3(0f, -0.1f - i * 0.12f * SpineStretch, -0.02f * i);
            }
            var spine = rig.Torso != null ? rig.Torso.Find("Spine") : null;
            if (spine != null) spine.localScale = new Vector3(1f, SpineStretch, 1f);
        }

        private static Transform BuildCrown(Transform head)
        {
            var crown = MeshKit.Pivot(head, "DawnCrown", new Vector3(0f, 0.3f, 0f));
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f, h = i % 2 == 0 ? 0.24f : 0.15f;
                var shard = MeshKit.Part(crown, "Shard" + i, MeshKit.Box(new Vector3(0.03f, h, 0.012f)), Mat.Glow,
                    new Vector3(Mathf.Cos(a) * 0.22f, h / 2f, Mathf.Sin(a) * 0.22f), new Vector3(0f, 90f - a * Mathf.Rad2Deg, -14f));
                ArtLibrary.SetGlow(shard.GetComponent<Renderer>(), Gold * GlowLift);
            }
            return crown;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HeartPulseRpc(Color c, float seconds)
        {
            var at = heart != null ? heart.position : transform.position + Vector3.up * 2.4f;
            Vfx.Flash(at, c, 4f, 6f, Mathf.Min(0.6f, seconds));
            Vfx.Embers(at, 8, c, 1.5f, 0.05f, seconds);
            Sfx.Play(Sound.Heartbeat, at, 0.9f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void EchoRpc(byte which)
        {
            var c = EchoColors[which % EchoColors.Length];
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 5f, "ECHO: " + EchoNames[which % EchoNames.Length], c);
            Sfx.Play(Sound.Shade, transform.position + Vector3.up * 3f, 1f, 0.55f);
            Vfx.Ring(Vfx.Floor(transform.position) + Vector3.up * 0.05f, 4f, c, 0.6f);
            Vfx.Embers(transform.position + Vector3.up * 3f, 18, c, 3f, 0.06f, 1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DawnRpc(Vector3[] pools, float radius, float seconds)
        {
            foreach (var at in pools)
            {
                Vfx.Flash(at + Vector3.up * 2f, Gold, 3f, radius + 4f, seconds);
                Vfx.Embers(at + Vector3.up * 0.3f, 10, Gold, 1.5f, 0.05f, 1.5f);
            }
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 5f, UI.GameHud.FirstTime("eclipse") ? "THE ECLIPSE: STAND IN THE LIGHT" : "THE ECLIPSE", Gold);
            Sfx.Play2D(Sound.Toll, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void EclipseRpc(Vector3[] struck)
        {
            TheSilence.Begin(1.2f);
            Sfx.Play2D(Sound.Slam, 0.9f);
            foreach (var at in struck)
            {
                Vfx.Flash(at + Vector3.up, Violet, 6f, 6f, 0.4f);
                Vfx.Embers(at + Vector3.up, 12, Violet, 4f, 0.06f, 0.8f);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GraspWarnRpc(Vector3 at, float radius, float seconds)
        {
            Telegraph.Show(at, radius, seconds, null, Telegraph.Madness);
            Sfx.Play(Sound.Shade, at + Vector3.up, 0.7f, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GraspFxRpc(Vector3 at)
        {
            Sfx.Play(Sound.Slam, at, 0.8f, 0.7f);
            Vfx.Flash(at + Vector3.up, Violet, 5f, 7f, 0.4f);
            Vfx.Ring(at, GraspRadius, Violet, 0.4f);
            for (int i = 0; i < 5; i++) Vfx.Embers(at + Random.insideUnitSphere * 1.5f, 4, Violet, 3f, 0.06f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SilenceRpc(float seconds) => TheSilence.Begin(seconds);
    }
}
