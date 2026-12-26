using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class TormentorBrain : EnemyBrain
    {
        public const float PreferredRange = 11f, OrbSpeed = 9f, OrbRange = 18f, GagSeconds = 2.5f;
        private static readonly Color Violet = new Color(0.7f, 0.45f, 1f);

        public override bool WadesLava => true;

        protected override void DressRig(HumanoidRig rig)
        {
            CharacterArt.Bedevil(rig, new CharacterArt.DevilLook { Horns = 1.3f, Tail = true, Eyes = PlayerDebuffs.ConfuseColor, Hide = new Color(0.34f, 0.08f, 0.1f) });
            if (rig.Head == null) return;
            ArtLibrary.Tint(MeshKit.Part(rig.Head, "Mask", MeshKit.Box(new Vector3(0.2f, 0.17f, 0.04f)), Mat.Bone, new Vector3(0f, 0.13f, 0.13f)).GetComponent<Renderer>(), new Color(0.75f, 0.7f, 0.62f));
            var halo = MeshKit.Pivot(rig.Head, "Twirl", new Vector3(0f, 0.42f, 0f));
            halo.gameObject.AddComponent<Spin>().DegreesPerSecond = 160f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                var mote = MeshKit.Part(halo, "Mote", MeshKit.Ball(0.035f, 6, 4), Mat.Glow, new Vector3(Mathf.Cos(a) * 0.24f, (i % 2) * 0.05f, Mathf.Sin(a) * 0.24f));
                ArtLibrary.SetGlow(mote.GetComponent<Renderer>(), (i % 2 == 0 ? PlayerDebuffs.ConfuseColor : Violet) * 1.5f);
            }
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            agent.stoppingDistance = PreferredRange;
            return TryPattern(BulletPattern.Seekers, distanceToTarget);
        }

        protected override void OnPatternHit(Health victim)
        {
            if (victim.TryGetComponent<PlayerDebuffs>(out var deb)) DisableGap.Silence(deb, GagSeconds);
        }

        protected override RigAction RangedPose => RigAction.Cast;

        protected override float RangedRelease => 0.5f;

        protected override void Strike()
        {
            if (target == null) return;
            var origin = transform.position + Vector3.up * 1.7f + transform.forward * 0.4f;
            var dir = AimDir(origin, OrbSpeed);
            Arrows.ServerFire(origin, dir, damage, Team.Players, NetworkObjectId, OrbSpeed, Bewilder, range: OrbRange);
            OrbRpc(origin, dir);
        }

        private static void Bewilder(Health victim)
        {
            if (victim != null && victim.TryGetComponent<PlayerDebuffs>(out var deb)) DisableGap.Confuse(deb, PlayerDebuffs.ConfuseSeconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void OrbRpc(Vector3 origin, Vector3 dir)
        {
            Arrows.SpawnVisual(origin, dir, ProjectileKind.ShadowBolt, OrbSpeed, OrbRange);
            Sfx.Play(Sound.Whisper, origin, 0.6f, 0.8f);
        }
    }
}
