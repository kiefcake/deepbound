using Deepbound.Art;
using Deepbound.Combat;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class BruteBrain : EnemyBrain
    {
        [SerializeField] protected float poundRadius = 2.8f;

        protected override bool Heavy => true;

        protected override bool OwnsCrushTell => true;

        protected override bool UsesMoveSet => false;

        public const float HurlReach = 3.5f, HurlMin = 5f, HurlMax = 15f, HurlCooldown = 10f, HurlWindup = 0.85f, HurlFlight = 0.9f;
        private float nextHurl, hurlRelease = -1f;
        private World.ThrowHandle hurling;
        private Vector3 hurlAt;
        public int Hurls { get; private set; }

        public const float PinChance = 0.4f, PinTickShare = 0.3f;
        private float nextPinTick;

        private World.ThrowHandle KegInReach()
        {
            World.ThrowHandle best = null;
            float bestDist = HurlReach;
            foreach (var c in World.Carryable.All)
            {
                if (!(c is World.ThrowHandle keg) || !keg.Ready || keg.GetComponent<World.Breakable>().Type.Value != World.Breakable.Kind.PowderBarrel) continue;
                float d = FlatDistance(keg.transform.position);
                if (d < bestDist) { bestDist = d; best = keg; }
            }
            return best;
        }

        protected override bool ChooseSpecialAttack(float distanceToTarget)
        {
            if (Time.time < nextHurl || distanceToTarget < HurlMin || distanceToTarget > HurlMax) return false;
            nextHurl = Time.time + 1.5f;
            var keg = KegInReach();
            if (keg == null || !CombatQuery.ClearLine(transform.position + Vector3.up * 1.5f, target)) return false;
            nextHurl = Time.time + HurlCooldown;
            hurling = keg;
            float wind = HurlWindup * Pace;
            hurlAt = Aim.Lead(target, keg.transform.position, distanceToTarget / (wind + HurlFlight), LeadSkill);
            hurlAt.y = target.transform.position.y;
            hurlRelease = Time.time + wind;
            busyUntil = hurlRelease + 0.6f;
            agent.isStopped = true;
            var look = target.transform.position - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
            HurlWarnRpc(hurlAt, wind + HurlFlight + World.Breakable.FuseSeconds);
            TellSpecial(wind);
            return true;
        }

        public string HurlWhy { get; private set; } = "";

        public bool ServerDebugHurl(Health at)
        {
            target = at;
            nextHurl = 0f;
            var keg = KegInReach();
            float d = FlatDistance(at.transform.position);
            var eye = transform.position + Vector3.up * 1.5f;
            bool line = CombatQuery.ClearLine(eye, at);
            string blocker = !line && Physics.Linecast(eye, at.Center, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? " by " + hit.collider.name : "";
            HurlWhy = $"distance {d:F1}, keg {(keg != null)}, line {line}{blocker}";
            return ChooseSpecialAttack(d);
        }

        protected override void Update()
        {
            if (IsServer && hurlRelease > 0f && Time.time >= hurlRelease && !IsDead)
            {
                hurlRelease = -1f;
                if (hurling != null && hurling.Ready)
                {
                    hurling.ServerLob(hurlAt, HurlFlight, NetworkObjectId);
                    Hurls++;
                }
                PlayActionRpc(RigAction.Slam, 0.3f);
            }
            if (seizing != null && TickPin()) return;
            base.Update();
        }

        public bool ServerDebugPin(Health victim)
        {
            ResetGrabCooldown();
            target = victim;
            if (!BeginSeize(victim, Player.PlayerDebuffs.SeizePin)) return false;
            nextPinTick = Time.time + 1f;
            return true;
        }

        private bool TickPin()
        {
            if (!SeizeHolds()) return false;
            agent.isStopped = true;
            busyUntil = Time.time + 0.3f;
            var to = seizing.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
            if (Time.time >= nextPinTick)
            {
                nextPinTick = Time.time + 1f;
                if (seizing.TryGetComponent<Health>(out var crushed)) crushed.ServerDamage(damage * PinTickShare, transform.position, NetworkObjectId);
                PlayActionRpc(RigAction.Slam, 0.35f);
            }
            return true;
        }

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.ClientsAndHost)]
        private void HurlWarnRpc(Vector3 at, float seconds)
        {
            Telegraph.Show(at, World.Breakable.BlastRadius, seconds, this);
            Rig?.Play(RigAction.Cast, HurlWindup);
            Sfx.Play(Sound.Growl, transform.position + Vector3.up * 1.5f, 0.8f, 0.7f);
        }

        protected override void BeginAttack()
        {
            base.BeginAttack();

            var at = transform.position + transform.forward * 1.2f;

            TelegraphRpc(at, poundRadius, Mathf.Max(0.1f, strikeAt - Time.time));
        }

        protected override void Strike()
        {
            PlayActionRpc(RigAction.Slam, 0.3f);
            var at = transform.position + transform.forward * 1.2f;
            foreach (var victim in CombatQuery.Circle(at, poundRadius, Team.Players))
            {
                victim.ServerDamage(CrushHit, at, NetworkObjectId);
                if (!Seizing && Random.value < PinChance && BeginSeize(victim, Player.PlayerDebuffs.SeizePin)) { nextPinTick = Time.time + 1f; continue; }
                if (victim.TryGetComponent<Player.PlayerDebuffs>(out var daze)) DisableGap.Daze(daze, 1.6f);
                var push = victim.transform.position - at;
                push.y = 0f;
                if (victim.TryGetComponent<Player.KnockbackReceiver>(out var k)) k.KnockbackRpc(push.normalized * 9f + Vector3.up * 3f);
            }
            LandCrush(at);
            PoundFxRpc(at);
        }

        protected override void InterruptWindup(float stagger)
        {
            CancelTelegraphRpc();
            base.InterruptWindup(stagger);
        }

        public override void ServerStun(float seconds)
        {
            if (hurlRelease > 0f)
            {
                hurlRelease = -1f;
                CancelTelegraphRpc();
            }
            if (WindingUp) CancelTelegraphRpc();
            base.ServerStun(Mathf.Min(seconds, 0.8f));
        }

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.ClientsAndHost)]
        private void TelegraphRpc(Vector3 at, float radius, float duration)
        {
            Telegraph.Show(at, radius, duration, this);
            Rig?.Play(RigAction.Slam, duration + 0.3f);
        }

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.ClientsAndHost)]
        private void CancelTelegraphRpc() => Telegraph.Cancel(this);

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.ClientsAndHost)]
        private void PoundFxRpc(Vector3 at)
        {
            Sfx.Play(Sound.Slam, at, 0.9f, 1.15f);
            var local = Player.NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < 9f) local.ViewModelBlockImpact();
        }
    }
}
