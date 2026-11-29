using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class IceFloe : MonoBehaviour
    {
        private static readonly Color Sheet = new Color(0.55f, 0.82f, 1f, 0.9f);
        private static readonly Color Rime = new Color(0.72f, 0.9f, 1f);
        private static readonly Color Core = new Color(0.45f, 0.75f, 1f);
        private static readonly Color Crack = new Color(0.55f, 0.85f, 1f);

        private double until;
        private float radius, restY;
        private bool cracking;

        public static IceFloe Make(Transform parent, Vector3 centre, float radius, double until)
        {
            var root = new GameObject("IceFloe");
            root.transform.SetParent(parent, true);
            root.transform.position = centre + Vector3.down * (DungeonDirector.IceThickness - 0.04f);
            var floe = root.AddComponent<IceFloe>();
            floe.until = until;
            floe.radius = radius;
            floe.restY = root.transform.position.y;

            var slab = MeshKit.Cylinder(radius, radius * 0.94f, DungeonDirector.IceThickness, 20);
            var top = MeshKit.Part(root.transform, "Ice", slab, Mat.Water, Vector3.zero);
            ArtLibrary.Tint(top.GetComponent<Renderer>(), Sheet);
            var rim = MeshKit.Part(root.transform, "Rime", MeshKit.Cylinder(radius * 1.02f, radius * 0.9f, DungeonDirector.IceThickness * 0.7f, 20), Mat.Marble, Vector3.zero);
            ArtLibrary.Tint(rim.GetComponent<Renderer>(), Rime);
            var core = MeshKit.Part(root.transform, "IceCore", MeshKit.Cylinder(radius * 0.7f, radius * 0.6f, 0.01f, 20), Mat.Glow, Vector3.up * (DungeonDirector.IceThickness * 0.5f));
            ArtLibrary.SetGlow(core.GetComponent<Renderer>(), Core * 0.22f);
            var collider = root.AddComponent<MeshCollider>();
            collider.sharedMesh = slab;
            collider.convex = true;

            int cracks = 5 + Mathf.RoundToInt(radius * 1.5f);
            for (int i = 0; i < cracks; i++)
            {
                float a = Random.Range(0f, 360f);
                float length = radius * Random.Range(0.35f, 0.9f);
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                var line = MeshKit.Part(root.transform, "Crack", MeshKit.Box(new Vector3(0.025f, 0.004f, length)), Mat.Glow,
                    dir * (length * 0.5f) + Vector3.up * (DungeonDirector.IceThickness + 0.003f), new Vector3(0f, a, 0f));
                var r = line.GetComponent<Renderer>();
                ArtLibrary.SetGlow(r, Crack * 0.6f);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Vfx.IceSpikes(centre, radius * 0.7f, 6 + Mathf.RoundToInt(radius * 2f));
            Vfx.Ring(centre + Vector3.up * 0.05f, radius, Crack, 0.5f);
            Sfx.Play(Sound.Frost, centre, 1f, 0.8f);
            return floe;
        }

        private void Update()
        {
            float left = (float)(until - DungeonDirector.ClockNow);
            if (DungeonDirector.Drained) left = Mathf.Min(left, 0f);
            if (left <= 0f)
            {
                Vfx.IceSpikes(transform.position + Vector3.up * DungeonDirector.IceThickness, radius * 0.5f, 6);
                Sfx.Play(Sound.Shatter, transform.position, 0.8f, 1.1f);
                Destroy(gameObject);
                return;
            }
            if (left > DungeonDirector.IceMelt) return;
            if (!cracking)
            {
                cracking = true;
                Sfx.Play(Sound.Shatter, transform.position, 0.45f, 0.7f);
            }
            float k = 1f - left / DungeonDirector.IceMelt;
            var p = transform.position;
            p.y = restY - k * 0.06f + Mathf.Sin(Time.time * 40f) * 0.004f * k;
            transform.position = p;
        }
    }
}
