using UnityEngine;

namespace Deepbound.Art
{
    public class BossWindup : MonoBehaviour
    {
        private const float GlareAhead = 1.4f, GlarePeak = 1.4f;

        private Transform body;
        private Vector3 baseScale;
        private float start, end = -1f, releaseAt = -1f, strength = 1f;
        private Color color = new Color(1f, 0.4f, 0.2f);
        private Light glare;
        private float height = 2f, nextEmber;

        public static BossWindup For(GameObject boss, HumanoidRig rig, float height)
        {
            var w = boss.GetComponent<BossWindup>();
            if (w == null) w = boss.AddComponent<BossWindup>();
            if (rig != null && w.body != rig.transform)
            {
                w.body = rig.transform;
                w.baseScale = rig.transform.localScale;
                w.color = Combat.Arrows.HostileRed;
            }
            w.height = height;
            return w;
        }

        public void Anticipate(float seconds, float k)
        {
            start = Time.time;
            end = Time.time + Mathf.Max(0.15f, seconds);
            strength = Mathf.Clamp(k, 0.2f, 1.5f);
            if (glare == null)
            {
                glare = new GameObject("WindupGlare").AddComponent<Light>();
                glare.transform.SetParent(transform, false);
                glare.type = LightType.Point;
                glare.shadows = LightShadows.None;
                glare.range = 6f;
                glare.color = color;
            }
            // Ahead of the body and low: a light inside the chest would only reach faces turned away from it.
            glare.transform.localPosition = new Vector3(0f, height * 0.3f, GlareAhead);
        }

        public void Release()
        {
            end = -1f;
            releaseAt = Time.time;
            var at = transform.position;
            Vfx.Ring(at + Vector3.up * 0.06f, 2.2f + height * 0.4f, new Color(0.55f, 0.5f, 0.45f), 0.4f);
            Vfx.Embers(at + Vector3.up * 0.3f, 12, new Color(0.6f, 0.55f, 0.48f), 5f, 0.07f, 0.6f);
        }

        private void Update()
        {
            float squash = 0f, stretch = 0f, glow = 0f;
            if (end > 0f)
            {
                float t = Mathf.Clamp01((Time.time - start) / Mathf.Max(0.01f, end - start));

                float e = t * t;
                squash = e * 0.07f * strength;
                glow = e;
                if (Time.time >= nextEmber)
                {
                    nextEmber = Time.time + Mathf.Lerp(0.14f, 0.04f, e);

                    var dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                    Vfx.Mote(transform.position + dir * Random.Range(1.5f, 3.2f) + Vector3.up * Random.Range(0.2f, height), color);
                }
                if (t >= 1f) Release();
            }
            if (releaseAt > 0f)
            {
                float r = (Time.time - releaseAt) / 0.28f;
                if (r >= 1f) releaseAt = -1f;
                else stretch = Mathf.Sin(r * Mathf.PI) * 0.06f * strength;
            }
            if (body != null)
                body.localScale = new Vector3(baseScale.x * (1f + squash * 0.6f - stretch * 0.4f), baseScale.y * (1f - squash + stretch), baseScale.z * (1f + squash * 0.6f - stretch * 0.4f));
            if (glare != null)
            {
                glare.enabled = glow > 0.01f;
                glare.intensity = glow * GlarePeak * strength;
            }
        }
    }
}
