using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Loot;
using Deepbound.Progression;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using Deepbound.UI;

namespace Deepbound.Player
{
    public partial class PlayerPings : NetworkBehaviour
    {
        public enum Kind : byte { Spot, Enemy, Loot, Danger, OnMyWay, Help, Look }

        private static readonly Kind[] Wheel = { Kind.Danger, Kind.OnMyWay, Kind.Help, Kind.Look };
        public static string WheelName(Kind k) => k == Kind.Danger ? "DANGER" : k == Kind.OnMyWay ? "ON MY WAY" : k == Kind.Help ? "NEED HELP" : k == Kind.Look ? "LOOK" : "";
        public static Color KindColor(Kind k) => k == Kind.Danger ? new Color(1f, 0.25f, 0.2f) : k == Kind.OnMyWay ? new Color(0.35f, 0.7f, 1f)
            : k == Kind.Help ? new Color(1f, 0.6f, 0.15f) : k == Kind.Look ? new Color(1f, 0.88f, 0.4f) : Color.white;

        private const float HoldForWheel = 0.22f;
        private bool debugHold;
        private float heldSince = -1f;
        private Vector2 wheelAim;
        private bool wheelOpen;
        public static bool WheelOpenLocal { get; private set; }

        public struct Ping
        {
            public Vector3 Position;
            public Transform Follow;
            public Kind Kind;
            public string Label;
            public Color Color;
            public float Until;
            public GameObject Marker;
        }

        private const float Lifetime = 6f, Range = 80f, Cooldown = 0.4f;

        public static readonly Dictionary<ulong, Ping> Active = new Dictionary<ulong, Ping>();

        private float nextPing;
        private NetworkPlayer player;

        private void Awake() => player = GetComponent<NetworkPlayer>();

        public override void OnNetworkDespawn() => Clear(NetworkObjectId);

        private void Update()
        {
            TickMarkers();
            if (!IsOwner || debugHold) return;
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;

            bool blocked = UI.GameHud.MenuOpen || UI.ChatBox.Typing;
            bool pressed = !blocked && mouse != null && mouse.middleButton.wasPressedThisFrame;
            bool held = mouse != null && mouse.middleButton.isPressed;
            var motor = GetComponent<FirstPersonMotor>();
            var life = GetComponent<PlayerLife>();

            if (life != null && life.Downed.Value)
            {
                CloseWheel();
                if (pressed && Time.time >= nextPing) { nextPing = Time.time + Cooldown; PingRpc(transform.position, NetworkObjectId, Kind.Help, ""); }
                return;
            }
            if (!motor.ActionsReady) { CloseWheel(); heldSince = -1f; return; }

            if (pressed) { heldSince = Time.time; wheelAim = Vector2.zero; }
            if (heldSince >= 0f && held)
            {
                if (!wheelOpen && Time.time - heldSince >= HoldForWheel) { wheelOpen = true; WheelOpenLocal = true; FirstPersonMotor.LookHeld = true; }
                if (wheelOpen && mouse != null) wheelAim = Vector2.ClampMagnitude(wheelAim + mouse.delta.ReadValue(), 120f);
                return;
            }
            if (heldSince < 0f) return;

            bool fromWheel = wheelOpen;
            var choice = WheelChoice();
            heldSince = -1f;
            CloseWheel();
            if (Time.time < nextPing) return;
            if (fromWheel)
            {
                if (choice == Kind.Spot) return;
                nextPing = Time.time + Cooldown;
                if (choice == Kind.Help) { PingRpc(transform.position, NetworkObjectId, Kind.Help, ""); return; }
                PingRpc(AimPoint(), 0, choice, "");
                return;
            }
            nextPing = Time.time + Cooldown;

            var origin = player.AimOrigin;
            var dir = player.AimForward;
            ulong targetId = 0;
            var kind = Kind.Spot;
            Vector3 point = origin + dir * Range;
            string label = "";

            float best = 4f;
            foreach (var h in Health.All)
            {
                if (h == null || h.Team != Team.Enemies || !h.IsAlive) continue;
                var to = h.Center - origin;
                if (to.magnitude > Range) continue;
                float angle = Vector3.Angle(dir, to);
                if (angle < best && CombatQuery.ClearLine(origin, h)) { best = angle; targetId = h.NetworkObjectId; kind = Kind.Enemy; point = h.Center; label = Health.NameOf(h.NetworkObjectId); }
            }
            if (kind == Kind.Spot)
            {
                best = 5f;
                foreach (var drop in LootDrop.All)
                {
                    if (drop == null) continue;
                    var to = drop.transform.position + Vector3.up * 0.4f - origin;
                    if (to.magnitude > 30f) continue;
                    float angle = Vector3.Angle(dir, to);
                    if (angle < best) { best = angle; kind = Kind.Loot; point = drop.transform.position; label = drop.Kind.Value == LootKind.Relic ? Relics.Name(drop.RelicId) : LootInfo.Name(drop.Kind.Value); targetId = drop.NetworkObjectId; }
                }
            }
            if (kind == Kind.Spot)
            {
                best = 6f;
                var me = GetComponent<PlayerProgress>();
                foreach (var it in Interactable.All)
                {
                    if (it == null || !it.isActiveAndEnabled) continue;
                    var to = it.transform.position + Vector3.up * 0.5f - origin;
                    if (to.magnitude > 30f) continue;
                    float angle = Vector3.Angle(dir, to);
                    if (angle >= best) continue;
                    string what = ObjectLabel(it, me);
                    if (what == null) continue;
                    best = angle; kind = Kind.Loot; point = it.transform.position; label = what; targetId = it.NetworkObjectId;
                }
            }
            if (kind == Kind.Spot && Physics.Raycast(origin, dir, out var hit, Range, ~0, QueryTriggerInteraction.Ignore)) point = hit.point;

            PingRpc(point, targetId, kind, label);
        }

