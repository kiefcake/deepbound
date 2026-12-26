using Deepbound.Enemies;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class PresenceLight : MonoBehaviour
    {
        public const float Range = 8f, Intensity = 1.1f, Ahead = 3f;
        // Back: how far short of what the camera faces the light stays. Soften 1 also stops it halfway to near things and dims it to match, so it
        // leaves no bright spot on paper or stone; 0 keeps it at full strength.
        // OnBoss: a boss stands out past the body the ray finds and lights itself, so 0.4 m short of it burns pale cloth white.
        private static readonly (float Back, float Soften) InCamp = (1f, 1f), InDungeon = (0.4f, 0f), OnBoss = (1.5f, 1f);
        private static readonly Color Warm = new Color(1f, 0.83f, 0.64f);

        private Light glow;
        private float level;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("PresenceLight");
            DontDestroyOnLoad(go);
            go.AddComponent<PresenceLight>();
        }

        private void Awake()
        {
            glow = gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = Range;
            glow.color = Warm;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
            glow.cullingMask = ~(1 << Player.NetworkPlayer.ViewModelLayerIndex);
            glow.renderMode = LightRenderMode.ForcePixel;
        }

        private void LateUpdate()
        {
            var cam = ViewCamera.Current;
            float want = 0f, near = 1f;
            if (cam != null && Player.NetworkPlayer.Local != null)
            {
                var eye = cam.transform.position;
                var fwd = cam.transform.forward;
                var hold = DungeonDirector.InLobby ? InCamp : InDungeon;
                float d = Ahead;
                if (Physics.Raycast(eye, fwd, out var hit, Ahead + OnBoss.Back, ~(1 << Player.NetworkPlayer.ViewModelLayerIndex), QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.GetComponentInParent<BossBrain>() != null) hold = OnBoss;
                    // No nearer limit than the eye: a light held further out than the thing in view sits inside it and burns it white.
                    d = Mathf.Min(Ahead, Mathf.Max(hit.distance * 0.5f * hold.Soften, hit.distance - hold.Back));
                    float gap = Mathf.Min(1f, (hit.distance - d) / hold.Back);
                    near = Mathf.Lerp(1f, gap * gap, hold.Soften);
                }
                transform.position = eye + fwd * d + Vector3.up * 0.3f;
                want = 1f;
                var layout = DungeonDirector.Layout;
                var room = layout != null && !DungeonDirector.InLobby ? layout.RoomAt(cam.transform.position) : null;
                if (room != null && room.Feature == RoomFeature.Lightless) want = 0f;

                if (DungeonDirector.InLobby) want = 0.5f;
            }
            level = Mathf.MoveTowards(level, want, Time.deltaTime * 1.5f);
            glow.intensity = Intensity * level * near;
            glow.enabled = level > 0.001f;
        }
    }
}
