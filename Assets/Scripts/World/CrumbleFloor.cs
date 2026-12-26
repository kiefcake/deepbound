using Deepbound.Art;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class CrumbleFloor : NetworkBehaviour
    {
        private static readonly Color[] Shades = { new Color(0.93f, 0.88f, 0.82f), new Color(0.97f, 0.92f, 0.85f), new Color(1.02f, 0.97f, 0.9f) };
        public const float Tile = 2.2f, CrackSeconds = 0.9f, RegrowSeconds = 14f, Thick = 0.3f, Settle = 0.4f, Gap = 0.24f;
        public const int MaxSide = 8;

        public static readonly System.Collections.Generic.List<CrumbleFloor> All = new System.Collections.Generic.List<CrumbleFloor>();

        public readonly NetworkVariable<int> RoomId = new NetworkVariable<int>(-1);
        public readonly NetworkVariable<ulong> Fallen = new NetworkVariable<ulong>();
        public readonly NetworkVariable<ulong> Cracking = new NetworkVariable<ulong>();

        private Rect pit;
        private int cols, rows;
        private float tileW, tileH;
        private Transform[] tiles;
        private readonly float[] floorAt = new float[MaxSide * MaxSide];
        private readonly float[] stood = new float[MaxSide * MaxSide];
        private readonly float[] fellAt = new float[MaxSide * MaxSide];
        private readonly bool[] occupied = new bool[MaxSide * MaxSide];
        private ulong crackingSeen;

        public int Count => cols * rows;
        public int FallenCount { get { int n = 0; for (int i = 0; i < Count; i++) if ((Fallen.Value & (1UL << i)) != 0) n++; return n; } }

        public override void OnNetworkDespawn() => All.Remove(this);

        public static bool OpenAt(Vector3 p)
        {
            foreach (var f in All)
            {
                if (f == null || f.tiles == null) continue;
                int i = f.TileAt(p);
                if (i >= 0 && (f.Fallen.Value & (1UL << i)) != 0) return true;
            }
            return false;
        }

        public static void ServerBlast(Vector3 at, float radius)
        {
            foreach (var f in All)
            {
                if (f == null || !f.IsServer || f.tiles == null) continue;
                for (int i = 0; i < f.Count; i++)
                {
                    var d = f.TileCentre(i) - at;
                    if (Mathf.Abs(d.y) > 2f) continue;
                    d.y = 0f;
                    if (d.magnitude < radius) f.ServerDebugDrop(i);
                }
            }
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            var layout = DungeonDirector.Layout;
            if (layout == null || RoomId.Value < 0 || RoomId.Value >= layout.Rooms.Count) return;
            var room = layout.Rooms[RoomId.Value];
            pit = room.Pit;
            cols = Mathf.Clamp(Mathf.CeilToInt(pit.width / Tile), 1, MaxSide);
            rows = Mathf.Clamp(Mathf.CeilToInt(pit.height / Tile), 1, MaxSide);
            tileW = pit.width / cols;
            tileH = pit.height / rows;
            for (int i = 0; i < Count; i++)
                floorAt[i] = room.Center.y + DungeonLayout.FloorY(room, new Vector3(pit.xMin + (i % cols + 0.5f) * tileW, 0f, pit.yMin + (i / cols + 0.5f) * tileH));
            BuildTiles();
            Fallen.OnValueChanged += (was, now) => ShowFallen(was, now);
            ShowFallen(0, Fallen.Value);
        }

        private Vector3 TileCentre(int i) => new Vector3(pit.xMin + (i % cols + 0.5f) * tileW, floorAt[i], pit.yMin + (i / cols + 0.5f) * tileH);

        private void BuildTiles()
        {
            tiles = new Transform[Count];
            var rng = new System.Random(RoomId.Value * 977 + 5);
            for (int i = 0; i < Count; i++)
            {
                var t = new GameObject("CrumbleTile").transform;
                t.SetParent(transform, false);
                t.position = TileCentre(i);
                var box = t.gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(tileW - 0.04f, Thick, tileH - 0.04f);
                box.center = Vector3.down * Thick / 2f;
                var tone = Shades[Mathf.Min(Shades.Length - 1, (int)(rng.NextDouble() * Shades.Length))];
                PropKit.Block(t, "Slab", new Vector3(tileW - Gap, Thick, tileH - Gap), Mat.StoneWall, tone, Vector3.down * Thick / 2f,
                    new Vector3(((float)rng.NextDouble() - 0.5f) * 0.6f, ((float)rng.NextDouble() - 0.5f) * 3f, ((float)rng.NextDouble() - 0.5f) * 0.6f), 0.035f);
                for (int k = 0; k < 2; k++)
                    PropKit.Crack(t, "Crack", new Vector3(((float)rng.NextDouble() - 0.5f) * tileW * 0.5f, 0.002f, ((float)rng.NextDouble() - 0.5f) * tileH * 0.5f), Mathf.Min(tileW, tileH) * (0.45f + (float)rng.NextDouble() * 0.35f), (float)rng.NextDouble() * 360f, rng.Next(100));
                PropKit.Put(t, "Chip", PropKit.Rock(rng.Next(12)), Mat.StoneWall, tone, new Vector3(((float)rng.NextDouble() - 0.5f) * tileW * 0.7f, 0.012f, ((float)rng.NextDouble() - 0.5f) * tileH * 0.7f),
                    new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), new Vector3(0.11f, 0.05f, 0.08f) * (0.7f + (float)rng.NextDouble() * 0.6f));
                MeshKit.MergeParts(t);
                tiles[i] = t;
            }
        }

        private void ShowFallen(ulong was, ulong now)
        {
            if (tiles == null) return;
            for (int i = 0; i < Count; i++)
            {
                bool down = (now & (1UL << i)) != 0, wasDown = (was & (1UL << i)) != 0;
                tiles[i].gameObject.SetActive(!down);
                if (down && !wasDown) FallFx(TileCentre(i));
                if (!down && wasDown) Vfx.Smoke(TileCentre(i) + Vector3.up * 0.1f, 2, 0.4f, 1.2f);
            }
        }

        private void FallFx(Vector3 at)
        {
            if (Application.isBatchMode) return;
            Sfx.Play(Sound.Slam, at, 0.7f, 1.4f);
            BoneBurst.Spawn(at, 1f, false, Mat.Rubble);
            Vfx.Smoke(at, 3, 0.6f, 1.6f);
        }

        private void Update()
        {
            if (tiles == null) return;
            ulong cracking = Cracking.Value;
            ulong fresh = cracking & ~crackingSeen;
            crackingSeen = cracking;
            if (fresh != 0UL && !Application.isBatchMode)
                for (int i = 0; i < Count; i++)
                    if ((fresh & (1UL << i)) != 0)
                    {
                        Vfx.Smoke(TileCentre(i) + Vector3.up * 0.05f, 2, 0.35f, 0.9f);
                        Sfx.Play(Sound.Creak, TileCentre(i), 0.6f, 0.55f);
                    }
            for (int i = 0; i < Count; i++)
            {
                if (!tiles[i].gameObject.activeSelf) continue;
                bool shaking = (cracking & (1UL << i)) != 0;
                var home = TileCentre(i);
                tiles[i].position = shaking ? home + new Vector3(Mathf.Sin(Time.time * 60f + i) * 0.03f, Mathf.Sin(Time.time * 47f + i * 2f) * 0.02f - 0.02f, Mathf.Cos(Time.time * 53f + i) * 0.03f) : home;
            }
            if (IsServer) ServerTick();
        }

        private int TileAt(Vector3 p)
        {
            if (!pit.Contains(new Vector2(p.x, p.z))) return -1;
            int cx = Mathf.Clamp(Mathf.FloorToInt((p.x - pit.xMin) / tileW), 0, cols - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt((p.z - pit.yMin) / tileH), 0, rows - 1);
            int i = cz * cols + cx;
            float above = p.y - floorAt[i];
            return above < -0.6f || above > 1.2f ? -1 : i;
        }

        private void ServerTick()
        {
            ulong fallen = Fallen.Value, cracking = 0UL;
            System.Array.Clear(occupied, 0, occupied.Length);
            foreach (var p in PlayerLife.All)
            {
                if (p == null || p.Downed.Value) continue;
                int i = TileAt(p.transform.position);
                if (i >= 0) occupied[i] = true;
            }
            for (int i = 0; i < Count; i++)
            {
                ulong bit = 1UL << i;
                if ((fallen & bit) != 0)
                {
                    if (Time.time - fellAt[i] > RegrowSeconds && !occupied[i]) fallen &= ~bit;
                    continue;
                }
                stood[i] = occupied[i] ? stood[i] + Time.deltaTime : Mathf.Max(0f, stood[i] - Time.deltaTime * Settle);
                if (stood[i] >= CrackSeconds)
                {
                    fallen |= bit;
                    fellAt[i] = Time.time;
                    stood[i] = 0f;
                }
                else if (stood[i] > 0f) cracking |= bit;
            }
            if (Fallen.Value != fallen) Fallen.Value = fallen;
            if (Cracking.Value != cracking) Cracking.Value = cracking;
        }

        public void ServerDebugDrop(int i)
        {
            if (!IsServer || i < 0 || i >= Count) return;
            fellAt[i] = Time.time;
            Fallen.Value |= 1UL << i;
        }
    }
}
