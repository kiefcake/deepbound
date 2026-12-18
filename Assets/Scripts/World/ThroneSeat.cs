using System.Collections;
using Deepbound.Art;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class ThroneSeat : Interactable
    {
        public const float SeatHeight = 1.8f, SeatBack = 0.45f, SitSeconds = 3.6f, StrainSeconds = 1.3f, PlopDelay = 0.45f;
        private static readonly Vector3 StepOff = new Vector3(0f, 0.85f, 1f);
        private static readonly Color Muck = new Color(0.36f, 0.25f, 0.13f);

        public readonly NetworkVariable<ulong> Sitter = new NetworkVariable<ulong>(ulong.MaxValue);

        public int Sittings { get; private set; }

        public override float Range => 4.2f;

        public Vector3 SeatPoint => transform.position + transform.rotation * new Vector3(0f, SeatHeight, -SeatBack);

        public override string Prompt(PlayerProgress who) => Sitter.Value == ulong.MaxValue ? "Sit" : null;

        protected override void ServerUse(PlayerProgress who)
        {
            if (Sitter.Value != ulong.MaxValue) return;
            Sitter.Value = who.NetworkObjectId;
            Sittings++;
            SitRpc(who.NetworkObjectId);
            StartCoroutine(ServerRelease());
        }

        private IEnumerator ServerRelease()
        {
            yield return new WaitForSeconds(SitSeconds);
            Sitter.Value = ulong.MaxValue;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SitRpc(ulong who) => StartCoroutine(Sit(who));

        private IEnumerator Sit(ulong who)
        {
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(who, out var obj)) yield break;
            FirstPersonMotor motor = null;
            Emotes emotes = null;
            if (obj.IsOwner && obj.TryGetComponent(out motor) && obj.TryGetComponent(out emotes))
            {
                motor.Teleport(SeatPoint, transform.rotation);
                motor.PinTo(SeatPoint);
                emotes.SitDown();
            }
            yield return new WaitForSeconds(StrainSeconds);
            var seat = SeatPoint + Vector3.up * 0.25f;
            Sfx.Play(Sound.Slime, seat, 0.9f, 0.5f);
            Sfx.Play(Sound.Squeak, seat, 0.55f, 0.42f);
            Vfx.Smoke(seat, 2, 0.3f, 1.4f);
            Vfx.Embers(seat, 10, Muck, 1.6f, 0.07f, 1.1f);
            yield return new WaitForSeconds(PlopDelay);
            Sfx.Play(Sound.Splash, seat, 0.5f, 1.7f);
            yield return new WaitForSeconds(SitSeconds - StrainSeconds - PlopDelay);
            if (motor == null || !motor.Pinned) yield break;
            motor.Unpin(transform.position + transform.rotation * StepOff);
            emotes.StandUp();
        }
    }
}
