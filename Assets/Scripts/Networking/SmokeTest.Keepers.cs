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

        private IEnumerator KeeperChecks(NetworkPlayer local, DungeonDirector dd)
        {
            var home = local.transform.position;
            var fwd = OpenLane(home, local.transform.forward, 18f);
            var life = local.GetComponent<PlayerLife>();
            var prog = local.GetComponent<PlayerProgress>();

            var wight = dd.ServerDebugSpawn("lanternwight", home + fwd * 11f, false, true) as LanternwightBrain;
            var guest = dd.ServerDebugSpawn("skeleton", home + fwd * 13f, false, true);
            if (wight == null || guest == null) Log("lanternwight light", "no lanternwight", false);
            else
            {
                yield return new WaitForSeconds(0.4f);
                var gh = guest.GetComponent<Health>();
                var wh = wight.GetComponent<Health>();
                var outside = guest.transform.position + Vector3.right * 30f;
                bool guarded = guest.LanternGuarded;
                int openers0 = guest.Openers;
                float a0 = gh.Current.Value;
                gh.ServerDamage(5f, outside, local.NetworkObjectId);
                float cut = a0 - gh.Current.Value;
                float b0 = gh.Current.Value;
                gh.ServerDamage(5f, wight.transform.position, local.NetworkObjectId);
                float full = b0 - gh.Current.Value;
                bool unaware = guest.Openers == openers0;
                bool ratio = full > 0.1f && Mathf.Abs(cut / full - EnemyBrain.LanternTaken) < 0.05f;

                var lampFrom = wight.FlameAt + Vector3.up * 2f;
                HitZones.Along(wh, lampFrom, wight.FlameAt, out _);
                wh.ServerDamage(wh.Max.Value * 0.2f, wight.transform.position, local.NetworkObjectId);
                bool doused = wight.State == LanternwightBrain.LampState.Dropped && wight.Douses == 1;
                yield return new WaitForSeconds(0.5f);
                bool dark = !LanternwightBrain.Shelters(guest.transform.position) && !guest.LanternGuarded;
                float c0 = gh.Current.Value;
                gh.ServerDamage(5f, outside, local.NetworkObjectId);
                float darkOut = c0 - gh.Current.Value;
                float d0 = gh.Current.Value;
                gh.ServerDamage(5f, guest.transform.position + Vector3.up, local.NetworkObjectId);
                float darkIn = d0 - gh.Current.Value;
                bool darkFull = darkIn > 0.1f && Mathf.Abs(darkOut - darkIn) < 0.05f;

                local.RescueRpc(wight.DropAt.Value + Vector3.up * 0.1f);
                yield return new WaitForSeconds(LanternwightBrain.RelightSeconds + 0.8f);
                bool spent = wight.State == LanternwightBrain.LampState.Spent && wight.Relights == 0 && !LanternwightBrain.Shelters(guest.transform.position);
                local.RescueRpc(home);
                Log("lanternwight light", "outsiders take " + (cut / Mathf.Max(0.01f, full)).ToString("F2") + " of a lit hit, guarded " + guarded + ", no opener " + unaware + ", struck lantern douses " + doused + ", dark foes take full " + (dark && darkFull) + ", standing on it keeps it dark " + spent,
                    guarded && unaware && ratio && doused && dark && darkFull && spent);

                var second = dd.ServerDebugSpawn("lanternwight", home + fwd * 14f, false, true) as LanternwightBrain;
                if (second != null)
                {
                    yield return new WaitForSeconds(0.4f);
                    second.ServerDebugDouse();
                    yield return new WaitForSeconds(LanternwightBrain.RelightSeconds + 0.8f);
                    bool relit = second.State != LanternwightBrain.LampState.Dropped && second.Relights == 1 && second.State != LanternwightBrain.LampState.Spent;
                    Log("lanternwight relight", "left alone the wight relights the lantern after " + LanternwightBrain.RelightSeconds + " s: " + relit + " (" + second.State + ")", relit);
                    if (second.IsSpawned) second.NetworkObject.Despawn();
                }
                else Log("lanternwight relight", "no second lanternwight", false);
                if (guest.IsSpawned) guest.NetworkObject.Despawn();
                if (wight.IsSpawned) wight.NetworkObject.Despawn();
            }

            var warden = dd.ServerDebugSpawn("warden", home + fwd * 9f, false, true) as ChainWardenBrain;
            if (warden == null) Log("chain warden reel", "no chain warden", false);
            else
            {
                yield return new WaitForSeconds(0.4f);
                life.Health.ServerSetFraction(1f);
                float startGap = Vector3.Distance(local.transform.position, warden.transform.position);
                float hp0 = life.Health.Current.Value;
                warden.ServerDebugHook(life);
                bool out0 = warden.ChainOut;
                float gap = startGap;
                for (float t = 0f; t < ChainWardenBrain.HookWindup + ChainWardenBrain.ReelSeconds + 1.5f && warden.Slams == 0; t += 0.05f)
                {
                    yield return new WaitForSeconds(0.05f);
                    if (warden.Reeling) gap = Vector3.Distance(local.transform.position, warden.transform.position);
                }
                float lost = hp0 - life.Health.Current.Value;
                float dealt = warden.LastSlam;
                bool slammed = warden.Slams == 1 && dealt > 0f && dealt <= warden.SlamHit + 0.01f && dealt < life.Health.Max.Value * 0.9f;
                bool pulled = gap < startGap - 3f;
                local.RescueRpc(home);
                life.Health.ServerSetFraction(1f);
                yield return new WaitForSeconds(0.3f);

                warden.ServerDebugHook(life);
                yield return new WaitForSeconds(ChainWardenBrain.HookWindup + 0.4f);
                int snaps0 = warden.Snaps;
                var wh = warden.GetComponent<Health>();
                HitZones.Along(wh, warden.LinkAt(2) + Vector3.up, warden.LinkAt(2), out _);
                wh.ServerDamage(1f, local.transform.position, local.NetworkObjectId);
                bool snapped = warden.Snaps == snaps0 + 1 && !warden.ChainOut;
                                yield return new WaitForSeconds(ChainWardenBrain.ReelSeconds + 0.6f);
                bool noSlam = warden.Slams == 1;
                Log("chain warden reel", "hook out " + out0 + ", reeled from " + startGap.ToString("F1") + " m to " + gap.ToString("F1") + " m " + pulled + ", one flat slam of " + dealt.ToString("F0") + " (hp lost " + lost.ToString("F0") + ", slams " + warden.Slams + ", cap " + warden.SlamHit.ToString("F0") + ") " + slammed + ", snapped chain cancels the slam " + (snapped && noSlam),
                    out0 && pulled && slammed && snapped && noSlam);
                if (warden.IsSpawned) warden.NetworkObject.Despawn();
                local.RescueRpc(home);
            }

            var lane = home;
            if (UnityEngine.AI.NavMesh.SamplePosition(home, out var laneStart, 2f, UnityEngine.AI.NavMesh.AllAreas)) lane = laneStart.position;
            float reach = UnityEngine.AI.NavMesh.Raycast(lane, lane + fwd * 18f, out var laneHit, UnityEngine.AI.NavMesh.AllAreas) ? laneHit.distance : 18f;
            float span = Mathf.Clamp(reach - 1f, 8f, 17f) / 17f;
            var coffer = lane + fwd * 12f * span;
            var plateA = lane + fwd * 7f * span;
            var plateB = lane + fwd * 17f * span;
            var slide = (plateB - plateA).normalized;
            var brazier = plateB - slide * SideShrine.VaultShove;
            var vault = dd.ServerDebugVault(coffer, plateA, plateB, brazier, new List<Vector3> { home + fwd * 3f });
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
            Log("pressure vault", "one plate alone leaves it shut " + shut + ", " + trickled + " foes trickled in, the brazier shoves onto the far plate " + pushed + " (navmesh " + onMesh + ")" + ", both plates open the coffer " + open
                + (open ? "" : " (held " + vault.VaultHeld.Value.ToString("F1") + " s, you " + offPlate.ToString("F1") + " m from the plate, brazier " + (cart != null ? Vector3.Distance(Flat3(cart.Slide.Value), Flat3(plateB)).ToString("F1") : "-") + " m from its plate)"),
                shut && trickled >= 1 && pushed && open);
            foreach (var s in SideShrine.All.ToList()) if (s != null && s.IsSpawned && s.Group.Value == vaultGroup) s.NetworkObject.Despawn();
            foreach (var b in dd.VaultFoes(vaultGroup)?.ToList() ?? new List<EnemyBrain>()) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
            local.RescueRpc(home);
        }
    }
}
