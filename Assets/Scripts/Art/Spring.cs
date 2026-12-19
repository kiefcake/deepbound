using UnityEngine;

namespace Deepbound.Art
{
    public static class Spring
    {
        private const float MaxStep = 0.033f;

        public static void Step(ref float value, ref float velocity, float target, float stiffness, float damping, float dt)
        {
            dt = Mathf.Min(dt, MaxStep);
            velocity += ((target - value) * stiffness - velocity * damping) * dt;
            value += velocity * dt;
        }
    }
}
