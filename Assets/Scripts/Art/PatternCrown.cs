using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Enemies;
using UnityEngine;

namespace Deepbound.Art
{
    // The shots a pattern is about to loose, hanging where they will start from while it is told.
    public class PatternCrown : MonoBehaviour
    {
        private const float Bob = 0.05f;

        private readonly List<Transform> shots = new List<Transform>();
        private readonly List<Vector3> homes = new List<Vector3>();
        private ProjectileKind kind;
        private float bornAt, growth, until;

        public void Raise(ProjectileKind shot, List<PatternShot> from, float tell, float hold)
        {
            Drop();
            kind = shot;
            bornAt = Time.time;
            growth = tell * 0.8f;
            until = Time.time + tell + hold;
            foreach (var s in from)
            {
                var t = PatternShotArt.Take(kind);
                t.SetPositionAndRotation(s.Origin, Quaternion.LookRotation(s.Direction));
                t.localScale = Vector3.zero;
                shots.Add(t);
                homes.Add(s.Origin);
            }
            enabled = true;
        }

        public void PointNext(Vector3 direction)
        {
            if (shots.Count > 0 && shots[0] != null) shots[0].rotation = Quaternion.LookRotation(direction);
        }

        public void Spend(int count)
        {
            for (int i = 0; i < count && shots.Count > 0; i++)
            {
                PatternShotArt.Return(kind, shots[0]);
                shots.RemoveAt(0);
                homes.RemoveAt(0);
            }
        }

        public void Drop()
        {
            Spend(shots.Count);
            enabled = false;
        }

        private void Update()
        {
            if (Time.time >= until) { Drop(); return; }
            float size = Mathf.SmoothStep(0f, 1f, (Time.time - bornAt) / growth);
            for (int i = 0; i < shots.Count; i++)
            {
                if (shots[i] == null) continue;
                shots[i].localScale = Vector3.one * size;
                shots[i].position = homes[i] + Vector3.up * (Mathf.Sin(Time.time * 5f + i) * Bob);
            }
        }

        private void OnDestroy() => Spend(shots.Count);
    }
}
