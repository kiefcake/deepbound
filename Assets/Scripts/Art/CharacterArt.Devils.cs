using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        public static readonly Color DevilHide = new Color(0.46f, 0.1f, 0.07f), DevilChar = new Color(0.13f, 0.07f, 0.06f), DevilHorn = new Color(0.16f, 0.12f, 0.1f), DevilEmber = new Color(1f, 0.42f, 0.1f);

        public struct DevilLook
        {
            public float Horns;
            public bool Wings, Tail, Seams;
            public Color Eyes, Hide;
        }

        public static void Bedevil(HumanoidRig rig, DevilLook look)
        {
            if (rig == null) return;
            var hide = look.Hide.a > 0f ? look.Hide : DevilHide;
            int i = 0;
            foreach (var r in rig.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterial != null && !ArtLibrary.Is(r.sharedMaterial, Mat.Glow))
                    ArtLibrary.Tint(r, Color.Lerp(hide, DevilChar, (i++ % 3) * 0.3f));
            if (look.Horns > 0f && rig.Head != null) DevilHorns(rig.Head, look.Horns);
            if (look.Tail && rig.Hips != null) DevilTail(rig.Hips);
            if (look.Wings && rig.Torso != null) DevilWings(rig.Torso);
            if (look.Seams && rig.Torso != null) DevilSeams(rig.Torso);
            rig.GlowColor = look.Eyes.a > 0f ? look.Eyes : DevilEmber;
            rig.RefreshGlow();
        }

        private static void DevilHorns(Transform head, float size)
        {
            foreach (float sx in new[] { -1f, 1f })
            {
                var at = MeshKit.Pivot(head, "DevilHorn", new Vector3(sx * 0.09f * size, 0.18f, 0.02f), new Vector3(-10f, 0f, -sx * 50f));
                float r = 0.045f * size, len = 0.11f * size;
                for (int k = 0; k < 6; k++)
                {
                    var seg = MeshKit.Part(at, "HornSeg", MeshKit.Cylinder(r, r * 0.78f, len, 6), Mat.Bone, Vector3.zero);
                    ArtLibrary.Tint(seg.GetComponent<Renderer>(), Color.Lerp(DevilHorn, new Color(0.55f, 0.48f, 0.4f), k / 6f));
                    at = MeshKit.Pivot(at, "HornJoint", Vector3.up * len * 0.95f, new Vector3(-26f, 0f, sx * 14f));
                    r *= 0.78f;
                }
            }
        }

        private static void DevilTail(Transform hips)
        {
            var root = MeshKit.Pivot(hips, "DevilTail", new Vector3(0f, 0.02f, -0.14f), new Vector3(150f, 0f, 0f));
            root.gameObject.AddComponent<DevilSway>().Degrees = 18f;
            var at = root;
            float r = 0.05f;
            for (int k = 0; k < 7; k++)
            {
                var seg = MeshKit.Part(at, "TailSeg", MeshKit.Cylinder(r, r * 0.85f, 0.16f, 6), Mat.Leather, Vector3.zero);
                ArtLibrary.Tint(seg.GetComponent<Renderer>(), DevilChar);
                at = MeshKit.Pivot(at, "TailJoint", Vector3.up * 0.15f, new Vector3(k < 3 ? 12f : -16f, 0f, 0f));
                r *= 0.86f;
            }
            var spade = MeshKit.Part(at, "Spade", MeshKit.Lathe("devilSpade", new[] { new Vector2(0.02f, 0f), new Vector2(0.11f, 0.07f), new Vector2(0f, 0.2f) }, 4), Mat.Bone, Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 0.25f));
            ArtLibrary.Tint(spade.GetComponent<Renderer>(), DevilHorn);
        }

        private static void DevilWings(Transform torso)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                var wing = MeshKit.Pivot(torso, s < 0 ? "DevilWingL" : "DevilWingR", new Vector3(s * 0.12f, 0.45f, -0.14f), new Vector3(0f, s * 30f, s * -20f));
                var flap = wing.gameObject.AddComponent<DevilSway>();
                flap.Axis = Vector3.forward; flap.Degrees = 22f * s; flap.Speed = 7f;
                var spar = MeshKit.Part(wing, "Spar", MeshKit.Box(new Vector3(0.62f, 0.05f, 0.05f)), Mat.Bone, new Vector3(s * 0.31f, 0.12f, 0f), new Vector3(0f, 0f, s * 22f));
                ArtLibrary.Tint(spar.GetComponent<Renderer>(), DevilHorn);
                for (int k = 0; k < 3; k++)
                {
                    float x = s * (0.18f + k * 0.2f);
                    var finger = MeshKit.Part(wing, "Finger", MeshKit.Box(new Vector3(0.025f, 0.5f - k * 0.08f, 0.025f)), Mat.Bone, new Vector3(x, -0.06f - k * 0.02f, 0f), new Vector3(0f, 0f, s * (8f - k * 14f)));
                    ArtLibrary.Tint(finger.GetComponent<Renderer>(), DevilHorn);
                    var skin = MeshKit.Part(wing, "Membrane", MeshKit.Box(new Vector3(0.2f, 0.44f - k * 0.08f, 0.01f)), Mat.Leather, new Vector3(x - s * 0.1f, -0.04f - k * 0.02f, -0.01f), new Vector3(0f, 0f, s * (4f - k * 14f)));
                    ArtLibrary.Tint(skin.GetComponent<Renderer>(), new Color(0.3f, 0.06f, 0.05f));
                }
            }
        }

        private static void DevilSeams(Transform torso)
        {
            var rng = new System.Random(torso.GetInstanceID());
            for (int k = 0; k < 4; k++)
            {
                float x = ((float)rng.NextDouble() - 0.5f) * 0.26f, y = 0.18f + (float)rng.NextDouble() * 0.3f;
                var seam = MeshKit.Part(torso, "Seam", MeshKit.Box(new Vector3(0.016f, 0.14f + (float)rng.NextDouble() * 0.1f, 0.01f)), Mat.Glow, new Vector3(x, y, 0.17f), new Vector3(0f, 0f, ((float)rng.NextDouble() - 0.5f) * 70f));
                ArtLibrary.SetGlow(seam.GetComponent<Renderer>(), DevilEmber * 1.4f);
            }
        }
    }
}
