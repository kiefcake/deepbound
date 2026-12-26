using System.Collections.Generic;
using System.Linq;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private void CheckFloorRegisters()
        {
            var marks = new HashSet<Component>(local.GetComponent<UI.Minimap>().DebugGather());
            var found = new HashSet<Component>(Spawned<Chest>().Concat(Spawned<Fountain>()).Concat(Spawned<LorePage>())
                .Concat(Spawned<Reliquary>()).Concat(Spawned<Lever>()).Concat(Spawned<CrackedWall>()));
            var listed = new HashSet<Component>(Breakable.All);
            var breakables = new HashSet<Component>(Spawned<Breakable>());
            Log("floor registers", "map marks " + marks.Count + " of " + found.Count + " found by a full search, breakables " + listed.Count + " of " + breakables.Count,
                found.Count > 0 && breakables.Count > 0 && marks.SetEquals(found) && listed.SetEquals(breakables) && Breakable.All.Count == listed.Count);
        }

        private static IEnumerable<Component> Spawned<T>() where T : Unity.Netcode.NetworkBehaviour =>
            FindObjectsByType<T>(FindObjectsSortMode.None).Where(t => t.IsSpawned);
    }
}
