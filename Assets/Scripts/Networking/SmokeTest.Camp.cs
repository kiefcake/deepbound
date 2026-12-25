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
    public partial class SmokeTest
    {
        private void CheckLobby()
        {
            int dummies = FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None).Length;
            Log("lobby", "in lobby " + DungeonDirector.InLobby + ", " + dummies + " dummies", DungeonDirector.InLobby && dummies == Lobby.DummySpots.Length);
        }

        private IEnumerator CheckWorkstations()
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

        private IEnumerator CheckHearthBrazier()
        {
            var hb = dd.ServerSpawnHearth(local.transform.position + Quaternion.Euler(0f, 90f, 0f) * fwd2 * 2.5f);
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

        private void CheckCampBetweenFloors()
        {
            dc = DungeonDirector.Instance;
            pc = local.GetComponent<PlayerProgress>();
            Log("camp between floors", "in camp " + DungeonDirector.InLobby + ", next floor " + (dc.NextDepth.Value + 1) + ", kills kept " + pc.Kills.Value + ", gold " + pc.Gold.Value,
                DungeonDirector.InLobby && dc.RunInProgress && dc.NextDepth.Value == 1 && pc.Kills.Value > 0);
        }

        private IEnumerator CheckBlackjackRules()
        {
            var slotsT = FindObjectsByType<SlotMachine>(FindObjectsSortMode.None).FirstOrDefault();
            var bjT = FindObjectsByType<BlackjackTable>(FindObjectsSortMode.None).FirstOrDefault();
            catT = FindObjectsByType<CampCat>(FindObjectsSortMode.None).FirstOrDefault();
            var gp = local.GetComponent<PlayerProgress>();
            gm = local.GetComponent<FirstPersonMotor>();
            gp.ServerAddGold(200);
            slotOk = false;
            bjOk = false;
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
        }

        private IEnumerator CheckCatVerdict()
        {
            solid = 0;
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
        }

        private void CheckCampFolk()
        {
            Log("camp folk", FindObjectsByType<UI.CampChatter>(FindObjectsSortMode.None).Length + " chatter, figures " +
                (GameObject.Find("Smith") != null) + "/" + (GameObject.Find("Priest") != null) + "/" + (GameObject.Find("Tailor") != null) + "/" + (GameObject.Find("Driver") != null),
                FindObjectsByType<UI.CampChatter>(FindObjectsSortMode.None).Length == 1 && GameObject.Find("Smith") != null && GameObject.Find("Driver") != null);
        }

        private void CheckTentGamesAndTheCat()
        {
            Log("tent games and the cat", "slots " + slotOk + ", blackjack " + bjOk + ", cat " + (catT != null) + ", solid props " + solid, slotOk && bjOk && catT != null && solid > 10);
        }

        private void CheckCampStations()
        {
            gm.Teleport(Lobby.Origin + Vector3.up * 0.1f, local.transform.rotation);
            Log("camp stations", FindObjectsByType<Anvil>(FindObjectsSortMode.None).Length + " anvil, " +
                FindObjectsByType<MysteryCoffer>(FindObjectsSortMode.None).Length + " coffer, " + FindObjectsByType<Gong>(FindObjectsSortMode.None).Length + " gong",
                FindObjectsByType<Anvil>(FindObjectsSortMode.None).Length == 1 && FindObjectsByType<Gong>(FindObjectsSortMode.None).Length == 1);
        }

        private IEnumerator CheckAnvil()
        {
            progress2 = pc;
            motor2 = local.GetComponent<FirstPersonMotor>();

            var anvil = FindObjectsByType<Anvil>(FindObjectsSortMode.None).FirstOrDefault();
            if (anvil != null)
            {
                float attBefore = progress2.Value(Core.StatType.ATT);
                progress2.ServerAddEmbers(Anvil.Cost(0) + Anvil.Cost(1));
                var ap = anvil.transform.position + anvil.transform.forward * 1.6f + Vector3.up * 0.1f;
                motor2.Teleport(ap, Quaternion.LookRotation(-anvil.transform.forward));
                yield return new WaitForSeconds(0.2f);
                progress2.TemperRpc();
                yield return new WaitForSeconds(0.2f);
                progress2.TemperRpc();
                yield return new WaitForSeconds(0.3f);
                Log("anvil", "weapon +" + progress2.WeaponLevel.Value + ", ATT " + attBefore + " -> " + progress2.Value(Core.StatType.ATT) + ", embers left " + progress2.Embers.Value,
                    progress2.WeaponLevel.Value == 2 && progress2.Value(Core.StatType.ATT) > attBefore);

            var ddef = local.GetComponent<Health>().Defense;
            var gearDrop = GearDrop.ServerSpawn(new GearItem(GearId.OssuaryPlate, 1, 0), local.OwnerClientId, local.transform.position + local.transform.forward * 1.2f);
            yield return new WaitForSeconds(0.2f);
            int packBefore = progress2.BagCount;
            var armorBefore = progress2.Armor.Value;
            gearDrop.UseRpc(local.NetworkObject);
            yield return new WaitForSeconds(0.2f);

            bool intoPack = armorBefore.IsEmpty ? (progress2.BagCount == packBefore && progress2.Armor.Value.Id == (byte)GearId.OssuaryPlate)
                : (progress2.BagCount == packBefore + 1 && progress2.Armor.Value.Equals(armorBefore));
            Log("pickup to pack", (armorBefore.IsEmpty ? "empty slot, now wearing " + Gear.Name(progress2.Armor.Value) : "pack " + packBefore + " -> " + progress2.BagCount + ", worn unchanged " + progress2.Armor.Value.Equals(armorBefore)), intoPack);
            progress2.BagEquipRpc(progress2.BagCount - 1);
            yield return new WaitForSeconds(0.2f);
            Log("gear equip", "armor " + Gear.Name(progress2.Armor.Value) + ", DEF " + ddef + " -> " + local.GetComponent<Health>().Defense,
                progress2.Armor.Value.Kind == GearId.OssuaryPlate && local.GetComponent<Health>().Defense > ddef);

            var anvilJ = FindObjectsByType<Anvil>(FindObjectsSortMode.None).FirstOrDefault();
            var keepJ = local.transform.position;
            if (anvilJ != null) motor2.Teleport(anvilJ.transform.position + anvilJ.transform.forward * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.2f);
            int embersBefore = progress2.Embers.Value;
            var junk = GearDrop.ServerSpawn(new GearItem(GearId.Bloodstone, 0, 0), local.OwnerClientId, local.transform.position + local.transform.forward * 1.2f);
            yield return new WaitForSeconds(0.2f);
            junk.ScrapRpc(local.NetworkObject);
            yield return new WaitForSeconds(0.2f);
            Log("gear scrap", "embers " + embersBefore + " -> " + progress2.Embers.Value, progress2.Embers.Value > embersBefore);
            {
                progress2.ServerStow(new GearItem(GearId.LuckyKnucklebone, 0, 0));
                yield return new WaitForSeconds(0.1f);
                int e0 = progress2.Embers.Value, n0 = progress2.BagCount;
                progress2.BagScrapRpc(n0 - 1);
                yield return new WaitForSeconds(0.2f);
                Log("scrap at the anvil", "pack " + n0 + " -> " + progress2.BagCount + ", embers " + e0 + " -> " + progress2.Embers.Value,
                    progress2.BagCount == n0 - 1 && progress2.Embers.Value > e0);
            }
            motor2.Teleport(keepJ, local.transform.rotation);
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
                int grudge = progress2.Grudge(FolkId.Silas);
                int potionAfter = Shop.For(local.OwnerClientId, Shop.Vendor.Merchant)[0].Price;
                bool unhurt = silasHp.Current.Value >= silasHp.Max.Value;
                motor2.Teleport(Lobby.MerchantSpot + Vector3.right * 2.4f + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.2f);
                progress2.ServerAddGold(200);
                progress2.AmendsRpc(Shop.Vendor.Merchant);
                yield return new WaitForSeconds(0.3f);
                Log("struck folk", "grudge " + grudge + ", potion " + potionBefore + " -> " + potionAfter + ", unhurt " + unhurt + ", after amends grudge " + progress2.Grudge(FolkId.Silas),
                    grudge == 1 && potionAfter > potionBefore && unhurt && progress2.Grudge(FolkId.Silas) == 0);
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

            motor2.Teleport(Lobby.YardSpot + Vector3.right * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.2f);
            progress2.ServerAddGold(400);
            var yard = Shop.For(local.OwnerClientId, Shop.Vendor.Yard);
            int drillIdx = System.Array.FindIndex(yard, it => it.Kind == Shop.ItemKind.Drill && it.Stat == Core.StatType.ATT);
            if (drillIdx >= 0)
            {
                float drillAtt = progress2.Value(Core.StatType.ATT);
                int priceBefore = yard[drillIdx].Price;
                progress2.BuyRpc(Shop.Vendor.Yard, drillIdx);
                yield return new WaitForSeconds(0.3f);
                int priceAfter = Shop.For(local.OwnerClientId, Shop.Vendor.Yard)[drillIdx].Price;
                Log("drills", "ATT " + drillAtt + " -> " + progress2.Value(Core.StatType.ATT) + ", price " + priceBefore + " -> " + priceAfter,
                    progress2.Value(Core.StatType.ATT) > drillAtt && priceAfter > priceBefore);
            }
            else Log("drills", "no drill board at camp", false);

            bool leftReach = Shop.InReach(Shop.Vendor.Carriage, Lobby.CarriageAt + new Vector3(-2.1f, 0f, 2.2f));
            bool rightReach = Shop.InReach(Shop.Vendor.Carriage, Lobby.CarriageAt + new Vector3(2.1f, 0f, 2.6f));
            bool notFromSeats = !Shop.InReach(Shop.Vendor.Carriage, CarriageRide.Instance != null ? CarriageRide.Instance.SeatGround(1) : Lobby.CarriageAt);
            Log("corwin reach", "left " + leftReach + ", right " + rightReach + ", not from the seats " + notFromSeats, leftReach && rightReach && notFromSeats);
            motor2.Teleport(Lobby.CarriageAt + new Vector3(2.2f, 0.1f, 2.2f), local.transform.rotation);
            yield return new WaitForSeconds(0.2f);
            progress2.ServerAddGold(400);
            var cart = Shop.For(local.OwnerClientId, Shop.Vendor.Carriage);
            int saltIdx = System.Array.FindIndex(cart, it => it.Kind == Shop.ItemKind.Salts);
            if (saltIdx >= 0)
            {
                progress2.BuyRpc(Shop.Vendor.Carriage, saltIdx);
                yield return new WaitForSeconds(0.3f);
                bool hadSalts = progress2.Salts.Value;
                var lifeS = local.GetComponent<PlayerLife>();
                var hS = local.GetComponent<Health>();
                for (int k = 0; k < 3 && !lifeS.Downed.Value; k++) { hS.ServerDamage(hS.Max.Value * 5f, local.transform.position + Vector3.forward); yield return new WaitForSeconds(0.2f); }
                bool wentDown = lifeS.Downed.Value;
                for (float t = 0f; t < 7f && lifeS.Downed.Value; t += 0.2f) yield return new WaitForSeconds(0.2f);
                Log("smelling salts", "bought " + hadSalts + ", went down " + wentDown + ", up again " + !lifeS.Downed.Value + " at " + Mathf.RoundToInt(hS.Fraction * 100f) + "%, used " + !progress2.Salts.Value,
                    hadSalts && wentDown && !lifeS.Downed.Value && !progress2.Salts.Value);
                hS.ServerSetFraction(1f);
            }
            else Log("smelling salts", "Corwin sells none", false);

            motor2.Teleport(Lobby.ShrineSpot + Vector3.left * 2.4f + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.2f);
            progress2.ServerAddGold(300);
            var shrineStock = Shop.For(local.OwnerClientId, Shop.Vendor.Shrine);
            int prayerIdx = System.Array.FindIndex(shrineStock, it => it.Kind == Shop.ItemKind.Prayer);
            if (prayerIdx >= 0)
            {
                progress2.BuyRpc(Shop.Vendor.Shrine, prayerIdx);
                yield return new WaitForSeconds(0.3f);
                bool prayed = progress2.PrayedFor.Value;
                var ph = local.GetComponent<Health>();

                int blows = 0;
                for (; blows < 3 && progress2.PrayedFor.Value; blows++)
                {
                    ph.ServerSetFraction(1f);
                    ph.ServerDamage(ph.Max.Value * 5f, local.transform.position + Vector3.forward);
                    yield return new WaitForSeconds(0.2f);
                }
                bool caught = ph.Current.Value >= 0.5f && !local.GetComponent<PlayerLife>().Downed.Value && !progress2.PrayedFor.Value;
                Log("paid prayer", "bought " + prayed + ", killing blow left " + ph.Current.Value.ToString("F0") + " hp, spent " + !progress2.PrayedFor.Value +
                    " (blows " + blows + ", shield " + ph.Shield.Value.ToString("F0") + ", whisker " + progress2.CatWhisker.Value + ")", prayed && caught);
                ph.ServerSetFraction(1f);
            }
            else Log("paid prayer", "not on sale at the shrine", false);

            var mpos = Lobby.AnvilSpot;
            motor2.Teleport(mpos + Vector3.left * 2.4f + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.2f);
            progress2.ServerAddGold(500);
            int goldNow = progress2.Gold.Value;
            var stock = sStock;
            int gearIndex = System.Array.FindIndex(stock, it => it.Kind == Shop.ItemKind.Gear);
            int dropsBeforeBuy = FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
            progress2.BuyRpc(Shop.Vendor.Smith, gearIndex);
            yield return new WaitForSeconds(0.3f);
            Log("shop gear", "bought " + stock[gearIndex].Name + " for " + stock[gearIndex].Price + ", gold " + goldNow + " -> " + progress2.Gold.Value + ", sold-out: " + progress2.CannotBuyReason(Shop.Vendor.Smith, gearIndex),
                progress2.Gold.Value == goldNow - stock[gearIndex].Price && FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length == dropsBeforeBuy + 1 && progress2.CannotBuyReason(Shop.Vendor.Smith, gearIndex) == "Sold");

            {
                var flasksC = local.GetComponent<Flasks>();
                int hpPot = System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Potion && r.Arg == 0);
                int edge = System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Edge);
                int calt = System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Caltrops);
                progress2.Parts.Value = 0;
                string refused = progress2.CannotCraftReason(hpPot);
                while (flasksC.ServerTakeOne(Flasks.Kind.Health)) { }
                progress2.ServerAddPart(Part.Bone, 200); progress2.ServerAddPart(Part.Cloth, 200); progress2.ServerAddPart(Part.Iron, 200);
                int potsBefore = flasksC.Count(Flasks.Kind.Health);
                float craftAtt0 = progress2.AttackMultiplier;
                progress2.CraftRpc((byte)hpPot);
                progress2.CraftRpc((byte)edge);
                progress2.CraftRpc((byte)calt);
                yield return new WaitForSeconds(0.3f);
                var r0 = Crafting.Recipes[hpPot]; var r1 = Crafting.Recipes[edge]; var r2 = Crafting.Recipes[calt];
                bool spent = progress2.PartCount(Part.Bone) == 200 - r0.Bone - r1.Bone - r2.Bone && progress2.PartCount(Part.Iron) == 200 - r0.Iron - r1.Iron - r2.Iron;
                Log("crafting", "refused with no parts: '" + refused + "', potion " + potsBefore + " -> " + flasksC.Count(Flasks.Kind.Health) + ", attack x" + craftAtt0.ToString("F3") + " -> x" + progress2.AttackMultiplier.ToString("F3")
                    + ", caltrops " + progress2.ToolCount(CraftKind.Caltrops) + " readied " + progress2.ReadiedTool + ", parts spent " + spent,
                    refused != null && flasksC.Count(Flasks.Kind.Health) == potsBefore + 1 && progress2.AttackMultiplier > craftAtt0 * 1.02f && progress2.ToolCount(CraftKind.Caltrops) == 1
                    && progress2.ReadiedTool == CraftKind.Caltrops && spent);
                progress2.Parts.Value = 0;
            }

            {
                var lnp = local.GetComponent<NetworkPlayer>();
                ushort bitsWas = lnp.LegacyBits.Value;
                int caltL = System.Array.FindIndex(Crafting.Recipes, r => r.Kind == CraftKind.Caltrops);
                lnp.LegacyBits.Value = 0;
                float radiusPlain = PetCompanion.FetchRadiusOf(lnp);
                int capPlain = Crafting.ToolCap(progress2);
                lnp.LegacyBits.Value = (ushort)((1 << (int)Boon.Tinker) | (1 << (int)Boon.KeenCompanion));
                float radiusKeen = PetCompanion.FetchRadiusOf(lnp);
                int capTinker = Crafting.ToolCap(progress2);
                progress2.Parts.Value = 0;
                progress2.ServerAddPart(Part.Iron, 600);
                for (int n = 0; n < 9; n++) progress2.CraftRpc((byte)caltL);
                yield return new WaitForSeconds(0.4f);
                int caltrops = progress2.ToolCount(CraftKind.Caltrops);
                string capReason = progress2.CannotCraftReason(caltL);
                bool boonsHeld = Legacy.Has(lnp, Boon.Tinker) && Legacy.Has(lnp, Boon.KeenCompanion) && !Legacy.Has(lnp, Boon.Packrat);
                lnp.LegacyBits.Value = 0;
                string capReasonPlain = progress2.CannotCraftReason(caltL);
                lnp.LegacyBits.Value = bitsWas;
                progress2.Parts.Value = 0;
                Log("legacy boons", "pet radius " + radiusPlain + " -> " + radiusKeen + ", tool cap " + capPlain + " -> " + capTinker + ", caltrops crafted " + caltrops + " ('" + capReason + "', without Tinker '" + capReasonPlain + "'), bits read " + boonsHeld
                    + ", boons listed " + Legacy.All.Length,
                    Mathf.Approximately(radiusPlain, 8f) && Mathf.Approximately(radiusKeen, 12f) && capPlain == 5 && capTinker == 8 && caltrops == 8 && capReason == "Carrying 8" && capReasonPlain == "Carrying 5"
                    && boonsHeld && Legacy.All.Length == System.Enum.GetValues(typeof(Boon)).Length);
            }

            {
                var dirH = World.DungeonDirector.Instance;

                int nextWas = dirH.NextDepth.Value;
                bool refusedMidRun = !dirH.RunInProgress || progress2.CannotBringHeirloom(1) != null;
                dirH.NextDepth.Value = 0;
                bool campH = DungeonDirector.InLobby && !dirH.RunInProgress && refusedMidRun;

                var trayWas = new System.Collections.Generic.List<(Loot.Relic r, int tier)>();
                for (int ri = 0; ri < Loot.Relics.Count; ri++) if (progress2.HasRelic((Loot.Relic)ri)) trayWas.Add(((Loot.Relic)ri, progress2.RelicTier((Loot.Relic)ri)));
                foreach (var (r, _) in trayWas) progress2.ServerDebugRemoveRelic(r);
                Loot.Relic heir = Loot.Relic.VampiricFang;
                for (int ri = 0; ri < Loot.Relics.Count; ri++) if (!progress2.HasRelic((Loot.Relic)ri) && Loot.Relics.Scales((Loot.Relic)ri) && !trayWas.Exists(t => t.r == (Loot.Relic)ri)) { heir = (Loot.Relic)ri; break; }
                bool badRefused = !progress2.ServerBringHeirloom(0) && !progress2.ServerBringHeirloom(250);
                bool brought = progress2.ServerBringHeirloom((int)heir + 1);
                bool carried = progress2.HasRelic(heir) && progress2.RelicTier(heir) == 0 && progress2.HeirloomPending == (int)heir;
                bool twice = !progress2.ServerBringHeirloom((int)heir + 1);

                progress2.ServerDebugRemoveRelic(heir);
                progress2.ServerGrantHeirloom();
                bool regranted = progress2.HasRelic(heir) && progress2.HeirloomPending == -1;
                progress2.ServerDebugRemoveRelic(heir);
                progress2.ServerDebugClearHeirloom();
                bool heirGone = !progress2.HasRelic(heir);
                foreach (var (r, tier) in trayWas) for (int t = 0; t <= tier; t++) progress2.ServerAddRelic(r);
                dirH.NextDepth.Value = nextWas;
                Log("heirloom", "camp (and refused mid-run) " + campH + ", " + heir + " brought " + brought + ", carried tier 0 " + carried + ", second refused " + twice + ", bad ids refused " + badRefused + ", regranted at run start " + regranted,
                    campH && brought && carried && twice && badRefused && regranted && heirGone);
            }
            var anvilAgain = FindObjectsByType<Anvil>(FindObjectsSortMode.None).First();
            motor2.Teleport(anvilAgain.transform.position + anvilAgain.transform.forward * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.2f);

            motor2.Teleport(World.Lobby.RunewrightSpot + Vector3.back * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.2f);
            Log("ysolde reachable", "rune work by her stones " + progress2.AtRunewright, progress2.AtRunewright);

            var barkeep = FindAnyObjectByType<TavernKeep>();
            var band = FindAnyObjectByType<TavernBand>();
            if (barkeep != null && band != null)
            {
                motor2.Teleport(barkeep.transform.position + barkeep.transform.forward * 1.2f + Vector3.up * 0.1f, Quaternion.LookRotation(-barkeep.transform.forward));
                yield return new WaitForSeconds(0.2f);
                progress2.ServerAddGold(100);
                int g0 = progress2.Gold.Value;
                var deb = local.GetComponent<PlayerDebuffs>();
                barkeep.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.7f);
                int drunk1 = deb.Drunk;
                barkeep.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.7f);
                bool inside = Lobby.InTavern(barkeep.transform.position);
                Log("tavern mead", "two horns: drunk " + drunk1 + " then " + deb.Drunk + " (" + PlayerDebuffs.DrunkName(deb.Drunk) + "), paid " + (g0 - progress2.Gold.Value) + ", damage x" + deb.DamageMultiplier.ToString("F2") + ", bar inside the tavern " + inside,
                    drunk1 == 1 && deb.Drunk == 2 && g0 - progress2.Gold.Value == 2 * TavernKeep.MeadPrice && deb.DamageMultiplier > 1.05f && inside);
                deb.DrunkLevel.Value = 0;
                int song0 = band.Song.Value;
                motor2.Teleport(band.transform.position + band.transform.forward * 1.4f + Vector3.up * 0.1f, Quaternion.LookRotation(-band.transform.forward));
                yield return new WaitForSeconds(0.2f);
                g0 = progress2.Gold.Value;
                band.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.3f);
                Log("tavern band", "song " + song0 + " -> " + band.Song.Value + " (\"" + TavernBand.SongName(band.Song.Value) + "\"), paid " + (g0 - progress2.Gold.Value),
                    band.Song.Value == (song0 + 1) % Art.TavernMusic.Songs.Length && g0 - progress2.Gold.Value == TavernBand.Fee);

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

            motor2.Teleport(World.Lobby.RunewrightSpot + Vector3.back * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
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

            float potBefore = progress2.Potency(Classes.AbilitySlot.Q);
            int sigilsBefore = progress2.Sigils.Value;
            progress2.ServerAddSigil();
            progress2.ServerAddSigil();
            progress2.EmpowerRpc(0, false);
            yield return new WaitForSeconds(0.2f);
            progress2.EmpowerRpc(0, true);
            yield return new WaitForSeconds(0.2f);
            Log("ability rank", "Q rank " + progress2.RankQ.Value + ", sigils left " + progress2.Sigils.Value + ", picks " + progress2.Pick(Classes.AbilitySlot.Q, 1) + "/" + progress2.Pick(Classes.AbilitySlot.Q, 2) + "/" + progress2.Pick(Classes.AbilitySlot.Q, 3) + ", potency x" + potBefore.ToString("F2") + " -> x" + progress2.Potency(Classes.AbilitySlot.Q).ToString("F2"),
                progress2.RankQ.Value == 3 && progress2.Sigils.Value == sigilsBefore && progress2.A(Classes.AbilitySlot.Q, 1) && progress2.B(Classes.AbilitySlot.Q, 2) && progress2.Pick(Classes.AbilitySlot.Q, 3) == 0
                && progress2.Potency(Classes.AbilitySlot.Q) > potBefore);

            {
                var farSpot = Lobby.MerchantSpot + Vector3.right * 2f;
                var backTo = local.transform.position;
                motor2.Teleport(farSpot + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.2f);
                bool campWide = Anvil.Near(local.transform.position) == null && Anvil.Reach(local.transform.position) != null && progress2.AtRunewright;
                int ultSigils = progress2.Sigils.Value;
                float rate0 = progress2.UltChargeRate;
                for (int i = 0; i < 5; i++) progress2.ServerAddSigil();
                progress2.EmpowerUltRpc(false);
                yield return new WaitForSeconds(0.2f);
                progress2.EmpowerUltRpc(true);
                yield return new WaitForSeconds(0.2f);
                bool ranked = progress2.UltRank.Value == 3 && progress2.UltA(1) && progress2.UltB(2) && progress2.Sigils.Value == ultSigils && progress2.UltChargeRate > rate0;
                Log("ultimate rank", "camp-wide " + campWide + ", rank " + progress2.UltRank.Value + ", picks " + progress2.UltPick(1) + "/" + progress2.UltPick(2) + ", sigils " + ultSigils + " -> " + progress2.Sigils.Value + ", charge x" + progress2.UltChargeRate.ToString("F2"),
                    campWide && ranked);

                string kitName = Ultimates.Name(progress2.ClassId.Value);
                bool knight = progress2.ClassId.Value == Classes.ClassId.Knight;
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
                Log("ultimate upgrade", kitName + " option " + Classes.UltimateRanks.Get(progress2.ClassId.Value, 1, false).Name + (knight ? ", healed inside the circle " + healed : ", not a knight"),
                    healed && Classes.UltimateRanks.Get(progress2.ClassId.Value, 2, true).Name.Length > 0);
                progress2.UltRank.Value = 1;
                progress2.UltChoice.Value = 0;
                local.GetComponent<Ultimates>().Charge.Value = 0f;

                int forgeLevel = progress2.WeaponLevel.Value, forgeEmbers = progress2.Embers.Value, forgeGold = progress2.Gold.Value;
                bool forgeBlocked = progress2.WeaponChoicePending || forgeLevel >= Anvil.MaxLevel;
                progress2.Gold.Value = 0;
                progress2.ServerAddEmbers(forgeLevel < Anvil.MaxLevel ? Anvil.Cost(forgeLevel) : 0);
                bool forged = progress2.ServerAutoForge();
                bool forgeOk = forgeBlocked || (forged && progress2.WeaponLevel.Value == forgeLevel + 1 && progress2.Gold.Value == 0);
                int forgedTo = progress2.WeaponLevel.Value;
                for (int lv = progress2.WeaponLevel.Value; lv > forgeLevel; lv--)
                {
                    progress2.ServerAddBonus(Core.StatType.ATT, -Classes.ClassDefinition.WeaponAttPerLevel);
                    progress2.ServerAddBonus(Core.StatType.DEX, -Classes.ClassDefinition.WeaponDexPerLevel);
                }
                progress2.WeaponLevel.Value = forgeLevel;
                progress2.Embers.Value = forgeEmbers;
                progress2.Gold.Value = forgeGold;
                Log("auto forge", "+" + forgeLevel + " -> +" + forgedTo + " with no gold" + (forgeBlocked ? " (a choice is open)" : "") + ", pending choices " + progress2.PendingChoices,
                    forgeOk);

                var mythicFoe = Health.All.FirstOrDefault(h => h != null && h.Team == Team.Enemies && h.IsAlive);
                bool hadRuin = progress2.HasRelic(Relic.HourglassOfRuin);
                progress2.ServerAddRelic(Relic.HourglassOfRuin);
                float ruinOut = mythicFoe != null ? MythicRelics.Outgoing(mythicFoe, progress2) : MythicRelics.RuinDealt;
                float ruinIn = MythicRelics.Taken(progress2);
                if (!hadRuin) progress2.ServerRemoveRelic(Relic.HourglassOfRuin);
                ushort marked = Classes.Weapons.WithMark(Classes.Weapons.Pack(Classes.Weapons.FirstId + 1, 3), Classes.WeaponMark.Splitting);
                bool packs = Classes.Weapons.MarkOf(marked) == Classes.WeaponMark.Splitting && Classes.Weapons.RarityOf(marked) == 3 && Classes.Weapons.IdOf(marked) == Classes.Weapons.FirstId + 1
                    && Classes.Weapons.Label(marked).StartsWith("Splitting");
                Log("mythic relics", "Hourglass out x" + ruinOut.ToString("F2") + " in x" + ruinIn.ToString("F2") + ", rarity " + Relics.RarityName(Relics.Rarity(Relic.DominoSkull)) + ", mark '" + Classes.Weapons.Label(marked) + "'",
                    Mathf.Abs(ruinOut - MythicRelics.RuinDealt) < 0.01f && Mathf.Abs(ruinIn - MythicRelics.RuinTaken) < 0.01f && Relics.Rarity(Relic.LodestoneHeart) == RelicRarity.Mythic && packs);
                motor2.Teleport(backTo + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.2f);
            }

            int qBefore = progress2.Rank(Classes.AbilitySlot.Q), eBefore = progress2.Rank(Classes.AbilitySlot.E);

            Log("warden legendaries", "names " + Gear.BaseName(GearId.MarrowgutsRib) + " / " + Gear.BaseName(GearId.GorrsHide) + ", slots " + Gear.SlotOf(GearId.AldousOath),
                Gear.BaseName(GearId.ChoirmastersBaton) != "Nothing" && Gear.SlotOf(GearId.DrownedKnightsMail) == GearSlot.Armor && Gear.Effect(GearId.MarrowgutsRib).Length > 0);
            {
                var hpM = local.GetComponent<Health>();
                float f0 = hpM.Fraction;
                var keep = progress2.ServerEquip(new GearItem(GearId.MartyrsShell, 3, 2));
                hpM.ServerSetFraction(1f);
                float full = progress2.AttackMultiplier;
                hpM.ServerSetFraction(0.2f);
                float low = progress2.AttackMultiplier;
                hpM.ServerSetFraction(Mathf.Max(0.5f, f0));
                if (keep.IsEmpty) progress2.ServerUnequip(GearSlot.Armor); else progress2.ServerEquip(keep);
                bool floors = DungeonDirector.PanoplyFloor(1) && DungeonDirector.PanoplyFloor(4) && !DungeonDirector.PanoplyFloor(0) && !DungeonDirector.PanoplyFloor(9);
                Log("panoply armour", "floors " + floors + ", martyr x" + (low / full).ToString("F2") + ", pieces " + Gear.PanoplyPieces.Length + ", " + Gear.BaseName(GearId.SunwardPlate),
                    floors && low > full * 1.25f && Gear.PanoplyPieces.Length == 4 && Gear.SlotOf(GearId.Rimecloak) == GearSlot.Armor);
            }
            {
                var oldArmor = progress2.ServerEquip(new GearItem(GearId.GorrsHide, 3, 2));
                var gdeb = progress2.GetComponent<PlayerDebuffs>();
                gdeb.ServerCleanse();
                gdeb.ServerPoison(3f, 5f);
                yield return null;
                bool immune = !gdeb.Poisoned;
                if (!oldArmor.IsEmpty) progress2.ServerEquip(oldArmor);
                gdeb.ServerPoison(3f, 5f);
                yield return null;
                bool back = gdeb.Poisoned;
                gdeb.ServerCleanse();
                Log("hide of gorr", "immune while worn " + immune + ", poisoned once off " + back, immune && (oldArmor.IsEmpty || back));
            }
            var oldCharm = progress2.ServerEquip(new GearItem(GearId.HollowCrown, 3, 2));
            Log("legendary crown", "Q " + qBefore + " -> " + progress2.Rank(Classes.AbilitySlot.Q) + ", E " + eBefore + " -> " + progress2.Rank(Classes.AbilitySlot.E),
                progress2.Rank(Classes.AbilitySlot.E) == Mathf.Min(3, eBefore + 1));
            if (!oldCharm.IsEmpty) progress2.ServerEquip(oldCharm);

            motor2.Teleport(anvilAgain.transform.position + anvilAgain.transform.forward * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
            yield return new WaitForSeconds(0.2f);
                progress2.ServerAddEmbers(Anvil.Cost(2));
                progress2.TemperRpc();
                yield return new WaitForSeconds(0.2f);
                bool gated = progress2.WeaponLevel.Value == 2;
                progress2.ChoosePathRpc(1);
                yield return new WaitForSeconds(0.2f);
                progress2.TemperRpc();
                yield return new WaitForSeconds(0.2f);
                Log("weapon path", "gated before choosing: " + gated + ", path " + progress2.WeaponPath.Value + ", weapon +" + progress2.WeaponLevel.Value,
                    gated && progress2.WeaponPath.Value == 1 && progress2.WeaponLevel.Value == 3);

                var wcls = progress2.ClassId.Value;
                progress2.ServerResetWeapons();
                bool heirExpected = Classes.Heirlooms.Has(wcls);
                ushort heirItem = Classes.Weapons.Pack(Classes.Weapons.HeirloomId(wcls), 2);
                bool heirGiven = progress2.ServerGiveWeapon(heirItem);
                bool heirStowed = progress2.ClassWeaponHeld;
                progress2.ServerEquip(1);
                bool heirDrawn = progress2.HeirloomDrawn;
                bool pathAside = !progress2.OnPath(1);
                progress2.ServerEquip(0);
                bool pathBack = progress2.OnPath(1);
                Log("heirloom", wcls + " given " + heirGiven + " (has one " + heirExpected + "), drawn when equipped " + heirDrawn + ", path set aside while drawn " + pathAside + ", back when unequipped " + pathBack,
                    heirGiven == heirExpected && heirDrawn && pathAside && pathBack);
                Log("heirloom confirm", "picked up without swapping " + heirStowed, heirStowed);

                progress2.ServerResetWeapons();
                int wBase = Classes.Weapons.HeirloomId(wcls);
                ushort wA = Classes.Weapons.Pack(wBase + 1, 1), wB = Classes.Weapons.Pack(wBase + 2, 3), wC = Classes.Weapons.Pack(wBase, 0), wD = Classes.Weapons.Pack(wBase + 1, 0);
                bool rackFilled = progress2.ServerGiveWeapon(wA) && progress2.ServerGiveWeapon(wB) && progress2.ServerGiveWeapon(wC);
                bool rackFull = !progress2.ServerGiveWeapon(wD);
                float rarityBase = progress2.AttackMultiplier;
                bool rackEquip = progress2.ServerEquip(2) && progress2.EquippedItem.Value == wB && progress2.AltWeaponDrawn && progress2.AttackMultiplier > rarityBase * 1.1f;
                bool rackUnequip = progress2.ServerEquip(0) && progress2.ClassWeaponHeld && Mathf.Approximately(progress2.AttackMultiplier, rarityBase);
                progress2.ServerEquip(1);
                var dropped = progress2.ServerDropWeapon(1);
                bool rackDrop = dropped != null && (ushort)dropped.Amount.Value == wA && progress2.RackAt(0) == 0 && progress2.ClassWeaponHeld;
                bool rackOtherClass = !Classes.Weapons.Fits(wA, (Classes.ClassId)(((int)wcls + 1) % 7));
                bool rackPickup = dropped != null && progress2.ServerGiveWeapon((ushort)dropped.Amount.Value) && progress2.RackAt(0) == wA;
                if (dropped != null && dropped.IsSpawned) dropped.NetworkObject.Despawn();
                progress2.ServerResetWeapons();
                Log("weapon rack", "filled " + rackFilled + ", fourth refused " + rackFull + ", equip " + rackEquip + ", unequip " + rackUnequip + ", drop " + rackDrop + ", other class refused " + rackOtherClass + ", pickup " + rackPickup,
                    rackFilled && rackFull && rackEquip && rackUnequip && rackDrop && rackOtherClass && rackPickup);
            }
            else Log("anvil", "none at camp", false);
        }

        private IEnumerator CheckMysteryCoffer()
        {
            var coffer = FindObjectsByType<MysteryCoffer>(FindObjectsSortMode.None).FirstOrDefault();
            if (coffer != null)
            {
                progress2.ServerAddGold(MysteryCoffer.Price * 2);
                motor2.Teleport(coffer.transform.position + coffer.transform.forward * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.2f);
                int g1 = progress2.Gold.Value;
                int things = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
                coffer.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.3f);
                bool mine = coffer.Opener.Value == local.OwnerClientId;
                coffer.ServerPicked(progress2, true);
                coffer.ServerPicked(progress2, true);
                int locks = coffer.Locks.Value;
                coffer.ServerTake(progress2);
                int after = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
                bool prized = after > things;
                yield return new WaitForSeconds(0.3f);
                coffer.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.3f);

                after = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
                coffer.ServerPicked(progress2, false);
                int afterSnap = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Length + FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
                bool free = coffer.Opener.Value == MysteryCoffer.NoOne;
                Log("mystery coffer", "bought " + mine + ", locks " + locks + ", prized " + prized + ", snap: " + after + " -> " + afterSnap + ", gold " + g1 + " -> " + progress2.Gold.Value + ", free again " + free,
                    mine && locks == 2 && prized && afterSnap == after && progress2.Gold.Value == g1 - MysteryCoffer.Price * 2 && free);
            }
        }

        private IEnumerator CheckBoneReelsPot()
        {
            var reelsT = FindObjectsByType<SlotMachine>(FindObjectsSortMode.None).FirstOrDefault();
            if (reelsT != null)
            {
                progress2.ServerAddGold(100);
                int pot0 = reelsT.Pot.Value, g2 = progress2.Gold.Value;
                reelsT.ServerSettle(progress2, new[] { SlotMachine.Symbol.Crown, SlotMachine.Symbol.Skull, SlotMachine.Symbol.Bone }, -1, SlotMachine.Stake);
                int pot1 = reelsT.Pot.Value;
                int nudgeWin = reelsT.ServerSettle(progress2, new[] { SlotMachine.Symbol.Crown, SlotMachine.Symbol.Crown, SlotMachine.Symbol.Crown }, 0, SlotMachine.NudgeCost);
                int pairOnNudge = reelsT.ServerSettle(progress2, new[] { SlotMachine.Symbol.Coin, SlotMachine.Symbol.Coin, SlotMachine.Symbol.Skull }, 0, SlotMachine.NudgeCost);
                yield return new WaitForSeconds(2.5f);
                Log("bone reels pot", "pot " + pot0 + " -> " + pot1 + " after a loss, three crowns paid " + nudgeWin + " (pot now " + reelsT.Pot.Value + "), a pair on a nudge paid " + pairOnNudge,
                    pot1 > pot0 && nudgeWin == pot1 && reelsT.Pot.Value == SlotMachine.PotSeed + 2 && pairOnNudge == 0);
            }
        }

        private IEnumerator CheckShrine()
        {
            var shrineT = FindObjectsByType<Shrine>(FindObjectsSortMode.None).FirstOrDefault();
            if (shrineT != null)
            {
                progress2.ServerAddGold(Blessings.Price(DungeonDirector.GearDepth) * 2);
                motor2.Teleport(Lobby.ShrineSpot + shrineT.transform.forward * 1.6f + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.2f);
                var bStock = Shop.For(local.OwnerClientId, Shop.Vendor.Shrine);
                int offers = bStock.Count(it => it.Kind == Shop.ItemKind.Blessing);
                int bIdx = System.Array.FindLastIndex(bStock, it => it.Kind == Shop.ItemKind.Blessing);
                var want = bIdx >= 0 ? (Blessing)(int)bStock[bIdx].Amount : Blessing.None;
                if (bIdx >= 0) progress2.BuyRpc(Shop.Vendor.Shrine, bIdx);
                yield return new WaitForSeconds(0.2f);
                Log("shrine", offers + " blessings on offer, bought " + Blessings.Name(want) + ", wearing " + Blessings.Name((Blessing)progress2.ActiveBlessing.Value),
                    offers == 2 && progress2.ActiveBlessing.Value == (byte)want && want != Blessing.None);
            }
        }

        private IEnumerator CheckArcheryRange()
        {
            targetT = FindObjectsByType<RangeTarget>(FindObjectsSortMode.None).FirstOrDefault();
            if (targetT != null)
            {
                RangeTarget.Tally.TryGetValue(local.name, out int before);
                targetT.GetComponent<Health>().ServerDamage(10f, local.transform.position, local.NetworkObjectId);
                yield return new WaitForSeconds(0.1f);
                RangeTarget.Tally.TryGetValue(local.name, out int after);
                Log("archery range", "hits " + before + " -> " + after, after == before + 1);
            }
        }

        private void CheckRangeTargetRails()
        {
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
        }

        private void CheckKnifeBoardSolid()
        {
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
        }

        private IEnumerator CheckTallyGoodsStall()
        {
            var stallT = TallyStall.Instance;
            if (stallT != null && stallT.Goods.Count > 0)
            {
                Cosmetics.ResetTestMerch();
                int good = stallT.Goods[0];
                motor2.Teleport(stallT.transform.position + stallT.transform.forward * 1.4f + Vector3.up * 0.1f, Quaternion.LookRotation(-stallT.transform.forward));
                yield return new WaitForSeconds(0.2f);
                bool ownedBefore = Cosmetics.Owns(Cosmetics.Kind.Trinket, good);
                progress2.ServerAddGold(-progress2.Gold.Value);
                bool broke = stallT.ServerBuy(progress2, good);
                progress2.ServerAddGold(TallyStall.Price(good) + 5);
                int stallG0 = progress2.Gold.Value;
                bool sold = stallT.ServerBuy(progress2, good);
                yield return new WaitForSeconds(0.3f);
                int stallPaid = stallG0 - progress2.Gold.Value;
                bool ownedAfter = Cosmetics.Owns(Cosmetics.Kind.Trinket, good);
                bool shelved = Cosmetics.Trinkets[good].Merch;
                Log("tally goods stall", Cosmetics.Trinkets[good].Name + ": refused when broke " + !broke + ", paid " + stallPaid + " of " + TallyStall.Price(good) + ", owned " + ownedBefore + " -> " + ownedAfter + ", wardrobe sale blocked " + !Cosmetics.Buy(Cosmetics.Kind.Trinket, good),
                    !broke && sold && stallPaid == TallyStall.Price(good) && !ownedBefore && ownedAfter && shelved && !Cosmetics.Buy(Cosmetics.Kind.Trinket, good));
                Cosmetics.ResetTestMerch();
                local.CosmeticSlot(Cosmetics.Kind.Trinket).Value = 0;
            }
        }

        private IEnumerator CheckBartenderCutOff()
        {
            var keepC = TavernKeep.Instance;
            var drunkC = local.GetComponent<PlayerDebuffs>();
            if (keepC != null && drunkC != null)
            {
                byte cut0 = keepC.CutOff.Value;
                motor2.Teleport(keepC.MartaAt + keepC.transform.right * 1.2f + Vector3.up * 0.1f, local.transform.rotation);
                yield return new WaitForSeconds(0.2f);
                bool sober = !keepC.IsCutOff(progress2);
                for (int k = 0; k < PlayerDebuffs.DrunkMax; k++) drunkC.ServerDrink();
                progress2.ServerAddGold(TavernKeep.MeadPrice * 2);
                int cutG = progress2.Gold.Value;
                yield return new WaitForSeconds(0.7f);
                keepC.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.3f);
                bool cut = keepC.IsCutOff(progress2);
                int cutPaid = cutG - progress2.Gold.Value;
                string cutPrompt = keepC.Prompt(progress2);
                drunkC.ServerSober();
                yield return new WaitForSeconds(0.7f);
                keepC.UseRpc(local.NetworkObject);
                yield return new WaitForSeconds(0.3f);
                int soberPaid = cutG - progress2.Gold.Value;
                Log("bartender cut off", "served before " + sober + ", cut off once Sloshed " + cut + ", charged " + cutPaid + ", still refused sober " + (soberPaid == 0) + ", prompt '" + cutPrompt + "'",
                    sober && cut && cutPaid == 0 && soberPaid == 0 && cutPrompt != null && cutPrompt.Contains("cut you off"));
                keepC.CutOff.Value = cut0;
            }
        }

        private IEnumerator CheckFishingReel()
        {
            var wellR = FindObjectsByType<PondFishing>(FindObjectsSortMode.None).FirstOrDefault();
            if (wellR != null)
            {
                int kinds = PondFishing.Catches.Length;
                int rarities = PondFishing.Catches.Select(c => c.Rarity).Distinct().Count();
                motor2.Teleport(wellR.transform.position + Vector3.left * 1.6f + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.right));
                yield return new WaitForSeconds(0.2f);
                wellR.ServerDebugHook(progress2, 4, 0.2f);
                bool rushed = wellR.ServerReel(progress2, true);
                wellR.ServerDebugHook(progress2, 4, PondFishing.ReelSeconds(4));
                bool snapped = wellR.ServerReel(progress2, false);
                int reelG0 = progress2.Gold.Value;
                wellR.ServerDebugHook(progress2, 4, PondFishing.ReelSeconds(4));
                bool landed = wellR.ServerReel(progress2, true);
                yield return new WaitForSeconds(0.3f);
                int reelGain = progress2.Gold.Value - reelG0;
                bool shown = wellR.transform.Find("Catch") != null;
                Log("fishing reel", kinds + " catches over " + rarities + " rarities, rushed reel lands " + rushed + ", snapped line lands " + snapped + ", full reel lands " + landed + " (+" + reelGain + " gold), catch held up " + shown,
                    kinds >= 10 && rarities == 5 && !rushed && !snapped && landed && reelGain == PondFishing.Catches[4].Gold && shown && PondFishing.ScaledGold(9, PondFishing.MaxSize) > PondFishing.Catches[9].Gold);
            }
        }

        private void CheckTentAndPondSolid()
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

        private IEnumerator CheckTestOfMight()
        {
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

        private IEnumerator CheckTailorDye()
        {
            npT = local.GetComponent<NetworkPlayer>();
            var rigBefore = npT.Rig;
            npT.CloakDye.Value = 3;
            yield return new WaitForSeconds(0.3f);
            var cloakR = npT.Rig != null ? npT.Rig.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name == "Cloak") : null;
            Log("tailor dye", "dye " + npT.CloakDye.Value + ", rebuilt " + (npT.Rig != rigBefore) + ", cloak " + (cloakR != null) + ", renown for a clear " +
                Progression.Cosmetics.RenownFor(4, 120, 30, true, 1), npT.Rig != rigBefore && cloakR != null && Progression.Cosmetics.RenownFor(4, 120, 30, true, 1) > 0);
        }

        private IEnumerator CheckCloakPattern()
        {
            npT.CloakDye.Value = 0;

            patBefore = npT.Pattern.Value;
            npT.Pattern.Value = 2;
            yield return new WaitForSeconds(0.3f);
            int patParts = npT.Rig != null ? npT.Rig.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Pattern")) : 0;
            var mergedOk = npT.Rig != null && npT.Rig.GetComponentsInChildren<Renderer>().Length > 0;
            Log("cloak pattern", "pattern " + Progression.Cosmetics.Patterns[npT.Pattern.Value].Name + ", motif pivots " + patParts, patParts >= 2 && mergedOk);
        }

        private IEnumerator CheckTailorAura()
        {
            npT.Pattern.Value = (byte)patBefore;
            npT.Aura.Value = 2;
            yield return new WaitForSeconds(0.3f);
            Log("tailor aura", "aura " + npT.Aura.Value + " (" + Progression.Cosmetics.Auras[npT.Aura.Value].Name + "), cardinal legendary " + Gear.Name(new GearItem(GearId.CardinalVestments, 3, 3)),
                npT.Aura.Value == 2 && Progression.Cosmetics.AuraColor(2).HasValue);
        }

        private void CheckOmenStone()
        {
            Log("omen stone", FindObjectsByType<OmenStone>(FindObjectsSortMode.None).Length + " stone(s), omen " + DungeonDirector.OmenName(dc.RunOmen),
                FindObjectsByType<OmenStone>(FindObjectsSortMode.None).Length == 1);
        }

        private void CheckNewOmens()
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

        private void CheckNpcDialogue()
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
        }

        private void CheckQuests()
        {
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
        }

        private void CheckQuestProgress()
        {
            bool flow = dc.ServerDebugQuestFlow(out var flowWhy);
            Log("quest progress", flowWhy, flow);
        }

        private IEnumerator CheckCampMemory()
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

        private IEnumerator CheckCampWeather()
        {
            var well = FindObjectsByType<PondFishing>(FindObjectsSortMode.None).FirstOrDefault();
            board = FindObjectsByType<KnifeBoard>(FindObjectsSortMode.None).FirstOrDefault();
            var me = NetworkPlayer.Local.GetComponent<PlayerProgress>();
            caught = well != null ? well.ServerCatch(me, 1) : null;
            int g0 = me.Gold.Value;
            s = 0;
            if (board != null) for (int k = 0; k < 3; k++) s += board.ServerThrow(me, new Vector2(0.02f * k, -0.03f));
            yield return null;
            paid = me.Gold.Value - g0;
            int g1 = me.Gold.Value;
            again = 0;
            if (board != null) for (int k = 0; k < 3; k++) again += board.ServerThrow(me, Vector2.zero);
            yield return null;
            paidAgain = me.Gold.Value - g1;
            miss = board != null ? board.ServerThrow(me, new Vector2(1f, 0f)) : -1;
            spots = well != null && board != null && Vector3.Distance(well.transform.position, Lobby.DockSpot) < 0.5f;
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

        private void CheckTavernRegular()
        {
            var regs = FindObjectsByType<TavernRegular>(FindObjectsSortMode.None);
            var boards = FindObjectsByType<MemorialBoard>(FindObjectsSortMode.None);
            bool regIn = regs.Length == 1 && Lobby.InTavern(regs[0].transform.position);
            bool boardIn = boards.Length == 1 && Lobby.InTavern(boards[0].transform.position + boards[0].transform.forward * 0.3f);
            bool noNames = Progression.Records.Fallen.Length == 0;
            Log("tavern regular", "regulars " + regs.Length + " in the tavern " + regIn + ", memorial boards " + boards.Length + " in the tavern " + boardIn + ", no names in tests " + noNames,
                regIn && boardIn && noNames);
        }

        private IEnumerator CheckBellPeal()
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

        private IEnumerator CheckArmWrestling()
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

        private IEnumerator CheckOldWick()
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

        private void CheckCampPastimes()
        {
            Log("camp pastimes", "well fished up " + (caught ?? "nothing") + "; three bulls " + s + " paid " + paid + ", again " + again + " paid " + paidAgain + ", a wide knife scores " + miss + ", board best " + (board != null ? board.Best.Value : -1) + ", stations placed " + spots,
                caught != null && s == 30 && paid == KnifeBoard.PerfectGold && again == 30 && paidAgain == 0 && miss == 0 && board.Best.Value == 30 && spots);
        }

        private IEnumerator CheckBountyBoard()
        {
            dc.ServerDebugClearQuests();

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
        }

        private IEnumerator CheckCarriageRide()
        {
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
        }

        private IEnumerator CheckContractLive()
        {
            yield return new WaitForSeconds(1.5f);
            bool live = true; foreach (var q in dc.Quests) if (q.Status == DungeonDirector.ContractStatus.Taken) live = false;
            Log("contract live", dc.Quests.Count + " quest(s), " + (dc.Quests.Count > 0 ? DungeonDirector.ContractName(dc.Quests[0].Contract) + " " + dc.Quests[0].Status + ", goal " + dc.Quests[0].Goal : "none"), live);
        }

        private IEnumerator CheckQuestsOnTheFloor()
        {
            bool qdOk = false; string qdWhy = "did not finish";
            yield return dc.ServerDebugQuestDungeon((ok, why) => { qdOk = ok; qdWhy = why; });
            Log("quests on the floor", qdWhy, qdOk);
        }
    }
}
