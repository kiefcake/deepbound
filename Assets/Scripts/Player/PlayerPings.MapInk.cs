using System.Collections.Generic;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Player
{
    public partial class PlayerPings
    {
        public const int MaxStrokesEach = 24, MaxStrokePoints = 64;
        public const float InkStep = 0.7f, InkGap = 0.2f;

        public struct InkStroke
        {
            public ulong Owner;
            public Vector2[] Points;
            public Color Color;
        }

        public static readonly List<InkStroke> Ink = new List<InkStroke>();
        private static int inkArena = int.MinValue;
        private float nextInkAt;

        public static void SyncInkArena()
        {
            if (inkArena == DungeonDirector.ArenaId) return;
            inkArena = DungeonDirector.ArenaId;
            Ink.Clear();
        }

        public static int StrokesOf(ulong owner)
        {
            int n = 0;
            foreach (var s in Ink) if (s.Owner == owner) n++;
            return n;
        }

        public void SendStroke(List<Vector2> points)
        {
            if (!IsOwner || points.Count < 2) return;
            InkRpc(points.ToArray());
        }

        public void ClearMyInk()
        {
            if (IsOwner) InkClearRpc();
        }

        [Rpc(SendTo.Server)]
        private void InkRpc(Vector2[] points) => ServerInk(points);

        public bool ServerInk(Vector2[] points)
        {
            if (!IsServer || points == null || points.Length < 2 || Time.time < nextInkAt) return false;
            nextInkAt = Time.time + InkGap;
            if (points.Length > MaxStrokePoints) System.Array.Resize(ref points, MaxStrokePoints);
            InkShowRpc(points);
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void InkShowRpc(Vector2[] points)
        {
            SyncInkArena();
            if (StrokesOf(NetworkObjectId) >= MaxStrokesEach)
                for (int i = 0; i < Ink.Count; i++)
                    if (Ink[i].Owner == NetworkObjectId) { Ink.RemoveAt(i); break; }
            Ink.Add(new InkStroke { Owner = NetworkObjectId, Points = points, Color = player != null ? player.SlotColor : Color.white });
            if (player != null && !IsOwner) Art.Sfx.Play2D(Art.Sound.PageTurn, 0.15f);
        }

        [Rpc(SendTo.Server)]
        private void InkClearRpc() => InkClearedRpc();

        [Rpc(SendTo.ClientsAndHost)]
        private void InkClearedRpc() => Ink.RemoveAll(s => s.Owner == NetworkObjectId);
    }
}
