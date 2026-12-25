using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Core;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class SideShrine
    {
        public const float RollSeconds = 2.2f, CartRadius = 1.5f, CartRise = 1.6f, BloodShare = 0.25f, BloodGain = 1.5f, CartHit = 160f, CartTierHit = 50f, CartShove = 8f;
        public const int PoolLevels = 6;

        public readonly NetworkVariable<double> RollStart = new NetworkVariable<double>(-1.0);
        public readonly NetworkVariable<Vector3> RollEnd = new NetworkVariable<Vector3>();

        private static readonly List<Health> cartHits = new List<Health>();

        private Transform cart, pool;
        private Health rollWatch;

        public string RollReport { get; private set; } = "not rolled";

        public static Vector3 RollAt(Vector3 from, Vector3 to, float k) => Vector3.Lerp(from, to, k * k);

        public static float BloodAmount(StatType s) => StatDraught.Amount(s) * BloodGain;

        private static float BloodCost(PlayerProgress who) => who.TryGetComponent<Health>(out var h) ? h.Max.Value * BloodShare : 0f;

        private string RoomPrompt(PlayerProgress who)
        {
            switch (Type.Value)
            {
                case Kind.Bloodwell:
                {
                    if (HasUsed(who)) return "The well has had your blood";
                    var stat = (StatType)Choice.Value;
                    return "Give " + Mathf.RoundToInt(BloodCost(who)) + " health to the well  (+" + Mathf.RoundToInt(BloodAmount(stat)) + " " + stat + " for the run)";
                }
                case Kind.Pillory: return "Unlock the stocks  (the prisoner pays you; the others break loose)";
                case Kind.OreCart: return RollStart.Value >= 0 ? null : "Push the ore cart";
            }
            return WorkroomPrompt(who);
        }

        private void ServerRoomUse(PlayerProgress who)
        {
            switch (Type.Value)
            {
                case Kind.Bloodwell:
                {
                    if (HasUsed(who) || !who.TryGetComponent<Health>(out var h)) return;
                    float cost = BloodCost(who);
                    if (h.Current.Value <= cost + 5f) { RefuseRpc(who.OwnerClientId, "You are too weak to pay"); return; }
                    var stat = (StatType)Choice.Value;
                    Used.Value |= Bit(who);
                    Coins.Value = (byte)Mathf.Min(PoolLevels, Coins.Value + 1);
                    h.Unavoidable().ServerDamage(cost, transform.position);
                    who.ServerAddBonus(stat, BloodAmount(stat));
                    RoomFxRpc(0, who.name);
                    break;
                }
                case Kind.Pillory:
                    Spent.Value = true;
                    DungeonDirector.Instance?.ServerFreePrisoner(Group.Value);
                    RoomFxRpc(1, who.name);
                    break;
                case Kind.OreCart:
                    if (RollStart.Value >= 0) return;
                    RollStart.Value = Pendulum.Clock;
                    RoomFxRpc(2, who.name);
                    StartCoroutine(ServerRoll());
                    break;
                default:
                    ServerWorkroomUse(who);
                    break;
            }
        }

        public void ServerDebugWatchRoll(Health target)
        {
            rollWatch = target;
            RollReport = "not rolled";
        }

        public static float CartReach(Health h) => CartRadius + h.BodyRadius * 0.6f;

        public static float FlatToTrack(Vector3 p, Vector3 a, Vector3 b, out Vector3 nearest)
        {
            var ab = b - a;
            ab.y = 0f;
            var ap = p - a;
            ap.y = 0f;
            float len = ab.sqrMagnitude;
            float t = len > 1e-6f ? Mathf.Clamp01(Vector3.Dot(ap, ab) / len) : 0f;
            nearest = Vector3.Lerp(a, b, t);
            var d = p - nearest;
            d.y = 0f;
            return d.magnitude;
        }

        private static bool OnTrack(Health h, Vector3 a, Vector3 b)
        {
            float flat = FlatToTrack(h.transform.position, a, b, out var nearest);
            float rise = h.transform.position.y - nearest.y;
            return rise > -CartRise && rise < CartRise && flat <= CartReach(h);
        }

        private IEnumerator ServerRoll()
        {
            var from = transform.position;
            var to = RollEnd.Value;
            var push = (to - from).normalized * CartShove;
            var struck = new HashSet<Health>();
            float t0 = Time.time;
            float tier = DungeonDirector.Layout != null ? DungeonDirector.Tier(DungeonDirector.Layout.Depth) : 0f;
            float hit = DungeonDirector.TrapHurt(CartHit + CartTierHit * tier);
            var watch = rollWatch;
            var watchFrom = watch != null ? watch.transform.position : Vector3.zero;
            float closest = float.MaxValue, closestRise = 0f;
            var closestCart = from;
            var last = from;
            bool done = false;
            while (!done)
            {
                float k = Mathf.Clamp01((Time.time - t0) / RollSeconds);
                done = k >= 1f;
                var at = RollAt(from, to, k);
                cartHits.Clear();
                foreach (var h in Health.All)
                    if (h != null && h.IsAlive && CombatQuery.Matches(h, Team.Enemies) && !struck.Contains(h) && OnTrack(h, last, at)) cartHits.Add(h);
                if (watch != null && watch.IsAlive)
                {
                    float flat = FlatToTrack(watch.transform.position, last, at, out var near);
                    if (flat < closest) { closest = flat; closestCart = near; closestRise = watch.transform.position.y - near.y; }
                }
                foreach (var h in cartHits)
                {
                    struck.Add(h);
                    h.ServerDamage(hit, at);
                    if (h.TryGetComponent<ICrowdControl>(out var cc)) cc.ServerKnockback(push);
                }
                last = at;
                if (!done) yield return null;
            }
            if (watch != null)
            {
                RollReport = "closest " + (closest < float.MaxValue ? closest.ToString("F2") : "-") + " m of reach " + CartReach(watch).ToString("F2") + " m at cart " + closestCart.ToString("F1") + ", rise " + closestRise.ToString("F2")
                    + " (limit " + CartRise + "), foe moved " + Vector3.Distance(watch.transform.position, watchFrom).ToString("F2") + " m, struck " + struck.Contains(watch) + ", alive " + watch.IsAlive;
                rollWatch = null;
            }
            var d = DungeonDirector.Instance;
            if (d == null) yield break;
            for (int i = 0; i < 2; i++) d.ServerDropLoot(to + Quaternion.Euler(0f, i * 180f, 0f) * Vector3.forward * 0.8f, Loot.LootKind.Gold, 14 + 6 * Tier);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RoomFxRpc(byte what, string who)
        {
            var at = transform.position + Vector3.up * 1f;
            switch (what)
            {
                case 0:
                    Sfx.Play(Sound.Hurt, at, 0.8f, 0.6f);
                    Sfx.Play(Sound.Whisper, at, 0.9f, 0.5f);
                    Vfx.Embers(at, 22, new Color(0.9f, 0.05f, 0.05f), 3f, 0.05f, 0.9f);
                    Vfx.Flash(at, new Color(0.9f, 0.1f, 0.1f), 3f, 7f, 0.5f);
                    UI.GameHud.Feed(who + " feeds the well", new Color(0.95f, 0.3f, 0.3f));
                    break;
                case 1:
                    Sfx.Play(Sound.Chain, at, 1f, 0.8f);
                    Sfx.Play(Sound.Creak, at, 1f, 0.7f);
                    UI.GameHud.Feed(who + " unlocks the stocks", new Color(0.95f, 0.8f, 0.5f));
                    break;
                case 2:
                    Sfx.Play(Sound.Creak, at, 1f, 0.6f);
                    Sfx.Play(Sound.Slam, at, 0.8f, 0.5f);
                    UI.GameHud.Feed(who + " sends the ore cart down the track", new Color(0.85f, 0.75f, 0.6f));
                    break;
                default:
                    WorkroomFx(what, who);
                    break;
            }
        }

        private void RoomUpdate()
        {
            if (pool != null) pool.localPosition = Vector3.Lerp(pool.localPosition, new Vector3(0f, 0.5f + 0.03f * Coins.Value, 0f), Time.deltaTime * 3f);
            if (cart != null && RollStart.Value >= 0)
            {
                float k = Mathf.Clamp01((float)((Pendulum.Clock - RollStart.Value) / RollSeconds));
                cart.position = RollAt(transform.position, RollEnd.Value, k);
            }
            WorkroomUpdate();
        }

        private void BuildRoomVisual()
        {
            switch (Type.Value)
            {
                case Kind.Bloodwell:
                {
                    var well = MeshKit.Pivot(vis, "Well", Vector3.zero);
                    var stone = new Color(0.55f, 0.52f, 0.5f);
                    var rng = new System.Random(5);
                    for (int row = 0; row < 3; row++)
                        for (int k = 0; k < 10; k++)
                        {
                            float a = (k + (row % 2) * 0.5f) * 36f;
                            var q = Quaternion.Euler(0f, a, 0f);
                            PropKit.Block(well, "Ashlar", new Vector3(0.6f, 0.22f, 0.26f), Mat.StoneWall, stone * (0.82f + (float)rng.NextDouble() * 0.22f), q * new Vector3(0f, 0.12f + row * 0.23f, 0.89f), q.eulerAngles, 0.03f);
                        }
                    PropKit.Put(well, "Core", ItemKit.Tube(0.9f, 0.9f, 0.68f, 12), Mat.Dark, new Color(0.12f, 0.05f, 0.05f), Vector3.zero);
                    for (int k = 0; k < 12; k++)
                    {
                        var q = Quaternion.Euler(0f, k * 30f + 15f, 0f);
                        PropKit.Put(well, "Lip", PropKit.Arc(0.88f, 1.14f, -15.5f, 15.5f, 0.1f, 3), Mat.StoneWall, stone * (k % 2 == 0 ? 0.95f : 0.85f), Vector3.up * 0.75f, (q * Quaternion.Euler(0f, 0f, 90f)).eulerAngles);
                    }
                    PropKit.Put(well, "Stain", ItemKit.Torus(0.9f, 0.025f, 40, 4), Mat.Cloth, new Color(0.3f, 0.02f, 0.03f), Vector3.up * 0.69f);
                    for (int k = 0; k < 5; k++)
                    {
                        var q = Quaternion.Euler(0f, k * 72f + 10f, 0f);
                        PropKit.Put(well, "Drip", PropKit.Bevel(new Vector3(0.05f, 0.3f + k * 0.04f, 0.02f), 0.01f), Mat.Cloth, new Color(0.32f, 0.02f, 0.03f), q * new Vector3(0f, 0.6f - k * 0.02f, 1.025f), q.eulerAngles);
                    }
                    foreach (float s in new[] { -1f, 1f })
                    {
                        PropKit.Put(well, "Spike", ItemKit.Thorn(0.04f, 0.5f), Mat.Steel, PropKit.DarkIron, new Vector3(s * 1.02f, 0.78f, 0f), new Vector3(0f, 0f, -s * 12f));
                        PropKit.Skull(well, "Skull", new Vector3(s * 1.02f, 1.1f, 0f), new Vector3(0f, s * 90f, 0f), 0.08f, new Color(0.8f, 0.74f, 0.62f));
                    }
                    MeshKit.MergeParts(well);
                    var surface = MeshKit.Part(vis, "Pool", PropKit.Puddle(0.88f, 2, 0.02f, 28), Mat.Glow, new Vector3(0f, 0.5f, 0f));
                    ArtLibrary.SetGlow(surface.GetComponent<Renderer>(), new Color(0.7f, 0.04f, 0.05f) * 0.9f);
                    pool = surface.transform;
                    glow = AddLight(new Color(1f, 0.2f, 0.15f), 6f, 1.3f);
                    break;
                }
                case Kind.Pillory:
                {
                    var post = MeshKit.Pivot(vis, "PilloryArt", Vector3.zero);
                    PropKit.Block(post, "Foot", new Vector3(0.5f, 0.1f, 0.5f), Mat.StoneWall, new Color(0.55f, 0.52f, 0.5f), new Vector3(0f, 0.05f, 0f), default, 0.02f);
                    PropKit.Block(post, "Post", new Vector3(0.2f, 1.62f, 0.2f), Mat.Wood, PropKit.Oak, new Vector3(0f, 0.91f, 0f), default, 0.025f);
                    PropKit.Block(post, "Arm", new Vector3(0.74f, 0.12f, 0.12f), Mat.Wood, PropKit.DarkOak, new Vector3(0.3f, 1.62f, 0f), default, 0.02f);
                    PropKit.Block(post, "Strut", new Vector3(0.08f, 0.46f, 0.08f), Mat.Wood, PropKit.Oak * 0.9f, new Vector3(0.16f, 1.42f, 0f), new Vector3(0f, 0f, 45f), 0.012f);
                    PropKit.Strap(post, "Iron", new Vector3(0f, 1.66f, 0.065f), new Vector3(0.62f, 1.66f, 0.065f), Vector3.forward, 0.06f, 0.006f, PropKit.Iron, 3);
                    PropKit.Put(post, "Staple", ItemKit.Torus(0.04f, 0.012f, 10, 4, 180f), Mat.Steel, PropKit.Iron, new Vector3(0.6f, 1.56f, 0f), new Vector3(0f, 90f, 180f));
                    PropKit.Links(post, "Chain", new Vector3(0.6f, 1.55f, 0f), new Vector3(0.6f, 1.46f, 0f), 0.04f, PropKit.Iron);
                    PropKit.Put(post, "Ring", ItemKit.Torus(0.09f, 0.016f, 16, 5), Mat.Steel, PropKit.Iron * 1.2f, new Vector3(0.6f, 1.36f, 0f), new Vector3(90f, 0f, 0f));
                    PropKit.Put(post, "Key", ItemKit.Tube(0.018f, 0.018f, 0.36f, 6), Mat.Gold, PropKit.Brass, new Vector3(0.6f, 0.92f, 0f));
                    PropKit.Put(post, "KeyBow", ItemKit.Torus(0.045f, 0.012f, 12, 5), Mat.Gold, PropKit.Brass, new Vector3(0.6f, 1.3f, 0f), new Vector3(90f, 0f, 0f));
                    PropKit.Block(post, "KeyBit", new Vector3(0.1f, 0.05f, 0.02f), Mat.Gold, PropKit.Brass, new Vector3(0.64f, 0.97f, 0f), default, 0.005f);
                    PropKit.Block(post, "KeyWard", new Vector3(0.03f, 0.03f, 0.022f), Mat.Gold, PropKit.Brass, new Vector3(0.68f, 0.94f, 0f), default, 0.004f);
                    MeshKit.MergeParts(post);
                    glow = AddLight(new Color(1f, 0.7f, 0.4f), 4f, 1.8f);
                    break;
                }
                case Kind.OreCart:
                {
                    cart = MeshKit.Pivot(vis, "Cart", Vector3.zero);
                    var tub = new Vector3(1.0f, 0.5f, 1.6f);
                    PropKit.Block(cart, "Bed", new Vector3(1.0f, 0.12f, 1.6f), Mat.Wood, PropKit.DarkOak, new Vector3(0f, 0.5f, 0f), default, 0.015f);
                    PropKit.PlankWalls(cart, new Vector3(0f, 0.75f, 0f), new Vector3(tub.x + 0.1f, tub.y, tub.z), 3, PropKit.Oak, 31, 0.04f);
                    PropKit.CornerGuards(cart, new Vector3(0f, 0.75f, 0f), new Vector3(tub.x + 0.1f, tub.y, tub.z), 0.09f, PropKit.DarkIron, 2, false);
                    foreach (float y in new[] { 0.53f, 0.98f })
                        PropKit.Block(cart, "Band", new Vector3(1.16f, 0.05f, 1.66f), Mat.Steel, PropKit.DarkIron, new Vector3(0f, y, 0f), default, 0.01f);
                    foreach (float z in new[] { -0.55f, 0.55f })
                    {
                        PropKit.Put(cart, "Axle", ItemKit.Tube(0.03f, 0.03f, 1.22f, 6), Mat.Steel, PropKit.DarkIron, new Vector3(-0.61f, 0.24f, z), new Vector3(0f, 0f, -90f));
                        foreach (float x in new[] { -0.57f, 0.57f })
                        {
                            PropKit.Put(cart, "Wheel", ItemKit.Torus(0.21f, 0.035f, 18, 5), Mat.Steel, PropKit.Iron, new Vector3(x, 0.24f, z), new Vector3(0f, 0f, 90f), new Vector3(1f, 1.6f, 1f));
                            PropKit.Put(cart, "Flange", ItemKit.Tube(0.25f, 0.25f, 0.02f, 12), Mat.Steel, PropKit.DarkIron, new Vector3(x - Mathf.Sign(x) * 0.04f, 0.24f, z), new Vector3(0f, 0f, 90f));
                            PropKit.Put(cart, "Hub", ItemKit.Tube(0.06f, 0.06f, 0.1f, 8), Mat.Steel, PropKit.Iron * 1.2f, new Vector3(x + Mathf.Sign(x) * 0.05f, 0.24f, z), new Vector3(0f, 0f, 90f));
                            for (int k = 0; k < 3; k++)
                                PropKit.Put(cart, "Spoke", PropKit.Bevel(new Vector3(0.03f, 0.4f, 0.03f), 0.006f), Mat.Steel, PropKit.Iron, new Vector3(x, 0.24f, z), new Vector3(k * 60f, 0f, 0f));
                        }
                    }
                    foreach (float s in new[] { -1f, 1f })
                        PropKit.Put(cart, "Hitch", ItemKit.Torus(0.06f, 0.014f, 12, 5), Mat.Steel, PropKit.DarkIron, new Vector3(0f, 0.6f, s * 0.86f), new Vector3(0f, 0f, 90f));
                    var rng = new System.Random(11);
                    for (int i = 0; i < 9; i++)
                        PropKit.Put(cart, "Ore", PropKit.Rock(rng.Next(12), 0.3f), Mat.Rubble, new Color(0.5f, 0.46f, 0.42f), new Vector3(((float)rng.NextDouble() - 0.5f) * 0.7f, 0.92f + (float)rng.NextDouble() * 0.08f, ((float)rng.NextDouble() - 0.5f) * 1.25f),
                            new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * (0.3f + (float)rng.NextDouble() * 0.16f));
                    MeshKit.MergeParts(cart);
                    for (int i = 0; i < 4; i++)
                    {
                        var ore = MeshKit.Part(cart, "Vein", ItemKit.Gem(0.06f + (float)rng.NextDouble() * 0.03f, 0.18f, 5), Mat.Glow, new Vector3(((float)rng.NextDouble() - 0.5f) * 0.6f, 1.06f, ((float)rng.NextDouble() - 0.5f) * 1.1f), new Vector3((float)rng.NextDouble() * 40f - 20f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 40f - 20f));
                        ArtLibrary.SetGlow(ore.GetComponent<Renderer>(), new Color(1f, 0.7f, 0.2f) * 0.6f);
                    }
                    glow = AddLight(new Color(1f, 0.7f, 0.35f), 4f, 1.5f);
                    break;
                }
                default:
                    BuildWorkroomVisual();
                    break;
            }
        }
    }
}
