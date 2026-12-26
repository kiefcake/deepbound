using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        public static readonly List<(Vector3 at, Vector3 inward, string text)> Inscriptions = new List<(Vector3, Vector3, string)>();

        private static readonly Dictionary<int, (float height, string[] texts)> InscriptionTable = new Dictionary<int, (float, string[])>
        {
            { 0 * WallPiecesPerKit + 3, (1.5f, new[]
            {
                "HERE LIES ODRIC IRONSIDE, WHO SWORE TO HOLD THE DOOR\nHe held it.",
                "MOTHER MARROW MENDS BELOW\nDo not bring her loose thread.",
                "LADY ESME OF RAVENHOLD\nThe Baron kept her name when he gave away everything else.",
                "WILLEM ASH, OF THE SERGEANT'S COMPANY\nGood footwork. Guard too low.",
                "HERE LIES ONE WHO WOULD NOT TITHE\nThe priest's hand, in smaller letters: Pray for him anyway. Ten gold.",
                "THE NAME IS WORN AWAY\nScratched beneath it, much newer: STILL HERE.",
            }) },
            { 2 * WallPiecesPerKit + 1, (1.85f, new[]
            {
                "OSSRIC, BY GRACE OF THE DEEP, KING\nThe eyes have been scratched out of the canvas.",
                "THE KING'S ELDER BROTHER\nThe crown was painted out, then painted in again.",
                "HER MAJESTY\nNo name. The paint over her face is newer than the frame.",
                "SISTER INES, WHO SANG FOR THE COURT\nPainted mid-verse. Her mouth is still open.",
                "THE ROYAL HUNT\nEvery hound in it has a human face.",
                "A DELVER IN A BORROWED CROWN\nUnder the frame, in charcoal: JORY SAW THE KING AND LIVED. TELL EVERYONE.",
            }) },
            { 3 * WallPiecesPerKit + 1, (1.75f, new[]
            {
                "TO THE CHOIR OF THE NAVE\nWho sang until the singing sang them.",
                "CONSECRATED BY THE PALE CARDINAL\nThe consecration has been chiselled off.",
                "IN MEMORY OF ALL WHO PAID THE TITHE\nThe list runs off the bottom of the tablet.",
                "BROTHER ALDRIC, NOVICE, DEPARTED FOR THE SURFACE\nMay the light forgive him. He took the collection plate.",
                "GERRIT HALE AND COMPANY PASSED HERE WITH THE ANVIL\nSomeone has cut beneath it: ONE CAME BACK DOWN.",
                "THE HYMN HAS NO LAST VERSE\nDo not write one.",
            }) },
            { 4 * WallPiecesPerKit + 3, (1.3f, new[]
            {
                "Old runes, cut deep\nThey read, near enough: BELOW THE STAIR, IT IS STILL SINGING.",
                "Runes worn smooth by hands\nOnly one is left. It means DOOR.",
                "The rune for SEAL, cut four times\nThree of them are cracked.",
                "A ward against forgetting\nWhoever cut it never finished it.",
                "The same rune as the one on Hobb's anvil\nThis one is older.",
                "A name the stones gave the deep\nTHE UNSUNG.",
            }) },
            { 4 * WallPiecesPerKit + 4, (1.3f, new[]
            {
                "Scratched beside the hand\nMAUD WAS RIGHT. NO WOOD.",
                "Scratched beside the hand\nTELL CORWIN NOT TO WAIT.",
                "Scratched beside the hand\n31 STEPS DOWN. 30 BACK UP.",
                "Scratched beside the hand\nI PAID THE TALLYMAN. HE CAME ANYWAY.",
                "Scratched beside the hand\nTHE WALL IS WARM. THE WALL IS",
                "A tally of days cut into the stone\nIt stops at forty.",
            }) },
        };

        private static List<string> inscriptionOrder;

        private static List<string> InscriptionOrder
        {
            get
            {
                if (inscriptionOrder != null) return inscriptionOrder;
                var keys = new List<int>(InscriptionTable.Keys);
                keys.Sort();
                inscriptionOrder = new List<string>();
                foreach (int k in keys) inscriptionOrder.AddRange(InscriptionTable[k].texts);
                return inscriptionOrder;
            }
        }

        public static int InscriptionTotal => InscriptionOrder.Count;

        public static int InscriptionId(string text) => InscriptionOrder.IndexOf(text);

        public static string[] InscriptionsFor(int kit, int index) => InscriptionTable.TryGetValue(kit * WallPiecesPerKit + index, out var entry) ? entry.texts : null;

        private static void Inscribe(int kit, int index, Vector3 at, Vector3 inward, System.Random rng)
        {
            if (!InscriptionTable.TryGetValue(kit * WallPiecesPerKit + index, out var entry)) return;
            Inscriptions.Add((at + Vector3.up * entry.height + inward * 0.15f, inward, entry.texts[rng.Next(entry.texts.Length)]));
        }

        public static string InscriptionSeen(Vector3 eye, Vector3 forward, float range = 2.8f, float cone = 30f)
        {
            string best = null;
            float bestAngle = cone;
            foreach (var (at, inward, text) in Inscriptions)
            {
                var to = at - eye;
                float flat = new Vector2(to.x, to.z).magnitude;
                if (flat > range || Vector3.Dot(inward, -to) < 0.2f * to.magnitude) continue;
                float angle = Vector3.Angle(forward, to);
                if (angle >= bestAngle) continue;
                bestAngle = angle;
                best = text;
            }
            return best;
        }
    }
}
