using Deepbound.Art;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using Deepbound.UI;

namespace Deepbound.Player
{
    [DefaultExecutionOrder(10001)]
    public class Emotes : NetworkBehaviour
    {
        public const float Window = 2f, Reach = 3.5f, BuffSeconds = 20f;
        private const float HoldForWheel = 0.22f;

        public static readonly Emote[] Wheel = { Emote.Wave, Emote.Cheer, Emote.Salute, Emote.Bow, Emote.Laugh, Emote.Clap, Emote.Dance, Emote.Shrug, Emote.Point, Emote.Beckon, Emote.Kneel, Emote.Sit };
        public static string Name(Emote e) => e == Emote.Wave ? "WAVE / HIGH FIVE" : e.ToString().ToUpperInvariant();

        public static float Seconds(Emote e) => e == Emote.Sit || e == Emote.Kneel ? 600f : e == Emote.Dance ? 6f : e == Emote.Clap ? 2.6f : e == Emote.Shrug ? 1.5f : e == Emote.Bow ? 1.8f : e == Emote.Laugh ? 2.4f : 2.2f;
        private static string Line(Emote e) => e switch
        {
            Emote.Cheer => "cheers!", Emote.Bow => "bows", Emote.Laugh => "laughs", Emote.Dance => "dances",
            Emote.Point => "points", Emote.Beckon => "beckons", Emote.Sit => "sits down",
            Emote.Salute => "salutes", Emote.Kneel => "kneels", Emote.Shrug => "shrugs", Emote.Clap => "applauds", _ => "waves",
        };

        private static string OwnLine(Emote e) => e switch
        {
            Emote.Cheer => "cheer!", Emote.Bow => "bow", Emote.Laugh => "laugh", Emote.Dance => "dance",
            Emote.Point => "point", Emote.Beckon => "beckon", Emote.Sit => "sit down",
            Emote.Salute => "salute", Emote.Kneel => "kneel", Emote.Shrug => "shrug", Emote.Clap => "applaud", _ => "wave",
        };

        private float readyAt, lastRaisedAt = -10f, heldSince = -1f;
        private Vector2 wheelAim;
        private bool wheelOpen;
        public static bool WheelOpenLocal { get; private set; }
        private PlayerLife life;
        private NetworkPlayer player;

        public readonly NetworkVariable<double> BrothersUntil = new NetworkVariable<double>();

        public bool Brothers => NetworkManager != null && NetworkManager.IsListening && NetworkManager.ServerTime.Time < BrothersUntil.Value;

        public static bool LocalShowing { get; private set; }
        public const float ShowDistance = 2.8f, StartYaw = 148f, StartPitch = 8f, OrbitSpeed = 0.14f, PivotHeight = 1f, ShowFov = 50f;
        private float showK, orbitYaw = StartYaw, orbitPitch = StartPitch;
        private bool orbiting;

        private void LateUpdate()
        {
            if (!IsOwner) return;
            var rig = player != null ? player.Rig : null;
            bool on = rig != null && rig.Emoting && Teamwork.Watching == null && !UI.GameHud.Cinematic;
            if (on && showK <= 0f) { orbitYaw = StartYaw; orbitPitch = StartPitch; }
            LocalShowing = on || showK > 0.05f;
            showK = Mathf.MoveTowards(showK, on ? 1f : 0f, Time.deltaTime * (on ? 1.8f : 3f));
            bool orbit = on && !UI.GameHud.MenuOpen && !WheelOpenLocal;
            if (orbit != orbiting) { orbiting = orbit; FirstPersonMotor.OrbitLook = orbit; }
            if (showK <= 0f) return;
            var cam = ViewCamera.Current;
            if (cam == null) return;
            if (orbit && Mouse.current != null)
            {
                var d = Mouse.current.delta.ReadValue() * OrbitSpeed * UI.Settings.MouseSensitivity;
                orbitYaw += d.x;
                orbitPitch = Mathf.Clamp(orbitPitch - d.y, -15f, 55f);
            }
            var pivot = transform.position + Vector3.up * PivotHeight;
            var dir = Quaternion.Euler(orbitPitch, transform.eulerAngles.y + orbitYaw, 0f) * Vector3.back;
            float dist = ShowDistance;
            foreach (var hit in Physics.SphereCastAll(pivot, 0.22f, dir, ShowDistance, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(transform) && !hit.collider.isTrigger && hit.distance < dist) dist = Mathf.Max(0.8f, hit.distance - 0.2f);
            var pos = pivot + dir * dist;
            var look = Quaternion.LookRotation(pivot + Vector3.up * 0.1f - pos);
            float k = Mathf.SmoothStep(0f, 1f, showK);
            cam.transform.position = Vector3.Lerp(cam.transform.position, pos, k);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, look, k);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, ShowFov, k);
        }

