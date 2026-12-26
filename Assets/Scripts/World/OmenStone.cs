using Deepbound.Art;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class OmenStone : Interactable
    {
        private const float TurnSeconds = 0.45f;
        private Renderer sign;
        private Transform carved;
        private Omen shown;
        private float shownAt;
        private Light glow;
        public override float Range => 2.6f;

        public override string Prompt(PlayerProgress who)
        {
            var d = DungeonDirector.Instance;
            if (d == null || !DungeonDirector.InLobby || d.RunInProgress) return null;
            var next = DungeonDirector.NextOmen(d.RunOmen);
            return "Turn the Omen Stone: " + DungeonDirector.OmenName(d.RunOmen) + "  ->  " + DungeonDirector.OmenName(next) +
                (next != Omen.None ? "  (" + DungeonDirector.OmenText(next) + ")" : "");
        }

        protected override void ServerUse(PlayerProgress who)
        {
            var d = DungeonDirector.Instance;
            if (d == null || d.RunInProgress) return;
            d.ServerSetOmen(DungeonDirector.NextOmen(d.RunOmen));
            TurnFxRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void TurnFxRpc()
        {
            var d = DungeonDirector.Instance;
            Sfx.Play(Sound.Slam, transform.position + Vector3.up, 0.6f, 1.6f);
            if (d != null)
            {
                var c = DungeonDirector.OmenColor(d.RunOmen);
                Vfx.Embers(transform.position + Vector3.up * 1.8f, 14, c, 3f, 0.05f, 0.8f);
                UI.GameHud.Feed("The omen for this run: " + DungeonDirector.OmenName(d.RunOmen) +
                    (d.RunOmen != Omen.None ? " — " + DungeonDirector.OmenText(d.RunOmen) : ""), c);
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            var body = MeshKit.Pivot(transform, "Monolith", Vector3.zero);
            OmenArt.Monolith(body);
            glow = new GameObject("OmenLight").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.6f, 0.9f);
            glow.type = LightType.Point;
            glow.range = 5f;
            glow.intensity = 1.6f;
            glow.shadows = LightShadows.None;
        }

        private void Update()
        {
            var d = DungeonDirector.Instance;
            if (d == null || glow == null) return;
            var omen = d.RunOmen;
            if (sign == null || omen != shown) Show(omen);
            float grown = Mathf.Clamp01((Time.time - shownAt) / TurnSeconds);
            sign.transform.localScale = Vector3.one * Mathf.SmoothStep(0.05f, 1f, grown);
            var c = DungeonDirector.OmenColor(omen);
            ArtLibrary.SetGlow(sign, c * (1f + 0.25f * Mathf.Sin(Time.time * 2f) + 1.2f * (1f - grown)));
            glow.color = c;
            glow.intensity = omen == Omen.None ? 0.5f : 1f;
        }

        private void Show(Omen omen)
        {
            if (carved != null) Destroy(carved.gameObject);
            carved = MeshKit.Pivot(transform, "Carved", Vector3.zero);
            sign = OmenArt.Sign(carved, omen);
            shown = omen;
            shownAt = Time.time;
        }
    }
}
