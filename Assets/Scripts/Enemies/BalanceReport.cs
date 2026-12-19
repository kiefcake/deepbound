using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Deepbound.Enemies
{
    public static class BalanceReport
    {
        private const float SwingDamage = Player.KnightKit.SwingDamage, SwingCycle = 0.6f;

        public struct Loadout
        {
            public int WeaponLevel, Relics;
            public Loot.GearItem Armor, Charm;
            public float Att, Def, Hp, DamageMult;

            public static Loadout For(int depth)
            {
                var k = Classes.ClassDefinition.Knight.BaseStats;
                var l = new Loadout
                {
                    WeaponLevel = Mathf.Clamp(depth, 0, World.Anvil.MaxLevel),

                    Armor = depth >= 1 ? new Loot.GearItem(Loot.GearId.OssuaryPlate, 1, depth - 1) : default,
                    Charm = depth >= 1 ? new Loot.GearItem(Loot.GearId.HuntersTooth, 1, depth - 1) : default,

                    Relics = (depth + 1) / 2,
                };
                float gearAtt = Loot.Gear.StatValue(l.Armor, Core.StatType.ATT) + Loot.Gear.StatValue(l.Charm, Core.StatType.ATT);
                float gearDef = Loot.Gear.StatValue(l.Armor, Core.StatType.DEF) + Loot.Gear.StatValue(l.Charm, Core.StatType.DEF);
                float gearHp = Loot.Gear.StatValue(l.Armor, Core.StatType.HP) + Loot.Gear.StatValue(l.Charm, Core.StatType.HP);

                float shopHp = Mathf.Min(150f, 20f * depth), shopDef = Mathf.Min(10f, 1.2f * depth);
                l.Att = k[(int)Core.StatType.ATT] + 4f * l.WeaponLevel + gearAtt;
                l.Def = k[(int)Core.StatType.DEF] + gearDef + shopDef;
                l.Hp = k[(int)Core.StatType.HP] + gearHp + shopHp;

                l.DamageMult = (l.WeaponLevel >= 3 ? 1.04f : 1f) * (1f + 0.06f * l.Relics) * (l.WeaponLevel >= World.Anvil.AscendedLevel ? World.Anvil.AscendedDamage : 1f);
                return l;
            }

            public override string ToString() => "+" + WeaponLevel + " sword, ATT " + Att.ToString("F0") + ", DEF " + Def.ToString("F0") + ", HP " + Hp.ToString("F0") +
                (Armor.IsEmpty ? "" : ", " + Loot.Gear.Name(Armor) + " + " + Loot.Gear.Name(Charm)) + ", " + Relics + " relic(s)";
        }

        public struct Row
        {
            public string Name;
            public int Depth;
            public float Hp, Hit, SwingsToKill, SecondsToKill, HitsToDown, EnemyDps;
            public string Flag;
        }

        public static List<Row> Compute(IEnumerable<EnemyBrain> prefabs)
        {
            var rows = new List<Row>();
            foreach (var b in prefabs)
            {
                if (b == null) continue;
                for (int depth = 0; depth <= World.DungeonDirector.FinalDepth; depth++)
                {
                    int bossFloor = BossFloor(b);
                    if (bossFloor >= 0 && depth != bossFloor) continue;

                    if (bossFloor < 0 && depth % 2 == 1) continue;
                    bool boss = b is BossBrain;
                    var kit = Loadout.For(depth);
                    float swing = SwingDamage * (0.5f + kit.Att / 50f) * kit.DamageMult * (boss && !kit.Charm.IsEmpty ? 1.25f : 1f);
                    float hp = b.BaseHealth * (boss ? Difficulty.BossHealth(1) : Difficulty.EnemyHealth(1) * Difficulty.RankHealth) * Difficulty.DepthHealth(depth);
                    float perSwing = Mathf.Max(swing - b.BaseDefense * Combat.Health.DefenseWeight, swing * Combat.Health.MinDamageFraction);
                    float hit = b.BaseDamage * Difficulty.Damage(1) * Difficulty.DepthDamage(depth) * (boss ? 1f : Difficulty.RankDamage);
                    float taken = Mathf.Max(hit - kit.Def * Combat.Health.DefenseWeight, hit * Combat.Health.MinDamageFraction);
                    rows.Add(Make(b.name, depth, hp, hit, perSwing, taken, kit.Hp, b.AttackCycle, b));

                    if (b is GravewardenBrain)
                    {
                        float open = GravewardenBrain.Opening / GravewardenBrain.SweepCycle;
                        float fraction = open + (1f - open) * GravewardenBrain.SoloFrontal;
                        rows.Add(Make(b.name + " (solo, from the front)", depth, hp, hit, perSwing * fraction, taken, kit.Hp, b.AttackCycle, b));
                    }
                }
            }
            return rows;
        }

        private static Row Make(string name, int depth, float hp, float hit, float perSwing, float taken, float playerHp, float cycle, EnemyBrain b)
        {
            var row = new Row
            {
                Name = name,
                Depth = depth,
                Hp = hp,
                Hit = hit,
                SwingsToKill = hp / perSwing,
                SecondsToKill = hp / perSwing * SwingCycle,
                HitsToDown = taken > 0f ? playerHp / taken : 999f,
                EnemyDps = taken / Mathf.Max(0.5f, cycle),
            };

            bool boss = b is BossBrain;
            bool heavy = b is BruteBrain || b is GargoyleBrain || b is MimicBrain;

            float maxSwings = boss ? 160f : heavy ? 25f : 12f, minSwings = b is WardenBrain ? 30f : boss ? 50f : 1.6f;
            if (row.SwingsToKill > maxSwings) row.Flag = "TANKY";
            else if (row.SwingsToKill < minSwings) row.Flag = "FRAGILE";
            if (b.BaseDamage > 0f && row.HitsToDown < (boss ? 3f : 4f)) row.Flag = (row.Flag != null ? row.Flag + "+" : "") + "BRUTAL";
            return row;
        }

        private static int BossFloor(EnemyBrain b) => b switch
        {
            GravewardenBrain => 1,
            TideLichBrain => 3,
            HollowKingBrain => 5,
            CardinalBrain => 7,
            UnsungBrain => World.DungeonDirector.FinalDepth,
            WardenBrain w => w.Act * 2,
            _ => -1,
        };

        private static int DeepestFloor(EnemyBrain b) => b switch
        {
            MotherMarrowBrain => 1,
            LanternFisherBrain => 3,
            TwiceCrownedBrain => 5,
            MirrorNunBrain or VharothBrain or ReliquaryBrain => 7,
            _ => BossFloor(b),
        };

        private static readonly float[] WardenHeaviest = { 1.6f, 1.4f, 1.2f, 1.3f, 1.5f };

        public static float HeaviestHit(EnemyBrain b) => b switch
        {
            WardenBrain w => WardenHeaviest[Mathf.Clamp(w.Act, 0, WardenHeaviest.Length - 1)],
            GravewardenBrain => GravewardenBrain.ChargeHit,
            TideLichBrain => 1.1f,
            HollowKingBrain => HollowKingBrain.SlamHit,
            CardinalBrain => CardinalBrain.DescentHit,
            UnsungBrain => UnsungBrain.EclipseHit,
            MotherMarrowBrain => 1.1f,
            LanternFisherBrain => 1.4f,
            TwiceCrownedBrain => 1.3f,
            MirrorNunBrain => MirrorNunBrain.BeamHit,
            VharothBrain => VharothBrain.SkidHit,
            ReliquaryBrain => 1.1f,
            _ => 0f,
        };

        public static List<(string Name, int Depth, float Share)> HitShares(IEnumerable<EnemyBrain> prefabs)
        {
            var shares = new List<(string, int, float)>();
            foreach (var b in prefabs)
            {
                if (!(b is BossBrain)) continue;
                int depth = DeepestFloor(b);
                if (depth >= 0) shares.Add((b.name, depth, BossHitShare(b.BaseDamage, depth, HeaviestHit(b))));
            }
            return shares;
        }

        public const float MaxBossHitShare = 0.45f;

        public static float BossHitShare(float baseDamage, int depth, float hitMult)
        {
            var kit = Loadout.For(depth);
            float hit = baseDamage * hitMult * Difficulty.Damage(1) * Difficulty.DepthDamage(depth);
            float taken = Mathf.Max(hit - kit.Def * Combat.Health.DefenseWeight, hit * Combat.Health.MinDamageFraction);
            return taken / Mathf.Max(1f, kit.Hp);
        }

        public static string Format(List<Row> rows)
        {
            var sb = new StringBuilder();
            for (int d = 0; d <= World.DungeonDirector.FinalDepth; d++) sb.AppendLine("[Balance] loadout floor " + (d + 1) + ": " + Loadout.For(d));
            sb.AppendLine("[Balance] enemy | floor | hp | hit | swings to kill | seconds | hits to down a knight | dps vs knight | flag");
            foreach (var r in rows)
                sb.AppendLine("[Balance] " + r.Name + " | " + (r.Depth + 1) + " | " + r.Hp.ToString("F0") + " | " + r.Hit.ToString("F0") + " | " +
                    r.SwingsToKill.ToString("F1") + " | " + r.SecondsToKill.ToString("F1") + " | " + r.HitsToDown.ToString("F1") + " | " +
                    r.EnemyDps.ToString("F1") + " | " + (r.Flag ?? "ok"));
            return sb.ToString();
        }
    }
}
