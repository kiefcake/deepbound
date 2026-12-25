using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Player;
using Deepbound.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.World
{
    public class Portcullis : NetworkBehaviour
    {
        public const float PickSeconds = 14f, RogueHands = 1.5f, PickReach = 2.4f, PickTick = 0.25f, PickHeldFor = 0.45f, PickOpenSeconds = 5f, PickDecay = 0.02f;
        private const float FallGravity = 26f, BounceMinSpeed = 1.2f, BounceRestitution = 0.22f, RiseSpeed = 1.2f, ShakeReach = 0.035f;

        public readonly NetworkVariable<bool> Closed = new NetworkVariable<bool>();
        public readonly NetworkVariable<bool> Pickable = new NetworkVariable<bool>();
        public readonly NetworkVariable<bool> EitherSide = new NetworkVariable<bool>();
        public readonly NetworkVariable<Vector3> RoomCenter = new NetworkVariable<Vector3>();
        public readonly NetworkVariable<float> PickProgress = new NetworkVariable<float>();

        private readonly Dictionary<ulong, (float at, float hands)> pickers = new Dictionary<ulong, (float, float)>();
        private Transform bars, padlock;
        private float drop, dropVel, shake, reopenAt = -1f, nextTick, nextClick;
        private bool wantClosed;
        private BoxCollider block;
        private NavMeshObstacle obstacle;

        public static bool LocalPicking { get; private set; }
        private static Portcullis localGate;

        public bool CanPick => Closed.Value && Pickable.Value;

        public override void OnNetworkSpawn()
        {
            block = GetComponent<BoxCollider>();
            obstacle = GetComponent<NavMeshObstacle>();
            BuildVisual();
            Closed.OnValueChanged += (_, now) => OnChanged(now);
            OnChanged(Closed.Value);
            drop = Closed.Value ? 1f : 0f;
            wantClosed = Closed.Value;
        }

        public override void OnNetworkDespawn()
        {
            if (localGate == this) { localGate = null; LocalPicking = false; }
            base.OnNetworkDespawn();
        }

        public void ServerSet(bool closed)
        {
            wantClosed = closed;
            if (reopenAt > 0f && closed) return;
            Closed.Value = closed;
            if (!closed) PickProgress.Value = 0f;
        }

        public bool OutsideOf(Vector3 p)
        {
            var toRoom = RoomCenter.Value - transform.position;
            var toMe = p - transform.position;
            toRoom.y = toMe.y = 0f;
            return Vector3.Dot(toRoom, toMe) < 0f;
        }

        public bool CanPickFrom(Vector3 p) => EitherSide.Value || OutsideOf(p);

        [Rpc(SendTo.Server)]
        private void PickRpc(NetworkObjectReference who)
        {
            if (!who.TryGet(out var obj) || !obj.TryGetComponent<PlayerLife>(out var life)) return;
            if (!CanPick || !life.CanAct || !CanPickFrom(life.transform.position) || Vector3.Distance(life.transform.position, transform.position) > PickReach + 0.6f) return;
            var prog = life.GetComponent<Progression.PlayerProgress>();
            float hands = prog != null && prog.ClassId.Value == Classes.ClassId.Rogue ? RogueHands : 1f;
            pickers[obj.NetworkObjectId] = (Time.time, hands);
        }

        public void ServerPickFor(float seconds, float hands)
        {
            if (!IsServer || !CanPick) return;
            PickProgress.Value = Mathf.Min(1f, PickProgress.Value + seconds * hands / PickSeconds);
            if (PickProgress.Value >= 1f) ServerSpring();
        }

        private void ServerSpring()
        {
            PickProgress.Value = 0f;
            pickers.Clear();
            reopenAt = Time.time + PickOpenSeconds;
            Closed.Value = false;
            SprungRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SprungRpc()
        {
            Sfx.Play(Sound.Chain, transform.position + Vector3.up * 2f, 1f, 0.9f);
            GameHud.ShowCombo(transform.position + Vector3.up * 2.4f, "THE LOCK GIVES", new Color(1f, 0.85f, 0.5f));
        }

        private void OnChanged(bool closed)
        {
            if (block != null) block.enabled = closed;
            if (obstacle != null) obstacle.enabled = closed;
            Sfx.Play(closed ? Sound.Slam : Sound.Bash, transform.position + Vector3.up * 2f, closed ? 0.9f : 0.6f, closed ? 0.7f : 0.6f);
            Sfx.Play(Sound.Door, transform.position + Vector3.up * 1.5f, 0.8f, 0.7f);
            Sfx.Play(Sound.Chain, transform.position + Vector3.up * 3f, 0.7f, 0.75f);
        }

        private void Update()
        {
            MoveBars();
            if (bars != null) bars.localPosition = new Vector3(Mathf.Sin(Time.time * 61f) * ShakeReach * shake, Mathf.Lerp(DungeonLayout.CorridorHeight, 0f, drop), 0f);
            if (padlock != null)
            {
                padlock.gameObject.SetActive(CanPick && drop > 0.95f);
                padlock.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 9f) * 14f * shake);
            }
            if (IsServer) ServerTick();
            LocalTick();
        }

        private void MoveBars()
        {
            float dt = Time.deltaTime;
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.8f);
            if (Closed.Value)
            {
                if (drop >= 1f && dropVel == 0f) return;
                dropVel += FallGravity * dt;
                drop += dropVel * dt;
                if (drop < 1f) return;
                drop = 1f;
                bool lands = dropVel > BounceMinSpeed;
                if (lands) shake = Mathf.Clamp01(dropVel / 7f);
                dropVel = lands ? -dropVel * BounceRestitution : 0f;
                return;
            }
            dropVel = 0f;
            if (drop <= 0f) return;
            float ease = Mathf.Min(Mathf.Min(1f, (1f - drop) * 8f + 0.25f), drop * 6f + 0.2f);
            float stutter = 0.8f + 0.2f * Mathf.Sin(Time.time * 19f);
            drop = Mathf.MoveTowards(drop, 0f, dt * RiseSpeed * ease * stutter);
            shake = Mathf.Max(shake, 0.12f);
        }

        private void ServerTick()
        {
            if (reopenAt > 0f && Time.time >= reopenAt)
            {
                reopenAt = -1f;
                Closed.Value = wantClosed;
            }
            if (!CanPick) return;
            float hands = 0f;
            foreach (var p in pickers.Values) if (Time.time - p.at <= PickHeldFor) hands += p.hands;
            if (hands > 0f) ServerPickFor(Time.deltaTime, hands);
            else if (PickProgress.Value > 0f) PickProgress.Value = Mathf.Max(0f, PickProgress.Value - PickDecay * Time.deltaTime);
        }

        private void LocalTick()
        {
            var me = NetworkPlayer.Local;
            bool near = me != null && CanPick && CanPickFrom(me.transform.position) && Vector3.Distance(me.transform.position, transform.position) <= PickReach;
            if (!near)
            {
                if (localGate == this) { localGate = null; LocalPicking = false; }
                return;
            }
            localGate = this;
            LocalPicking = Binds.Held(Bind.Use) && !GameHud.MenuOpen && me.GetComponent<PlayerLife>().CanAct;
            if (!LocalPicking || Time.time < nextTick) return;
            nextTick = Time.time + PickTick;
            PickRpc(me.NetworkObject);
            if (Time.time >= nextClick)
            {
                nextClick = Time.time + Random.Range(0.35f, 0.7f);
                Sfx.Play(Sound.UiClick, transform.position + Vector3.up * 1.1f, 0.5f, Random.Range(0.6f, 0.9f));
            }
        }

        private void OnGUI()
        {
            useGUILayout = false;
            if (localGate != this || GameHud.MenuOpen) return;
            UiSkin.Apply();
            float w = UiScale.W, h = UiScale.H;
            const float bw = 260f, bh = 8f;
            float x = w / 2f - bw / 2f, y = h / 2f + 92f;
            var style = UiSkin.Derive(UiSkin.Small, UiSkin.Gold, 13, null, TextAnchor.MiddleCenter, false);
            string text = LocalPicking ? "PICKING THE LOCK" : Binds.Live(Bind.Use) + " hold to pick the lock  (more hands, faster)";
            GUI.Label(new Rect(x - 120f, y - 22f, bw + 240f, 18f), text, style);
            UiSkin.Rect(new Rect(x - 2f, y - 2f, bw + 4f, bh + 4f), new Color(0f, 0f, 0f, 0.6f));
            UiSkin.Rect(new Rect(x, y, bw * PickProgress.Value, bh), new Color(0.95f, 0.8f, 0.45f));
        }

        private void BuildVisual()
        {
            bars = MeshKit.Pivot(transform, "Bars", Vector3.up * DungeonLayout.CorridorHeight);
            float w = DungeonLayout.CorridorWidth, h = DungeonLayout.CorridorHeight;
            var iron = new Color(0.45f, 0.42f, 0.4f);
            var point = MeshKit.Lathe("gatePoint", new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0f), new Vector2(0.056f, 0.03f), new Vector2(0.045f, 0.05f), new Vector2(0.034f, 0.07f), new Vector2(0f, 0.26f) }, 4);
            const int count = 9;
            for (int i = 0; i < count; i++)
            {
                float x = -w / 2f + 0.22f + i * (w - 0.44f) / (count - 1);
                PropKit.Block(bars, "Bar", new Vector3(0.07f, h - 0.1f, 0.07f), Mat.Steel, iron * (0.94f + 0.03f * (i % 3)), new Vector3(x, (h + 0.1f) / 2f, 0f), new Vector3(0f, 45f, 0f), 0.014f);
                PropKit.Put(bars, "Spike", point, Mat.Steel, iron * 0.9f, new Vector3(x, 0.12f, 0f), new Vector3(180f, 45f, 0f));
                PropKit.Put(bars, "Collar", ItemKit.Tube(0.05f, 0.05f, 0.05f, 8), Mat.Steel, iron * 0.8f, new Vector3(x, 0.12f, 0f));
            }
            var rails = new[] { 0.55f, 1.6f, 2.65f, 3.7f };
            foreach (float y in rails)
                foreach (float z in new[] { -1f, 1f })
                {
                    PropKit.Block(bars, "Rail", new Vector3(w - 0.1f, 0.1f, 0.03f), Mat.Steel, iron * 0.85f, new Vector3(0f, y, z * 0.05f), default, 0.008f);
                    for (int i = 0; i < count; i++)
                    {
                        float x = -w / 2f + 0.22f + i * (w - 0.44f) / (count - 1);
                        PropKit.RivetAt(bars, "Rivet", new Vector3(x, y, z * 0.065f), new Vector3(0f, 0f, z), 0.022f, iron * 1.1f);
                    }
                }
            PropKit.Block(bars, "Header", new Vector3(w, 0.16f, 0.2f), Mat.Steel, iron * 0.7f, new Vector3(0f, h - 0.08f, 0f), default, 0.02f);
            MeshKit.MergeParts(bars);

            padlock = MeshKit.Pivot(transform, "Padlock", new Vector3(0f, 1.1f, 0f));
            var brass = new Color(0.55f, 0.45f, 0.25f);
            PropKit.Put(padlock, "LockBody", MeshKit.Lathe("gateLock", new[] { new Vector2(0f, -0.1f), new Vector2(0.09f, -0.1f), new Vector2(0.115f, -0.06f), new Vector2(0.12f, 0.02f), new Vector2(0.1f, 0.08f), new Vector2(0f, 0.08f) }, 14, false),
                Mat.Steel, brass, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(1f, 0.55f, 1f));
            PropKit.Put(padlock, "LockShackle", ItemKit.Torus(0.07f, 0.016f, 18, 6, 180f), Mat.Steel, new Color(0.4f, 0.4f, 0.42f), new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0f, -90f));
            foreach (float x in new[] { -0.07f, 0.07f }) PropKit.Put(padlock, "LockShackle", ItemKit.Tube(0.016f, 0.016f, 0.04f, 8), Mat.Steel, new Color(0.4f, 0.4f, 0.42f), new Vector3(x, 0.05f, 0f));
            foreach (float z in new[] { -1f, 1f })
            {
                PropKit.Put(padlock, "Keyplate", ItemKit.Tube(0.045f, 0.045f, 0.006f, 10), Mat.Gold, brass * 1.2f, new Vector3(0f, -0.02f, z * 0.064f), new Vector3(z * 90f, 0f, 0f));
                var hole = PropKit.Put(padlock, "Keyhole", PropKit.Bevel(new Vector3(0.02f, 0.05f, 0.01f), 0.003f), Mat.Dark, PropKit.Soot, new Vector3(0f, -0.025f, z * 0.069f));
                hole.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                PropKit.RivetRow(padlock, "LockRivet", new Vector3(-0.08f, 0.04f, z * 0.062f), new Vector3(0.08f, 0.04f, z * 0.062f), new Vector3(0f, 0f, z), 2, 0.012f, brass);
            }
            padlock.gameObject.SetActive(false);
        }
    }
}
