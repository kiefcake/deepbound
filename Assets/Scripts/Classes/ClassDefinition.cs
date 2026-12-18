using Deepbound.Core;
using UnityEngine;

namespace Deepbound.Classes
{
    public enum ClassId : byte { Knight = 0, Mage = 1, Cleric = 2, Rogue = 3, Ranger = 4, Flagellant = 5, PlagueDoctor = 6, Gaoler = 7 }

    public class ClassDefinition
    {
        public string Name;
        public string Role;
        public float[] BaseStats = new float[Stats.Count];

        public StatBlock Build()
        {
            var block = new StatBlock();
            for (int i = 0; i < Stats.Count; i++)
            {
                block.SetBase((StatType)i, BaseStats[i]);
            }
            return block;
        }

        private static ClassDefinition Make(string name, string role,
            float hp, float mp, float att, float def, float spd, float dex, float vit, float wis)
        {
            var c = new ClassDefinition { Name = name, Role = role };
            c.BaseStats = new[] { hp, mp, att, def, spd, dex, vit, wis };
            return c;
        }

        public static readonly ClassDefinition Knight = Make("Knight", "Tank",
            hp: 240, mp: 100, att: 20, def: 6, spd: 44, dex: 45, vit: 40, wis: 20);

        public static readonly ClassDefinition Mage = Make("Mage", "Burst / Control",
            hp: 160, mp: 120, att: 26, def: 0, spd: 49, dex: 50, vit: 25, wis: 45);

        public static readonly ClassDefinition Cleric = Make("Cleric", "Healer / Support",
            hp: 195, mp: 140, att: 16, def: 3, spd: 47, dex: 45, vit: 35, wis: 50);

        public static readonly ClassDefinition Rogue = Make("Rogue", "Assassin",
            hp: 175, mp: 80, att: 24, def: 2, spd: 62, dex: 60, vit: 30, wis: 20);

        public static readonly ClassDefinition Ranger = Make("Ranger", "Marksman / Control",
            hp: 180, mp: 90, att: 24, def: 2, spd: 54, dex: 55, vit: 30, wis: 25);

        public static readonly ClassDefinition Flagellant = Make("Flagellant", "Bruiser / Lifesteal",
            hp: 225, mp: 100, att: 24, def: 2, spd: 51, dex: 46, vit: 42, wis: 18);

        public static readonly ClassDefinition PlagueDoctor = Make("Plague Doctor", "Afflicter / Support",
            hp: 185, mp: 120, att: 20, def: 2, spd: 50, dex: 48, vit: 32, wis: 42);

        public static readonly ClassDefinition Gaoler = Make("Gaoler", "Control / Mid-range",
            hp: 210, mp: 100, att: 21, def: 4, spd: 48, dex: 46, vit: 36, wis: 25);

        public static readonly ClassDefinition[] ById = { Knight, Mage, Cleric, Rogue, Ranger, Flagellant, PlagueDoctor, Gaoler };

