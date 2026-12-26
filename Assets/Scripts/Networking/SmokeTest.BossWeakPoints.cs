using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private const float WeakTestDamage = 40f, WeakTestRange = 1.4f;

        // Strikes the weak point of every modelled boss down the same path as a player's blow, in its first and last form.
        // The Lantern Fisher is not here: her skeleton never had one.
        private IEnumerator CheckBossWeakPoints()
        {
            var room = DungeonDirector.Layout.StartRoom;
            var at = room.Center + Vector3.forward * 3f;
            var hp = local.GetComponent<Health>();
            var seen = new List<string>();
            var faults = new List<string>();
            foreach (int depth in new[] { 0, 1, 4, 5, 6, 8 })
            {
                var target = DungeonDirector.Instance.ServerDebugSpawnBoss(depth, at, room.Size);
                foreach (byte form in new byte[] { 0, 1 })
                {
                    target.Form.Value = form;
                    // Longer than the weak point's cooldown, so both forms are struck for the full bonus.
                    for (float t = 0f; t < HitZones.WeakCooldown + 0.2f || (t < 5f && (target.InEntrance || target.Immune)); t += 0.1f)
                    {
                        hp.ServerSetFraction(1f);
                        yield return new WaitForSeconds(0.1f);
                    }
                    string who = target.DisplayName + (form == 0 ? " first" : " last");
                    var point = target.GetComponentInChildren<WeakPoint>();
                    if (point == null)
                    {
                        faults.Add(who + " has no weak point");
                        continue;
                    }
                    target.WeakOpen.Value = true;
                    var spot = point.transform.position;
                    var outward = Vector3.ProjectOnPlane(spot - point.transform.parent.position, Vector3.up).normalized;
                    var eye = new Vector3(spot.x, target.transform.position.y + 1.6f, spot.z) + outward * WeakTestRange;
                    var zone = HitZones.Along(target.Health, eye, eye + (spot - eye) * 1.2f, out _);
                    float before = target.Health.Current.Value;
                    target.Health.ServerDamage(WeakTestDamage, eye, local.NetworkObjectId);
                    float plain = before - target.Health.Current.Value;
                    float stagger = target.Stagger.Value;
                    before = target.Health.Current.Value;
                    target.Health.ServerDamage(WeakTestDamage * HitZones.Multiplier(target.Health, zone, false), eye, local.NetworkObjectId);
                    float weak = before - target.Health.Current.Value;
                    bool staggered = target.Stagger.Value > stagger || target.Broken.Value;
                    seen.Add(who + " " + zone + " " + plain.ToString("F0") + "->" + weak.ToString("F0"));
                    if (zone != HitZone.Weak || plain <= 0f || weak < plain * 1.2f || !staggered) faults.Add(who + ": zone " + zone + ", plain " + plain.ToString("F0") + ", weak " + weak.ToString("F0") + ", staggered " + staggered);
                }
                // The Twice-Crowned brings his shadow with him.
                foreach (var b in FindObjectsByType<BossBrain>(FindObjectsSortMode.None))
                    if (b.IsSpawned && (b == target || b.GetType() == target.GetType() && b != boss)) b.NetworkObject.Despawn();
                yield return null;
            }
            Log("boss weak points", string.Join(", ", seen) + (faults.Count == 0 ? "" : "; FAULTS " + string.Join("; ", faults)), faults.Count == 0);
        }
    }
}
