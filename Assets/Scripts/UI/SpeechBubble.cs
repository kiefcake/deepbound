using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.UI
{
    public static class SpeechBubble
    {
        public const float Width = 280f;
        private const float Gap = 4f, Pad = 8f, NameHeight = 18f, MaxNudges = 8;

        private static readonly List<Rect> placed = new List<Rect>();
        private static readonly GUIContent measure = new GUIContent();
        private static int placedFrame = -1;
        private static EventType placedEvent;

        public static void Draw(float x, float bottom, string speaker, string text, float alpha, float width = Width)
        {
            if (GameHud.CardShowing) return;
            var ev = Event.current.type;
            if (placedFrame != Time.frameCount || placedEvent != ev)
            {
                placed.Clear();
                placedFrame = Time.frameCount;
                placedEvent = ev;
            }
            bool aside = text.StartsWith("*");
            var body = UiSkin.Derive(UiSkin.Small, new Color(0.95f, 0.92f, 0.85f, alpha), fontSize: 13, fontStyle: aside ? FontStyle.Italic : FontStyle.Normal, align: TextAnchor.UpperCenter, wrap: true, slot: 300);
            var title = UiSkin.Derive(UiSkin.Small, new Color(UiSkin.Gold.r, UiSkin.Gold.g, UiSkin.Gold.b, alpha), fontStyle: FontStyle.Bold, align: TextAnchor.UpperCenter, slot: 300);
            measure.text = text;
            float height = body.CalcHeight(measure, width - Pad * 2f) + NameHeight + Pad;
            var r = new Rect(x - width / 2f, bottom - height, width, height);
            for (int i = 0; i < MaxNudges; i++)
            {
                bool moved = false;
                foreach (var p in placed)
                    if (p.Overlaps(r)) { r.y = p.y - height - Gap; moved = true; }
                if (!moved) break;
            }
            placed.Add(r);
            UiSkin.Rect(r, new Color(0.04f, 0.035f, 0.03f, 0.78f * alpha));
            GUI.Label(new Rect(r.x + Pad, r.y + 4f, width - Pad * 2f, NameHeight), speaker.ToUpperInvariant(), title);
            GUI.Label(new Rect(r.x + Pad, r.y + NameHeight + 4f, width - Pad * 2f, height - NameHeight - 6f), text, body);
        }
    }
}
