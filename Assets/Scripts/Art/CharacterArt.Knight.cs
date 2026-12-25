using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static void KnightBody(HumanoidRig rig, Color teamColor)
        {
            var torso = rig.Torso;
            MeshKit.Part(torso, "Breastplate", BeastKit.Blob("knightCuirass", new Vector3(0.235f, 0.31f, 0.17f), 16, 12, p =>
            {
                float y = p.y / 0.31f;
                p.x *= 0.86f + 0.14f * Mathf.Clamp01(y + 0.3f) - 0.1f * Mathf.Clamp01(-y - 0.4f);
                if (p.z > 0f) p.z *= 1.05f + 0.12f * Mathf.Exp(-p.x * p.x / 0.004f) * Mathf.Clamp01(1f - Mathf.Abs(y - 0.1f));
                else p.z *= 0.95f;
                return p;
            }), Mat.Steel, new Vector3(0f, 0.31f, 0f));
            MeshKit.Part(torso, "Breastplate", BeastKit.Sweep("knightKeel", BeastKit.Curve(8, new Vector3(0f, 0.08f, 0.17f), new Vector3(0f, 0.3f, 0.2f), new Vector3(0f, 0.52f, 0.155f)), BeastKit.Fill(8, 0.008f), BeastKit.Fill(8, 0.006f), 4), Mat.Steel, Vector3.zero);
            for (int k = 0; k < 3; k++)
                MeshKit.Part(torso, "Fauld", BeastKit.Drape("knightFauld" + k, new[] { new Vector2(0.232f + k * 0.012f, 0.03f - k * 0.055f), new Vector2(0.245f + k * 0.012f, -0.035f - k * 0.055f) }, 0f, 360f, 0, 0f, 0f, 0, 0.78f, 0.006f, 24, 1), Mat.Steel, Vector3.zero);
            var gorget = MeshKit.Part(torso, "Gorget", BeastKit.Drape("knightGorget", new[] { new Vector2(0.09f, 0.66f), new Vector2(0.12f, 0.62f), new Vector2(0.18f, 0.57f) }, 0f, 360f, 0, 0f, 0f, 0, 0.85f, 0.006f, 20, 3), Mat.Steel, Vector3.zero);
            ArtLibrary.Tint(gorget.GetComponent<Renderer>(), new Color(0.8f, 0.8f, 0.84f));

            Mesh Surcoat(string key, float front, float top, float bottom, float half) => BeastKit.Patch(key, 7, 12, (u, v) =>
            {
                float x = Mathf.Lerp(-half, half, u) * (1f + 0.25f * v);
                float y = Mathf.Lerp(top, bottom, v) - 0.05f * BeastKit.Tatter(u, 5, key.Length) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, v));
                float body = v < 0.45f ? 0.19f + 0.025f * Mathf.Sin(v / 0.45f * Mathf.PI) : Mathf.Lerp(0.19f, 0.25f, (v - 0.45f) / 0.55f);
                float z = front * (body - 0.5f * x * x + 0.007f * Mathf.Sin(u * Mathf.PI * 5f) * v);
                return new Vector3(x, y, z);
            }, 0.006f, Vector3.zero);
            ArtLibrary.Tint(MeshKit.Part(torso, "Tabard", Surcoat("knightTabard", 1f, 0.42f, -0.36f, 0.15f), Mat.Cloth, Vector3.zero).GetComponent<Renderer>(), teamColor);
            ArtLibrary.Tint(MeshKit.Part(torso, "TabardBack", Surcoat("knightTabardBack", -1f, 0.46f, -0.32f, 0.15f), Mat.Cloth, Vector3.zero).GetComponent<Renderer>(), teamColor);
            MeshKit.Part(torso, "Belt", BeastKit.Sweep("knightBelt", BeastKit.Ellipse(new Vector3(0f, 0.04f, 0f), new Vector3(0.245f, -0.012f, 0f), new Vector3(0f, 0f, 0.205f), 22), BeastKit.Fill(22, 0.026f), BeastKit.Fill(22, 0.008f), 4, Vector3.up, false, true), Mat.Leather, Vector3.zero);
            MeshKit.Part(torso, "Buckle", BeastKit.Extrude("knightBuckle", new[] { new Vector2(-0.032f, -0.028f), new Vector2(0.032f, -0.028f), new Vector2(0.036f, 0f), new Vector2(0.032f, 0.028f), new Vector2(-0.032f, 0.028f), new Vector2(-0.036f, 0f) }, 0.01f, 0.003f), Mat.Gold, new Vector3(0f, 0.045f, 0.212f));
            MeshKit.Part(torso, "SurcoatCrossV", BeastKit.Block(new Vector3(0.045f, 0.36f, 0.006f), 0.002f), Mat.Gold, new Vector3(0f, 0.14f, 0.236f), new Vector3(-4f, 0f, 0f));
            MeshKit.Part(torso, "SurcoatCrossH", BeastKit.Block(new Vector3(0.2f, 0.045f, 0.006f), 0.002f), Mat.Gold, new Vector3(0f, 0.23f, 0.24f), new Vector3(-4f, 0f, 0f));

            var head = rig.Head;
            MeshKit.Part(head, "Bascinet", BeastKit.Blob("knightBascinet", new Vector3(0.148f, 0.19f, 0.165f), 16, 12, p =>
            {
                float y = p.y / 0.19f;
                if (y > 0.3f) { float k = (y - 0.3f) / 0.7f; p.x *= 1f - 0.45f * k * k; p.z = p.z * (1f - 0.45f * k * k) - 0.05f * k * k; p.y += 0.06f * k * k; }
                return p;
            }), Mat.Steel, new Vector3(0f, 0.15f, -0.012f));
            MeshKit.Part(head, "Aventail", BeastKit.Drape("knightAventail", new[] { new Vector2(0.15f, 0.06f), new Vector2(0.16f, -0.02f), new Vector2(0.2f, -0.08f), new Vector2(0.24f, -0.1f) }, 0f, 360f, 14, 0.006f, 0.01f, 3, 0.95f, 0.008f, 28, 4), Mat.Steel, new Vector3(0f, 0f, -0.01f));
            MeshKit.Part(head, "Visor", BeastKit.Blob("knightHounskull", new Vector3(0.13f, 0.115f, 0.13f), 14, 10, p =>
            {
                if (p.z > 0f) { float k = p.z / 0.13f; p.x *= 1f - 0.55f * k; p.y *= 1f - 0.35f * k; p.z *= 1f + 0.55f * k * k; }
                return p;
            }), Mat.Steel, new Vector3(0f, 0.125f, 0.06f));
            foreach (float s in BothSides)
            {
                MeshKit.Part(head, s < 0 ? "VisorSlitL" : "VisorSlitR", BeastKit.Block(new Vector3(0.062f, 0.012f, 0.04f), 0.003f), Mat.Dark, new Vector3(s * 0.045f, 0.17f, 0.15f), new Vector3(0f, s * 32f, 0f));
                MeshKit.Part(head, "VisorPivot", BeastKit.Blob("knightRivet", new Vector3(0.014f, 0.014f, 0.006f), 7, 5), Mat.Gold, new Vector3(s * 0.15f, 0.15f, 0.01f), new Vector3(0f, s * 90f, 0f));
            }
            for (int i = 0; i < 3; i++)
                foreach (float s in BothSides)
                    MeshKit.Part(head, "Breath" + i, BeastKit.Block(new Vector3(0.008f, 0.022f, 0.03f), 0.002f), Mat.Dark, new Vector3(s * 0.03f, 0.09f - i * 0.022f, 0.2f - i * 0.012f), new Vector3(0f, s * 35f, 0f));
            MeshKit.Part(head, "Crest", BeastKit.Sweep("knightCrest", BeastKit.Curve(8, new Vector3(0f, 0.3f, 0.06f), new Vector3(0f, 0.36f, -0.02f), new Vector3(0f, 0.3f, -0.12f)), BeastKit.Fill(8, 0.006f), BeastKit.Fill(8, 0.016f), 4), Mat.Gold, Vector3.zero);
            var plume = BeastKit.Curve(10, new Vector3(0f, 0.36f, -0.03f), new Vector3(0f, 0.46f, -0.12f), new Vector3(0f, 0.4f, -0.3f), new Vector3(0f, 0.22f, -0.36f));
            ArtLibrary.Tint(MeshKit.Part(head, "Plume", BeastKit.Sweep("knightPlume", plume, BeastKit.Taper(10, 0.03f, 0.012f), BeastKit.Taper(10, 0.04f, 0.02f), 6), Mat.Cloth, Vector3.zero).GetComponent<Renderer>(), teamColor);
            MeshKit.Part(head, "PlumeHolder", BeastKit.Rod(new Vector3(0f, 0.32f, -0.02f), new Vector3(0f, 0.37f, -0.04f), 0.012f, 0.014f, 6), Mat.Gold, Vector3.zero);
        }
    }
}