        public void DebugShowWheel(bool on, Vector2 aim)
        {
            wheelOpen = on;
            WheelOpenLocal = on;
            wheelAim = aim;
            debugHold = on;
        }

        private void CloseWheel()
        {
            if (!wheelOpen) return;
            wheelOpen = false;
            WheelOpenLocal = false;
            FirstPersonMotor.LookHeld = false;
        }

        private Kind WheelChoice()
        {
            if (wheelAim.magnitude < 30f) return Kind.Spot;
            float ang = Mathf.Atan2(wheelAim.x, wheelAim.y) * Mathf.Rad2Deg;
            int slice = Mathf.RoundToInt(((ang + 360f) % 360f) / 90f) % 4;
            return Wheel[slice];
        }

        private Vector3 AimPoint()
        {
            var origin = player.AimOrigin;
            var dir = player.AimForward;
            return player.AimRay(Range, out var hit) ? hit.point : origin + dir * 20f;
        }

        public void PingKind(Kind kind, Vector3 point)
        {
            if (IsOwner) PingRpc(point, kind == Kind.Help ? NetworkObjectId : 0, kind, "");
        }

                private void OnGUI()
        {
            Deepbound.UI.UiTimer.Begin();
            OnGUIBody();
            Deepbound.UI.UiTimer.Mark("PingWheel");
        }

