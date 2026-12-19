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
        public const float RollSeconds = 2.2f, CartRadius = 1.5f, BloodShare = 0.25f, BloodGain = 1.5f, CartHit = 160f, CartTierHit = 50f, CartShove = 8f;
        public const int PoolLevels = 6;

        public readonly NetworkVariable<double> RollStart = new NetworkVariable<double>(-1.0);
        public readonly NetworkVariable<Vector3> RollEnd = new NetworkVariable<Vector3>();

        private Transform cart, pool;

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

        private IEnumerator ServerRoll()
        {
            var from = transform.position;
            var to = RollEnd.Value;
            var push = (to - from).normalized * CartShove;
            var struck = new HashSet<Health>();
            float t0 = Time.time;
            float tier = DungeonDirector.Layout != null ? DungeonDirector.Tier(DungeonDirector.Layout.Depth) : 0f;
            while (Time.time - t0 < RollSeconds)
            {
                var at = RollAt(from, to, (Time.time - t0) / RollSeconds);
                foreach (var h in CombatQuery.Circle(at + Vector3.up * 0.6f, CartRadius, Team.Enemies))
                {
                    if (!struck.Add(h)) continue;
                    h.ServerDamage(DungeonDirector.TrapHurt(CartHit + CartTierHit * tier), at);
                    if (h.TryGetComponent<ICrowdControl>(out var cc)) cc.ServerKnockback(push);
                }
                yield return null;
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
                    MeshKit.Part(vis, "Rim", MeshKit.Cylinder(1f, 1f, 0.7f, 14), Mat.StoneWall, new Vector3(0f, 0.35f, 0f));
                    MeshKit.Part(vis, "Lip", MeshKit.Cylinder(1.12f, 1.12f, 0.1f, 14), Mat.Dark, new Vector3(0f, 0.72f, 0f));
                    var surface = MeshKit.Part(vis, "Pool", MeshKit.Cylinder(0.88f, 0.88f, 0.04f, 14), Mat.Glow, new Vector3(0f, 0.5f, 0f));
                    ArtLibrary.SetGlow(surface.GetComponent<Renderer>(), new Color(0.7f, 0.04f, 0.05f) * 0.9f);
                    pool = surface.transform;
                    glow = AddLight(new Color(1f, 0.2f, 0.15f), 6f, 1.3f);
                    break;
                }
                case Kind.Pillory:
                    MeshKit.Part(vis, "Post", MeshKit.Box(new Vector3(0.22f, 1.7f, 0.22f)), Mat.Wood, new Vector3(0f, 0.85f, 0f));
                    MeshKit.Part(vis, "Arm", MeshKit.Box(new Vector3(0.7f, 0.12f, 0.12f)), Mat.Wood, new Vector3(0.3f, 1.55f, 0f));
                    MeshKit.Part(vis, "Ring", MeshKit.Ball(0.1f, 8, 6), Mat.Steel, new Vector3(0.6f, 1.4f, 0f));
                    MeshKit.Part(vis, "Key", MeshKit.Box(new Vector3(0.05f, 0.4f, 0.05f)), Mat.Steel, new Vector3(0.6f, 1.15f, 0f));
                    MeshKit.Part(vis, "KeyBit", MeshKit.Box(new Vector3(0.16f, 0.06f, 0.05f)), Mat.Steel, new Vector3(0.66f, 0.98f, 0f));
                    glow = AddLight(new Color(1f, 0.7f, 0.4f), 4f, 1.8f);
                    break;
                case Kind.OreCart:
                {
                    cart = MeshKit.Pivot(vis, "Cart", Vector3.zero);
                    MeshKit.Part(cart, "Bed", MeshKit.Box(new Vector3(1.0f, 0.12f, 1.6f)), Mat.Wood, new Vector3(0f, 0.5f, 0f));
                    foreach (float x in new[] { -0.5f, 0.5f })
                        MeshKit.Part(cart, "Side", MeshKit.Box(new Vector3(0.1f, 0.5f, 1.6f)), Mat.Wood, new Vector3(x, 0.75f, 0f));
                    foreach (float z in new[] { -0.8f, 0.8f })
                        MeshKit.Part(cart, "End", MeshKit.Box(new Vector3(1.1f, 0.5f, 0.1f)), Mat.Wood, new Vector3(0f, 0.75f, z));
                    MeshKit.Part(cart, "Band", MeshKit.Box(new Vector3(1.14f, 0.06f, 1.64f)), Mat.Steel, new Vector3(0f, 1.0f, 0f));
                    foreach (float x in new[] { -0.55f, 0.55f })
                        foreach (float z in new[] { -0.55f, 0.55f })
                            MeshKit.Part(cart, "Wheel", MeshKit.Cylinder(0.24f, 0.24f, 0.08f, 10), Mat.Steel, new Vector3(x, 0.24f, z), new Vector3(0f, 0f, 90f));
                    var rng = new System.Random(11);
                    for (int i = 0; i < 6; i++)
                    {
                        var ore = MeshKit.Part(cart, "Ore", MeshKit.Ball(0.18f + (float)rng.NextDouble() * 0.1f, 6, 4), i % 2 == 0 ? Mat.Rubble : Mat.Glow, new Vector3(((float)rng.NextDouble() - 0.5f) * 0.6f, 0.95f, ((float)rng.NextDouble() - 0.5f) * 1.1f));
                        if (i % 2 == 1) ArtLibrary.SetGlow(ore.GetComponent<Renderer>(), new Color(1f, 0.7f, 0.2f) * 0.6f);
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
