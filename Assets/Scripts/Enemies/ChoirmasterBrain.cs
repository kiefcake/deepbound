using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class ChoirmasterBrain : BossBrain
    {
        private static readonly BossTactics ChoirTactics = new BossTactics { Move = MoveStyle.Strafe, MoveEvery = 10f, Role = RoleKind.Soak, RoleName = "UNISON", RoleEvery = 22f, RoleHit = 1f, RoleCount = 1, RoleAilment = Ailment.Dazed, AilmentSeconds = 2f, Gimmick = GimmickKind.TileSequence, GimmickName = "THE HYMN FLOOR", GimmickGate = 1, GimmickEvery = 30f, GimmickHit = 0.9f, GimmickAilment = Ailment.Confused, Tint = new Color(0.75f, 0.6f, 1f) };

        private const string ChoirSecondHint = "The rings close in. Step into each new gap.";
        private static readonly float[] ChoirGates = { 0.75f, 0.45f, 0.2f };

        public override string DisplayName => "The Choirmaster";
        public override string Epithet => "Master of the Black Choir";
        public override string LastWords => "The hymn... goes on... without me...";
        public override string Hint => "Strike between the beats.";
        public override Progression.Deeds.Deed Deed => Progression.Deeds.Deed.Choirmaster;
        public override bool OpensAct => true;
        protected override BossTactics Tactics => ChoirTactics;
        protected override float VisualScale => 1.95f;
        protected override float[] PhaseGates => ChoirGates;
        protected override float ShockwaveCooldown => 0f;
        protected override Color ShockwaveColor => new Color(0.75f, 0.45f, 1f);
        protected override ProjectileKind? QuickKind => null;
        protected override bool Hunts => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override bool Dooms => false;
        protected override bool LanceFans => false;
        protected override bool AutoDash => false;
        protected override float FuryAfter => 345f;
        protected override bool HoldsGround => choirVolleyAt > 0f || choirSilenceAt > 0f || choirVerses.Count > 0;

        public const float VolleyTell = 0.95f, VolleySpread = 9f, VolleyLaneWidth = 1.1f;
        public const float ChordFirst = 14f, ChordEvery = 20f, ChordLead = 1.5f, ChordRadius = 11f, ChordSafe = 50f, ChordFrom = 16f;
        private const float StunCap = 0.8f;
        private static readonly Color ChordTint = new Color(0.75f, 0.6f, 1f);

        private float nextSpecial, chordNext = -1f;

        public int SecondMoves { get; private set; }
        public int Chords { get; private set; }

        private enum ChoirPart : byte { Overture, Sings, SecondChoir, Crescendo }

        public const float ChoirOvertureBeat = 0.6f, ChoirSingsBeat = 0.5f, ChoirSecondBeat = 0.48f, ChoirCrescendoBeat = 0.42f, ChoirFinalBeat = 0.36f, ChoirRampSeconds = 40f, ChoirHalfTime = 0.45f;
        public const float ChoirHymnRadius = 2.6f, ChoirHymnWindup = 1.4f, ChoirHymnHit = 0.6f, ChoirMania = 2.2f, ChoirHymnLate = 0.15f;
        public const float ChoirSpecialEvery = 6.5f, ChoirBothEvery = 8f, ChoirSurviveSeconds = 9f, ChoirSecondCast = 1.2f, ChoirFormSeconds = 2.4f;
        public const float ChoirBoltSpeed = 14f, ChoirBoltRange = 24f, ChoirBoltHit = 0.6f, ChoirCurse = 8f, ChoirVolleyRecover = 0.9f, ChoirFarSpread = 9f;
        public const float ChoirVoiceRadius = 8f, ChoirVoiceHit = 0.35f, ChoirVoiceSpeed = 7f, ChoirVoiceSpin = 15f;
        public const float ChoirRingRadius = 13f, ChoirRingSpeed = 6f, ChoirRingHit = 0.4f, ChoirRingGap = 50f, ChoirRingStep = 45f, ChoirRingStop = 2.5f;
        public const int ChoirVolleyLanes = 5, ChoirFarLanes = 3, ChoirVoiceArms = 8, ChoirRingCount = 40, ChoirBar = 4;
        private const float ChoirMinBeat = 0.25f, ChoirVoiceHold = 6f;
        private static readonly Color ChoirVerse = new Color(0.8f, 0.35f, 1f);

        private ChoirPart choirPart;
        private bool choirHymnNext, choirClock;
        private float choirBeat = ChoirOvertureBeat, choirBeatStart, choirNextBar, choirRampFrom = -1f, choirRingYaw, choirSilenceAt = -1f, choirVolleyAt = -1f;
        private int choirBar, choirLastString = -1;
        private Vector3 choirVolleyOrigin;
        private readonly List<Vector3> choirLanes = new List<Vector3>();
        private readonly List<(float when, bool second)> choirVerses = new List<(float, bool)>();
        private readonly List<(Vector3 at, float when)> choirHymns = new List<(Vector3, float)>();
        private readonly List<EnemyBrain> choirVoices = new List<EnemyBrain>();
        private Vector3[] choirVoiceSpots = System.Array.Empty<Vector3>();
        private readonly List<Pattern> choirVoicePatterns = new List<Pattern>();
        private readonly List<int> choirEligible = new List<int>();

        private Coroutine choirTicker;
        private float choirClientBeat;
        private double choirClientStart, choirClientLastTick = double.MinValue;
        private Transform choirHalo;

        public float ChoirBeat => choirBeat;
        public float ChoirBeatStart => choirBeatStart;
        public int ChoirHymnsLanded { get; private set; }
        public float ChoirLastBeatError { get; private set; } = -1f;
        public int ChoirRequiemRings { get; private set; }

        public int ChoirVoices
        {
            get
            {
                int n = 0;
                foreach (var v in choirVoices) if (ChoirSinging(v)) n++;
                return n;
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            nextSpecial = Time.time + 5f;
            choirBeatStart = Time.time;
            choirNextBar = Time.time;
        }

        protected override void DressRig(HumanoidRig rig) => BossArt.Choirmaster(rig);

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            BossArt.SingAlone(rig, form >= 1);
            if (form < 1) return;
            rig.GlowColor = ChoirVerse * 1.6f;
            rig.RefreshGlow();
            if (health != null) HitZones.Forget(health);
        }

        protected override void BuildKit(byte form)
        {
            var steps = new List<ComboStep> { ChoirLash(0.65f) };
            var second = ChoirLash(0.5f);
            second.Far = new[] { ChoirFarVolley() };
            second.FarAt = 5.5f;
            steps.Add(second);
            steps.Add(Cut(RigAction.Backhand, RigAction.Backhand, 0.5f, 140f, 3.6f, 1.0f));
            if (form >= 1)
            {
                steps.Add(ChoirDownbeatStep());
                Kit.Add(new ComboString { Steps = steps.ToArray(), Weight = 0.6f, MinRange = 0f, MaxRange = 5f, Punish = 1.4f, RecoverPose = RigAction.Recover });
            }
            else Kit.Add(new ComboString { Steps = steps.ToArray(), Weight = 0.6f, MinRange = 0f, MaxRange = 5f, Recover = 1.0f, RecoverPose = RigAction.Recover });
            Kit.Add(new ComboString { Steps = new[] { ChoirDownbeatStep() }, Weight = 0.4f, MinRange = 0f, MaxRange = 3.5f, Punish = 1.4f, RecoverPose = RigAction.Recover });
        }

        private static ComboStep ChoirLash(float windup) => Lane(RigAction.Lash, RigAction.Lash, windup, 5f, 1.2f, 0.9f);

        private static ComboStep ChoirDownbeatStep() => Area(RigAction.WindHeavy, RigAction.Plant, 0.7f, 3.5f, 0f, 1.3f, 0.5f);

        private ComboStep ChoirFarVolley()
        {
            var far = Cut(RigAction.Point, RigAction.Hurl, 0.65f, ChoirFarSpread * (ChoirFarLanes + 1), ChoirBoltRange * 0.6f, 0f);
            far.Track = true;
            far.OnRelease = (_, dir) => ChoirFarRelease(dir);
            return far;
        }

        private void ChoirFarRelease(Vector3 dir)
        {
            var origin = transform.position + Vector3.up * 2.4f + dir * 0.8f;
            var aim = target != null ? AimDir(origin, ChoirBoltSpeed) : dir;
            for (int i = 0; i < ChoirFarLanes; i++)
                ChoirBolt(origin, Quaternion.AngleAxis((i - (ChoirFarLanes - 1) / 2f) * ChoirFarSpread, Vector3.up) * aim);
        }

        protected override void OnPhaseGate(int index)
        {
            ChoirDropCues();
            if (index == 0)
            {
                ChoirRetempo(ChoirSingsBeat);
                choirPart = ChoirPart.Sings;
                Survive("The Choir Sings", "Sing, my choir. SING!", null, ChoirSurviveSeconds, () => nextSpecial = Time.time + 2f);
                PlayActionRpc(RigAction.Conduct, ChoirBar * choirBeat);
                float spiral = ChoirSurviveSeconds - Tell(1f);
                for (int e = 0; e < 2; e++)
                    StartPattern(new Pattern
                    {
                        Arms = 3, Interval = 0.13f, IntervalEnd = 0.1f, Speed = 11f, Spin = e == 0 ? 12f : -12f, Damage = Hit(0.35f), Kind = ProjectileKind.ShadowBolt,
                        Duration = spiral, AimedEvery = e == 0 ? 1.6f : 0f, Range = 26f, WarnSeconds = 1f, Origin = Orbit(3f, e == 0 ? 35f : -35f, e * 180f, 1.6f),
                    });
                return;
            }
            if (index == 1)
            {
                ChoirRetempo(ChoirSecondBeat);
                choirPart = ChoirPart.SecondChoir;
                Transition("The Second Choir", "Sing for me. Sing!", ChoirSecondCast, ChoirVoicesSing, RigAction.Summon);
                ChoirRaiseVoices();
                return;
            }
            HintFeedRpc(ChoirSecondHint);
            foreach (var p in choirVoicePatterns) StopPattern(p);
            choirVoicePatterns.Clear();
            choirSilenceAt = Time.time + 0.6f * ChoirFormSeconds;
            ChoirRetempo(ChoirCrescendoBeat);
            ChangeForm("Crescendo", "Alone, then. A solo.", 1, ChoirFormSeconds, () =>
            {
                choirPart = ChoirPart.Crescendo;
                choirRampFrom = Time.time;
                choirRingYaw = target != null ? YawOf(target.transform.position - transform.position) : YawOf(transform.forward);
                nextSpecial = Time.time + 3f;
            });
        }

        private void ChoirRaiseVoices()
        {
            choirVoices.Clear();
            int count = scaledPlayers > 1 ? 4 : 3;
            var centre = transform.position;
            float radius = ChoirVoiceRadius;
            if (ArenaBounds(out var room, out var size))
            {
                centre = room;
                radius = Mathf.Min(ChoirVoiceRadius, Mathf.Min(size.x, size.y) / 2f - 1.5f);
            }
            var spots = new Vector3[count];
            for (int i = 0; i < count; i++)
                spots[i] = centre + Quaternion.Euler(0f, i * 360f / count, 0f) * Vector3.forward * Mathf.Max(3f, radius);
            choirVoiceSpots = spots;
            choirVoices.AddRange(SummonAt(guardPrefab != null ? guardPrefab : minionPrefab, spots, ChoirSecondCast));
            ChoirHoldVoices();
        }

        private void ChoirHoldVoices()
        {
            for (int i = 0; i < choirVoices.Count && i < choirVoiceSpots.Length; i++)
                if (ChoirSinging(choirVoices[i])) choirVoices[i].ServerAnchor(choirVoiceSpots[i], ChoirVoiceHold, false);
        }

        private void ChoirVoicesSing()
        {
            choirVoicePatterns.Clear();
            float lead = ChoirNextBeat(Time.time) - Time.time;
            float tell = Mathf.Max(0.01f, Tell(1f));
            for (int i = 0; i < choirVoices.Count; i++)
            {
                var v = choirVoices[i];
                if (!ChoirSinging(v)) continue;
                choirVoicePatterns.Add(StartPattern(new Pattern
                {
                    Arms = ChoirVoiceArms, Interval = 2f * choirBeat, StartDelay = (lead + i * choirBeat) / tell, Spin = ChoirVoiceSpin, Speed = ChoirVoiceSpeed,
                    Damage = Hit(ChoirVoiceHit), Kind = ProjectileKind.ShadowBolt, Persistent = true, Duration = float.PositiveInfinity, Range = 26f,
                    Origin = _ => v != null ? v.transform.position + Vector3.up * 1.5f : transform.position + Vector3.up * 1.3f,
                    Alive = () => ChoirSinging(v),
                }));
            }
        }

        private static bool ChoirSinging(EnemyBrain v) => v != null && v.IsSpawned && !v.IsDead;

        private void ChoirSilence()
        {
            choirSilenceAt = -1f;
            foreach (var v in choirVoices)
                if (ChoirSinging(v) && v.TryGetComponent<Health>(out var h)) h.ServerDamage(KillDamage, transform.position, NetworkObjectId);
            choirVoices.Clear();
        }

        public bool ServerDebugChoirVoice()
        {
            if (!IsServer) return false;
            foreach (var v in choirVoices)
            {
                if (!ChoirSinging(v) || !v.TryGetComponent<Health>(out var h)) continue;
                h.ServerDamage(KillDamage, transform.position, NetworkObjectId);
                return true;
            }
            return false;
        }

        protected override void BeginAttack()
        {
            if (target == null || Kit.Count == 0 || ComboRunning)
            {
                base.BeginAttack();
                return;
            }
            int pick = ChoirPick(FlatDistance(target.transform.position));
            if (pick < 0 || !StartCombo(ChoirOnBeat(Kit[pick]))) base.BeginAttack();
        }

        private int ChoirPick(float dist)
        {
            choirEligible.Clear();
            float total = 0f;
            for (int i = 0; i < Kit.Count; i++)
            {
                var s = Kit[i];
                if (s.Weight <= 0f || dist < s.MinRange || dist > s.MaxRange || (i == choirLastString && Kit.Count > 1)) continue;
                choirEligible.Add(i);
                total += s.Weight;
            }
            if (choirEligible.Count == 0)
            {
                if (choirLastString < 0 || choirLastString >= Kit.Count) return -1;
                var last = Kit[choirLastString];
                return dist >= last.MinRange && dist <= last.MaxRange ? choirLastString : -1;
            }
            float roll = Random.value * total;
            foreach (int i in choirEligible)
            {
                roll -= Kit[i].Weight;
                if (roll > 0f) continue;
                choirLastString = i;
                return i;
            }
            choirLastString = choirEligible[choirEligible.Count - 1];
            return choirLastString;
        }

        private ComboString ChoirOnBeat(in ComboString s)
        {
            var on = s;
            var steps = (ComboStep[])s.Steps.Clone();
            float scale = Mathf.Max(0.01f, Tell(1f) * Pace);
            float t = Time.time;
            for (int i = 0; i < steps.Length; i++)
            {
                var st = steps[i];
                if (st.Far != null && st.Far.Length > 0)
                {
                    var far = (ComboStep[])st.Far.Clone();
                    float ft = t;
                    for (int f = 0; f < far.Length; f++) ft = ChoirQuantise(ref far[f], ft, 0f, scale);
                    st.Far = far;
                }
                t = ChoirQuantise(ref st, t, i == 0 ? ChoirOffscreen() : 0f, scale);
                steps[i] = st;
            }
            on.Steps = steps;
            return on;
        }

        private float ChoirQuantise(ref ComboStep st, float start, float grace, float scale)
        {
            float windup = Mathf.Max(MinWindup, st.Windup * scale);
            float release = ChoirNextBeat(start + grace + windup + st.Hold, st.Hit == RigAction.Plant ? ChoirBar : 1);
            st.Windup = (release - st.Hold - grace - start) / scale;
            return release + (st.Lunge > 0f ? ComboLunge : 0f) + ComboGap;
        }

        private float ChoirOffscreen()
        {
            if (target == null) return 0f;
            var to = transform.position - target.transform.position;
            to.y = 0f;
            var facing = target.transform.forward;
            facing.y = 0f;
            return to.sqrMagnitude < 0.01f || facing.sqrMagnitude < 0.01f || Vector3.Angle(facing, to) <= OffscreenAngle ? 0f : OffscreenExtra;
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget) => ChordSpecial(distanceToTarget) || ChoirSpecial();

        private bool ChoirSpecial()
        {
            if (choirVolleyAt > 0f || ComboRunning || InSurvival || Time.time < nextSpecial || target == null) return false;
            switch (choirPart)
            {
                case ChoirPart.Crescendo:
                    ChoirQueueHymn(false);
                    ChoirBeginVolley();
                    nextSpecial = Time.time + ChoirBothEvery;
                    return true;
                case ChoirPart.SecondChoir:
                    ChoirBeginVolley();
                    nextSpecial = Time.time + ChoirSpecialEvery;
                    return true;
                default:
                    if (choirHymnNext) ChoirQueueHymn(true);
                    else ChoirBeginVolley();
                    choirHymnNext = !choirHymnNext;
                    nextSpecial = Time.time + ChoirSpecialEvery;
                    return true;
            }
        }

        public bool ServerDebugSecond()
        {
            if (target == null) target = PickTarget();
            ChoirQueueHymn(true);
            return true;
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead && ChoirUpdate()) return;
            base.Update();
        }

        private bool ChoirUpdate()
        {
            if (!choirClock && !Dormant && !InEntrance) ChoirStartClock();
            ChoirTickBar();
            ChoirTickVerses();
            ChoirResolveHymns();
            if (choirSilenceAt > 0f && Time.time >= choirSilenceAt) ChoirSilence();
            if (choirVolleyAt <= 0f) return false;
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            if (Time.time >= choirVolleyAt) ChoirReleaseVolley();
            return true;
        }

        public override void ServerStun(float seconds)
        {
            choirVolleyAt = -1f;
            base.ServerStun(Mathf.Min(seconds, StunCap));
        }

        protected override void OnBroken() => ChoirDropCues();

        private void ChoirDropCues()
        {
            choirVolleyAt = -1f;
            choirVerses.Clear();
        }

        private float ChoirNextBeat(float after, int every = 1)
        {
            int step = every == 1 && choirBeat < ChoirHalfTime ? 2 : every;
            float span = choirBeat * step;
            return choirBeatStart + Mathf.Ceil((after - choirBeatStart) / span - 0.0001f) * span;
        }

        private float ChoirBarBeat(float after, int beatInBar)
        {
            float bar = choirBeat * ChoirBar;
            float first = choirBeatStart + beatInBar * choirBeat;
            return first + Mathf.Ceil((after - first) / bar - 0.0001f) * bar;
        }

        private void ChoirStartClock()
        {
            choirClock = true;
            choirBeatStart = Time.time;
            choirNextBar = Time.time;
        }

        private void ChoirRetempo(float beat)
        {
            float at = ChoirNextBeat(Time.time);
            choirBeat = Mathf.Max(ChoirMinBeat, beat);
            choirBeatStart = at;
            choirNextBar = at;
            if (choirClock) ChoirSendBeat();
        }

        private void ChoirSendBeat()
        {
            if (IsServer && IsSpawned) ChoirBeatRpc(choirBeat, NetworkManager.ServerTime.Time + (choirBeatStart - Time.time));
        }

        private void ChoirTickBar()
        {
            if (!choirClock || Time.time < choirNextBar) return;
            float barAt = choirNextBar;
            float bar = choirBeat * ChoirBar;
            while (choirNextBar <= Time.time)
            {
                barAt = choirNextBar;
                choirNextBar += bar;
                choirBar++;
            }
            if (choirPart == ChoirPart.Crescendo && choirRampFrom >= 0f)
            {
                choirBeat = Mathf.Lerp(ChoirCrescendoBeat, ChoirFinalBeat, (Time.time - choirRampFrom) / ChoirRampSeconds);
                choirBeatStart = barAt;
                choirNextBar = barAt + choirBeat * ChoirBar;
            }
            ChoirSendBeat();
            switch (choirPart)
            {
                case ChoirPart.Sings:
                    if (InSurvival) PlayActionRpc(RigAction.Conduct, choirBeat * ChoirBar);
                    break;
                case ChoirPart.SecondChoir:
                    if (choirBar % 2 == 0 && !Immune) choirVerses.Add((barAt + (ChoirBar + 3) * choirBeat, false));
                    ChoirHoldVoices();
                    break;
                case ChoirPart.Crescendo:
                    if (choirRampFrom >= 0f && !Broken.Value && !Immune && !Punished) ChoirRequiem();
                    break;
            }
        }

        private void ChoirRequiem()
        {
            var centre = transform.position;
            float travel = (ChoirRingRadius - ChoirRingStop) / ChoirRingSpeed;
            FireInwardRing(centre + Vector3.up * 1.1f, ChoirRingRadius, ChoirRingCount, ChoirRingSpeed, Hit(ChoirRingHit), ProjectileKind.ShadowBolt, choirRingYaw, ChoirRingGap, ChoirRingStop);
            SafeConeRpc(centre, Quaternion.Euler(0f, choirRingYaw, 0f) * Vector3.forward, ChoirRingGap, ChoirRingRadius, travel);
            if (!ComboRunning && !attacking && choirVolleyAt <= 0f) PlayActionRpc(RigAction.Conduct, choirBeat * ChoirBar);
            ChoirCueRpc(2);
            choirRingYaw = Mathf.Repeat(choirRingYaw + ChoirRingStep, 360f);
            ChoirRequiemRings++;
        }

        private void ChoirQueueHymn(bool secondVerse)
        {
            float first = ChoirBarBeat(Time.time + Tell(ChoirHymnWindup), 3);
            choirVerses.Add((first, false));
            if (secondVerse) choirVerses.Add((first + 2f * choirBeat, true));
            SecondMoves++;
        }

        private void ChoirTickVerses()
        {
            float tell = Tell(ChoirHymnWindup);
            for (int i = choirVerses.Count - 1; i >= 0; i--)
            {
                var (when, second) = choirVerses[i];
                if (Time.time < when - tell) continue;
                choirVerses.RemoveAt(i);
                if (Time.time > when - tell + ChoirHymnLate) when = ChoirBarBeat(Time.time + tell, 3);
                ChoirSingVerse(when, second);
            }
        }

        private void ChoirSingVerse(float when, bool second)
        {
            float lead = when - Time.time;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                var at = PredictedFeet(p, lead);
                choirHymns.Add((at, when));
                TintedCircleRpc(at, ChoirHymnRadius, lead, Telegraph.Madness);
            }
            if (!ComboRunning && !attacking && choirVolleyAt <= 0f && !Immune) PlayActionRpc(RigAction.Channel, Mathf.Min(1f, lead));
            ChoirCueRpc((byte)(second ? 3 : 1));
        }

        private void ChoirResolveHymns()
        {
            for (int i = choirHymns.Count - 1; i >= 0; i--)
            {
                var (at, when) = choirHymns[i];
                if (Time.time < when) continue;
                choirHymns.RemoveAt(i);
                ChoirHymnFxRpc(at);
                if (Time.time - when > ChoirHymnLate) continue;
                ChoirHymnsLanded++;
                float off = Mathf.Repeat(Time.time - choirBeatStart, choirBeat);
                ChoirLastBeatError = Mathf.Min(off, choirBeat - off);
                foreach (var v in CombatQuery.Circle(at, ChoirHymnRadius, Team.Players))
                {
                    v.ServerDamage(Hit(ChoirHymnHit), at + Vector3.up, NetworkObjectId);
                    if (v.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerMania(ChoirMania);
                }
            }
        }

        private void ChoirBeginVolley()
        {
            var flat = target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
            choirVolleyOrigin = transform.position + Vector3.up * 2.4f + transform.forward * 0.8f;
            var aim = AimDir(choirVolleyOrigin, ChoirBoltSpeed);
            float release = ChoirNextBeat(Time.time + Tell(VolleyTell));
            float tell = release - Time.time;
            var ground = new Vector3(choirVolleyOrigin.x, transform.position.y + 0.05f, choirVolleyOrigin.z);
            choirLanes.Clear();
            for (int i = 0; i < ChoirVolleyLanes; i++)
            {
                var dir = Quaternion.AngleAxis((i - (ChoirVolleyLanes - 1) / 2f) * VolleySpread, Vector3.up) * aim;
                choirLanes.Add(dir);
                var lane = new Vector3(dir.x, 0f, dir.z).normalized;
                FreeLineTelegraphRpc(ground, lane, Mathf.Min(ChoirBoltRange, LanceReach(ground, lane)), VolleyLaneWidth, tell);
            }
            choirVolleyAt = release;
            busyUntil = release + ChoirVolleyRecover;
            PlayHeldRpc(RigAction.Point, 0.6f, 0.5f, Mathf.Max(0f, tell - 0.6f));
            ChoirCueRpc(0);
        }

        private void ChoirReleaseVolley()
        {
            choirVolleyAt = -1f;
            PlayActionRpc(RigAction.Hurl, 0.5f);
            busyUntil = Time.time + ChoirVolleyRecover;
            foreach (var dir in choirLanes) ChoirBolt(choirVolleyOrigin, dir);
        }

        private void ChoirBolt(Vector3 origin, Vector3 dir)
        {
            float dmg = Hit(ChoirBoltHit);
            Arrows.ServerFire(origin, dir, dmg, Team.Players, NetworkObjectId, ChoirBoltSpeed, h =>
            {
                h.ServerDamage(dmg, origin, NetworkObjectId);
                if (h.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerCurse(ChoirCurse, NetworkObjectId);
            }, false, ChoirBoltRange);
            VolleyFxRpc(origin, dir, (byte)ProjectileKind.ShadowBolt, ChoirBoltSpeed, ChoirBoltRange);
        }

        private bool ChordSpecial(float distanceToTarget)
        {
            if (chordNext < 0f) chordNext = Time.time + ChordFirst;
            if (World.DungeonDirector.TestMode || Time.time < chordNext || distanceToTarget > ChordFrom) return false;
            if (ComboRunning || InSurvival || Punished || Broken.Value || HoldsGround) return false;
            return CastChord();
        }

        public bool ServerDebugChord()
        {
            if (!IsServer || IsDead) return false;
            if (target == null) target = PickTarget();
            AbortCombo();
            return CastChord();
        }

        private bool CastChord()
        {
            if (target == null || ZonesActive) return false;
            var me = transform.position;
            var to = target.transform.position - me;
            to.y = 0f;
            var dir = to.sqrMagnitude < 0.01f ? transform.forward : to.normalized;
            float half = 180f - ChordSafe * 0.5f, side = (ChordSafe + half) * 0.5f;
            bool cast = CastZones("DISSONANT CHORD", ChordTint, 1f, Ailment.Dazed, RigAction.Conduct, ChordLead, (show, start) =>
            {
                for (int k = -1; k <= 1; k += 2)
                    AddZone(show, start, ZoneShape.Cone, me, Quaternion.Euler(0f, k * side, 0f) * dir, ChordRadius, 0f, half);
                AddZone(show, start, ZoneShape.Cone, me, dir, ChordRadius, 0f, ChordSafe, true);
            });
            if (!cast) return false;
            Chords++;
            chordNext = Time.time + ChordEvery / Cadence;
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HintFeedRpc(string words) => UI.GameHud.Feed(words, new Color(1f, 0.82f, 0.5f));

        [Rpc(SendTo.ClientsAndHost)]
        private void VolleyFxRpc(Vector3 origin, Vector3 dir, byte kind, float speed, float range) =>
            Arrows.SpawnVisual(origin, dir, (ProjectileKind)kind, speed, range);

        private Vector3 ChoirHaloPoint()
        {
            if (choirHalo == null && Rig != null && Rig.Head != null) choirHalo = Rig.Head.Find(BossArt.CandleHalo);
            return choirHalo != null ? choirHalo.position : transform.position + Vector3.up * (health != null ? health.CenterHeight * 2f : 4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChoirBeatRpc(float beat, double start)
        {
            choirClientBeat = Mathf.Max(ChoirMinBeat, beat);
            choirClientStart = start;
            if (choirTicker == null) choirTicker = StartCoroutine(ChoirTick());
        }

        private IEnumerator ChoirTick()
        {
            long last = long.MinValue;
            double origin = choirClientStart;
            while (IsSpawned && !IsDead)
            {
                if (origin != choirClientStart)
                {
                    origin = choirClientStart;
                    last = long.MinValue;
                }
                double now = NetworkManager.ServerTime.Time;
                long n = (long)System.Math.Floor((now - origin) / choirClientBeat);
                if (n >= 0 && n != last)
                {
                    last = n;
                    if (now - choirClientLastTick > choirClientBeat * 0.6f)
                    {
                        choirClientLastTick = now;
                        ChoirBeatFx(n % ChoirBar == 0);
                    }
                }
                yield return null;
            }
            choirTicker = null;
        }

        private void ChoirBeatFx(bool bar)
        {
            var at = ChoirHaloPoint();
            if (!bar)
            {
                Sfx.Play(Sound.Toll, at, 0.25f, 2f);
                return;
            }
            Sfx.Play(Sound.Toll, at, 0.6f, 1f);
            Vfx.Flash(at, ChoirVerse, 1.5f, 5f, 0.25f);
            Vfx.Embers(at, 6, ChoirVerse, 1.5f, 0.04f, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChoirCueRpc(byte kind)
        {
            var halo = ChoirHaloPoint();
            switch (kind)
            {
                case 0:
                    Sfx.Play(Sound.Whisper, transform.position + Vector3.up * 2.4f + transform.forward, 0.9f, 1.3f);
                    Vfx.Embers(transform.position + Vector3.up * 2.4f + transform.forward, 10, ChoirVerse, 2f, 0.05f, 0.6f);
                    break;
                case 2:
                    Sfx.Play(Sound.Toll, halo, 0.8f, 0.7f);
                    Vfx.Ring(Vfx.Floor(transform.position) + Vector3.up * 0.05f, ChoirRingStop, ChoirVerse, 0.5f);
                    break;
                default:
                    Sfx.Play(Sound.Revive, halo, 0.8f, kind == 3 ? 0.55f : 0.42f);
                    Vfx.Flash(halo, ChoirVerse, 2f, 6f, 0.35f);
                    Vfx.Embers(halo, 14, ChoirVerse, 2.5f, 0.05f, 0.8f);
                    if (kind == 3) UI.GameHud.ShowCombo(transform.position + Vector3.up * 4.6f, "SECOND VERSE", ChoirVerse);
                    break;
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChoirHymnFxRpc(Vector3 at)
        {
            Sfx.Play(Sound.Toll, at + Vector3.up, 0.7f, 1.4f);
            Vfx.Ring(at, ChoirHymnRadius, ChoirVerse, 0.4f);
            Vfx.Embers(at, 16, ChoirVerse, 3f, 0.06f, 0.9f);
        }
    }
}
