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

        public const float LampFraction = 0.15f, RelightSeconds = 6f, SconceGrace = 6f, SconceReach = 1.8f, SconceSearch = 25f, SconceMinGap = 3f, SconceRise = 4f;
        public const float StandRadius = 1.7f, StandRise = 1.5f, SnuffSeconds = 1.5f, FleePace = 1.4f, RehoistRange = 1.6f, DouseStagger = 0.6f, HoistSeconds = 0.9f, ShelterRise = 4f;

        private const float LitGlow = 1.4f, DarkGlow = 0.1f, RepathEvery = 0.3f;

        private static readonly List<LanternwightBrain> wights = new List<LanternwightBrain>();
        private static NavMeshPath sconcePath;

        public readonly NetworkVariable<Vector3> DropAt = new NetworkVariable<Vector3>();
        public readonly NetworkVariable<byte> Lamp = new NetworkVariable<byte>((byte)LampState.Hoisted);

        private Transform lantern, floorLantern;
        private WeakPoint lampPoint;
        private Light floorLight;
        private Renderer floorFlame;
        private float floorIntensity, lampDamage, relightAt, snuff, shownSnuff, shownLit = -1f, nextRepath;
        private bool graceShown;
        private Vector3 sconce;

        public LampState State => (LampState)Lamp.Value;
        public int Douses { get; private set; }
        public int Relights { get; private set; }
        public Vector3 Sconce => sconce;

        public Vector3 LampPoint => State == LampState.Relit ? DropAt.Value : lantern != null ? lantern.position : transform.position + Vector3.up * 1.7f;

        public Vector3 FlameAt => lampPoint != null ? lampPoint.transform.position : LampPoint;

        private bool OffPole => State == LampState.Dropped || State == LampState.Relit;

        protected override float SpeedScale => OffPole ? FleePace : 1f;

        public static bool Shelters(Vector3 at)
        {
            foreach (var w in wights)
            {
                if (w == null || !w.IsSpawned || w.IsDead || w.State == LampState.Dropped || w.State == LampState.Spent) continue;
                var d = w.LampPoint - at;
                if (Mathf.Abs(d.y) > ShelterRise) continue;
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
            Lamp.OnValueChanged += OnLampChanged;
            DropAt.OnValueChanged += OnDropMoved;
            ShowLamp(State);
            if (IsServer) health.DamagedServer += OnHit;
        }

        public override void OnNetworkDespawn()
        {
            Lamp.OnValueChanged -= OnLampChanged;
            DropAt.OnValueChanged -= OnDropMoved;
            if (IsServer) health.DamagedServer -= OnHit;
            Forget();
            base.OnNetworkDespawn();
        }

        public override void OnDestroy()
        {
            Forget();
            base.OnDestroy();
        }

        private void Forget()
        {
            wights.Remove(this);
            if (floorLantern != null) Destroy(floorLantern.gameObject);
            floorLantern = null;
        }

        private void OnLampChanged(byte was, byte now) => ShowLamp((LampState)now);

        private void OnDropMoved(Vector3 was, Vector3 now)
        {
            if (floorLantern != null) floorLantern.position = now;
        }

        private void ShowLamp(LampState state)
        {
            if (lantern != null) lantern.gameObject.SetActive(state == LampState.Hoisted);
            if (state == LampState.Hoisted)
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
                floorIntensity = floorLight.intensity;
                floorFlame = lamp.Find("Flame").GetComponent<Renderer>();
            }
            floorLantern.position = DropAt.Value;
            shownSnuff = 0f;
            shownLit = -1f;
            ShowFlame(state == LampState.Relit ? 1f : 0f);
        }

        private void ShowFlame(float lit)
        {
            if (floorFlame == null || Mathf.Abs(lit - shownLit) < 0.02f) return;
            shownLit = lit;
            floorLight.enabled = lit > 0.01f;
            floorLight.intensity = floorIntensity * lit;
            ArtLibrary.SetGlow(floorFlame, CharacterArt.LampColor * Mathf.Lerp(DarkGlow, LitGlow, lit));
        }

        private void OnHit(float lost, ulong by)
        {
            if (State != LampState.Hoisted || IsDead || lampPoint == null || !HitZones.StruckWeak(lampPoint)) return;
            lampDamage += lost;
            LampFlickerRpc();
            if (lampDamage >= health.Max.Value * LampFraction) Douse();
        }

        private void Douse()
        {
            Douses++;
            DropAt.Value = NavMesh.SamplePosition(LampPoint, out var hit, 3f, NavMesh.AllAreas) ? hit.position : transform.position;
            busyUntil = Time.time + DouseStagger;
            agent.isStopped = true;
            PlayActionRpc(RigAction.Scramble, DouseStagger + 0.2f);
            if (DungeonDirector.LandsInWater(DropAt.Value) || DungeonDirector.InWater(DropAt.Value))
            {
                Lamp.Value = (byte)LampState.Spent;
                DrownRpc(DropAt.Value);
                return;
            }
            Lamp.Value = (byte)LampState.Dropped;
            relightAt = Time.time + RelightSeconds;
            graceShown = false;
            snuff = 0f;
            sconce = FindSconce(out var spot) ? spot : DropAt.Value;
            DouseRpc(DropAt.Value);
        }

        private bool FindSconce(out Vector3 spot)
        {
            bool found = false;
            float bestSq = SconceSearch * SconceSearch;
            var best = transform.position;
            foreach (var torch in Torch.All)
            {
                if (torch == null) continue;
                var d = torch.transform.position - transform.position;
                if (Mathf.Abs(d.y) > SconceRise) continue;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq < SconceMinGap * SconceMinGap || sq >= bestSq) continue;
                bestSq = sq;
                best = torch.transform.position;
                found = true;
            }
            if (!found || !NavMesh.SamplePosition(best, out var hit, 3f, NavMesh.AllAreas))
            {
                spot = best;
                return false;
            }
            spot = hit.position;
            sconcePath ??= new NavMeshPath();
            return NavMesh.CalculatePath(transform.position, spot, NavMesh.AllAreas, sconcePath) && sconcePath.status == NavMeshPathStatus.PathComplete;
        }

        private bool StoodOn()
        {
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                var d = p.transform.position - DropAt.Value;
                if (Mathf.Abs(d.y) > StandRise) continue;
                d.y = 0f;
                if (d.sqrMagnitude <= StandRadius * StandRadius) return true;
            }
            return false;
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget) => TickErrand();

        protected override bool TickErrand()
        {
            if (!OffPole) return false;
            agent.isStopped = false;
            if (Time.time >= nextRepath)
            {
                nextRepath = Time.time + RepathEvery;
                agent.SetDestination(State == LampState.Relit ? DropAt.Value : sconce);
            }
            return true;
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead) TickLamp();
            base.Update();
            if (State == LampState.Relit && !IsDead) ShowSnuff();
        }

        private void ShowSnuff()
        {
            if (!IsServer) shownSnuff = StoodOn() ? shownSnuff + Time.deltaTime : 0f;
            ShowFlame(1f - Mathf.Clamp01((IsServer ? snuff : shownSnuff) / SnuffSeconds));
        }

        private void TickLamp()
        {
            if (State == LampState.Dropped)
            {
                if (Time.time < relightAt) return;
                if (FlatDistance(sconce) > SconceReach + agent.stoppingDistance && Time.time < relightAt + SconceGrace)
                {
                    if (graceShown) return;
                    graceShown = true;
                    HoldSafeRpc(DropAt.Value, relightAt + SconceGrace - Time.time);
                    return;
                }
                if (StoodOn())
                {
                    Snuff();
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
                Snuff();
                return;
            }
            if (FlatDistance(DropAt.Value) > RehoistRange) return;
            lampDamage = 0f;
            Lamp.Value = (byte)LampState.Hoisted;
            busyUntil = Time.time + HoistSeconds;
            agent.isStopped = true;
            PlayActionRpc(RigAction.Hoist, HoistSeconds);
            RehoistRpc(transform.position);
        }

        private void Snuff()
        {
            Lamp.Value = (byte)LampState.Spent;
            SpentRpc(DropAt.Value);
        }

        protected override void OnDied(Health h)
        {
            if (!IsDead && IsServer && State != LampState.Spent)
            {
                if (State == LampState.Hoisted) DropAt.Value = NavMesh.SamplePosition(LampPoint, out var hit, 3f, NavMesh.AllAreas) ? hit.position : transform.position;
                Snuff();
            }
            base.OnDied(h);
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
        private void HoldSafeRpc(Vector3 at, float seconds) => Telegraph.ShowSafe(at, StandRadius, seconds, this);

        [Rpc(SendTo.ClientsAndHost)]
        private void DrownRpc(Vector3 at)
        {
            Sfx.Play(Sound.Splash, at, 0.9f, 1.3f);
            Sfx.Play(Sound.Fire, at, 0.6f, 0.5f);
            Vfx.Smoke(at + Vector3.up * 0.1f, 6, 0.7f, 1.6f);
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
