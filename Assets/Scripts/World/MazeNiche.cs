using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public class MazeNiche : MonoBehaviour
    {
        public const float Hearing = 3.4f, Gap = 3f;

        private static readonly Color Cold = new Color(0.45f, 0.85f, 1f);

        private Vector3 toward;
        private Light glow;
        private float nextWhisper;

        public static void Build(Transform parent, Vector3 face, Vector3 outward, Vector3 toward)
        {
            var go = new GameObject("MazeNiche");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(face, Quaternion.LookRotation(outward));
            var n = go.AddComponent<MazeNiche>();
            n.toward = toward;
            MeshKit.Part(go.transform, "Recess", MeshKit.Box(new Vector3(0.7f, 0.9f, 0.1f)), Mat.Dark, new Vector3(0f, 1.3f, 0.02f));
            MeshKit.Part(go.transform, "Skull", MeshKit.Ball(0.17f, 8, 6), Mat.Bone, new Vector3(0f, 1.3f, 0.14f), Vector3.zero, new Vector3(1f, 1.1f, 1f));
            foreach (float x in new[] { -0.06f, 0.06f })
            {
                var eye = MeshKit.Part(go.transform, "Eye", MeshKit.Ball(0.03f, 5, 4), Mat.Glow, new Vector3(x, 1.33f, 0.29f));
                ArtLibrary.SetGlow(eye.GetComponent<Renderer>(), Cold * 1.4f);
            }
            var l = new GameObject("NicheLight").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = new Vector3(0f, 1.3f, 0.6f);
            l.type = LightType.Point;
            l.color = Cold;
            l.range = 3.6f;
            l.intensity = 0.9f;
            l.shadows = LightShadows.None;
            n.glow = l;
        }

        private void Update()
        {
            var cam = ViewCamera.Current;
            if (cam == null) return;
            float d = Vector3.Distance(cam.transform.position, transform.position);
            glow.intensity = 0.9f + 0.25f * Mathf.Sin(Time.time * 2.3f + transform.position.x) + (d < Hearing ? 0.8f : 0f);
            if (d > Hearing || Time.time < nextWhisper) return;
            nextWhisper = Time.time + 3.2f;
            Sfx.Play(Sound.Whisper, transform.position + toward * Gap + Vector3.up * 1.3f, 0.9f, 0.9f + 0.2f * Mathf.PerlinNoise(transform.position.x, transform.position.z));
        }
    }
}
