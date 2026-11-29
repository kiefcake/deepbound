using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;
using Deepbound.UI;

namespace Deepbound.World
{
    public class BlackjackTable : Interactable
    {
        public const int MinBet = 5, Decks = 6, MaxHands = 4, Stools = 4;
        public const float BetWindow = 12f, TurnLimit = 30f, InsuranceLimit = 12f;

        public enum Phase : byte { Betting, Insurance, Playing, Done }

        private class Seat
        {
            public ulong Owner;
            public bool InRound, Ready, InsuranceAsked, Left;
            public readonly List<List<byte>> Hands = new List<List<byte>>();
            public readonly List<int> Bets = new List<int>();
            public readonly List<bool> Doubled = new List<bool>(), Surrendered = new List<bool>();
            public int Active, Insurance, Pending, LastBet = 20;
            public bool SplitAces, Finished;
            public string Result = "";

            public void ClearRound()
            {
                Hands.Clear(); Bets.Clear(); Doubled.Clear(); Surrendered.Clear();
                Active = 0; Insurance = 0; SplitAces = false; Finished = false; InRound = false; InsuranceAsked = false; Result = "";
            }
        }

        private readonly Seat[] stools = { new Seat(), new Seat(), new Seat(), new Seat() };
        private readonly List<byte> house = new List<byte>();
        private readonly List<byte> shoe = new List<byte>();
        private Phase phase = Phase.Betting;
        private int turn = -1;
        private float turnStarted, insuranceStarted, betWindowEnds = -1f;

        private static float localOpenedAt;
        public static bool LocalOpen { get; private set; }
        private static BlackjackTable localTable;

        private Phase seenRound;
        private int seenTurn = -1;
        private readonly ulong[] seenOwners = new ulong[Stools];
        private readonly byte[] seenFlags = new byte[Stools];
        private readonly int[] seenPending = new int[Stools];
        private readonly int[] seenActive = new int[Stools];
        private readonly byte[][][] seenStoolHands = new byte[Stools][][];
        private readonly int[][] seenStoolBets = new int[Stools][];
        private readonly byte[][] seenStoolHandFlags = new byte[Stools][];
        private readonly string[] seenResults = new string[Stools];
        private byte[] seenHouse = new byte[0];
        private bool seenHoleHidden;
        private float seenCountdown;
        private int betChoice = 20;
        private bool openRequested;
        private BlackjackView view;
        private float resultShownAt = -10f;
        private string lastResult = "";

        public const byte FlagReady = 1, FlagInRound = 2, FlagInsuranceAsked = 4, FlagFinished = 8;

        public int MyStool { get; private set; } = -1;
        public Phase SeenRound => seenRound;
        public int SeenTurn => seenTurn;
        public byte[] SeenHouse => seenHouse;
        public bool SeenHoleHidden => seenHoleHidden;
        public int BetChoice => betChoice;
        public ulong OwnerAt(int stool) => seenOwners[stool];
        public byte[][] HandsAt(int stool) => seenStoolHands[stool] ?? new byte[0][];
        public int[] BetsAt(int stool) => seenStoolBets[stool] ?? new int[0];
        public int PendingAt(int stool) => seenPending[stool];
        public bool InRoundAt(int stool) => (seenFlags[stool] & FlagInRound) != 0;

        private bool MineInRound => MyStool >= 0 && InRoundAt(MyStool);

        public Phase SeenPhase => MyStool < 0 ? Phase.Betting
            : seenRound == Phase.Done ? (MineInRound ? Phase.Done : Phase.Betting)
            : seenRound == Phase.Betting || !MineInRound ? Phase.Betting
            : seenRound == Phase.Insurance ? ((seenFlags[MyStool] & FlagInsuranceAsked) != 0 ? Phase.Playing : Phase.Insurance)
            : Phase.Playing;

        public byte[][] SeenHands => MyStool >= 0 ? HandsAt(MyStool) : new byte[0][];
        public int[] SeenBets => MyStool >= 0 ? BetsAt(MyStool) : new int[0];
        private int SeenActive => MyStool >= 0 ? seenActive[MyStool] : 0;
        private bool MyTurn => seenRound == Phase.Playing && seenTurn >= 0 && seenTurn == MyStool;

        public override float Range => 3.4f;

        public override string Prompt(PlayerProgress who)
        {
            if (who.IsOwner && LocalOpen && localTable == this) return null;
            return who.Gold.Value < MinBet ? "Deadman's Hand: you need " + MinBet + " gold" : "Sit at Deadman's Hand (blackjack, up to " + Stools + " players at one deal)";
        }

        public static int Rank(byte card) => card % 13 + 1;
        public static int Suit(byte card) => card / 13;
        private static int Value(byte card) { int r = Rank(card); return r >= 10 ? 10 : r; }

        public static int Total(IList<byte> cards, out bool soft)
        {
            int total = 0, aces = 0;
            foreach (var c in cards) { int v = Value(c); if (v == 1) { aces++; v = 11; } total += v; }
            while (total > 21 && aces > 0) { total -= 10; aces--; }
            soft = aces > 0;
            return total;
        }
        public static int Total(IList<byte> cards) => Total(cards, out _);
        private static bool Natural(IList<byte> cards) => cards.Count == 2 && Total(cards) == 21;
        public static bool CanDouble(int cards, bool splitAces) => cards == 2 && !splitAces;
        public static bool CanSplit(IList<byte> hand, int hands) => hand.Count == 2 && Rank(hand[0]) == Rank(hand[1]) && hands < MaxHands;
        public static bool CanSurrender(int cards, int hands) => cards == 2 && hands == 1;

        private byte Draw()
        {
            if (shoe.Count < Decks * 52 / 4) Shuffle();
            var c = shoe[shoe.Count - 1];
            shoe.RemoveAt(shoe.Count - 1);
            return c;
        }

        private void Shuffle(bool announce = true)
        {
            shoe.Clear();
            for (int d = 0; d < Decks; d++) for (int c = 0; c < 52; c++) shoe.Add((byte)c);
            for (int i = shoe.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (shoe[i], shoe[j]) = (shoe[j], shoe[i]); }
            if (announce && IsServer) ShuffleFxRpc();
        }

