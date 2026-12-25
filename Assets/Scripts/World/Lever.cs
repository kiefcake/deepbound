using Deepbound.Art;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class Lever : Interactable
    {
        private const float RestAngle = -40f, PulledAngle = 60f;

        public readonly NetworkVariable<bool> Pulled = new NetworkVariable<bool>();
        public bool Locked { get; private set; }

        private Transform handle;
        private Renderer gem;
        private float angle, angleVel;

        public override string Prompt(PlayerProgress who) => Pulled.Value ? null : "Pull the vault lever";

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            BuildVisual();
            angle = Pulled.Value ? PulledAngle : RestAngle;
        }

        protected override void ServerUse(PlayerProgress who)
        {
            Pulled.Value = true;
            PullFxRpc();
        }

        public void ServerLock() => Locked = true;

        private void Update()
        {
            Spring.Step(ref angle, ref angleVel, Pulled.Value ? PulledAngle : RestAngle, 150f, 9f, Time.deltaTime);
            if (handle != null) handle.localRotation = Quaternion.Euler(angle, 0f, 0f);
            if (gem != null)
            {
                ArtLibrary.SetGlow(gem, Pulled.Value ? new Color(0.4f, 1f, 0.4f) * 2f : new Color(1f, 0.3f, 0.1f) * 1.2f);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PullFxRpc() { Sfx.Play(Sound.Bash, transform.position + Vector3.up, 0.8f, 0.8f); Sfx.Play(Sound.Chain, transform.position + Vector3.up, 0.6f, 1f); }

        private void BuildVisual()
        {
            var iron = PropKit.DarkIron;
            var stone = new Color(0.62f, 0.6f, 0.58f);
            PropKit.Block(transform, "Surround", new Vector3(0.72f, 0.98f, 0.08f), Mat.StoneWall, stone, new Vector3(0f, 1.3f, -0.01f), default, 0.025f);
            PropKit.Moulding(transform, "Cornice", new Vector3(0f, 1.79f, -0.04f), Quaternion.identity, 0.8f, 0.11f, 0.08f, Mat.StoneWall, stone * 0.92f);
            PropKit.Moulding(transform, "Sill", new Vector3(0f, 0.81f, -0.04f), Quaternion.Euler(0f, 0f, 180f), 0.8f, 0.11f, 0.07f, Mat.StoneWall, stone * 0.92f);
            PropKit.Block(transform, "Plate", new Vector3(0.48f, 0.7f, 0.04f), Mat.Steel, iron, new Vector3(0f, 1.3f, 0.05f), default, 0.012f);
            foreach (float x in new[] { -0.034f, 0.034f })
                PropKit.Put(transform, "Quadrant", PropKit.Arc(0.15f, 0.2f, -50f, 68f, 0.014f, 12), Mat.Steel, iron * 1.25f, new Vector3(x, 1.3f, 0.1f));
            foreach (float x in new[] { -0.19f, 0.19f })
                foreach (float y in new[] { 1.0f, 1.6f })
                    PropKit.RivetAt(transform, "Rivet", new Vector3(x, y, 0.07f), Vector3.forward, 0.022f, iron * 1.2f);
            PropKit.Put(transform, "Boss", ItemKit.Tube(0.06f, 0.05f, 0.05f, 10), Mat.Steel, iron * 1.3f, new Vector3(0f, 1.3f, 0.07f), new Vector3(90f, 0f, 0f));
            handle = MeshKit.Pivot(transform, "Handle", new Vector3(0f, 1.3f, 0.1f));
            PropKit.Put(handle, "Shaft", PropKit.Bevel(new Vector3(0.035f, 0.44f, 0.035f), 0.008f), Mat.Steel, iron * 1.4f, new Vector3(0f, 0.22f, 0f));
            PropKit.Put(handle, "Ferrule", ItemKit.Tube(0.03f, 0.03f, 0.03f, 8), Mat.Gold, PropKit.Brass, new Vector3(0f, 0.43f, 0f));
            PropKit.Put(handle, "Knob", MeshKit.Lathe("leverGrip", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0f), new Vector2(0.042f, 0.04f), new Vector2(0.038f, 0.1f), new Vector2(0.05f, 0.13f), new Vector2(0.03f, 0.16f), new Vector2(0f, 0.16f) }, 10, false),
                Mat.Wood, PropKit.DarkOak, new Vector3(0f, 0.45f, 0f));
            PropKit.Put(transform, "Bezel", ItemKit.Torus(0.06f, 0.014f, 18, 6), Mat.Gold, PropKit.Brass, new Vector3(0f, 1.71f, 0.075f), new Vector3(90f, 0f, 0f));
            gem = PropKit.Glow(transform, "Gem", ItemKit.Cabochon(0.055f, 0.04f), new Color(1f, 0.3f, 0.1f) * 1.2f, new Vector3(0f, 1.71f, 0.07f), new Vector3(90f, 0f, 0f));
            MeshKit.MergeParts(transform);
        }
    }
}
