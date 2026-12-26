using Deepbound.Networking;
using Unity.Netcode;
using UnityEngine;
using Deepbound.Core;

namespace Deepbound.UI
{
    public class TitleScreen : MonoBehaviour
    {
        private enum Page { Main, Join, Options, Address, Credits }

        private static bool splashDone;
        private float pageAt;
        private float creditsAt;
        private string[] credits;

        private NetworkLauncher launcher;
        private Page page;
        private string address = "127.0.0.1";
        private float shownAt;

        public void Init(NetworkLauncher owner)
        {
            launcher = owner;
            shownAt = Time.time;
            if (!NetworkLauncher.TestRun) address = Prefs.GetString(NetworkLauncher.LastAddressKey, address);
            Settings.Apply();
        }

        private bool Connected => NetworkManager.Singleton != null && (NetworkManager.Singleton.IsClient || NetworkManager.Singleton.IsServer);

        private void LateUpdate() => useGUILayout = launcher != null && !Connected;

        private void OnGUI()
        {
            UiSkin.Apply();
            if (launcher == null || Connected || !useGUILayout) return;
            float w = UiScale.W, h = UiScale.H;
            if (NetworkLauncher.TestRun) splashDone = true;
            if (!splashDone) { DrawSplash(w, h); return; }
            var ev = Event.current;
            if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape && page != Page.Main)
            {
                page = page == Page.Address ? Page.Join : Page.Main;
                pageAt = Time.time;
                Art.Sfx.Play2D(Art.Sound.UiClose, 0.6f);
                ev.Use();
            }
            if (page == Page.Credits) { DrawCredits(w, h); return; }
            float fade = Mathf.Clamp01((Time.time - shownAt) / 1.2f);

            UiSkin.Shade(new Rect(0, 0, w * 0.5f, h), new Color(0f, 0f, 0f, 0.6f * fade), featherRight: w * 0.16f);
            UiSkin.Shade(new Rect(0, 0, w, h * 0.16f), new Color(0f, 0f, 0f, 0.3f * fade), featherBottom: h * 0.08f);

            float left = Mathf.Max(40f, w * 0.06f);
            UiSkin.Shadowed(new Rect(left - 20, h * 0.12f, 560, 90), "DEEPBOUND", UiSkin.Derive(UiSkin.Title, UiSkin.Title.normal.textColor, align: TextAnchor.MiddleLeft), fade);
            UiSkin.Shadowed(new Rect(left, h * 0.12f + 84, 560, 30), "Descend together. Nothing comes back up but your name.",
                UiSkin.Derive(UiSkin.Body, UiSkin.Body.normal.textColor, fontSize: 17, fontStyle: FontStyle.Italic), fade);
            UiSkin.Ornament(left, h * 0.12f + 122f, 420f, fade);

            if (page == Page.Options)
            {
                var box = new Rect(w / 2f - 390, h / 2f - 335, 780, 680);
                UiSkin.Panel(new Rect(box.x - 20, box.y - 20, box.width + 40, box.height + 40), 0.95f);
                GUILayout.BeginArea(box);
                GUILayout.Label("OPTIONS", UiSkin.Derive(UiSkin.Heading, UiSkin.Heading.normal.textColor, fontSize: 30, align: TextAnchor.MiddleCenter));
                GUILayout.Space(14);
                OptionsPanel.Draw();
                GUILayout.FlexibleSpace();
                if (UiSkin.Btn("BACK", UiSkin.Button, GUILayout.Height(42))) page = Page.Main;
                GUILayout.EndArea();
                return;
            }

            var area = new Rect(left, h * 0.33f, 360, h * 0.62f);
            GUILayout.BeginArea(area);
            switch (page)
            {
                case Page.Main: DrawMain(); break;
                case Page.Join: if (SteamPlatform.Ready) DrawSteamJoin(); else DrawJoin(); break;
                case Page.Address: DrawJoin(); break;
            }

