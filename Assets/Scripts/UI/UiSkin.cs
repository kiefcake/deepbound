using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.UI
{
    public static class UiSkin
    {
        private static Font bookFont;

        public static Font BookFont => bookFont ??= Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Tahoma", "Arial" }, 16);

        public static Font TitleFont => BookFont;

        public static void Apply()
        {
            UiScale.Begin();
            if (GUI.skin.font != BookFont)
            {
                GUI.skin.font = BookFont;

                GUI.skin.label.clipping = TextClipping.Overflow;
                GUI.skin.button.clipping = TextClipping.Overflow;
            }
        }

        public static readonly Color Gold = new Color(0.92f, 0.74f, 0.36f);
        public static readonly Color Ink = new Color(0.03f, 0.03f, 0.04f, 0.88f);
        public static readonly Color Ember = new Color(0.85f, 0.35f, 0.12f);

        private static GUIStyle button, buttonBig, title, heading, body, small, field;

        public static GUIStyle Button => button ??= MakeButton(18);

        private static int hoverKey, hoverFrame = -1;

        public static bool Btn(string text, GUIStyle style, params GUILayoutOption[] options)
        {
            bool hit = GUILayout.Button(text, style, options);
            Feedback(GUILayoutUtility.GetLastRect(), text, hit);
            return hit;
        }

        public static bool Btn(Rect rect, string text, GUIStyle style)
        {
            bool hit = GUI.Button(rect, text, style);
            Feedback(rect, text, hit);
            return hit;
        }

        private static void Feedback(Rect r, string text, bool hit)
        {
            if (hit) Art.Sfx.Play2D(Art.Sound.UiClick, 0.75f);
            var e = Event.current;
            if (e == null || e.type != EventType.Repaint || !GUI.enabled) return;
            int key = (text ?? "").GetHashCode() ^ ((int)r.y * 397) ^ (int)r.x;
            if (r.Contains(e.mousePosition))
            {
                if (key != hoverKey || Time.frameCount - hoverFrame > 2) { if (key != hoverKey) Art.Sfx.Play2D(Art.Sound.UiClick, 0.18f); hoverKey = key; }
                hoverFrame = Time.frameCount;
            }
            else if (key == hoverKey && Time.frameCount - hoverFrame > 2) hoverKey = 0;
        }
        public static GUIStyle ButtonBig => buttonBig ??= MakeButton(24);
        public static GUIStyle Title => title ??= MakeTitle();

        private static GUIStyle MakeTitle()
        {
            var s = MakeLabel(72, TextAnchor.MiddleCenter, Gold, FontStyle.Bold);
            s.font = TitleFont;
            return s;
        }
        public static GUIStyle Heading => heading ??= MakeLabel(22, TextAnchor.MiddleLeft, Gold, FontStyle.Bold);
        public static GUIStyle Body => body ??= MakeLabel(15, TextAnchor.UpperLeft, new Color(0.9f, 0.88f, 0.84f), FontStyle.Normal, wrap: true);
        public static GUIStyle Small => small ??= MakeLabel(12, TextAnchor.UpperLeft, new Color(0.75f, 0.72f, 0.68f), FontStyle.Normal, wrap: true);

        public static GUIStyle Field
        {
            get
            {
                if (field != null) return field;
                field = new GUIStyle(GUI.skin.textField) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
                field.normal.background = Tex(new Color(0.08f, 0.07f, 0.06f, 0.95f));
                field.focused.background = Tex(new Color(0.14f, 0.12f, 0.09f, 0.95f));
                field.normal.textColor = field.focused.textColor = Color.white;
                return field;
            }
        }

        public static void Ornament(float x, float y, float width, float fade)
        {
            var gold = new Color(Gold.r, Gold.g, Gold.b, 0.85f * fade);
            var dim = new Color(Gold.r, Gold.g, Gold.b, 0.4f * fade);
            float mid = x + width / 2f;
            Rect(new Rect(x + 8f, y, width / 2f - 22f, 1f), gold);
            Rect(new Rect(mid + 14f, y, width / 2f - 22f, 1f), gold);
            Rect(new Rect(x + 40f, y + 4f, width / 2f - 54f, 1f), dim);
            Rect(new Rect(mid + 14f, y + 4f, width / 2f - 54f, 1f), dim);
            Rect(new Rect(x, y - 1f, 3f, 3f), gold);
            Rect(new Rect(x + width - 3f, y - 1f, 3f, 3f), gold);
            var m = GUI.matrix;
            UiScale.Rotate(45f, new Vector2(mid, y + 0.5f));
            Rect(new Rect(mid - 5f, y - 4.5f, 10f, 10f), gold);
            Rect(new Rect(mid - 2.5f, y - 2f, 5f, 5f), new Color(0.05f, 0.03f, 0.02f, 0.9f * fade));
            GUI.matrix = m;
        }

        public static void Rect(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static readonly Color Iron = new Color(0.16f, 0.15f, 0.15f);
        public static readonly Color Leather = new Color(0.07f, 0.05f, 0.045f);

        private const int FrameMargin = 7, FrameBorder = 11, FrameInner = 10, FrameSamples = 4, FrameShades = 256;
        private const float StudSize = 5f;
        private static readonly GUIStyle[] frames = new GUIStyle[FrameShades * 2];

        public static void Panel(Rect r, float alpha = 0.88f)
        {
            float a = Mathf.Clamp01(alpha);
            if (r.width >= FrameInner && r.height >= FrameInner)
            {
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    bool studs = r.width > 40 && r.height > 24;
                    int shade = Mathf.RoundToInt(a * (FrameShades - 1));
                    int key = shade * 2 + (studs ? 1 : 0);
                    var frame = frames[key] ??= BakeFrame(shade / (float)(FrameShades - 1), studs);
                    var keepColor = GUI.color;
                    var keepBack = GUI.backgroundColor;
                    GUI.color = Color.white;
                    GUI.backgroundColor = Color.white;
                    frame.Draw(new Rect(r.x - FrameMargin, r.y - FrameMargin, r.width + FrameMargin * 2, r.height + FrameMargin * 2), GUIContent.none, false, false, false, false);
                    GUI.color = keepColor;
                    GUI.backgroundColor = keepBack;
                }
                Rect(new Rect(r.x, r.y, r.width, Mathf.Min(18f, r.height * 0.3f)), new Color(0.35f, 0.22f, 0.1f, 0.12f * a));
                return;
            }
            Rect(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(0f, 0f, 0f, 0.5f * a));
            Rect(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(Iron.r, Iron.g, Iron.b, 0.95f * a));
            Rect(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(Gold.r * 0.8f, Gold.g * 0.8f, Gold.b * 0.8f, 0.85f * a));
            Rect(r, new Color(Leather.r, Leather.g, Leather.b, 0.94f * a));

            Rect(new Rect(r.x, r.y, r.width, Mathf.Min(18f, r.height * 0.3f)), new Color(0.35f, 0.22f, 0.1f, 0.12f * a));
            if (r.width > 40 && r.height > 24)
            {
                Stud(new Vector2(r.x - 2, r.y - 2), 5f, a);
                Stud(new Vector2(r.xMax + 2, r.y - 2), 5f, a);
                Stud(new Vector2(r.x - 2, r.yMax + 2), 5f, a);
                Stud(new Vector2(r.xMax + 2, r.yMax + 2), 5f, a);
            }
        }

        private static GUIStyle BakeFrame(float a, bool studs)
        {
            var shadow = new Color(0f, 0f, 0f, 0.5f * a);
            var iron = new Color(Iron.r, Iron.g, Iron.b, 0.95f * a);
            var gild = new Color(Gold.r * 0.8f, Gold.g * 0.8f, Gold.b * 0.8f, 0.85f * a);
            var leather = new Color(Leather.r, Leather.g, Leather.b, 0.94f * a);
            var rivet = new Color(0.1f, 0.07f, 0.03f, a);
            var stud = new Color(Gold.r, Gold.g, Gold.b, a);
            float rivetReach = (StudSize + 2f) * 0.5f * Mathf.Sqrt(2f), studReach = StudSize * 0.5f * Mathf.Sqrt(2f);
            int size = FrameInner + FrameMargin * 2;
            float inner = FrameInner;
            var corners = new[] { new Vector2(-2f, -2f), new Vector2(inner + 2f, -2f), new Vector2(-2f, inner + 2f), new Vector2(inner + 2f, inner + 2f) };
            var pixels = new Color[size * size];
            for (int ty = 0; ty < size; ty++)
                for (int tx = 0; tx < size; tx++)
                {
                    float pr = 0f, pg = 0f, pb = 0f, pa = 0f;
                    for (int sy = 0; sy < FrameSamples; sy++)
                        for (int sx = 0; sx < FrameSamples; sx++)
                        {
                            float x = tx + (sx + 0.5f) / FrameSamples - FrameMargin;
                            float y = ty + (sy + 0.5f) / FrameSamples - FrameMargin;
                            float cr = 0f, cg = 0f, cb = 0f, ca = 0f;
                            void Over(Color c)
                            {
                                cr = c.r * c.a + cr * (1f - c.a);
                                cg = c.g * c.a + cg * (1f - c.a);
                                cb = c.b * c.a + cb * (1f - c.a);
                                ca = c.a + ca * (1f - c.a);
                            }
                            bool Within(float grow) => x >= -grow && x < inner + grow && y >= -grow && y < inner + grow;
                            if (Within(4f)) Over(shadow);
                            if (Within(3f)) Over(iron);
                            if (Within(1f)) Over(gild);
                            if (Within(0f)) Over(leather);
                            if (studs)
                                foreach (var c in corners)
                                {
                                    float d = Mathf.Abs(x - c.x) + Mathf.Abs(y - c.y);
                                    if (d <= rivetReach) Over(rivet);
                                    if (d <= studReach) Over(stud);
                                }
                            pr += cr; pg += cg; pb += cb; pa += ca;
                        }
                    float n = FrameSamples * FrameSamples;
                    pr /= n; pg /= n; pb /= n; pa /= n;
                    var outc = pa > 0f ? new Color(pr / pa, pg / pa, pb / pa, pa) : Color.clear;
                    pixels[(size - 1 - ty) * size + tx] = outc;
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
            };
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            var style = new GUIStyle { border = new RectOffset(FrameBorder, FrameBorder, FrameBorder, FrameBorder) };
            style.normal.background = tex;
            return style;
        }

        private const int FeatherSteps = 16;

        public static void Shade(Rect r, Color c, float featherRight = 0f, float featherBottom = 0f)
        {
            Rect(new Rect(r.x, r.y, r.width - featherRight, r.height - featherBottom), c);
            for (int i = 0; i < FeatherSteps; i++)
            {
                float k = 1f - (i + 0.5f) / FeatherSteps;
                var tint = new Color(c.r, c.g, c.b, c.a * k * k);
                if (featherRight > 0f) Rect(new Rect(r.xMax - featherRight + featherRight * i / FeatherSteps, r.y, featherRight / FeatherSteps + 0.5f, r.height - featherBottom), tint);
                if (featherBottom > 0f) Rect(new Rect(r.x, r.yMax - featherBottom + featherBottom * i / FeatherSteps, r.width - featherRight, featherBottom / FeatherSteps + 0.5f), tint);
            }
        }

        public static void Stud(Vector2 at, float size, float alpha = 1f)
        {
            var m = GUI.matrix;
            UiScale.Rotate(45f, at);
            Rect(new Rect(at.x - size / 2f - 1, at.y - size / 2f - 1, size + 2, size + 2), new Color(0.1f, 0.07f, 0.03f, alpha));
            Rect(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), new Color(Gold.r, Gold.g, Gold.b, alpha));
            GUI.matrix = m;
        }

        public static void Bar(Rect r, float k, Color fill, int notches = 0, float trail = -1f)
        {
            Rect(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(Iron.r, Iron.g, Iron.b, 0.95f));
            Rect(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(Gold.r * 0.55f, Gold.g * 0.55f, Gold.b * 0.55f, 0.9f));
            Rect(r, new Color(0.05f, 0.03f, 0.03f, 0.95f));
            float fw = r.width * Mathf.Clamp01(k);

            if (trail > k) Rect(new Rect(r.x + fw, r.y, r.width * (Mathf.Clamp01(trail) - Mathf.Clamp01(k)), r.height), new Color(1f, 0.92f, 0.75f, 0.75f));
            Rect(new Rect(r.x, r.y, fw, r.height), fill);
            Rect(new Rect(r.x, r.y, fw, Mathf.Max(1f, r.height * 0.35f)), new Color(1f, 1f, 1f, 0.18f));
            Rect(new Rect(r.x, r.yMax - Mathf.Max(1f, r.height * 0.2f), fw, Mathf.Max(1f, r.height * 0.2f)), new Color(0f, 0f, 0f, 0.25f));
            for (int i = 1; i < notches; i++)
                Rect(new Rect(r.x + r.width * i / notches, r.y, 1f, r.height), new Color(0f, 0f, 0f, 0.35f));
        }

        public enum SweepShape { Ring, Square, SquareWipe, Disc }

        public const float RingInner = 0.84f;
        private const int SweepSteps = 48, SweepSize = 64;
        private static readonly Texture2D[][] sweeps = new Texture2D[4][];

        public static void Sweep(Rect r, float k, Color c, SweepShape shape)
        {
            int step = Mathf.RoundToInt(Mathf.Clamp01(k) * SweepSteps);
            if (step == 0) return;
            var set = sweeps[(int)shape] ??= new Texture2D[SweepSteps + 1];
            var tex = set[step] ??= MakeSweep(step / (float)SweepSteps, shape);
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, tex);
            GUI.color = old;
        }

        public static void Disc(Rect r, Color c) => Sweep(r, 1f, c, SweepShape.Disc);

        public static void Diamond(Vector2 at, float size, Color fill, Color edge)
        {
            var m = GUI.matrix;
            UiScale.Rotate(45f, at);
            Rect(new Rect(at.x - size / 2f - 1f, at.y - size / 2f - 1f, size + 2f, size + 2f), edge);
            Rect(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), fill);
            GUI.matrix = m;
        }

        private static Texture2D MakeSweep(float k, SweepShape shape)
        {
            var tex = new Texture2D(SweepSize, SweepSize, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
            };
            var px = new Color32[SweepSize * SweepSize];
            float half = SweepSize / 2f;
            bool round = shape == SweepShape.Ring || shape == SweepShape.Disc;
            for (int y = 0; y < SweepSize; y++)
                for (int x = 0; x < SweepSize; x++)
                {
                    float dx = x + 0.5f - half, dy = y + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / half;
                    float a = 1f;
                    if (round) a = Mathf.Clamp01((1f - d) * half);
                    if (shape == SweepShape.Ring) a *= Mathf.Clamp01((d - RingInner) * half);
                    if (k < 1f)
                    {
                        float turn = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, 360f) / 360f;
                        bool inside = shape == SweepShape.SquareWipe ? turn >= 1f - k : turn <= k;
                        if (!inside) a = 0f;
                    }
                    px[y * SweepSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        public static GUIStyle Derive(GUIStyle from, Color color, int fontSize = 0, FontStyle? fontStyle = null, TextAnchor? align = null, bool? wrap = null, Font font = null, int slot = 0)
        {
            var key = (from, fontSize, fontStyle.HasValue ? (int)fontStyle.Value : -1, align.HasValue ? (int)align.Value : -1, wrap.HasValue ? (wrap.Value ? 1 : 0) : -1, font, slot);
            if (!derived.TryGetValue(key, out var s))
            {
                if (derived.Count > 400) derived.Clear();
                s = new GUIStyle(from);
                if (fontSize > 0) s.fontSize = fontSize;
                if (fontStyle.HasValue) s.fontStyle = fontStyle.Value;
                if (align.HasValue) s.alignment = align.Value;
                if (wrap.HasValue) s.wordWrap = wrap.Value;
                if (font != null) s.font = font;
                derived[key] = s;
            }
            s.normal.textColor = color;
            return s;
        }
        private static readonly Dictionary<(GUIStyle, int, int, int, int, Font, int), GUIStyle> derived = new Dictionary<(GUIStyle, int, int, int, int, Font, int), GUIStyle>();

        public static string FitCached(ref string lastText, ref string lastFit, string text, GUIStyle style, float width)
        {
            string key = text + "" + Mathf.RoundToInt(width);
            if (key != lastText) { lastText = key; lastFit = Fit(text, style, width); }
            return lastFit;
        }

        private static readonly GUIContent measure = new GUIContent();

        public static float TextWidth(GUIStyle style, string text)
        {
            measure.text = text;
            return style.CalcSize(measure).x;
        }

        public static float TextHeight(GUIStyle style, string text, float width)
        {
            measure.text = text;
            return style.CalcHeight(measure, width);
        }

        public static string Fit(string text, GUIStyle style, float width)
        {
            if (string.IsNullOrEmpty(text) || TextWidth(style, text) <= width) return text;
            int lo = 0, hi = text.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (TextWidth(style, text.Substring(0, mid) + "...") <= width) lo = mid; else hi = mid - 1;
            }
            return text.Substring(0, lo).TrimEnd(' ', ',', '.', ':') + "...";
        }

        public static Color Readable(Color c, float minLum = 0.64f)
        {
            float lum = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
            if (lum >= minLum) return c;
            var o = Color.Lerp(c, Color.white, Mathf.Clamp01((minLum - lum) / Mathf.Max(0.01f, 1f - lum)));
            o.a = c.a;
            return o;
        }

        public static void Shadowed(Rect r, string text, GUIStyle style, float alpha = 1f)
        {
            var c = style.normal.textColor;
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, Derive(style, new Color(0f, 0f, 0f, 0.85f * alpha)));
            GUI.Label(r, text, Derive(style, new Color(c.r, c.g, c.b, alpha)));
        }

        public static void ShadowLabel(Rect r, string text, GUIStyle style, Color shade, float offset)
        {
            var keep = style.normal.textColor;
            style.normal.textColor = shade;
            GUI.Label(new Rect(r.x + offset, r.y + offset, r.width, r.height), text, style);
            style.normal.textColor = keep;
            GUI.Label(r, text, style);
        }

        private static GUIStyle MakeButton(int size)
        {
            var s = new GUIStyle(GUI.skin.button) { fontSize = size, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };

            s.normal.background = Framed(new Color(0.09f, 0.065f, 0.05f, 0.95f), new Color(0.55f, 0.42f, 0.2f, 0.9f));
            s.hover.background = Framed(new Color(0.28f, 0.17f, 0.08f, 0.97f), new Color(0.95f, 0.75f, 0.36f, 1f));
            s.active.background = Framed(new Color(0.5f, 0.3f, 0.12f, 1f), new Color(1f, 0.85f, 0.45f, 1f));
            s.onNormal.background = s.normal.background;
            s.normal.textColor = new Color(0.9f, 0.85f, 0.75f);
            s.hover.textColor = s.active.textColor = Color.white;
            s.border = new RectOffset(1, 1, 1, 1);
            return s;
        }

        private static GUIStyle MakeLabel(int size, TextAnchor anchor, Color color, FontStyle fs, bool wrap = false)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, fontStyle = fs, wordWrap = wrap, richText = true, clipping = TextClipping.Overflow };
            s.normal.textColor = color;
            return s;
        }

        private static Texture2D Framed(Color fill, Color edge)
        {
            var t = new Texture2D(3, 3) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 3; y++)
                    t.SetPixel(x, y, x == 1 && y == 1 ? fill : edge);
            t.Apply();
            return t;
        }

        private static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
