using Deepbound.Art;
using UnityEngine;

namespace Deepbound.Player
{
    public partial class PetCompanion
    {
        private void BuildBreed(Transform root, Kind k)
        {
            switch (k)
            {
                case Kind.VoidJelly: BuildJelly(root); break;
                case Kind.SkullCrab: BuildSkullCrab(root); break;
                case Kind.GargoyleWhelp: BuildWhelp(root); break;
                case Kind.Homunculus: BuildHomunculus(root); break;
            }
        }

        private static GameObject Seg(Transform parent, Vector3 a, Vector3 b, float w, string mat, Color c)
        {
            var d = b - a;
            var go = MeshKit.Part(parent, "Seg", MeshKit.Box(new Vector3(w, w, d.magnitude)), mat, (a + b) / 2f, Quaternion.LookRotation(d.normalized, Vector3.up).eulerAngles);
            Tint(go, c);
            return go;
        }

        private static GameObject Lit(Transform parent, Mesh mesh, Color glow, Vector3 at, Vector3 scale = default)
        {
            var go = MeshKit.Part(parent, "Glow", mesh, Mat.Glow, at, default, scale == default ? Vector3.one : scale);
            ArtLibrary.SetGlow(go.GetComponent<Renderer>(), glow);
            return go;
        }

        private static GameObject Blob(Transform parent, string name, float r, string mat, Color c, Vector3 at, Vector3 scale, Vector3 euler = default) =>
            TintedPart(MeshKit.Part(parent, name, MeshKit.Ball(r, 8, 6), mat, at, euler, scale), c);

        private static GameObject TintedPart(GameObject go, Color c)
        {
            Tint(go, c);
            return go;
        }

        private static void Eyes(Transform head, float x, float y, float z, float r, Color glow)
        {
            foreach (float s in new[] { -1f, 1f }) Lit(head, MeshKit.Ball(r, 6, 4), glow, new Vector3(s * x, y, z));
        }

