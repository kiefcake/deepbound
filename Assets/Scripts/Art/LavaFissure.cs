using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class LavaFissure : MonoBehaviour
    {
        private const float Step = 0.85f, Erupt = 0.8f, Cool = 2f, Spread = 0.6f, MeltGlow = 0.7f, CoreGlow = 1.5f;
        private static readonly Color Heat = new Color(1f, 0.36f, 0.06f);
        private static readonly Color Crust = new Color(0.1f, 0.06f, 0.04f);
        private static readonly Color Ember = new Color(1f, 0.55f, 0.2f);

        private Vector3 start, dir;
        private float length, width, warn, linger, born, nextEmber, nextFire;
        private Transform crack, seam;
        private readonly List<Renderer> crackGlow = new List<Renderer>();
        private readonly List<Renderer> meltGlow = new List<Renderer>();
        private readonly List<Renderer> coreGlow = new List<Renderer>();
        private readonly List<Vector3> points = new List<Vector3>();
        private Light heat;
        private bool erupted, ending;

        public static void Spawn(Transform parent, Vector3 start, Vector3 dir, float length, float width, float warn, float linger)
        {
            if (Application.isBatchMode || parent == null) return;
            var go = new GameObject("LavaFissure");
            go.transform.SetParent(parent, true);
            var f = go.AddComponent<LavaFissure>();
            f.start = start;
            f.dir = dir.normalized;
            f.length = length;
            f.width = width;
            f.warn = warn;
            f.linger = linger;
            f.born = Time.time;
            go.transform.SetPositionAndRotation(Vfx.Floor(start + f.dir * (length / 2f)), Quaternion.LookRotation(f.dir));
            f.Build();
        }

        private void OnEnable() => DungeonDirector.ArenaShiftsEnded += CoolNow;
        private void OnDisable() => DungeonDirector.ArenaShiftsEnded -= CoolNow;
        private void CoolNow()
        {
            Telegraph.Cancel(this);
            linger = Mathf.Min(linger, Time.time - born - warn + Cool);
            if (!erupted) Destroy(gameObject);
        }

        private void Build()
        {
            Telegraph.ShowLine(start + Vector3.up * 0.02f, dir, length, width, warn, this, Telegraph.Harm);
            var rng = new System.Random(GetInstanceID());
            float R() => (float)rng.NextDouble();

            var prev = new Vector3(0f, 0f, -length / 2f);
            points.Add(prev);
            for (float z = -length / 2f + Step; z <= length / 2f + 0.01f; z += Step)
            {
                var next = new Vector3((R() - 0.5f) * width * 0.45f, 0f, Mathf.Min(z, length / 2f));
                points.Add(next);
            }

            crack = MeshKit.Pivot(transform, "FissureCrack", Vector3.up * 0.015f);
            seam = MeshKit.Pivot(transform, "FissureSeam", Vector3.up * 0.01f);
            var melt = MeshKit.Pivot(seam, "Melt", Vector3.zero);
            var core = MeshKit.Pivot(seam, "Core", Vector3.up * 0.012f);
            var crust = MeshKit.Pivot(seam, "Crust", Vector3.zero);
            for (int i = 1; i < points.Count; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                var mid = (a + b) / 2f;
                float len = Vector3.Distance(a, b) + 0.08f;
                var rot = Quaternion.LookRotation(b - a).eulerAngles;
                MeshKit.Part(crack, "Crack", MeshKit.Box(new Vector3(0.1f, 0.02f, len)), Mat.Glow, mid, rot);
                if (R() < 0.45f)
                {
                    float side = R() < 0.5f ? -1f : 1f;
                    MeshKit.Part(crack, "Branch", MeshKit.Box(new Vector3(0.05f, 0.02f, 0.45f + R() * 0.5f)), Mat.Glow, mid + new Vector3(side * 0.25f, 0f, 0f), rot + new Vector3(0f, side * (35f + R() * 30f), 0f));
                }
                var across = Quaternion.Euler(rot) * Vector3.right;
                MeshKit.Part(melt, "Melt", MeshKit.Box(new Vector3(width * 0.42f, 0.03f, len)), Mat.Glow, mid, rot);
                MeshKit.Part(core, "Core", MeshKit.Box(new Vector3(width * 0.08f + R() * 0.06f, 0.03f, len * 0.92f)), Mat.Glow, mid + across * (R() - 0.5f) * width * 0.1f, rot);
                if (R() < 0.55f)
                {
                    var island = MeshKit.Part(crust, "Island", MeshKit.Box(new Vector3(width * (0.12f + R() * 0.12f), 0.05f, len * (0.25f + R() * 0.3f))), Mat.Rubble,
                        mid + across * (R() - 0.5f) * width * 0.22f + Vector3.up * 0.03f, rot + new Vector3(0f, (R() - 0.5f) * 40f, 0f));
                    ArtLibrary.Tint(island.GetComponent<Renderer>(), Crust * (0.6f + R() * 0.3f));
                }
                foreach (float side in new[] { -1f, 1f })
                {
                    var lip = MeshKit.Part(crust, "Lip", MeshKit.Box(new Vector3(0.22f + R() * 0.12f, 0.1f + R() * 0.06f, len * (0.8f + R() * 0.3f))), Mat.Rubble,
                        mid + across * side * (width * 0.21f + 0.1f) + Vector3.up * 0.03f, rot + new Vector3(0f, (R() - 0.5f) * 12f, side * 10f));
                    ArtLibrary.Tint(lip.GetComponent<Renderer>(), Crust * (0.8f + R() * 0.4f));
                }
            }
            foreach (var r in crack.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var r in seam.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var r in crack.GetComponentsInChildren<Renderer>()) ArtLibrary.SetGlow(r, Heat * 0.2f);
            foreach (var r in melt.GetComponentsInChildren<Renderer>()) ArtLibrary.SetGlow(r, Heat * MeltGlow);
            foreach (var r in core.GetComponentsInChildren<Renderer>()) ArtLibrary.SetGlow(r, Heat * CoreGlow);
            MeshKit.MergeParts(crack);
            MeshKit.MergeParts(melt);
            MeshKit.MergeParts(core);
            MeshKit.MergeParts(crust);
            crackGlow.AddRange(crack.GetComponentsInChildren<Renderer>());
            meltGlow.AddRange(melt.GetComponentsInChildren<Renderer>());
            coreGlow.AddRange(core.GetComponentsInChildren<Renderer>());
            crack.localScale = new Vector3(1f, 1f, 0.01f);
            seam.gameObject.SetActive(false);

            heat = new GameObject("FissureLight").AddComponent<Light>();
            heat.transform.SetParent(transform, false);
            heat.transform.localPosition = Vector3.up * 0.9f;
            heat.type = LightType.Point;
            heat.color = Heat;
            heat.range = Mathf.Min(14f, length * 0.6f + 3f);
            heat.intensity = 0f;
            heat.shadows = LightShadows.None;

            Sfx.Play(Sound.Slam, transform.position, 0.7f, 0.45f);
            Sfx.Play(Sound.Fire, transform.position, 0.4f, 0.6f);
        }

        private Vector3 PointWorld(int i) => transform.TransformPoint(points[i]);

        private void Update()
        {
            float t = Time.time - born;
            if (!erupted)
            {
                float k = Mathf.Clamp01(t / (warn * Spread));
                crack.localScale = new Vector3(1f, 1f, Mathf.Max(0.01f, k));
                float glow = Mathf.Lerp(0.2f, 1.4f, t / warn) * (0.85f + 0.15f * Mathf.Sin(Time.time * 18f));
                foreach (var r in crackGlow) ArtLibrary.SetGlow(r, Heat * glow);
                heat.intensity = Mathf.Lerp(0f, 1.6f, t / warn);
                if (Time.time >= nextEmber)
                {
                    nextEmber = Time.time + 0.09f;
                    var at = PointWorld(Random.Range(0, points.Count)) + Vector3.up * 0.1f;
                    if ((at - transform.position).magnitude < length / 2f * k + 0.3f)
                        FxSprite.Billboard(FxSprite.AnySmoke, at, Vector3.up * 1.6f, 1.1f, 0.3f, 0.9f, new Color(0.22f, 0.16f, 0.13f, 0.5f), Random.Range(-30f, 30f), 0.8f);
                }
                if (t >= warn) Eruption();
                return;
            }

            float since = t - warn;
            if (since < Erupt && Time.time >= nextFire)
            {
                nextFire = Time.time + 0.05f;
                for (int n = 0; n < 3; n++)
                {
                    var at = PointWorld(Random.Range(0, points.Count));
                    FxSprite.Billboard(Random.value < 0.5f ? "fire_01" : "flame_03", at + Vector3.up * 0.3f, Vector3.up * Random.Range(6f, 9f), 0.45f, 0.9f, 1.8f, new Color(1f, 0.6f, 0.25f, 0.9f), Random.Range(-60f, 60f), 1.2f);
                }
            }
            float left = linger - since;
            float cool = Mathf.Clamp01(left / Cool);
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 3f + 1f);
            float flare = 0.75f + 0.25f * Mathf.Sin(Time.time * 5.3f);
            foreach (var r in meltGlow) ArtLibrary.SetGlow(r, Heat * MeltGlow * pulse * cool);
            foreach (var r in coreGlow) ArtLibrary.SetGlow(r, Heat * CoreGlow * flare * Mathf.Sqrt(cool));
            heat.intensity = Mathf.Lerp(0f, since < Erupt ? 4f : 1.8f, cool) * pulse;
            if (Time.time >= nextEmber && cool > 0.2f)
            {
                nextEmber = Time.time + 0.18f;
                var at = PointWorld(Random.Range(0, points.Count)) + Vector3.up * 0.1f;
                Vfx.Embers(at, 2, Ember, 2.5f, 0.05f, 1.1f);
                if (Random.value < 0.3f) Sfx.Play(Sound.Fire, at, 0.25f, Random.Range(0.6f, 0.9f));
            }
            if (left <= 0f && !ending)
            {
                ending = true;
                Vfx.Smoke(transform.position, 4, length * 0.3f, 1.8f);
                Destroy(gameObject, 0.1f);
            }
        }

        private void Eruption()
        {
            erupted = true;
            crack.gameObject.SetActive(false);
            seam.gameObject.SetActive(true);
            Sfx.Play(Sound.Fire, transform.position + Vector3.up, 1f, 0.55f);
            Sfx.Play(Sound.Slam, transform.position, 0.9f, 0.6f);
            for (int i = 0; i < points.Count; i += 3) Vfx.Embers(PointWorld(i) + Vector3.up * 0.2f, 8, Ember, 8f, 0.08f, 1f);
            Vfx.Flash(transform.position + Vector3.up * 1.2f, Heat, 3f, length * 0.6f + 4f, 0.5f);
            var local = NetworkPlayer.Local;
            if (local == null) return;
            float d = Mathf.Abs(Vector3.Dot(local.transform.position - transform.position, Vector3.Cross(Vector3.up, dir)));
            if (d < 8f) local.AddShake(0.35f * (1f - d / 8f));
        }
    }
}
