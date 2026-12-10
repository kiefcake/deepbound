using Deepbound.Combat;
using UnityEngine;

namespace Deepbound.Art
{
    public class BoltFx : MonoBehaviour
    {
        public const float ShedRange = 24f, BurstRange = 30f, ShedEvery = 0.06f, FlameShedEvery = 0.025f;
        private const int ShedBudget = 28, FlashBudget = 3;

        public Color Color;
        public Transform Core;
        public bool Frost;
        public ProjectileKind Kind;
        private float nextShed, spin;
        private static int budgetFrame, budget, flashFrame, flashes;

        private void Start() => spin = Random.Range(0f, 360f);

        private void Update()
        {
            spin += Time.deltaTime * (Frost ? 360f : 200f);
            if (Core != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 30f + spin) * 0.12f;
                Core.localScale = Vector3.one * pulse;
                if (Frost) Core.localRotation = Quaternion.Euler(90f, 0f, spin);
            }
            if (Time.time < nextShed) return;
            nextShed = Time.time + (Kind == ProjectileKind.Firebolt ? FlameShedEvery : ShedEvery);
            if (budgetFrame != Time.frameCount) { budgetFrame = Time.frameCount; budget = ShedBudget; }
            if (budget <= 0) return;
            var cam = ViewCamera.Current;
            if (cam == null || (cam.transform.position - transform.position).sqrMagnitude > ShedRange * ShedRange) return;
            budget--;
            Shed(-transform.forward);
        }

        private void Shed(Vector3 back)
        {
            var at = transform.position;
            switch (Kind)
            {
                case ProjectileKind.Firebolt:
                    FxSprite.Billboard(Random.value < 0.5f ? "fire_01" : "flame_03", at + back * 0.12f + Random.insideUnitSphere * 0.05f,
                        back * 1.5f + Vector3.up * 0.9f + Random.insideUnitSphere * 0.4f, 0.28f, 0.34f, 0.12f, new Color(1f, 0.55f, 0.18f, 0.85f), Random.Range(-200f, 200f), 3f);
                    if (Random.value < 0.35f) Vfx.Embers(at + back * 0.1f, 1, Color, 1.4f, 0.035f, 0.5f);
                    break;
                case ProjectileKind.Frostbolt:
                    FxSprite.Billboard(FxSprite.AnySmoke, at + back * 0.2f, back * 0.6f + Random.insideUnitSphere * 0.25f, 0.5f, 0.18f, 0.42f, new Color(0.7f, 0.9f, 1f, 0.32f), Random.Range(-60f, 60f), 2f);
                    if (Random.value < 0.5f) FxSprite.Billboard("spark_01", at + Random.insideUnitSphere * 0.18f, Random.insideUnitSphere * 0.3f, 0.35f, 0.16f, 0.02f, new Color(0.85f, 0.95f, 1f, 0.9f), Random.Range(-300f, 300f));
                    break;
                case ProjectileKind.Smite:
                    FxSprite.Billboard(FxSprite.AnyStar, at + back * 0.15f + Random.insideUnitSphere * 0.08f, back * 0.4f + Vector3.up * 0.3f, 0.4f, 0.22f, 0.03f, new Color(1f, 0.92f, 0.6f, 0.9f), Random.Range(-240f, 240f));
                    break;
                case ProjectileKind.ShadowBolt:
                    FxSprite.Billboard(FxSprite.AnySmoke, at + back * 0.15f, back * 0.7f + Random.insideUnitSphere * 0.25f, 0.4f, 0.22f, 0.45f, new Color(0.3f, 0.12f, 0.45f, 0.45f), Random.Range(-90f, 90f), 2f);
                    break;
                case ProjectileKind.Spit:
                    Vfx.Spawn(MeshKit.Ball(0.5f, 6, 4), Mat.Glow, at + back * 0.1f, back * 0.5f, 0.5f, 0.07f, 0.03f, Color * 1.3f, 9f, 0.5f);
                    break;
                default:
                    if (Frost) Vfx.Embers(at + back * 0.15f + Random.insideUnitSphere * 0.06f, 1, Color * 1.2f, 0.4f, 0.025f, 0.45f);
                    else Vfx.Embers(at + back * 0.12f + Random.insideUnitSphere * 0.05f, 1, Color, 0.9f, 0.04f, 0.4f);
                    break;
            }
        }

        public static void Burst(Vector3 at, Color color)
        {
            if (!Near(at)) return;
            Flash(at, color, 2.5f, 3f);
            Vfx.Embers(at, 6, color, 3.5f, 0.04f, 0.45f);
        }

