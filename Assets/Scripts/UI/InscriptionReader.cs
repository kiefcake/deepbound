using Deepbound.World;
using UnityEngine;

namespace Deepbound.UI
{
    public class InscriptionReader : MonoBehaviour
    {
        private const float Dwell = 0.35f, FadeIn = 0.5f, FadeOut = 0.35f, Width = 620f;

        private static readonly Color Carved = new Color(0.86f, 0.8f, 0.66f), Under = new Color(0.72f, 0.69f, 0.64f), Shade = new Color(0f, 0f, 0f, 0.85f);

        private string looking, shown;
        private float lookingSince, alpha;

        public static string Current { get; private set; }

        private void Update()
        {
            var cam = Art.ViewCamera.Current;
            string seen = cam != null && !DungeonDirector.InLobby && !GameHud.MenuOpen && !PauseMenu.Open
                ? DungeonBuilder.InscriptionSeen(cam.transform.position, cam.transform.forward) : null;
            if (seen != looking) { looking = seen; lookingSince = Time.time; }
            bool reading = looking != null && Time.time - lookingSince >= Dwell;
            if (reading && shown != looking) { shown = looking; alpha = 0f; }
            alpha = Mathf.MoveTowards(alpha, reading ? 1f : 0f, Time.deltaTime / (reading ? FadeIn : FadeOut));
            if (alpha <= 0f) shown = null;
            Current = alpha > 0.5f ? shown : null;
        }

        private void OnGUI()
        {
            if (shown == null || alpha <= 0f || GameHud.PhotoMode || GameHud.Cinematic || GameHud.MenuOpen || PauseMenu.Open) return;
            UiTimer.Begin();
            UiSkin.Apply();
            useGUILayout = false;
            int split = shown.IndexOf('\n');
            string head = split < 0 ? shown : shown.Substring(0, split), body = split < 0 ? null : shown.Substring(split + 1);
            float x = (UiScale.W - Width) / 2f, y = UiScale.H * 0.66f;
            var headStyle = UiSkin.Derive(UiSkin.Body, Carved * new Color(1f, 1f, 1f, alpha), 17, FontStyle.Bold, TextAnchor.UpperCenter, true);
            Shadowed(new Rect(x, y, Width, 26f), head, headStyle, alpha);
            if (body != null)
            {
                var bodyStyle = UiSkin.Derive(UiSkin.Body, Under * new Color(1f, 1f, 1f, alpha), 15, FontStyle.Italic, TextAnchor.UpperCenter, true);
                Shadowed(new Rect(x, y + 28f, Width, 44f), body, bodyStyle, alpha);
            }
            UiTimer.Mark("InscriptionReader");
        }

        private static void Shadowed(Rect r, string text, GUIStyle style, float alpha)
        {
            var keep = style.normal.textColor;
            style.normal.textColor = Shade * new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, style);
            style.normal.textColor = keep;
            GUI.Label(r, text, style);
        }
    }
}
