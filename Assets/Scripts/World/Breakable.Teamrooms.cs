using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public partial class Breakable
    {
        private Transform bellHang;
        private float ringAt = -100f;

        private void SetUpWardBell()
        {
            if (TryGetComponent<CapsuleCollider>(out var cap))
            {
                cap.radius = 0.6f;
                cap.height = 1.3f;
                cap.center = new Vector3(0f, 2.05f, 0f);
                health.InvalidateBody();
            }
            Cage.OnValueChanged += (_, __) => ringAt = Time.time;
        }

        private void TickWardBell()
        {
            if (bellHang == null) return;
            float t = Time.time - ringAt;
            float amp = t < 16f ? 24f * Mathf.Exp(-t * 0.4f) : 0f;
            float idle = Mathf.Sin(Time.time * 0.9f + transform.position.x) * 0.6f;
            bellHang.localRotation = Quaternion.Euler(Mathf.Sin(t * 5.2f) * amp + idle, 0f, Mathf.Sin(t * 3.1f) * amp * 0.25f);
        }

        private void BuildWardBell()
        {
            var bronze = new Color(0.55f, 0.42f, 0.2f);
            foreach (float x in new[] { -1.1f, 1.1f })
            {
                MeshKit.Part(transform, "Post", MeshKit.Box(new Vector3(0.24f, 2.8f, 0.24f)), Mat.Wood, new Vector3(x, 1.4f, 0f));
                MeshKit.Part(transform, "Brace", MeshKit.Box(new Vector3(0.12f, 0.9f, 0.12f)), Mat.Wood, new Vector3(x * 0.8f, 2.25f, 0f), new Vector3(0f, 0f, x * 25f));
            }
            MeshKit.Part(transform, "Beam", MeshKit.Box(new Vector3(2.6f, 0.26f, 0.3f)), Mat.Wood, new Vector3(0f, 2.8f, 0f));
            bellHang = MeshKit.Pivot(transform, "BellHang", new Vector3(0f, 2.68f, 0f));
            var shell = MeshKit.Part(bellHang, "Bronze", MeshKit.Lathe("wardBell", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.16f, -0.03f), new Vector2(0.3f, -0.35f), new Vector2(0.48f, -0.8f), new Vector2(0.58f, -1.0f), new Vector2(0.52f, -1.06f), new Vector2(0.04f, -0.9f),
            }, 16), Mat.Gold, Vector3.zero);
            ArtLibrary.Tint(shell.GetComponent<Renderer>(), bronze);
            MeshKit.Part(bellHang, "Band", MeshKit.Cylinder(0.5f, 0.5f, 0.07f, 16), Mat.Steel, new Vector3(0f, -0.62f, 0f));
            MeshKit.Part(bellHang, "Clapper", MeshKit.Ball(0.1f, 6, 4), Mat.Steel, new Vector3(0f, -0.98f, 0f));
            MeshKit.Part(bellHang, "Yoke", MeshKit.Box(new Vector3(0.5f, 0.12f, 0.2f)), Mat.Steel, new Vector3(0f, 0.04f, 0f));
        }
    }
}
