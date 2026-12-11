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
        private const string GorrHint = "Keep moving: its spit and its pools poison. Holy water cleanses.";
        private const string GorrSecondHint = "Wounded, its slams leave rot on the floor: fight it away from the pools.";
        private const float GorrScale = 1.5f;
        private static readonly float[] GorrGates = { 0.75f, 0.45f, 0.2f };
        private float GorrShockwaveCooldown => health.Fraction < 0.5f ? 10f : 14f;
        private static Color GorrShockwaveColor => new Color(0.6f, 0.9f, 0.3f);
        private static ProjectileKind? GorrQuickKind => ProjectileKind.Spit;
        private bool GorrHunts => base.Hunts;
        private bool GorrCrushes => base.Crushes;
        private bool GorrPulls => base.Pulls;
        private bool GorrDooms => base.Dooms;
        private bool GorrLanceFans => base.LanceFans;
        private bool GorrAutoDash => base.AutoDash;
        private float GorrFuryAfter => base.FuryAfter;
        private float GorrHugLimit => base.HugLimit;
        private bool GorrWeakPointStartsOpen => base.WeakPointStartsOpen;
        private DashStyle GorrDash => base.Dash;

        private const float GorrSlamRadius = 5.5f, GorrSlamWindup = 1.3f;
        private const int GorrBloomWaves = 4;
        private const float GorrBloomGap = 1.7f, GorrBloomTell = 1.2f, GorrBloomRadius = 2.6f;
        public const float RotRadius = 3.2f, RotSeconds = 8f;
        private static readonly Color GorrBile = new Color(0.55f, 0.9f, 0.25f);
        private float gorrSlamAt = -1f;
        private float gorrNextRotTick;
        private readonly List<(Vector3 at, float until)> gorrRot = new List<(Vector3, float)>();

        public int RotPools => gorrRot.Count;
        public int BloomEruptions { get; private set; }

        public void ServerDebugRot() => GorrAddRot(transform.position);

        public void ServerDebugBloom() => StartCoroutine(GorrRotBloom());

        private void GorrSpawn() => nextSpecial = Time.time + 5f;

        private void GorrDress(HumanoidRig rig)
        {
            var t = rig.Torso;
            GuardianKit.Rot(rig);
            foreach (var (at, r) in new[] { (new Vector3(-0.1f, 0.42f, -0.22f), 0.12f), (new Vector3(0.12f, 0.3f, -0.24f), 0.1f), (new Vector3(0f, 0.12f, 0.2f), 0.14f) })
            {
                var sac = MeshKit.Part(t, "PlagueSac", MeshKit.Ball(r, 9, 7), Mat.Glow, at);
                ArtLibrary.SetGlow(sac.GetComponent<Renderer>(), new Color(0.45f, 0.85f, 0.15f) * 0.9f);
            }
            WeakPoint.Add(t, new Vector3(0f, 0.12f, 0.24f), 0.1f, new Color(0.5f, 0.95f, 0.2f));
            var flies = MeshKit.Pivot(rig.Head, "Flies", new Vector3(0f, 0.3f, 0f));
            flies.gameObject.AddComponent<Art.Spin>().DegreesPerSecond = 160f;
            for (int i = 0; i < 9; i++)
                MeshKit.Part(flies, "Fly", MeshKit.Ball(0.01f, 4, 3), Mat.Dark, new Vector3(Mathf.Cos(i * 0.7f) * (0.2f + (i % 3) * 0.08f), (i % 4) * 0.06f, Mathf.Sin(i * 0.7f) * (0.2f + (i % 3) * 0.08f)));
        }

        private void GorrApplyForm(HumanoidRig rig, byte form) => base.ApplyForm(rig, form);

        private void GorrBuildKit(byte form) => base.BuildKit(form);

        private void GorrPhaseGate(int index)
        {
            if (index == 1)
            {
                Survive("Rot Bloom", "Swell... and burst...", "The rot erupts where you stand: keep moving, and fight away from the pools it leaves", GorrBloomWaves * GorrBloomGap + GorrBloomTell, () => Summon(scaledPlayers, 4f, 0.8f));
                StartCoroutine(GorrRotBloom());
                return;
            }
            if (index > 1) { FuryTransition("Rot... with... me..."); return; }
            HintFeedRpc(GorrSecondHint);
            Survive("Rot Rising", "Wake, all of you. Feed.", "Survive the rot: move with the spiral and slip its gaps", 8f, () => Summon(1 + scaledPlayers, 4f, 0.8f));
            StartPattern(new Pattern
            {
                Arms = 4, Interval = 0.12f, Speed = 10.5f, Spin = 13f, FlipEvery = 2.5f, Kind = ProjectileKind.Spit, Duration = 7.6f, AimedEvery = 1.5f, Range = 24f,
                Damage = damage * 0.35f, Origin = Orbit(1.8f, 60f, 0f, 1.6f),
                OnHit = hit => { if (hit.TryGetComponent<PlayerDebuffs>(out var d)) d.ServerPoison(3f, 3f + 1.5f * scaledDepth); },
            });
        }

        private void GorrBeginAttack() => WardenSwing();

        private bool GorrSpecial(float distanceToTarget)
        {
            if (TryShockwave()) return true;
            if (Time.time < nextSpecial) return false;
            if (distanceToTarget > GorrSlamRadius + 3f)
            {
                BeginVolley(ProjectileKind.Spit, fury ? 7 : 5, 12f, 13f, false);
                nextSpecial = Time.time + 6f * FuryPace;
                return true;
            }
            GorrBeginSlam();
            nextSpecial = Time.time + 8f * FuryPace;
            return true;
        }

        private bool GorrDebugSecond()
        {
            GorrBeginSlam();
            return true;
        }

        private bool GorrUpdate()
        {
            GorrTickRot();
            if (gorrSlamAt > 0f)
            {
                agent.isStopped = true;
                if (Time.time >= gorrSlamAt) GorrSlamLand();
                return true;
            }
            return HoldForVolley();
        }

        private void GorrStun(float seconds)
        {
            if (gorrSlamAt > 0f) { gorrSlamAt = -1f; CancelTelegraphRpc(); }
            volleyAt = -1f;
            base.ServerStun(Mathf.Min(seconds, StunCap));
        }

        private void GorrBroken()
        {
            gorrSlamAt = -1f;
            volleyAt = -1f;
        }

        private void GorrBeginSlam()
        {
            float tell = Tell(GorrSlamWindup);
            gorrSlamAt = Time.time + tell;
            busyUntil = gorrSlamAt + 1f;
            PlayActionRpc(RigAction.Cast, tell + 0.3f);
            TintedKeyedCircleRpc(transform.position, GorrSlamRadius, tell, Telegraph.Poison);
        }

        private void GorrSlamLand()
        {
            gorrSlamAt = -1f;
            foreach (var victim in CombatQuery.Circle(transform.position, GorrSlamRadius, Team.Players))
            {
                victim.ServerDamage(damage * 1.5f, transform.position, NetworkObjectId);
                if (victim.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerPoison(5f, 4f + 2f * scaledDepth);
                else KnockFromBody(victim);
            }
            GorrSlamFxRpc(transform.position, GorrSlamRadius);
            if (Second) GorrAddRot(transform.position);
        }

        private System.Collections.IEnumerator GorrRotBloom()
        {
            for (int w = 0; w < GorrBloomWaves && !IsDead; w++)
            {
                var spots = new List<Vector3>();
                foreach (var p in PlayerLife.All)
                {
                    if (p == null || !p.Targetable) continue;
                    var at = PredictedFeet(p, GorrBloomTell);
                    spots.Add(at);
                    TintedCircleRpc(at, GorrBloomRadius, GorrBloomTell, Telegraph.Poison);
                }
                PlayActionRpc(RigAction.Cast, 0.6f);
                yield return new WaitForSeconds(GorrBloomTell);
                foreach (var at in spots)
                {
                    if (IsDead) yield break;
                    foreach (var v in CombatQuery.Circle(at, GorrBloomRadius, Team.Players))
                    {
                        v.ServerDamage(damage * 0.7f, at + Vector3.up, NetworkObjectId);
                        if (v.TryGetComponent<PlayerDebuffs>(out var d)) d.ServerPoison(3f, 3f + 1.5f * scaledDepth);
                        KnockPlayer(v, Vector3.up * 5f);
                    }
                    GorrSlamFxRpc(at, GorrBloomRadius);
                    GorrAddRot(at);
                    BloomEruptions++;
                }
                yield return new WaitForSeconds(GorrBloomGap - GorrBloomTell);
            }
        }

        private void GorrAddRot(Vector3 at)
        {
            at = Vfx.Floor(at);
            if (gorrRot.Count >= 3) gorrRot.RemoveAt(0);
            gorrRot.Add((at, Time.time + RotSeconds));
            GorrRotFxRpc(at, RotRadius, RotSeconds);
            SecondMoves++;
        }

        private void GorrTickRot()
        {
            if (gorrRot.Count == 0 || Time.time < gorrNextRotTick) return;
            gorrNextRotTick = Time.time + 0.5f;
            for (int i = gorrRot.Count - 1; i >= 0; i--)
            {
                if (Time.time >= gorrRot[i].until) { gorrRot.RemoveAt(i); continue; }
                foreach (var v in CombatQuery.Circle(gorrRot[i].at, RotRadius, Team.Players))
                    if (v.TryGetComponent<PlayerDebuffs>(out var d)) d.ServerPoison(1.5f, 3f + 1.5f * scaledDepth);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrSlamFxRpc(Vector3 at, float radius)
        {
            Sfx.Play(Sound.Summon, at + Vector3.up, 0.9f, 0.6f);
            Vfx.Ring(at, radius, GorrBile, 0.6f);
            Vfx.Smoke(at, 6, radius * 0.6f, 2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GorrRotFxRpc(Vector3 at, float radius, float seconds)
        {
            var pool = MeshKit.Part(null, "Rot Pool", MeshKit.Cylinder(radius, radius, 0.02f, 28), Mat.Telegraph, at + Vector3.up * 0.04f);
            if (pool.TryGetComponent<Collider>(out var col)) Destroy(col);
            var rend = pool.GetComponent<Renderer>();
            ArtLibrary.Tint(rend, new Color(0.3f, 0.45f, 0.08f, 0.1f));
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var rim = MeshKit.Part(pool.transform, "Rim", MeshKit.Cylinder(radius + 0.06f, radius + 0.06f, 0.01f, 28), Mat.Glow, Vector3.down * 0.012f);
            if (rim.TryGetComponent<Collider>(out var rc)) Destroy(rc);
            ArtLibrary.SetGlow(rim.GetComponent<Renderer>(), new Color(0.35f, 0.6f, 0.1f) * 0.18f);
            Destroy(pool, seconds);
            Vfx.Ring(at + Vector3.up * 0.05f, radius, GorrBile, 0.6f);
            Vfx.Smoke(at, 3, radius * 0.5f, 1.6f);
            Sfx.Play(Sound.Slime, at + Vector3.up, 1f, 0.7f);
        }
    }
}
