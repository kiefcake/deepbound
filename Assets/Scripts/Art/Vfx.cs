using UnityEngine;

namespace Deepbound.Art
{
    public static class Vfx
    {
        private static readonly System.Collections.Generic.Stack<Puff> pool = new System.Collections.Generic.Stack<Puff>();
        private const int PoolCap = 400;

        public static void Recycle(Puff p)
        {
            if (p == null) return;
            if (pool.Count >= PoolCap) { Object.Destroy(p.gameObject); return; }
            p.gameObject.SetActive(false);
            pool.Push(p);
        }

        public static void Prewarm(int count, Vector3 at)
        {
            var made = new System.Collections.Generic.List<Puff>(count);
            for (int i = pool.Count; i < count; i++) made.Add(Spawn(Ball, Mat.Glow, at, Vector3.zero, 0.01f, 0.01f, 0f));
            foreach (var p in made) Recycle(p);
        }

        public static Puff Spawn(Mesh mesh, string mat, Vector3 at, Vector3 velocity, float life, float startScale, float endScale, Color? glow = null, float gravity = 0f, float drag = 1f)
        {
            Puff p = null;
            while (pool.Count > 0 && p == null) p = pool.Pop();
            GameObject go;
            Renderer r;
            if (p != null)
            {
                go = p.gameObject;
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                r = go.GetComponent<Renderer>();
                r.sharedMaterial = ArtLibrary.Get(mat);
                r.SetPropertyBlock(null);
                go.transform.SetPositionAndRotation(at, Quaternion.identity);
                go.SetActive(true);
                p.Restart();
                p.Glowing = false;
                p.Fading = false;
            }
            else
            {
                go = MeshKit.Part(null, "Puff", mesh, mat, at);
                r = go.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                p = go.AddComponent<Puff>();
            }
            p.Velocity = velocity;
            p.Life = life;
            p.StartScale = startScale;
            p.EndScale = endScale;
            p.Gravity = gravity;
            p.Drag = drag;
            if (glow.HasValue)
            {
                p.Glowing = true;
                p.Glow = glow.Value;
                ArtLibrary.SetGlow(r, glow.Value);
            }
            go.transform.localScale = Vector3.one * startScale;
            return p;
        }

        private static Mesh ball, ring, spike, spark, splinter;
        private static Mesh Ball => ball ??= MeshKit.Ball(0.5f, 8, 6);
        private static Mesh SparkMesh => spark ??= MeshKit.Lathe("vfxSpark", new[] { new Vector2(0f, -0.5f), new Vector2(0.36f, 0f), new Vector2(0f, 0.5f) }, 4);
        private static Mesh Splinter => splinter ??= MeshKit.Lathe("vfxSplinter", new[] { new Vector2(0f, -0.55f), new Vector2(0.5f, -0.2f), new Vector2(0.34f, 0.25f), new Vector2(0f, 0.65f) }, 3);
        private static Mesh RingMesh => ring ??= MeshKit.Lathe("vfxRing", new[] { new Vector2(0.92f, 0f), new Vector2(1f, 0.03f), new Vector2(0.92f, 0.06f) }, 32, false);
        private static Mesh Spike => spike ??= MeshKit.Lathe("vfxSpike", new[] { new Vector2(0f, 0f), new Vector2(0.18f, 0.05f), new Vector2(0f, 1f) }, 5);

        public static Puff Spark(Vector3 at, Vector3 velocity, float life, float startScale, float endScale, Color glow, float gravity = 0f, float drag = 1f)
        {
            var p = Spawn(SparkMesh, Mat.Glow, at, velocity, life, startScale, endScale, glow, gravity, drag);
            p.Streak = true;
            p.Stretch(startScale);
            return p;
        }

        public static Puff Chip(string material, Vector3 at, Vector3 velocity, float life, float startScale, float endScale, float gravity, float drag)
        {
            var p = Spawn(Splinter, material, at, velocity, life, startScale, endScale, null, gravity, drag);
            p.transform.rotation = Random.rotation;
            p.Spin = Random.Range(-540f, 540f);
            return p;
        }

        public static void Ring(Vector3 at, float radius, Color color, float life = 0.45f)
        {
            Spawn(RingMesh, Mat.Glow, at + Vector3.up * 0.08f, Vector3.zero, life, radius * 0.15f, radius, color * 2f);

            FxSprite.Decal("circle_05", at, radius * 0.3f, radius * 2.1f, life * 1.2f, new Color(color.r, color.g, color.b, 0.45f));
        }

