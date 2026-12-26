using System.Collections;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Progression;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private void CheckBuildIdentity()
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

        private void CheckBuildChoices()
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

        private IEnumerator CheckRelics()
        {
            before = dummy.Current.Value;
            mage.ServerBolt(from, dummy.Center - from, false);
            yield return new WaitForSeconds(0.5f);

            progressMe.ServerAddRelic(Relic.ThunderSigil);
            progressMe.ServerAddRelic(Relic.VampiricFang);
            meHp = me.GetComponent<Health>();
            meHp.ServerSetFraction(0.5f);
            float hpBefore = meHp.Current.Value;
            dummy.ServerSetFraction(1f);
            float dummyBefore = dummy.Current.Value;
            for (int i = 0; i < 6; i++) dummy.ServerDamage(10f, me.transform.position, me.NetworkObjectId);
            float dealt = dummyBefore - dummy.Current.Value;
            Log("relics", "6 hits of 10 dealt " + dealt.ToString("F0") + " (lightning adds more), hp " + hpBefore.ToString("F0") + " -> " + meHp.Current.Value.ToString("F0"),
                dealt > 60f && meHp.Current.Value > hpBefore && progressMe.RelicCount == 2);
        }

        private IEnumerator CheckFeatUnlocks()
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

        private void CheckInscriptions()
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

        private IEnumerator CheckSoulSkull()
        {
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
                    DungeonDirector.Instance.ServerDebugSkull(otherLife.transform.position, otherLife.NetworkObjectId);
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
                    if (otherLife == null || !otherLife.IsSpawned)
                    {
                        Log("soul skull", "the client left before its soul was returned", false);
                        yield break;
                    }
                    string skullWhy = skullT != null ? ", carried " + skullT.Carried + ", rite " + skullT.Ritual.Value.ToString("F1") + ", " + Vector3.Distance(skullT.transform.position, layout.WaystonePosition).ToString("F1") + " m from the waystone, me " + Vector3.Distance(local.transform.position, layout.WaystonePosition).ToString("F1") + " m" : "";
                    skullWhy += ", revived by " + otherLife.LastRevivedBy + ", skulls for them " + SoulSkull.Skulls.Count(s => s != null && s.Soul.Value == otherLife.NetworkObjectId);
                    Log("soul skull", "down " + wentDown + ", skull " + (skullT != null) + ", F-revive blocked " + noFRevive + ", carrying slows " + slowed + ", returned " + !otherLife.Downed.Value + skullWhy,
                        wentDown && noFRevive && slowed && !otherLife.Downed.Value && otherLife.LastRevivedBy == "ServerDelivered" && SoulSkull.For(otherLife.NetworkObjectId) == null);
                }
                else Log("soul skull", "no skull spawned (down " + wentDown + ")", false);
                foreach (var pl in PlayerLife.All) { if (pl.Downed.Value) pl.ServerRevive(1f); pl.Health.ServerSetFraction(1f); }
                fm.Teleport(safeAt, local.transform.rotation);
                yield return new WaitForSeconds(0.2f);
            }
        }

        private IEnumerator CheckPotionPouch()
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

        private IEnumerator CheckInventory()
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

        private IEnumerator CheckReliquary()
        {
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
        }

        private IEnumerator CheckOpenChest()
        {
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

                var mirrorLane = OpenLane(kHome, local.transform.forward, 8f);
                kmotor.Teleport(kHome + Vector3.up * 0.1f, Quaternion.LookRotation(mirrorLane));
                var mirrorFoe = DungeonDirector.Instance.ServerDebugSpawn("skeleton", LanePoint(kHome, mirrorLane, 6f, out float mirrorReach), false, calm: true);
                bool raisedOk = false, spared = false, struckBack = false, watchedBehind = false, blindBehind = false, mirrorSeen = false;
                float mirrorGap = 0f;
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
                    mirrorGap = Vector3.Distance(meHp.Center, mh.Center);
                    mirrorSeen = CombatQuery.ClearLine(meHp.Center, mh);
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
                Log("mirror shard", "raised " + raisedOk + ", spared " + spared + ", the bolt flew back " + struckBack + ", watched behind " + watchedBehind + ", blind behind when lowered " + blindBehind + " (lane " + mirrorReach.ToString("F1") + " m, gap " + mirrorGap.ToString("F1") + " m, clear line " + mirrorSeen + ")",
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
        }

        private IEnumerator CheckRelicTriptych()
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

        private IEnumerator CheckRelicCrucible()
        {
            mirror = dd.ServerDebugShrine(SideShrine.Kind.Mirror, near + Vector3.left * 4f);
            yield return new WaitForSeconds(0.1f);
            max0 = local.GetComponent<Health>().Max.Value;
            mirror.ServerDebugUse(sp);
            yield return new WaitForSeconds(0.1f);

            maxCursed = local.GetComponent<Health>().Max.Value;
            wasCursed = sp.MirrorCursed.Value;
            sp.ServerSetMirrorCursed(false);
            yield return new WaitForSeconds(0.1f);
            maxClean = local.GetComponent<Health>().Max.Value;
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

        private IEnumerator CheckRebornInFlame()
        {
            local.GetComponent<Health>().ServerSetFraction(1f);
            var cp = local.GetComponent<PlayerProgress>();
            bool had = cp.HasRelic(Relic.CinderCrown);
            if (!had) cp.ServerAddRelic(Relic.CinderCrown);
            var spot = local.transform.position + local.transform.forward * 6f;
            var first = dd.ServerDebugSpawn("skeleton", spot, false, calm: true);
            live0 = Loot.CinderCrown.Live;
            if (first != null) first.GetComponent<Health>().ServerDamage(1e6f, local.transform.position, local.NetworkObjectId);
            live1 = Loot.CinderCrown.Live;
            var second = dd.ServerDebugSpawn("skeleton", first != null ? first.transform.position : spot, false, calm: true);
            var sh = second != null ? second.GetComponent<Health>() : null;
            yield return new WaitForSeconds(0.3f);

            if (second != null) Loot.CinderCrown.ServerDrop(cp, second.transform.position);
            hp0 = sh != null ? sh.Current.Value : 0f;
            yield return new WaitForSeconds(1.2f);
            hp1 = sh != null ? sh.Current.Value : 0f;
            scorched = sh != null && sh.Scorched.Value;
            if (sh != null && sh.IsAlive) sh.ServerDamage(1e6f, local.transform.position, local.NetworkObjectId);
            if (!had) cp.ServerRemoveRelic(Relic.CinderCrown);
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

        private void CheckCinderCrown()
        {
            Log("cinder crown", "patches " + live0 + " -> " + live1 + ", foe in it " + hp0.ToString("F0") + " -> " + hp1.ToString("F0") + ", scorched " + scorched,
                live1 > live0 && hp1 < hp0);
        }

        private IEnumerator CheckLootDrops()
        {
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

            drops = FindObjectsByType<LootDrop>(FindObjectsSortMode.None).Where(d => !lootBeforeKills.Contains(d)).ToArray();
            Log("loot drops", drops.Length + " from " + victims.Count + " kills", drops.Length > 0);
        }

        private void CheckLootReachable()
        {
            int reachable = drops.Count(d => d != null && UnityEngine.AI.NavMesh.SamplePosition(d.transform.position, out _, 0.7f, UnityEngine.AI.NavMesh.AllAreas));
            var lost = drops.Where(d => d != null && !UnityEngine.AI.NavMesh.SamplePosition(d.transform.position, out _, 0.7f, UnityEngine.AI.NavMesh.AllAreas)).ToList();
            string lostWhat = string.Join("; ", lost.Select(d => d.Kind.Value + " at " + d.transform.position.ToString("F1") + " room " + (layout.RoomAt(d.transform.position, 0f) != null ? layout.RoomAt(d.transform.position, 0f).Kind.ToString() : "none") +
                " nearest mesh " + (UnityEngine.AI.NavMesh.SamplePosition(d.transform.position, out var lh, 5f, UnityEngine.AI.NavMesh.AllAreas) ? Vector3.Distance(lh.position, d.transform.position).ToString("F2") : "none")));
            Log("loot reachable", reachable + " / " + drops.Count(d => d != null) + " on walkable floor" + (lost.Count > 0 ? " (off: " + lostWhat + ")" : ""), reachable == drops.Count(d => d != null));
        }

        private IEnumerator CheckPickup()
        {
            progress = local.GetComponent<PlayerProgress>();
            int goldBefore = progress.Gold.Value;
            motor = local.GetComponent<FirstPersonMotor>();
            foreach (var drop in drops)
            {
                if (drop == null) continue;
                motor.Teleport(drop.transform.position, local.transform.rotation);
                yield return new WaitForSeconds(0.9f);
            }
            Log("pickup", "gold " + goldBefore + " -> " + progress.Gold.Value + ", embers " + progress.Embers.Value,
                progress.Gold.Value > goldBefore || progress.Embers.Value > 0);
        }

        private void CheckAnvilTo10()
        {
            tp = local.GetComponent<PlayerProgress>();
            if (tp.WeaponPath.Value == 0) tp.WeaponPath.Value = 1;
            tp.ServerAddEmbers(3000);
            tp.ServerAddGold(3000);
            int goldBefore = tp.Gold.Value, embersBefore = tp.Embers.Value;
            float multBefore = tp.AttackMultiplier;
            int guard = 0;
            offered = new System.Collections.Generic.List<Progression.Edge>();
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
        }

        private void CheckEdgesAndHones()
        {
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

        private void CheckRelicPacking()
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
        }

        private IEnumerator CheckPackReplace()
        {
            var rp = local.GetComponent<PlayerProgress>();
            int guardBag = 0;
            while (!rp.BagFull && guardBag++ < PlayerProgress.BagSize) rp.ServerStow(new GearItem(GearId.LuckyKnucklebone, 0, 0));
            var incoming = new GearItem(GearId.HuntersTooth, 1, 0);
            outgoing = rp.BagItem(0);
            int gearDropsBefore = FindObjectsByType<GearDrop>(FindObjectsSortMode.None).Length;
            var offer = GearDrop.ServerSpawn(incoming, local.OwnerClientId, local.transform.position + local.transform.forward);
            yield return new WaitForSeconds(0.2f);
            bool replaced = offer != null && offer.ServerReplace(rp, 0);
            yield return new WaitForSeconds(0.3f);
            left = FindObjectsByType<GearDrop>(FindObjectsSortMode.None);
            bool oldOnGround = left.Any(g => g.IsSpawned && g.Item.Value.Equals(outgoing));
            Log("pack replace", "full pack " + rp.BagFull + ", replaced " + replaced + ", new item in slot " + rp.BagItem(0).Equals(incoming) + ", old item left on the ground " + oldOnGround + " (drops " + gearDropsBefore + " -> " + left.Length + ")",
                rp.BagFull && replaced && rp.BagItem(0).Equals(incoming) && oldOnGround);
        }

        private IEnumerator CheckReliquaryCases()
        {
            if (net.IsServer && local != null) yield return SpacingChecks(DungeonDirector.Instance);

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
        }

        private void CheckRelicSynergy()
        {
            synP = local.GetComponent<PlayerProgress>();

            for (int ri = 0; ri < Relics.Count; ri++) synP.ServerDebugRemoveRelic((Relic)ri);
            synP.ServerAddRelic(Relic.ThunderSigil);
            synP.ServerAddRelic(Relic.EchoStone);
            Log("relic synergy", "Storm Caller " + Relics.Has(synP, Relics.Synergy.StormCaller), Relics.Has(synP, Relics.Synergy.StormCaller));
        }

        private void CheckRelicTray()
        {
            float cdTier0 = synP.CooldownMultiplier;
            synP.ServerAddRelic(Relic.EchoStone);
            int echoTier = synP.RelicTier(Relic.EchoStone);
            for (int ri = 0; ri < 14; ri++) synP.ServerAddRelic((Relic)ri);
            int tiered = 0;
            for (int ri = 0; ri < synP.RelicCount; ri++) if (synP.RelicTierAt(ri) > 0) tiered++;
            Log("relic tray", "Echo Stone tier " + echoTier + " (cooldowns x" + cdTier0.ToString("F2") + " -> x" + synP.CooldownMultiplier.ToString("F2") + "), carried " + synP.RelicCount + "/" + Relics.MaxCarried + ", empowered " + tiered,
                echoTier == 1 && synP.RelicCount == Relics.MaxCarried && tiered >= 2 && synP.CooldownMultiplier > 0.05f && synP.CooldownMultiplier < cdTier0);
        }

        private void CheckNewSynergies()
        {
            for (int ri = 0; ri < Relics.Count; ri++) synP.ServerDebugRemoveRelic((Relic)ri);
            foreach (var pr in new[] { Relic.BannerOfTheFallen, Relic.RallyingBell, Relic.FrostCharm, Relic.WhettedFang }) synP.ServerAddRelic(pr);
            Log("new synergies", "War Band " + Relics.Has(synP, Relics.Synergy.WarBand) + ", Cold Steel " + Relics.Has(synP, Relics.Synergy.ColdSteel),
                Relics.Has(synP, Relics.Synergy.WarBand) && Relics.Has(synP, Relics.Synergy.ColdSteel));
        }

        private IEnumerator CheckNewRelics()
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
                nrHp.Shield.Value = 0f;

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
                bool keySpent = nrPouch.ServerTakeKey(KeyKind.Bone) && !nrPouch.HasKey(KeyKind.Bone);
                bool refilled = nrPouch.CurioCharges.Value == full;
                nrPouch.ServerResetCurios();
                nrPouch.ServerClearKeys();
                bool magpie = full == 2 && afterFirst == 2 && afterSecond == 1 && keySpent && refilled;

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

        private IEnumerator CheckEmberbound()
        {
            if (shockBrain != null && shockBrain.IsSpawned) shockBrain.NetworkObject.Despawn();
            var emb = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 7f, false);
            var embLife = local.GetComponent<PlayerLife>();
            if (embLife.Downed.Value) { embLife.ServerRevive(1f); yield return null; }
            var embHp = local.GetComponent<Health>();
            float e0 = 0f, e1 = 0f, embShield = embHp.Shield.Value; int patches = 0; string tag = "", embWhy = "";
            if (emb != null)
            {
                emb.ServerMakeElite(EliteAffix.Emberbound);
                tag = EliteAffixes.Tag(emb.AffixKind);
                embHp.Shield.Value = 0f;
                embLife.ServerDebugInvulnerable(0f);
                embHp.ServerSetFraction(1f);
                e0 = embHp.Current.Value;
                emb.ServerDropEmber(local.transform.position);
                patches = emb.EmberPatchCount;
                yield return new WaitForSeconds(1.1f);
                e1 = embHp.Current.Value;
                embWhy = "def " + embHp.Defense.ToString("F0") + ", last landed " + embHp.LastLanded.ToString("F2") + ", zeroed by " + embHp.LastZeroedBy;
                emb.NetworkObject.Despawn();
                embHp.ServerSetFraction(1f);
            }
            Log("emberbound", tag + ": patches " + patches + ", standing in it " + e0.ToString("F0") + " -> " + e1.ToString("F0") + " (shield cleared " + embShield.ToString("F0") + "; " + embWhy + ")", tag == "EMBERBOUND" && patches == 1 && e1 < e0);
        }

        private IEnumerator CheckPlagueCenser()
        {
            var c0 = new Vector3(5000f, 0f, 5000f);
            float t0 = Time.time + 10000f;
            alone = Ultimates.ServerNoteCast(901, c0, 0, t0, out _, out _);
            samePlayer = Ultimates.ServerNoteCast(901, c0 + Vector3.right, 0, t0 + 1f, out _, out _);
            far = Ultimates.ServerNoteCast(902, c0 + Vector3.right * 40f, 1, t0 + 1.5f, out _, out _);
            pair = Ultimates.ServerNoteCast(903, c0 + Vector3.right * 6f, 2, t0 + 2f, out var pAt, out pCls);
            late = Ultimates.ServerNoteCast(904, c0, 3, t0 + 20f, out _, out _);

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
        }

        private IEnumerator CheckNewPets()
        {
            var plife = local.GetComponent<PlayerLife>();
            wasDowned = plife.Downed.Value;
            if (wasDowned) plife.ServerRevive(1f);
            local.GetComponent<PlayerDebuffs>().WardUntil.Value = 0;
            yield return null;
            oldPet = local.PetKind.Value;
            local.PetKind.Value = (byte)PetCompanion.Kind.Toad;
            var pdeb = local.GetComponent<PlayerDebuffs>();
            pdeb.ServerPoison(6f, 0.1f);
            poisonedFirst = pdeb.Poisoned;
            yield return new WaitForSeconds(0.8f);
            gulped = !pdeb.Poisoned;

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
        }

        private void CheckPetPerks()
        {
            local.PetKind.Value = oldPet;
            string mothLine = PetPerks.Short(PetCompanion.Kind.Moth);
            Log("pet perks", "(was downed " + wasDowned + ") poisoned " + poisonedFirst + " -> toad gulped " + gulped + "; wardrobe lines e.g. '" + mothLine + "'",
                poisonedFirst && gulped && mothLine.Length > 0 && PetPerks.Short(PetCompanion.Kind.Kitten).Length > 0);
        }

        private IEnumerator CheckRareDraughts()
        {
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
    }
}
