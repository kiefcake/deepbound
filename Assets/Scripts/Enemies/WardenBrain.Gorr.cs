using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class WardenBrain
    {
        private static readonly BossTactics GorrTactics = new BossTactics { Move = MoveStyle.Leap, MoveEvery = 15f, Role = RoleKind.Soak, RoleName = "BILE GLOBE", RoleEvery = 24f, RoleHit = 1.1f, RoleCount = 1, RoleAilment = Deepbound.Player.Ailment.Rotting, AilmentSeconds = 8f, Gimmick = GimmickKind.Lanes, GimmickName = "PERISTALSIS", GimmickGate = 1, GimmickEvery = 30f, GimmickHit = 1f, GimmickAilment = Deepbound.Player.Ailment.Rotting, Tint = new Color(0.5f, 0.6f, 0.2f) };

        private const string GorrHint = "His belly opens when he falls.";
        private const string GorrSecondHint = "His servants leave rot where they fall. Kill them away from the fight.";
        private const float GorrScale = 1.5f;
        private static readonly float[] GorrGates = { 0.75f, 0.45f, 0.2f };
        private static float GorrShockwaveCooldown => 0f;
        private static Color GorrShockwaveColor => new Color(0.6f, 0.9f, 0.3f);
        private static ProjectileKind? GorrQuickKind => null;
        private static bool GorrHunts => false;
        private static bool GorrCrushes => false;
        private static bool GorrPulls => false;
        private static bool GorrDooms => false;
        private static bool GorrLanceFans => false;
        private static bool GorrAutoDash => false;
        private static float GorrFuryAfter => 390f;
        private float GorrHugLimit => base.HugLimit;
        private static bool GorrWeakPointStartsOpen => false;
        private DashStyle GorrDash => base.Dash;

        public const float RotRadius = 3.2f, RotSeconds = 8f;
        public const float RetchRange = 8.5f, RetchEvery = 6f, RetchWarn = 0.7f, RetchInterval = 0.35f, RetchArc = 70f;
        public const int RetchArms = 9;
        public const float FlopEvery = 9f, FlopTell = 1f, FlopAir = 0.9f, FlopRadius = 4f, FlopPunish = 2.5f, FlopVoidDelay = 1.5f, FlopVoidWarn = 1.8f;
        public const int FlopVoidCells = 2;
        public const float DevourHold = 1.6f, DevourBite = 0.4f, DevourRecover = 1.4f, DevourBreakShare = 0.015f, DevourBreakStagger = 0.25f, DevourThrow = 10f;
        public const float HeelWindup = 0.85f, HeelHold = 0.3f, HeelRadius = 3.6f, HeelDamage = 1.4f, HeelPoison = 5f, HeelPunish = 1.2f, HeelWeight = 0.3f;
        private const int GorrDevourIndex = 1, GorrRotters = 2;
        private const float GorrStompApex = 0.42f, GorrStompLand = 0.58f, GorrFormSeconds = 2.8f, GorrFirstFlop = 2f;
        public const int BloomWaves = 4;
        public const float BloomEvery = 1.7f, BloomTell = 1.2f, BloomRadius = 2.4f, BloomSpacing = 4.8f, BloomLane = 4f, BloomShift = 3f, BloomLead = 0.8f;
        private const int GorrRotCap = 3, GorrBloomPerSide = 7;
        private const float GorrBloomReach = 30f, GorrHoldReach = 1.2f, GorrEscape = 3f, GorrWhiff = 1f;
        private const float GorrRetchWeave = RetchArc / (RetchArms - 1) / 2f;
        private static readonly float[] GorrRetchSpeeds = { 7f, 11f };
        private static readonly float[] GorrSides = { -1f, 1f };
        private static readonly Color GorrBile = new Color(0.55f, 0.9f, 0.25f);
        private static readonly Color GorrFlesh = new Color(0.34f, 0.2f, 0.16f);

        private float gorrNextRotTick, gorrNextFlop, gorrGrabDamage, gorrGrabStagger, gorrHoldUntil = -1f;
        private int gorrStage, gorrGrabToken, gorrHeelToken;
        private bool gorrHeeling, gorrHeelLast;
        private Health gorrGrabbed;
        private Pattern gorrRetch;
        private readonly List<(Vector3 at, float until)> gorrRot = new List<(Vector3, float)>();

        public int RotPools => gorrRot.Count;
        public int BloomEruptions { get; private set; }
        public int RetchVolleys { get; private set; }
        public int HeelCrushes { get; private set; }
        public int Devours { get; private set; }
        public int DevoursBroken { get; private set; }
        public int BellyFlops { get; private set; }
        public int FlopVoidfalls { get; private set; }
        public int AddsRotted { get; private set; }
        public bool Devouring => gorrGrabbed != null;

        public void ServerDebugRot()
        {
            if (IsServer && !IsDead) GorrAddRot(transform.position);
        }

        public void ServerDebugBloom()
        {
            if (IsServer && !IsDead) StartCoroutine(GorrRotBloom());
        }

        public bool ServerDebugRetch() => IsServer && !IsDead && GorrRetch(true);

        public bool ServerDebugDevour()
        {
            if (!IsServer || IsDead) return false;
            GorrInterrupt();
            return ServerDebugCombo(GorrDevourIndex);
        }

        public bool ServerDebugFlop()
        {
            if (!IsServer || IsDead) return false;
            GorrInterrupt();
            return GorrBellyFlop();
        }

        public int ServerDebugRotters() => IsServer && !IsDead ? GorrRaiseRotters() : 0;

        private Vector3 GorrMouth => transform.position + Vector3.up * 1.3f + transform.forward * 1.1f;

        private Vector3 GorrHoldSpot => transform.position + transform.forward * ((health != null ? health.BodyRadius : 1f) + GorrHoldReach);

        private void GorrSpawn()
        {
            nextSpecial = Time.time + 5f;
            if (IsServer) health.DamagedServer += GorrOnDamaged;
        }

        private void GorrDress(HumanoidRig rig)
        {
            var t = rig.Torso;
            GuardianKit.Rot(rig);
            foreach (var (at, r) in new[] { (new Vector3(-0.1f, 0.42f, -0.22f), 0.12f), (new Vector3(0.12f, 0.3f, -0.24f), 0.1f), (new Vector3(0.2f, 0.05f, 0.3f), 0.09f) })
            {
                var sac = MeshKit.Part(t, "PlagueSac", MeshKit.Ball(r, 9, 7), Mat.Glow, at);
                ArtLibrary.SetGlow(sac.GetComponent<Renderer>(), new Color(0.45f, 0.85f, 0.15f) * 0.9f);
            }
            WeakPoint.Add(t, new Vector3(0f, 0.14f, 0.47f), 0.11f, GorrBile);
            GorrSwarm(rig.Head, "Flies", 160f, 0.2f);
        }

        private static void GorrSwarm(Transform head, string name, float speed, float radius)
        {
            var flies = MeshKit.Pivot(head, name, new Vector3(0f, 0.3f, 0f));
            flies.gameObject.AddComponent<Art.Spin>().DegreesPerSecond = speed;
            for (int i = 0; i < 9; i++)
            {
                float ring = radius + (i % 3) * 0.08f;
                MeshKit.Part(flies, "Fly", MeshKit.Ball(0.01f, 4, 3), Mat.Dark, new Vector3(Mathf.Cos(i * 0.7f) * ring, (i % 4) * 0.06f, Mathf.Sin(i * 0.7f) * ring));
            }
        }

        private void GorrApplyForm(HumanoidRig rig, byte form)
        {
            var t = rig.Torso;
            if (form == 0 || t == null || rig.Head == null || t.Find("BellyMaw") != null) return;
            foreach (Transform child in t)
            {
                if (child.name != "PlagueSac" && child.name != "Wound") continue;
                if (child.name == "PlagueSac") Vfx.Embers(child.position, 10, GorrBile, 3f, 0.06f, 0.8f);
                child.gameObject.SetActive(false);
            }
            foreach (var weak in t.GetComponentsInChildren<WeakPoint>())
            {
                weak.gameObject.SetActive(false);
                Destroy(weak.gameObject);
            }
            var maw = MeshKit.Pivot(t, "BellyMaw", new Vector3(0f, 0.14f, 0.44f), new Vector3(90f, 0f, 0f));
            Tinted(MeshKit.Part(maw, "MawLip", MeshKit.Lathe("gorrMawLip", new[] { new Vector2(0.1f, 0f), new Vector2(0.13f, 0.05f), new Vector2(0.19f, 0.07f), new Vector2(0.23f, 0.03f), new Vector2(0.21f, -0.03f) }, 14), Mat.Leather, Vector3.zero), GorrFlesh);
            MeshKit.Part(maw, "MawThroat", MeshKit.Ball(0.12f, 10, 7), Mat.Dark, new Vector3(0f, -0.02f, 0f), Vector3.zero, new Vector3(1f, 0.45f, 1f));
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f;
                var rim = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var tilt = Quaternion.FromToRotation(Vector3.up, -rim + Vector3.up * 0.4f).eulerAngles;
                Tinted(MeshKit.Part(maw, "MawTooth", MeshKit.Cylinder(0.022f, 0f, 0.07f, 5), Mat.Bone, rim * 0.15f + Vector3.up * 0.05f, tilt), new Color(0.8f, 0.76f, 0.6f));
            }
            WeakPoint.Add(maw, new Vector3(0f, 0.01f, 0f), 0.13f, GorrBile);
            GorrSwarm(rig.Head, "Flies2", -220f, 0.3f);
            Vfx.Smoke(t.position, 6, 0.6f, 1.6f);
            Sfx.Play(Sound.Slime, t.position, 1f, 0.5f);
            if (health != null) HitZones.Forget(health);
        }

        private void GorrBuildKit(byte form)
        {
            var bile = Cut(RigAction.Retch, RigAction.Retch, 0.6f, 70f, 5f, 0.9f);
            bile.Track = true;
            bile.OnHit = h => GorrPoison(h, 3f);
            bile.OnRelease = (o, d) => GorrBileFxRpc(o, d, false);
            var retch = Cut(RigAction.Retch, RigAction.Retch, 0.6f, 70f, 5f, 0.9f);
            retch.Track = true;
            retch.OnHit = h => GorrPoison(h, 3f);
            retch.OnRelease = (o, d) => { GorrBileFxRpc(o, d, true); GorrRetch(false); };
            var backhand = Cut(RigAction.Backhand, RigAction.Backhand, 0.5f, 140f, 4f, 0.9f);
            backhand.Track = true;
            backhand.Far = new[] { retch };
            backhand.FarAt = 4.5f;
            Kit.Add(new ComboString
            {
                Steps = new[] { Cut(RigAction.Windup, RigAction.Swing, 0.7f, form == 0 ? 160f : 140f, 4f, 1f), backhand, bile },
                Weight = 0.45f, MinRange = 0f, MaxRange = 4f, Recover = 1.2f, RecoverPose = RigAction.Recover,
            });

            var grab = Cut(RigAction.Grab, RigAction.Grab, 0.8f, 60f, 3.4f, 0.3f);
            grab.OnHit = GorrSeize;
            grab.OnRelease = (o, d) => GorrGrabMissed();
            Kit.Add(new ComboString { Steps = new[] { grab }, Weight = 0.25f, MinRange = 0f, MaxRange = 3.4f, Recover = 0f, RecoverPose = RigAction.Recover });
        }

        private void GorrPhaseGate(int index)
        {
            switch (index)
            {
                case 0:
                    HintFeedRpc(GorrSecondHint);
                    gorrStage = 1;
                    Transition("Rot Rising", "Wake, all of you. Feed.", 1.6f, () => GorrRaiseRotters(), RigAction.Roar);
                    break;
                case 1:
                    gorrStage = 2;
                    GorrInterrupt();
                    Survive("Rot Bloom", "Swell... and burst...", null, 8f);
                    PlayHeldRpc(RigAction.Retch, 1.6f, 0.4f, 6.4f);
                    StartCoroutine(GorrRotBloom());
                    break;
                default:
                    gorrStage = 3;
                    gorrNextFlop = Time.time + GorrFormSeconds + GorrFirstFlop;
                    ChangeForm("The Belly Opens", "Rot... with... me...", 1, GorrFormSeconds, () => PacePhase = 0.85f);
                    break;
            }
        }

        private void GorrBeginAttack()
        {
            float dist = target != null ? FlatDistance(target.transform.position) : 0f;
            if (!gorrHeelLast && dist <= HeelRadius && Random.value < HeelWeight && GorrHeelCrush()) return;
            gorrHeelLast = false;
            base.BeginAttack();
        }

        private bool GorrSpecial(float distanceToTarget)
        {
            if (ComboRunning || Devouring || gorrHeeling) return false;
            if (Form.Value == 1 && Time.time >= gorrNextFlop && GorrBellyFlop())
            {
                gorrNextFlop = Time.time + FlopEvery;
                return true;
            }
            if (Time.time < nextSpecial) return false;
            bool anyRange = gorrStage >= 1 && Form.Value == 0;
            if (!anyRange && distanceToTarget <= RetchRange) return false;
            return GorrRetch(true);
        }

        private bool GorrDebugSecond()
        {
            GorrInterrupt();
            AbortCombo();
            return GorrHeelCrush();
        }

        private bool GorrUpdate()
        {
            GorrTickRot();
            return false;
        }

        private void GorrStun(float seconds)
        {
            GorrInterrupt();
            base.ServerStun(Mathf.Min(seconds, StunCap));
        }

        private void GorrBroken() => GorrInterrupt();

        private void GorrInterrupt()
        {
            if (gorrRetch != null)
            {
                StopPattern(gorrRetch);
                gorrRetch = null;
            }
            if (Devouring) GorrReleaseGrab(false);
            if (!gorrHeeling) return;
            gorrHeeling = false;
            gorrHeelToken++;
            attacking = false;
            if (float.IsPositiveInfinity(busyUntil)) busyUntil = Time.time;
            CancelTelegraphRpc();
        }

        private void GorrHold(float until)
        {
            gorrHoldUntil = until;
            castUntil = until;
            busyUntil = until;
        }

        private void GorrUnhold()
        {
            if (gorrHoldUntil >= 0f && castUntil == gorrHoldUntil)
            {
                castUntil = Time.time;
                busyUntil = Mathf.Min(busyUntil, Time.time);
            }
            gorrHoldUntil = -1f;
        }

        private bool GorrHeelCrush()
        {
            if (!IsServer || IsDead || ComboRunning || Devouring || gorrHeeling || Dashing) return false;
            if (target == null) target = PickTarget();
            if (target != null)
            {
                var to = target.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
            }
            strikeDir = transform.forward;
            float windup = Mathf.Max(MinWindup, Tell(HeelWindup) * Pace) + (target != null ? OffscreenGrace(transform.position, target) : 0f);
            float total = windup + HeelHold;
            gorrHeeling = true;
            gorrHeelLast = true;
            attacking = true;
            strikeAt = float.PositiveInfinity;
            busyUntil = float.PositiveInfinity;
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            CircleTelegraphRpc(transform.position, HeelRadius, total, true);
            PlayHeldRpc(RigAction.Stomp, windup / GorrStompLand, GorrStompApex, HeelHold);
            StartCoroutine(GorrHeel(total, ++gorrHeelToken));
            return true;
        }

        private IEnumerator GorrHeel(float total, int token)
        {
            float release = Time.time + total;
            while (Time.time < release)
            {
                yield return null;
                if (token != gorrHeelToken) yield break;
                if (IsDead || !IsSpawned) { gorrHeeling = false; yield break; }
            }
            gorrHeeling = false;
            attacking = false;
            var at = transform.position;
            foreach (var v in CombatQuery.Circle(at + Vector3.up * 0.9f, HeelRadius, Team.Players))
            {
                if (v == null || !v.IsAlive) continue;
                v.ServerDamage(Hit(HeelDamage), at + Vector3.up, NetworkObjectId);
                GorrPoison(v, HeelPoison);
            }
            HeelCrushes++;
            GorrAddRot(at);
            GorrEruptFxRpc(at, HeelRadius);
            ImpactFxRpc(at, LeapPunishShake);
            busyUntil = Time.time;
            ExposeWeakPoint(HeelPunish);
            OpenPunish(HeelPunish);
        }

        private void GorrPoison(Health h, float seconds)
        {
            if (h.TryGetComponent<PlayerDebuffs>(out var d)) d.ServerPoison(seconds, 3f + 1.5f * scaledDepth);
        }

        private bool GorrRetch(bool warned)
        {
            if (target == null) target = PickTarget();
            if (target == null) return false;
            var flat = target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
            var mouth = GorrMouth;
            var aim = mouth + Quaternion.Euler(0f, -GorrRetchWeave, 0f) * (target.transform.position - mouth);
            float warn = warned ? Tell(RetchWarn) : 0f;
            gorrRetch = StartPattern(new Pattern
            {
                Arms = RetchArms, Arc = RetchArc, Interval = RetchInterval, Burst = 2, BurstRest = 99f, SpeedCycle = GorrRetchSpeeds,
                Spin = GorrRetchWeave, Damage = Hit(0.45f), Kind = ProjectileKind.Spit, Duration = RetchInterval * 2f, Range = 22f,
                WarnSeconds = warned ? RetchWarn : 0f, Origin = _ => GorrMouth,
                AimAt = () => aim,
                OnHit = h => GorrPoison(h, 3f),
            });
            RetchVolleys++;
            nextSpecial = Time.time + RetchEvery;
            if (!warned) return true;
            castUntil = Time.time + warn + RetchInterval * 2f + 0.25f;
            busyUntil = castUntil;
            PlayHeldRpc(RigAction.Retch, warn / 0.6f, 0.65f, RetchInterval + 0.1f);
            GorrRetchCueRpc(mouth, warn);
            return true;
        }

        private void GorrSeize(Health victim)
        {
            if (Devouring || victim == null || !victim.IsAlive || !victim.TryGetComponent<PlayerLife>(out var life) || life.Downed.Value) return;
            gorrGrabbed = victim;
            gorrGrabDamage = 0f;
            gorrGrabStagger = Stagger.Value;
            Devours++;
            StartCoroutine(GorrDevour(victim, ++gorrGrabToken));
        }

        private void GorrGrabMissed()
        {
            if (Devouring) return;
            float rec = GorrWhiff * Pace;
            GorrHold(Time.time + rec);
            PlayHeldRpc(RigAction.Recover, 0.4f, 0.5f, Mathf.Max(0f, rec - 0.4f));
        }

        private void GorrOnDamaged(float lost, ulong attackerId)
        {
            if (gorrGrabbed != null) gorrGrabDamage += attackerId == gorrGrabbed.NetworkObjectId ? lost * 2f : lost;
        }

        private IEnumerator GorrDevour(Health victim, int token)
        {
            float start = Time.time;
            GorrHold(start + DevourHold + DevourRecover + 0.2f);
            PlayHeldRpc(RigAction.Grab, 0.55f, 0.62f, DevourHold - 0.54f);
            GorrDevourCueRpc(GorrHoldSpot);
            if (victim.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerRoot(DevourHold);
            GorrPull(victim);
            int bites = 0;
            while (Time.time < start + DevourHold)
            {
                yield return null;
                if (token != gorrGrabToken) yield break;
                if (IsDead || victim == null || !victim.IsAlive || (victim.TryGetComponent<PlayerLife>(out var life) && life.Downed.Value)) { GorrReleaseGrab(false); yield break; }
                var off = victim.transform.position - GorrHoldSpot;
                off.y = 0f;
                if (off.magnitude > GorrEscape) { GorrReleaseGrab(true); yield break; }
                if (gorrGrabDamage >= DevourBreakShare * health.Max.Value * StandingParty || Stagger.Value >= gorrGrabStagger + DevourBreakStagger)
                {
                    DevoursBroken++;
                    GorrGaggedRpc(GorrMouth);
                    GorrReleaseGrab(true);
                    yield break;
                }
                if (bites < 3 && Time.time >= start + DevourBite * (bites + 1))
                {
                    bites++;
                    victim.ServerDamage(Hit(0.3f), GorrMouth, NetworkObjectId);
                    GorrChewFxRpc(GorrHoldSpot + Vector3.up);
                    GorrPull(victim);
                }
            }
            GorrReleaseGrab(true);
            KnockPlayer(victim, transform.forward * DevourThrow + Vector3.up * 4f);
            GorrEruptFxRpc(GorrHoldSpot, 1.2f);
        }

        private void GorrPull(Health victim)
        {
            var to = GorrHoldSpot - victim.transform.position;
            to.y = 0f;
            KnockPlayer(victim, Vector3.ClampMagnitude(to / 0.25f, 14f) + Vector3.up * 1.5f);
        }

        private void GorrReleaseGrab(bool recover)
        {
            var victim = gorrGrabbed;
            gorrGrabbed = null;
            gorrGrabToken++;
            if (victim != null && victim.TryGetComponent<PlayerDebuffs>(out var d) && d.RootUntil.Value > NetworkManager.ServerTime.Time)
                d.RootUntil.Value = NetworkManager.ServerTime.Time;
            if (!recover || IsDead) { GorrUnhold(); return; }
            GorrHold(Time.time + DevourRecover);
            ExposeWeakPoint(DevourRecover);
            PlayHeldRpc(RigAction.Recover, 0.4f, 0.5f, DevourRecover - 0.4f);
        }

        private bool GorrBellyFlop()
        {
            if (target == null) target = PickTarget();
            if (target == null) return false;
            var at = target.TryGetComponent<PlayerLife>(out var life) ? PredictedFeet(life, 1f) : target.transform.position;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            if (!LeapSlam(at, FlopTell, FlopAir, FlopRadius, 1.5f, FlopPunish, () => GorrFlopLanded(at))) return false;
            GorrFlopCueRpc(transform.position);
            return true;
        }

        private void GorrFlopLanded(Vector3 at)
        {
            BellyFlops++;
            ExposeWeakPoint(FlopPunish);
            GorrEruptFxRpc(at, FlopRadius);
            StartCoroutine(GorrVoidfallAfter(at));
        }

        private IEnumerator GorrVoidfallAfter(Vector3 at)
        {
            yield return new WaitForSeconds(FlopVoidDelay);
            var director = World.DungeonDirector.Instance;
            if (IsDead || !IsSpawned || director == null || !director.CastVoidfallToward(at, FlopVoidCells, FlopVoidWarn)) yield break;
            FlopVoidfalls++;
            GorrCrackRpc(at);
        }

        private int GorrRaiseRotters()
        {
            var adds = SummonOf(minionPrefab, GorrRotters, 4.5f, 1f, true);
            foreach (var add in adds)
                if (add != null && add.TryGetComponent<Health>(out var h)) h.Died += GorrRotterDied;
            return adds.Count;
        }

        private void GorrRotterDied(Health h)
        {
            if (!IsServer || !IsSpawned || IsDead || h == null) return;
            GorrAddRot(h.transform.position);
            AddsRotted++;
        }

        private bool GorrInArena(Vector3 p, float margin)
        {
            if (!ArenaBounds(out var c, out var size)) return (p - transform.position).sqrMagnitude < GorrBloomReach * GorrBloomReach;
            return Mathf.Abs(p.x - c.x) <= size.x / 2f - margin && Mathf.Abs(p.z - c.z) <= size.y / 2f - margin;
        }

        private IEnumerator GorrRotBloom()
        {
            var axis0 = Vector3.zero;
            var lane = Vector3.zero;
            float sign = Random.value < 0.5f ? -1f : 1f;
            var spots = new List<Vector3>();
            var struck = new HashSet<Health>();
            for (int w = 0; w < BloomWaves && !IsDead; w++)
            {
                if (target == null) target = PickTarget();
                var life = target != null && target.TryGetComponent<PlayerLife>(out var tl) ? tl : NearestStanding(transform.position);
                var feet = life != null ? PredictedFeet(life, BloomLead) : transform.position + transform.forward * 6f;
                var toward = feet - transform.position;
                toward.y = 0f;
                var axis = toward.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, toward.normalized) : transform.right;
                if (w == 0)
                {
                    axis0 = axis;
                    lane = feet + axis0 * sign * BloomShift;
                }
                else
                {
                    var next = lane + axis0 * sign * BloomShift;
                    if (!GorrInArena(next, BloomLane)) { sign = -sign; next = lane + axis0 * sign * BloomShift; }
                    lane = next;
                }
                float ahead = GorrInArena(lane + axis0 * sign * BloomShift, BloomLane) ? sign : -sign;
                float gap = Vector3.Dot(lane - feet, axis);
                var gapAt = feet + axis * gap;
                spots.Clear();
                foreach (float side in GorrSides)
                    for (int k = 0; k < GorrBloomPerSide; k++)
                    {
                        float s = gap + side * (BloomLane / 2f + BloomRadius + k * BloomSpacing);
                        if (Mathf.Abs(s) > GorrBloomReach) break;
                        var at = feet + axis * s;
                        if (!GorrInArena(at, -1f)) break;
                        spots.Add(at);
                    }
                float tell = Tell(BloomTell);
                foreach (var at in spots) TintedCircleRpc(at, BloomRadius, tell, Telegraph.Poison);
                SafeCircleRpc(gapAt, BloomLane / 2f, tell);
                GorrBloomCueRpc(GorrMouth);
                yield return new WaitForSeconds(tell);
                if (IsDead) yield break;
                struck.Clear();
                var pool = Vector3.zero;
                float best = float.MaxValue;
                var near = life != null ? life.transform.position : feet;
                foreach (var at in spots)
                {
                    float d = (at - near).sqrMagnitude;
                    if (d < best && Vector3.Dot(at - gapAt, axis0) * ahead < 0f) { best = d; pool = at; }
                    foreach (var v in CombatQuery.Circle(at, BloomRadius, Team.Players))
                    {
                        if (!struck.Add(v)) continue;
                        v.ServerDamage(Hit(0.9f), at + Vector3.up, NetworkObjectId);
                        GorrPoison(v, 3f);
                        KnockPlayer(v, Vector3.up * 5f);
                    }
                    GorrEruptFxRpc(at, BloomRadius);
                }
                if (best < float.MaxValue) GorrAddRot(pool);
                BloomEruptions++;
                yield return new WaitForSeconds(Mathf.Max(0f, BloomEvery - tell));
            }
        }

        private void GorrAddRot(Vector3 at)
        {
            at = Vfx.Floor(at);
            if (gorrRot.Count >= GorrRotCap) gorrRot.RemoveAt(0);
            gorrRot.Add((at, Time.time + RotSeconds));
            GorrRotFxRpc(at, RotRadius, RotSeconds);
            SecondMoves++;
        }

        private void GorrTickRot()
        {
            if (gorrRot.Count == 0 || Time.time < gorrNextRotTick) return;
            gorrNextRotTick = Time.time + 0.5f;
            for (int i = gorrRot.Count - 1; i >= 0; i--)
            {
                if (Time.time >= gorrRot[i].until) { gorrRot.RemoveAt(i); continue; }
                foreach (var v in CombatQuery.Circle(gorrRot[i].at, RotRadius, Team.Players))
                    if (v.TryGetComponent<PlayerDebuffs>(out var d)) d.ServerPoison(1.5f, 3f + 1.5f * scaledDepth);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrEruptFxRpc(Vector3 at, float radius)
        {
            Sfx.Play(Sound.Summon, at + Vector3.up, 0.9f, 0.6f);
            Sfx.Play(Sound.Slime, at + Vector3.up, 0.8f, 0.7f);
            Vfx.Ring(at, radius, GorrBile, 0.6f);
            Vfx.Embers(at + Vector3.up * 0.3f, 12, GorrBile, 4f, 0.07f, 0.7f);
            Vfx.Smoke(at, 6, radius * 0.6f, 2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrRetchCueRpc(Vector3 mouth, float seconds)
        {
            Sfx.Play(Sound.Slime, mouth, 1f, 0.45f);
            Sfx.Play(Sound.Growl, mouth, 0.6f, 0.6f);
            Vfx.Embers(mouth, 14, GorrBile, 1.2f, 0.06f, seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrBloomCueRpc(Vector3 mouth)
        {
            Sfx.Play(Sound.Slime, mouth, 1f, 0.4f);
            Vfx.Embers(mouth, 10, GorrBile, 2f, 0.07f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrBileFxRpc(Vector3 origin, Vector3 dir, bool heavy)
        {
            var mouth = origin + Vector3.up * 1.3f + dir;
            for (int i = 1; i <= 4; i++) Vfx.Embers(mouth + dir * i * 1.1f - Vector3.up * i * 0.25f, heavy ? 10 : 7, GorrBile, 2.5f, 0.08f, 0.6f);
            Sfx.Play(Sound.Slime, mouth, 1f, heavy ? 0.55f : 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrDevourCueRpc(Vector3 at)
        {
            Sfx.Play(Sound.Growl, at + Vector3.up, 1f, 0.45f);
            Vfx.Embers(at + Vector3.up, 12, GorrBile, 2f, 0.06f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrChewFxRpc(Vector3 at)
        {
            Sfx.Play(Sound.BoneBreak, at, 0.7f, 0.7f);
            Vfx.Embers(at, 8, new Color(0.6f, 0.1f, 0.08f), 2.5f, 0.06f, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrGaggedRpc(Vector3 mouth)
        {
            Sfx.Play(Sound.Roar, mouth, 0.8f, 1.3f);
            Vfx.Embers(mouth, 16, GorrBile, 3f, 0.07f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrFlopCueRpc(Vector3 at)
        {
            Sfx.Play(Sound.Growl, at + Vector3.up * 2f, 1f, 0.35f);
            Sfx.Play(Sound.Slime, at + Vector3.up, 0.8f, 0.5f);
            Vfx.Smoke(at, 4, 1f, 1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrCrackRpc(Vector3 at)
        {
            Sfx.Play(Sound.Shatter, at + Vector3.up, 0.8f, 0.45f);
            Vfx.Smoke(at, 5, 2f, 1.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrRotFxRpc(Vector3 at, float radius, float seconds)
        {
            var pool = MeshKit.Part(null, "Rot Pool", MeshKit.Cylinder(radius, radius, 0.02f, 28), Mat.Telegraph, at + Vector3.up * 0.04f);
            if (pool.TryGetComponent<Collider>(out var col)) Destroy(col);
            var rend = pool.GetComponent<Renderer>();
            ArtLibrary.Tint(rend, new Color(0.3f, 0.45f, 0.08f, 0.3f));
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var rim = MeshKit.Part(pool.transform, "Rim", MeshKit.Cylinder(radius + 0.06f, radius + 0.06f, 0.01f, 28), Mat.Glow, Vector3.down * 0.012f);
            if (rim.TryGetComponent<Collider>(out var rc)) Destroy(rc);
            ArtLibrary.SetGlow(rim.GetComponent<Renderer>(), new Color(0.35f, 0.6f, 0.1f));
            Destroy(pool, seconds);
            Vfx.Ring(at + Vector3.up * 0.05f, radius, GorrBile, 0.6f);
            Vfx.Smoke(at, 3, radius * 0.5f, 1.6f);
            Sfx.Play(Sound.Slime, at + Vector3.up, 1f, 0.7f);
        }
    }
}
