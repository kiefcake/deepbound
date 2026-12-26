using Deepbound.Art;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Deepbound.UI
{
    public class Wardrobe : MonoBehaviour
    {
        public static bool Open { get; private set; }
        public const float Range = 3.2f;

        private NetworkPlayer player;
        private PlayerProgress progress;
        private PlayerLife life;
        private GameObject mannequin;
        private int mannequinDye = -1, mannequinHeraldry = -1, mannequinPattern = -1, mannequinRegalia = -1, mannequinTrinket = -1, previewIndex = -1;
        private Classes.ClassId mannequinClass;
        private Cosmetics.Kind tab = Cosmetics.Kind.Cloak;
        private Vector2 scroll;
        private string flash;
        private float flashUntil, nextMote, spin, spinTarget = 200f;
        private bool wasOpen;
        private int filter;

        private static readonly Vector3 StageAt = new Vector3(0f, -1300f, 0f);
        private GameObject stage;
        private Transform turntable;
        private Camera stageCam;
        private RenderTexture portrait;
        private int portraitDye = -1, portraitHeraldry = -1, portraitPattern = -1, portraitRegalia = -1, portraitTrinket = -1;
        private Classes.ClassId portraitClass = (Classes.ClassId)255;

        public void Init(NetworkPlayer owner)
        {
            player = owner;
            progress = owner.GetComponent<PlayerProgress>();
            life = owner.GetComponent<PlayerLife>();
        }

        private void OnDestroy()
        {
            Open = false;
            if (mannequin != null) Destroy(mannequin);
            if (stage != null) Destroy(stage);
            if (portrait != null) portrait.Release();
        }

        public void DebugOpen(bool open) => Open = open;
        private static bool requested;

        public static void RequestOpen() => requested = true;
        public void DebugTab(Cosmetics.Kind kind) => SwitchTab(kind);

        private bool Near => DungeonDirector.InLobby && life != null && !life.Downed.Value &&
                             FolkPlaces.InReach(FolkId.Vey, player.transform.position, 1f);

        private int WornNow(Cosmetics.Kind kind) => player.CosmeticSlot(kind).Value;

        private static readonly string[] SlotNames = { "Cloak", "Aura", "Heraldry", "Pattern", "Glow", "Title", "Pet", "Regalia", "Trinket" };
        private static readonly string[] TabNames = { "CLOAKS", "AURAS", "HERALDRY", "PATTERNS", "GLOWS", "TITLES", "PETS", "REGALIA", "TRINKETS" };

        public static bool LabelsCoverEveryKind
        {
            get
            {
                int kinds = System.Enum.GetValues(typeof(Cosmetics.Kind)).Length;
                return SlotNames.Length == kinds && TabNames.Length == kinds && TabOrder.Length == kinds;
            }
        }

        private static readonly Cosmetics.Kind[] TabOrder = { Cosmetics.Kind.Cloak, Cosmetics.Kind.Pattern, Cosmetics.Kind.Heraldry, Cosmetics.Kind.Trinket, Cosmetics.Kind.Aura, Cosmetics.Kind.WeaponGlow, Cosmetics.Kind.Title, Cosmetics.Kind.Pet, Cosmetics.Kind.Regalia };

        private void Update()
        {
            if (player == null) return;
            var keyboard = Keyboard.current;
            bool near = Near;

            if (requested) { requested = false; if (near && !CharacterSelect.Open && !PauseMenu.Open) Open = true; }
            else if (keyboard != null && Open && Binds.Down(Bind.Interact)) Open = false;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Open = false;
            if (keyboard != null && Open && keyboard.tabKey.wasPressedThisFrame) SwitchTab(TabOrder[(System.Array.IndexOf(TabOrder, tab) + 1) % TabOrder.Length]);
            if (!near) Open = false;
            if (!Open) previewIndex = -1;
            if (Open != wasOpen)
            {
                wasOpen = Open;

                if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                {
                    if (Open) urp.renderScale = 1f;
                    else Settings.ApplyGraphics();
                }
            }
            UpdateMannequin();
            UpdatePortrait();
        }

        private void SwitchTab(Cosmetics.Kind to)
        {
            tab = to;
            scroll = Vector2.zero;
            previewIndex = -1;
        }

        private (int dye, int heraldry, int aura, int pattern, int regalia, int trinket) Shown()
        {
            bool previewing = previewIndex >= 0;
            int dye = previewing && tab == Cosmetics.Kind.Cloak ? previewIndex : player.CloakDye.Value;
            int heraldry = previewing && tab == Cosmetics.Kind.Heraldry ? previewIndex : player.Heraldry.Value;
            int aura = previewing && tab == Cosmetics.Kind.Aura ? previewIndex : player.Aura.Value;
            int pattern = previewing && tab == Cosmetics.Kind.Pattern ? previewIndex : player.Pattern.Value;
            int regalia = previewing && tab == Cosmetics.Kind.Regalia ? previewIndex : player.RegaliaCos.Value;
            int trinket = previewing && tab == Cosmetics.Kind.Trinket ? previewIndex : player.TrinketCos.Value;
            return (dye, heraldry, aura, pattern, regalia, trinket);
        }

        private Color DressFor(int heraldry) => Cosmetics.HeraldryColor(heraldry) ?? player.SlotColor;

        private void UpdateMannequin()
        {
            if (!DungeonDirector.InLobby)
            {
                if (mannequin != null) Destroy(mannequin);
                mannequin = null;
                mannequinDye = -1;
                return;
            }
            if (mannequin != null) mannequin.transform.Rotate(0f, 30f * Time.deltaTime, 0f);
            var (dye, heraldry, aura, pattern, regalia, trinket) = Shown();
            var auraColor = Cosmetics.AuraColor(aura);
            if (mannequin != null && auraColor.HasValue && Time.time >= nextMote)
            {
                nextMote = Time.time + 0.09f;
                Vfx.Mote(Lobby.MannequinSpot + Vector3.up * 0.1f, auraColor.Value);
                if (turntable != null && Open) Vfx.Mote(turntable.position + Vector3.up * 0.1f, auraColor.Value);
            }

            var cls = progress.ClassId.Value;
            if (mannequin != null && dye == mannequinDye && heraldry == mannequinHeraldry && pattern == mannequinPattern && regalia == mannequinRegalia && trinket == mannequinTrinket && cls == mannequinClass) return;
            Quaternion? old = mannequin != null ? mannequin.transform.rotation : (Quaternion?)null;
            if (mannequin != null) Destroy(mannequin);
            mannequin = new GameObject("TailorMannequin");
            mannequin.transform.SetPositionAndRotation(Lobby.MannequinSpot, old ?? Quaternion.LookRotation(Lobby.TailorFacing));
            MeshKit.MergeRig(NetworkPlayer.BuildBody(cls, mannequin.transform, DressFor(heraldry), dye, pattern, regalia, trinket));
            mannequinPattern = pattern;
            mannequinRegalia = regalia;
            mannequinTrinket = trinket;
            mannequinDye = dye;
            mannequinHeraldry = heraldry;
            mannequinClass = cls;
        }

        private void BuildStage()
        {
            stage = new GameObject("WardrobeStage");
            var b = new MeshKit.Batcher();
            b.AddBox(StageAt + Vector3.down * 0.2f, new Vector3(8f, 0.4f, 8f), Mat.Flagstone);
            b.Add(MeshKit.Cylinder(1.1f, 1.2f, 0.25f, 16), Mat.Wood, Matrix4x4.Translate(StageAt));
            b.AddBox(StageAt + new Vector3(0f, 3f, 2.6f), new Vector3(8f, 6f, 0.5f), Mat.StoneWall);
            b.Build(stage.transform, "WardrobeFloor", collide: false);

            var curtain = MeshKit.Part(stage.transform, "Curtain", MeshKit.Box(new Vector3(3.6f, 4f, 0.05f)), Mat.Cloth, StageAt + new Vector3(0f, 2f, 2.3f));
            ArtLibrary.Tint(curtain.GetComponent<Renderer>(), new Color(0.35f, 0.06f, 0.08f));
            turntable = new GameObject("Turntable").transform;
            turntable.SetParent(stage.transform, false);
            turntable.position = StageAt + Vector3.up * 0.25f;
            void Light(Vector3 at, Color c, float i)
            {
                var l = new GameObject("WardrobeLight").AddComponent<Light>();
                l.transform.SetParent(stage.transform, false);
                l.transform.position = at;
                l.type = LightType.Point;
                l.color = c;
                l.range = 8f;
                l.intensity = i;
            }
            Light(StageAt + new Vector3(-2f, 3f, -2.5f), new Color(1f, 0.75f, 0.5f), 9f);
            Light(StageAt + new Vector3(2.2f, 2.5f, 1.5f), new Color(0.5f, 0.6f, 1f), 6f);
            Light(StageAt + new Vector3(1.5f, 1.4f, -2.2f), new Color(1f, 0.88f, 0.75f), 3f);
            portrait = new RenderTexture(420, 560, 24) { name = "WardrobePortrait" };
            stageCam = new GameObject("WardrobeCam").AddComponent<Camera>();
            stageCam.transform.SetParent(stage.transform, false);
            stageCam.transform.SetPositionAndRotation(StageAt + new Vector3(0f, 1.15f, -4.1f), Quaternion.Euler(2f, 0f, 0f));
            stageCam.fieldOfView = 34f;
            stageCam.targetTexture = portrait;
            stageCam.clearFlags = CameraClearFlags.SolidColor;
            stageCam.backgroundColor = new Color(0.03f, 0.03f, 0.04f);
            stageCam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        }

        private void UpdatePortrait()
        {
            if (!Open)
            {
                if (stage != null && stage.activeSelf) stage.SetActive(false);
                return;
            }
            if (stage == null) BuildStage();
            if (!stage.activeSelf) stage.SetActive(true);
            var (dye, heraldry, _, pattern, regalia, trinket) = Shown();
            var cls = progress.ClassId.Value;
            if (dye != portraitDye || heraldry != portraitHeraldry || pattern != portraitPattern || regalia != portraitRegalia || trinket != portraitTrinket || cls != portraitClass)
            {
                if (pattern != portraitPattern && portraitPattern >= 0 && tab == Cosmetics.Kind.Pattern) spinTarget = TurnTo(20f);
                if (trinket != portraitTrinket && trinket > 0 && tab == Cosmetics.Kind.Trinket) spinTarget = TurnTo(TrinketArt.OnBack(trinket) ? 20f : 200f);
                portraitPattern = pattern;
                portraitRegalia = regalia;
                portraitTrinket = trinket;
                foreach (Transform c in turntable) Destroy(c.gameObject);
                MeshKit.MergeRig(NetworkPlayer.BuildBody(cls, turntable, DressFor(heraldry), dye, pattern, regalia, trinket));
                portraitDye = dye;
                portraitHeraldry = heraldry;
                portraitClass = cls;
            }

            spinTarget += 22f * Time.deltaTime;
            spin = Mathf.LerpAngle(spin, spinTarget, 1f - Mathf.Exp(-Time.deltaTime * 4f));
            turntable.rotation = Quaternion.Euler(0f, spin, 0f);
        }

        private float TurnTo(float facing) => Mathf.Round((spinTarget - facing) / 360f) * 360f + facing;

        private void OnGUI()
        {
            UiTimer.Begin();
            OnGUIBody();
            UiTimer.Mark("Wardrobe");
        }

        private void OnGUIBody()
        {
            useGUILayout = false;
            if (player == null || !DungeonDirector.InLobby) return;
            UiSkin.Apply();
            float w = UiScale.W, h = UiScale.H;
            if (!Open) return;

            GUI.depth = -3;
            var items = Cosmetics.Of(tab);
            int longest = Mathf.Max(Mathf.Max(Cosmetics.Dyes.Length, Cosmetics.Patterns.Length), Mathf.Max(Cosmetics.Auras.Length, Cosmetics.Heraldries.Length));
            int tabRows = TabOrder.Length > 6 ? 2 : 1, perRow = (TabOrder.Length + tabRows - 1) / tabRows;
            float tabsH = tabRows * 36f, pw = 560f, rowH = 46f, ph = Mathf.Min(h - 80f, 150f + tabsH + longest * rowH);
            float portraitW = Mathf.Min(360f, w - pw - 90f), total = pw + 20f + portraitW;
            var panel = new Rect(w / 2f - total / 2f + portraitW + 20f, h / 2f - ph / 2f, pw, ph);
            var shot = new Rect(w / 2f - total / 2f, panel.y, portraitW, ph);

            UiSkin.Panel(shot, 0.95f);

            float wornH = TabOrder.Length * 17f + 30f;
            var pic = new Rect(shot.x + 10, shot.y + 10, shot.width - 20, shot.height - 64 - wornH - 26f);
            if (portrait != null) GUI.DrawTexture(pic, portrait, ScaleMode.ScaleAndCrop);
            {
                var allItems = Cosmetics.Of(tab);
                int show = previewIndex >= 0 && previewIndex < allItems.Length ? previewIndex : WornNow(tab);
                string cap = (previewIndex >= 0 ? "PREVIEW  " : "WEARING  ") + allItems[Mathf.Clamp(show, 0, allItems.Length - 1)].Name;
                GUI.Label(new Rect(pic.x, pic.yMax + 4, pic.width, 20), cap, UiSkin.Derive(UiSkin.Small, previewIndex >= 0 ? new Color(0.75f, 0.85f, 1f) : UiSkin.Gold, fontSize: 14, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
                float wy = pic.yMax + 30f;
                UiSkin.Rect(new Rect(pic.x, wy - 4, pic.width, 1), new Color(1f, 1f, 1f, 0.12f));
                GUI.Label(new Rect(pic.x, wy, pic.width, 18), "YOU ARE WEARING", UiSkin.Derive(UiSkin.Small, new Color(1f, 1f, 1f, 0.5f), fontSize: 11, fontStyle: FontStyle.Bold));
                wy += 20f;
                foreach (var k in TabOrder)
                {
                    var list = Cosmetics.Of(k);
                    int wi = Mathf.Clamp(WornNow(k), 0, list.Length - 1);
                    var ls = UiSkin.Derive(UiSkin.Small, UiSkin.Small.normal.textColor, fontSize: 12, wrap: false);
                    GUI.Label(new Rect(pic.x, wy, 70, 17), SlotNames[(int)k], ls);
                    var vs = UiSkin.Derive(UiSkin.Small, wi == 0 ? new Color(1f, 1f, 1f, 0.35f) : k == tab ? UiSkin.Gold : new Color(0.92f, 0.9f, 0.86f), fontSize: 12, wrap: false);
                    GUI.Label(new Rect(pic.x + 72, wy, pic.width - 72, 17), UiSkin.Fit(wi == 0 ? "-" : list[wi].Name, vs, pic.width - 72), vs);
                    wy += 17f;
                }
            }
            if (GUI.Button(new Rect(shot.x + 10, shot.yMax - 46, shot.width / 2f - 15, 34), "Front", UiSkin.Button)) spinTarget = TurnTo(200f);
            if (GUI.Button(new Rect(shot.x + shot.width / 2f + 5, shot.yMax - 46, shot.width / 2f - 15, 34), "Back", UiSkin.Button)) spinTarget = TurnTo(20f);

            UiSkin.Panel(panel, 0.95f);
            UiSkin.Shadowed(new Rect(panel.x, panel.y + 10, pw, 40), "Mistress Vey, Tailor", UiSkin.Derive(UiSkin.Title, UiSkin.Title.normal.textColor, fontSize: 28));
            GUI.Label(new Rect(panel.x, panel.y + 50, pw, 22), Cosmetics.AllFree ? "EVERYTHING IS UNLOCKED  ·  pick and wear" : "RENOWN  " + Cosmetics.Renown + "      ·      earned at the end of every run",
                UiSkin.Derive(UiSkin.Small, UiSkin.Gold, fontSize: 14, align: TextAnchor.MiddleCenter));

            float tabW = Mathf.Min(112f, (pw - 20f) / perRow - 6f);
            for (int t = 0; t < TabOrder.Length; t++)
            {
                var k = TabOrder[t];
                int row = t / perRow, col = t % perRow, inRow = Mathf.Min(perRow, TabOrder.Length - row * perRow);
                var r = new Rect(panel.x + pw / 2f - inRow * (tabW + 6f) / 2f + col * (tabW + 6f) + 3f, panel.y + 76 + row * 36f, tabW, 30);
                bool on = tab == k;
                if (GUI.Button(r, TabNames[(int)k], UiSkin.Derive(UiSkin.Button, on ? UiSkin.Gold : new Color(0.7f, 0.67f, 0.62f), fontSize: TabOrder.Length > 4 ? 13 : UiSkin.Button.fontSize, fontStyle: on ? FontStyle.Bold : FontStyle.Normal)) && !on) SwitchTab(k);
            }
            float top = panel.y + 76 + tabsH - 4f;
            string blurb = tab == Cosmetics.Kind.Cloak ? "The cloak on your back, and its trim." : tab == Cosmetics.Kind.Pattern ? "Bones sewn on the back of your cloak, in any dye."
                : tab == Cosmetics.Kind.Heraldry ? "Your colours: tabard, plume, sash, hat band - on every class."
                : tab == Cosmetics.Kind.WeaponGlow ? "A burning edge on your weapon, and the colour of your swings."
                : tab == Cosmetics.Kind.Title ? "Worn under your name, for the party and the Hall to see."
                : tab == Cosmetics.Kind.Regalia ? "Earned, not bought: finish a full descent as a class to unlock its regalia."
                : tab == Cosmetics.Kind.Trinket ? "A keepsake worn at the belt, across the back, on the shoulder or at the chest."
                : tab == Cosmetics.Kind.Pet ? "A companion at your heel: fetches gold and embers, finds hidden plates, and each kind has a trick of its own." : "Motes that drift up around you.";
            GUI.Label(new Rect(panel.x + 12, top, pw - 24, 20), UiSkin.Fit(blurb, UiSkin.Small, pw - 24), UiSkin.Derive(UiSkin.Small, UiSkin.Small.normal.textColor, align: TextAnchor.MiddleCenter));
            int ownedN = 0;
            for (int i = 1; i < items.Length; i++) if (Cosmetics.Owns(tab, i)) ownedN++;
            GUI.Label(new Rect(panel.x + 16, top + 22, 200, 20), "Owned " + ownedN + " of " + (items.Length - 1), UiSkin.Derive(UiSkin.Small, UiSkin.Gold, fontSize: 12));
            string[] filters = { "Show: all", "Show: owned", "Show: can buy" };
            if (GUI.Button(new Rect(panel.xMax - 146, top + 20, 130, 22), filters[filter], UiSkin.Derive(UiSkin.Button, UiSkin.Button.normal.textColor, fontSize: 12))) { filter = (filter + 1) % 3; scroll = Vector2.zero; }

            var shown = new System.Collections.Generic.List<int>();
            for (int i = 0; i < items.Length; i++)
            {
                bool own = Cosmetics.Owns(tab, i);
                if (tab == Cosmetics.Kind.Regalia && i > 0 && items[i].ForClass != progress.ClassId.Value) continue;
                if (filter == 1 && !own) continue;
                if (filter == 2 && (own || items[i].NeedsFeat.HasValue || items[i].Merch || !Cosmetics.Unlocked(tab, i) || Cosmetics.Renown < items[i].Cost)) continue;
                shown.Add(i);
            }
            var view = new Rect(panel.x + 16, top + 48, pw - 32, panel.yMax - top - 90);
            var content = new Rect(0, 0, view.width - 20, Mathf.Max(1, shown.Count) * rowH);
            int hovered = -1;
            scroll = GUI.BeginScrollView(view, scroll, content);
            if (shown.Count == 0) GUI.Label(new Rect(0, 8, content.width, 22), filter == 1 ? "Nothing owned here yet." : "Nothing you can buy right now.", UiSkin.Derive(UiSkin.Small, UiSkin.Small.normal.textColor, align: TextAnchor.MiddleCenter));
            for (int si = 0; si < shown.Count; si++)
            {
                int i = shown[si];
                var row = new Rect(0, si * rowH, content.width, rowH - 6);
                bool wearing = WornNow(tab) == i;
                bool secret = Cosmetics.Hidden(tab, i);
                if (!secret && row.Contains(Event.current.mousePosition)) hovered = i;
                UiSkin.Rect(row, wearing ? new Color(0.92f, 0.74f, 0.36f, 0.16f) : new Color(1f, 1f, 1f, hovered == i ? 0.07f : 0.03f));

                var item = items[i];
                if (secret)
                {
                    UiSkin.Rect(new Rect(row.x + 8, row.y + 6, 38, 28), Color.black);
                    UiSkin.Rect(new Rect(row.x + 52, row.y + 4, row.width - 60, row.height - 8), new Color(0f, 0f, 0f, 0.55f));
                    GUI.Label(new Rect(row.x + 58, row.y + 4, 260, 32), "???", UiSkin.Derive(UiSkin.Body, new Color(0.38f, 0.36f, 0.34f), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleLeft));
                    continue;
                }
                if (tab == Cosmetics.Kind.Cloak)
                {
                    var cloak = i == 0 ? player.SlotColor * 0.6f : item.Cloak;
                    cloak.a = 1f;
                    UiSkin.Rect(new Rect(row.x + 8, row.y + 6, 38, 28), cloak);
                    if (i > 0) UiSkin.Rect(new Rect(row.x + 8, row.y + 28, 38, 6), item.Trim);
                }
                else if (tab == Cosmetics.Kind.Pattern)
                    DrawPatternIcon(new Rect(row.x + 8, row.y + 4, 38, 32), item, i);
                else if (tab == Cosmetics.Kind.Heraldry)
                {
                    var col = i == 0 ? player.SlotColor : item.Cloak;
                    col.a = 1f;
                    UiSkin.Rect(new Rect(row.x + 12, row.y + 5, 30, 24), col);
                    UiSkin.Rect(new Rect(row.x + 18, row.y + 29, 18, 5), col);
                    UiSkin.Rect(new Rect(row.x + 12, row.y + 15, 30, 3), UiSkin.Gold);
                }
                else if (tab == Cosmetics.Kind.WeaponGlow)
                {
                    UiSkin.Rect(new Rect(row.x + 8, row.y + 6, 38, 28), new Color(0.03f, 0.03f, 0.04f));
                    UiSkin.Rect(new Rect(row.x + 25, row.y + 9, 4, 20), new Color(0.75f, 0.75f, 0.78f));
                    UiSkin.Rect(new Rect(row.x + 20, row.y + 27, 14, 3), new Color(0.6f, 0.45f, 0.25f));
                    if (i > 0) UiSkin.Rect(new Rect(row.x + 29, row.y + 9, 2, 18), item.Cloak);
                }
                else if (tab == Cosmetics.Kind.Pet)
                {
                    UiSkin.Rect(new Rect(row.x + 8, row.y + 6, 38, 28), new Color(0.03f, 0.03f, 0.04f));
                    if (i > 0)
                    {
                        UiSkin.Rect(new Rect(row.x + 14, row.y + 16, 18, 8), item.Cloak);
                        UiSkin.Rect(new Rect(row.x + 30, row.y + 12, 8, 7), item.Cloak);
                        UiSkin.Rect(new Rect(row.x + 16, row.y + 24, 3, 6), item.Cloak);
                        UiSkin.Rect(new Rect(row.x + 27, row.y + 24, 3, 6), item.Cloak);
                    }
                }
                else if (tab == Cosmetics.Kind.Trinket)
                    DrawTrinketIcon(new Rect(row.x + 8, row.y + 6, 38, 28), item, i);
                else if (tab == Cosmetics.Kind.Title)
                {
                    UiSkin.Rect(new Rect(row.x + 8, row.y + 6, 38, 28), new Color(0.03f, 0.03f, 0.04f));
                    GUI.Label(new Rect(row.x + 8, row.y + 6, 38, 28), "T", UiSkin.Derive(UiSkin.Body, UiSkin.Gold, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
                }
                else
                {
                    UiSkin.Rect(new Rect(row.x + 8, row.y + 6, 38, 28), new Color(0.03f, 0.03f, 0.04f));
                    if (i > 0)
                        for (int m = 0; m < 6; m++)
                            UiSkin.Rect(new Rect(row.x + 12 + (m * 11) % 30, row.y + 9 + (m * 7) % 20, 4, 4), item.Cloak);
                }

                GUI.Label(new Rect(row.x + 58, row.y + 4, 260, 22), item.Name, UiSkin.Derive(UiSkin.Body, UiSkin.Body.normal.textColor, fontStyle: FontStyle.Bold));
                bool owns = Cosmetics.Owns(tab, i), unlocked = Cosmetics.Unlocked(tab, i);
                string sub = i == 0 ? (tab == Cosmetics.Kind.Cloak ? "Each class's own colours" : tab == Cosmetics.Kind.Heraldry ? "Your party colour" : tab == Cosmetics.Kind.Pattern ? "No pattern" : tab == Cosmetics.Kind.Pet ? "No companion" : tab == Cosmetics.Kind.Trinket ? "No trinket" : "Nothing about you") : owns ? (item.NeedsFeat is Progression.Feats.Feat earnedBy ? Progression.Feats.Describe(earnedBy) : Cosmetics.AllFree ? "Free" : "Owned")
                    : item.Merch ? "Sold at the Tally Goods stall, " + item.Gold + " gold" : !unlocked ? (tab == Cosmetics.Kind.Regalia ? "Finish a full descent as a " + Classes.ClassDefinition.For(item.ForClass ?? Classes.ClassId.Knight).Name + " to unlock" : "Fell " + BossName(item.NeedsBoss) + " to unlock") : tab == Cosmetics.Kind.Regalia ? "Unlocked"  : item.Cost + " Renown";
                if (tab == Cosmetics.Kind.Pet && i > 0) sub = Player.PetPerks.Short((Player.PetCompanion.Kind)i) + "   ·   " + sub;
                GUI.Label(new Rect(row.x + 58, row.y + 22, row.width - 58 - 124, 18), sub, UiSkin.Derive(UiSkin.Small, !unlocked ? new Color(0.7f, 0.45f, 0.4f) : UiSkin.Small.normal.textColor));

                var button = new Rect(row.xMax - 118, row.y + 6, 108, 28);
                if (wearing) GUI.Label(button, "WEARING", UiSkin.Derive(UiSkin.Small, UiSkin.Gold, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
                else if (owns)
                {
                    if (GUI.Button(button, "Wear", UiSkin.Button)) Wear(tab, i);
                }
                else if (unlocked && !item.Merch)
                {
                    GUI.enabled = Cosmetics.Renown >= item.Cost;
                    if (GUI.Button(button, "Buy", UiSkin.Button) && Cosmetics.Buy(tab, i))
                    {
                        Wear(tab, i);
                        Say("Bought " + item.Name);
                    }
                    GUI.enabled = true;
                }
            }
            GUI.EndScrollView();
            if (Event.current.type == EventType.Repaint) previewIndex = hovered;

            if (Time.time < flashUntil)
                GUI.Label(new Rect(panel.x, panel.yMax - 40, pw, 20), flash, UiSkin.Derive(UiSkin.Small, UiSkin.Gold, fontSize: 14, align: TextAnchor.MiddleCenter));
            else
                GUI.Label(new Rect(panel.x, panel.yMax - 40, pw, 20), "F or Esc to close", UiSkin.Derive(UiSkin.Small, UiSkin.Small.normal.textColor, align: TextAnchor.MiddleCenter));
        }

        private void DrawPatternIcon(Rect r, Cosmetics.Item item, int i)
        {
            var dyeItem = Cosmetics.Get(player.CloakDye.Value);
            var cloth = dyeItem.HasValue ? dyeItem.Value.Cloak : player.SlotColor * 0.6f;
            cloth.a = 1f;
            UiSkin.Rect(r, cloth);
            if (i == 0) return;
            var c = item.Cloak; c.a = 1f;
            var k = item.Trim; k.a = 1f;
            float cx = r.center.x, cy = r.center.y;
            void Skull(float x, float y, float s)
            {
                UiSkin.Rect(new Rect(x - 7 * s, y - 7 * s, 14 * s, 10 * s), c);
                UiSkin.Rect(new Rect(x - 5 * s, y + 3 * s, 10 * s, 4 * s), c);
                UiSkin.Rect(new Rect(x - 5 * s, y - 4 * s, 4 * s, 4 * s), k);
                UiSkin.Rect(new Rect(x + 1 * s, y - 4 * s, 4 * s, 4 * s), k);
            }
            switch (item.Motif)
            {
                case Cosmetics.Motif.Skull: Skull(cx, cy, 1.4f); break;
                case Cosmetics.Motif.Crossbones:
                    UiSkin.Rect(new Rect(cx - 13, cy + 7, 26, 3), c);
                    UiSkin.Rect(new Rect(cx - 13, cy + 11, 26, 3), c);
                    Skull(cx, cy - 2, 1.1f);
                    break;
                case Cosmetics.Motif.BonePrint:
                    for (int m = 0; m < 6; m++)
                        UiSkin.Rect(new Rect(r.x + 4 + (m % 3) * 11, r.y + 6 + (m / 3) * 13 + (m % 2) * 3, 8, 3), c);
                    break;
                case Cosmetics.Motif.Ribcage:
                    UiSkin.Rect(new Rect(cx - 1.5f, r.y + 4, 3, 24), c);
                    for (int m = 0; m < 4; m++) UiSkin.Rect(new Rect(cx - 12 + m, r.y + 7 + m * 5, 24 - m * 2, 2), c);
                    break;
                case Cosmetics.Motif.SkullHem:
                    for (int m = 0; m < 3; m++) Skull(r.x + 7 + m * 12, r.yMax - 8, 0.6f);
                    break;
                case Cosmetics.Motif.Moth:
                    UiSkin.Rect(new Rect(cx - 15, cy - 8, 13, 9), c); UiSkin.Rect(new Rect(cx + 2, cy - 8, 13, 9), c);
                    UiSkin.Rect(new Rect(cx - 11, cy + 2, 9, 7), c); UiSkin.Rect(new Rect(cx + 2, cy + 2, 9, 7), c);
                    UiSkin.Rect(new Rect(cx - 10, cy - 5, 3, 3), k); UiSkin.Rect(new Rect(cx + 7, cy - 5, 3, 3), k);
                    UiSkin.Rect(new Rect(cx - 1.5f, cy - 9, 3, 18), k);
                    break;
                case Cosmetics.Motif.Raven:
                    UiSkin.Rect(new Rect(cx - 6, cy - 4, 12, 9), c);
                    UiSkin.Rect(new Rect(cx + 3, cy - 9, 7, 6), c);
                    UiSkin.Rect(new Rect(cx + 10, cy - 7, 5, 2), k);
                    UiSkin.Rect(new Rect(cx - 16, cy - 10, 12, 4), c); UiSkin.Rect(new Rect(cx - 13, cy - 6, 8, 3), c);
                    UiSkin.Rect(new Rect(cx - 9, cy + 5, 6, 5), c);
                    break;
                case Cosmetics.Motif.Eye:
                    UiSkin.Rect(new Rect(cx - 14, cy - 4, 28, 8), c);
                    UiSkin.Rect(new Rect(cx - 9, cy - 7, 18, 14), c);
                    UiSkin.Rect(new Rect(cx - 5, cy - 5, 10, 10), k);
                    UiSkin.Rect(new Rect(cx - 1.5f, cy - 4, 3, 8), c);
                    break;
                case Cosmetics.Motif.CrownedSkull:
                    UiSkin.Rect(new Rect(cx - 9, cy - 10, 18, 3), c);
                    for (int m = 0; m < 3; m++) UiSkin.Rect(new Rect(cx - 9 + m * 7.5f, cy - 14, 3, 4), c);
                    Skull(cx, cy + 3, 1.1f);
                    break;
            }
        }

        private static void DrawTrinketIcon(Rect r, Cosmetics.Item item, int i)
        {
            UiSkin.Rect(r, new Color(0.03f, 0.03f, 0.04f));
            if (i == 0) return;
            var c = item.Cloak; c.a = 1f;
            var k = item.Trim; k.a = 1f;
            float cx = r.center.x, cy = r.center.y;
            switch (TrinketArt.SlotOf(i))
            {
                case TrinketArt.Slot.Belt:
                    UiSkin.Rect(new Rect(r.x + 3, r.y + 5, r.width - 6, 3), new Color(0.3f, 0.2f, 0.13f));
                    UiSkin.Rect(new Rect(cx - 1, r.y + 8, 2, 5), k);
                    UiSkin.Rect(new Rect(cx - 7, r.y + 13, 14, 12), c);
                    UiSkin.Rect(new Rect(cx - 4, r.y + 16, 8, 5), k);
                    break;
                case TrinketArt.Slot.Back:
                    UiSkin.Rect(new Rect(cx - 1.5f, r.y + 2, 3, r.height - 4), new Color(0.35f, 0.25f, 0.17f));
                    UiSkin.Rect(new Rect(cx + 1.5f, r.y + 4, 13, 11), c);
                    UiSkin.Rect(new Rect(cx + 1.5f, r.y + 4, 13, 2), k);
                    UiSkin.Rect(new Rect(cx - 4, r.y + 1, 8, 3), k);
                    break;
                case TrinketArt.Slot.Shoulder:
                    UiSkin.Rect(new Rect(cx - 12, cy - 2, 24, 7), c);
                    UiSkin.Rect(new Rect(cx - 9, cy - 7, 18, 5), c);
                    for (int m = 0; m < 4; m++) UiSkin.Rect(new Rect(cx - 10 + m * 6, cy + 5, 3, 5), k);
                    break;
                default:
                    for (int m = 0; m < 5; m++) UiSkin.Rect(new Rect(cx - 14 + m * 6, r.y + 3 + (2 - Mathf.Abs(m - 2)) * 2, 3, 3), new Color(0.3f, 0.2f, 0.13f));
                    UiSkin.Rect(new Rect(cx - 6, cy - 1, 12, 12), c);
                    UiSkin.Rect(new Rect(cx - 3, cy + 2, 6, 6), k);
                    break;
            }
        }

        private void Wear(Cosmetics.Kind kind, int i)
        {
            if (!Cosmetics.Wear(kind, i)) return;
            player.CosmeticSlot(kind).Value = (byte)i;
            Sfx.Play(Sound.Purchase, player.transform.position + Vector3.up, 0.6f, 1.2f);
            Say("Now wearing " + Cosmetics.Of(kind)[i].Name);
        }

        private void Say(string text)
        {
            flash = text;
            flashUntil = Time.time + 2.5f;
        }

        private static string BossName(int depth) =>
            depth == 0 ? "the Gravewarden" : depth == 1 ? "the Tide Lich" : depth == 2 ? "the Hollow King" : depth == 3 ? "the Pale Cardinal" : "the Unsung";
    }
}
