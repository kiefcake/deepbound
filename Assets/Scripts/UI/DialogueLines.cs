using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.World;

namespace Deepbound.UI
{
    public static class DialogueLines
    {
        public static string TradeLabel(FolkId who) => who switch
        {
            FolkId.Silas => "Show me your wares.",
            FolkId.Hobb => "Show me what you've made.",
            FolkId.Aldric => "What does the shrine offer?",
            FolkId.Vey => "Let me see the wardrobe.",
            FolkId.Corwin => "About the road down...",
            FolkId.Brann => "I'll take a drill.",
            FolkId.Ysolde => "Carve your marks with me.",
            FolkId.Marta => "A horn of mead (" + TavernKeep.MeadPrice + " gold).",
            _ => "Trade.",
        };

        public static string Remembered(FolkId who)
        {
            uint b = CampMemory.Now;
            switch (who)
            {
                case FolkId.Hobb when CampMemory.Has(b, FolkId.Hobb): return "*He nods at the chimney.* My father's hammer. I strike the first blow of every morning with it now. You did that.";
                case FolkId.Silas when CampMemory.Has(b, FolkId.Silas): return "That strongbox behind me? Old Pell's. Empty now. Mostly. I keep it to remind me what greed weighs.";
                case FolkId.Marta when CampMemory.Has(b, FolkId.Marta): return "*She pats the cask on the bar.* Deepcellar Black. One cup a night, for whoever came back. Tonight that's you.";
                case FolkId.Vey when CampMemory.Has(b, FolkId.Vey): return "The deep silk is on my rack, darling. I've cut three cloaks from it already. None as good as the one I'm saving.";
                case FolkId.Corwin when CampMemory.Has(b, FolkId.Corwin): return "*He glances at the lamp by the gate.* It burns all night now. The horse looks at it. I think he remembers.";
                case FolkId.Aldric when CampMemory.Has(b, FolkId.Aldric): return "Saint Ossa rests on my dais again. The pilgrims have started coming. Real ones. I hardly know what to charge.";
                case FolkId.Brann when CampMemory.Has(b, FolkId.Brann): return "*He looks up at the standard.* That's my squad flying. Every name is stitched on it. There's room for more. Don't add yours.";
                case FolkId.Ysolde when CampMemory.Has(b, FolkId.Ysolde): return "The stone you carried turns over my circle day and night. It sings, and the others answer. You gave them their voice back.";
            }
            if ((b & 1u) != 0 && who == FolkId.Brann) return "That shield over the gate was the Gravewarden's. I salute it every morning. Not the warden. The ones who took it down.";
            if ((b & 2u) != 0 && who == FolkId.Aldric) return "The Lich's crown sits by my shrine and drips. Always drips. I've stopped asking where the water comes from.";
            if ((b & 4u) != 0 && who == FolkId.Hobb) return "The Hollow King's crown is on a pike by the gong. Bad gold. I wouldn't melt it for a horseshoe.";
            if ((b & 8u) != 0 && who == FolkId.Marta) return "Aye, that's the Cardinal's hat over my bar. Drinks are half price for anyone who can reach it. Nobody can.";
            return null;
        }

