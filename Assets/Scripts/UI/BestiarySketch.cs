using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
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
        private static readonly HashSet<string> drawing = new HashSet<string>();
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

        public static bool Drawing => drawing.Count > 0;

        private const float HurtPause = 3f, Crowded = 6f;

        private static bool Calm(NetworkPlayer player)
        {
            if (player.TryGetComponent<Health>(out var hp) && Time.time - hp.LastHurtTime < HurtPause) return false;
            foreach (var e in EnemyBrain.All)
                if (e != null && !e.IsDead && !e.IsResting && (e.transform.position - player.transform.position).sqrMagnitude < Crowded * Crowded) return false;
            return true;
        }

        public static void Want(Component subject, string type)
        {
            if (wanted == null && !drawing.Contains(type) && For(type) == null) { wanted = subject; wantedType = type; }
        }

        public static void ResetTest()
        {
            foreach (var tex in sketches.Values) if (tex != null) Object.Destroy(tex);
            sketches.Clear();
            missing.Clear();
        }

        public static void Tick(NetworkPlayer player)
        {
            if (wanted == null) return;
            if (wanted is EnemyBrain foe && foe.IsDead || !wanted.gameObject.activeInHierarchy) { wanted = null; return; }
            if (Drawing || !Calm(player)) return;
            Capture(wanted, wantedType);
            wanted = null;
        }

        public static void Capture(Component subject, string type)
        {
            if (subject == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !drawing.Add(type)) return;
            var rt = Photograph(subject);
            if (rt == null) { drawing.Remove(type); return; }
            AsyncGPUReadback.Request(rt, 0, request =>
            {
                RenderTexture.ReleaseTemporary(rt);
                if (request.hasError) drawing.Remove(type);
                else Finish(type, request.GetData<Color32>().ToArray());
            });
        }

        private static async void Finish(string type, Color32[] raw)
        {
            try
            {
                string path = Saving ? Path.Combine(Folder, type + ".png") : null;
                var pixels = await Task.Run(() => Engrave(raw));
                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Sketch " + type };
                tex.SetPixels32(pixels);
                tex.Apply();
                if (sketches.TryGetValue(type, out var old) && old != null) Object.Destroy(old);
                sketches[type] = tex;
                missing.Remove(type);
                if (path != null) await Task.Run(() => Save(path, pixels));
            }
            catch (IOException e) { Debug.LogWarning("[Bestiary] could not save the sketch of " + type + ": " + e.Message); }
            finally { drawing.Remove(type); }
        }

        private static RenderTexture Photograph(Component subject)
        {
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
            cam.targetTexture = null;
            lamp.enabled = false;
            Shader.SetGlobalFloat("_RetroOn", retro);
            for (int i = 0; i < renderers.Count; i++) if (renderers[i] != null) renderers[i].gameObject.layer = layers[i];
            return rt;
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

        private static Color32[] Engrave(Color32[] raw)
        {
            var src = System.Array.ConvertAll(raw, c => (Color)c);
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
            var dst = new Color32[src.Length];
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
            return dst;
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

        private static void Save(string path, Color32[] pixels)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, ImageConversion.EncodeArrayToPNG(pixels, GraphicsFormat.R8G8B8A8_SRGB, Size, Size));
        }
    }
}
