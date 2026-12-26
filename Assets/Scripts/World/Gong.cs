using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    [RequireComponent(typeof(Health))]
    public class Gong : NetworkBehaviour
    {
        public static Gong Instance { get; private set; }

        public readonly NetworkVariable<float> Record = new NetworkVariable<float>();
        public readonly NetworkVariable<FixedString64Bytes> RecordHolder = new NetworkVariable<FixedString64Bytes>();

        private static float sessionRecord;
        private static string sessionHolder = "";

        private Health health;
        private Transform disc;
        private float swing;

        private void Awake() => health = GetComponent<Health>();

        public override void OnNetworkSpawn()
        {
            Instance = this;
            BuildVisual();
            if (!IsServer) return;
            Record.Value = sessionRecord;
            RecordHolder.Value = sessionHolder;
            health.ServerSetMax(1e6f, refill: true);
            health.IncomingModifiers.Add(Strike);
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        private float Strike(float damage, Vector3 from)
        {
            string who = "Someone";
            float best = float.MaxValue;
            foreach (var p in PlayerLife.All)
            {
                if (p == null) continue;
                float d = Vector3.Distance(p.transform.position, from);
                if (d < best) { best = d; who = p.name; }
            }
            bool record = damage > Record.Value;
            if (record)
            {
                Record.Value = sessionRecord = damage;
                RecordHolder.Value = sessionHolder = who;
            }
            RingRpc(damage, who, record);
            return 0f;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RingRpc(float damage, string who, bool record)
        {
            swing = Mathf.Min(1f, swing + 0.3f + damage / 300f);
            UI.CampChatter.GongStruck(who, damage, record);

            float pitch = Mathf.Lerp(1.3f, 0.55f, Mathf.Clamp01(damage / 250f));
            Sfx.Play(Sound.Block, transform.position + Vector3.up * 2f, Mathf.Clamp(0.5f + damage / 150f, 0.5f, 1f), pitch);
            Sfx.Play(Sound.Slam, transform.position + Vector3.up * 2f, 0.4f, pitch * 1.4f);
            var bronze = new Color(1f, 0.72f, 0.3f);
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 3.2f, Mathf.RoundToInt(damage).ToString(), record ? new Color(1f, 0.9f, 0.4f) : bronze);
            Vfx.Ring(transform.position + Vector3.up * 0.05f, 1.5f + damage / 60f, bronze, 0.4f);
            if (record && damage > 1f)
            {
                UI.GameHud.Feed("NEW RECORD on the Test of Might: " + Mathf.RoundToInt(damage) + " by " + who + "!", new Color(1f, 0.85f, 0.35f));
                Vfx.Embers(transform.position + Vector3.up * 2.2f, 30, bronze, 5f, 0.07f, 1f);
            }
        }

        private void Update()
        {
            swing = Mathf.MoveTowards(swing, 0f, Time.deltaTime * 0.6f);
            if (disc != null) disc.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 9f) * 18f * swing, 0f, Mathf.Sin(Time.time * 13f) * 4f * swing);
        }

        private void BuildVisual()
        {
            disc = MeshKit.Pivot(transform, "Hang", new Vector3(0f, 3.5f, 0f));
            CampKit.Gong(disc);
        }
    }
}
