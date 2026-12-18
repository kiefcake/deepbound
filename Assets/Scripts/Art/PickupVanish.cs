using Deepbound.Player;
using UnityEngine;

namespace Deepbound.Art
{
    public class PickupVanish : MonoBehaviour
    {
        private const float Seconds = 0.24f, Reach = 3.5f;
        private Transform target;
        private Vector3 from, scale;
        private float start;

        public static void Play(Transform visual)
        {
            if (visual == null) return;
            Transform best = null;
            float bestSq = Reach * Reach;
            foreach (var pl in PlayerLife.All)
            {
                if (pl == null) continue;
                float sq = (pl.transform.position - visual.position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = pl.transform; }
            }
            if (best == null) return;
            visual.SetParent(null, true);
            var v = visual.gameObject.AddComponent<PickupVanish>();
            v.target = best;
            v.from = visual.position;
            v.scale = visual.localScale;
            v.start = Time.time;
        }

        private void LateUpdate()
        {
            float t = (Time.time - start) / Seconds;
            if (t >= 1f || target == null) { Destroy(gameObject); return; }
            float k = t * t;
            transform.position = Vector3.Lerp(from, target.position + Vector3.up * 1.1f, k) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.35f;
            transform.localScale = scale * (1f - k * 0.9f);
            transform.Rotate(0f, 720f * Time.deltaTime, 0f, Space.World);
        }
    }
}
