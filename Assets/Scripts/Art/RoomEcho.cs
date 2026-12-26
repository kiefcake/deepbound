using Deepbound.Player;
using UnityEngine;

namespace Deepbound.Art
{
    public class RoomEcho : MonoBehaviour
    {
        public const float FadeNear = 6.5f, ReturnFar = 15f, ReturnAfter = 25f, FadeSeconds = 0.9f, Opacity = 0.3f;
        public enum Pose { Pray, Slump, Bow, Point, Salute }

        private HumanoidRig rig;
        private Renderer[] parts;
        private Color tint;
        private Pose pose;
        private float shown = 1f, hiddenAt = -100f, seed;
        private bool leaving;

        public bool Visible => shown > 0.01f;

        public static RoomEcho Make(Transform parent, Vector3 at, float yaw, int build, Pose pose, Color tint)
        {
            var root = new GameObject("RoomEcho");
            root.transform.SetParent(parent, false);
            root.transform.position = at;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var faint = new Color(0.4f, 0.55f, 0.7f);
            HumanoidRig rig = (build % 5) switch
            {
                0 => CharacterArt.BuildKnight(root.transform, faint),
                1 => CharacterArt.BuildMage(root.transform, faint),
                2 => CharacterArt.BuildCleric(root.transform, faint),
                3 => CharacterArt.BuildRogue(root.transform, faint),
                _ => CharacterArt.BuildRanger(root.transform, faint),
            };
            var veil = ArtLibrary.Get(Mat.Telegraph);
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
            {
                if (veil != null) r.sharedMaterial = veil;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            MeshKit.MergeRig(rig);
            RigLod.Build(rig);
            var echo = root.AddComponent<RoomEcho>();
            echo.rig = rig;
            echo.parts = rig.GetComponentsInChildren<Renderer>(true);
            echo.tint = tint;
            echo.pose = pose;
            echo.seed = Random.value * 20f;
            echo.Hold();
            echo.Paint(1f);
            return echo;
        }

        private Emote EmoteFor => pose switch
        {
            Pose.Pray => Emote.Kneel,
            Pose.Slump => Emote.Sit,
            Pose.Bow => Emote.Bow,
            Pose.Point => Emote.Point,
            _ => Emote.Salute,
        };

        private void Hold()
        {
            if (rig == null) return;
            if (!rig.Emoting) rig.PlayEmote(EmoteFor, pose == Pose.Bow ? 4f : 600f);
        }

        private void Paint(float k)
        {
            float flick = 0.7f + 0.3f * Mathf.PerlinNoise(Time.time * 1.3f, seed);
            var c = new Color(tint.r, tint.g, tint.b, Opacity * k * flick);
            foreach (var r in parts) if (r != null) ArtLibrary.Tint(r, c);
        }

        private void SetShown(bool on)
        {
            foreach (var r in parts) if (r != null) r.enabled = on;
        }

        private void Update()
        {
            var cam = ViewCamera.Current;
            if (cam == null || NetworkPlayer.Local == null) return;
            float d = Vector3.Distance(cam.transform.position, transform.position + Vector3.up);
            if (shown >= 1f && !leaving && d < FadeNear)
            {
                leaving = true;
                Vfx.Embers(transform.position + Vector3.up * 1f, 18, tint, 1.6f, 0.05f, 1.2f);
                Sfx.Play(Sound.Whisper, transform.position + Vector3.up * 1.4f, 0.55f, 0.85f);
            }
            if (leaving)
            {
                shown = Mathf.MoveTowards(shown, 0f, Time.deltaTime / FadeSeconds);
                if (shown <= 0f) { leaving = false; hiddenAt = Time.time; SetShown(false); }
            }
            else if (shown <= 0f && d > ReturnFar && Time.time - hiddenAt > ReturnAfter)
            {
                SetShown(true);
                shown = 0.001f;
            }
            else if (shown > 0f && shown < 1f) shown = Mathf.MoveTowards(shown, 1f, Time.deltaTime / (FadeSeconds * 2f));
            if (shown <= 0f) return;
            Hold();
            Paint(shown);
        }
    }
}
