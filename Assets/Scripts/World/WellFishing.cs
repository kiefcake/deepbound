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
    public class WellFishing : Interactable
    {
        public const int MaxCatches = 6;
        public const float Window = 0.8f, MinWait = 2.5f, MaxWait = 8f, ReelLimit = 12f, SafeLow = 0.3f, SafeHigh = 0.78f;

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
            new Catch { Name = "a well perch", Rarity = Rarity.Uncommon, Shape = Shape.Fish, Gold = 10, Weight = 16f, Fight = 0.45f, Size = 0.8f, Tint = new Color(0.45f, 0.5f, 0.32f) },
            new Catch { Name = "a cave eel", Rarity = Rarity.Uncommon, Shape = Shape.Fish, Gold = 14, Weight = 10f, Fight = 0.6f, Size = 1.3f, Tint = new Color(0.22f, 0.24f, 0.2f) },
            new Catch { Name = "a cold ember stone", Rarity = Rarity.Uncommon, Shape = Shape.Ember, Embers = 9, Weight = 12f, Fight = 0.35f, Size = 1f, Tint = new Color(1f, 0.5f, 0.2f) },
            new Catch { Name = "a blind cavefish", Rarity = Rarity.Rare, Shape = Shape.Fish, Gold = 28, Weight = 7f, Fight = 0.7f, Size = 1f, Tint = new Color(0.85f, 0.82f, 0.8f) },
            new Catch { Name = "a stoppered bottle", Rarity = Rarity.Rare, Shape = Shape.Bottle, Gold = 15, Weight = 6f, Fight = 0.4f, Size = 1f, Tint = new Color(0.95f, 0.2f, 0.2f) },
            new Catch { Name = "a bone carp", Rarity = Rarity.Epic, Shape = Shape.Fish, Gold = 50, Weight = 3.5f, Fight = 0.85f, Size = 1.5f, Tint = new Color(0.9f, 0.86f, 0.74f) },
            new Catch { Name = "the Well Pearl", Rarity = Rarity.Legendary, Shape = Shape.Pearl, Gold = 80, Weight = 1.5f, Fight = 0.95f, Size = 1f, Tint = new Color(0.95f, 0.95f, 1f) },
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

        private class Line { public double BiteAt, HookedAt; public int Caught, Visit, Kind; public bool Cast, Hooked; }
        private readonly Dictionary<ulong, Line> lines = new Dictionary<ulong, Line>();

        private double localBite = -1;
        private int localCaught, reelKind = -1;
        private float tension, reelProgress, slack, pull, nextSurge, reelStart;
        private bool waitRelease;
        private Transform rope, bob, display;
        private float displayUntil;
        private readonly List<(double bite, float until)> showing = new List<(double, float)>();
        private bool hookedShown, biteSplashed;
        private static double Now => NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;

        public override float Range => 2.6f;

        private static int Visit => DungeonDirector.Instance != null ? DungeonDirector.Instance.NextDepth.Value * 1000 + (int)(DungeonDirector.Instance.RunStartedAt.Value % 997) : 0;

        public override string Prompt(PlayerProgress who)
        {
            bool mine = NetworkManager.Singleton != null && who.OwnerClientId == NetworkManager.Singleton.LocalClientId;
            if (mine && reelKind >= 0) return "Hold F to reel  -  keep the line in the green";
            if (mine && localBite > 0)
            {
                double dt = Now - localBite;
                if (dt >= 0 && dt <= Window) return "Bite!  -  F to strike";
                return dt > Window ? "It got away  -  F to cast again" : "Watch the float  -  F to strike when it plunges";
            }
            if (mine && localCaught >= MaxCatches) return "The well is fished out for this visit";
            return "Fish the well  -  " + (MaxCatches - (mine ? localCaught : 0)) + " casts left this visit";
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
            ServerLand(who, line.Caught, line.Kind);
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

        public string ServerCatch(PlayerProgress who, int caught) => ServerLand(who, caught, Roll());

        private string ServerLand(PlayerProgress who, int caught, int kind)
        {
            var c = Catches[kind];
            int gold = c.Gold;
            bool potion = false;
            if (c.Shape == Shape.Bottle && who.TryGetComponent<Flasks>(out var pouch) && pouch.Count(Flasks.Kind.Health) < Flasks.Max)
            {
                pouch.ServerAdd(Flasks.Kind.Health, 1);
                gold = 0;
                potion = true;
            }
            if (gold > 0) who.ServerAddGold(gold);
            if (c.Embers > 0) DungeonDirector.Instance?.ServerDropEmbers(who.transform.position + Vector3.up * 0.5f, c.Embers);
            CatchRpc(who.OwnerClientId, who.name, kind, gold, potion, caught);
            return c.Name;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CastRpc(ulong client, double biteAt, int caught)
        {
            showing.Add((biteAt, Time.time + (float)(biteAt - Now) + Window + 2f));
            biteSplashed = false;
            Sfx.Play(Sound.Splash, transform.position + Vector3.up * 0.3f, 0.5f, 1.4f);
            if (NetworkManager != null && client == NetworkManager.LocalClientId) { localBite = biteAt; localCaught = caught; }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HookRpc(ulong client, int kind)
        {
            showing.Clear();
            hookedShown = true;
            Sfx.Play(Sound.Splash, transform.position + Vector3.up * 0.5f, 0.8f, 0.9f);
            Vfx.Ring(BobWorld + Vector3.up * 0.02f, 0.35f, new Color(0.75f, 0.85f, 0.95f, 0.7f), 0.5f);
            if (NetworkManager == null || client != NetworkManager.LocalClientId) return;
            localBite = -1;
            reelKind = kind;
            reelStart = Time.time;
            tension = 0.5f;
            reelProgress = 0f;
            slack = 0f;
            pull = 0f;
            nextSurge = Time.time + 0.5f;
            waitRelease = true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MissRpc(ulong client, bool early)
        {
            showing.Clear();
            hookedShown = false;
            if (NetworkManager == null || client != NetworkManager.LocalClientId) return;
            localBite = -1;
            reelKind = -1;
            Sfx.Play(Sound.Splash, transform.position + Vector3.up * 0.3f, 0.4f, 0.7f);
            GameHud.ShowCombo(transform.position + Vector3.up * 1.6f, early ? "TOO SOON" : "IT GOT AWAY", new Color(0.75f, 0.75f, 0.8f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CatchRpc(ulong client, string who, int kind, int gold, bool potion, int caught)
        {
            showing.Clear();
            hookedShown = false;
            var c = Catches[kind];
            var color = RarityColor(c.Rarity);
            Sfx.Play(Sound.Splash, transform.position + Vector3.up * 0.4f, 0.9f, 1f);
            if (gold >= 6) Sfx.Play(Sound.Coins, transform.position + Vector3.up, 0.8f, 1.1f);
            if (c.Rarity >= Rarity.Rare) Sfx.Play(Sound.Relic, transform.position + Vector3.up, c.Rarity == Rarity.Legendary ? 1f : 0.6f, c.Rarity == Rarity.Legendary ? 1f : 1.25f);
            if (c.Rarity >= Rarity.Epic) Vfx.Embers(transform.position + Vector3.up * 1.8f, 20, color, 4f, 0.05f, 1f);
            ShowCatch(kind);
            GameHud.ShowCombo(transform.position + Vector3.up * 2.4f, c.Rarity.ToString().ToUpperInvariant(), color);
            var me = NetworkPlayer.Local;
            bool near = me != null && Vector3.Distance(me.transform.position, transform.position) < 14f;
            if (near || c.Rarity == Rarity.Legendary)
                GameHud.Feed(who + " lands " + c.Name + (potion ? " (a health potion)" : gold > 0 ? "  (+" + gold + " gold)" : c.Embers > 0 ? "  (+" + c.Embers + " embers)" : ""), color);
            if (NetworkManager != null && client == NetworkManager.LocalClientId) { localBite = -1; localCaught = caught; reelKind = -1; }
        }

        private Vector3 BobWorld => bob != null ? bob.position : transform.position + Vector3.up * 0.86f;

        private void ShowCatch(int kind)
        {
            if (display != null) Destroy(display.gameObject);
            var c = Catches[kind];
            display = MeshKit.Pivot(transform, "Catch", new Vector3(0.3f, 1.75f, 0f));
            var body = MeshKit.Pivot(display, "Body", new Vector3(0f, -0.12f * c.Size, 0f));
            switch (c.Shape)
            {
                case Shape.Fish:
                    var fish = MeshKit.Part(body, "Fish", MeshKit.Ball(0.1f, 8, 6), Mat.Cloth, Vector3.zero, default, new Vector3(0.45f, 1.5f, 0.75f) * c.Size);
                    ArtLibrary.Tint(fish.GetComponent<Renderer>(), c.Tint);
                    var tail = MeshKit.Part(body, "Tail", MeshKit.Box(new Vector3(0.012f, 0.09f, 0.12f)), Mat.Cloth, new Vector3(0f, -0.17f * c.Size, 0f), new Vector3(0f, 0f, 0f), Vector3.one * c.Size);
                    ArtLibrary.Tint(tail.GetComponent<Renderer>(), c.Tint * 0.8f);
                    var fin = MeshKit.Part(body, "Fin", MeshKit.Box(new Vector3(0.01f, 0.08f, 0.05f)), Mat.Cloth, new Vector3(0f, 0f, -0.07f * c.Size), default, Vector3.one * c.Size);
                    ArtLibrary.Tint(fin.GetComponent<Renderer>(), c.Tint * 0.7f);
                    foreach (float s in new[] { -1f, 1f })
                        MeshKit.Part(body, "Eye", MeshKit.Ball(0.012f, 5, 3), c.Rarity >= Rarity.Rare ? Mat.Glow : Mat.Dark, new Vector3(s * 0.04f * c.Size, 0.1f * c.Size, 0.03f * c.Size));
                    break;
                case Shape.Coins:
                    LootDrop.BuildCoinPile(MeshKit.Pivot(body, "Purse", new Vector3(0f, 0.3f, 0f)), 20);
                    break;
                case Shape.Ember:
                    var stone = MeshKit.Part(body, "Stone", MeshKit.Ball(0.07f, 6, 4), Mat.Glow, Vector3.zero, new Vector3(20f, 30f, 0f), new Vector3(1f, 0.8f, 0.9f));
                    ArtLibrary.SetGlow(stone.GetComponent<Renderer>(), c.Tint * 1.4f);
                    break;
                case Shape.Bottle:
                    var bottle = MeshKit.Part(body, "Bottle", MeshKit.Lathe("fishBottle", new[]
                    {
                        new Vector2(0f, -0.1f), new Vector2(0.06f, -0.09f), new Vector2(0.065f, 0f), new Vector2(0.03f, 0.05f), new Vector2(0.025f, 0.1f), new Vector2(0f, 0.105f),
                    }, 8), Mat.Glow, Vector3.zero);
                    ArtLibrary.SetGlow(bottle.GetComponent<Renderer>(), c.Tint);
                    break;
                case Shape.Pearl:
                    var pearl = MeshKit.Part(body, "Pearl", MeshKit.Ball(0.06f, 10, 8), Mat.Glow, Vector3.zero);
                    ArtLibrary.SetGlow(pearl.GetComponent<Renderer>(), c.Tint * 1.6f);
                    LootDrop.BuildGlint(body, new Vector3(0.04f, 0.04f, 0.04f)).localScale = Vector3.one;
                    break;
                default:
                    var lump = MeshKit.Part(body, "Junk", MeshKit.Box(new Vector3(0.1f, 0.16f, 0.06f)), Mat.Leather, Vector3.zero, new Vector3(10f, 25f, 15f), Vector3.one * c.Size);
                    ArtLibrary.Tint(lump.GetComponent<Renderer>(), c.Tint);
                    break;
            }
            displayUntil = Time.time + 3f;
        }

        private void Update()
        {
            TickReel();
            if (display != null)
            {
                if (Time.time > displayUntil) { Destroy(display.gameObject); display = null; }
                else display.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 5f) * 12f, Time.time * 70f, Mathf.Sin(Time.time * 9f) * 8f);
            }
            if (rope == null) return;
            for (int i = showing.Count - 1; i >= 0; i--) if (Time.time > showing[i].until) showing.RemoveAt(i);
            bool hooked = hookedShown;
            bool active = showing.Count > 0 || hooked || display != null;
            rope.gameObject.SetActive(active);
            bob.gameObject.SetActive(showing.Count > 0);
            if (!active) return;
            float length = display != null ? 0.3f : 1f;
            rope.localScale = new Vector3(1f, length, 1f);
            if (hooked)
            {
                rope.localPosition = new Vector3(0.3f + Mathf.Sin(Time.time * 31f) * 0.02f, RopeTop - 0.65f, Mathf.Cos(Time.time * 23f) * 0.02f);
                return;
            }
            rope.localPosition = new Vector3(0.3f, RopeTop - 0.65f * length, 0f);
            if (showing.Count == 0) return;
            double bite = showing[showing.Count - 1].bite;
            float dt = (float)(Now - bite);
            bool biting = dt >= 0f && dt <= Window;
            float nibble = Mathf.Max(Nibble(dt + 1.6f), Nibble(dt + 0.75f));
            float dip = biting ? 0.13f + Mathf.Sin(Time.time * 38f) * 0.02f : nibble * 0.035f;
            bob.localPosition = new Vector3(0.3f, 0.86f - dip + Mathf.Sin(Time.time * 2f) * 0.008f, 0f);
            if (nibble > 0.9f && Time.frameCount % 8 == 0) Sfx.Play(Sound.Splash, BobWorld, 0.12f, 2.1f);
            if (biting && !biteSplashed)
            {
                biteSplashed = true;
                Sfx.Play(Sound.Splash, BobWorld, 0.75f, 1.6f);
                Vfx.Ring(BobWorld + Vector3.up * 0.02f, 0.3f, new Color(0.75f, 0.85f, 0.95f, 0.7f), 0.45f);
                Vfx.Embers(BobWorld, 6, new Color(0.7f, 0.82f, 0.95f), 1.6f, 0.03f, 0.4f);
            }
        }

        private const float RopeTop = 2.15f;

        private static float Nibble(float t) => t >= 0f && t <= 0.25f ? Mathf.Sin(t / 0.25f * Mathf.PI) : 0f;

        private void TickReel()
        {
            if (reelKind < 0) return;
            var me = NetworkPlayer.Local;
            if (me == null || Vector3.Distance(me.transform.position, transform.position) > Range + 2.5f) { FinishReel(false); return; }
            bool held = Binds.Held(Bind.Use) && !GameHud.MenuOpen;
            if (waitRelease) { if (!held) waitRelease = false; held = false; }
            var c = Catches[reelKind];
            if (Time.time >= nextSurge)
            {
                nextSurge = Time.time + Random.Range(0.45f, 1.1f) * (1.2f - c.Fight * 0.5f);
                pull = Random.Range(0.25f, 0.6f) + c.Fight * 0.6f;
                Sfx.Play(Sound.Splash, BobWorld, 0.25f + c.Fight * 0.3f, Random.Range(0.8f, 1.2f));
            }
            pull = Mathf.MoveTowards(pull, 0f, Time.deltaTime * 0.9f);
            tension += ((held ? 0.55f : -0.5f) + pull * (held ? 0.9f : 0.35f)) * Time.deltaTime;
            tension = Mathf.Clamp01(tension);
            bool safe = tension >= SafeLow && tension <= SafeHigh;
            if (held && safe) reelProgress += Time.deltaTime / ReelSeconds(reelKind);
            slack = tension < 0.08f ? slack + Time.deltaTime : 0f;
            if (reelProgress >= 1f) FinishReel(true);
            else if (tension >= 1f) { Sfx.Play(Sound.Chain, BobWorld, 0.6f, 1.6f); FinishReel(false); }
            else if (slack > 1.2f || Time.time - reelStart > ReelLimit - 1f) FinishReel(false);
        }

        private void FinishReel(bool landed)
        {
            reelKind = -1;
            var me = NetworkPlayer.Local;
            if (me != null) ReelRpc(me.NetworkObject, landed);
        }

        private void OnGUI()
        {
            if (reelKind < 0 || NetworkPlayer.Local == null) return;
            useGUILayout = false;
            UiSkin.Apply();
            float w = UiScale.W, h = UiScale.H;
            const float bw = 260f, bh = 12f;
            float x = w / 2f - bw / 2f, y = h / 2f + 54f;
            UiSkin.Rect(new Rect(x - 2f, y - 2f, bw + 4f, bh + 4f), new Color(0f, 0f, 0f, 0.65f));
            UiSkin.Rect(new Rect(x + bw * SafeLow, y, bw * (SafeHigh - SafeLow), bh), new Color(0.3f, 0.7f, 0.35f, 0.55f));
            UiSkin.Rect(new Rect(x + bw * Mathf.Clamp01(tension) - 2f, y - 3f, 4f, bh + 6f), tension > SafeHigh ? new Color(1f, 0.4f, 0.3f) : new Color(1f, 0.95f, 0.85f));
            UiSkin.Rect(new Rect(x, y + bh + 6f, bw, 5f), new Color(0f, 0f, 0f, 0.65f));
            UiSkin.Rect(new Rect(x, y + bh + 6f, bw * Mathf.Clamp01(reelProgress), 5f), new Color(0.75f, 0.88f, 1f));
            GUI.Label(new Rect(x - 80f, y + bh + 14f, bw + 160f, 18f), "Hold F to reel. Ease off before the line snaps.",
                UiSkin.Derive(UiSkin.Small, new Color(0.9f, 0.92f, 0.95f), align: TextAnchor.MiddleCenter, wrap: false, slot: 461));
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            rope = MeshKit.Part(transform, "FishLine", MeshKit.Box(new Vector3(0.015f, 1.3f, 0.015f)), Mat.Cloth, new Vector3(0.3f, 1.5f, 0f)).transform;
            ArtLibrary.Tint(rope.GetComponent<Renderer>(), new Color(0.75f, 0.7f, 0.6f));
            bob = MeshKit.Pivot(transform, "Float", new Vector3(0.3f, 0.86f, 0f));
            var f = MeshKit.Part(bob, "FloatBall", MeshKit.Ball(0.05f, 6, 4), Mat.Cloth, Vector3.zero);
            ArtLibrary.Tint(f.GetComponent<Renderer>(), new Color(0.8f, 0.15f, 0.12f));
            var cap = MeshKit.Part(bob, "FloatCap", MeshKit.Ball(0.03f, 6, 4), Mat.Cloth, Vector3.up * 0.04f);
            ArtLibrary.Tint(cap.GetComponent<Renderer>(), new Color(0.92f, 0.9f, 0.84f));
            rope.gameObject.SetActive(false);
            bob.gameObject.SetActive(false);
        }
    }
}
