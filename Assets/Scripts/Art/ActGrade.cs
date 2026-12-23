using Deepbound.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Deepbound.Art
{
    public class ActGrade : MonoBehaviour
    {
        private struct Grade
        {
            public Color Filter, Shadows, Highlights, BloomTint;
            public float Temperature, Tint, Saturation, Bloom;

            public static Grade Lerp(Grade a, Grade b, float t) => new Grade
            {
                Filter = Color.Lerp(a.Filter, b.Filter, t),
                Shadows = Color.Lerp(a.Shadows, b.Shadows, t),
                Highlights = Color.Lerp(a.Highlights, b.Highlights, t),
                BloomTint = Color.Lerp(a.BloomTint, b.BloomTint, t),
                Temperature = Mathf.Lerp(a.Temperature, b.Temperature, t),
                Tint = Mathf.Lerp(a.Tint, b.Tint, t),
                Saturation = Mathf.Lerp(a.Saturation, b.Saturation, t),
                Bloom = Mathf.Lerp(a.Bloom, b.Bloom, t),
            };
        }

        private static readonly Grade Camp = new Grade
        {
            Filter = new Color(1f, 0.95f, 0.88f), Shadows = new Color(0.32f, 0.36f, 0.5f), Highlights = new Color(0.75f, 0.55f, 0.35f),
            BloomTint = new Color(1f, 0.85f, 0.65f), Temperature = 10f, Tint = 2f, Saturation = 4f, Bloom = 1.15f,
        };

        private static readonly Grade[] Acts =
        {
            new Grade { Filter = new Color(1f, 0.97f, 0.92f), Shadows = new Color(0.3f, 0.36f, 0.48f), Highlights = new Color(0.7f, 0.55f, 0.38f),
                BloomTint = new Color(1f, 0.9f, 0.78f), Temperature = 4f, Tint = 0f, Saturation = -6f, Bloom = 1.05f },
            new Grade { Filter = new Color(0.9f, 1f, 0.97f), Shadows = new Color(0.2f, 0.45f, 0.45f), Highlights = new Color(0.55f, 0.65f, 0.5f),
                BloomTint = new Color(0.75f, 1f, 0.92f), Temperature = -12f, Tint = -8f, Saturation = -2f, Bloom = 1.1f },
            new Grade { Filter = new Color(0.92f, 0.94f, 1f), Shadows = new Color(0.3f, 0.32f, 0.6f), Highlights = new Color(0.62f, 0.6f, 0.75f),
                BloomTint = new Color(0.8f, 0.85f, 1f), Temperature = -16f, Tint = 6f, Saturation = -8f, Bloom = 1.1f },
            new Grade { Filter = new Color(1f, 0.9f, 0.88f), Shadows = new Color(0.42f, 0.24f, 0.3f), Highlights = new Color(0.8f, 0.48f, 0.36f),
                BloomTint = new Color(1f, 0.7f, 0.6f), Temperature = 6f, Tint = 10f, Saturation = 2f, Bloom = 1.15f },
            new Grade { Filter = new Color(0.94f, 0.9f, 1f), Shadows = new Color(0.34f, 0.22f, 0.55f), Highlights = new Color(0.62f, 0.45f, 0.8f),
                BloomTint = new Color(0.85f, 0.7f, 1f), Temperature = -8f, Tint = 16f, Saturation = -10f, Bloom = 1.2f },
        };

        private static readonly Grade Hell = new Grade
        {
            Filter = new Color(1f, 0.88f, 0.8f), Shadows = new Color(0.45f, 0.2f, 0.15f), Highlights = new Color(0.9f, 0.5f, 0.25f),
            BloomTint = new Color(1f, 0.7f, 0.45f), Temperature = 18f, Tint = 2f, Saturation = 6f, Bloom = 1.35f,
        };

        private const float BlendSeconds = 1.6f;

        private Volume volume;
        private ColorAdjustments color;
        private WhiteBalance balance;
        private SplitToning split;
        private Bloom bloom;
        private Grade from, to, now;
        private float blend = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("ActGrade");
            DontDestroyOnLoad(go);
            go.AddComponent<ActGrade>();
        }

        private void Awake()
        {
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            color = profile.Add<ColorAdjustments>();
            balance = profile.Add<WhiteBalance>();
            split = profile.Add<SplitToning>();
            bloom = profile.Add<Bloom>();
            color.colorFilter.overrideState = true;
            color.saturation.overrideState = true;
            balance.temperature.overrideState = true;
            balance.tint.overrideState = true;
            split.shadows.overrideState = true;
            split.highlights.overrideState = true;
            bloom.tint.overrideState = true;
            bloom.intensity.overrideState = true;
            volume.sharedProfile = profile;
            from = to = now = Acts[0];
            Apply(now);
        }

        private void OnEnable() => DungeonDirector.ArenaBuilt += OnBuilt;

        private void OnDisable() => DungeonDirector.ArenaBuilt -= OnBuilt;

        private void OnBuilt(int _)
        {
            from = now;
            to = Target();
            blend = 0f;
        }

        private static Grade Target()
        {
            if (DungeonDirector.InLobby) return Camp;
            var layout = DungeonDirector.Layout;
            if (layout == null) return Acts[0];
            var theme = DungeonTheme.ForDepth(layout.Depth);
            if (theme.Hell) return Hell;
            return Acts[Mathf.Clamp(DungeonDirector.Act(layout.Depth), 0, Acts.Length - 1)];
        }

        private void Update()
        {
            if (blend >= 1f) return;
            blend = Mathf.Min(1f, blend + Time.unscaledDeltaTime / BlendSeconds);
            now = Grade.Lerp(from, to, Mathf.SmoothStep(0f, 1f, blend));
            Apply(now);
        }

        private void Apply(Grade g)
        {
            color.colorFilter.value = g.Filter;
            color.saturation.value = g.Saturation;
            balance.temperature.value = g.Temperature;
            balance.tint.value = g.Tint;
            split.shadows.value = g.Shadows;
            split.highlights.value = g.Highlights;
            bloom.tint.value = g.BloomTint;
            bloom.intensity.value = g.Bloom;
        }
    }
}
