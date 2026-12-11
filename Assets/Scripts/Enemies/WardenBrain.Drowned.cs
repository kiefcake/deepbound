using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class WardenBrain
    {
        private const string DrownedHint = "Leave the ring before the Black Tide breaks: it freezes your legs.";
        private const string DrownedSecondHint = "Wounded, the Undertow drags you in before the Tide breaks: sprint out as soon as it pulls.";
        private const float DrownedScale = 1.9f;
        private static readonly float[] DrownedGates = { 0.66f, 0.33f };
        private float DrownedShockwaveCooldown => health.Fraction < 0.5f ? 10f : 14f;
        private static Color DrownedShockwaveColor => new Color(0.5f, 0.85f, 1f);
        private static ProjectileKind? DrownedQuickKind => ProjectileKind.Frostbolt;
        private bool DrownedHunts => base.Hunts;
        private bool DrownedCrushes => base.Crushes;
        private bool DrownedPulls => base.Pulls;
        private bool DrownedDooms => base.Dooms;
        private bool DrownedLanceFans => base.LanceFans;
        private bool DrownedAutoDash => base.AutoDash;
        private float DrownedFuryAfter => base.FuryAfter;
        private float DrownedHugLimit => base.HugLimit;
        private bool DrownedWeakPointStartsOpen => base.WeakPointStartsOpen;
        private DashStyle DrownedDash => base.Dash;

        private const float DrownedSlamRadius = 5.5f, DrownedSlamWindup = 1.3f;
        private static readonly Color DrownedTide = new Color(0.5f, 0.85f, 1f);
        private float drownedSlamAt = -1f;

        private void DrownedSpawn() => nextSpecial = Time.time + 5f;

        private void DrownedDress(HumanoidRig rig)
        {
            var t = rig.Torso;
            GuardianKit.Drowned(rig);
            for (int i = 0; i < 10; i++)
            {
                float x = -0.24f + i * 0.053f;
                Tinted(MeshKit.Part(t, "Weed", MeshKit.Box(new Vector3(0.03f, 0.35f + (i % 3) * 0.12f, 0.01f)), Mat.Cloth, new Vector3(x, 0.45f - (i % 3) * 0.06f, (i % 2 == 0 ? 0.16f : -0.17f)), new Vector3(0f, 0f, (i % 2 == 0 ? 6f : -8f))),
                    new Color(0.12f, 0.28f, 0.2f));
            }
            for (int i = 0; i < 8; i++)
                MeshKit.Part(t, "Barnacle", MeshKit.Ball(0.025f, 5, 4), Mat.Rubble, new Vector3(-0.18f + (i % 4) * 0.12f, 0.1f + (i / 4) * 0.3f, 0.17f), default, new Vector3(1f, 0.7f, 1f));
            Tinted(MeshKit.Part(rig.Head, "Crest", MeshKit.Box(new Vector3(0.025f, 0.12f, 0.3f)), Mat.Steel, new Vector3(0f, 0.28f, -0.02f)), new Color(0.35f, 0.55f, 0.5f));
        }

        private void DrownedApplyForm(HumanoidRig rig, byte form) => base.ApplyForm(rig, form);

        private void DrownedBuildKit(byte form) => base.BuildKit(form);

        private void DrownedPhaseGate(int index)
        {
            if (index > 0) { FuryTransition("Down. Into. The. DARK."); return; }
            HintFeedRpc(DrownedSecondHint);
            Transition("The Undertow", "Rise, drowned ones. Rise!", 1.4f, () =>
            {
                Summon(scaledPlayers, 4f, 0.8f);
                StartPattern(new Pattern { Arms = 16, Interval = 0.95f, Speed = 9f, Spin = 360f / 32f + 7f, Damage = damage * 0.5f, Kind = ProjectileKind.Frostbolt, Duration = 3.2f, Range = 24f });
            });
        }

        private void DrownedBeginAttack() => WardenSwing();

        private bool DrownedSpecial(float distanceToTarget)
        {
            if (TryShockwave()) return true;
            if (Time.time < nextSpecial) return false;
            if (distanceToTarget > DrownedSlamRadius + 1.5f)
            {
                if (!Second || !MarrowBoneToss()) return false;
                nextSpecial = Time.time + 6f * FuryPace;
                return true;
            }
            DrownedBeginSlam();
            nextSpecial = Time.time + 8f * FuryPace;
            return true;
        }

        private bool DrownedDebugSecond()
        {
            DrownedBeginSlam();
            return true;
        }

        private bool DrownedUpdate()
        {
            MarrowResolveTosses();
            if (drownedSlamAt <= 0f) return false;
            agent.isStopped = true;
            if (Time.time >= drownedSlamAt) DrownedSlamLand();
            return true;
        }

        private void DrownedStun(float seconds)
        {
            if (drownedSlamAt > 0f) { drownedSlamAt = -1f; CancelTelegraphRpc(); }
            base.ServerStun(Mathf.Min(seconds, StunCap));
        }

        private void DrownedBroken() => drownedSlamAt = -1f;

        private void DrownedBeginSlam()
        {
            float tell = Tell(DrownedSlamWindup);
            drownedSlamAt = Time.time + tell;
            if (Second)
            {
                drownedSlamAt += 0.4f;
                foreach (var p in PlayerLife.All)
                {
                    if (p == null || !p.Targetable) continue;
                    var to = transform.position - p.transform.position;
                    to.y = 0f;
                    float d = to.magnitude;
                    if (d < 2f || d > 14f) continue;
                    KnockPlayer(p.Health, to / d * Mathf.Min(9f, d * 1.1f) + Vector3.up * 2f);
                }
                SecondMoves++;
                DrownedUndertowRpc();
            }
            busyUntil = drownedSlamAt + 1f;
            PlayActionRpc(RigAction.Cast, tell + 0.3f);
            TintedKeyedCircleRpc(transform.position, DrownedSlamRadius, tell, Telegraph.Frost);
        }

        private void DrownedSlamLand()
        {
            drownedSlamAt = -1f;
            foreach (var victim in CombatQuery.Circle(transform.position, DrownedSlamRadius, Team.Players))
            {
                victim.ServerDamage(damage * 1.5f, transform.position, NetworkObjectId);
                if (victim.TryGetComponent<PlayerDebuffs>(out var deb)) { deb.ServerFrostbite(4f); deb.ServerRoot(0.9f); }
                else KnockFromBody(victim);
            }
            DrownedSlamFxRpc(transform.position, DrownedSlamRadius);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DrownedSlamFxRpc(Vector3 at, float radius)
        {
            Sfx.Play(Sound.Shatter, at + Vector3.up, 1f, 0.7f);
            Vfx.IceSpikes(at, radius, 22);
            Vfx.Ring(at, radius, DrownedTide, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DrownedUndertowRpc()
        {
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 4.6f, "THE UNDERTOW", DrownedTide);
            Sfx.Play(Sound.Splash, transform.position + Vector3.up * 2f, 1f, 0.8f);
            Vfx.Ring(Vfx.Floor(transform.position) + Vector3.up * 0.05f, 14f, DrownedTide, 0.7f);
        }
    }
}
