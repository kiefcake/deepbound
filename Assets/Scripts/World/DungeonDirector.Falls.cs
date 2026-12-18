using System.Collections.Generic;
using Deepbound.Player;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const float FallSafeDrop = 6f, FallDamagePerMetre = 0.08f, FallDamageCap = 0.6f, FallingSpeed = 6f, VoidFloor = -36f, VoidGrace = 1.5f;

        private struct FallState { public float LastY, SteadyY, NoGroundSince; public bool Falling; }

        private readonly Dictionary<PlayerLife, FallState> falls = new Dictionary<PlayerLife, FallState>();
        private float nextFallSample;

        public static float FallDamageFraction(float drop) => drop <= FallSafeDrop ? 0f : Mathf.Min(FallDamageCap, (drop - FallSafeDrop) * FallDamagePerMetre);

        public static bool SoftLanding(DungeonLayout layout, Vector3 p)
        {
            if (layout == null || !DungeonLayout.Flooded(layout.Depth)) return false;
            var room = layout.RoomAt(p);
            return room != null && room.Feature == RoomFeature.Chasm && room.Pit.Contains(new Vector2(p.x, p.z));
        }

        public const float ArrivalGrace = 15f;
        private float floorBuiltAt;

        public void ServerDebugHoldArrival() => floorBuiltAt = Time.time;

        private bool Arrived(PlayerLife p) =>
            Time.time - floorBuiltAt > ArrivalGrace || (p.TryGetComponent<NetworkPlayer>(out var np) && np.ArrivedOn(Floor.Value));

        public static int FallsTaken { get; private set; }
        public static float LastFallDrop { get; private set; }

        private void TickFallDamage()
        {
            if (Time.time < nextFallSample) return;
            const float dt = 0.1f;
            nextFallSample = Time.time + dt;
            foreach (var p in PlayerLife.All)
            {
                if (p == null) continue;
                if (!Arrived(p)) { falls.Remove(p); continue; }
                float y = p.transform.position.y;
                if (!falls.TryGetValue(p, out var f)) f = new FallState { LastY = y, SteadyY = y };
                float vy = (y - f.LastY) / dt;
                f.LastY = y;
                if (Mathf.Abs(vy) > 45f || p.Downed.Value)
                {
                    f.Falling = false;
                    f.SteadyY = y;
                }
                else if (vy < -FallingSpeed) f.Falling = true;
                else if (f.Falling && vy > -1f)
                {
                    f.Falling = false;
                    float drop = f.SteadyY - y;
                    float share = SoftLanding(Layout, p.transform.position) ? 0f : FallDamageFraction(drop);
                    if (share > 0f)
                    {
                        FallsTaken++;
                        LastFallDrop = drop;
                        p.Health.Tag("fall").Unavoidable().ServerDamage(p.Health.Max.Value * share, p.transform.position);
                    }
                    f.SteadyY = y;
                }
                else if (!f.Falling && vy > -4.5f) f.SteadyY = y;
                falls[p] = f;
            }
        }

        private bool FellOutOfWorld(PlayerLife p, Vector3 at)
        {
            if (at.y < VoidFloor) return true;
            if (!falls.TryGetValue(p, out var f)) return false;
            bool ground = Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore);
            if (ground) f.NoGroundSince = 0f;
            else if (f.NoGroundSince <= 0f) f.NoGroundSince = Time.time;
            falls[p] = f;
            return !ground && Time.time - f.NoGroundSince > VoidGrace;
        }
    }
}
