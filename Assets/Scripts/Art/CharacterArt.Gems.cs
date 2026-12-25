using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private const float GemRadius = 0.014f;

        private static WeakPoint SetGem(Transform parent, Vector3 at, Vector3 facing, float hitRadius, Color glow, Color metal, bool brooch = true)
        {
            var rot = Quaternion.FromToRotation(Vector3.up, facing.normalized);
            var weak = WeakPoint.Add(parent, at, hitRadius, glow);
            weak.transform.localRotation = rot;
            weak.GetComponent<MeshFilter>().sharedMesh = ItemKit.Gem(GemRadius, GemRadius * 1.3f, 8);
            GemSetting(parent, at, rot, metal, brooch);
            return weak;
        }

        private static Renderer Brooch(Transform parent, Vector3 at, Vector3 facing, Color glow, Color metal)
        {
            var mount = GemSetting(parent, at, Quaternion.FromToRotation(Vector3.up, facing.normalized), metal, true);
            return Lit(mount, "BroochGem", ItemKit.Gem(GemRadius, GemRadius * 1.3f, 8), glow, Vector3.zero).GetComponent<Renderer>();
        }

        private static Transform GemSetting(Transform parent, Vector3 at, Quaternion rot, Color metal, bool brooch)
        {
            var mount = MeshKit.Pivot(parent, "GemMount", at, rot.eulerAngles);
            Tinted(mount, "GemBezel", ItemKit.Torus(GemRadius * 1.08f, GemRadius * 0.28f, 16, 5), Mat.Gold, metal, new Vector3(0f, -GemRadius * 0.15f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Tinted(mount, "GemProng", BeastKit.Claw(GemRadius * 0.7f, GemRadius * 0.18f, -70f, 0.7f, 4, 3), Mat.Gold, metal, dir * GemRadius * 1.08f, new Vector3(0f, a, 0f));
            }
            if (!brooch) return mount;
            Tinted(mount, "GemSetting", BeastKit.Blob("gemSetting", new Vector3(GemRadius * 2.1f, GemRadius * 0.32f, GemRadius * 2.6f), 12, 5, p =>
            {
                float a = Mathf.Atan2(p.x, p.z);
                float lobe = 1f + 0.16f * Mathf.Cos(a * 4f);
                p.x *= lobe; p.z *= lobe;
                return p;
            }), Mat.Gold, metal * 0.85f, new Vector3(0f, -GemRadius * 0.45f, 0f));
            var studs = BeastKit.Ellipse(new Vector3(0f, -GemRadius * 0.2f, 0f), new Vector3(GemRadius * 2.05f, 0f, 0f), new Vector3(0f, 0f, GemRadius * 2.5f), 4, 45f, 405f);
            BeastKit.Studs(mount, "GemSetting", studs, GemRadius * 0.24f, Mat.Gold, metal);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f;
                Tinted(mount, "GemSetting", BeastKit.Egg(new Vector3(GemRadius * 0.45f, GemRadius * 0.3f, GemRadius * 0.8f), 6, 4), Mat.Gold, metal, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -GemRadius * 0.15f, GemRadius * (i % 2 == 0 ? 2.55f : 2.1f)), new Vector3(0f, a, 0f));
            }
            return mount;
        }

        private static void Amulet(Transform torso, Vector3 at, Vector3 facing, float hitRadius, Color glow, Color metal, float neckY, float neckHalf, float neckZ)
        {
            SetGem(torso, at, facing, hitRadius, glow, metal);
            var bail = at + Vector3.up * GemRadius * 3f;
            Tinted(torso, "AmuletBail", ItemKit.Torus(GemRadius * 0.5f, GemRadius * 0.14f, 10, 4), Mat.Gold, metal, bail, new Vector3(0f, 0f, 90f));
            var cord = new Vector3[9];
            for (int i = 0; i < cord.Length; i++)
            {
                float t = i / (cord.Length - 1f);
                float a = Mathf.Lerp(-1f, 1f, t);
                var neck = new Vector3(a * neckHalf, neckY - 0.02f * (1f - a * a), neckZ + 0.03f * (1f - a * a));
                cord[i] = Vector3.Lerp(neck, bail, Mathf.Pow(1f - a * a, 3f));
            }
            Tinted(torso, "AmuletChain", BeastKit.Sweep("amuletCord" + BeastKit.K(neckY, neckHalf, neckZ, bail.y, bail.z), cord, BeastKit.Fill(cord.Length, 0.0035f), BeastKit.Fill(cord.Length, 0.0035f), 4), Mat.Gold, metal * 0.85f, Vector3.zero);
            foreach (int k in new[] { 2, 6 })
                Tinted(torso, "AmuletChain", BeastKit.Egg(new Vector3(0.006f, 0.006f, 0.006f), 6, 4), Mat.Gold, metal, cord[k]);
        }
    }
}
