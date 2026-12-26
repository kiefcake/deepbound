using System.Collections.Generic;
using Deepbound.Art;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class Anvil : NetworkBehaviour
    {
        public const int MaxLevel = 10;
        public const float UseRange = 3f;
        private static readonly int[] Costs = { 15, 25, 40, 60, 85, 110, 140, 175, 215, 260 };

        public const int AscendedLevel = 8, MasterworkLevel = 10;
        public const float AscendedDamage = 1.1f, MasterworkCrit = 0.08f;

        public const int MaxHones = 5;
        public const float HoneDamage = 0.03f;

        public static int HoneEmbers(int hones) => 220 + 80 * hones;


        public static readonly List<Anvil> All = new List<Anvil>();

        public static int Cost(int level) => level >= 0 && level < MaxLevel ? Costs[level] : 0;

        public static Anvil Near(Vector3 at)
        {
            foreach (var a in All)
                if (a != null && Vector3.Distance(a.transform.position, at) <= UseRange) return a;

            if (DungeonDirector.InLobby && CampStations.AtSmithy(at))
                foreach (var a in All)
                    if (a != null && Vector3.Distance(a.transform.position, Lobby.AnvilSpot) < 2f) return a;
            return null;
        }

        public static Anvil Reach(Vector3 at)
        {
            var near = Near(at);
            if (near != null || !DungeonDirector.InLobby) return near;
            foreach (var a in All)
                if (a != null && Vector3.Distance(a.transform.position, Lobby.AnvilSpot) < 2f) return a;
            return null;
        }

        public enum Work : byte { Anvil, Grindstone, Hearth }

        [Rpc(SendTo.ClientsAndHost)]
        public void WorkFxRpc(Work where, float k)
        {
            if (where == Work.Anvil || !DungeonDirector.InLobby) { HammerFx(3); return; }
            var fx = SmithyFx.Instance;
            if (where == Work.Grindstone)
            {
                var at = CampStations.GrindstoneSpot + new Vector3(0.12f, 0.5f, 0f);
                Sfx.Play(Sound.Unsheathe, at, 0.9f, 0.8f);
                Sfx.Play(Sound.Graze, at, 0.6f, 1.3f);
                BoneBurst.Spawn(at, 0.35f, false, Mat.Flame);
                if (fx != null) fx.Spin();
            }
            else
            {
                var at = CampStations.HearthSpot + Vector3.up * 1.5f;
                Sfx.Play(Sound.Fire, at, 1f, 0.75f);
                BoneBurst.Spawn(at, 0.4f + 0.3f * k, false, Mat.Flame);
                if (fx != null) fx.Flare(k);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        public void ForgeFxRpc(int level)
        {
            HammerFx(level);

            if (DungeonDirector.InLobby && SmithyFx.Instance != null) SmithyFx.Instance.Flare(0.5f);
        }

        private void HammerFx(int level)
        {
            var top = transform.position + Vector3.up * 0.95f;
            Sfx.Play(Sound.Bash, top, 1f, 0.7f + level * 0.08f);
            Sfx.Play(Sound.Shatter, top, 0.5f, 1.6f);
            BoneBurst.Spawn(top, 0.5f, false, Mat.Flame);
        }

        public override void OnNetworkDespawn() => All.Remove(this);

        public override void OnDestroy()
        {
            All.Remove(this);
            base.OnDestroy();
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            BuildVisual();
        }

        private void BuildVisual()
        {
            CampKit.Anvil(transform);
            var light = new GameObject("Coals").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = new Vector3(1.05f, 1f, -0.15f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.45f, 0.15f);
            light.range = 5f;
            light.intensity = 1.4f;
        }
    }
}
