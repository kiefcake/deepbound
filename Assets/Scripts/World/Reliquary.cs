using Deepbound.Art;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class Reliquary : Carryable
    {
        public const float HymnInterval = 4f, HymnRadius = 14f;

        public const float AuraRadius = 6f, AuraHeal = 0.012f;
        private float nextAura;

        public readonly NetworkVariable<float> Integrity = new NetworkVariable<float>(100f);

        private float nextHymn;
        private Light glow;

        public override string ItemName => "the Reliquary";
        public override float CarrySpeed => 0.6f;
        protected override float DropFraction => 0.12f;
        public override float DeliverSeconds => 3f;
        protected override Vector3 HoldOffset => new Vector3(0f, 0.85f, 0.75f);
        protected override CarryKind Carry => CarryKind.Arms;
        public override Color MarkerColor => new Color(1f, 0.85f, 0.45f);

        public static Reliquary Current
        {
            get { foreach (var c in All) if (c is Reliquary r) return r; return null; }
        }

        public static (int gold, int embers, bool sigil) Reward(float integrity, int depth)
        {
            float k = Mathf.Max(0.35f, integrity / 100f);
            float t = DungeonDirector.Tier(depth);
            return (Mathf.RoundToInt((120 + 55 * t) * k), Mathf.RoundToInt((12 + 5 * t) * k), integrity >= 70f);
        }

        public const float RelicIntegrity = 50f;

        protected override void ServerCarrierHurt(float amount, bool knockedLoose)
        {
            Integrity.Value = Mathf.Max(0f, Integrity.Value - amount * 0.6f - (knockedLoose ? 8f : 0f));
            CrackFxRpc();
        }

        protected override void ServerCarriedTick(NetworkObject carrier)
        {
            if (Time.time >= nextAura)
            {
                nextAura = Time.time + 0.5f;
                foreach (var p in PlayerLife.All)
                    if (p != null && p.NetworkObject != carrier && !p.Downed.Value && p.Health.IsAlive && Vector3.Distance(p.transform.position, carrier.transform.position) < AuraRadius)
                        p.Health.ServerHeal(p.Health.Max.Value * AuraHeal * 0.5f);
            }
            if (Time.time < nextHymn) return;
            nextHymn = Time.time + HymnInterval;

            DungeonDirector.Instance?.ServerNoise(carrier.GetComponent<Combat.Health>(), carrier.transform.position, HymnRadius);
            HymnRpc();
        }

        protected override void ServerDelivered(NetworkObject carrier, DungeonLayout layout)
        {
            if (carrier != null) Progression.Feats.ServerGrant(carrier.NetworkObjectId, Progression.Feats.Feat.ReliquaryDelivered);
            var (gold, embers, sigil) = Reward(Integrity.Value, layout.Depth);
            bool relic = Integrity.Value >= RelicIntegrity;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.TryGetComponent<PlayerProgress>(out var prog)) continue;
                if (p.Downed.Value && !p.Soul.Value) p.ServerRevive(0.5f);
                prog.ServerAddGold(Enemies.Difficulty.Gold(gold));
                prog.ServerAddEmbers(Enemies.Difficulty.Embers(embers));
                if (sigil) prog.ServerAddSigil();
                if (relic)
                    for (int tries = 0; tries < 30; tries++)
                    {
                        var r = Loot.Relics.Random();
                        if (prog.HasRelic(r)) continue;
                        prog.ServerAddRelic(r);
                        break;
                    }
            }
            if (DungeonDirector.Instance != null) DungeonDirector.Instance.Hallowed.Value = true;
            DeliveredRpc(Mathf.RoundToInt(Integrity.Value), gold, embers, sigil, relic);
            Debug.Log("[Reliquary] delivered at " + Mathf.RoundToInt(Integrity.Value) + "%: " + gold + " gold, " + embers + " embers each");
            if (NetworkObject.IsSpawned) NetworkObject.Despawn();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HymnRpc()
        {
            Sfx.Play(Sound.Relic, transform.position, 0.6f, 0.7f);
            Vfx.Embers(transform.position + Vector3.up * 0.4f, 6, MarkerColor, 1.5f, 0.04f, 0.6f);

            Vfx.Ring(transform.position - Vector3.up * 0.8f, AuraRadius, new Color(1f, 0.85f, 0.45f), 0.25f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrackFxRpc() => Sfx.Play(Sound.Shatter, transform.position, 0.5f, 1.6f);

        [Rpc(SendTo.ClientsAndHost)]
        private void DeliveredRpc(int integrity, int gold, int embers, bool sigil, bool relic)
        {
            Sfx.Play2D(Sound.Relic, 1f);
            Sfx.Play2D(Sound.Coins, 0.8f);
            string reward = "Intact " + integrity + "%:  +" + gold + " gold, +" + embers + " embers" + (sigil ? ", a Sigil" : "") + (relic ? ", a relic" : "") + " each.";
            UI.GameHud.ShowTitleCard("THE RELIQUARY IS SAFE", reward + "  The fallen rise, and this floor's guardian is HALLOWED (weakened)");
            UI.ChatBox.Add("Reliquary", new Color(1f, 0.85f, 0.45f), reward + " The guardian is weakened.");
        }

        protected override void VisualTick(bool carried)
        {
            if (glow != null) glow.intensity = 1.6f + Ritual.Value * 1.2f + Mathf.Sin(Time.time * 3f) * 0.25f;
        }

        protected override void BuildVisual()
        {
            visual = new GameObject("Reliquary").transform;
            visual.SetParent(transform, false);

            var gilt = ItemKit.Gold * 0.92f;
            var enamel = new Color(0.12f, 0.2f, 0.45f);
            var holy = new Color(1f, 0.85f, 0.5f) * 1.6f;
            PropKit.Block(visual, "Base", new Vector3(0.7f, 0.06f, 0.48f), Mat.Wood, PropKit.DarkOak, Vector3.up * 0.06f, default, 0.012f);
            PropKit.BunFeet(visual, Vector3.zero, new Vector2(0.28f, 0.17f), 0.04f, gilt);
            PropKit.Block(visual, "Body", new Vector3(0.62f, 0.38f, 0.4f), Mat.Gold, gilt, Vector3.up * 0.28f, default, 0.012f);
            foreach (float z in new[] { -1f, 1f })
            {
                var rot = Quaternion.Euler(0f, z > 0f ? 0f : 180f, 0f);
                PropKit.Arcade(visual, "Arcade", new Vector3(0f, 0.28f, z * 0.2f), rot, 3, 0.54f, 0.3f, Mat.Cloth, enamel * 2.2f);
                PropKit.Glow(visual, "Window", PropKit.Bevel(new Vector3(0.1f, 0.16f, 0.01f), 0.002f), holy, new Vector3(0f, 0.27f, z * 0.214f));
                PropKit.Put(visual, "Band", PropKit.Bevel(new Vector3(0.64f, 0.03f, 0.012f), 0.004f), Mat.Gold, gilt * 1.1f, new Vector3(0f, 0.47f, z * 0.2f), Vector3.zero);
                PropKit.Put(visual, "Band", PropKit.Bevel(new Vector3(0.64f, 0.03f, 0.012f), 0.004f), Mat.Gold, gilt * 1.1f, new Vector3(0f, 0.1f, z * 0.2f), Vector3.zero);
                for (int k = 0; k < 6; k++) PropKit.Put(visual, "Pearl", ItemKit.Orb(0.009f, 8, 6), Mat.Bone, ItemKit.Ivory, new Vector3(-0.27f + k * 0.108f, 0.47f, z * 0.208f));
            }
            PropKit.Put(visual, "Roof", PropKit.Extrude("chasseRoof", new[] { new Vector2(-0.235f, 0f), new Vector2(0.235f, 0f), new Vector2(0.02f, 0.2f), new Vector2(-0.02f, 0.2f) }, 0.66f), Mat.Gold, gilt, Vector3.up * 0.47f);
            foreach (float z in new[] { -1f, 1f })
                for (int k = 0; k < 4; k++)
                    PropKit.Put(visual, "Tile", PropKit.Bevel(new Vector3(0.64f, 0.012f, 0.06f), 0.003f), Mat.Gold, gilt * (k % 2 == 0 ? 1.08f : 0.95f),
                        new Vector3(0f, 0.49f + k * 0.045f, z * (0.2f - k * 0.048f)), new Vector3(z * 43f, 0f, 0f));
            PropKit.Put(visual, "Crest", PropKit.Bevel(new Vector3(0.66f, 0.04f, 0.05f), 0.01f), Mat.Gold, gilt * 1.1f, Vector3.up * 0.68f);
            for (int k = 0; k < 7; k++) PropKit.Put(visual, "CrestKnop", ItemKit.Orb(0.016f, 10, 6), Mat.Gold, gilt * 1.15f, new Vector3(-0.3f + k * 0.1f, 0.715f, 0f));
            foreach (float x in new[] { -0.33f, 0.33f })
            {
                PropKit.Put(visual, "Finial", ItemKit.Orb(0.03f, 12, 8), Mat.Gold, gilt * 1.15f, new Vector3(x, 0.72f, 0f));
                PropKit.Glow(visual, "FinialGem", ItemKit.Cabochon(0.018f, 0.012f), new Color(1f, 0.3f, 0.25f) * 1.3f, new Vector3(x, 0.745f, 0f));
            }
            PropKit.Block(visual, "CrossV", new Vector3(0.03f, 0.2f, 0.03f), Mat.Gold, gilt * 1.15f, Vector3.up * 0.8f, default, 0.006f);
            PropKit.Block(visual, "CrossH", new Vector3(0.13f, 0.03f, 0.03f), Mat.Gold, gilt * 1.15f, Vector3.up * 0.85f, default, 0.006f);
            ItemKit.Setting(visual, "CrossGem", new Vector3(0f, 0.85f, 0.018f), Vector3.zero, 0.02f, new Color(1f, 0.3f, 0.25f), gilt, 4);
            foreach (float x in new[] { -0.36f, 0.36f })
            {
                PropKit.Block(visual, "Pole", new Vector3(0.045f, 0.045f, 1.1f), Mat.Wood, PropKit.DarkOak, new Vector3(x, 0.2f, 0f), default, 0.01f);
                foreach (float z in new[] { -0.55f, 0.55f })
                    PropKit.Put(visual, "PoleCap", ItemKit.Tube(0.03f, 0.03f, 0.06f, 8), Mat.Gold, gilt, new Vector3(x, 0.2f, z - 0.03f), new Vector3(90f, 0f, 0f));
                foreach (float z in new[] { -0.14f, 0.14f })
                    PropKit.Put(visual, "PoleStrap", ItemKit.Torus(0.032f, 0.008f, 12, 5), Mat.Gold, gilt, new Vector3(x, 0.2f, z), new Vector3(90f, 0f, 0f));
            }
            MeshKit.MergeParts(visual);
            glow = new GameObject("ReliquaryLight").AddComponent<Light>();
            glow.transform.SetParent(visual, false);
            glow.transform.localPosition = Vector3.up * 0.5f;
            glow.color = new Color(1f, 0.82f, 0.5f);
            glow.range = 5f;
            glow.intensity = 1.6f;
            glow.shadows = LightShadows.None;
        }
    }
}
