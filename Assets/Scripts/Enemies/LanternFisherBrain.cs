using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class LanternFisherBrain : ArenaBossBrain
    {
        public override string DisplayName => "The Lantern Fisher";
        public override string Epithet => "That Which Waits Under the Stair";
        public override string LastWords => "Such... a pretty... light...";
        public override string Hint => "The lure can be struck.";
        public override Progression.Deeds.Deed Deed => Progression.Deeds.Deed.LanternFisher;
        protected override float FuryAfter => 240f;
        protected override float VisualScale => 1.7f;
        private static readonly float[] FisherGates = { 0.6f, 0.25f };
        protected override float[] PhaseGates => FisherGates;
        private static readonly BossTactics LanternFisherTactics = new BossTactics { Move = MoveStyle.Blink, MoveEvery = 12f, Role = RoleKind.Spread, RoleName = "INK BLOTS", RoleEvery = 22f, RoleRadius = 2.8f, RoleHit = 0.7f, RoleAilment = Deepbound.Player.Ailment.Drenched, AilmentSeconds = 5f, PoolSeconds = 7f, Tint = new Color(0.25f, 0.3f, 0.55f) };
        protected override BossTactics Tactics => LanternFisherTactics;
        protected override bool Hunts => false;
        protected override bool Dooms => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override bool AutoDash => false;
        protected override bool LanceFans => false;
        protected override ProjectileKind? QuickKind => null;

        public static readonly Color LureColor = new Color(0.55f, 1f, 0.75f);
        public static readonly Color WaterColor = new Color(0.4f, 0.7f, 0.65f);

        public readonly NetworkVariable<bool> Submerged = new NetworkVariable<bool>();
        public readonly NetworkVariable<Vector3> LurePos = new NetworkVariable<Vector3>();
        public readonly NetworkVariable<Vector3> DecoyPos = new NetworkVariable<Vector3>();
        public readonly NetworkVariable<ulong> Hooked = new NetworkVariable<ulong>(ulong.MaxValue);
        public readonly NetworkVariable<byte> Lures = new NetworkVariable<byte>();

        public const float LureSeconds = 5f, DeepLureSeconds = 4.5f, SurfacedSeconds = 6.5f, ReelSeconds = 4f;
        public const float LureSpeed = 2.8f, DeepLureSpeed = 3.6f, LureHeight = 1.6f, LureHover = 1.2f, DecoySide = 3f, BodyFollow = 1.5f;
        public const float BiteRadius = 1.9f, BiteTell = 0.6f, BiteEvery = 1.2f, FirstBite = 1f;
        public const float BreachLength = 7f, BreachSpeed = 14f, BreachTell = 1f, BreachWidth = 2.2f, BreachHop = 1.6f, BreachDip = 0.8f;
        public const int FlushStrikes = 3;
        public const float HookCast = 0.5f, HookWidth = 1f, HookReach = 14f, HookMissRecover = 1f, ReelLineGap = 1.2f, ReelLineLow = 0.2f, ReelLineWidth = 0.02f;
        public const float ReelBiteTell = 0.6f, ReelBiteRadius = 2.2f, ReelBiteAhead = 1.6f, ReelPullEvery = 0.1f, ReelSlack = 2.2f, ReelPull = 6f, DeepReelPull = 7.5f;
        public const float ReelBreakShare = 0.05f, DeepReelBreakShare = 0.06f, ReelBreakStagger = 1f, ReelRecover = 0.6f;
        public const float BiteWindup = 0.55f, BiteArc = 70f, BiteReach = 3.2f, BiteHold = 0.4f, BitePunish = 1.4f, BiteMaxRange = 4f;
        public const float RetchWindup = 0.6f, RetchSpread = 40f, RetchSpeed = 12f, RetchReach = 12f, RetchFar = 3.5f, RetchMin = 3.6f, RetchMax = 14f, RetchCooldown = 3.5f, RetchRecover = 0.6f, MouthHeight = 1.6f;
        public const int RetchBolts = 5, InkArms = 10;
        public const float InkInterval = 1.6f, InkBurstGap = 0.3f, InkSpin = 18f, InkGap = 72f, InkSpeed = 6f, InkWarn = 0.5f, InkDrop = 0.6f;
        public const float LampreyOrbit = 2.8f, LampreyOrbitSpeed = 50f, LampreyAnchorEvery = 0.2f, LampreyAnchorFor = 0.5f;

        private enum Stage { Lure, Surfaced, Reel, Dive }
        private Stage stage = Stage.Surfaced;
        private float stageEnds, nextBite, biteAt = -1f, breachAgainAt = -1f;
        private Vector3 biteSpot;
        private PlayerLife lureTarget, flushBy;
        private bool flushPending, deep;
        private Pattern ink;

        private float reelCastAt = -1f, reelEnds, reelBiteAt = -1f, reelHp, nextPull, hookLength;
        private Vector3 hookFrom, hookDir, reelBiteSpot;

        private readonly List<EnemyBrain> lampreys = new List<EnemyBrain>();
        private float nextAnchor;

        public int Bites { get; private set; }
        public int LoopsDone { get; private set; }
        public int BreachLunges { get; private set; }
        public int LureStrikes { get; private set; }
        public int LuresFlushed { get; private set; }
        public int Hooks { get; private set; }
        public int ReelBreaks { get; private set; }
        public int LuresLive => Lures.Value;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer) health.IncomingModifiers.Insert(0, LureStrikeModifier);
        }

        private float LureStrikeModifier(float dmg, Vector3 from)
        {
            if (dmg <= 0f || dmg >= KillDamage || Health.InTick || IsDead || stage != Stage.Lure || !Submerged.Value) return dmg;
            LureStrikes++;
            LureStruckRpc(LurePos.Value, (byte)Mathf.Min(LureStrikes, 255));
            if (LureStrikes >= FlushStrikes && !flushPending)
            {
                flushPending = true;
                flushBy = NearestStanding(from);
            }
            return dmg;
        }

        protected override void OnEngaged()
        {
            PhaseName.Value = "The Lure";
            BeginLure();
        }

        protected override void BuildKit(byte form)
        {
            var first = Cut(RigAction.Grab, RigAction.Grab, BiteWindup, BiteArc, BiteReach, 1f);
            first.OnRelease = (_, _) => { if (target != null && FlatDistance(target.transform.position) > RetchFar) RetchCueRpc(MouthAt(transform.forward)); };
            var second = Cut(RigAction.Grab, RigAction.Grab, BiteWindup, BiteArc, BiteReach, 1.2f, 0f, BiteHold);
            second.Track = true;
            second.Far = new[] { RetchStep() };
            second.FarAt = RetchFar;
            Kit.Add(new ComboString
            {
                Steps = new[] { first, second },
                Weight = 1f, MinRange = 0f, MaxRange = BiteMaxRange, Punish = BitePunish, RecoverPose = RigAction.Recover,
            });
            Kit.Add(new ComboString
            {
                Steps = new[] { RetchStep() },
                Weight = 1f, MinRange = RetchMin, MaxRange = RetchMax, Cooldown = RetchCooldown, Recover = RetchRecover, RecoverPose = RigAction.Recover,
            });
        }

        private ComboStep RetchStep()
        {
            var s = Cut(RigAction.Retch, RigAction.Retch, RetchWindup, RetchSpread, RetchReach, 0f);
            s.OnRelease = (_, dir) => FireFan(MouthAt(dir), dir, RetchBolts, RetchSpread, RetchSpeed, Hit(0.5f), ProjectileKind.Spit);
            return s;
        }

        private Vector3 MouthAt(Vector3 dir)
        {
            dir.y = 0f;
            return transform.position + Vector3.up * MouthHeight + dir.normalized * 0.9f;
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (stage != Stage.Surfaced || Submerged.Value || breachAgainAt > 0f || !base.ChooseSpecialAttack(distanceToTarget)) return false;
            if (ComboRunning) RetchCueRpc(MouthAt(transform.forward));
            return true;
        }

        protected override void OnPhaseGate(int index)
        {
            if (index == 0)
            {
                deep = true;
                Transition("The Black Water", "Come... closer...", 1.4f, () => lampreys.AddRange(Summon(scaledPlayers + 1, 4f, 0.8f)), RigAction.Roar);
            }
            else ChangeForm("Lights Out", "Hold still, little fish.", 1, 2.2f);
            stage = Stage.Dive;
        }

        protected override void OnBroken()
        {
            base.OnBroken();
            if (!IsServer) return;
            ReleaseHook();
            reelCastAt = reelBiteAt = biteAt = breachAgainAt = -1f;
            if (stage != Stage.Lure && Submerged.Value) Submerged.Value = false;
            if (stage != Stage.Lure) Lures.Value = 0;
            if (stage == Stage.Reel) stage = Stage.Dive;
        }

        protected override void OnDied(Health h)
        {
            if (IsServer)
            {
                ReleaseHook();
                Submerged.Value = false;
                Lures.Value = 0;
                foreach (var l in lampreys) if (l != null && !l.IsDead) l.ServerReleaseAnchor();
                lampreys.Clear();
            }
            base.OnDied(h);
        }

        public void ServerDebugSurface()
        {
            if (IsServer && Submerged.Value && stage == Stage.Lure) Breach(lureTarget, false);
        }

        private void BeginLure()
        {
            float seconds = deep ? DeepLureSeconds : LureSeconds;
            stage = Stage.Lure;
            stageEnds = Time.time + seconds;
            biteAt = breachAgainAt = -1f;
            nextBite = Time.time + FirstBite;
            LureStrikes = 0;
            flushPending = false;
            flushBy = null;
            lureTarget = NearestStanding(transform.position);
            if (lureTarget != null) target = lureTarget.Health;
            Submerged.Value = true;
            Lures.Value = (byte)(Form.Value >= 1 ? 2 : 1);
            LurePos.Value = transform.position + Vector3.up * LureHeight;
            if (Form.Value >= 1)
            {
                var mirror = RoomCenter * 2f - transform.position;
                DecoyPos.Value = ClampToRoom(new Vector3(mirror.x, transform.position.y, mirror.z)) + Vector3.up * LureHeight;
            }
            Survive(null, "", null, seconds + 1f);
            ink = StartPattern(new Pattern
            {
                Origin = _ => LurePos.Value + Vector3.down * InkDrop,
                Arms = InkArms,
                Interval = deep ? InkBurstGap : InkInterval,
                Burst = deep ? 2 : 0,
                BurstRest = deep ? InkInterval - InkBurstGap : 0f,
                Spin = InkSpin,
                GapWidth = InkGap,
                GapAimed = true,
                Speed = InkSpeed,
                Damage = Hit(0.35f),
                Kind = ProjectileKind.Spit,
                Duration = seconds,
                WarnSeconds = InkWarn,
                Alive = () => stage == Stage.Lure && Submerged.Value,
            });
            SplashFxRpc(transform.position);
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        }

        private void Breach(PlayerLife at, bool again)
        {
            Submerged.Value = false;
            Lures.Value = 0;
            EndSurvival();
            if (ink != null) { StopPattern(ink); ink = null; }
            biteAt = breachAgainAt = -1f;
            flushPending = false;
            CancelTelegraphRpc();
            stage = Stage.Surfaced;
            var from = transform.position;
            if (!again)
            {
                var lure = LurePos.Value;
                lure.y = from.y;
                from = UnityEngine.AI.NavMesh.SamplePosition(lure, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : lure;
                Warp(from);
                LoopsDone++;
            }
            if (at == null || !at.Targetable) at = NearestStanding(from);
            if (at != null && FlatDistance(at.transform.position) < attackRange * RoomShare)
            {
                from = Beside(at.transform.position, from);
                Warp(from);
            }
            var dir = transform.forward;
            if (at != null)
            {
                target = at.Health;
                var to = at.transform.position - from;
                to.y = 0f;
                if (to.sqrMagnitude > 0.25f) dir = to.normalized;
            }
            dir.y = 0f;
            dir.Normalize();
            BreachLunges++;
            BreachCueRpc(from);
            stageEnds = Time.time + Tell(BreachTell) + BreachLength / BreachSpeed + SurfacedSeconds + 0.5f;
            if (!DashTo(from + dir * BreachLength, BreachSpeed, BreachTell, BreachWidth, 1.2f, RigAction.JumpSlam, BreachHop, () => Landed(again)))
                castUntil = busyUntil = Time.time + 0.5f;
        }

        private void Landed(bool again)
        {
            SplashFxRpc(transform.position);
            stageEnds = Time.time + SurfacedSeconds;
            if (again || Form.Value < 1 || stage != Stage.Surfaced) return;
            Submerged.Value = true;
            breachAgainAt = Time.time + BreachDip;
            castUntil = busyUntil = breachAgainAt + 0.1f;
        }

        private void BeginReel()
        {
            var victim = NearestStanding(transform.position);
            if (victim == null) { BeginLure(); return; }
            stage = Stage.Reel;
            target = victim.Health;
            hookFrom = transform.position;
            var to = victim.transform.position - hookFrom;
            to.y = 0f;
            hookDir = to.sqrMagnitude > 0.01f ? to.normalized : transform.forward;
            hookLength = Mathf.Min(HookReach, to.magnitude + 1.5f);
            transform.rotation = Quaternion.LookRotation(hookDir);
            float cast = Tell(HookCast) + OffscreenGrace(hookFrom, victim.Health);
            reelCastAt = Time.time + cast;
            castUntil = busyUntil = reelCastAt + 0.1f;
            FreeLineTelegraphRpc(hookFrom, hookDir, hookLength, HookWidth, cast);
            PlayActionRpc(RigAction.Hurl, cast + 0.15f);
            HookCastRpc(hookFrom + Vector3.up * 2f);
        }

        private void LandHook()
        {
            reelCastAt = -1f;
            var lift = Vector3.up * 0.9f;
            PlayerLife caught = null;
            float best = float.MaxValue;
            foreach (var p in Standing())
            {
                if (!p.Health.SegmentTouchesBody(hookFrom + lift, hookFrom + lift + hookDir * hookLength, HookWidth * 0.5f)) continue;
                float along = Vector3.Dot(p.transform.position - hookFrom, hookDir);
                if (along < best) { best = along; caught = p; }
            }
            if (caught == null)
            {
                HookMissRpc(hookFrom + hookDir * hookLength);
                RecoverFor(HookMissRecover);
                stage = Stage.Dive;
                return;
            }
            Hooks++;
            Hooked.Value = caught.NetworkObjectId;
            reelEnds = Time.time + ReelSeconds;
            reelBiteAt = reelEnds - Tell(ReelBiteTell);
            reelHp = health.Current.Value - health.Max.Value * (deep ? DeepReelBreakShare : ReelBreakShare);
            nextPull = Time.time;
            castUntil = busyUntil = reelEnds;
            PlayHeldRpc(RigAction.Siphon, 1f, 0.5f, Mathf.Max(0f, reelBiteAt - Time.time - 1f));
            Taunt("One for the pot.");
        }

        private void RecoverFor(float seconds)
        {
            castUntil = busyUntil = Time.time + seconds;
            PlayHeldRpc(RigAction.Recover, 0.4f, 0.5f, Mathf.Max(0f, seconds - 0.4f));
        }

        private void ReleaseHook()
        {
            if (Hooked.Value != ulong.MaxValue) Hooked.Value = ulong.MaxValue;
        }

        protected override void Update()
        {
            if (IsServer && !IsDead && Engaged) TickStages();
            base.Update();
            UpdateLook();
        }

        private void TickStages()
        {
            bool held = Broken.Value || IsStunned;
            switch (stage)
            {
                case Stage.Lure: TickLure(); break;
                case Stage.Surfaced:
                    if (held) { stageEnds += Time.deltaTime; break; }
                    if (breachAgainAt > 0f)
                    {
                        if (Time.time >= breachAgainAt) Breach(NearestStanding(transform.position), true);
                        break;
                    }
                    if (Time.time >= stageEnds && Settled) BeginReel();
                    break;
                case Stage.Reel: TickReel(held); break;
                case Stage.Dive:
                    if (Settled && !Casting) BeginLure();
                    break;
            }
        }

        private bool Settled => CurrentStance == Stance.Normal && !Broken.Value && !Punished && !Dashing && !ComboRunning;

        private void TickLure()
        {
            if (flushPending)
            {
                LuresFlushed++;
                Breach(flushBy != null && flushBy.Targetable ? flushBy : lureTarget, false);
                return;
            }
            if (lureTarget == null || !lureTarget.Targetable) lureTarget = NearestStanding(LurePos.Value);
            float speed = deep ? DeepLureSpeed : LureSpeed;
            if (lureTarget != null && biteAt < 0f)
            {
                var feet = lureTarget.transform.position;
                LurePos.Value = Drift(LurePos.Value, feet, speed);
                if (Form.Value >= 1)
                {
                    var side = Vector3.Cross(Vector3.up, Flat(feet - LurePos.Value)) * DecoySide;
                    DecoyPos.Value = Drift(DecoyPos.Value, feet + side, speed);
                }
            }
            FollowLure(speed);
            OrbitLampreys();
            var lp = LurePos.Value;
            if (biteAt > 0f && Time.time >= biteAt)
            {
                biteAt = -1f;
                nextBite = Time.time + BiteEvery;
                foreach (var p in Standing())
                {
                    var flat = p.transform.position - biteSpot;
                    flat.y = 0f;
                    if (flat.magnitude > BiteRadius + p.Health.BodyRadius) continue;
                    p.Health.ServerDamage(Hit(1.4f), biteSpot, NetworkObjectId);
                    Bites++;
                }
                BiteFxRpc(new Vector3(biteSpot.x, transform.position.y, biteSpot.z), true);
            }
            else if (biteAt < 0f && Time.time >= nextBite && Time.time + Tell(BiteTell) < stageEnds)
                foreach (var p in Standing())
                {
                    var flat = p.transform.position - lp;
                    flat.y = 0f;
                    if (flat.magnitude > BiteRadius) continue;
                    float tell = Tell(BiteTell);
                    biteAt = Time.time + tell;
                    biteSpot = lp;
                    BiteWarnRpc(new Vector3(lp.x, p.transform.position.y, lp.z), BiteRadius, tell);
                    break;
                }
            if (Time.time >= stageEnds) Breach(lureTarget, false);
        }

        private Vector3 Drift(Vector3 lure, Vector3 feet, float speed)
        {
            var goal = feet + Vector3.up * LureHeight;
            var away = Flat(lure - goal);
            goal += (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward) * LureHover;
            goal.y = lure.y;
            return ClampToRoom(Vector3.MoveTowards(lure, goal, speed * Time.deltaTime));
        }

        private Vector3 ClampToRoom(Vector3 p)
        {
            var c = RoomCenter;
            float r = RoomRadius;
            p.x = Mathf.Clamp(p.x, c.x - r, c.x + r);
            p.z = Mathf.Clamp(p.z, c.z - r, c.z + r);
            return p;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        private void FollowLure(float speed)
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            var to = Flat(LurePos.Value - transform.position);
            if (to.sqrMagnitude > 0.0025f) agent.Move(Vector3.ClampMagnitude(to, speed * BodyFollow * Time.deltaTime));
        }

        private void OrbitLampreys()
        {
            if (Time.time < nextAnchor) return;
            nextAnchor = Time.time + LampreyAnchorEvery;
            lampreys.RemoveAll(l => l == null || l.IsDead || !l.IsSpawned);
            var centre = LurePos.Value;
            centre.y = transform.position.y;
            for (int i = 0; i < lampreys.Count; i++)
            {
                float yaw = Time.time * LampreyOrbitSpeed + i * 360f / lampreys.Count;
                lampreys[i].ServerAnchor(centre + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * LampreyOrbit, LampreyAnchorFor, true);
            }
        }

        private void TickReel(bool held)
        {
            if (reelCastAt > 0f)
            {
                if (held) { reelCastAt += Time.deltaTime; castUntil = busyUntil = reelCastAt + 0.1f; }
                else if (Time.time >= reelCastAt) LandHook();
                return;
            }
            PlayerLife hooked = null;
            foreach (var p in Standing()) if (p.NetworkObjectId == Hooked.Value) hooked = p;
            if (hooked == null)
            {
                ReleaseHook();
                RecoverFor(ReelRecover);
                stage = Stage.Dive;
                return;
            }
            if (health.Current.Value <= reelHp)
            {
                ReleaseHook();
                ReelBreaks++;
                castUntil = busyUntil = Time.time;
                stage = Stage.Dive;
                Taunt("The line! My line!");
                LineSnapRpc(hooked.transform.position + Vector3.up * 1.1f);
                ServerAddStagger(ReelBreakStagger);
                if (!Broken.Value) OpenPunish(BreakSeconds);
                return;
            }
            if (held)
            {
                reelEnds += Time.deltaTime;
                if (reelBiteAt > 0f) reelBiteAt += Time.deltaTime;
                castUntil = busyUntil = reelEnds;
                return;
            }
            var pull = Flat(transform.position - hooked.transform.position);
            if (pull.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(-pull.normalized);
            if (reelBiteAt > 0f && Time.time >= reelBiteAt)
            {
                reelBiteAt = -1f;
                float tell = Mathf.Max(0.1f, reelEnds - Time.time);
                reelBiteSpot = transform.position + transform.forward * ReelBiteAhead;
                CircleTelegraphRpc(reelBiteSpot, ReelBiteRadius, tell, true);
                PlayHeldRpc(RigAction.Grab, 0.35f, 0.08f, tell);
            }
            if (Time.time >= reelEnds)
            {
                PlayActionRpc(RigAction.Grab, 0.35f);
                var gap = Flat(hooked.transform.position - reelBiteSpot);
                if (gap.magnitude <= ReelBiteRadius + hooked.Health.BodyRadius)
                {
                    hooked.Health.ServerDamage(Hit(1.4f), reelBiteSpot, NetworkObjectId);
                    Bites++;
                }
                BiteFxRpc(new Vector3(reelBiteSpot.x, transform.position.y, reelBiteSpot.z), false);
                ReleaseHook();
                RecoverFor(ReelRecover);
                stage = Stage.Dive;
                return;
            }
            if (reelBiteAt > 0f && Time.time >= nextPull)
            {
                nextPull = Time.time + ReelPullEvery;
                if (pull.magnitude > ReelSlack) KnockPlayer(hooked.Health, pull.normalized * (deep ? DeepReelPull : ReelPull));
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LureStruckRpc(Vector3 at, byte strikes)
        {
            lureJolt = Time.time;
            Sfx.Play(Sound.Splash, at, 0.7f, 1.2f + 0.15f * strikes);
            Vfx.Flash(at, LureColor, 2f + strikes, 5f, 0.25f);
            Vfx.Embers(at, 6 + 4 * strikes, LureColor, 2.5f, 0.05f, 0.5f);
            if (strikes >= FlushStrikes) Sfx.Play(Sound.Growl, at, 0.9f, 0.55f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RetchCueRpc(Vector3 mouth)
        {
            Sfx.Play(Sound.Slime, mouth, 0.9f, 0.7f);
            Sfx.Play(Sound.Whisper, mouth, 0.7f, 0.6f);
            Vfx.Embers(mouth, 8, new Color(0.08f, 0.1f, 0.12f), 1.2f, 0.07f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BiteWarnRpc(Vector3 at, float radius, float seconds)
        {
            Telegraph.Show(at, radius, seconds, this, Telegraph.Harm);
            Sfx.Play(Sound.Splash, at + Vector3.up, 0.8f, 1.3f);
            Sfx.Play(Sound.Growl, at + Vector3.up, 0.5f, 1.2f);
            snapStart = Time.time;
            snapLength = seconds;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BreachCueRpc(Vector3 at)
        {
            Sfx.Play(Sound.Splash, at, 1f, 0.45f);
            Sfx.Play(Sound.Growl, at + Vector3.up * 1.5f, 0.8f, 0.55f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, 2.4f, WaterColor, 0.9f);
            Vfx.Smoke(at, 4, 1.2f, 1.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HookCastRpc(Vector3 at)
        {
            Sfx.Play(Sound.Chain, at, 0.8f, 1.1f);
            Sfx.Play(Sound.Swing, at, 0.6f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HookMissRpc(Vector3 at)
        {
            Sfx.Play(Sound.Splash, at, 0.7f, 1.4f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, 1f, WaterColor, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LineSnapRpc(Vector3 at)
        {
            Sfx.Play(Sound.Chain, at, 1f, 1.6f);
            Sfx.Play(Sound.Shatter, at, 0.6f, 1.4f);
            Vfx.Embers(at, 16, LureColor, 4f, 0.05f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SplashFxRpc(Vector3 at)
        {
            Sfx.Play(Sound.Splash, at, 1f, 0.6f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, 3.5f, WaterColor, 0.6f);
            Vfx.Smoke(at, 3, 1.2f, 1.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BiteFxRpc(Vector3 at, bool jaws)
        {
            Sfx.Play(Sound.Splash, at, 1f, 0.9f);
            Sfx.Play(Sound.Slam, at, 0.6f, 1.1f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, BiteRadius, WaterColor, 0.4f);
            Vfx.Embers(at + Vector3.up * 0.3f, 14, WaterColor, 3.5f, 0.06f, 0.5f);
            Vfx.Smoke(at, 2, 0.8f, 0.9f);
            if (!jaws) return;
            snapStart = -1f;
            ShowJaws(at + Vector3.up * 0.9f);
        }

        private Transform lure, decoy, line, jaws, jawUpper, jawLower, lantern;
        private Renderer lanternGlow;
        private Color restGlow;
        private float snapStart = -1f, snapLength = 1f, lureJolt = -10f, jawsAt = -10f, nextWake;
        private Vector3 lastWake;
        public const float WakeEvery = 0.3f, JawsSeconds = 0.3f, SnapScale = 1.6f;

        private void UpdateLook()
        {
            if (Rig != null && Rig.gameObject.activeSelf == Submerged.Value) Rig.gameObject.SetActive(!Submerged.Value);
            bool showLure = Submerged.Value && Lures.Value >= 1 && !IsDead;
            if (showLure && lure == null) lure = BuildLure("Lure");
            if (lure != null)
            {
                lure.gameObject.SetActive(showLure);
                if (showLure)
                {
                    lure.position = LurePos.Value + Vector3.up * 0.15f * Mathf.Sin(Time.time * 2.4f);
                    float snap = snapStart > 0f ? Mathf.Clamp01((Time.time - snapStart) / Mathf.Max(0.05f, snapLength)) : 0f;
                    float jolt = Mathf.Clamp01(1f - (Time.time - lureJolt) / 0.25f);
                    lure.localScale = Vector3.one * (Mathf.Lerp(1f, SnapScale, snap) + 0.4f * jolt);
                    TickWake();
                }
            }
            bool showDecoy = showLure && Lures.Value >= 2;
            if (showDecoy && decoy == null) decoy = BuildLure("DecoyLure");
            if (decoy != null)
            {
                decoy.gameObject.SetActive(showDecoy);
                if (showDecoy) decoy.position = DecoyPos.Value + Vector3.up * 0.15f * Mathf.Sin(Time.time * 2.4f + 1.3f);
            }
            TickJaws();
            PlayerLife hooked = null;
            if (Hooked.Value != ulong.MaxValue) foreach (var p in PlayerLife.All) if (p != null && p.NetworkObjectId == Hooked.Value) hooked = p;
            if (hooked != null && !IsDead)
            {
                if (line == null) { line = MeshKit.Part(null, "ReelLine", ReelLineMesh, Mat.Glow, Vector3.zero).transform; GlowPart(line.gameObject, LureColor * 0.5f); }
                var a = lantern != null && lantern.gameObject.activeInHierarchy ? lantern.position : transform.position + Vector3.up * 2.2f;
                var b = hooked.transform.position + Vector3.up * 1.1f;
                // The hooked player sees it end low and ahead of them: run to the chest, it would pass above the view once the boss is close.
                if (hooked.IsOwner) b += Vector3.ProjectOnPlane(a - b, Vector3.up).normalized * ReelLineGap + Vector3.down * ReelLineLow;
                line.gameObject.SetActive(true);
                line.position = b;
                line.rotation = Quaternion.FromToRotation(Vector3.up, a - b);
                line.localScale = new Vector3(ReelLineWidth, Vector3.Distance(a, b), ReelLineWidth);
            }
            else if (line != null) line.gameObject.SetActive(false);
        }

        // Thin at the hooked player, whose camera it ends beside, and thick enough to see at the boss.
        private static Mesh ReelLineMesh => MeshKit.Lathe("reelLine", new[] { new Vector2(0.2f, 0f), new Vector2(1f, 1f) }, 5);

        private Transform BuildLure(string name)
        {
            var t = MeshKit.Part(null, name, MeshKit.Ball(0.18f, 10, 8), Mat.Glow, Vector3.zero).transform;
            GlowPart(t.gameObject, LureColor * 2.2f);
            var light = t.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = LureColor;
            light.range = 7f;
            light.intensity = 3f;
            light.shadows = LightShadows.None;
            return t;
        }

        private void TickWake()
        {
            if (Time.time < nextWake) return;
            nextWake = Time.time + WakeEvery;
            var at = LurePos.Value;
            if (Flat(at - lastWake).sqrMagnitude < 0.01f) return;
            lastWake = at;
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.04f, 0.9f, WaterColor, 0.8f);
        }

        private void ShowJaws(Vector3 at)
        {
            if (jaws == null)
            {
                jaws = new GameObject("LureJaws").transform;
                jawUpper = MeshKit.Pivot(jaws, "JawUpper", Vector3.zero);
                jawLower = MeshKit.Pivot(jaws, "JawLower", Vector3.zero);
                var hide = new Color(0.14f, 0.2f, 0.18f);
                var bone = new Color(0.85f, 0.82f, 0.7f);
                foreach (var (jaw, sign) in new[] { (jawUpper, 1f), (jawLower, -1f) })
                {
                    TintPart(MeshKit.Part(jaw, "Gum", MeshKit.Box(new Vector3(1.1f, 0.12f, 0.7f)), Mat.Leather, new Vector3(0f, 0.06f * sign, 0.35f)), hide);
                    for (int i = 0; i < 7; i++)
                        TintPart(MeshKit.Part(jaw, "Fang", MeshKit.Cylinder(0.045f, 0f, 0.32f, 5), Mat.Bone, new Vector3(-0.45f + i * 0.15f, -0.12f * sign, 0.62f - Mathf.Abs(i - 3) * 0.06f), new Vector3(sign > 0f ? 180f : 0f, 0f, 0f)), bone);
                }
            }
            jaws.position = at;
            var face = NetworkPlayer.Local != null ? Flat(NetworkPlayer.Local.transform.position - at) : Vector3.zero;
            jaws.rotation = face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(-face) : Quaternion.identity;
            jawsAt = Time.time;
            jaws.gameObject.SetActive(true);
        }

        private void TickJaws()
        {
            if (jaws == null || !jaws.gameObject.activeSelf) return;
            float u = (Time.time - jawsAt) / JawsSeconds;
            if (u >= 1f) { jaws.gameObject.SetActive(false); return; }
            float open = 40f * (1f - Mathf.Clamp01(u * 2.5f));
            jawUpper.localRotation = Quaternion.Euler(-open, 0f, 0f);
            jawLower.localRotation = Quaternion.Euler(open, 0f, 0f);
        }

        public override void OnNetworkDespawn()
        {
            if (lure != null) Destroy(lure.gameObject);
            if (decoy != null) Destroy(decoy.gameObject);
            if (line != null) Destroy(line.gameObject);
            if (jaws != null) Destroy(jaws.gameObject);
            base.OnNetworkDespawn();
        }

        protected override void DressRig(HumanoidRig rig)
        {
            lanternGlow = BossArt.LanternFisher(rig);
            lantern = lanternGlow.transform;
            ArtLibrary.SetGlow(lanternGlow, LureColor * 1.6f);
            restGlow = rig.GlowColor;
            if (IsSpawned && Form.Value >= 1) ApplyForm(rig, Form.Value);
        }

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            bool dark = form >= 1;
            if (lanternGlow != null) ArtLibrary.SetGlow(lanternGlow, LureColor * (dark ? 0.2f : 1.6f));
            BossArt.LightSpots(rig, dark);
            rig.GlowColor = dark ? restGlow * 1.2f : restGlow;
            rig.RefreshGlow();
        }
    }
}
