using UnityEngine;

namespace Deepbound.Art
{
    public class SmokeCloud : MonoBehaviour
    {
        public const int Puffs = 38;
        public const float SpriteScale = 2.1f, GrowSeconds = 0.35f, FadeSeconds = 1.2f, NearFade = 2.2f, NearClip = 0.6f, DriftSpeed = 2.5f;
        private static readonly string[] Sprites = { "smoke_01", "smoke_04", "smoke_07", "smoke_10" };

        private Transform[] puffs;
        private Vector3[] home;
        private float[] phase, size, spin;
        private float age, life;

        public Vector3? DriftTo;

        public static SmokeCloud Spawn(Vector3 at, float radius, float seconds, Color? tint = null)
        {
            at = Vfx.Floor(at);
            var go = new GameObject("SmokeCloud");
            go.transform.position = at;
            var c = go.AddComponent<SmokeCloud>();
            c.life = seconds;
            c.puffs = new Transform[Puffs];
            c.home = new Vector3[Puffs];
            c.phase = new float[Puffs];
            c.size = new float[Puffs];
            c.spin = new float[Puffs];
            for (int i = 0; i < Puffs; i++)
            {
                float r = Mathf.Sqrt(Random.value) * radius;
                float a = Random.value * Mathf.PI * 2f;
                float edge = r / radius;
                c.home[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(1.3f, 0.45f, edge) + Random.Range(-0.25f, 0.55f), Mathf.Sin(a) * r);
                c.size[i] = Mathf.Lerp(1.6f, 0.9f, edge) * Random.Range(0.75f, 1.25f) * SpriteScale;
                c.phase[i] = Random.value * 10f;
                c.spin[i] = Random.Range(-25f, 25f);
                var puff = MeshKit.Part(go.transform, "Smoke", FxSprite.QuadMesh, "Fx_" + Sprites[Random.Range(0, Sprites.Length)], c.home[i]);
                var rend = puff.GetComponent<Renderer>();
                float shade = Random.Range(0.26f, 0.4f);
                var col = tint.HasValue ? tint.Value * Random.Range(0.75f, 1.1f) : new Color(shade, shade * 0.9f, shade * 1.15f);
                ArtLibrary.Tint(rend, new Color(col.r, col.g, col.b, Random.Range(0.4f, 0.62f) * (tint.HasValue ? 0.8f : 1f)));
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                puff.transform.localScale = Vector3.zero;
                c.puffs[i] = puff.transform;
            }
            Destroy(go, seconds + FadeSeconds);
            return c;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (DriftTo.HasValue) transform.position = Vector3.MoveTowards(transform.position, DriftTo.Value, Time.deltaTime * DriftSpeed);
            var lp = Player.NetworkPlayer.Local;
            var cam = lp != null && lp.Camera != null ? lp.Camera.transform : (ViewCamera.Current != null ? ViewCamera.Current.transform : null);

            float grow = Mathf.Clamp01(age / GrowSeconds);
            float fade = Mathf.Clamp01((life + 1f - age) / FadeSeconds);
            float k = grow * fade;
            for (int i = 0; i < puffs.Length; i++)
            {
                float t = Time.time * 0.6f + phase[i];
                var churn = new Vector3(Mathf.Sin(t) * 0.35f, Mathf.Sin(t * 0.7f) * 0.2f + (age > life ? (age - life) * 0.8f : 0f), Mathf.Cos(t * 0.9f) * 0.35f);
                var p = puffs[i];
                p.localPosition = home[i] * (0.6f + 0.4f * grow) + churn;
                float s = size[i] * k * (0.9f + 0.15f * Mathf.Sin(t * 1.3f));
                if (cam != null)
                {
                    float d = Vector3.Distance(cam.position, p.position);
                    if (d < NearFade) s *= Mathf.Clamp01((d - NearClip) / (NearFade - NearClip));
                    p.rotation = Quaternion.LookRotation(p.position - cam.position) * Quaternion.Euler(0f, 0f, phase[i] * 36f + spin[i] * age);
                }
                p.localScale = Vector3.one * s;
            }
        }
    }
}
