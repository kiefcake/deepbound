using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public class LanternwightBrain : EnemyBrain
    {
        public enum LampState : byte { Hoisted, Dropped, Relit, Spent }

        public const float LampFraction = 0.15f, RelightSeconds = 6f, StandRadius = 1.7f, SnuffSeconds = 1.5f, FleePace = 1.4f, RehoistRange = 1.6f, DouseStagger = 0.6f;

        private static readonly List<LanternwightBrain> wights = new List<LanternwightBrain>();

        public readonly NetworkVariable<Vector3> DropAt = new NetworkVariable<Vector3>();
        public readonly NetworkVariable<byte> Lamp = new NetworkVariable<byte>((byte)LampState.Hoisted);

        private Transform lantern, floorLantern;
        private WeakPoint lampPoint;
        private Light floorLight;
        private Renderer floorFlame;
        private float lampDamage, relightAt, snuff, nextRepath;
        private Vector3 sconce;

        public LampState State => (LampState)Lamp.Value;
        public int Douses { get; private set; }
        public int Relights { get; private set; }

        public Vector3 LampPoint => State == LampState.Relit ? DropAt.Value : lantern != null ? lantern.position : transform.position + Vector3.up * 1.7f;

        public Vector3 FlameAt => lampPoint != null ? lampPoint.transform.position : LampPoint;

        protected override float SpeedScale => State == LampState.Dropped || State == LampState.Relit ? FleePace : 1f;

        public static bool Shelters(Vector3 at)
        {
            foreach (var w in wights)
            {
                if (w == null || !w.IsSpawned || w.IsDead || w.State == LampState.Dropped || w.State == LampState.Spent) continue;
                var d = w.LampPoint - at;
                if (Mathf.Abs(d.y) > 4f) continue;
                d.y = 0f;
                if (d.sqrMagnitude <= LanternReach * LanternReach) return true;
            }
            return false;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            wights.Add(this);
            if (Rig != null && Rig.ArmR != null)
            {
                lantern = Rig.ArmR.Find("Grip/" + CharacterArt.LanternStaffName + "/" + CharacterArt.LanternName);
                if (lantern != null) lampPoint = lantern.GetComponentInChildren<WeakPoint>(true);
            }
            Lamp.OnValueChanged += (_, now) => ShowLamp((LampState)now);
            ShowLamp(State);
            if (IsServer) health.DamagedServer += OnHit;
        }

        public override void OnNetworkDespawn()
        {
            wights.Remove(this);
            if (floorLantern != null) Destroy(floorLantern.gameObject);
            base.OnNetworkDespawn();
        }

        public override void OnDestroy()
        {
            wights.Remove(this);
            if (floorLantern != null) Destroy(floorLantern.gameObject);
            base.OnDestroy();
        }

        private void ShowLamp(LampState state)
        {
            if (lantern != null) lantern.gameObject.SetActive(state == LampState.Hoisted);
            bool onFloor = state != LampState.Hoisted;
            if (!onFloor)
            {
                if (floorLantern != null) Destroy(floorLantern.gameObject);
                floorLantern = null;
                return;
            }
            if (floorLantern == null)
            {
                var root = new GameObject("DroppedLantern").transform;
                var lamp = CharacterArt.BuildLantern(root, CharacterArt.LanternName, new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0f, 84f), false);
                floorLantern = root;
                floorLight = lamp.GetComponentInChildren<Light>();
                floorFlame = lamp.Find("Flame").GetComponent<Renderer>();
            }
            floorLantern.position = DropAt.Value;
            bool lit = state == LampState.Relit;
            floorLight.enabled = lit;
            ArtLibrary.SetGlow(floorFlame, CharacterArt.LampColor * (lit ? 1.4f : 0.1f));
        }

        private void OnHit(float lost, ulong by)
        {
            if (State != LampState.Hoisted || lampPoint == null || !HitZones.StruckWeak(lampPoint)) return;
            lampDamage += lost;
            LampFlickerRpc();
            if (lampDamage >= health.Max.Value * LampFraction) Douse();
        }

        private void Douse()
        {
            Douses++;
            var from = LampPoint;
            DropAt.Value = NavMesh.SamplePosition(from, out var hit, 3f, NavMesh.AllAreas) ? hit.position : transform.position;
            Lamp.Value = (byte)LampState.Dropped;
            relightAt = Time.time + RelightSeconds;
            snuff = 0f;
            sconce = NearestSconce();
            busyUntil = Time.time + DouseStagger;
            agent.isStopped = true;
            PlayActionRpc(RigAction.Scramble, DouseStagger + 0.2f);
            DouseRpc(DropAt.Value);
        }

        private Vector3 NearestSconce()
        {
            var best = transform.position;
            float bestSq = 25f * 25f;
            foreach (var torch in Torch.All)
            {
                if (torch == null) continue;
                var d = torch.transform.position - transform.position;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq < 9f || sq >= bestSq) continue;
                bestSq = sq;
                best = torch.transform.position;
            }
            return NavMesh.SamplePosition(best, out var hit, 3f, NavMesh.AllAreas) ? hit.position : best;
        }

        private bool StoodOn()
        {
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                var d = p.transform.position - DropAt.Value;
                if (Mathf.Abs(d.y) > 1.5f) continue;
                d.y = 0f;
                if (d.sqrMagnitude <= StandRadius * StandRadius) return true;
            }
            return false;
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (State != LampState.Dropped && State != LampState.Relit) return false;
            agent.isStopped = false;
            if (Time.time >= nextRepath)
            {
                nextRepath = Time.time + 0.3f;
                agent.SetDestination(State == LampState.Relit ? DropAt.Value : sconce);
            }
            return true;
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead) TickLamp();
            base.Update();
        }

        private void TickLamp()
        {
            if (State == LampState.Dropped)
            {
                if (Time.time < relightAt) return;
                if (StoodOn())
                {
                    Lamp.Value = (byte)LampState.Spent;
                    SpentRpc(DropAt.Value);
                    return;
                }
                Relights++;
                Lamp.Value = (byte)LampState.Relit;
                snuff = 0f;
                RelitRpc(sconce, DropAt.Value);
                return;
            }
            if (State != LampState.Relit) return;
            snuff = StoodOn() ? snuff + Time.deltaTime : 0f;
            if (snuff >= SnuffSeconds)
            {
                Lamp.Value = (byte)LampState.Spent;
                SpentRpc(DropAt.Value);
                return;
            }
            var to = DropAt.Value - transform.position;
            to.y = 0f;
            if (to.magnitude > RehoistRange) return;
            lampDamage = 0f;
            Lamp.Value = (byte)LampState.Hoisted;
            busyUntil = Time.time + 0.9f;
            agent.isStopped = true;
            PlayActionRpc(RigAction.Hoist, 0.9f);
            RehoistRpc(transform.position);
        }

        public void ServerDebugDouse() { if (IsServer && State == LampState.Hoisted) Douse(); }

        [Rpc(SendTo.ClientsAndHost)]
        private void LampFlickerRpc()
        {
            Sfx.Play(Sound.Hit, LampPoint, 0.5f, 1.6f);
            Vfx.Embers(LampPoint, 4, CharacterArt.LampColor, 3f, 0.04f, 0.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DouseRpc(Vector3 at)
        {
            Sfx.Play(Sound.Shatter, at, 0.8f, 1.2f);
            Vfx.Embers(at + Vector3.up * 0.2f, 18, CharacterArt.LampColor, 4f, 0.05f, 0.7f);
            Vfx.Smoke(at, 3, 0.5f, 1.2f);
            Telegraph.ShowSafe(at, StandRadius, RelightSeconds, this);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RelitRpc(Vector3 from, Vector3 at)
        {
            Telegraph.Cancel(this);
            Sfx.Play(Sound.Fire, at, 0.8f, 1.3f);
            Vfx.Embers(at + Vector3.up * 0.3f, 22, CharacterArt.LampColor, 5f, 0.05f, 0.9f);
            Vfx.Ring(at + Vector3.up * 0.05f, LanternReach, CharacterArt.LampColor, 0.8f);
            Vfx.Embers(from + Vector3.up * 1.2f, 8, CharacterArt.LampColor, 3f, 0.04f, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SpentRpc(Vector3 at)
        {
            Telegraph.Cancel(this);
            Sfx.Play(Sound.Rattle, at, 0.8f, 0.7f);
            Vfx.Smoke(at, 4, 0.6f, 1.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RehoistRpc(Vector3 at)
        {
            Sfx.Play(Sound.Fire, at + Vector3.up, 0.7f, 1.1f);
            Vfx.Ring(at + Vector3.up * 0.1f, LanternReach, CharacterArt.LampColor, 0.8f);
        }
    }
}
