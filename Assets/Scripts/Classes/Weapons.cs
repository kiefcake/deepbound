using UnityEngine;

namespace Deepbound.Classes
{
    public enum WeaponShape : byte { Wrap, Thrust, Cleave, Slam, Bolt, Beam, Motes, Lob, Fan, Arrow }

    public enum WeaponMark : byte { None, Thundering, Ravenous, Splitting }

    public sealed class WeaponDef
    {
        public int Id;
        public ClassId Class;
        public string Name, Describe;
        public WeaponShape Shape;
        public float Damage, Interval, Windup, Range, Radius, Spread, Speed, Stagger, Heal;
        public int Count;
        public Color Glow;

        public bool Melee => Shape == WeaponShape.Wrap || Shape == WeaponShape.Thrust || Shape == WeaponShape.Cleave || Shape == WeaponShape.Slam;
    }

    public static class Weapons
    {
        public const int FirstId = 16, PerClass = 3, RackSize = 3, RarityCount = 4;
        public const float SwapSeconds = 1f;

        private static readonly WeaponDef[] alternates =
        {
            Def(ClassId.Knight, 1, "Ironbound Flail", "A wide wrap swing that staggers everything around you.", WeaponShape.Wrap, 24f, 0.95f, 0.3f, 3.4f, 3.4f, 0f, 0f, 0.25f, 0f, 0, new Color(0.75f, 0.78f, 0.85f)),
            Def(ClassId.Knight, 2, "Warden's Halberd", "A long thrust that pierces every foe along its line.", WeaponShape.Thrust, 34f, 1.1f, 0.4f, 5.6f, 0.7f, 0f, 0f, 0f, 0f, 0, new Color(0.85f, 0.88f, 0.95f)),
            Def(ClassId.Mage, 1, "Cinder Rod", "Hold to sear a thin beam through up to two foes.", WeaponShape.Beam, 7f, 0.16f, 0f, 15f, 0.45f, 0f, 0f, 0f, 0f, 2, new Color(1f, 0.5f, 0.2f)),
            Def(ClassId.Mage, 2, "Grimoire of Motes", "Looses four homing motes, each seeking a different foe.", WeaponShape.Motes, 12f, 1f, 0.2f, 20f, 0f, 80f, 0f, 0f, 0f, 4, new Color(0.65f, 0.55f, 1f)),
            Def(ClassId.Cleric, 1, "Sunhammer", "A heavy overhead blow that staggers foes where it lands.", WeaponShape.Slam, 36f, 1.25f, 0.5f, 2.6f, 2.6f, 0f, 0f, 0.8f, 0f, 0, new Color(1f, 0.85f, 0.4f)),
            Def(ClassId.Cleric, 2, "Votive Lamp", "A lance of light that hurts foes and heals allies in its line.", WeaponShape.Bolt, 15f, 0.6f, 0.1f, 20f, 0.6f, 0f, 0f, 0f, 8f, 3, new Color(1f, 0.95f, 0.7f)),
            Def(ClassId.Rogue, 1, "Gutter Rapier", "Quick lunging thrusts with long reach.", WeaponShape.Thrust, 13f, 0.38f, 0.1f, 3.6f, 0.45f, 0f, 0f, 0f, 0f, 0, new Color(0.8f, 0.9f, 1f)),
            Def(ClassId.Rogue, 2, "Throwing Knives", "Throws a fan of three knives.", WeaponShape.Fan, 8f, 0.6f, 0.1f, 13f, 0.3f, 12f, 34f, 0f, 0f, 3, new Color(0.7f, 0.95f, 0.75f)),
            Def(ClassId.Ranger, 1, "Hunter's Shortbow", "Fast arrows with low damage.", WeaponShape.Arrow, 9f, 0.3f, 0.05f, 30f, 0f, 0f, 40f, 0f, 0f, 1, new Color(0.7f, 0.95f, 0.55f)),
            Def(ClassId.Ranger, 2, "Siege Crossbow", "A slow bolt that pierces five foes.", WeaponShape.Arrow, 36f, 1.3f, 0.1f, 36f, 0f, 0f, 64f, 0f, 0f, 5, new Color(0.9f, 0.75f, 0.5f)),
            Def(ClassId.Flagellant, 1, "Cat-o'-Nine", "Rapid cracks across a wide cone, hitting up to five foes.", WeaponShape.Cleave, 11f, 0.42f, 0.1f, 3.8f, 0f, 110f, 0f, 0f, 0f, 5, new Color(0.9f, 0.3f, 0.3f)),
            Def(ClassId.Flagellant, 2, "Barbed Hook-Chain", "Hurls a hooked chain that bursts where it lands.", WeaponShape.Lob, 20f, 1f, 0.25f, 11f, 1.8f, 0f, 0f, 0.4f, 0f, 0, new Color(0.75f, 0.35f, 0.35f)),
            Def(ClassId.PlagueDoctor, 1, "Rotwood Cane", "Sweeps a ring of rot around you.", WeaponShape.Wrap, 14f, 0.6f, 0.15f, 2.8f, 2.8f, 0f, 0f, 0f, 0f, 0, new Color(0.55f, 0.85f, 0.35f)),
            Def(ClassId.PlagueDoctor, 2, "Bile Flask", "Lobs a flask that bursts in a wide cloud.", WeaponShape.Lob, 24f, 1.2f, 0.2f, 14f, 2.4f, 0f, 0f, 0f, 0f, 0, new Color(0.6f, 0.9f, 0.3f)),
            Def(ClassId.Gaoler, 1, "Ball and Chain", "Swings a weighted ball that crashes down five metres ahead and staggers.", WeaponShape.Slam, 38f, 1.3f, 0.45f, 5f, 2.4f, 0f, 0f, 0.8f, 0f, 0, new Color(1f, 0.7f, 0.3f)),
            Def(ClassId.Gaoler, 2, "Gibbet Hook", "Hurls a chain hook that pierces up to three foes in a line.", WeaponShape.Bolt, 20f, 0.9f, 0.2f, 14f, 0.5f, 0f, 0f, 0.3f, 0f, 3, new Color(0.8f, 0.85f, 0.95f)),
        };

