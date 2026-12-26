using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using Deepbound.UI;

namespace Deepbound.World
{
    public class ArmWrestle : Interactable
    {
        public static readonly int[] Stakes = { 10, 25, 50 };
        public const int PaidWins = 3;
        public const float Limit = 45f, CountIn = 1.2f;
        public const float PushRate = 0.5f, RestEffort = 0.25f, GripDrain = 0.5f, GripRecover = 0.9f, CrampSeconds = 1.2f, TiredBonus = 3f;
        public const float LeanEffort = 0.35f, LeanGrow = 0.003f, SurgeEffort = 0.75f, TiredEffort = 0.1f, Strong = 0.5f;
        public const float WarnSeconds = 0.75f, SurgeSeconds = 1.1f, TiredSeconds = 1.4f;

        public enum Phase : byte { Lean = 0, Warn = 1, Surge = 2, Tired = 3 }

        public readonly NetworkVariable<ulong> Wrestler = new NetworkVariable<ulong>(ulong.MaxValue);
        public readonly NetworkVariable<double> StartAt = new NetworkVariable<double>(-1);

        public readonly NetworkVariable<float> Balance = new NetworkVariable<float>();
        public readonly NetworkVariable<int> Stake = new NetworkVariable<int>();

        public readonly NetworkVariable<float> GripA = new NetworkVariable<float>(1f), GripB = new NetworkVariable<float>(1f);
        public readonly NetworkVariable<Phase> GormPhase = new NetworkVariable<Phase>();

        public readonly NetworkVariable<byte> Strain = new NetworkVariable<byte>();
        public readonly NetworkVariable<float> EffortA = new NetworkVariable<float>(), EffortB = new NetworkVariable<float>(), GormEffort = new NetworkVariable<float>();

        public readonly NetworkVariable<ulong> Rival = new NetworkVariable<ulong>(ulong.MaxValue);
        public const ulong Waiting = ulong.MaxValue - 1;
        public const float WaitLimit = 40f;

        public static bool DebugSelfMatch;

        public static bool LocalOpen { get; private set; }
        private static ArmWrestle localTable;
        private static double Now => NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;
        private static int Visit => DungeonDirector.Instance != null ? DungeonDirector.Instance.NextDepth.Value * 1000 + (int)(DungeonDirector.Instance.RunStartedAt.Value % 997) : 0;

        private readonly Dictionary<ulong, (int visit, int wins)> paid = new Dictionary<ulong, (int, int)>();
        private double waitSince;
        private float boutT, phaseLeft, crampA, crampB, effortA, effortB, phaseSpan = 1f;
        private System.Random rng = new System.Random(7);
        public int LastOutcome { get; private set; }

        public float BoutTime => boutT;

        private int stakeIndex;
        private float openedAt;
        private string result;
        private float resultAt = -10f;
        private float sentEffort = -1f, sentAt;
        private Rect effortBar;
        public float LocalEffort { get; private set; }
        private Transform arms, gorm;

        public override float Range => 2.2f;
        public bool InBout => Wrestler.Value != ulong.MaxValue && StartAt.Value >= 0;
        public bool Delvers => Rival.Value != ulong.MaxValue;
        public bool WaitingForRival => Wrestler.Value != ulong.MaxValue && Rival.Value == Waiting && StartAt.Value < 0;
        private string NameOf(ulong id) => NetworkManager != null && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var o) ? o.name : "someone";

        public override string Prompt(PlayerProgress who)
        {
            if (LocalOpen) return null;
            if (WaitingForRival) return Wrestler.Value == who.NetworkObjectId ? "Your challenge stands  -  waiting for another delver" : "Take " + NameOf(Wrestler.Value) + "'s challenge  -  " + Stake.Value + " gold each, winner takes both";
            if (InBout) return Delvers ? NameOf(Wrestler.Value) + " and " + NameOf(Rival.Value) + " are wrestling" : "Big Gorm is wrestling " + NameOf(Wrestler.Value);
            return "Arm-wrestle Big Gorm  -  stake " + Stakes[0] + "-" + Stakes[Stakes.Length - 1] + " gold, pin him for double (or challenge a delver)";
        }

