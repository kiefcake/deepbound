using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class UndertowLane : MonoBehaviour
    {
        public const float ShowRange = 40f, ArmLength = 0.32f, ArmAngle = 32f, ChevronsPerMetre = 0.55f, FoamGlow = 0.16f;
        private static readonly Color Foam = new Color(0.62f, 0.82f, 0.8f);
        private static readonly Color Band = new Color(0.16f, 0.34f, 0.36f, 0.42f);

        private Vector3 from, axis, side;
        private float length, width;
        private Transform band;
        private Transform[] streaks;
        private float[] along, across;

        public static UndertowLane Make(Transform parent, DungeonLayout.Current c)
        {
            var root = new GameObject("UndertowLane");
            root.transform.SetParent(parent, false);
            var lane = root.AddComponent<UndertowLane>();
            lane.Build(c);
            return lane;
        }

        private void Build(DungeonLayout.Current c)
        {
            from = c.From;
            axis = c.To - c.From;
            axis.y = 0f;
            length = axis.magnitude;
            axis /= Mathf.Max(0.01f, length);
            side = new Vector3(-axis.z, 0f, axis.x);
            width = c.Width;
            transform.position = from;
            transform.rotation = Quaternion.LookRotation(axis);

            band = MeshKit.Part(transform, "UndertowBand", MeshKit.Box(new Vector3(width, 0.004f, length)), Mat.Water, new Vector3(0f, 0f, length / 2f)).transform;
            var br = band.GetComponent<Renderer>();
            ArtLibrary.Tint(br, Band);
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            int n = Mathf.Max(4, Mathf.RoundToInt(length * width * ChevronsPerMetre));
            streaks = new Transform[n];
            along = new float[n];
            across = new float[n];
            var arm = MeshKit.Box(new Vector3(0.04f, 0.004f, ArmLength));
            for (int i = 0; i < n; i++)
            {
                var chevron = MeshKit.Pivot(transform, "Chevron", Vector3.zero);
                var glow = Foam * (FoamGlow * Random.Range(0.7f, 1.2f));
                foreach (float sgn in new[] { -1f, 1f })
                {
                    float rad = ArmAngle * Mathf.Deg2Rad;
                    var mid = new Vector3(sgn * Mathf.Sin(rad), 0f, -Mathf.Cos(rad)) * (ArmLength * 0.5f);
                    var part = MeshKit.Part(chevron, "Arm", arm, Mat.Glow, mid, new Vector3(0f, -sgn * ArmAngle, 0f));
                    var r = part.GetComponent<Renderer>();
                    ArtLibrary.SetGlow(r, glow);
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                streaks[i] = chevron;
                along[i] = Random.value * length;
                across[i] = (Random.value - 0.5f) * (width - 0.6f);
            }
        }

        private void Update()
        {
            var cam = ViewCamera.Current;
            float level = DungeonDirector.SheetLevel;
            bool live = !DungeonDirector.Drained && level > -1f;
            bool near = cam != null && DistanceTo(cam.transform.position) < ShowRange;
            band.gameObject.SetActive(live);
            var p = transform.position;
            p.y = level + 0.012f;
            transform.position = p;
            foreach (var s in streaks) s.gameObject.SetActive(live && near);
            if (!live || !near) return;

            float speed = DungeonDirector.CurrentSpeed * (DungeonDirector.TideHigh ? DungeonDirector.CurrentTideBoost : 1f) * 1.3f;
            for (int i = 0; i < streaks.Length; i++)
            {
                along[i] += speed * Time.deltaTime * (0.8f + 0.4f * ((i * 0.618f) % 1f));
                if (along[i] > length)
                {
                    along[i] -= length;
                    across[i] = (Random.value - 0.5f) * (width - 0.6f);
                }
                float edge = Mathf.Clamp01(Mathf.Min(along[i], length - along[i]) / 1.5f);
                streaks[i].localPosition = new Vector3(across[i], 0.004f, along[i]);
                streaks[i].localScale = Vector3.one * Mathf.Max(0.05f, edge * (0.7f + 0.5f * ((i * 0.381f) % 1f)));
            }
        }

        private float DistanceTo(Vector3 p)
        {
            var rel = p - from;
            rel.y = 0f;
            float t = Mathf.Clamp(Vector3.Dot(rel, axis), 0f, length);
            return (rel - axis * t).magnitude;
        }
    }
}