        public static (string key, string name, string desc)[] Kit(ClassId id) => id == ClassId.Gaoler
            ? new[]
            {
                ("PASSIVE", "Turnkey", "A chained or hooked enemy takes 20% more damage from your allies."),
                ("LMB", "Chain Lash", "Sweep a 7 m chain in an arc. The last metre hits 70% harder, so hold foes at the chain's length."),
                ("RMB", "Hook", "Throw the hook at an enemy and drag it to 3 m in front of you. Heavy enemies and bosses drag you to them instead. Costs mana."),
                ("Q", "Shackle", "Chain the targeted enemy to the nearest other for 6 s. They share half of all damage, and if they pull 8 m apart both are stunned. Costs mana."),
                ("E", "Gallows", "Plant an iron post. Every enemy within 5 m is chained to it for 8 s and cannot leave the circle. Costs mana."),
            }
            : id == ClassId.Flagellant
            ? new[]
            {
                ("PASSIVE", "Mortification", "Deal up to 40% more damage as your health drops. Every hit restores a little health."),
                ("LMB", "Flail", "Wide, heavy swings. Every third swing is an overhead Crash that bursts on impact."),
                ("RMB", "Scourge", "Sacrifice 10% health to gain mana and Zeal: faster, stronger swings for 5 s."),
                ("Q", "Chains of Penance", "Pull the targeted enemy to you and stun it. Heavy enemies pull you to them instead."),
                ("E", "Penitent Leap", "Leap to the target point and slam down, spending all mana for bonus damage."),
            }
            : id == ClassId.PlagueDoctor
            ? new[]
            {
                ("PASSIVE", "Contagion", "Vials inflict Blight: poison damage, and the target takes 10% more damage from all sources. Repeated vials make it fester, up to four stacks; each stack strengthens the poison and adds 15% to your vial hits. Blight spreads when its host dies."),
                ("LMB", "Vial", "Lob a vial that shatters in a small splash. Costs mana; without it, vials deal reduced damage and do not Blight. Blighted kills restore mana."),
                ("RMB", "Expunge", "Tear the blight out of every enemy within 16 m: 16 damage per stack, and the blight ends. You and allies within 12 m heal 5% plus 3% per stack drawn, up to 30%. Each stack drawn restores 3 mana, up to 45."),
                ("Q", "Miasma", "Create a lingering plague cloud that damages enemies inside it."),
                ("E", "Plague Mask", "Cleanse and heal nearby allies, and make them immune to afflictions for 4 s."),
            }
            : id == ClassId.Ranger
            ? new[]
            {
                ("PASSIVE", "Hunter's Mark", "Three consecutive hits Mark an enemy: it takes 25% more damage from all sources. Mana fills over time and faster from landed arrows; at full mana, your next full draw is a Deadeye shot (2.2x damage)."),
                ("LMB", "Longbow", "Hold to draw, release to fire. Fully drawn arrows pierce."),
                ("RMB", "Disengage", "Leap backwards and loose a frost arrow that chills what it hits."),
                ("Q", "Snare Shot", "Fire a weighted net that roots and damages enemies where it lands. Snared enemies take 25% more damage from your arrows."),
                ("E", "Volley", "Rain arrows on the target area."),
            }
            : id == ClassId.Rogue
            ? new[]
            {
                ("PASSIVE", "Ambush", "Hits on an enemy that has its back to you or is fighting someone else deal 50% more damage (30% against bosses). For 1.5 s after a Shadowstep, every hit on that enemy is an Ambush. Your crosshair turns violet when an Ambush is ready."),
                ("LMB", "Twin Daggers", "Rapid, short-range stabs against a single target."),
                ("RMB", "Fan of Knives", "Throw three knives in a narrow spread. Costs mana."),
                ("Q", "Shadowstep", "Teleport behind the targeted enemy. With no target, dash a short distance forward at half the cooldown."),
                ("E", "Smoke Bomb", "Vanish and lose all enemies. You cannot be targeted inside the cloud for 3 s, even after attacking. Your first strike from the smoke deals double damage and stuns."),
            }
            : id == ClassId.Cleric
            ? new[]
            {
                ("PASSIVE", "Benediction", "Healing beyond full health becomes a holy shield, up to 20% of maximum health. You revive allies twice as fast."),
                ("LMB", "Smite", "Fire bolts of holy light. Deals 35% more damage when playing solo."),
                ("RMB", "Mending Beam", "Hold on an ally to heal them; with no target, slowly heal yourself. Drains mana while active."),
                ("Q", "Consecrate", "Bless an area: allies inside are healed and enemies inside burn."),
                ("E", "Divine Aegis", "Shield all nearby allies against the next 60 damage."),
            }
            : id == ClassId.Mage
            ? new[]
            {
                ("PASSIVE", "Shatter", "Fire damage against a chilled enemy deals 75% more and consumes the chill."),
                ("LMB", "Firebolt", "Hold to cast rapid firebolts. Costs no mana."),
                ("RMB", "Frostbolt", "A heavy bolt that chills the target, slowing it and priming it to Shatter."),
                ("Q", "Tidal Wave", "Send a wave forward that pushes enemies back and stuns them for 0.5 s. In water it hits harder and stuns for 1 s."),
                ("E", "Meteor", "Call a meteor down on the target point. Shatters every chilled enemy in the blast."),
            }
            : new[]
            {
                ("PASSIVE", "Bulwark", "Blocking negates 80% of frontal damage at a mana cost. Attacking within 1.6 s of a block Counters for 40% more damage."),
                ("LMB", "Sword Swing", "A wide sweeping arc that alternates sides. Deals 25% more damage when playing solo."),
                ("RMB", "Block", "Hold to raise your shield. Reduces movement speed."),
                ("Q", "Shield Bash", "Lunge forward and stun the target. Interrupts enemy attacks, including those of bosses."),
                ("E", "War Cry", "Taunt all nearby enemies and halve the damage you take."),
            };

