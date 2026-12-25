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
        private IEnumerator CheckUiSpace()
        {
            me.GetComponent<Health>().ServerSetFraction(1f);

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
        }

        private void CheckMinimapLayout()
        {
            float bottom = UI.Minimap.SmallBottom;
            Log("minimap layout", "side " + UI.Minimap.SmallSize.ToString("F0") + ", what sits under it starts at " + bottom.ToString("F0"), !UI.Settings.ShowMinimap || bottom >= 18f + UI.Minimap.SmallSize);
        }

        private void CheckOptionsLists()
        {
            var sizes = UI.Settings.Resolutions();
            bool sorted = true;
            for (int i = 1; i < sizes.Count; i++) if (sizes[i].y < sizes[i - 1].y || sizes[i] == sizes[i - 1]) sorted = false;
            var chosen = UI.Settings.ChosenResolution;
            Log("options lists", sizes.Count + " resolutions, sorted without repeats " + sorted + ", chosen " + chosen.w + " x " + chosen.h + " listed " + sizes.Contains(new Vector2Int(chosen.w, chosen.h)) + ", window mode " + UI.Settings.WindowMode,
                sorted && (chosen.w <= 0 || sizes.Contains(new Vector2Int(chosen.w, chosen.h))) && UI.Settings.WindowMode >= 0 && UI.Settings.WindowMode < UI.Settings.WindowModeNames.Length && UI.Settings.FrameLimit < UI.Settings.FrameLimitNames.Length && UI.Settings.UiScaleIndex < UI.Settings.UiScaleNames.Length);
        }

        private void CheckWardrobeTabs()
        {
            Log("wardrobe tabs", "every cosmetic kind has a tab and labels " + UI.Wardrobe.LabelsCoverEveryKind, UI.Wardrobe.LabelsCoverEveryKind);
        }

        private void CheckModelLibrary()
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

        private void CheckEverySoundRecorded()
        {
            var silent = System.Enum.GetValues(typeof(Art.Sound)).Cast<Art.Sound>().Where(sd => Resources.LoadAll<AudioClip>("Audio/Sfx/" + sd).Length == 0).ToList();
            Log("every sound recorded", silent.Count == 0 ? "all " + System.Enum.GetValues(typeof(Art.Sound)).Length + " have clips" : "silent: " + string.Join(", ", silent), silent.Count == 0);
        }

        private void CheckUiScale()
        {
            Log("ui scale", "720p x" + UI.UiScale.For(720f, 1f) + ", 1080p x" + UI.UiScale.For(1080f, 1f) + ", 1440p x" + UI.UiScale.For(1440f, 1f).ToString("F2") + ", 4K x" + UI.UiScale.For(2160f, 1f) + "; 720p at 150% x" + UI.UiScale.For(720f, 1.5f),
                Mathf.Approximately(UI.UiScale.For(1080f, 1f), 1f) && Mathf.Approximately(UI.UiScale.For(2160f, 1f), 2f) && Mathf.Approximately(UI.UiScale.For(720f, 1f), 0.75f) && Mathf.Approximately(UI.UiScale.For(720f, 1.5f), 1f));
        }

        private void CheckJournalPage()
        {
            var pageT = FindObjectsByType<LorePage>(FindObjectsSortMode.None).FirstOrDefault();
            if (pageT != null)
            {
                int before = UI.Journal.Count;
                pageT.DebugRead();
                Log("journal page", "page " + pageT.Index.Value + " '" + UI.Journal.Entries[pageT.Index.Value].Title + "', journal " + before + " -> " + UI.Journal.Count,
                    UI.Journal.Has(pageT.Index.Value) && UI.Journal.Entries[pageT.Index.Value].Floor == Mathf.Clamp(layout.Depth, 0, 3));
            }
            else Log("journal page", "no lectern on this floor", false);
        }

        private IEnumerator CheckMapInk()
        {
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
        }

        private IEnumerator CheckRunSummary()
        {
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
        }

        private void CheckGuideAndBestiaryFillIn()
        {
            var cme = NetworkPlayer.Local;
            cp = cme.GetComponent<PlayerProgress>();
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
        }
    }
}
