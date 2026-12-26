using System.Collections.Generic;
using System.Linq;
using Deepbound.Enemies;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private const int EliteRolls = 2000, PickRolls = 400, ShareRolls = 4000;
        private const float LeastShare = 0.02f;

        private void CheckEliteRolls()
        {
            var expected = new HashSet<EliteAffix>
            {
                EliteAffix.Warded, EliteAffix.Vampiric, EliteAffix.Volatile, EliteAffix.Frenzied,
                EliteAffix.Gravebound, EliteAffix.Hushing, EliteAffix.Concussive, EliteAffix.Emberbound,
            };
            var rolled = new HashSet<EliteAffix>();
            for (int i = 0; i < EliteRolls; i++) rolled.Add(EliteAffixes.Roll());
            var untagged = rolled.Where(a => EliteAffixes.Tag(a).Length == 0).ToList();
            Log("elite rolls", "rolled " + string.Join(", ", rolled) + ", without a label [" + string.Join(", ", untagged) + "]", rolled.SetEquals(expected) && untagged.Count == 0);
        }

        private void CheckSpawnPicks()
        {
            var dd = DungeonDirector.Instance;
            var known = new HashSet<GameObject>(dd.AllEnemyPrefabs().Select(b => b.gameObject));
            var faults = new HashSet<string>();
            var kinds = new HashSet<string>();
            for (int depth = 0; depth < DungeonDirector.FloorsPerRun * 2; depth++)
                foreach (var (source, prefab) in dd.DebugSpawnPicks(depth, PickRolls))
                {
                    if (prefab == null) faults.Add(source + " at depth " + depth + " picked nothing");
                    else if (!known.Contains(prefab.gameObject) || !net.NetworkConfig.Prefabs.Contains(prefab.gameObject)) faults.Add(source + " at depth " + depth + " picked " + prefab.name + ", not a registered foe");
                    else kinds.Add(prefab.name);
                }
            Log("spawn picks", kinds.Count + " kinds picked, faults [" + string.Join("; ", faults) + "]", kinds.Count > 0 && faults.Count == 0);
        }

        private void CheckNetworkIds() => Log("network ids", "reused after a despawn " + net.NetworkConfig.RecycleNetworkIds, !net.NetworkConfig.RecycleNetworkIds);

        private void CheckSpawnShares()
        {
            var dd = DungeonDirector.Instance;
            var faults = new List<string>();
            var seen = new HashSet<string>();
            float least = 1f;
            for (int depth = 0; depth < DungeonDirector.FloorsPerRun; depth++)
            {
                // A molten floor is all devils and never reads this table.
                if (DungeonLayout.Molten(depth)) continue;
                var shares = dd.SpawnShares(depth);
                float total = shares.Values.Sum();
                if (Mathf.Abs(total - 1f) > 0.001f) faults.Add("depth " + depth + " adds up to " + total.ToString("P1"));
                var rolled = new Dictionary<Unity.Netcode.NetworkObject, int>();
                for (int i = 0; i < ShareRolls; i++)
                {
                    var pick = dd.DebugRollTable(depth);
                    rolled[pick] = rolled.TryGetValue(pick, out int n) ? n + 1 : 1;
                }
                foreach (var pair in shares)
                {
                    seen.Add(pair.Key.name);
                    least = Mathf.Min(least, pair.Value);
                    float share = rolled.TryGetValue(pair.Key, out int n) ? n / (float)ShareRolls : 0f;
                    if (pair.Value < LeastShare || share < LeastShare * 0.5f) faults.Add(pair.Key.name + " at depth " + depth + ": " + pair.Value.ToString("P1") + ", rolled " + share.ToString("P1"));
                }
            }
            var lost = new[] { "WitheringHag", "Bellringer", "StandardBearer", "Flagellant", "AbyssalSplitter", "ChainWarden", "ChoirAcolyte", "AbyssEye" }.Where(k => !seen.Contains(k)).ToList();
            Log("spawn shares", seen.Count + " kinds, smallest share " + least.ToString("P1") + ", never offered [" + string.Join(", ", lost) + "], faults [" + string.Join("; ", faults) + "]", faults.Count == 0 && lost.Count == 0);
        }
    }
}
