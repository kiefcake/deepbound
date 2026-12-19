using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public class CampPond : MonoBehaviour
    {
        private const int Fish = 6, Flies = 8;
        private const float ViewRange = 34f;

        private struct Swimmer
        {
            public Transform T;
            public float Phase, Speed, ScaleX, ScaleZ, Depth;
        }

        private struct Fly
        {
            public Transform T;
            public Vector3 Home;
            public float Phase, Speed;
        }

        private Vector3 centre;
        private float surface, nextRipple;
        private Swimmer[] swimmers;
        private Fly[] flies;

        public void Build(Vector3 at, float radiusX, float radiusZ, float waterY, int seed)
        {
            centre = at;
            surface = waterY;
            var rng = new System.Random(seed);
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            swimmers = new Swimmer[Fish];
            var body = MeshKit.Ball(0.5f, 8, 5);
            var tail = MeshKit.Box(new Vector3(0.01f, 0.2f, 0.16f));
            for (int i = 0; i < Fish; i++)
            {
                var fish = MeshKit.Pivot(transform, "PondFish" + i, at);
                bool koi = i % 3 == 0;
                var tint = koi ? new Color(0.85f, 0.45f, 0.2f) : new Color(0.07f, 0.1f, 0.11f);
                float length = koi ? R(0.5f, 0.7f) : R(0.3f, 0.45f);
                var b = MeshKit.Part(fish, "PondFishBody", body, Mat.Dark, Vector3.zero, default, new Vector3(length * 0.32f, 0.03f, length));
                ArtLibrary.Tint(b.GetComponent<Renderer>(), tint);
                var t = MeshKit.Part(fish, "PondFishTail", tail, Mat.Dark, new Vector3(0f, 0f, -length * 0.5f), default, new Vector3(1f, 0.3f, 1f));
                ArtLibrary.Tint(t.GetComponent<Renderer>(), tint * 0.85f);
                swimmers[i] = new Swimmer
                {
                    T = fish,
                    Phase = R(0f, 6.28f),
                    Speed = R(0.12f, 0.26f) * (i % 2 == 0 ? 1f : -1f),
                    ScaleX = radiusX * R(0.35f, 0.82f),
                    ScaleZ = radiusZ * R(0.35f, 0.82f),
                    Depth = R(0.012f, 0.02f),
                };
            }
            flies = new Fly[Flies];
            var mote = MeshKit.Ball(0.025f, 5, 3);
            for (int i = 0; i < Flies; i++)
            {
                var g = MeshKit.Part(transform, "PondFly" + i, mote, Mat.Glow, at);
                ArtLibrary.SetGlow(g.GetComponent<Renderer>(), new Color(0.75f, 1f, 0.45f) * 1.6f);
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float a = R(0f, 6.28f);
                flies[i] = new Fly { T = g.transform, Home = at + new Vector3(Mathf.Cos(a) * radiusX * R(0.5f, 1.15f), R(0.6f, 1.7f), Mathf.Sin(a) * radiusZ * R(0.5f, 1.15f)), Phase = R(0f, 6.28f), Speed = R(0.4f, 0.9f) };
            }
        }

        private void Update()
        {
            var cam = ViewCamera.Current;
            if (cam == null || (cam.transform.position - centre).sqrMagnitude > ViewRange * ViewRange) return;
            float t = Time.time;
            for (int i = 0; i < swimmers.Length; i++)
            {
                var s = swimmers[i];
                float a = s.Phase + t * s.Speed;
                var at = centre + new Vector3(Mathf.Cos(a) * s.ScaleX, surface - s.Depth, Mathf.Sin(a) * s.ScaleZ);
                var tangent = new Vector3(-Mathf.Sin(a) * s.ScaleX, 0f, Mathf.Cos(a) * s.ScaleZ) * Mathf.Sign(s.Speed);
                s.T.position = at;
                s.T.rotation = Quaternion.LookRotation(tangent.normalized) * Quaternion.Euler(0f, Mathf.Sin(t * 5f + i) * 9f, 0f);
            }
            for (int i = 0; i < flies.Length; i++)
            {
                var f = flies[i];
                float k = t * f.Speed + f.Phase;
                f.T.position = f.Home + new Vector3(Mathf.Sin(k * 1.3f) * 0.6f, Mathf.Sin(k * 2.1f) * 0.25f, Mathf.Cos(k) * 0.6f);
                f.T.localScale = Vector3.one * Mathf.Clamp01(Mathf.Sin(k * 1.7f) * 2f + 0.6f);
            }
            if (t < nextRipple) return;
            nextRipple = t + Random.Range(2.5f, 6f);
            var swimmer = swimmers[Random.Range(0, swimmers.Length)].T.position;
            Vfx.Ring(new Vector3(swimmer.x, surface, swimmer.z), Random.Range(0.25f, 0.5f), new Color(0.75f, 0.88f, 1f, 0.55f), 0.9f);
        }
    }
}
