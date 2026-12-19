using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Loot;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class ReliquaryBrain : BossBrain
    {
        public override string DisplayName => "The Reliquary";
        public override string Epithet => "Saints' Bones, Set in Gold";
        public override string LastWords => "Each saint... let go... of me...";
        public override string Hint => "Break the glass cases on its back.";
        public override Progression.Deeds.Deed Deed => Progression.Deeds.Deed.Reliquary;
        protected override float[] PhaseGates => ReliquaryGates;
        private static readonly float[] ReliquaryGates = { 0.5f };
        private static readonly BossTactics ReliquaryTactics = new BossTactics { Move = MoveStyle.Strafe, MoveEvery = 12f, Role = RoleKind.Spread, RoleName = "CONSECRATIONS", RoleEvery = 24f, RoleRadius = 3f, RoleHit = 0.8f, RoleAilment = Deepbound.Player.Ailment.Scorched, AilmentSeconds = 4f, Gimmick = GimmickKind.TileSequence, GimmickName = "THE GILDED FLOOR", GimmickGate = 1, GimmickEvery = 36f, GimmickHit = 1f, GimmickAilment = Deepbound.Player.Ailment.Scorched, Tint = new Color(1f, 0.82f, 0.4f) };
        protected override BossTactics Tactics => ReliquaryTactics;
        protected override ProjectileKind? QuickKind => null;
        protected override bool Hunts => false;
        protected override bool LanceFans => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override bool AutoDash => false;
        protected override float FuryAfter => 330f;

        public static readonly Color Gold = new Color(1f, 0.82f, 0.4f);

        public const float CaseHealthShare = 0.05f, CasePunish = 1.6f, CaseStagger = 0.4f, WardTaken = 0.5f, WardArc = 75f;
        public const float PulseFirst = 6f, PulseEvery = 14f, PulseTell = 1.6f, PulseHeal = 0.025f, PulseRadius = 6f;
        public const float HymnFirst = 9f, HymnEvery = 13f, HymnTell = 1.2f, HymnBeat = 1.3f, HymnSpeed = 5.5f, HymnHit = 0.4f, HymnGap = 46f, HymnRange = 26f;
        public const int HymnRings = 3, HymnBolts = 16;
        public const float SpinEvery = 9f, SpinPunish = 1.6f, SpinRadius = 4.6f, FuseFlight = 0.5f;

        private static readonly Vector3[] CaseOffsets = { new Vector3(-0.7f, 1.3f, -0.85f), new Vector3(0f, 1.75f, -0.9f), new Vector3(0.7f, 1.3f, -0.85f) };

        public readonly NetworkVariable<byte> Abilities = new NetworkVariable<byte>(7);

        public int PulsesCast { get; private set; }
        public int HymnsSung { get; private set; }
        public int CasesBroken { get; private set; }
        public int SpinStrings { get; private set; }

        private readonly ReliquaryCase[] cases = new ReliquaryCase[3];
        private bool casesSpawned;
        private float nextPulse, nextHymn, pulseAt = -1f, hymnAt = -1f, hymnYaw;
        private int hymnLeft;
        private Transform wardPlate;
        private Renderer wardPlateRenderer;
        private Transform chest;

        protected override bool HoldsGround => pulseAt >= 0f || hymnLeft > 0;

        public bool Has(ReliquaryCase.Slot slot) => (Abilities.Value & (1 << (int)slot)) != 0;

        public int CasesStanding
        {
            get
            {
                int n = 0;
                foreach (var c in cases) if (c != null && c.IsSpawned) n++;
                return n;
            }
        }

        public float FrontFactor(Vector3 from)
        {
            if (!Has(ReliquaryCase.Slot.Ward)) return 1f;
            var to = from - transform.position;
            to.y = 0f;
            return to.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, to) <= WardArc ? WardTaken : 1f;
        }

        public Health BotCase()
        {
            if (Dormant || IsDead) return null;
            foreach (var c in cases) if (c != null && c.IsSpawned && c.Health.IsAlive) return c.Health;
            return null;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            nextPulse = Time.time + PulseFirst;
            nextHymn = Time.time + HymnFirst;
            if (IsServer) health.IncomingModifiers.Add((d, from) => d >= KillDamage ? d : d * FrontFactor(from));
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) DespawnCases();
            base.OnNetworkDespawn();
        }

        protected override void BuildKit(byte form)
        {
            var stomp = Area(RigAction.Stomp, RigAction.Stomp, 0.8f, 3f, 2f, 1.1f);
            Kit.Add(new ComboString
            {
                Steps = new[]
                {
                    Cut(RigAction.Windup, RigAction.Swing, 0.7f, 120f, 4.2f, 1f),
                    Cut(RigAction.Backhand, RigAction.Backhand, 0.5f, 130f, 4.2f, 0.9f),
                    stomp,
                },
                Weight = 1f, MinRange = 0f, MaxRange = 5f, Punish = 1.3f,
            });
            Kit.Add(new ComboString
            {
                Steps = new[] { Lane(RigAction.Thrust, RigAction.Thrust, 0.7f, 9f, 1.6f, 1f) },
                Weight = 0.8f, MinRange = 4f, MaxRange = 9f, Recover = 0.8f, Cooldown = 5f, RecoverPose = RigAction.Recover,
            });
            if (form == 0) return;
            FuseCases();
            var spin = Area(RigAction.WindSweep, RigAction.SweepStrike, 0.6f, SpinRadius, 0f, 0.9f);
            var first = spin;
            first.Windup = 0.9f;
            first.Hold = 0.25f;
            first.OnRelease = (origin, dir) => SpinStrings++;
            Kit.Add(new ComboString { Steps = new[] { first, spin, spin }, Weight = 1.3f, MinRange = 0f, MaxRange = 6f, Punish = SpinPunish, Cooldown = SpinEvery, RecoverPose = RigAction.Kneel });
        }

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            if (form == 0 || rig == null || rig.Torso == null || chest != null) return;
            chest = MeshKit.Pivot(rig.Torso, "FusedChest", new Vector3(0f, 0.38f, 0.2f));
            MeshKit.Part(chest, "Frame", MeshKit.Box(new Vector3(0.34f, 0.3f, 0.06f)), Mat.Gold, Vector3.zero);
            var glass = MeshKit.Part(chest, "Glass", MeshKit.Box(new Vector3(0.26f, 0.22f, 0.05f)), Mat.Glow, new Vector3(0f, 0f, 0.03f));
            ArtLibrary.SetGlow(glass.GetComponent<Renderer>(), Gold * 1.6f);
            rig.GlowColor = Gold;
            rig.Pirouette = true;
        }

        protected override void OnPhaseGate(int index)
        {
            CancelAbilities();
            ChangeForm("The Saints Fuse", "Bone to gold, gold to me. One body of relics.", 1, 2.6f, () =>
            {
                nextPulse = Time.time + PulseFirst;
                nextHymn = Time.time + HymnFirst;
            });
        }

        protected override void OnBroken() => CancelAbilities();

        public override void ServerStun(float seconds)
        {
            if (IsServer) CancelAbilities();
            base.ServerStun(seconds);
        }

        private void CancelAbilities()
        {
            pulseAt = -1f;
            hymnLeft = 0;
            hymnAt = -1f;
        }

        protected override void OnDied(Health h)
        {
            if (!IsDead && IsServer && !NoLoot)
                World.DungeonDirector.Instance?.ServerDropLoot(transform.position + Vector3.up * 0.6f, LootKind.Relic, (int)Relics.Random(), transform.position);
            base.OnDied(h);
            DespawnCases();
        }

        private void SpawnCases()
        {
            var prefab = World.DungeonDirector.Instance != null ? World.DungeonDirector.Instance.ReliquaryCasePrefab : null;
            if (prefab == null) { casesSpawned = true; return; }
            casesSpawned = true;
            for (int i = 0; i < cases.Length; i++)
            {
                var obj = Instantiate(prefab, CasePoint(i), transform.rotation);
                var c = obj.GetComponent<ReliquaryCase>();
                c.SlotId.Value = (byte)i;
                obj.Spawn(destroyWithScene: true);
                c.ServerInit(health.Max.Value * CaseHealthShare);
                c.Broken = OnCaseBroken;
                cases[i] = c;
            }
        }

        private Vector3 CasePoint(int i) => transform.position + transform.rotation * CaseOffsets[i];

        private void DespawnCases()
        {
            for (int i = 0; i < cases.Length; i++)
            {
                var c = cases[i];
                cases[i] = null;
                if (c != null && c.IsSpawned) c.NetworkObject.Despawn();
            }
        }

        private void FuseCases()
        {
            if (!IsServer || CasesStanding == 0) return;
            FuseRpc(transform.position + Vector3.up * 2.4f);
            DespawnCases();
        }

        private void OnCaseBroken(ReliquaryCase c)
        {
            if (IsDead) return;
            Abilities.Value = (byte)(Abilities.Value & ~(1 << c.SlotId.Value));
            CasesBroken++;
            AbortCombo();
            CancelAbilities();
            OpenPunish(CasePunish, RigAction.Stagger);
            ServerAddStagger(CaseStagger);
        }

        protected override void LateUpdate()
        {
            if (IsServer && !IsDead && IsSpawned)
            {
                if (!casesSpawned && (scaledOnce || !Dormant)) SpawnCases();
                for (int i = 0; i < cases.Length; i++)
                    if (cases[i] != null && cases[i].IsSpawned) cases[i].transform.SetPositionAndRotation(CasePoint(i), transform.rotation);
            }
            base.LateUpdate();
            TickWardPlate();
        }

        protected override void Update()
        {
            if (IsServer && !IsDead && !Dormant)
            {
                TickPulse();
                TickHymn();
            }
            base.Update();
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (InSurvival || pulseAt >= 0f || hymnLeft > 0) return false;
            if (Has(ReliquaryCase.Slot.Mercy) && Time.time >= nextPulse && health.Fraction < 0.97f && BeginPulse()) return true;
            if (Has(ReliquaryCase.Slot.Hymn) && Time.time >= nextHymn && BeginHymn()) return true;
            return base.ChooseSpecialAttack(distanceToTarget);
        }

        public bool ServerDebugPulse() => IsServer && !IsDead && Has(ReliquaryCase.Slot.Mercy) && pulseAt < 0f && BeginPulse();

        public bool ServerDebugHymn() => IsServer && !IsDead && Has(ReliquaryCase.Slot.Hymn) && hymnLeft == 0 && BeginHymn();

        public bool ServerDebugBreakCase(ReliquaryCase.Slot slot)
        {
            var c = cases[(int)slot];
            if (!IsServer || c == null || !c.IsSpawned) return false;
            c.Health.ServerDamage(KillDamage, c.transform.position);
            return true;
        }

        private bool BeginPulse()
        {
            float tell = Tell(PulseTell);
            pulseAt = Time.time + tell;
            castUntil = pulseAt + 0.3f;
            busyUntil = Mathf.Max(busyUntil, castUntil);
            nextPulse = Time.time + PulseEvery / Cadence;
            agent.isStopped = true;
            PlayHeldRpc(RigAction.Pray, tell + 0.3f, 0.3f, tell - 0.3f);
            PulseTellRpc(transform.position, tell);
            return true;
        }

        private void TickPulse()
        {
            if (pulseAt < 0f || Time.time < pulseAt) return;
            pulseAt = -1f;
            if (!Has(ReliquaryCase.Slot.Mercy)) return;
            PulsesCast++;
            health.ServerHeal(health.Max.Value * PulseHeal);
            PulseRpc(transform.position);
        }

        private bool BeginHymn()
        {
            if (target == null) target = PickTarget();
            if (target == null) return false;
            hymnLeft = HymnRings;
            nextHymn = Time.time + HymnEvery / Cadence;
            PlayActionRpc(RigAction.Conduct, HymnTell + HymnRings * HymnBeat);
            LockHymn();
            return true;
        }

        private void LockHymn()
        {
            var to = (target != null ? target.transform.position : transform.position + transform.forward) - transform.position;
            to.y = 0f;
            hymnYaw = to.sqrMagnitude > 0.01f ? YawOf(to) : YawOf(transform.forward);
            float tell = Tell(HymnTell);
            hymnAt = Time.time + tell;
            castUntil = Mathf.Max(castUntil, hymnAt + 0.3f);
            busyUntil = Mathf.Max(busyUntil, castUntil);
            agent.isStopped = true;
            SafeConeRpc(transform.position, Quaternion.Euler(0f, hymnYaw, 0f) * Vector3.forward, HymnGap, HymnRange, tell);
        }

        private void TickHymn()
        {
            if (hymnLeft <= 0 || hymnAt < 0f || Time.time < hymnAt) return;
            hymnLeft--;
            HymnsSung++;
            FireRing(transform.position + Vector3.up * 1.6f, HymnBolts, HymnSpeed, Hit(HymnHit), ProjectileKind.Smite, hymnYaw, HymnGap, HymnRange);
            if (hymnLeft > 0)
            {
                hymnAt = Time.time + HymnBeat;
                if (target == null) target = PickTarget();
                LockHymn();
                hymnAt = Mathf.Max(hymnAt, Time.time + Tell(HymnTell));
            }
            else hymnAt = -1f;
        }

        private void TickWardPlate()
        {
            if (Rig == null) return;
            bool on = Has(ReliquaryCase.Slot.Ward) && !IsDead;
            Rig.LowGuard = on;
            if (Application.isBatchMode) return;
            if (on && wardPlate == null)
            {
                var shield = MeshKit.Pivot(transform, "WardPlate", new Vector3(0f, 0f, 1.25f));
                wardPlate = shield;
                var face = MeshKit.Part(shield, "Face", MeshKit.Box(new Vector3(1.3f, 1.9f, 0.04f)), Mat.Telegraph, new Vector3(0f, 1.5f, 0f));
                MeshKit.Part(shield, "Point", MeshKit.Box(new Vector3(0.92f, 0.92f, 0.04f)), Mat.Telegraph, new Vector3(0f, 0.55f, 0f), new Vector3(0f, 0f, 45f));
                foreach (float sx in new[] { -0.67f, 0.67f }) MeshKit.Part(shield, "Rail", MeshKit.Box(new Vector3(0.07f, 1.9f, 0.09f)), Mat.Gold, new Vector3(sx, 1.5f, 0f));
                MeshKit.Part(shield, "Crown", MeshKit.Box(new Vector3(1.44f, 0.1f, 0.1f)), Mat.Gold, new Vector3(0f, 2.46f, 0f));
                MeshKit.Part(shield, "Boss", MeshKit.Ball(0.14f, 8, 6), Mat.Gold, new Vector3(0f, 1.5f, 0.04f));
                wardPlateRenderer = face.GetComponent<Renderer>();
                foreach (var r in shield.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (wardPlate == null) return;
            wardPlate.gameObject.SetActive(on);
            if (on) ArtLibrary.Tint(wardPlateRenderer, new Color(0.5f, 0.75f, 1f, 0.16f + 0.05f * Mathf.Sin(Time.time * 3f)));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PulseTellRpc(Vector3 at, float seconds)
        {
            var green = ReliquaryCase.SlotColors[0];
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, PulseRadius, green, seconds);
            Vfx.Embers(at + Vector3.up * 2f, 16, green, 2f, 0.06f, seconds);
            Sfx.Play(Sound.Whisper, at + Vector3.up * 2f, 0.9f, 1.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PulseRpc(Vector3 at)
        {
            var green = ReliquaryCase.SlotColors[0];
            Vfx.Flash(at + Vector3.up * 2f, green, 5f, 10f, 0.5f);
            Vfx.Ring(Vfx.Floor(at) + Vector3.up * 0.05f, PulseRadius, green, 0.6f);
            Sfx.Play(Sound.Potion, at + Vector3.up * 2f, 1f, 0.8f);
            UI.GameHud.ShowCombo(at + Vector3.up * 4f, "MENDING", green);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FuseRpc(Vector3 at)
        {
            Sfx.Play(Sound.Shatter, at, 1f, 0.7f);
            Vfx.Flash(at, Gold, 6f, 12f, 0.6f);
            Vfx.Embers(at, 30, Gold, 6f, 0.08f, 1f);
            if (Application.isBatchMode) return;
            var mesh = MeshKit.Ball(0.5f, 6, 4);
            for (int i = 0; i < CaseOffsets.Length; i++)
            {
                var from = transform.TransformPoint(CaseOffsets[i]);
                var color = ReliquaryCase.SlotColors[i];
                for (int k = 0; k < 8; k++)
                    Vfx.Spawn(mesh, Mat.Glow, from + Random.insideUnitSphere * 0.25f, (at - from + Random.insideUnitSphere * 0.3f) / FuseFlight, FuseFlight, 0.16f, 0.04f, color, 0f, 0f);
            }
        }
    }
}
