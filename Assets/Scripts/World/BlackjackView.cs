using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Player;
using UnityEngine;

namespace Deepbound.World
{
    public class BlackjackView : MonoBehaviour
    {
        public const float FeltY = 0.92f, StoolRadius = 1.58f, BetRadius = 0.9f, CardRadius = 0.64f;
        public const float CardW = 0.155f, CardH = 0.217f, HandFan = 0.105f, SideFan = 0.08f, HandGap = 0.3f, HouseStep = 0.175f, HouseZ = -0.17f;
        public const float SeatPitch = 36f;
        public static readonly Vector3 ShoeLocal = new Vector3(0.62f, 1.0f, 0.12f);

        public static Vector3 StoolDir(int k)
        {
            float a = (-54f + 36f * k) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
        }

        private BlackjackTable table;
        private int stool = -1;
        private readonly List<CardObj>[] seats = { new List<CardObj>(), new List<CardObj>(), new List<CardObj>(), new List<CardObj>() };
        private readonly List<CardObj> house = new List<CardObj>();
        private readonly List<GameObject>[] chips = { new List<GameObject>(), new List<GameObject>(), new List<GameObject>(), new List<GameObject>() };
        private readonly string[] chipKey = { "", "", "", "" };
        private float nextDealAt;
        private static Material cardMat;

        private class CardObj
        {
            public Transform T;
            public MeshFilter F;
            public byte Card;
            public bool FaceUp, ShownUp;
            public Vector3 From, To;
            public Quaternion RotTo;
            public float Start;
            public float FlipStart = -1f;
        }

        public void Init(BlackjackTable t) => table = t;

        public int Stool => stool;

        public void SitLocal(int at)
        {
            var local = NetworkPlayer.Local;
            if (local == null) return;
            var motor = local.GetComponent<FirstPersonMotor>();
            if (motor == null) return;
            stool = Mathf.Clamp(at, 0, BlackjackTable.Stools - 1);
            var seat = SeatPoint();
            var face = transform.TransformDirection(-StoolDir(stool));
            motor.Teleport(seat, Quaternion.LookRotation(face));
            motor.PinTo(seat);
            motor.SetPitch(SeatPitch);
        }

        public void StandLocal(bool moved = false)
        {
            var local = NetworkPlayer.Local;
            if (stool >= 0 && local != null)
            {
                var motor = local.GetComponent<FirstPersonMotor>();
                if (motor != null && motor.Pinned) motor.Unpin(moved ? local.transform.position : SeatPoint() + transform.TransformDirection(StoolDir(stool)) * 0.7f + Vector3.up * 0.05f);
                if (motor != null) motor.SetPitch(0f);
            }
            stool = -1;
        }

        private Vector3 SeatPoint() => transform.TransformPoint(StoolDir(stool) * StoolRadius) + Vector3.up * 0.1f;
        private static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        private void OnDisable() => ClearAll();

        private void ClearAll()
        {
            for (int k = 0; k < seats.Length; k++) { ClearCards(seats[k]); ClearChips(k); }
            ClearCards(house);
        }

        private static void ClearCards(List<CardObj> list)
        {
            foreach (var c in list) if (c.T != null) Destroy(c.T.gameObject);
            list.Clear();
        }

        private void ClearChips(int k)
        {
            foreach (var g in chips[k]) if (g != null) Destroy(g);
            chips[k].Clear();
            chipKey[k] = "";
        }

        private void LateUpdate()
        {
            if (table == null) return;
            var local = NetworkPlayer.Local;
            if (stool >= 0 && local != null)
            {
                var motor = local.GetComponent<FirstPersonMotor>();
                if (motor != null && (!motor.Pinned || Flat(local.transform.position - SeatPoint()) > 0.3f)) { table.Leave(moved: true); return; }
                if (motor != null) motor.PinTo(SeatPoint());
            }
            bool anyone = stool >= 0;
            for (int k = 0; k < BlackjackTable.Stools; k++) if (table.OwnerAt(k) != 0) anyone = true;
            if (!anyone) { ClearAll(); return; }

            for (int k = 0; k < BlackjackTable.Stools; k++)
            {
                var hands = table.OwnerAt(k) != 0 ? table.HandsAt(k) : new byte[0][];
                int total = 0;
                foreach (var h in hands) total += h.Length;
                if (total < seats[k].Count) ClearCards(seats[k]);
                var d = StoolDir(k);
                var tangent = new Vector3(-d.z, 0f, d.x);
                float fan = k == stool ? HandFan : SideFan;
                int idx = 0;
                for (int h = 0; h < hands.Length; h++)
                {
                    var basePos = d * CardRadius + tangent * ((h - (hands.Length - 1) * 0.5f) * HandGap);
                    for (int i = 0; i < hands[h].Length; i++, idx++)
                    {
                        var pos = basePos + tangent * (i * fan) - d * (i * 0.012f) + Vector3.up * (FeltY + 0.002f + i * 0.0015f);
                        var rot = Quaternion.LookRotation(-d) * Quaternion.Euler(0f, (i - 1) * 3f, 0f);
                        Place(seats[k], idx, hands[h][i], true, pos, rot);
                    }
                }
                foreach (var c in seats[k]) Animate(c);
                int[] bets = hands.Length > 0 ? table.BetsAt(k)
                    : table.PendingAt(k) > 0 ? new[] { table.PendingAt(k) }
                    : k == stool ? new[] { table.BetChoice } : new int[0];
                UpdateChips(k, bets, d, tangent);
            }

            var houseCards = table.SeenHouse;
            if (houseCards.Length < house.Count) ClearCards(house);
            for (int i = 0; i < houseCards.Length; i++)
            {
                bool up = !(i == 1 && table.SeenHoleHidden);
                var pos = new Vector3(-0.26f + i * HouseStep, FeltY + 0.002f + i * 0.0015f, HouseZ);
                Place(house, i, houseCards[i], up, pos, Quaternion.identity);
            }
            foreach (var c in house) Animate(c);
        }