        private void BuildJelly(Transform root)
        {
            var bellGlow = new Color(0.55f, 0.32f, 1f);
            head = Pivot(root, "Bell", Vector3.up * 0.3f);
            var bell = MeshKit.Lathe("jellyBell", new[] { new Vector2(0f, 0.14f), new Vector2(0.08f, 0.13f), new Vector2(0.14f, 0.08f), new Vector2(0.16f, 0f), new Vector2(0.15f, -0.03f), new Vector2(0.12f, -0.02f), new Vector2(0f, 0.03f) }, 14, false);
            Lit(head, bell, bellGlow * 0.35f, Vector3.zero);
            Lit(head, MeshKit.Ball(0.06f, 8, 6), bellGlow * 1.1f, new Vector3(0f, 0.05f, 0f), new Vector3(1.2f, 0.8f, 1.2f));
            for (int i = 0; i < 4; i++)
                Lit(head, MeshKit.Ball(0.025f, 6, 4), new Color(1f, 0.6f, 0.9f) * 0.8f, new Vector3(Mathf.Sin(i * 1.57f) * 0.06f, 0.02f, Mathf.Cos(i * 1.57f) * 0.06f), new Vector3(1f, 0.5f, 1.6f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var p = Pivot(head, "Tendril", new Vector3(Mathf.Sin(a) * 0.14f, -0.02f, Mathf.Cos(a) * 0.14f));
                float len = i % 2 == 0 ? 0.32f : 0.22f;
                for (int k = 0; k < 4; k++)
                    Lit(p, MeshKit.Box(new Vector3(0.008f, len / 4f, 0.008f)), bellGlow * (0.5f - k * 0.08f), new Vector3(Mathf.Sin(k * 1.2f) * 0.012f, -len / 8f - k * len / 4f, 0f));
                legs.Add(p);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var arm = Pivot(head, "Arm", new Vector3(s * 0.03f, -0.02f, 0f));
                for (int k = 0; k < 5; k++)
                    TintedPart(MeshKit.Part(arm, "Frill", MeshKit.Box(new Vector3(0.04f - k * 0.004f, 0.07f, 0.01f)), Mat.Cloth, new Vector3(Mathf.Sin(k * 1.4f) * 0.015f, -0.04f - k * 0.065f, 0f), new Vector3(0f, k * 35f, 0f)), new Color(0.75f, 0.55f, 0.9f));
                legs.Add(arm);
            }
        }

        private void CrawlerLegs(Transform root, int pairs, float y, float z0, float z1, float reach, float lift, float w, string mat, Color c, float fan)
        {
            for (int p = 0; p < pairs; p++)
            {
                float t = pairs > 1 ? p / (float)(pairs - 1) : 0.5f;
                float z = Mathf.Lerp(z0, z1, t);
                foreach (float s in new[] { -1f, 1f })
                {
                    var hip = Pivot(root, "Hip", new Vector3(s * 0.04f, y, z));
                    hip.localRotation = Quaternion.Euler(0f, s * Mathf.Lerp(-fan, fan, t), 0f);
                    var swing = Pivot(hip, "Swing", Vector3.zero);
                    var knee = new Vector3(s * reach * 0.45f, lift, 0f);
                    var footAt = new Vector3(s * reach, -y + 0.01f, 0f);
                    Seg(swing, Vector3.zero, knee, w, mat, c);
                    Seg(swing, knee, footAt, w * 0.8f, mat, c);
                    legs.Add(swing);
                }
            }
        }

        private void BuildSkullCrab(Transform root)
        {
            var bone = new Color(0.86f, 0.82f, 0.7f);
            var shell = new Color(0.72f, 0.26f, 0.14f);
            var skull = Pivot(root, "Skull", new Vector3(0f, 0.12f, -0.02f));
            Blob(skull, "Cranium", 0.12f, Mat.Bone, bone, new Vector3(0f, 0.04f, -0.02f), new Vector3(0.9f, 0.85f, 1.05f));
            TintedPart(MeshKit.Part(skull, "Face", MeshKit.Box(new Vector3(0.15f, 0.1f, 0.08f)), Mat.Bone, new Vector3(0f, -0.04f, 0.07f)), bone);
            foreach (float s in new[] { -1f, 1f })
            {
                TintedPart(MeshKit.Part(skull, "Socket", MeshKit.Ball(0.032f, 6, 4), Mat.Dark, new Vector3(s * 0.045f, 0.0f, 0.1f), default, new Vector3(1f, 0.9f, 0.6f)), new Color(0.05f, 0.04f, 0.04f));
                TintedPart(MeshKit.Part(skull, "Stalk", MeshKit.Cylinder(0.006f, 0.005f, 0.05f, 5), Mat.Leather, new Vector3(s * 0.045f, 0.0f, 0.1f), new Vector3(60f, 0f, s * -10f)), shell);
                Lit(skull, MeshKit.Ball(0.011f, 5, 4), new Color(0.3f, 0.9f, 1f) * 0.8f, new Vector3(s * 0.05f, 0.025f, 0.14f));
            }
            for (int i = 0; i < 4; i++)
                TintedPart(MeshKit.Part(skull, "Tooth", MeshKit.Box(new Vector3(0.018f, 0.025f, 0.012f)), Mat.Bone, new Vector3(-0.03f + i * 0.02f, -0.09f, 0.105f)), bone * 0.92f);
            CrawlerLegs(root, 3, 0.07f, 0.02f, -0.08f, 0.17f, 0.06f, 0.016f, Mat.Leather, shell, 40f);
            head = Pivot(root, "Head", new Vector3(0f, 0.05f, 0.12f));
            foreach (float s in new[] { -1f, 1f })
            {
                float big = s > 0f ? 1.3f : 0.85f;
                Seg(head, new Vector3(s * 0.04f, 0f, -0.02f), new Vector3(s * 0.08f, 0.01f, 0.04f), 0.02f, Mat.Leather, shell);
                Blob(head, "Claw", 0.035f * big, Mat.Leather, shell, new Vector3(s * 0.08f, 0.015f, 0.08f), new Vector3(0.9f, 0.7f, 1.4f));
                TintedPart(MeshKit.Part(head, "Pincer", MeshKit.Box(new Vector3(0.014f, 0.014f, 0.05f * big)), Mat.Leather, new Vector3(s * 0.075f, 0.035f * big, 0.12f), new Vector3(-20f, 0f, 0f)), shell * 1.15f);
            }
            tail = Pivot(root, "Tail", new Vector3(0f, 0.05f, -0.15f));
        }

        private void BuildWhelp(Transform root)
        {
            var stone = new Color(0.5f, 0.49f, 0.47f);
            Blob(root, "Body", 0.11f, Mat.StoneWall, stone, new Vector3(0f, 0.2f, -0.02f), new Vector3(1f, 1.15f, 0.95f), new Vector3(-15f, 0f, 0f));
            Blob(root, "Belly", 0.08f, Mat.StoneWall, stone * 1.1f, new Vector3(0f, 0.17f, 0.05f), new Vector3(1f, 1.1f, 0.6f));
            foreach (float s in new[] { -1f, 1f })
            {
                Blob(root, "Haunch", 0.06f, Mat.StoneWall, stone, new Vector3(s * 0.07f, 0.08f, -0.05f), new Vector3(0.9f, 1f, 1.2f));
                TintedPart(MeshKit.Part(root, "Foot", MeshKit.Box(new Vector3(0.05f, 0.03f, 0.08f)), Mat.StoneWall, new Vector3(s * 0.06f, 0.015f, 0.02f)), stone * 0.9f);
                Seg(root, new Vector3(s * 0.07f, 0.22f, 0.04f), new Vector3(s * 0.05f, 0.05f, 0.1f), 0.03f, Mat.StoneWall, stone);
                var wing = Pivot(root, "Wing", new Vector3(s * 0.07f, 0.28f, -0.06f));
                Seg(wing, Vector3.zero, new Vector3(s * 0.12f, 0.1f, -0.03f), 0.022f, Mat.StoneWall, stone * 0.85f);
                Seg(wing, new Vector3(s * 0.12f, 0.1f, -0.03f), new Vector3(s * 0.26f, 0.02f, -0.06f), 0.016f, Mat.StoneWall, stone * 0.85f);
                for (int f = 0; f < 3; f++)
                {
                    var from = new Vector3(s * 0.12f, 0.1f, -0.03f);
                    var to = new Vector3(s * (0.1f + f * 0.06f), -0.06f - f * 0.01f, -0.05f);
                    Seg(wing, from, to, 0.01f, Mat.StoneWall, stone * 0.8f);
                }
                TintedPart(MeshKit.Part(wing, "Membrane", MeshKit.Box(new Vector3(0.24f, 0.14f, 0.008f)), Mat.StoneWall, new Vector3(s * 0.14f, 0.02f, -0.045f), new Vector3(0f, 0f, s * -8f)), stone * 0.7f);
                legs.Add(wing);
            }
            head = Pivot(root, "Head", new Vector3(0f, 0.36f, 0.05f));
            Blob(head, "Skull", 0.075f, Mat.StoneWall, stone, Vector3.zero, new Vector3(1.15f, 0.95f, 1f));
            TintedPart(MeshKit.Part(head, "Jaw", MeshKit.Box(new Vector3(0.1f, 0.04f, 0.06f)), Mat.StoneWall, new Vector3(0f, -0.04f, 0.05f)), stone * 0.95f);
            TintedPart(MeshKit.Part(head, "Grin", MeshKit.Box(new Vector3(0.08f, 0.01f, 0.01f)), Mat.Dark, new Vector3(0f, -0.035f, 0.081f)), new Color(0.05f, 0.04f, 0.04f));
            foreach (float s in new[] { -1f, 1f })
            {
                TintedPart(MeshKit.Part(head, "Horn", MeshKit.Lathe("whelpHorn", new[] { new Vector2(0.016f, 0f), new Vector2(0.01f, 0.05f), new Vector2(0f, 0.09f) }, 5), Mat.StoneWall, new Vector3(s * 0.04f, 0.05f, -0.02f), new Vector3(-40f, 0f, s * -20f)), stone * 0.75f);
                TintedPart(MeshKit.Part(head, "Ear", MeshKit.Lathe("whelpEar", new[] { new Vector2(0.02f, 0f), new Vector2(0f, 0.06f) }, 4), Mat.StoneWall, new Vector3(s * 0.08f, 0.01f, -0.01f), new Vector3(0f, 0f, s * -75f), new Vector3(1f, 1f, 0.4f)), stone);
                TintedPart(MeshKit.Part(head, "Fang", MeshKit.Cylinder(0.006f, 0.001f, 0.02f, 4), Mat.Bone, new Vector3(s * 0.025f, -0.03f, 0.08f), new Vector3(180f, 0f, 0f)), new Color(0.85f, 0.82f, 0.75f));
            }
            Eyes(head, 0.03f, 0.012f, 0.068f, 0.011f, new Color(1f, 0.62f, 0.2f) * 1.1f);
            tail = Pivot(root, "Tail", new Vector3(0f, 0.1f, -0.12f));
            Seg(tail, Vector3.zero, new Vector3(0f, -0.04f, -0.12f), 0.025f, Mat.StoneWall, stone);
            Seg(tail, new Vector3(0f, -0.04f, -0.12f), new Vector3(0f, 0.02f, -0.22f), 0.018f, Mat.StoneWall, stone);
            TintedPart(MeshKit.Part(tail, "Spade", MeshKit.Lathe("whelpSpade", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0.02f), new Vector2(0f, 0.06f) }, 4), Mat.StoneWall, new Vector3(0f, 0.02f, -0.22f), new Vector3(-60f, 0f, 0f), new Vector3(1f, 1f, 0.3f)), stone * 0.8f);
        }

