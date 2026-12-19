using System.Collections;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Progression;
using UnityEngine;

namespace Deepbound.World
{
    public partial class SideShrine
    {
        public const float WinchSeconds = 5f, WinchTurns = 3f, DeckBeam = 4.6f, DeckHalf = 1.35f, WeightX = 2.2f;

        private static readonly Color ScryWater = new Color(0.45f, 0.82f, 0.92f), ScryDark = new Color(0.05f, 0.08f, 0.1f), WardGlow = new Color(0.6f, 0.9f, 0.95f);

        private Transform drum, deckPlate, weight, weightRope, ropeHang, basin;
        private SideShrine partner;
        private float partnerSearch, crankTurn, deckShake, agitateUntil;
        private bool basinSeen;
        private float ropeSwingAt = -100f;

        public float CrankFraction => Spent.Value ? 1f : ChannelStart.Value >= 0 ? Mathf.Clamp01((float)((Pendulum.Clock - ChannelStart.Value) / WinchSeconds)) : 0f;

        private string TeamPrompt(PlayerProgress who)
        {
            switch (Type.Value)
            {
                case Kind.Winch: return ChannelStart.Value >= 0 ? null : "Crank the lift winch  (" + Mathf.RoundToInt(WinchSeconds) + " seconds; riders wait on the deck)";
                case Kind.WardRope: return "Pull the warding rope  (stuns foes in the room; the doorways answer)";
                case Kind.ScryBasin: return "Look into the scrying pool  (charts the floor; something wakes)";
            }
            return VaultPrompt();
        }

        private void ServerTeamUse(PlayerProgress who, DungeonDirector director)
        {
            switch (Type.Value)
            {
                case Kind.Winch:
                    if (ChannelStart.Value < 0) StartCoroutine(ServerCrank(who, director));
                    break;
                case Kind.WardRope:
                    Spent.Value = true;
                    RoomFxRpc(13, who.name);
                    director?.ServerRingWard(Group.Value);
                    break;
                case Kind.ScryBasin:
                    Spent.Value = true;
                    RoomFxRpc(14, who.name);
                    director?.ServerScry(Group.Value, transform.position);
                    break;
                default:
                    ServerVaultUse(who);
                    break;
            }
        }

        private IEnumerator ServerCrank(PlayerProgress who, DungeonDirector director)
        {
            if (!who.TryGetComponent<Health>(out var health)) yield break;
            float hurt = health.LastHurtTime;
            float started = Time.time;
            ChannelStart.Value = Pendulum.Clock;
            RoomFxRpc(9, who.name);
            director?.ServerLiftBegin(Group.Value);
            while (Time.time - started < WinchSeconds)
            {
                yield return null;
                if (who == null || !health.IsAlive || health.LastHurtTime > hurt || Vector3.Distance(who.transform.position, transform.position) > Range + 0.5f)
                {
                    ChannelStart.Value = -1.0;
                    RoomFxRpc(10, "");
                    yield break;
                }
            }
            ChannelStart.Value = -1.0;
            if (director != null && director.ServerLiftDescend(Group.Value))
            {
                Spent.Value = true;
                RoomFxRpc(11, who.name);
            }
            else RoomFxRpc(12, "");
        }

        private void TeamFx(byte what, string who, Vector3 at)
        {
            switch (what)
            {
                case 9:
                    Sfx.Play(Sound.Chain, at, 1f, 0.6f);
                    Sfx.Play(Sound.Creak, at, 0.9f, 0.5f);
                    break;
                case 10:
                    Sfx.Play(Sound.Rattle, at, 0.7f, 0.7f);
                    break;
                case 11:
                    Sfx.Play(Sound.Slam, at, 0.8f, 0.5f);
                    UI.GameHud.Feed(who + " lowers the deck", new Color(0.9f, 0.85f, 0.7f));
                    break;
                case 12:
                    Sfx.Play(Sound.Rattle, at, 0.6f, 0.6f);
                    break;
                case 13:
                    ropeSwingAt = Time.time;
                    Sfx.Play(Sound.Creak, at, 0.9f, 0.7f);
                    UI.GameHud.Feed(who + " pulls the warding rope", WardGlow);
                    break;
                case 14:
                    UI.GameHud.Feed(who + " looks into the pool", ScryWater);
                    break;
                default:
                    VaultFx(what, who, at);
                    break;
            }
        }

        private SideShrine Partner(Kind kind)
        {
            if (partner == null && Time.time >= partnerSearch)
            {
                partnerSearch = Time.time + 0.5f;
                foreach (var s in All)
                    if (s != null && s != this && s.Type.Value == kind && s.Group.Value == Group.Value) { partner = s; break; }
            }
            return partner;
        }

