using Deepbound.Art;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class EmberPatchFx : MonoBehaviour
    {
        private float radius, life, born, nextEmber;
        private Light glow;
        private static readonly Color Fire = new Color(1f, 0.45f, 0.12f);

        public void Init(float r, float seconds)
        {
            radius = r; life = seconds; born = Time.time;
            Vfx.Ring(transform.position, r, Fire, 0.35f);
            var rng = new System.Random(GetInstanceID());
            for (int i = 0; i < 7; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = (float)rng.NextDouble() * r * 0.8f;
                var coal = MeshKit.Part(transform, "Coal", MeshKit.Ball(0.07f + (float)rng.NextDouble() * 0.05f, 6, 4), Mat.Glow, new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d), default, new Vector3(1f, 0.45f, 1f));
                ArtLibrary.SetGlow(coal.GetComponent<Renderer>(), Fire * (0.9f + (float)rng.NextDouble() * 0.6f));
                coal.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            glow = new GameObject("EmberLight").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.up * 0.5f;
            glow.type = LightType.Point; glow.color = Fire; glow.range = r * 2.6f; glow.intensity = 1.1f; glow.shadows = LightShadows.None;
        }

        private void Update()
        {
            float k = (Time.time - born) / Mathf.Max(0.01f, life);
            if (k >= 1f) { Destroy(gameObject); return; }
            float fade = Mathf.Clamp01((1f - k) * 4f);
            if (glow != null) glow.intensity = (1f + 0.25f * Mathf.Sin(Time.time * 11f)) * fade;
            transform.localScale = Vector3.one * (0.6f + 0.4f * Mathf.Clamp01(k * 8f)) * Mathf.Lerp(1f, 0.6f, Mathf.Clamp01((k - 0.75f) * 4f));
            if (Time.time >= nextEmber)
            {
                nextEmber = Time.time + 0.18f;
                var p = transform.position + new Vector3(Random.Range(-radius, radius) * 0.7f, 0.1f, Random.Range(-radius, radius) * 0.7f);
                Vfx.Embers(p, 2, Fire, 1.6f, 0.05f, 0.8f);
            }
        }
    }
}
