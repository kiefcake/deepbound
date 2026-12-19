using UnityEngine;

namespace Deepbound.World
{
    public class SignSway : MonoBehaviour
    {
        private const float Swing = 3.2f, Gust = 5f, Stiffness = 90f, Damping = 2.2f;

        private float angle, velocity, seed;

        private void Start() => seed = Random.value * 100f;

        private void Update()
        {
            float wind = CampWeather.Now == CampWeather.Kind.Clear ? 0.6f : 1.4f;
            float t = Time.time * 0.45f + seed;
            float push = (Mathf.PerlinNoise(t, seed) - 0.5f) * Swing * wind + Mathf.Pow(Mathf.PerlinNoise(t * 0.4f, seed + 9f), 4f) * Gust * wind;
            Art.Spring.Step(ref angle, ref velocity, push, Stiffness, Damping, Time.deltaTime);
            transform.localRotation = Quaternion.Euler(angle, 0f, angle * 0.15f);
        }
    }
}
