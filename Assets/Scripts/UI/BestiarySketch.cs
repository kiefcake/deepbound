using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Deepbound.UI
{
    public static class BestiarySketch
    {
        public const int Size = 128;
        private const int Layer = 31;
        private const float Fov = 28f, FlatPart = 0.1f, Headroom = 0.3f, Reach = 1.2f;

        private static readonly Color Ink = new Color(0.16f, 0.1f, 0.06f), Paper = new Color(0.9f, 0.82f, 0.64f), Key = new Color(1f, 0f, 1f, 0f);
        private static readonly Dictionary<string, Texture2D> sketches = new Dictionary<string, Texture2D>();
        private static readonly HashSet<string> missing = new HashSet<string>();
        private static readonly List<Renderer> renderers = new List<Renderer>();
        private static readonly List<int> layers = new List<int>();

        private static Camera cam;
        private static Light lamp;
        private static Component wanted;
        private static string wantedType;

        private static string Folder => Path.Combine(Application.persistentDataPath, "bestiary");

        private static bool Saving => !Progression.Cosmetics.TestMode;

        public static Texture2D For(string type)
        {
            if (sketches.TryGetValue(type, out var tex)) return tex;
            if (!Saving || missing.Contains(type)) return null;
            string path = Path.Combine(Folder, type + ".png");
            if (!File.Exists(path)) { missing.Add(type); return null; }
            tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "Sketch " + type };
            if (!tex.LoadImage(File.ReadAllBytes(path))) { Object.Destroy(tex); missing.Add(type); return null; }
            tex.filterMode = FilterMode.Point;
            sketches[type] = tex;
            return tex;
        }

        public static bool Pending => wanted != null;

        public static void Want(Component subject, string type)
        {
            if (wanted == null && For(type) == null) { wanted = subject; wantedType = type; }
        }

        public static void ResetTest()
        {
            foreach (var tex in sketches.Values) if (tex != null) Object.Destroy(tex);
            sketches.Clear();
            missing.Clear();
        }

        public static void Tick()
        {
            if (wanted == null) return;
            var subject = wanted;
            string type = wantedType;
            wanted = null;
            if (subject.gameObject.activeInHierarchy) Capture(subject, type);
        }

        public static Texture2D Capture(Component subject, string type)
        {
            if (subject == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return null;
            renderers.Clear();
            var body = BodyBounds(subject);
            foreach (var r in subject.GetComponentsInChildren<Renderer>())
                if (r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer) && PartOfBody(r.bounds, body)) renderers.Add(r);
            if (renderers.Count == 0) return null;

            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            EnsureRig();

            var facing = subject.transform.forward;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.01f) facing = Vector3.forward;
            var view = Quaternion.Euler(0f, -28f, 0f) * facing.normalized;
            float span = Mathf.Max(bounds.extents.y, Mathf.Max(bounds.extents.x, bounds.extents.z)) * 1.12f;
            float reach = span / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) + Mathf.Max(bounds.extents.x, bounds.extents.z);
            var eye = bounds.center + view * reach + Vector3.up * bounds.extents.y * 0.15f;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(bounds.center - eye));
            cam.farClipPlane = reach * 2f + 2f;
            lamp.transform.position = eye + Vector3.up * bounds.extents.y + Quaternion.Euler(0f, 60f, 0f) * view * 0.5f;
            lamp.range = reach * 2.5f;

            layers.Clear();
            foreach (var r in renderers) { layers.Add(r.gameObject.layer); r.gameObject.layer = Layer; }
            float retro = Shader.GetGlobalFloat("_RetroOn");
            Shader.SetGlobalFloat("_RetroOn", 0f);
            lamp.enabled = true;
            var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var raw = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            raw.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            lamp.enabled = false;
            Shader.SetGlobalFloat("_RetroOn", retro);
            for (int i = 0; i < renderers.Count; i++) if (renderers[i] != null) renderers[i].gameObject.layer = layers[i];

            var tex = Engrave(raw);
            Object.Destroy(raw);
            if (sketches.TryGetValue(type, out var old) && old != null) Object.Destroy(old);
            sketches[type] = tex;
            missing.Remove(type);
            if (Saving) Save(type, tex);
            return tex;
        }

        private static Bounds? BodyBounds(Component subject)
        {
            foreach (var c in subject.GetComponentsInChildren<Collider>())
                if (c.enabled && !c.isTrigger) return c.bounds;
            return null;
        }

        private static bool PartOfBody(Bounds part, Bounds? body)
        {
            if (part.size.y < FlatPart && Mathf.Max(part.size.x, part.size.z) > part.size.y * 4f) return false;
            if (body == null) return true;
            var b = body.Value;
            if (part.min.y > b.max.y + Headroom) return false;
            b.Expand(new Vector3(Reach, Headroom, Reach));
            return b.Intersects(part);
        }

        private static void EnsureRig()
        {
            if (cam != null) return;
            var go = new GameObject("BestiarySketchCam");
            Object.DontDestroyOnLoad(go);
            cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 0.05f;
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Key;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            lamp = new GameObject("BestiarySketchLamp").AddComponent<Light>();
            Object.DontDestroyOnLoad(lamp.gameObject);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.92f, 0.8f);
            lamp.intensity = 8f;
            lamp.shadows = LightShadows.None;
            lamp.enabled = false;
        }

        private static bool Solid(Color c) => c.a > 0.5f && !(c.r > 0.9f && c.g < 0.1f && c.b > 0.9f);

        private static Texture2D Engrave(Texture2D raw)
        {
            var src = raw.GetPixels();
            var solid = new bool[src.Length];
            var lum = new float[src.Length];
            float lo = 1f, hi = 0f;
            for (int i = 0; i < src.Length; i++)
            {
                solid[i] = Solid(src[i]);
                if (!solid[i]) continue;
                lum[i] = src[i].r * 0.3f + src[i].g * 0.59f + src[i].b * 0.11f;
                lo = Mathf.Min(lo, lum[i]);
                hi = Mathf.Max(hi, lum[i]);
            }
            float span = Mathf.Max(0.04f, hi - lo);
            var dst = new Color[src.Length];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int i = y * Size + x;
                    if (solid[i])
                    {
                        float t = Mathf.Pow((lum[i] - lo) / span, 0.7f);
                        float band = Mathf.Floor(t * 4f) / 3f;
                        bool hatch = band < 0.34f && ((x + y) & 3) == 0;
                        var c = Color.Lerp(Ink, Paper, hatch ? band + 0.25f : band);
                        dst[i] = new Color(c.r, c.g, c.b, 1f);
                    }
                    else dst[i] = Edge(solid, x, y) ? new Color(Ink.r, Ink.g, Ink.b, 0.95f) : Color.clear;
                }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(dst);
            tex.Apply();
            return tex;
        }

        private static bool Edge(bool[] solid, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < Size && ny < Size && solid[ny * Size + nx]) return true;
                }
            return false;
        }

        private static void Save(string type, Texture2D tex)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(Path.Combine(Folder, type + ".png"), tex.EncodeToPNG());
            }
            catch (IOException e) { Debug.LogWarning("[Bestiary] could not save the sketch of " + type + ": " + e.Message); }
        }
    }
}