        private void OnGUIBody()
        {
            useGUILayout = false;
            if (!IsOwner || !wheelOpen) return;
            float w = UI.UiScale.W, h = UI.UiScale.H;
            var c = new Vector2(w / 2f, h / 2f);
            var choice = WheelChoice();
            UI.UiSkin.Apply();
            GUI.depth = -15;
            UI.UiSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.3f));
            for (int i = 0; i < Wheel.Length; i++)
            {
                var k = Wheel[i];
                float a = i * 90f * Mathf.Deg2Rad;
                var pos = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 110f;
                bool on = k == choice;
                var col = KindColor(k);
                UI.UiSkin.Rect(new Rect(pos.x - 70, pos.y - 20, 140, 40), new Color(0f, 0f, 0f, on ? 0.9f : 0.75f));
                if (on) UI.UiSkin.Rect(new Rect(pos.x - 70, pos.y + 18, 140, 3), col);
                GUI.Label(new Rect(pos.x - 70, pos.y - 20, 140, 40), WheelName(k),
                    UiSkin.Derive(UI.UiSkin.Body, on ? col : new Color(col.r * 0.8f + 0.15f, col.g * 0.8f + 0.15f, col.b * 0.8f + 0.15f, 0.85f), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
            }

            var dot = c + new Vector2(wheelAim.x, -wheelAim.y) * 0.7f;
            UI.UiSkin.Rect(new Rect(dot.x - 4, dot.y - 4, 8, 8), Color.white);
        }

        public void PingSpot(Vector3 point)
        {
            if (IsOwner) PingRpc(point, 0, Kind.Spot, "");
        }

        public const int MaxLabel = 48;

        private static string ObjectLabel(Interactable it, PlayerProgress me)
        {
            if (it is GearDrop gear) return gear.Item.Value.IsEmpty ? null : Gear.Name(gear.Item.Value);
            if (it is Triptych triptych) return triptych.Open ? "Relics" : null;
            string prompt = me != null ? it.Prompt(me) : null;
            if (string.IsNullOrEmpty(prompt)) return null;
            int cut = prompt.IndexOf("  ", System.StringComparison.Ordinal);
            if (cut > 0) prompt = prompt.Substring(0, cut);
            return prompt.Length > MaxLabel ? prompt.Substring(0, MaxLabel) : prompt;
        }

        [Rpc(SendTo.Server)]
        private void PingRpc(Vector3 point, ulong targetId, Kind kind, string label) => PingFxRpc(point, targetId, kind, label);

        [Rpc(SendTo.ClientsAndHost)]
        private void PingFxRpc(Vector3 point, ulong targetId, Kind kind, string label)
        {
            Clear(NetworkObjectId);
            Transform follow = null;
            if (targetId != 0 && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetId, out var obj)) follow = obj.transform;

            bool semantic = kind >= Kind.Danger;
            var color = semantic ? KindColor(kind) : player.SlotColor;
            var marker = BuildMarker(point, color, kind);
            Active[NetworkObjectId] = new Ping
            {
                Position = point, Follow = follow, Kind = kind, Color = color, Until = Time.time + Lifetime, Marker = marker,
                Label = kind == Kind.Enemy ? (string.IsNullOrEmpty(label) ? "ENEMY" : label.ToUpperInvariant()) : kind == Kind.Loot ? label : semantic ? WheelName(kind) + "  (" + name + ")" : "HERE",
            };

            if (kind == Kind.Danger) Sfx.Play2D(Sound.Bash, 0.7f);
            else if (kind == Kind.Help) Sfx.Play2D(Sound.WarCry, 0.45f);
            else Sfx.Play(kind == Kind.Enemy ? Sound.Bash : Sound.Purchase, point, 0.6f, kind == Kind.Enemy ? 1.8f : kind == Kind.OnMyWay ? 1.1f : 1.4f);
            string what = kind == Kind.Enemy ? " marked " + (string.IsNullOrEmpty(label) ? "an enemy" : label) : kind == Kind.Loot ? " pinged " + label : kind == Kind.Danger ? ": Danger here!"
                : kind == Kind.OnMyWay ? ": On my way." : kind == Kind.Help ? ": I need help!" : kind == Kind.Look ? ": Look here." : " pinged a spot";
            UI.GameHud.Feed(name + what, color);
            UI.ChatBox.Add("Ping", color, name + what);
        }

        private static void Clear(ulong id)
        {
            if (Active.TryGetValue(id, out var old) && old.Marker != null) Object.Destroy(old.Marker);
            Active.Remove(id);
        }

        private void TickMarkers()
        {
            if (!Active.TryGetValue(NetworkObjectId, out var p)) return;
            if (Time.time > p.Until || ((p.Kind == Kind.Enemy || p.Kind == Kind.Loot || p.Kind == Kind.Help) && p.Follow == null))
            {
                Clear(NetworkObjectId);
                return;
            }
            if (p.Follow != null)
            {
                p.Position = p.Follow.position;
                if (p.Marker != null) p.Marker.transform.position = p.Position;
                Active[NetworkObjectId] = p;
            }
        }

        private static GameObject BuildMarker(Vector3 at, Color color, Kind kind)
        {
            var root = new GameObject("Ping");
            root.transform.position = at;
            float height = kind == Kind.Enemy ? 3.5f : kind == Kind.Danger ? 7f : kind == Kind.Help ? 4f : 5f;
            var beam = MeshKit.Part(root.transform, "Beam", MeshKit.Cylinder(kind == Kind.Danger ? 0.07f : 0.04f, 0.01f, height, 6), Mat.Glow, Vector3.zero);
            ArtLibrary.SetGlow(beam.GetComponent<Renderer>(), color * 2f);
            var ring = MeshKit.Part(root.transform, "Ring", MeshKit.Lathe("pingRing", new[]
            {
                new Vector2(0.5f, 0f), new Vector2(0.58f, 0.02f), new Vector2(0.5f, 0.04f),
            }, 20, false), Mat.Glow, Vector3.up * 0.03f);
            ArtLibrary.SetGlow(ring.GetComponent<Renderer>(), color * 1.8f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.Destroy(root, Lifetime + 0.5f);
            return root;
        }
    }
}
