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
        private const string ChoirHint = "Spread out against the hex bolts. Its weakness ends when it dies.";
        private const string ChoirSecondHint = "Wounded, every hymn has a second verse: move again once the first circles break.";
        private const float ChoirScale = 1.95f;
        private static readonly float[] ChoirGates = { 0.75f, 0.45f, 0.2f };
        private float ChoirShockwaveCooldown => health.Fraction < 0.5f ? 10f : 14f;
        private static Color ChoirShockwaveColor => new Color(0.75f, 0.45f, 1f);
        private static ProjectileKind? ChoirQuickKind => ProjectileKind.ShadowBolt;
        private bool ChoirHunts => base.Hunts;
        private bool ChoirCrushes => base.Crushes;
        private bool ChoirPulls => base.Pulls;
        private bool ChoirDooms => base.Dooms;
        private bool ChoirLanceFans => base.LanceFans;
        private bool ChoirAutoDash => base.AutoDash;
        private float ChoirFuryAfter => base.FuryAfter;
        private float ChoirHugLimit => base.HugLimit;
        private bool ChoirWeakPointStartsOpen => base.WeakPointStartsOpen;
        private DashStyle ChoirDash => base.Dash;

        private const float ChoirHymnRadius = 2.6f, ChoirHymnWindup = 1.4f;
        private static readonly Color ChoirVerse = new Color(0.8f, 0.35f, 1f);
        private bool choirHymnNext;
        private float choirSecondVerseAt = -1f;
        private readonly List<(Vector3 at, float when)> choirHymns = new List<(Vector3, float)>();

        private void ChoirSpawn() => nextSpecial = Time.time + 5f;

        private void ChoirDress(HumanoidRig rig)
        {
            var head = rig.Head;
            var hood = head.Find("Hood");
            if (hood != null) DestroyImmediate(hood.gameObject);
            MeshKit.Part(head, "Circlet", MeshKit.Cylinder(0.14f, 0.14f, 0.03f, 12), Mat.Gold, new Vector3(0f, 0.2f, 0f));
            var halo = MeshKit.Pivot(head, "CandleHalo", new Vector3(0f, 0.42f, 0f));
            halo.gameObject.AddComponent<Art.Spin>().DegreesPerSecond = 25f;
            for (int i = 0; i < 7; i++)
            {
                float a = i * 360f / 7f * Mathf.Deg2Rad;
                var c = new Vector3(Mathf.Cos(a) * 0.32f, 0f, Mathf.Sin(a) * 0.32f);
                Tinted(MeshKit.Part(halo, "Candle", MeshKit.Cylinder(0.018f, 0.018f, 0.1f, 6), Mat.Cloth, c), new Color(0.9f, 0.86f, 0.7f));
                var fl = MeshKit.Part(halo, "CandleFlame", MeshKit.Ball(0.016f, 5, 4), Mat.Glow, c + Vector3.up * 0.07f, default, new Vector3(1f, 1.6f, 1f));
                ArtLibrary.SetGlow(fl.GetComponent<Renderer>(), new Color(0.85f, 0.5f, 1f) * 1.4f);
            }
            if (rig.ArmL == null) return;
            var book = MeshKit.Part(rig.ArmL, "Hymnal", MeshKit.Box(new Vector3(0.2f, 0.03f, 0.15f)), Mat.Leather, new Vector3(0.04f, -0.6f, 0.08f), new Vector3(20f, 0f, 0f));
            Tinted(book, new Color(0.25f, 0.08f, 0.1f));
            MeshKit.Part(rig.ArmL, "Pages", MeshKit.Box(new Vector3(0.18f, 0.035f, 0.13f)), Mat.Bone, new Vector3(0.04f, -0.58f, 0.08f), new Vector3(20f, 0f, 0f));
        }

        private void ChoirApplyForm(HumanoidRig rig, byte form) => base.ApplyForm(rig, form);

        private void ChoirBuildKit(byte form) => base.BuildKit(form);

        private void ChoirPhaseGate(int index)
        {
            if (index == 1)
            {
                var choir = SummonOf(guardPrefab != null ? guardPrefab : minionPrefab, 2 + scaledPlayers, 5f, 1.2f);
                InvulnerableWhile("The Second Choir", "Sing for me. Sing!", "His choir wards him", choir, 24f, () => Taunt("Alone, then. A solo."));
                return;
            }
            if (index > 1)
            {
                Survive("Requiem", "Hear how it ends.", "The rings close in: slip through the gaps", 9f, EnterFury);
                for (int e = 0; e < 2; e++)
                    StartPattern(new Pattern
                    {
                        Arms = 18, Interval = 1.1f, Speed = 7.5f, Spin = e == 0 ? 10f : -10f, Wobble = 6f, Damage = damage * 0.45f, Kind = ProjectileKind.ShadowBolt,
                        Duration = 8.4f, AimedEvery = e == 0 ? 2.1f : 0f, Range = 24f, Origin = Orbit(0.5f, 0f, e * 10f, 1.4f),
                    });
                return;
            }
            HintFeedRpc(ChoirSecondHint);
            Survive("The Choir Sings", "Sing, my choir. SING!", "Survive the hymn: the spirals turn both ways, so keep moving", 9f, () => Summon(1 + scaledPlayers, 4f, 0.8f));
            for (int e = 0; e < 2; e++)
                StartPattern(new Pattern
                {
                    Arms = 3, Interval = 0.13f, Speed = 11f, Spin = e == 0 ? 12f : -12f, Damage = damage * 0.4f, Kind = ProjectileKind.ShadowBolt,
                    Duration = 8.6f, AimedEvery = e == 0 ? 1.6f : 0f, Range = 26f, Origin = Orbit(3f, e == 0 ? 35f : -35f, e * 180f, 1.6f),
                });
        }

        private void ChoirBeginAttack() => WardenSwing();

        private bool ChoirSpecial(float distanceToTarget)
        {
            if (TryShockwave()) return true;
            if (Time.time < nextSpecial) return false;
            if (choirHymnNext)
            {
                ChoirBeginHymn();
                nextSpecial = Time.time + 7f * FuryPace;
                choirHymnNext = fury;
                return true;
            }
            BeginVolley(ProjectileKind.ShadowBolt, 5, 14f, 15f, true);
            nextSpecial = Time.time + 6.5f * FuryPace;
            choirHymnNext = true;
            return true;
        }

        private bool ChoirDebugSecond()
        {
            ChoirBeginHymn();
            return true;
        }

        private bool ChoirUpdate()
        {
            ChoirResolveHymns();
            return HoldForVolley();
        }

        private void ChoirStun(float seconds)
        {
            volleyAt = -1f;
            base.ServerStun(Mathf.Min(seconds, StunCap));
        }

        private void ChoirBroken()
        {
            volleyAt = -1f;
            choirSecondVerseAt = -1f;
        }

        private void ChoirBeginHymn()
        {
            PlayActionRpc(RigAction.Channel, 1f);
            busyUntil = Time.time + 1f;
            ChoirSingVerse();
            if (Second) choirSecondVerseAt = Time.time + Tell(ChoirHymnWindup) + 0.25f;
        }

        private void ChoirSingVerse()
        {
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                var at = PredictedFeet(p, ChoirHymnWindup);
                choirHymns.Add((at, Time.time + ChoirHymnWindup));
                TintedCircleRpc(at, ChoirHymnRadius, ChoirHymnWindup, Telegraph.Madness);
            }
        }

        private void ChoirResolveHymns()
        {
            if (choirSecondVerseAt > 0f && Time.time >= choirSecondVerseAt)
            {
                choirSecondVerseAt = -1f;
                SecondMoves++;
                ChoirSecondVerseRpc();
                ChoirSingVerse();
            }
            for (int i = choirHymns.Count - 1; i >= 0; i--)
            {
                if (Time.time < choirHymns[i].when) continue;
                var at = choirHymns[i].at;
                choirHymns.RemoveAt(i);
                foreach (var v in CombatQuery.Circle(at, ChoirHymnRadius, Team.Players))
                {
                    v.ServerDamage(damage * 0.6f, at + Vector3.up, NetworkObjectId);
                    if (v.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerMania(2.2f);
                }
                ChoirHymnFxRpc(at);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChoirHymnFxRpc(Vector3 at)
        {
            Sfx.Play(Sound.Whisper, at + Vector3.up, 1f, 0.8f);
            Vfx.Ring(at, ChoirHymnRadius, ChoirVerse, 0.4f);
            Vfx.Embers(at, 16, ChoirVerse, 3f, 0.06f, 0.9f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChoirSecondVerseRpc()
        {
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 4.6f, "SECOND VERSE", ChoirVerse);
            Sfx.Play(Sound.Whisper, transform.position + Vector3.up * 2f, 1f, 0.8f);
        }
    }
}