        private void Place(List<CardObj> list, int i, byte card, bool faceUp, Vector3 pos, Quaternion rot)
        {
            if (i >= list.Count)
            {
                var go = new GameObject("Card");
                go.transform.SetParent(transform, false);
                var mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = CardMaterial();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var c = new CardObj { T = go.transform, F = mf, Card = card, FaceUp = faceUp, ShownUp = faceUp, From = ShoeLocal, To = pos, RotTo = rot };
                c.Start = Mathf.Max(Time.time, nextDealAt);
                nextDealAt = c.Start + 0.18f;
                mf.sharedMesh = CardArt.Mesh(faceUp ? card : CardArt.Back);
                go.transform.localPosition = ShoeLocal;
                list.Add(c);
                if (c.Start > Time.time + 0.01f) go.SetActive(false);
                return;
            }
            var o = list[i];
            if (o.Card != card) { o.Card = card; o.ShownUp = !o.FaceUp; }
            o.To = pos; o.RotTo = rot;
            if (o.FaceUp != faceUp || o.ShownUp != faceUp) { o.FaceUp = faceUp; o.FlipStart = Time.time; }
        }

        private void Animate(CardObj c)
        {
            if (c.T == null) return;
            float t = (Time.time - c.Start) / 0.28f;
            if (t < 0f) return;
            if (!c.T.gameObject.activeSelf) { c.T.gameObject.SetActive(true); Sfx.Play(Sound.Card, transform.TransformPoint(ShoeLocal), 0.5f, Random.Range(0.95f, 1.2f)); }
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            var p = Vector3.Lerp(c.From, c.To, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.05f;
            var r = Quaternion.Slerp(Quaternion.Euler(0f, 90f, 0f), c.RotTo, e);
            if (c.FlipStart >= 0f)
            {
                float f = Mathf.Clamp01((Time.time - c.FlipStart) / 0.35f);
                if (f >= 0.5f && c.ShownUp != c.FaceUp) { c.ShownUp = c.FaceUp; c.F.sharedMesh = CardArt.Mesh(c.FaceUp ? c.Card : CardArt.Back); }
                float ang = f < 0.5f ? f * 180f : (f - 1f) * 180f;
                r *= Quaternion.Euler(0f, 0f, ang);
                p += Vector3.up * Mathf.Sin(f * Mathf.PI) * 0.04f;
                if (f >= 1f) c.FlipStart = -1f;
            }
            c.T.localPosition = p;
            c.T.localRotation = r;
        }

        private static readonly (int value, Color color)[] Denoms =
        {
            (100, new Color(0.08f, 0.08f, 0.09f)), (25, new Color(0.12f, 0.45f, 0.2f)), (5, new Color(0.62f, 0.1f, 0.1f)), (1, new Color(0.85f, 0.82f, 0.75f)),
        };

        private void UpdateChips(int k, int[] bets, Vector3 d, Vector3 tangent)
        {
            string key = string.Join(",", bets);
            if (key == chipKey[k]) return;
            ClearChips(k);
            chipKey[k] = key;
            for (int h = 0; h < bets.Length; h++)
            {
                var at = d * BetRadius + tangent * ((h - (bets.Length - 1) * 0.5f) * 0.12f);
                int left = bets[h], n = 0;
                foreach (var (value, color) in Denoms)
                    while (left >= value && n < 14)
                    {
                        left -= value;
                        var chip = MeshKit.Part(transform, "Chip", MeshKit.Cylinder(0.024f, 0.024f, 0.007f, 12), Mat.Bone, at + Vector3.up * (FeltY + 0.002f + n * 0.0075f));
                        ArtLibrary.Tint(chip.GetComponent<Renderer>(), color);
                        chips[k].Add(chip);
                        n++;
                    }
            }
        }

        public Vector3 HandLabelPoint(int at, int hand, int hands)
        {
            var d = StoolDir(Mathf.Clamp(at, 0, BlackjackTable.Stools - 1));
            var tangent = new Vector3(-d.z, 0f, d.x);
            return transform.TransformPoint(d * (CardRadius + CardH * 0.5f + 0.09f) + tangent * ((hand - (hands - 1) * 0.5f) * HandGap) + Vector3.up * FeltY);
        }

        public Vector3 HouseLabelPoint => transform.TransformPoint(new Vector3(0f, FeltY + 0.02f, HouseZ + CardH * 0.5f + 0.07f));

        private static Material CardMaterial()
        {
            if (cardMat != null) return cardMat;
            cardMat = new Material(ArtLibrary.Get("Cards")) { name = "Cards" };
            cardMat.SetTexture("_BaseMap", CardArt.Atlas);
            return cardMat;
        }
    }
}
