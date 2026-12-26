using Deepbound.Art;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Combat
{
    [RequireComponent(typeof(Health))]
    public class TrainingDummy : NetworkBehaviour, ICrowdControl
    {
        private const float ResetDelay = 2.5f;

        private Health health;
        private Transform body;
        private float lastHit = -100f;
        private float wobble;

        private void Awake() => health = GetComponent<Health>();

        public override void OnNetworkSpawn()
        {
            BuildVisual();
            health.Hurt += _ => wobble = 1f;

            if (!IsServer) return;
            health.ServerSetMax(5000f, refill: true);
            health.DamagedServer += (_, __) => lastHit = Time.time;
        }

        private void Update()
        {
            wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime * 2.2f);
            if (body != null) body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 22f) * 14f * wobble, 0f, Mathf.Cos(Time.time * 17f) * 8f * wobble);

            if (IsServer && Time.time - lastHit > ResetDelay && health.Current.Value < health.Max.Value)
            {
                health.ServerSetFraction(1f);
            }
        }

        public void ServerStun(float seconds) { }
        public void ServerTaunt(Health taunter, float seconds) { }
        public void ServerKnockback(Vector3 velocity) => wobble = 1f;

        private void BuildVisual()
        {
            World.CampKit.DummyStand(transform);
            body = MeshKit.Pivot(transform, "Body", new Vector3(0f, 0.9f, 0f));
            World.CampKit.DummyBody(body);
        }
    }
}