        public static string[] About(FolkId who, int favour)
        {
            string[] b, f;
            switch (who)
            {
                case FolkId.Silas:
                    b = new[] { "I buy low and sell to people who are about to die. It's a seller's market.", "Crane's an old name. Older than the castle. We've always been the ones selling the rope.", "The hood? Keeps the rain off. And the questions." };
                    f = new[] { "You pay your debts. That makes you rarer than a whole relic, friend.", "I had a partner once. Went down to fetch a 'sure thing'. I still keep his stool behind the stall.", "Between us: half my stock came up from below in the pockets of people who didn't. I sell it back to the ones who might." };
                    break;
                case FolkId.Hobb:
                    b = new[] { "Thirty years at that anvil. It's never once said thank you. Neither has a customer.", "My father was a smith. His father too. None of us ever made a nail.", "Iron remembers. Hit it wrong and it holds it against you forever. Like people." };
                    f = new[] { "You bring back what you take. That's more than most blades do.", "I forged the portcullis down on the first floor. Don't tell the dead. They're still sore about it.", "There's an edge I've been saving. For someone who'll come back. Keep coming back, and we'll see." };
                    break;
                case FolkId.Aldric:
                    b = new[] { "I took my vows young. Then I took donations. One of those has served me better.", "The light is real, child. It's just expensive to keep lit.", "I pray for every delver who goes down. Out loud, so they can hear what they're paying for." };
                    f = new[] { "You give without being asked. The light notices. So do I. Mostly I do.", "I was a gravedigger before the cloth. I know exactly how deep the dead lie, and they do not stay there.", "Here is a thing I do not say for coin: I am afraid of what's under the Cathedral. Come back up. Please." };
                    break;
                case FolkId.Vey:
                    b = new[] { "I dressed a duchess once. She was buried in it. Still the best-dressed thing down there.", "Cloth is armour for the soul, darling. Plate is armour for the idiot.", "Every stitch is a promise. I keep mine. Delvers don't, mostly. They die." };
                    f = new[] { "You have taste. Unusual, for someone who smells of crypt.", "I sewed Corwin's coat. He's worn it every day for eleven years. That's love, or laziness.", "The colours I keep for you are the ones I'd keep for myself. Don't make me bury them." };
                    break;
                case FolkId.Corwin:
                    b = new[] { "I drive. They ride. Some ride back. I don't ask which before we leave.", "The horse was alive when I started this job. Neither of us has said anything about it since.", "I know every rut in that road. I named most of them after passengers." };
                    f = new[] { "You always come back. I like a fare who comes back.", "I had a family, before. The road took them, or I took the road. It's the same thing at night.", "Some nights I hear wheels behind me on the way back. I never look. You shouldn't either." };
                    break;
                case FolkId.Brann:
                    b = new[] { "Twenty years in the King's Guard. The King's dead. The guard isn't. Draw your own lesson.", "I train delvers. Most of them die anyway. Fewer of them die stupid.", "The yard is the only honest place in this castle. Wood doesn't lie about a bad stance." };
                    f = new[] { "You listen. Most recruits only hear.", "I lost a squad on the second floor, before your time. Every drill I give you is one they didn't get.", "If I ever go down there again, I'd want you at my back. That's not a compliment. That's an order." };
                    break;
                case FolkId.Ysolde:
                    b = new[] { "The stones were here first. The castle is the stones' idea of a joke.", "Runes are words the world forgot it said. I remind it.", "I don't sleep much. The stones talk. Mostly about you lot." };
                    f = new[] { "The stones like you. They've started humming when you come up the road.", "I was born under the oldest stone. My mother said it sang the night I came. It hasn't stopped.", "There is a rune under the Cathedral I've never seen, only heard. If you find it, don't read it. Bring it to me." };
                    break;
                case FolkId.Marta:
                    b = new[] { "I keep the Lantern lit and the mugs full. One of those is harder than it looks.", "Every delver who walks through that door gets one drink on the house. The first. The last one, they pay for.", "The band came for one night. That was six years ago." };
                    f = new[] { "You tip. You'd be amazed how rare that is in a place like this.", "My brother went down. He's the reason there's a lantern over the door. I light it every night.", "I've a cask in the cellar I'm saving for the day someone comes back from the bottom. Don't make me drink it alone." };
                    break;
                default:
                    return new[] { "..." };
            }
            int open = favour >= 5 ? 3 : favour >= 3 ? 2 : favour >= 1 ? 1 : 0;
            var mem = Remembered(who);
            var all = new string[b.Length + open + (mem != null ? 1 : 0)];
            int k = 0;
            if (mem != null) all[k++] = mem;
            b.CopyTo(all, k);
            for (int i = 0; i < open; i++) all[k + b.Length + i] = f[i];
            return all;
        }

        public static string Pitch(FolkId who, Contract c, bool special)
        {
            string pitch = c == Contract.Cargo ? FetchPitch(who) : HuntPitch(who);
            return special ? pitch + " " + SpecialPitch(who) : pitch;
        }

        private static string FetchPitch(FolkId who) => who switch
        {
            FolkId.Hobb => "*Hobb looks at the empty hook on the wall.* My father's hammer went down with him. It's heavy, and you'll be slow under it. Bring it home and I'll hang it where it belongs.",
            FolkId.Silas => "A colleague of mine died rich down there. His strongbox is still beside him. Carry it out and we split what's in it.",
            FolkId.Marta => "There's one cask of Deepcellar Black left, from before the flood. My brother laid it down. Bring it up, love, and it goes on my bar.",
            FolkId.Vey => "Deep silk, darling. A whole bolt of it, lying in the dark with nobody to wear it. Bring it to someone who knows what it's for.",
            FolkId.Corwin => "I dropped my coach lamp the night the road caved in. They say it's still lit. Bring it up. It'll light your way while you carry it.",
            FolkId.Aldric => "*Aldric glances at the shrine.* Saint Ossa's bones were taken below in their gilded house. The dais has been empty since. Bring the saint home.",
            FolkId.Brann => "My squad's standard is still down there, where they fell. It doesn't stay in that ground. Carry it out standing.",
            _ => "One of my circle was dragged below. I hear it at night, singing alone. Bring it back to the others.",
        };

