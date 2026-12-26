using System.Collections.Generic;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepbound.UI
{
    public class Dialogue : MonoBehaviour
    {
        public static Art.FolkIdle Aimed { get; private set; }
        public static bool Open { get; private set; }
        public static FolkId? Talking => Open && local != null ? local.who : (FolkId?)null;

        private static Dialogue local;
        private NetworkPlayer player;
        private PlayerLife life;
        private PlayerProgress progress;

        private enum Page { Main, Work }
        private FolkId who;
        private Page page;
        private string line;
        private int about;
        private uint thanked;
        private float openedAt;

        private FolkId? holding;
        private readonly List<(string label, System.Action act)> options = new List<(string, System.Action)>();

        public void Init(NetworkPlayer p)
        {
            player = p;
            life = GetComponent<PlayerLife>();
            progress = GetComponent<PlayerProgress>();
            if (p.IsOwner) local = this;
        }

        public static string NameOf(FolkId w) => w switch
        {
            FolkId.Silas => "Silas", FolkId.Hobb => "Hobb", FolkId.Aldric => "Brother Aldric", FolkId.Vey => "Mistress Vey",
            FolkId.Corwin => "Corwin", FolkId.Bones => "Mister Bones", FolkId.Brann => "Sergeant Brann", FolkId.Ysolde => "Ysolde",
            FolkId.Marta => "Marta", _ => "the peddler",
        };

        public static bool TryBegin()
        {
            if (local == null || Aimed == null || Open || !Aimed.Who.HasValue) return false;
            local.Begin(Aimed.Who.Value);
            return true;
        }

        public static void DebugBegin(FolkId w) { if (local != null) local.Begin(w); }
        public static void DebugClose() { if (local != null) local.Close(); }

        public static List<string> DebugOptions()
        {
            var l = new List<string>();
            if (local != null) { local.Build(); foreach (var o in local.options) l.Add(o.label); }
            return l;
        }
        public static void DebugChoose(int i) { if (local != null) { local.Build(); if (i >= 0 && i < local.options.Count) local.options[i].act(); } }
        public static string DebugLine => local != null ? local.line : null;

        private void Begin(FolkId w)
        {
            who = w;
            page = Page.Main;
            about = 0;
            openedAt = Time.time;
            line = FreshThanks(w) ?? CampChatter.GreetingFor(w) ?? "Yes?";
            Open = true;
            Hold(w);
            Art.Sfx.Play2D(Art.Sound.UiOpen, 0.6f);
        }

        // Each finished quest is thanked for once, the first time its giver is spoken to.
        private string FreshThanks(FolkId w)
        {
            uint owed = DungeonDirector.Instance != null ? DungeonDirector.Instance.QuestThanks.Value : 0u;
            thanked &= owed;
            foreach (var kind in new[] { Contract.Cargo, Contract.Mark })
            {
                uint bit = DungeonDirector.QuestBit(w, kind);
                if ((owed & ~thanked & bit) == 0) continue;
                thanked |= bit;
                return DialogueLines.Thanks(w, kind);
            }
            return null;
        }

        private void Close()
        {
            if (!Open) return;
            Open = false;
            Art.Sfx.Play2D(Art.Sound.UiClose, 0.6f);
        }

        private GameHud Hud => GetComponent<GameHud>();

        public static void HoldFor(FolkId w) { if (local != null) local.Hold(w); }

        private void Hold(FolkId w)
        {
            if (holding == w) return;
            Release();
            holding = w;
            progress?.TalkHoldRpc((byte)w, true);
        }

        private void Release()
        {
            if (holding == null) return;
            progress?.TalkHoldRpc((byte)holding.Value, false);
            holding = null;
        }

        private void Update()
        {
            if (player == null || !player.IsOwner) return;
            bool can = DungeonDirector.InLobby && life != null && !life.Downed.Value;
            Aimed = can && !Open && !OtherPanelOpen && !GameHud.MenuOpen ? FindAimed() : null;

            if (Aimed != null && World.CampStations.Aimed(player.AimOrigin, player.AimForward, out float sd) != null
                && sd < Vector3.Distance(player.AimOrigin, Vector3.Lerp(Aimed.transform.position, Aimed.HeadTop, 0.65f)))
                Aimed = null;

            if (holding != null && !Open && !GameHud.MenuOpen && !Wardrobe.Open) Release();
            if (!Open) return;
            if (!can || !FolkPlaces.InReach(who, transform.position, 1.2f)) { Close(); return; }
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { Close(); return; }
            if (Binds.Down(Bind.Use) && Time.time - openedAt > 0.25f) { Close(); return; }
            if (kb != null)
                for (int i = 0; i < 9; i++)
                    if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
                    {
                        Build();
                        if (i < options.Count) options[i].act();
                        break;
                    }
        }

        private static bool OtherPanelOpen => BlackjackTable.LocalOpen || PokerDiceTable.LocalSeated || CharacterSelect.Open || PauseMenu.Open || Wardrobe.Open || DevMenu.Open;

        private Art.FolkIdle FindAimed()
        {
            var eye = player.AimOrigin;
            var fwd = player.AimForward;
            Art.FolkIdle best = null;
            float bestAngle = float.MaxValue;
            foreach (var f in Art.FolkIdle.All)
            {
                if (f == null || !f.Who.HasValue || !DungeonDirector.GivesQuests(f.Who.Value)) continue;
                var feet = f.transform.position;
                var flat = feet - transform.position; flat.y = 0f;
                if (flat.magnitude > FolkPlaces.TalkRange(f.Who.Value)) continue;
                var chest = Vector3.Lerp(feet, f.HeadTop, 0.65f);
                float angle = Vector3.Angle(fwd, chest - eye);
                float limit = flat.magnitude < 1.6f ? 40f : 26f;
                if (angle > limit || angle >= bestAngle) continue;
                best = f; bestAngle = angle;
            }
            return best;
        }

        private void Build()
        {
            options.Clear();
            var d = DungeonDirector.Instance;
            if (page == Page.Work && d != null)
            {
                if (WorkOffer(d, out _)) options.Add(("I'll do it.", () =>
                {
                    progress.TakeQuestRpc((byte)who);
                    line = DialogueLines.Accept(who);
                    page = Page.Main;
                    Art.Sfx.Play2D(Art.Sound.PageTurn, 0.7f);
                }));
                options.Add(("Not now.", () => { page = Page.Main; line = "Suit yourself."; }));
                return;
            }
            options.Add((DialogueLines.TradeLabel(who), Trade));
            if (who == FolkId.Marta && TryGetComponent<Player.PlayerDebuffs>(out var drunk) && drunk.Drunk > 0)
                options.Add(("A glass of milk, please. (" + TavernKeep.MilkPrice + " gold, sobers you up)", () =>
                {
                    var keep = TavernKeep.Instance;
                    if (keep == null) { line = "The bar's shut, love."; return; }
                    if (progress.Gold.Value < TavernKeep.MilkPrice) { line = "Milk's " + TavernKeep.MilkPrice + " gold. Even milk, love."; return; }
                    keep.MilkRpc(player.NetworkObject);
                    line = "*Marta pours a glass of milk and pushes it over.* Drink up. The Deep wants you steady.";
                }));
            if (who == FolkId.Hobb && Anvil.Near(transform.position) != null) options.Add(("Work the forge.", () => { Close(); Hud?.OpenForge(); }));
            if (who == FolkId.Brann && progress.CanChangeClass && TryGetComponent<CharacterSelect>(out var select))
                options.Add(("Train me as another class.", () => { Close(); select.Show(); }));
            var craft = DialogueLines.CraftLabel(who);
            if (craft != null) options.Add((craft, () => { line = DialogueLines.Craft(who, player); }));
            options.Add(("Got any work?", () => { page = Page.Work; line = null; }));
            options.Add(("What's the news?", () => { line = CampChatter.NewsFor(who) ?? "Nothing worth the breath."; }));
            options.Add(("Tell me about yourself.", () =>
            {
                var lines = DialogueLines.About(who, d != null ? d.Favour(who) : 0);
                line = lines[about % lines.Length];
                about++;
            }));
            options.Add(("Farewell.", Close));
        }

        private void Trade()
        {
            var hud = Hud;
            switch (who)
            {
                case FolkId.Silas: Close(); hud?.OpenStall(Shop.Vendor.Merchant); break;
                case FolkId.Hobb: Close(); hud?.OpenStall(Shop.Vendor.Smith); break;
                case FolkId.Aldric: Close(); hud?.OpenStall(Shop.Vendor.Shrine); break;
                case FolkId.Corwin: Close(); hud?.OpenStall(Shop.Vendor.Carriage); break;
                case FolkId.Brann: Close(); hud?.OpenStall(Shop.Vendor.Yard); break;
                case FolkId.Ysolde: Close(); hud?.OpenRunes(); break;
                case FolkId.Vey: Close(); Wardrobe.RequestOpen(); break;
                case FolkId.Marta:
                    var keep = TavernKeep.Instance;
                    if (keep == null) { line = "The bar's shut, love."; break; }
                    var drink = player.GetComponent<Player.PlayerDebuffs>();
                    if (keep.IsCutOff(progress) || (drink != null && drink.Drunk >= Player.PlayerDebuffs.DrunkMax)) { keep.UseRpc(player.NetworkObject); line = "No more for you tonight, love. Water's free."; break; }
                    if (progress.Gold.Value < TavernKeep.MeadPrice) { line = "Mead's " + TavernKeep.MeadPrice + " gold, love. Come back with coin."; break; }
                    keep.UseRpc(player.NetworkObject);
                    line = "*Marta fills a horn and slides it over.* Mind the foam.";
                    break;
            }
        }

        private bool WorkOffer(DungeonDirector d, out string say)
        {
            int idx = d.QuestIndexFrom(who);
            if (idx >= 0)
            {
                var q = d.Quests[idx];
                say = q.Status == DungeonDirector.ContractStatus.Taken ? "It's waiting on the next floor. I'll be here."
                    : DungeonDirector.QuestTask(q);
                return false;
            }
            string why = d.CannotTakeQuest(who);
            if (why != null)
            {
                say = why.StartsWith("That was all") ? "That's all I have for you this visit. Come back after the next floor."
                    : why.StartsWith("Two") ? "Your hands are full with two quests. Come back after the next floor." : why;
                return false;
            }
            var offer = d.OfferOf(who);
            say = DialogueLines.Pitch(who, offer.Contract, offer.Special);
            return true;
        }

        private GUIStyle optStyle, nameStyle, bodyStyle, taskStyle;
        private static readonly GUIContent measure = new GUIContent();

        private static float Height(GUIStyle style, string text, float width)
        {
            measure.text = text;
            return style.CalcHeight(measure, width);
        }

        private void OnGUI()
        {
            useGUILayout = false;
            if (!Open || player == null || !player.IsOwner) return;
            useGUILayout = false;
            UiSkin.Apply();
            Build();
            float W = UiScale.W, H = UiScale.H;
            optStyle ??= new GUIStyle(UiSkin.Button) { alignment = TextAnchor.MiddleLeft, fontSize = 16, padding = new RectOffset(14, 10, 4, 4) };
            nameStyle ??= new GUIStyle(UiSkin.Heading) { fontSize = 20 };
            bodyStyle ??= new GUIStyle(UiSkin.Body) { fontSize = 16 };
            taskStyle ??= new GUIStyle(UiSkin.Body) { fontSize = 14 };

            var d = DungeonDirector.Instance;
            string say = line;
            string task = null, reward = null;
            if (page == Page.Work && d != null)
            {
                bool offer = WorkOffer(d, out var w);
                say = w;
                if (offer)
                {
                    var q = d.OfferOf(who);
                    task = DungeonDirector.QuestName(q).ToUpperInvariant() + (q.Special ? "  ★" : "") + "\n" + DungeonDirector.QuestTask(q) + " It is marked on the next floor's map.";
                    reward = "Reward: " + DungeonDirector.QuestReward(q) + "  +  " + NameOf(who) + "'s favour";
                }
            }

            float pw = Mathf.Min(580f, W * 0.46f);
            float textH = Height(bodyStyle, say ?? "", pw - 40f);
            var taskBold = UiSkin.Derive(taskStyle, new Color(0.95f, 0.9f, 0.8f), fontStyle: FontStyle.Bold, slot: 156);
            var rewardGold = UiSkin.Derive(taskStyle, UiSkin.Gold, slot: 157);
            float taskH = task != null ? Height(taskBold, task, pw - 40f) : 0f;
            float rewardH = reward != null ? Height(rewardGold, reward, pw - 40f) : 0f;
            float extra = (task != null ? taskH + 6f : 0f) + (reward != null ? rewardH + 4f : 0f);
            float ph = 54f + textH + extra + 14f + options.Count * 34f + 14f;

            var r = new Rect(W - pw - 36f, Mathf.Max(70f, H - ph - Mathf.Max(150f, H * 0.2f)), pw, ph);
            UiSkin.Panel(r, 0.95f);

            var fig = Art.FolkIdle.Of(who);
            string title = (fig != null ? fig.DisplayName : NameOf(who)) + (fig != null && !string.IsNullOrEmpty(fig.Trade) ? "   ·   " + fig.Trade : "");
            GUI.Label(new Rect(r.x + 20, r.y + 10, pw - 200, 30), title, nameStyle);
            if (d != null)
            {
                int fav = d.Favour(who);
                string pips = "";
                for (int i = 0; i < DungeonDirector.MaxFavourDiscount; i++) pips += i < fav ? "●" : "○";
                GUI.Label(new Rect(r.xMax - 200, r.y + 14, 180, 24), "FAVOUR  " + pips, UiSkin.Derive(UiSkin.Small, UiSkin.Gold, fontSize: 13, align: TextAnchor.MiddleRight));
            }
            float y = r.y + 46f;
            GUI.Label(new Rect(r.x + 20, y, pw - 40, textH), say ?? "", bodyStyle);
            y += textH + 6f;
            if (task != null) { GUI.Label(new Rect(r.x + 20, y, pw - 40, taskH), task, taskBold); y += taskH + 6f; }
            if (reward != null) { GUI.Label(new Rect(r.x + 20, y, pw - 40, rewardH), reward, rewardGold); y += rewardH + 4f; }
            y += 8f;
            for (int i = 0; i < options.Count; i++)
            {
                if (GUI.Button(new Rect(r.x + 20, y, pw - 40, 30), (i + 1) + ".   " + options[i].label, optStyle))
                {
                    options[i].act();
                    break;
                }
                y += 34f;
            }
        }

        private void OnDisable()
        {
            if (local == this) { Open = false; Aimed = null; }
            if (player != null && player.IsOwner && player.IsSpawned) Release();
        }
    }
}
