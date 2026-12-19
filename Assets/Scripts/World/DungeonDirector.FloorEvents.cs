using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public enum FloorEvent : byte { None = 0, Gilded = 1, Swarm = 2, LongNight = 6, BoneChoir = 8, Quicksilver = 10 }

    public partial class DungeonDirector
    {
        public const float FloorEventChance = 0.4f;

        private static readonly FloorEvent[] FloorEvents = { FloorEvent.Gilded, FloorEvent.Swarm, FloorEvent.LongNight, FloorEvent.BoneChoir, FloorEvent.Quicksilver };

        public readonly NetworkVariable<byte> FloorEventValue = new NetworkVariable<byte>();
        public static FloorEvent CurrentEvent => Instance != null && !InLobby ? (FloorEvent)Instance.FloorEventValue.Value : FloorEvent.None;

        public static string EventName(FloorEvent e) => e switch
        {
            FloorEvent.Gilded => "Gilded Halls",
            FloorEvent.Swarm => "The Swarm",
            FloorEvent.LongNight => "The Long Night",
            FloorEvent.BoneChoir => "The Bone Choir",
            FloorEvent.Quicksilver => "Quicksilver",
            _ => "",
        };

        public static string EventText(FloorEvent e) => e switch
        {
            FloorEvent.Gilded => "enemies drop 60% more gold",
            FloorEvent.Swarm => "35% more enemies; 40% more embers",
            FloorEvent.LongNight => "twice as many elites, with richer loot",
            FloorEvent.BoneChoir => "elites fire rings of souls; 30% more embers",
            FloorEvent.Quicksilver => "everyone moves 12% faster; 30% more embers",
            _ => "",
        };

        public static Color EventColor(FloorEvent e) => e switch
        {
            FloorEvent.Gilded => new Color(1f, 0.82f, 0.35f),
            FloorEvent.Swarm => new Color(0.85f, 0.75f, 0.6f),
            FloorEvent.LongNight => new Color(0.6f, 0.55f, 0.95f),
            FloorEvent.BoneChoir => new Color(0.85f, 0.95f, 1f),
            FloorEvent.Quicksilver => new Color(0.75f, 0.85f, 0.9f),
            _ => Color.white,
        };

        public static float EventGold => CurrentEvent == FloorEvent.Gilded ? 1.6f : 1f;
        public static float EventCrowd => CurrentEvent == FloorEvent.Swarm ? 1.35f : 1f;
        public static float EventEmbers => CurrentEvent == FloorEvent.Swarm ? 1.4f : CurrentEvent == FloorEvent.BoneChoir || CurrentEvent == FloorEvent.Quicksilver ? 1.3f : 1f;
        public static float EventSpeed => CurrentEvent == FloorEvent.Quicksilver ? 1.15f : 1f;
        public static float EventElites => CurrentEvent == FloorEvent.LongNight ? 2f : 1f;
        public static float EventEliteLoot => CurrentEvent == FloorEvent.LongNight ? 1.5f : 1f;
        public const float ChoirInterval = 6f, ChoirRange = 18f;

        private void RollFloorEvent(int depth)
        {
            var e = FloorEvent.None;
            if (!TestMode && depth >= 1 && (Random.value < FloorEventChance || EndlessLap(depth) > 0)) e = FloorEvents[Random.Range(0, FloorEvents.Length)];
            FloorEventValue.Value = (byte)e;
            Combat.Health.FloorPlayerDamageScale = 1f;
        }

        private void ClearFloorEvent()
        {
            FloorEventValue.Value = 0;
            Combat.Health.FloorPlayerDamageScale = 1f;
        }

        public void ServerDebugEvent(FloorEvent e) => FloorEventValue.Value = (byte)e;

        private float nextChoir;

        private void TickBoneChoir()
        {
            if (CurrentEvent != FloorEvent.BoneChoir || Time.time < nextChoir) return;
            nextChoir = Time.time + 0.5f;
            foreach (var b in Enemies.EnemyBrain.All)
            {
                if (b == null || b.IsDead || !b.Elite.Value || b is Enemies.BossBrain || Time.time < b.ChoirReadyAt) continue;
                var nearest = Player.PlayerLife.All.Find(p => p != null && !p.Downed.Value && Vector3.Distance(p.transform.position, b.transform.position) < ChoirRange);
                if (nearest == null) continue;
                b.ChoirReadyAt = Time.time + ChoirInterval + Random.Range(0f, 1.5f);
                var origin = b.transform.position + Vector3.up * 1.4f;
                float start = Random.Range(0f, 360f);
                const int arms = 10;
                for (int i = 0; i < arms; i++)
                {
                    var dir = Quaternion.Euler(0f, start + i * 360f / arms, 0f) * Vector3.forward;
                    Combat.Arrows.ServerFire(origin, dir, 9f * Enemies.Difficulty.DepthDamage(Layout != null ? Layout.Depth : 0), Combat.Team.Players, b.NetworkObjectId, 7.5f, null, false, 16f);
                }
                ChoirRingRpc(origin, start, arms);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChoirRingRpc(Vector3 origin, float start, int arms)
        {
            for (int i = 0; i < arms; i++)
                Combat.Arrows.SpawnVisual(origin, Quaternion.Euler(0f, start + i * 360f / arms, 0f) * Vector3.forward, Combat.ProjectileKind.Soul, 7.5f, 16f);
            Art.Sfx.Play(Art.Sound.Whisper, origin, 0.6f, 0.8f);
        }
    }
}
