using System.Collections.Generic;
using Deepbound.Classes;
using Deepbound.Combat;
using Deepbound.Enemies;
using UnityEngine;

namespace Deepbound.Art
{
    public static class Impacts
    {
        public enum Weapon : byte { Blade, Blunt, Pierce, Spell }
        public enum Body : byte { Flesh, Bone, Armour, Stone, Slime, Spirit }

        public const float BodyGap = 0.09f;
        private static readonly Dictionary<Health, float> lastStruck = new Dictionary<Health, float>();

        public static Weapon WeaponOf(ClassId cls, bool heirloom)
        {
            switch (cls)
            {
                case ClassId.Knight: return heirloom ? Weapon.Blunt : Weapon.Blade;
                case ClassId.Rogue: return Weapon.Blade;
                case ClassId.Flagellant: case ClassId.Gaoler: return Weapon.Blunt;
                case ClassId.Ranger: return Weapon.Pierce;
                default: return Weapon.Spell;
            }
        }

        public static Body BodyOf(Health h)
        {
            if (h == null || !h.TryGetComponent<EnemyBrain>(out var brain)) return Body.Stone;
            switch (brain.BodyKind)
            {
                case CharacterArt.SkeletonKind.Slime: return Body.Slime;
                case CharacterArt.SkeletonKind.AbyssalSplitter: case CharacterArt.SkeletonKind.Wraith: case CharacterArt.SkeletonKind.Mourner: case CharacterArt.SkeletonKind.AbyssEye: return Body.Spirit;
                case CharacterArt.SkeletonKind.Gargoyle: return Body.Stone;
                case CharacterArt.SkeletonKind.Shieldbearer: case CharacterArt.SkeletonKind.Gravewarden: case CharacterArt.SkeletonKind.King: case CharacterArt.SkeletonKind.Bellringer: case CharacterArt.SkeletonKind.StandardBearer: case CharacterArt.SkeletonKind.ChainWarden: return Body.Armour;
                case CharacterArt.SkeletonKind.Ghoul: case CharacterArt.SkeletonKind.Brute: case CharacterArt.SkeletonKind.Mimic: case CharacterArt.SkeletonKind.Plaguebearer:
                case CharacterArt.SkeletonKind.FrostWight: case CharacterArt.SkeletonKind.Entling: case CharacterArt.SkeletonKind.Hoarder: case CharacterArt.SkeletonKind.InkLamprey:
                case CharacterArt.SkeletonKind.WitheringHag: case CharacterArt.SkeletonKind.SirenHusk: case CharacterArt.SkeletonKind.Flagellant: return Body.Flesh;
                default: return Body.Bone;
            }
        }

        public static void Struck(Health target, float amount)
        {
            if (target == null || target.Team != Team.Enemies) return;
            float now = Time.time;
            if (lastStruck.TryGetValue(target, out float at) && now - at < BodyGap) return;
            if (lastStruck.Count > 64) lastStruck.Clear();
            lastStruck[target] = now;
            float weight = Mathf.Clamp01(amount / Mathf.Max(1f, target.Max.Value) * 5f);
            var where = target.Center;
            float v = 0.3f + 0.25f * weight;
            switch (BodyOf(target))
            {
                case Body.Bone: Sfx.Play(Sound.Rattle, where, v, Random.Range(1.15f, 1.35f)); Sfx.Play(Sound.BoneBreak, where, v * 0.7f, 1.35f); break;
                case Body.Armour: Sfx.Play(Sound.Block, where, v, 1.3f); break;
                case Body.Stone: Sfx.Play(Sound.Slam, where, v, 1.45f); break;
                case Body.Slime: Sfx.Play(Sound.Slime, where, v + 0.15f, 1.1f); break;
                case Body.Spirit: Sfx.Play(Sound.Whisper, where, v * 0.8f, 1.8f); break;
                default: Sfx.Play(Sound.Thud, where, v, 0.85f); break;
            }
        }

        public static void Landed(Weapon w, bool heavy)
        {
            switch (w)
            {
                case Weapon.Blade: Sfx.Play2D(Sound.Unsheathe, heavy ? 0.3f : 0.2f); break;
                case Weapon.Blunt: Sfx.Play2D(Sound.Bash, heavy ? 0.35f : 0.22f); break;
                case Weapon.Pierce: Sfx.Play2D(Sound.Graze, heavy ? 0.35f : 0.25f); break;
            }
            if (heavy) Sfx.Play2D(Sound.Thud, 0.4f);
        }

        public static void Crit(Vector3 at)
        {
            Sfx.Play(Sound.Shatter, at, 0.45f, 1.9f);
            Sfx.Play(Sound.Bash, at, 0.6f, 1.35f);
        }

        public static void Down(Vector3 at)
        {
            Sfx.Play(Sound.Grunt, at + Vector3.up * 1.2f, 0.75f, 0.8f);
            Sfx.Play(Sound.Thud, at + Vector3.up * 0.2f, 1f, 0.6f);
        }
    }
}
