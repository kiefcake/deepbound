using UnityEngine;

namespace Deepbound.Art
{
    public class CoreHalo : MonoBehaviour
    {
        private const int Shards = 3;

        private readonly Transform[] shards = new Transform[Shards];
        private Transform ring;
        private float height, phase;

        public static void Attach(Transform owner, float height, Color color)
        {
            var go = new GameObject("CoreHalo");
            go.transform.SetParent(owner, false);
            var halo = go.AddComponent<CoreHalo>();
            halo.height = height + 0.3f;
            halo.phase = (owner.GetHashCode() & 0xFF) * 0.1f;
            go.transform.localPosition = Vector3.up * halo.height;

            var ring = MeshKit.Part(go.transform, "Ring", MeshKit.Lathe("coreHalo", new[]
            {
                new Vector2(0.34f, 0f), new Vector2(0.4f, 0.015f), new Vector2(0.34f, 0.03f),
            }, 24, false), Mat.Glow, Vector3.zero);
            ArtLibrary.SetGlow(ring.GetComponent<Renderer>(), color * 1.9f);
            ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            halo.ring = ring.transform;

            for (int i = 0; i < Shards; i++)
            {
                var shard = MeshKit.Part(go.transform, "Shard", MeshKit.Box(new Vector3(0.05f, 0.14f, 0.05f)), Mat.Glow, Vector3.zero);
                ArtLibrary.SetGlow(shard.GetComponent<Renderer>(), color * 2.2f);
                shard.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                halo.shards[i] = shard.transform;
            }
        }

        private void Update()
        {
            float t = Time.time + phase;
            transform.localPosition = Vector3.up * (height + Mathf.Sin(t * 1.6f) * 0.05f);
            ring.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 7f, t * 55f, Mathf.Cos(t * 0.9f) * 7f);
            for (int i = 0; i < Shards; i++)
            {
                float a = t * 1.7f + i * Mathf.PI * 2f / Shards;
                shards[i].localPosition = new Vector3(Mathf.Cos(a) * 0.46f, Mathf.Sin(t * 2.3f + i) * 0.06f, Mathf.Sin(a) * 0.46f);
                shards[i].localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 18f);
            }
        }
    }
}
