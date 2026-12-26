using System.Linq;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.World;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private static readonly int[] RetiredRelics = { 11, 13, 16, 17, 18, 19, 20, 21, 25, 30, 33, 34, 36, 40 };

        private static void CheckRetiredRelics(NetworkPlayer local)
        {
            const int rolls = 4000;
            var rng = new System.Random(11);
            int strays = 0;
            for (int i = 0; i < rolls; i++)
                if (!Relics.Exists((int)Relics.Random()) || !Relics.Exists((int)Relics.FromSeed(rng))) strays++;
            bool listed = RetiredRelics.Any(Relics.Exists);
            bool rewards = DungeonDirector.QuestGivers.All(who => Relics.Exists((int)DungeonDirector.SignatureRelic(who)));
            Log("removed relics never roll", strays + " of " + (rolls * 2) + " rolls were removed relics, still listed " + listed + ", every quest relic exists " + rewards, strays == 0 && !listed && rewards);

            string saved = string.Join(",", RetiredRelics) + ",4,junk,-1,200,300,4,7";
            var remembered = Legacy.ParseRelics(saved);
            bool list = remembered.SequenceEqual(new[] { Relic.PhoenixFeather, Relic.EchoStone });
            bool heirloom = RetiredRelics.All(id => Legacy.ParseHeirloom(id + 1) == null) && Legacy.ParseHeirloom(0) == null && Legacy.ParseHeirloom((int)Relic.EchoStone + 1) == Relic.EchoStone;
            var p = local.GetComponent<PlayerProgress>();
            int held = p.RelicCount, wealth = p.RelicWealth;
            bool refused = RetiredRelics.All(id => !p.ServerAddRelic((Relic)id)) && p.RelicCount == held && p.RelicWealth == wealth;
            Log("unknown saved relic ignored", "last run reads as " + string.Join(", ", remembered) + ", removed heirlooms ignored " + heirloom + ", tray refuses them " + refused, list && heirloom && refused);
        }
    }
}
