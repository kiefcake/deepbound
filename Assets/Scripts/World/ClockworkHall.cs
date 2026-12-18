using UnityEngine;

namespace Deepbound.World
{
    public static class ClockworkHall
    {
        public const float Period = 2.6f, SweepSeconds = 0.75f, WarnSeconds = 0.5f, Reach = 2.3f, BladeRadius = 0.6f, Height = 2.2f;

        private const float StepDegrees = 90f;

        public static float Phase(int index) => index * 0.9f;

        private static float Fraction(int index, double time)
        {
            double u = (time + Phase(index)) / Period;
            return (float)(u - System.Math.Floor(u));
        }

        private static float DwellEnd => 1f - SweepSeconds / Period;

        public static float Angle(int index, double time)
        {
            double u = (time + Phase(index)) / Period;
            double whole = System.Math.Floor(u);
            float f = (float)(u - whole);
            float k = f <= DwellEnd ? 0f : Mathf.SmoothStep(0f, 1f, (f - DwellEnd) / (1f - DwellEnd));
            return (float)(((whole + k) * StepDegrees) % 360.0);
        }

        public static bool Sweeping(int index, double time) => Fraction(index, time) > DwellEnd;

        public static bool Warning(int index, double time)
        {
            float f = Fraction(index, time);
            return f <= DwellEnd && f > DwellEnd - WarnSeconds / Period;
        }

        public static Vector3 Arm(float angle) => new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad), 0f, Mathf.Cos(angle * Mathf.Deg2Rad));

        public static bool Hits(Vector3 pillar, int index, double time, Vector3 target)
        {
            var rel = target - pillar;
            if (Mathf.Abs(rel.y) > Height) return false;
            rel.y = 0f;
            var dir = Arm(Angle(index, time));
            for (int arm = 0; arm < 2; arm++)
            {
                var d = arm == 0 ? dir : -dir;
                float along = Mathf.Clamp(Vector3.Dot(rel, d), 0f, Reach);
                if ((rel - d * along).sqrMagnitude < BladeRadius * BladeRadius) return true;
            }
            return false;
        }

        public static Vector3 Push(Vector3 pillar, Vector3 target)
        {
            var rel = target - pillar;
            var tangent = new Vector3(rel.z, 0f, -rel.x);
            return tangent.sqrMagnitude > 0.001f ? tangent.normalized : Vector3.zero;
        }
    }
}
