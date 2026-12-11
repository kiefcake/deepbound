using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public partial class WardenBrain
    {
        private const string AldousHint = "It blocks from the front: get round it. Make it charge into a wall and it is open.";
        private const string AldousSecondHint = "Wounded, it charges twice: the second lane is short, so dodge sideways, not back.";
        private const float AldousScale = 2.1f;
        private static readonly float[] AldousGates = { 0.75f, 0.45f, 0.2f };
        private float AldousShockwaveCooldown => health.Fraction < 0.5f ? 10f : 14f;
        private static Color AldousShockwaveColor => new Color(1f, 0.6f, 0.3f);
        private static ProjectileKind? AldousQuickKind => ProjectileKind.Arrow;
        private bool AldousHunts => base.Hunts;
        private bool AldousCrushes => base.Crushes;
        private bool AldousPulls => base.Pulls;
        private bool AldousDooms => base.Dooms;
        private bool AldousLanceFans => base.LanceFans;
        private bool AldousAutoDash => base.AutoDash;
        private float AldousFuryAfter => base.FuryAfter;
        private float AldousHugLimit => base.HugLimit;
        private bool AldousWeakPointStartsOpen => base.WeakPointStartsOpen;
        private DashStyle AldousDash => base.Dash;

        private int aldousCharge;
        private int aldousRechargeLeft;
        private Vector3 aldousChargeDir;
        private float aldousChargeAt, aldousChargeLength, aldousCharged, aldousDazedUntil;
        private readonly HashSet<Health> aldousTrampled = new HashSet<Health>();

        private void AldousSpawn()
        {
            nextSpecial = Time.time + 5f;
            if (IsServer) health.IncomingModifiers.Add(AldousGuardModifier);
        }

        private void AldousDress(HumanoidRig rig)
        {
            var t = rig.Torso; var head = rig.Head;
            var kettle = head.Find("Helm");
            if (kettle != null) DestroyImmediate(kettle.gameObject);
            var aglow = PlateKit.Armour(rig, new PlateKit.Look { Plate = new Color(0.55f, 0.55f, 0.6f), Trim = new Color(0.8f, 0.62f, 0.28f), Glow = new Color(1f, 0.3f, 0.15f), ClosedHelm = true, Horns = false });
            rig.GlowRenderers = aglow.ToArray();
            rig.GlowColor = new Color(1f, 0.3f, 0.15f);
            var tower = rig.ArmL != null ? rig.ArmL.Find("TowerShield") : null;
            if (tower != null) tower.localScale *= 1.2f;
            rig.StrideLength = 1.6f;
            for (int i = 0; i < 5; i++)
                Tinted(MeshKit.Part(head, "Plume", MeshKit.Box(new Vector3(0.05f, 0.3f - i * 0.03f, 0.06f)), Mat.Cloth, new Vector3(0f, 0.3f + i * 0.04f, -0.02f - i * 0.06f), new Vector3(-30f - i * 12f, 0f, 0f)),
                    new Color(0.7f, 0.08f, 0.1f));
            Tinted(MeshKit.Part(t, "Tabard", MeshKit.Box(new Vector3(0.3f, 0.7f, 0.02f)), Mat.Cloth, new Vector3(0f, 0.1f, 0.215f), new Vector3(-4f, 0f, 0f)), new Color(0.32f, 0.08f, 0.36f));
            MeshKit.Part(t, "TabardCrown", MeshKit.Box(new Vector3(0.14f, 0.07f, 0.01f)), Mat.Gold, new Vector3(0f, 0.3f, 0.23f));
        }

        private void AldousApplyForm(HumanoidRig rig, byte form) => base.ApplyForm(rig, form);

        private void AldousBuildKit(byte form) => base.BuildKit(form);

        private void AldousPhaseGate(int index)
        {
            if (index == 1)
            {
                Survive("The Royal Lance", "Down, all of you. DOWN!", "Lances follow your feet", 8.5f, () => Summon(scaledPlayers, 4f, 0.8f));
                StartCoroutine(AldousLanceVolleys(3, 2.6f));
                return;
            }
            if (index > 1)
            {
                Transition("Last of the King's Guard", "I have held this door four hundred years. I can hold it one more hour.", 1.8f, EnterFury);
                return;
            }
            HintFeedRpc(AldousSecondHint);
            var guards = Summon(1 + scaledPlayers, 4.5f);
            InvulnerableWhile("Shield Wall", "To me, the King's guard!", "The King's guard shields Sir Aldous: kick their shields aside and cut them down", guards, 22f,
                () => Taunt("Then I hold the line alone."));
        }

        private void AldousBeginAttack() => WardenSwing();

        private bool AldousSpecial(float distanceToTarget)
        {
            if (TryShockwave()) return true;
            if (Time.time < nextSpecial) return false;
            if (distanceToTarget < 4.5f || !CombatQuery.ClearLine(transform.position + Vector3.up * 1.2f, target)) return false;
            aldousRechargeLeft = Second || fury ? 1 : 0;
            AldousChargeWindup(fury ? 0.8f : 1.1f);
            nextSpecial = Time.time + 9f * FuryPace;
            return true;
        }

        private bool AldousDebugSecond()
        {
            aldousCharge = 0;
            if (target == null) return false;
            aldousRechargeLeft = 1;
            AldousChargeWindup(1.1f);
            return true;
        }

        private bool AldousUpdate()
        {
            if (aldousCharge == 1)
            {
                agent.isStopped = true;
                transform.rotation = Quaternion.LookRotation(aldousChargeDir);
                if (Time.time >= aldousChargeAt) { aldousCharge = 2; aldousCharged = 0f; PlayActionRpc(RigAction.Bash, 0.6f); }
                return true;
            }
            if (aldousCharge == 2) { AldousStepCharge(); return true; }
            if (Time.time < aldousDazedUntil) { agent.isStopped = true; return true; }
            return false;
        }

        private void AldousStun(float seconds)
        {
            if (aldousCharge == 1) { aldousCharge = 0; CancelTelegraphRpc(); }
            if (aldousCharge == 2) return;
            base.ServerStun(Mathf.Min(seconds, StunCap));
        }

        private void AldousBroken()
        {
            if (aldousCharge == 0) return;
            aldousCharge = 0;
            aldousRechargeLeft = 0;
        }

        private System.Collections.IEnumerator AldousLanceVolleys(int count, float gap)
        {
            for (int i = 0; i < count && !IsDead; i++)
            {
                ServerLanceFan();
                yield return new WaitForSeconds(gap);
            }
        }

        private float AldousGuardModifier(float dmg, Vector3 from)
        {
            if (Time.time < aldousDazedUntil || IsStunned) return dmg * 1.4f;
            var to = from - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.25f) return dmg;
            if (aldousCharge != 2 && Vector3.Angle(transform.forward, to) < 60f)
            {
                AldousGuardRpc();
                return dmg * (scaledPlayers <= 1 ? 0.45f : 0.3f);
            }
            return dmg;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void AldousGuardRpc() => Sfx.Play(Sound.Block, transform.position + transform.forward * 0.8f + Vector3.up * 1.6f, 0.8f, 0.75f);

        [Rpc(SendTo.ClientsAndHost)]
        private void AldousAgainRpc()
        {
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 4.6f, "AGAIN!", new Color(1f, 0.6f, 0.3f));
            Sfx.Play(Sound.WarCry, transform.position + Vector3.up * 2f, 1f, 0.8f);
        }

        private void AldousChargeWindup(float windup)
        {
            aldousChargeDir = (target.TryGetComponent<PlayerLife>(out var quarry) ? PredictedFeet(quarry, Tell(windup)) : target.transform.position) - transform.position;
            aldousChargeDir.y = 0f;
            aldousChargeDir.Normalize();
            var from = transform.position;
            aldousChargeLength = 16f;
            if (NavMesh.Raycast(from, from + aldousChargeDir * aldousChargeLength, out var hit, NavMesh.AllAreas)) aldousChargeLength = hit.distance;
            aldousCharge = 1;
            aldousChargeAt = Time.time + Tell(windup);
            aldousTrampled.Clear();
            PlayActionRpc(RigAction.Charge, Tell(windup));
            LineTelegraphRpc(from, aldousChargeDir, aldousChargeLength + 1f, 2.6f, Tell(windup));
        }

        private void AldousStepCharge()
        {
            float step = 14f * Time.deltaTime;
            var before = transform.position;
            agent.Move(aldousChargeDir * step);
            float moved = Vector3.Distance(before, transform.position);
            aldousCharged += moved;
            foreach (var victim in CombatQuery.Circle(transform.position, 1.8f, Team.Players))
            {
                if (!aldousTrampled.Add(victim)) continue;
                victim.ServerDamage(damage * 1.4f, transform.position - aldousChargeDir, NetworkObjectId);
                var side = Vector3.Cross(Vector3.up, aldousChargeDir);
                if (Vector3.Dot(victim.transform.position - transform.position, side) < 0f) side = -side;
                KnockPlayer(victim, (side * 1.2f + aldousChargeDir).normalized * 12f + Vector3.up * 4f);
            }
            if (moved < step * 0.4f)
            {
                aldousCharge = 0;
                aldousDazedUntil = Time.time + 2.6f;
                busyUntil = aldousDazedUntil;
                PlayActionRpc(RigAction.Stagger, 2.6f);
                ImpactFxRpc(transform.position + aldousChargeDir, 14f);
            }
            else if (aldousCharged >= aldousChargeLength + 0.5f)
            {
                aldousCharge = 0;
                busyUntil = Time.time + 0.8f;
                if (aldousRechargeLeft > 0 && target != null && target.IsAlive)
                {
                    aldousRechargeLeft--;
                    SecondMoves++;
                    AldousAgainRpc();
                    AldousChargeWindup(0.75f);
                }
            }
        }
    }
}
