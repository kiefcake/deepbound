using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public class FloodgatePool : MonoBehaviour
    {
        public const float Depth = 0.3f, Thickness = 0.04f, Settle = 3f;

        private int group;
        private Transform water;
        private SideShrine valve;
        private float level = 1f, nextSearch;

        public static FloodgatePool Build(Transform parent, Vector3 floor, Vector2 size, Quaternion rot, int group, Color tint)
        {
            var go = new GameObject("FloodgatePool");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(floor, rot);
            var pool = go.AddComponent<FloodgatePool>();
            pool.group = group;
            var surface = MeshKit.Part(go.transform, "Water", MeshKit.Box(new Vector3(size.x, Thickness, size.y)), Mat.Water, Vector3.zero);
            var r = surface.GetComponent<Renderer>();
            ArtLibrary.Tint(r, tint);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.AddComponent<WaterFlow>();
            pool.water = surface.transform;
            pool.Place();
            return pool;
        }

        private void Place()
        {
            water.localPosition = new Vector3(0f, Thickness / 2f + level * Depth, 0f);
            water.gameObject.SetActive(level > 0.02f);
        }

        private void Update()
        {
            if (valve == null && Time.time >= nextSearch)
            {
                nextSearch = Time.time + 0.5f;
                foreach (var s in SideShrine.All)
                    if (s != null && s.Type.Value == SideShrine.Kind.Valve && s.Group.Value == group) { valve = s; break; }
            }
            float target = valve != null ? 1f - valve.DrainFraction : 1f;
            level = Mathf.Lerp(level, target, 1f - Mathf.Exp(-Settle * Time.deltaTime));
            Place();
        }
    }
}
