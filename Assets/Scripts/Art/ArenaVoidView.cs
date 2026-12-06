using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class ArenaVoidView : MonoBehaviour
    {
        private const float FallSeconds = 1.3f, RiseSeconds = 0.9f, SlabThick = 0.14f, MoteEvery = 0.12f, MoteRange = 32f;
        private static readonly Color Violet = new Color(0.62f, 0.38f, 1f);
        private static readonly Color Deep = new Color(0.012f, 0.008f, 0.022f);
        private static readonly Color SlabTint = new Color(0.86f, 0.84f, 0.92f);
        private static ArenaVoidView instance;
        private static float lastRumble;

        private enum State : byte { Solid, Cracking, Falling, Fallen, Rising }

        private sealed class Cell
        {
            public State State;
            public float Since;
            public Transform Slab, Pit;
            public Renderer[] Glow;
            public Vector3 Home, Tumble;
        }

        private Transform root, rims;
        private DungeonDirector.VoidGrid grid;
        private Cell[] cells;
        private ulong shownFallen;
        private int roomId = -1;
        private float nextMote;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isBatchMode || instance != null) return;
            var go = new GameObject("ArenaVoidView");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ArenaVoidView>();
        }

        public static void Fell(Vector3 from, Vector3 to)
        {
            if (Application.isBatchMode) return;
            Vfx.Embers(from + Vector3.up * 0.3f, 14, Violet, 4f, 0.07f, 0.9f);
            Sfx.Play(Sound.Shade, from, 0.9f, 0.6f);
            Vfx.Ring(to + Vector3.up * 0.05f, 1.2f, Violet, 0.6f);
            Vfx.Smoke(to + Vector3.up * 0.3f, 3, 0.6f, 1.4f);
            Sfx.Play(Sound.Whisper, to + Vector3.up, 0.7f, 0.7f);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, to) < 2f) local.AddShake(0.45f);
        }

        private void Update()
        {
            var director = DungeonDirector.Instance;
            var room = DungeonDirector.Layout?.BossRoom;
            if (director == null || !director.IsSpawned || room == null) { Forget(); return; }
            ulong fallen = director.ArenaVoid.Value, crack = director.ArenaCrack.Value;
            if (root == null || roomId != room.Id)
            {
                Forget();
                if ((fallen | crack) == 0 || director.LevelRoot == null) return;
                Make(room, director.LevelRoot);
            }

            for (int i = 0; i < cells.Length; i++)
            {
                bool down = (fallen & (1UL << i)) != 0, cracking = (crack & (1UL << i)) != 0;
                var cell = cells[i];
                var state = cell?.State ?? State.Solid;
                if (cracking && state == State.Solid) BeginCrack(i);
                else if (down && (state == State.Solid || state == State.Cracking || state == State.Rising)) BeginFall(i);
                else if (!down && !cracking && (state == State.Cracking || state == State.Falling || state == State.Fallen)) BeginRise(i);
                if (cells[i] != null) Animate(cells[i]);
            }
            if (fallen != shownFallen)
            {
                shownFallen = fallen;
                BuildRims(fallen);
            }
            if (fallen != 0 && Time.time >= nextMote) Motes(fallen);
        }

        private void Forget()
        {
            if (root != null) Destroy(root.gameObject);
            root = null;
            rims = null;
            cells = null;
            shownFallen = 0;
            roomId = -1;
        }

        private void Make(DungeonLayout.Room room, Transform levelRoot)
        {
            grid = DungeonDirector.GridOf(room);
            roomId = room.Id;
            root = new GameObject("ArenaVoid").transform;
            root.SetParent(levelRoot, false);
            cells = new Cell[grid.Count];
        }

        private Cell Ensure(int i)
        {
            if (cells[i] != null) return cells[i];
            var c = grid.Centre(i);
            var cell = new Cell { Home = c + Vector3.up * (0.015f - SlabThick / 2f) };
            var rng = new System.Random(i * 7349 + roomId * 31);
            float R() => (float)rng.NextDouble();

            cell.Pit = MeshKit.Pivot(root, "VoidPit", c);
            var hole = MeshKit.Part(cell.Pit, "Hole", MeshKit.Box(new Vector3(grid.CellX, 0.02f, grid.CellZ)), Mat.Dark, Vector3.up * 0.01f);
            ArtLibrary.Tint(hole.GetComponent<Renderer>(), Deep);
            var glow = MeshKit.Part(cell.Pit, "DeepGlow", FxSprite.QuadMesh, "Fx_light_01", Vector3.up * 0.025f, new Vector3(90f, R() * 360f, 0f), new Vector3(grid.CellX * 0.9f, grid.CellZ * 0.9f, 1f));
            ArtLibrary.Tint(glow.GetComponent<Renderer>(), new Color(Violet.r, Violet.g, Violet.b, 0.14f));
            foreach (var r in cell.Pit.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cell.Pit.gameObject.SetActive(false);

            cell.Slab = MeshKit.Pivot(root, "VoidSlab", cell.Home);
            var slab = MeshKit.Part(cell.Slab, "Slab", MeshKit.Box(new Vector3(grid.CellX - 0.05f, SlabThick, grid.CellZ - 0.05f)), Mat.Rift, Vector3.zero);
            ArtLibrary.Tint(slab.GetComponent<Renderer>(), SlabTint);
            var cracks = MeshKit.Pivot(cell.Slab, "Cracks", Vector3.up * (SlabThick / 2f + 0.006f));
            var hub = new Vector3((R() - 0.5f) * grid.CellX * 0.5f, 0f, (R() - 0.5f) * grid.CellZ * 0.5f);
            int arms = 5 + rng.Next(3);
            for (int a = 0; a < arms; a++)
            {
                float yaw = a * 360f / arms + (R() - 0.5f) * 30f;
                var heading = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                float reach = Mathf.Min(grid.CellX, grid.CellZ) * (0.35f + R() * 0.3f);
                var p = hub;
                for (int s = 0; s < 3; s++)
                {
                    float len = reach / 3f;
                    var bend = Quaternion.Euler(0f, (R() - 0.5f) * 40f, 0f) * heading;
                    MeshKit.Part(cracks, "Crack", MeshKit.Box(new Vector3(0.05f - s * 0.012f, 0.01f, len + 0.04f)), Mat.Glow, p + bend * (len / 2f), Quaternion.LookRotation(bend).eulerAngles);
                    p += bend * len;
                    heading = bend;
                }
            }
            foreach (var r in cracks.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MeshKit.MergeParts(cracks);
            cell.Glow = cracks.GetComponentsInChildren<Renderer>();
            foreach (var r in cell.Glow) ArtLibrary.SetGlow(r, Violet * 0.1f);
            cell.Tumble = new Vector3((R() - 0.5f) * 40f, (R() - 0.5f) * 30f, (R() - 0.5f) * 40f);
            cells[i] = cell;
            return cell;
        }

        private void BeginCrack(int i)
        {
            var cell = Ensure(i);
            cell.State = State.Cracking;
            cell.Since = Time.time;
            cell.Slab.gameObject.SetActive(true);
            cell.Slab.position = cell.Home;
            cell.Slab.rotation = Quaternion.identity;
            cell.Slab.localScale = Vector3.one;
            if (Time.time - lastRumble > 0.5f)
            {
                lastRumble = Time.time;
                Sfx.Play(Sound.Creak, cell.Home + Vector3.up, 0.8f, 0.4f);
                Sfx.Play(Sound.Rattle, cell.Home + Vector3.up * 0.5f, 0.6f, 0.45f);
            }
        }

        private void BeginFall(int i)
        {
            var cell = Ensure(i);
            if (cell.State == State.Solid) cell.Slab.position = cell.Home;
            cell.State = State.Falling;
            cell.Since = Time.time;
            cell.Slab.gameObject.SetActive(true);
            cell.Pit.gameObject.SetActive(true);
            foreach (var r in cell.Glow) ArtLibrary.SetGlow(r, Violet * 1.6f);
            var at = grid.Centre(i);
            Sfx.Play(Sound.Shatter, at + Vector3.up * 0.3f, 0.6f, 0.5f);
            if (Time.time - lastRumble > 0.3f)
            {
                lastRumble = Time.time;
                Sfx.Play(Sound.Slam, at, 0.8f, 0.4f);
            }
            Vfx.Smoke(at + Vector3.up * 0.2f, 3, Mathf.Min(grid.CellX, grid.CellZ) * 0.4f, 1.6f);
            Vfx.Embers(at + Vector3.up * 0.1f, 10, Violet, 3f, 0.06f, 1.2f);
            var local = NetworkPlayer.Local;
            if (local != null && grid.RectDistance(i, local.transform.position) < 3f) local.AddShake(0.3f);
        }

        private void BeginRise(int i)
        {
            var cell = cells[i];
            if (cell == null) return;
            cell.State = State.Rising;
            cell.Since = Time.time;
            cell.Slab.gameObject.SetActive(true);
            cell.Slab.rotation = Quaternion.identity;
            cell.Slab.localScale = Vector3.one;
        }

        private void Animate(Cell cell)
        {
            float t = Time.time - cell.Since;
            switch (cell.State)
            {
                case State.Cracking:
                {
                    float k = Mathf.Clamp01(t / Mathf.Max(0.3f, DungeonDirector.VoidWarnSeconds(DungeonDirector.Layout.Depth)));
                    float j = 0.004f + 0.02f * k;
                    cell.Slab.position = cell.Home + new Vector3(Random.Range(-j, j), Random.Range(0f, j), Random.Range(-j, j));
                    cell.Slab.rotation = Quaternion.Euler(Random.Range(-0.8f, 0.8f) * k, 0f, Random.Range(-0.8f, 0.8f) * k);
                    float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * (8f + 14f * k));
                    foreach (var r in cell.Glow) ArtLibrary.SetGlow(r, Violet * Mathf.Lerp(0.25f, 1.5f, k) * pulse);
                    if (Random.value < Time.deltaTime * 3f * k) Vfx.Smoke(cell.Home + new Vector3(Random.Range(-1f, 1f) * grid.CellX / 2f, 0.1f, Random.Range(-1f, 1f) * grid.CellZ / 2f), 1, 0.2f, 0.9f);
                    break;
                }
                case State.Falling:
                {
                    float k = Mathf.Clamp01(t / FallSeconds);
                    cell.Slab.position = cell.Home + Vector3.down * (9f * t * t);
                    cell.Slab.rotation = Quaternion.Euler(cell.Tumble * k);
                    cell.Slab.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, k);
                    if (k >= 1f)
                    {
                        cell.State = State.Fallen;
                        cell.Slab.gameObject.SetActive(false);
                    }
                    break;
                }
                case State.Rising:
                {
                    float k = Mathf.Clamp01(t / RiseSeconds);
                    float e = 1f - (1f - k) * (1f - k);
                    cell.Slab.position = cell.Home + Vector3.down * (3f * (1f - e));
                    foreach (var r in cell.Glow) ArtLibrary.SetGlow(r, Violet * 1.4f * (1f - k));
                    if (k >= 1f)
                    {
                        cell.State = State.Solid;
                        cell.Pit.gameObject.SetActive(false);
                        cell.Slab.gameObject.SetActive(false);
                        Vfx.Ring(cell.Home + Vector3.up * 0.1f, Mathf.Min(grid.CellX, grid.CellZ) * 0.5f, Violet, 0.5f);
                    }
                    break;
                }
            }
        }

        private void BuildRims(ulong fallen)
        {
            if (rims != null) Destroy(rims.gameObject);
            rims = MeshKit.Pivot(root, "VoidRims", Vector3.zero);
            if (fallen == 0) return;
            for (int i = 0; i < grid.Count; i++)
            {
                if ((fallen & (1UL << i)) == 0) continue;
                int c = i % grid.Cols, r = i / grid.Cols;
                var centre = grid.Centre(i);
                for (int side = 0; side < 4; side++)
                {
                    int nc = c + (side == 1 ? 1 : side == 3 ? -1 : 0), nr = r + (side == 0 ? 1 : side == 2 ? -1 : 0);
                    bool inside = nc >= 0 && nr >= 0 && nc < grid.Cols && nr < grid.Rows;
                    if (inside && (fallen & (1UL << (nr * grid.Cols + nc))) != 0) continue;
                    bool alongX = side == 0 || side == 2;
                    float span = alongX ? grid.CellX : grid.CellZ;
                    var normal = new Vector3(side == 1 ? 1f : side == 3 ? -1f : 0f, 0f, side == 0 ? 1f : side == 2 ? -1f : 0f);
                    var edge = centre + normal * ((alongX ? grid.CellZ : grid.CellX) / 2f);
                    var yaw = alongX ? 0f : 90f;
                    var seam = MeshKit.Part(rims, "Seam", MeshKit.Box(new Vector3(span, 0.02f, 0.07f)), Mat.Glow, edge - normal * 0.08f + Vector3.up * 0.022f, new Vector3(0f, yaw, 0f));
                    ArtLibrary.SetGlow(seam.GetComponent<Renderer>(), Violet * 1.2f);
                    for (float s = -span / 2f + 0.3f; s < span / 2f; s += 0.55f)
                    {
                        float jag = Mathf.Abs(Mathf.Sin((s + i) * 5.3f));
                        var lip = MeshKit.Part(rims, "Lip", MeshKit.Box(new Vector3(0.5f, 0.06f + jag * 0.08f, 0.16f + jag * 0.12f)), Mat.Voidstone,
                            edge + Quaternion.Euler(0f, yaw, 0f) * new Vector3(s, 0.03f, 0f) - normal * 0.02f, new Vector3(jag * 8f, yaw + jag * 14f, 0f));
                        ArtLibrary.Tint(lip.GetComponent<Renderer>(), SlabTint * 0.7f);
                    }
                }
            }
            foreach (var r in rims.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MeshKit.MergeParts(rims);
        }

        private void Motes(ulong fallen)
        {
            nextMote = Time.time + MoteEvery;
            var cam = ViewCamera.Current;
            if (cam == null) return;
            for (int tries = 0; tries < 4; tries++)
            {
                int i = Random.Range(0, grid.Count);
                if ((fallen & (1UL << i)) == 0) continue;
                var p = grid.Centre(i) + new Vector3(Random.Range(-0.45f, 0.45f) * grid.CellX, Random.Range(0.1f, 1.6f), Random.Range(-0.45f, 0.45f) * grid.CellZ);
                if ((p - cam.transform.position).sqrMagnitude > MoteRange * MoteRange) continue;
                Vfx.Speck(p, Violet);
                return;
            }
        }
    }
}
