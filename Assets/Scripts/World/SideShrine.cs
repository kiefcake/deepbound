using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class SideShrine : Interactable
    {
        public enum Kind : byte { Pedestal = 0, Beggar = 1, Bell = 2, Whetstone = 3, Mirror = 4, Crucible = 5, Bloodwell = 6, Pillory = 7, OreCart = 8, Valve = 9, Vat = 10, Lever = 11, Winch = 12, WardRope = 13, ScryBasin = 14, LiftDeck = 15, VaultPlate = 16, VaultBrazier = 17, VaultCoffer = 18 }

        public readonly NetworkVariable<Kind> Type = new NetworkVariable<Kind>();

        public readonly NetworkVariable<int> Choice = new NetworkVariable<int>();

        public readonly NetworkVariable<int> Group = new NetworkVariable<int>();

        public readonly NetworkVariable<byte> Used = new NetworkVariable<byte>();
        public readonly NetworkVariable<bool> Spent = new NetworkVariable<bool>();

        public readonly NetworkVariable<byte> Coins = new NetworkVariable<byte>();

        public static new readonly List<SideShrine> All = new List<SideShrine>();
        private Transform gem;
        private Light glow;
        private float spin;

        public override float Range => Type.Value == Kind.Bell ? 3.2f : 2.6f;

        private static byte Bit(PlayerProgress who) => (byte)(1 << (int)(who.OwnerClientId % 8));
        private bool HasUsed(PlayerProgress who) => (Used.Value & Bit(who)) != 0;
        private int Tier => Mathf.RoundToInt(DungeonDirector.Tier(DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth : 0));
        public int BeggarPrice => 15 + 6 * Tier;

        public override string Prompt(PlayerProgress who)
        {
            if (Spent.Value) return null;
            switch (Type.Value)
            {
                case Kind.Pedestal:
                    return HasUsed(who) ? "You have chosen your treasure" : "Take " + Relics.Name((Relic)Choice.Value) + ": " + Relics.Describe((Relic)Choice.Value) + "  (one relic each)";
                case Kind.Beggar:
                    return "Give the beggar " + BeggarPrice + " gold" + (who.Gold.Value < BeggarPrice ? "  (you have " + who.Gold.Value + ")" : "  (he may give something back)");
                case Kind.Bell:
                    return "Ring the Proving Bell  (two waves of the dead; a reward for everyone)";
                case Kind.Whetstone:
                    return HasUsed(who) ? "You have sharpened your weapon here" : "Sharpen your weapon on the whetstone  (a free temper)";
                case Kind.Crucible:
                    if (HasUsed(who)) return "The crucible has taken your offering";
                    if (who.RelicCount == 0) return "The crucible wants a relic to melt";
                    return "Melt " + WeakestName(who) + " in the crucible  (a different relic, one tier higher)";
                case Kind.Mirror:
                    return HasUsed(who) ? "Your reflection has what it wanted" : "Touch the dark mirror  (a relic and gold; it keeps a fifth of your health this floor)";
            }
            return RoomPrompt(who);
        }

        private static string WeakestName(PlayerProgress who)
        {
            int idx = 0;
            for (int i = 1; i < who.RelicCount; i++) if (who.RelicTierAt(i) < who.RelicTierAt(idx)) idx = i;
            return who.RelicLabel(idx);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            All.Add(this);
            BuildVisual();
            Type.OnValueChanged += (_, __) => Rebuild();
            Choice.OnValueChanged += (_, __) => Rebuild();
            Used.OnValueChanged += (_, __) => Refresh();
            Spent.OnValueChanged += (_, __) => Refresh();
            Refresh();
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            base.OnNetworkDespawn();
        }

        protected override void ServerUse(PlayerProgress who)
        {
            if (Spent.Value) return;
            switch (Type.Value)
            {
                case Kind.Pedestal: ServerPedestal(who); break;
                case Kind.Beggar: ServerBeggar(who); break;
                case Kind.Bell: StartCoroutine(ServerProving()); break;
                case Kind.Whetstone:
                    if (HasUsed(who)) return;
                    Used.Value |= Bit(who);
                    if (!who.ServerFreeTemper()) who.ServerAddEmbers(Enemies.Difficulty.Embers(30 + 10 * Tier));
                    FxRpc(0, who.name);
                    break;
                case Kind.Crucible:
                    if (HasUsed(who)) return;
                    if (!who.ServerMeltRelic(out var gone, out var got, out int gotTier)) { RefuseRpc(who.OwnerClientId, "You carry no relic to melt"); return; }
                    Used.Value |= Bit(who);
                    CrucibleRpc(who.name, (byte)gone, (byte)got, (byte)gotTier);
                    break;
                case Kind.Mirror:
                    if (HasUsed(who)) return;
                    Used.Value |= Bit(who);
                    who.ServerSetMirrorCursed(true);
                    for (int tries = 0; tries < 30; tries++) { var r = Relics.Random(); if (!who.HasRelic(r)) { who.ServerAddRelic(r); break; } }
                    who.ServerAddGold(Enemies.Difficulty.Gold(80 + 30 * Tier));
                    FxRpc(1, who.name);
                    break;
                default: ServerRoomUse(who); break;
            }
        }

        private void ServerPedestal(PlayerProgress who)
        {
            if (HasUsed(who)) return;
            var relic = (Relic)Choice.Value;
            if (who.HasRelic(relic)) { RefuseRpc(who.OwnerClientId, "You already carry " + Relics.Name(relic)); return; }
            who.ServerAddRelic(relic);
            foreach (var s in All) if (s != null && s.Type.Value == Kind.Pedestal && s.Group.Value == Group.Value) s.Used.Value |= Bit(who);
            FxRpc(2, who.name);
        }

        private void ServerBeggar(PlayerProgress who)
        {
            int price = BeggarPrice;
            if (who.Gold.Value < price) { RefuseRpc(who.OwnerClientId, "Not enough gold"); return; }
            who.ServerAddGold(-price);
            Coins.Value++;

            float chance = 0.25f + 0.12f * (Coins.Value - 1);
            if (Random.value > chance) { FxRpc(3, who.name); return; }
            Spent.Value = true;
            var d = DungeonDirector.Instance;
            var front = transform.position + transform.forward * 1.2f + Vector3.up * 0.4f;
            float roll = Random.value;
            if (roll < 0.25f * Relics.DropRate) d?.ServerOfferRelics(front, transform.position);
            else if (roll < 0.55f) { d?.ServerDropLoot(front, LootKind.PotionHP, 2); }
            else if (roll < 0.72f) d?.ServerDropLoot(front, LootKind.Sigil, 1);
            else for (int i = 0; i < 4; i++) d?.ServerDropLoot(front + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.8f, LootKind.Gold, price * 2, fixedSum: true);
            FxRpc(4, who.name);
        }

        private IEnumerator ServerProving()
        {
            Spent.Value = true;
            FxRpc(5, "");
            var d = DungeonDirector.Instance;
            var room = DungeonDirector.Layout?.RoomAt(transform.position, 0.5f);
            var center = room != null ? room.Center : transform.position;
            for (int wave = 0; wave < 2 && d != null; wave++)
            {
                yield return new WaitForSeconds(wave == 0 ? 1.2f : 0.5f);
                var raised = d.ServerSpawnPackList(center, 3 + wave, wave == 1);
                ProvingWaveRpc(wave + 1);
                float until = Time.time + 75f;
                while (Time.time < until && raised.Exists(b => b != null && !b.IsDead)) yield return new WaitForSeconds(0.4f);
            }
            if (d == null) yield break;

            int depth = DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth : 0;
            var rollable = Gear.RollableOf(Random.value < 0.5f ? GearSlot.Armor : GearSlot.Charm);
            foreach (var p in PlayerLife.All)
            {
                if (p == null) continue;
                var item = new GearItem(rollable[Random.Range(0, rollable.Length)], Random.value < 0.4f ? 2 : 1, depth);
                GearDrop.ServerSpawn(item, p.OwnerClientId, center + Random.insideUnitSphere.WithY0() * 1.5f);
            }
            d.ServerDropLoot(center + Vector3.forward, LootKind.Sigil, 1);
            for (int i = 0; i < 5; i++) d.ServerDropLoot(center + Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 1.6f, LootKind.Gold, 20 + 10 * Tier);
            FxRpc(6, "");
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ProvingWaveRpc(int wave) => UI.GameHud.ShowTitleCard("THE PROVING  " + wave + " / 2", wave == 1 ? "Hold the room" : "The last of them", new Color(0.95f, 0.75f, 0.4f));

        [Rpc(SendTo.ClientsAndHost)]
        private void CrucibleRpc(string who, byte gone, byte got, byte tier)
        {
            var at = transform.position + Vector3.up * 1f;
            var c = Relics.GemColor((Relic)got);
            Sfx.Play(Sound.Fire, at, 1f, 0.7f);
            Sfx.Play(Sound.Relic, at, 1f, 0.85f);
            Vfx.Embers(at, 26, new Color(1f, 0.55f, 0.2f), 4f, 0.05f, 0.9f);
            Vfx.AbilityFlash(at + Vector3.up * 0.4f, c, 3f, 5f, 0.5f);
            if (gem != null) StartCoroutine(Bubble());
            UI.GameHud.Feed(who + " melts " + Relics.Name((Relic)gone) + " into " + Relics.Name((Relic)got) + Relics.TierName(tier), c);
        }

        private IEnumerator Bubble()
        {
            float t0 = Time.time;
            while (gem != null && Time.time - t0 < 1.2f)
            {
                float k = (Time.time - t0) / 1.2f;
                gem.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(k * Mathf.PI * 6f) * (1f - k));
                yield return null;
            }
            if (gem != null) gem.localScale = Vector3.one;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RefuseRpc(ulong client, string why)
        {
            if (NetworkManager.Singleton.LocalClientId == client) UI.GameHud.Feed(why, new Color(0.85f, 0.7f, 0.6f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FxRpc(byte what, string who)
        {
            var at = transform.position + Vector3.up * 1.2f;
            switch (what)
            {
                case 0: Sfx.Play(Sound.Block, at, 1f, 0.7f); Vfx.Embers(at, 18, new Color(1f, 0.7f, 0.35f), 5f, 0.04f, 0.5f); UI.GameHud.Feed(who + " sharpens their weapon on the whetstone", LootInfo.EmberColor); break;
                case 1: Sfx.Play(Sound.Whisper, at, 1f, 0.5f); Vfx.Flash(at, new Color(0.5f, 0.2f, 0.8f), 4f, 8f, 0.5f); UI.GameHud.Feed(who + "'s reflection smiles back. It keeps a fifth of their health this floor.", new Color(0.75f, 0.5f, 1f)); break;
                case 2: Sfx.Play(Sound.Relic, at, 1f, 1f); Vfx.Embers(at, 14, new Color(1f, 0.9f, 0.6f), 3f, 0.05f, 0.7f); UI.GameHud.Feed(who + " takes a treasure from the pedestals", new Color(1f, 0.9f, 0.6f)); break;
                case 3: Sfx.Play(Sound.Coins, at, 0.8f, 1f); UI.GameHud.ShowCombo(at + Vector3.up * 0.5f, "\"Bless you...\"", new Color(0.85f, 0.8f, 0.65f)); break;
                case 4: Sfx.Play(Sound.Relic, at, 1f, 0.8f); Sfx.Play(Sound.Coins, at, 1f, 0.8f); UI.GameHud.ShowTitleCard("THE BEGGAR PAYS YOU BACK", "and is gone", new Color(0.95f, 0.85f, 0.55f)); break;
                case 5: Sfx.Play(Sound.Slam, at, 1f, 0.45f); Sfx.Play(Sound.Summon, at, 1f, 0.6f); break;
                case 6: Sfx.Play(Sound.Relic, at, 1f, 0.9f); UI.GameHud.ShowTitleCard("PROVEN", "Gear for everyone, a Sigil and gold", new Color(1f, 0.85f, 0.45f)); break;
            }
        }

        private void Refresh()
        {
            bool mine = NetworkPlayer.Local != null && NetworkPlayer.Local.TryGetComponent<PlayerProgress>(out var me) && HasUsed(me);
            bool dim = Spent.Value || (Type.Value != Kind.Beggar && Type.Value != Kind.Bell && mine);
            if (gem != null) gem.gameObject.SetActive(!dim || Type.Value == Kind.Whetstone || Type.Value == Kind.Crucible);
            if (glow != null) glow.intensity = dim ? (Type.Value == Kind.Crucible ? 0.9f : 0.3f) : (Type.Value == Kind.Pedestal ? 3.4f : 2.4f);
            if (Spent.Value && Type.Value == Kind.Beggar)
                if (vis != null) foreach (Transform c in vis) if (c.name.StartsWith("Beggar")) c.gameObject.SetActive(false);
        }

        private void Update()
        {
            RoomUpdate();
            if (gem == null) return;
            spin += Time.deltaTime;
            if (Type.Value == Kind.Pedestal)
            {
                gem.localPosition = new Vector3(0f, 1.45f + Mathf.Sin(spin * 2f) * 0.06f, 0f);
                gem.localRotation = Quaternion.Euler(0f, spin * 60f, 0f);
            }
            else if (Type.Value == Kind.Crucible && glow != null) gem.localPosition = new Vector3(0f, 1.0f + Mathf.Sin(spin * 1.3f) * 0.008f, 0f);
            else if (Type.Value == Kind.Mirror) gem.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(spin) * 2f);
        }

        private Light AddLight(Color c, float range, float y)
        {
            var l = new GameObject("ShrineLight").AddComponent<Light>();
            l.transform.SetParent(vis, false);
            l.transform.localPosition = Vector3.up * y;
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = 2.2f;
            l.shadows = LightShadows.None;
            return l;
        }

        private Transform vis;

        private void Rebuild()
        {
            if (vis != null) Destroy(vis.gameObject);
            BuildVisual();
            Refresh();
        }

        private void BuildVisual()
        {
            vis = new GameObject("Visual").transform;
            vis.SetParent(transform, false);
            switch (Type.Value)
            {
                case Kind.Pedestal:
                {
                    var stand = MeshKit.Pivot(vis, "Stand", Vector3.zero);
                    var marble = new Color(0.86f, 0.84f, 0.8f);
                    PropKit.Block(stand, "Step", new Vector3(0.9f, 0.1f, 0.9f), Mat.Marble, marble * 0.85f, Vector3.up * 0.05f, default, 0.02f);
                    PropKit.Put(stand, "Plinth", MeshKit.Lathe("pedestalTurned", new[]
                    {
                        new Vector2(0f, 0f), new Vector2(0.4f, 0f), new Vector2(0.4f, 0.06f), new Vector2(0.34f, 0.09f), new Vector2(0.36f, 0.13f), new Vector2(0.24f, 0.2f), new Vector2(0.2f, 0.3f),
                        new Vector2(0.18f, 0.6f), new Vector2(0.2f, 0.82f), new Vector2(0.24f, 0.88f), new Vector2(0.3f, 0.92f), new Vector2(0.34f, 0.96f), new Vector2(0.34f, 0.98f), new Vector2(0f, 0.98f),
                    }, 12, false), Mat.Marble, marble, Vector3.up * 0.1f);
                    for (int i = 0; i < 12; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 30f + 15f, 0f);
                        PropKit.Put(stand, "Flute", PropKit.Bevel(new Vector3(0.025f, 0.46f, 0.012f), 0.004f), Mat.Marble, marble * 0.7f, q * new Vector3(0f, 0.68f, 0.183f), q.eulerAngles);
                    }
                    PropKit.Put(stand, "Band", ItemKit.Torus(0.34f, 0.014f, 28, 5), Mat.Gold, ItemKit.Gold * 0.85f, Vector3.up * 1.07f);
                    PropKit.Put(stand, "Cushion", PropKit.Bevel(new Vector3(0.34f, 0.07f, 0.34f), 0.03f), Mat.Cloth, new Color(0.42f, 0.08f, 0.1f), Vector3.up * 1.12f);
                    foreach (float x in new[] { -1f, 1f })
                        foreach (float z in new[] { -1f, 1f })
                            ItemKit.Tassel(stand, "Tassel", new Vector3(x * 0.16f, 1.1f, z * 0.16f), 0.08f, ItemKit.Gold * 0.8f, ItemKit.Gold);
                    foreach (float a in new[] { 0f, 120f, 240f })
                    {
                        var q = Quaternion.Euler(0f, a, 0f);
                        PropKit.Put(stand, "Prong", ItemKit.Thorn(0.012f, 0.16f), Mat.Gold, ItemKit.Gold * 0.9f, Vector3.up * 1.16f + q * new Vector3(0f, 0f, 0.07f), (q * Quaternion.Euler(20f, 0f, 0f)).eulerAngles);
                    }
                    MeshKit.MergeParts(stand);
                    var c = Relics.GemColor((Relic)Choice.Value);
                    gem = MeshKit.Pivot(vis, "Gem", Vector3.up * 1.45f);
                    var g = MeshKit.Part(gem, "Stone", ItemKit.Gem(0.1f, 0.3f, 8), Mat.Glow, Vector3.up * 0.03f, Vector3.zero, Vector3.one * 1.5f);
                    ArtLibrary.SetGlow(g.GetComponent<Renderer>(), c * 1.4f);
                    glow = AddLight(c, 6.5f, 1.6f);
                    break;
                }
                case Kind.Beggar:
                    BuildBeggar(vis);
                    glow = AddLight(new Color(1f, 0.7f, 0.4f), 4f, 1.4f);
                    break;
                case Kind.Bell:
                {
                    var frame = MeshKit.Pivot(vis, "Frame", Vector3.zero);
                    foreach (float x in new[] { -0.9f, 0.9f })
                    {
                        PropKit.Block(frame, "Sill", new Vector3(0.4f, 0.1f, 0.6f), Mat.Wood, PropKit.DarkOak, new Vector3(x, 0.05f, 0f), default, 0.02f);
                        PropKit.Block(frame, "Post", new Vector3(0.18f, 2.5f, 0.18f), Mat.Wood, PropKit.Oak, new Vector3(x, 1.3f, 0f), default, 0.02f);
                        PropKit.Block(frame, "Brace", new Vector3(0.09f, 0.6f, 0.09f), Mat.Wood, PropKit.Oak * 0.9f, new Vector3(x * 0.83f, 2.24f, 0f), new Vector3(0f, 0f, x * 28f), 0.012f);
                        PropKit.Strap(frame, "Iron", new Vector3(x, 2.5f, 0.095f), new Vector3(x, 2.15f, 0.095f), Vector3.forward, 0.06f, 0.007f, PropKit.Iron, 2);
                    }
                    PropKit.Block(frame, "Beam", new Vector3(2.1f, 0.2f, 0.22f), Mat.Wood, PropKit.DarkOak, new Vector3(0f, 2.6f, 0f), default, 0.025f);
                    PropKit.Block(frame, "Roof", new Vector3(2.3f, 0.05f, 0.4f), Mat.Wood, PropKit.DarkOak * 1.1f, new Vector3(0f, 2.73f, 0f), new Vector3(0f, 0f, 0f), 0.012f);
                    PropKit.Put(frame, "Gable", PropKit.Extrude("bellGable", new[] { new Vector2(-0.22f, 0f), new Vector2(0.22f, 0f), new Vector2(0f, 0.22f) }, 2.24f), Mat.Wood, PropKit.DarkOak * 0.9f, new Vector3(0f, 2.75f, 0f));
                    MeshKit.MergeParts(frame);
                    gem = MeshKit.Pivot(vis, "Bell", new Vector3(0f, 2.45f, 0f));
                    PropKit.Put(gem, "Bronze", ItemKit.Lathe("shrineBell", new[] { new Vector2(0f, 0f), new Vector2(0.12f, -0.02f), new Vector2(0.17f, -0.1f), new Vector2(0.2f, -0.3f), new Vector2(0.27f, -0.52f), new Vector2(0.34f, -0.7f), new Vector2(0.41f, -0.78f), new Vector2(0.36f, -0.8f), new Vector2(0.03f, -0.7f) }, 14),
                        Mat.Gold, new Color(0.6f, 0.45f, 0.22f), Vector3.zero);
                    foreach (var (y, r) in new[] { (-0.12f, 0.175f), (-0.6f, 0.3f), (-0.74f, 0.375f) })
                        PropKit.Put(gem, "Band", ItemKit.Torus(r, 0.012f, 28, 5), Mat.Gold, new Color(0.75f, 0.58f, 0.3f), Vector3.up * y);
                    PropKit.Put(gem, "Crown", ItemKit.Torus(0.06f, 0.016f, 12, 5, 180f), Mat.Gold, new Color(0.6f, 0.45f, 0.22f), Vector3.zero, new Vector3(0f, 90f, 90f));
                    PropKit.Put(gem, "Rod", ItemKit.Tube(0.012f, 0.012f, 0.6f, 6), Mat.Steel, PropKit.Iron, Vector3.down * 0.66f);
                    PropKit.Put(gem, "Clapper", ItemKit.Orb(0.065f, 12, 8), Mat.Steel, PropKit.Iron, new Vector3(0f, -0.68f, 0f));
                    MeshKit.MergeParts(gem);
                    glow = AddLight(new Color(1f, 0.75f, 0.4f), 6f, 2f);
                    break;
                }
                case Kind.Whetstone:
                {
                    var bench = MeshKit.Pivot(vis, "Bench", Vector3.zero);
                    foreach (float x in new[] { -0.45f, 0.45f })
                        foreach (float z in new[] { -0.18f, 0.18f })
                            PropKit.Block(bench, "Leg", new Vector3(0.1f, 0.62f, 0.1f), Mat.Wood, PropKit.Oak, new Vector3(x, 0.31f, z), new Vector3(z * 30f, 0f, -x * 14f), 0.015f);
                    PropKit.Block(bench, "Top", new Vector3(1.1f, 0.1f, 0.5f), Mat.Wood, PropKit.DarkOak, new Vector3(0f, 0.66f, 0f), default, 0.02f);
                    PropKit.Block(bench, "Stretcher", new Vector3(0.9f, 0.06f, 0.06f), Mat.Wood, PropKit.Oak * 0.9f, new Vector3(0f, 0.22f, 0f), default, 0.01f);
                    foreach (float z in new[] { -0.12f, 0.12f })
                    {
                        PropKit.Block(bench, "Upright", new Vector3(0.08f, 0.36f, 0.06f), Mat.Wood, PropKit.Oak, new Vector3(0f, 0.86f, z), default, 0.012f);
                        PropKit.Put(bench, "Bearing", ItemKit.Torus(0.035f, 0.012f, 10, 5), Mat.Steel, PropKit.Iron, new Vector3(0f, 0.95f, z), new Vector3(90f, 0f, 0f));
                    }
                    PropKit.Put(bench, "Trough", ItemKit.Lathe("whetTrough", new[] { new Vector2(0f, 0f), new Vector2(0.14f, 0f), new Vector2(0.18f, 0.12f), new Vector2(0.16f, 0.12f), new Vector2(0.12f, 0.02f), new Vector2(0f, 0.02f) }, 10), Mat.Wood, PropKit.DarkOak, new Vector3(0.36f, 0.71f, 0f));
                    PropKit.Block(bench, "Treadle", new Vector3(0.5f, 0.04f, 0.18f), Mat.Wood, PropKit.Oak, new Vector3(-0.1f, 0.05f, 0.32f), new Vector3(0f, 0f, 8f), 0.01f);
                    for (int i = 0; i < 4; i++)
                        PropKit.Put(bench, "OldBlade", PropKit.Extrude("oldBlade", new[] { new Vector2(-0.03f, 0f), new Vector2(0.03f, 0f), new Vector2(0.025f, 0.85f), new Vector2(0f, 0.95f), new Vector2(-0.025f, 0.85f) }, 0.012f), Mat.Steel, new Color(0.55f, 0.55f, 0.58f),
                            new Vector3(-0.9f + i * 0.12f, 0.05f, -0.3f), new Vector3(0f, 90f, 8f - i * 4f));
                    MeshKit.MergeParts(bench);
                    gem = MeshKit.Pivot(vis, "Stone", new Vector3(0f, 0.95f, 0f));
                    PropKit.Put(gem, "Wheel", ItemKit.Lathe("whetWheel", new[] { new Vector2(0f, -0.08f), new Vector2(0.38f, -0.08f), new Vector2(0.42f, -0.05f), new Vector2(0.42f, 0.05f), new Vector2(0.38f, 0.08f), new Vector2(0f, 0.08f) }, 16), Mat.StoneWall, new Color(0.7f, 0.66f, 0.6f), Vector3.zero, new Vector3(0f, 0f, 90f));
                    PropKit.Put(gem, "Axle", ItemKit.Tube(0.03f, 0.03f, 0.34f, 6), Mat.Steel, PropKit.Iron, new Vector3(0f, 0f, -0.17f), new Vector3(90f, 0f, 0f));
                    PropKit.Put(gem, "Hub", ItemKit.Tube(0.07f, 0.07f, 0.18f, 8), Mat.Steel, PropKit.Iron, new Vector3(-0.09f, 0f, 0f), new Vector3(0f, 0f, -90f));
                    MeshKit.MergeParts(gem);
                    glow = AddLight(new Color(1f, 0.6f, 0.3f), 5f, 1.6f);
                    break;
                }
                case Kind.Crucible:
                {
                    var forge = MeshKit.Pivot(vis, "Forge", Vector3.zero);
                    var iron = new Color(0.2f, 0.19f, 0.2f);
                    for (int i = 0; i < 3; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 120f, 0f);
                        PropKit.Bar(forge, "Leg", q * new Vector3(0f, 0.48f, 0.3f), q * new Vector3(0f, 0.02f, 0.44f), 0.07f, Mat.Steel, iron, 0f);
                        PropKit.Put(forge, "Toe", PropKit.Bevel(new Vector3(0.12f, 0.04f, 0.16f), 0.012f), Mat.Steel, iron, q * new Vector3(0f, 0.02f, 0.47f), q.eulerAngles);
                    }
                    PropKit.Put(forge, "Pot", ItemKit.Lathe("crucibleRound", new[]
                    {
                        new Vector2(0f, 0.42f), new Vector2(0.3f, 0.44f), new Vector2(0.42f, 0.52f), new Vector2(0.48f, 0.64f), new Vector2(0.5f, 0.85f), new Vector2(0.46f, 0.98f), new Vector2(0.44f, 1.02f), new Vector2(0.5f, 1.05f), new Vector2(0.48f, 1.08f), new Vector2(0.4f, 1.06f), new Vector2(0.38f, 0.98f), new Vector2(0f, 0.96f),
                    }, 14), Mat.Dark, new Color(0.3f, 0.26f, 0.24f), Vector3.zero);
                    foreach (float y in new[] { 0.62f, 0.9f }) PropKit.Put(forge, "Band", ItemKit.Torus(y < 0.7f ? 0.475f : 0.49f, 0.02f, 28, 5), Mat.Steel, iron * 1.4f, Vector3.up * y);
                    PropKit.Put(forge, "Spout", PropKit.Extrude("crucibleSpout", new[] { new Vector2(-0.07f, 0f), new Vector2(0.07f, 0f), new Vector2(0.03f, 0.08f), new Vector2(-0.03f, 0.08f) }, 0.16f), Mat.Dark, new Color(0.3f, 0.26f, 0.24f), new Vector3(0.5f, 1.0f, 0f), new Vector3(0f, 0f, -20f));
                    foreach (float s in new[] { -1f, 1f })
                        PropKit.Put(forge, "Lug", ItemKit.Torus(0.06f, 0.016f, 12, 5), Mat.Steel, iron * 1.4f, new Vector3(0f, 0.92f, s * 0.53f), new Vector3(0f, 0f, 90f));
                    PropKit.Coals(forge, Vector3.up * 0.02f, 0.62f, 12, 7);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        PropKit.Bar(forge, "Tong", new Vector3(0.66f + s * 0.03f, 0.02f, 0.1f), new Vector3(0.52f + s * 0.05f, 1.18f, 0.1f), 0.025f, Mat.Steel, iron * 1.5f, 0f);
                        PropKit.Put(forge, "Jaw", PropKit.Bevel(new Vector3(0.03f, 0.1f, 0.04f), 0.006f), Mat.Steel, iron * 1.5f, new Vector3(0.51f + s * 0.05f, 1.22f, 0.1f), new Vector3(0f, 0f, s * 12f));
                    }
                    PropKit.Put(forge, "Rivet", ItemKit.Orb(0.02f, 8, 6), Mat.Steel, iron * 1.6f, new Vector3(0.66f, 0.3f, 0.12f));
                    MeshKit.MergeParts(forge);
                    gem = MeshKit.Pivot(vis, "Melt", new Vector3(0f, 1.0f, 0f));
                    var melt = MeshKit.Part(gem, "Gold", PropKit.Puddle(0.39f, 4, 0.02f, 24), Mat.Glow, Vector3.zero);
                    ArtLibrary.SetGlow(melt.GetComponent<Renderer>(), new Color(1f, 0.5f, 0.12f) * 0.85f);
                    glow = AddLight(new Color(1f, 0.5f, 0.2f), 5f, 1.4f);
                    break;
                }
                case Kind.Mirror:
                {
                    var frame = MeshKit.Pivot(vis, "Frame", Vector3.zero);
                    var ebony = new Color(0.12f, 0.1f, 0.1f);
                    var gilt = ItemKit.Gold * 0.8f;
                    PropKit.Block(frame, "Foot", new Vector3(1.3f, 0.12f, 0.5f), Mat.Wood, ebony, new Vector3(0f, 0.06f, 0f), default, 0.025f);
                    foreach (float x in new[] { -0.55f, 0.55f })
                    {
                        PropKit.Put(frame, "Stile", MeshKit.Lathe("mirrorStile", new[] { new Vector2(0f, 0f), new Vector2(0.08f, 0f), new Vector2(0.08f, 0.06f), new Vector2(0.055f, 0.12f), new Vector2(0.05f, 2.0f), new Vector2(0.07f, 2.06f), new Vector2(0f, 2.1f) }, 8, false), Mat.Wood, ebony, new Vector3(x, 0.12f, 0f));
                        PropKit.Put(frame, "Finial", ItemKit.Orb(0.06f, 12, 8), Mat.Gold, gilt, new Vector3(x, 2.28f, 0f));
                        PropKit.Put(frame, "FinialSpike", ItemKit.Thorn(0.025f, 0.14f), Mat.Gold, gilt, new Vector3(x, 2.32f, 0f));
                    }
                    PropKit.Block(frame, "Head", new Vector3(1.02f, 0.1f, 0.12f), Mat.Wood, ebony, new Vector3(0f, 2.28f, 0f), default, 0.02f);
                    PropKit.Block(frame, "Sill", new Vector3(1.02f, 0.1f, 0.12f), Mat.Wood, ebony, new Vector3(0f, 0.22f, 0f), default, 0.02f);
                    PropKit.Put(frame, "Arch", PropKit.Arc(0.4f, 0.47f, -80f, 80f, 0.1f, 12), Mat.Gold, gilt, new Vector3(0f, 1.9f, 0.02f), new Vector3(0f, 90f, 0f));
                    foreach (float y in new[] { 0.3f, 2.2f })
                        PropKit.Block(frame, "Gilt", new Vector3(0.94f, 0.03f, 0.03f), Mat.Gold, gilt, new Vector3(0f, y, 0.065f), default, 0.008f);
                    foreach (float x in new[] { -0.46f, 0.46f })
                        PropKit.Block(frame, "Gilt", new Vector3(0.03f, 1.9f, 0.03f), Mat.Gold, gilt, new Vector3(x, 1.25f, 0.065f), default, 0.008f);
                    PropKit.Put(frame, "Crest", MeshKit.Lathe("mirrorCrestFine", new[] { new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.1f, 0.12f), new Vector2(0.05f, 0.3f), new Vector2(0f, 0.38f) }, 4), Mat.Gold, gilt, new Vector3(0f, 2.33f, 0f), new Vector3(0f, 45f, 0f), new Vector3(1f, 1f, 0.35f));
                    PropKit.Put(frame, "CrestGem", ItemKit.Cabochon(0.04f, 0.02f), Mat.Cloth, new Color(0.35f, 0.12f, 0.55f), new Vector3(0f, 2.45f, 0.06f), new Vector3(90f, 0f, 0f));
                    PropKit.Put(frame, "Back", PropKit.Bevel(new Vector3(0.9f, 1.95f, 0.04f), 0.01f), Mat.Wood, ebony * 0.8f, new Vector3(0f, 1.25f, -0.03f));
                    MeshKit.MergeParts(frame);
                    gem = MeshKit.Pivot(vis, "Glass", new Vector3(0f, 1.25f, 0.07f));
                    var glass = MeshKit.Part(gem, "Pane", PropKit.Bevel(new Vector3(0.88f, 1.92f, 0.02f), 0.006f), Mat.Glow, Vector3.zero);
                    ArtLibrary.SetGlow(glass.GetComponent<Renderer>(), new Color(0.35f, 0.12f, 0.55f) * 0.8f);
                    glow = AddLight(new Color(0.6f, 0.3f, 1f), 5f, 1.4f);
                    break;
                }
                default: BuildRoomVisual(); break;
            }
            if (TryGetComponent<BoxCollider>(out var body)) body.enabled = Type.Value != Kind.LiftDeck && Type.Value != Kind.VaultPlate;
            foreach (var r in GetComponentsInChildren<Renderer>()) if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("Glow")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void ServerDebugUse(PlayerProgress who) => ServerUse(who);
    }

    internal static class SideShrineVectors
    {
        public static Vector3 WithY0(this Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
