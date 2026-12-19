using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public const float CoreScale = 1.2f, CoreBuffRadius = 16f, CoreBuffSeconds = 1.3f, RoutChance = 0.5f, RoutSeconds = 7f, RoutFalter = 0.9f, RoutStep = 9f;
        public static readonly Color CoreColor = new Color(0.85f, 0.65f, 1f);

        public readonly NetworkVariable<bool> CoreFlag = new NetworkVariable<bool>();

        private readonly List<EnemyBrain> screen = new List<EnemyBrain>();
        private float nextCoreTick, routUntil;
        private bool coreDressed;

        public bool IsCore => CoreFlag.Value;
        public bool Routing => Time.time < routUntil;
        public int Routed { get; private set; }
        public int ScreenSize => screen.Count;
        public float AttackReach => attackRange;

        private void WatchCore()
        {
            CoreFlag.OnValueChanged += (_, now) => DressCore(now);
            DressCore(CoreFlag.Value);
        }

        private void DressCore(bool on)
        {
            if (!on || Rig == null || coreDressed || IsBoss) return;
            coreDressed = true;
            Grow(CoreScale);
            Rig.GlowColor = CoreColor;
            Rig.Menace = 1f;
            var capsule = GetComponent<CapsuleCollider>();
            CoreHalo.Attach(transform, capsule != null ? capsule.height : 2f, CoreColor);
        }

        public void ServerMakeCore(IEnumerable<EnemyBrain> followers)
        {
            if (!IsServer || IsBoss || IsDead) return;
            screen.Clear();
            foreach (var f in followers) if (f != null && f != this) screen.Add(f);
            CoreFlag.Value = true;
            DressCore(true);
        }

        private void ServerTickCore()
        {
            if (!CoreFlag.Value || IsDead || Time.time < nextCoreTick) return;
            nextCoreTick = Time.time + 0.5f;
            for (int i = screen.Count - 1; i >= 0; i--)
            {
                var e = screen[i];
                if (e == null || e.IsDead) { screen.RemoveAt(i); continue; }
                if (FlatDistance(e.transform.position) <= CoreBuffRadius) e.ServerBanner(CoreBuffSeconds);
            }
        }

        private void ServerCoreFell()
        {
            int fled = 0;
            foreach (var e in screen)
            {
                if (e == null || e.IsDead) continue;
                e.bannerUntil = 0f;
                e.busyUntil = Mathf.Max(e.busyUntil, Time.time + RoutFalter);
                if (e.IsBoss || e.Elite.Value || e.IsChampion || Random.value >= RoutChance) continue;
                e.ServerRout();
                fled++;
            }
            Routed = fled;
            screen.Clear();
            CoreFellRpc(transform.position);
        }

        public void ServerRout()
        {
            if (!IsServer || IsDead) return;
            CancelWindup();
            target = null;
            routUntil = Time.time + RoutSeconds;
            PlayActionRpc(RigAction.Alarm, 0.5f);
        }

        private void TickRout()
        {
            target = null;
            agent.isStopped = false;
            agent.speed *= 1.25f;
            if (Time.time < repathAt) return;
            repathAt = Time.time + 0.5f;
            PlayerLife nearest = null;
            float best = float.MaxValue;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                float d = FlatDistance(p.transform.position);
                if (d < best) { best = d; nearest = p; }
            }
            var away = nearest != null ? transform.position - nearest.transform.position : transform.forward;
            away.y = 0f;
            away = away.sqrMagnitude < 0.01f ? transform.forward : away.normalized;
            for (int i = 0; i < 5; i++)
            {
                var dir = Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 40f, 0f) * away;
                if (!NavMesh.SamplePosition(transform.position + dir * RoutStep, out var hit, 2f, NavMesh.AllAreas)) continue;
                agent.SetDestination(hit.position);
                return;
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CoreFellRpc(Vector3 at)
        {
            Sfx.Play(Sound.BoneBreak, at + Vector3.up, 1f, 0.7f);
            Vfx.Ring(at + Vector3.up * 0.05f, CoreBuffRadius * 0.5f, CoreColor, 0.7f);
            Vfx.Embers(at + Vector3.up * 1.6f, 18, CoreColor, 4f, 0.06f, 0.8f);
        }
    }
}
