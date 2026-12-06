using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class JudgingLight : MonoBehaviour
    {
        private const float FadeOut = 0.6f, Follow = 10f;
        private static readonly Color Gold = new Color(1f, 0.88f, 0.62f);
        private static readonly Color TellTint = new Color(1f, 0.85f, 0.4f, 0.24f);
        private static readonly Color Rose = new Color(0.95f, 0.45f, 0.38f);
        private static readonly Color Azure = new Color(0.45f, 0.6f, 1f);
        private static readonly float[] HazeAlpha = { 0.035f, 0.05f, 0.075f };
        private static readonly Dictionary<byte, JudgingLight> Live = new Dictionary<byte, JudgingLight>();

        private byte id;
        private float radius, warn, life, height, born, nextSear;
        private Vector3 goal;
        private Renderer[] haze;
        private Renderer pool, roseA, roseB, rim;
        private Transform roseSpinA, roseSpinB;
        private Light spot;

        public static void Spawn(Transform parent, byte id, Vector3 at, float radius, float warn, float life, float ceiling)
        {
            if (Application.isBatchMode || parent == null) return;
            if (Live.TryGetValue(id, out var old) && old != null) Destroy(old.gameObject);
            var go = new GameObject("JudgingLight");
            go.transform.SetParent(parent, true);
            var j = go.AddComponent<JudgingLight>();
            j.id = id;
            j.radius = radius;
            j.warn = warn;
            j.life = life;
            j.born = Time.time;
            j.goal = Vfx.Floor(at);
            j.height = Mathf.Max(5f, ceiling - j.goal.y);
            go.transform.position = j.goal;
            Live[id] = j;
            j.Build();
        }

        public static void MoveTo(byte id, Vector3 at)
        {
            if (Live.TryGetValue(id, out var j) && j != null) j.goal = Vfx.Floor(at);
        }

        private void OnEnable() => DungeonDirector.ArenaShiftsEnded += EndNow;
        private void OnDisable() => DungeonDirector.ArenaShiftsEnded -= EndNow;
        private void EndNow() => life = Mathf.Min(life, Time.time - born - warn + FadeOut);

        private void OnDestroy()
        {
            if (Live.TryGetValue(id, out var j) && j == this) Live.Remove(id);
        }

        private void Build()
        {
            Telegraph.Show(goal + Vector3.up * 0.02f, radius, warn, this, TellTint);
            var unit = MeshKit.Lathe("shaftUnit", new[] { new Vector2(1f, 0f), new Vector2(0.92f, 0.5f), new Vector2(0.6f, 1f) }, 16, false);
            haze = new Renderer[3];
            for (int i = 0; i < 3; i++)
            {
                float k = 1f - i * 0.25f;
                var part = MeshKit.Part(transform, "Haze", unit, Mat.Smoke, Vector3.zero, Vector3.zero, new Vector3(radius * k, height, radius * k));
                haze[i] = part.GetComponent<Renderer>();
                haze[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            pool = Flat("Pool", "Fx_circle_05", radius * 2.4f, 0.03f);
            roseSpinA = MeshKit.Pivot(transform, "RoseA", Vector3.zero);
            roseSpinB = MeshKit.Pivot(transform, "RoseB", Vector3.zero);
            roseA = Flat("Rose", "Fx_magic_03", radius * 2f, 0.035f, roseSpinA);
            roseB = Flat("Rose", "Fx_magic_05", radius * 1.6f, 0.04f, roseSpinB);
            var ring = MeshKit.Part(transform, "Rim", Shapes.Hoop(0.07f), Mat.Glow, Vector3.up * 0.045f, Vector3.zero, new Vector3(radius, 1f, radius));
            rim = ring.GetComponent<Renderer>();
            rim.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            spot = new GameObject("JudgingSpot").AddComponent<Light>();
            spot.transform.SetParent(transform, false);
            spot.transform.localPosition = Vector3.up * (height - 0.2f);
            spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            spot.type = LightType.Spot;
            spot.spotAngle = Mathf.Clamp(2f * Mathf.Atan(radius * 1.3f / height) * Mathf.Rad2Deg, 12f, 60f);
            spot.innerSpotAngle = spot.spotAngle * 0.6f;
            spot.range = height + 3f;
            spot.color = Gold;
            spot.shadows = LightShadows.None;
            gameObject.AddComponent<ShaftMotes>().Init(radius, height, Gold);

            Apply(0f);
            Sfx.Play(Sound.Toll, transform.position + Vector3.up * height * 0.6f, 0.35f, 1.6f);
            Sfx.Play(Sound.Whisper, transform.position + Vector3.up * 2f, 0.5f, 1.3f);
        }

        private Renderer Flat(string name, string material, float size, float lift, Transform parent = null)
        {
            var part = MeshKit.Part(parent != null ? parent : transform, name, FxSprite.QuadMesh, material, Vector3.up * lift, new Vector3(90f, 0f, 0f), Vector3.one * size);
            var r = part.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        private void Apply(float k)
        {
            for (int i = 0; i < haze.Length; i++) ArtLibrary.Tint(haze[i], new Color(Gold.r, Gold.g, Gold.b, HazeAlpha[i] * k));
            ArtLibrary.Tint(pool, new Color(Gold.r, Gold.g, Gold.b, 0.75f * k));
            ArtLibrary.Tint(roseA, new Color(Rose.r, Rose.g, Rose.b, 0.55f * k));
            ArtLibrary.Tint(roseB, new Color(Azure.r, Azure.g, Azure.b, 0.45f * k));
            ArtLibrary.SetGlow(rim, Gold * 1.3f * k);
            spot.intensity = 11f * k;
        }

        private void Update()
        {
            float t = Time.time - born;
            float k = t < warn ? Mathf.Lerp(0.2f, 0.6f, t / warn) : Mathf.Clamp01((warn + life - t) / FadeOut);
            Apply(k * (0.92f + 0.08f * Mathf.Sin(Time.time * 7f)));
            roseSpinA.localRotation = Quaternion.Euler(0f, Time.time * 14f, 0f);
            roseSpinB.localRotation = Quaternion.Euler(0f, -Time.time * 21f, 0f);
            if (t >= warn) transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-Follow * Time.deltaTime));
            if (t >= warn && Time.time >= nextSear) Sear();
            if (t >= warn + life) Destroy(gameObject);
        }

        private void Sear()
        {
            nextSear = Time.time + 0.25f;
            var local = NetworkPlayer.Local;
            if (local == null) return;
            var d = local.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude > radius) return;
            Vfx.Embers(local.transform.position + Vector3.up * 0.2f, 5, Gold, 3f, 0.05f, 0.7f);
            Sfx.Play(Sound.Fire, local.transform.position + Vector3.up, 0.25f, 1.6f);
        }
    }
}
