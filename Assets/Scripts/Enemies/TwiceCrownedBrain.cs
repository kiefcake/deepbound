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
    public class TwiceCrownedBrain : LairBrain
    {
        public override string DisplayName => "The Twice-Crowned";
        public override string Epithet => "Two Kings of One Throne";
        public override string LastWords => "Which... of us... was real...?";
        public override string Hint => "Only the crowned king bleeds.";
        protected override float VisualScale => 1.5f;
        private static readonly float[] TwinGates = { 0.66f, 0.33f };
        protected override float[] PhaseGates => IsEcho ? System.Array.Empty<float>() : TwinGates;
        private static readonly BossTactics TwiceCrownedTactics = new BossTactics { Move = MoveStyle.Blink, MoveEvery = 12f, Role = RoleKind.Soak, RoleName = "SPLIT COURT", RoleEvery = 24f, RoleHit = 1f, RoleCount = 2, RoleAilment = Deepbound.Player.Ailment.Cursed, AilmentSeconds = 4f, Tint = new Color(1f, 0.85f, 0.4f) };
        protected override BossTactics Tactics => IsEcho ? default : TwiceCrownedTactics;
        protected override Color ShockwaveColor => new Color(1f, 0.82f, 0.4f);
        protected override bool Hunts => false;
        protected override bool Dooms => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override bool AutoDash => false;
        protected override bool LanceFans => false;
        protected override ProjectileKind? QuickKind => null;

        public static readonly Color CrownGold = new Color(1f, 0.82f, 0.35f);
        public static readonly Color ShadowViolet = new Color(0.6f, 0.4f, 1f);
        public static readonly Color ShadowArmour = new Color(0.12f, 0.1f, 0.18f);

        public const float CueLead = 0.9f, PassEarly = 7.5f, PassLate = 5.5f, PassExchange = 5.2f, PassFirst = 7.5f, ExchangeSettle = 1.5f, TransitionPause = 1.5f;
        public const float FrontAngle = 70f, FlankAngle = 55f, FlankDistance = 6f, FlankRepath = 0.25f, YieldGrace = 1f;
        public const float RingSpeed = 7f, RingHit = 0.4f, RingHeight = 1.3f, CoronationGap = 60f, RingLaneRadius = 12f, RingLaneSeconds = 1.6f;
        public const int RingBolts = 18, TwinFanBolts = 8;
        public const float TwinGap = 50f, TwinRingEvery = 5f, TwinRingCue = 0.8f, TwinRingFirst = 2.5f;
        public const float ExchangeSpeed = 18f, ExchangeTell = 1f, ExchangeWidth = 1.6f, ExchangeHit = 0.4f;
        public const float ChargeEvery = 12f, ChargeFirst = 4f, ChargeSpeed = 15f, ChargeTell = 0.9f, ReturnTell = 0.4f, ChargeWidth = 1.6f, ChargeHit = 1f, ChargeOvershoot = 4f, ChargeMax = 16f, ChargeNear = 2f, ReturnOffset = 20f, ChargePunish = 1.2f;
        public const float StepBehind = 2f, StepTell = 0.6f, StepVanish = 0.5f, StepRadius = 2f, StepEvery = 5f, StepNear = 4.5f, StepFar = 14f, ShadowStepShare = 0.4f, MergedStepShare = 0.2f;
        public const float MergeVanish = 0.6f, MergeSeconds = 2.6f, GateHold = 1.4f;

        public readonly NetworkVariable<bool> Crowned = new NetworkVariable<bool>(true);

        public int Passes { get; private set; }
        public int CrownCues { get; private set; }
        public int Exchanges { get; private set; }
        public int CoronationRings { get; private set; }
        public float LastGapWidth { get; private set; }
        public int ShadowSteps { get; private set; }
        public int TwoThroneCharges { get; private set; }

        private TwiceCrownedBrain Shadow => echoes.Count > 0 ? echoes[0] as TwiceCrownedBrain : null;
        private TwiceCrownedBrain Partner => IsEcho ? Master as TwiceCrownedBrain : Shadow;

        private int phase, phasePasses, stepToken;
        private bool cueing, yieldStep;
        private float nextPass, passGap, nextRing, ringAt = -1f, ringYaw, nextCharge, nextStep, yieldUntil, nextFlankPath;
        private Vector3 passOrigin, yieldTo;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer) health.IncomingModifiers.Insert(1, (dmg, from) => IsEcho || dmg >= KillDamage || Crowned.Value ? dmg : Bare());
        }

        protected override void OnEngaged()
        {
            if (Shadow != null || Form.Value >= 1) return;
            var s = SpawnEcho(1, transform.position + transform.right * 4f) as TwiceCrownedBrain;
            if (s != null)
            {
                s.Crowned.Value = false;
                s.scaledDepth = scaledDepth;
                s.scaledPlayers = scaledPlayers;
                s.nextStep = Time.time + StepEvery;
            }
            Crowned.Value = true;
            nextPass = Time.time + PassFirst;
        }

        private float Bare()
        {
            BareFxRpc(transform.position + Vector3.up * 2.4f);
            return 0f;
        }

        protected override void EchoHit(float dmg, Vector3 from)
        {
            var m = Master as TwiceCrownedBrain;
            if (m == null || m.IsDead) return;
            if (!Crowned.Value) { BareFxRpc(transform.position + Vector3.up * 2.4f); return; }
            m.Health.ServerDamage(Punished ? dmg * PunishTaken : dmg, from, NetworkObjectId);
        }

        protected override void BuildKit(byte form)
        {
            if (form >= 1 || !IsEcho)
            {
                Kit.Add(RoyalCleave());
                Kit.Add(CrownBash());
            }
            if (form >= 1 || IsEcho) Kit.Add(DaggerFlurry());
        }

        private ComboString RoyalCleave()
        {
            var cleave = Cut(RigAction.WindHeavy, RigAction.Cleave, 0.8f, 120f, 3.8f, 1.3f, 0f, 0.35f);
            cleave.HoldAt = 0.8f;
            return Yielding(new ComboString { Steps = new[] { cleave }, Weight = 0.5f, MinRange = 0f, MaxRange = 4f, Punish = 1.2f, RecoverPose = RigAction.Kneel });
        }

        private ComboString CrownBash()
        {
            var sweep = Cut(RigAction.WindSweep, RigAction.SweepStrike, 0.65f, 180f, 4f, 1f);
            sweep.Far = new[] { Lane(RigAction.Thrust, RigAction.Thrust, 0.6f, 6f, 1.4f, 1f, 3f) };
            sweep.FarAt = 4.5f;
            return Yielding(new ComboString
            {
                Steps = new[] { Cut(RigAction.Bash, RigAction.Bash, 0.6f, 90f, 2.8f, 0.8f), sweep },
                Weight = 0.5f, MinRange = 0f, MaxRange = 4.5f, Recover = 1.1f, RecoverPose = RigAction.Recover,
            });
        }

        private ComboString DaggerFlurry() => Yielding(new ComboString
        {
            Steps = new[]
            {
                Cut(RigAction.Windup, RigAction.Swing, 0.55f, 120f, 2.8f, 0.6f),
                Cut(RigAction.Backhand, RigAction.Backhand, 0.45f, 120f, 2.8f, 0.6f),
                Lane(RigAction.Thrust, RigAction.Thrust, 0.5f, 4f, 1f, 0.7f, 2.5f),
            },
            Weight = 0.6f, MinRange = 0f, MaxRange = 3.6f, Recover = 0.9f, RecoverPose = RigAction.Recover,
        });

        private ComboString StepStrike() => Yielding(new ComboString
        {
            Steps = new[] { Cut(RigAction.Windup, RigAction.Swing, 0.45f, 120f, 2.6f, 0.8f) },
            Weight = 0f, MinRange = 0f, MaxRange = 4f, Recover = 0.8f, RecoverPose = RigAction.Recover,
        });

        private ComboString Yielding(ComboString s)
        {
            for (int i = 0; i < s.Steps.Length; i++) s.Steps[i] = Yielding(s.Steps[i]);
            return s;
        }

        private ComboStep Yielding(ComboStep st)
        {
            st.OnRelease = YieldAfterStep;
            if (st.Far != null) for (int i = 0; i < st.Far.Length; i++) st.Far[i] = Yielding(st.Far[i]);
            return st;
        }

        private void YieldAfterStep(Vector3 origin, Vector3 dir)
        {
            if (!yieldStep) return;
            yieldStep = false;
            if (Time.time > yieldUntil + YieldGrace) return;
            AbortCombo();
            PointAt(yieldTo, yieldUntil - Time.time);
        }

        private void YieldCrown(Vector3 to, float seconds)
        {
            yieldUntil = Time.time + seconds;
            yieldTo = to;
            if (ComboRunning) { yieldStep = true; return; }
            if (!Dashing && !Casting && !IsStunned && !attacking) PointAt(to, seconds);
        }

        private void PointAt(Vector3 at, float seconds)
        {
            if (seconds <= 0.1f) return;
            var d = Flat(at - transform.position);
            transform.rotation = Quaternion.LookRotation(d);
            castUntil = busyUntil = Time.time + seconds;
            PlayHeldRpc(RigAction.Point, 0.4f, 0.9f, Mathf.Max(0f, seconds - 0.4f));
        }

        private void Hold(float seconds, RigAction pose)
        {
            stepToken++;
            yieldStep = false;
            AbortCombo();
            castUntil = busyUntil = Time.time + seconds;
            PlayHeldRpc(pose, 0.4f, 0.8f, Mathf.Max(0f, seconds - 0.4f));
        }

        protected override void OnPhaseGate(int index)
        {
            cueing = false;
            phase = index + 1;
            phasePasses = 0;
            var s = Shadow;
            if (index == 0)
            {
                if (s != null) s.Hold(GateHold, RigAction.Roar);
                Transition("The Exchange", "Brother - your turn.", GateHold, () => nextPass = Time.time + TransitionPause, RigAction.Roar);
                return;
            }
            stepToken++;
            if (s != null)
            {
                s.Hold(MergeVanish + 0.4f, RigAction.Vanish);
                MergeFxRpc(s.transform.position, transform.position, MergeVanish);
                StartCoroutine(Merge(s));
            }
            Crowned.Value = true;
            ChangeForm("As One", "Together, then. As we always were.", 1, MergeSeconds, () =>
            {
                PacePhase = 0.85f;
                nextRing = Time.time + TwinRingFirst;
                nextCharge = Time.time + ChargeFirst;
                nextStep = Time.time + StepEvery;
            });
        }

        private IEnumerator Merge(TwiceCrownedBrain s)
        {
            yield return new WaitForSeconds(MergeVanish);
            if (s != null && s.IsSpawned) s.Shatter(false);
        }

        protected override void Update()
        {
            if (IsServer && !IsDead && IsSpawned)
            {
                if (IsEcho)
                {
                    if (Master == null || !Master.IsSpawned) { Shatter(false); return; }
                }
                else if (Engaged.Value && !Dormant) TickThrone();
            }
            base.Update();
            UpdateCrown();
        }

        private void TickThrone()
        {
            if (CurrentStance == Stance.Transition) return;
            if (Form.Value >= 1) { TickTwinRing(); return; }
            var s = Shadow;
            if (s == null) return;
            if (cueing)
            {
                if (Time.time >= nextPass) CompletePass(s);
                return;
            }
            if (Time.time >= nextPass - CueLead) BeginPass(s);
        }

        private void BeginPass(TwiceCrownedBrain s)
        {
            var giver = Crowned.Value ? this : s;
            var receiver = giver == this ? s : this;
            cueing = true;
            nextPass = Time.time + CueLead;
            passOrigin = giver.transform.position;
            var lane = Flat(receiver.transform.position - passOrigin);
            passGap = YawOf(lane);
            receiver.CrownCueRpc(CueLead);
            giver.YieldCrown(receiver.transform.position, CueLead);
            CrownCues++;
            if (!ExchangeDue) SafeConeRpc(passOrigin, lane, CoronationGap, RingLaneRadius, CueLead + RingLaneSeconds);
        }

        private bool ExchangeDue => phase >= 1 && phasePasses % 2 == 1;

        private void CompletePass(TwiceCrownedBrain s)
        {
            cueing = false;
            var giver = Crowned.Value ? this : s;
            var receiver = giver == this ? s : this;
            bool exchange = ExchangeDue;
            Crowned.Value = !Crowned.Value;
            s.Crowned.Value = !Crowned.Value;
            Passes++;
            if (phase >= 1) phasePasses++;
            CrownLeapRpc(giver.transform.position, receiver.transform.position);
            float interval = phase >= 1 ? PassExchange : Mathf.Lerp(PassLate, PassEarly, Mathf.InverseLerp(TwinGates[0], 1f, health.Fraction));
            nextPass = Time.time + interval;
            if (exchange && StartExchange(giver, receiver)) nextPass += ExchangeSettle;
            else CoronationRing(passOrigin, passGap);
        }

        private bool StartExchange(TwiceCrownedBrain giver, TwiceCrownedBrain receiver)
        {
            if (giver.IsStunned || receiver.IsStunned || giver.Broken.Value || receiver.Broken.Value) return false;
            var a = giver.transform.position;
            var b = receiver.transform.position;
            if (Vector3.Distance(a, b) < 1.5f) return false;
            giver.Hold(0f, RigAction.Charge);
            receiver.Hold(0f, RigAction.Charge);
            bool went = giver.DashTo(b, ExchangeSpeed, ExchangeTell, ExchangeWidth, ExchangeHit, RigAction.Charge, 0f, () => FollowRing(giver, receiver));
            if (!went) return false;
            receiver.DashTo(a, ExchangeSpeed, ExchangeTell, ExchangeWidth, ExchangeHit, RigAction.Charge);
            ExchangeFxRpc(a, b);
            Exchanges++;
            return true;
        }

        private void FollowRing(TwiceCrownedBrain giver, TwiceCrownedBrain receiver)
        {
            if (IsDead || giver == null || !giver.IsSpawned) return;
            var at = giver.transform.position;
            var lane = receiver != null && receiver.IsSpawned ? Flat(receiver.transform.position - at) : Flat(giver.transform.forward);
            SafeConeRpc(at, lane, CoronationGap, RingLaneRadius, RingLaneSeconds);
            CoronationRing(at, YawOf(lane));
        }

        private void CoronationRing(Vector3 at, float gapYaw)
        {
            FireRing(at + Vector3.up * RingHeight, RingBolts, RingSpeed, Hit(RingHit), ProjectileKind.Glint, gapYaw, CoronationGap);
            LastGapWidth = CoronationGap;
            CoronationRings++;
            RingFxRpc(at);
        }

        private void TickTwinRing()
        {
            if (ringAt >= 0f)
            {
                if (Time.time < ringAt) return;
                ringAt = -1f;
                if (Broken.Value || IsStunned) return;
                var at = transform.position + Vector3.up * RingHeight;
                var right = Quaternion.Euler(0f, ringYaw + 90f, 0f) * Vector3.forward;
                FireFan(at, right, TwinFanBolts, 180f - TwinGap, RingSpeed, Hit(RingHit), ProjectileKind.Glint);
                FireFan(at, -right, TwinFanBolts, 180f - TwinGap, RingSpeed, Hit(RingHit), ProjectileKind.Glint);
                LastGapWidth = TwinGap;
                CoronationRings++;
                RingFxRpc(transform.position);
                return;
            }
            if (Time.time < nextRing || Dashing || Broken.Value || IsStunned) return;
            nextRing = Time.time + TwinRingEvery;
            float cue = Tell(TwinRingCue);
            ringAt = Time.time + cue;
            var face = Flat(transform.forward);
            ringYaw = YawOf(face);
            SafeConeRpc(transform.position, face, TwinGap, RingLaneRadius, cue + RingLaneSeconds);
            SafeConeRpc(transform.position, -face, TwinGap, RingLaneRadius, cue + RingLaneSeconds);
            CrownFlareRpc(cue);
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (target == null || ComboRunning) return base.ChooseSpecialAttack(distanceToTarget);
            if (Time.time < yieldUntil)
            {
                agent.isStopped = true;
                return true;
            }
            if (!MayStrike())
            {
                Flank();
                return true;
            }
            if (!IsEcho && Form.Value >= 1 && Time.time >= nextCharge && distanceToTarget >= ChargeNear && TwoThroneCharge())
            {
                nextCharge = Time.time + ChargeEvery;
                return true;
            }
            if (StepShare > 0f && Time.time >= nextStep && distanceToTarget > StepNear && distanceToTarget < StepFar && ShadowStep()) return true;
            return base.ChooseSpecialAttack(distanceToTarget);
        }

        protected override void BeginAttack()
        {
            if (StepShare > 0f && Time.time >= nextStep && Random.value < StepShare && ShadowStep()) return;
            base.BeginAttack();
        }

        private float StepShare => Form.Value >= 1 ? MergedStepShare : IsEcho ? ShadowStepShare : 0f;

        private float ViewAngle(Vector3 at)
        {
            var to = at - target.transform.position;
            to.y = 0f;
            var view = target.transform.forward;
            view.y = 0f;
            return to.sqrMagnitude < 0.01f || view.sqrMagnitude < 0.01f ? 0f : Vector3.Angle(view, to);
        }

        private bool MayStrike()
        {
            if (Form.Value >= 1 || target == null) return true;
            var partner = Partner;
            if (partner == null || !partner.IsSpawned || partner.IsDead) return true;
            float mine = ViewAngle(transform.position);
            return mine <= FrontAngle || mine <= ViewAngle(partner.transform.position);
        }

        private void Flank()
        {
            var tp = target.transform.position;
            var view = Flat(target.transform.forward);
            var right = Vector3.Cross(Vector3.up, view);
            float side = Vector3.Dot(transform.position - tp, right) >= 0f ? 1f : -1f;
            var spot = ClampToRoom(tp + Quaternion.Euler(0f, side * FlankAngle, 0f) * view * FlankDistance);
            agent.isStopped = false;
            if (Time.time < nextFlankPath) return;
            nextFlankPath = Time.time + FlankRepath;
            agent.SetDestination(NavMesh.SamplePosition(spot, out var hit, 2f, NavMesh.AllAreas) ? hit.position : spot);
        }

        private Vector3 ClampToRoom(Vector3 p)
        {
            float hx = Mathf.Max(1f, RoomSize.x / 2f - 1.2f), hz = Mathf.Max(1f, RoomSize.y / 2f - 1.2f);
            p.x = Mathf.Clamp(p.x, RoomCenter.x - hx, RoomCenter.x + hx);
            p.z = Mathf.Clamp(p.z, RoomCenter.z - hz, RoomCenter.z + hz);
            return p;
        }

        private bool ShadowStep()
        {
            if (target == null || ComboRunning || Dashing || Time.time < yieldUntil) return false;
            var behind = target.transform.position - Flat(target.transform.forward) * StepBehind;
            if (!NavMesh.SamplePosition(behind, out var hit, 1.5f, NavMesh.AllAreas) || !InRoom(hit.position, 0f)) return false;
            behind = hit.position;
            float tell = Tell(StepTell) + OffscreenGrace(behind, target);
            agent.isStopped = true;
            attacking = false;
            castUntil = busyUntil = Time.time + tell;
            nextStep = Time.time + StepEvery;
            ShadowSteps++;
            PlayHeldRpc(RigAction.Vanish, StepVanish, 0.9f, Mathf.Max(0f, tell - StepVanish));
            CircleTelegraphRpc(behind, StepRadius, tell, false);
            StepCueRpc(transform.position, behind, tell);
            StartCoroutine(RunShadowStep(++stepToken, behind, tell));
            return true;
        }

        private bool StepLive(int token) => token == stepToken && IsSpawned && !IsDead && !IsStunned && !Immune && !Broken.Value;

        private IEnumerator RunShadowStep(int token, Vector3 at, float tell)
        {
            float go = Time.time + tell;
            while (Time.time < go)
            {
                yield return null;
                if (!StepLive(token)) yield break;
            }
            StepArriveRpc(transform.position, at);
            Warp(at);
            castUntil = busyUntil = Time.time;
            if (Time.time >= yieldUntil) StartCombo(StepStrike());
        }

        private bool TwoThroneCharge()
        {
            if (target == null || Dashing) return false;
            var from = transform.position;
            var dir = Flat(target.transform.position - from);
            var end = LaneEnd(from, dir, Mathf.Min(ChargeMax, FlatDistance(target.transform.position) + ChargeOvershoot));
            if (!DashTo(end, ChargeSpeed, ChargeTell, ChargeWidth, ChargeHit, RigAction.Charge, 0f, () => ChargeBack(from))) return false;
            ChargeCueRpc(from);
            TwoThroneCharges++;
            return true;
        }

        private void ChargeBack(Vector3 home)
        {
            var at = transform.position;
            var back = Flat(home - at);
            float sign = target != null && Vector3.Dot(Vector3.Cross(Vector3.up, back), target.transform.position - at) < 0f ? -1f : 1f;
            var dir = Quaternion.Euler(0f, sign * ReturnOffset, 0f) * back;
            var flat = home - at;
            flat.y = 0f;
            var end = LaneEnd(at, dir, flat.magnitude);
            if (DashTo(end, ChargeSpeed, ReturnTell, ChargeWidth, ChargeHit, RigAction.Charge, 0f, () => OpenPunish(ChargePunish, RigAction.Recover))) ChargeCueRpc(at);
            else OpenPunish(ChargePunish, RigAction.Recover);
        }

        private static Vector3 LaneEnd(Vector3 from, Vector3 dir, float length)
        {
            var to = from + dir * length;
            return NavMesh.Raycast(from, to, out var hit, NavMesh.AllAreas) ? hit.position - dir * 0.5f : to;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        public bool ServerDebugPass()
        {
            if (!IsServer || IsDead || IsEcho || Shadow == null || cueing) return false;
            nextPass = Time.time + CueLead;
            return true;
        }

        public bool ServerDebugStep() => IsServer && !IsDead && ShadowStep();

        public bool ServerDebugCharge() => IsServer && !IsDead && !IsEcho && Form.Value >= 1 && TwoThroneCharge();

        [Rpc(SendTo.ClientsAndHost)]
        private void BareFxRpc(Vector3 at)
        {
            Sfx.Play(Sound.Block, at, 0.5f, 1.4f);
            Vfx.Embers(at, 4, new Color(0.5f, 0.5f, 0.55f), 2f, 0.04f, 0.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrownCueRpc(float seconds)
        {
            ghostUntil = Time.time + seconds;
            var head = Rig != null && Rig.Head != null ? Rig.Head.position : transform.position + Vector3.up * 2.4f;
            Sfx.Play(Sound.Coins, head, 1f, 1.6f);
            Vfx.Flash(head, CrownGold, 2.5f, 5f, seconds);
            Vfx.Embers(head + Vector3.up * 0.4f, 10, CrownGold, 1.2f, 0.05f, seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrownFlareRpc(float seconds)
        {
            flareUntil = Time.time + seconds;
            var head = Rig != null && Rig.Head != null ? Rig.Head.position : transform.position + Vector3.up * 2.4f;
            Sfx.Play(Sound.Coins, head, 1f, 1.2f);
            Sfx.Play(Sound.Toll, head, 0.5f, 1.5f);
            Vfx.Embers(head + Vector3.up * 0.5f, 12, CrownGold, 2f, 0.05f, seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrownLeapRpc(Vector3 from, Vector3 to)
        {
            Sfx.Play(Sound.Coins, to + Vector3.up * 2f, 0.9f, 1.3f);
            for (int i = 0; i <= 10; i++)
            {
                float k = i / 10f;
                Vfx.Embers(Vector3.Lerp(from, to, k) + Vector3.up * (2.6f + Mathf.Sin(k * Mathf.PI) * 2.5f), 1, CrownGold, 1f, 0.06f, 0.6f);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RingFxRpc(Vector3 at)
        {
            Sfx.Play(Sound.Toll, at + Vector3.up * 2f, 0.7f, 1.3f);
            Vfx.Flash(at + Vector3.up * RingHeight, CrownGold, 3f, 7f, 0.3f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, 2.5f, CrownGold, 0.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ExchangeFxRpc(Vector3 a, Vector3 b)
        {
            Sfx.Play(Sound.Shade, (a + b) / 2f, 1f, 0.8f);
            Sfx.Play(Sound.WarCry, a + Vector3.up * 2f, 0.6f, 0.8f);
            Vfx.Flash(a + Vector3.up, CrownGold, 3f, 6f, 0.25f);
            Vfx.Flash(b + Vector3.up, ShadowViolet, 3f, 6f, 0.25f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChargeCueRpc(Vector3 at)
        {
            Sfx.Play(Sound.WarCry, at + Vector3.up * 2f, 0.8f, 0.7f);
            Vfx.Smoke(at, 4, 0.8f, 1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void StepCueRpc(Vector3 from, Vector3 to, float seconds)
        {
            Sfx.Play(Sound.Shade, from + Vector3.up * 1.5f, 0.9f, 1.2f);
            Vfx.Smoke(from, 6, 0.8f, seconds + 0.4f);
            Vfx.Embers(to + Vector3.up * 0.6f, 12, ShadowViolet, 1.2f, 0.05f, seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void StepArriveRpc(Vector3 from, Vector3 at)
        {
            Sfx.Play(Sound.Shade, at + Vector3.up * 1.5f, 1f, 0.9f);
            Vfx.Smoke(from, 4, 0.6f, 0.8f);
            Vfx.Flash(at + Vector3.up * 1.2f, ShadowViolet, 2.5f, 6f, 0.25f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MergeFxRpc(Vector3 from, Vector3 to, float seconds)
        {
            Sfx.Play(Sound.Shade, from + Vector3.up * 1.5f, 1f, 0.6f);
            for (int i = 0; i <= 12; i++)
            {
                float k = i / 12f;
                var at = Vector3.Lerp(from, to, k) + Vector3.up * (1.4f + Mathf.Sin(k * Mathf.PI) * 0.8f);
                Vfx.Smoke(at, 1, 0.4f, seconds + k * 0.6f);
                Vfx.Embers(at, 2, ShadowViolet, 1f, 0.05f, seconds + k * 0.6f);
            }
        }

        private Transform crown, halo;
        private Light crownLight;
        private float ghostUntil, flareUntil;

        private void UpdateCrown()
        {
            if (Rig == null || Rig.Head == null) return;
            if (crown == null) BuildCrown();
            bool ghost = Time.time < ghostUntil && !IsDead;
            bool wear = (Crowned.Value && !IsDead) || ghost;
            if (crown.gameObject.activeSelf != wear) crown.gameObject.SetActive(wear);
            if (!wear) return;
            bool faint = ghost && !Crowned.Value;
            crown.localScale = Vector3.one * (faint ? 0.8f + Mathf.Sin(Time.time * 18f) * 0.12f : 1f);
            halo.localRotation = Quaternion.Euler(0f, Time.time * (faint ? 160f : 40f), 0f);
            crownLight.intensity = faint ? 1.4f : Time.time < flareUntil ? 5f : 2.6f + Mathf.Sin(Time.time * 3f) * 0.5f;
        }

        private void BuildCrown()
        {
            crown = MeshKit.Pivot(Rig.Head, "LairCrown", new Vector3(0f, 0.3f, 0f));
            TintPart(MeshKit.Part(crown, "Band", MeshKit.Cylinder(0.22f, 0.23f, 0.1f, 12), Mat.Marble, Vector3.zero), CrownGold);
            for (int i = 0; i < 5; i++)
            {
                var dir = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward;
                TintPart(MeshKit.Part(crown, "Point", MeshKit.Cylinder(0.05f, 0f, 0.24f, 4), Mat.Marble, dir * 0.2f + Vector3.up * 0.1f), CrownGold);
                GlowPart(MeshKit.Part(crown, "Tip", MeshKit.Ball(0.035f, 6, 4), Mat.Glow, dir * 0.2f + Vector3.up * 0.36f), CrownGold * 2f);
            }
            GlowPart(MeshKit.Part(crown, "Gem", MeshKit.Ball(0.05f, 8, 6), Mat.Glow, new Vector3(0f, 0.05f, 0.23f)), CrownGold * 2.2f);
            halo = MeshKit.Pivot(crown, "Halo", new Vector3(0f, 0.62f, 0f));
            for (int i = 0; i < 12; i++)
                GlowPart(MeshKit.Part(halo, "Mote", MeshKit.Ball(0.04f, 6, 4), Mat.Glow, Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * 0.42f), CrownGold * 1.8f);
            var lamp = new GameObject("CrownLight");
            lamp.transform.SetParent(crown, false);
            lamp.transform.localPosition = Vector3.up * 0.5f;
            crownLight = lamp.AddComponent<Light>();
            crownLight.type = LightType.Point;
            crownLight.color = CrownGold;
            crownLight.range = 7f;
            crownLight.shadows = LightShadows.None;
        }

        protected override void OnRoleChanged()
        {
            if (IsServer)
            {
                Kit.Clear();
                BuildKit(Form.Value);
            }
            if (Rig == null || Role.Value != 1) return;
            foreach (var r in Rig.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterial != null && !r.sharedMaterial.name.Contains("Glow") && (crown == null || !r.transform.IsChildOf(crown))) ArtLibrary.Tint(r, ShadowArmour);
            Rig.GlowColor = ShadowViolet;
        }

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            if (form < 1 || IsEcho || rig == null || rig.Torso == null || rig.Head == null || rig.Torso.Find("AsOneSeam") != null) return;
            var root = rig.transform;
            foreach (var r in rig.GetComponentsInChildren<Renderer>())
            {
                if (r.sharedMaterial == null || r.sharedMaterial.name.Contains("Glow") || (crown != null && r.transform.IsChildOf(crown))) continue;
                if (root.InverseTransformPoint(r.bounds.center).x < -0.04f) ArtLibrary.Tint(r, ShadowArmour);
            }
            var violet = ShadowViolet * 1.4f;
            GlowPart(MeshKit.Part(rig.Torso, "AsOneSeam", MeshKit.Box(new Vector3(0.035f, 0.95f, 0.035f)), Mat.Glow, new Vector3(0f, 0f, 0.27f)), violet);
            if (rig.ArmL != null)
                for (int i = 0; i < 3; i++)
                    GlowPart(MeshKit.Part(rig.ArmL, "AsOneEmber", MeshKit.Ball(0.05f, 6, 4), Mat.Glow, new Vector3(-0.08f, -0.15f - i * 0.22f, 0.06f)), violet);
            var eye = rig.Head.Find("EyeL");
            if (eye != null && eye.TryGetComponent<Renderer>(out var er))
            {
                if (rig.GlowRenderers != null) rig.GlowRenderers = System.Array.FindAll(rig.GlowRenderers, g => g != er);
                ArtLibrary.SetGlow(er, violet);
            }
        }

        protected override void DressRig(HumanoidRig rig)
        {
            if (rig.Torso == null || rig.Head == null) return;

            TintPart(MeshKit.Part(rig.Torso, "Cloak", MeshKit.Box(new Vector3(0.62f, 1.0f, 0.04f)), Mat.Cloth, new Vector3(0f, 0.02f, -0.25f), new Vector3(8f, 0f, 0f)), new Color(0.35f, 0.08f, 0.12f));

            var drop = new List<GameObject>();
            foreach (Transform c in rig.Head)
                if (c.name == "Crown" || c.name == "CrownBand" || c.name.StartsWith("CrownPoint") || c.name.StartsWith("Gem") || c.name.StartsWith("Tine")) drop.Add(c.gameObject);
            foreach (var g in drop) DestroyImmediate(g);
            var glow = PlateKit.Armour(rig, new PlateKit.Look { Plate = new Color(0.25f, 0.23f, 0.27f), Trim = new Color(0.75f, 0.58f, 0.25f), Glow = new Color(1f, 0.62f, 0.2f), ClosedHelm = false, Horns = true });
            foreach (var n in new[] { "EyeL", "EyeR" }) { var e = rig.Head.Find(n); if (e != null) glow.Add(e.GetComponent<Renderer>()); }
            var grip = rig.ArmR != null ? rig.ArmR.Find("Grip") : null;
            if (grip != null)
            {
                foreach (var (n, scale, y) in new[] { ("Blade", new Vector3(1.8f, 1.2f, 1.6f), 0.73f), ("Rune", new Vector3(1.5f, 1.2f, 1f), 0.69f), ("Guard", new Vector3(1.4f, 1.6f, 1.4f), 0.04f) })
                {
                    var p = grip.Find(n);
                    if (p == null) continue;
                    p.localScale = Vector3.Scale(p.localScale, scale);
                    p.localPosition = new Vector3(0f, y, 0f);
                    if (n == "Rune") glow.Add(p.GetComponent<Renderer>());
                }
            }
            rig.GlowRenderers = glow.ToArray();
            rig.GlowColor = new Color(1f, 0.62f, 0.2f);
            rig.StrideLength = 1.8f;
        }
    }
}
