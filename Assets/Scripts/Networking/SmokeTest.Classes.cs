using System.Collections;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Progression;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private void CheckPathTriads()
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

        private IEnumerator CheckVitRegeneration()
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

        private IEnumerator CheckClassSwitch()
        {
            me = NetworkPlayer.Local;
            progressMe = me.GetComponent<PlayerProgress>();
            progressMe.ClassId.Value = Classes.ClassId.Mage;
            yield return new WaitForSeconds(0.5f);
            Log("class switch", progressMe.Class.Name + ", max hp " + me.GetComponent<Health>().Max.Value + ", rig " + me.Rig.name,
                progressMe.Class.Name == "Mage" && me.Rig.name == "MageVisual" && me.ActiveKit is MageKit);
        }

        private IEnumerator CheckFrostboltChills()
        {
            dummy = FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None)[0].GetComponent<Health>();
            mage = me.GetComponent<MageKit>();

            me.GetComponent<FirstPersonMotor>().Teleport(dummy.transform.position + Vector3.right * 5f, Quaternion.LookRotation(Vector3.left));
            yield return new WaitForSeconds(0.2f);
            from = me.transform.position + Vector3.up * 1.6f;
            mage.ServerBolt(from, dummy.Center - from, true);
            yield return new WaitForSeconds(0.6f);
            Log("frostbolt chills", "chilled " + dummy.Chilled.Value, dummy.Chilled.Value);
        }

        private void CheckFireboltShatters()
        {
            meHp.ServerSetFraction(1f);

            Log("firebolt shatters", "chill consumed " + !dummy.Chilled.Value + ", dealt " + (before - dummy.Current.Value).ToString("F0"),
                !dummy.Chilled.Value && before - dummy.Current.Value > MageKit.FireboltDamage);
        }

        private IEnumerator CheckMagePaths()
        {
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
        }

        private IEnumerator CheckTidalWave()
        {
            me.GetComponent<FirstPersonMotor>().Teleport(dummy.transform.position + Vector3.right * 4f, Quaternion.LookRotation(Vector3.left));
            yield return new WaitForSeconds(0.2f);
            dummy.ServerSetFraction(1f);
            float waveBefore = dummy.Current.Value;
            mage.ServerWave(Vector3.left);
            yield return new WaitForSeconds(MageKit.WaveSeconds + 0.3f);
            float waveDealt = waveBefore - dummy.Current.Value;
            Log("tidal wave", "dealt " + waveDealt.ToString("F0") + " (one hit, dry: " + !mage.WaveWet + ")", waveDealt > 0f && waveDealt < MageKit.WaveDamage * 3f && !mage.WaveWet);
        }

        private IEnumerator CheckClericAegis()
        {
            progressMe.ClassId.Value = Classes.ClassId.Cleric;
            yield return new WaitForSeconds(0.5f);
            cleric = me.GetComponent<ClericKit>();
            var hpCleric = me.GetComponent<Health>();
            hpCleric.ServerSetFraction(1f);
            cleric.ServerAegis();
            float shield = hpCleric.Shield.Value, beforeHit = hpCleric.Current.Value;
            hpCleric.ServerDamage(30f, me.transform.position + me.transform.forward);
            Log("cleric aegis", "shield " + shield.ToString("F0") + ", hp " + beforeHit.ToString("F0") + " -> " + hpCleric.Current.Value.ToString("F0") + ", shield left " + hpCleric.Shield.Value.ToString("F0"),
                shield > 0f && Mathf.Approximately(hpCleric.Current.Value, beforeHit) && hpCleric.Shield.Value < shield);
        }

        private IEnumerator CheckClericConsecrate()
        {
            dummy.ServerSetFraction(1f);
            me.GetComponent<FirstPersonMotor>().Teleport(dummy.transform.position + Vector3.right * 1.5f, me.transform.rotation);
            yield return new WaitForSeconds(0.2f);
            float dummyFull = dummy.Current.Value;
            cleric.ServerConsecrate();
            yield return new WaitForSeconds(1.6f);
            Log("cleric consecrate", "dummy " + dummyFull.ToString("F0") + " -> " + dummy.Current.Value.ToString("F0"), dummy.Current.Value < dummyFull);
        }

        private IEnumerator CheckRogueAmbush()
        {
            progressMe.ClassId.Value = Classes.ClassId.Rogue;
            yield return new WaitForSeconds(0.5f);
            rogue = me.GetComponent<RogueKit>();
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
        }

        private IEnumerator CheckRogueStepWindow()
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

        private IEnumerator CheckRogueDuelistAndDash()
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

        private IEnumerator CheckRangerMark()
        {
            progressMe.ClassId.Value = Classes.ClassId.Ranger;
            yield return new WaitForSeconds(0.5f);
            ranger = me.GetComponent<RangerKit>();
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
        }

        private IEnumerator CheckRangerDeadeye()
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

        private IEnumerator CheckRangerSnare()
        {
            dummy.ServerSetFraction(1f);
            var o = me.transform.position + Vector3.up * 1.6f;
            ranger.ServerSnareShot(o, dummy.Center - o);
            for (float t = 0f; t < 1.5f && ranger.LastSnareCaught < 0; t += 0.1f) yield return new WaitForSeconds(0.1f);
            float snaredBy = ranger.Snared(dummy);
            Log("ranger snare", "caught " + ranger.LastSnareCaught + ", snared x" + snaredBy.ToString("F2") + ", dummy " + dummy.Current.Value.ToString("F0") + " / " + dummy.Max.Value.ToString("F0"),
                ranger.LastSnareCaught >= 1 && snaredBy > 1.2f && dummy.Current.Value < dummy.Max.Value);
        }

        private IEnumerator CheckWeaponAttacks()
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

        private IEnumerator CheckBowArmsSettle()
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

        private IEnumerator CheckFlagellant()
        {
            progressMe.ClassId.Value = Classes.ClassId.Flagellant;
            yield return new WaitForSeconds(0.5f);
            flag = me.GetComponent<FlagellantKit>();
            fh = me.GetComponent<Health>();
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
        }

        private void CheckFlagellantChains()
        {
            bool chained = flag.ServerChain(dummy);
            Log("flagellant chains", "chain landed " + chained, chained);
        }

        private IEnumerator CheckPlagueDoctor()
        {
            fh.ServerSetFraction(1f);

            progressMe.ClassId.Value = Classes.ClassId.PlagueDoctor;
            yield return new WaitForSeconds(0.5f);
            pd = me.GetComponent<PlagueDoctorKit>();
            ph = me.GetComponent<Health>();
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
        }

        private IEnumerator CheckPlagueMiasma()
        {
            pd.ServerMiasma(dummy.transform.position);
            yield return new WaitForSeconds(0.7f);
            Log("plague miasma", "dummy blighted in the cloud " + dummy.Blighted.Value, dummy.Blighted.Value);
        }

        private IEnumerator CheckGaolerTurnkey()
        {
            ph.ServerSetFraction(1f);

            progressMe.ClassId.Value = Classes.ClassId.Knight;
            yield return new WaitForSeconds(0.4f);
            float turnkeyBase = Classes.Combos.ServerMultiplier(dummy, progressMe);
            GaolerKit.MarkChained(dummy, 2f);
            float turnkeyChained = Classes.Combos.ServerMultiplier(dummy, progressMe);
            Log("gaoler turnkey", "ally multiplier " + turnkeyBase.ToString("F2") + " -> chained " + turnkeyChained.ToString("F2"), turnkeyChained >= turnkeyBase * 1.19f);
        }

        private IEnumerator CheckGaolerLash()
        {
            progressMe.ClassId.Value = Classes.ClassId.Gaoler;
            yield return new WaitForSeconds(0.5f);
            gk = me.GetComponent<GaolerKit>();
            geye = me.transform.position + Vector3.up * 1.5f;
            float lashBefore = dummy.Current.Value;
            gk.ServerLash(geye, dummy.Center - geye, 1f);
            Log("gaoler lash", "dummy lost " + (lashBefore - dummy.Current.Value).ToString("F0"), dummy.Current.Value < lashBefore);
        }

        private IEnumerator CheckGaolerGrapnel()
        {
            progressMe.ServerResetWeapons();
            progressMe.ServerGiveWeapon(Classes.Weapons.Pack(Classes.Weapons.HeirloomId(Classes.ClassId.Gaoler), 0));
            progressMe.ServerEquip(1);
            yield return new WaitForSeconds(1.2f);
            float grapBefore = dummy.Current.Value;
            gk.ServerLash(geye, dummy.Center - geye, 1f);
            bool grapnelDrawn = progressMe.HeirloomDrawn;
            progressMe.ServerResetWeapons();
            Log("gaoler grapnel", "drawn " + grapnelDrawn + ", dummy lost " + (grapBefore - dummy.Current.Value).ToString("F0"), grapnelDrawn && dummy.Current.Value < grapBefore);
        }

        private IEnumerator CheckGaolerHook()
        {
            yield return new WaitForSeconds(0.8f);

            float hookBefore = dummy.Current.Value;
            bool hooked = gk.ServerHook(dummy);
            Log("gaoler hook", "hooked " + hooked + ", dealt " + (hookBefore - dummy.Current.Value).ToString("F0") + ", chained " + GaolerKit.IsChained(dummy), hooked && dummy.Current.Value < hookBefore && GaolerKit.IsChained(dummy));
        }

        private IEnumerator CheckGaolerShackle()
        {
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
        }

        private IEnumerator CheckClassReworks()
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

        private IEnumerator CheckKnightCounter()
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

        private IEnumerator CheckRange()
        {
            int liveBefore = Arrows.LiveFrom(local.NetworkObjectId);
            Arrows.ServerFire(local.transform.position + Vector3.up * 30f, Vector3.up, 0f, Team.Enemies, local.NetworkObjectId, 30f, null, false, 4f);
            yield return new WaitForSeconds(0.35f);
            Log("range", "a 4 m shot after 10 m of flight: mine in flight " + liveBefore + " -> " + Arrows.LiveFrom(local.NetworkObjectId) + ", farsight/temper multiplier " + local.GetComponent<PlayerProgress>().RangeMultiplier.ToString("F2"),
                Arrows.LiveFrom(local.NetworkObjectId) <= liveBefore);
        }

        private IEnumerator CheckShaftCat()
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

        private IEnumerator CheckUltimate()
        {
            npT.Aura.Value = 0;

            var ultT = local.GetComponent<Ultimates>();
            clsT = local.GetComponent<PlayerProgress>().ClassId.Value;
            ultT.DebugCast(local.transform.position + local.transform.forward * 3f);
            yield return new WaitForSeconds(0.3f);
            Log("ultimate", Ultimates.Name(clsT) + ", charge after " + ultT.Charge.Value.ToString("F0") + ", in banner " + Ultimates.InBanner(local.transform.position),
                ultT.Charge.Value < 1f && (clsT != Classes.ClassId.Knight || Ultimates.InBanner(local.transform.position)));
        }

        private void CheckRallyingBanner()
        {
            if (clsT == Classes.ClassId.Knight)
            {
                var bpT = local.GetComponent<PlayerProgress>();
                Log("rallying banner", "vigor " + bpT.BannerVigorOn + " max " + local.GetComponent<Health>().Max.Value.ToString("F0") + ", attack time x" + (Ultimates.InBannerLocal(local.transform.position) ? Ultimates.BannerAttackTime : 1f)
                    + ", speed in banner " + Ultimates.InBannerLocal(local.transform.position) + ", damage x" + Ultimates.OutgoingMultiplier(bpT),
                    bpT.BannerVigorOn && Ultimates.InBannerLocal(local.transform.position) && Mathf.Approximately(Ultimates.OutgoingMultiplier(bpT), 1f));
            }
        }

        private void CheckThermalShock()
        {
            shockBrain = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 6f, false, true);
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
        }

        private void CheckConvergence()
        {
            Log("convergence", "alone " + alone + ", same player " + samePlayer + ", 40 m apart " + far + ", pair " + pair + " (partner class " + pCls + "), 18 s late " + late,
                !alone && !samePlayer && !far && pair && pCls == 0 && !late);
        }

        private void CheckDiluteVials()
        {
            pdk = local.GetComponent<PlagueDoctorKit>();
            dil = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 5f, false);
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
        }

        private IEnumerator CheckFesteringBlight()
        {
            if (dil != null && dil.IsSpawned) dil.NetworkObject.Despawn();
            var fes = DungeonDirector.Instance.ServerDebugSpawn("skeleton", local.transform.position + local.transform.forward * 6f, false, calm: true);
            var fh = fes != null ? fes.GetComponent<Health>() : null;
            int st1 = 0, st4 = 0; float oneTick = 0f, fourTick = 0f;
            if (fh != null)
            {
                // Mean per tick: how many half-second ticks fall inside a fixed window depends on the frame rate.
                float lost = 0f; int ticks = 0;
                fh.Hurt += amount => { lost += amount; ticks++; };
                fh.ServerSetMax(5000f, refill: true);
                fh.ServerBlight(4f, 10f, local.NetworkObjectId);
                st1 = fh.BlightStacks.Value;
                yield return new WaitForSeconds(1.2f); oneTick = lost / Mathf.Max(1, ticks);
                for (int i = 0; i < 5; i++) { fh.ServerBlight(4f, 10f, local.NetworkObjectId); yield return new WaitForSeconds(0.55f); }
                st4 = fh.BlightStacks.Value;
                lost = 0f; ticks = 0; yield return new WaitForSeconds(1.2f); fourTick = lost / Mathf.Max(1, ticks);
            }
            if (fes != null && fes.IsSpawned) fes.NetworkObject.Despawn();
            Log("festering blight", "stacks " + st1 + " -> " + st4 + ", per tick at 1 stack " + oneTick.ToString("F1") + ", at 4 " + fourTick.ToString("F1"),
                st1 == 1 && st4 == Health.MaxBlightStacks && fourTick > oneTick * (1f + Health.BlightStackStep * (Health.MaxBlightStacks - 1)) * 0.65f);
        }

        private IEnumerator CheckVialPerStack()
        {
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
        }

        private IEnumerator CheckClericBenedictionAndDawnbreak()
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

        private IEnumerator CheckRankChoices()
        {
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
        }

        private IEnumerator CheckWisdomAndWyrmAim()
        {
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
    }
}
