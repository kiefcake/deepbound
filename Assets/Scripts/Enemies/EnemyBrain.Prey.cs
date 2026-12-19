using Deepbound.Combat;
using Deepbound.Player;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public const float IsolationRange = 8f, PreyThreatRate = 4f, PreyReach = 22f, PreyNoticeScale = 1.5f, BodyReach = 22f, BodyLookSeconds = 4f;

        public static Health ForceIsolated;

        private float nextBodyLook;
        private ulong huntedId = ulong.MaxValue;

        public int PreyHunts { get; private set; }
        public int BodyVisits { get; private set; }

        public static bool IsIsolated(PlayerLife who)
        {
            if (who == null || !who.Targetable) return false;
            if (ForceIsolated != null) return who.Health == ForceIsolated;
            bool anyStanding = false;
            foreach (var other in PlayerLife.All)
            {
                if (other == null || other == who || other.Downed.Value || !other.Health.IsAlive) continue;
                anyStanding = true;
                if ((other.transform.position - who.transform.position).sqrMagnitude <= IsolationRange * IsolationRange) return false;
            }
            return anyStanding;
        }

        public static bool IsRearmost(PlayerLife who, Vector3 from)
        {
            if (who == null) return false;
            float own = (who.transform.position - from).sqrMagnitude;
            foreach (var other in PlayerLife.All)
                if (other != null && other != who && other.Targetable && (other.transform.position - from).sqrMagnitude > own) return false;
            return true;
        }

        private void HuntIsolated(float dt)
        {
            if (!Thinks || IsBoss) return;
            if (target != null)
            {
                ulong prey = ulong.MaxValue;
                foreach (var p in PlayerLife.All)
                {
                    if (p == null || !IsIsolated(p) || FlatDistance(p.transform.position) > PreyReach) continue;
                    ServerAddThreat(p.NetworkObjectId, PreyThreatRate * dt);
                    prey = p.NetworkObjectId;
                }
                if (prey != huntedId && prey != ulong.MaxValue) PreyHunts++;
                huntedId = prey;
                return;
            }
            huntedId = ulong.MaxValue;
            if (Time.time < nextBodyLook || IsResting) return;
            nextBodyLook = Time.time + 1.5f;
            PlayerLife body = null;
            float best = BodyReach;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Downed.Value || p.Soul.Value) continue;
                float d = FlatDistance(p.transform.position);
                if (d < best) { best = d; body = p; }
            }
            if (body != null && ServerInvestigate(body.transform.position, BodyLookSeconds)) BodyVisits++;
        }
    }
}
