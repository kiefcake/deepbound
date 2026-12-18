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
    public partial class WardenBrain
    {
        private static readonly BossTactics DrownedTactics = new BossTactics { Move = MoveStyle.Strafe, MoveEvery = 10f, Role = RoleKind.Soak, RoleName = "UNDERTOW", RoleEvery = 24f, RoleHit = 1f, RoleCount = 1, RoleAilment = Deepbound.Player.Ailment.Drenched, AilmentSeconds = 6f, Gimmick = GimmickKind.Lanes, GimmickName = "TIDE LANES", GimmickGate = 1, GimmickEvery = 30f, GimmickHit = 0.9f, GimmickAilment = Deepbound.Player.Ailment.Drenched, Tint = new Color(0.35f, 0.65f, 0.95f) };

        private const string DrownedHint = "Stay close and the anchor flies past.";
        private const float DrownedScale = 1.9f;
        private static readonly float[] DrownedGates = { 0.7f, 0.4f, 0.15f };
        private static float DrownedShockwaveCooldown => 0f;
        private static Color DrownedShockwaveColor => DrownedTide;
        private static ProjectileKind? DrownedQuickKind => null;
        private static bool DrownedHunts => false;
        private static bool DrownedCrushes => false;
        private static bool DrownedPulls => false;
        private static bool DrownedDooms => false;
        private static bool DrownedLanceFans => false;
        private static bool DrownedAutoDash => false;
        private static float DrownedFuryAfter => 225f;
        private float DrownedHugLimit => base.HugLimit;
        private bool DrownedWeakPointStartsOpen => base.WeakPointStartsOpen;
        private DashStyle DrownedDash => base.Dash;

        public const float DrownedAnchorRange = 9f, DrownedAnchorAfter = 1.5f, DrownedAnchorEvery = 10f, DrownedAnchorRadius = 2.4f, DrownedReelSpeed = 20f;
        public const float DrownedTideRange = 7f, DrownedTideEvery = 9f, DrownedTideRadius = 4.5f, DrownedDonutOuter = 9f, DrownedSurgeEvery = 9f, DrownedRiptideRamp = 25f;
        private const float DrownedAnchorFlight = 1f, DrownedAnchorShort = 2f, DrownedForcedReach = 6f, DrownedChainWidth = 1.4f;
        private const float DrownedHurlAhead = 6f, DrownedHurlHaul = 1.4f, DrownedTideWindup = 1.1f, DrownedDonutDelay = 0.9f, DrownedTidePunish = 1f, DrownedBurstCue = 0.6f;
        private const int DrownedLinks = 18;
        private static readonly Color DrownedTide = new Color(0.5f, 0.85f, 1f);
        private static readonly Color DrownedSea = new Color(0.3f, 0.95f, 0.85f);
        private static readonly Color DrownedWet = new Color(0.07f, 0.09f, 0.1f);
        private static readonly Color DrownedKelp = new Color(0.12f, 0.28f, 0.2f);
        private static readonly Color DrownedIron = new Color(0.32f, 0.26f, 0.2f);
        private static readonly ComboString DrownedReel = new ComboString
        {
            Steps = new[] { Cut(RigAction.Windup, RigAction.Swing, 0.5f, 120f, 3.2f, 0.8f) },
            Weight = 1f, MaxRange = 4f, Recover = 1f, RecoverPose = RigAction.Recover,
        };
        private static Mesh drownedLinkMesh, drownedDropMesh;
        private static Mesh DrownedLinkMesh => drownedLinkMesh != null ? drownedLinkMesh : drownedLinkMesh = MeshKit.Box(new Vector3(0.025f, 0.07f, 0.045f));
        private static Mesh DrownedDropMesh => drownedDropMesh != null ? drownedDropMesh : drownedDropMesh = MeshKit.Ball(0.5f, 5, 4);

        private int drownedStage;
        private float drownedStageAt, drownedTideAt = -1f, drownedDonutAt = -1f, drownedAnchorAt = -1f, drownedAnchorReady, drownedFarSince = -1f, drownedSurgeAt = -1f;
        private bool drownedTideDonut, drownedRamped, drownedBurstCued;
        private Vector3 drownedTideCentre, drownedAnchorPoint;
        private Pattern drownedRiptide;
        private Coroutine drownedAnchorFx, drownedDrip;
        private Transform drownedAnchorRoot;

        public int Anchors { get; private set; }
        public int BlackTides { get; private set; }
        public int TideDonuts { get; private set; }
        public int RiptideBursts { get; private set; }
        public int DrownedSurges { get; private set; }

        private void DrownedSpawn()
        {
            nextSpecial = Time.time + 5f;
            drownedAnchorReady = Time.time + 6f;
        }

        private void DrownedDress(HumanoidRig rig)
        {
            var t = rig.Torso;
            GuardianKit.Drowned(rig);
            for (int i = 0; i < 10; i++)
            {
                float x = -0.24f + i * 0.053f;
                Tinted(MeshKit.Part(t, "Weed", MeshKit.Box(new Vector3(0.03f, 0.35f + (i % 3) * 0.12f, 0.01f)), Mat.Cloth, new Vector3(x, 0.45f - (i % 3) * 0.06f, (i % 2 == 0 ? 0.16f : -0.17f)), new Vector3(0f, 0f, (i % 2 == 0 ? 6f : -8f))),
                    DrownedKelp);
            }
            for (int i = 0; i < 8; i++)
                MeshKit.Part(t, "Barnacle", MeshKit.Ball(0.025f, 5, 4), Mat.Rubble, new Vector3(-0.18f + (i % 4) * 0.12f, 0.1f + (i / 4) * 0.3f, 0.17f), default, new Vector3(1f, 0.7f, 1f));
            Tinted(MeshKit.Part(rig.Head, "Crest", MeshKit.Box(new Vector3(0.025f, 0.12f, 0.3f)), Mat.Steel, new Vector3(0f, 0.28f, -0.02f)), new Color(0.35f, 0.55f, 0.5f));
            var anchor = rig.Hips != null ? rig.Hips.Find("Anchor") : null;
            if (anchor == null || rig.ArmL == null) return;
            anchor.SetParent(rig.ArmL, false);
            anchor.localPosition = new Vector3(0f, -0.78f, 0.04f);
            anchor.localRotation = Quaternion.Euler(0f, 90f, 0f);
            for (int i = 0; i < 3; i++)
                Tinted(MeshKit.Part(rig.ArmL, "AnchorChain", DrownedLinkMesh, Mat.Steel, new Vector3(0f, -0.635f - i * 0.05f, 0.04f), new Vector3(0f, i % 2 == 0 ? 0f : 90f, 0f)), DrownedIron);
        }

        private void DrownedApplyForm(HumanoidRig rig, byte form)
        {
            if (form < 1 || rig.Torso == null || rig.Head == null || rig.Torso.Find("DrownedFull") != null) return;
            new GameObject("DrownedFull").transform.SetParent(rig.Torso, false);
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
                if (ArtLibrary.Is(r.sharedMaterial, Mat.Steel)) ArtLibrary.Tint(r, DrownedWet);
            var glow = new List<Renderer>();
            if (rig.ArmL != null)
            {
                foreach (Transform c in rig.ArmL)
                    if (c.name == "AnchorChain") glow.Add(DrownedGlowing(c.gameObject));
                var anchor = rig.ArmL.Find("Anchor");
                if (anchor != null)
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f;
                        glow.Add(DrownedGlowing(MeshKit.Part(anchor, "ChainCoil", DrownedLinkMesh, Mat.Glow,
                            new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.05f, -0.06f - i * 0.05f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.05f), new Vector3(0f, a, 90f))));
                    }
            }
            for (int i = 0; i < 8; i++)
            {
                float s = i < 4 ? -1f : 1f;
                int k = i % 4;
                Tinted(MeshKit.Part(rig.Torso, "DrownedKelp", MeshKit.Box(new Vector3(0.025f, 0.3f + k * 0.08f, 0.008f)), Mat.Cloth,
                    new Vector3(s * (0.2f + k * 0.03f), 0.42f - k * 0.04f, -0.1f + k * 0.07f), new Vector3(k * 4f - 6f, 0f, s * (8f + k * 5f))), DrownedKelp);
            }
            glow.Add(DrownedGlowing(MeshKit.Part(rig.Head, "DrownedVisorWater", MeshKit.Box(new Vector3(0.14f, 0.025f, 0.006f)), Mat.Glow, new Vector3(0f, 0.04f, 0.175f))));
            var all = new List<Renderer>();
            if (rig.GlowRenderers != null) all.AddRange(rig.GlowRenderers);
            all.AddRange(glow);
            rig.GlowRenderers = all.ToArray();
            rig.GlowColor = DrownedSea * 1.6f;
            rig.RefreshGlow();
            if (health != null) HitZones.Forget(health);
            if (drownedDrip == null) drownedDrip = StartCoroutine(DrownedDripping(rig));
        }

        private static Renderer DrownedGlowing(GameObject g)
        {
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = ArtLibrary.Get(Mat.Glow);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtLibrary.SetGlow(r, DrownedSea * 1.6f);
            return r;
        }

        private IEnumerator DrownedDripping(HumanoidRig rig)
        {
            var wait = new WaitForSeconds(0.1f);
            while (rig != null && rig.Head != null && !IsDead)
            {
                float s = rig.transform.lossyScale.y;
                var at = rig.Head.TransformPoint(new Vector3(Random.Range(-0.07f, 0.07f), 0.03f, 0.18f));
                Vfx.Spawn(DrownedDropMesh, Mat.Glow, at, Vector3.down * 0.5f, 0.7f, 0.035f * s, 0.012f * s, DrownedSea, 9f, 0.3f);
                yield return wait;
            }
            drownedDrip = null;
        }

        private void DrownedBuildKit(byte form)
        {
            var opener = Cut(RigAction.Windup, RigAction.Swing, 0.7f, 150f, 3.8f, 1f);
            var fork = Cut(RigAction.Backhand, RigAction.Backhand, 0.5f, 140f, 3.8f, 0.9f);
            fork.Far = new[] { DrownedHurl(0.6f) };
            fork.FarAt = 4.5f;
            var steps = form >= 1
                ? new[] { opener, fork, Lane(RigAction.Thrust, RigAction.Thrust, 0.55f, 7f, 1.6f, 1f, 3f), DrownedHurl(0.8f) }
                : new[] { opener, fork, DrownedHurl(0.8f) };
            Kit.Add(new ComboString { Steps = steps, Weight = 0.6f, MinRange = 0f, MaxRange = 4f, Punish = DrownedHurlHaul, RecoverPose = RigAction.Siphon });
            var sweep = Cut(RigAction.WindSweep, RigAction.SweepStrike, 0.85f, 230f, 5.6f, 1.1f);
            sweep.Knock = 9f;
            Kit.Add(new ComboString { Steps = new[] { sweep }, Weight = 0.5f, MinRange = 3.5f, MaxRange = 5.6f, Recover = 1.2f, Cooldown = 7f, RecoverPose = RigAction.Recover });
            Kit.Add(new ComboString { Steps = new[] { Lane(RigAction.Thrust, RigAction.Thrust, 0.65f, 7f, 1.6f, 1f, 4f) }, Weight = 0.5f, MinRange = 4f, MaxRange = 7f, Recover = 1f, Cooldown = 6f, RecoverPose = RigAction.Recover });
        }

        private ComboStep DrownedHurl(float windup)
        {
            var hurl = Area(RigAction.Hurl, RigAction.Hurl, windup, 2.6f, DrownedHurlAhead, 1.3f);
            hurl.OnRelease = (origin, dir) => DrownedAnchorCastRpc(origin + dir * DrownedHurlAhead, 0.12f, DrownedHurlHaul, true);
            return hurl;
        }

        private void DrownedPhaseGate(int index)
        {
            drownedStage = index + 1;
            DrownedStopRiptide();
            switch (index)
            {
                case 0:
                    Transition("High Tide", "The tide comes for you.", 1.6f, () =>
                    {
                        SummonOf(minionPrefab, 1, 4.5f, 1f, true);
                        DrownedStartRiptide(999f);
                    }, RigAction.Roar);
                    break;
                case 1:
                    ChangeForm("Drowned in Full", "Down. Into. The. DARK.", 1, 2.6f, () => DrownedStartRiptide(999f));
                    break;
                default:
                    Transition("Down Into the Dark", "Sink with me.", 1.4f, () =>
                    {
                        PacePhase = 0.85f;
                        HoldArenaShifts(999f);
                        DrownedSurge();
                        drownedSurgeAt = Time.time + DrownedSurgeEvery;
                        DrownedStartRiptide(999f);
                    }, RigAction.Roar);
                    break;
            }
        }

        private void DrownedBeginAttack() => base.BeginAttack();

        private bool DrownedSpecial(float distanceToTarget)
        {
            if (drownedFarSince >= 0f && Time.time - drownedFarSince >= DrownedAnchorAfter && Time.time >= drownedAnchorReady && DrownedCastAnchor(false)) return true;
            if (drownedStage == 1 && DrownedBurstRunning) return false;
            if (distanceToTarget <= DrownedTideRange && Time.time >= nextSpecial)
            {
                DrownedBeginTide(Form.Value >= 1);
                return true;
            }
            return base.ChooseSpecialAttack(distanceToTarget);
        }

        private bool DrownedDebugSecond() => ServerDebugAnchor();

        public bool ServerDebugAnchor()
        {
            if (!IsServer || IsDead) return false;
            if (target == null) target = PickTarget();
            AbortCombo();
            drownedTideAt = -1f;
            drownedDonutAt = -1f;
            return DrownedCastAnchor(true);
        }

        public bool ServerDebugRiptide()
        {
            if (!IsServer || IsDead) return false;
            if (target == null) target = PickTarget();
            DrownedStartRiptide(8f);
            return true;
        }

        public bool ServerDebugBlackTide(bool donut)
        {
            if (!IsServer || IsDead || drownedTideAt > 0f || drownedDonutAt > 0f || drownedAnchorAt > 0f) return false;
            AbortCombo();
            DrownedBeginTide(donut);
            return true;
        }

        public bool ServerDebugSurge() => IsServer && !IsDead && DrownedSurge();

        private bool DrownedUpdate()
        {
            DrownedTickRiptide();
            if (drownedSurgeAt > 0f && Time.time >= drownedSurgeAt)
            {
                drownedSurgeAt = Time.time + DrownedSurgeEvery;
                DrownedSurge();
            }
            bool far = target != null && FlatDistance(target.transform.position) > DrownedAnchorRange;
            if (!far) drownedFarSince = -1f;
            else if (drownedFarSince < 0f) drownedFarSince = Time.time;
            if (drownedAnchorAt > 0f)
            {
                DrownedHalt();
                if (Time.time >= drownedAnchorAt) DrownedAnchorLand();
                return true;
            }
            if (drownedTideAt < 0f && drownedDonutAt < 0f) return false;
            DrownedHalt();
            if (drownedTideAt > 0f)
            {
                if (Time.time >= drownedTideAt) DrownedTideLand();
            }
            else if (Time.time >= drownedDonutAt) DrownedDonutLand();
            return true;
        }

        private void DrownedStun(float seconds)
        {
            if (drownedTideAt > 0f)
            {
                drownedTideAt = -1f;
                drownedDonutAt = -1f;
                CancelTelegraphRpc();
            }
            if (drownedAnchorAt > 0f) DrownedDropAnchor();
            base.ServerStun(Mathf.Min(seconds, StunCap));
        }

        private void DrownedBroken()
        {
            drownedTideAt = -1f;
            drownedDonutAt = -1f;
            drownedFarSince = -1f;
            if (drownedAnchorAt > 0f) DrownedDropAnchor();
        }

        private void DrownedHalt()
        {
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        }

        private void DrownedStartRiptide(float duration)
        {
            DrownedStopRiptide();
            bool late = drownedStage >= 2;
            drownedRamped = late;
            drownedBurstCued = false;
            drownedStageAt = Time.time;
            drownedRiptide = StartPattern(new Pattern
            {
                Arms = 22, Interval = 0.9f, Burst = late ? 4 : 3, BurstRest = late ? 4f : 5f, Speed = 7.5f, Spin = 360f / 44f,
                GapWidth = 55f, GapAimed = true, GapSpin = drownedStage >= 3 ? 45f : 30f, Damage = Hit(0.45f), Kind = ProjectileKind.Frostbolt,
                Persistent = true, Duration = duration, WarnSeconds = 0.8f, Range = 24f,
            });
            RiptideBursts++;
        }

        private void DrownedStopRiptide()
        {
            if (drownedRiptide != null) StopPattern(drownedRiptide);
            drownedRiptide = null;
        }

        private bool DrownedBurstRunning => drownedRiptide != null && drownedRiptide.NextAt - Time.time <= drownedRiptide.Interval + 0.01f;

        private void DrownedTickRiptide()
        {
            var p = drownedRiptide;
            if (p == null) return;
            if (Time.time - p.Started >= p.Duration)
            {
                drownedRiptide = null;
                return;
            }
            bool between = p.Volleys % Mathf.Max(1, p.Burst) == 0;
            if (!between) drownedBurstCued = false;
            else if (!drownedBurstCued && p.NextAt - Time.time <= DrownedBurstCue)
            {
                drownedBurstCued = true;
                GatherRpc(DrownedBurstCue, 0.6f);
                DrownedRiptideRpc(transform.position);
            }
            if (drownedRamped || Time.time - drownedStageAt < DrownedRiptideRamp || DrownedBurstRunning) return;
            p.Burst = 4;
            p.Volleys = 0;
            drownedRamped = true;
        }

        private bool DrownedSurge()
        {
            int before = ArenaShiftsCast;
            ArenaShiftNow(2);
            if (ArenaShiftsCast == before) return false;
            DrownedSurges++;
            DrownedSurgeRpc(transform.position);
            return true;
        }

        private bool DrownedCastAnchor(bool forced)
        {
            if (target == null || Dashing || drownedAnchorAt > 0f || !agent.enabled || !agent.isOnNavMesh) return false;
            var from = transform.position;
            float flight = Tell(DrownedAnchorFlight);
            var aim = target.TryGetComponent<PlayerLife>(out var quarry) ? PredictedFeet(quarry, flight) : target.transform.position;
            var dir = aim - from;
            dir.y = 0f;
            float dist = dir.magnitude;
            dir = dist > 0.1f ? dir / dist : transform.forward;
            float reach = forced ? Mathf.Max(dist - DrownedAnchorShort, DrownedForcedReach) : dist - DrownedAnchorShort;
            if (reach < DrownedForcedReach) return false;
            var point = from + dir * reach;
            if (NavMesh.SamplePosition(point, out var hit, 2f, NavMesh.AllAreas)) point = hit.position;
            transform.rotation = Quaternion.LookRotation(dir);
            drownedAnchorPoint = point;
            drownedAnchorAt = Time.time + flight;
            drownedAnchorReady = Time.time + DrownedAnchorEvery;
            drownedFarSince = -1f;
            float reel = reach / DrownedReelSpeed;
            busyUntil = drownedAnchorAt + 0.2f;
            DrownedHalt();
            PlayHeldRpc(RigAction.Hurl, 0.7f, 0.9f, Mathf.Max(0f, flight - 0.7f));
            TintedKeyedCircleRpc(point, DrownedAnchorRadius, flight, Telegraph.Frost);
            FreeLineTelegraphRpc(from, dir, reach, DrownedChainWidth, flight + reel);
            DrownedAnchorCastRpc(point, flight, reel + 0.3f, false);
            Anchors++;
            SecondMoves++;
            return true;
        }

        private void DrownedAnchorLand()
        {
            drownedAnchorAt = -1f;
            var at = drownedAnchorPoint;
            foreach (var v in CombatQuery.Circle(at + Vector3.up * 0.9f, DrownedAnchorRadius, Team.Players))
            {
                v.ServerDamage(Hit(1.1f), at + Vector3.up, NetworkObjectId);
                var away = v.transform.position - at;
                away.y = 0f;
                KnockPlayer(v, (away.sqrMagnitude > 0.01f ? away.normalized : transform.forward) * 7f + Vector3.up * 4f);
            }
            DrownedAnchorLandRpc(at);
            if (!DashTo(at, DrownedReelSpeed, 0f, DrownedChainWidth, 0.8f, RigAction.Charge, 0f, () => StartCombo(DrownedReel))) DrownedAnchorDropRpc();
        }

        private void DrownedDropAnchor()
        {
            drownedAnchorAt = -1f;
            CancelTelegraphRpc();
            DrownedAnchorDropRpc();
        }

        private void DrownedBeginTide(bool donut)
        {
            float tell = Tell(DrownedTideWindup);
            float after = donut ? Tell(DrownedDonutDelay) : 0f;
            drownedTideCentre = transform.position;
            drownedTideAt = Time.time + tell;
            drownedTideDonut = donut;
            busyUntil = drownedTideAt + after + 0.2f;
            nextSpecial = Time.time + DrownedTideEvery * Pace;
            DrownedHalt();
            PlayHeldRpc(RigAction.Plant, 1.2f, 0.5f, 0.4f + after);
            TintedKeyedCircleRpc(drownedTideCentre, DrownedTideRadius, tell, Telegraph.Frost);
            DrownedTideCueRpc(drownedTideCentre, tell + after);
            BlackTides++;
        }

        private void DrownedTideLand()
        {
            drownedTideAt = -1f;
            var c = drownedTideCentre;
            foreach (var v in CombatQuery.Circle(c + Vector3.up * 0.9f, DrownedTideRadius, Team.Players)) DrownedSoak(v, Hit(1.4f), c);
            DrownedTideFxRpc(c, 0f, DrownedTideRadius);
            if (!drownedTideDonut)
            {
                OpenPunish(DrownedTidePunish, RigAction.Plant);
                return;
            }
            float delay = Tell(DrownedDonutDelay);
            drownedDonutAt = Time.time + delay;
            RingTelegraphRpc(c, DrownedTideRadius, DrownedDonutOuter, delay, true);
            SafeCircleRpc(c, DrownedTideRadius, delay);
        }

        private void DrownedDonutLand()
        {
            drownedDonutAt = -1f;
            var c = drownedTideCentre;
            foreach (var p in Standing())
            {
                if (!Reaches(p)) continue;
                var d = p.transform.position - c;
                d.y = 0f;
                float r = d.magnitude, body = p.Health.BodyRadius;
                if (r >= DrownedTideRadius - body && r <= DrownedDonutOuter + body) DrownedSoak(p.Health, Hit(0.8f), c);
            }
            TideDonuts++;
            DrownedTideFxRpc(c, DrownedTideRadius, DrownedDonutOuter);
            OpenPunish(DrownedTidePunish, RigAction.Plant);
        }

        private void DrownedSoak(Health victim, float dmg, Vector3 from)
        {
            victim.ServerDamage(dmg, from + Vector3.up, NetworkObjectId);
            if (victim.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerFrostbite(3f);
        }

        private Transform DrownedHeldAnchor() => Rig != null && Rig.ArmL != null ? Rig.ArmL.Find("Anchor") : null;

        private Vector3 DrownedHand() => Rig != null && Rig.ArmL != null ? Rig.ArmL.TransformPoint(new Vector3(0f, -0.62f, 0.04f)) : transform.position + Vector3.up * 2.4f;

        private void DrownedEndAnchorFx()
        {
            if (drownedAnchorFx != null) StopCoroutine(drownedAnchorFx);
            drownedAnchorFx = null;
            if (drownedAnchorRoot != null) Destroy(drownedAnchorRoot.gameObject);
            drownedAnchorRoot = null;
            var held = DrownedHeldAnchor();
            if (held != null) held.gameObject.SetActive(true);
        }

        private IEnumerator DrownedAnchorFly(Vector3 to, float flight, float hold, bool haul)
        {
            float scale = Rig != null ? Rig.transform.lossyScale.y : 1f;
            var root = new GameObject("DrownedAnchorFx").transform;
            drownedAnchorRoot = root;
            Destroy(root.gameObject, flight + hold + 1f);
            var held = DrownedHeldAnchor();
            Transform flyer;
            if (held != null)
            {
                flyer = Instantiate(held.gameObject, held.position, held.rotation, root).transform;
                flyer.localScale = held.lossyScale;
                held.gameObject.SetActive(false);
            }
            else flyer = MeshKit.Part(root, "Anchor", MeshKit.Box(new Vector3(0.3f, 0.5f, 0.08f) * scale), Mat.Steel, DrownedHand()).transform;
            bool glowing = Form.Value >= 1;
            var links = new Transform[DrownedLinks];
            for (int i = 0; i < links.Length; i++)
            {
                var link = MeshKit.Part(root, "Link", DrownedLinkMesh, glowing ? Mat.Glow : Mat.Steel, flyer.position);
                var r = link.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (glowing) ArtLibrary.SetGlow(r, DrownedSea * 1.6f);
                else ArtLibrary.Tint(r, DrownedIron);
                links[i] = link.transform;
            }
            var from = flyer.position;
            var land = Vfx.Floor(to) + Vector3.up * 0.3f * scale;
            float arc = Mathf.Max(1f, Vector3.Distance(from, land) * 0.15f);
            for (float t = 0f; t < flight; t += Time.deltaTime)
            {
                float k = t / flight;
                flyer.position = Vector3.Lerp(from, land, k) + Vector3.up * (4f * arc * k * (1f - k));
                flyer.Rotate(0f, 0f, 540f * Time.deltaTime, Space.Self);
                DrownedLay(links, DrownedHand(), flyer.position, scale);
                yield return null;
            }
            flyer.position = land;
            if (haul)
            {
                Sfx.Play(Sound.Splash, land, 0.9f, 0.8f);
                Vfx.Ring(Vfx.Floor(to) + Vector3.up * 0.05f, 2.6f, DrownedTide, 0.4f);
            }
            for (float t = 0f; t < hold; t += Time.deltaTime)
            {
                if (haul) flyer.position = Vector3.Lerp(land, DrownedHand(), Mathf.SmoothStep(0f, 1f, t / hold));
                DrownedLay(links, DrownedHand(), flyer.position, scale);
                yield return null;
            }
            drownedAnchorFx = null;
            DrownedEndAnchorFx();
        }

        private static void DrownedLay(Transform[] links, Vector3 a, Vector3 b, float scale)
        {
            var span = b - a;
            float length = span.magnitude;
            var rot = length > 0.01f ? Quaternion.LookRotation(span / length) : Quaternion.identity;
            float sag = Mathf.Min(0.8f, length * 0.06f);
            float stretch = Mathf.Max(scale, length / links.Length * 0.85f / 0.07f);
            for (int i = 0; i < links.Length; i++)
            {
                float u = (i + 0.5f) / links.Length;
                links[i].SetPositionAndRotation(Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4f * u * (1f - u)), rot * Quaternion.Euler(90f, i % 2 == 0 ? 0f : 90f, 0f));
                links[i].localScale = new Vector3(scale, stretch, scale);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DrownedAnchorCastRpc(Vector3 to, float flight, float hold, bool haul)
        {
            Sfx.Play(Sound.Chain, transform.position + Vector3.up * 2f, 1f, haul ? 1.1f : 0.8f);
            Sfx.Play(Sound.Swing, transform.position + Vector3.up * 2f, 0.8f, 0.6f);
            DrownedEndAnchorFx();
            drownedAnchorFx = StartCoroutine(DrownedAnchorFly(to, flight, hold, haul));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DrownedAnchorDropRpc() => DrownedEndAnchorFx();

        [Rpc(SendTo.ClientsAndHost)]
        private void DrownedAnchorLandRpc(Vector3 at)
        {
            var floor = Vfx.Floor(at) + Vector3.up * 0.05f;
            Sfx.Play(Sound.Slam, floor, 1f, 0.7f);
            Sfx.Play(Sound.Splash, floor + Vector3.up, 0.9f, 0.8f);
            Sfx.Play(Sound.Chain, transform.position + Vector3.up * 2f, 1f, 0.6f);
            Vfx.Ring(floor, DrownedAnchorRadius, DrownedTide, 0.45f);
            Vfx.Smoke(floor, 4, 1.2f, 1f);
            Vfx.Embers(floor + Vector3.up * 0.2f, 12, DrownedTide, 4f, 0.06f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DrownedTideCueRpc(Vector3 at, float seconds)
        {
            var floor = Vfx.Floor(at) + Vector3.up * 0.05f;
            Sfx.Play(Sound.Splash, floor + Vector3.up, 1f, 0.55f);
            Sfx.Play(Sound.Frost, floor + Vector3.up * 2f, 0.7f, 0.6f);
            Vfx.Ring(floor, 1.6f, DrownedTide, seconds);
            Vfx.Embers(floor + Vector3.up * 0.2f, 16, DrownedTide, 1.2f, 0.06f, seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DrownedTideFxRpc(Vector3 at, float inner, float outer)
        {
            var floor = Vfx.Floor(at) + Vector3.up * 0.05f;
            Sfx.Play(Sound.Shatter, floor + Vector3.up, 1f, inner > 0f ? 0.55f : 0.7f);
            Sfx.Play(Sound.Splash, floor + Vector3.up, 1f, 0.7f);
            Vfx.Ring(floor, outer, DrownedTide, 0.5f);
            if (inner <= 0f) Vfx.IceSpikes(at, outer, 22, DrownedTide);
            else
                for (int i = 0; i < 12; i++)
                    Vfx.IceSpikes(at + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * ((inner + outer) * 0.5f), (outer - inner) * 0.5f, 3, DrownedTide);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < outer + 6f) local.AddShake(0.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DrownedRiptideRpc(Vector3 at)
        {
            Sfx.Play(Sound.Splash, at + Vector3.up * 2f, 1f, 0.6f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, 6f, DrownedTide, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DrownedSurgeRpc(Vector3 at)
        {
            Sfx.Play(Sound.Roar, at + Vector3.up * 3f, 0.8f, 0.6f);
            Sfx.Play(Sound.Splash, at + Vector3.up, 1f, 0.45f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, 12f, DrownedTide, 0.9f);
        }
    }
}
