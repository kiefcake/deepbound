using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class WardenBrain
    {
        private const string MarrowHint = "When the red circle fills around it, get out (or bash it). Jump its shockwaves.";
        private const string MarrowSecondHint = "Wounded, it hurls bone at whoever keeps away: watch for the circle at your feet.";
        private const float MarrowScale = 1.45f;
        private static readonly float[] MarrowGates = { 0.66f, 0.33f };
        private float MarrowShockwaveCooldown => health.Fraction < 0.5f ? 10f : 14f;
        private static Color MarrowShockwaveColor => new Color(1f, 0.6f, 0.3f);
        private static ProjectileKind? MarrowQuickKind => null;
        private bool MarrowHunts => base.Hunts;
        private bool MarrowCrushes => base.Crushes;
        private bool MarrowPulls => base.Pulls;
        private bool MarrowDooms => base.Dooms;
        private bool MarrowLanceFans => base.LanceFans;
        private bool MarrowAutoDash => base.AutoDash;
        private float MarrowFuryAfter => base.FuryAfter;
        private float MarrowHugLimit => base.HugLimit;
        private bool MarrowWeakPointStartsOpen => base.WeakPointStartsOpen;
        private DashStyle MarrowDash => base.Dash;

        private const float MarrowSlamRadius = 5.5f, MarrowSlamWindup = 1.3f;
        private const float MarrowTossRadius = 2.4f, MarrowTossFlight = 1.3f;
        private float marrowSlamAt = -1f;
        private readonly List<(Vector3 at, float when)> marrowTosses = new List<(Vector3, float)>();

        private void MarrowSpawn() => nextSpecial = Time.time + 5f;

        private void MarrowDress(HumanoidRig rig)
        {
            var t = rig.Torso;
            GuardianKit.Colossus(rig);
            for (int i = 0; i < 6; i++)
                MeshKit.Part(t, "BackSpike", MeshKit.Lathe("wardenSpike", new[] { new Vector2(0.05f, 0f), new Vector2(0f, 0.32f) }, 5), Mat.Bone,
                    new Vector3(0f, 0.12f + i * 0.09f, -0.2f), new Vector3(-55f, 0f, (i % 2 == 0 ? 10f : -10f)));
            for (int i = 0; i < 5; i++)
            {
                float a = -50f + i * 25f;
                var at = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.22f, 0.36f - Mathf.Abs(i - 2) * 0.03f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.2f);
                MeshKit.Part(t, "TrophySkull", MeshKit.Ball(0.05f, 7, 5), Mat.Bone, at, default, new Vector3(1f, 1.1f, 1f));
                Tinted(MeshKit.Part(t, "TrophyEye", MeshKit.Box(new Vector3(0.04f, 0.012f, 0.01f)), Mat.Dark, at + new Vector3(0f, 0.01f, 0.045f)), Color.white);
            }
        }

        private void MarrowApplyForm(HumanoidRig rig, byte form) => base.ApplyForm(rig, form);

        private void MarrowBuildKit(byte form) => base.BuildKit(form);

        private void MarrowPhaseGate(int index)
        {
            if (index > 0) { FuryTransition("BONES! MORE BONES!"); return; }
            HintFeedRpc(MarrowSecondHint);
            Transition("Called to Arms", "More bones for the pile!", 1.8f, () => Summon(1 + scaledPlayers, 4f));
        }

        private void MarrowBeginAttack() => WardenSwing();

        private bool MarrowSpecial(float distanceToTarget)
        {
            if (TryShockwave()) return true;
            if (Time.time < nextSpecial) return false;
            if (distanceToTarget > MarrowSlamRadius + 1.5f)
            {
                if (!Second || !MarrowBoneToss()) return false;
                nextSpecial = Time.time + 6f * FuryPace;
                return true;
            }
            MarrowBeginSlam();
            nextSpecial = Time.time + 8f * FuryPace;
            return true;
        }

        private bool MarrowDebugSecond()
        {
            marrowSlamAt = -1f;
            return MarrowBoneToss();
        }

        private bool MarrowUpdate()
        {
            MarrowResolveTosses();
            if (marrowSlamAt <= 0f) return false;
            agent.isStopped = true;
            if (Time.time >= marrowSlamAt) MarrowSlamLand();
            return true;
        }

        private void MarrowStun(float seconds)
        {
            if (marrowSlamAt > 0f) { marrowSlamAt = -1f; CancelTelegraphRpc(); }
            base.ServerStun(Mathf.Min(seconds, StunCap));
        }

        private void MarrowBroken() => marrowSlamAt = -1f;

        private void MarrowBeginSlam()
        {
            float tell = Tell(MarrowSlamWindup);
            marrowSlamAt = Time.time + tell;
            busyUntil = marrowSlamAt + 1f;
            PlayActionRpc(RigAction.Slam, tell + 0.3f);
            CircleTelegraphRpc(transform.position, MarrowSlamRadius, tell, true);
        }

        private void MarrowSlamLand()
        {
            marrowSlamAt = -1f;
            foreach (var victim in CombatQuery.Circle(transform.position, MarrowSlamRadius, Team.Players))
            {
                victim.ServerDamage(damage * 1.5f, transform.position, NetworkObjectId);
                KnockFromBody(victim);
            }
            MarrowSlamFxRpc(transform.position, MarrowSlamRadius);
        }

        private bool MarrowBoneToss()
        {
            if (target == null || !target.TryGetComponent<PlayerLife>(out var quarry)) return false;
            float flight = Tell(MarrowTossFlight);
            var at = PredictedFeet(quarry, flight);
            marrowTosses.Add((at, Time.time + flight));
            busyUntil = Time.time + 0.8f;
            PlayActionRpc(RigAction.Slam, 0.6f);
            TintedCircleRpc(at, MarrowTossRadius, flight, new Color(0.9f, 0.82f, 0.65f, 0.24f));
            MarrowTossFxRpc(transform.position + Vector3.up * 3.2f, at, flight);
            SecondMoves++;
            return true;
        }

        private void MarrowResolveTosses()
        {
            for (int i = marrowTosses.Count - 1; i >= 0; i--)
            {
                if (Time.time < marrowTosses[i].when) continue;
                var at = marrowTosses[i].at;
                marrowTosses.RemoveAt(i);
                foreach (var v in CombatQuery.Circle(at, MarrowTossRadius, Team.Players))
                {
                    v.ServerDamage(damage * 1.2f, at + Vector3.up, NetworkObjectId);
                    var away = v.transform.position - at;
                    away.y = 0f;
                    KnockPlayer(v, (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward) * 7f + Vector3.up * 4f);
                }
                MarrowSlamFxRpc(at, MarrowTossRadius);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MarrowSlamFxRpc(Vector3 at, float radius)
        {
            Sfx.Play(Sound.Slam, at, 1f, 0.6f);
            Vfx.Ring(at, radius, new Color(1f, 0.6f, 0.3f), 0.45f);
            Vfx.Smoke(at, 5, radius * 0.5f, 1.4f);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < 16f) local.ViewModelBlockImpact();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MarrowTossFxRpc(Vector3 from, Vector3 to, float seconds)
        {
            Sfx.Play(Sound.Swing, from, 1f, 0.5f);
            StartCoroutine(MarrowLob(from, to, seconds));
        }

        private System.Collections.IEnumerator MarrowLob(Vector3 from, Vector3 to, float seconds)
        {
            var rock = MeshKit.Part(null, "Bone Toss", MeshKit.Ball(0.55f, 8, 6), Mat.Bone, from);
            if (rock.TryGetComponent<Collider>(out var col)) Destroy(col);
            float h = Mathf.Max(3f, Vector3.Distance(from, to) * 0.35f);
            for (float t = 0f; t < seconds && rock != null; t += Time.deltaTime)
            {
                float k = t / seconds;
                rock.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (4f * h * k * (1f - k));
                rock.transform.Rotate(300f * Time.deltaTime, 170f * Time.deltaTime, 0f);
                yield return null;
            }
            if (rock != null) Destroy(rock);
        }
    }
}
