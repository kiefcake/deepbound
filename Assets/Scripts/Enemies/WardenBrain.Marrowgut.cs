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
        private static readonly BossTactics MarrowTactics = new BossTactics { Move = MoveStyle.Leap, MoveEvery = 16f, Role = RoleKind.Spread, RoleName = "MARROW SPURS", RoleGate = 1, RoleEvery = 22f, RoleRadius = 2.8f, RoleHit = 0.8f, RoleAilment = Deepbound.Player.Ailment.Bleeding, AilmentSeconds = 5f, Tint = new Color(0.95f, 0.85f, 0.7f) };

        private const string MarrowHint = "Watch the club, not the skulls.";
        private const string MarrowSecondHint = "Bone walls leave one gap. Walk through the gold.";
        private const float MarrowScale = 1.45f;
        private static readonly float[] MarrowGates = { 0.66f, 0.33f };
        private static float MarrowShockwaveCooldown => 0f;
        private static Color MarrowShockwaveColor => new Color(1f, 0.6f, 0.3f);
        private static ProjectileKind? MarrowQuickKind => null;
        private static bool MarrowHunts => false;
        private static bool MarrowCrushes => false;
        private static bool MarrowPulls => false;
        private static bool MarrowDooms => false;
        private static bool MarrowLanceFans => false;
        private static bool MarrowAutoDash => false;
        private static float MarrowFuryAfter => 210f;
        private static float MarrowHugLimit => 1.2f;
        private bool MarrowWeakPointStartsOpen => base.WeakPointStartsOpen;
        private DashStyle MarrowDash => base.Dash;

        public const float MarrowHugRange = 3.2f, MarrowTossRange = 8f, MarrowTossEvery = 7f, MarrowDropRange = 9f, MarrowDropAfter = 2f, MarrowDropEvery = 9f;
        public const float MarrowWallGap = 4f, MarrowWallRest = 6f, MarrowWallLate = 5.5f, MarrowGapWide = 4f, MarrowGapNarrow = 3.2f, MarrowGapLate = 3.5f, MarrowWallSpeed = 5.5f;
        public const float MarrowShardRadius = 1.5f, MarrowShardSpeed = 6.5f, MarrowHammerAhead = 2.5f;
        public const int MarrowWallBurst = 3, MarrowShards = 6;
        private const float MarrowTossRadius = 2.4f, MarrowTossFlight = 1.3f, MarrowTossLate = 0.15f;
        private const float MarrowWallFallback = 12f, MarrowWallSpread = 6f, MarrowStompLand = 0.36f;
        private static readonly Color MarrowBone = new Color(0.78f, 0.7f, 0.56f);
        private static readonly Color MarrowFire = new Color(1f, 0.45f, 0.12f);

        private readonly List<(Vector3 at, float when)> marrowTosses = new List<(Vector3, float)>();
        private int marrowWallStage, marrowWallsLeft, marrowStomp;
        private float marrowWallAt, marrowBurstEnd, marrowHugSince = -1f, marrowFarSince = -1f, marrowDropAt;

        public int ShardScatters { get; private set; }
        public int HammerWaves { get; private set; }
        public int HeelStomps { get; private set; }
        public int ColossusDrops { get; private set; }

        private void MarrowSpawn() => nextSpecial = Time.time + 5f;

        private void MarrowDress(HumanoidRig rig)
        {
            var t = rig.Torso;
            GuardianKit.Colossus(rig);
            var ribs = new GameObject("MarrowRibs").transform;
            ribs.SetParent(t, false);
            var loose = new List<Transform>();
            foreach (Transform c in t) if (c.name == "GreatRib") loose.Add(c);
            foreach (var c in loose) c.SetParent(ribs, false);
            for (int i = 0; i < 6; i++)
                MeshKit.Part(t, "BackSpike", MeshKit.Lathe("wardenSpike", new[] { new Vector2(0.05f, 0f), new Vector2(0f, 0.32f) }, 5), Mat.Bone,
                    new Vector3(0f, 0.12f + i * 0.09f, -0.2f), new Vector3(-55f, 0f, (i % 2 == 0 ? 10f : -10f)));
            for (int i = 0; i < 5; i++)
            {
                float a = -50f + i * 25f;
                var at = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.22f, 0.36f - Mathf.Abs(i - 2) * 0.03f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.2f);
                MeshKit.Part(t, "TrophySkull", MeshKit.Ball(0.05f, 7, 5), Mat.Bone, at, default, new Vector3(1f, 1.1f, 1f));
                Tinted(MeshKit.Part(t, "TrophyEye", MeshKit.Box(new Vector3(0.04f, 0.012f, 0.01f)), Mat.Dark, at + new Vector3(0f, 0.01f, 0.045f)), Color.white);
            }
        }

        private void MarrowApplyForm(HumanoidRig rig, byte form)
        {
            bool unbound = form >= 1;
            var ribs = rig.Torso != null ? rig.Torso.Find("MarrowRibs") : null;
            if (ribs != null) ribs.gameObject.SetActive(!unbound);
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                if (arm == null) continue;
                var blade = arm.Find("MarrowRibBlade");
                if (!unbound)
                {
                    if (blade != null) Destroy(blade.gameObject);
                    continue;
                }
                if (blade != null) continue;
                float s = arm == rig.ArmL ? -1f : 1f;
                Tinted(MeshKit.Part(arm, "MarrowRibBlade", MeshKit.Cylinder(0.12f, 0f, 0.7f), Mat.Bone, new Vector3(s * 0.1f, -0.3f, -0.06f), new Vector3(155f, 0f, s * 20f)), MarrowBone);
            }
            if (!unbound) return;
            rig.GlowColor = MarrowFire * 1.6f;
            rig.RefreshGlow();
            if (health != null) HitZones.Forget(health);
        }

        private void MarrowBuildKit(byte form)
        {
            var pairSteps = new List<ComboStep>
            {
                Cut(RigAction.Windup, RigAction.Swing, 0.75f, 150f, 3.8f, 1.0f),
                Cut(RigAction.Backhand, RigAction.Backhand, 0.5f, 140f, 3.8f, 0.9f),
            };
            if (form >= 1) pairSteps.Add(MarrowHammerStep());
            Kit.Add(form >= 1
                ? new ComboString { Steps = pairSteps.ToArray(), Weight = 0.45f, MinRange = 0f, MaxRange = 4f, Punish = 1.8f, RecoverPose = RigAction.Plant }
                : new ComboString { Steps = pairSteps.ToArray(), Weight = 0.55f, MinRange = 0f, MaxRange = 4f, Recover = 1.1f, RecoverPose = RigAction.Recover });
            Kit.Add(new ComboString { Steps = new[] { MarrowHammerStep() }, Weight = form >= 1 ? 0.35f : 0.45f, MinRange = 0f, MaxRange = 4.5f, Punish = 1.8f, RecoverPose = RigAction.Plant });
            var stomp = Area(RigAction.Stomp, RigAction.Stomp, 0.75f, MarrowHugRange, 0f, 0.8f);
            stomp.HoldAt = 0.45f;
            stomp.Knock = 8f;
            stomp.OnRelease = (_, _) =>
            {
                HeelStomps++;
                marrowHugSince = -1f;
            };
            marrowStomp = Kit.Count;
            Kit.Add(new ComboString { Steps = new[] { stomp }, Weight = 0f, MinRange = 0f, MaxRange = MarrowHugRange, Recover = 0.8f, RecoverPose = RigAction.Recover });
        }

        private ComboStep MarrowHammerStep()
        {
            var hammer = Area(RigAction.WindHeavy, RigAction.Cleave, 0.9f, 3f, MarrowHammerAhead, 1.6f, 0.55f);
            hammer.HoldAt = 0.8f;
            hammer.OnRelease = (origin, dir) => MarrowHammerImpact(origin + dir * MarrowHammerAhead, dir);
            return hammer;
        }

        private void MarrowHammerImpact(Vector3 impact, Vector3 dir)
        {
            MarrowShardScatter(impact, dir);
            if (Form.Value < 1) return;
            LaunchShockwave(impact, 8f, 14f, Hit(0.7f));
            HammerWaves++;
        }

        private void MarrowShardScatter(Vector3 impact, Vector3 facing)
        {
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.001f) facing = transform.forward;
            float step = 360f / MarrowShards;
            for (int i = 0; i < MarrowShards; i++)
            {
                var dir = Quaternion.Euler(0f, step * 0.5f + i * step, 0f) * facing.normalized;
                FireFan(impact + dir * MarrowShardRadius + Vector3.up * 0.8f, dir, 1, 0f, MarrowShardSpeed, Hit(0.35f), ProjectileKind.Fang, 20f);
            }
            ShardScatters++;
        }

        private void MarrowPhaseGate(int index)
        {
            if (index > 0)
            {
                ChangeForm("Marrow Unbound", "BONES! MORE BONES!", 1, 2.6f, () =>
                {
                    PacePhase = 0.85f;
                    marrowWallStage = 2;
                    marrowWallAt = Time.time + MarrowWallLate * 0.5f;
                });
                return;
            }
            HintFeedRpc(MarrowSecondHint);
            Transition("Ossuary Avalanche", "More bones for the pile!", 1.8f, () =>
            {
                if (scaledPlayers > 1) SummonOf(minionPrefab, scaledPlayers - 1, 4.5f, 1.2f, true);
                marrowWallStage = 1;
                marrowWallsLeft = MarrowWallBurst;
                marrowWallAt = Time.time + 1.4f;
            }, RigAction.Roar);
        }

        private void MarrowBeginAttack() => WardenSwing();

        private bool MarrowSpecial(float distanceToTarget)
        {
            if (marrowWallStage > 0 && Time.time >= marrowWallAt && MarrowHeave()) return true;
            if (marrowHugSince >= 0f && Time.time - marrowHugSince >= HugLimit && marrowStomp < Kit.Count && StartCombo(Kit[marrowStomp]))
            {
                marrowHugSince = -1f;
                return true;
            }
            if (Form.Value >= 1 && marrowFarSince >= 0f && Time.time - marrowFarSince >= MarrowDropAfter && Time.time >= marrowDropAt && MarrowDrop()) return true;
            if (distanceToTarget <= MarrowTossRange || Time.time < nextSpecial || (marrowWallStage == 1 && Time.time < marrowBurstEnd)) return false;
            if (!MarrowBoneToss()) return false;
            nextSpecial = Time.time + MarrowTossEvery;
            return true;
        }

        private bool MarrowDebugSecond()
        {
            if (target == null) target = PickTarget();
            AbortCombo();
            return MarrowBoneToss();
        }

        public bool ServerDebugWall()
        {
            if (!IsServer || IsDead) return false;
            if (target == null) target = PickTarget();
            AbortCombo();
            return MarrowHeave();
        }

        public bool ServerDebugShards()
        {
            if (!IsServer || IsDead) return false;
            MarrowHammerImpact(transform.position + transform.forward * MarrowHammerAhead, transform.forward);
            return true;
        }

        public bool ServerDebugDrop()
        {
            if (!IsServer || IsDead) return false;
            if (target == null) target = PickTarget();
            AbortCombo();
            return MarrowDrop();
        }

        private bool MarrowUpdate()
        {
            MarrowResolveTosses();
            bool hugged = false;
            if (!Punished && !Immune)
                foreach (var p in Standing())
                    if (FlatDistance(p.transform.position) < MarrowHugRange) { hugged = true; break; }
            if (!hugged) marrowHugSince = -1f;
            else if (marrowHugSince < 0f) marrowHugSince = Time.time;
            bool far = target != null && FlatDistance(target.transform.position) > MarrowDropRange;
            if (!far) marrowFarSince = -1f;
            else if (marrowFarSince < 0f) marrowFarSince = Time.time;
            return false;
        }

        private void MarrowStun(float seconds) => base.ServerStun(Mathf.Min(seconds, StunCap));

        private void MarrowBroken()
        {
            marrowHugSince = -1f;
            marrowFarSince = -1f;
        }

        private bool MarrowHeave()
        {
            if (target == null) return false;
            var dir = target.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            dir.Normalize();
            transform.rotation = Quaternion.LookRotation(dir);
            var right = Vector3.Cross(Vector3.up, dir);
            var from = transform.position;
            MarrowWallSpan(from, right, out float lo, out float hi);
            float gap = marrowWallStage >= 2 ? MarrowGapLate : Mathf.Lerp(MarrowGapWide, MarrowGapNarrow, Mathf.InverseLerp(MarrowGates[0], MarrowGates[1], health.Fraction));
            float margin = gap / 2f + 0.3f;
            float gapAt = hi - lo > margin * 2f ? Mathf.Clamp(Random.Range(-MarrowWallSpread, MarrowWallSpread), lo + margin, hi - margin) : (lo + hi) / 2f;
            float mid = (lo + hi) / 2f;
            float hold = Tell(1f);
            float warn = hold + MarrowStompLand;
            castUntil = Time.time + warn + 0.25f;
            busyUntil = castUntil;
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            PlayHeldRpc(RigAction.Stomp, 0.6f, 0.45f, hold);
            MarrowHeaveFxRpc(from, warn);
            FireWall(from + right * mid, dir, hi - lo, gapAt - mid, gap, MarrowWallSpeed, Hit(0.5f), ProjectileKind.Fang, 30f, warn);
            if (marrowWallStage >= 2) marrowWallAt = Time.time + MarrowWallLate;
            else if (marrowWallStage == 1)
            {
                marrowBurstEnd = Time.time + MarrowWallGap;
                bool more = --marrowWallsLeft > 0;
                if (!more) marrowWallsLeft = MarrowWallBurst;
                marrowWallAt = marrowBurstEnd + (more ? 0f : MarrowWallRest);
            }
            return true;
        }

        private void MarrowWallSpan(Vector3 from, Vector3 right, out float lo, out float hi)
        {
            if (!ArenaBounds(out var c, out var size))
            {
                lo = -MarrowWallFallback;
                hi = MarrowWallFallback;
                return;
            }
            hi = size.x + size.y;
            lo = -hi;
            MarrowClip(from.x, right.x, c.x, size.x / 2f - WallInset, ref lo, ref hi);
            MarrowClip(from.z, right.z, c.z, size.y / 2f - WallInset, ref lo, ref hi);
            if (hi > lo) return;
            lo = -MarrowWallFallback;
            hi = MarrowWallFallback;
        }

        private static void MarrowClip(float p, float r, float centre, float half, ref float lo, ref float hi)
        {
            if (Mathf.Abs(r) < 0.0001f) return;
            float a = (centre - half - p) / r, b = (centre + half - p) / r;
            lo = Mathf.Max(lo, Mathf.Min(a, b));
            hi = Mathf.Min(hi, Mathf.Max(a, b));
        }

        private bool MarrowDrop()
        {
            if (target == null || !target.TryGetComponent<PlayerLife>(out var quarry)) return false;
            var at = PredictedFeet(quarry, 0.8f);
            if (!LeapSlam(at, 0.9f, 0.8f, 3.5f, 1.3f, 1.2f, () => ColossusDrops++)) return false;
            marrowDropAt = Time.time + MarrowDropEvery;
            marrowFarSince = -1f;
            MarrowDropCueRpc(transform.position);
            return true;
        }

        private bool MarrowBoneToss()
        {
            if (target == null || !target.TryGetComponent<PlayerLife>(out var quarry)) return false;
            float flight = Tell(MarrowTossFlight);
            var at = PredictedFeet(quarry, flight);
            var face = at - transform.position;
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);
            marrowTosses.Add((at, Time.time + flight));
            busyUntil = Time.time + 0.8f;
            PlayActionRpc(RigAction.Lob, 0.7f);
            TintedCircleRpc(at, MarrowTossRadius, flight, new Color(0.9f, 0.82f, 0.65f, 0.24f));
            MarrowTossFxRpc(transform.position + Vector3.up * 3.2f, at, flight);
            SecondMoves++;
            return true;
        }

        private void MarrowResolveTosses()
        {
            for (int i = marrowTosses.Count - 1; i >= 0; i--)
            {
                var (at, when) = marrowTosses[i];
                if (Time.time < when) continue;
                marrowTosses.RemoveAt(i);
                MarrowSlamFxRpc(at, MarrowTossRadius);
                if (Time.time - when > MarrowTossLate) continue;
                foreach (var v in CombatQuery.Circle(at, MarrowTossRadius, Team.Players))
                {
                    v.ServerDamage(Hit(1.2f), at + Vector3.up, NetworkObjectId);
                    var away = v.transform.position - at;
                    away.y = 0f;
                    KnockPlayer(v, (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward) * 7f + Vector3.up * 4f);
                }
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MarrowSlamFxRpc(Vector3 at, float radius)
        {
            Sfx.Play(Sound.Slam, at, 1f, 0.6f);
            Vfx.Ring(at, radius, new Color(1f, 0.6f, 0.3f), 0.45f);
            Vfx.Smoke(at, 5, radius * 0.5f, 1.4f);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < 16f) local.ViewModelBlockImpact();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MarrowHeaveFxRpc(Vector3 feet, float warn)
        {
            Sfx.Play(Sound.Growl, feet + Vector3.up * 3f, 0.8f, 0.55f);
            Vfx.Embers(Vfx.Floor(feet) + Vector3.up * 0.2f, 12, MarrowBone, 3f, 0.08f, 0.8f);
            StartCoroutine(MarrowHeaveLand(feet, warn));
        }

        private System.Collections.IEnumerator MarrowHeaveLand(Vector3 feet, float warn)
        {
            yield return new WaitForSeconds(warn);
            var floor = Vfx.Floor(feet) + Vector3.up * 0.05f;
            Sfx.Play(Sound.Slam, floor, 0.9f, 0.5f);
            Vfx.Ring(floor, 2.2f, MarrowBone, 0.4f);
            Vfx.Smoke(floor, 6, 1.6f, 1.3f);
            Vfx.Embers(floor + Vector3.up * 0.2f, 16, MarrowBone, 5f, 0.09f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MarrowDropCueRpc(Vector3 feet)
        {
            Sfx.Play(Sound.Growl, feet + Vector3.up * 3f, 1f, 0.45f);
            Vfx.Smoke(Vfx.Floor(feet), 6, 1.8f, 1.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MarrowTossFxRpc(Vector3 from, Vector3 to, float seconds)
        {
            Sfx.Play(Sound.Swing, from, 1f, 0.5f);
            StartCoroutine(MarrowLob(from, to, seconds));
        }

        private System.Collections.IEnumerator MarrowLob(Vector3 from, Vector3 to, float seconds)
        {
            var rock = MeshKit.Part(null, "Bone Toss", MeshKit.Ball(0.55f, 8, 6), Mat.Bone, from);
            if (rock.TryGetComponent<Collider>(out var col)) Destroy(col);
            Destroy(rock, seconds + 0.2f);
            float h = Mathf.Max(3f, Vector3.Distance(from, to) * 0.35f);
            for (float t = 0f; t < seconds && rock != null; t += Time.deltaTime)
            {
                float k = t / seconds;
                rock.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (4f * h * k * (1f - k));
                rock.transform.Rotate(300f * Time.deltaTime, 170f * Time.deltaTime, 0f);
                yield return null;
            }
            if (rock != null) Destroy(rock);
        }
    }
}