            if (!string.IsNullOrEmpty(launcher.Status))
            {
                GUILayout.Space(12);
                GUILayout.Label(launcher.Status, UiSkin.Derive(UiSkin.Body, UiSkin.Ember));
            }
            GUILayout.EndArea();

            if (page == Page.Main) DrawWhatsNew(w, h, fade);

            GUI.Label(new Rect(w - 330, h - 34, 310, 24), "1-4 player co-op  ·  prototype build",
                UiSkin.Derive(UiSkin.Small, UiSkin.Small.normal.textColor, align: TextAnchor.LowerRight));
        }

        private static readonly string[] WhatsNew =
        {
            "Seven bosses have new models, and every boss moves and spaces itself better",
            "Four omens change a whole floor: Blood Moon, Famine, Glass Bones and Avarice",
            "Foes have new projectile attacks and stand still while they wind up",
            "New shaped rooms: terraces, ramparts, ziggurats and more",
            "Quests are one hunt or one fetch, marked on the map, with no penalty for leaving them",
            "Upgrade anywhere in camp, and rank up your ultimate",
            "Party members can see what you carry: torches, banners, stones and relics",
            "Camp smithy, counters, seats and townsfolk rebuilt",
        };

        private const float WhatsNewWidth = 500f, WhatsNewLine = 13f;

        private static void DrawWhatsNew(float w, float h, float fade)
        {
            var title = UiSkin.Derive(UiSkin.Small, new Color(UiSkin.Gold.r, UiSkin.Gold.g, UiSkin.Gold.b, fade), fontSize: 14, fontStyle: FontStyle.Bold, slot: 1);
            var line = UiSkin.Derive(UiSkin.Small, new Color(0.9f, 0.86f, 0.78f, fade), fontSize: (int)WhatsNewLine, wrap: true, slot: 1);
            float textW = WhatsNewWidth - 32f, body = 0f;
            for (int i = 0; i < WhatsNew.Length; i++) body += UiSkin.TextHeight(line, "-  " + WhatsNew[i], textW) + 4f;
            float ch = 44f + body;
            var r = new Rect(w - WhatsNewWidth - 40f, h - ch - 70f, WhatsNewWidth, ch);
            UiSkin.Rect(r, new Color(0f, 0f, 0f, 0.55f * fade));
            UiSkin.Rect(new Rect(r.x, r.y, 3, r.height), new Color(UiSkin.Gold.r, UiSkin.Gold.g, UiSkin.Gold.b, fade));
            GUI.Label(new Rect(r.x + 16, r.y + 10, textW, 22), "NEW IN THIS BUILD", title);
            float y = r.y + 36f;
            for (int i = 0; i < WhatsNew.Length; i++)
            {
                string entry = "-  " + WhatsNew[i];
                float lh = UiSkin.TextHeight(line, entry, textW);
                GUI.Label(new Rect(r.x + 16, y, textW, lh), entry, line);
                y += lh + 4f;
            }
        }

