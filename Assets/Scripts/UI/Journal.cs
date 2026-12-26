using System.Collections.Generic;
using UnityEngine;
using Deepbound.Core;

namespace Deepbound.UI
{
    public static class Journal
    {
        public struct Entry { public int Floor; public string Title, Text; }

        public static readonly Entry[] Entries =
        {
            new Entry { Floor = 0, Title = "A digger's prayer", Text = "Lord, I have carried four hundred of my neighbours down to the niches this year, and stacked them neat as cordwood so that they lie close to You. When the Last Morning comes, let them wake in the right order. Let them wake knowing their own faces. Let them not wake before." },
            new Entry { Floor = 0, Title = "The Baron's oath", Text = "Writ at the first door of the Ossuary, in the Baron's own hand: Nothing passes. Not the dead rising, not the living descending, not my son, not my God. I will hold this door until the Last Morning or until the stone forgets me. Below it, in another hand: the stone has not forgotten him." },
            new Entry { Floor = 0, Title = "First expedition, day three", Text = "We have found the anvil. It was standing in a chapel of skulls with its fire still in it, and no smith. Gerrit says we carry it up. Old Maud says we leave it, that a fire that burns four hundred years without wood is not a fire. We are carrying it up." },

            new Entry { Floor = 1, Title = "A ledger, water-stained", Text = "Interest owed by the estate of the late Aldous Vane: eleven hundred crowns. Interest owed by the estate of the late Maren Holt: four hundred crowns. Interest owed by the river: everything. The river does not pay. Note to self: speak to the river." },
            new Entry { Floor = 1, Title = "The year the river froze", Text = "The water came in under the vault doors in the spring and froze in the autumn with the drowned still standing in it. We cut a road through them with picks. They watched us cut it. In the thaw they were gone, and the road had been walked." },
            new Entry { Floor = 1, Title = "On the Mourners", Text = "The weeping statues were carved for the merchant families, a mourner for every grave, so the dead would never lie unwept. The carvers were paid by the tear. I have counted the statues on the Lantern Stair three times this week. The count goes up." },

            new Entry { Floor = 2, Title = "The coronation of Ossric", Text = "And the Cardinal set the crown upon him and said: you shall rule the city of the buried until the Last Morning. And Ossric asked: and after? And the Cardinal did not answer, and the king took that for a promise." },
            new Entry { Floor = 2, Title = "Rules of the Hollow Court", Text = "One. The king's judgement falls upon one subject at a time. Two. A judgement borne by many is borne lightly. Three. The Royal Guard shields the king while they stand. Four. The lanterns of the court hold the light of courtiers who displeased him. Do not break them. (Someone has written beneath: break them.)" },
            new Entry { Floor = 2, Title = "A courtier's last letter", Text = "My love, they are putting my light in a lantern by the throne, so that I may serve forever. If you come down for me, do not try to carry me home in my body. Break the glass. I will find my own way to you." },

            new Entry { Floor = 3, Title = "The hymn, first verse", Text = "Sleep, you who were carried down. Sleep, you who carried. The morning is coming and it is not yet. I will sing until it is. I will sing until it is. I will sing until" },
            new Entry { Floor = 3, Title = "The Cardinal's confession", Text = "Each night the hymn takes a little more of me. Tonight it took my name. I do not need a name to sing. When it has taken everything, I wonder what will be left holding the note." },
            new Entry { Floor = 3, Title = "Beneath the altar", Text = "There are three seals under the altar of the Black Cathedral, and the hymn was never meant for the dead of Cathedra at all. We sang them to sleep only so that they would not wake the thing we were singing to. If you are reading this, the singing has stopped." },

            new Entry { Floor = 4, Title = "Eulogy for the Gravewarden", Text = "Here stood Baron Ravenhold, first of his line, who swore at the first door that nothing would pass and kept his word four hundred years. Something passed. It was you. He did not seem to mind, at the end. He seemed tired, and then he seemed nothing at all." },
            new Entry { Floor = 4, Title = "Eulogy for the Tide Lich", Text = "Aldous Vane, banker of the Drowned Vaults, who would not be parted from his ledgers. The river took the vault, the vault took the ledgers, and the ledgers took him. In the end he was owed everything and paid nothing, which is, the merchant says, a banker's idea of heaven." },
            new Entry { Floor = 4, Title = "Eulogy for the Hollow King", Text = "Ossric, last king of Cathedra, promised a reign until the Last Morning. He ruled. He judged. He waited. He asked, at the end, whether the morning was always so cold. It is, your Majesty. We are sorry. Somebody should have told you." },
            new Entry { Floor = 4, Title = "Eulogy for the Pale Cardinal", Text = "The one who sang. For four hundred years the hymn took a little more of them each night: their sleep, their name, their face. What was left was only the note. You stopped the note. Brother Aldric sang for the Cardinal that night, badly, in the shrine. It was the first hymn sung for them in four centuries." },
            new Entry { Floor = 4, Title = "The Unsung", Text = "It had never been sung to. It did not know what a song was for. You showed it: a song is for the end of something. It understood, we think, at the very last. In the castle above, the dealer stopped shuffling, and the cat came in from the shaft and slept by the fire all night, for the first time anyone remembers." },
            new Entry { Floor = 4, Title = "Eulogy for the Twice-Crowned", Text = "Ossric had an elder brother, and the Cardinal crowned him too, in secret, so that Cathedra would have a king whichever way the war went. He had one crown and one shadow, and for four hundred years they passed the first between them so that neither would have to be the second. At the end he asked which of them had been real. We did not know. We buried both." },
            new Entry { Floor = 4, Title = "Eulogy for the Choirmaster", Text = "He taught the dead to sing in tune, which nobody had managed with the living. He kept time with a bone baton for four hundred years and never once missed the downbeat. The hymn missed him, after. You could hear the gap where he used to be." },
            new Entry { Floor = 4, Title = "The Ember Archon", Text = "Vharoth, who kept the old furnace under the world, and grew and shrank with its breath. The fire was there before the castle and will be there after. It does not need a keeper. It had one anyway, for a while, and then you came down the burning stair and it had one fewer." },

            new Entry { Floor = 5, Title = "Old Maud's whistle", Text = Progression.Expedition.Roll[0].Note },
            new Entry { Floor = 5, Title = "Pell's lantern", Text = Progression.Expedition.Roll[1].Note },
            new Entry { Floor = 5, Title = "Sister Ines's beads", Text = Progression.Expedition.Roll[2].Note },
            new Entry { Floor = 5, Title = "Gerrit's ring", Text = Progression.Expedition.Roll[3].Note },
            new Entry { Floor = 5, Title = "The fifth name", Text = "The dealer laid four cards face up on the felt, and on each one, scratched with a fingerbone: a whistle, a lantern, a string of beads, a ring. Then it turned a fifth, the Jack of Spades, and under the jack was scratched JORY. Jory went up the rope with the anvil and told nobody, because by the time it reached the top it could not talk any more. It has been dealing cards in the tent ever since, waiting for someone to bring the others home. It deals you in." },
        };

