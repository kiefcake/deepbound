using System.Collections.Generic;
using Unity.Netcode;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        private const int DebugFormationPosts = 8;

        public IEnumerable<(string source, NetworkObject prefab)> DebugSpawnPicks(int depth, int rolls)
        {
            var theme = DungeonTheme.ForDepth(depth);
            for (int i = 0; i < rolls; i++)
            {
                bool brute = i % 2 == 0, necro = i % 2 == 0;
                yield return ("table", PickEnemy(depth, theme, ref brute, ref necro, out _));
                yield return ("ledge", PickHighGround(depth));
                foreach (var kind in CoreKinds)
                    if (CoreAvailable(kind, depth)) yield return ("core " + kind, CorePrefab(kind, depth));
            }
            foreach (var formation in new[] { Formation.ShieldWall, Formation.Horde, Formation.Coven })
            {
                bool brute = false, necro = false;
                for (int post = 0; post < DebugFormationPosts; post++) yield return ("formation " + formation, FormationPick(formation, post, depth, ref brute, ref necro, out _));
            }
            bool packBrute = false, packNecro = false;
            yield return ("formation " + Formation.Pack, FormationPick(Formation.Pack, 0, depth, ref packBrute, ref packNecro, out _));
        }
    }
}
