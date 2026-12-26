using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    // A plain MonoBehaviour so it needs no prefab: it wears the omen's signs on every peer and ticks its server rules.
    public class OmenWorld : MonoBehaviour
    {
        private class Pool
        {
            public Transform Body;
            public Renderer Glow;
            public Vector3 At;
            public float Born, Drain;
        }

        private const float CornerFoot = 0.45f, CornerView = 1.3f;
        private const int CornersPerRoom = 2;

        private static OmenWorld instance;
        private readonly Dictionary<int, Pool> pools = new Dictionary<int, Pool>();
        private readonly List<GameObject> hoardModels = new List<GameObject>();
        private Transform signs;
        private Transform Signs => signs != null ? signs : signs = new GameObject("OmenSigns").transform;

        public static int PoolsShown => instance != null ? instance.pools.Count : 0;
        private ulong hoardsShown;
        private float nextAsh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var go = new GameObject("OmenWorld");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<OmenWorld>();
            DungeonDirector.ArenaBuilt += _ => instance.Dress();
            Health.ServerAnyDamaged += (h, lost, from) => { if (DungeonDirector.Instance != null) DungeonDirector.Instance.ServerOmenDamaged(h, lost, from); };
            Health.AnyDied += h => { var d = DungeonDirector.Instance; if (d != null && d.IsServer) d.ServerOmenDied(h); };
        }

        public static void AddPool(int id, Vector3 at)
        {
            if (instance == null) return;
            instance.pools[id] = instance.MakePool(at);
            Sfx.Play(Sound.Splash, at, 0.5f, 0.6f);
        }

        public static void EndPool(int id, bool drained)
        {
            if (instance == null || !instance.pools.TryGetValue(id, out var pool)) return;
            instance.pools.Remove(id);
            var red = DungeonDirector.OmenColor(Omen.BloodMoon);
            if (drained)
            {
                Vfx.Embers(pool.At + Vector3.up * 0.2f, 12, red, 2f, 0.05f, 0.7f);
                Sfx.Play(Sound.Drink, pool.At, 0.6f, 0.8f);
            }
            else
            {
                Vfx.Smoke(pool.At, 6, 0.6f, 1.4f);
                Sfx.Play(Sound.Rattle, pool.At, 0.9f, 0.8f);
            }
            if (pool.Body != null) Destroy(pool.Body.gameObject);
        }

        private void Dress()
        {
            if (signs != null) Destroy(signs.gameObject);
            pools.Clear();
            hoardModels.Clear();
            hoardsShown = 0;
            var layout = DungeonDirector.Layout;
            var omen = DungeonDirector.Current;
            if (layout == null || DungeonDirector.InLobby || omen == Omen.None) return;
            TintLights(layout, omen);
            if (omen == Omen.GlassBones) FillCorners(layout, (at, seed) => OmenArt.GlassCluster(Signs, at, seed, 1.5f));
            if (omen == Omen.Famine) FillCorners(layout, (at, seed) => OmenArt.HuskClump(Signs, at, seed, 1.45f));
            if (omen == Omen.Avarice)
                foreach (var at in DungeonDirector.HoardSpots(layout)) hoardModels.Add(OmenArt.Hoard(Signs, at, 1f));
        }

        private static void TintLights(DungeonLayout layout, Omen omen)
        {
            var (hue, share) = omen switch
            {
                Omen.BloodMoon => (new Color(1f, 0.2f, 0.12f), 1f),
                Omen.Famine => (new Color(0.62f, 0.66f, 0.42f), 0.8f),
                Omen.GlassBones => (new Color(0.5f, 0.8f, 1f), 0.65f),
                _ => (new Color(1f, 0.74f, 0.3f), 0.6f),
            };
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional || l.GetComponentInParent<NetworkObject>() != null || layout.RoomAt(l.transform.position, 1.5f) == null) continue;
                l.color = Color.Lerp(l.color, hue * l.color.maxColorComponent, share);
            }
        }

        private static void FillCorners(DungeonLayout layout, System.Action<Vector3, int> grow)
        {
            foreach (var room in layout.Rooms)
            {
                if (room.Kind == RoomKind.Boss || room.Cellar) continue;
                var b = room.Bounds;
                var corners = new[] { new Vector2(b.xMin, b.yMin), new Vector2(b.xMax, b.yMin), new Vector2(b.xMin, b.yMax), new Vector2(b.xMax, b.yMax) };
                int grown = 0;
                for (int i = 0; i < corners.Length && grown < CornersPerRoom; i++)
                {
                    int c = (room.Id + i) % corners.Length;
                    var inward = new Vector2(Mathf.Sign(room.Center.x - corners[c].x), Mathf.Sign(room.Center.z - corners[c].y));
                    var at = new Vector3(corners[c].x + inward.x * 0.7f, room.Center.y, corners[c].y + inward.y * 0.7f);
                    // Urns and casks would hide a sign behind them, both those standing here and those placed after it.
                    if (!Occupancy.Free(at, CornerFoot, Occupancy.Rule.Fixed & ~Occupancy.Rule.Foes) || !Occupancy.Free(at, CornerView, Occupancy.Rule.Things)) continue;
                    grown++;
                    Occupancy.Add(at, CornerView);
                    grow(at, room.Id * 4 + c);
                }
            }
        }

        private Pool MakePool(Vector3 at)
        {
            var body = new GameObject("BloodPool").transform;
            body.SetParent(Signs, false);
            body.position = at + Vector3.up * 0.02f;
            var disc = MeshKit.Lathe("omenPool", new[] { new Vector2(1f, 0f), new Vector2(0.92f, 0.015f), new Vector2(0f, 0.025f) }, 18);
            var blood = MeshKit.Part(body, "Blood", disc, Mat.Water, Vector3.zero, Vector3.zero, new Vector3(DungeonDirector.BloodPoolRadius, 1f, DungeonDirector.BloodPoolRadius * 0.85f));
            ArtLibrary.Tint(blood.GetComponent<Renderer>(), new Color(0.32f, 0.02f, 0.02f));
            var core = MeshKit.Part(body, "Core", disc, Mat.Glow, Vector3.up * 0.01f, Vector3.zero, new Vector3(0.45f, 1f, 0.4f));
            return new Pool { Body = body, Glow = core.GetComponent<Renderer>(), At = at, Born = Time.time };
        }

        private static bool Standing(Vector3 at, float radius)
        {
            foreach (var p in PlayerLife.All)
            {
                if (p == null || p.Downed.Value || p.Soul.Value) continue;
                var d = p.transform.position - at;
                if (Mathf.Abs(d.y) < 1.5f && new Vector2(d.x, d.z).sqrMagnitude < radius * radius) return true;
            }
            return false;
        }

        private void Update()
        {
            var d = DungeonDirector.Instance;
            if (d == null) return;
            d.ServerTickOmen(Time.deltaTime);
            if (signs == null) return;

            var red = DungeonDirector.OmenColor(Omen.BloodMoon);
            foreach (var pool in pools.Values)
            {
                if (pool.Body == null) continue;
                if (Standing(pool.At, DungeonDirector.BloodPoolRadius)) pool.Drain = Mathf.Min(1f, pool.Drain + Time.deltaTime / DungeonDirector.BloodDrainTime);
                float grow = Mathf.Clamp01((Time.time - pool.Born) / 0.4f);
                pool.Body.localScale = Vector3.one * Mathf.Max(0.05f, grow * (1f - pool.Drain));
                float ripen = Mathf.Clamp01((Time.time - pool.Born) / DungeonDirector.BloodRiseDelay);
                float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(3f, 14f, ripen));
                ArtLibrary.SetGlow(pool.Glow, red * Mathf.Lerp(0.25f, 1.8f, ripen * ripen) * (0.6f + 0.4f * beat));
            }

            if (hoardsShown != d.HoardsTaken.Value)
            {
                hoardsShown = d.HoardsTaken.Value;
                for (int i = 0; i < hoardModels.Count; i++)
                    if (hoardModels[i] != null && d.HoardTaken(i)) hoardModels[i].SetActive(false);
            }

            if (DungeonDirector.Current == Omen.Famine && Time.time >= nextAsh)
            {
                nextAsh = Time.time + 0.3f;
                var ash = new Color(0.45f, 0.42f, 0.38f);
                foreach (var p in PlayerLife.All)
                    if (p != null && d.IsStarving(p.OwnerClientId)) Vfx.Mote(p.transform.position, ash);
                var cam = ViewCamera.Current;
                if (cam != null) Vfx.Speck(cam.transform.position + cam.transform.forward * 3f + Random.insideUnitSphere * 2.5f + Vector3.up * 1.5f, ash);
            }
        }
    }
}
