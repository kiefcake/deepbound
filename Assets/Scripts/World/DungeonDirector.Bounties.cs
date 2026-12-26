using System;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;
using Deepbound.Core;

namespace Deepbound.World
{
    // Append-only: the values between None and Cargo are kinds that no longer exist.
    public enum Contract : byte { None = 0, Cargo = 13, Mark = 15 }

    public struct QuestSlot : IEquatable<QuestSlot>, INetworkSerializeByMemcpy
    {
        public const short NoRoom = -1;

        public byte Kind, Giver, State;
        public bool Special;
        // Index into the layout's rooms, which every peer builds alike.
        public short Room;

        public Contract Contract => (Contract)Kind;
        public FolkId Who => (FolkId)Giver;
        public DungeonDirector.ContractStatus Status => (DungeonDirector.ContractStatus)State;

        public bool Equals(QuestSlot o) => Kind == o.Kind && Giver == o.Giver && State == o.State && Special == o.Special && Room == o.Room;
        public override bool Equals(object obj) => obj is QuestSlot o && Equals(o);
        public override int GetHashCode() => Kind | Giver << 8 | State << 16 | (Room + 1) << 20;
    }

    public partial class DungeonDirector
    {
        public enum ContractStatus : byte { None, Taken, Active, Fulfilled, Lapsed }

        public const int MaxQuests = 2;

        public const int SpecialFavour = 2;

        public const float FavourDiscount = 0.03f;
        public const int MaxFavourDiscount = 5;

        public NetworkList<QuestSlot> Quests = new NetworkList<QuestSlot>();

        public readonly NetworkVariable<ushort> QuestTakenMask = new NetworkVariable<ushort>();

        public readonly NetworkVariable<ushort> GiftMask = new NetworkVariable<ushort>();

        // Both hold a bit for each giver and kind (QuestBit): what is done this run, and what came home since the last camp.
        public readonly NetworkVariable<uint> QuestsDone = new NetworkVariable<uint>(), QuestThanks = new NetworkVariable<uint>();

        public readonly NetworkVariable<ulong> FavourBits = new NetworkVariable<ulong>();
        private bool favourLoaded;

        public static readonly FolkId[] QuestGivers = { FolkId.Silas, FolkId.Hobb, FolkId.Aldric, FolkId.Vey, FolkId.Corwin, FolkId.Brann, FolkId.Ysolde, FolkId.Marta };

        public static bool GivesQuests(FolkId who) => Array.IndexOf(QuestGivers, who) >= 0;

        public static uint QuestBit(FolkId who, Contract kind) => 1u << ((int)who + (kind == Contract.Mark ? 16 : 0));

        public static Relic SignatureRelic(FolkId who) => who switch
        {
            FolkId.Silas => Relic.MisersTooth,
            FolkId.Hobb => Relic.WhettedFang,
            FolkId.Aldric => Relic.ChoristersBell,
            FolkId.Vey => Relic.DancersTether,
            FolkId.Corwin => Relic.GhostLantern,
            FolkId.Brann => Relic.WarlordsHorn,
            FolkId.Ysolde => Relic.EchoStone,
            _ => Relic.HeartOfTheDeep,
        };

        public static string QuestName(QuestSlot q) => q.Contract == Contract.Mark ? MarkName(q.Who) : QuestCargo.TitleOf(q.Who);

        public static string QuestTask(QuestSlot q) => q.Contract == Contract.Mark
            ? "Kill " + MarkInSentence(q.Who) + ", a named " + MarkKind(q.Who) + "."
            : "Find " + QuestCargo.NameOf(q.Who) + " and carry it into the guardian's arena.";

        public static string QuestReward(QuestSlot q) => "gold, embers and a Sigil each" + (q.Special ? ", and " + Relics.Name(SignatureRelic(q.Who)) : "");

        private static uint Mix(uint h, uint v) { unchecked { h ^= v; h *= 16777619u; h ^= h >> 13; return h; } }

