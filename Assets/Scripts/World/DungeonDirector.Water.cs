using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Enemies;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public const float CurrentSpeed = 2.4f, CurrentTideBoost = 1.4f, CurrentEnemyShare = 0.7f;
        public const float VentPeriod = 9f, VentWarn = 1.4f, VentBurst = 0.6f, VentRadius = 1.3f, VentLaunch = 15f, VentStun = 1.4f, VentEnemyShare = 0.06f;
        public const float DrainFall = 5f, DrainHold = 40f, DrainRefill = 8f, DrainWarn = 6f, SluiceCooldown = 30f;
        public const float DrainedLevel = -DungeonLayout.UndercroftDepth - 0.5f, DrainedAbove = 0.3f;
        public const float IceSeconds = 14f, IceMelt = 3f, FlaskIceRadius = 3f, BoltIceRadius = 1.8f, IceReach = 2.2f, IceThickness = 0.14f;
        public const int MaxSluices = 2;

        [SerializeField] private NetworkObject sluicePrefab;

        public readonly NetworkVariable<double> SluiceOpenedAt = new NetworkVariable<double>(-1000.0);

        public struct Floe { public Vector3 At; public float Radius; public double Until; }
        public static readonly List<Floe> Floes = new List<Floe>();

        private int[] ventCycles;
        private bool sluiceWarned;

        public static double ClockNow
        {
            get
            {
                var nm = NetworkManager.Singleton;
                return nm != null && nm.IsListening ? nm.ServerTime.Time : 0.0;
            }
        }

        public static bool FloodedNow => Layout != null && !InLobby && DungeonLayout.Flooded(Layout.Depth);

        public static float DrainK
        {
            get
            {
                if (Instance == null || !FloodedNow) return 0f;
                float t = (float)(ClockNow - Instance.SluiceOpenedAt.Value);
                if (t < 0f || t > DrainFall + DrainHold + DrainRefill) return 0f;
                if (t < DrainFall) return Mathf.SmoothStep(0f, 1f, t / DrainFall);
                if (t < DrainFall + DrainHold) return 1f;
                return 1f - Mathf.SmoothStep(0f, 1f, (t - DrainFall - DrainHold) / DrainRefill);
            }
        }

        public static bool Drained => DrainK > DrainedAbove;

        public static float SluiceReadyIn => Instance == null ? 0f
            : Mathf.Max(0f, (float)(Instance.SluiceOpenedAt.Value + DrainFall + DrainHold + DrainRefill + SluiceCooldown - ClockNow));

        public static float SluiceOpenFor => Instance == null ? 0f
            : Mathf.Max(0f, (float)(Instance.SluiceOpenedAt.Value + DrainFall + DrainHold - ClockNow));

        public static float SheetLevel
        {
            get
            {
                if (!FloodedNow) return -10f;
                float sheet = Mathf.Max(DungeonTheme.ForDepth(Layout.Depth).WaterDepth, TideLevel);
                return Mathf.Lerp(sheet, DrainedLevel, DrainK);
            }
        }

        public static Vector3 DriftAt(Vector3 feet)
        {
            if (!FloodedNow || Drained || Layout.Currents.Count == 0) return Vector3.zero;
            if (feet.y > SheetLevel - 0.05f) return Vector3.zero;
            var drift = Vector3.zero;
            foreach (var c in Layout.Currents)
            {
                if (!DungeonLayout.CurrentAt(c, feet)) continue;
                var axis = c.To - c.From;
                axis.y = 0f;
                drift += axis.normalized;
            }
            if (drift == Vector3.zero) return drift;
            return Vector3.ClampMagnitude(drift, 1f) * CurrentSpeed * (TideHigh ? CurrentTideBoost : 1f);
        }

        public enum VentState { Idle, Warn, Burst }

        public static float VentTime(DungeonLayout.Vent v) => Mathf.Repeat((float)(ClockNow / VentPeriod) + v.Phase, 1f) * VentPeriod;

        public static int VentCycle(DungeonLayout.Vent v) => Mathf.FloorToInt((float)(ClockNow / VentPeriod) + v.Phase);

        public static VentState StateOf(DungeonLayout.Vent v)
        {
            if (Capped(v.At)) return VentState.Idle;
            float t = VentTime(v);
            if (t >= VentPeriod - VentBurst) return VentState.Burst;
            return t >= VentPeriod - VentBurst - VentWarn ? VentState.Warn : VentState.Idle;
        }

        public static bool OnVent(DungeonLayout.Vent v, Vector3 feet, float margin = 0f)
        {
            var d = feet - v.At;
            if (d.y < -0.4f || d.y > 1.2f) return false;
            d.y = 0f;
            return d.magnitude <= VentRadius + margin;
        }

        public static bool InBubbles(Vector3 feet)
        {
            if (!FloodedNow) return false;
            foreach (var v in Layout.Vents)
            {
                var d = feet - v.At;
                if (d.y < -0.4f || d.y > 6f) continue;
                d.y = 0f;
                if (d.magnitude <= VentRadius * 1.4f && !Capped(v.At)) return true;
            }
            return false;
        }

        public static bool Capped(Vector3 at)
        {
            foreach (var f in Floes)
            {
                var d = at - f.At;
                d.y = 0f;
                if (d.magnitude < f.Radius && f.Until > ClockNow) return true;
            }
            return false;
        }

        public static bool OnIce(Vector3 feet)
        {
            foreach (var f in Floes)
            {
                var d = feet - f.At;
                if (d.y < -0.3f || d.y > 0.5f) continue;
                d.y = 0f;
                if (d.magnitude < f.Radius && f.Until > ClockNow) return true;
            }
            return false;
        }

        private static void BuildWaterways(DungeonLayout layout, Transform parent)
        {
            if (layout == null || parent == null || !DungeonLayout.Flooded(layout.Depth)) return;
            foreach (var c in layout.Currents) UndertowLane.Make(parent, c);
            foreach (var v in layout.Vents) BubbleVent.Make(parent, v);
        }

        private void ResetWaterways()
        {
            SluiceOpenedAt.Value = -1000.0;
            sluiceWarned = false;
            ventCycles = null;
        }

        private void SpawnSluices(DungeonLayout layout)
        {
            if (sluicePrefab == null || !DungeonLayout.Flooded(layout.Depth)) return;
            var rng = new System.Random(layout.Seed ^ 0x51c3);
            var rooms = layout.Rooms.FindAll(r => r.Kind == RoomKind.Combat && !r.Peaceful && !IsAmbushRoom(r) && r.Raised.Count == 0);
            int count = Mathf.Min(MaxSluices, rooms.Count);
            for (int i = 0; i < count; i++)
            {
                var room = rooms[rng.Next(rooms.Count)];
                rooms.Remove(room);
                var at = WallSpot(room, rng);
                var face = room.Center - at;
                face.y = 0f;
                var obj = Instantiate(sluicePrefab, at, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face.normalized : Vector3.forward));
                obj.Spawn(destroyWithScene: true);
            }
        }

        public bool ServerOpenSluice()
        {
            if (!FloodedNow || DrainK > 0f || SluiceReadyIn > 0f) return false;
            SluiceOpenedAt.Value = NetworkManager.ServerTime.Time;
            sluiceWarned = false;
            SluiceRpc(true);
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SluiceRpc(bool opening)
        {
            if (opening)
            {
                UI.GameHud.ShowTitleCard("THE SLUICE OPENS", "The water drains away", new Color(0.55f, 0.8f, 0.9f));
                Sfx.Play2D(Sound.Chain, 0.9f);
                Sfx.Play2D(Sound.Splash, 1f);
            }
            else
            {
                UI.GameHud.ShowTitleCard("THE WATER RETURNS", "Climb out of the deep places", new Color(0.45f, 0.7f, 0.85f));
                Sfx.Play2D(Sound.Toll, 0.6f);
                Sfx.Play2D(Sound.Splash, 1f);
            }
        }

        public static bool Freezable(Vector3 at, out float level)
        {
            level = 0f;
            if (Layout == null || InLobby || Drained) return false;
            var surface = WaterSurface(at);
            if (!surface.HasValue) return false;
            level = surface.Value;
            if (at.y > level + IceReach || at.y < level - 6f) return false;
            var room = Layout.RoomAt(at, 0f);
            return room == null || DungeonLayout.FloorY(room, at) <= level - 0.05f;
        }

        public void ServerFreezeWater(Vector3 at, float radius)
        {
            if (ServerCrustLava(at, radius)) return;
            if (!Freezable(at, out float level)) return;
            var centre = new Vector3(at.x, level, at.z);
            double until = NetworkManager.ServerTime.Time + IceSeconds;
            foreach (var e in EnemyBrain.All)
            {
                if (e == null || e.IsDead || e is BossBrain) continue;
                var d = e.transform.position - centre;
                d.y = 0f;
                if (d.magnitude < radius && e.TryGetComponent<Health>(out var h) && InWater(e.transform.position)) h.ServerChill(4f);
            }
            IceRpc(centre, radius, until);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void IceRpc(Vector3 centre, float radius, double until)
        {
            Floes.Add(new Floe { At = centre, Radius = radius, Until = until });
            if (built != null) IceFloe.Make(built.transform, centre, radius, until);
        }

        private void TickWaterways()
        {
            Floes.RemoveAll(f => f.Until <= ClockNow);
            TickCrusts();
            if (!FloodedNow || Layout == null) return;

            float sinceOpen = (float)(NetworkManager.ServerTime.Time - SluiceOpenedAt.Value);
            if (!sluiceWarned && sinceOpen >= DrainFall + DrainHold - DrainWarn && sinceOpen < DrainFall + DrainHold)
            {
                sluiceWarned = true;
                SluiceRpc(false);
            }

            if (Layout.Currents.Count > 0)
                foreach (var e in EnemyBrain.All)
                {
                    if (e == null || e.IsDead || e is BossBrain) continue;
                    var drift = DriftAt(e.transform.position);
                    if (drift != Vector3.zero) e.ServerDrift(drift * (CurrentEnemyShare * Time.deltaTime));
                }

            var vents = Layout.Vents;
            if (ventCycles == null || ventCycles.Length != vents.Count)
            {
                ventCycles = new int[vents.Count];
                for (int i = 0; i < vents.Count; i++) ventCycles[i] = VentCycle(vents[i]) - 1;
            }
            for (int i = 0; i < vents.Count; i++)
            {
                var v = vents[i];
                if (StateOf(v) != VentState.Burst) continue;
                int cycle = VentCycle(v);
                if (ventCycles[i] == cycle) continue;
                ventCycles[i] = cycle;
                foreach (var e in EnemyBrain.All)
                {
                    if (e == null || e.IsDead || e is BossBrain || !OnVent(v, e.transform.position, 0.3f)) continue;
                    e.ServerStun(VentStun);
                    if (e.TryGetComponent<Health>(out var h)) h.Tag("Vent").ServerDamage(h.Max.Value * VentEnemyShare, v.At, ulong.MaxValue);
                    VentTossRpc(e.transform.position);
                }
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void VentTossRpc(Vector3 at)
        {
            UI.GameHud.ShowCombo(at + Vector3.up * 2.2f, "TOSSED", new Color(0.6f, 0.85f, 1f));
        }

        public void ServerDebugFreeze(Vector3 at, float radius) => ServerFreezeWater(at, radius);

        public void ServerDebugSluiceAt(double openedAt)
        {
            SluiceOpenedAt.Value = openedAt;
            sluiceWarned = false;
        }
    }
}
