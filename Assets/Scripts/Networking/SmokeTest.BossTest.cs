using System.Collections;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        public void BossTest(string dir, NetworkLauncher launcher) => StartCoroutine(BossSequence(dir, launcher));

        private IEnumerator BossSequence(string dir, NetworkLauncher launcher)
        {
            System.IO.Directory.CreateDirectory(dir);
            launcher.StartHost();
            yield return new WaitForSeconds(2f);

            var local = NetworkPlayer.Local;
            var motor = local.GetComponent<FirstPersonMotor>();
            var hp = local.GetComponent<Health>();

            hp.IncomingModifiers.Insert(0, (d, f) => d * 0.1f);

            {
                var pd = DungeonDirector.Instance;
                for (float t = 0f; t < 5f && !DungeonDirector.InLobby; t += 0.2f) yield return new WaitForSeconds(0.2f);
                pd.ServerStartPractice(1);
                yield return new WaitForSeconds(2.5f);
                var pboss = BossBrain.Active;
                string pname = pboss != null ? pboss.DisplayName : "none";
                int others = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Count(e => !e.IsDead && !(e is BossBrain));
                bool inPractice = DungeonDirector.InPractice;
                float scale = Health.FloorPlayerDamageScale;
                float distToArena = pboss != null ? Vector3.Distance(local.transform.position, DungeonDirector.Layout.BossRoom.Center) : -1f;
                yield return Shot(dir, "practice_arrive");
                if (pboss != null) pboss.GetComponent<Health>().ServerDamage(1e6f, pboss.transform.position, local.NetworkObjectId);
                for (float t = 0f; t < DungeonDirector.PracticeEndDelay + 6f && !DungeonDirector.InLobby; t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                yield return new WaitForSeconds(1f);
                Log("boss practice", "boss " + pname + ", others " + others + ", in practice " + inPractice + ", taken x" + scale.ToString("F2") + ", arrived " + distToArena.ToString("F1") + " m from the arena centre, back at camp " + DungeonDirector.InLobby + ", run kept off " + !pd.RunInProgress,
                    pname != "none" && inPractice && Mathf.Abs(scale - DungeonDirector.PracticeTaken) < 0.01f && distToArena >= 0f && distToArena < 14f && DungeonDirector.InLobby && !pd.RunInProgress && !pd.Practice.Value);
            }

            for (int depth = 0; depth <= DungeonDirector.FinalDepth; depth++)
            {
                DungeonDirector.Instance.ServerDebugStartFloor(depth);
                yield return new WaitForSeconds(2f);
                motor.enabled = false;

                var layout = DungeonDirector.Layout;
                var boss = BossBrain.Active;
                Debug.Log("[Smoke] boss test floor " + (depth + 1) + ": " + (boss != null ? boss.DisplayName : "NO BOSS"));
                if (boss == null) continue;

                var at = layout.BossRoom.Center - (layout.BossSpawn - layout.BossRoom.Center).normalized * 8f + Vector3.up * 0.1f;
                motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));

                for (int i = 0; i < 14; i++)
                {
                    yield return new WaitForSeconds(1.2f);
                    hp.ServerSetFraction(1f);
                    var look = boss.transform.position - local.transform.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.1f) local.transform.rotation = Quaternion.LookRotation(look);
                    if (i % 3 == 1) yield return Shot(dir, "boss" + (depth + 1) + "_" + i);

                    if (boss is TideLichBrain && i == 6) motor.Teleport(boss.transform.position + boss.transform.forward * 2f, local.transform.rotation);
                }

                {
                    var side = boss.transform.position + boss.transform.right * 5.5f + boss.transform.forward * 2.5f;
                    if (UnityEngine.AI.NavMesh.SamplePosition(side, out var sh, 3f, UnityEngine.AI.NavMesh.AllAreas)) side = sh.position;
                    var poses = new[] { Art.RigAction.Charge, Art.RigAction.Hurl, Art.RigAction.Summon, Art.RigAction.Channel, Art.RigAction.WindHeavy, Art.RigAction.WindSweep };
                    var peak = new[] { 0.75f, 0.55f, 0.45f, 0.6f, 0.85f, 0.85f };
                    for (int k = 0; k < poses.Length; k++)
                    {
                        boss.ServerDebugPose(poses[k], 1.6f);
                        motor.Teleport(side, Quaternion.LookRotation(boss.transform.position - side));
                        yield return new WaitForSeconds(1.6f * peak[k]);
                        hp.ServerSetFraction(1f);
                        FaceBoss(local, boss);
                        yield return Shot(dir, "boss" + (depth + 1) + "_pose_" + poses[k]);
                        yield return new WaitForSeconds(1.6f * (1f - peak[k]) + 0.3f);
                    }
                }

                if (boss is HollowKingBrain king)
                {
                    FaceBoss(local, boss);
                    king.ServerDebugDecree(0);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "boss" + (depth + 1) + "_decree");
                    for (float t = 0f; t < HollowKingBrain.DecreeWarning + 1.5f && king.DecreesFallen == 0; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int stillStruck = king.LastDecreeStruck;
                    king.ServerDebugDecree(1);
                    for (float t = 0f; t < HollowKingBrain.DecreeWarning + 1.5f && king.DecreesFallen < 2; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    bool seen = CombatQuery.ClearLine(king.transform.position + Vector3.up * 2.6f, local.GetComponent<Health>());
                    Log("king decrees", "fallen " + king.DecreesFallen + ", still struck " + stillStruck + ", begone struck " + king.LastDecreeStruck + " (in sight " + seen + ")",
                        king.DecreesFallen >= 2 && stillStruck == 0 && (!seen || king.LastDecreeStruck == 1));
                    for (float t = 0f; t < 3f && (king.IsStunned || king.Immune); t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int v0 = king.KingVolleys, b0 = king.HushBreaches, fallen0 = king.DecreesFallen;
                    bool hushed = king.ServerDebugHush();
                    for (float t = 0f; t < HollowKingBrain.DecreeWarning + 0.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("king hush", "began " + hushed + ", volleys " + (king.KingVolleys - v0) + ", in the hush " + (king.HushBreaches - b0) + ", decrees fell " + (king.DecreesFallen - fallen0),
                        hushed && king.HushBreaches == b0 && king.KingVolleys > v0 && king.DecreesFallen > fallen0);
                }

                if (boss is WardenBrain warden)
                {
                    int before = warden.SecondMoves;
                    bool began = warden.ServerDebugSecond();
                    for (int k = 0; k < 20; k++) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                    FaceBoss(local, boss);
                    yield return Shot(dir, "boss" + (depth + 1) + "_second");
                    bool ok = warden.Act == 2 ? began : warden.SecondMoves > before && (warden.Act != 4 || warden.RotPools > 0);
                    Log("warden second", warden.DisplayName + ": began " + began + ", moves " + (warden.SecondMoves - before) + (warden.Act == 4 ? ", rot pools " + warden.RotPools : ""), ok);
                    {
                        for (float t = 0f; t < 6f && (warden.Dashing || warden.IsStunned || warden.GimmickRunning); t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        int sig0 = warden.Signatures, zr0 = warden.ZonesResolved;
                        bool sigCast = warden.ServerDebugSignature();
                        for (float t = 0f; t < 8f && (warden.GimmickRunning || t < 0.4f); t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        Log("warden signature", warden.DisplayName + ": cast " + sigCast + ", signatures " + (warden.Signatures - sig0) + ", zones resolved " + (warden.ZonesResolved - zr0), sigCast && warden.Signatures > sig0 && warden.ZonesResolved > zr0 && !warden.GimmickRunning);
                    }
                    if (warden.Act == 4)
                    {
                        warden.ServerDebugBloom();
                        yield return new WaitForSeconds(1.6f);
                        FaceBoss(local, boss);
                        yield return Shot(dir, "boss" + (depth + 1) + "_bloom");
                        for (int k = 0; k < 40; k++) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        Log("gorr rot bloom", "eruptions " + warden.BloomEruptions + ", rot pools " + warden.RotPools, warden.BloomEruptions >= 4 && warden.RotPools > 0);
                        int flops = warden.BellyFlops, voids = warden.FlopVoidfalls, shifts = warden.ArenaShiftsCast;
                        bool flopped = warden.ServerDebugFlop();
                        for (float t = 0f; t < 3f && !warden.Punished; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        bool openIn = warden.Punished && warden.WeakOpen.Value;
                        for (float t = 0f; t < 3f && warden.Punished; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        for (float t = 0f; t < 1.5f && (warden.Punished || warden.WeakOpen.Value); t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        bool closedAfter = !warden.Punished && !warden.WeakOpen.Value;
                        for (float t = 0f; t < 1.2f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("gorr belly", "began " + flopped + ", flops " + (warden.BellyFlops - flops) + ", open in window " + openIn + ", closed after " + closedAfter + ", voidfalls " + (warden.FlopVoidfalls - voids),
                            flopped && warden.BellyFlops > flops && openIn && closedAfter && (warden.FlopVoidfalls > voids || warden.ArenaShiftsCast > shifts));
                    }
                    if (warden.Act == 0)
                    {
                        int c0 = warden.ComboStrings, p0 = warden.PunishesOpened;
                        for (int i = 0; i < 6 && warden.ServerDebugCombo(i); i++)
                            for (float t = 0f; t < 4f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("boss combos Marrowgut", "strings " + (warden.ComboStrings - c0) + ", punishes " + (warden.PunishesOpened - p0) + ", shard scatters " + warden.ShardScatters + ", heel stomps " + warden.HeelStomps,
                            warden.ComboStrings - c0 >= 3 && warden.PunishesOpened > p0 && warden.ShardScatters >= 1 && warden.HeelStomps >= 1);
                        int wf = warden.WallsFired;
                        warden.ServerDebugWall();
                        for (float t = 0f; t < 1.5f && warden.WallsFired == wf; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("marrowgut wall", "walls " + (warden.WallsFired - wf), warden.WallsFired > wf);
                    }
                    if (warden.Act == 1)
                    {
                        motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
                        for (float t = 0f; t < 3f && warden.Dashing; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        int a0 = warden.Anchors;
                        var from = warden.transform.position;
                        bool cast = warden.ServerDebugAnchor();
                        float moved = 0f;
                        for (float t = 0f; t < 3f; t += 0.1f) { moved = Mathf.Max(moved, Vector3.Distance(Flat3(warden.transform.position), Flat3(from))); hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("drowned anchor", "cast " + cast + ", anchors " + (warden.Anchors - a0) + ", reeled " + moved.ToString("F1") + " m", cast && warden.Anchors > a0 && moved > 4f);
                        for (float t = 0f; t < 2f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        int td0 = warden.TideDonuts;
                        warden.ServerDebugBlackTide(true);
                        for (float t = 0f; t < 3.5f && warden.TideDonuts == td0; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("drowned tide", "tides " + warden.BlackTides + ", donuts " + (warden.TideDonuts - td0), warden.BlackTides >= 1 && warden.TideDonuts > td0);
                        int r0 = warden.PatternsStarted;
                        warden.ServerDebugRiptide();
                        for (float t = 0f; t < 1.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("drowned riptide", "patterns " + (warden.PatternsStarted - r0) + ", bursts " + warden.RiptideBursts, warden.PatternsStarted > r0 && warden.RiptideBursts >= 1);
                        int s0 = warden.ArenaShiftsCast;
                        bool surged = warden.ServerDebugSurge();
                        Log("drowned surge", "cast " + surged + ", shifts " + (warden.ArenaShiftsCast - s0) + ", surges " + warden.DrownedSurges, warden.ArenaShiftsCast > s0 && warden.DrownedSurges >= 1);
                    }
                    if (warden.Act == 2)
                    {
                        for (float t = 0f; t < 3f && (warden.Dashing || warden.Punished); t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        warden.ServerDebugGuard(hp);
                        for (int k = 0; k < 4; k++) boss.Health.ServerDamage(10f, warden.transform.position + warden.transform.forward * 2f, local.NetworkObjectId);
                        for (float t = 0f; t < 2.5f; t += 0.1f) { boss.Health.ServerSetFraction(1f); hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("aldous guard counter", "counters " + warden.GuardCounters, warden.GuardCounters >= 1);
                        for (float t = 0f; t < 1.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        warden.ServerDebugGuard(hp);
                        for (int k = 0; k < 3; k++) boss.Health.Tag("Kick").ServerDamage(10f, warden.transform.position + warden.transform.forward * 2f, local.NetworkObjectId);
                        Log("aldous guard break", "punished " + warden.Punished + ", breaks " + warden.GuardBreaks, warden.Punished && warden.GuardBreaks >= 1);
                        for (float t = 0f; t < 3f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    }
                }

                if (boss is CardinalBrain cardinal)
                {
                    bool branded = cardinal.ServerDebugBrand();
                    yield return new WaitForSeconds(1.5f);
                    FaceBoss(local, boss);
                    yield return Shot(dir, "boss" + (depth + 1) + "_brand");
                    for (float t = 0f; t < CardinalBrain.BrandSeconds + 1.5f && cardinal.BrandsBurst == 0; t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                    Log("cardinal brand", "branded " + branded + ", burst " + cardinal.BrandsBurst + ", allies caught " + cardinal.LastBrandCaught, branded && cardinal.BrandsBurst == 1);
                    int pillars0 = cardinal.PillarsResolved;
                    int empty = cardinal.ServerDebugLattice(), cells = cardinal.LastLatticeCells;
                    for (float t = 0f; t < CardinalBrain.LatticeCast + CardinalBrain.LatticeTell + 0.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("cardinal lattice", "cells " + cells + ", empty " + empty + ", pillars " + (cardinal.PillarsResolved - pillars0),
                        empty >= 1 && empty <= Mathf.CeilToInt(cells * 0.25f) && cardinal.PillarsResolved - pillars0 == cells - empty);
                    int rows0 = cardinal.RowsFallen;
                    bool marched = cardinal.ServerDebugProcession();
                    for (float t = 0f; t < CardinalBrain.RowsMax * CardinalBrain.RowEvery + CardinalBrain.RowTell + 0.6f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("cardinal procession", "began " + marched + ", rows " + cardinal.LastProcessionRows + ", fallen " + (cardinal.RowsFallen - rows0),
                        marched && cardinal.LastProcessionRows >= 1 && cardinal.RowsFallen - rows0 == cardinal.LastProcessionRows);
                    int tolls0 = cardinal.TollsRung;
                    bool pealed = cardinal.ServerDebugPeal();
                    for (float t = 0f; t < CardinalBrain.PealTell + 2f * CardinalBrain.PealGap + 0.6f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("cardinal peal", "began " + pealed + ", tolls " + (cardinal.TollsRung - tolls0), pealed && cardinal.TollsRung - tolls0 >= CardinalBrain.PealTolls);
                    int waves0 = cardinal.RoseWaves;
                    cardinal.ServerDebugRose();
                    for (float t = 0f; t < 5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("cardinal rose", "waves " + (cardinal.RoseWaves - waves0), cardinal.RoseWaves - waves0 >= 2);
                    int descents0 = cardinal.HolyDescents, punish0 = cardinal.PunishesOpened;
                    bool descended = cardinal.ServerDebugDescent();
                    for (float t = 0f; t < 3f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("cardinal descent", "began " + descended + ", descents " + (cardinal.HolyDescents - descents0) + ", punishes " + (cardinal.PunishesOpened - punish0),
                        descended && cardinal.HolyDescents == descents0 + 1 && cardinal.PunishesOpened > punish0);
                }
                if (boss is GravewardenBrain gw)
                {
                    FaceBoss(local, boss);
                    int c0 = gw.ShieldCharges;
                    bool charged = gw.ServerDebugCharge();
                    yield return null;
                    bool charging = gw.Charging;
                    for (float t = 0f; t < 3.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("gravewarden charge", "began " + charged + ", charging " + charging + ", charges " + (gw.ShieldCharges - c0) + ", still charging " + gw.Charging, charged && charging && gw.ShieldCharges == c0 + 1 && !gw.Charging);
                    int r0 = gw.RendFans;
                    bool rent = gw.ServerDebugRend();
                    for (float t = 0f; t < 2.2f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("gravewarden rend", "began " + rent + ", fans " + (gw.RendFans - r0), rent && gw.RendFans == r0 + 2);
                    for (float t = 0f; t < 1f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int d0 = gw.DoorCrosses, p0 = gw.PatternsStarted;
                    gw.ServerDebugDoorCross();
                    yield return null;
                    Log("gravewarden door cross", "crosses " + (gw.DoorCrosses - d0) + ", patterns " + (gw.PatternsStarted - p0) + " running " + gw.PatternsRunning, gw.DoorCrosses == d0 + 1 && gw.PatternsStarted > p0 && gw.PatternsRunning >= 1);
                    for (float t = 0f; t < GravewardenBrain.CrossDuration + 1f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int e0 = gw.Exhales;
                    p0 = gw.PatternsStarted;
                    gw.ServerDebugExhale();
                    yield return null;
                    Log("gravewarden exhale", "exhales " + (gw.Exhales - e0) + ", patterns " + (gw.PatternsStarted - p0) + ", punished " + gw.Punished, gw.Exhales == e0 + 1 && gw.PatternsStarted >= p0 + 2 && gw.Punished);
                    for (float t = 0f; t < 4f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                }
                if (boss is TideLichBrain lich)
                {
                    int fans0 = lich.TidalFanBursts;
                    lich.ServerDebugTidalFan();
                    for (float t = 0f; t < 1.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("tide lich fan", "bursts " + (lich.TidalFanBursts - fans0), lich.TidalFanBursts > fans0);
                    int m0 = lich.Maelstroms, p0 = lich.PatternsStarted;
                    lich.ServerDebugMaelstrom();
                    for (float t = 0f; t < 1f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("tide lich maelstrom", "maelstroms " + (lich.Maelstroms - m0) + ", patterns " + (lich.PatternsStarted - p0), lich.Maelstroms == m0 + 1 && lich.PatternsStarted > p0);
                    for (float t = 0f; t < 6f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int s0 = lich.ArenaShiftsCast, f0 = lich.FloodsRisen;
                    lich.ServerDebugFloods();
                    for (float t = 0f; t < 11.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("tide lich floods", "shifts " + (lich.ArenaShiftsCast - s0) + ", floods " + (lich.FloodsRisen - f0), lich.ArenaShiftsCast - s0 >= 2 && lich.FloodsRisen - f0 >= 4);
                    for (float t = 0f; t < 3f && lich.Immune; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int e0 = lich.Ebbs;
                    for (float t = 0f; t < 6f && lich.Ebbs == e0; t += 0.1f)
                    {
                        motor.Teleport(boss.transform.position + boss.transform.forward * 1.5f, local.transform.rotation);
                        hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f);
                    }
                    if (lich.Ebbs == e0) lich.ServerDebugEbb();
                    for (float t = 0f; t < 1f && !lich.Punished; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("tide lich ebb", "ebbs " + (lich.Ebbs - e0) + ", punished " + lich.Punished, lich.Ebbs > e0 && lich.Punished);
                    motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
                    bool tide = lich.ServerDebugLastTide();
                    Log("tide lich last tide", "began " + tide + ", whirls " + lich.LastTideWhirls, tide && lich.LastTide && lich.LastTideWhirls >= 1);
                }
                if (boss is UnsungBrain unsung)
                {
                    for (int e = 0; e < 4; e++)
                    {
                        unsung.ServerDebugEcho(e);
                        yield return new WaitForSeconds(0.8f);
                        FaceBoss(local, boss);
                        yield return Shot(dir, "boss" + (depth + 1) + "_echo" + e);
                        for (int k = 0; k < 10; k++) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                    }
                    Log("unsung echoes", "sung " + unsung.EchoesSung, unsung.EchoesSung >= 4);

                    unsung.ServerDebugEclipse();
                    for (float t = 0f; t < 2f && unsung.DawnPools.Count == 0; t += 0.1f) yield return new WaitForSeconds(0.1f);
                    int fallen = unsung.EclipsesFallen, dirges0 = unsung.DirgeRings;
                    if (unsung.DawnPools.Count > 0) motor.Teleport(unsung.DawnPools[0] + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "boss" + (depth + 1) + "_dawn");
                    hp.ServerSetFraction(1f);
                    float before = hp.Current.Value;
                    for (float t = 0f; t < UnsungBrain.EclipseWarning + 1f && unsung.EclipsesFallen == fallen; t += 0.1f) yield return new WaitForSeconds(0.1f);
                    float safeLoss = before - hp.Current.Value;
                    Log("unsung eclipse", "pools " + unsung.DawnPools.Count + ", fell " + (unsung.EclipsesFallen > fallen) + ", lost in the light " + safeLoss.ToString("F0"), unsung.DawnPools.Count >= 2 && unsung.EclipsesFallen > fallen);
                    float gapErr = 180f;
                    if (unsung.DawnPools.Count > 0)
                    {
                        var pool = unsung.DawnPools[0];
                        foreach (var dp in unsung.DawnPools) if ((dp - local.transform.position).sqrMagnitude < (pool - local.transform.position).sqrMagnitude) pool = dp;
                        var toPool = pool - unsung.LastDirgeOrigin;
                        toPool.y = 0f;
                        gapErr = Mathf.Abs(Mathf.DeltaAngle(unsung.LastRingGap, Mathf.Atan2(toPool.x, toPool.z) * Mathf.Rad2Deg));
                    }
                    Log("unsung dawn gap", "rings " + (unsung.DirgeRings - dirges0) + ", gap error " + gapErr.ToString("F1"), unsung.DirgeRings > dirges0 && gapErr <= 10f);
                    motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
                }

                var bh = boss.GetComponent<Health>();
                motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
                for (int g = 0; g < boss.GateCount; g++)
                {
                    for (int k = 0; k < 60 && !boss.IsDead && boss.CurrentStance == BossBrain.Stance.Normal; k++)
                    {
                        bh.ServerDamage(bh.Max.Value * 0.05f, boss.transform.position - boss.transform.forward * 3f);
                        hp.ServerSetFraction(1f);
                        yield return new WaitForSeconds(0.12f);
                    }
                    var stance = boss.CurrentStance;
                    Log("boss phase " + boss.DisplayName + " #" + (g + 1), stance + " '" + boss.PhaseName.Value + "' at " + Mathf.RoundToInt(bh.Fraction * 100f) + "%", stance != BossBrain.Stance.Normal);
                    yield return new WaitForSeconds(0.9f);
                    FaceBoss(local, boss);
                    yield return Shot(dir, "boss" + (depth + 1) + "_phase" + (g + 1));
                    string phaseName = boss.PhaseName.Value.ToString();
                    if (stance == BossBrain.Stance.Transition)
                    {
                        for (float t = 0f; t < 5f && boss.Immune; t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        stance = boss.CurrentStance;
                        int wantForm = FormAfter(phaseName);
                        if (wantForm > 0) Log("boss form " + phaseName, "form " + boss.Form.Value, boss.Form.Value == wantForm);
                        yield return PhaseChecks(boss, phaseName, local, motor, at);
                    }
                    if (stance == BossBrain.Stance.Invulnerable)
                    {
                        int wards = boss.WardsLeft.Value;
                        yield return new WaitForSeconds(1.5f);
                        FaceBoss(local, boss);
                        yield return Shot(dir, "boss" + (depth + 1) + "_phase" + (g + 1) + "_warded");
                        foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                            if (!(e is BossBrain) && !e.IsDead) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                        for (float t = 0f; t < 3f && boss.Immune; t += 0.2f) yield return new WaitForSeconds(0.2f);
                        Log("boss ward " + boss.DisplayName, wards + " wards killed, immune after: " + boss.Immune, wards > 0 && !boss.Immune);
                    }
                    else if (stance == BossBrain.Stance.Survival)
                    {
                        for (int k = 0; k < 20; k++) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        FaceBoss(local, boss);
                        yield return Shot(dir, "boss" + (depth + 1) + "_phase" + (g + 1) + "_survive");
                        for (float t = 0f; t < 16f && boss.Immune; t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        Log("boss survival " + boss.DisplayName, "ended, immune after: " + boss.Immune, !boss.Immune);
                        if (boss is HollowKingBrain audience && phaseName == "Audience")
                            Log("king audience", "decrees " + audience.DecreesCast + ", cover " + audience.CoverStanding + ", crowns " + audience.CrownsOfBlades, audience.DecreesCast >= 3 && audience.CoverStanding == 3 && audience.CrownsOfBlades >= 1);
                    }
                    for (float t = 0f; t < 4f && boss.Immune; t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                }
            }

            Debug.Log("[Smoke] boss test done");
            Application.Quit(0);
        }

        private static int FormAfter(string phase) => phase switch
        {
            "The Last Morning" => 2,
            "Marrow Unbound" or "Last Stand" or "Drowned in Full" or "The Tide Turns" or "Banner of the Throne" or "The Last Crown" or "Crescendo" or "Last Rites" or "The Belly Opens" or "Echoes" => 1,
            _ => 0,
        };

        private static IEnumerator PhaseChecks(BossBrain boss, string phase, NetworkPlayer local, FirstPersonMotor motor, Vector3 at)
        {
            var hp = local.GetComponent<Health>();
            if (boss is GravewardenBrain gw && phase == "Last Stand")
            {
                Log("gravewarden shield thrown", "form " + gw.Form.Value + ", thrown " + gw.ShieldThrown + ", guard " + gw.GuardUp.Value, gw.Form.Value == 1 && gw.ShieldThrown && !gw.GuardUp.Value);
                var rushFrom = boss.transform.position + Flat3(boss.transform.forward).normalized * 8f;
                if (UnityEngine.AI.NavMesh.SamplePosition(rushFrom, out var rh, 3f, UnityEngine.AI.NavMesh.AllAreas)) rushFrom = rh.position;
                motor.Teleport(rushFrom + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(boss.transform.position - rushFrom)));
                yield return new WaitForSeconds(0.2f);
                int g0 = gw.GraveRushes, p0 = gw.PunishesOpened;
                bool rushed = gw.ServerDebugRush();
                bool counted = gw.GraveRushes == g0 + 1;
                for (float t = 0f; t < 2.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("gravewarden rush", "began " + rushed + ", counted " + counted + ", punishes " + (gw.PunishesOpened - p0), rushed && counted && gw.PunishesOpened > p0);
                motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
            }
            if (boss is CardinalBrain cardinal && phase == "Last Rites")
                Log("cardinal last rites", "form " + cardinal.Form.Value + ", shifts " + cardinal.ArenaShiftsCast, cardinal.Form.Value == 1 && cardinal.ArenaShiftsCast >= 1);
            if (boss is HollowKingBrain king && phase == "The Last Crown")
            {
                bool crowned = king.Form.Value == 1 && king.PatternsRunning >= 1;
                for (float t = 0f; t < 2f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("king last crown", "form " + king.Form.Value + ", patterns " + king.PatternsRunning + ", halo arms " + king.HaloArms, crowned && king.HaloArms >= 3);
            }
            if (boss is WardenBrain aldous && aldous.Act == 2 && phase == "Phalanx")
            {
                for (float t = 0f; t < 4f && aldous.RoyalLances == 0; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("aldous phalanx", "royal lances " + aldous.RoyalLances + ", immune " + aldous.Immune, aldous.RoyalLances >= 1 && !aldous.Immune);
            }
            if (boss is WardenBrain marrow && marrow.Act == 0 && phase == "Marrow Unbound")
            {
                int hw = marrow.HammerWaves;
                marrow.ServerDebugShards();
                Log("marrowgut hammer wave", "waves " + (marrow.HammerWaves - hw), marrow.HammerWaves > hw);
                var far = boss.transform.position + Flat3(local.transform.position - boss.transform.position).normalized * 10f;
                if (UnityEngine.AI.NavMesh.SamplePosition(far, out var fh, 3f, UnityEngine.AI.NavMesh.AllAreas)) far = fh.position;
                motor.Teleport(far + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(boss.transform.position - far)));
                int d0 = marrow.ColossusDrops;
                marrow.ServerDebugDrop();
                for (float t = 0f; t < 2.2f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("marrowgut drop", "drops " + (marrow.ColossusDrops - d0), marrow.ColossusDrops > d0);
                motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
            }
            if (boss is WardenBrain choir && choir.Act == 3 && phase == "The Second Choir")
            {
                for (float t = 0f; t < WardenBrain.ChoirSecondCast + 3f && (choir.ChoirVoices == 0 || choir.PatternsRunning < choir.ChoirVoices); t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                int voices = choir.ChoirVoices, running = choir.PatternsRunning;
                choir.ServerDebugChoirVoice();
                yield return new WaitForSeconds(0.4f);
                Log("choir voices", "voices " + voices + ", patterns " + running + " -> " + choir.PatternsRunning, voices >= 3 && running >= 3 && choir.PatternsRunning == running - 1 && choir.ChoirVoices == voices - 1);
                int landed = choir.ChoirHymnsLanded;
                choir.ServerDebugSecond();
                for (float t = 0f; t < 6f && choir.ChoirHymnsLanded == landed; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("choir beat", "beat " + choir.ChoirBeat.ToString("F2") + ", error " + choir.ChoirLastBeatError.ToString("F3"), choir.ChoirHymnsLanded > landed && choir.ChoirLastBeatError >= 0f && choir.ChoirLastBeatError <= 0.05f);
            }
            if (boss is WardenBrain solo && solo.Act == 3 && phase == "Crescendo")
            {
                Log("choir crescendo", "form " + solo.Form.Value + ", voices " + solo.ChoirVoices, solo.Form.Value == 1 && solo.ChoirVoices == 0);
                int rings = solo.ChoirRequiemRings;
                for (float t = 0f; t < 4f && solo.ChoirRequiemRings == rings; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("choir requiem", "rings " + (solo.ChoirRequiemRings - rings), solo.ChoirRequiemRings > rings);
            }
        }

        private static void FaceBoss(NetworkPlayer local, BossBrain boss)
        {
            var look = boss.transform.position - local.transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.1f) local.transform.rotation = Quaternion.LookRotation(look);
        }
    }
}
