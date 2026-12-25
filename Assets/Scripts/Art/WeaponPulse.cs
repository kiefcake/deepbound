using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public class WeaponPulse : MonoBehaviour
    {
        public static readonly HashSet<string> Pivots = new HashSet<string> { "Grip", "BowGrip", "ShieldMount", "Scourge", "Keys", "HeldVial", "BeltKeys" };

        private const float Peak = 1.6f;
        private const float CastRange = 3f;
        private const float Swell = 0.16f;
        private const float RestDim = 0.45f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private struct Part { public Renderer R; public Color Rest, Flare; }
        private struct Core { public Transform T; public Vector3 Rest; }

        private HumanoidRig rig;
        private readonly List<Part> parts = new List<Part>();
        private readonly List<Core> cores = new List<Core>();
        private float shown = 1f;

        public static void Attach(HumanoidRig rig)
        {
            if (rig != null && !rig.TryGetComponent<WeaponPulse>(out _)) rig.gameObject.AddComponent<WeaponPulse>();
        }

        public static bool OnWeapon(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (Pivots.Contains(t.name)) return true;
            return false;
        }

        private void Start()
        {
            rig = GetComponent<HumanoidRig>();
            var skip = new HashSet<Renderer>(rig.GlowRenderers ?? new Renderer[0]);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                if (skip.Contains(r) || !ArtLibrary.Is(m, Mat.Glow) || !m.HasProperty(EmissionId) || !OnWeapon(r.transform, transform)) continue;
                var e = m.GetColor(EmissionId);
                float level = Mathf.Max(e.r, Mathf.Max(e.g, e.b));
                if (level <= 0.01f) continue;
                parts.Add(new Part { R = r, Rest = e, Flare = ArmoryKit.Hot(new Color(e.r / level, e.g / level, e.b / level), Peak) });
                if (r.name.EndsWith("Core")) cores.Add(new Core { T = r.transform, Rest = r.transform.localScale });
            }
            if (parts.Count == 0) enabled = false;
        }

        private void LateUpdate()
        {
            float g = rig.CastGlow;
            if (Mathf.Abs(g - shown) < 0.02f) return;
            shown = g;
            float cast = Mathf.Clamp01((g - 1f) / CastRange);
            float dim = g < 1f ? Mathf.Lerp(RestDim, 1f, Mathf.Clamp01(g)) : 1f;
            foreach (var p in parts)
                if (p.R != null) ArtLibrary.SetGlow(p.R, Color.Lerp(p.Rest, p.Flare, cast) * dim);
            foreach (var c in cores)
                if (c.T != null) c.T.localScale = c.Rest * (1f + Swell * cast);
        }
    }
}
