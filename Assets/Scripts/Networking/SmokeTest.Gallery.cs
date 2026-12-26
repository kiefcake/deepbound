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
        public void Gallery(string dir, NetworkLauncher launcher) => StartCoroutine(GallerySequence(dir, launcher));

        private IEnumerator GallerySequence(string dir, NetworkLauncher launcher)
        {
            System.IO.Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(1f);
            launcher.StartHost();
            yield return new WaitForSeconds(2f);
            var local = NetworkPlayer.Local;
            var motor = local.GetComponent<FirstPersonMotor>();
            local.GetComponent<Health>().IncomingModifiers.Insert(0, (d, f) => 0f);
            for (float t = 0f; t < 5f && !DungeonDirector.InLobby; t += 0.2f) yield return new WaitForSeconds(0.2f);
            var dd = DungeonDirector.Instance;

            var cl = System.Environment.GetCommandLineArgs();
            int gp = System.Array.IndexOf(cl, "-galpart");
            string part = gp >= 0 && gp + 1 < cl.Length ? cl[gp + 1] : "sgrple";
            UI.GameHud.PhotoMode = true;
            if (part.Contains("s"))
            {
            dd.ServerDebugStartFloor(0);
            yield return new WaitForSeconds(4f);
            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (e != null && e.IsSpawned) e.ServerStun(60f);
            motor.SetPitch(75f);
            yield return new WaitForSeconds(0.6f);
            yield return Shot(dir, "self_lookdown");
            motor.SetPitch(0f);
            local.Rig?.PlayEmote(Art.Emote.Wave, 4f);
            yield return new WaitForSeconds(1.4f);
            yield return Shot(dir, "self_emote_wave");
            local.Rig?.PlayEmote(Art.Emote.Dance, 4f);
            yield return new WaitForSeconds(1.6f);
            yield return Shot(dir, "self_emote_dance");
            local.Rig?.PlayEmote(Art.Emote.None, 0f);
            yield return new WaitForSeconds(1f);
            }

            if (part.Contains("w"))
            {
                dd.ServerDebugStartFloor(2);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (foe != null && foe.IsSpawned) foe.ServerStun(90f);
                var wl = DungeonDirector.Layout;
                if (wl.Currents.Count > 0)
                {
                    var c = wl.Currents[0];
                    var along = Flat3(c.To - c.From).normalized;
                    var mid = Vector3.Lerp(c.From, c.To, 0.5f);
                    var eye = mid - along * 4.5f + new Vector3(-along.z, 0f, along.x) * 1.2f;
                    motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(mid - eye)));
                    motor.SetPitch(28f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "w_current");
                }
                if (wl.Vents.Count > 0)
                {
                    int vi = wl.Vents.FindIndex(v => v.At.y > -1f);
                    var vent = wl.Vents[vi >= 0 ? vi : 0];
                    var eye = vent.At + new Vector3(4.2f, 0f, 1.5f);
                    if (UnityEngine.AI.NavMesh.SamplePosition(eye, out var vh, 3f, UnityEngine.AI.NavMesh.AllAreas)) eye = vh.position;
                    motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(vent.At - eye)));
                    motor.SetPitch(12f);
                    for (float w = 0f; w < DungeonDirector.VentPeriod + 1f && DungeonDirector.StateOf(vent) != DungeonDirector.VentState.Warn; w += 0.05f) yield return new WaitForSeconds(0.05f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "w_vent_warn");
                    for (float w = 0f; w < 3f && DungeonDirector.StateOf(vent) != DungeonDirector.VentState.Burst; w += 0.02f) yield return new WaitForSeconds(0.02f);
                    yield return new WaitForSeconds(0.15f);
                    yield return Shot(dir, "w_vent_burst");
                }
                var wheel = FindObjectsByType<SluiceWheel>(FindObjectsSortMode.None).FirstOrDefault();
                if (wheel != null)
                {
                    var eye = wheel.transform.position + wheel.transform.forward * 3.2f + wheel.transform.right * 0.8f;
                    motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(wheel.transform.position - eye)));
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "w_sluice");
                    dd.ServerOpenSluice();
                    yield return new WaitForSeconds(2.5f);
                    yield return Shot(dir, "w_sluice_draining");
                    motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(eye - wheel.transform.position)));
                    motor.SetPitch(15f);
                    yield return new WaitForSeconds(DungeonDirector.DrainFall);
                    yield return Shot(dir, "w_drained");
                    dd.ServerDebugSluiceAt(-1000.0);
                    yield return new WaitForSeconds(1f);
                }
                var iceAt = local.transform.position + local.transform.forward * 4f;
                dd.ServerDebugFreeze(iceAt, DungeonDirector.FlaskIceRadius);
                motor.SetPitch(30f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "w_ice");
                motor.SetPitch(0f);
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("h"))
            {
                foreach (int depth in new[] { 0, 3 })
                {
                    dd.ServerDebugStartFloor(depth);
                    yield return new WaitForSeconds(4f);
                    foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (foe != null && foe.IsSpawned) foe.ServerStun(60f);
                    int shot = 0;
                    foreach (var echo in FindObjectsByType<Art.RoomEcho>(FindObjectsSortMode.None))
                    {
                        if (shot >= 3) break;
                        var front = echo.transform.position + echo.transform.forward * 7.5f;
                        if (UnityEngine.AI.NavMesh.SamplePosition(front, out var nh, 3f, UnityEngine.AI.NavMesh.AllAreas)) front = nh.position;
                        motor.Teleport(front + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(echo.transform.position - front)));
                        motor.SetPitch(8f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "e_echo_d" + depth + "_" + shot);
                        shot++;
                    }
                    motor.SetPitch(0f);
                }
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("q"))
            {
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                var qFoes = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead).ToList();
                foreach (var foe in qFoes) foe.ServerStun(90f);
                var qp = local.GetComponent<PlayerProgress>();
                NetworkPlayer.DebugShowHands = true;
                var start = local.transform.position;
                var mark = qFoes.Count > 0 ? qFoes.OrderBy(f => Vector3.Distance(f.transform.position, start)).First().transform.position : start + local.transform.forward * 8f;
                var stand = mark + Flat3(start - mark).normalized * 7f;
                if (UnityEngine.AI.NavMesh.SamplePosition(stand, out var qh, 3f, UnityEngine.AI.NavMesh.AllAreas)) stand = qh.position;
                var facing = Flat3(mark - stand).normalized;
                motor.Teleport(stand + Vector3.up * 0.1f, Quaternion.LookRotation(facing));
                motor.SetPitch(10f);
                dd.ServerDropLoot(stand + facing * 2.2f + Vector3.up * 0.5f, LootKind.Heirloom, 1, settle: false);
                yield return new WaitForSeconds(1.4f);
                yield return Shot(dir, "q_casket");
                motor.SetPitch(2f);
                var qClass = qp.ClassId.Value;
                foreach (var cls in new[] { Classes.ClassId.Mage, Classes.ClassId.Ranger, Classes.ClassId.Rogue, Classes.ClassId.Knight, Classes.ClassId.Cleric, Classes.ClassId.Flagellant, Classes.ClassId.PlagueDoctor })
                {
                    foreach (var foe in qFoes) if (foe != null && foe.IsSpawned) foe.ServerStun(20f);
                    qp.ClassId.Value = cls;
                    qp.ServerResetWeapons();
                    yield return new WaitForSeconds(0.6f);
                    qp.ServerGiveWeapon(Classes.Weapons.Pack(Classes.Weapons.HeirloomId(cls), 0));
                    qp.ServerEquip(1);
                    yield return new WaitForSeconds(1.2f);
                    string qn = "q_" + cls.ToString().ToLowerInvariant();
                    yield return Shot(dir, qn + "_idle");
                    UI.Binds.BotSetPrimary(true);
                    yield return new WaitForSeconds(cls == Classes.ClassId.Mage ? 1.5f : 0.4f);
                    yield return Shot(dir, qn + "_held");
                    if (cls == Classes.ClassId.Ranger)
                    {
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, qn + "_reload");
                    }
                    UI.Binds.BotSetPrimary(false);
                    yield return new WaitForSeconds(0.12f);
                    yield return Shot(dir, qn + "_loose");
                    yield return new WaitForSeconds(0.6f);
                    local.GetComponent<Emotes>().DebugEmote(Art.Emote.Point);
                    yield return new WaitForSeconds(1.1f);
                    yield return Shot(dir, qn + "_third");
                    yield return new WaitForSeconds(1.4f);
                }
                qp.ServerResetWeapons();
                NetworkPlayer.DebugShowHands = false;
                var qRight = Vector3.Cross(Vector3.up, facing).normalized;
                var cam = Art.ViewCamera.Current;
                var showcase = new GameObject("CurioShowcase").transform;
                var eye = cam != null ? cam.transform : local.transform;
                showcase.SetPositionAndRotation(eye.position + eye.forward * 1.5f, Quaternion.LookRotation(-Flat3(eye.forward)));
                for (int i = 0; i < Curios.Count; i++)
                    Art.CharacterArt.BuildCurio(Art.MeshKit.Pivot(showcase, "C" + i, new Vector3((i - (Curios.Count - 1) * 0.5f) * 0.32f, 0.12f, 0f), new Vector3(0f, 25f, 0f)), (Curio)(i + 1), 1.15f);
                for (int i = 1; i <= 3; i++)
                    Art.CharacterArt.BuildKey(Art.MeshKit.Pivot(showcase, "K" + i, new Vector3((i - 2f) * 0.3f, -0.26f, 0f), new Vector3(0f, 0f, 70f)), (KeyKind)i, 1.1f);
                var showLight = new GameObject("ShowLight").AddComponent<Light>();
                showLight.transform.SetParent(showcase, false);
                showLight.transform.localPosition = new Vector3(0f, 0.6f, 0.8f);
                showLight.range = 4f;
                showLight.intensity = 2.5f;
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "q_curios");
                Destroy(showcase.gameObject);
                Chest qCoffer = null;
                var qSpot = Vector3.zero;
                foreach (var c in FindObjectsByType<Chest>(FindObjectsSortMode.None).Where(c => !c.Opened.Value && !c.Mimic.Value).OrderBy(c => Vector3.Distance(c.transform.position, stand)))
                {
                    var spot = c.transform.position + c.transform.forward * 2.4f + c.transform.right * 0.8f;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(spot, out var sh, 0.4f, UnityEngine.AI.NavMesh.AllAreas) || Physics.Linecast(sh.position + Vector3.up * 1.5f, c.transform.position + c.transform.forward * 0.6f + Vector3.up * 0.6f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                    qCoffer = c;
                    qSpot = sh.position;
                    break;
                }
                if (qCoffer != null)
                {
                    foreach (var (kind, label) in new[] { (KeyKind.Bone, "bone"), (KeyKind.Gilded, "gilded") })
                    {
                        qCoffer.ServerSetLock(kind);
                        motor.Teleport(qSpot + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(qCoffer.transform.position - qSpot)));
                        motor.SetPitch(28f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "q_coffer_" + label);
                    }
                    qCoffer.ServerSetLock(KeyKind.None);
                }
                var qCarrier = dd.ServerDebugSpawn("skeleton", stand + facing * 1.7f, false, calm: true);
                if (qCarrier != null)
                {
                    motor.Teleport(stand + Vector3.up * 0.1f, Quaternion.LookRotation(facing));
                    motor.SetPitch(16f);
                    qCarrier.ServerGiveKey(KeyKind.Iron);
                    qCarrier.transform.rotation = Quaternion.LookRotation(-facing);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "q_carrier");
                    qCarrier.NetworkObject.Despawn();
                }
                qp.ClassId.Value = qClass;
                NetworkPlayer.DebugShowHands = false;
                motor.SetPitch(0f);
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("b"))
            {
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) foe.ServerStun(150f);
                var bp = local.GetComponent<PlayerProgress>();
                var bPouch = local.GetComponent<Flasks>();
                var bCam = Art.ViewCamera.Current;
                var bEye = bCam != null ? bCam.transform : local.transform;
                motor.SetPitch(0f);
                yield return new WaitForSeconds(0.3f);
                for (int page = 0; page * 15 < Relics.All.Length; page++)
                {
                    var shelf = new GameObject("RelicShelf").transform;
                    shelf.SetPositionAndRotation(bEye.position + Flat3(bEye.forward) * 1.7f, Quaternion.LookRotation(-Flat3(bEye.forward)));
                    for (int i = 0; i < 15 && page * 15 + i < Relics.All.Length; i++)
                        Art.RelicArt.Build(Art.MeshKit.Pivot(shelf, "R" + i, new Vector3((2 - i % 5) * 0.42f, (1 - i / 5) * 0.42f, 0f), new Vector3(0f, -25f, 0f)), Relics.All[page * 15 + i]);
                    var shelfLight = new GameObject("ShelfLight").AddComponent<Light>();
                    shelfLight.transform.SetParent(shelf, false);
                    shelfLight.transform.localPosition = new Vector3(0f, 0.5f, 1f);
                    shelfLight.range = 4f;
                    shelfLight.intensity = 2.5f;
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "b_relics_" + page);
                    Destroy(shelf.gameObject);
                }

                var cShow = new GameObject("NewCurios").transform;
                cShow.SetPositionAndRotation(bEye.position + Flat3(bEye.forward) * 0.9f, Quaternion.LookRotation(-Flat3(bEye.forward)));
                Art.CharacterArt.BuildCurio(Art.MeshKit.Pivot(cShow, "Mirror", new Vector3(0.16f, 0f, 0f), new Vector3(0f, -20f, 0f)), Curio.MirrorShard, 1.6f);
                Art.CharacterArt.BuildCurio(Art.MeshKit.Pivot(cShow, "Chalk", new Vector3(-0.16f, 0f, 0f), new Vector3(0f, 20f, 0f)), Curio.ChalkOfPassage, 1.6f);
                var cLight = new GameObject("CurioLight").AddComponent<Light>();
                cLight.transform.SetParent(cShow, false);
                cLight.transform.localPosition = new Vector3(0f, 0.4f, 0.6f);
                cLight.range = 3f;
                cLight.intensity = 2f;
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "b_curios_new");
                Destroy(cShow.gameObject);

                var tri = dd.ServerOfferRelics(local.transform.position + Flat3(bEye.forward) * 2.6f, settle: false, face: local.transform.position);
                if (tri != null)
                {
                    yield return new WaitForSeconds(1.6f);
                    motor.SetPitch(12f);
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot(dir, "b_triptych");
                    var mid = tri.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Slot1");
                    var focusAt = mid != null ? mid.position : tri.transform.position + Vector3.up;
                    var standTri = tri.transform.position + tri.transform.forward * 1.9f;
                    motor.Teleport(standTri + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(tri.transform.position - standTri)));
                    yield return new WaitForSeconds(0.3f);
                    var eyeAt = local.AimOrigin;
                    motor.SetPitch(Mathf.Atan2(eyeAt.y - focusAt.y, Flat3(focusAt - eyeAt).magnitude) * Mathf.Rad2Deg);
                    UI.GameHud.PhotoMode = false;
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "b_triptych_focus");
                    UI.GameHud.PhotoMode = true;
                    tri.ServerTake(bp, 1);
                    yield return new WaitForSeconds(0.45f);
                    yield return Shot(dir, "b_triptych_take");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "b_triptych_folded");
                }

                NetworkPlayer.DebugShowHands = true;
                motor.SetPitch(4f);
                var behind = dd.ServerDebugSpawn("skeleton", local.transform.position - local.transform.forward * 3.2f, false, calm: true);
                bPouch.CurioSlot.Value = 0;
                bPouch.ServerGiveCurio(Curio.MirrorShard);
                bPouch.ServerUseCurio(local.transform.position + local.transform.forward * 3f);
                yield return new WaitForSeconds(0.7f);
                yield return Shot(dir, "b_mirror_eye");
                var ahead = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 5f, false, calm: true);
                yield return new WaitForSeconds(0.3f);
                if (ahead != null)
                {
                    var aheadHp = ahead.GetComponent<Health>();
                    var myCentre = local.GetComponent<Health>().Center;
                    var shotFrom = aheadHp.Center + (myCentre - aheadHp.Center).normalized * 0.8f;
                    Arrows.ServerFire(shotFrom, myCentre - shotFrom, 15f, Team.Players, ahead.NetworkObjectId, 14f);
                    yield return new WaitForSeconds(0.36f);
                    yield return Shot(dir, "b_mirror_reflect");
                }
                bPouch.MirrorUntil.Value = 0;
                NetworkPlayer.DebugShowHands = false;
                foreach (var f in new[] { behind, ahead }) if (f != null && f.IsSpawned) f.NetworkObject.Despawn();

                bPouch.CurioSlot.Value = 0;
                var bEyePos = local.transform.position + Vector3.up * 1.5f;
                Vector3 bWall = default, bFace = default;
                bool bFound = false;
                for (int a = 0; a < 16 && !bFound; a++)
                {
                    var d = Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward;
                    if (!Physics.Raycast(bEyePos, d, out var wh, 10f, ~0, QueryTriggerInteraction.Ignore) || wh.distance < 3.4f) continue;
                    if (Mathf.Abs(wh.normal.y) > 0.3f || wh.collider.GetComponentInParent<Health>() != null || wh.collider.GetComponentInParent<Interactable>() != null) continue;
                    bWall = wh.point;
                    bFace = Flat3(wh.normal).normalized;
                    bFound = true;
                }
                if (bFound)
                {
                    var chalkStand = new Vector3(bWall.x, local.transform.position.y, bWall.z) + bFace * 3.2f;
                    motor.Teleport(chalkStand + Vector3.up * 0.1f, Quaternion.LookRotation(-bFace));
                    motor.SetPitch(-4f);
                    yield return new WaitForSeconds(0.4f);
                    bPouch.ServerGiveCurio(Curio.ChalkOfPassage);
                    bPouch.ServerUseCurio(local.transform.position + Vector3.up * 1.5f - bFace * 3.2f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "b_chalk_draw");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "b_chalk_door");
                }
                bPouch.CurioSlot.Value = 0;
                motor.SetPitch(0f);
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("n"))
            {
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                var nLife = local.GetComponent<PlayerLife>();
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead && (f.transform.position - local.transform.position).sqrMagnitude < 1600f))
                    foe.NetworkObject.Despawn();
                nLife.VeiledUntil = Time.time + 300f;
                UI.GameHud.PhotoMode = true;
                NetworkPlayer.DebugShowHands = false;
                motor.SetPitch(8f);
                yield return new WaitForSeconds(0.3f);
                var nFwd = Flat3(local.transform.forward);
                var nRight = Vector3.Cross(Vector3.up, nFwd);
                var nEye = local.transform.position + Vector3.up * 1.6f;
                var hub = local.transform.position + nFwd * 6f;
                var camp = new[] { ("skeleton", hub - nRight * 1.7f, false), ("skeleton", hub + nRight * 1.6f + nFwd * 0.5f, false), ("necromancer", hub + nFwd * 1.9f, false), ("ghoul", hub - nFwd * 0.9f + nRight * 0.2f, true) };
                var resters = new System.Collections.Generic.List<EnemyBrain>();
                foreach (var (kind, at, facesYou) in camp)
                {
                    var b = dd.ServerDebugSpawn(kind, at, false, true);
                    if (b == null) continue;
                    var face = facesYou ? local.transform.position - b.transform.position : hub - b.transform.position;
                    b.ServerDebugHold(face, 90f);
                    b.ServerRest(face);
                    resters.Add(b);
                }
                yield return new WaitForSeconds(1.6f);
                yield return Shot(dir, "n_rest_camp");
                var sitter = resters.FirstOrDefault(r => r != null && r.Resting.Value == RestPose.Sit);
                if (sitter != null)
                {
                    sitter.ServerDebugGlance(nEye, 8f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "n_rest_looks_up");
                }
                foreach (var r in resters) if (r != null && r.IsSpawned) r.NetworkObject.Despawn();

                var nWatch = dd.ServerDebugSpawn("skeleton", local.transform.position + nFwd * 3.4f, false, true);
                if (nWatch != null)
                {
                    nWatch.ServerDebugHold(nRight, 90f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "n_gaze_ahead");
                    nWatch.ServerDebugGlance(nEye, 8f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "n_gaze_turns");
                    nWatch.ServerDebugHold(-nFwd, 90f);
                    nWatch.ServerDebugPose(Art.RigAction.Alarm, 1.2f);
                    yield return new WaitForSeconds(0.35f);
                    yield return Shot(dir, "n_alarm");
                    yield return new WaitForSeconds(1.2f);
                    nWatch.ServerDebugPose(Art.RigAction.Point, 1.2f);
                    yield return new WaitForSeconds(0.45f);
                    yield return Shot(dir, "n_point");
                    yield return new WaitForSeconds(1f);
                    var nwh = nWatch.GetComponent<Health>();
                    nwh.ServerSetFraction(0.18f);
                    nWatch.ServerInvestigate(local.transform.position + nFwd * 3.4f + nRight * 7f, 6f);
                    yield return new WaitForSeconds(0.55f);
                    yield return Shot(dir, "n_limp_a");
                    yield return new WaitForSeconds(0.25f);
                    yield return Shot(dir, "n_limp_b");
                    nWatch.ServerDebugHold(local.transform.position - nWatch.transform.position, 90f);
                    yield return new WaitForSeconds(0.5f);
                    nwh.ServerDamage(1e6f, local.transform.position, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "n_death_back");
                }
                nLife.VeiledUntil = 0f;
                motor.SetPitch(0f);
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("m"))
            {
                foreach (var cs in FindObjectsByType<UI.CharacterSelect>(FindObjectsSortMode.None)) cs.Close();
                var emProg = local.GetComponent<PlayerProgress>();
                var spawnAt = World.Lobby.SpawnFor(local.OwnerClientId);
                motor.Teleport(spawnAt + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                yield return new WaitForSeconds(1f);
                foreach (var cls in new[] { Classes.ClassId.Knight, Classes.ClassId.Mage, Classes.ClassId.Rogue, Classes.ClassId.Cleric })
                {
                    emProg.ClassId.Value = cls;
                    yield return new WaitForSeconds(1.2f);
                    for (int em = 1; em <= 12; em++)
                    {
                        var emote = (Art.Emote)em;
                        local.Rig?.PlayEmote(emote, 6f);
                        yield return new WaitForSeconds(emote == Art.Emote.Bow || emote == Art.Emote.Shrug ? 0.8f : 1.5f);
                        yield return Shot(dir, "m_" + cls.ToString().ToLowerInvariant() + "_" + emote.ToString().ToLowerInvariant());
                    }
                    local.Rig?.PlayEmote(Art.Emote.None, 0f);
                    yield return new WaitForSeconds(0.6f);
                }
            }

            if (part.Contains("c"))
            {
                yield return new WaitForSeconds(1.5f);
                foreach (var cs in FindObjectsByType<UI.CharacterSelect>(FindObjectsSortMode.None)) cs.Close();
                var spawn = World.Lobby.SpawnFor(local.OwnerClientId);
                foreach (float ahead in new[] { 10f, 13f, 16f, 19f })
                    foreach (float pitch in new[] { 0f, 25f })
                    {
                        var at = spawn + Vector3.forward * ahead;
                        if (Physics.Raycast(at + Vector3.up * 20f, Vector3.down, out var hit, 40f)) at = hit.point + Vector3.up * 0.1f;
                        motor.Teleport(at, Quaternion.LookRotation(Vector3.right));
                        motor.SetPitch(pitch);
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, "c_ahead" + ahead.ToString("F0") + "_p" + pitch.ToString("F0"));
                    }
                motor.SetPitch(0f);
            }

            if (part.Contains("k"))
            {
                var seenK = new System.Collections.Generic.HashSet<Centrepieces.Kind>();
                for (int depth = 0; depth < DungeonDirector.FloorsPerRun && seenK.Count < 5; depth++)
                {
                    dd.ServerDebugStartFloor(depth);
                    yield return new WaitForSeconds(3.5f);
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (e != null && e.IsSpawned && !(e is BossBrain)) e.NetworkObject.Despawn();
                    foreach (var rmK in DungeonDirector.Layout.Rooms)
                    {
                        var kk = Centrepieces.Of(rmK);
                        if (kk == Centrepieces.Kind.None || !seenK.Add(kk)) continue;
                        string probe = "";
                        foreach (var off in new[] { Vector3.zero, Vector3.right * 1.5f, Vector3.forward * 1.5f, Vector3.left * 3f })
                            probe += Physics.Raycast(rmK.Center + off + Vector3.up * 5f, Vector3.down, out var ph, 10f) ? " " + ph.collider.name + "@" + ph.point.y.ToString("F1") : " none";
                        Debug.Log("[Gallery] centrepiece " + kk + " room " + rmK.Id + " at " + rmK.Center + ", probe" + probe + ", me " + local.transform.position);
                        var cornerK = rmK.Center + new Vector3(rmK.Size.x * 0.36f, 0f, -rmK.Size.y * 0.36f);
                        motor.Teleport(Art.Vfx.Floor(cornerK + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(rmK.Center - cornerK)));
                        motor.SetPitch(8f);
                        yield return new WaitForSeconds(0.9f);
                        Debug.Log("[Gallery] centrepiece shot from " + local.transform.position + " cam " + (Art.ViewCamera.Current != null ? Art.ViewCamera.Current.transform.position.ToString() : "?") + " looking " + (Art.ViewCamera.Current != null ? Art.ViewCamera.Current.transform.forward.ToString() : "?"));
                        yield return Shot(dir, "k" + depth + "_" + kk);

                        if (kk == Centrepieces.Kind.Hearth)
                        {
                            var hearth = FindObjectsByType<HearthBrazier>(FindObjectsSortMode.None).OrderBy(x => Vector3.Distance(x.transform.position, rmK.Center)).FirstOrDefault();
                            if (hearth != null)
                            {
                                hearth.ServerLight();
                                var nearK = rmK.Center + Flat3(cornerK - rmK.Center).normalized * 4.5f;
                                motor.Teleport(Art.Vfx.Floor(nearK + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(rmK.Center - nearK)));
                                motor.SetPitch(10f);
                                yield return new WaitForSeconds(1.2f);
                                yield return Shot(dir, "k" + depth + "_" + kk + "_lit_near");
                            }
                        }
                    }
                }
                motor.SetPitch(0f);
            }

            if (part.Contains("y"))
            {
                var seenY = new System.Collections.Generic.HashSet<RoomFeature>();
                for (int tryY = 0; tryY < 14 && seenY.Count < 2; tryY++)
                {
                    dd.ServerDebugStartFloor(1 + tryY % 6);
                    yield return new WaitForSeconds(3.5f);
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (e != null && e.IsSpawned && !(e is BossBrain)) e.NetworkObject.Despawn();
                    foreach (var pitRoom in DungeonDirector.Layout.Rooms.Where(r => DungeonLayout.PitFloor(r.Feature)).ToList())
                    {
                        if (!seenY.Add(pitRoom.Feature)) continue;
                        var flights = DungeonLayout.PitStairs(pitRoom);
                        var topY = flights[0].high + new Vector3(1.6f, 0.1f, 0f);
                        motor.Teleport(topY, Quaternion.LookRotation(Vector3.left));
                        motor.SetPitch(24f);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "y_" + pitRoom.Feature + "_stair_top");
                        var rimY = new Vector3(pitRoom.Hollow.center.x, 0.1f, pitRoom.Hollow.yMax + 1.2f);
                        motor.Teleport(rimY, Quaternion.LookRotation(Vector3.back));
                        motor.SetPitch(40f);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "y_" + pitRoom.Feature + "_across");
                        var floorY = new Vector3(pitRoom.Hollow.xMax - 1.5f, -DungeonLayout.PitDepth + 0.1f, pitRoom.Hollow.yMax - 1.5f);
                        motor.Teleport(floorY, Quaternion.LookRotation(Flat3(flights[1].low - floorY)));
                        motor.SetPitch(-12f);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "y_" + pitRoom.Feature + "_from_floor");
                    }
                }
                motor.SetPitch(0f);
            }

            if (part.Contains("u"))
            {
                dd.ServerDebugStartFloor(0);
                yield return new WaitForSeconds(4f);
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (e != null && e.IsSpawned && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);

                var uroom = DungeonDirector.Layout.Rooms.Where(rr => rr.Kind == RoomKind.Combat).OrderByDescending(rr => rr.Size.x * rr.Size.y).First();
                var ulong3 = uroom.Size.x >= uroom.Size.y ? Vector3.right : Vector3.forward;
                float ulen = Mathf.Max(uroom.Size.x, uroom.Size.y);
                var ustand = Art.Vfx.Floor(uroom.Center - ulong3 * ulen * 0.38f + Vector3.up * 2f) + Vector3.up * 0.1f;
                yield return new WaitForSeconds(1f);
                foreach (var ld in FindObjectsByType<LootDrop>(FindObjectsSortMode.None)) if (ld != null && ld.IsSpawned) ld.NetworkObject.Despawn();
                foreach (var gd in FindObjectsByType<GearDrop>(FindObjectsSortMode.None)) if (gd != null && gd.IsSpawned) gd.NetworkObject.Despawn();
                var ult = local.GetComponent<Ultimates>();
                var prog = local.GetComponent<PlayerProgress>();
                foreach (var (cls, nm, wait, pitch) in new[] { (Classes.ClassId.Ranger, "u_twin_wyrms", 0.75f, 0f), (Classes.ClassId.PlagueDoctor, "u_pandemic", 0.5f, 30f), (Classes.ClassId.Flagellant, "u_red_litany", 1.5f, 30f) })
                {
                    prog.ClassId.Value = cls;
                    yield return new WaitForSeconds(0.8f);
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (e != null && e.IsSpawned) e.ServerStun(10f);
                    motor.Teleport(ustand, Quaternion.LookRotation(ulong3));
                    yield return new WaitForSeconds(0.4f);
                    motor.SetPitch(0f);
                    ult.ServerDebugCast(local.transform.position + local.transform.forward * 10f);
                    motor.SetPitch(pitch);
                    yield return new WaitForSeconds(wait);
                    yield return Shot(dir, nm);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, nm + "_b");
                    yield return new WaitForSeconds(6f);
                }
                motor.SetPitch(0f);
            }

            if (part.Contains("t"))
            {
                UI.GameHud.PhotoMode = false;
                dd.ServerDebugTutorial();
                yield return new WaitForSeconds(4f);
                var tl = DungeonDirector.Layout;
                for (int li = 0; li < DungeonLayout.TutorialRooms && tl != null; li++)
                {
                    var tutRoom = tl.Rooms[li];
                    if (li > 0)
                    {
                        motor.Teleport(tutRoom.Center + Vector3.back * (tutRoom.Size.y / 2f - 3f) + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                        motor.SetPitch(4f);
                        yield return new WaitForSeconds(1.6f);
                    }
                    yield return Shot(dir, "tut_" + li + "_" + (DungeonDirector.Lesson)li);
                    if (li == DungeonLayout.TutorialRooms - 1) break;
                    dd.ServerDebugMeetLesson();
                    yield return new WaitForSeconds(0.5f);
                    if (li == 0 || li == 7) yield return Shot(dir, "tut_" + li + "_met");
                }
                UI.GameHud.PhotoMode = true;
            }
            if (part.Contains("a"))
            {
                dd.ServerDebugStartFloor(0);
                yield return new WaitForSeconds(4f);
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (e != null && e.IsSpawned && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
                var stage = new GameObject("GalStage");
                stage.transform.position = new Vector3(4000f, 0f, -200f);
                var floorGo = Art.MeshKit.Part(stage.transform, "GalStageStructure", Art.MeshKit.Box(new Vector3(30f, 1f, 3000f)), Art.Mat.Flagstone, new Vector3(0f, -0.5f, 1490f));
                floorGo.AddComponent<BoxCollider>();
                var wallGo = Art.MeshKit.Part(stage.transform, "GalStageStructureWall", Art.MeshKit.Box(new Vector3(1f, 6f, 3000f)), Art.Mat.StoneWall, new Vector3(-9f, 3f, 1490f));
                wallGo.AddComponent<BoxCollider>();
                var surf = stage.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
                surf.collectObjects = Unity.AI.Navigation.CollectObjects.Children;
                surf.BuildNavMesh();
                var prog = local.GetComponent<PlayerProgress>();
                var along = Vector3.forward;
                var side = Vector3.right;
                var camGo = new GameObject("GalAbilityCam");
                var acam = camGo.AddComponent<Camera>();
                if (local.Camera != null) acam.CopyFrom(local.Camera);
                acam.depth = 100f; acam.nearClipPlane = 0.05f; acam.fieldOfView = 62f;
                camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
                camGo.SetActive(false);
                int station = 0;
                Vector3 astand = stage.transform.position;
                Health dummy = null;
                var extras = new System.Collections.Generic.List<Health>();
                void Call(object o, string m, params object[] args) =>
                    o.GetType().GetMethod(m, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(o, args);
                Health SpawnFoe(Vector3 at)
                {
                    var sk = dd.ServerDebugSpawn("skeleton", at, false);
                    if (sk == null) return null;
                    var h = sk.GetComponent<Health>();
                    h.ServerSetMax(50000f, refill: true);
                    sk.transform.rotation = Quaternion.LookRotation(-along);
                    sk.ServerStun(60f);
                    return h;
                }
                IEnumerator Ready(Classes.ClassId cls, int foes = 1)
                {
                    if (dummy != null && dummy.IsSpawned) dummy.NetworkObject.Despawn();
                    foreach (var x in extras) if (x != null && x.IsSpawned) x.NetworkObject.Despawn();
                    extras.Clear();
                    station++;
                    astand = stage.transform.position + along * (20f + station * 40f);
                    var lamp = new GameObject("GalLamp").AddComponent<Light>();
                    lamp.type = LightType.Point; lamp.color = new Color(1f, 0.78f, 0.55f); lamp.intensity = 2.2f; lamp.range = 18f;
                    lamp.transform.position = astand + side * 3f + Vector3.up * 4.5f + along * 3f;
                    prog.ClassId.Value = cls;
                    local.GetComponent<Health>().ServerSetFraction(1f);
                    local.GetComponent<Health>().Shield.Value = 0f;
                    yield return new WaitForSeconds(0.5f);
                    motor.Teleport(astand + Vector3.up * 0.05f, Quaternion.LookRotation(along));
                    motor.SetPitch(6f);
                    dummy = SpawnFoe(astand + along * 6f);
                    if (foes >= 3) { extras.Add(SpawnFoe(astand + along * 5f + side * 3f)); extras.Add(SpawnFoe(astand + along * 5f - side * 3f)); }
                    yield return new WaitForSeconds(0.6f);
                    foreach (var h in extras.Append(dummy)) if (h != null) h.GetComponent<EnemyBrain>().ServerStun(60f);
                }
                IEnumerator Snap(string nm, float wait, bool outside = true)
                {
                    if (!outside)
                    {
                        NetworkPlayer.DebugShowSelf = false;
                        NetworkPlayer.DebugShowHands = true;
                    }
                    yield return new WaitForSeconds(wait);
                    if (outside)
                    {
                        camGo.SetActive(true);
                        camGo.transform.position = astand + side * 5.2f - along * 2.2f + Vector3.up * 2.5f;
                        camGo.transform.LookAt(astand + along * 3f + Vector3.up * 1.0f);
                        yield return Shot(dir, "a_" + nm);
                        camGo.SetActive(false);
                    }
                    else
                    {
                        yield return null;
                        var vm = local.ViewModelRoot;
                        bool bodyShown = local.Rig != null && local.Rig.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly);
                        string vmText = vm == null ? "none" : (vm.gameObject.activeInHierarchy ? "shown" : "hidden") + " [" + string.Join(",", vm.Cast<Transform>().Select(t => t.name)) + "]";
                        Debug.Log("[Gallery] eye " + nm + " class " + prog.ClassId.Value + " view model " + vmText + ", own body " + (bodyShown ? "VISIBLE" : "shadows only"));
                        yield return Shot(dir, "a_" + nm + "_eye");
                        NetworkPlayer.DebugShowHands = false;
                        NetworkPlayer.DebugShowSelf = true;
                    }
                }
                Vector3 Eye() => local.Camera != null ? local.Camera.transform.position : local.transform.position + Vector3.up * 1.6f;
                Vector3 AimAt() => dummy != null ? dummy.Center : astand + along * 6f + Vector3.up;
                Vector3 AimDir() => (AimAt() - Eye()).normalized;
                NetworkPlayer.DebugShowSelf = true;
                var ultA = local.GetComponent<Ultimates>();

                yield return Ready(Classes.ClassId.Knight);
                var kk = local.GetComponent<KnightKit>();
                kk.ServerDebugSwing(local.transform.position + Vector3.up, along);
                yield return Snap("knight_swing_1", 0.04f);
                yield return Snap("knight_swing_2", 0.06f);
                yield return Ready(Classes.ClassId.Knight);
                local.ViewModelSwing(KnightKit.SwingWindup, KnightKit.SwingStrike + KnightKit.SwingRecovery, 1f);
                kk.ServerDebugSwing(local.transform.position + Vector3.up, along);
                yield return Snap("knight_swing", 0.2f, false);
                yield return Ready(Classes.ClassId.Knight);
                kk.DebugHoldBlock = true;
                yield return Snap("knight_block_1", 0.5f);
                Call(kk, "BlockFxRpc");
                yield return Snap("knight_block_2", 0.04f);
                kk.DebugHoldBlock = false;
                yield return Ready(Classes.ClassId.Knight);
                kk.ServerBash(local.transform.position + Vector3.up, along);
                yield return Snap("knight_bash_1", 0.08f);
                yield return Snap("knight_bash_2", 0.12f);
                yield return Ready(Classes.ClassId.Knight);
                kk.ServerBash(local.transform.position + Vector3.up, along);
                yield return Snap("knight_bash", 0.1f, false);
                yield return Ready(Classes.ClassId.Knight, 3);
                kk.ServerWarCry();
                yield return Snap("knight_warcry_1", 0.15f);
                yield return Snap("knight_warcry_2", 0.8f);
                yield return Ready(Classes.ClassId.Knight);
                ultA.ServerDebugCast(astand + along * 3f);
                yield return Snap("ult_knight_1", 0.35f);
                yield return Snap("ult_knight_2", 1.6f);

                yield return Ready(Classes.ClassId.Cleric);
                var ck = local.GetComponent<ClericKit>();
                Call(ck, "SmiteRpc", Eye(), AimDir());
                yield return Snap("cleric_smite_1", 0.08f);
                yield return Snap("cleric_smite_2", 0.16f);
                yield return Ready(Classes.ClassId.Cleric);
                local.ViewModelCast(false);
                Call(ck, "SmiteRpc", Eye(), AimDir());
                yield return Snap("cleric_smite", 0.1f, false);
                yield return Ready(Classes.ClassId.Cleric);
                ck.ServerConsecrate(astand + along * 3f);
                yield return Snap("cleric_consecrate_1", 0.1f);
                yield return Snap("cleric_consecrate_2", 0.9f);
                yield return Ready(Classes.ClassId.Cleric);
                ck.ServerAegis();
                yield return Snap("cleric_aegis_1", 0.12f);
                yield return Snap("cleric_aegis_2", 0.45f);
                yield return Ready(Classes.ClassId.Cleric);
                ck.ServerAegis();
                yield return Snap("cleric_aegis", 0.2f, false);
                yield return Ready(Classes.ClassId.Cleric);
                if (dummy != null) ck.DebugBeamTarget = dummy.NetworkObjectId;
                yield return Snap("cleric_beam", 0.7f);
                ck.DebugBeamTarget = 0;
                yield return Ready(Classes.ClassId.Cleric);
                ultA.ServerDebugCast(AimAt());
                yield return Snap("ult_cleric_1", 0.35f);
                yield return Snap("ult_cleric_2", 0.5f);

                yield return Ready(Classes.ClassId.Flagellant);
                var fk = local.GetComponent<FlagellantKit>();
                fk.ServerSwing(local.transform.position + Vector3.up, along, 1f);
                yield return Snap("flag_swing", 0.08f);
                yield return Ready(Classes.ClassId.Flagellant);
                local.ViewModelSwing(FlagellantKit.SwingWindup, FlagellantKit.SwingStrike + FlagellantKit.SwingRecovery, 1f);
                fk.ServerSwing(local.transform.position + Vector3.up, along, 1f);
                yield return Snap("flag_swing", 0.24f, false);
                yield return Ready(Classes.ClassId.Flagellant);
                for (int i = 0; i < 2; i++) { fk.ServerSwing(local.transform.position + Vector3.up, along, i % 2 == 0 ? 1f : -1f); yield return new WaitForSeconds(0.7f); }
                fk.ServerSwing(local.transform.position + Vector3.up, along, 1f);
                yield return Snap("flag_crash_1", 0.1f);
                yield return Snap("flag_crash_2", 0.6f);
                yield return Ready(Classes.ClassId.Flagellant);
                fk.ServerScourge();
                yield return Snap("flag_scourge_1", 0.07f);
                yield return Snap("flag_scourge_2", 0.12f);
                yield return Ready(Classes.ClassId.Flagellant);
                fk.ServerScourge();
                yield return Snap("flag_scourge", 0.08f, false);
                yield return Ready(Classes.ClassId.Flagellant);
                if (dummy != null) fk.ServerChain(dummy);
                yield return Snap("flag_chain_1", 0.1f);
                yield return Snap("flag_chain_2", 0.25f);
                yield return Ready(Classes.ClassId.Flagellant);
                Art.ClassFx.FlagLeapTrail(local.transform, 0.65f);
                motor.AddImpulse(along * 6f + Vector3.up * 7f);
                yield return Snap("flag_leap_1", 0.3f);
                yield return new WaitForSeconds(0.5f);
                fk.ServerLeapCrash(local.transform.position);
                yield return Snap("flag_leap_2", 0.1f);
                yield return Snap("flag_leap_3", 0.8f);
                yield return Ready(Classes.ClassId.Flagellant);
                ultA.ServerDebugCast(AimAt());
                yield return Snap("ult_flag_1", 0.7f);
                yield return Snap("ult_flag", 0.4f, false);
                yield return Snap("ult_flag_2", 5.4f);

                yield return Ready(Classes.ClassId.Rogue);
                var rk = local.GetComponent<RogueKit>();
                rk.ServerStab(local.transform.position + Vector3.up, along);
                yield return Snap("rogue_stab", 0.05f);
                yield return Ready(Classes.ClassId.Rogue);
                Call(rk, "FanRpc", Eye(), AimDir());
                yield return Snap("rogue_fan_1", 0.08f);
                yield return Snap("rogue_fan_2", 0.12f);
                yield return Ready(Classes.ClassId.Rogue);
                local.Gesture(Art.RigAction.Fan, 0.35f);
                Call(rk, "FanRpc", Eye(), AimDir());
                yield return Snap("rogue_fan", 0.1f, false);
                yield return Ready(Classes.ClassId.Rogue);
                var stepFrom = local.transform.position;
                motor.Teleport(astand + along * 4.6f + side * 0.4f, Quaternion.LookRotation(along));
                Call(rk, "StepFxRpc", stepFrom, astand + along * 4.6f + side * 0.4f);
                yield return Snap("rogue_step_1", 0.1f);
                yield return Snap("rogue_step_2", 0.45f);
                yield return Ready(Classes.ClassId.Rogue);
                rk.ServerSmoke();
                yield return Snap("rogue_smoke_1", 0.12f);
                yield return Snap("rogue_smoke_2", 0.5f);
                yield return Ready(Classes.ClassId.Rogue);
                if (dummy != null) Call(rk, "OpenerFxRpc", dummy.Center);
                yield return Snap("rogue_opener", 0.08f);
                yield return Ready(Classes.ClassId.Rogue);
                if (dummy != null) motor.Teleport(dummy.transform.position + along * 1.3f, Quaternion.LookRotation(-along));
                yield return new WaitForSeconds(0.2f);
                ultA.ServerDebugCast(AimAt(), dummy);
                yield return Snap("ult_rogue_1", 0.1f);
                yield return Snap("ult_rogue_2", 0.2f);

                yield return Ready(Classes.ClassId.PlagueDoctor);
                var pk = local.GetComponent<PlagueDoctorKit>();
                pk.ServerVial(Eye(), (AimAt() + Vector3.up * 1.2f - Eye()).normalized);
                yield return Snap("pd_vial_1", 0.15f);
                yield return Snap("pd_vial_2", 0.45f);
                yield return Snap("pd_vial_3", 1.0f);
                yield return Ready(Classes.ClassId.PlagueDoctor);
                local.ViewModelCast(false);
                pk.ServerVial(Eye(), (AimAt() + Vector3.up * 1.2f - Eye()).normalized);
                yield return Snap("pd_vial", 0.15f, false);
                yield return Ready(Classes.ClassId.PlagueDoctor);

                if (dummy != null)
                    for (int fs = 0; fs < 4; fs++) { dummy.ServerBlight(6f, 1f, local.NetworkObjectId); yield return new WaitForSeconds(0.55f); }
                pk.ServerExpunge(local.transform.position, out _);
                yield return Snap("pd_expunge_1", 0.25f);
                yield return Snap("pd_expunge_2", 0.35f);
                yield return Snap("pd_expunge_3", 0.5f);

                yield return Ready(Classes.ClassId.PlagueDoctor);
                if (dummy != null)
                    for (int fs = 0; fs < 4; fs++) { dummy.ServerBlight(6f, 1f, local.NetworkObjectId); yield return new WaitForSeconds(0.55f); }
                yield return Snap("pd_festering_1", 0.1f);
                if (dummy != null) pk.ServerSplash(dummy.transform.position);
                yield return Snap("pd_festering_2", 0.05f);
                yield return Ready(Classes.ClassId.PlagueDoctor);
                pk.ServerMiasma(astand + along * 6f);
                yield return Snap("pd_miasma_1", 0.5f);
                yield return Snap("pd_miasma_2", 1.5f);
                yield return Ready(Classes.ClassId.PlagueDoctor);
                Call(pk, "MaskRpc");
                yield return Snap("pd_mask_1", 0.3f);
                yield return Snap("pd_mask_2", 0.5f);
                yield return Ready(Classes.ClassId.PlagueDoctor, 3);
                ultA.ServerDebugCast(AimAt());
                yield return Snap("ult_pd_1", 0.3f);
                yield return Snap("ult_pd_2", 0.9f);

                yield return Ready(Classes.ClassId.Mage);
                var mk = local.GetComponent<MageKit>();
                mk.ServerBolt(Eye(), AimDir(), false);
                yield return Snap("mage_firebolt_1", 0.12f);
                yield return Snap("mage_firebolt_2", 0.2f);
                yield return Ready(Classes.ClassId.Mage);
                local.ViewModelCast(false);
                mk.ServerBolt(Eye(), AimDir(), false);
                yield return Snap("mage_firebolt", 0.12f, false);
                yield return Ready(Classes.ClassId.Mage);
                mk.ServerBolt(Eye(), AimDir(), true);
                yield return Snap("mage_frostbolt_1", 0.12f);
                yield return Snap("mage_frostbolt_2", 0.2f);
                yield return Ready(Classes.ClassId.Mage);
                local.ViewModelCast(true);
                mk.ServerBolt(Eye(), AimDir(), true);
                yield return Snap("mage_frostbolt", 0.12f, false);
                yield return Ready(Classes.ClassId.Mage);
                if (dummy != null) dummy.ServerChill(6f);
                yield return new WaitForSeconds(0.2f);
                mk.ServerBolt(Eye(), AimDir(), false);
                yield return Snap("mage_shatter", 0.33f);
                yield return Ready(Classes.ClassId.Mage);
                mk.ServerWave(along);
                yield return Snap("mage_wave", 0.3f);
                yield return Ready(Classes.ClassId.Mage);
                mk.ServerMeteor(astand + along * 6f);
                yield return Snap("mage_meteor_1", 0.3f);
                yield return Snap("mage_meteor_2", 0.7f);
                yield return Snap("mage_meteor_3", 0.45f);
                yield return Ready(Classes.ClassId.Mage, 3);
                ultA.ServerDebugCast(astand + along * 6f);
                yield return Snap("ult_mage_1", 1.2f);
                yield return Snap("ult_mage_2", 1.9f);

                yield return Ready(Classes.ClassId.Ranger);
                var rgk = local.GetComponent<RangerKit>();
                rgk.ServerShoot(Eye(), AimDir(), 1f);
                yield return Snap("ranger_full_draw", 0.08f);
                yield return Ready(Classes.ClassId.Ranger);
                rgk.ServerShoot(Eye(), AimDir(), 1f, true);
                yield return Snap("ranger_deadeye", 0.1f);
                yield return Ready(Classes.ClassId.Ranger);
                rgk.ServerSnareBurst(astand + along * 6f);
                yield return Snap("ranger_snare", 0.2f);
                yield return Ready(Classes.ClassId.Ranger);
                Call(rgk, "DisengageFxRpc");
                motor.AddImpulse(-along * 7f + Vector3.up * 5f);
                yield return Snap("ranger_disengage", 0.2f);
                yield return Ready(Classes.ClassId.Ranger);
                if (dummy != null) Call(rgk, "MarkFxRpc", dummy.Center);
                yield return Snap("ranger_mark", 0.12f);
                yield return Ready(Classes.ClassId.Ranger);
                Call(rgk, "VolleyRpc", astand + along * 6f);
                yield return Snap("ranger_volley_1", 0.4f);
                yield return Snap("ranger_volley_2", 0.7f);
                yield return Ready(Classes.ClassId.Ranger);
                ultA.ServerDebugCast(astand + along * 10f);
                yield return Snap("ult_ranger", 1.1f);

                yield return Ready(Classes.ClassId.Knight, 3);
                Art.ClassFx.Convergence(Art.Vfx.Floor(astand + along * 6f), UI.CharacterSelect.Accent(Classes.ClassId.Knight), UI.CharacterSelect.Accent(Classes.ClassId.Mage), Ultimates.ConvergeRadius);
                yield return Snap("convergence_1", 0.15f);
                yield return Snap("convergence_2", 0.35f);
                yield return Ready(Classes.ClassId.Knight);
                if (dummy != null && dummy.TryGetComponent<EnemyBrain>(out var embB))
                {
                    embB.ServerMakeElite(EliteAffix.Emberbound);
                    for (int ei = 0; ei < 4; ei++) embB.ServerDropEmber(astand + along * (3f + ei * 1.4f) + side * (ei % 2 == 0 ? 0.6f : -0.6f));
                }
                yield return Snap("emberbound", 1.2f);

                NetworkPlayer.DebugShowSelf = false;
                Destroy(camGo);
                motor.SetPitch(0f);
                if (dummy != null && dummy.IsSpawned) dummy.NetworkObject.Despawn();
                foreach (var x in extras) if (x != null && x.IsSpawned) x.NetworkObject.Despawn();
            }
            var key = new GameObject("GalleryKey").AddComponent<Light>();
            key.type = LightType.Point; key.range = 16f; key.intensity = 3.2f; key.color = new Color(1f, 0.92f, 0.8f);
            UnityEngine.Object.DontDestroyOnLoad(key.gameObject);
            IEnumerator Pose(EnemyBrain e, string name, float dist, bool both)
            {
                foreach (var (yaw, tag) in both ? new[] { (0f, "front"), (45f, "quarter") } : new[] { (25f, "front") })
                {
                    if (e == null || !e.IsSpawned) yield break;
                    e.ServerStun(30f);
                    var dir3 = Quaternion.Euler(0f, yaw, 0f) * Flat3(e.transform.forward).normalized;
                    var at = e.transform.position + dir3 * dist + Vector3.up * 0.1f;
                    motor.Teleport(at, Quaternion.LookRotation(Flat3(e.transform.position - at)));
                    key.transform.position = at + Vector3.up * 3f;
                    motor.SetPitch(dist > 5f ? -6f : 0f);
                    yield return new WaitForSeconds(0.7f);
                    Debug.Log("[Gallery] pose " + name + "_" + tag + " wanted " + dist.ToString("F1") + " m, camera at " + (Art.ViewCamera.Current != null ? Vector3.Distance(Art.ViewCamera.Current.transform.position, e.transform.position).ToString("F1") : "?") + " m, me at " + Vector3.Distance(local.transform.position, at).ToString("F1") + " m off the mark");
                    yield return Shot(dir, name + "_" + tag);
                }
                motor.SetPitch(0f);
            }

            for (int depth = 0; depth < DungeonDirector.FloorsPerRun && part.Contains("g"); depth++)
            {
                dd.ServerDebugStartFloor(depth);
                yield return new WaitForSeconds(3.5f);
                var boss = BossBrain.Active;
                if (boss == null) { Debug.Log("[Gallery] no guardian on depth " + depth); continue; }
                var inside = DungeonDirector.Layout.BossRoom.Center + Vector3.up * 0.1f;
                motor.Teleport(inside, Quaternion.LookRotation(Flat3(boss.transform.position - inside)));
                yield return new WaitForSeconds(8f);
                string nm = "g" + depth + "_" + boss.DisplayName.Replace(" ", "").Replace("'", "");

                float tall = 2f;
                foreach (var rr in boss.GetComponentsInChildren<Renderer>())
                    if (rr.enabled && !(rr is ParticleSystemRenderer)) tall = Mathf.Max(tall, rr.bounds.max.y - boss.transform.position.y);
                float size = Mathf.Clamp(tall * 1.2f, 3.6f, 7.5f);
                yield return Pose(boss, nm, size, true);
                Debug.Log("[Gallery] " + nm);
                boss.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, boss.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(3f);
            }

            IEnumerator Close(Transform t, string name, float dist)
            {
                if (t == null) yield break;
                var c = t.position;
                var fwd = Flat3(t.forward).sqrMagnitude > 0.01f ? Flat3(t.forward).normalized : Vector3.forward;

                var at = c + Quaternion.Euler(0f, 30f, 0f) * fwd * dist + Vector3.up * 0.1f;
                for (int k = 0; k < 8; k++)
                {
                    var side = Quaternion.Euler(0f, 30f + k * 45f, 0f) * fwd;
                    var cand = c + side * dist;
                    if (Physics.Linecast(c + Vector3.up * 1.2f, cand + Vector3.up * 1.6f, out var block, ~0, QueryTriggerInteraction.Ignore) && !block.collider.transform.IsChildOf(t)) continue;
                    if (!Physics.Raycast(cand + Vector3.up * 1f, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    at = cand + Vector3.up * 0.1f;
                    break;
                }
                motor.Teleport(at, Quaternion.LookRotation(Flat3(c - at)));
                key.transform.position = at + Vector3.up * 2.5f;
                motor.SetPitch(30f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, name);
            }
            for (int depth = 0; depth < DungeonDirector.FloorsPerRun && (part.Contains("r") || part.Contains("p")); depth += 2)
            {
                dd.ServerDebugStartFloor(depth);
                yield return new WaitForSeconds(3.5f);
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (e != null && e.IsSpawned && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(3.5f);
                key.intensity = 1.2f;
                var lay = DungeonDirector.Layout;
                int shotRooms = 0;
                for (int r = 0; r < lay.Rooms.Count && shotRooms < 6 && part.Contains("r"); r++)
                {
                    var rm = lay.Rooms[r];
                    if (rm.Kind == RoomKind.Boss) continue;
                    var corner = rm.Center + new Vector3(rm.Size.x * 0.38f, 0f, -rm.Size.y * 0.38f);
                    var floorAt = Art.Vfx.Floor(corner + Vector3.up * 2f);
                    motor.Teleport(floorAt + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(rm.Center - corner)));
                    key.transform.position = rm.Center + Vector3.up * 4f;
                    motor.SetPitch(6f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "r" + depth + "_" + r + "_" + rm.Kind + "_" + rm.Feature);
                    shotRooms++;
                }

                var arena = lay.Rooms.FirstOrDefault(rr => rr.Kind == RoomKind.Boss);
                if (arena != null && part.Contains("r"))
                {
                    if (BossBrain.Active != null) BossBrain.Active.ServerStun(20f);
                    var corner = arena.Center + new Vector3(arena.Size.x * 0.42f, 0f, -arena.Size.y * 0.42f);
                    motor.Teleport(Art.Vfx.Floor(corner + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(arena.Center - corner)));
                    key.transform.position = arena.Center + Vector3.up * 5f;
                    motor.SetPitch(-4f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "r" + depth + "_arena");
                }
                key.intensity = 3.2f;
                if (!part.Contains("p")) continue;
                string a = "p" + depth + "_";
                var kinds = new System.Collections.Generic.HashSet<Breakable.Kind>();
                foreach (var b in FindObjectsByType<Breakable>(FindObjectsSortMode.None))
                    if (b != null && kinds.Add(b.Type.Value)) yield return Close(b.transform, a + "break_" + b.Type.Value, 1.9f);

                int themeShots = 0;
                foreach (var (tat, tin) in DungeonBuilder.ThemeSpots.ToArray())
                {
                    if (themeShots >= 3) break;
                    var from = tat + tin.normalized * 3.6f + Vector3.up * 0.1f;
                    motor.Teleport(Art.Vfx.Floor(from + Vector3.up * 1.5f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(tat - from)));
                    key.transform.position = from + Vector3.up * 2.5f;
                    motor.SetPitch(14f);
                    yield return new WaitForSeconds(0.7f);
                    yield return Shot(dir, a + "theme_" + themeShots);
                    themeShots++;
                }
                int wallShots = 0;
                foreach (var (wat, win) in DungeonBuilder.WallPieceSpots.ToArray())
                {
                    if (wallShots >= 3) break;
                    var from = wat + win.normalized * 3.4f;
                    motor.Teleport(Art.Vfx.Floor(from + Vector3.up * 1.5f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(wat - from)));
                    key.transform.position = from + Vector3.up * 2.5f;
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(0.7f);
                    yield return Shot(dir, a + "wall_" + wallShots);
                    wallShots++;
                }
                bool staged = DungeonBuilder.Inscriptions.Count == 0 && DungeonBuilder.WallPieceSpots.Count > 0;
                if (staged)
                {
                    var (wat0, win0) = DungeonBuilder.WallPieceSpots[0];
                    var texts = DungeonBuilder.InscriptionsFor(0, 3);
                    DungeonBuilder.Inscriptions.Add((wat0 - win0.normalized * 0.65f + Vector3.up * 1.5f, win0.normalized, texts[depth % texts.Length]));
                }
                if (DungeonBuilder.Inscriptions.Count > 0)
                {
                    var (iat, iin, _) = DungeonBuilder.Inscriptions[0];
                    var from = iat + iin.normalized * 1.7f;
                    motor.Teleport(Art.Vfx.Floor(from + Vector3.up * 1.5f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(iat - from)));
                    key.transform.position = from + Vector3.up * 2.2f;
                    motor.SetPitch(0f);
                    UI.GameHud.PhotoMode = false;
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, a + "inscription");
                    UI.GameHud.PhotoMode = true;
                }
                if (staged) DungeonBuilder.Inscriptions.Clear();
                motor.SetPitch(0f);

                var seenKinds = new System.Collections.Generic.HashSet<int>();
                foreach (var (fat, fk) in DungeonBuilder.Furnished.ToArray())
                {
                    if (!seenKinds.Add(fk)) continue;
                    var rmF = DungeonDirector.Layout.Rooms.OrderBy(rr => (rr.Center - fat).sqrMagnitude).First();
                    var toward = Flat3(rmF.Center - fat).normalized;
                    var camAt = Art.Vfx.Floor(fat + toward * 2.8f + Vector3.up * 1.5f) + Vector3.up * 0.1f;
                    motor.Teleport(camAt, Quaternion.LookRotation(Flat3(fat - camAt)));
                    key.transform.position = camAt + Vector3.up * 2.2f;
                    motor.SetPitch(18f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, a + "furn" + fk);
                }
                Component Any<T>() where T : Component => FindObjectsByType<T>(FindObjectsSortMode.None).FirstOrDefault();
                foreach (var (c, nm, d) in new (Component, string, float)[] {
                    (Any<Chest>(), "chest", 2.6f), (Any<Sarcophagus>(), "sarcophagus", 3.2f), (Any<SideShrine>(), "sideshrine", 3f),
                    (Any<PrisonerCage>(), "cage", 3.2f), (Any<VigilCandle>(), "vigil", 2.2f), (Any<Chandelier>(), "chandelier", 4f),
                    (Any<LorePage>(), "lectern", 2.4f), (Any<FateWheel>(), "wheel", 3.5f), (Any<BloodAltar>(), "altar", 3f),
                    (Any<Fountain>(), "fountain", 4f), (Any<Portcullis>(), "portcullis", 4f), (Any<SpikeTrap>(), "spikes", 2.6f),
                    (Any<Lever>(), "lever", 2.2f), (Any<CrackedWall>(), "crackedwall", 3f), (Any<Reliquary>(), "reliquary", 2.4f), (Any<PuzzleRoom>(), "puzzle", 3.2f) })
                    if (c != null) yield return Close(c.transform, a + nm, d);
            }

            dd.ServerDebugStartFloor(4);
            yield return new WaitForSeconds(3.5f);

            var room = DungeonDirector.Layout.Rooms.Where(rr => rr.Kind == RoomKind.Combat).OrderByDescending(rr => (rr.Feature == RoomFeature.None ? 1000f : 0f) + rr.Size.x * rr.Size.y).First();
            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (e != null && e.IsSpawned && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
            yield return new WaitForSeconds(2f);
            for (int act = 0; act < 5 && part.Contains("l"); act++)
            {
                var opener = dd.ServerDebugSpawnBoss(act * 2, room.Center, room.Size);
                yield return new WaitForSeconds(3.2f);
                if (opener != null)
                {
                    foreach (var other in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (other != opener) other.ServerStun(30f);
                    if (opener is LanternFisherBrain fisher)
                    {
                        fisher.ServerDebugSurface();
                        fisher.ServerStun(12f);
                        yield return new WaitForSeconds(1.2f);
                    }
                    yield return Pose(opener, "l" + act + "_" + opener.DisplayName.Replace(" ", "").Replace("'", ""), 6.5f, true);
                }
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (e != null && e.IsSpawned && e != BossBrain.Active) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(2.5f);
            }
            foreach (var kind in new[] { "skeleton", "archer", "ghoul", "brute", "necromancer", "wraith", "shieldbearer", "gargoyle", "plaguebearer", "hexer", "mourner", "entling", "mimic", "hoarder", "acolyte", "eye", "piper", "magus", "lamprey", "hag", "ringer" })
            {
                if (!part.Contains("e")) break;

                int gk = System.Array.IndexOf(cl, "-galkinds");
                if (gk >= 0 && gk + 1 < cl.Length && System.Array.IndexOf(cl[gk + 1].Split(','), kind) < 0) continue;

                foreach (var other in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (other != null && other.IsSpawned && !(other is BossBrain)) other.NetworkObject.Despawn();
                var e = dd.ServerDebugSpawn(kind, room.Center, false, true);
                yield return new WaitForSeconds(1.2f);
                if (e != null)
                {
                    float d = Mathf.Max(2.3f, e.transform.lossyScale.y * 1.9f);
                    yield return Pose(e, "e_" + kind, d, false);
                    if (e != null && e.IsSpawned) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
                }
                else Debug.Log("[Gallery] could not spawn " + kind);
                yield return new WaitForSeconds(2.2f);

                foreach (var ld in FindObjectsByType<Loot.LootDrop>(FindObjectsSortMode.None)) if (ld != null && ld.IsSpawned) ld.NetworkObject.Despawn();
                foreach (var gd in FindObjectsByType<Loot.GearDrop>(FindObjectsSortMode.None)) if (gd != null && gd.IsSpawned) gd.NetworkObject.Despawn();
            }

            if (part.Contains("d"))
            {
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.NetworkObject.Despawn();
                var dl = DungeonDirector.Layout;
                var link = dl.Links.FirstOrDefault(l => dl.Rooms[l.A].Kind != RoomKind.Start && dl.Rooms[l.B].Kind != RoomKind.Start);
                var la = dl.Rooms[link.A];
                var axis = new Vector3(DungeonLayout.Dir[link.Dir].x, 0f, DungeonLayout.Dir[link.Dir].y);
                var dfAt = la.Center + axis * ((axis.x != 0f ? la.Size.x : la.Size.y) / 2f + 5f);
                int df = dd.ServerDebugDeadfall(dfAt, axis);
                var dfEye = dfAt - axis * 5.5f + Vector3.Cross(axis, Vector3.up) * 1.2f;
                motor.Teleport(Art.Vfx.Floor(dfEye + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(dfAt - dfEye)));
                motor.SetPitch(-12f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "d_deadfall_hanging");
                motor.Teleport(Art.Vfx.Floor(dfAt - axis * 1.6f + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(axis));
                motor.SetPitch(-40f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "d_deadfall_below");
                motor.Teleport(Art.Vfx.Floor(dfEye + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(dfAt - dfEye)));
                motor.SetPitch(-6f);
                yield return new WaitForSeconds(0.6f);
                dd.ServerTripDeadfall(df, local.GetComponent<PlayerLife>());
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "d_deadfall_warning");
                yield return new WaitForSeconds(DungeonDirector.DeadfallDelay - 0.3f + 0.05f);
                yield return Shot(dir, "d_deadfall_crash");
                yield return new WaitForSeconds(2.5f);
                yield return Shot(dir, "d_deadfall_rubble");
            }

            if (part.Contains("x"))
            {
                foreach (var (cd, kinds) in new[] { (5, new[] { Centrepieces.Kind.Forge, Centrepieces.Kind.Brimstone, Centrepieces.Kind.Spires, Centrepieces.Kind.Gibbet }), (2, new[] { Centrepieces.Kind.Wreck, Centrepieces.Kind.KelpBed, Centrepieces.Kind.Shrine, Centrepieces.Kind.Clam }) })
                {
                    dd.ServerDebugStartFloor(cd);
                    yield return new WaitForSeconds(4f);
                    foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.NetworkObject.Despawn();
                    var xl = DungeonDirector.Layout;
                    var stage = xl.Rooms.Where(r => r.Kind == RoomKind.Combat && !r.Under && r.Feature == RoomFeature.None).OrderByDescending(r => r.Size.x * r.Size.y).FirstOrDefault() ?? xl.StartRoom;
                    foreach (var kind in kinds)
                    {
                        var holder = new GameObject("GalleryCentrepiece").transform;
                        var batch = new Art.MeshKit.Batcher();
                        Centrepieces.Build(stage, kind, batch, holder, new System.Random(7));
                        batch.Build(holder, "Piece", collide: false);
                        var eye = stage.Center + new Vector3(6f, 0f, -6f);
                        motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(stage.Center - eye)));
                        motor.SetPitch(14f);
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, "x" + cd + "_" + kind);
                        Destroy(holder.gameObject);
                        yield return null;
                    }
                }
            }

            if (part.Contains("z"))
            {
                foreach (int zd in new[] { 1, 3, 4, 5, 6, 8 })
                {
                    dd.ServerDebugStartFloor(zd);
                    yield return new WaitForSeconds(4f);
                    BossBrain zb = null;
                    foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    {
                        if (foe == null || !foe.IsSpawned) continue;
                        if (foe is BossBrain fb) zb = fb;
                        else foe.NetworkObject.Despawn();
                    }
                    var zr = DungeonDirector.Layout.BossRoom;
                    var kind = DungeonDirector.FloorShift;
                    var mid = zr.Center + new Vector3(zr.Size.x * 0.08f, 0f, zr.Size.y * 0.08f);
                    if (UnityEngine.AI.NavMesh.SamplePosition(mid, out var zm, 4f, UnityEngine.AI.NavMesh.AllAreas)) mid = zm.position;
                    var eye = zr.Center + new Vector3(-zr.Size.x * 0.3f, 0f, -zr.Size.y * 0.3f);
                    if (UnityEngine.AI.NavMesh.SamplePosition(eye, out var zh, 3f, UnityEngine.AI.NavMesh.AllAreas)) eye = zh.position;
                    var look = Quaternion.LookRotation(Flat3(zr.Center - eye));
                    motor.Teleport(mid + Vector3.up * 0.1f, look);
                    yield return new WaitForSeconds(1.6f);
                    if (zb != null) zb.ServerDebugPose(Art.RigAction.None, 600f);
                    motor.Teleport(eye + Vector3.up * 0.1f, look);
                    motor.SetPitch(14f);
                    yield return new WaitForSeconds(1.2f);
                    string tag = "z" + zd + "_" + kind;
                    yield return Shot(dir, tag + "_0arena");
                    float warn = Difficulty.Tell(zd) * (kind == ArenaShift.Graves ? DungeonDirector.GraveWarn : kind == ArenaShift.Surge ? DungeonDirector.SurgeWarn
                        : kind == ArenaShift.Collapse ? DungeonDirector.MasonryWarn : kind == ArenaShift.Fissures ? DungeonDirector.FissureWarn
                        : kind == ArenaShift.Searchlights ? DungeonDirector.LightWarn : DungeonDirector.VoidWarn);
                    motor.Teleport(mid + Vector3.up * 0.1f, look);
                    yield return new WaitForSeconds(1.2f);
                    dd.CastArenaShift(kind, 2);
                    motor.Teleport(eye + Vector3.up * 0.1f, look);
                    motor.SetPitch(14f);
                    yield return new WaitForSeconds(warn * 0.6f);
                    yield return Shot(dir, tag + "_1warn");
                    yield return new WaitForSeconds(warn * 0.4f + (kind == ArenaShift.Surge ? 0.9f : 0.35f));
                    yield return Shot(dir, tag + "_2live");
                    yield return new WaitForSeconds(kind == ArenaShift.Searchlights ? 2.5f : 1.6f);
                    yield return Shot(dir, tag + "_3after");
                    if (kind == ArenaShift.Voidfall)
                    {
                        dd.CastArenaShift(kind, 2);
                        yield return new WaitForSeconds(warn + 1.6f);
                        yield return Shot(dir, tag + "_4more");
                        dd.ServerDebugEndShifts();
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, tag + "_5knit");
                    }
                    dd.ServerDebugEndShifts();
                    motor.SetPitch(0f);
                }
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("v"))
            {
                foreach (int vd in new[] { 5, 2, 0, 4, 6, 8 })
                {
                    dd.ServerDebugStartFloor(vd);
                    yield return new WaitForSeconds(4f);
                    foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    {
                        if (foe == null || !foe.IsSpawned) continue;
                        if (foe is BossBrain held) held.ServerDebugPose(Art.RigAction.None, 600f);
                        else foe.NetworkObject.Despawn();
                    }
                    var vl = DungeonDirector.Layout;
                    string tag = "v" + vd + "_";
                    int shot = 0;
                    foreach (var vr in vl.Rooms.Where(r => !r.Under && r.Kind != RoomKind.Boss).OrderBy(r => r.Kind == RoomKind.Start ? 0 : 1).Take(6))
                    {
                        var corner = vr.Center + new Vector3(vr.Size.x * 0.33f, 0f, vr.Size.y * 0.33f);
                        corner.y = Art.Vfx.Floor(corner + Vector3.up * 3f).y;
                        motor.Teleport(corner + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(vr.Center - corner)));
                        motor.SetPitch(8f);
                        yield return new WaitForSeconds(1.1f);
                        yield return Shot(dir, tag + "room" + shot++ + "_" + vr.Feature);
                    }
                    var lavaRoom = vl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Lavafield);
                    if (lavaRoom != null)
                    {
                        Vector3? pool = null;
                        for (float gx = -0.4f; gx <= 0.4f && pool == null; gx += 0.05f)
                            for (float gz = -0.4f; gz <= 0.4f && pool == null; gz += 0.05f)
                            {
                                var q = lavaRoom.Center + new Vector3(lavaRoom.Size.x * gx, -0.5f, lavaRoom.Size.y * gz);
                                if (DungeonDirector.InMoltenLava(q)) pool = q;
                            }
                        if (pool.HasValue)
                        {
                            bool crusted = dd.ServerCrustLava(pool.Value, DungeonDirector.FlaskIceRadius);
                            yield return new WaitForSeconds(0.4f);
                            Debug.Log("[Gallery] lava crust " + crusted + " safe on it " + !DungeonDirector.InMoltenLava(pool.Value));
                            var eye = pool.Value + new Vector3(4.5f, 0f, 0f);
                            eye.y = Art.Vfx.Floor(eye + Vector3.up * 3f).y;
                            motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(pool.Value - eye)));
                            motor.SetPitch(30f);
                            yield return new WaitForSeconds(1.2f);
                            yield return Shot(dir, tag + "lava_crust");
                        }
                    }
                    var vlink = vl.Links.FirstOrDefault(l => !vl.Rooms[l.A].Under && !vl.Rooms[l.B].Under);
                    var ra = vl.Rooms[vlink.A];
                    var vaxis = new Vector3(DungeonLayout.Dir[vlink.Dir].x, 0f, DungeonLayout.Dir[vlink.Dir].y);
                    float edge = (vaxis.x != 0f ? ra.Size.x : ra.Size.y) / 2f;
                    var inRoom = ra.Center + vaxis * (edge - 5f);
                    motor.Teleport(inRoom + Vector3.up * 0.1f, Quaternion.LookRotation(vaxis));
                    motor.SetPitch(6f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, tag + "doorway");
                    var inCorridor = ra.Center + vaxis * (edge + DungeonBuilder.WallThickness + 1.5f);
                    motor.Teleport(inCorridor + Vector3.up * 0.1f, Quaternion.LookRotation(vaxis));
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, tag + "corridor");
                    var vb = vl.BossRoom;
                    if (vb != null)
                    {
                        var bc = vb.Center + new Vector3(vb.Size.x * 0.4f, 0f, -vb.Size.y * 0.4f);
                        motor.Teleport(bc + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(vb.Center - bc)));
                        motor.SetPitch(10f);
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, tag + "boss");
                        for (int look = 0; look < 4; look++)
                        {
                            var bdir = Quaternion.Euler(0f, look * 90f, 0f) * Vector3.forward;
                            motor.Teleport(vb.Center - bdir * 2f + Vector3.up * 0.1f, Quaternion.LookRotation(bdir));
                            motor.SetPitch(12f);
                            yield return new WaitForSeconds(0.7f);
                            yield return Shot(dir, tag + "boss_look" + look);
                        }
                    }
                }
            }

            if (part.Contains("k"))
            {
                DungeonLayout.ForceFeatures = new[] { RoomFeature.Sinkhole };
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                DungeonLayout.ForceFeatures = null;
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.NetworkObject.Despawn();
                var kl = DungeonDirector.Layout;
                var sink = kl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Sinkhole);
                var crumbleFloor = FindObjectsByType<CrumbleFloor>(FindObjectsSortMode.None).FirstOrDefault();
                Debug.Log("[Gallery] sinkhole room " + (sink != null ? sink.Id : -1) + " crumble " + (crumbleFloor != null ? crumbleFloor.Count : 0));
                if (sink != null)
                {
                    var sc = sink.Center;
                    var corner = sc + new Vector3(sink.Size.x * 0.45f, 0f, sink.Size.y * 0.45f);
                    motor.Teleport(corner + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(sc - corner)));
                    motor.SetPitch(22f);
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "k_sinkhole_whole");
                    if (crumbleFloor != null)
                    {
                        for (int i = 0; i < crumbleFloor.Count; i += 3) crumbleFloor.ServerDebugDrop(i);
                        yield return new WaitForSeconds(0.25f);
                        yield return Shot(dir, "k_sinkhole_falling");
                        yield return new WaitForSeconds(1.5f);
                        yield return Shot(dir, "k_sinkhole_holes");
                        var rim = sc + new Vector3(sink.Pit.width * 0.5f + 1f, 0f, 0f);
                        motor.Teleport(rim + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.left));
                        motor.SetPitch(55f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "k_sinkhole_down");
                    }

                    var standAt = sc + new Vector3(-sink.Size.x * 0.4f, 0f, -sink.Size.y * 0.4f);
                    motor.Teleport(standAt + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                    motor.SetPitch(4f);
                    var bruteAt = standAt + new Vector3(sink.Size.x * 0.48f, 0f, 0f);
                    var hurlBrute = dd.ServerDebugSpawn("brute", bruteAt, false, true) as BruteBrain;
                    yield return new WaitForSeconds(0.6f);
                    if (hurlBrute != null)
                    {
                        var galKeg = dd.ServerDebugBreakable(Breakable.Kind.PowderBarrel, hurlBrute.transform.position - hurlBrute.transform.right * 1.6f);
                        yield return new WaitForSeconds(0.4f);
                        motor.Teleport(standAt + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(hurlBrute.transform.position - standAt)));
                        local.GetComponent<Health>().ServerSetFraction(1f);
                        bool hurled = galKeg != null && hurlBrute.ServerDebugHurl(local.GetComponent<Health>());
                        Debug.Log("[Gallery] brute hurl " + hurled + " " + hurlBrute.HurlWhy);
                        yield return new WaitForSeconds(0.45f);
                        yield return Shot(dir, "k_brute_windup");
                        yield return new WaitForSeconds(0.65f);
                        yield return Shot(dir, "k_keg_in_flight");
                        yield return new WaitForSeconds(0.7f);
                        yield return Shot(dir, "k_keg_landed");
                        yield return new WaitForSeconds(1f);
                        local.GetComponent<Health>().ServerSetFraction(1f);
                        if (hurlBrute != null && !hurlBrute.IsDead) hurlBrute.GetComponent<Health>().ServerDamage(1e6f, hurlBrute.transform.position);
                    }

                    var urnAt = standAt + Vector3.forward * 1.3f;
                    var galUrn = dd.ServerDebugBreakable(Breakable.Kind.Urn, urnAt);
                    yield return new WaitForSeconds(0.4f);
                    if (galUrn != null)
                    {
                        motor.Teleport(standAt + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                        motor.SetPitch(0f);
                        galUrn.GetComponent<ThrowHandle>().ServerDebugCarry(local.GetComponent<Progression.PlayerProgress>());
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "k_carrying_urn");
                        galUrn.GetComponent<ThrowHandle>().ServerDebugCarry(local.GetComponent<Progression.PlayerProgress>());
                    }
                    var galBarrel = dd.ServerDebugBreakable(Breakable.Kind.PowderBarrel, standAt + Vector3.forward * 1.5f);
                    yield return new WaitForSeconds(0.4f);
                    if (galBarrel != null)
                    {
                        if (galUrn != null && galUrn.IsSpawned) galUrn.NetworkObject.Despawn();
                        galBarrel.GetComponent<ThrowHandle>().ServerDebugCarry(local.GetComponent<Progression.PlayerProgress>());
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "k_carrying_barrel");
                    }
                }
            }

            if (part.Contains("m"))
            {
                dd.ServerDebugStartFloor(5);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.ServerStun(60f);
                void MStand(Vector3 at, Vector3 look, float pitch)
                {
                    motor.Teleport(at + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(look - at)));
                    motor.SetPitch(pitch);
                }
                var ml = DungeonDirector.Layout;
                Debug.Log("[Gallery] molten floor " + DungeonTheme.ForDepth(5).Name + " lava rooms " + ml.Rooms.Count(r => r.Feature == RoomFeature.Lavafield) + " rubble " + ml.RubbleWalls.Count);
                int lavaShot = 0;
                foreach (var lr in ml.Rooms.Where(r => r.Feature == RoomFeature.Lavafield).Take(2))
                {
                    var lc = lr.Center;
                    MStand(lc + new Vector3(lr.Size.x * 0.44f, 0f, lr.Size.y * 0.44f), lc, 24f);
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "m_lava" + lavaShot + "_corner");
                    if (lavaShot == 0) yield return SamplePerf("m_lava_corner");
                    int door = System.Array.IndexOf(lr.Doors, true);
                    if (door >= 0)
                    {
                        var d = DungeonLayout.Dir[door];
                        var outward = new Vector3(d.x, 0f, d.y);
                        float half = (d.x != 0 ? lr.Size.x : lr.Size.y) / 2f;
                        MStand(lc + outward * (half - 1.2f), lc, 10f);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "m_lava" + lavaShot + "_bridge");
                    }
                    lavaShot++;
                }

                var stage = ml.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Lavafield) ?? ml.StartRoom;
                int stageDoor = System.Array.IndexOf(stage.Doors, true);
                var toward = stageDoor >= 0 ? new Vector3(DungeonLayout.Dir[stageDoor].x, 0f, DungeonLayout.Dir[stageDoor].y) : Vector3.back;
                var front = stage.Center + toward * 6.5f;
                var across = new Vector3(-toward.z, 0f, toward.x);
                var devilKinds = new[] { "imp", "fiend", "sunderer", "tormentor" };
                var lineup = new System.Collections.Generic.List<EnemyBrain>();
                for (int i = 0; i < devilKinds.Length; i++)
                {
                    var foe = dd.ServerDebugSpawn(devilKinds[i], stage.Center + across * ((i - 1.5f) * 2f) + Vector3.up * 0.1f, false);
                    if (foe == null) continue;
                    foe.ServerDebugPose(Art.RigAction.Windup, 60f);
                    if (foe.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var held)) held.enabled = false;
                    foe.enabled = false;
                    lineup.Add(foe);
                }
                yield return new WaitForSeconds(1.5f);
                foreach (var foe in lineup) if (foe != null) foe.transform.rotation = Quaternion.LookRotation(toward);
                MStand(front, stage.Center, 6f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "m_devils_lineup");
                for (int i = 0; i < lineup.Count; i++)
                {
                    var foe = lineup[i];
                    if (foe == null) continue;
                    var eye = foe.transform.position + toward * 2.8f;
                    MStand(eye, foe.transform.position + Vector3.up * 0.9f, 6f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "m_devil_" + devilKinds[i]);
                }
                foreach (var foe in lineup) if (foe != null) foe.GetComponent<Health>().ServerDamage(1e6f, foe.transform.position);

                var hall = ml.StartRoom;
                var hallAt = hall.Center + new Vector3(0f, 0f, -hall.Size.y * 0.3f);
                MStand(hallAt, hallAt + Vector3.forward, 4f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "m_start_room");
                Breakable rubble = null;
                if (ml.RubbleWalls.Count > 0)
                {
                    var wall = ml.RubbleWalls[0];
                    rubble = dd.ServerSpawnRubble(wall.At, wall.Along);
                    MStand(wall.At - wall.Along * 5f, wall.At + Vector3.up * 1.2f, 6f);
                }
                yield return new WaitForSeconds(1f);
                yield return Shot(dir, "m_rubble");
                if (rubble != null)
                {
                    rubble.Health.ServerDamage(rubble.Health.Max.Value * 0.6f, rubble.transform.position);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "m_rubble_cracked");
                    rubble.Health.ServerDamage(1e6f, rubble.transform.position);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "m_rubble_falls");
                }
                MStand(hallAt, hallAt + Vector3.forward, 4f);
                UI.GameHud.PhotoMode = false;

                var deb = local.GetComponent<PlayerDebuffs>();
                deb.ServerCleanse();
                deb.ServerResetGrace();
                deb.ServerSunder(); deb.ServerSunder(); deb.ServerSunder();
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "m_sundered");
                deb.ServerCleanse();
                deb.ServerResetGrace();
                deb.ServerConfuse(PlayerDebuffs.ConfuseSeconds);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "m_confused");
                deb.ServerCleanse();
                var lavaRoom = ml.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Lavafield);
                if (lavaRoom != null)
                {
                    var into = new Vector3(lavaRoom.Low.xMin + 1.2f, lavaRoom.Center.y - DungeonLayout.LavaFloor, lavaRoom.Low.yMin + 1.2f);
                    MStand(into, lavaRoom.Center, 6f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "m_in_lava");
                    local.GetComponent<Health>().ServerHeal(1e6f);
                }
                UI.GameHud.PhotoMode = true;
                dd.ServerDebugStartFloor(2);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.ServerStun(60f);
                int wetShot = 0;
                foreach (var wr in DungeonDirector.Layout.Rooms.Where(r => r.Kind == RoomKind.Combat && !r.Under).Take(3))
                {
                    MStand(wr.Center + new Vector3(wr.Size.x * 0.42f, 0f, wr.Size.y * 0.42f), wr.Center + Vector3.up * 1.5f, 8f);
                    yield return new WaitForSeconds(1.1f);
                    yield return Shot(dir, "m_flooded" + wetShot++);
                }
            }

            if (part.Contains("v"))
            {
                DungeonLayout.ForceFeatures = new[] { RoomFeature.Descent };
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                DungeonLayout.ForceFeatures = null;
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.ServerStun(60f);
                var pit = DungeonDirector.Layout.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Descent);
                if (pit != null)
                {
                    void PitStand(Vector3 at, Vector3 look, float pitch)
                    {
                        motor.Teleport(at + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(look - at)));
                        motor.SetPitch(pitch);
                    }
                    var pc = pit.Center;
                    var (bottom, by) = pit.Tiers[pit.Tiers.Count - 1];
                    var bc = new Vector3(bottom.center.x, by, bottom.center.y);
                    PitStand(pc + new Vector3(pit.Size.x * 0.45f, 0f, pit.Size.y * 0.45f), pc, 32f);
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "v_pit_rim");
                    yield return SamplePerf("v_pit_rim");
                    for (int fi = 0; fi < pit.Flights.Count; fi++)
                    {
                        var (flo, fhi, _) = pit.Flights[fi];
                        var run = Flat3(fhi - flo).normalized;
                        PitStand(fhi + run * (DungeonLayout.DescentLanding + 3f), flo, 22f);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "v_pit_flight" + fi);
                    }
                    var (ring, ry) = pit.Tiers[1];
                    PitStand(new Vector3(ring.xMin + 2.2f, ry, ring.center.y), new Vector3(ring.xMin + 2.2f, ry, ring.yMax), 4f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "v_pit_ring");
                    PitStand(bc + new Vector3(bottom.width * 0.3f, 0f, -bottom.height * 0.3f), pc + Vector3.up * 4f, -38f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "v_pit_bottom_up");
                    var chestAt = pit.FeatureSpots[0];
                    PitStand(bc + (bc - chestAt).normalized * 2.5f, chestAt, 18f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "v_pit_chests");

                    var oozeAt = bc + new Vector3(0f, 0.1f, 0f);
                    var ooze = dd.ServerDebugSpawn("slime", oozeAt, true) as SlimeBrain;
                    if (ooze != null)
                    {
                        ooze.ServerStun(30f);
                        var eye = oozeAt + Flat3(chestAt - oozeAt).normalized * 3.2f;
                        PitStand(eye, ooze.transform.position + Vector3.up * 0.5f, 12f);
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, "v_slime_close");
                        ooze.GetComponent<Health>().ServerDamage(1e6f, ooze.transform.position);
                        yield return new WaitForSeconds(0.25f);
                        yield return Shot(dir, "v_slime_burst");
                        foreach (var kid in EnemyBrain.All.OfType<SlimeBrain>().ToArray()) if (kid != null && !kid.IsDead) kid.ServerStun(30f);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "v_slime_split");
                    }
                }

                DungeonLayout.ForceFeatures = new[] { RoomFeature.Descent, RoomFeature.Mezzanine, RoomFeature.Terrace };
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                DungeonLayout.ForceFeatures = null;
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.ServerStun(60f);
                int shotAnnex = 0;
                foreach (var ax in DungeonDirector.Layout.Rooms.Where(r => r.AnnexHost != null).Take(4))
                {
                    var axHost = ax.AnnexHost;
                    var toAnnex = Flat3(ax.Center - axHost.Center).normalized;
                    var door = new Vector3(ax.Passage.center.x, ax.Center.y, ax.Passage.center.y);
                    var look = axHost.Center + toAnnex * ((Mathf.Abs(toAnnex.x) > 0.5f ? axHost.Size.x : axHost.Size.y) / 2f);
                    look.y = ax.Center.y + 1.5f;
                    var eye = axHost.Center + Vector3.up * (axHost.Feature == RoomFeature.Descent ? DungeonLayout.DescentBottom : 0f) - toAnnex * 3f + new Vector3(toAnnex.z, 0f, -toAnnex.x) * 4f;
                    motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(look - eye)));
                    motor.SetPitch(-Mathf.Atan2(look.y - eye.y - 1.6f, Flat3(look - eye).magnitude) * Mathf.Rad2Deg);
                    yield return new WaitForSeconds(1.1f);
                    yield return Shot(dir, "w_annex" + shotAnnex + "_" + axHost.Feature + "_from_host");
                    var inside = ax.Center + toAnnex * (ax.Size.x * 0.3f);
                    motor.Teleport(inside + Vector3.up * 0.1f, Quaternion.LookRotation(-toAnnex));
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "w_annex" + shotAnnex + "_" + axHost.Feature + "_inside");
                    shotAnnex++;
                }
                Debug.Log("[Gallery] annexes shot " + shotAnnex);

                DungeonLayout.ForceUnderlevel = true;
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                DungeonLayout.ForceUnderlevel = false;
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.ServerStun(60f);
                var ul = DungeonDirector.Layout;
                var host = ul.Stairwell;
                var hub = ul.Undervault;
                if (host != null && hub != null)
                {
                    void UStand(Vector3 at, Vector3 look, float pitch)
                    {
                        motor.Teleport(at + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(look - at)));
                        motor.SetPitch(pitch);
                    }
                    var hc = host.Center;
                    var path = new UnityEngine.AI.NavMeshPath();
                    bool topOk = UnityEngine.AI.NavMesh.SamplePosition(hc + new Vector3(host.Size.x * 0.4f, 0f, host.Size.y * 0.4f), out var topHit, 3f, UnityEngine.AI.NavMesh.AllAreas);
                    bool hubOk = UnityEngine.AI.NavMesh.SamplePosition(hub.FeatureSpots[0], out var hubHit, 3f, UnityEngine.AI.NavMesh.AllAreas);
                    bool pathOk = topOk && hubOk && UnityEngine.AI.NavMesh.CalculatePath(topHit.position, hubHit.position, UnityEngine.AI.NavMesh.AllAreas, path);
                    Debug.Log("[Gallery] undervault path " + path.status + " top " + topOk + " hub " + hubOk + " ok " + pathOk + " corners " + path.corners.Length + " wards " + WardStone.All.Count);
                    UStand(hc + new Vector3(host.Size.x * 0.38f, 0f, host.Size.y * 0.38f), hc, 18f);
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "u_stairwell_room");
                    yield return SamplePerf("u_stairwell_room");
                    var landing0 = DungeonLayout.StairLandingRect(host, 0);
                    var entry = new Vector3(landing0.center.x, hc.y, landing0.center.y);
                    UStand(entry + new Vector3(-1.5f, 0f, 7.5f), DungeonLayout.StairFlight(host, 0).low, 28f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "u_stair_top");
                    var landing1 = DungeonLayout.StairLandingRect(host, 1);
                    var mid = new Vector3(landing1.center.x, hc.y - DungeonLayout.StairDrop, landing1.center.y);
                    UStand(mid, DungeonLayout.StairFlight(host, 1).low, 22f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "u_stair_mid");
                    UStand(hub.Center + new Vector3(hub.Size.x * 0.4f, 0f, -hub.Size.y * 0.4f), hub.Center + Vector3.up * 2f, -12f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "u_hub");
                    var ward = ul.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Underward);
                    if (ward != null)
                    {
                        foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                            if (foe != null && foe.IsSpawned && !(foe is BossBrain) && ul.RoomAt(foe.transform.position, 2f) == ward) foe.NetworkObject.Despawn();
                        var stone = ward.FeatureSpots[0];
                        UStand(ward.Center + (ward.Center - stone).normalized * 2f, stone + Vector3.up, 4f);
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, "u_ward_cold");
                        foreach (var w in WardStone.All.ToArray()) if (w != null) w.ServerDebugKindle();
                        foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                            if (foe != null && foe.IsSpawned && !(foe is BossBrain) && ul.RoomAt(foe.transform.position, 2f) == ward) foe.NetworkObject.Despawn();
                        UStand(ward.Center + (ward.Center - stone).normalized * 2f, stone + Vector3.up, 4f);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "u_ward_lit");
                    }
                    UStand(hub.Center + new Vector3(-hub.Size.x * 0.1f, 0f, -hub.Size.y * 0.42f), hub.FeatureSpots[0], 10f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "u_hub_opened");
                    yield return SamplePerf("u_hub_opened");
                }
                else Debug.Log("[Gallery] undervault missing");
            }

            if (part.Contains("f"))
            {
                dd.ServerDebugStartFloor(0);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.NetworkObject.Despawn();
                var fxRoom = DungeonDirector.Layout.StartRoom;
                var fxStand = fxRoom.Center + new Vector3(fxRoom.Size.x * 0.32f, 0f, -fxRoom.Size.y * 0.3f);
                motor.Teleport(Art.Vfx.Floor(fxStand + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                motor.SetPitch(6f);
                yield return new WaitForSeconds(1f);
                const float fxSpeed = 12f;
                foreach (var kind in new[] { ProjectileKind.Firebolt, ProjectileKind.Frostbolt, ProjectileKind.Smite, ProjectileKind.ShadowBolt, ProjectileKind.Spit, ProjectileKind.Knife, ProjectileKind.Vial, ProjectileKind.Arrow })
                {
                    var eye = local.Camera.transform;
                    Arrows.SpawnVisual(eye.position + eye.forward * 3.5f - eye.right * 2.6f, eye.right, kind, fxSpeed, 20f);
                    yield return new WaitForSeconds(2.6f / fxSpeed);
                    yield return Shot(dir, "f_" + kind + "_flight");
                    yield return new WaitForSeconds(1.2f);
                    var from = eye.position + eye.forward * 1.2f + eye.right * 0.5f;
                    var to = Art.Vfx.Floor(eye.position + Flat3(eye.forward) * 3.6f);
                    Arrows.SpawnVisual(from, (to - from).normalized, kind, fxSpeed, 20f);
                    yield return new WaitForSeconds(Vector3.Distance(from, to) / fxSpeed + 0.07f);
                    yield return Shot(dir, "f_" + kind + "_impact");
                    yield return new WaitForSeconds(1.6f);
                }
            }

            if (part.Contains("e"))
            {
                var we = dd.ServerDebugSpawn("skeleton", room.Center, false, true);
                if (we != null)
                {
                    we.ServerMakeElite(EliteAffix.Warded);
                    yield return new WaitForSeconds(1.2f);
                    var wat = we.transform.position + Flat3(we.transform.forward).normalized * 3.2f + Vector3.up * 0.1f;
                    motor.Teleport(wat, Quaternion.LookRotation(Flat3(we.transform.position - wat)));
                    key.transform.position = wat + Vector3.up * 3f;
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "e_warded_front");
                }
            }
            if (part.Contains("j")) yield return ArtShots(dir, local, motor, dd);
            if (part.Contains("J")) yield return RelicShots(dir, local, motor, dd);
            if (part.Contains("U")) yield return UltRankShots(dir, motor, dd);
            if (part.Contains("I")) yield return ItemShowcase(dir, motor, dd);
            if (part.Contains("P")) yield return WornShots(dir);
            if (part.Contains("W")) yield return ArmoryShots(dir, local, motor, dd);
            if (part.Contains("D")) yield return PropShowcase(dir, motor, dd);
            if (part.Contains("i")) yield return KeeperShots(dir, local, motor, dd);
            if (part.Contains("L")) yield return LineupShots(dir);
            if (part.Contains("E")) yield return BestiaryShots(dir);
            if (part.Contains("O")) yield return SpacingShots(dir, motor, dd);
            if (part.Contains("B")) yield return EnemyAttackShots(dir, local, dd);
            if (part.Contains("N")) yield return NearLightShots(dir, local, motor, dd);
            if (part.Contains("M")) yield return OmenShots(dir, local, motor, dd);
            if (part.Contains("R")) yield return RoomShots(dir, motor, dd);
            if (part.Contains("Q")) yield return QuestShots(dir, local, motor, dd);
            int go = System.Array.IndexOf(cl, "-galonly");
            if (part.Contains("o")) yield return ModelLineup(dir, go >= 0 && go + 1 < cl.Length ? cl[go + 1] : "piece wall pet foe trinket");
            Debug.Log("[Gallery] done");
            Application.Quit();
        }

        private static IEnumerator ModelLineup(string dir, string families)
        {
            var stageAt = new Vector3(5000f, -4000f, 0f);
            var stage = new GameObject("ModelStage").transform;
            var floor = new Art.MeshKit.Batcher();
            floor.Add(Art.MeshKit.Cylinder(9f, 9f, 0.2f, 32), Art.Mat.Cloth + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.16f, 0.15f, 0.15f)), Matrix4x4.Translate(stageAt + Vector3.down * 0.2f));
            floor.Build(stage, "StageFloor", collide: false);
            var cam = new GameObject("ModelCam").AddComponent<Camera>();
            cam.transform.SetParent(stage, false);
            cam.depth = 50f;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.03f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.075f);
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            Light Lamp(Color c, bool shadows)
            {
                var l = new GameObject("StageLamp").AddComponent<Light>();
                l.transform.SetParent(stage, false);
                l.type = LightType.Point;
                l.color = c;
                l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
                return l;
            }
            var key = Lamp(new Color(1f, 0.9f, 0.78f), true);
            var fill = Lamp(new Color(0.62f, 0.7f, 1f), false);
            var rim = Lamp(new Color(1f, 0.86f, 0.7f), false);
            void Place(Light l, Vector3 at, Vector3 centre, float strength)
            {
                l.transform.position = at;
                float d = Vector3.Distance(at, centre);
                l.range = d * 2.5f;
                l.intensity = strength * d * d / 12f;
            }
            Bounds BoundsOf(Transform t)
            {
                bool any = false;
                var b = new Bounds(t.position, Vector3.one);
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                    if (any) b.Encapsulate(r.bounds); else b = r.bounds;
                    any = true;
                }
                return b;
            }
            IEnumerator Frame(Bounds focus, string name, float yaw, float pitch)
            {
                float lit = Mathf.Max(0.45f, focus.extents.magnitude);
                var look = Quaternion.Euler(pitch, yaw, 0f);
                var flat = Quaternion.Euler(0f, yaw, 0f);
                var c = focus.center;
                Vector3 forward = look * Vector3.forward, right = look * Vector3.right, up = look * Vector3.up;
                float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanH = tanV * cam.aspect, dist = 0.3f;
                for (int k = 0; k < 8; k++)
                {
                    var o = Vector3.Scale(focus.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f));
                    float depth = Vector3.Dot(o, forward);
                    dist = Mathf.Max(dist, Mathf.Abs(Vector3.Dot(o, right)) / tanH - depth, Mathf.Abs(Vector3.Dot(o, up)) / tanV - depth);
                }
                cam.transform.SetPositionAndRotation(c - forward * dist * 1.08f, look);
                Place(key, c + flat * new Vector3(-lit * 2.2f, lit * 2.4f, -lit * 2.4f), c, 9f);
                Place(fill, c + flat * new Vector3(lit * 2.6f, lit * 0.6f, -lit * 2f), c, 3.5f);
                Place(rim, c + flat * new Vector3(lit, lit * 2.2f, lit * 2.6f), c, 7f);
                yield return null;
                yield return Shot(dir, name);
            }
            string Slug(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray());

            for (int kit = 0; kit < (families.Contains("piece") ? DungeonBuilder.SetPieceKits : 0); kit++)
                for (int i = 0; i < DungeonBuilder.SetPiecesPerKit; i++)
                {
                    var holder = new GameObject("Piece").transform;
                    holder.SetParent(stage, false);
                    var b = new Art.MeshKit.Batcher();
                    DungeonBuilder.SetPiece(kit, i, b, holder, stageAt, Quaternion.identity, 4.5f, new System.Random(kit * 7 + i));
                    b.Build(holder, "Piece", collide: false);
                    yield return new WaitForSeconds(0.15f);
                    var at = BoundsOf(holder);
                    string nm = "o_piece" + kit + i + "_" + Slug(DungeonBuilder.SetPieceNames[kit][i]);
                    yield return Frame(at, nm + "_a", 215f, 18f);
                    yield return Frame(at, nm + "_b", 145f, 30f);
                    Destroy(holder.gameObject);
                }

            for (int kit = 0; kit < (families.Contains("wall") ? DungeonBuilder.SetPieceKits : 0); kit++)
                for (int i = 0; i < DungeonBuilder.WallPiecesPerKit; i++)
                {
                    var holder = new GameObject("WallPiece").transform;
                    holder.SetParent(stage, false);
                    var back = new GameObject("WallBack").transform;
                    back.SetParent(stage, false);
                    var wall = new Art.MeshKit.Batcher();
                    wall.AddBox(stageAt + new Vector3(0f, 2f, -0.25f), new Vector3(4.5f, 4f, 0.5f), Art.Mat.StoneWall);
                    wall.Build(back, "WallBack", collide: false);
                    var b = new Art.MeshKit.Batcher();
                    DungeonBuilder.WallPiece(kit, i, b, holder, stageAt, Quaternion.identity, 4.5f, new System.Random(kit * 11 + i));
                    b.Build(holder, "Wall", collide: false);
                    yield return new WaitForSeconds(0.15f);
                    var at = BoundsOf(holder);
                    string nm = "o_wall" + kit + i + "_" + Slug(DungeonBuilder.WallPieceNames[kit][i]);
                    yield return Frame(at, nm + "_a", 180f, 8f);
                    yield return Frame(at, nm + "_b", 215f, 20f);
                    Destroy(holder.gameObject);
                    Destroy(back.gameObject);
                }

            for (int k = 1; k < (families.Contains("pet") ? Cosmetics.Pets.Length : 0); k++)
            {
                var pet = PetCompanion.Model((PetCompanion.Kind)k);
                pet.position = stageAt;
                yield return new WaitForSeconds(0.1f);
                var at = BoundsOf(pet);
                string nm = "o_pet" + k.ToString("D2") + "_" + Slug(Cosmetics.Pets[k].Name);
                yield return Frame(at, nm + "_a", 215f, 16f);
                yield return Frame(at, nm + "_side", 270f, 6f);
                Destroy(pet.gameObject);
            }

            var garbed = new[] { Art.CharacterArt.SkeletonKind.Warrior, Art.CharacterArt.SkeletonKind.Archer, Art.CharacterArt.SkeletonKind.Ghoul, Art.CharacterArt.SkeletonKind.Brute, Art.CharacterArt.SkeletonKind.Shieldbearer, Art.CharacterArt.SkeletonKind.Necromancer };
            foreach (var kind in families.Contains("foe") ? garbed : new Art.CharacterArt.SkeletonKind[0])
                for (int act = 0; act <= 4; act++)
                {
                    var holder = new GameObject("Foe").transform;
                    holder.SetParent(stage, false);
                    holder.position = stageAt;
                    Art.CharacterArt.SkeletonVariant = 5;
                    var rig = Art.CharacterArt.BuildSkeleton(holder, kind);
                    if (act > 0) Art.ActGarb.Dress(rig, kind, act, 5);
                    Art.MeshKit.MergeRig(rig);
                    yield return new WaitForSeconds(0.35f);
                    string nm = "o_foe_" + kind + "_act" + act;
                    var at = BoundsOf(holder);
                    yield return Frame(at, nm + "_front", 200f, 8f);
                    yield return Frame(new Bounds(new Vector3(at.center.x, at.max.y - at.size.y * 0.27f, at.center.z), new Vector3(at.size.x, at.size.y * 0.54f, at.size.z)), nm + "_bust", 195f, 4f);
                    yield return Frame(at, nm + "_back", 30f, 10f);
                    Destroy(holder.gameObject);
                }
            Art.CharacterArt.SkeletonVariant = 0;

            var classes = (Classes.ClassId[])System.Enum.GetValues(typeof(Classes.ClassId));
            for (int t = 1; t <= (families.Contains("trinket") ? Art.TrinketArt.Count : 0); t++)
            {
                var holder = new GameObject("Wearer").transform;
                holder.SetParent(stage, false);
                holder.position = stageAt;
                var rig = NetworkPlayer.BuildBody(classes[t % classes.Length], holder, new Color(0.45f, 0.12f, 0.1f), 0, 0, 0, t);
                var worn = rig.Torso.Find("Trinket");
                var focus = worn != null ? BoundsOf(worn) : BoundsOf(holder);
                Art.MeshKit.MergeRig(rig);
                yield return new WaitForSeconds(0.35f);
                var slot = Art.TrinketArt.SlotOf(t);
                float yaw = slot == Art.TrinketArt.Slot.Belt ? 135f : slot == Art.TrinketArt.Slot.Back ? 20f : slot == Art.TrinketArt.Slot.Shoulder ? 120f : 190f;
                focus.Expand(0.12f);
                string nm = "o_trinket" + t.ToString("D2") + "_" + Slug(Cosmetics.Trinkets[t].Name);
                yield return Frame(focus, nm + "_close", yaw, 10f);
                yield return Frame(BoundsOf(holder), nm + "_body", yaw, 8f);
                Destroy(holder.gameObject);
            }
            Destroy(stage.gameObject);
        }
    }
}
