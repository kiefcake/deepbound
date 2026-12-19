using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.UI;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class PondFishing : Interactable
    {
        public const int MaxCatches = 6;
        public const float Window = 0.9f, MinWait = 2.5f, MaxWait = 8f, ReelLimit = 14f, MinSize = 0.75f, MaxSize = 1.35f, BigSize = 1.25f;

        public enum Rarity : byte { Common, Uncommon, Rare, Epic, Legendary }
        public enum Shape : byte { Junk, Coins, Fish, Ember, Bottle, Pearl }

        public struct Catch
        {
            public string Name;
            public Rarity Rarity;
            public Shape Shape;
            public int Gold, Embers;
            public float Weight, Fight, Size;
            public Color Tint;
        }

        public static readonly Catch[] Catches =
        {
            new Catch { Name = "an old boot", Rarity = Rarity.Common, Shape = Shape.Junk, Gold = 1, Weight = 9f, Fight = 0.2f, Size = 1f, Tint = new Color(0.3f, 0.2f, 0.12f) },
            new Catch { Name = "a rusted key", Rarity = Rarity.Common, Shape = Shape.Junk, Gold = 2, Weight = 7f, Fight = 0.2f, Size = 0.6f, Tint = new Color(0.45f, 0.3f, 0.2f) },
            new Catch { Name = "a bent spoon", Rarity = Rarity.Common, Shape = Shape.Junk, Gold = 2, Weight = 7f, Fight = 0.2f, Size = 0.5f, Tint = new Color(0.6f, 0.6f, 0.62f) },
            new Catch { Name = "a fistful of drowned coins", Rarity = Rarity.Common, Shape = Shape.Coins, Gold = 12, Weight = 18f, Fight = 0.3f, Size = 1f, Tint = new Color(1f, 0.8f, 0.4f) },
            new Catch { Name = "a pond perch", Rarity = Rarity.Uncommon, Shape = Shape.Fish, Gold = 10, Weight = 16f, Fight = 0.45f, Size = 0.8f, Tint = new Color(0.45f, 0.55f, 0.32f) },
            new Catch { Name = "a silver eel", Rarity = Rarity.Uncommon, Shape = Shape.Fish, Gold = 14, Weight = 10f, Fight = 0.6f, Size = 1.3f, Tint = new Color(0.62f, 0.68f, 0.7f) },
            new Catch { Name = "a cold ember stone", Rarity = Rarity.Uncommon, Shape = Shape.Ember, Embers = 9, Weight = 12f, Fight = 0.35f, Size = 1f, Tint = new Color(1f, 0.5f, 0.2f) },
            new Catch { Name = "a golden koi", Rarity = Rarity.Rare, Shape = Shape.Fish, Gold = 28, Weight = 7f, Fight = 0.7f, Size = 1f, Tint = new Color(0.95f, 0.62f, 0.2f) },
            new Catch { Name = "a stoppered bottle", Rarity = Rarity.Rare, Shape = Shape.Bottle, Gold = 15, Weight = 6f, Fight = 0.4f, Size = 1f, Tint = new Color(0.95f, 0.2f, 0.2f) },
            new Catch { Name = "a bone carp", Rarity = Rarity.Epic, Shape = Shape.Fish, Gold = 50, Weight = 3.5f, Fight = 0.85f, Size = 1.5f, Tint = new Color(0.9f, 0.86f, 0.74f) },
            new Catch { Name = "the Moon Pearl", Rarity = Rarity.Legendary, Shape = Shape.Pearl, Gold = 80, Weight = 1.5f, Fight = 0.95f, Size = 1f, Tint = new Color(0.95f, 0.95f, 1f) },
        };

        public static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Uncommon => new Color(0.55f, 0.9f, 0.5f),
            Rarity.Rare => new Color(0.45f, 0.7f, 1f),
            Rarity.Epic => new Color(0.8f, 0.5f, 1f),
            Rarity.Legendary => new Color(1f, 0.82f, 0.35f),
            _ => new Color(0.82f, 0.84f, 0.86f),
        };

        public static float ReelSeconds(int kind) => 2.2f + Catches[kind].Fight * 2.4f;

        public static int ScaledGold(int kind, float size) => Catches[kind].Gold > 0 ? Mathf.Max(1, Mathf.RoundToInt(Catches[kind].Gold * size)) : 0;

        private class Line { public double BiteAt, HookedAt; public int Caught, Visit, Kind; public float Size = 1f; public bool Cast, Hooked; }
        private readonly Dictionary<ulong, Line> lines = new Dictionary<ulong, Line>();

        private double localBite = -1;
        private int localCaught;
        private static double Now => NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;

        public override float Range => 3f;

        private static int Visit => DungeonDirector.Instance != null ? DungeonDirector.Instance.NextDepth.Value * 1000 + (int)(DungeonDirector.Instance.RunStartedAt.Value % 997) : 0;

        public override string Prompt(PlayerProgress who)
        {
            bool mine = NetworkManager.Singleton != null && who.OwnerClientId == NetworkManager.Singleton.LocalClientId;
            if (mine && Reeling) return "Hold F to rise  -  keep the marker in the green";
            if (mine && localBite > 0)
            {
                double dt = Now - localBite;
                if (dt >= 0 && dt <= Window) return "Bite!  -  F to strike";
                return dt > Window ? "It got away  -  F to cast again" : "Watch the float  -  F to strike when it plunges";
            }
            if (mine && localCaught >= MaxCatches) return "The pond is fished out for this visit";
            return "Fish the pond  -  " + (MaxCatches - (mine ? localCaught : 0)) + " casts left this visit";
        }

        private Line LineOf(PlayerProgress who)
        {
            if (!lines.TryGetValue(who.OwnerClientId, out var line)) lines[who.OwnerClientId] = line = new Line();
            if (line.Visit != Visit) { line.Visit = Visit; line.Caught = 0; line.Cast = false; line.Hooked = false; }
            return line;
        }

        protected override void ServerUse(PlayerProgress who)
        {
            var line = LineOf(who);
            if (line.Hooked)
            {
                if (Now - line.HookedAt < ReelLimit) return;
                line.Hooked = false;
            }
            if (!line.Cast)
            {
                if (line.Caught >= MaxCatches) return;
                line.Cast = true;
                line.BiteAt = Now + Random.Range(MinWait, MaxWait);
                CastRpc(who.OwnerClientId, line.BiteAt, line.Caught);
                return;
            }
            line.Cast = false;
            double dt = Now - line.BiteAt;
            if (dt < -0.15 || dt > Window + 0.35) { MissRpc(who.OwnerClientId, dt < 0); return; }
            line.Hooked = true;
            line.HookedAt = Now;
            line.Kind = Roll();
            line.Size = Random.Range(MinSize, MaxSize);
            HookRpc(who.OwnerClientId, line.Kind);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void ReelRpc(NetworkObjectReference user, bool landed)
        {
            if (!user.TryGet(out var obj) || !obj.TryGetComponent<PlayerProgress>(out var who)) return;
            ServerReel(who, landed);
        }

        public bool ServerReel(PlayerProgress who, bool landed)
        {
            var line = LineOf(who);
            if (!line.Hooked) return false;
            line.Hooked = false;
            double held = Now - line.HookedAt;
            if (!landed || held < ReelSeconds(line.Kind) * 0.5f || held > ReelLimit) { MissRpc(who.OwnerClientId, false); return false; }
            line.Caught++;
            ServerLand(who, line.Caught, line.Kind, line.Size);
            return true;
        }

        public void ServerDebugCast(PlayerProgress who, float wait)
        {
            var line = LineOf(who);
            line.Cast = true;
            line.BiteAt = Now + wait;
            CastRpc(who.OwnerClientId, line.BiteAt, line.Caught);
        }

        public void ServerDebugHook(PlayerProgress who, int kind, float ago)
        {
            var line = LineOf(who);
            line.Cast = false;
            line.Hooked = true;
            line.Kind = Mathf.Clamp(kind, 0, Catches.Length - 1);
            line.Size = 1f;
            line.HookedAt = Now - ago;
        }

        private static int Roll()
        {
            float total = 0f;
            foreach (var c in Catches) total += c.Weight;
            float r = Random.value * total;
            for (int i = 0; i < Catches.Length; i++)
            {
                r -= Catches[i].Weight;
                if (r <= 0f) return i;
            }
            return 0;
        }

        public string ServerCatch(PlayerProgress who, int caught) => ServerLand(who, caught, Roll(), 1f);

        private string ServerLand(PlayerProgress who, int caught, int kind, float size)
        {
            var c = Catches[kind];
            int gold = ScaledGold(kind, size);
            int embers = c.Embers > 0 ? Mathf.Max(1, Mathf.RoundToInt(c.Embers * size)) : 0;
            bool potion = false;
            if (c.Shape == Shape.Bottle && who.TryGetComponent<Flasks>(out var pouch) && pouch.Count(Flasks.Kind.Health) < Flasks.Max)
            {
                pouch.ServerAdd(Flasks.Kind.Health, 1);
                gold = 0;
                potion = true;
            }
            if (gold > 0) who.ServerAddGold(gold);
            if (embers > 0) DungeonDirector.Instance?.ServerDropEmbers(who.transform.position + Vector3.up * 0.5f, embers);
            CatchRpc(who.OwnerClientId, who.name, kind, gold, embers, potion, caught, size);
            return c.Name;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CastRpc(ulong client, double biteAt, int caught)
        {
            var rig = RigOf(client);
            rig.BiteAt = biteAt;
            rig.Until = Time.time + (float)(biteAt - Now) + Window + 2f;
            rig.Hooked = false;
            rig.Splashed = false;
            rig.CastAt = Time.time;
            Sfx.Play(Sound.Splash, FloatWorld(rig), 0.5f, 1.4f);
            Vfx.Ring(FloatWorld(rig), 0.45f, WaterGlint, 0.6f);
            if (NetworkManager != null && client == NetworkManager.LocalClientId) { localBite = biteAt; localCaught = caught; }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HookRpc(ulong client, int kind)
        {
            var rig = RigOf(client);
            rig.Hooked = true;
            rig.Until = Time.time + ReelLimit;
            Sfx.Play(Sound.Splash, FloatWorld(rig), 0.8f, 0.9f);
            Vfx.Ring(FloatWorld(rig), 0.6f, WaterGlint, 0.5f);
            if (NetworkManager == null || client != NetworkManager.LocalClientId) return;
            localBite = -1;
            BeginReel(kind);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MissRpc(ulong client, bool early)
        {
            if (rigs.TryGetValue(client, out var rig)) { rig.Hooked = false; rig.Until = 0f; }
            if (NetworkManager == null || client != NetworkManager.LocalClientId) return;
            localBite = -1;
            EndReel();
            Sfx.Play(Sound.Splash, transform.position + Vector3.up * 0.3f, 0.4f, 0.7f);
            GameHud.ShowCombo(transform.position + Vector3.up * 1.6f, early ? "TOO SOON" : "IT GOT AWAY", new Color(0.75f, 0.75f, 0.8f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CatchRpc(ulong client, string who, int kind, int gold, int embers, bool potion, int caught, float size)
        {
            var c = Catches[kind];
            var color = RarityColor(c.Rarity);
            Vector3 from = transform.position;
            if (rigs.TryGetValue(client, out var rig)) { from = FloatWorld(rig); rig.Hooked = false; rig.Until = 0f; }
            Sfx.Play(Sound.Splash, from, 0.9f, 1f);
            Vfx.Ring(from, 0.8f, WaterGlint, 0.7f);
            Vfx.Embers(from + Vector3.up * 0.1f, 14, new Color(0.7f, 0.85f, 1f), 3.5f, 0.04f, 0.8f);
            if (gold >= 6) Sfx.Play(Sound.Coins, transform.position + Vector3.up, 0.8f, 1.1f);
            if (c.Rarity >= Rarity.Rare) Sfx.Play(Sound.Relic, transform.position + Vector3.up, c.Rarity == Rarity.Legendary ? 1f : 0.6f, c.Rarity == Rarity.Legendary ? 1f : 1.25f);
            LaunchCatch(client, kind, size, from);
            GameHud.ShowCombo(transform.position + Vector3.up * 2.4f, (size >= BigSize ? "BIG  " : "") + c.Rarity.ToString().ToUpperInvariant(), color);
            var me = NetworkPlayer.Local;
            bool near = me != null && Vector3.Distance(me.transform.position, transform.position) < 14f;
            if (near || c.Rarity == Rarity.Legendary)
                GameHud.Feed(who + " lands " + (size >= BigSize ? "a big " : "") + c.Name + (potion ? " (a health potion)" : gold > 0 ? "  (+" + gold + " gold)" : embers > 0 ? "  (+" + embers + " embers)" : ""), color);
            if (NetworkManager != null && client == NetworkManager.LocalClientId) { localBite = -1; localCaught = caught; EndReel(); }
        }
    }
}
