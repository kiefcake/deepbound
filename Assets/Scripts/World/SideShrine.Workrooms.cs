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
        public const float ValveSeconds = 3f, WheelTurns = 1.5f;

        private static readonly Color[] VatColors = { new Color(0.35f, 0.95f, 0.3f), new Color(0.72f, 0.3f, 1f) };
        private static readonly string[] VatNames = { "green", "violet" };

        public readonly NetworkVariable<double> ChannelStart = new NetworkVariable<double>(-1.0);
        public readonly NetworkVariable<Vector3> Anchor = new NetworkVariable<Vector3>();

        private Transform wheel, handle, liquid;
        private float wheelTurn, leverAngle, nextBubble;

        public static Color VatColor(int choice) => VatColors[Mathf.Abs(choice) % VatColors.Length];

        public float DrainFraction => Spent.Value ? 1f : ChannelStart.Value >= 0 ? Mathf.Clamp01((float)((Pendulum.Clock - ChannelStart.Value) / ValveSeconds)) : 0f;

        private string WorkroomPrompt(PlayerProgress who)
        {
            switch (Type.Value)
            {
                case Kind.Valve: return ChannelStart.Value >= 0 ? null : "Turn the floodgate wheel  (" + Mathf.RoundToInt(ValveSeconds) + " seconds; stay beside it)";
                case Kind.Vat: return (Coins.Value > 0 ? "Pour more of the " : "Pour the ") + VatNames[Mathf.Abs(Choice.Value) % VatNames.Length] + " vat into the bowl";
                case Kind.Lever: return "Pull the lever  (opens every pen)";
            }
            return TeamPrompt(who);
        }

        private void ServerWorkroomUse(PlayerProgress who)
        {
            var director = DungeonDirector.Instance;
            switch (Type.Value)
            {
                case Kind.Valve:
                    if (ChannelStart.Value < 0) StartCoroutine(ServerTurnValve(who));
                    break;
                case Kind.Vat:
                    ServerPour(who, director);
                    break;
                case Kind.Lever:
                    Spent.Value = true;
                    director?.ServerKennelOpen(Group.Value);
                    RoomFxRpc(8, who.name);
                    break;
                default:
                    ServerTeamUse(who, director);
                    break;
            }
        }

        private IEnumerator ServerTurnValve(PlayerProgress who)
        {
            if (!who.TryGetComponent<Health>(out var health)) yield break;
            float hurt = health.LastHurtTime;
            float started = Time.time;
            ChannelStart.Value = Pendulum.Clock;
            RoomFxRpc(3, who.name);
            while (Time.time - started < ValveSeconds)
            {
                yield return null;
                if (who == null || !health.IsAlive || health.LastHurtTime > hurt || Vector3.Distance(who.transform.position, transform.position) > Range + 0.5f)
                {
                    ChannelStart.Value = -1.0;
                    RoomFxRpc(4, "");
                    yield break;
                }
            }
            ChannelStart.Value = -1.0;
            Spent.Value = true;
            DungeonDirector.Instance?.ServerDrain(Group.Value, transform.position);
            RoomFxRpc(5, who.name);
        }

        private void ServerPour(PlayerProgress who, DungeonDirector director)
        {
            if (director == null) return;
            if (Coins.Value > 0)
            {
                director.ServerAlchemyBoil(Group.Value);
                return;
            }
            Coins.Value = 1;
            RoomFxRpc(6, who.name);
            foreach (var other in All)
                if (other != null && other != this && other.Type.Value == Kind.Vat && other.Group.Value == Group.Value && other.Coins.Value > 0)
                {
                    director.ServerAlchemyReward(Group.Value);
                    return;
                }
        }

        private void WorkroomFx(byte what, string who)
        {
            var at = transform.position + Vector3.up * 1.2f;
            switch (what)
            {
                case 3:
                    Sfx.Play(Sound.Chain, at, 1f, 0.6f);
                    Sfx.Play(Sound.Creak, at, 0.9f, 0.5f);
                    break;
                case 4:
                    Sfx.Play(Sound.Rattle, at, 0.7f, 0.7f);
                    break;
                case 5:
                    Sfx.Play(Sound.Slam, at, 1f, 0.5f);
                    Sfx.Play(Sound.Splash, at, 1f, 0.6f);
                    Vfx.Smoke(at, 4, 1.2f, 1.6f);
                    UI.GameHud.Feed(who + " opens the floodgate", new Color(0.55f, 0.8f, 0.95f));
                    break;
                case 6:
                {
                    var c = VatColor(Choice.Value);
                    Sfx.Play(Sound.Splash, at, 0.9f, 1.1f);
                    Sfx.Play(Sound.Drink, at, 0.6f, 0.7f);
                    Vfx.Embers(Anchor.Value + Vector3.up * 1f, 14, c, 3f, 0.05f, 0.8f);
                    UI.GameHud.Feed(who + " pours the " + VatNames[Mathf.Abs(Choice.Value) % VatNames.Length] + " vat", c);
                    break;
                }
                case 7:
                    Sfx.Play(Sound.Relic, at, 1f, 1.1f);
                    Vfx.Embers(Anchor.Value + Vector3.up * 1f, 24, new Color(1f, 0.9f, 0.5f), 4f, 0.05f, 1f);
                    UI.GameHud.Feed("The brews settle into something drinkable", new Color(1f, 0.9f, 0.5f));
                    break;
                case 8:
                    Sfx.Play(Sound.Chain, at, 1f, 0.7f);
                    Sfx.Play(Sound.Slam, at, 0.8f, 0.6f);
                    UI.GameHud.Feed(who + " throws the kennel lever", new Color(0.95f, 0.6f, 0.4f));
                    break;
                default:
                    TeamFx(what, who, at);
                    break;
            }
        }

        private void WorkroomUpdate()
        {
            switch (Type.Value)
            {
                case Kind.Valve:
                    if (wheel != null)
                    {
                        wheelTurn = Mathf.MoveTowards(wheelTurn, DrainFraction * WheelTurns * 360f, Time.deltaTime * (DrainFraction > wheelTurn / (WheelTurns * 360f) ? 400f : 900f));
                        wheel.localRotation = Quaternion.Euler(0f, 0f, wheelTurn);
                    }
                    break;
                case Kind.Lever:
                    if (handle != null)
                    {
                        leverAngle = Mathf.MoveTowards(leverAngle, Spent.Value ? -50f : 50f, Time.deltaTime * 220f);
                        handle.localRotation = Quaternion.Euler(leverAngle, 0f, 0f);
                    }
                    break;
                case Kind.Vat:
                    if (liquid != null)
                    {
                        liquid.localPosition = Vector3.Lerp(liquid.localPosition, new Vector3(0f, Coins.Value > 0 ? 0.78f : 0.98f, 0f), Time.deltaTime * 3f);
                        var cam = ViewCamera.Current;
                        if (Time.time >= nextBubble && cam != null && (cam.transform.position - transform.position).sqrMagnitude < 400f)
                        {
                            nextBubble = Time.time + Random.Range(0.5f, 1.1f);
                            Vfx.Embers(transform.TransformPoint(liquid.localPosition), 2, VatColor(Choice.Value), 1.3f, 0.03f, 0.6f);
                        }
                    }
                    break;
                default:
                    TeamUpdate();
                    break;
            }
        }

        private void BuildWorkroomVisual()
        {
            switch (Type.Value)
            {
                case Kind.Valve:
                {
                    var body = MeshKit.Pivot(vis, "ValveArt", Vector3.zero);
                    var stone = new Color(0.58f, 0.56f, 0.54f);
                    PropKit.Block(body, "Foot", new Vector3(0.56f, 0.12f, 0.56f), Mat.StoneWall, stone * 0.9f, new Vector3(0f, 0.06f, 0f), default, 0.02f);
                    PropKit.Block(body, "Post", new Vector3(0.4f, 1.1f, 0.4f), Mat.StoneWall, stone, new Vector3(0f, 0.67f, 0f), default, 0.03f);
                    PropKit.Block(body, "Cap", new Vector3(0.48f, 0.08f, 0.48f), Mat.StoneWall, stone * 1.05f, new Vector3(0f, 1.26f, 0f), default, 0.02f);
                    PropKit.Put(body, "Pipe", ItemKit.Tube(0.1f, 0.1f, 1.3f, 8), Mat.Steel, new Color(0.4f, 0.32f, 0.22f), new Vector3(0f, 0f, -0.28f));
                    foreach (float y in new[] { 0.3f, 0.9f }) PropKit.Put(body, "PipeFlange", ItemKit.Tube(0.14f, 0.14f, 0.05f, 8), Mat.Gold, PropKit.Brass * 0.8f, new Vector3(0f, y, -0.28f));
                    PropKit.Put(body, "Housing", ItemKit.Lathe("valveHousing", new[] { new Vector2(0f, -0.25f), new Vector2(0.3f, -0.25f), new Vector2(0.32f, -0.2f), new Vector2(0.26f, -0.15f), new Vector2(0.26f, 0.12f), new Vector2(0.3f, 0.16f), new Vector2(0.28f, 0.2f), new Vector2(0.12f, 0.24f), new Vector2(0f, 0.24f) }, 10),
                        Mat.Steel, new Color(0.36f, 0.34f, 0.32f), new Vector3(0f, 1.35f, -0.08f), new Vector3(90f, 0f, 0f));
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * 45f * Mathf.Deg2Rad;
                        PropKit.Put(body, "Bolt", ItemKit.Tube(0.025f, 0.025f, 0.03f, 6), Mat.Gold, PropKit.Brass, new Vector3(Mathf.Cos(a) * 0.27f, 1.35f + Mathf.Sin(a) * 0.27f, 0.08f), new Vector3(90f, 0f, 0f));
                    }
                    PropKit.Put(body, "Gauge", ItemKit.Tube(0.07f, 0.07f, 0.04f, 10), Mat.Gold, PropKit.Brass, new Vector3(0.24f, 1.32f, 0.21f), new Vector3(90f, 0f, 0f));
                    MeshKit.MergeParts(body);
                    wheel = MeshKit.Pivot(vis, "Wheel", new Vector3(0f, 1.35f, 0.22f));
                    PropKit.Put(wheel, "Rim", ItemKit.Torus(0.5f, 0.045f, 32, 6), Mat.Steel, new Color(0.55f, 0.12f, 0.1f), Vector3.zero, new Vector3(90f, 0f, 0f));
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30f * Mathf.Deg2Rad;
                        PropKit.Put(wheel, "Grip", ItemKit.Orb(0.055f, 8, 6), Mat.Steel, new Color(0.55f, 0.12f, 0.1f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.5f, Vector3.zero, new Vector3(1f, 1f, 1.1f));
                    }
                    for (int i = 0; i < 4; i++)
                        PropKit.Put(wheel, "Spoke", PropKit.Bevel(new Vector3(0.96f, 0.06f, 0.05f), 0.012f), Mat.Steel, new Color(0.5f, 0.11f, 0.09f), Vector3.zero, new Vector3(0f, 0f, i * 45f));
                    PropKit.Put(wheel, "Hub", ItemKit.Lathe("valveHub", new[] { new Vector2(0f, -0.08f), new Vector2(0.12f, -0.08f), new Vector2(0.13f, 0.02f), new Vector2(0.08f, 0.1f), new Vector2(0f, 0.11f) }, 10), Mat.Gold, PropKit.Brass, Vector3.zero, new Vector3(90f, 0f, 0f));
                    MeshKit.MergeParts(wheel);
                    glow = AddLight(new Color(0.5f, 0.8f, 1f), 4f, 1.6f);
                    break;
                }
                case Kind.Vat:
                {
                    var c = VatColor(Choice.Value);
                    var vat = MeshKit.Pivot(vis, "VatArt", Vector3.zero);
                    for (int k = 0; k < 16; k++)
                    {
                        var q = Quaternion.Euler(0f, k * 22.5f, 0f);
                        PropKit.Put(vat, "Stave", PropKit.Bevel(new Vector3(0.27f, 1.0f, 0.06f), 0.012f), Mat.Wood, PropKit.Oak * (k % 3 == 0 ? 0.85f : k % 3 == 1 ? 1f : 0.93f), q * new Vector3(0f, 0.68f, 0.66f), (q * Quaternion.Euler(-4f, 0f, 0f)).eulerAngles);
                    }
                    PropKit.Put(vat, "Core", ItemKit.Tube(0.62f, 0.58f, 1.06f, 12), Mat.Dark, new Color(0.1f, 0.08f, 0.07f), Vector3.up * 0.16f);
                    foreach (var (y, r) in new[] { (0.36f, 0.725f), (0.78f, 0.7f), (1.12f, 0.685f) })
                        PropKit.Put(vat, "Hoop", ItemKit.Torus(r, 0.03f, 32, 5), Mat.Steel, PropKit.DarkIron, Vector3.up * y, Vector3.zero, new Vector3(1f, 1.6f, 1f));
                    for (int k = 0; k < 4; k++)
                    {
                        var q = Quaternion.Euler(0f, k * 90f + 45f, 0f);
                        PropKit.Block(vat, "Leg", new Vector3(0.12f, 0.22f, 0.12f), Mat.Steel, PropKit.DarkIron, q * new Vector3(0f, 0.11f, 0.5f), q.eulerAngles, 0.02f);
                        PropKit.Bar(vat, "Brace", q * new Vector3(0f, 0.05f, 0.5f), new Vector3(0f, 0.12f, 0f), 0.04f, Mat.Steel, PropKit.DarkIron, 0f);
                    }
                    PropKit.Put(vat, "Tap", ItemKit.Tube(0.04f, 0.03f, 0.18f, 6), Mat.Gold, PropKit.Brass, new Vector3(0f, 0.36f, 0.7f), new Vector3(90f, 0f, 0f));
                    PropKit.Put(vat, "TapKey", PropKit.Bevel(new Vector3(0.12f, 0.025f, 0.025f), 0.006f), Mat.Gold, PropKit.Brass, new Vector3(0f, 0.41f, 0.82f));
                    PropKit.Bar(vat, "Paddle", new Vector3(0.3f, 0.6f, -0.1f), new Vector3(0.62f, 1.55f, -0.3f), 0.04f, Mat.Wood, PropKit.DarkOak, 0f);
                    MeshKit.MergeParts(vat);
                    var brew = MeshKit.Part(vis, "Brew", PropKit.Puddle(0.58f, 6, 0.025f, 24), Mat.Glow, new Vector3(0f, 0.98f, 0f));
                    ArtLibrary.SetGlow(brew.GetComponent<Renderer>(), c * 0.9f);
                    liquid = brew.transform;
                    glow = AddLight(c, 5f, 1.4f);
                    break;
                }
                case Kind.Lever:
                {
                    var mount = MeshKit.Pivot(vis, "LeverArt", Vector3.zero);
                    var stone = new Color(0.58f, 0.56f, 0.54f);
                    PropKit.Block(mount, "Post", new Vector3(0.34f, 0.8f, 0.34f), Mat.StoneWall, stone, new Vector3(0f, 0.4f, 0f), default, 0.03f);
                    PropKit.Moulding(mount, "PostCap", new Vector3(0f, 0.76f, 0.17f), Quaternion.identity, 0.36f, 0.04f, 0.05f, Mat.StoneWall, stone * 1.05f);
                    PropKit.Block(mount, "Plate", new Vector3(0.5f, 1.0f, 0.1f), Mat.Steel, PropKit.DarkIron, new Vector3(0f, 1.2f, -0.05f), default, 0.02f);
                    foreach (float x in new[] { -0.2f, 0.2f })
                        foreach (float y in new[] { 0.76f, 1.64f })
                            PropKit.RivetAt(mount, "Rivet", new Vector3(x, y, 0f), Vector3.forward, 0.02f, PropKit.Iron * 1.3f);
                    foreach (float x in new[] { -0.07f, 0.07f })
                        PropKit.Put(mount, "Cheek", PropKit.Arc(0.03f, 0.16f, -60f, 60f, 0.02f, 6), Mat.Steel, PropKit.Iron, new Vector3(x, 1.2f, 0.04f));
                    PropKit.Put(mount, "Notches", PropKit.Arc(0.24f, 0.28f, -55f, 55f, 0.1f, 8), Mat.Steel, PropKit.Iron * 1.2f, new Vector3(0f, 1.2f, 0.02f), new Vector3(0f, 0f, 0f));
                    MeshKit.MergeParts(mount);
                    handle = MeshKit.Pivot(vis, "Handle", new Vector3(0f, 1.2f, 0.06f));
                    PropKit.Put(handle, "Rod", PropKit.Bevel(new Vector3(0.06f, 0.72f, 0.06f), 0.012f), Mat.Steel, PropKit.Iron, new Vector3(0f, 0.36f, 0f));
                    PropKit.Put(handle, "Ferrule", ItemKit.Tube(0.045f, 0.045f, 0.06f, 8), Mat.Gold, PropKit.Brass, new Vector3(0f, 0.68f, 0f));
                    PropKit.Put(handle, "Knob", ItemKit.Lathe("sideLeverGrip", new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0f), new Vector2(0.07f, 0.05f), new Vector2(0.08f, 0.1f), new Vector2(0.06f, 0.15f), new Vector2(0f, 0.17f) }, 8), Mat.Wood, PropKit.DarkOak, new Vector3(0f, 0.72f, 0f));
                    MeshKit.MergeParts(handle);
                    glow = AddLight(new Color(1f, 0.55f, 0.3f), 4f, 1.6f);
                    break;
                }
                default:
                    BuildTeamVisual();
                    break;
            }
        }
    }
}
