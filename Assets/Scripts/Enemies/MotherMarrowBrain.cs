using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class MotherMarrowBrain : LairBrain
    {
        public override string DisplayName => "Mother Marrow";
        public override string Epithet => "Who Knits the Dead";
        public override string LastWords => "Unravel... me... gently...";
        public override string Hint => "Her threads catch the feet.";
        protected override float VisualScale => 1.55f;
        private static readonly float[] MarrowGates = { 0.7f, 0.4f, 0.15f };
        protected override float[] PhaseGates => MarrowGates;
        private static readonly BossTactics MotherMarrowTactics = new BossTactics { Move = MoveStyle.Strafe, MoveEvery = 9f, Role = RoleKind.TetherNear, RoleName = "KIN THREAD", RoleGate = 1, RoleEvery = 22f, RoleHit = 0.8f, RoleAilment = Deepbound.Player.Ailment.Bleeding, AilmentSeconds = 3f, Tint = new Color(0.9f, 0.85f, 0.75f) };
        protected override BossTactics Tactics => MotherMarrowTactics;
        protected override bool Hunts => false;
        protected override bool Dooms => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override bool AutoDash => false;
        protected override bool LanceFans => false;
        protected override ProjectileKind? QuickKind => null;

        public static readonly Color BoneLight = new Color(0.95f, 0.88f, 0.7f);
        public static readonly Color ThreadLight = new Color(1f, 0.78f, 0.45f);
        public static readonly Color UnknitLight = new Color(1f, 0.42f, 0.3f);

        public const float FanEvery = 6f, CocoonFanEvery = 5f, FanNear = 4f, FanArc = 48f, FanSpeed = 13f, FanInterval = 0.25f, FanWarn = 0.6f, FanMirrorDelay = 0.4f, FanRange = 18f;
        public const int FanArms = 5;
        public const float CocoonCap = 14f, CocoonSummon = 1.2f, CocoonRoar = 0.9f, CocoonChannel = 1.6f, SpoolInset = 0.8f;
        public const float ThreadHeight = 0.3f, ThreadFeet = 0.45f, ThreadReach = 0.35f, ThreadImmunity = 1f, ThreadTick = 0.1f, ThreadAnchorEvery = 0.2f;
        public const float ThreadSpeed = 18f, ThreadRamp = 4f, ThreadRampEvery = 4f, CocoonThreadCap = 30f, TangleThreadCap = 26f;
        public const float GrabHold = 0.5f, GrabRoot = 1.5f, GrabBreakShare = 0.015f, GrabBreakStagger = 0.25f, GrabRecover = 1.2f;
        public const int GrabTicks = 2;

        public int NeedleFans { get; private set; }
        public int MirroredFans { get; private set; }
        public int ThreadsSpun { get; private set; }
        public int ThreadHits { get; private set; }
        public int KnitGrabs { get; private set; }
        public int KnitBreaks { get; private set; }

        public int ThreadsLive
        {
            get
            {
                int n = 0;
                foreach (var t in threads) if (KnitterAlive(t.Knitter)) n++;
                return n;
            }
        }

        private class Thread { public EnemyBrain Knitter; public float Bearing, Sign; }
        private readonly List<Thread> threads = new List<Thread>();
        private readonly Dictionary<ulong, float> threadImmuneUntil = new Dictionary<ulong, float>();
        private float threadsFrom, threadCap, nextAnchor, nextThreadHit;

        private int phase;
        private float nextFan, fanUntil, channelAt = -1f, cocoonEndsAt, unravelAt = -1f;

        private PlayerLife grabbed;
        private int grabTicksLeft;
        private float grabNextTick, grabTaken, grabStagger0;

        protected override void OnEngaged() => nextFan = Time.time + FanEvery;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer) health.DamagedServer += OnMarrowDamaged;
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) health.DamagedServer -= OnMarrowDamaged;
            ClearThreadViews();
            base.OnNetworkDespawn();
        }

        protected override void BuildKit(byte form)
        {
            Kit.Add(new ComboString
            {
                Steps = new[] { Lane(RigAction.Thrust, RigAction.Thrust, 0.6f, 4.5f, 1.0f, 1.1f, 1.5f, 0.35f) },
                Weight = 0.6f, MinRange = 0f, MaxRange = 4.5f, Punish = 1.2f, RecoverPose = RigAction.Kneel,
            });
            var backhand = Cut(RigAction.Backhand, RigAction.Backhand, 0.5f, 140f, 3.2f, 0.8f, 1f);
            backhand.Track = true;
            Kit.Add(new ComboString
            {
                Steps = new[] { Lane(RigAction.WindSweep, RigAction.Lash, 0.8f, 9f, 1.2f, 1.0f, 3f), backhand },
                Weight = 1f, MinRange = 3.2f, MaxRange = 9f, Cooldown = 6f, Recover = 1.0f, RecoverPose = RigAction.Recover,
            });
            if (form >= 1) Kit.Add(KnitString());
        }

        private ComboString KnitString()
        {
            var grab = Cut(RigAction.Grab, RigAction.Grab, 0.7f, 60f, 3.2f, 0.4f);
            grab.OnHit = BeginGrab;
            grab.OnRelease = (_, _) => { if (grabbed == null) Recover(GrabRecover); };
            return new ComboString { Steps = new[] { grab }, Weight = 0.35f, MinRange = 0f, MaxRange = 3.2f };
        }

        protected override void OnPhaseGate(int index)
        {
            ReleaseGrab(true, false);
            phase = index + 1;
            switch (index)
            {
                case 0:
                {
                    var fwd = Flat(transform.forward);
                    var knitters = SummonAt(minionPrefab, new[] { RoomEdge(transform.position, fwd), RoomEdge(transform.position, -fwd) }, CocoonSummon);
                    SpinThreads(knitters, false, CocoonThreadCap);
                    InvulnerableWhile("The Cocoon", "Hush now. Mother is knitting.", null, knitters, CocoonCap, EndCocoon);
                    cocoonEndsAt = Time.time + CocoonCap;
                    castUntil = busyUntil = cocoonEndsAt;
                    channelAt = Time.time + CocoonSummon;
                    nextFan = Time.time + CocoonFanEvery;
                    break;
                }
                case 1:
                    Transition("Tangle", "More hands. MORE HANDS.", 1.4f, () => { Tangle(); nextFan = Time.time + FanEvery * 0.5f; }, RigAction.Roar);
                    break;
                default:
                    ChangeForm("Unknit", "Then I will knit you instead!", 1, 2.4f, () => { PacePhase = 0.85f; nextFan = Time.time + 1.5f; });
                    unravelAt = Time.time + 0.6f * 2.4f;
                    break;
            }
        }

        private void EndCocoon()
        {
            channelAt = -1f;
            Unravel();
            castUntil = busyUntil = Time.time + CocoonRoar;
            PlayActionRpc(RigAction.Roar, CocoonRoar);
            Taunt("You pulled a stitch. Rude.");
        }

        private void Tangle()
        {
            Unravel();
            int count = scaledPlayers > 1 ? 3 : 2;
            float baseYaw = YawOf(transform.forward) + 90f;
            var spots = new Vector3[count];
            for (int i = 0; i < count; i++) spots[i] = RoomEdge(transform.position, Quaternion.Euler(0f, baseYaw + i * 360f / count, 0f) * Vector3.forward);
            SpinThreads(SummonAt(minionPrefab, spots, CocoonSummon), true, TangleThreadCap);
        }

        private void SpinThreads(List<EnemyBrain> knitters, bool alternate, float cap)
        {
            foreach (var k in knitters)
            {
                if (k == null) continue;
                threads.Add(new Thread { Knitter = k, Bearing = YawOf(Flat(k.transform.position - transform.position)), Sign = alternate && threads.Count % 2 == 1 ? -1f : 1f });
                ThreadsSpun++;
            }
            threadsFrom = Time.time;
            threadCap = cap;
            nextAnchor = nextThreadHit = Time.time;
            var ids = new List<ulong>();
            foreach (var t in threads) ids.Add(t.Knitter.NetworkObjectId);
            ThreadStartRpc(ids.ToArray());
        }

        private static bool KnitterAlive(EnemyBrain k) => k != null && k.IsSpawned && !k.IsDead;

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        private Vector3 RoomEdge(Vector3 from, Vector3 dir)
        {
            float hx = Mathf.Max(0.5f, RoomSize.x / 2f - SpoolInset), hz = Mathf.Max(0.5f, RoomSize.y / 2f - SpoolInset);
            float ox = Mathf.Clamp(from.x - RoomCenter.x, -hx, hx), oz = Mathf.Clamp(from.z - RoomCenter.z, -hz, hz);
            float t = float.MaxValue;
            if (dir.x > 0.0001f) t = Mathf.Min(t, (hx - ox) / dir.x);
            else if (dir.x < -0.0001f) t = Mathf.Min(t, (-hx - ox) / dir.x);
            if (dir.z > 0.0001f) t = Mathf.Min(t, (hz - oz) / dir.z);
            else if (dir.z < -0.0001f) t = Mathf.Min(t, (-hz - oz) / dir.z);
            if (t == float.MaxValue) t = 0f;
            return new Vector3(RoomCenter.x + ox + dir.x * t, from.y, RoomCenter.z + oz + dir.z * t);
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (Time.time >= nextFan && distanceToTarget > FanNear && !ComboRunning && CastFan())
            {
                nextFan = Time.time + FanEvery * Pace;
                return true;
            }
            return base.ChooseSpecialAttack(distanceToTarget);
        }

        private bool CastFan()
        {
            if (target == null) target = PickTarget();
            if (target == null && NearestStanding(transform.position) is PlayerLife near) target = near.GetComponent<Health>();
            if (target == null) return false;
            var origin = transform.position;
            var aim = target.transform.position;
            var dir = Flat(aim - origin);
            var mirror = origin - dir * 6f;
            bool mirrored = Form.Value >= 1;
            int burst = phase >= 2 ? 4 : 3;
            transform.rotation = Quaternion.LookRotation(dir);
            float warn = Tell(FanWarn), run = FanInterval * (burst - 1);
            StartPattern(FanPattern(() => aim, burst, 0f));
            if (mirrored) StartPattern(FanPattern(() => mirror, burst, FanMirrorDelay));
            fanUntil = Time.time + warn + run + (mirrored ? Tell(FanMirrorDelay) : 0f) + 0.3f;
            castUntil = Mathf.Max(castUntil, fanUntil);
            busyUntil = Mathf.Max(busyUntil, castUntil);
            NeedleFans++;
            if (mirrored) MirroredFans++;
            FanTellRpc(origin, dir, warn, mirrored ? Tell(FanMirrorDelay) : -1f);
            return true;
        }

        private Pattern FanPattern(System.Func<Vector3> aim, int burst, float delay) => new Pattern
        {
            Arms = FanArms, Arc = FanArc, AimAt = aim, Spin = 0f, Interval = FanInterval, Burst = burst, BurstRest = 4f, Speed = FanSpeed,
            Damage = Hit(0.35f), Kind = ProjectileKind.Knife, Duration = FanInterval * (burst - 1) + 0.3f, WarnSeconds = FanWarn, StartDelay = delay, Range = FanRange,
        };

        public bool ServerDebugFan() => IsServer && !IsDead && CastFan();

        public int ServerDebugThreads(bool tangle)
        {
            if (!IsServer || IsDead) return 0;
            if (tangle)
            {
                phase = Mathf.Max(phase, 2);
                Tangle();
            }
            else
            {
                var fwd = Flat(transform.forward);
                SpinThreads(SummonAt(minionPrefab, new[] { RoomEdge(transform.position, fwd), RoomEdge(transform.position, -fwd) }, CocoonSummon), false, CocoonThreadCap);
            }
            return ThreadsLive;
        }

        public bool ServerDebugKnit() => IsServer && !IsDead && StartCombo(KnitString());

        protected override void Update()
        {
            if (IsServer && !IsDead && Engaged.Value && !Dormant) TickMarrow();
            base.Update();
            UpdateCocoon();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            UpdateThreadViews();
        }

        private void TickMarrow()
        {
            TickGrab();
            TickThreads();
            if (channelAt > 0f && Time.time >= channelAt)
            {
                channelAt = -1f;
                if (CurrentStance == Stance.Invulnerable) PlayHeldRpc(RigAction.Channel, CocoonChannel, 0.3f, Mathf.Max(0f, cocoonEndsAt - Time.time - CocoonChannel));
            }
            if (unravelAt > 0f && Time.time >= unravelAt)
            {
                unravelAt = -1f;
                Unravel();
            }
            if (CurrentStance == Stance.Invulnerable && Time.time >= nextFan && CastFan())
            {
                nextFan = Time.time + CocoonFanEvery * Pace;
                channelAt = fanUntil;
            }
        }

        private void Unravel()
        {
            foreach (var t in threads)
            {
                if (!KnitterAlive(t.Knitter) || !t.Knitter.TryGetComponent<Health>(out var h)) continue;
                UnravelFxRpc(t.Knitter.transform.position);
                h.ServerDamage(KillDamage, transform.position, NetworkObjectId);
            }
            threads.Clear();
        }

        private void TickThreads()
        {
            threads.RemoveAll(t => !KnitterAlive(t.Knitter));
            if (threads.Count == 0) return;
            float speed = Mathf.Min(threadCap, ThreadSpeed + ThreadRamp * Mathf.Floor((Time.time - threadsFrom) / ThreadRampEvery));
            foreach (var t in threads) t.Bearing += t.Sign * speed * Time.deltaTime;
            if (Time.time >= nextAnchor)
            {
                nextAnchor = Time.time + ThreadAnchorEvery;
                foreach (var t in threads) t.Knitter.ServerAnchor(RoomEdge(transform.position, Quaternion.Euler(0f, t.Bearing, 0f) * Vector3.forward), ThreadAnchorEvery * 2.5f, false);
            }
            if (Time.time < nextThreadHit) return;
            nextThreadHit = Time.time + ThreadTick;
            var from = transform.position;
            foreach (var p in Standing())
            {
                if (!Reaches(p) || p.transform.position.y - from.y >= ThreadFeet) continue;
                if (threadImmuneUntil.TryGetValue(p.NetworkObjectId, out float until) && Time.time < until) continue;
                foreach (var t in threads)
                {
                    if (FlatSegmentDistance(p.transform.position, from, t.Knitter.transform.position) > ThreadReach) continue;
                    threadImmuneUntil[p.NetworkObjectId] = Time.time + ThreadImmunity;
                    p.Health.ServerDamage(Hit(0.35f), p.transform.position + Vector3.up * ThreadHeight, NetworkObjectId);
                    ThreadHits++;
                    ThreadHitRpc(p.transform.position + Vector3.up * ThreadHeight);
                    break;
                }
            }
        }

        private static float FlatSegmentDistance(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = new Vector2(b.x - a.x, b.z - a.z);
            var ap = new Vector2(p.x - a.x, p.z - a.z);
            float len = ab.sqrMagnitude;
            float u = len > 0.0001f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / len) : 0f;
            return (ap - ab * u).magnitude;
        }

        private void BeginGrab(Health h)
        {
            if (grabbed != null || h == null || !h.TryGetComponent<PlayerLife>(out var life) || !life.Targetable) return;
            grabbed = life;
            grabTicksLeft = GrabTicks;
            grabNextTick = Time.time + GrabHold;
            grabTaken = 0f;
            grabStagger0 = Stagger.Value;
            KnitGrabs++;
            var front = transform.position + Flat(transform.forward) * 1.5f;
            var pull = front - h.transform.position;
            pull.y = 0f;
            KnockPlayer(h, pull * 3f + Vector3.up * 1.5f);
            if (h.TryGetComponent<PlayerDebuffs>(out var debuffs)) debuffs.ServerRoot(GrabRoot);
            castUntil = busyUntil = Time.time + GrabHold * GrabTicks + 0.4f;
            GrabFxRpc(h.Center, GrabHold * GrabTicks + 0.4f);
        }

        private void OnMarrowDamaged(float amount, ulong attackerId)
        {
            if (grabbed != null) grabTaken += attackerId == grabbed.NetworkObjectId ? amount * 2f : amount;
        }

        private void TickGrab()
        {
            if (grabbed == null) return;
            if (!grabbed.Targetable || IsStunned || Broken.Value || grabTaken >= GrabBreakShare * health.Max.Value * StandingParty || Stagger.Value >= grabStagger0 + GrabBreakStagger)
            {
                ReleaseGrab(true, true);
                return;
            }
            if (Time.time < grabNextTick) return;
            grabNextTick += GrabHold;
            grabbed.Health.ServerDamage(Hit(0.4f), transform.position + Vector3.up * 1.5f, NetworkObjectId);
            KnitTickRpc(grabbed.Health.Center);
            if (--grabTicksLeft <= 0) ReleaseGrab(false, true);
        }

        private void ReleaseGrab(bool broken, bool recover)
        {
            if (grabbed == null) return;
            var h = grabbed.Health;
            grabbed = null;
            if (broken)
            {
                KnitBreaks++;
                if (h.TryGetComponent<PlayerDebuffs>(out var debuffs)) debuffs.RootUntil.Value = 0;
                KnitSnapRpc(h.Center);
            }
            else KnockPlayer(h, Flat(transform.forward) * 6f + Vector3.up * 3f);
            if (recover) Recover(GrabRecover);
        }

        private void Recover(float seconds)
        {
            castUntil = busyUntil = Time.time + seconds * Pace;
            PlayHeldRpc(RigAction.Recover, 0.4f, 0.5f, Mathf.Max(0f, seconds * Pace - 0.4f));
        }

        protected override void OnBroken()
        {
            base.OnBroken();
            ReleaseGrab(true, false);
        }

        public override void ServerStun(float seconds)
        {
            ReleaseGrab(true, false);
            base.ServerStun(seconds);
        }

        protected override void OnDied(Health h)
        {
            if (IsServer)
            {
                ReleaseGrab(true, false);
                Unravel();
            }
            base.OnDied(h);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FanTellRpc(Vector3 at, Vector3 dir, float warn, float mirrorDelay)
        {
            if (Rig != null) Rig.Play(RigAction.Fan, 0.6f, 0.25f, Mathf.Max(0f, warn - 0.15f));
            Sfx.Play(Sound.Unsheathe, at + Vector3.up * 2f, 0.8f, 1.3f);
            var feet = Vfx.Floor(at);
            Telegraph.ShowCone(feet, dir, FanArc, 10f, warn + 0.3f, null);
            if (Rig != null)
                foreach (var arm in new[] { Rig.ArmL, Rig.ArmR })
                    if (arm != null) Vfx.Embers(arm.position, 6, BoneLight, 1.2f, 0.05f, warn);
            if (mirrorDelay < 0f) return;
            Telegraph.ShowCone(feet, -dir, FanArc, 10f, warn + mirrorDelay + 0.3f, null);
            var side = Vector3.Cross(Vector3.up, dir);
            Telegraph.ShowSafeCone(feet, side, 50f, 6f, warn + mirrorDelay + 0.6f, null);
            Telegraph.ShowSafeCone(feet, -side, 50f, 6f, warn + mirrorDelay + 0.6f, null);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GrabFxRpc(Vector3 at, float seconds)
        {
            if (Rig != null) Rig.Play(RigAction.Grab, seconds);
            Sfx.Play(Sound.Chain, at, 1f, 0.7f);
            Sfx.Play(Sound.BoneBreak, at, 0.6f, 1.3f);
            Vfx.Embers(at, 10, ThreadLight, 2f, 0.05f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void KnitTickRpc(Vector3 at)
        {
            Sfx.Play(Sound.Graze, at, 0.8f, 0.6f);
            Vfx.Embers(at, 8, ThreadLight, 2.5f, 0.05f, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void KnitSnapRpc(Vector3 at)
        {
            if (Rig != null) Rig.Play(RigAction.Stagger, 0.5f);
            Sfx.Play(Sound.Shatter, at, 0.8f, 1.5f);
            Vfx.Embers(at, 16, ThreadLight, 4f, 0.05f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ThreadHitRpc(Vector3 at)
        {
            Sfx.Play(Sound.Graze, at, 0.9f, 0.8f);
            Vfx.Embers(at, 8, ThreadLight, 2f, 0.04f, 0.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void UnravelFxRpc(Vector3 at)
        {
            Sfx.Play(Sound.Shatter, at + Vector3.up, 0.9f, 1.2f);
            BoneBurst.Spawn(at + Vector3.up * 0.6f, 0.8f, false, Mat.Bone);
            Vfx.Embers(at + Vector3.up, 18, ThreadLight, 4f, 0.05f, 0.8f);
        }

        private class ThreadView { public ulong Id; public Health Knitter; public Transform Line, Spool; public float NextHum, NextSpark, Waited; }
        private readonly List<ThreadView> views = new List<ThreadView>();

        [Rpc(SendTo.ClientsAndHost)]
        private void ThreadStartRpc(ulong[] ids)
        {
            ClearThreadViews();
            foreach (var id in ids) views.Add(new ThreadView { Id = id });
            Sfx.Play(Sound.Chain, transform.position + Vector3.up * 1.5f, 1f, 0.6f);
        }

        private void ClearThreadViews()
        {
            foreach (var v in views)
            {
                if (v.Line != null) Destroy(v.Line.gameObject);
                if (v.Spool != null) Destroy(v.Spool.gameObject);
            }
            views.Clear();
        }

        private void UpdateThreadViews()
        {
            if (views.Count == 0) return;
            if (health == null || !health.IsAlive) { ClearThreadViews(); return; }
            var from = transform.position + Vector3.up * ThreadHeight;
            var cam = ViewCamera.Current;
            for (int i = views.Count - 1; i >= 0; i--)
            {
                var v = views[i];
                if (v.Knitter == null && v.Line == null)
                {
                    if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(v.Id, out var no) && no.TryGetComponent<Health>(out var kh)) BuildThreadView(v, kh);
                    else if ((v.Waited += Time.deltaTime) > 3f) views.RemoveAt(i);
                    continue;
                }
                if (v.Knitter == null || !v.Knitter.IsSpawned || !v.Knitter.IsAlive)
                {
                    if (v.Line != null)
                    {
                        Sfx.Play(Sound.Shatter, v.Line.position, 0.7f, 1.7f);
                        for (int k = 0; k <= 6; k++) Vfx.Embers(Vector3.Lerp(from, v.Spool.position, k / 6f), 2, ThreadLight, 2f, 0.04f, 0.5f);
                        Destroy(v.Line.gameObject);
                        Destroy(v.Spool.gameObject);
                    }
                    views.RemoveAt(i);
                    continue;
                }
                var to = v.Knitter.transform.position + Vector3.up * ThreadHeight;
                var span = to - from;
                float len = span.magnitude;
                if (len < 0.05f) continue;
                v.Line.position = from + span * 0.5f;
                v.Line.rotation = Quaternion.LookRotation(span);
                v.Line.localScale = new Vector3(0.05f, 0.05f, len);
                v.Spool.position = v.Knitter.transform.position;
                v.Spool.Rotate(0f, 540f * Time.deltaTime, 0f, Space.World);
                if (Time.time >= v.NextSpark)
                {
                    v.NextSpark = Time.time + 0.25f;
                    Vfx.Embers(from + span * Random.value, 1, ThreadLight, 0.6f, 0.04f, 0.4f);
                }
                if (cam == null || Time.time < v.NextHum) continue;
                v.NextHum = Time.time + 0.5f;
                var ear = cam.transform.position;
                float u = Mathf.Clamp01(Vector3.Dot(ear - from, span) / (len * len));
                Sfx.Play(Sound.Graze, from + span * u, 0.25f, 0.45f);
            }
        }

        private void BuildThreadView(ThreadView v, Health knitter)
        {
            v.Knitter = knitter;
            v.Line = MeshKit.Part(null, "MarrowThread", MeshKit.Box(Vector3.one), Mat.Glow, Vector3.zero).transform;
            GlowPart(v.Line.gameObject, ThreadLight * 1.8f);
            var spool = MeshKit.Part(null, "MarrowSpool", MeshKit.Cylinder(0.2f, 0.2f, 0.4f, 10), Mat.Bone, Vector3.zero);
            TintPart(spool, BoneLight);
            GlowPart(MeshKit.Part(spool.transform, "SpoolWind", MeshKit.Cylinder(0.22f, 0.22f, 0.18f, 10), Mat.Glow, Vector3.up * 0.11f), ThreadLight * 1.4f);
            v.Spool = spool.transform;
        }

        private Transform[] cocoonRibs;
        private Color restGlow;
        private float cocoonGrow;
        private bool cocoonOn;

        private void UpdateCocoon()
        {
            if (cocoonRibs == null) return;
            bool on = CurrentStance == Stance.Invulnerable && !IsDead;
            if (on != cocoonOn)
            {
                cocoonOn = on;
                Sfx.Play(Sound.BoneBreak, transform.position + Vector3.up * 1.4f, 1f, on ? 0.7f : 1.1f);
                BoneBurst.Spawn(transform.position + Vector3.up * 1.4f, 1f, false, Mat.Bone);
            }
            float goal = on ? 1f : 0f;
            if (cocoonGrow == goal) return;
            cocoonGrow = Mathf.MoveTowards(cocoonGrow, goal, Time.deltaTime);
            foreach (var rib in cocoonRibs)
            {
                if (rib == null) continue;
                rib.gameObject.SetActive(cocoonGrow > 0.001f);
                rib.localScale = new Vector3(1f, cocoonGrow, 1f);
            }
        }

        protected override void DressRig(HumanoidRig rig)
        {
            if (rig.Torso == null || rig.Head == null) return;

            for (int i = 0; i < 12; i++)
            {
                float a = (-75f + i * 13.6f) * Mathf.Deg2Rad;
                MeshKit.Part(rig.Torso, "Vertebra", MeshKit.Box(new Vector3(0.07f, 0.05f, 0.05f)), Mat.Bone, new Vector3(Mathf.Sin(a) * 0.26f, 0.5f - Mathf.Abs(Mathf.Sin(a)) * 0.08f, Mathf.Cos(a) * 0.2f));
            }
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
                if (arm != null) MeshKit.Part(arm, "Needle", MeshKit.Cylinder(0.02f, 0f, 0.9f, 5), Mat.Bone, new Vector3(0f, -0.75f, 0.12f), new Vector3(70f, 0f, 0f));
            GlowPart(MeshKit.Part(rig.Head, "Eyes", MeshKit.Box(new Vector3(0.14f, 0.025f, 0.01f)), Mat.Glow, new Vector3(0f, 0.08f, 0.15f)), BoneLight * 1.6f);

            GuardianKit.Marrow(rig, BoneLight);
            restGlow = rig.GlowColor;

            cocoonGrow = 0f;
            cocoonRibs = new Transform[6];
            for (int i = 0; i < cocoonRibs.Length; i++)
            {
                float yaw = i * 60f;
                var rib = MeshKit.Part(rig.transform, "CocoonRib" + i, MeshKit.Cylinder(0.06f, 0.025f, 2.3f, 6), Mat.Bone, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.85f);
                rib.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-18f, 0f, 0f);
                rib.transform.localScale = new Vector3(1f, 0f, 1f);
                rib.SetActive(false);
                cocoonRibs[i] = rib.transform;
            }
            if (IsSpawned && Form.Value >= 1) ApplyForm(rig, Form.Value);
        }

        private static readonly string[] Shawl = { "Shawl", "BoneBasket", "BasketRib", "BasketBone" };
        private const float UnknitArm = 1.25f;

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            if (rig.Torso == null || rig.Head == null) return;
            bool unknit = form >= 1;
            foreach (Transform part in rig.Torso)
                if (System.Array.IndexOf(Shawl, part.name) >= 0) part.gameObject.SetActive(!unknit);
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                if (arm == null) continue;
                bool clawed = arm.Find("NeedleClaw0") != null;
                if (unknit == clawed) continue;
                if (!unknit)
                {
                    for (int k = 0; k < 3; k++) { var c = arm.Find("NeedleClaw" + k); if (c != null) Destroy(c.gameObject); }
                    arm.localScale /= UnknitArm;
                    continue;
                }
                arm.localScale *= UnknitArm;
                for (int k = 0; k < 3; k++)
                    TintPart(MeshKit.Part(arm, "NeedleClaw" + k, MeshKit.Cylinder(0.05f, 0f, 0.5f, 5), Mat.Bone, new Vector3((k - 1) * 0.05f, -0.7f, 0.04f), new Vector3(170f, 0f, (k - 1) * 14f)), BoneLight);
            }
            var eyes = rig.Head.Find("Eyes");
            if (eyes != null) GlowPart(eyes.gameObject, (unknit ? UnknitLight : BoneLight) * 1.6f);
            rig.GlowColor = unknit ? UnknitLight : restGlow;
            rig.RefreshGlow();
            if (unknit && health != null) HitZones.Forget(health);
        }
    }
}
