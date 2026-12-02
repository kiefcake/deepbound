using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Enemies;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const float CrustSeconds = 10f, CrustMelt = 2.5f, CrustThickness = 0.16f;

        public static readonly List<Floe> Crusts = new List<Floe>();

        public static bool OnCrust(Vector3 feet)
        {
            foreach (var c in Crusts)
            {
                var d = feet - c.At;
                if (d.y < -0.6f || d.y > 0.6f) continue;
                d.y = 0f;
                if (d.magnitude < c.Radius && c.Until > ClockNow) return true;
            }
            return false;
        }

        private static bool OverLavaPool(Vector3 at, out float surface)
        {
            surface = 0f;
            if (!MoltenNow) return false;
            var room = Layout.RoomAt(at, 0f);
            if (room == null || room.Feature != RoomFeature.Lavafield || !room.Low.Contains(new Vector2(at.x, at.z)) || DungeonLayout.OnRock(room, at)) return false;
            surface = room.Center.y - DungeonLayout.LavaSurface;
            return at.y < surface + 2.5f;
        }

        public bool ServerCrustLava(Vector3 at, float radius)
        {
            if (!IsServer || !OverLavaPool(at, out float surface)) return false;
            var centre = new Vector3(at.x, surface, at.z);
            foreach (var e in EnemyBrain.All)
            {
                if (e == null || e.IsDead || e is BossBrain) continue;
                var d = e.transform.position - centre;
                d.y = 0f;
                if (d.magnitude < radius + 0.5f && e.TryGetComponent<Health>(out var h)) h.ServerChill(3f);
            }
            CrustRpc(centre, radius, NetworkManager.ServerTime.Time + CrustSeconds);
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrustRpc(Vector3 centre, float radius, double until)
        {
            Crusts.Add(new Floe { At = centre, Radius = radius, Until = until });
            if (built != null) Art.LavaCrust.Make(built.transform, centre, radius, until);
        }

        private static void TickCrusts() => Crusts.RemoveAll(c => c.Until <= ClockNow);
    }
}
