using System.Collections.Generic;
using Deepbound.Combat;
using UnityEngine;

namespace Deepbound.Enemies
{
    public static class AiDanger
    {
        private struct Zone { public int Id; public Vector3 At; public float Radius, Until; }

        private static readonly List<Zone> zones = new List<Zone>();
        private static int nextId = 1;

        public static void Mark(Vector3 at, float radius, float seconds)
        {
            zones.RemoveAll(z => Time.time > z.Until);
            zones.Add(new Zone { Id = nextId++, At = at, Radius = radius, Until = Time.time + seconds });
        }

        public static void Clear() => zones.Clear();

        public static int At(Vector3 p, Health self)
        {
            foreach (var z in zones)
            {
                if (Time.time > z.Until) continue;
                var d = p - z.At; d.y = 0f;
                if (d.sqrMagnitude < z.Radius * z.Radius && Mathf.Abs(p.y - z.At.y) < 2.5f) return z.Id;
            }
            foreach (var slick in World.OilSlick.All)
            {
                if (slick == null || !slick.Burning) continue;
                var d = p - slick.transform.position; d.y = 0f;
                if (d.sqrMagnitude < World.OilSlick.Radius * World.OilSlick.Radius) return 100000 + (int)slick.NetworkObjectId;
            }
            if (Player.ClericKit.InConsecration(p)) return 200000;
            if (self != null && Health.InPlagueCloud != null && Health.InPlagueCloud(self)) return 300000;
            return 0;
        }
    }
}