        private int StoolOf(ulong owner)
        {
            for (int i = 0; i < Stools; i++) if (stools[i].Owner == owner && !stools[i].Left) return i;
            return -1;
        }

        private int ServerSeat(PlayerProgress who)
        {
            int at = StoolOf(who.NetworkObjectId);
            if (at >= 0) return at;
            var local = transform.InverseTransformPoint(who.transform.position);
            float best = float.MaxValue;
            for (int i = 0; i < Stools; i++)
            {
                if (stools[i].Owner != 0) continue;
                float d = Vector3.Distance(local, BlackjackView.StoolDir(i) * BlackjackView.StoolRadius);
                if (d < best) { best = d; at = i; }
            }
            if (at < 0) return -1;
            stools[at].ClearRound();
            stools[at].Owner = who.NetworkObjectId;
            stools[at].Left = false;
            stools[at].Ready = false;
            stools[at].Pending = 0;
            OpenRpc(RpcTarget.Single(who.OwnerClientId, RpcTargetUse.Temp));
            return at;
        }

        protected override void ServerUse(PlayerProgress who)
        {
            if (StoolOf(who.NetworkObjectId) >= 0) OpenRpc(RpcTarget.Single(who.OwnerClientId, RpcTargetUse.Temp));
            else if (ServerSeat(who) < 0) { FullRpc(RpcTarget.Single(who.OwnerClientId, RpcTargetUse.Temp)); return; }
            Broadcast();
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void FullRpc(RpcParams p = default) => UI.GameHud.Feed("Every stool at Deadman's Hand is taken.", new Color(0.9f, 0.7f, 0.5f));

        private bool TryGet(NetworkObjectReference player, out PlayerProgress who, out Seat seat, out int stool)
        {
            seat = null; who = null; stool = -1;
            if (!player.TryGet(out var obj) || !obj.TryGetComponent(out who)) return false;
            if (Vector3.Distance(obj.transform.position, transform.position) > Range + 2.5f) return false;
            stool = ServerSeat(who);
            if (stool < 0) return false;
            seat = stools[stool];
            return true;
        }

        [Rpc(SendTo.Server)]
        public void DealRpc(NetworkObjectReference player, int bet)
        {
            if (!TryGet(player, out var who, out var seat, out _)) return;
            if (phase != Phase.Betting && phase != Phase.Done) return;
            if (seat.Ready) return;
            if (who.Grudge(FolkId.Bones) >= 3) { RefusedRpc(who.name); return; }
            bet = Mathf.Max(bet, MinBet);
            if (who.Gold.Value < bet) return;
            if (phase == Phase.Done) ServerResetRound();
            who.ServerAddGold(-bet);
            seat.Pending = bet;
            seat.LastBet = bet;
            seat.Ready = true;
            if (betWindowEnds < 0f) betWindowEnds = Time.time + BetWindow;
            if (AllSeatedReady()) ServerStartRound(null, null);
            else Broadcast();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RefusedRpc(string who) => UI.CampChatter.Say(FolkId.Bones, "*The dealer slides " + who + "'s chips back across the felt. Not tonight.*", 5f);

        public int ServerStake(PlayerProgress who)
        {
            int i = StoolOf(who.NetworkObjectId);
            return i >= 0 ? stools[i].LastBet : 0;
        }

        public Phase ServerPhase(PlayerProgress who)
        {
            int i = StoolOf(who.NetworkObjectId);
            if (i < 0 || !stools[i].InRound) return phase == Phase.Done ? Phase.Done : Phase.Betting;
            return phase;
        }

        public int ServerHandCount(PlayerProgress who)
        {
            int i = StoolOf(who.NetworkObjectId);
            return i >= 0 ? stools[i].Hands.Count : 0;
        }

        public void ServerDebugDeal(PlayerProgress who, int bet, byte[] cards)
        {
            int i = ServerSeat(who);
            if (i < 0) return;
            ServerResetRound();
            who.ServerAddGold(-bet);
            stools[i].Pending = bet;
            stools[i].LastBet = bet;
            stools[i].Ready = true;
            ServerStartRound(stools[i], cards);
        }

        private bool AllSeatedReady()
        {
            bool any = false;
            foreach (var s in stools)
            {
                if (s.Owner == 0 || s.Left) continue;
                if (!s.Ready) return false;
                any = true;
            }
            return any;
        }

        private void ServerResetRound()
        {
            house.Clear();
            turn = -1;
            phase = Phase.Betting;
            foreach (var s in stools)
            {
                s.ClearRound();
                if (s.Left) { s.Owner = 0; s.Left = false; s.Ready = false; s.Pending = 0; }
            }
        }

        private void ServerStartRound(Seat only, byte[] forced)
        {
            betWindowEnds = -1f;
            house.Clear();
            int next = 0;
            byte Next() => forced != null && next < forced.Length ? forced[next++] : Draw();
            var players = new List<Seat>();
            foreach (var s in stools)
            {
                s.ClearRound();
                if (s.Owner == 0 || !s.Ready || s.Pending <= 0 || (only != null && s != only)) continue;
                s.InRound = true;
                s.Hands.Add(new List<byte>());
                s.Bets.Add(s.Pending);
                s.Doubled.Add(false);
                s.Surrendered.Add(false);
                s.Pending = 0;
                s.Ready = false;
                players.Add(s);
            }
            if (players.Count == 0) { phase = Phase.Betting; Broadcast(); return; }
            if (forced != null && players.Count == 1)
            {
                players[0].Hands[0].Add(Next()); players[0].Hands[0].Add(Next());
                house.Add(Next()); house.Add(Next());
            }
            else
            {
                foreach (var s in players) s.Hands[0].Add(Draw());
                house.Add(Draw());
                foreach (var s in players) s.Hands[0].Add(Draw());
                house.Add(Draw());
            }
            DealFxRpc();
            if (Rank(house[0]) == 1)
            {
                phase = Phase.Insurance;
                insuranceStarted = Time.time;
                Broadcast();
                return;
            }
            AfterPeek();
        }

        [Rpc(SendTo.Server)]
        public void InsuranceRpc(NetworkObjectReference player, bool take)
        {
            if (!TryGet(player, out var who, out var seat, out _) || phase != Phase.Insurance || !seat.InRound || seat.InsuranceAsked) return;
            seat.InsuranceAsked = true;
            if (take)
            {
                int cost = seat.Bets[0] / 2;
                if (who.Gold.Value >= cost) { who.ServerAddGold(-cost); seat.Insurance = cost; }
            }
            if (EveryoneAnsweredInsurance()) AfterPeek();
            else Broadcast();
        }

        private bool EveryoneAnsweredInsurance()
        {
            foreach (var s in stools) if (s.InRound && !s.Left && !s.InsuranceAsked) return false;
            return true;
        }

        private void AfterPeek()
        {
            bool dealerNatural = Natural(house);
            bool peeks = Rank(house[0]) == 1 || Value(house[0]) == 10;
            if (peeks && dealerNatural) { SettleAll(); return; }
            foreach (var s in stools)
            {
                if (!s.InRound) continue;
                if (s.Insurance > 0) s.Result = "No dealer blackjack: insurance lost. ";
                if (Natural(s.Hands[0]) || s.Left) s.Finished = true;
            }
            phase = Phase.Playing;
            turn = -1;
            AdvanceTurn();
        }

        private void AdvanceTurn()
        {
            for (int i = turn + 1; i < Stools; i++)
            {
                var s = stools[i];
                if (!s.InRound || s.Finished) continue;
                if (s.Active < s.Hands.Count && Total(s.Hands[s.Active]) >= 21) { NextHand(i); return; }
                turn = i;
                turnStarted = Time.time;
                Broadcast();
                return;
            }
            SettleAll();
        }

        private bool OnTurn(NetworkObjectReference player, out PlayerProgress who, out Seat seat, out int stool)
        {
            if (!TryGet(player, out who, out seat, out stool)) return false;
            return phase == Phase.Playing && stool == turn && seat.InRound && !seat.Finished;
        }

        [Rpc(SendTo.Server)]
        public void HitRpc(NetworkObjectReference player)
        {
            if (!OnTurn(player, out _, out var seat, out int stool)) return;
            var hand = seat.Hands[seat.Active];
            hand.Add(Draw());
            DealFxRpc();
            if (Total(hand) >= 21) NextHand(stool);
            else { turnStarted = Time.time; Broadcast(); }
        }

        [Rpc(SendTo.Server)]
        public void StandRpc(NetworkObjectReference player)
        {
            if (!TryGet(player, out _, out var seat, out int stool)) return;
            if (phase == Phase.Insurance && seat.InRound && !seat.InsuranceAsked)
            {
                seat.InsuranceAsked = true;
                if (EveryoneAnsweredInsurance()) AfterPeek(); else Broadcast();
                return;
            }
            if (phase != Phase.Playing || stool != turn) return;
            NextHand(stool);
        }

        [Rpc(SendTo.Server)]
        public void DoubleRpc(NetworkObjectReference player)
        {
            if (!OnTurn(player, out var who, out var seat, out int stool)) return;
            var hand = seat.Hands[seat.Active];
            int bet = seat.Bets[seat.Active];
            if (!CanDouble(hand.Count, seat.SplitAces) || who.Gold.Value < bet) return;
            who.ServerAddGold(-bet);
            seat.Bets[seat.Active] = bet * 2;
            seat.Doubled[seat.Active] = true;
            hand.Add(Draw());
            DealFxRpc();
            NextHand(stool);
        }

        [Rpc(SendTo.Server)]
        public void SplitRpc(NetworkObjectReference player)
        {
            if (!OnTurn(player, out var who, out var seat, out int stool)) return;
            var hand = seat.Hands[seat.Active];
            int bet = seat.Bets[seat.Active];
            if (!CanSplit(hand, seat.Hands.Count) || seat.SplitAces || who.Gold.Value < bet) return;
            who.ServerAddGold(-bet);
            var second = new List<byte> { hand[1] };
            hand.RemoveAt(1);
            seat.Hands.Insert(seat.Active + 1, second);
            seat.Bets.Insert(seat.Active + 1, bet);
            seat.Doubled.Insert(seat.Active + 1, false);
            seat.Surrendered.Insert(seat.Active + 1, false);
            hand.Add(Draw());
            second.Add(Draw());
            DealFxRpc();
            if (Rank(hand[0]) == 1)
            {
                seat.SplitAces = true;
                seat.Finished = true;
                AdvanceTurn();
                return;
            }
            if (Total(hand) >= 21) NextHand(stool);
            else { turnStarted = Time.time; Broadcast(); }
        }

        [Rpc(SendTo.Server)]
        public void SurrenderRpc(NetworkObjectReference player)
        {
            if (!OnTurn(player, out _, out var seat, out _)) return;
            if (!CanSurrender(seat.Hands[0].Count, seat.Hands.Count)) return;
            seat.Surrendered[0] = true;
            seat.Finished = true;
            AdvanceTurn();
        }

        [Rpc(SendTo.Server)]
        public void LeaveRpc(NetworkObjectReference player)
        {
            if (!player.TryGet(out var obj) || !obj.TryGetComponent<PlayerProgress>(out var who)) return;
            ServerRelease(StoolOf(who.NetworkObjectId), who);
        }

        private void ServerRelease(int stool, PlayerProgress who)
        {
            if (stool < 0) return;
            var s = stools[stool];
            if (s.Pending > 0 && who != null) who.ServerAddGold(s.Pending);
            s.Pending = 0;
            s.Ready = false;
            if (!s.InRound || phase == Phase.Done || phase == Phase.Betting)
            {
                s.ClearRound();
                s.Owner = 0;
                s.Left = false;
            }
            else
            {
                s.Left = true;
                s.InsuranceAsked = true;
                if (phase == Phase.Insurance && EveryoneAnsweredInsurance()) { AfterPeek(); return; }
                if (phase == Phase.Playing && stool == turn) { s.Finished = true; AdvanceTurn(); return; }
                s.Finished = true;
            }
            if (phase == Phase.Betting && AllSeatedReady()) ServerStartRound(null, null);
            else Broadcast();
        }

        private void NextHand(int stool)
        {
            var seat = stools[stool];
            seat.Active++;
            if (seat.Active < seat.Hands.Count)
            {
                if (Total(seat.Hands[seat.Active]) >= 21) { NextHand(stool); return; }
                turnStarted = Time.time;
                Broadcast();
                return;
            }
            seat.Active = seat.Hands.Count - 1;
            seat.Finished = true;
            AdvanceTurn();
        }

        private void SettleAll()
        {
            bool dealerNatural = Natural(house);
            bool anyLive = false;
            foreach (var s in stools)
            {
                if (!s.InRound) continue;
                bool split = s.Hands.Count > 1;
                for (int i = 0; i < s.Hands.Count; i++)
                    if (!s.Surrendered[i] && Total(s.Hands[i]) <= 21 && !(Natural(s.Hands[i]) && !split)) anyLive = true;
            }
            if (anyLive && !dealerNatural)
                while (Total(house) < 17) house.Add(Draw());
            int houseTotal = Total(house);

            foreach (var s in stools)
            {
                if (!s.InRound) continue;
                bool split = s.Hands.Count > 1;
                int paid = 0, staked = s.Insurance;
                var lines = new System.Text.StringBuilder(s.Result);
                if (s.Insurance > 0 && dealerNatural) { paid += s.Insurance * 3; lines.Append("Insurance pays " + s.Insurance * 2 + ". "); }
                for (int i = 0; i < s.Hands.Count; i++)
                {
                    var hand = s.Hands[i];
                    int bet = s.Bets[i], mine = Total(hand);
                    staked += bet;
                    string label = split ? "Hand " + (i + 1) + ": " : "";
                    bool natural = Natural(hand) && !split;
                    if (s.Surrendered[i]) { paid += bet / 2; lines.Append(label + "surrendered, " + bet / 2 + " back. "); }
                    else if (mine > 21) lines.Append(label + "bust. ");
                    else if (natural && !dealerNatural) { paid += bet + bet * 3 / 2; lines.Append(label + "BLACKJACK! "); }
                    else if (dealerNatural && !natural) lines.Append(label + "dealer blackjack. ");
                    else if (natural && dealerNatural) { paid += bet; lines.Append(label + "push. "); }
                    else if (houseTotal > 21 || mine > houseTotal) { paid += bet * 2; lines.Append(label + "win. "); }
                    else if (mine == houseTotal) { paid += bet; lines.Append(label + "push. "); }
                    else lines.Append(label + "lose. ");
                }
                int net = paid - staked;
                lines.Append(net > 0 ? "  +" + net + " gold" : net < 0 ? "  " + net + " gold" : "  even");
                s.Result = lines.ToString();
                s.Finished = true;
                if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(s.Owner, out var o) && o != null && o.TryGetComponent<PlayerProgress>(out var who))
                {
                    who.ServerAddGold(paid);
                    if (net != 0) ResultFxRpc(who.name, net);
                }
            }
            phase = Phase.Done;
            turn = -1;
            Broadcast();
        }

        private void Broadcast()
        {
            var owners = new ulong[Stools];
            var flags = new byte[Stools];
            var pending = new int[Stools];
            var active = new byte[Stools];
            var handCounts = new byte[Stools];
            var lengths = new List<byte>();
            var cards = new List<byte>();
            var handFlags = new List<byte>();
            var bets = new List<int>();
            var results = new System.Text.StringBuilder();
            for (int k = 0; k < Stools; k++)
            {
                var s = stools[k];
                owners[k] = s.Left ? 0 : s.Owner;
                flags[k] = (byte)((s.Ready ? FlagReady : 0) | (s.InRound ? FlagInRound : 0) | (s.InsuranceAsked ? FlagInsuranceAsked : 0) | (s.Finished ? FlagFinished : 0));
                pending[k] = s.Pending;
                active[k] = (byte)Mathf.Clamp(s.Active, 0, 255);
                handCounts[k] = (byte)s.Hands.Count;
                for (int i = 0; i < s.Hands.Count; i++)
                {
                    lengths.Add((byte)s.Hands[i].Count);
                    cards.AddRange(s.Hands[i]);
                    handFlags.Add((byte)((s.Doubled[i] ? 1 : 0) | (s.Surrendered[i] ? 2 : 0)));
                    bets.Add(s.Bets[i]);
                }
                if (k > 0) results.Append('\n');
                results.Append(s.Result.Replace('\n', ' '));
            }
            bool holeHidden = phase == Phase.Insurance || phase == Phase.Playing;
            float countdown = betWindowEnds > 0f && phase != Phase.Playing && phase != Phase.Insurance ? Mathf.Max(0f, betWindowEnds - Time.time) : 0f;
            StateRpc((byte)phase, (sbyte)turn, house.ToArray(), holeHidden, countdown, owners, flags, pending, active, handCounts, lengths.ToArray(), cards.ToArray(), handFlags.ToArray(), bets.ToArray(), results.ToString());
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void StateRpc(byte round, sbyte turnAt, byte[] houseCards, bool holeHidden, float countdown, ulong[] owners, byte[] flags, int[] pending, byte[] active,
            byte[] handCounts, byte[] lengths, byte[] cards, byte[] handFlags, int[] bets, string results)
        {
            seenRound = (Phase)round;
            seenTurn = turnAt;
            seenHouse = houseCards;
            seenHoleHidden = holeHidden;
            seenCountdown = countdown > 0f ? Time.time + countdown : 0f;
            var lines = results.Split('\n');
            int h = 0, c = 0;
            for (int k = 0; k < Stools; k++)
            {
                seenOwners[k] = owners[k];
                seenFlags[k] = flags[k];
                seenPending[k] = pending[k];
                seenActive[k] = active[k];
                seenResults[k] = k < lines.Length ? lines[k] : "";
                int n = handCounts[k];
                seenStoolHands[k] = new byte[n][];
                seenStoolBets[k] = new int[n];
                seenStoolHandFlags[k] = new byte[n];
                for (int i = 0; i < n; i++, h++)
                {
                    seenStoolHands[k][i] = new byte[lengths[h]];
                    System.Array.Copy(cards, c, seenStoolHands[k][i], 0, lengths[h]);
                    c += lengths[h];
                    seenStoolBets[k][i] = bets[h];
                    seenStoolHandFlags[k][i] = handFlags[h];
                }
            }
            var local = NetworkPlayer.Local;
            MyStool = -1;
            if (local != null)
                for (int k = 0; k < Stools; k++) if (seenOwners[k] == local.NetworkObjectId) MyStool = k;
            if (MyStool < 0)
            {
                if (LocalOpen && localTable == this) CloseLocal();
                return;
            }
            string mine = seenResults[MyStool];
            if (seenRound == Phase.Done && !string.IsNullOrEmpty(mine) && mine != lastResult) resultShownAt = Time.time;
            lastResult = mine;
            if (!LocalOpen || localTable != this)
            {
                if (!openRequested) return;
                openRequested = false;
                localOpenedAt = Time.time;
                LocalOpen = true;
                localTable = this;
                if (view != null) view.SitLocal(MyStool);
            }
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void OpenRpc(RpcParams p = default) => openRequested = true;

        [Rpc(SendTo.ClientsAndHost)]
        private void DealFxRpc()
        {
            Sfx.Play(Sound.Card, transform.position + Vector3.up, 0.8f, Random.Range(0.9f, 1.2f));
            if (dealerRig != null) dealerRig.PlayEmote(Emote.Point, 0.5f);
        }

        private HumanoidRig dealerRig;

        [Rpc(SendTo.ClientsAndHost)]
        private void ShuffleFxRpc()
        {
            Sfx.Play(Sound.Chips, transform.position + Vector3.up, 0.8f);
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 1.6f, "THE DEALER SHUFFLES", new Color(0.85f, 0.8f, 0.7f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ResultFxRpc(string who, int net)
        {
            var color = net > 0 ? new Color(1f, 0.85f, 0.35f) : new Color(1f, 0.6f, 0.5f);
            UI.GameHud.Feed(who + " at Deadman's Hand: " + (net > 0 ? "+" : "") + net + " gold", color);
            UI.CampChatter.CardsSettled(who, net);
            if (net > 0) Sfx.Play(Sound.Coins, transform.position + Vector3.up, 1f);
        }

        private void Update()
        {
            if (IsServer) ServerTick();
            LocalTick();
        }

        private void ServerTick()
        {
            for (int k = 0; k < Stools; k++)
            {
                var s = stools[k];
                if (s.Owner == 0 || s.Left) continue;
                bool gone = !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(s.Owner, out var o) || o == null || Vector3.Distance(o.transform.position, transform.position) > 6f;
                if (gone) { ServerRelease(k, o != null ? o.GetComponent<PlayerProgress>() : null); return; }
            }
            if (phase == Phase.Insurance && Time.time - insuranceStarted > InsuranceLimit)
            {
                foreach (var s in stools) if (s.InRound) s.InsuranceAsked = true;
                AfterPeek();
                return;
            }
            if (phase == Phase.Playing && turn >= 0 && Time.time - turnStarted > TurnLimit) { NextHand(turn); return; }
            if ((phase == Phase.Betting || phase == Phase.Done) && betWindowEnds > 0f && Time.time >= betWindowEnds)
            {
                if (phase == Phase.Done) ServerResetRound();
                ServerStartRound(null, null);
            }
        }

        private void CloseLocal()
        {
            LocalOpen = false;
            if (view != null) view.StandLocal();
        }

        private void LocalTick()
        {
            if (localTable != this || !LocalOpen) return;
            var local = NetworkPlayer.Local;
            if (local == null || Vector3.Distance(local.transform.position, transform.position) > 5f || local.GetComponent<PlayerLife>().Downed.Value) { Leave(); return; }
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || UI.PauseMenu.Open) return;
            if (kb.escapeKey.wasPressedThisFrame || (UI.Binds.Down(UI.Bind.Use) && Time.time - localOpenedAt > 0.4f)) { Leave(); return; }

            var prog = local.GetComponent<PlayerProgress>();
            var no = local.NetworkObject;
            bool shift = kb.shiftKey.isPressed;
            switch (SeenPhase)
            {
                case Phase.Betting:
                case Phase.Done:
                    if (MyStool >= 0 && (seenFlags[MyStool] & FlagReady) != 0) break;
                    int step = shift ? 25 : 5;
                    float wheel = UnityEngine.InputSystem.Mouse.current != null ? UnityEngine.InputSystem.Mouse.current.scroll.ReadValue().y : 0f;
                    if (kb.rightArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || wheel > 0.1f) betChoice += step;
                    if (kb.leftArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || wheel < -0.1f) betChoice -= step;
                    betChoice = Mathf.Clamp(betChoice, MinBet, Mathf.Max(MinBet, prog.Gold.Value));
                    if ((kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) && prog.Gold.Value >= betChoice) DealRpc(no, betChoice);
                    break;
                case Phase.Insurance:
                    if (kb.yKey.wasPressedThisFrame) InsuranceRpc(no, true);
                    if (kb.nKey.wasPressedThisFrame) InsuranceRpc(no, false);
                    break;
                case Phase.Playing:
                    if (!MyTurn) break;
                    var hand = SeenActive < SeenHands.Length ? SeenHands[SeenActive] : new byte[0];
                    int bet = SeenActive < SeenBets.Length ? SeenBets[SeenActive] : 0;
                    if (kb.spaceKey.wasPressedThisFrame) HitRpc(no);
                    else if (kb.sKey.wasPressedThisFrame) StandRpc(no);
                    else if (kb.dKey.wasPressedThisFrame && CanDouble(hand.Length, false) && prog.Gold.Value >= bet) DoubleRpc(no);
                    else if (kb.pKey.wasPressedThisFrame && CanSplit(hand, SeenHands.Length) && prog.Gold.Value >= bet) SplitRpc(no);
                    else if (kb.rKey.wasPressedThisFrame && CanSurrender(hand.Length, SeenHands.Length)) SurrenderRpc(no);
                    break;
            }
        }

        public void Leave(bool moved = false)
        {
            var local = NetworkPlayer.Local;
            if (local != null && LocalOpen) LeaveRpc(local.NetworkObject);
            LocalOpen = false;
            if (view != null) view.StandLocal(moved);
        }

        private string NameAt(int stool)
        {
            ulong id = seenOwners[stool];
            if (id == 0 || NetworkManager == null || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var o) || o == null) return "";
            var local = NetworkPlayer.Local;
            return local != null && id == local.NetworkObjectId ? "You" : o.name.Replace("(Clone)", "").Trim();
        }

        private void OnGUI()
        {
            UiTimer.Begin();
            OnGUIBody();
            UiTimer.Mark("Blackjack");
        }

        private static GUIStyle pill, big, keyCap, label;

        private void OnGUIBody()
        {
            useGUILayout = false;
            if (localTable != this || !LocalOpen) return;
            UiSkin.Apply();
            GUI.depth = -15;
            var local = NetworkPlayer.Local;
            var cam = ViewCamera.Current;
            if (local == null || cam == null) return;
            var prog = local.GetComponent<PlayerProgress>();
            float w = UiScale.W, h = UiScale.H;
            pill ??= new GUIStyle(UiSkin.Body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 16, wordWrap = false };
            big ??= new GUIStyle(UiSkin.Title) { alignment = TextAnchor.MiddleCenter, fontSize = 40 };
            keyCap ??= new GUIStyle(UiSkin.Body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 13, wordWrap = false, normal = { textColor = new Color(0.1f, 0.08f, 0.06f) } };
            label ??= new GUIStyle(UiSkin.Body) { alignment = TextAnchor.MiddleLeft, fontSize = 17, wordWrap = false };

            UiSkin.Rect(new Rect(0, 0, w, 64), new Color(0f, 0f, 0f, 0.45f));
            GUI.Label(new Rect(24, 8, 400, 28), "DEADMAN'S HAND", UiSkin.Derive(UiSkin.Heading, UiSkin.Heading.normal.textColor, fontSize: 22));
            GUI.Label(new Rect(24, 36, w * 0.6f, 20), "One deal for the whole table  ·  Blackjack pays 3 to 2  ·  Dealer stands on all 17s  ·  Insurance pays 2 to 1  ·  Minimum bet " + MinBet,
                UiSkin.Derive(UiSkin.Small, new Color(0.85f, 0.8f, 0.6f), wrap: false));
            GUI.Label(new Rect(w - 324, 10, 300, 28), prog.Gold.Value + " gold", UiSkin.Derive(UiSkin.Heading, UiSkin.Gold, fontSize: 22, align: TextAnchor.MiddleRight));

            if (view != null)
            {
                if (seenHouse.Length > 0)
                {
                    int shown = Total(seenHoleHidden ? new[] { seenHouse[0] } : seenHouse, out bool hsoft);
                    Pill(cam, view.HouseLabelPoint, "DEALER  " + (seenHoleHidden ? shown + " + ?" : TotalText(seenHouse, shown, hsoft)), new Color(0.85f, 0.82f, 0.75f));
                }
                for (int k = 0; k < Stools; k++)
                {
                    if (seenOwners[k] == 0) continue;
                    string who = NameAt(k);
                    var hands = HandsAt(k);
                    if (hands.Length == 0)
                    {
                        string state = (seenFlags[k] & FlagReady) != 0 ? "bet " + seenPending[k] : "choosing a bet";
                        Pill(cam, view.HandLabelPoint(k, 0, 1), who + ": " + state, new Color(0.8f, 0.78f, 0.72f));
                        continue;
                    }
                    var hf = seenStoolHandFlags[k] ?? new byte[0];
                    for (int i = 0; i < hands.Length; i++)
                    {
                        int t = Total(hands[i], out bool soft);
                        bool active = seenRound == Phase.Playing && seenTurn == k && i == seenActive[k];
                        string tag = (i == 0 ? who + "  " : "") + TotalText(hands[i], t, soft) + (i < hf.Length && (hf[i] & 1) != 0 ? "  x2" : "") + (i < hf.Length && (hf[i] & 2) != 0 ? "  SURRENDERED" : "");
                        Pill(cam, view.HandLabelPoint(k, i, hands.Length), tag, active ? UiSkin.Gold : k == MyStool ? new Color(0.95f, 0.93f, 0.88f) : new Color(0.75f, 0.73f, 0.68f), active);
                    }
                }
            }

            string myResult = MyStool >= 0 ? seenResults[MyStool] : "";
            if (seenRound == Phase.Done && MineInRound && Time.time - resultShownAt < 4f && !string.IsNullOrEmpty(myResult))
            {
                float a = Mathf.Clamp01((4f - (Time.time - resultShownAt)) / 0.6f);
                bool won = myResult.Contains("+"), lost = myResult.Contains("-");
                var col = won ? new Color(1f, 0.85f, 0.35f, a) : lost ? new Color(0.95f, 0.45f, 0.4f, a) : new Color(0.9f, 0.9f, 0.85f, a);
                UiSkin.Rect(new Rect(0, h * 0.2f, w, 70), new Color(0f, 0f, 0f, 0.5f * a));
                GUI.Label(new Rect(0, h * 0.2f, w, 70), UiSkin.Fit(myResult.ToUpperInvariant(), big, w - 80), UiSkin.Derive(big, col));
            }

            float by = h - 88;
            UiSkin.Rect(new Rect(0, by - 12, w, 100), new Color(0f, 0f, 0f, 0.55f));
            var no = local.NetworkObject;
            float x = 40f;
            bool ready = MyStool >= 0 && (seenFlags[MyStool] & FlagReady) != 0;
            float countdown = seenCountdown > 0f ? Mathf.Max(0f, seenCountdown - Time.time) : 0f;
            switch (SeenPhase)
            {
                case Phase.Betting:
                case Phase.Done:
                {
                    if (seenRound == Phase.Playing || seenRound == Phase.Insurance)
                    {
                        GUI.Label(new Rect(x, by, w - 360, 40), "A hand is being played. You join the next deal.", label);
                        break;
                    }
                    if (ready)
                    {
                        GUI.Label(new Rect(x, by, w - 360, 40), "Bet " + seenPending[MyStool] + " placed. Waiting for the table" + (countdown > 0f ? ": the dealer deals in " + Mathf.CeilToInt(countdown) + " s" : "") + ".", label);
                        break;
                    }
                    int max = prog.Gold.Value;
                    betChoice = Mathf.Clamp(betChoice, MinBet, Mathf.Max(MinBet, max));
                    GUI.Label(new Rect(x, by, 90, 40), "BET", UiSkin.Derive(label, UiSkin.Gold, fontStyle: FontStyle.Bold));
                    x += 56;
                    if (Act(ref x, by, "<", "", betChoice - 5 >= MinBet)) betChoice -= 5;
                    GUI.Label(new Rect(x, by, 90, 40), betChoice.ToString(), UiSkin.Derive(big, big.normal.textColor, fontSize: 28));
                    x += 96;
                    if (Act(ref x, by, ">", "", betChoice + 5 <= max)) betChoice += 5;
                    if (Act(ref x, by, "MAX", "", max >= MinBet)) betChoice = Mathf.Max(MinBet, max);
                    x += 30;
                    bool can = prog.Gold.Value >= betChoice && betChoice >= MinBet;
                    if (Act(ref x, by, "SPACE", can ? "PLACE BET" : "NOT ENOUGH GOLD", can, wide: true)) DealRpc(no, betChoice);
                    Hint(by, "Wheel or arrows change the bet (Shift: 25)" + (countdown > 0f ? "   ·   The dealer deals in " + Mathf.CeilToInt(countdown) + " s" : "   ·   The dealer deals once everyone seated has bet"));
                    break;
                }
                case Phase.Insurance:
                    GUI.Label(new Rect(x, by, 560, 40), "The dealer shows an Ace. Insure for " + (SeenBets.Length > 0 ? SeenBets[0] / 2 : 0) + "?", label);
                    x += 560;
                    if (Act(ref x, by, "Y", "TAKE INSURANCE", true, wide: true)) InsuranceRpc(no, true);
                    if (Act(ref x, by, "N", "NO INSURANCE", true, wide: true)) InsuranceRpc(no, false);
                    break;
                case Phase.Playing:
                {
                    if (!MyTurn)
                    {
                        string waiting = seenRound == Phase.Insurance ? "Waiting for the table to answer the insurance." : seenTurn >= 0 ? "Waiting for " + NameAt(seenTurn) + " to play." : "The dealer plays.";
                        GUI.Label(new Rect(x, by, w - 360, 40), waiting, label);
                        break;
                    }
                    var hand = SeenActive < SeenHands.Length ? SeenHands[SeenActive] : new byte[0];
                    int bet = SeenActive < SeenBets.Length ? SeenBets[SeenActive] : 0;
                    if (Act(ref x, by, "SPACE", "HIT", true, wide: true)) HitRpc(no);
                    if (Act(ref x, by, "S", "STAND", true, wide: true)) StandRpc(no);
                    if (Act(ref x, by, "D", "DOUBLE DOWN", CanDouble(hand.Length, false) && prog.Gold.Value >= bet, wide: true)) DoubleRpc(no);
                    if (Act(ref x, by, "P", "SPLIT", CanSplit(hand, SeenHands.Length) && prog.Gold.Value >= bet, wide: true)) SplitRpc(no);
                    if (Act(ref x, by, "R", "SURRENDER", CanSurrender(hand.Length, SeenHands.Length), wide: true)) SurrenderRpc(no);
                    Hint(by, "YOUR TURN" + (SeenHands.Length > 1 ? "   ·   hand " + (SeenActive + 1) + " of " + SeenHands.Length : "") + "   ·   Double: one more card for twice the bet   ·   Split a pair   ·   Surrender: half back");
                    break;
                }
            }
            GUI.Label(new Rect(w - 260, by, 236, 40), "ESC  leave the table", UiSkin.Derive(label, new Color(0.75f, 0.72f, 0.68f), fontSize: 14, align: TextAnchor.MiddleRight));
        }

        private static string TotalText(IList<byte> cards, int total, bool soft) =>
            total > 21 ? total + "  BUST" : Natural(cards) ? "BLACKJACK" : (soft && total < 21 ? "soft " : "") + total;

        private static void Pill(Camera cam, Vector3 world, string text, Color color, bool strong = false)
        {
            var p = UiScale.World(cam, world);
            if (p.z <= 0f) return;
            float tw = pill.CalcSize(new GUIContent(text)).x + 24f;
            var r = new Rect(p.x - tw / 2f, UiScale.H - p.y - 15f, tw, 30f);
            UiSkin.Rect(r, new Color(0f, 0f, 0f, strong ? 0.8f : 0.62f));
            if (strong) UiSkin.Rect(new Rect(r.x, r.yMax - 2, r.width, 2), color);
            GUI.Label(r, text, UiSkin.Derive(pill, color));
        }

        private static bool Act(ref float x, float y, string key, string text, bool enabled, bool wide = false)
        {
            float kw = Mathf.Max(30f, keyCap.CalcSize(new GUIContent(key)).x + 14f);
            float tw = string.IsNullOrEmpty(text) ? 0f : label.CalcSize(new GUIContent(text)).x + 10f;
            var whole = new Rect(x, y, kw + 8f + tw, 40f);
            bool hover = enabled && whole.Contains(Event.current.mousePosition);
            UiSkin.Rect(new Rect(x, y + 6, kw, 28), enabled ? (hover ? new Color(1f, 0.9f, 0.6f) : new Color(0.88f, 0.82f, 0.7f)) : new Color(0.4f, 0.38f, 0.35f));
            GUI.Label(new Rect(x, y + 6, kw, 28), key, keyCap);
            if (tw > 0f) GUI.Label(new Rect(x + kw + 8f, y, tw, 40f), text, UiSkin.Derive(label, enabled ? (hover ? UiSkin.Gold : new Color(0.92f, 0.9f, 0.85f)) : new Color(0.5f, 0.48f, 0.45f)));
            x += whole.width + (wide ? 26f : 12f);
            return enabled && GUI.Button(whole, GUIContent.none, GUIStyle.none);
        }

        private static void Hint(float by, string text) =>
            GUI.Label(new Rect(40, by + 46, UiScale.W - 340, 20), text, UiSkin.Derive(UiSkin.Small, UiSkin.Small.normal.textColor, wrap: false));

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer) Shuffle(announce: false);

            float fy = BlackjackView.FeltY;
            var felt = MeshKit.Part(transform, "Felt", MeshKit.Lathe("bjFelt", new[] { new Vector2(1.26f, 0f), new Vector2(0f, 0.0001f) }, 24, true, 180f), Mat.Cloth,
                new Vector3(0f, fy, 0f), new Vector3(0f, 90f, 0f));
            ArtLibrary.Tint(felt.GetComponent<Renderer>(), new Color(0.06f, 0.26f, 0.13f));
            var rail = MeshKit.Part(transform, "Rail", MeshKit.Lathe("bjRail", new[] { new Vector2(1.44f, -0.07f), new Vector2(1.45f, 0.03f), new Vector2(1.36f, 0.075f), new Vector2(1.26f, 0.0f) }, 24, false, 180f), Mat.Leather,
                new Vector3(0f, fy, 0f), new Vector3(0f, 90f, 0f));
            ArtLibrary.Tint(rail.GetComponent<Renderer>(), new Color(0.22f, 0.1f, 0.07f));
            MeshKit.Part(transform, "Skirt", MeshKit.Lathe("bjSkirt", new[] { new Vector2(1.4f, -0.07f), new Vector2(1.3f, -0.2f) }, 24, false, 180f), Mat.Wood, new Vector3(0f, fy, 0f), new Vector3(0f, 90f, 0f));
            MeshKit.Part(transform, "Edge", MeshKit.Box(new Vector3(2.9f, 0.09f, 0.12f)), Mat.Wood, new Vector3(0f, fy - 0.02f, 0.06f));
            MeshKit.Part(transform, "Pedestal", MeshKit.Cylinder(0.32f, 0.22f, 0.86f, 10), Mat.Wood, new Vector3(0f, 0f, -0.45f));
            MeshKit.Part(transform, "Foot", MeshKit.Cylinder(0.55f, 0.5f, 0.06f, 12), Mat.Wood, new Vector3(0f, 0f, -0.45f));
            foreach (float lx in new[] { -1.15f, 1.15f }) MeshKit.Part(transform, "Leg", MeshKit.Box(new Vector3(0.08f, fy, 0.08f)), Mat.Wood, new Vector3(lx, fy / 2f, 0.08f));

            for (int st = 0; st < Stools; st++)
            {
                var d = BlackjackView.StoolDir(st);
                var ring = MeshKit.Part(transform, "BetCircle", MeshKit.Lathe("bjRing", new[] { new Vector2(0.075f, 0f), new Vector2(0.064f, 0f) }, 18), Mat.Gold, d * BlackjackView.BetRadius + Vector3.up * (fy + 0.0015f));
                ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var sp = d * BlackjackView.StoolRadius;
                MeshKit.Part(transform, "Stool", MeshKit.Cylinder(0.2f, 0.19f, 0.08f, 12), Mat.Leather, sp + Vector3.up * 0.66f);
                MeshKit.Part(transform, "StoolLeg", MeshKit.Cylinder(0.04f, 0.05f, 0.66f, 6), Mat.Steel, sp);
                MeshKit.Part(transform, "StoolFoot", MeshKit.Cylinder(0.2f, 0.2f, 0.03f, 10), Mat.Steel, sp);
            }

            var colours = new[] { new Color(0.08f, 0.08f, 0.09f), new Color(0.12f, 0.45f, 0.2f), new Color(0.62f, 0.1f, 0.1f), new Color(0.85f, 0.82f, 0.75f), new Color(0.15f, 0.2f, 0.55f) };
            MeshKit.Part(transform, "Rack", MeshKit.Box(new Vector3(0.62f, 0.03f, 0.13f)), Mat.Wood, new Vector3(-0.1f, fy + 0.012f, -0.06f));
            for (int c = 0; c < colours.Length; c++)
            {
                var stack = MeshKit.Part(transform, "RackChips", MeshKit.Cylinder(0.024f, 0.024f, 0.045f, 10), Mat.Bone, new Vector3(-0.36f + c * 0.13f, fy + 0.03f, -0.06f), new Vector3(90f, 0f, 0f));
                ArtLibrary.Tint(stack.GetComponent<Renderer>(), colours[c]);
            }
            MeshKit.Part(transform, "Shoe", MeshKit.Box(new Vector3(0.12f, 0.1f, 0.24f)), Mat.Wood, BlackjackView.ShoeLocal + new Vector3(0f, -0.03f, 0.04f), new Vector3(-12f, -20f, 0f));
            dealerRig = CharacterArt.BuildSkeleton(transform, CharacterArt.SkeletonKind.Warrior);
            dealerRig.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            dealerRig.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            foreach (var part in dealerRig.GetComponentsInChildren<Transform>(true))
                if (part != null && (part.name == "Grip" || part.name.Contains("Shield"))) Destroy(part.gameObject);
            Props.Candles(transform, transform.TransformPoint(new Vector3(-1.2f, fy, 0.25f)), new Color(1f, 0.6f, 0.3f));

            var lamp = new GameObject("TableLamp").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = new Vector3(0f, 2.3f, -0.35f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.82f, 0.6f);
            lamp.range = 4.5f;
            lamp.intensity = 2.2f;
            lamp.shadows = LightShadows.None;
            MeshKit.Part(transform, "LampShade", MeshKit.Lathe("bjShade", new[] { new Vector2(0.28f, 0f), new Vector2(0.12f, 0.16f), new Vector2(0.03f, 0.2f) }, 12), Mat.Steel, new Vector3(0f, 2.35f, -0.35f));
            var bulb = MeshKit.Part(transform, "LampGlow", MeshKit.Ball(0.07f, 8, 6), Mat.Glow, new Vector3(0f, 2.33f, -0.35f));
            ArtLibrary.SetGlow(bulb.GetComponent<Renderer>(), new Color(1f, 0.75f, 0.45f) * 1.4f);
            MeshKit.Part(transform, "LampChain", MeshKit.Box(new Vector3(0.015f, 0.6f, 0.015f)), Mat.Steel, new Vector3(0f, 2.85f, -0.35f));
            view = gameObject.AddComponent<BlackjackView>();
            view.Init(this);
        }
    }
}