        private void TeamUpdate()
        {
            switch (Type.Value)
            {
                case Kind.Winch:
                    if (drum != null)
                    {
                        float target = CrankFraction * WinchTurns * 360f;
                        crankTurn = Mathf.MoveTowards(crankTurn, target, Time.deltaTime * (target > crankTurn ? 420f : 900f));
                        drum.localRotation = Quaternion.Euler(crankTurn, 0f, 0f);
                    }
                    break;
                case Kind.LiftDeck:
                    UpdateDeck();
                    break;
                case Kind.WardRope:
                    if (ropeHang != null)
                    {
                        float t = Time.time - ropeSwingAt;
                        ropeHang.localRotation = Quaternion.Euler(Mathf.Sin(t * 5f) * 18f * Mathf.Exp(-t * 0.6f), 0f, 0f);
                    }
                    break;
                case Kind.ScryBasin:
                    UpdateBasin();
                    break;
                default:
                    VaultUpdate();
                    break;
            }
        }

        private void UpdateDeck()
        {
            if (deckPlate == null) return;
            var crank = Partner(Kind.Winch);
            float frac = Spent.Value ? 1f : crank != null ? crank.CrankFraction : 0f;
            deckShake = Mathf.MoveTowards(deckShake, Spent.Value ? 0f : frac, Time.deltaTime * 2f);
            float sink = Spent.Value ? -0.9f : 0f;
            var shake = Random.insideUnitSphere * 0.012f * deckShake;
            deckPlate.localPosition = Vector3.Lerp(deckPlate.localPosition, new Vector3(shake.x, 0.07f + sink + shake.y, shake.z), Time.deltaTime * (Spent.Value ? 3f : 30f));
            if (weight == null) return;
            float y = Mathf.Lerp(weight.localPosition.y, Mathf.Lerp(0.5f, 2.6f, frac), Time.deltaTime * 4f);
            weight.localPosition = new Vector3(WeightX, y, 0f);
            float length = DeckBeam - (y + 0.8f);
            weightRope.localPosition = new Vector3(0f, 0.8f + length / 2f, 0f);
            weightRope.localScale = new Vector3(1f, length, 1f);
        }

        private void UpdateBasin()
        {
            if (basin == null) return;
            if (Spent.Value && !basinSeen)
            {
                basinSeen = true;
                agitateUntil = Time.time + 4f;
                ArtLibrary.SetGlow(basin.GetComponent<Renderer>(), ScryDark);
            }
            float wobble = Time.time < agitateUntil ? 0.08f : Spent.Value ? 0f : 0.015f;
            basin.localScale = new Vector3(1f + wobble * Mathf.Sin(Time.time * 9f), 1f, 1f + wobble * Mathf.Cos(Time.time * 7f));
        }

