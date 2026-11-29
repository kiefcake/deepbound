using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const float DeadfallTrigger = 0.9f, DeadfallDelay = 0.85f, DeadfallFall = 0.4f, DeadfallRadius = 2.1f, DeadfallShare = 0.45f, DeadfallShove = 6f;

        public readonly NetworkVariable<ulong> DeadfallSprung = new NetworkVariable<ulong>();

        private readonly Dictionary<int, float> deadfallDue = new Dictionary<int, float>();
        private readonly List<int> deadfallReady = new List<int>();

        private bool Dropped(int i) => (DeadfallSprung.Value & (1UL << i)) != 0;

        private void ResetDeadfalls()
        {
            deadfallDue.Clear();
            if (IsServer) DeadfallSprung.Value = 0;
        }

        private void TickDeadfalls()
        {
            if (Layout == null || Layout.Deadfalls.Count == 0) return;
            if (deadfallDue.Count > 0)
            {
                deadfallReady.Clear();
                foreach (var kv in deadfallDue) if (Time.time >= kv.Value) deadfallReady.Add(kv.Key);
                foreach (int i in deadfallReady) { deadfallDue.Remove(i); ServerDropDeadfall(i); }
            }
            if (TestMode || Phase.Value != RunPhase.Exploring) return;
            float half = DungeonLayout.CorridorWidth / 2f;
            for (int i = 0; i < Layout.Deadfalls.Count; i++)
            {
                if (Dropped(i) || deadfallDue.ContainsKey(i)) continue;
                var d = Layout.Deadfalls[i];
                foreach (var p in PlayerLife.All)
                {
                    if (p == null || p.Downed.Value) continue;
                    var rel = p.transform.position - d.At;
                    if (Mathf.Abs(rel.y) > 2.5f || Mathf.Abs(Vector3.Dot(rel, d.Along)) > DeadfallTrigger) continue;
                    if (Mathf.Abs(Vector3.Dot(rel, Vector3.Cross(d.Along, Vector3.up))) > half) continue;
                    ServerTripDeadfall(i, p);
                    break;
                }
            }
        }

        public void ServerTripDeadfall(int i, PlayerLife by)
        {
            if (Layout == null || i < 0 || i >= Layout.Deadfalls.Count || Dropped(i) || deadfallDue.ContainsKey(i)) return;
            deadfallDue[i] = Time.time + DeadfallDelay;
            DeadfallWarnRpc(i);
            Progression.RunLog.Note("deadfall", "tripped", by);
        }

        private void ServerDropDeadfall(int i)
        {
            if (Layout == null || i >= Layout.Deadfalls.Count) return;
            DeadfallSprung.Value |= 1UL << i;
            var at = Layout.Deadfalls[i].At + Vector3.up * 0.5f;
            foreach (var h in CombatQuery.Circle(at, DeadfallRadius, Team.Players))
            {
                h.Unavoidable().ServerDamage(TrapBite(h) * (DeadfallShare / TrapHealthShare), at);
                var push = h.transform.position - at;
                push.y = 0f;
                if (h.TryGetComponent<KnockbackReceiver>(out var k)) k.KnockbackRpc(push.normalized * DeadfallShove + Vector3.up * 2f);
            }
            foreach (var h in CombatQuery.Circle(at, DeadfallRadius, Team.Enemies))
                h.ServerDamage(TrapHurt(150f + 40f * Tier(Layout.Depth)), at);
            ServerNoise(null, at, 16f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DeadfallWarnRpc(int i) => Art.DeadfallArt.Warn(i, DeadfallDelay, DeadfallFall);

        public int ServerDebugDeadfall(Vector3 at, Vector3 along)
        {
            if (Layout == null || Layout.Deadfalls.Count >= DungeonLayout.MaxDeadfalls) return -1;
            at.y = 0f;
            Layout.Deadfalls.Add(new DungeonLayout.Deadfall { At = at, Along = along });
            int i = Layout.Deadfalls.Count - 1;
            if (built != null) Art.DeadfallArt.Build(built.transform, Layout.Deadfalls[i], i);
            return i;
        }
    }
}
