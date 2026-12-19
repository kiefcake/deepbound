using UnityEngine;

namespace Deepbound.Art
{
    public static class GaolerFx
    {
        public static readonly Color Iron = new Color(0.62f, 0.68f, 0.78f);
        public static readonly Color Spark = new Color(1f, 0.72f, 0.35f);
        private const float RiseMargin = 0.4f;

        public static Vector3 Post(Vector3 at, float seconds)
        {
            var floor = Vfx.Floor(at);
            var root = new GameObject("GallowsPost").transform;
            root.position = floor;
            MeshKit.Part(root, "Base", MeshKit.Cylinder(0.4f, 0.5f, 0.2f, 8), Mat.Steel, new Vector3(0f, 0.1f, 0f));
            MeshKit.Part(root, "Post", MeshKit.Box(new Vector3(0.24f, 3.2f, 0.24f)), Mat.Wood, new Vector3(0f, 1.7f, 0f));
            MeshKit.Part(root, "Beam", MeshKit.Box(new Vector3(1.5f, 0.2f, 0.2f)), Mat.Wood, new Vector3(0.7f, 3.2f, 0f));
            MeshKit.Part(root, "Brace", MeshKit.Box(new Vector3(0.14f, 0.9f, 0.14f)), Mat.Wood, new Vector3(0.3f, 2.8f, 0f), new Vector3(0f, 0f, -45f));
            MeshKit.Part(root, "Noose", CharacterArt.Ring(0.22f, 0.025f), Mat.Leather, new Vector3(1.3f, 2.6f, 0f), new Vector3(0f, 90f, 0f));
            MeshKit.Part(root, "Cap", MeshKit.Ball(0.16f, 6, 4), Mat.Steel, new Vector3(0f, 3.35f, 0f));
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Object.Destroy(root.gameObject, seconds);
            return floor + Vector3.up * 3.1f;
        }

        public static void Pit(Vector3 at, float radius, float seconds)
        {
            var floor = Vfx.Floor(at);
            FxSprite.Decal("circle_02", floor, radius * 1.9f, radius * 2f, 6f, new Color(0f, 0f, 0f, 0.8f));
            var root = new GameObject("OubliettePit").transform;
            root.position = floor + Vector3.up * 0.03f;
            MeshKit.Part(root, "Maw", MeshKit.Cylinder(radius * 0.92f, radius * 0.92f, 0.04f, 18), Mat.Dark, Vector3.zero);
            MeshKit.Part(root, "Lip", CharacterArt.Ring(radius * 0.95f, 0.1f), Mat.Steel, Vector3.zero, Vector3.zero, new Vector3(1f, 0.5f, 1f));
            Object.Destroy(root.gameObject, seconds + RiseMargin);
        }
    }
}