        public static void HitImpact(Vector3 at, Vector3 toward, float strength, Color spark, string chipMaterial = Mat.Bone)
        {
            strength = Mathf.Clamp01(strength);
            var n = toward - at;
            n.y = 0f;
            n = n.sqrMagnitude > 0.001f ? n.normalized : Vector3.back;
            int sparks = 5 + Mathf.RoundToInt(strength * 9f);
            for (int i = 0; i < sparks; i++)
            {
                var v = (n + Random.insideUnitSphere * 0.7f + Vector3.up * 0.35f).normalized * Random.Range(4f, 9f);
                Spark(at + Random.insideUnitSphere * 0.08f, v, Random.Range(0.15f, 0.3f), 0.04f, 0f, spark * 2.6f, 12f, 3f);
            }
            int chips = 2 + Mathf.RoundToInt(strength * 4f);
            for (int i = 0; i < chips; i++)
            {
                var v = (n + Random.insideUnitSphere * 0.9f + Vector3.up * 0.6f).normalized * Random.Range(2.5f, 5f);
                Chip(chipMaterial, at + Random.insideUnitSphere * 0.1f, v, Random.Range(0.45f, 0.8f), Random.Range(0.035f, 0.06f), 0.02f, 14f, 0.5f);
            }
            Spawn(Ball, Mat.Rubble, at + n * 0.15f, n * 0.6f + Vector3.up * 0.3f, 0.35f, 0.08f, 0.35f + strength * 0.2f, null, -0.2f, 2f);

            FxSprite.Billboard(FxSprite.AnyStar, at + n * 0.1f, Vector3.zero, 0.16f, 0.35f, 0.8f + strength * 0.6f, new Color(spark.r, spark.g, spark.b, 1f), Random.Range(-300f, 300f));
        }

        public static void Embers(Vector3 at, int count, Color color, float speed = 6f, float size = 0.08f, float life = 0.9f)
        {
            for (int i = 0; i < count; i++)
            {
                var v = (Random.insideUnitSphere + Vector3.up * 0.9f).normalized * speed * Random.Range(0.4f, 1.1f);
                Spark(at + Random.insideUnitSphere * 0.3f, v, life * Random.Range(0.6f, 1.2f), size, size * 0.2f, color * 1.7f, 9f, 0.6f);
            }
        }

        public static void Speck(Vector3 at, Color color) =>
            Spark(at, Random.insideUnitSphere * 0.12f + Vector3.down * 0.05f, Random.Range(2f, 3.5f), 0.025f, 0f, color * 0.9f, 0f, 0.2f);

        public static void Mote(Vector3 feet, Color color)
        {
            float a = Random.value * Mathf.PI * 2f;
            var p = feet + new Vector3(Mathf.Cos(a) * Random.Range(0.25f, 0.5f), Random.Range(0.1f, 1.5f), Mathf.Sin(a) * Random.Range(0.25f, 0.5f));
            Spark(p, Vector3.up * Random.Range(0.3f, 0.6f) + Random.insideUnitSphere * 0.12f, Random.Range(1.2f, 2f), 0.06f, 0f, color * 1.7f, -0.1f, 0.4f);
        }

        public static void Dust(Vector3 at, Color color)
        {
            var drift = new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(-0.04f, 0.08f), Random.Range(-0.12f, 0.12f));
            Spark(at, drift, Random.Range(3.5f, 6f), Random.Range(0.018f, 0.032f), 0f, color, 0f, 0.05f);
        }

