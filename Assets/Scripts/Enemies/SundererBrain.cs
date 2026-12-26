using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class SundererBrain : BruteBrain
    {
        protected override float VisualScale => 1.1f;

        public override bool WadesLava => true;

        protected override void DressRig(HumanoidRig rig)
        {
            CharacterArt.Bedevil(rig, new CharacterArt.DevilLook { Horns = 1.5f, Tail = true, Seams = true, Hide = new Color(0.3f, 0.09f, 0.07f) });
            if (rig.ArmR == null) return;
            var grip = MeshKit.Pivot(rig.ArmR, "SunderHammer", new Vector3(0f, -0.72f, 0.12f), new Vector3(80f, 0f, 0f));
            ArtLibrary.Tint(MeshKit.Part(grip, "Haft", MeshKit.Cylinder(0.045f, 0.04f, 1.1f, 6), Mat.Wood, new Vector3(0f, -0.25f, 0f)).GetComponent<Renderer>(), CharacterArt.DevilChar);
            ArtLibrary.Tint(MeshKit.Part(grip, "Head", MeshKit.Box(new Vector3(0.42f, 0.26f, 0.26f)), Mat.Steel, new Vector3(0f, 0.85f, 0f)).GetComponent<Renderer>(), new Color(0.22f, 0.18f, 0.17f));
            var rune = MeshKit.Part(grip, "Rune", MeshKit.Box(new Vector3(0.44f, 0.06f, 0.27f)), Mat.Glow, new Vector3(0f, 0.85f, 0f));
            ArtLibrary.SetGlow(rune.GetComponent<Renderer>(), PlayerDebuffs.SunderColor * 1.5f);
            foreach (float s in new[] { -1f, 1f })
                ArtLibrary.Tint(MeshKit.Part(grip, "Spike", MeshKit.Lathe("sunderSpike", new[] { new Vector2(0.07f, 0f), new Vector2(0f, 0.18f) }, 5), Mat.Steel, new Vector3(s * 0.21f, 0.85f, 0f), new Vector3(0f, 0f, -s * 90f)).GetComponent<Renderer>(), new Color(0.22f, 0.18f, 0.17f));
        }

        protected override void Strike()
        {
            base.Strike();
            var at = transform.position + transform.forward * 1.2f;
            foreach (var victim in CombatQuery.Circle(at, poundRadius, Team.Players))
                if (victim.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerSunder();
        }
    }
}