        private static string HuntPitch(FolkId who) => who switch
        {
            FolkId.Silas => "Gilt-Tooth Morrow robbed me blind on the road, years back. Now he robs the dead. Find him, and settle my account.",
            FolkId.Hobb => "Something down there eats iron. Every blade I send down comes back chewed. They call it the Ironeater. Put it down.",
            FolkId.Aldric => "A necromancer who once wore my order's robes. The Unshriven. He raised my own parishioners. Lay him to rest.",
            FolkId.Vey => "The Moth-Mother. She wears a gown sewn from shrouds, and I cut every one of those shrouds. I want her out of it.",
            FolkId.Corwin => "The Highwayman shot my lead horse. The live one, back then. He's below with the same bow. Find him before he finds you.",
            FolkId.Brann => "Corporal Vane ran, and my squad died for it. Now he's dead and still hiding behind a shield. Go through it.",
            FolkId.Ysolde => "The Glyph-Eater tears runes from the walls and swallows them. The stones scream while it feeds. Silence it.",
            _ => "Something in a crown of barrel hoops, down where the cellars meet the crypts. The Cellar King. It took a friend of ours. Take it.",
        };

        private static string SpecialPitch(FolkId who) => who switch
        {
            FolkId.Silas => "Do this one and the miser's tooth on my shelf is yours too.",
            FolkId.Hobb => "Do this one and I'll set my best fang on your steel.",
            FolkId.Aldric => "Do this and take the chorister's bell. I've carried it long enough.",
            FolkId.Vey => "Do this and I'll give you a dancer's tether, woven for you alone.",
            FolkId.Corwin => "Do this and the ghost lantern I keep for the road is yours.",
            FolkId.Brann => "Do this and you carry my old company's horn.",
            FolkId.Ysolde => "Do this and the echo stone is yours.",
            _ => "Do this and I'll give you something from the cellar that money can't buy.",
        };

        public static string Thanks(FolkId who, Contract done) => done == Contract.Cargo ? who switch
        {
            FolkId.Hobb => "*He weighs the hammer in both hands.* That's his. That's really his. Thank you.",
            FolkId.Silas => "Old Pell's strongbox! You actually brought it. I had a speech ready for if you kept it. Thank you.",
            FolkId.Marta => "*She lays a hand on the cask.* My brother's own seal. Thank you, love. First cup is yours.",
            FolkId.Vey => "Not one tear in it. You carried it like a bride. Thank you, darling.",
            FolkId.Corwin => "Still lit. All this time, still lit. Thank you, friend.",
            FolkId.Aldric => "The saint is home. I had stopped believing I would say that. Thank you.",
            FolkId.Brann => "*Brann salutes the standard, then you.* They're home. Thank you, soldier.",
            _ => "Listen. The circle is whole, and it is singing. Thank you.",
        } : who switch
        {
            FolkId.Hobb => "The Ironeater's done? Then what I forge might come back in one piece. Thank you.",
            FolkId.Silas => "Morrow's account is closed. I've waited years to write that. Thank you.",
            FolkId.Marta => "The Cellar King's dead? Then I'll sleep tonight. Thank you, love.",
            FolkId.Vey => "The Moth-Mother is out of my gown. I feel lighter already. Thank you, darling.",
            FolkId.Corwin => "You got the Highwayman. I told the horse. He took it well. Thank you.",
            FolkId.Aldric => "The Unshriven rests, and so do those he raised. Thank you.",
            FolkId.Brann => "Vane's stopped running. That's the squad's debt paid. Thank you, soldier.",
            _ => "The screaming has stopped. I can hear the stones think. Thank you.",
        };

        public static string CraftLabel(FolkId who) => who switch
        {
            FolkId.Silas => "What's worth my coin today?",
            FolkId.Hobb => "Look over my weapon.",
            FolkId.Aldric => "Hear my confession.",
            FolkId.Vey => "How do I look?",
            FolkId.Corwin => "What's waiting down the road?",
            FolkId.Brann => "How am I shaping up?",
            FolkId.Ysolde => "Read my runes.",
            FolkId.Marta => "Heard anything at the bar?",
            _ => null,
        };

