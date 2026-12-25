using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class Breakable
    {
        public const float RubbleHealth = 140f, RubbleTierHealth = 24f, RubblePartyHealth = 0.35f, RubbleDepth = 1.6f, RubbleBashed = 3f, RubbleHeavyHit = 60f, RubbleHeavy = 1.5f;
        public static readonly Color RubbleStone = new Color(0.42f, 0.39f, 0.36f);

        public bool IsRubble => Type.Value == Kind.Rubble;

        private void SetUpRubble()
        {
            if (TryGetComponent<CapsuleCollider>(out var cap)) DestroyImmediate(cap);
            var box = gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(DungeonLayout.CorridorWidth, DungeonLayout.CorridorHeight - 0.1f, RubbleDepth);
            box.center = new Vector3(0f, box.size.y / 2f, 0f);
            health.InvalidateBody();
            if (!IsServer) return;
            var obstacle = gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.center = box.center;
            obstacle.size = box.size;
            obstacle.carving = true;
            health.IncomingModifiers.Add((d, from) => Health.InTagName == "Kick" || Health.InTagName == "Blast" ? d * RubbleBashed : d >= RubbleHeavyHit ? d * RubbleHeavy : d);
            health.DamagedServer += (lost, by) => RubbleHitRpc(health.Fraction);
        }

        private float RubbleMax(int players, float tier) => (RubbleHealth + RubbleTierHealth * tier) * (1f + RubblePartyHealth * (players - 1));

        [Rpc(SendTo.ClientsAndHost)]
        private void RubbleHitRpc(float left)
        {
            var at = transform.position + Vector3.up * 1.2f;
            Sfx.Play(Sound.Slam, at, 0.5f, 1.3f + 0.3f * (1f - left));
            Vfx.Smoke(at, 2, 0.5f, 1.4f);
            BoneBurst.Spawn(transform.position + Vector3.up * 0.8f, 0.5f, false, Mat.Rubble);
            var art = transform.Find("RubbleArt");
            if (art != null) art.localScale = new Vector3(1f, Mathf.Lerp(0.55f, 1f, left), 1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RubbleFallRpc()
        {
            var at = transform.position + Vector3.up * 1.5f;
            Sfx.Play(Sound.Slam, at, 1f, 0.7f);
            Sfx.Play(Sound.Shatter, at, 0.7f, 0.6f);
            for (int i = -1; i <= 1; i++) Vfx.Smoke(transform.position + transform.right * i * 1.4f + Vector3.up * 0.6f, 3, 0.9f, 2.6f);
            BoneBurst.Spawn(transform.position + Vector3.up, 1.4f, false, Mat.Rubble);
            var local = Player.NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < 12f) local.AddShake(0.35f);
        }

        private void BuildRubble()
        {
            var art = MeshKit.Pivot(transform, "RubbleArt", Vector3.zero);
            var rng = new System.Random((int)NetworkObjectId * 977 + 13);
            float R() => (float)rng.NextDouble();
            float w = DungeonLayout.CorridorWidth, h = DungeonLayout.CorridorHeight;
            var shades = new[] { RubbleStone * 0.72f, RubbleStone * 0.86f, RubbleStone, RubbleStone * 1.1f };
            for (float y = 0.25f; y < h; y += 0.44f)
            {
                float k = y / h;
                float thick = RubbleDepth * (1f - 0.45f * k) + 1.4f * (1f - k) * (1f - k);
                for (float x = -w / 2f + 0.2f; x < w / 2f; x += 0.5f + R() * 0.35f)
                    foreach (float face in new[] { -1f, 1f })
                    {
                        float s = Mathf.Lerp(0.5f, 0.95f, R());
                        var at = new Vector3(x, y + (R() - 0.5f) * 0.15f, face * (thick / 2f - s * 0.3f) + (R() - 0.5f) * 0.2f);
                        var euler = new Vector3(R() * 30f - 15f, R() * 50f - 25f, R() * 30f - 15f);
                        var size = new Vector3(s, s * (0.5f + R() * 0.3f), s * (0.6f + R() * 0.4f));
                        if (R() < 0.4f) PropKit.Block(art, "Stone", size, Mat.StoneWall, shades[rng.Next(4)], at, euler, s * 0.09f);
                        else PropKit.Put(art, "Stone", PropKit.Rock(rng.Next(12)), Mat.StoneWall, shades[rng.Next(4)], at, euler, size * 1.15f);
                    }
            }
            PropKit.Put(art, "Core", MeshKit.Box(new Vector3(w, h, RubbleDepth * 0.7f)), Mat.Rubble, Color.white, new Vector3(0f, h / 2f, 0f));
            var timber = new Color(0.35f, 0.26f, 0.2f);
            foreach (float side in new[] { -1f, 1f })
            {
                var euler = new Vector3(-60f + R() * 10f, side * 25f, 0f);
                var at = new Vector3(side * w * 0.18f, h * 0.48f, side * (RubbleDepth * 0.55f + 0.1f));
                PropKit.Block(art, "Beam", new Vector3(0.26f, 0.26f, h * 1.2f), Mat.Wood, timber, at, euler, 0.03f);
                var dir = Quaternion.Euler(euler) * Vector3.forward;
                for (int k = 0; k < 4; k++)
                    PropKit.Put(art, "Splinter", ItemKit.Thorn(0.05f, 0.25f + R() * 0.2f), Mat.Wood, timber * 1.15f, at + dir * h * 0.6f + Quaternion.Euler(euler) * new Vector3((k % 2 - 0.5f) * 0.14f, (k / 2 - 0.5f) * 0.14f, 0f),
                        (Quaternion.Euler(euler) * Quaternion.Euler(90f + (R() - 0.5f) * 30f, 0f, (R() - 0.5f) * 30f)).eulerAngles);
            }
            for (int i = 0; i < 24; i++)
            {
                float s = 0.12f + R() * 0.35f;
                PropKit.Put(art, "Chip", PropKit.Rock(rng.Next(12), 0.3f), Mat.StoneWall, shades[rng.Next(4)], new Vector3((R() - 0.5f) * w, s * 0.25f, (R() < 0.5f ? -1f : 1f) * (RubbleDepth / 2f + 0.4f + R() * 1.3f)),
                    new Vector3(0f, R() * 360f, R() * 20f), new Vector3(s, s * 0.6f, s));
            }
            MeshKit.MergeParts(art);
        }
    }
}
