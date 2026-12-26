using System.Collections;
using System.Linq;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private const int NearLightSeed = 9100;
        private const float NearLightTorch = 0.12f, NearLightRun = 4.5f;

        // Judges the light the player carries (PresenceLight): the same foes, corridor and torches in every build, so two builds compare.
        private IEnumerator NearLightShots(string dir, NetworkPlayer local, FirstPersonMotor motor, DungeonDirector dd)
        {
            local.GetComponent<PlayerLife>().VeiledUntil = Time.time + 900f;
            yield return SpaceFloor(dd, 1, NearLightSeed);
            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (e.IsSpawned) e.NetworkObject.Despawn();
            foreach (var t in Torch.All) if (t != null) t.Dim = NearLightTorch;
            if (!NearLightCorridor(DungeonDirector.Layout, out var spot, out var axis, out var wall))
            {
                Debug.Log("[Gallery] near light: no straight corridor on seed " + NearLightSeed);
                yield break;
            }

            foreach (string kind in new[] { "skeleton", "stalker" })
            {
                EnemyBrain foe;
                if (kind == "stalker")
                {
                    var hunter = dd.ServerDebugStalker(spot);
                    if (hunter != null) hunter.ServerDebugHold(-axis, 120f);
                    foe = hunter;
                }
                else foe = dd.ServerDebugSpawn(kind, spot, false, true);
                if (foe == null)
                {
                    Debug.Log("[Gallery] near light: could not spawn " + kind);
                    continue;
                }
                if (kind != "stalker")
                {
                    foe.ServerStun(120f);
                    foe.transform.rotation = Quaternion.LookRotation(-axis);
                }
                yield return new WaitForSeconds(1.5f);
                foreach (float away in new[] { 1.5f, 3f })
                {
                    var at = foe.transform.position - axis * away;
                    motor.Teleport(at + Vector3.up * 0.1f, Quaternion.LookRotation(axis));
                    motor.SetPitch(Mathf.Atan2(0.5f, away) * Mathf.Rad2Deg);
                    yield return new WaitForSeconds(1.2f);
                    yield return NearLightContrast(dir, foe, "N_" + kind + "_" + away.ToString("F1") + "m");
                }
                foe.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.3f);
            }

            var side = Vector3.Cross(Vector3.up, axis);
            motor.Teleport(wall - side + Vector3.down * 1.5f, Quaternion.LookRotation(side));
            motor.SetPitch(0f);
            yield return new WaitForSeconds(1.2f);
            Texture2D seen = null;
            yield return NearLightGrab(t => seen = t);
            var px = seen.GetPixels32();
            float sum = 0f, peak = 0f;
            int n = 0;
            for (int y = seen.height / 3; y < seen.height * 2 / 3; y++)
                for (int x = seen.width / 3; x < seen.width * 2 / 3; x++, n++)
                {
                    float l = Luma(px[y * seen.width + x]);
                    sum += l;
                    peak = Mathf.Max(peak, l);
                }
            Debug.Log("[Gallery] near light wall at 1 m: middle third mean " + (sum / n).ToString("F3") + ", brightest " + peak.ToString("F3"));
            Destroy(seen);
            yield return Shot(dir, "N_wall_1.0m");
        }

        // The foe's own pixels come from a pair of frames under flat white ambient, so a foe that is black on black still counts.
        private static IEnumerator NearLightContrast(string dir, EnemyBrain foe, string name)
        {
            var body = foe.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
            void Show(bool on) { foreach (var r in body) if (r != null) r.forceRenderingOff = !on; }
            Texture2D with = null, without = null, litWith = null, litWithout = null;
            yield return Shot(dir, name);
            yield return NearLightGrab(t => with = t);
            Show(false);
            yield return NearLightGrab(t => without = t);
            var (mode, ambient) = (RenderSettings.ambientMode, RenderSettings.ambientLight);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white * 1.5f;
            yield return NearLightGrab(t => litWithout = t);
            Show(true);
            yield return NearLightGrab(t => litWith = t);
            RenderSettings.ambientMode = mode;
            RenderSettings.ambientLight = ambient;

            Color32[] a = with.GetPixels32(), b = without.GetPixels32(), c = litWith.GetPixels32(), d = litWithout.GetPixels32();
            float own = 0f, behind = 0f, apart = 0f;
            int n = 0, clear = 0;
            for (int i = 0; i < a.Length; i++)
            {
                if (Mathf.Abs(Luma(c[i]) - Luma(d[i])) < 0.06f) continue;
                float gap = Mathf.Abs(Luma(a[i]) - Luma(b[i]));
                own += Luma(a[i]);
                behind += Luma(b[i]);
                apart += gap;
                if (gap > 0.04f) clear++;
                n++;
            }
            Debug.Log("[Gallery] near light " + name + ": " + (n == 0 ? "foe not in view" : "foe " + (own / n).ToString("F3") + ", behind it " + (behind / n).ToString("F3") + ", stands out by " + (apart / n).ToString("F3")
                + " over " + (100f * clear / n).ToString("F0") + "% of its " + n + " pixels"));
            foreach (var t in new[] { with, without, litWith, litWithout }) Destroy(t);
        }

        private static float Luma(Color32 c) => (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f;

        private static IEnumerator NearLightGrab(System.Action<Texture2D> done)
        {
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            done(ScreenCapture.CaptureScreenshotAsTexture());
        }

        private static bool NearLightCorridor(DungeonLayout layout, out Vector3 spot, out Vector3 axis, out Vector3 wall)
        {
            foreach (var link in layout.Links)
            {
                var way = DungeonLayout.Dir[link.Dir];
                axis = new Vector3(way.x, 0f, way.y);
                spot = layout.CorridorMidpoint(link);
                var chest = spot + Vector3.up * 1.5f;
                bool Clear(Vector3 to) => !Physics.SphereCast(chest, 0.3f, to, out _, NearLightRun, ~0, QueryTriggerInteraction.Ignore);
                if (!Physics.Raycast(chest, Vector3.down, out var floor, 1.7f, ~0, QueryTriggerInteraction.Ignore) || !Clear(axis) || !Clear(-axis)) continue;
                if (!Physics.Raycast(chest, Vector3.Cross(Vector3.up, axis), out var hit, DungeonLayout.CorridorWidth, ~0, QueryTriggerInteraction.Ignore)) continue;
                spot = floor.point;
                wall = hit.point;
                return true;
            }
            spot = axis = wall = Vector3.zero;
            return false;
        }
    }
}
