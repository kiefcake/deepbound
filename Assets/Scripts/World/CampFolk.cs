using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public enum FolkId : byte { Silas = 0, Hobb = 1, Aldric = 2, Vey = 3, Corwin = 4, Bones = 5, Peddler = 6, Brann = 7, Ysolde = 8, Marta = 9 }

    public class CampFolk : NetworkBehaviour
    {
        public readonly NetworkVariable<byte> Who = new NetworkVariable<byte>();
        private Vector3 home;
        private bool homeSet;

        private void Update()
        {
            if (!IsServer || !DungeonDirector.InLobby) return;
            if (!homeSet) { home = transform.position; homeSet = true; }
            var who = (FolkId)Who.Value;
            if (!FolkRounds.Walks(who)) return;
            var pose = FolkRounds.At(who);
            transform.position = pose.Away ? pose.Position + (home.y - pose.Position.y) * Vector3.up : home;
        }
    }
}
