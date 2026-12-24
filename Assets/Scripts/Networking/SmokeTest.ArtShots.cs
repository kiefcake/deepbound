using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deepbound.Classes;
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
        private IEnumerator ArtShots(string dir, NetworkPlayer local, FirstPersonMotor motor, DungeonDirector dd)
        {
            var life = local.GetComponent<PlayerLife>();
            var key = new GameObject("ArtKey").AddComponent<Light>();
            key.type = LightType.Point;
            key.range = 16f;
            key.intensity = 3.5f;
            key.color = new Color(1f, 0.92f, 0.8f);

            float keyPower = 2.5f;
            var cam = new GameObject("ArtCam").AddComponent<Camera>();
            cam.depth = 50f;
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.enabled = false;

            IEnumerator Around(EnemyBrain e, string name, float dist, params float[] yaws)
            {
                foreach (float yaw in yaws)
                {
                    if (e == null || !e.IsSpawned) yield break;
                    var bounds = new Bounds(e.transform.position + Vector3.up, Vector3.one);
                    bool any = false;
                    foreach (var r in e.GetComponentsInChildren<Renderer>())
                    {
                        if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                        if (any) bounds.Encapsulate(r.bounds); else bounds = r.bounds;
                        any = true;
                    }
                    float fit = Mathf.Max(bounds.extents.magnitude * 2.1f, 2.5f) * (dist / 6f);
                    var c = bounds.center;
                    Vector3 at = c;
                    bool placed = false;
                    for (float k = 1f; k >= 0.7f && !placed; k -= 0.15f)
                        foreach (float turn in new[] { 0f, 25f, -25f, 50f, -50f, 80f, -80f })
                        {
                            at = c + Quaternion.Euler(0f, yaw + turn, 0f) * e.transform.forward * fit * k + Vector3.up * fit * 0.12f;
                            if (Physics.Linecast(c, at, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                            placed = true;
                            break;
                        }
                    cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(c - at));
                    key.transform.position = at + Vector3.up * 1.5f;
                    key.intensity = keyPower;
                    cam.enabled = true;
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, name + "_" + (int)yaw);
                    cam.enabled = false;
                }
            }

            dd.ServerDebugStartFloor(1);
            yield return new WaitForSeconds(4f);
            foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead && (f.transform.position - local.transform.position).sqrMagnitude < 2500f))
                foe.NetworkObject.Despawn();
            life.VeiledUntil = Time.time + 900f;
            NetworkPlayer.DebugShowHands = false;
            var origin = local.transform.position;
            var fwd = Flat3(local.transform.forward).normalized;
            var right = Vector3.Cross(Vector3.up, fwd);
            var hub = DungeonDirector.Layout.StartRoom.Center;

            EnemyBrain Put(string kind, Vector3 at)
            {
                var b = dd.ServerDebugSpawn(kind, at, false, true);
                if (b != null) b.ServerDebugHold(-fwd, 900f);
                return b;
            }

            foreach (var (kind, dist) in new[] { ("siren", 5.5f), ("bearer", 6f), ("flagellant", 5f), ("splitter", 6f) })
            {
                var e = Put(kind, hub);
                yield return new WaitForSeconds(1f);
                if (e == null) { Debug.Log("[ArtShots] no spawn " + kind); continue; }
                if (e is FlagellantBrain fl)
                {
                    yield return Around(fl, "j_flagellant_calm", dist, 0f, 50f);
                    fl.ServerDebugStacks(2);
                    yield return new WaitForSeconds(0.5f);
                    yield return Around(fl, "j_flagellant_rage2", dist, 0f, 140f);
                    fl.ServerDebugStacks(FlagellantBrain.MaxRage);
                    yield return new WaitForSeconds(0.5f);
                    yield return Around(fl, "j_flagellant_rage5", dist, 0f, 50f, 180f);
                }
                else yield return Around(e, "j_" + kind, dist, 0f, 50f, 140f, 220f);
                if (e is AbyssalSplitterBrain)
                {
                    e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
                    yield return new WaitForSeconds(2f);
                    foreach (var s in FindObjectsByType<AbyssalSplitterBrain>(FindObjectsSortMode.None).Where(x => x != null && x.IsSpawned && !x.IsDead)) s.ServerDebugHold(-fwd, 900f);
                    var split = FindObjectsByType<AbyssalSplitterBrain>(FindObjectsSortMode.None).FirstOrDefault(x => x != null && x.IsSpawned && !x.IsDead && x.Splitling.Value);
                    if (split != null) yield return Around(split, "j_splitlings", 4.5f, 0f, 70f);
                }
                foreach (var x in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) x.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.4f);
            }

            {
                var core = Put("skeleton", hub);
                var followers = new[] { Put("skeleton", hub - right * 2.4f - fwd * 1f), Put("archer", hub + right * 2.4f - fwd * 1f), Put("skeleton", hub + fwd * 2.4f) };
                if (core != null)
                {
                    core.ServerMakeCore(followers.Where(f => f != null));
                    foreach (var f in followers) if (f != null) f.ServerBanner(900f);
                    yield return new WaitForSeconds(1f);
                    yield return Around(core, "j_core", 6.5f, 0f, 60f, 150f);
                    yield return Around(core, "j_core_high", 4f, 25f);
                }
                foreach (var x in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) x.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.4f);
            }

            {
                var brute = Put("brute", hub);
                var ghoul = Put("ghoul", hub + right * 5f);
                yield return new WaitForSeconds(0.8f);
                if (brute != null)
                {
                    var at = brute.transform.position + brute.transform.forward * 5.5f + Vector3.up * 0.1f;
                    motor.Teleport(at, Quaternion.LookRotation(Flat3(brute.transform.position - at)));
                    motor.SetPitch(22f);
                    Telegraph.ShowCone(brute.transform.position + Vector3.up * 0.05f, Flat3(at - brute.transform.position).normalized, 100f, 6.5f, 9f, brute);
                    key.transform.position = at + Vector3.up * 3.5f;
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "j_crush_cone");
                    motor.SetPitch(46f);
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot(dir, "j_crush_cone_down");
                    Telegraph.Cancel(brute);
                }
                var deb = local.GetComponent<PlayerDebuffs>();
                foreach (var (holder, pin, label) in new[] { (ghoul, false, "drag"), (brute, true, "pin") })
                {
                    if (holder == null) continue;
                    var hat = holder.transform.position + holder.transform.forward * 1.6f + Vector3.up * 0.1f;
                    motor.Teleport(hat, Quaternion.LookRotation(Flat3(holder.transform.position - hat)));
                    motor.SetPitch(10f);
                    deb.ServerSeize(holder.NetworkObjectId, pin ? PlayerDebuffs.SeizePin : PlayerDebuffs.SeizeDrag);
                    for (int i = 0; i < 3; i++)
                    {
                        yield return new WaitForSeconds(0.35f);
                        yield return Shot(dir, "j_seize_" + label + "_" + i);
                    }
                    var mid = (holder.transform.position + local.transform.position) * 0.5f + Vector3.up;
                    var side = Vector3.Cross(Vector3.up, Flat3(holder.transform.position - local.transform.position).normalized) * 4.5f;
                    cam.transform.SetPositionAndRotation(mid + side + Vector3.up * 0.6f, Quaternion.LookRotation(-side - Vector3.up * 0.6f));
                    key.transform.position = mid + side + Vector3.up;
                    cam.enabled = true;
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot(dir, "j_seize_" + label + "_wide");
                    cam.enabled = false;
                    deb.ServerReleaseSeize(holder.NetworkObjectId);
                    yield return new WaitForSeconds(0.5f);
                }
                foreach (var x in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) x.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.4f);
            }

            {
                var qp = local.GetComponent<PlayerProgress>();
                var gk = local.GetComponent<GaolerKit>();
                var classWas = qp.ClassId.Value;
                qp.ClassId.Value = ClassId.Gaoler;
                yield return new WaitForSeconds(0.8f);
                var stand = hub - fwd * 6f;
                if (UnityEngine.AI.NavMesh.SamplePosition(stand, out var sh, 3f, UnityEngine.AI.NavMesh.AllAreas)) stand = sh.position;
                stand += Vector3.up * 0.1f;
                var targets = new[] { Put("skeleton", hub), Put("skeleton", hub + right * 1.8f), Put("skeleton", hub - right * 1.8f + fwd * 1.5f) };
                foreach (var t in targets) if (t != null) t.GetComponent<Health>().ServerSetMax(900000f, refill: true);
                motor.Teleport(stand, Quaternion.LookRotation(fwd));
                motor.SetPitch(6f);
                key.transform.position = stand + Vector3.up * 3.5f;
                yield return new WaitForSeconds(0.6f);
                var a = targets[0];
                var eye = local.transform.position + Vector3.up * 1.5f;
                if (a != null)
                {
                    gk.ServerLash(eye, a.GetComponent<Health>().Center - eye, 1f);
                    yield return new WaitForSeconds(0.15f);
                    yield return Shot(dir, "j_gaoler_lash");
                    yield return new WaitForSeconds(1f);
                    gk.ServerHook(a.GetComponent<Health>());
                    yield return new WaitForSeconds(0.2f);
                    yield return Shot(dir, "j_gaoler_hook_a");
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "j_gaoler_hook_b");
                    if (targets[1] != null) gk.ServerShackle(targets[1].GetComponent<Health>());
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "j_gaoler_shackle");
                    gk.ServerGallows(hub);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "j_gaoler_gallows");
                    yield return new WaitForSeconds(1.5f);
                    motor.SetPitch(22f);
                    gk.ServerOubliette(a.transform.position);
                    yield return new WaitForSeconds(0.35f);
                    yield return Shot(dir, "j_oubliette_telegraph");
                    yield return new WaitForSeconds(GaolerKit.OublietteDelay - 0.2f);
                    yield return Shot(dir, "j_oubliette_open");
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "j_oubliette_sinking");
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "j_oubliette_after");
                    yield return new WaitForSeconds(2.5f);
                    yield return Shot(dir, "j_oubliette_late");
                }
                foreach (var x in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) x.NetworkObject.Despawn();
                qp.ClassId.Value = classWas;
            }

            {
                keyPower = 8f;
                dd.ServerDebugReliquary();
                yield return new WaitForSeconds(3f);
                var rl = BossActiveReliquary();
                if (rl != null)
                {
                    rl.ServerStun(900f);
                    yield return Around(rl, "j_reliquary", 9f, 0f, 55f, 120f, 180f, 250f);
                    yield return Around(rl, "j_reliquary_close", 5.5f, 20f);
                    rl.ServerDebugBreakCase(ReliquaryCase.Slot.Ward);
                    yield return new WaitForSeconds(1.2f);
                    yield return Around(rl, "j_reliquary_ward_broken", 7f, 0f, 70f);
                    rl.ServerDebugBreakCase(ReliquaryCase.Slot.Mercy);
                    rl.ServerDebugBreakCase(ReliquaryCase.Slot.Hymn);
                    yield return new WaitForSeconds(2.5f);
                    yield return Around(rl, "j_reliquary_fused", 8f, 0f, 90f, 200f);
                }
            }

            {
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) foe.ServerStun(900f);
                var qp = local.GetComponent<PlayerProgress>();
                var classWas = qp.ClassId.Value;
                NetworkPlayer.DebugShowHands = true;
                motor.SetPitch(4f);
                foreach (ClassId cls in System.Enum.GetValues(typeof(ClassId)))
                {
                    qp.ClassId.Value = cls;
                    qp.ServerResetWeapons();
                    yield return new WaitForSeconds(0.5f);
                    for (int k = 1; k <= 2; k++)
                    {
                        qp.ServerResetWeapons();
                        if (!qp.ServerGiveWeapon(Weapons.Pack(Weapons.FirstId + (int)cls * Weapons.PerClass + k, 2))) continue;
                        qp.ServerEquip(1);
                        yield return new WaitForSeconds(1.1f);
                        string n = "j_weapon_" + cls.ToString().ToLowerInvariant() + k;
                        yield return Shot(dir, n + "_idle");
                        UI.Binds.BotSetPrimary(true);
                        yield return new WaitForSeconds(0.3f);
                        yield return Shot(dir, n + "_held");
                        UI.Binds.BotSetPrimary(false);
                        yield return new WaitForSeconds(0.14f);
                        yield return Shot(dir, n + "_swing");
                        yield return new WaitForSeconds(1f);
                    }
                }
                qp.ServerResetWeapons();
                qp.ClassId.Value = classWas;
                NetworkPlayer.DebugShowHands = false;
            }

            life.VeiledUntil = 0f;
            Destroy(key.gameObject);
            Destroy(cam.gameObject);
            dd.ServerDebugCamp();
            yield return new WaitForSeconds(3f);
        }

        private IEnumerator KeeperShots(string dir, NetworkPlayer local, FirstPersonMotor motor, DungeonDirector dd)
        {
            var life = local.GetComponent<PlayerLife>();
            var key = new GameObject("KeeperKey").AddComponent<Light>();
            key.type = LightType.Point;
            key.range = 14f;
            key.intensity = 1.6f;
            key.color = new Color(1f, 0.85f, 0.7f);
            var cam = new GameObject("KeeperCam").AddComponent<Camera>();
            cam.depth = 50f;
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.enabled = false;

            IEnumerator View(string name, Vector3 focus, Vector3 from, float wait = 0.3f)
            {
                var toCam = from - focus;
                foreach (var hit in Physics.RaycastAll(focus, toCam.normalized, toCam.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                {
                    if (hit.collider.GetComponentInParent<EnemyBrain>() != null || hit.collider.GetComponentInParent<NetworkPlayer>() != null) continue;
                    from = focus + toCam.normalized * Mathf.Max(hit.distance - 0.4f, 1.2f);
                    break;
                }
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(focus - from));
                key.transform.position = from + Vector3.up * 1.2f;
                cam.enabled = true;
                yield return new WaitForSeconds(wait);
                yield return Shot(dir, name);
                cam.enabled = false;
            }

            Vector3 Side(Vector3 at, Vector3 toward, float dist, float yaw, float height) =>
                at + Quaternion.Euler(0f, yaw, 0f) * Flat3(toward).normalized * dist + Vector3.up * height;

            dd.ServerDebugStartFloor(1);
            yield return new WaitForSeconds(4f);
            foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead && (f.transform.position - local.transform.position).sqrMagnitude < 2500f))
                foe.NetworkObject.Despawn();
            NetworkPlayer.DebugShowHands = false;
            var home = local.transform.position;
            var fwd = OpenLane(home, local.transform.forward, 18f);
            var right = Vector3.Cross(Vector3.up, fwd);
            life.VeiledUntil = Time.time + 900f;

            var wight = dd.ServerDebugSpawn("lanternwight", home + fwd * 9f, false, true) as LanternwightBrain;
            if (wight != null)
            {
                wight.ServerDebugHold(-fwd, 900f);
                yield return new WaitForSeconds(1f);
                var c = wight.transform.position + Vector3.up * 1.2f;
                yield return View("i_wight_lit_front", c, Side(c, -fwd, 5.5f, 0f, 0.4f));
                yield return View("i_wight_lit_side", c, Side(c, -fwd, 4f, 35f, 0.3f));
                yield return View("i_wight_lit_far", c, Side(c, -fwd, 11f, 25f, 0.6f));
                motor.Teleport(wight.transform.position - fwd * 7f + Vector3.up * 0.1f, Quaternion.LookRotation(fwd));
                motor.SetPitch(2f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "i_wight_lit_fps");
                wight.ServerDebugDouse();
                yield return new WaitForSeconds(0.9f);
                yield return Shot(dir, "i_wight_doused_fps");
                yield return View("i_wight_doused_front", c, Side(c, -fwd, 5.5f, 0f, 0.4f));
                var pool = wight.DropAt.Value + Vector3.up * 0.4f;
                yield return View("i_wight_lantern_dropped", pool, Side(pool, -fwd, 3.5f, 40f, 1.4f), 0.2f);
                yield return View("i_wight_doused_side", c, Side(c, -fwd, 4f, 35f, 0.3f));
                local.RescueRpc(home);
                if (wight.IsSpawned) wight.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.4f);
            }

            var warden = dd.ServerDebugSpawn("warden", home + fwd * 8f, false, true) as ChainWardenBrain;
            if (warden != null)
            {
                warden.ServerDebugHold(-fwd, 900f);
                yield return new WaitForSeconds(1f);
                var c = warden.transform.position + Vector3.up * 1.3f;
                yield return View("i_warden_front", c, Side(c, -fwd, 6.5f, 0f, 0.4f));
                yield return View("i_warden_side", c, Side(c, -fwd, 5f, 40f, 0.3f));
                yield return View("i_warden_back", c, Side(c, fwd, 4.5f, 0f, 0.8f));
                yield return View("i_warden_far", c, Side(c, -fwd, 12f, 30f, 0.8f));
                motor.Teleport(home + Vector3.up * 0.1f, Quaternion.LookRotation(fwd));
                motor.SetPitch(2f);
                life.VeiledUntil = 0f;
                warden.ServerDebugHook(life);
                var wardenAt = warden.transform.position;
                var mid = Vector3.Lerp(home, wardenAt, 0.5f) + Vector3.up * 1.3f;
                var broad = home - fwd * 3.5f + right * 0.9f + Vector3.up * 1.9f;
                yield return new WaitForSeconds(0.45f);
                yield return View("i_warden_windup", wardenAt + Vector3.up * 1.3f, Side(wardenAt + Vector3.up * 1.3f, -fwd, 6f, 60f, 0.3f), 0.05f);
                yield return new WaitForSeconds(ChainWardenBrain.HookWindup - 0.5f);
                yield return View("i_warden_chain_wide", mid, broad, 0.15f);
                yield return Shot(dir, "i_warden_chain_fps");
                yield return new WaitForSeconds(0.35f);
                yield return View("i_warden_reel_wide", Vector3.Lerp(local.transform.position, warden.transform.position, 0.5f) + Vector3.up * 1.3f, broad, 0.05f);
                yield return Shot(dir, "i_warden_reel_fps");
                yield return new WaitForSeconds(ChainWardenBrain.ReelSeconds + 0.8f);
                local.RescueRpc(home);
                if (warden.IsSpawned) warden.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.4f);
            }

            life.VeiledUntil = Time.time + 900f;
            var hunter = dd.ServerDebugStalker(home + fwd * 9f);
            if (hunter != null)
            {
                hunter.ServerDebugHold(-fwd, 900f);
                yield return new WaitForSeconds(1f);
                var c = hunter.transform.position + Vector3.up * 1.4f;
                yield return View("i_stalker_front", c, Side(c, -fwd, 3.6f, 0f, 0.2f));
                var chest = hunter.transform.position + Vector3.up * 1.1f;
                yield return View("i_stalker_heart", chest, Side(chest, -fwd, 2.6f, 15f, 0.3f));
                yield return View("i_stalker_side", c, Side(c, -fwd, 5f, 40f, 0f));
                yield return View("i_stalker_back", c, Side(c, fwd, 4.5f, 0f, 0.5f));
                yield return View("i_stalker_far", c, Side(c, -fwd, 13f, 20f, 0.4f));
                motor.Teleport(hunter.transform.position - fwd * 8f + Vector3.up * 0.1f, Quaternion.LookRotation(fwd));
                motor.SetPitch(0f);
                yield return new WaitForSeconds(0.5f);
                yield return Shot(dir, "i_stalker_fps");
                for (int i = 0; i < 4; i++)
                {
                    hunter.Rig?.Play(Art.RigAction.Breach, StalkerBrain.BreachSeconds);
                    yield return new WaitForSeconds(0.2f + i * 0.35f);
                    yield return View("i_stalker_breach_" + i, c, Side(c, -fwd, 4.5f, 30f, 0.4f), 0.02f);
                    yield return new WaitForSeconds(StalkerBrain.BreachSeconds);
                }
                for (int i = 0; i < 3; i++)
                {
                    hunter.Rig?.Play(Art.RigAction.Withdraw, StalkerBrain.VanishSeconds);
                    yield return new WaitForSeconds(0.15f + i * 0.3f);
                    yield return View("i_stalker_withdraw_" + i, c, Side(c, -fwd, 4.5f, -30f, 0.4f), 0.02f);
                    yield return new WaitForSeconds(StalkerBrain.VanishSeconds);
                }
                if (hunter.IsSpawned) hunter.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.4f);
            }

            {
                var lane = home;
                if (UnityEngine.AI.NavMesh.SamplePosition(home, out var laneStart, 2f, UnityEngine.AI.NavMesh.AllAreas)) lane = laneStart.position;
                float reach = UnityEngine.AI.NavMesh.Raycast(lane, lane + fwd * 18f, out var laneHit, UnityEngine.AI.NavMesh.AllAreas) ? laneHit.distance : 18f;
                float span = Mathf.Clamp(reach - 1f, 8f, 17f) / 17f;
                var coffer = lane + fwd * 12f * span;
                var plateA = lane + fwd * 7f * span;
                var plateB = lane + fwd * 17f * span;
                var slide = (plateB - plateA).normalized;
                var brazier = plateB - slide * SideShrine.VaultShove;
                dd.ServerDebugVault(coffer, plateA, plateB, brazier, new List<Vector3> { home + fwd * 3f });
                yield return new WaitForSeconds(1f);
                var c = Vector3.Lerp(plateA, plateB, 0.5f) + Vector3.up * 0.6f;
                motor.Teleport(home - fwd * 2f + Vector3.up * 0.1f, Quaternion.LookRotation(fwd));
                motor.SetPitch(22f);
                yield return new WaitForSeconds(0.5f);
                yield return Shot(dir, "i_vault_fps");
                yield return View("i_vault_wide", c, c + right * 9f + Vector3.up * 4f, 0.2f);
                yield return View("i_vault_high", c, c - fwd * 7f + Vector3.up * 6f, 0.2f);
                yield return View("i_vault_coffer", coffer + Vector3.up * 0.5f, coffer - fwd * 3.5f + right * 1.5f + Vector3.up * 1.6f, 0.2f);
                yield return View("i_vault_brazier", brazier + Vector3.up * 0.7f, brazier - fwd * 3f + right * 1.5f + Vector3.up * 1.5f, 0.2f);
                yield return View("i_vault_plate", plateA, plateA - fwd * 2.8f + right * 0.8f + Vector3.up * 1.6f, 0.2f);
                local.RescueRpc(plateA + Vector3.up * 0.1f);
                yield return new WaitForSeconds(1.5f);
                yield return View("i_vault_held", c, c + right * 9f + Vector3.up * 4f, 0.2f);
                foreach (var s in SideShrine.All.ToList()) if (s != null && s.IsSpawned && s.Group.Value == 9987) s.NetworkObject.Despawn();
                foreach (var b in dd.VaultFoes(9987)?.ToList() ?? new List<EnemyBrain>()) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
            }

            life.VeiledUntil = 0f;
            Destroy(key.gameObject);
            Destroy(cam.gameObject);
            dd.ServerDebugCamp();
            yield return new WaitForSeconds(3f);
        }

        private IEnumerator RelicShots(string dir, NetworkPlayer local, FirstPersonMotor motor, DungeonDirector dd)
        {
            dd.ServerDebugStartFloor(1);
            yield return new WaitForSeconds(4f);
            foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) foe.ServerStun(300f);
            motor.SetPitch(0f);
            yield return new WaitForSeconds(0.3f);
            var eye = Art.ViewCamera.Current.transform;
            int first = Loot.Relics.Count - 10;
            for (int half = 0; half < 2; half++)
            {
                var shelf = new GameObject("RelicClose").transform;
                shelf.SetPositionAndRotation(eye.position + Flat3(eye.forward) * 0.8f, Quaternion.LookRotation(-Flat3(eye.forward)));
                for (int i = 0; i < 5; i++)
                    Art.RelicArt.Build(Art.MeshKit.Pivot(shelf, "R" + i, new Vector3((2 - i) * 0.2f, 0f, 0f), new Vector3(0f, -20f, 0f)), (Loot.Relic)(first + half * 5 + i));
                var lamp = new GameObject("RelicLamp").AddComponent<Light>();
                lamp.transform.SetParent(shelf, false);
                lamp.transform.localPosition = new Vector3(0f, 0.3f, 0.6f);
                lamp.range = 3f;
                lamp.intensity = 2.5f;
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "j_relics_new_" + half);
                Destroy(shelf.gameObject);
            }
            dd.ServerDebugCamp();
            yield return new WaitForSeconds(3f);
        }

        private IEnumerator UltRankShots(string dir, FirstPersonMotor motor, DungeonDirector dd)
        {
            dd.ServerDebugStartFloor(1);
            yield return new WaitForSeconds(4f);
            foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) foe.ServerStun(300f);
            var stage = new GameObject("UltStage");
            stage.transform.position = new Vector3(4000f, 0f, -200f);
            var floorGo = Art.MeshKit.Part(stage.transform, "UltStageStructure", Art.MeshKit.Box(new Vector3(30f, 1f, 30f)), Art.Mat.Flagstone, new Vector3(0f, -0.5f, 8f));
            floorGo.AddComponent<BoxCollider>();
            var lamp = new GameObject("UltLamp").AddComponent<Light>();
            lamp.transform.SetParent(stage.transform, false);
            lamp.transform.localPosition = new Vector3(0f, 6f, 4f);
            lamp.type = LightType.Point; lamp.range = 18f; lamp.intensity = 1.2f;
            motor.Teleport(stage.transform.position + Vector3.up * 0.1f, Quaternion.identity);
            motor.SetPitch(22f);
            yield return new WaitForSeconds(0.6f);
            var eye = Art.ViewCamera.Current.transform;
            var single = new System.Collections.Generic.HashSet<Art.UltRankFx.Kind>
            {
                Art.UltRankFx.Kind.Flurry, Art.UltRankFx.Kind.Execution, Art.UltRankFx.Kind.PhantomChain, Art.UltRankFx.Kind.Venom,
                Art.UltRankFx.Kind.RendingBite, Art.UltRankFx.Kind.Pandemic, Art.UltRankFx.Kind.Rekindle, Art.UltRankFx.Kind.Rapture, Art.UltRankFx.Kind.Guilt,
            };
            foreach (Art.UltRankFx.Kind kind in System.Enum.GetValues(typeof(Art.UltRankFx.Kind)))
            {
                var fwd = Flat3(eye.forward).normalized;
                var side = Vector3.Cross(Vector3.up, fwd);
                var at = stage.transform.position + fwd * 5.5f + (single.Contains(kind) ? Vector3.up * 1f : Vector3.zero);
                Art.UltRankFx.Play(kind, at, at + side * 2.5f + Vector3.up * (single.Contains(kind) ? 0.3f : 1f), 4f);
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "U_" + kind);
                yield return new WaitForSeconds(1.2f);
            }
            motor.SetPitch(0f);
            Destroy(stage);
            dd.ServerDebugCamp();
            yield return new WaitForSeconds(3f);
        }

        private IEnumerator ItemShowcase(string dir, FirstPersonMotor motor, DungeonDirector dd)
        {
            dd.ServerDebugStartFloor(1);
            yield return new WaitForSeconds(4f);
            foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) foe.ServerStun(300f);
            var stage = new GameObject("ItemStage");
            stage.transform.position = new Vector3(4000f, 0f, -200f);
            var floorGo = Art.MeshKit.Part(stage.transform, "ItemStageStructure", Art.MeshKit.Box(new Vector3(8f, 1f, 8f)), Art.Mat.Flagstone, new Vector3(0f, -0.5f, 2f));
            floorGo.AddComponent<BoxCollider>();
            var cloth = Art.MeshKit.Part(stage.transform, "Backdrop", Art.MeshKit.Box(new Vector3(3f, 2f, 0.05f)), Art.Mat.Cloth, new Vector3(0f, 1.4f, 1.25f));
            Art.ArtLibrary.Tint(cloth.GetComponent<Renderer>(), new Color(0.22f, 0.08f, 0.09f));
            var shelf = Art.MeshKit.Part(stage.transform, "Shelf", Art.MeshKit.Box(new Vector3(1.6f, 0.04f, 0.4f)), Art.Mat.Wood, new Vector3(0f, 1.3f, 0.75f));
            Art.ArtLibrary.Tint(shelf.GetComponent<Renderer>(), new Color(0.3f, 0.2f, 0.13f));
            void Lamp(Vector3 local, Color c, float intensity, float range)
            {
                var l = new GameObject("ItemLamp").AddComponent<Light>();
                l.transform.SetParent(stage.transform, false);
                l.transform.localPosition = local;
                l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.Soft;
            }
            Lamp(new Vector3(-0.6f, 1.9f, 0.2f), new Color(1f, 0.88f, 0.7f), 2.2f, 3f);
            Lamp(new Vector3(0.7f, 1.6f, 0.1f), new Color(0.6f, 0.7f, 1f), 1.1f, 3f);
            Lamp(new Vector3(0.2f, 1.75f, 1.0f), new Color(1f, 0.8f, 0.6f), 0.9f, 1.1f);
            motor.Teleport(stage.transform.position + new Vector3(0f, 0.1f, 0.12f), Quaternion.identity);
            motor.SetPitch(22f);
            yield return new WaitForSeconds(0.8f);
            var items = new System.Collections.Generic.List<System.Action<Transform>>();
            var names = new System.Collections.Generic.List<string>();
            for (int i = 0; i < Loot.Relics.Count; i++)
            {
                var r = (Loot.Relic)i;
                items.Add(slot => Art.RelicArt.Build(slot, r, 1.6f));
                names.Add(r.ToString());
            }
            for (int i = 1; i <= 7; i++)
            {
                var c = (Loot.Curio)i;
                items.Add(slot => Art.CharacterArt.BuildCurio(slot, c, 1.3f));
                names.Add(c.ToString());
            }
            const int perShot = 3;
            for (int s = 0; s * perShot < items.Count; s++)
            {
                var row = new GameObject("ItemRow").transform;
                row.position = stage.transform.position + new Vector3(0f, 1.36f, 0.7f);
                for (int k = 0; k < perShot && s * perShot + k < items.Count; k++)
                {
                    var slot = Art.MeshKit.Pivot(row, "Slot" + k, new Vector3((k - 1f) * 0.27f, 0f, 0f), new Vector3(0f, 155f, 0f));
                    items[s * perShot + k](slot);
                    var rends = slot.GetComponentsInChildren<Renderer>();
                    if (rends.Length == 0) continue;
                    var b = rends[0].bounds;
                    foreach (var rend in rends) b.Encapsulate(rend.bounds);
                    slot.position += Vector3.up * (stage.transform.position.y + 1.322f - b.min.y);
                }
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "I_items_" + s.ToString("00"));
                Destroy(row.gameObject);
            }
            Debug.Log("[Gallery] items: " + string.Join(", ", names));
            motor.SetPitch(0f);
            Destroy(stage);
            dd.ServerDebugCamp();
            yield return new WaitForSeconds(3f);
        }

        private static ReliquaryBrain BossActiveReliquary() => BossBrain.Active as ReliquaryBrain;
    }
}