        public static string ComboLine(ClassId id) => id == ClassId.Gaoler
            ? "Chained and hooked enemies take 20% more damage from your allies (Turnkey). Hook a target into the Knight's swing; Shackle two brutes together so one blow lands twice."
            : id == ClassId.Flagellant
            ? "Chains pull enemies into your allies' reach. Crashes Shatter chilled enemies, and a Crash on a Blighted enemy spreads the Blight to everything nearby (Plague Crash)."
            : id == ClassId.PlagueDoctor
            ? "Blighted enemies take 10% more damage from all sources. The Cleric deals 25% more to them (Purge), and the Flagellant's Crash spreads your Blight. Plague Mask removes curses, poison and mania."
            : id == ClassId.Mage
            ? "Frost chills enemies so any heavy hit can Shatter them. Your fire Shatters for 75% bonus damage, and Meteor excels against stunned groups."
            : id == ClassId.Cleric
            ? "Allies in Consecrate deal 20% more damage (Blessed); your beam target deals 15% more (Inspired). A broken Aegis shield explodes. Holy damage deals 25% more to Blighted enemies (Purge)."
            : id == ClassId.Rogue
            ? "Openers stun, making enemies take 25% more damage from everyone (Exposed). Ambush hits Shatter chilled enemies. Allies inside your smoke are hidden as well."
            : id == ClassId.Ranger
            ? "Marked enemies take 25% more damage from all sources, and the Mark transfers when the target dies. Snares stun (Exposed); full draws Shatter chilled enemies."
            : "Shield Bash stuns, making enemies take 25% more damage from everyone (Exposed), and Shatters chilled enemies. Taunted enemies take 15% more damage from your allies (Distracted).";

        public static string Difficulty(ClassId id) => id == ClassId.Gaoler ? "Medium · Hold foes at the end of your chain"
            : id == ClassId.Flagellant ? "Medium · Strongest at low health; sustains by attacking"
            : id == ClassId.PlagueDoctor ? "Medium · Lead your throws and support your allies"
            : id == ClassId.Mage ? "Hard · Fragile; rewards combos and positioning"
            : id == ClassId.Cleric ? "Medium · Keeps the party alive"
            : id == ClassId.Rogue ? "Hard · Relies on attacking from behind"
            : id == ClassId.Ranger ? "Medium · Keep your distance and aim carefully"
            : "Easy · A durable frontline";

        public static string AbilityName(ClassId id, AbilitySlot slot)
        {
            string key = slot == AbilitySlot.Q ? "Q" : "E";
            foreach (var (k, name, _) in Kit(id)) if (k == key) return name;
            return key;
        }

        public static string WeaponName(ClassId id) => id == ClassId.Gaoler ? "Chain"
            : id == ClassId.Flagellant ? "Flail"
            : id == ClassId.PlagueDoctor ? "Alembic"
            : id == ClassId.Mage ? "Staff"
            : id == ClassId.Cleric ? "Mace"
            : id == ClassId.Rogue ? "Daggers"
            : id == ClassId.Ranger ? "Longbow"
            : "Longsword";

        public const float WeaponAttPerLevel = 4f, WeaponDexPerLevel = 2f;

        public static ClassDefinition For(ClassId id) => ById[Mathf.Clamp((int)id, 0, ById.Length - 1)];

        public static string Pitch(ClassId id) => id == ClassId.Gaoler
            ? "Lashes, hooks and shackles foes at mid-range, pinning them for the party to break."
            : id == ClassId.Flagellant
            ? "Trades health for power and sustains through the damage dealt. Strongest near death."
            : id == ClassId.PlagueDoctor
            ? "Weakens enemies with Blight and miasma while healing allies with tonics."
            : id == ClassId.Ranger
            ? "Marks, snares and volleys from range, making the whole party hit harder."
            : id == ClassId.Rogue
            ? "A mobile assassin: lethal from behind, vulnerable from the front."
            : id == ClassId.Cleric
            ? "Heals, shields and revives. Keeps the party alive."
            : id == ClassId.Mage
            ? "Chills with frost and shatters with fire. Fragile, but devastating at range."
            : "Blocks, bashes and taunts, holding the line so others can strike.";
    }
}