        protected override void ServerUse(PlayerProgress who) => OpenRpc(RpcTarget.Single(who.OwnerClientId, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams)]
        private void OpenRpc(RpcParams p = default)
        {
            LocalOpen = true;
            localTable = this;
            openedAt = Time.time;
            sentEffort = -1f;
            Sfx.Play2D(Sound.UiOpen, 0.6f);
        }

        public static void CloseLocal()
        {
            if (!LocalOpen) return;
            var me = NetworkPlayer.Local;
            if (localTable != null && me != null && (localTable.Wrestler.Value == me.NetworkObjectId || (localTable.Delvers && localTable.Rival.Value == me.NetworkObjectId))) localTable.ForfeitRpc(me.NetworkObject);
            LocalOpen = false;
            localTable = null;
            Sfx.Play2D(Sound.UiClose, 0.6f);
        }

        [Rpc(SendTo.Server)]
        private void ClaspRpc(NetworkObjectReference player, int stake)
        {
            if (!player.TryGet(out var obj) || !obj.TryGetComponent<PlayerProgress>(out var who)) return;
            if (Vector3.Distance(obj.transform.position, transform.position) > Range + 1.5f) return;
            ServerClasp(who, stake);
        }

        private void ResetBout()
        {
            Balance.Value = 0f;
            GripA.Value = GripB.Value = 1f;
            Strain.Value = 0;
            effortA = effortB = 0f;
            EffortA.Value = EffortB.Value = 0f;
            crampA = crampB = 0f;
            boutT = -CountIn;
            GormPhase.Value = Phase.Lean;
            phaseLeft = phaseSpan = 2.2f + (float)rng.NextDouble() * 1.5f;
            GormEffort.Value = LeanEffort;
        }

        public bool ServerClasp(PlayerProgress who, int stake)
        {
            if (InBout || WaitingForRival) return false;
            stake = Mathf.Clamp(stake, Stakes[0], Stakes[Stakes.Length - 1]);
            if (who.Gold.Value < stake) return false;
            who.ServerAddGold(-stake);
            Stake.Value = stake;
            Wrestler.Value = who.NetworkObjectId;
            Rival.Value = ulong.MaxValue;
            StartAt.Value = Now + CountIn;
            rng = new System.Random((int)(who.NetworkObjectId * 31 + (ulong)Visit));
            ResetBout();
            ClaspedRpc(who.name);
            return true;
        }

        [Rpc(SendTo.Server)]
        private void ChallengeRpc(NetworkObjectReference player, int stake)
        {
            if (!player.TryGet(out var obj) || !obj.TryGetComponent<PlayerProgress>(out var who)) return;
            if (Vector3.Distance(obj.transform.position, transform.position) > Range + 1.5f) return;
            if (WaitingForRival && Wrestler.Value != who.NetworkObjectId) ServerAccept(who);
            else ServerChallenge(who, stake);
        }

        public bool ServerChallenge(PlayerProgress who, int stake)
        {
            if (InBout || WaitingForRival) return false;
            stake = Mathf.Clamp(stake, Stakes[0], Stakes[Stakes.Length - 1]);
            if (who.Gold.Value < stake) return false;
            who.ServerAddGold(-stake);
            Stake.Value = stake;
            Balance.Value = 0f;
            Wrestler.Value = who.NetworkObjectId;
            Rival.Value = Waiting;
            StartAt.Value = -1;
            waitSince = Now;
            ChallengedRpc(who.name, stake);
            return true;
        }

        public bool ServerAccept(PlayerProgress who)
        {
            if (!WaitingForRival || (who.NetworkObjectId == Wrestler.Value && !DebugSelfMatch) || who.Gold.Value < Stake.Value) return false;
            who.ServerAddGold(-Stake.Value);
            Rival.Value = who.NetworkObjectId;
            StartAt.Value = Now + CountIn;
            ResetBout();
            ClaspedRpc(who.name);
            return true;
        }

        [Rpc(SendTo.Server)]
        private void EffortRpc(NetworkObjectReference player, float effort)
        {
            if (!player.TryGet(out var obj)) return;
            if (obj.NetworkObjectId == Wrestler.Value) ServerSetEffort(+1, effort);
            if (Delvers && obj.NetworkObjectId == Rival.Value) ServerSetEffort(-1, effort);
        }

