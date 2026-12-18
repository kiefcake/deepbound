using Deepbound.Classes;
using Deepbound.Combat;
using Deepbound.Core;
using Deepbound.Loot;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Progression
{
    public partial class PlayerProgress
    {
        public readonly NetworkVariable<byte> Picks = new NetworkVariable<byte>();
        public const int PicksPerSet = 3;

        public readonly NetworkVariable<bool> Lantern = new NetworkVariable<bool>();

        public readonly NetworkVariable<float> ShieldCharge = new NetworkVariable<float>();

        public readonly NetworkVariable<byte> BloodOffered = new NetworkVariable<byte>();

        public void ServerOfferBlood()
        {
            if (!IsServer) return;
            BloodOffered.Value++;
            ApplyToHealth(false);
        }

        public readonly NetworkVariable<byte> SurvivalCut = new NetworkVariable<byte>();

        public bool CanDisarm => ClassId.Value == Classes.ClassId.Rogue || Picks.Value > 0;

        public struct GearSet { public string Name, Bonus; public GearId Armour, Charm; }
        public static readonly GearSet[] Sets =
        {
            new GearSet { Name = "The Unbroken Wall", Bonus = "12% less damage taken", Armour = GearId.BulwarkPlate, Charm = GearId.StoneheartAmulet },
            new GearSet { Name = "The Red Hunger", Bonus = "+10% damage", Armour = GearId.BerserkersHarness, Charm = GearId.GlassHeart },
            new GearSet { Name = "The Long Road", Bonus = "+8% speed", Armour = GearId.PilgrimsMail, Charm = GearId.DuelistsSash },
            new GearSet { Name = "The Bone Choir", Bonus = "potions mend 25% more", Armour = GearId.OssuaryPlate, Charm = GearId.RosaryOfAsh },
            new GearSet { Name = "The Grave Trade", Bonus = "8% shorter cooldowns", Armour = GearId.GravediggersCoat, Charm = GearId.WitchboneFetish },
        };
        public const float SetWallTaken = 0.88f, SetHungerDamage = 1.1f, SetRoadSpeed = 1.08f, SetChoirPotion = 1.25f, SetGraveCooldown = 0.92f;

        public int WornSet
        {
            get
            {
                for (int i = 0; i < Sets.Length; i++) if (Wears(Sets[i].Armour) && Wears(Sets[i].Charm)) return i;
                return -1;
            }
        }

        public static string SetLine(GearId id)
        {
            foreach (var s in Sets)
                if (s.Armour == id || s.Charm == id)
                    return "SET " + s.Name + " (" + Gear.BaseName(s.Armour) + " + " + Gear.BaseName(s.Charm) + "): " + s.Bonus;
            return null;
        }

        public const int MasteryDrills = 6;
        public bool Mastered(StatType s) => DrillCount(s) >= MasteryDrills;

        public static string MasteryText(StatType s) => s switch
        {
            StatType.HP => "HP MASTERY: +5% max health",
            StatType.VIT => "VIT MASTERY: health mends 60% faster",
            StatType.DEF => "DEF MASTERY: blocking costs 30% less mana, 5% less damage taken",
            StatType.ATT => "ATT MASTERY: +5% damage",
            StatType.DEX => "DEX MASTERY: +4% crit chance",
            StatType.MP => "MP MASTERY: mana returns 25% faster",
            StatType.WIS => "WIS MASTERY: 6% shorter cooldowns",
            _ => null,
        };

        public static string ClassGift(ClassId c) => c switch
        {
            Classes.ClassId.Knight => "SHIELD-BORN: the shield up halves spike and flame traps; a raised shield stops the Gravewarden's charge",
            Classes.ClassId.Mage => "ARCANE SENSE: secret walls within 12 m show on your map",
            Classes.ClassId.Cleric => "MERCY: you lift fallen allies twice as fast",
            Classes.ClassId.Rogue => "LIGHT FINGERS: kneel on a spike plate to jam it (no tool), and hidden plates glint near you",
            Classes.ClassId.Ranger => "TRACKER: your map shows the dead 60% further out",
            Classes.ClassId.Flagellant => "SCARRED HIDE: traps bite 30% less",
            Classes.ClassId.Gaoler => "IRON HABIT: traps bite 20% less",
            _ => "APOTHECARY: potions mend 25% more",
        };

        public float BuildAttackScale
        {
            get
            {
                float m = 1f;
                if (WornSet == 1) m *= SetHungerDamage;
                if (Mastered(StatType.ATT)) m *= 1.05f;
                m *= 1f + World.BloodAltar.OfferDamage * BloodOffered.Value;
                return m;
            }
        }

        public float BuildSpeedScale => WornSet == 2 ? SetRoadSpeed : 1f;

        public float BuildCooldownCut => (WornSet == 4 ? 1f - SetGraveCooldown : 0f) + (Mastered(StatType.WIS) ? 0.06f : 0f);

        public float ManaRegenScale => Mastered(StatType.MP) ? 1.25f : 1f;

        public float BuildHealthScale => (1f - World.BloodAltar.OfferFraction * BloodOffered.Value) * (Mastered(StatType.HP) ? 1.05f : 1f);

        public float BuildIncomingScale => (WornSet == 0 ? SetWallTaken : 1f) * (Mastered(StatType.DEF) ? 0.95f : 1f);

        public float BuildCritBonus => Mastered(StatType.DEX) ? 0.04f : 0f;

        public float BuildPotionScale => (WornSet == 3 ? SetChoirPotion : 1f) * (ClassId.Value == Classes.ClassId.PlagueDoctor ? 1.25f : 1f);

        public float BuildRegenScale => Mastered(StatType.VIT) ? 1.6f : 1f;

        public float BuildBlockCostScale => Mastered(StatType.DEF) ? 0.7f : 1f;

        public float TrapScale
        {
            get
            {
                if (ClassId.Value == Classes.ClassId.Flagellant) return 0.7f;
                if (ClassId.Value == Classes.ClassId.Gaoler) return 0.8f;
                if (ClassId.Value == Classes.ClassId.Knight && TryGetComponent<Player.KnightKit>(out var k) && k.ShieldRaised) return 0.5f;
                return 1f;
            }
        }

        private void ResetBuildRun()
        {
            Picks.Value = 0;
            Lantern.Value = false;
            BloodOffered.Value = 0;
            ApplyToHealth(false);
        }

        private void CheckMastery(StatType s)
        {
            if (DrillCount(s) != MasteryDrills) return;
            var text = MasteryText(s);
            if (text != null) MasteryRpc(text);
            ApplyToHealth(false);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MasteryRpc(string text)
        {
            UI.GameHud.ShowTitleCard("BRANN'S MASTERY", text, new Color(1f, 0.85f, 0.45f));
            UI.GameHud.Feed(name + " earns " + text, new Color(1f, 0.85f, 0.45f));
        }
    }
}