        private void DrawSplash(float w, float h)
        {
            float t = Time.time - shownAt;
            float black = 1f - Mathf.Clamp01((t - 1.6f) / 1.4f) * 0.55f;
            UiSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, black));
            float ta = Mathf.Clamp01((t - 0.3f) / 1.2f);
            float rise = (1f - Mathf.SmoothStep(0f, 1f, ta)) * 24f;
            UiSkin.Shadowed(new Rect(0, h * 0.36f + rise, w, 100), "DEEPBOUND", UiSkin.Derive(UiSkin.Title, UiSkin.Title.normal.textColor, fontSize: 92, align: TextAnchor.MiddleCenter), ta);
            UiSkin.Ornament(w / 2f - 240f, h * 0.36f + 104f + rise, 480f, ta);
            GUI.Label(new Rect(0, h * 0.36f + 116 + rise, w, 30), "Descend together. Nothing comes back up but your name.",
                UiSkin.Derive(UiSkin.Body, new Color(0.9f, 0.86f, 0.78f, ta), fontSize: 18, fontStyle: FontStyle.Italic, align: TextAnchor.MiddleCenter));
            if (t > 2.2f)
            {
                float pulse = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin((t - 2.2f) * 3f));
                GUI.Label(new Rect(0, h * 0.78f, w, 30), "PRESS ANY KEY", UiSkin.Derive(UiSkin.Heading, new Color(UiSkin.Gold.r, UiSkin.Gold.g, UiSkin.Gold.b, pulse * Mathf.Clamp01((t - 2.2f) / 0.6f)), fontSize: 20, align: TextAnchor.MiddleCenter));
            }
            var e = Event.current;
            if (t > 0.6f && (e.type == EventType.KeyDown || e.type == EventType.MouseDown))
            {
                splashDone = true;
                shownAt = pageAt = Time.time;
                Art.Sfx.Play2D(Art.Sound.UiOpen, 0.8f);
                e.Use();
            }
        }

        private bool Entry(int i, string text, GUIStyle style, float height)
        {
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - Mathf.Max(shownAt, pageAt) - 0.15f - i * 0.07f) / 0.35f));
            var was = GUI.color;
            GUI.color = new Color(was.r, was.g, was.b, was.a * k);
            GUILayout.BeginHorizontal();
            GUILayout.Space((1f - k) * -36f + 0.01f);
            bool hit = UiSkin.Btn(text, style, GUILayout.Height(height)) && k > 0.6f;
            GUILayout.EndHorizontal();
            GUI.color = was;
            return hit;
        }

        private void DrawCredits(float w, float h)
        {
            if (credits == null)
            {
                var ta = Resources.Load<TextAsset>("Credits");
                credits = ta != null ? ta.text.Replace("\r", "").Split('\n') : new[] { "#DEEPBOUND", "Thank you for playing." };
            }
            UiSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.82f));
            float t = Time.time - creditsAt;
            float y = h + 10f - t * 42f;
            float total = 0f;
            foreach (var l in credits)
            {
                bool head = l.StartsWith("#");
                float lh = head ? 52f : l.Length == 0 ? 14f : 24f;
                if (y > -60f && y < h + 10f && l.Length > 0)
                {
                    float edge = Mathf.Clamp01(Mathf.Min(y / (h * 0.15f), (h - y) / (h * 0.15f)));
                    var st = head ? UiSkin.Derive(UiSkin.Heading, new Color(UiSkin.Gold.r, UiSkin.Gold.g, UiSkin.Gold.b, edge), fontSize: l == "#DEEPBOUND" ? 48 : 24, align: TextAnchor.MiddleCenter)
                        : UiSkin.Derive(UiSkin.Body, new Color(0.88f, 0.85f, 0.8f, edge), fontSize: 16, align: TextAnchor.MiddleCenter);
                    GUI.Label(new Rect(0, y, w, lh), head ? l.Substring(1).ToUpperInvariant() : l, st);
                }
                y += lh;
                total += lh;
            }
            GUI.Label(new Rect(0, h - 30, w - 20, 22), "Any key: back", UiSkin.Derive(UiSkin.Small, UiSkin.Small.normal.textColor, align: TextAnchor.MiddleRight));
            var e = Event.current;
            if ((t > 0.4f && (e.type == EventType.KeyDown || e.type == EventType.MouseDown)) || y < -80f)
            {
                page = Page.Main;
                pageAt = Time.time;
                if (e.type == EventType.KeyDown || e.type == EventType.MouseDown) e.Use();
            }
        }

        private void DrawMain()
        {
            if (Entry(0, "PLAY", UiSkin.ButtonBig, 58)) { World.DungeonDirector.TutorialPending = false; launcher.StartHost(); }
            GUILayout.Label(SteamPlatform.Ready ? "Host a party. Invite Steam friends from the pause menu (Esc)." : "Host a new party. Friends join you by your address.", UiSkin.Small);

            if (SteamPlatform.Ready && SteamPlatform.Instance.Invites.Count > 0) { GUILayout.Space(8); FriendsPanel.DrawInvites(); }
            GUILayout.Space(10);
            if (Entry(1, "THE PROVING PATH", UiSkin.Button, 44)) { World.DungeonDirector.TutorialPending = true; launcher.StartHost(); }
            GUILayout.Label("A short guided descent: the controls, the fight and the guardian.", UiSkin.Small);
            GUILayout.Space(6);
            if (Entry(2, "JOIN A PARTY", UiSkin.Button, 44)) { page = Page.Join; pageAt = Time.time; }
            GUILayout.Space(6);
            if (Entry(3, "OPTIONS", UiSkin.Button, 44)) { page = Page.Options; pageAt = Time.time; }
            GUILayout.Space(6);
            if (Entry(4, "CREDITS", UiSkin.Button, 44)) { page = Page.Credits; creditsAt = pageAt = Time.time; }
            GUILayout.Space(6);
            if (Entry(5, "QUIT", UiSkin.Button, 44)) Application.Quit();
            GUILayout.Space(8);
            GUILayout.Label(SteamPlatform.Ready ? "Steam: playing as " + SteamPlatform.MyName : "Steam: off (" + (string.IsNullOrEmpty(SteamPlatform.Problem) ? "test run" : SteamPlatform.Problem) + ") - parties use addresses",
                UiSkin.Derive(UiSkin.Small, UiSkin.Small.normal.textColor, wrap: true));
        }

        private void DrawSteamJoin()
        {
            GUILayout.Label("JOIN A FRIEND", UiSkin.Heading);
            GUILayout.Label("Friends hosting Deepbound appear here. Or accept their invite - here, or in Steam.", UiSkin.Small);
            GUILayout.Space(6);
            FriendsPanel.DrawInvites();
            FriendsPanel.DrawJoinList(Mathf.Clamp(UiScale.H * 0.22f, 120f, 260f));
            GUILayout.Space(8);
            if (UiSkin.Btn("JOIN BY ADDRESS", UiSkin.Button, GUILayout.Height(36))) page = Page.Address;
            GUILayout.Space(4);
            if (UiSkin.Btn("HOST BY ADDRESS (LAN / VPN)", UiSkin.Button, GUILayout.Height(36))) launcher.StartHostByAddress();
            GUILayout.Space(6);
            if (UiSkin.Btn("BACK", UiSkin.Button, GUILayout.Height(38))) page = Page.Main;
        }

        private void DrawJoin()
        {
            GUILayout.Label("JOIN A PARTY", UiSkin.Heading);
            GUILayout.Label("Your friend's address. When they host, their pause menu (Esc) shows it with a Copy button.", UiSkin.Small);
            GUILayout.Space(6);
            address = GUILayout.TextField(address, UiSkin.Field, GUILayout.Height(40));
            GUILayout.Space(8);
            if (UiSkin.Btn("CONNECT", UiSkin.ButtonBig, GUILayout.Height(52))) launcher.StartClient(address);
            GUILayout.Space(4);
            if (UiSkin.Btn("Paste", UiSkin.Button, GUILayout.Height(30)) && !string.IsNullOrEmpty(GUIUtility.systemCopyBuffer)) address = GUIUtility.systemCopyBuffer.Trim();
            GUILayout.Space(4);
            GUILayout.Label("Same house: their 192.168... address. Over the internet: the address their pause menu shows (their router opens the port by itself if it allows it). " +
                            "If that fails, both install Tailscale or Radmin VPN and use the address it gives. You both need the same build.", UiSkin.Derive(UiSkin.Small, UiSkin.Small.normal.textColor, wrap: true));
            GUILayout.Space(6);
            if (UiSkin.Btn("BACK", UiSkin.Button, GUILayout.Height(38))) page = page == Page.Address ? Page.Join : Page.Main;
        }
    }
}