        public static string Craft(FolkId who, NetworkPlayer me)
        {
            var prog = me != null ? me.GetComponent<PlayerProgress>() : null;
            if (prog == null) return "...";
            var d = DungeonDirector.Instance;
            int next = d != null ? d.NextDepth.Value : 0;
            int k = UnityEngine.Random.Range(0, 2);
            switch (who)
            {
                case FolkId.Hobb:
                {
                    int lv = prog.WeaponLevel.Value, hones = prog.Hones.Value;
                    if (lv == 0) return "*Hobb runs a thumb down it and winces.* Never been to a forge, this. It's a tool, not a weapon. Bring me embers and I'll start it remembering what it's for.";
                    if (lv < 3) return "*He sights down the edge toward the forge light.* +" + lv + ". There's a temper in it now, but it's shallow. Another few heats and it'll stop flinching on bone.";
                    if (lv < 6) return "*Hobb taps the flat against the anvil and listens.* Hear that? That's +" + lv + ". Rings true. Still a ringing that wants more fire, mind.";
                    if (lv < 10) return "+" + lv + ". *He hands it back slowly.* That's my work now, not the dead's. Whoever drops that in a crypt owes me an apology.";
                    if (hones < 5) return "Masterwork. Nothing left to temper. I can hone it - " + hones + " of five so far. After that it's as sharp as iron gets in this world.";
                    return "*Hobb won't take it.* No. There's nothing I can do to that blade but spoil it. Go and use it.";
                }
                case FolkId.Vey:
                {
                    var np = me;
                    int dye = np.CloakDye.Value, aura = np.Aura.Value, pet = np.PetKind.Value;
                    string dyeName = dye > 0 && dye < Cosmetics.Dyes.Length ? Cosmetics.Dyes[dye].Name : null;
                    if (dye == 0 && aura == 0) return "*Vey circles you twice and sighs at the mirror.* Undyed wool. Like a monk who lost a wager. Stand in front of the glass and tell me you don't want better.";
                    string s = dyeName != null ? "The " + dyeName + " suits you. It catches the lantern light, see? There, in the mirror." : "The cloth's plain, but you wear it like you meant it.";
                    if (aura > 0) s += " And that glow - a little loud, darling, but the dead should see you coming.";
                    if (pet > 0) s += " Keep that creature off my bolts.";
                    return s;
                }
                case FolkId.Ysolde:
                {
                    int ranks = prog.RankQ.Value + prog.RankE.Value - 2;
                    if (ranks <= 0) return "*She lays her palm on your blade and the standing stones go quiet.* Nothing carved in you yet. Bring me a sigil and we will teach your hands a new word.";
                    if (ranks < 6) return "*The nearest stone flickers.* " + ranks + (ranks == 1 ? " mark" : " marks") + " on you so far. Good ones. Your hands remember them before you do.";
                    return "*The stones hum in turn.* So many marks the stones grow jealous. Few delvers carry that much of the old tongue.";
                }
                case FolkId.Brann:
                {
                    var reg = Shop.RegimenOf(prog.ClassId.Value);
                    int total = 0;
                    for (int s = 0; s < 8; s++) total += prog.DrillCount((Core.StatType)s);
                    string drill = reg == Shop.Regimen.Arcane ? "Casting Forms and Meditation" : reg == Shop.Regimen.Skirmish ? "Target Practice and Hill Sprints" : "the Sword Drill and the shield";
                    if (total == 0) return "*Brann pokes your ribs with the practice sword.* Soft. Untested. You're on the " + Shop.RegimenName(prog.ClassId.Value) + " regimen - start with " + drill + ". Dummies don't hit back. Yet.";
                    if (total < 5) return total + " drills in. You've stopped dropping your guard on the turn. Mostly. Keep at " + drill + ".";
                    if (total < 10) return "*He nods at the scarred dummy.* That's your work on it. " + total + " drills. You'd have lasted a week in my old company. That's high praise.";
                    return total + " drills. I've nothing left to shout at you about. Don't tell anyone I said that.";
                }
                case FolkId.Silas:
                {
                    var f = prog.GetComponent<Flasks>();
                    int hp = f != null ? f.Count(Flasks.Kind.Health) : 0;
                    int gold = prog.Gold.Value;
                    if (gold < 30) return "*Silas looks at your purse, then at you.* Today? Advice. It's free and worth the price. Come back heavier.";
                    if (hp <= 1) return "You've " + (hp == 0 ? "no" : "one") + " red bottle in that pouch. Below, that's a coffin with extra steps. Health draughts first. Then talk to me about luxuries.";
                    if (gold > 600) return "*His eyes light up.* " + gold + " gold and you're asking ME? The shrine's relics, then Hobb's fire, then my pendants. Spend it - the dead don't tip.";
                    return k == 0 ? "A Frost flask. Nobody buys them till they're cornered by something with too many teeth. Then they'd pay anything." : "Smelling salts from Corwin and a red draught from me. Cheapest life you'll ever buy.";
                }
                case FolkId.Corwin:
                {
                    if (d == null) return "Road's the road.";
                    int act = DungeonDirector.Act(next);
                    string place = DungeonTheme.FloorName(next);
                    string guard = DungeonDirector.OpensAct(next) ? OpenerOf(act) : BossOf(act);
                    string ev = next >= 8 ? " The horse won't look at that road. Neither will I." : "";
                    return "*Corwin squints down the dark pine road.* Next stop: " + place + ". Floor " + (next + 1) + ". I hear " + guard + " keeps the bottom of it." + ev + " I'll have the seats warm when you come up.";
                }
                case FolkId.Aldric:
                {
                    int drunk = prog.GetComponent<Player.PlayerDebuffs>() is var db && db != null ? db.Drunk : 0;
                    if (drunk >= 2) return "*He sniffs.* You smell of Marta's cellar. Confession is wasted on the merry. Come back when you can kneel without help.";
                    return k == 0 ? "*He listens, eyes closed, beside the brazier.* Is that all? Then you are absolved. The donation bowl is behind you. The light sees it too."
                                  : "*Aldric murmurs over your head.* Whatever you did below, the dead did worse first. Go in peace. Pay at the shrine.";
                }
                case FolkId.Marta:
                {
                    var o = d != null ? d.RunOmen : Omen.None;
                    if (o != Omen.None) return "*Marta leans over the bar.* Folk say there's an omen on you lot. " + DungeonDirector.OmenName(o) + ". Old Pell spilled his mead when he heard. That's a bad sign. Pell never spills.";
                    return Rumours[UnityEngine.Random.Range(0, Rumours.Length)];
                }
            }
            return "...";
        }

