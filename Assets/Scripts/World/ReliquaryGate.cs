using Deepbound.Art;
using Deepbound.Progression;
using UnityEngine;

namespace Deepbound.World
{
    public class ReliquaryGate : Interactable
    {
        private Light glow;
        private float nextMote;

        public override float Range => 2.8f;

        public override string Prompt(PlayerProgress who) => "Open the reliquary door  (the whole party descends; this floor is left behind)";

        protected override void ServerUse(PlayerProgress who)
        {
            if (who == null || DungeonDirector.Instance == null) return;
            DungeonDirector.Instance.ServerEnterReliquary(who.name);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (Application.isBatchMode) return;
            var look = new GameObject("GateLook").transform;
            look.SetParent(transform, false);
            foreach (float side in new[] { -1f, 1f })
            {
                MeshKit.Part(look, "Post", MeshKit.Box(new Vector3(0.28f, 2.8f, 0.28f)), Mat.Gold, new Vector3(side * 1.05f, 1.4f, 0f));
                MeshKit.Part(look, "Finial", MeshKit.Ball(0.17f, 8, 6), Mat.Gold, new Vector3(side * 1.05f, 2.95f, 0f));
            }
            MeshKit.Part(look, "Lintel", MeshKit.Box(new Vector3(2.5f, 0.3f, 0.34f)), Mat.Gold, new Vector3(0f, 2.75f, 0f));
            MeshKit.Part(look, "Cross", MeshKit.Box(new Vector3(0.1f, 0.5f, 0.1f)), Mat.Gold, new Vector3(0f, 3.1f, 0f));
            MeshKit.Part(look, "CrossBar", MeshKit.Box(new Vector3(0.32f, 0.1f, 0.1f)), Mat.Gold, new Vector3(0f, 3.18f, 0f));
            MeshKit.Part(look, "Sill", MeshKit.Box(new Vector3(2.5f, 0.1f, 0.7f)), Mat.Bone, new Vector3(0f, 0.05f, 0f));
            var pane = MeshKit.Part(look, "Pane", MeshKit.Box(new Vector3(1.8f, 2.55f, 0.05f)), Mat.Glow, new Vector3(0f, 1.38f, 0f));
            ArtLibrary.SetGlow(pane.GetComponent<Renderer>(), new Color(1f, 0.85f, 0.45f) * 0.9f);
            pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow = new GameObject("GateLight").AddComponent<Light>();
            glow.transform.SetParent(look, false);
            glow.transform.localPosition = new Vector3(0f, 1.5f, 0.8f);
            glow.type = LightType.Point; glow.color = new Color(1f, 0.85f, 0.5f); glow.range = 7f; glow.intensity = 2.6f; glow.shadows = LightShadows.None;
        }

        private void Update()
        {
            if (glow == null) return;
            glow.intensity = 2.3f + 0.6f * Mathf.Abs(Mathf.Sin(Time.time * 1.7f));
            if (Time.time < nextMote) return;
            nextMote = Time.time + 0.2f;
            Vfx.Embers(transform.position + new Vector3(Random.Range(-0.8f, 0.8f), 0.3f, Random.Range(-0.3f, 0.3f)), 1, new Color(1f, 0.85f, 0.45f), 1.6f, 0.04f, 1.2f);
        }
    }
}
