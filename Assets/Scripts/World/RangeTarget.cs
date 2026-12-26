using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    [RequireComponent(typeof(Health))]
    public class RangeTarget : NetworkBehaviour
    {
        public static readonly Dictionary<string, int> Tally = new Dictionary<string, int>();

        public readonly NetworkVariable<float> Phase = new NetworkVariable<float>();
        public readonly NetworkVariable<float> Speed = new NetworkVariable<float>(1f);
        public readonly NetworkVariable<Vector3> Home = new NetworkVariable<Vector3>();

        public const float RailLength = 7.6f, RailGauge = 0.44f, SledgeLength = 1f;
        public const float Travel = (RailLength - SledgeLength) / 2f;

        private Health health;
        private Transform face;
        private float flash;

        private void Awake() => health = GetComponent<Health>();

        public override void OnNetworkSpawn()
        {
            BuildVisual();
            if (!IsServer) return;
            health.ServerSetMax(1e6f, refill: true);
            health.IncomingModifiers.Add(Hit);
        }

        private float Hit(float damage, Vector3 from)
        {
            string who = "Someone";
            float best = float.MaxValue;
            foreach (var p in PlayerLife.All)
            {
                if (p == null) continue;
                float d = Vector3.Distance(p.transform.position, from);
                if (d < best) { best = d; who = p.name; }
            }
            Tally.TryGetValue(who, out int n);
            Tally[who] = n + 1;
            HitRpc(who, n + 1);
            return 0f;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HitRpc(string who, int total)
        {
            if (!IsServer) Tally[who] = total;
            flash = 1f;
            Sfx.Play(Sound.Hit, transform.position + Vector3.up * 1.4f, 0.8f, 1.5f);
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 2.2f, "+1", new Color(1f, 0.85f, 0.4f));
            Vfx.Embers(transform.position + Vector3.up * 1.4f, 6, new Color(1f, 0.8f, 0.4f), 2.5f, 0.04f, 0.4f);
        }

        private void Update()
        {
            var net = NetworkManager;
            if (net == null || !IsSpawned) return;
            transform.position = RailPoint((float)net.ServerTime.Time);
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3f);
            if (face != null) face.localRotation = Quaternion.Euler(-flash * 25f, 0f, 0f);
        }

        public Vector3 RailPoint(float time) => Home.Value + transform.right * Mathf.Sin(time * Speed.Value + Phase.Value) * Travel;

        private void BuildVisual()
        {
            CampKit.TargetEasel(transform, SledgeLength, RailGauge + 0.16f);
            face = MeshKit.Pivot(transform, "Face", new Vector3(0f, 1.1f, 0f));
            CampKit.TargetButt(face);
            MeshKit.MergeParts(transform);
        }
    }
}
