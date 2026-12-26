using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public abstract class ArenaBossBrain : BossBrain
    {
        public readonly NetworkVariable<byte> Role = new NetworkVariable<byte>();
        public bool IsEcho => Role.Value != 0;

        public override bool OpensAct => true;
        protected override bool ClaimsActiveOnSpawn => !IsEcho;
        protected bool Engaged { get; private set; }
        protected override bool Reaches(PlayerLife p) => p != null && InRoom(p.transform.position, 1.5f);

        public bool InRoom(Vector3 at, float slack) =>
            Mathf.Abs(at.x - RoomCenter.x) <= RoomSize.x / 2f + slack && Mathf.Abs(at.z - RoomCenter.z) <= RoomSize.y / 2f + slack;

        public Vector3 RoomCenter { get; set; }
        public Vector2 RoomSize { get; set; } = new Vector2(16f, 16f);
        protected float RoomRadius => Mathf.Max(4f, Mathf.Min(RoomSize.x, RoomSize.y) / 2f - 2f);

        protected ArenaBossBrain Master;
        public Health MasterHealth => Master != null ? Master.Health : null;

        public static readonly List<string> EchoHits = new List<string>();

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Role.OnValueChanged += (_, now) => { if (IsEcho) YieldActive(Master); OnRoleChanged(); };
            if (IsEcho) OnRoleChanged();
            if (IsServer)
                health.IncomingModifiers.Insert(0, (dmg, from) =>
                {
                    if (!IsEcho || dmg >= KillDamage) return dmg;
                    if (World.DungeonDirector.TestMode && EchoHits.Count < 12)
                        EchoHits.Add(Health.NameOf(health.LastHitFrom) + (Health.InTagName != null ? " (" + Health.InTagName + ")" : "") + " " + dmg.ToString("F0") + " from " + Vector3.Distance(from, transform.position).ToString("F1") + " m");
                    if (!shattered) EchoHit(dmg, from);
                    return 0f;
                });
        }

        public override void ServerWake()
        {
            base.ServerWake();
            Engaged = true;
            OnEngaged();
        }

        protected virtual void OnEngaged() { }

        protected override Vector3 ChaseDestination(float distanceToTarget)
        {
            var p = base.ChaseDestination(distanceToTarget);
            float hx = Mathf.Max(1f, RoomSize.x / 2f - 1.2f), hz = Mathf.Max(1f, RoomSize.y / 2f - 1.2f);
            p.x = Mathf.Clamp(p.x, RoomCenter.x - hx, RoomCenter.x + hx);
            p.z = Mathf.Clamp(p.z, RoomCenter.z - hz, RoomCenter.z + hz);
            return p;
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            base.Update();
        }

        protected override bool ArenaBounds(out Vector3 centre, out Vector2 size)
        {
            centre = RoomCenter;
            size = RoomSize;
            return true;
        }

        protected override void OnDied(Health h)
        {
            base.OnDied(h);
            if (!IsServer) return;
            Engaged = false;
            foreach (var e in echoes.ToArray()) if (e != null && e.IsSpawned) e.Shatter(false);
            echoes.Clear();
        }

        protected readonly List<ArenaBossBrain> echoes = new List<ArenaBossBrain>();

        public int EchoCount => echoes.Count;
        protected ArenaBossBrain SpawnEcho(byte role, Vector3 at)
        {
            if (minionPrefab == null) return null;
            at = World.DropSpots.Stand(transform.position, at, 0.4f, 1.2f);
            var obj = World.DungeonDirector.ServerSpawnEntering(minionPrefab, at, transform.rotation, 0f, 0f);
            var echo = obj.GetComponent<ArenaBossBrain>();
            echo.NoLoot = true;
            echo.Master = this;
            echo.Role.Value = role;
            echo.Dormant = false;
            echo.RoomCenter = RoomCenter;
            echo.RoomSize = RoomSize;
            echo.ServerScale(scaledPlayers, scaledDepth);
            echo.ServerAggroNearest();
            echoes.Add(echo);
            return echo;
        }

        protected virtual void EchoHit(float dmg, Vector3 from) { }

        private bool shattered;

        public void Shatter(bool backlash)
        {
            if (!IsServer || !IsSpawned || shattered) return;
            shattered = true;
            ShatterFxRpc(transform.position + Vector3.up * 1.2f, backlash);
            if (backlash)
                foreach (var p in CombatQuery.Circle(transform.position, 3.2f, Team.Players))
                    p.ServerDamage(damage * 0.8f, transform.position + Vector3.up, NetworkObjectId);
            if (Master != null) Master.echoes.Remove(this);
            NetworkObject.Despawn();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShatterFxRpc(Vector3 at, bool backlash)
        {
            Sfx.Play(Sound.Shatter, at, 1f, backlash ? 0.8f : 1.2f);
            Vfx.Embers(at, 22, backlash ? new Color(0.85f, 0.75f, 1f) : new Color(0.5f, 0.45f, 0.6f), 5f, 0.07f, 0.8f);
            if (backlash) Vfx.Ring(at - Vector3.up * 1.15f, 3.2f, new Color(0.85f, 0.75f, 1f), 0.4f);
        }

        protected virtual void OnRoleChanged() { }

        protected Vector3 RandomInRoom(float margin)
        {
            float r = Mathf.Max(1f, RoomRadius - margin);
            var p = RoomCenter + new Vector3(Random.Range(-r, r), 0f, Random.Range(-r, r));
            return UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : RoomCenter;
        }

        public void Warp(Vector3 to)
        {
            if (agent != null && agent.enabled) agent.Warp(to); else transform.position = to;
        }

        protected static Renderer TintPart(GameObject g, Color c) { var r = g.GetComponent<Renderer>(); ArtLibrary.Tint(r, c); return r; }
        protected static Renderer GlowPart(GameObject g, Color c) { var r = g.GetComponent<Renderer>(); ArtLibrary.SetGlow(r, c); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return r; }
    }
}