        public override void OnNetworkDespawn()
        {
            if (orbiting) FirstPersonMotor.OrbitLook = false;
            base.OnNetworkDespawn();
        }

        private void Awake()
        {
            life = GetComponent<PlayerLife>();
            player = GetComponent<NetworkPlayer>();
        }

        private void Update()
        {
            if (!IsOwner) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (life.Downed.Value || UI.GameHud.MenuOpen) { CloseWheel(); heldSince = -1f; return; }
            if (UI.Binds.Down(UI.Bind.Emote)) { heldSince = Time.time; wheelAim = Vector2.zero; }
            if (heldSince < 0f) return;
            if (UI.Binds.Held(UI.Bind.Emote))
            {
                if (!wheelOpen && Time.time - heldSince >= HoldForWheel) { wheelOpen = true; WheelOpenLocal = true; FirstPersonMotor.LookHeld = true; }
                var mouse = Mouse.current;
                if (wheelOpen && mouse != null) wheelAim = Vector2.ClampMagnitude(wheelAim + mouse.delta.ReadValue(), 120f);
                return;
            }

            bool fromWheel = wheelOpen;
            var choice = WheelChoice();
            heldSince = -1f;
            CloseWheel();
            if (Time.time < readyAt) return;
            if (fromWheel && choice == Emote.None) return;
            readyAt = Time.time + 1.2f;
            if (!fromWheel || choice == Emote.Wave) RaiseRpc();
            else EmoteRpc(choice);
        }

        private void CloseWheel()
        {
            if (!wheelOpen) return;
            wheelOpen = false;
            WheelOpenLocal = false;
            FirstPersonMotor.LookHeld = false;
        }

        private Emote WheelChoice()
        {
            if (wheelAim.magnitude < 30f) return Emote.None;
            float ang = Mathf.Atan2(wheelAim.x, wheelAim.y) * Mathf.Rad2Deg;
            float step = 360f / Wheel.Length;
            int slice = Mathf.RoundToInt(Mathf.Repeat(ang, 360f) / step) % Wheel.Length;
            return Wheel[slice];
        }

        public void DebugShowWheel(bool on, Vector2 aim) { wheelOpen = on; WheelOpenLocal = on; wheelAim = aim; }

        public void DebugEmote(Emote e) { if (IsOwner) EmoteRpc(e); }

        public void SitDown() { if (IsOwner) EmoteRpc(Emote.Sit); }
        public void StandUp() { if (IsOwner) StopEmoteRpc(); }

        [Rpc(SendTo.Server)]
        private void StopEmoteRpc() => StopEmoteFxRpc();

        [Rpc(SendTo.ClientsAndHost)]
        private void StopEmoteFxRpc() => player.Rig?.PlayEmote(Emote.None, 0f);

