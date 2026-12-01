using UnityEngine;

namespace Deepbound.Art
{
    public class DevilSway : MonoBehaviour
    {
        public Vector3 Axis = Vector3.up;
        public float Degrees = 12f, Speed = 2f;
        private Quaternion rest;
        private float phase;

        private void Start()
        {
            rest = transform.localRotation;
            phase = (transform.position.x * 1.7f + transform.position.z) % 6.28f;
        }

        private void Update() => transform.localRotation = rest * Quaternion.AngleAxis(Mathf.Sin(Time.time * Speed + phase) * Degrees, Axis);
    }
}
