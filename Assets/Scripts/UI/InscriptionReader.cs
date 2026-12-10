using Deepbound.World;
using UnityEngine;

namespace Deepbound.UI
{
    public class InscriptionReader : MonoBehaviour
    {
        private const float Dwell = 0.35f, FadeIn = 0.5f, FadeOut = 0.35f, Width = 620f;

        private static readonly Color Carved = new Color(0.86f, 0.8f, 0.66f), Under = new Color(0.9f, 0.86f, 0.78f), Shade = new Color(0f, 0f, 0f, 0.85f), Backing = new Color(0.03f, 0.025f, 0.02f, 0.55f);

        private readonly GUIContent measure = new GUIContent();

        private string looking, shown;
        private float lookingSince, alpha;

        public static string Current { get; private set; }

        public static readonly System.Collections.Generic.HashSet<string> Read = new System.Collections.Generic.HashSet<string>();

        private const string ReadKey = "deepbound.inscriptions";
        private static int? savedBits;
        private static int testBits;

        private static int ReadBits => Progression.Deeds.TestMode ? testBits : savedBits ??= Core.Prefs.GetInt(ReadKey, 0);

        public static int ReadCount
        {
            get
            {
                int n = 0;
                for (int bits = ReadBits; bits != 0; bits &= bits - 1) n++;
                return n;
            }
        }

        public static void ResetTest() { testBits = 0; Read.Clear(); }

        public static bool Remember(string text)
        {
            int id = DungeonBuilder.InscriptionId(text);
            bool fresh = Read.Add(text);
            if (id < 0 || id > 30 || (ReadBits & (1 << id)) != 0) return fresh;
            if (Progression.Deeds.TestMode) testBits |= 1 << id;
            else
            {
                savedBits = ReadBits | (1 << id);
                Core.Prefs.SetInt(ReadKey, savedBits.Value);
                Core.Prefs.Save();
            }
            return true;
        }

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
            if (Current != null && !Read.Contains(Current)) Remember(Current);
        }

        private void OnGUI()
        {
            useGUILayout = false;
            if (shown == null || alpha <= 0f || GameHud.PhotoMode || GameHud.Cinematic || GameHud.MenuOpen || PauseMenu.Open) return;
            UiTimer.Begin();
            UiSkin.Apply();
            int split = shown.IndexOf('\n');
            string head = split < 0 ? shown : shown.Substring(0, split), body = split < 0 ? null : shown.Substring(split + 1);
            float x = (UiScale.W - Width) / 2f, y = UiScale.H * 0.66f;
            var headStyle = UiSkin.Derive(UiSkin.Body, Carved * new Color(1f, 1f, 1f, alpha), 17, FontStyle.Bold, TextAnchor.UpperCenter, true);
            var bodyStyle = UiSkin.Derive(UiSkin.Body, Under * new Color(1f, 1f, 1f, alpha), 15, FontStyle.Italic, TextAnchor.UpperCenter, true);
            measure.text = head;
            float wide = headStyle.CalcSize(measure).x;
            float bodyHeight = 0f;
            if (body != null)
            {
                measure.text = body;
                wide = Mathf.Max(wide, Mathf.Min(bodyStyle.CalcSize(measure).x, Width));
                bodyHeight = bodyStyle.CalcHeight(measure, Width);
            }
            float band = Mathf.Min(wide, Width) + 56f;
            UiSkin.Rect(new Rect((UiScale.W - band) / 2f, y - 8f, band, 36f + bodyHeight), Backing * new Color(1f, 1f, 1f, alpha));
            Shadowed(new Rect(x, y, Width, 26f), head, headStyle, alpha);
            if (body != null) Shadowed(new Rect(x, y + 27f, Width, bodyHeight + 4f), body, bodyStyle, alpha);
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