        private void BuildTeamVisual()
        {
            switch (Type.Value)
            {
                case Kind.Winch:
                {
                    foreach (float s in new[] { -0.6f, 0.6f })
                        MeshKit.Part(vis, "Post", MeshKit.Box(new Vector3(0.28f, 1.5f, 0.4f)), Mat.Wood, new Vector3(s, 0.75f, 0f));
                    MeshKit.Part(vis, "Base", MeshKit.Box(new Vector3(1.6f, 0.14f, 0.9f)), Mat.StoneWall, new Vector3(0f, 0.07f, 0f));
                    drum = MeshKit.Pivot(vis, "Drum", new Vector3(0f, 1.2f, 0f));
                    MeshKit.Part(drum, "Barrel", MeshKit.Cylinder(0.26f, 0.26f, 1.0f, 10), Mat.Wood, Vector3.zero, new Vector3(0f, 0f, 90f));
                    foreach (float x in new[] { -0.3f, 0f, 0.3f })
                        MeshKit.Part(drum, "Coil", MeshKit.Cylinder(0.3f, 0.3f, 0.07f, 10), Mat.Steel, new Vector3(x, 0f, 0f), new Vector3(0f, 0f, 90f));
                    MeshKit.Part(drum, "Gear", MeshKit.Cylinder(0.42f, 0.42f, 0.06f, 12), Mat.Bone, new Vector3(-0.66f, 0f, 0f), new Vector3(0f, 0f, 90f));
                    MeshKit.Part(drum, "Arm", MeshKit.Box(new Vector3(0.08f, 0.8f, 0.08f)), Mat.Steel, new Vector3(0.7f, 0.4f, 0f));
                    MeshKit.Part(drum, "Handle", MeshKit.Box(new Vector3(0.36f, 0.08f, 0.08f)), Mat.Wood, new Vector3(0.82f, 0.8f, 0f));
                    glow = AddLight(new Color(1f, 0.75f, 0.45f), 4f, 1.8f);
                    break;
                }
                case Kind.LiftDeck:
                {
                    deckPlate = MeshKit.Pivot(vis, "Deck", new Vector3(0f, 0.07f, 0f));
                    MeshKit.Part(deckPlate, "Plate", MeshKit.Box(new Vector3(DeckHalf * 2f + 0.3f, 0.12f, DeckHalf * 2f + 0.3f)), Mat.Wood, Vector3.zero);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        MeshKit.Part(deckPlate, "Band", MeshKit.Box(new Vector3(DeckHalf * 2f + 0.34f, 0.05f, 0.16f)), Mat.Steel, new Vector3(0f, 0.04f, s * 0.6f));
                        MeshKit.Part(deckPlate, "Skull", MeshKit.Ball(0.12f, 6, 4), Mat.Bone, new Vector3(s * DeckHalf, 0.12f, DeckHalf + 0.1f));
                    }
                    foreach (float sx in new[] { -1f, 1f })
                        foreach (float sz in new[] { -1f, 1f })
                            MeshKit.Part(deckPlate, "Chain", MeshKit.Cylinder(0.025f, 0.025f, DeckBeam - 0.1f, 5), Mat.Steel, new Vector3(sx * DeckHalf, (DeckBeam - 0.1f) / 2f + 0.06f, sz * DeckHalf));
                    weight = MeshKit.Pivot(vis, "Weight", new Vector3(WeightX, 0.5f, 0f));
                    MeshKit.Part(weight, "Block", MeshKit.Box(new Vector3(0.7f, 0.8f, 0.7f)), Mat.StoneWall, new Vector3(0f, 0.4f, 0f));
                    MeshKit.Part(weight, "Lashing", MeshKit.Box(new Vector3(0.74f, 0.08f, 0.74f)), Mat.Bone, new Vector3(0f, 0.5f, 0f));
                    weightRope = MeshKit.Part(weight, "Rope", MeshKit.Cylinder(0.03f, 0.03f, 1f, 5), Mat.Steel, new Vector3(0f, 2.9f, 0f), Vector3.zero, new Vector3(1f, 3.3f, 1f)).transform;
                    break;
                }
                case Kind.WardRope:
                {
                    MeshKit.Part(vis, "Post", MeshKit.Box(new Vector3(0.2f, 2.4f, 0.2f)), Mat.Wood, new Vector3(0f, 1.2f, 0f));
                    MeshKit.Part(vis, "Arm", MeshKit.Box(new Vector3(0.1f, 0.1f, 0.6f)), Mat.Wood, new Vector3(0f, 2.3f, 0.3f));
                    ropeHang = MeshKit.Pivot(vis, "RopeHang", new Vector3(0f, 2.3f, 0.55f));
                    MeshKit.Part(ropeHang, "Rope", MeshKit.Cylinder(0.04f, 0.04f, 1.7f, 6), Mat.Wood, new Vector3(0f, -0.85f, 0f));
                    MeshKit.Part(ropeHang, "Tassel", MeshKit.Ball(0.1f, 6, 4), Mat.Gold, new Vector3(0f, -1.75f, 0f));
                    glow = AddLight(WardGlow, 4f, 1.6f);
                    break;
                }
                case Kind.ScryBasin:
                {
                    MeshKit.Part(vis, "Rim", MeshKit.Cylinder(1.15f, 1.15f, 0.8f, 14), Mat.StoneWall, new Vector3(0f, 0.4f, 0f));
                    MeshKit.Part(vis, "Lip", MeshKit.Cylinder(1.25f, 1.25f, 0.1f, 14), Mat.Dark, new Vector3(0f, 0.82f, 0f));
                    var surface = MeshKit.Part(vis, "Water", MeshKit.Cylinder(0.98f, 0.98f, 0.04f, 14), Mat.Glow, new Vector3(0f, 0.7f, 0f));
                    ArtLibrary.SetGlow(surface.GetComponent<Renderer>(), Spent.Value ? ScryDark : ScryWater * 0.6f);
                    basin = surface.transform;
                    basinSeen = Spent.Value;
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                        MeshKit.Part(vis, "Fang", MeshKit.Box(new Vector3(0.12f, 0.5f, 0.12f)), Mat.Bone, new Vector3(Mathf.Cos(a), 0.95f, Mathf.Sin(a)) * 1.2f + Vector3.up * 0.1f, new Vector3(Mathf.Sin(a) * 12f, 0f, -Mathf.Cos(a) * 12f));
                    }
                    glow = AddLight(ScryWater, 6f, 1.3f);
                    break;
                }
                default:
                    BuildVaultVisual();
                    break;
            }
        }
    }
}
