using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class KnifeBoard : Interactable
    {
        public const float Distance = 5.5f, BoardRadius = 0.6f, BoardHeight = 1.55f, LineBack = 1.0f;
        public const int Knives = 3, WagerScore = 24, WagerGold = 25, PerfectGold = 60;
        public const float MinSpeed = 8f, MaxSpeed = 17f, Gravity = 9.81f, PowerCycle = 1.1f, SteadySeconds = 1.3f, MaxSway = 2.6f, FlightLimit = 1.6f;
        public static readonly float[] Rings = { 0.08f, 0.2f, 0.36f, 0.55f };
        public static readonly int[] RingScore = { 10, 7, 4, 1 };

        public Vector3 LinePoint => transform.position - transform.forward * LineBack;

        public readonly NetworkVariable<int> Best = new NetworkVariable<int>();
        public readonly NetworkVariable<FixedString64Bytes> BestBy = new NetworkVariable<FixedString64Bytes>();

        private class Round { public int Thrown, Score, Visit; public bool Paid; }
        private readonly Dictionary<ulong, Round> rounds = new Dictionary<ulong, Round>();

        private class Flight { public Transform T; public Vector3 From, Velocity; public float Start, Seconds; public Vector2 At; public bool Sticks; public int Score; }
        private readonly List<Flight> flights = new List<Flight>();

        private int localThrown, localScore;
        private bool aiming, waitRelease;
        private float holdStart = -1f, nextLocalThrow;
        private Transform board;
        private readonly List<GameObject> stuck = new List<GameObject>();

        public override float Range => 2f;
        private static int Visit => DungeonDirector.Instance != null ? DungeonDirector.Instance.NextDepth.Value * 1000 + (int)(DungeonDirector.Instance.RunStartedAt.Value % 997) : 0;

        public static bool LocalAiming { get; private set; }
        public float Power => holdStart < 0f ? 0f : Mathf.PingPong((Time.time - holdStart) / PowerCycle, 1f);
        public float Sway => holdStart < 0f ? 0f : Mathf.Clamp((Time.time - holdStart - SteadySeconds) * 1.6f, 0f, MaxSway);

        public static int ScoreOf(Vector2 boardUnits)
        {
            float d = boardUnits.magnitude * BoardRadius;
            for (int i = 0; i < Rings.Length; i++) if (d <= Rings[i]) return RingScore[i];
            return 0;
        }

        public override string Prompt(PlayerProgress who)
        {
            if (!aiming) return "Throw knives  -  3 to a round, aimed with your crosshair   ·   Brann pays " + WagerGold + " gold for " + WagerScore + "+" + (Best.Value > 0 ? "   ·   best today " + Best.Value + " (" + BestBy.Value + ")" : "");
            return "Hold F to draw, release to throw   ·   knife " + (localThrown + 1) + " of " + Knives + "   (" + localScore + " so far)";
        }

        protected override void ServerUse(PlayerProgress who) => StartRpc(RpcTarget.Single(who.OwnerClientId, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams)]
        private void StartRpc(RpcParams p = default)
        {
            if (aiming) return;
            aiming = true;
            waitRelease = true;
            holdStart = -1f;
            localThrown = 0; localScore = 0;
            nextLocalThrow = Time.time + 0.3f;
            Sfx.Play2D(Sound.Unsheathe, 0.6f);
        }

        public void LocalDebugAim() { aiming = true; waitRelease = false; localThrown = 0; localScore = 0; nextLocalThrow = Time.time; }

        public static bool Simulate(Vector3 from, Vector3 velocity, Transform plate, out Vector2 at, out float seconds)
        {
            at = new Vector2(9f, 9f);
            seconds = FlightLimit;
            var n = plate.forward;
            var p = from;
            var v = velocity;
            float side = Vector3.Dot(p - plate.position, n);
            const float dt = 0.004f;
            for (float t = 0f; t < FlightLimit; t += dt)
            {
                var next = p + v * dt;
                float nextSide = Vector3.Dot(next - plate.position, n);
                if (Mathf.Sign(nextSide) != Mathf.Sign(side))
                {
                    float f = side / (side - nextSide);
                    var hit = Vector3.Lerp(p, next, f);
                    var local = plate.InverseTransformPoint(hit);
                    at = new Vector2(local.x, local.y) / BoardRadius;
                    seconds = t + dt * f;
                    return true;
                }
                p = next;
                side = nextSide;
                v += Vector3.down * Gravity * dt;
            }
            return false;
        }

        private void ThrowLocal()
        {
            var me = NetworkPlayer.Local;
            var cam = ViewCamera.Current;
            if (me == null || cam == null || board == null) return;
            float sway = Sway;
            var dir = Quaternion.AngleAxis((Mathf.PerlinNoise(Time.time * 1.7f, 0.3f) - 0.5f) * 2f * sway, cam.transform.up)
                    * Quaternion.AngleAxis((Mathf.PerlinNoise(0.7f, Time.time * 1.9f) - 0.5f) * 2f * sway, cam.transform.right) * cam.transform.forward;
            var from = cam.transform.position + cam.transform.right * 0.18f - cam.transform.up * 0.08f;
            var velocity = dir * Mathf.Lerp(MinSpeed, MaxSpeed, Power);
            Simulate(from, velocity, board, out var at, out float seconds);
            ThrowRpc(me.NetworkObject, at, from, velocity, seconds);
        }

        [Rpc(SendTo.Server)]
        private void ThrowRpc(NetworkObjectReference player, Vector2 at, Vector3 from, Vector3 velocity, float seconds)
        {
            if (!player.TryGet(out var obj) || !obj.TryGetComponent<PlayerProgress>(out var who)) return;
            if (Vector3.Distance(obj.transform.position, transform.position) > Range + 1.5f) return;
            ServerThrow(who, at, from, velocity, Mathf.Clamp(seconds, 0.05f, FlightLimit));
        }

        public int ServerThrow(PlayerProgress who, Vector2 at) => ServerThrow(who, at, Vector3.zero, Vector3.zero, 0f);

        private int ServerThrow(PlayerProgress who, Vector2 at, Vector3 from, Vector3 velocity, float seconds)
        {
            if (!rounds.TryGetValue(who.OwnerClientId, out var r)) rounds[who.OwnerClientId] = r = new Round();
            if (r.Visit != Visit) { r.Visit = Visit; r.Paid = false; r.Thrown = 0; r.Score = 0; }
            if (r.Thrown >= Knives) { r.Thrown = 0; r.Score = 0; }
            int s = at.magnitude <= 1.05f ? ScoreOf(at) : 0;
            r.Thrown++;
            r.Score += s;
            int paid = 0;
            if (r.Thrown >= Knives)
            {
                if (r.Score > Best.Value) { Best.Value = r.Score; BestBy.Value = who.name; }
                if (!r.Paid && r.Score >= WagerScore)
                {
                    r.Paid = true;
                    paid = r.Score >= Knives * RingScore[0] ? PerfectGold : WagerGold;
                    who.ServerAddGold(paid);
                }
            }
            KnifeRpc(who.OwnerClientId, who.name, at, s, r.Thrown, r.Score, paid, from, velocity, seconds);
            return s;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void KnifeRpc(ulong client, string who, Vector2 at, int score, int thrown, int total, int paid, Vector3 from, Vector3 velocity, float seconds)
        {
            bool sticks = at.magnitude <= 1.05f;
            if (board != null)
            {
                var k = BuildKnife(transform).transform;
                if (seconds > 0f)
                {
                    k.position = from;
                    flights.Add(new Flight { T = k, From = from, Velocity = velocity, Start = Time.time, Seconds = seconds, At = at, Sticks = sticks, Score = score });
                }
                else Stick(k, at, sticks);
            }
            if (seconds <= 0f) Landed(at, score);
            if (thrown >= Knives)
            {
                var me = NetworkPlayer.Local;
                if (me != null && Vector3.Distance(me.transform.position, transform.position) < 14f)
                    GameHud.Feed(who + " throws " + total + " at the knife board" + (paid > 0 ? "  -  Brann pays " + paid + " gold" : ""), paid > 0 ? new Color(1f, 0.85f, 0.4f) : new Color(0.85f, 0.85f, 0.8f));
                if (paid > 0) CampChatter.Say(FolkId.Brann, total >= 30 ? "Three in the bull. I've seen that once before. He's dead now. Don't let it go to your head." : "Not bad. Not good. Not bad. Take your coin.", 4f);
            }
            if (NetworkManager != null && client == NetworkManager.LocalClientId)
            {
                localThrown = thrown;
                localScore = total;
                if (thrown >= Knives) aiming = false;
            }
        }

        private void Landed(Vector2 at, int score)
        {
            var hitAt = board != null ? board.TransformPoint(new Vector3(at.x * BoardRadius, at.y * BoardRadius, 0f)) : transform.position;
            bool onBoard = at.magnitude <= 1.05f;
            Sfx.Play(onBoard ? Sound.Hit : Sound.Block, hitAt, 0.7f, score >= 10 ? 1.4f : 1.1f);
            GameHud.ShowCombo(hitAt + Vector3.up * 0.4f, score == 10 ? "BULL! 10" : score > 0 ? score.ToString() : "MISS", score >= 10 ? new Color(1f, 0.85f, 0.35f) : new Color(0.9f, 0.88f, 0.84f));
        }

        private void Stick(Transform k, Vector2 at, bool onBoard)
        {
            if (!onBoard)
            {
                Destroy(k.gameObject);
                return;
            }
            k.SetParent(board, false);
            k.localPosition = new Vector3(at.x * BoardRadius, at.y * BoardRadius, -0.04f);
            k.localRotation = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(-8f, 8f), Random.Range(0f, 360f));
            stuck.Add(k.gameObject);
            while (stuck.Count > 9) { Destroy(stuck[0]); stuck.RemoveAt(0); }
        }

        private static GameObject BuildKnife(Transform parent)
        {
            var k = new GameObject("Knife");
            k.transform.SetParent(parent, false);
            MeshKit.Part(k.transform, "Blade", MeshKit.Box(new Vector3(0.025f, 0.006f, 0.12f)), Mat.Steel, Vector3.zero);
            var grip = MeshKit.Part(k.transform, "Grip", MeshKit.Box(new Vector3(0.03f, 0.03f, 0.1f)), Mat.Leather, new Vector3(0f, 0f, -0.1f));
            ArtLibrary.Tint(grip.GetComponent<Renderer>(), new Color(0.35f, 0.2f, 0.1f));
            return k;
        }

        private void Update()
        {
            TickFlights();
            var me = NetworkPlayer.Local;
            if (aiming && (me == null || Vector3.Distance(me.transform.position, transform.position) > Range + 2.5f)) { aiming = false; holdStart = -1f; }
            LocalAiming = aiming;
            if (!aiming) { holdStart = -1f; return; }
            bool held = Binds.Held(Bind.Use) && !GameHud.MenuOpen;
            if (waitRelease) { if (!held) waitRelease = false; return; }
            if (held && holdStart < 0f && Time.time >= nextLocalThrow) holdStart = Time.time;
            if (!held && holdStart >= 0f)
            {
                ThrowLocal();
                holdStart = -1f;
                nextLocalThrow = Time.time + 0.45f;
            }
        }

        private void TickFlights()
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var f = flights[i];
                if (f.T == null) { flights.RemoveAt(i); continue; }
                float t = Time.time - f.Start;
                if (t < f.Seconds)
                {
                    f.T.position = f.From + f.Velocity * t + Vector3.down * (0.5f * Gravity * t * t);
                    var v = f.Velocity + Vector3.down * Gravity * t;
                    f.T.rotation = Quaternion.LookRotation(v) * Quaternion.Euler(t * 1440f, 0f, 0f);
                    continue;
                }
                flights.RemoveAt(i);
                Stick(f.T, f.At, f.Sticks);
                Landed(f.At, f.Score);
            }
        }

        private void OnGUI()
        {
            useGUILayout = false;
            if (!aiming || holdStart < 0f || NetworkPlayer.Local == null) return;
            UiSkin.Apply();
            float w = UiScale.W, h = UiScale.H;
            const float bw = 240f, bh = 10f;
            float x = w / 2f - bw / 2f, y = h / 2f + 46f;
            float power = Power;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(x - 2f, y - 2f, bw + 4f, bh + 4f), Texture2D.whiteTexture);
            GUI.color = Color.Lerp(new Color(0.9f, 0.85f, 0.6f), new Color(1f, 0.45f, 0.25f), power);
            GUI.DrawTexture(new Rect(x, y, bw * power, bh), Texture2D.whiteTexture);
            GUI.color = Color.white;
            string shake = Sway > 0.2f ? "  -  your hand shakes, let go" : "";
            GUI.Label(new Rect(x - 80f, y + bh + 3f, bw + 160f, 18f), "POWER " + Mathf.RoundToInt(power * 100f) + "%  ·  more power flies flatter" + shake,
                UiSkin.Derive(UiSkin.Small, new Color(1f, 0.92f, 0.75f), align: TextAnchor.MiddleCenter, wrap: false));
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            var chalk = MeshKit.Part(transform, "ChalkLine", MeshKit.Box(new Vector3(1.6f, 0.01f, 0.06f)), Mat.Bone, new Vector3(0f, 0.01f, -LineBack + 0.3f));
            ArtLibrary.Tint(chalk.GetComponent<Renderer>(), new Color(0.9f, 0.88f, 0.82f));
            var post = MeshKit.Part(transform, "Post", MeshKit.Box(new Vector3(0.18f, BoardHeight + 0.4f, 0.18f)), Mat.Wood, new Vector3(0f, 0f, Distance - LineBack + 0.15f) + Vector3.up * ((BoardHeight + 0.4f) / 2f));
            post.AddComponent<BoxCollider>().size = new Vector3(0.18f, BoardHeight + 0.4f, 0.18f);
            board = MeshKit.Pivot(transform, "Board", new Vector3(0f, BoardHeight, Distance - LineBack));
            board.localRotation = Quaternion.identity;
            MeshKit.Part(board, "Wood", MeshKit.Cylinder(BoardRadius, BoardRadius, 0.08f, 20), Mat.Wood, new Vector3(0f, 0f, 0.08f), new Vector3(-90f, 0f, 0f));
            var face = board.gameObject.AddComponent<BoxCollider>();
            face.center = new Vector3(0f, 0f, 0.06f);
            face.size = new Vector3(BoardRadius * 2f, BoardRadius * 2f, 0.12f);
            var colours = new[] { new Color(0.8f, 0.15f, 0.12f), new Color(0.9f, 0.85f, 0.7f), new Color(0.15f, 0.15f, 0.15f), new Color(0.9f, 0.85f, 0.7f) };
            for (int i = Rings.Length - 1; i >= 0; i--)
            {
                var ring = MeshKit.Part(board, "Ring" + i, MeshKit.Cylinder(Rings[i], Rings[i], 0.01f, 20), Mat.Cloth, new Vector3(0f, 0f, -0.001f * (Rings.Length - i)), new Vector3(-90f, 0f, 0f));
                ArtLibrary.Tint(ring.GetComponent<Renderer>(), colours[i]);
            }
        }
    }
}
