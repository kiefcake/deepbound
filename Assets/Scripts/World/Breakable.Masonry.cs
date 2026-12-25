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

            var blockEuler = new Vector3(lean, R() * 20f - 10f, -lean * 0.6f);
            var blockAt = new Vector3(-0.2f, 0.48f, 0.05f);
            var blockRot = Quaternion.Euler(blockEuler);
            PropKit.Block(art, "Ashlar", new Vector3(1.9f, 1.1f, 1.4f), Mat.Royal, MasonryStone, blockAt, blockEuler, 0.06f);
            PropKit.Arcade(art, "Panel", blockAt + blockRot * new Vector3(0f, 0f, 0.7f), blockRot, 2, 1.5f, 0.8f, Mat.Royal, MasonryDark);
            PropKit.Moulding(art, "AshlarEdge", blockAt + blockRot * new Vector3(0f, 0.5f, 0.7f), blockRot, 1.94f, 0.1f, 0.12f, Mat.Royal, MasonryStone * 1.12f);
            PropKit.Moulding(art, "AshlarEdge", blockAt + blockRot * new Vector3(0f, -0.48f, 0.7f), blockRot * Quaternion.Euler(0f, 0f, 180f), 1.94f, 0.08f, 0.1f, Mat.Royal, MasonryStone * 1.05f);

            var slabEuler = new Vector3(0f, 15f + R() * 20f, 34f + R() * 10f);
            var slabAt = new Vector3(0.85f, 0.55f, -0.15f);
            PropKit.Block(art, "Slab", new Vector3(1.5f, 0.32f, 1.25f), Mat.Royal, MasonryStone * 0.92f, slabAt, slabEuler, 0.04f);
            for (int k = 0; k < 7; k++)
                PropKit.Block(art, "Dentil", new Vector3(0.12f, 0.1f, 0.1f), Mat.Royal, MasonryStone * 0.85f, slabAt + Quaternion.Euler(slabEuler) * new Vector3(-0.6f + k * 0.2f, -0.2f, 0.58f), slabEuler, 0.015f);

            var drumEuler = new Vector3(90f, R() * 60f + 60f, 0f);
            var drum = MeshKit.Pivot(art, "ColumnDrum", new Vector3(-0.55f, 0.42f, -0.75f), drumEuler);
            PropKit.Put(drum, "Shaft", ItemKit.Tube(0.42f, 0.42f, 0.85f, 10), Mat.Royal, MasonryStone * 1.05f, Vector3.zero);
            PropKit.Put(drum, "Bed", ItemKit.Tube(0.36f, 0.36f, 0.87f, 8), Mat.Royal, MasonryDark, Vector3.down * 0.01f);
            for (int f = 0; f < 10; f++)
            {
                float a = f * 36f;
                PropKit.Put(drum, "Flute", PropKit.Bevel(new Vector3(0.07f, 0.86f, 0.04f), 0.012f), Mat.Royal, MasonryDark, new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.405f, 0.425f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.405f), new Vector3(0f, a, 0f));
            }
            PropKit.Put(drum, "Dowel", ItemKit.Tube(0.06f, 0.06f, 0.08f, 6), Mat.Steel, PropKit.Iron, Vector3.up * 0.84f);

            var cornice = MeshKit.Pivot(art, "Cornice", new Vector3(0.5f, 0.16f, 0.82f), new Vector3(0f, -20f - R() * 30f, 6f));
            PropKit.Block(cornice, "Moulding", new Vector3(1.3f, 0.2f, 0.3f), Mat.Royal, MasonryStone * 1.1f, Vector3.down * 0.02f, default, 0.025f);
            PropKit.Moulding(cornice, "Ogee", new Vector3(0f, 0.08f, 0.15f), Quaternion.identity, 1.32f, 0.08f, 0.1f, Mat.Royal, MasonryStone * 1.15f);
            PropKit.Block(cornice, "Gilt", new Vector3(1.32f, 0.04f, 0.38f), Mat.Gold, ItemKit.Gold * 0.85f, new Vector3(0f, 0.1f, 0.02f), default, 0.01f);
            for (int k = 0; k < 9; k++)
                PropKit.Block(cornice, "Dentil", new Vector3(0.07f, 0.08f, 0.07f), Mat.Royal, MasonryStone, new Vector3(-0.58f + k * 0.145f, -0.15f, 0.12f), default, 0.01f);

            for (int i = 0; i < 18; i++)
            {
                float a = R() * Mathf.PI * 2f, r = 1.1f + R() * 0.9f, s = 0.12f + R() * 0.28f;
                PropKit.Put(art, "Chip", PropKit.Rock(rng.Next(12), 0.28f), Mat.Royal, Color.Lerp(MasonryDark, MasonryStone, R()),
                    new Vector3(Mathf.Cos(a) * r, s * 0.22f, Mathf.Sin(a) * r * 0.8f), new Vector3(R() * 25f, R() * 360f, R() * 25f), new Vector3(s, s * 0.55f, s * (0.7f + R() * 0.5f)));
            }
            MeshKit.MergeParts(art);
        }
    }
}
