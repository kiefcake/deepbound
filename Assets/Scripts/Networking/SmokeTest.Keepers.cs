using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private static Vector3 OpenLane(Vector3 from, Vector3 prefer, float length)
        {
            prefer.y = 0f;
            prefer = prefer.sqrMagnitude > 0.01f ? prefer.normalized : Vector3.forward;
            if (!UnityEngine.AI.NavMesh.SamplePosition(from, out var start, 2f, UnityEngine.AI.NavMesh.AllAreas)) return prefer;
            var best = prefer;
            float bestReach = -1f;
            for (int i = 0; i < 16; i++)
            {
                var dir = Quaternion.Euler(0f, i * 22.5f, 0f) * prefer;
                float reach = UnityEngine.AI.NavMesh.Raycast(start.position, start.position + dir * length, out var hit, UnityEngine.AI.NavMesh.AllAreas) ? hit.distance : length;
                if (reach >= length) return dir;
                if (reach > bestReach) { bestReach = reach; best = dir; }
            }
            return best;
        }

        private static Vector3 LanePoint(Vector3 from, Vector3 dir, float want, out float lane)
        {
            lane = want;
            if (!UnityEngine.AI.NavMesh.SamplePosition(from, out var start, 2f, UnityEngine.AI.NavMesh.AllAreas)) return from + dir * want;
            if (UnityEngine.AI.NavMesh.Raycast(start.position, start.position + dir * want, out var hit, UnityEngine.AI.NavMesh.AllAreas)) lane = hit.distance;
            return start.position + dir * Mathf.Max(0f, Mathf.Min(want, lane - 0.8f));
        }

        private sealed class PullMeter
        {
            private readonly FirstPersonMotor motor;
            private Vector3 last;
            private float lastAt;

            public float Peak { get; private set; }
            public float Expected { get; private set; }
            public float Moved { get; private set; }

            public PullMeter(FirstPersonMotor motor)
            {
                this.motor = motor;
                last = Flat3(motor.transform.position);
                lastAt = Time.time;
            }

            public void Sample()
            {
                var v = Flat3(motor.PullNow + motor.ImpulseNow);
                float speed = v.magnitude;
                Peak = Mathf.Max(Peak, speed);
                Expected += speed * (Time.time - lastAt);
                var at = Flat3(motor.transform.position);
                Moved += Vector3.Distance(at, last);
                last = at;
                lastAt = Time.time;
            }

            public override string ToString() => "owner got peak " + Peak.ToString("F1") + " m/s, about " + Expected.ToString("F1") + " m expected, " + Moved.ToString("F1") + " m moved";
        }

        private static string LaneBlocker(NetworkPlayer local, Vector3 puller)
        {
            var cc = local.GetComponent<CharacterController>();
            var pos = local.transform.position;
            var to = Flat3(puller - pos);
            float reach = to.magnitude - 1.2f;
            if (cc == null || reach <= 0.1f) return "none";
            var centre = pos + cc.center;
            float half = Mathf.Max(0f, cc.height * 0.5f - cc.radius);
            var hits = Physics.CapsuleCastAll(centre + Vector3.up * half, centre - Vector3.up * half, cc.radius * 0.95f, to.normalized, reach, ~0, QueryTriggerInteraction.Ignore);
            RaycastHit first = default;
            bool any = false;
            foreach (var h in hits)
            {
                if (h.collider == cc || h.collider.transform.IsChildOf(local.transform) || h.distance <= 0f) continue;
                if (!any || h.distance < first.distance) { first = h; any = true; }
            }
            return any ? first.collider.name + " (" + first.collider.GetType().Name + ", parent " + (first.collider.transform.parent != null ? first.collider.transform.parent.name : "-") + ") at " + first.point.ToString("F1") + ", " + first.distance.ToString("F1") + " m" : "none";
        }

        // Killed rather than despawned, so the floor's room bookkeeping still closes.
        private static int ClearBystanders(Vector3 centre, float radius)
        {
            int cleared = 0;
            foreach (var e in EnemyBrain.All.ToArray())
            {
                if (e == null || e.IsDead || e is BossBrain || Vector3.Distance(e.transform.position, centre) > radius) continue;
                e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                cleared++;
            }
            return cleared;
        }

        private static void ClearPlayerState(NetworkPlayer local)
        {
            var life = local.GetComponent<PlayerLife>();
            life.Health.Shield.Value = 0f;
            life.ServerDebugInvulnerable(0f);
            life.Health.ServerSetFraction(1f);
            if (local.TryGetComponent<Flasks>(out var flasks)) { flasks.IronbarkUntil.Value = 0; flasks.StasisUntil.Value = 0; }
            if (local.TryGetComponent<PlayerDebuffs>(out var deb)) { deb.ServerCleanse(); deb.ServerResetGrace(); }
        }

        private static float Struck(Health h, Vector3 from, ulong by)
        {
            float before = h.Current.Value;
            h.ServerDamage(5f, from, by);
            return before - h.Current.Value;
        }

        // The middle of three: a relic that fires on some hits must not pass for the blow itself.
        private static float StruckUsual(Health h, Vector3 from, ulong by)
        {
            float a = Struck(h, from, by), b = Struck(h, from, by), c = Struck(h, from, by);
            return Mathf.Max(Mathf.Min(a, b), Mathf.Min(Mathf.Max(a, b), c));
        }

        private static Vector3 Ahead(Component of, float reach)
        {
            var f = of.transform.forward;
            f.y = 0f;
            return of.transform.position + (f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward) * reach;
        }

        private IEnumerator KeeperChecks(NetworkPlayer local, DungeonDirector dd)
        {
            var home = local.transform.position;
            var fwd = OpenLane(home, local.transform.forward, 18f);
            var life = local.GetComponent<PlayerLife>();
            var prog = local.GetComponent<PlayerProgress>();
            // A relic from an earlier check's chest can strike back or add damage: Martyr's Thorns stuns the warden with his own slam.
            foreach (var relic in Loot.Relics.All) prog.ServerDebugRemoveRelic(relic);

            var wight = dd.ServerDebugSpawn("lanternwight", home + fwd * 11f, false, true) as LanternwightBrain;
            var guest = dd.ServerDebugSpawn("skeleton", home + fwd * 13f, false, true);
            if (wight == null || guest == null) Log("lanternwight light", "no lanternwight", false);
            else
            {
                yield return new WaitForSeconds(0.4f);
                var gh = guest.GetComponent<Health>();
                var wh = wight.GetComponent<Health>();
                float far = EnemyBrain.LanternReach + 22f;
                bool guarded = guest.LanternGuarded;
                int openers0 = guest.Openers;
                gh.ServerSetMax(500f, refill: true);
                float cut = StruckUsual(gh, Ahead(guest, far), local.NetworkObjectId);
                float full = StruckUsual(gh, wight.transform.position, local.NetworkObjectId);
                bool unaware = guest.Openers == openers0;
                bool ratio = full > 0.1f && Mathf.Abs(cut / full - EnemyBrain.LanternTaken) < 0.05f;

                HitZones.Along(wh, wight.FlameAt + Vector3.up * 2f, wight.FlameAt, out _);
                wh.ServerDamage(wh.Max.Value * 0.2f, wight.transform.position, local.NetworkObjectId);
                bool doused = wight.State == LanternwightBrain.LampState.Dropped && wight.Douses == 1;
                yield return new WaitForSeconds(0.5f);
                var guestAt = guest.transform.position;
                gh.ServerSetFraction(1f);
                bool sheltered = LanternwightBrain.Shelters(guestAt), ringed = guest.LanternGuarded;
                float darkOut = Struck(gh, Ahead(guest, far), local.NetworkObjectId);
                float darkIn = Struck(gh, Ahead(guest, 1.2f), local.NetworkObjectId);
                float darkBack = Struck(gh, Ahead(guest, -1.2f), local.NetworkObjectId);
                bool darkFull = !sheltered && !ringed && darkIn > 0.1f && Mathf.Abs(darkOut - darkIn) < 0.05f;
                float backRatio = darkBack / Mathf.Max(0.01f, darkIn);
                bool backstab = darkIn > 0.1f && Mathf.Abs(backRatio - Difficulty.BackstabMultiplier) < 0.05f;
                if (guest.IsSpawned) guest.NetworkObject.Despawn();

                local.RescueRpc(wight.DropAt.Value + Vector3.up * 0.1f);
                float spentWait = LanternwightBrain.RelightSeconds + LanternwightBrain.SconceGrace + 1f;
                for (float t = 0f; t < spentWait && wight.State == LanternwightBrain.LampState.Dropped; t += 0.25f)
                {
                    life.Health.ServerSetFraction(1f);
                    yield return new WaitForSeconds(0.25f);
                }
                bool spent = wight.State == LanternwightBrain.LampState.Spent && wight.Relights == 0 && !LanternwightBrain.Shelters(guestAt);
                local.RescueRpc(home);
                Log("lanternwight light", "outsiders take " + (cut / Mathf.Max(0.01f, full)).ToString("F2") + " of a lit hit (" + cut.ToString("F2") + " of " + full.ToString("F2") + "), guarded " + guarded + ", no opener " + unaware + ", struck lantern douses " + doused
                    + ", dark foes take full " + darkFull + " (outside " + darkOut.ToString("F2") + ", inside " + darkIn.ToString("F2") + ", sheltered " + sheltered + ", ring " + ringed + ", hp " + gh.Current.Value.ToString("F0") + ")"
                    + ", backstabs return in the dark " + backstab + " (x" + backRatio.ToString("F2") + ")"
                    + ", standing on it keeps it dark " + spent + " (" + wight.State + ")",
                    guarded && unaware && ratio && doused && darkFull && backstab && spent);

                var second = dd.ServerDebugSpawn("lanternwight", home + fwd * 14f, false, true) as LanternwightBrain;
                if (second != null)
                {
                    yield return new WaitForSeconds(0.4f);
                    second.ServerDebugDouse();
                    float dousedAt = Time.time, took = -1f, fromSconce = -1f;
                    for (float t = 0f; t < LanternwightBrain.RelightSeconds + LanternwightBrain.SconceGrace + 1f && second.Relights == 0; t += 0.1f)
                    {
                        yield return new WaitForSeconds(0.1f);
                        if (second.Relights == 0) continue;
                        took = Time.time - dousedAt;
                        fromSconce = Vector3.Distance(Flat3(second.transform.position), Flat3(second.Sconce));
                    }
                    bool relit = second.Relights == 1 && second.State != LanternwightBrain.LampState.Dropped && second.State != LanternwightBrain.LampState.Spent;
                    bool waited = took >= LanternwightBrain.RelightSeconds - 0.1f;
                    Log("lanternwight relight", "left alone the wight relights the lantern " + relit + " (" + second.State + ") after " + took.ToString("F1") + " s, no sooner than " + LanternwightBrain.RelightSeconds + " s " + waited + ", " + fromSconce.ToString("F1") + " m from its sconce",
                        relit && waited);
                    if (second.IsSpawned) second.NetworkObject.Despawn();
                }
                else Log("lanternwight relight", "no second lanternwight", false);
                if (wight.IsSpawned) wight.NetworkObject.Despawn();
            }

            var dying = dd.ServerDebugSpawn("lanternwight", home + fwd * 12f, false, true) as LanternwightBrain;
            if (dying == null) Log("lanternwight dies dark", "no lanternwight", false);
            else
            {
                yield return new WaitForSeconds(0.4f);
                var at = dying.transform.position;
                bool litBefore = LanternwightBrain.Shelters(at) && dying.State == LanternwightBrain.LampState.Hoisted;
                dying.GetComponent<Health>().ServerDamage(1e6f, at);
                yield return new WaitForSeconds(0.3f);
                bool dark = dying.State == LanternwightBrain.LampState.Spent && !LanternwightBrain.Shelters(at);
                float fell = Vector3.Distance(Flat3(dying.DropAt.Value), Flat3(at));
                Log("lanternwight dies dark", "lit before " + litBefore + ", the lantern falls and goes out on death " + dark + " (" + dying.State + ", " + fell.ToString("F1") + " m from the body)",
                    litBefore && dark && fell < 3f);
                if (dying.IsSpawned) dying.NetworkObject.Despawn();
            }

            int bystanders = ClearBystanders(home, 14f);
            var warden = dd.ServerDebugSpawn("warden", LanePoint(home, fwd, 9f, out float wardenLane), false, true) as ChainWardenBrain;
            if (warden == null) Log("chain warden reel", "no chain warden", false);
            else
            {
                yield return new WaitForSeconds(0.4f);
                ClearPlayerState(local);
                float startGap = Vector3.Distance(local.transform.position, warden.transform.position);
                float hp0 = life.Health.Current.Value;
                warden.ServerDebugHook(life);
                bool out0 = warden.ChainOut;
                float gap = startGap;
                var motor = local.GetComponent<FirstPersonMotor>();
                var controller = local.GetComponent<CharacterController>();
                var flasks = local.GetComponent<Flasks>();
                string blocker = LaneBlocker(local, warden.transform.position);
                var meter = new PullMeter(motor);
                int reelFrames = 0, motorOff = 0, held = 0;
                float reelTime = 0f, reelStart = -1f;
                for (float t = 0f; t < ChainWardenBrain.HookWindup + ChainWardenBrain.ReelSeconds + 1.5f && warden.Slams == 0; t += 0.05f)
                {
                    yield return new WaitForSeconds(0.05f);
                    if (!warden.Reeling) continue;
                    if (reelStart < 0f) reelStart = Time.time;
                    meter.Sample();
                    gap = Vector3.Distance(local.transform.position, warden.transform.position);
                    reelFrames++;
                    if (!motor.enabled || !controller.enabled || motor.Pinned || motor.Mantling || motor.Frozen) motorOff++;
                    if (flasks != null && (flasks.Ironbark || flasks.InStasis)) held++;
                }
                reelTime = reelStart < 0f ? 0f : Time.time - reelStart;
                string reelWhy = " (peak pull " + warden.PeakPull.ToString("F1") + " m/s, " + reelFrames + " samples over " + reelTime.ToString("F1") + " s, motor off " + motorOff + ", ironbark or stasis " + held
                    + ", fps " + (1f / Mathf.Max(0.001f, Time.smoothDeltaTime)).ToString("F0") + ", " + meter + ", bystanders cleared " + bystanders + ", in the way " + blocker + ", last hit by " + life.Health.LastHitTag + ", hook missed " + warden.Misses + ", snapped " + warden.Snaps + ", warden at " + (warden.GetComponent<Health>().Fraction * 100f).ToString("F0") + "% stunned " + warden.IsStunned + ", slam landed " + warden.LastSlamLanded + " at " + warden.LastSlamGap.ToString("F1") + " m)";
                float lost = hp0 - life.Health.Current.Value;
                float dealt = warden.LastSlam;
                bool slammed = warden.Slams == 1 && dealt > 0f && dealt <= warden.SlamHit + 0.01f && dealt < life.Health.Max.Value * 0.9f;
                bool pulled = gap < startGap - 3f;
                local.RescueRpc(home);
                life.Health.ServerSetFraction(1f);
                yield return new WaitForSeconds(0.3f);

                int misses0 = warden.Misses;
                warden.ServerDebugHook(life);
                for (float t = 0f; t < ChainWardenBrain.HookWindup + 0.6f && warden.ChainOut && !warden.Reeling; t += 0.05f) yield return new WaitForSeconds(0.05f);
                yield return new WaitForSeconds(0.15f);
                bool reelingAtHit = warden.Reeling;
                int snaps0 = warden.Snaps, missed = warden.Misses - misses0;
                var wh = warden.GetComponent<Health>();
                var zone = HitZones.Along(wh, warden.LinkAt(2) + Vector3.up, warden.LinkAt(2), out _);
                float struck = wh.ServerDamage(1f, local.transform.position, local.NetworkObjectId);
                bool snapped = reelingAtHit && warden.Snaps == snaps0 + 1 && !warden.ChainOut;
                yield return new WaitForSeconds(ChainWardenBrain.ReelSeconds + 0.6f);
                bool noSlam = warden.Slams == 1;
                string snapWhy = " (reeling " + reelingAtHit + ", hook missed " + missed + ", zone " + zone + ", dealt " + struck.ToString("F2") + ", snaps " + snaps0 + " -> " + warden.Snaps + ", slams " + warden.Slams + ")";
                Log("chain warden reel", "hook out " + out0 + ", reeled from " + startGap.ToString("F1") + " m to " + gap.ToString("F1") + " m " + pulled + " (lane " + wardenLane.ToString("F1") + " m)" + reelWhy + ", one flat slam of " + dealt.ToString("F0") + " (hp lost " + lost.ToString("F0") + ", slams " + warden.Slams + ", cap " + warden.SlamHit.ToString("F0") + ") " + slammed + ", snapped chain cancels the slam " + (snapped && noSlam) + snapWhy,
                    out0 && pulled && slammed && snapped && noSlam);
                if (warden.IsSpawned) warden.NetworkObject.Despawn();
                local.RescueRpc(home);
            }

            var dodger = dd.ServerDebugSpawn("warden", LanePoint(home, fwd, 9f, out _), false, true) as ChainWardenBrain;
            if (dodger == null) Log("chain warden counters", "no chain warden", false);
            else
            {
                yield return new WaitForSeconds(0.4f);
                life.Health.ServerSetFraction(1f);
                dodger.ServerDebugHook(life);
                yield return new WaitForSeconds(ChainWardenBrain.HookWindup - 0.15f);
                life.ServerDebugInvulnerable(0.5f);
                yield return new WaitForSeconds(0.4f);
                bool dodged = dodger.Snaps == 1 && !dodger.ChainOut && !dodger.Reeling;
                yield return new WaitForSeconds(ChainWardenBrain.ReelSeconds + ChainWardenBrain.ReelGrace + 0.3f);
                bool dodgedNoSlam = dodger.Slams == 0;
                local.RescueRpc(home);
                yield return new WaitForSeconds(ChainWardenBrain.SnapRecoil + 0.3f);

                dodger.ServerDebugHook(life);
                yield return new WaitForSeconds(ChainWardenBrain.HookWindup + 0.3f);
                bool reeling = dodger.Reeling;
                dodger.GetComponent<Health>().ServerDamage(1e6f, dodger.transform.position);
                yield return new WaitForSeconds(0.3f);
                bool released = !dodger.ChainOut && dodger.Snaps == 2;
                yield return new WaitForSeconds(ChainWardenBrain.ReelSeconds);
                bool deadNoSlam = dodger.Slams == 0;
                Log("chain warden counters", "a dodge as the hook lands snaps it " + dodged + " with no slam " + dodgedNoSlam + ", killing him mid-reel drops the chain " + (reeling && released) + " (reeling " + reeling + ", snaps " + dodger.Snaps + ") with no slam " + deadNoSlam,
                    dodged && dodgedNoSlam && reeling && released && deadNoSlam);
                if (dodger.IsSpawned) dodger.NetworkObject.Despawn();
                local.RescueRpc(home);
                life.Health.ServerSetFraction(1f);
            }

            var lane = home;
            if (UnityEngine.AI.NavMesh.SamplePosition(home, out var laneStart, 2f, UnityEngine.AI.NavMesh.AllAreas)) lane = laneStart.position;
            var laneDir = OpenLane(lane, fwd, 18f);
            float reach = UnityEngine.AI.NavMesh.Raycast(lane, lane + laneDir * 18f, out var laneHit, UnityEngine.AI.NavMesh.AllAreas) ? laneHit.distance : 18f;
            float span = Mathf.Clamp(reach - 1f, 8f, 17f) / 17f;
            var coffer = lane + laneDir * 12f * span;
            var plateA = lane + laneDir * 7f * span;
            var plateB = lane + laneDir * 17f * span;
            var slide = (plateB - plateA).normalized;
            var brazier = plateB - slide * SideShrine.VaultShove;
            var vault = dd.ServerDebugVault(coffer, plateA, plateB, brazier, new List<Vector3> { lane + laneDir * 3f });
            const int vaultGroup = 9987;
            yield return new WaitForSeconds(0.5f);
            local.RescueRpc(plateA + Vector3.up * 0.1f);
            yield return new WaitForSeconds(SideShrine.VaultHold + 1.2f);
            bool shut = !dd.VaultOpened(vaultGroup) && vault.VaultHeld.Value < SideShrine.VaultHold * 0.2f;
            int trickled = dd.VaultFoes(vaultGroup)?.Count(b => b != null && b.IsSpawned) ?? 0;
            var cart = SideShrine.All.FirstOrDefault(s => s != null && s.IsSpawned && s.Type.Value == SideShrine.Kind.VaultBrazier && s.Group.Value == vaultGroup);
            bool pushed = false;
            bool onMesh = UnityEngine.AI.NavMesh.SamplePosition(plateB, out _, 1f, UnityEngine.AI.NavMesh.AllAreas);
            if (cart != null)
            {
                local.RescueRpc(cart.transform.position - slide * 1.1f);
                yield return new WaitForSeconds(0.3f);
                cart.ServerDebugUse(prog);
                yield return new WaitForSeconds(0.6f);
                pushed = (cart.Slide.Value - plateB).sqrMagnitude < 0.25f;
                foreach (var b in dd.VaultFoes(vaultGroup)?.ToList() ?? new List<EnemyBrain>()) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                local.RescueRpc(plateA + Vector3.up * 0.1f);
                for (float t = 0f; t < SideShrine.VaultHold + 1.5f && !dd.VaultOpened(vaultGroup); t += 0.25f)
                {
                    life.Health.ServerSetFraction(1f);
                    yield return new WaitForSeconds(0.25f);
                }
            }
            bool open = dd.VaultOpened(vaultGroup);
            float offPlate = Vector3.Distance(Flat3(local.transform.position), Flat3(plateA));
            Log("pressure vault", "one plate alone leaves it shut " + shut + ", " + trickled + " foes trickled in, the brazier shoves onto the far plate " + pushed + " (navmesh " + onMesh + ", open lane " + reach.ToString("F1") + " m)" + ", both plates open the coffer " + open
                + (open ? "" : " (held " + vault.VaultHeld.Value.ToString("F1") + " s, you " + offPlate.ToString("F1") + " m from the plate, brazier " + (cart != null ? Vector3.Distance(Flat3(cart.Slide.Value), Flat3(plateB)).ToString("F1") : "-") + " m from its plate)"),
                shut && trickled >= 1 && pushed && open);
            foreach (var s in SideShrine.All.ToList()) if (s != null && s.IsSpawned && s.Group.Value == vaultGroup) s.NetworkObject.Despawn();
            foreach (var b in dd.VaultFoes(vaultGroup)?.ToList() ?? new List<EnemyBrain>()) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
            local.RescueRpc(home);
        }
    }
}