        public static void Incense(Vector3 at)
        {
            var drift = new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(0.25f, 0.4f), Random.Range(-0.08f, 0.08f));
            var p = Spawn(Ball, Mat.Smoke, at + Random.insideUnitSphere * 0.02f, drift, Random.Range(2.2f, 3f), 0.03f, Random.Range(0.18f, 0.28f), null, -0.05f, 0.5f);
            p.Fading = true;
            p.Fade = new Color(0.82f, 0.8f, 0.74f, 0.32f);
            ArtLibrary.Tint(p.GetComponent<Renderer>(), new Color(p.Fade.r, p.Fade.g, p.Fade.b, 0f));
        }

        public static void Smoke(Vector3 at, int count, float spread = 1f, float life = 2.2f)
        {
            for (int i = 0; i < count * 2; i++)
            {
                var p = at + new Vector3(Random.Range(-spread, spread), Random.Range(0.1f, 0.8f), Random.Range(-spread, spread));
                Chip(Mat.Rubble, p, Random.insideUnitSphere * 1.6f + Vector3.up * Random.Range(1f, 2.4f), life * Random.Range(0.3f, 0.5f), Random.Range(0.04f, 0.08f), 0.02f, 9f, 0.4f);
            }

            int clouds = Mathf.Clamp(count, 2, 6);
            for (int i = 0; i < clouds; i++)
            {
                var p = at + new Vector3(Random.Range(-spread, spread) * 0.6f, Random.Range(0.2f, 0.7f), Random.Range(-spread, spread) * 0.6f);
                FxSprite.Billboard(FxSprite.AnySmoke, p, Vector3.up * Random.Range(0.4f, 0.9f), life * Random.Range(0.7f, 1f), spread * 0.8f + 0.4f, spread * 2f + 1f, new Color(0.22f, 0.2f, 0.22f, 0.5f), Random.Range(-25f, 25f), 0.8f);
            }
        }

        private static readonly string[] FireSprites = { "fire_01", "fire_02", "flame_03" };

        public static void Fireball(Vector3 at, float size, Color color)
        {
            var hot = Color.Lerp(color, Color.white, 0.5f);
            FxSprite.Billboard("flare_01", at, Vector3.up * 0.6f, 0.24f, size * 0.7f, size * 2.3f, new Color(hot.r, hot.g, hot.b, 0.9f), Random.Range(-90f, 90f));
            FxSprite.Billboard("light_01", at, Vector3.zero, 0.3f, size * 0.5f, size * 1.5f, new Color(1f, 0.95f, 0.85f, 0.8f));
            var deep = new Color(color.r * 0.8f, color.g * 0.35f, color.b * 0.2f);
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(Random.Range(-20f, 50f), i * 45f + Random.Range(-15f, 15f), 0f) * Vector3.forward;
                var c = Color.Lerp(color, deep, Random.Range(0.05f, 0.6f));
                FxSprite.Billboard(FireSprites[Random.Range(0, FireSprites.Length)], at + dir * size * 0.2f + Vector3.up * 0.1f, dir * size * 1.5f + Vector3.up * 1.9f,
                    Random.Range(0.45f, 0.7f), size * 0.45f, size * Random.Range(1f, 1.5f), new Color(c.r, c.g, c.b, 0.9f), Random.Range(-140f, 140f), 2.5f);
            }
            Embers(at, 8, color, 4f, 0.05f, 0.6f);
            for (int i = 0; i < 3; i++)
                FxSprite.Billboard(FxSprite.AnySmoke, at + Vector3.up * size * 0.5f + Random.insideUnitSphere * size * 0.3f, Vector3.up * 1.2f + Random.insideUnitSphere * 0.5f,
                    1.6f, size * 0.6f, size * 1.8f, new Color(0.12f, 0.1f, 0.09f, 0.55f), Random.Range(-30f, 30f), 1f);
        }

        public static void IceSpikes(Vector3 at, float radius, int count = 14, Color? tint = null)
        {
            var ice = tint ?? new Color(0.5f, 0.85f, 1f);
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count + Random.Range(-0.15f, 0.15f);
                float r = radius * Random.Range(0.45f, 0.95f);
                var p = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                var s = Spawn(Spike, Mat.Glow, p, Vector3.zero, 0.9f, Random.Range(0.6f, 1.1f), 0.05f, ice * 1.4f);
                s.transform.rotation = Quaternion.LookRotation(Vector3.up, -new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))) * Quaternion.Euler(90f + Random.Range(-10f, 25f), 0f, 0f);
            }
        }

        public static Vector3 Floor(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 0.9f, Vector3.down, 4f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            if (hits.Length == 0) return p;
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            RaycastHit? best = null;
            foreach (var h in hits)
            {
                if (h.normal.y < 0.55f || h.collider.GetComponentInParent<Combat.Health>() != null) continue;
                var root = h.collider.transform.root;
                if (h.collider.name.Contains("Structure") || root.name.Contains("Structure") || h.collider.transform.parent != null && h.collider.transform.parent.name.Contains("Structure")) return h.point;
                if (best == null) best = h;
            }
            return best.HasValue ? best.Value.point : p;
        }

        public static Vector3 Settle(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 0.5f, Vector3.down, 30f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            if (hits.Length == 0) return p;
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            RaycastHit? lowest = null;
            foreach (var h in hits)
            {
                if (h.normal.y < 0.55f || h.collider.GetComponentInParent<Combat.Health>() != null) continue;
                if (h.collider.name.Contains("Structure") || h.collider.transform.root.name.Contains("Structure")) return h.point;
                lowest = h;
            }
            return lowest.HasValue ? lowest.Value.point : p;
        }

        public static Vector3 Ground(Vector3 p) =>
            Physics.Raycast(p + Vector3.up * 0.2f, Vector3.down, out var hit, 4f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? hit.point : p;

        public static void AbilityFlash(Vector3 at, Color color, float intensity, float range, float life) =>
            Flash(at, color, intensity * 0.45f, range * 0.8f, life, 0.45f);

        public static void Flash(Vector3 at, Color color, float intensity, float range, float life) => Flash(at, color, intensity, range, life, 1f);

        public static void Flash(Vector3 at, Color color, float intensity, float range, float life, float flareScale)
        {
            if (UI.Settings.ReduceFlashing) intensity *= 0.35f;
            var go = new GameObject("VfxFlash");
            go.transform.position = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            go.AddComponent<FadeLight>().Life = life;

            float flare = Mathf.Clamp(range * 0.26f, 0.6f, 3.5f) * (UI.Settings.ReduceFlashing ? 0.6f : 1f) * Mathf.Lerp(0.7f, 1f, flareScale);
            FxSprite.Billboard("flare_01", at, Vector3.zero, life * 0.7f, flare * 0.6f, flare, new Color(color.r, color.g, color.b, (UI.Settings.ReduceFlashing ? 0.4f : 0.95f) * flareScale), Random.Range(-40f, 40f));
        }
    }
}
