using System.Collections.Generic;
using Deepbound.Classes;
using Deepbound.Combat;
using UnityEngine;

namespace Deepbound.Art
{
    public class PitDrop : MonoBehaviour
    {
        private const float SinkSeconds = 0.3f, RiseSeconds = 0.45f, BossDepthShare = 0.4f;

        private struct Sinker
        {
            public Transform Body;
            public Vector3 Rest;
            public float Depth, Seconds;
        }

        private readonly List<Sinker> sinkers = new List<Sinker>();
        private float born;

        public static void Open(Vector3 at, float radius, float seconds, float bossSeconds)
        {
            var go = new GameObject("PitDrop");
            go.transform.position = at;
            var drop = go.AddComponent<PitDrop>();
            drop.born = Time.time;
            foreach (var h in CombatQuery.Circle(at, radius * 0.95f, Team.Enemies)) drop.Add(h, seconds, bossSeconds);
            Destroy(go, seconds + 0.1f);
        }

        private void Add(Health h, float seconds, float bossSeconds)
        {
            bool boss = AbilityKit.IsBoss(h);
            float depth = Mathf.Clamp(h.CenterHeight * 2.2f, 1.4f, 4f) * (boss ? BossDepthShare : 1f);
            float stay = boss ? bossSeconds : seconds;
            var rig = h.GetComponentInChildren<HumanoidRig>();
            if (rig != null && rig.transform != h.transform)
            {
                Track(rig.transform, depth, stay);
                return;
            }
            foreach (Transform child in h.transform)
                if (child.GetComponentInChildren<Renderer>() != null) Track(child, depth, stay);
        }

        private void Track(Transform body, float depth, float seconds) => sinkers.Add(new Sinker { Body = body, Rest = body.localPosition, Depth = depth, Seconds = seconds });

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        private void Update()
        {
            float t = Time.time - born;
            foreach (var s in sinkers)
            {
                if (s.Body == null) continue;
                float k = Mathf.Min(Smooth(t / SinkSeconds), 1f - Smooth((t - (s.Seconds - RiseSeconds)) / RiseSeconds));
                s.Body.localPosition = s.Rest + s.Body.parent.InverseTransformVector(Vector3.down * s.Depth * k);
            }
        }

        private void OnDestroy()
        {
            foreach (var s in sinkers)
                if (s.Body != null) s.Body.localPosition = s.Rest;
        }
    }
}
