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
    public class GravewardenBrain : BossBrain
    {
        protected override DashStyle Dash => DashStyle.ShieldCharge;
        protected override bool Hunts => false;
        protected override bool LanceFans => false;
        protected override bool Crushes => false;
        protected override bool Pulls => false;
        protected override bool AutoDash => false;
        protected override ProjectileKind? QuickKind => null;

        [SerializeField] private float chargeWindup = 1.3f;
        [SerializeField] private float chargeSpeed = 17f;
        [SerializeField] private float chargeCooldown = 10f;
        [SerializeField] private float chargeMaxLength = 20f;
        [SerializeField] private float dazeSeconds = 2.8f;
        [SerializeField] private float frontalDamageTaken = 0.25f;

        public const float SoloFrontal = 0.55f, Opening = 1.4f, SweepCycle = 0.55f + 0.6f + Opening;
        public const float ShieldArc = 55f, ChargeHit = 1.4f, ChargeWidth = 2.6f, ChargeMinRange = 4.5f, ChargeFirst = 5f, ChargeMissRecover = 1f;
        public const float RendEvery = 9f, RendTell = 1.1f, RendStagger = 0.6f, RendPunish = 0.4f, RendPlant = 1.3f, RendLength = 15f, RendWidth = 1.7f, RendSpread = 15f, RendOffset = 7.5f, RendHit = 1.1f;
        public const float CrossWarn = 0.8f, CrossStep = 1.2f, CrossDuration = 4.8f, CrossEvery = 8f, CrossSpinEarly = 36f, CrossSpinLate = 45f, CrossHit = 0.4f;
        public const float FormSeconds = 2.6f, ThrowAt = 0.4f, ThrowTell = 0.9f, ThrowLength = 14f, ThrowWidth = 2.2f, ThrowHit = 1.2f, ThrowMinLength = 3f, ThrowLandBack = 1f, ThrowFlight = 0.3f, HurlSeconds = 0.8f;
        public const float RushMin = 6f, RushMax = 12f, RushCooldown = 9f, RushSpeed = 16f, RushTell = 0.9f, RushWidth = 2f, RushHit = 1.1f, RushOver = 2f;
        public const float ExhaleEvery = 10f, ExhaleWarn = 1f, ExhaleHold = 1.2f, ExhaleHit = 0.35f, BreathPace = 0.85f, LastStandSpeed = 1.12f;

        private static readonly float[] GravewardenGates = { 0.7f, 0.4f, 0.15f };
        private static readonly Color Rust = new Color(0.62f, 0.52f, 0.45f);
        private static readonly Color BoneTint = new Color(0.9f, 0.85f, 0.7f);
        private static readonly Color LastStandGlow = new Color(1f, 0.42f, 0.12f);

        private static readonly ComboString RushFollow = new ComboString
        {
            Steps = new[] { Cut(RigAction.WindSweep, RigAction.SweepStrike, 0.45f, 140f, 4f, 1f) },
            Punish = 1.2f,
            RecoverPose = RigAction.Kneel,
        };

        public readonly NetworkVariable<bool> GuardUp = new NetworkVariable<bool>(true);

        public override string DisplayName => "The Gravewarden";
        public override string Epithet => "Keeper of the First Door";
        protected override byte EntranceStyle => 1;
        public override string LastWords => "The door... is open. Forgive me. I held it as long as I could.";
        public override Progression.Deeds.Deed Deed => Progression.Deeds.Deed.Gravewarden;
        public override string Hint => "The shield lowers after the mace.";

        protected override float[] PhaseGates => GravewardenGates;
        private static readonly BossTactics GravewardenTactics = new BossTactics { Move = MoveStyle.Strafe, MoveEvery = 11f, Role = RoleKind.Intercept, RoleName = "SOUL LANTERNS", RoleGate = 1, RoleEvery = 26f, RoleHit = 0.8f, RoleAilment = Deepbound.Player.Ailment.Rotting, AilmentSeconds = 6f, Gimmick = GimmickKind.ClosingWalls, GimmickName = "THE CRYPT CLOSES", GimmickGate = 2, GimmickEvery = 34f, GimmickHit = 1f, GimmickAilment = Deepbound.Player.Ailment.Bleeding, Tint = new Color(0.6f, 0.85f, 0.75f) };
        protected override BossTactics Tactics => GravewardenTactics;
        protected override string DesperationName => "THE GRAVES OPEN";
        protected override string DesperationLine => "Every grave in this hall. Open!";
        public const float DesperationCross = 2.4f;
        private static readonly Color GraveTint = new Color(0.6f, 0.85f, 0.75f);

        protected override bool BeginDesperation() => CastZones(DesperationName, GraveTint, DesperationHit, Ailment.Rotting, RigAction.Cataclysm, DesperationLead, (show, start) =>
        {
            var c = DesperationArena(out var half);
            var x = Vector3.right;
            var z = Vector3.forward;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    AddZone(show, start, ZoneShape.Rect, c + x * (sx * DesperationCross) + z * (sz * (DesperationCross + (half.y - DesperationCross) * 0.5f)), x * sx, half.x - DesperationCross, half.y - DesperationCross);
            AddZone(show, start, ZoneShape.Rect, c - x * half.x, x, half.x * 2f, DesperationCross * 2f, 0f, true);
            AddZone(show, start, ZoneShape.Rect, c - z * half.y, z, half.y * 2f, DesperationCross * 2f, 0f, true);
        });

        public int ShieldCharges { get; private set; }
        public int WallDazes { get; private set; }
        public int RendFans { get; private set; }
        public int DoorCrosses { get; private set; }
        public int GraveRushes { get; private set; }
        public int Exhales { get; private set; }
        public bool ShieldThrown { get; private set; }

        public bool Opened => Time.time < openUntil;
        public bool Charging => charge != ChargeState.None;

        private enum ChargeState { None, Windup, Charging }
        private ChargeState charge;
        private float chargeAt, chargeLength, charged;
        private Vector3 chargeDir;
        private readonly HashSet<Health> trampled = new HashSet<Health>();

        private sealed class RendFan { public Vector3 From; public float Yaw, ShowAt, When; public bool Shown; }
        private readonly List<RendFan> rends = new List<RendFan>();

        private int stage;
        private float openUntil, nextCharge, nextRend, nextRush, nextExhale, crossAt = -1f;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            GuardUp.OnValueChanged += OnGuardChanged;
            if (Rig != null) Rig.Blocking = GuardUp.Value && Form.Value == 0;
            if (!IsServer) return;
            health.IncomingModifiers.Add(ShieldModifier);
            nextCharge = Time.time + ChargeFirst;
            PhaseName.Value = "The Shut Door";
        }

        public override void OnNetworkDespawn()
        {
            GuardUp.OnValueChanged -= OnGuardChanged;
            base.OnNetworkDespawn();
        }

        private void OnGuardChanged(bool was, bool now)
        {
            if (Rig != null) Rig.Blocking = now && Form.Value == 0;
        }

        protected override void OnPhaseGate(int index)
        {
            switch (index)
            {
                case 0:
                    stage = 1;
                    Transition("The Door Knocks Back", "You knock at the first door. Now it knocks back.", 2f, () => nextRend = Time.time + 1.5f, RigAction.Roar);
                    break;
                case 1:
                    stage = 2;
                    ChangeForm("Last Stand", "No more walls between us. Only the grave.", 1, FormSeconds, () =>
                    {
                        crossAt = Time.time + 4f;
                        nextRush = Time.time + 2f;
                    });
                    moveSpeed *= LastStandSpeed;
                    if (!ShieldThrown) StartCoroutine(ThrowShield(FormSeconds));
                    break;
                default:
                    stage = 3;
                    PacePhase = BreathPace;
                    Transition("The Grave Breathes", "The grave breathes out.", 1.6f, () => nextExhale = Time.time + 2f, RigAction.Roar);
                    break;
            }
        }

        protected override void BuildKit(byte form)
        {
            if (form == 0)
            {
                var sweep = Cut(RigAction.WindSweep, RigAction.SweepStrike, 0.6f, 200f, 4.1f, 1f);
                sweep.OnRelease = (_, _) => LowerShield();
                Kit.Add(new ComboString
                {
                    Steps = new[] { Cut(RigAction.Bash, RigAction.Bash, 0.55f, 90f, 2.8f, 0.7f), sweep },
                    Weight = 0.55f, MinRange = 0f, MaxRange = 3.5f, Recover = Opening, RecoverPose = RigAction.Recover,
                });
            }
            else
            {
                Kit.Add(new ComboString
                {
                    Steps = new[]
                    {
                        Cut(RigAction.Windup, RigAction.Swing, 0.6f, 150f, 4f, 1f),
                        Cut(RigAction.Backhand, RigAction.Backhand, 0.5f, 140f, 4f, 0.9f),
                        WheelSpin(0.75f), WheelSpin(0.65f), WheelSpin(0.58f),
                    },
                    Weight = 0.6f, MinRange = 0f, MaxRange = 4f, Punish = 1.6f, RecoverPose = RigAction.Stagger,
                });
            }
            var toll = Area(RigAction.WindHeavy, RigAction.Cleave, 0.85f, 2.6f, 2.4f, 1.4f, 0.4f);
            toll.HoldAt = 0.8f;
            Kit.Add(new ComboString { Steps = new[] { toll }, Weight = form == 0 ? 0.45f : 0.4f, MinRange = 0f, MaxRange = 4.5f, Punish = 1.8f, RecoverPose = RigAction.Kneel });
        }

        private static ComboStep WheelSpin(float windup)
        {
            var spin = Area(RigAction.WindSweep, RigAction.SweepStrike, windup, 3.6f, 0f, 0.8f);
            spin.Lunge = 1.2f;
            spin.Track = true;
            return spin;
        }

        private void LowerShield()
        {
            openUntil = Time.time + Opening * Pace;
            ShieldLowerRpc(transform.position + transform.forward * 0.8f + Vector3.up * 1.6f);
        }

        private float ShieldModifier(float damage, Vector3 attackerPosition)
        {
            if (damage >= KillDamage || !GuardUp.Value) return damage;
            var to = attackerPosition - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.25f || Vector3.Angle(transform.forward, to) >= ShieldArc) return damage;
            ShieldClangRpc();
            return damage * (scaledPlayers <= 1 ? SoloFrontal : frontalDamageTaken);
        }

        private void SyncGuard()
        {
            bool up = Form.Value == 0 && !Opened && !Punished && charge != ChargeState.Charging;
            if (GuardUp.Value != up) GuardUp.Value = up;
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead)
            {
                SyncGuard();
                ResolveRends();
                if (charge == ChargeState.Windup)
                {
                    agent.isStopped = true;
                    transform.rotation = Quaternion.LookRotation(chargeDir);
                    if (Time.time >= chargeAt) charge = ChargeState.Charging;
                    return;
                }
                if (charge == ChargeState.Charging)
                {
                    StepCharge();
                    return;
                }
            }
            base.Update();
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (base.ChooseSpecialAttack(distanceToTarget)) return true;
            if (stage >= 3 && Time.time >= nextExhale) { Exhale(); return true; }
            if (crossAt > 0f && Time.time >= crossAt) { DoorCross(); return true; }
            if (stage >= 1 && Time.time >= nextRend && CastGraveRend()) return true;
            return Form.Value >= 1 ? TryGraveRush(distanceToTarget) : TryShieldCharge(distanceToTarget);
        }

        private bool TryShieldCharge(float distanceToTarget)
        {
            if (Time.time < nextCharge || distanceToTarget < ChargeMinRange) return false;
            if (!CombatQuery.ClearLine(transform.position + Vector3.up * 1.2f, target)) return false;
            BeginChargeWindup();
            return true;
        }

        private void BeginChargeWindup()
        {
            float tell = Tell(chargeWindup);
            chargeDir = (target.TryGetComponent<PlayerLife>(out var quarry) ? PredictedFeet(quarry, tell) : target.transform.position) - transform.position;
            chargeDir.y = 0f;
            if (chargeDir.sqrMagnitude < 0.01f) chargeDir = transform.forward;
            chargeDir.Normalize();

            var from = transform.position;
            chargeLength = chargeMaxLength;
            if (NavMesh.Raycast(from, from + chargeDir * chargeMaxLength, out var hit, NavMesh.AllAreas)) chargeLength = hit.distance;

            charge = ChargeState.Windup;
            chargeAt = Time.time + tell;
            charged = 0f;
            nextCharge = Time.time + chargeCooldown;
            trampled.Clear();
            ShieldCharges++;

            PlayHeldRpc(RigAction.Charge, tell, 0.5f, chargeLength / chargeSpeed);
            LineTelegraphRpc(from, chargeDir, chargeLength + 1f, ChargeWidth, tell);
            ChargeTellRpc(from + Vector3.up * 2f);
        }

        private void StepCharge()
        {
            float step = chargeSpeed * Time.deltaTime;
            var before = transform.position;
            agent.Move(chargeDir * step);
            float moved = Vector3.Distance(before, transform.position);
            charged += moved;

            foreach (var victim in CombatQuery.Circle(transform.position, 1.8f, Team.Players))
            {
                if (!trampled.Add(victim)) continue;
                if (victim.TryGetComponent<KnightKit>(out var knight) && knight.ShieldRaised && Vector3.Dot(victim.transform.forward, -chargeDir) > 0.35f)
                {
                    ServerAddStagger(ShieldStopStagger);
                    ChargeBlockedRpc(victim.transform.position + Vector3.up * 1.2f);
                    EndCharge(false);
                    return;
                }
                if (trampled.Count == 1) PlayActionRpc(RigAction.Bash, 0.4f);
                victim.ServerDamage(Hit(ChargeHit), transform.position - chargeDir, NetworkObjectId);
                var side = Vector3.Cross(Vector3.up, chargeDir);
                if (Vector3.Dot(victim.transform.position - transform.position, side) < 0f) side = -side;
                KnockPlayer(victim, (side * 1.2f + chargeDir).normalized * 13f + Vector3.up * 4f);
            }

            if (moved < step * 0.4f) EndCharge(true);
            else if (charged >= chargeLength + 0.5f) EndCharge(false);
        }

        private void EndCharge(bool hitWall)
        {
            charge = ChargeState.None;
            if (hitWall)
            {
                WallDazes++;
                OpenPunish(dazeSeconds, RigAction.Stagger);
                ImpactFxRpc(transform.position + chargeDir, 14f);
                return;
            }
            busyUntil = Time.time + ChargeMissRecover;
            PlayHeldRpc(RigAction.Recover, 0.4f, 0.5f, ChargeMissRecover - 0.4f);
        }

        private bool CastGraveRend()
        {
            if (target == null) return false;
            var from = transform.position;
            float tell = Tell(RendTell);
            var aim = (target.TryGetComponent<PlayerLife>(out var quarry) ? PredictedFeet(quarry, tell) : target.transform.position) - from;
            aim.y = 0f;
            if (aim.sqrMagnitude < 0.25f) aim = transform.forward;
            aim.Normalize();
            float yaw = YawOf(aim);
            rends.Add(new RendFan { From = from, Yaw = yaw, ShowAt = Time.time, When = Time.time + tell });
            rends.Add(new RendFan { From = from, Yaw = yaw + (Random.value < 0.5f ? RendOffset : -RendOffset), ShowAt = Time.time + RendStagger, When = Time.time + RendStagger + tell });

            float total = tell + RendStagger + RendPunish;
            castUntil = Time.time + total;
            busyUntil = castUntil;
            nextRend = Time.time + RendEvery;
            if (stage == 1) crossAt = castUntil;
            transform.rotation = Quaternion.LookRotation(aim);
            PlayHeldRpc(RigAction.Plant, RendPlant, 0.6f, Mathf.Max(0f, total - RendPlant));
            RendPlantRpc(from + aim * 1.6f);
            return true;
        }

        private static Vector3 RendLane(float yaw, int lane) => Quaternion.Euler(0f, yaw + (lane - 1) * RendSpread, 0f) * Vector3.forward;

        private void ResolveRends()
        {
            for (int i = rends.Count - 1; i >= 0; i--)
            {
                var fan = rends[i];
                if (!fan.Shown && Time.time >= fan.ShowAt)
                {
                    fan.Shown = true;
                    for (int lane = 0; lane < 3; lane++) LineTelegraphRpc(fan.From, RendLane(fan.Yaw, lane), RendLength, RendWidth, fan.When - Time.time);
                }
                if (Time.time < fan.When) continue;
                rends.RemoveAt(i);
                StrikeFan(fan);
            }
        }

        private void StrikeFan(RendFan fan)
        {
            var lift = Vector3.up * 0.9f;
            foreach (var p in Standing())
            {
                if (!Reaches(p)) continue;
                for (int lane = 0; lane < 3; lane++)
                {
                    var dir = RendLane(fan.Yaw, lane);
                    if (!p.Health.SegmentTouchesBody(fan.From + lift, fan.From + lift + dir * RendLength, RendWidth * 0.5f)) continue;
                    p.Health.ServerDamage(Hit(RendHit), fan.From + Vector3.up, NetworkObjectId);
                    KnockPlayer(p.Health, Vector3.up * 6f + dir * 2f);
                    break;
                }
            }
            RendFans++;
            RendFxRpc(fan.From, fan.Yaw);
        }

        private void DoorCross()
        {
            float warn = Tell(CrossWarn);
            castUntil = Time.time + warn;
            busyUntil = Mathf.Max(busyUntil, castUntil);
            crossAt = stage >= 2 ? Time.time + CrossEvery : -1f;
            PlayActionRpc(RigAction.Slam, warn);
            StartPattern(new Pattern
            {
                Arms = 4, Interval = 0.2f, Spin = Form.Value >= 1 ? CrossSpinLate : CrossSpinEarly, StepEvery = CrossStep, Speed = 7f,
                Damage = Hit(CrossHit), Kind = ProjectileKind.Soul, Duration = CrossDuration, WarnSeconds = CrossWarn,
            });
            DoorCrosses++;
            DoorCrossRpc(warn);
        }

        private bool TryGraveRush(float distanceToTarget)
        {
            if (Time.time < nextRush || distanceToTarget < RushMin || distanceToTarget > RushMax) return false;
            if (!CombatQuery.ClearLine(transform.position + Vector3.up * 1.2f, target)) return false;
            return GraveRush();
        }

        private bool GraveRush()
        {
            if (target == null) return false;
            var from = transform.position;
            var to = target.transform.position - from;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return false;
            var end = target.transform.position + to.normalized * RushOver;
            if (NavMesh.Raycast(from, end, out var hit, NavMesh.AllAreas)) end = hit.position;
            if (!DashTo(end, RushSpeed, RushTell, RushWidth, RushHit, RigAction.Charge, 0f, () => StartCombo(RushFollow))) return false;
            nextRush = Time.time + RushCooldown;
            GraveRushes++;
            ChargeTellRpc(from + Vector3.up * 2f);
            return true;
        }

        private void Exhale()
        {
            nextExhale = Time.time + ExhaleEvery;
            OpenPunish(Tell(ExhaleWarn) + ExhaleHold, RigAction.Roar);
            for (int e = 0; e < 2; e++)
                StartPattern(new Pattern
                {
                    Arms = 4, Interval = 0.2f, Spin = e == 0 ? 5f : -5f, Speed = 8f, Damage = Hit(ExhaleHit), Kind = ProjectileKind.Soul,
                    Duration = 3.2f, Range = 22f, WarnSeconds = ExhaleWarn, Origin = Orbit(2.4f, e == 0 ? 50f : -50f, e * 180f),
                });
            Exhales++;
            ExhaleRpc(transform.position + Vector3.up * (health.CenterHeight * 1.8f));
        }

        private IEnumerator ThrowShield(float seconds)
        {
            float tell = Tell(ThrowTell);
            float release = Time.time + Mathf.Max(ThrowAt * seconds, tell);
            while (Time.time < release - tell)
            {
                yield return null;
                if (IsDead || !IsSpawned) yield break;
            }
            var from = transform.position;
            var aim = target != null ? target.transform.position - from : transform.forward;
            aim.y = 0f;
            if (aim.sqrMagnitude < 0.01f) aim = transform.forward;
            aim.Normalize();
            float length = ThrowLength;
            if (NavMesh.Raycast(from, from + aim * ThrowLength, out var hit, NavMesh.AllAreas)) length = hit.distance;
            transform.rotation = Quaternion.LookRotation(aim);
            LineTelegraphRpc(from, aim, length, ThrowWidth, tell);
            while (Time.time < release)
            {
                yield return null;
                if (IsDead || !IsSpawned) yield break;
            }

            PlayActionRpc(RigAction.Hurl, HurlSeconds);
            var lift = Vector3.up * 1.2f;
            LaneHit(from + lift, from + lift + aim * length, ThrowWidth * 0.5f, Hit(ThrowHit));
            var end = from + aim * Mathf.Max(0f, length - ThrowLandBack);
            ulong piece = 0;
            var director = World.DungeonDirector.Instance;
            if (director != null && length >= ThrowMinLength)
            {
                var wall = director.ServerSpawnMasonry(end, Quaternion.LookRotation(-aim));
                if (wall != null) piece = wall.NetworkObjectId;
            }
            ShieldThrown = true;
            ShieldThrowRpc(from + Vector3.up * 2f, end, piece);

            float rest = castUntil - Time.time - HurlSeconds;
            yield return new WaitForSeconds(HurlSeconds);
            if (!IsDead && IsSpawned && CurrentStance == Stance.Transition && rest > 0.1f) PlayHeldRpc(RigAction.Transform, rest, 0.55f, 0f);
        }

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            bool lastStand = form >= 1;
            var mount = rig.ArmL != null ? rig.ArmL.Find("ShieldMount") : null;
            if (mount != null) mount.gameObject.SetActive(!lastStand);
            rig.Blocking = !lastStand && GuardUp.Value;
            var grip = rig.ArmR != null ? rig.ArmR.Find("Grip") : null;
            var flail = grip != null ? grip.Find("GraveFlail") : null;
            if (!lastStand)
            {
                if (flail != null) Destroy(flail.gameObject);
                return;
            }
            if (grip != null && flail == null) BuildFlail(grip);
            rig.GlowColor = LastStandGlow * 1.6f;
            rig.RefreshGlow();
            if (health != null) HitZones.Forget(health);
        }

        private static void Tinted(GameObject part, Color c) => ArtLibrary.Tint(part.GetComponent<Renderer>(), c);

        private static void BuildFlail(Transform grip)
        {
            var root = MeshKit.Pivot(grip, "GraveFlail", Vector3.zero);
            MeshKit.Part(root, "LongHaft", MeshKit.Cylinder(0.028f, 0.025f, 0.5f, 6), Mat.Wood, new Vector3(0f, -0.6f, 0f));
            Tinted(MeshKit.Part(root, "Pommel", MeshKit.Ball(0.05f, 8, 6), Mat.Steel, new Vector3(0f, -0.62f, 0f)), Rust);
            for (int i = 0; i < 4; i++)
                Tinted(MeshKit.Part(root, "Link" + i, MeshKit.Cylinder(0.022f, 0.022f, 0.1f, 6), Mat.Steel, new Vector3(0.03f * i, 0.66f + i * 0.1f, 0f), new Vector3(0f, i * 90f, -8f * i)), Rust * 0.8f);
            var ball = new Vector3(0.14f, 1.12f, 0f);
            Tinted(MeshKit.Part(root, "FlailHead", MeshKit.Ball(0.15f, 10, 8), Mat.Steel, ball), Rust * 0.9f);
            for (int i = 0; i < 10; i++)
            {
                var dir = Quaternion.Euler(i < 5 ? 35f : -35f, i * 72f + (i < 5 ? 0f : 36f), 0f) * Vector3.forward;
                Tinted(MeshKit.Part(root, "Spike" + i, MeshKit.Cylinder(0.035f, 0f, 0.14f, 5), Mat.Steel, ball + dir * 0.13f, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles), Rust * 1.1f);
            }
        }

        private static void BuildShield(Transform parent)
        {
            var shield = MeshKit.Pivot(parent, "ThrownShield", Vector3.zero, new Vector3(-14f, 0f, 0f));
            MeshKit.Part(shield, "Board", MeshKit.Box(new Vector3(2.3f, 1.9f, 0.14f)), Mat.Wood, new Vector3(0f, 0.85f, 0f));
            Tinted(MeshKit.Part(shield, "Face", MeshKit.Box(new Vector3(2.2f, 1.8f, 0.06f)), Mat.Steel, new Vector3(0f, 0.85f, 0.1f)), Rust);
            for (int i = 0; i < 3; i++)
                Tinted(MeshKit.Part(shield, "Band" + i, MeshKit.Box(new Vector3(2.32f, 0.1f, 0.06f)), Mat.Steel, new Vector3(0f, 0.2f + i * 0.65f, 0.14f)), Rust * 0.8f);
            Tinted(MeshKit.Part(shield, "Boss", MeshKit.Ball(0.3f, 10, 6), Mat.Steel, new Vector3(0f, 0.95f, 0.16f), Vector3.zero, new Vector3(1f, 1f, 0.6f)), Rust);
            MeshKit.Part(shield, "Emblem", MeshKit.Ball(0.24f, 8, 6), Mat.Bone, new Vector3(0f, 1.5f, 0.18f), Vector3.zero, new Vector3(1f, 1f, 0.5f));
        }

        private static void DressShield(Transform piece)
        {
            var art = piece.Find("MasonryArt");
            if (art == null || art.Find("ThrownShield") != null) return;
            foreach (var r in art.GetComponentsInChildren<Renderer>()) r.enabled = false;
            BuildShield(art);
        }

        protected override void OnBroken()
        {
            charge = ChargeState.None;
            rends.Clear();
        }

        public override void ServerStun(float seconds)
        {
            if (charge == ChargeState.Windup)
            {
                charge = ChargeState.None;
                CancelTelegraphRpc();
            }
            if (charge == ChargeState.Charging) return;
            if (rends.Count > 0)
            {
                rends.Clear();
                CancelTelegraphRpc();
            }
            base.ServerStun(Mathf.Min(seconds, 0.5f));
        }

        public bool ServerDebugCharge()
        {
            if (!IsServer || Form.Value != 0 || charge != ChargeState.None) return false;
            AbortCombo();
            if (target == null) target = PickTarget();
            if (target == null) return false;
            BeginChargeWindup();
            return true;
        }

        public bool ServerDebugRend()
        {
            if (!IsServer) return false;
            AbortCombo();
            if (target == null) target = PickTarget();
            return CastGraveRend();
        }

        public bool ServerDebugDoorCross()
        {
            if (!IsServer) return false;
            AbortCombo();
            DoorCross();
            return true;
        }

        public bool ServerDebugRush()
        {
            if (!IsServer || Form.Value < 1) return false;
            AbortCombo();
            if (target == null) target = PickTarget();
            return GraveRush();
        }

        public bool ServerDebugExhale()
        {
            if (!IsServer) return false;
            AbortCombo();
            Exhale();
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShieldClangRpc() => Sfx.Play(Sound.Block, transform.position + transform.forward * 0.8f + Vector3.up * 1.6f, 0.9f, 0.7f);

        [Rpc(SendTo.ClientsAndHost)]
        private void ShieldLowerRpc(Vector3 at)
        {
            Sfx.Play(Sound.Block, at, 0.5f, 0.55f);
            Sfx.Play(Sound.Creak, at, 0.5f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChargeTellRpc(Vector3 at)
        {
            Sfx.Play(Sound.WarCry, at, 0.9f, 0.6f);
            Sfx.Play(Sound.Bash, at, 0.7f, 0.5f);
            Vfx.Embers(at, 8, Rust, 2f, 0.06f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChargeBlockedRpc(Vector3 at)
        {
            Sfx.Play(Sound.Block, at, 1f, 0.5f);
            Vfx.Flash(at, new Color(1f, 0.85f, 0.5f), 3f, 6f, 0.3f);
            Vfx.Embers(at, 14, new Color(1f, 0.8f, 0.4f), 5f, 0.06f, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RendPlantRpc(Vector3 at)
        {
            var floor = Vfx.Floor(at);
            Sfx.Play(Sound.Slam, floor + Vector3.up, 0.8f, 0.6f);
            Vfx.Smoke(floor, 3, 1f, 1.4f);
            Vfx.Embers(floor + Vector3.up * 0.2f, 10, BoneTint, 3f, 0.06f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RendFxRpc(Vector3 from, float yaw)
        {
            Sfx.Play(Sound.BoneBreak, from + RendLane(yaw, 1) * 4f + Vector3.up, 1f, 0.7f);
            for (int lane = 0; lane < 3; lane++)
            {
                var dir = RendLane(yaw, lane);
                for (int i = 1; i <= 7; i++)
                {
                    var at = from + dir * (i * RendLength / 7f);
                    Vfx.IceSpikes(at, 0.8f, 4, BoneTint);
                    Vfx.Embers(at, 2, BoneTint, 3f, 0.05f, 0.5f);
                }
            }
            Vfx.Smoke(from + RendLane(yaw, 1) * RendLength * 0.5f, 3, 2f, 1.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DoorCrossRpc(float warn) => StartCoroutine(Knocks(warn));

        private IEnumerator Knocks(float warn)
        {
            var soul = Arrows.HostileColor(ProjectileKind.Soul);
            int knocks = Mathf.CeilToInt(CrossDuration / CrossStep);
            float start = Time.time + warn;
            for (int k = 0; k < knocks; k++)
            {
                float at = start + k * CrossStep;
                while (Time.time < at) yield return null;
                if (IsDead || CurrentStance == Stance.Transition) yield break;
                Sfx.Play(Sound.Door, transform.position + Vector3.up * 1.5f, 0.9f, 0.55f);
                Vfx.Ring(Vfx.Floor(transform.position) + Vector3.up * 0.05f, 2.2f, soul, 0.35f);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ExhaleRpc(Vector3 at)
        {
            Sfx.Play(Sound.Whisper, at, 1f, 0.4f);
            Sfx.Play(Sound.Growl, at, 0.7f, 0.45f);
            Vfx.Smoke(at, 6, 1.2f, 2f);
            Vfx.Embers(at, 16, Arrows.HostileColor(ProjectileKind.Soul), 3f, 0.07f, 1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShieldThrowRpc(Vector3 from, Vector3 end, ulong piece)
        {
            var mount = Rig != null && Rig.ArmL != null ? Rig.ArmL.Find("ShieldMount") : null;
            if (mount != null) mount.gameObject.SetActive(false);
            Sfx.Play(Sound.Swing, from, 1f, 0.5f);
            StartCoroutine(FlyShield(from, end, piece));
        }

        private IEnumerator FlyShield(Vector3 from, Vector3 end, ulong piece)
        {
            var dir = end - from;
            dir.y = 0f;
            var facing = Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? -dir : Vector3.back);
            var flying = new GameObject("FlyingShield").transform;
            flying.SetPositionAndRotation(from, facing);
            BuildShield(flying);
            for (float t = 0f; t < ThrowFlight; t += Time.deltaTime)
            {
                float k = t / ThrowFlight;
                flying.SetPositionAndRotation(Vector3.Lerp(from, end, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f, facing * Quaternion.Euler(0f, k * 720f, 0f));
                yield return null;
            }
            Destroy(flying.gameObject);
            var land = Vfx.Floor(end);
            Sfx.Play(Sound.Slam, land + Vector3.up, 1f, 0.7f);
            Sfx.Play(Sound.Block, land + Vector3.up, 0.8f, 0.5f);
            Vfx.Smoke(land, 4, 1.4f, 1.6f);
            Vfx.Ring(land + Vector3.up * 0.05f, 2.2f, Rust, 0.5f);
            if (piece == 0) yield break;
            for (float wait = 0f; wait < 1f; wait += Time.deltaTime)
            {
                var net = NetworkManager;
                if (net != null && net.SpawnManager != null && net.SpawnManager.SpawnedObjects.TryGetValue(piece, out var obj) && obj != null)
                {
                    DressShield(obj.transform);
                    yield break;
                }
                yield return null;
            }
        }
    }
}