        private static readonly Color[] rarityColors =
        {
            new Color(0.78f, 0.78f, 0.78f), new Color(0.45f, 0.85f, 0.5f), new Color(0.45f, 0.65f, 1f), new Color(1f, 0.7f, 0.3f),
        };

        private static readonly string[] rarityNames = { "Worn", "Fine", "Superior", "Exalted" };

        private static WeaponDef Def(ClassId cls, int k, string name, string describe, WeaponShape shape, float damage, float interval, float windup, float range, float radius, float spread, float speed, float stagger, float heal, int count, Color glow)
            => new WeaponDef { Id = FirstId + (int)cls * PerClass + k, Class = cls, Name = name, Describe = describe, Shape = shape, Damage = damage, Interval = interval, Windup = windup, Range = range, Radius = radius, Spread = spread, Speed = speed, Stagger = stagger, Heal = heal, Count = count, Glow = glow };

        public static int HeirloomId(ClassId cls) => Heirlooms.Has(cls) ? FirstId + (int)cls * PerClass : 0;

        public static ushort Pack(int id, int rarity) => (ushort)(id | (Mathf.Clamp(rarity, 0, RarityCount - 1) << 8));

        public static int IdOf(ushort item) => item & 0xFF;

        public static int RarityOf(ushort item) => Mathf.Min((item >> 8) & 3, RarityCount - 1);

        public const float MarkChance = 0.3f;

        public static WeaponMark MarkOf(ushort item) => (WeaponMark)((item >> 10) & 3);

        public static ushort WithMark(ushort item, WeaponMark mark) => (ushort)((item & 0x3FF) | ((int)mark << 10));

        public static string MarkName(WeaponMark m) => m == WeaponMark.Thundering ? "Thundering" : m == WeaponMark.Ravenous ? "Ravenous" : m == WeaponMark.Splitting ? "Splitting" : "";

        public static string MarkDescribe(WeaponMark m) =>
            m == WeaponMark.Thundering ? "MYTHIC: every 4th hit calls lightning that chains to 3 enemies."
            : m == WeaponMark.Ravenous ? "MYTHIC: each kill adds 10% damage, up to 50%; 4 s without a kill and the hunger fades."
            : m == WeaponMark.Splitting ? "MYTHIC: every hit also strikes the nearest other enemy within 6 m for half damage."
            : "";

        public static Color MarkColor(WeaponMark m) =>
            m == WeaponMark.Thundering ? new Color(0.55f, 0.8f, 1f) : m == WeaponMark.Ravenous ? new Color(0.95f, 0.2f, 0.15f) : new Color(0.75f, 0.55f, 1f);

        public static bool Fits(ushort item, ClassId cls)
        {
            int id = IdOf(item);
            return id >= FirstId && (id - FirstId) / PerClass == (int)cls && (id - FirstId) % PerClass < PerClass;
        }

        public static WeaponDef Get(int id)
        {
            foreach (var d in alternates) if (d.Id == id) return d;
            return null;
        }

        public static string Name(int id)
        {
            var d = Get(id);
            if (d != null) return d.Name;
            return id >= FirstId ? Heirlooms.Name((ClassId)((id - FirstId) / PerClass)) : "";
        }

        public static string Describe(int id)
        {
            var d = Get(id);
            if (d != null) return d.Describe;
            return id >= FirstId ? Heirlooms.Describe((ClassId)((id - FirstId) / PerClass)) : "";
        }

        public static Color Glow(int id)
        {
            var d = Get(id);
            if (d != null) return d.Glow;
            return id >= FirstId ? Heirlooms.Glow((ClassId)((id - FirstId) / PerClass)) : Heirlooms.CasketColor;
        }

        public static string Label(ushort item) => MarkOf(item) != WeaponMark.None ? MarkName(MarkOf(item)) + " " + Name(IdOf(item)) : RarityName(RarityOf(item)) + " " + Name(IdOf(item));

        public static string RarityName(int rarity) => rarityNames[Mathf.Clamp(rarity, 0, RarityCount - 1)];

        public static Color RarityColor(int rarity) => rarityColors[Mathf.Clamp(rarity, 0, RarityCount - 1)];

        public static float RarityDamage(int rarity) => 1f + 0.08f * Mathf.Clamp(rarity, 0, RarityCount - 1);

        public static int RollRarity(int depth)
        {
            float tier = Mathf.Clamp(depth, 0, 10) * 0.1f;
            float roll = Random.value;
            if (roll < 0.03f + 0.12f * tier) return 3;
            if (roll < 0.1f + 0.25f * tier) return 2;
            return roll < 0.45f + 0.2f * tier ? 1 : 0;
        }

        public static ushort Roll(ClassId cls, int depth)
        {
            if (!Heirlooms.Has(cls)) return 0;
            int rarity = RollRarity(depth);
            var item = Pack(FirstId + (int)cls * PerClass + Random.Range(0, PerClass), rarity);
            return rarity == RarityCount - 1 && Random.value < MarkChance ? WithMark(item, (WeaponMark)Random.Range(1, 4)) : item;
        }

        public static int AlternateCount => alternates.Length;

        public static WeaponDef AlternateAt(int i) => alternates[i];
    }
}
