using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public class SeizeTether : MonoBehaviour
    {
        private const int Strands = 9;
        private static readonly Dictionary<Transform, SeizeTether> On = new Dictionary<Transform, SeizeTether>();
        private static readonly Color Sinew = new Color(0.05f, 0.03f, 0.05f);

        private Transform victim, seizer;
        private readonly Transform[] links = new Transform[Strands];
        private Transform pressure;
        private float born;

        public static void Attach(Transform victim, Transform seizer, bool pin)
        {
            Detach(victim);
            var go = new GameObject("SeizeTether");
            var t = go.AddComponent<SeizeTether>();
            t.victim = victim;
            t.seizer = seizer;
            t.born = Time.time;
            for (int i = 0; i < Strands; i++)
            {
                var link = MeshKit.Part(go.transform, "Strand", MeshKit.Box(new Vector3(0.14f, 0.14f, 0.3f)), Mat.Cloth, Vector3.zero);
                ArtLibrary.Tint(link.GetComponent<Renderer>(), Sinew);
                var core = MeshKit.Part(link.transform, "Core", MeshKit.Box(new Vector3(0.05f, 0.05f, 0.34f)), Mat.Glow, Vector3.zero);
                ArtLibrary.SetGlow(core.GetComponent<Renderer>(), new Color(0.9f, 0.12f, 0.08f) * 1.1f);
                core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                link.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t.links[i] = link.transform;
            }
            if (pin)
            {
                var ring = MeshKit.Part(go.transform, "Pressure", MeshKit.Lathe("pinRing", new[] { new Vector2(0.45f, 0f), new Vector2(0.7f, 0.02f), new Vector2(0.45f, 0.04f) }, 20, false), Mat.Glow, Vector3.zero);
                ArtLibrary.SetGlow(ring.GetComponent<Renderer>(), new Color(0.55f, 0.08f, 0.06f) * 1.2f);
                ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t.pressure = ring.transform;
            }
            On[victim] = t;
        }

        public static void Detach(Transform victim)
        {
            if (victim == null) return;
            if (On.TryGetValue(victim, out var t) && t != null) Destroy(t.gameObject);
            On.Remove(victim);
        }

        private void Update()
        {
            if (victim == null || seizer == null) { Destroy(gameObject); return; }
            var from = seizer.position + Vector3.up * 1.05f;
            var to = victim.position + Vector3.up * 0.95f;
            var span = to - from;
            float length = span.magnitude;
            var rot = Quaternion.LookRotation(length > 0.01f ? span : Vector3.forward);
            float writhe = Time.time * 7f;
            for (int i = 0; i < Strands; i++)
            {
                float u = (i + 0.5f) / Strands;
                var p = Vector3.Lerp(from, to, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * -0.12f
                    + rot * new Vector3(Mathf.Sin(writhe + i * 1.3f), Mathf.Cos(writhe * 0.8f + i), 0f) * 0.05f;
                links[i].position = p;
                links[i].rotation = rot;
                links[i].localScale = new Vector3(1f, 1f, Mathf.Max(0.4f, length / Strands / 0.3f * 1.15f));
            }
            if (pressure != null)
            {
                pressure.position = victim.position + Vector3.up * 0.04f;
                float beat = 1f + 0.08f * Mathf.Sin((Time.time - born) * 6f);
                pressure.localScale = new Vector3(beat, 1f, beat);
            }
        }

        private void OnDestroy()
        {
            if (victim != null && On.TryGetValue(victim, out var t) && t == this) On.Remove(victim);
        }
    }
}
