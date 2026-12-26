using System.Collections;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Progression;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        public void Screenshots(string dir, NetworkLauncher launcher) => StartCoroutine(ShotSequence(dir, launcher));

        public void TalkShots(string dir, NetworkLauncher launcher) => StartCoroutine(TalkShotSequence(dir, launcher));

        public void IxShots(string dir, NetworkLauncher launcher) => StartCoroutine(IxShotSequence(dir, launcher));

        private IEnumerator IxShotSequence(string dir, NetworkLauncher launcher)
        {
            Progression.Cosmetics.TestMode = true;
            DungeonDirector.TestMode = true;
            UI.Journal.TestMode = true;
            Progression.Deeds.TestMode = true;
            System.IO.Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(2f);
            launcher.StartHost();
            yield return new WaitForSeconds(3f);
            var local = NetworkPlayer.Local;
            if (local == null) { Application.Quit(1); yield break; }
            local.GetComponent<UI.CharacterSelect>().Close();
            var dc = DungeonDirector.Instance;
            dc.ServerDebugStartFloor(1);
            yield return new WaitForSeconds(5f);
            var motor = local.GetComponent<FirstPersonMotor>();
            motor.enabled = false;
            var hp = local.GetComponent<Health>();
            hp.IncomingModifiers.Add((d, f) => 0f);

            {
                DungeonLayout.ForceFeatures = new[] { RoomFeature.Ruin, RoomFeature.Rampart, RoomFeature.Belfry, RoomFeature.Mezzanine, RoomFeature.Undercroft };
                dc.ServerDebugStartFloor(2);
                yield return new WaitForSeconds(5f);
                DungeonLayout.ForceFeatures = null;
                foreach (var e in EnemyBrain.All.ToArray()) if (e != null && !e.IsDead && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                void VStand(Vector3 at, Vector3 look, float pitch)
                {
                    var f = look - at; f.y = 0f;
                    motor.Teleport(at, Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : Vector3.forward));
                    motor.SetPitch(pitch);
                }
                var vl = DungeonDirector.Layout;
                var bel = vl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Belfry);
                if (bel != null)
                {
                    var bc = bel.Center;
                    var corner = bc + new Vector3(bel.Size.x * 0.42f, 0.1f, -bel.Size.y * 0.42f);
                    VStand(corner, bc, -22f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "vx_1_belfry_floor"); yield return SamplePerf("vx_1_belfry_floor");
                    VStand(corner + new Vector3(-bel.Size.x * 0.84f, 0f, bel.Size.y * 0.84f), bc, -22f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "vx_2_belfry_floor_other");
                    if (bel.FeatureSpots.Count > 0)
                    {
                        var loft = bel.FeatureSpots[0];
                        var toC = bc - loft; toC.y = 0f;
                        VStand(loft + toC.normalized * 1.2f + Vector3.up * 0.1f, bc, 28f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "vx_3_belfry_loft_down");
                    }
                }
                var mz = vl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Mezzanine);
                if (mz != null && mz.Decks.Count > 0)
                {
                    var (dr, top) = mz.Decks[0];
                    var deckC = new Vector3(dr.center.x, top, dr.center.y);
                    var away = mz.Center - new Vector3(dr.center.x, 0f, dr.center.y); away.y = 0f; away.Normalize();
                    var floorAt = mz.Center + away * (Mathf.Min(mz.Size.x, mz.Size.y) * 0.4f) + Vector3.up * 0.1f;
                    VStand(floorAt, new Vector3(dr.center.x, 0f, dr.center.y), -10f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "vx_4_mezzanine"); yield return SamplePerf("vx_4_mezzanine");
                    VStand(new Vector3(dr.center.x, 0.1f, dr.center.y) + away * 1.5f, mz.Center, 0f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "vx_5_mezzanine_under");

                    var camAt = mz.Center + away * 2f + Vector3.up * 0.1f;
                    var jumper = dc.ServerDebugSpawn("skeleton", deckC + away * (dr.width < dr.height ? dr.width : dr.height) * 0.3f, false);
                    VStand(camAt + away * 6f, jumper != null ? jumper.transform.position : deckC, -8f);
                    yield return new WaitForSeconds(0.6f);
                    if (jumper != null)
                    {
                        jumper.ServerDebugLeap(UnityEngine.AI.NavMesh.SamplePosition(camAt, out var lh, 3f, UnityEngine.AI.NavMesh.AllAreas) ? lh.position : camAt);
                        yield return new WaitForSeconds(EnemyBrain.LeapCrouch + EnemyBrain.LeapFlight * 0.45f);
                        yield return Shot(dir, "vx_6_leap");
                        yield return new WaitForSeconds(1f);
                        jumper.GetComponent<Health>().ServerDamage(1e6f, jumper.transform.position);
                    }
                    VStand(deckC + Vector3.up * 0.1f - away * 1f + new Vector3(away.z, 0f, -away.x) * 3f, mz.Center, 18f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "vx_7_mezzanine_top");
                }
                var uc = vl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Undercroft);
                if (uc != null)
                {
                    VStand(uc.Center + new Vector3(uc.Size.x * 0.44f, 0.1f, uc.Size.y * 0.44f), uc.Center, 20f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "vx_8_undercroft"); yield return SamplePerf("vx_8_undercroft");
                    VStand(uc.Center + new Vector3(uc.Size.x * 0.25f, -DungeonLayout.UndercroftDepth + 0.1f, -uc.Size.y * 0.3f), uc.Center, -12f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "vx_9_undercroft_pit");
                }
                foreach (var (feat, shot) in new[] { (RoomFeature.Ruin, "vx_11_ruin"), (RoomFeature.Rampart, "vx_12_rampart") })
                {
                    var fr = vl.Rooms.FirstOrDefault(r => r.Feature == feat);
                    if (fr == null) continue;
                    VStand(fr.Center + new Vector3(fr.Size.x * 0.42f, 0.1f, -fr.Size.y * 0.42f), fr.Center, 6f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, shot);
                    yield return SamplePerf(shot);
                    VStand(fr.Center + new Vector3(-fr.Size.x * 0.42f, 0.1f, fr.Size.y * 0.42f), fr.Center, 6f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, shot + "_b");
                }
                var pr = vl.Rooms.FirstOrDefault(r => r.Feature != RoomFeature.Mezzanine && r.Feature != RoomFeature.Belfry && r.Feature != RoomFeature.Undercroft && r.Decks.Count > 0);
                if (pr != null)
                {
                    var (pdr, ptop) = pr.Decks[0];
                    var toward = pr.Center - new Vector3(pdr.center.x, 0f, pdr.center.y); toward.y = 0f; toward.Normalize();
                    VStand(new Vector3(pdr.center.x, 0.1f, pdr.center.y) + toward * 9f, new Vector3(pdr.center.x, 0f, pdr.center.y), -10f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "vx_10_perch");
                }
                dc.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(5f);
            }
            var layout = DungeonDirector.Layout;
            var room = layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Combat && r.Feature == RoomFeature.None)
                ?? layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Combat && (r.Feature == RoomFeature.GreatHall || r.Feature == RoomFeature.Crypt || r.Feature == RoomFeature.Library || r.Feature == RoomFeature.Lightless || r.Feature == RoomFeature.Ritual))
                ?? layout.Rooms.First(r => r.Kind == RoomKind.Combat);
            var c = room.Center;
            Vector3 On(float x, float z) => UnityEngine.AI.NavMesh.SamplePosition(c + new Vector3(x, 0f, z), out var h, 3f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : c + new Vector3(x, 0f, z);
            void ClearFoes() { foreach (var e in EnemyBrain.All.ToArray()) if (e != null && !e.IsDead && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position); }
            void Stand(Vector3 at, Vector3 look, float pitch)
            {
                var f = look - at; f.y = 0f;
                motor.Teleport(at + Vector3.up * 0.1f, Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : Vector3.forward));
                motor.SetPitch(pitch);
            }
            ClearFoes();
            var eye = On(0f, -6f);
            Stand(eye, c, 14f);
            yield return new WaitForSeconds(1f);

            var j1 = dc.ServerDebugBreakable(Breakable.Kind.OilJar, On(-1.6f, 1f));
            var j2 = dc.ServerDebugBreakable(Breakable.Kind.OilJar, On(0.6f, 1.6f));
            var bowl = dc.ServerDebugBreakable(Breakable.Kind.FireBowl, On(2.8f, 1f));
            yield return new WaitForSeconds(0.6f);
            yield return Shot(dir, "ix_1_oil_props");
            j1.Health.ServerDamage(10f, eye, local.NetworkObjectId);
            j2.Health.ServerDamage(10f, eye, local.NetworkObjectId);
            yield return new WaitForSeconds(0.8f);
            yield return Shot(dir, "ix_2_oil_spilled");
            var foe = dc.ServerDebugSpawn("skeleton", On(-1f, 1.4f), false);
            if (foe != null) foe.ServerStun(20f);
            bowl.Health.ServerDamage(50f, On(4f, 0f), local.NetworkObjectId);
            yield return new WaitForSeconds(1.2f);
            yield return Shot(dir, "ix_3_oil_burning");
            yield return new WaitForSeconds(2.5f);
            yield return Shot(dir, "ix_3b_oil_burning_later");
            ClearFoes();
            foreach (var s in OilSlick.All.ToArray()) if (s != null && s.IsSpawned) s.NetworkObject.Despawn();
            yield return new WaitForSeconds(0.5f);

            var pAt = On(0f, 3f);
            var pillar = dc.ServerDebugBreakable(Breakable.Kind.CrackedPillar, pAt);
            var p2 = dc.ServerDebugSpawn("skeleton", pAt + (pAt - eye).normalized * 2.6f, false);
            if (p2 != null) p2.ServerStun(20f);
            Stand(On(-4f, -3f), pAt + Vector3.up * 2f, 4f);
            yield return new WaitForSeconds(0.8f);
            yield return Shot(dir, "ix_4_pillar");
            pillar.Health.ServerDamage(1e4f, eye + Vector3.up, local.NetworkObjectId);
            yield return new WaitForSeconds(0.3f);
            yield return Shot(dir, "ix_5_pillar_warning");
            yield return new WaitForSeconds(1.2f);
            yield return Shot(dir, "ix_6_pillar_fallen");
            ClearFoes();

            var hang = On(3f, -2f);
            var wall = c + new Vector3(room.Size.x / 2f - 1f, 0f, -2f);
            var ch = dc.ServerDebugChandelier(wall, hang);
            var under = dc.ServerDebugSpawn("skeleton", hang, false);
            if (under != null) under.ServerStun(20f);
            Stand(On(-3f, -7f), hang + Vector3.up * 3f, -12f);
            yield return new WaitForSeconds(1f);
            yield return Shot(dir, "ix_7_chandelier");
            Stand(On(2f, -7f), wall, 0f);
            yield return new WaitForSeconds(0.4f);
            yield return Shot(dir, "ix_7b_chandelier_cleat");
            Stand(On(-3f, -7f), hang, 12f);
            ch.ServerDebugDrop(local.NetworkObjectId);
            yield return new WaitForSeconds(0.35f);
            yield return Shot(dir, "ix_8a_chandelier_falling");
            yield return new WaitForSeconds(1f);
            yield return Shot(dir, "ix_8_chandelier_fallen");
            ClearFoes();

            var vc = On(-4f, 4f);
            var vigil = dc.ServerDebugVigil(vc);
            Stand(vc + new Vector3(0f, 0f, -6.5f), vc, 12f);
            yield return new WaitForSeconds(0.5f);
            var prog = local.GetComponent<PlayerProgress>();
            for (int i = 0; i < 3; i++) vigil[i].ServerLight(prog);
            yield return new WaitForSeconds(0.6f);
            yield return Shot(dir, "ix_9_vigil_three_lit");
            vigil[3].ServerLight(prog);
            yield return new WaitForSeconds(0.8f);
            yield return Shot(dir, "ix_10_vigil_kept");

            var cageAt = On(3f, 5f);
            var standAt = On(3f, 0.5f);
            var cage = dc.ServerDebugPrisoner(cageAt, Quaternion.LookRotation(standAt - cageAt));
            Stand(standAt, cageAt + Vector3.up * 1f, 8f);
            yield return new WaitForSeconds(1.2f);
            yield return Shot(dir, "ix_11_prisoner_caged");
            cage.ServerOpen(true);
            var near = dc.ServerDebugSpawn("skeleton", On(0f, 2.5f), false);
            if (near != null) { near.ServerStun(20f); near.GetComponent<Health>().ServerSetMax(3000f, refill: true); }
            yield return new WaitForSeconds(2.5f);
            Stand(On(5.5f, -1.5f), cage.transform.position + Vector3.up, 6f);
            yield return new WaitForSeconds(0.3f);
            yield return Shot(dir, "ix_12_prisoner_freed");

            var room2 = layout.Rooms.FirstOrDefault(r => r != room && r.Kind == RoomKind.Side && r.Feature == RoomFeature.None && r.Holes.Count == 0)
                ?? layout.Rooms.FirstOrDefault(r => r != room && r.Kind == RoomKind.Side && r.Feature == RoomFeature.None)
                ?? layout.Rooms.FirstOrDefault(r => r != room && r.Kind == RoomKind.Side)
                ?? layout.Rooms.FirstOrDefault(r => r != room && r.Kind == RoomKind.Combat);
            Debug.Log("[IxShots] puzzle room " + (room2 != null ? room2.Kind + " " + room2.Feature + " " + room2.Size : "none"));
            if (room2 != null)
            {
                var c2 = room2.Center;
                Vector3 On2(float x, float z) => UnityEngine.AI.NavMesh.SamplePosition(c2 + new Vector3(x, 0f, z), out var h, 3f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : c2 + new Vector3(x, 0f, z);
                foreach (var e in EnemyBrain.All.ToArray()) if (e != null && !e.IsDead && !(e is BossBrain) && Vector3.Distance(e.transform.position, c2) < 16f) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                var pw = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Watchers, c2, c2 + new Vector3(0f, 0f, 5.5f));
                Stand(On2(0f, -6.5f), c2 + Vector3.up * 0.5f, 18f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "ix_13_watchers");
                var sts = PuzzleStatue.All.Where(s => s != null && s.Group.Value == pw.RoomId.Value).ToList();
                for (int k = 0; k < sts.Count - 1; k++) for (int t = 0; t < 4 && !sts[k].Watching; t++) sts[k].ServerTurn(true);
                yield return new WaitForSeconds(0.9f);
                yield return Shot(dir, "ix_14_watchers_three");
                if (sts.Count > 0) { var last = sts[sts.Count - 1]; Stand(On2(-2.5f, -1.5f), last.transform.position + Vector3.up * 1.6f, -6f); }
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "ix_14b_watcher_close");
                if (sts.Count > 0) for (int t = 0; t < 4 && !sts[sts.Count - 1].Watching; t++) sts[sts.Count - 1].ServerTurn(true);
                Stand(On2(0f, -1.5f), c2 + new Vector3(0f, 0.6f, 5.5f), 10f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "ix_15_watchers_open");
                foreach (var s in sts) if (s != null && s.IsSpawned) s.NetworkObject.Despawn();
                foreach (var cst in FindObjectsByType<Chest>(FindObjectsSortMode.None)) if (cst != null && cst.IsSpawned && Vector3.Distance(cst.transform.position, c2) < 9f) cst.NetworkObject.Despawn();
                if (pw.IsSpawned) pw.NetworkObject.Despawn();
                var pcm = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Chimes, c2, c2 + new Vector3(0f, 0f, 5.5f));
                Stand(On2(0f, -6.5f), c2 + Vector3.up * 0.5f, 22f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "ix_16_chimes");
                pcm.ServerReplay(0.0);
                yield return new WaitForSeconds(PuzzleRoom.Lead + 0.12f);
                yield return Shot(dir, "ix_17_chimes_first_note");
                for (int k = 0; k < pcm.Length.Value; k++) pcm.ServerStep(pcm.NoteAt(k));
                Stand(On2(0f, -1f), c2 + new Vector3(0f, 0.6f, 5.5f), 10f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "ix_18_chimes_open");

                foreach (var cst in FindObjectsByType<Chest>(FindObjectsSortMode.None)) if (cst != null && cst.IsSpawned && Vector3.Distance(cst.transform.position, c2) < 9f) cst.NetworkObject.Despawn();
                if (pcm.IsSpawned) pcm.NetworkObject.Despawn();

                foreach (var hh in FindObjectsByType<Health>(FindObjectsSortMode.None)) if (hh != null && hh.Team == Team.Allies && hh.NetworkObject != null && hh.NetworkObject.IsSpawned) hh.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.3f);
                var pmr = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Mirrors, c2, c2 + new Vector3(0f, 0f, 5.5f));
                Stand(On2(0f, -6.8f), c2 + Vector3.up * 0.6f, 14f);
                yield return new WaitForSeconds(1f);
                yield return Shot(dir, "ix_19_mirrors_dark");
                var mrs = PuzzleMirror.All.Where(m => m != null && m.Group.Value == pmr.RoomId.Value).ToList();
                if (mrs.Count > 0 && mrs[0].State.Value != mrs[0].SolutionState) mrs[0].ServerTurn(true);
                Stand(On2(-4.5f, -4.5f), c2 + Vector3.up * 0.8f, 10f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "ix_20_mirrors_turning");
                foreach (var m in mrs) if (m.State.Value != m.SolutionState) m.ServerTurn(true);
                Stand(On2(0f, -6.8f), c2 + Vector3.up * 0.6f, 14f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "ix_21_mirrors_lit");

                foreach (var cst in FindObjectsByType<Chest>(FindObjectsSortMode.None)) if (cst != null && cst.IsSpawned && Vector3.Distance(cst.transform.position, c2) < 9f) cst.NetworkObject.Despawn();
                foreach (var m in mrs) if (m != null && m.IsSpawned) m.NetworkObject.Despawn();
                if (pmr.IsSpawned) pmr.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.3f);
                var psc = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Scales, c2, c2 + new Vector3(0f, 0f, 5.5f));
                Stand(On2(0f, -6.8f), c2 + Vector3.up * 1.2f, 12f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "ix_22_scales");
                var urns = Carryable.All.OfType<ScaleWeight>().Where(u => u != null && u.Group.Value == psc.RoomId.Value).ToList();
                var pick = ScaleAnswer(urns, psc.Target.Value);
                if (pick.Count > 0) { var wrong = urns.FirstOrDefault(u => !pick.Contains(u)); if (wrong != null) wrong.ServerDrop(psc.LoadPan); }
                Stand(On2(3.2f, -3.8f), psc.LoadPan + Vector3.up * 0.9f, 10f);
                yield return new WaitForSeconds(1.4f);
                yield return Shot(dir, "ix_23_scales_tipped");
                foreach (var u in urns) if (!pick.Contains(u)) u.ServerDrop(c2 + new Vector3(-3f, 0f, -3f));
                foreach (var u in pick) u.ServerDrop(psc.LoadPan);
                Stand(On2(0f, -6.8f), c2 + Vector3.up * 1.2f, 12f);
                yield return new WaitForSeconds(2.2f);
                yield return Shot(dir, "ix_24_scales_level");
            }

            {
                ClearFoes();
                local.GetComponent<PlayerDebuffs>().ServerCleanse();
                int cpShots = 0;
                var cpKinds = new System.Collections.Generic.HashSet<World.Centrepieces.Kind>();
                foreach (var cr in layout.Rooms)
                {
                    var kind = World.Centrepieces.Of(cr);
                    if (kind == World.Centrepieces.Kind.None || cpShots >= 5 || !cpKinds.Add(kind)) continue;
                    var cc = cr.Center;
                    var from = UnityEngine.AI.NavMesh.SamplePosition(cc + new Vector3(cr.Size.x * 0.32f, 0f, -cr.Size.y * 0.32f), out var fh, 3f, UnityEngine.AI.NavMesh.AllAreas) ? fh.position : cc + new Vector3(4f, 0f, -4f);
                    Stand(from, cc + Vector3.up, 6f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "ix_25_centre_" + kind + "_" + cpShots);
                    var nearFrom = cc + (from - cc).normalized * (World.Centrepieces.Radius(kind) + 4f);
                    if (UnityEngine.AI.NavMesh.SamplePosition(nearFrom, out var nh, 2f, UnityEngine.AI.NavMesh.AllAreas)) nearFrom = nh.position;
                    Stand(nearFrom, cc + Vector3.up, 4f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "ix_25_centre_" + kind + "_" + cpShots + "_near");
                    if (kind == World.Centrepieces.Kind.Hearth)
                    {
                        var hb = World.HearthBrazier.All.FirstOrDefault(h => h != null && Vector3.Distance(h.transform.position, cc) < 2f);
                        if (hb != null) { hb.ServerLight(); yield return new WaitForSeconds(1.2f); yield return Shot(dir, "ix_25_centre_Hearth_lit"); }
                    }
                    cpShots++;
                }
                Debug.Log("[IxShots] centrepieces shot " + cpShots);

                {
                    var er = layout.Rooms.FirstOrDefault(r2 => r2 != room && DungeonDirector.QuietForRemains(layout, r2, World.RoomKind.Side))
                        ?? layout.Rooms.FirstOrDefault(r2 => r2 != room && DungeonDirector.QuietForRemains(layout, r2, World.RoomKind.Combat));
                    var rem = er != null ? dc.ServerPlaceRemains(er, new System.Random(7), 1) : null;
                    Debug.Log("[IxShots] expedition remains: " + (rem != null ? "in " + er.Kind + " " + er.Feature : "no quiet room on this floor"));
                    if (rem != null)
                    {
                        yield return new WaitForSeconds(0.6f);
                        var rp = rem.transform.position; var rf = rem.transform.forward;
                        Stand(rp + rf * 3.4f + rem.transform.right * 0.9f, rp + Vector3.up * 0.4f, 3f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "ix_33_expedition_remains");
                        Stand(rp + rf * 1.7f, rp + Vector3.up * 0.3f, 1.5f);
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "ix_33b_expedition_close");
                        rem.NetworkObject.Despawn();
                    }
                }

                {
                    var fx = Art.PlayerStatusFx.DebugForce;
                    var body = local.transform;
                    var startRoom = layout.Rooms.FirstOrDefault(r2 => r2.Kind == World.RoomKind.Start) ?? room;
                    var sc = startRoom.Center;
                    var standAura = UnityEngine.AI.NavMesh.SamplePosition(sc, out var sh, 3f, UnityEngine.AI.NavMesh.AllAreas) ? sh.position : sc;
                    Stand(standAura, standAura + Vector3.right * 6f + Vector3.up * 1.2f, 2f);
                    fx.Clear(); fx.Add("blessed");
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "ix_34a_blessed_own_view");
                    NetworkPlayer.DebugShowSelf = true;
                    var auraCamGo = new GameObject("IxAuraCam");
                    var auraCam = auraCamGo.AddComponent<Camera>();
                    if (local.Camera != null) auraCam.CopyFrom(local.Camera);
                    auraCam.depth = 100f; auraCam.nearClipPlane = 0.05f; auraCam.fieldOfView = 55f;
                    var auraData = auraCamGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                    auraData.renderPostProcessing = true;
                    auraCam.transform.position = body.position + body.forward * 3.2f + body.right * 0.6f + Vector3.up * 1.75f;
                    auraCam.transform.LookAt(body.position + Vector3.up * 1.05f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "ix_34b_blessed_body");
                    fx.Clear(); fx.Add("inspired"); fx.Add("zeal"); fx.Add("shield");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "ix_34c_inspired_zeal_body");
                    fx.Clear(); fx.Add("dazed"); fx.Add("silenced"); fx.Add("poison");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "ix_34d_dazed_silenced_poison_body");
                    fx.Clear(); fx.Add("hexed"); fx.Add("mania"); fx.Add("martyr");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "ix_34e_hexed_mania_martyr_body");
                    fx.Clear();
                    NetworkPlayer.DebugShowSelf = false;
                    Destroy(auraCamGo);
                    Debug.Log("[IxShots] status auras shot");
                }
                var foeAt = On(0f, 3.5f);
                var ixStandAt = On(0f, -0.5f);
                foreach (var kind in new[] { "magus", "lamprey", "hag", "ringer" })
                {
                    var ixFoe = dc.ServerDebugSpawn(kind, foeAt, false);
                    if (ixFoe == null) continue;
                    yield return new WaitForSeconds(0.5f);
                    ixFoe.ServerStun(30f);
                    var look = ixFoe.transform.position + ixFoe.transform.forward * 3f;
                    Stand(look, ixFoe.transform.position + Vector3.up * 1.2f, 4f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "ix_26_foe_" + kind);
                    ixFoe.GetComponent<Health>().ServerDamage(1e6f, ixFoe.transform.position);
                    yield return new WaitForSeconds(0.3f);
                }
                var pdeb = local.GetComponent<PlayerDebuffs>();
                Stand(ixStandAt, foeAt, 2f);
                var mg = dc.ServerDebugSpawn("magus", On(0f, 8f), false) as RimeMagusBrain;
                if (mg != null)
                {
                    mg.ServerDebugStorm(hp, 0.3f);
                    yield return new WaitForSeconds(1.6f);
                    yield return Shot(dir, "ix_27_blizzard");
                    mg.GetComponent<Health>().ServerDamage(1e6f, mg.transform.position);
                }
                pdeb.ServerCleanse(); pdeb.ServerResetGrace();
                pdeb.ServerBlind(5f);
                yield return new WaitForSeconds(0.9f);
                yield return Shot(dir, "ix_28_blinded");
                pdeb.ServerCleanse();
                yield return new WaitForSeconds(0.4f);
                var hag = dc.ServerDebugSpawn("hag", On(0f, 8f), false) as WitheringHagBrain;
                if (hag != null)
                {
                    yield return new WaitForSeconds(0.4f);
                    hag.ServerDebugGaze(local.transform.position, 2.5f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "ix_29_evil_eye");
                    yield return new WaitForSeconds(1.6f);
                    yield return Shot(dir, "ix_30_cursed");
                    hag.GetComponent<Health>().ServerDamage(1e6f, hag.transform.position);
                }
                pdeb.ServerCleanse();
                var rg = dc.ServerDebugSpawn("ringer", On(0f, 6f), false) as BellringerBrain;
                if (rg != null)
                {
                    yield return new WaitForSeconds(0.4f);
                    rg.ServerDebugToll(0.8f);
                    yield return new WaitForSeconds(1.15f);
                    yield return Shot(dir, "ix_31_toll");
                    rg.GetComponent<Health>().ServerDamage(1e6f, rg.transform.position);
                }
                pdeb.ServerCleanse();
                var sk = dc.ServerDebugSpawn("skeleton", On(0f, 1.8f), false);
                if (sk != null)
                {
                    yield return new WaitForSeconds(0.5f);
                    bool began = false;
                    for (int tries = 0; tries < 5 && !began; tries++) { began = sk.ServerDebugSwing(); if (!began) yield return new WaitForSeconds(0.2f); }
                    for (float t = 0f; t < 3f && !sk.Recovering; t += 0.05f) yield return new WaitForSeconds(0.05f);
                    yield return new WaitForSeconds(0.25f);
                    Stand(sk.transform.position + sk.transform.forward * 2.6f, sk.transform.position + Vector3.up, 2f);
                    yield return null;
                    yield return Shot(dir, "ix_32_recover_slump");
                    sk.GetComponent<Health>().ServerDamage(1e6f, sk.transform.position);
                }
            }
            Debug.Log("[IxShots] room " + room.Feature + " " + room.Size + ", delver " + (cage != null ? cage.Now.Value + " at " + Vector3.Distance(cage.transform.position, cageAt).ToString("F1") + " m from the cage" : "gone"));
            Debug.Log("[IxShots] done");
            yield return new WaitForSeconds(0.5f);
            Application.Quit(0);
        }

        private IEnumerator TalkShotSequence(string dir, NetworkLauncher launcher)
        {
            Progression.Cosmetics.TestMode = true;
            DungeonDirector.TestMode = true;
            UI.Journal.TestMode = true;
            Progression.Deeds.TestMode = true;
            World.FolkRounds.StayHome = true;
            System.IO.Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(2f);
            launcher.StartHost();
            yield return new WaitForSeconds(3f);
            var local = NetworkPlayer.Local;
            if (local == null) { Application.Quit(1); yield break; }
            local.GetComponent<UI.CharacterSelect>().Close();
            yield return new WaitForSeconds(2.5f);
            var motor = local.GetComponent<FirstPersonMotor>();
            motor.enabled = false;
            var dc = DungeonDirector.Instance;
            dc.ServerDebugClearQuests();
            local.GetComponent<PlayerProgress>().ServerAddGold(300);
            int n = 0;
            foreach (var who in new[] { FolkId.Hobb, FolkId.Marta, FolkId.Corwin, FolkId.Silas, FolkId.Ysolde, FolkId.Aldric, FolkId.Vey, FolkId.Brann })
            {
                var fig = Art.FolkIdle.Of(who);
                var feet = World.FolkPlaces.Now(who);
                var face = fig != null ? fig.transform.forward : Vector3.forward; face.y = 0f;
                if (face.sqrMagnitude < 0.01f) face = Vector3.forward;
                var stand = feet + face.normalized * (who == FolkId.Corwin ? 3f : who == FolkId.Marta ? 1.9f : 2f);
                stand.y = feet.y + 0.1f;
                if (who == FolkId.Corwin) stand = Lobby.CarriageAt + new Vector3(2.4f, 0.1f, 3.6f);
                var chest = fig != null ? Vector3.Lerp(fig.transform.position, fig.HeadTop, 0.65f) : feet + Vector3.up * 1.3f;
                motor.Teleport(stand, Quaternion.LookRotation(Vector3.ProjectOnPlane(chest - stand, Vector3.up)));
                yield return new WaitForSeconds(0.6f);
                if (n == 0) yield return Shot(dir, "talk_0_prompt_" + who);
                Debug.Log("[TalkShots] " + who + " aimed " + (UI.Dialogue.Aimed != null ? UI.Dialogue.Aimed.DisplayName : "nobody"));
                UI.Dialogue.DebugBegin(who);
                yield return null;
                yield return Shot(dir, "talk_" + (++n) + "_" + who + "_main");
                UI.Dialogue.DebugChoose(UI.Dialogue.DebugOptions().IndexOf("Tell me about yourself."));
                yield return null;
                yield return Shot(dir, "talk_" + n + "_" + who + "_about");
                UI.Dialogue.DebugChoose(UI.Dialogue.DebugOptions().IndexOf("Got any work?"));
                yield return null;
                yield return Shot(dir, "talk_" + n + "_" + who + "_work");
                if (n <= 3) { UI.Dialogue.DebugChoose(0); yield return new WaitForSeconds(0.3f); }
                UI.Dialogue.DebugClose();
            }

            dc.ServerDebugFavour(FolkId.Brann, DungeonDirector.SpecialFavour);
            dc.ServerDebugClearQuests();
            UI.Dialogue.DebugBegin(FolkId.Brann);
            UI.Dialogue.DebugChoose(UI.Dialogue.DebugOptions().IndexOf("Got any work?"));
            yield return null;
            yield return Shot(dir, "talk_9_special_offer");
            UI.Dialogue.DebugClose();
            dc.ServerDebugFavour(FolkId.Brann, 0);
            dc.ServerTakeQuest(FolkId.Hobb, "Shots");
            dc.ServerTakeQuest(FolkId.Marta, "Shots");
            dc.ServerTakeQuest(FolkId.Corwin, "Shots");
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "talk_10_quest_log");
            var notice = FindObjectsByType<BountyNotice>(FindObjectsSortMode.None).FirstOrDefault();
            if (notice != null)
            {
                dc.ServerDebugClearQuests();
                var at = notice.transform.position + notice.transform.forward * 1.5f + Vector3.up * 0.1f;
                motor.Teleport(at, Quaternion.LookRotation(-notice.transform.forward));
                yield return new WaitForSeconds(0.5f);
                yield return Shot(dir, "talk_11_board");
            }

            {
                var face = Lobby.MirrorFacing;
                var glassAt = Lobby.MirrorSpot + Vector3.up * 1.35f;
                var stand = Lobby.MirrorSpot + face * 2.6f + Vector3.up * 0.1f;
                motor.Teleport(stand, Quaternion.LookRotation(-face));
                yield return new WaitForSeconds(0.4f);
                local.GetComponent<Emotes>().DebugEmote(Art.Emote.Wave);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "camp_1_mirror_wave");
                local.GetComponent<Emotes>().DebugEmote(Art.Emote.Dance);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "camp_2_mirror_dance");
                var side = Lobby.MirrorSpot + face * 3.5f + Vector3.Cross(Vector3.up, face) * 3.2f + Vector3.up * 0.1f;
                motor.Teleport(side, Quaternion.LookRotation(Vector3.ProjectOnPlane(glassAt - side, Vector3.up)));
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "camp_3_mirror_angle");
                var shop = Lobby.TailorSpot + new Vector3(4.6f, 0.1f, 0.4f);
                motor.Teleport(shop, Quaternion.LookRotation(Vector3.left));
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "camp_4_tailor_shop");
                var ald = Lobby.AldricSpot + new Vector3(-2.6f, 0.1f, 0.6f);
                motor.Teleport(ald, Quaternion.LookRotation(Vector3.ProjectOnPlane(Lobby.AldricSpot - ald, Vector3.up)));
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "camp_5_aldric");
                var gong = Lobby.GongSpot + new Vector3(-4.5f, 0.1f, 0.8f);
                motor.Teleport(gong, Quaternion.LookRotation(Vector3.right));
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "camp_6_gong");
                World.FolkRounds.StayHome = false;
                World.FolkRounds.DebugArrive(FolkId.Silas);
                var ms = Lobby.MerchantSpot + new Vector3(3.6f, 0.1f, 0f);
                motor.Teleport(ms, Quaternion.LookRotation(Vector3.left));
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "camp_7_silas_away_wares");
                World.FolkRounds.DebugShift = 0;
                World.FolkRounds.StayHome = true;
                yield return new WaitForSeconds(0.6f);

                foreach (var (from, look, tag) in new[]
                {
                    (Lobby.MerchantSpot + new Vector3(4.2f, 0.1f, 2.6f), Lobby.MerchantSpot + new Vector3(0.2f, 1.3f, 0f), "stall_1_silas"),
                    (Lobby.AnvilSpot + new Vector3(4.6f, 0.1f, -1.8f), Lobby.AnvilSpot + new Vector3(0f, 1.3f, 0.2f), "stall_2_hobb"),
                    (Lobby.AnvilSpot + new Vector3(1.2f, 0.1f, -3.6f), Lobby.AnvilSpot + new Vector3(-3.5f, 1.3f, -2.2f), "stall_3_forge"),
                    (Lobby.YardSpot + new Vector3(3.4f, 0.1f, 1.2f), Lobby.YardSpot + new Vector3(-0.5f, 1.3f, 0.6f), "stall_4_brann"),
                    (Lobby.RunewrightSpot + new Vector3(-1.4f, 0.1f, 1.9f), Lobby.RunewrightSpot + new Vector3(0.9f, 1.0f, 0.6f), "stall_5_ysolde"),
                })
                {
                    var flat = look - from; float pitch = -Mathf.Atan2(flat.y - 1.5f, new Vector2(flat.x, flat.z).magnitude) * Mathf.Rad2Deg; flat.y = 0f;
                    motor.Teleport(from, Quaternion.LookRotation(flat));
                    motor.SetPitch(pitch);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, tag);
                }
                motor.SetPitch(0f);

                local.PetKind.Value = (byte)Player.PetCompanion.Kind.Kitten;
                var seats = Lobby.LogSeats();
                motor.Teleport(seats[0].at, Quaternion.LookRotation(seats[0].face));
                motor.PinTo(seats[0].at);
                local.GetComponent<Emotes>().SitDown();
                yield return new WaitForSeconds(3f);
                var rightOfSeat = Vector3.Cross(Vector3.up, seats[0].face);
                foreach (var (dirSide, tag) in new[] { (rightOfSeat, "camp_8_pet_sit_right"), (-rightOfSeat, "camp_9_pet_sit_left") })
                {
                    motor.Teleport(seats[0].at, Quaternion.LookRotation(dirSide * 0.8f + seats[0].face * 0.6f));
                    motor.SetPitch(38f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, tag);
                }

                yield return new WaitForSeconds(Player.PetCompanion.SleepAfter);
                motor.Teleport(seats[0].at, Quaternion.LookRotation(rightOfSeat * 0.8f + seats[0].face * 0.6f));
                motor.SetPitch(38f);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "camp_9b_pet_asleep");
                var petGo = GameObject.Find("Pet_Kitten");
                Debug.Log("[TalkShots] pet sit: owner emote " + (local.Rig != null ? local.Rig.EmoteNow.ToString() : "?") + ", pet " + (petGo != null ? (petGo.transform.position - local.transform.position).ToString("F2") : "missing"));

                motor.Unpin(seats[0].at);
                local.GetComponent<Emotes>().StandUp();
                var openSpot = seats[0].at - seats[0].face * 3.5f;
                foreach (var (kind, tag) in new[] { (Player.PetCompanion.Kind.Salamander, "camp_9c_pet_salamander"), (Player.PetCompanion.Kind.MimicPup, "camp_9d_pet_mimicpup") })
                {
                    local.PetKind.Value = (byte)kind;
                    motor.Teleport(openSpot, Quaternion.LookRotation(-seats[0].face));
                    yield return new WaitForSeconds(3f);
                    var pc = local.GetComponent<Player.PetCompanion>();
                    if (pc != null && pc.BodyAt.HasValue)
                    {
                        var petAt = pc.BodyAt.Value;
                        var back = local.transform.position - petAt; back.y = 0f;
                        back = back.sqrMagnitude > 0.01f ? back.normalized : -seats[0].face;
                        motor.Teleport(petAt + back * 1.5f, Quaternion.LookRotation(-back));
                        motor.SetPitch(40f);
                    }
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, tag);
                    motor.SetPitch(0f);
                }
                local.PetKind.Value = (byte)Player.PetCompanion.Kind.Kitten;
                motor.PinTo(seats[0].at);
                motor.SetPitch(0f);
                motor.Unpin(seats[0].at);
                local.GetComponent<Emotes>().StandUp();
            }

            dc.CampKeeps.Value = 0xFFFFFFFFu;
            yield return new WaitForSeconds(0.5f);
            foreach (var (name, offset) in new[] { ("GravewardenShield", new Vector3(0f, -6.5f, -9f)), ("CoachLamp", new Vector3(1.5f, -1.2f, -5f)), ("LichCrown", new Vector3(-3f, 0.2f, -1f)),
                ("KingsCrown", new Vector3(-3.5f, -1.2f, 0f)), ("CardinalMitre", new Vector3(3f, -1f, 0f)), ("WardenJaw", new Vector3(3.5f, -0.5f, 0f)),
                ("FathersHammer", new Vector3(2.4f, -0.4f, 0f)), ("Strongbox", new Vector3(2f, 1.2f, -0.5f)), ("DeepcellarCask", new Vector3(2.2f, 0.2f, 0f)), ("DeepSilk", new Vector3(2.4f, 0.6f, -0.5f)),
                ("SaintsBones", new Vector3(-2.6f, 1f, 0f)), ("SquadStandard", new Vector3(4f, 0.6f, 1f)), ("RuneShards", new Vector3(0f, -1.5f, -4f)) })
            {
                var piece = GameObject.Find(name);
                if (piece == null) { Debug.Log("[TalkShots] memory piece missing: " + name); continue; }
                var at = piece.transform.position;
                var eye = at + offset;
                eye.y = Mathf.Max(0.1f, UnityEngine.AI.NavMesh.SamplePosition(eye, out var eh, 3f, UnityEngine.AI.NavMesh.AllAreas) ? eh.position.y : 0.1f);
                eye.y = Lobby.Origin.y + 0.1f;
                var flat = at - eye; flat.y = 0f;
                motor.Teleport(eye, Quaternion.LookRotation(flat.sqrMagnitude > 0.01f ? flat : Vector3.forward));
                float pitch = -Mathf.Atan2(at.y - (eye.y + 1.6f), flat.magnitude) * Mathf.Rad2Deg;
                motor.SetPitch(Mathf.Clamp(pitch, -60f, 60f));
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "memory_" + name);
            }
            motor.SetPitch(0f);

            foreach (var who in new[] { FolkId.Hobb, FolkId.Corwin, FolkId.Vey })
            {
                var at = FolkPlaces.Now(who);
                var fig = Art.FolkIdle.Of(who);
                var chest = fig != null ? Vector3.Lerp(fig.transform.position, fig.HeadTop, 0.7f) : at + Vector3.up * 1.4f;
                var dirTo = Vector3.ProjectOnPlane(fig != null ? fig.transform.forward : Vector3.forward, Vector3.up).normalized;
                var stand = at + dirTo * 2.2f + Vector3.up * 0.1f;
                motor.Teleport(stand, Quaternion.LookRotation(Vector3.ProjectOnPlane(chest - stand, Vector3.up)));
                yield return new WaitForSeconds(0.5f);
                UI.Dialogue.DebugBegin(who);
                var opts = UI.Dialogue.DebugOptions();
                int craft = opts.IndexOf(UI.DialogueLines.CraftLabel(who));
                if (craft >= 0) UI.Dialogue.DebugChoose(craft);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "casino_0_trade_talk_" + who);
                Debug.Log("[TalkShots] " + who + " craft: " + UI.Dialogue.DebugLine);
                UI.Dialogue.DebugClose();
                yield return new WaitForSeconds(0.3f);
            }

            {
                var prog = local.GetComponent<PlayerProgress>();
                prog.Gold.Value += 1500;
                var tentView = Lobby.TentMouth + new Vector3(-0.4f, 1.7f, 0f);
                motor.Teleport(Lobby.TentMouth + new Vector3(-1f, 0.1f, 0f), Quaternion.LookRotation(Vector3.right));
                motor.SetPitch(12f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "casino_1_tent");
                var box = FindObjectsByType<MysteryCoffer>(FindObjectsSortMode.None).FirstOrDefault();
                if (box != null)
                {
                    var stand = box.transform.position + box.transform.forward * 1.6f + Vector3.up * 0.1f;
                    motor.Teleport(stand, Quaternion.LookRotation(-box.transform.forward));
                    motor.SetPitch(25f);
                    yield return new WaitForSeconds(0.3f);
                    box.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.6f);
                    box.ServerPicked(prog, true);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "casino_3_coffer_one_lock");
                    box.ServerTake(prog);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "casino_4_coffer_open");
                }
                var reels = FindObjectsByType<SlotMachine>(FindObjectsSortMode.None).FirstOrDefault();
                if (reels != null)
                {
                    var stand = reels.transform.position + reels.transform.forward * 1.5f + Vector3.up * 0.1f;
                    motor.Teleport(stand, Quaternion.LookRotation(-reels.transform.forward));
                    motor.SetPitch(8f);
                    yield return new WaitForSeconds(0.3f);
                    reels.ServerSettle(prog, new[] { SlotMachine.Symbol.Crown, SlotMachine.Symbol.Skull, SlotMachine.Symbol.Candle }, -1, SlotMachine.Stake);
                    yield return new WaitForSeconds(2.6f);
                    yield return Shot(dir, "casino_5_reels_nudge_offer");
                }
                var poker = FindObjectsByType<PokerDiceTable>(FindObjectsSortMode.None).FirstOrDefault();
                if (poker != null)
                {
                    var stand = poker.transform.position + Vector3.left * 2.6f + Vector3.up * 0.1f;
                    motor.Teleport(stand, Quaternion.LookRotation(Vector3.right));
                    motor.SetPitch(20f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "casino_6_poker_table");
                    poker.ServerSit(prog);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "casino_7_poker_seated");
                    PokerDiceTable.DebugWick = true;
                    yield return new WaitForSeconds(1.2f);
                    poker.ServerDeal(poker.SeatOfClient(local.OwnerClientId), 10);
                    yield return new WaitForSeconds(1.5f);
                    yield return Shot(dir, "casino_8_old_wick");
                    PokerDiceTable.DebugWick = false;
                    poker.ServerLeave(local.OwnerClientId);
                    yield return new WaitForSeconds(0.5f);
                }
                _ = tentView;
            }

            CampWeather.DebugShowering = true;
            foreach (var (wk, tag) in new[] { (CampWeather.Kind.Rain, "weather_1_rain"), (CampWeather.Kind.Mist, "weather_2_mist") })
            {
                dc.Weather.Value = (byte)wk;
                yield return null;
                CampWeather.DebugSettle();
                var at = Lobby.PondSpot + new Vector3(-3f, 0.1f, -6f);
                motor.Teleport(at, Quaternion.LookRotation(Lobby.PondSpot + new Vector3(0f, 0f, 8f) - at));
                motor.SetPitch(4f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, tag);
            }
            {
                dc.Weather.Value = (byte)CampWeather.Kind.Rain;
                yield return null;
                CampWeather.DebugSettle();
                var inside = Lobby.TavernCenter + new Vector3(1.5f, 0.1f, 0f);
                motor.Teleport(inside, Quaternion.LookRotation(Vector3.right));
                yield return new WaitForSeconds(1f);
                yield return Shot(dir, "weather_3_rain_from_tavern");
                CampWeather.DebugShowering = false;
                dc.Weather.Value = (byte)CampWeather.Kind.Clear;
                yield return null;
                CampWeather.DebugSettle();
            }

            {
                MemorialBoard.DebugLines = new[] { "Crimson, Ash  -  fell on floor 4", "Wren  -  fell on floor 2", "Moss, Ivo, Brandt  -  fell on floor 7" };
                var c = Lobby.TavernCenter;
                var at = c + new Vector3(0.2f, 0.1f, 1.2f);
                var hollisAt = c + new Vector3(-1.6f, 1.5f, 1.85f);
                motor.Teleport(at, Quaternion.LookRotation(Vector3.ProjectOnPlane(hollisAt - at, Vector3.up)));
                motor.SetPitch(4f);
                yield return new WaitForSeconds(1.5f);
                TavernRegular.DebugSay("*Hollis lifts his tankard to the board on the wall.* To Crimson, Ash. They went down on floor 4. Drink for them, delver.");
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "tavern_1_hollis");
                var board = c + new Vector3(-Lobby.TavernHalfX + 1.8f, 1.6f, -Lobby.TavernHalfZ);
                var stand = c + new Vector3(-2.7f, 0.1f, -1.4f);
                motor.Teleport(stand, Quaternion.LookRotation(Vector3.ProjectOnPlane(board - stand, Vector3.up)));
                motor.SetPitch(8f);
                yield return new WaitForSeconds(5f);
                yield return Shot(dir, "tavern_2_memorial");
                MemorialBoard.DebugLines = null;
            }

            {
                var barrel = FindObjectsByType<ArmWrestle>(FindObjectsSortMode.None).FirstOrDefault();
                if (barrel != null)
                {
                    var stand = barrel.transform.position + barrel.transform.forward * 0.95f + Vector3.up * 0.1f;
                    motor.Teleport(stand, Quaternion.LookRotation(-barrel.transform.forward));
                    motor.SetPitch(22f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "wrestle_1_barrel");
                    barrel.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.3f);
                    barrel.ServerClasp(local.GetComponent<PlayerProgress>(), 10);
                    yield return new WaitForSeconds(1.6f);
                    barrel.Balance.Value = 0.35f;
                    yield return new WaitForSeconds(0.1f);
                    yield return Shot(dir, "wrestle_2_bout");
                    barrel.ServerEnd(0);
                    ArmWrestle.CloseLocal();
                    var side = barrel.transform.position + barrel.transform.right * 2.6f + barrel.transform.forward * 0.6f + Vector3.up * 0.1f;
                    motor.Teleport(side, Quaternion.LookRotation(barrel.transform.position - side));
                    motor.SetPitch(10f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "wrestle_3_side");
                }
            }

            {
                var frame = FindObjectsByType<BellFrame>(FindObjectsSortMode.None).FirstOrDefault();
                if (frame != null)
                {
                    var view = frame.transform.position + frame.transform.forward * 6f + frame.transform.right * 2f + Vector3.up * 0.1f;
                    motor.Teleport(view, Quaternion.LookRotation(frame.transform.position - view));
                    motor.SetPitch(-12f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "bells_1_frame");
                    var rope = frame.transform.position + frame.transform.forward * 1.6f + Vector3.up * 0.1f;
                    motor.Teleport(rope, Quaternion.LookRotation(-frame.transform.forward));
                    motor.SetPitch(-22f);
                    frame.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.4f);
                    frame.ServerBegin();
                    yield return new WaitForSeconds(BellFrame.Lead + BellFrame.Beat * 2.5f);
                    frame.ServerRing(local.GetComponent<PlayerProgress>(), frame.NoteAt(3), frame.PealAt.Value + 3 * BellFrame.Beat);
                    yield return new WaitForSeconds(0.25f);
                    yield return Shot(dir, "bells_2_peal_panel");
                    frame.ServerFinish();
                    BellFrame.CloseLocal();
                    yield return new WaitForSeconds(0.3f);
                }
            }

            {
                var prog = local.GetComponent<PlayerProgress>();
                var well = FindObjectsByType<PondFishing>(FindObjectsSortMode.None).FirstOrDefault();
                if (well != null)
                {
                    var stand = well.transform.position + new Vector3(-1.6f, 0.1f, 0f);
                    motor.Teleport(stand, Quaternion.LookRotation(Vector3.right));
                    motor.SetPitch(14f);
                    well.ServerDebugCast(prog, 1.4f);
                    yield return new WaitForSeconds(0.7f);
                    yield return Shot(dir, "pastime_1_pond_line");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "pastime_2_pond_bite");
                    well.ServerCatch(prog, 5);
                    yield return new WaitForSeconds(0.35f);
                    yield return Shot(dir, "pastime_3_pond_catch");
                }
                var knives = FindObjectsByType<KnifeBoard>(FindObjectsSortMode.None).FirstOrDefault();
                if (knives != null)
                {
                    var line = knives.LinePoint;

                    var pet = local.GetComponent<Player.PetCompanion>();
                    local.PetKind.Value = (byte)Player.PetCompanion.Kind.BoneHound;
                    motor.Teleport(line + Vector3.up * 0.1f, Quaternion.LookRotation(knives.transform.forward));
                    motor.SetPitch(18f);
                    yield return new WaitForSeconds(1.5f);
                    local.Rig?.PlayEmote(Art.Emote.Point, 1.5f);
                    yield return new WaitForSeconds(1.1f);
                    Debug.Log("[TalkShots] pet_1_fetch_out: pet at " + (pet != null && pet.BodyAt.HasValue ? (pet.BodyAt.Value - local.transform.position).ToString("F1") : "none") + ", facing " + local.transform.forward.ToString("F1"));
                    yield return Shot(dir, "pet_1_fetch_out");
                    yield return new WaitForSeconds(1.6f);
                    Debug.Log("[TalkShots] pet_2_fetch_back: pet at " + (pet != null && pet.BodyAt.HasValue ? (pet.BodyAt.Value - local.transform.position).ToString("F1") : "none") + ", facing " + local.transform.forward.ToString("F1"));
                    yield return Shot(dir, "pet_2_fetch_back");
                    motor.SetPitch(40f);
                    yield return new WaitForSeconds(1.6f);
                    Debug.Log("[TalkShots] pet_3_stick_dropped: pet at " + (pet != null && pet.BodyAt.HasValue ? (pet.BodyAt.Value - local.transform.position).ToString("F1") : "none") + ", facing " + local.transform.forward.ToString("F1"));
                    yield return Shot(dir, "pet_3_stick_dropped");
                    local.Rig?.PlayEmote(Art.Emote.Dance, 2f);
                    motor.SetPitch(30f);
                    yield return new WaitForSeconds(0.45f);
                    Debug.Log("[TalkShots] pet_4_spin: pet at " + (pet != null && pet.BodyAt.HasValue ? (pet.BodyAt.Value - local.transform.position).ToString("F1") : "none") + ", facing " + local.transform.forward.ToString("F1"));
                    yield return Shot(dir, "pet_4_spin");
                    Debug.Log("[TalkShots] pet tricks: " + (pet != null ? pet.Doing.ToString() : "no pet component"));
                    yield return new WaitForSeconds(1.5f);
                    motor.Teleport(line + Vector3.up * 0.1f, Quaternion.LookRotation(knives.transform.forward));
                    motor.SetPitch(-2f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "pastime_4_knife_line");
                    knives.LocalDebugAim();
                    yield return new WaitForSeconds(0.7f);
                    yield return Shot(dir, "pastime_5_knife_aim");
                    knives.ServerThrow(prog, new Vector2(0.05f, 0.02f));
                    knives.ServerThrow(prog, new Vector2(-0.3f, 0.25f));
                    knives.ServerThrow(prog, new Vector2(0.5f, -0.4f));
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "pastime_6_knives_thrown");
                    var side = line + knives.transform.forward * 2.8f + knives.transform.right * 3.2f;
                    motor.Teleport(side + Vector3.up * 0.1f, Quaternion.LookRotation(line + knives.transform.forward * 3f - side));
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "pastime_7_knife_lane_side");
                    var back = line - knives.transform.forward * 4f + Vector3.up * 0.1f;
                    motor.Teleport(back, Quaternion.LookRotation(knives.transform.forward));
                    motor.SetPitch(12f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "pastime_8_knife_lane_back");
                }
            }
            Debug.Log("[TalkShots] done");
            yield return new WaitForSeconds(0.5f);
            Application.Quit(0);
        }

        private IEnumerator ShotSequence(string dir, NetworkLauncher launcher)
        {
            System.IO.Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(2.5f);
            UI.MenuBackdrop.DebugShow(0);
            yield return new WaitForSeconds(1.5f);
            yield return Shot(dir, "0_menu");
            UI.MenuBackdrop.DebugShow(1);
            yield return new WaitForSeconds(3.2f);
            yield return Shot(dir, "0_menu_battle");

            launcher.StartHost();
            yield return new WaitForSeconds(3f);

            var local = NetworkPlayer.Local;

            bool shotsImmortal = true;
            if (local != null) local.GetComponent<Health>().IncomingModifiers.Insert(0, (d, f) => shotsImmortal && d < 1e5f ? 0f : d);
            if (local == null)
            {
                Debug.Log("[Smoke] FAIL screenshots: no local player");
                Application.Quit(1);
                yield break;
            }

            yield return new WaitForSeconds(1.5f);
            yield return Shot(dir, "0a_character_select");

            var select = local.GetComponent<UI.CharacterSelect>();
            for (int ci = 0; ci < Classes.ClassDefinition.ById.Length; ci++)
            {
                foreach (var (yaw, tag) in new[] { (200f, "front"), (20f, "back") })
                {
                    select.DebugView(ci, yaw);
                    yield return null;
                    yield return null;
                    yield return Shot(dir, "0p_class_" + ((Classes.ClassId)ci) + "_" + tag);
                }
            }

            select.DebugBlock(true);
            foreach (var (yaw, tag) in new[] { (200f, "front"), (270f, "side"), (150f, "quarter") })
            {
                select.DebugView((int)Classes.ClassId.Knight, yaw);
                yield return new WaitForSeconds(0.5f);
                yield return Shot(dir, "0q_knight_block_" + tag);
            }
            select.DebugBlock(false);
            select.DebugView((int)local.GetComponent<PlayerProgress>().ClassId.Value, 200f);
            local.GetComponent<UI.CharacterSelect>().Close();
            yield return new WaitForSeconds(0.2f);

            var lobbyMotor = local.GetComponent<FirstPersonMotor>();
            lobbyMotor.enabled = false;
            var lobbyFrom = Lobby.BoardingCenter + new Vector3(-6f, 0.1f, -6f);
            lobbyMotor.Teleport(lobbyFrom, Quaternion.LookRotation(Lobby.BoardingCenter + new Vector3(4f, 0f, 0f) - lobbyFrom));
            yield return new WaitForSeconds(1f);
            yield return Shot(dir, "0b_lobby_carriage");

            var dummyFrom = Lobby.DummySpots[0] + new Vector3(4f, 0.1f, 1f);
            lobbyMotor.Teleport(dummyFrom, Quaternion.LookRotation(Lobby.DummySpots[0] - dummyFrom));
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "0c_lobby_dummies");
            Art.SmokeCloud.Spawn(Lobby.DummySpots[0] + new Vector3(2f, 0f, 2.5f), Player.RogueKit.SmokeCloudRadius, 4f);
            yield return new WaitForSeconds(0.9f);
            yield return Shot(dir, "0c2_smoke_cloud");

            var tour = new (string name, Vector3 at, Vector3 look, float pitch)[]
            {
                ("0j_castle_road", Lobby.Origin + Lobby.S(0f, 0.1f, -17f), Lobby.Origin + Lobby.S(0f, 2f, 10f), -8f),
                ("0k_castle_stalls", Lobby.Origin + Lobby.S(0f, 0.1f, -10f), Lobby.Origin + Lobby.S(-5f, 1.5f, -5f), 0f),
                ("0l_castle_tent", Lobby.FirePit + new Vector3(1.5f, 0.1f, 0.5f), Lobby.TentCenter + Vector3.up * 1.5f, 0f),
                ("0m_castle_gong", Lobby.Origin + Lobby.S(3f, 0.1f, 6f), Lobby.GongSpot + Vector3.up * 2f, 0f),
                ("0n_castle_gate", Lobby.Origin + Lobby.S(-4f, 0.1f, 8f), Lobby.BoardingCenter + new Vector3(2f, 3f, 6f), -10f),
                ("0o_castle_keep", Lobby.Origin + Lobby.S(3f, 0.1f, 2f), Lobby.Origin + Lobby.S(0f, 9f, -24f), -18f),
                ("0q_castle_shrine", Lobby.Origin + Lobby.S(10.5f, 0.1f, -4f), Lobby.ShrineSpot + Vector3.up * 1.5f, 0f),
                ("0r_castle_range", Lobby.Origin + Lobby.S(8.5f, 0.1f, 11f), Lobby.RangeCenter + Vector3.up * 1.2f, 0f),
                ("0x1_tavern_outside", Lobby.TavernCenter + new Vector3(10f, 0.1f, -4f), Lobby.TavernCenter + Vector3.up * 2f, -4f),
                ("0x2_tavern_bar", Lobby.TavernCenter + new Vector3(2.4f, 0.1f, 1.4f), Lobby.TavernKeepSpot + Vector3.up * 1.3f, 0f),
                ("0x3_tavern_band", Lobby.TavernCenter + new Vector3(1.2f, 0.1f, 1.2f), Lobby.TavernBandSpot + Vector3.up * 1.2f, 4f),
                ("0x5_arm_wrestle", Lobby.WrestleSpot + Lobby.WrestleFacing * 3.4f + new Vector3(0f, 0.1f, -1.2f), Lobby.WrestleSpot + Vector3.up * 0.9f, -6f),
                ("0x6_arm_wrestle_wide", Lobby.FirePit + new Vector3(-3f, 0.1f, 2.5f), Lobby.WrestleSpot + Vector3.up * 1f, -2f),
            };
            foreach (var (tname, tat, tlook, tpitch) in tour)
            {
                var flat = tlook - tat; flat.y = 0f;
                lobbyMotor.Teleport(tat, Quaternion.LookRotation(flat));
                lobbyMotor.SetPitch(tpitch);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, tname); if (tname == "0j_castle_road") yield return SamplePerf(tname);
            }
            lobbyMotor.SetPitch(0f);

            var shotEmotes = local.GetComponent<Emotes>();
            shotEmotes.DebugShowWheel(true, new Vector2(80f, -70f));
            yield return new WaitForSeconds(0.1f);
            yield return Shot(dir, "0x4_emote_wheel");
            shotEmotes.DebugShowWheel(false, Vector2.zero);

            {
                var campMap = local.GetComponent<UI.Minimap>();
                campMap.Large = true;
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "0y_camp_map");
                campMap.Large = false;
            }

            var prog = local.GetComponent<PlayerProgress>();
            prog.ClassId.Value = Classes.ClassId.Mage;
            yield return new WaitForSeconds(0.5f);
            var mage = local.GetComponent<MageKit>();
            var dummyHp = FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None)[0].GetComponent<Health>();
            lobbyMotor.Teleport(dummyHp.transform.position + new Vector3(4.5f, 0.1f, -0.5f), Quaternion.LookRotation(new Vector3(-4.5f, 0f, 0.5f)));
            yield return new WaitForSeconds(0.3f);
            var origin = local.transform.position + Vector3.up * 1.6f;
            local.ViewModelCast(true);
            mage.ServerBolt(origin + local.transform.forward * 0.6f, dummyHp.Center - origin, true);
            yield return new WaitForSeconds(0.08f);
            yield return Shot(dir, "0d_mage_frostbolt");
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "0e_mage_chilled_dummy");

            lobbyMotor.SetPitch(10f);
            mage.ServerWave(local.transform.forward);
            yield return new WaitForSeconds(0.22f);
            yield return Shot(dir, "0e2_tidal_wave");
            yield return new WaitForSeconds(0.2f);
            yield return Shot(dir, "0e3_tidal_wave_reach");
            lobbyMotor.SetPitch(0f);

            var meteorSpot = dummyHp.transform.position + new Vector3(-1.5f, 0f, 2f);
            var mFrom2 = meteorSpot + new Vector3(8f, 0.1f, -4f);
            lobbyMotor.Teleport(mFrom2, Quaternion.LookRotation(meteorSpot - mFrom2));
            lobbyMotor.SetPitch(-12f);
            yield return new WaitForSeconds(0.2f);
            mage.ServerMeteor(meteorSpot);
            yield return new WaitForSeconds(0.85f);
            yield return Shot(dir, "0g_meteor_falling");
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "0h_meteor_impact");
            lobbyMotor.SetPitch(8f);
            yield return new WaitForSeconds(1.4f);
            yield return Shot(dir, "0i_meteor_crater");
            lobbyMotor.SetPitch(0f);

            prog.ClassId.Value = Classes.ClassId.Ranger;
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "0f_ranger_bow");

            prog.ClassId.Value = Classes.ClassId.Knight;
            yield return new WaitForSeconds(0.3f);

            var m = Lobby.MerchantSpot;
            var mFrom = m + Vector3.right * 3.4f + Vector3.up * 0.1f;
            lobbyMotor.Teleport(mFrom, Quaternion.LookRotation(m - mFrom));
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "1b_merchant");
            var mClose = m + Vector3.right * 2.4f + Vector3.up * 0.1f;
            lobbyMotor.Teleport(mClose, Quaternion.LookRotation(m - mClose));
            yield return new WaitForSeconds(0.2f);
            local.GetComponent<PlayerProgress>().ServerAddGold(400);
            local.GetComponent<UI.GameHud>().DebugOpenShop();
            yield return null;
            yield return Shot(dir, "1b_merchant_panel");

            local.GetComponent<UI.GameHud>().DebugCloseMenus();
            foreach (var (side, tag) in new[] { (-1f, "1b_merchant_back"), (1f, "1b_merchant_front") })
            {
                var view = Lobby.MerchantSpot + new Vector3(side * 1.7f, 0.1f, 0.6f);
                lobbyMotor.Teleport(view, Quaternion.LookRotation(Vector3.ProjectOnPlane(Lobby.MerchantSpot - view, Vector3.up)));
                lobbyMotor.SetPitch(10f);
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, tag);
            }
            lobbyMotor.SetPitch(0f);

            var raven = FindObjectsByType<Art.Critter>(FindObjectsSortMode.None).Where(c => c.Type == Art.Critter.Kind.Raven).OrderBy(c => c.transform.position.y).FirstOrDefault();
            if (raven != null)
            {
                local.GetComponent<UI.GameHud>().DebugCloseMenus();
                var rv = raven.transform.position;
                if (rv.y > Lobby.Origin.y + 2f) rv = Lobby.Origin + Lobby.S(0.3f, 0.02f, 2.6f);
                raven.DebugHold(rv);
                var stand = rv + new Vector3(2.2f, 0f, 0.4f);
                lobbyMotor.Teleport(stand + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.ProjectOnPlane(rv - stand, Vector3.up)));
                lobbyMotor.SetPitch(30f);
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "0u_raven");
                lobbyMotor.SetPitch(0f);
                raven.enabled = true;
            }

            {
                var aldric = Lobby.ShrineSpot + Vector3.left * 1.2f;
                foreach (var (off, tag) in new[] { (new Vector3(-2.3f, 0.1f, 0.9f), "0v_aldric_praying"), (new Vector3(-0.3f, 0.1f, 2.4f), "0v_aldric_side") })
                {
                    var view = aldric + off;
                    lobbyMotor.Teleport(view, Quaternion.LookRotation(Vector3.ProjectOnPlane(aldric - view, Vector3.up)));
                    lobbyMotor.SetPitch(14f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, tag);
                }
                lobbyMotor.SetPitch(0f);
            }

            var silasBody = FindObjectsByType<CampFolk>(FindObjectsSortMode.None).FirstOrDefault(f => f.Who.Value == (byte)FolkId.Silas);
            if (silasBody != null)
            {
                local.GetComponent<UI.GameHud>().DebugCloseMenus();
                silasBody.GetComponent<Health>().ServerDamage(20f, local.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.25f);
                yield return Shot(dir, "1b_merchant_struck");
            }

            foreach (var (vendor, spot, tag) in new[] { (Shop.Vendor.Smith, Lobby.AnvilSpot + Vector3.left * 2.2f, "1b_smith_panel"), (Shop.Vendor.Shrine, Lobby.ShrineSpot + Vector3.left * 2.4f, "1b_shrine_panel"), (Shop.Vendor.Carriage, Lobby.CarriageAt + new Vector3(2.2f, 0f, 2.2f), "1b_corwin_panel") })
            {
                lobbyMotor.Teleport(spot + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.right));
                yield return new WaitForSeconds(0.3f);
                local.GetComponent<UI.GameHud>().DebugOpenShop(vendor);
                yield return null;
                yield return Shot(dir, tag);
            }
            local.GetComponent<PlayerProgress>().ServerResetRun();

            var tFrom = Lobby.MannequinSpot + new Vector3(3.1f, 0.1f, -0.3f);
            var tLook = Lobby.MannequinSpot + new Vector3(-1.5f, 0f, -1.5f) - tFrom;
            tLook.y = 0f;
            lobbyMotor.Teleport(tFrom, Quaternion.LookRotation(tLook));
            local.GetComponent<NetworkPlayer>().CloakDye.Value = 2;
            local.GetComponent<NetworkPlayer>().Aura.Value = 1;
            yield return new WaitForSeconds(0.6f);
            yield return Shot(dir, "1c_tailor");
            var tClose = Lobby.TailorSpot + Lobby.TailorFacing * 1.8f + Vector3.up * 0.1f;
            lobbyMotor.Teleport(tClose, Quaternion.LookRotation(Lobby.MannequinSpot - tClose));
            yield return new WaitForSeconds(0.3f);
            local.GetComponent<UI.Wardrobe>().DebugOpen(true);
            yield return null;
            yield return Shot(dir, "1c_tailor_panel");
            local.GetComponent<UI.Wardrobe>().DebugTab(Progression.Cosmetics.Kind.Pattern);
            local.GetComponent<NetworkPlayer>().Pattern.Value = 2;
            yield return new WaitForSeconds(1.2f);
            yield return Shot(dir, "1c_tailor_patterns");
            local.GetComponent<UI.Wardrobe>().DebugTab(Progression.Cosmetics.Kind.Cloak);
            local.GetComponent<UI.Wardrobe>().DebugOpen(false);
            local.GetComponent<NetworkPlayer>().Pattern.Value = 0;

            {
                var fwd = tLook.normalized;
                var right = Vector3.Cross(Vector3.up, fwd);
                var rowAt = tFrom + fwd * 2.8f - Vector3.up * 0.1f;
                lobbyMotor.Teleport(tFrom, Quaternion.LookRotation(fwd));
                var shown = new System.Collections.Generic.List<GameObject>();
                var cls = new[] { Classes.ClassId.Knight, Classes.ClassId.Mage, Classes.ClassId.Cleric, Classes.ClassId.Rogue, Classes.ClassId.Ranger };
                int[] dyes = { 2, 5, 13, 8, 11, 3, 9, 6, 14, 12 };
                for (int pass = 0; pass < 2; pass++)
                {
                    foreach (var g in shown) Destroy(g);
                    shown.Clear();
                    for (int k = 0; k < 5; k++)
                    {
                        int pat = 1 + pass * 5 + k;
                        if (pat >= Progression.Cosmetics.Patterns.Length) break;
                        var body = new GameObject("PatternDemo" + pat);
                        body.transform.SetPositionAndRotation(rowAt + right * (k - 2f) * 0.95f, Quaternion.LookRotation(fwd));
                        NetworkPlayer.BuildBody(cls[k], body.transform, new Color(0.3f, 0.5f, 0.9f), dyes[(pat - 1) % dyes.Length], pat);
                        shown.Add(body);
                    }
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "1c_patterns_" + (pass + 1));
                }
                foreach (var g in shown) Destroy(g);
            }
            local.GetComponent<NetworkPlayer>().CloakDye.Value = 0;
            local.GetComponent<NetworkPlayer>().Aura.Value = 0;

            var bFrom = Lobby.BountySpot + Lobby.BountyFacing * 2.6f + Vector3.up * 0.1f;
            lobbyMotor.Teleport(bFrom, Quaternion.LookRotation(Lobby.BountySpot + Vector3.up * 0.2f - bFrom));
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "1c_bounty_board");

            var hallFrom = Lobby.RecordsSpot + Lobby.BountyFacing * 2.2f + Vector3.up * 0.1f;
            lobbyMotor.Teleport(hallFrom, Quaternion.LookRotation(Lobby.RecordsSpot + Vector3.up * 0.6f - hallFrom));
            if (Deeds.TestMode) foreach (var f in new[] { Feats.Feat.Jackpot, Feats.Feat.PettedCat, Feats.Feat.KeptOath }) Feats.Earn(f);
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "1c_hall_of_records");
            if (Deeds.TestMode) Feats.ResetTest();

            var anvilObj = FindObjectsByType<Anvil>(FindObjectsSortMode.None).FirstOrDefault();
            if (anvilObj != null)
            {
                var af = anvilObj.transform.position + anvilObj.transform.forward * 2.2f + Vector3.up * 0.1f;
                lobbyMotor.Teleport(af, Quaternion.LookRotation(anvilObj.transform.position - af));
                lobbyMotor.SetPitch(20f);
                yield return new WaitForSeconds(0.5f);
                yield return Shot(dir, "1b_anvil");
                lobbyMotor.SetPitch(0f);

                {
                    var wideFrom = Lobby.AnvilSpot + new Vector3(4.4f, 0.1f, 2.4f);
                    lobbyMotor.Teleport(wideFrom, Quaternion.LookRotation(Flat3(Lobby.AnvilSpot + new Vector3(0f, 0f, 0.5f) - wideFrom)));
                    lobbyMotor.SetPitch(12f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "1b_smithy_wide");
                    foreach (var job in new[] { CampStations.Job.Grindstone, CampStations.Job.Hearth, CampStations.Job.Merchant, CampStations.Job.Runes, CampStations.Job.Drills })
                    {
                        var st = CampStations.Get(job);
                        var from = st.Stand + Vector3.up * 0.1f;
                        var to = st.Center - (from + Vector3.up * 1.5f);
                        lobbyMotor.Teleport(from, Quaternion.LookRotation(Flat3(to)));
                        lobbyMotor.SetPitch(Mathf.Atan2(-to.y, Flat3(to).magnitude) * Mathf.Rad2Deg);
                        yield return new WaitForSeconds(0.5f);
                        yield return Shot(dir, "1b_station_" + job.ToString().ToLowerInvariant());
                    }

                    foreach (int bi in new[] { 0, 3, 6, 8 })
                    {
                        var campBreakAt = Lobby.CampBreakables[bi].at;
                        var campShotFrom = campBreakAt + new Vector3(2.6f, 0.1f, -1.6f);
                        lobbyMotor.Teleport(campShotFrom, Quaternion.LookRotation(Flat3(campBreakAt - campShotFrom)));
                        lobbyMotor.SetPitch(18f);
                        yield return new WaitForSeconds(0.4f);
                        yield return Shot(dir, "1b_camp_breakables_" + bi);
                    }
                    lobbyMotor.SetPitch(0f);
                    lobbyMotor.Teleport(af, Quaternion.LookRotation(anvilObj.transform.position - af));
                    yield return new WaitForSeconds(0.3f);
                }
                var ap = local.GetComponent<PlayerProgress>();
                ap.ServerAddEmbers(60);
                ap.TemperRpc();
                ap.TemperRpc();
                ap.ServerAddSigil();
                ap.ServerEquip(new GearItem(GearId.ThornhideJerkin, 0, 0));
                ap.ServerEquip(new GearItem(GearId.LichPhylactery, 3, 0));
                yield return new WaitForSeconds(0.3f);
                local.GetComponent<UI.GameHud>().DebugOpenForge();
                yield return null;
                yield return Shot(dir, "1b_forge_panel");

                ap.ServerStow(new GearItem(GearId.ThornhideJerkin, 1, 0));
                yield return new WaitForSeconds(0.2f);
                local.GetComponent<UI.GameHud>().DebugOpenForge(1);
                yield return null;
                yield return Shot(dir, "1b_forge_grind_tab");
                local.GetComponent<UI.GameHud>().DebugOpenForge(2);
                yield return null;
                yield return Shot(dir, "1b_forge_hearth_tab");
                local.GetComponent<UI.GameHud>().DebugOpenForge(0);
                yield return null;

                if (ap.WeaponPath.Value == 0) ap.ChoosePathRpc(1);
                yield return new WaitForSeconds(0.2f);
                for (int i = 0; i < 4 && ap.WeaponLevel.Value < 5; i++) ap.ServerFreeTemper();
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1b_forge_edges");
                if (ap.OpenEdgeSlot >= 0) ap.ServerChooseEdge(ap.EdgeOffer(ap.OpenEdgeSlot)[0]);
                for (int i = 0; i < 2; i++) ap.ServerFreeTemper();
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1b_forge_edges2");
                UI.PauseMenu.SetOpen(false);

                var yFrom = Lobby.RunewrightSpot + new Vector3(-3.2f, 0.1f, -3.4f);
                lobbyMotor.Teleport(yFrom, Quaternion.LookRotation(Lobby.RunewrightSpot + Vector3.up * 1.2f - yFrom));
                lobbyMotor.SetPitch(8f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "1b_runewright");
                lobbyMotor.SetPitch(0f);
                var yNear = Lobby.RunewrightSpot + new Vector3(0f, 0.1f, -1.4f);
                lobbyMotor.Teleport(yNear, Quaternion.LookRotation(Lobby.RunewrightSpot - yNear));
                yield return new WaitForSeconds(0.3f);
                yield return new WaitForSeconds(0.2f);
                local.GetComponent<UI.GameHud>().DebugOpenRunewright();
                yield return null;
                yield return Shot(dir, "1b_runewright_panel");

                ap.RankQ.Value = 3;
                for (int i = 0; i < 3; i++) ap.ServerAddSigil();
                yield return null;
                yield return Shot(dir, "1b_runewright_rank5");
                ap.ServerResetRun();
                UI.PauseMenu.SetOpen(false);

                foreach (var (tag, at) in new[] { ("1b_face_hobb", Lobby.AnvilSpot + Vector3.back * 1.4f), ("1b_face_vey", Lobby.TailorSpot + Vector3.right * 0.6f), ("1b_face_ysolde", Lobby.RunewrightSpot) })
                {
                    var fwd = Lobby.Origin - at;
                    fwd.y = 0f;
                    var camAt = at + fwd.normalized * 1.6f + Vector3.up * 0.1f;
                    lobbyMotor.Teleport(camAt, Quaternion.LookRotation(at + Vector3.up * 1.5f - (camAt + Vector3.up * 1.6f)));
                    lobbyMotor.SetPitch(4f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, tag);
                }
                lobbyMotor.SetPitch(0f);

                var brFrom = Lobby.YardSpot + new Vector3(2.4f, 0.1f, -2.4f);
                lobbyMotor.Teleport(brFrom, Quaternion.LookRotation(Lobby.YardSpot + Vector3.up * 1.2f - brFrom));
                yield return new WaitForSeconds(0.5f);
                yield return Shot(dir, "1b_drillmaster");

                var rFrom = Lobby.Origin + Lobby.S(4f, 0.1f, -10f);
                lobbyMotor.Teleport(rFrom, Quaternion.LookRotation(Vector3.forward));
                DungeonDirector.Instance.ServerDropLoot(rFrom + new Vector3(0f, 0f, 6f), LootKind.Relic, (int)Relic.LongShadow, null, false);
                yield return new WaitForSeconds(0.9f);
                yield return Shot(dir, "1d_relic_beacon");
                foreach (var ld in FindObjectsByType<LootDrop>(FindObjectsSortMode.None)) if (ld.NetworkObject.IsSpawned && ld.Kind.Value == LootKind.Relic) ld.NetworkObject.Despawn();

                var gFrom = Lobby.Origin + Lobby.S(0f, 0.1f, -8f);
                lobbyMotor.Teleport(gFrom, Quaternion.LookRotation(Vector3.forward));
                ap.ServerEquip(new GearItem(GearId.OssuaryPlate, 0, 0));
                ap.ServerEquip(new GearItem(GearId.HuntersTooth, 1, 0));
                GearDrop.ServerSpawn(new GearItem(GearId.KingsguardHauberk, 2, 1), local.OwnerClientId, gFrom + Vector3.forward * 1.6f + Vector3.down * 0.1f);
                GearDrop.ServerSpawn(new GearItem(GearId.LuckyKnucklebone, 0, 0), local.OwnerClientId, gFrom + new Vector3(1.4f, -0.1f, 2.6f));
                lobbyMotor.SetPitch(25f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "1d_gear_drop");

                GearDrop.ServerSpawn(new GearItem(GearId.WardensBulwark, 3, 0), local.OwnerClientId, gFrom + new Vector3(-2.2f, -0.1f, 5f));
                lobbyMotor.SetPitch(5f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "1d_gear_legendary");

                var skullAt = gFrom + new Vector3(-3.5f, -0.1f, 0.5f);
                var shotSkull = DungeonDirector.Instance.ServerDebugSkull(skullAt, ulong.MaxValue - 1);
                var campMourner = DungeonDirector.Instance.ServerDebugSpawnMourner(skullAt + new Vector3(-1.5f, 0f, 1.8f), Vector3.right);
                lobbyMotor.Teleport(gFrom, Quaternion.LookRotation(Vector3.left));
                lobbyMotor.SetPitch(22f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "1d_soul_skull");
                if (shotSkull != null && shotSkull.NetworkObject.IsSpawned) shotSkull.NetworkObject.Despawn();
                if (campMourner != null) campMourner.GetComponent<Health>().ServerDamage(1e6f, campMourner.transform.position);

                var wheelPings = local.GetComponent<PlayerPings>();
                wheelPings.DebugShowWheel(true, new Vector2(0f, 80f));
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1e_ping_wheel");
                wheelPings.DebugShowWheel(false, Vector2.zero);
                lobbyMotor.SetPitch(0f);

                for (int ri = 0; ri < 18; ri++) ap.ServerAddRelic((Relic)ri);
                yield return null;
                UI.GameHud.DebugShowStats = true;
                yield return null;
                yield return Shot(dir, "1e_stat_sheet");
                UI.GameHud.DebugShowStats = false;
                ap.ServerStow(new GearItem(GearId.KingsguardHauberk, 2, 1));
                ap.ServerStow(new GearItem(GearId.LuckyKnucklebone, 0, 0));
                ap.ServerStow(new GearItem(GearId.WardensBulwark, 3, 0));
                local.GetComponent<UI.GameHud>().DebugOpenInventory(true);
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1e_inventory");
                local.GetComponent<UI.GameHud>().DebugInventoryTab(1);
                yield return null;
                yield return Shot(dir, "1e_craft");
                local.GetComponent<UI.GameHud>().DebugInventoryTab(0);
                local.GetComponent<UI.GameHud>().DebugOpenInventory(false);
                ap.ServerResetRun();
            }

            {
                var lm = local.GetComponent<FirstPersonMotor>();
                var cat = FindObjectsByType<CampCat>(FindObjectsSortMode.None).FirstOrDefault();
                if (cat != null)
                {
                    var cp = cat.transform.position + cat.transform.forward * 1.6f + cat.transform.right * 0.6f + Vector3.up * 0.1f;
                    lm.Teleport(cp, Quaternion.LookRotation(cat.transform.position - cp));
                    lm.SetPitch(30f);
                    yield return new WaitForSeconds(0.2f);
                    yield return Shot(dir, "0s_cat");

                    cat.PickUpRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.25f);
                    yield return Shot(dir, "0s_cat_pee");
                    yield return new WaitForSeconds(2.6f);
                    cp = cat.transform.position + cat.transform.forward * 1.2f + Vector3.up * 0.1f;
                    lm.Teleport(cp, Quaternion.LookRotation(cat.transform.position - cp));
                    yield return null;
                    cat.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.2f);
                    cat.PickUpRpc(local.NetworkObject);
                    lm.SetPitch(15f);
                    yield return new WaitForSeconds(0.35f);
                    yield return Shot(dir, "0s_cat_smile");
                    local.GetComponent<PlayerProgress>().ServerResetRun();
                }
                var tentFrom = Lobby.TentCenter + new Vector3(-3.6f, 0.1f, 0f);
                lm.Teleport(tentFrom, Quaternion.LookRotation(Lobby.TentCenter + new Vector3(2f, 0f, -0.6f) - tentFrom));
                lm.SetPitch(12f);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "0s_tent_games");
                lm.SetPitch(0f);

                var ride = CarriageRide.Instance;
                if (ride != null)
                {
                    var side = ride.transform.position + new Vector3(-6.5f, 0.1f, -2.5f);
                    lm.Teleport(side, Quaternion.LookRotation(ride.transform.position + Vector3.forward * 1.5f - side));
                    lm.SetPitch(4f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "0w_carriage");
                    var gateIn = Lobby.Origin + new Vector3(1.5f, 0.1f, Lobby.Radius - 3f);
                    lm.Teleport(gateIn, Quaternion.LookRotation(Vector3.forward));
                    lm.SetPitch(-2f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "0w_forest_road");
                    lm.SetPitch(0f);
                    var me = local.GetComponent<PlayerLife>();
                    lm.Teleport(ride.SeatGround(1) + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.back));
                    yield return new WaitForSeconds(0.3f);
                    me.Seat.Value = 1;
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "0t_seated");
                    DungeonDirector.Instance.ServerBoard();
                    yield return new WaitForSeconds(3.6f);
                    yield return Shot(dir, "0t_departure_gate");
                    yield return new WaitForSeconds(2.2f);
                    yield return Shot(dir, "0t_departure_road");
                    for (float t = 0f; t < 6f && DungeonDirector.Instance.Phase.Value != RunPhase.Exploring; t += 0.2f) yield return new WaitForSeconds(0.2f);
                }
            }

            if (DungeonDirector.Instance.Phase.Value != RunPhase.Exploring) DungeonDirector.Instance.ServerStartRun();
            yield return new WaitForSeconds(2.5f);

            var layout = DungeonDirector.Layout;
            if (layout == null)
            {
                Debug.Log("[Smoke] FAIL screenshots: no local player or layout");
                Application.Quit(1);
                yield break;
            }

            var motor = local.GetComponent<FirstPersonMotor>();
            motor.enabled = false;

            yield return Shot(dir, "1_start_room");
            var sr = layout.StartRoom;
            var srFrom = sr.Center + new Vector3(-sr.Size.x * 0.42f, 0.1f, -sr.Size.y * 0.42f);
            motor.Teleport(srFrom, Quaternion.LookRotation(sr.Center - srFrom));
            motor.SetPitch(12f);
            yield return new WaitForSeconds(0.4f);
            yield return Shot(dir, "1_start_room_wide"); yield return SamplePerf("1_start_room_wide");

            {
                var bcam = Art.ViewCamera.Current;
                var bf = bcam != null ? bcam.transform.forward : local.transform.forward;
                bf.y = 0f; bf = bf.sqrMagnitude > 0.01f ? bf.normalized : Vector3.forward;
                var bside = Vector3.Cross(Vector3.up, bf);
                Art.BloodSpatter.Splash(local.transform.position + bf * 5f, 0.2f);
                Art.BloodSpatter.Splash(local.transform.position + bf * 6f + bside * 1.2f, 0.12f);
                Art.BloodSpatter.Splash(local.transform.position + bf * 6.5f - bside * 1f, 0.2f);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "2c_blood");
            }

            UI.FloorReport.DebugFill();
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "2f_floor_report");
            UI.FloorReport.Rows.Clear();

            {
                var ccam = Art.ViewCamera.Current;
                var cf = ccam != null ? ccam.transform.forward : local.transform.forward;
                cf.y = 0f; cf = cf.sqrMagnitude > 0.01f ? cf.normalized : Vector3.forward;
                var cruc = DungeonDirector.Instance.ServerDebugShrine(World.SideShrine.Kind.Crucible, local.transform.position + cf * 2.6f);
                if (cruc != null) cruc.transform.rotation = Quaternion.LookRotation(-cf);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "2g_relic_crucible");
                if (cruc != null) cruc.NetworkObject.Despawn();
            }

            var door = FindObjectsByType<SwingDoor>(FindObjectsSortMode.None).OrderBy(d => (d.transform.position - local.transform.position).sqrMagnitude).FirstOrDefault();
            if (door != null)
            {
                var dp = door.transform.position;
                var toRoom = DungeonDirector.Layout.Rooms.OrderBy(r => (r.Center - dp).sqrMagnitude).First().Center - dp; toRoom.y = 0f;
                var standD = dp + toRoom.normalized * 5.5f; standD.y = dp.y + 0.1f;
                motor.Teleport(standD, Quaternion.LookRotation(Vector3.ProjectOnPlane(dp - standD, Vector3.up)));
                motor.SetPitch(5f);
                yield return new WaitForSeconds(4.5f);
                yield return Shot(dir, "1p_door_closed");
                motor.Teleport(dp + toRoom.normalized * 3f + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.ProjectOnPlane(-toRoom, Vector3.up)));
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "1p_door_open");
                motor.SetPitch(0f);
            }

            var rat = FindObjectsByType<Art.Critter>(FindObjectsSortMode.None).Where(c => c.Type == Art.Critter.Kind.Rat).OrderBy(c => (c.transform.position - local.transform.position).sqrMagnitude).FirstOrDefault();
            if (rat != null)
            {
                var room0 = DungeonDirector.Layout.Rooms.OrderBy(r => (r.Center - local.transform.position).sqrMagnitude).First();
                var stand = room0.Center + new Vector3(1.5f, 0f, 1.5f);
                var rp = room0.Center + new Vector3(2.6f, 0.01f, 2.6f);
                rat.DebugHold(rp);
                motor.Teleport(stand + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.ProjectOnPlane(rp - stand, Vector3.up)));
                motor.SetPitch(45f);
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1_rat");
                motor.SetPitch(0f);
                rat.enabled = true;
            }
            motor.SetPitch(0f);
            var map = local.GetComponent<UI.Minimap>();
            map.Large = true;
            yield return null;
            yield return Shot(dir, "1a_large_map");
            map.Large = false;

            foreach (var hw in FindObjectsByType<CrackedWall>(FindObjectsSortMode.None).OrderBy(x => x.Breach.Value).ToArray())
            {
                var hf = hw.transform.position - hw.transform.forward * 3.2f + Vector3.up * 0.1f;
                motor.Teleport(hf, Quaternion.LookRotation(hw.transform.forward));
                yield return new WaitForSeconds(0.6f);
                if (!hw.Breach.Value)
                {
                    yield return Shot(dir, "1f_secret_wall");
                    hw.GetComponent<Health>().ServerDamage(1000f, hf, local.NetworkObjectId);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "1g_secret_alcove");
                }
                else
                {
                    hw.ServerTriggerBreach(null);
                    yield return new WaitForSeconds(1.0f);
                    yield return Shot(dir, "1h_breach_rumble");
                    yield return new WaitForSeconds(0.75f);
                    yield return Shot(dir, "1i_breach_open");
                    break;
                }
            }

            foreach (var room in layout.Rooms)
            {
                if (room.Feature == RoomFeature.None) continue;
                var fp = room.Center + new Vector3(-room.Size.x * 0.42f, 0.1f, -room.Size.y * 0.42f);
                if (room.Feature != RoomFeature.Crypt)
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (!(e is BossBrain) && room.Contains(e.transform.position, 1f)) e.GetComponent<Health>().ServerDamage(1e6f, fp);
                var look = room.Center - fp;
                if (room.Feature == RoomFeature.Chasm)
                {
                    fp = new Vector3(room.Pit.xMin - 0.8f, 0.1f, room.Pit.center.y + room.Pit.height * 0.25f);
                    look = Vector3.right;
                }
                motor.Teleport(fp, Quaternion.LookRotation(look));
                motor.SetPitch(room.Feature == RoomFeature.Chasm ? 50f : 0f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "1c_feature_" + room.Feature);
                motor.SetPitch(0f);
            }

            foreach (var room in layout.Rooms)
            {
                if (room.Kind != RoomKind.Combat) continue;
                var p = room.Center + new Vector3(-room.Size.x * 0.35f, 0.1f, -room.Size.y * 0.35f);
                motor.Teleport(p, Quaternion.LookRotation(room.Center - p));
                yield return new WaitForSeconds(1.5f);
                yield return Shot(dir, "2_combat_room"); yield return SamplePerf("2_combat_room");

                var all = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(e => !(e is BossBrain) && !e.IsDead).ToArray();
                var anchor = all.FirstOrDefault();
                var inRoom = anchor == null ? new EnemyBrain[0] : all.OrderBy(e => Vector3.Distance(e.transform.position, anchor.transform.position)).Take(3).ToArray();
                if (anchor != null)
                {
                    var look = anchor.transform.position + anchor.transform.forward * 5f + Vector3.up * 0.1f;
                    motor.Teleport(look, Quaternion.LookRotation(anchor.transform.position - look));
                    yield return new WaitForSeconds(0.3f);
                }
                if (inRoom.Length > 0) inRoom[0].GetComponent<Health>().ServerChill(10f);
                if (inRoom.Length > 1) inRoom[1].GetComponent<Health>().ServerMark(10f);
                if (inRoom.Length > 2) { inRoom[2].ServerStun(10f); inRoom[2].ServerTaunt(local.GetComponent<Health>(), 10f); }
                foreach (var e in inRoom) e.ServerStun(10f);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "2a_status_tags");

                {
                    var row = new System.Collections.Generic.List<EnemyBrain>();
                    var affixes = new[] { EliteAffix.Warded, EliteAffix.Swift, EliteAffix.Frenzied, EliteAffix.Thorned, EliteAffix.Volatile, EliteAffix.Splitting };
                    var fwd = local.transform.forward; var side = local.transform.right;
                    for (int i = 0; i < affixes.Length; i++)
                    {
                        var e = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + fwd * 6f + side * ((i - 2.5f) * 1.6f), false);
                        if (e == null) continue;
                        e.ServerMakeElite(affixes[i]);
                        if (affixes[i] == EliteAffix.Frenzied) e.GetComponent<Health>().ServerSetFraction(0.4f);
                        e.ServerStun(8f);
                        row.Add(e);
                    }
                    var rager = DungeonDirector.Instance.ServerDebugSpawn("brute", local.transform.position + fwd * 8.5f, false);
                    if (rager != null) { rager.ServerEnrage(8f); rager.ServerStun(8f); row.Add(rager); }
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "2a_elite_looks");
                    foreach (var e in row) if (e != null && e.IsSpawned) e.NetworkObject.Despawn();
                }

                {
                    var sp5 = local.GetComponent<Flasks>();
                    if (sp5 != null) sp5.Rare.Value = 0;
                    if (sp5 != null && sp5.ServerGiveRare(Progression.RareItem.PhoenixTome))
                    {
                        sp5.ServerUseRare();
                        yield return new WaitForSeconds(1.6f);

                        var birdNow = Phoenix.All.LastOrDefault();
                        if (birdNow != null)
                        {
                            var lookTo = birdNow.transform.position - (local.transform.position + Vector3.up * 1.6f);
                            local.GetComponent<FirstPersonMotor>().Teleport(local.transform.position, Quaternion.LookRotation(new Vector3(lookTo.x, 0f, lookTo.z)));
                            local.GetComponent<FirstPersonMotor>().SetPitch(-Mathf.Atan2(lookTo.y, new Vector2(lookTo.x, lookTo.z).magnitude) * Mathf.Rad2Deg);
                            yield return new WaitForSeconds(0.25f);
                        }
                        yield return Shot(dir, "2a_phoenix");
                        sp5.ServerGiveRare(Progression.RareItem.Bloodfury);
                        yield return null;
                        yield return Shot(dir, "2a_rare_slot");
                        local.GetComponent<FirstPersonMotor>().SetPitch(0f);
                        sp5.ServerReset(); sp5.ServerStartingPouch();
                        foreach (var bird in Phoenix.All.ToArray()) if (bird != null && bird.IsSpawned) bird.NetworkObject.Despawn();
                    }
                }

                if (anchor != null)
                {
                    var close = anchor.transform.position + anchor.transform.forward * 2.2f + Vector3.up * 0.1f;
                    motor.Teleport(close, Quaternion.LookRotation(anchor.transform.position - close));
                    yield return new WaitForSeconds(0.25f);
                    anchor.GetComponent<Health>().ServerDamage(anchor.GetComponent<Health>().Max.Value * 0.15f, close, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.06f);
                    yield return Shot(dir, "2c_hit_impact");

                    {
                        var camT = Art.ViewCamera.Current != null ? Art.ViewCamera.Current.transform : local.transform;
                        var eye = camT.position;
                        var fwd = Vector3.ProjectOnPlane(camT.forward, Vector3.up).normalized;
                        var at = Art.Vfx.Floor(eye + fwd * 4.5f);
                        var right = Vector3.Cross(Vector3.up, fwd);
                        Art.Vfx.Flash(at + Vector3.up * 1.4f + right * -1.5f, new Color(1f, 0.6f, 0.25f), 6f, 10f, 1.5f);
                        Art.Vfx.Fireball(at + Vector3.up * 0.8f + right * 1.6f, 1.6f, new Color(1f, 0.5f, 0.15f));
                        Art.FxSprite.Scorch(at + right * 1.6f, 1.6f);
                        Art.FxSprite.MagicCircle(at, 1.8f, 3f, new Color(0.7f, 0.4f, 1f));
                        Art.Vfx.Smoke(at + right * -1.5f, 3, 0.8f, 2.5f);
                        Art.Vfx.HitImpact(at + Vector3.up * 1.2f, eye, 1f, new Color(1f, 0.9f, 0.6f));
                        yield return new WaitForSeconds(0.12f);
                        yield return Shot(dir, "2d_fx_sprites");
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "2d_fx_sprites_later");
                    }

                    local.ViewModelSwing(0.12f, 0.4f, 1f);
                    yield return new WaitForSeconds(0.2f);
                    yield return Shot(dir, "2d_swing_trail");

                    yield return new WaitForSeconds(0.6f);
                    Time.timeScale = 0.12f;

                    int cut = 0;
                    foreach (float side in new[] { 1f, -1f, 1f })
                    {
                        local.ViewModelSwing(Player.KnightKit.SwingWindup, Player.KnightKit.SwingStrike + 0.3f, side);
                        string label = cut == 2 ? "over" : side > 0 ? "fore" : "back";
                        for (int f = 0; f < 6; f++)
                        {
                            yield return new WaitForSeconds(0.05f);
                            yield return Shot(dir, "2e_swing_" + label + f);
                        }
                        cut++;
                        yield return new WaitForSeconds(0.02f);
                    }
                    Time.timeScale = 1f;

                    yield return new WaitForSeconds(8.3f);
                    yield return Shot(dir, "2e_idle_inspect");

                    var pclass = local.GetComponent<PlayerProgress>();
                    var was = pclass.ClassId.Value;
                    pclass.ClassId.Value = Classes.ClassId.Rogue;
                    yield return new WaitForSeconds(0.8f);
                    Time.timeScale = 0.12f;
                    foreach (float side in new[] { 1f, -1f })
                    {
                        local.ViewModelSwing(0.04f, 0.3f, side);
                        for (int f = 0; f < 4; f++)
                        {
                            yield return new WaitForSeconds(0.035f);
                            yield return Shot(dir, "2f_stab_" + (side > 0 ? "r" : "l") + f);
                        }
                        yield return new WaitForSeconds(0.3f);
                    }
                    Time.timeScale = 1f;

                    var casts = new (Classes.ClassId cls, Art.RigAction pose, string what)[]
                    {
                        (Classes.ClassId.Mage, Art.RigAction.Thrust, "wave"), (Classes.ClassId.Mage, Art.RigAction.Summon, "meteor"),
                        (Classes.ClassId.Cleric, Art.RigAction.Pray, "consecrate"), (Classes.ClassId.Cleric, Art.RigAction.Point, "aegis"),
                        (Classes.ClassId.Knight, Art.RigAction.Plant, "banner"), (Classes.ClassId.Knight, Art.RigAction.Roar, "warcry"),
                        (Classes.ClassId.Ranger, Art.RigAction.Draw, "volley"), (Classes.ClassId.Rogue, Art.RigAction.Vanish, "smoke"),
                        (Classes.ClassId.Rogue, Art.RigAction.Fan, "fan"), (Classes.ClassId.Flagellant, Art.RigAction.Lash, "chain"),
                        (Classes.ClassId.PlagueDoctor, Art.RigAction.Siphon, "expunge"), (Classes.ClassId.PlagueDoctor, Art.RigAction.Cast, "miasma"),
                    };
                    foreach (var (castCls, pose, what) in casts)
                    {
                        if (pclass.ClassId.Value != castCls)
                        {
                            pclass.ClassId.Value = castCls;
                            yield return new WaitForSeconds(1f);
                        }
                        Time.timeScale = 0.25f;
                        local.Gesture(pose, 0.8f);
                        yield return new WaitForSeconds(0.36f);
                        yield return Shot(dir, "2g_cast_" + castCls.ToString().ToLowerInvariant() + "_" + what);
                        Time.timeScale = 1f;
                        yield return new WaitForSeconds(0.9f);
                    }
                    pclass.ClassId.Value = was;
                    yield return new WaitForSeconds(0.6f);
                }

                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                {
                    if (!(e is BossBrain) && room.Contains(e.transform.position, 1f)) e.GetComponent<Health>().ServerDamage(1e6f, p);
                }
                yield return new WaitForSeconds(1.8f);
                yield return Shot(dir, "2b_loot");
                break;
            }

            var boss = layout.BossRoom;
            var bp = boss.Center + (layout.BossSpawn - boss.Center).normalized * -9f + Vector3.up * 0.1f;
            motor.Teleport(bp, Quaternion.LookRotation(layout.BossSpawn - bp));
            yield return new WaitForSeconds(2.4f);
            yield return Shot(dir, "3_boss_room"); yield return SamplePerf("3_boss_room");
            {
                var dd = DungeonDirector.Instance;
                var side = Vector3.Cross(Vector3.up, (layout.BossSpawn - bp).normalized);
                var row = bp + (layout.BossSpawn - bp).normalized * 5f;
                dd.ServerDebugPylon(row - side * 3f);
                var balS = dd.ServerDebugEngine(ArenaEngine.Kind.Ballista, row - side * 1f, Vector3.zero);
                var brS = dd.ServerDebugEngine(ArenaEngine.Kind.Brazier, row + side * 1f, Vector3.zero);
                var wiS = dd.ServerDebugEngine(ArenaEngine.Kind.Winch, row + side * 3f, row + side * 3f + (layout.BossSpawn - bp).normalized * 4f);
                if (brS != null) brS.Lit.Value = true;
                motor.SetPitch(-6f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "3b_arena_devices");
                motor.SetPitch(0f);
            }

            motor.Teleport(bp, Quaternion.LookRotation(bp - layout.BossSpawn));
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "4_boss_room_back");

            if (layout.FlameTraps.Count > 0)
            {
                var trap = layout.FlameTraps[0];
                var along = Vector3.Cross(trap.Across, Vector3.up);
                var tp = trap.At + along * 4f + Vector3.up * 0.1f;
                motor.Teleport(tp, Quaternion.LookRotation(trap.At - tp));
                for (int w = 0; w < 120 && !FlameJet.Lit(trap.Phase, Pendulum.Clock + 0.2); w++) yield return new WaitForSeconds(0.05f);
                yield return new WaitForSeconds(0.35f);
                yield return Shot(dir, "1j_flame_trap");

                DungeonDirector.Instance.ChokedJets.Value |= 1UL;
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "1j6_vent_choked");
                DungeonDirector.Instance.ChokedJets.Value = 0;
            }

            var shotPlate = FindObjectsByType<SpikeTrap>(FindObjectsSortMode.None).FirstOrDefault();
            if (shotPlate != null)
            {
                var pp = shotPlate.transform.position;

                var tp = pp - shotPlate.transform.forward * (SpikeTrap.Length / 2f + SpikeTrap.PlateLength + 1.6f) + Vector3.up * 0.1f;
                motor.Teleport(tp, Quaternion.LookRotation(Flat3(shotPlate.transform.forward)));
                motor.SetPitch(30f);
                shotPlate.Hidden.Value = false;
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1j2_spike_plate");
                shotPlate.Hidden.Value = true;
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1j3_spike_plate_hidden");
                shotPlate.Hidden.Value = false;
                shotPlate.Jammed.Value = true;
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1j5_spike_jammed");
                shotPlate.Jammed.Value = false;
                Art.SnareNet.Spawn(pp, Player.RangerKit.SnareRadius, 3f);
                yield return new WaitForSeconds(0.45f);
                yield return Shot(dir, "1j4_snare_net");
                motor.SetPitch(0f);
                yield return new WaitForSeconds(0.2f);
            }

            {
                var cellar = layout.Rooms.FirstOrDefault(r => r.Cellar);
                if (cellar != null)
                {
                    var hs = cellar.HatchSpot;
                    var hp = hs + new Vector3(2.4f, 0.1f, 1.2f);
                    motor.Teleport(hp, Quaternion.LookRotation(Flat3(hs - hp)));
                    motor.SetPitch(38f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "1q_cellar_hatch");
                    var cc = cellar.CellarCenter;
                    var ci = cc + new Vector3(-DungeonLayout.CellarSize * 0.38f, 0.1f, -DungeonLayout.CellarSize * 0.38f);
                    motor.Teleport(ci, Quaternion.LookRotation(Flat3(cc - ci)));
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "1q2_cellar_inside");
                    motor.SetPitch(0f);
                }
                var spot = layout.PlayerSpawnFor(local.OwnerClientId);
                var fwd = local.transform.forward;
                motor.Teleport(spot, Quaternion.LookRotation(Flat3(fwd)));
                yield return new WaitForSeconds(0.3f);
                var ddS = DungeonDirector.Instance;
                var rift = ddS.ServerDebugRift(spot + Flat3(fwd) * 4f + Vector3.up * 1.2f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "1s_soul_rift");
                if (rift != null && rift.IsSpawned) rift.NetworkObject.Despawn();
                var startRoom = layout.Rooms.OrderBy(r => (r.Center - spot).sqrMagnitude).First();
                int before = EnemyBrain.All.Count;
                ddS.ServerErupt(startRoom);
                yield return null;
                var first = EnemyBrain.All.Skip(before).FirstOrDefault(b => b != null);
                if (first != null)
                {
                    var fp = first.transform.position;
                    var from = spot;
                    var toFoe = Flat3(fp - from);
                    if (toFoe.magnitude > 4.5f) from = fp - toFoe.normalized * 4.5f;
                    motor.Teleport(from + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(fp - from)));
                }
                yield return new WaitForSeconds(0.35f);
                yield return Shot(dir, "1t_spawn_tell");
                yield return new WaitForSeconds(0.7f);
                yield return Shot(dir, "1t2_spawn_emerging");
                foreach (var b in EnemyBrain.All.Skip(before).ToList()) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
            }

            var champ = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => e.IsChampion && !e.IsDead);
            if (champ != null)
            {
                champ.ServerStun(30f);
                champ.ServerAddThreat(local.NetworkObjectId, 60f);
                var cp = champ.transform.position + champ.transform.forward * 4f + Vector3.up * 0.1f;
                motor.Teleport(cp, Quaternion.LookRotation(champ.transform.position - cp));
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "1k_champion");
            }

            var wheelS = FindObjectsByType<FateWheel>(FindObjectsSortMode.None).FirstOrDefault();
            if (wheelS != null)
            {
                var wp = wheelS.transform.position + wheelS.transform.forward * 4.5f + Vector3.up * 0.1f;
                motor.Teleport(wp, Quaternion.LookRotation(wheelS.transform.position + Vector3.up * 1.2f - wp - Vector3.up * 1.6f));
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "1l_wheel_of_fate");
            }

            var relS = Reliquary.Current;
            if (relS != null)
            {
                var rp = relS.transform.position + new Vector3(1.8f, 0.1f, 1.8f);
                motor.Teleport(rp, Quaternion.LookRotation(relS.transform.position + Vector3.up * 0.4f - rp - Vector3.up * 1.6f));
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "1m_reliquary");
            }

            {
                var lectern = FindObjectsByType<LorePage>(FindObjectsSortMode.None).FirstOrDefault();
                if (lectern != null)
                {
                    var lpp = lectern.transform.position - lectern.transform.forward * 1.6f + Vector3.up * 0.1f;
                    motor.Teleport(lpp, Quaternion.LookRotation(lectern.transform.position - lpp));
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "1o_lectern");
                    lectern.DebugRead();
                    yield return null;
                    yield return Shot(dir, "1o_journal_page");
                }
                var lever = FindObjectsByType<Lever>(FindObjectsSortMode.None).FirstOrDefault();
                if (lever != null)
                {
                    var lp = lever.transform.position + lever.transform.forward * 2.2f + Vector3.up * 0.1f;
                    motor.Teleport(lp, Quaternion.LookRotation(lever.transform.position + Vector3.up * 1.3f - lp - Vector3.up * 1.6f));
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "1n_vault_lever");
                }
                var bossNow = BossBrain.Active;
                if (bossNow != null && !bossNow.IsDead)
                {
                    var bpos = bossNow.transform.position;
                    var bfrom = bpos + (layout.BossRoom.Center - bpos).normalized * 8f + Vector3.up * 0.1f;
                    if ((bfrom - bpos).sqrMagnitude < 4f) bfrom = bpos + Vector3.back * 8f + Vector3.up * 0.1f;
                    motor.Teleport(bfrom, Quaternion.LookRotation(Vector3.ProjectOnPlane(bpos - bfrom, Vector3.up)));
                    yield return new WaitForSeconds(0.3f);
                    bossNow.Health.ServerDamage(1e6f, bossNow.transform.position);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "4b_boss_falls");
                    yield return new WaitForSeconds(0.7f);
                    var ex = DungeonDirector.ExitPosition;
                    var ep = ex + (layout.BossRoom.Center - ex).normalized * 7f + Vector3.up * 0.1f;
                    if ((ep - ex).sqrMagnitude < 1f) ep = ex + Vector3.back * 7f + Vector3.up * 0.1f;
                    motor.Teleport(ep, Quaternion.LookRotation(ex - ep));
                    yield return new WaitForSeconds(7f);
                    yield return Shot(dir, "4c_exit_portal");
                }
            }

            var shotFeatures = new System.Collections.Generic.HashSet<RoomFeature>(layout.Rooms.Select(r => r.Feature));

            DungeonDirector.Instance.ServerDebugStartFloor(3);
            yield return new WaitForSeconds(2.5f);
            var deepRoom = DungeonDirector.Layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Combat);
            if (deepRoom != null)
            {
                var df = deepRoom.Center + new Vector3(-deepRoom.Size.x * 0.4f, 0.1f, -deepRoom.Size.y * 0.4f);
                motor.Teleport(df, Quaternion.LookRotation(deepRoom.Center - df));
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "5_floor4_deeper");
            }

            foreach (int bd in new[] { 3, 5, 7 })
            {
                DungeonDirector.Instance.ServerDebugStartFloor(bd);
                yield return new WaitForSeconds(2.5f);
                var db = BossBrain.Active;
                if (db == null || (db.DashKind != BossBrain.DashStyle.Leap && db.DashKind != BossBrain.DashStyle.Blink)) continue;
                db.Dormant = false;
                var dbp = db.transform.position;
                var dfw = Flat3(db.transform.forward);
                var stand = dbp + dfw * 11f;
                if (UnityEngine.AI.NavMesh.SamplePosition(stand, out var dHit, 3f, UnityEngine.AI.NavMesh.AllAreas)) stand = dHit.position;
                motor.Teleport(stand + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(dbp - stand)));
                db.ServerAddThreat(local.NetworkObjectId, 100f);
                yield return new WaitForSeconds(0.6f);
                string bn = db.GetType().Name.Replace("Brain", "");
                bool began = db.ServerBossDash();
                Debug.Log("[Shots] " + bn + " dash " + db.DashKind + " began " + began);
                yield return new WaitForSeconds(EnemyBrain.BossDashTell * 0.6f);
                yield return Shot(dir, "3d_" + bn + "_dash_tell");
                yield return new WaitForSeconds(EnemyBrain.BossDashTell * 0.4f + 0.35f);
                yield return Shot(dir, "3d_" + bn + "_dash_after");
                if (db.DashKind == BossBrain.DashStyle.Leap)
                {
                    yield return new WaitForSeconds(1.5f);
                    var rp = db.transform.position + Flat3(db.transform.forward) * 2.5f;
                    motor.Teleport(rp + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(db.transform.position - rp)));
                    motor.SetPitch(20f);
                    db.ServerRepulse();
                    yield return new WaitForSeconds(BossBrain.RepulseTell * 0.6f);
                    yield return Shot(dir, "3d_repulse_tell");
                    motor.SetPitch(0f);
                }
                local.GetComponent<Health>().ServerSetFraction(1f);
            }

            for (int depth = 2; depth <= DungeonDirector.AbyssDepth; depth += 2)
            {
                DungeonDirector.Instance.ServerDebugStartFloor(depth);
                yield return new WaitForSeconds(2.5f);
                var l = DungeonDirector.Layout;

                var wardenS = BossBrain.Active;
                if (wardenS != null)
                {
                    var wv = wardenS.transform.position + wardenS.transform.forward * 7f + Vector3.up * 0.1f;
                    motor.Teleport(wv, Quaternion.LookRotation(wardenS.transform.position - wv));
                    motor.SetPitch(-8f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "3w_warden_floor" + (depth + 1));
                    motor.SetPitch(0f);
                }

                foreach (var room in l.Rooms)
                {
                    if (room.Feature == RoomFeature.None || !shotFeatures.Add(room.Feature)) continue;
                    var fromF = room.Center + new Vector3(-room.Size.x * 0.42f, 0.1f, -room.Size.y * 0.42f);
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (!(e is BossBrain) && room.Contains(e.transform.position, 1f)) e.GetComponent<Health>().ServerDamage(1e6f, fromF);
                    motor.Teleport(fromF, Quaternion.LookRotation(room.Center - fromF));
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "1c_feature_" + room.Feature + "_floor" + (depth + 1));
                    if (room.Balconies.Count > 0)
                    {
                        var d = DungeonLayout.Dir[room.Balconies[0]];
                        bool alongX = room.Balconies[0] == 0 || room.Balconies[0] == 2;
                        var deck = room.Center + new Vector3(d.x, 0f, d.y) * ((alongX ? room.Size.y : room.Size.x) / 2f - 1.6f) + Vector3.up * (DungeonLayout.BalconyHeight + 0.1f);
                        motor.Teleport(deck, Quaternion.LookRotation(room.Center - deck - Vector3.up * 2f));
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, "1c_feature_Gallery_balcony");
                    }
                }

                if (depth == 2)
                {
                    var oathSr = l.StartRoom;
                    var pa = oathSr.Center + Vector3.left * 3f;
                    var pb = oathSr.Center + Vector3.right * 3f;
                    var staged = DungeonDirector.Instance.ServerDebugOath(pa, pb, oathSr.Center + Vector3.forward * 4f);
                    var view = oathSr.Center + Vector3.back * 4.5f + Vector3.up * 0.1f;
                    motor.Teleport(view, Quaternion.LookRotation(oathSr.Center - view));
                    motor.SetPitch(22f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "1d_oath_plates");
                    motor.SetPitch(0f);
                    if (staged != null && staged.IsSpawned) staged.NetworkObject.Despawn();
                    foreach (var st in Carryable.All.OfType<OathStone>().ToList()) if (st != null && st.IsSpawned) st.NetworkObject.Despawn();

                    var napAt = oathSr.Center + Vector3.right * 3.6f + Vector3.forward * 3.2f;
                    var nap = DungeonDirector.Instance.ServerDebugShaftCat(napAt);
                    var napView = napAt + new Vector3(-1.4f, 0.1f, -1.4f);
                    motor.Teleport(napView, Quaternion.LookRotation(napAt - napView));
                    motor.SetPitch(38f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "1d_shaft_cat");
                    motor.SetPitch(0f);
                    if (nap != null && nap.IsSpawned) nap.NetworkObject.Despawn();
                    UI.GameHud.RoomCleared(true);
                    DungeonDirector.Instance.ServerDebugEvent(FloorEvent.Gilded);
                    UI.StatusEffects.DebugHover = 0;
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot(dir, "1d_room_cleared_event");
                    UI.StatusEffects.DebugHover = -1;
                    DungeonDirector.Instance.ServerDebugEvent(FloorEvent.None);
                }

                var oathRoom = l.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Oath);
                if (oathRoom != null && oathRoom.FeatureSpots.Count >= 4)
                {
                    var ofrom = oathRoom.FeatureSpots[2] + (oathRoom.FeatureSpots[2] - oathRoom.FeatureSpots[3]).normalized * 1.5f + Vector3.up * 0.1f;
                    motor.Teleport(ofrom, Quaternion.LookRotation(oathRoom.FeatureSpots[3] - ofrom));
                    motor.SetPitch(12f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "1d_oath_room_floor" + (depth + 1));
                    motor.SetPitch(0f);
                }
                foreach (var room in l.Rooms)
                {
                    if (room.Kind != RoomKind.Combat) continue;
                    var from = room.Center + new Vector3(-room.Size.x * 0.4f, 0.1f, -room.Size.y * 0.4f);
                    motor.Teleport(from, Quaternion.LookRotation(room.Center - from));
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "5_floor" + (depth + 1));
                    if (DungeonDirector.Act(depth) == 1)
                    {
                        DungeonDirector.Instance.ServerDebugTide();
                        yield return new WaitForSeconds(1.5f);
                        UI.StatusEffects.DebugHover = 0;
                        yield return Shot(dir, "5_floor3_mire");
                        UI.StatusEffects.DebugHover = -1;
                    }

                    if (DungeonBuilder.ThemeSpots.Count > 0)
                    {
                        var (tat, tin) = DungeonBuilder.ThemeSpots[DungeonBuilder.ThemeSpots.Count / 2];
                        var tfrom = tat + tin * 3.4f + Vector3.up * 0.1f;
                        motor.Teleport(tfrom, Quaternion.LookRotation(-tin));
                        motor.SetPitch(14f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "5_floor" + (depth + 1) + "_dressing");
                        motor.SetPitch(0f);
                        motor.Teleport(from, Quaternion.LookRotation(room.Center - from));
                        yield return new WaitForSeconds(0.3f);
                    }

                    foreach (var type in new[] { typeof(GhoulBrain), typeof(BruteBrain), typeof(NecromancerBrain), typeof(WraithBrain), typeof(ShieldbearerBrain), typeof(HoarderBrain), typeof(GargoyleBrain), typeof(PlaguebearerBrain), typeof(FrostWightBrain), typeof(HexerBrain), typeof(EntlingBrain), typeof(OrbweaverBrain), typeof(ChoirAcolyteBrain), typeof(AbyssEyeBrain), typeof(BonePiperBrain), typeof(CantorBrain) })
                    {
                        var e = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(b => b.GetType() == type && !b.IsDead);
                        if (e == null) continue;
                        e.ServerStun(30f);
                        var ep = e.transform.position + e.transform.forward * 3.2f + Vector3.up * 0.1f;
                        motor.Teleport(ep, Quaternion.LookRotation(e.transform.position - ep));
                        yield return new WaitForSeconds(0.5f);
                        yield return Shot(dir, "7_" + type.Name + "_floor" + (depth + 1));
                    }

                    if (depth == 6)
                    {
                        var sdeb = local.GetComponent<PlayerDebuffs>();
                        motor.Teleport(from, Quaternion.LookRotation(room.Center - from));
                        sdeb.ServerCleanse();
                        sdeb.ServerSilence(4f);
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "2b_silenced");
                        sdeb.ServerCleanse();
                        sdeb.ServerDaze(3f);
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "2b_dazed");
                        sdeb.ServerCleanse();

                        sdeb.ServerResetGrace();
                        sdeb.ServerRoot(4f);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "2b_rooted_ice");
                        sdeb.ServerCleanse();
                        sdeb.ServerHoldRoots(local.NetworkObjectId);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "2b_entangled");
                        sdeb.ServerReleaseRoots(local.NetworkObjectId);
                        sdeb.ServerPoison(4f, 0.1f);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "2b_poisoned");
                        sdeb.ServerCleanse();
                        sdeb.ServerCurse(4f, ulong.MaxValue);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "2b_cursed");
                        sdeb.ServerCleanse();
                        sdeb.ServerResetGrace();
                        sdeb.ServerMania(1.5f);
                        yield return new WaitForSeconds(0.5f);
                        yield return Shot(dir, "2b_mania");
                        sdeb.ServerCleanse();

                        var pouchS = local.GetComponent<Flasks>();
                        var lifeS = local.GetComponent<Health>();
                        lifeS.ServerSetFraction(0.4f);
                        pouchS.ServerAdd(Flasks.Kind.Health, 1);
                        pouchS.ServerDebugDrink(Flasks.Kind.Health);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "2c_potion_mend");
                        lifeS.ServerSetFraction(1f);
                        pouchS.ServerAdd(Flasks.Kind.Mana, 1);
                        pouchS.ServerDebugDrink(Flasks.Kind.Mana);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "2c_potion_draught");
                        yield return new WaitForSeconds(3f);
                        if (pouchS.ServerGiveRare(Progression.RareItem.Ironbark) && pouchS.ServerUseRare())
                        {
                            yield return new WaitForSeconds(1f);
                            yield return Shot(dir, "2c_ironbark");
                        }
                        yield return new WaitForSeconds(8f);
                        if (pouchS.ServerGiveRare(Progression.RareItem.Bloodfury) && pouchS.ServerUseRare())
                        {
                            yield return new WaitForSeconds(1f);
                            yield return Shot(dir, "2c_bloodfury");
                        }
                        sdeb.ServerResetGrace();
                        sdeb.ServerPoison(3f, 0.1f);
                        yield return new WaitForSeconds(0.6f);
                        sdeb.ServerCleanse();
                        yield return new WaitForSeconds(0.12f);
                        yield return Shot(dir, "2c_cleansed");
                    }

                    if (depth == 4)
                    {
                        var pFrom = room.Center + new Vector3(0f, 0.1f, -6f);
                        var piper = DungeonDirector.Instance.ServerDebugSpawn("piper", room.Center + new Vector3(0f, 0f, 3f), false) as BonePiperBrain;
                        if (piper != null)
                        {
                            piper.ServerStun(2f);
                            var close = piper.transform.position + Vector3.forward * -2.6f + Vector3.up * 0.1f;
                            motor.Teleport(close, Quaternion.LookRotation(piper.transform.position - close));
                            yield return new WaitForSeconds(0.6f);
                            yield return Shot(dir, "7_BonePiper_close");
                            yield return new WaitForSeconds(1.6f);
                            motor.Teleport(pFrom, Quaternion.LookRotation(piper.transform.position - pFrom));
                            float[] at = { 1.05f, 1.2f, 1.0f, 1.25f };
                            foreach (BonePiperBrain.Song sg in System.Enum.GetValues(typeof(BonePiperBrain.Song)))
                            {
                                piper.ServerBeginSong(sg);
                                yield return new WaitForSeconds(at[(int)sg]);
                                yield return Shot(dir, "7_BonePiper_" + sg);
                                yield return new WaitForSeconds(2.2f);
                            }
                            piper.GetComponent<Health>().ServerDamage(1e6f, piper.transform.position);
                        }
                    }

                    if (depth == 2)
                    {
                        var mournFrom = room.Center + Vector3.up * 0.1f;
                        var far = DungeonDirector.Instance.ServerDebugSpawnMourner(room.Center + new Vector3(-1.5f, 0f, 7f), Vector3.back);
                        var near = DungeonDirector.Instance.ServerDebugSpawnMourner(room.Center + new Vector3(1.4f, 0f, 2.6f), Vector3.back);
                        motor.Teleport(mournFrom, Quaternion.LookRotation(Vector3.forward));
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "7_MournerBrain_floor3");
                        foreach (var mn in new[] { far, near }) if (mn != null) mn.GetComponent<Health>().ServerDamage(1e6f, mn.transform.position);
                    }

                    if (depth == 2)
                    {
                        var tfromC = room.Center + Vector3.up * 0.1f;
                        motor.Teleport(tfromC, Quaternion.LookRotation(Vector3.forward));
                        var tm = DungeonDirector.Instance.ServerDebugTally(room.Center + Vector3.forward * 8f, stay: true);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "7_Tallyman_far");
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "7_Tallyman_near");
                        DungeonDirector.Instance.ServerDebugDismissTally();
                        yield return new WaitForSeconds(3f);
                    }

                    var archer = FindObjectsByType<ArcherBrain>(FindObjectsSortMode.None).FirstOrDefault();
                    if (archer != null)
                    {
                        archer.ServerStun(30f);
                        var ap = archer.transform.position + archer.transform.forward * 2.2f + Vector3.up * 0.1f;
                        motor.Teleport(ap, Quaternion.LookRotation(archer.transform.position - ap));
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "6_archer_closeup" + (depth + 1));
                    }
                    break;
                }
            }

            var someChest = FindObjectsByType<Chest>(FindObjectsSortMode.None).FirstOrDefault();
            if (someChest != null)
            {
                var cpos = someChest.transform.position;
                var side = someChest.transform.forward;
                foreach (var d in new[] { someChest.transform.forward, someChest.transform.right, -someChest.transform.right, -someChest.transform.forward })
                    if (!Physics.Raycast(cpos + Vector3.up, d, 2.8f)) { side = d; break; }
                var cp = cpos + side * 2.3f + Vector3.up * 0.1f;
                var flat = cpos - cp; flat.y = 0f;
                motor.Teleport(cp, Quaternion.LookRotation(flat));
                motor.SetPitch(28f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "8_chest");
                someChest.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(1f);
                yield return Shot(dir, "8b_chest_open");
                motor.SetPitch(0f);
            }
            var someUrn = FindObjectsByType<Breakable>(FindObjectsSortMode.None).FirstOrDefault();
            if (someUrn != null)
            {
                var up = someUrn.transform.position + (DungeonDirector.Layout.RoomAt(someUrn.transform.position, 2f)?.Center - someUrn.transform.position ?? Vector3.forward).normalized * 2.4f + Vector3.up * 0.1f;
                motor.Teleport(up, Quaternion.LookRotation(someUrn.transform.position - up));
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "8c_urns_barrels");
            }

            UI.PauseMenu.SetOpen(true);
            yield return null;
            yield return Shot(dir, "9_pause");
            UI.PauseMenu.DebugShowOptions(PauseMenuOf(local));
            yield return null;
            yield return Shot(dir, "9c_options");
            UI.OptionsPanel.Tab = 1;
            yield return null;
            yield return Shot(dir, "9c_options_display");
            UI.OptionsPanel.Tab = 2;
            yield return null;
            yield return Shot(dir, "9c_options_audio");
            UI.OptionsPanel.Tab = 0;
            UI.PauseMenu.DebugShowControls(PauseMenuOf(local));
            yield return null;
            yield return Shot(dir, "9c_controls");
            UI.PauseMenu.SetOpen(false);
            UI.RunSummary.DebugEpilogueAt = 12.5f;
            yield return null;
            yield return Shot(dir, "9d_epilogue");
            UI.RunSummary.DebugEpilogueAt = -1f;
            UI.PauseMenu.DebugShowGuide(PauseMenuOf(local));
            yield return null;
            yield return Shot(dir, "9a_guide");
            UI.PauseMenu.DebugShowGuide(PauseMenuOf(local), 1);
            yield return null;
            yield return Shot(dir, "9a_guide_dungeon");
            UI.PauseMenu.DebugShowGuide(PauseMenuOf(local), 2);
            yield return null;
            yield return Shot(dir, "9a_guide_journal");
            {
                var drawn = new System.Collections.Generic.HashSet<string>();
                foreach (var e in EnemyBrain.All)
                {
                    if (e == null || e.IsDead || drawn.Count >= 8) continue;
                    string kind = e.GetType().Name;
                    if (UI.Bestiary.IndexOf(kind) < 0 || !drawn.Add(kind)) continue;
                    UI.Bestiary.See(kind);
                    UI.BestiarySketch.Capture(e, kind);
                }
                while (UI.BestiarySketch.Drawing) yield return null;
                Debug.Log("[Smoke] bestiary sketches drawn: " + string.Join(", ", drawn));
                UI.PauseMenu.DebugShowGuide(PauseMenuOf(local), 3);
                yield return null;
                yield return Shot(dir, "9a_guide_bestiary");
            }
            UI.PauseMenu.SetOpen(false);

            shotsImmortal = false;
            foreach (var p in PlayerLife.All) p.Health.ServerDamage(1e6f, p.transform.position);
            yield return new WaitForSeconds(1f);
            yield return Shot(dir, "9b_run_summary");

            Debug.Log("[Smoke] screenshots done");
            Application.Quit(0);
        }

        public void Portraits(string dir, NetworkLauncher launcher) => StartCoroutine(PortraitSequence(dir, launcher));

        private IEnumerator PortraitSequence(string dir, NetworkLauncher launcher)
        {
            System.IO.Directory.CreateDirectory(dir);

            yield return new WaitForSeconds(1.5f);
            UI.MenuBackdrop.DebugShow(2);
            yield return new WaitForSeconds(2.5f);
            yield return Shot(dir, "title_descent");
            launcher.StartHost();
            yield return new WaitForSeconds(2f);
            var local = NetworkPlayer.Local;
            var motor = local.GetComponent<FirstPersonMotor>();
            local.GetComponent<Health>().IncomingModifiers.Insert(0, (d, f) => 0f);
            for (float t = 0f; t < 5f && !DungeonDirector.InLobby; t += 0.2f) yield return new WaitForSeconds(0.2f);
            var dd = DungeonDirector.Instance;
            dd.ServerDebugStartFloor(4);
            yield return new WaitForSeconds(3f);

            UI.LoadingScreen.AllowInTests = true;
            UI.LoadingScreen.Begin(UI.LoadingScreen.Kind.Descent, 0f);
            yield return new WaitForSeconds(1.4f);
            yield return Shot(dir, "loading_card");
            UI.LoadingScreen.Cancel(); UI.LoadingScreen.AllowInTests = false;
            yield return new WaitForSeconds(3f);

            var key = new GameObject("PortraitKey").AddComponent<Light>();
            key.type = LightType.Point; key.range = 14f; key.intensity = 3.5f; key.color = new Color(1f, 0.92f, 0.8f);
            IEnumerator Around(EnemyBrain e, string name, float dist)
            {
                foreach (var (yaw, tag) in new[] { (0f, "front"), (40f, "quarter"), (110f, "side") })
                {
                    if (e == null || !e.IsSpawned) yield break;
                    e.ServerStun(30f);
                    var dir3 = Quaternion.Euler(0f, yaw, 0f) * e.transform.forward;
                    var at = e.transform.position + dir3 * dist + Vector3.up * 0.1f;
                    motor.Teleport(at, Quaternion.LookRotation(Flat3(e.transform.position - at)));
                    key.transform.position = at + Vector3.up * 3.5f;
                    motor.SetPitch(-14f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, name + "_" + tag);
                }
                motor.SetPitch(0f);
            }
            var boss = BossBrain.Active;
            Debug.Log("[Portraits] guardian " + (boss != null ? boss.DisplayName : "none"));
            if (boss != null)
            {
                var inside = DungeonDirector.Layout.BossRoom.Center + Vector3.up * 0.1f;
                motor.Teleport(inside, Quaternion.LookRotation(Flat3(boss.transform.position - inside)));
                yield return new WaitForSeconds(9f);
                yield return Around(boss, "aldous", 7.5f);
                boss.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, boss.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(5f);
            }
            var br = DungeonDirector.Layout.BossRoom;
            var tc = dd.ServerDebugSpawnLair(2, br.Center, br.Size);
            yield return new WaitForSeconds(3.2f);
            foreach (var t2 in FindObjectsByType<TwiceCrownedBrain>(FindObjectsSortMode.None)) t2.ServerStun(30f);
            yield return new WaitForSeconds(0.5f);
            if (tc != null) yield return Around(tc, "twicecrowned", 6.5f);

            if (tc != null)
            {
                var at = tc.transform.position + tc.transform.forward * 10f + Vector3.up * 0.1f;
                motor.Teleport(at, Quaternion.LookRotation(Flat3(tc.transform.position - at)));
                key.transform.position = tc.transform.position + tc.transform.forward * 4f + Vector3.up * 4f;
                key.range = 20f;
                motor.SetPitch(-8f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "twicecrowned_pair");
            }
            Debug.Log("[Portraits] done");
            Application.Quit();
        }
    }
}
