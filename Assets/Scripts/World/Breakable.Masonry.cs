using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class Breakable
    {
        public const float MasonryHealth = 90f, MasonryTierHealth = 20f, MasonryPartyHealth = 0.3f;
        public static readonly Vector3 MasonrySize = new Vector3(2.6f, 1.5f, 1.8f);
        private static readonly Color MasonryStone = new Color(0.56f, 0.5f, 0.46f);
        private static readonly Color MasonryDark = new Color(0.36f, 0.32f, 0.3f);

        private void SetUpMasonry()
        {
            if (TryGetComponent<CapsuleCollider>(out var cap)) DestroyImmediate(cap);
            var box = gameObject.AddComponent<BoxCollider>();
            box.size = MasonrySize;
            box.center = new Vector3(0f, MasonrySize.y / 2f, 0f);
            health.InvalidateBody();
            if (!IsServer) return;
            var obstacle = gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.center = box.center;
            obstacle.size = box.size;
            obstacle.carving = true;
            health.IncomingModifiers.Add((d, from) => Health.InTagName == "Kick" || Health.InTagName == "Blast" ? d * RubbleBashed : d >= RubbleHeavyHit ? d * RubbleHeavy : d);
            health.DamagedServer += (lost, by) => MasonryHitRpc(health.Fraction);
        }

        private float MasonryMax(int players, float tier) => (MasonryHealth + MasonryTierHealth * tier) * (1f + MasonryPartyHealth * (players - 1));

        [Rpc(SendTo.ClientsAndHost)]
        private void MasonryHitRpc(float left)
        {
            var at = transform.position + Vector3.up * 1f;
            Sfx.Play(Sound.Slam, at, 0.45f, 1.35f + 0.3f * (1f - left));
            Vfx.Smoke(at, 2, 0.5f, 1.2f);
            BoneBurst.Spawn(at, 0.45f, false, Mat.Rubble);
            var art = transform.Find("MasonryArt");
            if (art != null) art.localScale = new Vector3(1f, Mathf.Lerp(0.6f, 1f, left), 1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MasonryFallRpc()
        {
            var at = transform.position + Vector3.up;
            Sfx.Play(Sound.Slam, at, 0.9f, 0.8f);
            Sfx.Play(Sound.Shatter, at, 0.6f, 0.7f);
            Vfx.Smoke(at, 5, 1.2f, 2.2f);
            BoneBurst.Spawn(at, 1.1f, false, Mat.Rubble);
        }

        private void BuildMasonry()
        {
            var art = MeshKit.Pivot(transform, "MasonryArt", Vector3.zero);
            var rng = new System.Random((int)NetworkObjectId * 613 + 7);
            float R() => (float)rng.NextDouble();
            float lean = 8f + R() * 8f;

            var block = MeshKit.Part(art, "Ashlar", MeshKit.Box(new Vector3(1.9f, 1.1f, 1.4f)), Mat.Royal, new Vector3(-0.2f, 0.48f, 0.05f), new Vector3(lean, R() * 20f - 10f, -lean * 0.6f));
            ArtLibrary.Tint(block.GetComponent<Renderer>(), MasonryStone);
            var chamfer = MeshKit.Part(art, "AshlarEdge", MeshKit.Box(new Vector3(1.94f, 0.12f, 0.16f)), Mat.Royal, new Vector3(-0.2f, 1.0f, 0.7f), new Vector3(lean, 0f, -lean * 0.6f));
            ArtLibrary.Tint(chamfer.GetComponent<Renderer>(), MasonryStone * 1.12f);

            var slab = MeshKit.Part(art, "Slab", MeshKit.Box(new Vector3(1.5f, 0.32f, 1.25f)), Mat.Royal, new Vector3(0.85f, 0.55f, -0.15f), new Vector3(0f, 15f + R() * 20f, 34f + R() * 10f));
            ArtLibrary.Tint(slab.GetComponent<Renderer>(), MasonryStone * 0.92f);

            var drum = MeshKit.Part(art, "ColumnDrum", MeshKit.Cylinder(0.42f, 0.42f, 0.85f, 12), Mat.Royal, new Vector3(-0.55f, 0.42f, -0.75f), new Vector3(90f, R() * 60f + 60f, 0f));
            ArtLibrary.Tint(drum.GetComponent<Renderer>(), MasonryStone * 1.05f);
            for (int f = 0; f < 6; f++)
            {
                float a = f * 60f;
                var flute = MeshKit.Part(drum.transform, "Flute", MeshKit.Box(new Vector3(0.06f, 0.86f, 0.05f)), Mat.Royal, new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.41f, 0.425f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.41f), new Vector3(0f, a, 0f));
                ArtLibrary.Tint(flute.GetComponent<Renderer>(), MasonryDark);
            }

            var cornice = MeshKit.Pivot(art, "Cornice", new Vector3(0.5f, 0.16f, 0.82f), new Vector3(0f, -20f - R() * 30f, 6f));
            var moulding = MeshKit.Part(cornice, "Moulding", MeshKit.Box(new Vector3(1.3f, 0.26f, 0.36f)), Mat.Royal, Vector3.zero);
            ArtLibrary.Tint(moulding.GetComponent<Renderer>(), MasonryStone * 1.1f);
            MeshKit.Part(cornice, "Gilt", MeshKit.Box(new Vector3(1.32f, 0.06f, 0.38f)), Mat.Gold, new Vector3(0f, 0.06f, 0f));
            MeshKit.Part(cornice, "Dentil", MeshKit.Box(new Vector3(1.28f, 0.08f, 0.3f)), Mat.Royal, new Vector3(0f, -0.15f, 0.02f));

            for (int i = 0; i < 16; i++)
            {
                float a = R() * Mathf.PI * 2f, r = 1.1f + R() * 0.9f, s = 0.12f + R() * 0.28f;
                var chip = MeshKit.Part(art, "Chip", MeshKit.Box(new Vector3(s, s * 0.55f, s * (0.7f + R() * 0.5f))), Mat.Royal,
                    new Vector3(Mathf.Cos(a) * r, s * 0.25f, Mathf.Sin(a) * r * 0.8f), new Vector3(R() * 25f, R() * 360f, R() * 25f));
                ArtLibrary.Tint(chip.GetComponent<Renderer>(), Color.Lerp(MasonryDark, MasonryStone, R()));
            }
            MeshKit.MergeParts(art);
        }
    }
}
