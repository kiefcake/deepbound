using System.Collections.Generic;
using Deepbound.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepbound.UI
{
    public class ChatBox : MonoBehaviour
    {
        public static bool Typing { get; private set; }
        public const int MaxLength = 140;

        private struct Line { public string Who; public Color Color; public string Text; public float At; }
        private static readonly List<Line> lines = new List<Line>();
        private string draft = "";
        private bool focusNext;
        private float reopenAfter, enableKeysAt = -1f;
        private const float ShowSeconds = 12f;
        private const int Visible = 7;
        private const float FeedFloor = 0.64f;
        private static readonly GUIContent measure = new GUIContent();

        public static void Add(string who, Color color, string text)
        {
            lines.Add(new Line { Who = who, Color = color, Text = text, At = Time.time });
            EventLog.Note(string.IsNullOrEmpty(who) ? text : who + ": " + text, color);
            if (lines.Count > 40) lines.RemoveAt(0);
            if (NetworkPlayer.Local != null) Art.Sfx.Play2D(Art.Sound.Card, 0.25f);
        }

        public static string Last => lines.Count > 0 ? lines[lines.Count - 1].Text : null;
        public static bool Heard(string text) { foreach (var l in lines) if (l.Text == text) return true; return false; }

        private void Update()
        {
            if (enableKeysAt > 0f && Time.time >= enableKeysAt)
            {
                enableKeysAt = -1f;
                if (Keyboard.current != null && !Keyboard.current.enabled) InputSystem.EnableDevice(Keyboard.current);
            }
            var me = NetworkPlayer.Local;
            if (me == null) { if (Typing) Close(); return; }
            if (Time.time < reopenAfter) return;

            var kb = Keyboard.current;
            if (!Typing && kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.slashKey.wasPressedThisFrame)
                && !PauseMenu.Open && !CharacterSelect.Open && !Wardrobe.Open && !World.BlackjackTable.LocalOpen && !World.PokerDiceTable.LocalSeated)
                Open(kb.slashKey.wasPressedThisFrame ? "/" : "");
        }

        private void Open(string start)
        {
            Typing = true;
            draft = start;
            focusNext = true;
            if (Keyboard.current != null) InputSystem.DisableDevice(Keyboard.current);
        }

        private void Close()
        {
            Typing = false;
            draft = "";
            enableKeysAt = Time.time + 0.2f;
            reopenAfter = Time.time + 0.35f;
        }

        private void OnDestroy() => lines.Clear();

        private void OnDisable()
        {
            if (Typing) Close();
            if (Keyboard.current != null && !Keyboard.current.enabled) InputSystem.EnableDevice(Keyboard.current);
        }
        private void OnApplicationFocus(bool focus) { if (!focus && Typing) Close(); }

                private void OnGUI()
        {
            UiTimer.Begin();
            OnGUIBody();
            UiTimer.Mark("ChatBox");
        }

        private void OnGUIBody()
        {
            useGUILayout = false;
            if (NetworkPlayer.Local == null) return;
            UiSkin.Apply();
            float w = UiScale.W, h = UiScale.H;
            float x = 18f, bottom = h - 168f, width = Mathf.Min(460f, w * 0.38f);
            GUI.depth = -3;

            int shown = 0;
            float now = Time.time;
            bool hidden = !Typing && (EventLog.Showing || GameHud.PanelShowing || GameHud.MenuOpen || PauseMenu.Open);
            float top = Typing ? 0f : h * FeedFloor;
            var body = UiSkin.Derive(UiSkin.Small, new Color(0.93f, 0.9f, 0.84f), fontSize: 14, wrap: true, slot: 310);
            for (int i = lines.Count - 1; i >= 0 && shown < Visible && !hidden; i--)
            {
                var l = lines[i];
                float age = now - l.At;
                if (!Typing && age > ShowSeconds) break;
                float alpha = Typing ? 1f : Mathf.Clamp01((ShowSeconds - age) / 2f);
                measure.text = l.Who + ":  " + l.Text;
                float lh = body.CalcHeight(measure, width - 12f);
                if (bottom - lh - 2f < top) break;
                bottom -= lh + 2f;
                UiSkin.Rect(new Rect(x - 4, bottom - 1, width + 8, lh + 2), new Color(0f, 0f, 0f, (Typing ? 0.55f : 0.35f) * alpha));
                var nameStyle = UiSkin.Derive(body, new Color(l.Color.r, l.Color.g, l.Color.b, alpha), fontStyle: FontStyle.Bold, slot: 311);
                GUI.Label(new Rect(x, bottom, width - 12f, lh), l.Who + ":", nameStyle);
                var textStyle = UiSkin.Derive(body, new Color(0.93f, 0.9f, 0.84f, alpha), slot: 312);
                GUI.Label(new Rect(x, bottom, width - 12f, lh), PadFor(l.Who, nameStyle, textStyle) + l.Text, textStyle);
                shown++;
            }

            if (!Typing) return;

            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
            {
                var text = draft.Trim();
                if (text.Length > 0) NetworkPlayer.Local.ChatRpc(text.Length > MaxLength ? text.Substring(0, MaxLength) : text);
                e.Use();
                Close();
                return;
            }
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { e.Use(); Close(); return; }
            var field = new Rect(x - 4, h - 162f, width + 8, 26f);
            UiSkin.Rect(field, new Color(0f, 0f, 0f, 0.75f));
            GUI.Label(new Rect(x, h - 160f, 60f, 22f), "Say:", UiSkin.Derive(UiSkin.Small, UiSkin.Gold, fontStyle: FontStyle.Bold));
            GUI.SetNextControlName("ChatField");
            draft = GUI.TextField(new Rect(x + 40f, h - 160f, width - 40f, 22f), draft, MaxLength, UiSkin.Derive(GUI.skin.textField, GUI.skin.textField.normal.textColor, fontSize: 14));
            if (focusNext) { GUI.FocusControl("ChatField"); focusNext = false; }
            GUI.Label(new Rect(x, h - 134f, width, 18f), "Enter to send   ·   Esc to cancel", UiSkin.Derive(UiSkin.Small, new Color(1f, 1f, 1f, 0.45f), fontSize: 11));
        }

        private static string PadFor(string who, GUIStyle name, GUIStyle body)
        {
            float target = name.CalcSize(new GUIContent(who + ":  ")).x;
            float space = Mathf.Max(1f, body.CalcSize(new GUIContent(" ")).x);
            return new string(' ', Mathf.CeilToInt(target / space));
        }
    }
}