        public QuestSlot OfferOf(FolkId who)
        {
            uint h = 2166136261u;
            h = Mix(h, (uint)(long)(RunStartedAt.Value * 10.0));
            h = Mix(h, (uint)NextDepth.Value * 7919u);
            h = Mix(h, (uint)who * 104729u + 17u);
            bool fetched = (QuestsDone.Value & QuestBit(who, Contract.Cargo)) != 0, hunted = (QuestsDone.Value & QuestBit(who, Contract.Mark)) != 0;
            var kind = fetched != hunted ? (fetched ? Contract.Mark : Contract.Cargo) : (h & 1u) == 0 ? Contract.Cargo : Contract.Mark;
            bool special = Favour(who) >= SpecialFavour && (GiftMask.Value & (1 << (int)who)) == 0;
            return new QuestSlot { Kind = (byte)kind, Giver = (byte)who, State = (byte)ContractStatus.None, Special = special, Room = QuestSlot.NoRoom };
        }

        public int QuestIndexFrom(FolkId who)
        {
            for (int i = 0; i < Quests.Count; i++) if (Quests[i].Giver == (byte)who) return i;
            return -1;
        }

        public string CannotTakeQuest(FolkId who)
        {
            if (!InLobby) return "Work is handed out at camp.";
            if (!GivesQuests(who)) return "They have no work.";
            if (QuestIndexFrom(who) >= 0) return "You are already on their job.";
            if ((QuestTakenMask.Value & (1 << (int)who)) != 0) return "That was all their work this visit.";
            if (Quests.Count >= MaxQuests) return "Two quests is all the party can carry.";
            return null;
        }

