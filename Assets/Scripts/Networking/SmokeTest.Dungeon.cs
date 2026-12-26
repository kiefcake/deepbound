using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Progression;
using Deepbound.Player;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private void CheckTripWires()
        {
            Log("trip wires", "low: walk trips " + DungeonDirector.TripsWire(false, 0f, false) + ", jump clears " + !DungeonDirector.TripsWire(false, 0.6f, false)
                + "; high: standing trips " + DungeonDirector.TripsWire(true, 0f, false) + ", crouched clears " + !DungeonDirector.TripsWire(true, 0f, true) + ", crouch fits " + (Player.FirstPersonMotor.CrouchHeight < DungeonLayout.TripHighHeight),
                DungeonDirector.TripsWire(false, 0f, false) && !DungeonDirector.TripsWire(false, 0.6f, false) && DungeonDirector.TripsWire(true, 0f, false) && !DungeonDirector.TripsWire(true, 0f, true) && Player.FirstPersonMotor.CrouchHeight < DungeonLayout.TripHighHeight);
        }

        private void CheckTrapBeat()
        {
            climbs = true;
            for (int d = 1; d < DungeonDirector.FloorsPerRun; d++) if (SpikeTrap.HiddenChance(d) < SpikeTrap.HiddenChance(d - 1)) climbs = false;
            Log("trap beat", "vents dark " + (FlameJet.Period - FlameJet.Burn).ToString("F1") + " s, warned " + FlameJet.Warn + " s, plates rearm " + SpikeTrap.Rearm + " s", FlameJet.Period - FlameJet.Burn >= 0.8f && FlameJet.Period - FlameJet.Burn <= 1.2f && SpikeTrap.Rearm + SpikeTrap.Delay > SpikeTrap.ImpaleSeconds);
        }

        private void CheckTrapNumbers()
        {
            Log("trap numbers", "hidden plates " + SpikeTrap.HiddenChance(0).ToString("F2") + " on floor 1, " + SpikeTrap.HiddenChance(DungeonDirector.FloorsPerRun - 1).ToString("F2") + " on the last; a 100 bite is " + DungeonDirector.TrapHurt(100f).ToString("F0") + " on " + Difficulty.Level.Name,
                SpikeTrap.HiddenChance(0) <= 0f && SpikeTrap.HiddenChance(1) <= 0f && climbs && SpikeTrap.HiddenChance(DungeonDirector.FloorsPerRun - 1) <= 1f && SpikeTrap.HiddenChance(DungeonDirector.FloorsPerRun - 1) > 0.3f
                && Mathf.Approximately(DungeonDirector.TrapHurt(100f), 100f * Difficulty.Level.Damage));
        }

        private void CheckDoorsPassable()
        {
            var doorPath = new UnityEngine.AI.NavMeshPath();
            var closedGates = FindObjectsByType<Portcullis>(FindObjectsSortMode.None).Where(g => g.Closed.Value).Select(g => g.transform.position).ToList();
            var doorsAll = FindObjectsByType<SwingDoor>(FindObjectsSortMode.None).Where(d => !closedGates.Any(g => (g - d.transform.position).sqrMagnitude < 4f * 4f)).ToArray();
            int doorsThrough = 0;
            foreach (var d in doorsAll)
            {
                var roomSide = layout.RoomAt(d.transform.position, 1.5f);
                var inward = roomSide != null ? Vector3.ProjectOnPlane(roomSide.Center - d.transform.position, Vector3.up).normalized : d.transform.forward;
                if (UnityEngine.AI.NavMesh.SamplePosition(d.transform.position + inward * 2f, out var ah, 1.5f, UnityEngine.AI.NavMesh.AllAreas)
                    && UnityEngine.AI.NavMesh.SamplePosition(d.transform.position - inward * 2.2f, out var bh2, 1.5f, UnityEngine.AI.NavMesh.AllAreas)
                    && UnityEngine.AI.NavMesh.CalculatePath(ah.position, bh2.position, UnityEngine.AI.NavMesh.AllAreas, doorPath)
                    && doorPath.status == UnityEngine.AI.NavMeshPathStatus.PathComplete && doorPath.corners.Length > 0 && PathLength(doorPath) < 12f) doorsThrough++;
                else Debug.Log("[Smoke] door not passable at " + d.transform.position + " room " + (roomSide != null ? roomSide.Id + " " + roomSide.Feature + (roomSide.AnnexHost != null ? " annex" : "") + (roomSide.Under ? " under" : "") : "none"));
            }
            Log("doors passable", doorsThrough + " / " + doorsAll.Length + " doorways walkable straight through", doorsThrough == doorsAll.Length);
        }

        private void CheckChestsClear()
        {
            int stuck = 0;
            string stuckAt = "";
            foreach (var ch in FindObjectsByType<Chest>(FindObjectsSortMode.None))
            {
                var hitsC = Physics.OverlapBox(ch.transform.position + Vector3.up * 0.6f, new Vector3(0.5f, 0.38f, 0.32f), ch.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
                var blocker = hitsC.FirstOrDefault(c => !c.transform.IsChildOf(ch.transform) && c.GetComponentInParent<Health>() == null && c.GetComponentInParent<Interactable>() == null && c.GetComponentInParent<CharacterController>() == null);
                if (blocker == null) continue;
                stuck++;
                stuckAt += " " + blocker.name + " @" + ch.transform.position.ToString("F1");
            }
            Log("chests clear", stuck + " chest(s) overlapping walls or props" + stuckAt, stuck == 0);
        }

        private void CheckDungeonObjects()
        {
            int sideRooms = layout.Rooms.Count(r => r.Kind == RoomKind.Side && !r.Special);
            chests = FindObjectsByType<Chest>(FindObjectsSortMode.None);
            int urns = FindObjectsByType<Breakable>(FindObjectsSortMode.None).Count(b => b.Type.Value == Breakable.Kind.Urn);
            Log("dungeon objects", chests.Length + " chests for " + sideRooms + " side rooms, " + urns + " urns, " +
                FindObjectsByType<SpikeTrap>(FindObjectsSortMode.None).Length + " traps", chests.Length == sideRooms + DungeonDirector.Instance.VaultChestCount + layout.Rooms.Sum(r => r.Holes.Count(hh => !hh.Breach && !hh.Lever)) - CacheDraughts(layout) + 2 * layout.Rooms.Count(r => r.Cellar) + layout.Rooms.Count(r => r.Feature == RoomFeature.Belfry && r.FeatureSpots.Count > 0)
                + layout.Rooms.Where(r => r.Feature == RoomFeature.Descent && r.FeatureSpots.Count >= 3).Sum(r => DungeonDirector.Act(layout.Depth) >= DungeonDirector.DescentDeepChestAct ? 3 : 2) + layout.Rooms.Count(r => r.AnnexHost != null && r.FeatureSpots.Count > 0) && urns > 0);
        }

        private IEnumerator CheckPowderBarrel()
        {
            var barrel = FindObjectsByType<Breakable>(FindObjectsSortMode.None).FirstOrDefault(b => b.Type.Value == Breakable.Kind.PowderBarrel);
            if (barrel != null)
            {
                barrel.GetComponent<Health>().ServerDamage(100f, barrel.transform.position);
                yield return new WaitForSeconds(1.2f);
                Log("powder barrel", "exploded and gone: " + (barrel == null), barrel == null);
            }
        }

        private IEnumerator CheckSecretWallMelee()
        {
            walls = FindObjectsByType<CrackedWall>(FindObjectsSortMode.None);
            secret = walls.FirstOrDefault(w => !w.Breach.Value);
            breachWalls = walls.Count(w => w.Breach.Value);
            hadSecret = secret != null;
            if (secret != null)
            {
                var sh = secret.GetComponent<Health>();
                var st = secret.transform;
                int landed = 0;

                {
                    var eye = st.position - st.forward * 1.8f + Vector3.up * 1.5f;
                    bool inArc = CombatQuery.Arc(eye, st.forward, KnightKit.SwingRange, KnightKit.SwingArc, Team.Enemies).Contains(sh);
                    float hp0 = sh.Current.Value;
                    sh.Tag("Swing").ServerDamage(10f, eye, local.NetworkObjectId);
                    float hp1 = sh.Current.Value;
                    sh.Tag("Blast").ServerDamage(10f, eye, local.NetworkObjectId);
                    float hp2 = sh.Current.Value;
                    Log("secret wall melee", $"in a sword arc from the front {inArc}, hit {hp0:F0} -> {hp1:F0}, blast {hp1:F0} -> {hp2:F0}", inArc && hp1 < hp0 && hp1 - hp2 > (hp0 - hp1) * 1.5f);

                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (!(e is BossBrain) && !e.IsDead && Vector3.Distance(e.transform.position, st.position) < 30f) e.GetComponent<Health>().ServerDamage(1e6f, st.position);
                    sh.ServerSetFraction(1f);
                    yield return new WaitForSeconds(0.2f);
                    var castFrom = st.position - st.forward * 3f + Vector3.up * 1.5f;
                    float hp3 = sh.Current.Value;
                    local.GetComponent<MageKit>().ServerStorm(castFrom, (sh.Center - castFrom).normalized);
                    float hp4 = sh.Current.Value;
                    Log("storm hits props", $"secret wall {hp3:F0} -> {hp4:F0}", hp4 < hp3);
                    sh.ServerSetFraction(1f);
                    yield return new WaitForSeconds(0.2f);
                }

                var aims = new[] { new Vector2(0f, 1.4f), new Vector2(-0.95f, 0.55f), new Vector2(0.95f, 0.55f), new Vector2(-0.95f, 2.55f), new Vector2(0.95f, 2.55f) };
                foreach (var aimAt in aims)
                {
                    float before = sh.Current.Value;
                    var target = st.position + st.right * aimAt.x + Vector3.up * aimAt.y;

                    var from = target - st.forward * 2.2f;
                    string first = Physics.Raycast(from, (target - from).normalized, out var fh, 8f, ~0, QueryTriggerInteraction.Ignore) ? fh.collider.name + "@" + fh.distance.ToString("F1") : "nothing";

                    bool foeInWay = fh.collider != null && fh.collider.GetComponentInParent<Health>() is Health fhh && fhh.Team == Team.Enemies && fhh != sh;

                    bool propInWay = fh.collider != null && !fh.collider.transform.IsChildOf(st) && fh.distance < Vector3.Distance(from, target) - 0.4f;
                    Arrows.ServerFire(from, target - from, 5f, Team.Enemies, local.NetworkObjectId, 21f, null, false, 12f);
                    float flown = 0f;
                    while (flown < 1.5f && secret != null && secret.IsSpawned && sh.Current.Value >= before) { yield return null; flown += Time.deltaTime; }

                    if (secret == null || !secret.IsSpawned || sh.Current.Value < before || first.StartsWith("Breakable") || foeInWay || propInWay) landed++;
                    else Debug.Log("[Smoke] wall shot missed at " + aimAt + " after " + flown.ToString("F1") + " s, first thing on the line: " + first);

                    if (secret == null || !secret.IsSpawned || sh.Current.Value <= 0f) { landed = aims.Length; break; }
                }
                Log("secret wall takes shots", landed + " of " + aims.Length + " shots landed (hp " + sh.Current.Value.ToString("F0") + ")", landed == aims.Length);
                if (secret != null && secret.IsSpawned) sh.ServerDamage(1000f, secret.transform.position - secret.transform.forward, local.NetworkObjectId);
                yield return new WaitForSeconds(0.3f);
            }
        }

        private void CheckSecretWall()
        {
            bool secretGone = hadSecret && (secret == null || !secret.IsSpawned);
            Log("secret wall", walls.Length + " hollow walls (" + breachWalls + " breaches), secret broken: " + secretGone,
                walls.Length >= 1 && (secretGone || !hadSecret) && (hadSecret || breachWalls >= 1));
        }

        private IEnumerator CheckWallBreach()
        {
            var bw = DungeonDirector.Instance.BreachCount > 0 ? DungeonDirector.Instance.BreachWall(0) : null;
            if (bw != null)
            {
                int enemiesBefore = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Count(e => !e.IsDead);
                var bwFrom = bw.transform.position - bw.transform.forward * 5f + Vector3.up * 0.1f;
                local.GetComponent<FirstPersonMotor>().Teleport(bwFrom, Quaternion.LookRotation(bw.transform.forward));
                DungeonDirector.Instance.ServerDebugTriggerBreach(0);
                yield return new WaitForSeconds(2.4f);
                int enemiesAfter = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Count(e => !e.IsDead);
                Log("wall breach", "enemies " + enemiesBefore + " -> " + enemiesAfter, enemiesAfter > enemiesBefore);

                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (!(e is BossBrain) && Vector3.Distance(e.transform.position, bwFrom) < 30f) e.GetComponent<Health>().ServerDamage(1e6f, bwFrom);
                foreach (var pl in PlayerLife.All)
                {
                    if (pl.Downed.Value) pl.ServerRevive(1f);
                    pl.Health.ServerSetFraction(1f);
                }
                yield return new WaitForSeconds(0.2f);
            }
        }

        private IEnumerator CheckWheelOfFate()
        {
            var wheelT = FindObjectsByType<FateWheel>(FindObjectsSortMode.None).FirstOrDefault(
                w => DungeonDirector.Instance.AmbushRoom == null || !DungeonDirector.Instance.AmbushRoom.Contains(w.transform.position, 2f));
            if (wheelT != null)
            {
                fm2.Teleport(wheelT.transform.position + wheelT.transform.forward * 2f + Vector3.up * 0.1f, Quaternion.LookRotation(-wheelT.transform.forward));
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (!(e is BossBrain) && Vector3.Distance(e.transform.position, wheelT.transform.position) < 14f) e.GetComponent<Health>().ServerDamage(1e6f, wheelT.transform.position);
                yield return new WaitForSeconds(0.3f);
                wheelT.UseRpc(local.NetworkObject);

                for (int w = 0; w < 6; w++)
                {
                    yield return new WaitForSeconds(0.5f);
                    foreach (var pl in PlayerLife.All) if (pl != null && !pl.Downed.Value) pl.Health.ServerSetFraction(1f);
                }
                Log("wheel of fate", "fate " + wheelT.LastFate + ", spun " + wheelT.Spun.Value + ", prompt now " + (wheelT.Prompt(local.GetComponent<PlayerProgress>()) ?? "none"), wheelT.Spun.Value || wheelT.LastFate == FateWheel.Fate.Again);

                {
                    var wp = local.GetComponent<PlayerProgress>();
                    var wf = local.GetComponent<Flasks>();
                    var wu = local.GetComponent<Ultimates>();
                    int hp0 = wf.Count(Flasks.Kind.Health);
                    wu.Charge.Value = 0f;
                    wheelT.ServerDebugFate(FateWheel.Fate.Apothecary, wp);
                    yield return new WaitForSeconds(FateWheel.SpinSecondsPublic + 0.5f);
                    wheelT.ServerDebugFate(FateWheel.Fate.Fury, wp);
                    yield return new WaitForSeconds(FateWheel.SpinSecondsPublic + 0.5f);
                    wheelT.ServerDebugFate(FateWheel.Fate.Foresight, wp);
                    yield return new WaitForSeconds(FateWheel.SpinSecondsPublic + 0.5f);
                    bool potion = wf.Count(Flasks.Kind.Health) == Mathf.Min(Flasks.Max, hp0 + 1);
                    Log("wheel fates", FateWheel.FateCount + " fates; apothecary potion " + potion + ", fury charge " + wu.Charge.Value + ", foresight map " + wp.MapRevealed.Value,
                        FateWheel.FateCount >= 16 && potion && wu.Ready && wp.MapRevealed.Value);
                    wp.MapRevealed.Value = false;
                    wu.Charge.Value = 0f;
                }
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (!(e is BossBrain) && Vector3.Distance(e.transform.position, wheelT.transform.position) < 8f) e.GetComponent<Health>().ServerDamage(1e6f, wheelT.transform.position);
                foreach (var pl in PlayerLife.All) { if (pl.Downed.Value) pl.ServerRevive(1f); pl.Health.ServerSetFraction(1f); }
            }
        }

        private void CheckFeatureRooms()
        {
            Log("feature rooms", features, layout.Rooms.Any(r => r.Feature == RoomFeature.GreatHall) && layout.Rooms.Any(r => r.Feature == RoomFeature.Chasm));
        }

        private void CheckNewRooms()
        {
            int lib = 0, pyre = 0, gaunt = 0, badSpawns = 0;
            for (int sd = 1; sd <= 40; sd++)
            {
                var gl = DungeonLayout.Generate(sd * 7919, 2 + sd % 6);
                foreach (var r in gl.Rooms)
                {
                    if (r.Feature == RoomFeature.Library) { lib++; foreach (var sp in r.EnemySpawns) if (DungeonLayout.LibraryShelves(r).Exists(q => q.Contains(new Vector2(sp.x, sp.z)))) badSpawns++; }
                    if (r.Feature == RoomFeature.Pyre) pyre++;
                    if (r.Feature == RoomFeature.Gauntlet) gaunt++;
                }
            }
            Log("new rooms", "over 40 seeds: library " + lib + ", pyre " + pyre + ", gauntlet " + gaunt + ", spawns in shelves " + badSpawns, lib > 0 && pyre > 0 && gaunt > 0 && badSpawns == 0);
        }

        private void CheckPeddlerRoomsPeaceful()
        {
            int peddlers = 0, hostile = 0;
            for (int sd = 1; sd <= 40; sd++)
            {
                var gl = DungeonLayout.Generate(sd * 104729, 2 + sd % 6);
                foreach (var r in gl.Rooms) if (r.Peaceful) { peddlers++; if (r.EnemySpawns.Count > 0) hostile++; }
            }
            Log("peddler rooms peaceful", peddlers + " peddler rooms over 40 seeds, " + hostile + " with enemies", peddlers > 0 && hostile == 0);
        }

        private void CheckSpecialRooms()
        {
            int cru = 0, tre = 0, beg = 0, pro = 0, arm = 0, mir = 0, ter = 0, zig = 0, oat = 0, dark = 0, wat = 0, chi = 0, dra = 0, specialHostile = 0;
            for (int sd = 1; sd <= 80; sd++)
            {
                var gl = DungeonLayout.Generate(sd * 15485863, 1 + sd % 8);
                foreach (var r in gl.Rooms)
                {
                    switch (r.Feature)
                    {
                        case RoomFeature.Treasury: tre++; break;
                        case RoomFeature.Beggar: beg++; break;
                        case RoomFeature.Proving: pro++; break;
                        case RoomFeature.Armoury: arm++; break;
                        case RoomFeature.Crucible: cru++; break;
                        case RoomFeature.Mirror: mir++; break;
                        case RoomFeature.Terrace: ter++; break;
                        case RoomFeature.Ziggurat: zig++; break;
                        case RoomFeature.Oath: oat++; break;
                        case RoomFeature.Statues: wat++; break;
                        case RoomFeature.Chimes: chi++; break;
                        case RoomFeature.Draught: dra++; break;
                        case RoomFeature.Lightless: dark++; break;
                    }
                    if (r.Special && r.Feature != RoomFeature.Treasury && r.EnemySpawns.Count > 0) specialHostile++;
                }
            }
            Log("special rooms", "over 80 seeds: treasury " + tre + ", beggar " + beg + ", proving " + pro + ", armoury " + arm + ", mirror " + mir + ", terrace " + ter + ", ziggurat " + zig + ", oath " + oat + ", lightless " + dark + ", watchers " + wat + ", chimes " + chi + ", draught " + dra + ", crucible " + cru + "; special rooms with enemies " + specialHostile,
                tre > 0 && beg > 0 && pro > 0 && arm > 0 && mir > 0 && ter > 0 && zig > 0 && oat > 0 && dark > 0 && wat > 0 && chi > 0 && dra > 0 && cru > 0 && specialHostile == 0);
        }

        private IEnumerator CheckTreasuryPedestals()
        {
            sp = local.GetComponent<PlayerProgress>();
            dd = DungeonDirector.Instance;
            near = local.transform.position + local.transform.forward * 1.5f;
            int relicsBefore = sp.RelicCount;
            Relic offered = Relic.FrostCharm;
            for (int t = 0; t < 40; t++) { var r = Relics.Random(); if (!sp.HasRelic(r)) { offered = r; break; } }
            ped = dd.ServerDebugShrine(SideShrine.Kind.Pedestal, near, (int)offered);
            ped2 = dd.ServerDebugShrine(SideShrine.Kind.Pedestal, near + Vector3.right * 2f, (int)Relic.FrostCharm);
            yield return new WaitForSeconds(0.2f);
            ped.ServerDebugUse(sp);
            int afterOne = sp.RelicCount;
            ped2.ServerDebugUse(sp);
            yield return new WaitForSeconds(0.1f);
            Log("treasury pedestals", "relics " + relicsBefore + " -> " + afterOne + " -> " + sp.RelicCount + " (one each)", afterOne == relicsBefore + 1 && sp.RelicCount == afterOne);
        }

        private IEnumerator CheckArmouryWhetstone()
        {
            int lvl0 = sp.WeaponLevel.Value;
            whet = dd.ServerDebugShrine(SideShrine.Kind.Whetstone, near + Vector3.left * 2f);
            yield return new WaitForSeconds(0.1f);
            int emb0 = sp.Embers.Value;
            whet.ServerDebugUse(sp);
            yield return new WaitForSeconds(0.1f);
            Log("armoury whetstone", "weapon +" + lvl0 + " -> +" + sp.WeaponLevel.Value + ", embers " + emb0 + " -> " + sp.Embers.Value, sp.WeaponLevel.Value == lvl0 + 1 || sp.Embers.Value > emb0);
        }

        private void CheckDarkMirror()
        {
            Log("dark mirror", "max hp " + max0.ToString("F0") + " -> " + maxCursed.ToString("F0") + " cursed (" + maxClean.ToString("F0") + " without the curse), cursed " + wasCursed, wasCursed && maxCursed < maxClean * 0.9f);
        }

        private IEnumerator CheckBeggar()
        {
            beggar = dd.ServerDebugShrine(SideShrine.Kind.Beggar, near + Vector3.right * 4f);
            yield return new WaitForSeconds(0.1f);
            sp.ServerAddGold(2000);
            int gives = 0;
            while (!beggar.Spent.Value && gives < 20) { beggar.ServerDebugUse(sp); gives++; }
            Log("beggar", "paid out after " + gives + " coins, spent " + beggar.Spent.Value, beggar.Spent.Value);
        }

        private IEnumerator CheckBeggarBlownUp()
        {
            poor = dd.ServerDebugShrine(SideShrine.Kind.Beggar, near + Vector3.right * 9f);
            yield return new WaitForSeconds(0.1f);
            poor.Coins.Value = 2;
            int hoard = poor.Hoard, blown0 = poor.BeggarsBlown;
            var poorKeg = dd.ServerDebugBreakable(Breakable.Kind.PowderBarrel, poor.transform.position + Vector3.right * 1.2f);
            yield return new WaitForSeconds(0.1f);
            poorKeg.ServerIgnite();
            yield return new WaitForSeconds(Breakable.FuseSeconds + 0.8f);
            Log("beggar blown up", "hoard " + hoard + ", blown " + (poor.BeggarsBlown - blown0) + ", spent " + poor.Spent.Value + ", gold dropped " + poor.HoardDropped, poor.BeggarsBlown > blown0 && poor.Spent.Value && poor.HoardDropped >= hoard - SideShrine.HoardPiles && hoard > SideShrine.HoardBase);
        }

        private IEnumerator CheckRubbleWalls()
        {
            shp.ServerHeal(shp.Max.Value);

            var rubbleAt = local.transform.position + local.transform.forward * 6f;
            rubbleAt.y = local.transform.position.y;
            var rubble = dd.ServerSpawnRubble(rubbleAt, local.transform.forward);
            yield return new WaitForSeconds(0.3f);
            if (rubble != null)
            {
                var rh = rubble.Health;
                float rubbleMax = rh.Max.Value;
                bool carved = rubble.GetComponent<UnityEngine.AI.NavMeshObstacle>() != null;
                float b0 = rh.Current.Value;
                rh.Tag("Kick").ServerDamage(10f, local.transform.position, local.NetworkObjectId);
                float kickLoss = b0 - rh.Current.Value;
                float swing = KnightKit.SwingDamage;
                float swings = rubbleMax / swing;
                rh.ServerDamage(1e6f, local.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.3f);
                bool gone = rubble == null || !rubble.IsSpawned;
                Log("rubble walls", $"health {rubbleMax:F0} = {swings:F1} Knight swings, kick took {kickLoss:F0} of 10, carved {carved}, cleared {gone}",
                    swings >= 3f && swings <= 5.5f && kickLoss >= 25f && carved && gone);
            }
            else Log("rubble walls", "no rubble", false);
        }

        private IEnumerator CheckCrumblingFloor()
        {
            if (urnTarget != null && !urnTarget.IsDead) urnTarget.GetComponent<Health>().ServerDamage(1e6f, urnTarget.transform.position);

            crumbleRoom = DungeonDirector.Layout.RoomAt(local.transform.position, 2f) ?? arena;
            savedPit = crumbleRoom.Pit;
            var tileAt = local.transform.position + local.transform.forward * 3f;
            crumbleRoom.Pit = new Rect(tileAt.x - CrumbleFloor.Tile / 2f, tileAt.z - CrumbleFloor.Tile / 2f, CrumbleFloor.Tile, CrumbleFloor.Tile);
            var crumble = dd.ServerDebugCrumble(crumbleRoom);
            yield return new WaitForSeconds(0.3f);
            if (crumble != null)
            {
                local.GetComponent<FirstPersonMotor>().Teleport(new Vector3(tileAt.x, crumbleRoom.Center.y + DungeonLayout.FloorY(crumbleRoom, tileAt) + 0.1f, tileAt.z), local.transform.rotation);
                bool shook = false;
                for (float w = 0f; w < 2f && crumble.FallenCount == 0; w += 0.1f)
                {
                    yield return new WaitForSeconds(0.1f);
                    shook |= crumble.Cracking.Value != 0UL;
                }
                Log("crumbling floor", $"tiles {crumble.Count}, cracked {shook}, fallen {crumble.FallenCount}, you at {local.transform.position} over {crumbleRoom.Pit}", crumble.Count == 1 && shook && crumble.FallenCount == 1);
                crumble.NetworkObject.Despawn();
            }
            else Log("crumbling floor", "no crumble floor", false);
        }

        private void CheckFloorEvent()
        {
            bool named = true;
            foreach (FloorEvent fe in System.Enum.GetValues(typeof(FloorEvent)))
                if (fe != FloorEvent.None && (DungeonDirector.EventName(fe).Length == 0 || DungeonDirector.EventText(fe).Length == 0)) named = false;
            dd.ServerDebugEvent(FloorEvent.Gilded);
            float gildX = DungeonDirector.EventGold;
            dd.ServerDebugEvent(FloorEvent.None);
            Log("floor event", "five events named " + named + ", gilded gold x" + gildX.ToString("F2") + ", back to none " + (DungeonDirector.CurrentEvent == FloorEvent.None),
                named && System.Enum.GetValues(typeof(FloorEvent)).Length == 6 && Mathf.Approximately(gildX, 1.6f) && DungeonDirector.CurrentEvent == FloorEvent.None);
        }

        private IEnumerator CheckNewFloorEvents()
        {
            var spProg = local.GetComponent<PlayerProgress>();
            float sp0 = spProg.SpeedMultiplier;
            dd.ServerDebugEvent(FloorEvent.Quicksilver);
            yield return null;
            float sp1 = spProg.SpeedMultiplier;
            dd.ServerDebugEvent(FloorEvent.None);
            Log("new floor events", "quicksilver speed x" + (sp0 > 0f ? (sp1 / sp0).ToString("F2") : "?") + ", named " + DungeonDirector.EventName(FloorEvent.Quicksilver),
                (sp0 <= 0f || Mathf.Abs(sp1 / sp0 - 1.12f) < 0.02f) && DungeonDirector.EventName(FloorEvent.Quicksilver).Length > 0);
        }

        private IEnumerator CheckRoomCleared()
        {
            int clearedBefore = dd.RoomsClearedCount;
            int clearRoom = dd.ServerDebugClearOneRoom();
            for (float t = 0f; t < 2f && clearRoom >= 0 && !dd.RoomIsCleared(clearRoom); t += 0.25f) yield return new WaitForSeconds(0.25f);
            Log("room cleared", "room " + clearRoom + " cleared " + (clearRoom >= 0 && dd.RoomIsCleared(clearRoom)) + ", rooms cleared " + clearedBefore + " -> " + dd.RoomsClearedCount,
                clearRoom < 0 ? clearedBefore > 0 : dd.RoomIsCleared(clearRoom));
        }

        private IEnumerator CheckExpeditionRemains()
        {
            var fwd = local.transform.forward; fwd.y = 0f; fwd.Normalize();
            var rem = dd.ServerDebugRemains(local.transform.position + fwd * 1.6f, -fwd, 2);
            if (rem != null)
            {
                yield return new WaitForSeconds(0.3f);
                string prompt = rem.Prompt(sp);
                int drops0 = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                int page = UI.Journal.ExpeditionPage(2);
                rem.ServerDebugUse(sp);

                int drops1 = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                yield return new WaitForSeconds(0.5f);
                bool noted = page >= 0 && UI.Journal.Has(page);
                Log("expedition remains", "prompt '" + prompt + "', searched " + rem.Searched.Value + ", drops +" + (drops1 - drops0) + ", page " + page + " noted " + noted + ", prompt after " + (rem.Prompt(sp) == null) + ", save untouched " + !Progression.Expedition.Found(2),
                    prompt != null && rem.Searched.Value && drops1 - drops0 >= 4 && noted && rem.Prompt(sp) == null && !Progression.Expedition.Found(2) && UI.Journal.ExpeditionPage(4) >= 0);
                rem.NetworkObject.Despawn();
            }
            else Log("expedition remains", "no prefab", false);
        }

        private IEnumerator CheckHandTorch()
        {
            var torch = dd.ServerDebugTorch(local.transform.position + local.transform.forward * 1.5f);
            if (torch != null)
            {
                yield return new WaitForSeconds(0.2f);
                torch.ServerDebugCarry(sp);
                yield return new WaitForSeconds(0.2f);

                if (!torch.Carried) { torch.ServerDebugCarry(sp); yield return new WaitForSeconds(0.15f); }
                bool lit = torch.Lit, hands = !local.GetComponent<PlayerLife>().CanAct;
                torch.ServerDrop(local.transform.position);
                yield return new WaitForSeconds(0.1f);
                bool free = local.GetComponent<PlayerLife>().CanAct;
                Log("hand torch", "lit " + lit + ", hands full while carried " + hands + ", free once set down " + free, lit && hands && free);

                torch.ServerDebugCarry(sp);
                yield return new WaitForSeconds(0.2f);
                var feetT = local.transform.position;
                torch.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.2f);
                bool standing = !torch.Carried && torch.Lit;
                var restT = torch.Rest.Value - feetT;
                float standY = restT.y;
                restT.y = 0f;
                torch.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.2f);
                bool retaken = torch.Carried;
                torch.ServerDrop(local.transform.position);
                Log("torch set down", "standing and lit " + standing + ", " + restT.magnitude.ToString("F2") + " m ahead, " + standY.ToString("F2") + " m above the feet, taken back up " + retaken,
                    standing && restT.magnitude <= HandTorch.SetDownReach + 0.1f && Mathf.Abs(standY) < 0.6f && retaken);
                if (torch.IsSpawned) torch.NetworkObject.Despawn();
            }
            else Log("hand torch", "no prefab", false);
        }

        private IEnumerator CheckOathPlates()
        {
            var pa = local.transform.position;
            var pb = pa + local.transform.right * 4f;
            var oath = dd.ServerDebugOath(pa, pb, pa + local.transform.forward * 3f);
            if (oath != null)
            {
                yield return new WaitForSeconds(0.3f);
                var stoneO = Carryable.All.OfType<OathStone>().LastOrDefault();
                bool alone = oath.Pressed.Value == 1;
                int keptBefore = dd.OathsKept;
                if (stoneO != null) { stoneO.ServerDebugCarry(sp); yield return new WaitForSeconds(0.2f); stoneO.ServerDrop(pb); }
                for (float t = 0f; t < 3f && !oath.Kept.Value; t += 0.2f) yield return new WaitForSeconds(0.2f);
                Log("oath plates", "one plate alone " + alone + ", stone " + (stoneO != null) + ", kept " + oath.Kept.Value + ", coffer " + (dd.OathsKept - keptBefore), alone && oath.Kept.Value && dd.OathsKept == keptBefore + 1);
                if (stoneO != null && stoneO.IsSpawned) stoneO.NetworkObject.Despawn();
            }
            else Log("oath plates", "no prefab", false);
        }

        private void CheckTallymanClock()
        {
            Log("tallyman clock", "arrives after " + dd.TallyArriveSeconds.ToString("F0") + " s for " + DungeonDirector.Layout.Rooms.Count + " rooms, bell at " + dd.TallyWarnSeconds.ToString("F0"),
                Mathf.Approximately(dd.TallyArriveSeconds, DungeonDirector.TallyBaseSeconds + DungeonDirector.TallyPerRoom * DungeonDirector.Layout.Rooms.Count));
        }

        private IEnumerator CheckTallyman()
        {
            var tally = dd.ServerDebugTally(local.transform.position + local.transform.forward * 7f, stay: true);
            if (tally != null)
            {
                float startD = Vector3.Distance(tally.Pos.Value, local.transform.position);
                for (float t = 0f; t < 5f && tally.DamageDealt <= 0f; t += 0.2f) { local.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                float endD = Vector3.Distance(tally.Pos.Value, local.transform.position);
                Log("tallyman", "closed " + startD.ToString("F1") + " -> " + endD.ToString("F1") + " m, drained " + tally.DamageDealt.ToString("F0") + ", speed " + tally.Speed.ToString("F1"), endD < startD && tally.DamageDealt > 0f);

                tally.ServerRepel(1.5f);
                var heldAt = tally.Pos.Value;
                yield return new WaitForSeconds(1f);
                Log("tallyman repelled", "repelled " + tally.Repelled + ", moved " + Vector3.Distance(heldAt, tally.Pos.Value).ToString("F2") + " m", Vector3.Distance(heldAt, tally.Pos.Value) < 0.05f);
                dd.ServerDebugDismissTally();
                for (float t = 0f; t < 4f && World.Tallyman.Active != null; t += 0.2f) { local.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                Log("tallyman leaves", "gone " + (World.Tallyman.Active == null), World.Tallyman.Active == null);
            }
            else Log("tallyman", "no prefab", false);
        }

        private void CheckRoomTraps()
        {
            local.GetComponent<Health>().ServerSetFraction(1f);
            int roomTraps = FindObjectsByType<SpikeTrap>(FindObjectsSortMode.None).Count(t => layout.RoomAt(t.transform.position, 0f) != null);
            Log("room traps", roomTraps + " spike traps inside rooms on this floor", true);
        }

        private IEnumerator CheckSpikePlate()
        {
            var plate = FindObjectsByType<SpikeTrap>(FindObjectsSortMode.None).FirstOrDefault();

            if (plate == null)
            {
                var spot = layout.PlayerSpawnFor(local.OwnerClientId) + local.transform.forward * 6f;
                if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var onMesh, 3f, UnityEngine.AI.NavMesh.AllAreas)) spot = onMesh.position;
                plate = World.DungeonDirector.Instance.ServerDebugSpawnPlate(spot);
                yield return new WaitForSeconds(0.3f);
            }
            if (plate != null)
            {
                var ph = local.GetComponent<Health>();
                var pdeb = local.GetComponent<PlayerDebuffs>();
                pdeb.ServerResetGrace();
                local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                ph.Shield.Value = 0f;
                ph.ServerSetFraction(1f);
                yield return new WaitForSeconds(SpikeTrap.Rearm + 0.2f);

                pdeb.ServerCleanse();
                ph.Shield.Value = 0f;
                pdeb.ServerResetGrace();

                pdeb.WardUntil.Value = 0;
                var pflasks = local.GetComponent<Flasks>();
                if (pflasks != null) pflasks.IronbarkUntil.Value = 0;
                local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                float before = ph.Current.Value;

                var bedMotor = local.GetComponent<FirstPersonMotor>();
                bedMotor.Teleport(plate.transform.position + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(SpikeTrap.Delay + 0.3f);
                bool bedQuiet = before - ph.Current.Value <= 0f;
                bedMotor.Teleport(plate.PlateCenter(0) + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.1f);
                bedMotor.Teleport(plate.transform.position + Vector3.up * 0.1f, local.transform.rotation);

                float took = 0f;
                for (float t = 0f; t < SpikeTrap.Delay + SpikeTrap.UpSeconds + SpikeTrap.Rearm + 0.6f && took <= 0f; t += 0.05f)
                {
                    yield return new WaitForSeconds(0.05f);
                    took = before - ph.Current.Value;
                    if (took <= 0f && t > SpikeTrap.Delay + SpikeTrap.UpSeconds + 0.2f && t < SpikeTrap.Delay + SpikeTrap.UpSeconds + 0.3f)
                    {
                        bedMotor.Teleport(plate.PlateCenter(1) + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.1f);
                        bedMotor.Teleport(plate.transform.position + Vector3.up * 0.1f, local.transform.rotation);
                    }
                }
                yield return null;
                bool pinned = pdeb.Rooted;
                Log("spike plate", "bed quiet untrod " + bedQuiet + ", took " + took.ToString("F0") + " of " + ph.Max.Value.ToString("F0") + " (hidden " + plate.Hidden.Value + "), pinned " + pinned + (pinned ? "" : " (warded " + pdeb.Warded + ", downed " + local.GetComponent<PlayerLife>().Downed.Value + ")") + (!bedQuiet ? ", bed hit by " + ph.LastHitFrom : "") + (took <= 0f ? ", zeroed by " + ph.LastZeroedBy + " now " + Time.time.ToString("F1") : ""), bedQuiet && took >= ph.Max.Value * 0.2f && took <= ph.Max.Value * 0.4f && pinned);
                local.GetComponent<FirstPersonMotor>().Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                ph.ServerSetFraction(1f);
                yield return new WaitForSeconds(SpikeTrap.ImpaleSeconds);

                {
                    var dd = World.DungeonDirector.Instance;

                    var er = layout.Rooms.Where(r => r.Kind == RoomKind.Combat).OrderByDescending(r => Vector3.Distance(r.Center, local.transform.position)).FirstOrDefault();
                    if (er != null)
                    {
                        var pack = dd.ServerSpawnPackList(er.Center + new Vector3(er.Size.x / 2f - 2f, 0f, 0f), 6, false);
                        yield return null;
                        bool allWays = pack.Count == 6 && pack.All(b => b.Entrance.Value != 0);
                        bool held = pack.All(b => b.Entering);
                        string ways = string.Join(",", pack.Select(b => ((EnemyBrain.EntranceKind)b.Entrance.Value).ToString()));

                        var ph0 = pack.Count > 0 ? pack[0].GetComponent<Health>() : null;
                        float tellHp0 = ph0 != null ? ph0.Current.Value : 0f;
                        if (ph0 != null) ph0.ServerDamage(10f, ph0.transform.position + Vector3.forward, local.NetworkObjectId);
                        bool tellSafe = ph0 != null && Mathf.Approximately(ph0.Current.Value, tellHp0);
                        yield return new WaitForSeconds(EnemyBrain.EntranceTell + 0.15f);
                        float emHp0 = ph0 != null ? ph0.Current.Value : 0f;
                        if (ph0 != null && pack[0].Entering) ph0.ServerDamage(10f, ph0.transform.position + Vector3.forward, local.NetworkObjectId);
                        float emerging = ph0 != null ? emHp0 - ph0.Current.Value : 0f;
                        yield return new WaitForSeconds(EnemyBrain.EntranceSeconds(EnemyBrain.EntranceKind.Wall) + 0.3f);
                        bool through = pack.All(b => b == null || !b.Entering);
                        Log("spawn telegraph", "a hit in the tell does nothing " + tellSafe + ", a hit as it climbs out takes " + emerging.ToString("F1") + " (of a 10 hit before armour)", tellSafe && emerging > 0f);
                        foreach (var b in pack) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                        Log("enemy entrances", "6 raised, ways " + ways + ", all had one " + allWays + ", held while coming in " + held + ", through after " + through, allWays && held && through);

                        int enemiesBefore = EnemyBrain.All.Count;
                        int made = dd.ServerErupt(er);
                        yield return null;
                        var swarm = EnemyBrain.All.Skip(enemiesBefore).Where(b => b != null).ToList();
                        bool lesser = swarm.Count(b => b.Lesser.Value) >= made - World.DungeonDirector.EruptHeavies(layout.Depth);
                        bool fromWalls = swarm.All(b => b.Entrance.Value == (byte)EnemyBrain.EntranceKind.Wall);
                        bool insideRoom = swarm.All(b => er.Contains(b.transform.position, 0.5f));
                        bool deeper = World.DungeonDirector.EruptChance(6) > World.DungeonDirector.EruptChance(0) && World.DungeonDirector.EruptCount(6, 1) > World.DungeonDirector.EruptCount(0, 1);
                        foreach (var b in swarm) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                        Log("room eruption", made + " out of the walls (" + World.DungeonDirector.EruptCount(layout.Depth, 1) + " a swarm here), lesser " + lesser + ", from walls " + fromWalls + ", in the room " + insideRoom + ", worse deeper " + deeper,
                            made >= 5 && lesser && fromWalls && insideRoom && deeper);
                    }

                    var dAt = local.transform.position + local.transform.forward * 1.2f;
                    var draught = dd.ServerDebugDraught(dAt);
                    yield return new WaitForSeconds(0.2f);
                    if (draught != null)
                    {
                        var dp = local.GetComponent<PlayerProgress>();
                        var stat = draught.Kind;
                        float v0 = dp.Value(stat);
                        draught.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.2f);
                        float v1 = dp.Value(stat);
                        draught.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.2f);
                        float v2 = dp.Value(stat);
                        dp.ServerAddBonus(stat, -StatDraught.Amount(stat));
                        Log("stat draught", StatDraught.DraughtName(stat) + ": " + stat + " " + v0 + " -> " + v1 + " (+" + StatDraught.Amount(stat) + "), again " + v2 + ", empty " + draught.Drunk.Value,
                            Mathf.Approximately(v1 - v0, StatDraught.Amount(stat)) && Mathf.Approximately(v2, v1) && draught.Drunk.Value);
                        draught.NetworkObject.Despawn();
                    }
                    else Log("stat draught", "no prefab", false);

                    var mechProg = local.GetComponent<PlayerProgress>();
                    {
                        var mechanicFeatures = new[] { RoomFeature.PilloryYard, RoomFeature.CollapsedMine, RoomFeature.OssuaryMaze, RoomFeature.BloodwellAltar, RoomFeature.ClockworkHall, RoomFeature.FloodgateLock, RoomFeature.GibbetCages, RoomFeature.AlchemistWorkshop, RoomFeature.GhoulKennel, RoomFeature.PressureVault, RoomFeature.OssuaryLift, RoomFeature.WardingBell, RoomFeature.ScryingPool };
                        bool rooms = true, quiet = true, mazeOk = true, beams = true;
                        var faults = new List<string>();
                        foreach (var ft in mechanicFeatures)
                        {
                            DungeonLayout.ForcedMechanicRoom = ft;
                            int seen = 0;
                            for (int sd = 1; sd <= 30 && seen == 0; sd++)
                            {
                                var gl = DungeonLayout.Generate(sd * 7919, 2 + sd % 6);
                                foreach (var r in gl.Rooms)
                                {
                                    if (r.Feature != ft) continue;
                                    seen++;
                                    if (r.FeatureSpots.Count == 0 || r.Kind != RoomKind.Side) { rooms = false; faults.Add(ft + " on seed " + gl.Seed + " is a " + r.Kind + " room with " + r.FeatureSpots.Count + " spots"); }
                                    if (ft != RoomFeature.CollapsedMine && r.EnemySpawns.Count > 0) quiet = false;
                                    if (ft == RoomFeature.CollapsedMine && gl.Deadfalls.Count(d => r.Contains(d.At, 0.5f)) < 2) beams = false;
                                    if (ft == RoomFeature.OssuaryMaze)
                                    {
                                        var maze = OssuaryMaze.Of(r);
                                        mazeOk = maze.Solution.Count >= 3 && maze.Solution[0] == maze.Start && maze.Solution[maze.Solution.Count - 1] == maze.Heart && (r.FeatureSpots[0] - maze.HeartAt).sqrMagnitude < 0.01f;
                                    }
                                }
                            }
                            if (seen == 0) { rooms = false; faults.Add(ft + " placed on none of 30 seeds"); }
                        }
                        DungeonLayout.ForcedMechanicRoom = RoomFeature.None;
                        Log("mechanic rooms", "pillory, mine, maze, bloodwell, clockwork, floodgate, gibbets, workshop, kennel, lift, bell and pool build on forced seeds: " + rooms + ", no stray foes " + quiet + ", mine beams " + beams + ", maze solvable " + mazeOk + (faults.Count > 0 ? "; " + string.Join(", ", faults) : ""), rooms && quiet && beams && mazeOk);
                    }

                    {
                        var cf = local.transform.forward;
                        var pAt = local.transform.position + cf * 7f;
                        var stocks = dd.ServerDebugShrine(SideShrine.Kind.Pillory, pAt - cf * 2f);
                        var held = dd.ServerDebugCaptives(9999, pAt + cf * 2f, pAt);
                        yield return new WaitForSeconds(0.3f);
                        int stunned = held.Count(b => b != null && b.IsStunned);
                        stocks.ServerDebugUse(mechProg);
                        yield return new WaitForSeconds(1.7f);
                        bool freed = held.Count > 1 && (held[1] == null || !held[1].IsSpawned);
                        int loose = held.Count(b => b != null && b.IsSpawned && !b.IsDead && !b.IsStunned);
                        Log("pillory yard", held.Count + " held, " + stunned + " stunned, prisoner freed " + freed + ", " + loose + " broke loose", held.Count == 3 && stunned == 3 && freed && loose == 2 && dd.CaptiveCount(9999) == 0);
                        foreach (var b in held) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                        if (stocks != null && stocks.IsSpawned) stocks.NetworkObject.Despawn();
                    }

                    yield return TeamroomChecks(local, dd, mechProg);

                    {
                        var well = dd.ServerDebugShrine(SideShrine.Kind.Bloodwell, local.transform.position + local.transform.forward * 1.5f, (int)Deepbound.Core.StatType.ATT);
                        var wh = local.GetComponent<Health>();
                        yield return new WaitForSeconds(0.2f);
                        float hp0 = wh.Current.Value, att0 = mechProg.Value(Deepbound.Core.StatType.ATT);
                        well.ServerDebugUse(mechProg);
                        yield return new WaitForSeconds(0.2f);
                        float hp1 = wh.Current.Value, att1 = mechProg.Value(Deepbound.Core.StatType.ATT);
                        well.ServerDebugUse(mechProg);
                        yield return new WaitForSeconds(0.2f);
                        float att2 = mechProg.Value(Deepbound.Core.StatType.ATT);
                        mechProg.ServerAddBonus(Deepbound.Core.StatType.ATT, -SideShrine.BloodAmount(Deepbound.Core.StatType.ATT));
                        wh.ServerHeal(wh.Max.Value);
                        Log("bloodwell altar", "health " + hp0 + " -> " + hp1 + ", ATT " + att0 + " -> " + att1 + ", second offer " + att2, hp1 < hp0 && Mathf.Approximately(att1 - att0, SideShrine.BloodAmount(Deepbound.Core.StatType.ATT)) && Mathf.Approximately(att2, att1) && well.Coins.Value == 1);
                        well.NetworkObject.Despawn();
                    }

                    {
                        double at = 0;
                        for (double x = 0; x < 6; x += 0.05) if (ClockworkHall.Sweeping(1, x)) { at = x; break; }
                        var arm = ClockworkHall.Arm(ClockworkHall.Angle(1, at));
                        bool onArm = ClockworkHall.Hits(Vector3.zero, 1, at, arm * 1.5f + Vector3.up);
                        bool offArm = !ClockworkHall.Hits(Vector3.zero, 1, at, Vector3.Cross(arm, Vector3.up) * 1.5f + Vector3.up) && !ClockworkHall.Hits(Vector3.zero, 1, at, arm * (ClockworkHall.Reach + 1.5f) + Vector3.up);
                        int sweeping = 0;
                        for (int i = 0; i < 1000; i++) if (ClockworkHall.Sweeping(2, i * ClockworkHall.Period * 4f / 1000f)) sweeping++;
                        float share = sweeping / 1000f;
                        Log("clockwork blades", "arm hits " + onArm + ", beside and beyond it safe " + offArm + ", sweeping " + Mathf.RoundToInt(share * 100f) + "% of the beat", onArm && offArm && share > 0.2f && share < 0.4f);
                    }

                    {
                        yield return TakeOpenGround(local, "floodgate drain", 13f);
                        var wf = local.transform.forward;
                        var wr = local.transform.right;
                        var wh = local.GetComponent<Health>();
                        var wbase = local.transform.position + wf * 9f;
                        var valve = dd.SpawnFloodgate(9990, local.transform.position + wf * 1.5f, wbase, new System.Collections.Generic.List<Vector3> { wbase + wr * 3f, wbase - wr * 3f, wbase + wf * 3f });
                        yield return new WaitForSeconds(0.3f);
                        valve.ServerDebugUse(mechProg);
                        yield return new WaitForSeconds(1f);
                        bool channelling = valve.ChannelStart.Value >= 0 && valve.DrainFraction > 0f && valve.DrainFraction < 1f;
                        wh.Unavoidable().ServerDamage(3f, local.transform.position);
                        yield return new WaitForSeconds(0.3f);
                        bool interrupted = valve.ChannelStart.Value < 0 && !valve.Spent.Value;
                        int chestsBefore = Interactable.All.Count(i => i is Chest);
                        valve.ServerDebugUse(mechProg);
                        yield return new WaitForSeconds(SideShrine.ValveSeconds + 0.7f);
                        int drowned = dd.LastDrowned.Count(b => b != null && b.IsSpawned);
                        bool chestShown = Interactable.All.Count(i => i is Chest) == chestsBefore + 1;
                        Log("floodgate drain", "channel runs " + channelling + ", a hit breaks it " + interrupted + ", drained " + valve.Spent.Value + ", chest revealed " + chestShown + ", " + drowned + " drowned woke",
                            channelling && interrupted && valve.Spent.Value && chestShown && drowned >= DungeonDirector.SiltMin && drowned <= 3);
                        foreach (var b in dd.LastDrowned) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                        foreach (var spawnedChest in Interactable.All.Where(x => x is Chest && Vector3.Distance(x.transform.position, wbase) < 6f).ToList()) spawnedChest.NetworkObject.Despawn();
                        wh.ServerHeal(wh.Max.Value);
                        valve.NetworkObject.Despawn();
                    }

                    {
                        var gf = local.transform.forward;
                        var gr = local.transform.right;
                        var gbase = local.transform.position + gf * 8f;
                        var chains = new System.Collections.Generic.List<Breakable>();
                        for (int i = 0; i < 3; i++) chains.Add(dd.ServerSpawnGibbet(gbase + gr * (i - 1) * 3.4f, i, i));
                        yield return new WaitForSeconds(0.3f);
                        bool heights = Breakable.GibbetBottom(0) < Breakable.GibbetBottom(1) && Breakable.GibbetBottom(1) < Breakable.GibbetBottom(2) && Breakable.GibbetBottom(2) + Breakable.GibbetCageHeight < Breakable.GibbetCeiling;
                        int dropsBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                        int foesBefore = EnemyBrain.All.Count;
                        chains[0].GetComponent<Health>().ServerDamage(5f, gbase);
                        yield return new WaitForSeconds(Breakable.GibbetFall(0) + 0.4f);
                        bool lootFell = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length > dropsBefore;
                        bool onlyOne = EnemyBrain.All.Count == foesBefore && chains[1].GetComponent<Health>().IsAlive;
                        chains[1].GetComponent<Health>().ServerDamage(5f, gbase);
                        yield return new WaitForSeconds(Breakable.GibbetFall(1) + 0.3f);
                        var prisoner = EnemyBrain.All.Skip(foesBefore).FirstOrDefault(b => b != null);
                        bool caged = prisoner != null && prisoner.IsStunned;
                        int thanksBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                        yield return new WaitForSeconds(DungeonDirector.PrisonerThanks + 0.5f);
                        bool thanked = (prisoner == null || !prisoner.IsSpawned) && FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length > thanksBefore;
                        int mimicsBefore = EnemyBrain.All.Count(b => b is MimicBrain);
                        chains[2].GetComponent<Health>().ServerDamage(5f, gbase);
                        yield return new WaitForSeconds(Breakable.GibbetFall(2) + 0.4f);
                        var mimics = EnemyBrain.All.Where(b => b is MimicBrain).ToList();
                        bool ambush = mimics.Count == mimicsBefore + 1;
                        Log("gibbet cage drop", "heights distinct " + heights + ", loot cage dropped " + lootFell + " alone " + onlyOne + ", prisoner held " + caged + " and thanked " + thanked + ", mimic ambush " + ambush,
                            heights && lootFell && onlyOne && caged && thanked && ambush);
                        foreach (var b in mimics) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                        foreach (var c in chains) if (c != null && c.IsSpawned) c.NetworkObject.Despawn();
                        local.GetComponent<Health>().ServerHeal(local.GetComponent<Health>().Max.Value);
                    }

                    {
                        var af = local.transform.forward;
                        var ar = local.transform.right;
                        var abase = local.transform.position + af * 9f;
                        dd.SpawnWorkshop(9991, abase, abase - ar * 3.4f, abase + ar * 3.4f);
                        dd.SpawnWorkshop(9992, abase + af * 6f, abase + af * 6f - ar * 3.4f, abase + af * 6f + ar * 3.4f);
                        yield return new WaitForSeconds(0.3f);
                        var vatsOf = new System.Func<int, System.Collections.Generic.List<SideShrine>>(g => SideShrine.All.Where(s => s != null && s.Type.Value == SideShrine.Kind.Vat && s.Group.Value == g).OrderBy(s => s.Choice.Value).ToList());
                        var bowlOf = new System.Func<int, Breakable>(g => FindObjectsByType<Breakable>(FindObjectsSortMode.None).FirstOrDefault(x => x.Type.Value == Breakable.Kind.AlchemyBowl && x.WorkGroup == g && x.IsSpawned));
                        var good = vatsOf(9991);
                        int potionsBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + local.GetComponent<Flasks>().Count(Flasks.Kind.Frost) + local.GetComponent<Flasks>().Count(Flasks.Kind.Holy);
                        good[0].ServerDebugUse(mechProg);
                        yield return new WaitForSeconds(0.2f);
                        bool oneBrew = good[0].Coins.Value == 1 && bowlOf(9991) != null;
                        good[1].ServerDebugUse(mechProg);
                        yield return new WaitForSeconds(0.5f);
                        int potionsAfter = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + local.GetComponent<Flasks>().Count(Flasks.Kind.Frost) + local.GetComponent<Flasks>().Count(Flasks.Kind.Holy);
                        bool rewarded = potionsAfter > potionsBefore && bowlOf(9991) == null && good.All(v => v.Spent.Value);

                        var bad = vatsOf(9992);
                        var brewFoe = dd.ServerDebugSpawn("skeleton", abase + af * 6f + af * 0.5f, false, true);
                        yield return new WaitForSeconds(0.3f);
                        float brewFoeHp = brewFoe != null ? brewFoe.GetComponent<Health>().Current.Value : 0f;
                        bad[0].ServerDebugUse(mechProg);
                        bad[0].ServerDebugUse(mechProg);
                        yield return new WaitForSeconds(0.4f);
                        bool telegraphed = bowlOf(9992) != null && !bad[0].Spent.Value;
                        yield return new WaitForSeconds(DungeonDirector.FlameDelay + 0.5f);
                        bool exploded = bowlOf(9992) == null && bad.All(v => v.Spent.Value) && brewFoe != null && (!brewFoe.GetComponent<Health>().IsAlive || brewFoe.GetComponent<Health>().Current.Value < brewFoeHp);

                        dd.SpawnWorkshop(9993, abase - af * 6f, abase - af * 6f - ar * 3.4f, abase - af * 6f + ar * 3.4f);
                        yield return new WaitForSeconds(0.3f);
                        var hitBowl = bowlOf(9993);
                        hitBowl.GetComponent<Health>().ServerDamage(5f, abase);
                        yield return new WaitForSeconds(DungeonDirector.FlameDelay + 0.5f);
                        bool hitBoom = bowlOf(9993) == null && vatsOf(9993).All(v => v.Spent.Value);
                        Log("alchemist mix", "one brew held " + oneBrew + ", both poured reward " + rewarded + ", same vat twice telegraphs " + telegraphed + " then blasts " + exploded + ", hitting the bowl blasts " + hitBoom,
                            oneBrew && rewarded && telegraphed && exploded && hitBoom);
                        if (brewFoe != null && brewFoe.IsSpawned) brewFoe.NetworkObject.Despawn();
                        foreach (var s in SideShrine.All.Where(s => s != null && s.Type.Value == SideShrine.Kind.Vat && s.Group.Value >= 9991 && s.Group.Value <= 9993).ToList()) s.NetworkObject.Despawn();
                    }

                    {
                        yield return TakeOpenGround(local, "ghoul kennel", 14f);
                        var kf = local.transform.forward;
                        var kr = local.transform.right;
                        var kbase = local.transform.position + kf * 12f;
                        var pens = new System.Collections.Generic.List<Vector3> { kbase - kr * 4f, kbase, kbase + kr * 4f };
                        var lever = dd.ServerDebugKennel(local.transform.position + kf * 1.5f, pens, kbase);
                        yield return new WaitForSeconds(0.5f);
                        var pack = dd.KennelGhouls(9998);
                        foreach (var g in pack)
                        {
                            if (g == null) continue;
                            var gface = kbase - g.transform.position;
                            g.ServerDebugHold(gface, 30f);
                            g.ServerRest(gface, RestPose.Sleep);
                        }
                        yield return new WaitForSeconds(0.3f);
                        int asleep = pack.Count(g => g != null && g.Resting.Value == RestPose.Sleep);
                        yield return new WaitForSeconds(1.2f);
                        int stillAsleep = pack.Count(g => g != null && g.IsResting);
                        pack[0].GetComponent<Health>().ServerDamage(1f, pens[0]);
                        yield return new WaitForSeconds(1.2f);
                        int awake = pack.Count(g => g != null && g.IsSpawned && !g.IsResting);
                        int dropsBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                        lever.ServerDebugUse(mechProg);
                        yield return new WaitForSeconds(0.2f);
                        foreach (var g in pack) if (g != null && g.IsSpawned) g.GetComponent<Health>().ServerDamage(1000000f, g.transform.position);
                        yield return new WaitForSeconds(DungeonDirector.KennelBeat * 3f);
                        bool paid = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length >= dropsBefore + 6;
                        Log("ghoul kennel", asleep + " ghouls asleep, quiet keeps " + stillAsleep + ", one struck wakes " + awake + ", lever " + lever.Spent.Value + ", a cleared kennel pays " + paid,
                            pack.Count == 3 && asleep == 3 && stillAsleep == 3 && awake == 3 && lever.Spent.Value && paid);
                        foreach (var g in pack) if (g != null && g.IsSpawned) g.NetworkObject.Despawn();
                        lever.NetworkObject.Despawn();
                    }

                    {
                        bool acts = World.DungeonDirector.SwarmOf(0) == World.DungeonDirector.SwarmKind.Bones && World.DungeonDirector.SwarmOf(2) == World.DungeonDirector.SwarmKind.Ghouls
                            && World.DungeonDirector.SwarmOf(6) == World.DungeonDirector.SwarmKind.Choir && World.DungeonDirector.SwarmWarning(World.DungeonDirector.SwarmKind.Ghouls) != World.DungeonDirector.SwarmWarning(World.DungeonDirector.SwarmKind.Bones);
                        Log("swarm by act", "crypt bones, deep ghouls, the choir's rifts: " + acts, acts);

                        var br = layout.Rooms.Where(r => r.Kind == RoomKind.Combat).OrderByDescending(r => Vector3.Distance(r.Center, local.transform.position)).FirstOrDefault();
                        if (br != null)
                        {
                            int nBefore = EnemyBrain.All.Count;
                            int made = dd.ServerBreach(br);
                            yield return new WaitForSeconds(0.3f);
                            var party = EnemyBrain.All.Skip(nBefore).Where(b => b != null).ToList();
                            bool hunting = party.Count > 0 && party.All(b => b.CurrentTarget != null);
                            bool fromWall = party.All(b => b.Entrance.Value == (byte)EnemyBrain.EntranceKind.Wall);
                            foreach (var b in party) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                            Log("breach patrol", made + " out of a wall " + Vector3.Distance(br.Center, local.transform.position).ToString("F0") + " m away, hunting " + hunting + ", from the wall " + fromWall, made >= 3 && hunting && fromWall);
                        }

                        var riftAt = local.transform.position + local.transform.forward * 6f;
                        var rift = dd.ServerDebugRift(riftAt);
                        if (rift != null)
                        {
                            int nBefore = EnemyBrain.All.Count;
                            yield return new WaitForSeconds(2.6f + EnemyBrain.EntranceTotal(EnemyBrain.EntranceKind.Portal));
                            int spat = rift.Made.Value;
                            var rh = rift.GetComponent<Health>();
                            rh.ServerDamage(1e6f, rift.transform.position + Vector3.forward, local.NetworkObjectId);
                            yield return new WaitForSeconds(0.3f);
                            bool closed = rift == null || !rift.IsSpawned;
                            foreach (var b in EnemyBrain.All.Skip(nBefore).ToList()) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                            Log("soul rift", "spat out " + spat + ", broken and closed " + closed, spat >= 1 && closed);
                        }
                        else Log("soul rift", "no prefab", false);

                        var jp = local.GetComponent<PlayerProgress>();
                        var jt = dd.ServerDebugSpawnPlate(local.transform.position + local.transform.forward * 4f);
                        yield return null;
                        if (jt != null)
                        {
                            byte picks0 = jp.Picks.Value;
                            jp.Picks.Value = 0;
                            local.GetComponent<FirstPersonMotor>().Teleport(jt.PlateCenter(0) + Vector3.up * 0.1f, local.transform.rotation);
                            yield return new WaitForSeconds(0.2f);
                            bool rogue = jp.ClassId.Value == Classes.ClassId.Rogue;
                            bool noTool = rogue || !jt.ServerJam(jp);
                            jp.Picks.Value = 2;
                            bool jammed = jt.ServerJam(jp) && jt.Jammed.Value && (rogue || jp.Picks.Value == 1);
                            local.GetComponent<FirstPersonMotor>().Teleport(jt.transform.position + Vector3.up * 0.1f, local.transform.rotation);
                            var jh = local.GetComponent<Health>();
                            float jhp = jh.Current.Value;
                            yield return new WaitForSeconds(SpikeTrap.Delay + SpikeTrap.UpSeconds + 0.3f);
                            float jamLost = jhp - jh.Current.Value;
                            bool quiet = jamLost < jh.Max.Value * DungeonDirector.TrapHealthShare * 0.75f;
                            jp.Picks.Value = picks0;
                            jt.NetworkObject.Despawn();
                            local.GetComponent<FirstPersonMotor>().Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                            Log("spike jam", "no tool refused " + noTool + ", a pick jams it " + jammed + ", the bed stays down " + quiet + " (lost " + jamLost.ToString("F0") + ")", noTool && jammed && quiet);
                        }

                        {
                            bool neverRandom = true;
                            for (int k = 0; k < 600; k++) if (Loot.Relics.Random() == Loot.Relic.GildedSkull) { neverRandom = false; break; }
                            var seedRng = new System.Random(5);
                            for (int k = 0; k < 600; k++) if (Loot.Relics.FromSeed(seedRng) == Loot.Relic.GildedSkull) { neverRandom = false; break; }
                            bool silas = World.DungeonDirector.SignatureRelic(World.FolkId.Silas) != Loot.Relic.GildedSkull;
                            jp.ServerRemoveRelic(Loot.Relic.GildedSkull);
                            while (jp.RelicCount >= Loot.Relics.MaxCarried) jp.ServerRemoveRelic(jp.RelicAt(0));
                            float g0 = jp.GoldMultiplier;
                            jp.ServerAddRelic(Loot.Relic.GildedSkull);
                            float g1 = jp.GoldMultiplier;
                            jp.ServerRemoveRelic(Loot.Relic.GildedSkull);
                            var lying = new HashSet<LootDrop>(LootDrop.All);
                            var sack = new List<string>();
                            HoarderBrain.DebugAlwaysSkull = true;
                            var hoarder = dd.ServerDebugSpawn("hoarder", local.transform.position + local.transform.forward * 4f, false);
                            yield return null;
                            bool fromSack = false;
                            if (hoarder != null)
                            {
                                hoarder.NoLoot = true;
                                hoarder.GetComponent<Health>().ServerDamage(1e6f, local.transform.position, local.NetworkObjectId);
                                yield return null;
                                foreach (var ld in LootDrop.All.Where(d => d != null && !lying.Contains(d)).ToList())
                                {
                                    sack.Add(ld.Kind.Value + " " + ld.Amount.Value);
                                    if (ld.Kind.Value == LootKind.Relic && ld.Amount.Value == (int)Loot.Relic.GildedSkull) fromSack = true;
                                    if (ld.IsSpawned) ld.NetworkObject.Despawn();
                                }
                            }
                            HoarderBrain.DebugAlwaysSkull = false;
                            Log("gilded skull", "never a random roll " + neverRandom + ", not Silas's " + silas + ", gold x" + (g1 - g0 + 1f).ToString("F2") + ", from the hoarder's sack " + fromSack + (fromSack ? "" : " (hoarder " + (hoarder != null) + ", dropped [" + string.Join(", ", sack) + "])"),
                                neverRandom && silas && Mathf.Abs(g1 - g0 - 0.25f) < 0.01f && fromSack);
                        }

                        {
                            var relMotor = local.GetComponent<FirstPersonMotor>();
                            var pick = Loot.Relic.EchoStone;
                            foreach (var cand in new[] { Loot.Relic.EchoStone, Loot.Relic.FrostCharm, Loot.Relic.WintersTooth, Loot.Relic.ThunderSigil })
                                if (!jp.HasRelic(cand)) { pick = cand; break; }
                            jp.ServerRemoveRelic(pick);
                            while (jp.RelicCount >= Loot.Relics.MaxCarried) jp.ServerRemoveRelic(jp.RelicAt(0));
                            jp.ServerAddRelic(pick, 1);
                            int count0 = jp.RelicCount, idx = -1;
                            for (int k = 0; k < jp.RelicCount; k++) if (jp.RelicAt(k) == pick) idx = k;
                            var sd = jp.ServerSetDownRelic(idx);
                            yield return new WaitForSeconds(1.2f);
                            bool off = !jp.HasRelic(pick) && jp.RelicCount == count0 - 1;
                            bool kept = sd != null && sd.RelicId == pick && sd.RelicTier == 1;
                            bool stays = sd != null && sd.IsSpawned;
                            bool back = false;
                            if (stays)
                            {
                                var at = sd.transform.position;
                                relMotor.Teleport(at + Vector3.forward * 4f + Vector3.up * 0.1f, local.transform.rotation);
                                yield return new WaitForSeconds(0.4f);
                                relMotor.Teleport(at + Vector3.up * 0.1f, local.transform.rotation);
                                for (int w = 0; w < 20 && !jp.HasRelic(pick); w++) yield return new WaitForSeconds(0.1f);
                                back = jp.HasRelic(pick) && jp.RelicTier(pick) == 1;
                            }
                            jp.ServerRemoveRelic(pick);
                            relMotor.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                            Log("relic set down", "off the tray " + off + ", tier kept on the floor " + kept + ", not picked straight back " + stays + ", back at tier II " + back,
                                off && kept && stays && back);
                        }

                        var hatch = FindObjectsByType<CellarHatch>(FindObjectsSortMode.None).FirstOrDefault(c => c.What == CellarHatch.Mode.Hatch);
                        var croom = layout.Rooms.FirstOrDefault(r => r.Cellar);
                        if (hatch != null && croom != null)
                        {
                            hatch.GetComponent<Health>().ServerDamage(50f, hatch.transform.position + Vector3.up, local.NetworkObjectId);
                            yield return new WaitForSeconds(0.2f);
                            bool broke = hatch.Broken.Value;
                            local.GetComponent<FirstPersonMotor>().Teleport(hatch.transform.position + Vector3.forward * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                            yield return new WaitForSeconds(0.2f);
                            hatch.UseRpc(local.NetworkObject);
                            yield return new WaitForSeconds(0.5f);
                            bool down = layout.InCellar(local.transform.position);
                            int cellarChests = FindObjectsByType<Chest>(FindObjectsSortMode.None).Count(c => layout.InCellar(c.transform.position));
                            var rope = FindObjectsByType<CellarHatch>(FindObjectsSortMode.None).Where(c => c.What == CellarHatch.Mode.Rope).OrderBy(c => Vector3.Distance(c.transform.position, croom.CellarCenter)).FirstOrDefault();
                            if (rope != null) rope.UseRpc(local.NetworkObject);
                            yield return new WaitForSeconds(0.5f);
                            bool up = !layout.InCellar(local.transform.position) && Vector3.Distance(local.transform.position, hatch.transform.position) < 4f;
                            local.GetComponent<FirstPersonMotor>().Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                            Log("cellar vault", "tile broke " + broke + ", dropped in " + down + ", chests below " + cellarChests + ", climbed out " + up + " (room " + croom.Feature + ")", broke && down && cellarChests >= 2 && up);
                        }
                        else Log("cellar vault", "no cellar on this floor (hatch " + (hatch != null) + ", room " + (croom != null) + ")", false);
                    }
                }

                {
                    var np = local.GetComponent<NetworkPlayer>();
                    var petProg = local.GetComponent<PlayerProgress>();
                    byte petWas = np.PetKind.Value;
                    np.PetKind.Value = (byte)PetCompanion.Kind.BoneHound;
                    var petFrom = local.transform.position;

                    var petSpot = petFrom + local.transform.forward * 5f;
                    for (int hd = 0; hd < 12; hd++)
                    {
                        var tryAt = petFrom + Quaternion.Euler(0f, hd * 30f, 0f) * local.transform.forward * 5f;
                        if (!UnityEngine.AI.NavMesh.SamplePosition(tryAt, out var petMesh, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                        if (Vector3.Distance(petFrom, petMesh.position) < 3.5f || !LootDrop.PetCanReach(petFrom, petMesh.position)) continue;
                        petSpot = petMesh.position;
                        break;
                    }
                    int petGold0 = petProg.Gold.Value, dropsBefore = LootDrop.All.Count;
                    World.DungeonDirector.Instance.ServerDropLoot(petSpot, LootKind.Gold, 40, null, settle: false, fixedSum: true);
                    float waited = 0f;
                    for (; waited < 4f && petProg.Gold.Value == petGold0; waited += 0.1f) yield return new WaitForSeconds(0.1f);
                    float far = Vector3.Distance(petFrom, petSpot);
                    np.PetKind.Value = petWas;
                    bool sizes = Cosmetics.Pets.Length == System.Enum.GetValues(typeof(PetCompanion.Kind)).Length;
                    Log("pet fetch", "gold " + petGold0 + " -> " + petProg.Gold.Value + " from " + far.ToString("F1") + " m after " + waited.ToString("F1") + " s, pets listed " + Cosmetics.Pets.Length,
                        petProg.Gold.Value > petGold0 && far > 2.6f && waited >= PetCompanion.FetchDelay - 0.2f && sizes);
                }

                {
                    var tp = local.GetComponent<PlayerProgress>();
                    var toolFoeAt = local.transform.position + local.transform.forward * 4f;
                    if (UnityEngine.AI.NavMesh.SamplePosition(toolFoeAt, out var toolFoeMesh, 2f, UnityEngine.AI.NavMesh.AllAreas)) toolFoeAt = toolFoeMesh.position;
                    var toolFoe = World.DungeonDirector.Instance.ServerDebugSpawn("skeleton", toolFoeAt, false);
                    yield return new WaitForSeconds(0.3f);
                    bool chilled = false, cut = false, lured = false;
                    if (toolFoe != null)
                    {
                        var fh = toolFoe.GetComponent<Health>();
                        toolFoe.ServerStun(3f);
                        tp.Parts.Value = 0;
                        tp.ServerAddPart(Part.Iron, 30); tp.ServerAddPart(Part.Bone, 30); tp.ServerAddPart(Part.Cloth, 10);
                        tp.CraftRpc((byte)System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Caltrops));
                        tp.CraftRpc((byte)System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Rattle));
                        yield return new WaitForSeconds(0.2f);
                        float hp0 = fh.Current.Value;
                        tp.UseToolRpc(toolFoe.transform.position);
                        for (float tt = 0f; tt < 1.5f && !(fh.Chilled.Value && fh.Current.Value < hp0); tt += 0.1f) yield return new WaitForSeconds(0.1f);
                        chilled = fh.Chilled.Value; cut = fh.Current.Value < hp0;
                        tp.ReadyToolRpc((byte)CraftKind.Rattle);
                        yield return new WaitForSeconds(0.2f);
                        tp.UseToolRpc(toolFoe.transform.position + local.transform.right * 5f);
                        yield return new WaitForSeconds(0.2f);
                        lured = toolFoe.Lured;
                        toolFoe.GetComponent<Health>().ServerDamage(99999f, toolFoe.transform.position);
                    }
                    tp.Parts.Value = 0;
                    Log("crafted tools", "caltrops chilled " + chilled + ", cut " + cut + ", rattle lured " + lured, toolFoe != null && chilled && cut && lured);
                }

                if (layout.FlameTraps.Count > 0)
                {
                    var vent = layout.FlameTraps[0];
                    var ventMotor = local.GetComponent<FirstPersonMotor>();
                    pdeb.ServerResetGrace();
                    local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                    ph.ServerSetFraction(1f);
                    for (int w = 0; w < 120 && FlameJet.Lit(vent.Phase, Pendulum.Clock); w++) yield return new WaitForSeconds(0.02f);
                    float beforeVent = ph.Current.Value;
                    int burnsBefore = DungeonDirector.Instance.VentBurns;
                    ventMotor.Teleport(vent.At + Vector3.up * 0.1f, local.transform.rotation);
                    for (int w = 0; w < 120 && !FlameJet.Lit(vent.Phase, Pendulum.Clock); w++) yield return new WaitForSeconds(0.02f);
                    for (int w = 0; w < 120 && FlameJet.Lit(vent.Phase, Pendulum.Clock); w++) yield return new WaitForSeconds(0.02f);
                    float tookVent = beforeVent - ph.Current.Value;
                    string ventWhy = ", zeroed by " + ph.LastZeroedBy + ", last landed " + ph.LastLanded.ToString("F0") + " now " + Time.time.ToString("F1") + ", burns " + (DungeonDirector.Instance.VentBurns - burnsBefore) + ", choked " + DungeonDirector.Instance.JetChoked(0) + ", player dmg x" + Health.FloorPlayerDamageScale.ToString("F2") + ", shield " + ph.Shield.Value.ToString("F0") + ", off the vent " + Vector3.Distance(local.transform.position, vent.At).ToString("F1") + " m, phase " + DungeonDirector.Instance.Phase.Value;
                    ventMotor.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                    Log("flame vent", "took " + tookVent.ToString("F0") + " of " + ph.Max.Value.ToString("F0") + " in one burst" + ventWhy, tookVent >= ph.Max.Value * 0.2f && tookVent <= ph.Max.Value * 0.4f);
                    ph.ServerSetFraction(1f);

                    {
                        var cdd = DungeonDirector.Instance;
                        var cp = local.GetComponent<PlayerProgress>();
                        byte cpicks = cp.Picks.Value;
                        var along = Vector3.Cross(vent.Across, Vector3.up);
                        ventMotor.Teleport(vent.At + along * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.2f);
                        bool rogueC = cp.ClassId.Value == Classes.ClassId.Rogue;
                        cp.Picks.Value = 0;
                        bool refused = rogueC || !cdd.ServerChokeJet(0, cp);
                        cp.Picks.Value = 1;
                        bool fromJet = true;
                        ventMotor.Teleport(vent.At + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.2f);
                        fromJet = !cdd.ServerChokeJet(0, cp);
                        ventMotor.Teleport(vent.At + along * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.2f);
                        bool choked = cdd.ServerChokeJet(0, cp) && cdd.JetChoked(0) && (rogueC || cp.Picks.Value == 0);
                        bool cold = true;
                        for (int k = 0; k < 40; k++) if (DungeonDirector.JetBurning(0, vent.Phase, Pendulum.Clock + k * 0.1)) cold = false;
                        int burns0 = cdd.VentBurns;
                        ventMotor.Teleport(vent.At + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(FlameJet.Period + 0.2f);
                        bool unburnt = cdd.VentBurns == burns0;
                        cdd.ChokedJets.Value = 0;
                        cp.Picks.Value = cpicks;
                        ventMotor.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                        Log("vent choke", "no tool refused " + refused + ", not from inside the jet " + fromJet + ", a pick chokes it " + choked + ", never burns " + cold + ", stood in it unburnt " + unburnt,
                            refused && fromJet && choked && cold && unburnt);
                    }
                }
            }
        }

        private IEnumerator CheckBloodAltar()
        {
            var altarT = FindObjectsByType<BloodAltar>(FindObjectsSortMode.None).FirstOrDefault(a => !a.Spent.Value);
            if (altarT != null)
            {
                var ap2 = local.GetComponent<PlayerProgress>();
                var ah = local.GetComponent<Health>();
                var altarSpot = altarT.transform.position + altarT.transform.forward * 1.6f + Vector3.up * 0.1f;
                var altarSeen = "";
                fm2.Teleport(altarSpot, Quaternion.LookRotation(-altarT.transform.forward));
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (!(e is BossBrain) && Vector3.Distance(e.transform.position, altarT.transform.position) < 16f) e.GetComponent<Health>().ServerDamage(1e6f, altarT.transform.position);
                yield return new WaitForSeconds(0.3f);
                int relics0 = ap2.RelicCount, emb0 = ap2.Embers.Value;
                float max0 = ah.Max.Value, att0 = ap2.AttackMultiplier, hs0 = ap2.BuildHealthScale;
                for (int k = 0; k < BloodAltar.Offerings; k++)
                {
                    ah.ServerSetFraction(1f);
                    fm2.Teleport(altarSpot, Quaternion.LookRotation(-altarT.transform.forward));
                    yield return null;
                    altarT.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.75f);
                    altarSeen += " " + altarT.Filled.Value + " at " + Vector3.Distance(local.transform.position, altarT.transform.position).ToString("F1") + " m";
                }

                float max1 = ah.Max.Value, att1 = ap2.AttackMultiplier, hs1 = ap2.BuildHealthScale;
                bool bled = ap2.BloodOffered.Value == BloodAltar.Offerings && Mathf.Abs(hs1 / hs0 - (1f - BloodAltar.OfferFraction * BloodAltar.Offerings)) < 0.03f;
                bool paid = att1 / att0 > 1f + BloodAltar.OfferDamage * BloodAltar.Offerings - 0.02f;
                ap2.BloodOffered.Value = 0;
                ap2.ServerAddBonus(Core.StatType.HP, 0f);
                ah.ServerSetFraction(1f);
                Log("blood altar", "chalice " + altarT.Filled.Value + "/" + BloodAltar.Offerings + " (" + altarSeen.Trim() + ", range " + altarT.Range.ToString("F1") + " m), spent " + altarT.Spent.Value + ", bloodlust " + ap2.Bloodlust + ", relics " + relics0 + " -> " + ap2.RelicCount + ", embers " + emb0 + " -> " + ap2.Embers.Value
                    + ", max health " + max0.ToString("F0") + " -> " + max1.ToString("F0") + " " + bled + ", damage x" + (att1 / att0).ToString("F2") + " " + paid,
                    altarT.Spent.Value && ap2.Bloodlust && ap2.RelicCount > relics0 && ap2.Embers.Value > emb0 && bled && paid);
            }
            else Log("blood altar", "none on this floor", false);
        }

        private IEnumerator CheckCrypt()
        {
            var sarc = FindObjectsByType<Sarcophagus>(FindObjectsSortMode.None).FirstOrDefault(x => x.IsSpawned && x.HasOccupant && !x.Opened.Value && !x.Scheduled);
            if (sarc != null)
            {
                fm2.Teleport(sarc.transform.position + sarc.transform.forward * 3f + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.5f);
                Log("crypt", "sarcophagus opened on approach: " + sarc.Opened.Value + (sarc.Scheduled ? " (a neighbour woke first; scheduled)" : "") + " (spawned " + sarc.IsSpawned + ", occupant " + sarc.HasOccupant + ", targetable " + local.GetComponent<PlayerLife>().Targetable +
                    ", downed " + local.GetComponent<PlayerLife>().Downed.Value + (sarc.Opened.Value ? "" : ", " + sarc.DebugState()) + ", dist " + Vector3.Distance(local.transform.position, sarc.transform.position).ToString("F1") + ")", sarc.Opened.Value || sarc.Scheduled);

                yield return new WaitForSeconds(5.2f);
                var all = FindObjectsByType<Sarcophagus>(FindObjectsSortMode.None);
                int open = all.Count(x => x.Opened.Value);
                Log("crypt wakes", open + " of " + all.Length + " open 5 s later", open >= Mathf.Min(all.Length, 3));
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (!(e is BossBrain) && Vector3.Distance(e.transform.position, sarc.transform.position) < 20f) e.GetComponent<Health>().ServerDamage(1e6f, sarc.transform.position);
                local.GetComponent<Health>().ServerSetFraction(1f);
            }
        }

        private IEnumerator CheckVault()
        {
            var levers = FindObjectsByType<Lever>(FindObjectsSortMode.None);
            var gatesBefore = FindObjectsByType<Portcullis>(FindObjectsSortMode.None).Count(g => g.Closed.Value);
            foreach (var lv in levers)
            {
                fm2.Teleport(lv.transform.position + lv.transform.forward * 1.5f, Quaternion.LookRotation(-lv.transform.forward));
                yield return new WaitForSeconds(0.2f);
                lv.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.2f);
            }
            yield return new WaitForSeconds(0.3f);
            var gatesAfter = FindObjectsByType<Portcullis>(FindObjectsSortMode.None).Count(g => g.Closed.Value);
            Log("vault", levers.Length + " levers pulled, closed gates " + gatesBefore + " -> " + gatesAfter + ", open " + DungeonDirector.Instance.VaultOpen, levers.Length == 3 && DungeonDirector.Instance.VaultOpen);
        }

        private IEnumerator CheckFountain()
        {
            var fountain = FindObjectsByType<Fountain>(FindObjectsSortMode.None).FirstOrDefault();
            if (fountain != null)
            {
                var hpF = local.GetComponent<Health>();
                hpF.ServerSetFraction(0.3f);
                fm2.Teleport(fountain.transform.position + Vector3.forward * 2f, Quaternion.LookRotation(Vector3.back));
                yield return new WaitForSeconds(0.2f);
                fountain.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.2f);
                Log("fountain", "hp " + hpF.Current.Value.ToString("F0") + " / " + hpF.Max.Value.ToString("F0") + ", spent " + fountain.Spent.Value, fountain.Spent.Value && hpF.Fraction > 0.95f);
            }
        }

        private IEnumerator CheckChasmFall()
        {
            var chasmRoom = layout.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Chasm);
            if (chasmRoom != null)
            {
                var fallHp = local.GetComponent<Health>();
                fallHp.ServerSetFraction(1f);
                int fallsBefore = DungeonDirector.FallsTaken;
                var pitPoint = new Vector3(chasmRoom.Pit.xMax - 1.5f, 3f, chasmRoom.Pit.yMax - 1.5f);
                fm2.Teleport(pitPoint, local.transform.rotation);
                yield return new WaitForSeconds(2.4f);
                float landedY = local.transform.position.y, hpLeft = fallHp.Fraction;
                var rim = chasmRoom.Center + new Vector3(chasmRoom.Size.x / 2f - 1.5f, 0f, 0f);
                var path = new UnityEngine.AI.NavMeshPath();
                bool walkOut = UnityEngine.AI.NavMesh.SamplePosition(local.transform.position, out var bottom, 2f, UnityEngine.AI.NavMesh.AllAreas)
                    && UnityEngine.AI.NavMesh.SamplePosition(rim, out var top, 2f, UnityEngine.AI.NavMesh.AllAreas)
                    && UnityEngine.AI.NavMesh.CalculatePath(bottom.position, top.position, UnityEngine.AI.NavMesh.AllAreas, path)
                    && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                bool softPit = DungeonDirector.SoftLanding(layout, local.transform.position);
                Log("chasm fall", $"landed at y {landedY:F1}, drop {DungeonDirector.LastFallDrop:F1} m, hp {hpLeft:P0}, falls {fallsBefore} -> {DungeonDirector.FallsTaken}, flooded soft landing {softPit}, stairs lead out {walkOut}",
                    landedY < -8f && walkOut && (softPit ? DungeonDirector.FallsTaken == fallsBefore && hpLeft > 0.95f : DungeonDirector.FallsTaken > fallsBefore && hpLeft < 0.85f && hpLeft > 0.3f));
            }
        }

        private IEnumerator CheckFloodedPitLanding()
        {
            fm2.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
            local.GetComponent<Health>().ServerSetFraction(1f);
            yield return new WaitForSeconds(0.3f);
            int softHits = 0, softPits = 0, hardPits = 0, softWrong = 0;
            for (int sd = 1; sd <= 10; sd++)
            {
                var fl = DungeonLayout.Generate(sd * 7121, 2 + sd % 2);
                var dry = DungeonLayout.Generate(sd * 7121, 0);
                var wetChasm = fl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Chasm);
                var dryChasm = dry.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Chasm);
                if (DungeonLayout.Flooded(fl.Depth) && wetChasm != null)
                {
                    softPits++;
                    if (DungeonDirector.SoftLanding(fl, new Vector3(wetChasm.Pit.center.x, -DungeonLayout.PitDepth, wetChasm.Pit.center.y))) softHits++;
                    if (DungeonDirector.SoftLanding(fl, fl.StartRoom.Center)) softWrong++;
                }
                if (dryChasm != null)
                {
                    hardPits++;
                    if (DungeonDirector.SoftLanding(dry, new Vector3(dryChasm.Pit.center.x, -DungeonLayout.PitDepth, dryChasm.Pit.center.y))) softWrong++;
                }
            }
            Log("flooded pit landing", $"flooded chasm pits soft {softHits}/{softPits}, dry pits {hardPits}, wrong {softWrong}", softPits > 0 && softHits == softPits && hardPits > 0 && softWrong == 0);
        }

        private IEnumerator CheckDescentArrival()
        {
            var b2Np = local.GetComponent<NetworkPlayer>();
            var b2Home = local.transform.position;
            int rescuesBefore = DungeonDirector.VoidRescues;
            DungeonDirector.Instance.ServerDebugHoldArrival();
            b2Np.ServerDebugSetArrived(false);
            fm2.Teleport(b2Home + Vector3.up * 300f, local.transform.rotation);
            yield return new WaitForSeconds(DungeonDirector.VoidGrace + 0.8f);
            int rescuesStale = DungeonDirector.VoidRescues;
            b2Np.ServerDebugSetArrived(true);
            fm2.Teleport(b2Home + Vector3.up * 300f, local.transform.rotation);
            yield return new WaitForSeconds(DungeonDirector.VoidGrace + 0.8f);
            int rescuesArrived = DungeonDirector.VoidRescues;
            fm2.Teleport(b2Home, local.transform.rotation);
            local.GetComponent<Health>().ServerSetFraction(1f);
            yield return new WaitForSeconds(0.3f);
            Log("descent arrival", $"void rescues {rescuesBefore} -> {rescuesStale} before arrival -> {rescuesArrived} after", rescuesStale == rescuesBefore && rescuesArrived > rescuesStale);
        }

        private void CheckUnderRunes()
        {
            int underRooms = layout.Rooms.Count(r => r.Under);
            float bandX = DungeonLayout.WellHalfX + DungeonLayout.StairWall + DungeonBuilder.RuneWellMargin + 0.9f, bandZ = DungeonLayout.WellHalfZ + DungeonLayout.StairWall + DungeonBuilder.RuneWellMargin + 0.9f;
            bool bandFits = bandX < DungeonLayout.UnderHubSize.x / 2f - 1f && bandZ < DungeonLayout.UnderHubSize.y / 2f - 1f;
            Log("under runes", $"under rooms {underRooms}, carved {DungeonBuilder.UnderRuneRooms}, hub band {bandX:F1} x {bandZ:F1} fits {bandFits}", DungeonBuilder.UnderRuneRooms == underRooms && bandFits);
        }

        private IEnumerator CheckAmbushGatesBothSides()
        {
            var dir = DungeonDirector.Instance;
            if (dir.AmbushRoom != null)
            {
                var amb = dir.AmbushRoom;
                var am = local.GetComponent<FirstPersonMotor>();
                int chestsBefore = FindObjectsByType<Chest>(FindObjectsSortMode.None).Length;

                int wavePre = dir.AmbushWave;
                am.Teleport(amb.Center + Vector3.up * 0.1f, local.transform.rotation);

                yield return new WaitForSeconds(0.5f);
                int waveSeen = dir.AmbushWave;
                bool lonePart = PlayerLife.All.Count < 2 || dir.AmbushParty == 1;
                var ambGates = FindObjectsByType<Portcullis>(FindObjectsSortMode.None).Where(g => g.IsSpawned && Vector3.Distance(g.RoomCenter.Value, amb.Center) < 0.5f).ToArray();
                bool gatesShut = ambGates.Any(g => g.Closed.Value);
                int fromInside = ambGates.Count(g => g.CanPickFrom(amb.Center)), fromOutside = ambGates.Count(g => g.CanPickFrom(g.transform.position * 2f - amb.Center));
                Log("ambush gates both sides", $"{ambGates.Length} gates, pickable {ambGates.Count(g => g.Pickable.Value)}, from inside {fromInside}, from outside {fromOutside}",
                    ambGates.Length > 0 && ambGates.All(g => g.Pickable.Value) && fromInside == ambGates.Length && fromOutside == ambGates.Length);

                if (wavePre < 3 && waveSeen >= 1)
                {
                    am.Teleport(amb.Center + new Vector3(amb.Size.x / 2f + 6f, 0.1f, 0f), local.transform.rotation);
                    yield return new WaitForSeconds(0.5f);
                    bool lifted = !ambGates.Any(g => g.Closed.Value);
                    Log("ambush gates lift", "no one standing inside: gates open " + lifted + ", wave " + dir.AmbushWave, lifted && dir.AmbushWave >= 1 && dir.AmbushWave < 3);
                    am.Teleport(amb.Center + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.3f);
                }
                for (int pass = 0; pass < 6 && dir.AmbushWave < 3; pass++)
                {
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (!(e is BossBrain) && !e.IsDead && amb.Contains(e.transform.position, 1f)) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.6f);
                }
                int chestsAfter = FindObjectsByType<Chest>(FindObjectsSortMode.None).Length;
                Log("ambush", "before " + wavePre + ", triggered wave " + waveSeen + " (shut in " + dir.AmbushParty + "), gates shut " + gatesShut + ", final wave " + dir.AmbushWave + ", chests " + chestsBefore + " -> " + chestsAfter,
                    wavePre >= 3 ? dir.AmbushWave == 3 && !ambGates.Any(g => g != null && g.Closed.Value)
                        : waveSeen >= 1 && (gatesShut || wavePre > 0) && dir.AmbushWave == 3 && chestsAfter == chestsBefore + 1 && lonePart);
                am.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                yield return new WaitForSeconds(0.3f);
            }
        }

        private IEnumerator CheckClearedFloorPicksYouUp()
        {
            yield return new WaitForSeconds(2f);
            stillHere = DungeonDirector.Instance.Phase.Value == RunPhase.FloorCleared;

            var clearedLife = NetworkPlayer.Local.GetComponent<PlayerLife>();
            NetworkPlayer.Local.GetComponent<Health>().ServerDamage(1e6f, NetworkPlayer.Local.transform.position);
            yield return null;
            bool clearedDown = clearedLife.Downed.Value;
            yield return new WaitForSeconds(5.5f);
            Log("cleared floor picks you up", "down " + clearedDown + ", then down " + clearedLife.Downed.Value, !clearedLife.Downed.Value);
        }

        private void CheckExitAtWill()
        {
            DungeonDirector.Instance.ServerDebugGatherAtExit();
            Log("exit at will", "waited without leaving " + stillHere, stillHere);
        }

        private IEnumerator CheckGraveLiftRide()
        {
            float campBy = Time.time + 20f;

            bool rodeLift = Art.ExitPortal.LocalRode;
            while (net.IsServer && DungeonDirector.Instance.Phase.Value != RunPhase.Lobby && Time.time < campBy) { rodeLift |= Art.ExitPortal.LocalRiding; yield return null; }
            rodeLift |= Art.ExitPortal.LocalRode;
            yield return new WaitForSeconds(1f);
            if (net.IsServer && local != null)
                Log("grave lift ride", "rode up " + rodeLift + ", free at camp " + !local.GetComponent<FirstPersonMotor>().Pinned, rodeLift && !local.GetComponent<FirstPersonMotor>().Pinned);
        }

        private IEnumerator CheckDungeonInteractables()
        {
            var ix = new System.Text.StringBuilder();
            bool ixOk = true;
            var origin = local.transform.position;
            Vector3 Spot(float x, float z)
            {
                var p = origin + new Vector3(x, 0f, z);
                return UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;
            }
            EnemyBrain Dummy(Vector3 at)
            {
                var e = dc.ServerDebugSpawn("skeleton", at, false);
                if (e != null) { e.ServerStun(30f); e.GetComponent<Health>().ServerSetMax(4000f, refill: true); }
                return e;
            }
            var made = new System.Collections.Generic.List<EnemyBrain>();

            int slicks0 = OilSlick.All.Count;
            var oilAt = Spot(14f, 0f);
            var jar = dc.ServerDebugBreakable(Breakable.Kind.OilJar, oilAt);
            var bowl = dc.ServerDebugBreakable(Breakable.Kind.FireBowl, oilAt + Vector3.right * 2.2f);
            yield return null;
            jar.Health.ServerDamage(10f, oilAt + Vector3.up, local.NetworkObjectId);
            yield return null;
            var slickA = OilSlick.All.Count > slicks0 ? OilSlick.All[OilSlick.All.Count - 1] : null;
            bool spilled = slickA != null && !slickA.Burning;
            bowl.Health.ServerDamage(50f, bowl.transform.position - Vector3.right, local.NetworkObjectId);
            yield return new WaitForSeconds(0.3f);
            bool bowlLit = slickA != null && slickA.Burning;
            ix.Append("oil spilled " + spilled + ", bowl lit it " + bowlLit);
            ixOk &= spilled && bowlLit;

            var burner = Dummy(Spot(-14f, 0f));
            yield return new WaitForSeconds(0.2f);
            var slickB = dc.ServerSpawnOil(burner != null ? burner.transform.position : Spot(-14f, 0f), false, local.NetworkObjectId);
            yield return new WaitForSeconds(0.1f);
            float hp0 = burner != null ? burner.GetComponent<Health>().Current.Value : 0f;
            if (burner != null) burner.GetComponent<Health>().ServerScorch(2f, local.NetworkObjectId);
            yield return new WaitForSeconds(1.3f);
            bool scorchLit = slickB.Burning && burner != null && burner.GetComponent<Health>().Current.Value < hp0;
            ix.Append(", scorch lit and burned " + scorchLit);
            ixOk &= scorchLit;
            if (burner != null) made.Add(burner);

            var pillarAt = Spot(0f, 14f);
            var pillar = dc.ServerDebugBreakable(Breakable.Kind.CrackedPillar, pillarAt);
            var away = pillarAt - local.transform.position; away.y = 0f;
            var fallDir = pillar.DebugClearFall(away.normalized);
            var crushed = Dummy(pillarAt + fallDir * 2.6f);
            yield return new WaitForSeconds(0.2f);
            float cp0 = crushed != null ? crushed.GetComponent<Health>().Current.Value : 0f;
            pillar.Health.ServerDamage(1e4f, origin + Vector3.up, local.NetworkObjectId);
            yield return new WaitForSeconds(Breakable.PillarWarn + 0.4f);
            bool pillarHit = crushed != null && crushed.GetComponent<Health>().Current.Value < cp0 - 100f;
            ix.Append(", pillar crushed " + pillarHit + " (fall turned " + Vector3.Angle(away, fallDir).ToString("F0") + " deg from the hitter)");
            ixOk &= pillarHit;
            if (crushed != null) made.Add(crushed);

            var doorRoom = DungeonDirector.Layout.Rooms.FirstOrDefault(r => r.Doors.Any(d => d) && r.Size.x >= 14f && r.Size.y >= 14f && !r.Under);
            if (doorRoom != null)
            {
                int side = System.Array.IndexOf(doorRoom.Doors, true);
                var d = DungeonLayout.Dir[side];
                var outward = new Vector3(d.x, 0f, d.y);
                var doorAt = doorRoom.Center + outward * ((d.x != 0 ? doorRoom.Size.x : doorRoom.Size.y) / 2f);
                var byDoor = dc.ServerDebugBreakable(Breakable.Kind.CrackedPillar, doorAt - outward * 3.5f);
                yield return null;
                var spare = byDoor.DebugClearFall(outward);
                int across = 0;
                for (float t = 0.6f; t <= Breakable.PillarLength; t += 0.6f) if (DungeonLayout.NearDoor(doorRoom, byDoor.transform.position + spare * t, Breakable.DoorMouth)) across++;
                byDoor.NetworkObject.Despawn();
                ix.Append(", pillar by a door falls clear " + (across == 0) + " (turned " + Vector3.Angle(outward, spare).ToString("F0") + " deg)");
                ixOk &= across == 0;
            }

            var under = Dummy(Spot(0f, -14f));
            yield return new WaitForSeconds(0.2f);
            var hang = under != null ? under.transform.position : Spot(0f, -14f);
            var chand = dc.ServerDebugChandelier(hang + Vector3.right * 4f, hang);
            yield return new WaitForSeconds(0.2f);
            float ch0 = under != null ? under.GetComponent<Health>().Current.Value : 0f;
            chand.ServerDebugDrop(local.NetworkObjectId);
            yield return new WaitForSeconds(Chandelier.FallSeconds + 0.4f);
            float ch1 = under != null ? under.GetComponent<Health>().Current.Value : 0f;
            bool chandHit = under != null && ch1 < ch0 - 100f;
            ix.Append(", chandelier crushed " + chandHit + (chandHit ? "" : " (" + ch0.ToString("F0") + " -> " + ch1.ToString("F0") + ", " + (under != null ? Vector3.Distance(under.transform.position, hang).ToString("F1") + " m off" : "no dummy") + ")"));
            ixOk &= chandHit;
            if (under != null) made.Add(under);

            var prog = local.GetComponent<PlayerProgress>();
            byte blessing0 = prog.ActiveBlessing.Value;
            prog.ServerClearBlessing();
            var vigil = dc.ServerDebugVigil(origin + Vector3.up * 0.05f);
            yield return null;
            foreach (var c in vigil) c.ServerLight(prog);
            yield return null;
            bool kept = vigil.Count == 4 && vigil.TrueForAll(c => c.Kept.Value) && prog.ActiveBlessing.Value != 0;

            var snuffer = Dummy(oilAt + Vector3.forward * 8f);
            yield return null;
            var nearSnuffer = (snuffer != null ? snuffer.transform.position : oilAt + Vector3.forward * 8f) + Vector3.right * 0.6f;
            var snuffSet = dc.ServerDebugVigil(nearSnuffer - Vector3.forward * 3f);
            yield return null;
            snuffSet[0].ServerLight(prog);
            yield return new WaitForSeconds(0.6f);
            bool snuffed = !snuffSet[0].Lit.Value;
            ix.Append(", vigil kept " + kept + ", snuffed " + snuffed);
            ixOk &= kept && snuffed;
            if (snuffer != null) made.Add(snuffer);

            var cageAt = Spot(-6f, 6f);
            var freed = dc.ServerDebugPrisoner(cageAt, Quaternion.identity);
            var foe = Dummy(cageAt + Vector3.forward * 2.5f);
            yield return null;
            float f0 = foe != null ? foe.GetComponent<Health>().Current.Value : 0f;
            freed.ServerOpen(true);
            yield return new WaitForSeconds(4f);
            bool fought = freed.IsFree && foe != null && foe.GetComponent<Health>().Current.Value < f0;
            var enemiesBefore = new System.Collections.Generic.HashSet<EnemyBrain>(EnemyBrain.All);
            var bait = dc.ServerDebugPrisoner(Spot(6f, 6f), Quaternion.identity);
            yield return null;
            bait.ServerOpen(false);
            yield return new WaitForSeconds(0.3f);
            bool baited = false;
            foreach (var eb in EnemyBrain.All) if (eb != null && !enemiesBefore.Contains(eb)) baited = true;
            baited &= bait == null || !bait.IsSpawned;
            ix.Append(", prisoner fought " + fought + ", bait " + baited);
            ixOk &= fought && baited;
            if (foe != null) made.Add(foe);
            foreach (var eb in EnemyBrain.All) if (eb != null && !enemiesBefore.Contains(eb)) made.Add(eb);

            foreach (var e in made) if (e != null && !e.IsDead) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
            if (freed != null && freed.IsSpawned) freed.NetworkObject.Despawn();
            foreach (var s in OilSlick.All.ToArray()) if (s != null && s.IsSpawned) s.NetworkObject.Despawn();
            if (blessing0 != 0) prog.ServerBless((Blessing)blessing0); else prog.ServerClearBlessing();
            yield return new WaitForSeconds(0.3f);
            Log("dungeon interactables", ix.ToString(), ixOk);
        }

        private IEnumerator CheckPuzzleRooms()
        {
            var o = local.transform.position;
            int chests0 = FindObjectsByType<Chest>(FindObjectsSortMode.None).Length;
            int solved0 = dc.PuzzlesSolved;
            var pw = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Watchers, o + new Vector3(14f, 0f, 14f), o + new Vector3(14f, 0f, 19.5f));
            yield return null; yield return null;
            var statues = PuzzleStatue.All.Where(s => s != null && s.Group.Value == pw.RoomId.Value).ToList();
            bool allAway = statues.Count == 4 && statues.All(s => !s.Watching);
            bool unsolvedEarly = true;
            for (int k = 0; k < statues.Count; k++)
            {
                for (int turn = 0; turn < 4 && !statues[k].Watching; turn++) statues[k].ServerTurn(true);
                if (k < statues.Count - 1 && pw.Solved.Value) unsolvedEarly = false;
            }
            yield return new WaitForSeconds(0.3f);
            bool wSolved = pw.Solved.Value && statues.All(s => s.Solved.Value);
            var pc2 = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Chimes, o + new Vector3(-14f, 0f, 14f), o + new Vector3(-14f, 0f, 19.5f));
            yield return null; yield return null;
            int len = pc2.Length.Value;
            bool noRepeats = true;
            for (int k = 1; k < len; k++) if (pc2.NoteAt(k) == pc2.NoteAt(k - 1)) noRepeats = false;
            pc2.ServerStep(pc2.NoteAt(0));
            pc2.ServerStep((pc2.NoteAt(1) + 1) % 4);
            bool reset = pc2.Step.Value == 0 && pc2.Wrongs == 1 && !pc2.Solved.Value;
            for (int k = 0; k < len; k++) pc2.ServerStep(pc2.NoteAt(k));
            yield return new WaitForSeconds(0.3f);
            bool cSolved = pc2.Solved.Value;

            var pm = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Mirrors, o + new Vector3(0f, 0f, -16f), o + new Vector3(0f, 0f, -22.5f));
            yield return null; yield return null;
            var mirrors = PuzzleMirror.All.Where(m => m != null && m.Group.Value == pm.RoomId.Value).ToList();
            bool startsDark = mirrors.Count == 4 && !pm.BeamHits() && !pm.Solved.Value;
            foreach (var m in mirrors) if (m.State.Value != m.SolutionState) m.ServerTurn(true);
            yield return new WaitForSeconds(0.3f);
            bool mSolved = pm.Solved.Value && mirrors.All(m => m.Solved.Value);

            var ps = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Scales, o + new Vector3(16f, 0f, -16f), o + new Vector3(16f, 0f, -22.5f));
            yield return null; yield return null;
            var urns = Carryable.All.OfType<ScaleWeight>().Where(u => u != null && u.Group.Value == ps.RoomId.Value).ToList();
            var answer = ScaleAnswer(urns, ps.Target.Value);
            bool noSingle = urns.All(u => u.Weight.Value != ps.Target.Value);
            var off = urns.Where(u => !answer.Contains(u)).ToList();

            var wrongSet = off.Sum(u => u.Weight.Value) == ps.Target.Value ? off.Skip(1).ToList() : off;
            foreach (var u in wrongSet) u.ServerDrop(ps.LoadPan);
            yield return new WaitForSeconds(0.3f);
            int wrongLoad = ps.Load.Value;
            yield return new WaitForSeconds(PuzzleRoom.BalanceHold + 0.3f);
            bool shutWhenWrong = !ps.Solved.Value && wrongLoad != ps.Target.Value;
            foreach (var u in off) u.ServerDrop(ps.Centre.Value - ps.AxisB * 3f);
            foreach (var u in answer) u.ServerDrop(ps.LoadPan + ps.AxisB * 0.6f);
            yield return new WaitForSeconds(0.3f);
            bool onPan = answer.All(u => Mathf.Abs(u.Rest.Value.y - ps.Centre.Value.y - PuzzleRoom.PanTop(1f, ps.TiltFor(ps.Load.Value))) < 0.3f);
            yield return new WaitForSeconds(PuzzleRoom.BalanceHold + 0.4f);
            bool sSolved = ps.Solved.Value && ps.Load.Value == ps.Target.Value;
            int chests = FindObjectsByType<Chest>(FindObjectsSortMode.None).Length - chests0;
            Log("puzzle rooms", "watchers 4 looking away " + allAway + ", not open till the last " + unsolvedEarly + ", opened " + wSolved + "; chimes " + len + " notes, no repeats " + noRepeats + ", wrong plate resets " + reset + ", tune opens " + cSolved + "; mirrors " + mirrors.Count + " start dark " + startsDark + ", light reaches the crystal " + mSolved
                + "; scales " + urns.Count + " urns for " + ps.Target.Value + ", no single urn " + noSingle + ", load " + wrongLoad + " stays shut " + shutWhenWrong + ", urns on the pan " + onPan + ", level opens " + sSolved
                + "; chests " + chests + ", solved " + (dc.PuzzlesSolved - solved0),
                allAway && unsolvedEarly && wSolved && len >= 4 && noRepeats && reset && cSolved && startsDark && mSolved
                && urns.Count == PuzzleRoom.ScaleWeights && answer.Count >= 2 && noSingle && shutWhenWrong && onPan && sSolved && chests >= 4 && dc.PuzzlesSolved - solved0 == 4);
        }

        private void CheckNextFloor()
        {
            Log("next floor", "depth " + dc.Floor.Value.y + ", weapon kept +" + pc.WeaponLevel.Value, dc.Floor.Value.y == 1 && pc.WeaponLevel.Value >= 2);
        }

        private IEnumerator CheckActTwo()
        {
            dc.ServerDebugStartFloor(2);
            yield return new WaitForSeconds(2f);
            Log("act two", "floor " + (dc.Floor.Value.y + 1) + " is act " + (DungeonDirector.Act(dc.Floor.Value.y) + 1) + " (" + DungeonTheme.ForDepth(dc.Floor.Value.y).Name + "), boss " +
                (BossBrain.Active != null ? BossBrain.Active.DisplayName : "none"), DungeonDirector.Act(dc.Floor.Value.y) == 1 && BossBrain.Active is LanternFisherBrain);
        }

        private static (DungeonLayout.Vent vent, Vector3 off) VentGround(DungeonLayout layout)
        {
            foreach (var vent in layout.Vents)
            {
                if (vent.At.y <= -1f) continue;
                for (int turn = 0; turn < 8; turn++)
                {
                    var off = Quaternion.Euler(0f, turn * 45f, 0f) * Vector3.left;
                    if (StandsClear(vent.At + off * 0.5f, vent.At.y) && StandsClear(vent.At - off * 0.8f, vent.At.y)) return (vent, off);
                }
            }
            return (layout.Vents[Mathf.Max(0, layout.Vents.FindIndex(v => v.At.y > -1f))], Vector3.left);
        }

        private IEnumerator CheckWaterWays()
        {
            var wl = DungeonDirector.Layout;
            var wm = local.GetComponent<FirstPersonMotor>();
            var wh = local.GetComponent<Health>();
            bool drifts = false;
            if (wl.Currents.Count > 0)
            {
                var c0 = wl.Currents[0];
                var mid = Vector3.Lerp(c0.From, c0.To, 0.5f);
                var flow = DungeonDirector.DriftAt(new Vector3(mid.x, 0f, mid.z));
                var axis = c0.To - c0.From; axis.y = 0f;
                drifts = flow.magnitude > 1f && Vector3.Dot(flow.normalized, axis.normalized) > 0.9f;
            }
            int sluices = FindObjectsByType<SluiceWheel>(FindObjectsSortMode.None).Length;

            bool launched = false, tossed = false;
            float peak = 0f;
            if (wl.Vents.Count > 0)
            {
                // Beside a terrace step the player would be pushed up onto it, out of the vent's reach.
                var (v0, off) = VentGround(wl);
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (!(e is BossBrain) && Vector3.Distance(e.transform.position, v0.At) < 14f) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                var toss = dc.ServerDebugSpawn("skeleton", v0.At - off * 0.8f, false, true);
                if (toss != null)
                {
                    toss.ServerStun(DungeonDirector.VentPeriod + 4f);
                    if (!DungeonDirector.OnVent(v0, toss.transform.position) && toss.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var tossAgent)) tossAgent.Warp(v0.At - off * 0.5f);
                }
                wm.Teleport(v0.At + off * 0.5f + Vector3.up * 0.1f, Quaternion.identity);
                wh.ServerSetFraction(1f);
                float th0 = toss != null ? toss.GetComponent<Health>().Current.Value : 0f;
                float baseY = local.transform.position.y;
                int bursts = 0;
                for (float w = 0f; w < DungeonDirector.VentPeriod + 2.5f && !(launched && tossed); w += 0.05f)
                {
                    yield return new WaitForSeconds(0.05f);
                    if (DungeonDirector.StateOf(v0) == DungeonDirector.VentState.Burst) bursts++;
                    peak = Mathf.Max(peak, local.transform.position.y - baseY);
                    launched = peak > 2f;
                    tossed = toss != null && toss.IsStunned && toss.GetComponent<Health>().Current.Value < th0;
                }
                if (!tossed) Debug.Log("[Smoke] vent toss: skeleton " + (toss == null ? "not spawned" : "at " + toss.transform.position + " on vent " + DungeonDirector.OnVent(v0, toss.transform.position, 0.3f) + ", hp " + toss.GetComponent<Health>().Current.Value.ToString("F0") + "/" + th0.ToString("F0")) + ", vent " + v0.At + ", burst frames " + bursts);
                if (toss != null && toss.IsSpawned) toss.GetComponent<Health>().ServerDamage(1e6f, toss.transform.position);
                if (!launched)
                {
                    var ventRoom = wl.RoomAt(v0.At);
                    float roof = Physics.Raycast(v0.At + Vector3.up * 0.3f, Vector3.up, out var roofHit, 30f, ~0, QueryTriggerInteraction.Ignore) ? roofHit.distance : -1f;
                    Debug.Log("[Smoke] vent check: vent at " + v0.At + " room " + (ventRoom != null ? ventRoom.Id + " " + ventRoom.Feature : "none") + ", feet " + local.transform.position + " on vent " + DungeonDirector.OnVent(v0, local.transform.position)
                        + ", burst frames " + bursts + ", flooded " + DungeonDirector.FloodedNow + ", pinned " + wm.Pinned + ", frozen " + wm.Frozen + ", roof " + roof.ToString("F1") + (roof > 0f ? " " + roofHit.collider.name : ""));
                }
                yield return new WaitForSeconds(1.5f);
            }

            var spot = local.transform.position;
            float level0 = DungeonDirector.WaterSurface(spot) ?? -10f;
            bool opened = dc.ServerOpenSluice();
            yield return new WaitForSeconds(DungeonDirector.DrainFall + 0.6f);
            float drained = DungeonDirector.WaterSurface(spot) ?? -10f;
            bool stillCurrent = wl.Currents.Count > 0 && DungeonDirector.DriftAt(new Vector3(Vector3.Lerp(wl.Currents[0].From, wl.Currents[0].To, 0.5f).x, 0f, Vector3.Lerp(wl.Currents[0].From, wl.Currents[0].To, 0.5f).z)) != Vector3.zero;
            bool reopen = dc.ServerOpenSluice();
            dc.ServerDebugSluiceAt(NetworkManager.Singleton.ServerTime.Time - DungeonDirector.DrainFall - DungeonDirector.DrainHold - DungeonDirector.DrainRefill - 0.2);
            yield return new WaitForSeconds(0.3f);
            float back = DungeonDirector.WaterSurface(spot) ?? -10f;

            var flat = local.transform.forward; flat.y = 0f; flat = flat.sqrMagnitude > 0.01f ? flat.normalized : Vector3.forward;
            var iceAt = new Vector3(spot.x, 0.2f, spot.z) + flat * 4f;
            bool iceFound = false;
            for (int ring = 1; ring <= 4 && !iceFound; ring++)
                for (int turn = 0; turn < 8 && !iceFound; turn++)
                {
                    var probe = new Vector3(spot.x, 0.2f, spot.z) + Quaternion.Euler(0f, turn * 45f, 0f) * flat * (ring * 2f);
                    if (!DungeonDirector.Freezable(probe, out _)) continue;
                    iceAt = probe;
                    iceFound = true;
                }
            if (!iceFound)
                foreach (var room in wl.Rooms)
                {
                    var probe = new Vector3(room.Center.x, 0.2f, room.Center.z);
                    if (!DungeonDirector.Freezable(probe, out _)) continue;
                    iceAt = probe;
                    iceFound = true;
                    break;
                }
            int floes0 = DungeonDirector.Floes.Count;
            dc.ServerDebugFreeze(iceAt, DungeonDirector.FlaskIceRadius);
            yield return new WaitForSeconds(0.3f);
            bool iceSolid = Physics.RaycastAll(new Vector3(iceAt.x, 3f, iceAt.z), Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore).Any(ih => ih.collider.GetComponentInParent<Art.IceFloe>() != null);
            bool onIce = DungeonDirector.OnIce(new Vector3(iceAt.x, back + 0.05f, iceAt.z));
            dc.ServerDebugSluiceAt(-1000.0);
            Log("water ways", "currents " + wl.Currents.Count + " drift " + drifts + ", vents " + wl.Vents.Count + " launched " + launched + " (" + peak.ToString("F1") + " m) tossed " + tossed
                + ", sluices " + sluices + " opened " + opened + " water " + level0.ToString("F2") + " -> " + drained.ToString("F2") + " -> " + back.ToString("F2") + ", current while drained " + stillCurrent + ", reopen refused " + !reopen
                + ", ice floes " + floes0 + " -> " + DungeonDirector.Floes.Count + " solid " + iceSolid + " on ice " + onIce + (iceFound ? "" : " (no freezable water found)"),
                (wl.Currents.Count == 0 || drifts) && wl.Vents.Count > 0 && launched && tossed && sluices > 0 && opened && drained < -4f && Mathf.Abs(back - level0) < 0.05f && !stillCurrent && !reopen
                && DungeonDirector.Floes.Count > floes0 && iceSolid && onIce);
        }

        private void CheckDoorSpawnsClear()
        {
            int spawnPoints = 0, atDoors = 0;
            var doorSpots = new System.Collections.Generic.List<string>();
            foreach (var room in DungeonDirector.Layout.Rooms)
                foreach (var sp in room.EnemySpawns)
                {
                    spawnPoints++;
                    if (sp.y >= 0.5f || !DungeonLayout.NearDoor(room, sp)) continue;
                    atDoors++;
                    doorSpots.Add(room.Kind + "/" + room.Feature + " y " + sp.y.ToString("F1"));
                }
            Log("door spawns clear", spawnPoints + " spawn points, " + atDoors + " within " + DungeonLayout.DoorClear + " m of a doorway" + (doorSpots.Count > 0 ? ": " + string.Join(", ", doorSpots) : ""), spawnPoints > 0 && atDoors == 0);
        }

        private IEnumerator CheckDeadfall()
        {
            {
                var here = local.transform.position;
                var clear = here;
                for (int k = 0; k < 24; k++)
                {
                    var probe = new Vector3(here.x, 0.1f, here.z) + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * (4f + 2f * (k / 8));
                    if (!UnityEngine.AI.NavMesh.SamplePosition(probe, out var dry, 1f, UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(dry.position.y) > 0.4f) continue;
                    if (DungeonDirector.Layout.Vents.Exists(v => Vector3.Distance(Flat3(v.At), Flat3(dry.position)) < DungeonDirector.VentRadius + 2.5f)) continue;
                    clear = dry.position;
                    break;
                }
                local.GetComponent<FirstPersonMotor>().Teleport(clear + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.3f);
            }
            var fallLife = local.GetComponent<PlayerLife>();
            var fallHp = fallLife.Health;
            var along = local.transform.forward;
            along.y = 0f;
            int fall = dc.ServerDebugDeadfall(local.transform.position, along.normalized);
            fallHp.Shield.Value = 0f;
            fallHp.ServerSetFraction(1f);
            float fallLost = 0f;
            System.Action<float, ulong> onFallLost = (l, from) => fallLost += l;
            fallHp.DamagedServer += onFallLost;
            dc.ServerTripDeadfall(fall, fallLife);
            yield return new WaitForSeconds(0.3f);
            float early = fallLost;
            yield return new WaitForSeconds(DungeonDirector.DeadfallDelay);
            fallHp.DamagedServer -= onFallLost;
            float fallDist = fall >= 0 ? Vector3.Distance(Flat3(local.transform.position), Flat3(DungeonDirector.Layout.Deadfalls[fall].At)) : -1f;
            bool dropped = fall >= 0 && (dc.DeadfallSprung.Value & (1UL << fall)) != 0;
            Log("deadfall", "slot " + fall + " of " + DungeonDirector.Layout.Deadfalls.Count + ", before the drop " + early.ToString("F0") + ", lost " + fallLost.ToString("F0") + " of " + fallHp.Max.Value.ToString("F0") + ", dropped " + dropped + ", stood " + fallDist.ToString("F1") + " m off at height " + local.transform.position.y.ToString("F1") + ", shield " + fallHp.Shield.Value.ToString("F0") + ", modifiers " + fallHp.IncomingModifiers.Count,
                fall >= 0 && fallLost >= fallHp.Max.Value * 0.2f && dropped);
        }

        private IEnumerator CheckGateLockpick()
        {
            var gateAt = local.transform.position + local.transform.forward * 30f;
            gateAt.y = local.transform.position.y;
            var pickGate = dc.ServerDebugGate(gateAt, gateAt + local.transform.forward * 5f);
            yield return new WaitForSeconds(0.3f);
            bool sides = pickGate.OutsideOf(gateAt - local.transform.forward * 2f) && !pickGate.OutsideOf(gateAt + local.transform.forward * 2f);
            bool shut = pickGate.Closed.Value && pickGate.CanPick;
            pickGate.ServerPickFor(Portcullis.PickSeconds * 0.25f, 2f);
            float half = pickGate.PickProgress.Value;
            pickGate.ServerPickFor(Portcullis.PickSeconds * 0.3f, 2f);
            yield return new WaitForSeconds(0.2f);
            bool sprung = !pickGate.Closed.Value;
            yield return new WaitForSeconds(Portcullis.PickOpenSeconds + 0.4f);
            bool shutAgain = pickGate != null && pickGate.Closed.Value;
            if (pickGate != null && pickGate.IsSpawned) pickGate.NetworkObject.Despawn();
            Log("gate lockpick", "shut " + shut + ", two hands: " + half.ToString("F2") + " after a quarter of the time, sprung " + sprung + ", shut again " + shutAgain + ", sides " + sides,
                shut && Mathf.Abs(half - 0.5f) < 0.02f && sprung && shutAgain && sides);
        }

        private IEnumerator CheckTide()
        {
            dc.ServerDebugTide();
            yield return new WaitForSeconds(0.3f);
            var floorSpot = DungeonDirector.Layout.StartRoom.Center + Vector3.up * 0.05f;
            Log("tide", "level " + DungeonDirector.TideLevel.ToString("F2") + ", slow " + DungeonDirector.WaterSlow(floorSpot).ToString("F2"), DungeonDirector.WaterSlow(floorSpot) < 1f);
        }

        private void CheckAnnexRooms()
        {
            mezz = 0;
            belf = 0;
            under = 0;
            perched = 0;
            ruins = 0;
            ramparts = 0;
            bad = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var vl = DungeonLayout.Generate(seed * 7919, 2 + seed % 6);
                foreach (var r in vl.Rooms)
                {
                    if (r.Feature == RoomFeature.Mezzanine) { mezz++; if (r.Decks.Count != 1 || r.Ramps.Count != 1) bad++; }
                    if (r.Feature == RoomFeature.Belfry) { belf++; if (r.Decks.Count != 2 || r.Ramps.Count != 2 || r.FeatureSpots.Count != 1) bad++; }
                    if (r.Feature == RoomFeature.Ruin) { ruins++; if (r.Raised.Count < 4) bad++; }
                    if (r.Feature == RoomFeature.Rampart) { ramparts++; if (r.Raised.Count != 2 || r.Ramps.Count != 2) bad++; }
                    if (r.Feature == RoomFeature.Undercroft) { under++; if (r.Decks.Count < 3 || r.Ramps.Count != 2 || r.Low.width < 10f) bad++; }
                    if (r.Feature != RoomFeature.Mezzanine && r.Feature != RoomFeature.Belfry && r.Feature != RoomFeature.Undercroft && r.Decks.Count > 0) { perched++; if (r.Ramps.Count != r.Decks.Count) bad++; }
                }
            }
            pits = 0;
            pitBad = 0;
            pitWhy = "";
            DungeonLayout.ForceFeatures = new[] { RoomFeature.Descent };
            for (int seed = 1; seed <= 12; seed++)
            {
                var pl = DungeonLayout.Generate(seed * 6271, seed % 2);
                foreach (var r in pl.Rooms)
                {
                    if (r.Feature != RoomFeature.Descent) continue;
                    pits++;
                    var perTier = new int[DungeonLayout.DescentTiers];
                    foreach (var sp in r.EnemySpawns)
                    {
                        int ti = DungeonLayout.DescentTierAt(r, sp);
                        if (ti < 0 || Mathf.Abs(sp.y - 0.1f - r.Tiers[ti].y) > 0.01f) { pitBad++; pitWhy = "spawn off its tier"; }
                        else perTier[ti]++;
                    }
                    if (r.Tiers.Count != DungeonLayout.DescentTiers || r.Flights.Count != DungeonLayout.DescentTiers || r.FeatureSpots.Count < 3) { pitBad++; pitWhy = "tiers " + r.Tiers.Count + " flights " + r.Flights.Count; }
                    if (perTier.Any(n => n == 0)) { pitBad++; pitWhy = "tier spawns " + string.Join("/", perTier); }
                    for (int fi = 0; fi < r.Flights.Count && fi < r.Tiers.Count; fi++)
                    {
                        var (flo, fhi, _) = r.Flights[fi];
                        float above = fi == 0 ? 0f : r.Tiers[fi - 1].y;
                        if (Mathf.Abs(flo.y - r.Tiers[fi].y) > 0.01f || Mathf.Abs(fhi.y - above) > 0.01f || DungeonLayout.DescentTierAt(r, flo) != fi) { pitBad++; pitWhy = "flight " + fi + " misplaced"; }
                    }
                    foreach (var spot in r.FeatureSpots)
                        if (DungeonLayout.DescentTierAt(r, spot) != DungeonLayout.DescentTiers - 1) { pitBad++; pitWhy = "chest off the bottom"; }
                }
            }
            DungeonLayout.ForceFeatures = null;

            vaults = 0;
            vaultBad = 0;
            vaultWhy = "";
            DungeonLayout.ForceUnderlevel = true;
            for (int seed = 1; seed <= 12; seed++)
            {
                var ul = DungeonLayout.Generate(seed * 4231, 1 + (seed % 2) * 3);
                if (DungeonLayout.Flooded(ul.Depth)) continue;
                var hub = ul.Undervault;
                var host = ul.Stairwell;
                if (hub == null || host == null) { vaultBad++; vaultWhy = "no undervault"; continue; }
                vaults++;
                var wards = ul.Rooms.Where(r => r.Feature == RoomFeature.Underward).ToList();
                int hubLinks = ul.Links.Count(l => l.A == hub.Id || l.B == hub.Id);
                if (wards.Count != 4 || hubLinks != 4 || wards.Any(w => w.FeatureSpots.Count != 1 || w.EnemySpawns.Count < 2)) { vaultBad++; vaultWhy = "wards " + wards.Count + " links " + hubLinks; }
                if (hub.EnemySpawns.Any(p => DungeonLayout.InWell(hub, p, 1f)) || host.EnemySpawns.Any(p => DungeonLayout.InWell(host, p, 1f))) { vaultBad++; vaultWhy = "spawn on the stair"; }
                if (ul.RoomAt(hub.Center + Vector3.up * 0.5f) != hub || ul.RoomAt(host.Center + Vector3.up * 0.5f) != host || !ul.InUnderlevel(wards[0].Center + Vector3.up)) { vaultBad++; vaultWhy = "level lookup"; }
                if (Mathf.Abs(DungeonLayout.StairFlight(host, DungeonLayout.StairFlights - 1).low.y - hub.Center.y) > 0.01f) { vaultBad++; vaultWhy = "stair does not reach the hub floor"; }
            }
            DungeonLayout.ForceUnderlevel = false;
            int annexes = 0, annexBad = 0, hostRooms = 0, hostsServed = 0;
            string annexWhy = "";
            var annexKinds = new System.Collections.Generic.HashSet<RoomFeature>();
            var annexHosts = new[] { RoomFeature.Gallery, RoomFeature.Belfry, RoomFeature.Mezzanine, RoomFeature.Terrace, RoomFeature.Descent };
            for (int seed = 1; seed <= 30; seed++)
            {
                DungeonLayout.ForceFeatures = new[] { annexHosts[seed % annexHosts.Length] };
                var al = DungeonLayout.Generate(seed * 3571, seed % 2);
                foreach (var hr in al.Rooms.Where(r => !r.Under && r.Kind == RoomKind.Combat && System.Array.IndexOf(annexHosts, r.Feature) >= 0))
                {
                    hostRooms++;
                    if (al.Rooms.Any(r => r.AnnexHost == hr)) hostsServed++;
                    foreach (var op in hr.Openings)
                        if (hr.Doors[op.Side] && Mathf.Abs(op.Along) < DungeonLayout.CorridorWidth + 0.5f) { annexBad++; annexWhy = "opening on the door of room " + hr.Id; }
                }
                foreach (var ax in al.Rooms.Where(r => r.AnnexHost != null))
                {
                    annexes++;
                    annexKinds.Add(ax.AnnexHost.Feature);
                    var axRect = new Rect(ax.Center.x - ax.Size.x / 2f, ax.Center.z - ax.Size.y / 2f, ax.Size.x, ax.Size.y);
                    foreach (var other in al.Rooms)
                    {
                        if (other == ax || other.Under) continue;
                        var oRect = new Rect(other.Center.x - other.Size.x / 2f, other.Center.z - other.Size.y / 2f, other.Size.x, other.Size.y);
                        if (axRect.Overlaps(oRect)) { annexBad++; annexWhy = "annex overlaps room " + other.Id + " (" + other.Feature + ")"; }
                    }
                    if (ax.AnnexHost.Openings.Count == 0 || ax.EnemySpawns.Count < 2 || ax.FeatureSpots.Count < 1) { annexBad++; annexWhy = "annex unfurnished"; }
                    if (ax.AnnexHost.Feature == RoomFeature.Descent && Mathf.Abs(ax.Center.y - DungeonLayout.DescentBottom) > 0.01f) { annexBad++; annexWhy = "pit annex off the bottom"; }
                }
            }
            DungeonLayout.ForceFeatures = null;
            Log("annex rooms", $"annexes {annexes} from {string.Join("/", annexKinds)}, raised rooms served {hostsServed}/{hostRooms}, bad {annexBad} {annexWhy}", annexes >= 12 && annexKinds.Count >= 4 && annexBad == 0 && hostsServed >= hostRooms * 0.8f);
        }

        private void CheckMoltenFloors()
        {
            int lavaRooms = 0;
            int lavaBad = 0;
            int plainLava = 0;
            rubbleWalls = 0;
            rubbleLinks = 0;
            rubbleBad = 0;
            var shapes = new System.Collections.Generic.HashSet<LavaShape>();
            string lavaWhy = "";
            for (int seed = 1; seed <= 12; seed++)
            {
                var ml = DungeonLayout.Generate(seed * 7919, seed % 2 == 0 ? 5 : 7);
                foreach (var lr in ml.Rooms.Where(r => r.Feature == RoomFeature.Lavafield))
                {
                    lavaRooms++;
                    shapes.Add(lr.Lava);
                    for (int side = 0; side < 4; side++)
                    {
                        if (!lr.Doors[side]) continue;
                        var d = DungeonLayout.Dir[side];
                        float reach = (d.x != 0 ? lr.Size.x : lr.Size.y) / 2f - DungeonLayout.LavaRim - 0.3f;
                        if (!DungeonLayout.OnRock(lr, lr.Center + new Vector3(d.x, 0f, d.y) * reach)) { lavaBad++; lavaWhy = "door " + side + " of room " + lr.Id + " has no bridge"; }
                    }
                    if (lr.Lava != LavaShape.River && !DungeonLayout.OnRock(lr, lr.Center)) { lavaBad++; lavaWhy = "no central island in room " + lr.Id; }
                    if (lr.Lava == LavaShape.River)
                    {
                        bool crossing = false;
                        var lowR = lr.Low;
                        bool flowsX = lowR.width > lowR.height;
                        for (float t = 0.1f; t < 0.9f && !crossing; t += 0.02f)
                        {
                            bool all = true;
                            for (float k = -0.05f; k <= 1.05f; k += 0.05f)
                            {
                                var q = flowsX ? new Vector3(lowR.xMin + lowR.width * t, 0f, lowR.yMin + lowR.height * k) : new Vector3(lowR.xMin + lowR.width * k, 0f, lowR.yMin + lowR.height * t);
                                if (!DungeonLayout.OnRock(lr, q)) { all = false; break; }
                            }
                            crossing = all;
                        }
                        if (!crossing) { lavaBad++; lavaWhy = "river in room " + lr.Id + " has no bridge across"; }
                    }
                    foreach (var sp in lr.EnemySpawns)
                        if (!DungeonLayout.OnRock(lr, sp) && Mathf.Abs(sp.y + DungeonLayout.LavaFloor - 0.1f) > 0.01f) { lavaBad++; lavaWhy = "spawn above the lava in room " + lr.Id; }
                }
                var pl = DungeonLayout.Generate(seed * 7919, 4);
                plainLava += pl.Rooms.Count(r => r.Feature == RoomFeature.Lavafield);
                foreach (var link in pl.Links)
                {
                    var ra = pl.Rooms[link.A]; var rb = pl.Rooms[link.B];
                    if (ra.Kind != RoomKind.Start && rb.Kind != RoomKind.Start && ra.Kind != RoomKind.Boss && rb.Kind != RoomKind.Boss && !ra.Under && !rb.Under) rubbleLinks++;
                }
                rubbleWalls += pl.RubbleWalls.Count;
                foreach (var wall in pl.RubbleWalls)
                    if (pl.StartRoom.Contains(wall.At, 3f) || (pl.BossRoom != null && pl.BossRoom.Contains(wall.At, 1f))) rubbleBad++;
            }
            Log("molten floors", $"lava rooms {lavaRooms} on floors 6/8 ({string.Join("/", shapes)}), {plainLava} elsewhere, bad {lavaBad} {lavaWhy}, theme {DungeonTheme.ForDepth(5).Name}", lavaRooms >= 12 && shapes.Count == 3 && plainLava == 0 && lavaBad == 0);
        }

        private void CheckRubblePlacement()
        {
            float rubbleShare = rubbleLinks > 0 ? rubbleWalls / (float)rubbleLinks : 0f;
            Log("rubble placement", $"{rubbleWalls} walls over {rubbleLinks} eligible corridors ({rubbleShare:P0}), bad {rubbleBad}", rubbleShare > 0.15f && rubbleShare < 0.5f && rubbleBad == 0);
        }

        private void CheckSinkholeLayout()
        {
            int sinkholes = 0, sinkBad = 0, sinkShallow = 0;
            string sinkWhy = "";
            for (int seed = 1; seed <= 40; seed++)
            {
                var sl = DungeonLayout.Generate(seed * 6151, 1 + seed % 9);
                foreach (var sr in sl.Rooms.Where(r => r.Feature == RoomFeature.Sinkhole))
                {
                    sinkholes++;
                    if (sr.Pit.width < 8f || sr.Pit.height < 8f) { sinkBad++; sinkWhy = "small pit in room " + sr.Id; }
                    foreach (var sp in sr.EnemySpawns)
                        if (sr.Hollow.Contains(new Vector2(sp.x, sp.z), true)) { sinkBad++; sinkWhy = "spawn on the tiles in room " + sr.Id; }
                }
                sinkShallow += DungeonLayout.Generate(seed * 6151, 0).Rooms.Count(r => r.Feature == RoomFeature.Sinkhole);
                for (int fd = 0; fd <= 9; fd++) if (DungeonLayout.Flooded(fd)) sinkShallow += DungeonLayout.Generate(seed * 6151, fd).Rooms.Count(r => r.Feature == RoomFeature.Sinkhole);
            }
            Log("sinkhole layout", $"sinkholes {sinkholes}, on floor 1 or flooded floors {sinkShallow}, bad {sinkBad} {sinkWhy}", sinkholes >= 2 && sinkShallow == 0 && sinkBad == 0);
        }

        private void CheckLayoutPlans()
        {
            int planBad = 0, loops = 0, loopFloors = 0, crosses = 0, crossFloors = 0, wings = 0, wingFloors = 0;
            string planWhy = "";
            var plans = new System.Collections.Generic.HashSet<LayoutPlan>();
            for (int seed = 1; seed <= 12; seed++)
                for (int pd = 0; pd <= 9; pd++)
                {
                    var lay = DungeonLayout.Generate(seed * 4099 + pd * 31, pd);
                    plans.Add(lay.Plan);
                    if (!lay.AllReachable()) { planBad++; planWhy = $"floor {pd + 1} seed {seed}: a room is cut off"; }
                    if (lay.DoorCount(lay.BossRoom) != 1) { planBad++; planWhy = $"floor {pd + 1} seed {seed}: the guardian room has {lay.DoorCount(lay.BossRoom)} doors"; }
                    var cells = new System.Collections.Generic.HashSet<Vector2Int>();
                    foreach (var r in lay.Rooms)
                        if (!r.Under && r.AnnexHost == null && !cells.Add(r.Cell)) { planBad++; planWhy = $"floor {pd + 1} seed {seed}: two rooms share cell {r.Cell}"; }
                    if (lay.Plan == LayoutPlan.Cruciform)
                    {
                        crossFloors++;
                        if (lay.Crossing != null && lay.DoorCount(lay.Crossing) == 4 && lay.Crossing.Feature == RoomFeature.GreatHall) crosses++;
                    }
                    else if (lay.Plan == LayoutPlan.Procession)
                    {
                        wingFloors++;
                        bool paired = lay.Rooms.Exists(h => h.Kind == RoomKind.Combat && Enumerable.Range(0, 2).Any(sd =>
                            lay.Links.Any(l => SideOf(lay, l, h, sd)) && lay.Links.Any(l => SideOf(lay, l, h, sd + 2))));
                        if (paired && lay.Antechamber != null && lay.Antechamber.Feature == RoomFeature.GreatHall) wings++;
                    }
                    else
                    {
                        loopFloors++;
                        if (lay.HasLoop()) loops++;
                    }
                }
            Log("layout plans", $"plans {plans.Count}, loops on {loops}/{loopFloors} catacomb/cistern/abyss floors, crossings {crosses}/{crossFloors}, palace wings {wings}/{wingFloors}, bad {planBad} {planWhy}",
                planBad == 0 && plans.Count == 5 && loops >= loopFloors * 0.6f && crosses >= crossFloors * 0.8f && wings >= wingFloors * 0.7f);
        }

        private void CheckUndervaultLayout()
        {
            Log("undervault layout", $"vaults {vaults} bad {vaultBad} {vaultWhy}", vaults >= 6 && vaultBad == 0);
        }

        private void CheckBattlePitLayout()
        {
            Log("battle pit layout", $"pits {pits} bad {pitBad} {pitWhy}", pits >= 12 && pitBad == 0);
        }

        private IEnumerator CheckNoWallClimbing()
        {
            var thin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bool climbed = false; float topY = 0f;
            foreach (float h in new[] { 1.2f, 1.6f, 2.0f })
            {
                thin.transform.position = blockAt + Vector3.up * (h / 2f - 0.8f);
                thin.transform.localScale = new Vector3(8f, h, 0.6f);
                vm.Teleport(thin.transform.position + new Vector3(0f, -h / 2f - 0.15f, -0.85f), Quaternion.LookRotation(Vector3.forward));
                Physics.SyncTransforms();
                yield return new WaitForFixedUpdate();
                for (int jumpTry = 0; jumpTry < 3; jumpTry++) { if (vm.TryMantle()) climbed = true; yield return new WaitForFixedUpdate(); }
                topY = Mathf.Max(topY, local.transform.position.y);
            }
            Destroy(thin);
            vm.Teleport(vsr.Center + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.3f);
            Log("no wall climbing", "thin walls climbed " + climbed + ", highest y " + topY.ToString("F2"), !climbed);
        }

        private void CheckMantle()
        {
            Log("mantle", "began " + began + ", on top " + onTop + " (y " + local.transform.position.y.ToString("F1") + "), tall wall refused " + refused + (began ? "" : ", refused because " + mantleWhy), began && onTop && refused);
        }

        private void CheckVerticality()
        {
            Log("verticality", "mezzanines " + mezz + " belfries " + belf + " undercrofts " + under + " perched rooms " + perched + " ruins " + ruins + " ramparts " + ramparts + " malformed " + bad + ", " + drop.ToString("0.0") + " m fall left " + afterFall.ToString("0.00") + ", leaps " + leaps + " landed " + landed,
                mezz > 0 && belf > 0 && under > 0 && perched > 0 && ruins > 0 && ramparts > 0 && bad == 0 && (drop < 4.8f || afterFall < 0.99f) && afterFall > 0.5f && leaps == 1 && landed);
        }

        private IEnumerator CheckClimbingRope()
        {
            if (net.IsServer && local != null && DungeonDirector.Instance.Floor.Value.y >= 1)
            {
                var rd = DungeonDirector.Instance;
                int depthNow = rd.Floor.Value.y;
                rd.ServerDebugStartFloor(depthNow);
                yield return new WaitForSeconds(2f);
                var rpr = local.GetComponent<PlayerProgress>();
                rpr.Rope.Value = true;
                var rway = DungeonDirector.Layout.WaystonePosition;
                local.GetComponent<FirstPersonMotor>().Teleport(rway + (DungeonDirector.Layout.StartRoom.Center - rway).normalized * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.3f);
                bool could = rpr.CanUseRope;
                rpr.UseRopeRpc();
                for (float t = 0f; t < 5f && !DungeonDirector.InLobby; t += 0.2f) yield return new WaitForSeconds(0.2f);
                yield return new WaitForSeconds(0.5f);
                Log("climbing rope", "could " + could + ", in camp " + DungeonDirector.InLobby + ", next depth " + rd.NextDepth.Value + " (was " + depthNow + "), rope used " + !rpr.Rope.Value,
                    could && DungeonDirector.InLobby && rd.NextDepth.Value == depthNow && !rpr.Rope.Value);
                rd.ServerDebugStartFloor(depthNow);
                yield return new WaitForSeconds(2f);
            }
        }

        private void CheckTrapsIgnoreDodge()
        {
            pl = local.GetComponent<PlayerLife>();
            pp = local.GetComponent<PlayerProgress>();
            var meH = local.GetComponent<Health>();
            meH.Shield.Value = 0f;
            pd0 = pl.PerfectDodges;
            pl.ServerDebugDodge();
            float hp0 = meH.Current.Value;
            meH.ServerDamage(30f, local.transform.position + local.transform.forward * 2f, ulong.MaxValue);
            untouched = meH.Current.Value >= hp0;
            pl.ServerDebugDodge();
            float hpTrap = meH.Current.Value;
            meH.Unavoidable().ServerDamage(30f, local.transform.position + Vector3.down, ulong.MaxValue);
            Log("traps ignore dodge", "a trap hit during dodge frames took " + (hpTrap - meH.Current.Value).ToString("F0"), meH.Current.Value < hpTrap);
        }

        private void CheckTrapSpacing()
        {
            System.Func<Vector3, Vector3> TgFlat = q => new Vector3(q.x, 0f, q.z);
            var tgLay = DungeonDirector.Layout;
            var tgBeds = new System.Collections.Generic.List<Vector3>();
            foreach (var tgSt in SpikeTrap.All) if (tgSt != null) tgBeds.Add(tgSt.transform.position);
            float tgClosest = float.MaxValue; string tgPair = "none";
            for (int tgI = 0; tgI < tgBeds.Count; tgI++)
            {
                for (int tgK = tgI + 1; tgK < tgBeds.Count; tgK++)
                {
                    float tgD = Vector3.Distance(TgFlat(tgBeds[tgI]), TgFlat(tgBeds[tgK])) - SpikeTrap.Reach * 2f;
                    if (tgD < tgClosest) { tgClosest = tgD; tgPair = "bed-bed"; }
                }
                if (tgLay != null)
                    foreach (var tgV in tgLay.FlameTraps)
                    {
                        float tgD = Vector3.Distance(TgFlat(tgBeds[tgI]), TgFlat(tgV.At)) - SpikeTrap.Reach - FlameJet.HalfWidth;
                        if (tgD < tgClosest) { tgClosest = tgD; tgPair = "bed-vent"; }
                    }
            }
            Log("trap spacing", tgBeds.Count + " beds, " + (tgLay != null ? tgLay.FlameTraps.Count : 0) + " vents, closest gap " + (tgClosest == float.MaxValue ? "n/a" : tgClosest.ToString("F1")) + " m (" + tgPair + ")",
                tgClosest >= SpikeTrap.MinGap - 0.6f);
        }

        private IEnumerator CheckProvingPath()
        {
            if (net.IsServer && NetworkPlayer.Local != null && DungeonDirector.Instance != null)
            {
                var td = DungeonDirector.Instance;
                var tme = NetworkPlayer.Local;
                var tmotor = tme.GetComponent<FirstPersonMotor>();
                td.ServerDebugTutorial();
                yield return new WaitForSeconds(2.5f);
                var tl = DungeonDirector.Layout;
                bool tIn = DungeonDirector.InTutorial && tl != null && tl.Rooms.Count == DungeonLayout.TutorialRooms;
                int tOthers = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Count(e => !e.IsDead && !(e is BossBrain));
                var tBoss = BossBrain.Active;
                string tBossName = tBoss != null ? tBoss.DisplayName : null;
                bool tNoLoot = tBoss != null && tBoss.NoLoot;
                bool tGatesShut = td.TutorialGates.Count == DungeonLayout.TutorialRooms - 1 && td.TutorialGates.All(g => g != null && g.Closed.Value);
                float tScale = Health.FloorPlayerDamageScale;
                var tProblems = new System.Collections.Generic.List<string>();
                for (int li = 0; li < DungeonLayout.TutorialRooms - 1 && tIn; li++)
                {
                    if (td.TutStep.Value != li) { tProblems.Add("lesson " + li + " not under way (" + td.TutStep.Value + ")"); break; }
                    td.ServerDebugMeetLesson();
                    for (float t = 0f; t < 3f && !td.TutDone.Value; t += 0.2f) yield return new WaitForSeconds(0.2f);
                    if (!td.TutDone.Value || td.TutorialGates[li].Closed.Value) { tProblems.Add("lesson " + li + " met " + td.TutDone.Value + ", gate shut " + td.TutorialGates[li].Closed.Value); break; }
                    var nr = tl.Rooms[li + 1];
                    var tat = nr.Center + Vector3.back * (nr.Size.y / 2f - 3f) + Vector3.up * 0.1f;
                    tmotor.Teleport(tat, Quaternion.LookRotation(Vector3.forward));
                    for (float t = 0f; t < 3f && td.TutStep.Value != li + 1; t += 0.2f) yield return new WaitForSeconds(0.2f);
                    yield return new WaitForSeconds(0.4f);
                    var nl = (DungeonDirector.Lesson)(li + 1);
                    if (td.TutStep.Value != li + 1) { tProblems.Add("lesson " + (li + 1) + " did not begin"); break; }
                    if (nl == DungeonDirector.Lesson.Attack && FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None).Length < 3) tProblems.Add("no dummies");
                    if ((nl == DungeonDirector.Lesson.Dodge || nl == DungeonDirector.Lesson.Abilities || nl == DungeonDirector.Lesson.Telegraphs || nl == DungeonDirector.Lesson.Shields
                        || nl == DungeonDirector.Lesson.Potions || nl == DungeonDirector.Lesson.Ultimate) && td.TutorialFoesAlive == 0) tProblems.Add("no foes for " + nl);
                    if (nl == DungeonDirector.Lesson.Loot && td.TutorialChest == null) tProblems.Add("no chest");
                    if (nl == DungeonDirector.Lesson.Potions && tme.GetComponent<Flasks>().Count(Flasks.Kind.Health) < 2) tProblems.Add("no potions");
                    if (nl == DungeonDirector.Lesson.Ultimate && !tme.GetComponent<Ultimates>().Ready) tProblems.Add("ultimate not charged");
                }
                bool tGuardian = tIn && td.TutStep.Value == (byte)DungeonDirector.Lesson.Guardian;
                if (tGuardian)
                {
                    var br = tl.BossRoom;
                    tmotor.Teleport(br.Center + Vector3.back * 8f + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                    yield return new WaitForSeconds(1f);
                    td.ServerDebugMeetLesson();
                    for (float t = 0f; t < DungeonDirector.TutorialEndDelay + 6f && !DungeonDirector.InLobby; t += 0.2f) yield return new WaitForSeconds(0.2f);
                }
                yield return new WaitForSeconds(1f);
                Log("proving path", "on the path " + tIn + ", other foes at the start " + tOthers + ", guardian " + (tBossName != null ? tBossName + " (no loot " + tNoLoot + ")" : "none")
                    + ", gates shut " + tGatesShut + ", taken x" + tScale.ToString("F2") + ", reached the guardian " + tGuardian + ", back at camp " + DungeonDirector.InLobby
                    + ", damage scale after x" + Health.FloorPlayerDamageScale.ToString("F2") + (tProblems.Count > 0 ? "; " + string.Join("; ", tProblems) : ""),
                    tIn && tOthers == 0 && tBossName != null && tNoLoot && tGatesShut && Mathf.Abs(tScale - DungeonDirector.TutorialTaken) < 0.01f && tGuardian
                    && DungeonDirector.InLobby && Mathf.Approximately(Health.FloorPlayerDamageScale, 1f) && tProblems.Count == 0);
            }
        }
    }
}
