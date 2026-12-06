using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class SurgeWave : MonoBehaviour
    {
        private const float Swell = 0.35f, RampUp = 0.3f, Collapse = 1.4f, TrailStep = 1.4f, SplashEvery = 0.4f;
        private static readonly Vector2[] Profile =
        {
            new Vector2(-1.7f, 0f), new Vector2(-1.1f, 0.45f), new Vector2(-0.5f, 0.82f), new Vector2(0f, 1f),
            new Vector2(0.32f, 0.93f), new Vector2(0.44f, 0.76f), new Vector2(0.24f, 0.58f), new Vector2(0.3f, 0.28f), new Vector2(0.42f, 0f),
        };
        private static readonly Color FoamGlow = new Color(0.62f, 0.78f, 0.86f) * 0.3f;
        private static readonly Color StreakGlow = new Color(0.4f, 0.62f, 0.72f) * 0.22f;
        private static readonly Color Deep = new Color(0.22f, 0.5f, 0.56f);
        private static readonly Color Gleam = new Color(0.55f, 0.85f, 1f);
        private static readonly Color Spray = new Color(0.82f, 0.92f, 1f, 0.55f);
        private static readonly Color Wet = new Color(0.08f, 0.14f, 0.2f, 0.35f);
        private static readonly Dictionary<float, Mesh> Meshes = new Dictionary<float, Mesh>();

        private Vector3 start, dir, across;
        private float length, width, gapAt, gap, speed, born, delay, warn, nextSpray, nextSplash, trailAt;
        private Transform body;
        private Light gleam;
        private readonly List<(float from, float to)> spans = new List<(float, float)>();
        private bool warned, rolling, ended;

        public static void Spawn(Transform parent, Vector3 start, Vector3 dir, float length, float width, float gapAt, float gap, float delay, float warn, float speed)
        {
            if (Application.isBatchMode || parent == null) return;
            var go = new GameObject("SurgeWave");
            go.transform.SetParent(parent, true);
            var w = go.AddComponent<SurgeWave>();
            w.start = Vfx.Floor(start);
            w.dir = dir.normalized;
            w.across = Vector3.Cross(Vector3.up, w.dir);
            w.length = length;
            w.width = width;
            w.gapAt = gapAt;
            w.gap = gap;
            w.delay = delay;
            w.warn = warn;
            w.speed = speed;
            w.born = Time.time;
            go.transform.SetPositionAndRotation(w.start, Quaternion.LookRotation(w.dir));
            w.Build();
        }

        private void OnEnable() => DungeonDirector.ArenaShiftsEnded += Stop;
        private void OnDisable() => DungeonDirector.ArenaShiftsEnded -= Stop;
        private void Stop()
        {
            Telegraph.Cancel(this);
            Destroy(gameObject);
        }

        private void Build()
        {
            float lo = -width / 2f, gl = gapAt - gap / 2f, gr = gapAt + gap / 2f, hi = width / 2f;
            if (gl - lo > 0.3f) spans.Add((lo, gl));
            if (hi - gr > 0.3f) spans.Add((gr, hi));

            var rng = new System.Random(GetInstanceID());
            float R() => (float)rng.NextDouble();
            float hy = 1f / DungeonDirector.SurgeHeight;
            body = MeshKit.Pivot(transform, "SurgeBody", Vector3.zero);
            foreach (var (from, to) in spans)
            {
                float w = to - from, mid = (from + to) / 2f;
                var mesh = Extruded(Mathf.Round(w * 10f) / 10f);
                var seg = MeshKit.Part(body, "Wall", mesh, Mat.Water, new Vector3(mid, 0f, 0f), Vector3.zero, new Vector3(1f, DungeonDirector.SurgeHeight, 1f));
                seg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var core = MeshKit.Part(seg.transform, "Core", mesh, Mat.Marble, new Vector3(0f, 0f, -0.04f), Vector3.zero, new Vector3(0.995f, 0.96f, 0.94f));
                var coreRenderer = core.GetComponent<Renderer>();
                coreRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ArtLibrary.Tint(coreRenderer, Deep);

                var foam = MeshKit.Pivot(seg.transform, "Foam", Vector3.zero);
                var streaks = MeshKit.Pivot(seg.transform, "Streaks", Vector3.zero);
                for (float x = -w / 2f + 0.15f; x < w / 2f; x += 0.3f)
                {
                    float wob = Mathf.Sin(x * 3.1f) * 0.06f;
                    for (int c = 0; c < 2; c++)
                        MeshKit.Part(foam, "Crest", MeshKit.Box(new Vector3(0.45f + R() * 0.25f, (0.18f + R() * 0.12f) * hy, 0.4f + R() * 0.2f)), Mat.Glow,
                            new Vector3(x + (R() - 0.5f) * 0.2f, 0.95f + (R() * 0.09f + wob) * hy, -0.1f + R() * 0.42f), new Vector3((R() - 0.5f) * 40f, (R() - 0.5f) * 50f, (R() - 0.5f) * 30f));
                    MeshKit.Part(foam, "Curl", MeshKit.Box(new Vector3(0.32f + R() * 0.12f, (0.14f + R() * 0.08f) * hy, 0.2f)), Mat.Glow,
                        new Vector3(x + 0.12f, 0.74f + R() * 0.14f, 0.38f + R() * 0.06f), new Vector3(-20f - R() * 30f, (R() - 0.5f) * 30f, 0f));
                    MeshKit.Part(foam, "Wash", MeshKit.Box(new Vector3(0.5f + R() * 0.3f, 0.07f * hy, 0.5f + R() * 0.4f)), Mat.Glow,
                        new Vector3(x, 0.03f * hy, 0.6f + R() * 0.3f + wob), new Vector3(0f, (R() - 0.5f) * 40f, 0f));
                    if (R() < 0.6f)
                        MeshKit.Part(streaks, "Streak", MeshKit.Box(new Vector3(0.05f + R() * 0.05f, 0.3f + R() * 0.25f, 0.04f)), Mat.Glow,
                            new Vector3(x + (R() - 0.5f) * 0.2f, 0.28f + R() * 0.12f, 0.31f), new Vector3(-8f, 0f, (R() - 0.5f) * 14f));
                }
                Glowing(foam, FoamGlow);
                Glowing(streaks, StreakGlow);
                MeshKit.MergeParts(foam);
                MeshKit.MergeParts(streaks);
            }
            gleam = new GameObject("SurgeGleam").AddComponent<Light>();
            gleam.transform.SetParent(transform, false);
            gleam.transform.localPosition = new Vector3(0f, DungeonDirector.SurgeHeight * 0.7f, 1.6f);
            gleam.type = LightType.Point;
            gleam.color = Gleam;
            gleam.range = Mathf.Clamp(width * 0.45f, 7f, 14f);
            gleam.intensity = 0f;
            gleam.shadows = LightShadows.None;
            body.localScale = new Vector3(1f, 0.01f, 1f);
            body.gameObject.SetActive(false);
        }

        private static void Glowing(Transform group, Color glow)
        {
            foreach (var r in group.GetComponentsInChildren<Renderer>())
            {
                ArtLibrary.SetGlow(r, glow);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private static Mesh Extruded(float w)
        {
            if (Meshes.TryGetValue(w, out var cached) && cached != null) return cached;
            int n = Profile.Length;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int side = 0; side < 2; side++)
                foreach (var p in Profile) verts.Add(new Vector3((side == 0 ? -0.5f : 0.5f) * w, p.y, p.x));
            for (int i = 0; i < n - 1; i++)
            {
                int a = i, b = i + 1, c = n + i, d = n + i + 1;
                tris.AddRange(new[] { a, c, b, b, c, d });
            }
            var centroid = new Vector2(-0.3f, 0.42f);
            for (int side = 0; side < 2; side++)
            {
                int hub = verts.Count;
                verts.Add(new Vector3((side == 0 ? -0.5f : 0.5f) * w, centroid.y, centroid.x));
                for (int i = 0; i < n - 1; i++)
                {
                    int a = side * n + i, b = side * n + i + 1;
                    if (side == 0) tris.AddRange(new[] { hub, b, a });
                    else tris.AddRange(new[] { hub, a, b });
                }
                int first = side * n, last = side * n + n - 1;
                if (side == 0) tris.AddRange(new[] { hub, first, last });
                else tris.AddRange(new[] { hub, last, first });
            }
            var mesh = new Mesh { name = "Surge" + w };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Meshes[w] = mesh;
            return mesh;
        }

        private void Update()
        {
            float t = Time.time - born;
            if (!warned && t >= delay - warn) BeginWarn();
            if (!warned) return;

            if (!rolling)
            {
                float k = Mathf.Clamp01((t - (delay - warn)) / Mathf.Max(0.1f, warn));
                body.localScale = new Vector3(1f, Mathf.Lerp(0.05f, Swell, k) + Mathf.Sin(Time.time * 9f) * 0.02f, 1f);
                gleam.intensity = 0.6f * k;
                if (Time.time >= nextSpray) { nextSpray = Time.time + 0.12f; SprayAlong(0.4f + k * 0.4f, 0.4f); }
                if (t >= delay) BeginRoll();
                return;
            }

            float s = (t - delay) * speed;
            float h = Mathf.Lerp(Swell, 1f, Mathf.Clamp01((t - delay) / RampUp));
            if (s > length - Collapse) h *= Mathf.Clamp01((length - s) / Collapse);
            transform.position = start + dir * s;
            body.localScale = new Vector3(1f, Mathf.Max(0.02f, h + Mathf.Sin(Time.time * 7f) * 0.03f), 1f);
            gleam.intensity = 1.8f * h;

            if (Time.time >= nextSpray) { nextSpray = Time.time + 0.07f; SprayAlong(DungeonDirector.SurgeHeight * h, 1f); GapSpray(h); }
            if (s - trailAt >= TrailStep) { trailAt = s; WetTrail(); }
            if (Time.time >= nextSplash) { nextSplash = Time.time + SplashEvery; SplashNearListener(); }
            ShakeNear();
            if (s >= length && !ended) End();
        }

        private void BeginWarn()
        {
            warned = true;
            body.gameObject.SetActive(true);
            var origin = start - across * (width / 2f) + dir * 0.8f + Vector3.up * 0.02f;
            Telegraph.ShowLine(origin, across, width, 1.6f, warn, this, Telegraph.Harm);
            Telegraph.ShowLine(start + across * gapAt + Vector3.up * 0.02f, dir, length, gap, warn + length / speed, this, Telegraph.Friendly);
            Sfx.Play(Sound.Splash, start + Vector3.up, 1f, 0.5f);
        }

        private void BeginRoll()
        {
            rolling = true;
            Sfx.Play(Sound.Splash, start + Vector3.up * 1.5f, 1f, 0.6f);
            Sfx.Play(Sound.Slam, start + Vector3.up, 0.6f, 0.5f);
            Vfx.Embers(start + Vector3.up * 1.5f, 24, Spray, 7f, 0.08f, 0.9f);
        }

        private Vector3 CrestPoint(float height)
        {
            var (from, to) = spans[Random.Range(0, spans.Count)];
            return transform.position + across * Random.Range(from, to) + Vector3.up * height + dir * 0.2f;
        }

        private void SprayAlong(float height, float strength)
        {
            if (spans.Count == 0) return;
            for (int i = 0; i < 2; i++)
            {
                var at = CrestPoint(height);
                FxSprite.Billboard(FxSprite.AnySmoke, at, (dir * 2.5f + Vector3.up * 2.2f) * strength, 0.7f, 0.5f, 1.5f, Spray, Random.Range(-40f, 40f), 1.6f);
            }
            if (Random.value < 0.4f) Vfx.Embers(CrestPoint(height), 4, Spray, 4f * strength, 0.06f, 0.6f);
        }

        private void GapSpray(float h)
        {
            foreach (float edge in new[] { gapAt - gap / 2f, gapAt + gap / 2f })
            {
                if (edge <= -width / 2f + 0.3f || edge >= width / 2f - 0.3f) continue;
                var at = transform.position + across * edge + Vector3.up * DungeonDirector.SurgeHeight * h * Random.value;
                FxSprite.Billboard(FxSprite.AnySmoke, at, Vector3.up * 3f + dir * 1.5f, 0.6f, 0.4f, 1.2f, Spray, Random.Range(-60f, 60f), 1.4f);
            }
        }

        private void WetTrail()
        {
            foreach (var (from, to) in spans)
                for (int i = 0; i < 2; i++)
                    FxSprite.Decal("dirt_02", transform.position - dir * 0.6f + across * Random.Range(from, to), 1.4f, 2.1f, 5f, Wet);
        }

        private void SplashNearListener()
        {
            var cam = ViewCamera.Current;
            if (cam == null || spans.Count == 0) return;
            float lat = Mathf.Clamp(Vector3.Dot(cam.transform.position - transform.position, across), -width / 2f, width / 2f);
            Sfx.Play(Sound.Splash, transform.position + across * lat + Vector3.up * 1.2f, 0.6f, Random.Range(0.7f, 0.9f));
        }

        private void ShakeNear()
        {
            var local = NetworkPlayer.Local;
            if (local == null) return;
            float d = Mathf.Abs(Vector3.Dot(local.transform.position - transform.position, dir));
            if (d < 3f) local.AddShake(0.12f * (1f - d / 3f) * Time.deltaTime * 10f);
        }

        private void End()
        {
            ended = true;
            Sfx.Play(Sound.Splash, transform.position + Vector3.up, 1f, 0.55f);
            foreach (var (from, to) in spans)
                for (float x = from; x < to; x += 2f)
                    FxSprite.Billboard(FxSprite.AnySmoke, transform.position + across * x + Vector3.up * 0.8f, Vector3.up * 2.5f - dir * 1.5f, 1f, 0.8f, 2.2f, Spray, Random.Range(-40f, 40f), 1.5f);
            Destroy(gameObject, 0.05f);
        }
    }
}
