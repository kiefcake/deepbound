using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public class HookChain : MonoBehaviour
    {
        private const int Links = 26;
        private static readonly Dictionary<Transform, HookChain> On = new Dictionary<Transform, HookChain>();
        private static readonly Color Iron = new Color(0.17f, 0.15f, 0.14f);

        private Transform from, to, hook;
        private float born, throwSeconds;
        private readonly Transform[] links = new Transform[Links];

        public static void Attach(Transform from, Transform to, float throwSeconds)
        {
            Detach(from);
            var go = new GameObject("HookChain");
            var chain = go.AddComponent<HookChain>();
            chain.from = from;
            chain.to = to;
            chain.born = Time.time;
            chain.throwSeconds = Mathf.Max(0.05f, throwSeconds);
            for (int i = 0; i < Links; i++)
            {
                var link = MeshKit.Part(go.transform, "Link", MeshKit.Box(i % 2 == 0 ? new Vector3(0.15f, 0.07f, 0.24f) : new Vector3(0.07f, 0.15f, 0.24f)), Mat.Steel, Vector3.zero);
                ArtLibrary.Tint(link.GetComponent<Renderer>(), Iron);
                var core = MeshKit.Part(link.transform, "Core", MeshKit.Box(new Vector3(0.05f, 0.05f, 0.27f)), Mat.Glow, Vector3.zero);
                ArtLibrary.SetGlow(core.GetComponent<Renderer>(), new Color(1f, 0.2f, 0.08f) * 1.3f);
                core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                chain.links[i] = link.transform;
            }
            var barb = MeshKit.Part(go.transform, "Barb", MeshKit.Lathe("chainBarb", new[] { new Vector2(0.07f, 0f), new Vector2(0.04f, 0.14f), new Vector2(0f, 0.34f) }, 5), Mat.Steel, Vector3.zero);
            ArtLibrary.Tint(barb.GetComponent<Renderer>(), Iron * 1.3f);
            chain.hook = barb.transform;
            On[from] = chain;
        }

        public static void Detach(Transform from)
        {
            if (from == null) return;
            if (On.TryGetValue(from, out var chain) && chain != null) Destroy(chain.gameObject);
            On.Remove(from);
        }

        public static Vector3 Mid(Transform from, Transform to) => (Origin(from) + Anchor(to)) * 0.5f;

        private static Vector3 Origin(Transform t) => t.position + Vector3.up * 1.3f;

        private static Vector3 Anchor(Transform t) => t.position + Vector3.up * 1f;

        private void Update()
        {
            if (from == null || to == null) { Destroy(gameObject); return; }
            var start = Origin(from);
            var end = Anchor(to);
            float reach = Mathf.Clamp01((Time.time - born) / throwSeconds);
            var tip = Vector3.Lerp(start, end, reach * reach * (3f - 2f * reach));
            var span = tip - start;
            var rot = Quaternion.LookRotation(span.sqrMagnitude > 0.0001f ? span : Vector3.forward);
            float slack = (1f - reach) * 0.5f + 0.06f;
            for (int i = 0; i < Links; i++)
            {
                float u = (i + 0.5f) / Links;
                links[i].position = Vector3.Lerp(start, tip, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * slack;
                links[i].rotation = rot * Quaternion.Euler(0f, 0f, i % 2 == 0 ? 0f : 90f);
            }
            hook.position = tip;
            hook.rotation = rot * Quaternion.Euler(90f, 0f, 0f);
        }

        private void OnDestroy()
        {
            if (from != null && On.TryGetValue(from, out var chain) && chain == this) On.Remove(from);
        }
    }
}
