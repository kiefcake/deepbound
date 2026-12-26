using System.Collections;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Progression;
using Deepbound.Player;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private void CheckBossOneHitCap()
        {
            var shares = BalanceReport.HitShares(DungeonDirector.Instance.AllEnemyPrefabs());
            Log("boss one-hit cap", string.Join(", ", shares.Select(h => h.Name + " F" + (h.Depth + 1) + " " + (h.Share * 100f).ToString("F0") + "%")),
                shares.Count > 0 && shares.All(h => h.Share <= BalanceReport.MaxBossHitShare));
        }

        private void CheckBoss()
        {
            boss = BossBrain.Active;
            Log("boss", boss != null ? boss.Health.Current.Value + " hp" : "missing", boss != null);
        }

        private void CheckBossIntro()
        {
            if (boss != null)
                Log("boss intro", boss.DisplayName + ", " + boss.Epithet, !string.IsNullOrEmpty(boss.Epithet) && !string.IsNullOrEmpty(boss.Hint) && boss.Epithet != "Guardian of the deep");
        }

        private IEnumerator CheckBossPhaseGate()
        {
            var gateBoss = BossBrain.Active;
            if (gateBoss != null && gateBoss is GravewardenBrain)
            {
                var bh = gateBoss.Health;
                float g0 = gateBoss.Gates[0];
                gateBoss.Dormant = false;
                bh.ServerSetFraction(g0 + 0.06f);
                yield return null;
                bh.ServerDamage(bh.Max.Value * 0.3f, gateBoss.transform.position + gateBoss.transform.forward * -3f);
                float atGate = bh.Fraction;
                for (float t = 0f; t < 1f && !gateBoss.Immune; t += 0.05f) yield return new WaitForSeconds(0.05f);
                bool immune = gateBoss.Immune;
                float before = bh.Current.Value;
                bh.ServerDamage(200f, gateBoss.transform.position + gateBoss.transform.forward * -3f);
                bool held = Mathf.Approximately(before, bh.Current.Value);
                Log("boss phase gate", "hp stopped at " + (atGate * 100f).ToString("F1") + "%, stance " + gateBoss.CurrentStance + " (" + gateBoss.PhaseName.Value + "), immune hit held " + held,
                    Mathf.Abs(atGate - g0) < 0.01f && immune && held);
                gateBoss.ServerDebugResetPhases();
                bh.ServerSetFraction(1f);
                gateBoss.Dormant = true;
            }
        }

        private IEnumerator CheckMotherMarrowThreads()
        {
            var srL = DungeonDirector.Layout.StartRoom;
            lc = srL.Center + Vector3.forward * 3f;
            lsize = srL.Size;
            hpL = local.GetComponent<Health>();
            lwhy = "";
            lok = true;

            var mm = dd.ServerDebugSpawnBoss(0, lc, lsize) as MotherMarrowBrain;
            if (mm != null)
            {
                for (float t = 0f; t < 3f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                mm.Health.ServerDamage(mm.Health.Max.Value * 0.35f, mm.transform.position + Vector3.forward, local.NetworkObjectId);
                for (float t = 0f; t < 2.5f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                bool cocoon = mm.CurrentStance == BossBrain.Stance.Invulnerable, bar = BossBrain.Active == mm, threads = mm.ThreadsLive == 2;
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (!(e is BossBrain) && !e.IsDead && Vector3.Distance(e.transform.position, lc) < 14f) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
                for (float t = 0f; t < 3f && mm.CurrentStance != BossBrain.Stance.Normal; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                bool unwound = mm.CurrentStance == BossBrain.Stance.Normal, cut = mm.ThreadsLive == 0;
                for (float t = 0f; t < 1.5f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                int mc0 = mm.ComboStrings;
                for (float t = 0f; t < 8f && mm.ComboStrings == mc0; t += 0.25f) { mm.ServerDebugCombo(0); hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                bool needled = mm.ComboStrings > mc0, fanned = mm.ServerDebugFan() && mm.NeedleFans > 0;
                Log("mother marrow threads", "cocoon " + cocoon + ", threads " + threads + ", unwound " + unwound + ", cut " + cut + ", combo " + needled + ", fan " + fanned, cocoon && threads && unwound && cut && needled && fanned);
                mm.Health.ServerDamage(BossBrain.KillDamage, mm.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(1f);
                if (mm.IsSpawned) mm.NetworkObject.Despawn();
                bool barBack = BossBrain.Active != mm && BossBrain.Active == boss;
                lwhy += "marrow cocoon " + cocoon + " bar " + bar + " back " + barBack;
                lok &= cocoon && bar && barBack;
            }
            else { lok = false; lwhy += "no marrow"; }
        }

        private IEnumerator CheckLanternFisherFlushed()
        {
            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (!(e is BossBrain) && e.IsSpawned && Vector3.Distance(e.transform.position, lc) < 14f) e.NetworkObject.Despawn();

            var lf = dd.ServerDebugSpawnBoss(2, lc, lsize) as LanternFisherBrain;
            if (lf != null)
            {
                for (float t = 0f; t < 3f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                bool sunk = lf.Submerged.Value;
                float fhp0 = lf.Health.Current.Value;
                lf.Health.ServerDamage(300f, lf.LurePos.Value, local.NetworkObjectId);
                bool immune = lf.Health.Current.Value >= fhp0 - 0.5f;
                for (int k = 0; k < 2 && lf.Submerged.Value; k++) { yield return new WaitForSeconds(0.2f); lf.Health.ServerDamage(50f, lf.LurePos.Value, local.NetworkObjectId); }
                int strikes = lf.LureStrikes;
                for (float t = 0f; t < 1.5f && lf.Submerged.Value; t += 0.1f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("lantern fisher flushed", "strikes " + strikes + ", submerged " + lf.Submerged.Value + ", flushed " + lf.LuresFlushed + ", breaches " + lf.BreachLunges,
                    strikes >= 3 && !lf.Submerged.Value && lf.LuresFlushed >= 1 && lf.BreachLunges >= 1);
                for (float t = 0f; t < 10f && lf.LoopsDone == 0; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                lwhy += ", fisher sunk " + sunk + " immune " + immune + " surfaced " + (lf.LoopsDone > 0);
                lok &= sunk && immune && lf.LoopsDone > 0;
                lf.ServerStun(3f);
                lf.Health.ServerSetFraction(0.24f);
                for (float t = 0f; t < 15f && !(lf.Form.Value == 1 && lf.Submerged.Value && lf.LuresLive == 2); t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                Log("lantern fisher lights out", "form " + lf.Form.Value + ", submerged " + lf.Submerged.Value + ", lures " + lf.LuresLive, lf.Form.Value == 1 && lf.Submerged.Value && lf.LuresLive == 2);
                lf.Health.ServerDamage(BossBrain.KillDamage, lf.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.6f);
            }
            else { lok = false; lwhy += ", no fisher"; }
        }

        private IEnumerator CheckTwiceCrownedAsOne()
        {
            var tc = dd.ServerDebugSpawnBoss(4, lc, lsize) as TwiceCrownedBrain;
            if (tc != null)
            {
                for (float t = 0f; t < 3f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                TwiceCrownedBrain shadow = null;
                for (float t3 = 0f; t3 < 4f && shadow == null; t3 += 0.25f)
                {
                    foreach (var t2 in FindObjectsByType<TwiceCrownedBrain>(FindObjectsSortMode.None)) if (t2.Role.Value == 1 && t2.IsSpawned) shadow = t2;
                    if (shadow == null) yield return new WaitForSeconds(0.25f);
                }
                string tlist = "";
                foreach (var t4 in FindObjectsByType<TwiceCrownedBrain>(FindObjectsSortMode.None)) tlist += " [" + t4.Role.Value + (t4.IsSpawned ? "" : " unspawned") + (t4.IsDead ? " dead" : "") + "]";
                lwhy += ", twins seen" + tlist + " echoes " + tc.EchoCount;
                bool hadShadow = shadow != null;
                float thp0 = tc.Health.Current.Value;
                bool bareShadow = false;
                if (shadow != null && !shadow.Crowned.Value)
                {
                    shadow.Health.ServerDamage(250f, shadow.transform.position + Vector3.forward, local.NetworkObjectId);
                    bareShadow = tc.Health.Current.Value >= thp0 - 0.5f;
                }

                dd.ServerDebugPylon(tc.transform.position + Vector3.right * 4f);
                yield return new WaitForSeconds(0.3f);
                tc.Health.ServerDamage(tc.Health.Max.Value * 0.1f, tc.transform.position + tc.transform.forward, local.NetworkObjectId);
                float tcHurt = tc.Health.Current.Value;
                bool fed = false, shadowFed = false;
                float shadowHp = shadow != null ? shadow.Health.Current.Value : 0f;
                for (float t = 0f; t < 2f; t += 0.25f) { hpL.ServerSetFraction(1f); foreach (var py in Breakable.Pylons) fed |= py != null && py.Feeding.Value; yield return new WaitForSeconds(0.25f); }
                shadowFed = shadow != null && shadow.Health.Current.Value > shadowHp + 0.5f;
                foreach (var py in Breakable.Pylons.ToArray()) if (py != null && py.IsSpawned) py.NetworkObject.Despawn();
                lwhy += ", pylon fed twins " + fed + " hp " + tcHurt.ToString("F0") + "->" + tc.Health.Current.Value.ToString("F0") + " shadow " + shadowFed;
                lok &= fed && tc.Health.Current.Value > tcHurt && !shadowFed;
                for (float t = 0f; t < 9f && tc.Passes == 0; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                int rings0 = tc.RingsFired, cues0 = tc.CrownCues, passes0 = tc.Passes;
                tc.ServerDebugPass();
                yield return new WaitForSeconds(0.3f);
                bool cued = tc.CrownCues > cues0 && tc.Passes == passes0;
                for (float t = 0f; t < 2f && tc.RingsFired == rings0; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                bool ringed = tc.RingsFired > rings0 && Mathf.Approximately(tc.LastGapWidth, TwiceCrownedBrain.CoronationGap);
                lwhy += ", crown cued " + cued + " ring " + ringed;
                lok &= cued && ringed;
                tc.Health.ServerDamage(BossBrain.KillDamage, tc.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(1f);
                bool shadowGone = shadow == null || !shadow.IsSpawned;
                lwhy += ", twins shadow " + hadShadow + " bare-immune " + bareShadow + " passes " + tc.Passes + " shadow gone " + shadowGone;
                lok &= hadShadow && bareShadow && tc.Passes > 0 && shadowGone;
            }
            else { lok = false; lwhy += ", no twins"; }

            var one = dd.ServerDebugSpawnBoss(4, lc, lsize) as TwiceCrownedBrain;
            if (one != null)
            {
                for (float t = 0f; t < 3f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                one.Health.ServerSetFraction(0.65f);
                for (float t = 0f; t < 2f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                one.Health.ServerSetFraction(0.32f);
                for (float t = 0f; t < 8f && one.Form.Value != 1; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                for (float t = 0f; t < 3f && one.Immune; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                bool shadowLeft = false;
                foreach (var t2 in FindObjectsByType<TwiceCrownedBrain>(FindObjectsSortMode.None)) shadowLeft |= t2 != one && t2.Role.Value == 1 && t2.IsSpawned;
                float ohp = one.Health.Current.Value;
                one.Health.ServerDamage(one.Health.Max.Value * 0.03f, one.transform.position + one.transform.forward, local.NetworkObjectId);
                bool bleeds = one.Health.Current.Value < ohp - 0.5f;
                Log("twice-crowned as one", "form " + one.Form.Value + ", shadow left " + shadowLeft + ", echoes " + one.EchoCount + ", crowned " + one.Crowned.Value + ", bleeds " + bleeds,
                    !shadowLeft && one.EchoCount == 0 && one.Form.Value == 1 && one.Crowned.Value && bleeds);
                one.Health.ServerDamage(BossBrain.KillDamage, one.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(1f);
            }
            else Log("twice-crowned as one", "no twins", false);
        }

        private IEnumerator CheckMirrorNunShattered()
        {
            ArenaBossBrain.EchoHits.Clear();
            var mn = dd.ServerDebugSpawnBoss(6, lc, lsize) as MirrorNunBrain;
            if (mn != null)
            {
                for (float t = 0f; t < 3f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                var glass = new System.Collections.Generic.List<MirrorNunBrain>();
                foreach (var m2 in FindObjectsByType<MirrorNunBrain>(FindObjectsSortMode.None)) if (m2.Role.Value == 2 && m2.IsSpawned) glass.Add(m2);
                int copies = glass.Count, bt0 = mn.BacklashTells;
                if (glass.Count > 0) glass[0].Health.ServerDamage(50f, glass[0].transform.position + Vector3.forward, local.NetworkObjectId);
                bool tellFirst = mn.BacklashTells == bt0 + 1;
                yield return new WaitForSeconds(0.5f);
                lwhy += ", nun copies " + copies + " shattered " + mn.Shattered + " tell first " + tellFirst + " by [" + string.Join("; ", ArenaBossBrain.EchoHits) + "]";
                lok &= copies >= 3 && mn.Shattered == 1 && tellFirst;
                bool prayed = mn.ServerDebugPenance();
                for (float t = 0f; t < 2f && !(mn.CurrentStage == MirrorNunBrain.Stage.Penance && mn.StageSettled); t += 0.1f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                int nw0 = mn.WallsFired;
                float nh0 = mn.Health.Current.Value;
                mn.Health.ServerDamage(40f, mn.transform.position + mn.transform.forward * 2f, local.NetworkObjectId);
                bool open = mn.Health.Current.Value < nh0 && !mn.Immune;
                for (float t = 0f; t < 4f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                int paneWalls = mn.WallsFired - nw0;
                mn.Health.ServerSetFraction(0.24f);
                for (float t = 0f; t < 10f && !(mn.Form.Value == MirrorNunBrain.ShatteredForm && mn.CurrentStage == MirrorNunBrain.Stage.Penance && mn.StageSettled); t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                bool broken = mn.Form.Value == MirrorNunBrain.ShatteredForm && mn.CurrentStage == MirrorNunBrain.Stage.Penance && mn.EchoCount == 0 && mn.ShardOrbits >= 1;
                Log("mirror nun shattered", "backlash told first " + tellFirst + ", penance " + prayed + " open " + open + ", walls " + paneWalls + ", form " + mn.Form.Value + " stage " + mn.CurrentStage + " echoes " + mn.EchoCount + " shard orbits " + mn.ShardOrbits,
                    tellFirst && prayed && open && paneWalls >= 2 && broken);
                mn.Health.ServerDamage(BossBrain.KillDamage, mn.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(1f);
            }
            else { lok = false; lwhy += ", no nun"; }
        }

        private void CheckOpeners()
        {
            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if ((!(e is BossBrain) || e is ArenaBossBrain) && e.IsSpawned && Vector3.Distance(e.transform.position, lc) < 16f) e.NetworkObject.Despawn();
            hpL.ServerSetFraction(1f);
            Log("act openers", lwhy, lok);
        }

        private IEnumerator CheckAbyssalEye()
        {
            var srE = DungeonDirector.Layout.StartRoom;
            var axisE = srE.Size.x >= srE.Size.y ? Vector3.right : Vector3.forward;
            var standE = srE.Center - axisE * 3f;
            if (UnityEngine.AI.NavMesh.SamplePosition(standE, out var seH, 2f, UnityEngine.AI.NavMesh.AllAreas)) standE = seH.position;
            local.GetComponent<FirstPersonMotor>().Teleport(standE + Vector3.up * 0.1f, Quaternion.LookRotation(axisE));
            yield return new WaitForSeconds(0.3f);

            var eyeAt = local.transform.position + local.transform.forward * 7f;
            for (int ed = 0; ed < 8; ed++)
            {
                var cand = local.transform.position + Quaternion.Euler(0f, ed * 45f, 0f) * local.transform.forward * 7f;
                if (!UnityEngine.AI.NavMesh.SamplePosition(cand, out var eh, 1f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                bool blocked = false;

                var eyeFrom = eh.position + Vector3.up * 1.75f;
                var toBody = local.GetComponent<Health>().Center - eyeFrom;
                foreach (var hit in Physics.RaycastAll(eyeFrom, toBody, toBody.magnitude + 1f, ~0, QueryTriggerInteraction.Ignore))
                    if (hit.collider.GetComponentInParent<Health>() == null) { blocked = true; break; }
                if (!blocked) { eyeAt = eh.position; break; }
            }
            var eyeB = dd.ServerDebugSpawn("eye", eyeAt, false) as AbyssEyeBrain;
            if (eyeB != null)
            {
                yield return new WaitForSeconds(0.3f);
                var hp9 = local.GetComponent<Health>();
                hp9.ServerSetFraction(1f);

                eyeB.ServerDebugPlace(eyeAt);
                eyeB.ServerLockOn(hp9);

                var standAt = local.transform.position;
                var standRot = local.transform.rotation;
                var standMotor = local.GetComponent<FirstPersonMotor>();
                for (float t = 0f; t < 2.5f && eyeB.BeamsFired == 0; t += 0.1f)
                {
                    hp9.ServerSetFraction(1f);
                    eyeB.ServerDebugPlace(eyeAt);
                    if (Vector3.Distance(local.transform.position, standAt) > 0.3f) standMotor.Teleport(standAt, standRot);
                    yield return new WaitForSeconds(0.1f);
                }
                float onLine = eyeB.LastBeamDealt;
                string eyeWhy = "shield " + hp9.Shield.Value.ToString("F0") + ", dist " + Vector3.Distance(eyeB.transform.position, local.transform.position).ToString("F1") + ", dy " + (eyeB.transform.position.y - local.transform.position.y).ToString("F1") + ", targetable " + local.GetComponent<PlayerLife>().Targetable + ", beam " + eyeB.LastBeamLength.ToString("F1") + " m stopped by " + AbyssEyeBrain.LastBlocker;
                Log("abyssal eye", "beams " + eyeB.BeamsFired + ", dealt on the line " + onLine.ToString("F0") + " (" + eyeWhy + ")", eyeB.BeamsFired >= 1 && onLine > 0f);
                if (eyeB.IsSpawned) eyeB.NetworkObject.Despawn();
            }
            else Log("abyssal eye", "no prefab", false);
        }

        private IEnumerator CheckBossAsleepUntilThePartyIsIn()
        {
            bool wasDormant = boss.Dormant;
            float hpBefore = boss.Health.Current.Value;
            boss.Health.ServerDamage(60f, boss.transform.position + boss.transform.forward * 6f);
            yield return new WaitForSeconds(0.3f);
            Log("boss asleep until the party is in", "dormant " + wasDormant + ", hp " + hpBefore.ToString("F0") + " -> " + boss.Health.Current.Value.ToString("F0") + ", sealed " + DungeonDirector.Instance.BossSealed,
                !wasDormant || (Mathf.Approximately(hpBefore, boss.Health.Current.Value) && boss.Dormant && !DungeonDirector.Instance.BossSealed));
        }

        private IEnumerator CheckBossEntrance()
        {
            int played = BossBrain.EntrancesPlayed;
            boss.ServerEntrance();
            yield return new WaitForSeconds(0.2f);
            Log("boss entrance", "held " + boss.InEntrance + ", played " + (BossBrain.EntrancesPlayed - played), boss.InEntrance && BossBrain.EntrancesPlayed > played);
            yield return new WaitForSeconds(BossBrain.BossEntranceSeconds);
        }

        private IEnumerator CheckArenaDevicesPlaced()
        {
            var ar = layout.BossRoom;
            var arMid = UnityEngine.AI.NavMesh.SamplePosition(ar.Center, out var arh, 4f, UnityEngine.AI.NavMesh.AllAreas) ? arh.position : ar.Center;
            int placed = 0;
            string outside = "";
            foreach (var q in new[] { BossQuirk.Pylons, BossQuirk.Ballistas, BossQuirk.Sanctum, BossQuirk.Chandelier })
            {
                var pylonsBefore = new System.Collections.Generic.HashSet<Breakable>(Breakable.Pylons);
                var enginesBefore = new System.Collections.Generic.HashSet<ArenaEngine>(FindObjectsByType<ArenaEngine>(FindObjectsSortMode.None));
                DungeonDirector.Instance.ServerDebugArenaQuirk(q);
                yield return null;
                var fresh = new System.Collections.Generic.List<NetworkBehaviour>();
                fresh.AddRange(Breakable.Pylons.Where(pz => pz != null && !pylonsBefore.Contains(pz)));
                fresh.AddRange(FindObjectsByType<ArenaEngine>(FindObjectsSortMode.None).Where(en => !enginesBefore.Contains(en)));
                foreach (var dev in fresh)
                {
                    placed++;
                    var dp = dev.transform.position;
                    bool inside = ar.Contains(dp, -0.5f);
                    bool reach = UnityEngine.AI.NavMesh.SamplePosition(dp, out var dh, 2.5f, UnityEngine.AI.NavMesh.AllAreas) && DropSpots.Reachable(arMid, dh.position);
                    if (!inside || !reach) outside += " " + q + " at " + (dp - ar.Center).ToString("F1") + (inside ? " (no way to it)" : " (outside)");
                    if (dev.IsSpawned) dev.NetworkObject.Despawn();
                }
            }
            Log("arena devices placed", placed + " devices in a " + ar.Size.x.ToString("F0") + "x" + ar.Size.y.ToString("F0") + " arena" + (outside.Length == 0 ? ", all inside and reachable" : ";" + outside), placed >= 8 && outside.Length == 0);
        }

        private IEnumerator CheckArenaShifts()
        {
            var ar = layout.BossRoom;
            var sd = DungeonDirector.Instance;
            var lh = local.GetComponent<Health>();
            var motor = local.GetComponent<FirstPersonMotor>();
            var standAt = ar.Center + new Vector3(ar.Size.x * 0.22f, 0f, ar.Size.y * 0.22f);
            if (UnityEngine.AI.NavMesh.SamplePosition(standAt, out var sh, 3f, UnityEngine.AI.NavMesh.AllAreas)) standAt = sh.position;
            motor.Teleport(standAt + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.3f);
            string casts = "";
            bool allCast = true;
            foreach (var k in new[] { ArenaShift.Graves, ArenaShift.Surge, ArenaShift.Collapse, ArenaShift.Fissures, ArenaShift.Searchlights })
            {
                bool ok = sd.CastArenaShift(k, 2);
                allCast &= ok;
                casts += " " + k + (ok ? "" : "(none)");
            }
            int zones = sd.ActiveShiftZones;
            sd.ServerDebugEndShifts();

            local.GetComponent<PlayerDebuffs>().ServerResetGrace();
            lh.ServerSetFraction(1f);
            int hits0 = sd.ArenaShiftHits;
            sd.CastArenaShift(ArenaShift.Graves, 0);
            yield return new WaitForSeconds(DungeonDirector.GraveWarn + 0.4f);
            int graveHits = sd.ArenaShiftHits - hits0;
            sd.ServerDebugEndShifts();

            lh.ServerSetFraction(1f);
            bool voidCast = sd.CastArenaShift(ArenaShift.Voidfall, 2);
            yield return new WaitForSeconds(DungeonDirector.VoidWarnSeconds(layout.Depth) + 0.3f);
            var grid = DungeonDirector.GridOf(ar);
            int cell = -1;
            for (int ci = 0; ci < grid.Count && cell < 0; ci++) if ((sd.ArenaVoid.Value & (1UL << ci)) != 0) cell = ci;
            bool rescued = false;
            if (cell >= 0)
            {
                int hits1 = sd.ArenaShiftHits;
                motor.Teleport(grid.Centre(cell) + Vector3.up * 0.1f, local.transform.rotation);
                // The void may have opened under the player already, and a second fall only counts after the cooldown.
                for (float t = 0f; t < DungeonDirector.VoidFallCooldown + 0.5f && !rescued; t += 0.1f)
                {
                    yield return new WaitForSeconds(0.1f);
                    rescued = grid.IndexAt(local.transform.position) != cell && sd.ArenaShiftHits > hits1;
                }
            }
            sd.ServerDebugEndShifts();
            yield return null;
            bool cleared = sd.ArenaVoid.Value == 0 && sd.ArenaCrack.Value == 0 && sd.ActiveShiftZones == 0;

            var masAt = standAt + Vector3.right * 4f;
            if (UnityEngine.AI.NavMesh.SamplePosition(masAt, out var mh, 3f, UnityEngine.AI.NavMesh.AllAreas)) masAt = mh.position;
            var mas = sd.ServerDebugMasonry(masAt);
            yield return new WaitForSeconds(0.3f);
            bool masonryOk = mas != null && mas.IsSpawned && mas.GetComponent<BoxCollider>() != null;
            if (mas != null && mas.IsSpawned) mas.NetworkObject.Despawn();
            lh.ServerSetFraction(1f);
            Log("arena shifts", "cast" + casts + ", zones " + zones + ", grave hits " + graveHits + ", void cast " + voidCast + " cell " + cell + " rescued " + rescued + ", cleared " + cleared + ", masonry " + masonryOk,
                allCast && zones >= 5 && graveHits > 0 && voidCast && rescued && cleared && masonryOk);
        }

        private void CheckArena()
        {
            var bq = layout.BossRoom;
            Log("arena", "shape " + bq.Arena + ", quirk " + bq.Quirk, true);
        }

        private IEnumerator CheckArenaMachinery()
        {
            wasAsleep = boss.Dormant;
            boss.Dormant = false;
            boss.ServerDebugResetPhases();
            var sp3 = local.GetComponent<PlayerProgress>();

            // Full health keeps both hits clear of the first phase gate, which would cap them.
            float wasShare = boss.Health.Fraction;
            boss.Health.ServerSetFraction(1f);
            float b0 = boss.Health.Current.Value, bTry = b0;
            bal = null;
            for (int dirI = 0; dirI < 8 && bTry >= b0; dirI++)
            {
                if (bal != null && bal.IsSpawned) bal.NetworkObject.Despawn();
                var cand = boss.transform.position + Quaternion.Euler(0f, dirI * 45f, 0f) * boss.transform.forward * 6f;
                bal = DungeonDirector.Instance.ServerDebugEngine(ArenaEngine.Kind.Ballista, cand, Vector3.zero);
                yield return new WaitForSeconds(0.2f);
                if (bal != null) bal.ServerDebugUse(sp3);
                yield return new WaitForSeconds(0.5f);
                bTry = boss.Health.Current.Value;
            }
            float b1 = boss.Health.Current.Value;
            winch = DungeonDirector.Instance.ServerDebugEngine(ArenaEngine.Kind.Winch, boss.transform.position + boss.transform.right * 6f, boss.transform.position);
            yield return new WaitForSeconds(0.3f);
            if (winch != null) winch.ServerDebugUse(sp3);
            yield return new WaitForSeconds(1.3f);
            float b2 = boss.Health.Current.Value;
            boss.Health.ServerSetFraction(wasShare);
            Log("arena machinery", "ballista " + b0.ToString("F0") + " -> " + b1.ToString("F0") + ", chandelier -> " + b2.ToString("F0") + ", stunned " + boss.IsStunned, bal != null && winch != null && b1 < b0 && b2 < b1);
        }

        private IEnumerator CheckBossDash()
        {
            yield return new WaitForSeconds(1.5f);
            bossFm = local.GetComponent<FirstPersonMotor>();

            if (bal != null && bal.IsSpawned) bal.NetworkObject.Despawn();
            if (winch != null && winch.IsSpawned) winch.NetworkObject.Despawn();
            float gap0 = 0f, gap1 = 0f, bossMoved = 0f;
            int dashes0 = boss.BossDashCount;
            bool began = false;
            for (int attempt = 0; attempt < 3 && bossMoved <= 4f; attempt++)
            {
                var dashFrom = boss.transform.position;
                var away = Flat3(local.transform.position - dashFrom);
                if (away.sqrMagnitude < 1f) away = boss.transform.forward;
                away = Quaternion.Euler(0f, attempt * 120f, 0f) * away;
                var standAt = dashFrom + away.normalized * 13f;
                if (UnityEngine.AI.NavMesh.SamplePosition(standAt, out var sHit, 3f, UnityEngine.AI.NavMesh.AllAreas)) standAt = sHit.position;
                bossFm.Teleport(standAt + Vector3.up * 0.1f, Quaternion.LookRotation(-away));
                local.GetComponent<Health>().ServerSetFraction(1f);

                for (float w = 0f; w < 8f && boss.IsStunned; w += 0.2f) yield return new WaitForSeconds(0.2f);
                for (float w = 0f; w < 10f && boss.Dashing; w += 0.2f) yield return new WaitForSeconds(0.2f);
                yield return new WaitForSeconds(0.2f);
                gap0 = Vector3.Distance(Flat3(boss.transform.position), Flat3(local.transform.position));
                var bossAt0 = boss.transform.position;
                began = boss.ServerBossDash() || began;
                yield return new WaitForSeconds(EnemyBrain.BossDashTell + 1.2f);
                gap1 = Vector3.Distance(Flat3(boss.transform.position), Flat3(local.transform.position));
                bossMoved = Vector3.Distance(Flat3(boss.transform.position), Flat3(bossAt0));
            }
            Log("boss dash", boss.GetType().Name + " began " + began + ", it moved " + bossMoved.ToString("F1") + " m (gap " + gap0.ToString("F1") + " -> " + gap1.ToString("F1") + "), dashes " + (boss.BossDashCount - dashes0),
                boss.BossDashCount > dashes0 && bossMoved > 4f);
        }

        private IEnumerator CheckBossRepulse()
        {
            local.GetComponent<Health>().ServerSetFraction(1f);

            for (float w = 0f; w < 3f && boss.Dashing; w += 0.1f) yield return new WaitForSeconds(0.1f);
            var hugAt = boss.transform.position + Flat3(local.transform.position - boss.transform.position).normalized * 2.4f;
            bossFm.Teleport(hugAt + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(boss.transform.position - hugAt)));
            yield return new WaitForSeconds(0.15f);
            hugHp = local.GetComponent<Health>();
            local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
            local.GetComponent<PlayerDebuffs>().ServerResetGrace();
            hugHp.Shield.Value = 0f;
            float hp0 = hugHp.Current.Value;
            int rep0 = boss.Repulses;
            for (float w = 0f; w < 5f && (boss.IsStunned || boss.Immune); w += 0.2f) yield return new WaitForSeconds(0.2f);
            crushIn = 0f;
            crushOut = 0f;
            System.Func<float, Vector3, float> crushFirst = (d, f) => { if (Health.InCrushing) crushIn = d; return d; };
            System.Func<float, Vector3, float> crushLast = (d, f) => { if (Health.InCrushing) crushOut = d; return d; };
            crushCuts = new System.Collections.Generic.List<string>();
            var unwrapped = new System.Collections.Generic.List<System.Func<float, Vector3, float>>(hugHp.IncomingModifiers);
            for (int mi = 0; mi < hugHp.IncomingModifiers.Count; mi++)
            {
                var inner = hugHp.IncomingModifiers[mi];
                hugHp.IncomingModifiers[mi] = (d, f) =>
                {
                    float r = inner(d, f);
                    if (Health.InCrushing && r < d - 0.01f) crushCuts.Add(inner.Method.DeclaringType?.Name + "." + inner.Method.Name + " " + d.ToString("F0") + "->" + r.ToString("F0"));
                    return r;
                };
            }
            hugHp.IncomingModifiers.Insert(0, crushFirst);
            hugHp.IncomingModifiers.Add(crushLast);
            crushLost = 0f;
            System.Action<float, ulong> onCrushLost = (lost, from) => { if (Health.InCrushing) crushLost += lost; };
            hugHp.DamagedServer += onCrushLost;
            boss.ServerRepulse();
            for (float w = 0f; w < BossBrain.RepulseTell + 2.5f && boss.Repulses == rep0; w += 0.1f) yield return new WaitForSeconds(0.1f);
            hugHp.IncomingModifiers.Clear();
            hugHp.IncomingModifiers.AddRange(unwrapped);
            hugHp.DamagedServer -= onCrushLost;
            Log("boss repulse", "repulses " + (boss.Repulses - rep0) + ", hp " + hp0.ToString("F0") + " -> " + hugHp.Current.Value.ToString("F0") + ", zeroed by " + hugHp.LastZeroedBy, boss.Repulses > rep0 && hugHp.Current.Value < hp0);
        }

        private IEnumerator CheckBossChainAndCrush()
        {
            float crushTook = crushLost;
            hugHp.ServerSetFraction(1f);
            local.GetComponent<PlayerDebuffs>().ServerResetGrace();
            var chainRoom = DungeonDirector.Layout.BossRoom;
            bool openPath = ChainSpot(chainRoom, out var farAt), centred = false;
            if (!openPath && UnityEngine.AI.NavMesh.SamplePosition(chainRoom.Center, out var middle, 3f, UnityEngine.AI.NavMesh.AllAreas))
            {
                boss.ServerDebugPlace(middle.position);
                centred = true;
                yield return new WaitForSeconds(0.2f);
                openPath = ChainSpot(chainRoom, out farAt);
            }
            if (!openPath)
            {
                Log("boss chain and crush", "no open spot with a clear NavMesh line to the boss in the arena" + (centred ? ", even with the boss moved to the centre" : ", and the arena centre has no NavMesh") + "; boss at " + boss.transform.position.ToString("F1"), false);
                hugHp.ServerSetFraction(1f);
                yield break;
            }
            bossFm.Teleport(farAt + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(boss.transform.position - farAt)));
            yield return new WaitForSeconds(0.2f);
            int chains0 = boss.ChainsThrown;
            float chainHp0 = hugHp.Current.Value;
            float farBefore = Vector3.Distance(Flat3(local.transform.position), Flat3(boss.transform.position));
            var chainMeAt = local.transform.position;
            var chainBossAt = boss.transform.position;
            for (float bw = 0f; bw < 4f && (boss.IsStunned || boss.Immune || boss.Dormant || boss.InEntrance); bw += 0.1f) yield return new WaitForSeconds(0.1f);
            string bossState = "boss stunned " + boss.IsStunned + " immune " + boss.Immune + " dormant " + boss.Dormant + " entrance " + boss.InEntrance + " stance " + boss.CurrentStance;
            int unsinks0 = Player.FirstPersonMotor.Unsinks;
            string chainBlocker = LaneBlocker(local, boss.transform.position);
            var chainMeter = new PullMeter(bossFm);
            boss.ServerReach(local.GetComponent<PlayerLife>());
            float lowest = local.transform.position.y, biggestStep = 0f;
            string sinkTrace = "";
            var lastAt = local.transform.position;
            for (float w = 0f; w < BossBrain.ReachTell + 2.8f; w += 0.05f)
            {
                yield return new WaitForSeconds(0.05f);
                lowest = Mathf.Min(lowest, local.transform.position.y);
                if (local.transform.position.y < -0.4f && sinkTrace.Length == 0)
                {
                    var sp = local.transform.position;
                    var under = Physics.RaycastAll(sp + Vector3.up * 3f, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore).OrderBy(uh => uh.distance).Select(uh => uh.collider.name + "@" + uh.point.y.ToString("F2"));
                    var sinkRoom = DungeonDirector.Layout.RoomAt(sp);
                    sinkTrace = " SANK at " + sp.ToString("F1") + " t " + w.ToString("F2") + " from " + lastAt.ToString("F1") + ", room " + (sinkRoom != null ? sinkRoom.Kind + "/" + sinkRoom.Feature + "/" + sinkRoom.Arena : "none")
                        + ", boss at " + boss.transform.position.ToString("F1") + ", under: " + string.Join(" ", under) + ", grounded " + bossFm.GetComponent<CharacterController>().isGrounded;
                }
                chainMeter.Sample();
                biggestStep = Mathf.Max(biggestStep, Vector3.Distance(lastAt, local.transform.position));
                lastAt = local.transform.position;
                if (boss.ChainsThrown > chains0 && w > BossBrain.ReachTell + 0.8f) break;
            }
            float farAfter = Vector3.Distance(Flat3(local.transform.position), Flat3(boss.transform.position));
            float catchUp = boss.LoneCatchUp;
            Log("boss chain and crush", "crush " + crushIn.ToString("F0") + " before modifiers, " + crushOut.ToString("F0") + " after" + (crushCuts.Count != 0 ? " (" + string.Join(", ", crushCuts) + ")" : "") + ", took " + crushTook.ToString("F0") + " of " + hugHp.Max.Value.ToString("F0") + "; chain thrown " + (boss.ChainsThrown > chains0) + ", hp " + chainHp0.ToString("F0") + " -> " + hugHp.Current.Value.ToString("F0")
                + (centred ? ", boss moved to the centre" : "") + ", pulled " + farBefore.ToString("F1") + " -> " + farAfter.ToString("F1") + " m (you moved " + Vector3.Distance(chainMeAt, local.transform.position).ToString("F1") + ", it moved " + Vector3.Distance(chainBossAt, boss.transform.position).ToString("F1") + ", lowest y " + lowest.ToString("F1") + ", biggest step " + biggestStep.ToString("F1") + ", floor catches " + (Player.FirstPersonMotor.Unsinks - unsinks0) + sinkTrace + (boss.ChainsThrown > chains0 ? "" : ", " + bossState) + ", " + chainMeter + ", in the way " + chainBlocker + "), lone catch-up x" + catchUp.ToString("F2"),
                crushTook >= hugHp.Max.Value / 3f && boss.ChainsThrown > chains0 && hugHp.Current.Value < chainHp0 && farAfter < farBefore - 2f && catchUp >= 1f);
            hugHp.ServerSetFraction(1f);
        }

        private bool ChainSpot(DungeonLayout.Room arena, out Vector3 at)
        {
            at = boss.transform.position;
            if (!UnityEngine.AI.NavMesh.SamplePosition(boss.transform.position, out var bossHit, 2f, UnityEngine.AI.NavMesh.AllAreas)) return false;
            for (int fa = 0; fa < 32; fa++)
            {
                var tryAt = boss.transform.position + Quaternion.Euler(0f, fa * 22.5f, 0f) * Vector3.forward * (fa < 16 ? 14f : BossBrain.ReachRange + 1f);
                if (!arena.Contains(tryAt, -1.5f) || !UnityEngine.AI.NavMesh.SamplePosition(tryAt, out var tryHit, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                if (UnityEngine.AI.NavMesh.Raycast(tryHit.position, bossHit.position, out _, UnityEngine.AI.NavMesh.AllAreas)) continue;
                at = tryHit.position;
                return true;
            }
            return false;
        }

        private IEnumerator CheckBossRepositions()
        {
            tDeb = local.GetComponent<PlayerDebuffs>();
            for (float w = 0f; w < 5f && (boss.IsStunned || boss.Immune || boss.Dashing); w += 0.2f) yield return new WaitForSeconds(0.2f);
            nearAt = boss.transform.position + Flat3(local.transform.position - boss.transform.position).normalized * 5f;
            if (UnityEngine.AI.NavMesh.SamplePosition(nearAt, out var nearHit, 3f, UnityEngine.AI.NavMesh.AllAreas)) nearAt = nearHit.position;
            bossFm.Teleport(nearAt + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(boss.transform.position - nearAt)));
            yield return new WaitForSeconds(0.2f);
            int moves0 = boss.BossMoves;
            var moveFrom = boss.transform.position;
            bool strafed = false;
            int strafeTries = 0;
            for (; strafeTries < 4 && !strafed; strafeTries++)
            {
                strafed = boss.ServerDebugReposition(MoveStyle.Strafe);
                if (!strafed) yield return new WaitForSeconds(0.3f);
            }
            string strafeMiss = strafed ? "" : ", strafe miss: " + boss.LastRepositionMiss;
            for (float w = 0f; w < 3f && boss.Dashing; w += 0.1f) yield return new WaitForSeconds(0.1f);
            float strafeMoved = Vector3.Distance(Flat3(moveFrom), Flat3(boss.transform.position));
            yield return new WaitForSeconds(0.6f);
            moveFrom = boss.transform.position;
            bool blinked = false;
            for (int tries = 0; tries < 4 && !blinked; tries++)
            {
                for (float w = 0f; w < 2f && boss.Dashing; w += 0.1f) yield return new WaitForSeconds(0.1f);
                blinked = boss.ServerDebugReposition(MoveStyle.Blink);
                if (!blinked) yield return new WaitForSeconds(0.3f);
            }
            for (float w = 0f; w < 3f && boss.Dashing; w += 0.1f) yield return new WaitForSeconds(0.1f);
            float blinkMoved = Vector3.Distance(Flat3(moveFrom), Flat3(boss.transform.position));
            Log("boss repositions", "strafe " + strafed + " (tries " + strafeTries + ") moved " + strafeMoved.ToString("F1") + " m, blink " + blinked + " moved " + blinkMoved.ToString("F1") + " m, moves " + (boss.BossMoves - moves0) + strafeMiss,
                strafed && blinked && strafeMoved > 1.2f && blinkMoved > 2f && boss.BossMoves >= moves0 + 2);
        }

        private IEnumerator CheckBossAfflictions()
        {
            tDeb.ServerCleanse();
            tDeb.ServerResetGrace();
            hugHp.ServerSetFraction(1f);
            float speed0 = tDeb.SpeedMultiplier;
            bool drenched = tDeb.ServerAfflict(Ailment.Drenched, 4f);
            float speed1 = tDeb.SpeedMultiplier;
            tDeb.ServerAfflict(Ailment.Rotting, 4f);
            float heal1 = tDeb.HealMultiplier;
            tDeb.ServerAfflict(Ailment.Scorched, 4f);
            tDeb.ServerAfflict(Ailment.Scorched, 4f);
            int scorch = tDeb.Scorch, scorchTicks0 = tDeb.ScorchTicks;
            tDeb.ServerAfflict(Ailment.Bleeding, 4f);
            int bleed0 = tDeb.BleedTicks;
            yield return new WaitForSeconds(1.2f);
            bool stillDry = tDeb.BleedTicks == bleed0;
            var walkFrom = local.transform.position;
            var walkDir = Vector3.Cross(Vector3.up, Flat3(boss.transform.position - walkFrom).normalized);
            for (int s = 1; s <= 6; s++)
            {
                bossFm.Teleport(walkFrom + walkDir * (s * 0.6f) + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.25f);
            }
            bool bledMoving = tDeb.BleedTicks > bleed0;
            bool burned = tDeb.ScorchTicks > scorchTicks0;
            tDeb.ServerCleanse();
            yield return null;
            Log("boss afflictions", "drenched " + drenched + " speed x" + speed0.ToString("F2") + " -> x" + speed1.ToString("F2") + ", rot heal x" + heal1.ToString("F2") + ", scorch " + scorch + " burned " + burned + ", bleed still " + stillDry + " moving " + bledMoving + ", cleansed " + !tDeb.AnyAilment,
                drenched && speed1 < speed0 - 0.1f && heal1 < 0.5f && scorch == 2 && burned && stillDry && bledMoving && !tDeb.AnyAilment);
        }

        private IEnumerator CheckBossRoleMechanics()
        {
            hugHp.ServerSetFraction(1f);

            for (float w = 0f; w < 8f && boss.RoleNow != RoleKind.None; w += 0.2f) yield return new WaitForSeconds(0.2f);
            float sHp0 = hugHp.Current.Value;
            int roleHits0 = boss.RoleHits, resolved0 = boss.RolesResolved;
            bool spread = boss.ServerDebugRole(RoleKind.Spread);
            for (float w = 0f; w < BossBrain.SpreadTell + 1.5f && boss.RolesResolved == resolved0; w += 0.1f) yield return new WaitForSeconds(0.1f);
            bool spreadHit = boss.RolesResolved > resolved0 && boss.RoleHits > roleHits0 && hugHp.Current.Value < sHp0;
            hugHp.ServerSetFraction(1f);
            resolved0 = boss.RolesResolved;
            float kHp0 = hugHp.Current.Value;
            bool soak = boss.ServerDebugRole(RoleKind.Soak);
            yield return null;
            if (boss.SoakSpots.Count > 0) bossFm.Teleport(boss.SoakSpots[0] + Vector3.up * 0.1f, local.transform.rotation);
            for (float w = 0f; w < BossBrain.SoakTell + 1.5f && boss.RolesResolved == resolved0; w += 0.1f) yield return new WaitForSeconds(0.1f);
            bool soakDone = boss.RolesResolved > resolved0 && hugHp.Current.Value < kHp0;
            hugHp.ServerSetFraction(1f);
            var farFromBoss = boss.transform.position + Flat3(local.transform.position - boss.transform.position).normalized * (BossBrain.TetherNearRange + 4f);
            if (UnityEngine.AI.NavMesh.SamplePosition(farFromBoss, out var farHit, 3f, UnityEngine.AI.NavMesh.AllAreas)) farFromBoss = farHit.position;
            bossFm.Teleport(farFromBoss + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.2f);
            int strains0 = boss.TetherStrains;
            resolved0 = boss.RolesResolved;
            bool tether = boss.ServerDebugRole(RoleKind.TetherNear, local.NetworkObjectId);
            for (float w = 0f; w < 2.5f && boss.TetherStrains == strains0; w += 0.1f) { bossFm.Teleport(farFromBoss + Vector3.up * 0.1f, local.transform.rotation); yield return new WaitForSeconds(0.1f); }
            bool strained = boss.TetherStrains > strains0;
            for (float w = 0f; w < BossBrain.TetherSeconds && boss.RolesResolved == resolved0; w += 0.2f) { hugHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
            hugHp.ServerSetFraction(1f);
            int caught0 = boss.MotesAbsorbed, arrived0 = boss.MotesArrived;
            resolved0 = boss.RolesResolved;
            bool intercept = boss.ServerDebugRole(RoleKind.Intercept);
            for (float w = 0f; w < 3f && boss.MotesAbsorbed == caught0; w += 0.1f)
            {
                var mote = boss.MoteNow;
                if (mote.HasValue) bossFm.Teleport(mote.Value + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.1f);
            }
            bossFm.Teleport(nearAt + Vector3.up * 0.1f, local.transform.rotation);
            for (float w = 0f; w < 12f && boss.RolesResolved == resolved0; w += 0.2f) { hugHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
            Log("boss role mechanics", "spread " + spread + " hit " + spreadHit + ", soak " + soak + " resolved " + soakDone + " (held " + boss.SoaksHeld + "), tether " + tether + " strained " + strained + ", motes caught " + (boss.MotesAbsorbed - caught0) + " arrived " + (boss.MotesArrived - arrived0) + ", empowered " + boss.EmpowerStacks,
                spread && spreadHit && soak && soakDone && tether && strained && intercept && boss.MotesAbsorbed > caught0 && (boss.MotesArrived == arrived0 || boss.EmpowerStacks > 0));
        }

        private IEnumerator CheckBossArenaGimmicks()
        {
            boss.ServerDebugClearEmpower();
            hugHp.ServerSetFraction(1f);

            var kinds = new[] { GimmickKind.Quadrants, GimmickKind.Lanes, GimmickKind.ClosingWalls, GimmickKind.TileSequence };
            string gimmicks = "";
            bool allRan = true;
            int zoneHits0 = boss.ZoneHits;
            foreach (var kind in kinds)
            {
                for (float w = 0f; w < 6f && (boss.GimmickRunning || boss.IsStunned || boss.Immune || boss.Dashing); w += 0.2f) yield return new WaitForSeconds(0.2f);
                int zones0 = boss.ZonesResolved;
                bossFm.Teleport(nearAt + Vector3.up * 0.1f, local.transform.rotation);
                bool cast = boss.ServerDebugGimmick(kind);
                for (float w = 0f; w < 14f && boss.GimmickRunning; w += 0.2f) { if (hugHp.Fraction < 0.5f) hugHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                bool ran = cast && boss.ZonesResolved > zones0 && !boss.GimmickRunning;
                allRan &= ran;
                gimmicks += kind + " " + ran + " (" + (boss.ZonesResolved - zones0) + " zones), ";
            }
            hugHp.ServerSetFraction(1f);
            Log("boss arena gimmicks", gimmicks + "hits on a player who stood still " + (boss.ZoneHits - zoneHits0) + ", gimmicks " + boss.GimmicksCast, allRan && boss.ZoneHits > zoneHits0);
        }

        private IEnumerator CheckBossSwingLocked()
        {
            for (float w = 0f; w < 5f && (boss.IsStunned || boss.Immune || boss.Dashing); w += 0.2f) yield return new WaitForSeconds(0.2f);
            var bp = boss.transform.position;
            var front = bp + Flat3(boss.transform.forward).normalized * 3f;
            bossFm.Teleport(front + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(bp - front)));
            yield return new WaitForSeconds(0.1f);
            bool swung = false; float drift = 999f; var sdir = Vector3.zero;
            for (int tries = 0; tries < 6 && !swung; tries++)
            {
                swung = boss.ServerDebugSwing();
                if (!swung) yield return new WaitForSeconds(0.3f);
            }
            if (swung)
            {
                sdir = boss.StrikeDirection;
                var side = bp + Quaternion.Euler(0f, 100f, 0f) * sdir * 3f;
                bossFm.Teleport(side + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(bp - side)));
                yield return new WaitForSeconds(0.3f);
                if (boss.WindingSwing) drift = Vector3.Angle(Flat3(boss.transform.forward), Flat3(sdir));
                else drift = 0f;
            }
            Log("boss swing locked", boss.GetType().Name + " swung " + swung + ", turned " + drift.ToString("F1") + " deg toward you mid wind-up", swung && drift < 3f);
        }

        private IEnumerator CheckBossKillPhase()
        {
            hugHp.ServerSetFraction(1f);
            boss.Dormant = wasAsleep;
            Art.ExitPortal.LocalRode = false;
            boss.Health.ServerDamage(1e6f, boss.transform.position);
            yield return new WaitForSeconds(1f);
            var phase = DungeonDirector.Instance.Phase.Value;
            Log("boss kill -> phase", phase.ToString(), phase == RunPhase.FloorCleared);
        }

        private void CheckBossLastWords()
        {
            var deed = boss.Deed;
            int eulogy = UI.Journal.EulogyFor((int)deed);
            Log("boss last words", boss.DisplayName + ": deed " + Progression.Deeds.Has(deed) + ", eulogy page " + (eulogy < 0 ? "none for this boss" : UI.Journal.Has(eulogy).ToString()),
                Progression.Deeds.Has(deed) && (eulogy < 0 || UI.Journal.Has(eulogy)));
        }

        private IEnumerator CheckBossHunts()
        {
            var hunter = BossBrain.Active;
            var hh = local.GetComponent<Health>();
            if (hunter != null)
            {
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (!(e is BossBrain) && Vector3.Distance(e.transform.position, local.transform.position) < 20f) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                hh.ServerSetFraction(1f);
                float h0 = hh.Current.Value;
                int thrown0 = hunter.HuntsThrown;

                hh.Shield.Value = 0f;

                int blows = 0;
                ulong hunterId = hunter.NetworkObjectId;
                System.Action<Health, float, ulong> countBlows = (t, d, f) => { if (t == hh && f == hunterId) blows++; };
                Health.ServerAnyDamaged += countBlows;
                int hits0 = hunter.StrikeHits;
                // An arena boss only strikes players inside its room, so the room is moved to the player for this check.
                var keeper = hunter as ArenaBossBrain;
                var keptCenter = keeper != null ? keeper.RoomCenter : Vector3.zero;
                if (keeper != null) keeper.RoomCenter = local.transform.position;
                hunter.ServerHuntNow();
                yield return new WaitForSeconds(1.45f);
                Health.ServerAnyDamaged -= countBlows;
                bool struck = blows > 0 || hh.Current.Value < h0 || hunter.StrikeHits > hits0;
                Debug.Log("[Smoke] hunt strike hits " + (hunter.StrikeHits - hits0) + ", last dealt " + hunter.LastStrikeDealt + ", blows " + blows);
                hh.ServerSetFraction(1f);
                hunter.ServerHuntNow();
                yield return new WaitForSeconds(0.2f);
                Log("boss hunts", "hunts " + thrown0 + " -> " + hunter.HuntsThrown + ", a standing player was struck " + struck + " (strike " + Vector3.Distance(hunter.LastStrikeAt, local.transform.position).ToString("F1") + " m off, targetable " + local.GetComponent<PlayerLife>().Targetable + ", hp " + h0.ToString("F0") + " -> " + hh.Current.Value.ToString("F0") + ")" + ", tell x" + Difficulty.Tell(dc.Floor.Value.y).ToString("F2") + ", summons solo " + Difficulty.SummonCount(4, 1) + " / four " + Difficulty.SummonCount(4, 4),
                    hunter.HuntsThrown == thrown0 + 2 && struck && Difficulty.SummonCount(4, 1) < Difficulty.SummonCount(4, 4));
                yield return new WaitForSeconds(1.4f);
                if (keeper != null) keeper.RoomCenter = keptCenter;
                hh.ServerSetFraction(1f);

                {
                    var bhp = hunter.GetComponent<Health>();
                    float plain = 0f, broken = 0f;

                    bool wasDormant = hunter.Dormant;
                    hunter.Dormant = false;
                    hunter.ServerDebugBreak();
                    yield return null;
                    bool held = hunter.InEntrance, brk = hunter.Broken.Value;
                    float mult = 1f;
                    foreach (var mod in bhp.IncomingModifiers) mult = mod(mult, Vector3.zero);
                    broken = mult;
                    yield return new WaitForSeconds(BossBrain.BreakSeconds + 0.4f);
                    mult = 1f;
                    foreach (var mod in bhp.IncomingModifiers) mult = mod(mult, Vector3.zero);
                    plain = mult;
                    hunter.Dormant = wasDormant;
                    Log("boss stagger", "broken " + brk + ", held " + held + ", damage x" + (plain > 0f ? (broken / plain).ToString("F2") : "?") + ", recovered " + !hunter.Broken.Value + " (meter " + hunter.Stagger.Value.ToString("F2") + ")",
                        brk && held && !hunter.Broken.Value && (plain <= 0f || Mathf.Abs(broken / plain - BossBrain.BreakTaken) < 0.05f));
                }
            }
        }

        private IEnumerator CheckVharothKindling()
        {
            pd2 = DungeonDirector.Instance;
            depthBefore = Mathf.Max(0, pd2.Floor.Value.y);
            pd2.ServerDebugPit();
            yield return new WaitForSeconds(2.5f);
            inPit = DungeonDirector.InPit;
            pitTheme = DungeonTheme.ForDepth(DungeonDirector.Layout.Depth).Name;
            pools = DungeonDirector.Lava.Count;
            vh = BossBrain.Active as VharothBrain;
            hpP = local.GetComponent<Health>();
            var lm = local.GetComponent<FirstPersonMotor>();
            burned = false;
            if (pools > 0)
            {
                hpP.ServerSetFraction(1f);

                var pool = DungeonDirector.Lava[0];
                foreach (var lp in DungeonDirector.Lava)
                    if (!Physics.CheckCapsule(lp.At + Vector3.up * 0.5f, lp.At + Vector3.up * 1.6f, 0.45f, ~0, QueryTriggerInteraction.Ignore)) { pool = lp; break; }
                lm.Teleport(pool.At + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(1.3f);
                burned = hpP.Fraction < 0.999f;
                lm.Teleport(DungeonDirector.Layout.StartRoom.Center + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.3f);
            }
            burst = 0;
            stages = 0;
            if (vh != null)
            {
                vh.Dormant = false;
                hpP.ServerSetFraction(1f);
                vh.ServerDebugSeeker(local.transform.position + local.transform.forward * 2.5f + Vector3.up);
                for (float t = 0f; t < 4f && vh.SeekersBurst == 0; t += 0.25f) { yield return new WaitForSeconds(0.25f); }
                burst = vh.SeekersBurst;
                stages = vh.StagesEntered;

                vh.ServerDebugStage(1);
                int vr0 = vh.RingsFired;
                for (float t = 0f; t < 5f && vh.RingsFired == vr0; t += 0.25f) { hpP.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                var ringA = new System.Collections.Generic.List<float>();
                var ringB = new System.Collections.Generic.List<float>();
                BossBrain.RingAngles(0f, 360f, VharothBrain.KindleBolts, vh.LastRingGap, VharothBrain.KindleGap, ringA);
                BossBrain.RingAngles(0f, 360f, VharothBrain.KindleBolts, vh.LastRingGap, VharothBrain.KindleGap, ringB);
                bool gapClear = ringA.Count > 0 && ringA.Count < VharothBrain.KindleBolts && ringA.All(a => Mathf.Abs(Mathf.DeltaAngle(a, vh.LastRingGap)) >= VharothBrain.KindleGap * 0.5f - 0.01f);
                Log("vharoth kindling", "rings " + (vh.RingsFired - vr0) + ", kindle rings " + vh.KindleRings + ", stage " + vh.CurrentStage + ", gap " + vh.LastRingGap.ToString("F1") + " / " + vh.LastKindleGap.ToString("F1") + ", bolts " + ringA.Count + " clear " + gapClear,
                    vh.RingsFired > vr0 && vh.KindleRings >= 1 && vh.CurrentStage == VharothBrain.Stage.Kindling && Mathf.Abs(Mathf.DeltaAngle(vh.LastRingGap, vh.LastKindleGap)) < 0.01f && gapClear && ringA.SequenceEqual(ringB));
                vh.Health.ServerSetFraction(0.64f);
                for (float t = 0f; t < 3.5f; t += 0.25f) { hpP.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                bool roared = vh.Form.Value == 1 && vh.StageCount == 5;
                vh.ServerDebugBellows();
                for (float t = 0f; t < 1.5f; t += 0.25f) { hpP.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                Log("vharoth bellows", "form " + vh.Form.Value + ", stages " + vh.StageCount + ", breaths " + vh.BellowsBreaths + ", patterns " + vh.PatternsRunning, roared && vh.BellowsBreaths >= 1 && vh.PatternsRunning >= 1);
                vh.Health.ServerDamage(BossBrain.KillDamage, vh.transform.position, local.NetworkObjectId);
            }
        }

        private void CheckCinderPit()
        {
            hpP.ServerSetFraction(1f);
            Log("cinder pit", "in pit " + inPit + ", theme " + pitTheme + ", lava pools " + pools + ", burns " + burned + ", lord " + (vh != null ? vh.DisplayName : "none") + ", stages " + stages + ", seekers burst " + burst,
                inPit && pitTheme == "The Cinder Pit" && pools > 0 && burned && vh != null && stages >= 1 && burst >= 1);
        }

        private IEnumerator CheckBossDesperation()
        {
            if (net.IsServer && local != null)
            {
                var dsDir = DungeonDirector.Instance;
                var dsHp = local.GetComponent<Health>();
                var dsMotor = local.GetComponent<FirstPersonMotor>();
                int dsDepthWas = Mathf.Max(0, dsDir.Floor.Value.y);
                string dsWhy = "";
                bool dsAll = true;
                foreach (int dsDepth in new[] { 1, 3, 5, 7 })
                {
                    dsDir.ServerDebugStartFloor(dsDepth);
                    yield return new WaitForSeconds(2.5f);
                    var dsBoss = BossBrain.Active;
                    bool dsOk = false;
                    string dsName = "none";
                    if (dsBoss != null && dsBoss.HasDesperation)
                    {
                        dsName = dsBoss.DisplayName;
                        dsBoss.Dormant = false;
                        dsMotor.Teleport(dsBoss.transform.position + Flat3(dsBoss.transform.forward).normalized * 9f + Vector3.up * 0.1f, Quaternion.LookRotation(-Flat3(dsBoss.transform.forward)));
                        yield return new WaitForSeconds(0.3f);
                        int dsZones0 = dsBoss.ZonesResolved;
                        bool dsPre = dsBoss.DesperationFired;
                        bool dsForced = dsBoss.ServerDebugDesperation();
                        for (float t = 0f; t < 14f && dsBoss.DesperationCasts == 0; t += 0.2f) { dsHp.ServerSetFraction(1f); if (dsBoss.Health.Fraction >= BossBrain.DesperationHealth) dsBoss.Health.ServerSetFraction(BossBrain.DesperationHealth * 0.9f); yield return new WaitForSeconds(0.2f); }
                        bool dsCast = dsBoss.DesperationCasts == 1;
                        for (float t = 0f; t < 9f && (dsBoss.GimmickRunning || t < 0.4f); t += 0.2f) { dsHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        dsOk = !dsPre && dsForced && dsCast && dsBoss.ZonesResolved > dsZones0 && !dsBoss.GimmickRunning;
                        dsName += " cast " + dsCast + (dsCast ? "" : " (" + dsBoss.DesperationHold + ")") + " zones " + (dsBoss.ZonesResolved - dsZones0);
                    }
                    dsWhy += dsName + (dsOk ? " ok" : " FAILED") + ", ";
                    dsAll &= dsOk;
                }
                dsHp.ServerSetFraction(1f);
                Log("boss desperation", dsWhy + "each master fires its move once below 8% and its zones resolve", dsAll);
                dsDir.ServerDebugStartFloor(dsDepthWas);
                yield return new WaitForSeconds(2.5f);
            }
        }

        private IEnumerator CheckUnsungCrescent()
        {
            if (net.IsServer && local != null)
            {
                var cd = DungeonDirector.Instance;
                int depthWas = Mathf.Max(0, cd.Floor.Value.y);
                cd.ServerDebugStartFloor(DungeonDirector.FinalDepth);
                yield return new WaitForSeconds(2.5f);
                var un = BossBrain.Active as UnsungBrain;
                var cm = local.GetComponent<FirstPersonMotor>();
                var cHp = local.GetComponent<Health>();
                bool lifted = false, freedSafe = false, slammed = false, landed = false;
                float peak = 0f, slamLoss = 0f;
                if (un != null)
                {
                    un.Dormant = false;
                    var close = un.transform.position + Flat3(un.transform.forward).normalized * 3f;
                    if (UnityEngine.AI.NavMesh.SamplePosition(close, out var closeHit, 3f, UnityEngine.AI.NavMesh.AllAreas)) close = closeHit.position;
                    cm.Teleport(close + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(un.transform.position - close)));
                    yield return new WaitForSeconds(0.4f);
                    float groundY = local.transform.position.y;
                    cHp.ServerSetFraction(1f);
                    local.GetComponent<PlayerDebuffs>().ServerResetGrace();
                    int freed0 = un.CrescentFreed, slams0 = un.CrescentSlams;
                    un.ServerDebugCrescent(0.3f);
                    for (float w = 0f; w < 2f && !un.IsHeld(local.NetworkObjectId); w += 0.1f) yield return new WaitForSeconds(0.1f);
                    lifted = un.IsHeld(local.NetworkObjectId);
                    yield return new WaitForSeconds(0.4f);
                    peak = local.transform.position.y - groundY;
                    float hpHeld = cHp.Current.Value;
                    un.ServerDebugSolveCrescent(local.NetworkObjectId);
                    yield return new WaitForSeconds(1.2f);
                    freedSafe = un.CrescentFreed > freed0 && !un.IsHeld(local.NetworkObjectId) && cHp.Current.Value >= hpHeld - 0.5f && local.transform.position.y - groundY < 1f && !cm.Pinned;
                    for (float w = 0f; w < 6f && (un.CrescentHolding || un.IsStunned); w += 0.2f) yield return new WaitForSeconds(0.2f);
                    yield return new WaitForSeconds(UnsungBrain.CrescentHold);
                    cm.Teleport(close + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(un.transform.position - close)));
                    yield return new WaitForSeconds(0.3f);
                    cHp.ServerSetFraction(1f);
                    float hp0 = cHp.Current.Value;
                    un.ServerDebugCrescent(0.3f);
                    for (float w = 0f; w < UnsungBrain.CrescentHold + 2f && un.CrescentSlams == slams0; w += 0.1f) yield return new WaitForSeconds(0.1f);
                    slammed = un.CrescentSlams > slams0;
                    slamLoss = hp0 - cHp.Current.Value;
                    yield return new WaitForSeconds(1.2f);
                    landed = local.transform.position.y - groundY < 1f && !cm.Pinned;
                    cHp.ServerSetFraction(1f);
                }
                Log("unsung crescent", "boss " + (un != null ? un.DisplayName : "none") + ", lifted " + lifted + " " + peak.ToString("F1") + " m up, freed by the keys " + freedSafe + ", slammed " + slammed + " for " + slamLoss.ToString("F0") + ", landed " + landed,
                    un != null && lifted && peak > 1.5f && freedSafe && slammed && slamLoss > 0f && landed);
                cd.ServerDebugStartFloor(depthWas);
                yield return new WaitForSeconds(2.5f);
            }
        }
    }
}
