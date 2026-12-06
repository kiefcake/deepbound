using UnityEngine;

namespace Deepbound.Art
{
    public class Drift : MonoBehaviour
    {
        public float Bob = 0.12f, Period = 7f, Spin = 6f, Orbit, OrbitPeriod = 24f, Angle;
        public Vector3 OrbitAxis = Vector3.up;

        private Vector3 home, spinAxis, orbitStart;
        private Quaternion rest;
        private float phase;
        private Renderer view;

        private void Start()
        {
            home = transform.localPosition;
            rest = transform.localRotation;
            int h = Mathf.RoundToInt(home.x * 7.31f + home.y * 3.17f + home.z * 5.53f);
            phase = (h & 1023) / 1023f * Mathf.PI * 2f;
            spinAxis = new Vector3(Mathf.Sin(phase * 3.1f), 1f, Mathf.Cos(phase * 1.7f)).normalized;
            var axis = OrbitAxis.sqrMagnitude > 0.001f ? OrbitAxis.normalized : Vector3.up;
            orbitStart = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            OrbitAxis = axis;
            view = GetComponentInChildren<Renderer>();
        }

        private void Update()
        {
            if (view != null && !view.isVisible) return;
            float t = Time.time;
            var offset = Vector3.up * (Mathf.Sin(t * Mathf.PI * 2f / Period + phase) * Bob);
            if (Orbit > 0f) offset += Quaternion.AngleAxis((t / OrbitPeriod * 360f) + phase * Mathf.Rad2Deg + Angle, OrbitAxis) * orbitStart * Orbit;
            transform.localPosition = home + offset;
            transform.localRotation = Quaternion.AngleAxis(t * Spin + phase * Mathf.Rad2Deg, spinAxis) * rest;
        }
    }
}
