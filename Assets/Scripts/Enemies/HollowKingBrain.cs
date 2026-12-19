using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public class HollowKingBrain : BossBrain
    {
        private enum Reign : byte { Court, Audience, Judgement, LastCrown }

        public const float DecreeRadius = 9f, CourtDecreeEvery = 18f, JudgementDecreeEvery = 15f, LastCrownDecreeEvery = 12f;
        public const float JudgementEvery = 17f, JudgeRadius = 3.4f, JudgeDamage = 130f;
        public const int ChainLinks = 3;
        public const float ChainSpacing = 1f, ChainTell = 1.7f, ChainHit = 1.2f;
        public const float AudienceSeconds = 12f, AudienceDecreeEvery = 3.5f, CoverRing = 7f;
        public const float CrownEvery = 13f, CrownSeconds = 4f, CrownWarn = 0.8f, AudienceCrownWarn = 1f, CrownHit = 0.35f;
        public const int HaloArmsStart = 3, HaloArmsEnd = 6;
        public const float HaloRamp = 60f, HaloHit = 0.3f, HaloRadius = 1.6f, HaloOrbit = 120f, HaloSpin = 120f;
        public const float SweepMin = 4f, SweepMax = 8f, SweepRun = 6f, SweepSpeed = 16f, SweepTell = 0.7f, SweepWidth = 2.4f, SweepCooldown = 7f;
        public const float SlamHit = 1.6f, RendGap = 40f, RendRing = 8f;
        public const int RendBolts = 14;

        private static readonly float[] ReignGates = { 0.75f, 0.5f, 0.25f };
        private static readonly Color Cold = new Color(0.45f, 0.78f, 1f);
        private const string HaloName = "KingHalo";

        public override string DisplayName => "Ossric, the Hollow King";
        public override string Epithet => "Sovereign of the Empty Throne";
        public override string LastWords => "The morning... was it always this cold? Take the crown. It was never mine.";
        public override Progression.Deeds.Deed Deed => Progression.Deeds.Deed.HollowKing;
        public override string Hint => "Obey the decree.";
        protected override byte EntranceStyle => 3;
        protected override float[] PhaseGates => ReignGates;
        private static readonly BossTactics HollowKingTactics = new BossTactics { Move = MoveStyle.Strafe, MoveEvery = 12f, Role = RoleKind.Intercept, RoleName = "TITHES", RoleEvery = 28f, RoleHit = 0.8f, RoleAilment = Deepbound.Player.Ailment.Cursed, AilmentSeconds = 4f, Gimmick = GimmickKind.TileSequence, GimmickName = "THE THRONE FLOOR", GimmickGate = 1, GimmickEvery = 32f, GimmickHit = 1f, GimmickAilment = Deepbound.Player.Ailment.Sundered, Tint = new Color(1f, 0.8f, 0.3f) };
        protected override BossTactics Tactics => HollowKingTactics;
        protected override string DesperationName => "THE CROWN SPLITS";
        protected override string DesperationLine => "My crown. My blades. Close upon them.";
        public const int DesperationArms = 3, DesperationSteps = 7;
        public const float DesperationOuter = 13f, DesperationInner = 4.4f, DesperationTwist = 24f, DesperationBeat = 0.3f, DesperationBlade = 1.6f, DesperationShow = 1.8f, DesperationSafe = 2.2f;

        protected override bool BeginDesperation() => CastZones(DesperationName, new Color(0.55f, 0.8f, 1f), DesperationHit, Ailment.Cursed, RigAction.Cataclysm, DesperationLead, (show, start) =>
        {
            var me = transform.position;
            float yaw = Random.Range(0f, 360f);
            for (int step = 0; step < DesperationSteps; step++)
            {
                float r = Mathf.Lerp(DesperationOuter, DesperationInner, step / (DesperationSteps - 1f));
                float at = start + step * DesperationBeat;
                for (int arm = 0; arm < DesperationArms; arm++)
                {
                    var spot = me + Quaternion.Euler(0f, yaw + arm * 360f / DesperationArms + step * DesperationTwist, 0f) * Vector3.forward * r;
                    AddZone(Mathf.Max(show, at - DesperationShow), at, ZoneShape.Circle, spot, Vector3.forward, DesperationBlade);
                }
            }
            AddZone(show, start + (DesperationSteps - 1) * DesperationBeat, ZoneShape.Circle, me, Vector3.forward, DesperationSafe, 0f, 0f, true);
        });
        protected override ProjectileKind? QuickKind => null;
        protected override bool Hunts => false;
        protected override bool LanceFans => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override float FuryAfter => 330f;

        public int Kingsweeps { get; private set; }
        public int CrownRends { get; private set; }
        public int CrownsOfBlades { get; private set; }
        public int JudgementsCast { get; private set; }
        public int JudgementChains { get; private set; }
        public int KingVolleys { get; private set; }
        public int HushBreaches { get; private set; }
        public int HaloArms => halo != null ? halo.Arms : 0;
        public int CoverStanding => cover.FindAll(b => b != null && b.IsSpawned).Count;

        private Reign reign = Reign.Court;
        private float nextDecree, nextJudgement, nextCrown, nextSweep;
        private Decree nextDecreeKind = Decree.BeStill;
        private float tollAt = -1f;
        private bool startingPattern;

        private PlayerLife judged;
        private float judgeTelegraphAt = -1f, judgeAt = -1f;
        private Vector3 judgeSpot;

        private Health chainTarget;
        private int chainLeft;
        private float nextLink;
        private readonly List<(Vector3 At, float Falls)> columns = new List<(Vector3, float)>();

        private float audienceEnd = -1f, nextAudienceDecree, crownStartAt = -1f;
        private Decree audienceKind;
        private Pattern audienceCrown, halo;
        private float haloSince;
        private readonly List<World.Breakable> cover = new List<World.Breakable>();

        private ComboString sweepStrike;
        private float rendGapYaw;

        protected override void DressRig(HumanoidRig rig) => GuardianKit.HollowKing(rig);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Rig.StrideLength = 2.4f;
            nextJudgement = Time.time + 8f;
            nextDecree = Time.time + 12f;
        }

        protected override void BuildKit(byte form)
        {
            if (form >= 1)
            {
                var third = Cut(RigAction.Windup, RigAction.Swing, 0.55f, 140f, 4f, 0.9f);
                third.OnRelease = (_, _) => MarkRendGap();
                var flare = Cut(RigAction.Cast, RigAction.Conduct, 0.6f, RendGap, 0.5f, 0f);
                flare.OnRelease = (origin, _) => FireRendRing(origin);
                Kit.Add(new ComboString
                {
                    Steps = new[] { Cut(RigAction.Windup, RigAction.Swing, 0.65f, 170f, 4f, 1f), Cut(RigAction.Backhand, RigAction.Backhand, 0.5f, 140f, 4f, 0.9f), third, flare },
                    Weight = 0.5f, MinRange = 0f, MaxRange = 4f, Punish = 1.4f, RecoverPose = RigAction.Kneel,
                });
            }
            else
            {
                var thrust = Lane(RigAction.Thrust, RigAction.Thrust, 0.6f, 6f, 1.4f, 1.1f, 3f);
                thrust.FarAt = 5f;
                thrust.Far = new[] { Lane(RigAction.WindSweep, RigAction.Charge, 0.6f, SweepRun, SweepWidth, 0.9f, 5f), Cut(RigAction.WindSweep, RigAction.SweepStrike, 0.3f, 140f, 4.4f, 1.1f) };
                Kit.Add(new ComboString
                {
                    Steps = new[] { Cut(RigAction.Windup, RigAction.Swing, 0.7f, 170f, 4f, 1f), thrust },
                    Weight = 0.5f, MinRange = 0f, MaxRange = 4f, Recover = 1.2f, RecoverPose = RigAction.Recover,
                });
            }
            var slam = Area(RigAction.WindHeavy, RigAction.Slam, 1.3f, 6.5f, 0f, SlamHit, 0.4f);
            slam.HoldAt = 0.8f;
            slam.Knock = 12f;
            Kit.Add(new ComboString { Steps = new[] { slam }, Weight = 0.25f, MinRange = 0f, MaxRange = 6f, Punish = 1.5f, RecoverPose = RigAction.Kneel });
            sweepStrike = new ComboString { Steps = new[] { Cut(RigAction.WindSweep, RigAction.SweepStrike, 0.3f, 140f, 4.4f, 1.1f) }, Weight = 0f, Punish = 1f, RecoverPose = RigAction.Plant };
        }

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            if (form < 1 || rig.Head == null || rig.Torso == null || rig.Torso.Find(HaloName) != null) return;
            foreach (Transform part in rig.Head)
                if (part.name.StartsWith("Crown") || part.name.StartsWith("Gem")) part.gameObject.SetActive(false);
            var hollow = rig.Torso.Find("Hollow");
            if (hollow != null && hollow.TryGetComponent<Renderer>(out var heart)) ArtLibrary.Tint(heart, Cold * 1.6f);

            var ring = MeshKit.Pivot(rig.Torso, HaloName, new Vector3(0f, 1.2f, 0f));
            ring.gameObject.AddComponent<Spin>().DegreesPerSecond = HaloSpin;
            ArtLibrary.Tint(MeshKit.Part(ring, "HaloBand", MeshKit.Lathe("kingHalo", new[] { new Vector2(0.3f, 0f), new Vector2(0.34f, 0.03f), new Vector2(0.3f, 0.06f) }, 18, false), Mat.Gold, Vector3.zero).GetComponent<Renderer>(), new Color(0.82f, 0.62f, 0.25f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                var arm = MeshKit.Pivot(ring, "HaloBlade" + i, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.03f, 0.42f), new Vector3(0f, a, -25f));
                ArtLibrary.Tint(MeshKit.Part(arm, "Blade", MeshKit.Box(new Vector3(0.04f, 0.34f, 0.012f)), Mat.Steel, new Vector3(0f, 0.12f, 0f)).GetComponent<Renderer>(), new Color(0.7f, 0.74f, 0.8f));
                ArtLibrary.Tint(MeshKit.Part(arm, "Edge", MeshKit.Box(new Vector3(0.012f, 0.3f, 0.016f)), Mat.Glow, new Vector3(0.022f, 0.12f, 0f)).GetComponent<Renderer>(), Cold * 1.6f);
                ArtLibrary.Tint(MeshKit.Part(arm, "Hilt", MeshKit.Box(new Vector3(0.1f, 0.025f, 0.025f)), Mat.Gold, new Vector3(0f, -0.06f, 0f)).GetComponent<Renderer>(), new Color(0.82f, 0.62f, 0.25f));
            }
            rig.GlowColor = Cold * 1.6f;
            rig.RefreshGlow();
            if (health != null) HitZones.Forget(health);
        }

        protected override void OnPhaseGate(int index)
        {
            switch (index)
            {
                case 0:
                    Transition("Audience", "You stand before the throne. Kneel.", 1.8f, BeginAudience, RigAction.Roar);
                    break;
                case 1:
                    Transition("Crown's Judgement", "Traitors. All of you. The crown will judge you.", 1.4f, () =>
                    {
                        reign = Reign.Judgement;
                        nextDecree = Time.time + 5f;
                        nextJudgement = Time.time + 3f;
                        nextCrown = Time.time + 8f;
                    }, RigAction.Roar);
                    break;
                default:
                    ChangeForm("The Last Crown", "I was a king before your gods were born!", 1, 2.8f, BeginLastCrown);
                    break;
            }
        }

        protected override void LateUpdate()
        {
            if (IsServer && IsSpawned && !IsDead)
            {
                TickHush();
                TickJudgement();
                TickChain();
                TickAudience();
                TickHalo();
                TickSchedule();
            }
            base.LateUpdate();
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (distanceToTarget >= SweepMin && distanceToTarget <= SweepMax && Time.time >= nextSweep && Kingsweep()) return true;
            return base.ChooseSpecialAttack(distanceToTarget);
        }

        public override void ServerStun(float seconds)
        {
            chainLeft = 0;
            base.ServerStun(Mathf.Min(seconds, 0.5f));
        }

        protected override void ClearForDesperation()
        {
            base.ClearForDesperation();
            CancelDecree();
            tollAt = -1f;
            chainLeft = 0;
            judgeTelegraphAt = -1f;
            judgeAt = -1f;
        }

        protected override void OnBroken()
        {
            CancelDecree();
            tollAt = -1f;
            chainLeft = 0;
        }

        protected override bool HoldsGround => tollAt > 0f || judgeTelegraphAt >= 0f || judgeAt >= 0f || chainLeft > 0 || columns.Count > 0 || crownStartAt >= 0f || audienceEnd > Time.time;

        private bool InHush => tollAt > 0f && Time.time >= tollAt - DecreeHush && Time.time < tollAt;

        private bool Free => !Immune && !Dormant && !InEntrance && !IsStunned && !Broken.Value && !Punished && !ComboRunning && !Dashing && !Casting && !attacking
            && target != null && !DecreePending && judged == null && chainLeft == 0;

        private void TickHush()
        {
            if (tollAt < 0f) return;
            if (Time.time >= tollAt) { tollAt = -1f; return; }
            if (InHush) HushPatterns(Time.time - 1f, tollAt);
        }

        private void TickSchedule()
        {
            if (reign == Reign.Audience || !Free) return;
            if (Time.time >= nextDecree)
            {
                float every = reign == Reign.Court ? CourtDecreeEvery : reign == Reign.Judgement ? JudgementDecreeEvery : LastCrownDecreeEvery;
                nextDecree = Time.time + every / Cadence;
                var kind = reign == Reign.Court ? Decree.BeStill : nextDecreeKind;
                if (reign != Reign.Court) nextDecreeKind = kind == Decree.BeStill ? Decree.Begone : Decree.BeStill;
                BeginDecree(kind);
                return;
            }
            if (reign != Reign.LastCrown && Time.time >= nextJudgement)
            {
                nextJudgement = Time.time + JudgementEvery;
                if (reign == Reign.Judgement) BeginChain();
                else BeginJudgement();
                return;
            }
            if (reign == Reign.Judgement && Time.time >= nextCrown && !InHush)
            {
                nextCrown = Time.time + CrownEvery;
                StartCrown(CrownSeconds, CrownWarn, 2f);
            }
        }

        private void BeginDecree(Decree kind)
        {
            float tell = Tell(DecreeWarning);
            CastDecree(kind, DecreeRadius);
            if (kind == Decree.BeStill || reign != Reign.Audience) tollAt = Time.time + tell;
            float hold = reign == Reign.Audience ? audienceEnd - Time.time : tell;
            castUntil = Mathf.Max(castUntil, Time.time + hold);
            busyUntil = Mathf.Max(busyUntil, castUntil);
            PlayHeldRpc(RigAction.Point, 1f, 0.3f, Mathf.Max(0f, hold - 1f));
        }

        public void ServerDebugDecree(int kind)
        {
            CancelDecree();
            tollAt = -1f;
            BeginDecree((Decree)kind);
        }

        private Pattern Emit(Pattern p)
        {
            var origin = p.Origin ?? (_ => transform.position + Vector3.up * 1.3f);
            p.Origin = t =>
            {
                if (!startingPattern)
                {
                    KingVolleys++;
                    if (InHush) HushBreaches++;
                }
                return origin(t);
            };
            startingPattern = true;
            var started = StartPattern(p);
            startingPattern = false;
            return started;
        }

        private Pattern StartCrown(float seconds, float warn, float flip)
        {
            CrownsOfBlades++;
            BladesRpc();
            if (reign != Reign.Audience) PlayActionRpc(RigAction.Conduct, 0.8f);
            return Emit(new Pattern
            {
                Arms = 5, Interval = 0.18f, Spin = 9f, FlipEvery = flip, Speed = 9f, Damage = Hit(CrownHit),
                Kind = ProjectileKind.Smite, Duration = seconds, WarnSeconds = warn, Range = 26f,
            });
        }

        public bool ServerDebugCrown()
        {
            if (!IsServer || IsDead) return false;
            StartCrown(CrownSeconds, CrownWarn, 2f);
            return true;
        }

        public bool ServerDebugHush()
        {
            if (!ServerDebugCrown()) return false;
            ServerDebugDecree((int)Decree.BeStill);
            return true;
        }

        private void BeginAudience()
        {
            reign = Reign.Audience;
            var throne = transform.position;
            var centre = transform.position + transform.forward;
            var layout = World.DungeonDirector.Layout;
            if (layout != null && layout.BossRoom != null)
            {
                throne = layout.BossSpawn;
                centre = layout.BossRoom.Center;
            }
            if (NavMesh.SamplePosition(throne, out var th, 3f, NavMesh.AllAreas)) throne = th.position;
            ThroneFxRpc(transform.position, throne);
            if (agent.enabled) agent.Warp(throne);
            var face = centre - throne;
            face.y = 0f;
            if (face.sqrMagnitude < 0.01f) face = transform.forward;
            transform.rotation = Quaternion.LookRotation(face);
            RaiseCover(throne, YawOf(face));

            audienceEnd = Time.time + AudienceSeconds;
            nextAudienceDecree = Time.time;
            audienceKind = Decree.BeStill;
            crownStartAt = -1f;
            audienceCrown = null;
            Survive("Audience", "Approach the throne, if you dare.", null, AudienceSeconds, EndAudience);
            PlayHeldRpc(RigAction.Point, 1.6f, 0.3f, AudienceSeconds - 1.6f);
        }

        private void RaiseCover(Vector3 throne, float bearing)
        {
            var director = World.DungeonDirector.Instance;
            if (director == null) return;
            for (int k = 0; k < 3; k++)
            {
                var rot = Quaternion.Euler(0f, bearing + k * 120f, 0f);
                var at = throne + rot * Vector3.forward * CoverRing;
                if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) at = hit.position;
                var block = director.ServerSpawnMasonry(at, rot);
                if (block != null) cover.Add(block);
            }
        }

        private void TickAudience()
        {
            if (reign != Reign.Audience || audienceEnd < 0f) return;
            if (Time.time >= nextAudienceDecree && !DecreePending)
            {
                nextAudienceDecree = Time.time + AudienceDecreeEvery;
                BeginDecree(audienceKind);
                if (audienceKind == Decree.BeStill && audienceCrown == null && crownStartAt < 0f) crownStartAt = tollAt - Tell(AudienceCrownWarn);
                audienceKind = audienceKind == Decree.BeStill ? Decree.Begone : Decree.BeStill;
            }
            if (crownStartAt > 0f && Time.time >= crownStartAt)
            {
                crownStartAt = -1f;
                audienceCrown = StartCrown(AudienceSeconds - 2f, AudienceCrownWarn, AudienceDecreeEvery);
            }
        }

        private void EndAudience()
        {
            reign = Reign.Court;
            audienceEnd = -1f;
            crownStartAt = -1f;
            if (audienceCrown != null) StopPattern(audienceCrown);
            audienceCrown = null;
            SummonOf(minionPrefab, StandingParty > 1 ? 2 : 1, 3.5f, 1.2f, true);
            nextDecree = Time.time + 8f;
            nextJudgement = Time.time + 5f;
        }

        private void BeginLastCrown()
        {
            reign = Reign.LastCrown;
            nextDecree = Time.time + 6f;
            haloSince = Time.time;
            halo = Emit(new Pattern
            {
                Origin = Orbit(HaloRadius, HaloOrbit), Arms = HaloArmsStart, Interval = 0.3f, Spin = 11f, Speed = 9f, Damage = Hit(HaloHit),
                Kind = ProjectileKind.Smite, Persistent = true, Duration = 999f, Range = 26f,
            });
        }

        private void TickHalo()
        {
            if (halo == null) return;
            halo.Arms = Mathf.RoundToInt(Mathf.Lerp(HaloArmsStart, HaloArmsEnd, (Time.time - haloSince) / HaloRamp));
        }

        private bool Kingsweep()
        {
            if (target == null) target = PickTarget();
            if (target == null) return false;
            var from = transform.position;
            var dir = target.transform.position - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return false;
            var to = from + dir.normalized * SweepRun;
            if (NavMesh.Raycast(from, to, out var wall, NavMesh.AllAreas)) to = wall.position;
            if (!DashTo(to, SweepSpeed, SweepTell, SweepWidth, 0f, RigAction.WindSweep, 0f, () => StartCombo(sweepStrike))) return false;
            nextSweep = Time.time + SweepCooldown;
            Kingsweeps++;
            SweepTellRpc(from);
            return true;
        }

        public bool ServerDebugKingsweep() => IsServer && !IsDead && !ComboRunning && Kingsweep();

        public bool ServerDebugCrownRend() => Form.Value >= 1 && ServerDebugCombo(0);

        private void MarkRendGap()
        {
            var to = target != null ? target.transform.position - transform.position : transform.forward;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) to = transform.forward;
            rendGapYaw = YawOf(to);
            float seconds = Mathf.Max(MinWindup, Tell(0.6f) * Pace) + ComboGap * 2f;
            SafeConeRpc(transform.position, to.normalized, RendGap, RendRing, seconds);
            HaloFlareRpc(transform.position, seconds);
        }

        private void FireRendRing(Vector3 origin)
        {
            CrownRends++;
            FireRing(origin + Vector3.up * 1.3f, RendBolts, RendRing, Hit(CrownHit), ProjectileKind.Smite, rendGapYaw, RendGap);
        }

        private bool BeginJudgement()
        {
            var pool = PlayerLife.All.FindAll(p => p != null && p.Targetable);
            if (pool.Count == 0) return false;
            judged = pool[Random.Range(0, pool.Count)];
            judgeTelegraphAt = Time.time + 1.2f;
            judgeAt = Time.time + 2.9f;
            JudgementsCast++;
            PlayActionRpc(RigAction.Point, 0.8f);
            JudgementMarkRpc(judged.NetworkObjectId);
            return true;
        }

        public bool ServerDebugJudgement() => IsServer && !IsDead && judged == null && BeginJudgement();

        private void TickJudgement()
        {
            if (judged == null) return;
            if (judgeTelegraphAt > 0f && Time.time >= judgeTelegraphAt)
            {
                judgeTelegraphAt = -1f;
                judgeSpot = judged.transform.position;
                CircleTelegraphRpc(judgeSpot, JudgeRadius, judgeAt - Time.time, false);
            }
            if (judgeAt < 0f || Time.time < judgeAt) return;
            judgeAt = -1f;
            judged = null;
            var inside = CombatQuery.Circle(judgeSpot, JudgeRadius, Team.Players);
            float partyWeight = Mathf.Lerp(0.45f, 1f, (StandingParty - 1) / 3f);
            float share = Signature(JudgeDamage) * partyWeight / Mathf.Max(1, inside.Count);
            foreach (var v in inside) v.ServerDamage(share, judgeSpot + Vector3.up, NetworkObjectId);
            JudgementFallsRpc(judgeSpot, inside.Count);
        }

        private void BeginChain()
        {
            chainTarget = target;
            chainLeft = ChainLinks;
            nextLink = Time.time;
            JudgementChains++;
            castUntil = Time.time + ChainSpacing * (ChainLinks - 1) + 0.6f;
            busyUntil = Mathf.Max(busyUntil, castUntil);
        }

        public bool ServerDebugChain()
        {
            if (!IsServer || IsDead || chainLeft > 0) return false;
            if (target == null) target = PickTarget();
            if (target == null) return false;
            BeginChain();
            return true;
        }

        private void TickChain()
        {
            if (chainLeft > 0 && Time.time >= nextLink)
            {
                chainLeft--;
                nextLink += ChainSpacing;
                if (chainTarget != null && chainTarget.IsAlive)
                {
                    var spot = chainTarget.transform.position;
                    if (NavMesh.SamplePosition(spot, out var hit, 2f, NavMesh.AllAreas)) spot = hit.position;
                    float tell = Tell(ChainTell);
                    var look = spot - transform.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
                    PlayHeldRpc(RigAction.Point, 0.6f, 0.4f, 0.3f);
                    CircleTelegraphRpc(spot, JudgeRadius, tell, false);
                    ChainMarkRpc(spot);
                    columns.Add((spot, Time.time + tell));
                }
            }
            for (int i = columns.Count - 1; i >= 0; i--)
            {
                if (Time.time < columns[i].Falls) continue;
                var at = columns[i].At;
                columns.RemoveAt(i);
                foreach (var v in CombatQuery.Circle(at, JudgeRadius, Team.Players)) v.ServerDamage(Hit(ChainHit), at + Vector3.up, NetworkObjectId);
                JudgementFallsRpc(at, 0);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void JudgementMarkRpc(ulong who)
        {
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(who, out var obj)) return;
            bool me = NetworkPlayer.Local != null && obj.gameObject == NetworkPlayer.Local.gameObject;
            bool alone = PlayerLife.All.Count <= 1;
            UI.GameHud.Feed((me ? "You are" : obj.name + " is") + " judged by the crown. " + (alone ? "Dodge as it falls." : "Stand together to share the blow."), DecreeColor);
            UI.GameHud.ShowCombo(obj.transform.position + Vector3.up * 2.6f, "JUDGED", DecreeColor);
            Sfx.Play(Sound.Summon, obj.transform.position + Vector3.up * 2f, 1f, 1.3f);
            if (me) Sfx.Play2D(Sound.WarCry, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChainMarkRpc(Vector3 at)
        {
            Vfx.Flash(at + Vector3.up * 4f, DecreeColor, 3f, 6f, 0.4f);
            Vfx.Embers(at + Vector3.up * 3f, 8, DecreeColor, 1.5f, 0.06f, 0.6f);
            Sfx.Play(Sound.Toll, at + Vector3.up * 2f, 0.6f, 1.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void JudgementFallsRpc(Vector3 at, int sharedBy)
        {
            Sfx.Play(Sound.Slam, at, 1f, 0.7f);
            Vfx.Flash(at + Vector3.up * 3f, DecreeColor, 8f, 10f, 0.4f);
            Vfx.Ring(at, JudgeRadius, DecreeColor, 0.45f);
            for (int i = 0; i < 5; i++) Vfx.Fireball(at + Vector3.up * (0.5f + i * 0.9f), 1.2f - i * 0.15f, DecreeColor);
            if (sharedBy > 1) UI.GameHud.ShowCombo(at + Vector3.up * 1.5f, "SHARED x" + sharedBy, DecreeColor);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < 10f) local.AddShake(0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BladesRpc()
        {
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 4.4f, "CROWN OF BLADES", new Color(1f, 0.85f, 0.45f));
            Sfx.Play(Sound.Swing, transform.position + Vector3.up * 2f, 1f, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ThroneFxRpc(Vector3 from, Vector3 to)
        {
            Vfx.Embers(from + Vector3.up, 16, Cold, 3f, 0.06f, 0.6f);
            Vfx.Flash(to + Vector3.up * 2f, Cold, 5f, 9f, 0.6f);
            Vfx.Ring(Vfx.Floor(to) + Vector3.up * 0.05f, CoverRing, DecreeColor, 0.8f);
            Sfx.Play(Sound.Toll, to + Vector3.up * 3f, 1f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SweepTellRpc(Vector3 at)
        {
            Sfx.Play(Sound.Swing, at + Vector3.up * 2f, 1f, 0.6f);
            Vfx.Embers(at + Vector3.up * 0.3f, 10, new Color(0.55f, 0.48f, 0.4f), 3f, 0.06f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HaloFlareRpc(Vector3 at, float seconds)
        {
            var crown = at + Vector3.up * 4f;
            Vfx.Flash(crown, Cold, 4f, 8f, seconds);
            Vfx.Embers(crown, 12, Cold, 2f, 0.05f, seconds);
            Sfx.Play(Sound.Shatter, crown, 0.7f, 0.8f);
        }
    }
}