        public void ServerSetEffort(int side, float effort)
        {
            if (!InBout) return;
            effort = Mathf.Clamp01(effort);
            if (side > 0) effortA = effort; else effortB = effort;
        }

        public float GormTarget(float t)
        {
            switch (GormPhase.Value)
            {
                case Phase.Warn: return Mathf.Lerp(LeanEffort, SurgeEffort, 1f - Mathf.Clamp01(phaseLeft / WarnSeconds));
                case Phase.Surge: return SurgeEffort;
                case Phase.Tired: return TiredEffort;
                default: return LeanEffort + LeanGrow * t;
            }
        }

        public void ServerSimulate(float dt)
        {
            if (!InBout) return;
            boutT += dt;
            if (boutT < 0f) return;
            float a = Side(effortA, ref crampA, GripA, dt);
            float b = Delvers ? Side(effortB, ref crampB, GripB, dt) : 0f;
            float push;
            if (Delvers) push = (a - b) * PushRate;
            else
            {
                phaseLeft -= dt;
                if (phaseLeft <= 0f)
                {
                    var next = GormPhase.Value == Phase.Lean ? Phase.Warn : GormPhase.Value == Phase.Warn ? Phase.Surge : GormPhase.Value == Phase.Surge ? Phase.Tired : Phase.Lean;
                    GormPhase.Value = next;
                    phaseLeft = phaseSpan = next == Phase.Warn ? WarnSeconds : next == Phase.Surge ? SurgeSeconds : next == Phase.Tired ? TiredSeconds : 2f + (float)rng.NextDouble() * 2.5f;
                    if (next == Phase.Surge) SurgeFxRpc(a >= SurgeEffort * 0.95f);
                }
                float gorm = GormTarget(boutT);
                GormEffort.Value = gorm;
                float gain = a - gorm;
                if (gain > 0f && GormPhase.Value == Phase.Tired) gain *= TiredBonus;
                push = gain * PushRate;
            }
            Balance.Value = Mathf.Clamp(Balance.Value + push * dt, -1f, 1f);
            EffortA.Value = a;
            EffortB.Value = b;
            Strain.Value = (byte)((a >= Strong ? 1 : 0) | (b >= Strong ? 2 : 0) | (crampA > 0f ? 4 : 0) | (crampB > 0f ? 8 : 0));
            if (Balance.Value >= 1f) ServerEnd(+1);
            else if (Balance.Value <= -1f) ServerEnd(-1);
            else if (boutT > Limit) ServerEnd(0);
        }

        public static float EffectiveEffort(float effort, float grip) => effort * (0.5f + 0.5f * grip);

        private static float Side(float effort, ref float cramp, NetworkVariable<float> grip, float dt)
        {
            if (cramp > 0f) { cramp -= dt; grip.Value = Mathf.Min(1f, grip.Value + GripRecover * 0.5f * dt); return 0f; }
            if (effort > RestEffort)
            {
                grip.Value = Mathf.Max(0f, grip.Value - GripDrain * effort * effort * dt);
                if (grip.Value <= 0f) { cramp = CrampSeconds; return 0f; }
            }
            else grip.Value = Mathf.Min(1f, grip.Value + GripRecover * (1f - effort / RestEffort) * dt);
            return EffectiveEffort(effort, grip.Value);
        }

        [Rpc(SendTo.Server)]
        private void ForfeitRpc(NetworkObjectReference player)
        {
            if (!player.TryGet(out var obj)) return;
            if (obj.NetworkObjectId == Wrestler.Value) { if (WaitingForRival) ServerCancelWait(); else ServerEnd(-1); }
            else if (InBout && Delvers && obj.NetworkObjectId == Rival.Value) ServerEnd(+1);
        }

