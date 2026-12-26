using UnityEngine;

namespace Deepbound.Combat
{
    // A moving front that also covers the ground it crossed since the last frame, so a long frame cannot carry it past anyone.
    public struct SweptBand
    {
        private float front, tested;
        private bool moving;

        public float Front => front;

        public void Advance(float to)
        {
            tested = moving ? front : float.NegativeInfinity;
            front = to;
            moving = true;
        }

        public readonly bool Covers(float along, float half)
        {
            float from = float.IsNegativeInfinity(tested) ? -half : tested + half;
            return along <= front + half && along >= Mathf.Min(from, front - half);
        }
    }
}
