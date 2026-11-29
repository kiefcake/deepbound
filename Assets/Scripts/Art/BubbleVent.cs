using Deepbound.Combat;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class BubbleVent : MonoBehaviour
    {
        public const float ShowRange = 45f, ColumnHeight = 5.5f;
        private const int Bubbles = 14;
        private static readonly Color BubbleTint = new Color(0.65f, 0.85f, 0.9f);
        private static readonly Color ColumnTint = new Color(0.75f, 0.9f, 1f, 0.7f);

        private DungeonLayout.Vent vent;
        private Transform[] bubbles;
        private float[] rise;
        private Transform column, steam;
        private int shownCycle = int.MinValue, warnedCycle = int.MinValue;
        private float columnK;

        public static BubbleVent Make(Transform parent, DungeonLayout.Vent v)
        {
            var root = new GameObject("BubbleVent");
            root.transform.SetParent(parent, false);
            root.transform.position = v.At;
            var b = root.AddComponent<BubbleVent>();
            b.vent = v;
            b.Build();
            return b;
        }

        private void Build()
        {
            var grate = MeshKit.Part(transform, "VentMouth", MeshKit.Cylinder(0.55f, 0.48f, 0.05f, 12), Mat.Dark, Vector3.up * 0.01f);
            grate.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f + Random.Range(-8f, 8f);
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                MeshKit.Part(transform, "VentStone", MeshKit.Box(new Vector3(0.34f, 0.14f + Random.value * 0.08f, 0.22f)), Mat.Rubble, dir * 0.68f + Vector3.up * 0.06f, new Vector3(Random.Range(-8f, 8f), a, Random.Range(-6f, 6f)));
            }
            for (int i = 0; i < 4; i++)
            {
                var bar = MeshKit.Part(transform, "VentBar", MeshKit.Box(new Vector3(0.95f, 0.035f, 0.05f)), Mat.Steel, Vector3.up * 0.045f, new Vector3(0f, i * 45f, 0f));
                bar.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            bubbles = new Transform[Bubbles];
            rise = new float[Bubbles];
            var ball = MeshKit.Ball(0.06f, 6, 4);
            for (int i = 0; i < Bubbles; i++)
            {
                var bubble = MeshKit.Part(transform, "Bubble", ball, Mat.Glow, Vector3.zero);
                var r = bubble.GetComponent<Renderer>();
                ArtLibrary.SetGlow(r, BubbleTint * 0.4f);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bubbles[i] = bubble.transform;
                rise[i] = Random.value;
            }

            column = MeshKit.Part(transform, "Geyser", MeshKit.Cylinder(0.75f, 0.35f, 1f, 12), Mat.Water, Vector3.zero).transform;
            ArtLibrary.Tint(column.GetComponent<Renderer>(), ColumnTint);
            column.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            column.gameObject.SetActive(false);
            steam = MeshKit.Part(transform, "GeyserCore", MeshKit.Cylinder(0.4f, 0.15f, 1f, 8), Mat.Glow, Vector3.zero).transform;
            ArtLibrary.SetGlow(steam.GetComponent<Renderer>(), BubbleTint * 0.35f);
            steam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            steam.gameObject.SetActive(false);
        }

        private void Update()
        {
            var cam = ViewCamera.Current;
            bool near = cam != null && (cam.transform.position - transform.position).sqrMagnitude < ShowRange * ShowRange;
            var state = DungeonDirector.StateOf(vent);
            float surface = DungeonDirector.SheetLevel;
            float depth = Mathf.Max(0.3f, surface - vent.At.y);
            bool capped = DungeonDirector.Capped(vent.At);

            for (int i = 0; i < Bubbles; i++)
            {
                bool show = near && !capped && (state != DungeonDirector.VentState.Idle || i < 5);
                bubbles[i].gameObject.SetActive(show);
                if (!show) continue;
                float speed = state == DungeonDirector.VentState.Idle ? 0.35f : 1.4f;
                rise[i] += Time.deltaTime * speed * (0.7f + 0.3f * Mathf.Sin(i * 1.7f));
                if (rise[i] > 1f) rise[i] -= 1f;
                float wobble = i * 2.39f;
                var off = new Vector3(Mathf.Cos(wobble + rise[i] * 6f), 0f, Mathf.Sin(wobble + rise[i] * 6f)) * (0.12f + 0.35f * ((i * 0.37f) % 1f));
                bubbles[i].localPosition = off + Vector3.up * (rise[i] * depth);
                bubbles[i].localScale = Vector3.one * (0.6f + rise[i] * 0.9f);
            }

            int cycle = DungeonDirector.VentCycle(vent);
            if (state == DungeonDirector.VentState.Warn && warnedCycle != cycle && near)
            {
                warnedCycle = cycle;
                float left = DungeonDirector.VentPeriod - DungeonDirector.VentBurst - DungeonDirector.VentTime(vent);
                Telegraph.Show(new Vector3(vent.At.x, Mathf.Max(vent.At.y, surface) + 0.02f, vent.At.z), DungeonDirector.VentRadius, Mathf.Max(0.2f, left), this, Telegraph.Frost);
                Sfx.Play(Sound.Splash, transform.position + Vector3.up * depth, 0.35f, 0.6f);
            }
            if (state == DungeonDirector.VentState.Burst && shownCycle != cycle)
            {
                shownCycle = cycle;
                columnK = 1f;
                if (near)
                {
                    var top = new Vector3(vent.At.x, Mathf.Max(vent.At.y, surface), vent.At.z);
                    Vfx.Ring(top + Vector3.up * 0.04f, DungeonDirector.VentRadius * 1.6f, BubbleTint, 0.6f);
                    Vfx.Embers(top + Vector3.up * 0.5f, 16, BubbleTint, 5f, 0.08f, 0.8f);
                    Sfx.Play(Sound.Splash, top, 1f, 0.75f);
                }
            }

            columnK = Mathf.MoveTowards(columnK, 0f, Time.deltaTime / DungeonDirector.VentBurst);
            bool spout = columnK > 0f && near;
            column.gameObject.SetActive(spout);
            steam.gameObject.SetActive(spout);
            if (!spout) return;
            float rise01 = Mathf.Sin(columnK * Mathf.PI);
            float height = (depth + ColumnHeight) * Mathf.Clamp01(rise01 * 1.6f);
            column.localScale = new Vector3(1f + 0.15f * Mathf.Sin(Time.time * 30f), height, 1f + 0.15f * Mathf.Cos(Time.time * 27f));
            steam.localScale = new Vector3(1f, height * 1.05f, 1f);
        }
    }
}
