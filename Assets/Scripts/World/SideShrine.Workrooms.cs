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
                    MeshKit.Part(vis, "Post", MeshKit.Box(new Vector3(0.4f, 1.3f, 0.4f)), Mat.StoneWall, new Vector3(0f, 0.65f, 0f));
                    MeshKit.Part(vis, "Housing", MeshKit.Cylinder(0.3f, 0.3f, 0.5f, 10), Mat.Steel, new Vector3(0f, 1.35f, -0.1f), new Vector3(90f, 0f, 0f));
                    wheel = MeshKit.Pivot(vis, "Wheel", new Vector3(0f, 1.35f, 0.22f));
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30f * Mathf.Deg2Rad;
                        MeshKit.Part(wheel, "Rim", MeshKit.Box(new Vector3(0.28f, 0.1f, 0.1f)), Mat.Steel, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.5f, new Vector3(0f, 0f, i * 30f + 90f));
                    }
                    for (int i = 0; i < 4; i++)
                        MeshKit.Part(wheel, "Spoke", MeshKit.Box(new Vector3(1f, 0.08f, 0.08f)), Mat.Steel, Vector3.zero, new Vector3(0f, 0f, i * 45f));
                    MeshKit.Part(wheel, "Hub", MeshKit.Cylinder(0.12f, 0.12f, 0.16f, 8), Mat.Gold, Vector3.zero, new Vector3(90f, 0f, 0f));
                    glow = AddLight(new Color(0.5f, 0.8f, 1f), 4f, 1.6f);
                    break;
                }
                case Kind.Vat:
                {
                    var c = VatColor(Choice.Value);
                    MeshKit.Part(vis, "Vat", MeshKit.Cylinder(0.62f, 0.7f, 1.1f, 12), Mat.Dark, new Vector3(0f, 0.55f, 0f));
                    MeshKit.Part(vis, "Hoop", MeshKit.Cylinder(0.72f, 0.72f, 0.08f, 12), Mat.Steel, new Vector3(0f, 0.3f, 0f));
                    MeshKit.Part(vis, "Lip", MeshKit.Cylinder(0.74f, 0.74f, 0.08f, 12), Mat.Steel, new Vector3(0f, 1.1f, 0f));
                    foreach (float s in new[] { -1f, 1f })
                        MeshKit.Part(vis, "Leg", MeshKit.Box(new Vector3(0.1f, 0.25f, 0.1f)), Mat.Steel, new Vector3(s * 0.5f, 0.1f, s * 0.4f));
                    var brew = MeshKit.Part(vis, "Brew", MeshKit.Cylinder(0.56f, 0.56f, 0.04f, 12), Mat.Glow, new Vector3(0f, 0.98f, 0f));
                    ArtLibrary.SetGlow(brew.GetComponent<Renderer>(), c * 0.9f);
                    liquid = brew.transform;
                    glow = AddLight(c, 5f, 1.4f);
                    break;
                }
                case Kind.Lever:
                {
                    MeshKit.Part(vis, "Plate", MeshKit.Box(new Vector3(0.5f, 1.0f, 0.12f)), Mat.Steel, new Vector3(0f, 1.2f, -0.05f));
                    MeshKit.Part(vis, "Post", MeshKit.Box(new Vector3(0.3f, 0.8f, 0.3f)), Mat.StoneWall, new Vector3(0f, 0.4f, 0f));
                    handle = MeshKit.Pivot(vis, "Handle", new Vector3(0f, 1.2f, 0.06f));
                    MeshKit.Part(handle, "Rod", MeshKit.Box(new Vector3(0.07f, 0.8f, 0.07f)), Mat.Steel, new Vector3(0f, 0.35f, 0f));
                    MeshKit.Part(handle, "Knob", MeshKit.Ball(0.1f, 6, 4), Mat.Gold, new Vector3(0f, 0.78f, 0f));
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
