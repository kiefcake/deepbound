using System.Collections.Generic;
using Deepbound.Classes;
using Deepbound.Combat;
using Deepbound.Core;
using Deepbound.Loot;
using Deepbound.Progression;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepbound.UI
{
    public class GameHud : MonoBehaviour
    {
        private NetworkPlayer player;
        private Health health;
        private PlayerLife life;
        private readonly List<AbilityView> abilities = new List<AbilityView>();
        private PlayerProgress progress;

        public static bool MenuOpen { get; private set; }

        public static bool SeatedGame => BlackjackTable.LocalOpen || PokerDiceTable.LocalSeated;

        public static bool PanelShowing { get; private set; }

        private bool shopOpen, forgeOpen, invOpen, runeOpen;

        public void DebugOpenInventory(bool open) => invOpen = open;
        public void DebugInventoryTab(int tab) => invTab = tab;
        public static bool InventoryOpen { get; private set; }

        public void DebugOpenForge(int tab = 0) { forgeOpen = true; forgeTab = (ForgeTab)tab; }
        public bool DebugForgeOpen => forgeOpen;
        public int DebugForgeTab => (int)forgeTab;
        public bool DebugRunesOpen => runeOpen;
        public Shop.Vendor? DebugShopOpen => shopOpen ? shopVendor : (Shop.Vendor?)null;

        public void DebugUseStation(CampStations.Job j) => UseStation(j);

        public enum ForgeTab { Anvil, Grindstone, Hearth }
        private ForgeTab forgeTab;

        public void DebugCloseMenus() { shopOpen = forgeOpen = invOpen = runeOpen = false; }
        public void DebugOpenRunewright() { runeOpen = true; shopOpen = forgeOpen = false; }
        public void DebugOpenShop(Shop.Vendor vendor = Shop.Vendor.Merchant) { shopOpen = true; forgeOpen = false; shopVendor = vendor; }

        private Shop.Vendor shopVendor;

        public static bool DebugShowStats;
        private bool statsHeld;

        private struct FeedLine { public string Text; public Color Color; public float Time; public int Count; }
        private static readonly List<FeedLine> FeedLines = new List<FeedLine>();

        private static string cardTitle, cardSub;
        private static float cardUntil;

        private static Color cardColor = new Color(0.9f, 0.3f, 0.2f);

        private static readonly Queue<(string title, string sub, Color color)> cardQueue = new Queue<(string, string, Color)>();

        private static float clearedAt = -10f;
        private static bool clearedReward;

        public static void RoomCleared(bool reward) { clearedAt = Time.time; clearedReward = reward; }

        private void DrawRoomCleared(float w, float h)
        {
            float t = Time.time - clearedAt;
            if (t > 1.8f || BossIntroShowing || (cardTitle != null && Time.time < cardUntil)) return;
            float a = Mathf.Clamp01(t * 6f) * Mathf.Clamp01((1.8f - t) / 0.5f);
            float s = 1f + Mathf.Max(0f, 0.25f - t) * 1.2f;
            var st = UiSkin.Derive(center, new Color(Gold.r, Gold.g, Gold.b, a), fontSize: Mathf.RoundToInt(22 * s), fontStyle: FontStyle.Bold, slot: 100);
            float y = h * 0.3f;
            Rect(w / 2f - 110, y - 2, 220, 1, new Color(Gold.r, Gold.g, Gold.b, a * 0.6f));
            GUI.Label(new Rect(0, y, w, 30), "ROOM CLEARED", st);
            if (clearedReward) GUI.Label(new Rect(0, y + 28, w, 20), "something was left behind", UiSkin.Derive(small, new Color(1f, 0.9f, 0.7f, a * 0.85f), align: TextAnchor.MiddleCenter));
        }

        public static System.Action<string, string> Heard;

        public static void ShowTitleCard(string title, string subtitle, Color? color = null)
        {
            Heard?.Invoke("card", title + (string.IsNullOrEmpty(subtitle) ? "" : " | " + subtitle));
            var c = color ?? new Color(0.9f, 0.3f, 0.2f);
            bool busy = (cardTitle != null && UnityEngine.Time.time < cardUntil - 0.6f) || BossIntroShowing;
            if (busy)
            {
                if (cardQueue.Count < 3) cardQueue.Enqueue((title, subtitle, c));
                return;
            }
            cardColor = c;
            cardTitle = title;
            cardSub = subtitle;
            cardUntil = UnityEngine.Time.time + 3.5f;
        }

        private static void NextTitleCard()
        {
            if (cardQueue.Count == 0 || BossIntroShowing) return;
            if (cardTitle != null && UnityEngine.Time.time < cardUntil - 0.6f) return;
            var (t, s, c) = cardQueue.Dequeue();
            cardColor = c;
            cardTitle = t;
            cardSub = s;
            cardUntil = UnityEngine.Time.time + 3.5f;
        }

        private static int pageShown = -1;
        private static bool pageNew;
        private static float pageAt;
        private static Vector3 pageWhere;
        private static bool pageAnchored;

        public static void ShowPage(int index, bool isNew)
        {
            pageShown = index;
            pageNew = isNew;
            pageAt = UnityEngine.Time.time;
            pageAnchored = false;
        }

        private void DrawPage(float w, float h)
        {
            if (pageShown < 0 || pageShown >= Journal.Entries.Length) return;
            var kb = Keyboard.current;

            if (Time.time - pageAt > 0.3f && ((kb != null && kb.escapeKey.wasPressedThisFrame) || Binds.Down(Bind.Use))) { pageShown = -1; return; }
            if (!pageAnchored) { pageWhere = player.transform.position; pageAnchored = true; }
            if ((player.transform.position - pageWhere).sqrMagnitude > 16f) { pageShown = -1; return; }
            if (Time.time - pageAt > 25f || player.GetComponent<FirstPersonMotor>().MoveInput.sqrMagnitude > 0.1f && Time.time - pageAt > 1f) { pageShown = -1; return; }
            var e = Journal.Entries[pageShown];
            float pw = Mathf.Min(560f, w - 80f), ph = 330f, px = w / 2f - pw / 2f, py = h / 2f - ph / 2f - 20f;
            Rect(px - 6, py - 6, pw + 12, ph + 12, new Color(0.25f, 0.18f, 0.1f, 0.95f));
            Rect(px, py, pw, ph, new Color(0.9f, 0.84f, 0.68f, 0.98f));
            var ink = new Color(0.22f, 0.14f, 0.08f);
            string[] floors = { "The Ossuary", "The Drowned Vaults", "The Hollow Throne", "The Black Cathedral", "Eulogies", "The First Expedition" };
            GUI.Label(new Rect(px + 24, py + 16, pw - 48, 20), floors[Mathf.Clamp(e.Floor, 0, 5)].ToUpperInvariant() + (pageNew ? "   -   NEW PAGE  (" + Journal.Count + " / " + Journal.Entries.Length + ")" : ""),
                UiSkin.Derive(small, new Color(0.45f, 0.25f, 0.12f), fontStyle: FontStyle.Bold));
            GUI.Label(new Rect(px + 24, py + 38, pw - 48, 34), e.Title, UiSkin.Derive(big, ink, fontSize: 26, align: TextAnchor.MiddleLeft));
            GUI.Label(new Rect(px + 24, py + 82, pw - 48, ph - 120), e.Text, UiSkin.Derive(label, ink, fontSize: 16, fontStyle: FontStyle.Italic, wrap: true));
            GUI.Label(new Rect(px, py + ph - 28, pw, 20), "Esc or walk away to close   ·   kept in your Journal (Esc > Guide)", UiSkin.Derive(small, new Color(0.4f, 0.3f, 0.2f), align: TextAnchor.MiddleCenter));
        }

        private static string tauntWho, tauntLine;
        private static float tauntAt = -99f;

        public static void ShowBossTaunt(string who, string line)
        {
            tauntWho = who;
            tauntLine = line;
            tauntAt = UnityEngine.Time.time;
        }

        private void DrawTaunt(float w, float h)
        {
            float t = Time.time - tauntAt;
            if (tauntLine == null || t > 5f) return;
            float a = Mathf.Clamp01(Mathf.Min(t / 0.25f, (5f - t) / 0.6f));
            int shown = Mathf.Clamp(Mathf.RoundToInt(t * 45f), 0, tauntLine.Length);
            var style = UiSkin.Derive(center, new Color(1f, 0.85f, 0.7f, a), fontSize: 18, fontStyle: FontStyle.Italic, wrap: true, slot: 101);

            float y = h - 196f;
            Rect(w * 0.18f, y - 18, w * 0.64f, 54, new Color(0f, 0f, 0f, 0.5f * a));
            GUI.Label(new Rect(w * 0.18f, y - 16, w * 0.64f, 18), tauntWho.ToUpperInvariant(),
                UiSkin.Derive(small, new Color(Gold.r, Gold.g, Gold.b, a), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
            GUI.Label(new Rect(w * 0.18f, y + 2, w * 0.64f, 34), "\u201C" + tauntLine.Substring(0, shown) + (shown < tauntLine.Length ? "" : "\u201D"), style);
        }

        private static string introName, introEpithet, introHint;
        private static float introAt = -99f;
        private const float IntroLength = 5.5f;

        public static void ShowBossIntro(string name, string epithet, string hint)
        {
            Codex.OnBossIntro();
            AudioDirector.BossIntro();
            introName = name;
            introEpithet = epithet;
            introHint = hint;
            introAt = UnityEngine.Time.time;
            cardUntil = 0f;
        }

        public static bool BossIntroShowing => UnityEngine.Time.time - introAt < IntroLength;

        private bool BossIntroUp => introName != null && Time.time - introAt <= IntroLength;

        private void DrawBossIntro(float w, float h)
        {
            float t = Time.time - introAt;
            if (introName == null || t > IntroLength) return;

            float bars = Mathf.SmoothStep(0f, 1f, Mathf.Min(t / 0.5f, (IntroLength - t) / 0.6f));
            float text = Mathf.Clamp01(Mathf.Min((t - 0.35f) / 0.5f, (IntroLength - t) / 0.8f));
            float bar = h * 0.11f * bars;
            Rect(0, 0, w, bar, Color.black);
            Rect(0, h - bar, w, bar, Color.black);
            if (text <= 0f) return;
            float y = h * 0.24f;

            float spread = Mathf.Lerp(1.12f, 1f, Mathf.Clamp01((t - 0.35f) / 1.2f));
            int nameSize = Mathf.RoundToInt(Mathf.Clamp(w / 22f, 34f, 60f));
            var introRed = new Color(0.92f, 0.32f, 0.22f);
            while (nameSize > 26 && Measure(UiSkin.Derive(big, introRed, fontSize: nameSize, wrap: false, slot: 140), introName).x * spread + 12f > w * 0.6f) nameSize -= 2;
            UiSkin.Shadowed(new Rect(-w * (spread - 1f) / 2f, y, w * spread, nameSize + 12), introName,
                UiSkin.Derive(big, introRed, fontSize: nameSize, wrap: false, slot: 140), text);
            float line = Mathf.Min(w * 0.36f, 460f) * Mathf.Clamp01((t - 0.5f) / 0.6f);
            Rect(w / 2f - line / 2f, y + nameSize + 16, line, 2, new Color(Gold.r, Gold.g, Gold.b, 0.8f * text));
            GUI.Label(new Rect(0, y + nameSize + 22, w, 28), introEpithet.ToUpperInvariant(),
                UiSkin.Derive(center, new Color(Gold.r, Gold.g, Gold.b, text), fontSize: 18, fontStyle: FontStyle.Bold));
            float hintA = Mathf.Clamp01(Mathf.Min((t - 1.2f) / 0.6f, (IntroLength - t) / 0.8f));
            if (hintA > 0f)
            {
                var hintStyle = UiSkin.Derive(center, new Color(0.92f, 0.89f, 0.82f, hintA), fontSize: 15, wrap: true, slot: 148);
                float hintW = w * 0.56f, hintH = MeasureHeight(hintStyle, introHint, hintW), hintY = y + nameSize + 52;
                UiSkin.Shade(new Rect(w * 0.16f, hintY, w * 0.68f, hintH + IntroHintPad * 2f), new Color(0f, 0f, 0f, IntroHintShade * hintA), featherBottom: IntroHintPad);
                GUI.Label(new Rect(w * 0.22f, hintY + IntroHintPad, hintW, hintH), introHint, hintStyle);
            }
        }

        private void DrawTitleCard(float w, float h)
        {
            NextTitleCard();

            if (cardTitle == null || Time.time > cardUntil) return;
            float a = Mathf.Clamp01((cardUntil - Time.time) / 1f) * Mathf.Clamp01((3.5f - (cardUntil - Time.time)) * 4f);
            float cy = Time.time < bannerUntil && bannerTitle != null ? h * 0.42f : h * 0.3f;

            int size = 44;
            while (size > 24 && Measure(UiSkin.Derive(big, cardColor, fontSize: size, slot: 141), cardTitle).x > w * 0.62f) size -= 2;
            var st = UiSkin.Derive(big, cardColor, fontSize: size, slot: 141);
            Rect(0, cy - 12, w, 96, new Color(0f, 0f, 0f, 0.55f * a));
            Rect(w * 0.3f, cy - 12, w * 0.4f, 1, new Color(Gold.r, Gold.g, Gold.b, 0.6f * a));
            Rect(w * 0.3f, cy + 83, w * 0.4f, 1, new Color(Gold.r, Gold.g, Gold.b, 0.6f * a));
            UiSkin.Shadowed(new Rect(0, cy - 4, w, 54), cardTitle, st, a);
            GUI.Label(new Rect(w * 0.15f, cy + 50, w * 0.7f, 26), cardSub, UiSkin.Derive(center, new Color(1f, 1f, 1f, a), fontSize: 17, wrap: true));
        }

        public static void Feed(string text, Color color)
        {
            Heard?.Invoke("feed", text);
            const string bestiary = "New in your Bestiary: ";
            if (text.StartsWith(bestiary) && FeedLines.Count > 0)
            {
                var last = FeedLines[FeedLines.Count - 1];
                if (last.Text.StartsWith(bestiary) && UnityEngine.Time.time - last.Time < 4f)
                {
                    string name = text.Substring(bestiary.Length).Replace("  (Esc > Guide)", "");
                    last.Text = last.Text.Replace("  (Esc > Guide)", "") + ", " + name + "  (Esc > Guide)";
                    last.Time = UnityEngine.Time.time;
                    FeedLines[FeedLines.Count - 1] = last;
                    return;
                }
            }

            for (int i = FeedLines.Count - 1; i >= 0; i--)
            {
                var old = FeedLines[i];
                if (old.Text != text || UnityEngine.Time.time - old.Time > 6f) continue;
                FeedLines.RemoveAt(i);
                old.Count = Mathf.Max(1, old.Count) + 1;
                old.Time = UnityEngine.Time.time;
                old.Color = color;
                FeedLines.Add(old);
                return;
            }
            FeedLines.Add(new FeedLine { Text = text, Color = color, Time = UnityEngine.Time.time, Count = 1 });
            if (FeedLines.Count > 6) FeedLines.RemoveAt(0);
        }

        private static Texture2D white;
        private GUIStyle label, big, small, center, richSmall;
        private readonly GUIContent measure = new GUIContent();

        private Vector2 Measure(GUIStyle style, string text)
        {
            measure.text = text;
            return style.CalcSize(measure);
        }

        private float MeasureHeight(GUIStyle style, string text, float width)
        {
            measure.text = text;
            return style.CalcHeight(measure, width);
        }
        private float hurtFlash;
        private float spawnTime;
        private static float bannerUntil;
        private static bool bannerUp;

        public static bool CardShowing => BossIntroShowing || (cardTitle != null && UnityEngine.Time.time < cardUntil);

        public static bool CentreBusy => CardShowing || cardQueue.Count > 0 || (bannerUp && UnityEngine.Time.time < bannerUntil)
            || UnityEngine.Time.time - phaseBigAt < 0.25f || UnityEngine.Time.time - clearedAt < 1.8f;
        private static float phaseBigAt = -10f;

        private static readonly Color Panel = new Color(0.03f, 0.03f, 0.04f, 0.72f);
        private static readonly Color Gold = new Color(0.92f, 0.74f, 0.36f);
        private static readonly Color HealthRed = new Color(0.78f, 0.12f, 0.1f);

        private static readonly string[] FloorNames = { "The Ossuary", "The Drowned Vaults", "The Hollow Throne", "The Black Cathedral", "The Abyss" };

        public void Init(NetworkPlayer owner)
        {
            player = owner;
            health = owner.GetComponent<Health>();
            life = owner.GetComponent<PlayerLife>();
            progress = owner.GetComponent<PlayerProgress>();
            health.Hurt += amount => hurtFlash = Mathf.Min(1f, hurtFlash + amount / 30f);
            PlayerLife.DownedRecap += (killer, lines) => { recapKiller = killer; recapLines = lines; };
            health.HurtFrom += from => { hitMarks.Add((from, Time.time)); if (hitMarks.Count > 6) hitMarks.RemoveAt(0); };
            spawnTime = Time.time;
            Health.AnyHurt += OnAnyHurt;
            Health.AnyHealed += OnAnyHealed;
            DungeonDirector.ArenaBuilt += OnArenaBuilt;
            if (DungeonDirector.ArenaId > 0) OnArenaBuilt(DungeonDirector.ArenaId);
        }

        private void LateUpdate()
        {
            PauseMenu.OtherMenuOpenLastFrame = shopOpen || forgeOpen || invOpen || ReplaceOpen || runeOpen || pageShown >= 0 || CharacterSelect.Open || Wardrobe.Open || Dialogue.Open || PokerDiceTable.LocalSeated || BellFrame.LocalOpen || ArmWrestle.LocalOpen || BlackjackTable.LocalOpen;
        }

        private void OnDestroy()
        {
            if (stateVolume != null) Destroy(stateVolume.gameObject);
            MenuOpen = false;
            Health.AnyHurt -= OnAnyHurt;
            Health.AnyHealed -= OnAnyHealed;
            DungeonDirector.ArenaBuilt -= OnArenaBuilt;
        }

        private float fade;
        private string bannerTitle, bannerSub, bannerHint;

        private static float departStart = -1f, departLength = 1f;
        private static bool arrivingFromBeam;
        private float whiteFade, letterboxUntil;

        private static float freezeUntil;
        private static float fadeOutStart = -1f, fadeOutLength = 1f;

        public static void BeginFadeOut(float seconds)
        {
            fadeOutStart = UnityEngine.Time.time;
            fadeOutLength = Mathf.Max(0.1f, seconds);
        }

        public static void HoldStill(float seconds) => freezeUntil = Mathf.Max(freezeUntil, UnityEngine.Time.time + seconds);

        public static bool CutsceneFreeze => departStart >= 0f || UnityEngine.Time.time < freezeUntil;

        public static bool Cinematic => departStart >= 0f;

        public static bool PhotoMode;

        private static readonly string[] Hymn =
        {
            "Sleep, you who were carried down. Sleep, you who carried.",
            "The morning is coming, and it is not yet.",
            "Lie close, lie still, lie near to the Light.",
            "Keep the lantern lit. Keep the way home.",
            "What the dark takes, the stone gives back.",
            "I will sing until it is. I will sing until it is.",
            "Down, and down, and nearer to Thee.",
        };
        private static string HymnLine = Hymn[0];

        public static void BeginDeparture(float seconds)
        {
            HymnLine = Hymn[UnityEngine.Random.Range(0, Hymn.Length)];
            departStart = UnityEngine.Time.time;
            departLength = seconds;
            arrivingFromBeam = true;
            LoadingScreen.Begin(LoadingScreen.Kind.Descent, seconds * 0.97f);
        }

        private void OnArenaBuilt(int _)
        {
            fade = 1f;
            fadeOutStart = -1f;
            if (arrivingFromBeam && !DungeonDirector.InLobby)
            {
                arrivingFromBeam = false;
                departStart = -1f;
                fade = 0f;
                whiteFade = 1f;
                letterboxUntil = Time.time + 3.2f;
                foreach (var p in PlayerLife.All) if (p != null) Art.TeleportBeam.On(p.transform, true, 2.2f);
                Art.Sfx.Play2D(Art.Sound.Revive, 0.7f);
                freezeUntil = Time.time + 1.2f;
            }
            else if (DungeonDirector.InLobby) { departStart = -1f; arrivingFromBeam = false; }
            bannerUntil = Time.time + 5f;
            if (DungeonDirector.InLobby || DungeonDirector.Layout == null)
            {
                bannerTitle = "THE LAST LANTERN";
                bannerSub = "Speak to Corwin, then sit on the back of the carriage when your party is ready";
                bannerHint = "";
            }
            else if (DungeonDirector.InTutorial) bannerUntil = 0f;
            else
            {
                int depth = DungeonDirector.Layout.Depth;
                bannerTitle = "FLOOR " + (depth + 1) + "  -  " + DungeonTheme.FloorName(depth).ToUpperInvariant();
                int act = DungeonDirector.Act(depth);
                bannerSub = (act < FloorNames.Length ? FloorNames[act] : "The Deep") + (DungeonDirector.IsWardenFloor(depth) ? "  ·  a Warden bars the way down" : "  ·  the act's master waits below");
                bannerHint = DungeonDirector.GimmickHint(depth);
                var dd0 = DungeonDirector.Instance;
                if (dd0 != null && dd0.DailyRun.Value) bannerSub += "  ·  DAILY DESCENT " + DungeonDirector.DateLabel(dd0.DailyDate.Value);
                if (dd0 != null && dd0.EndlessRun.Value) bannerSub += "  ·  ENDLESS DESCENT" + (Records.EndlessBest > 0 ? " (best: floor " + Records.EndlessBest + ")" : "");
                string lapLine = DungeonDirector.LapLine(depth);
                if (lapLine.Length > 0) bannerHint = bannerHint.Length > 0 ? bannerHint + "  ·  " + lapLine : lapLine;
            }
        }

        private struct DamageNumber { public Vector3 World; public float Amount; public float Time; public bool Player; public bool Heal; public float Drift; public Health Target; }

        private const float MergeWindow = 0.35f;
        private bool MergeInto(Health target, float amount, bool heal)
        {
            for (int i = numbers.Count - 1; i >= 0; i--)
            {
                var n = numbers[i];
                if (Time.time - n.Time > MergeWindow) break;
                if (n.Target != target || n.Heal != heal) continue;
                n.Amount += amount;
                numbers[i] = n;
                return true;
            }
            return false;
        }

        private void OnAnyHealed(Health target, float amount)
        {
            if (target == null || amount < 4f || target.Team != Team.Players) return;
            var jitter = new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f));
            if (!Settings.DamageNumbers) return;
            if (MergeInto(target, amount, true)) return;
            numbers.Add(new DamageNumber { World = target.Center + Vector3.up * (target.CenterHeight + 0.3f) + jitter, Amount = amount, Time = Time.time, Heal = true, Target = target });
            if (numbers.Count > 40) numbers.RemoveAt(0);
        }
        private readonly List<DamageNumber> numbers = new List<DamageNumber>();

        private void OnAnyHurt(Health target, float amount)
        {
            if (target == null || amount < 0.5f) return;
            if (target.GetComponent<TrainingDummy>() != null) dummyHits.Add((Time.time, amount));
            Art.Impacts.Struck(target, amount);
            bool mine = target == health;

            if (mine) return;
            var jitter = new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f));
            if (!Settings.DamageNumbers) return;
            if (MergeInto(target, amount, false)) return;
            numbers.Add(new DamageNumber { World = target.Center + Vector3.up * (target.CenterHeight + 0.2f) + jitter, Amount = amount, Time = Time.time, Player = target.Team == Team.Players, Drift = Random.Range(-1f, 1f), Target = target });
            if (numbers.Count > 40) numbers.RemoveAt(0);
        }

        private readonly List<(float time, float amount)> dummyHits = new List<(float, float)>();

        private void DrawCampReadouts(float w, float h)
        {
            if (!DungeonDirector.InLobby) return;
            int pending = progress.PendingChoices;
            if (pending > 0 && !MenuOpen && !Dialogue.Open)
            {
                var sig = LootInfo.SigilColor;
                string text = Binds.Live(Bind.Upgrades) + "   " + (pending == 1 ? "AN UPGRADE CHOICE IS WAITING" : pending + " UPGRADE CHOICES ARE WAITING");
                var r = new Rect(w / 2f - 190, 64, 380, 28);
                Rect(r.x, r.y, r.width, r.height, new Color(0.03f, 0.04f, 0.07f, 0.82f));
                Rect(r.x, r.yMax - 2, r.width, 2, new Color(sig.r, sig.g, sig.b, 0.5f + 0.4f * Mathf.Sin(Time.time * 3f)));
                GUI.Label(r, text, UiSkin.Derive(center, sig, fontStyle: FontStyle.Bold, slot: 131));
            }
            dummyHits.RemoveAll(x => Time.time - x.time > 4f);
            if (dummyHits.Count > 0)
            {
                float sum = 0f, first = Time.time;
                foreach (var (t, a) in dummyHits) { sum += a; first = Mathf.Min(first, t); }
                float span = Mathf.Max(1f, Time.time - first);
                GUI.Label(new Rect(0, h / 2f + 104, w, 24), "TRAINING:  " + Mathf.RoundToInt(sum / span) + " damage per second",
                    UiSkin.Derive(center, Gold, fontStyle: FontStyle.Bold));
            }

            var gongNear = Gong.Instance;
            float dRange = Vector3.Distance(player.transform.position, Lobby.RangeCenter);
            float dGong = gongNear != null ? Vector3.Distance(player.transform.position, gongNear.transform.position) : 999f;
            if (dRange < 11f && dRange < dGong)
            {
                var parts = new List<string>();
                foreach (var kv in RangeTarget.Tally) parts.Add(kv.Key + " " + kv.Value);
                Rect(w / 2f - 210, 100, 420, 46, Panel);
                GUI.Label(new Rect(0, 104, w, 22), "THE BUTTS", UiSkin.Derive(center, Gold));
                GUI.Label(new Rect(0, 124, w, 20), parts.Count > 0 ? "Targets hit:   " + string.Join("   ·   ", parts) : "Hit the moving targets with anything you have.",
                    UiSkin.Derive(small, small.normal.textColor, align: TextAnchor.MiddleCenter));
            }
            var gong = Gong.Instance;
            if (gong != null && dGong < 9f && dGong <= dRange)
            {
                string rec = gong.Record.Value > 0f ? Mathf.RoundToInt(gong.Record.Value) + "  by " + gong.RecordHolder.Value : "nobody yet";
                Rect(w / 2f - 190, 100, 380, 46, Panel);
                GUI.Label(new Rect(0, 104, w, 22), "THE TEST OF MIGHT", UiSkin.Derive(center, Gold));
                GUI.Label(new Rect(0, 124, w, 20), "Strike the gong as hard as you can.   Record: " + rec, UiSkin.Derive(small, small.normal.textColor, align: TextAnchor.MiddleCenter));
            }
        }

        private struct ComboText { public Vector3 World; public string Text; public Color Color; public float Time; }
        private static readonly List<ComboText> combos = new List<ComboText>();

        public static void Graze(Vector3 at, int streak)
        {
            var cam = Art.ViewCamera.Current;
            Art.Sfx.Play(Art.Sound.Graze, cam != null ? cam.transform.position : at, 0.32f, 1f + Mathf.Min(streak, 12) * 0.035f);
            if (cam == null) return;
            var p = cam.transform.position + cam.transform.forward * 2.6f - cam.transform.up * 0.55f + cam.transform.right * 0.5f;
            if (streak == 1 || streak % 5 == 0)
                ShowCombo(p, streak >= 5 ? "GRAZE x" + streak : "GRAZE", streak >= 10 ? new Color(1f, 0.92f, 0.5f) : new Color(0.75f, 0.95f, 1f));
        }

        private static void DrawWatchHint(float w, float h, float top)
        {
            bool anyone = false;
            var localPlayer = Player.NetworkPlayer.Local;
            foreach (var p in PlayerLife.All) if (p != null && (localPlayer == null || p.gameObject != localPlayer.gameObject) && !p.Downed.Value) anyone = true;
            if (!anyone) return;
            var w8 = Teamwork.Watching;
            string text = w8 != null ? "Watching " + w8.name + "   (" + (Binds.PadActive ? "RT" : "LMB") + " next, " + (Binds.PadActive ? "LT" : "RMB") + " your own eyes)"
                : "(" + (Binds.PadActive ? "RT" : "LMB") + ") watch an ally while you wait";
            UiSkin.Shadowed(new Rect(0, h / 2f + top + 50, w, 24), text, UiSkin.Derive(UiSkin.Small, new Color(0.85f, 0.85f, 0.9f), align: TextAnchor.MiddleCenter));
        }

        public static void ShowCombo(Vector3 at, string text, Color color)
        {
            Codex.OnPopup(text);
            float now = UnityEngine.Time.time;
            foreach (var c in combos)
                if (c.Text == text && now - c.Time < 1f && (c.World - at).sqrMagnitude < 9f) return;
            combos.Add(new ComboText { World = at, Text = text, Color = color, Time = now });
            if (combos.Count > MaxCombos) combos.RemoveAt(0);
        }
        private const int MaxCombos = 6;

        private static readonly HashSet<string> taught = new HashSet<string>();

        public static bool FirstTime(string key) => taught.Add(key);

        private void DrawCombos()
        {
            var cam = player.Camera;
            for (int i = combos.Count - 1; i >= 0; i--)
            {
                var c = combos[i];
                float age = Time.time - c.Time;
                if (age > 1.3f) { combos.RemoveAt(i); continue; }
                var screen = UiScale.World(cam, c.World + Vector3.up * (0.4f + age * 0.5f));
                if (screen.z <= 0f || screen.z > 26f) continue;
                float a = Mathf.Clamp01(1.3f - age) * Mathf.Clamp01(age * 8f) * Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(14f, 26f, screen.z));
                float scale = 1f + Mathf.Max(0f, 0.15f - age) * 3f;
                var style = UiSkin.Derive(big, new Color(c.Color.r, c.Color.g, c.Color.b, a), fontSize: Mathf.RoundToInt(20 * scale), fontStyle: FontStyle.Bold, slot: 102);
                var rect = new Rect(screen.x - 120, UiScale.H - screen.y - 16, 240, 32);
                float mid = UiScale.H / 2f;
                if (Mathf.Abs(rect.center.x - UiScale.W / 2f) < 110f && rect.yMax > mid - CrosshairClear && rect.y < mid + CrosshairClear)
                    rect.y = mid - CrosshairClear - rect.height;
                UiSkin.ShadowLabel(rect, c.Text, style, new Color(0f, 0f, 0f, a * 0.85f), 2f);
            }

            DrawPouchFull();
        }

        private void DrawDamageNumbers()
        {
            var cam = player.Camera;
            for (int i = numbers.Count - 1; i >= 0; i--)
            {
                var n = numbers[i];
                float age = Time.time - n.Time;
                if (age > 1f) { numbers.RemoveAt(i); continue; }

                var lift = n.Heal ? Vector3.up * age * 0.8f : Vector3.up * (age * 1.6f - age * age * 1.1f) + cam.transform.right * n.Drift * age * 0.6f;
                var screen = UiScale.World(cam, n.World + lift);
                if (screen.z <= 0f || screen.z > 30f) continue;

                bool heavy = n.Amount >= 35f;
                float a = 1f - age * age;
                float pop = age < 0.12f ? Mathf.Lerp(1.6f, 1f, age / 0.12f) : 1f;
                var color = n.Heal ? new Color(0.45f, 1f, 0.5f, a) : n.Player ? new Color(1f, 0.35f, 0.3f, a) : heavy ? new Color(1f, 0.82f, 0.35f, a) : new Color(1f, 1f, 1f, a);
                var style = UiSkin.Derive(big, color, fontSize: Mathf.RoundToInt((heavy ? 24 : 16) * pop), slot: 103);
                var rect = new Rect(screen.x - 60, UiScale.H - screen.y - 20, 120, 40);
                string text = (n.Heal ? "+" : "") + Mathf.RoundToInt(n.Amount);
                UiSkin.ShadowLabel(rect, text, style, new Color(0f, 0f, 0f, a * 0.8f), 1.5f);
            }
        }

        private const float PartyBarWidth = 160f, PartyRow = 40f, SealGap = 12f, SealRow = 12f;
        private float questBottom, floorReadout;

        private float RightColumnTop => Minimap.SmallBottom + floorReadout;

        private void DrawParty()
        {
            float y = Mathf.Max(questBottom, TopLeftInset) + 16f;
            var nameSt = UiSkin.Derive(small, Bone, 13, FontStyle.Bold, TextAnchor.MiddleLeft, false, slot: 217);
            var classSt = UiSkin.Derive(small, new Color(0.66f, 0.61f, 0.55f), 12, FontStyle.Normal, TextAnchor.MiddleLeft, false, slot: 218);
            var shade = new Color(0f, 0f, 0f, 0.85f);
            foreach (var p in PlayerLife.All)
            {
                if (p == null || p == life || !p.TryGetComponent<NetworkPlayer>(out var np)) continue;
                Rect(16f, y, 5f, 30f, np.SlotColor);
                string who = np.NameWithTitle;
                UiSkin.ShadowLabel(new Rect(28f, y - 2f, 240f, 18f), who, nameSt, shade, 1f);
                if (p.TryGetComponent<PlayerProgress>(out var pp))
                    UiSkin.ShadowLabel(new Rect(34f + Measure(nameSt, who).x, y - 2f, 160f, 18f), pp.Class.Name, classSt, shade, 1f);
                if (p.Downed.Value)
                {
                    float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 6f);
                    UiSkin.ShadowLabel(new Rect(28f, y + 14f, 240f, 16f), p.Soul.Value ? "BLED OUT" : "DOWNED  " + Mathf.CeilToInt(p.BleedLeft) + "s",
                        UiSkin.Derive(small, new Color(1f, 0.3f, 0.25f, pulse), 11, FontStyle.Bold, TextAnchor.MiddleLeft, false, slot: 219), shade, 1f);
                }
                else
                {
                    Rect(28f, y + 19f, PartyBarWidth, 6f, new Color(0f, 0f, 0f, 0.7f));
                    Rect(28f, y + 19f, PartyBarWidth * p.Health.Fraction, 6f, new Color(0.3f, 0.85f, 0.35f));
                }
                y += PartyRow;
            }
        }

        private void DrawSeals(float w)
        {
            floorReadout = 0f;
            var d = DungeonDirector.Instance;
            if (d == null || d.SealCount <= 0 || DungeonDirector.InLobby || Minimap.LargeOpen) return;
            float size = Settings.ShowMinimap ? Minimap.SmallSize : 220f;
            float y = Minimap.SmallBottom + SealGap, step = 16f, x0 = w - size / 2f - 18f - (DungeonDirector.SealTotal - 1) * step / 2f;
            var seal = new Color(0.6f, 0.82f, 1f);
            for (int i = 0; i < DungeonDirector.SealTotal; i++)
                UiSkin.Diamond(new Vector2(x0 + i * step, y), 7f, i < d.SealCount ? seal : new Color(0.05f, 0.05f, 0.07f, 0.95f), new Color(0.42f, 0.53f, 0.63f));
            floorReadout = SealGap + SealRow;
        }

        private void DrawContract()
        {
            questBottom = 0f;
            var d = DungeonDirector.Instance;
            if (d == null || d.Quests.Count == 0) return;
            int n = d.Quests.Count;
            float top = TopLeftInset;
            questBottom = 14 + top + 22 + n * 38;
            Rect(14, 14 + top, 360, 22 + n * 38, Panel);
            GUI.Label(new Rect(22, 16 + top, 340, 20), "QUESTS  " + n + " / " + DungeonDirector.MaxQuests, UiSkin.Derive(small, Gold, fontStyle: FontStyle.Bold));
            for (int i = 0; i < n; i++)
            {
                var q = d.Quests[i];
                var state = q.Status;
                string task = DungeonDirector.QuestTask(q);
                string line = state == DungeonDirector.ContractStatus.Taken ? "Next floor: " + task
                    : state == DungeonDirector.ContractStatus.Active ? task + (q.Goal > 1 ? "  (" + (q.Progress + q.Held) + " / " + q.Goal + (q.Held > 0 ? ", " + q.Held + " held" : "") + ")" : "")
                    : state == DungeonDirector.ContractStatus.Fulfilled ? "COMPLETE" : state == DungeonDirector.ContractStatus.Failed ? "FAILED" : "";

                bool racing = state == DungeonDirector.ContractStatus.Active && !DungeonDirector.InLobby
                    && (q.Clause == (byte)DungeonDirector.QuestClause.BeforeBell || q.Contract == Contract.SwiftBlade);
                double bellLeft = racing ? d.FloorBegan.Value + d.TallyWarnSeconds - Unity.Netcode.NetworkManager.Singleton.ServerTime.Time : 0;
                if (racing && bellLeft > 0) line = Mathf.FloorToInt((float)bellLeft / 60f) + ":" + Mathf.FloorToInt((float)bellLeft % 60f).ToString("00") + "  " + line;
                var col = state == DungeonDirector.ContractStatus.Fulfilled ? new Color(0.5f, 1f, 0.55f) : state == DungeonDirector.ContractStatus.Failed ? new Color(0.9f, 0.4f, 0.35f) : new Color(0.9f, 0.88f, 0.84f);
                if (racing && bellLeft > 0 && bellLeft < 60) col = Color.Lerp(new Color(1f, 0.45f, 0.3f), new Color(1f, 0.85f, 0.6f), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f));
                float y = 36 + top + i * 38;
                GUI.Label(new Rect(22, y, 340, 18), Dialogue.NameOf(q.Who) + "  ·  " + DungeonDirector.ContractName(q.Contract).ToUpperInvariant() + (q.Special ? "  ★" : ""),
                    UiSkin.Derive(small, new Color(0.95f, 0.82f, 0.55f), fontStyle: FontStyle.Bold));
                GUI.Label(new Rect(22, y + 17, 340, 18), UiSkin.Fit(line, small, 340), UiSkin.Derive(small, col));
            }
        }

        private readonly List<(Vector3 from, float time)> hitMarks = new List<(Vector3, float)>();

        private void DrawHitDirections(float w, float h)
        {
            var cam = player.Camera;
            for (int i = hitMarks.Count - 1; i >= 0; i--)
            {
                float age = Time.time - hitMarks[i].time;
                if (age > 1.1f) { hitMarks.RemoveAt(i); continue; }
                var to = hitMarks[i].from - player.transform.position;
                to.y = 0f;
                if (to.sqrMagnitude < 0.01f) continue;

                float ang = Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), to, Vector3.up) * Mathf.Deg2Rad;
                float a = (1f - age / 1.1f) * 0.85f;
                var center = new Vector2(w / 2f, h / 2f);
                float radius = Mathf.Min(w, h) * 0.32f;

                for (int k = -4; k <= 4; k++)
                {
                    float t = ang + k * 0.06f;
                    var p = center + new Vector2(Mathf.Sin(t), -Mathf.Cos(t)) * radius;
                    float size = 10f - Mathf.Abs(k) * 1.4f;
                    Rect(p.x - size / 2f, p.y - size / 2f, size, size, new Color(0.95f, 0.15f, 0.1f, a));
                }
            }
        }

        private static readonly Color FlaskHealth = new Color(0.95f, 0.3f, 0.25f), FlaskMana = new Color(0.4f, 0.6f, 1f),
            FlaskFrost = new Color(0.6f, 0.9f, 1f), FlaskHoly = new Color(1f, 0.85f, 0.45f);

        private void ItemFrame(Rect r, Color qc, bool over, bool empty)
        {
            Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2, new Color(qc.r, qc.g, qc.b, empty ? 0.18f : over ? 0.95f : 0.45f));
            Rect(r.x, r.y, r.width, r.height, new Color(0.05f, 0.045f, 0.04f, 0.96f));
            if (!empty) Rect(r.x, r.y, r.width, 3, new Color(qc.r, qc.g, qc.b, 0.75f));
        }

        private int invTab;

        public const float RelicTileMax = 46f, RelicTileMin = 26f;

        public static float RelicTileHeight(float room, float gap)
        {
            int rows = (Relics.MaxCarried + 3) / 4;
            return Mathf.Clamp((room - gap * (rows - 1)) / rows, RelicTileMin, RelicTileMax);
        }

        private static GearDrop replaceDrop;

        public static bool ReplaceOpen => replaceDrop != null && replaceDrop.IsSpawned;

        public static void OpenReplace(GearDrop drop) => replaceDrop = drop;

        public static void CloseReplace() => replaceDrop = null;

        private void DrawReplace(float w, float h)
        {
            var item = replaceDrop.Item.Value;
            if (item.IsEmpty) { replaceDrop = null; return; }
            const float pw = 560f, rowH = 44f, gap = 6f;
            int n = progress.BagCount;
            float ph = 96f + n * (rowH + gap) + 40f;
            float px = w / 2f - pw / 2f, py = h / 2f - ph / 2f;
            Rect(0, 0, w, h, new Color(0f, 0f, 0f, 0.45f));
            UiSkin.Panel(new Rect(px - 12, py - 12, pw + 24, ph + 24), 0.96f);
            var ev = Event.current;
            var mouse = ev.mousePosition;
            bool click = ev.type == EventType.MouseDown && ev.button == 0;
            var newColor = Gear.QualityColor(item.Quality);
            GUI.Label(new Rect(px, py, pw, 24), "PACK FULL", UiSkin.Derive(UiSkin.Heading, UiSkin.Heading.normal.textColor, fontSize: 22, slot: 4103));
            GUI.Label(new Rect(px, py + 28, pw, 22), "Replace an item with " + Gear.Name(item) + "? The one you choose is left on the ground.", UiSkin.Derive(small, UiSkin.Readable(newColor), wrap: false, slot: 4104));
            float y = py + 60f;
            var nameSt = UiSkin.Derive(label, Color.white, wrap: false, slot: 4105);
            for (int i = 0; i < n; i++)
            {
                var bagItem = progress.BagItem(i);
                var r = new Rect(px, y, pw, rowH);
                bool over = r.Contains(mouse);
                var qc = Gear.QualityColor(bagItem.Quality);
                ItemFrame(r, qc, over, false);
                MapIcons.Draw(Gear.SlotOf(bagItem.Kind) == GearSlot.Armor ? MapIcons.Id.Armor : MapIcons.Id.Charm, new Vector2(r.x + 22, r.center.y), qc, 3f);
                nameSt.normal.textColor = over ? Color.white : qc;
                GUI.Label(new Rect(r.x + 44, r.y + 11, pw - 56, 22), UiSkin.Fit(Gear.Name(bagItem), nameSt, pw - 56), nameSt);
                if (over && click)
                {
                    replaceDrop.ReplaceRpc(player.NetworkObject, i);
                    Art.Sfx.Play2D(Art.Sound.Gear, 0.5f);
                    replaceDrop = null;
                    ev.Use();
                    return;
                }
                y += rowH + gap;
            }
            var cancel = new Rect(px + pw / 2f - 90f, y + 6f, 180f, 28f);
            bool overCancel = cancel.Contains(mouse);
            ItemFrame(cancel, new Color(0.6f, 0.55f, 0.5f), overCancel, false);
            GUI.Label(cancel, "Cancel  (Esc)", UiSkin.Derive(small, overCancel ? Color.white : new Color(1f, 1f, 1f, 0.7f), align: TextAnchor.MiddleCenter, wrap: false, slot: 4106));
            if (overCancel && click) { replaceDrop = null; ev.Use(); }
        }

        private void DrawInventory(float w, float h)
        {
            Rect(0, 0, w, h, new Color(0f, 0f, 0f, 0.55f));
            float pw = Mathf.Min(1250f, w - 40f), ph = Mathf.Min(580f, h - 60f);
            float px = w / 2f - pw / 2f, py = h / 2f - ph / 2f;
            UiSkin.Panel(new Rect(px - 12, py - 12, pw + 24, ph + 24), 0.96f);

            var tabSt = UiSkin.Derive(UiSkin.Heading, UiSkin.Heading.normal.textColor, align: TextAnchor.MiddleLeft, fontSize: 24, slot: 104);
            foreach (var (tab, title, tx) in new[] { (0, "BAG", px), (1, "CRAFT", px + 90f) })
            {
                var tr = new Rect(tx, py, 84, 30);
                bool on = invTab == tab;
                GUI.color = on ? Color.white : (tr.Contains(Event.current.mousePosition) ? new Color(1f, 1f, 1f, 0.75f) : new Color(1f, 1f, 1f, 0.4f));
                GUI.Label(tr, title, tabSt);
                GUI.color = Color.white;
                if (on) Rect(tr.x, tr.yMax - 2, 70, 2, Gold);
                if (Event.current.type == EventType.MouseDown && tr.Contains(Event.current.mousePosition)) { invTab = tab; Event.current.Use(); }
            }
            {
                float hx = px + pw;
                void Purse(MapIcons.Id icon, int n, Color c)
                {
                    var st = UiSkin.Derive(label, c, align: TextAnchor.MiddleRight, fontStyle: FontStyle.Bold, slot: 105);
                    float tw = Measure(st, n.ToString()).x;
                    hx -= tw;
                    GUI.Label(new Rect(hx, py + 4, tw, 24), n.ToString(), st);
                    hx -= 20;
                    MapIcons.Draw(icon, new Vector2(hx + 8, py + 16), c, 2f);
                    hx -= 18;
                }
                Purse(MapIcons.Id.Gem, progress.Sigils.Value, new Color(0.75f, 0.6f, 1f));
                Purse(MapIcons.Id.Altar, progress.Embers.Value, new Color(1f, 0.55f, 0.25f));
                Purse(MapIcons.Id.Coin, progress.Gold.Value, Gold);
            }
            if (invTab == 1) { DrawWorkbench(px, py + 44, pw, ph - 50); return; }

            var ev = Event.current;
            var mouse = ev.mousePosition;
            GearItem hovered = default;
            bool hoveredWorn = false;
            bool click = ev.type == EventType.MouseDown;
            int button = ev.button;
            string hoverText = null, hintLine = null;
            bool party = PlayerLife.All.Count > 1;
            var head = UiSkin.Derive(small, Gold, fontStyle: FontStyle.Bold, slot: 106);

            const float LW = 320f;
            float cx = px, cy = py + 44;
            GUI.Label(new Rect(cx, cy, LW, 22), "WORN", head);
            cy += 24;
            {
                var r = new Rect(cx, cy, LW, 56);
                ItemFrame(r, new Color(0.85f, 0.78f, 0.6f), r.Contains(mouse), false);
                MapIcons.Draw(MapIcons.Id.Sword, new Vector2(r.x + 28, r.y + 28), new Color(0.9f, 0.88f, 0.8f), 4f);
                string weapon = ClassDefinition.WeaponName(progress.ClassId.Value) + " +" + progress.WeaponLevel.Value;
                var nameSt = UiSkin.Derive(label, label.normal.textColor, fontStyle: FontStyle.Bold, wrap: false, slot: 107);
                GUI.Label(new Rect(r.x + 58, r.y + 7, LW - 66, 22), UiSkin.Fit(weapon, nameSt, LW - 66), nameSt);

                var subSt = UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.55f), wrap: false, slot: 108);
                string path = progress.WeaponPath.Value != 0 ? WeaponPaths.Name(progress.ClassId.Value, progress.WeaponPath.Value) : "No path yet";
                GUI.Label(new Rect(r.x + 58, r.y + 31, LW - 66, 18), UiSkin.Fit(path, subSt, LW - 66), subSt);
                cy += 62;
            }
            foreach (var slot in new[] { GearSlot.Armor, GearSlot.Charm })
            {
                var item = progress.Equipped(slot);
                var r = new Rect(cx, cy, LW, 56);
                bool over = r.Contains(mouse);
                var qc = item.IsEmpty ? new Color(0.4f, 0.4f, 0.4f) : Gear.QualityColor(item.Quality);
                ItemFrame(r, qc, over, item.IsEmpty);
                MapIcons.Draw(slot == GearSlot.Armor ? MapIcons.Id.Armor : MapIcons.Id.Charm, new Vector2(r.x + 28, r.y + 28), item.IsEmpty ? new Color(0.35f, 0.33f, 0.3f) : qc, 4f);
                var nameSt = UiSkin.Derive(label, item.IsEmpty ? new Color(0.45f, 0.43f, 0.4f) : qc, wrap: false, slot: 108);
                GUI.Label(new Rect(r.x + 58, r.y + 17, LW - 66, 22), item.IsEmpty ? "-" : UiSkin.Fit(Gear.Name(item), nameSt, LW - 66), nameSt);
                if (over && !item.IsEmpty) { hovered = item; hoveredWorn = true; }
                if (over && click && !item.IsEmpty && button == 1) { progress.UnequipRpc((byte)slot); ev.Use(); }
                cy += 62;
            }

            var fl = player.GetComponent<Flasks>();
            if (fl != null)
            {
                cy += 4;
                GUI.Label(new Rect(cx, cy, LW, 22), "POUCH", head);
                cy += 22;
                var kinds = new[] { ("Health", fl.Health.Value, FlaskHealth), ("Mana", fl.Mana.Value, FlaskMana), ("Frost", fl.Frost.Value, FlaskFrost), ("Holy", fl.Holy.Value, FlaskHoly) };
                float tw = (LW - 3 * 6f) / 4f;
                for (int k = 0; k < kinds.Length; k++)
                {
                    var (fname, count, col) = kinds[k];
                    var r = new Rect(cx + k * (tw + 6f), cy, tw, 40);
                    bool over = r.Contains(mouse);
                    ItemFrame(r, col, over, count == 0);
                    MapIcons.Draw(MapIcons.Id.Flask, new Vector2(r.x + 20, r.y + 20), count > 0 ? col : new Color(0.3f, 0.3f, 0.3f), 3f);
                    GUI.Label(new Rect(r.x + 36, r.y + 10, tw - 38, 20), count.ToString(), UiSkin.Derive(label, count > 0 ? Color.white : new Color(0.5f, 0.5f, 0.5f), fontStyle: FontStyle.Bold));
                    if (over) hoverText = fname + "  " + count + " / 5";
                }
                cy += 48;
            }

            GUI.Label(new Rect(cx, cy, LW, 22), "RELICS  " + progress.RelicCount + "/" + Relics.MaxCarried, head);
            cy += 22;
            {
                const float gapR = 6f;
                float bottom = py + ph - (party ? 150f : 30f);
                const int perRow = 4;
                float th = RelicTileHeight(bottom - cy, gapR);
                float tw = (LW - (perRow - 1) * gapR) / perRow;
                for (int i = 0; i < Relics.MaxCarried; i++)
                {
                    var r = new Rect(cx + (i % perRow) * (tw + gapR), cy + (i / perRow) * (th + gapR), tw, th);
                    if (i >= progress.RelicCount) { ItemFrame(r, new Color(0.3f, 0.3f, 0.3f), false, true); continue; }
                    var rel = progress.RelicAt(i);
                    var gem = UiSkin.Readable(Relics.GemColor(rel));
                    bool over = r.Contains(mouse);
                    ItemFrame(r, gem, over, false);
                    bool roomy = th >= 40f;
                    if (roomy) MapIcons.Draw(MapIcons.Id.Gem, new Vector2(r.x + 10, r.y + 10), gem, 2f);
                    else Rect(r.x + 3, r.y + 4, 3, th - 8, gem);
                    var nm = UiSkin.Derive(small, over ? Color.white : new Color(0.88f, 0.85f, 0.78f), fontSize: roomy ? 11 : 10, wrap: true, align: TextAnchor.MiddleCenter, slot: 109);
                    GUI.Label(roomy ? new Rect(r.x + 3, r.y + 14, tw - 6, th - 16) : new Rect(r.x + 7, r.y + 2, tw - 10, th - 4), Relics.Name(rel), nm);
                    int tier = progress.RelicTierAt(i);
                    for (int p = 0; p < tier; p++) Rect(r.xMax - 8 - p * 7, r.y + 5, 4, 4, Gold);
                    if (over)
                    {
                        hoverText = progress.RelicLabel(i) + ": " + Relics.Describe(rel) + (tier > 0 ? "  (+" + Relics.TierPercent(tier) + "%)" : "");
                        hintLine = "right-click  set down";
                        if (click && button == 1) { progress.SetDownRelicRpc((byte)i); ev.Use(); }
                    }
                }
            }

            if (party)
            {
                float qy = py + ph - 144;
                GUI.Label(new Rect(cx, qy, LW, 22), "PARTY PURSE" + (DungeonDirector.ShareLoot ? "  (loot is shared)" : "  (finders keepers)"), head);
                qy += 22;
                int shown = 0;
                foreach (var ally in PlayerLife.All)
                {
                    if (ally == null || ally.gameObject == player.gameObject || shown >= 3) continue;
                    var ap = ally.GetComponent<PlayerProgress>();
                    GUI.Label(new Rect(cx, qy, 200, 20), ally.name + "   " + ap.Gold.Value + "g", small);
                    GUI.enabled = progress.Gold.Value >= 25;
                    if (GUI.Button(new Rect(cx + LW - 110, qy, 110, 20), "Give 25 gold")) progress.GiveGoldRpc(ally.NetworkObjectId, 25);
                    GUI.enabled = true;
                    qy += 23;
                    shown++;
                }
                if (GUI.Button(new Rect(cx, qy + 2, LW, 22), "Even out gold  (share what you have over the average)")) progress.EvenOutGoldRpc();
            }

            float gx = px + LW + 24, gy = py + 44;
            float MW = Mathf.Min(560f, pw - LW - 24f - 384f);
            if (MW < 360f) MW = 360f;
            GUI.Label(new Rect(gx, gy, MW, 22), "PACK  " + progress.BagCount + "/" + PlayerProgress.BagSize, head);
            gy += 24;
            float gap = 8f, cell = (MW - 3 * gap) / 4f, cellH = 104f;
            for (int i = 0; i < PlayerProgress.BagSize; i++)
            {
                var r = new Rect(gx + (i % 4) * (cell + gap), gy + (i / 4) * (cellH + gap), cell, cellH);
                var item = progress.BagItem(i);
                bool over = r.Contains(mouse);
                var qc = item.IsEmpty ? new Color(0.3f, 0.3f, 0.3f) : Gear.QualityColor(item.Quality);
                ItemFrame(r, qc, over, item.IsEmpty);
                if (item.IsEmpty) continue;
                bool armor = Gear.SlotOf(item.Kind) == GearSlot.Armor;
                MapIcons.Draw(armor ? MapIcons.Id.Armor : MapIcons.Id.Charm, new Vector2(r.center.x, r.y + 28), qc, 4f);
                string gearName = Gear.Name(item);
                var nameRect = new Rect(r.x + 4, r.y + 52, r.width - 8, r.height - 54);
                var nm = UiSkin.Derive(small, qc, fontSize: 12, wrap: true, align: TextAnchor.UpperCenter, fontStyle: FontStyle.Bold, slot: 110);
                if (MeasureHeight(nm, gearName, nameRect.width) > nameRect.height) nm = UiSkin.Derive(small, qc, fontSize: 11, wrap: true, align: TextAnchor.UpperCenter, fontStyle: FontStyle.Bold, slot: 149);
                GUI.Label(nameRect, gearName, nm);
                if (over)
                {
                    hovered = item;
                    hintLine = "click  wear      right-click  scrap at Hobb      shift-click  drop" + (party ? "      ctrl-click  give" : "");
                    if (click && button == 0 && ev.control && party) { progress.BagGiftRpc(i); ev.Use(); }
                    else if (click && button == 0 && ev.shift) { progress.BagDropRpc(i); ev.Use(); }
                    else if (click && button == 0) { progress.BagEquipRpc(i); Art.Sfx.Play2D(Art.Sound.Block, 0.4f); ev.Use(); }
                    else if (click && button == 1)
                    {
                        if (NearAnvil() != null) progress.BagScrapRpc(i);
                        else Feed("Only Hobb scraps gear: bring it to his anvil at camp.", new Color(1f, 0.75f, 0.45f));
                        ev.Use();
                    }
                }
            }
            float wy = gy + 2 * (cellH + gap) + 6;
            GUI.Label(new Rect(gx, wy, MW, 22), "WEAPONS", head);
            wy += 24;
            float wgap = 8f, wcell = (MW - 3 * wgap) / 4f;
            for (int slot = 0; slot <= Weapons.RackSize; slot++)
            {
                var r = new Rect(gx + slot * (wcell + wgap), wy, wcell, 58f);
                ushort wItem = slot == 0 ? (ushort)0 : progress.RackAt(slot - 1);
                bool wEmpty = slot > 0 && wItem == 0;
                bool wEquipped = progress.EquipSlot.Value == slot;
                bool wOver = r.Contains(mouse);
                int rarity = Weapons.RarityOf(wItem);
                var wc = wEmpty ? new Color(0.3f, 0.3f, 0.3f) : slot == 0 ? new Color(0.8f, 0.78f, 0.7f) : UiSkin.Readable(Weapons.RarityColor(rarity));
                ItemFrame(r, wc, wOver || wEquipped, wEmpty);
                if (wEmpty) continue;
                string wName = slot == 0 ? ClassDefinition.WeaponName(progress.ClassId.Value) : Weapons.Name(Weapons.IdOf(wItem));
                GUI.Label(new Rect(r.x + 4, r.y + 6, r.width - 8, 34), wName, UiSkin.Derive(small, wc, fontSize: 12, wrap: true, align: TextAnchor.UpperCenter, fontStyle: FontStyle.Bold, slot: 4101));
                GUI.Label(new Rect(r.x + 4, r.yMax - 20, r.width - 8, 18), wEquipped ? "EQUIPPED" : slot == 0 ? "class weapon" : Weapons.RarityName(rarity), UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.6f), fontSize: 10, align: TextAnchor.MiddleCenter, wrap: false, slot: 4102));
                if (!wOver) continue;
                hoverText = slot == 0 ? "Your class weapon, tempered at Hobb's anvil, with its paths." : Weapons.Describe(Weapons.IdOf(wItem)) + " Damage +" + Mathf.RoundToInt((Weapons.RarityDamage(rarity) - 1f) * 100f) + "%.";
                hintLine = slot == 0 ? "click  equip" : "click  equip      right-click or shift-click  drop";
                if (click && button == 0 && !ev.shift) { progress.RequestEquip(wEquipped && slot > 0 ? 0 : slot); ev.Use(); }
                else if (slot > 0 && click && (button == 1 || (button == 0 && ev.shift))) { progress.DropWeaponRpc((byte)slot); ev.Use(); }
            }
            float ry = wy + 64f;

            float dx = gx + MW + 24f, dy = py + 68f;
            if (dx + 360f > px + pw) { dx = gx; dy = Mathf.Min(ry + 8f, py + ph - 214f); }
            if (!hovered.IsEmpty) DrawGearCard(hovered, dx, dy, !hoveredWorn);
            else if (hoverText != null)
            {
                Rect(dx, dy, 360, 70, new Color(0.04f, 0.035f, 0.03f, 0.93f));
                GUI.Label(new Rect(dx + 10, dy + 8, 340, 60), hoverText, UiSkin.Derive(small, small.normal.textColor, wrap: true));
            }

            if (hoveredWorn) hintLine = "right-click  take off";
            if (hintLine != null)
                GUI.Label(new Rect(px, py + ph - 22, pw, 20), hintLine, UiSkin.Derive(small, new Color(0.62f, 0.58f, 0.5f), align: TextAnchor.MiddleCenter));
        }

        private void DrawWorkbench(float x, float y, float w, float h)
        {
            var mouse = Event.current.mousePosition;
            var head = UiSkin.Derive(small, Gold, fontStyle: FontStyle.Bold, slot: 112);

            float hx = x;
            foreach (Part part in System.Enum.GetValues(typeof(Part)))
            {
                var c = Crafting.PartColor(part);
                Rect(hx, y + 4, 14, 14, c);
                GUI.Label(new Rect(hx + 20, y, 70, 22), progress.PartCount(part) + " " + Crafting.PartName(part), UiSkin.Derive(label, c, fontStyle: FontStyle.Bold));
                hx += 110;
            }
            y += 40;
            string hover = null;
            const int cols = 3;
            float gap = 10f, tw = Mathf.Min(230f, (w * 0.66f - (cols - 1) * gap) / cols), th = 92f;
            for (int i = 0; i < Crafting.Recipes.Length; i++)
            {
                var r = Crafting.Recipes[i];
                string why = progress.CannotCraftReason(i);
                bool can = why == null;
                var tile = new Rect(x + (i % cols) * (tw + gap), y + (i / cols) * (th + gap), tw, th);
                bool over = tile.Contains(mouse);
                MapIcons.Id icon; Color col;
                switch (r.Kind)
                {
                    case CraftKind.Potion: icon = MapIcons.Id.Flask; col = r.Arg == 0 ? FlaskHealth : r.Arg == 1 ? FlaskMana : r.Arg == 2 ? FlaskFrost : FlaskHoly; break;
                    case CraftKind.Lining: icon = MapIcons.Id.Armor; col = new Color(0.8f, 0.7f, 0.55f); break;
                    case CraftKind.Edge: icon = MapIcons.Id.Sword; col = new Color(0.85f, 0.88f, 0.95f); break;
                    case CraftKind.Boots: icon = MapIcons.Id.Gear; col = new Color(0.7f, 0.55f, 0.4f); break;
                    case CraftKind.Caltrops: icon = MapIcons.Id.Gem; col = new Color(0.7f, 0.76f, 0.82f); break;
                    default: icon = MapIcons.Id.Skull; col = new Color(0.92f, 0.88f, 0.76f); break;
                }
                ItemFrame(tile, can ? col : new Color(0.35f, 0.33f, 0.3f), over, !can);
                MapIcons.Draw(icon, new Vector2(tile.x + 30, tile.y + 34), can ? col : new Color(col.r * 0.45f, col.g * 0.45f, col.b * 0.45f), 4f);
                string name = r.Kind == CraftKind.Potion && r.Arg == 1 ? Flasks.FullName(Flasks.Kind.Mana) : r.Name;
                var nm = UiSkin.Derive(small, can ? new Color(0.95f, 0.92f, 0.85f) : new Color(0.6f, 0.57f, 0.52f), fontStyle: FontStyle.Bold, wrap: true, slot: 113);
                GUI.Label(new Rect(tile.x + 60, tile.y + 10, tw - 70, 40), name, nm);

                float cxp = tile.x + 60;
                foreach (var (part, need) in new[] { (Part.Bone, r.Bone), (Part.Cloth, r.Cloth), (Part.Iron, r.Iron) })
                {
                    if (need <= 0) continue;
                    bool lacking = progress.PartCount(part) < need;
                    Rect(cxp, tile.y + 64, 12, 12, Crafting.PartColor(part));
                    GUI.Label(new Rect(cxp + 15, tile.y + 60, 30, 20), need.ToString(), UiSkin.Derive(small, lacking ? new Color(1f, 0.45f, 0.4f) : new Color(0.9f, 0.88f, 0.8f), fontStyle: FontStyle.Bold));
                    cxp += 44;
                }

                int made = r.Kind == CraftKind.Lining ? progress.Lining : r.Kind == CraftKind.Edge ? progress.Whetted : r.Kind == CraftKind.Boots ? progress.Boots : -1;
                if (made >= 0) for (int p = 0; p < Crafting.MaxUpgrade; p++) Rect(tile.xMax - 12 - p * 9, tile.y + 8, 6, 6, p < made ? Gold : new Color(0.3f, 0.28f, 0.25f));
                if (over)
                {
                    hover = name + ": " + r.Description + (can ? "" : "   (" + why + ")");
                    if (can && Event.current.type == EventType.MouseDown && Event.current.button == 0) { progress.CraftRpc((byte)i); Art.Sfx.Play2D(Art.Sound.Block, 0.45f); Event.current.Use(); }
                }
            }

            float rx = x + cols * (tw + gap) + 14, ryy = y;
            GUI.Label(new Rect(rx, ryy, 260, 22), "THROWN  (" + Binds.Label(Bind.Tool) + ")", head);
            ryy += 26;
            foreach (var tool in new[] { CraftKind.Caltrops, CraftKind.Rattle })
            {
                int n = progress.ToolCount(tool);
                bool ready = progress.ReadiedTool == tool;
                var row = new Rect(rx, ryy, 250, 40);
                ItemFrame(row, ready ? Gold : new Color(0.45f, 0.42f, 0.38f), row.Contains(mouse), n == 0);
                MapIcons.Draw(tool == CraftKind.Caltrops ? MapIcons.Id.Gem : MapIcons.Id.Skull, new Vector2(row.x + 20, row.y + 20), ready ? Gold : new Color(0.85f, 0.82f, 0.75f), 3f);
                GUI.Label(new Rect(row.x + 40, row.y + 10, 130, 20), Crafting.ToolName(tool) + "  x" + n, UiSkin.Derive(small, ready ? Gold : new Color(0.9f, 0.87f, 0.8f), fontStyle: FontStyle.Bold));
                GUI.enabled = n > 0 && !ready;
                if (GUI.Button(new Rect(row.xMax - 76, row.y + 9, 70, 22), ready ? "Readied" : "Ready", UiSkin.Derive(UiSkin.Button, UiSkin.Button.normal.textColor, fontSize: 12))) progress.ReadyToolRpc((byte)tool);
                GUI.enabled = true;
                ryy += 48;
            }
            if (hover != null)
            {
                Rect(rx, ryy + 10, 260, 84, new Color(0.04f, 0.035f, 0.03f, 0.93f));
                GUI.Label(new Rect(rx + 10, ryy + 18, 240, 72), hover, UiSkin.Derive(small, small.normal.textColor, wrap: true));
            }
        }

        private void DrawMicLight(float w, float h)
        {
            var v = PlayerVoice.LocalVoice;
            if (v == null || !PlayerVoice.MicAvailable || Settings.VoiceMode == 2) return;

            if (PlayerLife.All.Count < 2) return;
            bool on = v.Speaking;

            float x = BarsX + HpWidth + 14f, y = h - HudFoot - 46f;
            Rect(x, y, 58, 18, new Color(0f, 0f, 0f, on ? 0.6f : 0.35f));
            Rect(x + 4, y + 5, 8, 8, on ? new Color(0.4f, 1f, 0.5f) : new Color(0.4f, 0.4f, 0.4f));
            GUI.Label(new Rect(x + 16, y, 44, 18), Settings.VoiceMode == 1 ? Binds.Label(Bind.PushToTalk) + " talk" : "MIC", small);
        }

        private string recapKiller, recapLines;

        private void DrawRecap(float w, float h)
        {
            if (string.IsNullOrEmpty(recapKiller)) return;
            var lines = (recapLines ?? "").Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            string[] only = lines.Length == 1 ? lines[0].Split('\t') : null;
            bool solo = only != null && only[0] == recapKiller;
            float pw = 300f, ph = solo ? 50f : 50f + lines.Length * 20f;
            float x = w - pw - 24f, y = h * 0.5f - ph / 2f;
            var amountStyle = UiSkin.Derive(small, new Color(1f, 0.55f, 0.45f), align: TextAnchor.MiddleRight);
            Rect(x, y, pw, ph, Panel);
            GUI.Label(new Rect(x + 12, y + 8, pw - 24, 20), "DOWNED BY", UiSkin.Derive(small, new Color(0.75f, 0.7f, 0.65f), fontStyle: FontStyle.Bold));
            GUI.Label(new Rect(x + 12, y + 24, pw - 24, 22), recapKiller, UiSkin.Derive(label, new Color(1f, 0.4f, 0.3f), fontStyle: FontStyle.Bold));
            if (solo)
            {
                if (only.Length > 1) GUI.Label(new Rect(x + pw - 72, y + 24, 60, 22), only[1], amountStyle);
                return;
            }
            for (int i = 0; i < lines.Length; i++)
            {
                var parts = lines[i].Split('\t');
                float ly = y + 48 + i * 20;
                GUI.Label(new Rect(x + 12, ly, pw - 80, 20), parts[0], small);
                if (parts.Length > 1) GUI.Label(new Rect(x + pw - 72, ly, 60, 20), parts[1], amountStyle);
            }
        }

        private void DrawSouls(float w, float h)
        {
            var cam = player.Camera;
            bool carrying = false;
            var rel = Reliquary.Current;
            if (rel != null && rel.Carrier.Value != player.NetworkObjectId)
            {
                var rs = UiScale.World(cam, rel.transform.position + Vector3.up * 1.1f);
                float rd = Vector3.Distance(cam.transform.position, rel.transform.position);
                if (rs.z > 0f && (rd < 30f || rel.Carried))
                    GUI.Label(new Rect(rs.x - 120, h - rs.y - 10, 240, 20), (rel.Carried ? "RELIQUARY (carried)  " : "RELIQUARY  ") + Mathf.RoundToInt(rel.Integrity.Value) + "%" + (rd > 8f ? "  " + Mathf.RoundToInt(rd) + "m" : ""),
                        UiSkin.Derive(small, rel.MarkerColor, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
            }
            foreach (var cy in Carryable.All) if (cy != null && cy.Carrier.Value == player.NetworkObjectId) carrying = true;
            foreach (var sk in SoulSkull.Skulls)
            {
                if (sk == null) continue;
                if (sk.Carrier.Value == player.NetworkObjectId) continue;
                var screen = UiScale.World(cam, sk.transform.position + Vector3.up * 0.9f);
                if (screen.z <= 0f) continue;
                float dist = Vector3.Distance(cam.transform.position, sk.transform.position);
                string text = (sk.Carried ? "SOUL (carried): " : "SOUL: ") + sk.SoulName + (dist > 8f ? "  " + Mathf.RoundToInt(dist) + "m" : "");
                GUI.Label(new Rect(screen.x - 120, h - screen.y - 10, 240, 20), text,
                    UiSkin.Derive(small, new Color(0.78f, 0.6f, 1f), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
            }
            if (!carrying || DungeonDirector.Layout == null) return;
            var way = DungeonDirector.Layout.WaystonePosition + Vector3.up * 2.9f;
            var ws = UiScale.World(cam, way);
            float wd = Vector3.Distance(player.transform.position, DungeonDirector.Layout.WaystonePosition);
            if (ws.z > 0f)
                GUI.Label(new Rect(ws.x - 120, h - ws.y - 10, 240, 20), "WAYSTONE  " + Mathf.RoundToInt(wd) + "m",
                    UiSkin.Derive(small, new Color(0.6f, 0.85f, 1f), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
        }

        private void DrawThreats(float w, float h)
        {
            var cam = player.Camera;
            foreach (var hp in Health.All)
            {
                if (hp == null || hp.Team != Team.Enemies || !hp.IsAlive) continue;
                var brain = hp.GetComponent<EnemyBrain>();
                if (brain == null || (brain.Status.Value & 4) == 0) continue;
                var world = hp.transform.position + Vector3.up * (hp.CenterHeight * 2f + 0.7f);
                var screen = UiScale.World(cam, world);
                if (screen.z <= 0f || screen.z > 22f) continue;
                float dMe = Vector3.Distance(player.transform.position, hp.transform.position);
                bool atMe = dMe < 4f;

                if (dMe > 6f && !InSight(cam.transform.position, hp)) continue;
                byte st = brain.Status.Value;

                string glyph = (st & 8) != 0 ? "!!" : (st & 16) != 0 ? "<!>" : (st & 32) != 0 ? ">>" : "!";
                if ((st & 32) != 0) atMe = atMe || Vector3.Distance(player.transform.position, hp.transform.position) < 8f;
                bool far = dMe > 12f && !atMe;
                float pulse = far ? 0.8f : 0.8f + 0.2f * Mathf.Sin(Time.time * 18f);
                int size = Mathf.RoundToInt((atMe ? 34 : far ? 17 : 24) * pulse);
                var c = atMe ? new Color(1f, 0.25f, 0.15f) : new Color(1f, 0.6f, 0.2f);
                var style = UiSkin.Derive(big, c, fontSize: size, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter, slot: 114);
                UiSkin.ShadowLabel(new Rect(screen.x - 50, h - screen.y - 26, 100, 40), glyph, style, new Color(0f, 0f, 0f, 0.8f), 2f);
            }
        }

        private void DrawAllies(float w, float h)
        {
            var cam = player.Camera;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || p == life) continue;
                var np = p.GetComponent<NetworkPlayer>();
                var world = p.transform.position + Vector3.up * 2.25f;
                var screen = UiScale.World(cam, world);
                float dist = Vector3.Distance(cam.transform.position, world);
                bool offScreen = screen.z <= 0f || screen.x < 0f || screen.x > w || screen.y < 0f || screen.y > h;

                if (p.Downed.Value && (offScreen || dist > 60f)) { DrawDownedPointer(w, h, cam, world, p, dist); continue; }
                if (screen.z <= 0f || dist > 60f) continue;
                float y = h - screen.y;
                bool downed = p.Downed.Value;
                var slot = np != null ? np.SlotColor : Color.white;
                float a = Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(10f, 60f, dist));
                string label = (np != null ? np.NameWithTitle : p.name) + (dist > 12f ? "  " + Mathf.RoundToInt(dist) + "m" : "");
                var style = UiSkin.Derive(small, new Color(slot.r * 0.5f + 0.5f, slot.g * 0.5f + 0.5f, slot.b * 0.5f + 0.5f, a), align: TextAnchor.MiddleCenter, fontStyle: FontStyle.Bold, slot: 115);
                GUI.Label(new Rect(screen.x - 110, y - 18, 220, 16), label, style);
                var voice = p.GetComponent<PlayerVoice>();
                if (voice != null && voice.Speaking)
                {
                    float lv = Mathf.Clamp01(voice.Level / 0.12f);
                    float bx = screen.x - 7;
                    for (int k = 0; k < 3; k++)
                    {
                        float bh = 3f + lv * (6f + 6f * Mathf.Abs(Mathf.Sin(Time.time * 14f + k * 1.7f)));
                        Rect(bx + k * 5, y - 22 - bh, 3, bh, new Color(0.45f, 1f, 0.55f, a));
                    }
                }
                if (downed)
                {
                    float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 6f);
                    string downText = p.Soul.Value ? "BLED OUT - carry the soul skull" : "DOWNED " + Mathf.CeilToInt(p.BleedLeft) + "s - hold F";
                    GUI.Label(new Rect(screen.x - 120, y - 2, 240, 18), downText,
                        UiSkin.Derive(small, new Color(1f, 0.3f, 0.25f, pulse), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
                    continue;
                }
                float bw = 54f;
                Rect(screen.x - bw / 2f - 1, y, bw + 2, 6, new Color(0f, 0f, 0f, 0.7f * a));
                Rect(screen.x - bw / 2f, y + 1, bw * p.Health.Fraction, 4, new Color(0.3f, 0.85f, 0.35f, a));
            }
        }

        private void DrawDownedPointer(float w, float h, Camera cam, Vector3 world, PlayerLife p, float dist)
        {
            if (p.Soul.Value)
            {
                var skull = SoulSkull.For(p.NetworkObjectId);
                if (skull != null) { world = skull.transform.position + Vector3.up * 0.5f; dist = Vector3.Distance(cam.transform.position, world); }
            }
            var local = cam.transform.InverseTransformPoint(world);
            var dir = new Vector2(local.x, local.y);
            if (local.z < 0f && dir.sqrMagnitude < 0.01f) dir = Vector2.down;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector2.up;
            dir.Normalize();
            var c = new Vector2(w / 2f, h / 2f);
            float rx = w / 2f - 70f, ry = h / 2f - 60f;
            float k = Mathf.Min(rx / Mathf.Max(Mathf.Abs(dir.x), 1e-3f), ry / Mathf.Max(Mathf.Abs(dir.y), 1e-3f));
            var at = c + new Vector2(dir.x, -dir.y) * k;
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 6f);
            var red = new Color(1f, 0.3f, 0.25f, pulse);

            float ang = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
            var keep = GUI.matrix;
            UiScale.Rotate(ang + 45f, at);
            Rect(at.x - 8, at.y - 8, 16, 16, red);
            Rect(at.x - 5, at.y - 5, 10, 10, new Color(0.15f, 0.02f, 0.02f, 0.9f));
            GUI.matrix = keep;
            var inward = (c - at).normalized;
            var lp = at + inward * 34f;
            string text = p.name + (p.Soul.Value ? "  SOUL  " : "  DOWN  ") + Mathf.RoundToInt(dist) + "m";
            GUI.Label(new Rect(lp.x - 90, lp.y - 9, 180, 18), text, UiSkin.Derive(small, red, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
        }

        private float fpsSmoothed = 60f, pingSmoothed = -1f, nextPingRead;
        public const float PingRow = 20f, PingRead = 0.5f, PingGood = 80f, PingFair = 160f;

        public static float TopLeftInset => Settings.ShowPing ? PingRow : 0f;

        private void DrawPing()
        {
            if (!Settings.ShowPing) return;
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (nm == null || !nm.IsListening) return;
            string text;
            Color c;
            if (nm.IsServer)
            {
                text = "Ping: host";
                c = new Color(0.6f, 1f, 0.6f);
            }
            else
            {
                if (Time.unscaledTime >= nextPingRead)
                {
                    nextPingRead = Time.unscaledTime + PingRead;
                    float rtt = nm.NetworkConfig.NetworkTransport.GetCurrentRtt(Unity.Netcode.NetworkManager.ServerClientId);
                    pingSmoothed = pingSmoothed < 0f ? rtt : Mathf.Lerp(pingSmoothed, rtt, 0.4f);
                }
                text = "Ping: " + Mathf.RoundToInt(Mathf.Max(0f, pingSmoothed)) + " ms";
                c = pingSmoothed <= PingGood ? new Color(0.6f, 1f, 0.6f) : pingSmoothed <= PingFair ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.4f, 0.35f);
            }
            GUI.Label(new Rect(16, 2, 200, 18), text, UiSkin.Derive(small, c, fontStyle: FontStyle.Bold));
        }

        private void DrawFps(float w)
        {
            fpsSmoothed = Mathf.Lerp(fpsSmoothed, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            if (!Settings.ShowFps) return;
            var c = fpsSmoothed >= 55f ? new Color(0.6f, 1f, 0.6f) : fpsSmoothed >= 30f ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.4f, 0.35f);
            GUI.Label(new Rect(w - 220, UiScale.H - 20, 206, 18), Mathf.RoundToInt(fpsSmoothed) + " fps  (" + (1000f / fpsSmoothed).ToString("F1") + " ms)",
                UiSkin.Derive(small, c, align: TextAnchor.UpperRight));
        }

        private void DrawLobby(float w, float h)
        {
            var director = DungeonDirector.Instance;
            if (director == null || !DungeonDirector.InLobby) return;

            int total = PlayerLife.All.Count, aboard = DungeonDirector.PlayersAboard();
            bool counting = director.PhaseEndsAt.Value > 0;
            bool midRun = director.RunInProgress;
            float pw = Mathf.Min(680f, w - 360f), x = w / 2f - pw / 2f, y = 10;
            Rect(x, y, pw, counting ? 84 : 62, Panel);
            var bannerLine = UiSkin.Derive(small, small.normal.textColor, align: TextAnchor.MiddleCenter, wrap: false, slot: 116);

            string title = midRun ? "CASTLE RAVENHOLD   ·   FLOOR " + director.NextDepth.Value + " CLEARED" : "CASTLE RAVENHOLD";
            GUI.Label(new Rect(x, y + 4, pw, 22), title, UiSkin.Derive(center, Gold));

            var diff = Enemies.Difficulty.Level;
            bool host = Unity.Netcode.NetworkManager.Singleton.IsHost;
            string cls = ClassDefinition.For(progress.ClassId.Value).Name;
            string line2 = midRun
                ? (progress.LateJoiner.Value ? cls + " (" + Binds.Show("B") + " to choose your class)   ·   " : "") + "Rest, trade and gamble.   The carriage goes down to floor " + (director.NextDepth.Value + 1) + "."
                : cls + " (" + Binds.Show("B") + " to change)   ·   " + diff.Name + " difficulty (" + (host ? "set it with Corwin" : "the host sets it with Corwin") + ")" +
                  (director.RunOmen != Omen.None ? "   ·   Omen: " + DungeonDirector.OmenName(director.RunOmen) : "");
            if (Unity.Netcode.NetworkManager.Singleton.ConnectedClientsIds.Count > 1 || PlayerLife.All.Count > 1)
                line2 += "   ·   Loot: " + (director.FindersKeepers.Value ? "finders keepers" : "shared") + (host ? " (set it with Corwin)" : "");
            GUI.Label(new Rect(x + 10, y + 24, pw - 20, 18), UiSkin.Fit(line2, bannerLine, pw - 20), bannerLine);
            var seatLine = UiSkin.Derive(bannerLine, aboard > 0 ? Gold : new Color(0.85f, 0.82f, 0.78f), slot: 117);
            GUI.Label(new Rect(x + 10, y + 41, pw - 20, 18), UiSkin.Fit(Binds.Rekey("Sit on Corwin's carriage (F) to set off   ·   F on Corwin: difficulty and supplies   ·   " + aboard + " / " + total + " seated"), seatLine, pw - 20), seatLine);
            if (counting)
            {
                int seconds = Mathf.Max(0, Mathf.CeilToInt((float)(director.PhaseEndsAt.Value - Unity.Netcode.NetworkManager.Singleton.ServerTime.Time)));
                GUI.Label(new Rect(x, y + 58, pw, 24), "The carriage departs in " + seconds + "...", UiSkin.Derive(center, Gold, fontSize: 17));
            }
        }

        private void DrawFade(float w, float h)
        {
            if (fadeOutStart >= 0f)
            {
                float k = Mathf.Clamp01((Time.time - fadeOutStart) / fadeOutLength);
                if (Time.time - fadeOutStart > fadeOutLength + 3f) fadeOutStart = -1f;
                else Rect(0, 0, w, h, new Color(0f, 0f, 0f, k * k));
            }

            if (departStart >= 0f)
            {
                float k = Mathf.Clamp01((Time.time - departStart) / departLength);
                float bar = h * 0.12f * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k * 3f));
                Rect(0, 0, w, bar, Color.black);
                Rect(0, h - bar, w, bar, Color.black);
                Rect(0, 0, w, h, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 0.97f, k))));
                if (k > 0.45f && k < 0.98f)
                {
                    float ta = Mathf.Sin((k - 0.45f) / 0.53f * Mathf.PI);
                    UiSkin.Shadowed(new Rect(0, h * 0.78f - 20, w, 40), "INTO THE DEEP", UiSkin.Derive(big, new Color(0.95f, 0.85f, 0.6f, ta)));
                    GUI.Label(new Rect(0, h * 0.78f + 26, w, 26), "\u201C" + HymnLine + "\u201D", UiSkin.Derive(center, new Color(0.85f, 0.78f, 0.62f, ta), fontSize: 17, fontStyle: FontStyle.Italic));
                }
                if (k >= 1f && !arrivingFromBeam) departStart = -1f;
                return;
            }
            if (whiteFade > 0f)
            {
                whiteFade = Mathf.MoveTowards(whiteFade, 0f, Time.deltaTime * 0.55f);
                Rect(0, 0, w, h, new Color(1f, 0.97f, 0.88f, Mathf.SmoothStep(0f, 1f, whiteFade)));
            }
            fade = Mathf.MoveTowards(fade, 0f, Time.deltaTime * 0.8f);
            if (fade <= 0f) return;
            Rect(0, 0, w, h, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, fade)));
        }

        private void DrawSeatPrompt(float w, float h)
        {
            if (Player.CampSeat.Prompt != null && !shopOpen && !forgeOpen && life.Seat.Value < 0)
            {
                GUI.Label(new Rect(0, h / 2f + 92, w, 24), Binds.Rekey(Player.CampSeat.Prompt), center);
                return;
            }
            var ride = CarriageRide.Instance;
            if (ride == null || !DungeonDirector.InLobby || ride.Riding || shopOpen || forgeOpen || life.Downed.Value) return;
            string text = null;
            if (life.Seat.Value >= 0) text = "Seated on the carriage   -   F  stand up";
            else if (life.NearestFreeSeat(ride) >= 0) text = "F  Sit on the back of the carriage (ready to go)";
            if (text != null) GUI.Label(new Rect(0, h / 2f + 92, w, 24), text, center);
        }

        private bool NearVendor(Shop.Vendor v) => !life.Downed.Value && Shop.InReach(v, player.transform.position);

        public Shop.Vendor? DebugStallHere() => StallHere();

        private Shop.Vendor? StallHere()
        {
            if (DungeonDirector.InLobby) return null;
            if (NearVendor(Shop.Vendor.Merchant)) return Shop.Vendor.Merchant;
            if (NearVendor(Shop.Vendor.Shrine)) return Shop.Vendor.Shrine;
            if (NearVendor(Shop.Vendor.Yard)) return Shop.Vendor.Yard;
            if (NearVendor(Shop.Vendor.Carriage)) return Shop.Vendor.Carriage;
            if (NearVendor(Shop.Vendor.Runewright)) return Shop.Vendor.Runewright;
            return null;
        }

        private RunPhase lastPhase;
        private double floorTimesRun = -1;

        public static readonly List<float> FloorTimes = new List<float>();

        private void WatchFloorTime()
        {
            var dd = DungeonDirector.Instance;
            if (dd == null || Unity.Netcode.NetworkManager.Singleton == null) return;
            var phase = dd.Phase.Value;
            if (lastPhase != RunPhase.Exploring && phase == RunPhase.Exploring) FloorReport.Begin();
            if (lastPhase == RunPhase.Exploring && phase == RunPhase.FloorCleared)
            {
                FloorReport.Finish(CurrentDepth() + 1);
                float took = (float)(Unity.Netcode.NetworkManager.Singleton.ServerTime.Time - dd.FloorBegan.Value);
                if (floorTimesRun != dd.RunStartedAt.Value) { floorTimesRun = dd.RunStartedAt.Value; FloorTimes.Clear(); }
                FloorTimes.Add(took);
                bool best = Records.SubmitFloorTime(took);
                if (dd.DailyRun.Value)
                {
                    Deeds.Earn(Deeds.Deed.DailyFloor, "A daily descent");
                    Feats.Earn(Feats.Feat.DailyFloor);
                }
                Feed((best ? "NEW RECORD - fastest floor: " : "Floor cleared in ") + Records.Clock(took), best ? new Color(1f, 0.85f, 0.4f) : new Color(0.85f, 0.8f, 0.7f));
            }
            lastPhase = phase;
        }

        private void DrawRecords(float w, float h)
        {
            if (!DungeonDirector.InLobby) return;

            var toSlab = Lobby.RecordsSpot - player.transform.position;
            toSlab.y = 0f;
            if (toSlab.magnitude > 2.6f || Vector3.Dot(player.transform.forward, toSlab.normalized) < 0.55f) return;
            var lines = Records.Lines;
            int deedRows = (Deeds.Listed.Length + 1) / 2;
            int secrets = Feats.Earned, secretRows = (secrets + 1) / 2;
            var fallen = Records.Fallen;
            float pw = 460f, ph = 46f + lines.Length * 22f + 34f + deedRows * 19f + 30f + secretRows * 19f + (fallen.Length > 0 ? 30f + fallen.Length * 18f : 0f);
            var r = new Rect(w / 2f - pw / 2f, 96f, pw, ph);
            UiSkin.Panel(r, 0.94f);
            GUI.Label(new Rect(r.x, r.y + 8, pw, 24), "THE HALL OF RECORDS", UiSkin.Derive(center, Gold, fontStyle: FontStyle.Bold));
            var ink = new Color(0.92f, 0.88f, 0.8f);
            for (int i = 0; i < lines.Length; i++)
            {
                var parts = lines[i].Split(new[] { "  " }, System.StringSplitOptions.RemoveEmptyEntries);
                var row = new Rect(r.x + 26, r.y + 38 + i * 22, pw - 52, 20);
                GUI.Label(row, parts[0].Trim(), UiSkin.Derive(small, ink, fontSize: 14, align: TextAnchor.MiddleLeft));
                GUI.Label(row, parts.Length > 1 ? parts[parts.Length - 1].Trim() : "", UiSkin.Derive(small, Gold, fontSize: 14, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleRight));
            }

            float dy = r.y + 40 + lines.Length * 22f, col = (pw - 52) / 2f;
            GUI.Label(new Rect(r.x + 26, dy, pw - 52, 20), "DEEDS   " + Deeds.ListedDone + " / " + Deeds.Listed.Length, UiSkin.Derive(small, Gold, fontSize: 14, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleLeft));
            for (int i = 0; i < Deeds.Listed.Length; i++)
            {
                var (deed, name) = Deeds.Listed[i];
                bool done = Deeds.Has(deed);
                GUI.Label(new Rect(r.x + 26 + (i % 2) * col, dy + 24 + (i / 2) * 19f, col, 18), (done ? "+  " : "-  ") + name,
                    UiSkin.Derive(small, done ? new Color(0.95f, 0.85f, 0.5f) : new Color(0.76f, 0.72f, 0.66f), fontSize: 12, align: TextAnchor.MiddleLeft));
            }

            float sy = dy + 30 + deedRows * 19f;
            GUI.Label(new Rect(r.x + 26, sy, pw - 52, 20), "SECRETS FOUND   " + secrets + " / " + Feats.Count, UiSkin.Derive(small, new Color(0.7f, 0.8f, 0.95f), fontSize: 14, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleLeft));
            GUI.Label(new Rect(r.x + 26, sy, pw - 52, 20), "INSCRIPTIONS READ   " + InscriptionReader.ReadCount + " / " + World.DungeonBuilder.InscriptionTotal, UiSkin.Derive(small, new Color(0.82f, 0.76f, 0.62f), fontSize: 12, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleRight));
            for (int i = 0, k = 0; i < Feats.Count; i++)
            {
                var f = (Feats.Feat)i;
                if (!Feats.Has(f)) continue;
                GUI.Label(new Rect(r.x + 26 + (k % 2) * col, sy + 24 + (k / 2) * 19f, col, 18), "+  " + Feats.Describe(f), UiSkin.Derive(small, new Color(0.8f, 0.87f, 0.97f), fontSize: 12, align: TextAnchor.MiddleLeft));
                k++;
            }

            if (fallen.Length > 0)
            {
                float fy = sy + 30 + secretRows * 19f;
                GUI.Label(new Rect(r.x + 26, fy, pw - 52, 20), "THE FALLEN", UiSkin.Derive(small, new Color(0.85f, 0.55f, 0.5f), fontSize: 14, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleLeft));
                for (int i = 0; i < fallen.Length; i++)
                    GUI.Label(new Rect(r.x + 26, fy + 22 + i * 18f, pw - 52, 18), fallen[i], UiSkin.Derive(small, new Color(0.8f, 0.75f, 0.7f), fontSize: 12, fontStyle: FontStyle.Italic, align: TextAnchor.MiddleLeft));
            }
        }

        private bool panelWasOpen;

        private float panelOpenedAt;
        public void OpenStall(Shop.Vendor v) { shopOpen = true; shopVendor = v; forgeOpen = runeOpen = invOpen = false; panelOpenedAt = Time.time; }
        public void OpenForge(ForgeTab tab = ForgeTab.Anvil) { forgeOpen = true; forgeTab = tab; shopOpen = runeOpen = invOpen = false; panelOpenedAt = Time.time; }

        private void UseStation(CampStations.Job j)
        {
            if (CampStations.IsSmithy(j))
            {
                if (NearAnvil() == null) return;
                OpenForge(j == CampStations.Job.Grindstone ? ForgeTab.Grindstone : j == CampStations.Job.Hearth ? ForgeTab.Hearth : ForgeTab.Anvil);
                return;
            }
            var v = CampStations.VendorOf(j).Value;
            var keeper = PlayerProgress.VendorFolk(v);
            if (!NearVendor(v)) { Feed(Dialogue.NameOf(keeper) + " is away from " + CampStations.Get(j).Noun + " just now.", new Color(0.75f, 0.72f, 0.68f)); return; }
            Dialogue.HoldFor(keeper);
            if (v == Shop.Vendor.Runewright) OpenRunes();
            else OpenStall(v);
        }

        private string StationPrompt(CampStations.Station s)
        {
            string key = Binds.Live(Bind.Interact) + "   ";
            int level = progress.WeaponLevel.Value;
            switch (s.Job)
            {
                case CampStations.Job.Anvil:
                    return key + "The anvil  -  " + (level >= Anvil.MaxLevel ? "your " + ClassDefinition.WeaponName(progress.ClassId.Value) + " is +" + level + " (hone it at the grindstone)"
                        : "temper your " + ClassDefinition.WeaponName(progress.ClassId.Value) + " (+" + level + "), choose its path and edges");
                case CampStations.Job.Grindstone:
                    return key + "The grindstone  -  hone a +" + Anvil.MaxLevel + " blade";
                case CampStations.Job.Hearth:
                    return key + "The forge  -  melt pack gear down for embers" + (progress.BagCount > 0 ? " (" + progress.BagCount + " in your pack)" : "");
            }
            var v = CampStations.VendorOf(s.Job).Value;
            string noun = char.ToUpperInvariant(s.Noun[0]) + s.Noun.Substring(1);
            if (!NearVendor(v)) return noun + "  -  " + Dialogue.NameOf(PlayerProgress.VendorFolk(v)) + " is away";
            return key + noun + "  -  " + (s.Job == CampStations.Job.Merchant ? "potions and provisions"
                : s.Job == CampStations.Job.Runes ? "sigils and ability ranks" : "drills: a stat for gold");
        }
        public void OpenRunes() { runeOpen = true; shopOpen = forgeOpen = invOpen = false; panelOpenedAt = Time.time; }

        private void OpenUpgrades()
        {
            if (progress.WeaponChoicePending || progress.PendingChoices == 0) { OpenForge(); return; }
            OpenRunes();
            int q = progress.Rank(AbilitySlot.Q), e = progress.Rank(AbilitySlot.E);
            ysTab = q < AbilityRanks.MaxRank && progress.Sigils.Value >= AbilityRanks.SigilCost(q) ? 0
                : e < AbilityRanks.MaxRank && progress.Sigils.Value >= AbilityRanks.SigilCost(e) ? 1 : 2;
        }

        private void OpenYard() { shopOpen = true; shopVendor = Shop.Vendor.Yard; forgeOpen = runeOpen = invOpen = false; panelOpenedAt = Time.time; }

        private void Update()
        {
            bool panel = shopOpen || forgeOpen || invOpen || runeOpen;
            if (panel != panelWasOpen) { panelWasOpen = panel; Art.Sfx.Play2D(panel ? Art.Sound.UiOpen : Art.Sound.UiClose, 0.8f); }
            WatchFloorTime();
            hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, Time.deltaTime * 1.5f);
            Heartbeat();
            StateGrade();
            Tips.Check(player);
            BestiarySketch.Tick(player);

            var keyboard = Keyboard.current;
            var stall = StallHere();
            bool near = stall != null;
            var anvil = NearAnvil();

            CampStations.Station station = null;
            if (DungeonDirector.InLobby && !life.Downed.Value && !MenuOpen && !Dialogue.Open && Dialogue.Aimed == null)
            {
                var sAim = CampStations.Aimed(player.AimOrigin, player.AimForward, out float sDist);
                var sThing = sAim != null ? Interactable.Nearest(player.AimOrigin, player.AimForward, progress) : null;
                if (sAim != null && (sThing == null || Vector3.Distance(player.AimOrigin, sThing.transform.position + Vector3.up * 0.6f) > sDist + 0.3f)) station = sAim;
            }
            CampStations.LocalAimed = station;

            bool anvilFirst = anvil != null && (!near || Vector3.Distance(player.transform.position, anvil.transform.position) <
                Vector3.Distance(player.transform.position, Shop.Position(stall.Value).Value));

            bool merged = Binds.Merged;
            bool interact = keyboard != null && Binds.Down(Bind.Interact) && (!merged || PlayerLife.ShiftHeld || !life.UseHasWorldTarget());
            bool lift = keyboard != null && Binds.Down(Bind.Interact) && (!merged || PlayerLife.ShiftHeld);
            bool catFirst = lift && !MenuOpen && Interactable.Nearest(player.AimOrigin, player.AimForward, progress) is CampCat;

            bool panelUp = shopOpen || forgeOpen || runeOpen;
            if (panelUp && keyboard != null && Binds.Down(Bind.Interact) && !(merged && PlayerLife.ShiftHeld) && Time.time - panelOpenedAt > 0.2f)
                shopOpen = forgeOpen = runeOpen = false;
            else if (catFirst) ((CampCat)Interactable.Nearest(player.AimOrigin, player.AimForward, progress)).PickUpRpc(player.NetworkObject);
            else if (station != null && keyboard != null && Binds.Down(Bind.Interact) && !(merged && PlayerLife.ShiftHeld)) UseStation(station.Job);
            else if (interact && !(merged && PlayerLife.ShiftHeld))
            {
                if (shopOpen && shopVendor == Shop.Vendor.Smith) { shopOpen = false; forgeOpen = false; }
                else if (anvilFirst)
                {
                    if (forgeOpen) forgeOpen = false;
                    else OpenForge(DungeonDirector.InLobby ? (ForgeTab)CampStations.NearestSmithy(player.transform.position) : ForgeTab.Anvil);
                    shopOpen = false;
                }
                else if (near && stall.Value == Shop.Vendor.Runewright) { runeOpen = !runeOpen; shopOpen = false; forgeOpen = false; }
                else if (near) { shopOpen = !shopOpen; forgeOpen = false; runeOpen = false; shopVendor = stall.Value; }
            }
            if (keyboard != null && Binds.Down(Bind.Inventory) && !shopOpen && !forgeOpen && !runeOpen && !CharacterSelect.Open && !PauseMenu.Open && !Wardrobe.Open) invOpen = !invOpen;
            if (keyboard != null && Binds.Down(Bind.Upgrades) && CampWide && !CharacterSelect.Open && !PauseMenu.Open && !Wardrobe.Open && !Dialogue.Open && !DevMenu.Open
                && !BlackjackTable.LocalOpen && !PokerDiceTable.LocalSeated && !BellFrame.LocalOpen && !ArmWrestle.LocalOpen)
            {
                if (forgeOpen || runeOpen || (shopOpen && Shop.Remote(shopVendor))) forgeOpen = runeOpen = shopOpen = false;
                else OpenUpgrades();
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { shopOpen = forgeOpen = invOpen = runeOpen = false; replaceDrop = null; }
            if (ReplaceOpen && (life.Downed.Value || Vector3.Distance(player.transform.position, replaceDrop.transform.position) > replaceDrop.Range + 1.5f)) replaceDrop = null;
            if (runeOpen && !CampWide && !NearVendor(Shop.Vendor.Runewright)) runeOpen = false;

            if (lift && !near && anvil == null && !MenuOpen &&
                PlayerLife.DownedNear(player.transform.position, life) == null && !PlayerLife.IsDragging(player.NetworkObjectId) &&
                Interactable.Nearest(player.AimOrigin, player.AimForward, progress) is GearDrop stow && !progress.BagFull)
                stow.StowRpc(player.NetworkObject);
            if (keyboard != null && Binds.Down(Bind.Scrap) && !MenuOpen &&
                Interactable.Nearest(player.AimOrigin, player.AimForward, progress) is GearDrop scrap)
            {
                if (anvil != null) scrap.ScrapRpc(player.NetworkObject);
                else Feed("Only Hobb scraps gear: carry it to his anvil at camp (or take it into your pack with F).", new Color(1f, 0.75f, 0.45f));
            }
            if (shopOpen && !NearVendor(shopVendor) && !(CampWide && Shop.Remote(shopVendor))) shopOpen = false;
            if (anvil == null && !CampWide) forgeOpen = false;
            bool inspect = keyboard != null && keyboard.leftAltKey.isPressed && !life.Downed.Value;
            MenuOpen = shopOpen || forgeOpen || invOpen || runeOpen || ReplaceOpen || DevMenu.Open || inspect || BlackjackTable.LocalOpen || PokerDiceTable.LocalSeated || BellFrame.LocalOpen || ArmWrestle.LocalOpen || CharacterSelect.Open || PauseMenu.Open || Wardrobe.Open || Dialogue.Open;
            InventoryOpen = invOpen;
            statsHeld = DebugShowStats || (keyboard != null && Binds.Held(Bind.Stats) && !Wardrobe.Open);
            PanelShowing = MenuOpen || statsHeld || pageShown >= 0;

            if (keyboard != null && PlayerProgress.ClassChangeAllowed && !MenuOpen)
            {
                for (int i = 0; i < ClassDefinition.ById.Length && i < 9; i++)
                {
                    var key = keyboard[(Key)((int)Key.Digit1 + i)];
                    if (key.wasPressedThisFrame && progress.ClassId.Value != (ClassId)i)
                    {
                        progress.ChooseClassRpc((ClassId)i);
                        Art.Sfx.Play2D(Art.Sound.Purchase, 0.6f);
                    }
                }
            }
        }

        private void EnsureStyles()
        {
            if (white != null && label != null) return;
            white = Texture2D.whiteTexture;
            UiSkin.Apply();
            label = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            label.normal.textColor = new Color(0.94f, 0.9f, 0.84f);
            small = new GUIStyle(label) { fontSize = 13, fontStyle = FontStyle.Normal };
            big = new GUIStyle(label) { fontSize = 36, alignment = TextAnchor.MiddleCenter, font = UiSkin.TitleFont, fontStyle = FontStyle.Normal };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            richSmall = new GUIStyle(small) { richText = true };
        }

        private void OnGUI()
        {
            useGUILayout = false;
            if (player == null) return;
            UiSkin.Apply();
            EnsureStyles();
            if (CharacterSelect.Open) return;

            float w = UiScale.W, h = UiScale.H;
            UiTimer.Begin();
            if (Cinematic) { DrawFade(w, h); return; }
            if (PhotoMode) return;

            AfflictionOverlay.PaintOnce();

            if (Time.time < letterboxUntil)
            {
                float k = Mathf.Clamp01((letterboxUntil - Time.time) / 0.8f);
                float bar = h * 0.12f * k;
                Rect(0, 0, w, bar, Color.black);
                Rect(0, h - bar, w, bar, Color.black);
            }

            if (!Player.PlayerDebuffs.LocalBlind) DrawEnemyBars();
            DrawPylons();
            DrawPhoenixes();
            var stonePouch = player.GetComponent<Flasks>();
            if (stonePouch != null && stonePouch.InStasis)
            {
                Rect(0, 0, UiScale.W, UiScale.H, new Color(0.55f, 0.57f, 0.62f, 0.32f));
            }
            UiTimer.Mark("DrawEnemyBars");
            if (!Player.PlayerDebuffs.LocalBlind) DrawRelicTags();
            UiTimer.Mark("DrawRelicTags");
            DrawDamageNumbers();
            UiTimer.Mark("DrawDamageNumbers");
            DrawCombos();
            UiTimer.Mark("DrawCombos");
            DrawCampReadouts(w, h);
            UiTimer.Mark("DrawCampReadouts");
            DrawRecords(w, h);
            UiTimer.Mark("DrawRecords");
            FloorReport.Draw(w, h);
            DrawHidden(w, h);
            UiTimer.Mark("DrawHidden");
            DrawPings(w, h);
            UiTimer.Mark("DrawPings");
            DrawVignette(w, h);
            UiTimer.Mark("DrawVignette");
            DrawAfflictions(w, h);
            UiTimer.Mark("DrawAfflictions");
            DrawHitDirections(w, h);
            UiTimer.Mark("DrawHitDirections");
            DrawThreats(w, h);
            UiTimer.Mark("DrawThreats");
            DrawMicLight(w, h);
            UiTimer.Mark("DrawMicLight");
            DrawSouls(w, h);
            UiTimer.Mark("DrawSouls");
            DrawAllies(w, h);
            UiTimer.Mark("DrawAllies");
            if (!SeatedGame)
            {
                DrawCrosshair(w, h);
                UiTimer.Mark("Crosshair");
                bool introBars = BossIntroUp;
                if (!introBars)
                {
                    DrawVitals(w, h);
                    DrawWallet(w, h);
                }
                UiTimer.Mark("Vitals.Rest");
                if (!introBars) DrawAbilities(w, h);
            }
            UiTimer.Mark("Abilities");
            DrawBoss(w);
            UiTimer.Mark("DrawBoss");
            DrawTally(w, h);
            UiTimer.Mark("DrawTally");
            DrawRoomCleared(w, h);
            UiTimer.Mark("DrawRoomCleared");
            DrawRage(w);
            UiTimer.Mark("DrawRage");
            DrawRevive(w, h);
            UiTimer.Mark("DrawRevive");
            DrawPhase(w, h);
            UiTimer.Mark("DrawPhase");
            bool wheelOpen = Player.PlayerPings.WheelOpenLocal || Player.Emotes.WheelOpenLocal;
            if (!wheelOpen) DrawBanner(w, h);
            UiTimer.Mark("DrawBanner");
            if (!statsHeld && !wheelOpen) DrawTitleCard(w, h);
            UiTimer.Mark("DrawTitleCard");
            DrawBossIntro(w, h);
            UiTimer.Mark("DrawBossIntro");
            DrawTaunt(w, h);
            UiTimer.Mark("DrawTaunt");
            DrawPage(w, h);
            UiTimer.Mark("DrawPage");

            bool panel = shopOpen || forgeOpen || runeOpen || invOpen || statsHeld || pageShown >= 0 || EventLog.Showing;
            if (!panel && !MenuOpen) DrawControlsHint(w, h);
            UiTimer.Mark("DrawControlsHint");
            DrawHold(w, h);
            if (!panel)
            {
                Tips.Draw(w, h);
                UiTimer.Mark("Tips.Draw");
                DrawContract();
                UiTimer.Mark("DrawContract");
                DrawParty();
                DrawSeals(w);
                UiTimer.Mark("DrawParty");
                if (!MenuOpen) DrawLobby(w, h);
                UiTimer.Mark("DrawLobby");
                if (!PauseMenu.Open) DrawFeed(h);
                UiTimer.Mark("DrawFeed");
            }
            DrawForge(w, h);
            UiTimer.Mark("DrawForge");
                DrawMerchant(w, h);
                UiTimer.Mark("DrawMerchant");
            DrawRunewright(w, h);
            UiTimer.Mark("DrawRunewright");
            DrawFps(w);
            UiTimer.Mark("DrawFps");
            DrawPing();

            var toastPhase = World.DungeonDirector.Instance != null ? World.DungeonDirector.Instance.Phase.Value : RunPhase.Exploring;
            if (!panel && !PauseMenu.Open && toastPhase != RunPhase.Wiped && toastPhase != RunPhase.RunComplete) DrawToasts(w, h);
            UiTimer.Mark("DrawToasts");
            if (statsHeld) DrawStatSheet(w, h);
            UiTimer.Mark("DrawStatSheet");

            if (invOpen) DrawInventory(w, h);
            else if (ReplaceOpen) DrawReplace(w, h);
            UiTimer.Mark("DrawInventory");
            DrawFade(w, h);
        }

        private static string holdText;
        private static float holdFrac;
        private static int holdFrame = -10;
        private static GUIStyle holdStyle;

        public static void ShowHold(string text, float fraction)
        {
            holdText = text;
            holdFrac = Mathf.Clamp01(fraction);
            holdFrame = Time.frameCount;
            if (NetworkPlayer.Local != null) NetworkPlayer.Local.Sustain(Art.RigAction.Pick);
        }

        private void DrawHold(float w, float h)
        {
            if (holdFrame < Time.frameCount - 1 || string.IsNullOrEmpty(holdText)) return;
            var r = new Rect(w / 2f - 110f, h * 0.62f, 220f, 14f);
            UiSkin.Rect(r, new Color(0f, 0f, 0f, 0.6f));
            UiSkin.Rect(new Rect(r.x, r.y, r.width * holdFrac, r.height), new Color(0.9f, 0.8f, 0.5f));
            holdStyle ??= new GUIStyle(UiSkin.Small) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(r.x, r.y - 22f, r.width, 20f), holdText, holdStyle);
        }

        private void DrawRelicTags()
        {
            var cam = Art.ViewCamera.Current;
            if (cam == null) return;
            foreach (var d in LootDrop.All)
            {
                if (d == null || d.Kind.Value != LootKind.Relic) continue;
                var at = d.transform.position + Vector3.up * 1.4f;
                float dist = Vector3.Distance(cam.transform.position, at);
                if (dist > 30f) continue;
                var sp = UiScale.World(cam, at);
                if (sp.z <= 0f) continue;

                if (Physics.Linecast(cam.transform.position, at, out var block, ~0, QueryTriggerInteraction.Ignore) && block.collider.GetComponentInParent<LootDrop>() == null && block.collider.GetComponentInParent<Player.NetworkPlayer>() == null) continue;
                var relic = d.RelicId;
                var c = Relics.GemColor(relic);
                float a = Mathf.Clamp01((30f - dist) / 8f);
                var r = new Rect(sp.x - 160f, UiScale.H - sp.y - 30f, 320f, 22f);
                string name = "RELIC:  " + Relics.Name(relic);
                var nameStyle = UiSkin.Derive(label, new Color(Mathf.Lerp(c.r, 1f, 0.55f), Mathf.Lerp(c.g, 1f, 0.55f), Mathf.Lerp(c.b, 1f, 0.55f), a), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter);
                bool near = dist < 9f;
                string describe = near ? Relics.Describe(relic) : null;
                var describeStyle = UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.85f * a), align: TextAnchor.MiddleCenter, wrap: true);
                float plateW = Mathf.Min(r.width, Measure(nameStyle, name).x + 16f);
                float describeH = near ? MeasureHeight(describeStyle, describe, r.width - 12f) : 0f;
                if (near) plateW = r.width;
                UiSkin.Rect(new Rect(sp.x - plateW / 2f, r.y, plateW, r.height + describeH + 2f), new Color(0f, 0f, 0f, 0.55f * a));
                UiSkin.Shadowed(r, name, nameStyle, a);
                if (near) GUI.Label(new Rect(r.x + 6f, r.y + 20f, r.width - 12f, describeH), describe, describeStyle);
            }
            foreach (var i in Interactable.All)
            {
                if (!(i is Triptych t) || !t.Open) continue;
                var at = t.transform.position + Vector3.up * 1.45f;
                float dist = Vector3.Distance(cam.transform.position, at);
                if (dist > 30f || dist < TriptychTagNear) continue;
                var sp = UiScale.World(cam, at);
                if (sp.z <= 0f) continue;
                if (Physics.Linecast(cam.transform.position, at, out var block, ~0, QueryTriggerInteraction.Ignore) && block.collider.GetComponentInParent<Player.NetworkPlayer>() == null) continue;
                float a = Mathf.Clamp01((30f - dist) / 8f) * Mathf.Clamp01((dist - TriptychTagNear) / 1.5f);
                var style = UiSkin.Derive(label, new Color(1f, 0.85f, 0.55f, a), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter, slot: 328);
                float plateW = Measure(style, t.OfferLine).x + 16f;
                var r = new Rect(sp.x - plateW / 2f, UiScale.H - sp.y - 30f, plateW, 22f);
                UiSkin.Rect(r, new Color(0f, 0f, 0f, 0.55f * a));
                UiSkin.Shadowed(r, t.OfferLine, style, a);
            }
        }

        private const float TriptychTagNear = 3.5f;

        private void DrawPouchFull()
        {
            var pouch = player.GetComponent<Flasks>();
            if (pouch == null) return;
            foreach (var d in LootDrop.All)
            {
                if (d == null) continue;
                var k = d.Kind.Value;
                if (k != LootKind.PotionHP && k != LootKind.PotionMP && k != LootKind.RareItem && k != LootKind.Curio) continue;
                var off = d.transform.position - player.transform.position; off.y *= 0.5f;
                if (off.magnitude > 1.8f) continue;
                if (k == LootKind.Curio)
                {
                    if (pouch.CurioSlot.Value == 0) continue;
                    var lying = (Curio)d.Amount.Value;
                    GUI.Label(new Rect(0, UiScale.H / 2f + 44f, UiScale.W, 22f), "CURIO IN HAND  -  " + Curios.Name(lying) + " lies here; use your " + Curios.Name(pouch.CurioHeld) + " (" + Binds.Live(Bind.Curio) + ") to make room",
                        UiSkin.Derive(small, Curios.Color(lying), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter, slot: 322));
                    return;
                }
                if (k == LootKind.RareItem)
                {
                    if (pouch.Rare.Value == 0) continue;
                    var found = (RareItem)d.Amount.Value;
                    GUI.Label(new Rect(0, UiScale.H / 2f + 44f, UiScale.W, 22f), "SLOT 5 FULL  -  " + RareItems.Name(found) + " lies here; use your " + RareItems.Name(pouch.RareHeld) + " (5) to make room",
                        UiSkin.Derive(small, RareItems.Color(found), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
                    return;
                }
                var kind = k == LootKind.PotionHP ? Flasks.Kind.Health : Flasks.Kind.Mana;
                if (!pouch.IsFull(kind)) continue;
                GUI.Label(new Rect(0, UiScale.H / 2f + 44f, UiScale.W, 22f), "POUCH FULL  -  " + (kind == Flasks.Kind.Health ? "Health" : "Mana") + " Potions " + Flasks.Max + "/" + Flasks.Max + "  (drink one to make room)",
                    UiSkin.Derive(small, Flasks.ColorOf(kind), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
                return;
            }
        }

        private const float RangedReach = 6f;
        private float rangeCheckAt;
        private bool outOfRange;
        private int lastPromptFrame = -10;
        private Vector2 promptAt;

        private void DrawOutOfRange(Vector2 c)
        {
            if (Time.time >= rangeCheckAt)
            {
                rangeCheckAt = Time.time + 0.1f;
                outOfRange = false;
                float reach = player.ActiveKit.AttackRange;
                if (reach > 0f && Physics.Raycast(player.AimOrigin, player.AimForward, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore))
                {
                    var h = hit.collider.GetComponentInParent<Health>();

                    if (h != null && h.Team == Team.Enemies && h.IsAlive && hit.distance > reach + 0.6f) outOfRange = true;
                }
            }
            if (!outOfRange || BossIntroShowing || player.ActiveKit.AttackRange < RangedReach || Time.frameCount - lastPromptFrame <= 2) return;
            GUI.Label(new Rect(c.x - 100f, c.y + 24f, 200f, 18f), "OUT OF RANGE  (" + player.ActiveKit.AttackRange.ToString(player.ActiveKit.AttackRange < 10f ? "F1" : "F0") + " m)",
                UiSkin.Derive(small, new Color(1f, 0.55f, 0.4f, 0.9f), fontStyle: FontStyle.Bold, align: TextAnchor.UpperCenter));
        }

        private static float hitMarkAt = -10f, killMarkAt = -10f;
        private static bool hitMarkHeavy;

        public static void HitMark(bool kill, bool heavy)
        {
            hitMarkAt = Time.time;
            hitMarkHeavy = heavy;
            var local = Player.NetworkPlayer.Local;
            local?.ConfirmLanded(kill, heavy);
            if (local != null && local.TryGetComponent<PlayerProgress>(out var lp)) Art.Impacts.Landed(Art.Impacts.WeaponOf(lp.ClassId.Value, lp.HeirloomDrawn), heavy);
            if (kill)
            {
                killMarkAt = Time.time;
                Art.Sfx.Play2D(Art.Sound.KillTick, 0.35f);
            }
        }

        private void DrawHitMark(Vector2 c)
        {
            float ka = 1f - (Time.time - killMarkAt) / 0.35f, ha = 1f - (Time.time - hitMarkAt) / 0.18f;
            bool kill = ka > 0f;
            float a = kill ? ka : ha;
            if (a <= 0f) return;
            float gap = kill ? 9f : 7f, len = kill ? 9f : hitMarkHeavy ? 7f : 5f;
            var col = kill ? new Color(1f, 0.25f, 0.2f, a) : new Color(1f, 1f, 1f, a * 0.95f);
            var m = GUI.matrix;
            UiScale.Rotate(45f, c);
            foreach (var d in new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) })
            {
                bool horizontal = d.y == 0f;
                float tx = c.x + d.x * gap, ty = c.y + d.y * gap;
                var rr = horizontal ? new Rect(tx + (d.x > 0 ? 0f : -len), ty - 1f, len, 2) : new Rect(tx - 1f, ty + (d.y > 0 ? 0f : -len), 2, len);
                Rect(rr.x - 0.5f, rr.y - 0.5f, rr.width + 1f, rr.height + 1f, new Color(0f, 0f, 0f, a * 0.5f));
                Rect(rr.x, rr.y, rr.width, rr.height, col);
            }
            GUI.matrix = m;
        }

        private UnityEngine.Rendering.Volume stateVolume;
        private float stateWeight;

        private void StateGrade()
        {
            if (stateVolume == null)
            {
                var go = new GameObject("StateGrade");
                stateVolume = go.AddComponent<UnityEngine.Rendering.Volume>();
                stateVolume.isGlobal = true;
                stateVolume.priority = 20f;
                var profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
                var grade = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
                grade.saturation.Override(-80f);
                grade.postExposure.Override(0.25f);
                grade.contrast.Override(28f);
                stateVolume.sharedProfile = profile;
                stateVolume.weight = 0f;
            }
            float want = 0f;
            if (life != null && life.Downed.Value) want = 1f;
            else if (health != null && health.Fraction > 0f) want = Mathf.InverseLerp(0.4f, 0.08f, health.Fraction) * 0.55f;
            stateWeight = Mathf.MoveTowards(stateWeight, want, Time.deltaTime * (want > stateWeight ? 2f : 0.8f));
            stateVolume.weight = stateWeight;
        }

        private float nextBeat;

        private void Heartbeat()
        {
            if (health == null || health.Fraction <= 0f || health.Fraction >= 0.33f || life.Downed.Value) return;
            if (Time.time < nextBeat) return;
            float interval = Mathf.Lerp(0.6f, 1.15f, health.Fraction * 3f);
            nextBeat = Time.time + interval;
            Art.Sfx.Play2D(Art.Sound.Heartbeat, Mathf.Lerp(0.55f, 0.25f, health.Fraction * 3f));
        }

        private void DrawCrosshair(float w, float h)
        {
            if (life.Downed.Value) return;
            var c = new Vector2(w / 2f, h / 2f);
            DrawHitMark(new Vector2(Mathf.Round(c.x), Mathf.Round(c.y)));
            DrawOutOfRange(c);

            float charge = player.ActiveKit.Charge;
            if (charge > 0f)
            {
                Rect(c.x - 31, c.y + 17, 62, 6, new Color(0f, 0f, 0f, 0.7f));
                Rect(c.x - 30, c.y + 18, 60 * charge, 4, charge >= 1f ? Gold : new Color(0.8f, 0.85f, 0.7f));
            }

            float cx = Mathf.Round(c.x), cy = Mathf.Round(c.y);
            var outline = new Color(0f, 0f, 0f, 0.55f);
            var crossColor = Settings.CrosshairColor;
            var tick = new Color(crossColor.r, crossColor.g, crossColor.b, 0.6f);

            if (player.ActiveKit is RogueKit rogueKit && rogueKit.LocalBehind) { crossColor = new Color(0.8f, 0.55f, 1f); tick = new Color(0.8f, 0.55f, 1f, 0.95f); }

            var crossKeep = GUI.matrix;
            float crossScale = Settings.CrosshairSize;
            if (!Mathf.Approximately(crossScale, 1f))
                GUI.matrix = crossKeep * Matrix4x4.Translate(new Vector3(cx, cy, 0f)) * Matrix4x4.Scale(new Vector3(crossScale, crossScale, 1f)) * Matrix4x4.Translate(new Vector3(-cx, -cy, 0f));
            Rect(cx - 2f, cy - 2f, 4, 4, outline);
            Rect(cx - 1f, cy - 1f, 2, 2, new Color(crossColor.r, crossColor.g, crossColor.b, 0.95f));
            foreach (var d in new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) })
            {
                float tx = cx + d.x * 8f, ty = cy + d.y * 8f;
                bool horizontal = d.y == 0f;
                var rr = horizontal ? new Rect(tx + (d.x > 0 ? 0f : -5f), ty - 0.5f, 5, 1) : new Rect(tx - 0.5f, ty + (d.y > 0 ? 0f : -5f), 1, 5);
                Rect(rr.x - 0.5f, rr.y - 0.5f, rr.width + 1f, rr.height + 1f, outline);
                Rect(rr.x, rr.y, rr.width, rr.height, tick);
            }
            GUI.matrix = crossKeep;
        }

        private string infoText, infoFit;

        private const float HudFoot = 30f, MedallionSize = 92f, BarsX = 130f, HpWidth = 340f, HpHeight = 26f, ResWidth = 300f, ResHeight = 10f;
        private const float HpNotch = 100f, MaxNotches = 12f, WalletShow = 4f;
        private static readonly Color NotchShade = new Color(0f, 0f, 0f, 0.4f), Bone = new Color(0.91f, 0.87f, 0.8f), Divider = new Color(0.45f, 0.37f, 0.26f, 0.6f);

        private void DrawVitals(float w, float h)
        {
            float baseY = h - HudFoot, hpY = baseY - 50f, statusY = hpY - 40f;
            var statuses = StatusEffects.Gather(player);
            DrawRelicRow(BarsX, statuses.Count > 0 ? statusY - 34f : hpY - 36f);
            UiTimer.Mark("Vitals.Relics");
            StatusEffects.Draw(statuses, BarsX, statusY, MenuOpen);
            UiTimer.Mark("Vitals.Status");

            DrawMedallion(new Rect(24f, baseY - MedallionSize, MedallionSize, MedallionSize));

            float hp = health.Current.Value, max = Mathf.Max(1f, health.Max.Value), frac = hp / max;
            var hpRect = new Rect(BarsX, hpY, HpWidth, HpHeight);
            if (frac < 0.3f && health.IsAlive)
            {
                float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(9f, 5f, frac / 0.3f));
                var pc = new Color(1f, 0.15f, 0.1f, 0.35f + 0.5f * beat);
                Rect(hpRect.x - 5, hpRect.y - 5, hpRect.width + 10, 2, pc); Rect(hpRect.x - 5, hpRect.yMax + 3, hpRect.width + 10, 2, pc);
                Rect(hpRect.x - 5, hpRect.y - 5, 2, hpRect.height + 10, pc); Rect(hpRect.xMax + 3, hpRect.y - 5, 2, hpRect.height + 10, pc);
            }
            UiSkin.Bar(hpRect, frac, HealthRed, 0, Trail(ref hpTrail, ref hpHold, frac));
            float notch = HpNotch * Mathf.Max(1f, Mathf.Ceil(max / (HpNotch * MaxNotches)));
            for (float n = notch; n < max; n += notch) Rect(hpRect.x + hpRect.width * n / max, hpRect.y, 1f, hpRect.height, NotchShade);
            if (health.Shield.Value > 0f) Rect(hpRect.x, hpRect.y, hpRect.width * Mathf.Clamp01(health.Shield.Value / max), 7f, new Color(1f, 0.85f, 0.4f, 0.95f));
            UiSkin.ShadowLabel(new Rect(hpRect.x, hpRect.y, hpRect.width - 8f, hpRect.height), Mathf.CeilToInt(hp).ToString(),
                UiSkin.Derive(label, Color.white, 15, FontStyle.Bold, TextAnchor.MiddleRight, false, slot: 200), new Color(0f, 0f, 0f, 0.85f), 1f);
            if (progress.SurvivalCut.Value > 0)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 6f);
                GUI.Label(new Rect(hpRect.x + 8f, hpRect.y, hpRect.width - 60f, hpRect.height), Classes.PathTriads.Name(progress.ClassId.Value).ToUpperInvariant() + "  -" + progress.SurvivalCut.Value + "%",
                    UiSkin.Derive(small, new Color(0.75f, 0.9f, 1f, pulse), 0, FontStyle.Bold, TextAnchor.MiddleLeft, slot: 201));
            }
            UiTimer.Mark("Vitals.Health");

            var kit = player.ActiveKit;
            UiSkin.Bar(new Rect(BarsX, baseY - ResHeight - 4f, ResWidth, ResHeight), kit.ResourceMax > 0f ? kit.Resource / kit.ResourceMax : 0f, kit.ResourceColor);
            string resHint = kit.ResourceHintTeaches && Deeds.BossesFelled > 0 ? null : kit.ResourceHint;
            if (!string.IsNullOrEmpty(resHint))
            {
                var hintSt = UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.75f), 10, FontStyle.Normal, TextAnchor.MiddleLeft, false, slot: 202);
                GUI.Label(new Rect(BarsX, baseY + 1f, ResWidth, 14f), UiSkin.Fit(resHint, hintSt, ResWidth), hintSt);
            }
        }

        private static string ClassGlyph(ClassId id) => id switch
        {
            ClassId.Mage => "✹",
            ClassId.Cleric => "✚",
            ClassId.Rogue => "☾",
            ClassId.Ranger => "➶",
            ClassId.Flagellant => "✝",
            ClassId.PlagueDoctor => "☠",
            ClassId.Gaoler => "✠",
            _ => "⛨",
        };

        private static Rect Grow(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + by * 2f, r.height + by * 2f);

        private void DrawMedallion(Rect r)
        {
            var cls = progress.ClassId.Value;
            bool has = player.TryGetComponent<Ultimates>(out var ult);
            var c = has ? Ultimates.UltColor(cls) : Gold;
            float k = has ? Mathf.Clamp01(ult.Charge.Value / Ultimates.ChargeMax) : 0f;
            bool ready = has && ult.Ready;
            bool hushed = player.TryGetComponent<Player.PlayerDebuffs>(out var deb) && deb.Silenced;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);

            UiSkin.Disc(Grow(r, 4f), new Color(0f, 0f, 0f, 0.55f));
            if (ready && !hushed) UiSkin.Sweep(Grow(r, 5f), 1f, new Color(c.r, c.g, c.b, 0.25f + 0.3f * pulse), UiSkin.SweepShape.Ring);
            UiSkin.Sweep(r, 1f, new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.3f, 0.95f), UiSkin.SweepShape.Ring);
            UiSkin.Sweep(r, k, hushed ? new Color(0.45f, 0.45f, 0.5f, 0.9f) : new Color(c.r, c.g, c.b, ready ? 0.8f + 0.2f * pulse : 0.95f), UiSkin.SweepShape.Ring);
            var inner = Grow(r, -9f);
            UiSkin.Disc(inner, new Color(UiSkin.Iron.r, UiSkin.Iron.g, UiSkin.Iron.b, 0.97f));
            UiSkin.Disc(Grow(inner, -2f), new Color(UiSkin.Leather.r, UiSkin.Leather.g, UiSkin.Leather.b, 0.97f));

            EnsureGlyphFont();
            EnsureBarStyles();
            var gc = hushed ? new Color(0.5f, 0.5f, 0.55f, 0.6f) : ready ? UiSkin.Readable(c, 0.75f) : new Color(Gold.r, Gold.g, Gold.b, 0.45f + 0.4f * k);
            GUI.Label(new Rect(inner.x, inner.y + 1f, inner.width, inner.height), ClassGlyph(cls), UiSkin.Derive(glyphSt, gc, 36, slot: 203));

            int level = progress.WeaponLevel.Value;
            if (level > 0)
            {
                var badge = new Rect(r.xMax - 24f, r.y + 2f, 26f, 17f);
                Rect(badge.x - 1f, badge.y - 1f, badge.width + 2f, badge.height + 2f, new Color(Gold.r, Gold.g, Gold.b, 0.7f));
                Rect(badge.x, badge.y, badge.width, badge.height, new Color(0.04f, 0.035f, 0.03f, 0.95f));
                GUI.Label(badge, "+" + level, UiSkin.Derive(small, Gold, 11, FontStyle.Bold, TextAnchor.MiddleCenter, false, slot: 204));
            }
            KeyChip(r.center.x, r.yMax - 9f, Binds.Live(Bind.Ultimate), ready ? Gold : Bone, true);
        }

        private void KeyChip(float x, float y, string key, Color tint, bool centred = false)
        {
            var st = UiSkin.Derive(small, tint, 10, FontStyle.Bold, TextAnchor.MiddleCenter, false, slot: 205);
            float cw = Mathf.Max(17f, Measure(st, key).x + 8f);
            if (centred) x -= cw / 2f;
            Rect(x - 1f, y - 1f, cw + 2f, 17f, new Color(0.35f, 0.27f, 0.15f, 0.9f));
            Rect(x, y, cw, 15f, new Color(0.03f, 0.025f, 0.02f, 0.96f));
            GUI.Label(new Rect(x, y, cw, 15f), key, st);
        }

        private void EnsureGlyphFont()
        {
            if (glyphFont != null) return;
            glyphFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI Symbol", "Arial Unicode MS", "Arial" }, 26);
        }

        private int walletGold = -1, walletEmbers = -1, walletSigils = -1;
        private float walletUntil;

        private void DrawWallet(float w, float h)
        {
            int gold = progress.Gold.Value, embers = progress.Embers.Value, sigils = progress.Sigils.Value;
            if (gold != walletGold || embers != walletEmbers || sigils != walletSigils)
            {
                if (walletGold >= 0) walletUntil = Time.time + WalletShow;
                walletGold = gold; walletEmbers = embers; walletSigils = sigils;
            }
            float a = DungeonDirector.InLobby ? 1f : Mathf.Clamp01((walletUntil - Time.time) / 0.6f);
            if (a <= 0f) return;
            var shade = new Color(0f, 0f, 0f, 0.85f * a);
            float y = h - 50f;
            UiSkin.ShadowLabel(new Rect(w - 224f, y, 200f, 20f), gold + " gold", UiSkin.Derive(small, new Color(Gold.r, Gold.g, Gold.b, a), 14, FontStyle.Bold, TextAnchor.MiddleRight, false, slot: 206), shade, 1f);
            UiSkin.ShadowLabel(new Rect(w - 224f, y - 20f, 200f, 20f), embers + " embers", UiSkin.Derive(small, new Color(LootInfo.EmberColor.r, LootInfo.EmberColor.g, LootInfo.EmberColor.b, a), 14, FontStyle.Bold, TextAnchor.MiddleRight, false, slot: 207), shade, 1f);
            if (sigils > 0)
                UiSkin.ShadowLabel(new Rect(w - 224f, y - 40f, 200f, 20f), sigils + (sigils == 1 ? " sigil" : " sigils"), UiSkin.Derive(small, new Color(LootInfo.SigilColor.r, LootInfo.SigilColor.g, LootInfo.SigilColor.b, a), 14, FontStyle.Bold, TextAnchor.MiddleRight, false, slot: 208), shade, 1f);
        }

        private const float SlotBig = 62f, SlotSmall = 50f, SlotGap = 16f, GroupGap = 30f, VialWidth = 50f, PipStep = 9f, BarClearance = 24f, WalletWidth = 224f;

        private static int GroupOf(string key) => key == "LMB" || key == "RMB" ? 0 : key == "Q" || key == "E" ? 1 : 2;

        private void DrawAbilities(float w, float h)
        {
            float baseY = h - HudFoot;
            abilities.Clear();
            player.ActiveKit.FillAbilities(abilities);
            if ((progress.HeirloomDrawn || progress.AltWeaponDrawn) && abilities.Count > 0 && abilities[0].Key == "LMB")
            {
                var primary = abilities[0];
                primary.Name = Weapons.Name(progress.EquippedId).Replace("The ", "");
                abilities[0] = primary;
            }
            abilities.Add(new AbilityView { Key = "CTRL", Name = "Dodge", Remaining = life.DodgeReadyAt - Time.time, Cooldown = life.DodgeCooldownNow });
            if (player.TryGetComponent<Kick>(out var kick)) abilities.Add(new AbilityView { Key = "V", Name = "Kick", Remaining = kick.ReadyAt - Time.time, Cooldown = Kick.Cooldown });

            bool silenced = player.TryGetComponent<Player.PlayerDebuffs>(out var hushed) && hushed.Silenced;
            bool hasBelt = player.TryGetComponent<Flasks>(out var belt);

            float total = 0f;
            for (int i = 0; i < abilities.Count; i++)
            {
                int g = GroupOf(abilities[i].Key);
                if (i > 0) total += g != GroupOf(abilities[i - 1].Key) ? GroupGap : SlotGap;
                total += g == 2 ? SlotSmall : SlotBig;
            }
            if (hasBelt) total += GroupGap + Flasks.All.Length * VialWidth + 2f * (SlotGap + SlotSmall);

            float left = BarsX + HpWidth + BarClearance, right = w - WalletWidth - BarClearance;
            float room = Mathf.Max(1f, right - left);
            var keepMatrix = GUI.matrix;
            float x;
            if (total <= room) x = Mathf.Round(Mathf.Clamp(w / 2f - total / 2f, left, right - total));
            else
            {
                x = left;
                GUIUtility.ScaleAroundPivot(Vector2.one * (room / total), new Vector2(left, baseY));
            }
            UnityEngine.Rect silence = default;
            for (int i = 0; i < abilities.Count; i++)
            {
                var a = abilities[i];
                int g = GroupOf(a.Key);
                if (i > 0) x += g != GroupOf(abilities[i - 1].Key) ? GroupGap : SlotGap;
                float size = g == 2 ? SlotSmall : SlotBig;
                var r = new Rect(x, baseY - size, size, size);
                if (silenced && (a.Key == "Q" || a.Key == "E"))
                {
                    a.Unaffordable = true;
                    silence = silence.width > 0f ? UnityEngine.Rect.MinMaxRect(Mathf.Min(silence.xMin, r.xMin), r.yMin, Mathf.Max(silence.xMax, r.xMax), r.yMax) : r;
                }
                Ability(r, a, Binds.Show(a.Key));
                x += size;
            }
            if (silence.width > 0f)
            {
                var band = new Rect(silence.x - 2f, silence.center.y - 11f, silence.width + 4f, 22f);
                Rect(band.x, band.y, band.width, band.height, new Color(0.05f, 0.05f, 0.09f, 0.85f));
                UiSkin.Shadowed(band, "SILENCED", UiSkin.Derive(UiSkin.Small, Enemies.CantorBrain.HushColor, 14, FontStyle.Bold, TextAnchor.MiddleCenter));
            }
            if (hasBelt) DrawBelt(belt, x + GroupGap, baseY);
            GUI.matrix = keepMatrix;
        }

        private void DrawBelt(Flasks belt, float x, float baseY)
        {
            Rect(x - GroupGap / 2f, baseY - SlotBig + 6f, 1f, SlotBig - 6f, Divider);
            var keySt = UiSkin.Derive(small, new Color(0.7f, 0.66f, 0.6f), 10, FontStyle.Bold, TextAnchor.MiddleCenter, false, slot: 209);
            for (int k = 0; k < Flasks.All.Length; k++)
            {
                var kind = Flasks.All[k];
                var c = Flasks.ColorOf(kind);
                int n = belt.Count(kind);
                float vx = x + k * VialWidth, cx = vx + VialWidth / 2f;
                float fade = n > 0 ? 1f : 0.4f;
                var glass = new Color(Bone.r, Bone.g, Bone.b, 0.75f * fade);
                Rect(cx - 3f, baseY - 50f, 6f, 5f, n > 0 ? new Color(0.6f, 0.45f, 0.3f) : new Color(0.3f, 0.25f, 0.2f));
                Rect(cx - 8f, baseY - 45f, 16f, 21f, glass);
                Rect(cx - 7f, baseY - 44f, 14f, 19f, new Color(0.05f, 0.04f, 0.04f, 0.95f));
                if (n > 0) Rect(cx - 7f, baseY - 38f, 14f, 13f, c);
                for (int p = 0; p < Flasks.Max; p++)
                {
                    var at = new Vector2(cx + (p - (Flasks.Max - 1) / 2f) * PipStep, baseY - 16f);
                    UiSkin.Diamond(at, 5f, p < n ? c : new Color(0.06f, 0.05f, 0.05f, 0.95f), new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, fade));
                }
                GUI.Label(new Rect(vx, baseY - 10f, VialWidth, 12f), (k + 1).ToString(), keySt);
                if (kind == Flasks.Kind.Health && belt.Healing) Rect(vx + 2f, baseY + 3f, (VialWidth - 4f) * Mathf.PingPong(Time.time * 2f, 1f), 2f, c);
            }

            var rare = belt.RareHeld;
            bool held = rare != RareItem.None;
            var rc = held ? RareItems.Color(rare) : new Color(0.4f, 0.38f, 0.35f);
            var slot = new Rect(x + Flasks.All.Length * VialWidth + SlotGap, baseY - SlotSmall, SlotSmall, SlotSmall);
            if (held)
            {
                var glow = new Color(Gold.r, Gold.g, Gold.b, 0.45f + 0.3f * Mathf.Sin(Time.time * 3f));
                Rect(slot.x - 3f, slot.y - 3f, slot.width + 6f, slot.height + 6f, glow);
            }
            UiSkin.Panel(slot, 0.9f);
            UiSkin.Diamond(slot.center, 14f, held ? rc : new Color(rc.r * 0.4f, rc.g * 0.4f, rc.b * 0.4f, 0.8f), held ? Bone : new Color(0.3f, 0.28f, 0.25f));
            KeyChip(slot.x - 2f, slot.y - 2f, Binds.Live(Bind.Rare), held ? Gold : Bone);
            if (held) UiSkin.ShadowLabel(new Rect(slot.x - 30f, baseY + 2f, slot.width + 60f, 14f), RareItems.Short(rare), UiSkin.Derive(small, UiSkin.Readable(rc), 10, FontStyle.Bold, TextAnchor.MiddleCenter, false, slot: 210), new Color(0f, 0f, 0f, 0.85f), 1f);
            DrawCurioSlot(belt, new Rect(slot.xMax + SlotGap, slot.y, SlotSmall, SlotSmall), baseY);
        }

        private static readonly KeyKind[] KeyKinds = { KeyKind.Bone, KeyKind.Iron, KeyKind.Gilded };

        private void DrawCurioSlot(Flasks belt, Rect slot, float baseY)
        {
            var curio = belt.CurioHeld;
            bool held = curio != Curio.None;
            var cc = held ? Curios.Color(curio) : new Color(0.4f, 0.38f, 0.35f);
            if (belt.LanternLit || belt.MirrorRaised)
            {
                var on = Curios.Color(belt.MirrorRaised ? Curio.MirrorShard : Curio.GraveLantern);
                var lit = new Color(on.r, on.g, on.b, 0.35f + 0.25f * Mathf.Sin(Time.time * 5f));
                Rect(slot.x - 3f, slot.y - 3f, slot.width + 6f, slot.height + 6f, lit);
            }
            UiSkin.Panel(slot, 0.9f);
            var c = slot.center;
            var dim = new Color(cc.r * 0.4f, cc.g * 0.4f, cc.b * 0.4f, 0.8f);
            Rect(c.x - 9f, c.y - 9f, 18f, 18f, held ? new Color(Bone.r, Bone.g, Bone.b, 0.9f) : new Color(0.3f, 0.28f, 0.25f));
            Rect(c.x - 7f, c.y - 7f, 14f, 14f, held ? cc : dim);
            KeyChip(slot.x - 2f, slot.y - 2f, Binds.Live(Bind.Curio), held ? Gold : Bone);
            if (held)
            {
                int charges = belt.CurioCharges.Value;
                for (int p = 0; p < charges; p++) UiSkin.Diamond(new Vector2(slot.xMax - 8f, slot.yMax - 8f - p * 9f), 4f, cc, Bone);
                UiSkin.ShadowLabel(new Rect(slot.x - 30f, baseY + 2f, slot.width + 60f, 14f), Curios.Short(curio), UiSkin.Derive(small, UiSkin.Readable(cc), 10, FontStyle.Bold, TextAnchor.MiddleCenter, false, slot: 321), new Color(0f, 0f, 0f, 0.85f), 1f);
            }
            float kx = slot.x;
            foreach (var k in KeyKinds)
            {
                if (!belt.HasKey(k)) continue;
                var kc = Curios.KeyColor(k);
                Rect(kx, slot.y - 20f, 14f, 14f, new Color(0.03f, 0.025f, 0.02f, 0.9f));
                UiSkin.Diamond(new Vector2(kx + 7f, slot.y - 16f), 4f, kc, Bone);
                Rect(kx + 6f, slot.y - 13f, 2f, 6f, kc);
                Rect(kx + 8f, slot.y - 9f, 3f, 2f, kc);
                kx += 17f;
            }
        }

        private static Font glyphFont;

        private GUIStyle glyphSt, cdSmallSt, cdBigSt;
        private void EnsureBarStyles()
        {
            if (glyphSt != null) return;
            glyphSt = new GUIStyle(GUI.skin.label) { font = glyphFont, fontSize = 28, alignment = TextAnchor.MiddleCenter };
            cdSmallSt = new GUIStyle(big) { fontSize = 18 };
            cdBigSt = new GUIStyle(big) { fontSize = 22 };
        }
        private readonly Dictionary<string, float> readyFlash = new Dictionary<string, float>();
        private readonly Dictionary<string, float> lastRemaining = new Dictionary<string, float>();

        private static string GlyphFor(string name)
        {
            var n = name.ToLowerInvariant();
            if (n.Contains("frost") || n.Contains("ice") || n.Contains("nova")) return "❄";
            if (n.Contains("meteor") || n.Contains("cataclysm")) return "☄";
            if (n.Contains("fire") || n.Contains("flame")) return "✹";
            if (n.Contains("blink")) return "✧";
            if (n.Contains("shadow") || n.Contains("step")) return "☾";
            if (n.Contains("smoke")) return "☁";
            if (n.Contains("smite")) return "☀";
            if (n.Contains("consecr")) return "✠";
            if (n.Contains("beam") || n.Contains("mend") || n.Contains("heal")) return "✚";
            if (n.Contains("aegis") || n.Contains("block") || n.Contains("bash") || n.Contains("shield") || n.Contains("guard")) return "⛨";
            if (n.Contains("cry") || n.Contains("taunt") || n.Contains("roar")) return "❗";
            if (n.Contains("mark")) return "◎";
            if (n.Contains("trap")) return "❂";
            if (n.Contains("knife") || n.Contains("knives") || n.Contains("fan")) return "✦";
            if (n.Contains("bow") || n.Contains("shot") || n.Contains("arrow") || n.Contains("volley") || n.Contains("draw")) return "➶";
            if (n.Contains("dodge") || n.Contains("roll")) return "↻";
            if (n.Contains("kick")) return "✷";
            if (n.Contains("swing") || n.Contains("dagger") || n.Contains("strike") || n.Contains("slash") || n.Contains("stab")) return "⚔";
            return "✦";
        }

        private void Ability(Rect r, AbilityView a, string key)
        {
            float size = r.width;
            UiSkin.Panel(r, 0.9f);
            EnsureGlyphFont();
            EnsureBarStyles();
            bool cooling = a.Remaining > 0f && a.Cooldown > 0f;
            var glyphCol = a.Unaffordable ? new Color(0.5f, 0.6f, 0.9f, 0.55f) : cooling ? new Color(0.7f, 0.65f, 0.55f, 0.4f) : a.Active ? new Color(1f, 0.92f, 0.7f, 1f) : new Color(0.95f, 0.82f, 0.55f, 0.9f);
            GUI.Label(new Rect(r.x, r.y + 2f, size, size), GlyphFor(a.Name), UiSkin.Derive(glyphSt, glyphCol, Mathf.RoundToInt(size * 0.48f), slot: 211));

            if (lastRemaining.TryGetValue(a.Name, out var was) && was > 0f && a.Remaining <= 0f && a.Cooldown > 0f) readyFlash[a.Name] = Time.time;
            lastRemaining[a.Name] = a.Remaining;
            if (readyFlash.TryGetValue(a.Name, out var at) && Time.time - at < 0.45f)
            {
                float f = 1f - (Time.time - at) / 0.45f;
                var fc = new Color(1f, 0.9f, 0.6f, 0.8f * f);
                float g = 2f + 5f * (1f - f);
                Rect(r.x - g, r.y - g, size + 2 * g, 2, fc); Rect(r.x - g, r.yMax + g - 2, size + 2 * g, 2, fc);
                Rect(r.x - g, r.y - g, 2, size + 2 * g, fc); Rect(r.xMax + g - 2, r.y - g, 2, size + 2 * g, fc);
                Rect(r.x, r.y, size, size, new Color(1f, 0.85f, 0.5f, 0.18f * f));
            }
            if (a.Active)
            {
                Rect(r.x - 3, r.y - 3, size + 6, 2, Gold); Rect(r.x - 3, r.yMax + 1, size + 6, 2, Gold);
                Rect(r.x - 3, r.y - 3, 2, size + 6, Gold); Rect(r.xMax + 1, r.y - 3, 2, size + 6, Gold);
            }
            if (a.Unaffordable) Rect(r.x, r.y, size, size, new Color(0.1f, 0.15f, 0.4f, 0.45f));

            if (cooling)
            {
                UiSkin.Sweep(r, Mathf.Clamp01(a.Remaining / a.Cooldown), new Color(0f, 0f, 0f, 0.72f), UiSkin.SweepShape.SquareWipe);
                GUI.Label(r, a.Remaining < 3f ? a.Remaining.ToString("0.0") : Mathf.CeilToInt(a.Remaining).ToString(), a.Remaining < 3f ? cdSmallSt : cdBigSt);
            }
            else if (!a.Unaffordable && a.Cooldown > 0f)
            {
                var rc = new Color(1f, 0.8f, 0.45f, 0.35f);
                Rect(r.x, r.y, size, 1, rc); Rect(r.x, r.yMax - 1, size, 1, rc);
            }
            if (a.HasCharge)
            {
                float k = Mathf.Clamp01(a.Charge);
                Rect(r.x + 3f, r.yMax - 6f, size - 6f, 3f, new Color(0f, 0f, 0f, 0.65f));
                Rect(r.x + 3f, r.yMax - 6f, (size - 6f) * k, 3f, k >= 1f ? new Color(1f, 0.92f, 0.6f, 0.75f + 0.25f * Mathf.Sin(Time.time * 8f)) : Gold);
            }
            KeyChip(r.x - 2f, r.y - 2f, key, cooling ? new Color(0.7f, 0.66f, 0.6f) : Bone);
            if (Cursor.lockState != CursorLockMode.Locked)
                UiSkin.ShadowLabel(new Rect(r.x - 30f, r.y - 20f, size + 60f, 16f), a.Name, UiSkin.Derive(small, Bone, 11, FontStyle.Bold, TextAnchor.MiddleCenter, false, slot: 212), new Color(0f, 0f, 0f, 0.85f), 1f);
        }

        private EnemyBrain rageFocus;
        private float rageFocusUntil;

        private EnemyBrain RageFocus()
        {
            var cam = player.Camera;
            EnemyBrain best = null;
            float bestAngle = 9f;
            foreach (var h in Health.All)
            {
                if (h == null || h.Team != Team.Enemies || !h.IsAlive || !h.TryGetComponent<EnemyBrain>(out var e)) continue;
                if (e is BossBrain || !(e.Elite.Value || e.IsChampion) || e.Rage.Value.Count == 0) continue;
                var to = h.Center - cam.transform.position;
                if (to.sqrMagnitude > 28f * 28f) continue;
                float ang = Vector3.Angle(cam.transform.forward, to);
                if (e.Rage.Value.Target == player.NetworkObjectId && to.sqrMagnitude < 15f * 15f) ang = Mathf.Min(ang, 8.5f);
                if (ang < bestAngle) { bestAngle = ang; best = e; }
            }
            if (best != null) { rageFocus = best; rageFocusUntil = Time.time + 3f; return best; }
            if (rageFocus != null && !rageFocus.IsDead && Time.time < rageFocusUntil) return rageFocus;
            return null;
        }

        private void DrawRage(float w)
        {
            var e = RageFocus();
            if (e == null) return;
            var v = e.Rage.Value;
            if (v.Count == 0) return;
            bool boss = e is BossBrain;
            float pw = 300f, x = w / 2f - pw / 2f, y = boss ? 146f : 62f;
            var rows = new List<(ulong id, float t)>();
            float top = 1f;
            for (int i = 0; i < 4; i++) { v.Get(i, out var id, out var t); if (id != 0) { rows.Add((id, t)); top = Mathf.Max(top, t); } }
            rows.Sort((a, b) => b.t.CompareTo(a.t));
            float ph = 26f + rows.Count * 18f;
            Rect(x, y, pw, ph, new Color(0.04f, 0.035f, 0.03f, 0.82f));
            string who = boss ? ((BossBrain)e).DisplayName : e.IsChampion ? e.Title.Value.ToString() : "Elite " + Health.NameOf(e.NetworkObjectId).Replace("Elite ", "");
            GUI.Label(new Rect(x + 8, y + 3, pw - 16, 18), "RAGE  -  " + who, UiSkin.Derive(small, new Color(1f, 0.45f, 0.35f), fontStyle: FontStyle.Bold));
            var nm = Unity.Netcode.NetworkManager.Singleton;
            float targetThreat = v.Of(v.Target);
            for (int i = 0; i < rows.Count; i++)
            {
                var (id, t) = rows[i];
                float ry = y + 23f + i * 18f;
                string name = "?";
                Color col = Color.gray;
                if (nm != null && nm.SpawnManager.SpawnedObjects.TryGetValue(id, out var obj) && obj != null)
                {
                    name = obj.name.Replace("(Clone)", "").Trim();
                    if (obj.TryGetComponent<NetworkPlayer>(out var np)) col = np.SlotColor;
                    if (obj.TryGetComponent<PlayerProgress>(out var pp)) name += " (" + pp.Class.Name + ")";
                }
                bool me = id == player.NetworkObjectId, hunted = id == v.Target;
                GUI.Label(new Rect(x + 8, ry, 130, 18), name, UiSkin.Derive(small, me ? Color.white : new Color(0.82f, 0.8f, 0.75f), fontStyle: me ? FontStyle.Bold : FontStyle.Normal));
                var bar = new Rect(x + 140, ry + 4, pw - 220, 9);
                Rect(bar.x - 1, bar.y - 1, bar.width + 2, bar.height + 2, new Color(0f, 0f, 0f, 0.8f));
                Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(t / top), bar.height, new Color(col.r, col.g, col.b, 0.95f));

                if (!hunted && targetThreat > 0f)
                {
                    float line = Mathf.Clamp01(targetThreat * EnemyBrain.SwitchThreshold / top);
                    Rect(bar.x + bar.width * line - 1f, bar.y - 2f, 2f, bar.height + 4f, new Color(1f, 0.4f, 0.3f, 0.7f));
                }
                if (hunted) GUI.Label(new Rect(x + pw - 76, ry, 72, 18), "HUNTED", UiSkin.Derive(small, new Color(1f, 0.35f, 0.3f), fontStyle: FontStyle.Bold, align: TextAnchor.UpperRight));
            }

            float mine = v.Of(player.NetworkObjectId);
            string warn = null;
            if (v.Target == player.NetworkObjectId && progress.ClassId.Value != Classes.ClassId.Knight && rows.Count > 1) warn = "It is coming for YOU";
            else if (v.Target != player.NetworkObjectId && targetThreat > 0f && mine > targetThreat * EnemyBrain.SwitchThreshold * 0.85f) warn = "Careful: you are about to pull its rage";
            if (warn != null)
                GUI.Label(new Rect(x, y + ph + 2f, pw, 18), warn, UiSkin.Derive(small, new Color(1f, 0.6f, 0.3f), fontStyle: FontStyle.Bold, align: TextAnchor.UpperCenter));
        }

        private void DrawTally(float w, float h)
        {
            var dd = DungeonDirector.Instance;
            if (dd == null || DungeonDirector.InLobby || BossIntroShowing || Unity.Netcode.NetworkManager.Singleton == null) return;
            var green = new Color(0.62f, 1f, 0.7f);
            var tm = Tallyman.Active;
            if (dd.TallyStage.Value == 1 && dd.Phase.Value == RunPhase.Exploring && !dd.BossSealed)
            {
                double left = dd.FloorBegan.Value + dd.TallyArriveSeconds - Unity.Netcode.NetworkManager.Singleton.ServerTime.Time;
                if (left <= 0) return;
                int sec = Mathf.CeilToInt((float)left);
                var st = UiSkin.Derive(center, new Color(green.r, green.g, green.b, 0.6f + 0.3f * Mathf.Sin(Time.time * 2f)), fontSize: 15, fontStyle: FontStyle.Bold, slot: 118);
                GUI.Label(new Rect(0, 8, w, 22), "THE COUNT   " + sec / 60 + ":" + (sec % 60).ToString("00"), st);
                return;
            }
            if (tm == null || tm.Leaving.Value) return;
            float d = Vector3.Distance(player.transform.position, tm.transform.position);
            bool close = d < 12f;
            if (d < 20f) { Bestiary.See("Tallyman"); BestiarySketch.Want(tm, "Tallyman"); }
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (close ? 9f : 3f));
            var col = close ? Color.Lerp(new Color(1f, 0.3f, 0.25f), Color.white, pulse * 0.3f) : green;
            var big = UiSkin.Derive(center, col, fontSize: 17, fontStyle: FontStyle.Bold, slot: 119);
            Rect(w / 2f - 130, 6, 260, 26, new Color(0f, 0f, 0f, 0.55f));
            GUI.Label(new Rect(0, 8, w, 22), "THE TALLYMAN   " + Mathf.RoundToInt(d) + " m", big);
            if (close) Rect(0, 0, w, h, new Color(0.1f, 0.4f, 0.2f, 0.06f + 0.06f * pulse));
            var cam = player.Camera;
            if (cam == null || d > 45f) return;
            var sp = UiScale.World(cam, tm.transform.position + Vector3.up * 3.1f);
            if (sp.z <= 0f) return;
            float y = h - sp.y;
            Rect(sp.x - 5, y - 5, 10, 10, new Color(col.r, col.g, col.b, 0.85f));
            Rect(sp.x - 3, y - 3, 6, 6, new Color(0f, 0f, 0f, 0.8f));
        }

        private void DrawBoss(float w)
        {
            var boss = BossBrain.Active;
            if (boss == null || boss.IsDead) return;

            var room = DungeonDirector.Layout?.BossRoom;
            bool inRoom = room != null && room.Contains(player.transform.position, 1f);
            bool hurt = boss.Health.Fraction < 0.999f;
            if (!inRoom && !hurt) return;

            float bw = Mathf.Min(820f, w * 0.62f), x = Mathf.Round(w / 2f - bw / 2f), y = 26f;
            var gold = new Color(0.8f, 0.62f, 0.3f, 0.85f);
            var nameSt = UiSkin.Derive(center, Gold, 22, FontStyle.Bold, TextAnchor.MiddleCenter, false, slot: 213);
            string name = boss.DisplayName.ToUpperInvariant();
            float half = Measure(nameSt, name).x / 2f + 16f;
            UiSkin.ShadowLabel(new Rect(x, y, bw, 28f), name, nameSt, new Color(0f, 0f, 0f, 0.85f), 2f);
            float mid = w / 2f, lineY = y + 14f;
            Rect(mid - half - 70f, lineY, 70f, 1f, gold);
            Rect(mid - half - 110f, lineY, 40f, 1f, new Color(gold.r, gold.g, gold.b, 0.3f));
            Rect(mid + half, lineY, 70f, 1f, gold);
            Rect(mid + half + 70f, lineY, 40f, 1f, new Color(gold.r, gold.g, gold.b, 0.3f));
            UiSkin.Diamond(new Vector2(mid - half, lineY + 0.5f), 5f, Gold, new Color(0.1f, 0.07f, 0.03f));
            UiSkin.Diamond(new Vector2(mid + half, lineY + 0.5f), 5f, Gold, new Color(0.1f, 0.07f, 0.03f));

            var bar = new Rect(x, y + 34f, bw, 16f);
            var stance = boss.CurrentStance;
            var barColor = boss.Immune ? new Color(0.35f, 0.45f, 0.62f) : stance == BossBrain.Stance.Armored ? new Color(0.45f, 0.45f, 0.5f) : new Color(0.55f, 0.08f, 0.1f);
            UiSkin.Bar(bar, boss.Health.Fraction, barColor, 0, Trail(ref bossTrail, ref bossHold, boss.Health.Fraction));
            var cap = new Color(UiSkin.Leather.r, UiSkin.Leather.g, UiSkin.Leather.b, 1f);
            UiSkin.Diamond(new Vector2(bar.x - 9f, bar.center.y), 12f, cap, gold);
            UiSkin.Diamond(new Vector2(bar.xMax + 9f, bar.center.y), 12f, cap, gold);
            foreach (float g in boss.Gates)
            {
                bool passed = boss.Health.Fraction < g;
                UiSkin.Diamond(new Vector2(bar.x + bw * g, bar.center.y), 7f, passed ? new Color(1f, 0.82f, 0.4f) : cap, passed ? new Color(0.25f, 0.15f, 0.05f) : new Color(0.9f, 0.86f, 0.78f, 0.85f));
            }
            GUI.Label(new Rect(bar.x, bar.y, bw - 8f, bar.height), Mathf.CeilToInt(boss.Health.Fraction * 100f) + "%", UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.92f), 11, FontStyle.Bold, TextAnchor.MiddleRight, slot: 214));
            int party = 0;
            foreach (var pl in PlayerLife.All) if (pl != null) party++;
            GUI.Label(new Rect(bar.x + 8f, bar.y, bw, bar.height), party <= 1 ? "SOLO" : "PARTY OF " + party, UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.6f), 10, align: TextAnchor.MiddleLeft, slot: 215));

            float st = boss.Stagger.Value;
            if (st > 0.005f || boss.Broken.Value)
            {
                bool broke = boss.Broken.Value;
                float pulse = broke ? 0.75f + 0.25f * Mathf.Sin(Time.time * 14f) : 1f;
                Rect(bar.x, bar.yMax + 4f, bw, 4f, new Color(0f, 0f, 0f, 0.6f));
                Rect(bar.x, bar.yMax + 4f, bw * Mathf.Clamp01(st), 4f, broke ? new Color(1f, 0.95f, 0.75f, pulse) : new Color(0.95f, 0.72f, 0.3f, 0.95f));
            }

            string phase = boss.PhaseName.Value.ToString();
            if (phase.Length > 0)
                UiSkin.ShadowLabel(new Rect(x, bar.yMax + 9f, bw, 18f), phase, UiSkin.Derive(small, new Color(0.85f, 0.8f, 0.7f), 13, FontStyle.Italic, TextAnchor.MiddleCenter, false, slot: 216), new Color(0f, 0f, 0f, 0.85f), 1f);

            string tags = Words(StatusTags(boss.Health, boss));
            string stanceTag = null;
            double left = boss.StanceEndsAt.Value > 0.0 && Unity.Netcode.NetworkManager.Singleton != null ? boss.StanceEndsAt.Value - Unity.Netcode.NetworkManager.Singleton.ServerTime.Time : 0.0;
            switch (stance)
            {
                case BossBrain.Stance.Transition: stanceTag = "<color=#9DB8FF>INVULNERABLE</color>"; break;
                case BossBrain.Stance.Invulnerable: stanceTag = "<color=#9DB8FF>WARDED</color>" + (boss.WardsLeft.Value > 0 ? "  (" + boss.WardsLeft.Value + " left)" : ""); break;
                case BossBrain.Stance.Survival: stanceTag = "<color=#FFB070>SURVIVE " + Mathf.CeilToInt((float)System.Math.Max(0.0, left)) + "</color>"; break;
                case BossBrain.Stance.Armored: stanceTag = "<color=#C8C8D0>ARMORED</color>"; break;
            }
            if (boss.Broken.Value) stanceTag = "<color=#FFE6A0>BROKEN</color>";
            if (stanceTag != null) tags = stanceTag + (tags.Length > 0 ? "   " + tags : "");
            else if (boss.Health.Fraction < 0.25f) tags = "<color=#E0403A>ENRAGED</color>" + (tags.Length > 0 ? "   " + tags : "");
            float below = bar.yMax + (phase.Length > 0 ? 28f : 10f);
            if (tags.Length > 0)
            {
                GUI.Label(new Rect(x, below, bw, 20), tags, UiSkin.Derive(richSmall, richSmall.normal.textColor, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter, slot: 142));
                below += 18f;
            }
            string hint = boss.PhaseHint.Value.ToString();
            if (hint.Length > 0 && (boss.Immune || stance == BossBrain.Stance.Armored || Time.time - tauntAt < 12f))
                GUI.Label(new Rect(x - 60, below, bw + 120, 20), hint, UiSkin.Derive(small, new Color(0.8f, 0.85f, 1f), align: TextAnchor.MiddleCenter));
        }

        private const float GearCardWidth = 360f, GearStatRow = 18f;
        private readonly List<StatType> cardStats = new List<StatType>();

        private void GatherCardStats(GearItem item, bool compare)
        {
            cardStats.Clear();
            cardStats.AddRange(Gear.StatsOf(item));
            if (compare) foreach (var s in Gear.StatsOf(progress.Equipped(Gear.SlotOf(item.Kind)))) if (!cardStats.Contains(s)) cardStats.Add(s);
        }

        private float GearCardHeight(GearItem item, bool compare, out float effectH, out float setH)
        {
            GatherCardStats(item, compare);
            var wrapStyle = UiSkin.Derive(small, Gold, wrap: true);
            effectH = MeasureHeight(wrapStyle, Gear.Effect(item.Kind), GearCardWidth - 20f) + 4f;
            string setLine = Progression.PlayerProgress.SetLine(item.Kind);
            setH = setLine != null ? MeasureHeight(wrapStyle, setLine, GearCardWidth - 20f) + 4f : 0f;
            return 36f + cardStats.Count * GearStatRow + effectH + setH + (compare ? 40f : 0f);
        }

        private float GearCardHeight(GearItem item, bool compare) => GearCardHeight(item, compare, out _, out _);

        private string RelicOfferStatus(Relic r, out bool can)
        {
            can = progress.CanTakeRelic(r);
            if (progress.HasRelic(r))
                return can ? "Empowers your " + Relics.Name(r) + " to " + (progress.RelicTier(r) == 0 ? "II" : "III") : "Already at full power";
            if (!can) return "Your tray cannot take it";
            if (progress.RelicCount < Relics.MaxCarried) return "New relic: " + (progress.RelicCount + 1) + " of " + Relics.MaxCarried + " carried";
            int fed = progress.FeedIndex();
            return "Tray full: empowers your " + progress.RelicLabel(fed) + " instead";
        }

        private void DrawRelicOffer(Relic r, float x, float y)
        {
            const float cw = GearCardWidth;
            var c = Relics.GemColor(r);
            string status = RelicOfferStatus(r, out bool can);
            int synergy = Relics.CompletesSynergy(progress, r);
            string pairing = synergy >= 0 ? "Completes " + Relics.Synergies[synergy].name + ": " + Relics.Synergies[synergy].text : null;
            var bodyStyle = UiSkin.Derive(small, new Color(0.92f, 0.9f, 0.85f), wrap: true, slot: 323);
            var pairStyle = UiSkin.Derive(small, new Color(0.6f, 0.85f, 1f), wrap: true, slot: 324);
            string describe = Relics.Describe(r);
            float describeH = MeasureHeight(bodyStyle, describe, cw - 20f);
            float pairH = pairing != null ? MeasureHeight(pairStyle, pairing, cw - 20f) + 2f : 0f;
            float ch = 34f + describeH + 22f + pairH + 6f;
            Rect(x - 2, y - 2, cw + 4, ch + 4, new Color(c.r, c.g, c.b, 0.55f));
            Rect(x, y, cw, ch, new Color(0.04f, 0.035f, 0.03f, 0.93f));
            GUI.Label(new Rect(x + 10, y + 6, cw - 20, 22), Relics.Name(r), UiSkin.Derive(label, Color.Lerp(c, Color.white, 0.35f), fontStyle: FontStyle.Bold, slot: 325));
            GUI.Label(new Rect(x + 10, y + 6, cw - 20, 22), "RELIC", UiSkin.Derive(small, small.normal.textColor, align: TextAnchor.UpperRight, slot: 326));
            float ry = y + 32f;
            GUI.Label(new Rect(x + 10, ry, cw - 20, describeH), describe, bodyStyle);
            ry += describeH + 2f;
            GUI.Label(new Rect(x + 10, ry, cw - 20, 20), status, UiSkin.Derive(small, can ? Gold : new Color(0.62f, 0.6f, 0.58f), slot: 327));
            ry += 22f;
            if (pairing != null) GUI.Label(new Rect(x + 10, ry, cw - 20, pairH), pairing, pairStyle);
        }

        private void DrawGearCard(GearItem item, float x, float y, bool compare)
        {
            const float cw = GearCardWidth;
            var slot = Gear.SlotOf(item.Kind);
            var current = progress.Equipped(slot);
            float ch = GearCardHeight(item, compare, out float effectH, out float setH);
            string setLine = Progression.PlayerProgress.SetLine(item.Kind);
            var qc = Gear.QualityColor(item.Quality);
            Rect(x - 2, y - 2, cw + 4, ch + 4, new Color(qc.r, qc.g, qc.b, 0.55f));
            Rect(x, y, cw, ch, new Color(0.04f, 0.035f, 0.03f, 0.93f));
            GUI.Label(new Rect(x + 10, y + 6, cw - 20, 22), Gear.Name(item), UiSkin.Derive(label, qc));
            GUI.Label(new Rect(x + 10, y + 6, cw - 20, 22), slot.ToString().ToUpperInvariant(), UiSkin.Derive(small, small.normal.textColor, align: TextAnchor.UpperRight));

            float ry = y + 30;
            foreach (var s in cardStats)
            {
                float v = Gear.StatValue(item, s), diff = v - Gear.StatValue(current, s);
                GUI.Label(new Rect(x + 10, ry, 120, GearStatRow), (v >= 0 ? "+" : "") + v + " " + Stats.ShortName(s), small);
                if (compare && !current.IsEmpty && Mathf.Abs(diff) > 0.01f)
                    GUI.Label(new Rect(x + 130, ry, 80, GearStatRow), (diff > 0 ? "(+" : "(-") + Mathf.Abs(diff) + ")", UiSkin.Derive(small, diff > 0 ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.45f, 0.4f)));
                ry += GearStatRow;
            }
            GUI.Label(new Rect(x + 10, ry + 2, cw - 20, effectH), Gear.Effect(item.Kind), UiSkin.Derive(small, Gold, wrap: true));
            ry += effectH;
            if (setLine != null)
            {
                GUI.Label(new Rect(x + 10, ry + 2, cw - 20, setH), setLine, UiSkin.Derive(small, new Color(0.6f, 0.85f, 1f), wrap: true, slot: 1));
                ry += setH;
            }
            if (compare)
            {
                GUI.Label(new Rect(x + 10, ry + 2, cw - 20, 18), "Wearing: " + (current.IsEmpty ? "nothing" : Gear.Name(current)), small);
                GUI.Label(new Rect(x + 10, ry + 20, cw - 20, 18), "X  scrap for " + Gear.ScrapValue(item) + " embers" + (progress.BagFull ? "" : "   ·   Shift+F  stow in pack"), UiSkin.Derive(small, LootInfo.EmberColor));
            }
        }

        private void DrawRevive(float w, float h)
        {
            if (!life.Downed.Value) recapKiller = null;

            var runDir = DungeonDirector.Instance;
            bool over = runDir != null && (runDir.Phase.Value == RunPhase.Wiped || runDir.Phase.Value == RunPhase.RunComplete);
            if (life.Downed.Value && over) return;
            if (life.Downed.Value)
            {
                bool watching = Teamwork.Watching != null;
                float top = watching ? h * 0.14f + 70f - h / 2f : 0f;
                if (life.Soul.Value)
                {
                    Rect(0, 0, w, h, new Color(0.12f, 0.04f, 0.22f, watching ? 0.12f : 0.45f));
                    if (watching) Rect(0, h / 2f + top - 78f, w, 140f, new Color(0f, 0f, 0f, 0.35f));
                    GUI.Label(new Rect(0, h / 2f + top - 70, w, 40), "YOU HAVE BLED OUT", big);
                    var skull = SoulSkull.For(player.NetworkObjectId);
                    string where = skull != null && skull.Carried ? "An ally is carrying your soul skull to the waystone..." : "Your soul skull lies where you fell. An ally must carry it to the waystone in the start room.";
                    GUI.Label(new Rect(0, h / 2f + top - 30, w, 24), where, center);
                    if (skull != null && skull.Ritual.Value > 0f)
                        ProgressBar(w, h / 2f + top + 4, skull.Ritual.Value / SoulSkull.RitualSeconds, new Color(0.7f, 0.5f, 1f));
                    DrawWatchHint(w, h, top);
                    DrawRecap(w, h);
                    return;
                }
                Rect(0, 0, w, h, new Color(0.35f, 0f, 0f, watching ? 0.08f : 0.25f));
                if (watching) Rect(0, h / 2f + top - 78f, w, 156f, new Color(0f, 0f, 0f, 0.35f));
                GUI.Label(new Rect(0, h / 2f + top - 70, w, 40), "YOU ARE DOWN", big);
                var dragger = life.BeingDragged && Unity.Netcode.NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(life.DraggedBy.Value, out var dob) ? dob.name : null;
                GUI.Label(new Rect(0, h / 2f + top - 30, w, 24), dragger != null ? dragger + " is dragging you to safety (you bleed slower)" : "A teammate must hold F next to you to revive you, or drag you clear (tap F)", center);
                ProgressBar(w, h / 2f + top + 4, life.ReviveProgress.Value / PlayerLife.ReviveSeconds, new Color(0.6f, 0.9f, 1f));
                if (life.Bleed.Value > 0f)
                {
                    float left = life.BleedLeft;
                    var bc = left < 10f ? new Color(1f, 0.3f, 0.25f, 0.6f + 0.4f * Mathf.Sin(Time.time * 8f)) : new Color(1f, 0.6f, 0.5f);
                    GUI.Label(new Rect(0, h / 2f + top + 22, w, 24), "Bleeding out in " + Mathf.CeilToInt(left) + "s", UiSkin.Derive(center, bc));
                }
                DrawWatchHint(w, h, top);
                DrawRecap(w, h);
                return;
            }

            foreach (var sk in Carryable.All)
            {
                if (sk == null || sk.Carrier.Value != player.NetworkObjectId) continue;
                string msg = sk.Ritual.Value > 0f ? "The waystone stirs... (don't get hit)" : sk.CarryingLine;
                if (sk is Reliquary rq) msg += "   Intact " + Mathf.RoundToInt(rq.Integrity.Value) + "%";
                GUI.Label(new Rect(0, h / 2f + 96, w, 24), msg, UiSkin.Derive(center, sk.MarkerColor));
                if (sk.Ritual.Value > 0f) ProgressBar(w, h / 2f + 124, sk.Ritual.Value / sk.DeliverSeconds, sk.MarkerColor);
            }

            var hauled = PlayerLife.DraggedByPlayer(player.NetworkObjectId);
            if (hauled != null)
                GUI.Label(new Rect(0, h / 2f + 96, w, 24), "Dragging " + hauled.name + " (" + (Binds.Merged ? "tap " : "") + Binds.Live(Bind.Interact) + " lets go; stop and hold " + Binds.Live(Bind.Use) + " to revive)",
                    UiSkin.Derive(center, new Color(0.6f, 0.9f, 1f)));

            var target = PlayerLife.DownedNear(player.transform.position, life);
            if (target == null)
            {
                if (Dialogue.Open || PokerDiceTable.LocalSeated || BellFrame.LocalOpen || ArmWrestle.LocalOpen) return;
                if (Dialogue.Aimed != null && !statsHeld) { PromptLine(w, h, "F   Talk to " + Dialogue.Aimed.DisplayName); return; }
                if (CampStations.LocalAimed != null && !statsHeld && !MenuOpen) { PromptLine(w, h, StationPrompt(CampStations.LocalAimed)); return; }
                var use = Interactable.Nearest(player.AimOrigin, player.AimForward, progress);
                if (use != null && !statsHeld) PromptLine(w, h, "F   " + use.Prompt(progress));
                else if (use == null && !statsHeld && progress.CanUseRope) PromptLine(w, h, "F   Climb the rope back to camp  (the run goes on; this floor starts over)");
                else if (use == null && !statsHeld && World.SpikeTrap.PromptFor(progress) is string jam) PromptLine(w, h, jam);
                else if (use == null && !statsHeld && !DungeonDirector.InLobby && DungeonDirector.ChokePrompt(progress) is string choke) PromptLine(w, h, choke);
                if (use is GearDrop gear && !statsHeld) DrawGearCard(gear.Item.Value, w / 2f - 180, h / 2f + 70, true);
                if (use is Triptych triptych && !statsHeld)
                {
                    triptych.MarkFocused();
                    if (triptych.Aimed >= 0) DrawRelicOffer(triptych.OfferAt(triptych.Aimed), w / 2f - 180, h / 2f + 70);
                }
                return;
            }

            PromptLine(w, h, "Hold F to revive " + target.name);
            if (hauled == null && !target.BeingDragged) PromptLine(w, h, "Tap F to drag " + target.name + " clear", 100f);
            ProgressBar(w, h / 2f + 68, target.ReviveProgress.Value / PlayerLife.ReviveSeconds, new Color(0.6f, 0.9f, 1f));
        }

        private float clearedSeenAt = -1f;

        private void DrawPhase(float w, float h)
        {
            var director = DungeonDirector.Instance;

            if (director == null || director.Phase.Value != RunPhase.FloorCleared) { clearedSeenAt = -1f; return; }

            if (cardTitle != null && Time.time < cardUntil) return;

            int seconds = Mathf.Max(0, Mathf.CeilToInt((float)(director.PhaseEndsAt.Value - Unity.Netcode.NetworkManager.Singleton.ServerTime.Time)));
            string title = director.ExitFinal.Value ? "THE DEPTHS ARE CLEARED" : "THE FLOOR IS CLEARED";
            string sub = director.PhaseEndsAt.Value > 0 ? (director.ExitFinal.Value ? "Ending the run in " : "The lift rises in ") + seconds + "..."
                : "The GRAVE LIFT waits where the guardian stood. Everyone into the cage to ride up  (" + DungeonDirector.PlayersAtExit() + " / " + PlayerLife.All.Count + ")";

            bool fresh = director.PhaseEndsAt.Value > 0 || Time.time - clearedSeenAt < 6f;
            if (clearedSeenAt < 0f) clearedSeenAt = Time.time;
            if (fresh)
            {
                phaseBigAt = Time.time;
                UiSkin.Shade(new Rect(0, h * 0.28f - 10, w, 96), new Color(0f, 0f, 0f, 0.55f), featherBottom: 14f);
                GUI.Label(new Rect(0, h * 0.28f, w, 44), title, UiSkin.Derive(big, Gold));
                GUI.Label(new Rect(0, h * 0.28f + 46, w, 24), sub, center);
            }
            else
            {
                var subStyle = UiSkin.Derive(small, Gold, align: TextAnchor.MiddleCenter, wrap: false, slot: 150);
                float sw = Mathf.Min(w - 400f, Measure(subStyle, sub).x + 32f);
                Rect(w / 2f - sw / 2f, 88, sw, 24, new Color(0f, 0f, 0f, 0.5f));
                GUI.Label(new Rect(w / 2f - sw / 2f, 88, sw, 24), UiSkin.Fit(sub, subStyle, sw - 12f), subStyle);
            }

            if (director.Phase.Value == RunPhase.FloorCleared && director.PhaseEndsAt.Value <= 0)
            {
                var flat = player.transform.position - DungeonDirector.ExitPosition;
                flat.y = 0f;
                if (flat.magnitude <= DungeonDirector.ExitRadius)
                {
                    var missing = new List<string>();
                    foreach (var p in PlayerLife.All)
                    {
                        if (p == null) continue;
                        var d = p.transform.position - DungeonDirector.ExitPosition;
                        d.y = 0f;
                        if (d.magnitude > DungeonDirector.ExitRadius) missing.Add(p.name);
                    }
                    if (missing.Count > 0) PromptLine(w, h, "In the lift - waiting for " + string.Join(", ", missing), 70f);
                }
                else if (flat.magnitude <= DungeonDirector.ExitRadius + 6f) PromptLine(w, h, "Step into the cage to ride up", 70f);
            }

            var cam = player.Camera;
            var ps = UiScale.World(cam, DungeonDirector.ExitPosition + Vector3.up * 3.2f);
            if (ps.z > 0f)
                GUI.Label(new Rect(ps.x - 100, h - ps.y - 10, 200, 20), "THE LIFT  " + Mathf.RoundToInt(Vector3.Distance(player.transform.position, DungeonDirector.ExitPosition)) + "m",
                    UiSkin.Derive(small, new Color(0.6f, 0.9f, 1f), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
        }

        private const float BannerShade = 0.38f;

        private void DrawBanner(float w, float h)
        {
            bannerUp = bannerTitle != null;
            if (Time.time > bannerUntil || bannerTitle == null || BossIntroShowing) return;
            float a = Mathf.Clamp01((bannerUntil - Time.time) / 1.5f) * Mathf.Clamp01(1f - fade * 1.5f);
            var gold = new Color(Gold.r, Gold.g, Gold.b, a);
            float bandBottom = h * 0.18f + (DungeonDirector.CurrentEvent != FloorEvent.None ? 126f : !string.IsNullOrEmpty(bannerHint) ? 98f : 74f);
            UiSkin.Shade(new Rect(0, h * 0.18f - 10f, w, bandBottom - h * 0.18f + 22f), new Color(0f, 0f, 0f, BannerShade * a), featherBottom: 14f);

            UiSkin.Shadowed(new Rect(0, h * 0.18f, w, 44), bannerTitle, UiSkin.Derive(big, gold), a);
            UiSkin.Shadowed(new Rect(0, h * 0.18f + 44, w, 26), bannerSub, UiSkin.Derive(center, Color.white, fontSize: 18), a);
            if (!string.IsNullOrEmpty(bannerHint))
                UiSkin.Shadowed(new Rect(0, h * 0.18f + 72, w, 22), bannerHint, UiSkin.Derive(center, new Color(1f, 0.8f, 0.45f), fontSize: 15, fontStyle: FontStyle.Italic), a * 0.95f);

            var ev = DungeonDirector.CurrentEvent;
            if (ev != FloorEvent.None)
            {
                var ec = DungeonDirector.EventColor(ev);
                UiSkin.Shadowed(new Rect(0, h * 0.18f + 98, w, 26), DungeonDirector.EventName(ev).ToUpperInvariant() + "  -  " + DungeonDirector.EventText(ev),
                    UiSkin.Derive(center, ec, fontSize: 17, fontStyle: FontStyle.Bold), a);
            }
        }

        private static readonly (string keys, string action)[] CommonControls =
        {
            ("WASD", "Move"), ("Shift", "Sprint"), ("Space", "Jump; into a ledge to climb"),
            ("F", "Use or trade; hold to revive, tap to drag"), ("Ctrl", "Dodge; slide while sprinting"), ("V", "Kick"),
            ("R", "Ultimate, once charged"), ("1", "Drink a Health potion"), ("2 / 3", "Throw Frost / Holy Water"),
            ("Tab / I", "Stats / inventory"), ("G", "Give to the ally you face"), ("Z", "Throw tool"),
            ("H", "Wave; hold for emotes"), ("M", "Map"), ("Esc", "Free the mouse"),
        };

        private static (string keys, string action)[] ClassControls(ClassId id) => id switch
        {
            ClassId.Flagellant => new[] { ("LMB", "Flail; every third swing crashes"), ("RMB", "Scourge yourself for Zeal"), ("Q / E", "Chains / Penitent Leap") },
            ClassId.Gaoler => new[] { ("LMB", "Chain Lash; the tip hits hardest"), ("RMB", "Hook: drag an enemy to you"), ("Q / E", "Shackle two enemies / Gallows") },
            ClassId.PlagueDoctor => new[] { ("LMB", "Lob a vial of blight"), ("RMB", "Expunge: drain blight to heal"), ("Q / E", "Miasma / Plague Mask") },
            ClassId.Ranger => new[] { ("LMB", "Hold to draw, release to shoot"), ("RMB", "Leap back"), ("Q / E", "Snare Shot / Volley") },
            ClassId.Rogue => new[] { ("LMB", "Twin Daggers; +50% from behind"), ("RMB", "Fan of Knives"), ("Q / E", "Shadowstep / Smoke Bomb") },
            ClassId.Cleric => new[] { ("LMB", "Smite"), ("RMB", "Hold Mending Beam on an ally"), ("Q / E", "Consecrate / Divine Aegis") },
            ClassId.Mage => new[] { ("LMB", "Firebolt; shatters chilled foes"), ("RMB", "Frostbolt (chills)"), ("Q / E", "Tidal Wave / Meteor") },
            _ => new[] { ("LMB", "Swing"), ("RMB", "Block from the front"), ("Q / E", "Shield Bash / War Cry") },
        };

        private const float ControlsRow = 15f, ControlsKeyWidth = 78f, ControlsWidth = 330f;
        private readonly List<(string keys, string action)> controlRows = new List<(string keys, string action)>();
        private ClassId controlRowsFor = (ClassId)byte.MaxValue;
        private bool controlRowsPad;

        private void BuildControlRows(ClassId id)
        {
            controlRows.Clear();
            foreach (var (keys, action) in ClassControls(id)) controlRows.Add((ShowKeys(keys), action));
            foreach (var (keys, action) in CommonControls) controlRows.Add((ShowKeys(keys), action));
            controlRowsFor = id;
            controlRowsPad = Binds.PadActive;
        }

        private static string ShowKeys(string keys)
        {
            if (keys == "WASD") return Binds.Rekey(keys);
            var parts = keys.Split(new[] { " / " }, System.StringSplitOptions.None);
            for (int i = 0; i < parts.Length; i++) parts[i] = Binds.Show(parts[i]);
            return string.Join(" / ", parts);
        }

        private void DrawControlsHint(float w, float h)
        {
            float age = Time.time - spawnTime;
            if (age > 25f || Minimap.LargeOpen) return;
            if (controlRowsFor != progress.ClassId.Value || controlRowsPad != Binds.PadActive) BuildControlRows(progress.ClassId.Value);
            float a = Mathf.Clamp01((25f - age) / 3f);
            float height = controlRows.Count * ControlsRow + 16f, x = w - ControlsWidth - 10f, y = RightColumnTop;
            UiSkin.Rect(new Rect(x, y, ControlsWidth, height), new Color(0f, 0f, 0f, 0.5f * a));
            UiSkin.Rect(new Rect(w - 12, y, 2, height), new Color(Gold.r, Gold.g, Gold.b, 0.6f * a));
            var keyStyle = UiSkin.Derive(small, new Color(Gold.r, Gold.g, Gold.b, a), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleRight, wrap: false, slot: 120);
            var actionStyle = UiSkin.Derive(small, new Color(1f, 1f, 1f, a * 0.9f), align: TextAnchor.MiddleLeft, wrap: false, slot: 121);
            for (int i = 0; i < controlRows.Count; i++)
            {
                float ry = y + 8f + i * ControlsRow;
                GUI.Label(new Rect(x + 6f, ry, ControlsKeyWidth, ControlsRow), controlRows[i].keys, keyStyle);
                GUI.Label(new Rect(x + ControlsKeyWidth + 16f, ry, ControlsWidth - ControlsKeyWidth - 30f, ControlsRow), controlRows[i].action, actionStyle);
            }
        }

        private GUIStyle feedStyle;

        private class Toast { public string Key, Suffix, Detail; public int Amount; public Color Color; public float At; public float Life => Detail != null ? 6f : 1.8f; }
        private static readonly List<Toast> toasts = new List<Toast>();

        public static void Pickup(string key, int amount, string suffix, Color color, string detail = null)
        {
            Codex.OnPickup(key);
            Heard?.Invoke("pickup", "+" + amount + suffix);
            foreach (var t in toasts)
                if (t.Key == key && UnityEngine.Time.time - t.At < 1.4f) { t.Amount += amount; t.At = UnityEngine.Time.time; return; }
            toasts.Add(new Toast { Key = key, Amount = amount, Suffix = suffix, Color = color, At = UnityEngine.Time.time, Detail = detail });
            if (toasts.Count > 4) toasts.RemoveAt(0);
        }

        private void DrawToasts(float w, float h)
        {
            float y = h * 0.42f, x = w / 2f + 70f;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var t = toasts[i];
                float age = Time.time - t.At;
                if (age > t.Life) { toasts.RemoveAt(i); continue; }
                float a = Mathf.Clamp01((t.Life - age) / 0.5f);
                float pop = 1f + 0.25f * Mathf.Clamp01(1f - age / 0.15f);
                string text = (t.Amount > 1 || t.Key == "gold" || t.Key == "embers" ? "+" + t.Amount : "+") + t.Suffix;
                var st = UiSkin.Derive(center, new Color(t.Color.r, t.Color.g, t.Color.b, a), fontSize: Mathf.RoundToInt(16 * pop), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleLeft, slot: 121);
                float rise = Mathf.Min(age, 1.8f) * 12f;
                UiSkin.Shadowed(new Rect(x, y - rise, w / 2f - 90f, 26), text, st, a);
                y += 24f;
                if (t.Detail != null)
                {
                    var dst = UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.9f * a), wrap: true, align: TextAnchor.UpperLeft, slot: 122);
                    float dh = MeasureHeight(dst, t.Detail, Mathf.Min(420f, w / 2f - 90f));
                    UiSkin.Shadowed(new Rect(x + 4f, y - rise, Mathf.Min(420f, w / 2f - 90f), dh), t.Detail, dst, a);
                    y += dh + 4f;
                }
            }
        }

        private const float FeedSlack = 28f, FeedPromptGap = 8f, FeedMinLum = 0.74f, IntroHintPad = 8f, IntroHintShade = 0.62f;

        private void DrawFeed(float h)
        {
            feedStyle ??= new GUIStyle(label) { fontSize = 14, alignment = TextAnchor.MiddleLeft, wordWrap = true, clipping = TextClipping.Clip };
            float maxW = Mathf.Min(460f, UiScale.W * 0.34f);
            float bottom = h * 0.6f + 22f;
            int shown = 0;
            for (int i = FeedLines.Count - 1; i >= 0 && shown < 7; i--)
            {
                var line = FeedLines[i];
                float age = Time.time - line.Time;
                if (age > 6f) continue;
                shown++;
                float a = Mathf.Clamp01((6f - age) / 1f);
                float slide = 1f - Mathf.Pow(1f - Mathf.Clamp01(age / 0.22f), 3f);
                string shownText = line.Count > 1 ? line.Text + "  x" + line.Count : line.Text;
                float tw = Mathf.Min(maxW, Measure(feedStyle, shownText).x + FeedSlack);
                float lh = Mathf.Max(22f, MeasureHeight(feedStyle, shownText, tw - 12f) + 4f);
                float x = 18f - (1f - slide) * 60f;
                if (Time.frameCount - lastPromptFrame <= 1 && 18f + tw > promptAt.x - FeedPromptGap) bottom = Mathf.Min(bottom, promptAt.y - FeedPromptGap);
                float y = bottom - lh;

                if (Tips.BottomEdge > 0f && y < Tips.BottomEdge + 6f && x + tw > UiScale.W / 2f - 320f) break;
                Rect(x, y, tw, lh, new Color(0.03f, 0.025f, 0.02f, 0.62f * a));
                Rect(x, y, 3, lh, new Color(line.Color.r, line.Color.g, line.Color.b, 0.9f * a));
                var tone = UiSkin.Readable(line.Color, FeedMinLum);
                GUI.Label(new Rect(x + 10, y, tw - 12, lh), shownText, UiSkin.Derive(feedStyle, new Color(tone.r, tone.g, tone.b, a), slot: 143));
                bottom = y - 3f;
            }
        }

        private void PromptLine(float w, float h, string text, float dy = 40f)
        {
            if (string.IsNullOrEmpty(text)) return;
            lastPromptFrame = Time.frameCount;
            string key = null, body = text;
            if (text.StartsWith("F   ")) { key = "F"; body = text.Substring(4); }
            else if (text.StartsWith("Hold F ")) { key = "F"; body = "Hold: " + text.Substring(7); }
            else if (text.StartsWith("Press ") && text.Length > 8 && text[7] == ' ')
            {
                key = text.Substring(6, 1);
                body = text.Substring(8);
                if (body.StartsWith("to ")) body = body.Substring(3);
                if (body.Length > 0) body = char.ToUpperInvariant(body[0]) + body.Substring(1);
            }
            if (key != null) key = Binds.Show(key);
            var st = UiSkin.Derive(center, center.normal.textColor, fontSize: 15, align: TextAnchor.MiddleLeft, wrap: false, slot: 144);
            float wide = Measure(st, body).x + 16f;
            float tw = Mathf.Min(w * 0.7f, wide);
            float th = 24f;
            if (wide > w * 0.7f)
            {
                st = UiSkin.Derive(center, center.normal.textColor, fontSize: 15, align: TextAnchor.MiddleLeft, wrap: true, slot: 144);
                th = Mathf.Max(24f, MeasureHeight(st, body, tw));
            }
            float badge = key != null ? 30f : 0f;
            float total = tw + badge + 12f;
            float x = w / 2f - total / 2f, y = h / 2f + dy;
            promptAt = new Vector2(x, y);
            Rect(x, y - 2, total, th + 4, new Color(0.02f, 0.02f, 0.02f, 0.62f));
            Rect(x, y + th + 1, total, 1, new Color(Gold.r, Gold.g, Gold.b, 0.45f));
            if (key != null)
            {
                UiSkin.Panel(new Rect(x + 4, y + 1, 24, 22), 0.95f);
                GUI.Label(new Rect(x + 4, y + 1, 24, 22), key, UiSkin.Derive(center, Gold, fontSize: 14, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
            }
            GUI.Label(new Rect(x + badge + 8f, y, tw, th), body, st);
        }

        private Anvil NearAnvil() => life.Downed.Value ? null : Anvil.Near(player.transform.position);

        private bool CampWide => DungeonDirector.InLobby && !life.Downed.Value;

        private Anvil ForgeAnvil() => forgeOpen && CampWide ? Anvil.Reach(player.transform.position) : NearAnvil();

        private int grindConfirm = -1;

        private Rect GrindConfirmRect(float w, float h) => new Rect(w / 2f - 230f, h / 2f - 85f, 460f, 170f);

        private void DrawForge(float w, float h)
        {
            if (grindConfirm >= 0 && (!forgeOpen || shopOpen || ForgeAnvil() == null)) grindConfirm = -1;
            if (grindConfirm < 0) { DrawForgePanel(w, h); return; }

            var box = GrindConfirmRect(w, h);
            var yes = new Rect(box.x + 30f, box.yMax - 50f, 180f, 34f);
            var no = new Rect(box.xMax - 210f, box.yMax - 50f, 180f, 34f);
            var ev = Event.current;
            if (ev.type == EventType.MouseDown || ev.type == EventType.MouseUp)
            {
                if (ev.type == EventType.MouseDown && yes.Contains(ev.mousePosition)) { progress.RespecEdgeRpc((byte)grindConfirm); grindConfirm = -1; }
                else if (ev.type == EventType.MouseDown && no.Contains(ev.mousePosition)) grindConfirm = -1;
                ev.Use();
            }
            else if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape) { grindConfirm = -1; ev.Use(); }
            DrawForgePanel(w, h);
            if (grindConfirm < 0) return;

            var ember = LootInfo.EmberColor;
            Rect(box.x - 3, box.y - 3, box.width + 6, box.height + 6, new Color(ember.r, ember.g, ember.b, 0.8f));
            Rect(box.x, box.y, box.width, box.height, new Color(0.04f, 0.02f, 0.02f, 0.98f));
            var edge = progress.EdgeAt(grindConfirm);
            GUI.Label(new Rect(box.x + 20f, box.y + 16f, box.width - 40f, 26f), "Grind out " + Edges.Name(edge) + "?", UiSkin.Derive(label, ember));
            GUI.Label(new Rect(box.x + 20f, box.y + 48f, box.width - 40f, 50f), "Hobb grinds the edge off your " + ClassDefinition.WeaponName(progress.ClassId.Value) + " for " + progress.RespecCost + " gold. You can do this once a run.",
                UiSkin.Derive(small, new Color(0.9f, 0.88f, 0.85f), wrap: true));
            GUI.Button(yes, "Grind it out");
            GUI.Button(no, "Keep it");
        }

        private int TemperReach(int level, int path)
        {
            int embers = progress.Embers.Value, lv = level;
            while (lv < Anvil.MaxLevel && embers >= Anvil.Cost(lv))
            {
                embers -= Anvil.Cost(lv);
                lv++;
                if ((lv >= WeaponPaths.PathLevel && path == 0) || Edges.SlotAt(lv) >= 0) break;
            }
            return lv;
        }

        private static readonly string[] ForgeTabNames = { "ANVIL: choices", "GRINDSTONE: hone", "FORGE: scrap", "STONES: ranks", "YARD: drills" };

        private void DrawForgePanel(float w, float h)
        {
            if (ForgeAnvil() == null || shopOpen) return;
            if (!forgeOpen)
            {
                if (Dialogue.Aimed != null || Dialogue.Open || CampStations.LocalAimed != null) return;
                var stall = StallHere();
                if (stall == null || Vector3.Distance(player.transform.position, NearAnvil().transform.position) <
                    Vector3.Distance(player.transform.position, Shop.Position(stall.Value).Value))
                    PromptLine(w, h, DungeonDirector.InLobby ? Binds.Live(Bind.Interact) + "   Work at the smithy  (or look at the anvil, the grindstone or the forge)" : "Press F to use the anvil");
                return;
            }

            var id = progress.ClassId.Value;
            int level = progress.WeaponLevel.Value, path = progress.WeaponPath.Value;
            string weapon = ClassDefinition.WeaponName(id);
            const float leftW = 620f;

            float pw = leftW + 32;
            float ph = forgeTab == ForgeTab.Anvil ? 556f : forgeTab == ForgeTab.Grindstone ? 300f : 262f + 30f * Mathf.Max(1, progress.BagCount);
            float x = w / 2f - pw / 2f, y0 = h / 2f - ph / 2f;
            var ember = LootInfo.EmberColor;
            Rect(x - 3, y0 - 3, pw + 6, ph + 6, new Color(ember.r, ember.g, ember.b, 0.5f));
            Rect(x, y0, pw, ph, new Color(0.05f, 0.03f, 0.02f, 0.95f));
            GUI.Label(new Rect(x + 16, y0 + 12, 140, 24), forgeTab == ForgeTab.Anvil ? "THE ANVIL" : forgeTab == ForgeTab.Grindstone ? "THE GRINDSTONE" : "THE FORGE", UiSkin.Derive(label, ember));
            if (Shop.Position(Shop.Vendor.Smith) != null && GUI.Button(new Rect(x + 170, y0 + 10, 170, 24), "Hobb's wares (buy)"))
            { forgeOpen = false; shopOpen = true; shopVendor = Shop.Vendor.Smith; }
            GUI.Label(new Rect(x + pw - 300, y0 + 12, 284, 24), progress.Sigils.Value + (progress.Sigils.Value == 1 ? " sigil    " : " sigils    ") + progress.Embers.Value + " embers", UiSkin.Derive(label, ember, align: TextAnchor.UpperRight));
            int tabCount = DungeonDirector.InLobby ? 5 : 3;
            float tabW = (pw - 32f - 8f * (tabCount - 1)) / tabCount;
            for (int t = 0; t < tabCount; t++)
            {
                var tr = new Rect(x + 16 + t * (tabW + 8f), y0 + 42, tabW, 24);
                bool sel = (int)forgeTab == t;
                if (sel) Rect(tr.x - 2, tr.y - 2, tr.width + 4, tr.height + 4, ember);
                if (GUI.Button(tr, ForgeTabNames[t]) && !sel)
                {
                    if (t == 3) OpenRunes();
                    else if (t == 4) OpenYard();
                    else forgeTab = (ForgeTab)t;
                }
            }

            if (forgeTab == ForgeTab.Anvil)
            {
                float y = y0 + 30;

                GUI.Label(new Rect(x + 16, y + 44, 200, 24), weapon + " +" + level, UiSkin.Derive(label, label.normal.textColor, fontSize: 20));
                for (int i = 0; i < Anvil.MaxLevel; i++)
                {
                    float px = x + 180 + i * 17 + (i >= 5 ? 6 : 0);
                    Rect(px, y + 50, 13, 14, i < level ? (i >= Anvil.AscendedLevel - 1 ? new Color(1f, 0.85f, 0.45f) : ember) : new Color(ember.r, ember.g, ember.b, 0.18f));

                    int lv = i + 1;
                    if (lv == WeaponPaths.PathLevel || Edges.SlotAt(lv) >= 0)
                        Rect(px + 3, y + 66, 7, 3, new Color(1f, 0.55f, 0.3f, lv <= level ? 0.95f : 0.5f));
                }
                for (int i = 0; i < Anvil.MaxHones && level >= Anvil.MaxLevel; i++)
                    Rect(x + 180 + Anvil.MaxLevel * 17 + 12 + i * 11, y + 53, 8, 8, i < progress.Hones.Value ? new Color(1f, 0.92f, 0.7f) : new Color(1f, 0.92f, 0.7f, 0.2f));
                bool honing = level >= Anvil.MaxLevel;
                string reason = honing ? progress.CannotHoneReason() : progress.CannotTemperReason();
                int hones = progress.Hones.Value;
                string next = honing
                    ? (hones >= Anvil.MaxHones ? "Honed to the limit: +" + Mathf.RoundToInt(Anvil.MaxHones * Anvil.HoneDamage * 100f) + "% damage"
                        : "Hone " + (hones + 1) + "/" + Anvil.MaxHones + ":  +" + Mathf.RoundToInt(Anvil.HoneDamage * 100f) + "% damage (now +" + Mathf.RoundToInt(hones * Anvil.HoneDamage * 100f) + "%)")
                    : "Temper to +" + (level + 1) + ":  +" + ClassDefinition.WeaponAttPerLevel + " ATT, +" + ClassDefinition.WeaponDexPerLevel + " DEX, +5% range" +
                      (Edges.SlotAt(level + 1) >= 0 ? ", an EDGE" : "") +
                      (level + 1 == WeaponPaths.MasteryLevel && path != 0 ? ", path mastery" : "") +
                      (level + 1 == Anvil.AscendedLevel ? ", ASCENDED (+10% dmg)" : "") +
                      (level + 1 == Anvil.MasterworkLevel ? ", MASTERWORK (+8% crit)" : "");
                GUI.Label(new Rect(x + 16, y + 80, leftW - 240, 20), UiSkin.Fit(next, UiSkin.Derive(small, small.normal.textColor, wrap: false), leftW - 240), UiSkin.Derive(small, small.normal.textColor, wrap: false));
                if (honing)
                {
                    if (GUI.Button(new Rect(x + leftW - 216, y + 46, 200, 30), "Hone it at the grindstone")) forgeTab = ForgeTab.Grindstone;
                }
                else
                {
                    GUI.enabled = reason == null;
                    if (GUI.Button(new Rect(x + leftW - 216, y + 46, 200, 30), reason ?? ("Temper  (" + Anvil.Cost(level) + " embers)"))) progress.TemperRpc();
                    int reach = TemperReach(level, path);
                    GUI.enabled = reason == null && reach > level + 1;
                    if (GUI.Button(new Rect(x + leftW - 216, y + 80, 200, 22), reach > level + 1 ? "Temper to +" + reach : "Temper as far as affordable")) progress.TemperAllRpc();
                    GUI.enabled = true;
                }

                string head = path != 0 ? "PATH" : level >= WeaponPaths.PathLevel ? "CHOOSE A PATH (once per run)" : "PATHS  -  choose one at +" + WeaponPaths.PathLevel;
                GUI.Label(new Rect(x + 16, y + 108, leftW, 20), head, UiSkin.Derive(small, Gold, fontStyle: FontStyle.Bold));
                for (int p = 1; p <= WeaponPaths.Count; p++)
                {
                    float cw = (leftW - 32f - 12f * (WeaponPaths.Count - 1)) / WeaponPaths.Count, cx = x + 16 + (p - 1) * (cw + 12), cy = y + 132, chh = 182;
                    bool chosen = path == p, locked = path != 0 && !chosen;
                    var border = chosen ? ember : new Color(1f, 1f, 1f, locked ? 0.06f : 0.18f);
                    Rect(cx - 2, cy - 2, cw + 4, chh + 4, border);
                    Rect(cx, cy, cw, chh, new Color(0.08f, 0.06f, 0.05f, 0.95f));
                    float alpha = locked ? 0.4f : 1f;
                    GUI.Label(new Rect(cx + 10, cy + 8, cw - 20, 22), WeaponPaths.Name(id, p).ToUpperInvariant(), UiSkin.Derive(label, new Color(ember.r, ember.g, ember.b, alpha)));
                    var pathText = new Color(0.9f, 0.88f, 0.85f, alpha);
                    GUIStyle wrap = null;

                    string describe = WeaponPaths.Describe(id, p), mastery = WeaponPaths.Mastery(id, p);
                    float room = chh - 32 - 36 - 15, describeH = 0f, masteryH = 0f;
                    for (int fs = Mathf.Max(10, small.fontSize - 1); fs >= 9; fs--)
                    {
                        wrap = UiSkin.Derive(small, pathText, fontSize: fs, wrap: true, slot: 145);
                        describeH = MeasureHeight(wrap, describe, cw - 20);
                        masteryH = MeasureHeight(wrap, mastery, cw - 20);
                        if (describeH + masteryH <= room) break;
                    }
                    GUI.Label(new Rect(cx + 10, cy + 30, cw - 20, describeH), describe, wrap);
                    bool mastered = chosen && level >= WeaponPaths.MasteryLevel;
                    float masteryY = cy + 32 + describeH;
                    GUI.Label(new Rect(cx + 10, masteryY, cw - 20, 18), mastered ? "MASTERED" : "Mastery at +" + WeaponPaths.MasteryLevel,
                        UiSkin.Derive(small, new Color(Gold.r, Gold.g, Gold.b, alpha), fontStyle: FontStyle.Bold));
                    GUI.Label(new Rect(cx + 10, masteryY + 15, cw - 20, masteryH), mastery, wrap);
                    if (path == 0)
                    {
                        GUI.enabled = level >= WeaponPaths.PathLevel;
                        if (GUI.Button(new Rect(cx + 10, cy + chh - 34, cw - 20, 26), level >= WeaponPaths.PathLevel ? "Choose " + WeaponPaths.Name(id, p) : "Unlocks at +" + WeaponPaths.PathLevel))
                            progress.ChoosePathRpc((byte)p);
                        GUI.enabled = true;
                    }
                }

                int openEdge = progress.OpenEdgeSlot;
                float ey = y + 326;
                GUI.Label(new Rect(x + 16, ey, leftW - 32, 20), openEdge >= 0 ? "FORGE AN EDGE  (+" + Edges.Levels[openEdge] + ")  -  choose one; tempering waits"
                    : "EDGES  -  at +" + Edges.Levels[0] + ", +" + Edges.Levels[1] + " and +" + Edges.Levels[2] + " forge one of three into the weapon",
                    UiSkin.Derive(small, openEdge >= 0 ? new Color(1f, 0.6f, 0.35f) : Gold, fontStyle: FontStyle.Bold));
                var offer = openEdge >= 0 ? progress.EdgeOffer(openEdge) : null;
                if (offer != null && openEdge > 0)
                {
                    string forged = "";
                    for (int s = 0; s < openEdge; s++) forged += (s > 0 ? ", " : "") + Edges.Name(progress.EdgeAt(s));
                    GUI.Label(new Rect(x + 16, ey, leftW - 32, 20), "forged: " + forged, UiSkin.Derive(small, new Color(1f, 0.85f, 0.7f, 0.8f), align: TextAnchor.UpperRight));
                }
                float ecw = (leftW - 32 - 20) / 3f, ech = 108;
                for (int i = 0; i < 3; i++)
                {
                    float ecx = x + 16 + i * (ecw + 10), ecy = ey + 22;
                    var e = offer != null ? offer[i] : progress.EdgeAt(i);
                    bool empty = e == Edge.None;
                    var ec = empty ? new Color(1f, 1f, 1f, 0.12f) : Edges.Color(e);
                    Rect(ecx - 2, ecy - 2, ecw + 4, ech + 4, offer != null ? new Color(ec.r, ec.g, ec.b, 0.75f) : new Color(ec.r, ec.g, ec.b, empty ? 0.18f : 0.45f));
                    Rect(ecx, ecy, ecw, ech, new Color(0.08f, 0.06f, 0.05f, 0.97f));
                    GUI.Label(new Rect(ecx + 8, ecy + 6, ecw - 16, 20), empty ? "+" + Edges.Levels[i] + "  -  not yet" : Edges.Name(e).ToUpperInvariant() + "   " + Edges.Kind(e),
                        UiSkin.Derive(small, empty ? new Color(1f, 1f, 1f, 0.4f) : UiSkin.Readable(ec), fontStyle: FontStyle.Bold, wrap: false));
                    GUI.Label(new Rect(ecx + 8, ecy + 26, ecw - 16, 50), empty ? "Temper to +" + Edges.Levels[i] + " to choose." : Edges.Describe(e),
                        UiSkin.Derive(small, new Color(0.9f, 0.88f, 0.85f, empty ? 0.5f : 1f), wrap: true));
                    if (offer != null && !empty && GUI.Button(new Rect(ecx + 8, ecy + ech - 30, ecw - 16, 24), "Forge " + Edges.Name(e))) progress.ChooseEdgeRpc((byte)e);

                    if (offer == null && !empty)
                    {
                        string why = progress.CannotRespecReason(i);
                        GUI.enabled = why == null;
                        if (GUI.Button(new Rect(ecx + 8, ecy + ech - 28, ecw - 16, 22), new GUIContent(why == null ? "Grind out  (" + progress.RespecCost + "g)" : "Grind out: " + why, "Hobb grinds this edge out so you can choose that slot again. Once a run.")))
                            grindConfirm = i;
                        GUI.enabled = true;
                    }
                }
            }

            if (forgeTab == ForgeTab.Grindstone) DrawGrindTab(x, y0 + 74, pw, weapon);
            else if (forgeTab == ForgeTab.Hearth) DrawHearthTab(x, y0 + 74, pw, ember);
            else GUI.Label(new Rect(x + 16, y0 + ph - 50, pw - 32, 20), (DungeonDirector.InLobby ? "Ability and ultimate ranks are on the STONES tab." : "Ability and ultimate ranks are Ysolde's work at camp."), UiSkin.Derive(small, new Color(0.6f, 0.85f, 1f), wrap: false));
            GUI.Label(new Rect(x + pw - 216, y0 + ph - 26, 200, 20), DungeonDirector.InLobby ? Binds.Live(Bind.Upgrades) + ", F or Esc to close" : "F or Esc to close", UiSkin.Derive(small, new Color(0.6f, 0.58f, 0.55f), align: TextAnchor.UpperRight));
            if (!string.IsNullOrEmpty(GUI.tooltip)) GUI.Label(new Rect(x + 16, y0 + ph - 26, pw - 250, 20), GUI.tooltip, UiSkin.Derive(small, Gold));
        }

        private void DrawGrindTab(float x, float top, float pw, string weapon)
        {
            var bold = UiSkin.Derive(small, Gold, fontStyle: FontStyle.Bold, slot: 123);
            int level = progress.WeaponLevel.Value, hones = progress.Hones.Value;
            float cy = top;
            GUI.Label(new Rect(x + 16, cy, pw - 32, 20), "HONE  -  a +" + Anvil.MaxLevel + " blade takes " + Anvil.MaxHones + " hones, +" + Mathf.RoundToInt(Anvil.HoneDamage * 100f) + "% damage each", bold);
            cy += 26;
            if (level < Anvil.MaxLevel)
                GUI.Label(new Rect(x + 16, cy + 4, pw - 32, 20), weapon + " +" + level + ": temper it to +" + Anvil.MaxLevel + " at the anvil before it takes a hone.", small);
            else
            {
                for (int i = 0; i < Anvil.MaxHones; i++)
                    Rect(x + 16 + i * 14, cy + 9, 10, 10, i < hones ? new Color(1f, 0.92f, 0.7f) : new Color(1f, 0.92f, 0.7f, 0.2f));
                string next = hones >= Anvil.MaxHones ? "Honed to the limit: +" + Mathf.RoundToInt(Anvil.MaxHones * Anvil.HoneDamage * 100f) + "% damage"
                    : "Hone " + (hones + 1) + "/" + Anvil.MaxHones + ":  +" + Mathf.RoundToInt(Anvil.HoneDamage * 100f) + "% damage (now +" + Mathf.RoundToInt(hones * Anvil.HoneDamage * 100f) + "%)";
                GUI.Label(new Rect(x + 30 + Anvil.MaxHones * 14, cy + 4, pw - 290, 20), next, small);
                string reason = progress.CannotHoneReason();
                GUI.enabled = reason == null;
                if (GUI.Button(new Rect(x + pw - 216, cy, 200, 28), reason ?? ("Hone  (" + Anvil.HoneEmbers(hones) + " embers)"))) progress.HoneRpc();
                GUI.enabled = true;
            }
        }

        private void DrawHearthTab(float x, float top, float pw, Color ember)
        {
            int floorDepth = DungeonDirector.GearDepth;
            float cy = top;
            GUI.Label(new Rect(x + 16, cy, pw - 32, 20), "SCRAP  -  melt pack gear down for embers", UiSkin.Derive(small, ember, fontStyle: FontStyle.Bold));
            cy += 26;
            if (progress.BagCount == 0) GUI.Label(new Rect(x + 16, cy + 4, pw - 32, 20), "Nothing in your pack. Gear you pick up goes there (I to look).", small);
            for (int i = 0; i < progress.BagCount; i++)
            {
                var item = progress.BagItem(i);
                GUI.Label(new Rect(x + 16, cy + 4, pw - 250, 20), Gear.Name(item), UiSkin.Derive(small, Gear.QualityColor(item.Quality)));
                if (GUI.Button(new Rect(x + pw - 216, cy, 200, 24), "Scrap  +" + Gear.ScrapValue(item) + " embers")) progress.BagScrapRpc(i);
                cy += 30;
            }
        }

        private Vector2 ysScroll;
        private int ysTab;

        private void DrawRunewright(float w, float h)
        {
            if (!runeOpen) return;
            var id = progress.ClassId.Value;
            float pw = Mathf.Min(1060f, w - 60f), ph = Mathf.Min(680f, h - 120f);
            float x = w / 2f - pw / 2f, y = h / 2f - ph / 2f - 20f;
            var blue = new Color(0.45f, 0.85f, 1f);
            UiSkin.Panel(new Rect(x - 4, y - 4, pw + 8, ph + 8), 0.97f);
            Rect(x, y, pw, 3, new Color(blue.r, blue.g, blue.b, 0.8f));
            var head = UiSkin.Derive(label, blue, fontSize: 20, fontStyle: FontStyle.Bold, slot: 124);
            var section = UiSkin.Derive(small, small.normal.textColor, fontSize: 13, fontStyle: FontStyle.Bold, wrap: false, slot: 125);
            var body = UiSkin.Derive(small, small.normal.textColor, fontSize: 13, wrap: true, slot: 126);
            GUI.Label(new Rect(x + 20, y + 14, 300, 28), "YSOLDE'S STONES", head);
            if (DungeonDirector.InLobby && GUI.Button(new Rect(x + pw - 740, y + 14, 190, 28), "Hobb's anvil  (" + Binds.Live(Bind.Upgrades) + ")")) OpenForge();
            GUI.Label(new Rect(x + pw - 340, y + 16, 320, 24), progress.Sigils.Value + (progress.Sigils.Value == 1 ? " sigil      " : " sigils      ") + progress.Embers.Value + " embers",
                UiSkin.Derive(label, blue, fontSize: 16, align: TextAnchor.MiddleRight));
            if (GUI.Button(new Rect(x + pw - 540, y + 14, 180, 28), "Buy a Sigil")) { runeOpen = false; shopOpen = true; shopVendor = Shop.Vendor.Runewright; }

            var sig = LootInfo.SigilColor;
            {
                float tabW = (pw - 40f - 16f) / 3f, tabY = y + 52f;
                for (int t = 0; t < 3; t++)
                {
                    var tr = new Rect(x + 20 + t * (tabW + 8f), tabY, tabW, 34f);
                    bool sel = ysTab == t;
                    var sl = t == 0 ? AbilitySlot.Q : AbilitySlot.E;
                    int rk = t == 2 ? progress.UltRank.Value : progress.Rank(sl);
                    int mx = t == 2 ? UltimateRanks.MaxRank : AbilityRanks.MaxRank;
                    bool ready = rk < mx && progress.Sigils.Value >= (t == 2 ? UltimateRanks.SigilCost(rk) : AbilityRanks.SigilCost(rk));
                    string title = t == 2 ? Ultimates.Name(id) : ClassDefinition.AbilityName(id, sl);
                    string name = Binds.Live(t == 0 ? Bind.AbilityQ : t == 1 ? Bind.AbilityE : Bind.Ultimate) + "   " + title.ToUpperInvariant() + "   " + rk + "/" + mx;
                    var tc = sig;
                    Rect(tr.x, tr.y, tr.width, tr.height, new Color(tc.r, tc.g, tc.b, sel ? 0.2f : 0.06f));
                    if (sel) Rect(tr.x, tr.yMax - 3, tr.width, 3, tc);
                    GUI.Label(tr, name, UiSkin.Derive(label, sel ? Color.white : new Color(1f, 1f, 1f, 0.6f), fontSize: 15, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
                    if (ready) { Rect(tr.xMax - 16, tr.y + 6, 9, 9, sig); }
                    if (GUI.Button(tr, GUIContent.none, GUIStyle.none)) { ysTab = t; ysScroll = Vector2.zero; }
                }
            }
            if (ysTab > 2) ysTab = 0;
            float top = y + 98f;
            {
                bool ult = ysTab == 2;
                var slot = ysTab == 0 ? AbilitySlot.Q : AbilitySlot.E;
                int rank = ult ? progress.UltRank.Value : progress.Rank(slot);
                int tiers = ult ? UltimateRanks.Tiers : AbilityRanks.Tiers, maxRank = ult ? UltimateRanks.MaxRank : AbilityRanks.MaxRank;
                var intro = UiSkin.Derive(body, new Color(0.78f, 0.76f, 0.72f), fontSize: 13, slot: 127);
                GUI.Label(new Rect(x + 20, top, pw - 40, 20), ult
                    ? "Ranks 2 and 3 each offer a choice of two upgrades, locked for the run. Every rank also charges the ultimate 15% faster."
                    : "Each rank from 2 to 5 offers a choice of two upgrades, locked for the run. Every rank also grants +15% potency and 6% cooldown reduction.", intro);
                top += 28f;
                float labelW = 120f, gap = 10f, cardW = (pw - 40f - labelW - gap * 2f) / 2f;
                var nameSt = UiSkin.Derive(label, label.normal.textColor, fontSize: 15, fontStyle: FontStyle.Bold, wrap: false, slot: 128);
                var textSt = UiSkin.Derive(body, body.normal.textColor, fontSize: 13, wrap: true, slot: 129);

                var rowH = new float[AbilityRanks.Tiers + 1];
                float total = 0f;
                for (int tier = 1; tier <= tiers; tier++)
                {
                    float hMax = 0f;
                    for (int k = 0; k < 2; k++)
                        hMax = Mathf.Max(hMax, MeasureHeight(textSt, RankOption(ult, id, slot, tier, k == 1).Text, cardW - 24f));
                    rowH[tier] = Mathf.Max(70f, 32f + hMax + (tier == rank ? 38f : 12f));
                    total += rowH[tier] + 8f;
                }
                float viewH = y + ph - 40f - top - (rank >= maxRank ? 34f : 0f);
                var view = new Rect(x + 20, top, pw - 40, viewH);
                bool scrolls = total > viewH;
                float innerW = pw - 40f - (scrolls ? 18f : 0f);
                cardW = (innerW - labelW - gap * 2f) / 2f;
                if (scrolls) ysScroll = GUI.BeginScrollView(view, ysScroll, new Rect(0, 0, innerW, total));
                float ox = scrolls ? 0f : view.x, oy = scrolls ? 0f : view.y;
                float cy = oy;
                for (int tier = 1; tier <= tiers; tier++)
                {
                    bool done = tier < rank, now = tier == rank, later = tier > rank;
                    int cost = ult ? UltimateRanks.SigilCost(tier) : AbilityRanks.SigilCost(tier);
                    bool can = now && progress.Sigils.Value >= cost;
                    float rh = rowH[tier];

                    var lc = done ? sig : now ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                    GUI.Label(new Rect(ox, cy + 4, labelW, 24), "RANK " + (tier + 1), UiSkin.Derive(label, lc, fontSize: 18, fontStyle: FontStyle.Bold));
                    string status = done ? "chosen" : now ? (can ? "choose one now" : "needs " + cost + (cost == 1 ? " sigil" : " sigils")) : "after rank " + tier;
                    GUI.Label(new Rect(ox, cy + 28, labelW, 18), status, UiSkin.Derive(small, now && can ? sig : new Color(1f, 1f, 1f, 0.55f), fontSize: 12, wrap: false));
                    if (!done) GUI.Label(new Rect(ox, cy + 46, labelW, 18), cost + (cost == 1 ? " sigil" : " sigils"), UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.4f), fontSize: 12, wrap: false));

                    if (tier < tiers) Rect(ox + 8, cy + rh - 6, 2, 14, new Color(sig.r, sig.g, sig.b, done ? 0.6f : 0.15f));
                    for (int k = 0; k < 2; k++)
                    {
                        var o = RankOption(ult, id, slot, tier, k == 1);
                        bool taken = done && (ult ? progress.UltB(tier) : progress.B(slot, tier)) == (k == 1);
                        bool passed = done && !taken;
                        var card = new Rect(ox + labelW + gap + k * (cardW + gap), cy, cardW, rh);
                        float bgA = taken ? 0.16f : now ? 0.09f : passed ? 0.02f : 0.04f;
                        Rect(card.x, card.y, card.width, card.height, taken || now ? new Color(sig.r, sig.g, sig.b, bgA) : new Color(1f, 1f, 1f, bgA));
                        if (taken) Rect(card.x, card.y, 4, card.height, sig);
                        if (now) { var bc = new Color(sig.r, sig.g, sig.b, 0.55f); Rect(card.x, card.y, card.width, 1, bc); Rect(card.x, card.yMax - 1, card.width, 1, bc); Rect(card.x, card.y, 1, card.height, bc); Rect(card.xMax - 1, card.y, 1, card.height, bc); }
                        float a = passed ? 0.35f : later ? 0.6f : 1f;
                        var nc = taken || now ? sig : Color.white;
                        GUI.Label(new Rect(card.x + 12, card.y + 6, card.width - 90, 22), o.Name.ToUpperInvariant(), UiSkin.Derive(nameSt, new Color(nc.r, nc.g, nc.b, a)));
                        if (taken) GUI.Label(new Rect(card.xMax - 84, card.y + 7, 74, 20), "TAKEN", UiSkin.Derive(small, sig, fontSize: 12, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleRight));
                        else if (passed) GUI.Label(new Rect(card.xMax - 84, card.y + 7, 74, 20), "passed", UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.3f), fontSize: 12, align: TextAnchor.MiddleRight));
                        GUI.Label(new Rect(card.x + 12, card.y + 30, card.width - 24, rh - 30), o.Text, UiSkin.Derive(textSt, new Color(0.92f, 0.9f, 0.86f, a)));
                        if (now)
                        {
                            GUI.enabled = can;
                            if (GUI.Button(new Rect(card.x + 10, card.yMax - 34, card.width - 20, 26), can ? "Take " + o.Name + "  (" + cost + (cost == 1 ? " sigil)" : " sigils)") : "Needs " + cost + (cost == 1 ? " sigil" : " sigils")))
                            {
                                if (ult) progress.EmpowerUltRpc(k == 1);
                                else progress.EmpowerRpc((byte)slot, k == 1);
                            }
                            GUI.enabled = true;
                        }
                    }
                    cy += rh + 8f;
                }
                if (scrolls) GUI.EndScrollView();
                if (rank >= maxRank)
                {
                    GUI.Label(new Rect(x + 20, y + ph - 68, pw - 360, 24), "MASTERED.", UiSkin.Derive(label, sig, fontSize: 15, fontStyle: FontStyle.Bold));
                    if (progress.CanMeltSigil && GUI.Button(new Rect(x + pw - 340, y + ph - 70, 320, 26), "Melt a spare Sigil into " + AbilityRanks.MeltEmbers + " embers")) progress.MeltSigilRpc();
                }
            }
            GUI.Label(new Rect(x + 20, y + ph - 26, pw - 40, 20), DungeonDirector.InLobby ? Binds.Live(Bind.Upgrades) + ", F or Esc to close" : "F or Esc to close", UiSkin.Derive(small, new Color(0.6f, 0.58f, 0.55f)));
        }

        private static AbilityRanks.Option RankOption(bool ult, ClassId id, AbilitySlot slot, int tier, bool b) =>
            ult ? UltimateRanks.Get(id, tier, b) : AbilityRanks.Get(id, slot, tier, b);

        private float[] shopRowH = new float[16];
        private static readonly string[] PracticeNames = { "Marrow", "Warden", "Drowned", "Lich", "Aldous", "King", "Choir", "Cardinal", "Gorr", "Unsung" };

        private void DrawMerchant(float w, float h)
        {
            DrawSeatPrompt(w, h);
            if (forgeOpen || runeOpen) return;
            if (!shopOpen)
            {
                var stall = StallHere();
                if (stall == null) return;
                var nearAnvil = NearAnvil();
                if (nearAnvil != null && Vector3.Distance(player.transform.position, nearAnvil.transform.position) <
                    Vector3.Distance(player.transform.position, Shop.Position(stall.Value).Value)) return;
                string who = stall == Shop.Vendor.Shrine ? "Press F for the shrine's offerings (two blessings, relics, holy water, Aldric's prayer)"
                    : stall == Shop.Vendor.Yard ? "Press F to talk to Sergeant Brann (drills: a stat for gold)"
                    : stall == Shop.Vendor.Runewright ? "Press F to visit Ysolde (sigils and ability ranks)"
                    : stall == Shop.Vendor.Carriage ? "Press F to talk to Corwin (maps of the way down, smelling salts)"
                    : DungeonDirector.InLobby ? "Press F to trade with Silas (potions and provisions)" : "Press F to trade with the peddler";
                PromptLine(w, h, who, stall == Shop.Vendor.Shrine ? 70f : 40f);
                return;
            }

            var vendor = shopVendor;
            float pw = 720, rowH = 38;
            var stock = Shop.For(progress.OwnerClientId, vendor);

            float top = vendor == Shop.Vendor.Carriage ? 70f : 0f;

            bool practiceRow = vendor == Shop.Vendor.Carriage && DungeonDirector.Instance != null && !DungeonDirector.Instance.RunInProgress && DungeonDirector.InLobby;
            if (practiceRow) top += 34f;

            if (shopRowH.Length < stock.Length) shopRowH = new float[stock.Length + 4];
            float rowsH = 0f;
            for (int i = 0; i < stock.Length; i++)
            {
                float dh = MeasureHeight(small, stock[i].Description, pw - 200);
                shopRowH[i] = Mathf.Max(rowH, 20f + dh + 2f);
                rowsH += shopRowH[i];
            }
            float ph = 70 + top + rowsH;
            float x = w / 2f - pw / 2f, y = h / 2f - ph / 2f;
            Rect(x - 3, y - 3, pw + 6, ph + 6, new Color(Gold.r, Gold.g, Gold.b, 0.5f));
            Rect(x, y, pw, ph, new Color(0.04f, 0.035f, 0.03f, 0.94f));
            GUI.Label(new Rect(x + 14, y + 10, pw, 24), Shop.VendorTitle(vendor), UiSkin.Derive(label, Gold));
            GUI.Label(new Rect(x + 14, y + 30, pw - 28, 20), vendor == Shop.Vendor.Yard ? "Your regimen: " + Shop.RegimenName(progress.ClassId.Value) : Shop.VendorLine(vendor), small);
            if (vendor == Shop.Vendor.Smith && GUI.Button(new Rect(x + pw - 300, y + 8, 160, 24), "Back to the anvil")) { shopOpen = false; forgeOpen = true; }
            if (vendor == Shop.Vendor.Runewright && GUI.Button(new Rect(x + pw - 300, y + 8, 160, 24), "Back to the stones")) { shopOpen = false; runeOpen = true; }

            int amends = progress.AmendsCost(vendor);
            if (amends > 0)
            {
                int pct = Mathf.RoundToInt((progress.PriceMultiplier(vendor) - 1f) * 100f);
                GUI.Label(new Rect(x + 14, y + ph + 6, pw - 200, 22), "You struck them: +" + pct + "% on everything here.", UiSkin.Derive(small, new Color(0.95f, 0.45f, 0.35f)));
                GUI.enabled = progress.Gold.Value >= amends;
                if (GUI.Button(new Rect(x + pw - 190, y + ph + 4, 190, 26), "Make amends (" + amends + " gold)")) progress.AmendsRpc(vendor);
                GUI.enabled = true;
            }
            GUI.Label(new Rect(x + pw - 120, y + 10, 106, 24), progress.Gold.Value + " gold", UiSkin.Derive(label, Gold, align: TextAnchor.UpperRight));
            if (top > 0f)
            {
                var dir = DungeonDirector.Instance;
                bool host = Unity.Netcode.NetworkManager.Singleton.IsHost;
                bool locked = dir == null || dir.RunInProgress;
                var diff = Enemies.Difficulty.Level;
                float dy = y + 56;
                Rect(x + 10, dy - 2, pw - 20, top - 6, new Color(1f, 1f, 1f, 0.04f));
                GUI.Label(new Rect(x + 16, dy + 4, 120, 22), "THE ROAD", UiSkin.Derive(small, Gold, fontStyle: FontStyle.Bold));
                GUI.enabled = host && !locked && dir.DifficultyIndex.Value > 0;
                if (GUI.Button(new Rect(x + 120, dy + 2, 28, 24), "<")) dir.SetDifficultyRpc((byte)(dir.DifficultyIndex.Value - 1));
                GUI.enabled = true;
                GUI.Label(new Rect(x + 152, dy + 4, 110, 22), diff.Name.ToUpperInvariant(), UiSkin.Derive(label, label.normal.textColor, align: TextAnchor.UpperCenter));
                int maxDiff = Enemies.Difficulty.TormentUnlocked ? Enemies.Difficulty.Settings.Length - 1 : Enemies.Difficulty.TormentIndex - 1;
                GUI.enabled = host && !locked && dir.DifficultyIndex.Value < maxDiff;
                if (GUI.Button(new Rect(x + 266, dy + 2, 28, 24), ">")) dir.SetDifficultyRpc((byte)(dir.DifficultyIndex.Value + 1));
                GUI.enabled = true;
                if (PlayerLife.All.Count > 1 && dir != null)
                {
                    GUI.enabled = host;
                    if (GUI.Button(new Rect(x + pw - 214, dy + 2, 200, 24), "Loot: " + (dir.FindersKeepers.Value ? "finders keepers" : "shared"))) dir.SetLootRuleRpc(!dir.FindersKeepers.Value);
                    GUI.enabled = true;
                }
                else if (dir != null)
                {
                    GUI.enabled = host && !locked;
                    if (GUI.Button(new Rect(x + pw - 214, dy + 2, 200, 24), "Endless descent: " + (dir.EndlessRun.Value ? "ON" : "off") + (Records.EndlessBest > 0 ? "  (best " + Records.EndlessBest + ")" : ""))) dir.SetEndlessRpc(!dir.EndlessRun.Value);
                    GUI.enabled = true;
                }
                string note = locked ? "Set for this run. \"Same road as before, then.\"" : host ? diff.Blurb : diff.Blurb + "  (the host chooses)";
                if (!locked && host && !Enemies.Difficulty.TormentUnlocked && dir.DifficultyIndex.Value == Enemies.Difficulty.TormentIndex - 1) note += "  (Finish a descent to open TORMENT.)";
                GUI.Label(new Rect(x + 16, dy + 30, pw - 250, 20), note, small);
                if (practiceRow)
                {
                    float py = dy + 58;
                    GUI.Label(new Rect(x + 16, py + 3, 100, 22), "PRACTICE", UiSkin.Derive(small, new Color(0.7f, 0.8f, 0.95f), fontStyle: FontStyle.Bold));
                    float bx = x + 96;
                    for (int d = 0; d <= DungeonDirector.FinalDepth; d++)
                    {
                        bool open = DungeonDirector.PracticeUnlocked(d);
                        GUI.enabled = host && open;
                        if (GUI.Button(new Rect(bx, py, 59, 24), open ? PracticeNames[Mathf.Min(d, PracticeNames.Length - 1)] : "?", UiSkin.Derive(GUI.skin.button, GUI.skin.button.normal.textColor, fontSize: 11))) { dir.PracticeRpc((byte)d); shopOpen = false; }
                        bx += 61;
                    }
                    GUI.enabled = true;
                }

                if (dir != null)
                {
                    GUI.enabled = host && !locked;
                    if (GUI.Button(new Rect(x + pw - 214, dy + 30, 200, 22), "Daily descent: " + (dir.DailyRun.Value ? "ON" : "off"))) dir.SetDailyRpc(!dir.DailyRun.Value);
                    GUI.enabled = true;
                }
            }

            float ry = y + 60 + top;
            for (int i = 0; i < stock.Length; ry += shopRowH[i], i++)
            {
                var item = stock[i];
                string reason = progress.CannotBuyReason(vendor, i);

                var nameStyle = item.Kind == Shop.ItemKind.Relic ? UiSkin.Derive(label, UiSkin.Readable(Relics.GemColor((Relic)(int)item.Amount)))
                    : item.Kind == Shop.ItemKind.Gear ? UiSkin.Derive(label, UiSkin.Readable(Gear.QualityColor(item.Gear.Quality)))
                    : item.Kind == Shop.ItemKind.Sigil ? UiSkin.Derive(label, UiSkin.Readable(LootInfo.SigilColor))
                    : label;
                string title = item.Kind == Shop.ItemKind.Relic ? "RELIC: " + item.Name : item.Kind == Shop.ItemKind.Gear ? "FOR YOU: " + item.Name : item.Name;
                GUI.Label(new Rect(x + 14, ry, pw - 200, 20), UiSkin.Fit(title, nameStyle, pw - 200), nameStyle);
                GUI.Label(new Rect(x + 14, ry + 17, pw - 200, shopRowH[i] - 18), item.Description, small);

                if (GUI.Button(new Rect(x + pw - 174, ry + 3, 160, 28), reason ?? (item.Price + " gold"), reason == null ? GUI.skin.button : UiSkin.Derive(GUI.skin.button, new Color(0.6f, 0.55f, 0.5f))))
                {
                    if (reason == null) progress.BuyRpc(vendor, i);
                    else Art.Sfx.Play2D(Art.Sound.UiError, 0.8f);
                }
                if (item.Kind == Shop.ItemKind.Drill && reason == null && GUI.Button(new Rect(x + pw - 240, ry + 3, 60, 28), "Max")) progress.BuyMaxRpc(vendor, i);
                GUI.enabled = true;
            }
        }

        private static readonly Color ChipBack = new Color(0.04f, 0.035f, 0.03f, 0.92f);

        private float RelicGlow(Relic r)
        {
            float pulse = progress.RelicPulse(r);
            if (r == Relic.BerserkersBrand && health != null && health.IsAlive && health.Fraction < 0.5f) pulse = Mathf.Max(pulse, 0.35f + 0.15f * Mathf.Sin(Time.time * 5f));
            return pulse;
        }

        private void DrawRelicRow(float x, float y)
        {
            const int maxChips = 8;
            int n = progress.RelicCount, shown = n > maxChips ? maxChips - 1 : n;
            bool cursorFree = Cursor.lockState != CursorLockMode.Locked;
            var mouse = Event.current.mousePosition;
            int hover = -1;
            for (int i = 0; i < shown; i++)
            {
                var r = progress.RelicAt(i);
                var c = Relics.GemColor(r);
                float glow = RelicGlow(r);
                float cx = x + i * 30;
                var chip = new Rect(cx, y, 24, 24);
                if (cursorFree && chip.Contains(mouse)) hover = i;
                if (glow > 0f) Rect(cx - 1 - 4f * glow, y - 1 - 4f * glow, 26 + 8f * glow, 26 + 8f * glow, new Color(c.r, c.g, c.b, 0.5f * glow));
                Rect(cx - 1, y - 1, 26, 26, new Color(c.r, c.g, c.b, hover == i ? 1f : 0.7f + 0.3f * glow));
                Rect(cx, y, 24, 24, Color.Lerp(ChipBack, new Color(c.r * 0.4f, c.g * 0.4f, c.b * 0.4f, 0.95f), glow));

                var keep = GUI.matrix;
                UiScale.Rotate(45f, chip.center);
                float gem = 6f + 2.5f * glow;
                Rect(chip.center.x - gem, chip.center.y - gem, gem * 2f, gem * 2f, Color.Lerp(c, Color.white, 0.4f * glow));
                Rect(chip.center.x - gem, chip.center.y - gem, gem * 0.84f, gem * 0.84f, new Color(1f, 1f, 1f, 0.45f + 0.4f * glow));
                GUI.matrix = keep;
            }
            if (n > shown)
            {
                float cx = x + shown * 30;
                Rect(cx - 1, y - 1, 34, 26, new Color(Gold.r, Gold.g, Gold.b, 0.7f));
                Rect(cx, y, 32, 24, new Color(0.04f, 0.035f, 0.03f, 0.92f));
                GUI.Label(new Rect(cx, y + 2, 32, 20), "+" + (n - shown), UiSkin.Derive(small, Gold, 0, FontStyle.Bold, TextAnchor.MiddleCenter));
            }
            if (hover < 0) return;
            var hr = progress.RelicAt(hover);
            var body = UiSkin.Derive(small, small.normal.textColor, wrap: true, fontSize: 13, slot: 134);
            const float tw = 300f;
            string hrText = Relics.Describe(hr) + (progress.RelicTierAt(hover) > 0 ? "  Empowered: +" + Relics.TierPercent(progress.RelicTierAt(hover)) + "% to its numbers." : "");
            float th = 34f + MeasureHeight(body, hrText, tw - 20f);
            float tx = x + hover * 30, ty = y - th - 8f;
            Rect(tx - 1, ty - 1, tw + 2, th + 2, new Color(Relics.GemColor(hr).r, Relics.GemColor(hr).g, Relics.GemColor(hr).b, 0.9f));
            Rect(tx, ty, tw, th, new Color(0.04f, 0.035f, 0.03f, 0.96f));
            GUI.Label(new Rect(tx + 10, ty + 6, tw - 20, 20), progress.RelicLabel(hover).ToUpperInvariant(), UiSkin.Derive(small, UiSkin.Readable(Relics.GemColor(hr)), fontSize: 14, fontStyle: FontStyle.Bold));
            GUI.Label(new Rect(tx + 10, ty + 26, tw - 20, th - 28), hrText, body);
        }

        private static readonly string[] RunStatNames = { "Kills", "Damage dealt", "Healing done", "Damage taken", "Critical hits", "Combos", "Times downed", "Allies revived", "Gold earned" };

        private const int DownsRow = 6;

        private static int RunStat(PlayerProgress p, int i) => i switch
        {
            0 => p.Kills.Value,
            1 => p.DamageDealt.Value,
            2 => p.HealingDone.Value,
            3 => p.DamageTaken.Value,
            4 => p.Crits.Value,
            5 => p.CombosTriggered.Value,
            6 => p.Downs.Value,
            7 => p.Revives.Value,
            _ => p.GoldEarned.Value,
        };

        private void DrawRunStats(float x, float y, float h)
        {
            var party = new List<PlayerProgress>();
            foreach (var life in PlayerLife.All)
                if (life != null && life.TryGetComponent<PlayerProgress>(out var pp)) party.Add(pp);
            if (party.Count == 0) return;
            party.Sort((a, b) => a == progress ? -1 : b == progress ? 1 : b.Kills.Value.CompareTo(a.Kills.Value));
            int cols = Mathf.Min(party.Count, 4);
            const float nameW = 120f, colW = 70f, rowH = 21f;
            float w = 24f + nameW + cols * colW, ph = 62f + (RunStatNames.Length + 1) * rowH + 30f;
            if (y + ph > h - 160f) return;
            Rect(x, y, w, ph, Panel);
            GUI.Label(new Rect(x + 12, y + 10, w - 24, 20), "THIS RUN", UiSkin.Derive(label, Gold));
            var dd = DungeonDirector.Instance;
            string floorLine = dd != null && dd.RunInProgress ? (DungeonDirector.InLobby ? "at camp, next floor " + (dd.NextDepth.Value + 1) : "floor " + (DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth + 1 : 0) + " of " + DungeonDirector.FloorsPerRun) : "no run";
            GUI.Label(new Rect(x + 12, y + 12, w - 24, 20), floorLine, UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.5f), align: TextAnchor.UpperRight, wrap: false));
            float ry = y + 36;
            var head = UiSkin.Derive(small, Gold, fontStyle: FontStyle.Bold, align: TextAnchor.UpperRight, wrap: false);
            for (int c = 0; c < cols; c++)
            {
                string who = party[c] == progress ? "You" : party[c].name;
                GUI.Label(new Rect(x + 12 + nameW + c * colW, ry, colW - 6, 20), UiSkin.Fit(who, head, colW - 6), head);
            }
            ry += rowH;
            GUI.Label(new Rect(x + 12, ry, nameW, 20), "Class", UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.6f), wrap: false));
            for (int c = 0; c < cols; c++)
            {
                var cls = party[c].ClassId.Value;
                var tag = UiSkin.Derive(small, UiSkin.Readable(Ultimates.UltColor(cls)), align: TextAnchor.UpperRight, wrap: false);
                string cname = ClassDefinition.For(cls).Name;
                GUI.Label(new Rect(x + 12 + nameW + c * colW, ry, colW - 6, 20), UiSkin.Fit(cname, tag, colW - 6), tag);
            }
            ry += rowH + 2;
            var nameStyle = UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.6f), wrap: false);
            var cell = UiSkin.Derive(small, Color.white, align: TextAnchor.UpperRight, wrap: false);
            for (int i = 0; i < RunStatNames.Length; i++)
            {
                GUI.Label(new Rect(x + 12, ry, nameW, 20), RunStatNames[i], nameStyle);
                int best = int.MinValue;
                for (int c = 0; c < cols; c++) best = Mathf.Max(best, RunStat(party[c], i));
                for (int c = 0; c < cols; c++)
                {
                    int v = RunStat(party[c], i);
                    cell.normal.textColor = cols > 1 && v == best && v > 0 && i != DownsRow ? Gold : Color.white;
                    GUI.Label(new Rect(x + 12 + nameW + c * colW, ry, colW - 6, 20), v >= 10000 ? (v / 1000f).ToString("0.#") + "k" : v.ToString(), cell);
                }
                ry += rowH;
            }
            float runFor = dd != null && dd.RunInProgress ? (float)(Unity.Netcode.NetworkManager.Singleton != null ? Unity.Netcode.NetworkManager.Singleton.ServerTime.Time - dd.RunStartedAt.Value : 0) : 0f;
            if (runFor > 0f) GUI.Label(new Rect(x + 12, ry + 4, w - 24, 20), "Run time " + Mathf.FloorToInt(runFor / 60f) + ":" + Mathf.FloorToInt(runFor % 60f).ToString("00"), UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.5f), wrap: false));
        }

        private string RelicSheetLine(int i)
        {
            int tier = progress.RelicTierAt(i);
            string about = Relics.Describe(progress.RelicAt(i));
            return tier > 0 ? "x" + Relics.Power(tier).ToString("0.#") + ": " + about : about;
        }

        private void DrawStatSheet(float w, float h)
        {
            float cardY = h - 150;
            foreach (var slot in new[] { GearSlot.Charm, GearSlot.Armor })
            {
                var g = progress.Equipped(slot);
                if (g.IsEmpty) continue;
                cardY -= GearCardHeight(g, false) + 12f;
                DrawGearCard(g, w - 300 - 24 - 360 - 12, cardY, false);
            }

            if (progress.RelicCount > 0)
            {
                float room = cardY - 12f - 20f;
                int count = progress.RelicCount;
                var desc = UiSkin.Derive(small, small.normal.textColor, wrap: true, slot: 2);
                const float colW = 380f, nameH = 18f, descW = colW - 24f, gapH = 6f;
                int cols = 0, perCol = count;
                float rh = 0f;
                for (int tryCols = 1; tryCols <= 2 && cols == 0; tryCols++)
                {
                    int per = (count + tryCols - 1) / tryCols;
                    float tallest = 0f;
                    for (int c = 0; c < tryCols; c++)
                    {
                        float colH = 0f;
                        for (int i = c * per; i < Mathf.Min(count, (c + 1) * per); i++) colH += nameH + MeasureHeight(desc, RelicSheetLine(i), descW) + gapH;
                        tallest = Mathf.Max(tallest, colH);
                    }
                    if (40f + tallest <= room) { cols = tryCols; perCol = per; rh = 40f + tallest; }
                }
                bool wrapped = cols > 0;
                if (!wrapped)
                {
                    cols = count > 9 || 40f + count * 38f > room ? 2 : 1;
                    perCol = (count + cols - 1) / cols;
                }
                float rw = colW * cols, relRowH = wrapped ? 0f : Mathf.Clamp((room - 40f) / Mathf.Max(1, perCol), 20f, 38f);
                if (!wrapped) rh = 40 + perCol * relRowH;
                float rx = w - 300 - 24 - rw - 12, ry = Mathf.Max(20f, Mathf.Min(h / 2f - rh / 2f, cardY - 12f - rh));
                Rect(rx, ry, rw, rh, Panel);
                GUI.Label(new Rect(rx + 12, ry + 10, rw, 22), "RELICS  (" + count + " / " + Relics.MaxCarried + ")", UiSkin.Derive(label, Gold));
                var fitDesc = UiSkin.Derive(small, small.normal.textColor, wrap: false, slot: 3);
                float cy = ry + 36;
                for (int i = 0; i < count; i++)
                {
                    var r = progress.RelicAt(i);
                    var nameStyle = UiSkin.Derive(label, UiSkin.Readable(Relics.GemColor(r)), fontSize: 14, fontStyle: FontStyle.Bold);
                    string rd = RelicSheetLine(i);
                    float cx = rx + 12 + (i / perCol) * colW;
                    if (wrapped)
                    {
                        if (i % perCol == 0) cy = ry + 36;
                        GUI.Label(new Rect(cx, cy - 2, colW - 20, 22), progress.RelicLabel(i), nameStyle);
                        float dh = MeasureHeight(desc, rd, descW);
                        GUI.Label(new Rect(cx, cy + nameH, descW, dh), rd, desc);
                        cy += nameH + dh + gapH;
                        continue;
                    }
                    float rowY = ry + 36 + (i % perCol) * relRowH;
                    GUI.Label(new Rect(cx, rowY - 2, colW - 20, 22), progress.RelicLabel(i), nameStyle);
                    if (relRowH >= 30f) GUI.Label(new Rect(cx, rowY + 17, descW, 20), UiSkin.Fit(rd, fitDesc, descW), fitDesc);
                }
            }

            var hits = Progression.DamageSheet.For(progress);
            float pw = 300, rowH = 26, ph = 50 + Stats.Count * rowH + 70 + 88 + 22 + 22;

            float x = w - pw - 24, y = Mathf.Max(h / 2f - ph / 2f, Mathf.Min(RightColumnTop + 8f, h - ph - 66f));
            Rect(x, y, pw, ph, Panel);

            float gy = y + 46 + Stats.Count * rowH;
            foreach (var slot in new[] { GearSlot.Armor, GearSlot.Charm })
            {
                var g = progress.Equipped(slot);
                var gc = g.IsEmpty ? new Color(1f, 1f, 1f, 0.4f) : Gear.QualityColor(g.Quality);
                GUI.Label(new Rect(x + 12, gy, 70, 20), slot.ToString().ToUpperInvariant(), small);
                GUI.Label(new Rect(x + 80, gy, pw - 90, 20), g.IsEmpty ? "-" : Gear.Name(g), UiSkin.Derive(small, gc));
                gy += 22;
            }

            float rangeNow = player.ActiveKit.AttackRange;
            bool melee = progress.ClassId.Value == Classes.ClassId.Knight || progress.ClassId.Value == Classes.ClassId.Rogue || progress.ClassId.Value == Classes.ClassId.Flagellant;
            float bonus = (melee ? progress.ReachMultiplier : progress.RangeMultiplier) - 1f;
            GUI.Label(new Rect(x + 12, gy, 70, 20), "RANGE", small);
            GUI.Label(new Rect(x + 80, gy, pw - 90, 20), rangeNow.ToString(melee ? "F1" : "F0") + " m" + (melee ? " reach" : "") + (bonus > 0.001f ? "  (+" + Mathf.RoundToInt(bonus * 100f) + "%)" : "  (anvil, Farsight +)"),
                UiSkin.Derive(small, bonus > 0.001f ? new Color(0.5f, 0.95f, 0.9f) : new Color(1f, 1f, 1f, 0.6f)));
            gy += 22;
            string edgeList = "";
            for (int s = 0; s < Edges.Slots; s++)
                if (progress.EdgeAt(s) != Edge.None) edgeList += (edgeList.Length > 0 ? ", " : "") + Edges.Name(progress.EdgeAt(s));
            GUI.Label(new Rect(x + 12, gy, 70, 20), "CRIT", small);
            GUI.Label(new Rect(x + 80, gy, pw - 90, 20), Mathf.RoundToInt(GearEffects.CritChance(progress) * 100f) + "%  (x" + (progress.HasRelic(Relic.WhettedFang) ? (2f + 0.25f * progress.RelicTier(Relic.WhettedFang)).ToString("0.##") : "1.75") + " damage)", small);
            gy += 22;
            GUI.Label(new Rect(x + 12, gy, 70, 20), "HASTE", small);
            {
                float cdQ = 1f - progress.CooldownMultiplier * (1f - Classes.AbilityRanks.CooldownPerRank * (progress.Rank(AbilitySlot.Q) - 1));
                GUI.Label(new Rect(x + 80, gy, pw - 90, 20), "cooldowns -" + Mathf.RoundToInt(progress.CooldownCut * 100f) + "% (items)"
                    + (cdQ > progress.CooldownCut + 0.005f ? ", Q -" + Mathf.RoundToInt(cdQ * 100f) + "% in all" : ""), small);
            }
            gy += 22;
            GUI.Label(new Rect(x + 12, gy, 70, 20), "EDGES", small);
            var edgeStyle = UiSkin.Derive(small, edgeList.Length > 0 ? new Color(1f, 0.6f, 0.35f) : new Color(1f, 1f, 1f, 0.4f), wrap: false);
            GUI.Label(new Rect(x + 80, gy, pw - 90, 20), UiSkin.Fit(edgeList.Length > 0 ? edgeList : "none yet (anvil +" + Edges.Levels[0] + ")", edgeStyle, pw - 90), edgeStyle);
            gy += 22;

            {
                var parts = new List<string>();
                int set = progress.WornSet;
                if (set >= 0) parts.Add(Progression.PlayerProgress.Sets[set].Name);
                foreach (StatType st in System.Enum.GetValues(typeof(StatType))) if (progress.Mastered(st) && Progression.PlayerProgress.MasteryText(st) != null) parts.Add(st + " mastery");
                GUI.Label(new Rect(x + 12, gy, 70, 20), "BUILD", small);
                var bs = UiSkin.Derive(small, parts.Count > 0 ? new Color(0.6f, 0.85f, 1f) : new Color(1f, 1f, 1f, 0.4f), wrap: false);
                string text = parts.Count > 0 ? string.Join(", ", parts) : "no set or mastery yet";
                GUI.Label(new Rect(x + 80, gy, pw - 90, 20), new GUIContent(UiSkin.Fit(text, bs, pw - 90), text), bs);
                gy += 22;
            }
            foreach (var slot in new[] { AbilitySlot.Q, AbilitySlot.E })
            {
                GUI.Label(new Rect(x + 12, gy, 70, 20), slot.ToString(), small);
                GUI.Label(new Rect(x + 80, gy, pw - 90, 20), ClassDefinition.AbilityName(progress.ClassId.Value, slot) + "  rank " + progress.Rank(slot),
                    UiSkin.Derive(small, progress.Rank(slot) > 1 ? LootInfo.SigilColor : new Color(1f, 1f, 1f, 0.6f)));
                gy += 22;
            }

            if (hits.Count > 0)
            {
                float dw = 330, dh = 44 + hits.Count * 22, dx = 24, dy = 24;
                Rect(dx, dy, dw, dh, Panel);
                GUI.Label(new Rect(dx + 12, dy + 10, dw - 24, 20), "DAMAGE", UiSkin.Derive(label, Gold));
                GUI.Label(new Rect(dx + 12, dy + 12, dw - 24, 20), "a plain hit  ·  since the run began", UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.5f), align: TextAnchor.UpperRight, wrap: false));
                float ry2 = dy + 36;
                var nameStyle = UiSkin.Derive(small, small.normal.textColor, wrap: false);
                foreach (var l in hits)
                {
                    GUI.Label(new Rect(dx + 12, ry2, 40, 20), l.Key, UiSkin.Derive(small, new Color(1f, 1f, 1f, 0.5f), wrap: false));
                    GUI.Label(new Rect(dx + 52, ry2, 140, 20), UiSkin.Fit(l.Name, nameStyle, 138), nameStyle);
                    GUI.Label(new Rect(dx + 196, ry2, 80, 20), Mathf.RoundToInt(l.Now) + l.Unit, UiSkin.Derive(small, Color.white, fontStyle: FontStyle.Bold, wrap: false));
                    int pct = l.Start > 0.01f ? Mathf.RoundToInt((l.Now / l.Start - 1f) * 100f) : 0;
                    GUI.Label(new Rect(dx + dw - 62, ry2, 50, 20), pct == 0 ? "-" : (pct > 0 ? "+" : "") + pct + "%", UiSkin.Derive(small, pct > 0 ? Gold : pct < 0 ? new Color(0.9f, 0.45f, 0.4f) : new Color(1f, 1f, 1f, 0.4f), align: TextAnchor.UpperRight));
                    ry2 += 22;
                }
            }
            DrawRunStats(24f, hits.Count > 0 ? 24f + 44f + hits.Count * 22f + 12f : 24f, h);

            GUI.Label(new Rect(x + 12, y + 10, pw, 22), progress.Class.Name.ToUpperInvariant() + "  -  " + ClassDefinition.WeaponName(progress.ClassId.Value) + " +" + progress.WeaponLevel.Value
                + (progress.Hones.Value > 0 ? "  (honed " + progress.Hones.Value + ")" : ""),
                UiSkin.Derive(label, Gold));

            for (int i = 0; i < Stats.Count; i++)
            {
                var stat = (StatType)i;
                float ry = y + 40 + i * rowH;
                float value = progress.Value(stat), baseValue = progress.Class.BaseStats[i];
                string shortName = Stats.ShortName(stat);

                var kitNow = player.ActiveKit;
                if (stat == StatType.MP && kitNow != null && kitNow.ResourceName != "Mana")
                {
                    shortName = kitNow.ResourceName.Substring(0, Mathf.Min(3, kitNow.ResourceName.Length)).ToUpperInvariant();
                    value = baseValue = kitNow.ResourceMax;
                }
                GUI.Label(new Rect(x + 12, ry, 50, 22), shortName, label);
                GUI.Label(new Rect(x + 60, ry, 60, 22), Mathf.RoundToInt(value).ToString(), label);

                var c = LootInfo.StatColor(stat);
                float ceiling = stat == StatType.HP ? 500f : stat == StatType.MP ? 250f : stat == StatType.DEF ? 30f : 100f;
                Rect(x + 110, ry + 6, 120, 10, new Color(c.r, c.g, c.b, 0.18f));
                Rect(x + 110, ry + 6, 120 * Mathf.Clamp01(baseValue / ceiling), 10, new Color(c.r, c.g, c.b, 0.6f));
                Rect(x + 110 + 120 * Mathf.Clamp01(baseValue / ceiling), ry + 6, 120 * Mathf.Clamp01((value - baseValue) / ceiling), 10, c);
                float added = value - baseValue;
                if (Mathf.Abs(added) >= 0.5f)
                    GUI.Label(new Rect(x + 238, ry, 60, 22), (added > 0 ? "+" : "") + Mathf.RoundToInt(added), UiSkin.Derive(small, Gold));
            }
        }

        private void DrawPings(float w, float h)
        {
            var cam = player.Camera;
            foreach (var p in PlayerPings.Active.Values)
            {
                var world = p.Position + Vector3.up * (p.Kind == PlayerPings.Kind.Enemy ? 2.6f : 1.2f);
                var sp = UiScale.World(cam, world);
                bool behind = sp.z < 0f;
                var pos = new Vector2(sp.x, h - sp.y);
                if (behind) pos = new Vector2(w - pos.x, h - pos.y);
                bool off = behind || pos.x < 30 || pos.x > w - 30 || pos.y < 30 || pos.y > h - 30;
                if (off)
                {
                    var c = new Vector2(w / 2f, h / 2f);
                    var d = pos - c;
                    if (behind && d.sqrMagnitude < 1f) d = Vector2.down;
                    float k = Mathf.Min((w / 2f - 40f) / Mathf.Max(1f, Mathf.Abs(d.x)), (h / 2f - 40f) / Mathf.Max(1f, Mathf.Abs(d.y)));
                    pos = c + d * k;
                }
                float dist = Vector3.Distance(player.transform.position, p.Position);
                float fade = Mathf.Clamp01((p.Until - Time.time) / 1f);
                var col = new Color(p.Color.r, p.Color.g, p.Color.b, fade);

                var old = GUI.matrix;
                UiScale.Rotate(45f, pos);
                Rect(pos.x - 9, pos.y - 9, 18, 18, new Color(0f, 0f, 0f, 0.7f * fade));
                Rect(pos.x - 7, pos.y - 7, 14, 14, col);
                GUI.matrix = old;
                var style = UiSkin.Derive(small, new Color(1f, 1f, 1f, fade), align: TextAnchor.UpperCenter, fontStyle: FontStyle.Bold, slot: 135);
                GUI.Label(new Rect(pos.x - 80, pos.y + 12, 160, 18), p.Label + "  " + Mathf.RoundToInt(dist) + "m", style);
            }
        }

        private float nextBestiaryCheck;

        private void DrawPhoenixes()
        {
            if (Phoenix.All.Count == 0) return;
            var cam = player.Camera;
            if (cam == null) return;
            var fire = new Color(1f, 0.6f, 0.2f);
            foreach (var p in Phoenix.All)
            {
                if (p == null) continue;
                var sp = UiScale.World(cam, p.transform.position + Vector3.up * 0.9f);
                if (sp.z <= 0f || sp.z > 40f) continue;
                float x = sp.x, y = UiScale.H - sp.y;
                int left = Mathf.Max(0, Mathf.CeilToInt((float)(p.EndsAt.Value - Unity.Netcode.NetworkManager.Singleton.ServerTime.Time)));
                string owner = Health.NameOf(p.Summoner.Value);
                var st = UiSkin.Derive(small, fire, align: TextAnchor.MiddleCenter, fontStyle: FontStyle.Bold, fontSize: 11, slot: 136);
                UiSkin.Shadowed(new Rect(x - 80, y - 22, 160, 16), (p.Egg.Value ? "EGG - REBORN SOON" : "PHOENIX") + "  " + left + "s" + (p.Summoner.Value != player.NetworkObjectId ? "  (" + owner + ")" : ""), st);
                var hp = p.GetComponent<Health>();
                if (hp != null && !p.Egg.Value)
                {
                    Rect(x - 26, y - 5, 52, 6, new Color(0f, 0f, 0f, 0.75f));
                    Rect(x - 25, y - 4, 50 * hp.Fraction, 4, fire);
                }
            }
        }

        private void DrawPylons()
        {
            if (Breakable.Pylons.Count == 0) return;
            var cam = player.Camera;
            if (cam == null) return;
            int feeding = 0;
            var green = new Color(0.55f, 1f, 0.6f);
            foreach (var p in Breakable.Pylons)
            {
                if (p == null || p.Health == null || !p.Health.IsAlive) continue;
                if (p.Feeding.Value) feeding++;
                var sp = UiScale.World(cam, p.transform.position + Vector3.up * 3.4f);
                if (sp.z <= 0f || sp.z > 45f) continue;
                float x = sp.x, y = UiScale.H - sp.y;
                var st = UiSkin.Derive(small, p.Feeding.Value ? green : new Color(0.7f, 0.8f, 0.7f), align: TextAnchor.MiddleCenter, fontStyle: FontStyle.Bold, slot: 137);
                UiSkin.Shadowed(new Rect(x - 60, y - 22, 120, 18), p.Feeding.Value ? "PYLON - HEALING" : "PYLON", st);
                Rect(x - 31, y - 3, 62, 7, new Color(0f, 0f, 0f, 0.75f));
                Rect(x - 30, y - 2, 60 * p.Health.Fraction, 5, green);
            }
            if (feeding > 0 && BossBrain.Active != null && !BossBrain.Active.IsDead)
                PromptLine(UiScale.W, UiScale.H, BossBrain.Active.DisplayName + " drinks from " + feeding + (feeding == 1 ? " PYLON" : " PYLONS") + " (green beams): break them, or hit them to stop the flow", -170f);
        }

        private void DrawEnemyBars()
        {
            var cam = player.Camera;
            if (cam == null) return;

            if (Event.current.type == EventType.Repaint && Time.time >= nextBestiaryCheck)
            {
                nextBestiaryCheck = Time.time + 0.5f;
                foreach (var e in EnemyBrain.All)
                {
                    if (e == null || e.IsDead) continue;
                    var sp = cam.WorldToViewportPoint(e.transform.position + Vector3.up);
                    if (sp.z <= 0f || sp.z >= 16f || sp.x <= 0.1f || sp.x >= 0.9f || sp.y <= 0.05f || sp.y >= 0.95f) continue;
                    Bestiary.See(e);
                    string kind = e.GetType().Name;
                    if (Bestiary.IndexOf(kind) >= 0) BestiarySketch.Want(e, kind);
                }
                if (!BestiarySketch.Pending)
                    foreach (var e in EnemyBrain.All)
                    {
                        if (e == null || e.IsDead) continue;
                        string kind = e.GetType().Name;
                        int entry = Bestiary.IndexOf(kind);
                        if (entry < 0 || !Bestiary.Seen(entry) || BestiarySketch.For(kind) != null) continue;
                        BestiarySketch.Want(e, kind);
                        break;
                    }
            }

            foreach (var hp in Health.All)
            {
                if (hp == null || hp.Team != Team.Enemies || !hp.IsAlive) continue;

                var world = hp.transform.position + Vector3.up * (hp.CenterHeight * 2f + 0.35f);
                var screen = UiScale.World(cam, world);
                if (screen.z <= 0f || screen.z > 25f) continue;
                if (hp.GetComponent<BossBrain>() != null) continue;
                var brain = hp.GetComponent<EnemyBrain>();
                var tags = StatusTags(hp, brain);
                bool hurt = Time.time - hp.LastHurtTime <= 5f;
                if (!hurt && tags.Count == 0 && brain?.SizeWord == null) continue;

                if (!InSight(cam.transform.position, hp)) continue;

                barQueue.Add((screen, tags, hp, hurt));
            }

            barQueue.Sort((p, q) => p.screen.z.CompareTo(q.screen.z));
            placedTags.Clear();

            Health focus = null;
            float bestScore = float.MaxValue;
            var centre = new Vector2(UiScale.W / 2f, UiScale.H / 2f);
            foreach (var (screen, tags, hp, hurt) in barQueue)
            {
                if (tags.Count == 0 && hp.GetComponent<EnemyBrain>()?.SizeWord == null) continue;
                var body = UiScale.World(cam, hp.Center);
                if (body.z <= 0f) continue;
                float px = Vector2.Distance(new Vector2(body.x, UiScale.H - body.y), centre);
                if (px > FocusPixels) continue;
                float score = px + screen.z * 6f;
                if (score < bestScore) { bestScore = score; focus = hp; }
            }
            var tagStyle = UiSkin.Derive(richSmall, richSmall.normal.textColor, fontSize: 13, fontStyle: FontStyle.Bold, align: TextAnchor.UpperCenter, slot: 146);
            var shadowStyle = UiSkin.Derive(richSmall, richSmall.normal.textColor, fontSize: 13, fontStyle: FontStyle.Bold, align: TextAnchor.UpperCenter, slot: 147);
            foreach (var (screen, tags, hp, hurt) in barQueue)
            {
                float bw = 60f, x = screen.x - bw / 2f, y = UiScale.H - screen.y;
                if (hurt)
                {
                    Rect(x - 1, y - 1, bw + 2, 7, new Color(0, 0, 0, 0.75f));
                    Rect(x, y, bw * hp.Fraction, 5, new Color(0.85f, 0.2f, 0.15f));
                }
                var sizeWord = hp.GetComponent<EnemyBrain>()?.SizeWord;
                if (tags.Count == 0 && (hp != focus || sizeWord == null)) continue;
                if (hp != focus)
                {
                    DrawPips(screen.x, y, tags);
                    continue;
                }
                string coloured = Words(tags);
                if (sizeWord != null) coloured = "<color=#D9C7A3>" + sizeWord + "</color>" + (coloured.Length > 0 ? " " + coloured : "");
                string plain = StripColors(coloured);
                float tw = Measure(tagStyle, plain).x + 6f;
                var r = new Rect(screen.x - tw / 2f, y - 17, tw, 15);
                for (int step = 0; step < 4 && placedTags.Exists(o => o.Overlaps(r)); step++) r.y -= 15f;
                if (placedTags.Exists(o => o.Overlaps(r))) continue;
                placedTags.Add(r);
                var lr = new Rect(screen.x - 90, r.y, 180, 16);

                string outline = "<color=#000000CC>" + plain + "</color>";
                shadowStyle.contentOffset = new Vector2(1, 1); GUI.Label(lr, outline, shadowStyle);
                shadowStyle.contentOffset = new Vector2(-1, 1); GUI.Label(lr, outline, shadowStyle);
                shadowStyle.contentOffset = new Vector2(1, -1); GUI.Label(lr, outline, shadowStyle);
                shadowStyle.contentOffset = new Vector2(-1, -1); GUI.Label(lr, outline, shadowStyle);
                shadowStyle.contentOffset = Vector2.zero;
                GUI.Label(lr, coloured, tagStyle);
            }
            barQueue.Clear();
        }

        private const float FocusPixels = 170f, CrosshairClear = 24f;

        private void DrawPips(float cx, float barY, List<(string text, string hex)> tags)
        {
            const float size = 7f, gap = 3f;
            int n = Mathf.Min(tags.Count, 6);
            float x = cx - (n * size + (n - 1) * gap) / 2f, y = barY - 11f;
            for (int i = 0; i < n; i++)
            {
                ColorUtility.TryParseHtmlString("#" + tags[i].hex, out var c);
                bool title = i == 0 && tags[i].hex == ChampionHex;
                float hgt = title ? size + 4f : size;
                Rect(x - 1, y - (hgt - size) - 1, size + 2, hgt + 2, new Color(0f, 0f, 0f, 0.8f));
                Rect(x, y - (hgt - size), size, hgt, c);
                x += size + gap;
            }
        }

        private const string ChampionHex = "FFC14D";

        private static string Words(List<(string text, string hex)> tags)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var (text, hex) in tags)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append("<color=#").Append(hex).Append('>').Append(text).Append("</color>");
            }
            return sb.ToString();
        }

        private readonly Dictionary<Health, (float at, bool seen)> sightCache = new Dictionary<Health, (float, bool)>();

        private bool InSight(Vector3 eye, Health hp)
        {
            if (sightCache.TryGetValue(hp, out var c) && Time.time - c.at < 0.25f) return c.seen;
            bool seen = CombatQuery.ClearLine(eye, hp) || Physics.Linecast(eye, hp.transform.position + Vector3.up * (hp.CenterHeight * 2f + 0.2f), out var top, ~0, QueryTriggerInteraction.Ignore) == false || top.collider.GetComponentInParent<Health>() == hp;
            if (sightCache.Count > 256) sightCache.Clear();
            sightCache[hp] = (Time.time, seen);
            return seen;
        }

        private readonly List<(Vector3 screen, List<(string text, string hex)> tags, Health hp, bool hurt)> barQueue = new List<(Vector3, List<(string, string)>, Health, bool)>();
        private readonly List<Rect> placedTags = new List<Rect>();

        private static List<(string text, string hex)> StatusTags(Health hp, EnemyBrain brain)
        {
            var sb = new List<(string text, string hex)>();
            void Tag(string text, string hex) => sb.Add((text, hex));
            if (brain != null && brain.IsChampion) Tag(brain.Title.Value.ToString().ToUpperInvariant(), ChampionHex);
            if (brain != null && brain.AffixKind != EliteAffix.None) Tag(EliteAffixes.Tag(brain.AffixKind), EliteAffixes.Hex(brain.AffixKind));
            if (brain is WraithBrain wr && !wr.Pinned) Tag("ETHEREAL", "8FA8D0");
            if (brain is ShieldbearerBrain shieldB) { if (shieldB.ShieldUp) Tag("SHIELDED", "C8B48C"); else if (shieldB.GuardDown) Tag("OPEN", "FFD98A"); }
            if (brain is GargoyleBrain garg && !garg.Woken.Value) { sb.Clear(); return sb; }
            if (brain is LurkerBrain lurk && lurk.Hanging.Value) { sb.Clear(); return sb; }
            if (DungeonDirector.InRitualWard(brain != null ? brain.transform.position : hp.transform.position)) Tag("RITUAL WARD", "B266FF");
            if (brain is MournerBrain mo && mo.Seen.Value) Tag("WATCHED", "B8C4D6");
            return sb;
        }

        private static string StripColors(string tags) => System.Text.RegularExpressions.Regex.Replace(tags, "<[^>]+>", "");

        private float hiddenSince = -1f;

        private void DrawHidden(float w, float h)
        {
            if (!life.Hidden.Value) { hiddenSince = -1f; return; }
            if (hiddenSince < 0f) hiddenSince = Time.time;
            var rogue = GetComponent<RogueKit>();
            float total = rogue != null ? rogue.HiddenDuration : 4f;
            float left = Mathf.Clamp01(1f - (Time.time - hiddenSince) / total);
            var edge = new Color(0.12f, 0.05f, 0.2f, 0.55f);
            float t = Mathf.Min(w, h) * 0.16f;
            for (int i = 0; i < 6; i++)
            {
                float k = t * (1f - i / 6f);
                var c = new Color(edge.r, edge.g, edge.b, edge.a * 0.22f);
                Rect(0, 0, w, k, c); Rect(0, h - k, w, k, c); Rect(0, 0, k, h, c); Rect(w - k, 0, k, h, c);
            }
            float bw = 220, bx = w / 2f - bw / 2f, by = h / 2f + 90;
            Rect(bx - 1, by - 1, bw + 2, 8, new Color(0f, 0f, 0f, 0.7f));
            Rect(bx, by, bw * left, 6, new Color(0.65f, 0.45f, 1f));
        }

        private static Texture2D vignetteTex;

        private static Texture2D VignetteTex
        {
            get
            {
                if (vignetteTex != null) return vignetteTex;
                const int n = 128;
                vignetteTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                        float d = Mathf.Sqrt(u * u * 0.9f + v * v * 1.1f);
                        float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, d));
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                vignetteTex.SetPixels32(px);
                vignetteTex.Apply();
                return vignetteTex;
            }
        }

        private Player.PlayerDebuffs debuffs;
        private bool wasPoison, wasFrost, wasCurse, wasMania, wasRoot, wasSilence, wasDaze, wasHex, wasBlind, wasSunder, wasBewildered, wasSeized;
        private string afflictText;
        private Color afflictColor;
        private float afflictAt = -10f;

        private void DrawAfflictions(float w, float h)
        {
            debuffs ??= player.GetComponent<Player.PlayerDebuffs>();
            if (debuffs == null) return;
            bool poison = debuffs.Poisoned, frost = debuffs.Frostbitten, curse = debuffs.Cursed, mania = debuffs.Manic, root = debuffs.Rooted && !debuffs.Seized, silence = debuffs.Silenced, daze = debuffs.Dazed;

            void Alert(bool now, bool was, string text, Color c) { if (now && !was && FirstTime("alert:" + text)) { afflictText = text; afflictColor = c; afflictAt = Time.time; } }
            Alert(poison, wasPoison, "POISONED  -  drink Holy Water or a potion", new Color(0.55f, 1f, 0.3f));
            Alert(frost, wasFrost, "FROSTBITTEN  -  you are slowed", new Color(0.55f, 0.85f, 1f));
            Alert(curse, wasCurse, "WEAKENED  -  40% less damage (kill the Hexer)", new Color(0.75f, 0.45f, 1f));
            bool hex = debuffs.Accursed, blind = debuffs.Blinded;
            Alert(hex, wasHex, "CURSED  -  you take 40% more damage (kill the Hag)", Enemies.WitheringHagBrain.EyeColor);
            Alert(blind, wasBlind, "BLINDED  -  ink in your eyes (Holy Water washes it)", new Color(0.6f, 0.45f, 0.95f));
            wasHex = hex; wasBlind = blind;
            Alert(mania, wasMania, "MANIA!  -  you cannot control your feet", new Color(1f, 0.4f, 0.9f));
            Alert(root, wasRoot, debuffs.Entangled ? "ENTANGLED  -  kill the Entling holding you" : "ROOTED  -  your feet are frozen", new Color(0.75f, 0.9f, 0.55f));
            Alert(daze, wasDaze, "DAZED  -  your head rings: turning is sluggish", new Color(0.95f, 0.85f, 0.55f));
            Alert(silence, wasSilence, "SILENCED  -  no abilities for a moment (Holy Water lifts it)", Enemies.CantorBrain.HushColor);
            bool sunder = debuffs.Sundered, bewildered = debuffs.Bewildered;
            Alert(sunder, wasSunder, "SUNDERED  -  your armour is broken: you take more damage", PlayerDebuffs.SunderColor);
            Alert(bewildered, wasBewildered, "CONFUSED  -  your movement keys are turned around", PlayerDebuffs.ConfuseColor);
            wasSunder = sunder; wasBewildered = bewildered;
            bool seized = debuffs.Seized;
            Alert(seized, wasSeized, debuffs.PinnedDown ? "PINNED  -  an ally can free you (hold Use), or mash Jump" : "SEIZED  -  mash Jump to break free", new Color(0.9f, 0.45f, 0.35f));
            wasSeized = seized;
            wasPoison = poison; wasFrost = frost; wasCurse = curse; wasMania = mania; wasRoot = root; wasSilence = silence; wasDaze = daze;

            var old = GUI.color;
            void Edge(bool on, Color c, float rate)
            {
                if (!on) return;

                float p = 0.14f + 0.08f * Mathf.Sin(Time.time * rate);
                GUI.color = new Color(c.r, c.g, c.b, p);
                GUI.DrawTexture(new Rect(0, 0, w, h), VignetteTex, ScaleMode.StretchToFill);
            }
            Edge(poison, new Color(0.25f, 0.75f, 0.1f), 3f);
            Edge(frost, new Color(0.35f, 0.7f, 1f), 1.6f);
            Edge(curse, new Color(0.45f, 0.15f, 0.7f), 2.2f);
            Edge(mania, new Color(0.9f, 0.2f, 0.75f), 7f);
            Edge(root, new Color(0.4f, 0.55f, 0.2f), 2f);
            Edge(silence, new Color(0.55f, 0.55f, 0.75f), 1.2f);
            Edge(daze, new Color(0.7f, 0.62f, 0.35f), 2.5f);
            Edge(hex, new Color(0.35f, 0.5f, 0.1f), 1.8f);
            GUI.color = old;

            if (BossIntroShowing && afflictText != null && Time.time - afflictAt < 2.4f) afflictAt = Time.time;
            float age = Time.time - afflictAt;

            if (afflictText != null && age < 1.8f && !BossIntroShowing)
            {
                float a = Mathf.Clamp01((1.8f - age) / 0.5f);
                string word = afflictText.Split(new[] { "  -  " }, System.StringSplitOptions.None)[0];
                UiSkin.Shadowed(new Rect(0, h * 0.56f, w, 26), word, UiSkin.Derive(big, new Color(afflictColor.r, afflictColor.g, afflictColor.b, a), fontSize: 18), a);
            }
        }

        private void DrawVignette(float w, float h)
        {
            float low = 0f;
            if (health != null && health.Fraction > 0f && health.Fraction < 0.33f)
            {
                float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * Mathf.Lerp(4.5f, 2.6f, health.Fraction * 3f))), 6f);
                low = (0.25f + 0.35f * beat) * Mathf.InverseLerp(0.33f, 0.05f, health.Fraction) + 0.12f;
            }
            float a = Mathf.Clamp01(hurtFlash * 0.75f + low);
            if (a <= 0.01f) return;
            var old = GUI.color;
            GUI.color = new Color(0.55f, 0.02f, 0.02f, a);
            GUI.DrawTexture(new Rect(0, 0, w, h), VignetteTex, ScaleMode.StretchToFill);
            GUI.color = old;
        }

        private void ProgressBar(float w, float y, float k, Color color)
        {
            float bw = 260;
            Rect(w / 2f - bw / 2f - 2, y - 2, bw + 4, 14, Panel);
            Rect(w / 2f - bw / 2f, y, bw * Mathf.Clamp01(k), 10, color);
        }

        private float hpTrail = 1f, hpHold, bossTrail = 1f, bossHold;

        private static float Trail(ref float trail, ref float holdUntil, float now)
        {
            if (now >= trail) { trail = now; return trail; }
            if (Event.current.type != EventType.Repaint) return trail;
            if (holdUntil < Time.time - 2f) holdUntil = Time.time + 0.45f;
            if (Time.time >= holdUntil) trail = Mathf.MoveTowards(trail, now, Time.unscaledDeltaTime * 0.8f);
            if (trail - now < 0.001f) { trail = now; holdUntil = 0f; }
            return trail;
        }

        private static void Bar(float x, float y, float width, float height, float k, Color color, float trail = -1f)
        {
            UiSkin.Bar(new Rect(x, y, width, height), k, color, height >= 18f ? 10 : 0, trail);
        }

        private static void Rect(float x, float y, float width, float height, Color color)
        {
            if (color == Panel && width > 30f && height > 20f)
            {
                UiSkin.Panel(new Rect(x, y, width, height), 0.86f);
                return;
            }
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static int CurrentDepth()
        {
            var d = DungeonDirector.Instance;
            return d != null ? Mathf.Max(0, d.Floor.Value.y) : 0;
        }
    }
}
