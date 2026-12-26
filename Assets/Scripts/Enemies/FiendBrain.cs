using System.Collections;
using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class FiendBrain : GhoulBrain
    {
        public const int SearTicks = 3;
        public const float SearShare = 0.18f, SearEvery = 0.5f;

        public override bool WadesLava => true;

        protected override void DressRig(HumanoidRig rig) =>
            CharacterArt.Bedevil(rig, new CharacterArt.DevilLook { Horns = 1.15f, Tail = true, Seams = true });

        protected override void OnStrikeHit(Health victim)
        {
            if (victim != null && victim.IsAlive) StartCoroutine(Sear(victim));
        }

        private IEnumerator Sear(Health victim)
        {
            for (int i = 0; i < SearTicks; i++)
            {
                yield return new WaitForSeconds(SearEvery);
                if (victim == null || !victim.IsAlive) yield break;
                victim.ServerDamage(damage * SearShare, victim.transform.position + Vector3.down, NetworkObjectId);
                SearRpc(victim.transform.position);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SearRpc(Vector3 at)
        {
            Vfx.Embers(at + Vector3.up * 0.9f, 6, CharacterArt.DevilEmber, 2.5f, 0.05f, 0.45f);
            Sfx.Play(Sound.Fire, at, 0.35f, 1.4f);
        }
    }
}