        public bool ServerTakeQuest(FolkId who, string takenBy)
        {
            EnsureFavourLoaded();
            if (CannotTakeQuest(who) != null) return false;
            var q = OfferOf(who);
            q.State = (byte)ContractStatus.Taken;
            Quests.Add(q);
            QuestTakenMask.Value |= (ushort)(1 << (int)who);
            QuestTakenRpc(takenBy, (byte)who, QuestName(q));
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void QuestTakenRpc(string by, byte who, string quest)
        {
            Art.Sfx.Play2D(Art.Sound.PageTurn, 0.8f);
            UI.GameHud.Feed(by + " takes " + UI.Dialogue.NameOf((FolkId)who) + "'s quest: " + quest, new Color(0.95f, 0.8f, 0.5f));
        }

        private void BeginContract()
        {
            for (int i = 0; i < Quests.Count; i++)
            {
                var q = Quests[i];
                if (q.Status != ContractStatus.Taken) continue;
                q.State = (byte)ContractStatus.Active;
                Quests[i] = q;
            }
            SpawnQuestObjects();
        }

        private void Fulfil(Contract kind, FolkId giver)
        {
            for (int i = 0; i < Quests.Count; i++)
                if (Quests[i].Status == ContractStatus.Active && Quests[i].Contract == kind && Quests[i].Who == giver) FulfilQuest(i);
        }

        private void FulfilQuest(int i)
        {
            var q = Quests[i];
            q.State = (byte)ContractStatus.Fulfilled;
            Quests[i] = q;
            int depth = Mathf.RoundToInt(Tier(Layout != null ? Layout.Depth : 0));
            float k = q.Special ? 1.5f : 1f;
            var relic = SignatureRelic(q.Who);
            foreach (var p in PlayerLife.All)
            {
                if (p == null) continue;
                var prog = p.GetComponent<PlayerProgress>();
                prog.ServerAddGold(Difficulty.Gold(Mathf.RoundToInt((50 + 40 * depth) * k)));
                ServerDropEmbers(p.transform.position + Vector3.up * 0.5f, Mathf.RoundToInt((8 + 3 * depth) * k));
                ServerDropLoot(p.transform.position + p.transform.forward + Vector3.up * 0.5f, LootKind.Sigil, 1);
                if (q.Special) prog.ServerAddRelic(relic);
            }
            if (q.Special) GiftMask.Value |= (ushort)(1 << q.Giver);
            QuestsDone.Value |= QuestBit(q.Who, q.Contract);
            if (q.Contract == Contract.Cargo) CampKeeps.Value |= CampMemory.Remember(q.Who);
            ServerAddFavour(q.Who);
            TitleCardRpc("QUEST COMPLETE", UI.Dialogue.NameOf(q.Who) + ": " + QuestName(q) + "  -  " + QuestReward(q));
        }

        private void ClearSettledContract(bool keepRun)
        {
            EnsureFavourLoaded();
            uint thanks = 0;
            for (int i = Quests.Count - 1; i >= 0; i--)
            {
                if (Quests[i].Status == ContractStatus.Fulfilled) thanks |= QuestBit(Quests[i].Who, Quests[i].Contract);
                if (Quests[i].Status != ContractStatus.Taken) Quests.RemoveAt(i);
            }
            QuestThanks.Value = thanks;
            QuestTakenMask.Value = 0;
            if (!keepRun) { GiftMask.Value = 0; QuestsDone.Value = 0; }
        }

        public bool ServerDebugQuestFlow(out string why)
        {
            int fav0 = Favour(FolkId.Marta);
            uint done0 = QuestsDone.Value;
            Quests.Clear();
            Quests.Add(new QuestSlot { Kind = (byte)Contract.Mark, Giver = (byte)FolkId.Marta, State = (byte)ContractStatus.Active, Room = QuestSlot.NoRoom });
            Quests.Add(new QuestSlot { Kind = (byte)Contract.Mark, Giver = (byte)FolkId.Vey, State = (byte)ContractStatus.Active, Room = QuestSlot.NoRoom });
            int veyFavour = Favour(FolkId.Vey);
            Fulfil(Contract.Mark, FolkId.Marta);
            bool done = Quests[0].Status == ContractStatus.Fulfilled && Quests[1].Status == ContractStatus.Active;
            bool favoured = Favour(FolkId.Marta) == fav0 + 1;
            bool other = OfferOf(FolkId.Marta).Contract == Contract.Cargo;
            QuestSettleOnAscent();
            bool free = Quests[1].Status == ContractStatus.Lapsed && Favour(FolkId.Vey) == veyFavour && (QuestsDone.Value & QuestBit(FolkId.Vey, Contract.Mark)) == 0;
            Quests.Clear();
            QuestsDone.Value = done0;
            ServerDebugFavour(FolkId.Marta, fav0);
            why = "fulfilled " + done + ", favour +1 " + favoured + ", then offers the other kind " + other + ", unfinished costs nothing " + free;
            return done && favoured && other && free;
        }

        public void ServerDebugClearQuests() { Quests.Clear(); QuestTakenMask.Value = 0; GiftMask.Value = 0; QuestsDone.Value = 0; }

        public int Favour(FolkId who) => (int)((FavourBits.Value >> ((int)who * 4)) & 15);

        public static float FavourPriceScale(FolkId who)
        {
            var d = Instance;
            return d == null ? 1f : 1f - FavourDiscount * Mathf.Min(MaxFavourDiscount, d.Favour(who));
        }

        private static string FavourKey(FolkId who) => "db.favour." + who;

        private void EnsureFavourLoaded()
        {
            if (favourLoaded || !IsServer) return;
            favourLoaded = true;
            if (Cosmetics.TestMode) return;
            ulong bits = 0;
            foreach (var who in QuestGivers) bits |= (ulong)Mathf.Clamp(Prefs.GetInt(FavourKey(who), 0), 0, 15) << ((int)who * 4);
            FavourBits.Value = bits;
        }

        public void ServerDebugFavour(FolkId who, int level)
        {
            int shift = (int)who * 4;
            FavourBits.Value = (FavourBits.Value & ~(15UL << shift)) | ((ulong)Mathf.Clamp(level, 0, 15) << shift);
        }

        private void ServerAddFavour(FolkId who)
        {
            EnsureFavourLoaded();
            int now = Mathf.Min(15, Favour(who) + 1);
            ServerDebugFavour(who, now);
            if (!Cosmetics.TestMode) { Prefs.SetInt(FavourKey(who), now); Prefs.Save(); }
            FavourRpc((byte)who, now);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FavourRpc(byte who, int level) =>
            UI.GameHud.Feed(UI.Dialogue.NameOf((FolkId)who) + " thinks better of you (favour " + level + ")", new Color(0.95f, 0.85f, 0.55f));
    }
}
