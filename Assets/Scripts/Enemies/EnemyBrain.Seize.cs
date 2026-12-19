using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public const float GrabCooldown = 12f, SeizeRecovery = 0.9f;

        protected PlayerDebuffs seizing;
        private float nextGrab;

        public bool Seizing => seizing != null;
        public int Seizures { get; private set; }

        protected void ResetGrabCooldown() => nextGrab = 0f;

        protected bool CanGrab => seizing == null && !IsDead && Time.time >= nextGrab && !IsStunned;

        public static bool SeizeInTests;

        protected bool BeginSeize(Health victim, byte kind)
        {
            if (World.DungeonDirector.TestMode && !SeizeInTests) return false;
            if (!CanGrab || victim == null || !victim.TryGetComponent<PlayerDebuffs>(out var deb) || !deb.ServerSeize(NetworkObjectId, kind)) return false;
            seizing = deb;
            Seizures++;
            nextGrab = Time.time + GrabCooldown;
            return true;
        }

        protected bool SeizeHolds()
        {
            if (seizing == null) return false;
            if (seizing.SeizedBy.Value != NetworkObjectId || IsStunned || IsDead) { EndSeize(); return false; }
            return true;
        }

        private void ReleaseSeizure()
        {
            if (seizing == null) return;
            seizing.ServerReleaseSeize(NetworkObjectId);
            seizing = null;
        }

        protected void EndSeize()
        {
            if (seizing == null) return;
            var held = seizing;
            seizing = null;
            held.ServerReleaseSeize(NetworkObjectId);
            if (IsDead || !IsSpawned) return;
            busyUntil = Time.time + SeizeRecovery;
            PlayActionRpc(RigAction.Stagger, SeizeRecovery * 0.8f);
        }
    }
}
