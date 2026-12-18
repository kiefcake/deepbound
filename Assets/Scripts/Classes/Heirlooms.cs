using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using UnityEngine;

namespace Deepbound.Classes
{
    public static class Heirlooms
    {
        public const int FirstDepth = 2, PityDepth = 5, OrreryEmbers = 3, RepeaterMagazine = 8;
        public const float BossChance = 0.3f, EliteChance = 0.04f;
        public static readonly Color CasketColor = new Color(0.95f, 0.72f, 0.36f);

        public static bool Has(ClassId id) => id <= ClassId.Gaoler;

        public static string Name(ClassId id) => id switch
        {
            ClassId.Mage => "The Ember Orrery",
            ClassId.Ranger => "Wyrmbone Repeater",
            ClassId.Rogue => "The Widow's Fang",
            ClassId.Knight => "The Gravebell Maul",
            ClassId.Cleric => "The Pilgrim's Censer",
            ClassId.Flagellant => "Saint Ennor's Thornwhip",
            ClassId.PlagueDoctor => "The Miasma Bellows",
            ClassId.Gaoler => "The Bailiff's Grapnel",
            _ => "",
        };

        public static string Describe(ClassId id) => id switch
        {
            ClassId.Mage => "Hold to kindle up to three embers; release to loose them, each seeking a different foe and bursting on impact.",
            ClassId.Ranger => "Hold to fire eight quick bolts; the last pierces and marks. Reloads by itself when empty.",
            ClassId.Rogue => "Throw the fang through every foe in a line; it cuts them again on the way back. The other hand stabs while it flies.",
            ClassId.Knight => "A slow overhead slam that staggers; the bell's toll then rolls three shockwaves along the ground ahead.",
            ClassId.Cleric => "Swing the censer through foes close by, singeing them; every swing that lands heals you and allies near you.",
            ClassId.Flagellant => "Crack the whip through every foe in a long line; the barbed tip cuts deepest and leaves them bleeding.",
            ClassId.PlagueDoctor => "Hold to spray a cone of blight mist that hurts more the deeper the rot. Drinks mana fast; dry, it only wheezes.",
            ClassId.Gaoler => "Hurl a barbed line nine metres along the ground; it cuts every foe in its path and drags them a step closer.",
            _ => "",
        };

        public static Color Glow(ClassId id) => id switch
        {
            ClassId.Mage => new Color(1f, 0.62f, 0.2f),
            ClassId.Ranger => new Color(0.62f, 0.95f, 0.55f),
            ClassId.Rogue => Art.CharacterArt.FangVenom,
            ClassId.Knight => Art.CharacterArt.GraveToll,
            ClassId.Cleric => Art.CharacterArt.CenserSmoke,
            ClassId.Flagellant => Art.CharacterArt.ThornRed,
            ClassId.PlagueDoctor => Art.CharacterArt.PlagueGreen,
            ClassId.Gaoler => Art.CharacterArt.GaolerIron,
            _ => CasketColor,
        };

        public static bool ServerShouldDrop(int depth)
        {
            if (depth < FirstDepth) return false;
            bool anyWants = false, anyOwns = false;
            foreach (var pl in PlayerLife.All)
            {
                if (pl == null || !pl.TryGetComponent<PlayerProgress>(out var p)) continue;
                if (p.HasWeapon) anyOwns = true;
                else if (Has(p.ClassId.Value)) anyWants = true;
            }
            if (!anyWants) return false;
            return (depth >= PityDepth && !anyOwns) || Random.value < BossChance;
        }

        public static void ServerEliteWeapon(Vector3 at, int depth)
        {
            var dd = World.DungeonDirector.Instance;
            if (dd == null || depth < FirstDepth || Random.value > EliteChance) return;
            var classes = new List<ClassId>();
            foreach (var pl in PlayerLife.All)
                if (pl != null && pl.TryGetComponent<PlayerProgress>(out var p) && Has(p.ClassId.Value)) classes.Add(p.ClassId.Value);
            if (classes.Count == 0) return;
            ushort item = Weapons.Roll(classes[Random.Range(0, classes.Count)], depth);
            if (item != 0) dd.ServerDropLoot(at, LootKind.Heirloom, item, at);
        }

        public static List<Health> ConeTargets(Vector3 origin, Vector3 forward, float range, float degrees, int count)
        {
            var found = CombatQuery.Arc(origin, forward, range, degrees, Team.Enemies);
            found.RemoveAll(h => h.Team != Team.Enemies);
            found.Sort((a, b) => Angle(origin, forward, a).CompareTo(Angle(origin, forward, b)));
            if (found.Count > count) found.RemoveRange(count, found.Count - count);
            return found;
        }

        private static float Angle(Vector3 origin, Vector3 forward, Health h) => Vector3.Angle(forward, h.Center - origin);
    }
}
