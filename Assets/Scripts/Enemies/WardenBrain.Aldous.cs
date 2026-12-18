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
        private static readonly BossTactics AldousTactics = new BossTactics { Move = MoveStyle.Strafe, MoveEvery = 8f, Role = RoleKind.Soak, RoleName = "HOLD THE LINE", RoleEvery = 24f, RoleHit = 1f, RoleCount = 1, RoleAilment = Deepbound.Player.Ailment.Sundered, AilmentSeconds = 8f, Gimmick = GimmickKind.Quadrants, GimmickName = "THE KING'S COURT", GimmickGate = 1, GimmickEvery = 32f, GimmickHit = 1f, GimmickAilment = Deepbound.Player.Ailment.Bleeding, Tint = new Color(1f, 0.8f, 0.35f) };

        private const string AldousHint = "Kicks break a raised guard.";
        private const string AldousSecondHint = "The lances pass between the shields. Flank the line.";
        private const float AldousScale = 2.1f;
        private static readonly float[] AldousGates = { 0.75f, 0.45f, 0.2f };
        private static float AldousShockwaveCooldown => 0f;
        private static Color AldousShockwaveColor => new Color(1f, 0.6f, 0.3f);
        private static ProjectileKind? AldousQuickKind => null;
        private static bool AldousHunts => false;
        private static bool AldousCrushes => false;
        private static bool AldousPulls => false;
        private static bool AldousDooms => false;
        private static bool AldousLanceFans => false;
        private static bool AldousAutoDash => false;
        private static float AldousFuryAfter => 285f;
        private float AldousHugLimit => base.HugLimit;
        private bool AldousWeakPointStartsOpen => base.WeakPointStartsOpen;
        private DashStyle AldousDash => base.Dash;

        public const float AldousGuardArc = 60f, AldousGuardSolo = 0.6f, AldousGuardParty = 0.4f, AldousPhalanxGuard = 0.2f;
        public const float AldousCounterReach = 4f, AldousCounterWindow = 3f, AldousBreakWindow = 6f, AldousBreakShare = 0.025f, AldousBreakStagger = 0.2f, AldousBreakPunish = 2.2f;
        public const int AldousCounterHits = 4;
        public const float AldousBreakPoints = 3f, AldousKickPoints = 2f, AldousHeavyPoints = 1f;
        public const float AldousLungeMin = 7f, AldousLungeMax = 14f, AldousLungeEvery = 8f, AldousLungeSpeed = 22f, AldousLungeTell = 0.9f, AldousLungeMiss = 1.2f;
        public const float AldousChargeMin = 6f, AldousChargeMax = 14f, AldousChargeEvery = 10f, AldousChargeStride = 6f, AldousChargeSpeed = 20f, AldousChargeGap = 0.5f, AldousChargeTell = 0.6f, AldousChargeLastHold = 0.4f, AldousChargePunish = 1.6f;
        public const float AldousLineAhead = 5f, AldousLineSpacing = 3f, AldousLineBehind = 3f, AldousLineStep = 0.2f, AldousLineAdvance = 1f, AldousLineWheel = 25f, AldousLineHalt = 3f;
        public const float AldousLanceEvery = 2.4f, AldousLanceGrow = 6f, AldousLanceLength = 20f, AldousLanceWidth = 1.4f, AldousLanceTell = 1f, AldousLanceHit = 0.8f;
        public const float AldousFanEvery = 12f, AldousFanEveryLast = 9f, AldousFanSpread = 30f, AldousFanStep = 15f, AldousFanGap = 0.9f, AldousFanHit = 0.9f, AldousFanRecover = 0.6f;
        public const int AldousFanVolleys = 3, AldousLanceExtras = 2;
        private const float AldousRearBehind = 1.5f, AldousLaneWidth = 1.6f, AldousLungeAhead = 2f, AldousClangGap = 0.2f;
        private static readonly Color AldousGold = new Color(1f, 0.78f, 0.32f);

        private static readonly ComboString AldousCounter = new ComboString
        {
            Steps = new[] { new ComboStep { Wind = RigAction.Bash, Hit = RigAction.Bash, Windup = 0.45f, Shape = HitShape.Cone, Arc = 90f, Reach = 3f, Damage = 0.8f, Knock = 9f, HoldAt = ComboHoldAt } },
            Recover = 0.8f, RecoverPose = RigAction.Recover,
        };

        private struct AldousShot { public Vector3 From, Dir; public float Length; }

        public readonly NetworkVariable<bool> GuardUp = new NetworkVariable<bool>();
        public int GuardCounters { get; private set; }
        public int GuardBreaks { get; private set; }
        public int RoyalLances { get; private set; }
        public int LanceLunges { get; private set; }
        public int GuardCharges { get; private set; }

        private readonly List<float> aldousCounterHits = new List<float>();
        private readonly List<Vector2> aldousBreakHits = new List<Vector2>();
        private readonly List<AldousShot> aldousLanes = new List<AldousShot>();
        private readonly HashSet<PlayerLife> aldousStruck = new HashSet<PlayerLife>();
        private readonly List<EnemyBrain> aldousLine = new List<EnemyBrain>();
        private bool aldousGuardHit, aldousPhalanx, aldousLastStand;
        private float aldousGuardRaw, aldousGuardDist, aldousClangAt;
        private float aldousLungeReady, aldousLungeStart, aldousChargeReady, aldousChargeNextAt, aldousFanAt = float.PositiveInfinity;
        private float aldousLanesAt, aldousLanesDmg, aldousStepAt, aldousLanceAt, aldousGrowAt, aldousRearAt;
        private int aldousChargeLeft, aldousFanLeft, aldousFanSign = 1, aldousExtras, aldousSlots;
        private Vector3 aldousLineCentre, aldousLineFwd = Vector3.forward, aldousFanDir = Vector3.forward;
        private EnemyBrain aldousRear;

        private void AldousSpawn()
        {
            nextSpecial = Time.time + 5f;
            aldousLungeReady = Time.time + 5f;
            GuardUp.OnValueChanged += AldousGuardChanged;
            if (Rig != null) Rig.Blocking = GuardUp.Value;
            if (!IsServer) return;
            health.IncomingModifiers.Add(AldousGuardModifier);
            health.DamagedServer += AldousGuardStruck;
        }

        private void AldousGuardChanged(bool was, bool now)
        {
            if (Rig != null) Rig.Blocking = now;
        }

        private void AldousDress(HumanoidRig rig)
        {
            var t = rig.Torso; var head = rig.Head;
            var kettle = head.Find("Helm");
            if (kettle != null) DestroyImmediate(kettle.gameObject);
            var aglow = PlateKit.Armour(rig, new PlateKit.Look { Plate = new Color(0.55f, 0.55f, 0.6f), Trim = new Color(0.8f, 0.62f, 0.28f), Glow = new Color(1f, 0.3f, 0.15f), ClosedHelm = true, Horns = false });
            rig.GlowRenderers = aglow.ToArray();
            rig.GlowColor = new Color(1f, 0.3f, 0.15f);
            var tower = rig.ArmL != null ? rig.ArmL.Find("TowerShield") : null;
            if (tower != null) tower.localScale *= 1.2f;
            rig.StrideLength = 1.6f;
            for (int i = 0; i < 5; i++)
                Tinted(MeshKit.Part(head, "Plume", MeshKit.Box(new Vector3(0.05f, 0.3f - i * 0.03f, 0.06f)), Mat.Cloth, new Vector3(0f, 0.3f + i * 0.04f, -0.02f - i * 0.06f), new Vector3(-30f - i * 12f, 0f, 0f)),
                    new Color(0.7f, 0.08f, 0.1f));
            Tinted(MeshKit.Part(t, "Tabard", MeshKit.Box(new Vector3(0.3f, 0.7f, 0.02f)), Mat.Cloth, new Vector3(0f, 0.1f, 0.215f), new Vector3(-4f, 0f, 0f)), new Color(0.32f, 0.08f, 0.36f));
            MeshKit.Part(t, "TabardCrown", MeshKit.Box(new Vector3(0.14f, 0.07f, 0.01f)), Mat.Gold, new Vector3(0f, 0.3f, 0.23f));
        }

        private void AldousApplyForm(HumanoidRig rig, byte form)
        {
            if (form < 1 || rig.Torso == null || rig.Head == null || rig.Torso.Find("AldousBanner") != null) return;
            new GameObject("AldousBanner").transform.SetParent(rig.Torso, false);
            var glow = new List<Renderer>();
            if (rig.GlowRenderers != null) glow.AddRange(rig.GlowRenderers);
            foreach (Transform c in rig.Head)
                if (c.name == "Plume") glow.Add(AldousGlowing(c.gameObject));
            var crown = rig.Torso.Find("TabardCrown");
            if (crown != null) glow.Add(AldousGlowing(crown.gameObject));
            var tower = rig.ArmL != null ? rig.ArmL.Find("TowerShield") : null;
            if (tower != null)
                foreach (Transform c in tower)
                    if (c.name.StartsWith("Rim") && c.TryGetComponent<Renderer>(out var rim)) rim.sharedMaterial = ArtLibrary.Get(Mat.Gold);
            rig.GlowRenderers = glow.ToArray();
            rig.GlowColor = AldousGold * 1.6f;
            rig.RefreshGlow();
        }

        private static Renderer AldousGlowing(GameObject g)
        {
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = ArtLibrary.Get(Mat.Glow);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtLibrary.SetGlow(r, AldousGold * 1.6f);
            return r;
        }

        private void AldousBuildKit(byte form)
        {
            var bash = Cut(RigAction.Bash, RigAction.Bash, 0.55f, 90f, 2.8f, 0.6f);
            var lunge = Lane(RigAction.Charge, RigAction.Thrust, 0.6f, 7f, AldousLaneWidth, 1.1f, 6f);
            var thrust = Lane(RigAction.Thrust, RigAction.Thrust, 0.5f, 6f, 1.4f, 1f, 2.5f);
            thrust.Track = true;
            thrust.Far = new[] { lunge };
            thrust.FarAt = 4f;
            var plain = Lane(RigAction.Thrust, RigAction.Thrust, 0.5f, 6f, 1.4f, 1f, 2.5f);
            plain.Track = true;
            var delayed = Lane(RigAction.Thrust, RigAction.Thrust, 0.6f, 7f, 1.4f, 1.2f, 3f, 0.5f);
            delayed.Track = true;
            var steps = form >= 1 ? new[] { bash, thrust, plain, delayed } : new[] { bash, thrust, delayed };
            Kit.Add(new ComboString { Steps = steps, Weight = 0.55f, MinRange = 0f, MaxRange = 3.5f, Punish = 1.4f, RecoverPose = RigAction.Recover });
            Kit.Add(new ComboString { Steps = new[] { Cut(RigAction.WindSweep, RigAction.SweepStrike, 0.75f, 180f, 4.4f, 1f) }, Weight = 0.45f, MinRange = 0f, MaxRange = 4.4f, Recover = 1.1f, RecoverPose = RigAction.Recover });
        }

        private void AldousPhaseGate(int index)
        {
            switch (index)
            {
                case 0:
                    HintFeedRpc(AldousSecondHint);
                    Transition("Phalanx", "Shields! Hold the line for the King!", 1.6f, AldousRaisePhalanx, RigAction.Roar);
                    break;
                case 1:
                    AldousEndPhalanx();
                    ChangeForm("Banner of the Throne", "Then I hold the line alone.", 1, 2.6f, () => aldousFanAt = Time.time + 4f);
                    break;
                default:
                    AldousEndPhalanx();
                    Transition("Last of the King's Guard", "I have held this door four hundred years. I can hold it one more hour.", 1.6f, AldousRaiseRearGuard, RigAction.Roar);
                    break;
            }
        }

        private void AldousBeginAttack() => WardenSwing();

        private bool AldousSpecial(float distanceToTarget)
        {
            if (aldousPhalanx || aldousChargeLeft > 0 || target == null) return false;
            if (Form.Value >= 1)
            {
                if (Time.time >= aldousFanAt) { AldousStartFan(); return true; }
                if (distanceToTarget < AldousChargeMin || distanceToTarget > AldousChargeMax || Time.time < aldousChargeReady || !AldousSees()) return false;
                aldousChargeReady = Time.time + AldousChargeEvery;
                aldousChargeLeft = 3;
                aldousChargeNextAt = Time.time;
                GuardCharges++;
                AldousCryRpc(0.85f);
                return true;
            }
            if (distanceToTarget < AldousLungeMin || distanceToTarget > AldousLungeMax || Time.time < aldousLungeReady || !AldousSees()) return false;
            return AldousLanceLunge();
        }

        private bool AldousSees() => CombatQuery.ClearLine(transform.position + Vector3.up * 1.2f, target);

        private bool AldousDebugSecond()
        {
            if (target == null) target = PickTarget();
            if (target == null) return false;
            AbortCombo();
            AldousCancelVolleys();
            aldousChargeLeft = 0;
            return AldousLanceLunge();
        }

        public bool ServerDebugGuard(Health toward)
        {
            if (!IsServer || IsDead || act != 2) return false;
            AbortCombo();
            AldousCancelVolleys();
            aldousChargeLeft = 0;
            attacking = false;
            busyUntil = Time.time;
            aldousCounterHits.Clear();
            aldousBreakHits.Clear();
            if (toward != null)
            {
                target = toward;
                var to = AldousFlat(toward.transform.position - transform.position);
                transform.rotation = Quaternion.LookRotation(to);
            }
            bool up = !Punished && !Broken.Value && CurrentStance == Stance.Normal;
            GuardUp.Value = up;
            return up;
        }

        private bool AldousUpdate()
        {
            GuardUp.Value = AldousGuardRaised();
            AldousResolveLanes();
            AldousTickRear();
            if (aldousPhalanx) { AldousTickPhalanx(); return true; }
            if (aldousChargeLeft > 0) return AldousTickCharge();
            if (aldousFanLeft > 0 || aldousLanes.Count > 0)
            {
                if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
                return true;
            }
            return false;
        }

        private bool AldousGuardRaised()
        {
            if (Punished || Broken.Value || ComboRunning || CurrentStance != Stance.Normal) return false;
            if (aldousPhalanx) return true;
            return !Dashing && !attacking && !Casting && Time.time >= busyUntil && aldousChargeLeft == 0 && aldousFanLeft == 0 && aldousLanes.Count == 0;
        }

        private bool AldousGuarding => GuardUp.Value && !Punished && !Broken.Value && !IsStunned && !Immune && !ComboRunning && !Dashing && !attacking;

        private void AldousStun(float seconds)
        {
            if (Dashing || AldousGuarding || Punished) return;
            AldousCancelVolleys();
            aldousChargeLeft = 0;
            base.ServerStun(Mathf.Min(seconds, StunCap));
        }

        private void AldousBroken()
        {
            AldousCancelVolleys();
            aldousChargeLeft = 0;
            aldousCounterHits.Clear();
            aldousBreakHits.Clear();
            GuardUp.Value = false;
        }

        private void AldousCancelVolleys()
        {
            if (aldousLanes.Count == 0 && aldousFanLeft == 0) return;
            aldousLanes.Clear();
            aldousFanLeft = 0;
            CancelTelegraphRpc();
        }

        private float AldousGuardModifier(float dmg, Vector3 from)
        {
            aldousGuardHit = false;
            if (dmg >= KillDamage) return dmg;
            bool line = aldousPhalanx && !Broken.Value && !Punished && AldousLineStands();
            bool guarding = AldousGuarding;
            if (!line && !guarding) return dmg;
            var to = AldousFlatRaw(from - transform.position);
            if (to.sqrMagnitude < 0.25f || Vector3.Angle(transform.forward, to) >= AldousGuardArc) return dmg;
            if (guarding)
            {
                aldousGuardHit = true;
                aldousGuardRaw = dmg;
                aldousGuardDist = to.magnitude;
            }
            if (Time.time >= aldousClangAt)
            {
                aldousClangAt = Time.time + AldousClangGap;
                AldousGuardRpc();
            }
            return dmg * (line ? AldousPhalanxGuard : scaledPlayers <= 1 ? AldousGuardSolo : AldousGuardParty);
        }

        private void AldousGuardStruck(float lost, ulong attackerId)
        {
            if (!aldousGuardHit) return;
            aldousGuardHit = false;
            float now = Time.time;
            string tag = Health.InTagName;
            float points = tag == "Kick" || tag == "Bash" ? AldousKickPoints : aldousGuardRaw >= health.Max.Value * AldousBreakShare ? AldousHeavyPoints : 0f;
            if (points > 0f)
            {
                ServerAddStagger(AldousBreakStagger);
                if (Broken.Value) return;
                aldousBreakHits.RemoveAll(h => now - h.x > AldousBreakWindow);
                aldousBreakHits.Add(new Vector2(now, points));
                float total = 0f;
                foreach (var h in aldousBreakHits) total += h.y;
                if (total >= AldousBreakPoints)
                {
                    AldousBreakGuard();
                    return;
                }
            }
            if (aldousGuardDist > AldousCounterReach) return;
            aldousCounterHits.RemoveAll(t => now - t > AldousCounterWindow);
            aldousCounterHits.Add(now);
            if (aldousCounterHits.Count >= AldousCounterHits) AldousGuardCounter(attackerId);
        }

        private void AldousBreakGuard()
        {
            aldousBreakHits.Clear();
            aldousCounterHits.Clear();
            GuardBreaks++;
            GuardUp.Value = false;
            AldousGuardBreakRpc();
            OpenPunish(AldousBreakPunish);
        }

        private void AldousGuardCounter(ulong attackerId)
        {
            aldousCounterHits.Clear();
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(attackerId, out var no) && no.TryGetComponent<Health>(out var who) && who.Team == Team.Players && who.IsAlive) target = who;
            if (!StartCombo(AldousCounter)) return;
            GuardCounters++;
            GuardUp.Value = false;
            AldousCounterRpc();
        }

        private bool AldousLanceLunge()
        {
            var dir = AldousFlat(target.transform.position - transform.position);
            aldousLungeStart = Time.time;
            if (!DashTo(target.transform.position + dir * AldousLungeAhead, AldousLungeSpeed, AldousLungeTell, AldousLaneWidth, 1.2f, RigAction.Charge, 0f, AldousLungeLanded)) return false;
            LanceLunges++;
            aldousLungeReady = Time.time + AldousLungeEvery;
            AldousCryRpc(1f);
            return true;
        }

        private void AldousLungeLanded()
        {
            PlayActionRpc(RigAction.Thrust, 0.35f);
            AldousThrustRpc(transform.position, transform.forward, 2.5f, true);
            foreach (var p in Standing())
                if (p.Health.LastHitFrom == NetworkObjectId && p.Health.LastHurtTime >= aldousLungeStart) return;
            busyUntil = Time.time + AldousLungeMiss;
            PlayHeldRpc(RigAction.Recover, 0.4f, 0.5f, AldousLungeMiss - 0.4f);
        }

        private bool AldousTickCharge()
        {
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            if (Dashing) return true;
            if (float.IsPositiveInfinity(aldousChargeNextAt))
            {
                aldousChargeLeft = 0;
                return false;
            }
            if (Time.time < aldousChargeNextAt) return true;
            if (target == null || !target.IsAlive)
            {
                aldousChargeLeft = 0;
                return false;
            }
            var dir = AldousFlat(target.transform.position - transform.position);
            float tell = AldousChargeTell + (aldousChargeLeft == 1 ? AldousChargeLastHold : 0f);
            if (!DashTo(transform.position + dir * AldousChargeStride, AldousChargeSpeed, tell, AldousLaneWidth, 1f, RigAction.Charge, 0f, AldousChargeLanded))
            {
                aldousChargeLeft = 0;
                return false;
            }
            aldousChargeNextAt = float.PositiveInfinity;
            return true;
        }

        private void AldousChargeLanded()
        {
            PlayActionRpc(RigAction.Thrust, 0.35f);
            AldousThrustRpc(transform.position, transform.forward, 2.5f, true);
            aldousChargeLeft--;
            if (aldousChargeLeft > 0) { aldousChargeNextAt = Time.time + AldousChargeGap; return; }
            OpenPunish(AldousChargePunish);
        }

        private void AldousStartFan()
        {
            aldousFanAt = Time.time + (aldousLastStand ? AldousFanEveryLast : AldousFanEvery);
            aldousFanDir = AldousFlat(target.transform.position - transform.position);
            transform.rotation = Quaternion.LookRotation(aldousFanDir);
            aldousFanSign = Random.value < 0.5f ? -1 : 1;
            aldousFanLeft = AldousFanVolleys;
            RoyalLances++;
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            PlayHeldRpc(RigAction.Plant, 0.6f, 0.5f, 2.4f);
            AldousCryRpc(0.75f);
            AldousFanVolley(Tell(AldousLanceTell));
        }

        private void AldousFanVolley(float tell)
        {
            int volley = AldousFanVolleys - aldousFanLeft;
            var from = transform.position + Vector3.up * 0.05f;
            aldousLanes.Clear();
            for (int i = -1; i <= 1; i++)
            {
                var dir = Quaternion.Euler(0f, i * AldousFanSpread + aldousFanSign * AldousFanStep * volley, 0f) * aldousFanDir;
                AldousQueueLane(from, dir, LanceReach(from, dir), tell);
            }
            aldousLanesAt = Time.time + tell;
            aldousLanesDmg = Hit(AldousFanHit);
        }

        private void AldousQueueLane(Vector3 from, Vector3 dir, float length, float tell)
        {
            aldousLanes.Add(new AldousShot { From = from, Dir = dir, Length = length });
            LineTelegraphRpc(from, dir, length, AldousLanceWidth, tell);
        }

        private void AldousResolveLanes()
        {
            if (aldousLanes.Count == 0 || Time.time < aldousLanesAt) return;
            aldousStruck.Clear();
            PlayActionRpc(RigAction.Thrust, 0.35f);
            var lift = Vector3.up * 0.9f;
            for (int i = 0; i < aldousLanes.Count; i++)
            {
                var s = aldousLanes[i];
                LaneHit(s.From + lift, s.From + lift + s.Dir * s.Length, AldousLanceWidth * 0.5f, aldousLanesDmg, aldousStruck);
                AldousThrustRpc(s.From, s.Dir, s.Length, i == 0);
            }
            aldousLanes.Clear();
            if (aldousFanLeft <= 0) return;
            aldousFanLeft--;
            if (aldousFanLeft > 0) AldousFanVolley(Tell(AldousFanGap));
            else busyUntil = Time.time + AldousFanRecover;
        }

        private void AldousRaisePhalanx()
        {
            var near = NearestStanding(transform.position);
            aldousLineFwd = near != null ? AldousFlat(near.transform.position - transform.position) : AldousFlat(transform.forward);
            aldousLineCentre = transform.position + aldousLineFwd * AldousLineAhead;
            aldousSlots = scaledPlayers <= 1 ? 2 : 3;
            var spots = new Vector3[aldousSlots];
            for (int i = 0; i < spots.Length; i++) spots[i] = AldousSlot(i);
            aldousLine.Clear();
            aldousLine.AddRange(SummonAt(guardPrefab != null ? guardPrefab : minionPrefab, spots, 1.2f));
            for (int i = 0; i < aldousLine.Count; i++) aldousLine[i].ServerAnchor(spots[i], 999f, false);
            if (aldousLine.Count == 0) return;
            aldousPhalanx = true;
            aldousExtras = 0;
            aldousStepAt = Time.time + AldousLineStep;
            aldousLanceAt = Time.time + 1.3f;
            aldousGrowAt = aldousLanceAt + AldousLanceGrow;
        }

        private Vector3 AldousSlot(int i) => aldousLineCentre + AldousLineRight * ((i - (aldousSlots - 1) * 0.5f) * AldousLineSpacing);

        private Vector3 AldousLineRight => Vector3.Cross(Vector3.up, aldousLineFwd);

        private bool AldousLineStands()
        {
            foreach (var g in aldousLine) if (g != null && !g.IsDead) return true;
            return false;
        }

        private void AldousEndPhalanx()
        {
            foreach (var g in aldousLine) if (g != null && !g.IsDead) g.ServerReleaseAnchor();
            aldousLine.Clear();
            aldousPhalanx = false;
        }

        private void AldousTickPhalanx()
        {
            if (!AldousLineStands())
            {
                AldousEndPhalanx();
                return;
            }
            if (CurrentStance != Stance.Normal || Casting || Punished || ComboRunning)
            {
                aldousLanceAt = Mathf.Max(aldousLanceAt, Time.time + 0.6f);
                if (!ComboRunning && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
                return;
            }
            if (Time.time >= aldousStepAt) AldousStepLine();
            var hold = aldousLineCentre - aldousLineFwd * AldousLineBehind;
            var to = AldousFlatRaw(hold - transform.position);
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                if (to.sqrMagnitude > 0.01f) agent.Move(Vector3.ClampMagnitude(to, moveSpeed * Time.deltaTime));
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(aldousLineFwd), 180f * Time.deltaTime);
            if (Time.time >= aldousGrowAt && aldousExtras < AldousLanceExtras)
            {
                aldousExtras++;
                aldousGrowAt = Time.time + AldousLanceGrow;
            }
            if (Time.time >= aldousLanceAt && aldousLanes.Count == 0) AldousRoyalLance();
        }

        private void AldousStepLine()
        {
            aldousStepAt = Time.time + AldousLineStep;
            var near = NearestStanding(aldousLineCentre);
            if (near != null)
            {
                var want = AldousFlatRaw(near.transform.position - aldousLineCentre);
                if (want.sqrMagnitude > 0.01f) aldousLineFwd = Vector3.RotateTowards(aldousLineFwd, want.normalized, AldousLineWheel * Mathf.Deg2Rad * AldousLineStep, 0f);
                var next = aldousLineCentre + aldousLineFwd * (AldousLineAdvance * AldousLineStep);
                if (want.magnitude > AldousLineHalt && NavMesh.SamplePosition(next, out var hit, 0.6f, NavMesh.AllAreas)) aldousLineCentre = new Vector3(next.x, hit.position.y, next.z);
            }
            for (int i = 0; i < aldousLine.Count; i++)
            {
                var g = aldousLine[i];
                if (g != null && !g.IsDead) g.ServerAnchor(AldousSlot(i), 999f, false);
            }
        }

        private void AldousRoyalLance()
        {
            aldousLanceAt = Time.time + AldousLanceEvery;
            RoyalLances++;
            float tell = Tell(AldousLanceTell);
            var from = transform.position + Vector3.up * 0.05f;
            float half = (aldousSlots - 1) * 0.5f * AldousLineSpacing;
            for (int i = 0; i < aldousSlots - 1; i++) AldousQueueThrough(from, -half + AldousLineSpacing * (i + 0.5f), tell);
            if (aldousExtras >= 1) AldousQueueThrough(from, -half - AldousLineSpacing * 0.5f, tell);
            if (aldousExtras >= 2) AldousQueueThrough(from, half + AldousLineSpacing * 0.5f, tell);
            aldousLanesAt = Time.time + tell;
            aldousLanesDmg = Hit(AldousLanceHit);
            PlayHeldRpc(RigAction.Thrust, 0.7f, 0.4f, 0.3f);
            AldousCryRpc(1.15f);
        }

        private void AldousQueueThrough(Vector3 from, float offset, float tell)
        {
            var dir = AldousFlat(aldousLineCentre + AldousLineRight * offset - from);
            AldousQueueLane(from, dir, AldousLanceLength, tell);
        }

        private void AldousRaiseRearGuard()
        {
            aldousLastStand = true;
            PacePhase = 0.85f;
            aldousFanAt = Mathf.Min(aldousFanAt, Time.time + 4f);
            var spot = transform.position - AldousFlat(transform.forward) * AldousRearBehind;
            var raised = SummonAt(guardPrefab != null ? guardPrefab : minionPrefab, new[] { spot }, 1.2f);
            if (raised.Count == 0) return;
            aldousRear = raised[0];
            aldousRear.ServerAnchor(spot, 999f, true);
            aldousRearAt = Time.time + AldousLineStep;
        }

        private void AldousTickRear()
        {
            if (aldousRear == null) return;
            if (aldousRear.IsDead) { aldousRear = null; return; }
            if (Time.time < aldousRearAt) return;
            aldousRearAt = Time.time + AldousLineStep;
            aldousRear.ServerAnchor(transform.position - AldousFlat(transform.forward) * AldousRearBehind, 999f, true);
        }

        private Vector3 AldousFlat(Vector3 v)
        {
            v.y = 0f;
            if (v.sqrMagnitude > 0.0001f) return v.normalized;
            var f = transform.forward;
            f.y = 0f;
            return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
        }

        private static Vector3 AldousFlatRaw(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void AldousGuardRpc() => Sfx.Play(Sound.Block, transform.position + transform.forward * 0.8f + Vector3.up * 1.6f, 0.8f, 0.75f);

        [Rpc(SendTo.ClientsAndHost)]
        private void AldousGuardBreakRpc()
        {
            var at = transform.position + transform.forward * 0.9f + Vector3.up * 1.6f;
            Sfx.Play(Sound.Shatter, at, 1f, 0.55f);
            Sfx.Play(Sound.Bash, at, 0.8f, 0.6f);
            Vfx.Embers(at, 16, AldousGold, 4.5f, 0.06f, 0.6f);
            Vfx.Flash(at, AldousGold, 3f, 6f, 0.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void AldousCounterRpc()
        {
            var at = transform.position + transform.forward * 0.9f + Vector3.up * 1.6f;
            Sfx.Play(Sound.Block, at, 1f, 1.1f);
            Sfx.Play(Sound.Growl, at, 0.7f, 0.7f);
            Vfx.Embers(at, 8, AldousGold, 3.5f, 0.05f, 0.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void AldousCryRpc(float pitch) => Sfx.Play(Sound.WarCry, transform.position + Vector3.up * 2.4f, 0.7f, pitch);

        [Rpc(SendTo.ClientsAndHost)]
        private void AldousThrustRpc(Vector3 from, Vector3 dir, float length, bool loud)
        {
            var c = Rig != null ? Rig.GlowColor : AldousGold;
            for (float d = 1.5f; d < length; d += 2.5f) Vfx.Embers(from + dir * d + Vector3.up * 0.4f, 2, c, 3f, 0.05f, 0.35f);
            if (!loud) return;
            Sfx.Play(Sound.Swing, from + Vector3.up * 1.2f, 0.9f, 0.6f);
            Sfx.Play(Sound.Bash, from + dir * 2f + Vector3.up, 0.5f, 0.8f);
        }
    }
}