        private void BuildHomunculus(Transform root)
        {
            var brass = new Color(0.72f, 0.55f, 0.28f);
            var skin = new Color(0.86f, 0.74f, 0.68f);
            var amber = new Color(1f, 0.68f, 0.32f);
            var body = Pivot(root, "Jar", new Vector3(0f, 0.12f, 0f));
            TintedPart(MeshKit.Part(body, "Base", MeshKit.Cylinder(0.118f, 0.108f, 0.035f, 14), Mat.Gold, Vector3.zero), brass);
            var hoop = MeshKit.Lathe("homHoop", new[] { new Vector2(0.11f, -0.008f), new Vector2(0.121f, 0f), new Vector2(0.11f, 0.008f) }, 14, false);
            TintedPart(MeshKit.Part(body, "Hoop", hoop, Mat.Gold, new Vector3(0f, 0.205f, 0f)), brass);
            TintedPart(MeshKit.Part(body, "Neck", MeshKit.Cylinder(0.07f, 0.066f, 0.03f, 12), Mat.Gold, new Vector3(0f, 0.245f, 0f)), brass);
            for (int k = 0; k < 5; k++)
            {
                var dir = Quaternion.Euler(0f, k * 72f + 36f, 0f);
                Seg(body, dir * new Vector3(0f, 0.03f, 0.116f), dir * new Vector3(0f, 0.205f, 0.118f), 0.006f, Mat.Gold, brass);
                Seg(body, dir * new Vector3(0f, 0.205f, 0.118f), dir * new Vector3(0f, 0.25f, 0.068f), 0.006f, Mat.Gold, brass);
            }
            Lit(body, MeshKit.Cylinder(0.1f, 0.1f, 0.095f, 12), amber * 0.45f, new Vector3(0f, 0.03f, 0f));
            TintedPart(MeshKit.Part(body, "Cork", MeshKit.Cylinder(0.055f, 0.062f, 0.05f, 10), Mat.Wood, new Vector3(0f, 0.27f, 0f)), new Color(0.62f, 0.46f, 0.3f));
            TintedPart(MeshKit.Part(body, "Wax", MeshKit.Cylinder(0.066f, 0.066f, 0.015f, 10), Mat.Cloth, new Vector3(0f, 0.27f, 0f)), new Color(0.55f, 0.08f, 0.06f));
            Blob(body, "Babe", 0.045f, Mat.Cloth, skin, new Vector3(0f, 0.1f, 0.01f), new Vector3(1f, 1.2f, 0.9f));
            Blob(body, "BabeHead", 0.04f, Mat.Cloth, skin, new Vector3(0f, 0.17f, 0.02f), Vector3.one);
            foreach (float s in new[] { -1f, 1f })
            {
                Lit(body, MeshKit.Ball(0.008f, 5, 4), new Color(0.2f, 0.9f, 0.6f) * 0.8f, new Vector3(s * 0.015f, 0.175f, 0.055f));
                var leg = Pivot(root, "Leg", new Vector3(s * 0.05f, 0.13f, 0f));
                Seg(leg, Vector3.zero, new Vector3(s * 0.015f, -0.07f, 0.02f), 0.018f, Mat.Cloth, skin);
                Seg(leg, new Vector3(s * 0.015f, -0.07f, 0.02f), new Vector3(s * 0.015f, -0.125f, 0f), 0.015f, Mat.Cloth, skin);
                TintedPart(MeshKit.Part(leg, "Foot", MeshKit.Box(new Vector3(0.03f, 0.012f, 0.045f)), Mat.Cloth, new Vector3(s * 0.015f, -0.125f, 0.012f)), skin * 0.9f);
                legs.Add(leg);
                Seg(body, new Vector3(s * 0.11f, 0.12f, 0f), new Vector3(s * 0.17f, 0.06f, 0.05f), 0.014f, Mat.Cloth, skin);
                Blob(body, "Hand", 0.015f, Mat.Cloth, skin, new Vector3(s * 0.17f, 0.06f, 0.05f), Vector3.one);
            }
            head = Pivot(body, "Head", new Vector3(0f, 0.17f, 0.02f));
            tail = Pivot(root, "Tail", new Vector3(0f, 0.12f, -0.1f));
        }
    }
}
