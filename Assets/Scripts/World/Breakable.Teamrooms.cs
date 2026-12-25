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
            var frame = MeshKit.Pivot(transform, "Frame", Vector3.zero);
            foreach (float x in new[] { -1.1f, 1.1f })
            {
                PropKit.Block(frame, "Sill", new Vector3(0.5f, 0.12f, 0.8f), Mat.Wood, PropKit.DarkOak, new Vector3(x, 0.06f, 0f), default, 0.02f);
                PropKit.Block(frame, "Post", new Vector3(0.24f, 2.7f, 0.24f), Mat.Wood, PropKit.Oak, new Vector3(x, 1.47f, 0f), default, 0.025f);
                PropKit.Block(frame, "Brace", new Vector3(0.12f, 0.9f, 0.12f), Mat.Wood, PropKit.Oak * 0.9f, new Vector3(x * 0.8f, 2.25f, 0f), new Vector3(0f, 0f, x * 25f), 0.015f);
                foreach (float z in new[] { -1f, 1f })
                    PropKit.Block(frame, "Foot", new Vector3(0.1f, 0.6f, 0.1f), Mat.Wood, PropKit.Oak * 0.85f, new Vector3(x, 0.3f, z * 0.24f), new Vector3(z * 35f, 0f, 0f), 0.015f);
                PropKit.Strap(frame, "PostIron", new Vector3(x, 2.62f, 0.125f), new Vector3(x, 2.2f, 0.125f), Vector3.forward, 0.08f, 0.008f, PropKit.Iron, 2);
                PropKit.Strap(frame, "PostIron", new Vector3(x, 2.62f, -0.125f), new Vector3(x, 2.2f, -0.125f), Vector3.back, 0.08f, 0.008f, PropKit.Iron, 2);
            }
            PropKit.Block(frame, "Beam", new Vector3(2.6f, 0.26f, 0.3f), Mat.Wood, PropKit.DarkOak, new Vector3(0f, 2.82f, 0f), default, 0.03f);
            PropKit.Moulding(frame, "Cap", new Vector3(0f, 2.98f, 0.15f), Quaternion.identity, 2.7f, 0.05f, 0.06f, Mat.Wood, PropKit.DarkOak * 1.2f);
            PropKit.Block(frame, "CapBoard", new Vector3(2.7f, 0.05f, 0.36f), Mat.Wood, PropKit.DarkOak * 1.1f, new Vector3(0f, 2.97f, 0f), default, 0.01f);
            foreach (float x in new[] { -0.12f, 0.12f })
                PropKit.Block(frame, "Hanger", new Vector3(0.04f, 0.2f, 0.32f), Mat.Steel, PropKit.Iron, new Vector3(x, 2.66f, 0f), default, 0.008f);
            MeshKit.MergeParts(frame);
            bellHang = MeshKit.Pivot(transform, "BellHang", new Vector3(0f, 2.68f, 0f));
            PropKit.Put(bellHang, "Bronze", ItemKit.Lathe("wardBellShell", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.16f, -0.03f), new Vector2(0.22f, -0.12f), new Vector2(0.3f, -0.35f), new Vector2(0.4f, -0.62f), new Vector2(0.48f, -0.8f), new Vector2(0.58f, -0.98f), new Vector2(0.6f, -1.02f),
                new Vector2(0.55f, -1.06f), new Vector2(0.5f, -1.02f), new Vector2(0.04f, -0.9f),
            }, 16), Mat.Gold, bronze, Vector3.zero);
            foreach (float y in new[] { -0.15f, -0.6f, -0.9f })
                PropKit.Put(bellHang, "Band", ItemKit.Torus(y > -0.3f ? 0.235f : y > -0.7f ? 0.4f : 0.545f, 0.016f, 32, 5), Mat.Gold, bronze * 1.25f, Vector3.up * y);
            for (int i = 0; i < 8; i++)
            {
                var q = Quaternion.Euler(0f, i * 45f, 0f);
                PropKit.Put(bellHang, "Ward", PropKit.Extrude("bellWard", new[] { new Vector2(0f, 0.05f), new Vector2(0.03f, 0f), new Vector2(0f, -0.05f), new Vector2(-0.03f, 0f) }, 0.012f), Mat.Gold, bronze * 1.35f, q * new Vector3(0f, -0.75f, 0.47f), (q * Quaternion.Euler(0f, 90f, 0f)).eulerAngles);
            }
            PropKit.Put(bellHang, "Clapper", ItemKit.Orb(0.1f, 12, 8), Mat.Steel, PropKit.Iron, new Vector3(0f, -0.98f, 0f));
            PropKit.Put(bellHang, "ClapperRod", ItemKit.Tube(0.018f, 0.018f, 0.86f, 6), Mat.Steel, PropKit.Iron, new Vector3(0f, -0.96f, 0f));
            PropKit.Block(bellHang, "Yoke", new Vector3(0.5f, 0.12f, 0.2f), Mat.Wood, PropKit.DarkOak, new Vector3(0f, 0.06f, 0f), default, 0.02f);
            foreach (float x in new[] { -0.12f, 0.12f })
                PropKit.Put(bellHang, "Crown", ItemKit.Torus(0.07f, 0.02f, 12, 5, 180f), Mat.Gold, bronze, new Vector3(x * 0.5f, 0f, 0f), new Vector3(0f, 90f, 90f));
            MeshKit.MergeParts(bellHang);
        }
    }
}