        [Rpc(SendTo.Server)]
        private void EmoteRpc(Emote e)
        {
            if (e == Emote.None || life.Downed.Value) return;
            EmoteFxRpc(e);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void EmoteFxRpc(Emote e)
        {
            player.Rig?.PlayEmote(e, Seconds(e));
            var head = transform.position + Vector3.up * 2.1f;
            if (e == Emote.Cheer) Sfx.Play(Sound.WarCry, head, 0.4f, 1.5f);
            else if (e == Emote.Laugh) Sfx.Play(Sound.Whisper, head, 0.5f, 1.6f);
            else if (e == Emote.Dance) Sfx.Play(Sound.Step, transform.position, 0.6f, 1.2f);
            else if (e == Emote.Clap) Sfx.Play(Sound.Block, head - Vector3.up * 0.6f, 0.25f, 2.2f);
            if (!IsOwner) UI.GameHud.ShowCombo(head, name + " " + Line(e), new Color(0.95f, 0.9f, 0.75f));
            else UI.GameHud.Feed("You " + OwnLine(e), new Color(0.85f, 0.82f, 0.7f));
        }

        private void OnGUI()
        {
            useGUILayout = false;
            if (!IsOwner || !wheelOpen) return;
            float w = UI.UiScale.W, h = UI.UiScale.H;
            var c = new Vector2(w / 2f, h / 2f);
            var choice = WheelChoice();
            UI.UiSkin.Apply();
            GUI.depth = -15;
            UI.UiSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.3f));
            var gold = UI.UiSkin.Gold;
            for (int i = 0; i < Wheel.Length; i++)
            {
                var e = Wheel[i];
                float a = i * (360f / Wheel.Length) * Mathf.Deg2Rad;
                var pos = c + new Vector2(Mathf.Sin(a) * 250f, -Mathf.Cos(a) * 180f);
                bool on = e == choice;
                UI.UiSkin.Rect(new Rect(pos.x - 72, pos.y - 18, 144, 36), new Color(0f, 0f, 0f, on ? 0.9f : 0.72f));
                if (on) UI.UiSkin.Rect(new Rect(pos.x - 72, pos.y + 16, 144, 3), gold);
                GUI.Label(new Rect(pos.x - 72, pos.y - 18, 144, 36), Name(e),
                    UiSkin.Derive(UI.UiSkin.Body, on ? gold : new Color(0.85f, 0.82f, 0.75f, 0.85f), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter));
            }
            GUI.Label(new Rect(c.x - 120, c.y - 12, 240, 24), "EMOTE", UiSkin.Derive(UI.UiSkin.Small, new Color(1f, 1f, 1f, 0.6f), align: TextAnchor.MiddleCenter));
            var dot = c + new Vector2(wheelAim.x, -wheelAim.y) * 0.8f;
            UI.UiSkin.Rect(new Rect(dot.x - 4, dot.y - 4, 8, 8), Color.white);
        }

        public void ServerPlay(Emote e) { if (IsServer && e != Emote.None && !life.Downed.Value) EmoteFxRpc(e); }

        public void ServerHighFiveWith(Emotes other)
        {
            if (!IsServer || other == null || other == this) return;
            if (Vector3.Distance(other.transform.position, transform.position) > GiveWheel.Reach + 2f) return;
            double until = NetworkManager.ServerTime.Time + BuffSeconds;
            BrothersUntil.Value = until;
            other.BrothersUntil.Value = until;
            HighFiveRpc((transform.position + other.transform.position) / 2f + Vector3.up * 1.7f, name, other.name);
        }

        [Rpc(SendTo.Server)]
        private void RaiseRpc()
        {
            lastRaisedAt = Time.time;
            foreach (var other in FindObjectsByType<Emotes>(FindObjectsSortMode.None))
            {
                if (other == this || Time.time - other.lastRaisedAt > Window) continue;
                if (Vector3.Distance(other.transform.position, transform.position) > Reach) continue;
                double until = NetworkManager.ServerTime.Time + BuffSeconds;
                BrothersUntil.Value = until;
                other.BrothersUntil.Value = until;
                other.lastRaisedAt = -10f;
                lastRaisedAt = -10f;
                HighFiveRpc((transform.position + other.transform.position) / 2f + Vector3.up * 1.7f, name, other.name);
                return;
            }
            WaveRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void WaveRpc()
        {
            player.Rig?.PlayEmote(Emote.Wave, Seconds(Emote.Wave));
            Sfx.Play(Sound.WarCry, transform.position + Vector3.up * 1.6f, 0.35f, 1.6f);

            if (World.DungeonDirector.InLobby)
            {
                float best = 3.2f * 3.2f; int who = -1;
                foreach (var (id, at) in World.Lobby.FolkBodies)
                {
                    var d = at - transform.position; d.y = 0f;
                    if (d.sqrMagnitude < best) { best = d.sqrMagnitude; who = (int)id; }
                }
                if (who >= 0) UI.CampChatter.Waved((World.FolkId)who, name, GetComponent<Progression.PlayerProgress>(), transform.position);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HighFiveRpc(Vector3 at, string a, string b)
        {
            Sfx.Play(Sound.Block, at, 1f, 1.8f);
            Sfx.Play(Sound.Relic, at, 0.7f, 1.3f);
            Vfx.Flash(at, new Color(1f, 0.85f, 0.4f), 5f, 6f, 0.3f);
            Vfx.Embers(at, 16, new Color(1f, 0.85f, 0.4f), 4f, 0.05f, 0.6f);
            UI.GameHud.ShowCombo(at + Vector3.up * 0.4f, "HIGH FIVE!", new Color(1f, 0.85f, 0.4f));
            UI.GameHud.Feed(a + " and " + b + ": Brothers in Arms (+10% damage)", new Color(1f, 0.85f, 0.4f));
        }
    }
}
