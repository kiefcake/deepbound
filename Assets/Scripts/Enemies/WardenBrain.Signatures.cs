using Deepbound.Art;
using Deepbound.Player;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class WardenBrain
    {
        private static readonly string[] SignatureNames = { "BONE RAKE", "CROSSING TIDES", "LANCE STITCH", "DISSONANT CHORD", "BILE BLOOM" };
        private static readonly Color[] SignatureTints =
        {
            new Color(0.95f, 0.85f, 0.7f), new Color(0.35f, 0.7f, 1f), new Color(1f, 0.8f, 0.3f), new Color(0.75f, 0.6f, 1f), new Color(0.55f, 0.9f, 0.25f),
        };
        private static readonly Ailment[] SignatureAilments = { Ailment.Bleeding, Ailment.Drenched, Ailment.Sundered, Ailment.Dazed, Ailment.Rotting };
        private static readonly RigAction[] SignaturePoses = { RigAction.WindHeavy, RigAction.WindHeavy, RigAction.Windup, RigAction.Conduct, RigAction.Stomp };
        private static readonly float[] SignatureEvery = { 26f, 22f, 20f, 20f, 20f };

        public const float SignatureFirst = 14f, SignatureLead = 1.5f, SignatureRakeLength = 12f, SignatureRakeWidth = 1.8f, SignatureRakeSpread = 28f;
        public const float SignatureTideLength = 15f, SignatureTideWidth = 2.4f, SignatureTideReturn = 0.9f, SignatureTideRadius = 3f;
        public const float SignatureStitchRadius = 1.7f, SignatureStitchGap = 2.6f, SignatureStitchBeat = 0.2f;
        public const float SignatureChordRadius = 11f, SignatureChordSafe = 50f;
        public const float SignatureBloomRing = 4.4f, SignatureBloomRadius = 2.3f, SignatureBloomBeat = 0.28f, SignatureBloomSafe = 1.6f;
        public const int SignatureStitchCount = 6, SignatureBloomCount = 5;

        private float signatureNext = -1f;

        public int Signatures { get; private set; }

        private bool SignatureSpecial(float distanceToTarget)
        {
            if (signatureNext < 0f) signatureNext = Time.time + SignatureFirst;
            if (World.DungeonDirector.TestMode || Time.time < signatureNext || distanceToTarget > 16f) return false;
            if (ComboRunning || InSurvival || Punished || Broken.Value || HoldsGround) return false;
            return CastSignature();
        }

        public bool ServerDebugSignature()
        {
            if (!IsServer || IsDead) return false;
            if (target == null) target = PickTarget();
            AbortCombo();
            return CastSignature();
        }

        private bool CastSignature()
        {
            if (target == null || ZonesActive) return false;
            int a = Mathf.Clamp(act, 0, 4);
            var me = transform.position;
            var to = target.transform.position - me;
            to.y = 0f;
            var dir = to.sqrMagnitude < 0.01f ? transform.forward : to.normalized;
            var foot = target.TryGetComponent<PlayerLife>(out var quarry) ? PredictedFeet(quarry, SignatureLead) : target.transform.position;
            bool cast = CastZones(SignatureNames[a], SignatureTints[a], 1f, SignatureAilments[a], SignaturePoses[a], SignatureLead, (show, start) =>
            {
                switch (a)
                {
                    case 0: BoneRake(show, start, me, dir); break;
                    case 1: CrossingTides(show, start, foot, dir); break;
                    case 2: LanceStitch(show, start, me, dir); break;
                    case 3: DissonantChord(show, start, me, dir); break;
                    default: BileBloom(show, start, foot); break;
                }
            });
            if (!cast) return false;
            Signatures++;
            signatureNext = Time.time + SignatureEvery[a] / Cadence;
            return true;
        }

        private void BoneRake(float show, float start, Vector3 me, Vector3 dir)
        {
            for (int k = -1; k <= 1; k++)
                AddZone(show, start, ZoneShape.Rect, me, Quaternion.Euler(0f, k * SignatureRakeSpread, 0f) * dir, SignatureRakeLength, SignatureRakeWidth);
        }

        private void CrossingTides(float show, float start, Vector3 foot, Vector3 dir)
        {
            for (int k = -1; k <= 1; k += 2)
            {
                var d = Quaternion.Euler(0f, k * 45f, 0f) * dir;
                AddZone(show, start, ZoneShape.Rect, foot - d * SignatureTideLength * 0.5f, d, SignatureTideLength, SignatureTideWidth);
            }
            AddZone(show, start + SignatureTideReturn, ZoneShape.Circle, foot, dir, SignatureTideRadius);
        }

        private void LanceStitch(float show, float start, Vector3 me, Vector3 dir)
        {
            for (int i = 0; i < SignatureStitchCount; i++)
                AddZone(show, start + i * SignatureStitchBeat, ZoneShape.Circle, me + dir * (2.5f + i * SignatureStitchGap), dir, SignatureStitchRadius);
        }

        private void DissonantChord(float show, float start, Vector3 me, Vector3 dir)
        {
            float half = 180f - SignatureChordSafe * 0.5f;
            float side = SignatureChordSafe * 0.5f + half * 0.5f;
            for (int k = -1; k <= 1; k += 2)
                AddZone(show, start, ZoneShape.Cone, me, Quaternion.Euler(0f, k * side, 0f) * dir, SignatureChordRadius, 0f, half);
            AddZone(show, start, ZoneShape.Cone, me, dir, SignatureChordRadius, 0f, SignatureChordSafe, true);
        }

        private void BileBloom(float show, float start, Vector3 foot)
        {
            float yaw = Random.Range(0f, 360f);
            for (int i = 0; i < SignatureBloomCount; i++)
            {
                var at = foot + Quaternion.Euler(0f, yaw + i * 360f / SignatureBloomCount, 0f) * Vector3.forward * SignatureBloomRing;
                AddZone(show, start + i * SignatureBloomBeat, ZoneShape.Circle, at, Vector3.forward, SignatureBloomRadius);
            }
            AddZone(show, start + SignatureBloomCount * SignatureBloomBeat, ZoneShape.Circle, foot, Vector3.forward, SignatureBloomSafe, 0f, 0f, true);
        }
    }
}
