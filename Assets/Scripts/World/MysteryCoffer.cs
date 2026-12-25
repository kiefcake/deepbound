using Deepbound.Art;
using Deepbound.Loot;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class MysteryCoffer : Interactable
    {
        public const ulong NoOne = ulong.MaxValue;
        public static readonly float[] PickChance = { 0.85f, 0.7f, 0.55f };
        public const float IdleTake = 25f;

        public readonly NetworkVariable<ulong> Opener = new NetworkVariable<ulong>(NoOne);
        public readonly NetworkVariable<byte> Locks = new NetworkVariable<byte>();

        private Transform lid;
        private readonly Transform[] padlocks = new Transform[3];
        private float lidOpen, lidVel, openUntil, shakeUntil;
        private float lastAction, busyUntil;

        public static int Price => 120 + 40 * DungeonDirector.GearDepth;
        public override float Range => 2.4f;

        public static string TierPrize(int locks) => locks switch
        {
            0 => "a few embers",
            1 => "a piece of gear",
            2 => "a Sigil or FINE gear",
            _ => "A RELIC",
        };

        public override string Prompt(PlayerProgress who)
        {
            if (Opener.Value == NoOne)
                return who.Gold.Value < Price ? "Locksmith's Coffer: " + Price + " gold (you have " + who.Gold.Value + ")"
                    : "Buy the Locksmith's Coffer  -  " + Price + " gold  (three locks: each one opened betters the prize)";
            if (Opener.Value != who.OwnerClientId || Locks.Value >= 3) return null;
            int next = Locks.Value;
            return "Pick lock " + (next + 1) + " of 3  (" + Mathf.RoundToInt(PickChance[next] * 100f) + "% - a snap loses it all)   ·   step back to take: " + TierPrize(next);
        }

        protected override void ServerUse(PlayerProgress who)
        {
            if (Time.time < busyUntil) return;
            if (Opener.Value == NoOne)
            {
                if (!who.ServerSpendGold(Price)) return;
                Opener.Value = who.OwnerClientId;
                Locks.Value = 0;
                lastAction = Time.time;
                busyUntil = Time.time + 0.5f;
                BoughtRpc(who.name);
                return;
            }
            if (Opener.Value != who.OwnerClientId || Locks.Value >= 3) return;
            busyUntil = Time.time + 0.7f;
            lastAction = Time.time;
            if (Random.value < PickChance[Locks.Value]) ServerPicked(who, true);
            else ServerPicked(who, false);
        }

        public void ServerPicked(PlayerProgress who, bool opened)
        {
            if (opened)
            {
                Locks.Value++;
                PickRpc((byte)(Locks.Value - 1), true);
                if (Locks.Value >= 3) ServerTake(who);
            }
            else
            {
                PickRpc(Locks.Value, false);
                SnappedRpc(who.name, Locks.Value);
                Opener.Value = NoOne;
                Locks.Value = 0;
            }
        }

        public void ServerTake(PlayerProgress who)
        {
            int locks = Locks.Value;
            Opener.Value = NoOne;
            Locks.Value = 0;
            if (who == null) return;
            int depth = DungeonDirector.GearDepth;
            var at = transform.position + transform.forward * 1.1f + Vector3.up * 0.05f;
            var dir = DungeonDirector.Instance;
            string prize;
            switch (locks)
            {
                case 0:
                    dir.ServerDropLoot(at, LootKind.Embers, Random.Range(15, 31));
                    prize = "a few embers";
                    break;
                case 1:
                    { var item = Gear.Roll(depth, Random.value < 0.3f ? 1 : 0); GearDrop.ServerSpawn(item, who.OwnerClientId, at); prize = Gear.Name(item); }
                    break;
                case 2:
                    if (Random.value < 0.4f) { dir.ServerDropLoot(at, LootKind.Sigil, 1); prize = "a Sigil"; }
                    else { var item = Gear.Roll(depth, 1); GearDrop.ServerSpawn(item, who.OwnerClientId, at); prize = Gear.Name(item); }
                    break;
                default:
                    dir.ServerOfferRelics(at, transform.position);
                    prize = "A RELIC";
                    break;
            }
            OpenFxRpc(who.name, prize, locks);
        }

        private void Update()
        {
            if (IsServer && Opener.Value != NoOne)
            {
                PlayerProgress opener = null;
                foreach (var p in Player.PlayerLife.All)
                    if (p != null && p.OwnerClientId == Opener.Value) opener = p.GetComponent<PlayerProgress>();
                if (opener == null) { Opener.Value = NoOne; Locks.Value = 0; }
                else if (Vector3.Distance(opener.transform.position, transform.position) > Range + 1.2f || Time.time - lastAction > IdleTake) ServerTake(opener);
            }
            Spring.Step(ref lidOpen, ref lidVel, Time.time < openUntil ? 1f : 0f, 110f, 10f, Time.deltaTime);
            if (lid != null)
            {
                float shake = Time.time < shakeUntil ? Mathf.Sin(Time.time * 70f) * 3f : 0f;
                lid.localRotation = Quaternion.Euler(-100f * lidOpen + shake, 0f, 0f);
            }
            for (int i = 0; i < 3; i++)
            {
                if (padlocks[i] == null) continue;
                bool open = Opener.Value != NoOne && i < Locks.Value;

                padlocks[i].localRotation = Quaternion.Slerp(padlocks[i].localRotation, Quaternion.Euler(open ? 70f : 0f, 0f, open ? 25f : 0f), Time.deltaTime * 10f);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BoughtRpc(string who)
        {
            Sfx.Play(Sound.Chips, transform.position + Vector3.up, 0.8f);
            UI.GameHud.Feed(who + " buys the Locksmith's Coffer...", new Color(0.85f, 0.7f, 1f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PickRpc(byte index, bool opened)
        {
            var at = padlocks[Mathf.Min(index, 2)] != null ? padlocks[Mathf.Min(index, 2)].position : transform.position + Vector3.up * 0.6f;
            if (opened)
            {
                Sfx.Play(Sound.UiClick, at, 0.8f, 0.8f);
                Vfx.Embers(at, 8, new Color(1f, 0.8f, 0.4f), 2f, 0.04f, 0.5f);
                UI.GameHud.ShowCombo(at + Vector3.up * 0.4f, "CLICK", new Color(1f, 0.85f, 0.45f));
            }
            else
            {
                shakeUntil = Time.time + 0.5f;
                Sfx.Play(Sound.Block, at, 1f, 0.7f);
                UI.GameHud.ShowCombo(at + Vector3.up * 0.4f, "SNAP!", new Color(1f, 0.4f, 0.35f));
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SnappedRpc(string who, byte locks)
        {
            UI.GameHud.Feed(who + "'s pick snaps in the coffer" + (locks > 0 ? " after " + locks + " lock" + (locks > 1 ? "s" : "") : "") + ". It keeps everything.", new Color(1f, 0.45f, 0.4f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void OpenFxRpc(string who, string prize, int locks)
        {
            openUntil = Time.time + 2f;
            Sfx.Play(Sound.Relic, transform.position + Vector3.up, 0.9f, locks >= 3 ? 0.8f : 1.2f);
            var gold = new Color(1f, 0.8f, 0.35f);
            Vfx.Embers(transform.position + Vector3.up * 0.8f, 10 + locks * 10, gold, 4f, 0.06f, 0.9f);
            UI.GameHud.Feed(who + " opens the coffer (" + locks + " lock" + (locks == 1 ? "" : "s") + "): " + prize + (locks >= 3 ? "!" : ""), gold);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            var stone = new Color(0.6f, 0.58f, 0.6f);
            var black = new Color(0.17f, 0.16f, 0.19f);
            var gilt = PropKit.Brass;
            PropKit.Block(transform, "Plinth", new Vector3(1.2f, 0.21f, 0.8f), Mat.StoneWall, stone, Vector3.up * 0.105f, default, 0.02f);
            foreach (var f in new[] { 0f, 90f, 180f, 270f })
            {
                var q = Quaternion.Euler(0f, f, 0f);
                float half = f % 180f == 0f ? 0.4f : 0.6f, len = f % 180f == 0f ? 1.2f : 0.8f;
                PropKit.Moulding(transform, "PlinthCap", q * new Vector3(0f, 0.21f, half - 0.04f), q, len + 0.04f, 0.06f, 0.045f, Mat.StoneWall, stone * 1.06f);
            }
            var box = new Vector3(1f, 0.55f, 0.6f);
            PropKit.Put(transform, "Body", PropKit.Bevel(box, 0.02f), Mat.Steel, black, Vector3.up * 0.53f);
            foreach (float z in new[] { -1f, 1f })
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 6; c++)
                    {
                        float x = -0.43f + c * 0.172f;
                        if (Mathf.Abs(Mathf.Abs(x) - 0.35f) < 0.06f) continue;
                        PropKit.RivetAt(transform, "Stud", new Vector3(x, 0.35f + r * 0.17f, z * 0.3f), new Vector3(0f, 0f, z), 0.019f, black * 1.6f);
                    }
            foreach (float x in new[] { -0.35f, 0.35f })
                foreach (float z in new[] { -1f, 1f })
                    PropKit.Strap(transform, "Band", new Vector3(x, 0.255f, z * 0.306f), new Vector3(x, 0.8f, z * 0.306f), new Vector3(0f, 0f, z), 0.07f, 0.012f, gilt, 3, Mat.Gold);
            PropKit.CornerGuards(transform, Vector3.up * 0.53f, box + new Vector3(0.006f, 0f, 0.006f), 0.06f, gilt * 0.85f, 2);
            foreach (float x in new[] { -1f, 1f })
                PropKit.RingPull(transform, "Handle", new Vector3(x * 0.505f, 0.62f, 0f), new Vector3(x, 0f, 0f), 0.07f, gilt);
            lid = MeshKit.Pivot(transform, "Hinge", new Vector3(0f, 0.8f, -0.3f));
            var hip = MeshKit.Pivot(lid, "LidShape", new Vector3(0f, 0f, 0.3f));
            hip.localScale = new Vector3(0.721f, 1f, 0.438f);
            PropKit.Put(hip, "Lid", MeshKit.Lathe("lockLid", new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0.05f), new Vector2(0.97f, 0.06f), new Vector2(0.62f, 0.17f), new Vector2(0.6f, 0.19f), new Vector2(0f, 0.19f) }, 4),
                Mat.Steel, black, Vector3.zero, new Vector3(0f, 45f, 0f));
            PropKit.Put(lid, "LidRidge", PropKit.Bevel(new Vector3(0.42f, 0.03f, 0.08f), 0.01f), Mat.Gold, gilt, new Vector3(0f, 0.19f, 0.3f));
            foreach (float x in new[] { -0.35f, 0.35f })
                PropKit.Put(lid, "LidBand", PropKit.Bevel(new Vector3(0.07f, 0.052f, 0.64f), 0.008f), Mat.Gold, gilt, new Vector3(x, 0.026f, 0.3f));
            ItemKit.Setting(lid, "Gem", new Vector3(0f, 0.11f, 0.545f), new Vector3(-62f, 0f, 0f), 0.055f, new Color(0.75f, 0.45f, 1f), gilt, 6);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.26f;
                PropKit.Block(transform, "Hasp" + i, new Vector3(0.05f, 0.09f, 0.02f), Mat.Steel, black * 1.8f, new Vector3(x, 0.75f, 0.31f), default, 0.005f);
                PropKit.Put(transform, "Staple" + i, ItemKit.Torus(0.02f, 0.006f, 12, 5), Mat.Steel, black * 1.8f, new Vector3(x, 0.72f, 0.325f), new Vector3(0f, 0f, 90f));
                var pl = MeshKit.Pivot(transform, "Padlock" + i, new Vector3(x, 0.72f, 0.33f));
                PropKit.Put(pl, "Shackle", ItemKit.Torus(0.028f, 0.0075f, 14, 5, 180f), Mat.Steel, PropKit.Iron * 1.3f, new Vector3(0f, -0.045f, 0.01f), new Vector3(0f, 0f, -90f));
                foreach (float sx in new[] { -0.028f, 0.028f }) PropKit.Put(pl, "Shackle", ItemKit.Tube(0.0075f, 0.0075f, 0.025f, 6), Mat.Steel, PropKit.Iron * 1.3f, new Vector3(sx, -0.07f, 0.01f));
                PropKit.Put(pl, "Case", MeshKit.Lathe("lockCase", new[] { new Vector2(0f, -0.05f), new Vector2(0.04f, -0.05f), new Vector2(0.052f, -0.03f), new Vector2(0.055f, 0f), new Vector2(0.046f, 0.03f), new Vector2(0f, 0.035f) }, 12, false),
                    Mat.Gold, gilt, new Vector3(0f, -0.105f, 0.01f), new Vector3(90f, 0f, 0f), new Vector3(1f, 0.7f, 1f));
                PropKit.Put(pl, "Keyhole", PropKit.Bevel(new Vector3(0.012f, 0.03f, 0.006f), 0.002f), Mat.Dark, PropKit.Soot, new Vector3(0f, -0.11f, 0.037f));
                padlocks[i] = pl;
            }
            MeshKit.MergeParts(transform);
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.2f, 0.5f);
            glow.type = LightType.Point;
            glow.color = new Color(0.75f, 0.45f, 1f);
            glow.range = 3f;
            glow.intensity = 1.2f;
        }
    }
}
