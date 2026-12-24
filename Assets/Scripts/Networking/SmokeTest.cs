using System.Collections;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Progression;
using Deepbound.Player;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest : MonoBehaviour
    {
        private static bool SideOf(DungeonLayout lay, DungeonLayout.Link l, DungeonLayout.Room host, int side)
        {
            side %= 4;
            if (l.A == host.Id) return l.Dir == side && lay.Rooms[l.B].Kind == RoomKind.Side;
            if (l.B == host.Id) return (l.Dir + 2) % 4 == side && lay.Rooms[l.A].Kind == RoomKind.Side;
            return false;
        }

        private static Vector3 Flat3(Vector3 v) { v.y = 0f; return v; }

        private static int CacheDraughts(DungeonLayout layout) => FindObjectsByType<StatDraught>(FindObjectsSortMode.None)
            .Count(d => { var r = layout.RoomAt(d.transform.position, 0f); return r == null || r.Feature != RoomFeature.Draught; });

        private static System.Collections.Generic.List<ScaleWeight> ScaleAnswer(System.Collections.Generic.List<ScaleWeight> urns, int target)
        {
            var best = new System.Collections.Generic.List<ScaleWeight>();
            for (int m = 1; m < (1 << urns.Count); m++)
            {
                int sum = 0, n = 0;
                for (int i = 0; i < urns.Count; i++) if ((m & (1 << i)) != 0) { sum += urns[i].Weight.Value; n++; }
                if (sum != target || (best.Count > 0 && n >= best.Count)) continue;
                best = new System.Collections.Generic.List<ScaleWeight>();
                for (int i = 0; i < urns.Count; i++) if ((m & (1 << i)) != 0) best.Add(urns[i]);
            }
            return best;
        }

        private void Awake()
        {
            Progression.Cosmetics.TestMode = true;
            DungeonDirector.TestMode = true;
            World.FolkRounds.StayHome = true;
            UI.Journal.TestMode = true;
            Progression.Deeds.TestMode = true;
        }

        public void Run(float seconds)
        {
            World.Centrepieces.Off = true;
            StartCoroutine(Sequence(seconds));

            Invoke(nameof(Timeout), seconds * 28f);
        }

        private void Timeout()
        {
            Debug.Log("[Smoke] FAIL watchdog: sequence did not finish (see exceptions above)");
            Application.Quit(1);
        }

        private IEnumerator Guardian()
        {
            while (true)
            {
                yield return null;
                var net = NetworkManager.Singleton;
                if (net == null || !net.IsServer) continue;
                var me = NetworkPlayer.Local;
                if (me == null) continue;
                var life = me.GetComponent<PlayerLife>();
                if (life != null && !life.Downed.Value && life.Health.IsAlive && life.Health.Fraction < 0.4f) life.Health.ServerSetFraction(0.8f);
            }
        }

        public void ClassDps(NetworkLauncher launcher) => StartCoroutine(ClassDpsSequence(launcher));

        private IEnumerator ClassDpsSequence(NetworkLauncher launcher)
        {
            launcher.StartHost();
            yield return new WaitForSeconds(3f);
            var me = NetworkPlayer.Local;
            if (me != null) yield return ClassDpsTable(me, me.GetComponent<PlayerProgress>());
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        private IEnumerator ClassDpsTable(NetworkPlayer me, PlayerProgress progressMe)
        {
            var dummy = FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None).Select(d => d.GetComponent<Health>()).OrderBy(d => d.transform.position.z).FirstOrDefault();
            if (dummy == null) { Log("class dps", "no training dummy", false); yield break; }
            var motor = me.GetComponent<FirstPersonMotor>();
            var hp = me.GetComponent<Health>();

            FirstPersonMotor.BotControl = true;
            float dealt = 0f;
            int landed = 0;
            var struckWhat = new System.Collections.Generic.Dictionary<string, int>();
            System.Action<Health, float, ulong> count = (h, amount, from) =>
            {
                if (from != me.NetworkObjectId) return;
                if (h == dummy) { dealt += amount; landed++; }
                string k = h == dummy ? "dummy" : h.name + "@" + Vector3.Distance(h.transform.position, dummy.transform.position).ToString("F1");
                struckWhat.TryGetValue(k, out int c); struckWhat[k] = c + 1;
            };
            Health.ServerAnyDamaged += count;

            var byTag = new System.Collections.Generic.Dictionary<string, float>();
            System.Action<Health, float, ulong, string> tagged = (h, lost, from, tag) =>
            {
                if (h != dummy) return;
                string k = (tag ?? "untagged") + (from == me.NetworkObjectId ? "" : "/from " + from);
                byTag.TryGetValue(k, out float v); byTag[k] = v + lost;
            };
            Health.ServerHitTagged += tagged;
            var rows = new System.Collections.Generic.List<string>();
            bool allHit = true;

            int level0 = progressMe.WeaponLevel.Value; byte path0 = progressMe.WeaponPath.Value;
            foreach (Classes.ClassId id in System.Enum.GetValues(typeof(Classes.ClassId)))
            for (int path = 0; path <= Classes.WeaponPaths.Count; path++)
            {
                progressMe.ClassId.Value = id;
                progressMe.WeaponPath.Value = (byte)path;
                progressMe.WeaponLevel.Value = path == 0 ? 0 : Classes.WeaponPaths.MasteryLevel;
                string pathName = path == 0 ? "base" : Classes.WeaponPaths.Name(id, path);
                yield return new WaitForSeconds(0.4f);
                bool melee = id == Classes.ClassId.Knight || id == Classes.ClassId.Rogue || id == Classes.ClassId.Flagellant;
                float range = melee ? 1.7f : 7f;
                var at = dummy.transform.position + Vector3.back * (range + dummy.BodyRadius);
                at.y = me.transform.position.y;
                motor.Teleport(at, Quaternion.LookRotation(Vector3.forward));
                var eye = at + Vector3.up * 1.6f;
                motor.SetPitch(Mathf.Atan2(eye.y - dummy.Center.y, Vector3.Distance(new Vector3(eye.x, 0f, eye.z), new Vector3(dummy.Center.x, 0f, dummy.Center.z))) * Mathf.Rad2Deg);
                foreach (var kit in me.GetComponents<IClassKit>()) kit.RestoreResource(1f);
                yield return new WaitForSeconds(0.4f);
                dealt = 0f;
                landed = 0;
                struckWhat.Clear();
                byTag.Clear();
                var rogueKit = me.GetComponent<RogueKit>();
                int flourish0 = rogueKit != null ? rogueKit.Flourishes : 0;

                dummy.ServerSetFraction(1f);

                float hold = id == Classes.ClassId.Ranger ? 1.0f : 0.4f;
                float t0 = Time.time;
                while (Time.time - t0 < 6f)
                {
                    UI.Binds.BotSetPrimary(true);
                    float until = Time.time + hold;
                    while (Time.time < until) { hp.ServerSetFraction(1f); yield return null; }
                    UI.Binds.BotSetPrimary(false);
                    float rel = Time.time + 0.08f;
                    while (Time.time < rel) yield return null;
                }
                yield return new WaitForSeconds(0.6f);
                float dps = dealt / 6f;
                rows.Add(id + "/" + pathName + " " + dps.ToString("F1"));
                Debug.Log("[ClassDps] " + id + " | " + pathName + " | " + (melee ? "melee" : "ranged") + " | " + dealt.ToString("F0") + " in 6 s | " + dps.ToString("F1") + " dps | " + landed + " hits" + (id == Classes.ClassId.Rogue && rogueKit != null ? ", flourishes " + (rogueKit.Flourishes - flourish0) : "") + ", path " + progressMe.WeaponPath.Value + " lvl " + progressMe.WeaponLevel.Value + ", struck " + string.Join(" ", struckWhat.Select(kv => kv.Key + " x" + kv.Value)) + ", by tag " + string.Join(" ", byTag.Select(kv => kv.Key + " " + kv.Value.ToString("F0"))));
                if (dealt <= 0f) allHit = false;
            }
            Health.ServerAnyDamaged -= count;
            Health.ServerHitTagged -= tagged;
            progressMe.WeaponPath.Value = path0;
            progressMe.WeaponLevel.Value = level0;
            FirstPersonMotor.BotControl = false;
            motor.SetPitch(0f);
            Log("class dps", string.Join(", ", rows), allHit);
        }

        private IEnumerator Sequence(float seconds)
        {
            StartCoroutine(Guardian());

            bool recapSeen = false;
            PlayerLife.DownedRecap += (killer, lines) => { if (recapSeen) return; recapSeen = true; Log("death recap", "downed by " + killer + " | " + lines.Replace("\n", "; ").Replace("\t", " "), !string.IsNullOrEmpty(killer)); };
            yield return new WaitForSeconds(4f);

            var net = NetworkManager.Singleton;
            if (net.IsServer)
            {
                int dummies = FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None).Length;
                Log("lobby", "in lobby " + DungeonDirector.InLobby + ", " + dummies + " dummies", DungeonDirector.InLobby && dummies == Lobby.DummySpots.Length);

                {
                    var bp = NetworkPlayer.Local.GetComponent<PlayerProgress>();
                    bool sets = PlayerProgress.Sets.Length >= 5 && PlayerProgress.SetLine(GearId.BulwarkPlate) != null && PlayerProgress.SetLine(GearId.GlassHeart) != null;
                    ulong drills0 = bp.Drills.Value;
                    float regen0 = bp.BuildRegenScale;
                    bp.Drills.Value = (drills0 & ~(0xFUL << (4 * (int)Core.StatType.VIT))) | (6UL << (4 * (int)Core.StatType.VIT));
                    bool mastery = bp.Mastered(Core.StatType.VIT) && bp.BuildRegenScale > regen0;
                    bp.Drills.Value = drills0;
                    bool gifts = System.Enum.GetValues(typeof(Classes.ClassId)).Cast<Classes.ClassId>().All(c => !string.IsNullOrEmpty(PlayerProgress.ClassGift(c)));
                    var dq = World.DungeonDirector.Instance;
                    int passive = 0, clauses = 0;
                    foreach (FolkId who in System.Enum.GetValues(typeof(FolkId)))
                    {
                        if (!World.DungeonDirector.GivesQuests(who)) continue;
                        var q = dq.OfferOf(who);
                        if (!World.DungeonDirector.TakesClause(q.Contract)) continue;
                        passive++;
                        if (q.Clause != 0) clauses++;
                    }
                    Log("build identity", "sets " + sets + ", VIT mastery " + mastery + ", class gifts " + gifts + "; quests that fill themselves carry a clause: " + clauses + " of " + passive,
                        sets && mastery && gifts && clauses == passive);
                }

                {
                    var tp = NetworkPlayer.Local.GetComponent<PlayerProgress>();
                    bool names = System.Enum.GetValues(typeof(Classes.ClassId)).Cast<Classes.ClassId>().All(c =>
                        Classes.WeaponPaths.Name(c, 3) != Classes.WeaponPaths.Name(c, 1) && Classes.WeaponPaths.Name(c, 3) != Classes.WeaponPaths.Name(c, 2) && Classes.WeaponPaths.Describe(c, 3).StartsWith("SURVIVAL"));
                    byte path0 = tp.WeaponPath.Value;
                    tp.WeaponPath.Value = 3;
                    bool knight = tp.ClassId.Value == Classes.ClassId.Knight;
                    bool bulwark = true;
                    if (knight)
                    {
                        Classes.PathTriads.DebugCharge(tp.NetworkObjectId, Classes.PathTriads.BulwarkCharge);
                        bulwark = Classes.PathTriads.OnKnightBlock(tp, 10f, KnightKit.SwingDamage) && Classes.PathTriads.ChargeOf(tp.NetworkObjectId) == 0f;
                    }
                    float inc = Classes.PathTriads.Incoming(tp, tp.transform.position + Vector3.forward * 2f);
                    tp.WeaponPath.Value = path0;

                    int edges0 = tp.EdgeBits.Value, gold0 = tp.Gold.Value;
                    bool respec0 = tp.EdgeRespecced.Value;
                    tp.EdgeBits.Value = (int)Progression.Edge.Momentum;
                    tp.ServerAddGold(tp.RespecCost + 10);
                    bool ground = tp.ServerRespecEdge(0) && tp.EdgeAt(0) == Progression.Edge.None && tp.EdgeRespecced.Value;
                    tp.EdgeBits.Value = (int)Progression.Edge.Momentum;
                    bool onceOnly = !tp.ServerRespecEdge(0);
                    tp.EdgeBits.Value = edges0;
                    tp.EdgeRespecced.Value = respec0;
                    tp.ServerAddGold(gold0 - tp.Gold.Value);
                    Log("path triads", "third paths named " + names + (knight ? ", bulwark shockwave " + bulwark : "") + ", survival incoming x" + inc.ToString("F2")
                        + "; edge ground out " + ground + ", once a run " + onceOnly,
                        names && bulwark && ground && onceOnly);
                }

                {
                    var vh = NetworkPlayer.Local.GetComponent<Health>();
                    var vp = NetworkPlayer.Local.GetComponent<PlayerProgress>();
                    PlayerLife.VitRegenInTests = true;
                    vh.ServerSetFraction(0.5f);
                    float vh0 = vh.Current.Value;
                    yield return new WaitForSeconds(3f);
                    float vh1 = vh.Current.Value;
                    PlayerLife.VitRegenInTests = false;
                    vh.ServerSetFraction(1f);
                    float want = PlayerLife.VitRegen(vp.Value(Core.StatType.VIT), vp.ClassId.Value);
                    bool order = PlayerLife.VitShare(Classes.ClassId.Knight) > PlayerLife.VitShare(Classes.ClassId.Rogue) && PlayerLife.VitShare(Classes.ClassId.Rogue) > PlayerLife.VitShare(Classes.ClassId.Mage)
                        && PlayerLife.VitShare(Classes.ClassId.Ranger) < 1f;
                    Log("vit regeneration", vp.ClassId.Value + " VIT " + vp.Value(Core.StatType.VIT) + ": " + want.ToString("F2") + " hp/s, healed " + (vh1 - vh0).ToString("F1") + " in 3 s, melee > ranged " + order,
                        vh1 > vh0 && vh1 - vh0 <= want * 3.5f + 1f && order);
                }

                {
                    int bad = 0;
                    for (int seed = 0; seed < 60; seed++)
                        for (int slot = 0; slot < Progression.Edges.Slots; slot++)
                        {
                            var offer = Progression.Edges.Offer(seed, (ulong)(seed % 4), slot, 0);
                            if (!offer.Any(Progression.Edges.IsBlade) || !offer.Any(Progression.Edges.IsGuard) || offer.Distinct().Count() != offer.Length) bad++;
                        }
                    var armours = Gear.RollableOf(GearSlot.Armor);
                    bool tradeoffs = armours.Contains(GearId.BulwarkPlate) && armours.Contains(GearId.BerserkersHarness) && Gear.RollableOf(GearSlot.Charm).Contains(GearId.GlassHeart)
                        && Gear.StatValue(new GearItem(GearId.BulwarkPlate, 0, 0), Core.StatType.SPD) < 0f && Gear.StatValue(new GearItem(GearId.GlassHeart, 0, 0), Core.StatType.HP) < 0f;
                    bool drills = Shop.Drills.Any(d => d.Name == "Roadwork" && d.Stat == Core.StatType.VIT) && Shop.Drills.Any(d => d.Name == "Hardening");
                    Log("build choices", "edge offers without a blade and a guard: " + bad + " of " + (60 * Progression.Edges.Slots) + ", trade-off gear " + tradeoffs + ", Roadwork/Hardening drills " + drills
                        + ", cleric cooldowns " + ClericKit.ConsecrateCooldown + "/" + ClericKit.AegisCooldown + " s, rogue ult x" + Ultimates.RogueChargeScale,
                        bad == 0 && tradeoffs && drills && ClericKit.ConsecrateCooldown <= 10f && Ultimates.RogueChargeScale > 1f);
                }

                {
                    var wsMe = NetworkPlayer.Local;
                    var wsHud = wsMe.GetComponent<UI.GameHud>();
                    var wsMotor = wsMe.GetComponent<FirstPersonMotor>();
                    var wsP = wsMe.GetComponent<PlayerProgress>();
                    Vector3 wsPos0 = wsMe.transform.position; Quaternion wsRot0 = wsMe.transform.rotation;
                    int aimedRight = 0;
                    var wrong = new System.Collections.Generic.List<string>();
                    foreach (var st in CampStations.All)
                    {
                        var eye = st.Stand + Vector3.up * 1.6f;
                        var got = CampStations.Aimed(eye, (st.Center - eye).normalized, out _);
                        if (got == st) aimedRight++; else wrong.Add(st.Noun + " -> " + (got != null ? got.Noun : "nothing"));
                    }
                    var anvilSt = CampStations.Get(CampStations.Job.Anvil);
                    var eyeA = anvilSt.Stand + Vector3.up * 1.6f;
                    bool faceFree = CampStations.Aimed(eyeA, (Lobby.HobbSpot + Vector3.up * 1.62f - eyeA).normalized, out _) == null;

                    var hearthSt = CampStations.Get(CampStations.Job.Hearth);
                    wsMotor.Teleport(hearthSt.Stand + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(hearthSt.Center - hearthSt.Stand)));
                    yield return new WaitForSeconds(0.3f);
                    float fromAnvil = Vector3.Distance(Flat3(wsMe.transform.position), Flat3(Lobby.AnvilSpot));
                    wsP.ServerStow(new GearItem(GearId.ThornhideJerkin, 0, 0));
                    int e0 = wsP.Embers.Value, bag0 = wsP.BagCount;
                    wsP.BagScrapRpc(0);
                    yield return new WaitForSeconds(0.3f);
                    bool melted = wsP.Embers.Value > e0 && wsP.BagCount == bag0 - 1;
                    wsHud.DebugUseStation(CampStations.Job.Hearth);
                    bool hearthTab = wsHud.DebugForgeOpen && wsHud.DebugForgeTab == 2;
                    wsHud.DebugCloseMenus();

                    var grindSt = CampStations.Get(CampStations.Job.Grindstone);
                    wsMotor.Teleport(grindSt.Stand + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(grindSt.Center - grindSt.Stand)));
                    yield return new WaitForSeconds(0.3f);
                    wsHud.DebugUseStation(CampStations.Job.Grindstone);
                    bool grindTab = wsHud.DebugForgeOpen && wsHud.DebugForgeTab == 1;
                    wsHud.DebugCloseMenus();
                    wsHud.DebugUseStation(CampStations.Job.Anvil);
                    bool anvilTab = wsHud.DebugForgeOpen && wsHud.DebugForgeTab == 0;
                    wsHud.DebugCloseMenus();
                    bool farOff = Anvil.Near(Lobby.MerchantSpot + Vector3.right * 2f) == null && Anvil.Near(Lobby.RunewrightSpot) == null;
                    Log("workstations", "aimed right " + aimedRight + "/" + CampStations.All.Length + (wrong.Count > 0 ? " (" + string.Join(", ", wrong) + ")" : "") +
                        ", Hobb's face clear " + faceFree + "; at the forge (" + fromAnvil.ToString("F1") + " m from the anvil) melted " + melted + " (+" + (wsP.Embers.Value - e0) + "), page " + hearthTab +
                        "; grindstone page " + grindTab + "; anvil page " + anvilTab + "; no smithy far off " + farOff,
                        aimedRight == CampStations.All.Length && faceFree && fromAnvil > Anvil.UseRange && melted && hearthTab && grindTab && anvilTab && farOff);
                    wsMotor.Teleport(wsPos0 + Vector3.up * 0.05f, wsRot0);
                    yield return new WaitForSeconds(0.2f);
                }

                var me = NetworkPlayer.Local;
                var progressMe = me.GetComponent<PlayerProgress>();
                progressMe.ClassId.Value = Classes.ClassId.Mage;
                yield return new WaitForSeconds(0.5f);
                Log("class switch", progressMe.Class.Name + ", max hp " + me.GetComponent<Health>().Max.Value + ", rig " + me.Rig.name,
                    progressMe.Class.Name == "Mage" && me.Rig.name == "MageVisual" && me.ActiveKit is MageKit);

                var dummy = FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None)[0].GetComponent<Health>();
                var mage = me.GetComponent<MageKit>();

                me.GetComponent<FirstPersonMotor>().Teleport(dummy.transform.position + Vector3.right * 5f, Quaternion.LookRotation(Vector3.left));
                yield return new WaitForSeconds(0.2f);
                var from = me.transform.position + Vector3.up * 1.6f;
                mage.ServerBolt(from, dummy.Center - from, true);
                yield return new WaitForSeconds(0.6f);
                Log("frostbolt chills", "chilled " + dummy.Chilled.Value, dummy.Chilled.Value);
                float before = dummy.Current.Value;
                mage.ServerBolt(from, dummy.Center - from, false);
                yield return new WaitForSeconds(0.5f);

                progressMe.ServerAddRelic(Relic.ThunderSigil);
                progressMe.ServerAddRelic(Relic.VampiricFang);
                var meHp = me.GetComponent<Health>();
                meHp.ServerSetFraction(0.5f);
                float hpBefore = meHp.Current.Value;
                dummy.ServerSetFraction(1f);
                float dummyBefore = dummy.Current.Value;
                for (int i = 0; i < 6; i++) dummy.ServerDamage(10f, me.transform.position, me.NetworkObjectId);
                float dealt = dummyBefore - dummy.Current.Value;
                Log("relics", "6 hits of 10 dealt " + dealt.ToString("F0") + " (lightning adds more), hp " + hpBefore.ToString("F0") + " -> " + meHp.Current.Value.ToString("F0"),
                    dealt > 60f && meHp.Current.Value > hpBefore && progressMe.RelicCount == 2);
                meHp.ServerSetFraction(1f);

                Log("firebolt shatters", "chill consumed " + !dummy.Chilled.Value + ", dealt " + (before - dummy.Current.Value).ToString("F0"),
                    !dummy.Chilled.Value && before - dummy.Current.Value > MageKit.FireboltDamage);

                var dummiesAll = FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None).Select(d => d.GetComponent<Health>()).OrderBy(d => d.transform.position.z).ToArray();
                if (dummiesAll.Length >= 2)
                {
                    foreach (var d in dummiesAll) { d.ServerConsumeChill(); d.ServerSetFraction(1f); }
                    progressMe.WeaponPath.Value = 2;
                    var near = dummiesAll[0].transform.position;

                    var farHome = dummiesAll[1].transform.position;
                    dummiesAll[1].transform.position = near + Vector3.right * 3f;
                    Physics.SyncTransforms();
                    me.GetComponent<FirstPersonMotor>().Teleport(near + Vector3.back * 5f, Quaternion.LookRotation(Vector3.forward));
                    yield return new WaitForSeconds(0.2f);
                    var cfrom = me.transform.position + Vector3.up * 1.6f;
                    float h0 = dummiesAll[0].Current.Value, h1 = dummiesAll[1].Current.Value;
                    mage.ServerBolt(cfrom, dummiesAll[0].Center - cfrom, false);
                    yield return new WaitForSeconds(0.2f);
                    bool forked = dummiesAll[0].Current.Value < h0 && dummiesAll[1].Current.Value < h1;
                    float gap = Vector3.Distance(dummiesAll[0].transform.position, dummiesAll[1].transform.position);
                    dummiesAll[1].transform.position = farHome;
                    Physics.SyncTransforms();
                    progressMe.WeaponPath.Value = 1;
                    dummiesAll[0].ServerSetFraction(1f);
                    float h2 = dummiesAll[0].Current.Value;
                    yield return new WaitForSeconds(0.3f);
                    mage.ServerFlame(me.transform.position + Vector3.up * 1.6f, (dummiesAll[0].Center - (me.transform.position + Vector3.up * 1.6f)).normalized);
                    yield return new WaitForSeconds(0.1f);
                    bool flamed = dummiesAll[0].Current.Value < h2 && dummiesAll[0].Scorched.Value;
                    Log("mage paths", "stormcaller forked " + forked + " (dummies " + gap.ToString("F1") + " m apart), inferno scorched " + flamed,
                        forked && flamed);
                    progressMe.WeaponPath.Value = 0;
                }

                me.GetComponent<FirstPersonMotor>().Teleport(dummy.transform.position + Vector3.right * 4f, Quaternion.LookRotation(Vector3.left));
                yield return new WaitForSeconds(0.2f);
                dummy.ServerSetFraction(1f);
                float waveBefore = dummy.Current.Value;
                mage.ServerWave(Vector3.left);
                yield return new WaitForSeconds(MageKit.WaveSeconds + 0.3f);
                float waveDealt = waveBefore - dummy.Current.Value;
                Log("tidal wave", "dealt " + waveDealt.ToString("F0") + " (one hit, dry: " + !mage.WaveWet + ")", waveDealt > 0f && waveDealt < MageKit.WaveDamage * 3f && !mage.WaveWet);

                progressMe.ClassId.Value = Classes.ClassId.Cleric;
                yield return new WaitForSeconds(0.5f);
                var cleric = me.GetComponent<ClericKit>();
                var hpCleric = me.GetComponent<Health>();
                hpCleric.ServerSetFraction(1f);
                cleric.ServerAegis();
                float shield = hpCleric.Shield.Value, beforeHit = hpCleric.Current.Value;
                hpCleric.ServerDamage(30f, me.transform.position + me.transform.forward);
                Log("cleric aegis", "shield " + shield.ToString("F0") + ", hp " + beforeHit.ToString("F0") + " -> " + hpCleric.Current.Value.ToString("F0") + ", shield left " + hpCleric.Shield.Value.ToString("F0"),
                    shield > 0f && Mathf.Approximately(hpCleric.Current.Value, beforeHit) && hpCleric.Shield.Value < shield);

                dummy.ServerSetFraction(1f);
                me.GetComponent<FirstPersonMotor>().Teleport(dummy.transform.position + Vector3.right * 1.5f, me.transform.rotation);
                yield return new WaitForSeconds(0.2f);
                float dummyFull = dummy.Current.Value;
                cleric.ServerConsecrate();
                yield return new WaitForSeconds(1.6f);
                Log("cleric consecrate", "dummy " + dummyFull.ToString("F0") + " -> " + dummy.Current.Value.ToString("F0"), dummy.Current.Value < dummyFull);

                progressMe.ClassId.Value = Classes.ClassId.Rogue;
                yield return new WaitForSeconds(0.5f);
                var rogue = me.GetComponent<RogueKit>();
                dummy.ServerSetFraction(1f);
                var behind = dummy.transform.position - dummy.transform.forward * 1.4f;
                me.GetComponent<FirstPersonMotor>().Teleport(behind, Quaternion.LookRotation(dummy.transform.forward));
                yield return new WaitForSeconds(0.2f);
                rogue.ServerSmoke();
                bool wasHidden = me.GetComponent<PlayerLife>().Hidden.Value;
                float dBefore = dummy.Current.Value;
                rogue.ServerStab(me.transform.position + Vector3.up * 1.5f, dummy.transform.forward);
                float opener = dBefore - dummy.Current.Value;
                Log("rogue ambush", "hidden " + wasHidden + " -> " + me.GetComponent<PlayerLife>().Hidden.Value + ", opener stab dealt " + opener.ToString("F0") + " (plain ~13)",
                    wasHidden && !me.GetComponent<PlayerLife>().Hidden.Value && opener > 30f);

                {
                    dummy.ServerSetFraction(1f);
                    var faceOn = dummy.transform.position + dummy.transform.forward * 1.3f;
                    me.GetComponent<FirstPersonMotor>().Teleport(faceOn, Quaternion.LookRotation(-dummy.transform.forward));
                    yield return new WaitForSeconds(0.3f);
                    bool frontPlain = !rogue.Exposed(dummy);
                    float f0 = dummy.Current.Value;
                    rogue.ServerStab(me.transform.position + Vector3.up * 1.5f, -dummy.transform.forward);
                    float plainStab = f0 - dummy.Current.Value;
                    yield return new WaitForSeconds(0.3f);
                    rogue.ServerStepArrived(dummy, me.transform.position);
                    bool windowOpen = rogue.Exposed(dummy);
                    float f1 = dummy.Current.Value;
                    rogue.ServerStab(me.transform.position + Vector3.up * 1.5f, -dummy.transform.forward);
                    float windowStab = f1 - dummy.Current.Value;
                    yield return new WaitForSeconds(RogueKit.AmbushWindow + 0.2f);
                    bool windowShut = !rogue.Exposed(dummy);
                    Log("rogue step window", "front plain " + frontPlain + " (" + plainStab.ToString("F0") + "), after a step ambush " + windowOpen + " (" + windowStab.ToString("F0") + "), shut after " + RogueKit.AmbushWindow + " s " + windowShut,
                        frontPlain && windowOpen && windowShut && windowStab > plainStab * 1.3f);
                }

                {
                    byte path0 = progressMe.WeaponPath.Value; int lvl0 = progressMe.WeaponLevel.Value;
                    progressMe.WeaponLevel.Value = 2; progressMe.WeaponPath.Value = 2;
                    dummy.ServerSetFraction(1f);
                    var front = dummy.transform.position + dummy.transform.forward * 1.3f;
                    me.GetComponent<FirstPersonMotor>().Teleport(front, Quaternion.LookRotation(-dummy.transform.forward));
                    yield return new WaitForSeconds(0.3f);
                    int fl0 = rogue.Flourishes;
                    var stabs = new System.Collections.Generic.List<float>();
                    for (int i = 0; i < RogueKit.FlourishEvery; i++)
                    {
                        float b = dummy.Current.Value;
                        rogue.ServerStab(me.transform.position + Vector3.up * 1.5f, -dummy.transform.forward);
                        stabs.Add(b - dummy.Current.Value);
                        yield return new WaitForSeconds(0.3f);
                    }
                    bool flourished = rogue.Flourishes == fl0 + 1 && stabs[stabs.Count - 1] > stabs[0] * 2f;
                    progressMe.WeaponPath.Value = path0; progressMe.WeaponLevel.Value = lvl0;

                    var start = me.transform.position;
                    me.GetComponent<FirstPersonMotor>().Teleport(start, Quaternion.LookRotation(dummy.transform.forward));
                    yield return new WaitForSeconds(0.2f);
                    start = me.transform.position;
                    bool dashed = rogue.DebugDash();
                    float moved = Vector3.Distance(Flat3(start), Flat3(me.transform.position));
                    Log("rogue duelist and dash", "stabs " + string.Join(", ", stabs.Select(x => x.ToString("F0"))) + ", flourish " + flourished + "; dash " + dashed + " moved " + moved.ToString("F1") + " m",
                        flourished && dashed && moved > 1.5f && moved <= RogueKit.DashRange + 0.6f);
                }

                progressMe.ClassId.Value = Classes.ClassId.Ranger;
                yield return new WaitForSeconds(0.5f);
                var ranger = me.GetComponent<RangerKit>();
                dummy.ServerSetFraction(1f);
                me.GetComponent<FirstPersonMotor>().Teleport(dummy.transform.position + Vector3.right * 6f, Quaternion.LookRotation(Vector3.left));
                yield return new WaitForSeconds(0.2f);
                for (int i = 0; i < 3; i++)
                {
                    var o = me.transform.position + Vector3.up * 1.6f;
                    ranger.ServerShoot(o, dummy.Center - o, 1f);
                    yield return new WaitForSeconds(0.4f);
                }
                Log("ranger mark", "marked " + dummy.Marked.Value + ", dummy " + dummy.Current.Value.ToString("F0") + " / " + dummy.Max.Value.ToString("F0"), dummy.Marked.Value);

                {
                    float focus = ranger.Mana;
                    dummy.ServerSetFraction(1f);
                    var o = me.transform.position + Vector3.up * 1.6f;
                    float deHp0 = dummy.Current.Value;
                    ranger.ServerShoot(o, dummy.Center - o, 1f);
                    yield return new WaitForSeconds(0.5f);
                    float plain = deHp0 - dummy.Current.Value;
                    dummy.ServerSetFraction(1f);
                    deHp0 = dummy.Current.Value;
                    ranger.ServerShoot(o, dummy.Center - o, 1f, true);
                    yield return new WaitForSeconds(0.5f);
                    float dead = deHp0 - dummy.Current.Value;
                    Log("ranger deadeye", "focus after three hits " + focus.ToString("F0") + ", full draw " + plain.ToString("F0") + ", deadeye " + dead.ToString("F0"),
                        focus > 10f && plain > 0f && dead > plain * 1.4f);
                }

                dummy.ServerSetFraction(1f);
                {
                    var o = me.transform.position + Vector3.up * 1.6f;
                    ranger.ServerSnareShot(o, dummy.Center - o);
                    for (float t = 0f; t < 1.5f && ranger.LastSnareCaught < 0; t += 0.1f) yield return new WaitForSeconds(0.1f);
                    float snaredBy = ranger.Snared(dummy);
                    Log("ranger snare", "caught " + ranger.LastSnareCaught + ", snared x" + snaredBy.ToString("F2") + ", dummy " + dummy.Current.Value.ToString("F0") + " / " + dummy.Max.Value.ToString("F0"),
                        ranger.LastSnareCaught >= 1 && snaredBy > 1.2f && dummy.Current.Value < dummy.Max.Value);
                }

                {
                    var weaponFails = new System.Collections.Generic.List<string>();
                    var classBefore = progressMe.ClassId.Value;
                    for (int wi = 0; wi < Classes.Weapons.AlternateCount; wi++)
                    {
                        var wd = Classes.Weapons.AlternateAt(wi);
                        progressMe.ClassId.Value = wd.Class;
                        progressMe.ServerResetWeapons();
                        progressMe.ServerGiveWeapon(Classes.Weapons.Pack(wd.Id, 0));
                        progressMe.ServerEquip(1);
                        dummy.ServerSetFraction(1f);
                        me.GetComponent<FirstPersonMotor>().Teleport(dummy.transform.position + Vector3.right * 2.2f, Quaternion.LookRotation(Vector3.left));
                        yield return new WaitForSeconds(1f);
                        var wo = me.transform.position + Vector3.up * 1.6f;
                        float weaponHp = dummy.Current.Value;
                        bool fired = progressMe.ServerAltFire(wo, dummy.Center - wo);
                        yield return new WaitForSeconds(0.7f);
                        if (!fired || dummy.Current.Value >= weaponHp) weaponFails.Add(wd.Name);
                    }
                    progressMe.ServerResetWeapons();
                    progressMe.ClassId.Value = classBefore;
                    yield return new WaitForSeconds(0.3f);
                    Log("weapon attacks", Classes.Weapons.AlternateCount + " found weapons fired, failed: " + (weaponFails.Count == 0 ? "none" : string.Join(", ", weaponFails)), weaponFails.Count == 0);
                }

                {
                    var armsNp = me.GetComponent<NetworkPlayer>();
                    var armsRoot = armsNp.ViewModelRoot;
                    var armParts = armsRoot != null ? armsRoot.GetComponentsInChildren<Transform>() : new Transform[0];
                    var restRots = armParts.Select(t => t.localRotation).ToArray();
                    foreach (var act in new[] { Art.RigAction.Leap, Art.RigAction.Point, Art.RigAction.Draw, Art.RigAction.Leap })
                    {
                        armsNp.Act(act, 0.5f);
                        yield return new WaitForSeconds(0.65f);
                    }
                    yield return new WaitForSeconds(0.4f);
                    float worst = 0f;
                    string worstName = "";
                    for (int ai = 0; ai < armParts.Length; ai++)
                    {
                        if (armParts[ai] == null) continue;
                        float drift = Quaternion.Angle(restRots[ai], armParts[ai].localRotation);
                        if (drift > worst) { worst = drift; worstName = armParts[ai].name; }
                    }
                    Log("bow arms settle", armParts.Length + " parts, worst drift " + worst.ToString("F1") + " deg" + (worstName != "" ? " (" + worstName + ")" : ""), armParts.Length > 0 && worst < 2f);
                }

                progressMe.ClassId.Value = Classes.ClassId.Flagellant;
                yield return new WaitForSeconds(0.5f);
                {
                    var flag = me.GetComponent<FlagellantKit>();
                    var fh = me.GetComponent<Health>();
                    dummy.ServerSetFraction(1f);
                    me.GetComponent<FirstPersonMotor>().Teleport(dummy.transform.position + Vector3.right * 1.6f, Quaternion.LookRotation(Vector3.left));
                    yield return new WaitForSeconds(0.2f);
                    fh.ServerSetFraction(0.5f);
                    float hp0 = fh.Current.Value, d0 = dummy.Current.Value;
                    for (int i = 0; i < 3; i++)
                    {
                        flag.ServerSwing(me.transform.position + Vector3.up * 1.5f, dummy.Center - (me.transform.position + Vector3.up * 1.5f), 1f);
                        yield return new WaitForSeconds(0.1f);
                    }
                    float fervor = flag.Mana.Value;
                    bool healed = fh.Current.Value > hp0, hurt = dummy.Current.Value < d0;
                    fh.ServerSetFraction(1f);
                    flag.ServerScourge();
                    yield return new WaitForSeconds(0.1f);
                    bool paid = fh.Fraction < 0.95f, zeal = flag.Zealous;
                    float d1 = dummy.Current.Value;
                    flag.ServerLeapCrash(dummy.transform.position);
                    yield return new WaitForSeconds(0.1f);
                    Log("flagellant", "swings hurt " + hurt + ", penance healed " + healed + ", fervor " + fervor.ToString("F0") + ", scourge paid " + paid + " zeal " + zeal + ", leap dealt " + (d1 - dummy.Current.Value).ToString("F0") + " fervor now " + flag.Mana.Value.ToString("F0"),
                        hurt && healed && fervor > 0f && paid && zeal && dummy.Current.Value < d1 && flag.Mana.Value < 1f);
                    bool chained = flag.ServerChain(dummy);
                    Log("flagellant chains", "chain landed " + chained, chained);
                    fh.ServerSetFraction(1f);
                }

                progressMe.ClassId.Value = Classes.ClassId.PlagueDoctor;
                yield return new WaitForSeconds(0.5f);
                {
                    var pd = me.GetComponent<PlagueDoctorKit>();
                    var ph = me.GetComponent<Health>();
                    var pdb = me.GetComponent<PlayerDebuffs>();
                    dummy.ServerSetFraction(1f);
                    float d0 = dummy.Current.Value;
                    pd.ServerSplash(dummy.transform.position);
                    bool blighted = dummy.Blighted.Value;
                    yield return new WaitForSeconds(1.2f);
                    bool rotting = dummy.Current.Value < d0;
                    ph.ServerSetFraction(0.5f);
                    float h0 = ph.Current.Value;
                    int healedN = pd.ServerExpunge(me.transform.position, out _);
                    bool tonic = ph.Current.Value > h0;
                    pdb.ServerPoison(6f, 4f);
                    bool poisoned = pdb.Poisoned;
                    int masked = pd.ServerMask();
                    pdb.ServerPoison(6f, 4f);
                    Log("plague doctor", "vial blighted " + blighted + " rotting " + rotting + ", tonic healed " + healedN + " (" + tonic + "), poisoned " + poisoned + " -> mask cleansed " + !pdb.Poisoned + ", warded " + pdb.Warded,
                        blighted && rotting && tonic && poisoned && masked > 0 && !pdb.Poisoned && pdb.Warded);
                    pd.ServerMiasma(dummy.transform.position);
                    yield return new WaitForSeconds(0.7f);
                    Log("plague miasma", "dummy blighted in the cloud " + dummy.Blighted.Value, dummy.Blighted.Value);
                    ph.ServerSetFraction(1f);
                }

                progressMe.ClassId.Value = Classes.ClassId.Knight;
                yield return new WaitForSeconds(0.4f);
                float turnkeyBase = Classes.Combos.ServerMultiplier(dummy, progressMe);
                GaolerKit.MarkChained(dummy, 2f);
                float turnkeyChained = Classes.Combos.ServerMultiplier(dummy, progressMe);
                Log("gaoler turnkey", "ally multiplier " + turnkeyBase.ToString("F2") + " -> chained " + turnkeyChained.ToString("F2"), turnkeyChained >= turnkeyBase * 1.19f);

                progressMe.ClassId.Value = Classes.ClassId.Gaoler;
                yield return new WaitForSeconds(0.5f);
                {
                    var gk = me.GetComponent<GaolerKit>();
                    var geye = me.transform.position + Vector3.up * 1.5f;
                    float lashBefore = dummy.Current.Value;
                    gk.ServerLash(geye, dummy.Center - geye, 1f);
                    Log("gaoler lash", "dummy lost " + (lashBefore - dummy.Current.Value).ToString("F0"), dummy.Current.Value < lashBefore);

                    progressMe.ServerResetWeapons();
                    progressMe.ServerGiveWeapon(Classes.Weapons.Pack(Classes.Weapons.HeirloomId(Classes.ClassId.Gaoler), 0));
                    progressMe.ServerEquip(1);
                    yield return new WaitForSeconds(1.2f);
                    float grapBefore = dummy.Current.Value;
                    gk.ServerLash(geye, dummy.Center - geye, 1f);
                    bool grapnelDrawn = progressMe.HeirloomDrawn;
                    progressMe.ServerResetWeapons();
                    Log("gaoler grapnel", "drawn " + grapnelDrawn + ", dummy lost " + (grapBefore - dummy.Current.Value).ToString("F0"), grapnelDrawn && dummy.Current.Value < grapBefore);
                    yield return new WaitForSeconds(0.8f);

                    float hookBefore = dummy.Current.Value;
                    bool hooked = gk.ServerHook(dummy);
                    Log("gaoler hook", "hooked " + hooked + ", dealt " + (hookBefore - dummy.Current.Value).ToString("F0") + ", chained " + GaolerKit.IsChained(dummy), hooked && dummy.Current.Value < hookBefore && GaolerKit.IsChained(dummy));

                    var gdd = DungeonDirector.Instance;
                    var ga = gdd.ServerDebugSpawn("skeleton", me.transform.position + Vector3.right * 3f, false);
                    var gb = gdd.ServerDebugSpawn("skeleton", me.transform.position + Vector3.right * 4.2f, false);
                    var gc = gdd.ServerDebugSpawn("skeleton", me.transform.position + Vector3.right * 14f, false);
                    if (ga != null && gb != null && gc != null)
                    {
                        foreach (var g in new[] { ga, gb, gc }) { g.GetComponent<Health>().ServerSetMax(50000f, refill: true); g.ServerStun(60f); }
                        var ha = ga.GetComponent<Health>();
                        var hb = gb.GetComponent<Health>();
                        var hc = gc.GetComponent<Health>();
                        bool shackled = gk.ServerShackle(ha);
                        float shareBefore = hb.Current.Value;
                        ha.Tag("smoke").ServerDamage(100f, ha.transform.position, me.NetworkObjectId);
                        Log("gaoler shackle", "shackled " + shackled + ", partner shared " + (shareBefore - hb.Current.Value).ToString("F0") + ", both chained " + (GaolerKit.IsChained(ha) && GaolerKit.IsChained(hb)),
                            shackled && hb.Current.Value < shareBefore && GaolerKit.IsChained(ha) && GaolerKit.IsChained(hb));

                        gk.ServerGallows(hc.transform.position);
                        Log("gaoler gallows", "far foe chained " + GaolerKit.IsChained(hc), GaolerKit.IsChained(hc));

                        float pitBefore = hc.Current.Value;
                        var pitRig = hc.GetComponentInChildren<Deepbound.Art.HumanoidRig>();
                        float pitRigY = pitRig != null ? pitRig.transform.position.y : 0f;
                        gk.ServerOubliette(hc.transform.position);
                        yield return new WaitForSeconds(GaolerKit.OublietteDelay + 0.5f);
                        Log("gaoler oubliette", "pit dealt " + (pitBefore - hc.Current.Value).ToString("F0"), hc.Current.Value < pitBefore);
                        Log("gaoler pit drop", pitRig != null ? "rig sank " + (pitRigY - pitRig.transform.position.y).ToString("F2") : "foe gone", pitRig == null || pitRig.transform.position.y < pitRigY - 0.5f);
                        foreach (var g in new[] { ga, gb, gc }) if (g != null && g.IsSpawned) g.NetworkObject.Despawn();
                    }
                    else
                    {
                        Log("gaoler shackle", "foes did not spawn", false);
                        Log("gaoler gallows", "foes did not spawn", false);
                        Log("gaoler oubliette", "foes did not spawn", false);
                        Log("gaoler pit drop", "foes did not spawn", false);
                    }
                    me.GetComponent<Health>().ServerSetFraction(1f);
                }

                {
                    var botPad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
                    var botKeys = UnityEngine.InputSystem.Keyboard.current == null ? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>() : null;
                    botPad.MakeCurrent();
                    bool hadLock = Cursor.lockState == CursorLockMode.Locked;
                    Cursor.lockState = CursorLockMode.None;
                    FirstPersonMotor.BotControl = true;
                    var padMotor = me.GetComponent<FirstPersonMotor>();
                    var views = new System.Collections.Generic.List<AbilityView>();
                    foreach (Classes.ClassId id in System.Enum.GetValues(typeof(Classes.ClassId)))
                    {
                        progressMe.ClassId.Value = id;
                        yield return new WaitForSeconds(0.5f);
                        var kit = me.GetComponents<IClassKit>().First(k => k.Class == id);
                        kit.RestoreResource(1f);
                        me.GetComponent<Health>().ServerSetFraction(1f);
                        dummy.ServerSetFraction(1f);
                        bool melee = id == Classes.ClassId.Knight || id == Classes.ClassId.Rogue || id == Classes.ClassId.Flagellant;
                        void Stand()
                        {
                            var at = dummy.transform.position + Vector3.back * ((melee ? 1.7f : 6f) + dummy.BodyRadius);
                            at.y = me.transform.position.y;
                            padMotor.Teleport(at, Quaternion.LookRotation(Vector3.forward));
                            var eye = at + Vector3.up * 1.6f;
                            padMotor.SetPitch(Mathf.Atan2(eye.y - dummy.Center.y, Vector3.Distance(new Vector3(eye.x, 0f, eye.z), new Vector3(dummy.Center.x, 0f, dummy.Center.z))) * Mathf.Rad2Deg);
                        }
                        Stand();
                        yield return new WaitForSeconds(0.2f);
                        float padStart = dummy.Current.Value;
                        UnityEngine.InputSystem.InputSystem.QueueStateEvent(botPad, new UnityEngine.InputSystem.LowLevel.GamepadState { rightTrigger = 1f });
                        yield return new WaitForSeconds(1f);
                        UnityEngine.InputSystem.InputSystem.QueueStateEvent(botPad, new UnityEngine.InputSystem.LowLevel.GamepadState());
                        yield return new WaitForSeconds(0.9f);
                        float attacked = padStart - dummy.Current.Value;
                        var went = new System.Collections.Generic.HashSet<string>();
                        foreach (var button in new[] { UnityEngine.InputSystem.LowLevel.GamepadButton.LeftShoulder, UnityEngine.InputSystem.LowLevel.GamepadButton.RightShoulder })
                        {
                            kit.RestoreResource(1f);
                            Stand();
                            yield return new WaitForSeconds(0.25f);
                            UnityEngine.InputSystem.InputSystem.QueueStateEvent(botPad, new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(button));
                            yield return new WaitForSeconds(0.1f);
                            UnityEngine.InputSystem.InputSystem.QueueStateEvent(botPad, new UnityEngine.InputSystem.LowLevel.GamepadState());
                            yield return new WaitForSeconds(0.15f);
                            views.Clear();
                            kit.FillAbilities(views);
                            foreach (var v in views) if (v.Remaining > 0.05f && (v.Key == "Q" || v.Key == "E")) went.Add(v.Key);
                        }
                        Log("pad " + id, "attack dealt " + attacked.ToString("F0") + ", abilities gone off: " + string.Join("+", went.OrderBy(k => k)) + ", hands free " + me.GetComponent<PlayerLife>().CanAct + ", ready " + padMotor.ActionsReady,
                            attacked > 0f && went.Count == 2);

                        yield return new WaitForSeconds(0.5f);
                    }
                    FirstPersonMotor.BotControl = false;
                    Cursor.lockState = hadLock ? CursorLockMode.Locked : CursorLockMode.None;
                    UnityEngine.InputSystem.InputSystem.RemoveDevice(botPad);
                    if (botKeys != null) UnityEngine.InputSystem.InputSystem.RemoveDevice(botKeys);
                    me.GetComponent<Health>().Shield.Value = 0f;
                    me.GetComponent<Health>().ServerSetFraction(1f);
                }

                {
                    FirstPersonMotor.BotControl = true;
                    foreach (Classes.ClassId id in System.Enum.GetValues(typeof(Classes.ClassId)))
                    {
                        progressMe.ClassId.Value = id;
                        yield return new WaitForSeconds(0.5f);
                        var kit = me.GetComponents<IClassKit>().First(k => k.Class == id);
                        kit.ShaveCooldowns(120f);
                        kit.RestoreResource(1f);
                        dummy.ServerSetFraction(1f);
                        bool melee = id == Classes.ClassId.Knight || id == Classes.ClassId.Rogue || id == Classes.ClassId.Flagellant;
                        var at = dummy.transform.position + Vector3.back * ((melee ? 1.7f : 6f) + dummy.BodyRadius);
                        at.y = me.transform.position.y;
                        var bm = me.GetComponent<FirstPersonMotor>();
                        bm.Teleport(at, Quaternion.LookRotation(Vector3.forward));
                        var eye = at + Vector3.up * 1.6f;
                        bm.SetPitch(Mathf.Atan2(eye.y - dummy.Center.y, Vector3.Distance(new Vector3(eye.x, 0f, eye.z), new Vector3(dummy.Center.x, 0f, dummy.Center.z))) * Mathf.Rad2Deg);
                        yield return new WaitForSeconds(0.3f);
                        float b0 = dummy.Current.Value;
                        UI.Binds.BotSetPrimary(true);
                        yield return new WaitForSeconds(1f);
                        UI.Binds.BotSetPrimary(false);
                        yield return new WaitForSeconds(0.9f);
                        float hit = b0 - dummy.Current.Value;
                        kit.RestoreResource(1f);
                        UI.Binds.BotPress(UI.Bind.AbilityE);
                        yield return new WaitForSeconds(0.25f);
                        var botViews = new System.Collections.Generic.List<AbilityView>();
                        kit.FillAbilities(botViews);
                        bool went = botViews.Any(v => v.Key == "E" && v.Remaining > 0.05f);
                        Log("bot hands " + id, "attack dealt " + hit.ToString("F0") + ", E went off " + went, hit > 0f && went);
                        yield return new WaitForSeconds(0.4f);
                    }
                    FirstPersonMotor.BotControl = false;
                    me.GetComponent<Health>().Shield.Value = 0f;
                    me.GetComponent<Health>().ServerSetFraction(1f);
                }

                {
                    bool fits = true, grows = true;
                    float last = 0f;
                    foreach (float sh in new[] { 600f, 720f, 768f, 900f, 1080f, 1200f, 1440f, 1600f, 2160f, 4320f })
                    {
                        float f1 = UI.UiScale.For(sh, 1f);
                        if (f1 < last) grows = false;
                        last = f1;
                        foreach (float us in new[] { 0.75f, 0.9f, 1f, 1.15f, 1.3f, 1.5f })
                            if (sh / UI.UiScale.For(sh, us) < UI.UiScale.MinVirtualHeight - 0.5f) fits = false;
                    }
                    Log("ui space", "fits " + fits + ", grows with the window " + grows + ", virtual " + UI.UiScale.W.ToString("F0") + " x " + UI.UiScale.H.ToString("F0") + " at x" + UI.UiScale.Factor.ToString("F2") + " on " + Screen.width + " x " + Screen.height,
                        fits && grows && Mathf.Abs(UI.UiScale.W * UI.UiScale.Factor - Screen.width) < 1f && Mathf.Abs(UI.UiScale.H * UI.UiScale.Factor - Screen.height) < 1f);
                    float bottom = UI.Minimap.SmallBottom;
                    Log("minimap layout", "side " + UI.Minimap.SmallSize.ToString("F0") + ", what sits under it starts at " + bottom.ToString("F0"), !UI.Settings.ShowMinimap || bottom >= 18f + UI.Minimap.SmallSize);

                    var sizes = UI.Settings.Resolutions();
                    bool sorted = true;
                    for (int i = 1; i < sizes.Count; i++) if (sizes[i].y < sizes[i - 1].y || sizes[i] == sizes[i - 1]) sorted = false;
                    var chosen = UI.Settings.ChosenResolution;
                    Log("options lists", sizes.Count + " resolutions, sorted without repeats " + sorted + ", chosen " + chosen.w + " x " + chosen.h + " listed " + sizes.Contains(new Vector2Int(chosen.w, chosen.h)) + ", window mode " + UI.Settings.WindowMode,
                        sorted && (chosen.w <= 0 || sizes.Contains(new Vector2Int(chosen.w, chosen.h))) && UI.Settings.WindowMode >= 0 && UI.Settings.WindowMode < UI.Settings.WindowModeNames.Length && UI.Settings.FrameLimit < UI.Settings.FrameLimitNames.Length && UI.Settings.UiScaleIndex < UI.Settings.UiScaleNames.Length);
                }

                Log("trip wires", "low: walk trips " + DungeonDirector.TripsWire(false, 0f, false) + ", jump clears " + !DungeonDirector.TripsWire(false, 0.6f, false)
                    + "; high: standing trips " + DungeonDirector.TripsWire(true, 0f, false) + ", crouched clears " + !DungeonDirector.TripsWire(true, 0f, true) + ", crouch fits " + (Player.FirstPersonMotor.CrouchHeight < DungeonLayout.TripHighHeight),
                    DungeonDirector.TripsWire(false, 0f, false) && !DungeonDirector.TripsWire(false, 0.6f, false) && DungeonDirector.TripsWire(true, 0f, false) && !DungeonDirector.TripsWire(true, 0f, true) && Player.FirstPersonMotor.CrouchHeight < DungeonLayout.TripHighHeight);
                Log("wardrobe tabs", "every cosmetic kind has a tab and labels " + UI.Wardrobe.LabelsCoverEveryKind, UI.Wardrobe.LabelsCoverEveryKind);
                {
                    var lab = new GameObject("ModelLab").transform;
                    lab.position = new Vector3(0f, -2600f, 0f);
                    var broken = new System.Collections.Generic.List<string>();
                    int built = 0;
                    void Check(string name, System.Action<Transform> make)
                    {
                        var holder = new GameObject(name).transform;
                        holder.SetParent(lab, false);
                        try { make(holder); }
                        catch (System.Exception e) { broken.Add(name + ": " + e.Message); return; }
                        if (holder.GetComponentsInChildren<Renderer>(true).Length == 0) broken.Add(name + ": nothing built");
                        else built++;
                    }
                    for (int kit = 0; kit < DungeonBuilder.SetPieceKits; kit++)
                        for (int i = 0; i < DungeonBuilder.SetPiecesPerKit; i++)
                            Check(DungeonBuilder.SetPieceNames[kit][i], h =>
                            {
                                var b = new Art.MeshKit.Batcher();
                                DungeonBuilder.SetPiece(kit, i, b, h, h.position, Quaternion.identity, 6f, new System.Random(kit * 7 + i));
                                b.Build(h, "Piece", collide: false);
                            });
                    for (int kit = 0; kit < DungeonBuilder.SetPieceKits; kit++)
                        for (int i = 0; i < DungeonBuilder.WallPiecesPerKit; i++)
                            Check(DungeonBuilder.WallPieceNames[kit][i], h =>
                            {
                                var b = new Art.MeshKit.Batcher();
                                DungeonBuilder.WallPiece(kit, i, b, h, h.position, Quaternion.identity, 6f, new System.Random(kit * 11 + i));
                                b.Build(h, "Wall", collide: false);
                            });
                    for (int k = 1; k < Cosmetics.Pets.Length; k++)
                        Check(Cosmetics.Pets[k].Name, h => PetCompanion.Model((PetCompanion.Kind)k).SetParent(h, false));
                    var garbed = new[] { Art.CharacterArt.SkeletonKind.Warrior, Art.CharacterArt.SkeletonKind.Archer, Art.CharacterArt.SkeletonKind.Ghoul, Art.CharacterArt.SkeletonKind.Brute, Art.CharacterArt.SkeletonKind.Shieldbearer, Art.CharacterArt.SkeletonKind.Necromancer };
                    foreach (var kind in garbed)
                        for (int act = 1; act <= 4; act++)
                            Check(kind + " act " + act, h =>
                            {
                                Art.CharacterArt.SkeletonVariant = act * 3;
                                var rig = Art.CharacterArt.BuildSkeleton(h, kind);
                                Art.ActGarb.Dress(rig, kind, act, act * 3);
                                var parts = h.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Garb")).ToList();
                                if (parts.Count < 4) throw new System.Exception(parts.Count + " garb parts");
                                bool Held(Transform t) { for (var p = t; p != null; p = p.parent) if (p.name == "Grip" || p.name == "BowGrip" || p.name == "TowerShield") return true; return false; }
                                var regions = parts.Select(t => t.IsChildOf(rig.Head) ? "head" : Held(t) ? "held" : t.IsChildOf(rig.ArmL) || t.IsChildOf(rig.ArmR) ? "arms" : "body").Distinct().ToList();
                                if (regions.Count < 2) throw new System.Exception("garb only on " + string.Join("/", regions));
                                Art.MeshKit.MergeRig(rig);
                            });
                    Art.CharacterArt.SkeletonVariant = 0;
                    var classes = (Classes.ClassId[])System.Enum.GetValues(typeof(Classes.ClassId));
                    for (int t = 1; t <= Art.TrinketArt.Count; t++)
                        Check(Cosmetics.Trinkets[t].Name, h =>
                        {
                            var rig = NetworkPlayer.BuildBody(classes[t % classes.Length], h, Color.grey, 0, 0, 0, t);
                            var worn = rig.Torso.Find("Trinket");
                            var parts = worn != null ? worn.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
                            if (parts.Length < 3) throw new System.Exception(parts.Length + " parts");
                            foreach (var r in parts)
                            {
                                var off = r.bounds.center - h.position;
                                if (new Vector2(off.x, off.z).magnitude > 0.6f || off.y < 0.15f || off.y > 2.6f) throw new System.Exception(r.name + " floats at " + off.ToString("F2"));
                            }
                        });
                    int expected = DungeonBuilder.SetPieceKits * (DungeonBuilder.SetPiecesPerKit + DungeonBuilder.WallPiecesPerKit) + Cosmetics.Pets.Length - 1 + garbed.Length * 4 + Art.TrinketArt.Count;
                    bool listed = Cosmetics.Trinkets.Length == Art.TrinketArt.Count + 1;
                    Destroy(lab.gameObject);
                    Log("model library", built + " of " + expected + " models built, trinkets listed " + listed + (broken.Count == 0 ? "" : "; broken: " + string.Join(", ", broken.Take(6))),
                        broken.Count == 0 && built == expected && listed);
                }
                {
                    var foes = DungeonDirector.Instance.AllEnemyPrefabs().Where(e => e != null && !e.Guardian).GroupBy(e => e.GetType()).Select(g => g.First()).ToList();
                    var hues = foes.Select(e => (e.GetType().Name, c: Art.EnemyOutline.RoleOf(e))).ToList();
                    var clashes = new System.Collections.Generic.List<string>();
                    for (int i = 0; i < hues.Count; i++)
                        for (int j = i + 1; j < hues.Count; j++)
                        {
                            var d = hues[i].c - hues[j].c;
                            if (Mathf.Abs(d.r) + Mathf.Abs(d.g) + Mathf.Abs(d.b) < 0.08f) clashes.Add(hues[i].Name + "/" + hues[j].Name);
                        }
                    var unmapped = hues.Where(h => h.Name != "EnemyBrain" && h.c == Art.EnemyOutline.DefaultColor).Select(h => h.Name).ToList();
                    var mat = Art.ArtLibrary.Get(Art.Mat.Outline);
                    bool shader = mat != null && mat.shader != null && mat.shader.name == "Deepbound/Outline" && (mat.shader.isSupported || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null);
                    Log("enemy outlines", $"{hues.Count} kinds, clashes [{string.Join(", ", clashes)}], unmapped [{string.Join(", ", unmapped)}], shader {shader}, hostile bolts red {Combat.Arrows.HostileColor(Combat.ProjectileKind.Frostbolt).r > 0.9f}",
                        hues.Count >= 20 && clashes.Count == 0 && unmapped.Count == 0 && shader && Combat.Arrows.HostileColor(Combat.ProjectileKind.Frostbolt).r > 0.9f);
                }

                {
                    var silent = System.Enum.GetValues(typeof(Art.Sound)).Cast<Art.Sound>().Where(sd => Resources.LoadAll<AudioClip>("Audio/Sfx/" + sd).Length == 0).ToList();
                    Log("every sound recorded", silent.Count == 0 ? "all " + System.Enum.GetValues(typeof(Art.Sound)).Length + " have clips" : "silent: " + string.Join(", ", silent), silent.Count == 0);
                }

                {
                    int runts = 0, hulks = 0, n = 4000;
                    float lo = 9f, hi = 0f;
                    for (ulong id = 1; id <= (ulong)n; id++)
                    {
                        float s = Enemies.EnemyBrain.SizeFor(id, Art.CharacterArt.SkeletonKind.Warrior, false);
                        if (s < 0.8f) runts++; else if (s > 1.3f) hulks++;
                        lo = Mathf.Min(lo, s); hi = Mathf.Max(hi, s);
                    }
                    bool odd = Enemies.EnemyBrain.SizeFor(77, Art.CharacterArt.SkeletonKind.Mimic, false) == 1f && Enemies.EnemyBrain.SizeFor(77, Art.CharacterArt.SkeletonKind.Warrior, true) == 1f;
                    Log("enemy sizes", runts + " runts, " + hulks + " hulks in " + n + ", sizes " + lo.ToString("0.00") + "-" + hi.ToString("0.00") + (odd ? "" : ", a boss or mimic was sized"),
                        odd && runts > n * 0.04f && runts < n * 0.1f && hulks > n * 0.025f && hulks < n * 0.07f && lo >= 0.67f && hi <= 1.56f);
                }

                Log("party numbers", "hit x" + Difficulty.Damage(1) + " / " + Difficulty.Damage(2) + " / " + Difficulty.Damage(4) + ", boss x" + Difficulty.BossHealth(1) + " / " + Difficulty.BossHealth(2) + " / " + Difficulty.BossHealth(4) + ", crowd x" + Difficulty.SpawnCount(1) + " / " + Difficulty.SpawnCount(4),
                    Mathf.Approximately(Difficulty.Damage(1), 1f) && Mathf.Abs(Difficulty.Damage(2) - 1.3f) < 0.001f && Mathf.Abs(Difficulty.Damage(4) - 1.9f) < 0.001f
                    && Mathf.Abs(Difficulty.Damage(2, true) - 1.22f) < 0.001f && Mathf.Abs(Difficulty.Damage(4, true) - 1.66f) < 0.001f
                    && Mathf.Abs(Difficulty.Crush(1, 1) - Difficulty.CrushBase * Difficulty.DepthDamage(1)) < 0.01f
                    && Mathf.Approximately(Difficulty.BossDepth(1, 9), 1f) && Mathf.Abs(Difficulty.BossDepth(4, 9) - 2.62f) < 0.001f && Mathf.Approximately(Difficulty.BossDepth(4, 0), 1f)
                    && Mathf.Approximately(Difficulty.BossHealth(1), Difficulty.BossToughness) && Difficulty.BossHealth(4) > Difficulty.BossHealth(2) && Difficulty.BossHealth(2) > Difficulty.BossHealth(1)
                    && Difficulty.EnemyHealth(4) > Difficulty.EnemyHealth(1) && Difficulty.SpawnCount(4) > Difficulty.SpawnCount(1));

                {
                    bool climbs = true;
                    for (int d = 1; d < DungeonDirector.FloorsPerRun; d++) if (SpikeTrap.HiddenChance(d) < SpikeTrap.HiddenChance(d - 1)) climbs = false;
                    Log("trap beat", "vents dark " + (FlameJet.Period - FlameJet.Burn).ToString("F1") + " s, warned " + FlameJet.Warn + " s, plates rearm " + SpikeTrap.Rearm + " s", FlameJet.Period - FlameJet.Burn >= 0.8f && FlameJet.Period - FlameJet.Burn <= 1.2f && SpikeTrap.Rearm + SpikeTrap.Delay > SpikeTrap.ImpaleSeconds);
                    Log("trap numbers", "hidden plates " + SpikeTrap.HiddenChance(0).ToString("F2") + " on floor 1, " + SpikeTrap.HiddenChance(DungeonDirector.FloorsPerRun - 1).ToString("F2") + " on the last; a 100 bite is " + DungeonDirector.TrapHurt(100f).ToString("F0") + " on " + Difficulty.Level.Name,
                        SpikeTrap.HiddenChance(0) <= 0f && SpikeTrap.HiddenChance(1) <= 0f && climbs && SpikeTrap.HiddenChance(DungeonDirector.FloorsPerRun - 1) <= 1f && SpikeTrap.HiddenChance(DungeonDirector.FloorsPerRun - 1) > 0.3f
                        && Mathf.Approximately(DungeonDirector.TrapHurt(100f), 100f * Difficulty.Level.Damage));
                }

                progressMe.ClassId.Value = Classes.ClassId.Mage;
                yield return new WaitForSeconds(0.3f);
                DungeonDirector.Instance.ServerStartRun();
            }

            float waitUntil = Time.time + 180f;
            while ((DungeonDirector.Layout == null || NetworkPlayer.Local == null) && Time.time < waitUntil) yield return null;
            yield return new WaitForSeconds(2f);

            var layout = DungeonDirector.Layout;
            Log("role", net.IsHost ? "host" : net.IsClient ? "client" : "none", net.IsHost || net.IsConnectedClient);
            if (net.IsHost && DungeonDirector.Instance != null)
            {
                var rows = BalanceReport.Compute(DungeonDirector.Instance.AllEnemyPrefabs());
                Debug.Log(BalanceReport.Format(rows));
                Log("balance report", rows.Count + " rows, " + rows.Count(r => r.Flag != null) + " flagged", rows.Count > 0);
                var shares = BalanceReport.HitShares(DungeonDirector.Instance.AllEnemyPrefabs());
                Log("boss one-hit cap", string.Join(", ", shares.Select(h => h.Name + " F" + (h.Depth + 1) + " " + (h.Share * 100f).ToString("F0") + "%")),
                    shares.Count > 0 && shares.All(h => h.Share <= BalanceReport.MaxBossHitShare));
            }
            Log("dungeon", layout != null ? layout.Rooms.Count + " rooms, depth " + layout.Depth : "missing", layout != null);

            int enemies = Health.All.Count(h => h != null && h.Team == Team.Enemies);
            Log("enemies", enemies.ToString(), enemies > 0);
            Log("players", PlayerLife.All.Count.ToString(), PlayerLife.All.Count > 0);

            Log("ui scale", "720p x" + UI.UiScale.For(720f, 1f) + ", 1080p x" + UI.UiScale.For(1080f, 1f) + ", 1440p x" + UI.UiScale.For(1440f, 1f).ToString("F2") + ", 4K x" + UI.UiScale.For(2160f, 1f) + "; 720p at 150% x" + UI.UiScale.For(720f, 1.5f),
                Mathf.Approximately(UI.UiScale.For(1080f, 1f), 1f) && Mathf.Approximately(UI.UiScale.For(2160f, 1f), 2f) && Mathf.Approximately(UI.UiScale.For(720f, 1f), 0.75f) && Mathf.Approximately(UI.UiScale.For(720f, 1.5f), 1f));

            float snr = VoiceCodec.RoundTripSnr();
            Log("voice codec", "round trip SNR " + snr.ToString("F1") + " dB", snr > 15f);
            if (!net.IsServer && NetworkPlayer.Local != null)
            {
                var tone = new float[VoiceCodec.SampleRate * 6 / 5];
                for (int i = 0; i < tone.Length; i++) tone[i] = 0.25f * Mathf.Sin(i * 2f * Mathf.PI * 330f / VoiceCodec.SampleRate);
                NetworkPlayer.Local.GetComponent<PlayerVoice>().DebugInject(tone);
            }

            var local = NetworkPlayer.Local;
            if (local != null && layout != null)
            {
                var room = layout.RoomAt(local.transform.position);
                Log("local player", local.transform.position.ToString("F1") + " in " + (room != null ? room.Kind.ToString() : "no room"),
                    room != null && local.transform.position.y > -1f);
            }
            else
            {
                Log("local player", "missing", false);
            }

            if (local != null)
            {
                local.GetComponent<PlayerPings>().PingSpot(local.transform.position + local.transform.forward * 5f);
                yield return new WaitForSeconds(0.5f);
                Log("ping round trip", "own ping visible: " + PlayerPings.Active.ContainsKey(local.NetworkObjectId), PlayerPings.Active.ContainsKey(local.NetworkObjectId));
                local.GetComponent<PlayerPings>().PingKind(PlayerPings.Kind.Danger, local.transform.position + local.transform.forward * 6f);
                yield return new WaitForSeconds(0.5f);
                bool danger = PlayerPings.Active.TryGetValue(local.NetworkObjectId, out var dp) && dp.Kind == PlayerPings.Kind.Danger;
                local.GetComponent<PlayerPings>().PingKind(PlayerPings.Kind.Help, local.transform.position);
                yield return new WaitForSeconds(0.5f);
                bool help = PlayerPings.Active.TryGetValue(local.NetworkObjectId, out var hp2) && hp2.Kind == PlayerPings.Kind.Help && hp2.Follow == local.transform;
                Log("ping wheel", "danger " + danger + ", help pinned to self " + help, danger && help);
            }

            var boss = BossBrain.Active;
            Log("boss", boss != null ? boss.Health.Current.Value + " hp" : "missing", boss != null);
            if (boss != null)
                Log("boss intro", boss.DisplayName + ", " + boss.Epithet, !string.IsNullOrEmpty(boss.Epithet) && !string.IsNullOrEmpty(boss.Hint) && boss.Epithet != "Guardian of the deep");

            if (!net.IsServer && local != null)
            {
                local.ChatRpc("smoke chat from the client");
                var myLife = local.GetComponent<PlayerLife>();
                bool wasSoul = false;
                float leaveBy = Time.time + seconds;
                while (Time.time < leaveBy && !(wasSoul && !myLife.Soul.Value && !myLife.Downed.Value))
                {
                    wasSoul |= myLife.Soul.Value;
                    yield return null;
                }
                yield return new WaitForSeconds(1f);
                Log("final phase", DungeonDirector.Instance != null ? DungeonDirector.Instance.Phase.Value.ToString() : "no director", true);
                Debug.Log("[Smoke] done");
                Application.Quit(0);
                yield break;
            }

            if (net.IsServer && local != null && layout != null)
            {
                var others = PlayerLife.All.Where(pl => pl != null && pl.gameObject != local.gameObject).ToList();

                var rager = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(e => !e.IsDead && !e.IsChampion &&
                        (e.GetType() == typeof(EnemyBrain) || e is BruteBrain || e is ArcherBrain))
                    .OrderBy(e => e.GetType() == typeof(EnemyBrain) ? 0 : e is BruteBrain ? 1 : 2).FirstOrDefault();
                if (rager == null || others.Count == 0) Log("rage", "no plain enemy (" + (rager != null) + ") or no second player (" + others.Count + ")", false);
                else
                {
                    var friend = others[0];
                    var trace = new System.Text.StringBuilder();
                    System.Action<string> mark = stage => trace.Append(" [" + stage + ": hp " + friend.Health.Current.Value.ToString("0") + "/" + friend.Health.Max.Value.ToString("0") +
                        " down " + friend.Downed.Value + " soul " + friend.Soul.Value + " spawned " + friend.IsSpawned + " rage " + rager.ThreatOf(friend.NetworkObjectId).ToString("0") + "]");
                    mark("start");

                    rager.ServerDebugPlace(friend.transform.position + (local.transform.position - friend.transform.position) * 0.5f + Vector3.right * 2f);

                    if (!rager.Elite.Value) rager.ServerMakeElite(EliteAffix.Swift);
                    foreach (var pl in PlayerLife.All) if (pl != null) rager.ServerForget(pl.Health);
                    rager.ServerAddThreat(friend.NetworkObjectId, 100f);
                    mark("added");

                    bool onFriend = false;
                    for (int k = 0; k < 25 && !onFriend; k++) { yield return new WaitForSeconds(0.1f); onFriend = rager.CurrentTarget == friend.Health; }
                    rager.ServerAddThreat(local.NetworkObjectId, rager.ThreatOf(friend.NetworkObjectId) - rager.ThreatOf(local.NetworkObjectId));
                    yield return new WaitForSeconds(0.6f);
                    bool held = rager.CurrentTarget == friend.Health;
                    mark("held");
                    rager.ServerAddThreat(local.NetworkObjectId, rager.ThreatOf(friend.NetworkObjectId) * 0.4f);
                    bool pulled = false;
                    for (int k = 0; k < 25 && !pulled; k++) { yield return new WaitForSeconds(0.1f); pulled = rager.CurrentTarget == local.GetComponent<Health>(); }
                    float friendAfterPull = rager.ThreatOf(friend.NetworkObjectId);
                    mark("pulled");
                    yield return new WaitForSeconds(0.3f);
                    float friendBefore = rager.ThreatOf(friend.NetworkObjectId);
                    float before = rager.ThreatOf(local.NetworkObjectId);
                    rager.GetComponent<Health>().ServerDamage(5f, local.transform.position, local.NetworkObjectId);
                    bool hitsAnger = rager.ThreatOf(local.NetworkObjectId) > before;
                    bool synced = rager.Rage.Value.Count >= 2 && rager.Rage.Value.Target == local.NetworkObjectId;
                    Log("rage", "on first " + onFriend + ", held when level " + held + ", pulled at +40% " + pulled + ", hits anger " + hitsAnger + ", meter synced " + synced + (onFriend && held && pulled && hitsAnger && synced ? "" :
                        " (rows " + rager.Rage.Value.Count + ", target " + rager.Rage.Value.Target + " vs me " + local.NetworkObjectId + ", elite " + rager.Elite.Value +
                        ", friend " + friend.NetworkObjectId + " rage " + rager.ThreatOf(friend.NetworkObjectId).ToString("0") + " / me " + rager.ThreatOf(local.NetworkObjectId).ToString("0") +
                        ", friend before hit " + friendBefore.ToString("0") + ", after pull " + friendAfterPull.ToString("0") + ", friend alive " + friend.Health.IsAlive + " targetable " + PlayerLife.CanTarget(friend.Health) + ")" + trace), onFriend && held && pulled && hitsAnger && synced);
                    rager.GetComponent<Health>().ServerDamage(1e6f, rager.transform.position);
                    yield return new WaitForSeconds(0.2f);
                }

                for (int k = 0; k < 30 && !UI.ChatBox.Heard("smoke chat from the client"); k++) yield return new WaitForSeconds(0.1f);
                Log("chat", "heard the client: " + UI.ChatBox.Heard("smoke chat from the client") + " (last: " + UI.ChatBox.Last + ")", UI.ChatBox.Heard("smoke chat from the client"));

                var mate = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject);
                if (mate != null)
                {
                    var myP = local.GetComponent<PlayerProgress>();
                    var mateP = mate.GetComponent<PlayerProgress>();
                    int mineBefore = myP.Gold.Value, mateBefore = mateP.Gold.Value;
                    DungeonDirector.Instance.ServerDropLoot(local.transform.position + Vector3.up * 0.3f, LootKind.Gold, 40);
                    for (int k = 0; k < 20 && myP.Gold.Value == mineBefore; k++) yield return new WaitForSeconds(0.1f);
                    int gotMine = myP.Gold.Value - mineBefore, gotMate = mateP.Gold.Value - mateBefore;
                    Log("shared gold", "picked up 40 (x gold bonus): me +" + gotMine + ", ally +" + gotMate + " (rule " + (DungeonDirector.ShareLoot ? "shared" : "finders keepers") + ")",
                        gotMate > 0 && Mathf.Abs(gotMine - gotMate) <= 1);
                    int mateBag = mateP.BagCount;
                    myP.ServerStow(new GearItem(GearId.HuntersTooth, 0, 0));
                    myP.BagGiftRpc(myP.BagCount - 1);
                    yield return new WaitForSeconds(0.3f);
                    myP.ServerAddGold(100);
                    int beforeGive = mateP.Gold.Value;
                    myP.GiveGoldRpc(mate.NetworkObjectId, 25);
                    yield return new WaitForSeconds(0.3f);
                    Log("gifts", "ally's pack " + mateBag + " -> " + mateP.BagCount + ", gave 25 gold: ally " + beforeGive + " -> " + mateP.Gold.Value,
                        mateP.BagCount == mateBag + 1 && mateP.Gold.Value == beforeGive + 25);
                }

                var gateBoss = BossBrain.Active;
                if (gateBoss != null && gateBoss is GravewardenBrain)
                {
                    var bh = gateBoss.Health;
                    float g0 = gateBoss.Gates[0];
                    gateBoss.Dormant = false;
                    bh.ServerSetFraction(g0 + 0.06f);
                    yield return null;
                    bh.ServerDamage(bh.Max.Value * 0.3f, gateBoss.transform.position + gateBoss.transform.forward * -3f);
                    float atGate = bh.Fraction;
                    for (float t = 0f; t < 1f && !gateBoss.Immune; t += 0.05f) yield return new WaitForSeconds(0.05f);
                    bool immune = gateBoss.Immune;
                    float before = bh.Current.Value;
                    bh.ServerDamage(200f, gateBoss.transform.position + gateBoss.transform.forward * -3f);
                    bool held = Mathf.Approximately(before, bh.Current.Value);
                    Log("boss phase gate", "hp stopped at " + (atGate * 100f).ToString("F1") + "%, stance " + gateBoss.CurrentStance + " (" + gateBoss.PhaseName.Value + "), immune hit held " + held,
                        Mathf.Abs(atGate - g0) < 0.01f && immune && held);
                    gateBoss.ServerDebugResetPhases();
                    bh.ServerSetFraction(1f);
                    gateBoss.Dormant = true;
                }

                var remoteVoice = PlayerLife.All.Where(pl => pl != null && pl.gameObject != local.gameObject).Select(pl => pl.GetComponent<PlayerVoice>()).FirstOrDefault();
                if (remoteVoice != null)
                {
                    for (float t = 0f; t < 12f && remoteVoice.ServerFramesFrom < 10; t += 0.2f) yield return new WaitForSeconds(0.2f);
                    yield return new WaitForSeconds(0.3f);
                    Log("voice round trip", "host got " + remoteVoice.ServerFramesFrom + " frames from the client, played " + remoteVoice.FramesHeard +
                        " (distance " + Vector3.Distance(local.transform.position, remoteVoice.transform.position).ToString("F0") + " m)", remoteVoice.ServerFramesFrom >= 10);
                }

                {
                    var mine = local.GetComponent<PlayerProgress>();
                    var theirs = PlayerLife.All.Where(pl => pl != null && pl.gameObject != local.gameObject).Select(pl => pl.GetComponent<PlayerProgress>()).FirstOrDefault();
                    Feats.ResetTest();
                    const Feats.Feat probe = Feats.Feat.Jackpot;
                    int ti = System.Array.FindIndex(Cosmetics.Trinkets, it => it.NeedsFeat == probe);
                    var featItems = Cosmetics.Pets.Concat(Cosmetics.Trinkets).Where(it => it.NeedsFeat.HasValue).ToList();
                    int unmapped = System.Enum.GetValues(typeof(Feats.Feat)).Cast<Feats.Feat>().Count(f => featItems.Count(it => it.NeedsFeat == f) != 1);
                    bool priced = featItems.Any(it => it.Cost > 0);
                    bool lockedBefore = ti > 0 && Cosmetics.Hidden(Cosmetics.Kind.Trinket, ti) && !Cosmetics.Owns(Cosmetics.Kind.Trinket, ti) && !Cosmetics.Unlocked(Cosmetics.Kind.Trinket, ti);
                    if (theirs != null) Feats.ServerGrant(theirs, probe);
                    yield return new WaitForSeconds(0.6f);
                    bool leaked = Feats.Has(probe);
                    Feats.ServerGrant(mine, probe);
                    for (float t = 0f; t < 2f && !Feats.Has(probe); t += 0.1f) yield return new WaitForSeconds(0.1f);
                    bool earned = Feats.Has(probe) && Cosmetics.Owns(Cosmetics.Kind.Trinket, ti) && !Cosmetics.Hidden(Cosmetics.Kind.Trinket, ti);
                    Log("feat unlocks", featItems.Count + " feat items, unmapped feats " + unmapped + ", priced " + priced + ", locked before " + lockedBefore + ", other player's feat leaked " + leaked + ", earned " + earned,
                        theirs != null && unmapped == 0 && !priced && lockedBefore && !leaked && earned);
                    Feats.ResetTest();
                }

                {
                    int inscribed = 0, unworded = 0;
                    for (int kit = 0; kit < DungeonBuilder.WallPieceNames.Length; kit++)
                        for (int i = 0; i < DungeonBuilder.WallPiecesPerKit; i++)
                        {
                            var texts = DungeonBuilder.InscriptionsFor(kit, i);
                            if (texts == null) continue;
                            inscribed++;
                            unworded += texts.Count(x => string.IsNullOrWhiteSpace(x) || x.IndexOf('\n') <= 0);
                        }
                    var kept = DungeonBuilder.Inscriptions.ToArray();
                    int onWalls = kept.Count(k => DungeonBuilder.WallPieceSpots.Any(w => Vector2.Distance(new Vector2(w.at.x, w.at.z), new Vector2(k.at.x, k.at.z)) < 1.2f));
                    DungeonBuilder.Inscriptions.Clear();
                    var stone = new Vector3(900f, 1.5f, 900f);
                    DungeonBuilder.Inscriptions.Add((stone, Vector3.back, "PROBE\nline"));
                    var eye = stone + new Vector3(0f, 0.1f, -1.8f);
                    bool facing = DungeonBuilder.InscriptionSeen(eye, Vector3.forward) == "PROBE\nline";
                    bool fromBehind = DungeonBuilder.InscriptionSeen(stone + new Vector3(0f, 0.1f, 1.8f), Vector3.back) == null;
                    bool far = DungeonBuilder.InscriptionSeen(stone + new Vector3(0f, 0.1f, -5f), Vector3.forward) == null;
                    bool away = DungeonBuilder.InscriptionSeen(eye, Vector3.right) == null;
                    DungeonBuilder.Inscriptions.Clear();
                    DungeonBuilder.Inscriptions.AddRange(kept);
                    int unmatched = UI.CampChatter.WornNoticesUnmatched() + UI.CampChatter.ReadNoticesUnmatched();
                    UI.InscriptionReader.ResetTest();
                    var firstText = DungeonBuilder.InscriptionsFor(0, 3)[0];
                    bool firstNew = UI.InscriptionReader.Remember(firstText);
                    bool againNew = UI.InscriptionReader.Remember(firstText);
                    UI.InscriptionReader.Remember("PROBE\nline");
                    bool counted = UI.InscriptionReader.ReadCount == 1 && DungeonBuilder.InscriptionTotal == 30;
                    UI.InscriptionReader.ResetTest();
                    Log("inscriptions", inscribed + " inscribed pieces, unworded " + unworded + ", on this floor " + kept.Length + " (on a wall " + onWalls + "), read facing " + facing + ", hidden behind " + fromBehind + " far " + far + " looking away " + away + ", folk notices naming no feat item " + unmatched + ", read once counted " + (firstNew && !againNew && counted),
                        inscribed == 5 && unworded == 0 && onWalls == kept.Length && facing && fromBehind && far && away && unmatched == 0 && firstNew && !againNew && counted);
                }

                var fm = local.GetComponent<FirstPersonMotor>();

                var behind = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject);
                if (behind != null)
                {
                    var hp0 = local.GetComponent<PlayerProgress>();
                    var classBefore = hp0.ClassId.Value;
                    hp0.ClassId.Value = Classes.ClassId.Knight;
                    var kk = local.GetComponent<KnightKit>();
                    kk.DebugHoldBlock = true;
                    yield return new WaitForSeconds(0.2f);
                    var front = local.transform.position + local.transform.forward * 5f;
                    var rear = local.transform.position - local.transform.forward * 5f;
                    var spotBehind = local.transform.position - local.transform.forward * 1.5f;

                    var was = behind.transform.position;
                    behind.transform.position = spotBehind;
                    bool fromFront = KnightKit.ShelterFor(behind, front), fromRear = KnightKit.ShelterFor(behind, rear);
                    behind.transform.position = was;
                    kk.DebugHoldBlock = false;
                    hp0.ClassId.Value = classBefore;
                    Log("sheltered", "blow from the front sheltered " + fromFront + ", from behind " + fromRear, fromFront && !fromRear);
                }

                {
                    var rp = local.GetComponent<PlayerProgress>();
                    var rcls0 = rp.ClassId.Value;
                    var ultR = local.GetComponent<Ultimates>();
                    var rfwd = local.transform.forward; rfwd.y = 0f; rfwd.Normalize();
                    var rfoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + rfwd * 8f, false);
                    bool wyrm = false, plague = false, extra = false, notWarped = false, arrived = false, litany = false, chained = false;
                    float rd0 = 0f, rd1 = 0f, rd2 = 0f;
                    if (rfoe != null)
                    {
                        rfoe.ServerStun(30f);
                        var rfh = rfoe.GetComponent<Health>();
                        rfh.ServerSetMax(20000f, refill: true);
                        yield return new WaitForSeconds(0.5f);
                        rp.ClassId.Value = Classes.ClassId.Ranger;
                        yield return new WaitForSeconds(0.3f);
                        float rh0 = rfh.Current.Value;
                        ultR.ServerDebugCast(rfoe.transform.position);
                        yield return new WaitForSeconds(1.6f);
                        wyrm = rfh.Current.Value < rh0;
                        rp.ClassId.Value = Classes.ClassId.PlagueDoctor;
                        yield return new WaitForSeconds(0.3f);
                        ultR.ServerDebugCast(rfoe.transform.position);
                        yield return new WaitForSeconds(0.2f);
                        plague = PlagueDoctorKit.IsPlagued(rfh);
                        extra = Health.InPlagueCloud != null && Health.InPlagueCloud(rfh);
                        rp.ClassId.Value = Classes.ClassId.Flagellant;
                        yield return new WaitForSeconds(0.3f);
                        var rfk = local.GetComponent<FlagellantKit>();
                        rfoe.ServerStun(30f);
                        rd0 = Vector3.Distance(rfoe.transform.position, local.transform.position);
                        chained = rfk.ServerChain(rfh);
                        yield return new WaitForSeconds(0.05f);
                        rd1 = Vector3.Distance(rfoe.transform.position, local.transform.position);
                        notWarped = rd1 > rd0 - 1.5f;
                        yield return new WaitForSeconds(1.3f);
                        rd2 = Vector3.Distance(rfoe.transform.position, local.transform.position);
                        arrived = rd2 < 3.2f;
                        float rh1 = rfh.Current.Value;
                        rfk.ServerLitany();
                        yield return new WaitForSeconds(1f);
                        litany = rfh.Current.Value < rh1;
                        yield return new WaitForSeconds(5.6f);
                        if (rfoe != null && rfoe.IsSpawned) rfoe.NetworkObject.Despawn();
                    }
                    rp.ClassId.Value = rcls0;
                    local.GetComponent<Health>().ServerSetFraction(1f);
                    Log("class reworks", "wyrms bit " + wyrm + ", plagued " + plague + " (+25% " + extra + "), chain " + chained + " " + rd0.ToString("F1") + " m -> " + rd1.ToString("F1") + " after 0.05 s -> " + rd2.ToString("F1") + ", litany hurt " + litany,
                        wyrm && plague && extra && chained && notWarped && arrived && litany);
                }

                {
                    var kk = local.GetComponent<KnightKit>();
                    var kp = local.GetComponent<PlayerProgress>();
                    var cls0 = kp.ClassId.Value;
                    kp.ClassId.Value = Classes.ClassId.Knight;
                    var dm = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 1.6f, false);
                    if (dm != null) { dm.ServerStun(30f); dm.GetComponent<Health>().ServerSetMax(4000f, refill: true); }
                    yield return new WaitForSeconds(0.6f);
                    float plain = 0f, counter = 0f, late = 0f;
                    bool blocked = false;
                    if (dm != null)
                    {
                        var dh = dm.GetComponent<Health>();
                        var eye = local.transform.position + Vector3.up * 1.5f;
                        var aim = dm.transform.position + Vector3.up * 1.0f - eye;
                        float h0 = dh.Current.Value; kk.ServerDebugSwing(eye, aim.normalized); plain = h0 - dh.Current.Value;
                        yield return new WaitForSeconds(0.7f);
                        kk.DebugHoldBlock = true;
                        yield return new WaitForSeconds(0.2f);
                        local.GetComponent<Health>().ServerDamage(10f, dm.transform.position + Vector3.up, dm.NetworkObjectId);
                        blocked = kk.CounterReady;
                        kk.DebugHoldBlock = false;
                        yield return new WaitForSeconds(0.15f);
                        h0 = dh.Current.Value; kk.ServerDebugSwing(eye, aim.normalized); counter = h0 - dh.Current.Value;
                        yield return new WaitForSeconds(0.7f);
                        h0 = dh.Current.Value; kk.ServerDebugSwing(eye, aim.normalized); late = h0 - dh.Current.Value;
                    }
                    if (dm != null && !dm.IsDead) dm.GetComponent<Health>().ServerDamage(1e6f, dm.transform.position);
                    kp.ClassId.Value = cls0;
                    float k = plain > 0f ? counter / plain : 0f;
                    Log("knight counter", "plain " + plain.ToString("F1") + ", after a block " + counter.ToString("F1") + " (x" + k.ToString("F2") + "), next swing " + late.ToString("F1") + ", block readied it " + blocked,
                        blocked && plain > 0f && Mathf.Abs(k - KnightKit.CounterDamage) < 0.12f && late > 0f && late < counter * 0.9f);
                }

                var dragged = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject);
                if (dragged != null)
                {
                    var hostLife = local.GetComponent<PlayerLife>();
                    fm.Teleport(dragged.transform.position + Vector3.right * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                    dragged.Health.ServerDamage(1e6f, dragged.transform.position + Vector3.forward);
                    yield return new WaitForSeconds(0.4f);
                    float speedBefore = local.GetComponent<PlayerProgress>().SpeedMultiplier;
                    dragged.DragRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.3f);
                    bool holding = dragged.BeingDragged && !hostLife.CanAct && local.GetComponent<PlayerProgress>().SpeedMultiplier < speedBefore;
                    var startAt = dragged.transform.position;

                    var away = local.transform.position - startAt;
                    away.y = 0f;
                    away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right;
                    for (int st = 0; st < 8; st++)
                    {
                        fm.Teleport(local.transform.position + away * 0.5f, Quaternion.LookRotation(away));
                        yield return new WaitForSeconds(0.25f);
                    }
                    yield return new WaitForSeconds(0.5f);
                    float moved = Vector3.Distance(dragged.transform.position, startAt);
                    dragged.DragRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.3f);
                    Log("drag the downed", "held " + holding + ", body moved " + moved.ToString("F1") + " m, let go " + !dragged.BeingDragged, holding && moved > 2f && !dragged.BeingDragged);
                    dragged.ServerRevive(1f);
                    yield return new WaitForSeconds(0.3f);

                    {
                        var giver = local.GetComponent<GiveWheel>();
                        var myProg = local.GetComponent<PlayerProgress>();
                        var theirProg = dragged.GetComponent<PlayerProgress>();
                        var myPouch = local.GetComponent<Flasks>();
                        var theirPouch = dragged.GetComponent<Flasks>();
                        local.GetComponent<FirstPersonMotor>().Teleport(dragged.transform.position + Vector3.right * 1.5f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return null;
                        myProg.Gold.Value += 60;
                        myPouch.ServerAdd(Flasks.Kind.Health, 1);
                        while (theirPouch.Count(Flasks.Kind.Health) >= Flasks.Max) theirPouch.ServerTakeOne(Flasks.Kind.Health);
                        int g0 = theirProg.Gold.Value, h0 = theirPouch.Count(Flasks.Kind.Health), mine0 = myPouch.Count(Flasks.Kind.Health);
                        bool gaveGold = giver.ServerGive(dragged.NetworkObjectId, GiveWheel.Gift.Gold);
                        bool gavePotion = giver.ServerGive(dragged.NetworkObjectId, GiveWheel.Gift.Health);
                        yield return new WaitForSeconds(0.2f);
                        bool ok = gaveGold && gavePotion && theirProg.Gold.Value == g0 + GiveWheel.GoldStep && theirPouch.Count(Flasks.Kind.Health) == h0 + 1 && myPouch.Count(Flasks.Kind.Health) == mine0 - 1;
                        Log("give wheel", "gold +" + (theirProg.Gold.Value - g0) + ", potion " + h0 + " -> " + theirPouch.Count(Flasks.Kind.Health) + ", giver " + mine0 + " -> " + myPouch.Count(Flasks.Kind.Health), ok);
                    }

                    {
                        var poker = DungeonDirector.Instance.ServerDebugSpawnPoker(local.transform.position + Vector3.forward * 30f + Vector3.down * 20f);
                        var hostP = local.GetComponent<PlayerProgress>();
                        var mateP = dragged.GetComponent<PlayerProgress>();
                        if (poker == null) Log("skull poker", "no table at camp", false);
                        else
                        {
                            PokerDiceTable.DebugNoDistance = true;
                            hostP.Gold.Value += 200; mateP.Gold.Value += 200;
                            bool sat = poker.ServerSit(hostP) & poker.ServerSit(mateP);
                            int hs = poker.SeatOfClient(local.OwnerClientId), ms = poker.SeatOfClient(dragged.OwnerClientId);
                            int total0 = hostP.Gold.Value + mateP.Gold.Value;
                            bool dealt = poker.ServerDeal(hs, 25);
                            int pot1 = poker.State.Value.Pot;
                            poker.ServerReroll(hs, 31);
                            poker.ServerReroll(ms, 0b00111);
                            var st = poker.State.Value;
                            bool betting = st.Phase == (byte)PokerDiceTable.Phase.Betting;
                            int first = st.Turn, second = first == hs ? ms : hs;
                            poker.ServerAct(first, PokerDiceTable.Act.Bet);
                            poker.ServerAct(second, PokerDiceTable.Act.Call);
                            st = poker.State.Value;
                            int hostScore = PokerDiceTable.Score(PokerDiceTable.Hand(st, hs)), mateScore = PokerDiceTable.Score(PokerDiceTable.Hand(st, ms));
                            int expectWin = hostScore > mateScore ? 1 << hs : mateScore > hostScore ? 1 << ms : (1 << hs) | (1 << ms);
                            bool settled = st.Phase == (byte)PokerDiceTable.Phase.Showdown && st.Pot == 100 && st.WinMask == expectWin && hostP.Gold.Value + mateP.Gold.Value == total0;

                            bool ranks = PokerDiceTable.Score(new[] { 2, 2, 2, 2, 2 }) > PokerDiceTable.Score(new[] { 6, 6, 6, 6, 5 })
                                && PokerDiceTable.Score(new[] { 3, 3, 3, 5, 5 }) > PokerDiceTable.Score(new[] { 2, 3, 4, 5, 6 })
                                && PokerDiceTable.Score(new[] { 2, 3, 4, 5, 6 }) > PokerDiceTable.Score(new[] { 1, 2, 3, 4, 5 })
                                && PokerDiceTable.Score(new[] { 1, 2, 3, 4, 5 }) > PokerDiceTable.Score(new[] { 6, 6, 6, 1, 2 })
                                && PokerDiceTable.Score(new[] { 4, 4, 2, 2, 6 }) > PokerDiceTable.Score(new[] { 4, 4, 2, 2, 5 })
                                && PokerDiceTable.Score(new[] { 1, 2, 3, 4, 6 }) / 1000000 == 0;

                            poker.ServerDeal(hs, 10);
                            poker.ServerReroll(hs, 31); poker.ServerReroll(ms, 31);
                            st = poker.State.Value;
                            int t1 = st.Turn, t2 = t1 == hs ? ms : hs;
                            poker.ServerAct(t1, PokerDiceTable.Act.Bet);
                            poker.ServerAct(t2, PokerDiceTable.Act.Fold);
                            st = poker.State.Value;
                            bool foldWin = st.Phase == (byte)PokerDiceTable.Phase.Showdown && st.WinMask == (1 << t1) && st.InMask == 0;

                            poker.ServerLeave(dragged.OwnerClientId);
                            poker.ServerLeave(local.OwnerClientId);
                            bool empty = poker.SeatOfClient(local.OwnerClientId) < 0 && poker.SeatOfClient(dragged.OwnerClientId) < 0;
                            poker.NetworkObject.Despawn();
                            PokerDiceTable.DebugNoDistance = false;
                            Log("skull poker", "sat " + sat + ", dealt " + dealt + " pot " + pot1 + ", betting " + betting + ", showdown pot " + st.Pot + " settled " + settled + ", ranks " + ranks + ", fold wins unseen " + foldWin + ", stools empty " + empty,
                                sat && dealt && pot1 == 50 && betting && settled && ranks && foldWin && empty);
                        }
                    }
                }

                {
                    var tmate = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject && !pl.Downed.Value);
                    if (tmate != null)
                    {
                        var tw_hostLife = local.GetComponent<PlayerLife>();
                        var hostProg = local.GetComponent<PlayerProgress>();
                        var mateProg = tmate.GetComponent<PlayerProgress>();
                        var mateTeam = tmate.GetComponent<Teamwork>();
                        var hostTeam = local.GetComponent<Teamwork>();

                        var tw_side = local.transform.position - tmate.transform.position;
                        tw_side.y = 0f;
                        tw_side = tw_side.sqrMagnitude > 0.01f ? tw_side.normalized : Vector3.right;
                        fm.Teleport(tmate.transform.position + tw_side * 6f + Vector3.up * 0.1f, Quaternion.LookRotation(-tw_side));
                        yield return new WaitForSeconds(0.3f);
                        var tw_mid = (local.transform.position + tmate.transform.position) / 2f;
                        var tw_foe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", tw_mid, false);
                        yield return new WaitForSeconds(0.3f);
                        float tw_pinc = 0f, tw_sameSide = 0f;
                        int assistsBefore = mateTeam != null ? mateTeam.ServerAssists : 0;
                        bool tw_assisted = false;
                        if (tw_foe != null)
                        {
                            var rsH = tw_foe.GetComponent<Health>();
                            rsH.ServerSetFraction(0.6f);
                            float max2 = rsH.Max.Value;
                            tw_foe.ServerRescaleParty(1);
                            float max1 = rsH.Max.Value, frac1 = rsH.Fraction;
                            tw_foe.ServerRescaleParty(2);
                            float want = Difficulty.EnemyHealth(1) / Difficulty.EnemyHealth(2);
                            Log("party rescale", "max " + max2.ToString("F0") + " -> " + max1.ToString("F0") + " (x" + (max1 / max2).ToString("F2") + ", want x" + want.ToString("F2") + "), fraction kept " + frac1.ToString("F2") + ", back " + rsH.Max.Value.ToString("F0"),
                                Mathf.Abs(max1 / max2 - want) < 0.02f && Mathf.Abs(frac1 - 0.6f) < 0.02f && Mathf.Abs(rsH.Max.Value - max2) < 1f);
                            rsH.ServerSetFraction(1f);
                            var tw_fh = tw_foe.GetComponent<Health>();

                            var fpos = tw_foe.transform.position;
                            var away = fpos - tmate.transform.position;
                            away.y = 0f;
                            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right;
                            fm.Teleport(fpos + away * 2f + Vector3.up * 0.1f, Quaternion.LookRotation(-away));
                            yield return new WaitForSeconds(0.1f);
                            Teamwork.ServerPincer(tw_fh, mateProg);
                            tw_pinc = Teamwork.ServerPincer(tw_fh, hostProg);

                            var tw_foe2 = DungeonDirector.Instance.ServerDebugSpawn("skeleton", tmate.transform.position - tw_side * 2f, false);
                            yield return new WaitForSeconds(0.3f);
                            if (tw_foe2 != null)
                            {
                                var tw_f2 = tw_foe2.GetComponent<Health>();

                                fm.Teleport(tmate.transform.position + Vector3.Cross(Vector3.up, tw_side) * 0.8f + Vector3.up * 0.1f, local.transform.rotation);
                                yield return new WaitForSeconds(0.1f);
                                Teamwork.ServerPincer(tw_f2, mateProg);
                                tw_sameSide = Teamwork.ServerPincer(tw_f2, hostProg);
                                tw_f2.ServerDamage(1e6f, tw_f2.transform.position, local.NetworkObjectId);
                            }
                            tw_fh.ServerDamage(1e6f, tw_fh.transform.position, local.NetworkObjectId);
                            yield return new WaitForSeconds(0.3f);
                            tw_assisted = mateTeam != null && mateTeam.ServerAssists > assistsBefore;
                        }
                        Log("pincer and assist", "opposite sides x" + tw_pinc.ToString("F2") + ", same side x" + tw_sameSide.ToString("F2") + ", assist credited " + tw_assisted,
                            Mathf.Approximately(tw_pinc, Teamwork.PincerMultiplier) && Mathf.Approximately(tw_sameSide, 1f) && tw_assisted);

                        fm.Teleport(tmate.transform.position + tw_side * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.2f);
                        int clutchesBefore = hostTeam.ServerClutches;
                        tmate.Health.ServerDamage(1e6f, tmate.transform.position + Vector3.forward);
                        yield return new WaitForSeconds(0.4f);
                        bool tw_stand = Teamwork.InLastStand(tw_hostLife);
                        float tw_taken = 100f;
                        foreach (var mod in local.GetComponent<Health>().IncomingModifiers) tw_taken = mod(tw_taken, local.transform.position + Vector3.forward * 30f);
                        for (int i = 0; i < 40 && tmate.Downed.Value; i++)
                        {
                            tmate.ReviveHoldRpc(local.NetworkObject);
                            yield return new WaitForSeconds(0.1f);
                        }
                        yield return new WaitForSeconds(0.3f);
                        Debug.Log("[Smoke] clutch: revive gap " + Vector3.Distance(local.transform.position, tmate.transform.position).ToString("F1") + " m, progress " + tmate.ReviveProgress.Value.ToString("F2") + ", downed " + tmate.Downed.Value);
                        bool tw_clutched = hostTeam.ServerClutches > clutchesBefore && !tmate.Downed.Value && local.GetComponent<Emotes>().Brothers;
                        Log("last stand and clutch", "last stand " + tw_stand + " (100 taken -> " + tw_taken.ToString("F0") + "), clutch " + tw_clutched + ", after it " + Teamwork.InLastStand(tw_hostLife),
                            tw_stand && tw_taken < 100f && tw_clutched && !Teamwork.InLastStand(tw_hostLife));
                        if (tmate.Downed.Value) tmate.ServerRevive(1f);
                        yield return new WaitForSeconds(0.3f);

                        {
                            int ll0 = Player.Ultimates.ServerLastLight(tmate.transform.position, 5f);
                            tmate.ServerDebugInvulnerable(0f);
                            tmate.Health.ServerDamage(1e6f, tmate.transform.position + Vector3.forward);
                            yield return new WaitForSeconds(0.3f);
                            bool llDown = tmate.Downed.Value;
                            int llNone = Player.Ultimates.ServerLastLight(tmate.transform.position, 5f);
                            hostProg.ServerAddRelic(Relic.ConvergentStar);
                            hostProg.ServerAddRelic(Relic.RallyingBell);
                            int llRose = Player.Ultimates.ServerLastLight(tmate.transform.position, 5f);
                            yield return new WaitForSeconds(0.2f);
                            bool llUp = !tmate.Downed.Value;
                            hostProg.ServerRemoveRelic(Relic.ConvergentStar);
                            hostProg.ServerRemoveRelic(Relic.RallyingBell);
                            if (tmate.Downed.Value) tmate.ServerRevive(1f);
                            Log("last light", "downed " + llDown + ", without the pair " + llNone + ", with it " + llRose + " rose, up " + llUp,
                                ll0 == 0 && llDown && llNone == 0 && llRose == 1 && llUp);
                            tmate.Health.ServerSetFraction(1f);
                            yield return new WaitForSeconds(0.2f);
                        }

                        {
                            var dh = local.GetComponent<Health>();
                            var mh = tmate.Health;
                            fm.Teleport(tmate.transform.position + tw_side * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                            yield return new WaitForSeconds(0.2f);
                            dh.ServerSetFraction(1f); mh.ServerSetFraction(1f); dh.Shield.Value = 0f; mh.Shield.Value = 0f;
                            float d0 = dh.Current.Value, m0 = mh.Current.Value;
                            int sharedBy = BossBrain.ServerResolveDoom(tmate.transform.position, 60f, ulong.MaxValue);
                            float dLost = d0 - dh.Current.Value, mLost = m0 - mh.Current.Value;
                            yield return new WaitForSeconds(0.2f);
                            mh.ServerSetFraction(1f); mh.Shield.Value = 0f;
                            fm.Teleport(tmate.transform.position + tw_side * 8f + Vector3.up * 0.1f, local.transform.rotation);
                            yield return new WaitForSeconds(0.2f);
                            m0 = mh.Current.Value;
                            float d1 = dh.Current.Value;
                            int aloneBy = BossBrain.ServerResolveDoom(tmate.transform.position, 60f, ulong.MaxValue);
                            float aloneLost = m0 - mh.Current.Value;
                            bool hostSpared = Mathf.Approximately(d1, dh.Current.Value);
                            Log("shared doom", "shared by " + sharedBy + " (host -" + dLost.ToString("F0") + ", client -" + mLost.ToString("F0") + "), alone by " + aloneBy + " (-" + aloneLost.ToString("F0") + "), host spared " + hostSpared,
                                sharedBy == 2 && aloneBy == 1 && dLost > 0f && mLost > 0f && aloneLost > mLost * 1.5f && hostSpared);
                            dh.ServerSetFraction(1f); mh.ServerSetFraction(1f);

                            if (!Application.isBatchMode)
                            {
                                var look = Art.ViewCamera.Current != null ? Art.ViewCamera.Current.transform.forward : local.transform.forward;
                                look.y = 0f; look = look.sqrMagnitude > 0.01f ? look.normalized : Vector3.forward;
                                var across = Vector3.Cross(Vector3.up, look);
                                var eye = local.transform.position;
                                var t1 = DungeonDirector.Instance.ServerDebugSpawn("skeleton", eye + look * 4.5f + across * 1.6f, false);
                                var t2 = DungeonDirector.Instance.ServerDebugSpawn("skeleton", eye + look * 4.5f - across * 1.6f, false);
                                Debug.Log("[Smoke] coop shot: twins at " + (t1 != null ? Vector3.Distance(eye, t1.transform.position).ToString("F1") : "-") + " / " + (t2 != null ? Vector3.Distance(eye, t2.transform.position).ToString("F1") : "-") + " m");
                                if (t1 != null && t2 != null)
                                {
                                    t1.ServerStun(10f); t2.ServerStun(10f);
                                    EnemyBrain.ServerBind(t1, t2);

                                    var ag1 = t1.GetComponent<UnityEngine.AI.NavMeshAgent>();
                                    var ag2 = t2.GetComponent<UnityEngine.AI.NavMeshAgent>();
                                    var spot1 = eye + look * 5f + across * 1.6f;
                                    var spot2 = eye + look * 5f - across * 1.6f;
                                    if (ag1 != null && ag1.enabled) ag1.Warp(spot1); else t1.transform.position = spot1;
                                    if (ag2 != null && ag2.enabled) ag2.Warp(spot2); else t2.transform.position = spot2;
                                    yield return new WaitForSeconds(2.5f);
                                    Art.DoomMark.Attach(t1.transform, BossBrain.DoomRadius, 3f, BossBrain.DoomColor);
                                    yield return new WaitForSeconds(1.6f);
                                    var shotCam = Art.ViewCamera.Current;
                                    if (shotCam != null)
                                    {
                                        var cf = shotCam.transform.forward; cf.y = 0f; cf = cf.sqrMagnitude > 0.01f ? cf.normalized : Vector3.forward;
                                        var cr = Vector3.Cross(Vector3.up, cf);
                                        var floor = new Vector3(shotCam.transform.position.x, local.transform.position.y, shotCam.transform.position.z);
                                        if (ag1 != null && ag1.enabled) ag1.Warp(floor + cf * 5f + cr * 1.6f); else t1.transform.position = floor + cf * 5f + cr * 1.6f;
                                        if (ag2 != null && ag2.enabled) ag2.Warp(floor + cf * 5f - cr * 1.6f); else t2.transform.position = floor + cf * 5f - cr * 1.6f;
                                        yield return new WaitForSeconds(0.3f);
                                    }
                                    if (shotCam != null)
                                        Debug.Log("[Smoke] coop shot: twin 1 alive " + t1.GetComponent<Health>().IsAlive + " at view " + shotCam.WorldToViewportPoint(t1.transform.position + Vector3.up) +
                                            ", twin 2 alive " + t2.GetComponent<Health>().IsAlive + " at view " + shotCam.WorldToViewportPoint(t2.transform.position + Vector3.up) + ", cam " + shotCam.transform.position + " host " + local.transform.position);
                                    yield return new WaitForEndOfFrame();
                                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath, "..", "coop.png"));
                                    yield return new WaitForSeconds(0.3f);
                                    t1.GetComponent<Health>().ServerDamage(1e6f, t1.transform.position);
                                    t2.GetComponent<Health>().ServerDamage(1e6f, t2.transform.position);
                                }
                            }
                        }

                        var grudgeFoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", tmate.transform.position + Vector3.forward * 2f, false);
                        yield return new WaitForSeconds(0.3f);
                        bool avenged = false, marked = false;
                        if (grudgeFoe != null)
                        {
                            int before = Teamwork.ServerAvenged;
                            var gh = grudgeFoe.GetComponent<Health>();
                            tmate.Health.ServerDamage(1e6f, grudgeFoe.transform.position, grudgeFoe.NetworkObjectId);
                            yield return new WaitForSeconds(0.3f);
                            marked = gh.Marked.Value;
                            gh.ServerDamage(1e6f, gh.transform.position, local.NetworkObjectId);
                            yield return new WaitForSeconds(0.3f);
                            avenged = Teamwork.ServerAvenged > before;
                        }
                        Log("vengeance", "downed by a skeleton: marked " + marked + ", avenged " + avenged, marked && avenged);
                        if (tmate.Downed.Value) tmate.ServerRevive(1f);
                        yield return new WaitForSeconds(0.3f);

                        Teamwork.ServerFloorStarted();
                        var honourFoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 3f, false);
                        yield return new WaitForSeconds(0.3f);
                        if (honourFoe != null) honourFoe.GetComponent<Health>().ServerDamage(1e6f, honourFoe.transform.position, local.NetworkObjectId);
                        yield return new WaitForSeconds(0.3f);
                        var honours = Teamwork.ServerFloorHonours();
                        Log("floor honours", string.Join(" | ", honours), honours.Exists(l => l.StartsWith("BUTCHER: " + local.name)));

                        local.GetComponent<Health>().ServerDamage(1e6f, local.transform.position + Vector3.forward);
                        yield return new WaitForSeconds(0.4f);
                        Teamwork.DebugWatch(tmate);
                        yield return null;
                        yield return null;
                        var watchCam = Art.ViewCamera.Current;
                        if (!Application.isBatchMode)
                        {
                            yield return new WaitForSeconds(0.6f);
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath, "..", "spectate.png"));
                            yield return null;
                        }
                        float gap = watchCam != null ? Vector3.Distance(Teamwork.LastWatchCamera, tmate.transform.position + Vector3.up * 1.7f) : 99f;
                        bool hostDown = local.GetComponent<PlayerLife>().Downed.Value;
                        local.GetComponent<PlayerLife>().ServerRevive(1f);
                        yield return new WaitForSeconds(0.3f);
                        Log("spectate while down", "host down " + hostDown + ", camera " + gap.ToString("F1") + " m from the ally's head, released " + (Teamwork.Watching == null),
                            hostDown && gap < 4f && Teamwork.Watching == null);
                    }
                }

                {
                    var entMate = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject && pl.Targetable);
                    if (entMate != null)
                    {
                        var entMid = (local.transform.position + entMate.transform.position) / 2f;
                        var e1 = DungeonDirector.Instance.ServerDebugSpawn("entling", entMid + Vector3.forward * 6f, false) as EntlingBrain;
                        var e2 = DungeonDirector.Instance.ServerDebugSpawn("entling", entMid + Vector3.forward * 6.5f, false) as EntlingBrain;
                        yield return new WaitForSeconds(0.6f);
                        string q1 = e1 != null && e1.Quarry != null ? e1.Quarry.name : "none", q2 = e2 != null && e2.Quarry != null ? e2.Quarry.name : "none";
                        Log("entlings one each", "first after " + q1 + ", second after " + q2, e1 != null && e2 != null && e1.Quarry != null && e2.Quarry != null && e1.Quarry != e2.Quarry);
                        if (e1 != null && e1.IsSpawned) e1.NetworkObject.Despawn();
                        if (e2 != null && e2.IsSpawned) e2.NetworkObject.Despawn();
                        yield return new WaitForSeconds(0.2f);
                    }
                }

                var otherLife = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject);
                if (otherLife != null)
                {
                    var safeAt = layout.PlayerSpawnFor(local.OwnerClientId);
                    otherLife.Health.ServerDamage(1e6f, otherLife.transform.position + Vector3.forward);
                    yield return new WaitForSeconds(0.3f);
                    bool wentDown = otherLife.Downed.Value;
                    otherLife.ServerBleedOut();
                    yield return new WaitForSeconds(0.4f);
                    var skullT = SoulSkull.For(otherLife.NetworkObjectId);
                    bool noFRevive = PlayerLife.DownedNear(otherLife.transform.position, local.GetComponent<PlayerLife>()) == null;
                    if (skullT != null)
                    {
                        local.GetComponent<PlayerProgress>().ServerDebugRemoveRelic(Relic.LamplightersOil);

                        local.GetComponent<PlayerLife>().ServerDebugInvulnerable(8f);
                        skullT.ServerDebugCarry(local.GetComponent<PlayerProgress>());
                        yield return new WaitForSeconds(0.2f);
                        bool slowed = SoulSkull.IsCarrying(local.NetworkObjectId) && !local.GetComponent<PlayerLife>().CanAct;
                        var way = layout.WaystonePosition;
                        fm.Teleport(way + (layout.StartRoom.Center - way).normalized * 1.5f + Vector3.up * 0.1f, local.transform.rotation);
                        for (float t = 0f; t < 6f && otherLife.Downed.Value; t += 0.1f)
                        {
                            local.GetComponent<Health>().ServerSetFraction(1f);
                            yield return new WaitForSeconds(0.1f);
                        }
                        yield return new WaitForSeconds(0.3f);
                        string skullWhy = skullT != null ? ", carried " + skullT.Carried + ", rite " + skullT.Ritual.Value.ToString("F1") + ", " + Vector3.Distance(skullT.transform.position, layout.WaystonePosition).ToString("F1") + " m from the waystone, me " + Vector3.Distance(local.transform.position, layout.WaystonePosition).ToString("F1") + " m" : "";
                        Log("soul skull", "down " + wentDown + ", skull " + (skullT != null) + ", F-revive blocked " + noFRevive + ", carrying slows " + slowed + ", returned " + !otherLife.Downed.Value + skullWhy,
                            wentDown && noFRevive && slowed && !otherLife.Downed.Value && SoulSkull.For(otherLife.NetworkObjectId) == null);
                    }
                    else Log("soul skull", "no skull spawned (down " + wentDown + ")", false);
                    foreach (var pl in PlayerLife.All) { if (pl.Downed.Value) pl.ServerRevive(1f); pl.Health.ServerSetFraction(1f); }
                    fm.Teleport(safeAt, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                }

                var champ = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => e.IsChampion && !e.IsDead);
                if (champ != null)
                {
                    int sealsBefore = DungeonDirector.Instance.SealCount;
                    champ.GetComponent<Health>().ServerDamage(1e6f, champ.transform.position, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.3f);
                    Log("champion seal", "seals " + sealsBefore + " -> " + DungeonDirector.Instance.SealCount + " (bits " + DungeonDirector.Instance.Seals.Value + ")",
                        (DungeonDirector.Instance.Seals.Value & (1 << layout.Depth)) != 0);
                }

                var pageT = FindObjectsByType<LorePage>(FindObjectsSortMode.None).FirstOrDefault();
                if (pageT != null)
                {
                    int before = UI.Journal.Count;
                    pageT.DebugRead();
                    Log("journal page", "page " + pageT.Index.Value + " '" + UI.Journal.Entries[pageT.Index.Value].Title + "', journal " + before + " -> " + UI.Journal.Count,
                        UI.Journal.Has(pageT.Index.Value) && UI.Journal.Entries[pageT.Index.Value].Floor == Mathf.Clamp(layout.Depth, 0, 3));
                }
                else Log("journal page", "no lectern on this floor", false);

                {
                    var pouch = local.GetComponent<Flasks>();
                    var ph = local.GetComponent<Health>();
                    if (pouch != null)
                    {
                        System.Func<float, Vector3, float> potionWard = (d, f) => 0f;
                        ph.IncomingModifiers.Insert(0, potionWard);

                        byte petWas = local.PetKind.Value;
                        local.PetKind.Value = 0;
                        ph.ServerSetFraction(0.4f);

                        string healer = null;
                        System.Action<Health, float> spyHeal = (hh, amt) => { if (hh == ph && healer == null) healer = amt.ToString("F1") + " from " + new System.Diagnostics.StackTrace(1, false).ToString().Replace(System.Environment.NewLine, " < "); };
                        Health.AnyHealed += spyHeal;
                        yield return new WaitForSeconds(1.5f);
                        Health.AnyHealed -= spyHeal;
                        bool noRegen = ph.Fraction <= 0.401f;
                        if (healer != null) Debug.Log("[Smoke] potion pouch healer: " + healer);
                        local.PetKind.Value = petWas;
                        pouch.ServerAdd(Flasks.Kind.Health, 10);
                        bool capped = pouch.Count(Flasks.Kind.Health) == Flasks.Max;
                        pouch.ServerDebugDrink(Flasks.Kind.Health);
                        yield return new WaitForSeconds(Flasks.HealSeconds + 0.4f);
                        float after = ph.Fraction;
                        Log("potion pouch", "no regen " + noRegen + ", capped at " + pouch.Count(Flasks.Kind.Health) + "+1, hp 40% -> " + Mathf.RoundToInt(after * 100f) + "%",
                            noRegen && capped && after >= 0.8f && pouch.Count(Flasks.Kind.Health) == Flasks.Max - 1);
                        ph.IncomingModifiers.Remove(potionWard);
                        ph.ServerSetFraction(1f);
                    }
                }

                {
                    var ip = local.GetComponent<PlayerProgress>();
                    var wornBefore = ip.Armor.Value;
                    var spare = new GearItem(GearId.KingsguardHauberk, 1, 0);
                    bool stowed = ip.ServerStow(spare) && ip.ServerStow(new GearItem(GearId.LuckyKnucklebone, 0, 0));
                    int n0 = ip.BagCount;
                    ip.BagEquipRpc(n0 - 2);
                    yield return new WaitForSeconds(0.2f);
                    bool swapped = ip.Armor.Value.Equals(spare) && (wornBefore.IsEmpty ? ip.BagCount == n0 - 1 : ip.BagCount == n0);
                    int embers0 = ip.Embers.Value;

                    int bagHeld = ip.BagCount;
                    ip.BagScrapRpc(ip.BagCount - 1);
                    yield return new WaitForSeconds(0.2f);
                    bool scrapped = ip.BagCount == bagHeld && ip.Embers.Value == embers0;
                    int drops0 = FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
                    ip.UnequipRpc(0);
                    yield return new WaitForSeconds(0.2f);
                    bool off = ip.Armor.Value.IsEmpty && ip.BagCount > 0;
                    ip.BagDropRpc(ip.BagCount - 1);
                    yield return new WaitForSeconds(0.3f);
                    bool dropped = FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length > drops0;

                    bool shared = FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Any(gd => gd.Shared);
                    Log("inventory", "stowed " + stowed + ", wore from pack " + swapped + ", no scrapping away from the anvil " + scrapped + ", took off " + off + ", dropped " + dropped + " for anyone " + shared,
                        stowed && swapped && scrapped && off && dropped && shared);
                    foreach (var gd in FindObjectsByType<GearDrop>(FindObjectsSortMode.None)) if (gd.NetworkObject.IsSpawned && (gd.For.Value == local.OwnerClientId || gd.Shared)) gd.NetworkObject.Despawn();
                    for (int guard = 0; ip.BagCount > 0 && guard < 40; guard++) { ip.BagDropRpc(0); yield return null; }
                    yield return new WaitForSeconds(0.2f);
                    foreach (var gd in FindObjectsByType<GearDrop>(FindObjectsSortMode.None)) if (gd.NetworkObject.IsSpawned && (gd.For.Value == local.OwnerClientId || gd.Shared)) gd.NetworkObject.Despawn();
                    if (!wornBefore.IsEmpty) ip.ServerEquip(wornBefore);
                }

                var relT = Reliquary.Current;
                if (relT != null)
                {
                    var lprog = local.GetComponent<PlayerProgress>();
                    var lfm2 = local.GetComponent<FirstPersonMotor>();
                    int goldBefore = lprog.Gold.Value;
                    relT.ServerDebugCarry(lprog);
                    yield return new WaitForSeconds(0.2f);
                    float speedMul = lprog.SpeedMultiplier;
                    var lh = local.GetComponent<Health>();
                    float relShield = lh.Shield.Value;
                    lh.Shield.Value = 0f;
                    bool scripted = false;
                    System.Func<float, Vector3, float> onlyScripted = (d, f) => scripted ? d : 0f;
                    lh.IncomingModifiers.Insert(0, onlyScripted);
                    scripted = true;
                    lh.ServerDamage(lh.Max.Value * 0.06f, local.transform.position + local.transform.forward * 2f);
                    scripted = false;
                    yield return new WaitForSeconds(0.2f);
                    float integ = relT.Integrity.Value;
                    bool stillCarried = relT.Carried;
                    var way2 = layout.WaystonePosition;
                    lfm2.Teleport(way2 + (layout.StartRoom.Center - way2).normalized * 1.5f + Vector3.up * 0.1f, local.transform.rotation);

                    for (float t = 0f; t < 6f && Reliquary.Current != null; t += 0.1f) { lh.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    lh.IncomingModifiers.Remove(onlyScripted);
                    Log("reliquary", "shield before the hit " + relShield.ToString("F0") + ", speed x" + speedMul.ToString("F2") + ", integrity after a hit " + integ.ToString("F0") + "%, still carried " + stillCarried +
                        ", delivered " + (Reliquary.Current == null) + ", gold " + goldBefore + " -> " + lprog.Gold.Value
                        + (Reliquary.Current != null ? " (carried " + Reliquary.Current.Carried + ", rite " + Reliquary.Current.Ritual.Value.ToString("F1") + ", me " + Vector3.Distance(local.transform.position, layout.WaystonePosition).ToString("F1") + " m from the waystone)" : ""),
                        speedMul < 0.75f && integ < 100f && stillCarried && Reliquary.Current == null && lprog.Gold.Value > goldBefore);
                    Log("reliquary hallows", "floor hallowed " + DungeonDirector.Instance.Hallowed.Value, DungeonDirector.Instance.Hallowed.Value);
                    lfm2.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                    lh.ServerSetFraction(1f);
                }

                var farRoom = layout.Rooms.Where(r => r.Kind == RoomKind.Combat).OrderBy(r => r.Feature == RoomFeature.None ? 0 : 1)
                    .ThenByDescending(r => Vector3.Distance(r.Center, layout.StartRoom.Center)).FirstOrDefault();
                if (farRoom != null)
                {
                    var lfm = local.GetComponent<FirstPersonMotor>();
                    var stand = farRoom.Center + Vector3.up * 0.1f;

                    bool longX = farRoom.Size.x > farRoom.Size.y;
                    float reach = Mathf.Clamp((longX ? farRoom.Size.x : farRoom.Size.y) / 2f - 2.5f, 5.5f, 9f);
                    var mAt = farRoom.Center + (longX ? Vector3.right : Vector3.forward) * reach;
                    if (UnityEngine.AI.NavMesh.SamplePosition(mAt, out var mh, 3f, UnityEngine.AI.NavMesh.AllAreas)) mAt = mh.position;

                    bool clearLine = false;
                    foreach (var dirM in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, new Vector3(1f, 0f, 1f).normalized, new Vector3(-1f, 0f, 1f).normalized, new Vector3(1f, 0f, -1f).normalized, new Vector3(-1f, 0f, -1f).normalized })
                    foreach (float rf in new[] { 1f, 0.8f })
                    {
                        if (clearLine) break;
                        var cand = farRoom.Center + dirM * reach * rf;
                        if (!UnityEngine.AI.NavMesh.SamplePosition(cand, out var ch2, 3f, UnityEngine.AI.NavMesh.AllAreas) || Vector3.Distance(Flat3(stand), Flat3(ch2.position)) < 5f) continue;
                        bool blockedM = false;
                        foreach (var hit in Physics.RaycastAll(stand + Vector3.up * 1.5f, (ch2.position + Vector3.up * 1.2f) - (stand + Vector3.up * 1.5f), Vector3.Distance(stand, ch2.position), ~0, QueryTriggerInteraction.Ignore))
                            if (hit.collider.GetComponentInParent<Health>() == null) { blockedM = true; break; }
                        if (!blockedM) { mAt = ch2.position; clearLine = true; }
                    }
                    lfm.Teleport(stand, Quaternion.LookRotation(mAt - stand));
                    yield return new WaitForSeconds(0.3f);
                    var mourner = clearLine ? DungeonDirector.Instance.ServerDebugSpawnMourner(mAt, stand - mAt) as MournerBrain : null;
                    if (!clearLine) Log("mourner", "skipped: no clear line of sight in this room's layout", true);
                    else if (mourner != null)
                    {
                        mourner.ServerAggroNearest();

                        yield return new WaitForSeconds(0.3f);
                        var settled = mourner.transform.position;
                        int unseenTicks = 0;
                        for (float mw = 0f; mw < 1.2f; mw += 0.05f)
                        {
                            yield return new WaitForSeconds(0.05f);
                            if (!mourner.Seen.Value) unseenTicks++;
                        }
                        float watchedMove = Vector3.Distance(mourner.transform.position, settled);
                        bool frozen = mourner.Seen.Value;
                        var lookAway = stand - mAt; lookAway.y = 0f;
                        lfm.Teleport(stand, Quaternion.LookRotation(lookAway));
                        for (int k = 0; k < 30; k++) { local.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        float unseenMove = Vector3.Distance(mourner.transform.position, mAt);
                        Log("mourner", "watched: seen " + frozen + " (unseen ticks " + unseenTicks + "), moved " + watchedMove.ToString("F2") + " m; unwatched moved " + unseenMove.ToString("F1") + " m (seen now " + mourner.Seen.Value +
                            ", agent " + (mourner.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled ? "on" : "off") + ", watchers " + string.Join(",", PlayerLife.All.Where(pl => pl != null).Select(pl => pl.name + "@" + Vector3.Distance(pl.transform.position, mourner.transform.position).ToString("F0"))) + ")",
                            frozen && watchedMove < 0.8f && unseenMove > 2f);
                        mourner.GetComponent<Health>().ServerDamage(1e6f, mourner.transform.position);
                    }
                    lfm.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                    local.GetComponent<Health>().ServerSetFraction(1f);
                    yield return new WaitForSeconds(0.2f);
                }
            }

            if (net.IsServer && net.IsHost)
            {
                int agentsOnMesh = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)
                    .Count(e => !e.IsDead && e.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh);

                int living = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Count(e => !e.IsDead);
                Log("navmesh agents", agentsOnMesh + " / " + living, agentsOnMesh == living);

                int liveBefore = Arrows.LiveFrom(local.NetworkObjectId);
                Arrows.ServerFire(local.transform.position + Vector3.up * 30f, Vector3.up, 0f, Team.Enemies, local.NetworkObjectId, 30f, null, false, 4f);
                yield return new WaitForSeconds(0.35f);
                Log("range", "a 4 m shot after 10 m of flight: mine in flight " + liveBefore + " -> " + Arrows.LiveFrom(local.NetworkObjectId) + ", farsight/temper multiplier " + local.GetComponent<PlayerProgress>().RangeMultiplier.ToString("F2"),
                    Arrows.LiveFrom(local.NetworkObjectId) <= liveBefore);

                var doorPath = new UnityEngine.AI.NavMeshPath();
                var closedGates = FindObjectsByType<Portcullis>(FindObjectsSortMode.None).Where(g => g.Closed.Value).Select(g => g.transform.position).ToList();
                var doorsAll = FindObjectsByType<SwingDoor>(FindObjectsSortMode.None).Where(d => !closedGates.Any(g => (g - d.transform.position).sqrMagnitude < 4f * 4f)).ToArray();
                int doorsThrough = 0;
                foreach (var d in doorsAll)
                {
                    var roomSide = layout.RoomAt(d.transform.position, 1.5f);
                    var inward = roomSide != null ? Vector3.ProjectOnPlane(roomSide.Center - d.transform.position, Vector3.up).normalized : d.transform.forward;
                    if (UnityEngine.AI.NavMesh.SamplePosition(d.transform.position + inward * 2f, out var ah, 1.5f, UnityEngine.AI.NavMesh.AllAreas)
                        && UnityEngine.AI.NavMesh.SamplePosition(d.transform.position - inward * 2.2f, out var bh2, 1.5f, UnityEngine.AI.NavMesh.AllAreas)
                        && UnityEngine.AI.NavMesh.CalculatePath(ah.position, bh2.position, UnityEngine.AI.NavMesh.AllAreas, doorPath)
                        && doorPath.status == UnityEngine.AI.NavMeshPathStatus.PathComplete && doorPath.corners.Length > 0 && PathLength(doorPath) < 12f) doorsThrough++;
                    else Debug.Log("[Smoke] door not passable at " + d.transform.position + " room " + (roomSide != null ? roomSide.Id + " " + roomSide.Feature + (roomSide.AnnexHost != null ? " annex" : "") + (roomSide.Under ? " under" : "") : "none"));
                }
                Log("doors passable", doorsThrough + " / " + doorsAll.Length + " doorways walkable straight through", doorsThrough == doorsAll.Length);

                int stuck = 0;
                foreach (var ch in FindObjectsByType<Chest>(FindObjectsSortMode.None))
                {
                    var hitsC = Physics.OverlapBox(ch.transform.position + Vector3.up * 0.6f, new Vector3(0.5f, 0.38f, 0.32f), ch.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
                    if (hitsC.Any(c => !c.transform.IsChildOf(ch.transform) && c.GetComponentInParent<Health>() == null && c.GetComponentInParent<Interactable>() == null && c.GetComponentInParent<CharacterController>() == null)) stuck++;
                }
                Log("chests clear", stuck + " chest(s) overlapping walls or props", stuck == 0);
            }

            if (net.IsServer && local != null)
            {
                int sideRooms = layout.Rooms.Count(r => r.Kind == RoomKind.Side && !r.Special);
                var chests = FindObjectsByType<Chest>(FindObjectsSortMode.None);
                int urns = FindObjectsByType<Breakable>(FindObjectsSortMode.None).Count(b => b.Type.Value == Breakable.Kind.Urn);
                Log("dungeon objects", chests.Length + " chests for " + sideRooms + " side rooms, " + urns + " urns, " +
                    FindObjectsByType<SpikeTrap>(FindObjectsSortMode.None).Length + " traps", chests.Length == sideRooms + DungeonDirector.Instance.VaultChestCount + layout.Rooms.Sum(r => r.Holes.Count(hh => !hh.Breach && !hh.Lever)) - CacheDraughts(layout) + 2 * layout.Rooms.Count(r => r.Cellar) + layout.Rooms.Count(r => r.Feature == RoomFeature.Belfry && r.FeatureSpots.Count > 0)
                    + layout.Rooms.Where(r => r.Feature == RoomFeature.Descent && r.FeatureSpots.Count >= 3).Sum(r => DungeonDirector.Act(layout.Depth) >= DungeonDirector.DescentDeepChestAct ? 3 : 2) + layout.Rooms.Count(r => r.AnnexHost != null && r.FeatureSpots.Count > 0) && urns > 0);
                if (chests.Length > 0)
                {
                    int dropsBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;

                    var seenDrops = new System.Collections.Generic.HashSet<LootDrop>(FindObjectsByType<LootDrop>(FindObjectsSortMode.None));
                    var chestProg = local.GetComponent<PlayerProgress>();
                    int goldBeforeChest = chestProg.GoldEarned.Value;
                    var cmotor = local.GetComponent<FirstPersonMotor>();
                    cmotor.Teleport(chests[0].transform.position + chests[0].transform.forward * 2f, local.transform.rotation);
                    yield return new WaitForSeconds(0.3f);
                    chests[0].UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.3f);
                    int dropsAfter = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                    int newDrops = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Count(dr => !seenDrops.Contains(dr));
                    int goldGained = chestProg.GoldEarned.Value - goldBeforeChest;
                    Log("open chest", "opened " + chests[0].Opened.Value + ", drops " + dropsBefore + " -> " + dropsAfter + " (" + newDrops + " new, +" + goldGained + " gold taken)", chests[0].Opened.Value && (newDrops > 0 || goldGained > 0));
                    cmotor.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                    var keyPouch = local.GetComponent<Flasks>();
                    yield return new WaitForSeconds(0.3f);
                    var kmotor = local.GetComponent<FirstPersonMotor>();
                    var kHome = local.transform.position;
                    var coffer = DungeonDirector.Instance.ServerDebugChest(kHome + local.transform.right * 3f, Quaternion.LookRotation(-local.transform.right));
                    var carrier = DungeonDirector.Instance.ServerDebugSpawn("skeleton", kHome + local.transform.forward * 4f, false, calm: true);
                    if (coffer != null && carrier != null)
                    {
                        keyPouch.ServerClearKeys();
                        coffer.ServerSetLock(KeyKind.Iron);
                        carrier.ServerGiveKey(KeyKind.Iron);
                        yield return null;
                        kmotor.Teleport(coffer.transform.position + coffer.transform.forward * 1.6f, Quaternion.LookRotation(-coffer.transform.forward));
                        yield return new WaitForSeconds(0.3f);
                        coffer.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        bool heldShut = !coffer.Opened.Value && coffer.LockKind == KeyKind.Iron;
                        for (float t = 0f; t < 4f && carrier != null && !carrier.IsDead; t += 0.2f)
                        {
                            carrier.GetComponent<Health>().ServerDamage(1e6f, carrier.transform.position + Vector3.forward, local.NetworkObjectId);
                            yield return new WaitForSeconds(0.2f);
                        }
                        yield return new WaitForSeconds(0.2f);
                        var keyDrop = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).FirstOrDefault(d => d.Kind.Value == LootKind.Key && d.Amount.Value == (int)KeyKind.Iron);
                        int keyDrops = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Count(d => d.Kind.Value == LootKind.Key);
                        var finder = PlayerLife.All.Select(pl => pl != null ? pl.GetComponent<Flasks>() : null).FirstOrDefault(f => f != null && f != keyPouch && f.HasKey(KeyKind.Iron));
                        bool keyFound = keyDrop != null || finder != null;
                        if (finder != null) finder.ServerClearKeys();
                        if (keyDrop != null) keyDrop.NetworkObject.Despawn();
                        bool took = keyPouch.ServerGiveKey(KeyKind.Iron), refusedTwice = !keyPouch.ServerGiveKey(KeyKind.Iron);
                        var before = new System.Collections.Generic.HashSet<LootDrop>(FindObjectsByType<LootDrop>(FindObjectsSortMode.None));
                        keyPouch.CurioSlot.Value = 0;
                        int embersBefore = FindObjectsByType<PlayerProgress>(FindObjectsSortMode.None).Sum(pp => pp.Embers.Value);
                        coffer.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.4f);
                        var hoard = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Where(d => !before.Contains(d)).ToArray();
                        bool curioIn = hoard.Any(d => d.Kind.Value == LootKind.Curio) || keyPouch.CurioHeld != Curio.None, emberIn = hoard.Any(d => d.Kind.Value == LootKind.Embers) || FindObjectsByType<PlayerProgress>(FindObjectsSortMode.None).Sum(pp => pp.Embers.Value) > embersBefore;
                        Log("locked coffer", "shut without the key " + heldShut + ", carrier dropped it " + keyFound + (finder != null ? " (an ally took it)" : "") + " (carrier " + (carrier == null ? "gone" : "dead " + carrier.IsDead + ", key " + carrier.KeyHeld) + ", key drops " + keyDrops + ")" + ", one of each kind " + (took && refusedTwice) + ", opened " + coffer.Opened.Value + ", key spent " + !keyPouch.HasKey(KeyKind.Iron) + ", curio " + curioIn + ", embers " + emberIn,
                            heldShut && keyFound && took && refusedTwice && coffer.Opened.Value && !keyPouch.HasKey(KeyKind.Iron) && curioIn && emberIn);
                        foreach (var d in hoard) if (d != null && d.IsSpawned) d.NetworkObject.Despawn();
                        kmotor.Teleport(kHome + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.3f);
                    }
                    else Log("locked coffer", "no chest or carrier to test (chest " + (coffer != null) + ", carrier " + (carrier != null) + ")", false);

                    keyPouch.CurioSlot.Value = 0;
                    var cAhead = local.transform.position + local.transform.forward * 6f;
                    var plate = SpikeTrap.All.OrderBy(t => Vector3.Distance(t.transform.position, local.transform.position)).FirstOrDefault();
                    bool lanternOk = keyPouch.ServerGiveCurio(Curio.GraveLantern), plateSeen = true;
                    if (plate != null)
                    {
                        kmotor.Teleport(plate.transform.position + Vector3.up * 0.1f + Vector3.forward * 3f, local.transform.rotation);
                        yield return new WaitForSeconds(0.2f);
                        plate.Hidden.Value = true;
                    }
                    keyPouch.ServerUseCurio(cAhead);
                    yield return new WaitForSeconds(0.7f);
                    if (plate != null) plateSeen = !plate.Hidden.Value;
                    bool lit = keyPouch.LanternLit, oneLeft = keyPouch.CurioCharges.Value == 1;
                    keyPouch.LanternUntil.Value = 0;
                    kmotor.Teleport(kHome + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.3f);

                    keyPouch.CurioSlot.Value = 0;
                    var bellFoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", kHome + local.transform.forward * 7f, false, calm: true);
                    keyPouch.ServerGiveCurio(Curio.DrownedBell);
                    keyPouch.ServerUseCurio(kHome + local.transform.right * 5f);
                    yield return new WaitForSeconds(Curios.Flight + 1.3f);
                    bool bellLured = bellFoe != null && bellFoe.Lured;

                    keyPouch.CurioSlot.Value = 0;
                    var waspFoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", kHome + local.transform.forward * 5f, false, calm: true);
                    bool stungAll = false, keyShaken = false;
                    if (waspFoe != null)
                    {
                        waspFoe.ServerGiveKey(KeyKind.Bone);
                        var wh = waspFoe.GetComponent<Health>();
                        float w0 = wh.Current.Value;
                        keyPouch.ServerGiveCurio(Curio.GraveWasps);
                        keyPouch.ServerUseCurio(waspFoe.transform.position);
                        yield return new WaitForSeconds(Curios.Flight + 1.2f);
                        keyShaken = waspFoe.KeyHeld == KeyKind.None && FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Any(d => d.Kind.Value == LootKind.Key && d.Amount.Value == (int)KeyKind.Bone);
                        stungAll = wh.Current.Value < w0 && waspFoe.Lured;
                    }

                    keyPouch.CurioSlot.Value = 0;
                    keyPouch.ServerGiveCurio(Curio.SaintsFinger);
                    bool fingerHeld = !keyPouch.ServerUseCurio(kHome) && keyPouch.CurioHeld == Curio.SaintsFinger;

                    keyPouch.CurioSlot.Value = 0;
                    float tallyBefore = DungeonDirector.Instance.TallyArriveAfter.Value;
                    keyPouch.ServerGiveCurio(Curio.TallymansCoin);
                    bool paid = keyPouch.ServerUseCurio(kHome) && DungeonDirector.Instance.TallyArriveAfter.Value >= tallyBefore + Curios.CoinSeconds - 0.5f && keyPouch.CurioHeld == Curio.None;
                    DungeonDirector.Instance.TallyArriveAfter.Value = tallyBefore;
                    Log("curios", "lantern took " + lanternOk + ", lit " + lit + ", charge left " + oneLeft + ", plate shown " + plateSeen + (plate == null ? " (no plate)" : "") + ", bell lured " + bellLured + ", wasps stung and routed " + stungAll + ", shook the key loose " + keyShaken + ", finger kept with no one down " + fingerHeld + ", coin paid " + paid,
                        lanternOk && lit && oneLeft && plateSeen && bellLured && stungAll && keyShaken && fingerHeld && paid);
                    keyPouch.CurioSlot.Value = 0;
                    foreach (var d in FindObjectsByType<LootDrop>(FindObjectsSortMode.None)) if (d.Kind.Value == LootKind.Key && d.IsSpawned) d.NetworkObject.Despawn();
                    foreach (var f in new[] { bellFoe, waspFoe }) if (f != null && f.IsSpawned) f.NetworkObject.Despawn();

                    var mirrorFoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", kHome + local.transform.forward * 6f, false, calm: true);
                    bool raisedOk = false, spared = false, struckBack = false, watchedBehind = false, blindBehind = false;
                    if (mirrorFoe != null)
                    {
                        yield return new WaitForSeconds(0.3f);
                        mirrorFoe.ServerStun(4f);
                        var mh = mirrorFoe.GetComponent<Health>();
                        var meHp = local.GetComponent<Health>();
                        var meLife = local.GetComponent<PlayerLife>();
                        keyPouch.ServerGiveCurio(Curio.MirrorShard);
                        raisedOk = keyPouch.ServerUseCurio(kHome) && keyPouch.MirrorRaised && keyPouch.CurioCharges.Value == 1;
                        float foe0 = mh.Current.Value, me0 = meHp.Current.Value;
                        var shotFrom = mh.Center + (meHp.Center - mh.Center).normalized * 0.8f;
                        Arrows.ServerFire(shotFrom, meHp.Center - shotFrom, 15f, Team.Players, mirrorFoe.NetworkObjectId, 14f);
                        yield return new WaitForSeconds(1.2f);
                        spared = meHp.Current.Value >= me0;
                        struckBack = mh == null || mh.Current.Value < foe0;
                        if (mh != null && mh.IsAlive)
                        {
                            var away = local.transform.position - mh.transform.position;
                            away.y = 0f;
                            kmotor.Teleport(local.transform.position, Quaternion.LookRotation(away));
                            watchedBehind = MournerBrain.Watches(meLife, mh);
                            keyPouch.MirrorUntil.Value = 0;
                            blindBehind = !MournerBrain.Watches(meLife, mh);
                        }
                        else watchedBehind = blindBehind = true;
                        keyPouch.MirrorUntil.Value = 0;
                        if (mirrorFoe != null && mirrorFoe.IsSpawned) mirrorFoe.NetworkObject.Despawn();
                    }
                    Log("mirror shard", "raised " + raisedOk + ", spared " + spared + ", the bolt flew back " + struckBack + ", watched behind " + watchedBehind + ", blind behind when lowered " + blindBehind,
                        raisedOk && spared && struckBack && watchedBehind && blindBehind);

                    keyPouch.CurioSlot.Value = 0;
                    kmotor.Teleport(kHome + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                    var stone = DungeonDirector.Layout.WaystonePosition;
                    var chalkEye = kHome + Vector3.up * 1.5f;
                    bool wallFound = false, drawn = false, spent = false, crossed = false, once = false;
                    Vector3 wallPoint = default, wallFace = default;
                    for (int a = 0; a < 16 && !wallFound; a++)
                    {
                        var d = Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward;
                        if (!Physics.Raycast(chalkEye, d, out var wh, 12f, ~0, QueryTriggerInteraction.Ignore) || wh.distance < 2.6f) continue;
                        if (Mathf.Abs(wh.normal.y) > 0.3f || wh.collider.GetComponentInParent<Health>() != null || wh.collider.GetComponentInParent<Interactable>() != null) continue;
                        if (Vector3.Distance(wh.point, stone) < 5f) continue;
                        wallPoint = wh.point;
                        wallFace = new Vector3(wh.normal.x, 0f, wh.normal.z).normalized;
                        wallFound = true;
                    }
                    if (wallFound)
                    {
                        var standAt = new Vector3(wallPoint.x, kHome.y, wallPoint.z) + wallFace * 2.5f;
                        kmotor.Teleport(standAt + Vector3.up * 0.1f, Quaternion.LookRotation(-wallFace));
                        yield return new WaitForSeconds(0.25f);
                        keyPouch.ServerGiveCurio(Curio.ChalkOfPassage);
                        int doorsBefore = keyPouch.OpenChalkDoors;
                        drawn = keyPouch.ServerUseCurio(local.transform.position + Vector3.up * 1.5f - wallFace * 2.5f);
                        spent = keyPouch.CurioHeld == Curio.None;
                        yield return new WaitForSeconds(Curios.ChalkDraw + 0.3f);
                        drawn &= keyPouch.OpenChalkDoors == doorsBefore + 1;
                        var mouthAt = new Vector3(wallPoint.x, local.transform.position.y, wallPoint.z) + wallFace * 0.4f;
                        kmotor.Teleport(mouthAt, local.transform.rotation);
                        yield return new WaitForSeconds(0.5f);
                        crossed = Vector3.Distance(local.transform.position, mouthAt) > 2f && Vector3.Distance(local.transform.position, stone) < 3.5f;
                        kmotor.Teleport(mouthAt, local.transform.rotation);
                        yield return new WaitForSeconds(0.5f);
                        once = Vector3.Distance(local.transform.position, mouthAt) < 1f;
                    }
                    Log("chalk of passage", "wall found " + wallFound + ", drawn " + drawn + ", spent " + spent + ", stepped through to the waystone " + crossed + ", only once " + once,
                        wallFound && drawn && spent && crossed && once);
                    keyPouch.CurioSlot.Value = 0;
                    kmotor.Teleport(kHome + Vector3.up * 0.1f, local.transform.rotation);
                }
                {
                    var tp = local.GetComponent<PlayerProgress>();
                    var tmotor = local.GetComponent<FirstPersonMotor>();
                    var tHome = local.transform.position;
                    var heldBefore = new System.Collections.Generic.List<Relic>();
                    for (int i = 0; i < tp.RelicCount; i++) heldBefore.Add(tp.RelicAt(i));
                    int trisBefore = FindObjectsByType<Triptych>(FindObjectsSortMode.None).Length;
                    int relicDropsBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Count(d => d.IsSpawned && d.Kind.Value == LootKind.Relic);
                    LootDrop.ServerSpawnFromTable(DungeonDirector.Instance.LootPrefab, new LootTable().Add(10f, LootKind.Relic), tHome + local.transform.forward * 3f, 1f);
                    yield return new WaitForSeconds(0.2f);
                    var made = FindObjectsByType<Triptych>(FindObjectsSortMode.None);
                    bool fromTable = made.Length == trisBefore + 1 && FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Count(d => d.IsSpawned && d.Kind.Value == LootKind.Relic) == relicDropsBefore;
                    var tri = made.FirstOrDefault(m => m.Open && Vector3.Distance(m.transform.position, tHome) < 8f);
                    bool distinct = tri != null && tri.OfferAt(0) != tri.OfferAt(1) && tri.OfferAt(1) != tri.OfferAt(2) && tri.OfferAt(0) != tri.OfferAt(2);
                    bool prompted = false, took = false, got = false, refused = false, gone = false, flashed = false;
                    int n0 = 0, n1 = 0;
                    if (tri != null)
                    {
                        while (tp.RelicCount >= Relics.MaxCarried) tp.ServerRemoveRelic(tp.RelicAt(0));
                        var want = tri.OfferAt(1);
                        if (tp.HasRelic(want)) tp.ServerRemoveRelic(want);
                        n0 = tp.RelicCount;
                        tmotor.Teleport(tri.transform.position + tri.transform.forward * 1.5f, Quaternion.LookRotation(-tri.transform.forward));
                        yield return new WaitForSeconds(0.2f);
                        prompted = tri.Prompt(tp) != null;
                        took = tri.ServerTake(tp, 1);
                        got = tp.HasRelic(want);
                        n1 = tp.RelicCount;
                        refused = !tri.ServerTake(tp, 0);
                        tp.ServerRelicFired(want);
                        yield return null;
                        flashed = tp.RelicPulse(want) > 0f;
                        yield return new WaitForSeconds(Triptych.Linger + 0.4f);
                        gone = tri == null;
                    }
                    Log("relic triptych", "relic roll made one " + fromTable + ", three different " + distinct + ", prompt " + prompted + ", took the middle " + took + " (" + got + ", relics " + n0 + " -> " + n1 + "), second refused " + refused + ", HUD chip flashed " + flashed + ", gone after " + gone,
                        fromTable && distinct && prompted && took && got && n1 == n0 + 1 && refused && flashed && gone);
                    for (int i = tp.RelicCount - 1; i >= 0; i--) if (!heldBefore.Contains(tp.RelicAt(i))) tp.ServerRemoveRelic(tp.RelicAt(i));
                    foreach (var r in heldBefore) if (!tp.HasRelic(r)) tp.ServerAddRelic(r);
                    tmotor.Teleport(tHome, local.transform.rotation);
                }
                var barrel = FindObjectsByType<Breakable>(FindObjectsSortMode.None).FirstOrDefault(b => b.Type.Value == Breakable.Kind.PowderBarrel);
                if (barrel != null)
                {
                    barrel.GetComponent<Health>().ServerDamage(100f, barrel.transform.position);
                    yield return new WaitForSeconds(1.2f);
                    Log("powder barrel", "exploded and gone: " + (barrel == null), barrel == null);
                }

                var walls = FindObjectsByType<CrackedWall>(FindObjectsSortMode.None);
                var secret = walls.FirstOrDefault(w => !w.Breach.Value);
                int breachWalls = walls.Count(w => w.Breach.Value);
                bool hadSecret = secret != null;
                if (secret != null)
                {
                    var sh = secret.GetComponent<Health>();
                    var st = secret.transform;
                    int landed = 0;

                    {
                        var eye = st.position - st.forward * 1.8f + Vector3.up * 1.5f;
                        bool inArc = CombatQuery.Arc(eye, st.forward, KnightKit.SwingRange, KnightKit.SwingArc, Team.Enemies).Contains(sh);
                        float hp0 = sh.Current.Value;
                        sh.Tag("Swing").ServerDamage(10f, eye, local.NetworkObjectId);
                        float hp1 = sh.Current.Value;
                        sh.Tag("Blast").ServerDamage(10f, eye, local.NetworkObjectId);
                        float hp2 = sh.Current.Value;
                        Log("secret wall melee", $"in a sword arc from the front {inArc}, hit {hp0:F0} -> {hp1:F0}, blast {hp1:F0} -> {hp2:F0}", inArc && hp1 < hp0 && hp1 - hp2 > (hp0 - hp1) * 1.5f);

                        foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                            if (!(e is BossBrain) && !e.IsDead && Vector3.Distance(e.transform.position, st.position) < 30f) e.GetComponent<Health>().ServerDamage(1e6f, st.position);
                        sh.ServerSetFraction(1f);
                        yield return new WaitForSeconds(0.2f);
                        var castFrom = st.position - st.forward * 3f + Vector3.up * 1.5f;
                        float hp3 = sh.Current.Value;
                        local.GetComponent<MageKit>().ServerStorm(castFrom, (sh.Center - castFrom).normalized);
                        float hp4 = sh.Current.Value;
                        Log("storm hits props", $"secret wall {hp3:F0} -> {hp4:F0}", hp4 < hp3);
                        sh.ServerSetFraction(1f);
                        yield return new WaitForSeconds(0.2f);
                    }

                    var aims = new[] { new Vector2(0f, 1.4f), new Vector2(-0.95f, 0.55f), new Vector2(0.95f, 0.55f), new Vector2(-0.95f, 2.55f), new Vector2(0.95f, 2.55f) };
                    foreach (var aimAt in aims)
                    {
                        float before = sh.Current.Value;
                        var target = st.position + st.right * aimAt.x + Vector3.up * aimAt.y;

                        var from = target - st.forward * 2.2f;
                        string first = Physics.Raycast(from, (target - from).normalized, out var fh, 8f, ~0, QueryTriggerInteraction.Ignore) ? fh.collider.name + "@" + fh.distance.ToString("F1") : "nothing";

                        bool foeInWay = fh.collider != null && fh.collider.GetComponentInParent<Health>() is Health fhh && fhh.Team == Team.Enemies && fhh != sh;

                        bool propInWay = fh.collider != null && !fh.collider.transform.IsChildOf(st) && fh.distance < Vector3.Distance(from, target) - 0.4f;
                        Arrows.ServerFire(from, target - from, 5f, Team.Enemies, local.NetworkObjectId, 21f, null, false, 12f);
                        yield return new WaitForSeconds(0.45f);

                        if (secret == null || !secret.IsSpawned || sh.Current.Value < before || first.StartsWith("Breakable") || foeInWay || propInWay) landed++;
                        else Debug.Log("[Smoke] wall shot missed at " + aimAt + ", first thing on the line: " + first);

                        if (secret == null || !secret.IsSpawned || sh.Current.Value <= 0f) { landed = aims.Length; break; }
                    }
                    Log("secret wall takes shots", landed + " of " + aims.Length + " shots landed (hp " + sh.Current.Value.ToString("F0") + ")", landed == aims.Length);
                    if (secret != null && secret.IsSpawned) sh.ServerDamage(1000f, secret.transform.position - secret.transform.forward, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.3f);
                }
                bool secretGone = hadSecret && (secret == null || !secret.IsSpawned);
                Log("secret wall", walls.Length + " hollow walls (" + breachWalls + " breaches), secret broken: " + secretGone,
                    walls.Length >= 1 && (secretGone || !hadSecret) && (hadSecret || breachWalls >= 1));
                var bw = DungeonDirector.Instance.BreachCount > 0 ? DungeonDirector.Instance.BreachWall(0) : null;
                if (bw != null)
                {
                    int enemiesBefore = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Count(e => !e.IsDead);
                    var bwFrom = bw.transform.position - bw.transform.forward * 5f + Vector3.up * 0.1f;
                    local.GetComponent<FirstPersonMotor>().Teleport(bwFrom, Quaternion.LookRotation(bw.transform.forward));
                    DungeonDirector.Instance.ServerDebugTriggerBreach(0);
                    yield return new WaitForSeconds(2.4f);
                    int enemiesAfter = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Count(e => !e.IsDead);
                    Log("wall breach", "enemies " + enemiesBefore + " -> " + enemiesAfter, enemiesAfter > enemiesBefore);

                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (!(e is BossBrain) && Vector3.Distance(e.transform.position, bwFrom) < 30f) e.GetComponent<Health>().ServerDamage(1e6f, bwFrom);
                    foreach (var pl in PlayerLife.All)
                    {
                        if (pl.Downed.Value) pl.ServerRevive(1f);
                        pl.Health.ServerSetFraction(1f);
                    }
                    yield return new WaitForSeconds(0.2f);
                }

                var fm = local.GetComponent<FirstPersonMotor>();
                string features = string.Join(", ", layout.Rooms.Where(r => r.Feature != RoomFeature.None).Select(r => r.Feature.ToString()));

                var zoneT = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => e.GetType() == typeof(EnemyBrain) && !e.IsDead && e.Rig != null && e.Rig.Head != null
                    && e.Rig.Current == Art.RigAction.None && e.Rig.Head.position.y - e.transform.position.y > 1.4f);
                if (zoneT != null)
                {
                    var zh = zoneT.GetComponent<Health>();
                    var headP = zoneT.Rig.Head.position + zoneT.Rig.Head.up * 0.12f;
                    var side = Vector3.Cross(Vector3.up, zoneT.transform.forward);
                    var headZone = HitZones.Along(zh, headP - side * 3f, headP + side * 3f, out _);
                    var chestP = zh.Center;
                    var chestZone = HitZones.Along(zh, chestP - side * 3f, chestP + side * 3f, out _);
                    bool bodyHit = zh.SegmentTouchesBody(chestP - side * 3f, chestP + side * 3f, 0.1f);
                    bool missWide = zh.SegmentTouchesBody(chestP - side * 3f + zoneT.transform.forward * 1.5f, chestP + side * 3f + zoneT.transform.forward * 1.5f, 0.1f);
                    Log("hit zones", "head line " + headZone + ", chest line " + chestZone + ", body hit " + bodyHit + ", 1.5 m off misses " + !missWide + ", headshot x" + HitZones.Multiplier(zh, HitZone.Head, true),
                        headZone == HitZone.Head && chestZone == HitZone.Body && bodyHit && !missWide);
                }

                var plainSk = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => e.GetType() == typeof(EnemyBrain) && !e.IsDead && !e.Elite.Value &&
                    !layout.BossRoom.Contains(e.transform.position, 1f));
                if (plainSk != null)
                {
                    int pilesBefore = DungeonDirector.Instance.DebugPileCount;
                    plainSk.GetComponent<Health>().ServerDamage(1e6f, plainSk.transform.position + Vector3.forward, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.2f);
                    Log("restless bones", "piles " + pilesBefore + " -> " + DungeonDirector.Instance.DebugPileCount, DungeonDirector.Instance.DebugPileCount > pilesBefore);
                }

                var ritual = layout.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Ritual);
                if (ritual != null)
                {
                    bool wardOn = DungeonDirector.InRitualWard(ritual.Center);
                    foreach (var br in FindObjectsByType<Breakable>(FindObjectsSortMode.None).Where(x => x.Type.Value == Breakable.Kind.RitualBrazier).ToArray())
                        br.GetComponent<Health>().ServerDamage(1e6f, br.transform.position + Vector3.up, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.4f);
                    Log("ritual", "ward " + wardOn + " -> " + DungeonDirector.InRitualWard(ritual.Center), wardOn && !DungeonDirector.InRitualWard(ritual.Center));
                }

                var mimicChest = FindObjectsByType<Chest>(FindObjectsSortMode.None).FirstOrDefault(c => !c.Opened.Value && (DungeonDirector.Layout == null || !DungeonDirector.Layout.InCellar(c.transform.position)));
                if (mimicChest != null)
                {
                    mimicChest.Mimic.Value = true;
                    fm.Teleport(mimicChest.transform.position + mimicChest.transform.forward * 1.6f + Vector3.up * 0.1f, Quaternion.LookRotation(-mimicChest.transform.forward));
                    yield return new WaitForSeconds(0.3f);
                    float hpM = local.GetComponent<Health>().Current.Value;
                    mimicChest.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.3f);
                    var mimicB = FindObjectsByType<MimicBrain>(FindObjectsSortMode.None).FirstOrDefault();
                    Log("mimic", "sprung " + (mimicB != null) + ", chest gone " + (mimicChest == null || !mimicChest.IsSpawned) + ", bitten " + (local.GetComponent<Health>().Current.Value < hpM),
                        mimicB != null && (mimicChest == null || !mimicChest.IsSpawned));
                    if (mimicB != null) mimicB.GetComponent<Health>().ServerDamage(1e6f, mimicB.transform.position + Vector3.forward, local.NetworkObjectId);
                    local.GetComponent<Health>().ServerSetFraction(1f);
                    yield return new WaitForSeconds(0.3f);
                }

                var flaskT = local.GetComponent<Flasks>();
                var flaskFoe = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => !(e is BossBrain) && !e.IsDead && !e.GetComponent<Health>().Chilled.Value && !(e is GargoyleBrain) && !(e is MournerBrain) && !(e is HoarderBrain));
                if (flaskT != null && flaskFoe != null)
                {
                    int frostBefore = flaskT.Frost.Value;
                    flaskFoe.ServerStun(3f);
                    fm.Teleport(flaskFoe.transform.position - flaskFoe.transform.forward * 6f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                    flaskT.ServerDebugThrow(Flasks.Kind.Frost, flaskFoe.transform.position);
                    yield return new WaitForSeconds(0.9f);
                    Log("frost flask", "flasks " + frostBefore + " -> " + flaskT.Frost.Value + ", chilled " + flaskFoe.GetComponent<Health>().Chilled.Value,
                        flaskT.Frost.Value == frostBefore - 1 && flaskFoe.GetComponent<Health>().Chilled.Value);

                    fm.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                    foreach (var pl in PlayerLife.All) { if (pl.Downed.Value) pl.ServerRevive(1f); pl.Health.ServerSetFraction(1f); }
                    yield return new WaitForSeconds(0.2f);
                }

                var tellFoe = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => !(e is BossBrain) && !e.IsDead && !e.IsStunned && !(e is GargoyleBrain) && !(e is MournerBrain) && !(e is HoarderBrain) && !(e is MimicBrain));
                if (tellFoe != null)
                {
                    fm.Teleport(tellFoe.transform.position + tellFoe.transform.forward * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                    bool sawTell = false;
                    for (float t = 0f; t < 4f && !sawTell; t += 0.05f)
                    {
                        sawTell = (tellFoe.Status.Value & 4) != 0;
                        local.GetComponent<Health>().ServerSetFraction(1f);
                        yield return new WaitForSeconds(0.05f);
                    }
                    Log("wind-up tell", "saw the wind-up flag " + sawTell, sawTell);
                    fm.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                    foreach (var pl in PlayerLife.All) { if (pl.Downed.Value) pl.ServerRevive(1f); pl.Health.ServerSetFraction(1f); }
                    yield return new WaitForSeconds(0.2f);
                }

                var deb = local.GetComponent<PlayerDebuffs>();
                if (deb != null)
                {
                    float speedBefore = local.GetComponent<PlayerProgress>().SpeedMultiplier;
                    deb.ServerPoison(4f, 5f);
                    deb.ServerFrostbite(4f);
                    deb.ServerCurse(4f, ulong.MaxValue);
                    yield return new WaitForSeconds(0.2f);
                    bool afflicted = deb.Poisoned && deb.Frostbitten && deb.Cursed && local.GetComponent<PlayerProgress>().SpeedMultiplier < speedBefore;
                    deb.ServerCleanse();
                    yield return new WaitForSeconds(0.2f);
                    Log("afflictions", "afflicted " + afflicted + ", cleansed " + !(deb.Poisoned || deb.Frostbitten || deb.Cursed), afflicted && !(deb.Poisoned || deb.Frostbitten || deb.Cursed));
                    local.GetComponent<Health>().ServerSetFraction(1f);
                }

                var sbT = FindObjectsByType<ShieldbearerBrain>(FindObjectsSortMode.None).FirstOrDefault(e => !e.IsDead);
                if (sbT != null)
                {
                    sbT.ServerBreakGuard(3.5f);
                    yield return new WaitForSeconds(0.6f);
                    Log("shield kick", "guard down " + sbT.GuardDown + ", shield up " + sbT.ShieldUp, sbT.GuardDown && !sbT.ShieldUp);
                }

                var abyssRoom = layout.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Chasm);
                var shoved = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => !(e is BossBrain) && !e.IsDead && !(e is HoarderBrain));
                if (abyssRoom != null && shoved != null)
                {
                    var lip = new Vector3(abyssRoom.Pit.xMin - 0.6f, 0f, abyssRoom.Pit.center.y + abyssRoom.Pit.height * 0.3f);
                    shoved.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(lip);
                    yield return null;
                    DungeonDirector.Instance.ServerCheckShove(shoved.GetComponent<Health>(), Vector3.right * 15f, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.2f);
                    Log("kick into the abyss", "dead " + shoved.IsDead, shoved.IsDead);
                }

                var wheelT = FindObjectsByType<FateWheel>(FindObjectsSortMode.None).FirstOrDefault(
                    w => DungeonDirector.Instance.AmbushRoom == null || !DungeonDirector.Instance.AmbushRoom.Contains(w.transform.position, 2f));
                if (wheelT != null)
                {
                    fm.Teleport(wheelT.transform.position + wheelT.transform.forward * 2f + Vector3.up * 0.1f, Quaternion.LookRotation(-wheelT.transform.forward));
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (!(e is BossBrain) && Vector3.Distance(e.transform.position, wheelT.transform.position) < 14f) e.GetComponent<Health>().ServerDamage(1e6f, wheelT.transform.position);
                    yield return new WaitForSeconds(0.3f);
                    wheelT.UseRpc(local.NetworkObject);

                    for (int w = 0; w < 6; w++)
                    {
                        yield return new WaitForSeconds(0.5f);
                        foreach (var pl in PlayerLife.All) if (pl != null && !pl.Downed.Value) pl.Health.ServerSetFraction(1f);
                    }
                    Log("wheel of fate", "fate " + wheelT.LastFate + ", spun " + wheelT.Spun.Value + ", prompt now " + (wheelT.Prompt(local.GetComponent<PlayerProgress>()) ?? "none"), wheelT.Spun.Value || wheelT.LastFate == FateWheel.Fate.Again);

                    {
                        var wp = local.GetComponent<PlayerProgress>();
                        var wf = local.GetComponent<Flasks>();
                        var wu = local.GetComponent<Ultimates>();
                        int hp0 = wf.Count(Flasks.Kind.Health);
                        wu.Charge.Value = 0f;
                        wheelT.ServerDebugFate(FateWheel.Fate.Apothecary, wp);
                        yield return new WaitForSeconds(FateWheel.SpinSecondsPublic + 0.5f);
                        wheelT.ServerDebugFate(FateWheel.Fate.Fury, wp);
                        yield return new WaitForSeconds(FateWheel.SpinSecondsPublic + 0.5f);
                        wheelT.ServerDebugFate(FateWheel.Fate.Foresight, wp);
                        yield return new WaitForSeconds(FateWheel.SpinSecondsPublic + 0.5f);
                        bool potion = wf.Count(Flasks.Kind.Health) == Mathf.Min(Flasks.Max, hp0 + 1);
                        Log("wheel fates", FateWheel.FateCount + " fates; apothecary potion " + potion + ", fury charge " + wu.Charge.Value + ", foresight map " + wp.MapRevealed.Value,
                            FateWheel.FateCount >= 16 && potion && wu.Ready && wp.MapRevealed.Value);
                        wp.MapRevealed.Value = false;
                        wu.Charge.Value = 0f;
                    }
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (!(e is BossBrain) && Vector3.Distance(e.transform.position, wheelT.transform.position) < 8f) e.GetComponent<Health>().ServerDamage(1e6f, wheelT.transform.position);
                    foreach (var pl in PlayerLife.All) { if (pl.Downed.Value) pl.ServerRevive(1f); pl.Health.ServerSetFraction(1f); }
                }
                Log("feature rooms", features, layout.Rooms.Any(r => r.Feature == RoomFeature.GreatHall) && layout.Rooms.Any(r => r.Feature == RoomFeature.Chasm));
                {
                    int lib = 0, pyre = 0, gaunt = 0, badSpawns = 0;
                    for (int sd = 1; sd <= 40; sd++)
                    {
                        var gl = DungeonLayout.Generate(sd * 7919, 2 + sd % 6);
                        foreach (var r in gl.Rooms)
                        {
                            if (r.Feature == RoomFeature.Library) { lib++; foreach (var sp in r.EnemySpawns) if (DungeonLayout.LibraryShelves(r).Exists(q => q.Contains(new Vector2(sp.x, sp.z)))) badSpawns++; }
                            if (r.Feature == RoomFeature.Pyre) pyre++;
                            if (r.Feature == RoomFeature.Gauntlet) gaunt++;
                        }
                    }
                    Log("new rooms", "over 40 seeds: library " + lib + ", pyre " + pyre + ", gauntlet " + gaunt + ", spawns in shelves " + badSpawns, lib > 0 && pyre > 0 && gaunt > 0 && badSpawns == 0);
                    int peddlers = 0, hostile = 0;
                    for (int sd = 1; sd <= 40; sd++)
                    {
                        var gl = DungeonLayout.Generate(sd * 104729, 2 + sd % 6);
                        foreach (var r in gl.Rooms) if (r.Peaceful) { peddlers++; if (r.EnemySpawns.Count > 0) hostile++; }
                    }
                    Log("peddler rooms peaceful", peddlers + " peddler rooms over 40 seeds, " + hostile + " with enemies", peddlers > 0 && hostile == 0);
                    {
                        int cru = 0, tre = 0, beg = 0, pro = 0, arm = 0, mir = 0, ter = 0, zig = 0, oat = 0, dark = 0, wat = 0, chi = 0, dra = 0, specialHostile = 0;
                        for (int sd = 1; sd <= 80; sd++)
                        {
                            var gl = DungeonLayout.Generate(sd * 15485863, 1 + sd % 8);
                            foreach (var r in gl.Rooms)
                            {
                                switch (r.Feature)
                                {
                                    case RoomFeature.Treasury: tre++; break;
                                    case RoomFeature.Beggar: beg++; break;
                                    case RoomFeature.Proving: pro++; break;
                                    case RoomFeature.Armoury: arm++; break;
                                    case RoomFeature.Crucible: cru++; break;
                                    case RoomFeature.Mirror: mir++; break;
                                    case RoomFeature.Terrace: ter++; break;
                                    case RoomFeature.Ziggurat: zig++; break;
                                    case RoomFeature.Oath: oat++; break;
                                    case RoomFeature.Statues: wat++; break;
                                    case RoomFeature.Chimes: chi++; break;
                                    case RoomFeature.Draught: dra++; break;
                                    case RoomFeature.Lightless: dark++; break;
                                }
                                if (r.Special && r.Feature != RoomFeature.Treasury && r.EnemySpawns.Count > 0) specialHostile++;
                            }
                        }
                        Log("special rooms", "over 80 seeds: treasury " + tre + ", beggar " + beg + ", proving " + pro + ", armoury " + arm + ", mirror " + mir + ", terrace " + ter + ", ziggurat " + zig + ", oath " + oat + ", lightless " + dark + ", watchers " + wat + ", chimes " + chi + ", draught " + dra + ", crucible " + cru + "; special rooms with enemies " + specialHostile,
                            tre > 0 && beg > 0 && pro > 0 && arm > 0 && mir > 0 && ter > 0 && zig > 0 && oat > 0 && dark > 0 && wat > 0 && chi > 0 && dra > 0 && cru > 0 && specialHostile == 0);
                    }
                    {
                        var sp = local.GetComponent<PlayerProgress>();
                        var dd = DungeonDirector.Instance;
                        var near = local.transform.position + local.transform.forward * 1.5f;
                        int relicsBefore = sp.RelicCount;
                        Relic offered = Relic.FrostCharm;
                        for (int t = 0; t < 40; t++) { var r = Relics.Random(); if (!sp.HasRelic(r)) { offered = r; break; } }
                        var ped = dd.ServerDebugShrine(SideShrine.Kind.Pedestal, near, (int)offered);
                        var ped2 = dd.ServerDebugShrine(SideShrine.Kind.Pedestal, near + Vector3.right * 2f, (int)Relic.FrostCharm);
                        yield return new WaitForSeconds(0.2f);
                        ped.ServerDebugUse(sp);
                        int afterOne = sp.RelicCount;
                        ped2.ServerDebugUse(sp);
                        yield return new WaitForSeconds(0.1f);
                        Log("treasury pedestals", "relics " + relicsBefore + " -> " + afterOne + " -> " + sp.RelicCount + " (one each)", afterOne == relicsBefore + 1 && sp.RelicCount == afterOne);
                        int lvl0 = sp.WeaponLevel.Value;
                        var whet = dd.ServerDebugShrine(SideShrine.Kind.Whetstone, near + Vector3.left * 2f);
                        yield return new WaitForSeconds(0.1f);
                        int emb0 = sp.Embers.Value;
                        whet.ServerDebugUse(sp);
                        yield return new WaitForSeconds(0.1f);
                        Log("armoury whetstone", "weapon +" + lvl0 + " -> +" + sp.WeaponLevel.Value + ", embers " + emb0 + " -> " + sp.Embers.Value, sp.WeaponLevel.Value == lvl0 + 1 || sp.Embers.Value > emb0);
                        var mirror = dd.ServerDebugShrine(SideShrine.Kind.Mirror, near + Vector3.left * 4f);
                        yield return new WaitForSeconds(0.1f);
                        float max0 = local.GetComponent<Health>().Max.Value;
                        mirror.ServerDebugUse(sp);
                        yield return new WaitForSeconds(0.1f);

                        float maxCursed = local.GetComponent<Health>().Max.Value;
                        bool wasCursed = sp.MirrorCursed.Value;
                        sp.ServerSetMirrorCursed(false);
                        yield return new WaitForSeconds(0.1f);
                        float maxClean = local.GetComponent<Health>().Max.Value;
                        {
                            var cruc = dd.ServerDebugShrine(SideShrine.Kind.Crucible, near + Vector3.left * 6f);
                            yield return new WaitForSeconds(0.1f);
                            if (sp.RelicCount == 0) sp.ServerAddRelic(Relic.FrostCharm);
                            int n0 = sp.RelicCount, wealth0 = sp.RelicWealth;
                            string tray0 = ""; for (int ri = 0; ri < sp.RelicCount; ri++) tray0 += sp.RelicLabel(ri) + ",";
                            cruc.ServerDebugUse(sp);
                            int wealth1 = sp.RelicWealth;
                            string tray1 = ""; for (int ri = 0; ri < sp.RelicCount; ri++) tray1 += sp.RelicLabel(ri) + ",";
                            Debug.Log("[Smoke] crucible tray " + tray0 + " -> " + tray1 + " type " + cruc.Type.Value + " used " + cruc.Used.Value);
                            cruc.ServerDebugUse(sp);
                            Log("relic crucible", "relics " + n0 + " -> " + sp.RelicCount + ", wealth " + wealth0 + " -> " + wealth1 + " -> " + sp.RelicWealth + " (second use refused)",
                                sp.RelicCount <= n0 && wealth1 > wealth0 && sp.RelicWealth == wealth1);
                        }
                        Log("dark mirror", "max hp " + max0.ToString("F0") + " -> " + maxCursed.ToString("F0") + " cursed (" + maxClean.ToString("F0") + " without the curse), cursed " + wasCursed, wasCursed && maxCursed < maxClean * 0.9f);
                        var beggar = dd.ServerDebugShrine(SideShrine.Kind.Beggar, near + Vector3.right * 4f);
                        yield return new WaitForSeconds(0.1f);
                        sp.ServerAddGold(2000);
                        int gives = 0;
                        while (!beggar.Spent.Value && gives < 20) { beggar.ServerDebugUse(sp); gives++; }
                        Log("beggar", "paid out after " + gives + " coins, spent " + beggar.Spent.Value, beggar.Spent.Value);

                        var poor = dd.ServerDebugShrine(SideShrine.Kind.Beggar, near + Vector3.right * 9f);
                        yield return new WaitForSeconds(0.1f);
                        poor.Coins.Value = 2;
                        int hoard = poor.Hoard, blown0 = poor.BeggarsBlown;
                        var poorKeg = dd.ServerDebugBreakable(Breakable.Kind.PowderBarrel, poor.transform.position + Vector3.right * 1.2f);
                        yield return new WaitForSeconds(0.1f);
                        poorKeg.ServerIgnite();
                        yield return new WaitForSeconds(Breakable.FuseSeconds + 0.8f);
                        Log("beggar blown up", "hoard " + hoard + ", blown " + (poor.BeggarsBlown - blown0) + ", spent " + poor.Spent.Value + ", gold dropped " + poor.HoardDropped, poor.BeggarsBlown > blown0 && poor.Spent.Value && poor.HoardDropped >= hoard - SideShrine.HoardPiles && hoard > SideShrine.HoardBase);
                        foreach (var ld in FindObjectsByType<LootDrop>(FindObjectsSortMode.None))
                            if (ld != null && ld.IsSpawned && Vector3.Distance(ld.transform.position, poor.transform.position) < 6f) ld.NetworkObject.Despawn();
                        if (poor.IsSpawned) poor.NetworkObject.Despawn();

                        if (beggar != null)
                            foreach (var ld in FindObjectsByType<LootDrop>(FindObjectsSortMode.None))
                                if (ld != null && ld.IsSpawned && Vector3.Distance(ld.transform.position, beggar.transform.position) < 6f) ld.NetworkObject.Despawn();
                        foreach (var x in new[] { ped, ped2, whet, mirror, beggar }) if (x != null && x.IsSpawned) x.NetworkObject.Despawn();

                        var ow = dd.ServerDebugSpawn("orbweaver", local.transform.position + local.transform.forward * 9f, false) as OrbweaverBrain;
                        if (ow != null)
                        {
                            yield return new WaitForSeconds(0.3f);
                            ow.ServerConjure(local.transform.position);
                            for (float t = 0f; t < 3.2f; t += 0.2f) { local.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                            Log("orbweaver", "orbs " + ow.OrbsAlive + ", volleys " + ow.VolleysFired, ow.VolleysFired > 0);
                            bool first = UI.Bestiary.See(ow), again = UI.Bestiary.See(ow);
                            Log("bestiary", "first sight new " + first + ", second sight new " + again + ", " + UI.Bestiary.SeenCount + " / " + UI.Bestiary.Entries.Length + " met", (first || UI.Bestiary.SeenCount > 0) && !again);
                            ow.GetComponent<Health>().ServerDamage(1e6f, ow.transform.position);
                            yield return new WaitForSeconds(0.2f);
                            Log("orbweaver death pops its orbs", "orbs left " + ow.OrbsAlive, ow.OrbsAlive == 0);
                        }
                        else Log("orbweaver", "no prefab", false);

                        var bp = dd.ServerDebugSpawn("piper", local.transform.position + local.transform.forward * 9f, false) as BonePiperBrain;
                        if (bp != null)
                        {
                            var progG = local.GetComponent<PlayerProgress>();
                            int grazes0 = progG.Grazes;
                            yield return new WaitForSeconds(0.3f);
                            int v0 = bp.VolleysFired;
                            var songs = new System.Collections.Generic.List<string>();

                            local.GetComponent<PlayerLife>().ServerDebugInvulnerable(20f);
                            foreach (BonePiperBrain.Song sg in System.Enum.GetValues(typeof(BonePiperBrain.Song)))
                            {
                                int before = bp.VolleysFired;
                                bp.ServerBeginSong(sg);

                                for (float t = 0f; t < 3.4f && bp != null; t += 0.2f) { local.GetComponent<Health>().ServerSetFraction(1f); bp.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                                if (bp == null) break;
                                if (bp.VolleysFired > before) songs.Add(sg.ToString());
                            }
                            local.GetComponent<PlayerLife>().ServerDebugInvulnerable(0f);
                            Log("bone piper", "tunes played " + string.Join(", ", songs) + ", volleys " + (bp != null ? bp.VolleysFired - v0 : -1), songs.Count == 4);
                            if (bp == null) { Log("graze", "the piper died first", false); }
                            else {
                            var me = local.transform.position + Vector3.up * 1.2f;
                            var side = local.transform.right * 0.75f;
                            Arrows.ServerFire(me + side - local.transform.forward * 4f, local.transform.forward, 1f, Team.Players, bp.NetworkObjectId, 12f, null, false, 8f);
                            yield return new WaitForSeconds(0.9f);
                            Log("graze", "grazes " + grazes0 + " -> " + progG.Grazes, progG.Grazes > grazes0);
                            if (bp != null) bp.GetComponent<Health>().ServerDamage(1e6f, bp.transform.position);
                            }
                        }
                        else Log("bone piper", "no prefab", false);

                        {
                            var cdeb = local.GetComponent<PlayerDebuffs>();
                            var chp = local.GetComponent<Health>();
                            var pale = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f, false);
                            var unb = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f + local.transform.right * 2f, false);
                            if (pale != null && unb != null)
                            {
                                pale.ServerStun(10f); unb.ServerStun(10f);
                                pale.ServerDebugChampion(ChampionTraits.Pale);
                                unb.ServerDebugChampion(ChampionTraits.Unburied);
                                cdeb.ServerCleanse();
                                yield return null;
                                chp.ServerSetFraction(1f);

                                bool chilled = false;
                                for (int tryHit = 0; tryHit < 3 && !chilled; tryHit++)
                                {
                                    chp.ServerSetFraction(1f);
                                    chp.ServerDamage(5f, pale.transform.position, pale.NetworkObjectId);
                                    yield return null;
                                    chilled = cdeb.Frostbitten;
                                }
                                var uh = unb.GetComponent<Health>();
                                uh.ServerDamage(uh.Current.Value * 3f, local.transform.position, local.NetworkObjectId);
                                yield return new WaitForSeconds(1.8f);
                                bool rose = unb != null && !unb.IsDead && uh.Fraction > 0.3f;
                                cdeb.ServerCleanse();
                                Log("champion traits", "pale frostbites " + chilled + ", unburied rose " + rose + " (" + (uh != null ? (uh.Fraction * 100f).ToString("F0") : "-") + "%), says \"" + ChampionTraits.Describe(pale.Title.Value.ToString()) + "\"", chilled && rose);
                                if (pale != null) pale.GetComponent<Health>().ServerDamage(1e6f, pale.transform.position);
                                if (unb != null) uh.ServerDamage(1e6f, unb.transform.position);
                            }
                            else Log("champion traits", "no skeletons", false);
                        }

                        var floorOozes = new System.Collections.Generic.HashSet<SlimeBrain>(EnemyBrain.All.OfType<SlimeBrain>());
                        var ooze = dd.ServerDebugSpawn("slime", local.transform.position + local.transform.forward * 12f, true) as SlimeBrain;
                        if (ooze != null)
                        {
                            float bigMax = ooze.GetComponent<Health>().Max.Value;
                            ooze.GetComponent<Health>().ServerDamage(1e6f, ooze.transform.position);
                            yield return new WaitForSeconds(0.3f);
                            var mids = EnemyBrain.All.OfType<SlimeBrain>().Where(s => s != null && !s.IsDead && s.Stage.Value == 1 && !floorOozes.Contains(s)).ToList();
                            float midMax = mids.Count > 0 ? mids[0].GetComponent<Health>().Max.Value : 0f;
                            foreach (var m in mids) m.GetComponent<Health>().ServerDamage(1e6f, m.transform.position);
                            yield return new WaitForSeconds(0.3f);
                            var smalls = EnemyBrain.All.OfType<SlimeBrain>().Where(s => s != null && !s.IsDead && s.Stage.Value == 2 && !floorOozes.Contains(s)).ToList();
                            foreach (var m in smalls) m.GetComponent<Health>().ServerDamage(1e6f, m.transform.position);
                            yield return new WaitForSeconds(0.3f);
                            int left = EnemyBrain.All.OfType<SlimeBrain>().Count(s => s != null && !s.IsDead && !floorOozes.Contains(s));
                            Log("slime splits", mids.Count + " then " + smalls.Count + ", left " + left + ", health " + bigMax.ToString("F0") + " / " + midMax.ToString("F0"),
                                mids.Count == SlimeBrain.SplitCount && smalls.Count == SlimeBrain.SplitCount * SlimeBrain.SplitCount && left == 0 && midMax > 0f && midMax < bigMax * 0.6f);
                        }
                        else Log("slime splits", "no slime", false);

                        {
                            var lhp = local.GetComponent<Health>();
                            var fwd0 = local.transform.forward;
                            var sirenAt = local.transform.position + fwd0 * 9f;
                            for (int sa = 0; sa < 8; sa++)
                            {
                                var cand = local.transform.position + Quaternion.Euler(0f, sa * 45f, 0f) * fwd0 * 9f;
                                if (!UnityEngine.AI.NavMesh.SamplePosition(cand, out var sn, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                                if (!CombatQuery.ClearLine(sn.position + Vector3.up * 1.5f, local.GetComponent<Health>())) continue;
                                sirenAt = sn.position;
                                break;
                            }
                            var siren = dd.ServerDebugSpawn("siren", sirenAt, false) as SirenHuskBrain;
                            if (siren != null)
                            {
                                yield return new WaitForSeconds(0.3f);
                                float d0 = Vector3.Distance(local.transform.position, siren.transform.position);
                                siren.ServerDebugSing();
                                float dMin = d0;
                                bool sang = false;
                                for (float s = 0f; s < 1.6f; s += 0.1f)
                                {
                                    lhp.ServerSetFraction(1f);
                                    sang |= siren.Singing && siren.Rig != null && siren.Rig.Current == Art.RigAction.Sing;
                                    dMin = Mathf.Min(dMin, Vector3.Distance(local.transform.position, siren.transform.position));
                                    yield return new WaitForSeconds(0.1f);
                                }
                                bool pulled = dMin < d0 - 0.4f;
                                siren.GetComponent<Health>().ServerDamage(siren.GetComponent<Health>().Max.Value * 0.12f, local.transform.position, local.NetworkObjectId);
                                yield return new WaitForSeconds(0.2f);
                                bool broke = !siren.Singing && siren.IsStunned && siren.Broken == 1;
                                Log("siren lure", "sang " + sang + ", pulled " + (d0 - dMin).ToString("F1") + " m from " + d0.ToString("F1") + " m, clear line " + CombatQuery.ClearLine(siren.Mouth, local.GetComponent<Health>()) + " (" + (Physics.Linecast(siren.Mouth, local.GetComponent<Health>().Center, out var sirenHit, ~0, QueryTriggerInteraction.Ignore) ? sirenHit.collider.name + " at " + sirenHit.distance.ToString("F1") : "nothing") + ")" + ", hit broke the song " + broke, sang && pulled && broke);
                                siren.GetComponent<Health>().ServerDamage(1e6f, siren.transform.position);
                            }
                            else Log("siren lure", "no siren", false);

                            var bearer = dd.ServerDebugSpawn("bearer", local.transform.position + fwd0 * 12f, false, true) as StandardBearerBrain;
                            if (bearer != null)
                            {
                                yield return new WaitForSeconds(0.3f);
                                bearer.ServerDebugPlant();
                                yield return new WaitForSeconds(1.6f);
                                var banner = bearer.Banner;
                                bool stands = bearer.BannerStands && banner != null && banner.IsWarBanner;
                                var ally = stands ? dd.ServerDebugSpawn("skeleton", banner.transform.position + bearer.transform.right * 2f, false, false) : null;
                                if (ally != null)
                                {
                                    var bannerFlat = ally.transform.position - banner.transform.position;
                                    bannerFlat.y = 0f;
                                    if (bannerFlat.magnitude > Breakable.BannerRadius * 0.6f) ally.ServerDebugPlace(banner.transform.position - bearer.transform.right * 1.5f);
                                }
                                yield return new WaitForSeconds(0.9f);
                                bool buffed = ally != null && ally.Bannered && Mathf.Abs(ally.DamageScale - EnemyBrain.BannerDamage) < 0.01f;
                                if (stands) banner.Health.ServerDamage(1e6f, banner.transform.position, local.NetworkObjectId);
                                yield return new WaitForSeconds(0.2f);
                                bool staggered = bearer.IsStunned && !bearer.BannerStands;
                                yield return new WaitForSeconds(1.2f);
                                bool lifted = ally != null && !ally.Bannered;
                                Log("banner bearer", "banner stood " + stands + ", ally buffed x" + (ally != null ? ally.DamageScale.ToString("F2") : "-") + " " + buffed + ", bearer staggered " + staggered + ", buff lifted " + lifted, stands && buffed && staggered && lifted);
                                if (ally != null) ally.GetComponent<Health>().ServerDamage(1e6f, ally.transform.position);
                                bearer.GetComponent<Health>().ServerDamage(1e6f, bearer.transform.position);
                            }
                            else Log("banner bearer", "no bearer", false);

                            var flag = dd.ServerDebugSpawn("flagellant", local.transform.position + fwd0 * 6f, false) as FlagellantBrain;
                            if (flag != null)
                            {
                                var fh = flag.GetComponent<Health>();
                                for (int i = 0; i < 3; i++) { fh.ServerDamage(1f, local.transform.position, local.NetworkObjectId); yield return null; }
                                int three = flag.Stacks.Value;
                                float scale3 = flag.DamageScale;
                                flag.ServerStun(0.5f);
                                yield return null;
                                bool cleared = flag.Stacks.Value == 0;
                                flag.ServerDebugStacks(FlagellantBrain.MaxRage);
                                for (float s = 0f; s < 4f && flag.Frenzies == 0; s += 0.1f) { lhp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                                bool lashed = flag.Frenzies > 0;
                                for (float s = 0f; s < 3f && flag.Lashing; s += 0.1f) { lhp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                                Log("flagellant rage", three + " stacks x" + scale3.ToString("F2") + ", stun cleared " + cleared + ", triple lash " + lashed + ", spent " + (flag.Stacks.Value == 0),
                                    three == 3 && Mathf.Abs(scale3 - (1f + 3f * FlagellantBrain.RagePerStack)) < 0.01f && cleared && lashed && flag.Stacks.Value == 0);
                                fh.ServerDamage(1e6f, flag.transform.position);
                            }
                            else Log("flagellant rage", "no flagellant", false);
                            lhp.ServerSetFraction(1f);

                            var oldSplit = new System.Collections.Generic.HashSet<AbyssalSplitterBrain>(EnemyBrain.All.OfType<AbyssalSplitterBrain>());
                            System.Collections.Generic.List<AbyssalSplitterBrain> Fresh() => EnemyBrain.All.OfType<AbyssalSplitterBrain>().Where(s => s != null && !s.IsDead && !oldSplit.Contains(s)).ToList();
                            var blob = dd.ServerDebugSpawn("splitter", local.transform.position + fwd0 * 14f, false, true) as AbyssalSplitterBrain;
                            if (blob != null)
                            {
                                yield return new WaitForSeconds(0.3f);
                                float bigMax = blob.GetComponent<Health>().Max.Value;
                                blob.GetComponent<Health>().ServerDamage(1e6f, blob.transform.position);
                                yield return new WaitForSeconds(0.4f);
                                var kids = Fresh();
                                string splitWhy = "blob dead " + blob.IsDead + ", fresh " + kids.Count + ", splitlings " + kids.Count(k => k.Splitling.Value);
                                float kidMax = kids.Count > 0 ? kids[0].GetComponent<Health>().Max.Value : 0f;
                                bool smaller = kids.Count == 2 && kids.All(k => k.Splitling.Value) && Mathf.Abs(kidMax / bigMax - AbyssalSplitterBrain.SplitlingHealth) < 0.05f;
                                foreach (var k in kids) k.ServerStun(30f);
                                if (kids.Count > 0) kids[0].GetComponent<Health>().ServerDamage(1e6f, kids[0].transform.position);
                                yield return new WaitForSeconds(0.3f);
                                int afterKill = Fresh().Count;
                                foreach (var k in Fresh()) k.GetComponent<Health>().ServerDamage(1e6f, k.transform.position);

                                var twin = dd.ServerDebugSpawn("splitter", local.transform.position + fwd0 * 14f, false, true) as AbyssalSplitterBrain;
                                bool merged = false; float mergedFrac = 0f;
                                if (twin != null)
                                {
                                    yield return new WaitForSeconds(0.3f);
                                    twin.GetComponent<Health>().ServerDamage(1e6f, twin.transform.position);
                                    yield return new WaitForSeconds(0.4f);
                                    var pair = Fresh();
                                    if (pair.Count == 2)
                                    {
                                        yield return new WaitForSeconds(AbyssalSplitterBrain.MergeDelay);
                                        if (pair[0] != null && pair[1] != null && pair[0].IsSpawned && pair[1].IsSpawned)
                                            pair[1].ServerDebugPlace(pair[0].transform.position + Vector3.right * 0.5f);
                                        yield return new WaitForSeconds(0.8f);
                                        var one = Fresh();
                                        merged = one.Count == 1 && !one[0].Splitling.Value;
                                        mergedFrac = merged ? one[0].GetComponent<Health>().Fraction : 0f;
                                    }
                                    foreach (var k in Fresh()) k.GetComponent<Health>().ServerDamage(1e6f, k.transform.position);
                                }
                                Log("splitter splits", "two splitlings at " + (kidMax / Mathf.Max(1f, bigMax)).ToString("F2") + " health " + smaller + " (" + splitWhy + ")" + ", splitling death spawns " + (afterKill - 1) + " more, re-merged " + merged + " at " + (mergedFrac * 100f).ToString("F0") + "%",
                                    smaller && afterKill == 1 && merged && Mathf.Abs(mergedFrac - AbyssalSplitterBrain.MergeHealth) < 0.05f);
                            }
                            else Log("splitter splits", "no splitter", false);
                        }

                        yield return KeeperChecks(local, dd);
                        yield return StalkerChecks(local, dd);

                        var lurkRoom = DungeonDirector.Layout.StartRoom;
                        var lurk = dd.ServerDebugSpawn("lurker", lurkRoom.Center + new Vector3(lurkRoom.Size.x * 0.25f, 0.1f, lurkRoom.Size.y * 0.25f), true) as LurkerBrain;
                        if (lurk != null)
                        {
                            yield return new WaitForSeconds(0.3f);
                            bool hung = lurk.Hanging.Value;
                            float hangY = lurk.transform.position.y;
                            lurk.ServerStun(0.05f);
                            yield return new WaitForSeconds(1.6f);
                            bool down = lurk != null && !lurk.Hanging.Value;
                            float landY = lurk != null ? lurk.transform.position.y : 0f;
                            Log("ceiling lurker", "hung " + hung + " at " + hangY.ToString("F1") + ", dropped " + down + " to " + landY.ToString("F1"), hung && down && hangY > landY + 2f);
                            if (lurk != null) lurk.GetComponent<Health>().ServerDamage(1e6f, lurk.transform.position);
                        }
                        else Log("ceiling lurker", "no lurker", false);

                        var devilKinds = new[] { "imp", "fiend", "sunderer", "tormentor" };
                        var devils = new System.Collections.Generic.List<EnemyBrain>();
                        foreach (var dk in devilKinds) devils.Add(dd.ServerDebugSpawn(dk, local.transform.position + local.transform.forward * 14f + local.transform.right * (devils.Count * 2f - 3f), false));
                        yield return new WaitForSeconds(0.4f);
                        bool devilsOk = devils.All(dv => dv != null) && devils[0] is ImpBrain && devils[1] is FiendBrain && devils[2] is SundererBrain && devils[3] is TormentorBrain;
                        bool horned = devilsOk && devils.All(dv => dv.Rig != null && dv.Rig.GetComponentsInChildren<Transform>(true).Any(t => t.name == "DevilHorn"));
                        Log("devils", "spawned " + devils.Count(dv => dv != null) + " / 4, horned " + horned, devilsOk && horned);
                        foreach (var dv in devils) if (dv != null) dv.GetComponent<Health>().ServerDamage(1e6f, dv.transform.position);

                        var sdeb = local.GetComponent<PlayerDebuffs>();
                        var shp = local.GetComponent<Health>();
                        sdeb.ServerCleanse();
                        sdeb.ServerResetGrace();
                        shp.ServerHeal(shp.Max.Value);
                        shp.Shield.Value = 0f;
                        float beforePlain = shp.Current.Value;
                        shp.Unavoidable().ServerDamage(40f, local.transform.position + local.transform.forward);
                        float plainLoss = beforePlain - shp.Current.Value;
                        shp.ServerHeal(shp.Max.Value);
                        sdeb.ServerSunder();
                        sdeb.ServerSunder();
                        shp.Shield.Value = 0f;
                        float beforeSunder = shp.Current.Value;
                        shp.Unavoidable().ServerDamage(40f, local.transform.position + local.transform.forward);
                        float sunderLoss = beforeSunder - shp.Current.Value;
                        bool confused = sdeb.ServerConfuse(PlayerDebuffs.ConfuseSeconds) && sdeb.Confused;
                        int stacks = sdeb.Sunder;
                        sdeb.ServerCleanse();
                        Log("sundered and confused", $"stacks {stacks}, hit {plainLoss:F1} -> {sunderLoss:F1}, confused {confused}, cleared {!sdeb.Sundered && !sdeb.Bewildered}",
                            stacks == 2 && plainLoss > 0f && Mathf.Abs(sunderLoss / plainLoss - (1f + 2f * PlayerDebuffs.SunderPerStack)) < 0.05f && confused && !sdeb.Sundered && !sdeb.Bewildered);
                        shp.ServerHeal(shp.Max.Value);

                        var rubbleAt = local.transform.position + local.transform.forward * 6f;
                        rubbleAt.y = local.transform.position.y;
                        var rubble = dd.ServerSpawnRubble(rubbleAt, local.transform.forward);
                        yield return new WaitForSeconds(0.3f);
                        if (rubble != null)
                        {
                            var rh = rubble.Health;
                            float rubbleMax = rh.Max.Value;
                            bool carved = rubble.GetComponent<UnityEngine.AI.NavMeshObstacle>() != null;
                            float b0 = rh.Current.Value;
                            rh.Tag("Kick").ServerDamage(10f, local.transform.position, local.NetworkObjectId);
                            float kickLoss = b0 - rh.Current.Value;
                            float swing = KnightKit.SwingDamage;
                            float swings = rubbleMax / swing;
                            rh.ServerDamage(1e6f, local.transform.position, local.NetworkObjectId);
                            yield return new WaitForSeconds(0.3f);
                            bool gone = rubble == null || !rubble.IsSpawned;
                            Log("rubble walls", $"health {rubbleMax:F0} = {swings:F1} Knight swings, kick took {kickLoss:F0} of 10, carved {carved}, cleared {gone}",
                                swings >= 3f && swings <= 5.5f && kickLoss >= 25f && carved && gone);
                        }
                        else Log("rubble walls", "no rubble", false);

                        var aiHome = local.transform.position;
                        var aiFacing = local.transform.rotation;
                        var arena = DungeonDirector.Layout.Rooms.Where(r => r.Kind == RoomKind.Combat && !r.Under && r.Feature == RoomFeature.None && Mathf.Abs(Art.Vfx.Floor(r.Center + Vector3.up * 3f).y) < 0.5f).OrderByDescending(r => r.Size.x * r.Size.y).FirstOrDefault()
                            ?? DungeonDirector.Layout.Rooms.Where(r => !r.Under).OrderByDescending(r => r.Size.x * r.Size.y).First();
                        foreach (var e in EnemyBrain.All.ToArray()) if (e != null && !e.IsDead && !(e is BossBrain) && DungeonDirector.Layout.RoomAt(e.transform.position, 2f) == arena) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                        var lane = arena.Size.x >= arena.Size.y ? Vector3.right : Vector3.forward;
                        var aiStand = arena.Center - lane * ((lane.x > 0f ? arena.Size.x : arena.Size.y) * 0.35f) + Vector3.up * 0.1f;
                        local.GetComponent<FirstPersonMotor>().Teleport(aiStand, Quaternion.LookRotation(lane));
                        yield return new WaitForSeconds(0.5f);
                        var kegAt = local.transform.position + local.transform.forward * 1.5f;
                        var keg = dd.ServerDebugBreakable(Breakable.Kind.PowderBarrel, kegAt);
                        yield return new WaitForSeconds(0.3f);
                        if (keg != null)
                        {
                            var handle = keg.GetComponent<ThrowHandle>();
                            var lprog = local.GetComponent<Progression.PlayerProgress>();
                            handle.ServerDebugCarry(lprog);
                            yield return new WaitForSeconds(0.2f);
                            bool held = handle.Carried && Vector3.Distance(keg.transform.position, local.transform.position) < 2f;
                            var from = keg.transform.position;
                            handle.ServerThrow(local.transform.forward + Vector3.up * 0.2f);
                            yield return new WaitForSeconds(0.25f);
                            bool flew = keg != null && handle.Flying.Value;
                            float went = keg != null ? Vector3.Distance(from, keg.transform.position) : 0f;
                            yield return new WaitForSeconds(2.5f);
                            bool blew = keg == null || !keg.IsSpawned;
                            Log("powder barrel carry", $"held {held}, flying {flew}, moved {went:F1} m, exploded {blew}", held && flew && went > 1.5f && blew);
                        }
                        else Log("powder barrel carry", "no barrel", false);
                        local.GetComponent<Health>().ServerHeal(1e6f);

                        EnemyBrain.ForceWits = 1f;
                        var dodger = dd.ServerDebugSpawn("ghoul", local.transform.position + local.transform.forward * 9f, false);
                        yield return new WaitForSeconds(0.5f);
                        if (dodger != null)
                        {
                            for (int shot = 0; shot < 6 && dodger != null && dodger.Dodges == 0; shot++)
                            {
                                dodger.ServerAddThreat(local.NetworkObjectId, 500f);
                                var eyeAt = local.transform.position + Vector3.up * 1.5f;
                                Arrows.ServerFire(eyeAt, dodger.GetComponent<Health>().Center - eyeAt, 1f, Team.Enemies, local.NetworkObjectId, 14f);
                                yield return new WaitForSeconds(1f);
                                if (dodger != null && dodger.Dodges == 0) dodger.ServerDebugPlace(local.transform.position + local.transform.forward * 9f);
                            }
                            Log("enemy dodges", "dodges " + (dodger != null ? dodger.Dodges : -1) + ", " + (dodger != null ? dodger.TacticState : "") + ", you targetable " + local.GetComponent<PlayerLife>().Targetable, dodger != null && dodger.Dodges > 0);
                            if (dodger != null) dodger.GetComponent<Health>().ServerDamage(1e6f, dodger.transform.position);
                        }
                        else Log("enemy dodges", "no ghoul", false);

                        var burner = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f, false);
                        yield return new WaitForSeconds(0.5f);
                        if (burner != null)
                        {
                            burner.ServerAddThreat(local.NetworkObjectId, 500f);
                            var fireAt = burner.transform.position;
                            AiDanger.Mark(fireAt, 2.5f, 5f);
                            float outBy = 0f;
                            for (float w = 0f; w < 3.5f && burner != null; w += 0.1f)
                            {
                                yield return new WaitForSeconds(0.1f);
                                outBy = Mathf.Max(outBy, Vector3.Distance(new Vector3(fireAt.x, 0f, fireAt.z), new Vector3(burner.transform.position.x, 0f, burner.transform.position.z)));
                            }
                            Log("enemies leave danger", $"exits {burner.DangerExits}, now {outBy:F1} m from the centre", outBy > 2.5f);
                            AiDanger.Clear();
                            burner.GetComponent<Health>().ServerDamage(1e6f, burner.transform.position);
                        }
                        else Log("enemies leave danger", "no skeleton", false);

                        var kiter = dd.ServerDebugSpawn("archer", local.transform.position + local.transform.forward * 2.2f, false);
                        float gap = 0f;
                        for (float w = 0f; w < 6f && kiter != null; w += 0.1f)
                        {
                            kiter.ServerAddThreat(local.NetworkObjectId, 50f);
                            yield return new WaitForSeconds(0.1f);
                            gap = Mathf.Max(gap, Vector3.Distance(kiter.transform.position, local.transform.position));
                        }
                        if (kiter != null)
                        {
                            Log("ranged keep distance", $"kites {kiter.Kites}, gap {gap:F1} m, {kiter.TacticState}, you targetable {local.GetComponent<PlayerLife>().Targetable}", kiter.Kites > 0 && gap > 3.5f);
                            kiter.GetComponent<Health>().ServerDamage(1e6f, kiter.transform.position);
                        }
                        else Log("ranged keep distance", "no archer", false);

                        var mender = dd.ServerDebugSpawn("necromancer", local.transform.position + local.transform.forward * 9f, false);
                        var fleer = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 3f, false);
                        yield return new WaitForSeconds(0.6f);
                        if (mender != null && fleer != null)
                        {
                            var hh = fleer.GetComponent<Health>();
                            float startGap = Vector3.Distance(fleer.transform.position, mender.transform.position), nearest = startGap;
                            hh.ServerDamage(hh.Max.Value * 0.8f, local.transform.position);
                            for (float w = 0f; w < 3f && fleer != null && mender != null; w += 0.1f)
                            {
                                yield return new WaitForSeconds(0.1f);
                                nearest = Mathf.Min(nearest, Vector3.Distance(fleer.transform.position, mender.transform.position));
                            }
                            bool closer = nearest < startGap - 2f;
                            Log("retreat to healer", $"retreats {fleer.Retreats}, closer {closer} ({startGap:F1} -> {nearest:F1} m), {fleer.TacticState}", fleer.Retreats > 0 && closer);
                        }
                        else Log("retreat to healer", "spawn failed", false);
                        foreach (var leftover in new[] { mender, fleer }) if (leftover != null && !leftover.IsDead) leftover.GetComponent<Health>().ServerDamage(1e6f, leftover.transform.position);

                        var hurlFrom = local.transform.forward;
                        for (int k = 0; k < 8; k++)
                        {
                            var dirK = Quaternion.Euler(0f, 45f * k, 0f) * local.transform.forward;
                            dirK.y = 0f;
                            dirK.Normalize();
                            var eyeK = local.transform.position + Vector3.up * 1.5f;
                            if (Physics.Linecast(eyeK, eyeK + dirK * 10f, ~0, QueryTriggerInteraction.Ignore)) continue;
                            hurlFrom = dirK;
                            break;
                        }
                        var hurler = dd.ServerDebugSpawn("brute", local.transform.position + hurlFrom * 9f, false, true) as BruteBrain;
                        yield return new WaitForSeconds(0.4f);
                        if (hurler != null)
                        {
                            var hurlKeg = dd.ServerDebugBreakable(Breakable.Kind.PowderBarrel, hurler.transform.position + hurler.transform.right * 1.8f);
                            yield return new WaitForSeconds(0.3f);
                            bool started = hurlKeg != null && hurler.ServerDebugHurl(local.GetComponent<Health>());
                            for (float w = 0f; w < 3.5f && hurlKeg != null && hurlKeg.IsSpawned; w += 0.1f)
                            {
                                local.GetComponent<Health>().ServerSetFraction(1f);
                                yield return new WaitForSeconds(0.1f);
                            }
                            bool hurlBlew = hurlKeg == null || !hurlKeg.IsSpawned;
                            Log("brute hurls barrel", $"started {started} ({hurler.HurlWhy}), hurls {hurler.Hurls}, exploded {hurlBlew}", started && hurler.Hurls > 0 && hurlBlew);
                            if (!hurler.IsDead) hurler.GetComponent<Health>().ServerDamage(1e6f, hurler.transform.position);
                        }
                        else Log("brute hurls barrel", "no brute", false);
                        local.GetComponent<Health>().ServerHeal(1e6f);

                        var rallier = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 10f, true, true);
                        var rallyMates = new[]
                        {
                            dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 10f + local.transform.right * 2.5f, false, true),
                            dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 10f - local.transform.right * 2.5f, false, true),
                        };
                        yield return new WaitForSeconds(0.4f);
                        if (rallier != null)
                        {
                            var rhh = rallier.GetComponent<Health>();
                            rhh.ServerSetFraction(0.45f);
                            rhh.ServerDamage(1f, local.transform.position, local.NetworkObjectId);
                            yield return new WaitForSeconds(0.2f);
                            Log("elite rally", $"rallies {rallier.Rallies}", rallier.Rallies > 0);
                        }
                        else Log("elite rally", "no elite", false);
                        foreach (var leftover in rallyMates.Append(rallier)) if (leftover != null && !leftover.IsDead) leftover.GetComponent<Health>().ServerDamage(1e6f, leftover.transform.position);

                        {
                            var lhealth = local.GetComponent<Health>();
                            var ldeb = local.GetComponent<PlayerDebuffs>();
                            var llife = local.GetComponent<PlayerLife>();
                            var fwd = local.transform.forward;
                            ClearStrays(local.transform.position, 30f, null);

                            var screenFolk = new System.Collections.Generic.List<EnemyBrain>();
                            for (int c = 0; c < 8; c++)
                            {
                                var f = dd.ServerDebugSpawn("skeleton", local.transform.position + fwd * 9f + local.transform.right * (c - 4) * 0.8f, false, true);
                                if (f != null) screenFolk.Add(f);
                            }
                            var core = dd.ServerDebugRoomCore(DungeonDirector.CoreKind.Necromancer, local.transform.position, screenFolk);
                            yield return new WaitForSeconds(1.3f);
                            if (core != null && screenFolk.Count >= 3)
                            {
                                float coreFar = Vector3.Distance(core.transform.position, local.transform.position);
                                float screenFar = screenFolk.Where(f => f != null).Average(f => Vector3.Distance(f.transform.position, local.transform.position));
                                bool halo = core.transform.Find("CoreHalo") != null;
                                int buffed = screenFolk.Count(f => f != null && f.Bannered);
                                core.GetComponent<Health>().ServerDamage(1e6f, core.transform.position, local.NetworkObjectId);
                                yield return new WaitForSeconds(0.3f);
                                int stillBuffed = screenFolk.Count(f => f != null && !f.IsDead && f.Bannered);
                                Log("room core", $"core {core.IsCore}, halo {halo}, back {coreFar:F1} vs screen {screenFar:F1} m, buffed {buffed}/{screenFolk.Count}, after the fall {stillBuffed}, routed {core.Routed}",
                                    core.IsCore && halo && coreFar > screenFar + 1f && buffed >= screenFolk.Count / 2 && stillBuffed == 0 && core.Routed > 0);
                            }
                            else Log("room core", "no core or screen", false);
                            foreach (var f in screenFolk) if (f != null && !f.IsDead) f.GetComponent<Health>().ServerDamage(1e6f, f.transform.position);
                            if (core != null && !core.IsDead) core.GetComponent<Health>().ServerDamage(1e6f, core.transform.position);

                            lhealth.ServerHeal(1e6f);
                            EnemyBrain.SeizeInTests = true;
                            EnemyBrain.ForceIsolated = lhealth;
                            var grabber = dd.ServerDebugSpawn("ghoul", local.transform.position + fwd * 2f, false, true) as GhoulBrain;
                            yield return new WaitForSeconds(0.3f);
                            if (grabber != null)
                            {
                                var start = local.transform.position;
                                bool grabbed = grabber.ServerDebugGrab(lhealth) && ldeb.Dragged && ldeb.Rooted;
                                float pulled = 0f;
                                for (float w = 0f; w < 1.6f; w += 0.1f)
                                {
                                    lhealth.ServerHeal(1e6f);
                                    yield return new WaitForSeconds(0.1f);
                                    pulled = Mathf.Max(pulled, Vector3.Distance(start, local.transform.position));
                                }
                                var ghoulHealth = grabber.GetComponent<Health>();
                                for (int h = 0; h < 3; h++) ghoulHealth.ServerDamage(1f, grabber.transform.position, local.NetworkObjectId);
                                yield return new WaitForSeconds(0.2f);
                                bool hitFreed = !ldeb.Seized && !grabber.Seizing;
                                for (float w = 0f; w < 4f && grabber.IsStunned; w += 0.1f) yield return new WaitForSeconds(0.1f);
                                bool regrab = grabber.ServerDebugGrab(lhealth) && ldeb.Dragged;
                                for (int m = 0; m < 12; m++) ldeb.ServerStruggle();
                                bool mashFreed = !ldeb.Seized && ldeb.SeizesBroken >= 2;
                                Log("grab drag break", $"grabbed {grabbed}, dragged {pulled:F1} m, hits freed {hitFreed}, mash freed {mashFreed} (regrab {regrab})", grabbed && pulled > 1.2f && hitFreed && regrab && mashFreed);
                                if (!grabber.IsDead) ghoulHealth.ServerDamage(1e6f, grabber.transform.position);
                            }
                            else Log("grab drag break", "no ghoul", false);
                            EnemyBrain.ForceIsolated = null;
                            lhealth.ServerHeal(1e6f);

                            var pinner = dd.ServerDebugSpawn("brute", local.transform.position + fwd * 2.5f, false, true) as BruteBrain;
                            yield return new WaitForSeconds(0.3f);
                            if (pinner != null)
                            {
                                bool pinned = pinner.ServerDebugPin(lhealth) && ldeb.PinnedDown;
                                bool helpless = !llife.CanAct;
                                yield return null;
                                bool bonded = pinner.Rig != null && local.Rig != null && pinner.Rig.Bond == Art.BondKind.Pinning && local.Rig.Bond == Art.BondKind.Pinned && pinner.Rig.Gait == Art.GaitKind.Stomp;
                                Log("seize body motion", $"pinner leans on victim and victim struggles {bonded}", bonded);
                                for (int m = 0; m < 12; m++) ldeb.ServerStruggle();
                                bool heldOnMash = ldeb.PinnedDown;
                                var pinnerHealth = pinner.GetComponent<Health>();
                                var mate = PlayerLife.All.FirstOrDefault(pl => pl != null && pl.gameObject != local.gameObject);
                                ulong ally = mate != null ? mate.NetworkObjectId : ulong.MaxValue - 1;
                                for (int h = 0; h < 3; h++) pinnerHealth.ServerDamage(1f, pinner.transform.position, ally);
                                yield return new WaitForSeconds(0.2f);
                                bool allyFreed = !ldeb.Seized && !pinner.Seizing && ldeb.SeizesRescued >= 1;
                                yield return new WaitForSeconds(1f);
                                bool repin = pinner.ServerDebugPin(lhealth) && ldeb.PinnedDown;
                                for (int m = 0; m < 60; m++) ldeb.ServerStruggle();
                                bool aloneFreed = !ldeb.Seized;
                                Log("pin freed by ally", $"pinned {pinned}, helpless {helpless}, held through 12 mashes {heldOnMash}, ally hits freed {allyFreed}, alone mash freed {aloneFreed} (repin {repin}, ally can free {ldeb.AllyCanFree})",
                                    pinned && helpless && heldOnMash && allyFreed && repin && aloneFreed && llife.CanAct);
                                if (!pinner.IsDead) pinnerHealth.ServerDamage(1e6f, pinner.transform.position);
                            }
                            else Log("pin freed by ally", "no brute", false);
                            lhealth.ServerHeal(1e6f);

                            var stalker = dd.ServerDebugSpawn("skeleton", local.transform.position + fwd * 12f, false, true);
                            yield return new WaitForSeconds(0.3f);
                            if (stalker != null)
                            {
                                var stalkerHealth = stalker.GetComponent<Health>();
                                stalker.ServerStun(7f);
                                stalker.ServerAggroNearest();
                                EnemyBrain.ForceIsolated = stalkerHealth;
                                yield return new WaitForSeconds(2f);
                                float calm = stalker.ThreatOf(local.NetworkObjectId);
                                EnemyBrain.ForceIsolated = lhealth;
                                yield return new WaitForSeconds(2f);
                                float hunted = stalker.ThreatOf(local.NetworkObjectId);
                                EnemyBrain.ForceIsolated = null;
                                bool solo = PlayerLife.All.Count(pl => pl != null) > 1 || !EnemyBrain.IsIsolated(llife);
                                Log("hunts the isolated", $"threat {calm:F1} -> {hunted:F1} after two seconds apart, hunts {stalker.PreyHunts}, a lone player is not prey {solo}", hunted > calm + 4f && stalker.PreyHunts > 0 && solo);
                                EnemyBrain.ForceIsolated = null;
                                stalkerHealth.ServerDamage(1e6f, stalker.transform.position);
                            }
                            else Log("hunts the isolated", "no skeleton", false);
                            EnemyBrain.ForceIsolated = null;
                            EnemyBrain.SeizeInTests = false;
                        }

                        EnemyBrain.ForceWits = 0f;
                        var lprog2 = local.GetComponent<Progression.PlayerProgress>();
                        ClearStrays(local.transform.position, 30f, null);
                        var urnTarget = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 4f, false, true);
                        var urn = dd.ServerDebugBreakable(Breakable.Kind.Urn, local.transform.position + local.transform.forward * 1.2f);
                        yield return new WaitForSeconds(1.8f);
                        if (urn != null && urnTarget != null)
                        {
                            var uh = urn.GetComponent<ThrowHandle>();
                            var th = urnTarget.GetComponent<Health>();
                            float before = th.Current.Value;
                            uh.ServerDebugCarry(lprog2);
                            yield return new WaitForSeconds(0.2f);
                            ClearStrays(local.transform.position, 30f, urnTarget);
                            string urnState = $"carried {uh.Carried} alive {urn != null && urn.IsSpawned}";
                            uh.ServerThrow(th.Center - (local.transform.position + Vector3.up * 1.6f));
                            urnState += $", flying {uh.Flying.Value}";
                            bool urnStun = false;
                            for (float w = 0f; w < 1.5f && urnTarget != null; w += 0.05f)
                            {
                                yield return new WaitForSeconds(0.05f);
                                urnStun |= urnTarget != null && urnTarget.IsStunned;
                            }
                            bool urnBroke = urn == null || !urn.IsSpawned;
                            float urnHurt = urnTarget != null ? before - th.Current.Value : before;
                            urnState += $", landed {uh.LastLanding}, target at {(urnTarget != null ? urnTarget.transform.position.ToString("F1") : "gone")}, thrown from {local.transform.position:F1}";
                            int slicks = OilSlick.All.Count;
                            var jar = dd.ServerDebugBreakable(Breakable.Kind.OilJar, local.transform.position + local.transform.forward * 1.2f);
                            yield return new WaitForSeconds(0.3f);
                            bool spilled = false;
                            string jarState = jar == null ? "no jar" : "";
                            if (jar != null)
                            {
                                var jh = jar.GetComponent<ThrowHandle>();
                                jh.ServerDebugCarry(lprog2);
                                yield return new WaitForSeconds(0.2f);
                                jarState = $"carried {jh.Carried}{(jh.Carried ? "" : " (" + jh.DropWhy + ", kind " + jar.Type.Value + ")")}";
                                jh.ServerThrow(local.transform.forward + Vector3.up * 0.1f);
                                yield return new WaitForSeconds(1.5f);
                                spilled = OilSlick.All.Count > slicks;
                                jarState += $" landed {jh.LastLanding}, broke {jar == null || !jar.IsSpawned}, slicks {slicks} -> {OilSlick.All.Count}";
                            }
                            Log("throwables", $"{urnState}, urn broke {urnBroke}, hit for {urnHurt:F0}, stunned {urnStun}, oil jar spilled {spilled} ({jarState})", urnBroke && urnHurt > 0f && urnStun && spilled);
                            foreach (var slick in OilSlick.All.ToArray()) if (slick != null && slick.IsSpawned) slick.NetworkObject.Despawn();
                        }
                        else Log("throwables", "spawn failed", false);
                        if (urnTarget != null && !urnTarget.IsDead) urnTarget.GetComponent<Health>().ServerDamage(1e6f, urnTarget.transform.position);

                        var crumbleRoom = DungeonDirector.Layout.RoomAt(local.transform.position, 2f) ?? arena;
                        var savedPit = crumbleRoom.Pit;
                        var tileAt = local.transform.position + local.transform.forward * 3f;
                        crumbleRoom.Pit = new Rect(tileAt.x - CrumbleFloor.Tile / 2f, tileAt.z - CrumbleFloor.Tile / 2f, CrumbleFloor.Tile, CrumbleFloor.Tile);
                        var crumble = dd.ServerDebugCrumble(crumbleRoom);
                        yield return new WaitForSeconds(0.3f);
                        if (crumble != null)
                        {
                            local.GetComponent<FirstPersonMotor>().Teleport(new Vector3(tileAt.x, local.transform.position.y + 0.1f, tileAt.z), local.transform.rotation);
                            bool shook = false;
                            for (float w = 0f; w < 2f && crumble.FallenCount == 0; w += 0.1f)
                            {
                                yield return new WaitForSeconds(0.1f);
                                shook |= crumble.Cracking.Value != 0UL;
                            }
                            Log("crumbling floor", $"tiles {crumble.Count}, cracked {shook}, fallen {crumble.FallenCount}, you at {local.transform.position} over {crumbleRoom.Pit}", crumble.Count == 1 && shook && crumble.FallenCount == 1);
                            crumble.NetworkObject.Despawn();
                        }
                        else Log("crumbling floor", "no crumble floor", false);
                        crumbleRoom.Pit = savedPit;
                        EnemyBrain.ForceWits = -1f;
                        local.GetComponent<Health>().ServerHeal(1e6f);
                        local.GetComponent<FirstPersonMotor>().Teleport(aiHome, aiFacing);
                        yield return new WaitForSeconds(0.3f);

                        var ct = dd.ServerDebugSpawn("cantor", local.transform.position + local.transform.forward * 9f, false) as CantorBrain;
                        if (ct != null)
                        {
                            var hdeb = local.GetComponent<PlayerDebuffs>();
                            hdeb.ServerCleanse();
                            hdeb.ServerResetGrace();
                            ct.ServerDebugHush(local.transform.position, 0.6f);
                            yield return null;
                            bool specialTell = ct != null && (ct.Status.Value & 4) != 0;
                            Log("special tell glyph", "a cantor singing its hush shows the attack glyph: " + specialTell, specialTell);
                            for (float t = 0f; t < 1.2f && ct != null && ct.Hushes == 0; t += 0.1f) { local.GetComponent<Health>().ServerSetFraction(1f); ct.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                            yield return new WaitForSeconds(0.2f);

                            if (!hdeb.Silenced && ct != null)
                            {
                                hdeb.ServerResetGrace();
                                int h0 = ct.Hushes;
                                ct.ServerDebugHush(local.transform.position, 0.4f);
                                for (float t = 0f; t < 1f && ct != null && ct.Hushes == h0; t += 0.1f) yield return new WaitForSeconds(0.1f);
                                yield return null;
                            }
                            bool hushed = hdeb.Silenced, locked = UI.Binds.AbilityLock != null && UI.Binds.AbilityLock();
                            hdeb.ServerCleanse();
                            yield return new WaitForSeconds(0.2f);

                            hdeb.ServerCleanse();
                            yield return new WaitForSeconds(0.1f);
                            hdeb.ServerResetGrace();
                            bool dazedNow = hdeb.ServerDaze(1.5f);
                            yield return null;
                            float turn = hdeb.TurnMultiplier;
                            hdeb.ServerCleanse();
                            yield return null;
                            Log("dazed", "took " + dazedNow + ", turning x" + turn.ToString("F2") + ", cleansed " + !hdeb.Dazed, dazedNow && Mathf.Abs(turn - PlayerDebuffs.DazedTurn) < 0.01f && !hdeb.Dazed);
                            Log("cantor silence", "hushes " + (ct != null ? ct.Hushes : -1) + ", silenced " + hushed + ", keys locked " + locked + ", cleansed " + !hdeb.Silenced, hushed && locked && !hdeb.Silenced);
                            if (ct != null) ct.GetComponent<Health>().ServerDamage(1e6f, ct.transform.position);
                        }
                        else Log("cantor silence", "no prefab", false);

                        {
                            var fdeb = local.GetComponent<PlayerDebuffs>();
                            var fhp = local.GetComponent<Health>();
                            var fwd = Flat3(local.transform.forward).normalized;
                            string why = "";

                            fdeb.ServerCleanse(); fdeb.ServerResetGrace();
                            fdeb.ServerCurse(4f, ulong.MaxValue);
                            yield return null;
                            bool weak = Mathf.Abs(fdeb.DamageMultiplier - PlayerDebuffs.WeaknessDamage * (1f + PlayerDebuffs.DrunkCourage * fdeb.Drunk)) < 0.01f;
                            fdeb.ServerCleanse();

                            bool slowed = false, followed = false;
                            var mg = dd.ServerDebugSpawn("magus", local.transform.position + fwd * 9f, false) as RimeMagusBrain;
                            if (mg != null)
                            {
                                mg.ServerDebugStorm(fhp, 0.3f);
                                for (float t = 0f; t < 1.5f && !fdeb.Frostbitten; t += 0.1f) { fhp.ServerSetFraction(1f); mg.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                                slowed = fdeb.Frostbitten;
                                var p0 = mg.StormPosition;
                                var fmot = local.GetComponent<FirstPersonMotor>();
                                fmot.Teleport(local.transform.position + Quaternion.Euler(0f, 90f, 0f) * fwd * 4f, local.transform.rotation);
                                yield return new WaitForSeconds(0.8f);
                                followed = mg.StormUp && Vector3.Distance(Flat3(mg.StormPosition), Flat3(p0)) > 0.8f;
                                if (!followed) why += " (storm up " + mg.StormUp + ", moved " + Vector3.Distance(Flat3(mg.StormPosition), Flat3(p0)).ToString("F2") + " m, magus alive " + !mg.IsDead + ")";
                                mg.GetComponent<Health>().ServerDamage(1e6f, mg.transform.position);
                            }
                            else why += " no magus";
                            fdeb.ServerCleanse(); fdeb.ServerResetGrace();

                            bool blind = false;
                            var lp = dd.ServerDebugSpawn("lamprey", local.transform.position + fwd * 7f, false) as InkLampreyBrain;
                            if (lp != null)
                            {
                                lp.ServerDebugSpit(local.transform.position, 0.3f);
                                for (float t = 0f; t < 1.2f && !fdeb.Blinded; t += 0.1f) { fhp.ServerSetFraction(1f); lp.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                                blind = fdeb.Blinded && PlayerDebuffs.LocalBlind;
                                lp.GetComponent<Health>().ServerDamage(1e6f, lp.transform.position);
                            }
                            else why += " no lamprey";
                            fdeb.ServerCleanse(); fdeb.ServerResetGrace();

                            bool cursed = false, harder = false, lifted = false;
                            var hg = dd.ServerDebugSpawn("hag", local.transform.position + fwd * 8f, false) as WitheringHagBrain;
                            if (hg != null)
                            {
                                hg.ServerDebugGaze(local.transform.position, 0.3f);
                                for (float t = 0f; t < 1.2f && !fdeb.Accursed; t += 0.1f) { fhp.ServerSetFraction(1f); hg.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                                cursed = fdeb.Accursed;
                                fhp.ServerSetFraction(1f);
                                yield return null;
                                float h0 = fhp.Current.Value;
                                fhp.ServerDamage(20f, local.transform.position + Vector3.forward);
                                float lostCursed = h0 - fhp.Current.Value;
                                fdeb.HexUntil.Value = 0;
                                fhp.ServerSetFraction(1f);
                                yield return null;
                                h0 = fhp.Current.Value;
                                fhp.ServerDamage(20f, local.transform.position + Vector3.forward);
                                float lostPlain = h0 - fhp.Current.Value;
                                harder = lostPlain > 0f && Mathf.Abs(lostCursed / lostPlain - PlayerDebuffs.CurseTaken) < 0.08f;
                                if (!harder) why += " taken " + lostCursed.ToString("F1") + " vs " + lostPlain.ToString("F1");
                                fdeb.ServerAccurse(5f, hg.NetworkObjectId);
                                hg.GetComponent<Health>().ServerDamage(1e6f, hg.transform.position);
                                yield return new WaitForSeconds(0.3f);
                                lifted = !fdeb.Accursed;
                            }
                            else why += " no hag";
                            fdeb.ServerCleanse(); fdeb.ServerResetGrace();
                            fhp.ServerSetFraction(1f);

                            bool tolled = false;
                            var rg = dd.ServerDebugSpawn("ringer", local.transform.position + fwd * 5f, false) as BellringerBrain;
                            if (rg != null)
                            {
                                rg.ServerDebugToll(0.3f);
                                for (float t = 0f; t < 2f && !fdeb.Silenced; t += 0.1f) { fhp.ServerSetFraction(1f); rg.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                                tolled = fdeb.Silenced;
                                rg.GetComponent<Health>().ServerDamage(1e6f, rg.transform.position);
                            }
                            else why += " no ringer";
                            fdeb.ServerCleanse(); fdeb.ServerResetGrace();
                            fhp.ServerSetFraction(1f);

                            {
                                var sk = dd.ServerDebugSpawn("skeleton", local.transform.position + fwd * 2.2f, false);
                                bool began = false, spent = false, bit = false; float pm = 1f;
                                if (sk != null)
                                {
                                    yield return null;
                                    for (int tries = 0; tries < 5 && !began; tries++) { began = sk.ServerDebugSwing(); if (!began) yield return new WaitForSeconds(0.2f); }
                                    for (float t = 0f; t < 3f && !sk.Recovering; t += 0.05f) { fhp.ServerSetFraction(1f); yield return new WaitForSeconds(0.05f); }
                                    spent = sk.Recovering;
                                    yield return null;
                                    bit = (sk.Status.Value & 64) != 0;
                                    if (spent) pm = Classes.Combos.ServerMultiplier(sk.GetComponent<Health>(), local.GetComponent<PlayerProgress>());
                                    sk.GetComponent<Health>().ServerDamage(1e6f, sk.transform.position);
                                }
                                fhp.ServerSetFraction(1f);
                                Log("punish the opening", "swung " + began + ", spent after the blow " + spent + ", synced " + bit + ", damage x" + pm.ToString("F2"),
                                    began && spent && bit && pm >= Classes.Combos.PunishMultiplier - 0.001f);
                            }

                            {
                                var hb = dd.ServerSpawnHearth(local.transform.position + Quaternion.Euler(0f, 90f, 0f) * fwd * 2.5f);
                                bool litOk = false, warmed = false;
                                if (hb != null)
                                {
                                    yield return null;
                                    hb.ServerLight();
                                    litOk = hb.Lit.Value;
                                    fdeb.ServerCleanse(); fdeb.ServerFrostbite(6f);
                                    yield return new WaitForSeconds(0.8f);
                                    warmed = !fdeb.Frostbitten && World.HearthBrazier.Warms(local.transform.position);
                                    hb.NetworkObject.Despawn();
                                }
                                Log("hearth brazier", "spawned " + (hb != null) + ", lit " + litOk + ", frost melted by it " + warmed, hb != null && litOk && warmed);
                            }
                            Log("debuff foes", "weakness x" + PlayerDebuffs.WeaknessDamage + " " + weak + ", blizzard slows " + slowed + " follows " + followed + ", ink blinds " + blind
                                + ", evil eye curses " + cursed + " x" + PlayerDebuffs.CurseTaken + " " + harder + " lifts with the hag " + lifted + ", toll silences " + tolled + why,
                                weak && slowed && followed && blind && cursed && harder && lifted && tolled);
                        }

                        {
                            var adeb = local.GetComponent<PlayerDebuffs>();
                            var ahp = local.GetComponent<Health>();
                            var hush = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f, false);
                            var conc = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f - local.transform.right * 2f, false);
                            if (hush != null && conc != null)
                            {
                                hush.ServerStun(10f); conc.ServerStun(10f);
                                hush.ServerMakeElite(EliteAffix.Hushing);
                                conc.ServerMakeElite(EliteAffix.Concussive);
                                adeb.ServerCleanse();
                                adeb.ServerResetGrace();
                                local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                                yield return new WaitForSeconds(0.1f);
                                ahp.ServerSetFraction(1f);
                                ahp.Shield.Value = 0f;
                                ahp.ServerDamage(5f, hush.transform.position, hush.NetworkObjectId);
                                ahp.ServerDamage(5f, conc.transform.position, conc.NetworkObjectId);
                                yield return null;
                                bool sil = adeb.Silenced, daz = adeb.Dazed;
                                adeb.ServerCleanse();
                                Log("hushing and concussive", "silenced " + sil + ", dazed " + daz + ", zeroed by " + ahp.LastZeroedBy + ", tags " + EliteAffixes.Tag(EliteAffix.Hushing) + "/" + EliteAffixes.Tag(EliteAffix.Concussive), sil && daz);
                                hush.GetComponent<Health>().ServerDamage(1e6f, hush.transform.position);
                                conc.GetComponent<Health>().ServerDamage(1e6f, conc.transform.position);
                            }
                        }

                        {
                            var ta = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f + local.transform.right * 2f, false);
                            var tb = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f + local.transform.right * 4f, false);
                            if (ta != null && tb != null)
                            {
                                ta.ServerStun(10f); tb.ServerStun(10f);
                                bool bound = EnemyBrain.ServerBind(ta, tb) && ta.AffixKind == EliteAffix.Soulbound && ta.TwinId.Value == tb.NetworkObjectId;
                                var ha = ta.GetComponent<Health>();
                                var hb = tb.GetComponent<Health>();
                                ha.ServerDamage(ha.Current.Value * 3f + 200f, local.transform.position, local.NetworkObjectId);
                                yield return null;
                                bool fell = ha.IsAlive && ta.ServerSevered;
                                ha.ServerDamage(ha.Max.Value * 3f, local.transform.position, local.NetworkObjectId);
                                bool immune = ha.IsAlive;
                                ta.ServerDebugEndWindow();
                                yield return new WaitForSeconds(0.2f);
                                bool rose = ha.IsAlive && !ta.ServerSevered && ha.Fraction > 0.4f;
                                ha.ServerDamage(ha.Current.Value * 3f + 200f, local.transform.position, local.NetworkObjectId);
                                yield return null;
                                bool fellAgain = ha.IsAlive && ta.ServerSevered;
                                hb.ServerDamage(hb.Current.Value * 3f + 200f, local.transform.position, local.NetworkObjectId);
                                yield return new WaitForSeconds(0.2f);
                                bool both = !ha.IsAlive && !hb.IsAlive;
                                Log("soulbound twins", "bound " + bound + ", fell " + fell + ", immune severed " + immune + ", rose " + rose + ", fell again " + fellAgain + ", died together " + both,
                                    bound && fell && immune && rose && fellAgain && both);
                                if (ha.IsAlive) ha.ServerDamage(1e6f, ta.transform.position);
                                if (hb.IsAlive) hb.ServerDamage(1e6f, tb.transform.position);
                            }
                            else Log("soulbound twins", "no spawn", false);
                        }
                        local.GetComponent<Health>().ServerSetFraction(1f);

                        {
                            {
                                var cp = local.GetComponent<PlayerProgress>();
                                bool had = cp.HasRelic(Relic.CinderCrown);
                                if (!had) cp.ServerAddRelic(Relic.CinderCrown);
                                var spot = local.transform.position + local.transform.forward * 6f;
                                var first = dd.ServerDebugSpawn("skeleton", spot, false, calm: true);
                                int live0 = Loot.CinderCrown.Live;
                                if (first != null) first.GetComponent<Health>().ServerDamage(1e6f, local.transform.position, local.NetworkObjectId);
                                int live1 = Loot.CinderCrown.Live;
                                var second = dd.ServerDebugSpawn("skeleton", first != null ? first.transform.position : spot, false, calm: true);
                                var sh = second != null ? second.GetComponent<Health>() : null;
                                yield return new WaitForSeconds(0.3f);

                                if (second != null) Loot.CinderCrown.ServerDrop(cp, second.transform.position);
                                float hp0 = sh != null ? sh.Current.Value : 0f;
                                yield return new WaitForSeconds(1.2f);
                                float hp1 = sh != null ? sh.Current.Value : 0f;
                                bool scorched = sh != null && sh.Scorched.Value;
                                if (sh != null && sh.IsAlive) sh.ServerDamage(1e6f, local.transform.position, local.NetworkObjectId);
                                if (!had) cp.ServerRemoveRelic(Relic.CinderCrown);

                                {
                                    bool hadPh = cp.HasRelic(Relic.PhoenixFeather);
                                    if (!cp.HasRelic(Relic.CinderCrown)) cp.ServerAddRelic(Relic.CinderCrown);
                                    if (!hadPh) cp.ServerAddRelic(Relic.PhoenixFeather);
                                    var myH = local.GetComponent<Health>();
                                    myH.ServerSetFraction(0.6f);

                                    float rbHealed = 0f;
                                    System.Action<Health, float> rbHook = (hh, amt) => { if (hh == myH) rbHealed += amt; };
                                    Health.AnyHealed += rbHook;
                                    float rb0 = myH.Current.Value;
                                    Loot.CinderCrown.ServerDrop(cp, local.transform.position);
                                    yield return new WaitForSeconds(1.2f);
                                    Health.AnyHealed -= rbHook;
                                    float rb1 = rb0 + rbHealed;
                                    if (!hadPh) cp.ServerRemoveRelic(Relic.PhoenixFeather);
                                    if (!had) cp.ServerRemoveRelic(Relic.CinderCrown);
                                    myH.ServerSetFraction(1f);
                                    Log("reborn in flame", "standing in own patch " + rb0.ToString("F0") + " -> " + rb1.ToString("F0"), rb1 > rb0);
                                }
                                Log("cinder crown", "patches " + live0 + " -> " + live1 + ", foe in it " + hp0.ToString("F0") + " -> " + hp1.ToString("F0") + ", scorched " + scorched,
                                    live1 > live0 && hp1 < hp0);
                            }
                            {
                                bool named = true;
                                foreach (FloorEvent fe in System.Enum.GetValues(typeof(FloorEvent)))
                                    if (fe != FloorEvent.None && (DungeonDirector.EventName(fe).Length == 0 || DungeonDirector.EventText(fe).Length == 0)) named = false;
                                dd.ServerDebugEvent(FloorEvent.Gilded);
                                float gildX = DungeonDirector.EventGold;
                                dd.ServerDebugEvent(FloorEvent.None);
                                Log("floor event", "five events named " + named + ", gilded gold x" + gildX.ToString("F2") + ", back to none " + (DungeonDirector.CurrentEvent == FloorEvent.None),
                                    named && System.Enum.GetValues(typeof(FloorEvent)).Length == 6 && Mathf.Approximately(gildX, 1.6f) && DungeonDirector.CurrentEvent == FloorEvent.None);
                            }
                            {
                                var spProg = local.GetComponent<PlayerProgress>();
                                float sp0 = spProg.SpeedMultiplier;
                                dd.ServerDebugEvent(FloorEvent.Quicksilver);
                                yield return null;
                                float sp1 = spProg.SpeedMultiplier;
                                dd.ServerDebugEvent(FloorEvent.None);
                                Log("new floor events", "quicksilver speed x" + (sp0 > 0f ? (sp1 / sp0).ToString("F2") : "?") + ", named " + DungeonDirector.EventName(FloorEvent.Quicksilver),
                                    (sp0 <= 0f || Mathf.Abs(sp1 / sp0 - 1.12f) < 0.02f) && DungeonDirector.EventName(FloorEvent.Quicksilver).Length > 0);
                            }
                        }

                        {
                            int clearedBefore = dd.RoomsClearedCount;
                            int clearRoom = dd.ServerDebugClearOneRoom();
                            for (float t = 0f; t < 2f && clearRoom >= 0 && !dd.RoomIsCleared(clearRoom); t += 0.25f) yield return new WaitForSeconds(0.25f);
                            Log("room cleared", "room " + clearRoom + " cleared " + (clearRoom >= 0 && dd.RoomIsCleared(clearRoom)) + ", rooms cleared " + clearedBefore + " -> " + dd.RoomsClearedCount,
                                clearRoom < 0 ? clearedBefore > 0 : dd.RoomIsCleared(clearRoom));
                        }

                        {
                            var far2 = DungeonDirector.Layout.Rooms.Where(r => r.Kind == RoomKind.Combat)
                                .OrderByDescending(r => Vector3.Distance(r.Center, local.transform.position)).Take(2).ToList();
                            var pr0 = far2.Count > 0 && UnityEngine.AI.NavMesh.SamplePosition(far2[0].Center, out var ph0, 6f, UnityEngine.AI.NavMesh.AllAreas) ? ph0.position : local.transform.position + Vector3.forward * 30f;
                            var pr1 = far2.Count > 1 && UnityEngine.AI.NavMesh.SamplePosition(far2[1].Center, out var ph1, 6f, UnityEngine.AI.NavMesh.AllAreas) ? ph1.position : pr0 + Vector3.right * 12f;
                            var band = dd.ServerSpawnPatrol(new System.Collections.Generic.List<Vector3> { pr0, pr1 }, 3);
                            yield return new WaitForSeconds(0.5f);
                            bool marching = band.Count == 3 && band.All(b => b.OnPatrol && b.Patrolling.Value) && band[0].Elite.Value;
                            bool heading = band.Count > 0 && Vector3.Distance(band[0].PatrolGoal, pr1) < 3.5f;
                            Log("patrol", band.Count + " in the band, marching " + marching + ", leader heading on " + heading, marching && heading);
                            foreach (var b in band) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                            yield return new WaitForSeconds(0.2f);
                        }

                        {
                            var kit = dd.ServerDebugShaftCat(local.transform.position + local.transform.forward * 1.2f);
                            if (kit != null)
                            {
                                yield return new WaitForSeconds(0.2f);
                                var kh = local.GetComponent<Health>();
                                kh.ServerSetFraction(0.5f);

                                local.GetComponent<PlayerDebuffs>().ServerCleanse();
                                kit.ServerDebugUse(sp);

                                for (float t = 0f; t < 1.5f && kh.Fraction <= 0.7f; t += 0.1f) yield return new WaitForSeconds(0.1f);
                                bool mended = kh.Fraction > 0.7f;
                                for (float t = 0f; t < 4f && kit != null && kit.IsSpawned; t += 0.2f) yield return new WaitForSeconds(0.2f);
                                if (!mended) Debug.Log("[Smoke] shaft cat why: fraction " + kh.Fraction.ToString("F2") + ", heal x" + kh.HealMultiplier.ToString("F2") + ", curse x" + local.GetComponent<PlayerDebuffs>().HealMultiplier.ToString("F2") + ", omen x" + Health.OmenPlayerHealScale.ToString("F2") + ", downed " + local.GetComponent<PlayerLife>().Downed.Value + ", woken " + kit.Woken.Value);
                                Log("shaft cat", "mended " + mended + ", gone after " + (kit == null || !kit.IsSpawned), mended && (kit == null || !kit.IsSpawned));
                                kh.ServerSetFraction(1f);
                            }
                            else Log("shaft cat", "no prefab", false);
                        }

                        {
                            var fwd = local.transform.forward; fwd.y = 0f; fwd.Normalize();
                            var rem = dd.ServerDebugRemains(local.transform.position + fwd * 1.6f, -fwd, 2);
                            if (rem != null)
                            {
                                yield return new WaitForSeconds(0.3f);
                                string prompt = rem.Prompt(sp);
                                int drops0 = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                                int page = UI.Journal.ExpeditionPage(2);
                                rem.ServerDebugUse(sp);

                                int drops1 = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                                yield return new WaitForSeconds(0.5f);
                                bool noted = page >= 0 && UI.Journal.Has(page);
                                Log("expedition remains", "prompt '" + prompt + "', searched " + rem.Searched.Value + ", drops +" + (drops1 - drops0) + ", page " + page + " noted " + noted + ", prompt after " + (rem.Prompt(sp) == null) + ", save untouched " + !Progression.Expedition.Found(2),
                                    prompt != null && rem.Searched.Value && drops1 - drops0 >= 4 && noted && rem.Prompt(sp) == null && !Progression.Expedition.Found(2) && UI.Journal.ExpeditionPage(4) >= 0);
                                rem.NetworkObject.Despawn();
                            }
                            else Log("expedition remains", "no prefab", false);
                        }

                        {
                            sp.ServerDebugRemoveRelic(Relic.LamplightersOil);
                            var torch = dd.ServerDebugTorch(local.transform.position + local.transform.forward * 1.5f);
                            if (torch != null)
                            {
                                yield return new WaitForSeconds(0.2f);
                                torch.ServerDebugCarry(sp);
                                yield return new WaitForSeconds(0.2f);

                                if (!torch.Carried) { torch.ServerDebugCarry(sp); yield return new WaitForSeconds(0.15f); }
                                bool lit = torch.Lit, hands = !local.GetComponent<PlayerLife>().CanAct;
                                torch.ServerDrop(local.transform.position);
                                yield return new WaitForSeconds(0.1f);
                                bool free = local.GetComponent<PlayerLife>().CanAct;
                                Log("hand torch", "lit " + lit + ", hands full while carried " + hands + ", free once set down " + free, lit && hands && free);

                                torch.ServerDebugCarry(sp);
                                yield return new WaitForSeconds(0.2f);
                                var feetT = local.transform.position;
                                torch.UseRpc(local.NetworkObject);
                                yield return new WaitForSeconds(0.2f);
                                bool standing = !torch.Carried && torch.Lit;
                                var restT = torch.Rest.Value - feetT;
                                float standY = restT.y;
                                restT.y = 0f;
                                torch.UseRpc(local.NetworkObject);
                                yield return new WaitForSeconds(0.2f);
                                bool retaken = torch.Carried;
                                torch.ServerDrop(local.transform.position);
                                Log("torch set down", "standing and lit " + standing + ", " + restT.magnitude.ToString("F2") + " m ahead, " + standY.ToString("F2") + " m above the feet, taken back up " + retaken,
                                    standing && restT.magnitude <= HandTorch.SetDownReach + 0.1f && Mathf.Abs(standY) < 0.6f && retaken);

                                if (sp.RelicCount >= Relics.MaxCarried) sp.ServerDebugRemoveRelic(sp.RelicAt(0));
                                sp.ServerAddRelic(Relic.LamplightersOil);
                                torch.ServerDebugCarry(sp);
                                yield return new WaitForSeconds(0.2f);
                                bool oiled = local.GetComponent<PlayerLife>().CanAct;
                                torch.ServerDrop(local.transform.position);
                                Log("lamplighter's oil", "fights with the torch " + oiled, oiled);

                                sp.ServerDebugRemoveRelic(Relic.LamplightersOil);
                                if (torch.IsSpawned) torch.NetworkObject.Despawn();
                            }
                            else Log("hand torch", "no prefab", false);
                        }

                        {
                            var pa = local.transform.position;
                            var pb = pa + local.transform.right * 4f;
                            var oath = dd.ServerDebugOath(pa, pb, pa + local.transform.forward * 3f);
                            if (oath != null)
                            {
                                yield return new WaitForSeconds(0.3f);
                                var stoneO = Carryable.All.OfType<OathStone>().LastOrDefault();
                                bool alone = oath.Pressed.Value == 1;
                                int keptBefore = dd.OathsKept;
                                if (stoneO != null) { stoneO.ServerDebugCarry(sp); yield return new WaitForSeconds(0.2f); stoneO.ServerDrop(pb); }
                                for (float t = 0f; t < 3f && !oath.Kept.Value; t += 0.2f) yield return new WaitForSeconds(0.2f);
                                Log("oath plates", "one plate alone " + alone + ", stone " + (stoneO != null) + ", kept " + oath.Kept.Value + ", coffer " + (dd.OathsKept - keptBefore), alone && oath.Kept.Value && dd.OathsKept == keptBefore + 1);
                                if (stoneO != null && stoneO.IsSpawned) stoneO.NetworkObject.Despawn();
                            }
                            else Log("oath plates", "no prefab", false);
                        }

                        {
                            var frAt = local.transform.position + local.transform.forward * 6f;
                            var fr = dd.ServerDebugSpawn("skeleton", frAt, false);
                            var gb = dd.ServerDebugSpawn("skeleton", frAt + Vector3.right * 3f, false);
                            if (fr != null && gb != null)
                            {
                                fr.ServerMakeElite(EliteAffix.Frenzied);
                                gb.ServerMakeElite(EliteAffix.Gravebound);
                                yield return new WaitForSeconds(0.2f);
                                bool calm = !fr.Frenzied;
                                var frh = fr.GetComponent<Health>();
                                frh.ServerSetFraction(0.4f);
                                bool frenzied = fr.Frenzied;
                                int piles0 = dd.GraveboundPileCount, made0 = dd.GraveboundPilesMade;
                                var gbAt = gb.transform.position;
                                gb.GetComponent<Health>().ServerDamage(1e6f, gbAt, local.NetworkObjectId);
                                yield return new WaitForSeconds(0.3f);
                                bool pile = dd.GraveboundPilesMade == made0 + 1;
                                local.GetComponent<FirstPersonMotor>().Teleport(gbAt + Vector3.up * 0.1f, local.transform.rotation);
                                yield return new WaitForSeconds(0.6f);
                                bool scattered = dd.GraveboundPileCount <= piles0;
                                Log("elite affixes", "frenzy only below half " + (calm && frenzied) + ", gravebound bones " + pile + ", stamped out " + scattered, calm && frenzied && pile && scattered);
                                if (fr.IsSpawned) fr.NetworkObject.Despawn();
                            }
                            else Log("elite affixes", "no skeleton", false);
                        }

                        {
                            var acAt = local.transform.position + local.transform.forward * 7f;
                            var ac = dd.ServerDebugSpawn("acolyte", acAt, false) as ChoirAcolyteBrain;
                            var mate = dd.ServerDebugSpawn("skeleton", acAt + Vector3.right * 2f, false);
                            if (ac != null && mate != null)
                            {
                                yield return new WaitForSeconds(0.3f);
                                mate.ServerStun(20f);
                                mate.ServerDebugPlace(ac.transform.position + ac.transform.right * 1.5f);
                                yield return new WaitForSeconds(0.1f);
                                ac.ServerBeginHymn();
                                for (float t = 0f; t < ChoirAcolyteBrain.HymnSeconds + 1f && ac.HymnsSung == 0; t += 0.2f) { local.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                                bool warded = mate.GetComponent<Health>().Shield.Value > 0f;
                                string choirWhy = "dist " + Vector3.Distance(mate.transform.position, ac.transform.position).ToString("F1") + ", mate alive " + !mate.IsDead + ", shield " + mate.GetComponent<Health>().Shield.Value.ToString("F0");
                                yield return new WaitForSeconds(0.2f);
                                var achp = ac.GetComponent<Health>();

                                ac.ServerDebugResetHymn();
                                ac.ServerBeginHymn();
                                yield return new WaitForSeconds(0.3f);
                                achp.ServerDamage(achp.Max.Value * 0.3f, ac.transform.position + Vector3.forward, local.NetworkObjectId);
                                yield return new WaitForSeconds(0.3f);
                                Log("choir acolyte", "hymn sung " + ac.HymnsSung + ", skeleton warded " + warded + ", broken " + ac.HymnsBroken + " (" + choirWhy + ")", ac.HymnsSung >= 1 && warded && ac.HymnsBroken >= 1);
                                foreach (var x in new EnemyBrain[] { ac, mate }) if (x != null && x.IsSpawned) x.NetworkObject.Despawn();
                            }
                            else Log("choir acolyte", "no prefab", false);
                        }

                        {
                            var srL = DungeonDirector.Layout.StartRoom;
                            var lc = srL.Center + Vector3.forward * 3f;
                            var lsize = srL.Size;
                            var hpL = local.GetComponent<Health>();
                            string lwhy = "";
                            bool lok = true;

                            var mm = dd.ServerDebugSpawnLair(0, lc, lsize) as MotherMarrowBrain;
                            if (mm != null)
                            {
                                for (float t = 0f; t < 3f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                mm.Health.ServerDamage(mm.Health.Max.Value * 0.35f, mm.transform.position + Vector3.forward, local.NetworkObjectId);
                                for (float t = 0f; t < 2.5f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                bool cocoon = mm.CurrentStance == BossBrain.Stance.Invulnerable, bar = BossBrain.Active == mm, threads = mm.ThreadsLive == 2;
                                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                                    if (!(e is BossBrain) && !e.IsDead && Vector3.Distance(e.transform.position, lc) < 14f) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
                                for (float t = 0f; t < 3f && mm.CurrentStance != BossBrain.Stance.Normal; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                bool unwound = mm.CurrentStance == BossBrain.Stance.Normal, cut = mm.ThreadsLive == 0;
                                for (float t = 0f; t < 1.5f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                int mc0 = mm.ComboStrings;
                                for (float t = 0f; t < 8f && mm.ComboStrings == mc0; t += 0.25f) { mm.ServerDebugCombo(0); hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                bool needled = mm.ComboStrings > mc0, fanned = mm.ServerDebugFan() && mm.NeedleFans > 0;
                                Log("mother marrow threads", "cocoon " + cocoon + ", threads " + threads + ", unwound " + unwound + ", cut " + cut + ", combo " + needled + ", fan " + fanned, cocoon && threads && unwound && cut && needled && fanned);
                                mm.Health.ServerDamage(BossBrain.KillDamage, mm.transform.position, local.NetworkObjectId);
                                yield return new WaitForSeconds(1f);
                                bool barBack = BossBrain.Active != mm;
                                lwhy += "marrow cocoon " + cocoon + " bar " + bar + " back " + barBack;
                                lok &= cocoon && bar && barBack;
                            }
                            else { lok = false; lwhy += "no marrow"; }
                            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (!(e is BossBrain) && e.IsSpawned && Vector3.Distance(e.transform.position, lc) < 14f) e.NetworkObject.Despawn();

                            var lf = dd.ServerDebugSpawnLair(1, lc, lsize) as LanternFisherBrain;
                            if (lf != null)
                            {
                                for (float t = 0f; t < 3f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                bool sunk = lf.Submerged.Value;
                                float fhp0 = lf.Health.Current.Value;
                                lf.Health.ServerDamage(300f, lf.LurePos.Value, local.NetworkObjectId);
                                bool immune = lf.Health.Current.Value >= fhp0 - 0.5f;
                                for (int k = 0; k < 2 && lf.Submerged.Value; k++) { yield return new WaitForSeconds(0.2f); lf.Health.ServerDamage(50f, lf.LurePos.Value, local.NetworkObjectId); }
                                int strikes = lf.LureStrikes;
                                for (float t = 0f; t < 1.5f && lf.Submerged.Value; t += 0.1f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                                Log("lantern fisher flushed", "strikes " + strikes + ", submerged " + lf.Submerged.Value + ", flushed " + lf.LuresFlushed + ", breaches " + lf.BreachLunges,
                                    strikes >= 3 && !lf.Submerged.Value && lf.LuresFlushed >= 1 && lf.BreachLunges >= 1);
                                for (float t = 0f; t < 10f && lf.LoopsDone == 0; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                lwhy += ", fisher sunk " + sunk + " immune " + immune + " surfaced " + (lf.LoopsDone > 0);
                                lok &= sunk && immune && lf.LoopsDone > 0;
                                lf.ServerStun(3f);
                                lf.Health.ServerSetFraction(0.24f);
                                for (float t = 0f; t < 15f && !(lf.Form.Value == 1 && lf.Submerged.Value && lf.LuresLive == 2); t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                Log("lantern fisher lights out", "form " + lf.Form.Value + ", submerged " + lf.Submerged.Value + ", lures " + lf.LuresLive, lf.Form.Value == 1 && lf.Submerged.Value && lf.LuresLive == 2);
                                lf.Health.ServerDamage(BossBrain.KillDamage, lf.transform.position, local.NetworkObjectId);
                                yield return new WaitForSeconds(0.6f);
                            }
                            else { lok = false; lwhy += ", no fisher"; }

                            var tc = dd.ServerDebugSpawnLair(2, lc, lsize) as TwiceCrownedBrain;
                            if (tc != null)
                            {
                                for (float t = 0f; t < 3f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                TwiceCrownedBrain shadow = null;
                                for (float t3 = 0f; t3 < 4f && shadow == null; t3 += 0.25f)
                                {
                                    foreach (var t2 in FindObjectsByType<TwiceCrownedBrain>(FindObjectsSortMode.None)) if (t2.Role.Value == 1 && t2.IsSpawned) shadow = t2;
                                    if (shadow == null) yield return new WaitForSeconds(0.25f);
                                }
                                string tlist = "";
                                foreach (var t4 in FindObjectsByType<TwiceCrownedBrain>(FindObjectsSortMode.None)) tlist += " [" + t4.Role.Value + (t4.IsSpawned ? "" : " unspawned") + (t4.IsDead ? " dead" : "") + "]";
                                lwhy += ", twins seen" + tlist + " echoes " + tc.EchoCount;
                                bool hadShadow = shadow != null;
                                float thp0 = tc.Health.Current.Value;
                                bool bareShadow = false;
                                if (shadow != null && !shadow.Crowned.Value)
                                {
                                    shadow.Health.ServerDamage(250f, shadow.transform.position + Vector3.forward, local.NetworkObjectId);
                                    bareShadow = tc.Health.Current.Value >= thp0 - 0.5f;
                                }

                                dd.ServerDebugPylon(tc.transform.position + Vector3.right * 4f);
                                yield return new WaitForSeconds(0.3f);
                                tc.Health.ServerDamage(tc.Health.Max.Value * 0.1f, tc.transform.position + tc.transform.forward, local.NetworkObjectId);
                                float tcHurt = tc.Health.Current.Value;
                                bool fed = false;
                                for (float t = 0f; t < 2f; t += 0.25f) { hpL.ServerSetFraction(1f); foreach (var py in Breakable.Pylons) fed |= py != null && py.Feeding.Value; yield return new WaitForSeconds(0.25f); }
                                bool unhealed = !fed && tc.Health.Current.Value <= tcHurt + 0.5f;
                                foreach (var py in Breakable.Pylons.ToArray()) if (py != null && py.IsSpawned) py.NetworkObject.Despawn();
                                lwhy += ", pylon fed keeper " + fed + " hp " + tcHurt.ToString("F0") + "->" + tc.Health.Current.Value.ToString("F0");
                                lok &= unhealed;
                                for (float t = 0f; t < 9f && tc.Passes == 0; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                int rings0 = tc.RingsFired, cues0 = tc.CrownCues, passes0 = tc.Passes;
                                tc.ServerDebugPass();
                                yield return new WaitForSeconds(0.3f);
                                bool cued = tc.CrownCues > cues0 && tc.Passes == passes0;
                                for (float t = 0f; t < 2f && tc.RingsFired == rings0; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                bool ringed = tc.RingsFired > rings0 && Mathf.Approximately(tc.LastGapWidth, TwiceCrownedBrain.CoronationGap);
                                lwhy += ", crown cued " + cued + " ring " + ringed;
                                lok &= cued && ringed;
                                tc.Health.ServerDamage(BossBrain.KillDamage, tc.transform.position, local.NetworkObjectId);
                                yield return new WaitForSeconds(1f);
                                bool shadowGone = shadow == null || !shadow.IsSpawned;
                                lwhy += ", twins shadow " + hadShadow + " bare-immune " + bareShadow + " passes " + tc.Passes + " shadow gone " + shadowGone;
                                lok &= hadShadow && bareShadow && tc.Passes > 0 && shadowGone;
                            }
                            else { lok = false; lwhy += ", no twins"; }

                            var one = dd.ServerDebugSpawnLair(2, lc, lsize) as TwiceCrownedBrain;
                            if (one != null)
                            {
                                for (float t = 0f; t < 3f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                one.Health.ServerSetFraction(0.65f);
                                for (float t = 0f; t < 2f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                one.Health.ServerSetFraction(0.32f);
                                for (float t = 0f; t < 8f && one.Form.Value != 1; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                for (float t = 0f; t < 3f && one.Immune; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                bool shadowLeft = false;
                                foreach (var t2 in FindObjectsByType<TwiceCrownedBrain>(FindObjectsSortMode.None)) shadowLeft |= t2 != one && t2.Role.Value == 1 && t2.IsSpawned;
                                float ohp = one.Health.Current.Value;
                                one.Health.ServerDamage(one.Health.Max.Value * 0.03f, one.transform.position + one.transform.forward, local.NetworkObjectId);
                                bool bleeds = one.Health.Current.Value < ohp - 0.5f;
                                Log("twice-crowned as one", "form " + one.Form.Value + ", shadow left " + shadowLeft + ", echoes " + one.EchoCount + ", crowned " + one.Crowned.Value + ", bleeds " + bleeds,
                                    !shadowLeft && one.EchoCount == 0 && one.Form.Value == 1 && one.Crowned.Value && bleeds);
                                one.Health.ServerDamage(BossBrain.KillDamage, one.transform.position, local.NetworkObjectId);
                                yield return new WaitForSeconds(1f);
                            }
                            else Log("twice-crowned as one", "no keeper", false);

                            LairBrain.EchoHits.Clear();
                            var mn = dd.ServerDebugSpawnLair(3, lc, lsize) as MirrorNunBrain;
                            if (mn != null)
                            {
                                for (float t = 0f; t < 3f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                var glass = new System.Collections.Generic.List<MirrorNunBrain>();
                                foreach (var m2 in FindObjectsByType<MirrorNunBrain>(FindObjectsSortMode.None)) if (m2.Role.Value == 2 && m2.IsSpawned) glass.Add(m2);
                                int copies = glass.Count, bt0 = mn.BacklashTells;
                                if (glass.Count > 0) glass[0].Health.ServerDamage(50f, glass[0].transform.position + Vector3.forward, local.NetworkObjectId);
                                bool tellFirst = mn.BacklashTells == bt0 + 1;
                                yield return new WaitForSeconds(0.5f);
                                lwhy += ", nun copies " + copies + " shattered " + mn.Shattered + " tell first " + tellFirst + " by [" + string.Join("; ", LairBrain.EchoHits) + "]";
                                lok &= copies >= 3 && mn.Shattered == 1 && tellFirst;
                                bool prayed = mn.ServerDebugPenance();
                                for (float t = 0f; t < 2f && !(mn.CurrentStage == MirrorNunBrain.Stage.Penance && mn.StageSettled); t += 0.1f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                                int nw0 = mn.WallsFired;
                                float nh0 = mn.Health.Current.Value;
                                mn.Health.ServerDamage(40f, mn.transform.position + mn.transform.forward * 2f, local.NetworkObjectId);
                                bool open = mn.Health.Current.Value < nh0 && !mn.Immune;
                                for (float t = 0f; t < 4f; t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                int paneWalls = mn.WallsFired - nw0;
                                mn.Health.ServerSetFraction(0.24f);
                                for (float t = 0f; t < 10f && !(mn.Form.Value == MirrorNunBrain.ShatteredForm && mn.CurrentStage == MirrorNunBrain.Stage.Penance && mn.StageSettled); t += 0.25f) { hpL.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                                bool broken = mn.Form.Value == MirrorNunBrain.ShatteredForm && mn.CurrentStage == MirrorNunBrain.Stage.Penance && mn.EchoCount == 0 && mn.ShardOrbits >= 1;
                                Log("mirror nun shattered", "backlash told first " + tellFirst + ", penance " + prayed + " open " + open + ", walls " + paneWalls + ", form " + mn.Form.Value + " stage " + mn.CurrentStage + " echoes " + mn.EchoCount + " shard orbits " + mn.ShardOrbits,
                                    tellFirst && prayed && open && paneWalls >= 2 && broken);
                                mn.Health.ServerDamage(BossBrain.KillDamage, mn.transform.position, local.NetworkObjectId);
                                yield return new WaitForSeconds(1f);
                            }
                            else { lok = false; lwhy += ", no nun"; }
                            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                                if ((!(e is BossBrain) || e is LairBrain) && e.IsSpawned && Vector3.Distance(e.transform.position, lc) < 16f) e.NetworkObject.Despawn();
                            hpL.ServerSetFraction(1f);
                            Log("lair keepers", lwhy, lok);
                        }

                        {
                            var srE = DungeonDirector.Layout.StartRoom;
                            var axisE = srE.Size.x >= srE.Size.y ? Vector3.right : Vector3.forward;
                            var standE = srE.Center - axisE * 3f;
                            if (UnityEngine.AI.NavMesh.SamplePosition(standE, out var seH, 2f, UnityEngine.AI.NavMesh.AllAreas)) standE = seH.position;
                            local.GetComponent<FirstPersonMotor>().Teleport(standE + Vector3.up * 0.1f, Quaternion.LookRotation(axisE));
                            yield return new WaitForSeconds(0.3f);

                            var eyeAt = local.transform.position + local.transform.forward * 7f;
                            for (int ed = 0; ed < 8; ed++)
                            {
                                var cand = local.transform.position + Quaternion.Euler(0f, ed * 45f, 0f) * local.transform.forward * 7f;
                                if (!UnityEngine.AI.NavMesh.SamplePosition(cand, out var eh, 1f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                                bool blocked = false;

                                var eyeFrom = eh.position + Vector3.up * 1.75f;
                                var toBody = local.GetComponent<Health>().Center - eyeFrom;
                                foreach (var hit in Physics.RaycastAll(eyeFrom, toBody, toBody.magnitude + 1f, ~0, QueryTriggerInteraction.Ignore))
                                    if (hit.collider.GetComponentInParent<Health>() == null) { blocked = true; break; }
                                if (!blocked) { eyeAt = eh.position; break; }
                            }
                            var eyeB = dd.ServerDebugSpawn("eye", eyeAt, false) as AbyssEyeBrain;
                            if (eyeB != null)
                            {
                                yield return new WaitForSeconds(0.3f);
                                var hp9 = local.GetComponent<Health>();
                                hp9.ServerSetFraction(1f);

                                eyeB.ServerDebugPlace(eyeAt);
                                eyeB.ServerLockOn(hp9);

                                var standAt = local.transform.position;
                                var standRot = local.transform.rotation;
                                var standMotor = local.GetComponent<FirstPersonMotor>();
                                for (float t = 0f; t < 2.5f && eyeB.BeamsFired == 0; t += 0.1f)
                                {
                                    hp9.ServerSetFraction(1f);
                                    eyeB.ServerDebugPlace(eyeAt);
                                    if (Vector3.Distance(local.transform.position, standAt) > 0.3f) standMotor.Teleport(standAt, standRot);
                                    yield return new WaitForSeconds(0.1f);
                                }
                                float onLine = eyeB.LastBeamDealt;
                                string eyeWhy = "shield " + hp9.Shield.Value.ToString("F0") + ", dist " + Vector3.Distance(eyeB.transform.position, local.transform.position).ToString("F1") + ", dy " + (eyeB.transform.position.y - local.transform.position.y).ToString("F1") + ", targetable " + local.GetComponent<PlayerLife>().Targetable + ", beam " + eyeB.LastBeamLength.ToString("F1") + " m stopped by " + AbyssEyeBrain.LastBlocker;
                                Log("abyssal eye", "beams " + eyeB.BeamsFired + ", dealt on the line " + onLine.ToString("F0") + " (" + eyeWhy + ")", eyeB.BeamsFired >= 1 && onLine > 0f);
                                if (eyeB.IsSpawned) eyeB.NetworkObject.Despawn();
                            }
                            else Log("abyssal eye", "no prefab", false);
                        }
                        Log("tallyman clock", "arrives after " + dd.TallyArriveSeconds.ToString("F0") + " s for " + DungeonDirector.Layout.Rooms.Count + " rooms, bell at " + dd.TallyWarnSeconds.ToString("F0"),

                            Mathf.Approximately(dd.TallyArriveSeconds, DungeonDirector.TallyBaseSeconds + DungeonDirector.TallyPerRoom * DungeonDirector.Layout.Rooms.Count)
                            || Mathf.Approximately(dd.TallyArriveSeconds, DungeonDirector.TallyBaseSeconds + DungeonDirector.TallyPerRoom * DungeonDirector.Layout.Rooms.Count + DungeonDirector.TallyLedgerDelay));

                        var tally = dd.ServerDebugTally(local.transform.position + local.transform.forward * 7f, stay: true);
                        if (tally != null)
                        {
                            float startD = Vector3.Distance(tally.Pos.Value, local.transform.position);
                            for (float t = 0f; t < 5f && tally.DamageDealt <= 0f; t += 0.2f) { local.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                            float endD = Vector3.Distance(tally.Pos.Value, local.transform.position);
                            Log("tallyman", "closed " + startD.ToString("F1") + " -> " + endD.ToString("F1") + " m, drained " + tally.DamageDealt.ToString("F0") + ", speed " + tally.Speed.ToString("F1"), endD < startD && tally.DamageDealt > 0f);

                            tally.ServerRepel(1.5f);
                            var heldAt = tally.Pos.Value;
                            yield return new WaitForSeconds(1f);
                            Log("tallyman repelled", "repelled " + tally.Repelled + ", moved " + Vector3.Distance(heldAt, tally.Pos.Value).ToString("F2") + " m", Vector3.Distance(heldAt, tally.Pos.Value) < 0.05f);
                            dd.ServerDebugDismissTally();
                            for (float t = 0f; t < 4f && World.Tallyman.Active != null; t += 0.2f) { local.GetComponent<Health>().ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                            Log("tallyman leaves", "gone " + (World.Tallyman.Active == null), World.Tallyman.Active == null);
                        }
                        else Log("tallyman", "no prefab", false);
                        local.GetComponent<Health>().ServerSetFraction(1f);
                    }
                    int roomTraps = FindObjectsByType<SpikeTrap>(FindObjectsSortMode.None).Count(t => layout.RoomAt(t.transform.position, 0f) != null);
                    Log("room traps", roomTraps + " spike traps inside rooms on this floor", true);

                    var plate = FindObjectsByType<SpikeTrap>(FindObjectsSortMode.None).FirstOrDefault();

                    if (plate == null)
                    {
                        var spot = layout.PlayerSpawnFor(local.OwnerClientId) + local.transform.forward * 6f;
                        if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var onMesh, 3f, UnityEngine.AI.NavMesh.AllAreas)) spot = onMesh.position;
                        plate = World.DungeonDirector.Instance.ServerDebugSpawnPlate(spot);
                        yield return new WaitForSeconds(0.3f);
                    }
                    if (plate != null)
                    {
                        var ph = local.GetComponent<Health>();
                        var pdeb = local.GetComponent<PlayerDebuffs>();
                        pdeb.ServerResetGrace();
                        local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                        ph.Shield.Value = 0f;
                        ph.ServerSetFraction(1f);
                        yield return new WaitForSeconds(SpikeTrap.Rearm + 0.2f);

                        pdeb.ServerCleanse();
                        ph.Shield.Value = 0f;
                        pdeb.ServerResetGrace();

                        pdeb.WardUntil.Value = 0;
                        var pflasks = local.GetComponent<Flasks>();
                        if (pflasks != null) pflasks.IronbarkUntil.Value = 0;
                        local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                        float before = ph.Current.Value;

                        var bedMotor = local.GetComponent<FirstPersonMotor>();
                        bedMotor.Teleport(plate.transform.position + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(SpikeTrap.Delay + 0.3f);
                        bool bedQuiet = before - ph.Current.Value <= 0f;
                        bedMotor.Teleport(plate.PlateCenter(0) + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.1f);
                        bedMotor.Teleport(plate.transform.position + Vector3.up * 0.1f, local.transform.rotation);

                        float took = 0f;
                        for (float t = 0f; t < SpikeTrap.Delay + SpikeTrap.UpSeconds + SpikeTrap.Rearm + 0.6f && took <= 0f; t += 0.05f)
                        {
                            yield return new WaitForSeconds(0.05f);
                            took = before - ph.Current.Value;
                            if (took <= 0f && t > SpikeTrap.Delay + SpikeTrap.UpSeconds + 0.2f && t < SpikeTrap.Delay + SpikeTrap.UpSeconds + 0.3f)
                            {
                                bedMotor.Teleport(plate.PlateCenter(1) + Vector3.up * 0.1f, local.transform.rotation);
                                yield return new WaitForSeconds(0.1f);
                                bedMotor.Teleport(plate.transform.position + Vector3.up * 0.1f, local.transform.rotation);
                            }
                        }
                        yield return null;
                        bool pinned = pdeb.Rooted;
                        Log("spike plate", "bed quiet untrod " + bedQuiet + ", took " + took.ToString("F0") + " of " + ph.Max.Value.ToString("F0") + " (hidden " + plate.Hidden.Value + "), pinned " + pinned + (pinned ? "" : " (warded " + pdeb.Warded + ", downed " + local.GetComponent<PlayerLife>().Downed.Value + ")") + (!bedQuiet ? ", bed hit by " + ph.LastHitFrom : "") + (took <= 0f ? ", zeroed by " + ph.LastZeroedBy + " now " + Time.time.ToString("F1") : ""), bedQuiet && took >= ph.Max.Value * 0.2f && took <= ph.Max.Value * 0.4f && pinned);
                        local.GetComponent<FirstPersonMotor>().Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                        ph.ServerSetFraction(1f);
                        yield return new WaitForSeconds(SpikeTrap.ImpaleSeconds);

                        {
                            var dd = World.DungeonDirector.Instance;

                            var er = layout.Rooms.Where(r => r.Kind == RoomKind.Combat).OrderByDescending(r => Vector3.Distance(r.Center, local.transform.position)).FirstOrDefault();
                            if (er != null)
                            {
                                var pack = dd.ServerSpawnPackList(er.Center + new Vector3(er.Size.x / 2f - 2f, 0f, 0f), 6, false);
                                yield return null;
                                bool allWays = pack.Count == 6 && pack.All(b => b.Entrance.Value != 0);
                                bool held = pack.All(b => b.Entering);
                                string ways = string.Join(",", pack.Select(b => ((EnemyBrain.EntranceKind)b.Entrance.Value).ToString()));

                                var ph0 = pack.Count > 0 ? pack[0].GetComponent<Health>() : null;
                                float tellHp0 = ph0 != null ? ph0.Current.Value : 0f;
                                if (ph0 != null) ph0.ServerDamage(10f, ph0.transform.position + Vector3.forward, local.NetworkObjectId);
                                bool tellSafe = ph0 != null && Mathf.Approximately(ph0.Current.Value, tellHp0);
                                yield return new WaitForSeconds(EnemyBrain.EntranceTell + 0.15f);
                                float emHp0 = ph0 != null ? ph0.Current.Value : 0f;
                                if (ph0 != null && pack[0].Entering) ph0.ServerDamage(10f, ph0.transform.position + Vector3.forward, local.NetworkObjectId);
                                float emerging = ph0 != null ? emHp0 - ph0.Current.Value : 0f;
                                yield return new WaitForSeconds(EnemyBrain.EntranceSeconds(EnemyBrain.EntranceKind.Wall) + 0.3f);
                                bool through = pack.All(b => b == null || !b.Entering);
                                Log("spawn telegraph", "a hit in the tell does nothing " + tellSafe + ", a hit as it climbs out takes " + emerging.ToString("F1") + " (of a 10 hit before armour)", tellSafe && emerging > 0f);
                                foreach (var b in pack) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                                Log("enemy entrances", "6 raised, ways " + ways + ", all had one " + allWays + ", held while coming in " + held + ", through after " + through, allWays && held && through);

                                int enemiesBefore = EnemyBrain.All.Count;
                                int made = dd.ServerErupt(er);
                                yield return null;
                                var swarm = EnemyBrain.All.Skip(enemiesBefore).Where(b => b != null).ToList();
                                bool lesser = swarm.Count(b => b.Lesser.Value) >= made - World.DungeonDirector.EruptHeavies(layout.Depth);
                                bool fromWalls = swarm.All(b => b.Entrance.Value == (byte)EnemyBrain.EntranceKind.Wall);
                                bool insideRoom = swarm.All(b => er.Contains(b.transform.position, 0.5f));
                                bool deeper = World.DungeonDirector.EruptChance(6) > World.DungeonDirector.EruptChance(0) && World.DungeonDirector.EruptCount(6, 1) > World.DungeonDirector.EruptCount(0, 1);
                                foreach (var b in swarm) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                                Log("room eruption", made + " out of the walls (" + World.DungeonDirector.EruptCount(layout.Depth, 1) + " a swarm here), lesser " + lesser + ", from walls " + fromWalls + ", in the room " + insideRoom + ", worse deeper " + deeper,
                                    made >= 5 && lesser && fromWalls && insideRoom && deeper);
                            }

                            var dAt = local.transform.position + local.transform.forward * 1.2f;
                            var draught = dd.ServerDebugDraught(dAt);
                            yield return new WaitForSeconds(0.2f);
                            if (draught != null)
                            {
                                var dp = local.GetComponent<PlayerProgress>();
                                var stat = draught.Kind;
                                float v0 = dp.Value(stat);
                                draught.UseRpc(local.NetworkObject);
                                yield return new WaitForSeconds(0.2f);
                                float v1 = dp.Value(stat);
                                draught.UseRpc(local.NetworkObject);
                                yield return new WaitForSeconds(0.2f);
                                float v2 = dp.Value(stat);
                                dp.ServerAddBonus(stat, -StatDraught.Amount(stat));
                                Log("stat draught", StatDraught.DraughtName(stat) + ": " + stat + " " + v0 + " -> " + v1 + " (+" + StatDraught.Amount(stat) + "), again " + v2 + ", empty " + draught.Drunk.Value,
                                    Mathf.Approximately(v1 - v0, StatDraught.Amount(stat)) && Mathf.Approximately(v2, v1) && draught.Drunk.Value);
                                draught.NetworkObject.Despawn();
                            }
                            else Log("stat draught", "no prefab", false);

                            var mechProg = local.GetComponent<PlayerProgress>();
                            {
                                var mechanicFeatures = new[] { RoomFeature.PilloryYard, RoomFeature.CollapsedMine, RoomFeature.OssuaryMaze, RoomFeature.BloodwellAltar, RoomFeature.ClockworkHall, RoomFeature.FloodgateLock, RoomFeature.GibbetCages, RoomFeature.AlchemistWorkshop, RoomFeature.GhoulKennel, RoomFeature.PressureVault, RoomFeature.OssuaryLift, RoomFeature.WardingBell, RoomFeature.ScryingPool };
                                bool rooms = true, quiet = true, mazeOk = true, beams = true;
                                foreach (var ft in mechanicFeatures)
                                {
                                    DungeonLayout.ForcedMechanicRoom = ft;
                                    int seen = 0;
                                    for (int sd = 1; sd <= 30 && seen == 0; sd++)
                                    {
                                        var gl = DungeonLayout.Generate(sd * 7919, 2 + sd % 6);
                                        foreach (var r in gl.Rooms)
                                        {
                                            if (r.Feature != ft) continue;
                                            seen++;
                                            if (r.FeatureSpots.Count == 0 || r.Kind != RoomKind.Side) rooms = false;
                                            if (ft != RoomFeature.CollapsedMine && r.EnemySpawns.Count > 0) quiet = false;
                                            if (ft == RoomFeature.CollapsedMine && gl.Deadfalls.Count(d => r.Contains(d.At, 0.5f)) < 2) beams = false;
                                            if (ft == RoomFeature.OssuaryMaze)
                                            {
                                                var maze = OssuaryMaze.Of(r);
                                                mazeOk = maze.Solution.Count >= 3 && maze.Solution[0] == maze.Start && maze.Solution[maze.Solution.Count - 1] == maze.Heart && (r.FeatureSpots[0] - maze.HeartAt).sqrMagnitude < 0.01f;
                                            }
                                        }
                                    }
                                    if (seen == 0) rooms = false;
                                }
                                DungeonLayout.ForcedMechanicRoom = RoomFeature.None;
                                Log("mechanic rooms", "pillory, mine, maze, bloodwell, clockwork, floodgate, gibbets, workshop, kennel, lift, bell and pool build on forced seeds: " + rooms + ", no stray foes " + quiet + ", mine beams " + beams + ", maze solvable " + mazeOk, rooms && quiet && beams && mazeOk);
                            }

                            {
                                var cf = local.transform.forward;
                                var pAt = local.transform.position + cf * 7f;
                                var stocks = dd.ServerDebugShrine(SideShrine.Kind.Pillory, pAt - cf * 2f);
                                var held = dd.ServerDebugCaptives(9999, pAt + cf * 2f, pAt);
                                yield return new WaitForSeconds(0.3f);
                                int stunned = held.Count(b => b != null && b.IsStunned);
                                stocks.ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(1.7f);
                                bool freed = held.Count > 1 && (held[1] == null || !held[1].IsSpawned);
                                int loose = held.Count(b => b != null && b.IsSpawned && !b.IsDead && !b.IsStunned);
                                Log("pillory yard", held.Count + " held, " + stunned + " stunned, prisoner freed " + freed + ", " + loose + " broke loose", held.Count == 3 && stunned == 3 && freed && loose == 2 && dd.CaptiveCount(9999) == 0);
                                foreach (var b in held) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                                if (stocks != null && stocks.IsSpawned) stocks.NetworkObject.Despawn();
                            }

                            {
                                var cf = local.transform.forward;
                                var from = local.transform.position + cf * 8f;
                                var to = from + cf * 10f;
                                var cartShrine = dd.ServerDebugShrine(SideShrine.Kind.OreCart, from);
                                cartShrine.RollEnd.Value = to;
                                var cartFoe = dd.ServerDebugSpawn("skeleton", from + cf * 5f, false, true);
                                yield return new WaitForSeconds(0.3f);
                                float foeBefore = cartFoe != null ? cartFoe.GetComponent<Health>().Current.Value : 0f;
                                cartShrine.ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(SideShrine.RollSeconds + 0.6f);
                                bool crushed = cartFoe != null && (!cartFoe.GetComponent<Health>().IsAlive || cartFoe.GetComponent<Health>().Current.Value < foeBefore);
                                bool rolled = cartShrine.RollStart.Value >= 0;
                                Log("ore cart crush", "the cart rolled " + rolled + " and crushed the cartFoe in its path " + crushed, rolled && crushed);
                                if (cartFoe != null && cartFoe.IsSpawned) cartFoe.NetworkObject.Despawn();
                                cartShrine.NetworkObject.Despawn();
                            }

                            {
                                var well = dd.ServerDebugShrine(SideShrine.Kind.Bloodwell, local.transform.position + local.transform.forward * 1.5f, (int)Deepbound.Core.StatType.ATT);
                                var wh = local.GetComponent<Health>();
                                yield return new WaitForSeconds(0.2f);
                                float hp0 = wh.Current.Value, att0 = mechProg.Value(Deepbound.Core.StatType.ATT);
                                well.ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(0.2f);
                                float hp1 = wh.Current.Value, att1 = mechProg.Value(Deepbound.Core.StatType.ATT);
                                well.ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(0.2f);
                                float att2 = mechProg.Value(Deepbound.Core.StatType.ATT);
                                mechProg.ServerAddBonus(Deepbound.Core.StatType.ATT, -SideShrine.BloodAmount(Deepbound.Core.StatType.ATT));
                                wh.ServerHeal(wh.Max.Value);
                                Log("bloodwell altar", "health " + hp0 + " -> " + hp1 + ", ATT " + att0 + " -> " + att1 + ", second offer " + att2, hp1 < hp0 && Mathf.Approximately(att1 - att0, SideShrine.BloodAmount(Deepbound.Core.StatType.ATT)) && Mathf.Approximately(att2, att1) && well.Coins.Value == 1);
                                well.NetworkObject.Despawn();
                            }

                            {
                                double at = 0;
                                for (double x = 0; x < 6; x += 0.05) if (ClockworkHall.Sweeping(1, x)) { at = x; break; }
                                var arm = ClockworkHall.Arm(ClockworkHall.Angle(1, at));
                                bool onArm = ClockworkHall.Hits(Vector3.zero, 1, at, arm * 1.5f + Vector3.up);
                                bool offArm = !ClockworkHall.Hits(Vector3.zero, 1, at, Vector3.Cross(arm, Vector3.up) * 1.5f + Vector3.up) && !ClockworkHall.Hits(Vector3.zero, 1, at, arm * (ClockworkHall.Reach + 1.5f) + Vector3.up);
                                int sweeping = 0;
                                for (int i = 0; i < 1000; i++) if (ClockworkHall.Sweeping(2, i * ClockworkHall.Period * 4f / 1000f)) sweeping++;
                                float share = sweeping / 1000f;
                                Log("clockwork blades", "arm hits " + onArm + ", beside and beyond it safe " + offArm + ", sweeping " + Mathf.RoundToInt(share * 100f) + "% of the beat", onArm && offArm && share > 0.2f && share < 0.4f);
                            }

                            {
                                var wf = local.transform.forward;
                                var wr = local.transform.right;
                                var wh = local.GetComponent<Health>();
                                var wbase = local.transform.position + wf * 9f;
                                var valve = dd.SpawnFloodgate(9990, local.transform.position + wf * 1.5f, wbase, new System.Collections.Generic.List<Vector3> { wbase + wr * 3f, wbase - wr * 3f, wbase + wf * 3f });
                                yield return new WaitForSeconds(0.3f);
                                valve.ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(1f);
                                bool channelling = valve.ChannelStart.Value >= 0 && valve.DrainFraction > 0f && valve.DrainFraction < 1f;
                                wh.Unavoidable().ServerDamage(3f, local.transform.position);
                                yield return new WaitForSeconds(0.3f);
                                bool interrupted = valve.ChannelStart.Value < 0 && !valve.Spent.Value;
                                int chestsBefore = Interactable.All.Count(i => i is Chest);
                                valve.ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(SideShrine.ValveSeconds + 0.7f);
                                int drowned = dd.LastDrowned.Count(b => b != null && b.IsSpawned);
                                bool chestShown = Interactable.All.Count(i => i is Chest) == chestsBefore + 1;
                                Log("floodgate drain", "channel runs " + channelling + ", a hit breaks it " + interrupted + ", drained " + valve.Spent.Value + ", chest revealed " + chestShown + ", " + drowned + " drowned woke",
                                    channelling && interrupted && valve.Spent.Value && chestShown && drowned >= DungeonDirector.SiltMin && drowned <= 3);
                                foreach (var b in dd.LastDrowned) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                                foreach (var spawnedChest in Interactable.All.Where(x => x is Chest && Vector3.Distance(x.transform.position, wbase) < 6f).ToList()) spawnedChest.NetworkObject.Despawn();
                                wh.ServerHeal(wh.Max.Value);
                                valve.NetworkObject.Despawn();
                            }

                            {
                                var gf = local.transform.forward;
                                var gr = local.transform.right;
                                var gbase = local.transform.position + gf * 8f;
                                var chains = new System.Collections.Generic.List<Breakable>();
                                for (int i = 0; i < 3; i++) chains.Add(dd.ServerSpawnGibbet(gbase + gr * (i - 1) * 3.4f, i, i));
                                yield return new WaitForSeconds(0.3f);
                                bool heights = Breakable.GibbetBottom(0) < Breakable.GibbetBottom(1) && Breakable.GibbetBottom(1) < Breakable.GibbetBottom(2) && Breakable.GibbetBottom(2) + Breakable.GibbetCageHeight < Breakable.GibbetCeiling;
                                int dropsBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                                int foesBefore = EnemyBrain.All.Count;
                                chains[0].GetComponent<Health>().ServerDamage(5f, gbase);
                                yield return new WaitForSeconds(Breakable.GibbetFall(0) + 0.4f);
                                bool lootFell = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length > dropsBefore;
                                bool onlyOne = EnemyBrain.All.Count == foesBefore && chains[1].GetComponent<Health>().IsAlive;
                                chains[1].GetComponent<Health>().ServerDamage(5f, gbase);
                                yield return new WaitForSeconds(Breakable.GibbetFall(1) + 0.3f);
                                var prisoner = EnemyBrain.All.Skip(foesBefore).FirstOrDefault(b => b != null);
                                bool caged = prisoner != null && prisoner.IsStunned;
                                int thanksBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                                yield return new WaitForSeconds(DungeonDirector.PrisonerThanks + 0.5f);
                                bool thanked = (prisoner == null || !prisoner.IsSpawned) && FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length > thanksBefore;
                                int mimicsBefore = EnemyBrain.All.Count(b => b is MimicBrain);
                                chains[2].GetComponent<Health>().ServerDamage(5f, gbase);
                                yield return new WaitForSeconds(Breakable.GibbetFall(2) + 0.4f);
                                var mimics = EnemyBrain.All.Where(b => b is MimicBrain).ToList();
                                bool ambush = mimics.Count == mimicsBefore + 1;
                                Log("gibbet cage drop", "heights distinct " + heights + ", loot cage dropped " + lootFell + " alone " + onlyOne + ", prisoner held " + caged + " and thanked " + thanked + ", mimic ambush " + ambush,
                                    heights && lootFell && onlyOne && caged && thanked && ambush);
                                foreach (var b in mimics) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                                foreach (var c in chains) if (c != null && c.IsSpawned) c.NetworkObject.Despawn();
                                local.GetComponent<Health>().ServerHeal(local.GetComponent<Health>().Max.Value);
                            }

                            {
                                var af = local.transform.forward;
                                var ar = local.transform.right;
                                var abase = local.transform.position + af * 9f;
                                dd.SpawnWorkshop(9991, abase, abase - ar * 3.4f, abase + ar * 3.4f);
                                dd.SpawnWorkshop(9992, abase + af * 6f, abase + af * 6f - ar * 3.4f, abase + af * 6f + ar * 3.4f);
                                yield return new WaitForSeconds(0.3f);
                                var vatsOf = new System.Func<int, System.Collections.Generic.List<SideShrine>>(g => SideShrine.All.Where(s => s != null && s.Type.Value == SideShrine.Kind.Vat && s.Group.Value == g).OrderBy(s => s.Choice.Value).ToList());
                                var bowlOf = new System.Func<int, Breakable>(g => FindObjectsByType<Breakable>(FindObjectsSortMode.None).FirstOrDefault(x => x.Type.Value == Breakable.Kind.AlchemyBowl && x.WorkGroup == g && x.IsSpawned));
                                var good = vatsOf(9991);
                                int potionsBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + local.GetComponent<Flasks>().Count(Flasks.Kind.Frost) + local.GetComponent<Flasks>().Count(Flasks.Kind.Holy);
                                good[0].ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(0.2f);
                                bool oneBrew = good[0].Coins.Value == 1 && bowlOf(9991) != null;
                                good[1].ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(0.5f);
                                int potionsAfter = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + local.GetComponent<Flasks>().Count(Flasks.Kind.Frost) + local.GetComponent<Flasks>().Count(Flasks.Kind.Holy);
                                bool rewarded = potionsAfter > potionsBefore && bowlOf(9991) == null && good.All(v => v.Spent.Value);

                                var bad = vatsOf(9992);
                                var brewFoe = dd.ServerDebugSpawn("skeleton", abase + af * 6f + af * 0.5f, false, true);
                                yield return new WaitForSeconds(0.3f);
                                float brewFoeHp = brewFoe != null ? brewFoe.GetComponent<Health>().Current.Value : 0f;
                                bad[0].ServerDebugUse(mechProg);
                                bad[0].ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(0.4f);
                                bool telegraphed = bowlOf(9992) != null && !bad[0].Spent.Value;
                                yield return new WaitForSeconds(DungeonDirector.FlameDelay + 0.5f);
                                bool exploded = bowlOf(9992) == null && bad.All(v => v.Spent.Value) && brewFoe != null && (!brewFoe.GetComponent<Health>().IsAlive || brewFoe.GetComponent<Health>().Current.Value < brewFoeHp);

                                dd.SpawnWorkshop(9993, abase - af * 6f, abase - af * 6f - ar * 3.4f, abase - af * 6f + ar * 3.4f);
                                yield return new WaitForSeconds(0.3f);
                                var hitBowl = bowlOf(9993);
                                hitBowl.GetComponent<Health>().ServerDamage(5f, abase);
                                yield return new WaitForSeconds(DungeonDirector.FlameDelay + 0.5f);
                                bool hitBoom = bowlOf(9993) == null && vatsOf(9993).All(v => v.Spent.Value);
                                Log("alchemist mix", "one brew held " + oneBrew + ", both poured reward " + rewarded + ", same vat twice telegraphs " + telegraphed + " then blasts " + exploded + ", hitting the bowl blasts " + hitBoom,
                                    oneBrew && rewarded && telegraphed && exploded && hitBoom);
                                if (brewFoe != null && brewFoe.IsSpawned) brewFoe.NetworkObject.Despawn();
                                foreach (var s in SideShrine.All.Where(s => s != null && s.Type.Value == SideShrine.Kind.Vat && s.Group.Value >= 9991 && s.Group.Value <= 9993).ToList()) s.NetworkObject.Despawn();
                            }

                            {
                                var kf = local.transform.forward;
                                var kr = local.transform.right;
                                var kbase = local.transform.position + kf * 12f;
                                var pens = new System.Collections.Generic.List<Vector3> { kbase - kr * 4f, kbase, kbase + kr * 4f };
                                var lever = dd.ServerDebugKennel(local.transform.position + kf * 1.5f, pens, kbase);
                                yield return new WaitForSeconds(0.5f);
                                var pack = dd.KennelGhouls(9998);
                                foreach (var g in pack)
                                {
                                    if (g == null) continue;
                                    var gface = kbase - g.transform.position;
                                    g.ServerDebugHold(gface, 30f);
                                    g.ServerRest(gface, RestPose.Sleep);
                                }
                                yield return new WaitForSeconds(0.3f);
                                int asleep = pack.Count(g => g != null && g.Resting.Value == RestPose.Sleep);
                                yield return new WaitForSeconds(1.2f);
                                int stillAsleep = pack.Count(g => g != null && g.IsResting);
                                pack[0].GetComponent<Health>().ServerDamage(1f, pens[0]);
                                yield return new WaitForSeconds(1.2f);
                                int awake = pack.Count(g => g != null && g.IsSpawned && !g.IsResting);
                                int dropsBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                                lever.ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(0.2f);
                                foreach (var g in pack) if (g != null && g.IsSpawned) g.GetComponent<Health>().ServerDamage(1000000f, g.transform.position);
                                yield return new WaitForSeconds(DungeonDirector.KennelBeat * 3f);
                                bool paid = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length >= dropsBefore + 6;
                                Log("ghoul kennel", asleep + " ghouls asleep, quiet keeps " + stillAsleep + ", one struck wakes " + awake + ", lever " + lever.Spent.Value + ", a cleared kennel pays " + paid,
                                    pack.Count == 3 && asleep == 3 && stillAsleep == 3 && awake == 3 && lever.Spent.Value && paid);
                                foreach (var g in pack) if (g != null && g.IsSpawned) g.NetworkObject.Despawn();
                                lever.NetworkObject.Despawn();
                            }

                            {
                                var tf = local.transform.forward;
                                var twinch = local.transform.position + tf * 1.5f;
                                var tdeck = twinch + tf * 6f;
                                var talcove = tdeck + Vector3.down * DungeonLayout.LiftDrop;
                                var crank = dd.ServerDebugLift(twinch, tdeck, talcove);
                                yield return new WaitForSeconds(0.4f);
                                crank.ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(0.4f);
                                bool turning = crank.ChannelStart.Value >= 0 && crank.CrankFraction > 0f;
                                yield return new WaitForSeconds(DungeonDirector.LiftFirstWave + 1f);
                                var liftFoes = dd.LiftFoes(9990);
                                bool arrived = liftFoes != null && liftFoes.Count > 0;
                                if (arrived) foreach (var b in liftFoes) if (b != null && b.IsSpawned) b.ServerStun(30f);
                                yield return new WaitForSeconds(SideShrine.WinchSeconds);
                                bool emptyHeld = !dd.LiftDescended(9990) && !crank.Spent.Value && crank.ChannelStart.Value < 0;
                                local.RescueRpc(tdeck + Vector3.up * 0.15f);
                                yield return new WaitForSeconds(0.3f);
                                bool dropped = dd.ServerLiftDescend(9990);
                                yield return new WaitForSeconds(0.25f);
                                bool below = local.transform.position.y < tdeck.y - DungeonLayout.LiftDrop / 2f;
                                bool loot = FindObjectsByType<Chest>(FindObjectsSortMode.None).Any(c => new Vector2(c.transform.position.x - talcove.x, c.transform.position.z - talcove.z).magnitude < 4f && c.transform.position.y < tdeck.y - 6f);
                                local.RescueRpc(twinch + Vector3.up * 0.3f);
                                yield return new WaitForSeconds(0.3f);
                                Log("ossuary lift", "crank runs " + turning + ", foes arrive at the winch " + arrived + ", an empty deck stays up " + emptyHeld + ", riders drop " + dropped + " below " + below + ", loot waits in the alcove " + loot,
                                    turning && arrived && emptyHeld && dropped && below && loot);
                                if (liftFoes != null) foreach (var b in liftFoes) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                                foreach (var s in SideShrine.All.Where(s => s != null && s.Group.Value == 9990 && (s.Type.Value == SideShrine.Kind.Winch || s.Type.Value == SideShrine.Kind.LiftDeck)).ToList()) s.NetworkObject.Despawn();
                                foreach (var c in FindObjectsByType<Chest>(FindObjectsSortMode.None).Where(c => c.transform.position.y < tdeck.y - 6f && new Vector2(c.transform.position.x - talcove.x, c.transform.position.z - talcove.z).magnitude < DungeonLayout.LiftAlcove).ToList()) c.NetworkObject.Despawn();
                                foreach (var h in FindObjectsByType<CellarHatch>(FindObjectsSortMode.None).Where(h => h.transform.position.y < tdeck.y - 6f && new Vector2(h.transform.position.x - talcove.x, h.transform.position.z - talcove.z).magnitude < DungeonLayout.LiftAlcove).ToList()) h.NetworkObject.Despawn();
                                local.GetComponent<Health>().ServerHeal(local.GetComponent<Health>().Max.Value);
                            }

                            {
                                var wf = local.transform.forward;
                                var wr = local.transform.right;
                                var bellAt = local.transform.position + wf * 8f;
                                var doorSpots = new System.Collections.Generic.List<Vector3> { bellAt - wr * 7f, bellAt + wr * 7f };
                                var bell = dd.ServerDebugWard(bellAt, bellAt + wr * 2.2f, doorSpots);
                                var sleeper = dd.ServerDebugSpawn("skeleton", bellAt + wf * 2.5f, false, true);
                                yield return new WaitForSeconds(0.4f);
                                bell.GetComponent<Health>().ServerDamage(5f, bellAt + wf * 2f);
                                yield return new WaitForSeconds(0.3f);
                                bool stunned = sleeper != null && sleeper.IsStunned;
                                bool ropeSpent = SideShrine.All.Any(s => s != null && s.Type.Value == SideShrine.Kind.WardRope && s.Group.Value == 9989 && s.Spent.Value);
                                int dropsBefore = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length;
                                yield return new WaitForSeconds(DungeonDirector.WardDelay + 0.8f);
                                var wave = dd.WardWaveFoes(9989);
                                bool answered = wave != null && wave.Count >= 2 && wave.Any(b => b != null && doorSpots.Any(d => Vector3.Distance(b.transform.position, d) < 6f));
                                yield return new WaitForSeconds(3f);
                                if (wave != null) foreach (var b in wave) if (b != null && b.IsSpawned) b.GetComponent<Health>().ServerDamage(1000000f, b.transform.position);
                                yield return new WaitForSeconds(1.2f);
                                bool paid = dd.WardPaid(9989) && FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length >= dropsBefore + 5;
                                Log("bell of warding", "a hit rings it and stuns the room " + stunned + ", rope spent " + ropeSpent + ", the doorways answer " + answered + ", a cleared wave pays " + paid,
                                    stunned && ropeSpent && answered && paid);
                                if (wave != null) foreach (var b in wave) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                                if (sleeper != null && sleeper.IsSpawned) sleeper.NetworkObject.Despawn();
                                foreach (var s in SideShrine.All.Where(s => s != null && s.Group.Value == 9989).ToList()) s.NetworkObject.Despawn();
                                if (bell != null && bell.IsSpawned) bell.NetworkObject.Despawn();
                            }

                            {
                                var sf = local.transform.forward;
                                mechProg.MapRevealed.Value = false;
                                var pool = dd.ServerDebugScry(local.transform.position + sf * 2f);
                                yield return new WaitForSeconds(0.3f);
                                pool.ServerDebugUse(mechProg);
                                yield return new WaitForSeconds(0.4f);
                                var risen = dd.ScryAmbushers(9988);
                                bool charted = mechProg.MapRevealed.Value && dd.Scried.Value;
                                bool ambush = risen != null && risen.Count >= 1 && risen[0] != null && risen[0].Elite.Value && risen[0].Entrance.Value == (byte)EnemyBrain.EntranceKind.Floor;
                                Log("scrying pool", "the floor is charted " + charted + ", an elite rises from the water " + ambush + ", the pool is spent " + pool.Spent.Value, charted && ambush && pool.Spent.Value);
                                mechProg.MapRevealed.Value = false;
                                dd.Scried.Value = false;
                                if (risen != null) foreach (var b in risen) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                                pool.NetworkObject.Despawn();
                            }

                            {
                                bool acts = World.DungeonDirector.SwarmOf(0) == World.DungeonDirector.SwarmKind.Bones && World.DungeonDirector.SwarmOf(2) == World.DungeonDirector.SwarmKind.Ghouls
                                    && World.DungeonDirector.SwarmOf(6) == World.DungeonDirector.SwarmKind.Choir && World.DungeonDirector.SwarmWarning(World.DungeonDirector.SwarmKind.Ghouls) != World.DungeonDirector.SwarmWarning(World.DungeonDirector.SwarmKind.Bones);
                                Log("swarm by act", "crypt bones, deep ghouls, the choir's rifts: " + acts, acts);

                                var br = layout.Rooms.Where(r => r.Kind == RoomKind.Combat).OrderByDescending(r => Vector3.Distance(r.Center, local.transform.position)).FirstOrDefault();
                                if (br != null)
                                {
                                    int nBefore = EnemyBrain.All.Count;
                                    int made = dd.ServerBreach(br);
                                    yield return new WaitForSeconds(0.3f);
                                    var party = EnemyBrain.All.Skip(nBefore).Where(b => b != null).ToList();
                                    bool hunting = party.Count > 0 && party.All(b => b.CurrentTarget != null);
                                    bool fromWall = party.All(b => b.Entrance.Value == (byte)EnemyBrain.EntranceKind.Wall);
                                    foreach (var b in party) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                                    Log("breach patrol", made + " out of a wall " + Vector3.Distance(br.Center, local.transform.position).ToString("F0") + " m away, hunting " + hunting + ", from the wall " + fromWall, made >= 3 && hunting && fromWall);
                                }

                                var riftAt = local.transform.position + local.transform.forward * 6f;
                                var rift = dd.ServerDebugRift(riftAt);
                                if (rift != null)
                                {
                                    int nBefore = EnemyBrain.All.Count;
                                    yield return new WaitForSeconds(2.6f + EnemyBrain.EntranceTotal(EnemyBrain.EntranceKind.Portal));
                                    int spat = rift.Made.Value;
                                    var rh = rift.GetComponent<Health>();
                                    rh.ServerDamage(1e6f, rift.transform.position + Vector3.forward, local.NetworkObjectId);
                                    yield return new WaitForSeconds(0.3f);
                                    bool closed = rift == null || !rift.IsSpawned;
                                    foreach (var b in EnemyBrain.All.Skip(nBefore).ToList()) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
                                    Log("soul rift", "spat out " + spat + ", broken and closed " + closed, spat >= 1 && closed);
                                }
                                else Log("soul rift", "no prefab", false);

                                var jp = local.GetComponent<PlayerProgress>();
                                var jt = dd.ServerDebugSpawnPlate(local.transform.position + local.transform.forward * 4f);
                                yield return null;
                                if (jt != null)
                                {
                                    byte picks0 = jp.Picks.Value;
                                    jp.Picks.Value = 0;
                                    local.GetComponent<FirstPersonMotor>().Teleport(jt.PlateCenter(0) + Vector3.up * 0.1f, local.transform.rotation);
                                    yield return new WaitForSeconds(0.2f);
                                    bool rogue = jp.ClassId.Value == Classes.ClassId.Rogue;
                                    bool noTool = rogue || !jt.ServerJam(jp);
                                    jp.Picks.Value = 2;
                                    bool jammed = jt.ServerJam(jp) && jt.Jammed.Value && (rogue || jp.Picks.Value == 1);
                                    local.GetComponent<FirstPersonMotor>().Teleport(jt.transform.position + Vector3.up * 0.1f, local.transform.rotation);
                                    var jh = local.GetComponent<Health>();
                                    float jhp = jh.Current.Value;
                                    yield return new WaitForSeconds(SpikeTrap.Delay + SpikeTrap.UpSeconds + 0.3f);
                                    float jamLost = jhp - jh.Current.Value;
                                    bool quiet = jamLost < jh.Max.Value * DungeonDirector.TrapHealthShare * 0.75f;
                                    jp.Picks.Value = picks0;
                                    jt.NetworkObject.Despawn();
                                    local.GetComponent<FirstPersonMotor>().Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                                    Log("spike jam", "no tool refused " + noTool + ", a pick jams it " + jammed + ", the bed stays down " + quiet + " (lost " + jamLost.ToString("F0") + ")", noTool && jammed && quiet);
                                }

                                {
                                    bool neverRandom = true;
                                    for (int k = 0; k < 600; k++) if (Loot.Relics.Random() == Loot.Relic.GildedSkull) { neverRandom = false; break; }
                                    var seedRng = new System.Random(5);
                                    for (int k = 0; k < 600; k++) if (Loot.Relics.FromSeed(seedRng) == Loot.Relic.GildedSkull) { neverRandom = false; break; }
                                    bool silas = World.DungeonDirector.SignatureRelic(World.FolkId.Silas) != Loot.Relic.GildedSkull;
                                    jp.ServerRemoveRelic(Loot.Relic.GildedSkull);
                                    while (jp.RelicCount >= Loot.Relics.MaxCarried) jp.ServerRemoveRelic(jp.RelicAt(0));
                                    float g0 = jp.GoldMultiplier;
                                    jp.ServerAddRelic(Loot.Relic.GildedSkull);
                                    float g1 = jp.GoldMultiplier;
                                    jp.ServerRemoveRelic(Loot.Relic.GildedSkull);
                                    int drops0 = LootDrop.All.Count;
                                    HoarderBrain.DebugAlwaysSkull = true;
                                    var hoarder = dd.ServerDebugSpawn("hoarder", local.transform.position + local.transform.forward * 4f, false);
                                    yield return null;
                                    bool fromSack = false;
                                    if (hoarder != null)
                                    {
                                        hoarder.NoLoot = true;
                                        hoarder.GetComponent<Health>().ServerDamage(1e6f, local.transform.position, local.NetworkObjectId);
                                        yield return null;
                                        foreach (var ld in LootDrop.All.Skip(drops0).ToList())
                                        {
                                            if (ld == null) continue;
                                            if (ld.Kind.Value == LootKind.Relic && ld.Amount.Value == (int)Loot.Relic.GildedSkull) fromSack = true;
                                            if (ld.IsSpawned) ld.NetworkObject.Despawn();
                                        }
                                    }
                                    HoarderBrain.DebugAlwaysSkull = false;
                                    Log("gilded skull", "never a random roll " + neverRandom + ", not Silas's " + silas + ", gold x" + (g1 - g0 + 1f).ToString("F2") + ", from the hoarder's sack " + fromSack,
                                        neverRandom && silas && Mathf.Abs(g1 - g0 - 0.25f) < 0.01f && fromSack);
                                }

                                {
                                    var relMotor = local.GetComponent<FirstPersonMotor>();
                                    var pick = Loot.Relic.EchoStone;
                                    foreach (var cand in new[] { Loot.Relic.EchoStone, Loot.Relic.FrostCharm, Loot.Relic.LongShadow, Loot.Relic.ThunderSigil })
                                        if (!jp.HasRelic(cand)) { pick = cand; break; }
                                    jp.ServerRemoveRelic(pick);
                                    while (jp.RelicCount >= Loot.Relics.MaxCarried) jp.ServerRemoveRelic(jp.RelicAt(0));
                                    jp.ServerAddRelic(pick, 1);
                                    int count0 = jp.RelicCount, idx = -1;
                                    for (int k = 0; k < jp.RelicCount; k++) if (jp.RelicAt(k) == pick) idx = k;
                                    var sd = jp.ServerSetDownRelic(idx);
                                    yield return new WaitForSeconds(1.2f);
                                    bool off = !jp.HasRelic(pick) && jp.RelicCount == count0 - 1;
                                    bool kept = sd != null && sd.RelicId == pick && sd.RelicTier == 1;
                                    bool stays = sd != null && sd.IsSpawned;
                                    bool back = false;
                                    if (stays)
                                    {
                                        var at = sd.transform.position;
                                        relMotor.Teleport(at + Vector3.forward * 4f + Vector3.up * 0.1f, local.transform.rotation);
                                        yield return new WaitForSeconds(0.4f);
                                        relMotor.Teleport(at + Vector3.up * 0.1f, local.transform.rotation);
                                        for (int w = 0; w < 20 && !jp.HasRelic(pick); w++) yield return new WaitForSeconds(0.1f);
                                        back = jp.HasRelic(pick) && jp.RelicTier(pick) == 1;
                                    }
                                    jp.ServerRemoveRelic(pick);
                                    relMotor.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                                    Log("relic set down", "off the tray " + off + ", tier kept on the floor " + kept + ", not picked straight back " + stays + ", back at tier II " + back,
                                        off && kept && stays && back);
                                }

                                var hatch = FindObjectsByType<CellarHatch>(FindObjectsSortMode.None).FirstOrDefault(c => c.What == CellarHatch.Mode.Hatch);
                                var croom = layout.Rooms.FirstOrDefault(r => r.Cellar);
                                if (hatch != null && croom != null)
                                {
                                    hatch.GetComponent<Health>().ServerDamage(50f, hatch.transform.position + Vector3.up, local.NetworkObjectId);
                                    yield return new WaitForSeconds(0.2f);
                                    bool broke = hatch.Broken.Value;
                                    local.GetComponent<FirstPersonMotor>().Teleport(hatch.transform.position + Vector3.forward * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                                    yield return new WaitForSeconds(0.2f);
                                    hatch.UseRpc(local.NetworkObject);
                                    yield return new WaitForSeconds(0.5f);
                                    bool down = layout.InCellar(local.transform.position);
                                    int cellarChests = FindObjectsByType<Chest>(FindObjectsSortMode.None).Count(c => layout.InCellar(c.transform.position));
                                    var rope = FindObjectsByType<CellarHatch>(FindObjectsSortMode.None).Where(c => c.What == CellarHatch.Mode.Rope).OrderBy(c => Vector3.Distance(c.transform.position, croom.CellarCenter)).FirstOrDefault();
                                    if (rope != null) rope.UseRpc(local.NetworkObject);
                                    yield return new WaitForSeconds(0.5f);
                                    bool up = !layout.InCellar(local.transform.position) && Vector3.Distance(local.transform.position, hatch.transform.position) < 4f;
                                    local.GetComponent<FirstPersonMotor>().Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                                    Log("cellar vault", "tile broke " + broke + ", dropped in " + down + ", chests below " + cellarChests + ", climbed out " + up + " (room " + croom.Feature + ")", broke && down && cellarChests >= 2 && up);
                                }
                                else Log("cellar vault", "no cellar on this floor (hatch " + (hatch != null) + ", room " + (croom != null) + ")", false);
                            }
                        }

                        {
                            var np = local.GetComponent<NetworkPlayer>();
                            var petProg = local.GetComponent<PlayerProgress>();
                            byte petWas = np.PetKind.Value;
                            np.PetKind.Value = (byte)PetCompanion.Kind.BoneHound;
                            var petFrom = local.transform.position;

                            var petSpot = petFrom + local.transform.forward * 5f;
                            for (int hd = 0; hd < 12; hd++)
                            {
                                var tryAt = petFrom + Quaternion.Euler(0f, hd * 30f, 0f) * local.transform.forward * 5f;
                                if (!UnityEngine.AI.NavMesh.SamplePosition(tryAt, out var petMesh, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                                if (Vector3.Distance(petFrom, petMesh.position) < 3.5f || !LootDrop.PetCanReach(petFrom, petMesh.position)) continue;
                                petSpot = petMesh.position;
                                break;
                            }
                            int petGold0 = petProg.Gold.Value, dropsBefore = LootDrop.All.Count;
                            World.DungeonDirector.Instance.ServerDropLoot(petSpot, LootKind.Gold, 40, null, settle: false, fixedSum: true);
                            float waited = 0f;
                            for (; waited < 4f && petProg.Gold.Value == petGold0; waited += 0.1f) yield return new WaitForSeconds(0.1f);
                            float far = Vector3.Distance(petFrom, petSpot);
                            np.PetKind.Value = petWas;
                            bool sizes = Cosmetics.Pets.Length == System.Enum.GetValues(typeof(PetCompanion.Kind)).Length;
                            Log("pet fetch", "gold " + petGold0 + " -> " + petProg.Gold.Value + " from " + far.ToString("F1") + " m after " + waited.ToString("F1") + " s, pets listed " + Cosmetics.Pets.Length,
                                petProg.Gold.Value > petGold0 && far > 2.6f && waited >= PetCompanion.FetchDelay - 0.2f && sizes);
                        }

                        {
                            var tp = local.GetComponent<PlayerProgress>();
                            var toolFoeAt = local.transform.position + local.transform.forward * 4f;
                            if (UnityEngine.AI.NavMesh.SamplePosition(toolFoeAt, out var toolFoeMesh, 2f, UnityEngine.AI.NavMesh.AllAreas)) toolFoeAt = toolFoeMesh.position;
                            var toolFoe = World.DungeonDirector.Instance.ServerDebugSpawn("skeleton", toolFoeAt, false);
                            yield return new WaitForSeconds(0.3f);
                            bool chilled = false, cut = false, lured = false;
                            if (toolFoe != null)
                            {
                                var fh = toolFoe.GetComponent<Health>();
                                toolFoe.ServerStun(3f);
                                tp.Parts.Value = 0;
                                tp.ServerAddPart(Part.Iron, 30); tp.ServerAddPart(Part.Bone, 30); tp.ServerAddPart(Part.Cloth, 10);
                                tp.CraftRpc((byte)System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Caltrops));
                                tp.CraftRpc((byte)System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Rattle));
                                yield return new WaitForSeconds(0.2f);
                                float hp0 = fh.Current.Value;
                                tp.UseToolRpc(toolFoe.transform.position);
                                for (float tt = 0f; tt < 1.5f && !(fh.Chilled.Value && fh.Current.Value < hp0); tt += 0.1f) yield return new WaitForSeconds(0.1f);
                                chilled = fh.Chilled.Value; cut = fh.Current.Value < hp0;
                                tp.ReadyToolRpc((byte)CraftKind.Rattle);
                                yield return new WaitForSeconds(0.2f);
                                tp.UseToolRpc(toolFoe.transform.position + local.transform.right * 5f);
                                yield return new WaitForSeconds(0.2f);
                                lured = toolFoe.Lured;
                                toolFoe.GetComponent<Health>().ServerDamage(99999f, toolFoe.transform.position);
                            }
                            tp.Parts.Value = 0;
                            Log("crafted tools", "caltrops chilled " + chilled + ", cut " + cut + ", rattle lured " + lured, toolFoe != null && chilled && cut && lured);
                        }

                        if (layout.FlameTraps.Count > 0)
                        {
                            var vent = layout.FlameTraps[0];
                            var ventMotor = local.GetComponent<FirstPersonMotor>();
                            pdeb.ServerResetGrace();
                            local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                            ph.ServerSetFraction(1f);
                            for (int w = 0; w < 120 && FlameJet.Lit(vent.Phase, Pendulum.Clock); w++) yield return new WaitForSeconds(0.02f);
                            float beforeVent = ph.Current.Value;
                            int burnsBefore = DungeonDirector.Instance.VentBurns;
                            ventMotor.Teleport(vent.At + Vector3.up * 0.1f, local.transform.rotation);
                            for (int w = 0; w < 120 && !FlameJet.Lit(vent.Phase, Pendulum.Clock); w++) yield return new WaitForSeconds(0.02f);
                            for (int w = 0; w < 120 && FlameJet.Lit(vent.Phase, Pendulum.Clock); w++) yield return new WaitForSeconds(0.02f);
                            float tookVent = beforeVent - ph.Current.Value;
                            string ventWhy = ", zeroed by " + ph.LastZeroedBy + ", last landed " + ph.LastLanded.ToString("F0") + " now " + Time.time.ToString("F1") + ", burns " + (DungeonDirector.Instance.VentBurns - burnsBefore) + ", choked " + DungeonDirector.Instance.JetChoked(0) + ", player dmg x" + Health.FloorPlayerDamageScale.ToString("F2") + ", shield " + ph.Shield.Value.ToString("F0") + ", off the vent " + Vector3.Distance(local.transform.position, vent.At).ToString("F1") + " m, phase " + DungeonDirector.Instance.Phase.Value;
                            ventMotor.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                            Log("flame vent", "took " + tookVent.ToString("F0") + " of " + ph.Max.Value.ToString("F0") + " in one burst" + ventWhy, tookVent >= ph.Max.Value * 0.2f && tookVent <= ph.Max.Value * 0.4f);
                            ph.ServerSetFraction(1f);

                            {
                                var cdd = DungeonDirector.Instance;
                                var cp = local.GetComponent<PlayerProgress>();
                                byte cpicks = cp.Picks.Value;
                                var along = Vector3.Cross(vent.Across, Vector3.up);
                                ventMotor.Teleport(vent.At + along * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                                yield return new WaitForSeconds(0.2f);
                                bool rogueC = cp.ClassId.Value == Classes.ClassId.Rogue;
                                cp.Picks.Value = 0;
                                bool refused = rogueC || !cdd.ServerChokeJet(0, cp);
                                cp.Picks.Value = 1;
                                bool fromJet = true;
                                ventMotor.Teleport(vent.At + Vector3.up * 0.1f, local.transform.rotation);
                                yield return new WaitForSeconds(0.2f);
                                fromJet = !cdd.ServerChokeJet(0, cp);
                                ventMotor.Teleport(vent.At + along * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                                yield return new WaitForSeconds(0.2f);
                                bool choked = cdd.ServerChokeJet(0, cp) && cdd.JetChoked(0) && (rogueC || cp.Picks.Value == 0);
                                bool cold = true;
                                for (int k = 0; k < 40; k++) if (DungeonDirector.JetBurning(0, vent.Phase, Pendulum.Clock + k * 0.1)) cold = false;
                                int burns0 = cdd.VentBurns;
                                ventMotor.Teleport(vent.At + Vector3.up * 0.1f, local.transform.rotation);
                                yield return new WaitForSeconds(FlameJet.Period + 0.2f);
                                bool unburnt = cdd.VentBurns == burns0;
                                cdd.ChokedJets.Value = 0;
                                cp.Picks.Value = cpicks;
                                ventMotor.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                                Log("vent choke", "no tool refused " + refused + ", not from inside the jet " + fromJet + ", a pick chokes it " + choked + ", never burns " + cold + ", stood in it unburnt " + unburnt,
                                    refused && fromJet && choked && cold && unburnt);
                            }
                        }
                    }
                }

                {
                    var altarT = FindObjectsByType<BloodAltar>(FindObjectsSortMode.None).FirstOrDefault(a => !a.Spent.Value);
                    if (altarT != null)
                    {
                        var ap2 = local.GetComponent<PlayerProgress>();
                        var ah = local.GetComponent<Health>();
                        fm.Teleport(altarT.transform.position + altarT.transform.forward * 1.6f + Vector3.up * 0.1f, Quaternion.LookRotation(-altarT.transform.forward));
                        foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                            if (!(e is BossBrain) && Vector3.Distance(e.transform.position, altarT.transform.position) < 16f) e.GetComponent<Health>().ServerDamage(1e6f, altarT.transform.position);
                        yield return new WaitForSeconds(0.3f);
                        int relics0 = ap2.RelicCount, emb0 = ap2.Embers.Value;
                        float max0 = ah.Max.Value, att0 = ap2.AttackMultiplier, hs0 = ap2.BuildHealthScale;
                        for (int k = 0; k < BloodAltar.Offerings; k++)
                        {
                            ah.ServerSetFraction(1f);
                            altarT.UseRpc(local.NetworkObject);
                            yield return new WaitForSeconds(0.75f);
                        }

                        float max1 = ah.Max.Value, att1 = ap2.AttackMultiplier, hs1 = ap2.BuildHealthScale;
                        bool bled = ap2.BloodOffered.Value == BloodAltar.Offerings && Mathf.Abs(hs1 / hs0 - (1f - BloodAltar.OfferFraction * BloodAltar.Offerings)) < 0.03f;
                        bool paid = att1 / att0 > 1f + BloodAltar.OfferDamage * BloodAltar.Offerings - 0.02f;
                        ap2.BloodOffered.Value = 0;
                        ap2.ServerAddBonus(Core.StatType.HP, 0f);
                        ah.ServerSetFraction(1f);
                        Log("blood altar", "chalice " + altarT.Filled.Value + "/" + BloodAltar.Offerings + ", spent " + altarT.Spent.Value + ", bloodlust " + ap2.Bloodlust + ", relics " + relics0 + " -> " + ap2.RelicCount + ", embers " + emb0 + " -> " + ap2.Embers.Value
                            + ", max health " + max0.ToString("F0") + " -> " + max1.ToString("F0") + " " + bled + ", damage x" + (att1 / att0).ToString("F2") + " " + paid,
                            altarT.Spent.Value && ap2.Bloodlust && ap2.RelicCount > relics0 && ap2.Embers.Value > emb0 && bled && paid);
                    }
                    else Log("blood altar", "none on this floor", false);
                }

                var sarc = FindObjectsByType<Sarcophagus>(FindObjectsSortMode.None).FirstOrDefault(x => x.IsSpawned && x.HasOccupant && !x.Opened.Value && !x.Scheduled);
                if (sarc != null)
                {
                    fm.Teleport(sarc.transform.position + sarc.transform.forward * 3f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.5f);
                    Log("crypt", "sarcophagus opened on approach: " + sarc.Opened.Value + (sarc.Scheduled ? " (a neighbour woke first; scheduled)" : "") + " (spawned " + sarc.IsSpawned + ", occupant " + sarc.HasOccupant + ", targetable " + local.GetComponent<PlayerLife>().Targetable +
                        ", downed " + local.GetComponent<PlayerLife>().Downed.Value + (sarc.Opened.Value ? "" : ", " + sarc.DebugState()) + ", dist " + Vector3.Distance(local.transform.position, sarc.transform.position).ToString("F1") + ")", sarc.Opened.Value || sarc.Scheduled);

                    yield return new WaitForSeconds(5.2f);
                    var all = FindObjectsByType<Sarcophagus>(FindObjectsSortMode.None);
                    int open = all.Count(x => x.Opened.Value);
                    Log("crypt wakes", open + " of " + all.Length + " open 5 s later", open >= Mathf.Min(all.Length, 3));
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (!(e is BossBrain) && Vector3.Distance(e.transform.position, sarc.transform.position) < 20f) e.GetComponent<Health>().ServerDamage(1e6f, sarc.transform.position);
                    local.GetComponent<Health>().ServerSetFraction(1f);
                }

                var levers = FindObjectsByType<Lever>(FindObjectsSortMode.None);
                var gatesBefore = FindObjectsByType<Portcullis>(FindObjectsSortMode.None).Count(g => g.Closed.Value);
                foreach (var lv in levers)
                {
                    fm.Teleport(lv.transform.position + lv.transform.forward * 1.5f, Quaternion.LookRotation(-lv.transform.forward));
                    yield return new WaitForSeconds(0.2f);
                    lv.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.2f);
                }
                yield return new WaitForSeconds(0.3f);
                var gatesAfter = FindObjectsByType<Portcullis>(FindObjectsSortMode.None).Count(g => g.Closed.Value);
                Log("vault", levers.Length + " levers pulled, closed gates " + gatesBefore + " -> " + gatesAfter + ", open " + DungeonDirector.Instance.VaultOpen, levers.Length == 3 && DungeonDirector.Instance.VaultOpen);

                var fountain = FindObjectsByType<Fountain>(FindObjectsSortMode.None).FirstOrDefault();
                if (fountain != null)
                {
                    var hpF = local.GetComponent<Health>();
                    hpF.ServerSetFraction(0.3f);
                    fm.Teleport(fountain.transform.position + Vector3.forward * 2f, Quaternion.LookRotation(Vector3.back));
                    yield return new WaitForSeconds(0.2f);
                    fountain.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.2f);
                    Log("fountain", "hp " + hpF.Current.Value.ToString("F0") + " / " + hpF.Max.Value.ToString("F0") + ", spent " + fountain.Spent.Value, fountain.Spent.Value && hpF.Fraction > 0.95f);
                }

                var chasmRoom = layout.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Chasm);
                if (chasmRoom != null)
                {
                    var fallHp = local.GetComponent<Health>();
                    fallHp.ServerSetFraction(1f);
                    int fallsBefore = DungeonDirector.FallsTaken;
                    var pitPoint = new Vector3(chasmRoom.Pit.xMax - 1.5f, 3f, chasmRoom.Pit.yMax - 1.5f);
                    fm.Teleport(pitPoint, local.transform.rotation);
                    yield return new WaitForSeconds(2.4f);
                    float landedY = local.transform.position.y, hpLeft = fallHp.Fraction;
                    var rim = chasmRoom.Center + new Vector3(chasmRoom.Size.x / 2f - 1.5f, 0f, 0f);
                    var path = new UnityEngine.AI.NavMeshPath();
                    bool walkOut = UnityEngine.AI.NavMesh.SamplePosition(local.transform.position, out var bottom, 2f, UnityEngine.AI.NavMesh.AllAreas)
                        && UnityEngine.AI.NavMesh.SamplePosition(rim, out var top, 2f, UnityEngine.AI.NavMesh.AllAreas)
                        && UnityEngine.AI.NavMesh.CalculatePath(bottom.position, top.position, UnityEngine.AI.NavMesh.AllAreas, path)
                        && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                    bool softPit = DungeonDirector.SoftLanding(layout, local.transform.position);
                    Log("chasm fall", $"landed at y {landedY:F1}, drop {DungeonDirector.LastFallDrop:F1} m, hp {hpLeft:P0}, falls {fallsBefore} -> {DungeonDirector.FallsTaken}, flooded soft landing {softPit}, stairs lead out {walkOut}",
                        landedY < -8f && walkOut && (softPit ? DungeonDirector.FallsTaken == fallsBefore && hpLeft > 0.95f : DungeonDirector.FallsTaken > fallsBefore && hpLeft < 0.85f && hpLeft > 0.3f));
                }
                fm.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                local.GetComponent<Health>().ServerSetFraction(1f);
                yield return new WaitForSeconds(0.3f);

                {
                    int softHits = 0, softPits = 0, hardPits = 0, softWrong = 0;
                    for (int sd = 1; sd <= 10; sd++)
                    {
                        var fl = DungeonLayout.Generate(sd * 7121, 2 + sd % 2);
                        var dry = DungeonLayout.Generate(sd * 7121, 0);
                        var wetChasm = fl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Chasm);
                        var dryChasm = dry.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Chasm);
                        if (DungeonLayout.Flooded(fl.Depth) && wetChasm != null)
                        {
                            softPits++;
                            if (DungeonDirector.SoftLanding(fl, new Vector3(wetChasm.Pit.center.x, -DungeonLayout.PitDepth, wetChasm.Pit.center.y))) softHits++;
                            if (DungeonDirector.SoftLanding(fl, fl.StartRoom.Center)) softWrong++;
                        }
                        if (dryChasm != null)
                        {
                            hardPits++;
                            if (DungeonDirector.SoftLanding(dry, new Vector3(dryChasm.Pit.center.x, -DungeonLayout.PitDepth, dryChasm.Pit.center.y))) softWrong++;
                        }
                    }
                    Log("flooded pit landing", $"flooded chasm pits soft {softHits}/{softPits}, dry pits {hardPits}, wrong {softWrong}", softPits > 0 && softHits == softPits && hardPits > 0 && softWrong == 0);

                    var b2Np = local.GetComponent<NetworkPlayer>();
                    var b2Home = local.transform.position;
                    int rescuesBefore = DungeonDirector.VoidRescues;
                    DungeonDirector.Instance.ServerDebugHoldArrival();
                    b2Np.ServerDebugSetArrived(false);
                    fm.Teleport(b2Home + Vector3.up * 300f, local.transform.rotation);
                    yield return new WaitForSeconds(DungeonDirector.VoidGrace + 0.8f);
                    int rescuesStale = DungeonDirector.VoidRescues;
                    b2Np.ServerDebugSetArrived(true);
                    fm.Teleport(b2Home + Vector3.up * 300f, local.transform.rotation);
                    yield return new WaitForSeconds(DungeonDirector.VoidGrace + 0.8f);
                    int rescuesArrived = DungeonDirector.VoidRescues;
                    fm.Teleport(b2Home, local.transform.rotation);
                    local.GetComponent<Health>().ServerSetFraction(1f);
                    yield return new WaitForSeconds(0.3f);
                    Log("descent arrival", $"void rescues {rescuesBefore} -> {rescuesStale} before arrival -> {rescuesArrived} after", rescuesStale == rescuesBefore && rescuesArrived > rescuesStale);

                    int underRooms = layout.Rooms.Count(r => r.Under);
                    float bandX = DungeonLayout.WellHalfX + DungeonLayout.StairWall + DungeonBuilder.RuneWellMargin + 0.9f, bandZ = DungeonLayout.WellHalfZ + DungeonLayout.StairWall + DungeonBuilder.RuneWellMargin + 0.9f;
                    bool bandFits = bandX < DungeonLayout.UnderHubSize.x / 2f - 1f && bandZ < DungeonLayout.UnderHubSize.y / 2f - 1f;
                    Log("under runes", $"under rooms {underRooms}, carved {DungeonBuilder.UnderRuneRooms}, hub band {bandX:F1} x {bandZ:F1} fits {bandFits}", DungeonBuilder.UnderRuneRooms == underRooms && bandFits);
                }

                var dir = DungeonDirector.Instance;
                if (dir.AmbushRoom != null)
                {
                    var amb = dir.AmbushRoom;
                    var am = local.GetComponent<FirstPersonMotor>();
                    int chestsBefore = FindObjectsByType<Chest>(FindObjectsSortMode.None).Length;

                    int wavePre = dir.AmbushWave;
                    am.Teleport(amb.Center + Vector3.up * 0.1f, local.transform.rotation);

                    yield return new WaitForSeconds(0.5f);
                    int waveSeen = dir.AmbushWave;
                    bool lonePart = PlayerLife.All.Count < 2 || dir.AmbushParty == 1;
                    bool gatesShut = FindObjectsByType<Portcullis>(FindObjectsSortMode.None).Any(g => g.Closed.Value);

                    var ambGates = FindObjectsByType<Portcullis>(FindObjectsSortMode.None).Where(g => g.IsSpawned && Vector3.Distance(g.RoomCenter.Value, amb.Center) < 0.5f).ToArray();
                    int fromInside = ambGates.Count(g => g.CanPickFrom(amb.Center)), fromOutside = ambGates.Count(g => g.CanPickFrom(g.transform.position * 2f - amb.Center));
                    Log("ambush gates both sides", $"{ambGates.Length} gates, pickable {ambGates.Count(g => g.Pickable.Value)}, from inside {fromInside}, from outside {fromOutside}",
                        ambGates.Length > 0 && ambGates.All(g => g.Pickable.Value) && fromInside == ambGates.Length && fromOutside == ambGates.Length);

                    if (wavePre < 3 && waveSeen >= 1)
                    {
                        am.Teleport(amb.Center + new Vector3(amb.Size.x / 2f + 6f, 0.1f, 0f), local.transform.rotation);
                        yield return new WaitForSeconds(0.5f);
                        bool lifted = !FindObjectsByType<Portcullis>(FindObjectsSortMode.None).Any(g => g.Closed.Value);
                        Log("ambush gates lift", "no one standing inside: gates open " + lifted + ", wave " + dir.AmbushWave, lifted && dir.AmbushWave >= 1 && dir.AmbushWave < 3);
                        am.Teleport(amb.Center + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.3f);
                    }
                    for (int pass = 0; pass < 6 && dir.AmbushWave < 3; pass++)
                    {
                        foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                            if (!(e is BossBrain) && !e.IsDead && amb.Contains(e.transform.position, 1f)) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position, local.NetworkObjectId);
                        yield return new WaitForSeconds(0.6f);
                    }
                    int chestsAfter = FindObjectsByType<Chest>(FindObjectsSortMode.None).Length;
                    Log("ambush", "before " + wavePre + ", triggered wave " + waveSeen + " (shut in " + dir.AmbushParty + "), gates shut " + gatesShut + ", final wave " + dir.AmbushWave + ", chests " + chestsBefore + " -> " + chestsAfter,
                        wavePre >= 3 ? dir.AmbushWave == 3 && !FindObjectsByType<Portcullis>(FindObjectsSortMode.None).Any(g => g.Closed.Value)

                            : waveSeen >= 1 && (gatesShut || wavePre > 0) && dir.AmbushWave == 3 && chestsAfter == chestsBefore + 1 && lonePart);
                    am.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
                    yield return new WaitForSeconds(0.3f);
                }

                var victims = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(e => !(e is BossBrain) && !e.IsDead && layout.RoomAt(e.transform.position, 0f) != null).Take(14).ToList();
                for (int extra = victims.Count; extra < 10; extra++)
                {
                    var filler = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + Quaternion.Euler(0f, extra * 36f, 0f) * Vector3.forward * 6f, false, calm: true);
                    if (filler != null) victims.Add(filler);
                }
                yield return new WaitForSeconds(1.5f);

                var lootBeforeKills = new System.Collections.Generic.HashSet<LootDrop>(FindObjectsByType<LootDrop>(FindObjectsSortMode.None));
                foreach (var v in victims) v.GetComponent<Health>().ServerDamage(1e6f, v.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.3f);

                var drops = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Where(d => !lootBeforeKills.Contains(d)).ToArray();
                Log("loot drops", drops.Length + " from " + victims.Count + " kills", drops.Length > 0);

                int reachable = drops.Count(d => d != null && UnityEngine.AI.NavMesh.SamplePosition(d.transform.position, out _, 0.7f, UnityEngine.AI.NavMesh.AllAreas));
                var lost = drops.Where(d => d != null && !UnityEngine.AI.NavMesh.SamplePosition(d.transform.position, out _, 0.7f, UnityEngine.AI.NavMesh.AllAreas)).ToList();
                string lostWhat = string.Join("; ", lost.Select(d => d.Kind.Value + " at " + d.transform.position.ToString("F1") + " room " + (layout.RoomAt(d.transform.position, 0f) != null ? layout.RoomAt(d.transform.position, 0f).Kind.ToString() : "none") +
                    " nearest mesh " + (UnityEngine.AI.NavMesh.SamplePosition(d.transform.position, out var lh, 5f, UnityEngine.AI.NavMesh.AllAreas) ? Vector3.Distance(lh.position, d.transform.position).ToString("F2") : "none")));
                Log("loot reachable", reachable + " / " + drops.Count(d => d != null) + " on walkable floor" + (lost.Count > 0 ? " (off: " + lostWhat + ")" : ""), reachable == drops.Count(d => d != null));

                var progress = local.GetComponent<PlayerProgress>();
                int goldBefore = progress.Gold.Value;
                var motor = local.GetComponent<FirstPersonMotor>();
                foreach (var drop in drops)
                {
                    if (drop == null) continue;
                    motor.Teleport(drop.transform.position, local.transform.rotation);
                    yield return new WaitForSeconds(0.9f);
                }
                Log("pickup", "gold " + goldBefore + " -> " + progress.Gold.Value + ", embers " + progress.Embers.Value,
                    progress.Gold.Value > goldBefore || progress.Embers.Value > 0);

                var foe = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(e => !(e is BossBrain) && !e.IsDead)
                    .OrderBy(e => e.Recovering || e.IsStunned || e.Taunter != null ? 1 : 0).FirstOrDefault();
                if (foe != null)
                {
                    var fh = foe.GetComponent<Health>();
                    for (int w = 0; w < 20 && (foe.Recovering || foe.IsStunned); w++) yield return new WaitForSeconds(0.1f);
                    float plain = Classes.Combos.ServerMultiplier(fh, progress);
                    foe.ServerStun(2f);
                    float exposed = Classes.Combos.ServerMultiplier(fh, progress);
                    fh.ServerChill(3f);
                    float shatter = Classes.Combos.TryShatter(fh);
                    Log("combos", "plain x" + plain.ToString("F2") + ", stunned x" + exposed.ToString("F2") + ", shatter x" + shatter + ", chill left " + fh.Chilled.Value + ", credited " + progress.CombosTriggered.Value,
                        exposed > plain * 1.2f && shatter > 1.4f && !fh.Chilled.Value && progress.CombosTriggered.Value > 0);
                }

                var eliteTest = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => !(e is BossBrain) && !e.IsDead && !e.Elite.Value && !e.IsStunned && !e.GetComponent<Health>().Chilled.Value && e != foe);
                if (eliteTest != null)
                {
                    var eh = eliteTest.GetComponent<Health>();
                    eliteTest.ServerMakeElite(EliteAffix.Warded);

                    eliteTest.ServerAggroNearest();
                    if (eliteTest.AffixKind == EliteAffix.Warded)
                    {
                        float hpA = eh.Current.Value;
                        eh.ServerDamage(50f, local.transform.position);
                        float warded = hpA - eh.Current.Value;
                        eliteTest.ServerStun(1f);
                        yield return null;
                        float hpB = eh.Current.Value;
                        eh.ServerDamage(50f, local.transform.position);
                        float broken = hpB - eh.Current.Value;
                        Log("elite ward", "warded hit " + warded.ToString("F0") + ", after stun " + broken.ToString("F0") + ", affix now " + eliteTest.AffixKind, broken > warded * 2f && eliteTest.AffixKind == EliteAffix.None);
                    }
                    else Log("elite ward", "rolled " + eliteTest.AffixKind + " (no ward to test)", true);
                }

                motor.Teleport(layout.PlayerSpawnFor(local.OwnerClientId), local.transform.rotation);
            }

            yield return new WaitForSeconds(1f);

            if (net.IsServer && boss != null)
            {
                bool wasDormant = boss.Dormant;
                float hpBefore = boss.Health.Current.Value;
                boss.Health.ServerDamage(60f, boss.transform.position + boss.transform.forward * 6f);
                yield return new WaitForSeconds(0.3f);
                Log("boss asleep until the party is in", "dormant " + wasDormant + ", hp " + hpBefore.ToString("F0") + " -> " + boss.Health.Current.Value.ToString("F0") + ", sealed " + DungeonDirector.Instance.BossSealed,
                    !wasDormant || (Mathf.Approximately(hpBefore, boss.Health.Current.Value) && boss.Dormant && !DungeonDirector.Instance.BossSealed));
                {
                    int played = BossBrain.EntrancesPlayed;
                    boss.ServerEntrance();
                    yield return new WaitForSeconds(0.2f);
                    Log("boss entrance", "held " + boss.InEntrance + ", played " + (BossBrain.EntrancesPlayed - played), boss.InEntrance && BossBrain.EntrancesPlayed > played);
                    yield return new WaitForSeconds(BossBrain.BossEntranceSeconds);
                }
                {
                    var ar = layout.BossRoom;
                    var arMid = UnityEngine.AI.NavMesh.SamplePosition(ar.Center, out var arh, 4f, UnityEngine.AI.NavMesh.AllAreas) ? arh.position : ar.Center;
                    int placed = 0;
                    string outside = "";
                    foreach (var q in new[] { BossQuirk.Pylons, BossQuirk.Ballistas, BossQuirk.Sanctum, BossQuirk.Chandelier })
                    {
                        var pylonsBefore = new System.Collections.Generic.HashSet<Breakable>(Breakable.Pylons);
                        var enginesBefore = new System.Collections.Generic.HashSet<ArenaEngine>(FindObjectsByType<ArenaEngine>(FindObjectsSortMode.None));
                        DungeonDirector.Instance.ServerDebugArenaQuirk(q);
                        yield return null;
                        var fresh = new System.Collections.Generic.List<NetworkBehaviour>();
                        fresh.AddRange(Breakable.Pylons.Where(pz => pz != null && !pylonsBefore.Contains(pz)));
                        fresh.AddRange(FindObjectsByType<ArenaEngine>(FindObjectsSortMode.None).Where(en => !enginesBefore.Contains(en)));
                        foreach (var dev in fresh)
                        {
                            placed++;
                            var dp = dev.transform.position;
                            bool inside = ar.Contains(dp, -0.5f);
                            bool reach = UnityEngine.AI.NavMesh.SamplePosition(dp, out var dh, 2.5f, UnityEngine.AI.NavMesh.AllAreas) && DropSpots.Reachable(arMid, dh.position);
                            if (!inside || !reach) outside += " " + q + " at " + (dp - ar.Center).ToString("F1") + (inside ? " (no way to it)" : " (outside)");
                            if (dev.IsSpawned) dev.NetworkObject.Despawn();
                        }
                    }
                    Log("arena devices placed", placed + " devices in a " + ar.Size.x.ToString("F0") + "x" + ar.Size.y.ToString("F0") + " arena" + (outside.Length == 0 ? ", all inside and reachable" : ";" + outside), placed >= 8 && outside.Length == 0);
                }
                {
                    var ar = layout.BossRoom;
                    var sd = DungeonDirector.Instance;
                    var lh = local.GetComponent<Health>();
                    var motor = local.GetComponent<FirstPersonMotor>();
                    var standAt = ar.Center + new Vector3(ar.Size.x * 0.22f, 0f, ar.Size.y * 0.22f);
                    if (UnityEngine.AI.NavMesh.SamplePosition(standAt, out var sh, 3f, UnityEngine.AI.NavMesh.AllAreas)) standAt = sh.position;
                    motor.Teleport(standAt + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.3f);
                    string casts = "";
                    bool allCast = true;
                    foreach (var k in new[] { ArenaShift.Graves, ArenaShift.Surge, ArenaShift.Collapse, ArenaShift.Fissures, ArenaShift.Searchlights })
                    {
                        bool ok = sd.CastArenaShift(k, 2);
                        allCast &= ok;
                        casts += " " + k + (ok ? "" : "(none)");
                    }
                    int zones = sd.ActiveShiftZones;
                    sd.ServerDebugEndShifts();

                    local.GetComponent<PlayerDebuffs>().ServerResetGrace();
                    lh.ServerSetFraction(1f);
                    int hits0 = sd.ArenaShiftHits;
                    sd.CastArenaShift(ArenaShift.Graves, 0);
                    yield return new WaitForSeconds(DungeonDirector.GraveWarn + 0.4f);
                    int graveHits = sd.ArenaShiftHits - hits0;
                    sd.ServerDebugEndShifts();

                    lh.ServerSetFraction(1f);
                    bool voidCast = sd.CastArenaShift(ArenaShift.Voidfall, 2);
                    yield return new WaitForSeconds(DungeonDirector.VoidWarnSeconds(layout.Depth) + 0.3f);
                    var grid = DungeonDirector.GridOf(ar);
                    int cell = -1;
                    for (int ci = 0; ci < grid.Count && cell < 0; ci++) if ((sd.ArenaVoid.Value & (1UL << ci)) != 0) cell = ci;
                    bool rescued = false;
                    if (cell >= 0)
                    {
                        int hits1 = sd.ArenaShiftHits;
                        motor.Teleport(grid.Centre(cell) + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.5f);
                        rescued = grid.IndexAt(local.transform.position) != cell && sd.ArenaShiftHits > hits1;
                    }
                    sd.ServerDebugEndShifts();
                    yield return null;
                    bool cleared = sd.ArenaVoid.Value == 0 && sd.ArenaCrack.Value == 0 && sd.ActiveShiftZones == 0;

                    var masAt = standAt + Vector3.right * 4f;
                    if (UnityEngine.AI.NavMesh.SamplePosition(masAt, out var mh, 3f, UnityEngine.AI.NavMesh.AllAreas)) masAt = mh.position;
                    var mas = sd.ServerDebugMasonry(masAt);
                    yield return new WaitForSeconds(0.3f);
                    bool masonryOk = mas != null && mas.IsSpawned && mas.GetComponent<BoxCollider>() != null;
                    if (mas != null && mas.IsSpawned) mas.NetworkObject.Despawn();
                    lh.ServerSetFraction(1f);
                    Log("arena shifts", "cast" + casts + ", zones " + zones + ", grave hits " + graveHits + ", void cast " + voidCast + " cell " + cell + " rescued " + rescued + ", cleared " + cleared + ", masonry " + masonryOk,
                        allCast && zones >= 5 && graveHits > 0 && voidCast && rescued && cleared && masonryOk);
                }
                {
                    var bq = layout.BossRoom;
                    Log("arena", "shape " + bq.Arena + ", quirk " + bq.Quirk, true);
                    bool wasAsleep = boss.Dormant;
                    boss.Dormant = false;
                    boss.ServerDebugResetPhases();
                    var sp3 = local.GetComponent<PlayerProgress>();

                    float b0 = boss.Health.Current.Value, bTry = b0;
                    ArenaEngine bal = null;
                    for (int dirI = 0; dirI < 8 && bTry >= b0; dirI++)
                    {
                        if (bal != null && bal.IsSpawned) bal.NetworkObject.Despawn();
                        var cand = boss.transform.position + Quaternion.Euler(0f, dirI * 45f, 0f) * boss.transform.forward * 6f;
                        bal = DungeonDirector.Instance.ServerDebugEngine(ArenaEngine.Kind.Ballista, cand, Vector3.zero);
                        yield return new WaitForSeconds(0.2f);
                        if (bal != null) bal.ServerDebugUse(sp3);
                        yield return new WaitForSeconds(0.5f);
                        bTry = boss.Health.Current.Value;
                    }
                    float b1 = boss.Health.Current.Value;
                    var winch = DungeonDirector.Instance.ServerDebugEngine(ArenaEngine.Kind.Winch, boss.transform.position + boss.transform.right * 6f, boss.transform.position);
                    yield return new WaitForSeconds(0.3f);
                    if (winch != null) winch.ServerDebugUse(sp3);
                    yield return new WaitForSeconds(1.3f);
                    float b2 = boss.Health.Current.Value;
                    Log("arena machinery", "ballista " + b0.ToString("F0") + " -> " + b1.ToString("F0") + ", chandelier -> " + b2.ToString("F0") + ", stunned " + boss.IsStunned, bal != null && winch != null && b1 < b0 && b2 < b1);

                    {
                        yield return new WaitForSeconds(1.5f);
                        var bossFm = local.GetComponent<FirstPersonMotor>();

                        if (bal != null && bal.IsSpawned) bal.NetworkObject.Despawn();
                        if (winch != null && winch.IsSpawned) winch.NetworkObject.Despawn();
                        float gap0 = 0f, gap1 = 0f, bossMoved = 0f;
                        int dashes0 = boss.BossDashCount;
                        bool began = false;
                        for (int attempt = 0; attempt < 3 && bossMoved <= 4f; attempt++)
                        {
                            var dashFrom = boss.transform.position;
                            var away = Flat3(local.transform.position - dashFrom);
                            if (away.sqrMagnitude < 1f) away = boss.transform.forward;
                            away = Quaternion.Euler(0f, attempt * 120f, 0f) * away;
                            var standAt = dashFrom + away.normalized * 13f;
                            if (UnityEngine.AI.NavMesh.SamplePosition(standAt, out var sHit, 3f, UnityEngine.AI.NavMesh.AllAreas)) standAt = sHit.position;
                            bossFm.Teleport(standAt + Vector3.up * 0.1f, Quaternion.LookRotation(-away));
                            local.GetComponent<Health>().ServerSetFraction(1f);

                            for (float w = 0f; w < 8f && boss.IsStunned; w += 0.2f) yield return new WaitForSeconds(0.2f);
                            for (float w = 0f; w < 10f && boss.Dashing; w += 0.2f) yield return new WaitForSeconds(0.2f);
                            yield return new WaitForSeconds(0.2f);
                            gap0 = Vector3.Distance(Flat3(boss.transform.position), Flat3(local.transform.position));
                            var bossAt0 = boss.transform.position;
                            began = boss.ServerBossDash() || began;
                            yield return new WaitForSeconds(EnemyBrain.BossDashTell + 1.2f);
                            gap1 = Vector3.Distance(Flat3(boss.transform.position), Flat3(local.transform.position));
                            bossMoved = Vector3.Distance(Flat3(boss.transform.position), Flat3(bossAt0));
                        }
                        Log("boss dash", boss.GetType().Name + " began " + began + ", it moved " + bossMoved.ToString("F1") + " m (gap " + gap0.ToString("F1") + " -> " + gap1.ToString("F1") + "), dashes " + (boss.BossDashCount - dashes0),
                            boss.BossDashCount > dashes0 && bossMoved > 4f);
                        local.GetComponent<Health>().ServerSetFraction(1f);

                        for (float w = 0f; w < 3f && boss.Dashing; w += 0.1f) yield return new WaitForSeconds(0.1f);
                        var hugAt = boss.transform.position + Flat3(local.transform.position - boss.transform.position).normalized * 2.4f;
                        bossFm.Teleport(hugAt + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(boss.transform.position - hugAt)));
                        yield return new WaitForSeconds(0.15f);
                        var hugHp = local.GetComponent<Health>();
                        local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                        local.GetComponent<PlayerDebuffs>().ServerResetGrace();
                        hugHp.Shield.Value = 0f;
                        float hp0 = hugHp.Current.Value;
                        int rep0 = boss.Repulses;
                        for (float w = 0f; w < 5f && (boss.IsStunned || boss.Immune); w += 0.2f) yield return new WaitForSeconds(0.2f);
                        float crushIn = 0f, crushOut = 0f;
                        System.Func<float, Vector3, float> crushFirst = (d, f) => { if (Health.InCrushing) crushIn = d; return d; };
                        System.Func<float, Vector3, float> crushLast = (d, f) => { if (Health.InCrushing) crushOut = d; return d; };
                        var crushCuts = new System.Collections.Generic.List<string>();
                        var unwrapped = new System.Collections.Generic.List<System.Func<float, Vector3, float>>(hugHp.IncomingModifiers);
                        for (int mi = 0; mi < hugHp.IncomingModifiers.Count; mi++)
                        {
                            var inner = hugHp.IncomingModifiers[mi];
                            hugHp.IncomingModifiers[mi] = (d, f) =>
                            {
                                float r = inner(d, f);
                                if (Health.InCrushing && r < d - 0.01f) crushCuts.Add(inner.Method.DeclaringType?.Name + "." + inner.Method.Name + " " + d.ToString("F0") + "->" + r.ToString("F0"));
                                return r;
                            };
                        }
                        hugHp.IncomingModifiers.Insert(0, crushFirst);
                        hugHp.IncomingModifiers.Add(crushLast);
                        float crushLost = 0f;
                        System.Action<float, ulong> onCrushLost = (lost, from) => { if (Health.InCrushing) crushLost += lost; };
                        hugHp.DamagedServer += onCrushLost;
                        boss.ServerRepulse();
                        for (float w = 0f; w < BossBrain.RepulseTell + 2.5f && boss.Repulses == rep0; w += 0.1f) yield return new WaitForSeconds(0.1f);
                        hugHp.IncomingModifiers.Clear();
                        hugHp.IncomingModifiers.AddRange(unwrapped);
                        hugHp.DamagedServer -= onCrushLost;
                        Log("boss repulse", "repulses " + (boss.Repulses - rep0) + ", hp " + hp0.ToString("F0") + " -> " + hugHp.Current.Value.ToString("F0") + ", zeroed by " + hugHp.LastZeroedBy, boss.Repulses > rep0 && hugHp.Current.Value < hp0);

                        float crushTook = crushLost;
                        {
                            hugHp.ServerSetFraction(1f);
                            local.GetComponent<PlayerDebuffs>().ServerResetGrace();
                            var chainRoom = DungeonDirector.Layout.BossRoom;
                            var farAt = boss.transform.position + Flat3(local.transform.position - boss.transform.position).normalized * 14f;
                            for (int fa = 0; fa < 32; fa++)
                            {
                                var tryAt = boss.transform.position + Quaternion.Euler(0f, fa * 22.5f, 0f) * Vector3.forward * (fa < 16 ? 14f : BossBrain.ReachRange + 1f);
                                if (!chainRoom.Contains(tryAt, -1.5f) || !UnityEngine.AI.NavMesh.SamplePosition(tryAt, out var tryHit, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                                farAt = tryHit.position;
                                break;
                            }
                            bossFm.Teleport(farAt + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(boss.transform.position - farAt)));
                            yield return new WaitForSeconds(0.2f);
                            int chains0 = boss.ChainsThrown;
                            float chainHp0 = hugHp.Current.Value;
                            float farBefore = Vector3.Distance(Flat3(local.transform.position), Flat3(boss.transform.position));
                            var chainMeAt = local.transform.position;
                            var chainBossAt = boss.transform.position;
                            for (float bw = 0f; bw < 4f && (boss.IsStunned || boss.Immune || boss.Dormant || boss.InEntrance); bw += 0.1f) yield return new WaitForSeconds(0.1f);
                            string bossState = "boss stunned " + boss.IsStunned + " immune " + boss.Immune + " dormant " + boss.Dormant + " entrance " + boss.InEntrance + " stance " + boss.CurrentStance;
                            int unsinks0 = Player.FirstPersonMotor.Unsinks;
                            boss.ServerReach(local.GetComponent<PlayerLife>());
                            float lowest = local.transform.position.y, biggestStep = 0f;
                            string sinkTrace = "";
                            var lastAt = local.transform.position;
                            for (float w = 0f; w < BossBrain.ReachTell + 2.8f; w += 0.05f)
                            {
                                yield return new WaitForSeconds(0.05f);
                                lowest = Mathf.Min(lowest, local.transform.position.y);
                                if (local.transform.position.y < -0.4f && sinkTrace.Length == 0)
                                {
                                    var sp = local.transform.position;
                                    var under = Physics.RaycastAll(sp + Vector3.up * 3f, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore).OrderBy(uh => uh.distance).Select(uh => uh.collider.name + "@" + uh.point.y.ToString("F2"));
                                    var sinkRoom = DungeonDirector.Layout.RoomAt(sp);
                                    sinkTrace = " SANK at " + sp.ToString("F1") + " t " + w.ToString("F2") + " from " + lastAt.ToString("F1") + ", room " + (sinkRoom != null ? sinkRoom.Kind + "/" + sinkRoom.Feature + "/" + sinkRoom.Arena : "none")
                                        + ", boss at " + boss.transform.position.ToString("F1") + ", under: " + string.Join(" ", under) + ", grounded " + bossFm.GetComponent<CharacterController>().isGrounded;
                                }
                                biggestStep = Mathf.Max(biggestStep, Vector3.Distance(lastAt, local.transform.position));
                                lastAt = local.transform.position;
                                if (boss.ChainsThrown > chains0 && w > BossBrain.ReachTell + 0.8f) break;
                            }
                            float farAfter = Vector3.Distance(Flat3(local.transform.position), Flat3(boss.transform.position));
                            float catchUp = boss.LoneCatchUp;
                            Log("boss chain and crush", "crush " + crushIn.ToString("F0") + " before modifiers, " + crushOut.ToString("F0") + " after" + (crushCuts.Count != 0 ? " (" + string.Join(", ", crushCuts) + ")" : "") + ", took " + crushTook.ToString("F0") + " of " + hugHp.Max.Value.ToString("F0") + "; chain thrown " + (boss.ChainsThrown > chains0) + ", hp " + chainHp0.ToString("F0") + " -> " + hugHp.Current.Value.ToString("F0")
                                + ", pulled " + farBefore.ToString("F1") + " -> " + farAfter.ToString("F1") + " m (you moved " + Vector3.Distance(chainMeAt, local.transform.position).ToString("F1") + ", it moved " + Vector3.Distance(chainBossAt, boss.transform.position).ToString("F1") + ", lowest y " + lowest.ToString("F1") + ", biggest step " + biggestStep.ToString("F1") + ", floor catches " + (Player.FirstPersonMotor.Unsinks - unsinks0) + sinkTrace + (boss.ChainsThrown > chains0 ? "" : ", " + bossState) + "), lone catch-up x" + catchUp.ToString("F2"),
                                crushTook >= hugHp.Max.Value / 3f && boss.ChainsThrown > chains0 && hugHp.Current.Value < chainHp0 && farAfter < farBefore - 2f && catchUp >= 1f);
                            hugHp.ServerSetFraction(1f);
                        }

                        {
                            var tDeb = local.GetComponent<PlayerDebuffs>();
                            for (float w = 0f; w < 5f && (boss.IsStunned || boss.Immune || boss.Dashing); w += 0.2f) yield return new WaitForSeconds(0.2f);
                            var nearAt = boss.transform.position + Flat3(local.transform.position - boss.transform.position).normalized * 5f;
                            if (UnityEngine.AI.NavMesh.SamplePosition(nearAt, out var nearHit, 3f, UnityEngine.AI.NavMesh.AllAreas)) nearAt = nearHit.position;
                            bossFm.Teleport(nearAt + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(boss.transform.position - nearAt)));
                            yield return new WaitForSeconds(0.2f);
                            int moves0 = boss.BossMoves;
                            var moveFrom = boss.transform.position;
                            bool strafed = boss.ServerDebugReposition(MoveStyle.Strafe);
                            for (float w = 0f; w < 3f && boss.Dashing; w += 0.1f) yield return new WaitForSeconds(0.1f);
                            float strafeMoved = Vector3.Distance(Flat3(moveFrom), Flat3(boss.transform.position));
                            yield return new WaitForSeconds(0.6f);
                            moveFrom = boss.transform.position;
                            bool blinked = false;
                            for (int tries = 0; tries < 4 && !blinked; tries++)
                            {
                                for (float w = 0f; w < 2f && boss.Dashing; w += 0.1f) yield return new WaitForSeconds(0.1f);
                                blinked = boss.ServerDebugReposition(MoveStyle.Blink);
                                if (!blinked) yield return new WaitForSeconds(0.3f);
                            }
                            for (float w = 0f; w < 3f && boss.Dashing; w += 0.1f) yield return new WaitForSeconds(0.1f);
                            float blinkMoved = Vector3.Distance(Flat3(moveFrom), Flat3(boss.transform.position));
                            Log("boss repositions", "strafe " + strafed + " moved " + strafeMoved.ToString("F1") + " m, blink " + blinked + " moved " + blinkMoved.ToString("F1") + " m, moves " + (boss.BossMoves - moves0),
                                strafed && blinked && strafeMoved > 1.2f && blinkMoved > 2f && boss.BossMoves >= moves0 + 2);

                            tDeb.ServerCleanse();
                            tDeb.ServerResetGrace();
                            hugHp.ServerSetFraction(1f);
                            float speed0 = tDeb.SpeedMultiplier;
                            bool drenched = tDeb.ServerAfflict(Ailment.Drenched, 4f);
                            float speed1 = tDeb.SpeedMultiplier;
                            tDeb.ServerAfflict(Ailment.Rotting, 4f);
                            float heal1 = tDeb.HealMultiplier;
                            tDeb.ServerAfflict(Ailment.Scorched, 4f);
                            tDeb.ServerAfflict(Ailment.Scorched, 4f);
                            int scorch = tDeb.Scorch, scorchTicks0 = tDeb.ScorchTicks;
                            tDeb.ServerAfflict(Ailment.Bleeding, 4f);
                            int bleed0 = tDeb.BleedTicks;
                            yield return new WaitForSeconds(1.2f);
                            bool stillDry = tDeb.BleedTicks == bleed0;
                            var walkFrom = local.transform.position;
                            var walkDir = Vector3.Cross(Vector3.up, Flat3(boss.transform.position - walkFrom).normalized);
                            for (int s = 1; s <= 6; s++)
                            {
                                bossFm.Teleport(walkFrom + walkDir * (s * 0.6f) + Vector3.up * 0.1f, local.transform.rotation);
                                yield return new WaitForSeconds(0.25f);
                            }
                            bool bledMoving = tDeb.BleedTicks > bleed0;
                            bool burned = tDeb.ScorchTicks > scorchTicks0;
                            tDeb.ServerCleanse();
                            yield return null;
                            Log("boss afflictions", "drenched " + drenched + " speed x" + speed0.ToString("F2") + " -> x" + speed1.ToString("F2") + ", rot heal x" + heal1.ToString("F2") + ", scorch " + scorch + " burned " + burned + ", bleed still " + stillDry + " moving " + bledMoving + ", cleansed " + !tDeb.AnyAilment,
                                drenched && speed1 < speed0 - 0.1f && heal1 < 0.5f && scorch == 2 && burned && stillDry && bledMoving && !tDeb.AnyAilment);
                            hugHp.ServerSetFraction(1f);

                            for (float w = 0f; w < 8f && boss.RoleNow != RoleKind.None; w += 0.2f) yield return new WaitForSeconds(0.2f);
                            float sHp0 = hugHp.Current.Value;
                            int roleHits0 = boss.RoleHits, resolved0 = boss.RolesResolved;
                            bool spread = boss.ServerDebugRole(RoleKind.Spread);
                            for (float w = 0f; w < BossBrain.SpreadTell + 1.5f && boss.RolesResolved == resolved0; w += 0.1f) yield return new WaitForSeconds(0.1f);
                            bool spreadHit = boss.RolesResolved > resolved0 && boss.RoleHits > roleHits0 && hugHp.Current.Value < sHp0;
                            hugHp.ServerSetFraction(1f);
                            resolved0 = boss.RolesResolved;
                            float kHp0 = hugHp.Current.Value;
                            bool soak = boss.ServerDebugRole(RoleKind.Soak);
                            yield return null;
                            if (boss.SoakSpots.Count > 0) bossFm.Teleport(boss.SoakSpots[0] + Vector3.up * 0.1f, local.transform.rotation);
                            for (float w = 0f; w < BossBrain.SoakTell + 1.5f && boss.RolesResolved == resolved0; w += 0.1f) yield return new WaitForSeconds(0.1f);
                            bool soakDone = boss.RolesResolved > resolved0 && hugHp.Current.Value < kHp0;
                            hugHp.ServerSetFraction(1f);
                            var farFromBoss = boss.transform.position + Flat3(local.transform.position - boss.transform.position).normalized * (BossBrain.TetherNearRange + 4f);
                            if (UnityEngine.AI.NavMesh.SamplePosition(farFromBoss, out var farHit, 3f, UnityEngine.AI.NavMesh.AllAreas)) farFromBoss = farHit.position;
                            bossFm.Teleport(farFromBoss + Vector3.up * 0.1f, local.transform.rotation);
                            yield return new WaitForSeconds(0.2f);
                            int strains0 = boss.TetherStrains;
                            resolved0 = boss.RolesResolved;
                            bool tether = boss.ServerDebugRole(RoleKind.TetherNear, local.NetworkObjectId);
                            for (float w = 0f; w < 2.5f && boss.TetherStrains == strains0; w += 0.1f) { bossFm.Teleport(farFromBoss + Vector3.up * 0.1f, local.transform.rotation); yield return new WaitForSeconds(0.1f); }
                            bool strained = boss.TetherStrains > strains0;
                            for (float w = 0f; w < BossBrain.TetherSeconds && boss.RolesResolved == resolved0; w += 0.2f) { hugHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                            hugHp.ServerSetFraction(1f);
                            int caught0 = boss.MotesAbsorbed, arrived0 = boss.MotesArrived;
                            resolved0 = boss.RolesResolved;
                            bool intercept = boss.ServerDebugRole(RoleKind.Intercept);
                            for (float w = 0f; w < 3f && boss.MotesAbsorbed == caught0; w += 0.1f)
                            {
                                var mote = boss.MoteNow;
                                if (mote.HasValue) bossFm.Teleport(mote.Value + Vector3.up * 0.1f, local.transform.rotation);
                                yield return new WaitForSeconds(0.1f);
                            }
                            bossFm.Teleport(nearAt + Vector3.up * 0.1f, local.transform.rotation);
                            for (float w = 0f; w < 12f && boss.RolesResolved == resolved0; w += 0.2f) { hugHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                            Log("boss role mechanics", "spread " + spread + " hit " + spreadHit + ", soak " + soak + " resolved " + soakDone + " (held " + boss.SoaksHeld + "), tether " + tether + " strained " + strained + ", motes caught " + (boss.MotesAbsorbed - caught0) + " arrived " + (boss.MotesArrived - arrived0) + ", empowered " + boss.EmpowerStacks,
                                spread && spreadHit && soak && soakDone && tether && strained && intercept && boss.MotesAbsorbed > caught0 && (boss.MotesArrived == arrived0 || boss.EmpowerStacks > 0));
                            boss.ServerDebugClearEmpower();
                            hugHp.ServerSetFraction(1f);

                            var kinds = new[] { GimmickKind.Quadrants, GimmickKind.Lanes, GimmickKind.ClosingWalls, GimmickKind.TileSequence };
                            string gimmicks = "";
                            bool allRan = true;
                            int zoneHits0 = boss.ZoneHits;
                            foreach (var kind in kinds)
                            {
                                for (float w = 0f; w < 6f && (boss.GimmickRunning || boss.IsStunned || boss.Immune || boss.Dashing); w += 0.2f) yield return new WaitForSeconds(0.2f);
                                int zones0 = boss.ZonesResolved;
                                bossFm.Teleport(nearAt + Vector3.up * 0.1f, local.transform.rotation);
                                bool cast = boss.ServerDebugGimmick(kind);
                                for (float w = 0f; w < 14f && boss.GimmickRunning; w += 0.2f) { if (hugHp.Fraction < 0.5f) hugHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                                bool ran = cast && boss.ZonesResolved > zones0 && !boss.GimmickRunning;
                                allRan &= ran;
                                gimmicks += kind + " " + ran + " (" + (boss.ZonesResolved - zones0) + " zones), ";
                            }
                            hugHp.ServerSetFraction(1f);
                            Log("boss arena gimmicks", gimmicks + "hits on a player who stood still " + (boss.ZoneHits - zoneHits0) + ", gimmicks " + boss.GimmicksCast, allRan && boss.ZoneHits > zoneHits0);
                        }

                        {
                            for (float w = 0f; w < 5f && (boss.IsStunned || boss.Immune || boss.Dashing); w += 0.2f) yield return new WaitForSeconds(0.2f);
                            var bp = boss.transform.position;
                            var front = bp + Flat3(boss.transform.forward).normalized * 3f;
                            bossFm.Teleport(front + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(bp - front)));
                            yield return new WaitForSeconds(0.1f);
                            bool swung = false; float drift = 999f; var sdir = Vector3.zero;
                            for (int tries = 0; tries < 6 && !swung; tries++)
                            {
                                swung = boss.ServerDebugSwing();
                                if (!swung) yield return new WaitForSeconds(0.3f);
                            }
                            if (swung)
                            {
                                sdir = boss.StrikeDirection;
                                var side = bp + Quaternion.Euler(0f, 100f, 0f) * sdir * 3f;
                                bossFm.Teleport(side + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(bp - side)));
                                yield return new WaitForSeconds(0.3f);
                                if (boss.WindingSwing) drift = Vector3.Angle(Flat3(boss.transform.forward), Flat3(sdir));
                                else drift = 0f;
                            }
                            Log("boss swing locked", boss.GetType().Name + " swung " + swung + ", turned " + drift.ToString("F1") + " deg toward you mid wind-up", swung && drift < 3f);
                        }
                        hugHp.ServerSetFraction(1f);
                    }
                    boss.Dormant = wasAsleep;
                }
                Art.ExitPortal.LocalRode = false;
                boss.Health.ServerDamage(1e6f, boss.transform.position);
                yield return new WaitForSeconds(1f);
                var phase = DungeonDirector.Instance.Phase.Value;
                Log("boss kill -> phase", phase.ToString(), phase == RunPhase.FloorCleared);

                var deed = boss.Deed;
                int eulogy = UI.Journal.EulogyFor((int)deed);
                Log("boss last words", boss.DisplayName + ": deed " + Progression.Deeds.Has(deed) + ", eulogy page " + (eulogy < 0 ? "none for a Warden" : UI.Journal.Has(eulogy).ToString()),
                    Progression.Deeds.Has(deed) && (eulogy < 0 || UI.Journal.Has(eulogy)));

                yield return new WaitForSeconds(2f);
                bool stillHere = DungeonDirector.Instance.Phase.Value == RunPhase.FloorCleared;

                var clearedLife = NetworkPlayer.Local.GetComponent<PlayerLife>();
                NetworkPlayer.Local.GetComponent<Health>().ServerDamage(1e6f, NetworkPlayer.Local.transform.position);
                yield return null;
                bool clearedDown = clearedLife.Downed.Value;
                yield return new WaitForSeconds(5.5f);
                Log("cleared floor picks you up", "down " + clearedDown + ", then down " + clearedLife.Downed.Value, !clearedLife.Downed.Value);
                DungeonDirector.Instance.ServerDebugGatherAtExit();
                Log("exit at will", "waited without leaving " + stillHere, stillHere);
            }

            float campBy = Time.time + 20f;

            bool rodeLift = Art.ExitPortal.LocalRode;
            while (net.IsServer && DungeonDirector.Instance.Phase.Value != RunPhase.Lobby && Time.time < campBy) { rodeLift |= Art.ExitPortal.LocalRiding; yield return null; }
            rodeLift |= Art.ExitPortal.LocalRode;
            yield return new WaitForSeconds(1f);
            if (net.IsServer && local != null)
                Log("grave lift ride", "rode up " + rodeLift + ", free at camp " + !local.GetComponent<FirstPersonMotor>().Pinned, rodeLift && !local.GetComponent<FirstPersonMotor>().Pinned);
            if (net.IsServer && local != null)
            {
                var dc = DungeonDirector.Instance;
                var pc = local.GetComponent<PlayerProgress>();
                Log("camp between floors", "in camp " + DungeonDirector.InLobby + ", next floor " + (dc.NextDepth.Value + 1) + ", kills kept " + pc.Kills.Value + ", gold " + pc.Gold.Value,
                    DungeonDirector.InLobby && dc.RunInProgress && dc.NextDepth.Value == 1 && pc.Kills.Value > 0);

                {
                    var slotsT = FindObjectsByType<SlotMachine>(FindObjectsSortMode.None).FirstOrDefault();
                    var bjT = FindObjectsByType<BlackjackTable>(FindObjectsSortMode.None).FirstOrDefault();
                    var catT = FindObjectsByType<CampCat>(FindObjectsSortMode.None).FirstOrDefault();
                    var gp = local.GetComponent<PlayerProgress>();
                    var gm = local.GetComponent<FirstPersonMotor>();
                    gp.ServerAddGold(200);
                    bool slotOk = false, bjOk = false;
                    if (slotsT != null)
                    {
                        gm.Teleport(slotsT.transform.position + slotsT.transform.forward * 1.4f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.3f);
                        int g0 = gp.Gold.Value;
                        slotsT.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        int delta = gp.Gold.Value - g0;
                        slotOk = delta == -SlotMachine.Stake || delta > 0;
                    }
                    if (bjT != null)
                    {
                        gm.Teleport(bjT.transform.position + bjT.transform.forward * 1.3f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.3f);
                        int g0 = gp.Gold.Value;
                        bjT.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        bool seated = BlackjackTable.LocalOpen;

                        bjT.DealRpc(local.NetworkObject, 40);
                        yield return new WaitForSeconds(0.3f);
                        bool dealt = gp.Gold.Value != g0;
                        bjT.InsuranceRpc(local.NetworkObject, false);
                        bjT.StandRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        int g1 = gp.Gold.Value;
                        bjT.DealRpc(local.NetworkObject, 15);
                        yield return new WaitForSeconds(0.3f);
                        bool again = gp.Gold.Value != g1;
                        bjT.InsuranceRpc(local.NetworkObject, false);
                        bjT.StandRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);

                        int g2 = gp.Gold.Value;
                        bjT.ServerDebugDeal(gp, 20, new byte[] { 7, 20, 9, 6 });
                        bjT.SplitRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.2f);
                        bool split = bjT.ServerHandCount(gp) == 2 && gp.Gold.Value == g2 - 40;
                        bjT.StandRpc(local.NetworkObject);
                        bjT.StandRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.2f);
                        bool splitDone = bjT.ServerPhase(gp) == BlackjackTable.Phase.Done;

                        int g3 = gp.Gold.Value;
                        bjT.ServerDebugDeal(gp, 20, new byte[] { 4, 18, 8, 6 });
                        bjT.DoubleRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.2f);
                        bool doubled = bjT.ServerPhase(gp) == BlackjackTable.Phase.Done && (gp.Gold.Value == g3 - 40 || gp.Gold.Value == g3 || gp.Gold.Value == g3 + 40);
                        Log("blackjack rules", "seated " + seated + ", dealt " + dealt + ", deal again " + again + ", split " + split + "/" + splitDone + ", double " + doubled,
                            seated && dealt && again && split && splitDone && doubled);
                        bjOk = seated && dealt && again;

                        bjT.InsuranceRpc(local.NetworkObject, false);
                        bjT.StandRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.2f);
                        gp.ServerAddGold(600);
                        bjT.DealRpc(local.NetworkObject, 500);
                        yield return new WaitForSeconds(0.3f);
                        int stake = bjT.ServerStake(gp);
                        bjT.InsuranceRpc(local.NetworkObject, false);
                        bjT.StandRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        Log("blackjack limits", "a 500 bet staked " + stake + " (no table limit)", stake == 500);
                    }
                    int solid = 0;
                    foreach (var bc in FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)) if (bc.GetComponent<MeshRenderer>() != null && bc.GetComponentInParent<Unity.Netcode.NetworkObject>() == null) solid++;
                    bool catOk = false;
                    if (catT != null)
                    {
                        var cprog = local.GetComponent<PlayerProgress>();
                        float max0 = local.GetComponent<Health>().Max.Value;
                        gm.Teleport(catT.transform.position + Vector3.back * 0.8f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return null;
                        catT.PickUpRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        bool peed = cprog.CatPeed.Value && local.GetComponent<Health>().Max.Value < max0 - 0.5f;
                        yield return new WaitForSeconds(2.6f);
                        gm.Teleport(catT.transform.position + Vector3.back * 0.8f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return null;
                        catT.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.2f);
                        catT.PickUpRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        catOk = !peed && cprog.CatWhisker.Value;
                        Log("cat verdict", "unpetted pick-up punished " + peed + ", petted pick-up whisker " + cprog.CatWhisker.Value, catOk);
                        cprog.CatPeed.Value = false;
                        cprog.CatWhisker.Value = false;

                        yield return new WaitForSeconds(2.6f);
                        var catHp = catT.GetComponent<Health>();
                        catHp.ServerDamage(10f, local.transform.position, local.NetworkObjectId);
                        yield return new WaitForSeconds(0.3f);
                        bool fled = catT.FleeEnd.Value > NetworkManager.Singleton.ServerTime.Time;
                        gm.Teleport(catT.transform.position + Vector3.back * 0.8f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return null;
                        bool whiskerBefore = cprog.CatWhisker.Value;
                        catT.PickUpRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        Log("cat struck", "fled " + fled + ", unhurt " + (catHp.Current.Value >= catHp.Max.Value) + ", refused " + (catT.HeldBy.Value == ulong.MaxValue && cprog.CatWhisker.Value == whiskerBefore && !cprog.CatPeed.Value),
                            fled && catHp.Current.Value >= catHp.Max.Value && catT.HeldBy.Value == ulong.MaxValue && !cprog.CatPeed.Value);
                    }
                    Log("camp folk", FindObjectsByType<UI.CampChatter>(FindObjectsSortMode.None).Length + " chatter, figures " +
                        (GameObject.Find("Smith") != null) + "/" + (GameObject.Find("Priest") != null) + "/" + (GameObject.Find("Tailor") != null) + "/" + (GameObject.Find("Driver") != null),
                        FindObjectsByType<UI.CampChatter>(FindObjectsSortMode.None).Length == 1 && GameObject.Find("Smith") != null && GameObject.Find("Driver") != null);
                    Log("tent games and the cat", "slots " + slotOk + ", blackjack " + bjOk + ", cat " + (catT != null) + ", solid props " + solid, slotOk && bjOk && catT != null && solid > 10);
                    gm.Teleport(Lobby.Origin + Vector3.up * 0.1f, local.transform.rotation);
                }
                Log("camp stations", FindObjectsByType<Anvil>(FindObjectsSortMode.None).Length + " anvil, " +
                    FindObjectsByType<MysteryCoffer>(FindObjectsSortMode.None).Length + " coffer, " + FindObjectsByType<Gong>(FindObjectsSortMode.None).Length + " gong",
                    FindObjectsByType<Anvil>(FindObjectsSortMode.None).Length == 1 && FindObjectsByType<Gong>(FindObjectsSortMode.None).Length == 1);

                {
                    var progress = pc;
                    var motor = local.GetComponent<FirstPersonMotor>();

                    var anvil = FindObjectsByType<Anvil>(FindObjectsSortMode.None).FirstOrDefault();
                    if (anvil != null)
                    {
                        float attBefore = progress.Value(Core.StatType.ATT);
                        progress.ServerAddEmbers(Anvil.Cost(0) + Anvil.Cost(1));
                        var ap = anvil.transform.position + anvil.transform.forward * 1.6f + Vector3.up * 0.1f;
                        motor.Teleport(ap, Quaternion.LookRotation(-anvil.transform.forward));
                        yield return new WaitForSeconds(0.2f);
                        progress.TemperRpc();
                        yield return new WaitForSeconds(0.2f);
                        progress.TemperRpc();
                        yield return new WaitForSeconds(0.3f);
                        Log("anvil", "weapon +" + progress.WeaponLevel.Value + ", ATT " + attBefore + " -> " + progress.Value(Core.StatType.ATT) + ", embers left " + progress.Embers.Value,
                            progress.WeaponLevel.Value == 2 && progress.Value(Core.StatType.ATT) > attBefore);

                    var ddef = local.GetComponent<Health>().Defense;
                    var gearDrop = GearDrop.ServerSpawn(new GearItem(GearId.OssuaryPlate, 1, 0), local.OwnerClientId, local.transform.position + local.transform.forward * 1.2f);
                    yield return new WaitForSeconds(0.2f);
                    int packBefore = progress.BagCount;
                    var armorBefore = progress.Armor.Value;
                    gearDrop.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.2f);

                    bool intoPack = armorBefore.IsEmpty ? (progress.BagCount == packBefore && progress.Armor.Value.Id == (byte)GearId.OssuaryPlate)
                        : (progress.BagCount == packBefore + 1 && progress.Armor.Value.Equals(armorBefore));
                    Log("pickup to pack", (armorBefore.IsEmpty ? "empty slot, now wearing " + Gear.Name(progress.Armor.Value) : "pack " + packBefore + " -> " + progress.BagCount + ", worn unchanged " + progress.Armor.Value.Equals(armorBefore)), intoPack);
                    progress.BagEquipRpc(progress.BagCount - 1);
                    yield return new WaitForSeconds(0.2f);
                    Log("gear equip", "armor " + Gear.Name(progress.Armor.Value) + ", DEF " + ddef + " -> " + local.GetComponent<Health>().Defense,
                        progress.Armor.Value.Kind == GearId.OssuaryPlate && local.GetComponent<Health>().Defense > ddef);

                    var anvilJ = FindObjectsByType<Anvil>(FindObjectsSortMode.None).FirstOrDefault();
                    var keepJ = local.transform.position;
                    if (anvilJ != null) motor.Teleport(anvilJ.transform.position + anvilJ.transform.forward * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                    int embersBefore = progress.Embers.Value;
                    var junk = GearDrop.ServerSpawn(new GearItem(GearId.Bloodstone, 0, 0), local.OwnerClientId, local.transform.position + local.transform.forward * 1.2f);
                    yield return new WaitForSeconds(0.2f);
                    junk.ScrapRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.2f);
                    Log("gear scrap", "embers " + embersBefore + " -> " + progress.Embers.Value, progress.Embers.Value > embersBefore);
                    {
                        progress.ServerStow(new GearItem(GearId.LuckyKnucklebone, 0, 0));
                        yield return new WaitForSeconds(0.1f);
                        int e0 = progress.Embers.Value, n0 = progress.BagCount;
                        progress.BagScrapRpc(n0 - 1);
                        yield return new WaitForSeconds(0.2f);
                        Log("scrap at the anvil", "pack " + n0 + " -> " + progress.BagCount + ", embers " + e0 + " -> " + progress.Embers.Value,
                            progress.BagCount == n0 - 1 && progress.Embers.Value > e0);
                    }
                    motor.Teleport(keepJ, local.transform.rotation);
                    yield return new WaitForSeconds(0.1f);

                    var mStock = Shop.For(local.OwnerClientId, Shop.Vendor.Merchant);
                    var sStock = Shop.For(local.OwnerClientId, Shop.Vendor.Smith);
                    var hStock = Shop.For(local.OwnerClientId, Shop.Vendor.Shrine);
                    var yStock = Shop.For(local.OwnerClientId, Shop.Vendor.Runewright);
                    bool split = !mStock.Any(it => it.Kind == Shop.ItemKind.Relic || (it.Kind == Shop.ItemKind.Gear && Gear.SlotOf(it.Gear.Kind) != GearSlot.Charm) || it.Kind == Shop.ItemKind.Sigil || it.Kind == Shop.ItemKind.Embers)
                        && sStock.Any(it => it.Kind == Shop.ItemKind.Gear) && !sStock.Any(it => it.Kind == Shop.ItemKind.Sigil) && sStock.Any(it => it.Kind == Shop.ItemKind.Embers)
                        && yStock.Any(it => it.Kind == Shop.ItemKind.Sigil)
                        && hStock.Count(it => it.Kind == Shop.ItemKind.Relic) == 2 && hStock.Any(it => it.Name == "Holy Water") && !mStock.Any(it => it.Name == "Holy Water");
                    Log("vendors", "merchant " + mStock.Length + ", smith " + sStock.Length + ", shrine " + hStock.Length + ", runewright " + yStock.Length + " items", split);
                    {
                        int pendants = mStock.Count(it => it.Kind == Shop.ItemKind.Gear && Gear.SlotOf(it.Gear.Kind) == GearSlot.Charm);
                        bool smithArmour = sStock.Where(it => it.Kind == Shop.ItemKind.Gear).All(it => Gear.SlotOf(it.Gear.Kind) == GearSlot.Armor);
                        Log("pendants", "Silas sells " + pendants + " pendants, Hobb's gear is armour " + smithArmour, pendants == 2 && smithArmour);
                    }

                    var silas = FindObjectsByType<CampFolk>(FindObjectsSortMode.None).FirstOrDefault(f => f.Who.Value == (byte)FolkId.Silas);
                    if (silas != null)
                    {
                        int potionBefore = mStock[0].Price;
                        var silasHp = silas.GetComponent<Health>();
                        silasHp.ServerDamage(30f, local.transform.position, local.NetworkObjectId);
                        yield return new WaitForSeconds(0.3f);
                        int grudge = progress.Grudge(FolkId.Silas);
                        int potionAfter = Shop.For(local.OwnerClientId, Shop.Vendor.Merchant)[0].Price;
                        bool unhurt = silasHp.Current.Value >= silasHp.Max.Value;
                        motor.Teleport(Lobby.MerchantSpot + Vector3.right * 2.4f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.2f);
                        progress.ServerAddGold(200);
                        progress.AmendsRpc(Shop.Vendor.Merchant);
                        yield return new WaitForSeconds(0.3f);
                        Log("struck folk", "grudge " + grudge + ", potion " + potionBefore + " -> " + potionAfter + ", unhurt " + unhurt + ", after amends grudge " + progress.Grudge(FolkId.Silas),
                            grudge == 1 && potionAfter > potionBefore && unhurt && progress.Grudge(FolkId.Silas) == 0);
                    }
                    else Log("struck folk", "no camp folk spawned", false);

                    {
                        var flMe = NetworkPlayer.Local;
                        var flMotor = flMe.GetComponent<Player.FirstPersonMotor>();
                        var flSeats = Lobby.LogSeats();
                        var flNear = flSeats[0].at - flSeats[0].face * 0.9f;
                        flNear.y = Lobby.Origin.y + 0.1f;
                        flMotor.Teleport(flNear, Quaternion.LookRotation(flSeats[0].face));
                        bool flBot = Player.FirstPersonMotor.BotControl;
                        Player.FirstPersonMotor.BotControl = true;
                        yield return null;
                        yield return null;
                        bool flPrompted = Player.CampSeat.Prompt != null;
                        UI.Binds.BotPress(UI.Bind.Use);
                        yield return new WaitForSeconds(0.5f);
                        bool flSat = Player.CampSeat.SeatedLocal && flMotor.Pinned && Vector3.Distance(flMe.transform.position, flSeats[0].at) < 0.2f;
                        UI.Binds.BotPress(UI.Bind.Use);
                        yield return new WaitForSeconds(0.3f);
                        bool flStood = !Player.CampSeat.SeatedLocal && !flMotor.Pinned;
                        Player.FirstPersonMotor.BotControl = flBot;
                        bool flClear = true;
                        foreach (var (at, _) in flSeats)
                            if (Lobby.InTavern(at) || Vector3.Distance(new Vector3(at.x, 0f, at.z), new Vector3(Lobby.TentCenter.x, 0f, Lobby.TentCenter.z)) < Lobby.TentRadius + 0.6f) flClear = false;
                        Log("fire logs", "seats " + flSeats.Length + ", prompt " + flPrompted + ", sat " + flSat + ", stood " + flStood + ", clear of tavern and tent " + flClear,
                            flSeats.Length == 12 && flPrompted && flSat && flStood && flClear);
                    }

                    {
                        Physics.SyncTransforms();
                        var cpFoot = Lobby.Footprints;
                        var cpHits = new System.Collections.Generic.List<string>();
                        string Where(Props.Footprint f) => f.What + " (" + (f.At.x - Lobby.Origin.x).ToString("F1") + ", " + (f.At.z - Lobby.Origin.z).ToString("F1") + ")";
                        var cpAll = new System.Collections.Generic.List<Props.Footprint>(cpFoot);
                        foreach (var (kind, at) in Lobby.CampBreakables)
                            cpAll.Add(new Props.Footprint { At = at, Half = Vector2.one * (kind == Breakable.Kind.Crate ? 0.42f : 0.34f), Height = 1f, What = kind.ToString() });
                        for (int i = 0; i < cpAll.Count; i++)
                            for (int j = i + 1; j < cpAll.Count; j++)
                                if (Props.Overlap(cpAll[i], cpAll[j], 0.04f)) cpHits.Add(Where(cpAll[i]) + " x " + Where(cpAll[j]));
                        foreach (var f in cpFoot)
                        {
                            float low = 0.15f, high = f.Height * 0.85f;
                            var half = new Vector3(f.Half.x * 0.85f, (high - low) / 2f, f.Half.y * 0.85f);
                            foreach (var c in Physics.OverlapBox(f.At + Vector3.up * (low + high) / 2f, half, Quaternion.Euler(0f, f.Yaw, 0f), ~0, QueryTriggerInteraction.Ignore))
                            {
                                if (c.name.StartsWith("LobbyDressing") || c.GetComponentInParent<NetworkPlayer>() != null || c.GetComponentInParent<CampFolk>() != null || c.GetComponentInParent<CampCat>() != null) continue;
                                cpHits.Add(Where(f) + " in " + c.name + (c.transform.parent != null ? "/" + c.transform.parent.name : ""));
                            }
                        }
                        foreach (var (who, at) in Lobby.FolkBodies)
                        {
                            var body = new Props.Footprint { At = at, Half = Vector2.one * 0.3f, Height = 1.8f, What = who.ToString() };
                            foreach (var f in cpAll)
                                if (Props.Overlap(body, f, 0.02f)) cpHits.Add(Where(f) + " x " + who);
                        }
                        foreach (var hit in cpHits) Debug.Log("[Smoke] camp clutter: " + hit);
                        Log("camp props clear", cpFoot.Count + " crates and barrels, " + cpHits.Count + " clipping" + (cpHits.Count > 0 ? ": " + string.Join("; ", cpHits.GetRange(0, Mathf.Min(6, cpHits.Count))) : ""),
                            cpFoot.Count > 0 && cpHits.Count == 0);
                    }

                    {
                        var rgLife = local.GetComponent<PlayerLife>();
                        rgLife.ServerGrantReviveGrace();
                        float rgDealt = rgLife.Health.ServerDamage(10f, local.transform.position + Vector3.forward);
                        rgLife.ServerDebugInvulnerable(0f);
                        bool rgRoof = Physics.Raycast(Lobby.TentCenter + Vector3.up * 9f, Vector3.down, out var rgHit, 9f) && rgHit.point.y > Lobby.TentCenter.y + 3f;
                        var rgGate = Lobby.Origin + new Vector3(0f, 9f, Lobby.Radius - 1f);
                        bool rgWall = Physics.Raycast(rgGate, Vector3.forward, out var rgGateHit, 8f) && rgGateHit.collider.name == "GateBarrier";
                        Log("revive grace and tent roof", "hit after a revive dealt " + rgDealt.ToString("F1") + ", tent roof solid " + rgRoof + (rgRoof ? " at " + (rgHit.point.y - Lobby.TentCenter.y).ToString("F1") + " m" : "") + ", gate wall at 9 m " + rgWall,
                            rgDealt <= 0.01f && rgRoof && rgWall);
                    }

                    {
                        World.FolkRounds.StayHome = false;
                        var walkers = new System.Collections.Generic.List<World.FolkId>(World.FolkRounds.Walkers);
                        bool bodiesFollow = true;
                        foreach (var who in walkers)
                        {
                            World.FolkRounds.DebugArrive(who);
                            yield return new WaitForSeconds(0.15f);
                            var fig = Art.FolkIdle.Of(who);
                            CampFolk body = null;
                            foreach (var cf in FindObjectsByType<CampFolk>(FindObjectsSortMode.None)) if (cf.Who.Value == (byte)who) body = cf;
                            if (fig == null || body == null) { bodiesFollow = false; continue; }
                            var gap = fig.transform.position - body.transform.position; gap.y = 0f;
                            if (gap.magnitude > 0.6f) bodiesFollow = false;
                        }

                        bool followsSilas = true;
                        if (walkers.Contains(World.FolkId.Silas))
                        {
                            World.FolkRounds.DebugArrive(World.FolkId.Silas);
                            yield return new WaitForSeconds(0.15f);
                            var silasNow = World.FolkPlaces.Now(World.FolkId.Silas);
                            followsSilas = Shop.InReach(Shop.Vendor.Merchant, silasNow + Vector3.right * 1.5f) && !Shop.InReach(Shop.Vendor.Merchant, Lobby.MerchantSpot + Vector3.right * 2.4f);
                        }
                        Log("trade follows the person", "Silas away on rounds: reach by him and not at his stall " + followsSilas, followsSilas);

                        if (walkers.Contains(World.FolkId.Silas))
                        {
                            World.FolkRounds.DebugArrive(World.FolkId.Silas, 0.5f);
                            yield return new WaitForSeconds(0.1f);
                            dc.ServerHoldFolk(World.FolkId.Silas, local.OwnerClientId, true);
                            var heldAt = World.FolkPlaces.Now(World.FolkId.Silas);
                            yield return new WaitForSeconds(1.2f);
                            var heldNow = World.FolkPlaces.Now(World.FolkId.Silas);
                            dc.ServerHoldFolk(World.FolkId.Silas, local.OwnerClientId, false);
                            yield return new WaitForSeconds(1.2f);
                            var freed = World.FolkPlaces.Now(World.FolkId.Silas);
                            bool still = Vector3.Distance(heldAt, heldNow) < 0.05f, walksOn = Vector3.Distance(heldNow, freed) > 0.5f;
                            Log("folk hold still", "held moved " + Vector3.Distance(heldAt, heldNow).ToString("F2") + " m, after release " + Vector3.Distance(heldNow, freed).ToString("F2") + " m, held bit cleared " + !dc.IsFolkHeld(World.FolkId.Silas),
                                still && walksOn && !dc.IsFolkHeld(World.FolkId.Silas));
                        }
                        World.FolkRounds.DebugShift = 0;
                        World.FolkRounds.StayHome = true;
                        int named = 0; foreach (var f in Art.FolkIdle.All) if (f != null && !string.IsNullOrEmpty(f.DisplayName)) named++;
                        Log("camp folk rounds", "walkers " + walkers.Count + " (" + string.Join(", ", walkers) + "), bodies follow " + bodiesFollow + ", named figures " + named,
                            walkers.Count >= 4 && bodiesFollow && named >= 10);
                        yield return new WaitForSeconds(0.2f);
                    }

                    motor.Teleport(Lobby.YardSpot + Vector3.right * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                    progress.ServerAddGold(400);
                    var yard = Shop.For(local.OwnerClientId, Shop.Vendor.Yard);
                    int drillIdx = System.Array.FindIndex(yard, it => it.Kind == Shop.ItemKind.Drill && it.Stat == Core.StatType.ATT);
                    if (drillIdx >= 0)
                    {
                        float drillAtt = progress.Value(Core.StatType.ATT);
                        int priceBefore = yard[drillIdx].Price;
                        progress.BuyRpc(Shop.Vendor.Yard, drillIdx);
                        yield return new WaitForSeconds(0.3f);
                        int priceAfter = Shop.For(local.OwnerClientId, Shop.Vendor.Yard)[drillIdx].Price;
                        Log("drills", "ATT " + drillAtt + " -> " + progress.Value(Core.StatType.ATT) + ", price " + priceBefore + " -> " + priceAfter,
                            progress.Value(Core.StatType.ATT) > drillAtt && priceAfter > priceBefore);
                    }
                    else Log("drills", "no drill board at camp", false);

                    bool leftReach = Shop.InReach(Shop.Vendor.Carriage, Lobby.CarriageAt + new Vector3(-2.1f, 0f, 2.2f));
                    bool rightReach = Shop.InReach(Shop.Vendor.Carriage, Lobby.CarriageAt + new Vector3(2.1f, 0f, 2.6f));
                    bool notFromSeats = !Shop.InReach(Shop.Vendor.Carriage, CarriageRide.Instance != null ? CarriageRide.Instance.SeatGround(1) : Lobby.CarriageAt);
                    Log("corwin reach", "left " + leftReach + ", right " + rightReach + ", not from the seats " + notFromSeats, leftReach && rightReach && notFromSeats);
                    motor.Teleport(Lobby.CarriageAt + new Vector3(2.2f, 0.1f, 2.2f), local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                    progress.ServerAddGold(400);
                    var cart = Shop.For(local.OwnerClientId, Shop.Vendor.Carriage);
                    int saltIdx = System.Array.FindIndex(cart, it => it.Kind == Shop.ItemKind.Salts);
                    if (saltIdx >= 0)
                    {
                        progress.BuyRpc(Shop.Vendor.Carriage, saltIdx);
                        yield return new WaitForSeconds(0.3f);
                        bool hadSalts = progress.Salts.Value;
                        var lifeS = local.GetComponent<PlayerLife>();
                        var hS = local.GetComponent<Health>();
                        for (int k = 0; k < 3 && !lifeS.Downed.Value; k++) { hS.ServerDamage(hS.Max.Value * 5f, local.transform.position + Vector3.forward); yield return new WaitForSeconds(0.2f); }
                        bool wentDown = lifeS.Downed.Value;
                        for (float t = 0f; t < 7f && lifeS.Downed.Value; t += 0.2f) yield return new WaitForSeconds(0.2f);
                        Log("smelling salts", "bought " + hadSalts + ", went down " + wentDown + ", up again " + !lifeS.Downed.Value + " at " + Mathf.RoundToInt(hS.Fraction * 100f) + "%, used " + !progress.Salts.Value,
                            hadSalts && wentDown && !lifeS.Downed.Value && !progress.Salts.Value);
                        hS.ServerSetFraction(1f);
                    }
                    else Log("smelling salts", "Corwin sells none", false);

                    motor.Teleport(Lobby.ShrineSpot + Vector3.left * 2.4f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                    progress.ServerAddGold(300);
                    var shrineStock = Shop.For(local.OwnerClientId, Shop.Vendor.Shrine);
                    int prayerIdx = System.Array.FindIndex(shrineStock, it => it.Kind == Shop.ItemKind.Prayer);
                    if (prayerIdx >= 0)
                    {
                        progress.BuyRpc(Shop.Vendor.Shrine, prayerIdx);
                        yield return new WaitForSeconds(0.3f);
                        bool prayed = progress.PrayedFor.Value;
                        var ph = local.GetComponent<Health>();

                        int blows = 0;
                        for (; blows < 3 && progress.PrayedFor.Value; blows++)
                        {
                            ph.ServerSetFraction(1f);
                            ph.ServerDamage(ph.Max.Value * 5f, local.transform.position + Vector3.forward);
                            yield return new WaitForSeconds(0.2f);
                        }
                        bool caught = ph.Current.Value >= 0.5f && !local.GetComponent<PlayerLife>().Downed.Value && !progress.PrayedFor.Value;
                        Log("paid prayer", "bought " + prayed + ", killing blow left " + ph.Current.Value.ToString("F0") + " hp, spent " + !progress.PrayedFor.Value +
                            " (blows " + blows + ", shield " + ph.Shield.Value.ToString("F0") + ", whisker " + progress.CatWhisker.Value + ")", prayed && caught);
                        ph.ServerSetFraction(1f);
                    }
                    else Log("paid prayer", "not on sale at the shrine", false);

                    var mpos = Lobby.AnvilSpot;
                    motor.Teleport(mpos + Vector3.left * 2.4f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                    progress.ServerAddGold(500);
                    int goldNow = progress.Gold.Value;
                    var stock = sStock;
                    int gearIndex = System.Array.FindIndex(stock, it => it.Kind == Shop.ItemKind.Gear);
                    int dropsBeforeBuy = FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
                    progress.BuyRpc(Shop.Vendor.Smith, gearIndex);
                    yield return new WaitForSeconds(0.3f);
                    Log("shop gear", "bought " + stock[gearIndex].Name + " for " + stock[gearIndex].Price + ", gold " + goldNow + " -> " + progress.Gold.Value + ", sold-out: " + progress.CannotBuyReason(Shop.Vendor.Smith, gearIndex),
                        progress.Gold.Value == goldNow - stock[gearIndex].Price && FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length == dropsBeforeBuy + 1 && progress.CannotBuyReason(Shop.Vendor.Smith, gearIndex) == "Sold");

                    {
                        var flasksC = local.GetComponent<Flasks>();
                        int hpPot = System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Potion && r.Arg == 0);
                        int edge = System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Edge);
                        int calt = System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Caltrops);
                        progress.Parts.Value = 0;
                        string refused = progress.CannotCraftReason(hpPot);
                        while (flasksC.ServerTakeOne(Flasks.Kind.Health)) { }
                        progress.ServerAddPart(Part.Bone, 200); progress.ServerAddPart(Part.Cloth, 200); progress.ServerAddPart(Part.Iron, 200);
                        int potsBefore = flasksC.Count(Flasks.Kind.Health);
                        float craftAtt0 = progress.AttackMultiplier;
                        progress.CraftRpc((byte)hpPot);
                        progress.CraftRpc((byte)edge);
                        progress.CraftRpc((byte)calt);
                        yield return new WaitForSeconds(0.3f);
                        var r0 = Crafting.Recipes[hpPot]; var r1 = Crafting.Recipes[edge]; var r2 = Crafting.Recipes[calt];
                        bool spent = progress.PartCount(Part.Bone) == 200 - r0.Bone - r1.Bone - r2.Bone && progress.PartCount(Part.Iron) == 200 - r0.Iron - r1.Iron - r2.Iron;
                        Log("crafting", "refused with no parts: '" + refused + "', potion " + potsBefore + " -> " + flasksC.Count(Flasks.Kind.Health) + ", attack x" + craftAtt0.ToString("F3") + " -> x" + progress.AttackMultiplier.ToString("F3")
                            + ", caltrops " + progress.ToolCount(CraftKind.Caltrops) + " readied " + progress.ReadiedTool + ", parts spent " + spent,
                            refused != null && flasksC.Count(Flasks.Kind.Health) == potsBefore + 1 && progress.AttackMultiplier > craftAtt0 * 1.02f && progress.ToolCount(CraftKind.Caltrops) == 1
                            && progress.ReadiedTool == CraftKind.Caltrops && spent);
                        progress.Parts.Value = 0;
                    }

                    {
                        var lnp = local.GetComponent<NetworkPlayer>();
                        ushort bitsWas = lnp.LegacyBits.Value;
                        int caltL = System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Caltrops);
                        lnp.LegacyBits.Value = 0;
                        float radiusPlain = PetCompanion.FetchRadiusOf(lnp);
                        int capPlain = Crafting.ToolCap(progress);
                        lnp.LegacyBits.Value = (ushort)((1 << (int)Boon.Tinker) | (1 << (int)Boon.KeenCompanion));
                        float radiusKeen = PetCompanion.FetchRadiusOf(lnp);
                        int capTinker = Crafting.ToolCap(progress);
                        progress.Parts.Value = 0;
                        progress.ServerAddPart(Part.Iron, 600);
                        for (int n = 0; n < 9; n++) progress.CraftRpc((byte)caltL);
                        yield return new WaitForSeconds(0.4f);
                        int caltrops = progress.ToolCount(CraftKind.Caltrops);
                        string capReason = progress.CannotCraftReason(caltL);
                        bool boonsHeld = Legacy.Has(lnp, Boon.Tinker) && Legacy.Has(lnp, Boon.KeenCompanion) && !Legacy.Has(lnp, Boon.Packrat);
                        lnp.LegacyBits.Value = 0;
                        string capReasonPlain = progress.CannotCraftReason(caltL);
                        lnp.LegacyBits.Value = bitsWas;
                        progress.Parts.Value = 0;
                        Log("legacy boons", "pet radius " + radiusPlain + " -> " + radiusKeen + ", tool cap " + capPlain + " -> " + capTinker + ", caltrops crafted " + caltrops + " ('" + capReason + "', without Tinker '" + capReasonPlain + "'), bits read " + boonsHeld
                            + ", boons listed " + Legacy.All.Length,
                            Mathf.Approximately(radiusPlain, 8f) && Mathf.Approximately(radiusKeen, 12f) && capPlain == 5 && capTinker == 8 && caltrops == 8 && capReason == "Carrying 8" && capReasonPlain == "Carrying 5"
                            && boonsHeld && Legacy.All.Length == System.Enum.GetValues(typeof(Boon)).Length);
                    }

                    {
                        var dirH = World.DungeonDirector.Instance;

                        int nextWas = dirH.NextDepth.Value;
                        bool refusedMidRun = !dirH.RunInProgress || progress.CannotBringHeirloom(1) != null;
                        dirH.NextDepth.Value = 0;
                        bool campH = DungeonDirector.InLobby && !dirH.RunInProgress && refusedMidRun;

                        var trayWas = new System.Collections.Generic.List<(Loot.Relic r, int tier)>();
                        for (int ri = 0; ri < Loot.Relics.Count; ri++) if (progress.HasRelic((Loot.Relic)ri)) trayWas.Add(((Loot.Relic)ri, progress.RelicTier((Loot.Relic)ri)));
                        foreach (var (r, _) in trayWas) progress.ServerDebugRemoveRelic(r);
                        Loot.Relic heir = Loot.Relic.VampiricFang;
                        for (int ri = 0; ri < Loot.Relics.Count; ri++) if (!progress.HasRelic((Loot.Relic)ri) && Loot.Relics.Scales((Loot.Relic)ri) && !trayWas.Exists(t => t.r == (Loot.Relic)ri)) { heir = (Loot.Relic)ri; break; }
                        bool badRefused = !progress.ServerBringHeirloom(0) && !progress.ServerBringHeirloom(250);
                        bool brought = progress.ServerBringHeirloom((int)heir + 1);
                        bool carried = progress.HasRelic(heir) && progress.RelicTier(heir) == 0 && progress.HeirloomPending == (int)heir;
                        bool twice = !progress.ServerBringHeirloom((int)heir + 1);

                        progress.ServerDebugRemoveRelic(heir);
                        progress.ServerGrantHeirloom();
                        bool regranted = progress.HasRelic(heir) && progress.HeirloomPending == -1;
                        progress.ServerDebugRemoveRelic(heir);
                        progress.ServerDebugClearHeirloom();
                        bool heirGone = !progress.HasRelic(heir);
                        foreach (var (r, tier) in trayWas) for (int t = 0; t <= tier; t++) progress.ServerAddRelic(r);
                        dirH.NextDepth.Value = nextWas;
                        Log("heirloom", "camp (and refused mid-run) " + campH + ", " + heir + " brought " + brought + ", carried tier 0 " + carried + ", second refused " + twice + ", bad ids refused " + badRefused + ", regranted at run start " + regranted,
                            campH && brought && carried && twice && badRefused && regranted && heirGone);
                    }
                    var anvilAgain = FindObjectsByType<Anvil>(FindObjectsSortMode.None).First();
                    motor.Teleport(anvilAgain.transform.position + anvilAgain.transform.forward * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);

                    motor.Teleport(World.Lobby.RunewrightSpot + Vector3.back * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                    Log("ysolde reachable", "rune work by her stones " + progress.AtRunewright, progress.AtRunewright);

                    var barkeep = FindAnyObjectByType<TavernKeep>();
                    var band = FindAnyObjectByType<TavernBand>();
                    if (barkeep != null && band != null)
                    {
                        motor.Teleport(barkeep.transform.position + barkeep.transform.forward * 1.2f + Vector3.up * 0.1f, Quaternion.LookRotation(-barkeep.transform.forward));
                        yield return new WaitForSeconds(0.2f);
                        progress.ServerAddGold(100);
                        int g0 = progress.Gold.Value;
                        var deb = local.GetComponent<PlayerDebuffs>();
                        barkeep.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.7f);
                        int drunk1 = deb.Drunk;
                        barkeep.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.7f);
                        bool inside = Lobby.InTavern(barkeep.transform.position);
                        Log("tavern mead", "two horns: drunk " + drunk1 + " then " + deb.Drunk + " (" + PlayerDebuffs.DrunkName(deb.Drunk) + "), paid " + (g0 - progress.Gold.Value) + ", damage x" + deb.DamageMultiplier.ToString("F2") + ", bar inside the tavern " + inside,
                            drunk1 == 1 && deb.Drunk == 2 && g0 - progress.Gold.Value == 2 * TavernKeep.MeadPrice && deb.DamageMultiplier > 1.05f && inside);
                        deb.DrunkLevel.Value = 0;
                        int song0 = band.Song.Value;
                        motor.Teleport(band.transform.position + band.transform.forward * 1.4f + Vector3.up * 0.1f, Quaternion.LookRotation(-band.transform.forward));
                        yield return new WaitForSeconds(0.2f);
                        g0 = progress.Gold.Value;
                        band.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        Log("tavern band", "song " + song0 + " -> " + band.Song.Value + " (\"" + TavernBand.SongName(band.Song.Value) + "\"), paid " + (g0 - progress.Gold.Value),
                            band.Song.Value == (song0 + 1) % Art.TavernMusic.Songs.Length && g0 - progress.Gold.Value == TavernBand.Fee);

                        string songs = ""; bool allOk = true;
                        for (int si = 0; si < Art.TavernMusic.Songs.Length; si++)
                        {
                            var data = Art.TavernMusic.RenderNow(si);
                            float peak = 0f, rms = 0f;
                            if (data != null) { foreach (var v in data) { peak = Mathf.Max(peak, Mathf.Abs(v)); rms += v * v; } rms = Mathf.Sqrt(rms / data.Length); }
                            float secs = data != null ? data.Length / (float)Art.TavernMusic.Rate : 0f;
                            songs += Art.TavernMusic.Songs[si].Name + " " + secs.ToString("F0") + " s rms " + rms.ToString("F2") + "; ";
                            allOk &= data != null && secs > 20f && peak <= 1f && rms > 0.05f;
                        }
                        Log("tavern songs", songs, allOk);
                    }
                    else Log("tavern", "no barkeep or band at camp", false);

                    motor.Teleport(World.Lobby.RunewrightSpot + Vector3.back * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);

                    var emo = local.GetComponent<Emotes>();
                    emo.DebugEmote(Art.Emote.Cheer);
                    yield return new WaitForSeconds(0.3f);
                    Log("emote wheel", "cheer on the rig: " + (local.Rig != null ? local.Rig.EmoteNow.ToString() : "no rig") + ", wheel slices " + Emotes.Wheel.Length,
                        local.Rig != null && local.Rig.EmoteNow == Art.Emote.Cheer && Emotes.Wheel.Length == 12);

                    {
                        var vpad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
                        UnityEngine.InputSystem.InputSystem.QueueStateEvent(vpad, new UnityEngine.InputSystem.LowLevel.GamepadState { rightTrigger = 1f }.WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.South));
                        yield return null;
                        yield return null;
                        bool jumpHeld = UI.Binds.Held(UI.Bind.Jump), attack = UI.Binds.PrimaryHeld;
                        UI.Binds.Tick();
                        string hint = UI.Binds.Show("F");

                        var pm = FindFirstObjectByType<UI.PauseMenu>();
                        bool padMenu = false;
                        if (pm != null)
                        {
                            UnityEngine.InputSystem.InputSystem.QueueStateEvent(vpad, new UnityEngine.InputSystem.LowLevel.GamepadState());
                            yield return null;
                            UI.PauseMenu.SetOpen(true);
                            yield return null;
                            UnityEngine.InputSystem.InputSystem.QueueStateEvent(vpad, new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown));
                            yield return null; yield return null;
                            UnityEngine.InputSystem.InputSystem.QueueStateEvent(vpad, new UnityEngine.InputSystem.LowLevel.GamepadState());
                            yield return null;
                            UnityEngine.InputSystem.InputSystem.QueueStateEvent(vpad, new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.South));
                            yield return null; yield return null;
                            padMenu = pm.GuideShowing;
                            UnityEngine.InputSystem.InputSystem.QueueStateEvent(vpad, new UnityEngine.InputSystem.LowLevel.GamepadState());
                            yield return null;
                            UI.PauseMenu.SetOpen(false);
                        }
                        UnityEngine.InputSystem.InputSystem.RemoveDevice(vpad);
                        yield return null;
                        UI.Binds.Tick();
                        Log("gamepad", "A = jump " + jumpHeld + ", RT = attack " + attack + ", F prompt shows '" + hint + "', pause menu down+A opens the guide " + padMenu, jumpHeld && attack && hint == "X" && padMenu);
                    }

                    Log("daily seeds", "today d3 " + DungeonDirector.DailySeed(20261020, 3) + " again " + DungeonDirector.DailySeed(20261020, 3) + ", d4 " + DungeonDirector.DailySeed(20261020, 4) + ", tomorrow " + DungeonDirector.DailySeed(20261021, 3),
                        DungeonDirector.DailySeed(20261020, 3) == DungeonDirector.DailySeed(20261020, 3) && DungeonDirector.DailySeed(20261020, 3) != DungeonDirector.DailySeed(20261020, 4)
                        && DungeonDirector.DailySeed(20261020, 3) != DungeonDirector.DailySeed(20261021, 3) && DungeonDirector.DailySeed(20261020, 3) > 0);

                    {
                        var ed = DungeonDirector.Instance;
                        bool wasEndless = ed.EndlessRun.Value;
                        int offAct = DungeonDirector.Act(12);
                        ed.EndlessRun.Value = true;
                        int a10 = DungeonDirector.Act(10), a13 = DungeonDirector.Act(13), a19 = DungeonDirector.Act(19), a21 = DungeonDirector.Act(21);
                        string n12 = DungeonTheme.FloorName(12), n3 = DungeonTheme.FloorName(3);
                        float cap3 = DungeonDirector.EliteCapFor(3), cap12 = DungeonDirector.EliteCapFor(12), cap45 = DungeonDirector.EliteCapFor(45);
                        string lap3 = DungeonDirector.LapLine(3), lap32 = DungeonDirector.LapLine(32);
                        float cut25 = DungeonDirector.LapTallyCut(25), cut35 = DungeonDirector.LapTallyCut(35);
                        ed.EndlessRun.Value = wasEndless;
                        Log("endless laps", "elite cap " + cap3.ToString("F2") + "/" + cap12.ToString("F2") + "/" + cap45.ToString("F2") + ", tally cut " + cut25 + "/" + cut35 + ", off cap " + DungeonDirector.EliteCapFor(45).ToString("F2") + ", lap 4 '" + lap32 + "'",
                            Mathf.Approximately(cap3, 0.6f) && cap12 > 0.65f && cap45 <= 0.85f && lap3 == "" && lap32.Contains("Tallyman") && cut25 == 0f && cut35 > 0f
                            && Mathf.Approximately(DungeonDirector.EliteCapFor(45), 0.6f));
                        Log("endless descent", "off: floor 13 act " + offAct + "; on: acts " + a10 + "/" + a13 + "/" + a19 + "/" + a21 + ", floor 13 '" + n12 + "', floor 4 '" + n3 + "', laps " + DungeonDirector.Lap(9) + "/" + DungeonDirector.Lap(10) + "/" + DungeonDirector.Lap(25),
                            offAct == DungeonDirector.ActCount - 1 && a10 == 0 && a13 == 1 && a19 == 4 && a21 == 0 && n12.Contains("2nd time down") && !n3.Contains("time down")
                            && DungeonDirector.Lap(9) == 0 && DungeonDirector.Lap(10) == 1 && DungeonDirector.Lap(25) == 2);
                    }

                    {
                        Telegraph.ForceColorBlind = true;
                        var red = Telegraph.Accessible(Telegraph.Harm); var green = Telegraph.Accessible(Telegraph.Poison); var blue = Telegraph.Accessible(Telegraph.Friendly);
                        Telegraph.ForceColorBlind = false;
                        Log("colour-blind telegraphs", "harm " + red + ", poison " + green, red.b > 0.6f && green.b < 0.3f && green.r > 0.9f && blue == Telegraph.Friendly);
                    }

                    {
                        var rp = local.GetComponent<PlayerProgress>();
                        bool noRope = !rp.CanUseRope;
                        Log("climbing rope", "unusable without a rope or at camp " + noRope + ", retreat allowed here " + DungeonDirector.Instance.CanRetreat, noRope);
                    }

                    {
                        var tdd = DungeonDirector.Instance;
                        byte before = tdd.DifficultyIndex.Value;
                        tdd.SetDifficultyRpc((byte)Difficulty.TormentIndex);
                        bool shut = tdd.DifficultyIndex.Value < Difficulty.TormentIndex;
                        tdd.SetDifficultyRpc(before);
                        Log("torment locked", "asked for Torment, got " + Difficulty.Settings[tdd.DifficultyIndex.Value].Name + " first; locked " + shut, shut || Difficulty.TormentUnlocked);
                    }

                    Log("records", "test run beats nothing: " + (Progression.Records.SubmitRun(12345.0, 99, 999, 9999, true).Count == 0) + ", slab reads zeros " + (Progression.Records.Deepest == 0),
                        Progression.Records.SubmitRun(12345.0, 99, 999, 9999, true).Count == 0 && Progression.Records.Deepest == 0 && !Progression.Records.SubmitFloorTime(60f));

                    UI.Binds.Set(UI.Bind.Kick, UnityEngine.InputSystem.Key.K);
                    bool movedK = UI.Binds.KeyOf(UI.Bind.Kick) == UnityEngine.InputSystem.Key.K && UI.Binds.Show("V") == "K";
                    UI.Binds.Set(UI.Bind.Kick, UnityEngine.InputSystem.Key.Q);
                    bool swapped = UI.Binds.KeyOf(UI.Bind.AbilityQ) == UnityEngine.InputSystem.Key.K;
                    string rekeyed = UI.Binds.Rekey("Q  Blink  ·  V kick");
                    bool prose = UI.Binds.Rekey("KICK it (V) or bash") == "KICK it (Q) or bash";
                    UI.Binds.ResetAll();
                    Log("key rebinding", "kick K " + movedK + ", swap onto Q " + swapped + ", hint '" + rekeyed + "', reset " + UI.Binds.Label(UI.Bind.Kick) + "/" + UI.Binds.Label(UI.Bind.AbilityQ),
                        movedK && swapped && prose && rekeyed == "K  Blink  ·  Q kick" && !UI.Binds.AnyChanged);

                    float potBefore = progress.Potency(Classes.AbilitySlot.Q);
                    int sigilsBefore = progress.Sigils.Value;
                    progress.ServerAddSigil();
                    progress.ServerAddSigil();
                    progress.EmpowerRpc(0, false);
                    yield return new WaitForSeconds(0.2f);
                    progress.EmpowerRpc(0, true);
                    yield return new WaitForSeconds(0.2f);
                    Log("ability rank", "Q rank " + progress.RankQ.Value + ", sigils left " + progress.Sigils.Value + ", picks " + progress.Pick(Classes.AbilitySlot.Q, 1) + "/" + progress.Pick(Classes.AbilitySlot.Q, 2) + "/" + progress.Pick(Classes.AbilitySlot.Q, 3) + ", potency x" + potBefore.ToString("F2") + " -> x" + progress.Potency(Classes.AbilitySlot.Q).ToString("F2"),
                        progress.RankQ.Value == 3 && progress.Sigils.Value == sigilsBefore && progress.A(Classes.AbilitySlot.Q, 1) && progress.B(Classes.AbilitySlot.Q, 2) && progress.Pick(Classes.AbilitySlot.Q, 3) == 0
                        && progress.Potency(Classes.AbilitySlot.Q) > potBefore);

                    {
                        var farSpot = Lobby.MerchantSpot + Vector3.right * 2f;
                        var backTo = local.transform.position;
                        motor.Teleport(farSpot + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.2f);
                        bool campWide = Anvil.Near(local.transform.position) == null && Anvil.Reach(local.transform.position) != null && progress.AtRunewright;
                        int ultSigils = progress.Sigils.Value;
                        float rate0 = progress.UltChargeRate;
                        for (int i = 0; i < 5; i++) progress.ServerAddSigil();
                        progress.EmpowerUltRpc(false);
                        yield return new WaitForSeconds(0.2f);
                        progress.EmpowerUltRpc(true);
                        yield return new WaitForSeconds(0.2f);
                        bool ranked = progress.UltRank.Value == 3 && progress.UltA(1) && progress.UltB(2) && progress.Sigils.Value == ultSigils && progress.UltChargeRate > rate0;
                        Log("ultimate rank", "camp-wide " + campWide + ", rank " + progress.UltRank.Value + ", picks " + progress.UltPick(1) + "/" + progress.UltPick(2) + ", sigils " + ultSigils + " -> " + progress.Sigils.Value + ", charge x" + progress.UltChargeRate.ToString("F2"),
                            campWide && ranked);

                        string kitName = Ultimates.Name(progress.ClassId.Value);
                        bool knight = progress.ClassId.Value == Classes.ClassId.Knight;
                        bool healed = true;
                        if (knight)
                        {
                            var ultHp = local.GetComponent<Health>();
                            ultHp.ServerSetFraction(0.4f);
                            float hp0 = ultHp.Current.Value, max0 = ultHp.Max.Value;
                            local.GetComponent<Ultimates>().ServerDebugCast(local.transform.position);
                            yield return new WaitForSeconds(0.3f);
                            healed = ultHp.Current.Value >= hp0 + max0 * 0.25f;
                            ultHp.ServerSetFraction(1f);
                        }
                        Log("ultimate upgrade", kitName + " option " + Classes.UltimateRanks.Get(progress.ClassId.Value, 1, false).Name + (knight ? ", healed inside the circle " + healed : ", not a knight"),
                            healed && Classes.UltimateRanks.Get(progress.ClassId.Value, 2, true).Name.Length > 0);
                        progress.UltRank.Value = 1;
                        progress.UltChoice.Value = 0;
                        local.GetComponent<Ultimates>().Charge.Value = 0f;

                        int forgeLevel = progress.WeaponLevel.Value, forgeEmbers = progress.Embers.Value, forgeGold = progress.Gold.Value;
                        bool forgeBlocked = progress.WeaponChoicePending || forgeLevel >= Anvil.MaxLevel;
                        progress.Gold.Value = 0;
                        progress.ServerAddEmbers(forgeLevel < Anvil.MaxLevel ? Anvil.Cost(forgeLevel) : 0);
                        bool forged = progress.ServerAutoForge();
                        bool forgeOk = forgeBlocked || (forged && progress.WeaponLevel.Value == forgeLevel + 1 && progress.Gold.Value == 0);
                        int forgedTo = progress.WeaponLevel.Value;
                        for (int lv = progress.WeaponLevel.Value; lv > forgeLevel; lv--)
                        {
                            progress.ServerAddBonus(Core.StatType.ATT, -Classes.ClassDefinition.WeaponAttPerLevel);
                            progress.ServerAddBonus(Core.StatType.DEX, -Classes.ClassDefinition.WeaponDexPerLevel);
                        }
                        progress.WeaponLevel.Value = forgeLevel;
                        progress.Embers.Value = forgeEmbers;
                        progress.Gold.Value = forgeGold;
                        Log("auto forge", "+" + forgeLevel + " -> +" + forgedTo + " with no gold" + (forgeBlocked ? " (a choice is open)" : "") + ", pending choices " + progress.PendingChoices,
                            forgeOk);

                        var mythicFoe = Health.All.FirstOrDefault(h => h != null && h.Team == Team.Enemies && h.IsAlive);
                        bool hadRuin = progress.HasRelic(Relic.HourglassOfRuin);
                        progress.ServerAddRelic(Relic.HourglassOfRuin);
                        float ruinOut = mythicFoe != null ? MythicRelics.Outgoing(mythicFoe, progress) : MythicRelics.RuinDealt;
                        float ruinIn = MythicRelics.Taken(progress);
                        if (!hadRuin) progress.ServerRemoveRelic(Relic.HourglassOfRuin);
                        ushort marked = Classes.Weapons.WithMark(Classes.Weapons.Pack(Classes.Weapons.FirstId + 1, 3), Classes.WeaponMark.Splitting);
                        bool packs = Classes.Weapons.MarkOf(marked) == Classes.WeaponMark.Splitting && Classes.Weapons.RarityOf(marked) == 3 && Classes.Weapons.IdOf(marked) == Classes.Weapons.FirstId + 1
                            && Classes.Weapons.Label(marked).StartsWith("Splitting");
                        Log("mythic relics", "Hourglass out x" + ruinOut.ToString("F2") + " in x" + ruinIn.ToString("F2") + ", rarity " + Relics.RarityName(Relics.Rarity(Relic.DominoSkull)) + ", mark '" + Classes.Weapons.Label(marked) + "'",
                            Mathf.Abs(ruinOut - MythicRelics.RuinDealt) < 0.01f && Mathf.Abs(ruinIn - MythicRelics.RuinTaken) < 0.01f && Relics.Rarity(Relic.LodestoneHeart) == RelicRarity.Mythic && packs);
                        motor.Teleport(backTo + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.2f);
                    }

                    int qBefore = progress.Rank(Classes.AbilitySlot.Q), eBefore = progress.Rank(Classes.AbilitySlot.E);

                    Log("warden legendaries", "names " + Gear.BaseName(GearId.MarrowgutsRib) + " / " + Gear.BaseName(GearId.GorrsHide) + ", slots " + Gear.SlotOf(GearId.AldousOath),
                        Gear.BaseName(GearId.ChoirmastersBaton) != "Nothing" && Gear.SlotOf(GearId.DrownedKnightsMail) == GearSlot.Armor && Gear.Effect(GearId.MarrowgutsRib).Length > 0);
                    {
                        var hpM = local.GetComponent<Health>();
                        float f0 = hpM.Fraction;
                        var keep = progress.ServerEquip(new GearItem(GearId.MartyrsShell, 3, 2));
                        hpM.ServerSetFraction(1f);
                        float full = progress.AttackMultiplier;
                        hpM.ServerSetFraction(0.2f);
                        float low = progress.AttackMultiplier;
                        hpM.ServerSetFraction(Mathf.Max(0.5f, f0));
                        if (keep.IsEmpty) progress.ServerUnequip(GearSlot.Armor); else progress.ServerEquip(keep);
                        bool floors = DungeonDirector.PanoplyFloor(1) && DungeonDirector.PanoplyFloor(4) && !DungeonDirector.PanoplyFloor(0) && !DungeonDirector.PanoplyFloor(9);
                        Log("panoply armour", "floors " + floors + ", martyr x" + (low / full).ToString("F2") + ", pieces " + Gear.PanoplyPieces.Length + ", " + Gear.BaseName(GearId.SunwardPlate),
                            floors && low > full * 1.25f && Gear.PanoplyPieces.Length == 4 && Gear.SlotOf(GearId.Rimecloak) == GearSlot.Armor);
                    }
                    {
                        var oldArmor = progress.ServerEquip(new GearItem(GearId.GorrsHide, 3, 2));
                        var gdeb = progress.GetComponent<PlayerDebuffs>();
                        gdeb.ServerCleanse();
                        gdeb.ServerPoison(3f, 5f);
                        yield return null;
                        bool immune = !gdeb.Poisoned;
                        if (!oldArmor.IsEmpty) progress.ServerEquip(oldArmor);
                        gdeb.ServerPoison(3f, 5f);
                        yield return null;
                        bool back = gdeb.Poisoned;
                        gdeb.ServerCleanse();
                        Log("hide of gorr", "immune while worn " + immune + ", poisoned once off " + back, immune && (oldArmor.IsEmpty || back));
                    }
                    var oldCharm = progress.ServerEquip(new GearItem(GearId.HollowCrown, 3, 2));
                    Log("legendary crown", "Q " + qBefore + " -> " + progress.Rank(Classes.AbilitySlot.Q) + ", E " + eBefore + " -> " + progress.Rank(Classes.AbilitySlot.E),
                        progress.Rank(Classes.AbilitySlot.E) == Mathf.Min(3, eBefore + 1));
                    if (!oldCharm.IsEmpty) progress.ServerEquip(oldCharm);

                    motor.Teleport(anvilAgain.transform.position + anvilAgain.transform.forward * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.2f);
                        progress.ServerAddEmbers(Anvil.Cost(2));
                        progress.TemperRpc();
                        yield return new WaitForSeconds(0.2f);
                        bool gated = progress.WeaponLevel.Value == 2;
                        progress.ChoosePathRpc(1);
                        yield return new WaitForSeconds(0.2f);
                        progress.TemperRpc();
                        yield return new WaitForSeconds(0.2f);
                        Log("weapon path", "gated before choosing: " + gated + ", path " + progress.WeaponPath.Value + ", weapon +" + progress.WeaponLevel.Value,
                            gated && progress.WeaponPath.Value == 1 && progress.WeaponLevel.Value == 3);

                        var wcls = progress.ClassId.Value;
                        progress.ServerResetWeapons();
                        bool heirExpected = Classes.Heirlooms.Has(wcls);
                        ushort heirItem = Classes.Weapons.Pack(Classes.Weapons.HeirloomId(wcls), 2);
                        bool heirGiven = progress.ServerGiveWeapon(heirItem);
                        bool heirStowed = progress.ClassWeaponHeld;
                        progress.ServerEquip(1);
                        bool heirDrawn = progress.HeirloomDrawn;
                        bool pathAside = !progress.OnPath(1);
                        progress.ServerEquip(0);
                        bool pathBack = progress.OnPath(1);
                        Log("heirloom", wcls + " given " + heirGiven + " (has one " + heirExpected + "), drawn when equipped " + heirDrawn + ", path set aside while drawn " + pathAside + ", back when unequipped " + pathBack,
                            heirGiven == heirExpected && heirDrawn && pathAside && pathBack);
                        Log("heirloom confirm", "picked up without swapping " + heirStowed, heirStowed);

                        progress.ServerResetWeapons();
                        int wBase = Classes.Weapons.HeirloomId(wcls);
                        ushort wA = Classes.Weapons.Pack(wBase + 1, 1), wB = Classes.Weapons.Pack(wBase + 2, 3), wC = Classes.Weapons.Pack(wBase, 0), wD = Classes.Weapons.Pack(wBase + 1, 0);
                        bool rackFilled = progress.ServerGiveWeapon(wA) && progress.ServerGiveWeapon(wB) && progress.ServerGiveWeapon(wC);
                        bool rackFull = !progress.ServerGiveWeapon(wD);
                        float rarityBase = progress.AttackMultiplier;
                        bool rackEquip = progress.ServerEquip(2) && progress.EquippedItem.Value == wB && progress.AltWeaponDrawn && progress.AttackMultiplier > rarityBase * 1.1f;
                        bool rackUnequip = progress.ServerEquip(0) && progress.ClassWeaponHeld && Mathf.Approximately(progress.AttackMultiplier, rarityBase);
                        progress.ServerEquip(1);
                        var dropped = progress.ServerDropWeapon(1);
                        bool rackDrop = dropped != null && (ushort)dropped.Amount.Value == wA && progress.RackAt(0) == 0 && progress.ClassWeaponHeld;
                        bool rackOtherClass = !Classes.Weapons.Fits(wA, (Classes.ClassId)(((int)wcls + 1) % 7));
                        bool rackPickup = dropped != null && progress.ServerGiveWeapon((ushort)dropped.Amount.Value) && progress.RackAt(0) == wA;
                        if (dropped != null && dropped.IsSpawned) dropped.NetworkObject.Despawn();
                        progress.ServerResetWeapons();
                        Log("weapon rack", "filled " + rackFilled + ", fourth refused " + rackFull + ", equip " + rackEquip + ", unequip " + rackUnequip + ", drop " + rackDrop + ", other class refused " + rackOtherClass + ", pickup " + rackPickup,
                            rackFilled && rackFull && rackEquip && rackUnequip && rackDrop && rackOtherClass && rackPickup);
                    }
                    else Log("anvil", "none at camp", false);

                    var coffer = FindObjectsByType<MysteryCoffer>(FindObjectsSortMode.None).FirstOrDefault();
                    if (coffer != null)
                    {
                        progress.ServerAddGold(MysteryCoffer.Price * 2);
                        motor.Teleport(coffer.transform.position + coffer.transform.forward * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.2f);
                        int g1 = progress.Gold.Value;
                        int things = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
                        coffer.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        bool mine = coffer.Opener.Value == local.OwnerClientId;
                        coffer.ServerPicked(progress, true);
                        coffer.ServerPicked(progress, true);
                        int locks = coffer.Locks.Value;
                        coffer.ServerTake(progress);
                        int after = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
                        bool prized = after > things;
                        yield return new WaitForSeconds(0.3f);
                        coffer.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);

                        after = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
                        coffer.ServerPicked(progress, false);
                        int afterSnap = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
                        bool free = coffer.Opener.Value == MysteryCoffer.NoOne;
                        Log("mystery coffer", "bought " + mine + ", locks " + locks + ", prized " + prized + ", snap: " + after + " -> " + afterSnap + ", gold " + g1 + " -> " + progress.Gold.Value + ", free again " + free,
                            mine && locks == 2 && prized && afterSnap == after && progress.Gold.Value == g1 - MysteryCoffer.Price * 2 && free);
                    }

                    var reelsT = FindObjectsByType<SlotMachine>(FindObjectsSortMode.None).FirstOrDefault();
                    if (reelsT != null)
                    {
                        progress.ServerAddGold(100);
                        int pot0 = reelsT.Pot.Value, g2 = progress.Gold.Value;
                        reelsT.ServerSettle(progress, new[] { SlotMachine.Symbol.Crown, SlotMachine.Symbol.Skull, SlotMachine.Symbol.Bone }, -1, SlotMachine.Stake);
                        int pot1 = reelsT.Pot.Value;
                        int nudgeWin = reelsT.ServerSettle(progress, new[] { SlotMachine.Symbol.Crown, SlotMachine.Symbol.Crown, SlotMachine.Symbol.Crown }, 0, SlotMachine.NudgeCost);
                        int pairOnNudge = reelsT.ServerSettle(progress, new[] { SlotMachine.Symbol.Coin, SlotMachine.Symbol.Coin, SlotMachine.Symbol.Skull }, 0, SlotMachine.NudgeCost);
                        yield return new WaitForSeconds(2.5f);
                        Log("bone reels pot", "pot " + pot0 + " -> " + pot1 + " after a loss, three crowns paid " + nudgeWin + " (pot now " + reelsT.Pot.Value + "), a pair on a nudge paid " + pairOnNudge,
                            pot1 > pot0 && nudgeWin == pot1 && reelsT.Pot.Value == SlotMachine.PotSeed + 2 && pairOnNudge == 0);
                    }

                    var shrineT = FindObjectsByType<Shrine>(FindObjectsSortMode.None).FirstOrDefault();
                    if (shrineT != null)
                    {
                        progress.ServerAddGold(Blessings.Price(DungeonDirector.GearDepth) * 2);
                        motor.Teleport(Lobby.ShrineSpot + shrineT.transform.forward * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.2f);
                        var bStock = Shop.For(local.OwnerClientId, Shop.Vendor.Shrine);
                        int offers = bStock.Count(it => it.Kind == Shop.ItemKind.Blessing);
                        int bIdx = System.Array.FindLastIndex(bStock, it => it.Kind == Shop.ItemKind.Blessing);
                        var want = bIdx >= 0 ? (Blessing)(int)bStock[bIdx].Amount : Blessing.None;
                        if (bIdx >= 0) progress.BuyRpc(Shop.Vendor.Shrine, bIdx);
                        yield return new WaitForSeconds(0.2f);
                        Log("shrine", offers + " blessings on offer, bought " + Blessings.Name(want) + ", wearing " + Blessings.Name((Blessing)progress.ActiveBlessing.Value),
                            offers == 2 && progress.ActiveBlessing.Value == (byte)want && want != Blessing.None);
                    }

                    var targetT = FindObjectsByType<RangeTarget>(FindObjectsSortMode.None).FirstOrDefault();
                    if (targetT != null)
                    {
                        RangeTarget.Tally.TryGetValue(local.name, out int before);
                        targetT.GetComponent<Health>().ServerDamage(10f, local.transform.position, local.NetworkObjectId);
                        yield return new WaitForSeconds(0.1f);
                        RangeTarget.Tally.TryGetValue(local.name, out int after);
                        Log("archery range", "hits " + before + " -> " + after, after == before + 1);
                    }

                    if (targetT != null)
                    {
                        var railNet = NetworkManager.Singleton;
                        var railWant = targetT.RailPoint((float)railNet.ServerTime.Time);
                        float railOff = Vector3.Distance(targetT.transform.position, railWant);
                        float railSpan = 0f;
                        for (int k = 0; k < 40; k++) railSpan = Mathf.Max(railSpan, Vector3.Distance(targetT.RailPoint(k * 0.37f), targetT.Home.Value));
                        var railCol = targetT.GetComponentsInChildren<Collider>().Any(c => !c.isTrigger && c.enabled);
                        bool railTeam = targetT.GetComponent<Health>().Team == Team.Enemies;
                        Log("range target rails", "off rail " + railOff.ToString("F2") + " m, travel " + railSpan.ToString("F2") + " of " + RangeTarget.Travel.ToString("F2") + ", solid " + railCol + ", hit by every attack " + railTeam,
                            railOff < 0.25f && railSpan > RangeTarget.Travel * 0.9f && railSpan <= RangeTarget.Travel + 0.01f && railCol && railTeam);
                    }

                    var boardK = FindObjectsByType<KnifeBoard>(FindObjectsSortMode.None).FirstOrDefault();
                    if (boardK != null)
                    {
                        Physics.SyncTransforms();
                        var boardFace = boardK.transform.TransformPoint(new Vector3(0f, KnifeBoard.BoardHeight, KnifeBoard.Distance - KnifeBoard.LineBack));
                        var boardFrom = boardK.LinePoint + Vector3.up * KnifeBoard.BoardHeight;
                        bool boardHit = Physics.Raycast(boardFrom, (boardFace - boardFrom).normalized, out var boardRay, Vector3.Distance(boardFrom, boardFace) + 1f, ~0, QueryTriggerInteraction.Ignore) && boardRay.collider.transform.IsChildOf(boardK.transform);
                        int boardCols = boardK.GetComponentsInChildren<Collider>().Count(c => !c.isTrigger);
                        Log("knife board solid", boardCols + " colliders, a shot at the rings stops on the board " + boardHit, boardCols >= 2 && boardHit);
                    }

                    var stallT = TallyStall.Instance;
                    if (stallT != null && stallT.Goods.Count > 0)
                    {
                        Cosmetics.ResetTestMerch();
                        int good = stallT.Goods[0];
                        motor.Teleport(stallT.transform.position + stallT.transform.forward * 1.4f + Vector3.up * 0.1f, Quaternion.LookRotation(-stallT.transform.forward));
                        yield return new WaitForSeconds(0.2f);
                        bool ownedBefore = Cosmetics.Owns(Cosmetics.Kind.Trinket, good);
                        progress.ServerAddGold(-progress.Gold.Value);
                        bool broke = stallT.ServerBuy(progress, good);
                        progress.ServerAddGold(TallyStall.Price(good) + 5);
                        int stallG0 = progress.Gold.Value;
                        bool sold = stallT.ServerBuy(progress, good);
                        yield return new WaitForSeconds(0.3f);
                        int stallPaid = stallG0 - progress.Gold.Value;
                        bool ownedAfter = Cosmetics.Owns(Cosmetics.Kind.Trinket, good);
                        bool shelved = Cosmetics.Trinkets[good].Merch;
                        Log("tally goods stall", Cosmetics.Trinkets[good].Name + ": refused when broke " + !broke + ", paid " + stallPaid + " of " + TallyStall.Price(good) + ", owned " + ownedBefore + " -> " + ownedAfter + ", wardrobe sale blocked " + !Cosmetics.Buy(Cosmetics.Kind.Trinket, good),
                            !broke && sold && stallPaid == TallyStall.Price(good) && !ownedBefore && ownedAfter && shelved && !Cosmetics.Buy(Cosmetics.Kind.Trinket, good));
                        Cosmetics.ResetTestMerch();
                        local.CosmeticSlot(Cosmetics.Kind.Trinket).Value = 0;
                    }

                    var keepC = TavernKeep.Instance;
                    var drunkC = local.GetComponent<PlayerDebuffs>();
                    if (keepC != null && drunkC != null)
                    {
                        byte cut0 = keepC.CutOff.Value;
                        motor.Teleport(keepC.MartaAt + keepC.transform.right * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.2f);
                        bool sober = !keepC.IsCutOff(progress);
                        for (int k = 0; k < PlayerDebuffs.DrunkMax; k++) drunkC.ServerDrink();
                        progress.ServerAddGold(TavernKeep.MeadPrice * 2);
                        int cutG = progress.Gold.Value;
                        yield return new WaitForSeconds(0.7f);
                        keepC.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        bool cut = keepC.IsCutOff(progress);
                        int cutPaid = cutG - progress.Gold.Value;
                        string cutPrompt = keepC.Prompt(progress);
                        drunkC.ServerSober();
                        yield return new WaitForSeconds(0.7f);
                        keepC.UseRpc(local.NetworkObject);
                        yield return new WaitForSeconds(0.3f);
                        int soberPaid = cutG - progress.Gold.Value;
                        Log("bartender cut off", "served before " + sober + ", cut off once Sloshed " + cut + ", charged " + cutPaid + ", still refused sober " + (soberPaid == 0) + ", prompt '" + cutPrompt + "'",
                            sober && cut && cutPaid == 0 && soberPaid == 0 && cutPrompt != null && cutPrompt.Contains("cut you off"));
                        keepC.CutOff.Value = cut0;
                    }

                    var wellR = FindObjectsByType<PondFishing>(FindObjectsSortMode.None).FirstOrDefault();
                    if (wellR != null)
                    {
                        int kinds = PondFishing.Catches.Length;
                        int rarities = PondFishing.Catches.Select(c => c.Rarity).Distinct().Count();
                        motor.Teleport(wellR.transform.position + Vector3.left * 1.6f + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.right));
                        yield return new WaitForSeconds(0.2f);
                        wellR.ServerDebugHook(progress, 4, 0.2f);
                        bool rushed = wellR.ServerReel(progress, true);
                        wellR.ServerDebugHook(progress, 4, PondFishing.ReelSeconds(4));
                        bool snapped = wellR.ServerReel(progress, false);
                        int reelG0 = progress.Gold.Value;
                        wellR.ServerDebugHook(progress, 4, PondFishing.ReelSeconds(4));
                        bool landed = wellR.ServerReel(progress, true);
                        yield return new WaitForSeconds(0.3f);
                        int reelGain = progress.Gold.Value - reelG0;
                        bool shown = wellR.transform.Find("Catch") != null;
                        Log("fishing reel", kinds + " catches over " + rarities + " rarities, rushed reel lands " + rushed + ", snapped line lands " + snapped + ", full reel lands " + landed + " (+" + reelGain + " gold), catch held up " + shown,
                            kinds >= 10 && rarities == 5 && !rushed && !snapped && landed && reelGain == PondFishing.Catches[4].Gold && shown && PondFishing.ScaledGold(9, PondFishing.MaxSize) > PondFishing.Catches[9].Gold);
                    }

                    {
                        var pondMid = Lobby.PondSpot + Vector3.up;
                        int fenced = 0;
                        foreach (var dir4 in new[] { Vector3.right, Vector3.forward, Vector3.back })
                            if (Physics.Raycast(pondMid, dir4, out var fh, 9f, ~0, QueryTriggerInteraction.Ignore) && fh.collider.name == "PondFence") fenced++;
                        bool deck = Physics.Raycast(Lobby.DockSpot + Vector3.up * 2f, Vector3.down, out var dh, 4f, ~0, QueryTriggerInteraction.Ignore) && dh.collider.name == "Deck" && Mathf.Abs(dh.point.y - Lobby.DockSpot.y) < 0.05f;
                        bool rail = Physics.Raycast(Lobby.DockSpot + Vector3.up * 1f + Vector3.left * 1.5f, Vector3.forward, out var rh, 3f, ~0, QueryTriggerInteraction.Ignore) && rh.collider.name == "DockRail";
                        var tc = Lobby.TentCenter + Vector3.up * 1.2f;
                        int walls = 0, tries = 0;
                        for (int deg = 0; deg < 360; deg += 20)
                        {
                            if (Mathf.Abs(Mathf.DeltaAngle(deg, 270f)) < 50f) continue;
                            tries++;
                            var dirW = Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
                            if (Physics.Raycast(tc + dirW * (Lobby.TentRadius + 1.5f), -dirW, out var wh, 2.5f, ~0, QueryTriggerInteraction.Ignore) && wh.collider.name.StartsWith("TentWall")) walls++;
                        }
                        int awnings = 0, awningsSolid = 0;
                        foreach (var awning in FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
                        {
                            if (!awning.name.EndsWith("AwningSolid")) continue;
                            awnings++;
                            if (Physics.Raycast(awning.transform.position + Vector3.down * 0.5f, Vector3.up, out var ah, 1f, ~0, QueryTriggerInteraction.Ignore) && ah.collider == awning) awningsSolid++;
                        }
                        bool ceiling = Physics.Raycast(Lobby.TentCenter + Vector3.up * 2.5f + Vector3.right * 3f, Vector3.up, out var ch, 6f, ~0, QueryTriggerInteraction.Ignore) && ch.collider.name.StartsWith("TentRoof");
                        Log("tent and pond solid", fenced + "/3 pond fence rays, dock deck " + deck + ", dock rail " + rail + ", tent walls " + walls + "/" + tries + ", tent ceiling from inside " + ceiling + ", stall awnings solid " + awningsSolid + "/" + awnings,
                            fenced == 3 && deck && rail && walls == tries && ceiling && awnings >= 4 && awningsSolid == awnings);
                    }

                    var gongT = Gong.Instance;
                    if (gongT != null)
                    {
                        float hpG = gongT.GetComponent<Health>().Current.Value;
                        gongT.GetComponent<Health>().ServerDamage(77f, gongT.transform.position - gongT.transform.forward, local.NetworkObjectId);
                        yield return new WaitForSeconds(0.2f);
                        Log("test of might", "record " + gongT.Record.Value + " by " + gongT.RecordHolder.Value + ", hp unchanged " + (gongT.GetComponent<Health>().Current.Value == hpG),
                            gongT.Record.Value >= 77f && gongT.GetComponent<Health>().Current.Value == hpG);
                    }
                }

                {
                    var heads = new System.Collections.Generic.List<string>();
                    bool allOk = true;
                    foreach (var kind in new[] { "skeleton", "brute", "wraith", "eye", "piper", "ghoul", "hexer" })
                    {
                        var e = DungeonDirector.Instance.ServerDebugSpawn(kind, local.transform.position + local.transform.forward * 7f + local.transform.right * 3f, false);
                        if (e == null) continue;
                        yield return new WaitForSeconds(0.15f);
                        e.ServerStun(3f);
                        var rig = e.GetComponentInChildren<Deepbound.Art.HumanoidRig>();
                        var eh = e.GetComponent<Health>();
                        if (rig == null || rig.Head == null) { e.NetworkObject.Despawn(); continue; }

                        var rs = rig.Head.GetComponentsInChildren<Renderer>().Where(r => r.transform.parent == rig.Head).ToArray();
                        var drawn = rs.Length > 0 ? rs.Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; }) : new Bounds(rig.Head.position, Vector3.one * 0.2f);
                        var eye = drawn.center - e.transform.forward * -6f + Vector3.up * 0.3f;
                        var zone = HitZones.Along(eh, eye, drawn.center + (drawn.center - eye).normalized * 0.5f, out _);
                        var over = drawn.center + Vector3.up * (drawn.extents.y + 0.45f);
                        var zoneOver = HitZones.Along(eh, eye, over + (over - eye).normalized * 0.5f, out _);
                        bool ok = zone != HitZone.Body && zoneOver == HitZone.Body;
                        allOk &= ok;
                        heads.Add(kind + (ok ? " ok" : " " + zone + "/" + zoneOver));
                        e.NetworkObject.Despawn();
                    }
                    Log("headshot hitboxes", string.Join(", ", heads), allOk && heads.Count >= 5);
                }

                {
                    bool a1 = NetworkLauncher.ParseAddress(" 203.0.113.7:7790 ", out var ip1, out var p1, out _);
                    bool a2 = NetworkLauncher.ParseAddress("http://192.168.1.20/", out var ip2, out var p2, out _);
                    bool a3 = NetworkLauncher.ParseAddress("localhost", out var ip3, out _, out _);
                    bool a4 = !NetworkLauncher.ParseAddress("1.2.3.4:99999", out _, out _, out var why4);
                    Log("join address parsing", ip1 + ":" + p1 + ", " + ip2 + ":" + p2 + ", localhost -> " + ip3 + ", bad port says '" + why4 + "', build " + NetworkLauncher.BuildId,
                        a1 && ip1 == "203.0.113.7" && p1 == 7790 && a2 && ip2 == "192.168.1.20" && p2 == 7777 && a3 && ip3 == "127.0.0.1" && a4);
                }

                var npT = local.GetComponent<NetworkPlayer>();
                var rigBefore = npT.Rig;
                npT.CloakDye.Value = 3;
                yield return new WaitForSeconds(0.3f);
                var cloakR = npT.Rig != null ? npT.Rig.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name == "Cloak") : null;
                Log("tailor dye", "dye " + npT.CloakDye.Value + ", rebuilt " + (npT.Rig != rigBefore) + ", cloak " + (cloakR != null) + ", renown for a clear " +
                    Progression.Cosmetics.RenownFor(4, 120, 30, true, 1), npT.Rig != rigBefore && cloakR != null && Progression.Cosmetics.RenownFor(4, 120, 30, true, 1) > 0);
                npT.CloakDye.Value = 0;

                int patBefore = npT.Pattern.Value;
                npT.Pattern.Value = 2;
                yield return new WaitForSeconds(0.3f);
                int patParts = npT.Rig != null ? npT.Rig.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Pattern")) : 0;
                var mergedOk = npT.Rig != null && npT.Rig.GetComponentsInChildren<Renderer>().Length > 0;
                Log("cloak pattern", "pattern " + Progression.Cosmetics.Patterns[npT.Pattern.Value].Name + ", motif pivots " + patParts, patParts >= 2 && mergedOk);
                npT.Pattern.Value = (byte)patBefore;
                npT.Aura.Value = 2;
                yield return new WaitForSeconds(0.3f);
                Log("tailor aura", "aura " + npT.Aura.Value + " (" + Progression.Cosmetics.Auras[npT.Aura.Value].Name + "), cardinal legendary " + Gear.Name(new GearItem(GearId.CardinalVestments, 3, 3)),
                    npT.Aura.Value == 2 && Progression.Cosmetics.AuraColor(2).HasValue);
                npT.Aura.Value = 0;

                var ultT = local.GetComponent<Ultimates>();
                var clsT = local.GetComponent<PlayerProgress>().ClassId.Value;
                ultT.DebugCast(local.transform.position + local.transform.forward * 3f);
                yield return new WaitForSeconds(0.3f);
                Log("ultimate", Ultimates.Name(clsT) + ", charge after " + ultT.Charge.Value.ToString("F0") + ", in banner " + Ultimates.InBanner(local.transform.position),
                    ultT.Charge.Value < 1f && (clsT != Classes.ClassId.Knight || Ultimates.InBanner(local.transform.position)));
                if (clsT == Classes.ClassId.Knight)
                {
                    var bpT = local.GetComponent<PlayerProgress>();
                    Log("rallying banner", "vigor " + bpT.BannerVigorOn + " max " + local.GetComponent<Health>().Max.Value.ToString("F0") + ", attack time x" + (Ultimates.InBannerLocal(local.transform.position) ? Ultimates.BannerAttackTime : 1f)
                        + ", speed in banner " + Ultimates.InBannerLocal(local.transform.position) + ", damage x" + Ultimates.OutgoingMultiplier(bpT),
                        bpT.BannerVigorOn && Ultimates.InBannerLocal(local.transform.position) && Mathf.Approximately(Ultimates.OutgoingMultiplier(bpT), 1f));
                }

                Log("omen stone", FindObjectsByType<OmenStone>(FindObjectsSortMode.None).Length + " stone(s), omen " + DungeonDirector.OmenName(dc.RunOmen),
                    FindObjectsByType<OmenStone>(FindObjectsSortMode.None).Length == 1);

                {
                    byte omen0 = dc.OmenValue.Value;
                    var progO = local.GetComponent<PlayerProgress>();
                    float cd0 = progO.CooldownMultiplier, price0 = progO.PriceMultiplier(Shop.Vendor.Smith);
                    dc.OmenValue.Value = (byte)Omen.Avarice;
                    bool avarice = Mathf.Abs(progO.PriceMultiplier(Shop.Vendor.Smith) / price0 - 1.5f) < 0.01f && DungeonDirector.OmenGold == 2f;
                    dc.OmenValue.Value = (byte)Omen.HushedBells;
                    bool hushed = DungeonDirector.OmenUltCharge == 1.5f;
                    dc.OmenValue.Value = (byte)Omen.QuickenedDead;
                    bool quick = DungeonDirector.OmenEmbers == 1.4f;
                    bool named = DungeonDirector.OmenText(Omen.Avarice).Length > 0 && DungeonDirector.OmenName(Omen.QuickenedDead) != "No Omen" && DungeonDirector.OmenCount == 8;
                    dc.OmenValue.Value = omen0;
                    Log("new omens", "avarice " + avarice + ", hushed bells " + hushed + ", quickened " + quick + ", named " + named + ", cd back " + (progO.CooldownMultiplier == cd0), avarice && hushed && quick && named);
                }

                {
                    dc.ServerDebugClearQuests();
                    bool talks = true; string broken = "";
                    foreach (var g in DungeonDirector.QuestGivers)
                    {
                        UI.Dialogue.DebugBegin(g);
                        var opts = UI.Dialogue.DebugOptions();
                        if (!UI.Dialogue.Open || opts.Count < 5 || !opts.Contains("Got any work?")) { talks = false; broken += g + " "; }
                        UI.Dialogue.DebugChoose(opts.IndexOf("Tell me about yourself."));
                        if (string.IsNullOrEmpty(UI.Dialogue.DebugLine)) { talks = false; broken += g + "(about) "; }
                        UI.Dialogue.DebugChoose(UI.Dialogue.DebugOptions().IndexOf("Got any work?"));
                        if (UI.Dialogue.DebugOptions()[0] != "I'll do it.") { talks = false; broken += g + "(work) "; }
                        UI.Dialogue.DebugClose();
                    }
                    Log("npc dialogue", DungeonDirector.QuestGivers.Length + " people talk" + (broken.Length > 0 ? ", broken: " + broken : ""), talks);

                    var hobbOffer = dc.OfferOf(FolkId.Hobb);
                    bool tookHobb = dc.ServerTakeQuest(FolkId.Hobb, "test");
                    bool sameAsOffered = dc.Quests.Count == 1 && dc.Quests[0].Kind == hobbOffer.Kind && dc.Quests[0].Goal == hobbOffer.Goal;
                    bool notTwice = !dc.ServerTakeQuest(FolkId.Hobb, "test");
                    bool three = dc.ServerTakeQuest(FolkId.Silas, "test") && dc.ServerTakeQuest(FolkId.Marta, "test");
                    bool full = !dc.ServerTakeQuest(FolkId.Vey, "test") && dc.Quests.Count == DungeonDirector.MaxQuests;
                    dc.ServerDebugFavour(FolkId.Ysolde, DungeonDirector.SpecialFavour);
                    bool special = dc.OfferOf(FolkId.Ysolde).Special;
                    int pFull = Shop.For(local.OwnerClientId, Shop.Vendor.Merchant)[0].Price;
                    dc.ServerDebugFavour(FolkId.Silas, 5);
                    int pFavoured = Shop.For(local.OwnerClientId, Shop.Vendor.Merchant)[0].Price;
                    dc.ServerDebugFavour(FolkId.Silas, 0);
                    dc.ServerDebugFavour(FolkId.Ysolde, 0);
                    Log("quests", "took Hobb's " + tookHobb + " (as offered " + sameAsOffered + "), not twice " + notTwice + ", three " + three + ", fourth refused " + full + ", special at favour 2 " + special + ", favour 5 price " + pFull + " -> " + pFavoured,
                        tookHobb && sameAsOffered && notTwice && three && full && special && pFavoured < pFull);
                    bool flow = dc.ServerDebugQuestFlow(out var flowWhy);
                    Log("quest progress", flowWhy, flow);

                    {
                        var keepDir = DungeonDirector.Instance;
                        uint keep0 = keepDir.CampKeeps.Value;
                        keepDir.CampKeeps.Value = 0xFFFFFFFFu;
                        yield return null; yield return null;
                        string[] want = { "GravewardenShield", "LichCrown", "KingsCrown", "CardinalMitre", "WardenJaw", "FathersHammer", "Strongbox", "DeepcellarCask", "DeepSilk", "CoachLamp", "SaintsBones", "SquadStandard", "RuneShards" };
                        var missing = want.Where(n => GameObject.Find(n) == null).ToList();
                        string hobbLine = UI.DialogueLines.Remembered(FolkId.Hobb);
                        keepDir.CampKeeps.Value = keep0;
                        yield return null; yield return null;
                        bool cleared = keep0 != 0 || GameObject.Find("FathersHammer") == null;
                        Log("camp memory", (want.Length - missing.Count) + "/" + want.Length + " pieces" + (missing.Count > 0 ? " (missing " + string.Join(", ", missing) + ")" : "") + ", Hobb speaks of it " + (hobbLine != null) + ", cleared " + cleared,
                            missing.Count == 0 && hobbLine != null && cleared);
                    }

                    {
                        var well = FindObjectsByType<PondFishing>(FindObjectsSortMode.None).FirstOrDefault();
                        var board = FindObjectsByType<KnifeBoard>(FindObjectsSortMode.None).FirstOrDefault();
                        var me = NetworkPlayer.Local.GetComponent<PlayerProgress>();
                        string caught = well != null ? well.ServerCatch(me, 1) : null;
                        int g0 = me.Gold.Value;
                        int s = 0;
                        if (board != null) for (int k = 0; k < 3; k++) s += board.ServerThrow(me, new Vector2(0.02f * k, -0.03f));
                        yield return null;
                        int paid = me.Gold.Value - g0;
                        int g1 = me.Gold.Value, again = 0;
                        if (board != null) for (int k = 0; k < 3; k++) again += board.ServerThrow(me, Vector2.zero);
                        yield return null;
                        int paidAgain = me.Gold.Value - g1;
                        int miss = board != null ? board.ServerThrow(me, new Vector2(1f, 0f)) : -1;
                        bool spots = well != null && board != null && Vector3.Distance(well.transform.position, Lobby.DockSpot) < 0.5f;

                        {
                            var dirW = DungeonDirector.Instance;
                            byte w0 = dirW.Weather.Value;
                            bool stay0 = World.FolkRounds.StayHome;
                            World.FolkRounds.StayHome = false;
                            dirW.Weather.Value = (byte)CampWeather.Kind.Rain;
                            CampWeather.DebugShowering = true;
                            yield return null;
                            int awayInRain = 0, awayDry = 0;
                            for (int sh = 0; sh < 24; sh++)
                            {
                                World.FolkRounds.DebugShift = sh * 13.0;
                                foreach (FolkId f in System.Enum.GetValues(typeof(FolkId))) if (World.FolkRounds.At(f).Away) awayInRain++;
                            }
                            CampWeather.DebugShowering = false;
                            dirW.Weather.Value = (byte)CampWeather.Kind.Clear;
                            yield return null;

                            int wetSecs = 0; float peak = 0f;
                            for (int t = 0; t < 600; t++) { float sv = CampWeather.Shower(t); if (sv > 0.15f) wetSecs++; peak = Mathf.Max(peak, sv); }
                            bool showers = wetSecs > 120 && wetSecs < 360 && peak < 0.85f;
                            for (int sh = 0; sh < 24; sh++)
                            {
                                World.FolkRounds.DebugShift = sh * 13.0;
                                foreach (FolkId f in System.Enum.GetValues(typeof(FolkId))) if (World.FolkRounds.At(f).Away) awayDry++;
                            }
                            World.FolkRounds.DebugShift = 0;
                            World.FolkRounds.StayHome = stay0;
                            dirW.Weather.Value = w0;
                            bool hasWeather = FindObjectsByType<CampWeather>(FindObjectsSortMode.None).Length == 1;
                            Log("camp weather", "folk away in the rain " + awayInRain + ", in the dry " + awayDry + " (24 moments), weather on the camp " + hasWeather + ", tests roll clear " + (w0 == 0) + ", showers: wet " + wetSecs + " s of 600, peak " + peak.ToString("F2") + " " + showers,
                                awayInRain == 0 && awayDry > 0 && hasWeather && w0 == 0 && showers);
                        }

                        {
                            var regs = FindObjectsByType<TavernRegular>(FindObjectsSortMode.None);
                            var boards = FindObjectsByType<MemorialBoard>(FindObjectsSortMode.None);
                            bool regIn = regs.Length == 1 && Lobby.InTavern(regs[0].transform.position);
                            bool boardIn = boards.Length == 1 && Lobby.InTavern(boards[0].transform.position + boards[0].transform.forward * 0.3f);
                            bool noNames = Progression.Records.Fallen.Length == 0;
                            Log("tavern regular", "regulars " + regs.Length + " in the tavern " + regIn + ", memorial boards " + boards.Length + " in the tavern " + boardIn + ", no names in tests " + noNames,
                                regIn && boardIn && noNames);
                        }

                        {
                            var frame = FindObjectsByType<BellFrame>(FindObjectsSortMode.None).FirstOrDefault();
                            var ringer = NetworkPlayer.Local.GetComponent<PlayerProgress>();
                            byte bl0 = ringer.ActiveBlessing.Value;
                            ringer.ServerClearBlessing();
                            bool ragged = false, clean = false, once = false;
                            int g0b = ringer.Gold.Value;
                            if (frame != null)
                            {
                                frame.ServerBegin();
                                for (int i = 0; i < 8; i++) frame.ServerRing(ringer, frame.NoteAt(i), frame.PealAt.Value + i * BellFrame.Beat);
                                frame.ServerRing(ringer, (frame.NoteAt(8) + 1) % 4, frame.PealAt.Value + 8 * BellFrame.Beat);
                                frame.ServerFinish();
                                ragged = frame.LastHits == 8 && ringer.ActiveBlessing.Value == 0;
                                frame.ServerBegin();
                                for (int i = 0; i < BellFrame.Strikes; i++) frame.ServerRing(ringer, frame.NoteAt(i), frame.PealAt.Value + i * BellFrame.Beat + (i % 2 == 0 ? 0.2 : -0.2));
                                frame.ServerFinish();
                                clean = frame.LastHits == BellFrame.Strikes && ringer.ActiveBlessing.Value != 0;
                                byte got = ringer.ActiveBlessing.Value;
                                frame.ServerBegin();
                                for (int i = 0; i < BellFrame.Strikes; i++) frame.ServerRing(ringer, frame.NoteAt(i), frame.PealAt.Value + i * BellFrame.Beat);
                                frame.ServerFinish();
                                once = ringer.ActiveBlessing.Value == got && ringer.Gold.Value == g0b;
                            }
                            yield return null;
                            if (bl0 != 0) ringer.ServerBless((Blessing)bl0); else ringer.ServerClearBlessing();
                            Log("bell peal", "frame " + (frame != null) + ", ragged peal unblessed " + ragged + ", clean peal blessed " + clean + ", only once a visit " + once, frame != null && ragged && clean && once);
                        }

                        {
                            var barrel = FindObjectsByType<ArmWrestle>(FindObjectsSortMode.None).FirstOrDefault();
                            var arm = NetworkPlayer.Local.GetComponent<PlayerProgress>();
                            bool stayA = World.FolkRounds.StayHome;
                            World.FolkRounds.StayHome = true;
                            int startGold = arm.Gold.Value;
                            if (startGold < 200) arm.ServerAddGold(200);
                            int ga = arm.Gold.Value;
                            double Win(ArmWrestle w, int side = 1)
                            {
                                for (int k = 0; k < 6000 && w.InBout; k++)
                                {
                                    if (side < 0) { w.ServerSetEffort(-1, 0.9f); w.ServerSetEffort(1, 0.2f); }
                                    else w.ServerSetEffort(1, w.GormPhase.Value == ArmWrestle.Phase.Surge ? 0.95f : w.GormPhase.Value == ArmWrestle.Phase.Tired ? 1f : 0.2f);
                                    w.ServerSimulate(0.02f);
                                }
                                return w.BoutTime;
                            }
                            bool claspOk = false, slipped = false, wonFirst = false, lossKeeps = false, capOk = false, pvpOk = false;
                            string pvpWhy = "";
                            if (barrel != null)
                            {
                                claspOk = barrel.ServerClasp(arm, 25) && arm.Gold.Value == ga - 25;

                                float bs = 0f; bool sawSurge = false;
                                for (int k = 0; k < 3000 && barrel.InBout; k++)
                                {
                                    barrel.ServerSetEffort(1, barrel.GormPhase.Value == ArmWrestle.Phase.Lean ? 0.2f : 0f);
                                    barrel.ServerSimulate(0.02f);
                                    if (!sawSurge && barrel.GormPhase.Value == ArmWrestle.Phase.Surge) { sawSurge = true; bs = barrel.Balance.Value; }
                                    if (sawSurge && barrel.GormPhase.Value != ArmWrestle.Phase.Surge) break;
                                }
                                slipped = sawSurge && barrel.Balance.Value < bs - 0.25f;
                                barrel.ServerEnd(0);
                                ga = arm.Gold.Value;
                                barrel.ServerClasp(arm, 25);
                                Win(barrel);
                                wonFirst = barrel.LastOutcome == 1 && arm.Gold.Value == ga + 25;
                                int gl = arm.Gold.Value;
                                barrel.ServerClasp(arm, 10);
                                barrel.ServerEnd(-1);
                                lossKeeps = barrel.LastOutcome == -1 && arm.Gold.Value == gl - 10;
                                int gc = arm.Gold.Value;
                                for (int k = 0; k < 3; k++) { barrel.ServerClasp(arm, 10); Win(barrel); }

                                capOk = arm.Gold.Value == gc + 20;

                                ArmWrestle.DebugSelfMatch = true;
                                int gp = arm.Gold.Value;
                                bool waits = barrel.ServerChallenge(arm, 25) && barrel.WaitingForRival && arm.Gold.Value == gp - 25 && !barrel.ServerClasp(arm, 10);
                                barrel.ServerCancelWait();
                                bool refunded = !barrel.WaitingForRival && arm.Gold.Value == gp;
                                barrel.ServerChallenge(arm, 25);
                                bool taken = barrel.ServerAccept(arm) && barrel.InBout && barrel.Delvers && arm.Gold.Value == gp - 50;
                                Win(barrel, -1);
                                pvpOk = waits && refunded && taken && barrel.LastOutcome == -1 && !barrel.InBout && !barrel.Delvers && arm.Gold.Value == gp;
                                pvpWhy = "waits " + waits + ", withdrawn and refunded " + refunded + ", taken " + taken + ", far side pinned " + (barrel.LastOutcome == -1) + ", gold " + (arm.Gold.Value - gp);
                                ArmWrestle.DebugSelfMatch = false;
                            }
                            yield return null;
                            arm.ServerAddGold(startGold - arm.Gold.Value);
                            World.FolkRounds.StayHome = stayA;
                            Log("arm wrestling", "barrel " + (barrel != null) + ", clasp takes the stake " + claspOk + ", an unbraced surge shoves you " + slipped + ", braced and drove: pinned him for double " + wonFirst + ", a loss keeps the stake " + lossKeeps + ", three paid wins a visit " + capOk + "; delvers: " + pvpWhy,
                                barrel != null && claspOk && slipped && wonFirst && lossKeeps && capOk && pvpOk);
                        }

                        {
                            var table = FindObjectsByType<PokerDiceTable>(FindObjectsSortMode.None).FirstOrDefault(t => Enumerable.Range(0, PokerDiceTable.Seats).All(k => t.State.Value.SeatOf(k) == PokerDiceTable.NoOne));
                            var wme = NetworkPlayer.Local.GetComponent<PlayerProgress>();
                            bool dbgWick = PokerDiceTable.DebugWick, dbgDist = PokerDiceTable.DebugNoDistance;
                            PokerDiceTable.DebugWick = true; PokerDiceTable.DebugNoDistance = true;
                            bool sat = false, played = false, conserved = false, left = false, brokeStays = false;
                            string why = "";
                            if (table != null)
                            {
                                if (wme.Gold.Value < 100) wme.ServerAddGold(100);
                                table.ServerSit(wme);
                                for (int f = 0; f < 10 && table.WickSeat < 0; f++) yield return null;
                                sat = table.WickSeat >= 0;
                                int before = wme.Gold.Value + table.WickGold.Value;
                                int mine = table.SeatOfClient(wme.OwnerClientId);
                                if (sat && table.ServerDeal(mine, 10))
                                {
                                    table.ServerReroll(mine, 31);
                                    for (int f = 0; f < 120 && table.State.Value.Phase != (byte)PokerDiceTable.Phase.Showdown; f++)
                                    {
                                        var st = table.State.Value;
                                        if (st.Phase == (byte)PokerDiceTable.Phase.Betting && st.Turn == mine) table.ServerAct(mine, st.Bettor == 255 ? PokerDiceTable.Act.Check : PokerDiceTable.Act.Call);
                                        yield return null;
                                    }
                                    played = table.State.Value.Phase == (byte)PokerDiceTable.Phase.Showdown;
                                    conserved = wme.Gold.Value + table.WickGold.Value == before;
                                    if (!conserved) why = " (" + before + " -> " + (wme.Gold.Value + table.WickGold.Value) + ")";
                                }
                                table.ServerLeave(wme.OwnerClientId);
                                for (int f = 0; f < 10 && table.WickSeat >= 0; f++) yield return null;
                                left = table.WickSeat < 0;
                                int purse = table.WickGold.Value;
                                table.WickGold.Value = 5;
                                table.ServerSit(wme);
                                for (int f = 0; f < 6; f++) yield return null;
                                brokeStays = table.WickSeat < 0;
                                table.ServerLeave(wme.OwnerClientId);
                                table.WickGold.Value = purse;

                                for (int f = 0; f < 6; f++) yield return null;
                            }
                            bool holds = PokerDiceTable.WickHold(new[] { 3, 3, 5, 6, 1 }) == 3 && PokerDiceTable.WickHold(new[] { 2, 3, 4, 5, 6 }) == 31;
                            PokerDiceTable.DebugWick = dbgWick; PokerDiceTable.DebugNoDistance = dbgDist;
                            Log("old wick", "table " + (table != null) + ", sat with a lone player " + sat + ", played the hand to showdown " + played + ", gold only moved " + conserved + why + ", left with the player " + left + ", never sits broke " + brokeStays + ", holds pairs and straights " + holds,
                                table != null && sat && played && conserved && left && brokeStays && holds);
                        }
                        Log("camp pastimes", "well fished up " + (caught ?? "nothing") + "; three bulls " + s + " paid " + paid + ", again " + again + " paid " + paidAgain + ", a wide knife scores " + miss + ", board best " + (board != null ? board.Best.Value : -1) + ", stations placed " + spots,
                            caught != null && s == 30 && paid == KnifeBoard.PerfectGold && again == 30 && paidAgain == 0 && miss == 0 && board.Best.Value == 30 && spots);
                    }
                    dc.ServerDebugClearQuests();
                }

                var notice = FindObjectsByType<BountyNotice>(FindObjectsSortMode.None).FirstOrDefault();
                if (notice != null)
                {
                    lobbyMotorFor(local).Teleport(notice.transform.position + notice.transform.forward * 1.4f + Vector3.up * 0.1f, Quaternion.LookRotation(-notice.transform.forward));
                    yield return new WaitForSeconds(0.3f);
                    notice.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.3f);
                    bool fromBoard = dc.Quests.Count == 1 && dc.Quests[0].Giver == notice.Kind.Value && dc.Quests[0].Status == DungeonDirector.ContractStatus.Taken;
                    Log("bounty board", FindObjectsByType<BountyNotice>(FindObjectsSortMode.None).Length + " notices, took " + (dc.Quests.Count > 0 ? UI.Dialogue.NameOf(dc.Quests[0].Who) + "'s " + DungeonDirector.ContractName(dc.Quests[0].Contract) : "nothing"), fromBoard);
                }

                int seatN = 0;
                foreach (var pl in PlayerLife.All) if (pl != null) pl.Seat.Value = (sbyte)(seatN++ % CarriageRide.SeatCount);
                float boardBy = Time.time + 18f;
                bool rode = false, pinned = false;
                while (dc.Phase.Value != RunPhase.Exploring && Time.time < boardBy)
                {
                    if (CarriageRide.Instance != null && CarriageRide.Instance.Riding)
                    {
                        rode = true;
                        pinned |= Vector3.Distance(local.transform.position, CarriageRide.Instance.SeatPosition(local.GetComponent<PlayerLife>().Seat.Value >= 0 ? local.GetComponent<PlayerLife>().Seat.Value : 0)) < 0.6f;
                    }
                    yield return null;
                }
                Log("carriage ride", "seated " + seatN + ", rode out " + rode + ", rode on the seat " + pinned + ", floor started " + (dc.Phase.Value == RunPhase.Exploring), rode && dc.Phase.Value == RunPhase.Exploring);
                yield return new WaitForSeconds(1.5f);
                bool live = true; foreach (var q in dc.Quests) if (q.Status == DungeonDirector.ContractStatus.Taken) live = false;
                Log("contract live", dc.Quests.Count + " quest(s), " + (dc.Quests.Count > 0 ? DungeonDirector.ContractName(dc.Quests[0].Contract) + " " + dc.Quests[0].Status + ", goal " + dc.Quests[0].Goal : "none"), live);

                {
                    bool qdOk = false; string qdWhy = "did not finish";
                    yield return dc.ServerDebugQuestDungeon((ok, why) => { qdOk = ok; qdWhy = why; });
                    Log("quests on the floor", qdWhy, qdOk);
                }

                {
                    var ix = new System.Text.StringBuilder();
                    bool ixOk = true;
                    var origin = local.transform.position;
                    Vector3 Spot(float x, float z)
                    {
                        var p = origin + new Vector3(x, 0f, z);
                        return UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;
                    }
                    EnemyBrain Dummy(Vector3 at)
                    {
                        var e = dc.ServerDebugSpawn("skeleton", at, false);
                        if (e != null) { e.ServerStun(30f); e.GetComponent<Health>().ServerSetMax(4000f, refill: true); }
                        return e;
                    }
                    var made = new System.Collections.Generic.List<EnemyBrain>();

                    int slicks0 = OilSlick.All.Count;
                    var oilAt = Spot(14f, 0f);
                    var jar = dc.ServerDebugBreakable(Breakable.Kind.OilJar, oilAt);
                    var bowl = dc.ServerDebugBreakable(Breakable.Kind.FireBowl, oilAt + Vector3.right * 2.2f);
                    yield return null;
                    jar.Health.ServerDamage(10f, oilAt + Vector3.up, local.NetworkObjectId);
                    yield return null;
                    var slickA = OilSlick.All.Count > slicks0 ? OilSlick.All[OilSlick.All.Count - 1] : null;
                    bool spilled = slickA != null && !slickA.Burning;
                    bowl.Health.ServerDamage(50f, bowl.transform.position - Vector3.right, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.3f);
                    bool bowlLit = slickA != null && slickA.Burning;
                    ix.Append("oil spilled " + spilled + ", bowl lit it " + bowlLit);
                    ixOk &= spilled && bowlLit;

                    var burner = Dummy(Spot(-14f, 0f));
                    yield return new WaitForSeconds(0.2f);
                    var slickB = dc.ServerSpawnOil(burner != null ? burner.transform.position : Spot(-14f, 0f), false, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.1f);
                    float hp0 = burner != null ? burner.GetComponent<Health>().Current.Value : 0f;
                    if (burner != null) burner.GetComponent<Health>().ServerScorch(2f, local.NetworkObjectId);
                    yield return new WaitForSeconds(1.3f);
                    bool scorchLit = slickB.Burning && burner != null && burner.GetComponent<Health>().Current.Value < hp0;
                    ix.Append(", scorch lit and burned " + scorchLit);
                    ixOk &= scorchLit;
                    if (burner != null) made.Add(burner);

                    var pillarAt = Spot(0f, 14f);
                    var pillar = dc.ServerDebugBreakable(Breakable.Kind.CrackedPillar, pillarAt);
                    var away = pillarAt - local.transform.position; away.y = 0f;
                    var fallDir = pillar.DebugClearFall(away.normalized);
                    var crushed = Dummy(pillarAt + fallDir * 2.6f);
                    yield return new WaitForSeconds(0.2f);
                    float cp0 = crushed != null ? crushed.GetComponent<Health>().Current.Value : 0f;
                    pillar.Health.ServerDamage(1e4f, origin + Vector3.up, local.NetworkObjectId);
                    yield return new WaitForSeconds(Breakable.PillarWarn + 0.4f);
                    bool pillarHit = crushed != null && crushed.GetComponent<Health>().Current.Value < cp0 - 100f;
                    ix.Append(", pillar crushed " + pillarHit + " (fall turned " + Vector3.Angle(away, fallDir).ToString("F0") + " deg from the hitter)");
                    ixOk &= pillarHit;
                    if (crushed != null) made.Add(crushed);

                    var doorRoom = DungeonDirector.Layout.Rooms.FirstOrDefault(r => r.Doors.Any(d => d) && r.Size.x >= 14f && r.Size.y >= 14f && !r.Under);
                    if (doorRoom != null)
                    {
                        int side = System.Array.IndexOf(doorRoom.Doors, true);
                        var d = DungeonLayout.Dir[side];
                        var outward = new Vector3(d.x, 0f, d.y);
                        var doorAt = doorRoom.Center + outward * ((d.x != 0 ? doorRoom.Size.x : doorRoom.Size.y) / 2f);
                        var byDoor = dc.ServerDebugBreakable(Breakable.Kind.CrackedPillar, doorAt - outward * 3.5f);
                        yield return null;
                        var spare = byDoor.DebugClearFall(outward);
                        int across = 0;
                        for (float t = 0.6f; t <= Breakable.PillarLength; t += 0.6f) if (DungeonLayout.NearDoor(doorRoom, byDoor.transform.position + spare * t, Breakable.DoorMouth)) across++;
                        byDoor.NetworkObject.Despawn();
                        ix.Append(", pillar by a door falls clear " + (across == 0) + " (turned " + Vector3.Angle(outward, spare).ToString("F0") + " deg)");
                        ixOk &= across == 0;
                    }

                    var under = Dummy(Spot(0f, -14f));
                    yield return new WaitForSeconds(0.2f);
                    var hang = under != null ? under.transform.position : Spot(0f, -14f);
                    var chand = dc.ServerDebugChandelier(hang + Vector3.right * 4f, hang);
                    yield return new WaitForSeconds(0.2f);
                    float ch0 = under != null ? under.GetComponent<Health>().Current.Value : 0f;
                    chand.ServerDebugDrop(local.NetworkObjectId);
                    yield return new WaitForSeconds(Chandelier.FallSeconds + 0.4f);
                    float ch1 = under != null ? under.GetComponent<Health>().Current.Value : 0f;
                    bool chandHit = under != null && ch1 < ch0 - 100f;
                    ix.Append(", chandelier crushed " + chandHit + (chandHit ? "" : " (" + ch0.ToString("F0") + " -> " + ch1.ToString("F0") + ", " + (under != null ? Vector3.Distance(under.transform.position, hang).ToString("F1") + " m off" : "no dummy") + ")"));
                    ixOk &= chandHit;
                    if (under != null) made.Add(under);

                    var prog = local.GetComponent<PlayerProgress>();
                    byte blessing0 = prog.ActiveBlessing.Value;
                    prog.ServerClearBlessing();
                    var vigil = dc.ServerDebugVigil(origin + Vector3.up * 0.05f);
                    yield return null;
                    foreach (var c in vigil) c.ServerLight(prog);
                    yield return null;
                    bool kept = vigil.Count == 4 && vigil.TrueForAll(c => c.Kept.Value) && prog.ActiveBlessing.Value != 0;

                    var snuffer = Dummy(oilAt + Vector3.forward * 8f);
                    yield return null;
                    var nearSnuffer = (snuffer != null ? snuffer.transform.position : oilAt + Vector3.forward * 8f) + Vector3.right * 0.6f;
                    var snuffSet = dc.ServerDebugVigil(nearSnuffer - Vector3.forward * 3f);
                    yield return null;
                    snuffSet[0].ServerLight(prog);
                    yield return new WaitForSeconds(0.6f);
                    bool snuffed = !snuffSet[0].Lit.Value;
                    ix.Append(", vigil kept " + kept + ", snuffed " + snuffed);
                    ixOk &= kept && snuffed;
                    if (snuffer != null) made.Add(snuffer);

                    var cageAt = Spot(-6f, 6f);
                    var freed = dc.ServerDebugPrisoner(cageAt, Quaternion.identity);
                    var foe = Dummy(cageAt + Vector3.forward * 2.5f);
                    yield return null;
                    float f0 = foe != null ? foe.GetComponent<Health>().Current.Value : 0f;
                    freed.ServerOpen(true);
                    yield return new WaitForSeconds(4f);
                    bool fought = freed.IsFree && foe != null && foe.GetComponent<Health>().Current.Value < f0;
                    var enemiesBefore = new System.Collections.Generic.HashSet<EnemyBrain>(EnemyBrain.All);
                    var bait = dc.ServerDebugPrisoner(Spot(6f, 6f), Quaternion.identity);
                    yield return null;
                    bait.ServerOpen(false);
                    yield return new WaitForSeconds(0.3f);
                    bool baited = false;
                    foreach (var eb in EnemyBrain.All) if (eb != null && !enemiesBefore.Contains(eb)) baited = true;
                    baited &= bait == null || !bait.IsSpawned;
                    ix.Append(", prisoner fought " + fought + ", bait " + baited);
                    ixOk &= fought && baited;
                    if (foe != null) made.Add(foe);
                    foreach (var eb in EnemyBrain.All) if (eb != null && !enemiesBefore.Contains(eb)) made.Add(eb);

                    foreach (var e in made) if (e != null && !e.IsDead) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                    if (freed != null && freed.IsSpawned) freed.NetworkObject.Despawn();
                    foreach (var s in OilSlick.All.ToArray()) if (s != null && s.IsSpawned) s.NetworkObject.Despawn();
                    if (blessing0 != 0) prog.ServerBless((Blessing)blessing0); else prog.ServerClearBlessing();
                    yield return new WaitForSeconds(0.3f);
                    Log("dungeon interactables", ix.ToString(), ixOk);
                }

                {
                    var o = local.transform.position;
                    int chests0 = FindObjectsByType<Chest>(FindObjectsSortMode.None).Length;
                    int solved0 = dc.PuzzlesSolved;
                    var pw = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Watchers, o + new Vector3(14f, 0f, 14f), o + new Vector3(14f, 0f, 19.5f));
                    yield return null; yield return null;
                    var statues = PuzzleStatue.All.Where(s => s != null && s.Group.Value == pw.RoomId.Value).ToList();
                    bool allAway = statues.Count == 4 && statues.All(s => !s.Watching);
                    bool unsolvedEarly = true;
                    for (int k = 0; k < statues.Count; k++)
                    {
                        for (int turn = 0; turn < 4 && !statues[k].Watching; turn++) statues[k].ServerTurn(true);
                        if (k < statues.Count - 1 && pw.Solved.Value) unsolvedEarly = false;
                    }
                    yield return new WaitForSeconds(0.3f);
                    bool wSolved = pw.Solved.Value && statues.All(s => s.Solved.Value);
                    var pc2 = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Chimes, o + new Vector3(-14f, 0f, 14f), o + new Vector3(-14f, 0f, 19.5f));
                    yield return null; yield return null;
                    int len = pc2.Length.Value;
                    bool noRepeats = true;
                    for (int k = 1; k < len; k++) if (pc2.NoteAt(k) == pc2.NoteAt(k - 1)) noRepeats = false;
                    pc2.ServerStep(pc2.NoteAt(0));
                    pc2.ServerStep((pc2.NoteAt(1) + 1) % 4);
                    bool reset = pc2.Step.Value == 0 && pc2.Wrongs == 1 && !pc2.Solved.Value;
                    for (int k = 0; k < len; k++) pc2.ServerStep(pc2.NoteAt(k));
                    yield return new WaitForSeconds(0.3f);
                    bool cSolved = pc2.Solved.Value;

                    var pm = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Mirrors, o + new Vector3(0f, 0f, -16f), o + new Vector3(0f, 0f, -22.5f));
                    yield return null; yield return null;
                    var mirrors = PuzzleMirror.All.Where(m => m != null && m.Group.Value == pm.RoomId.Value).ToList();
                    bool startsDark = mirrors.Count == 4 && !pm.BeamHits() && !pm.Solved.Value;
                    foreach (var m in mirrors) if (m.State.Value != m.SolutionState) m.ServerTurn(true);
                    yield return new WaitForSeconds(0.3f);
                    bool mSolved = pm.Solved.Value && mirrors.All(m => m.Solved.Value);

                    var ps = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Scales, o + new Vector3(16f, 0f, -16f), o + new Vector3(16f, 0f, -22.5f));
                    yield return null; yield return null;
                    var urns = Carryable.All.OfType<ScaleWeight>().Where(u => u != null && u.Group.Value == ps.RoomId.Value).ToList();
                    var answer = ScaleAnswer(urns, ps.Target.Value);
                    bool noSingle = urns.All(u => u.Weight.Value != ps.Target.Value);
                    var off = urns.Where(u => !answer.Contains(u)).ToList();

                    var wrongSet = off.Sum(u => u.Weight.Value) == ps.Target.Value ? off.Skip(1).ToList() : off;
                    foreach (var u in wrongSet) u.ServerDrop(ps.LoadPan);
                    yield return new WaitForSeconds(0.3f);
                    int wrongLoad = ps.Load.Value;
                    yield return new WaitForSeconds(PuzzleRoom.BalanceHold + 0.3f);
                    bool shutWhenWrong = !ps.Solved.Value && wrongLoad != ps.Target.Value;
                    foreach (var u in off) u.ServerDrop(ps.Centre.Value - ps.AxisB * 3f);
                    foreach (var u in answer) u.ServerDrop(ps.LoadPan + ps.AxisB * 0.6f);
                    yield return new WaitForSeconds(0.3f);
                    bool onPan = answer.All(u => Mathf.Abs(u.Rest.Value.y - ps.Centre.Value.y - PuzzleRoom.PanTop(1f, ps.TiltFor(ps.Load.Value))) < 0.3f);
                    yield return new WaitForSeconds(PuzzleRoom.BalanceHold + 0.4f);
                    bool sSolved = ps.Solved.Value && ps.Load.Value == ps.Target.Value;
                    int chests = FindObjectsByType<Chest>(FindObjectsSortMode.None).Length - chests0;
                    Log("puzzle rooms", "watchers 4 looking away " + allAway + ", not open till the last " + unsolvedEarly + ", opened " + wSolved + "; chimes " + len + " notes, no repeats " + noRepeats + ", wrong plate resets " + reset + ", tune opens " + cSolved + "; mirrors " + mirrors.Count + " start dark " + startsDark + ", light reaches the crystal " + mSolved
                        + "; scales " + urns.Count + " urns for " + ps.Target.Value + ", no single urn " + noSingle + ", load " + wrongLoad + " stays shut " + shutWhenWrong + ", urns on the pan " + onPan + ", level opens " + sSolved
                        + "; chests " + chests + ", solved " + (dc.PuzzlesSolved - solved0),
                        allAway && unsolvedEarly && wSolved && len >= 4 && noRepeats && reset && cSolved && startsDark && mSolved
                        && urns.Count == PuzzleRoom.ScaleWeights && answer.Count >= 2 && noSingle && shutWhenWrong && onPan && sSolved && chests >= 4 && dc.PuzzlesSolved - solved0 == 4);
                }
                Log("next floor", "depth " + dc.Floor.Value.y + ", weapon kept +" + pc.WeaponLevel.Value, dc.Floor.Value.y == 1 && pc.WeaponLevel.Value >= 2);

                dc.ServerDebugStartFloor(2);
                yield return new WaitForSeconds(2f);
                Log("act two", "floor " + (dc.Floor.Value.y + 1) + " is act " + (DungeonDirector.Act(dc.Floor.Value.y) + 1) + " (" + DungeonTheme.ForDepth(dc.Floor.Value.y).Name + "), boss " +
                    (BossBrain.Active != null ? BossBrain.Active.DisplayName : "none"), DungeonDirector.Act(dc.Floor.Value.y) == 1 && BossBrain.Active is WardenBrain);
                {
                    var wl = DungeonDirector.Layout;
                    var wm = local.GetComponent<FirstPersonMotor>();
                    var wh = local.GetComponent<Health>();
                    bool drifts = false;
                    if (wl.Currents.Count > 0)
                    {
                        var c0 = wl.Currents[0];
                        var mid = Vector3.Lerp(c0.From, c0.To, 0.5f);
                        var flow = DungeonDirector.DriftAt(new Vector3(mid.x, 0f, mid.z));
                        var axis = c0.To - c0.From; axis.y = 0f;
                        drifts = flow.magnitude > 1f && Vector3.Dot(flow.normalized, axis.normalized) > 0.9f;
                    }
                    int sluices = FindObjectsByType<SluiceWheel>(FindObjectsSortMode.None).Length;

                    bool launched = false, tossed = false;
                    float peak = 0f;
                    if (wl.Vents.Count > 0)
                    {
                        int ventPick = wl.Vents.FindIndex(v => v.At.y > -1f);
                        var v0 = wl.Vents[Mathf.Max(0, ventPick)];
                        foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (!(e is BossBrain) && Vector3.Distance(e.transform.position, v0.At) < 14f) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                        var toss = dc.ServerDebugSpawn("skeleton", v0.At + Vector3.right * 0.8f, false, true);
                        if (toss != null)
                        {
                            toss.ServerStun(DungeonDirector.VentPeriod + 4f);
                            if (!DungeonDirector.OnVent(v0, toss.transform.position) && toss.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var tossAgent)) tossAgent.Warp(v0.At + Vector3.right * 0.5f);
                        }
                        wm.Teleport(v0.At + Vector3.left * 0.5f + Vector3.up * 0.1f, Quaternion.identity);
                        wh.ServerSetFraction(1f);
                        float th0 = toss != null ? toss.GetComponent<Health>().Current.Value : 0f;
                        float baseY = local.transform.position.y;
                        int bursts = 0;
                        for (float w = 0f; w < DungeonDirector.VentPeriod + 2.5f && !(launched && tossed); w += 0.05f)
                        {
                            yield return new WaitForSeconds(0.05f);
                            if (DungeonDirector.StateOf(v0) == DungeonDirector.VentState.Burst) bursts++;
                            peak = Mathf.Max(peak, local.transform.position.y - baseY);
                            launched = peak > 2f;
                            tossed = toss != null && toss.IsStunned && toss.GetComponent<Health>().Current.Value < th0;
                        }
                        if (!tossed) Debug.Log("[Smoke] vent toss: skeleton " + (toss == null ? "not spawned" : "at " + toss.transform.position + " on vent " + DungeonDirector.OnVent(v0, toss.transform.position, 0.3f) + ", hp " + toss.GetComponent<Health>().Current.Value.ToString("F0") + "/" + th0.ToString("F0")) + ", vent " + v0.At + ", burst frames " + bursts);
                        if (toss != null && toss.IsSpawned) toss.GetComponent<Health>().ServerDamage(1e6f, toss.transform.position);
                        if (!launched)
                        {
                            var ventRoom = wl.RoomAt(v0.At);
                            float roof = Physics.Raycast(v0.At + Vector3.up * 0.3f, Vector3.up, out var roofHit, 30f, ~0, QueryTriggerInteraction.Ignore) ? roofHit.distance : -1f;
                            Debug.Log("[Smoke] vent check: vent at " + v0.At + " room " + (ventRoom != null ? ventRoom.Id + " " + ventRoom.Feature : "none") + ", feet " + local.transform.position + " on vent " + DungeonDirector.OnVent(v0, local.transform.position)
                                + ", burst frames " + bursts + ", flooded " + DungeonDirector.FloodedNow + ", pinned " + wm.Pinned + ", frozen " + wm.Frozen + ", roof " + roof.ToString("F1") + (roof > 0f ? " " + roofHit.collider.name : ""));
                        }
                        yield return new WaitForSeconds(1.5f);
                    }

                    var spot = local.transform.position;
                    float level0 = DungeonDirector.WaterSurface(spot) ?? -10f;
                    bool opened = dc.ServerOpenSluice();
                    yield return new WaitForSeconds(DungeonDirector.DrainFall + 0.6f);
                    float drained = DungeonDirector.WaterSurface(spot) ?? -10f;
                    bool stillCurrent = wl.Currents.Count > 0 && DungeonDirector.DriftAt(new Vector3(Vector3.Lerp(wl.Currents[0].From, wl.Currents[0].To, 0.5f).x, 0f, Vector3.Lerp(wl.Currents[0].From, wl.Currents[0].To, 0.5f).z)) != Vector3.zero;
                    bool reopen = dc.ServerOpenSluice();
                    dc.ServerDebugSluiceAt(NetworkManager.Singleton.ServerTime.Time - DungeonDirector.DrainFall - DungeonDirector.DrainHold - DungeonDirector.DrainRefill - 0.2);
                    yield return new WaitForSeconds(0.3f);
                    float back = DungeonDirector.WaterSurface(spot) ?? -10f;

                    var flat = local.transform.forward; flat.y = 0f; flat = flat.sqrMagnitude > 0.01f ? flat.normalized : Vector3.forward;
                    var iceAt = new Vector3(spot.x, 0.2f, spot.z) + flat * 4f;
                    bool iceFound = false;
                    for (int ring = 1; ring <= 4 && !iceFound; ring++)
                        for (int turn = 0; turn < 8 && !iceFound; turn++)
                        {
                            var probe = new Vector3(spot.x, 0.2f, spot.z) + Quaternion.Euler(0f, turn * 45f, 0f) * flat * (ring * 2f);
                            if (!DungeonDirector.Freezable(probe, out _)) continue;
                            iceAt = probe;
                            iceFound = true;
                        }
                    if (!iceFound)
                        foreach (var room in wl.Rooms)
                        {
                            var probe = new Vector3(room.Center.x, 0.2f, room.Center.z);
                            if (!DungeonDirector.Freezable(probe, out _)) continue;
                            iceAt = probe;
                            iceFound = true;
                            break;
                        }
                    int floes0 = DungeonDirector.Floes.Count;
                    dc.ServerDebugFreeze(iceAt, DungeonDirector.FlaskIceRadius);
                    yield return new WaitForSeconds(0.3f);
                    bool iceSolid = Physics.RaycastAll(new Vector3(iceAt.x, 3f, iceAt.z), Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore).Any(ih => ih.collider.GetComponentInParent<Art.IceFloe>() != null);
                    bool onIce = DungeonDirector.OnIce(new Vector3(iceAt.x, back + 0.05f, iceAt.z));
                    dc.ServerDebugSluiceAt(-1000.0);
                    Log("water ways", "currents " + wl.Currents.Count + " drift " + drifts + ", vents " + wl.Vents.Count + " launched " + launched + " (" + peak.ToString("F1") + " m) tossed " + tossed
                        + ", sluices " + sluices + " opened " + opened + " water " + level0.ToString("F2") + " -> " + drained.ToString("F2") + " -> " + back.ToString("F2") + ", current while drained " + stillCurrent + ", reopen refused " + !reopen
                        + ", ice floes " + floes0 + " -> " + DungeonDirector.Floes.Count + " solid " + iceSolid + " on ice " + onIce + (iceFound ? "" : " (no freezable water found)"),
                        (wl.Currents.Count == 0 || drifts) && wl.Vents.Count > 0 && launched && tossed && sluices > 0 && opened && drained < -4f && Mathf.Abs(back - level0) < 0.05f && !stillCurrent && !reopen
                        && DungeonDirector.Floes.Count > floes0 && iceSolid && onIce);
                }
                {
                    int spawnPoints = 0, atDoors = 0;
                    var doorSpots = new System.Collections.Generic.List<string>();
                    foreach (var room in DungeonDirector.Layout.Rooms)
                        foreach (var sp in room.EnemySpawns)
                        {
                            spawnPoints++;
                            if (sp.y >= 0.5f || !DungeonLayout.NearDoor(room, sp)) continue;
                            atDoors++;
                            doorSpots.Add(room.Kind + "/" + room.Feature + " y " + sp.y.ToString("F1"));
                        }
                    Log("door spawns clear", spawnPoints + " spawn points, " + atDoors + " within " + DungeonLayout.DoorClear + " m of a doorway" + (doorSpots.Count > 0 ? ": " + string.Join(", ", doorSpots) : ""), spawnPoints > 0 && atDoors == 0);
                }
                {
                    {
                        var here = local.transform.position;
                        var clear = here;
                        for (int k = 0; k < 24; k++)
                        {
                            var probe = new Vector3(here.x, 0.1f, here.z) + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * (4f + 2f * (k / 8));
                            if (!UnityEngine.AI.NavMesh.SamplePosition(probe, out var dry, 1f, UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(dry.position.y) > 0.4f) continue;
                            if (DungeonDirector.Layout.Vents.Exists(v => Vector3.Distance(Flat3(v.At), Flat3(dry.position)) < DungeonDirector.VentRadius + 2.5f)) continue;
                            clear = dry.position;
                            break;
                        }
                        local.GetComponent<FirstPersonMotor>().Teleport(clear + Vector3.up * 0.1f, local.transform.rotation);
                        yield return new WaitForSeconds(0.3f);
                    }
                    var fallLife = local.GetComponent<PlayerLife>();
                    var fallHp = fallLife.Health;
                    var along = local.transform.forward;
                    along.y = 0f;
                    int fall = dc.ServerDebugDeadfall(local.transform.position, along.normalized);
                    fallHp.Shield.Value = 0f;
                    fallHp.ServerSetFraction(1f);
                    float fallLost = 0f;
                    System.Action<float, ulong> onFallLost = (l, from) => fallLost += l;
                    fallHp.DamagedServer += onFallLost;
                    dc.ServerTripDeadfall(fall, fallLife);
                    yield return new WaitForSeconds(0.3f);
                    float early = fallLost;
                    yield return new WaitForSeconds(DungeonDirector.DeadfallDelay);
                    fallHp.DamagedServer -= onFallLost;
                    float fallDist = fall >= 0 ? Vector3.Distance(Flat3(local.transform.position), Flat3(DungeonDirector.Layout.Deadfalls[fall].At)) : -1f;
                    bool dropped = fall >= 0 && (dc.DeadfallSprung.Value & (1UL << fall)) != 0;
                    Log("deadfall", "slot " + fall + " of " + DungeonDirector.Layout.Deadfalls.Count + ", before the drop " + early.ToString("F0") + ", lost " + fallLost.ToString("F0") + " of " + fallHp.Max.Value.ToString("F0") + ", dropped " + dropped + ", stood " + fallDist.ToString("F1") + " m off at height " + local.transform.position.y.ToString("F1") + ", shield " + fallHp.Shield.Value.ToString("F0") + ", modifiers " + fallHp.IncomingModifiers.Count,
                        fall >= 0 && fallLost >= fallHp.Max.Value * 0.2f && dropped);
                }
                {
                    var gateAt = local.transform.position + local.transform.forward * 30f;
                    gateAt.y = local.transform.position.y;
                    var pickGate = dc.ServerDebugGate(gateAt, gateAt + local.transform.forward * 5f);
                    yield return new WaitForSeconds(0.3f);
                    bool sides = pickGate.OutsideOf(gateAt - local.transform.forward * 2f) && !pickGate.OutsideOf(gateAt + local.transform.forward * 2f);
                    bool shut = pickGate.Closed.Value && pickGate.CanPick;
                    pickGate.ServerPickFor(Portcullis.PickSeconds * 0.25f, 2f);
                    float half = pickGate.PickProgress.Value;
                    pickGate.ServerPickFor(Portcullis.PickSeconds * 0.3f, 2f);
                    yield return new WaitForSeconds(0.2f);
                    bool sprung = !pickGate.Closed.Value;
                    yield return new WaitForSeconds(Portcullis.PickOpenSeconds + 0.4f);
                    bool shutAgain = pickGate != null && pickGate.Closed.Value;
                    if (pickGate != null && pickGate.IsSpawned) pickGate.NetworkObject.Despawn();
                    Log("gate lockpick", "shut " + shut + ", two hands: " + half.ToString("F2") + " after a quarter of the time, sprung " + sprung + ", shut again " + shutAgain + ", sides " + sides,
                        shut && Mathf.Abs(half - 0.5f) < 0.02f && sprung && shutAgain && sides);
                }
                {
                    var hunter = BossBrain.Active;
                    var hh = local.GetComponent<Health>();
                    if (hunter != null)
                    {
                        foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (!(e is BossBrain) && Vector3.Distance(e.transform.position, local.transform.position) < 20f) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                        hh.ServerSetFraction(1f);
                        float h0 = hh.Current.Value;
                        int thrown0 = hunter.HuntsThrown;

                        hh.Shield.Value = 0f;

                        int blows = 0;
                        ulong hunterId = hunter.NetworkObjectId;
                        System.Action<Health, float, ulong> countBlows = (t, d, f) => { if (t == hh && f == hunterId) blows++; };
                        Health.ServerAnyDamaged += countBlows;
                        int hits0 = hunter.StrikeHits;
                        hunter.ServerHuntNow();
                        yield return new WaitForSeconds(1.45f);
                        Health.ServerAnyDamaged -= countBlows;
                        bool struck = blows > 0 || hh.Current.Value < h0 || hunter.StrikeHits > hits0;
                        Debug.Log("[Smoke] hunt strike hits " + (hunter.StrikeHits - hits0) + ", last dealt " + hunter.LastStrikeDealt + ", blows " + blows);
                        hh.ServerSetFraction(1f);
                        hunter.ServerHuntNow();
                        yield return new WaitForSeconds(0.2f);
                        Log("boss hunts", "hunts " + thrown0 + " -> " + hunter.HuntsThrown + ", a standing player was struck " + struck + " (strike " + Vector3.Distance(hunter.LastStrikeAt, local.transform.position).ToString("F1") + " m off, targetable " + local.GetComponent<PlayerLife>().Targetable + ", hp " + h0.ToString("F0") + " -> " + hh.Current.Value.ToString("F0") + ")" + ", tell x" + Difficulty.Tell(dc.Floor.Value.y).ToString("F2") + ", summons solo " + Difficulty.SummonCount(4, 1) + " / four " + Difficulty.SummonCount(4, 4),
                            hunter.HuntsThrown == thrown0 + 2 && struck && Difficulty.SummonCount(4, 1) < Difficulty.SummonCount(4, 4));
                        yield return new WaitForSeconds(1.4f);
                        hh.ServerSetFraction(1f);

                        {
                            var bhp = hunter.GetComponent<Health>();
                            float plain = 0f, broken = 0f;

                            bool wasDormant = hunter.Dormant;
                            hunter.Dormant = false;
                            hunter.ServerDebugBreak();
                            yield return null;
                            bool held = hunter.InEntrance, brk = hunter.Broken.Value;
                            float mult = 1f;
                            foreach (var mod in bhp.IncomingModifiers) mult = mod(mult, Vector3.zero);
                            broken = mult;
                            yield return new WaitForSeconds(BossBrain.BreakSeconds + 0.4f);
                            mult = 1f;
                            foreach (var mod in bhp.IncomingModifiers) mult = mod(mult, Vector3.zero);
                            plain = mult;
                            hunter.Dormant = wasDormant;
                            Log("boss stagger", "broken " + brk + ", held " + held + ", damage x" + (plain > 0f ? (broken / plain).ToString("F2") : "?") + ", recovered " + !hunter.Broken.Value + " (meter " + hunter.Stagger.Value.ToString("F2") + ")",
                                brk && held && !hunter.Broken.Value && (plain <= 0f || Mathf.Abs(broken / plain - BossBrain.BreakTaken) < 0.05f));
                        }
                    }
                }
                dc.ServerDebugTide();
                yield return new WaitForSeconds(0.3f);
                var floorSpot = DungeonDirector.Layout.StartRoom.Center + Vector3.up * 0.05f;
                Log("tide", "level " + DungeonDirector.TideLevel.ToString("F2") + ", slow " + DungeonDirector.WaterSlow(floorSpot).ToString("F2"), DungeonDirector.WaterSlow(floorSpot) < 1f);
            }

            if (net.IsServer && local != null && DungeonDirector.Layout != null)
            {
                var me2 = local.GetComponent<FirstPersonMotor>();
                var deb2 = local.GetComponent<PlayerDebuffs>();
                var hp2 = local.GetComponent<Health>();

                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (!e.IsDead && !(e is BossBrain) && Vector3.Distance(e.transform.position, local.transform.position) < 30f) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                yield return new WaitForSeconds(0.3f);
                var ent = DungeonDirector.Instance.ServerDebugSpawnEntling(local.transform.position + local.transform.forward * 5f);
                if (ent != null) { ent.ServerDebugPlace(local.transform.position + local.transform.forward * 1.6f); ent.ServerAggroNearest(); }
                bool held = false;
                for (float t = 0f; t < 9f && ent != null && !held; t += 0.2f) { hp2.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); held = deb2.Entangled; }
                bool cantMove = deb2.Rooted && deb2.SpeedMultiplier == 0f;
                if (ent != null) ent.GetComponent<Health>().ServerDamage(1e6f, ent.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.4f);
                Log("entling", "held " + held + ", rooted " + cantMove + ", free after it died " + !deb2.Entangled +
                    (held ? "" : " (target " + (ent != null && ent.CurrentTarget != null ? ent.CurrentTarget.name : "none") + ", dist " + (ent != null ? Vector3.Distance(ent.transform.position, local.transform.position).ToString("F1") : "-") +
                    ", targetable " + PlayerLife.CanTarget(local.GetComponent<Health>()) + ")"), ent != null && held && cantMove && !deb2.Entangled);
                deb2.ServerMania(1f);
                yield return new WaitForSeconds(0.2f);
                bool manic = deb2.Manic && !local.GetComponent<PlayerLife>().CanAct;

                bool psalter = local.GetComponent<PlayerProgress>().HasRelic(Relic.IronPsalter);
                deb2.ServerCleanse();
                Log("mania", (psalter ? "immune (Iron Psalter), " : "") + "manic " + manic + ", cleansed " + !deb2.Manic, (manic || psalter) && !deb2.Manic);

                var pp2 = local.GetComponent<PlayerProgress>();

                if (!pp2.HasRelic(Relic.IronPsalter) && pp2.RelicCount >= Relics.MaxCarried) pp2.ServerDebugRemoveRelic(pp2.RelicAt(0));
                pp2.ServerAddRelic(Relic.IronPsalter);
                yield return new WaitForSeconds(4f);
                deb2.ServerMania(1f);
                yield return new WaitForSeconds(0.2f);
                Log("iron psalter", "maddened " + deb2.Manic, !deb2.Manic);
                deb2.ServerCleanse();
                hp2.ServerSetFraction(1f);
            }

            Log("falloff", "at 30% " + Arrows.Falloff(9f, 30f).ToString("F2") + ", at 75% " + Arrows.Falloff(22.5f, 30f).ToString("F2") + ", at the end " + Arrows.Falloff(30f, 30f).ToString("F2"),
                Arrows.Falloff(9f, 30f) >= 0.999f && Arrows.Falloff(30f, 30f) <= Arrows.FalloffFloor + 0.001f && Arrows.Falloff(22.5f, 30f) < 1f);

            if (net.IsServer && local != null && DungeonDirector.InLobby == false)
            {
                var tp = local.GetComponent<PlayerProgress>();
                if (tp.WeaponPath.Value == 0) tp.WeaponPath.Value = 1;
                tp.ServerAddEmbers(3000);
                tp.ServerAddGold(3000);
                int goldBefore = tp.Gold.Value, embersBefore = tp.Embers.Value;
                float multBefore = tp.AttackMultiplier;
                int guard = 0;
                var offered = new System.Collections.Generic.List<Progression.Edge>();
                while (tp.WeaponLevel.Value < World.Anvil.MaxLevel && guard++ < 16)
                {
                    if (tp.OpenEdgeSlot >= 0)
                    {
                        var o = tp.EdgeOffer(tp.OpenEdgeSlot);
                        offered.AddRange(o);
                        tp.ServerChooseEdge(o[1]);
                    }
                    tp.ServerUpgradeWeapon();
                }
                Log("anvil to +10", "level " + tp.WeaponLevel.Value + ", embers spent " + (embersBefore - tp.Embers.Value) + ", gold spent " + (goldBefore - tp.Gold.Value) + ", attack x" + multBefore.ToString("F2") + " -> x" + tp.AttackMultiplier.ToString("F2"),
                    tp.WeaponLevel.Value == World.Anvil.MaxLevel && embersBefore > tp.Embers.Value && goldBefore == tp.Gold.Value);

                bool edgesOk = true;
                for (int s = 0; s < Progression.Edges.Slots; s++)
                    for (int s2 = s + 1; s2 < Progression.Edges.Slots; s2++)
                        if (tp.EdgeAt(s) == Progression.Edge.None || tp.EdgeAt(s) == tp.EdgeAt(s2)) edgesOk = false;
                if (tp.EdgeAt(Progression.Edges.Slots - 1) == Progression.Edge.None) edgesOk = false;
                bool refused = !tp.ServerChooseEdge(Progression.Edge.Stalwart);
                float preHone = tp.AttackMultiplier;
                int hones = 0;
                while (tp.ServerHone()) hones++;
                Log("edges and hones", "forged " + Progression.Edges.Name(tp.EdgeAt(0)) + ", " + Progression.Edges.Name(tp.EdgeAt(1)) + ", " + Progression.Edges.Name(tp.EdgeAt(2))
                    + " (offered " + offered.Count + "), extra pick refused " + refused + ", hones " + hones + ", attack x" + preHone.ToString("F2") + " -> x" + tp.AttackMultiplier.ToString("F2"),
                    edgesOk && refused && offered.Count == 9 && hones == World.Anvil.MaxHones && tp.AttackMultiplier > preHone * 1.14f && tp.CannotTemperReason() != null);
            }

            if (net.IsServer && local != null)
            {
                bool packOk = true;
                for (int id = 0; id < Loot.Relics.Count; id++)
                    for (int tier = 0; tier <= Loot.Relics.MaxTier; tier++)
                    {
                        byte packed = Loot.Relics.Pack((Loot.Relic)id, tier);
                        if (Loot.Relics.IdOf(packed) != (Loot.Relic)id || Loot.Relics.TierOf(packed) != tier) packOk = false;
                        if (id < 32 && packed != (byte)(id | (tier << 5))) packOk = false;
                    }
                Log("relic packing", Loot.Relics.Count + " relics x " + (Loot.Relics.MaxTier + 1) + " tiers round-trip " + packOk + ", drop rate x" + Loot.Relics.DropRate, packOk && Loot.Relics.DropRate < 1f);

                var hp = local.GetComponent<PlayerProgress>();
                var hh = local.GetComponent<Health>();
                int healedBefore = hp.HealingDone.Value;
                hh.Current.Value = Mathf.Max(1f, hh.Max.Value * 0.5f);
                hh.HealedBy(local.NetworkObjectId).ServerHeal(20f);
                int healedSelf = hp.HealingDone.Value;
                hh.ServerHeal(20f);
                Log("healing done", "credited " + healedBefore + " -> " + healedSelf + ", uncredited heal left it at " + hp.HealingDone.Value,
                    healedSelf > healedBefore && hp.HealingDone.Value == healedSelf);
                hh.Current.Value = hh.Max.Value;

                var inker = local.GetComponent<PlayerPings>();
                PlayerPings.SyncInkArena();
                int inkBefore = PlayerPings.StrokesOf(local.NetworkObjectId);
                var longStroke = new Vector2[PlayerPings.MaxStrokePoints + 20];
                for (int i = 0; i < longStroke.Length; i++) longStroke[i] = new Vector2(local.transform.position.x + i * 0.8f, local.transform.position.z);
                yield return new WaitForSeconds(PlayerPings.InkGap + 0.05f);
                bool inkSent = inker.ServerInk(longStroke);
                bool inkSpam = !inker.ServerInk(longStroke);
                yield return new WaitForSeconds(0.3f);
                int inkAfter = PlayerPings.StrokesOf(local.NetworkObjectId);
                bool capped = PlayerPings.Ink.Count > 0 && PlayerPings.Ink[PlayerPings.Ink.Count - 1].Points.Length == PlayerPings.MaxStrokePoints;
                inker.ClearMyInk();
                yield return new WaitForSeconds(0.3f);
                int inkCleared = PlayerPings.StrokesOf(local.NetworkObjectId);
                Log("map ink", "stroke sent " + inkSent + ", spam refused " + inkSpam + ", strokes " + inkBefore + " -> " + inkAfter + ", points capped " + capped + ", cleared to " + inkCleared,
                    inkSent && inkSpam && inkAfter == Mathf.Min(inkBefore + 1, PlayerPings.MaxStrokesEach) && capped && inkCleared == 0);

                var rp = local.GetComponent<PlayerProgress>();
                int guardBag = 0;
                while (!rp.BagFull && guardBag++ < PlayerProgress.BagSize) rp.ServerStow(new GearItem(GearId.LuckyKnucklebone, 0, 0));
                var incoming = new GearItem(GearId.HuntersTooth, 1, 0);
                var outgoing = rp.BagItem(0);
                int gearDropsBefore = FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
                var offer = GearDrop.ServerSpawn(incoming, local.OwnerClientId, local.transform.position + local.transform.forward);
                yield return new WaitForSeconds(0.2f);
                bool replaced = offer != null && offer.ServerReplace(rp, 0);
                yield return new WaitForSeconds(0.3f);
                var left = FindObjectsByType<GearDrop>(FindObjectsSortMode.None);
                bool oldOnGround = left.Any(g => g.IsSpawned && g.Item.Value.Equals(outgoing));
                Log("pack replace", "full pack " + rp.BagFull + ", replaced " + replaced + ", new item in slot " + rp.BagItem(0).Equals(incoming) + ", old item left on the ground " + oldOnGround + " (drops " + gearDropsBefore + " -> " + left.Length + ")",
                    rp.BagFull && replaced && rp.BagItem(0).Equals(incoming) && oldOnGround);
                foreach (var g in left) if (g.IsSpawned && g.Item.Value.Equals(outgoing)) g.NetworkObject.Despawn();
            }

            if (net.IsServer && local != null)
            {
                int mezz = 0, belf = 0, under = 0, perched = 0, ruins = 0, ramparts = 0, bad = 0;
                for (int seed = 1; seed <= 30; seed++)
                {
                    var vl = DungeonLayout.Generate(seed * 7919, 2 + seed % 6);
                    foreach (var r in vl.Rooms)
                    {
                        if (r.Feature == RoomFeature.Mezzanine) { mezz++; if (r.Decks.Count != 1 || r.Ramps.Count != 1) bad++; }
                        if (r.Feature == RoomFeature.Belfry) { belf++; if (r.Decks.Count != 2 || r.Ramps.Count != 2 || r.FeatureSpots.Count != 1) bad++; }
                        if (r.Feature == RoomFeature.Ruin) { ruins++; if (r.Raised.Count < 4) bad++; }
                        if (r.Feature == RoomFeature.Rampart) { ramparts++; if (r.Raised.Count != 2 || r.Ramps.Count != 2) bad++; }
                        if (r.Feature == RoomFeature.Undercroft) { under++; if (r.Decks.Count < 3 || r.Ramps.Count != 2 || r.Low.width < 10f) bad++; }
                        if (r.Feature != RoomFeature.Mezzanine && r.Feature != RoomFeature.Belfry && r.Feature != RoomFeature.Undercroft && r.Decks.Count > 0) { perched++; if (r.Ramps.Count != r.Decks.Count) bad++; }
                    }
                }
                int pits = 0, pitBad = 0;
                string pitWhy = "";
                DungeonLayout.ForceFeatures = new[] { RoomFeature.Descent };
                for (int seed = 1; seed <= 12; seed++)
                {
                    var pl = DungeonLayout.Generate(seed * 6271, seed % 2);
                    foreach (var r in pl.Rooms)
                    {
                        if (r.Feature != RoomFeature.Descent) continue;
                        pits++;
                        var perTier = new int[DungeonLayout.DescentTiers];
                        foreach (var sp in r.EnemySpawns)
                        {
                            int ti = DungeonLayout.DescentTierAt(r, sp);
                            if (ti < 0 || Mathf.Abs(sp.y - 0.1f - r.Tiers[ti].y) > 0.01f) { pitBad++; pitWhy = "spawn off its tier"; }
                            else perTier[ti]++;
                        }
                        if (r.Tiers.Count != DungeonLayout.DescentTiers || r.Flights.Count != DungeonLayout.DescentTiers || r.FeatureSpots.Count < 3) { pitBad++; pitWhy = "tiers " + r.Tiers.Count + " flights " + r.Flights.Count; }
                        if (perTier.Any(n => n == 0)) { pitBad++; pitWhy = "tier spawns " + string.Join("/", perTier); }
                        for (int fi = 0; fi < r.Flights.Count && fi < r.Tiers.Count; fi++)
                        {
                            var (flo, fhi, _) = r.Flights[fi];
                            float above = fi == 0 ? 0f : r.Tiers[fi - 1].y;
                            if (Mathf.Abs(flo.y - r.Tiers[fi].y) > 0.01f || Mathf.Abs(fhi.y - above) > 0.01f || DungeonLayout.DescentTierAt(r, flo) != fi) { pitBad++; pitWhy = "flight " + fi + " misplaced"; }
                        }
                        foreach (var spot in r.FeatureSpots)
                            if (DungeonLayout.DescentTierAt(r, spot) != DungeonLayout.DescentTiers - 1) { pitBad++; pitWhy = "chest off the bottom"; }
                    }
                }
                DungeonLayout.ForceFeatures = null;

                int vaults = 0, vaultBad = 0;
                string vaultWhy = "";
                DungeonLayout.ForceUnderlevel = true;
                for (int seed = 1; seed <= 12; seed++)
                {
                    var ul = DungeonLayout.Generate(seed * 4231, 1 + (seed % 2) * 3);
                    if (DungeonLayout.Flooded(ul.Depth)) continue;
                    var hub = ul.Undervault;
                    var host = ul.Stairwell;
                    if (hub == null || host == null) { vaultBad++; vaultWhy = "no undervault"; continue; }
                    vaults++;
                    var wards = ul.Rooms.Where(r => r.Feature == RoomFeature.Underward).ToList();
                    int hubLinks = ul.Links.Count(l => l.A == hub.Id || l.B == hub.Id);
                    if (wards.Count != 4 || hubLinks != 4 || wards.Any(w => w.FeatureSpots.Count != 1 || w.EnemySpawns.Count < 2)) { vaultBad++; vaultWhy = "wards " + wards.Count + " links " + hubLinks; }
                    if (hub.EnemySpawns.Any(p => DungeonLayout.InWell(hub, p, 1f)) || host.EnemySpawns.Any(p => DungeonLayout.InWell(host, p, 1f))) { vaultBad++; vaultWhy = "spawn on the stair"; }
                    if (ul.RoomAt(hub.Center + Vector3.up * 0.5f) != hub || ul.RoomAt(host.Center + Vector3.up * 0.5f) != host || !ul.InUnderlevel(wards[0].Center + Vector3.up)) { vaultBad++; vaultWhy = "level lookup"; }
                    if (Mathf.Abs(DungeonLayout.StairFlight(host, DungeonLayout.StairFlights - 1).low.y - hub.Center.y) > 0.01f) { vaultBad++; vaultWhy = "stair does not reach the hub floor"; }
                }
                DungeonLayout.ForceUnderlevel = false;
                int annexes = 0, annexBad = 0, hostRooms = 0, hostsServed = 0;
                string annexWhy = "";
                var annexKinds = new System.Collections.Generic.HashSet<RoomFeature>();
                var annexHosts = new[] { RoomFeature.Gallery, RoomFeature.Belfry, RoomFeature.Mezzanine, RoomFeature.Terrace, RoomFeature.Descent };
                for (int seed = 1; seed <= 30; seed++)
                {
                    DungeonLayout.ForceFeatures = new[] { annexHosts[seed % annexHosts.Length] };
                    var al = DungeonLayout.Generate(seed * 3571, seed % 2);
                    foreach (var hr in al.Rooms.Where(r => !r.Under && r.Kind == RoomKind.Combat && System.Array.IndexOf(annexHosts, r.Feature) >= 0))
                    {
                        hostRooms++;
                        if (al.Rooms.Any(r => r.AnnexHost == hr)) hostsServed++;
                        foreach (var op in hr.Openings)
                            if (hr.Doors[op.Side] && Mathf.Abs(op.Along) < DungeonLayout.CorridorWidth + 0.5f) { annexBad++; annexWhy = "opening on the door of room " + hr.Id; }
                    }
                    foreach (var ax in al.Rooms.Where(r => r.AnnexHost != null))
                    {
                        annexes++;
                        annexKinds.Add(ax.AnnexHost.Feature);
                        var axRect = new Rect(ax.Center.x - ax.Size.x / 2f, ax.Center.z - ax.Size.y / 2f, ax.Size.x, ax.Size.y);
                        foreach (var other in al.Rooms)
                        {
                            if (other == ax || other.Under) continue;
                            var oRect = new Rect(other.Center.x - other.Size.x / 2f, other.Center.z - other.Size.y / 2f, other.Size.x, other.Size.y);
                            if (axRect.Overlaps(oRect)) { annexBad++; annexWhy = "annex overlaps room " + other.Id + " (" + other.Feature + ")"; }
                        }
                        if (ax.AnnexHost.Openings.Count == 0 || ax.EnemySpawns.Count < 2 || ax.FeatureSpots.Count < 1) { annexBad++; annexWhy = "annex unfurnished"; }
                        if (ax.AnnexHost.Feature == RoomFeature.Descent && Mathf.Abs(ax.Center.y - DungeonLayout.DescentBottom) > 0.01f) { annexBad++; annexWhy = "pit annex off the bottom"; }
                    }
                }
                DungeonLayout.ForceFeatures = null;
                Log("annex rooms", $"annexes {annexes} from {string.Join("/", annexKinds)}, raised rooms served {hostsServed}/{hostRooms}, bad {annexBad} {annexWhy}", annexes >= 12 && annexKinds.Count >= 4 && annexBad == 0 && hostsServed >= hostRooms * 0.8f);

                int lavaRooms = 0, lavaBad = 0, plainLava = 0, rubbleWalls = 0, rubbleLinks = 0, rubbleBad = 0;
                var shapes = new System.Collections.Generic.HashSet<LavaShape>();
                string lavaWhy = "";
                for (int seed = 1; seed <= 12; seed++)
                {
                    var ml = DungeonLayout.Generate(seed * 7919, seed % 2 == 0 ? 5 : 7);
                    foreach (var lr in ml.Rooms.Where(r => r.Feature == RoomFeature.Lavafield))
                    {
                        lavaRooms++;
                        shapes.Add(lr.Lava);
                        for (int side = 0; side < 4; side++)
                        {
                            if (!lr.Doors[side]) continue;
                            var d = DungeonLayout.Dir[side];
                            float reach = (d.x != 0 ? lr.Size.x : lr.Size.y) / 2f - DungeonLayout.LavaRim - 0.3f;
                            if (!DungeonLayout.OnRock(lr, lr.Center + new Vector3(d.x, 0f, d.y) * reach)) { lavaBad++; lavaWhy = "door " + side + " of room " + lr.Id + " has no bridge"; }
                        }
                        if (lr.Lava != LavaShape.River && !DungeonLayout.OnRock(lr, lr.Center)) { lavaBad++; lavaWhy = "no central island in room " + lr.Id; }
                        if (lr.Lava == LavaShape.River)
                        {
                            bool crossing = false;
                            var lowR = lr.Low;
                            bool flowsX = lowR.width > lowR.height;
                            for (float t = 0.1f; t < 0.9f && !crossing; t += 0.02f)
                            {
                                bool all = true;
                                for (float k = -0.05f; k <= 1.05f; k += 0.05f)
                                {
                                    var q = flowsX ? new Vector3(lowR.xMin + lowR.width * t, 0f, lowR.yMin + lowR.height * k) : new Vector3(lowR.xMin + lowR.width * k, 0f, lowR.yMin + lowR.height * t);
                                    if (!DungeonLayout.OnRock(lr, q)) { all = false; break; }
                                }
                                crossing = all;
                            }
                            if (!crossing) { lavaBad++; lavaWhy = "river in room " + lr.Id + " has no bridge across"; }
                        }
                        foreach (var sp in lr.EnemySpawns)
                            if (!DungeonLayout.OnRock(lr, sp) && Mathf.Abs(sp.y + DungeonLayout.LavaFloor - 0.1f) > 0.01f) { lavaBad++; lavaWhy = "spawn above the lava in room " + lr.Id; }
                    }
                    var pl = DungeonLayout.Generate(seed * 7919, 4);
                    plainLava += pl.Rooms.Count(r => r.Feature == RoomFeature.Lavafield);
                    foreach (var link in pl.Links)
                    {
                        var ra = pl.Rooms[link.A]; var rb = pl.Rooms[link.B];
                        if (ra.Kind != RoomKind.Start && rb.Kind != RoomKind.Start && ra.Kind != RoomKind.Boss && rb.Kind != RoomKind.Boss && !ra.Under && !rb.Under) rubbleLinks++;
                    }
                    rubbleWalls += pl.RubbleWalls.Count;
                    foreach (var wall in pl.RubbleWalls)
                        if (pl.StartRoom.Contains(wall.At, 3f) || (pl.BossRoom != null && pl.BossRoom.Contains(wall.At, 1f))) rubbleBad++;
                }
                Log("molten floors", $"lava rooms {lavaRooms} on floors 6/8 ({string.Join("/", shapes)}), {plainLava} elsewhere, bad {lavaBad} {lavaWhy}, theme {DungeonTheme.ForDepth(5).Name}", lavaRooms >= 12 && shapes.Count == 3 && plainLava == 0 && lavaBad == 0);
                float rubbleShare = rubbleLinks > 0 ? rubbleWalls / (float)rubbleLinks : 0f;
                Log("rubble placement", $"{rubbleWalls} walls over {rubbleLinks} eligible corridors ({rubbleShare:P0}), bad {rubbleBad}", rubbleShare > 0.15f && rubbleShare < 0.5f && rubbleBad == 0);

                int sinkholes = 0, sinkBad = 0, sinkShallow = 0;
                string sinkWhy = "";
                for (int seed = 1; seed <= 40; seed++)
                {
                    var sl = DungeonLayout.Generate(seed * 6151, 1 + seed % 9);
                    foreach (var sr in sl.Rooms.Where(r => r.Feature == RoomFeature.Sinkhole))
                    {
                        sinkholes++;
                        if (sr.Pit.width < 8f || sr.Pit.height < 8f) { sinkBad++; sinkWhy = "small pit in room " + sr.Id; }
                        foreach (var sp in sr.EnemySpawns)
                            if (sr.Hollow.Contains(new Vector2(sp.x, sp.z), true)) { sinkBad++; sinkWhy = "spawn on the tiles in room " + sr.Id; }
                    }
                    sinkShallow += DungeonLayout.Generate(seed * 6151, 0).Rooms.Count(r => r.Feature == RoomFeature.Sinkhole);
                    for (int fd = 0; fd <= 9; fd++) if (DungeonLayout.Flooded(fd)) sinkShallow += DungeonLayout.Generate(seed * 6151, fd).Rooms.Count(r => r.Feature == RoomFeature.Sinkhole);
                }
                Log("sinkhole layout", $"sinkholes {sinkholes}, on floor 1 or flooded floors {sinkShallow}, bad {sinkBad} {sinkWhy}", sinkholes >= 2 && sinkShallow == 0 && sinkBad == 0);
                {
                    int planBad = 0, loops = 0, loopFloors = 0, crosses = 0, crossFloors = 0, wings = 0, wingFloors = 0;
                    string planWhy = "";
                    var plans = new System.Collections.Generic.HashSet<LayoutPlan>();
                    for (int seed = 1; seed <= 12; seed++)
                        for (int pd = 0; pd <= 9; pd++)
                        {
                            var lay = DungeonLayout.Generate(seed * 4099 + pd * 31, pd);
                            plans.Add(lay.Plan);
                            if (!lay.AllReachable()) { planBad++; planWhy = $"floor {pd + 1} seed {seed}: a room is cut off"; }
                            if (lay.DoorCount(lay.BossRoom) != 1) { planBad++; planWhy = $"floor {pd + 1} seed {seed}: the guardian room has {lay.DoorCount(lay.BossRoom)} doors"; }
                            var cells = new System.Collections.Generic.HashSet<Vector2Int>();
                            foreach (var r in lay.Rooms)
                                if (!r.Under && r.AnnexHost == null && !cells.Add(r.Cell)) { planBad++; planWhy = $"floor {pd + 1} seed {seed}: two rooms share cell {r.Cell}"; }
                            if (lay.Plan == LayoutPlan.Cruciform)
                            {
                                crossFloors++;
                                if (lay.Crossing != null && lay.DoorCount(lay.Crossing) == 4 && lay.Crossing.Feature == RoomFeature.GreatHall) crosses++;
                            }
                            else if (lay.Plan == LayoutPlan.Procession)
                            {
                                wingFloors++;
                                bool paired = lay.Rooms.Exists(h => h.Kind == RoomKind.Combat && Enumerable.Range(0, 2).Any(sd =>
                                    lay.Links.Any(l => SideOf(lay, l, h, sd)) && lay.Links.Any(l => SideOf(lay, l, h, sd + 2))));
                                if (paired && lay.Antechamber != null && lay.Antechamber.Feature == RoomFeature.GreatHall) wings++;
                            }
                            else
                            {
                                loopFloors++;
                                if (lay.HasLoop()) loops++;
                            }
                        }
                    Log("layout plans", $"plans {plans.Count}, loops on {loops}/{loopFloors} catacomb/cistern/abyss floors, crossings {crosses}/{crossFloors}, palace wings {wings}/{wingFloors}, bad {planBad} {planWhy}",
                        planBad == 0 && plans.Count == 5 && loops >= loopFloors * 0.6f && crosses >= crossFloors * 0.8f && wings >= wingFloors * 0.7f);
                }

                Log("undervault layout", $"vaults {vaults} bad {vaultBad} {vaultWhy}", vaults >= 6 && vaultBad == 0);

                Log("battle pit layout", $"pits {pits} bad {pitBad} {pitWhy}", pits >= 12 && pitBad == 0);

                var vhp = local.GetComponent<Health>();
                var vm = local.GetComponent<FirstPersonMotor>();
                var vsr = DungeonDirector.Layout.StartRoom;
                vhp.ServerSetFraction(1f);
                float drop = Mathf.Min(vsr.Height - 1f, 8.5f);
                vm.Teleport(vsr.Center + Vector3.up * drop, local.transform.rotation);
                yield return new WaitForSeconds(2f);
                float afterFall = vhp.Fraction;
                vhp.ServerSetFraction(1f);
                vm.Teleport(vsr.Center + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.3f);
                var leaper = DungeonDirector.Instance.ServerDebugSpawn("skeleton", vsr.Center + Vector3.right * 4f, false);
                bool landed = false; int leaps = 0;
                if (leaper != null)
                {
                    var landAt = leaper.transform.position + Vector3.forward * 3f;
                    leaper.ServerDebugLeap(landAt);
                    yield return new WaitForSeconds(EnemyBrain.LeapCrouch + EnemyBrain.LeapFlight + 0.4f);
                    leaps = leaper.LeapsTaken;
                    landed = Vector3.Distance(leaper.transform.position, landAt) < 1.2f;
                    leaper.NetworkObject.Despawn();
                }

                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);

                var blockAt = vsr.Center + new Vector3(-5f, 0.8f, 3f);

                foreach (var off in new[] { new Vector3(-5f, 0f, 3f), new Vector3(-3f, 0f, 3f), new Vector3(3f, 0f, 3f), new Vector3(-3f, 0f, -2f), new Vector3(3f, 0f, -2f), new Vector3(0f, 0f, 3.5f), new Vector3(-4f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(5f, 0f, 3f) })
                {
                    var cand = vsr.Center + off + Vector3.up * 0.8f;
                    bool head = Physics.CheckBox(new Vector3(cand.x, 2.6f + vsr.Center.y, cand.z), new Vector3(1.1f, 0.95f, 1.1f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                    bool runUp = Physics.CheckBox(new Vector3(cand.x, vsr.Center.y + 1.15f, cand.z - 2.1f), new Vector3(0.5f, 0.8f, 0.55f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                    if (head || runUp) continue;
                    blockAt = cand;
                    break;
                }
                Debug.Log("[Smoke] mantle block at " + (blockAt - vsr.Center).ToString("F1") + " in a start room " + vsr.Size + " high " + vsr.Height);
                block.transform.position = blockAt;
                block.transform.localScale = new Vector3(3f, 1.6f, 3f);
                yield return new WaitForFixedUpdate();
                vm.Teleport(blockAt + new Vector3(0f, -0.2f, -1.5f - 0.55f), Quaternion.LookRotation(Vector3.forward));
                Physics.SyncTransforms();
                yield return null;

                bool began = false; string mantleWhy = "";
                for (int tries = 0; tries < 4 && !began; tries++)
                {
                    began = vm.TryMantle();
                    mantleWhy = vm.MantleWhy;
                    if (!began) { vm.Teleport(blockAt + new Vector3(0f, -0.2f, -1.5f - 0.55f), Quaternion.LookRotation(Vector3.forward)); Physics.SyncTransforms(); yield return new WaitForFixedUpdate(); }
                }
                yield return new WaitForSeconds(FirstPersonMotor.MantleSeconds + 0.3f);
                bool onTop = Mathf.Abs(local.transform.position.y - 1.6f) < 0.35f && Mathf.Abs(local.transform.position.z - blockAt.z) < 1.5f;

                block.transform.localScale = new Vector3(3f, 6f, 3f);
                vm.Teleport(blockAt + new Vector3(0f, -0.2f, -1.5f - 0.55f), Quaternion.LookRotation(Vector3.forward));
                Physics.SyncTransforms();
                yield return null;
                bool refused = !vm.TryMantle();
                Destroy(block);
                vm.Teleport(vsr.Center + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.3f);
                vhp.ServerSetFraction(1f);

                {
                    int filled = 0, asked = 0; bool fb = false, fn = false;
                    foreach (DungeonDirector.Formation fm in new[] { DungeonDirector.Formation.ShieldWall, DungeonDirector.Formation.Horde, DungeonDirector.Formation.Coven })
                        for (int fi = 0; fi < 5; fi++) { asked++; if (DungeonDirector.Instance.FormationPick(fm, fi, 4, ref fb, ref fn, out int fpack) != null && fpack >= 1) filled++; }
                    bool pb = false, pn = false;
                    var packLead = DungeonDirector.Instance.FormationPick(DungeonDirector.Formation.Pack, 0, 4, ref pb, ref pn, out int ghouls);
                    Log("formations", filled + " / " + asked + " posts filled, pack leads with " + (packLead != null ? packLead.name : "nobody") + " x" + ghouls, filled == asked && packLead != null && ghouls == 2);
                }
                {
                    var thin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bool climbed = false; float topY = 0f;
                    foreach (float h in new[] { 1.2f, 1.6f, 2.0f })
                    {
                        thin.transform.position = blockAt + Vector3.up * (h / 2f - 0.8f);
                        thin.transform.localScale = new Vector3(8f, h, 0.6f);
                        vm.Teleport(thin.transform.position + new Vector3(0f, -h / 2f - 0.15f, -0.85f), Quaternion.LookRotation(Vector3.forward));
                        Physics.SyncTransforms();
                        yield return new WaitForFixedUpdate();
                        for (int jumpTry = 0; jumpTry < 3; jumpTry++) { if (vm.TryMantle()) climbed = true; yield return new WaitForFixedUpdate(); }
                        topY = Mathf.Max(topY, local.transform.position.y);
                    }
                    Destroy(thin);
                    vm.Teleport(vsr.Center + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.3f);
                    Log("no wall climbing", "thin walls climbed " + climbed + ", highest y " + topY.ToString("F2"), !climbed);
                }
                Log("mantle", "began " + began + ", on top " + onTop + " (y " + local.transform.position.y.ToString("F1") + "), tall wall refused " + refused + (began ? "" : ", refused because " + mantleWhy), began && onTop && refused);
                Log("verticality", "mezzanines " + mezz + " belfries " + belf + " undercrofts " + under + " perched rooms " + perched + " ruins " + ruins + " ramparts " + ramparts + " malformed " + bad + ", " + drop.ToString("0.0") + " m fall left " + afterFall.ToString("0.00") + ", leaps " + leaps + " landed " + landed,
                    mezz > 0 && belf > 0 && under > 0 && perched > 0 && ruins > 0 && ramparts > 0 && bad == 0 && (drop < 4.8f || afterFall < 0.99f) && afterFall > 0.5f && leaps == 1 && landed);
            }

            if (net.IsServer && local != null && DungeonDirector.Layout != null && !DungeonDirector.InLobby)
            {
                var al = DungeonDirector.Layout;
                var ar = al.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Combat && r.Feature == RoomFeature.None) ?? al.Rooms[0];
                var big = al.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Boss);
                string roomSpace = Art.Acoustics.SpaceAt(ar.Center + Vector3.up).Name;
                string corSpace = al.Links.Count > 0 ? Art.Acoustics.SpaceAt(al.CorridorMidpoint(al.Links[0]) + Vector3.up).Name : "none";
                string bossSpace = big != null ? Art.Acoustics.SpaceAt(big.Center + Vector3.up).Name : "none";

                var earT = new Vector3(0f, -80f, 0f);
                var soundT = earT + new Vector3(0f, -0.6f, 9f);
                bool open = !Art.Sfx.Occluded(earT, soundT);
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.transform.position = earT + new Vector3(0f, 0f, 4.5f);
                slab.transform.localScale = new Vector3(6f, 6f, 0.5f);
                Physics.SyncTransforms();
                bool walled = Art.Sfx.Occluded(earT, soundT);
                slab.AddComponent<Rigidbody>().isKinematic = true;
                Physics.SyncTransforms();
                bool loose = !Art.Sfx.Occluded(earT, soundT);
                Destroy(slab);

                var cam = Art.ViewCamera.Current;
                float muffled = -1f;
                if (cam != null)
                {
                    var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    wall.transform.position = cam.transform.position + cam.transform.forward * 1.5f;
                    wall.transform.rotation = Quaternion.LookRotation(cam.transform.forward);
                    wall.transform.localScale = new Vector3(5f, 5f, 0.4f);
                    Physics.SyncTransforms();
                    Art.Sfx.Play(Art.Sound.Hit, cam.transform.position + cam.transform.forward * 4f, 0.01f);
                    muffled = Art.Sfx.LastCutoff;
                    Destroy(wall);
                }
                yield return new WaitForSeconds(0.6f);
                Log("hearing", "room " + roomSpace + ", corridor " + corSpace + ", boss " + bossSpace + ", now " + Art.Acoustics.Current.Name
                    + "; open " + open + " stone " + walled + " loose crate clear " + loose + ", hit behind a wall at " + muffled.ToString("0") + " Hz, steps heard " + Art.HumanoidRig.SoftSteps,
                    corSpace == "corridor" && roomSpace != "corridor" && roomSpace != "outdoors" && bossSpace == "nave" && open && walled && loose
                    && (cam == null || Mathf.Approximately(muffled, Art.Sfx.WallCutoff)) && Art.HumanoidRig.SoftSteps > 0);
            }

            if (net.IsServer && local != null && DungeonDirector.Layout != null && !DungeonDirector.InLobby)
            {
                var hd = DungeonDirector.Instance;
                var hlife = local.GetComponent<PlayerLife>();
                var hhp = local.GetComponent<Health>();
                var hfwd = local.transform.forward; hfwd.y = 0f; hfwd.Normalize();
                var earAt = local.transform.position + hfwd * 6f;
                if (UnityEngine.AI.NavMesh.SamplePosition(earAt, out var hnav, 2f, UnityEngine.AI.NavMesh.AllAreas)) earAt = hnav.position;
                var hwall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hwall.transform.position = (local.transform.position + earAt) / 2f + Vector3.up * 2f;
                hwall.transform.rotation = Quaternion.LookRotation(hfwd);
                hwall.transform.localScale = new Vector3(8f, 5f, 0.5f);
                Physics.SyncTransforms();
                var listener = hd.ServerDebugSpawn("skeleton", earAt, false, true);
                bool quiet = false, heard = false, sawFirst = false, silentWalk = false, loudRun = false;
                bool hadListener = listener != null;
                if (listener != null)
                {
                    yield return new WaitForSeconds(1.6f);
                    sawFirst = listener.HasTarget;
                    quiet = !listener.Investigating && listener.Heard == 0;
                    local.GetComponent<PlayerProgress>().ServerDebugSpendBoneWard();
                    hhp.ServerDamage(4f, local.transform.position + hfwd);
                    for (float t = 0f; t < 1f && !listener.Investigating; t += 0.05f) yield return new WaitForSeconds(0.05f);
                    heard = listener.Investigating && listener.Heard > 0;
                    yield return new WaitForSeconds(0.8f);
                    silentWalk = DungeonDirector.NoiseOf(hlife, 4f) <= 0f;
                    loudRun = DungeonDirector.NoiseOf(hlife, 7f) >= DungeonDirector.SprintNoise;
                    listener.GetComponent<Health>().ServerDamage(1e6f, listener.transform.position);
                }

                var sleeper = hd.ServerDebugSpawn("skeleton", earAt, false, true);
                bool calm = false; float first = 0f, second = 0f; int openers = 0; string calmWhy = "";
                if (sleeper != null)
                {
                    yield return new WaitForSeconds(1.2f);

                    for (float t = 0f; t < 8f && (sleeper.HasTarget || sleeper.Investigating); t += 0.2f) yield return new WaitForSeconds(0.2f);
                    calm = !sleeper.HasTarget && !sleeper.Investigating;
                    calmWhy = "target " + sleeper.HasTarget + " looking " + sleeper.Investigating + " heard " + sleeper.Heard;
                    var shp = sleeper.GetComponent<Health>();
                    var front = sleeper.transform.position + sleeper.transform.forward * 1.2f;
                    first = shp.ServerDamage(10f, front, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.3f);

                    front = sleeper.transform.position + sleeper.transform.forward * 1.2f;
                    second = shp.ServerDamage(10f, front, local.NetworkObjectId);
                    openers = sleeper.Openers;
                    shp.ServerDamage(1e6f, sleeper.transform.position);
                }
                Log("unaware opener", "calm " + calm + " (" + calmWhy + "), first blow " + first.ToString("0.0") + ", next " + second.ToString("0.0") + ", openers " + openers,
                    sleeper != null && calm && openers == 1 && second > 0f && first > second * 1.1f);

                {
                    var crowd = new System.Collections.Generic.List<EnemyBrain>();
                    for (int i = 0; i < 5; i++)
                    {
                        var c = hd.ServerDebugSpawn("skeleton", local.transform.position + Quaternion.Euler(0f, 72f * i + 180f, 0f) * hfwd * 2f, false);
                        if (c != null) crowd.Add(c);
                    }
                    int most = 0;
                    for (float t = 0f; t < 3.5f; t += Time.deltaTime)
                    {
                        hhp.ServerSetFraction(1f);
                        most = Mathf.Max(most, crowd.Count(c => c != null && !c.IsDead && c.Swinging));
                        yield return null;
                    }
                    int waited = crowd.Sum(c => c != null ? c.TurnsWaited : 0);
                    var losing = crowd.FirstOrDefault(c => c != null && !c.IsDead && c.HasTarget);
                    bool searched = false;
                    if (losing != null)
                    {
                        losing.ServerDebugLoseTrack();
                        searched = !losing.HasTarget && losing.Investigating && losing.LostTrack == 1;
                    }
                    foreach (var c in crowd) if (c != null && !c.IsDead) c.GetComponent<Health>().ServerDamage(1e6f, c.transform.position);
                    hhp.ServerSetFraction(1f);
                    Log("swing turns", crowd.Count + " round you, most swinging at once " + most + " (cap " + EnemyBrain.MaxSwingers + "), waits " + waited + ", lost one searches " + searched,
                        crowd.Count == 5 && most >= 1 && most <= EnemyBrain.MaxSwingers && waited > 0 && searched);
                }
                Destroy(hwall);
                hhp.ServerSetFraction(1f);
                Log("noise draws the dead", "unheard standing " + quiet + " (saw through the wall " + sawFirst + "), a fight heard " + heard + ", walking silent " + silentWalk + ", sprinting carries " + loudRun + ", heard so far " + hd.NoisesHeard,
                    hadListener && quiet && !sawFirst && heard && silentWalk && loudRun);

                yield return new WaitForSeconds(0.8f);
                {
                    var seeAt = local.transform.position + hfwd * 8f;
                    if (UnityEngine.AI.NavMesh.SamplePosition(seeAt, out var snav, 2f, UnityEngine.AI.NavMesh.AllAreas)) seeAt = snav.position;
                    var watcher = hd.ServerDebugSpawn("skeleton", seeAt, false, true);
                    var mate = watcher != null ? hd.ServerDebugSpawn("skeleton", seeAt + Vector3.Cross(Vector3.up, hfwd) * 3f, false, true) : null;
                    bool blindBack = false, wary = false, noticed = false, gazed = false, mateWaited = false, mateJoined = false, sawFall = false;
                    string fallBlock = "";
                    float noticeTime = 0f;
                    if (watcher != null && mate != null)
                    {
                        var away = watcher.transform.position - local.transform.position;
                        watcher.ServerDebugHold(away, 30f);
                        mate.ServerDebugHold(away, 30f);
                        yield return new WaitForSeconds(1.2f);
                        blindBack = !watcher.HasTarget && !watcher.Suspicious;
                        watcher.ServerDebugHold(-away, 30f);
                        float t0 = Time.time;
                        for (float t = 0f; t < 3f && !watcher.HasTarget; t += Time.deltaTime)
                        {
                            if (watcher.Suspicious) wary = true;
                            yield return null;
                        }
                        noticed = watcher.HasTarget;
                        noticeTime = Time.time - t0;
                        mateWaited = mate.AwaitingCall && !mate.HasTarget;
                        yield return new WaitForSeconds(1f);
                        mateJoined = mate.HasTarget;
                        gazed = watcher.GazeNow.Value.Mode == GazeMode.Watch && watcher.GazeNow.Value.On == local.NetworkObjectId;
                        watcher.ServerStun(2f);
                        mate.ServerStun(2f);
                        watcher.ServerDebugPlace(seeAt);
                        var side = Vector3.Cross(Vector3.up, hfwd);
                        var bodyAt = seeAt + (watcher.GetComponent<Health>().Center - watcher.transform.position);
                        var mateAt = seeAt + side * 2.5f;
                        foreach (var offset in new[] { side * 2.5f, -side * 2.5f, side * 1.8f, -side * 1.8f, hfwd * 2.5f, -hfwd * 2.5f })
                        {
                            var spot = seeAt + offset;
                            if (!UnityEngine.AI.NavMesh.SamplePosition(spot, out var onMesh, 0.6f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                            if (Physics.Linecast(onMesh.position + Vector3.up * 1.5f, bodyAt, out var block, ~0, QueryTriggerInteraction.Ignore) && block.collider.GetComponentInParent<Health>() == null) continue;
                            mateAt = onMesh.position;
                            break;
                        }
                        mate.ServerDebugPlace(mateAt);
                        yield return new WaitForSeconds(0.1f);
                        int seen0 = mate.CorpsesSeen;
                        var mateEye = mate.transform.position + Vector3.up * 1.5f;
                        var deadAt = watcher.GetComponent<Health>().Center;
                        if (Physics.Linecast(mateEye, deadAt, out var sight, ~0, QueryTriggerInteraction.Ignore) && sight.collider.GetComponentInParent<Health>() == null) fallBlock = sight.collider.name;
                        watcher.GetComponent<Health>().ServerDamage(1e6f, watcher.transform.position);
                        yield return null;
                        sawFall = mate.CorpsesSeen == seen0 + 1;
                    }
                    foreach (var e in new[] { watcher, mate }) if (e != null && !e.IsDead) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                    hhp.ServerSetFraction(1f);
                    Log("enemy senses", "blind behind " + blindBack + ", wary first " + wary + ", noticed " + noticed + " after " + noticeTime.ToString("0.00") + " s, watches you " + gazed + ", pack mate waited " + mateWaited + " then joined " + mateJoined + ", saw its fellow fall " + sawFall + (fallBlock.Length > 0 ? " (sight blocked by " + fallBlock + ")" : ""),
                        blindBack && wary && noticed && noticeTime > 0.25f && gazed && mateWaited && mateJoined && sawFall);
                }
                yield return new WaitForSeconds(1f);
                {
                    var restAt = local.transform.position + hfwd * 7f;
                    if (UnityEngine.AI.NavMesh.SamplePosition(restAt, out var rnav, 2f, UnityEngine.AI.NavMesh.AllAreas)) restAt = rnav.position;
                    var rester = hd.ServerDebugSpawn("skeleton", restAt, false, true);
                    bool sat = false, drowsy = false, rose = false;
                    string woke = "";
                    if (rester != null)
                    {
                        var toMe = local.transform.position - rester.transform.position;
                        rester.ServerDebugHold(toMe, 30f);
                        sat = rester.ServerRest(toMe) && rester.IsResting;
                        yield return new WaitForSeconds(0.7f);
                        drowsy = !rester.HasTarget && rester.IsResting;
                        woke = " (target " + rester.HasTarget + ", looking " + rester.Investigating + ", heard " + rester.Heard + ", suspicion " + rester.Suspicion.ToString("0.00") + ")";
                        rester.GetComponent<Health>().ServerDamage(5f, local.transform.position, local.NetworkObjectId);
                        yield return new WaitForSeconds(0.15f);
                        rose = !rester.IsResting && rester.Rises == 1;
                        rester.GetComponent<Health>().ServerDamage(1e6f, rester.transform.position);
                    }
                    hhp.ServerSetFraction(1f);
                    Log("resting foes", "sat " + sat + ", slow to wake " + drowsy + woke + ", rose when struck " + rose, sat && drowsy && rose);
                }
            }

            if (net.IsServer && local != null)
            {
                var pd = DungeonDirector.Instance;
                int depthBefore = Mathf.Max(0, pd.Floor.Value.y);
                pd.ServerDebugPit();
                yield return new WaitForSeconds(2.5f);
                bool inPit = DungeonDirector.InPit;
                string pitTheme = DungeonTheme.ForDepth(DungeonDirector.Layout.Depth).Name;
                int pools = DungeonDirector.Lava.Count;
                var vh = BossBrain.Active as VharothBrain;
                var hpP = local.GetComponent<Health>();
                var lm = local.GetComponent<FirstPersonMotor>();
                bool burned = false;
                if (pools > 0)
                {
                    hpP.ServerSetFraction(1f);

                    var pool = DungeonDirector.Lava[0];
                    foreach (var lp in DungeonDirector.Lava)
                        if (!Physics.CheckCapsule(lp.At + Vector3.up * 0.5f, lp.At + Vector3.up * 1.6f, 0.45f, ~0, QueryTriggerInteraction.Ignore)) { pool = lp; break; }
                    lm.Teleport(pool.At + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(1.3f);
                    burned = hpP.Fraction < 0.999f;
                    lm.Teleport(DungeonDirector.Layout.StartRoom.Center + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(0.3f);
                }
                int burst = 0, stages = 0;
                if (vh != null)
                {
                    vh.Dormant = false;
                    hpP.ServerSetFraction(1f);
                    vh.ServerDebugSeeker(local.transform.position + local.transform.forward * 2.5f + Vector3.up);
                    for (float t = 0f; t < 4f && vh.SeekersBurst == 0; t += 0.25f) { yield return new WaitForSeconds(0.25f); }
                    burst = vh.SeekersBurst;
                    stages = vh.StagesEntered;

                    vh.ServerDebugStage(1);
                    int vr0 = vh.RingsFired;
                    for (float t = 0f; t < 5f && vh.RingsFired == vr0; t += 0.25f) { hpP.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                    var ringA = new System.Collections.Generic.List<float>();
                    var ringB = new System.Collections.Generic.List<float>();
                    BossBrain.RingAngles(0f, 360f, VharothBrain.KindleBolts, vh.LastRingGap, VharothBrain.KindleGap, ringA);
                    BossBrain.RingAngles(0f, 360f, VharothBrain.KindleBolts, vh.LastRingGap, VharothBrain.KindleGap, ringB);
                    bool gapClear = ringA.Count > 0 && ringA.Count < VharothBrain.KindleBolts && ringA.All(a => Mathf.Abs(Mathf.DeltaAngle(a, vh.LastRingGap)) >= VharothBrain.KindleGap * 0.5f - 0.01f);
                    Log("vharoth kindling", "rings " + (vh.RingsFired - vr0) + ", kindle rings " + vh.KindleRings + ", stage " + vh.CurrentStage + ", gap " + vh.LastRingGap.ToString("F1") + " / " + vh.LastKindleGap.ToString("F1") + ", bolts " + ringA.Count + " clear " + gapClear,
                        vh.RingsFired > vr0 && vh.KindleRings >= 1 && vh.CurrentStage == VharothBrain.Stage.Kindling && Mathf.Abs(Mathf.DeltaAngle(vh.LastRingGap, vh.LastKindleGap)) < 0.01f && gapClear && ringA.SequenceEqual(ringB));
                    vh.Health.ServerSetFraction(0.64f);
                    for (float t = 0f; t < 3.5f; t += 0.25f) { hpP.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                    bool roared = vh.Form.Value == 1 && vh.StageCount == 5;
                    vh.ServerDebugBellows();
                    for (float t = 0f; t < 1.5f; t += 0.25f) { hpP.ServerSetFraction(1f); yield return new WaitForSeconds(0.25f); }
                    Log("vharoth bellows", "form " + vh.Form.Value + ", stages " + vh.StageCount + ", breaths " + vh.BellowsBreaths + ", patterns " + vh.PatternsRunning, roared && vh.BellowsBreaths >= 1 && vh.PatternsRunning >= 1);
                    vh.Health.ServerDamage(BossBrain.KillDamage, vh.transform.position, local.NetworkObjectId);
                }
                hpP.ServerSetFraction(1f);
                Log("cinder pit", "in pit " + inPit + ", theme " + pitTheme + ", lava pools " + pools + ", burns " + burned + ", lord " + (vh != null ? vh.DisplayName : "none") + ", stages " + stages + ", seekers burst " + burst,
                    inPit && pitTheme == "The Cinder Pit" && pools > 0 && burned && vh != null && stages >= 1 && burst >= 1);
                pd.ServerDebugStartFloor(depthBefore);
                yield return new WaitForSeconds(2.5f);
            }

            if (net.IsServer && local != null)
            {
                var dsDir = DungeonDirector.Instance;
                var dsHp = local.GetComponent<Health>();
                var dsMotor = local.GetComponent<FirstPersonMotor>();
                int dsDepthWas = Mathf.Max(0, dsDir.Floor.Value.y);
                string dsWhy = "";
                bool dsAll = true;
                foreach (int dsDepth in new[] { 1, 3, 5, 7 })
                {
                    dsDir.ServerDebugStartFloor(dsDepth);
                    yield return new WaitForSeconds(2.5f);
                    var dsBoss = BossBrain.Active;
                    bool dsOk = false;
                    string dsName = "none";
                    if (dsBoss != null && dsBoss.HasDesperation)
                    {
                        dsName = dsBoss.DisplayName;
                        dsBoss.Dormant = false;
                        dsMotor.Teleport(dsBoss.transform.position + Flat3(dsBoss.transform.forward).normalized * 9f + Vector3.up * 0.1f, Quaternion.LookRotation(-Flat3(dsBoss.transform.forward)));
                        yield return new WaitForSeconds(0.3f);
                        int dsZones0 = dsBoss.ZonesResolved;
                        bool dsPre = dsBoss.DesperationFired;
                        bool dsForced = dsBoss.ServerDebugDesperation();
                        for (float t = 0f; t < 14f && dsBoss.DesperationCasts == 0; t += 0.2f) { dsHp.ServerSetFraction(1f); if (dsBoss.Health.Fraction >= BossBrain.DesperationHealth) dsBoss.Health.ServerSetFraction(BossBrain.DesperationHealth * 0.9f); yield return new WaitForSeconds(0.2f); }
                        bool dsCast = dsBoss.DesperationCasts == 1;
                        for (float t = 0f; t < 9f && (dsBoss.GimmickRunning || t < 0.4f); t += 0.2f) { dsHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        dsOk = !dsPre && dsForced && dsCast && dsBoss.ZonesResolved > dsZones0 && !dsBoss.GimmickRunning;
                        dsName += " cast " + dsCast + (dsCast ? "" : " (" + dsBoss.DesperationHold + ")") + " zones " + (dsBoss.ZonesResolved - dsZones0);
                    }
                    dsWhy += dsName + (dsOk ? " ok" : " FAILED") + ", ";
                    dsAll &= dsOk;
                }
                dsHp.ServerSetFraction(1f);
                Log("boss desperation", dsWhy + "each master fires its move once below 8% and its zones resolve", dsAll);
                dsDir.ServerDebugStartFloor(dsDepthWas);
                yield return new WaitForSeconds(2.5f);
            }

            if (net.IsServer && local != null)
            {
                var rlDir = DungeonDirector.Instance;
                var rlHp = local.GetComponent<Health>();
                int rlDepthWas = Mathf.Max(0, rlDir.Floor.Value.y);
                rlDir.ServerDebugReliquary();
                yield return new WaitForSeconds(2.5f);
                var rl = BossBrain.Active as ReliquaryBrain;
                bool rlOk = false;
                string rlWhy = "no reliquary boss";
                if (rl != null)
                {
                    rl.Dormant = false;
                    local.GetComponent<FirstPersonMotor>().Teleport(rl.transform.position + Flat3(rl.transform.forward).normalized * 7f + Vector3.up * 0.1f, Quaternion.LookRotation(-Flat3(rl.transform.forward)));
                    for (float t = 0f; t < 3f && rl.CasesStanding < 3; t += 0.2f) { rlHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                    int rlStanding = rl.CasesStanding;
                    var rlFrontAt = rl.transform.position + rl.transform.forward * 3f;
                    float rlGuarded = rl.FrontFactor(rlFrontAt), rlBehind = rl.FrontFactor(rl.transform.position - rl.transform.forward * 3f);
                    bool rlPulse = rl.ServerDebugPulse();
                    for (float t = 0f; t < ReliquaryBrain.PulseTell + 1.2f && rl.PulsesCast == 0; t += 0.2f) { rlHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                    bool rlHealed = rl.PulsesCast >= 1;
                    bool rlHymn = rl.ServerDebugHymn();
                    for (float t = 0f; t < ReliquaryBrain.HymnTell + 1.5f && rl.HymnsSung == 0; t += 0.2f) { rlHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                    bool rlSang = rl.HymnsSung >= 1;
                    bool rlBrokeWard = rl.ServerDebugBreakCase(ReliquaryCase.Slot.Ward);
                    yield return new WaitForSeconds(0.4f);
                    bool rlWardGone = !rl.Has(ReliquaryCase.Slot.Ward) && Mathf.Approximately(rl.FrontFactor(rlFrontAt), 1f) && rl.CasesStanding == rlStanding - 1 && rl.Punished;
                    bool rlBrokeMercy = rl.ServerDebugBreakCase(ReliquaryCase.Slot.Mercy);
                    yield return new WaitForSeconds(0.4f);
                    bool rlMercyGone = !rl.Has(ReliquaryCase.Slot.Mercy) && !rl.ServerDebugPulse();
                    rl.Health.ServerSetFraction(0.49f);
                    for (float t = 0f; t < 7f && rl.Form.Value == 0; t += 0.2f) { rlHp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                    bool rlFused = rl.Form.Value == 1 && rl.CasesStanding == 0 && rl.Has(ReliquaryCase.Slot.Hymn);
                    rl.Health.ServerDamage(BossBrain.KillDamage, rl.transform.position, local.NetworkObjectId);
                    yield return new WaitForSeconds(1.2f);
                    bool rlRelic = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Any(d => d.Kind.Value == LootKind.Relic);
                    rlWhy = "cases " + rlStanding + ", guard " + rlGuarded.ToString("F2") + " front / " + rlBehind.ToString("F2") + " behind, pulse " + rlPulse + " healed " + rlHealed + ", hymn " + rlHymn + " sung " + rlSang
                        + ", ward case broke " + rlBrokeWard + " gone " + rlWardGone + ", mercy case broke " + rlBrokeMercy + " gone " + rlMercyGone + ", fused " + rlFused + ", relic dropped " + rlRelic;
                    rlOk = rlStanding == 3 && rlGuarded < 0.99f && Mathf.Approximately(rlBehind, 1f) && rlPulse && rlHealed && rlHymn && rlSang && rlBrokeWard && rlWardGone && rlBrokeMercy && rlMercyGone && rlFused && rlRelic;
                }
                rlHp.ServerSetFraction(1f);
                Log("reliquary cases", rlWhy, rlOk);
                rlDir.ServerDebugStartFloor(rlDepthWas);
                yield return new WaitForSeconds(2.5f);
            }

            if (net.IsServer && local != null)
            {
                var cd = DungeonDirector.Instance;
                int depthWas = Mathf.Max(0, cd.Floor.Value.y);
                cd.ServerDebugStartFloor(DungeonDirector.FinalDepth);
                yield return new WaitForSeconds(2.5f);
                var un = BossBrain.Active as UnsungBrain;
                var cm = local.GetComponent<FirstPersonMotor>();
                var cHp = local.GetComponent<Health>();
                bool lifted = false, freedSafe = false, slammed = false, landed = false;
                float peak = 0f, slamLoss = 0f;
                if (un != null)
                {
                    un.Dormant = false;
                    var close = un.transform.position + Flat3(un.transform.forward).normalized * 3f;
                    if (UnityEngine.AI.NavMesh.SamplePosition(close, out var closeHit, 3f, UnityEngine.AI.NavMesh.AllAreas)) close = closeHit.position;
                    cm.Teleport(close + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(un.transform.position - close)));
                    yield return new WaitForSeconds(0.4f);
                    float groundY = local.transform.position.y;
                    cHp.ServerSetFraction(1f);
                    local.GetComponent<PlayerDebuffs>().ServerResetGrace();
                    int freed0 = un.CrescentFreed, slams0 = un.CrescentSlams;
                    un.ServerDebugCrescent(0.3f);
                    for (float w = 0f; w < 2f && !un.IsHeld(local.NetworkObjectId); w += 0.1f) yield return new WaitForSeconds(0.1f);
                    lifted = un.IsHeld(local.NetworkObjectId);
                    yield return new WaitForSeconds(0.4f);
                    peak = local.transform.position.y - groundY;
                    float hpHeld = cHp.Current.Value;
                    un.ServerDebugSolveCrescent(local.NetworkObjectId);
                    yield return new WaitForSeconds(1.2f);
                    freedSafe = un.CrescentFreed > freed0 && !un.IsHeld(local.NetworkObjectId) && cHp.Current.Value >= hpHeld - 0.5f && local.transform.position.y - groundY < 1f && !cm.Pinned;
                    for (float w = 0f; w < 6f && (un.CrescentHolding || un.IsStunned); w += 0.2f) yield return new WaitForSeconds(0.2f);
                    yield return new WaitForSeconds(UnsungBrain.CrescentHold);
                    cm.Teleport(close + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(un.transform.position - close)));
                    yield return new WaitForSeconds(0.3f);
                    cHp.ServerSetFraction(1f);
                    float hp0 = cHp.Current.Value;
                    un.ServerDebugCrescent(0.3f);
                    for (float w = 0f; w < UnsungBrain.CrescentHold + 2f && un.CrescentSlams == slams0; w += 0.1f) yield return new WaitForSeconds(0.1f);
                    slammed = un.CrescentSlams > slams0;
                    slamLoss = hp0 - cHp.Current.Value;
                    yield return new WaitForSeconds(1.2f);
                    landed = local.transform.position.y - groundY < 1f && !cm.Pinned;
                    cHp.ServerSetFraction(1f);
                }
                Log("unsung crescent", "boss " + (un != null ? un.DisplayName : "none") + ", lifted " + lifted + " " + peak.ToString("F1") + " m up, freed by the keys " + freedSafe + ", slammed " + slammed + " for " + slamLoss.ToString("F0") + ", landed " + landed,
                    un != null && lifted && peak > 1.5f && freedSafe && slammed && slamLoss > 0f && landed);
                cd.ServerDebugStartFloor(depthWas);
                yield return new WaitForSeconds(2.5f);
            }

            if (net.IsServer && local != null && DungeonDirector.Instance.Floor.Value.y >= 1)
            {
                var rd = DungeonDirector.Instance;
                int depthNow = rd.Floor.Value.y;
                rd.ServerDebugStartFloor(depthNow);
                yield return new WaitForSeconds(2f);
                var rpr = local.GetComponent<PlayerProgress>();
                rpr.Rope.Value = true;
                var rway = DungeonDirector.Layout.WaystonePosition;
                local.GetComponent<FirstPersonMotor>().Teleport(rway + (DungeonDirector.Layout.StartRoom.Center - rway).normalized * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.3f);
                bool could = rpr.CanUseRope;
                rpr.UseRopeRpc();
                for (float t = 0f; t < 5f && !DungeonDirector.InLobby; t += 0.2f) yield return new WaitForSeconds(0.2f);
                yield return new WaitForSeconds(0.5f);
                Log("climbing rope", "could " + could + ", in camp " + DungeonDirector.InLobby + ", next depth " + rd.NextDepth.Value + " (was " + depthNow + "), rope used " + !rpr.Rope.Value,
                    could && DungeonDirector.InLobby && rd.NextDepth.Value == depthNow && !rpr.Rope.Value);
                rd.ServerDebugStartFloor(depthNow);
                yield return new WaitForSeconds(2f);
            }

            if (net.IsServer && local != null)
            {
                for (int tries = 0; tries < 4 && DungeonDirector.Instance.Phase.Value != RunPhase.Wiped; tries++)
                {
                    foreach (var p in PlayerLife.All) p.Health.ServerDamage(1e6f, p.transform.position);
                    yield return new WaitForSeconds(tries == 0 ? 0.6f : 2.5f);
                }
                var d = DungeonDirector.Instance;
                var prog = local.GetComponent<PlayerProgress>();
                Log("run summary", "phase " + d.Phase.Value + ", run " + (d.RunEndedAt.Value - d.RunStartedAt.Value).ToString("F0") + "s, kills " + prog.Kills.Value +
                    ", damage " + prog.DamageDealt.Value + ", downs " + prog.Downs.Value,
                    d.Phase.Value == RunPhase.Wiped && prog.Kills.Value >= 3 && prog.Downs.Value >= 1 && d.RunEndedAt.Value > d.RunStartedAt.Value);

                if (d.Phase.Value == RunPhase.Wiped) d.ServerDebugHoldPhase(true);
            }

            if (net.IsServer && local != null)
            {
                var synP = local.GetComponent<PlayerProgress>();

                for (int ri = 0; ri < Relics.Count; ri++) synP.ServerDebugRemoveRelic((Relic)ri);
                synP.ServerAddRelic(Relic.ThunderSigil);
                synP.ServerAddRelic(Relic.EchoStone);
                Log("relic synergy", "Storm Caller " + Relics.Has(synP, Relics.Synergy.StormCaller), Relics.Has(synP, Relics.Synergy.StormCaller));

                float cdTier0 = synP.CooldownMultiplier;
                synP.ServerAddRelic(Relic.EchoStone);
                int echoTier = synP.RelicTier(Relic.EchoStone);
                for (int ri = 0; ri < 14; ri++) synP.ServerAddRelic((Relic)ri);
                int tiered = 0;
                for (int ri = 0; ri < synP.RelicCount; ri++) if (synP.RelicTierAt(ri) > 0) tiered++;
                Log("relic tray", "Echo Stone tier " + echoTier + " (cooldowns x" + cdTier0.ToString("F2") + " -> x" + synP.CooldownMultiplier.ToString("F2") + "), carried " + synP.RelicCount + "/" + Relics.MaxCarried + ", empowered " + tiered,
                    echoTier == 1 && synP.RelicCount == Relics.MaxCarried && tiered >= 2 && synP.CooldownMultiplier > 0.05f && synP.CooldownMultiplier < cdTier0);

                for (int ri = 0; ri < Relics.Count; ri++) synP.ServerDebugRemoveRelic((Relic)ri);
                foreach (var pr in new[] { Relic.BannerOfTheFallen, Relic.RallyingBell, Relic.FrostCharm, Relic.WhettedFang }) synP.ServerAddRelic(pr);
                Log("new synergies", "War Band " + Relics.Has(synP, Relics.Synergy.WarBand) + ", Cold Steel " + Relics.Has(synP, Relics.Synergy.ColdSteel),
                    Relics.Has(synP, Relics.Synergy.WarBand) && Relics.Has(synP, Relics.Synergy.ColdSteel));

                {
                    var nr = synP;
                    var nrHp = local.GetComponent<Health>();
                    var nrLife = local.GetComponent<PlayerLife>();
                    var nrPouch = local.GetComponent<Flasks>();
                    var nrDeb = local.GetComponent<PlayerDebuffs>();
                    ulong nrId = local.NetworkObjectId;
                    if (nrLife.Downed.Value) { nrLife.ServerRevive(1f); yield return null; }
                    System.Action nrClear = () => { for (int ri = 0; ri < Relics.Count; ri++) nr.ServerDebugRemoveRelic((Relic)ri); };
                    nrClear();
                    var nrBrain = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 6f, false);
                    var nrFoe = nrBrain != null ? nrBrain.GetComponent<Health>() : null;
                    if (nrFoe != null)
                    {
                        nr.ServerResetWeapons();
                        int nrBase = Classes.Weapons.HeirloomId(nr.ClassId.Value);
                        nr.ServerAddRelic(Relic.QuickdrawTassel);
                        float plain = Health.ServerOutgoingMultiplier(nrFoe, nrId);
                        nr.ServerGiveWeapon(Classes.Weapons.Pack(nrBase + 1, 1));
                        nr.ServerEquip(1);
                        float drawn = Health.ServerOutgoingMultiplier(nrFoe, nrId);
                        float spent = Health.ServerOutgoingMultiplier(nrFoe, nrId);
                        nr.ServerResetWeapons();
                        bool tassel = Mathf.Abs(drawn / plain - (1f + RelicProcs.SwapBonus)) < 0.01f && Mathf.Abs(spent - plain) < 0.01f;

                        nrClear();
                        nr.ServerAddRelic(Relic.HangmansHook);
                        float free = Health.ServerOutgoingMultiplier(nrFoe, nrId);
                        bool held = nrDeb.ServerSeize(nrBrain.NetworkObjectId, PlayerDebuffs.SeizePin);
                        float gripped = Health.ServerOutgoingMultiplier(nrFoe, nrId);
                        bool stunned = RelicProcs.StunGrabber(nrDeb, nrBrain.NetworkObjectId) && nrBrain.IsStunned;
                        nrDeb.ServerReleaseSeize(nrBrain.NetworkObjectId);
                        bool hook = held && stunned && Mathf.Abs(gripped / free - (1f + RelicProcs.HookBonus)) < 0.01f;

                        nrClear();
                        nr.ServerAddRelic(Relic.RegicidePin);
                        nrBrain.ServerMakeCore(new EnemyBrain[0]);
                        float coreMul = Health.ServerOutgoingMultiplier(nrFoe, nrId);
                        nrHp.ServerSetFraction(0.5f);
                        float hurt = nrHp.Current.Value;
                        int mended = RelicProcs.FellCore(nr, nrFoe.transform.position);
                        nrClear();
                        float coreFree = Health.ServerOutgoingMultiplier(nrFoe, nrId);
                        bool regicide = Mathf.Abs(coreMul / coreFree - (1f + RelicProcs.CoreBonus)) < 0.01f && mended >= 1 && nrHp.Current.Value > hurt;
                        nrHp.ServerSetFraction(1f);

                        float cd0 = nrLife.DodgeCooldownNow;
                        nr.ServerAddRelic(Relic.DancersTether);
                        float cd1 = nrLife.DodgeCooldownNow;
                        nr.ServerOnDodgeRelics();
                        float tetherShield = nrHp.Shield.Value;
                        bool tether = Mathf.Abs(cd1 / cd0 - RelicProcs.TetherSlow) < 0.01f && tetherShield >= nrHp.Max.Value * RelicProcs.TetherShield * 0.95f;

                        nrClear();
                        nr.ServerAddRelic(Relic.LifelineRope);
                        float rate = RelicProcs.ReviveRate(nr);
                        RelicProcs.OnRevived(nr, nrLife);
                        bool lifeline = Mathf.Abs(rate - (1f + RelicProcs.LifelineRate)) < 0.01f && nrHp.Shield.Value >= nrHp.Max.Value * RelicProcs.LifelineShield * 0.95f;

                        nrClear();
                        nr.ServerResetFloorRelics();
                        nrPouch.ServerResetCurios();
                        nrPouch.ServerClearKeys();
                        nr.ServerAddRelic(Relic.MagpiesRing);
                        nrPouch.ServerGiveCurio(Curio.GraveLantern);
                        int full = nrPouch.CurioCharges.Value;
                        nrPouch.ServerUseCurio(local.transform.position + local.transform.forward * 3f);
                        int afterFirst = nrPouch.CurioCharges.Value;
                        nrPouch.ServerUseCurio(local.transform.position + local.transform.forward * 3f);
                        int afterSecond = nrPouch.CurioCharges.Value;
                        nrPouch.ServerGiveKey(KeyKind.Bone);
                        bool keyKept = nrPouch.ServerTakeKey(KeyKind.Bone) && nrPouch.HasKey(KeyKind.Bone);
                        bool keySpent = nrPouch.ServerTakeKey(KeyKind.Bone) && !nrPouch.HasKey(KeyKind.Bone);
                        nr.ServerResetFloorRelics();
                        bool keyAgain = nrPouch.ServerGiveKey(KeyKind.Bone) && nrPouch.ServerTakeKey(KeyKind.Bone) && nrPouch.HasKey(KeyKind.Bone);
                        nrPouch.ServerResetCurios();
                        nrPouch.ServerClearKeys();
                        bool magpie = full == 2 && afterFirst == 2 && afterSecond == 1 && keyKept && keySpent && keyAgain;

                        nrClear();
                        nr.ServerAddRelic(Relic.TrophyHook);
                        ulong trophyId = ulong.MaxValue - 5;
                        bool trophy = !RelicProcs.TrophyDue(trophyId) && RelicProcs.TrophyDue(trophyId) && !RelicProcs.TrophyDue(trophyId);
                        RelicProcs.ResetRun();

                        nrClear();
                        float noBandolier = RelicProcs.ThrownScale(nr);
                        nr.ServerAddRelic(Relic.BombersBandolier);
                        bool bandolier = noBandolier == 1f && Mathf.Abs(RelicProcs.ThrownScale(nr) - (1f + RelicProcs.ThrownBonus)) < 0.01f;

                        nrClear();
                        nr.ServerAddRelic(Relic.WellspringCup);
                        RelicProcs.OnKill(nr, nrFoe);
                        yield return new WaitForSeconds(0.2f);
                        bool cup = nr.RelicPulse(Relic.WellspringCup) > 0f;
                        if (nrBrain.IsSpawned) nrBrain.NetworkObject.Despawn();

                        bool bond = Mathf.Abs(RelicProcs.BondFactor(1f, 0f, 5f) - (1f - RelicProcs.BondSelf)) < 0.001f && Mathf.Abs(RelicProcs.BondFactor(0f, 1f, 5f) - (1f - RelicProcs.BondAlly)) < 0.001f
                            && RelicProcs.BondFactor(1f, 1f, RelicProcs.BondRange + 1f) == 1f && RelicProcs.BondFactor(0f, 0f, 1f) == 1f;

                        int epics = 0, tassels = 0;
                        for (int k = 0; k < 3000; k++)
                        {
                            var rolled = Relics.Random();
                            if (rolled == Relic.QuickdrawTassel) tassels++;
                            else if (Relics.Rarity(rolled) == RelicRarity.Epic) epics++;
                        }
                        bool scarce = Relics.Rarity(Relic.BondLocket) == RelicRarity.Epic && Relics.Rarity(Relic.QuickdrawTassel) == RelicRarity.Common && epics < tassels * 2;

                        nrClear();
                        Log("new relics", $"tassel {tassel}, hook {hook}, regicide {regicide}, tether {tether}, lifeline {lifeline}, magpie {magpie}, trophy {trophy}, bandolier {bandolier}, cup {cup}, bond {bond}, rolls: epic {epics} vs tassel {tassels} {scarce}",
                            tassel && hook && regicide && tether && lifeline && magpie && trophy && bandolier && cup && bond && scarce);
                    }
                    else Log("new relics", "no foe spawned", false);
                }

                var shockBrain = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 6f, false, true);
                var shockT = shockBrain != null ? shockBrain.GetComponent<Health>() : null;
                if (shockT != null)
                {
                    shockT.ServerSetFraction(1f);
                    float shockHp = shockT.Current.Value;
                    shockT.ServerScorch(4f, local.NetworkObjectId);
                    bool scorched = shockT.Scorched.Value;
                    shockT.ServerChill(3f);
                    Log("thermal shock", "scorched " + scorched + ", after frost: scorched " + shockT.Scorched.Value + " chilled " + shockT.Chilled.Value + ", dealt " + (shockHp - shockT.Current.Value).ToString("F0"),
                        scorched && !shockT.Scorched.Value && shockT.Current.Value < shockHp);

                    shockT.ServerBlight(4f, PlagueDoctorKit.BlightDps, local.NetworkObjectId);
                    float purgeCleric = Classes.Combos.PurgeFor(Classes.ClassId.Cleric, shockT), purgeKnight = Classes.Combos.PurgeFor(Classes.ClassId.Knight, shockT);
                    var crashNear = DungeonDirector.Instance.ServerDebugSpawn("skeleton", shockT.transform.position + Vector3.right * 1.2f, false);
                    var crashNearH = crashNear != null ? crashNear.GetComponent<Health>() : null;
                    int caught = Classes.Combos.ServerPlagueCrash(new[] { shockT }, shockT.transform.position, 3f);
                    Log("purge and plague crash", "purge Cleric x" + purgeCleric.ToString("F2") + " Knight x" + purgeKnight.ToString("F2") + ", crash spread to " + caught + " (neighbour blighted " + (crashNearH != null && crashNearH.Blighted.Value) + ")",
                        purgeCleric > 1.2f && purgeKnight == 1f && caught >= 1 && crashNearH != null && crashNearH.Blighted.Value);
                    if (crashNear != null && crashNear.IsSpawned) crashNear.NetworkObject.Despawn();
                }

                {
                    var emb = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f, false);
                    var embLife = local.GetComponent<PlayerLife>();
                    if (embLife.Downed.Value) { embLife.ServerRevive(1f); yield return null; }
                    var embHp = local.GetComponent<Health>();
                    float e0 = 0f, e1 = 0f; int patches = 0; string tag = "";
                    if (emb != null)
                    {
                        emb.ServerMakeElite(EliteAffix.Emberbound);
                        tag = EliteAffixes.Tag(emb.AffixKind);
                        embHp.ServerSetFraction(1f);
                        e0 = embHp.Current.Value;
                        emb.ServerDropEmber(local.transform.position);
                        patches = emb.EmberPatchCount;
                        yield return new WaitForSeconds(1.1f);
                        e1 = embHp.Current.Value;
                        emb.NetworkObject.Despawn();
                        embHp.ServerSetFraction(1f);
                    }
                    Log("emberbound", tag + ": patches " + patches + ", standing in it " + e0.ToString("F0") + " -> " + e1.ToString("F0"), tag == "EMBERBOUND" && patches == 1 && e1 < e0);
                }

                {
                    var c0 = new Vector3(5000f, 0f, 5000f);
                    float t0 = Time.time + 10000f;
                    bool alone = Ultimates.ServerNoteCast(901, c0, 0, t0, out _, out _);
                    bool samePlayer = Ultimates.ServerNoteCast(901, c0 + Vector3.right, 0, t0 + 1f, out _, out _);
                    bool far = Ultimates.ServerNoteCast(902, c0 + Vector3.right * 40f, 1, t0 + 1.5f, out _, out _);
                    bool pair = Ultimates.ServerNoteCast(903, c0 + Vector3.right * 6f, 2, t0 + 2f, out var pAt, out var pCls);
                    bool late = Ultimates.ServerNoteCast(904, c0, 3, t0 + 20f, out _, out _);

                    var cenProg = local.GetComponent<PlayerProgress>();
                    var cenHp = local.GetComponent<Health>();
                    var cenLife = local.GetComponent<PlayerLife>();
                    if (cenLife.Downed.Value) { cenLife.ServerRevive(1f); yield return null; }
                    var cenFoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 5f, false);
                    float cen0 = 0f, cen1 = 0f;
                    if (cenFoe != null && cenProg.ServerAddRelic(Loot.Relic.PlagueCenser))
                    {
                        var cfh = cenFoe.GetComponent<Health>();
                        cfh.ServerBlight(4f, PlagueDoctorKit.BlightDps, local.NetworkObjectId);
                        cenHp.ServerSetFraction(0.5f);
                        cen0 = cenHp.Current.Value;
                        Classes.Combos.ServerMultiplier(cfh, cenProg);
                        cen1 = cenHp.Current.Value;
                        cenProg.ServerRemoveRelic(Loot.Relic.PlagueCenser);
                        cenHp.ServerSetFraction(1f);
                    }
                    if (cenFoe != null && cenFoe.IsSpawned) cenFoe.NetworkObject.Despawn();
                    Log("plague censer", "health " + cen0.ToString("F1") + " -> " + cen1.ToString("F1"), cen1 > cen0);
                    Log("convergence", "alone " + alone + ", same player " + samePlayer + ", 40 m apart " + far + ", pair " + pair + " (partner class " + pCls + "), 18 s late " + late,
                        !alone && !samePlayer && !far && pair && pCls == 0 && !late);
                }

                {
                    var pdk = local.GetComponent<PlagueDoctorKit>();
                    var dil = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 5f, false);
                    var dilH = dil != null ? dil.GetComponent<Health>() : null;
                    bool dilBlight = true, fullBlight = false; float dilHp0 = 0f, dilHp1 = 0f;
                    if (pdk != null && dilH != null)
                    {
                        dilHp0 = dilH.Current.Value;
                        pdk.ServerSplash(dilH.transform.position, true);
                        dilBlight = dilH.Blighted.Value; dilHp1 = dilH.Current.Value;
                        pdk.ServerSplash(dilH.transform.position);
                        fullBlight = dilH.Blighted.Value;
                    }
                    Log("dilute vials", "dilute: blighted " + dilBlight + ", hurt " + (dilHp0 - dilHp1).ToString("F0") + "; full vial blighted " + fullBlight,
                        !dilBlight && dilHp1 < dilHp0 && fullBlight);
                    if (dil != null && dil.IsSpawned) dil.NetworkObject.Despawn();

                    {
                        var fes = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 6f, false, calm: true);
                        var fh = fes != null ? fes.GetComponent<Health>() : null;
                        int st1 = 0, st4 = 0; float oneTick = 0f, fourTick = 0f;
                        if (fh != null)
                        {
                            fh.ServerSetMax(5000f, refill: true);
                            fh.ServerBlight(4f, 10f, local.NetworkObjectId);
                            st1 = fh.BlightStacks.Value;
                            float a0 = fh.Current.Value; yield return new WaitForSeconds(1.05f); oneTick = a0 - fh.Current.Value;
                            for (int i = 0; i < 5; i++) { fh.ServerBlight(4f, 10f, local.NetworkObjectId); yield return new WaitForSeconds(0.55f); }
                            st4 = fh.BlightStacks.Value;
                            float b0 = fh.Current.Value; yield return new WaitForSeconds(1.05f); fourTick = b0 - fh.Current.Value;
                        }
                        if (fes != null && fes.IsSpawned) fes.NetworkObject.Despawn();
                        Log("festering blight", "stacks " + st1 + " -> " + st4 + ", one second at 1 stack " + oneTick.ToString("F0") + ", at 4 " + fourTick.ToString("F0"),
                            st1 == 1 && st4 == Health.MaxBlightStacks && fourTick > oneTick * (1f + Health.BlightStackStep * (Health.MaxBlightStacks - 1)) * 0.65f);
                    }

                    {
                        var pl = local.GetComponent<PlayerLife>();
                        var pp = local.GetComponent<PlayerProgress>();
                        var meH = local.GetComponent<Health>();
                        meH.Shield.Value = 0f;
                        int pd0 = pl.PerfectDodges;
                        pl.ServerDebugDodge();
                        float hp0 = meH.Current.Value;
                        meH.ServerDamage(30f, local.transform.position + local.transform.forward * 2f, ulong.MaxValue);
                        bool untouched = meH.Current.Value >= hp0;
                        pl.ServerDebugDodge();
                        float hpTrap = meH.Current.Value;
                        meH.Unavoidable().ServerDamage(30f, local.transform.position + Vector3.down, ulong.MaxValue);
                        Log("traps ignore dodge", "a trap hit during dodge frames took " + (hpTrap - meH.Current.Value).ToString("F0"), meH.Current.Value < hpTrap);
                        bool ready = Time.time < pp.PerfectStrikeUntil;
                        var foeP = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 4f, false, calm: true);
                        var fhp = foeP != null ? foeP.GetComponent<Health>() : null;
                        float boosted = 0f, plain = 0f;
                        if (fhp != null)
                        {
                            fhp.ServerSetMax(5000f, refill: true);
                            float f0 = fhp.Current.Value; fhp.ServerDamage(20f, local.transform.position, local.NetworkObjectId); boosted = f0 - fhp.Current.Value;
                            float f1 = fhp.Current.Value; fhp.ServerDamage(20f, local.transform.position, local.NetworkObjectId); plain = f1 - fhp.Current.Value;
                            foeP.NetworkObject.Despawn();
                        }

                        int pd1 = pl.PerfectDodges;
                        Log("perfect dodge", "dodged untouched " + untouched + ", perfect " + pd0 + " -> " + pd1 + ", counter ready " + ready + ", counter hit " + boosted.ToString("F1") + " vs next " + plain.ToString("F1"),
                            untouched && pd1 == pd0 + 1 && ready && boosted > plain * 1.2f);
                    }
                    {
                        System.Func<Vector3, Vector3> TgFlat = q => new Vector3(q.x, 0f, q.z);
                        var tgLay = DungeonDirector.Layout;
                        var tgBeds = new System.Collections.Generic.List<Vector3>();
                        foreach (var tgSt in SpikeTrap.All) if (tgSt != null) tgBeds.Add(tgSt.transform.position);
                        float tgClosest = float.MaxValue; string tgPair = "none";
                        for (int tgI = 0; tgI < tgBeds.Count; tgI++)
                        {
                            for (int tgK = tgI + 1; tgK < tgBeds.Count; tgK++)
                            {
                                float tgD = Vector3.Distance(TgFlat(tgBeds[tgI]), TgFlat(tgBeds[tgK])) - SpikeTrap.Reach * 2f;
                                if (tgD < tgClosest) { tgClosest = tgD; tgPair = "bed-bed"; }
                            }
                            if (tgLay != null)
                                foreach (var tgV in tgLay.FlameTraps)
                                {
                                    float tgD = Vector3.Distance(TgFlat(tgBeds[tgI]), TgFlat(tgV.At)) - SpikeTrap.Reach - FlameJet.HalfWidth;
                                    if (tgD < tgClosest) { tgClosest = tgD; tgPair = "bed-vent"; }
                                }
                        }
                        Log("trap spacing", tgBeds.Count + " beds, " + (tgLay != null ? tgLay.FlameTraps.Count : 0) + " vents, closest gap " + (tgClosest == float.MaxValue ? "n/a" : tgClosest.ToString("F1")) + " m (" + tgPair + ")",
                            tgClosest >= SpikeTrap.MinGap - 0.6f);
                    }

                    if (pdk != null)
                    {
                        var vA = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.right * 5f, false, calm: true);
                        var vB = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position - local.transform.right * 5f, false, calm: true);
                        var hA = vA != null ? vA.GetComponent<Health>() : null;
                        var hB = vB != null ? vB.GetComponent<Health>() : null;
                        float fresh = 0f, festered = 0f;
                        if (hA != null && hB != null)
                        {
                            hA.ServerSetMax(5000f, refill: true); hB.ServerSetMax(5000f, refill: true);
                            for (int i = 0; i < 4; i++) { hB.ServerBlight(4f, 0.01f, local.NetworkObjectId); yield return new WaitForSeconds(0.55f); }
                            float a0 = hA.Current.Value, b0 = hB.Current.Value;
                            pdk.ServerSplash(hA.transform.position);
                            pdk.ServerSplash(hB.transform.position);
                            fresh = a0 - hA.Current.Value; festered = b0 - hB.Current.Value;
                        }
                        if (vA != null && vA.IsSpawned) vA.NetworkObject.Despawn();
                        if (vB != null && vB.IsSpawned) vB.NetworkObject.Despawn();
                        Log("vial per stack", "fresh target " + fresh.ToString("F1") + ", four stacks " + festered.ToString("F1"), fresh > 0f && festered > fresh * (1f + PlagueDoctorKit.StackBonus * 2f));
                        var tme = local.GetComponent<Health>();
                        tme.ServerSetFraction(0.5f);
                        float tb0 = tme.Current.Value;

                        var eA = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 5f, false, calm: true);
                        var ehA = eA != null ? eA.GetComponent<Health>() : null;
                        int drawn = 0; float edmg = 0f; bool clean = false;
                        if (ehA != null)
                        {
                            ehA.ServerSetMax(5000f, refill: true);
                            for (int i = 0; i < 4; i++) { ehA.ServerBlight(6f, 0.01f, local.NetworkObjectId); yield return new WaitForSeconds(0.55f); }
                            float e0 = ehA.Current.Value;
                            pdk.ServerExpunge(local.transform.position, out drawn);
                            edmg = e0 - ehA.Current.Value;
                            clean = !ehA.Blighted.Value && ehA.BlightStacks.Value == 0;
                        }
                        float healedTo = tme.Current.Value - tb0;
                        if (eA != null && eA.IsSpawned) eA.NetworkObject.Despawn();
                        Log("expunge", "stacks drawn " + drawn + ", dealt " + edmg.ToString("F1") + ", clean " + clean + ", healed " + healedTo.ToString("F0") + " of " + tme.Max.Value.ToString("F0"),
                            drawn >= 4 && edmg > PlagueDoctorKit.ExpungePerStack * 3f && clean && healedTo > tme.Max.Value * (PlagueDoctorKit.ExpungeHealBase + 0.02f));
                        tme.ServerSetFraction(1f);

                        var zA = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f, false, calm: true);
                        var zB = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f + local.transform.right * 3f, false, calm: true);
                        bool zFirst = false, zFull = false, zJumped = false;
                        if (zA != null && zB != null)
                        {
                            var zhA = zA.GetComponent<Health>(); var zhB = zB.GetComponent<Health>();
                            zhA.ServerSetMax(5000f, refill: true); zhB.ServerSetMax(5000f, refill: true);
                            zA.ServerStun(10f); zB.ServerStun(10f);
                            yield return new WaitForSeconds(0.3f);
                            var picked = pdk.ServerPatientZero(zA.transform.position);
                            yield return new WaitForSeconds(0.6f);
                            zFirst = picked == zhA && pdk.PatientZero == zhA && PlagueDoctorKit.IsPlagued(zhA);
                            zFull = zhA.BlightStacks.Value == Health.MaxBlightStacks;
                            zhA.ServerDamage(1e6f, zhA.transform.position, local.NetworkObjectId);
                            yield return new WaitForSeconds(0.7f);
                            zJumped = pdk.PatientZero == zhB && PlagueDoctorKit.IsPlagued(zhB);
                        }
                        if (zA != null && zA.IsSpawned) zA.NetworkObject.Despawn();
                        if (zB != null && zB.IsSpawned) zB.NetworkObject.Despawn();
                        Log("patient zero", "picked the aimed foe " + zFirst + ", full stacks " + zFull + ", jumped on death " + zJumped, zFirst && zFull && zJumped);
                    }

                    {
                        var bme = local.GetComponent<Health>();
                        bme.Shield.Value = 0f;
                        bme.ServerSetFraction(1f);
                        ClericKit.Bless(bme, bme.Max.Value * 0.1f);
                        float sh1 = bme.Shield.Value;
                        ClericKit.Bless(bme, bme.Max.Value * 0.5f);
                        float sh2 = bme.Shield.Value;
                        bool capped = sh2 <= bme.Max.Value * ClericKit.BenedictionCap + 0.5f && sh2 > sh1;
                        bme.Shield.Value = 0f;
                        var ultC = local.GetComponent<Ultimates>();
                        var dFoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 4f, false, calm: true);
                        var dfh = dFoe != null ? dFoe.GetComponent<Health>() : null;
                        if (dfh != null) dfh.ServerSetMax(5000f, refill: true);
                        bme.ServerSetFraction(0.5f);
                        float dh0 = bme.Current.Value, df0 = dfh != null ? dfh.Current.Value : 0f;
                        var dawn = typeof(Ultimates).GetMethod("Dawnbreak", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        Coroutine dawnRun = dawn != null ? ultC.StartCoroutine((IEnumerator)dawn.Invoke(ultC, new object[] { local.transform.position, 1f })) : null;
                        yield return new WaitForSeconds(1.3f);
                        float dh1 = bme.Current.Value, df1 = dfh != null ? dfh.Current.Value : 0f;

                        if (dawnRun != null) ultC.StopCoroutine(dawnRun);
                        if (dFoe != null && dFoe.IsSpawned) dFoe.NetworkObject.Despawn();
                        bme.ServerSetFraction(1f); bme.Shield.Value = 0f;
                        Log("cleric benediction and dawnbreak", "overheal shield " + sh1.ToString("F0") + " -> " + sh2.ToString("F0") + " (cap " + (bme.Max.Value * ClericKit.BenedictionCap).ToString("F0") + "), dawn healed " + dh0.ToString("F0") + " -> " + dh1.ToString("F0") + ", burned foe " + (df0 - df1).ToString("F0"),
                            sh1 > 0f && capped && dh1 > dh0 && df1 < df0);
                    }

                    var plife = local.GetComponent<PlayerLife>();
                    bool wasDowned = plife.Downed.Value;
                    if (wasDowned) plife.ServerRevive(1f);
                    local.GetComponent<PlayerDebuffs>().WardUntil.Value = 0;
                    yield return null;
                    byte oldPet = local.PetKind.Value;
                    local.PetKind.Value = (byte)PetCompanion.Kind.Toad;
                    var pdeb = local.GetComponent<PlayerDebuffs>();
                    pdeb.ServerPoison(6f, 0.1f);
                    bool poisonedFirst = pdeb.Poisoned;
                    yield return new WaitForSeconds(0.8f);
                    bool gulped = !pdeb.Poisoned;

                    local.PetKind.Value = (byte)PetCompanion.Kind.MimicPup;
                    PetPerks.ForceChance = true;
                    int pots0 = LootDrop.All.Count(d => d != null && d.Kind.Value == LootKind.PotionHP);
                    PetPerks.ServerChestOpened(local.transform.position);
                    int pots1 = LootDrop.All.Count(d => d != null && d.Kind.Value == LootKind.PotionHP);
                    PetPerks.ForceChance = false;
                    local.PetKind.Value = (byte)PetCompanion.Kind.Salamander;
                    var sal = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 1.5f, false);
                    bool salScorched = false;
                    if (sal != null)
                    {
                        yield return new WaitForSeconds(0.3f);

                        var salMotor = local.GetComponent<FirstPersonMotor>();
                        var salTo = sal.transform.position - local.transform.position; salTo.y = 0f;
                        if (salMotor != null && salTo.magnitude > 2f) { salMotor.Teleport(sal.transform.position - salTo.normalized * 1.5f + Vector3.up * 0.1f, local.transform.rotation); yield return new WaitForSeconds(0.2f); }
                        var salMe = local.GetComponent<Health>();
                        salMe.Shield.Value = 0f;
                        float salHp0 = salMe.Current.Value;
                        salMe.ServerDamage(25f, sal.transform.position, sal.NetworkObjectId);
                        Debug.Log("[Smoke] salamander: attacker " + Vector3.Distance(sal.transform.position, local.transform.position).ToString("F1") + " m away, health lost " + (salHp0 - salMe.Current.Value).ToString("F1") + ", pet " + (PetCompanion.Kind)local.PetKind.Value);
                        salScorched = sal.GetComponent<Health>().Scorched.Value;
                        sal.NetworkObject.Despawn();
                    }
                    Log("new pets", "mimic pup potions " + pots0 + " -> " + pots1 + ", salamander scorched the attacker " + salScorched, pots1 > pots0 && salScorched);
                    local.PetKind.Value = oldPet;
                    string mothLine = PetPerks.Short(PetCompanion.Kind.Moth);
                    Log("pet perks", "(was downed " + wasDowned + ") poisoned " + poisonedFirst + " -> toad gulped " + gulped + "; wardrobe lines e.g. '" + mothLine + "'",
                        poisonedFirst && gulped && mothLine.Length > 0 && PetPerks.Short(PetCompanion.Kind.Kitten).Length > 0);
                    if (DungeonDirector.Instance.Phase.Value == RunPhase.Wiped) DungeonDirector.Instance.ServerDebugHoldPhase(false);

                    bool un1 = local.ServerUnstuck(), un2 = local.ServerUnstuck();
                    yield return null; yield return null;
                    Log("unstuck", "first " + un1 + ", again at once " + un2 + " (cooldown)", un1 && !un2);
                }

                int optionsFound = 0, optionsBad = 0;
                foreach (Classes.ClassId cid in System.Enum.GetValues(typeof(Classes.ClassId)))
                    foreach (var sl in new[] { Classes.AbilitySlot.Q, Classes.AbilitySlot.E })
                    {
                        var names = new System.Collections.Generic.HashSet<string>();
                        for (int t = 1; t <= Classes.AbilityRanks.Tiers; t++)
                            foreach (bool ob in new[] { false, true })
                            {
                                var o = Classes.AbilityRanks.Get(cid, sl, t, ob);
                                if (string.IsNullOrEmpty(o.Name) || string.IsNullOrEmpty(o.Text) || !names.Add(o.Name)) optionsBad++; else optionsFound++;
                            }
                    }

                var synLife = local.GetComponent<PlayerLife>();
                var synH = local.GetComponent<Health>();
                synH.ServerSetFraction(1f);
                Classes.AbilityKit.ServerDamageZone(local.transform.position, 3f, 0.5f, 0.75f, null, "test");
                float bastioned = Classes.AbilityKit.AllyIncoming(synLife, 100f, local.transform.position);
                yield return new WaitForSeconds(0.6f);
                Classes.AbilityKit.ServerSanctuary(synH, 2f, 424242);
                float sanctified = Classes.AbilityKit.AllyIncoming(synLife, synH.Current.Value * 3f, local.transform.position);
                float second = Classes.AbilityKit.AllyIncoming(synLife, synH.Current.Value * 3f, local.transform.position);
                Classes.AbilityKit.ServerClearSanctuary(424242);
                Log("rank choices", optionsFound + " options, " + optionsBad + " missing or repeated; bastion 100 -> " + bastioned.ToString("F0") + ", sanctuary leaves " + (synH.Current.Value - sanctified).ToString("F0") + " (then " + (synH.Current.Value - second).ToString("F0") + ")",
                    optionsBad == 0 && optionsFound == 16 * System.Enum.GetValues(typeof(Classes.ClassId)).Length && Mathf.Abs(bastioned - 75f) < 0.5f && Mathf.Abs(synH.Current.Value - sanctified - 1f) < 0.01f && second > synH.Current.Value);

                float k4 = Difficulty.KillLootShare(4), perPlayer = Difficulty.SpawnCount(4) / Difficulty.SpawnCount(1) * k4 / 4f;
                Log("coop loot share", "kill rolls x" + k4.ToString("F2") + " for 4, each player's kill income x" + perPlayer.ToString("F2") + " of solo; chests x" + Difficulty.FixedLootShare(4),
                    Mathf.Abs(perPlayer - 1f) < 0.01f && Difficulty.KillLootShare(1) == 1f && Difficulty.FixedLootShare(4) == 4f);

                var rp = local.GetComponent<Flasks>();
                var rlife = local.GetComponent<PlayerLife>();
                var rhp = local.GetComponent<Health>();
                if (rp != null)
                {
                    rhp.ServerSetFraction(1f);
                    rp.Rare.Value = 0;
                    bool wasDown = rlife.Downed.Value;
                    if (wasDown) rlife.ServerRevive(1f);
                    yield return null;
                    bool gave = rp.ServerGiveRare(Progression.RareItem.Ironbark), full = !rp.ServerGiveRare(Progression.RareItem.Bloodfury);
                    rp.ServerUseRare();
                    yield return null;
                    rhp.Shield.Value = 0f;
                    float b0 = rhp.Current.Value; rhp.ServerDamage(40f, local.transform.position + Vector3.forward); float ironHit = b0 - rhp.Current.Value;
                    bool iron = rp.Ironbark;
                    rp.IronbarkUntil.Value = 0;
                    rhp.ServerSetFraction(1f);
                    b0 = rhp.Current.Value; rhp.ServerDamage(40f, local.transform.position + Vector3.forward); float plainHit = b0 - rhp.Current.Value;
                    float att0 = synP.AttackMultiplier;
                    rp.ServerGiveRare(Progression.RareItem.Bloodfury); rp.ServerUseRare();
                    yield return null;
                    float att1 = synP.AttackMultiplier;
                    rp.BloodfuryUntil.Value = 0;
                    rhp.ServerSetFraction(1f);
                    rp.ServerGiveRare(Progression.RareItem.GraveStillness); rp.ServerUseRare();
                    yield return null;
                    b0 = rhp.Current.Value; rhp.ServerDamage(80f, local.transform.position + Vector3.forward);
                    bool stone = rp.InStasis && rhp.Current.Value >= b0 - 0.01f && !rlife.CanAct && !rlife.Targetable;
                    rp.StasisUntil.Value = 0; rlife.VeiledUntil = 0f;
                    Log("rare draughts", (wasDown ? "(revived first) " : "") + "slot took one " + gave + ", second refused " + full + ", ironbark " + iron + " (hit " + ironHit.ToString("F0") + " vs " + plainHit.ToString("F0") + "), bloodfury attack x" + att0.ToString("F2") + " -> x" + att1.ToString("F2") + ", stone " + stone,
                        gave && full && iron && ironHit < plainHit * 0.7f && att1 > att0 * 1.3f && stone);

                    var prey = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 5f, false);
                    int birds0 = Phoenix.All.Count;
                    rp.Rare.Value = 0;
                    rp.ServerGiveRare(Progression.RareItem.PhoenixTome); bool read = rp.ServerUseRare();
                    Phoenix bird = Phoenix.All.LastOrDefault();
                    bool scorchedPrey = false; float preyHp = prey != null ? prey.GetComponent<Health>().Current.Value : 0f;
                    for (float t = 0f; t < 6f && prey != null && !scorchedPrey; t += 0.1f)
                    {
                        rhp.ServerSetFraction(1f);
                        var ph = prey.GetComponent<Health>();
                        scorchedPrey = ph.Scorched.Value || ph.Current.Value < preyHp;
                        yield return new WaitForSeconds(0.1f);
                    }
                    bool egg = false, reborn = false;
                    if (bird != null)
                    {
                        bird.GetComponent<Health>().ServerDamage(1e6f, bird.transform.position);
                        yield return null;
                        egg = bird.Egg.Value;
                        for (float t = 0f; t < Phoenix.EggSeconds + 1.5f && bird != null && bird.Egg.Value; t += 0.1f) yield return new WaitForSeconds(0.1f);
                        reborn = bird != null && !bird.Egg.Value && bird.Rebirths == 1;
                    }
                    Log("phoenix tome", "read " + read + ", birds " + birds0 + " -> " + Phoenix.All.Count + ", struck its prey " + scorchedPrey + ", egg when downed " + egg + ", reborn " + reborn,
                        read && bird != null && scorchedPrey && egg && reborn);
                    if (bird != null && bird.IsSpawned) bird.NetworkObject.Despawn();

                    bool stormHit = false;
                    if (prey != null && prey.IsSpawned)
                    {
                        var ph2 = prey.GetComponent<Health>();
                        ph2.ServerSetFraction(1f);
                        float before2 = ph2.Current.Value;
                        rp.Rare.Value = 0; rp.ServerGiveRare(Progression.RareItem.StormTome); rp.ServerUseRare();
                        for (float t = 0f; t < 3f && !stormHit; t += 0.1f) { rhp.ServerSetFraction(1f); stormHit = ph2 == null || ph2.Current.Value < before2; yield return new WaitForSeconds(0.1f); }
                    }
                    rp.Rare.Value = 0; rp.ServerGiveRare(Progression.RareItem.SanctuaryTome); rp.ServerUseRare();
                    yield return null;
                    rhp.ServerSetFraction(1f); rhp.Shield.Value = 0f;
                    float s0 = rhp.Current.Value; rhp.ServerDamage(40f, local.transform.position + Vector3.forward); float sanctHit = s0 - rhp.Current.Value;
                    Log("storm and sanctuary tomes", "storm struck " + stormHit + ", hit in sanctuary " + sanctHit.ToString("F0") + " (plain was " + plainHit.ToString("F0") + ")",
                        stormHit && sanctHit < plainHit * 0.8f);
                    if (prey != null && prey.IsSpawned) prey.NetworkObject.Despawn();

                    var beast = DungeonDirector.Instance.ServerDebugSpawn("brute", local.transform.position + local.transform.forward * 4f, false);
                    if (beast != null)
                    {
                        var bh = beast.GetComponent<Health>();
                        float fullHit = HitZones.Multiplier(bh, HitZone.Weak, true);
                        Arrows.ReportZone(local.NetworkObjectId, bh.Center, HitZone.Weak);
                        yield return null;
                        float cooling = HitZones.Multiplier(bh, HitZone.Weak, true);
                        bool raged = beast.Enraged;
                        Log("weak point burst", "full x" + fullHit.ToString("F2") + ", then x" + cooling.ToString("F2") + " while it recovers, brute enraged " + raged,
                            fullHit > cooling && raged);
                        if (beast.IsSpawned) beast.NetworkObject.Despawn();
                    }
                    else Log("weak point burst", "no brute prefab", false);
                }
            }

            if (net.IsServer && NetworkPlayer.Local != null)
            {
                var cme = NetworkPlayer.Local;
                var cp = cme.GetComponent<PlayerProgress>();
                var combos = System.Array.Find(UI.Codex.GuideRight, s => s.Title == "COMBOS");

                int knownBefore = System.Array.FindAll(combos.Parts, pt => UI.Codex.Knows(pt.Key)).Length;
                var fresh = System.Array.Find(combos.Parts, pt => !UI.Codex.Knows(pt.Key));
                string before = UI.Codex.BodyOf(combos);
                bool newOnce = UI.Codex.Learn("smoke.once", null) && !UI.Codex.Learn("smoke.once", null);
                if (fresh.Key != null) UI.Codex.Learn(fresh.Key, null);
                string after = UI.Codex.BodyOf(combos);
                bool combosOk = knownBefore > 0 && (fresh.Key == null || (!before.Contains(fresh.Text) && after.Contains(fresh.Text)))
                    && UI.Codex.TitleOf(combos).Contains("(" + (knownBefore + (fresh.Key != null ? 1 : 0)) + " / ");

                int bi = UI.Bestiary.IndexOf("BruteBrain");
                UI.Bestiary.See("BruteBrain");
                int st1 = UI.Bestiary.Stage(bi);
                UI.Bestiary.Killed("BruteBrain");
                int st2 = UI.Bestiary.Stage(bi);
                string t2 = UI.Bestiary.TextFor(bi);
                for (int k = 0; k < UI.Bestiary.StudyKills; k++) UI.Bestiary.Killed("BruteBrain");
                int st3 = UI.Bestiary.Stage(bi);
                bool lastEntry = UI.Bestiary.See(UI.Bestiary.Entries[UI.Bestiary.Entries.Length - 1].Type) || UI.Bestiary.Seen(UI.Bestiary.Entries.Length - 1);
                Log("guide and bestiary fill in", "combo learned once " + newOnce + ", combos page " + UI.Codex.TitleOf(combos) + " ok " + combosOk + "; brute stages " + st1 + " -> " + st2 + " -> " + st3 + " ('" + t2 + "'), entry " + UI.Bestiary.Entries.Length + " recorded " + lastEntry,
                    newOnce && combosOk && st1 >= 1 && st2 >= 2 && st2 >= st1 && st3 == 3 && (st2 == 3 || t2.Contains("defeated to learn more")) && lastEntry && UI.Bestiary.Entries.Length > 32);

                var dl = Progression.DamageSheet.For(cp);
                float ratio = cp.AttackMultiplier / Progression.DamageSheet.StartMultiplier(cp);
                bool sheetOk = dl.Count >= 3 && dl.TrueForAll(l => l.Now > 0f && l.Start > 0f) && Mathf.Abs(dl[0].Now / dl[0].Start - ratio) < 0.01f;
                Log("damage sheet", cp.ClassId.Value + ": " + string.Join(", ", dl.ConvertAll(l => l.Name + " " + Mathf.RoundToInt(l.Now) + " (start " + Mathf.RoundToInt(l.Start) + ")")), sheetOk);

                float w0 = Player.Ultimates.WisdomCharge(cp);
                cp.ServerAddBonus(Core.StatType.WIS, 6f);
                yield return null;
                float w1 = Player.Ultimates.WisdomCharge(cp);
                cp.ServerAddBonus(Core.StatType.WIS, -6f);
                var (wo, wd) = Player.Ultimates.WyrmLine(Vector3.zero, Vector3.forward, new Vector3(0f, 30f, 20f));
                var (wo2, wd2) = Player.Ultimates.WyrmLine(Vector3.zero, Vector3.forward, new Vector3(0f, 1.55f, 20f));
                float upPitch = Mathf.Asin(wd.y) * Mathf.Rad2Deg;
                Log("wisdom and wyrm aim", "ult charge x" + w0.ToString("F3") + " -> x" + w1.ToString("F3") + " with WIS drills; wyrms aimed high pitch " + upPitch.ToString("F0") + " deg (cap " + Player.Ultimates.WyrmMaxPitch + "), level " + wd2.y.ToString("F2"),
                    w1 > w0 + 0.01f && Mathf.Abs(upPitch - Player.Ultimates.WyrmMaxPitch) < 1f && Mathf.Abs(wd2.y) < 0.02f && wd.z > 0f);
            }

            if (net.IsServer && NetworkPlayer.Local != null && DungeonDirector.Instance != null)
            {
                var kme = NetworkPlayer.Local;
                var kp = kme.GetComponent<PlayerProgress>();
                var kfoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", kme.transform.position + kme.transform.forward * 5f, false, calm: true);
                bool kept = false, spent = false;
                if (kfoe != null)
                {
                    var kh = kfoe.GetComponent<Health>();
                    kh.ServerSetMax(5000f, refill: true);
                    yield return null;
                    kp.PerfectStrikeUntil = Time.time + 2f;
                    kh.Ticking().ServerDamage(3f, kh.transform.position, kme.NetworkObjectId);
                    kept = kp.PerfectStrikeUntil > Time.time;
                    kh.ServerDamage(3f, kme.transform.position, kme.NetworkObjectId);
                    spent = kp.PerfectStrikeUntil <= 0f;
                    if (kfoe.IsSpawned) kfoe.NetworkObject.Despawn();
                }
                Log("counter kept from ticks", "spawned " + (kfoe != null) + ", kept through a tick " + kept + ", spent by a blow " + spent, kept && spent);
            }

            if (net.IsServer && NetworkPlayer.Local != null && DungeonDirector.Instance != null)
            {
                var td = DungeonDirector.Instance;
                var tme = NetworkPlayer.Local;
                var tmotor = tme.GetComponent<FirstPersonMotor>();
                td.ServerDebugTutorial();
                yield return new WaitForSeconds(2.5f);
                var tl = DungeonDirector.Layout;
                bool tIn = DungeonDirector.InTutorial && tl != null && tl.Rooms.Count == DungeonLayout.TutorialRooms;
                int tOthers = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Count(e => !e.IsDead && !(e is BossBrain));
                var tBoss = BossBrain.Active;
                string tBossName = tBoss != null ? tBoss.DisplayName : null;
                bool tNoLoot = tBoss != null && tBoss.NoLoot;
                bool tGatesShut = td.TutorialGates.Count == DungeonLayout.TutorialRooms - 1 && td.TutorialGates.All(g => g != null && g.Closed.Value);
                float tScale = Health.FloorPlayerDamageScale;
                var tProblems = new System.Collections.Generic.List<string>();
                for (int li = 0; li < DungeonLayout.TutorialRooms - 1 && tIn; li++)
                {
                    if (td.TutStep.Value != li) { tProblems.Add("lesson " + li + " not under way (" + td.TutStep.Value + ")"); break; }
                    td.ServerDebugMeetLesson();
                    for (float t = 0f; t < 3f && !td.TutDone.Value; t += 0.2f) yield return new WaitForSeconds(0.2f);
                    if (!td.TutDone.Value || td.TutorialGates[li].Closed.Value) { tProblems.Add("lesson " + li + " met " + td.TutDone.Value + ", gate shut " + td.TutorialGates[li].Closed.Value); break; }
                    var nr = tl.Rooms[li + 1];
                    var tat = nr.Center + Vector3.back * (nr.Size.y / 2f - 3f) + Vector3.up * 0.1f;
                    tmotor.Teleport(tat, Quaternion.LookRotation(Vector3.forward));
                    for (float t = 0f; t < 3f && td.TutStep.Value != li + 1; t += 0.2f) yield return new WaitForSeconds(0.2f);
                    yield return new WaitForSeconds(0.4f);
                    var nl = (DungeonDirector.Lesson)(li + 1);
                    if (td.TutStep.Value != li + 1) { tProblems.Add("lesson " + (li + 1) + " did not begin"); break; }
                    if (nl == DungeonDirector.Lesson.Attack && FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None).Length < 3) tProblems.Add("no dummies");
                    if ((nl == DungeonDirector.Lesson.Dodge || nl == DungeonDirector.Lesson.Abilities || nl == DungeonDirector.Lesson.Telegraphs || nl == DungeonDirector.Lesson.Shields
                        || nl == DungeonDirector.Lesson.Potions || nl == DungeonDirector.Lesson.Ultimate) && td.TutorialFoesAlive == 0) tProblems.Add("no foes for " + nl);
                    if (nl == DungeonDirector.Lesson.Loot && td.TutorialChest == null) tProblems.Add("no chest");
                    if (nl == DungeonDirector.Lesson.Potions && tme.GetComponent<Flasks>().Count(Flasks.Kind.Health) < 2) tProblems.Add("no potions");
                    if (nl == DungeonDirector.Lesson.Ultimate && !tme.GetComponent<Ultimates>().Ready) tProblems.Add("ultimate not charged");
                }
                bool tGuardian = tIn && td.TutStep.Value == (byte)DungeonDirector.Lesson.Guardian;
                if (tGuardian)
                {
                    var br = tl.BossRoom;
                    tmotor.Teleport(br.Center + Vector3.back * 8f + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                    yield return new WaitForSeconds(1f);
                    td.ServerDebugMeetLesson();
                    for (float t = 0f; t < DungeonDirector.TutorialEndDelay + 6f && !DungeonDirector.InLobby; t += 0.2f) yield return new WaitForSeconds(0.2f);
                }
                yield return new WaitForSeconds(1f);
                Log("proving path", "on the path " + tIn + ", other foes at the start " + tOthers + ", guardian " + (tBossName != null ? tBossName + " (no loot " + tNoLoot + ")" : "none")
                    + ", gates shut " + tGatesShut + ", taken x" + tScale.ToString("F2") + ", reached the guardian " + tGuardian + ", back at camp " + DungeonDirector.InLobby
                    + ", damage scale after x" + Health.FloorPlayerDamageScale.ToString("F2") + (tProblems.Count > 0 ? "; " + string.Join("; ", tProblems) : ""),
                    tIn && tOthers == 0 && tBossName != null && tNoLoot && tGatesShut && Mathf.Abs(tScale - DungeonDirector.TutorialTaken) < 0.01f && tGuardian
                    && DungeonDirector.InLobby && Mathf.Approximately(Health.FloorPlayerDamageScale, 1f) && tProblems.Count == 0);
            }

            yield return new WaitForSeconds(2f);
            Log("final phase", DungeonDirector.Instance != null ? DungeonDirector.Instance.Phase.Value.ToString() : "no director", true);
            Debug.Log("[Smoke] done");
            Application.Quit(0);
        }

        public void Screenshots(string dir, NetworkLauncher launcher) => StartCoroutine(ShotSequence(dir, launcher));

        public void TalkShots(string dir, NetworkLauncher launcher) => StartCoroutine(TalkShotSequence(dir, launcher));

        public void IxShots(string dir, NetworkLauncher launcher) => StartCoroutine(IxShotSequence(dir, launcher));

        private IEnumerator IxShotSequence(string dir, NetworkLauncher launcher)
        {
            Progression.Cosmetics.TestMode = true;
            DungeonDirector.TestMode = true;
            UI.Journal.TestMode = true;
            Progression.Deeds.TestMode = true;
            System.IO.Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(2f);
            launcher.StartHost();
            yield return new WaitForSeconds(3f);
            var local = NetworkPlayer.Local;
            if (local == null) { Application.Quit(1); yield break; }
            local.GetComponent<UI.CharacterSelect>().Close();
            var dc = DungeonDirector.Instance;
            dc.ServerDebugStartFloor(1);
            yield return new WaitForSeconds(5f);
            var motor = local.GetComponent<FirstPersonMotor>();
            motor.enabled = false;
            var hp = local.GetComponent<Health>();
            hp.IncomingModifiers.Add((d, f) => 0f);

            {
                DungeonLayout.ForceFeatures = new[] { RoomFeature.Ruin, RoomFeature.Rampart, RoomFeature.Belfry, RoomFeature.Mezzanine, RoomFeature.Undercroft };
                dc.ServerDebugStartFloor(2);
                yield return new WaitForSeconds(5f);
                DungeonLayout.ForceFeatures = null;
                foreach (var e in EnemyBrain.All.ToArray()) if (e != null && !e.IsDead && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                void VStand(Vector3 at, Vector3 look, float pitch)
                {
                    var f = look - at; f.y = 0f;
                    motor.Teleport(at, Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : Vector3.forward));
                    motor.SetPitch(pitch);
                }
                var vl = DungeonDirector.Layout;
                var bel = vl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Belfry);
                if (bel != null)
                {
                    var bc = bel.Center;
                    var corner = bc + new Vector3(bel.Size.x * 0.42f, 0.1f, -bel.Size.y * 0.42f);
                    VStand(corner, bc, -22f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "vx_1_belfry_floor"); yield return SamplePerf("vx_1_belfry_floor");
                    VStand(corner + new Vector3(-bel.Size.x * 0.84f, 0f, bel.Size.y * 0.84f), bc, -22f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "vx_2_belfry_floor_other");
                    if (bel.FeatureSpots.Count > 0)
                    {
                        var loft = bel.FeatureSpots[0];
                        var toC = bc - loft; toC.y = 0f;
                        VStand(loft + toC.normalized * 1.2f + Vector3.up * 0.1f, bc, 28f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "vx_3_belfry_loft_down");
                    }
                }
                var mz = vl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Mezzanine);
                if (mz != null && mz.Decks.Count > 0)
                {
                    var (dr, top) = mz.Decks[0];
                    var deckC = new Vector3(dr.center.x, top, dr.center.y);
                    var away = mz.Center - new Vector3(dr.center.x, 0f, dr.center.y); away.y = 0f; away.Normalize();
                    var floorAt = mz.Center + away * (Mathf.Min(mz.Size.x, mz.Size.y) * 0.4f) + Vector3.up * 0.1f;
                    VStand(floorAt, new Vector3(dr.center.x, 0f, dr.center.y), -10f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "vx_4_mezzanine"); yield return SamplePerf("vx_4_mezzanine");
                    VStand(new Vector3(dr.center.x, 0.1f, dr.center.y) + away * 1.5f, mz.Center, 0f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "vx_5_mezzanine_under");

                    var camAt = mz.Center + away * 2f + Vector3.up * 0.1f;
                    var jumper = dc.ServerDebugSpawn("skeleton", deckC + away * (dr.width < dr.height ? dr.width : dr.height) * 0.3f, false);
                    VStand(camAt + away * 6f, jumper != null ? jumper.transform.position : deckC, -8f);
                    yield return new WaitForSeconds(0.6f);
                    if (jumper != null)
                    {
                        jumper.ServerDebugLeap(UnityEngine.AI.NavMesh.SamplePosition(camAt, out var lh, 3f, UnityEngine.AI.NavMesh.AllAreas) ? lh.position : camAt);
                        yield return new WaitForSeconds(EnemyBrain.LeapCrouch + EnemyBrain.LeapFlight * 0.45f);
                        yield return Shot(dir, "vx_6_leap");
                        yield return new WaitForSeconds(1f);
                        jumper.GetComponent<Health>().ServerDamage(1e6f, jumper.transform.position);
                    }
                    VStand(deckC + Vector3.up * 0.1f - away * 1f + new Vector3(away.z, 0f, -away.x) * 3f, mz.Center, 18f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "vx_7_mezzanine_top");
                }
                var uc = vl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Undercroft);
                if (uc != null)
                {
                    VStand(uc.Center + new Vector3(uc.Size.x * 0.44f, 0.1f, uc.Size.y * 0.44f), uc.Center, 20f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "vx_8_undercroft"); yield return SamplePerf("vx_8_undercroft");
                    VStand(uc.Center + new Vector3(uc.Size.x * 0.25f, -DungeonLayout.UndercroftDepth + 0.1f, -uc.Size.y * 0.3f), uc.Center, -12f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "vx_9_undercroft_pit");
                }
                foreach (var (feat, shot) in new[] { (RoomFeature.Ruin, "vx_11_ruin"), (RoomFeature.Rampart, "vx_12_rampart") })
                {
                    var fr = vl.Rooms.FirstOrDefault(r => r.Feature == feat);
                    if (fr == null) continue;
                    VStand(fr.Center + new Vector3(fr.Size.x * 0.42f, 0.1f, -fr.Size.y * 0.42f), fr.Center, 6f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, shot);
                    yield return SamplePerf(shot);
                    VStand(fr.Center + new Vector3(-fr.Size.x * 0.42f, 0.1f, fr.Size.y * 0.42f), fr.Center, 6f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, shot + "_b");
                }
                var pr = vl.Rooms.FirstOrDefault(r => r.Feature != RoomFeature.Mezzanine && r.Feature != RoomFeature.Belfry && r.Feature != RoomFeature.Undercroft && r.Decks.Count > 0);
                if (pr != null)
                {
                    var (pdr, ptop) = pr.Decks[0];
                    var toward = pr.Center - new Vector3(pdr.center.x, 0f, pdr.center.y); toward.y = 0f; toward.Normalize();
                    VStand(new Vector3(pdr.center.x, 0.1f, pdr.center.y) + toward * 9f, new Vector3(pdr.center.x, 0f, pdr.center.y), -10f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "vx_10_perch");
                }
                dc.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(5f);
            }
            var layout = DungeonDirector.Layout;
            var room = layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Combat && r.Feature == RoomFeature.None)
                ?? layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Combat && (r.Feature == RoomFeature.GreatHall || r.Feature == RoomFeature.Crypt || r.Feature == RoomFeature.Library || r.Feature == RoomFeature.Lightless || r.Feature == RoomFeature.Ritual))
                ?? layout.Rooms.First(r => r.Kind == RoomKind.Combat);
            var c = room.Center;
            Vector3 On(float x, float z) => UnityEngine.AI.NavMesh.SamplePosition(c + new Vector3(x, 0f, z), out var h, 3f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : c + new Vector3(x, 0f, z);
            void ClearFoes() { foreach (var e in EnemyBrain.All.ToArray()) if (e != null && !e.IsDead && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position); }
            void Stand(Vector3 at, Vector3 look, float pitch)
            {
                var f = look - at; f.y = 0f;
                motor.Teleport(at + Vector3.up * 0.1f, Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : Vector3.forward));
                motor.SetPitch(pitch);
            }
            ClearFoes();
            var eye = On(0f, -6f);
            Stand(eye, c, 14f);
            yield return new WaitForSeconds(1f);

            var j1 = dc.ServerDebugBreakable(Breakable.Kind.OilJar, On(-1.6f, 1f));
            var j2 = dc.ServerDebugBreakable(Breakable.Kind.OilJar, On(0.6f, 1.6f));
            var bowl = dc.ServerDebugBreakable(Breakable.Kind.FireBowl, On(2.8f, 1f));
            yield return new WaitForSeconds(0.6f);
            yield return Shot(dir, "ix_1_oil_props");
            j1.Health.ServerDamage(10f, eye, local.NetworkObjectId);
            j2.Health.ServerDamage(10f, eye, local.NetworkObjectId);
            yield return new WaitForSeconds(0.8f);
            yield return Shot(dir, "ix_2_oil_spilled");
            var foe = dc.ServerDebugSpawn("skeleton", On(-1f, 1.4f), false);
            if (foe != null) foe.ServerStun(20f);
            bowl.Health.ServerDamage(50f, On(4f, 0f), local.NetworkObjectId);
            yield return new WaitForSeconds(1.2f);
            yield return Shot(dir, "ix_3_oil_burning");
            yield return new WaitForSeconds(2.5f);
            yield return Shot(dir, "ix_3b_oil_burning_later");
            ClearFoes();
            foreach (var s in OilSlick.All.ToArray()) if (s != null && s.IsSpawned) s.NetworkObject.Despawn();
            yield return new WaitForSeconds(0.5f);

            var pAt = On(0f, 3f);
            var pillar = dc.ServerDebugBreakable(Breakable.Kind.CrackedPillar, pAt);
            var p2 = dc.ServerDebugSpawn("skeleton", pAt + (pAt - eye).normalized * 2.6f, false);
            if (p2 != null) p2.ServerStun(20f);
            Stand(On(-4f, -3f), pAt + Vector3.up * 2f, 4f);
            yield return new WaitForSeconds(0.8f);
            yield return Shot(dir, "ix_4_pillar");
            pillar.Health.ServerDamage(1e4f, eye + Vector3.up, local.NetworkObjectId);
            yield return new WaitForSeconds(0.3f);
            yield return Shot(dir, "ix_5_pillar_warning");
            yield return new WaitForSeconds(1.2f);
            yield return Shot(dir, "ix_6_pillar_fallen");
            ClearFoes();

            var hang = On(3f, -2f);
            var wall = c + new Vector3(room.Size.x / 2f - 1f, 0f, -2f);
            var ch = dc.ServerDebugChandelier(wall, hang);
            var under = dc.ServerDebugSpawn("skeleton", hang, false);
            if (under != null) under.ServerStun(20f);
            Stand(On(-3f, -7f), hang + Vector3.up * 3f, -12f);
            yield return new WaitForSeconds(1f);
            yield return Shot(dir, "ix_7_chandelier");
            Stand(On(2f, -7f), wall, 0f);
            yield return new WaitForSeconds(0.4f);
            yield return Shot(dir, "ix_7b_chandelier_cleat");
            Stand(On(-3f, -7f), hang, 12f);
            ch.ServerDebugDrop(local.NetworkObjectId);
            yield return new WaitForSeconds(0.35f);
            yield return Shot(dir, "ix_8a_chandelier_falling");
            yield return new WaitForSeconds(1f);
            yield return Shot(dir, "ix_8_chandelier_fallen");
            ClearFoes();

            var vc = On(-4f, 4f);
            var vigil = dc.ServerDebugVigil(vc);
            Stand(vc + new Vector3(0f, 0f, -6.5f), vc, 12f);
            yield return new WaitForSeconds(0.5f);
            var prog = local.GetComponent<PlayerProgress>();
            for (int i = 0; i < 3; i++) vigil[i].ServerLight(prog);
            yield return new WaitForSeconds(0.6f);
            yield return Shot(dir, "ix_9_vigil_three_lit");
            vigil[3].ServerLight(prog);
            yield return new WaitForSeconds(0.8f);
            yield return Shot(dir, "ix_10_vigil_kept");

            var cageAt = On(3f, 5f);
            var standAt = On(3f, 0.5f);
            var cage = dc.ServerDebugPrisoner(cageAt, Quaternion.LookRotation(standAt - cageAt));
            Stand(standAt, cageAt + Vector3.up * 1f, 8f);
            yield return new WaitForSeconds(1.2f);
            yield return Shot(dir, "ix_11_prisoner_caged");
            cage.ServerOpen(true);
            var near = dc.ServerDebugSpawn("skeleton", On(0f, 2.5f), false);
            if (near != null) { near.ServerStun(20f); near.GetComponent<Health>().ServerSetMax(3000f, refill: true); }
            yield return new WaitForSeconds(2.5f);
            Stand(On(5.5f, -1.5f), cage.transform.position + Vector3.up, 6f);
            yield return new WaitForSeconds(0.3f);
            yield return Shot(dir, "ix_12_prisoner_freed");

            var room2 = layout.Rooms.FirstOrDefault(r => r != room && r.Kind == RoomKind.Side && r.Feature == RoomFeature.None && r.Holes.Count == 0)
                ?? layout.Rooms.FirstOrDefault(r => r != room && r.Kind == RoomKind.Side && r.Feature == RoomFeature.None)
                ?? layout.Rooms.FirstOrDefault(r => r != room && r.Kind == RoomKind.Side)
                ?? layout.Rooms.FirstOrDefault(r => r != room && r.Kind == RoomKind.Combat);
            Debug.Log("[IxShots] puzzle room " + (room2 != null ? room2.Kind + " " + room2.Feature + " " + room2.Size : "none"));
            if (room2 != null)
            {
                var c2 = room2.Center;
                Vector3 On2(float x, float z) => UnityEngine.AI.NavMesh.SamplePosition(c2 + new Vector3(x, 0f, z), out var h, 3f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : c2 + new Vector3(x, 0f, z);
                foreach (var e in EnemyBrain.All.ToArray()) if (e != null && !e.IsDead && !(e is BossBrain) && Vector3.Distance(e.transform.position, c2) < 16f) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                var pw = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Watchers, c2, c2 + new Vector3(0f, 0f, 5.5f));
                Stand(On2(0f, -6.5f), c2 + Vector3.up * 0.5f, 18f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "ix_13_watchers");
                var sts = PuzzleStatue.All.Where(s => s != null && s.Group.Value == pw.RoomId.Value).ToList();
                for (int k = 0; k < sts.Count - 1; k++) for (int t = 0; t < 4 && !sts[k].Watching; t++) sts[k].ServerTurn(true);
                yield return new WaitForSeconds(0.9f);
                yield return Shot(dir, "ix_14_watchers_three");
                if (sts.Count > 0) { var last = sts[sts.Count - 1]; Stand(On2(-2.5f, -1.5f), last.transform.position + Vector3.up * 1.6f, -6f); }
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "ix_14b_watcher_close");
                if (sts.Count > 0) for (int t = 0; t < 4 && !sts[sts.Count - 1].Watching; t++) sts[sts.Count - 1].ServerTurn(true);
                Stand(On2(0f, -1.5f), c2 + new Vector3(0f, 0.6f, 5.5f), 10f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "ix_15_watchers_open");
                foreach (var s in sts) if (s != null && s.IsSpawned) s.NetworkObject.Despawn();
                foreach (var cst in FindObjectsByType<Chest>(FindObjectsSortMode.None)) if (cst != null && cst.IsSpawned && Vector3.Distance(cst.transform.position, c2) < 9f) cst.NetworkObject.Despawn();
                if (pw.IsSpawned) pw.NetworkObject.Despawn();
                var pcm = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Chimes, c2, c2 + new Vector3(0f, 0f, 5.5f));
                Stand(On2(0f, -6.5f), c2 + Vector3.up * 0.5f, 22f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "ix_16_chimes");
                pcm.ServerReplay(0.0);
                yield return new WaitForSeconds(PuzzleRoom.Lead + 0.12f);
                yield return Shot(dir, "ix_17_chimes_first_note");
                for (int k = 0; k < pcm.Length.Value; k++) pcm.ServerStep(pcm.NoteAt(k));
                Stand(On2(0f, -1f), c2 + new Vector3(0f, 0.6f, 5.5f), 10f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "ix_18_chimes_open");

                foreach (var cst in FindObjectsByType<Chest>(FindObjectsSortMode.None)) if (cst != null && cst.IsSpawned && Vector3.Distance(cst.transform.position, c2) < 9f) cst.NetworkObject.Despawn();
                if (pcm.IsSpawned) pcm.NetworkObject.Despawn();

                foreach (var hh in FindObjectsByType<Health>(FindObjectsSortMode.None)) if (hh != null && hh.Team == Team.Allies && hh.NetworkObject != null && hh.NetworkObject.IsSpawned) hh.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.3f);
                var pmr = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Mirrors, c2, c2 + new Vector3(0f, 0f, 5.5f));
                Stand(On2(0f, -6.8f), c2 + Vector3.up * 0.6f, 14f);
                yield return new WaitForSeconds(1f);
                yield return Shot(dir, "ix_19_mirrors_dark");
                var mrs = PuzzleMirror.All.Where(m => m != null && m.Group.Value == pmr.RoomId.Value).ToList();
                if (mrs.Count > 0 && mrs[0].State.Value != mrs[0].SolutionState) mrs[0].ServerTurn(true);
                Stand(On2(-4.5f, -4.5f), c2 + Vector3.up * 0.8f, 10f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "ix_20_mirrors_turning");
                foreach (var m in mrs) if (m.State.Value != m.SolutionState) m.ServerTurn(true);
                Stand(On2(0f, -6.8f), c2 + Vector3.up * 0.6f, 14f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "ix_21_mirrors_lit");

                foreach (var cst in FindObjectsByType<Chest>(FindObjectsSortMode.None)) if (cst != null && cst.IsSpawned && Vector3.Distance(cst.transform.position, c2) < 9f) cst.NetworkObject.Despawn();
                foreach (var m in mrs) if (m != null && m.IsSpawned) m.NetworkObject.Despawn();
                if (pmr.IsSpawned) pmr.NetworkObject.Despawn();
                yield return new WaitForSeconds(0.3f);
                var psc = dc.ServerDebugPuzzle(PuzzleRoom.Kind.Scales, c2, c2 + new Vector3(0f, 0f, 5.5f));
                Stand(On2(0f, -6.8f), c2 + Vector3.up * 1.2f, 12f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "ix_22_scales");
                var urns = Carryable.All.OfType<ScaleWeight>().Where(u => u != null && u.Group.Value == psc.RoomId.Value).ToList();
                var pick = ScaleAnswer(urns, psc.Target.Value);
                if (pick.Count > 0) { var wrong = urns.FirstOrDefault(u => !pick.Contains(u)); if (wrong != null) wrong.ServerDrop(psc.LoadPan); }
                Stand(On2(3.2f, -3.8f), psc.LoadPan + Vector3.up * 0.9f, 10f);
                yield return new WaitForSeconds(1.4f);
                yield return Shot(dir, "ix_23_scales_tipped");
                foreach (var u in urns) if (!pick.Contains(u)) u.ServerDrop(c2 + new Vector3(-3f, 0f, -3f));
                foreach (var u in pick) u.ServerDrop(psc.LoadPan);
                Stand(On2(0f, -6.8f), c2 + Vector3.up * 1.2f, 12f);
                yield return new WaitForSeconds(2.2f);
                yield return Shot(dir, "ix_24_scales_level");
            }

            {
                ClearFoes();
                local.GetComponent<PlayerDebuffs>().ServerCleanse();
                int cpShots = 0;
                var cpKinds = new System.Collections.Generic.HashSet<World.Centrepieces.Kind>();
                foreach (var cr in layout.Rooms)
                {
                    var kind = World.Centrepieces.Of(cr);
                    if (kind == World.Centrepieces.Kind.None || cpShots >= 5 || !cpKinds.Add(kind)) continue;
                    var cc = cr.Center;
                    var from = UnityEngine.AI.NavMesh.SamplePosition(cc + new Vector3(cr.Size.x * 0.32f, 0f, -cr.Size.y * 0.32f), out var fh, 3f, UnityEngine.AI.NavMesh.AllAreas) ? fh.position : cc + new Vector3(4f, 0f, -4f);
                    Stand(from, cc + Vector3.up, 6f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "ix_25_centre_" + kind + "_" + cpShots);
                    var nearFrom = cc + (from - cc).normalized * (World.Centrepieces.Radius(kind) + 4f);
                    if (UnityEngine.AI.NavMesh.SamplePosition(nearFrom, out var nh, 2f, UnityEngine.AI.NavMesh.AllAreas)) nearFrom = nh.position;
                    Stand(nearFrom, cc + Vector3.up, 4f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "ix_25_centre_" + kind + "_" + cpShots + "_near");
                    if (kind == World.Centrepieces.Kind.Hearth)
                    {
                        var hb = World.HearthBrazier.All.FirstOrDefault(h => h != null && Vector3.Distance(h.transform.position, cc) < 2f);
                        if (hb != null) { hb.ServerLight(); yield return new WaitForSeconds(1.2f); yield return Shot(dir, "ix_25_centre_Hearth_lit"); }
                    }
                    cpShots++;
                }
                Debug.Log("[IxShots] centrepieces shot " + cpShots);

                {
                    var er = layout.Rooms.FirstOrDefault(r2 => r2 != room && DungeonDirector.QuietForRemains(layout, r2, World.RoomKind.Side))
                        ?? layout.Rooms.FirstOrDefault(r2 => r2 != room && DungeonDirector.QuietForRemains(layout, r2, World.RoomKind.Combat));
                    var rem = er != null ? dc.ServerPlaceRemains(er, new System.Random(7), 1) : null;
                    Debug.Log("[IxShots] expedition remains: " + (rem != null ? "in " + er.Kind + " " + er.Feature : "no quiet room on this floor"));
                    if (rem != null)
                    {
                        yield return new WaitForSeconds(0.6f);
                        var rp = rem.transform.position; var rf = rem.transform.forward;
                        Stand(rp + rf * 3.4f + rem.transform.right * 0.9f, rp + Vector3.up * 0.4f, 3f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "ix_33_expedition_remains");
                        Stand(rp + rf * 1.7f, rp + Vector3.up * 0.3f, 1.5f);
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "ix_33b_expedition_close");
                        rem.NetworkObject.Despawn();
                    }
                }

                {
                    var fx = Art.PlayerStatusFx.DebugForce;
                    var body = local.transform;
                    var startRoom = layout.Rooms.FirstOrDefault(r2 => r2.Kind == World.RoomKind.Start) ?? room;
                    var sc = startRoom.Center;
                    var standAura = UnityEngine.AI.NavMesh.SamplePosition(sc, out var sh, 3f, UnityEngine.AI.NavMesh.AllAreas) ? sh.position : sc;
                    Stand(standAura, standAura + Vector3.right * 6f + Vector3.up * 1.2f, 2f);
                    fx.Clear(); fx.Add("blessed");
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "ix_34a_blessed_own_view");
                    NetworkPlayer.DebugShowSelf = true;
                    var auraCamGo = new GameObject("IxAuraCam");
                    var auraCam = auraCamGo.AddComponent<Camera>();
                    if (local.Camera != null) auraCam.CopyFrom(local.Camera);
                    auraCam.depth = 100f; auraCam.nearClipPlane = 0.05f; auraCam.fieldOfView = 55f;
                    var auraData = auraCamGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                    auraData.renderPostProcessing = true;
                    auraCam.transform.position = body.position + body.forward * 3.2f + body.right * 0.6f + Vector3.up * 1.75f;
                    auraCam.transform.LookAt(body.position + Vector3.up * 1.05f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "ix_34b_blessed_body");
                    fx.Clear(); fx.Add("inspired"); fx.Add("zeal"); fx.Add("shield");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "ix_34c_inspired_zeal_body");
                    fx.Clear(); fx.Add("dazed"); fx.Add("silenced"); fx.Add("poison");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "ix_34d_dazed_silenced_poison_body");
                    fx.Clear(); fx.Add("hexed"); fx.Add("mania"); fx.Add("martyr");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "ix_34e_hexed_mania_martyr_body");
                    fx.Clear();
                    NetworkPlayer.DebugShowSelf = false;
                    Destroy(auraCamGo);
                    Debug.Log("[IxShots] status auras shot");
                }
                var foeAt = On(0f, 3.5f);
                var ixStandAt = On(0f, -0.5f);
                foreach (var kind in new[] { "magus", "lamprey", "hag", "ringer" })
                {
                    var ixFoe = dc.ServerDebugSpawn(kind, foeAt, false);
                    if (ixFoe == null) continue;
                    yield return new WaitForSeconds(0.5f);
                    ixFoe.ServerStun(30f);
                    var look = ixFoe.transform.position + ixFoe.transform.forward * 3f;
                    Stand(look, ixFoe.transform.position + Vector3.up * 1.2f, 4f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "ix_26_foe_" + kind);
                    ixFoe.GetComponent<Health>().ServerDamage(1e6f, ixFoe.transform.position);
                    yield return new WaitForSeconds(0.3f);
                }
                var pdeb = local.GetComponent<PlayerDebuffs>();
                Stand(ixStandAt, foeAt, 2f);
                var mg = dc.ServerDebugSpawn("magus", On(0f, 8f), false) as RimeMagusBrain;
                if (mg != null)
                {
                    mg.ServerDebugStorm(hp, 0.3f);
                    yield return new WaitForSeconds(1.6f);
                    yield return Shot(dir, "ix_27_blizzard");
                    mg.GetComponent<Health>().ServerDamage(1e6f, mg.transform.position);
                }
                pdeb.ServerCleanse(); pdeb.ServerResetGrace();
                pdeb.ServerBlind(5f);
                yield return new WaitForSeconds(0.9f);
                yield return Shot(dir, "ix_28_blinded");
                pdeb.ServerCleanse();
                yield return new WaitForSeconds(0.4f);
                var hag = dc.ServerDebugSpawn("hag", On(0f, 8f), false) as WitheringHagBrain;
                if (hag != null)
                {
                    yield return new WaitForSeconds(0.4f);
                    hag.ServerDebugGaze(local.transform.position, 2.5f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "ix_29_evil_eye");
                    yield return new WaitForSeconds(1.6f);
                    yield return Shot(dir, "ix_30_cursed");
                    hag.GetComponent<Health>().ServerDamage(1e6f, hag.transform.position);
                }
                pdeb.ServerCleanse();
                var rg = dc.ServerDebugSpawn("ringer", On(0f, 6f), false) as BellringerBrain;
                if (rg != null)
                {
                    yield return new WaitForSeconds(0.4f);
                    rg.ServerDebugToll(0.8f);
                    yield return new WaitForSeconds(1.15f);
                    yield return Shot(dir, "ix_31_toll");
                    rg.GetComponent<Health>().ServerDamage(1e6f, rg.transform.position);
                }
                pdeb.ServerCleanse();
                var sk = dc.ServerDebugSpawn("skeleton", On(0f, 1.8f), false);
                if (sk != null)
                {
                    yield return new WaitForSeconds(0.5f);
                    bool began = false;
                    for (int tries = 0; tries < 5 && !began; tries++) { began = sk.ServerDebugSwing(); if (!began) yield return new WaitForSeconds(0.2f); }
                    for (float t = 0f; t < 3f && !sk.Recovering; t += 0.05f) yield return new WaitForSeconds(0.05f);
                    yield return new WaitForSeconds(0.25f);
                    Stand(sk.transform.position + sk.transform.forward * 2.6f, sk.transform.position + Vector3.up, 2f);
                    yield return null;
                    yield return Shot(dir, "ix_32_recover_slump");
                    sk.GetComponent<Health>().ServerDamage(1e6f, sk.transform.position);
                }
            }
            Debug.Log("[IxShots] room " + room.Feature + " " + room.Size + ", delver " + (cage != null ? cage.Now.Value + " at " + Vector3.Distance(cage.transform.position, cageAt).ToString("F1") + " m from the cage" : "gone"));
            Debug.Log("[IxShots] done");
            yield return new WaitForSeconds(0.5f);
            Application.Quit(0);
        }

        private IEnumerator TalkShotSequence(string dir, NetworkLauncher launcher)
        {
            Progression.Cosmetics.TestMode = true;
            DungeonDirector.TestMode = true;
            UI.Journal.TestMode = true;
            Progression.Deeds.TestMode = true;
            World.FolkRounds.StayHome = true;
            System.IO.Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(2f);
            launcher.StartHost();
            yield return new WaitForSeconds(3f);
            var local = NetworkPlayer.Local;
            if (local == null) { Application.Quit(1); yield break; }
            local.GetComponent<UI.CharacterSelect>().Close();
            yield return new WaitForSeconds(2.5f);
            var motor = local.GetComponent<FirstPersonMotor>();
            motor.enabled = false;
            var dc = DungeonDirector.Instance;
            dc.ServerDebugClearQuests();
            local.GetComponent<PlayerProgress>().ServerAddGold(300);
            int n = 0;
            foreach (var who in new[] { FolkId.Hobb, FolkId.Marta, FolkId.Corwin, FolkId.Silas, FolkId.Ysolde, FolkId.Aldric, FolkId.Vey, FolkId.Brann })
            {
                var fig = Art.FolkIdle.Of(who);
                var feet = World.FolkPlaces.Now(who);
                var face = fig != null ? fig.transform.forward : Vector3.forward; face.y = 0f;
                if (face.sqrMagnitude < 0.01f) face = Vector3.forward;
                var stand = feet + face.normalized * (who == FolkId.Corwin ? 3f : who == FolkId.Marta ? 1.9f : 2f);
                stand.y = feet.y + 0.1f;
                if (who == FolkId.Corwin) stand = Lobby.CarriageAt + new Vector3(2.4f, 0.1f, 3.6f);
                var chest = fig != null ? Vector3.Lerp(fig.transform.position, fig.HeadTop, 0.65f) : feet + Vector3.up * 1.3f;
                motor.Teleport(stand, Quaternion.LookRotation(Vector3.ProjectOnPlane(chest - stand, Vector3.up)));
                yield return new WaitForSeconds(0.6f);
                if (n == 0) yield return Shot(dir, "talk_0_prompt_" + who);
                Debug.Log("[TalkShots] " + who + " aimed " + (UI.Dialogue.Aimed != null ? UI.Dialogue.Aimed.DisplayName : "nobody"));
                UI.Dialogue.DebugBegin(who);
                yield return null;
                yield return Shot(dir, "talk_" + (++n) + "_" + who + "_main");
                UI.Dialogue.DebugChoose(UI.Dialogue.DebugOptions().IndexOf("Tell me about yourself."));
                yield return null;
                yield return Shot(dir, "talk_" + n + "_" + who + "_about");
                UI.Dialogue.DebugChoose(UI.Dialogue.DebugOptions().IndexOf("Got any work?"));
                yield return null;
                yield return Shot(dir, "talk_" + n + "_" + who + "_work");
                if (n <= 3) { UI.Dialogue.DebugChoose(0); yield return new WaitForSeconds(0.3f); }
                UI.Dialogue.DebugClose();
            }

            dc.ServerDebugFavour(FolkId.Brann, DungeonDirector.SpecialFavour);
            dc.ServerDebugClearQuests();
            UI.Dialogue.DebugBegin(FolkId.Brann);
            UI.Dialogue.DebugChoose(UI.Dialogue.DebugOptions().IndexOf("Got any work?"));
            yield return null;
            yield return Shot(dir, "talk_9_special_offer");
            UI.Dialogue.DebugClose();
            dc.ServerDebugFavour(FolkId.Brann, 0);
            dc.ServerTakeQuest(FolkId.Hobb, "Shots");
            dc.ServerTakeQuest(FolkId.Marta, "Shots");
            dc.ServerTakeQuest(FolkId.Corwin, "Shots");
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "talk_10_quest_log");
            var notice = FindObjectsByType<BountyNotice>(FindObjectsSortMode.None).FirstOrDefault();
            if (notice != null)
            {
                dc.ServerDebugClearQuests();
                var at = notice.transform.position + notice.transform.forward * 1.5f + Vector3.up * 0.1f;
                motor.Teleport(at, Quaternion.LookRotation(-notice.transform.forward));
                yield return new WaitForSeconds(0.5f);
                yield return Shot(dir, "talk_11_board");
            }

            {
                var face = Lobby.MirrorFacing;
                var glassAt = Lobby.MirrorSpot + Vector3.up * 1.35f;
                var stand = Lobby.MirrorSpot + face * 2.6f + Vector3.up * 0.1f;
                motor.Teleport(stand, Quaternion.LookRotation(-face));
                yield return new WaitForSeconds(0.4f);
                local.GetComponent<Emotes>().DebugEmote(Art.Emote.Wave);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "camp_1_mirror_wave");
                local.GetComponent<Emotes>().DebugEmote(Art.Emote.Dance);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "camp_2_mirror_dance");
                var side = Lobby.MirrorSpot + face * 3.5f + Vector3.Cross(Vector3.up, face) * 3.2f + Vector3.up * 0.1f;
                motor.Teleport(side, Quaternion.LookRotation(Vector3.ProjectOnPlane(glassAt - side, Vector3.up)));
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "camp_3_mirror_angle");
                var shop = Lobby.TailorSpot + new Vector3(4.6f, 0.1f, 0.4f);
                motor.Teleport(shop, Quaternion.LookRotation(Vector3.left));
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "camp_4_tailor_shop");
                var ald = Lobby.AldricSpot + new Vector3(-2.6f, 0.1f, 0.6f);
                motor.Teleport(ald, Quaternion.LookRotation(Vector3.ProjectOnPlane(Lobby.AldricSpot - ald, Vector3.up)));
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "camp_5_aldric");
                var gong = Lobby.GongSpot + new Vector3(-4.5f, 0.1f, 0.8f);
                motor.Teleport(gong, Quaternion.LookRotation(Vector3.right));
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "camp_6_gong");
                World.FolkRounds.StayHome = false;
                World.FolkRounds.DebugArrive(FolkId.Silas);
                var ms = Lobby.MerchantSpot + new Vector3(3.6f, 0.1f, 0f);
                motor.Teleport(ms, Quaternion.LookRotation(Vector3.left));
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "camp_7_silas_away_wares");
                World.FolkRounds.DebugShift = 0;
                World.FolkRounds.StayHome = true;
                yield return new WaitForSeconds(0.6f);

                foreach (var (from, look, tag) in new[]
                {
                    (Lobby.MerchantSpot + new Vector3(4.2f, 0.1f, 2.6f), Lobby.MerchantSpot + new Vector3(0.2f, 1.3f, 0f), "stall_1_silas"),
                    (Lobby.AnvilSpot + new Vector3(4.6f, 0.1f, -1.8f), Lobby.AnvilSpot + new Vector3(0f, 1.3f, 0.2f), "stall_2_hobb"),
                    (Lobby.AnvilSpot + new Vector3(1.2f, 0.1f, -3.6f), Lobby.AnvilSpot + new Vector3(-3.5f, 1.3f, -2.2f), "stall_3_forge"),
                    (Lobby.YardSpot + new Vector3(3.4f, 0.1f, 1.2f), Lobby.YardSpot + new Vector3(-0.5f, 1.3f, 0.6f), "stall_4_brann"),
                    (Lobby.RunewrightSpot + new Vector3(-1.4f, 0.1f, 1.9f), Lobby.RunewrightSpot + new Vector3(0.9f, 1.0f, 0.6f), "stall_5_ysolde"),
                })
                {
                    var flat = look - from; float pitch = -Mathf.Atan2(flat.y - 1.5f, new Vector2(flat.x, flat.z).magnitude) * Mathf.Rad2Deg; flat.y = 0f;
                    motor.Teleport(from, Quaternion.LookRotation(flat));
                    motor.SetPitch(pitch);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, tag);
                }
                motor.SetPitch(0f);

                local.PetKind.Value = (byte)Player.PetCompanion.Kind.Kitten;
                var seats = Lobby.LogSeats();
                motor.Teleport(seats[0].at, Quaternion.LookRotation(seats[0].face));
                motor.PinTo(seats[0].at);
                local.GetComponent<Emotes>().SitDown();
                yield return new WaitForSeconds(3f);
                var rightOfSeat = Vector3.Cross(Vector3.up, seats[0].face);
                foreach (var (dirSide, tag) in new[] { (rightOfSeat, "camp_8_pet_sit_right"), (-rightOfSeat, "camp_9_pet_sit_left") })
                {
                    motor.Teleport(seats[0].at, Quaternion.LookRotation(dirSide * 0.8f + seats[0].face * 0.6f));
                    motor.SetPitch(38f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, tag);
                }

                yield return new WaitForSeconds(Player.PetCompanion.SleepAfter);
                motor.Teleport(seats[0].at, Quaternion.LookRotation(rightOfSeat * 0.8f + seats[0].face * 0.6f));
                motor.SetPitch(38f);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "camp_9b_pet_asleep");
                var petGo = GameObject.Find("Pet_Kitten");
                Debug.Log("[TalkShots] pet sit: owner emote " + (local.Rig != null ? local.Rig.EmoteNow.ToString() : "?") + ", pet " + (petGo != null ? (petGo.transform.position - local.transform.position).ToString("F2") : "missing"));

                motor.Unpin(seats[0].at);
                local.GetComponent<Emotes>().StandUp();
                var openSpot = seats[0].at - seats[0].face * 3.5f;
                foreach (var (kind, tag) in new[] { (Player.PetCompanion.Kind.Salamander, "camp_9c_pet_salamander"), (Player.PetCompanion.Kind.MimicPup, "camp_9d_pet_mimicpup") })
                {
                    local.PetKind.Value = (byte)kind;
                    motor.Teleport(openSpot, Quaternion.LookRotation(-seats[0].face));
                    yield return new WaitForSeconds(3f);
                    var pc = local.GetComponent<Player.PetCompanion>();
                    if (pc != null && pc.BodyAt.HasValue)
                    {
                        var petAt = pc.BodyAt.Value;
                        var back = local.transform.position - petAt; back.y = 0f;
                        back = back.sqrMagnitude > 0.01f ? back.normalized : -seats[0].face;
                        motor.Teleport(petAt + back * 1.5f, Quaternion.LookRotation(-back));
                        motor.SetPitch(40f);
                    }
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, tag);
                    motor.SetPitch(0f);
                }
                local.PetKind.Value = (byte)Player.PetCompanion.Kind.Kitten;
                motor.PinTo(seats[0].at);
                motor.SetPitch(0f);
                motor.Unpin(seats[0].at);
                local.GetComponent<Emotes>().StandUp();
            }

            dc.CampKeeps.Value = 0xFFFFFFFFu;
            yield return new WaitForSeconds(0.5f);
            foreach (var (name, offset) in new[] { ("GravewardenShield", new Vector3(0f, -6.5f, -9f)), ("CoachLamp", new Vector3(1.5f, -1.2f, -5f)), ("LichCrown", new Vector3(-3f, 0.2f, -1f)),
                ("KingsCrown", new Vector3(-3.5f, -1.2f, 0f)), ("CardinalMitre", new Vector3(3f, -1f, 0f)), ("WardenJaw", new Vector3(3.5f, -0.5f, 0f)),
                ("FathersHammer", new Vector3(2.4f, -0.4f, 0f)), ("Strongbox", new Vector3(2f, 1.2f, -0.5f)), ("DeepcellarCask", new Vector3(2.2f, 0.2f, 0f)), ("DeepSilk", new Vector3(2.4f, 0.6f, -0.5f)),
                ("SaintsBones", new Vector3(-2.6f, 1f, 0f)), ("SquadStandard", new Vector3(4f, 0.6f, 1f)), ("RuneShards", new Vector3(0f, -1.5f, -4f)) })
            {
                var piece = GameObject.Find(name);
                if (piece == null) { Debug.Log("[TalkShots] memory piece missing: " + name); continue; }
                var at = piece.transform.position;
                var eye = at + offset;
                eye.y = Mathf.Max(0.1f, UnityEngine.AI.NavMesh.SamplePosition(eye, out var eh, 3f, UnityEngine.AI.NavMesh.AllAreas) ? eh.position.y : 0.1f);
                eye.y = Lobby.Origin.y + 0.1f;
                var flat = at - eye; flat.y = 0f;
                motor.Teleport(eye, Quaternion.LookRotation(flat.sqrMagnitude > 0.01f ? flat : Vector3.forward));
                float pitch = -Mathf.Atan2(at.y - (eye.y + 1.6f), flat.magnitude) * Mathf.Rad2Deg;
                motor.SetPitch(Mathf.Clamp(pitch, -60f, 60f));
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "memory_" + name);
            }
            motor.SetPitch(0f);

            foreach (var who in new[] { FolkId.Hobb, FolkId.Corwin, FolkId.Vey })
            {
                var at = FolkPlaces.Now(who);
                var fig = Art.FolkIdle.Of(who);
                var chest = fig != null ? Vector3.Lerp(fig.transform.position, fig.HeadTop, 0.7f) : at + Vector3.up * 1.4f;
                var dirTo = Vector3.ProjectOnPlane(fig != null ? fig.transform.forward : Vector3.forward, Vector3.up).normalized;
                var stand = at + dirTo * 2.2f + Vector3.up * 0.1f;
                motor.Teleport(stand, Quaternion.LookRotation(Vector3.ProjectOnPlane(chest - stand, Vector3.up)));
                yield return new WaitForSeconds(0.5f);
                UI.Dialogue.DebugBegin(who);
                var opts = UI.Dialogue.DebugOptions();
                int craft = opts.IndexOf(UI.DialogueLines.CraftLabel(who));
                if (craft >= 0) UI.Dialogue.DebugChoose(craft);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "casino_0_trade_talk_" + who);
                Debug.Log("[TalkShots] " + who + " craft: " + UI.Dialogue.DebugLine);
                UI.Dialogue.DebugClose();
                yield return new WaitForSeconds(0.3f);
            }

            {
                var prog = local.GetComponent<PlayerProgress>();
                prog.Gold.Value += 1500;
                var tentView = Lobby.TentMouth + new Vector3(-0.4f, 1.7f, 0f);
                motor.Teleport(Lobby.TentMouth + new Vector3(-1f, 0.1f, 0f), Quaternion.LookRotation(Vector3.right));
                motor.SetPitch(12f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "casino_1_tent");
                var box = FindObjectsByType<MysteryCoffer>(FindObjectsSortMode.None).FirstOrDefault();
                if (box != null)
                {
                    var stand = box.transform.position + box.transform.forward * 1.6f + Vector3.up * 0.1f;
                    motor.Teleport(stand, Quaternion.LookRotation(-box.transform.forward));
                    motor.SetPitch(25f);
                    yield return new WaitForSeconds(0.3f);
                    box.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.6f);
                    box.ServerPicked(prog, true);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "casino_3_coffer_one_lock");
                    box.ServerTake(prog);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "casino_4_coffer_open");
                }
                var reels = FindObjectsByType<SlotMachine>(FindObjectsSortMode.None).FirstOrDefault();
                if (reels != null)
                {
                    var stand = reels.transform.position + reels.transform.forward * 1.5f + Vector3.up * 0.1f;
                    motor.Teleport(stand, Quaternion.LookRotation(-reels.transform.forward));
                    motor.SetPitch(8f);
                    yield return new WaitForSeconds(0.3f);
                    reels.ServerSettle(prog, new[] { SlotMachine.Symbol.Crown, SlotMachine.Symbol.Skull, SlotMachine.Symbol.Candle }, -1, SlotMachine.Stake);
                    yield return new WaitForSeconds(2.6f);
                    yield return Shot(dir, "casino_5_reels_nudge_offer");
                }
                var poker = FindObjectsByType<PokerDiceTable>(FindObjectsSortMode.None).FirstOrDefault();
                if (poker != null)
                {
                    var stand = poker.transform.position + Vector3.left * 2.6f + Vector3.up * 0.1f;
                    motor.Teleport(stand, Quaternion.LookRotation(Vector3.right));
                    motor.SetPitch(20f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "casino_6_poker_table");
                    poker.ServerSit(prog);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "casino_7_poker_seated");
                    PokerDiceTable.DebugWick = true;
                    yield return new WaitForSeconds(1.2f);
                    poker.ServerDeal(poker.SeatOfClient(local.OwnerClientId), 10);
                    yield return new WaitForSeconds(1.5f);
                    yield return Shot(dir, "casino_8_old_wick");
                    PokerDiceTable.DebugWick = false;
                    poker.ServerLeave(local.OwnerClientId);
                    yield return new WaitForSeconds(0.5f);
                }
                _ = tentView;
            }

            CampWeather.DebugShowering = true;
            foreach (var (wk, tag) in new[] { (CampWeather.Kind.Rain, "weather_1_rain"), (CampWeather.Kind.Mist, "weather_2_mist") })
            {
                dc.Weather.Value = (byte)wk;
                yield return null;
                CampWeather.DebugSettle();
                var at = Lobby.PondSpot + new Vector3(-3f, 0.1f, -6f);
                motor.Teleport(at, Quaternion.LookRotation(Lobby.PondSpot + new Vector3(0f, 0f, 8f) - at));
                motor.SetPitch(4f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, tag);
            }
            {
                dc.Weather.Value = (byte)CampWeather.Kind.Rain;
                yield return null;
                CampWeather.DebugSettle();
                var inside = Lobby.TavernCenter + new Vector3(1.5f, 0.1f, 0f);
                motor.Teleport(inside, Quaternion.LookRotation(Vector3.right));
                yield return new WaitForSeconds(1f);
                yield return Shot(dir, "weather_3_rain_from_tavern");
                CampWeather.DebugShowering = false;
                dc.Weather.Value = (byte)CampWeather.Kind.Clear;
                yield return null;
                CampWeather.DebugSettle();
            }

            {
                MemorialBoard.DebugLines = new[] { "Crimson, Ash  -  fell on floor 4", "Wren  -  fell on floor 2", "Moss, Ivo, Brandt  -  fell on floor 7" };
                var c = Lobby.TavernCenter;
                var at = c + new Vector3(0.2f, 0.1f, 1.2f);
                var hollisAt = c + new Vector3(-1.6f, 1.5f, 1.85f);
                motor.Teleport(at, Quaternion.LookRotation(Vector3.ProjectOnPlane(hollisAt - at, Vector3.up)));
                motor.SetPitch(4f);
                yield return new WaitForSeconds(1.5f);
                TavernRegular.DebugSay("*Hollis lifts his tankard to the board on the wall.* To Crimson, Ash. They went down on floor 4. Drink for them, delver.");
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "tavern_1_hollis");
                var board = c + new Vector3(-Lobby.TavernHalfX + 1.8f, 1.6f, -Lobby.TavernHalfZ);
                var stand = c + new Vector3(-2.7f, 0.1f, -1.4f);
                motor.Teleport(stand, Quaternion.LookRotation(Vector3.ProjectOnPlane(board - stand, Vector3.up)));
                motor.SetPitch(8f);
                yield return new WaitForSeconds(5f);
                yield return Shot(dir, "tavern_2_memorial");
                MemorialBoard.DebugLines = null;
            }

            {
                var barrel = FindObjectsByType<ArmWrestle>(FindObjectsSortMode.None).FirstOrDefault();
                if (barrel != null)
                {
                    var stand = barrel.transform.position + barrel.transform.forward * 0.95f + Vector3.up * 0.1f;
                    motor.Teleport(stand, Quaternion.LookRotation(-barrel.transform.forward));
                    motor.SetPitch(22f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "wrestle_1_barrel");
                    barrel.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.3f);
                    barrel.ServerClasp(local.GetComponent<PlayerProgress>(), 10);
                    yield return new WaitForSeconds(1.6f);
                    barrel.Balance.Value = 0.35f;
                    yield return new WaitForSeconds(0.1f);
                    yield return Shot(dir, "wrestle_2_bout");
                    barrel.ServerEnd(0);
                    ArmWrestle.CloseLocal();
                    var side = barrel.transform.position + barrel.transform.right * 2.6f + barrel.transform.forward * 0.6f + Vector3.up * 0.1f;
                    motor.Teleport(side, Quaternion.LookRotation(barrel.transform.position - side));
                    motor.SetPitch(10f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "wrestle_3_side");
                }
            }

            {
                var frame = FindObjectsByType<BellFrame>(FindObjectsSortMode.None).FirstOrDefault();
                if (frame != null)
                {
                    var view = frame.transform.position + frame.transform.forward * 6f + frame.transform.right * 2f + Vector3.up * 0.1f;
                    motor.Teleport(view, Quaternion.LookRotation(frame.transform.position - view));
                    motor.SetPitch(-12f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "bells_1_frame");
                    var rope = frame.transform.position + frame.transform.forward * 1.6f + Vector3.up * 0.1f;
                    motor.Teleport(rope, Quaternion.LookRotation(-frame.transform.forward));
                    motor.SetPitch(-22f);
                    frame.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.4f);
                    frame.ServerBegin();
                    yield return new WaitForSeconds(BellFrame.Lead + BellFrame.Beat * 2.5f);
                    frame.ServerRing(local.GetComponent<PlayerProgress>(), frame.NoteAt(3), frame.PealAt.Value + 3 * BellFrame.Beat);
                    yield return new WaitForSeconds(0.25f);
                    yield return Shot(dir, "bells_2_peal_panel");
                    frame.ServerFinish();
                    BellFrame.CloseLocal();
                    yield return new WaitForSeconds(0.3f);
                }
            }

            {
                var prog = local.GetComponent<PlayerProgress>();
                var well = FindObjectsByType<PondFishing>(FindObjectsSortMode.None).FirstOrDefault();
                if (well != null)
                {
                    var stand = well.transform.position + new Vector3(-1.6f, 0.1f, 0f);
                    motor.Teleport(stand, Quaternion.LookRotation(Vector3.right));
                    motor.SetPitch(14f);
                    well.ServerDebugCast(prog, 1.4f);
                    yield return new WaitForSeconds(0.7f);
                    yield return Shot(dir, "pastime_1_pond_line");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "pastime_2_pond_bite");
                    well.ServerCatch(prog, 5);
                    yield return new WaitForSeconds(0.35f);
                    yield return Shot(dir, "pastime_3_pond_catch");
                }
                var knives = FindObjectsByType<KnifeBoard>(FindObjectsSortMode.None).FirstOrDefault();
                if (knives != null)
                {
                    var line = knives.LinePoint;

                    var pet = local.GetComponent<Player.PetCompanion>();
                    local.PetKind.Value = (byte)Player.PetCompanion.Kind.BoneHound;
                    motor.Teleport(line + Vector3.up * 0.1f, Quaternion.LookRotation(knives.transform.forward));
                    motor.SetPitch(18f);
                    yield return new WaitForSeconds(1.5f);
                    local.Rig?.PlayEmote(Art.Emote.Point, 1.5f);
                    yield return new WaitForSeconds(1.1f);
                    Debug.Log("[TalkShots] pet_1_fetch_out: pet at " + (pet != null && pet.BodyAt.HasValue ? (pet.BodyAt.Value - local.transform.position).ToString("F1") : "none") + ", facing " + local.transform.forward.ToString("F1"));
                    yield return Shot(dir, "pet_1_fetch_out");
                    yield return new WaitForSeconds(1.6f);
                    Debug.Log("[TalkShots] pet_2_fetch_back: pet at " + (pet != null && pet.BodyAt.HasValue ? (pet.BodyAt.Value - local.transform.position).ToString("F1") : "none") + ", facing " + local.transform.forward.ToString("F1"));
                    yield return Shot(dir, "pet_2_fetch_back");
                    motor.SetPitch(40f);
                    yield return new WaitForSeconds(1.6f);
                    Debug.Log("[TalkShots] pet_3_stick_dropped: pet at " + (pet != null && pet.BodyAt.HasValue ? (pet.BodyAt.Value - local.transform.position).ToString("F1") : "none") + ", facing " + local.transform.forward.ToString("F1"));
                    yield return Shot(dir, "pet_3_stick_dropped");
                    local.Rig?.PlayEmote(Art.Emote.Dance, 2f);
                    motor.SetPitch(30f);
                    yield return new WaitForSeconds(0.45f);
                    Debug.Log("[TalkShots] pet_4_spin: pet at " + (pet != null && pet.BodyAt.HasValue ? (pet.BodyAt.Value - local.transform.position).ToString("F1") : "none") + ", facing " + local.transform.forward.ToString("F1"));
                    yield return Shot(dir, "pet_4_spin");
                    Debug.Log("[TalkShots] pet tricks: " + (pet != null ? pet.Doing.ToString() : "no pet component"));
                    yield return new WaitForSeconds(1.5f);
                    motor.Teleport(line + Vector3.up * 0.1f, Quaternion.LookRotation(knives.transform.forward));
                    motor.SetPitch(-2f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "pastime_4_knife_line");
                    knives.LocalDebugAim();
                    yield return new WaitForSeconds(0.7f);
                    yield return Shot(dir, "pastime_5_knife_aim");
                    knives.ServerThrow(prog, new Vector2(0.05f, 0.02f));
                    knives.ServerThrow(prog, new Vector2(-0.3f, 0.25f));
                    knives.ServerThrow(prog, new Vector2(0.5f, -0.4f));
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "pastime_6_knives_thrown");
                    var side = line + knives.transform.forward * 2.8f + knives.transform.right * 3.2f;
                    motor.Teleport(side + Vector3.up * 0.1f, Quaternion.LookRotation(line + knives.transform.forward * 3f - side));
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "pastime_7_knife_lane_side");
                    var back = line - knives.transform.forward * 4f + Vector3.up * 0.1f;
                    motor.Teleport(back, Quaternion.LookRotation(knives.transform.forward));
                    motor.SetPitch(12f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "pastime_8_knife_lane_back");
                }
            }
            Debug.Log("[TalkShots] done");
            yield return new WaitForSeconds(0.5f);
            Application.Quit(0);
        }

        private IEnumerator ShotSequence(string dir, NetworkLauncher launcher)
        {
            System.IO.Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(2.5f);
            UI.MenuBackdrop.DebugShow(0);
            yield return new WaitForSeconds(1.5f);
            yield return Shot(dir, "0_menu");
            UI.MenuBackdrop.DebugShow(1);
            yield return new WaitForSeconds(3.2f);
            yield return Shot(dir, "0_menu_battle");

            launcher.StartHost();
            yield return new WaitForSeconds(3f);

            var local = NetworkPlayer.Local;

            bool shotsImmortal = true;
            if (local != null) local.GetComponent<Health>().IncomingModifiers.Insert(0, (d, f) => shotsImmortal && d < 1e5f ? 0f : d);
            if (local == null)
            {
                Debug.Log("[Smoke] FAIL screenshots: no local player");
                Application.Quit(1);
                yield break;
            }

            yield return new WaitForSeconds(1.5f);
            yield return Shot(dir, "0a_character_select");

            var select = local.GetComponent<UI.CharacterSelect>();
            for (int ci = 0; ci < Classes.ClassDefinition.ById.Length; ci++)
            {
                foreach (var (yaw, tag) in new[] { (200f, "front"), (20f, "back") })
                {
                    select.DebugView(ci, yaw);
                    yield return null;
                    yield return null;
                    yield return Shot(dir, "0p_class_" + ((Classes.ClassId)ci) + "_" + tag);
                }
            }

            select.DebugBlock(true);
            foreach (var (yaw, tag) in new[] { (200f, "front"), (270f, "side"), (150f, "quarter") })
            {
                select.DebugView((int)Classes.ClassId.Knight, yaw);
                yield return new WaitForSeconds(0.5f);
                yield return Shot(dir, "0q_knight_block_" + tag);
            }
            select.DebugBlock(false);
            select.DebugView((int)local.GetComponent<PlayerProgress>().ClassId.Value, 200f);
            local.GetComponent<UI.CharacterSelect>().Close();
            yield return new WaitForSeconds(0.2f);

            var lobbyMotor = local.GetComponent<FirstPersonMotor>();
            lobbyMotor.enabled = false;
            var lobbyFrom = Lobby.BoardingCenter + new Vector3(-6f, 0.1f, -6f);
            lobbyMotor.Teleport(lobbyFrom, Quaternion.LookRotation(Lobby.BoardingCenter + new Vector3(4f, 0f, 0f) - lobbyFrom));
            yield return new WaitForSeconds(1f);
            yield return Shot(dir, "0b_lobby_carriage");

            var dummyFrom = Lobby.DummySpots[0] + new Vector3(4f, 0.1f, 1f);
            lobbyMotor.Teleport(dummyFrom, Quaternion.LookRotation(Lobby.DummySpots[0] - dummyFrom));
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "0c_lobby_dummies");
            Art.SmokeCloud.Spawn(Lobby.DummySpots[0] + new Vector3(2f, 0f, 2.5f), Player.RogueKit.SmokeCloudRadius, 4f);
            yield return new WaitForSeconds(0.9f);
            yield return Shot(dir, "0c2_smoke_cloud");

            var tour = new (string name, Vector3 at, Vector3 look, float pitch)[]
            {
                ("0j_castle_road", Lobby.Origin + Lobby.S(0f, 0.1f, -17f), Lobby.Origin + Lobby.S(0f, 2f, 10f), -8f),
                ("0k_castle_stalls", Lobby.Origin + Lobby.S(0f, 0.1f, -10f), Lobby.Origin + Lobby.S(-5f, 1.5f, -5f), 0f),
                ("0l_castle_tent", Lobby.FirePit + new Vector3(1.5f, 0.1f, 0.5f), Lobby.TentCenter + Vector3.up * 1.5f, 0f),
                ("0m_castle_gong", Lobby.Origin + Lobby.S(3f, 0.1f, 6f), Lobby.GongSpot + Vector3.up * 2f, 0f),
                ("0n_castle_gate", Lobby.Origin + Lobby.S(-4f, 0.1f, 8f), Lobby.BoardingCenter + new Vector3(2f, 3f, 6f), -10f),
                ("0o_castle_keep", Lobby.Origin + Lobby.S(3f, 0.1f, 2f), Lobby.Origin + Lobby.S(0f, 9f, -24f), -18f),
                ("0q_castle_shrine", Lobby.Origin + Lobby.S(10.5f, 0.1f, -4f), Lobby.ShrineSpot + Vector3.up * 1.5f, 0f),
                ("0r_castle_range", Lobby.Origin + Lobby.S(8.5f, 0.1f, 11f), Lobby.RangeCenter + Vector3.up * 1.2f, 0f),
                ("0x1_tavern_outside", Lobby.TavernCenter + new Vector3(10f, 0.1f, -4f), Lobby.TavernCenter + Vector3.up * 2f, -4f),
                ("0x2_tavern_bar", Lobby.TavernCenter + new Vector3(2.4f, 0.1f, 1.4f), Lobby.TavernKeepSpot + Vector3.up * 1.3f, 0f),
                ("0x3_tavern_band", Lobby.TavernCenter + new Vector3(1.2f, 0.1f, 1.2f), Lobby.TavernBandSpot + Vector3.up * 1.2f, 4f),
                ("0x5_arm_wrestle", Lobby.WrestleSpot + Lobby.WrestleFacing * 3.4f + new Vector3(0f, 0.1f, -1.2f), Lobby.WrestleSpot + Vector3.up * 0.9f, -6f),
                ("0x6_arm_wrestle_wide", Lobby.FirePit + new Vector3(-3f, 0.1f, 2.5f), Lobby.WrestleSpot + Vector3.up * 1f, -2f),
            };
            foreach (var (tname, tat, tlook, tpitch) in tour)
            {
                var flat = tlook - tat; flat.y = 0f;
                lobbyMotor.Teleport(tat, Quaternion.LookRotation(flat));
                lobbyMotor.SetPitch(tpitch);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, tname); if (tname == "0j_castle_road") yield return SamplePerf(tname);
            }
            lobbyMotor.SetPitch(0f);

            var shotEmotes = local.GetComponent<Emotes>();
            shotEmotes.DebugShowWheel(true, new Vector2(80f, -70f));
            yield return new WaitForSeconds(0.1f);
            yield return Shot(dir, "0x4_emote_wheel");
            shotEmotes.DebugShowWheel(false, Vector2.zero);

            {
                var campMap = local.GetComponent<UI.Minimap>();
                campMap.Large = true;
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "0y_camp_map");
                campMap.Large = false;
            }

            var prog = local.GetComponent<PlayerProgress>();
            prog.ClassId.Value = Classes.ClassId.Mage;
            yield return new WaitForSeconds(0.5f);
            var mage = local.GetComponent<MageKit>();
            var dummyHp = FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None)[0].GetComponent<Health>();
            lobbyMotor.Teleport(dummyHp.transform.position + new Vector3(4.5f, 0.1f, -0.5f), Quaternion.LookRotation(new Vector3(-4.5f, 0f, 0.5f)));
            yield return new WaitForSeconds(0.3f);
            var origin = local.transform.position + Vector3.up * 1.6f;
            local.ViewModelCast(true);
            mage.ServerBolt(origin + local.transform.forward * 0.6f, dummyHp.Center - origin, true);
            yield return new WaitForSeconds(0.08f);
            yield return Shot(dir, "0d_mage_frostbolt");
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "0e_mage_chilled_dummy");

            lobbyMotor.SetPitch(10f);
            mage.ServerWave(local.transform.forward);
            yield return new WaitForSeconds(0.22f);
            yield return Shot(dir, "0e2_tidal_wave");
            yield return new WaitForSeconds(0.2f);
            yield return Shot(dir, "0e3_tidal_wave_reach");
            lobbyMotor.SetPitch(0f);

            var meteorSpot = dummyHp.transform.position + new Vector3(-1.5f, 0f, 2f);
            var mFrom2 = meteorSpot + new Vector3(8f, 0.1f, -4f);
            lobbyMotor.Teleport(mFrom2, Quaternion.LookRotation(meteorSpot - mFrom2));
            lobbyMotor.SetPitch(-12f);
            yield return new WaitForSeconds(0.2f);
            mage.ServerMeteor(meteorSpot);
            yield return new WaitForSeconds(0.85f);
            yield return Shot(dir, "0g_meteor_falling");
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "0h_meteor_impact");
            lobbyMotor.SetPitch(8f);
            yield return new WaitForSeconds(1.4f);
            yield return Shot(dir, "0i_meteor_crater");
            lobbyMotor.SetPitch(0f);

            prog.ClassId.Value = Classes.ClassId.Ranger;
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "0f_ranger_bow");

            prog.ClassId.Value = Classes.ClassId.Knight;
            yield return new WaitForSeconds(0.3f);

            var m = Lobby.MerchantSpot;
            var mFrom = m + Vector3.right * 3.4f + Vector3.up * 0.1f;
            lobbyMotor.Teleport(mFrom, Quaternion.LookRotation(m - mFrom));
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "1b_merchant");
            var mClose = m + Vector3.right * 2.4f + Vector3.up * 0.1f;
            lobbyMotor.Teleport(mClose, Quaternion.LookRotation(m - mClose));
            yield return new WaitForSeconds(0.2f);
            local.GetComponent<PlayerProgress>().ServerAddGold(400);
            local.GetComponent<UI.GameHud>().DebugOpenShop();
            yield return null;
            yield return Shot(dir, "1b_merchant_panel");

            local.GetComponent<UI.GameHud>().DebugCloseMenus();
            foreach (var (side, tag) in new[] { (-1f, "1b_merchant_back"), (1f, "1b_merchant_front") })
            {
                var view = Lobby.MerchantSpot + new Vector3(side * 1.7f, 0.1f, 0.6f);
                lobbyMotor.Teleport(view, Quaternion.LookRotation(Vector3.ProjectOnPlane(Lobby.MerchantSpot - view, Vector3.up)));
                lobbyMotor.SetPitch(10f);
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, tag);
            }
            lobbyMotor.SetPitch(0f);

            var raven = FindObjectsByType<Art.Critter>(FindObjectsSortMode.None).Where(c => c.Type == Art.Critter.Kind.Raven).OrderBy(c => c.transform.position.y).FirstOrDefault();
            if (raven != null)
            {
                local.GetComponent<UI.GameHud>().DebugCloseMenus();
                var rv = raven.transform.position;
                if (rv.y > Lobby.Origin.y + 2f) rv = Lobby.Origin + Lobby.S(0.3f, 0.02f, 2.6f);
                raven.DebugHold(rv);
                var stand = rv + new Vector3(2.2f, 0f, 0.4f);
                lobbyMotor.Teleport(stand + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.ProjectOnPlane(rv - stand, Vector3.up)));
                lobbyMotor.SetPitch(30f);
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "0u_raven");
                lobbyMotor.SetPitch(0f);
                raven.enabled = true;
            }

            {
                var aldric = Lobby.ShrineSpot + Vector3.left * 1.2f;
                foreach (var (off, tag) in new[] { (new Vector3(-2.3f, 0.1f, 0.9f), "0v_aldric_praying"), (new Vector3(-0.3f, 0.1f, 2.4f), "0v_aldric_side") })
                {
                    var view = aldric + off;
                    lobbyMotor.Teleport(view, Quaternion.LookRotation(Vector3.ProjectOnPlane(aldric - view, Vector3.up)));
                    lobbyMotor.SetPitch(14f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, tag);
                }
                lobbyMotor.SetPitch(0f);
            }

            var silasBody = FindObjectsByType<CampFolk>(FindObjectsSortMode.None).FirstOrDefault(f => f.Who.Value == (byte)FolkId.Silas);
            if (silasBody != null)
            {
                local.GetComponent<UI.GameHud>().DebugCloseMenus();
                silasBody.GetComponent<Health>().ServerDamage(20f, local.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.25f);
                yield return Shot(dir, "1b_merchant_struck");
            }

            foreach (var (vendor, spot, tag) in new[] { (Shop.Vendor.Smith, Lobby.AnvilSpot + Vector3.left * 2.2f, "1b_smith_panel"), (Shop.Vendor.Shrine, Lobby.ShrineSpot + Vector3.left * 2.4f, "1b_shrine_panel"), (Shop.Vendor.Carriage, Lobby.CarriageAt + new Vector3(2.2f, 0f, 2.2f), "1b_corwin_panel") })
            {
                lobbyMotor.Teleport(spot + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.right));
                yield return new WaitForSeconds(0.3f);
                local.GetComponent<UI.GameHud>().DebugOpenShop(vendor);
                yield return null;
                yield return Shot(dir, tag);
            }
            local.GetComponent<PlayerProgress>().ServerResetRun();

            var tFrom = Lobby.MannequinSpot + new Vector3(3.1f, 0.1f, -0.3f);
            var tLook = Lobby.MannequinSpot + new Vector3(-1.5f, 0f, -1.5f) - tFrom;
            tLook.y = 0f;
            lobbyMotor.Teleport(tFrom, Quaternion.LookRotation(tLook));
            local.GetComponent<NetworkPlayer>().CloakDye.Value = 2;
            local.GetComponent<NetworkPlayer>().Aura.Value = 1;
            yield return new WaitForSeconds(0.6f);
            yield return Shot(dir, "1c_tailor");
            var tClose = Lobby.TailorSpot + Lobby.TailorFacing * 1.8f + Vector3.up * 0.1f;
            lobbyMotor.Teleport(tClose, Quaternion.LookRotation(Lobby.MannequinSpot - tClose));
            yield return new WaitForSeconds(0.3f);
            local.GetComponent<UI.Wardrobe>().DebugOpen(true);
            yield return null;
            yield return Shot(dir, "1c_tailor_panel");
            local.GetComponent<UI.Wardrobe>().DebugTab(Progression.Cosmetics.Kind.Pattern);
            local.GetComponent<NetworkPlayer>().Pattern.Value = 2;
            yield return new WaitForSeconds(1.2f);
            yield return Shot(dir, "1c_tailor_patterns");
            local.GetComponent<UI.Wardrobe>().DebugTab(Progression.Cosmetics.Kind.Cloak);
            local.GetComponent<UI.Wardrobe>().DebugOpen(false);
            local.GetComponent<NetworkPlayer>().Pattern.Value = 0;

            {
                var fwd = tLook.normalized;
                var right = Vector3.Cross(Vector3.up, fwd);
                var rowAt = tFrom + fwd * 2.8f - Vector3.up * 0.1f;
                lobbyMotor.Teleport(tFrom, Quaternion.LookRotation(fwd));
                var shown = new System.Collections.Generic.List<GameObject>();
                var cls = new[] { Classes.ClassId.Knight, Classes.ClassId.Mage, Classes.ClassId.Cleric, Classes.ClassId.Rogue, Classes.ClassId.Ranger };
                int[] dyes = { 2, 5, 13, 8, 11, 3, 9, 6, 14, 12 };
                for (int pass = 0; pass < 2; pass++)
                {
                    foreach (var g in shown) Destroy(g);
                    shown.Clear();
                    for (int k = 0; k < 5; k++)
                    {
                        int pat = 1 + pass * 5 + k;
                        if (pat >= Progression.Cosmetics.Patterns.Length) break;
                        var body = new GameObject("PatternDemo" + pat);
                        body.transform.SetPositionAndRotation(rowAt + right * (k - 2f) * 0.95f, Quaternion.LookRotation(fwd));
                        NetworkPlayer.BuildBody(cls[k], body.transform, new Color(0.3f, 0.5f, 0.9f), dyes[(pat - 1) % dyes.Length], pat);
                        shown.Add(body);
                    }
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "1c_patterns_" + (pass + 1));
                }
                foreach (var g in shown) Destroy(g);
            }
            local.GetComponent<NetworkPlayer>().CloakDye.Value = 0;
            local.GetComponent<NetworkPlayer>().Aura.Value = 0;

            var bFrom = Lobby.BountySpot + Lobby.BountyFacing * 2.6f + Vector3.up * 0.1f;
            lobbyMotor.Teleport(bFrom, Quaternion.LookRotation(Lobby.BountySpot + Vector3.up * 0.2f - bFrom));
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "1c_bounty_board");

            var hallFrom = Lobby.RecordsSpot + Lobby.BountyFacing * 2.2f + Vector3.up * 0.1f;
            lobbyMotor.Teleport(hallFrom, Quaternion.LookRotation(Lobby.RecordsSpot + Vector3.up * 0.6f - hallFrom));
            if (Deeds.TestMode) foreach (var f in new[] { Feats.Feat.Jackpot, Feats.Feat.PettedCat, Feats.Feat.KeptOath }) Feats.Earn(f);
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "1c_hall_of_records");
            if (Deeds.TestMode) Feats.ResetTest();

            var anvilObj = FindObjectsByType<Anvil>(FindObjectsSortMode.None).FirstOrDefault();
            if (anvilObj != null)
            {
                var af = anvilObj.transform.position + anvilObj.transform.forward * 2.2f + Vector3.up * 0.1f;
                lobbyMotor.Teleport(af, Quaternion.LookRotation(anvilObj.transform.position - af));
                lobbyMotor.SetPitch(20f);
                yield return new WaitForSeconds(0.5f);
                yield return Shot(dir, "1b_anvil");
                lobbyMotor.SetPitch(0f);

                {
                    var wideFrom = Lobby.AnvilSpot + new Vector3(4.4f, 0.1f, 2.4f);
                    lobbyMotor.Teleport(wideFrom, Quaternion.LookRotation(Flat3(Lobby.AnvilSpot + new Vector3(0f, 0f, 0.5f) - wideFrom)));
                    lobbyMotor.SetPitch(12f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "1b_smithy_wide");
                    foreach (var job in new[] { CampStations.Job.Grindstone, CampStations.Job.Hearth, CampStations.Job.Merchant, CampStations.Job.Runes, CampStations.Job.Drills })
                    {
                        var st = CampStations.Get(job);
                        var from = st.Stand + Vector3.up * 0.1f;
                        var to = st.Center - (from + Vector3.up * 1.5f);
                        lobbyMotor.Teleport(from, Quaternion.LookRotation(Flat3(to)));
                        lobbyMotor.SetPitch(Mathf.Atan2(-to.y, Flat3(to).magnitude) * Mathf.Rad2Deg);
                        yield return new WaitForSeconds(0.5f);
                        yield return Shot(dir, "1b_station_" + job.ToString().ToLowerInvariant());
                    }

                    foreach (int bi in new[] { 0, 3, 6, 8 })
                    {
                        var campBreakAt = Lobby.CampBreakables[bi].at;
                        var campShotFrom = campBreakAt + new Vector3(2.6f, 0.1f, -1.6f);
                        lobbyMotor.Teleport(campShotFrom, Quaternion.LookRotation(Flat3(campBreakAt - campShotFrom)));
                        lobbyMotor.SetPitch(18f);
                        yield return new WaitForSeconds(0.4f);
                        yield return Shot(dir, "1b_camp_breakables_" + bi);
                    }
                    lobbyMotor.SetPitch(0f);
                    lobbyMotor.Teleport(af, Quaternion.LookRotation(anvilObj.transform.position - af));
                    yield return new WaitForSeconds(0.3f);
                }
                var ap = local.GetComponent<PlayerProgress>();
                ap.ServerAddEmbers(60);
                ap.TemperRpc();
                ap.TemperRpc();
                ap.ServerAddSigil();
                ap.ServerEquip(new GearItem(GearId.ThornhideJerkin, 0, 0));
                ap.ServerEquip(new GearItem(GearId.LichPhylactery, 3, 0));
                yield return new WaitForSeconds(0.3f);
                local.GetComponent<UI.GameHud>().DebugOpenForge();
                yield return null;
                yield return Shot(dir, "1b_forge_panel");

                ap.ServerStow(new GearItem(GearId.ThornhideJerkin, 1, 0));
                yield return new WaitForSeconds(0.2f);
                local.GetComponent<UI.GameHud>().DebugOpenForge(1);
                yield return null;
                yield return Shot(dir, "1b_forge_grind_tab");
                local.GetComponent<UI.GameHud>().DebugOpenForge(2);
                yield return null;
                yield return Shot(dir, "1b_forge_hearth_tab");
                local.GetComponent<UI.GameHud>().DebugOpenForge(0);
                yield return null;

                if (ap.WeaponPath.Value == 0) ap.ChoosePathRpc(1);
                yield return new WaitForSeconds(0.2f);
                for (int i = 0; i < 4 && ap.WeaponLevel.Value < 5; i++) ap.ServerFreeTemper();
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1b_forge_edges");
                if (ap.OpenEdgeSlot >= 0) ap.ServerChooseEdge(ap.EdgeOffer(ap.OpenEdgeSlot)[0]);
                for (int i = 0; i < 2; i++) ap.ServerFreeTemper();
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1b_forge_edges2");
                UI.PauseMenu.SetOpen(false);

                var yFrom = Lobby.RunewrightSpot + new Vector3(-3.2f, 0.1f, -3.4f);
                lobbyMotor.Teleport(yFrom, Quaternion.LookRotation(Lobby.RunewrightSpot + Vector3.up * 1.2f - yFrom));
                lobbyMotor.SetPitch(8f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "1b_runewright");
                lobbyMotor.SetPitch(0f);
                var yNear = Lobby.RunewrightSpot + new Vector3(0f, 0.1f, -1.4f);
                lobbyMotor.Teleport(yNear, Quaternion.LookRotation(Lobby.RunewrightSpot - yNear));
                yield return new WaitForSeconds(0.3f);
                yield return new WaitForSeconds(0.2f);
                local.GetComponent<UI.GameHud>().DebugOpenRunewright();
                yield return null;
                yield return Shot(dir, "1b_runewright_panel");

                ap.RankQ.Value = 3;
                for (int i = 0; i < 3; i++) ap.ServerAddSigil();
                yield return null;
                yield return Shot(dir, "1b_runewright_rank5");
                ap.ServerResetRun();
                UI.PauseMenu.SetOpen(false);

                foreach (var (tag, at) in new[] { ("1b_face_hobb", Lobby.AnvilSpot + Vector3.back * 1.4f), ("1b_face_vey", Lobby.TailorSpot + Vector3.right * 0.6f), ("1b_face_ysolde", Lobby.RunewrightSpot) })
                {
                    var fwd = Lobby.Origin - at;
                    fwd.y = 0f;
                    var camAt = at + fwd.normalized * 1.6f + Vector3.up * 0.1f;
                    lobbyMotor.Teleport(camAt, Quaternion.LookRotation(at + Vector3.up * 1.5f - (camAt + Vector3.up * 1.6f)));
                    lobbyMotor.SetPitch(4f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, tag);
                }
                lobbyMotor.SetPitch(0f);

                var brFrom = Lobby.YardSpot + new Vector3(2.4f, 0.1f, -2.4f);
                lobbyMotor.Teleport(brFrom, Quaternion.LookRotation(Lobby.YardSpot + Vector3.up * 1.2f - brFrom));
                yield return new WaitForSeconds(0.5f);
                yield return Shot(dir, "1b_drillmaster");

                var rFrom = Lobby.Origin + Lobby.S(4f, 0.1f, -10f);
                lobbyMotor.Teleport(rFrom, Quaternion.LookRotation(Vector3.forward));
                DungeonDirector.Instance.ServerDropLoot(rFrom + new Vector3(0f, 0f, 6f), LootKind.Relic, (int)Relic.LongShadow, null, false);
                yield return new WaitForSeconds(0.9f);
                yield return Shot(dir, "1d_relic_beacon");
                foreach (var ld in FindObjectsByType<LootDrop>(FindObjectsSortMode.None)) if (ld.NetworkObject.IsSpawned && ld.Kind.Value == LootKind.Relic) ld.NetworkObject.Despawn();

                var gFrom = Lobby.Origin + Lobby.S(0f, 0.1f, -8f);
                lobbyMotor.Teleport(gFrom, Quaternion.LookRotation(Vector3.forward));
                ap.ServerEquip(new GearItem(GearId.OssuaryPlate, 0, 0));
                ap.ServerEquip(new GearItem(GearId.HuntersTooth, 1, 0));
                GearDrop.ServerSpawn(new GearItem(GearId.KingsguardHauberk, 2, 1), local.OwnerClientId, gFrom + Vector3.forward * 1.6f + Vector3.down * 0.1f);
                GearDrop.ServerSpawn(new GearItem(GearId.LuckyKnucklebone, 0, 0), local.OwnerClientId, gFrom + new Vector3(1.4f, -0.1f, 2.6f));
                lobbyMotor.SetPitch(25f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "1d_gear_drop");

                GearDrop.ServerSpawn(new GearItem(GearId.WardensBulwark, 3, 0), local.OwnerClientId, gFrom + new Vector3(-2.2f, -0.1f, 5f));
                lobbyMotor.SetPitch(5f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "1d_gear_legendary");

                var skullAt = gFrom + new Vector3(-3.5f, -0.1f, 0.5f);
                var shotSkull = DungeonDirector.Instance.ServerDebugSkull(skullAt, ulong.MaxValue - 1);
                var campMourner = DungeonDirector.Instance.ServerDebugSpawnMourner(skullAt + new Vector3(-1.5f, 0f, 1.8f), Vector3.right);
                lobbyMotor.Teleport(gFrom, Quaternion.LookRotation(Vector3.left));
                lobbyMotor.SetPitch(22f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "1d_soul_skull");
                if (shotSkull != null && shotSkull.NetworkObject.IsSpawned) shotSkull.NetworkObject.Despawn();
                if (campMourner != null) campMourner.GetComponent<Health>().ServerDamage(1e6f, campMourner.transform.position);

                var wheelPings = local.GetComponent<PlayerPings>();
                wheelPings.DebugShowWheel(true, new Vector2(0f, 80f));
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1e_ping_wheel");
                wheelPings.DebugShowWheel(false, Vector2.zero);
                lobbyMotor.SetPitch(0f);

                for (int ri = 0; ri < 18; ri++) ap.ServerAddRelic((Relic)ri);
                yield return null;
                UI.GameHud.DebugShowStats = true;
                yield return null;
                yield return Shot(dir, "1e_stat_sheet");
                UI.GameHud.DebugShowStats = false;
                ap.ServerStow(new GearItem(GearId.KingsguardHauberk, 2, 1));
                ap.ServerStow(new GearItem(GearId.LuckyKnucklebone, 0, 0));
                ap.ServerStow(new GearItem(GearId.WardensBulwark, 3, 0));
                local.GetComponent<UI.GameHud>().DebugOpenInventory(true);
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1e_inventory");
                local.GetComponent<UI.GameHud>().DebugInventoryTab(1);
                yield return null;
                yield return Shot(dir, "1e_craft");
                local.GetComponent<UI.GameHud>().DebugInventoryTab(0);
                local.GetComponent<UI.GameHud>().DebugOpenInventory(false);
                ap.ServerResetRun();
            }

            {
                var lm = local.GetComponent<FirstPersonMotor>();
                var cat = FindObjectsByType<CampCat>(FindObjectsSortMode.None).FirstOrDefault();
                if (cat != null)
                {
                    var cp = cat.transform.position + cat.transform.forward * 1.6f + cat.transform.right * 0.6f + Vector3.up * 0.1f;
                    lm.Teleport(cp, Quaternion.LookRotation(cat.transform.position - cp));
                    lm.SetPitch(30f);
                    yield return new WaitForSeconds(0.2f);
                    yield return Shot(dir, "0s_cat");

                    cat.PickUpRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.25f);
                    yield return Shot(dir, "0s_cat_pee");
                    yield return new WaitForSeconds(2.6f);
                    cp = cat.transform.position + cat.transform.forward * 1.2f + Vector3.up * 0.1f;
                    lm.Teleport(cp, Quaternion.LookRotation(cat.transform.position - cp));
                    yield return null;
                    cat.UseRpc(local.NetworkObject);
                    yield return new WaitForSeconds(0.2f);
                    cat.PickUpRpc(local.NetworkObject);
                    lm.SetPitch(15f);
                    yield return new WaitForSeconds(0.35f);
                    yield return Shot(dir, "0s_cat_smile");
                    local.GetComponent<PlayerProgress>().ServerResetRun();
                }
                var tentFrom = Lobby.TentCenter + new Vector3(-3.6f, 0.1f, 0f);
                lm.Teleport(tentFrom, Quaternion.LookRotation(Lobby.TentCenter + new Vector3(2f, 0f, -0.6f) - tentFrom));
                lm.SetPitch(12f);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "0s_tent_games");
                lm.SetPitch(0f);

                var ride = CarriageRide.Instance;
                if (ride != null)
                {
                    var side = ride.transform.position + new Vector3(-6.5f, 0.1f, -2.5f);
                    lm.Teleport(side, Quaternion.LookRotation(ride.transform.position + Vector3.forward * 1.5f - side));
                    lm.SetPitch(4f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "0w_carriage");
                    var gateIn = Lobby.Origin + new Vector3(1.5f, 0.1f, Lobby.Radius - 3f);
                    lm.Teleport(gateIn, Quaternion.LookRotation(Vector3.forward));
                    lm.SetPitch(-2f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "0w_forest_road");
                    lm.SetPitch(0f);
                    var me = local.GetComponent<PlayerLife>();
                    lm.Teleport(ride.SeatGround(1) + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.back));
                    yield return new WaitForSeconds(0.3f);
                    me.Seat.Value = 1;
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "0t_seated");
                    DungeonDirector.Instance.ServerBoard();
                    yield return new WaitForSeconds(3.6f);
                    yield return Shot(dir, "0t_departure_gate");
                    yield return new WaitForSeconds(2.2f);
                    yield return Shot(dir, "0t_departure_road");
                    for (float t = 0f; t < 6f && DungeonDirector.Instance.Phase.Value != RunPhase.Exploring; t += 0.2f) yield return new WaitForSeconds(0.2f);
                }
            }

            if (DungeonDirector.Instance.Phase.Value != RunPhase.Exploring) DungeonDirector.Instance.ServerStartRun();
            yield return new WaitForSeconds(2.5f);

            var layout = DungeonDirector.Layout;
            if (layout == null)
            {
                Debug.Log("[Smoke] FAIL screenshots: no local player or layout");
                Application.Quit(1);
                yield break;
            }

            var motor = local.GetComponent<FirstPersonMotor>();
            motor.enabled = false;

            yield return Shot(dir, "1_start_room");
            var sr = layout.StartRoom;
            var srFrom = sr.Center + new Vector3(-sr.Size.x * 0.42f, 0.1f, -sr.Size.y * 0.42f);
            motor.Teleport(srFrom, Quaternion.LookRotation(sr.Center - srFrom));
            motor.SetPitch(12f);
            yield return new WaitForSeconds(0.4f);
            yield return Shot(dir, "1_start_room_wide"); yield return SamplePerf("1_start_room_wide");

            {
                var bcam = Art.ViewCamera.Current;
                var bf = bcam != null ? bcam.transform.forward : local.transform.forward;
                bf.y = 0f; bf = bf.sqrMagnitude > 0.01f ? bf.normalized : Vector3.forward;
                var bside = Vector3.Cross(Vector3.up, bf);
                Art.BloodSpatter.Splash(local.transform.position + bf * 5f, 0.2f);
                Art.BloodSpatter.Splash(local.transform.position + bf * 6f + bside * 1.2f, 0.12f);
                Art.BloodSpatter.Splash(local.transform.position + bf * 6.5f - bside * 1f, 0.2f);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "2c_blood");
            }

            UI.FloorReport.DebugFill();
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "2f_floor_report");
            UI.FloorReport.Rows.Clear();

            {
                var ccam = Art.ViewCamera.Current;
                var cf = ccam != null ? ccam.transform.forward : local.transform.forward;
                cf.y = 0f; cf = cf.sqrMagnitude > 0.01f ? cf.normalized : Vector3.forward;
                var cruc = DungeonDirector.Instance.ServerDebugShrine(World.SideShrine.Kind.Crucible, local.transform.position + cf * 2.6f);
                if (cruc != null) cruc.transform.rotation = Quaternion.LookRotation(-cf);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "2g_relic_crucible");
                if (cruc != null) cruc.NetworkObject.Despawn();
            }

            var door = FindObjectsByType<SwingDoor>(FindObjectsSortMode.None).OrderBy(d => (d.transform.position - local.transform.position).sqrMagnitude).FirstOrDefault();
            if (door != null)
            {
                var dp = door.transform.position;
                var toRoom = DungeonDirector.Layout.Rooms.OrderBy(r => (r.Center - dp).sqrMagnitude).First().Center - dp; toRoom.y = 0f;
                var standD = dp + toRoom.normalized * 5.5f; standD.y = dp.y + 0.1f;
                motor.Teleport(standD, Quaternion.LookRotation(Vector3.ProjectOnPlane(dp - standD, Vector3.up)));
                motor.SetPitch(5f);
                yield return new WaitForSeconds(4.5f);
                yield return Shot(dir, "1p_door_closed");
                motor.Teleport(dp + toRoom.normalized * 3f + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.ProjectOnPlane(-toRoom, Vector3.up)));
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "1p_door_open");
                motor.SetPitch(0f);
            }

            var rat = FindObjectsByType<Art.Critter>(FindObjectsSortMode.None).Where(c => c.Type == Art.Critter.Kind.Rat).OrderBy(c => (c.transform.position - local.transform.position).sqrMagnitude).FirstOrDefault();
            if (rat != null)
            {
                var room0 = DungeonDirector.Layout.Rooms.OrderBy(r => (r.Center - local.transform.position).sqrMagnitude).First();
                var stand = room0.Center + new Vector3(1.5f, 0f, 1.5f);
                var rp = room0.Center + new Vector3(2.6f, 0.01f, 2.6f);
                rat.DebugHold(rp);
                motor.Teleport(stand + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.ProjectOnPlane(rp - stand, Vector3.up)));
                motor.SetPitch(45f);
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1_rat");
                motor.SetPitch(0f);
                rat.enabled = true;
            }
            motor.SetPitch(0f);
            var map = local.GetComponent<UI.Minimap>();
            map.Large = true;
            yield return null;
            yield return Shot(dir, "1a_large_map");
            map.Large = false;

            foreach (var hw in FindObjectsByType<CrackedWall>(FindObjectsSortMode.None).OrderBy(x => x.Breach.Value).ToArray())
            {
                var hf = hw.transform.position - hw.transform.forward * 3.2f + Vector3.up * 0.1f;
                motor.Teleport(hf, Quaternion.LookRotation(hw.transform.forward));
                yield return new WaitForSeconds(0.6f);
                if (!hw.Breach.Value)
                {
                    yield return Shot(dir, "1f_secret_wall");
                    hw.GetComponent<Health>().ServerDamage(1000f, hf, local.NetworkObjectId);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "1g_secret_alcove");
                }
                else
                {
                    hw.ServerTriggerBreach(null);
                    yield return new WaitForSeconds(1.0f);
                    yield return Shot(dir, "1h_breach_rumble");
                    yield return new WaitForSeconds(0.75f);
                    yield return Shot(dir, "1i_breach_open");
                    break;
                }
            }

            foreach (var room in layout.Rooms)
            {
                if (room.Feature == RoomFeature.None) continue;
                var fp = room.Center + new Vector3(-room.Size.x * 0.42f, 0.1f, -room.Size.y * 0.42f);
                if (room.Feature != RoomFeature.Crypt)
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (!(e is BossBrain) && room.Contains(e.transform.position, 1f)) e.GetComponent<Health>().ServerDamage(1e6f, fp);
                var look = room.Center - fp;
                if (room.Feature == RoomFeature.Chasm)
                {
                    fp = new Vector3(room.Pit.xMin - 0.8f, 0.1f, room.Pit.center.y + room.Pit.height * 0.25f);
                    look = Vector3.right;
                }
                motor.Teleport(fp, Quaternion.LookRotation(look));
                motor.SetPitch(room.Feature == RoomFeature.Chasm ? 50f : 0f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "1c_feature_" + room.Feature);
                motor.SetPitch(0f);
            }

            foreach (var room in layout.Rooms)
            {
                if (room.Kind != RoomKind.Combat) continue;
                var p = room.Center + new Vector3(-room.Size.x * 0.35f, 0.1f, -room.Size.y * 0.35f);
                motor.Teleport(p, Quaternion.LookRotation(room.Center - p));
                yield return new WaitForSeconds(1.5f);
                yield return Shot(dir, "2_combat_room"); yield return SamplePerf("2_combat_room");

                var all = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(e => !(e is BossBrain) && !e.IsDead).ToArray();
                var anchor = all.FirstOrDefault();
                var inRoom = anchor == null ? new EnemyBrain[0] : all.OrderBy(e => Vector3.Distance(e.transform.position, anchor.transform.position)).Take(3).ToArray();
                if (anchor != null)
                {
                    var look = anchor.transform.position + anchor.transform.forward * 5f + Vector3.up * 0.1f;
                    motor.Teleport(look, Quaternion.LookRotation(anchor.transform.position - look));
                    yield return new WaitForSeconds(0.3f);
                }
                if (inRoom.Length > 0) inRoom[0].GetComponent<Health>().ServerChill(10f);
                if (inRoom.Length > 1) inRoom[1].GetComponent<Health>().ServerMark(10f);
                if (inRoom.Length > 2) { inRoom[2].ServerStun(10f); inRoom[2].ServerTaunt(local.GetComponent<Health>(), 10f); }
                foreach (var e in inRoom) e.ServerStun(10f);
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "2a_status_tags");

                {
                    var row = new System.Collections.Generic.List<EnemyBrain>();
                    var affixes = new[] { EliteAffix.Warded, EliteAffix.Swift, EliteAffix.Frenzied, EliteAffix.Thorned, EliteAffix.Volatile, EliteAffix.Splitting };
                    var fwd = local.transform.forward; var side = local.transform.right;
                    for (int i = 0; i < affixes.Length; i++)
                    {
                        var e = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + fwd * 6f + side * ((i - 2.5f) * 1.6f), false);
                        if (e == null) continue;
                        e.ServerMakeElite(affixes[i]);
                        if (affixes[i] == EliteAffix.Frenzied) e.GetComponent<Health>().ServerSetFraction(0.4f);
                        e.ServerStun(8f);
                        row.Add(e);
                    }
                    var rager = DungeonDirector.Instance.ServerDebugSpawn("brute", local.transform.position + fwd * 8.5f, false);
                    if (rager != null) { rager.ServerEnrage(8f); rager.ServerStun(8f); row.Add(rager); }
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "2a_elite_looks");
                    foreach (var e in row) if (e != null && e.IsSpawned) e.NetworkObject.Despawn();
                }

                {
                    var sp5 = local.GetComponent<Flasks>();
                    if (sp5 != null) sp5.Rare.Value = 0;
                    if (sp5 != null && sp5.ServerGiveRare(Progression.RareItem.PhoenixTome))
                    {
                        sp5.ServerUseRare();
                        yield return new WaitForSeconds(1.6f);

                        var birdNow = Phoenix.All.LastOrDefault();
                        if (birdNow != null)
                        {
                            var lookTo = birdNow.transform.position - (local.transform.position + Vector3.up * 1.6f);
                            local.GetComponent<FirstPersonMotor>().Teleport(local.transform.position, Quaternion.LookRotation(new Vector3(lookTo.x, 0f, lookTo.z)));
                            local.GetComponent<FirstPersonMotor>().SetPitch(-Mathf.Atan2(lookTo.y, new Vector2(lookTo.x, lookTo.z).magnitude) * Mathf.Rad2Deg);
                            yield return new WaitForSeconds(0.25f);
                        }
                        yield return Shot(dir, "2a_phoenix");
                        sp5.ServerGiveRare(Progression.RareItem.Bloodfury);
                        yield return null;
                        yield return Shot(dir, "2a_rare_slot");
                        local.GetComponent<FirstPersonMotor>().SetPitch(0f);
                        sp5.ServerReset(); sp5.ServerStartingPouch();
                        foreach (var bird in Phoenix.All.ToArray()) if (bird != null && bird.IsSpawned) bird.NetworkObject.Despawn();
                    }
                }

                if (anchor != null)
                {
                    var close = anchor.transform.position + anchor.transform.forward * 2.2f + Vector3.up * 0.1f;
                    motor.Teleport(close, Quaternion.LookRotation(anchor.transform.position - close));
                    yield return new WaitForSeconds(0.25f);
                    anchor.GetComponent<Health>().ServerDamage(anchor.GetComponent<Health>().Max.Value * 0.15f, close, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.06f);
                    yield return Shot(dir, "2c_hit_impact");

                    {
                        var camT = Art.ViewCamera.Current != null ? Art.ViewCamera.Current.transform : local.transform;
                        var eye = camT.position;
                        var fwd = Vector3.ProjectOnPlane(camT.forward, Vector3.up).normalized;
                        var at = Art.Vfx.Floor(eye + fwd * 4.5f);
                        var right = Vector3.Cross(Vector3.up, fwd);
                        Art.Vfx.Flash(at + Vector3.up * 1.4f + right * -1.5f, new Color(1f, 0.6f, 0.25f), 6f, 10f, 1.5f);
                        Art.Vfx.Fireball(at + Vector3.up * 0.8f + right * 1.6f, 1.6f, new Color(1f, 0.5f, 0.15f));
                        Art.FxSprite.Scorch(at + right * 1.6f, 1.6f);
                        Art.FxSprite.MagicCircle(at, 1.8f, 3f, new Color(0.7f, 0.4f, 1f));
                        Art.Vfx.Smoke(at + right * -1.5f, 3, 0.8f, 2.5f);
                        Art.Vfx.HitImpact(at + Vector3.up * 1.2f, eye, 1f, new Color(1f, 0.9f, 0.6f));
                        yield return new WaitForSeconds(0.12f);
                        yield return Shot(dir, "2d_fx_sprites");
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "2d_fx_sprites_later");
                    }

                    local.ViewModelSwing(0.12f, 0.4f, 1f);
                    yield return new WaitForSeconds(0.2f);
                    yield return Shot(dir, "2d_swing_trail");

                    yield return new WaitForSeconds(0.6f);
                    Time.timeScale = 0.12f;

                    int cut = 0;
                    foreach (float side in new[] { 1f, -1f, 1f })
                    {
                        local.ViewModelSwing(Player.KnightKit.SwingWindup, Player.KnightKit.SwingStrike + 0.3f, side);
                        string label = cut == 2 ? "over" : side > 0 ? "fore" : "back";
                        for (int f = 0; f < 6; f++)
                        {
                            yield return new WaitForSeconds(0.05f);
                            yield return Shot(dir, "2e_swing_" + label + f);
                        }
                        cut++;
                        yield return new WaitForSeconds(0.02f);
                    }
                    Time.timeScale = 1f;

                    yield return new WaitForSeconds(8.3f);
                    yield return Shot(dir, "2e_idle_inspect");

                    var pclass = local.GetComponent<PlayerProgress>();
                    var was = pclass.ClassId.Value;
                    pclass.ClassId.Value = Classes.ClassId.Rogue;
                    yield return new WaitForSeconds(0.8f);
                    Time.timeScale = 0.12f;
                    foreach (float side in new[] { 1f, -1f })
                    {
                        local.ViewModelSwing(0.04f, 0.3f, side);
                        for (int f = 0; f < 4; f++)
                        {
                            yield return new WaitForSeconds(0.035f);
                            yield return Shot(dir, "2f_stab_" + (side > 0 ? "r" : "l") + f);
                        }
                        yield return new WaitForSeconds(0.3f);
                    }
                    Time.timeScale = 1f;

                    var casts = new (Classes.ClassId cls, Art.RigAction pose, string what)[]
                    {
                        (Classes.ClassId.Mage, Art.RigAction.Thrust, "wave"), (Classes.ClassId.Mage, Art.RigAction.Summon, "meteor"),
                        (Classes.ClassId.Cleric, Art.RigAction.Pray, "consecrate"), (Classes.ClassId.Cleric, Art.RigAction.Point, "aegis"),
                        (Classes.ClassId.Knight, Art.RigAction.Plant, "banner"), (Classes.ClassId.Knight, Art.RigAction.Roar, "warcry"),
                        (Classes.ClassId.Ranger, Art.RigAction.Draw, "volley"), (Classes.ClassId.Rogue, Art.RigAction.Vanish, "smoke"),
                        (Classes.ClassId.Rogue, Art.RigAction.Fan, "fan"), (Classes.ClassId.Flagellant, Art.RigAction.Lash, "chain"),
                        (Classes.ClassId.PlagueDoctor, Art.RigAction.Siphon, "expunge"), (Classes.ClassId.PlagueDoctor, Art.RigAction.Cast, "miasma"),
                    };
                    foreach (var (castCls, pose, what) in casts)
                    {
                        if (pclass.ClassId.Value != castCls)
                        {
                            pclass.ClassId.Value = castCls;
                            yield return new WaitForSeconds(1f);
                        }
                        Time.timeScale = 0.25f;
                        local.Gesture(pose, 0.8f);
                        yield return new WaitForSeconds(0.36f);
                        yield return Shot(dir, "2g_cast_" + castCls.ToString().ToLowerInvariant() + "_" + what);
                        Time.timeScale = 1f;
                        yield return new WaitForSeconds(0.9f);
                    }
                    pclass.ClassId.Value = was;
                    yield return new WaitForSeconds(0.6f);
                }

                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                {
                    if (!(e is BossBrain) && room.Contains(e.transform.position, 1f)) e.GetComponent<Health>().ServerDamage(1e6f, p);
                }
                yield return new WaitForSeconds(1.8f);
                yield return Shot(dir, "2b_loot");
                break;
            }

            var boss = layout.BossRoom;
            var bp = boss.Center + (layout.BossSpawn - boss.Center).normalized * -9f + Vector3.up * 0.1f;
            motor.Teleport(bp, Quaternion.LookRotation(layout.BossSpawn - bp));
            yield return new WaitForSeconds(2.4f);
            yield return Shot(dir, "3_boss_room"); yield return SamplePerf("3_boss_room");
            {
                var dd = DungeonDirector.Instance;
                var side = Vector3.Cross(Vector3.up, (layout.BossSpawn - bp).normalized);
                var row = bp + (layout.BossSpawn - bp).normalized * 5f;
                dd.ServerDebugPylon(row - side * 3f);
                var balS = dd.ServerDebugEngine(ArenaEngine.Kind.Ballista, row - side * 1f, Vector3.zero);
                var brS = dd.ServerDebugEngine(ArenaEngine.Kind.Brazier, row + side * 1f, Vector3.zero);
                var wiS = dd.ServerDebugEngine(ArenaEngine.Kind.Winch, row + side * 3f, row + side * 3f + (layout.BossSpawn - bp).normalized * 4f);
                if (brS != null) brS.Lit.Value = true;
                motor.SetPitch(-6f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "3b_arena_devices");
                motor.SetPitch(0f);
            }

            motor.Teleport(bp, Quaternion.LookRotation(bp - layout.BossSpawn));
            yield return new WaitForSeconds(0.5f);
            yield return Shot(dir, "4_boss_room_back");

            if (layout.FlameTraps.Count > 0)
            {
                var trap = layout.FlameTraps[0];
                var along = Vector3.Cross(trap.Across, Vector3.up);
                var tp = trap.At + along * 4f + Vector3.up * 0.1f;
                motor.Teleport(tp, Quaternion.LookRotation(trap.At - tp));
                for (int w = 0; w < 120 && !FlameJet.Lit(trap.Phase, Pendulum.Clock + 0.2); w++) yield return new WaitForSeconds(0.05f);
                yield return new WaitForSeconds(0.35f);
                yield return Shot(dir, "1j_flame_trap");

                DungeonDirector.Instance.ChokedJets.Value |= 1UL;
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "1j6_vent_choked");
                DungeonDirector.Instance.ChokedJets.Value = 0;
            }

            var shotPlate = FindObjectsByType<SpikeTrap>(FindObjectsSortMode.None).FirstOrDefault();
            if (shotPlate != null)
            {
                var pp = shotPlate.transform.position;

                var tp = pp - shotPlate.transform.forward * (SpikeTrap.Length / 2f + SpikeTrap.PlateLength + 1.6f) + Vector3.up * 0.1f;
                motor.Teleport(tp, Quaternion.LookRotation(Flat3(shotPlate.transform.forward)));
                motor.SetPitch(30f);
                shotPlate.Hidden.Value = false;
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1j2_spike_plate");
                shotPlate.Hidden.Value = true;
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1j3_spike_plate_hidden");
                shotPlate.Hidden.Value = false;
                shotPlate.Jammed.Value = true;
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "1j5_spike_jammed");
                shotPlate.Jammed.Value = false;
                Art.SnareNet.Spawn(pp, Player.RangerKit.SnareRadius, 3f);
                yield return new WaitForSeconds(0.45f);
                yield return Shot(dir, "1j4_snare_net");
                motor.SetPitch(0f);
                yield return new WaitForSeconds(0.2f);
            }

            {
                var cellar = layout.Rooms.FirstOrDefault(r => r.Cellar);
                if (cellar != null)
                {
                    var hs = cellar.HatchSpot;
                    var hp = hs + new Vector3(2.4f, 0.1f, 1.2f);
                    motor.Teleport(hp, Quaternion.LookRotation(Flat3(hs - hp)));
                    motor.SetPitch(38f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "1q_cellar_hatch");
                    var cc = cellar.CellarCenter;
                    var ci = cc + new Vector3(-DungeonLayout.CellarSize * 0.38f, 0.1f, -DungeonLayout.CellarSize * 0.38f);
                    motor.Teleport(ci, Quaternion.LookRotation(Flat3(cc - ci)));
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "1q2_cellar_inside");
                    motor.SetPitch(0f);
                }
                var spot = layout.PlayerSpawnFor(local.OwnerClientId);
                var fwd = local.transform.forward;
                motor.Teleport(spot, Quaternion.LookRotation(Flat3(fwd)));
                yield return new WaitForSeconds(0.3f);
                var ddS = DungeonDirector.Instance;
                var rift = ddS.ServerDebugRift(spot + Flat3(fwd) * 4f + Vector3.up * 1.2f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "1s_soul_rift");
                if (rift != null && rift.IsSpawned) rift.NetworkObject.Despawn();
                var startRoom = layout.Rooms.OrderBy(r => (r.Center - spot).sqrMagnitude).First();
                int before = EnemyBrain.All.Count;
                ddS.ServerErupt(startRoom);
                yield return null;
                var first = EnemyBrain.All.Skip(before).FirstOrDefault(b => b != null);
                if (first != null)
                {
                    var fp = first.transform.position;
                    var from = spot;
                    var toFoe = Flat3(fp - from);
                    if (toFoe.magnitude > 4.5f) from = fp - toFoe.normalized * 4.5f;
                    motor.Teleport(from + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(fp - from)));
                }
                yield return new WaitForSeconds(0.35f);
                yield return Shot(dir, "1t_spawn_tell");
                yield return new WaitForSeconds(0.7f);
                yield return Shot(dir, "1t2_spawn_emerging");
                foreach (var b in EnemyBrain.All.Skip(before).ToList()) if (b != null && b.IsSpawned) b.NetworkObject.Despawn();
            }

            var champ = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(e => e.IsChampion && !e.IsDead);
            if (champ != null)
            {
                champ.ServerStun(30f);
                champ.ServerAddThreat(local.NetworkObjectId, 60f);
                var cp = champ.transform.position + champ.transform.forward * 4f + Vector3.up * 0.1f;
                motor.Teleport(cp, Quaternion.LookRotation(champ.transform.position - cp));
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "1k_champion");
            }

            var wheelS = FindObjectsByType<FateWheel>(FindObjectsSortMode.None).FirstOrDefault();
            if (wheelS != null)
            {
                var wp = wheelS.transform.position + wheelS.transform.forward * 4.5f + Vector3.up * 0.1f;
                motor.Teleport(wp, Quaternion.LookRotation(wheelS.transform.position + Vector3.up * 1.2f - wp - Vector3.up * 1.6f));
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "1l_wheel_of_fate");
            }

            var relS = Reliquary.Current;
            if (relS != null)
            {
                var rp = relS.transform.position + new Vector3(1.8f, 0.1f, 1.8f);
                motor.Teleport(rp, Quaternion.LookRotation(relS.transform.position + Vector3.up * 0.4f - rp - Vector3.up * 1.6f));
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "1m_reliquary");
            }

            {
                var lectern = FindObjectsByType<LorePage>(FindObjectsSortMode.None).FirstOrDefault();
                if (lectern != null)
                {
                    var lpp = lectern.transform.position - lectern.transform.forward * 1.6f + Vector3.up * 0.1f;
                    motor.Teleport(lpp, Quaternion.LookRotation(lectern.transform.position - lpp));
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "1o_lectern");
                    lectern.DebugRead();
                    yield return null;
                    yield return Shot(dir, "1o_journal_page");
                }
                var lever = FindObjectsByType<Lever>(FindObjectsSortMode.None).FirstOrDefault();
                if (lever != null)
                {
                    var lp = lever.transform.position + lever.transform.forward * 2.2f + Vector3.up * 0.1f;
                    motor.Teleport(lp, Quaternion.LookRotation(lever.transform.position + Vector3.up * 1.3f - lp - Vector3.up * 1.6f));
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "1n_vault_lever");
                }
                var bossNow = BossBrain.Active;
                if (bossNow != null && !bossNow.IsDead)
                {
                    var bpos = bossNow.transform.position;
                    var bfrom = bpos + (layout.BossRoom.Center - bpos).normalized * 8f + Vector3.up * 0.1f;
                    if ((bfrom - bpos).sqrMagnitude < 4f) bfrom = bpos + Vector3.back * 8f + Vector3.up * 0.1f;
                    motor.Teleport(bfrom, Quaternion.LookRotation(Vector3.ProjectOnPlane(bpos - bfrom, Vector3.up)));
                    yield return new WaitForSeconds(0.3f);
                    bossNow.Health.ServerDamage(1e6f, bossNow.transform.position);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "4b_boss_falls");
                    yield return new WaitForSeconds(0.7f);
                    var ex = DungeonDirector.ExitPosition;
                    var ep = ex + (layout.BossRoom.Center - ex).normalized * 7f + Vector3.up * 0.1f;
                    if ((ep - ex).sqrMagnitude < 1f) ep = ex + Vector3.back * 7f + Vector3.up * 0.1f;
                    motor.Teleport(ep, Quaternion.LookRotation(ex - ep));
                    yield return new WaitForSeconds(7f);
                    yield return Shot(dir, "4c_exit_portal");
                }
            }

            var shotFeatures = new System.Collections.Generic.HashSet<RoomFeature>(layout.Rooms.Select(r => r.Feature));

            DungeonDirector.Instance.ServerDebugStartFloor(3);
            yield return new WaitForSeconds(2.5f);
            var deepRoom = DungeonDirector.Layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Combat);
            if (deepRoom != null)
            {
                var df = deepRoom.Center + new Vector3(-deepRoom.Size.x * 0.4f, 0.1f, -deepRoom.Size.y * 0.4f);
                motor.Teleport(df, Quaternion.LookRotation(deepRoom.Center - df));
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "5_floor4_deeper");
            }

            foreach (int bd in new[] { 3, 5, 7 })
            {
                DungeonDirector.Instance.ServerDebugStartFloor(bd);
                yield return new WaitForSeconds(2.5f);
                var db = BossBrain.Active;
                if (db == null || (db.DashKind != BossBrain.DashStyle.Leap && db.DashKind != BossBrain.DashStyle.Blink)) continue;
                db.Dormant = false;
                var dbp = db.transform.position;
                var dfw = Flat3(db.transform.forward);
                var stand = dbp + dfw * 11f;
                if (UnityEngine.AI.NavMesh.SamplePosition(stand, out var dHit, 3f, UnityEngine.AI.NavMesh.AllAreas)) stand = dHit.position;
                motor.Teleport(stand + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(dbp - stand)));
                db.ServerAddThreat(local.NetworkObjectId, 100f);
                yield return new WaitForSeconds(0.6f);
                string bn = db.GetType().Name.Replace("Brain", "");
                bool began = db.ServerBossDash();
                Debug.Log("[Shots] " + bn + " dash " + db.DashKind + " began " + began);
                yield return new WaitForSeconds(EnemyBrain.BossDashTell * 0.6f);
                yield return Shot(dir, "3d_" + bn + "_dash_tell");
                yield return new WaitForSeconds(EnemyBrain.BossDashTell * 0.4f + 0.35f);
                yield return Shot(dir, "3d_" + bn + "_dash_after");
                if (db.DashKind == BossBrain.DashStyle.Leap)
                {
                    yield return new WaitForSeconds(1.5f);
                    var rp = db.transform.position + Flat3(db.transform.forward) * 2.5f;
                    motor.Teleport(rp + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(db.transform.position - rp)));
                    motor.SetPitch(20f);
                    db.ServerRepulse();
                    yield return new WaitForSeconds(BossBrain.RepulseTell * 0.6f);
                    yield return Shot(dir, "3d_repulse_tell");
                    motor.SetPitch(0f);
                }
                local.GetComponent<Health>().ServerSetFraction(1f);
            }

            for (int depth = 2; depth <= DungeonDirector.AbyssDepth; depth += 2)
            {
                DungeonDirector.Instance.ServerDebugStartFloor(depth);
                yield return new WaitForSeconds(2.5f);
                var l = DungeonDirector.Layout;

                var wardenS = BossBrain.Active;
                if (wardenS != null)
                {
                    var wv = wardenS.transform.position + wardenS.transform.forward * 7f + Vector3.up * 0.1f;
                    motor.Teleport(wv, Quaternion.LookRotation(wardenS.transform.position - wv));
                    motor.SetPitch(-8f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "3w_warden_floor" + (depth + 1));
                    motor.SetPitch(0f);
                }

                foreach (var room in l.Rooms)
                {
                    if (room.Feature == RoomFeature.None || !shotFeatures.Add(room.Feature)) continue;
                    var fromF = room.Center + new Vector3(-room.Size.x * 0.42f, 0.1f, -room.Size.y * 0.42f);
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (!(e is BossBrain) && room.Contains(e.transform.position, 1f)) e.GetComponent<Health>().ServerDamage(1e6f, fromF);
                    motor.Teleport(fromF, Quaternion.LookRotation(room.Center - fromF));
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "1c_feature_" + room.Feature + "_floor" + (depth + 1));
                    if (room.Balconies.Count > 0)
                    {
                        var d = DungeonLayout.Dir[room.Balconies[0]];
                        bool alongX = room.Balconies[0] == 0 || room.Balconies[0] == 2;
                        var deck = room.Center + new Vector3(d.x, 0f, d.y) * ((alongX ? room.Size.y : room.Size.x) / 2f - 1.6f) + Vector3.up * (DungeonLayout.BalconyHeight + 0.1f);
                        motor.Teleport(deck, Quaternion.LookRotation(room.Center - deck - Vector3.up * 2f));
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, "1c_feature_Gallery_balcony");
                    }
                }

                if (depth == 2)
                {
                    var oathSr = l.StartRoom;
                    var pa = oathSr.Center + Vector3.left * 3f;
                    var pb = oathSr.Center + Vector3.right * 3f;
                    var staged = DungeonDirector.Instance.ServerDebugOath(pa, pb, oathSr.Center + Vector3.forward * 4f);
                    var view = oathSr.Center + Vector3.back * 4.5f + Vector3.up * 0.1f;
                    motor.Teleport(view, Quaternion.LookRotation(oathSr.Center - view));
                    motor.SetPitch(22f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "1d_oath_plates");
                    motor.SetPitch(0f);
                    if (staged != null && staged.IsSpawned) staged.NetworkObject.Despawn();
                    foreach (var st in Carryable.All.OfType<OathStone>().ToList()) if (st != null && st.IsSpawned) st.NetworkObject.Despawn();

                    var napAt = oathSr.Center + Vector3.right * 3.6f + Vector3.forward * 3.2f;
                    var nap = DungeonDirector.Instance.ServerDebugShaftCat(napAt);
                    var napView = napAt + new Vector3(-1.4f, 0.1f, -1.4f);
                    motor.Teleport(napView, Quaternion.LookRotation(napAt - napView));
                    motor.SetPitch(38f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "1d_shaft_cat");
                    motor.SetPitch(0f);
                    if (nap != null && nap.IsSpawned) nap.NetworkObject.Despawn();
                    UI.GameHud.RoomCleared(true);
                    DungeonDirector.Instance.ServerDebugEvent(FloorEvent.Gilded);
                    UI.StatusEffects.DebugHover = 0;
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot(dir, "1d_room_cleared_event");
                    UI.StatusEffects.DebugHover = -1;
                    DungeonDirector.Instance.ServerDebugEvent(FloorEvent.None);
                }

                var oathRoom = l.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Oath);
                if (oathRoom != null && oathRoom.FeatureSpots.Count >= 4)
                {
                    var ofrom = oathRoom.FeatureSpots[2] + (oathRoom.FeatureSpots[2] - oathRoom.FeatureSpots[3]).normalized * 1.5f + Vector3.up * 0.1f;
                    motor.Teleport(ofrom, Quaternion.LookRotation(oathRoom.FeatureSpots[3] - ofrom));
                    motor.SetPitch(12f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "1d_oath_room_floor" + (depth + 1));
                    motor.SetPitch(0f);
                }
                foreach (var room in l.Rooms)
                {
                    if (room.Kind != RoomKind.Combat) continue;
                    var from = room.Center + new Vector3(-room.Size.x * 0.4f, 0.1f, -room.Size.y * 0.4f);
                    motor.Teleport(from, Quaternion.LookRotation(room.Center - from));
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "5_floor" + (depth + 1));
                    if (DungeonDirector.Act(depth) == 1)
                    {
                        DungeonDirector.Instance.ServerDebugTide();
                        yield return new WaitForSeconds(1.5f);
                        UI.StatusEffects.DebugHover = 0;
                        yield return Shot(dir, "5_floor3_mire");
                        UI.StatusEffects.DebugHover = -1;
                    }

                    if (DungeonBuilder.ThemeSpots.Count > 0)
                    {
                        var (tat, tin) = DungeonBuilder.ThemeSpots[DungeonBuilder.ThemeSpots.Count / 2];
                        var tfrom = tat + tin * 3.4f + Vector3.up * 0.1f;
                        motor.Teleport(tfrom, Quaternion.LookRotation(-tin));
                        motor.SetPitch(14f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "5_floor" + (depth + 1) + "_dressing");
                        motor.SetPitch(0f);
                        motor.Teleport(from, Quaternion.LookRotation(room.Center - from));
                        yield return new WaitForSeconds(0.3f);
                    }

                    foreach (var type in new[] { typeof(GhoulBrain), typeof(BruteBrain), typeof(NecromancerBrain), typeof(WraithBrain), typeof(ShieldbearerBrain), typeof(HoarderBrain), typeof(GargoyleBrain), typeof(PlaguebearerBrain), typeof(FrostWightBrain), typeof(HexerBrain), typeof(EntlingBrain), typeof(OrbweaverBrain), typeof(ChoirAcolyteBrain), typeof(AbyssEyeBrain), typeof(BonePiperBrain), typeof(CantorBrain) })
                    {
                        var e = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).FirstOrDefault(b => b.GetType() == type && !b.IsDead);
                        if (e == null) continue;
                        e.ServerStun(30f);
                        var ep = e.transform.position + e.transform.forward * 3.2f + Vector3.up * 0.1f;
                        motor.Teleport(ep, Quaternion.LookRotation(e.transform.position - ep));
                        yield return new WaitForSeconds(0.5f);
                        yield return Shot(dir, "7_" + type.Name + "_floor" + (depth + 1));
                    }

                    if (depth == 6)
                    {
                        var sdeb = local.GetComponent<PlayerDebuffs>();
                        motor.Teleport(from, Quaternion.LookRotation(room.Center - from));
                        sdeb.ServerCleanse();
                        sdeb.ServerSilence(4f);
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "2b_silenced");
                        sdeb.ServerCleanse();
                        sdeb.ServerDaze(3f);
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "2b_dazed");
                        sdeb.ServerCleanse();

                        sdeb.ServerResetGrace();
                        sdeb.ServerRoot(4f);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "2b_rooted_ice");
                        sdeb.ServerCleanse();
                        sdeb.ServerHoldRoots(local.NetworkObjectId);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "2b_entangled");
                        sdeb.ServerReleaseRoots(local.NetworkObjectId);
                        sdeb.ServerPoison(4f, 0.1f);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "2b_poisoned");
                        sdeb.ServerCleanse();
                        sdeb.ServerCurse(4f, ulong.MaxValue);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "2b_cursed");
                        sdeb.ServerCleanse();
                        sdeb.ServerResetGrace();
                        sdeb.ServerMania(1.5f);
                        yield return new WaitForSeconds(0.5f);
                        yield return Shot(dir, "2b_mania");
                        sdeb.ServerCleanse();

                        var pouchS = local.GetComponent<Flasks>();
                        var lifeS = local.GetComponent<Health>();
                        lifeS.ServerSetFraction(0.4f);
                        pouchS.ServerAdd(Flasks.Kind.Health, 1);
                        pouchS.ServerDebugDrink(Flasks.Kind.Health);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "2c_potion_mend");
                        lifeS.ServerSetFraction(1f);
                        pouchS.ServerAdd(Flasks.Kind.Mana, 1);
                        pouchS.ServerDebugDrink(Flasks.Kind.Mana);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "2c_potion_draught");
                        yield return new WaitForSeconds(3f);
                        if (pouchS.ServerGiveRare(Progression.RareItem.Ironbark) && pouchS.ServerUseRare())
                        {
                            yield return new WaitForSeconds(1f);
                            yield return Shot(dir, "2c_ironbark");
                        }
                        yield return new WaitForSeconds(8f);
                        if (pouchS.ServerGiveRare(Progression.RareItem.Bloodfury) && pouchS.ServerUseRare())
                        {
                            yield return new WaitForSeconds(1f);
                            yield return Shot(dir, "2c_bloodfury");
                        }
                        sdeb.ServerResetGrace();
                        sdeb.ServerPoison(3f, 0.1f);
                        yield return new WaitForSeconds(0.6f);
                        sdeb.ServerCleanse();
                        yield return new WaitForSeconds(0.12f);
                        yield return Shot(dir, "2c_cleansed");
                    }

                    if (depth == 4)
                    {
                        var pFrom = room.Center + new Vector3(0f, 0.1f, -6f);
                        var piper = DungeonDirector.Instance.ServerDebugSpawn("piper", room.Center + new Vector3(0f, 0f, 3f), false) as BonePiperBrain;
                        if (piper != null)
                        {
                            piper.ServerStun(2f);
                            var close = piper.transform.position + Vector3.forward * -2.6f + Vector3.up * 0.1f;
                            motor.Teleport(close, Quaternion.LookRotation(piper.transform.position - close));
                            yield return new WaitForSeconds(0.6f);
                            yield return Shot(dir, "7_BonePiper_close");
                            yield return new WaitForSeconds(1.6f);
                            motor.Teleport(pFrom, Quaternion.LookRotation(piper.transform.position - pFrom));
                            float[] at = { 1.05f, 1.2f, 1.0f, 1.25f };
                            foreach (BonePiperBrain.Song sg in System.Enum.GetValues(typeof(BonePiperBrain.Song)))
                            {
                                piper.ServerBeginSong(sg);
                                yield return new WaitForSeconds(at[(int)sg]);
                                yield return Shot(dir, "7_BonePiper_" + sg);
                                yield return new WaitForSeconds(2.2f);
                            }
                            piper.GetComponent<Health>().ServerDamage(1e6f, piper.transform.position);
                        }
                    }

                    if (depth == 2)
                    {
                        var mournFrom = room.Center + Vector3.up * 0.1f;
                        var far = DungeonDirector.Instance.ServerDebugSpawnMourner(room.Center + new Vector3(-1.5f, 0f, 7f), Vector3.back);
                        var near = DungeonDirector.Instance.ServerDebugSpawnMourner(room.Center + new Vector3(1.4f, 0f, 2.6f), Vector3.back);
                        motor.Teleport(mournFrom, Quaternion.LookRotation(Vector3.forward));
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "7_MournerBrain_floor3");
                        foreach (var mn in new[] { far, near }) if (mn != null) mn.GetComponent<Health>().ServerDamage(1e6f, mn.transform.position);
                    }

                    if (depth == 2)
                    {
                        var tfromC = room.Center + Vector3.up * 0.1f;
                        motor.Teleport(tfromC, Quaternion.LookRotation(Vector3.forward));
                        var tm = DungeonDirector.Instance.ServerDebugTally(room.Center + Vector3.forward * 8f, stay: true);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "7_Tallyman_far");
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "7_Tallyman_near");
                        DungeonDirector.Instance.ServerDebugDismissTally();
                        yield return new WaitForSeconds(3f);
                    }

                    var archer = FindObjectsByType<ArcherBrain>(FindObjectsSortMode.None).FirstOrDefault();
                    if (archer != null)
                    {
                        archer.ServerStun(30f);
                        var ap = archer.transform.position + archer.transform.forward * 2.2f + Vector3.up * 0.1f;
                        motor.Teleport(ap, Quaternion.LookRotation(archer.transform.position - ap));
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "6_archer_closeup" + (depth + 1));
                    }
                    break;
                }
            }

            var someChest = FindObjectsByType<Chest>(FindObjectsSortMode.None).FirstOrDefault();
            if (someChest != null)
            {
                var cpos = someChest.transform.position;
                var side = someChest.transform.forward;
                foreach (var d in new[] { someChest.transform.forward, someChest.transform.right, -someChest.transform.right, -someChest.transform.forward })
                    if (!Physics.Raycast(cpos + Vector3.up, d, 2.8f)) { side = d; break; }
                var cp = cpos + side * 2.3f + Vector3.up * 0.1f;
                var flat = cpos - cp; flat.y = 0f;
                motor.Teleport(cp, Quaternion.LookRotation(flat));
                motor.SetPitch(28f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "8_chest");
                someChest.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(1f);
                yield return Shot(dir, "8b_chest_open");
                motor.SetPitch(0f);
            }
            var someUrn = FindObjectsByType<Breakable>(FindObjectsSortMode.None).FirstOrDefault();
            if (someUrn != null)
            {
                var up = someUrn.transform.position + (DungeonDirector.Layout.RoomAt(someUrn.transform.position, 2f)?.Center - someUrn.transform.position ?? Vector3.forward).normalized * 2.4f + Vector3.up * 0.1f;
                motor.Teleport(up, Quaternion.LookRotation(someUrn.transform.position - up));
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "8c_urns_barrels");
            }

            UI.PauseMenu.SetOpen(true);
            yield return null;
            yield return Shot(dir, "9_pause");
            UI.PauseMenu.DebugShowOptions(local.GetComponent<UI.PauseMenu>() ?? FindFirstObjectByType<UI.PauseMenu>());
            yield return null;
            yield return Shot(dir, "9c_options");
            UI.OptionsPanel.Tab = 1;
            yield return null;
            yield return Shot(dir, "9c_options_display");
            UI.OptionsPanel.Tab = 2;
            yield return null;
            yield return Shot(dir, "9c_options_audio");
            UI.OptionsPanel.Tab = 0;
            UI.PauseMenu.DebugShowControls(local.GetComponent<UI.PauseMenu>() ?? FindFirstObjectByType<UI.PauseMenu>());
            yield return null;
            yield return Shot(dir, "9c_controls");
            UI.PauseMenu.SetOpen(false);
            UI.RunSummary.DebugEpilogueAt = 12.5f;
            yield return null;
            yield return Shot(dir, "9d_epilogue");
            UI.RunSummary.DebugEpilogueAt = -1f;
            UI.PauseMenu.DebugShowGuide(local.GetComponent<UI.PauseMenu>() ?? FindFirstObjectByType<UI.PauseMenu>());
            yield return null;
            yield return Shot(dir, "9a_guide");
            UI.PauseMenu.DebugShowGuide(local.GetComponent<UI.PauseMenu>() ?? FindFirstObjectByType<UI.PauseMenu>(), 1);
            yield return null;
            yield return Shot(dir, "9a_guide_dungeon");
            UI.PauseMenu.DebugShowGuide(local.GetComponent<UI.PauseMenu>() ?? FindFirstObjectByType<UI.PauseMenu>(), 2);
            yield return null;
            yield return Shot(dir, "9a_guide_journal");
            {
                var drawn = new System.Collections.Generic.HashSet<string>();
                foreach (var e in EnemyBrain.All)
                {
                    if (e == null || e.IsDead || drawn.Count >= 8) continue;
                    string kind = e.GetType().Name;
                    if (UI.Bestiary.IndexOf(kind) < 0 || !drawn.Add(kind)) continue;
                    UI.Bestiary.See(kind);
                    UI.BestiarySketch.Capture(e, kind);
                }
                Debug.Log("[Smoke] bestiary sketches drawn: " + string.Join(", ", drawn));
                UI.PauseMenu.DebugShowGuide(local.GetComponent<UI.PauseMenu>() ?? FindFirstObjectByType<UI.PauseMenu>(), 3);
                yield return null;
                yield return Shot(dir, "9a_guide_bestiary");
            }
            UI.PauseMenu.SetOpen(false);

            shotsImmortal = false;
            foreach (var p in PlayerLife.All) p.Health.ServerDamage(1e6f, p.transform.position);
            yield return new WaitForSeconds(1f);
            yield return Shot(dir, "9b_run_summary");

            Debug.Log("[Smoke] screenshots done");
            Application.Quit(0);
        }

        public void BossTest(string dir, NetworkLauncher launcher) => StartCoroutine(BossSequence(dir, launcher));

        public void Portraits(string dir, NetworkLauncher launcher) => StartCoroutine(PortraitSequence(dir, launcher));

        public void Gallery(string dir, NetworkLauncher launcher) => StartCoroutine(GallerySequence(dir, launcher));

        private IEnumerator GallerySequence(string dir, NetworkLauncher launcher)
        {
            System.IO.Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(1f);
            launcher.StartHost();
            yield return new WaitForSeconds(2f);
            var local = NetworkPlayer.Local;
            var motor = local.GetComponent<FirstPersonMotor>();
            local.GetComponent<Health>().IncomingModifiers.Insert(0, (d, f) => 0f);
            for (float t = 0f; t < 5f && !DungeonDirector.InLobby; t += 0.2f) yield return new WaitForSeconds(0.2f);
            var dd = DungeonDirector.Instance;

            var cl = System.Environment.GetCommandLineArgs();
            int gp = System.Array.IndexOf(cl, "-galpart");
            string part = gp >= 0 && gp + 1 < cl.Length ? cl[gp + 1] : "sgrple";
            UI.GameHud.PhotoMode = true;
            if (part.Contains("s"))
            {
            dd.ServerDebugStartFloor(0);
            yield return new WaitForSeconds(4f);
            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (e != null && e.IsSpawned) e.ServerStun(60f);
            motor.SetPitch(75f);
            yield return new WaitForSeconds(0.6f);
            yield return Shot(dir, "self_lookdown");
            motor.SetPitch(0f);
            local.Rig?.PlayEmote(Art.Emote.Wave, 4f);
            yield return new WaitForSeconds(1.4f);
            yield return Shot(dir, "self_emote_wave");
            local.Rig?.PlayEmote(Art.Emote.Dance, 4f);
            yield return new WaitForSeconds(1.6f);
            yield return Shot(dir, "self_emote_dance");
            local.Rig?.PlayEmote(Art.Emote.None, 0f);
            yield return new WaitForSeconds(1f);
            }

            if (part.Contains("w"))
            {
                dd.ServerDebugStartFloor(2);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (foe != null && foe.IsSpawned) foe.ServerStun(90f);
                var wl = DungeonDirector.Layout;
                if (wl.Currents.Count > 0)
                {
                    var c = wl.Currents[0];
                    var along = Flat3(c.To - c.From).normalized;
                    var mid = Vector3.Lerp(c.From, c.To, 0.5f);
                    var eye = mid - along * 4.5f + new Vector3(-along.z, 0f, along.x) * 1.2f;
                    motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(mid - eye)));
                    motor.SetPitch(28f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "w_current");
                }
                if (wl.Vents.Count > 0)
                {
                    int vi = wl.Vents.FindIndex(v => v.At.y > -1f);
                    var vent = wl.Vents[vi >= 0 ? vi : 0];
                    var eye = vent.At + new Vector3(4.2f, 0f, 1.5f);
                    if (UnityEngine.AI.NavMesh.SamplePosition(eye, out var vh, 3f, UnityEngine.AI.NavMesh.AllAreas)) eye = vh.position;
                    motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(vent.At - eye)));
                    motor.SetPitch(12f);
                    for (float w = 0f; w < DungeonDirector.VentPeriod + 1f && DungeonDirector.StateOf(vent) != DungeonDirector.VentState.Warn; w += 0.05f) yield return new WaitForSeconds(0.05f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "w_vent_warn");
                    for (float w = 0f; w < 3f && DungeonDirector.StateOf(vent) != DungeonDirector.VentState.Burst; w += 0.02f) yield return new WaitForSeconds(0.02f);
                    yield return new WaitForSeconds(0.15f);
                    yield return Shot(dir, "w_vent_burst");
                }
                var wheel = FindObjectsByType<SluiceWheel>(FindObjectsSortMode.None).FirstOrDefault();
                if (wheel != null)
                {
                    var eye = wheel.transform.position + wheel.transform.forward * 3.2f + wheel.transform.right * 0.8f;
                    motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(wheel.transform.position - eye)));
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "w_sluice");
                    dd.ServerOpenSluice();
                    yield return new WaitForSeconds(2.5f);
                    yield return Shot(dir, "w_sluice_draining");
                    motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(eye - wheel.transform.position)));
                    motor.SetPitch(15f);
                    yield return new WaitForSeconds(DungeonDirector.DrainFall);
                    yield return Shot(dir, "w_drained");
                    dd.ServerDebugSluiceAt(-1000.0);
                    yield return new WaitForSeconds(1f);
                }
                var iceAt = local.transform.position + local.transform.forward * 4f;
                dd.ServerDebugFreeze(iceAt, DungeonDirector.FlaskIceRadius);
                motor.SetPitch(30f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "w_ice");
                motor.SetPitch(0f);
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("h"))
            {
                foreach (int depth in new[] { 0, 3 })
                {
                    dd.ServerDebugStartFloor(depth);
                    yield return new WaitForSeconds(4f);
                    foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (foe != null && foe.IsSpawned) foe.ServerStun(60f);
                    int shot = 0;
                    foreach (var echo in FindObjectsByType<Art.RoomEcho>(FindObjectsSortMode.None))
                    {
                        if (shot >= 3) break;
                        var front = echo.transform.position + echo.transform.forward * 7.5f;
                        if (UnityEngine.AI.NavMesh.SamplePosition(front, out var nh, 3f, UnityEngine.AI.NavMesh.AllAreas)) front = nh.position;
                        motor.Teleport(front + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(echo.transform.position - front)));
                        motor.SetPitch(8f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "e_echo_d" + depth + "_" + shot);
                        shot++;
                    }
                    motor.SetPitch(0f);
                }
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("q"))
            {
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                var qFoes = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead).ToList();
                foreach (var foe in qFoes) foe.ServerStun(90f);
                var qp = local.GetComponent<PlayerProgress>();
                NetworkPlayer.DebugShowHands = true;
                var start = local.transform.position;
                var mark = qFoes.Count > 0 ? qFoes.OrderBy(f => Vector3.Distance(f.transform.position, start)).First().transform.position : start + local.transform.forward * 8f;
                var stand = mark + Flat3(start - mark).normalized * 7f;
                if (UnityEngine.AI.NavMesh.SamplePosition(stand, out var qh, 3f, UnityEngine.AI.NavMesh.AllAreas)) stand = qh.position;
                var facing = Flat3(mark - stand).normalized;
                motor.Teleport(stand + Vector3.up * 0.1f, Quaternion.LookRotation(facing));
                motor.SetPitch(10f);
                dd.ServerDropLoot(stand + facing * 2.2f + Vector3.up * 0.5f, LootKind.Heirloom, 1, settle: false);
                yield return new WaitForSeconds(1.4f);
                yield return Shot(dir, "q_casket");
                motor.SetPitch(2f);
                var qClass = qp.ClassId.Value;
                foreach (var cls in new[] { Classes.ClassId.Mage, Classes.ClassId.Ranger, Classes.ClassId.Rogue, Classes.ClassId.Knight, Classes.ClassId.Cleric, Classes.ClassId.Flagellant, Classes.ClassId.PlagueDoctor })
                {
                    foreach (var foe in qFoes) if (foe != null && foe.IsSpawned) foe.ServerStun(20f);
                    qp.ClassId.Value = cls;
                    qp.ServerResetWeapons();
                    yield return new WaitForSeconds(0.6f);
                    qp.ServerGiveWeapon(Classes.Weapons.Pack(Classes.Weapons.HeirloomId(cls), 0));
                    qp.ServerEquip(1);
                    yield return new WaitForSeconds(1.2f);
                    string qn = "q_" + cls.ToString().ToLowerInvariant();
                    yield return Shot(dir, qn + "_idle");
                    UI.Binds.BotSetPrimary(true);
                    yield return new WaitForSeconds(cls == Classes.ClassId.Mage ? 1.5f : 0.4f);
                    yield return Shot(dir, qn + "_held");
                    if (cls == Classes.ClassId.Ranger)
                    {
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, qn + "_reload");
                    }
                    UI.Binds.BotSetPrimary(false);
                    yield return new WaitForSeconds(0.12f);
                    yield return Shot(dir, qn + "_loose");
                    yield return new WaitForSeconds(0.6f);
                    local.GetComponent<Emotes>().DebugEmote(Art.Emote.Point);
                    yield return new WaitForSeconds(1.1f);
                    yield return Shot(dir, qn + "_third");
                    yield return new WaitForSeconds(1.4f);
                }
                qp.ServerResetWeapons();
                NetworkPlayer.DebugShowHands = false;
                var qRight = Vector3.Cross(Vector3.up, facing).normalized;
                var cam = Art.ViewCamera.Current;
                var showcase = new GameObject("CurioShowcase").transform;
                var eye = cam != null ? cam.transform : local.transform;
                showcase.SetPositionAndRotation(eye.position + eye.forward * 1.5f, Quaternion.LookRotation(-Flat3(eye.forward)));
                for (int i = 0; i < Curios.Count; i++)
                    Art.CharacterArt.BuildCurio(Art.MeshKit.Pivot(showcase, "C" + i, new Vector3((i - (Curios.Count - 1) * 0.5f) * 0.32f, 0.12f, 0f), new Vector3(0f, 25f, 0f)), (Curio)(i + 1), 1.15f);
                for (int i = 1; i <= 3; i++)
                    Art.CharacterArt.BuildKey(Art.MeshKit.Pivot(showcase, "K" + i, new Vector3((i - 2f) * 0.3f, -0.26f, 0f), new Vector3(0f, 0f, 70f)), (KeyKind)i, 1.1f);
                var showLight = new GameObject("ShowLight").AddComponent<Light>();
                showLight.transform.SetParent(showcase, false);
                showLight.transform.localPosition = new Vector3(0f, 0.6f, 0.8f);
                showLight.range = 4f;
                showLight.intensity = 2.5f;
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "q_curios");
                Destroy(showcase.gameObject);
                Chest qCoffer = null;
                var qSpot = Vector3.zero;
                foreach (var c in FindObjectsByType<Chest>(FindObjectsSortMode.None).Where(c => !c.Opened.Value && !c.Mimic.Value).OrderBy(c => Vector3.Distance(c.transform.position, stand)))
                {
                    var spot = c.transform.position + c.transform.forward * 2.4f + c.transform.right * 0.8f;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(spot, out var sh, 0.4f, UnityEngine.AI.NavMesh.AllAreas) || Physics.Linecast(sh.position + Vector3.up * 1.5f, c.transform.position + c.transform.forward * 0.6f + Vector3.up * 0.6f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                    qCoffer = c;
                    qSpot = sh.position;
                    break;
                }
                if (qCoffer != null)
                {
                    foreach (var (kind, label) in new[] { (KeyKind.Bone, "bone"), (KeyKind.Gilded, "gilded") })
                    {
                        qCoffer.ServerSetLock(kind);
                        motor.Teleport(qSpot + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(qCoffer.transform.position - qSpot)));
                        motor.SetPitch(28f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "q_coffer_" + label);
                    }
                    qCoffer.ServerSetLock(KeyKind.None);
                }
                var qCarrier = dd.ServerDebugSpawn("skeleton", stand + facing * 1.7f, false, calm: true);
                if (qCarrier != null)
                {
                    motor.Teleport(stand + Vector3.up * 0.1f, Quaternion.LookRotation(facing));
                    motor.SetPitch(16f);
                    qCarrier.ServerGiveKey(KeyKind.Iron);
                    qCarrier.transform.rotation = Quaternion.LookRotation(-facing);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "q_carrier");
                    qCarrier.NetworkObject.Despawn();
                }
                qp.ClassId.Value = qClass;
                NetworkPlayer.DebugShowHands = false;
                motor.SetPitch(0f);
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("b"))
            {
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) foe.ServerStun(150f);
                var bp = local.GetComponent<PlayerProgress>();
                var bPouch = local.GetComponent<Flasks>();
                var bCam = Art.ViewCamera.Current;
                var bEye = bCam != null ? bCam.transform : local.transform;
                motor.SetPitch(0f);
                yield return new WaitForSeconds(0.3f);
                for (int page = 0; page * 15 < Relics.Count; page++)
                {
                    var shelf = new GameObject("RelicShelf").transform;
                    shelf.SetPositionAndRotation(bEye.position + Flat3(bEye.forward) * 1.7f, Quaternion.LookRotation(-Flat3(bEye.forward)));
                    for (int i = 0; i < 15 && page * 15 + i < Relics.Count; i++)
                        Art.RelicArt.Build(Art.MeshKit.Pivot(shelf, "R" + i, new Vector3((2 - i % 5) * 0.42f, (1 - i / 5) * 0.42f, 0f), new Vector3(0f, -25f, 0f)), (Relic)(page * 15 + i));
                    var shelfLight = new GameObject("ShelfLight").AddComponent<Light>();
                    shelfLight.transform.SetParent(shelf, false);
                    shelfLight.transform.localPosition = new Vector3(0f, 0.5f, 1f);
                    shelfLight.range = 4f;
                    shelfLight.intensity = 2.5f;
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "b_relics_" + page);
                    Destroy(shelf.gameObject);
                }

                var cShow = new GameObject("NewCurios").transform;
                cShow.SetPositionAndRotation(bEye.position + Flat3(bEye.forward) * 0.9f, Quaternion.LookRotation(-Flat3(bEye.forward)));
                Art.CharacterArt.BuildCurio(Art.MeshKit.Pivot(cShow, "Mirror", new Vector3(0.16f, 0f, 0f), new Vector3(0f, -20f, 0f)), Curio.MirrorShard, 1.6f);
                Art.CharacterArt.BuildCurio(Art.MeshKit.Pivot(cShow, "Chalk", new Vector3(-0.16f, 0f, 0f), new Vector3(0f, 20f, 0f)), Curio.ChalkOfPassage, 1.6f);
                var cLight = new GameObject("CurioLight").AddComponent<Light>();
                cLight.transform.SetParent(cShow, false);
                cLight.transform.localPosition = new Vector3(0f, 0.4f, 0.6f);
                cLight.range = 3f;
                cLight.intensity = 2f;
                yield return new WaitForSeconds(0.4f);
                yield return Shot(dir, "b_curios_new");
                Destroy(cShow.gameObject);

                var tri = dd.ServerOfferRelics(local.transform.position + Flat3(bEye.forward) * 2.6f, settle: false, face: local.transform.position);
                if (tri != null)
                {
                    yield return new WaitForSeconds(1.6f);
                    motor.SetPitch(12f);
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot(dir, "b_triptych");
                    var mid = tri.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Slot1");
                    var focusAt = mid != null ? mid.position : tri.transform.position + Vector3.up;
                    var standTri = tri.transform.position + tri.transform.forward * 1.9f;
                    motor.Teleport(standTri + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(tri.transform.position - standTri)));
                    yield return new WaitForSeconds(0.3f);
                    var eyeAt = local.AimOrigin;
                    motor.SetPitch(Mathf.Atan2(eyeAt.y - focusAt.y, Flat3(focusAt - eyeAt).magnitude) * Mathf.Rad2Deg);
                    UI.GameHud.PhotoMode = false;
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "b_triptych_focus");
                    UI.GameHud.PhotoMode = true;
                    tri.ServerTake(bp, 1);
                    yield return new WaitForSeconds(0.45f);
                    yield return Shot(dir, "b_triptych_take");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "b_triptych_folded");
                }

                NetworkPlayer.DebugShowHands = true;
                motor.SetPitch(4f);
                var behind = dd.ServerDebugSpawn("skeleton", local.transform.position - local.transform.forward * 3.2f, false, calm: true);
                bPouch.CurioSlot.Value = 0;
                bPouch.ServerGiveCurio(Curio.MirrorShard);
                bPouch.ServerUseCurio(local.transform.position + local.transform.forward * 3f);
                yield return new WaitForSeconds(0.7f);
                yield return Shot(dir, "b_mirror_eye");
                var ahead = dd.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 5f, false, calm: true);
                yield return new WaitForSeconds(0.3f);
                if (ahead != null)
                {
                    var aheadHp = ahead.GetComponent<Health>();
                    var myCentre = local.GetComponent<Health>().Center;
                    var shotFrom = aheadHp.Center + (myCentre - aheadHp.Center).normalized * 0.8f;
                    Arrows.ServerFire(shotFrom, myCentre - shotFrom, 15f, Team.Players, ahead.NetworkObjectId, 14f);
                    yield return new WaitForSeconds(0.36f);
                    yield return Shot(dir, "b_mirror_reflect");
                }
                bPouch.MirrorUntil.Value = 0;
                NetworkPlayer.DebugShowHands = false;
                foreach (var f in new[] { behind, ahead }) if (f != null && f.IsSpawned) f.NetworkObject.Despawn();

                bPouch.CurioSlot.Value = 0;
                var bEyePos = local.transform.position + Vector3.up * 1.5f;
                Vector3 bWall = default, bFace = default;
                bool bFound = false;
                for (int a = 0; a < 16 && !bFound; a++)
                {
                    var d = Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward;
                    if (!Physics.Raycast(bEyePos, d, out var wh, 10f, ~0, QueryTriggerInteraction.Ignore) || wh.distance < 3.4f) continue;
                    if (Mathf.Abs(wh.normal.y) > 0.3f || wh.collider.GetComponentInParent<Health>() != null || wh.collider.GetComponentInParent<Interactable>() != null) continue;
                    bWall = wh.point;
                    bFace = Flat3(wh.normal).normalized;
                    bFound = true;
                }
                if (bFound)
                {
                    var chalkStand = new Vector3(bWall.x, local.transform.position.y, bWall.z) + bFace * 3.2f;
                    motor.Teleport(chalkStand + Vector3.up * 0.1f, Quaternion.LookRotation(-bFace));
                    motor.SetPitch(-4f);
                    yield return new WaitForSeconds(0.4f);
                    bPouch.ServerGiveCurio(Curio.ChalkOfPassage);
                    bPouch.ServerUseCurio(local.transform.position + Vector3.up * 1.5f - bFace * 3.2f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "b_chalk_draw");
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "b_chalk_door");
                }
                bPouch.CurioSlot.Value = 0;
                motor.SetPitch(0f);
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("n"))
            {
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                var nLife = local.GetComponent<PlayerLife>();
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead && (f.transform.position - local.transform.position).sqrMagnitude < 1600f))
                    foe.NetworkObject.Despawn();
                nLife.VeiledUntil = Time.time + 300f;
                UI.GameHud.PhotoMode = true;
                NetworkPlayer.DebugShowHands = false;
                motor.SetPitch(8f);
                yield return new WaitForSeconds(0.3f);
                var nFwd = Flat3(local.transform.forward);
                var nRight = Vector3.Cross(Vector3.up, nFwd);
                var nEye = local.transform.position + Vector3.up * 1.6f;
                var hub = local.transform.position + nFwd * 6f;
                var camp = new[] { ("skeleton", hub - nRight * 1.7f, false), ("skeleton", hub + nRight * 1.6f + nFwd * 0.5f, false), ("necromancer", hub + nFwd * 1.9f, false), ("ghoul", hub - nFwd * 0.9f + nRight * 0.2f, true) };
                var resters = new System.Collections.Generic.List<EnemyBrain>();
                foreach (var (kind, at, facesYou) in camp)
                {
                    var b = dd.ServerDebugSpawn(kind, at, false, true);
                    if (b == null) continue;
                    var face = facesYou ? local.transform.position - b.transform.position : hub - b.transform.position;
                    b.ServerDebugHold(face, 90f);
                    b.ServerRest(face);
                    resters.Add(b);
                }
                yield return new WaitForSeconds(1.6f);
                yield return Shot(dir, "n_rest_camp");
                var sitter = resters.FirstOrDefault(r => r != null && r.Resting.Value == RestPose.Sit);
                if (sitter != null)
                {
                    sitter.ServerDebugGlance(nEye, 8f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "n_rest_looks_up");
                }
                foreach (var r in resters) if (r != null && r.IsSpawned) r.NetworkObject.Despawn();

                var nWatch = dd.ServerDebugSpawn("skeleton", local.transform.position + nFwd * 3.4f, false, true);
                if (nWatch != null)
                {
                    nWatch.ServerDebugHold(nRight, 90f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "n_gaze_ahead");
                    nWatch.ServerDebugGlance(nEye, 8f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "n_gaze_turns");
                    nWatch.ServerDebugHold(-nFwd, 90f);
                    nWatch.ServerDebugPose(Art.RigAction.Alarm, 1.2f);
                    yield return new WaitForSeconds(0.35f);
                    yield return Shot(dir, "n_alarm");
                    yield return new WaitForSeconds(1.2f);
                    nWatch.ServerDebugPose(Art.RigAction.Point, 1.2f);
                    yield return new WaitForSeconds(0.45f);
                    yield return Shot(dir, "n_point");
                    yield return new WaitForSeconds(1f);
                    var nwh = nWatch.GetComponent<Health>();
                    nwh.ServerSetFraction(0.18f);
                    nWatch.ServerInvestigate(local.transform.position + nFwd * 3.4f + nRight * 7f, 6f);
                    yield return new WaitForSeconds(0.55f);
                    yield return Shot(dir, "n_limp_a");
                    yield return new WaitForSeconds(0.25f);
                    yield return Shot(dir, "n_limp_b");
                    nWatch.ServerDebugHold(local.transform.position - nWatch.transform.position, 90f);
                    yield return new WaitForSeconds(0.5f);
                    nwh.ServerDamage(1e6f, local.transform.position, local.NetworkObjectId);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "n_death_back");
                }
                nLife.VeiledUntil = 0f;
                motor.SetPitch(0f);
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("m"))
            {
                foreach (var cs in FindObjectsByType<UI.CharacterSelect>(FindObjectsSortMode.None)) cs.Close();
                var emProg = local.GetComponent<PlayerProgress>();
                var spawnAt = World.Lobby.SpawnFor(local.OwnerClientId);
                motor.Teleport(spawnAt + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                yield return new WaitForSeconds(1f);
                foreach (var cls in new[] { Classes.ClassId.Knight, Classes.ClassId.Mage, Classes.ClassId.Rogue, Classes.ClassId.Cleric })
                {
                    emProg.ClassId.Value = cls;
                    yield return new WaitForSeconds(1.2f);
                    for (int em = 1; em <= 12; em++)
                    {
                        var emote = (Art.Emote)em;
                        local.Rig?.PlayEmote(emote, 6f);
                        yield return new WaitForSeconds(emote == Art.Emote.Bow || emote == Art.Emote.Shrug ? 0.8f : 1.5f);
                        yield return Shot(dir, "m_" + cls.ToString().ToLowerInvariant() + "_" + emote.ToString().ToLowerInvariant());
                    }
                    local.Rig?.PlayEmote(Art.Emote.None, 0f);
                    yield return new WaitForSeconds(0.6f);
                }
            }

            if (part.Contains("c"))
            {
                yield return new WaitForSeconds(1.5f);
                foreach (var cs in FindObjectsByType<UI.CharacterSelect>(FindObjectsSortMode.None)) cs.Close();
                var spawn = World.Lobby.SpawnFor(local.OwnerClientId);
                foreach (float ahead in new[] { 10f, 13f, 16f, 19f })
                    foreach (float pitch in new[] { 0f, 25f })
                    {
                        var at = spawn + Vector3.forward * ahead;
                        if (Physics.Raycast(at + Vector3.up * 20f, Vector3.down, out var hit, 40f)) at = hit.point + Vector3.up * 0.1f;
                        motor.Teleport(at, Quaternion.LookRotation(Vector3.right));
                        motor.SetPitch(pitch);
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, "c_ahead" + ahead.ToString("F0") + "_p" + pitch.ToString("F0"));
                    }
                motor.SetPitch(0f);
            }

            if (part.Contains("k"))
            {
                var seenK = new System.Collections.Generic.HashSet<Centrepieces.Kind>();
                for (int depth = 0; depth < DungeonDirector.FloorsPerRun && seenK.Count < 5; depth++)
                {
                    dd.ServerDebugStartFloor(depth);
                    yield return new WaitForSeconds(3.5f);
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (e != null && e.IsSpawned && !(e is BossBrain)) e.NetworkObject.Despawn();
                    foreach (var rmK in DungeonDirector.Layout.Rooms)
                    {
                        var kk = Centrepieces.Of(rmK);
                        if (kk == Centrepieces.Kind.None || !seenK.Add(kk)) continue;
                        string probe = "";
                        foreach (var off in new[] { Vector3.zero, Vector3.right * 1.5f, Vector3.forward * 1.5f, Vector3.left * 3f })
                            probe += Physics.Raycast(rmK.Center + off + Vector3.up * 5f, Vector3.down, out var ph, 10f) ? " " + ph.collider.name + "@" + ph.point.y.ToString("F1") : " none";
                        Debug.Log("[Gallery] centrepiece " + kk + " room " + rmK.Id + " at " + rmK.Center + ", probe" + probe + ", me " + local.transform.position);
                        var cornerK = rmK.Center + new Vector3(rmK.Size.x * 0.36f, 0f, -rmK.Size.y * 0.36f);
                        motor.Teleport(Art.Vfx.Floor(cornerK + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(rmK.Center - cornerK)));
                        motor.SetPitch(8f);
                        yield return new WaitForSeconds(0.9f);
                        Debug.Log("[Gallery] centrepiece shot from " + local.transform.position + " cam " + (Art.ViewCamera.Current != null ? Art.ViewCamera.Current.transform.position.ToString() : "?") + " looking " + (Art.ViewCamera.Current != null ? Art.ViewCamera.Current.transform.forward.ToString() : "?"));
                        yield return Shot(dir, "k" + depth + "_" + kk);

                        if (kk == Centrepieces.Kind.Hearth)
                        {
                            var hearth = FindObjectsByType<HearthBrazier>(FindObjectsSortMode.None).OrderBy(x => Vector3.Distance(x.transform.position, rmK.Center)).FirstOrDefault();
                            if (hearth != null)
                            {
                                hearth.ServerLight();
                                var nearK = rmK.Center + Flat3(cornerK - rmK.Center).normalized * 4.5f;
                                motor.Teleport(Art.Vfx.Floor(nearK + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(rmK.Center - nearK)));
                                motor.SetPitch(10f);
                                yield return new WaitForSeconds(1.2f);
                                yield return Shot(dir, "k" + depth + "_" + kk + "_lit_near");
                            }
                        }
                    }
                }
                motor.SetPitch(0f);
            }

            if (part.Contains("y"))
            {
                var seenY = new System.Collections.Generic.HashSet<RoomFeature>();
                for (int tryY = 0; tryY < 14 && seenY.Count < 2; tryY++)
                {
                    dd.ServerDebugStartFloor(1 + tryY % 6);
                    yield return new WaitForSeconds(3.5f);
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (e != null && e.IsSpawned && !(e is BossBrain)) e.NetworkObject.Despawn();
                    foreach (var pitRoom in DungeonDirector.Layout.Rooms.Where(r => DungeonLayout.PitFloor(r.Feature)).ToList())
                    {
                        if (!seenY.Add(pitRoom.Feature)) continue;
                        var flights = DungeonLayout.PitStairs(pitRoom);
                        var topY = flights[0].high + new Vector3(1.6f, 0.1f, 0f);
                        motor.Teleport(topY, Quaternion.LookRotation(Vector3.left));
                        motor.SetPitch(24f);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "y_" + pitRoom.Feature + "_stair_top");
                        var rimY = new Vector3(pitRoom.Hollow.center.x, 0.1f, pitRoom.Hollow.yMax + 1.2f);
                        motor.Teleport(rimY, Quaternion.LookRotation(Vector3.back));
                        motor.SetPitch(40f);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "y_" + pitRoom.Feature + "_across");
                        var floorY = new Vector3(pitRoom.Hollow.xMax - 1.5f, -DungeonLayout.PitDepth + 0.1f, pitRoom.Hollow.yMax - 1.5f);
                        motor.Teleport(floorY, Quaternion.LookRotation(Flat3(flights[1].low - floorY)));
                        motor.SetPitch(-12f);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "y_" + pitRoom.Feature + "_from_floor");
                    }
                }
                motor.SetPitch(0f);
            }

            if (part.Contains("u"))
            {
                dd.ServerDebugStartFloor(0);
                yield return new WaitForSeconds(4f);
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (e != null && e.IsSpawned && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);

                var uroom = DungeonDirector.Layout.Rooms.Where(rr => rr.Kind == RoomKind.Combat).OrderByDescending(rr => rr.Size.x * rr.Size.y).First();
                var ulong3 = uroom.Size.x >= uroom.Size.y ? Vector3.right : Vector3.forward;
                float ulen = Mathf.Max(uroom.Size.x, uroom.Size.y);
                var ustand = Art.Vfx.Floor(uroom.Center - ulong3 * ulen * 0.38f + Vector3.up * 2f) + Vector3.up * 0.1f;
                yield return new WaitForSeconds(1f);
                foreach (var ld in FindObjectsByType<LootDrop>(FindObjectsSortMode.None)) if (ld != null && ld.IsSpawned) ld.NetworkObject.Despawn();
                foreach (var gd in FindObjectsByType<GearDrop>(FindObjectsSortMode.None)) if (gd != null && gd.IsSpawned) gd.NetworkObject.Despawn();
                var ult = local.GetComponent<Ultimates>();
                var prog = local.GetComponent<PlayerProgress>();
                foreach (var (cls, nm, wait, pitch) in new[] { (Classes.ClassId.Ranger, "u_twin_wyrms", 0.75f, 0f), (Classes.ClassId.PlagueDoctor, "u_pandemic", 0.5f, 30f), (Classes.ClassId.Flagellant, "u_red_litany", 1.5f, 30f) })
                {
                    prog.ClassId.Value = cls;
                    yield return new WaitForSeconds(0.8f);
                    foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (e != null && e.IsSpawned) e.ServerStun(10f);
                    motor.Teleport(ustand, Quaternion.LookRotation(ulong3));
                    yield return new WaitForSeconds(0.4f);
                    motor.SetPitch(0f);
                    ult.ServerDebugCast(local.transform.position + local.transform.forward * 10f);
                    motor.SetPitch(pitch);
                    yield return new WaitForSeconds(wait);
                    yield return Shot(dir, nm);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, nm + "_b");
                    yield return new WaitForSeconds(6f);
                }
                motor.SetPitch(0f);
            }

            if (part.Contains("t"))
            {
                UI.GameHud.PhotoMode = false;
                dd.ServerDebugTutorial();
                yield return new WaitForSeconds(4f);
                var tl = DungeonDirector.Layout;
                for (int li = 0; li < DungeonLayout.TutorialRooms && tl != null; li++)
                {
                    var tutRoom = tl.Rooms[li];
                    if (li > 0)
                    {
                        motor.Teleport(tutRoom.Center + Vector3.back * (tutRoom.Size.y / 2f - 3f) + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                        motor.SetPitch(4f);
                        yield return new WaitForSeconds(1.6f);
                    }
                    yield return Shot(dir, "tut_" + li + "_" + (DungeonDirector.Lesson)li);
                    if (li == DungeonLayout.TutorialRooms - 1) break;
                    dd.ServerDebugMeetLesson();
                    yield return new WaitForSeconds(0.5f);
                    if (li == 0 || li == 7) yield return Shot(dir, "tut_" + li + "_met");
                }
                UI.GameHud.PhotoMode = true;
            }
            if (part.Contains("a"))
            {
                dd.ServerDebugStartFloor(0);
                yield return new WaitForSeconds(4f);
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (e != null && e.IsSpawned && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
                var stage = new GameObject("GalStage");
                stage.transform.position = new Vector3(4000f, 0f, -200f);
                var floorGo = Art.MeshKit.Part(stage.transform, "GalStageStructure", Art.MeshKit.Box(new Vector3(30f, 1f, 3000f)), Art.Mat.Flagstone, new Vector3(0f, -0.5f, 1490f));
                floorGo.AddComponent<BoxCollider>();
                var wallGo = Art.MeshKit.Part(stage.transform, "GalStageStructureWall", Art.MeshKit.Box(new Vector3(1f, 6f, 3000f)), Art.Mat.StoneWall, new Vector3(-9f, 3f, 1490f));
                wallGo.AddComponent<BoxCollider>();
                var surf = stage.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
                surf.collectObjects = Unity.AI.Navigation.CollectObjects.Children;
                surf.BuildNavMesh();
                var prog = local.GetComponent<PlayerProgress>();
                var along = Vector3.forward;
                var side = Vector3.right;
                var camGo = new GameObject("GalAbilityCam");
                var acam = camGo.AddComponent<Camera>();
                if (local.Camera != null) acam.CopyFrom(local.Camera);
                acam.depth = 100f; acam.nearClipPlane = 0.05f; acam.fieldOfView = 62f;
                camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
                camGo.SetActive(false);
                int station = 0;
                Vector3 astand = stage.transform.position;
                Health dummy = null;
                var extras = new System.Collections.Generic.List<Health>();
                void Call(object o, string m, params object[] args) =>
                    o.GetType().GetMethod(m, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(o, args);
                Health SpawnFoe(Vector3 at)
                {
                    var sk = dd.ServerDebugSpawn("skeleton", at, false);
                    if (sk == null) return null;
                    var h = sk.GetComponent<Health>();
                    h.ServerSetMax(50000f, refill: true);
                    sk.transform.rotation = Quaternion.LookRotation(-along);
                    sk.ServerStun(60f);
                    return h;
                }
                IEnumerator Ready(Classes.ClassId cls, int foes = 1)
                {
                    if (dummy != null && dummy.IsSpawned) dummy.NetworkObject.Despawn();
                    foreach (var x in extras) if (x != null && x.IsSpawned) x.NetworkObject.Despawn();
                    extras.Clear();
                    station++;
                    astand = stage.transform.position + along * (20f + station * 40f);
                    var lamp = new GameObject("GalLamp").AddComponent<Light>();
                    lamp.type = LightType.Point; lamp.color = new Color(1f, 0.78f, 0.55f); lamp.intensity = 2.2f; lamp.range = 18f;
                    lamp.transform.position = astand + side * 3f + Vector3.up * 4.5f + along * 3f;
                    prog.ClassId.Value = cls;
                    local.GetComponent<Health>().ServerSetFraction(1f);
                    local.GetComponent<Health>().Shield.Value = 0f;
                    yield return new WaitForSeconds(0.5f);
                    motor.Teleport(astand + Vector3.up * 0.05f, Quaternion.LookRotation(along));
                    motor.SetPitch(6f);
                    dummy = SpawnFoe(astand + along * 6f);
                    if (foes >= 3) { extras.Add(SpawnFoe(astand + along * 5f + side * 3f)); extras.Add(SpawnFoe(astand + along * 5f - side * 3f)); }
                    yield return new WaitForSeconds(0.6f);
                    foreach (var h in extras.Append(dummy)) if (h != null) h.GetComponent<EnemyBrain>().ServerStun(60f);
                }
                IEnumerator Snap(string nm, float wait, bool outside = true)
                {
                    if (!outside)
                    {
                        NetworkPlayer.DebugShowSelf = false;
                        NetworkPlayer.DebugShowHands = true;
                    }
                    yield return new WaitForSeconds(wait);
                    if (outside)
                    {
                        camGo.SetActive(true);
                        camGo.transform.position = astand + side * 5.2f - along * 2.2f + Vector3.up * 2.5f;
                        camGo.transform.LookAt(astand + along * 3f + Vector3.up * 1.0f);
                        yield return Shot(dir, "a_" + nm);
                        camGo.SetActive(false);
                    }
                    else
                    {
                        yield return null;
                        var vm = local.ViewModelRoot;
                        bool bodyShown = local.Rig != null && local.Rig.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly);
                        string vmText = vm == null ? "none" : (vm.gameObject.activeInHierarchy ? "shown" : "hidden") + " [" + string.Join(",", vm.Cast<Transform>().Select(t => t.name)) + "]";
                        Debug.Log("[Gallery] eye " + nm + " class " + prog.ClassId.Value + " view model " + vmText + ", own body " + (bodyShown ? "VISIBLE" : "shadows only"));
                        yield return Shot(dir, "a_" + nm + "_eye");
                        NetworkPlayer.DebugShowHands = false;
                        NetworkPlayer.DebugShowSelf = true;
                    }
                }
                Vector3 Eye() => local.Camera != null ? local.Camera.transform.position : local.transform.position + Vector3.up * 1.6f;
                Vector3 AimAt() => dummy != null ? dummy.Center : astand + along * 6f + Vector3.up;
                Vector3 AimDir() => (AimAt() - Eye()).normalized;
                NetworkPlayer.DebugShowSelf = true;
                var ultA = local.GetComponent<Ultimates>();

                yield return Ready(Classes.ClassId.Knight);
                var kk = local.GetComponent<KnightKit>();
                kk.ServerDebugSwing(local.transform.position + Vector3.up, along);
                yield return Snap("knight_swing_1", 0.04f);
                yield return Snap("knight_swing_2", 0.06f);
                yield return Ready(Classes.ClassId.Knight);
                local.ViewModelSwing(KnightKit.SwingWindup, KnightKit.SwingStrike + KnightKit.SwingRecovery, 1f);
                kk.ServerDebugSwing(local.transform.position + Vector3.up, along);
                yield return Snap("knight_swing", 0.2f, false);
                yield return Ready(Classes.ClassId.Knight);
                kk.DebugHoldBlock = true;
                yield return Snap("knight_block_1", 0.5f);
                Call(kk, "BlockFxRpc");
                yield return Snap("knight_block_2", 0.04f);
                kk.DebugHoldBlock = false;
                yield return Ready(Classes.ClassId.Knight);
                kk.ServerBash(local.transform.position + Vector3.up, along);
                yield return Snap("knight_bash_1", 0.08f);
                yield return Snap("knight_bash_2", 0.12f);
                yield return Ready(Classes.ClassId.Knight);
                kk.ServerBash(local.transform.position + Vector3.up, along);
                yield return Snap("knight_bash", 0.1f, false);
                yield return Ready(Classes.ClassId.Knight, 3);
                kk.ServerWarCry();
                yield return Snap("knight_warcry_1", 0.15f);
                yield return Snap("knight_warcry_2", 0.8f);
                yield return Ready(Classes.ClassId.Knight);
                ultA.ServerDebugCast(astand + along * 3f);
                yield return Snap("ult_knight_1", 0.35f);
                yield return Snap("ult_knight_2", 1.6f);

                yield return Ready(Classes.ClassId.Cleric);
                var ck = local.GetComponent<ClericKit>();
                Call(ck, "SmiteRpc", Eye(), AimDir());
                yield return Snap("cleric_smite_1", 0.08f);
                yield return Snap("cleric_smite_2", 0.16f);
                yield return Ready(Classes.ClassId.Cleric);
                local.ViewModelCast(false);
                Call(ck, "SmiteRpc", Eye(), AimDir());
                yield return Snap("cleric_smite", 0.1f, false);
                yield return Ready(Classes.ClassId.Cleric);
                ck.ServerConsecrate(astand + along * 3f);
                yield return Snap("cleric_consecrate_1", 0.1f);
                yield return Snap("cleric_consecrate_2", 0.9f);
                yield return Ready(Classes.ClassId.Cleric);
                ck.ServerAegis();
                yield return Snap("cleric_aegis_1", 0.12f);
                yield return Snap("cleric_aegis_2", 0.45f);
                yield return Ready(Classes.ClassId.Cleric);
                ck.ServerAegis();
                yield return Snap("cleric_aegis", 0.2f, false);
                yield return Ready(Classes.ClassId.Cleric);
                if (dummy != null) ck.DebugBeamTarget = dummy.NetworkObjectId;
                yield return Snap("cleric_beam", 0.7f);
                ck.DebugBeamTarget = 0;
                yield return Ready(Classes.ClassId.Cleric);
                ultA.ServerDebugCast(AimAt());
                yield return Snap("ult_cleric_1", 0.35f);
                yield return Snap("ult_cleric_2", 0.5f);

                yield return Ready(Classes.ClassId.Flagellant);
                var fk = local.GetComponent<FlagellantKit>();
                fk.ServerSwing(local.transform.position + Vector3.up, along, 1f);
                yield return Snap("flag_swing", 0.08f);
                yield return Ready(Classes.ClassId.Flagellant);
                local.ViewModelSwing(FlagellantKit.SwingWindup, FlagellantKit.SwingStrike + FlagellantKit.SwingRecovery, 1f);
                fk.ServerSwing(local.transform.position + Vector3.up, along, 1f);
                yield return Snap("flag_swing", 0.24f, false);
                yield return Ready(Classes.ClassId.Flagellant);
                for (int i = 0; i < 2; i++) { fk.ServerSwing(local.transform.position + Vector3.up, along, i % 2 == 0 ? 1f : -1f); yield return new WaitForSeconds(0.7f); }
                fk.ServerSwing(local.transform.position + Vector3.up, along, 1f);
                yield return Snap("flag_crash_1", 0.1f);
                yield return Snap("flag_crash_2", 0.6f);
                yield return Ready(Classes.ClassId.Flagellant);
                fk.ServerScourge();
                yield return Snap("flag_scourge_1", 0.07f);
                yield return Snap("flag_scourge_2", 0.12f);
                yield return Ready(Classes.ClassId.Flagellant);
                fk.ServerScourge();
                yield return Snap("flag_scourge", 0.08f, false);
                yield return Ready(Classes.ClassId.Flagellant);
                if (dummy != null) fk.ServerChain(dummy);
                yield return Snap("flag_chain_1", 0.1f);
                yield return Snap("flag_chain_2", 0.25f);
                yield return Ready(Classes.ClassId.Flagellant);
                Art.ClassFx.FlagLeapTrail(local.transform, 0.65f);
                motor.AddImpulse(along * 6f + Vector3.up * 7f);
                yield return Snap("flag_leap_1", 0.3f);
                yield return new WaitForSeconds(0.5f);
                fk.ServerLeapCrash(local.transform.position);
                yield return Snap("flag_leap_2", 0.1f);
                yield return Snap("flag_leap_3", 0.8f);
                yield return Ready(Classes.ClassId.Flagellant);
                ultA.ServerDebugCast(AimAt());
                yield return Snap("ult_flag_1", 0.7f);
                yield return Snap("ult_flag", 0.4f, false);
                yield return Snap("ult_flag_2", 5.4f);

                yield return Ready(Classes.ClassId.Rogue);
                var rk = local.GetComponent<RogueKit>();
                rk.ServerStab(local.transform.position + Vector3.up, along);
                yield return Snap("rogue_stab", 0.05f);
                yield return Ready(Classes.ClassId.Rogue);
                Call(rk, "FanRpc", Eye(), AimDir());
                yield return Snap("rogue_fan_1", 0.08f);
                yield return Snap("rogue_fan_2", 0.12f);
                yield return Ready(Classes.ClassId.Rogue);
                local.Gesture(Art.RigAction.Fan, 0.35f);
                Call(rk, "FanRpc", Eye(), AimDir());
                yield return Snap("rogue_fan", 0.1f, false);
                yield return Ready(Classes.ClassId.Rogue);
                var stepFrom = local.transform.position;
                motor.Teleport(astand + along * 4.6f + side * 0.4f, Quaternion.LookRotation(along));
                Call(rk, "StepFxRpc", stepFrom, astand + along * 4.6f + side * 0.4f);
                yield return Snap("rogue_step_1", 0.1f);
                yield return Snap("rogue_step_2", 0.45f);
                yield return Ready(Classes.ClassId.Rogue);
                rk.ServerSmoke();
                yield return Snap("rogue_smoke_1", 0.12f);
                yield return Snap("rogue_smoke_2", 0.5f);
                yield return Ready(Classes.ClassId.Rogue);
                if (dummy != null) Call(rk, "OpenerFxRpc", dummy.Center);
                yield return Snap("rogue_opener", 0.08f);
                yield return Ready(Classes.ClassId.Rogue);
                if (dummy != null) motor.Teleport(dummy.transform.position + along * 1.3f, Quaternion.LookRotation(-along));
                yield return new WaitForSeconds(0.2f);
                ultA.ServerDebugCast(AimAt(), dummy);
                yield return Snap("ult_rogue_1", 0.1f);
                yield return Snap("ult_rogue_2", 0.2f);

                yield return Ready(Classes.ClassId.PlagueDoctor);
                var pk = local.GetComponent<PlagueDoctorKit>();
                pk.ServerVial(Eye(), (AimAt() + Vector3.up * 1.2f - Eye()).normalized);
                yield return Snap("pd_vial_1", 0.15f);
                yield return Snap("pd_vial_2", 0.45f);
                yield return Snap("pd_vial_3", 1.0f);
                yield return Ready(Classes.ClassId.PlagueDoctor);
                local.ViewModelCast(false);
                pk.ServerVial(Eye(), (AimAt() + Vector3.up * 1.2f - Eye()).normalized);
                yield return Snap("pd_vial", 0.15f, false);
                yield return Ready(Classes.ClassId.PlagueDoctor);

                if (dummy != null)
                    for (int fs = 0; fs < 4; fs++) { dummy.ServerBlight(6f, 1f, local.NetworkObjectId); yield return new WaitForSeconds(0.55f); }
                pk.ServerExpunge(local.transform.position, out _);
                yield return Snap("pd_expunge_1", 0.25f);
                yield return Snap("pd_expunge_2", 0.35f);
                yield return Snap("pd_expunge_3", 0.5f);

                yield return Ready(Classes.ClassId.PlagueDoctor);
                if (dummy != null)
                    for (int fs = 0; fs < 4; fs++) { dummy.ServerBlight(6f, 1f, local.NetworkObjectId); yield return new WaitForSeconds(0.55f); }
                yield return Snap("pd_festering_1", 0.1f);
                if (dummy != null) pk.ServerSplash(dummy.transform.position);
                yield return Snap("pd_festering_2", 0.05f);
                yield return Ready(Classes.ClassId.PlagueDoctor);
                pk.ServerMiasma(astand + along * 6f);
                yield return Snap("pd_miasma_1", 0.5f);
                yield return Snap("pd_miasma_2", 1.5f);
                yield return Ready(Classes.ClassId.PlagueDoctor);
                Call(pk, "MaskRpc");
                yield return Snap("pd_mask_1", 0.3f);
                yield return Snap("pd_mask_2", 0.5f);
                yield return Ready(Classes.ClassId.PlagueDoctor, 3);
                ultA.ServerDebugCast(AimAt());
                yield return Snap("ult_pd_1", 0.3f);
                yield return Snap("ult_pd_2", 0.9f);

                yield return Ready(Classes.ClassId.Mage);
                var mk = local.GetComponent<MageKit>();
                mk.ServerBolt(Eye(), AimDir(), false);
                yield return Snap("mage_firebolt_1", 0.12f);
                yield return Snap("mage_firebolt_2", 0.2f);
                yield return Ready(Classes.ClassId.Mage);
                local.ViewModelCast(false);
                mk.ServerBolt(Eye(), AimDir(), false);
                yield return Snap("mage_firebolt", 0.12f, false);
                yield return Ready(Classes.ClassId.Mage);
                mk.ServerBolt(Eye(), AimDir(), true);
                yield return Snap("mage_frostbolt_1", 0.12f);
                yield return Snap("mage_frostbolt_2", 0.2f);
                yield return Ready(Classes.ClassId.Mage);
                local.ViewModelCast(true);
                mk.ServerBolt(Eye(), AimDir(), true);
                yield return Snap("mage_frostbolt", 0.12f, false);
                yield return Ready(Classes.ClassId.Mage);
                if (dummy != null) dummy.ServerChill(6f);
                yield return new WaitForSeconds(0.2f);
                mk.ServerBolt(Eye(), AimDir(), false);
                yield return Snap("mage_shatter", 0.33f);
                yield return Ready(Classes.ClassId.Mage);
                mk.ServerWave(along);
                yield return Snap("mage_wave", 0.3f);
                yield return Ready(Classes.ClassId.Mage);
                mk.ServerMeteor(astand + along * 6f);
                yield return Snap("mage_meteor_1", 0.3f);
                yield return Snap("mage_meteor_2", 0.7f);
                yield return Snap("mage_meteor_3", 0.45f);
                yield return Ready(Classes.ClassId.Mage, 3);
                ultA.ServerDebugCast(astand + along * 6f);
                yield return Snap("ult_mage_1", 1.2f);
                yield return Snap("ult_mage_2", 1.9f);

                yield return Ready(Classes.ClassId.Ranger);
                var rgk = local.GetComponent<RangerKit>();
                rgk.ServerShoot(Eye(), AimDir(), 1f);
                yield return Snap("ranger_full_draw", 0.08f);
                yield return Ready(Classes.ClassId.Ranger);
                rgk.ServerShoot(Eye(), AimDir(), 1f, true);
                yield return Snap("ranger_deadeye", 0.1f);
                yield return Ready(Classes.ClassId.Ranger);
                rgk.ServerSnareBurst(astand + along * 6f);
                yield return Snap("ranger_snare", 0.2f);
                yield return Ready(Classes.ClassId.Ranger);
                Call(rgk, "DisengageFxRpc");
                motor.AddImpulse(-along * 7f + Vector3.up * 5f);
                yield return Snap("ranger_disengage", 0.2f);
                yield return Ready(Classes.ClassId.Ranger);
                if (dummy != null) Call(rgk, "MarkFxRpc", dummy.Center);
                yield return Snap("ranger_mark", 0.12f);
                yield return Ready(Classes.ClassId.Ranger);
                Call(rgk, "VolleyRpc", astand + along * 6f);
                yield return Snap("ranger_volley_1", 0.4f);
                yield return Snap("ranger_volley_2", 0.7f);
                yield return Ready(Classes.ClassId.Ranger);
                ultA.ServerDebugCast(astand + along * 10f);
                yield return Snap("ult_ranger", 1.1f);

                yield return Ready(Classes.ClassId.Knight, 3);
                Art.ClassFx.Convergence(Art.Vfx.Floor(astand + along * 6f), UI.CharacterSelect.Accent(Classes.ClassId.Knight), UI.CharacterSelect.Accent(Classes.ClassId.Mage), Ultimates.ConvergeRadius);
                yield return Snap("convergence_1", 0.15f);
                yield return Snap("convergence_2", 0.35f);
                yield return Ready(Classes.ClassId.Knight);
                if (dummy != null && dummy.TryGetComponent<EnemyBrain>(out var embB))
                {
                    embB.ServerMakeElite(EliteAffix.Emberbound);
                    for (int ei = 0; ei < 4; ei++) embB.ServerDropEmber(astand + along * (3f + ei * 1.4f) + side * (ei % 2 == 0 ? 0.6f : -0.6f));
                }
                yield return Snap("emberbound", 1.2f);

                NetworkPlayer.DebugShowSelf = false;
                Destroy(camGo);
                motor.SetPitch(0f);
                if (dummy != null && dummy.IsSpawned) dummy.NetworkObject.Despawn();
                foreach (var x in extras) if (x != null && x.IsSpawned) x.NetworkObject.Despawn();
            }
            var key = new GameObject("GalleryKey").AddComponent<Light>();
            key.type = LightType.Point; key.range = 16f; key.intensity = 3.2f; key.color = new Color(1f, 0.92f, 0.8f);
            UnityEngine.Object.DontDestroyOnLoad(key.gameObject);
            IEnumerator Pose(EnemyBrain e, string name, float dist, bool both)
            {
                foreach (var (yaw, tag) in both ? new[] { (0f, "front"), (45f, "quarter") } : new[] { (25f, "front") })
                {
                    if (e == null || !e.IsSpawned) yield break;
                    e.ServerStun(30f);
                    var dir3 = Quaternion.Euler(0f, yaw, 0f) * Flat3(e.transform.forward).normalized;
                    var at = e.transform.position + dir3 * dist + Vector3.up * 0.1f;
                    motor.Teleport(at, Quaternion.LookRotation(Flat3(e.transform.position - at)));
                    key.transform.position = at + Vector3.up * 3f;
                    motor.SetPitch(dist > 5f ? -6f : 0f);
                    yield return new WaitForSeconds(0.7f);
                    Debug.Log("[Gallery] pose " + name + "_" + tag + " wanted " + dist.ToString("F1") + " m, camera at " + (Art.ViewCamera.Current != null ? Vector3.Distance(Art.ViewCamera.Current.transform.position, e.transform.position).ToString("F1") : "?") + " m, me at " + Vector3.Distance(local.transform.position, at).ToString("F1") + " m off the mark");
                    yield return Shot(dir, name + "_" + tag);
                }
                motor.SetPitch(0f);
            }

            for (int depth = 0; depth < DungeonDirector.FloorsPerRun && part.Contains("g"); depth++)
            {
                dd.ServerDebugStartFloor(depth);
                yield return new WaitForSeconds(3.5f);
                var boss = BossBrain.Active;
                if (boss == null) { Debug.Log("[Gallery] no guardian on depth " + depth); continue; }
                var inside = DungeonDirector.Layout.BossRoom.Center + Vector3.up * 0.1f;
                motor.Teleport(inside, Quaternion.LookRotation(Flat3(boss.transform.position - inside)));
                yield return new WaitForSeconds(8f);
                string nm = "g" + depth + "_" + boss.DisplayName.Replace(" ", "").Replace("'", "");

                float tall = 2f;
                foreach (var rr in boss.GetComponentsInChildren<Renderer>())
                    if (rr.enabled && !(rr is ParticleSystemRenderer)) tall = Mathf.Max(tall, rr.bounds.max.y - boss.transform.position.y);
                float size = Mathf.Clamp(tall * 1.2f, 3.6f, 7.5f);
                yield return Pose(boss, nm, size, true);
                Debug.Log("[Gallery] " + nm);
                boss.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, boss.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(3f);
            }

            IEnumerator Close(Transform t, string name, float dist)
            {
                if (t == null) yield break;
                var c = t.position;
                var fwd = Flat3(t.forward).sqrMagnitude > 0.01f ? Flat3(t.forward).normalized : Vector3.forward;

                var at = c + Quaternion.Euler(0f, 30f, 0f) * fwd * dist + Vector3.up * 0.1f;
                for (int k = 0; k < 8; k++)
                {
                    var side = Quaternion.Euler(0f, 30f + k * 45f, 0f) * fwd;
                    var cand = c + side * dist;
                    if (Physics.Linecast(c + Vector3.up * 1.2f, cand + Vector3.up * 1.6f, out var block, ~0, QueryTriggerInteraction.Ignore) && !block.collider.transform.IsChildOf(t)) continue;
                    if (!Physics.Raycast(cand + Vector3.up * 1f, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    at = cand + Vector3.up * 0.1f;
                    break;
                }
                motor.Teleport(at, Quaternion.LookRotation(Flat3(c - at)));
                key.transform.position = at + Vector3.up * 2.5f;
                motor.SetPitch(30f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, name);
            }
            for (int depth = 0; depth < DungeonDirector.FloorsPerRun && (part.Contains("r") || part.Contains("p")); depth += 2)
            {
                dd.ServerDebugStartFloor(depth);
                yield return new WaitForSeconds(3.5f);
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (e != null && e.IsSpawned && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(3.5f);
                key.intensity = 1.2f;
                var lay = DungeonDirector.Layout;
                int shotRooms = 0;
                for (int r = 0; r < lay.Rooms.Count && shotRooms < 6 && part.Contains("r"); r++)
                {
                    var rm = lay.Rooms[r];
                    if (rm.Kind == RoomKind.Boss) continue;
                    var corner = rm.Center + new Vector3(rm.Size.x * 0.38f, 0f, -rm.Size.y * 0.38f);
                    var floorAt = Art.Vfx.Floor(corner + Vector3.up * 2f);
                    motor.Teleport(floorAt + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(rm.Center - corner)));
                    key.transform.position = rm.Center + Vector3.up * 4f;
                    motor.SetPitch(6f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "r" + depth + "_" + r + "_" + rm.Kind + "_" + rm.Feature);
                    shotRooms++;
                }

                var arena = lay.Rooms.FirstOrDefault(rr => rr.Kind == RoomKind.Boss);
                if (arena != null && part.Contains("r"))
                {
                    if (BossBrain.Active != null) BossBrain.Active.ServerStun(20f);
                    var corner = arena.Center + new Vector3(arena.Size.x * 0.42f, 0f, -arena.Size.y * 0.42f);
                    motor.Teleport(Art.Vfx.Floor(corner + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(arena.Center - corner)));
                    key.transform.position = arena.Center + Vector3.up * 5f;
                    motor.SetPitch(-4f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "r" + depth + "_arena");
                }
                key.intensity = 3.2f;
                if (!part.Contains("p")) continue;
                string a = "p" + depth + "_";
                var kinds = new System.Collections.Generic.HashSet<Breakable.Kind>();
                foreach (var b in FindObjectsByType<Breakable>(FindObjectsSortMode.None))
                    if (b != null && kinds.Add(b.Type.Value)) yield return Close(b.transform, a + "break_" + b.Type.Value, 1.9f);

                int themeShots = 0;
                foreach (var (tat, tin) in DungeonBuilder.ThemeSpots.ToArray())
                {
                    if (themeShots >= 3) break;
                    var from = tat + tin.normalized * 3.6f + Vector3.up * 0.1f;
                    motor.Teleport(Art.Vfx.Floor(from + Vector3.up * 1.5f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(tat - from)));
                    key.transform.position = from + Vector3.up * 2.5f;
                    motor.SetPitch(14f);
                    yield return new WaitForSeconds(0.7f);
                    yield return Shot(dir, a + "theme_" + themeShots);
                    themeShots++;
                }
                int wallShots = 0;
                foreach (var (wat, win) in DungeonBuilder.WallPieceSpots.ToArray())
                {
                    if (wallShots >= 3) break;
                    var from = wat + win.normalized * 3.4f;
                    motor.Teleport(Art.Vfx.Floor(from + Vector3.up * 1.5f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(wat - from)));
                    key.transform.position = from + Vector3.up * 2.5f;
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(0.7f);
                    yield return Shot(dir, a + "wall_" + wallShots);
                    wallShots++;
                }
                bool staged = DungeonBuilder.Inscriptions.Count == 0 && DungeonBuilder.WallPieceSpots.Count > 0;
                if (staged)
                {
                    var (wat0, win0) = DungeonBuilder.WallPieceSpots[0];
                    var texts = DungeonBuilder.InscriptionsFor(0, 3);
                    DungeonBuilder.Inscriptions.Add((wat0 - win0.normalized * 0.65f + Vector3.up * 1.5f, win0.normalized, texts[depth % texts.Length]));
                }
                if (DungeonBuilder.Inscriptions.Count > 0)
                {
                    var (iat, iin, _) = DungeonBuilder.Inscriptions[0];
                    var from = iat + iin.normalized * 1.7f;
                    motor.Teleport(Art.Vfx.Floor(from + Vector3.up * 1.5f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(iat - from)));
                    key.transform.position = from + Vector3.up * 2.2f;
                    motor.SetPitch(0f);
                    UI.GameHud.PhotoMode = false;
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, a + "inscription");
                    UI.GameHud.PhotoMode = true;
                }
                if (staged) DungeonBuilder.Inscriptions.Clear();
                motor.SetPitch(0f);

                var seenKinds = new System.Collections.Generic.HashSet<int>();
                foreach (var (fat, fk) in DungeonBuilder.Furnished.ToArray())
                {
                    if (!seenKinds.Add(fk)) continue;
                    var rmF = DungeonDirector.Layout.Rooms.OrderBy(rr => (rr.Center - fat).sqrMagnitude).First();
                    var toward = Flat3(rmF.Center - fat).normalized;
                    var camAt = Art.Vfx.Floor(fat + toward * 2.8f + Vector3.up * 1.5f) + Vector3.up * 0.1f;
                    motor.Teleport(camAt, Quaternion.LookRotation(Flat3(fat - camAt)));
                    key.transform.position = camAt + Vector3.up * 2.2f;
                    motor.SetPitch(18f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, a + "furn" + fk);
                }
                Component Any<T>() where T : Component => FindObjectsByType<T>(FindObjectsSortMode.None).FirstOrDefault();
                foreach (var (c, nm, d) in new (Component, string, float)[] {
                    (Any<Chest>(), "chest", 2.6f), (Any<Sarcophagus>(), "sarcophagus", 3.2f), (Any<SideShrine>(), "sideshrine", 3f),
                    (Any<PrisonerCage>(), "cage", 3.2f), (Any<VigilCandle>(), "vigil", 2.2f), (Any<Chandelier>(), "chandelier", 4f),
                    (Any<LorePage>(), "lectern", 2.4f), (Any<FateWheel>(), "wheel", 3.5f), (Any<BloodAltar>(), "altar", 3f),
                    (Any<Fountain>(), "fountain", 4f), (Any<Portcullis>(), "portcullis", 4f), (Any<SpikeTrap>(), "spikes", 2.6f),
                    (Any<Lever>(), "lever", 2.2f), (Any<CrackedWall>(), "crackedwall", 3f), (Any<Reliquary>(), "reliquary", 2.4f), (Any<PuzzleRoom>(), "puzzle", 3.2f) })
                    if (c != null) yield return Close(c.transform, a + nm, d);
            }

            dd.ServerDebugStartFloor(4);
            yield return new WaitForSeconds(3.5f);

            var room = DungeonDirector.Layout.Rooms.Where(rr => rr.Kind == RoomKind.Combat).OrderByDescending(rr => (rr.Feature == RoomFeature.None ? 1000f : 0f) + rr.Size.x * rr.Size.y).First();
            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (e != null && e.IsSpawned && !(e is BossBrain)) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
            yield return new WaitForSeconds(2f);
            for (int act = 0; act < 5 && part.Contains("l"); act++)
            {
                var lair = dd.ServerDebugSpawnLair(act, room.Center, room.Size);
                yield return new WaitForSeconds(3.2f);
                if (lair != null)
                {
                    foreach (var other in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) if (other != lair) other.ServerStun(30f);
                    if (lair is LanternFisherBrain fisher)
                    {
                        fisher.ServerDebugSurface();
                        fisher.ServerStun(12f);
                        yield return new WaitForSeconds(1.2f);
                    }
                    yield return Pose(lair, "l" + act + "_" + lair.DisplayName.Replace(" ", "").Replace("'", ""), 6.5f, true);
                }
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (e != null && e.IsSpawned && e != BossBrain.Active) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(2.5f);
            }
            foreach (var kind in new[] { "skeleton", "archer", "ghoul", "brute", "necromancer", "wraith", "shieldbearer", "gargoyle", "plaguebearer", "frostwight", "hexer", "mourner", "entling", "orbweaver", "mimic", "hoarder", "acolyte", "eye", "piper", "cantor", "magus", "lamprey", "hag", "ringer" })
            {
                if (!part.Contains("e")) break;

                int gk = System.Array.IndexOf(cl, "-galkinds");
                if (gk >= 0 && gk + 1 < cl.Length && System.Array.IndexOf(cl[gk + 1].Split(','), kind) < 0) continue;

                foreach (var other in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (other != null && other.IsSpawned && !(other is BossBrain)) other.NetworkObject.Despawn();
                var e = dd.ServerDebugSpawn(kind, room.Center, false, true);
                yield return new WaitForSeconds(1.2f);
                if (e != null)
                {
                    float d = Mathf.Max(2.3f, e.transform.lossyScale.y * 1.9f);
                    yield return Pose(e, "e_" + kind, d, false);
                    if (e != null && e.IsSpawned) e.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, e.transform.position, local.NetworkObjectId);
                }
                else Debug.Log("[Gallery] could not spawn " + kind);
                yield return new WaitForSeconds(2.2f);

                foreach (var ld in FindObjectsByType<Loot.LootDrop>(FindObjectsSortMode.None)) if (ld != null && ld.IsSpawned) ld.NetworkObject.Despawn();
                foreach (var gd in FindObjectsByType<Loot.GearDrop>(FindObjectsSortMode.None)) if (gd != null && gd.IsSpawned) gd.NetworkObject.Despawn();
            }

            if (part.Contains("d"))
            {
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.NetworkObject.Despawn();
                var dl = DungeonDirector.Layout;
                var link = dl.Links.FirstOrDefault(l => dl.Rooms[l.A].Kind != RoomKind.Start && dl.Rooms[l.B].Kind != RoomKind.Start);
                var la = dl.Rooms[link.A];
                var axis = new Vector3(DungeonLayout.Dir[link.Dir].x, 0f, DungeonLayout.Dir[link.Dir].y);
                var dfAt = la.Center + axis * ((axis.x != 0f ? la.Size.x : la.Size.y) / 2f + 5f);
                int df = dd.ServerDebugDeadfall(dfAt, axis);
                var dfEye = dfAt - axis * 5.5f + Vector3.Cross(axis, Vector3.up) * 1.2f;
                motor.Teleport(Art.Vfx.Floor(dfEye + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(dfAt - dfEye)));
                motor.SetPitch(-12f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "d_deadfall_hanging");
                motor.Teleport(Art.Vfx.Floor(dfAt - axis * 1.6f + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(axis));
                motor.SetPitch(-40f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "d_deadfall_below");
                motor.Teleport(Art.Vfx.Floor(dfEye + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(dfAt - dfEye)));
                motor.SetPitch(-6f);
                yield return new WaitForSeconds(0.6f);
                dd.ServerTripDeadfall(df, local.GetComponent<PlayerLife>());
                yield return new WaitForSeconds(0.3f);
                yield return Shot(dir, "d_deadfall_warning");
                yield return new WaitForSeconds(DungeonDirector.DeadfallDelay - 0.3f + 0.05f);
                yield return Shot(dir, "d_deadfall_crash");
                yield return new WaitForSeconds(2.5f);
                yield return Shot(dir, "d_deadfall_rubble");
            }

            if (part.Contains("x"))
            {
                foreach (var (cd, kinds) in new[] { (5, new[] { Centrepieces.Kind.Forge, Centrepieces.Kind.Brimstone, Centrepieces.Kind.Spires, Centrepieces.Kind.Gibbet }), (2, new[] { Centrepieces.Kind.Wreck, Centrepieces.Kind.KelpBed, Centrepieces.Kind.Shrine, Centrepieces.Kind.Clam }) })
                {
                    dd.ServerDebugStartFloor(cd);
                    yield return new WaitForSeconds(4f);
                    foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                        if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.NetworkObject.Despawn();
                    var xl = DungeonDirector.Layout;
                    var stage = xl.Rooms.Where(r => r.Kind == RoomKind.Combat && !r.Under && r.Feature == RoomFeature.None).OrderByDescending(r => r.Size.x * r.Size.y).FirstOrDefault() ?? xl.StartRoom;
                    foreach (var kind in kinds)
                    {
                        var holder = new GameObject("GalleryCentrepiece").transform;
                        var batch = new Art.MeshKit.Batcher();
                        Centrepieces.Build(stage, kind, batch, holder, new System.Random(7));
                        batch.Build(holder, "Piece", collide: false);
                        var eye = stage.Center + new Vector3(6f, 0f, -6f);
                        motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(stage.Center - eye)));
                        motor.SetPitch(14f);
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, "x" + cd + "_" + kind);
                        Destroy(holder.gameObject);
                        yield return null;
                    }
                }
            }

            if (part.Contains("z"))
            {
                foreach (int zd in new[] { 1, 3, 4, 5, 6, 8 })
                {
                    dd.ServerDebugStartFloor(zd);
                    yield return new WaitForSeconds(4f);
                    BossBrain zb = null;
                    foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    {
                        if (foe == null || !foe.IsSpawned) continue;
                        if (foe is BossBrain fb) zb = fb;
                        else foe.NetworkObject.Despawn();
                    }
                    var zr = DungeonDirector.Layout.BossRoom;
                    var kind = DungeonDirector.FloorShift;
                    var mid = zr.Center + new Vector3(zr.Size.x * 0.08f, 0f, zr.Size.y * 0.08f);
                    if (UnityEngine.AI.NavMesh.SamplePosition(mid, out var zm, 4f, UnityEngine.AI.NavMesh.AllAreas)) mid = zm.position;
                    var eye = zr.Center + new Vector3(-zr.Size.x * 0.3f, 0f, -zr.Size.y * 0.3f);
                    if (UnityEngine.AI.NavMesh.SamplePosition(eye, out var zh, 3f, UnityEngine.AI.NavMesh.AllAreas)) eye = zh.position;
                    var look = Quaternion.LookRotation(Flat3(zr.Center - eye));
                    motor.Teleport(mid + Vector3.up * 0.1f, look);
                    yield return new WaitForSeconds(1.6f);
                    if (zb != null) zb.ServerDebugPose(Art.RigAction.None, 600f);
                    motor.Teleport(eye + Vector3.up * 0.1f, look);
                    motor.SetPitch(14f);
                    yield return new WaitForSeconds(1.2f);
                    string tag = "z" + zd + "_" + kind;
                    yield return Shot(dir, tag + "_0arena");
                    float warn = Difficulty.Tell(zd) * (kind == ArenaShift.Graves ? DungeonDirector.GraveWarn : kind == ArenaShift.Surge ? DungeonDirector.SurgeWarn
                        : kind == ArenaShift.Collapse ? DungeonDirector.MasonryWarn : kind == ArenaShift.Fissures ? DungeonDirector.FissureWarn
                        : kind == ArenaShift.Searchlights ? DungeonDirector.LightWarn : DungeonDirector.VoidWarn);
                    motor.Teleport(mid + Vector3.up * 0.1f, look);
                    yield return new WaitForSeconds(1.2f);
                    dd.CastArenaShift(kind, 2);
                    motor.Teleport(eye + Vector3.up * 0.1f, look);
                    motor.SetPitch(14f);
                    yield return new WaitForSeconds(warn * 0.6f);
                    yield return Shot(dir, tag + "_1warn");
                    yield return new WaitForSeconds(warn * 0.4f + (kind == ArenaShift.Surge ? 0.9f : 0.35f));
                    yield return Shot(dir, tag + "_2live");
                    yield return new WaitForSeconds(kind == ArenaShift.Searchlights ? 2.5f : 1.6f);
                    yield return Shot(dir, tag + "_3after");
                    if (kind == ArenaShift.Voidfall)
                    {
                        dd.CastArenaShift(kind, 2);
                        yield return new WaitForSeconds(warn + 1.6f);
                        yield return Shot(dir, tag + "_4more");
                        dd.ServerDebugEndShifts();
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, tag + "_5knit");
                    }
                    dd.ServerDebugEndShifts();
                    motor.SetPitch(0f);
                }
                dd.ServerDebugCamp();
                yield return new WaitForSeconds(4f);
            }

            if (part.Contains("v"))
            {
                foreach (int vd in new[] { 5, 2, 0, 4, 6, 8 })
                {
                    dd.ServerDebugStartFloor(vd);
                    yield return new WaitForSeconds(4f);
                    foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    {
                        if (foe == null || !foe.IsSpawned) continue;
                        if (foe is BossBrain held) held.ServerDebugPose(Art.RigAction.None, 600f);
                        else foe.NetworkObject.Despawn();
                    }
                    var vl = DungeonDirector.Layout;
                    string tag = "v" + vd + "_";
                    int shot = 0;
                    foreach (var vr in vl.Rooms.Where(r => !r.Under && r.Kind != RoomKind.Boss).OrderBy(r => r.Kind == RoomKind.Start ? 0 : 1).Take(6))
                    {
                        var corner = vr.Center + new Vector3(vr.Size.x * 0.33f, 0f, vr.Size.y * 0.33f);
                        corner.y = Art.Vfx.Floor(corner + Vector3.up * 3f).y;
                        motor.Teleport(corner + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(vr.Center - corner)));
                        motor.SetPitch(8f);
                        yield return new WaitForSeconds(1.1f);
                        yield return Shot(dir, tag + "room" + shot++ + "_" + vr.Feature);
                    }
                    var lavaRoom = vl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Lavafield);
                    if (lavaRoom != null)
                    {
                        Vector3? pool = null;
                        for (float gx = -0.4f; gx <= 0.4f && pool == null; gx += 0.05f)
                            for (float gz = -0.4f; gz <= 0.4f && pool == null; gz += 0.05f)
                            {
                                var q = lavaRoom.Center + new Vector3(lavaRoom.Size.x * gx, -0.5f, lavaRoom.Size.y * gz);
                                if (DungeonDirector.InMoltenLava(q)) pool = q;
                            }
                        if (pool.HasValue)
                        {
                            bool crusted = dd.ServerCrustLava(pool.Value, DungeonDirector.FlaskIceRadius);
                            yield return new WaitForSeconds(0.4f);
                            Debug.Log("[Gallery] lava crust " + crusted + " safe on it " + !DungeonDirector.InMoltenLava(pool.Value));
                            var eye = pool.Value + new Vector3(4.5f, 0f, 0f);
                            eye.y = Art.Vfx.Floor(eye + Vector3.up * 3f).y;
                            motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(pool.Value - eye)));
                            motor.SetPitch(30f);
                            yield return new WaitForSeconds(1.2f);
                            yield return Shot(dir, tag + "lava_crust");
                        }
                    }
                    var vlink = vl.Links.FirstOrDefault(l => !vl.Rooms[l.A].Under && !vl.Rooms[l.B].Under);
                    var ra = vl.Rooms[vlink.A];
                    var vaxis = new Vector3(DungeonLayout.Dir[vlink.Dir].x, 0f, DungeonLayout.Dir[vlink.Dir].y);
                    float edge = (vaxis.x != 0f ? ra.Size.x : ra.Size.y) / 2f;
                    var inRoom = ra.Center + vaxis * (edge - 5f);
                    motor.Teleport(inRoom + Vector3.up * 0.1f, Quaternion.LookRotation(vaxis));
                    motor.SetPitch(6f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, tag + "doorway");
                    var inCorridor = ra.Center + vaxis * (edge + DungeonBuilder.WallThickness + 1.5f);
                    motor.Teleport(inCorridor + Vector3.up * 0.1f, Quaternion.LookRotation(vaxis));
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, tag + "corridor");
                    var vb = vl.BossRoom;
                    if (vb != null)
                    {
                        var bc = vb.Center + new Vector3(vb.Size.x * 0.4f, 0f, -vb.Size.y * 0.4f);
                        motor.Teleport(bc + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(vb.Center - bc)));
                        motor.SetPitch(10f);
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, tag + "boss");
                        for (int look = 0; look < 4; look++)
                        {
                            var bdir = Quaternion.Euler(0f, look * 90f, 0f) * Vector3.forward;
                            motor.Teleport(vb.Center - bdir * 2f + Vector3.up * 0.1f, Quaternion.LookRotation(bdir));
                            motor.SetPitch(12f);
                            yield return new WaitForSeconds(0.7f);
                            yield return Shot(dir, tag + "boss_look" + look);
                        }
                    }
                }
            }

            if (part.Contains("k"))
            {
                DungeonLayout.ForceFeatures = new[] { RoomFeature.Sinkhole };
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                DungeonLayout.ForceFeatures = null;
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.NetworkObject.Despawn();
                var kl = DungeonDirector.Layout;
                var sink = kl.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Sinkhole);
                var crumbleFloor = FindObjectsByType<CrumbleFloor>(FindObjectsSortMode.None).FirstOrDefault();
                Debug.Log("[Gallery] sinkhole room " + (sink != null ? sink.Id : -1) + " crumble " + (crumbleFloor != null ? crumbleFloor.Count : 0));
                if (sink != null)
                {
                    var sc = sink.Center;
                    var corner = sc + new Vector3(sink.Size.x * 0.45f, 0f, sink.Size.y * 0.45f);
                    motor.Teleport(corner + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(sc - corner)));
                    motor.SetPitch(22f);
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "k_sinkhole_whole");
                    if (crumbleFloor != null)
                    {
                        for (int i = 0; i < crumbleFloor.Count; i += 3) crumbleFloor.ServerDebugDrop(i);
                        yield return new WaitForSeconds(0.25f);
                        yield return Shot(dir, "k_sinkhole_falling");
                        yield return new WaitForSeconds(1.5f);
                        yield return Shot(dir, "k_sinkhole_holes");
                        var rim = sc + new Vector3(sink.Pit.width * 0.5f + 1f, 0f, 0f);
                        motor.Teleport(rim + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.left));
                        motor.SetPitch(55f);
                        yield return new WaitForSeconds(0.8f);
                        yield return Shot(dir, "k_sinkhole_down");
                    }

                    var standAt = sc + new Vector3(-sink.Size.x * 0.4f, 0f, -sink.Size.y * 0.4f);
                    motor.Teleport(standAt + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                    motor.SetPitch(4f);
                    var bruteAt = standAt + new Vector3(sink.Size.x * 0.48f, 0f, 0f);
                    var hurlBrute = dd.ServerDebugSpawn("brute", bruteAt, false, true) as BruteBrain;
                    yield return new WaitForSeconds(0.6f);
                    if (hurlBrute != null)
                    {
                        var galKeg = dd.ServerDebugBreakable(Breakable.Kind.PowderBarrel, hurlBrute.transform.position - hurlBrute.transform.right * 1.6f);
                        yield return new WaitForSeconds(0.4f);
                        motor.Teleport(standAt + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(hurlBrute.transform.position - standAt)));
                        local.GetComponent<Health>().ServerSetFraction(1f);
                        bool hurled = galKeg != null && hurlBrute.ServerDebugHurl(local.GetComponent<Health>());
                        Debug.Log("[Gallery] brute hurl " + hurled + " " + hurlBrute.HurlWhy);
                        yield return new WaitForSeconds(0.45f);
                        yield return Shot(dir, "k_brute_windup");
                        yield return new WaitForSeconds(0.65f);
                        yield return Shot(dir, "k_keg_in_flight");
                        yield return new WaitForSeconds(0.7f);
                        yield return Shot(dir, "k_keg_landed");
                        yield return new WaitForSeconds(1f);
                        local.GetComponent<Health>().ServerSetFraction(1f);
                        if (hurlBrute != null && !hurlBrute.IsDead) hurlBrute.GetComponent<Health>().ServerDamage(1e6f, hurlBrute.transform.position);
                    }

                    var urnAt = standAt + Vector3.forward * 1.3f;
                    var galUrn = dd.ServerDebugBreakable(Breakable.Kind.Urn, urnAt);
                    yield return new WaitForSeconds(0.4f);
                    if (galUrn != null)
                    {
                        motor.Teleport(standAt + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                        motor.SetPitch(0f);
                        galUrn.GetComponent<ThrowHandle>().ServerDebugCarry(local.GetComponent<Progression.PlayerProgress>());
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "k_carrying_urn");
                        galUrn.GetComponent<ThrowHandle>().ServerDebugCarry(local.GetComponent<Progression.PlayerProgress>());
                    }
                    var galBarrel = dd.ServerDebugBreakable(Breakable.Kind.PowderBarrel, standAt + Vector3.forward * 1.5f);
                    yield return new WaitForSeconds(0.4f);
                    if (galBarrel != null)
                    {
                        if (galUrn != null && galUrn.IsSpawned) galUrn.NetworkObject.Despawn();
                        galBarrel.GetComponent<ThrowHandle>().ServerDebugCarry(local.GetComponent<Progression.PlayerProgress>());
                        yield return new WaitForSeconds(0.6f);
                        yield return Shot(dir, "k_carrying_barrel");
                    }
                }
            }

            if (part.Contains("m"))
            {
                dd.ServerDebugStartFloor(5);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.ServerStun(60f);
                void MStand(Vector3 at, Vector3 look, float pitch)
                {
                    motor.Teleport(at + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(look - at)));
                    motor.SetPitch(pitch);
                }
                var ml = DungeonDirector.Layout;
                Debug.Log("[Gallery] molten floor " + DungeonTheme.ForDepth(5).Name + " lava rooms " + ml.Rooms.Count(r => r.Feature == RoomFeature.Lavafield) + " rubble " + ml.RubbleWalls.Count);
                int lavaShot = 0;
                foreach (var lr in ml.Rooms.Where(r => r.Feature == RoomFeature.Lavafield).Take(2))
                {
                    var lc = lr.Center;
                    MStand(lc + new Vector3(lr.Size.x * 0.44f, 0f, lr.Size.y * 0.44f), lc, 24f);
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "m_lava" + lavaShot + "_corner");
                    if (lavaShot == 0) yield return SamplePerf("m_lava_corner");
                    int door = System.Array.IndexOf(lr.Doors, true);
                    if (door >= 0)
                    {
                        var d = DungeonLayout.Dir[door];
                        var outward = new Vector3(d.x, 0f, d.y);
                        float half = (d.x != 0 ? lr.Size.x : lr.Size.y) / 2f;
                        MStand(lc + outward * (half - 1.2f), lc, 10f);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "m_lava" + lavaShot + "_bridge");
                    }
                    lavaShot++;
                }

                var stage = ml.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Lavafield) ?? ml.StartRoom;
                int stageDoor = System.Array.IndexOf(stage.Doors, true);
                var toward = stageDoor >= 0 ? new Vector3(DungeonLayout.Dir[stageDoor].x, 0f, DungeonLayout.Dir[stageDoor].y) : Vector3.back;
                var front = stage.Center + toward * 6.5f;
                var across = new Vector3(-toward.z, 0f, toward.x);
                var devilKinds = new[] { "imp", "fiend", "sunderer", "tormentor" };
                var lineup = new System.Collections.Generic.List<EnemyBrain>();
                for (int i = 0; i < devilKinds.Length; i++)
                {
                    var foe = dd.ServerDebugSpawn(devilKinds[i], stage.Center + across * ((i - 1.5f) * 2f) + Vector3.up * 0.1f, false);
                    if (foe == null) continue;
                    foe.ServerDebugPose(Art.RigAction.Windup, 60f);
                    if (foe.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var held)) held.enabled = false;
                    foe.enabled = false;
                    lineup.Add(foe);
                }
                yield return new WaitForSeconds(1.5f);
                foreach (var foe in lineup) if (foe != null) foe.transform.rotation = Quaternion.LookRotation(toward);
                MStand(front, stage.Center, 6f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(dir, "m_devils_lineup");
                for (int i = 0; i < lineup.Count; i++)
                {
                    var foe = lineup[i];
                    if (foe == null) continue;
                    var eye = foe.transform.position + toward * 2.8f;
                    MStand(eye, foe.transform.position + Vector3.up * 0.9f, 6f);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(dir, "m_devil_" + devilKinds[i]);
                }
                foreach (var foe in lineup) if (foe != null) foe.GetComponent<Health>().ServerDamage(1e6f, foe.transform.position);

                var hall = ml.StartRoom;
                var hallAt = hall.Center + new Vector3(0f, 0f, -hall.Size.y * 0.3f);
                MStand(hallAt, hallAt + Vector3.forward, 4f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "m_start_room");
                Breakable rubble = null;
                if (ml.RubbleWalls.Count > 0)
                {
                    var wall = ml.RubbleWalls[0];
                    rubble = dd.ServerSpawnRubble(wall.At, wall.Along);
                    MStand(wall.At - wall.Along * 5f, wall.At + Vector3.up * 1.2f, 6f);
                }
                yield return new WaitForSeconds(1f);
                yield return Shot(dir, "m_rubble");
                if (rubble != null)
                {
                    rubble.Health.ServerDamage(rubble.Health.Max.Value * 0.6f, rubble.transform.position);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, "m_rubble_cracked");
                    rubble.Health.ServerDamage(1e6f, rubble.transform.position);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "m_rubble_falls");
                }
                MStand(hallAt, hallAt + Vector3.forward, 4f);
                UI.GameHud.PhotoMode = false;

                var deb = local.GetComponent<PlayerDebuffs>();
                deb.ServerCleanse();
                deb.ServerResetGrace();
                deb.ServerSunder(); deb.ServerSunder(); deb.ServerSunder();
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "m_sundered");
                deb.ServerCleanse();
                deb.ServerResetGrace();
                deb.ServerConfuse(PlayerDebuffs.ConfuseSeconds);
                yield return new WaitForSeconds(1.2f);
                yield return Shot(dir, "m_confused");
                deb.ServerCleanse();
                var lavaRoom = ml.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Lavafield);
                if (lavaRoom != null)
                {
                    var into = new Vector3(lavaRoom.Low.xMin + 1.2f, lavaRoom.Center.y - DungeonLayout.LavaFloor, lavaRoom.Low.yMin + 1.2f);
                    MStand(into, lavaRoom.Center, 6f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "m_in_lava");
                    local.GetComponent<Health>().ServerHeal(1e6f);
                }
                UI.GameHud.PhotoMode = true;
                dd.ServerDebugStartFloor(2);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.ServerStun(60f);
                int wetShot = 0;
                foreach (var wr in DungeonDirector.Layout.Rooms.Where(r => r.Kind == RoomKind.Combat && !r.Under).Take(3))
                {
                    MStand(wr.Center + new Vector3(wr.Size.x * 0.42f, 0f, wr.Size.y * 0.42f), wr.Center + Vector3.up * 1.5f, 8f);
                    yield return new WaitForSeconds(1.1f);
                    yield return Shot(dir, "m_flooded" + wetShot++);
                }
            }

            if (part.Contains("v"))
            {
                DungeonLayout.ForceFeatures = new[] { RoomFeature.Descent };
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                DungeonLayout.ForceFeatures = null;
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.ServerStun(60f);
                var pit = DungeonDirector.Layout.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Descent);
                if (pit != null)
                {
                    void PitStand(Vector3 at, Vector3 look, float pitch)
                    {
                        motor.Teleport(at + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(look - at)));
                        motor.SetPitch(pitch);
                    }
                    var pc = pit.Center;
                    var (bottom, by) = pit.Tiers[pit.Tiers.Count - 1];
                    var bc = new Vector3(bottom.center.x, by, bottom.center.y);
                    PitStand(pc + new Vector3(pit.Size.x * 0.45f, 0f, pit.Size.y * 0.45f), pc, 32f);
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "v_pit_rim");
                    yield return SamplePerf("v_pit_rim");
                    for (int fi = 0; fi < pit.Flights.Count; fi++)
                    {
                        var (flo, fhi, _) = pit.Flights[fi];
                        var run = Flat3(fhi - flo).normalized;
                        PitStand(fhi + run * (DungeonLayout.DescentLanding + 3f), flo, 22f);
                        yield return new WaitForSeconds(0.9f);
                        yield return Shot(dir, "v_pit_flight" + fi);
                    }
                    var (ring, ry) = pit.Tiers[1];
                    PitStand(new Vector3(ring.xMin + 2.2f, ry, ring.center.y), new Vector3(ring.xMin + 2.2f, ry, ring.yMax), 4f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "v_pit_ring");
                    PitStand(bc + new Vector3(bottom.width * 0.3f, 0f, -bottom.height * 0.3f), pc + Vector3.up * 4f, -38f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "v_pit_bottom_up");
                    var chestAt = pit.FeatureSpots[0];
                    PitStand(bc + (bc - chestAt).normalized * 2.5f, chestAt, 18f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "v_pit_chests");

                    var oozeAt = bc + new Vector3(0f, 0.1f, 0f);
                    var ooze = dd.ServerDebugSpawn("slime", oozeAt, true) as SlimeBrain;
                    if (ooze != null)
                    {
                        ooze.ServerStun(30f);
                        var eye = oozeAt + Flat3(chestAt - oozeAt).normalized * 3.2f;
                        PitStand(eye, ooze.transform.position + Vector3.up * 0.5f, 12f);
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, "v_slime_close");
                        ooze.GetComponent<Health>().ServerDamage(1e6f, ooze.transform.position);
                        yield return new WaitForSeconds(0.25f);
                        yield return Shot(dir, "v_slime_burst");
                        foreach (var kid in EnemyBrain.All.OfType<SlimeBrain>().ToArray()) if (kid != null && !kid.IsDead) kid.ServerStun(30f);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "v_slime_split");
                    }
                }

                DungeonLayout.ForceFeatures = new[] { RoomFeature.Descent, RoomFeature.Mezzanine, RoomFeature.Terrace };
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                DungeonLayout.ForceFeatures = null;
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.ServerStun(60f);
                int shotAnnex = 0;
                foreach (var ax in DungeonDirector.Layout.Rooms.Where(r => r.AnnexHost != null).Take(4))
                {
                    var axHost = ax.AnnexHost;
                    var toAnnex = Flat3(ax.Center - axHost.Center).normalized;
                    var door = new Vector3(ax.Passage.center.x, ax.Center.y, ax.Passage.center.y);
                    var look = axHost.Center + toAnnex * ((Mathf.Abs(toAnnex.x) > 0.5f ? axHost.Size.x : axHost.Size.y) / 2f);
                    look.y = ax.Center.y + 1.5f;
                    var eye = axHost.Center + Vector3.up * (axHost.Feature == RoomFeature.Descent ? DungeonLayout.DescentBottom : 0f) - toAnnex * 3f + new Vector3(toAnnex.z, 0f, -toAnnex.x) * 4f;
                    motor.Teleport(eye + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(look - eye)));
                    motor.SetPitch(-Mathf.Atan2(look.y - eye.y - 1.6f, Flat3(look - eye).magnitude) * Mathf.Rad2Deg);
                    yield return new WaitForSeconds(1.1f);
                    yield return Shot(dir, "w_annex" + shotAnnex + "_" + axHost.Feature + "_from_host");
                    var inside = ax.Center + toAnnex * (ax.Size.x * 0.3f);
                    motor.Teleport(inside + Vector3.up * 0.1f, Quaternion.LookRotation(-toAnnex));
                    motor.SetPitch(4f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "w_annex" + shotAnnex + "_" + axHost.Feature + "_inside");
                    shotAnnex++;
                }
                Debug.Log("[Gallery] annexes shot " + shotAnnex);

                DungeonLayout.ForceUnderlevel = true;
                dd.ServerDebugStartFloor(1);
                yield return new WaitForSeconds(4f);
                DungeonLayout.ForceUnderlevel = false;
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.ServerStun(60f);
                var ul = DungeonDirector.Layout;
                var host = ul.Stairwell;
                var hub = ul.Undervault;
                if (host != null && hub != null)
                {
                    void UStand(Vector3 at, Vector3 look, float pitch)
                    {
                        motor.Teleport(at + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(look - at)));
                        motor.SetPitch(pitch);
                    }
                    var hc = host.Center;
                    var path = new UnityEngine.AI.NavMeshPath();
                    bool topOk = UnityEngine.AI.NavMesh.SamplePosition(hc + new Vector3(host.Size.x * 0.4f, 0f, host.Size.y * 0.4f), out var topHit, 3f, UnityEngine.AI.NavMesh.AllAreas);
                    bool hubOk = UnityEngine.AI.NavMesh.SamplePosition(hub.FeatureSpots[0], out var hubHit, 3f, UnityEngine.AI.NavMesh.AllAreas);
                    bool pathOk = topOk && hubOk && UnityEngine.AI.NavMesh.CalculatePath(topHit.position, hubHit.position, UnityEngine.AI.NavMesh.AllAreas, path);
                    Debug.Log("[Gallery] undervault path " + path.status + " top " + topOk + " hub " + hubOk + " ok " + pathOk + " corners " + path.corners.Length + " wards " + WardStone.All.Count);
                    UStand(hc + new Vector3(host.Size.x * 0.38f, 0f, host.Size.y * 0.38f), hc, 18f);
                    yield return new WaitForSeconds(1.4f);
                    yield return Shot(dir, "u_stairwell_room");
                    yield return SamplePerf("u_stairwell_room");
                    var landing0 = DungeonLayout.StairLandingRect(host, 0);
                    var entry = new Vector3(landing0.center.x, hc.y, landing0.center.y);
                    UStand(entry + new Vector3(-1.5f, 0f, 7.5f), DungeonLayout.StairFlight(host, 0).low, 28f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "u_stair_top");
                    var landing1 = DungeonLayout.StairLandingRect(host, 1);
                    var mid = new Vector3(landing1.center.x, hc.y - DungeonLayout.StairDrop, landing1.center.y);
                    UStand(mid, DungeonLayout.StairFlight(host, 1).low, 22f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "u_stair_mid");
                    UStand(hub.Center + new Vector3(hub.Size.x * 0.4f, 0f, -hub.Size.y * 0.4f), hub.Center + Vector3.up * 2f, -12f);
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot(dir, "u_hub");
                    var ward = ul.Rooms.FirstOrDefault(r => r.Feature == RoomFeature.Underward);
                    if (ward != null)
                    {
                        foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                            if (foe != null && foe.IsSpawned && !(foe is BossBrain) && ul.RoomAt(foe.transform.position, 2f) == ward) foe.NetworkObject.Despawn();
                        var stone = ward.FeatureSpots[0];
                        UStand(ward.Center + (ward.Center - stone).normalized * 2f, stone + Vector3.up, 4f);
                        yield return new WaitForSeconds(1f);
                        yield return Shot(dir, "u_ward_cold");
                        foreach (var w in WardStone.All.ToArray()) if (w != null) w.ServerDebugKindle();
                        foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                            if (foe != null && foe.IsSpawned && !(foe is BossBrain) && ul.RoomAt(foe.transform.position, 2f) == ward) foe.NetworkObject.Despawn();
                        UStand(ward.Center + (ward.Center - stone).normalized * 2f, stone + Vector3.up, 4f);
                        yield return new WaitForSeconds(1.2f);
                        yield return Shot(dir, "u_ward_lit");
                    }
                    UStand(hub.Center + new Vector3(-hub.Size.x * 0.1f, 0f, -hub.Size.y * 0.42f), hub.FeatureSpots[0], 10f);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, "u_hub_opened");
                    yield return SamplePerf("u_hub_opened");
                }
                else Debug.Log("[Gallery] undervault missing");
            }

            if (part.Contains("f"))
            {
                dd.ServerDebugStartFloor(0);
                yield return new WaitForSeconds(4f);
                foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (foe != null && foe.IsSpawned && !(foe is BossBrain)) foe.NetworkObject.Despawn();
                var fxRoom = DungeonDirector.Layout.StartRoom;
                var fxStand = fxRoom.Center + new Vector3(fxRoom.Size.x * 0.32f, 0f, -fxRoom.Size.y * 0.3f);
                motor.Teleport(Art.Vfx.Floor(fxStand + Vector3.up * 2f) + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.forward));
                motor.SetPitch(6f);
                yield return new WaitForSeconds(1f);
                const float fxSpeed = 12f;
                foreach (var kind in new[] { ProjectileKind.Firebolt, ProjectileKind.Frostbolt, ProjectileKind.Smite, ProjectileKind.ShadowBolt, ProjectileKind.Spit, ProjectileKind.Knife, ProjectileKind.Vial, ProjectileKind.Arrow })
                {
                    var eye = local.Camera.transform;
                    Arrows.SpawnVisual(eye.position + eye.forward * 3.5f - eye.right * 2.6f, eye.right, kind, fxSpeed, 20f);
                    yield return new WaitForSeconds(2.6f / fxSpeed);
                    yield return Shot(dir, "f_" + kind + "_flight");
                    yield return new WaitForSeconds(1.2f);
                    var from = eye.position + eye.forward * 1.2f + eye.right * 0.5f;
                    var to = Art.Vfx.Floor(eye.position + Flat3(eye.forward) * 3.6f);
                    Arrows.SpawnVisual(from, (to - from).normalized, kind, fxSpeed, 20f);
                    yield return new WaitForSeconds(Vector3.Distance(from, to) / fxSpeed + 0.07f);
                    yield return Shot(dir, "f_" + kind + "_impact");
                    yield return new WaitForSeconds(1.6f);
                }
            }

            if (part.Contains("e"))
            {
                var we = dd.ServerDebugSpawn("skeleton", room.Center, false, true);
                if (we != null)
                {
                    we.ServerMakeElite(EliteAffix.Warded);
                    yield return new WaitForSeconds(1.2f);
                    var wat = we.transform.position + Flat3(we.transform.forward).normalized * 3.2f + Vector3.up * 0.1f;
                    motor.Teleport(wat, Quaternion.LookRotation(Flat3(we.transform.position - wat)));
                    key.transform.position = wat + Vector3.up * 3f;
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "e_warded_front");
                }
            }
            if (part.Contains("j")) yield return ArtShots(dir, local, motor, dd);
            if (part.Contains("J")) yield return RelicShots(dir, local, motor, dd);
            if (part.Contains("U")) yield return UltRankShots(dir, motor, dd);
            if (part.Contains("I")) yield return ItemShowcase(dir, motor, dd);
            if (part.Contains("i")) yield return KeeperShots(dir, local, motor, dd);
            if (part.Contains("L")) yield return LineupShots(dir);
            int go = System.Array.IndexOf(cl, "-galonly");
            if (part.Contains("o")) yield return ModelLineup(dir, go >= 0 && go + 1 < cl.Length ? cl[go + 1] : "piece wall pet foe trinket");
            Debug.Log("[Gallery] done");
            Application.Quit();
        }

        private static IEnumerator ModelLineup(string dir, string families)
        {
            var stageAt = new Vector3(5000f, -4000f, 0f);
            var stage = new GameObject("ModelStage").transform;
            var floor = new Art.MeshKit.Batcher();
            floor.Add(Art.MeshKit.Cylinder(9f, 9f, 0.2f, 32), Art.Mat.Cloth + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.16f, 0.15f, 0.15f)), Matrix4x4.Translate(stageAt + Vector3.down * 0.2f));
            floor.Build(stage, "StageFloor", collide: false);
            var cam = new GameObject("ModelCam").AddComponent<Camera>();
            cam.transform.SetParent(stage, false);
            cam.depth = 50f;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.03f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.075f);
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            Light Lamp(Color c, bool shadows)
            {
                var l = new GameObject("StageLamp").AddComponent<Light>();
                l.transform.SetParent(stage, false);
                l.type = LightType.Point;
                l.color = c;
                l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
                return l;
            }
            var key = Lamp(new Color(1f, 0.9f, 0.78f), true);
            var fill = Lamp(new Color(0.62f, 0.7f, 1f), false);
            var rim = Lamp(new Color(1f, 0.86f, 0.7f), false);
            void Place(Light l, Vector3 at, Vector3 centre, float strength)
            {
                l.transform.position = at;
                float d = Vector3.Distance(at, centre);
                l.range = d * 2.5f;
                l.intensity = strength * d * d / 12f;
            }
            Bounds BoundsOf(Transform t)
            {
                bool any = false;
                var b = new Bounds(t.position, Vector3.one);
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                    if (any) b.Encapsulate(r.bounds); else b = r.bounds;
                    any = true;
                }
                return b;
            }
            IEnumerator Frame(Bounds focus, string name, float yaw, float pitch)
            {
                float lit = Mathf.Max(0.45f, focus.extents.magnitude);
                var look = Quaternion.Euler(pitch, yaw, 0f);
                var flat = Quaternion.Euler(0f, yaw, 0f);
                var c = focus.center;
                Vector3 forward = look * Vector3.forward, right = look * Vector3.right, up = look * Vector3.up;
                float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanH = tanV * cam.aspect, dist = 0.3f;
                for (int k = 0; k < 8; k++)
                {
                    var o = Vector3.Scale(focus.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f));
                    float depth = Vector3.Dot(o, forward);
                    dist = Mathf.Max(dist, Mathf.Abs(Vector3.Dot(o, right)) / tanH - depth, Mathf.Abs(Vector3.Dot(o, up)) / tanV - depth);
                }
                cam.transform.SetPositionAndRotation(c - forward * dist * 1.08f, look);
                Place(key, c + flat * new Vector3(-lit * 2.2f, lit * 2.4f, -lit * 2.4f), c, 9f);
                Place(fill, c + flat * new Vector3(lit * 2.6f, lit * 0.6f, -lit * 2f), c, 3.5f);
                Place(rim, c + flat * new Vector3(lit, lit * 2.2f, lit * 2.6f), c, 7f);
                yield return null;
                yield return Shot(dir, name);
            }
            string Slug(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray());

            for (int kit = 0; kit < (families.Contains("piece") ? DungeonBuilder.SetPieceKits : 0); kit++)
                for (int i = 0; i < DungeonBuilder.SetPiecesPerKit; i++)
                {
                    var holder = new GameObject("Piece").transform;
                    holder.SetParent(stage, false);
                    var b = new Art.MeshKit.Batcher();
                    DungeonBuilder.SetPiece(kit, i, b, holder, stageAt, Quaternion.identity, 4.5f, new System.Random(kit * 7 + i));
                    b.Build(holder, "Piece", collide: false);
                    yield return new WaitForSeconds(0.15f);
                    var at = BoundsOf(holder);
                    string nm = "o_piece" + kit + i + "_" + Slug(DungeonBuilder.SetPieceNames[kit][i]);
                    yield return Frame(at, nm + "_a", 215f, 18f);
                    yield return Frame(at, nm + "_b", 145f, 30f);
                    Destroy(holder.gameObject);
                }

            for (int kit = 0; kit < (families.Contains("wall") ? DungeonBuilder.SetPieceKits : 0); kit++)
                for (int i = 0; i < DungeonBuilder.WallPiecesPerKit; i++)
                {
                    var holder = new GameObject("WallPiece").transform;
                    holder.SetParent(stage, false);
                    var back = new GameObject("WallBack").transform;
                    back.SetParent(stage, false);
                    var wall = new Art.MeshKit.Batcher();
                    wall.AddBox(stageAt + new Vector3(0f, 2f, -0.25f), new Vector3(4.5f, 4f, 0.5f), Art.Mat.StoneWall);
                    wall.Build(back, "WallBack", collide: false);
                    var b = new Art.MeshKit.Batcher();
                    DungeonBuilder.WallPiece(kit, i, b, holder, stageAt, Quaternion.identity, 4.5f, new System.Random(kit * 11 + i));
                    b.Build(holder, "Wall", collide: false);
                    yield return new WaitForSeconds(0.15f);
                    var at = BoundsOf(holder);
                    string nm = "o_wall" + kit + i + "_" + Slug(DungeonBuilder.WallPieceNames[kit][i]);
                    yield return Frame(at, nm + "_a", 180f, 8f);
                    yield return Frame(at, nm + "_b", 215f, 20f);
                    Destroy(holder.gameObject);
                    Destroy(back.gameObject);
                }

            for (int k = 1; k < (families.Contains("pet") ? Cosmetics.Pets.Length : 0); k++)
            {
                var pet = PetCompanion.Model((PetCompanion.Kind)k);
                pet.position = stageAt;
                yield return new WaitForSeconds(0.1f);
                var at = BoundsOf(pet);
                string nm = "o_pet" + k.ToString("D2") + "_" + Slug(Cosmetics.Pets[k].Name);
                yield return Frame(at, nm + "_a", 215f, 16f);
                yield return Frame(at, nm + "_side", 270f, 6f);
                Destroy(pet.gameObject);
            }

            var garbed = new[] { Art.CharacterArt.SkeletonKind.Warrior, Art.CharacterArt.SkeletonKind.Archer, Art.CharacterArt.SkeletonKind.Ghoul, Art.CharacterArt.SkeletonKind.Brute, Art.CharacterArt.SkeletonKind.Shieldbearer, Art.CharacterArt.SkeletonKind.Necromancer };
            foreach (var kind in families.Contains("foe") ? garbed : new Art.CharacterArt.SkeletonKind[0])
                for (int act = 0; act <= 4; act++)
                {
                    var holder = new GameObject("Foe").transform;
                    holder.SetParent(stage, false);
                    holder.position = stageAt;
                    Art.CharacterArt.SkeletonVariant = 5;
                    var rig = Art.CharacterArt.BuildSkeleton(holder, kind);
                    if (act > 0) Art.ActGarb.Dress(rig, kind, act, 5);
                    Art.MeshKit.MergeRig(rig);
                    yield return new WaitForSeconds(0.35f);
                    string nm = "o_foe_" + kind + "_act" + act;
                    var at = BoundsOf(holder);
                    yield return Frame(at, nm + "_front", 200f, 8f);
                    yield return Frame(new Bounds(new Vector3(at.center.x, at.max.y - at.size.y * 0.27f, at.center.z), new Vector3(at.size.x, at.size.y * 0.54f, at.size.z)), nm + "_bust", 195f, 4f);
                    yield return Frame(at, nm + "_back", 30f, 10f);
                    Destroy(holder.gameObject);
                }
            Art.CharacterArt.SkeletonVariant = 0;

            var classes = (Classes.ClassId[])System.Enum.GetValues(typeof(Classes.ClassId));
            for (int t = 1; t <= (families.Contains("trinket") ? Art.TrinketArt.Count : 0); t++)
            {
                var holder = new GameObject("Wearer").transform;
                holder.SetParent(stage, false);
                holder.position = stageAt;
                var rig = NetworkPlayer.BuildBody(classes[t % classes.Length], holder, new Color(0.45f, 0.12f, 0.1f), 0, 0, 0, t);
                var worn = rig.Torso.Find("Trinket");
                var focus = worn != null ? BoundsOf(worn) : BoundsOf(holder);
                Art.MeshKit.MergeRig(rig);
                yield return new WaitForSeconds(0.35f);
                var slot = Art.TrinketArt.SlotOf(t);
                float yaw = slot == Art.TrinketArt.Slot.Belt ? 135f : slot == Art.TrinketArt.Slot.Back ? 20f : slot == Art.TrinketArt.Slot.Shoulder ? 120f : 190f;
                focus.Expand(0.12f);
                string nm = "o_trinket" + t.ToString("D2") + "_" + Slug(Cosmetics.Trinkets[t].Name);
                yield return Frame(focus, nm + "_close", yaw, 10f);
                yield return Frame(BoundsOf(holder), nm + "_body", yaw, 8f);
                Destroy(holder.gameObject);
            }
            Destroy(stage.gameObject);
        }

        private IEnumerator PortraitSequence(string dir, NetworkLauncher launcher)
        {
            System.IO.Directory.CreateDirectory(dir);

            yield return new WaitForSeconds(1.5f);
            UI.MenuBackdrop.DebugShow(2);
            yield return new WaitForSeconds(2.5f);
            yield return Shot(dir, "title_descent");
            launcher.StartHost();
            yield return new WaitForSeconds(2f);
            var local = NetworkPlayer.Local;
            var motor = local.GetComponent<FirstPersonMotor>();
            local.GetComponent<Health>().IncomingModifiers.Insert(0, (d, f) => 0f);
            for (float t = 0f; t < 5f && !DungeonDirector.InLobby; t += 0.2f) yield return new WaitForSeconds(0.2f);
            var dd = DungeonDirector.Instance;
            dd.ServerDebugStartFloor(4);
            yield return new WaitForSeconds(3f);

            UI.LoadingScreen.AllowInTests = true;
            UI.LoadingScreen.Begin(UI.LoadingScreen.Kind.Descent, 0f);
            yield return new WaitForSeconds(1.4f);
            yield return Shot(dir, "loading_card");
            UI.LoadingScreen.Cancel(); UI.LoadingScreen.AllowInTests = false;
            yield return new WaitForSeconds(3f);

            var key = new GameObject("PortraitKey").AddComponent<Light>();
            key.type = LightType.Point; key.range = 14f; key.intensity = 3.5f; key.color = new Color(1f, 0.92f, 0.8f);
            IEnumerator Around(EnemyBrain e, string name, float dist)
            {
                foreach (var (yaw, tag) in new[] { (0f, "front"), (40f, "quarter"), (110f, "side") })
                {
                    if (e == null || !e.IsSpawned) yield break;
                    e.ServerStun(30f);
                    var dir3 = Quaternion.Euler(0f, yaw, 0f) * e.transform.forward;
                    var at = e.transform.position + dir3 * dist + Vector3.up * 0.1f;
                    motor.Teleport(at, Quaternion.LookRotation(Flat3(e.transform.position - at)));
                    key.transform.position = at + Vector3.up * 3.5f;
                    motor.SetPitch(-14f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot(dir, name + "_" + tag);
                }
                motor.SetPitch(0f);
            }
            var boss = BossBrain.Active;
            Debug.Log("[Portraits] guardian " + (boss != null ? boss.DisplayName : "none"));
            if (boss != null)
            {
                var inside = DungeonDirector.Layout.BossRoom.Center + Vector3.up * 0.1f;
                motor.Teleport(inside, Quaternion.LookRotation(Flat3(boss.transform.position - inside)));
                yield return new WaitForSeconds(9f);
                yield return Around(boss, "aldous", 7.5f);
                boss.GetComponent<Health>().ServerDamage(BossBrain.KillDamage, boss.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(5f);
            }
            var br = DungeonDirector.Layout.BossRoom;
            var tc = dd.ServerDebugSpawnLair(2, br.Center, br.Size);
            yield return new WaitForSeconds(3.2f);
            foreach (var t2 in FindObjectsByType<TwiceCrownedBrain>(FindObjectsSortMode.None)) t2.ServerStun(30f);
            yield return new WaitForSeconds(0.5f);
            if (tc != null) yield return Around(tc, "twicecrowned", 6.5f);

            if (tc != null)
            {
                var at = tc.transform.position + tc.transform.forward * 10f + Vector3.up * 0.1f;
                motor.Teleport(at, Quaternion.LookRotation(Flat3(tc.transform.position - at)));
                key.transform.position = tc.transform.position + tc.transform.forward * 4f + Vector3.up * 4f;
                key.range = 20f;
                motor.SetPitch(-8f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(dir, "twicecrowned_pair");
            }
            Debug.Log("[Portraits] done");
            Application.Quit();
        }

        private IEnumerator BossSequence(string dir, NetworkLauncher launcher)
        {
            System.IO.Directory.CreateDirectory(dir);
            launcher.StartHost();
            yield return new WaitForSeconds(2f);

            var local = NetworkPlayer.Local;
            var motor = local.GetComponent<FirstPersonMotor>();
            var hp = local.GetComponent<Health>();

            hp.IncomingModifiers.Insert(0, (d, f) => d * 0.1f);

            {
                var pd = DungeonDirector.Instance;
                for (float t = 0f; t < 5f && !DungeonDirector.InLobby; t += 0.2f) yield return new WaitForSeconds(0.2f);
                pd.ServerStartPractice(1);
                yield return new WaitForSeconds(2.5f);
                var pboss = BossBrain.Active;
                string pname = pboss != null ? pboss.DisplayName : "none";
                int others = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Count(e => !e.IsDead && !(e is BossBrain));
                bool inPractice = DungeonDirector.InPractice;
                float scale = Health.FloorPlayerDamageScale;
                float distToArena = pboss != null ? Vector3.Distance(local.transform.position, DungeonDirector.Layout.BossRoom.Center) : -1f;
                yield return Shot(dir, "practice_arrive");
                if (pboss != null) pboss.GetComponent<Health>().ServerDamage(1e6f, pboss.transform.position, local.NetworkObjectId);
                for (float t = 0f; t < DungeonDirector.PracticeEndDelay + 6f && !DungeonDirector.InLobby; t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                yield return new WaitForSeconds(1f);
                Log("boss practice", "boss " + pname + ", others " + others + ", in practice " + inPractice + ", taken x" + scale.ToString("F2") + ", arrived " + distToArena.ToString("F1") + " m from the arena centre, back at camp " + DungeonDirector.InLobby + ", run kept off " + !pd.RunInProgress,
                    pname != "none" && inPractice && Mathf.Abs(scale - DungeonDirector.PracticeTaken) < 0.01f && distToArena >= 0f && distToArena < 14f && DungeonDirector.InLobby && !pd.RunInProgress && !pd.Practice.Value);
            }

            for (int depth = 0; depth <= DungeonDirector.FinalDepth; depth++)
            {
                DungeonDirector.Instance.ServerDebugStartFloor(depth);
                yield return new WaitForSeconds(2f);
                motor.enabled = false;

                var layout = DungeonDirector.Layout;
                var boss = BossBrain.Active;
                Debug.Log("[Smoke] boss test floor " + (depth + 1) + ": " + (boss != null ? boss.DisplayName : "NO BOSS"));
                if (boss == null) continue;

                var at = layout.BossRoom.Center - (layout.BossSpawn - layout.BossRoom.Center).normalized * 8f + Vector3.up * 0.1f;
                motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));

                for (int i = 0; i < 14; i++)
                {
                    yield return new WaitForSeconds(1.2f);
                    hp.ServerSetFraction(1f);
                    var look = boss.transform.position - local.transform.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.1f) local.transform.rotation = Quaternion.LookRotation(look);
                    if (i % 3 == 1) yield return Shot(dir, "boss" + (depth + 1) + "_" + i);

                    if (boss is TideLichBrain && i == 6) motor.Teleport(boss.transform.position + boss.transform.forward * 2f, local.transform.rotation);
                }

                {
                    var side = boss.transform.position + boss.transform.right * 5.5f + boss.transform.forward * 2.5f;
                    if (UnityEngine.AI.NavMesh.SamplePosition(side, out var sh, 3f, UnityEngine.AI.NavMesh.AllAreas)) side = sh.position;
                    var poses = new[] { Art.RigAction.Charge, Art.RigAction.Hurl, Art.RigAction.Summon, Art.RigAction.Channel, Art.RigAction.WindHeavy, Art.RigAction.WindSweep };
                    var peak = new[] { 0.75f, 0.55f, 0.45f, 0.6f, 0.85f, 0.85f };
                    for (int k = 0; k < poses.Length; k++)
                    {
                        boss.ServerDebugPose(poses[k], 1.6f);
                        motor.Teleport(side, Quaternion.LookRotation(boss.transform.position - side));
                        yield return new WaitForSeconds(1.6f * peak[k]);
                        hp.ServerSetFraction(1f);
                        FaceBoss(local, boss);
                        yield return Shot(dir, "boss" + (depth + 1) + "_pose_" + poses[k]);
                        yield return new WaitForSeconds(1.6f * (1f - peak[k]) + 0.3f);
                    }
                }

                if (boss is HollowKingBrain king)
                {
                    FaceBoss(local, boss);
                    king.ServerDebugDecree(0);
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot(dir, "boss" + (depth + 1) + "_decree");
                    for (float t = 0f; t < HollowKingBrain.DecreeWarning + 1.5f && king.DecreesFallen == 0; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int stillStruck = king.LastDecreeStruck;
                    king.ServerDebugDecree(1);
                    for (float t = 0f; t < HollowKingBrain.DecreeWarning + 1.5f && king.DecreesFallen < 2; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    bool seen = CombatQuery.ClearLine(king.transform.position + Vector3.up * 2.6f, local.GetComponent<Health>());
                    Log("king decrees", "fallen " + king.DecreesFallen + ", still struck " + stillStruck + ", begone struck " + king.LastDecreeStruck + " (in sight " + seen + ")",
                        king.DecreesFallen >= 2 && stillStruck == 0 && (!seen || king.LastDecreeStruck == 1));
                    for (float t = 0f; t < 3f && (king.IsStunned || king.Immune); t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int v0 = king.KingVolleys, b0 = king.HushBreaches, fallen0 = king.DecreesFallen;
                    bool hushed = king.ServerDebugHush();
                    for (float t = 0f; t < HollowKingBrain.DecreeWarning + 0.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("king hush", "began " + hushed + ", volleys " + (king.KingVolleys - v0) + ", in the hush " + (king.HushBreaches - b0) + ", decrees fell " + (king.DecreesFallen - fallen0),
                        hushed && king.HushBreaches == b0 && king.KingVolleys > v0 && king.DecreesFallen > fallen0);
                }

                if (boss is WardenBrain warden)
                {
                    int before = warden.SecondMoves;
                    bool began = warden.ServerDebugSecond();
                    for (int k = 0; k < 20; k++) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                    FaceBoss(local, boss);
                    yield return Shot(dir, "boss" + (depth + 1) + "_second");
                    bool ok = warden.Act == 2 ? began : warden.SecondMoves > before && (warden.Act != 4 || warden.RotPools > 0);
                    Log("warden second", warden.DisplayName + ": began " + began + ", moves " + (warden.SecondMoves - before) + (warden.Act == 4 ? ", rot pools " + warden.RotPools : ""), ok);
                    {
                        for (float t = 0f; t < 6f && (warden.Dashing || warden.IsStunned || warden.GimmickRunning); t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        int sig0 = warden.Signatures, zr0 = warden.ZonesResolved;
                        bool sigCast = warden.ServerDebugSignature();
                        for (float t = 0f; t < 8f && (warden.GimmickRunning || t < 0.4f); t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        Log("warden signature", warden.DisplayName + ": cast " + sigCast + ", signatures " + (warden.Signatures - sig0) + ", zones resolved " + (warden.ZonesResolved - zr0), sigCast && warden.Signatures > sig0 && warden.ZonesResolved > zr0 && !warden.GimmickRunning);
                    }
                    if (warden.Act == 4)
                    {
                        warden.ServerDebugBloom();
                        yield return new WaitForSeconds(1.6f);
                        FaceBoss(local, boss);
                        yield return Shot(dir, "boss" + (depth + 1) + "_bloom");
                        for (int k = 0; k < 40; k++) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        Log("gorr rot bloom", "eruptions " + warden.BloomEruptions + ", rot pools " + warden.RotPools, warden.BloomEruptions >= 4 && warden.RotPools > 0);
                        int flops = warden.BellyFlops, voids = warden.FlopVoidfalls, shifts = warden.ArenaShiftsCast;
                        bool flopped = warden.ServerDebugFlop();
                        for (float t = 0f; t < 3f && !warden.Punished; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        bool openIn = warden.Punished && warden.WeakOpen.Value;
                        for (float t = 0f; t < 3f && warden.Punished; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        for (float t = 0f; t < 1.5f && (warden.Punished || warden.WeakOpen.Value); t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        bool closedAfter = !warden.Punished && !warden.WeakOpen.Value;
                        for (float t = 0f; t < 1.2f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("gorr belly", "began " + flopped + ", flops " + (warden.BellyFlops - flops) + ", open in window " + openIn + ", closed after " + closedAfter + ", voidfalls " + (warden.FlopVoidfalls - voids),
                            flopped && warden.BellyFlops > flops && openIn && closedAfter && (warden.FlopVoidfalls > voids || warden.ArenaShiftsCast > shifts));
                    }
                    if (warden.Act == 0)
                    {
                        int c0 = warden.ComboStrings, p0 = warden.PunishesOpened;
                        for (int i = 0; i < 6 && warden.ServerDebugCombo(i); i++)
                            for (float t = 0f; t < 4f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("boss combos Marrowgut", "strings " + (warden.ComboStrings - c0) + ", punishes " + (warden.PunishesOpened - p0) + ", shard scatters " + warden.ShardScatters + ", heel stomps " + warden.HeelStomps,
                            warden.ComboStrings - c0 >= 3 && warden.PunishesOpened > p0 && warden.ShardScatters >= 1 && warden.HeelStomps >= 1);
                        int wf = warden.WallsFired;
                        warden.ServerDebugWall();
                        for (float t = 0f; t < 1.5f && warden.WallsFired == wf; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("marrowgut wall", "walls " + (warden.WallsFired - wf), warden.WallsFired > wf);
                    }
                    if (warden.Act == 1)
                    {
                        motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
                        for (float t = 0f; t < 3f && warden.Dashing; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        int a0 = warden.Anchors;
                        var from = warden.transform.position;
                        bool cast = warden.ServerDebugAnchor();
                        float moved = 0f;
                        for (float t = 0f; t < 3f; t += 0.1f) { moved = Mathf.Max(moved, Vector3.Distance(Flat3(warden.transform.position), Flat3(from))); hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("drowned anchor", "cast " + cast + ", anchors " + (warden.Anchors - a0) + ", reeled " + moved.ToString("F1") + " m", cast && warden.Anchors > a0 && moved > 4f);
                        for (float t = 0f; t < 2f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        int td0 = warden.TideDonuts;
                        warden.ServerDebugBlackTide(true);
                        for (float t = 0f; t < 3.5f && warden.TideDonuts == td0; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("drowned tide", "tides " + warden.BlackTides + ", donuts " + (warden.TideDonuts - td0), warden.BlackTides >= 1 && warden.TideDonuts > td0);
                        int r0 = warden.PatternsStarted;
                        warden.ServerDebugRiptide();
                        for (float t = 0f; t < 1.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("drowned riptide", "patterns " + (warden.PatternsStarted - r0) + ", bursts " + warden.RiptideBursts, warden.PatternsStarted > r0 && warden.RiptideBursts >= 1);
                        int s0 = warden.ArenaShiftsCast;
                        bool surged = warden.ServerDebugSurge();
                        Log("drowned surge", "cast " + surged + ", shifts " + (warden.ArenaShiftsCast - s0) + ", surges " + warden.DrownedSurges, warden.ArenaShiftsCast > s0 && warden.DrownedSurges >= 1);
                    }
                    if (warden.Act == 2)
                    {
                        for (float t = 0f; t < 3f && (warden.Dashing || warden.Punished); t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        warden.ServerDebugGuard(hp);
                        for (int k = 0; k < 4; k++) boss.Health.ServerDamage(10f, warden.transform.position + warden.transform.forward * 2f, local.NetworkObjectId);
                        for (float t = 0f; t < 2.5f; t += 0.1f) { boss.Health.ServerSetFraction(1f); hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        Log("aldous guard counter", "counters " + warden.GuardCounters, warden.GuardCounters >= 1);
                        for (float t = 0f; t < 1.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                        warden.ServerDebugGuard(hp);
                        for (int k = 0; k < 3; k++) boss.Health.Tag("Kick").ServerDamage(10f, warden.transform.position + warden.transform.forward * 2f, local.NetworkObjectId);
                        Log("aldous guard break", "punished " + warden.Punished + ", breaks " + warden.GuardBreaks, warden.Punished && warden.GuardBreaks >= 1);
                        for (float t = 0f; t < 3f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    }
                }

                if (boss is CardinalBrain cardinal)
                {
                    bool branded = cardinal.ServerDebugBrand();
                    yield return new WaitForSeconds(1.5f);
                    FaceBoss(local, boss);
                    yield return Shot(dir, "boss" + (depth + 1) + "_brand");
                    for (float t = 0f; t < CardinalBrain.BrandSeconds + 1.5f && cardinal.BrandsBurst == 0; t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                    Log("cardinal brand", "branded " + branded + ", burst " + cardinal.BrandsBurst + ", allies caught " + cardinal.LastBrandCaught, branded && cardinal.BrandsBurst == 1);
                    int pillars0 = cardinal.PillarsResolved;
                    int empty = cardinal.ServerDebugLattice(), cells = cardinal.LastLatticeCells;
                    for (float t = 0f; t < CardinalBrain.LatticeCast + CardinalBrain.LatticeTell + 0.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("cardinal lattice", "cells " + cells + ", empty " + empty + ", pillars " + (cardinal.PillarsResolved - pillars0),
                        empty >= 1 && empty <= Mathf.CeilToInt(cells * 0.25f) && cardinal.PillarsResolved - pillars0 == cells - empty);
                    int rows0 = cardinal.RowsFallen;
                    bool marched = cardinal.ServerDebugProcession();
                    for (float t = 0f; t < CardinalBrain.RowsMax * CardinalBrain.RowEvery + CardinalBrain.RowTell + 0.6f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("cardinal procession", "began " + marched + ", rows " + cardinal.LastProcessionRows + ", fallen " + (cardinal.RowsFallen - rows0),
                        marched && cardinal.LastProcessionRows >= 1 && cardinal.RowsFallen - rows0 == cardinal.LastProcessionRows);
                    int tolls0 = cardinal.TollsRung;
                    bool pealed = cardinal.ServerDebugPeal();
                    for (float t = 0f; t < CardinalBrain.PealTell + 2f * CardinalBrain.PealGap + 0.6f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("cardinal peal", "began " + pealed + ", tolls " + (cardinal.TollsRung - tolls0), pealed && cardinal.TollsRung - tolls0 >= CardinalBrain.PealTolls);
                    int waves0 = cardinal.RoseWaves;
                    cardinal.ServerDebugRose();
                    for (float t = 0f; t < 5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("cardinal rose", "waves " + (cardinal.RoseWaves - waves0), cardinal.RoseWaves - waves0 >= 2);
                    int descents0 = cardinal.HolyDescents, punish0 = cardinal.PunishesOpened;
                    bool descended = cardinal.ServerDebugDescent();
                    for (float t = 0f; t < 3f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("cardinal descent", "began " + descended + ", descents " + (cardinal.HolyDescents - descents0) + ", punishes " + (cardinal.PunishesOpened - punish0),
                        descended && cardinal.HolyDescents == descents0 + 1 && cardinal.PunishesOpened > punish0);
                }
                if (boss is GravewardenBrain gw)
                {
                    FaceBoss(local, boss);
                    int c0 = gw.ShieldCharges;
                    bool charged = gw.ServerDebugCharge();
                    yield return null;
                    bool charging = gw.Charging;
                    for (float t = 0f; t < 3.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("gravewarden charge", "began " + charged + ", charging " + charging + ", charges " + (gw.ShieldCharges - c0) + ", still charging " + gw.Charging, charged && charging && gw.ShieldCharges == c0 + 1 && !gw.Charging);
                    int r0 = gw.RendFans;
                    bool rent = gw.ServerDebugRend();
                    for (float t = 0f; t < 2.2f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("gravewarden rend", "began " + rent + ", fans " + (gw.RendFans - r0), rent && gw.RendFans == r0 + 2);
                    for (float t = 0f; t < 1f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int d0 = gw.DoorCrosses, p0 = gw.PatternsStarted;
                    gw.ServerDebugDoorCross();
                    yield return null;
                    Log("gravewarden door cross", "crosses " + (gw.DoorCrosses - d0) + ", patterns " + (gw.PatternsStarted - p0) + " running " + gw.PatternsRunning, gw.DoorCrosses == d0 + 1 && gw.PatternsStarted > p0 && gw.PatternsRunning >= 1);
                    for (float t = 0f; t < GravewardenBrain.CrossDuration + 1f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int e0 = gw.Exhales;
                    p0 = gw.PatternsStarted;
                    gw.ServerDebugExhale();
                    yield return null;
                    Log("gravewarden exhale", "exhales " + (gw.Exhales - e0) + ", patterns " + (gw.PatternsStarted - p0) + ", punished " + gw.Punished, gw.Exhales == e0 + 1 && gw.PatternsStarted >= p0 + 2 && gw.Punished);
                    for (float t = 0f; t < 4f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                }
                if (boss is TideLichBrain lich)
                {
                    int fans0 = lich.TidalFanBursts;
                    lich.ServerDebugTidalFan();
                    for (float t = 0f; t < 1.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("tide lich fan", "bursts " + (lich.TidalFanBursts - fans0), lich.TidalFanBursts > fans0);
                    int m0 = lich.Maelstroms, p0 = lich.PatternsStarted;
                    lich.ServerDebugMaelstrom();
                    for (float t = 0f; t < 1f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("tide lich maelstrom", "maelstroms " + (lich.Maelstroms - m0) + ", patterns " + (lich.PatternsStarted - p0), lich.Maelstroms == m0 + 1 && lich.PatternsStarted > p0);
                    for (float t = 0f; t < 6f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int s0 = lich.ArenaShiftsCast, f0 = lich.FloodsRisen;
                    lich.ServerDebugFloods();
                    for (float t = 0f; t < 11.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("tide lich floods", "shifts " + (lich.ArenaShiftsCast - s0) + ", floods " + (lich.FloodsRisen - f0), lich.ArenaShiftsCast - s0 >= 2 && lich.FloodsRisen - f0 >= 4);
                    for (float t = 0f; t < 3f && lich.Immune; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    int e0 = lich.Ebbs;
                    for (float t = 0f; t < 6f && lich.Ebbs == e0; t += 0.1f)
                    {
                        motor.Teleport(boss.transform.position + boss.transform.forward * 1.5f, local.transform.rotation);
                        hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f);
                    }
                    if (lich.Ebbs == e0) lich.ServerDebugEbb();
                    for (float t = 0f; t < 1f && !lich.Punished; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                    Log("tide lich ebb", "ebbs " + (lich.Ebbs - e0) + ", punished " + lich.Punished, lich.Ebbs > e0 && lich.Punished);
                    motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
                    bool tide = lich.ServerDebugLastTide();
                    Log("tide lich last tide", "began " + tide + ", whirls " + lich.LastTideWhirls, tide && lich.LastTide && lich.LastTideWhirls >= 1);
                }
                if (boss is UnsungBrain unsung)
                {
                    for (int e = 0; e < 4; e++)
                    {
                        unsung.ServerDebugEcho(e);
                        yield return new WaitForSeconds(0.8f);
                        FaceBoss(local, boss);
                        yield return Shot(dir, "boss" + (depth + 1) + "_echo" + e);
                        for (int k = 0; k < 10; k++) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                    }
                    Log("unsung echoes", "sung " + unsung.EchoesSung, unsung.EchoesSung >= 4);

                    unsung.ServerDebugEclipse();
                    for (float t = 0f; t < 2f && unsung.DawnPools.Count == 0; t += 0.1f) yield return new WaitForSeconds(0.1f);
                    int fallen = unsung.EclipsesFallen, dirges0 = unsung.DirgeRings;
                    if (unsung.DawnPools.Count > 0) motor.Teleport(unsung.DawnPools[0] + Vector3.up * 0.1f, local.transform.rotation);
                    yield return new WaitForSeconds(1f);
                    yield return Shot(dir, "boss" + (depth + 1) + "_dawn");
                    hp.ServerSetFraction(1f);
                    float before = hp.Current.Value;
                    for (float t = 0f; t < UnsungBrain.EclipseWarning + 1f && unsung.EclipsesFallen == fallen; t += 0.1f) yield return new WaitForSeconds(0.1f);
                    float safeLoss = before - hp.Current.Value;
                    Log("unsung eclipse", "pools " + unsung.DawnPools.Count + ", fell " + (unsung.EclipsesFallen > fallen) + ", lost in the light " + safeLoss.ToString("F0"), unsung.DawnPools.Count >= 2 && unsung.EclipsesFallen > fallen);
                    float gapErr = 180f;
                    if (unsung.DawnPools.Count > 0)
                    {
                        var pool = unsung.DawnPools[0];
                        foreach (var dp in unsung.DawnPools) if ((dp - local.transform.position).sqrMagnitude < (pool - local.transform.position).sqrMagnitude) pool = dp;
                        var toPool = pool - unsung.LastDirgeOrigin;
                        toPool.y = 0f;
                        gapErr = Mathf.Abs(Mathf.DeltaAngle(unsung.LastRingGap, Mathf.Atan2(toPool.x, toPool.z) * Mathf.Rad2Deg));
                    }
                    Log("unsung dawn gap", "rings " + (unsung.DirgeRings - dirges0) + ", gap error " + gapErr.ToString("F1"), unsung.DirgeRings > dirges0 && gapErr <= 10f);
                    motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
                }

                var bh = boss.GetComponent<Health>();
                motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
                for (int g = 0; g < boss.GateCount; g++)
                {
                    for (int k = 0; k < 60 && !boss.IsDead && boss.CurrentStance == BossBrain.Stance.Normal; k++)
                    {
                        bh.ServerDamage(bh.Max.Value * 0.05f, boss.transform.position - boss.transform.forward * 3f);
                        hp.ServerSetFraction(1f);
                        yield return new WaitForSeconds(0.12f);
                    }
                    var stance = boss.CurrentStance;
                    Log("boss phase " + boss.DisplayName + " #" + (g + 1), stance + " '" + boss.PhaseName.Value + "' at " + Mathf.RoundToInt(bh.Fraction * 100f) + "%", stance != BossBrain.Stance.Normal);
                    yield return new WaitForSeconds(0.9f);
                    FaceBoss(local, boss);
                    yield return Shot(dir, "boss" + (depth + 1) + "_phase" + (g + 1));
                    string phaseName = boss.PhaseName.Value.ToString();
                    if (stance == BossBrain.Stance.Transition)
                    {
                        for (float t = 0f; t < 5f && boss.Immune; t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        stance = boss.CurrentStance;
                        int wantForm = FormAfter(phaseName);
                        if (wantForm > 0) Log("boss form " + phaseName, "form " + boss.Form.Value, boss.Form.Value == wantForm);
                        yield return PhaseChecks(boss, phaseName, local, motor, at);
                    }
                    if (stance == BossBrain.Stance.Invulnerable)
                    {
                        int wards = boss.WardsLeft.Value;
                        yield return new WaitForSeconds(1.5f);
                        FaceBoss(local, boss);
                        yield return Shot(dir, "boss" + (depth + 1) + "_phase" + (g + 1) + "_warded");
                        foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                            if (!(e is BossBrain) && !e.IsDead) e.GetComponent<Health>().ServerDamage(1e6f, e.transform.position);
                        for (float t = 0f; t < 3f && boss.Immune; t += 0.2f) yield return new WaitForSeconds(0.2f);
                        Log("boss ward " + boss.DisplayName, wards + " wards killed, immune after: " + boss.Immune, wards > 0 && !boss.Immune);
                    }
                    else if (stance == BossBrain.Stance.Survival)
                    {
                        for (int k = 0; k < 20; k++) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        FaceBoss(local, boss);
                        yield return Shot(dir, "boss" + (depth + 1) + "_phase" + (g + 1) + "_survive");
                        for (float t = 0f; t < 16f && boss.Immune; t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                        Log("boss survival " + boss.DisplayName, "ended, immune after: " + boss.Immune, !boss.Immune);
                        if (boss is HollowKingBrain audience && phaseName == "Audience")
                            Log("king audience", "decrees " + audience.DecreesCast + ", cover " + audience.CoverStanding + ", crowns " + audience.CrownsOfBlades, audience.DecreesCast >= 3 && audience.CoverStanding == 3 && audience.CrownsOfBlades >= 1);
                    }
                    for (float t = 0f; t < 4f && boss.Immune; t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                }
            }

            Debug.Log("[Smoke] boss test done");
            Application.Quit(0);
        }

        private static int FormAfter(string phase) => phase switch
        {
            "The Last Morning" => 2,
            "Marrow Unbound" or "Last Stand" or "Drowned in Full" or "The Tide Turns" or "Banner of the Throne" or "The Last Crown" or "Crescendo" or "Last Rites" or "The Belly Opens" or "Echoes" => 1,
            _ => 0,
        };

        private static IEnumerator PhaseChecks(BossBrain boss, string phase, NetworkPlayer local, FirstPersonMotor motor, Vector3 at)
        {
            var hp = local.GetComponent<Health>();
            if (boss is GravewardenBrain gw && phase == "Last Stand")
            {
                Log("gravewarden shield thrown", "form " + gw.Form.Value + ", thrown " + gw.ShieldThrown + ", guard " + gw.GuardUp.Value, gw.Form.Value == 1 && gw.ShieldThrown && !gw.GuardUp.Value);
                var rushFrom = boss.transform.position + Flat3(boss.transform.forward).normalized * 8f;
                if (UnityEngine.AI.NavMesh.SamplePosition(rushFrom, out var rh, 3f, UnityEngine.AI.NavMesh.AllAreas)) rushFrom = rh.position;
                motor.Teleport(rushFrom + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(boss.transform.position - rushFrom)));
                yield return new WaitForSeconds(0.2f);
                int g0 = gw.GraveRushes, p0 = gw.PunishesOpened;
                bool rushed = gw.ServerDebugRush();
                bool counted = gw.GraveRushes == g0 + 1;
                for (float t = 0f; t < 2.5f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("gravewarden rush", "began " + rushed + ", counted " + counted + ", punishes " + (gw.PunishesOpened - p0), rushed && counted && gw.PunishesOpened > p0);
                motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
            }
            if (boss is CardinalBrain cardinal && phase == "Last Rites")
                Log("cardinal last rites", "form " + cardinal.Form.Value + ", shifts " + cardinal.ArenaShiftsCast, cardinal.Form.Value == 1 && cardinal.ArenaShiftsCast >= 1);
            if (boss is HollowKingBrain king && phase == "The Last Crown")
            {
                bool crowned = king.Form.Value == 1 && king.PatternsRunning >= 1;
                for (float t = 0f; t < 2f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("king last crown", "form " + king.Form.Value + ", patterns " + king.PatternsRunning + ", halo arms " + king.HaloArms, crowned && king.HaloArms >= 3);
            }
            if (boss is WardenBrain aldous && aldous.Act == 2 && phase == "Phalanx")
            {
                for (float t = 0f; t < 4f && aldous.RoyalLances == 0; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("aldous phalanx", "royal lances " + aldous.RoyalLances + ", immune " + aldous.Immune, aldous.RoyalLances >= 1 && !aldous.Immune);
            }
            if (boss is WardenBrain marrow && marrow.Act == 0 && phase == "Marrow Unbound")
            {
                int hw = marrow.HammerWaves;
                marrow.ServerDebugShards();
                Log("marrowgut hammer wave", "waves " + (marrow.HammerWaves - hw), marrow.HammerWaves > hw);
                var far = boss.transform.position + Flat3(local.transform.position - boss.transform.position).normalized * 10f;
                if (UnityEngine.AI.NavMesh.SamplePosition(far, out var fh, 3f, UnityEngine.AI.NavMesh.AllAreas)) far = fh.position;
                motor.Teleport(far + Vector3.up * 0.1f, Quaternion.LookRotation(Flat3(boss.transform.position - far)));
                int d0 = marrow.ColossusDrops;
                marrow.ServerDebugDrop();
                for (float t = 0f; t < 2.2f; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("marrowgut drop", "drops " + (marrow.ColossusDrops - d0), marrow.ColossusDrops > d0);
                motor.Teleport(at, Quaternion.LookRotation(boss.transform.position - at));
            }
            if (boss is WardenBrain choir && choir.Act == 3 && phase == "The Second Choir")
            {
                for (float t = 0f; t < WardenBrain.ChoirSecondCast + 3f && (choir.ChoirVoices == 0 || choir.PatternsRunning < choir.ChoirVoices); t += 0.2f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.2f); }
                int voices = choir.ChoirVoices, running = choir.PatternsRunning;
                choir.ServerDebugChoirVoice();
                yield return new WaitForSeconds(0.4f);
                Log("choir voices", "voices " + voices + ", patterns " + running + " -> " + choir.PatternsRunning, voices >= 3 && running >= 3 && choir.PatternsRunning == running - 1 && choir.ChoirVoices == voices - 1);
                int landed = choir.ChoirHymnsLanded;
                choir.ServerDebugSecond();
                for (float t = 0f; t < 6f && choir.ChoirHymnsLanded == landed; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("choir beat", "beat " + choir.ChoirBeat.ToString("F2") + ", error " + choir.ChoirLastBeatError.ToString("F3"), choir.ChoirHymnsLanded > landed && choir.ChoirLastBeatError >= 0f && choir.ChoirLastBeatError <= 0.05f);
            }
            if (boss is WardenBrain solo && solo.Act == 3 && phase == "Crescendo")
            {
                Log("choir crescendo", "form " + solo.Form.Value + ", voices " + solo.ChoirVoices, solo.Form.Value == 1 && solo.ChoirVoices == 0);
                int rings = solo.ChoirRequiemRings;
                for (float t = 0f; t < 4f && solo.ChoirRequiemRings == rings; t += 0.1f) { hp.ServerSetFraction(1f); yield return new WaitForSeconds(0.1f); }
                Log("choir requiem", "rings " + (solo.ChoirRequiemRings - rings), solo.ChoirRequiemRings > rings);
            }
        }

        private static void FaceBoss(NetworkPlayer local, BossBrain boss)
        {
            var look = boss.transform.position - local.transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.1f) local.transform.rotation = Quaternion.LookRotation(look);
        }

        private static FirstPersonMotor lobbyMotorFor(NetworkPlayer p) => p.GetComponent<FirstPersonMotor>();

        private static IEnumerator SamplePerf(string name)
        {
            yield return new WaitForSeconds(1f);
            float sum = 0f, worst = 0f, best = 1f;
            double cpu = 0, gpu = 0; int timed = 0, spikes = 0;
            long gcBytes = 0;
            var gcRec = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
            var timings = new FrameTiming[1];

            string[] markerNames = { "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate", "FixedUpdate.PhysicsFixedUpdate", "PostLateUpdate.UpdateCustomRenderPipeline",
                "PostLateUpdate.FinishFrameRendering", "GUI.Repaint", "GUIUtility.ProcessEvent", "PreLateUpdate.DirectorUpdateAnimationBegin", "Update.ScriptRunDelayedDynamicFrameRate", "PostLateUpdate.UpdateAllRenderers", "Inl_RenderCameraStack", "Culling" };
            var handles = new System.Collections.Generic.List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
            Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(handles);
            var markers = new System.Collections.Generic.List<(string, Unity.Profiling.ProfilerRecorder)>();
            foreach (var hnd in handles)
            {
                var desc = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(hnd);
                if (System.Array.IndexOf(markerNames, desc.Name) >= 0) markers.Add((desc.Name, Unity.Profiling.ProfilerRecorder.StartNew(desc.Category, desc.Name)));
            }
            var markerSum = new double[markers.Count];
            UI.UiTimer.Reset();
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                float dt = Time.unscaledDeltaTime;
                sum += dt; worst = Mathf.Max(worst, dt); best = Mathf.Min(best, dt);
                if (dt > 0.025f) spikes++;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0) { cpu += timings[0].cpuMainThreadFrameTime; gpu += timings[0].gpuFrameTime; timed++; }
                if (gcRec.Valid) gcBytes += gcRec.LastValue;
                for (int m = 0; m < markers.Count; m++) if (markers[m].Item2.Valid) markerSum[m] += markers[m].Item2.LastValue;
            }
            gcRec.Dispose();
            var parts = new System.Collections.Generic.List<string>();
            for (int m = 0; m < markers.Count; m++) { if (markerSum[m] > 0) parts.Add(markers[m].Item1 + " " + (markerSum[m] / 90.0 / 1e6).ToString("F2")); markers[m].Item2.Dispose(); }
            if (parts.Count > 0) Debug.Log("[PerfMarkers] " + name + ": " + string.Join(", ", parts));
            if (UI.UiTimer.Totals.Count > 0)
                Debug.Log("[PerfHud] " + name + ": " + string.Join(", ", UI.UiTimer.Totals.OrderByDescending(kv => kv.Value).Take(14).Select(kv => kv.Key + " " + (kv.Value / 90.0).ToString("F2"))));
            Debug.Log("[PerfSample] " + name + " mean " + (sum / 90f * 1000f).ToString("F1") + " ms (" + (90f / sum).ToString("F0") + " fps), best " + (best * 1000f).ToString("F1") + ", worst " + (worst * 1000f).ToString("F1") +
                ", cpu " + (timed > 0 ? (cpu / timed).ToString("F1") : "?") + " gpu " + (timed > 0 ? (gpu / timed).ToString("F1") : "?") + " ms, spikes>25ms " + spikes + ", gc " + (gcBytes / 90 / 1024) + " KB/frame" +
                ", renderers " + FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r => r.isVisible) + " visible, lights " + FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled) +
                ", top: " + string.Join(", ", FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.isVisible)
                    .GroupBy(r => (r.transform.parent != null ? r.transform.parent.name + "/" : "") + r.name).OrderByDescending(g => g.Count()).Take(10).Select(g => g.Key + " x" + g.Count())));
        }

        private static IEnumerator Shot(string dir, string name)
        {
            Debug.Log("[Perf] " + name + " " + (Time.smoothDeltaTime * 1000f).ToString("F1") + " ms, " +
                FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.enabled) + " lights on, " +
                FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.enabled && l.shadows != LightShadows.None) + " shadowed");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, name + ".png"));
            yield return null;
            yield return null;
        }

        private static float PathLength(UnityEngine.AI.NavMeshPath p)
        {
            float len = 0f;
            for (int i = 1; i < p.corners.Length; i++) len += Vector3.Distance(p.corners[i - 1], p.corners[i]);
            return len;
        }

        private static void ClearStrays(Vector3 around, float radius, EnemyBrain keep)
        {
            foreach (var stray in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (stray != null && stray != keep && !stray.IsDead && !(stray is BossBrain) && Vector3.Distance(stray.transform.position, around) < radius)
                    stray.GetComponent<Health>().ServerDamage(1e6f, stray.transform.position);
        }

        private static void Log(string check, string value, bool ok)
        {
            Debug.Log("[Smoke] " + (ok ? "PASS " : "FAIL ") + check + ": " + value);
        }
    }
}
