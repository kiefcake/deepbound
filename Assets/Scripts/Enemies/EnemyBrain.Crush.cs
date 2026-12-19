using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public const float CrushMinWindup = 0.95f, CrushKnock = 8f, ChargedShotWindup = 0.7f, ChargedShotShare = 0.8f;

        private bool crushTelling;

        public int HeavyHits { get; protected set; }

        protected bool CrushLanding => currentMove == Move.Heavy;

        public static bool CrushInTests;

        protected float CrushHit => World.DungeonDirector.TestMode && !CrushInTests ? damage * 1.8f : Difficulty.Crush(scaledPlayersBase, depthForLoot);

        protected float StrikeDamage => CrushLanding ? CrushHit : damage;

        protected virtual bool OwnsCrushTell => false;

        private void TellCrush()
        {
            if (!CrushLanding || OwnsCrushTell || RangedPose != RigAction.None) return;
            crushTelling = true;
            CrushConeRpc(transform.position + Vector3.up * 0.05f, transform.forward, MoveReach, MoveArc, Mathf.Max(0.1f, strikeAt - Time.time));
        }

        protected void TellChargedShot(float seconds)
        {
            if (target == null) return;
            var from = transform.position + Vector3.up * 0.05f;
            var dir = target.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            crushTelling = true;
            CrushLineRpc(from, dir.normalized, dir.magnitude + 4f, seconds);
        }

        protected void ClearCrushTell() => crushTelling = false;

        protected void EndCrushTell()
        {
            if (!crushTelling) return;
            crushTelling = false;
            CrushCancelRpc();
        }

        protected void LandCrush(Vector3 at)
        {
            HeavyHits++;
            crushTelling = false;
            ImpactThudRpc(at);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrushConeRpc(Vector3 apex, Vector3 dir, float reach, float arc, float seconds)
        {
            Telegraph.ShowCone(apex, dir, arc, reach, seconds, this);
            Sfx.Play(Sound.Growl, apex + Vector3.up * 1.4f, 0.6f, 0.65f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrushLineRpc(Vector3 from, Vector3 dir, float length, float seconds)
        {
            Telegraph.ShowLine(from, dir, length, 1.3f, seconds, this);
            Sfx.Play(Sound.Bow, from + Vector3.up * 1.4f, 0.5f, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrushCancelRpc() => Telegraph.Cancel(this);
    }
}
