using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.World;
using Deepbound.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepbound.UI
{
    public class Minimap : MonoBehaviour
    {
        private const float RadarRange = 22f, ViewMargin = 24f;

        private NetworkPlayer player;
        private readonly HashSet<int> explored = new HashSet<int>();
        private int arenaSeen = -1;
        private bool large;
        private int zoomStep = 1;
        private float largeZoom = 1f;
        public static readonly float[] SmallSpans = { 96f, 62f, 38f };
        public const float LargeZoomMax = 4f, LargeZoomStep = 1.15f;

        public static float SmallSize => 220f * Settings.MinimapSize;

        private const float FooterGap = 4f, FooterLine = 20f, FooterHeight = FooterLine * 2f + 2f, FooterPad = 6f, FooterClearance = 6f;
        public static float SmallBottom => Settings.ShowMinimap ? 18f + SmallSize + FooterGap + FooterHeight + FooterClearance : 18f;

        public bool Large { get => large; set => large = value; }

        public static bool LargeOpen { get; private set; }
        private void LateUpdate() { if (player != null && player.IsOwner) LargeOpen = large; }
        private void OnDestroy() { if (player != null && player.IsOwner) LargeOpen = false; }

        public void Init(NetworkPlayer owner) => player = owner;

        private float nextScan;
        private Chest[] chests;
        private Fountain[] fountains;
        private LorePage[] pages;
        private Reliquary[] reliquaries;
        private CrackedWall[] crackedWalls;
        private Lever[] levers;

        private static readonly Color[] FloorCol = { new Color(0.27f, 0.25f, 0.22f), new Color(0.17f, 0.25f, 0.24f), new Color(0.23f, 0.22f, 0.29f), new Color(0.3f, 0.17f, 0.16f), new Color(0.2f, 0.14f, 0.27f) };
        private static readonly Color Wall = new Color(0.62f, 0.56f, 0.46f), WallDim = new Color(0.4f, 0.37f, 0.32f), TriptychMark = new Color(1f, 0.82f, 0.4f);

        private void Update()
        {
            var layout = DungeonDirector.Layout;

            var keyboard = Keyboard.current;
            if (keyboard != null && Binds.Down(Bind.Map) && (layout != null || DungeonDirector.InLobby)) { large = !large; largeZoom = 1f; }
            if (Binds.Down(Bind.MapZoom) && !ChatBox.Typing) zoomStep = (zoomStep + SmallSpans.Length - 1) % SmallSpans.Length;
            var wheel = Mouse.current;
            if (large && wheel != null)
            {
                float notch = wheel.scroll.ReadValue().y;
                if (notch > 0.01f) largeZoom = Mathf.Min(LargeZoomMax, largeZoom * LargeZoomStep);
                else if (notch < -0.01f) largeZoom = Mathf.Max(1f, largeZoom / LargeZoomStep);
            }
            if (layout == null) return;

            if (arenaSeen != DungeonDirector.ArenaId)
            {
                arenaSeen = DungeonDirector.ArenaId;
                explored.Clear();
                explored.Add(layout.StartRoom.Id);
                nextScan = 0f;
            }

            var me = NetworkPlayer.Local;
            if (me != null && me.TryGetComponent<PlayerProgress>(out var mine) && mine.MapRevealed.Value && explored.Count < layout.Rooms.Count)
                foreach (var r in layout.Rooms) explored.Add(r.Id);

            foreach (var p in PlayerLife.All)
            {
                if (p == null) continue;
                var room = layout.RoomAt(p.transform.position, 1f);
                if (room != null) explored.Add(room.Id);
            }

            if (Time.time >= nextScan)
            {
                nextScan = Time.time + 1f;
                chests = FindObjectsByType<Chest>(FindObjectsSortMode.None);
                fountains = FindObjectsByType<Fountain>(FindObjectsSortMode.None);
                pages = FindObjectsByType<LorePage>(FindObjectsSortMode.None);
                reliquaries = FindObjectsByType<Reliquary>(FindObjectsSortMode.None);
                crackedWalls = FindObjectsByType<CrackedWall>(FindObjectsSortMode.None);
                levers = FindObjectsByType<Lever>(FindObjectsSortMode.None);
            }
        }

        private bool Neighbour(DungeonLayout layout, DungeonLayout.Room room)
        {
            foreach (var l in layout.Links)
                if ((l.A == room.Id && explored.Contains(l.B)) || (l.B == room.Id && explored.Contains(l.A))) return true;
            return false;
        }

        private bool Visible(DungeonLayout layout, Vector3 p)
        {
            var room = layout.RoomAt(p, 0f);
            if (room == null)
            {
                if (crackedWalls != null)
                    foreach (var w in crackedWalls)
                        if (w != null && (w.transform.position - p).sqrMagnitude < 5f * 5f) return false;
                room = layout.RoomAt(p, 4f);
            }
            return room != null && explored.Contains(room.Id);
        }

                private void OnGUI()
        {
            UiTimer.Begin();
            OnGUIBody();
            UiTimer.Mark("Minimap");
        }

        private GUIStyle placeSt;
        private string placeText, placeFit;

        private void OnGUIBody()
        {
            if (GameHud.PhotoMode) return;
            useGUILayout = false;
            AfflictionOverlay.PaintOnce();
            if (GameHud.Cinematic) return;

            if (Player.PlayerDebuffs.LocalBlind) return;
            UiSkin.Apply();
            if (player == null || CharacterSelect.Open || PauseMenu.Open || GameHud.SeatedGame) return;
            if (DungeonDirector.InLobby)
            {
                if (large || Settings.ShowMinimap) DrawCamp();
                return;
            }
            var layout = DungeonDirector.Layout;
            if (layout == null) return;

            if (!large && !Settings.ShowMinimap) return;
            float w = UiScale.W, h = UiScale.H;

            float size = large ? Mathf.Min(w * 0.58f, h - LargeTop - LargeFoot) : SmallSize;
            var frame = large ? new Rect(w / 2f - size / 2f - 120f, LargeTop, size, size) : new Rect(w - size - 18f, 18f, size, size);
            Vector3 centre = player.transform.position;
            float span = SmallSpans[zoomStep];
            if (large)
            {
                KnownBounds(layout, out centre, out span);
                if (largeZoom > 1.01f)
                {
                    span /= largeZoom;
                    centre = player.transform.position;
                }
            }
            float scale = size / span;
            int depth = Mathf.Clamp(layout.Depth, 0, FloorCol.Length - 1);
            var floor = FloorCol[depth];
            float px = large ? 2.4f : 1.8f;

            if (large) UiSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.55f));
            UiSkin.Panel(new Rect(frame.x - 6f, frame.y - 6f, frame.width + 12f, frame.height + 12f), large ? 0.96f : 0.85f);
            UiSkin.Rect(frame, new Color(0.035f, 0.03f, 0.028f, 0.95f));
            GUI.BeginGroup(frame);
            Vector2 ToMap(Vector3 world) => new Vector2(size / 2f + (world.x - centre.x) * scale, size / 2f - (world.z - centre.z) * scale);
            Rect WorldRect(float cx, float cz, float sx, float sz)
            {
                var c = ToMap(new Vector3(cx, 0f, cz));
                return new Rect(c.x - sx * scale / 2f, c.y - sz * scale / 2f, sx * scale, sz * scale);
            }
            float wallPx = Mathf.Max(2f, 0.9f * scale);
            var here = layout.RoomAt(player.transform.position, 1f);
            bool below = player.transform.position.y < DungeonLayout.UnderLine;
            var view = new Rect(-ViewMargin, -ViewMargin, size + ViewMargin * 2f, size + ViewMargin * 2f);

            foreach (var link in layout.Links)
            {
                var a = layout.Rooms[link.A];
                var b = layout.Rooms[link.B];
                if (a.Under != below) continue;
                bool seenA = explored.Contains(a.Id), seenB = explored.Contains(b.Id);
                if (!seenA && !seenB) continue;
                var pa = ToMap(a.Center);
                var pb = ToMap(b.Center);
                float thick = Mathf.Max(4f, DungeonLayout.CorridorWidth * scale);
                bool horiz = Mathf.Abs(pa.x - pb.x) > Mathf.Abs(pa.y - pb.y);
                var min = Vector2.Min(pa, pb);
                var max = Vector2.Max(pa, pb);
                var r = horiz ? new Rect(min.x, pa.y - thick / 2f, max.x - min.x, thick) : new Rect(pa.x - thick / 2f, min.y, thick, max.y - min.y);
                if (!view.Overlaps(r)) continue;
                var edge = seenA && seenB ? Wall : WallDim;
                UiSkin.Rect(new Rect(r.x - (horiz ? 0 : wallPx), r.y - (horiz ? wallPx : 0), r.width + (horiz ? 0 : wallPx * 2f), r.height + (horiz ? wallPx * 2f : 0)), new Color(edge.r, edge.g, edge.b, 0.9f));
                UiSkin.Rect(r, floor * (seenA && seenB ? 0.9f : 0.6f));
            }

            foreach (var room in layout.Rooms)
            {
                if (room.Under != below) continue;
                bool seen = explored.Contains(room.Id);
                bool boss = room.Kind == RoomKind.Boss;
                bool hint = !seen && Neighbour(layout, room);
                if (!seen && !boss && !hint) continue;
                var r = WorldRect(room.Center.x, room.Center.z, room.Size.x, room.Size.y);
                var outer = new Rect(r.x - wallPx, r.y - wallPx, r.width + wallPx * 2f, r.height + wallPx * 2f);
                if (!view.Overlaps(outer)) continue;

                if (!seen)
                {
                    DashedRect(outer, boss ? new Color(0.85f, 0.3f, 0.25f, 0.7f) : new Color(Wall.r, Wall.g, Wall.b, 0.45f), wallPx);
                    if (boss) MapIcons.Draw(MapIcons.Id.Skull, r.center, new Color(0.9f, 0.3f, 0.25f, 0.85f), px);
                    else if (r.width > 18f) GUI.Label(new Rect(r.center.x - 15f, r.center.y - 12f, 30f, 24f), "?", UiSkin.Derive(UiSkin.Small, new Color(0.8f, 0.75f, 0.65f, 0.5f), large ? 18 : 13, null, TextAnchor.MiddleCenter));
                    continue;
                }

                var wallCol = room == here ? new Color(1f, 0.86f, 0.55f) : Wall;
                UiSkin.Rect(outer, wallCol);
                var fill = boss ? Color.Lerp(floor, new Color(0.45f, 0.1f, 0.08f), 0.55f)
                    : room.Kind == RoomKind.Start ? Color.Lerp(floor, new Color(0.25f, 0.36f, 0.22f), 0.4f)
                    : room.Feature == RoomFeature.Vault ? Color.Lerp(floor, new Color(0.45f, 0.36f, 0.15f), 0.4f)
                    : room.Feature == RoomFeature.Treasury ? Color.Lerp(floor, new Color(0.55f, 0.45f, 0.15f), 0.45f)
                    : room.Feature == RoomFeature.Mirror ? Color.Lerp(floor, new Color(0.35f, 0.15f, 0.45f), 0.45f)
                    : room.Feature == RoomFeature.Oath ? Color.Lerp(floor, new Color(0.2f, 0.3f, 0.5f), 0.45f)
                    : room.Feature == RoomFeature.Statues ? Color.Lerp(floor, new Color(0.5f, 0.42f, 0.2f), 0.45f)
                    : room.Feature == RoomFeature.Chimes ? Color.Lerp(floor, new Color(0.2f, 0.4f, 0.5f), 0.45f)
                    : room.Feature == RoomFeature.Mirrors ? Color.Lerp(floor, new Color(0.5f, 0.45f, 0.25f), 0.45f)
                    : room.Feature == RoomFeature.Scales ? Color.Lerp(floor, new Color(0.55f, 0.38f, 0.2f), 0.45f)
                    : room.Feature == RoomFeature.Draught ? Color.Lerp(floor, new Color(0.45f, 0.3f, 0.6f), 0.45f)
                    : room.Feature == RoomFeature.Lightless ? Color.Lerp(floor, Color.black, 0.6f)
                    : room.Feature == RoomFeature.Proving ? Color.Lerp(floor, new Color(0.5f, 0.25f, 0.1f), 0.45f)
                    : room.Feature == RoomFeature.Beggar || room.Feature == RoomFeature.Armoury ? Color.Lerp(floor, new Color(0.35f, 0.3f, 0.2f), 0.4f)
                    : floor;
                UiSkin.Rect(r, fill);

                if (scale * 4f > 7f)
                {
                    var grid = new Color(0f, 0f, 0f, 0.13f);
                    for (float gx = r.x + scale * 4f; gx < r.xMax - 1f; gx += scale * 4f) UiSkin.Rect(new Rect(gx, r.y, 1f, r.height), grid);
                    for (float gy = r.y + scale * 4f; gy < r.yMax - 1f; gy += scale * 4f) UiSkin.Rect(new Rect(r.x, gy, r.width, 1f), grid);
                }

                if (room.Special && (large || r.width > 26f))
                {
                    string label = room.Feature == RoomFeature.Treasury ? "TREASURY" : room.Feature == RoomFeature.Beggar ? "BEGGAR"
                        : room.Feature == RoomFeature.Proving ? "PROVING" : room.Feature == RoomFeature.Armoury ? "ARMOURY" : room.Feature == RoomFeature.Crucible ? "CRUCIBLE" : room.Feature == RoomFeature.Oath ? "OATH"
                        : room.Feature == RoomFeature.Statues ? "WATCHERS" : room.Feature == RoomFeature.Chimes ? "CHIMES" : room.Feature == RoomFeature.Mirrors ? "MIRRORS" : room.Feature == RoomFeature.Scales ? "SCALES" : room.Feature == RoomFeature.Draught ? "DRAUGHT" : room.Feature == RoomFeature.Panoply ? "PANOPLY" : DungeonLayout.MechanicLabel(room.Feature) ?? "MIRROR";
                    GUI.Label(new Rect(r.x - 20f, r.center.y - 9f, r.width + 40f, 18f), label, UiSkin.Derive(UiSkin.Small, new Color(1f, 0.88f, 0.55f, 0.9f), large ? 12 : 9, FontStyle.Bold, TextAnchor.MiddleCenter));
                }

                foreach (var (rr, top) in room.Raised) UiSkin.Rect(WorldRect(rr.center.x, rr.center.y, rr.width, rr.height), new Color(1f, 1f, 1f, 0.06f + 0.03f * top));

                if (DungeonLayout.PitFloor(room.Feature) && room.Hollow.width > 0f)
                    UiSkin.Rect(WorldRect(room.Hollow.center.x, room.Hollow.center.y, room.Hollow.width, room.Hollow.height), new Color(0f, 0f, 0f, 0.92f));
                if ((room.Feature == RoomFeature.SunkenCourt || room.Feature == RoomFeature.Cistern || room.Feature == RoomFeature.Undercroft) && room.Low.width > 0f)
                {
                    var low = WorldRect(room.Low.center.x, room.Low.center.y, room.Low.width, room.Low.height);
                    UiSkin.Rect(low, room.Feature == RoomFeature.Cistern ? new Color(0.12f, 0.28f, 0.33f, 0.95f) : fill * 0.65f);
                }
                if (room.Feature == RoomFeature.Lavafield && room.Low.width > 0f)
                {
                    UiSkin.Rect(WorldRect(room.Low.center.x, room.Low.center.y, room.Low.width, room.Low.height), new Color(0.55f, 0.16f, 0.04f, 0.95f));
                    foreach (var rock in room.Rocks)
                    {
                        var isle = Rect.MinMaxRect(Mathf.Max(rock.xMin, room.Low.xMin), Mathf.Max(rock.yMin, room.Low.yMin), Mathf.Min(rock.xMax, room.Low.xMax), Mathf.Min(rock.yMax, room.Low.yMax));
                        if (isle.width > 0f && isle.height > 0f) UiSkin.Rect(WorldRect(isle.center.x, isle.center.y, isle.width, isle.height), fill);
                    }
                }
                if (room.AnnexHost != null)
                    UiSkin.Rect(WorldRect(room.Passage.center.x, room.Passage.center.y, room.Passage.width, room.Passage.height), floor * 0.9f);
                if (room.Feature == RoomFeature.Stairwell || room.Feature == RoomFeature.Undervault)
                {
                    float wx = (DungeonLayout.WellHalfX + DungeonLayout.StairWall) * 2f, wz = (DungeonLayout.WellHalfZ + DungeonLayout.StairWall) * 2f;
                    UiSkin.Rect(WorldRect(room.Center.x, room.Center.z, wx, wz), new Color(0.05f, 0.05f, 0.06f, 0.95f));
                    for (int fl = 0; fl < DungeonLayout.StairFlights; fl++)
                        UiSkin.Rect(WorldRect(room.Center.x, room.Center.z + DungeonLayout.StairLaneZ(fl), DungeonLayout.StairRun, DungeonLayout.StairLane * 0.8f), fill * (0.85f - 0.2f * fl));
                }
                if (room.Feature == RoomFeature.Descent)
                    for (int ti = 0; ti < room.Tiers.Count; ti++)
                    {
                        var tr = room.Tiers[ti].r;
                        float k = 0.75f - 0.2f * ti;
                        UiSkin.Rect(WorldRect(tr.center.x, tr.center.y, tr.width, tr.height), new Color(fill.r * k, fill.g * k, fill.b * k, fill.a));
                    }

                foreach (var (dr, dtop) in room.Decks) UiSkin.Rect(WorldRect(dr.center.x, dr.center.y, dr.width, dr.height), new Color(1f, 0.95f, 0.85f, 0.10f + 0.012f * dtop));
                if (depth == 1 && DungeonDirector.Thickness > 0.05f) UiSkin.Rect(r, new Color(0.25f, 0.3f, 0.12f, 0.35f * DungeonDirector.Thickness));

                for (int side = 0; side < 4; side++)
                {
                    if (!room.Doors[side]) continue;
                    float door = DungeonLayout.CorridorWidth * scale;
                    var c = r.center;
                    Rect gap = side == 0 ? new Rect(c.x - door / 2f, outer.y, door, wallPx)
                        : side == 2 ? new Rect(c.x - door / 2f, r.yMax, door, wallPx)
                        : side == 1 ? new Rect(r.xMax, c.y - door / 2f, wallPx, door)
                        : new Rect(outer.x, c.y - door / 2f, wallPx, door);
                    UiSkin.Rect(gap, floor * 0.9f);
                }
                if (boss) MapIcons.Draw(MapIcons.Id.Skull, r.center, new Color(1f, 0.35f, 0.3f), px);
            }

            if (chests != null) foreach (var ch in chests) if (ch != null && !ch.Opened.Value && Visible(layout, ch.transform.position)) MapIcons.Draw(MapIcons.Id.Chest, ToMap(ch.transform.position), new Color(1f, 0.8f, 0.35f), px);
            if (fountains != null) foreach (var f in fountains) if (f != null && !f.Spent.Value && Visible(layout, f.transform.position)) MapIcons.Draw(MapIcons.Id.Fountain, ToMap(f.transform.position), new Color(0.45f, 0.78f, 1f), px);
            if (pages != null) foreach (var pg in pages) if (pg != null && Visible(layout, pg.transform.position)) MapIcons.Draw(MapIcons.Id.Book, ToMap(pg.transform.position), new Color(0.93f, 0.86f, 0.66f), px);
            if (levers != null) foreach (var lv in levers) if (lv != null && !lv.Pulled.Value && Visible(layout, lv.transform.position)) MapIcons.Draw(MapIcons.Id.Lever, ToMap(lv.transform.position), new Color(1f, 0.7f, 0.35f), px);
            if (layout.PeddlerSpot.HasValue && Visible(layout, layout.PeddlerSpot.Value)) MapIcons.Draw(MapIcons.Id.Coin, ToMap(layout.PeddlerSpot.Value), new Color(1f, 0.82f, 0.35f), px);
            MapIcons.Draw(MapIcons.Id.Waystone, ToMap(layout.WaystonePosition), new Color(0.55f, 0.85f, 1f), px);

            var me0 = player.GetComponent<Progression.PlayerProgress>();

            if (Legacy.Has(player, Boon.TreasureSense) && chests != null)
                foreach (var ch in chests)
                    if (ch != null && !ch.Opened.Value && (ch.transform.position - player.transform.position).sqrMagnitude < Legacy.ChestSenseRange * Legacy.ChestSenseRange)
                        MapIcons.Draw(MapIcons.Id.Chest, ToMap(ch.transform.position), new Color(1f, 0.8f, 0.35f, 0.8f), px);

            bool mageSense = me0 != null && me0.ClassId.Value == Classes.ClassId.Mage;
            float wallRange = Legacy.Has(player, Boon.Cartographer) ? Legacy.WallSenseRange : mageSense ? 12f : 0f;
            if (wallRange > 0f && crackedWalls != null)
                foreach (var cw in crackedWalls)
                {
                    if (cw == null || !cw.isActiveAndEnabled || cw.Breach.Value || (cw.transform.position - player.transform.position).sqrMagnitude > wallRange * wallRange) continue;
                    var at = ToMap(cw.transform.position);
                    var wc = new Color(0.9f, 0.55f, 0.35f);
                    UiSkin.Rect(new Rect(at.x - 3f, at.y - 3f, 6f, 6f), wc);
                    UiSkin.Rect(new Rect(at.x - 1f, at.y - 5f, 2f, 10f), wc);
                    UiSkin.Rect(new Rect(at.x - 5f, at.y - 1f, 10f, 2f), wc);
                }
            if (Legacy.Has(player, Boon.Pathfinder) && layout.BossRoom != null)
                DrawPathToGuardian(layout, here, ToMap, px);

            foreach (var drop in LootDrop.All)
            {
                if (drop == null) continue;
                var k = drop.Kind.Value;
                var c = k == LootKind.Relic ? Relics.GemColor(drop.RelicId) : k == LootKind.Sigil ? LootInfo.SigilColor
                    : k == LootKind.RareItem ? Progression.RareItems.Color((Progression.RareItem)drop.Amount.Value) : Color.clear;
                if (c.a > 0f && Visible(layout, drop.transform.position)) MapIcons.Draw(MapIcons.Id.Gem, ToMap(drop.transform.position), c, px * 0.85f);
            }
            var me = player.GetComponent<Progression.PlayerProgress>();
            foreach (var i in Interactable.All)
            {
                if (i is GearDrop g && (g.For.Value == me.OwnerClientId || g.Shared) && !g.Item.Value.IsEmpty)
                    MapIcons.Draw(MapIcons.Id.Gear, ToMap(g.transform.position), Gear.QualityColor(g.Item.Value.Quality), px * 0.85f);
                else if (i is Triptych t && t.Open && Visible(layout, t.transform.position))
                    MapIcons.Draw(MapIcons.Id.Gem, ToMap(t.transform.position), TriptychMark, px);
            }

            foreach (var hp in Health.All)
            {
                if (hp == null || hp.Team != Team.Enemies || !hp.IsAlive) continue;

                if (Vector3.Distance(hp.transform.position, player.transform.position) > RadarRange * (me0 != null && me0.ClassId.Value == Classes.ClassId.Ranger ? 1.6f : 1f)) continue;
                if (hp.TryGetComponent<Enemies.GargoyleBrain>(out var stone) && !stone.Woken.Value) continue;
                if (hp.TryGetComponent<Enemies.LurkerBrain>(out var clinging) && clinging.Hanging.Value) continue;
                if (hp.GetComponent<Enemies.BossBrain>() != null || hp.GetComponent<Enemies.StalkerBrain>() != null) continue;
                var at = ToMap(hp.transform.position);
                bool elite = hp.TryGetComponent<Enemies.EnemyBrain>(out var brain) && brain.Elite.Value;
                float s = elite ? 11f : 8f;
                var old = GUI.color;
                GUI.color = elite ? new Color(1f, 0.75f, 0.25f) : new Color(0.95f, 0.25f, 0.2f);
                GUI.DrawTexture(new Rect(at.x - s / 2f, at.y - s / 2f, s, s), MapIcons.Soft);
                GUI.color = old;
            }

            foreach (var eb in Enemies.EnemyBrain.All)
                if (eb != null && !eb.IsDead && eb.Hunting.Value && !(eb is Enemies.StalkerBrain)) Pinned(ToMap(eb.transform.position), size, MapIcons.Id.Skull, new Color(1f, 0.55f, 0.2f), px * 0.8f);
            foreach (var rift in SoulRift.All)
                if (rift != null && Vector3.Distance(rift.transform.position, player.transform.position) < RadarRange * 1.5f) MapIcons.Draw(MapIcons.Id.Gem, ToMap(rift.transform.position), new Color(0.65f, 0.35f, 1f), px);
            var bossNow = Enemies.BossBrain.Active;
            if (bossNow != null && !bossNow.IsDead && Vector3.Distance(bossNow.transform.position, player.transform.position) < RadarRange * 1.5f)
                MapIcons.Draw(MapIcons.Id.Skull, ToMap(bossNow.transform.position), new Color(1f, 0.25f, 0.2f), px * 1.15f);

            foreach (var kv in PlayerPings.Active)
            {
                var pg = kv.Value;
                if (Time.time > pg.Until) continue;
                var at = ToMap(pg.Follow != null ? pg.Follow.position : pg.Position);
                float k = Mathf.Repeat(Time.time * 1.5f, 1f);
                float pulse = 10f + k * 12f;
                var old = GUI.color;
                GUI.color = new Color(pg.Color.r, pg.Color.g, pg.Color.b, 1f - k);
                GUI.DrawTexture(new Rect(at.x - pulse / 2f, at.y - pulse / 2f, pulse, pulse), MapIcons.Soft);
                GUI.color = old;
                MapIcons.Draw(MapIcons.Id.Ping, at, pg.Color, px);
            }

            if (reliquaries != null) foreach (var rq in reliquaries) if (rq != null && Visible(layout, rq.transform.position)) Pinned(ToMap(rq.transform.position), size, MapIcons.Id.Cross, new Color(1f, 0.86f, 0.45f), px);
            var dir = DungeonDirector.Instance;
            if (dir != null && dir.Scried.Value)
                foreach (var carrier in Enemies.EnemyBrain.All)
                    if (carrier != null && !carrier.IsDead && carrier.CarriedKey.Value != 0) MapIcons.Draw(MapIcons.Id.Gem, ToMap(carrier.transform.position), carrier.CarriedKey.Value == (byte)KeyKind.Gilded ? new Color(1f, 0.82f, 0.35f) : carrier.CarriedKey.Value == (byte)KeyKind.Iron ? new Color(0.7f, 0.8f, 0.95f) : new Color(0.92f, 0.88f, 0.75f), px);
            if (dir != null && dir.Phase.Value == RunPhase.FloorCleared) Pinned(ToMap(DungeonDirector.ExitPosition), size, MapIcons.Id.Exit, new Color(0.78f, 0.58f, 1f), px);

            foreach (var p in PlayerLife.All)
            {
                if (p == null || p.gameObject == player.gameObject) continue;
                var np = p.GetComponent<NetworkPlayer>();
                var at = ToMap(p.transform.position);
                var col = p.Downed.Value ? new Color(0.65f, 0.65f, 0.65f) : np.SlotColor;
                if (!large && !new Rect(6f, 6f, size - 12f, size - 12f).Contains(at)) { EdgeChevron(at, size, col); continue; }
                ArrowAt(at, p.transform.eulerAngles.y, col, 16f);
            }

            var mine = ToMap(player.transform.position);
            float yaw = player.transform.eulerAngles.y;
            var m = GUI.matrix;
            UiScale.Rotate(yaw, mine);
            var oc = GUI.color;
            GUI.color = new Color(1f, 0.95f, 0.8f, 0.28f);
            float coneLen = large ? 70f : 60f;
            GUI.DrawTexture(new Rect(mine.x - coneLen, mine.y - coneLen, coneLen * 2f, coneLen), MapIcons.Cone);
            GUI.color = oc;
            GUI.matrix = m;
            ArrowAt(mine, yaw, Color.Lerp(player.SlotColor, Color.white, 0.35f), 18f);
            InkLayer(size, centre, scale);

            GUI.EndGroup();

            GUI.Label(new Rect(frame.center.x - 15f, frame.y - 4f, 30f, 18f), "N", UiSkin.Derive(UiSkin.Small, UiSkin.Gold, 0, FontStyle.Bold, TextAnchor.MiddleCenter));
            if (!large)
            {
                string place = DungeonDirector.InTutorial ? "THE PROVING PATH" : "FLOOR " + (layout.Depth + 1) + (layout.Depth >= DungeonDirector.AbyssDepth ? " ABYSS" : "") + "  ·  " + DungeonTheme.FloorName(layout.Depth);
                DrawFooter(frame, place);
            }
            else { DrawLegend(layout, frame); DrawInkHint(frame); }
        }

        private static readonly Color Grass = new Color(0.13f, 0.17f, 0.11f), Cobble = new Color(0.3f, 0.28f, 0.25f), Roof = new Color(0.36f, 0.22f, 0.16f);

        private struct CampPlace
        {
            public Vector3 At; public string Name; public bool HasIcon; public MapIcons.Id Icon; public Color Col;
            public CampPlace(Vector3 at, string name, Color col) { At = at; Name = name; HasIcon = false; Icon = MapIcons.Id.Ping; Col = col; }
            public CampPlace(Vector3 at, string name, MapIcons.Id icon, Color col) { At = at; Name = name; HasIcon = true; Icon = icon; Col = col; }
        }

        private static CampPlace[] campPlaces;
        private static CampPlace[] CampPlaces => campPlaces ??= new[]
        {
            new CampPlace(Lobby.CarriageAt, "Carriage", MapIcons.Id.Exit, new Color(0.78f, 0.58f, 1f)),
            new CampPlace(Lobby.BountySpot, "Quest board", MapIcons.Id.Book, new Color(0.93f, 0.86f, 0.66f)),
            new CampPlace(Lobby.RecordsSpot, "Records", new Color(0.85f, 0.85f, 0.9f)),
            new CampPlace(Lobby.OmenSpot, "Omen stone", MapIcons.Id.Altar, new Color(0.85f, 0.4f, 0.4f)),
            new CampPlace(Lobby.AnvilSpot, "Forge", MapIcons.Id.Gear, new Color(1f, 0.6f, 0.3f)),
            new CampPlace(Lobby.MerchantSpot, "Market", MapIcons.Id.Coin, new Color(1f, 0.82f, 0.35f)),
            new CampPlace(Lobby.TailorSpot, "Tailor", new Color(0.8f, 0.5f, 0.85f)),
            new CampPlace(Lobby.ShrineSpot, "Shrine", MapIcons.Id.Cross, new Color(1f, 0.9f, 0.6f)),
            new CampPlace(Lobby.BellSpot, "Bells", new Color(0.9f, 0.8f, 0.5f)),
            new CampPlace(Lobby.RunewrightSpot, "Rune stones", MapIcons.Id.Gem, new Color(0.55f, 0.75f, 1f)),
            new CampPlace(Lobby.RangeCenter, "Archery range", new Color(0.75f, 0.65f, 0.45f)),
            new CampPlace(Lobby.GongSpot, "Gong", new Color(0.9f, 0.75f, 0.35f)),
            new CampPlace(Lobby.YardSpot, "Training yard", new Color(0.75f, 0.65f, 0.45f)),
            new CampPlace(Lobby.KnifeSpot, "Knife board", new Color(0.75f, 0.65f, 0.45f)),
            new CampPlace(Lobby.TallyStallSpot, "Tally Goods", new Color(0.5f, 0.85f, 0.55f)),
            new CampPlace(Lobby.WrestleSpot, "Arm wrestling", new Color(0.85f, 0.6f, 0.4f)),
            new CampPlace(Lobby.PondSpot, "Pond", MapIcons.Id.Fountain, new Color(0.45f, 0.78f, 1f)),
            new CampPlace(Lobby.FirePit, "Campfire", new Color(1f, 0.55f, 0.2f)),
            new CampPlace(Lobby.TavernCenter, "Tavern", new Color(1f, 0.75f, 0.4f)),
            new CampPlace(Lobby.TentCenter, "Gaming tent", new Color(0.9f, 0.4f, 0.35f)),
        };

        private static readonly (FolkId who, string name)[] CampFolkNames =
        {
            (FolkId.Silas, "Silas"), (FolkId.Hobb, "Hobb"), (FolkId.Aldric, "Aldric"), (FolkId.Vey, "Vey"), (FolkId.Corwin, "Corwin"),
            (FolkId.Bones, "Mr Bones"), (FolkId.Brann, "Brann"), (FolkId.Ysolde, "Ysolde"), (FolkId.Marta, "Marta"),
        };

        private static void FillEllipse(Vector2 c, float rx, float ry, Color col)
        {
            float step = Mathf.Max(1f, ry * 0.08f);
            for (float dy = -ry; dy < ry; dy += step)
            {
                float k = (dy + step * 0.5f) / ry;
                float half = rx * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k));
                UiSkin.Rect(new Rect(Mathf.Floor(c.x - half), Mathf.Floor(c.y + dy), Mathf.Ceil(half * 2f) + 1f, Mathf.Ceil(step) + 1f), col);
            }
        }

        private void DrawCamp()
        {
            float w = UiScale.W, h = UiScale.H;
            float size = large ? Mathf.Min(w * 0.58f, h - LargeTop - LargeFoot) : SmallSize;
            var frame = large ? new Rect(w / 2f - size / 2f - 120f, LargeTop, size, size) : new Rect(w - size - 18f, 18f, size, size);
            float span = large ? (Lobby.Radius * 2f + 16f) / largeZoom : SmallSpans[zoomStep];
            float scale = size / span;
            Vector3 centre = large && largeZoom <= 1.01f ? Lobby.Origin + new Vector3(0f, 0f, 3f) : player.transform.position;
            float px = large ? 2.4f : 1.8f;

            if (large) UiSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.55f));
            UiSkin.Panel(new Rect(frame.x - 6f, frame.y - 6f, frame.width + 12f, frame.height + 12f), large ? 0.96f : 0.85f);
            UiSkin.Rect(frame, new Color(0.035f, 0.03f, 0.028f, 0.95f));
            GUI.BeginGroup(frame);
            Vector2 ToMap(Vector3 world) => new Vector2(size / 2f + (world.x - centre.x) * scale, size / 2f - (world.z - centre.z) * scale);
            Rect WorldRect(Vector3 c, float sx, float sz)
            {
                var m = ToMap(c);
                return new Rect(m.x - sx * scale / 2f, m.y - sz * scale / 2f, sx * scale, sz * scale);
            }

            var o = Lobby.Origin;
            float R = Lobby.Radius;

            UiSkin.Rect(WorldRect(o + new Vector3(0f, 0f, R + 8f), 5f, 26f), new Color(0.22f, 0.19f, 0.15f));

            var oc = ToMap(o);
            float rp = R * scale;
            float step = Mathf.Max(1f, scale * 0.6f);
            for (float dy = -rp; dy < rp; dy += step)
            {
                float mid = dy + step / 2f;
                float half = Mathf.Sqrt(Mathf.Max(0f, rp * rp - mid * mid));
                UiSkin.Rect(new Rect(Mathf.Floor(oc.x - half), Mathf.Floor(oc.y + dy), Mathf.Ceil(half * 2f) + 1f, Mathf.Ceil(step) + 1f), Grass);
            }

            UiSkin.Rect(WorldRect(o + new Vector3(0f, 0f, R * 0.35f), 6f, R * 1.3f), Cobble * 0.9f);
            FillEllipse(ToMap(CampAnnex.Centre), CampAnnex.WallRadius * scale, CampAnnex.WallRadius * scale, Cobble * 0.9f);
            FillEllipse(ToMap(CampAnnex.LawnCentre), CampAnnex.LawnX * scale, CampAnnex.LawnZ * scale, Grass);
            FillEllipse(ToMap(Lobby.PondSpot), PondBuilder.RadiusX * scale, PondBuilder.RadiusZ * scale, new Color(0.2f, 0.42f, 0.52f));

            float wallPx = Mathf.Max(2.5f, 1.4f * scale);
            const int stones = 160;
            for (int i = 0; i < stones; i++)
            {
                float a = i / (float)stones * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                if (dir.z > 0f && Mathf.Abs(dir.x * R) < 3.2f) continue;
                var p = ToMap(o + dir * (R + 0.6f));
                UiSkin.Rect(new Rect(p.x - wallPx / 2f, p.y - wallPx / 2f, wallPx, wallPx), Wall);
            }
            for (float deg = CampAnnex.ArcFrom; deg <= CampAnnex.ArcTo + 0.01f; deg += CampAnnex.ArcStep / 4f)
            {
                float a = deg * Mathf.Deg2Rad;
                var p = ToMap(CampAnnex.Centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (CampAnnex.WallRadius + 0.6f));
                UiSkin.Rect(new Rect(p.x - wallPx / 2f, p.y - wallPx / 2f, wallPx, wallPx), Wall);
            }
            float towerPx = Mathf.Max(6f, 3.2f * scale);
            foreach (float deg in CampAnnex.TowerDegrees)
            {
                float a = deg * Mathf.Deg2Rad;
                var p = ToMap(CampAnnex.Centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (CampAnnex.WallRadius + 0.6f));
                UiSkin.Rect(new Rect(p.x - towerPx / 2f, p.y - towerPx / 2f, towerPx, towerPx), Wall * 0.85f);
            }
            for (int t = 0; t < 6; t++)
            {
                float a = t * 60f * Mathf.Deg2Rad;
                var p = ToMap(o + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (R + 0.6f));
                UiSkin.Rect(new Rect(p.x - towerPx / 2f, p.y - towerPx / 2f, towerPx, towerPx), Wall * 0.85f);
            }

            UiSkin.Rect(WorldRect(o + new Vector3(0f, 0f, -R + 3f), 16f, 7f), new Color(0.32f, 0.3f, 0.3f));
            var tav = WorldRect(Lobby.TavernCenter, Lobby.TavernHalfX * 2f, Lobby.TavernHalfZ * 2f);
            UiSkin.Rect(new Rect(tav.x - 1f, tav.y - 1f, tav.width + 2f, tav.height + 2f), Wall);
            UiSkin.Rect(tav, Roof);
            var tent = ToMap(Lobby.TentCenter);
            float tr = Lobby.TentRadius * scale;
            for (float dy = -tr; dy < tr; dy += 1.5f)
            {
                float half = Mathf.Sqrt(Mathf.Max(0f, tr * tr - dy * dy));
                bool stripe = Mathf.FloorToInt((dy + tr) / 4f) % 2 == 0;
                UiSkin.Rect(new Rect(tent.x - half, tent.y + dy, half * 2f, 2f), stripe ? new Color(0.5f, 0.12f, 0.1f) : new Color(0.62f, 0.52f, 0.36f));
            }

            var fire = ToMap(Lobby.FirePit);
            var old = GUI.color;
            float glow = (large ? 26f : 20f) * (0.9f + 0.1f * Mathf.Sin(Time.time * 7f));
            GUI.color = new Color(1f, 0.55f, 0.2f, 0.55f);
            GUI.DrawTexture(new Rect(fire.x - glow / 2f, fire.y - glow / 2f, glow, glow), MapIcons.Soft);
            GUI.color = old;

            var labelStyle = UiSkin.Derive(UiSkin.Small, new Color(1f, 0.9f, 0.65f, 0.95f), large ? 12 : 9, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            labelOrder.Clear();
            for (int i = 0; i < CampPlaces.Length; i++)
            {
                var pl = CampPlaces[i];
                var at = ToMap(pl.At);
                if (at.x < -40f || at.y < -20f || at.x > size + 40f || at.y > size + 20f) continue;
                if (pl.HasIcon) MapIcons.Draw(pl.Icon, at, pl.Col, px);
                else UiSkin.Rect(new Rect(at.x - 3f, at.y - 3f, 6f, 6f), pl.Col);
                float d = (pl.At - player.transform.position).sqrMagnitude;
                if (large || d < LabelReach * LabelReach) labelOrder.Add((d, i));
            }
            labelOrder.Sort((x, y) => x.dist.CompareTo(y.dist));
            takenLabels.Clear();
            foreach (var (_, i) in labelOrder)
            {
                var pl = CampPlaces[i];
                var at = ToMap(pl.At);
                float lw = UiSkin.TextWidth(labelStyle, pl.Name) + 6f, lh = large ? 16f : 13f, gap = large ? 9f : 7f;
                if (!PlaceLabel(new Rect(at.x - lw / 2f, at.y + gap, lw, lh), out var lr) && !PlaceLabel(new Rect(at.x - lw / 2f, at.y - gap - lh, lw, lh), out lr)
                    && !(large && (PlaceLabel(new Rect(at.x + gap, at.y - lh / 2f, lw, lh), out lr) || PlaceLabel(new Rect(at.x - gap - lw, at.y - lh / 2f, lw, lh), out lr)))) continue;
                UiSkin.Rect(lr, new Color(0f, 0f, 0f, 0.45f));
                GUI.Label(lr, pl.Name, labelStyle);
            }

            var folkStyle = UiSkin.Derive(UiSkin.Small, new Color(0.75f, 0.95f, 0.75f), 11, null, TextAnchor.MiddleLeft, false);
            foreach (var (who, name) in CampFolkNames)
            {
                var at = ToMap(FolkPlaces.Now(who));
                if (at.x < 0f || at.y < 0f || at.x > size || at.y > size) continue;
                GUI.color = new Color(0.55f, 0.95f, 0.55f);
                GUI.DrawTexture(new Rect(at.x - 4f, at.y - 4f, 8f, 8f), MapIcons.Soft);
                GUI.color = old;
                if (large) GUI.Label(new Rect(at.x + 4f, at.y - 16f, 70f, 14f), name, folkStyle);
            }

            foreach (var p in PlayerLife.All)
            {
                if (p == null || p.gameObject == player.gameObject) continue;
                var np = p.GetComponent<NetworkPlayer>();
                var at = ToMap(p.transform.position);
                if (!large && !new Rect(6f, 6f, size - 12f, size - 12f).Contains(at)) { EdgeChevron(at, size, np.SlotColor); continue; }
                ArrowAt(at, p.transform.eulerAngles.y, np.SlotColor, 16f);
            }
            var mine = ToMap(player.transform.position);
            float yaw = player.transform.eulerAngles.y;
            var mtx = GUI.matrix;
            UiScale.Rotate(yaw, mine);
            GUI.color = new Color(1f, 0.95f, 0.8f, 0.28f);
            float coneLen = large ? 70f : 60f;
            GUI.DrawTexture(new Rect(mine.x - coneLen, mine.y - coneLen, coneLen * 2f, coneLen), MapIcons.Cone);
            GUI.color = old;
            GUI.matrix = mtx;
            ArrowAt(mine, yaw, Color.Lerp(player.SlotColor, Color.white, 0.35f), 18f);
            InkLayer(size, centre, scale);
            GUI.EndGroup();

            GUI.Label(new Rect(frame.center.x - 15f, frame.y - 4f, 30f, 18f), "N", UiSkin.Derive(UiSkin.Small, UiSkin.Gold, 0, FontStyle.Bold, TextAnchor.MiddleCenter));
            if (!large)
            {
                DrawFooter(frame, "RAVENHOLD");
            }
            else { DrawCampLegend(frame); DrawInkHint(frame); }
        }

        private readonly List<Vector2> stroke = new List<Vector2>();
        private bool inking;
        private PlayerPings pings;

        public static bool InkHeld => Keyboard.current != null && Keyboard.current.leftAltKey.isPressed;

        private void InkLayer(float size, Vector3 centre, float scale)
        {
            PlayerPings.SyncInkArena();
            Vector2 ToMap(Vector2 w) => new Vector2(size / 2f + (w.x - centre.x) * scale, size / 2f - (w.y - centre.z) * scale);
            float width = large ? 3f : 2f;
            foreach (var s in PlayerPings.Ink)
                for (int i = 1; i < s.Points.Length; i++) InkLine(ToMap(s.Points[i - 1]), ToMap(s.Points[i]), width, s.Color);
            if (!large || !InkHeld) { FinishStroke(); return; }
            if (pings == null && !player.TryGetComponent(out pings)) return;
            for (int i = 1; i < stroke.Count; i++) InkLine(ToMap(stroke[i - 1]), ToMap(stroke[i]), width, player.SlotColor);

            var ev = Event.current;
            bool inside = new Rect(0f, 0f, size, size).Contains(ev.mousePosition);
            var world = new Vector2(centre.x + (ev.mousePosition.x - size / 2f) / scale, centre.z - (ev.mousePosition.y - size / 2f) / scale);
            if (ev.type == EventType.MouseDown && ev.button == 0 && inside)
            {
                inking = true;
                stroke.Clear();
                stroke.Add(world);
                ev.Use();
            }
            else if (ev.type == EventType.MouseDrag && inking && inside)
            {
                if ((world - stroke[stroke.Count - 1]).sqrMagnitude >= PlayerPings.InkStep * PlayerPings.InkStep) stroke.Add(world);
                if (stroke.Count >= PlayerPings.MaxStrokePoints) { FinishStroke(); inking = true; stroke.Add(world); }
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp && ev.button == 0 && inking) { FinishStroke(); ev.Use(); }
            else if ((ev.type == EventType.MouseDown && ev.button == 1 && inside) || (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Backspace))
            {
                pings.ClearMyInk();
                ev.Use();
            }
        }

        private void FinishStroke()
        {
            if (inking && stroke.Count >= 2 && pings != null) pings.SendStroke(stroke);
            inking = false;
            stroke.Clear();
        }

        private static void InkLine(Vector2 a, Vector2 b, float width, Color color)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.5f) return;
            var keep = GUI.matrix;
            UiScale.Rotate(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            UiSkin.Rect(new Rect(a.x, a.y - width / 2f, len + width * 0.5f, width), color);
            GUI.matrix = keep;
        }

        private static void DrawInkHint(Rect frame)
        {
            var st = UiSkin.Derive(UiSkin.Small, new Color(0.8f, 0.76f, 0.68f, 0.9f), 12, null, TextAnchor.UpperCenter, false, slot: 4110);
            GUI.Label(new Rect(frame.x, frame.yMax + 10f, frame.width, 20f), "Hold Alt: drag to draw for your party, right-click or Backspace to clear your lines", st);
        }

        private void DrawFooter(Rect frame, string place)
        {
            UiSkin.Rect(new Rect(frame.x, frame.yMax + FooterGap, frame.width, FooterHeight), new Color(0f, 0f, 0f, 0.55f));
            placeSt ??= new GUIStyle(UiSkin.Small) { alignment = TextAnchor.UpperLeft, clipping = TextClipping.Clip, wordWrap = false, normal = { textColor = UiSkin.Gold } };
            float textW = frame.width - FooterPad * 2f;
            GUI.Label(new Rect(frame.x + FooterPad, frame.yMax + FooterGap + 1f, textW, FooterLine), UiSkin.FitCached(ref placeText, ref placeFit, place, placeSt, textW), placeSt);
            var hintStyle = UiSkin.Derive(UiSkin.Small, new Color(0.62f, 0.6f, 0.56f), 11, null, TextAnchor.UpperRight, false, slot: 401);
            string hint = Binds.Live(Bind.Map) + " map   " + Binds.Live(Bind.MapZoom) + " zoom";
            GUI.Label(new Rect(frame.x + FooterPad, frame.yMax + FooterGap + FooterLine, textW, FooterLine), hint, hintStyle);
        }

        private const float LabelReach = 18f;
        private readonly List<(float dist, int index)> labelOrder = new List<(float dist, int index)>();
        private readonly List<Rect> takenLabels = new List<Rect>();

        private bool PlaceLabel(Rect want, out Rect placed)
        {
            placed = want;
            var padded = new Rect(want.x - 1f, want.y - 1f, want.width + 2f, want.height + 2f);
            foreach (var t in takenLabels) if (t.Overlaps(padded)) return false;
            takenLabels.Add(want);
            return true;
        }

        private void DrawCampLegend(Rect frame)
        {
            var panel = new Rect(frame.xMax + 18f, frame.y, 240f, frame.height);
            UiSkin.Panel(panel, 0.95f);
            float y = panel.y + 14f;
            GUI.Label(new Rect(panel.x + 14f, y, panel.width - 28f, 24f), "CASTLE RAVENHOLD", UiSkin.Derive(UiSkin.Heading, UiSkin.Heading.normal.textColor, fontSize: 20));
            y += 26f;

            var blurb = new GUIStyle(UiSkin.Body) { fontStyle = FontStyle.Italic, wordWrap = true };
            const string about = "The camp. Board Corwin's carriage at the gate to go down.";
            float bh = UiSkin.TextHeight(blurb, about, panel.width - 28f);
            GUI.Label(new Rect(panel.x + 14f, y, panel.width - 28f, bh), about, blurb);
            y += bh + 8f;
            var entries = new (bool hasIcon, MapIcons.Id icon, Color col, string text)[]
            {
                (true, MapIcons.Id.Exit, new Color(0.78f, 0.58f, 1f), "Carriage (Corwin)"),
                (true, MapIcons.Id.Gear, new Color(1f, 0.6f, 0.3f), "Forge (Hobb)"),
                (true, MapIcons.Id.Coin, new Color(1f, 0.82f, 0.35f), "Market (Silas)"),
                (true, MapIcons.Id.Gem, new Color(0.55f, 0.75f, 1f), "Rune stones (Ysolde)"),
                (true, MapIcons.Id.Cross, new Color(1f, 0.9f, 0.6f), "Shrine (Aldric)"),
                (true, MapIcons.Id.Book, new Color(0.93f, 0.86f, 0.66f), "Quest board"),
                (true, MapIcons.Id.Altar, new Color(0.85f, 0.4f, 0.4f), "Omen stone"),
                (true, MapIcons.Id.Fountain, new Color(0.45f, 0.78f, 1f), "Pond (fishing)"),
                (false, MapIcons.Id.Ping, new Color(0.75f, 0.65f, 0.45f), "Yard, range, knife board"),
                (false, MapIcons.Id.Ping, new Color(0.85f, 0.6f, 0.4f), "Arm wrestling (Big Gorm)"),
                (false, MapIcons.Id.Ping, new Color(0.55f, 0.95f, 0.55f), "Townsfolk, where they are now"),
            };
            foreach (var (hasIcon, icon, col, text) in entries)
            {
                if (hasIcon) MapIcons.Draw(icon, new Vector2(panel.x + 26f, y + 9f), col, 2f);
                else UiSkin.Rect(new Rect(panel.x + 22f, y + 5f, 8f, 8f), col);
                GUI.Label(new Rect(panel.x + 44f, y, panel.width - 54f, 20f), text, UiSkin.Small);
                y += 23f;
            }
        }

        private static void DrawPathToGuardian(DungeonLayout layout, DungeonLayout.Room from, System.Func<Vector3, Vector2> toMap, float px)
        {
            int start = from != null ? from.Id : layout.StartRoom.Id, goal = layout.BossRoom.Id;
            var prev = new int[layout.Rooms.Count];
            for (int i = 0; i < prev.Length; i++) prev[i] = -2;
            var queue = new Queue<int>();
            prev[start] = -1; queue.Enqueue(start);
            while (queue.Count > 0 && prev[goal] == -2)
            {
                int cur = queue.Dequeue();
                foreach (var l in layout.Links)
                {
                    int other = l.A == cur ? l.B : l.B == cur ? l.A : -1;
                    if (other < 0 || prev[other] != -2) continue;
                    prev[other] = cur; queue.Enqueue(other);
                }
            }
            if (prev[goal] == -2) return;
            var gold = new Color(1f, 0.85f, 0.4f, 0.9f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            for (int node = goal; prev[node] >= 0; node = prev[node])
            {
                var a = toMap(layout.Rooms[node].Center);
                var b = toMap(layout.Rooms[prev[node]].Center);
                int dots = Mathf.Max(2, Mathf.RoundToInt(Vector2.Distance(a, b) / 9f));
                for (int d = 0; d <= dots; d++)
                {
                    var at = Vector2.Lerp(a, b, d / (float)dots);
                    UiSkin.Rect(new Rect(at.x - 1.5f, at.y - 1.5f, 3f, 3f), gold);
                }
            }
            MapIcons.Draw(MapIcons.Id.Skull, toMap(layout.BossRoom.Center), new Color(1f, 0.7f + 0.2f * pulse, 0.35f), px * 1.25f);
        }

        private void DrawLegend(DungeonLayout layout, Rect frame)
        {
            var panel = new Rect(frame.xMax + 18f, frame.y, 240f, frame.height);
            UiSkin.Panel(panel, 0.95f);
            float y = panel.y + 14f;
            var theme = DungeonTheme.ForDepth(layout.Depth);
            string title = "FLOOR " + (layout.Depth + 1);
            GUI.Label(new Rect(panel.x + 14f, y, panel.width - 28f, 24f), title, UiSkin.Derive(UiSkin.Heading, UiSkin.Heading.normal.textColor, fontSize: 20));
            y += 26f;
            GUI.Label(new Rect(panel.x + 14f, y, panel.width - 28f, 20f), theme.Name + ": " + DungeonTheme.FloorName(layout.Depth), UiSkin.Derive(UiSkin.Body, UiSkin.Body.normal.textColor, fontStyle: FontStyle.Italic, wrap: true));
            y += 26f;
            int seen = 0;
            foreach (var r in layout.Rooms) if (explored.Contains(r.Id)) seen++;
            GUI.Label(new Rect(panel.x + 14f, y, panel.width - 28f, 20f), seen + " / " + layout.Rooms.Count + " rooms", UiSkin.Small);
            y += 28f;
            var entries = new (MapIcons.Id icon, Color col, string text)[]
            {
                (MapIcons.Id.Skull, new Color(1f, 0.35f, 0.3f), "Guardian"),
                (MapIcons.Id.Waystone, new Color(0.55f, 0.85f, 1f), "Waystone"),
                (MapIcons.Id.Chest, new Color(1f, 0.8f, 0.35f), "Chest"),
                (MapIcons.Id.Fountain, new Color(0.45f, 0.78f, 1f), "Fountain"),
                (MapIcons.Id.Book, new Color(0.93f, 0.86f, 0.66f), "Page"),
                (MapIcons.Id.Lever, new Color(1f, 0.7f, 0.35f), "Lever"),
                (MapIcons.Id.Coin, new Color(1f, 0.82f, 0.35f), "Peddler"),
                (MapIcons.Id.Cross, new Color(1f, 0.86f, 0.45f), "Reliquary"),
                (MapIcons.Id.Exit, new Color(0.78f, 0.58f, 1f), "Way out"),
                (MapIcons.Id.Gem, new Color(0.75f, 0.55f, 1f), "Relic"),
                (MapIcons.Id.Gear, new Color(0.55f, 0.85f, 0.55f), "Gear"),
                (MapIcons.Id.Ping, new Color(0.35f, 0.7f, 1f), "Ping"),
            };
            foreach (var (icon, col, text) in entries)
            {
                MapIcons.Draw(icon, new Vector2(panel.x + 26f, y + 9f), col, 2f);
                GUI.Label(new Rect(panel.x + 44f, y, panel.width - 54f, 20f), text, UiSkin.Small);
                y += 23f;
            }
        }

        private static void ArrowAt(Vector2 at, float yaw, Color color, float size)
        {
            var m = GUI.matrix;
            UiScale.Rotate(yaw, at);
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), MapIcons.Arrow);
            GUI.color = old;
            GUI.matrix = m;
        }

        private static void Pinned(Vector2 at, float size, MapIcons.Id icon, Color col, float px)
        {
            var inner = new Rect(12f, 12f, size - 24f, size - 24f);
            if (inner.Contains(at)) { MapIcons.Draw(icon, at, col, px); return; }
            MapIcons.Draw(icon, EdgePoint(at, size, 14f), col, px);
            EdgeChevron(at, size, col);
        }

        private static Vector2 EdgePoint(Vector2 at, float size, float inset)
        {
            var c = new Vector2(size / 2f, size / 2f);
            var d = at - c;
            float half = size / 2f - inset;
            float k = Mathf.Min(half / Mathf.Max(0.001f, Mathf.Abs(d.x)), half / Mathf.Max(0.001f, Mathf.Abs(d.y)));
            return c + d * Mathf.Min(1f, k);
        }

        private static void EdgeChevron(Vector2 at, float size, Color col)
        {
            var d = at - new Vector2(size / 2f, size / 2f);
            float yaw = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg;
            ArrowAt(EdgePoint(at, size, 5f), yaw, col, 12f);
        }

        private static void DashedRect(Rect r, Color c, float t)
        {
            const float dash = 6f, gapLen = 5f;
            for (float x = r.x; x < r.xMax; x += dash + gapLen)
            {
                float len = Mathf.Min(dash, r.xMax - x);
                UiSkin.Rect(new Rect(x, r.y, len, t), c);
                UiSkin.Rect(new Rect(x, r.yMax - t, len, t), c);
            }
            for (float y = r.y; y < r.yMax; y += dash + gapLen)
            {
                float len = Mathf.Min(dash, r.yMax - y);
                UiSkin.Rect(new Rect(r.x, y, t, len), c);
                UiSkin.Rect(new Rect(r.xMax - t, y, t, len), c);
            }
        }

        private const float LargeTop = 40f, LargeFoot = 150f;

        private void KnownBounds(DungeonLayout layout, out Vector3 centre, out float span)
        {
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            void Take(float x0, float x1, float z0, float z1) { minX = Mathf.Min(minX, x0); maxX = Mathf.Max(maxX, x1); minZ = Mathf.Min(minZ, z0); maxZ = Mathf.Max(maxZ, z1); }
            bool under = player.transform.position.y < DungeonLayout.UnderLine;
            foreach (var r in layout.Rooms)
            {
                if (r.Under != under) continue;
                if (!explored.Contains(r.Id) && r.Kind != RoomKind.Boss && !Neighbour(layout, r)) continue;
                Take(r.Center.x - r.Size.x / 2f, r.Center.x + r.Size.x / 2f, r.Center.z - r.Size.y / 2f, r.Center.z + r.Size.y / 2f);
            }
            var me = player.transform.position;
            Take(me.x - 4f, me.x + 4f, me.z - 4f, me.z + 4f);
            centre = new Vector3((minX + maxX) / 2f, 0f, (minZ + maxZ) / 2f);
            span = Mathf.Max(56f, Mathf.Max(maxX - minX, maxZ - minZ) + 14f);
        }
    }
}
