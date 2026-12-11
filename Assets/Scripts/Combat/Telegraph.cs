using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.Combat
{
    public class Telegraph : MonoBehaviour
    {
        private static readonly Dictionary<Object, Telegraph> BySource = new Dictionary<Object, Telegraph>();

        private enum Shape { Circle, Line, Cone, Donut }

        private Transform fill, sweep;
        private Renderer rim, zone;
        private Renderer[] rims;
        private float start, duration, radius;
        private Object source;
        private Shape shape;
        private float lineLength, lineWidth, inner;
        private Color color;
        private bool safe;
        private Renderer fillRenderer;
        private Mesh donutFill;
        private Vector3[] donutVerts;
        private float zoneAlpha, fillAlpha;

        public static readonly Color Friendly = new Color(0.25f, 0.6f, 1f, 0.24f);
        public static readonly Color Harm = new Color(1f, 0.15f, 0.05f, 0.24f);
        public static readonly Color Frost = new Color(0.45f, 0.8f, 1f, 0.24f);
        public static readonly Color Poison = new Color(0.45f, 0.95f, 0.2f, 0.24f);
        public static readonly Color Madness = new Color(0.8f, 0.3f, 1f, 0.24f);
        public static readonly Color Safe = new Color(1f, 0.85f, 0.4f, 0.25f);

        public const float SafeFade = 0.35f;
        private const int DonutSegments = 48;

        public const float Glow = 0.5f;

        private static Mesh disc, ring, strip, coneFan;
        private static Mesh Disc => disc ??= GridDisc(6, 48);
        private static Mesh Ring => ring ??= MeshKit.Lathe("telegraphRing", new[] { new Vector2(0.95f, 0f), new Vector2(1f, 0.02f), new Vector2(0.95f, 0.03f) }, 48, false);
        private static Mesh Strip => strip ??= GridStrip(2, 16);

        private static Mesh GridDisc(int rings, int seg)
        {
            var v = new List<Vector3> { Vector3.zero };
            var t = new List<int>();
            for (int r = 1; r <= rings; r++)
                for (int i = 0; i < seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    v.Add(new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (r / (float)rings));
                }
            for (int i = 0; i < seg; i++) { t.Add(0); t.Add(1 + i); t.Add(1 + (i + 1) % seg); }
            for (int r = 1; r < rings; r++)
                for (int i = 0; i < seg; i++)
                {
                    int a0 = 1 + (r - 1) * seg + i, a1 = 1 + (r - 1) * seg + (i + 1) % seg;
                    int b0 = 1 + r * seg + i, b1 = 1 + r * seg + (i + 1) % seg;
                    t.AddRange(new[] { a0, b0, b1, a0, b1, a1 });
                }
            var m = new Mesh { name = "telegraphGridDisc" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            var n = new Vector3[v.Count];
            for (int i = 0; i < n.Length; i++) n[i] = Vector3.up;
            m.normals = n;
            m.RecalculateBounds();
            return m;
        }

        private static Mesh GridStrip(int nx, int nz)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int z = 0; z <= nz; z++)
                for (int x = 0; x <= nx; x++)
                    v.Add(new Vector3(x / (float)nx - 0.5f, 0f, z / (float)nz - 0.5f));
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    int a = z * (nx + 1) + x, b = a + 1, c = a + nx + 1, d = c + 1;
                    t.AddRange(new[] { a, c, d, a, d, b });
                }
            var m = new Mesh { name = "telegraphGridStrip" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            var n = new Vector3[v.Count];
            for (int i = 0; i < n.Length; i++) n[i] = Vector3.up;
            m.normals = n;
            m.RecalculateBounds();
            return m;
        }

        public static void Show(Vector3 center, float radius, float duration, Object source, Color? tint = null, bool keep = false) =>
            BuildCircle(center, radius, duration, source, tint ?? Harm, keep, false);

        public static void ShowSafe(Vector3 center, float radius, float duration, Object source) =>
            BuildCircle(center, radius, duration, source, Safe, true, true);

        private static void BuildCircle(Vector3 center, float radius, float duration, Object source, Color tint, bool keep, bool safe)
        {
            Cancel(source);
            var t = Make("Telegraph", center, Quaternion.identity, duration, source, tint, keep, safe);
            t.shape = Shape.Circle;
            t.radius = radius;
            t.zone = MeshKit.Part(t.transform, "Zone", Disc, Mat.Telegraph, Vector3.zero, Vector3.zero, new Vector3(radius, 1f, radius)).GetComponent<Renderer>();

            t.rim = MeshKit.Part(t.transform, "Edge", Ring, Mat.Glow, Vector3.zero, Vector3.zero, new Vector3(radius, 1f, radius)).GetComponent<Renderer>();
            var inner = MeshKit.Part(t.transform, "Inner", Ring, Mat.Glow, Vector3.up * 0.002f, Vector3.zero, new Vector3(radius * 0.5f, 1f, radius * 0.5f)).GetComponent<Renderer>();
            ArtLibrary.SetGlow(inner, (Color)t.Rgb * 0.6f * Glow);
            t.fill = MeshKit.Part(t.transform, "Fill", Disc, Mat.Telegraph, Vector3.up * 0.01f, Vector3.zero, Vector3.zero).transform;
            t.sweep = MeshKit.Part(t.transform, "Sweep", Ring, Mat.Glow, Vector3.up * 0.015f, Vector3.zero, Vector3.zero).transform;
            t.Finish();
        }

        public static void ShowRing(Vector3 center, float inner, float outer, float duration, Object source, Color? tint = null, bool keep = false)
        {
            Cancel(source);
            outer = Mathf.Max(0.2f, outer);
            inner = Mathf.Clamp(inner, 0f, outer - 0.1f);
            var t = Make("RingTelegraph", center, Quaternion.identity, duration, source, tint ?? Harm, keep, false);
            t.shape = Shape.Donut;
            t.radius = outer;
            t.inner = inner;
            t.zone = MeshKit.Part(t.transform, "Zone", Annulus(inner / outer), Mat.Telegraph, Vector3.zero, Vector3.zero, new Vector3(outer, 1f, outer)).GetComponent<Renderer>();
            var edge = MeshKit.Part(t.transform, "Edge", Ring, Mat.Glow, Vector3.zero, Vector3.zero, new Vector3(outer, 1f, outer)).GetComponent<Renderer>();
            var innerEdge = MeshKit.Part(t.transform, "InnerEdge", Ring, Mat.Glow, Vector3.up * 0.002f, Vector3.zero, new Vector3(Mathf.Max(0.05f, inner), 1f, Mathf.Max(0.05f, inner))).GetComponent<Renderer>();
            t.rims = new[] { edge, innerEdge };
            t.donutVerts = new Vector3[(DonutSegments + 1) * 2];
            t.donutFill = new Mesh { name = "telegraphDonutFill" };
            t.donutFill.MarkDynamic();
            t.donutFill.SetVertices(t.donutVerts);
            t.donutFill.SetTriangles(AnnulusTriangles(), 0);
            t.donutFill.normals = Ups(t.donutVerts.Length);
            var fill = MeshKit.Part(t.transform, "Fill", t.donutFill, Mat.Telegraph, Vector3.up * 0.01f, Vector3.zero, Vector3.one);
            t.fill = fill.transform;
            t.sweep = MeshKit.Part(t.transform, "Sweep", Ring, Mat.Glow, Vector3.up * 0.015f, Vector3.zero, Vector3.zero).transform;
            t.Finish();
        }

        public static void ShowLine(Vector3 origin, Vector3 direction, float length, float width, float duration, Object source, Color? tint = null, bool keep = false)
        {
            Cancel(source);
            direction.y = 0f;
            direction.Normalize();
            var t = Make("LineTelegraph", origin, Quaternion.LookRotation(direction), duration, source, tint ?? Harm, keep, false);
            t.shape = Shape.Line;
            t.lineLength = length;
            t.lineWidth = width;
            t.zone = MeshKit.Part(t.transform, "Zone", Strip, Mat.Telegraph, new Vector3(0f, 0f, length / 2f), Vector3.zero, new Vector3(width, 1f, length)).GetComponent<Renderer>();
            var l = MeshKit.Part(t.transform, "EdgeL", Strip, Mat.Glow, new Vector3(-width / 2f, 0.005f, length / 2f), Vector3.zero, new Vector3(0.09f, 1f, length)).GetComponent<Renderer>();
            var r = MeshKit.Part(t.transform, "EdgeR", Strip, Mat.Glow, new Vector3(width / 2f, 0.005f, length / 2f), Vector3.zero, new Vector3(0.09f, 1f, length)).GetComponent<Renderer>();
            var end = MeshKit.Part(t.transform, "EdgeEnd", Strip, Mat.Glow, new Vector3(0f, 0.005f, length), Vector3.zero, new Vector3(width, 1f, 0.09f)).GetComponent<Renderer>();
            t.rims = new[] { l, r, end };

            for (float z = 1.2f; z < length - 0.5f; z += 2.2f)
                foreach (float s in new[] { -1f, 1f })
                {
                    var c = MeshKit.Part(t.transform, "Chevron", Strip, Mat.Glow, new Vector3(s * width * 0.18f, 0.004f, z), new Vector3(0f, s * -35f, 0f), new Vector3(0.06f, 1f, width * 0.42f)).GetComponent<Renderer>();
                    ArtLibrary.SetGlow(c, (Color)t.Rgb * 0.7f * Glow);
                }
            t.fill = MeshKit.Part(t.transform, "Fill", Strip, Mat.Telegraph, new Vector3(0f, 0.01f, 0f), Vector3.zero, Vector3.zero).transform;
            t.sweep = MeshKit.Part(t.transform, "Sweep", Strip, Mat.Glow, new Vector3(0f, 0.015f, 0f), Vector3.zero, new Vector3(width, 1f, 0.12f)).transform;
            t.Finish();
        }

        public static void ShowCone(Vector3 apex, Vector3 direction, float angle, float radius, float duration, Object source, Color? tint = null, bool keep = false) =>
            BuildCone(apex, direction, angle, radius, duration, source, tint ?? Harm, keep, false);

        public static void ShowSafeCone(Vector3 apex, Vector3 dir, float angle, float radius, float duration, Object source) =>
            BuildCone(apex, dir, angle, radius, duration, source, Safe, true, true);

        private static void BuildCone(Vector3 apex, Vector3 direction, float angle, float radius, float duration, Object source, Color tint, bool keep, bool safe)
        {
            Cancel(source);
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) direction = Vector3.forward;
            var t = Make("ConeTelegraph", apex, Quaternion.LookRotation(direction.normalized), duration, source, tint, keep, safe);
            t.shape = Shape.Cone;
            t.radius = radius;
            var fan = Fan(angle);
            t.zone = MeshKit.Part(t.transform, "Zone", fan, Mat.Telegraph, Vector3.zero, Vector3.zero, new Vector3(radius, 1f, radius)).GetComponent<Renderer>();
            t.rim = MeshKit.Part(t.transform, "Edge", Arc(angle), Mat.Glow, Vector3.up * 0.005f, Vector3.zero, new Vector3(radius, 1f, radius)).GetComponent<Renderer>();
            var sides = new List<Renderer> { t.rim };
            foreach (float s in new[] { -1f, 1f })
            {
                var side = MeshKit.Part(t.transform, "Side", Strip, Mat.Glow, Quaternion.Euler(0f, s * angle / 2f, 0f) * new Vector3(0f, 0.005f, radius / 2f),
                    new Vector3(0f, s * angle / 2f, 0f), new Vector3(0.08f, 1f, radius)).GetComponent<Renderer>();
                sides.Add(side);
            }
            t.rims = sides.ToArray();
            t.rim = null;
            t.fill = MeshKit.Part(t.transform, "Fill", fan, Mat.Telegraph, Vector3.up * 0.01f, Vector3.zero, Vector3.zero).transform;
            t.sweep = MeshKit.Part(t.transform, "Sweep", Arc(angle), Mat.Glow, Vector3.up * 0.015f, Vector3.zero, Vector3.zero).transform;
            t.Finish();
        }

        private Color Rgb => new Color(color.r, color.g, color.b);

        public static bool ForceColorBlind;

        public static Color Accessible(Color c)
        {
            if (!ForceColorBlind && !UI.Settings.ColorBlind) return c;
            if (c.r == Safe.r && c.g == Safe.g && c.b == Safe.b) return new Color(0.75f, 0.9f, 1f, c.a);
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s < 0.35f) return c;
            if (h < 0.06f || h > 0.94f) return new Color(0.95f, 0.2f, 0.8f, c.a);
            if (h > 0.18f && h < 0.45f) return new Color(1f, 0.88f, 0.15f, c.a);
            return c;
        }

        private static Telegraph Make(string name, Vector3 at, Quaternion rot, float duration, Object source, Color tint, bool keep, bool safe)
        {
            if (!keep) tint = new Color(Harm.r, Harm.g, Harm.b, tint.a);
            tint = Accessible(tint);
            var go = new GameObject(name);
            at = Vfx.Floor(at);
            go.transform.SetPositionAndRotation(at + Vector3.up * 0.03f, rot);
            var t = go.AddComponent<Telegraph>();
            t.start = Time.time;
            t.duration = Mathf.Max(0.05f, duration);
            t.source = source;
            t.color = tint;
            t.safe = safe;
            return t;
        }

        private const int FieldN = 13;
        private float[] field;
        private float fieldMinX, fieldMinZ, fieldStep;
        private readonly List<(MeshFilter mf, Vector3[] base0, Vector3[] work)> conformed = new List<(MeshFilter, Vector3[], Vector3[])>();

        private void SampleField()
        {
            float minX, maxX, minZ, maxZ;
            if (shape == Shape.Line) { minX = -lineWidth / 2f; maxX = lineWidth / 2f; minZ = 0f; maxZ = lineLength; }
            else if (shape == Shape.Cone) { minX = -radius; maxX = radius; minZ = -0.5f; maxZ = radius; }
            else { minX = -radius; maxX = radius; minZ = -radius; maxZ = radius; }
            fieldStep = Mathf.Max(maxX - minX, maxZ - minZ) / (FieldN - 1);
            fieldMinX = minX; fieldMinZ = minZ;
            field = new float[FieldN * FieldN];
            float y0 = transform.position.y;
            bool any = false;
            for (int i = 0; i < FieldN; i++)
                for (int j = 0; j < FieldN; j++)
                {
                    var w = transform.TransformPoint(new Vector3(minX + i * fieldStep, 0f, minZ + j * fieldStep));
                    float h = 0f;
                    var f = Vfx.Floor(new Vector3(w.x, y0 + 0.6f, w.z));
                    if (Mathf.Abs(f.y - (y0 + 0.6f)) > 0.001f) h = Mathf.Clamp(f.y - y0 + 0.03f, -2f, 2f);
                    field[i * FieldN + j] = h;
                    if (Mathf.Abs(h) > 0.06f) any = true;
                }
            if (!any) field = null;
        }

        private float FieldAt(float x, float z)
        {
            float fx = Mathf.Clamp((x - fieldMinX) / fieldStep, 0f, FieldN - 1.001f), fz = Mathf.Clamp((z - fieldMinZ) / fieldStep, 0f, FieldN - 1.001f);
            int i = (int)fx, j = (int)fz;
            float u = fx - i, v = fz - j;
            float a = field[i * FieldN + j], b = field[(i + 1) * FieldN + j], c = field[i * FieldN + j + 1], d = field[(i + 1) * FieldN + j + 1];
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private void Conform(Renderer r)
        {
            if (r == null || !r.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) return;
            var mesh = Instantiate(mf.sharedMesh);
            mf.sharedMesh = mesh;
            var v = mesh.vertices;
            conformed.Add((mf, v, new Vector3[v.Length]));
        }

        private void Bend()
        {
            if (field == null) return;
            foreach (var (mf, base0, work) in conformed)
            {
                if (mf == null) continue;
                var t = mf.transform;
                var ls = t.localScale;
                if (ls.x < 0.0001f || ls.z < 0.0001f) continue;
                for (int i = 0; i < base0.Length; i++)
                {
                    var b = base0[i];
                    var local = t.localPosition + t.localRotation * Vector3.Scale(b, ls);
                    float h = FieldAt(local.x, local.z);
                    work[i] = new Vector3(b.x, b.y + (h - t.localPosition.y + 0.012f) / Mathf.Max(0.0001f, ls.y), b.z);
                }
                mf.sharedMesh.vertices = work;
                mf.sharedMesh.RecalculateBounds();
            }
        }

        private void Finish()
        {
            SampleField();
            fillRenderer = fill.GetComponent<Renderer>();
            if (field != null) foreach (var r in GetComponentsInChildren<Renderer>()) if (shape != Shape.Donut || r != fillRenderer) Conform(r);

            float big = Mathf.Lerp(1f, 0.6f, Mathf.InverseLerp(4f, 12f, radius));
            zoneAlpha = color.a * 0.5f * big;
            fillAlpha = Mathf.Min(0.42f, color.a * 1.35f) * big;
            if (zone != null) ArtLibrary.Tint(zone, new Color(color.r, color.g, color.b, zoneAlpha));
            ArtLibrary.Tint(fillRenderer, new Color(color.r, color.g, color.b, fillAlpha));
            ArtLibrary.SetGlow(sweep.GetComponent<Renderer>(), Rgb * 3.2f * Glow);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (source != null) BySource[source] = this;
            Update();
        }

        private void LateUpdate() => Bend();

        public static void Cancel(Object source)
        {
            if (source != null && BySource.TryGetValue(source, out var existing) && existing != null) Destroy(existing.gameObject);
            if (source != null) BySource.Remove(source);
        }

        private void Update()
        {
            float k = Mathf.Clamp01((Time.time - start) / duration);
            if (safe && k >= 1f)
            {
                FadeOut();
                return;
            }

            float f = Mathf.Lerp(k, k * k, 0.35f);
            switch (shape)
            {
                case Shape.Donut:
                    float reach = Mathf.Lerp(inner, radius, f);
                    for (int i = 0; i <= DonutSegments; i++)
                    {
                        float a = i * Mathf.PI * 2f / DonutSegments;
                        var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                        donutVerts[i * 2] = d * inner;
                        donutVerts[i * 2 + 1] = d * reach;
                    }
                    donutFill.SetVertices(donutVerts);
                    donutFill.RecalculateBounds();
                    sweep.localScale = new Vector3(reach, 1f, reach);
                    break;
                case Shape.Line:
                    fill.localScale = new Vector3(lineWidth, 1f, lineLength * f);
                    fill.localPosition = new Vector3(0f, 0.01f, lineLength * f / 2f);
                    sweep.localPosition = new Vector3(0f, 0.015f, lineLength * f);
                    break;
                default:
                    fill.localScale = new Vector3(radius * f, 1f, radius * f);
                    sweep.localScale = new Vector3(radius * f, 1f, radius * f);
                    break;
            }

            float rate = Mathf.Lerp(3f, 16f, k);
            float pulse = 0.6f + 0.4f * Mathf.Sin((Time.time - start) * rate);
            var c = !safe && k > 0.82f && Mathf.Repeat((Time.time - start) * 14f, 1f) < 0.5f ? Color.Lerp(Rgb, Color.white, 0.6f) : Rgb;
            var glow = c * (2.2f + 1.6f * pulse) * Glow * (0.85f + 0.3f * k);
            if (rim != null) ArtLibrary.SetGlow(rim, glow);
            if (rims != null) foreach (var r in rims) ArtLibrary.SetGlow(r, glow);

            if (k >= 1f)
            {
                if (source != null) BySource.Remove(source);
                Land();
                Destroy(gameObject);
                enabled = false;
            }
        }

        private void FadeOut()
        {
            float fade = 1f - (Time.time - start - duration) / SafeFade;
            if (fade <= 0f)
            {
                if (source != null && BySource.TryGetValue(source, out var me) && me == this) BySource.Remove(source);
                Destroy(gameObject);
                enabled = false;
                return;
            }
            if (zone != null) ArtLibrary.Tint(zone, new Color(color.r, color.g, color.b, zoneAlpha * fade));
            ArtLibrary.Tint(fillRenderer, new Color(color.r, color.g, color.b, fillAlpha * fade));
            var glow = Rgb * 2.6f * Glow * fade;
            if (rim != null) ArtLibrary.SetGlow(rim, glow);
            if (rims != null) foreach (var r in rims) ArtLibrary.SetGlow(r, glow);
            ArtLibrary.SetGlow(sweep.GetComponent<Renderer>(), glow);
        }

        private void OnDestroy()
        {
            if (donutFill != null) Destroy(donutFill);
        }

        private void Land()
        {
            var p = transform.position;
            switch (shape)
            {
                case Shape.Donut:
                    Vfx.Ring(p, radius, Rgb * 0.7f, 0.3f);
                    Vfx.Ring(p, Mathf.Max(0.3f, inner), Rgb * 0.5f, 0.25f);
                    break;
                case Shape.Circle:
                    Vfx.Ring(p, radius, Rgb * 0.7f, 0.3f);
                    Vfx.Flash(p + Vector3.up * 0.3f, Rgb, 3f * Glow, Mathf.Min(9f, radius * 1.4f), 0.15f);
                    break;
                case Shape.Line:
                    for (float z = lineLength * 0.25f; z <= lineLength; z += Mathf.Max(3f, lineLength * 0.5f)) Vfx.Flash(p + transform.forward * z + Vector3.up * 0.3f, Rgb, 2.5f * Glow, 3.5f, 0.12f);
                    break;
                case Shape.Cone:
                    Vfx.Flash(p + transform.forward * radius * 0.5f + Vector3.up * 0.3f, Rgb, 2.5f * Glow, radius * 1.1f, 0.12f);
                    break;
            }
        }

        private static readonly Dictionary<int, Mesh> fans = new Dictionary<int, Mesh>(), arcs = new Dictionary<int, Mesh>(), annuli = new Dictionary<int, Mesh>();
        private static int[] annulusTris;

        private static Vector3[] Ups(int n)
        {
            var normals = new Vector3[n];
            for (int i = 0; i < n; i++) normals[i] = Vector3.up;
            return normals;
        }

        private static int[] AnnulusTriangles()
        {
            if (annulusTris != null) return annulusTris;
            var tris = new List<int>();
            for (int i = 1; i <= DonutSegments; i++)
            {
                int b = i * 2;
                tris.AddRange(new[] { b - 2, b - 1, b, b - 1, b + 1, b });
            }
            return annulusTris = tris.ToArray();
        }

        private static Mesh Annulus(float ratio)
        {
            int key = Mathf.RoundToInt(ratio * 100f);
            if (annuli.TryGetValue(key, out var m) && m != null) return m;
            var verts = new Vector3[(DonutSegments + 1) * 2];
            for (int i = 0; i <= DonutSegments; i++)
            {
                float a = i * Mathf.PI * 2f / DonutSegments;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                verts[i * 2] = d * (key / 100f);
                verts[i * 2 + 1] = d;
            }
            m = new Mesh { name = "telegraphAnnulus" + key };
            m.SetVertices(verts);
            m.SetTriangles(AnnulusTriangles(), 0);
            m.normals = Ups(verts.Length);
            m.RecalculateBounds();
            annuli[key] = m;
            return m;
        }

        private static Mesh Fan(float angle)
        {
            int key = Mathf.RoundToInt(angle);
            if (fans.TryGetValue(key, out var m) && m != null) return m;
            int seg = Mathf.Max(6, key / 6);
            var verts = new List<Vector3> { Vector3.zero };
            var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Deg2Rad * (-angle / 2f + angle * i / seg);
                verts.Add(new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)));
                if (i > 0) { tris.Add(0); tris.Add(i); tris.Add(i + 1); }
            }
            m = new Mesh { name = "telegraphFan" + key };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            var normals = new Vector3[verts.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            m.normals = normals;
            m.RecalculateBounds();
            fans[key] = m;
            return m;
        }

        private static Mesh Arc(float angle)
        {
            int key = Mathf.RoundToInt(angle);
            if (arcs.TryGetValue(key, out var m) && m != null) return m;
            int seg = Mathf.Max(6, key / 6);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Deg2Rad * (-angle / 2f + angle * i / seg);
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                verts.Add(dir * 0.95f);
                verts.Add(dir);
                if (i > 0)
                {
                    int b = i * 2;
                    tris.AddRange(new[] { b - 2, b - 1, b, b - 1, b + 1, b });
                }
            }
            m = new Mesh { name = "telegraphArc" + key };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            var normals = new Vector3[verts.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            m.normals = normals;
            m.RecalculateBounds();
            arcs[key] = m;
            return m;
        }
    }
}
