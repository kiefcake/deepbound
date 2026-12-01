using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public static bool ForceRubble;

        private void SpawnRubble(DungeonLayout layout)
        {
            if (breakablePrefab == null || (TestMode && !ForceRubble)) return;
            foreach (var wall in layout.RubbleWalls) ServerSpawnRubble(wall.At, wall.Along);
        }

        public Breakable ServerSpawnRubble(Vector3 at, Vector3 along)
        {
            var obj = Instantiate(breakablePrefab, at, Quaternion.LookRotation(along));
            var b = obj.GetComponent<Breakable>();
            b.Type.Value = Breakable.Kind.Rubble;
            b.SetLootPrefab(lootPrefab);
            obj.Spawn(destroyWithScene: true);
            return b;
        }
    }
}
