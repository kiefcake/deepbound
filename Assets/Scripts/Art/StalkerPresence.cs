using System.Collections.Generic;
using Deepbound.Enemies;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class StalkerPresence : MonoBehaviour
    {
        public const float DroneRange = 36f, DroneEvery = 1.7f, StepEvery = 0.85f, GutterRange = 11f, GutterFloor = 0.12f;

        private readonly List<Torch> guttered = new List<Torch>();
        private EnemyBrain brain;
        private Vector3 last;
        private float nextDrone, nextStep, moved;

        public void Init(EnemyBrain owner)
        {
            brain = owner;
            last = transform.position;
            nextDrone = Time.time + 0.5f;
        }

        private void Update()
        {
            if (brain == null || brain.IsDead) { Release(true); return; }
            var cam = ViewCamera.Current;
            var at = transform.position;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            moved = Mathf.Lerp(moved, (at - last).magnitude / dt, 1f - Mathf.Exp(-dt * 6f));
            last = at;
            if (cam != null)
            {
                float d = Vector3.Distance(cam.transform.position, at);
                float near = Mathf.Clamp01(1f - d / DroneRange);
                if (Time.time >= nextDrone && near > 0f)
                {
                    nextDrone = Time.time + DroneEvery;
                    Sfx.Play(Sound.Growl, at + Vector3.up * 1.2f, 0.08f + 0.6f * near * near, 0.3f + 0.08f * near);
                }
                if (Time.time >= nextStep && moved > 0.8f && near > 0f)
                {
                    nextStep = Time.time + StepEvery / Mathf.Clamp(moved / 3f, 0.6f, 1.6f);
                    Sfx.Play(Sound.Chain, at + Vector3.up * 0.1f, 0.12f + 0.4f * near, 0.35f);
                    Sfx.Play(Sound.Thud, at + Vector3.up * 0.1f, 0.15f + 0.45f * near, 0.5f);
                }
            }
            Gutter(at);
        }

        private void Gutter(Vector3 at)
        {
            foreach (var t in Torch.All)
            {
                if (t == null || (t.transform.position - at).sqrMagnitude > GutterRange * GutterRange) continue;
                if (!guttered.Contains(t)) guttered.Add(t);
                t.Dim = Mathf.MoveTowards(t.Dim, GutterFloor + 0.12f * Mathf.PerlinNoise(Time.time * 6f, t.GetInstanceID() * 0.01f), Time.deltaTime * 2f);
            }
            Release(false);
        }

        private void Release(bool all)
        {
            for (int i = guttered.Count - 1; i >= 0; i--)
            {
                var t = guttered[i];
                if (t == null) { guttered.RemoveAt(i); continue; }
                if (!all && (t.transform.position - transform.position).sqrMagnitude <= GutterRange * GutterRange) continue;
                t.Dim = Mathf.MoveTowards(t.Dim, 1f, Time.deltaTime * (all ? 1.5f : 0.8f));
                if (t.Dim >= 1f) guttered.RemoveAt(i);
            }
        }

        private void OnDestroy()
        {
            foreach (var t in guttered) if (t != null) t.Dim = 1f;
        }
    }
}