        public static int ExpeditionPage(int member)
        {
            int n = 0;
            for (int i = 0; i < Entries.Length; i++)
                if (Entries[i].Floor == 5) { if (n == member) return i; n++; }
            return -1;
        }

        private const string Key = "deepbound.journal";
        private static HashSet<int> found;

        public static bool TestMode;

        private static HashSet<int> Found
        {
            get
            {
                if (found != null) return found;
                found = new HashSet<int>();
                if (TestMode) return found;
                try
                {
                    int bits = Prefs.GetInt(Key, 0);
                    for (int i = 0; i < Entries.Length; i++) if ((bits & (1 << i)) != 0) found.Add(i);
                }
                catch (System.Exception e) { Debug.LogWarning("[Journal] pages not read: " + e.Message); }
                return found;
            }
        }

        public static bool Has(int i) => Found.Contains(i);
        public static int Count => Found.Count;

        public static bool Add(int i)
        {
            if (i < 0 || i >= Entries.Length || !Found.Add(i)) return false;
            if (TestMode) return true;
            int bits = 0;
            foreach (var f in Found) bits |= 1 << f;
            Prefs.SetInt(Key, bits); Prefs.Save();
            return true;
        }

        public static int EulogyFor(int deed)
        {
            string title = deed == (int)Progression.Deeds.Deed.TwiceCrowned ? "Eulogy for the Twice-Crowned" : deed == 19 ? "Eulogy for the Choirmaster" : deed == 21 ? "The Ember Archon" : null;
            if (title != null) { for (int i = 0; i < Entries.Length; i++) if (Entries[i].Title == title) return i; return -1; }
            int n = 0;
            for (int i = 0; i < Entries.Length; i++)
                if (Entries[i].Floor == 4) { if (n == deed && deed <= 4) return i; n++; }
            return -1;
        }

        public static int PickFor(int depth, System.Random rng)
        {
            var options = new List<int>();

            for (int i = 0; i < Entries.Length; i++) if (Entries[i].Floor == Mathf.Clamp(depth, 0, 3)) options.Add(i);
            foreach (var i in options) if (!Has(i)) return i;
            return options.Count > 0 ? options[rng.Next(options.Count)] : 0;
        }
    }
}
