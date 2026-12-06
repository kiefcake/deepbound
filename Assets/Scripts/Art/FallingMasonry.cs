using Deepbound.Combat;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class FallingMasonry : MonoBehaviour
    {
        private const float Fall = 0.5f, Linger = 0.7f, Sink = 0.6f, ShakeRange = 14f;
        private static readonly Color Dust = new Color(0.78f, 0.7f, 0.58f, 0.6f);
        private static readonly Color DustTint = new Color(0.85f, 0.75f, 0.55f, 0.24f);
        private static readonly Color Stone = new Color(0.9f, 0.84f, 0.76f);

        private Vector3 floor;
        private float radius, warn, ceiling, born, nextDust;
        private Transform load;
        private Transform[] pieces;
        private Vector3[] offsets, spins;
        private bool landed;
        private float landedAt;

        public static void Spawn(Transform parent, Vector3 at, float radius, float warn, float ceiling)
        {
            if (Application.isBatchMode || parent == null) return;
            var go = new GameObject("FallingMasonry");
            go.transform.SetParent(parent, true);
            var m = go.AddComponent<FallingMasonry>();
            m.floor = Vfx.Floor(at);
            m.radius = radius;
            m.warn = warn;
            m.ceiling = Mathf.Max(ceiling, m.floor.y + 4f);
            m.born = Time.time;
            go.transform.position = m.floor;
            m.Build();
        }

        private void OnEnable() => DungeonDirector.ArenaShiftsEnded += Stop;
        private void OnDisable() => DungeonDirector.ArenaShiftsEnded -= Stop;
        private void Stop()
        {
            if (landed) return;
            Telegraph.Cancel(this);
            Destroy(gameObject);
        }

        private void Build()
        {
            Telegraph.Show(floor + Vector3.up * 0.02f, radius, warn, this, DustTint);
            var rng = new System.Random(GetInstanceID());
            float R() => (float)rng.NextDouble();

            load = MeshKit.Pivot(transform, "MasonryLoad", Vector3.up * (ceiling - floor.y - 0.4f));
            var specs = new[]
            {
                (size: new Vector3(1.6f, 0.95f, 1.25f), at: Vector3.zero),
                (size: new Vector3(0.9f, 0.5f, 0.7f), at: new Vector3(0.9f, 0.6f, 0.3f)),
                (size: new Vector3(0.6f, 0.4f, 0.55f), at: new Vector3(-0.8f, 1.1f, -0.4f)),
                (size: new Vector3(1.2f, 0.24f, 0.32f), at: new Vector3(0.1f, 1.5f, 0.6f)),
            };
            pieces = new Transform[specs.Length];
            offsets = new Vector3[specs.Length];
            spins = new Vector3[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                var piece = MeshKit.Pivot(load, "Piece", specs[i].at, new Vector3(R() * 30f, R() * 360f, R() * 30f));
                var block = MeshKit.Part(piece, "Block", MeshKit.Box(specs[i].size), i == 3 ? Mat.Royal : Mat.Ashlar, Vector3.zero);
                ArtLibrary.Tint(block.GetComponent<Renderer>(), Stone * (0.85f + R() * 0.25f));
                if (i == 3) MeshKit.Part(piece, "Gilt", MeshKit.Box(new Vector3(specs[i].size.x + 0.02f, 0.05f, specs[i].size.z + 0.02f)), Mat.Gold, Vector3.up * 0.05f);
                if (i == 0)
                    for (int e = 0; e < 4; e++)
                        ArtLibrary.Tint(MeshKit.Part(piece, "Bevel", MeshKit.Box(new Vector3(e < 2 ? 1.64f : 0.1f, 0.1f, e < 2 ? 0.1f : 1.29f)), Mat.Ashlar,
                            new Vector3(e == 2 ? -0.8f : e == 3 ? 0.8f : 0f, 0.47f, e == 0 ? -0.62f : e == 1 ? 0.62f : 0f)).GetComponent<Renderer>(), Stone * 1.12f);
                pieces[i] = piece;
                offsets[i] = specs[i].at;
                spins[i] = new Vector3(R() - 0.5f, R() - 0.5f, R() - 0.5f) * 220f;
            }
            load.gameObject.SetActive(false);

            Sfx.Play(Sound.Creak, transform.position + Vector3.up * (ceiling - floor.y), 0.9f, 0.45f);
            Sfx.Play(Sound.Rattle, transform.position + Vector3.up * (ceiling - floor.y - 1f), 0.5f, 0.5f);
            FxSprite.Decal("dirt_01", floor, radius * 0.4f, radius * 1.4f, warn + 1.5f, new Color(0.3f, 0.26f, 0.2f, 0.45f), 8f);
        }

        private void Update()
        {
            float t = Time.time - born;
            if (!landed)
            {
                if (Time.time >= nextDust)
                {
                    nextDust = Time.time + Mathf.Lerp(0.16f, 0.05f, t / warn);
                    var top = floor + new Vector3(Random.Range(-0.6f, 0.6f) * radius, ceiling - floor.y - 0.2f, Random.Range(-0.6f, 0.6f) * radius);
                    FxSprite.Billboard(FxSprite.AnySmoke, top, Vector3.down * Random.Range(2.5f, 4f), 1.4f, 0.3f, 1.1f, Dust, Random.Range(-30f, 30f), 0.6f);
                    if (Random.value < 0.5f) Vfx.Embers(top, 2, Dust, 1.5f, 0.06f, 1.2f);
                }
                float fallStart = warn - Fall;
                if (t < fallStart) return;
                load.gameObject.SetActive(true);
                float k = Mathf.Clamp01((t - fallStart) / Fall);
                float height = Mathf.Lerp(ceiling - floor.y - 0.4f, 0.48f, k * k);
                load.localPosition = Vector3.up * height;
                for (int i = 0; i < pieces.Length; i++)
                {
                    pieces[i].localPosition = Vector3.Lerp(offsets[i], new Vector3(offsets[i].x * 1.6f, -0.2f + i * 0.12f, offsets[i].z * 1.6f), k * k);
                    pieces[i].Rotate(spins[i] * Time.deltaTime * (1f - k), Space.Self);
                }
                if (k >= 1f) Land();
                return;
            }
            float since = Time.time - landedAt;
            if (since > Linger) load.localPosition = Vector3.up * (0.48f - (since - Linger) / Sink * 1.6f);
            if (since > Linger + Sink) Destroy(gameObject);
        }

        private void Land()
        {
            landed = true;
            landedAt = Time.time;
            var at = floor + Vector3.up * 0.3f;
            Sfx.Play(Sound.Slam, at, 1f, 0.55f);
            Sfx.Play(Sound.Shatter, at, 0.8f, 0.55f);
            Sfx.Play(Sound.BoneBreak, at, 0.6f, 0.45f);
            Vfx.Smoke(at, 8, radius * 0.8f, 2.4f);
            Vfx.Ring(floor + Vector3.up * 0.05f, radius * 1.2f, Dust, 0.5f);
            Vfx.Embers(at, 20, Dust, 6f, 0.08f, 0.9f);
            BoneBurst.Spawn(at + Vector3.up * 0.3f, 1.4f, false, Mat.Ashlar);
            FxSprite.Scorch(floor, radius * 0.7f);
            var local = NetworkPlayer.Local;
            if (local == null) return;
            float d = Vector3.Distance(local.transform.position, floor);
            if (d < ShakeRange) local.AddShake(0.45f * (1f - d / ShakeRange));
        }
    }
}
