using System.Collections.Generic;
using Deepbound.Player;
using UnityEngine;

namespace Deepbound.UI
{
    public class EventLog : MonoBehaviour
    {
        public const int Capacity = 80, VisibleRows = 18;
        public const float RowHeight = 22f, PanelWidth = 560f, TopMargin = 20f, ChatClearance = 190f, PanelChrome = 80f;

        private struct Entry { public string Text; public Color Color; public float At; }

        private static readonly List<Entry> entries = new List<Entry>();
        private static EventLog instance;

        public static bool Showing { get; private set; }
        public static int Count => entries.Count;

        private int scroll, shownRows = VisibleRows;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null || Application.isBatchMode) return;
            var go = new GameObject("EventLog");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<EventLog>();
        }

        private void OnEnable() => GameHud.Heard += OnHeard;

        private void OnDisable() => GameHud.Heard -= OnHeard;

        private static void OnHeard(string kind, string text)
        {
            Color c = kind switch
            {
                "card" => new Color(1f, 0.85f, 0.45f),
                "pickup" => new Color(0.7f, 0.95f, 0.6f),
                "tip" => new Color(0.6f, 0.85f, 1f),
                "folk" => new Color(0.9f, 0.78f, 0.6f),
                _ => new Color(0.92f, 0.9f, 0.86f),
            };
            Note(text, c);
        }

        public static void Note(string text, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (entries.Count > 0 && entries[entries.Count - 1].Text == text && Time.time - entries[entries.Count - 1].At < 1f) return;
            entries.Add(new Entry { Text = text, Color = color, At = Time.time });
            if (entries.Count > Capacity) entries.RemoveAt(0);
        }

        private void Update()
        {
            if (NetworkPlayer.Local == null) { Showing = false; return; }
            if (Binds.Down(Bind.History) && !ChatBox.Typing) { Showing = !Showing; scroll = 0; }
            if (!Showing) return;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return;
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel > 0.1f) scroll = Mathf.Min(scroll + 2, Mathf.Max(0, entries.Count - shownRows));
            else if (wheel < -0.1f) scroll = Mathf.Max(0, scroll - 2);
        }

        private static string Ago(float seconds)
        {
            int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return s < 60 ? s + "s" : (s / 60) + "m" + (s % 60).ToString("00");
        }

        private void OnGUI()
        {
            useGUILayout = false;
            if (!Showing || NetworkPlayer.Local == null) return;
            UiSkin.Apply();
            GUI.depth = -8;
            float h = UiScale.H, floor = h - ChatClearance;
            int fits = Mathf.Max(1, Mathf.FloorToInt((floor - TopMargin - PanelChrome) / RowHeight));
            int rows = Mathf.Min(Mathf.Min(VisibleRows, fits), Mathf.Max(1, entries.Count));
            shownRows = rows;
            float ph = PanelChrome + rows * RowHeight;
            float x = 24f, y = Mathf.Clamp(h * 0.45f - ph / 2f, TopMargin, Mathf.Max(TopMargin, floor - ph));
            GUI.color = new Color(0f, 0f, 0f, 0.82f);
            GUI.DrawTexture(new Rect(x, y, PanelWidth, ph), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + 14f, y + 10f, PanelWidth - 28f, 24f), "RECENT EVENTS", UiSkin.Derive(UiSkin.Heading, UiSkin.Gold, fontSize: 18));
            var hint = UiSkin.Derive(UiSkin.Small, new Color(1f, 1f, 1f, 0.5f), align: TextAnchor.UpperRight, wrap: false);
            GUI.Label(new Rect(x + 14f, y + 14f, PanelWidth - 28f, 20f), Binds.Live(Bind.History) + " close   wheel scroll", hint);
            if (entries.Count == 0)
            {
                GUI.Label(new Rect(x + 14f, y + 46f, PanelWidth - 28f, RowHeight), "Nothing yet.", UiSkin.Small);
                return;
            }
            int last = entries.Count - 1 - scroll;
            int first = Mathf.Max(0, last - rows + 1);
            float ry = y + 46f;
            var time = UiSkin.Derive(UiSkin.Small, new Color(1f, 1f, 1f, 0.45f), align: TextAnchor.UpperRight, wrap: false);
            for (int i = first; i <= last; i++)
            {
                var e = entries[i];
                var style = UiSkin.Derive(UiSkin.Small, e.Color, fontSize: 14, wrap: false);
                GUI.Label(new Rect(x + 14f, ry, PanelWidth - 84f, RowHeight), UiSkin.Fit(e.Text, style, PanelWidth - 84f), style);
                GUI.Label(new Rect(x + PanelWidth - 70f, ry, 56f, RowHeight), Ago(Time.time - e.At), time);
                ry += RowHeight;
            }
            if (scroll > 0) GUI.Label(new Rect(x + 14f, ry + 2f, PanelWidth - 28f, 20f), "+" + scroll + " newer below", hint);
        }
    }
}
