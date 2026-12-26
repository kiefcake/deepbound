using System;
using System.Collections.Generic;
using Unity.Netcode;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        // A room holds at most one foe of each named seat: the heavy (Bone Brute, Sunderer) and the adept (Necromancer, Tormentor).
        private enum Seat : byte { Open, Heavy, Adept }

        private sealed class SpawnWeight
        {
            public Func<DungeonDirector, NetworkObject> Prefab;
            public float[] ByAct;
            public int FromDepth, Pack = 1;
            public float PackChance = 1f;
            public Seat Seat;
        }

        private const float ArcherWeight = 60f;

        // Weights, not chances: a pick divides by their sum, so a new kind thins the others instead of pushing the last ones out.
        private static readonly SpawnWeight[] SpawnWeights =
        {
            new SpawnWeight { Prefab = d => d.skeletonPrefab, ByAct = new[] { 30f, 10f, 6f, 5f, 5f } },
            new SpawnWeight { Prefab = d => d.ghoulPrefab, ByAct = new[] { 20f, 14f, 11f, 9f, 9f }, Pack = 2 },
            new SpawnWeight { Prefab = d => d.brutePrefab, ByAct = new[] { 7f, 8f, 7f, 7f, 7f }, Seat = Seat.Heavy },
            new SpawnWeight { Prefab = d => d.shieldbearerPrefab, ByAct = new[] { 5f, 12f, 9f, 8f, 8f } },
            new SpawnWeight { Prefab = d => d.slimePrefab, ByAct = new[] { 6f, 6f, 4f, 4f, 4f } },
            new SpawnWeight { Prefab = d => d.plaguebearerPrefab, ByAct = new[] { 7f, 7f, 6f, 5f, 5f } },
            new SpawnWeight { Prefab = d => d.wraithPrefab, ByAct = new[] { 5f, 7f, 7f, 7f, 7f } },
            new SpawnWeight { Prefab = d => d.lurkerPrefab, ByAct = new[] { 5f, 5f, 4f, 4f, 4f }, FromDepth = 1 },
            new SpawnWeight { Prefab = d => d.bonePiperPrefab, ByAct = new[] { 5f, 6f, 5f, 5f, 5f }, FromDepth = 1 },
            new SpawnWeight { Prefab = d => d.necromancerPrefab, ByAct = new[] { 0f, 8f, 7f, 7f, 7f }, Seat = Seat.Adept },
            new SpawnWeight { Prefab = d => d.entlingPrefab, ByAct = new[] { 0f, 6f, 5f, 4f, 4f }, Pack = 2, PackChance = 0.35f },
            new SpawnWeight { Prefab = d => d.hexerPrefab, ByAct = new[] { 0f, 6f, 6f, 5f, 5f } },
            new SpawnWeight { Prefab = d => d.magusPrefab, ByAct = new[] { 0f, 6f, 6f, 5f, 5f } },
            new SpawnWeight { Prefab = d => d.lampreyPrefab, ByAct = new[] { 0f, 5f, 5f, 4f, 4f } },
            new SpawnWeight { Prefab = d => d.lanternwightPrefab, ByAct = new[] { 0f, 5f, 5f, 4f, 0f } },
            new SpawnWeight { Prefab = d => d.hagPrefab, ByAct = new[] { 0f, 0f, 6f, 6f, 6f } },
            new SpawnWeight { Prefab = d => d.bearerPrefab, ByAct = new[] { 0f, 0f, 7f, 0f, 0f } },
            new SpawnWeight { Prefab = d => d.chainWardenPrefab, ByAct = new[] { 0f, 0f, 5f, 5f, 5f } },
            new SpawnWeight { Prefab = d => d.sundererPrefab, ByAct = new[] { 0f, 0f, 4f, 4f, 4f }, Seat = Seat.Heavy },
            new SpawnWeight { Prefab = d => d.tormentorPrefab, ByAct = new[] { 0f, 0f, 4f, 4f, 4f }, Seat = Seat.Adept },
            new SpawnWeight { Prefab = d => d.ringerPrefab, ByAct = new[] { 0f, 0f, 0f, 5f, 5f } },
            new SpawnWeight { Prefab = d => d.flagellantPrefab, ByAct = new[] { 0f, 0f, 0f, 8f, 0f } },
            new SpawnWeight { Prefab = d => d.acolytePrefab, ByAct = new[] { 0f, 0f, 0f, 6f, 6f } },
            new SpawnWeight { Prefab = d => d.splitterPrefab, ByAct = new[] { 0f, 0f, 0f, 0f, 9f } },
            new SpawnWeight { Prefab = d => d.abyssEyePrefab, ByAct = new[] { 0f, 0f, 0f, 0f, 7f } },
        };

        private float WeightOf(SpawnWeight w, int depth, bool hasBrute, bool hasNecro) =>
            depth < w.FromDepth || w.Prefab(this) == null || (w.Seat == Seat.Heavy && hasBrute) || (w.Seat == Seat.Adept && hasNecro) ? 0f : w.ByAct[Act(depth)];

        private NetworkObject PickFromTable(int depth, DungeonTheme theme, ref bool hasBrute, ref bool hasNecro, out int pack)
        {
            pack = 1;
            float archer = ArcherWeight * theme.ArcherChance, total = archer;
            foreach (var w in SpawnWeights) total += WeightOf(w, depth, hasBrute, hasNecro);
            float roll = UnityEngine.Random.value * total;
            foreach (var w in SpawnWeights)
            {
                float weight = WeightOf(w, depth, hasBrute, hasNecro);
                if (weight <= 0f || (roll -= weight) >= 0f) continue;
                if (w.Seat == Seat.Heavy) hasBrute = true;
                if (w.Seat == Seat.Adept) hasNecro = true;
                if (w.Pack > 1 && UnityEngine.Random.value < w.PackChance) pack = w.Pack;
                return w.Prefab(this);
            }
            return archerPrefab;
        }

        public Dictionary<NetworkObject, float> SpawnShares(int depth)
        {
            float archer = ArcherWeight * DungeonTheme.ForDepth(depth).ArcherChance, total = archer;
            foreach (var w in SpawnWeights) total += WeightOf(w, depth, false, false);
            var shares = new Dictionary<NetworkObject, float> { [archerPrefab] = archer / total };
            foreach (var w in SpawnWeights)
            {
                float weight = WeightOf(w, depth, false, false);
                if (weight > 0f) shares[w.Prefab(this)] = weight / total;
            }
            return shares;
        }

        public NetworkObject DebugRollTable(int depth)
        {
            bool brute = false, necro = false;
            return PickFromTable(depth, DungeonTheme.ForDepth(depth), ref brute, ref necro, out _);
        }
    }
}
