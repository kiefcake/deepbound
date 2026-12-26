using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public enum BulletPattern : byte { None, Gate, Hollow, Seekers, Needles, Skim }

    public sealed class PatternSpec
    {
        public string Tag;
        public ProjectileKind Shot;
        public RigAction TellPose, FirePose;
        public Sound TellSound, FireSound;
        public float Tell, MinRange, MaxRange, MaxRise, Cooldown, Share, Speed, Range, Turn;
        public int Steps;
    }

    public struct PatternShot
    {
        public Vector3 Origin, Direction;
        public float Speed, Range, Turn;
    }

    // Everything a peer needs to rebuild any volley of one pattern, so each volley travels as one message.
    public struct PatternLane : INetworkSerializable
    {
        public BulletPattern Pattern;
        public Vector3 At, Forward;
        public float Yaw;
        public byte Lo, Hi, Gap;
        public sbyte Drift;
        public ulong Quarry;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Pattern);
            s.SerializeValue(ref At);
            s.SerializeValue(ref Forward);
            s.SerializeValue(ref Yaw);
            s.SerializeValue(ref Lo);
            s.SerializeValue(ref Hi);
            s.SerializeValue(ref Gap);
            s.SerializeValue(ref Drift);
            s.SerializeValue(ref Quarry);
        }
    }

    public static class BulletPatterns
    {
        public const float ChestHeight = 1f, AnkleHeight = 0.3f;

        public const int GateSlots = 11, GateGap = 3;
        public const float GateSpacing = 0.9f, GateInterval = 0.7f;

        public const int HollowCount = 18;
        public const float HollowRadius = 3.4f, HollowSafe = 2.9f, HollowInterval = 0.7f;

        public const int SeekerCount = 3;
        public const float SeekerInterval = 0.5f;

        public const int NeedleCount = 5;
        public const float NeedleLock = 0.55f, NeedleRest = 0.25f, NeedleWidth = 0.5f, NeedleLine = 18f;

        public const int SkimSlots = 9;
        public const float SkimSpacing = 0.85f, SkimInterval = 1.1f;

        public const int SpiralArms = 3;
        // 15 volleys at 16 degrees fall 8 degrees apart; at 17 each round lands on the last, and a player standing in a gap is never hit.
        public const float SpiralInterval = 0.35f, SpiralTurn = 16f, SpiralSpeed = 3.8f, SpiralRange = 10f;

        private const float WallMargin = 0.25f;

        private static readonly PatternSpec[] Specs =
        {
            null,
            new PatternSpec { Tag = "Hail gate", Shot = ProjectileKind.Hail, TellPose = RigAction.Cast, FirePose = RigAction.Channel, TellSound = Sound.Frost, FireSound = Sound.Frost,
                Tell = 1.2f, MinRange = 6f, MaxRange = 14f, MaxRise = 2f, Cooldown = 11f, Share = 0.9f, Speed = 5.5f, Range = 18f, Steps = 6 },
            new PatternSpec { Tag = "Keening", Shot = ProjectileKind.Keen, TellPose = RigAction.Cast, FirePose = RigAction.Channel, TellSound = Sound.Shade, FireSound = Sound.Whisper,
                Tell = 1.8f, MinRange = 0f, MaxRange = 7.5f, MaxRise = 0.8f, Cooldown = 12f, Share = 0.8f, Speed = 5.5f, Range = 8f, Steps = 4 },
            new PatternSpec { Tag = "Gagging skull", Shot = ProjectileKind.Seeker, TellPose = RigAction.Cast, FirePose = RigAction.Channel, TellSound = Sound.Summon, FireSound = Sound.Shade,
                Tell = 1.2f, MinRange = 5f, MaxRange = 16f, MaxRise = 6f, Cooldown = 12f, Share = 0.9f, Speed = 4f, Range = 20f, Turn = 75f, Steps = SeekerCount },
            new PatternSpec { Tag = "Hex needle", Shot = ProjectileKind.Needle, TellPose = RigAction.Cast, FirePose = RigAction.Conduct, TellSound = Sound.Unsheathe, FireSound = Sound.Bow,
                Tell = 1f, MinRange = 4f, MaxRange = 15f, MaxRise = 6f, Cooldown = 11f, Share = 0.9f, Speed = 24f, Range = 20f, Steps = NeedleCount * 2 },
            new PatternSpec { Tag = "Cinder skim", Shot = ProjectileKind.Skim, TellPose = RigAction.WindSweep, FirePose = RigAction.SweepStrike, TellSound = Sound.Fire, FireSound = Sound.Swing,
                Tell = 0.95f, MinRange = 4.5f, MaxRange = 11f, MaxRise = 0.4f, Cooldown = 8f, Share = 1f, Speed = 7.5f, Range = 13f, Steps = 2 },
        };

        public static PatternSpec Spec(BulletPattern p) => Specs[(int)p];

        public static bool Locks(BulletPattern p, int step) => p == BulletPattern.Needles && step % 2 == 0;

        public static int SpentVolleys(BulletPattern p) => p == BulletPattern.Needles ? NeedleCount : Specs[(int)p].Steps;

        public static float After(BulletPattern p, int step) => p switch
        {
            BulletPattern.Gate => GateInterval,
            BulletPattern.Hollow => HollowInterval,
            BulletPattern.Seekers => SeekerInterval,
            BulletPattern.Needles => Locks(p, step) ? NeedleLock : NeedleRest,
            _ => SkimInterval,
        };

        public static float Length(BulletPattern p)
        {
            float total = 0f;
            for (int i = 0; i < Specs[(int)p].Steps - 1; i++) total += After(p, i);
            return total;
        }

        public static PatternLane Lay(BulletPattern p, Vector3 from, Health quarry)
        {
            var to = quarry.transform.position - from;
            if (new Vector2(to.x, to.z).sqrMagnitude < 0.01f) to = Vector3.forward;
            var lane = new PatternLane { Pattern = p, At = from, Forward = to.normalized, Yaw = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z)).eulerAngles.y, Quarry = quarry.NetworkObjectId };
            int slots = p == BulletPattern.Skim ? SkimSlots : GateSlots;
            float spacing = p == BulletPattern.Skim ? SkimSpacing : GateSpacing, half = (slots - 1) * 0.5f * spacing;
            // A room can narrow towards the target, so both ends must be open or the gap could slide behind a wall.
            float right = Mathf.Min(Open(from, lane.Yaw + 90f, half + 1f), Open(quarry.transform.position, lane.Yaw + 90f, half + 1f));
            float left = Mathf.Min(Open(from, lane.Yaw - 90f, half + 1f), Open(quarry.transform.position, lane.Yaw - 90f, half + 1f));
            int lo = slots / 2, hi = lo;
            while (lo > 0 && half - (lo - 1) * spacing <= left - WallMargin) lo--;
            while (hi < slots - 1 && (hi + 1) * spacing - half <= right - WallMargin) hi++;
            lane.Lo = (byte)lo;
            lane.Hi = (byte)hi;
            lane.Drift = (sbyte)(Random.value < 0.5f ? 1 : -1);
            int last = Mathf.Max(lo, hi - GateGap + 1);
            lane.Gap = (byte)Mathf.Clamp((lo + last) / 2 - lane.Drift * Random.Range(1, 3), lo, last);
            return lane;
        }

        // In a corridor the gate is all gap, and a step or a kerb stops shots at ankle height.
        public static bool Fits(in PatternLane lane, Health quarry) => lane.Pattern switch
        {
            BulletPattern.Gate => lane.Hi - lane.Lo + 1 >= GateGap + 2,
            BulletPattern.Skim => CombatQuery.ClearLine(lane.At + Vector3.up * AnkleHeight, quarry.transform.position + Vector3.up * AnkleHeight),
            _ => true,
        };

        private static float Open(Vector3 from, float yaw, float reach)
        {
            float best = reach;
            foreach (var hit in Physics.RaycastAll(from + Vector3.up * ChestHeight, Flat(yaw), reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.distance < best && hit.collider.GetComponentInParent<Health>() == null) best = hit.distance;
            return best;
        }

        public static int GapSlot(in PatternLane lane, int row)
        {
            int span = lane.Hi - GateGap + 1 - lane.Lo;
            if (span <= 0) return lane.Lo;
            int x = Mathf.RoundToInt(Mathf.PingPong(lane.Gap - lane.Lo + lane.Drift * row + 2 * span * GateSlots, span));
            return lane.Lo + x;
        }

        public static Vector3 GapCentre(in PatternLane lane, int row) =>
            lane.At + Flat(lane.Yaw + 90f) * ((GapSlot(lane, row) + (GateGap - 1) * 0.5f - (GateSlots - 1) * 0.5f) * GateSpacing);

        public static Vector3 NeedleOrigin(in PatternLane lane, int needle)
        {
            float lean = (needle - (NeedleCount - 1) * 0.5f) * 32f;
            return lane.At + Vector3.up * 1.7f + Quaternion.Euler(0f, lane.Yaw, 0f) * Quaternion.Euler(0f, 0f, -lean) * Vector3.up * 0.85f;
        }

        public static void Shots(in PatternLane lane, int step, List<PatternShot> into)
        {
            var spec = Spec(lane.Pattern);
            into.Clear();
            void Add(Vector3 origin, Vector3 direction) => into.Add(new PatternShot { Origin = origin, Direction = direction, Speed = spec.Speed, Range = spec.Range, Turn = spec.Turn });
            var side = Flat(lane.Yaw + 90f);
            switch (lane.Pattern)
            {
                case BulletPattern.Gate:
                {
                    int gap = GapSlot(lane, step);
                    for (int k = lane.Lo; k <= lane.Hi; k++)
                        if (k < gap || k >= gap + GateGap) Add(lane.At + Vector3.up * ChestHeight + side * ((k - (GateSlots - 1) * 0.5f) * GateSpacing), lane.Forward);
                    break;
                }
                case BulletPattern.Hollow:
                {
                    var heart = lane.At + Vector3.up * ChestHeight;
                    for (int k = 0; k < HollowCount; k++)
                    {
                        var dir = Flat(lane.Yaw + (k + (step % 2) * 0.5f) * 360f / HollowCount);
                        var origin = heart + dir * HollowRadius;
                        if (CombatQuery.ClearLine(heart, origin)) Add(origin, dir);
                    }
                    break;
                }
                case BulletPattern.Seekers:
                {
                    float x = step - (SeekerCount - 1) * 0.5f;
                    Add(lane.At + Vector3.up * (2.2f - 0.2f * Mathf.Abs(x)) + side * (x * 0.7f), (lane.Forward + side * (x * 0.5f)).normalized);
                    break;
                }
                case BulletPattern.Needles:
                    if (!Locks(lane.Pattern, step)) Add(NeedleOrigin(lane, step / 2), lane.Forward);
                    break;
                case BulletPattern.Skim:
                    for (int k = lane.Lo; k <= lane.Hi; k++) Add(lane.At + Vector3.up * AnkleHeight + side * ((k - (SkimSlots - 1) * 0.5f) * SkimSpacing) + Flat(lane.Yaw) * 0.7f, lane.Forward);
                    break;
            }
        }

        public static void Spiral(Vector3 at, float yaw, int step, List<PatternShot> into)
        {
            into.Clear();
            for (int i = 0; i < SpiralArms; i++)
            {
                var dir = Flat(yaw + step * SpiralTurn + i * 360f / SpiralArms);
                into.Add(new PatternShot { Origin = at + Vector3.up * ChestHeight + dir * 0.6f, Direction = dir, Speed = SpiralSpeed, Range = SpiralRange });
            }
        }

        // The shots that hang in the air while the pattern is being told.
        public static void Preview(in PatternLane lane, List<PatternShot> into)
        {
            Shots(lane, 0, into);
            if (lane.Pattern == BulletPattern.Needles)
                for (int i = 0; i < NeedleCount; i++)
                {
                    var origin = NeedleOrigin(lane, i);
                    into.Add(new PatternShot { Origin = origin, Direction = (origin - lane.At - Vector3.up * 1.7f).normalized });
                }
            else if (lane.Pattern == BulletPattern.Seekers)
            {
                var one = new List<PatternShot>();
                for (int i = 1; i < SeekerCount; i++)
                {
                    Shots(lane, i, one);
                    into.AddRange(one);
                }
            }
        }

        private static Vector3 Flat(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
    }
}