        public static void Impact(Vector3 at, ProjectileKind kind, Color color)
        {
            if (!Near(at)) return;
            switch (kind)
            {
                case ProjectileKind.Firebolt:
                    Flash(at, color, 3.2f, 4f);
                    for (int i = 0; i < 4; i++)
                        FxSprite.Billboard(i == 0 ? "flare_01" : "fire_02", at + Random.insideUnitSphere * 0.15f, Random.insideUnitSphere * 1.2f + Vector3.up * 1.1f, 0.38f,
                            i == 0 ? 0.6f : 0.35f, i == 0 ? 1.8f : 1.1f, i == 0 ? new Color(1f, 0.75f, 0.4f, 0.8f) : new Color(1f, 0.5f, 0.15f, 0.9f), Random.Range(-160f, 160f), 2.5f);
                    Vfx.Embers(at, 12, color, 4.5f, 0.05f, 0.6f);
                    FxSprite.Billboard(FxSprite.AnySmoke, at + Vector3.up * 0.3f, Vector3.up * 0.9f, 1.1f, 0.4f, 1.3f, new Color(0.18f, 0.14f, 0.12f, 0.45f), 30f, 1.2f);
                    if (Mathf.Abs(Vfx.Floor(at).y - at.y) < 0.9f) FxSprite.Scorch(at, 0.45f);
                    break;
                case ProjectileKind.Frostbolt:
                    Flash(at, color, 2.2f, 3.5f);
                    ClassFx.Snowflake(at, 0.9f, 0.4f);
                    Vfx.IceSpikes(at - Vector3.up * 0.2f, 0.55f, 7);
                    FxSprite.Billboard("circle_05", at, Vector3.zero, 0.3f, 0.3f, 1.6f, new Color(0.7f, 0.92f, 1f, 0.75f));
                    for (int i = 0; i < 3; i++)
                        FxSprite.Billboard(FxSprite.AnySmoke, at + Random.insideUnitSphere * 0.2f, Random.insideUnitSphere * 0.8f, 0.9f, 0.3f, 0.9f, new Color(0.75f, 0.9f, 1f, 0.35f), Random.Range(-40f, 40f), 1.8f);
                    Vfx.Embers(at, 8, new Color(0.8f, 0.95f, 1f), 3f, 0.03f, 0.5f);
                    break;
                case ProjectileKind.Smite:
                    Flash(at, color, 2.8f, 3.5f);
                    for (int i = 0; i < 5; i++)
                        FxSprite.Billboard(FxSprite.AnyStar, at + Random.insideUnitSphere * 0.2f, Random.onUnitSphere * 2.2f + Vector3.up, 0.45f, 0.3f, 0.05f, new Color(1f, 0.92f, 0.6f, 1f), Random.Range(-300f, 300f), 3f);
                    break;
                case ProjectileKind.ShadowBolt:
                    Flash(at, color, 2.2f, 3f);
                    FxSprite.Billboard("twirl_02", at, Vector3.zero, 0.35f, 0.5f, 1.3f, new Color(0.75f, 0.4f, 1f, 0.9f), 600f);
                    Vfx.Embers(at, 6, color, 3f, 0.04f, 0.45f);
                    break;
                case ProjectileKind.Spit:
                    for (int i = 0; i < 7; i++)
                        Vfx.Spawn(MeshKit.Ball(0.5f, 6, 4), Mat.Glow, at, Random.insideUnitSphere * 2.5f + Vector3.up * 2f, 0.55f, 0.08f, 0.03f, color * 1.3f, 9f, 0.4f);
                    FxSprite.Billboard(FxSprite.AnySmoke, at, Vector3.up * 0.5f, 0.7f, 0.3f, 0.9f, new Color(0.45f, 0.75f, 0.2f, 0.45f), 40f);
                    break;
                case ProjectileKind.Glint:
                    Flash(at, color, 2.6f, 3.5f);
                    FxSprite.Billboard("star_06", at, Vector3.zero, 0.3f, 0.55f, 1.3f, new Color(0.92f, 0.96f, 1f, 0.95f), 420f);
                    Vfx.Embers(at, 10, color, 4f, 0.03f, 0.5f);
                    break;
                default:
                    Flash(at, color, 2.5f, 3f);
                    Vfx.Embers(at, 6, color, 3.5f, 0.04f, 0.45f);
                    break;
            }
        }

        private static bool Near(Vector3 at)
        {
            var cam = ViewCamera.Current;
            return cam != null && (cam.transform.position - at).sqrMagnitude <= BurstRange * BurstRange;
        }

        private static void Flash(Vector3 at, Color color, float intensity, float range)
        {
            if (flashFrame != Time.frameCount) { flashFrame = Time.frameCount; flashes = FlashBudget; }
            if (flashes-- > 0) Vfx.Flash(at, color, intensity, range, 0.18f);
        }
    }
}