        public void ServerCancelWait()
        {
            if (!WaitingForRival) return;
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(Wrestler.Value, out var obj) && obj.TryGetComponent<PlayerProgress>(out var who)) who.ServerAddGold(Stake.Value);
            Wrestler.Value = ulong.MaxValue;
            Rival.Value = ulong.MaxValue;
            StartAt.Value = -1;
        }

        private void FixedUpdate()
        {
            if (!IsServer) return;
            if (WaitingForRival)
            {
                if (Now - waitSince > WaitLimit || !Near(Wrestler.Value)) ServerCancelWait();
                return;
            }
            if (!InBout) return;
            if (!Near(Wrestler.Value)) { ServerEnd(-1); return; }
            if (Delvers && !DebugSelfMatch && !Near(Rival.Value)) { ServerEnd(+1); return; }
            ServerSimulate(Time.fixedDeltaTime);
        }

        private bool Near(ulong id) => NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var obj) && Vector3.Distance(obj.transform.position, transform.position) <= Range + 2f;

        public void ServerEnd(int outcome)
        {
            if (!InBout) return;
            LastOutcome = outcome;
            effortA = effortB = 0f;
            Strain.Value = 0;
            if (Delvers) { ServerEndDelvers(outcome); return; }
            int stake = Stake.Value, payout = 0;
            string name = "someone";
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(Wrestler.Value, out var obj) && obj.TryGetComponent<PlayerProgress>(out var who))
            {
                name = who.name;
                if (outcome == 0) payout = stake;
                else if (outcome > 0)
                {
                    var key = who.OwnerClientId;
                    var rec = paid.TryGetValue(key, out var r) && r.visit == Visit ? r : (Visit, 0);
                    if (rec.Item2 < PaidWins) { payout = stake * 2; paid[key] = (Visit, rec.Item2 + 1); }
                    else payout = stake;
                }
                if (payout > 0) who.ServerAddGold(payout);
            }
            Wrestler.Value = ulong.MaxValue;
            StartAt.Value = -1;
            Balance.Value = outcome > 0 ? 1f : outcome < 0 ? -1f : 0f;
            EndRpc(name, outcome, payout - stake);
        }

        private void ServerEndDelvers(int outcome)
        {
            int stake = Stake.Value;
            PlayerProgress Get(ulong id) => NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var o) && o.TryGetComponent<PlayerProgress>(out var p) ? p : null;
            var a = Get(Wrestler.Value);
            var b = Get(Rival.Value);
            string an = a != null ? a.name : "someone", bn = b != null ? b.name : "someone";
            if (outcome == 0) { a?.ServerAddGold(stake); b?.ServerAddGold(stake); }
            else (outcome > 0 ? a : b)?.ServerAddGold(stake * 2);
            Wrestler.Value = ulong.MaxValue;
            Rival.Value = ulong.MaxValue;
            StartAt.Value = -1;
            Balance.Value = outcome > 0 ? 1f : outcome < 0 ? -1f : 0f;
            DelversEndRpc(outcome > 0 ? an : bn, outcome > 0 ? bn : an, outcome, stake);
        }

        private void Say(string text)
        {
            var me = NetworkPlayer.Local;
            if (me != null && Vector3.Distance(me.transform.position, transform.position) < 14f) UI.GameHud.Feed("Big Gorm: " + text, new Color(0.9f, 0.8f, 0.6f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ChallengedRpc(string who, int stake)
        {
            Sfx.Play(Sound.Slam, transform.position + Vector3.up, 0.4f, 1.4f);
            if (NetworkPlayer.Local != null && DungeonDirector.InLobby) UI.GameHud.Feed(who + " plants an elbow on Gorm's barrel: " + stake + " gold to any delver who'll take them on.", new Color(1f, 0.85f, 0.4f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DelversEndRpc(string winner, string loser, int outcome, int stake)
        {
            Sfx.Play(Sound.Slam, transform.position + Vector3.up, 0.9f, 1f);
            string text = outcome == 0 ? winner + " and " + loser + " hold each other to a standstill  (stakes back)" : winner + " slams " + loser + "'s arm to the barrel  (+" + stake + " gold)";
            var me = NetworkPlayer.Local;
            if (me != null && Vector3.Distance(me.transform.position, transform.position) < 16f) UI.GameHud.Feed(text, new Color(1f, 0.85f, 0.4f));
            if (localTable == this) { result = text; resultAt = Time.time; }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ClaspedRpc(string who)
        {
            if (!Delvers) Say("*cracks his knuckles* Elbow on the wood. I lean, you hold. When I heave, you'd best be heaving back.");
            Sfx.Play(Sound.Slam, transform.position + Vector3.up, 0.5f, 1.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SurgeFxRpc(bool braced)
        {
            Sfx.Play(braced ? Sound.Bash : Sound.Hurt, transform.position + Vector3.up, braced ? 0.55f : 0.4f, braced ? 0.9f : 1.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void EndRpc(string who, int outcome, int net)
        {
            Sfx.Play(Sound.Slam, transform.position + Vector3.up, 0.9f, outcome > 0 ? 1.1f : 0.8f);
            string text = outcome > 0 ? who + " pins Big Gorm!" + (net > 0 ? "  (+" + net + " gold)" : "  (his purse is dry - for pride)")
                : outcome < 0 ? "Big Gorm slams " + who + "'s arm to the barrel" + (net < 0 ? "  (" + net + " gold)" : "")
                : who + " and Gorm hold each other to a standstill  (stake back)";
            var me = NetworkPlayer.Local;
            if (me != null && Vector3.Distance(me.transform.position, transform.position) < 16f) UI.GameHud.Feed(text, outcome > 0 ? new Color(1f, 0.85f, 0.4f) : new Color(0.85f, 0.85f, 0.8f));
            Say(outcome > 0 ? "*stares at his hand* ...Buy me a mead and we never speak of it." : outcome < 0 ? "Hah! Down she goes. You strained when you should have rested." : "Stalemate. My arm's numb and so's yours.");
            if (localTable == this) { result = text; resultAt = Time.time; }
        }

        private void Update()
        {
            if (LocalOpen && localTable == this) LocalInput();
            if (arms != null)
            {
                bool straining = (Strain.Value & 3) != 0, surging = InBout && !Delvers && GormPhase.Value == Phase.Surge;
                float shake = InBout ? (straining ? 0.03f : 0.012f) * (surging ? 2f : 1f) : 0f;
                float k = Balance.Value + Mathf.Sin(Time.time * 37f) * shake;
                arms.localRotation = Quaternion.Euler(0f, 0f, -k * 62f);
            }
            if (gorm != null)
            {
                float lean = !InBout || Delvers ? 0f : GormPhase.Value == Phase.Surge ? 14f : GormPhase.Value == Phase.Warn ? 8f : GormPhase.Value == Phase.Tired ? -6f : 3f;
                gorm.localRotation = Quaternion.Slerp(gorm.localRotation, Quaternion.Euler(lean, 0f, 0f), Time.deltaTime * 8f);
            }
        }

        private void LocalInput()
        {
            var me = NetworkPlayer.Local;
            if (me == null || !DungeonDirector.InLobby || Vector3.Distance(me.transform.position, transform.position) > Range + 1.5f) { CloseLocal(); return; }
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame || (UI.Binds.Down(UI.Bind.Use) && Time.time - openedAt > 0.3f)) { CloseLocal(); return; }
            bool mine = Wrestler.Value == me.NetworkObjectId || (Delvers && Rival.Value == me.NetworkObjectId);
            if (WaitingForRival)
            {
                if (Wrestler.Value != me.NetworkObjectId && kb.spaceKey.wasPressedThisFrame) ChallengeRpc(me.NetworkObject, Stake.Value);
            }
            else if (!InBout)
            {
                if (kb.leftArrowKey.wasPressedThisFrame) stakeIndex = Mathf.Max(0, stakeIndex - 1);
                if (kb.rightArrowKey.wasPressedThisFrame) stakeIndex = Mathf.Min(Stakes.Length - 1, stakeIndex + 1);
                if (kb.spaceKey.wasPressedThisFrame && Time.time - openedAt > 0.2f) ClaspRpc(me.NetworkObject, Stakes[stakeIndex]);
                if (kb.cKey.wasPressedThisFrame) ChallengeRpc(me.NetworkObject, Stakes[stakeIndex]);
                sentEffort = -1f;
            }
            else if (mine)
            {
                var mouse = Mouse.current;
                if (mouse != null && effortBar.height > 0f)
                {
                    var pos = mouse.position.ReadValue();
                    float guiY = UI.UiScale.H - pos.y / UI.UiScale.Factor;
                    LocalEffort = Mathf.Clamp01((effortBar.yMax - guiY) / effortBar.height);
                }
                if (Mathf.Abs(LocalEffort - sentEffort) > 0.02f && Time.time - sentAt > 0.08f)
                {
                    sentEffort = LocalEffort;
                    sentAt = Time.time;
                    EffortRpc(me.NetworkObject, LocalEffort);
                }
            }
        }

        private void OnGUI()
        {
            useGUILayout = false;
            if (!LocalOpen || localTable != this) return;
            var me = NetworkPlayer.Local;
            var prog = me != null ? me.GetComponent<PlayerProgress>() : null;
            if (prog == null) return;
            useGUILayout = false;
            UI.UiSkin.Apply();
            float W = UI.UiScale.W, H = UI.UiScale.H;
            float pw = 520f, ph = 262f;
            var r = new Rect(W * 0.5f - pw * 0.5f, H * 0.6f, pw, ph);
            UI.UiSkin.Panel(r, 0.95f);
            bool rivalSide = Delvers && Rival.Value == me.NetworkObjectId;
            GUI.Label(new Rect(r.x + 20, r.y + 10, pw - 40, 28), Delvers ? "ARM-WRESTLING AT GORM'S BARREL" : "ARM-WRESTLE BIG GORM", UiSkin.Derive(UI.UiSkin.Heading, UI.UiSkin.Heading.normal.textColor, fontSize: 20));
            if (InBout && (Wrestler.Value == me.NetworkObjectId || rivalSide))
            {
                double t = Now - StartAt.Value;

                var tug = new Rect(r.x + 30, r.y + 52, pw - 130, 22);
                UI.UiSkin.Rect(tug, new Color(0.3f, 0.1f, 0.08f, 0.85f));
                float b = ((rivalSide ? -Balance.Value : Balance.Value) + 1f) / 2f;
                UI.UiSkin.Rect(new Rect(tug.x, tug.y, tug.width * b, tug.height), new Color(0.95f, 0.8f, 0.4f));
                UI.UiSkin.Rect(new Rect(tug.center.x - 1f, tug.y - 3f, 2f, tug.height + 6f), new Color(1f, 1f, 1f, 0.5f));
                string them = !Delvers ? "GORM" : NameOf(rivalSide ? Wrestler.Value : Rival.Value).ToUpperInvariant();
                GUI.Label(new Rect(tug.x, tug.yMax + 2, 200, 20), them, UI.UiSkin.Small);
                GUI.Label(new Rect(tug.xMax - 120, tug.yMax + 2, 120, 20), "YOU", UiSkin.Derive(UI.UiSkin.Small, UI.UiSkin.Small.normal.textColor, align: TextAnchor.UpperRight));

                float grip = rivalSide ? GripB.Value : GripA.Value;
                bool cramped = (Strain.Value & (rivalSide ? 8 : 4)) != 0, straining = (Strain.Value & (rivalSide ? 2 : 1)) != 0;
                var gr = new Rect(r.x + 30, r.y + 104, pw - 130, 14);
                UI.UiSkin.Rect(gr, new Color(0f, 0f, 0f, 0.5f));
                UI.UiSkin.Rect(new Rect(gr.x, gr.y, gr.width * grip, gr.height), cramped ? new Color(0.8f, 0.2f, 0.15f) : grip < 0.3f ? new Color(0.95f, 0.55f, 0.2f) : new Color(0.55f, 0.85f, 0.5f));
                GUI.Label(new Rect(gr.x, gr.yMax + 1, 300, 18), cramped ? "CRAMP!  ease off until it comes back" : straining ? "GRIP  -  straining" : "GRIP  -  resting below the line recovers it", UI.UiSkin.Small);

                effortBar = new Rect(r.xMax - 70, r.y + 44, 34, ph - 80);
                UI.UiSkin.Rect(new Rect(effortBar.x - 2, effortBar.y - 2, effortBar.width + 4, effortBar.height + 4), new Color(0f, 0f, 0f, 0.6f));
                float mineE = LocalEffort, theirs = !Delvers ? GormEffort.Value : rivalSide ? EffortA.Value : EffortB.Value;
                UI.UiSkin.Rect(new Rect(effortBar.x, effortBar.yMax - effortBar.height * mineE, effortBar.width, effortBar.height * mineE), cramped ? new Color(0.5f, 0.2f, 0.15f) : new Color(0.95f, 0.8f, 0.4f, 0.9f));
                UI.UiSkin.Rect(new Rect(effortBar.x - 6, effortBar.yMax - effortBar.height * RestEffort - 1, effortBar.width + 12, 2), new Color(0.55f, 0.85f, 0.5f, 0.9f));
                UI.UiSkin.Rect(new Rect(effortBar.x - 10, effortBar.yMax - effortBar.height * theirs - 2, effortBar.width + 20, 4), new Color(1f, 0.3f, 0.25f));
                GUI.Label(new Rect(effortBar.x - 30, effortBar.yMax + 2, effortBar.width + 60, 18), "PUSH", UiSkin.Derive(UI.UiSkin.Small, UI.UiSkin.Gold, align: TextAnchor.UpperCenter));

                string call; Color cc;
                if (t < 0) { call = "On three..."; cc = UI.UiSkin.Gold; }
                else if (Delvers) { call = "Raise the mouse to push above their red line - mind your grip"; cc = UI.UiSkin.Gold; }
                else switch (GormPhase.Value)
                {
                    case Phase.Warn: call = "!  HE GATHERS HIMSELF - push up to meet him"; cc = new Color(1f, 0.4f, 0.3f); break;
                    case Phase.Surge: call = "HE HEAVES!  MATCH HIS LINE!"; cc = new Color(1f, 0.25f, 0.2f); break;
                    case Phase.Tired: call = "HE'S TIRED - DRIVE IT ALL THE WAY UP"; cc = new Color(0.6f, 1f, 0.5f); break;
                    default: call = "He leans. Rest low (below green) and save your grip for his heave."; cc = new Color(0.9f, 0.85f, 0.7f); break;
                }
                GUI.Label(new Rect(r.x + 20, r.y + 146, pw - 40, 26), call, UiSkin.Derive(UI.UiSkin.Body, cc, fontSize: 17, fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
                GUI.Label(new Rect(r.x + 20, r.y + 180, pw - 40, 20), "Stake " + Stake.Value + " gold   ·   " + Mathf.Max(0, Mathf.CeilToInt(Limit - (float)t)) + " s", UiSkin.Derive(UI.UiSkin.Small, UI.UiSkin.Small.normal.textColor, align: TextAnchor.MiddleCenter));
            }
            else
            {
                GUI.Label(new Rect(r.x + 20, r.y + 44, pw - 40, 48), WaitingForRival
                    ? (Wrestler.Value == me.NetworkObjectId ? "Your elbow is on the barrel, " + Stake.Value + " gold staked. Waiting for another delver to take you on (Esc / F withdraws, the stake comes back)."
                        : NameOf(Wrestler.Value) + " waits with " + Stake.Value + " gold on the barrel. Match it and the winner takes both.")
                    : "Your mouse height is your push (the bar on the right); his push is the red line. Any push above the green line drains your grip, so rest while he leans, match his heave, and drive hard when he tires. Pin him for double. C challenges a delver.", UiSkin.Derive(UI.UiSkin.Small, UI.UiSkin.Small.normal.textColor, wrap: true));
                float y = r.y + 98;
                GUI.Label(new Rect(r.x + 20, y + 4, 80, 24), "STAKE", UiSkin.Derive(UI.UiSkin.Small, UI.UiSkin.Gold, fontSize: 13));
                for (int i = 0; i < Stakes.Length; i++)
                {
                    var bb = new Rect(r.x + 90 + i * 70, y, 60, 28);
                    if (i == stakeIndex) UI.UiSkin.Rect(new Rect(bb.x - 2, bb.y - 2, bb.width + 4, bb.height + 4), UI.UiSkin.Gold);
                    if (GUI.Button(bb, Stakes[i].ToString(), UI.UiSkin.Button)) stakeIndex = i;
                }
                string act = InBout ? "The barrel is taken - wait your turn."
                    : WaitingForRival ? (Wrestler.Value == me.NetworkObjectId ? "Waiting for a challenger..." : "SPACE  -  take the challenge   (gold: " + prog.Gold.Value + ")")
                    : "SPACE  -  wrestle Gorm     C  -  challenge a delver";
                GUI.Label(new Rect(r.x + 20, y + 40, pw - 40, 24), act, UiSkin.Derive(UI.UiSkin.Body, UI.UiSkin.Gold, fontSize: 16, fontStyle: FontStyle.Bold));
                if (result != null && Time.time - resultAt < 15f) GUI.Label(new Rect(r.x + 20, y + 70, pw - 40, 40), result, UiSkin.Derive(UI.UiSkin.Small, UI.UiSkin.Small.normal.textColor, wrap: true));
            }
            GUI.Label(new Rect(r.xMax - 200, r.yMax - 24, 190, 20), "Esc / F to step away", UiSkin.Derive(UI.UiSkin.Small, UI.UiSkin.Small.normal.textColor, align: TextAnchor.MiddleRight));
        }

        private void OnDisable() { if (localTable == this) { LocalOpen = false; localTable = null; } }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            MeshKit.Part(transform, "Barrel", MeshKit.Cylinder(0.36f, 0.36f, 0.95f, 12), Mat.Wood, Vector3.zero);
            foreach (float h in new[] { 0.12f, 0.8f })
                PropKit.Put(transform, "Hoop", MeshKit.Cylinder(0.375f, 0.375f, 0.05f, 12), Mat.Steel, PropKit.Iron, Vector3.up * h);
            var cloth = MeshKit.Part(transform, "Cloth", MeshKit.Cylinder(0.4f, 0.4f, 0.02f, 12), Mat.Cloth, Vector3.up * 0.95f);
            ArtLibrary.Tint(cloth.GetComponent<Renderer>(), new Color(0.45f, 0.12f, 0.1f));

            MeshKit.Part(transform, "Mug", MeshKit.Cylinder(0.05f, 0.045f, 0.12f, 8), Mat.Wood, new Vector3(0.24f, 0.96f, -0.18f));
            arms = MeshKit.Pivot(transform, "Arms", Vector3.up * 0.97f);
            var skin = new Color(0.72f, 0.55f, 0.42f);
            foreach (float side in new[] { 1f, -1f })
            {
                var fore = MeshKit.Part(arms, "Forearm", MeshKit.Box(new Vector3(side > 0 ? 0.09f : 0.12f, 0.34f, side > 0 ? 0.09f : 0.12f)), Mat.Bone, new Vector3(0f, 0.17f, side * 0.16f), new Vector3(side * -25f, 0f, 0f));
                ArtLibrary.Tint(fore.GetComponent<Renderer>(), side > 0 ? skin : skin * 0.8f);
                var sleeve = MeshKit.Part(arms, "Sleeve", MeshKit.Box(new Vector3(0.12f, 0.12f, 0.22f)), Mat.Cloth, new Vector3(0f, 0.03f, side * 0.34f));
                ArtLibrary.Tint(sleeve.GetComponent<Renderer>(), side > 0 ? new Color(0.3f, 0.28f, 0.35f) : new Color(0.32f, 0.24f, 0.16f));
            }
            var fist = MeshKit.Part(arms, "Fists", MeshKit.Box(new Vector3(0.13f, 0.12f, 0.11f)), Mat.Bone, new Vector3(0f, 0.34f, 0f));
            ArtLibrary.Tint(fist.GetComponent<Renderer>(), skin);
            arms.localRotation = Quaternion.identity;

            var hip = MeshKit.Pivot(transform, "GormHip", new Vector3(0f, 0f, -0.75f));
            var fig = Props.Townsfolk(hip, transform.position + transform.rotation * new Vector3(0f, 0f, -0.75f), transform.position + Vector3.up * 0.9f, Props.Folk.Drinker);
            if (fig != null)
            {
                fig.localScale = new Vector3(1.18f, 1.08f, 1.18f);

                var idle = fig.GetComponentInChildren<Art.FolkIdle>();
                if (idle != null) { idle.DisplayName = "Big Gorm"; idle.Trade = "Arm-wrestler"; }
            }
            gorm = hip;
        }
    }
}
