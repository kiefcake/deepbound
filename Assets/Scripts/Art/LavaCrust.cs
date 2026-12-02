using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class LavaCrust : MonoBehaviour
    {
        private static readonly Color Basalt = new Color(0.2f, 0.17f, 0.16f);
        private static readonly Color Rim = new Color(0.32f, 0.27f, 0.25f);
        private static readonly Color SeamCold = new Color(0.9f, 0.3f, 0.06f);
        private static readonly Color SeamHot = new Color(1f, 0.55f, 0.12f);

        private double until;
        private float radius, restY;
        private bool melting;
        private Renderer[] seams;

        public static LavaCrust Make(Transform parent, Vector3 centre, float radius, double until)
        {
            var root = new GameObject("LavaCrust");
            root.transform.SetParent(parent, true);
            root.transform.position = centre + Vector3.down * (DungeonDirector.CrustThickness - 0.05f);
            var crust = root.AddComponent<LavaCrust>();
            crust.until = until;
            crust.radius = radius;
            crust.restY = root.transform.position.y;

            var slab = MeshKit.Cylinder(radius, radius * 0.9f, DungeonDirector.CrustThickness, 18);
            var top = MeshKit.Part(root.transform, "Crust", slab, Mat.Rubble, Vector3.zero);
            ArtLibrary.Tint(top.GetComponent<Renderer>(), Basalt);
            var lip = MeshKit.Part(root.transform, "CrustLip", MeshKit.Cylinder(radius * 1.04f, radius * 0.86f, DungeonDirector.CrustThickness * 0.6f, 18), Mat.Rubble, Vector3.zero);
            ArtLibrary.Tint(lip.GetComponent<Renderer>(), Rim);
            var collider = root.AddComponent<MeshCollider>();
            collider.sharedMesh = slab;
            collider.convex = true;

            int count = 6 + Mathf.RoundToInt(radius * 1.6f);
            crust.seams = new Renderer[count];
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0f, 360f);
                float length = radius * Random.Range(0.4f, 0.95f);
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                var line = MeshKit.Part(root.transform, "Seam", MeshKit.Box(new Vector3(0.04f, 0.005f, length)), Mat.Glow,
                    dir * (length * 0.5f) + Vector3.up * (DungeonDirector.CrustThickness + 0.003f), new Vector3(0f, a, 0f));
                crust.seams[i] = line.GetComponent<Renderer>();
                ArtLibrary.SetGlow(crust.seams[i], SeamCold * 0.15f);
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var steam = new Color(0.85f, 0.85f, 0.88f);
            for (int i = 0; i < 3; i++) Vfx.Smoke(centre + Random.insideUnitSphere * radius * 0.5f + Vector3.up * 0.3f, 3, 0.7f, 1.8f);
            Vfx.Ring(centre + Vector3.up * 0.05f, radius, steam, 0.5f);
            Sfx.Play(Sound.Frost, centre, 1f, 0.7f);
            Sfx.Play(Sound.Fire, centre, 0.7f, 0.5f);
            return crust;
        }

        private void Update()
        {
            float left = (float)(until - DungeonDirector.ClockNow);
            if (left <= 0f)
            {
                Vfx.Embers(transform.position + Vector3.up * 0.2f, 14, SeamHot, 3f, 0.05f, 0.8f);
                Sfx.Play(Sound.Fire, transform.position, 0.8f, 0.8f);
                Destroy(gameObject);
                return;
            }
            if (left > DungeonDirector.CrustMelt) return;
            if (!melting)
            {
                melting = true;
                Sfx.Play(Sound.Fire, transform.position, 0.5f, 0.6f);
            }
            float k = 1f - left / DungeonDirector.CrustMelt;
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * (6f + 10f * k));
            var glow = Color.Lerp(SeamCold * 0.15f, SeamHot * 0.9f, k * pulse);
            foreach (var s in seams) if (s != null) ArtLibrary.SetGlow(s, glow);
            var p = transform.position;
            p.y = restY - k * 0.08f;
            transform.position = p;
        }
    }
}
