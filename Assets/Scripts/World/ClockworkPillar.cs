using Deepbound.Art;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class ClockworkPillar : MonoBehaviour
    {
        private int index;
        private Transform arms;
        private Renderer[] edges;
        private float lastWhoosh;
        private bool wasSweeping;

        public static double Clock => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening ? NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;

        public static void Build(Transform parent, Vector3 floor, int index)
        {
            var go = new GameObject("ClockworkPillar" + index);
            go.transform.SetParent(parent, false);
            go.transform.position = floor + Vector3.up * 0.9f;
            var p = go.AddComponent<ClockworkPillar>();
            p.index = index;
            MeshKit.Part(go.transform, "Hub", MeshKit.Cylinder(0.5f, 0.5f, 0.3f, 12), Mat.Gold, Vector3.zero);
            p.arms = MeshKit.Pivot(go.transform, "Arms", Vector3.zero);
            p.edges = new Renderer[2];
            for (int a = 0; a < 2; a++)
            {
                float s = a == 0 ? 1f : -1f;
                MeshKit.Part(p.arms, "Bar", MeshKit.Box(new Vector3(0.14f, 0.16f, ClockworkHall.Reach)), Mat.Steel, new Vector3(0f, 0f, s * ClockworkHall.Reach / 2f));
                var edge = MeshKit.Part(p.arms, "Edge", MeshKit.Box(new Vector3(0.3f, 0.05f, ClockworkHall.Reach - 0.3f)), Mat.Glow, new Vector3(0f, -0.1f, s * (ClockworkHall.Reach / 2f + 0.1f)));
                p.edges[a] = edge.GetComponent<Renderer>();
                for (int t = 0; t < 4; t++)
                    MeshKit.Part(p.arms, "Tooth", MeshKit.Box(new Vector3(0.08f, 0.3f, 0.18f)), Mat.Steel, new Vector3(0f, -0.12f, s * (0.6f + t * 0.5f)));
            }
        }

        private void Update()
        {
            double now = Clock;
            arms.localRotation = Quaternion.Euler(0f, ClockworkHall.Angle(index, now), 0f);
            bool sweeping = ClockworkHall.Sweeping(index, now);
            var tint = sweeping ? new Color(1f, 0.25f, 0.1f) * 1.4f : ClockworkHall.Warning(index, now) ? new Color(1f, 0.6f, 0.15f) * (0.8f + 0.6f * Mathf.Sin(Time.time * 30f)) : new Color(0.25f, 0.2f, 0.15f);
            foreach (var e in edges) ArtLibrary.SetGlow(e, tint);
            if (sweeping && !wasSweeping && Time.time - lastWhoosh > 0.4f)
            {
                lastWhoosh = Time.time;
                var cam = ViewCamera.Current;
                if (cam != null && Vector3.Distance(cam.transform.position, transform.position) < 22f) Sfx.Play(Sound.Swing, transform.position, 0.6f, 0.5f);
            }
            wasSweeping = sweeping;
        }
    }
}
