using System.Collections.Generic;
using Deepbound.Player;
using UnityEngine;

namespace Deepbound.Combat
{
    public sealed class ExpandingRing
    {
        public const float HalfWidth = 0.8f, JumpHeight = 0.45f;
        private const float Overrun = 1f;

        public readonly Vector3 Origin;
        private readonly float start, speed, reach;
        private readonly HashSet<ulong> struck = new HashSet<ulong>();
        private SweptBand band;

        public ExpandingRing(Vector3 origin, float speed, float max, float start)
        {
            Origin = origin;
            this.speed = speed;
            this.start = start;
            reach = max + Overrun;
        }

        public bool Started => Time.time >= start;
        public bool Spent => band.Front >= reach;

        // Call once per frame, before Strikes.
        public void Advance() => band.Advance(Mathf.Min((Time.time - start) * speed, reach));

        public bool Strikes(PlayerLife p, out Vector3 outward, float below = float.PositiveInfinity)
        {
            outward = Vector3.zero;
            if (p == null || !p.Targetable || struck.Contains(p.NetworkObjectId)) return false;
            var d = p.transform.position - Origin;
            if (d.y > JumpHeight || d.y < -below) return false;
            d.y = 0f;
            if (!band.Covers(d.magnitude, HalfWidth)) return false;
            struck.Add(p.NetworkObjectId);
            outward = d.normalized;
            return true;
        }
    }
}
