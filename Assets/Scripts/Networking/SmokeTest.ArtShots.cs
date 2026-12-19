using System.Collections;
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
                    motor.SetPitch(14f);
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

        private static ReliquaryBrain BossActiveReliquary() => BossBrain.Active as ReliquaryBrain;
    }
}
