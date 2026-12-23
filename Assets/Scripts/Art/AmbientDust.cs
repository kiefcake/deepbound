using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class AmbientDust : MonoBehaviour
    {
        private const float Interval = 0.11f, Near = 1.5f, Far = 7f;
        private float next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("AmbientDust");
            DontDestroyOnLoad(go);
            go.AddComponent<AmbientDust>();
        }

        private void Update()
        {
            if (Time.time < next) return;
            next = Time.time + Interval;
            var cam = ViewCamera.Current;
            var layout = DungeonDirector.Layout;
            if (cam == null || layout == null || DungeonDirector.InLobby || UI.Settings.GraphicsQuality == 0) return;
            var theme = DungeonTheme.ForDepth(layout.Depth);
            var t = cam.transform;
            var dir = Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(-45f, 45f), 0f) * t.forward;
            var at = t.position + dir * Random.Range(Near, Far) + Vector3.down * Random.Range(-0.4f, 0.9f);
            Vfx.Dust(at, theme.TorchColor * 0.32f);
        }
    }
}