        private static readonly string[] Rumours =
        {
            "*Marta wipes a mug that's already clean.* A carter swore he saw the Tallyman on the road at dusk. Ledger and all. He drank three and paid for one.",
            "The band's fiddler says the fourth floor hums back when you play in it. He won't play in it again.",
            "Somebody left a cat down there, they say. Asleep in a shaft. Pet it and it'll pet you back, so to speak.",
            "Brann had a squad once. He doesn't drink here on the night they went down. Leaves a mug full on the end table.",
            "Vey's been asking every delver for deep silk. Says the dye from it makes black look grey. She'd pay well, I'd wager.",
            "Hobb's father's hammer went down with him. He'll tell you he doesn't care. He keeps the hook on the wall empty.",
            "There's a lever room on most floors, I'm told. Three levers, one breath. The ones who make it buy the next round.",
            "Corwin talks to that horse more than he talks to me. And I'm the one who feeds him.",
        };

        private static string OpenerOf(int act) => act switch { 0 => "Mother Marrow", 1 => "the Lantern Fisher", 2 => "the Twice-Crowned", 3 => "Mother Veyle", _ => "the Choirmaster" };
        private static string BossOf(int act) => act switch { 0 => "the Gravewarden", 1 => "the Tide Lich", 2 => "the Hollow King", 3 => "the Pale Cardinal", _ => "the Unsung" };

        public static string Accept(FolkId who) => who switch
        {
            FolkId.Silas => "Pleasure doing business.",
            FolkId.Hobb => "Good. Don't bend anything you can't straighten.",
            FolkId.Aldric => "Go with the light. It's already paid for.",
            FolkId.Vey => "Marvellous. Try not to bleed on anything I made.",
            FolkId.Corwin => "I'll have the seat warm.",
            FolkId.Brann => "Move out!",
            FolkId.Ysolde => "The stones will be listening.",
            FolkId.Marta => "That's a dear. First round's on me when you're back.",
            _ => "Good.",
        };
    }
}
