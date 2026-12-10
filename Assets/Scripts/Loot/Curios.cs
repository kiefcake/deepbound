using UnityEngine;

namespace Deepbound.Loot
{
    public enum Curio : byte { None = 0, GraveLantern = 1, DrownedBell = 2, SaintsFinger = 3, TallymansCoin = 4, GraveWasps = 5, MirrorShard = 6, ChalkOfPassage = 7 }

    public enum KeyKind : byte { None = 0, Bone = 1, Iron = 2, Gilded = 3 }

    public static class Curios
    {
        public const int Count = 7;
        public const float LanternSeconds = 25f, LanternRadius = 14f;
        public const float BellRadius = 16f, BellSeconds = 5f;
        public const float FingerRange = 15f, FingerHealth = 0.3f;
        public const float CoinSeconds = 90f;
        public const float WaspRadius = 3.5f, WaspSeconds = 5f, WaspSting = 6f, WaspFlee = 10f;
        public const float ThrowRange = 16f, Flight = 0.6f;
        public const float MirrorSeconds = 6f, MirrorReflect = 2.5f, MirrorFloor = 12f, MirrorSpeed = 24f, MirrorRange = 40f, MirrorWatchAngle = 45f;
        public const float ChalkSeconds = 40f, ChalkReach = 4.5f, ChalkStep = 0.8f, ChalkDraw = 0.8f;

        public static string Name(Curio c) => c switch
        {
            Curio.GraveLantern => "Grave Lantern",
            Curio.DrownedBell => "Drowned Bell",
            Curio.SaintsFinger => "Saint's Finger",
            Curio.TallymansCoin => "Tallyman's Coin",
            Curio.GraveWasps => "Jar of Grave Wasps",
            Curio.MirrorShard => "Mirror Shard",
            Curio.ChalkOfPassage => "Chalk of Passage",
            _ => "",
        };

        public static string Short(Curio c) => c switch
        {
            Curio.GraveLantern => "Lantern",
            Curio.DrownedBell => "Bell",
            Curio.SaintsFinger => "Finger",
            Curio.TallymansCoin => "Coin",
            Curio.GraveWasps => "Wasps",
            Curio.MirrorShard => "Mirror",
            Curio.ChalkOfPassage => "Chalk",
            _ => "",
        };

        public static string Describe(Curio c) => c switch
        {
            Curio.GraveLantern => "Light it for 25 s: hidden plates, mimics, cracked walls and lurking dead within 14 m show themselves to the whole party.",
            Curio.DrownedBell => "Throw it: wherever it lands it tolls for 5 s, and the dead within 16 m turn and go to it.",
            Curio.SaintsFinger => "Raise a fallen ally within 15 m at 30% health.",
            Curio.TallymansCoin => "Pay the Tallyman: he comes 90 s later, and if he is already here he leaves.",
            Curio.GraveWasps => "Throw the jar: the dead it bursts on flee in panic for 5 s, stung as they run, and drop any key they carry.",
            Curio.MirrorShard => "Raise it for 6 s: missiles that strike you fly back at their sender, and the glass shows what stands behind you.",
            Curio.ChalkOfPassage => "Draw a door on a wall within reach: for 40 s each of the party may step through it once and come out at the waystone.",
            _ => "",
        };

        public static int Charges(Curio c) => c switch
        {
            Curio.GraveLantern => 2,
            Curio.DrownedBell => 3,
            Curio.GraveWasps => 2,
            Curio.MirrorShard => 2,
            _ => 1,
        };

        public static bool Thrown(Curio c) => c == Curio.DrownedBell || c == Curio.GraveWasps;

        public static Color Color(Curio c) => c switch
        {
            Curio.GraveLantern => new Color(0.65f, 0.9f, 1f),
            Curio.DrownedBell => new Color(0.4f, 0.85f, 0.7f),
            Curio.SaintsFinger => new Color(1f, 0.88f, 0.55f),
            Curio.TallymansCoin => new Color(0.85f, 0.75f, 0.5f),
            Curio.GraveWasps => new Color(1f, 0.7f, 0.15f),
            Curio.MirrorShard => new Color(0.8f, 0.9f, 1f),
            Curio.ChalkOfPassage => new Color(0.96f, 0.94f, 0.86f),
            _ => UnityEngine.Color.white,
        };

        public static Curio Random() => (Curio)UnityEngine.Random.Range(1, Count + 1);

        public static string KeyName(KeyKind k) => k switch
        {
            KeyKind.Bone => "Bone Key",
            KeyKind.Iron => "Iron Key",
            KeyKind.Gilded => "Gilded Key",
            _ => "",
        };

        public static Color KeyColor(KeyKind k) => k switch
        {
            KeyKind.Bone => new Color(0.92f, 0.86f, 0.7f),
            KeyKind.Iron => new Color(0.62f, 0.68f, 0.78f),
            KeyKind.Gilded => new Color(1f, 0.8f, 0.3f),
            _ => UnityEngine.Color.white,
        };

        public static byte Bit(KeyKind k) => (byte)(1 << ((int)k - 1));

        public static KeyKind[] KeysFor(int depth) =>
            depth >= 5 ? new[] { KeyKind.Bone, KeyKind.Iron, KeyKind.Gilded } : depth >= 2 ? new[] { KeyKind.Bone, KeyKind.Iron } : new[] { KeyKind.Bone };
    }
}
