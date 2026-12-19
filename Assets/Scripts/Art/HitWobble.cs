using Deepbound.Combat;
using UnityEngine;

namespace Deepbound.Art
{
    public class HitWobble : MonoBehaviour
    {
        private const float Stiffness = 260f, Damping = 9f, Rest = 0.02f;

        private Health health;
        private Quaternion home;
        private Vector3 axis = Vector3.right;
        private float angle, velocity;

        private void Awake()
        {
            health = GetComponent<Health>();
            home = transform.localRotation;
            health.Hurt += OnHurt;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (health != null) health.Hurt -= OnHurt;
        }

        private void OnHurt(float lost)
        {
            var flat = Random.insideUnitCircle.normalized;
            axis = new Vector3(flat.x, 0f, flat.y);
            velocity += Mathf.Clamp(lost, 4f, 20f) * 4f;
            enabled = true;
        }

        private void Update()
        {
            Spring.Step(ref angle, ref velocity, 0f, Stiffness, Damping, Time.deltaTime);
            if (Mathf.Abs(angle) < Rest && Mathf.Abs(velocity) < Rest * 10f)
            {
                angle = velocity = 0f;
                transform.localRotation = home;
                enabled = false;
                return;
            }
            transform.localRotation = home * Quaternion.AngleAxis(angle, axis);
        }
    }
}
