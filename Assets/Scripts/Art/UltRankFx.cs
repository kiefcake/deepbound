using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public static class UltRankFx
    {
        public enum Kind : byte
        {
            SecondWind, WarlordsCharge, LastStand, MartyrsPole,
            Glacial, Constellation, Rekindle,
            HighNoon, SearingDawn, Ascension, Judgement,
            Flurry, FanOfShadows, Execution, PhantomChain,
            Venom, RendingBite,
            Choir, Rapture, DoubleAmen, Penance,
            Pandemic, Quarantine, MassGrave, Gift,
            IronMaiden, Guilt, Hangman,
        }

        private static readonly Color Rust = new Color(0.75f, 0.42f, 0.22f), Rope = new Color(0.55f, 0.42f, 0.28f), Shield = new Color(0.55f, 0.95f, 0.9f),
            Star = new Color(1f, 0.88f, 0.55f), Sun = new Color(1f, 0.9f, 0.55f, 0.9f), Sear = new Color(1f, 0.55f, 0.22f);

        public static void Play(Kind kind, Vector3 a, Vector3 b, float r)
        {
            switch (kind)
            {
                case Kind.SecondWind:
                    AbilityFx.Uplift(a, ClassFx.Pale, 14);
                    AbilityFx.Spiral(a, ClassFx.Pale, 0.8f, 2.6f, 14, 1.2f);
                    ClassFx.HolyCross(a + Vector3.up * 2.4f, 0.8f, ClassFx.Gold, 1.4f, Vector3.up * 0.6f);
                    Vfx.Flash(a + Vector3.up, ClassFx.Pale, 2f, 4f, 0.3f);
                    Sfx.Play(Sound.Revive, a, 0.5f, 1.4f);
                    break;
                case Kind.WarlordsCharge:
                    ShockwaveRing.Spawn(a, 22f, r, ClassFx.Steel);
                    ClassFx.Cracks(a, r * 0.8f, 10, ClassFx.Gold, 3f);
                    ClassFx.Rubble(Vfx.Floor(a), 10, 6f);
                    Vfx.AbilityFlash(a + Vector3.up, ClassFx.Steel, 4f, 9f, 0.25f);
                    Sfx.Play(Sound.Slam, a, 1f, 0.75f);
                    break;
                case Kind.LastStand:
                    AbilityFx.Column(a, 7f, ClassFx.Gold, 1.4f, 1.3f);
                    AbilityFx.Spiral(a, ClassFx.Holy, 1f, 3f, 16, 1.4f);
                    Sfx.Play(Sound.Revive, a + Vector3.up, 0.9f, 1.1f);
                    break;
                case Kind.MartyrsPole:
                    Vfx.Fireball(a + Vector3.up * 3f, 1.6f, ClassFx.Roar);
                    ClassFx.Shock(a, r, ClassFx.Roar, 1.4f, 0.6f);
                    ClassFx.Cracks(a, r, 12, ClassFx.Fire, 5f);
                    FxSprite.Scorch(a, r * 0.6f);
                    Vfx.Embers(a + Vector3.up * 2f, 30, ClassFx.Fire, 9f, 0.1f, 1.2f);
                    Sfx.Play(Sound.Slam, a, 1f, 0.6f);
                    Sfx.Play(Sound.Fire, a, 1f, 0.8f);
                    Shake(a, 16f, 0.45f);
                    break;
                case Kind.Glacial:
                    Vfx.IceSpikes(a, r, 26);
                    Vfx.IceSpikes(a, r * 0.5f, 12);
                    ClassFx.Shock(a, r, ClassFx.Ice, 1.2f, 0.7f);
                    for (int i = 0; i < 8; i++) ClassFx.Snowflake(a + Random.insideUnitSphere * r * 0.6f + Vector3.up * 1.2f, 0.9f, 1.1f);
                    Vfx.Flash(a + Vector3.up, ClassFx.Ice, 3f, 8f, 0.35f);
                    Sfx.Play(Sound.Frost, a, 0.9f, 0.8f);
                    break;
                case Kind.Constellation:
                    ClassFx.Tether(a + Vector3.up * 0.3f, b + Vector3.up * 0.3f, Star, 0.18f, 3f);
                    AbilityFx.Column(a, 5f, Star, 1.2f, 0.35f);
                    FxSprite.Billboard("star_06", a + Vector3.up * 1.2f, Vector3.up * 0.3f, 2f, 1.6f, 0.4f, Star, 90f);
                    break;
                case Kind.Rekindle:
                    AbilityFx.Streak(a, b, ClassFx.Fire, 1.3f, 0.6f);
                    Vfx.Fireball(b, 0.5f, ClassFx.Fire);
                    Vfx.Embers(a, 20, ClassFx.Fire, 4f, 0.08f, 0.9f);
                    Sfx.Play(Sound.Fire, b, 0.6f, 1.4f);
                    break;
                case Kind.HighNoon:
                    FxSprite.Billboard("flare_01", a + Vector3.up * 4.5f, Vector3.zero, 3f, r * 0.5f, r * 0.7f, Sun, 8f);
                    AbilityFx.Column(a, 6f, ClassFx.Holy, 1.6f, r * 0.45f);
                    ShockwaveRing.Spawn(a, 12f, r, ClassFx.Holy);
                    Vfx.Flash(a + Vector3.up * 3f, ClassFx.Holy, 4f, r * 2f, 0.6f);
                    break;
                case Kind.SearingDawn:
                    ClassFx.Cracks(a, r, 16, Sear, 6f);
                    ClassFx.Shock(a, r, Sear, 0.8f, 0.6f);
                    Vfx.Embers(a + Vector3.up * 0.4f, 44, Sear, 5f, 0.08f, 1.6f);
                    Vfx.Flash(a + Vector3.up, Sear, 3f, r * 1.6f, 0.4f);
                    break;
                case Kind.Ascension:
                    ClassFx.HolyCross(a + Vector3.up * 1.4f, 1.2f, Shield, 1.6f, Vector3.up * 1.4f);
                    AbilityFx.Spiral(a, Shield, 0.9f, 2.4f, 14, 1.2f);
                    Vfx.Ring(a + Vector3.up * 0.05f, 1.5f, Shield, 0.9f);
                    AbilityFx.Bubbles(a + Vector3.up, 1f, Shield, 14);
                    break;
                case Kind.Judgement:
                    ClassFx.FallingStreak(a + Vector3.up * 14f, a);
                    ClassFx.HolyCross(a + Vector3.up * 0.4f, 1.7f, ClassFx.Holy, 1f, Vector3.zero);
                    ClassFx.Shock(a, 2.2f, ClassFx.Holy, 2.4f, 0.45f);
                    Vfx.AbilityFlash(a + Vector3.up, ClassFx.Holy, 5f, 7f, 0.2f);
                    Sfx.Play(Sound.Toll, a, 0.6f, 1.6f);
                    break;
                case Kind.Flurry:
                    ClassFx.CrossCut(a, 1.7f, 3);
                    ClassFx.Shards(a, Vector3.up, 8, ClassFx.Violet, 7f, 0.1f);
                    ClassFx.RogueNick(a, 1.1f);
                    Sfx.Play(Sound.Swing, a, 0.7f, 1.4f);
                    break;
                case Kind.FanOfShadows:
                    for (int i = 0; i < 10; i++)
                        ClassFx.Shards(a + Vector3.up, Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward, 3, ClassFx.Violet, 12f, 0.12f);
                    ShockwaveRing.Spawn(Vfx.Floor(a), 14f, r, ClassFx.Violet);
                    ClassFx.SmokeDome(a, r * 0.5f);
                    Sfx.Play(Sound.Whisper, a, 0.9f, 0.8f);
                    break;
                case Kind.Execution:
                    ClassFx.CrossCut(a, 2.6f, 2);
                    AbilityFx.Column(Vfx.Floor(a), 3.5f, ClassFx.Crimson, 0.7f, 0.5f);
                    ClassFx.Shards(a, Vector3.up, 12, ClassFx.Crimson, 8f, 0.11f);
                    Vfx.AbilityFlash(a, ClassFx.Crimson, 7f, 7f, 0.3f);
                    Sfx.Play(Sound.BoneBreak, a, 1f, 0.7f);
                    break;
                case Kind.PhantomChain:
                    ClassFx.ShadowTear(a, b);
                    AbilityFx.Streak(a, b, ClassFx.Violet, 1.5f, 0.5f);
                    Vfx.Ring(Vfx.Floor(b) + Vector3.up * 0.05f, 1.2f, ClassFx.Violet, 0.5f);
                    break;
                case Kind.Venom:
                    AbilityFx.Bubbles(a, 1.2f, ClassFx.Plague, 16);
                    ClassFx.Cough(a, 1.2f);
                    break;
                case Kind.RendingBite:
                    ClassFx.Glint(a + Vector3.up * 0.4f, ClassFx.Hunter, 1.2f, 0.9f, 45f);
                    ClassFx.Glint(a + Vector3.up * 0.4f, ClassFx.Hunter, 1.2f, 0.9f, -45f);
                    Vfx.Ring(Vfx.Floor(a) + Vector3.up * 0.05f, 1.3f, ClassFx.Hunter, 0.6f);
                    break;
                case Kind.Choir:
                    AbilityFx.Column(a, 5f, ClassFx.Crimson, 1.2f, 1.1f);
                    Vfx.Ring(a + Vector3.up * 0.05f, 2f, ClassFx.Crimson, 0.8f);
                    Vfx.Embers(a + Vector3.up, 14, ClassFx.Crimson, 3f, 0.07f, 1f);
                    break;
                case Kind.Rapture:
                    ClassFx.FlagHook(a, b);
                    ClassFx.Tether(a, b, ClassFx.Crimson, 0.12f, 0.6f);
                    ClassFx.Shards(b, a - b, 5, ClassFx.Crimson, 6f, 0.09f);
                    break;
                case Kind.DoubleAmen:
                    ClassFx.FlagCrater(a, r, 1.4f);
                    ClassFx.Shock(a, r, ClassFx.Crimson, 1.6f, 0.5f);
                    Sfx.Play(Sound.Slam, a, 1f, 0.55f);
                    Shake(a, 14f, 0.4f);
                    break;
                case Kind.Penance:
                    ClassFx.HolyCross(a + Vector3.up * 2.3f, 0.9f, ClassFx.Rose, 1.4f, Vector3.up * 0.5f);
                    AbilityFx.Spiral(a, ClassFx.Rose, 0.8f, 2.4f, 12, 1.2f);
                    AbilityFx.Uplift(a, ClassFx.Rose, 12);
                    break;
                case Kind.Pandemic:
                    ClassFx.Veins(a, new List<Vector3> { b }, 2.4f, 0.4f);
                    ClassFx.Cough(b, 1.8f);
                    AbilityFx.Bubbles(b, 1f, ClassFx.Plague, 12);
                    break;
                case Kind.Quarantine:
                    FxSprite.MagicCircle(a, 2f, 2.5f, new Color(0.55f, 1f, 0.3f, 0.9f));
                    AbilityFx.Column(a, 3.2f, ClassFx.Plague, 2.5f, 1.8f);
                    ShockwaveRing.Spawn(a, 6f, 2f, ClassFx.Plague);
                    Vfx.Smoke(a + Vector3.up * 0.3f, 8, 1f, 2.5f);
                    break;
                case Kind.MassGrave:
                    ClassFx.FesterBurst(a, 4);
                    ClassFx.FlaskBurst(a, r, false, 4f);
                    ShockwaveRing.Spawn(a, 12f, r, ClassFx.Plague);
                    AbilityFx.Bubbles(a, r * 0.5f, ClassFx.Plague, 20);
                    Vfx.Smoke(a, 12, r * 0.6f, 3f);
                    Sfx.Play(Sound.Slime, a, 1f, 0.6f);
                    break;
                case Kind.Gift:
                    AbilityFx.Bubbles(a + Vector3.up, 1.2f, Shield, 16);
                    AbilityFx.Spiral(a, Shield, 1f, 2.2f, 12, 1.2f);
                    Vfx.Ring(a + Vector3.up * 0.05f, 1.4f, Shield, 0.9f);
                    break;
                case Kind.IronMaiden:
                    Vfx.IceSpikes(a, r, 28, Rust);
                    Vfx.IceSpikes(a, r * 0.5f, 12, Rust);
                    ClassFx.Shock(a, r, Rust, 1f, 0.6f);
                    ClassFx.Rubble(Vfx.Floor(a), 8, 4f);
                    Vfx.Flash(a + Vector3.up, Rust, 3f, 8f, 0.3f);
                    Sfx.Play(Sound.Shatter, a, 0.9f, 0.5f);
                    break;
                case Kind.Guilt:
                    ClassFx.Tether(b + Vector3.up, a + Vector3.up * 0.3f, ClassFx.Steel, 0.14f, 0.7f);
                    ClassFx.Shards(b + Vector3.up, a - b, 4, ClassFx.Steel, 5f, 0.09f);
                    Sfx.Play(Sound.Chain, b, 0.6f, 1f);
                    break;
                case Kind.Hangman:
                    ClassFx.Tether(a + Vector3.up * 5f, a + Vector3.up * 1.9f, Rope, 0.1f, 2f);
                    ClassFx.Glint(a + Vector3.up * 1.9f, ClassFx.Crimson, 1.2f, 1.4f, 0f);
                    Vfx.Ring(Vfx.Floor(a) + Vector3.up * 0.05f, 1.1f, ClassFx.Crimson, 0.8f);
                    break;
            }
        }

        public static void Rending(Transform quarry, Vector3 at)
        {
            ClassFx.HuntersMark(quarry, at);
            Play(Kind.RendingBite, at, at, 0f);
        }

        private static void Shake(Vector3 at, float range, float amount)
        {
            var local = Player.NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < range) local.AddShake(amount);
        }
    }
}
