using UnityEngine;

namespace Deepbound.Art
{
    public class SpriteGlow : MonoBehaviour
    {
        public const float PulseHz = 22f;

        private float size, spin, pulse, angle;

        public static SpriteGlow Attach(Transform parent, string sprite, Vector3 local, float size, Color color, float spin = 0f, float pulse = 0f)
        {
            if (Application.isBatchMode) return null;
            var go = MeshKit.Part(parent, "Sprite_" + sprite, FxSprite.QuadMesh, "Fx_" + sprite, local);
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ArtLibrary.Tint(r, color);
            var g = go.AddComponent<SpriteGlow>();
            g.size = size;
            g.spin = spin;
            g.pulse = pulse;
            g.angle = Random.Range(0f, 360f);
            go.transform.localScale = Vector3.one * size;
            return g;
        }

        private void LateUpdate()
        {
            var cam = ViewCamera.Current;
            if (cam == null) return;
            angle += spin * Time.deltaTime;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position) * Quaternion.Euler(0f, 0f, angle);
            if (pulse > 0f) transform.localScale = Vector3.one * size * (1f + pulse * Mathf.Sin(Time.time * PulseHz + angle));
        }
    }
}
