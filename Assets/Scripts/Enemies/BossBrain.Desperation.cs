using UnityEngine;

namespace Deepbound.Enemies
{
    public abstract partial class BossBrain
    {
        public const float DesperationHealth = 0.08f, DesperationLead = 2.8f, DesperationHit = 1f, DesperationRetry = 0.5f, DesperationPatience = 3f;

        private bool desperationSpent, desperationForced;
        private float desperationRetryAt, desperationWaitFrom = -1f;

        protected virtual string DesperationName => null;
        protected virtual string DesperationLine => "";
        protected virtual bool BeginDesperation() => false;
        protected virtual void ClearForDesperation()
        {
            AbortCombo();
            attacking = false;
            castUntil = Mathf.Min(castUntil, Time.time);
        }

        public bool HasDesperation => DesperationName != null;
        public bool DesperationFired => desperationSpent;
        public int DesperationCasts { get; private set; }

        public string DesperationHold => desperationSpent ? "spent" : health.Fraction >= DesperationHealth ? "health " + health.Fraction.ToString("F2")
            : gatesPassed < GateCount ? "gates " + gatesPassed + "/" + GateCount : pendingGate >= 0 ? "gate pending" : Dormant ? "dormant" : InEntrance ? "entrance" : Immune ? "immune"
            : IsStunned ? "stunned" : Broken.Value ? "broken" : Punished ? "punished" : Dashing ? "dashing" : !TacticsFree ? "busy" : target == null ? "no target" : "begin refused";

        public bool ServerDebugDesperation()
        {
            if (!IsServer || IsDead || !HasDesperation) return false;
            desperationForced = true;
            desperationRetryAt = 0f;
            gatesPassed = GateCount;
            pendingGate = -1;
            health.ServerSetFraction(DesperationHealth * 0.9f);
            return true;
        }

        private void TickDesperation()
        {
            if (desperationSpent || DesperationName == null || Time.time < desperationRetryAt) return;
            if (World.DungeonDirector.TestMode && !desperationForced) return;
            if (health.Fraction >= DesperationHealth || gatesPassed < GateCount || pendingGate >= 0) return;
            if (Dormant || InEntrance || Immune) return;
            if (!TacticsFree)
            {
                if (desperationWaitFrom < 0f) desperationWaitFrom = Time.time;
                if (Time.time - desperationWaitFrom < DesperationPatience) return;
                if (IsStunned || Broken.Value || Punished || Dashing) return;
                ClearForDesperation();
                AbortTactics();
            }
            desperationRetryAt = Time.time + DesperationRetry;
            if (target == null) target = PickTarget() ?? NearestStanding(transform.position)?.Health;
            if (target == null || !BeginDesperation()) return;
            desperationSpent = true;
            DesperationCasts++;
            RoarRpc();
            Taunt(DesperationLine);
        }

        private bool Sheltered(float at, Vector3 p)
        {
            foreach (var s in zones)
                if (s.Safe && Mathf.Abs(s.At - at) < 0.01f && ZoneHolds(s, p)) return true;
            return false;
        }

        private bool UnsafeStillAt(float at, int except)
        {
            for (int j = 0; j < zones.Count; j++)
                if (j != except && !zones[j].Safe && Mathf.Abs(zones[j].At - at) < 0.01f) return true;
            return false;
        }

        protected Vector3 DesperationArena(out Vector2 half)
        {
            ArenaBounds(out var centre, out var size);
            if (size.x < 10f || size.y < 10f) size = new Vector2(Mathf.Max(size.x, 24f), Mathf.Max(size.y, 24f));
            centre.y = transform.position.y;
            half = size * 0.5f - Vector2.one * 0.4f;
            return centre;
        }
    }
}
