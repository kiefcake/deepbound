using System.Collections;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class SideShrine
    {
        public const float WinchSeconds = 5f, WinchTurns = 3f, DeckBeam = 4.6f, DeckHalf = 1.35f, WeightX = 2.2f;

        public readonly NetworkVariable<float> Wound = new NetworkVariable<float>();

        private static readonly Color ScryWater = new Color(0.45f, 0.82f, 0.92f), ScryDark = new Color(0.05f, 0.08f, 0.1f), WardGlow = new Color(0.6f, 0.9f, 0.95f);

        private Transform drum, deckPlate, weight, weightRope, ropeHang, basin;
        private SideShrine partner;
        private float partnerSearch, crankTurn, deckShake, agitateUntil;
        private bool basinSeen;
        private float ropeSwingAt = -100f;

        public float CrankFraction => Spent.Value ? 1f : Mathf.Clamp01(Wound.Value + (ChannelStart.Value >= 0 ? (float)((Pendulum.Clock - ChannelStart.Value) / WinchSeconds) : 0f));

        public bool Cranking => ChannelStart.Value >= 0;

        private string TeamPrompt(PlayerProgress who)
        {
            switch (Type.Value)
            {
                case Kind.Winch: return Cranking ? null : "Crank the lift winch  (" + Mathf.CeilToInt((1f - CrankFraction) * WinchSeconds) + " s; everyone on the deck rides down)";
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
            ChannelStart.Value = Pendulum.Clock;
            RoomFxRpc(9, who.name);
            director?.ServerLiftBegin(Group.Value);
            while (CrankFraction < 1f)
            {
                yield return null;
                if (who == null || !health.IsAlive || health.LastHurtTime > hurt || Vector3.Distance(who.transform.position, transform.position) > Range + 0.5f)
                {
                    Wound.Value = CrankFraction;
                    ChannelStart.Value = -1.0;
                    RoomFxRpc(10, "");
                    yield break;
                }
            }
            Wound.Value = 1f;
            ChannelStart.Value = -1.0;
            if (director != null && director.ServerLiftDescend(Group.Value, who.GetComponent<Player.PlayerLife>()))
            {
                Spent.Value = true;
                RoomFxRpc(11, who.name);
            }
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
                    Sfx.Play(Sound.Block, at, 0.5f, 1.6f);
                    break;
                case 11:
                    Sfx.Play(Sound.Slam, at, 0.8f, 0.5f);
                    UI.GameHud.Feed(who + " lowers the deck", new Color(0.9f, 0.85f, 0.7f));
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
            deckShake = Mathf.MoveTowards(deckShake, crank != null && crank.Cranking ? 1f : 0f, Time.deltaTime * 2f);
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
                    var frame = MeshKit.Pivot(vis, "WinchFrame", Vector3.zero);
                    PropKit.Block(frame, "Base", new Vector3(1.6f, 0.14f, 0.9f), Mat.StoneWall, new Color(0.58f, 0.56f, 0.54f), new Vector3(0f, 0.07f, 0f), default, 0.03f);
                    foreach (float s in new[] { -0.6f, 0.6f })
                    {
                        PropKit.Block(frame, "Post", new Vector3(0.26f, 1.36f, 0.36f), Mat.Wood, PropKit.Oak, new Vector3(s, 0.82f, 0f), default, 0.025f);
                        foreach (float z in new[] { -1f, 1f })
                            PropKit.Block(frame, "Brace", new Vector3(0.1f, 0.6f, 0.1f), Mat.Wood, PropKit.Oak * 0.9f, new Vector3(s, 0.4f, z * 0.3f), new Vector3(z * 35f, 0f, 0f), 0.015f);
                        PropKit.Put(frame, "Bearing", ItemKit.Tube(0.1f, 0.1f, 0.3f, 10), Mat.Steel, PropKit.DarkIron, new Vector3(s - 0.15f, 1.2f, 0f), new Vector3(0f, 0f, -90f));
                        PropKit.Strap(frame, "PostIron", new Vector3(s, 1.48f, 0.185f), new Vector3(s, 0.95f, 0.185f), Vector3.forward, 0.08f, 0.008f, PropKit.Iron, 2);
                    }
                    PropKit.Put(frame, "Pawl", PropKit.Bevel(new Vector3(0.04f, 0.3f, 0.05f), 0.008f), Mat.Steel, PropKit.Iron, new Vector3(-0.78f, 1.5f, 0.1f), new Vector3(0f, 0f, 20f));
                    MeshKit.MergeParts(frame);
                    drum = MeshKit.Pivot(vis, "Drum", new Vector3(0f, 1.2f, 0f));
                    for (int k = 0; k < 10; k++)
                    {
                        float a = k * 36f;
                        PropKit.Put(drum, "Stave", PropKit.Bevel(new Vector3(1.0f, 0.16f, 0.05f), 0.01f), Mat.Wood, PropKit.Oak * (k % 2 == 0 ? 1f : 0.88f), Quaternion.Euler(a, 0f, 0f) * new Vector3(0f, 0f, 0.24f), new Vector3(a, 0f, 0f));
                    }
                    var hemp = new Color(0.55f, 0.46f, 0.32f);
                    for (int k = 0; k < 7; k++)
                        PropKit.Put(drum, "Coil", ItemKit.Torus(0.29f, 0.03f, 18, 5), Mat.Cloth, hemp * (k % 2 == 0 ? 1f : 0.9f), new Vector3(-0.27f + k * 0.065f, 0f, 0f), new Vector3(0f, 0f, 90f));
                    foreach (float x in new[] { -0.5f, 0.5f }) PropKit.Put(drum, "Hoop", ItemKit.Torus(0.27f, 0.02f, 18, 5), Mat.Steel, PropKit.DarkIron, new Vector3(x, 0f, 0f), new Vector3(0f, 0f, 90f));
                    PropKit.Put(drum, "Gear", ItemKit.Tube(0.4f, 0.4f, 0.06f, 12), Mat.Steel, PropKit.Iron, new Vector3(-0.63f, 0f, 0f), new Vector3(0f, 0f, 90f));
                    for (int k = 0; k < 16; k++)
                    {
                        float a = k * 22.5f;
                        PropKit.Put(drum, "Tooth", PropKit.Bevel(new Vector3(0.06f, 0.08f, 0.06f), 0.01f), Mat.Steel, PropKit.Iron, new Vector3(-0.66f, 0f, 0f) + Quaternion.Euler(a, 0f, 0f) * new Vector3(0f, 0.43f, 0f), new Vector3(a, 0f, 0f));
                    }
                    PropKit.Put(drum, "Axle", ItemKit.Tube(0.05f, 0.05f, 1.7f, 8), Mat.Steel, PropKit.DarkIron, new Vector3(-0.85f, 0f, 0f), new Vector3(0f, 0f, -90f));
                    PropKit.Block(drum, "Arm", new Vector3(0.08f, 0.8f, 0.06f), Mat.Steel, PropKit.Iron, new Vector3(0.82f, 0.4f, 0f), default, 0.015f);
                    PropKit.Put(drum, "Handle", ItemKit.Lathe("winchHandle", new[] { new Vector2(0f, 0f), new Vector2(0.04f, 0f), new Vector2(0.05f, 0.08f), new Vector2(0.05f, 0.28f), new Vector2(0.04f, 0.36f), new Vector2(0f, 0.36f) }, 8), Mat.Wood, PropKit.DarkOak, new Vector3(0.84f, 0.8f, 0f), new Vector3(0f, 0f, -90f));
                    MeshKit.MergeParts(drum);
                    glow = AddLight(new Color(1f, 0.75f, 0.45f), 4f, 1.8f);
                    break;
                }
                case Kind.LiftDeck:
                {
                    deckPlate = MeshKit.Pivot(vis, "Deck", new Vector3(0f, 0.07f, 0f));
                    float deck = DeckHalf * 2f + 0.3f;
                    PropKit.Put(deckPlate, "Bed", MeshKit.Box(new Vector3(deck - 0.04f, 0.08f, deck - 0.04f)), Mat.Dark, PropKit.Soot, Vector3.down * 0.01f);
                    PropKit.Planks(deckPlate, "Plate", Vector3.up * 0.04f, new Vector2(deck, deck), 0.05f, Mathf.Clamp(Mathf.RoundToInt(deck / 0.26f), 4, 10), false, Quaternion.Euler(-90f, 0f, 0f), PropKit.Oak, 17);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        PropKit.Strap(deckPlate, "Band", new Vector3(-deck / 2f - 0.02f, 0.07f, s * 0.6f), new Vector3(deck / 2f + 0.02f, 0.07f, s * 0.6f), Vector3.up, 0.16f, 0.012f, PropKit.DarkIron, 5);
                        PropKit.Skull(deckPlate, "Skull", new Vector3(s * DeckHalf, 0.16f, DeckHalf + 0.1f), new Vector3(0f, 0f, 0f), 0.1f, new Color(0.8f, 0.74f, 0.62f));
                    }
                    foreach (float sx in new[] { -1f, 1f })
                        foreach (float sz in new[] { -1f, 1f })
                        {
                            PropKit.Block(deckPlate, "Corner", new Vector3(0.2f, 0.02f, 0.2f), Mat.Steel, PropKit.DarkIron, new Vector3(sx * DeckHalf, 0.075f, sz * DeckHalf), default, 0.005f);
                            PropKit.Put(deckPlate, "Eye", ItemKit.Torus(0.05f, 0.014f, 10, 4), Mat.Steel, PropKit.Iron, new Vector3(sx * DeckHalf, 0.1f, sz * DeckHalf), new Vector3(90f, 0f, 0f));
                        }
                    foreach (float sx in new[] { -1f, 1f })
                        foreach (float sz in new[] { -1f, 1f })
                            PropKit.Links(deckPlate, "Chain", new Vector3(sx * DeckHalf, 0.1f, sz * DeckHalf), new Vector3(sx * DeckHalf, DeckBeam - 0.04f, sz * DeckHalf), 0.07f, PropKit.Iron);
                    MeshKit.MergeParts(deckPlate);
                    weight = MeshKit.Pivot(vis, "Weight", new Vector3(WeightX, 0.5f, 0f));
                    PropKit.Block(weight, "Block", new Vector3(0.7f, 0.8f, 0.7f), Mat.StoneWall, new Color(0.55f, 0.53f, 0.5f), new Vector3(0f, 0.4f, 0f), default, 0.05f);
                    foreach (float y in new[] { 0.25f, 0.6f })
                        PropKit.Block(weight, "Lashing", new Vector3(0.74f, 0.06f, 0.74f), Mat.Steel, PropKit.DarkIron, new Vector3(0f, y, 0f), default, 0.01f);
                    PropKit.Put(weight, "Eye", ItemKit.Torus(0.08f, 0.02f, 12, 5), Mat.Steel, PropKit.DarkIron, new Vector3(0f, 0.86f, 0f), new Vector3(90f, 0f, 0f));
                    MeshKit.MergeParts(weight);
                    weightRope = MeshKit.Part(weight, "Rope", MeshKit.Cylinder(0.03f, 0.03f, 1f, 5), Mat.Steel, new Vector3(0f, 2.9f, 0f), Vector3.zero, new Vector3(1f, 3.3f, 1f)).transform;
                    break;
                }
                case Kind.WardRope:
                {
                    var post = MeshKit.Pivot(vis, "WardPost", Vector3.zero);
                    PropKit.Block(post, "Foot", new Vector3(0.44f, 0.12f, 0.44f), Mat.StoneWall, new Color(0.58f, 0.56f, 0.54f), new Vector3(0f, 0.06f, 0f), default, 0.02f);
                    PropKit.Block(post, "Post", new Vector3(0.18f, 2.3f, 0.18f), Mat.Wood, PropKit.DarkOak, new Vector3(0f, 1.27f, 0f), default, 0.02f);
                    PropKit.Block(post, "Arm", new Vector3(0.1f, 0.1f, 0.68f), Mat.Wood, PropKit.DarkOak, new Vector3(0f, 2.3f, 0.3f), default, 0.015f);
                    PropKit.Block(post, "Strut", new Vector3(0.07f, 0.42f, 0.07f), Mat.Wood, PropKit.DarkOak * 0.9f, new Vector3(0f, 2.12f, 0.14f), new Vector3(45f, 0f, 0f), 0.01f);
                    PropKit.Put(post, "Finial", ItemKit.Orb(0.07f, 12, 8), Mat.Gold, PropKit.Brass, new Vector3(0f, 2.48f, 0f));
                    PropKit.Put(post, "Hook", ItemKit.Torus(0.04f, 0.01f, 10, 4), Mat.Steel, PropKit.Iron, new Vector3(0f, 2.24f, 0.55f), new Vector3(0f, 90f, 90f));
                    for (int k = 0; k < 3; k++)
                        PropKit.Put(post, "Ward", PropKit.Extrude("wardCharm", new[] { new Vector2(0f, 0.08f), new Vector2(0.05f, 0f), new Vector2(0f, -0.08f), new Vector2(-0.05f, 0f) }, 0.015f), Mat.Bone, new Color(0.82f, 0.76f, 0.62f), new Vector3(0f, 1.3f + k * 0.28f, 0.1f), new Vector3(0f, 90f, 0f));
                    MeshKit.MergeParts(post);
                    ropeHang = MeshKit.Pivot(vis, "RopeHang", new Vector3(0f, 2.3f, 0.55f));
                    var hemp = new Color(0.6f, 0.5f, 0.34f);
                    for (int k = 0; k < 2; k++)
                        PropKit.Put(ropeHang, "Rope", ItemKit.Tube(0.022f, 0.022f, 1.66f, 5), Mat.Cloth, hemp * (k == 0 ? 1f : 0.85f), new Vector3(k == 0 ? -0.015f : 0.015f, -1.66f, 0f), new Vector3(0f, k * 40f, 0f));
                    for (int k = 0; k < 6; k++)
                        PropKit.Put(ropeHang, "Wrap", ItemKit.Torus(0.035f, 0.01f, 10, 4), Mat.Cloth, hemp * 0.8f, new Vector3(0f, -0.25f - k * 0.26f, 0f));
                    ItemKit.Tassel(ropeHang, "Tassel", new Vector3(0f, -1.66f, 0f), 0.22f, WardGlow * 0.6f + Color.gray * 0.3f, PropKit.Brass);
                    MeshKit.MergeParts(ropeHang);
                    glow = AddLight(WardGlow, 4f, 1.6f);
                    break;
                }
                case Kind.ScryBasin:
                {
                    var font = MeshKit.Pivot(vis, "Font", Vector3.zero);
                    var stone = new Color(0.5f, 0.52f, 0.56f);
                    PropKit.Put(font, "Rim", ItemKit.Lathe("scryFont", new[] { new Vector2(0f, 0f), new Vector2(1.05f, 0f), new Vector2(1.08f, 0.06f), new Vector2(1.0f, 0.12f), new Vector2(1.0f, 0.62f), new Vector2(1.12f, 0.7f), new Vector2(1.25f, 0.78f), new Vector2(1.25f, 0.86f), new Vector2(1.0f, 0.88f), new Vector2(0.98f, 0.7f), new Vector2(0f, 0.68f) }, 14),
                        Mat.StoneWall, stone, Vector3.zero);
                    for (int i = 0; i < 14; i++)
                    {
                        var q = Quaternion.Euler(0f, i * (360f / 14f), 0f);
                        PropKit.Put(font, "Panel", PropKit.Bevel(new Vector3(0.36f, 0.4f, 0.03f), 0.008f), Mat.StoneWall, stone * 0.8f, q * new Vector3(0f, 0.38f, 1.0f), q.eulerAngles);
                    }
                    PropKit.Put(font, "Inlay", ItemKit.Torus(1.12f, 0.02f, 48, 4), Mat.Gold, new Color(0.55f, 0.65f, 0.8f), Vector3.up * 0.87f);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 90f + 45f;
                        var q = Quaternion.Euler(0f, a, 0f);
                        PropKit.Put(font, "Fang", ItemKit.Thorn(0.07f, 0.55f), Mat.Bone, new Color(0.84f, 0.8f, 0.68f), q * new Vector3(0f, 0.86f, 1.2f), (q * Quaternion.Euler(12f, 0f, 0f)).eulerAngles);
                        PropKit.Put(font, "FangRoot", ItemKit.Tube(0.09f, 0.08f, 0.05f, 8), Mat.Bone, new Color(0.7f, 0.66f, 0.56f), q * new Vector3(0f, 0.85f, 1.2f));
                    }
                    MeshKit.MergeParts(font);
                    var surface = MeshKit.Part(vis, "Water", PropKit.Puddle(1.0f, 8, 0.02f, 28), Mat.Glow, new Vector3(0f, 0.7f, 0f));
                    ArtLibrary.SetGlow(surface.GetComponent<Renderer>(), Spent.Value ? ScryDark : ScryWater * 0.6f);
                    basin = surface.transform;
                    basinSeen = Spent.Value;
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
