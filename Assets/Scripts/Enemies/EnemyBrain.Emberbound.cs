using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public const float EmberStep = 1.6f, EmberRadius = 1.15f, EmberSeconds = 4.5f, EmberShare = 0.22f;
        private struct EmberPatch { public Vector3 At; public float Until; }
        private readonly List<EmberPatch> emberPatches = new List<EmberPatch>();
        private Vector3 lastEmberAt = new Vector3(float.MaxValue, 0f, 0f);
        private float nextEmberTick;

        public int EmberPatchCount => emberPatches.Count;

        private void ServerTickEmberbound()
        {
            if (AffixKind == EliteAffix.Emberbound && !IsDead)
            {
                var at = transform.position;
                var d = at - lastEmberAt; d.y = 0f;
                if (lastEmberAt.x == float.MaxValue) lastEmberAt = at;
                else if (d.magnitude >= EmberStep * (health.Chilled.Value ? 2f : 1f))
                {
                    lastEmberAt = at;
                    ServerDropEmber(at);
                }
            }
            if (emberPatches.Count == 0 || Time.time < nextEmberTick) return;
            nextEmberTick = Time.time + 0.5f;
            float hit = damage * EmberShare;
            for (int i = emberPatches.Count - 1; i >= 0; i--)
            {
                if (Time.time > emberPatches[i].Until) { emberPatches.RemoveAt(i); continue; }
                foreach (var v in CombatQuery.Circle(emberPatches[i].At, EmberRadius, Team.Players))
                    if (v != null && v.IsAlive) v.Tag("Emberbound").ServerDamage(hit, emberPatches[i].At + Vector3.up * 0.2f, NetworkObjectId);
            }
        }

        public void ServerDropEmber(Vector3 at)
        {
            emberPatches.Add(new EmberPatch { At = at, Until = Time.time + EmberSeconds });
            EmberPatchRpc(at, EmberSeconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void EmberPatchRpc(Vector3 at, float seconds)
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("EmberPatch");
            go.transform.position = Vfx.Floor(at) + Vector3.up * 0.05f;
            go.AddComponent<EmberPatchFx>().Init(EmberRadius, seconds);
        }
    }
}
