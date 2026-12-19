using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class SirenHuskBrain : EnemyBrain
    {
        [SerializeField] private float songCooldown = 10f;
        public const float SongSeconds = 2.5f, SongReach = 17f, SongMinRange = 4.5f, PullStop = 2.8f, PullSpeed = 3.2f, PullEvery = 0.1f, BreakFraction = 0.08f, BreakStagger = 1.6f;
        public static readonly Color SongColor = new Color(0.55f, 1f, 0.9f);

        private float nextSong, songEnd = -1f, nextPull, nextPulse;

        public bool Singing => songEnd > 0f;
        public int Songs { get; private set; }
        public int Broken { get; private set; }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (!IsServer) return;
            nextSong = Time.time + 3f;
            health.DamagedServer += OnHit;
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (Time.time < nextSong || distanceToTarget < SongMinRange || distanceToTarget > SongReach || target == null) return false;
            if (!CombatQuery.ClearLine(Mouth, target)) return false;
            BeginSong();
            return true;
        }

        private Vector3 Mouth => transform.position + Vector3.up * 1.5f;

        private void BeginSong()
        {
            Songs++;
            nextSong = Time.time + SongSeconds + songCooldown;
            songEnd = Time.time + SongSeconds;
            nextPull = Time.time;
            nextPulse = Time.time;
            busyUntil = songEnd + 0.4f;
            agent.isStopped = true;
            PlayActionRpc(RigAction.Sing, SongSeconds);
            TellSpecial(SongSeconds);
            SongRpc(SongSeconds);
        }

        public void ServerDebugSing() => BeginSong();

        private void OnHit(float lost, ulong by)
        {
            if (!Singing || lost < health.Max.Value * BreakFraction) return;
            EndSong();
            Broken++;
            BrokenRpc();
            ServerStun(BreakStagger);
        }

        private void EndSong()
        {
            songEnd = -1f;
            busyUntil = Time.time + 0.3f;
        }

        public override void ServerStun(float seconds)
        {
            if (Singing) { EndSong(); CancelRpc(); }
            base.ServerStun(seconds);
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead && Singing) TickSong();
            base.Update();
        }

        private void TickSong()
        {
            if (Time.time >= songEnd) { EndSong(); return; }
            if (Time.time >= nextPulse)
            {
                nextPulse = Time.time + 0.5f;
                PulseRpc();
            }
            if (Time.time < nextPull) return;
            nextPull = Time.time + PullEvery;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                var to = transform.position - p.transform.position;
                to.y = 0f;
                float d = to.magnitude;
                if (d <= PullStop || d > SongReach) continue;
                if (!CombatQuery.ClearLine(Mouth, p.Health)) continue;
                if (p.TryGetComponent<KnockbackReceiver>(out var kb)) kb.KnockbackRpc(to / d * PullSpeed);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SongRpc(float seconds)
        {
            Telegraph.Show(transform.position, PullStop, seconds, this);
            Sfx.Play(Sound.Pipe, Mouth, 0.9f, 1.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PulseRpc()
        {
            Vfx.Ring(transform.position + Vector3.up * 0.1f, 5f, SongColor, 0.6f);
            Vfx.Ring(transform.position + Vector3.up * 1.4f, 2f, SongColor, 0.4f);
            Sfx.Play(Sound.Whisper, Mouth, 0.5f, 1.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CancelRpc() => Telegraph.Cancel(this);

        [Rpc(SendTo.ClientsAndHost)]
        private void BrokenRpc()
        {
            Telegraph.Cancel(this);
            Sfx.Play(Sound.Shatter, Mouth, 0.9f, 1.3f);
            Vfx.Embers(Mouth, 14, SongColor, 4f, 0.05f, 0.6f);
        }
    }
}
