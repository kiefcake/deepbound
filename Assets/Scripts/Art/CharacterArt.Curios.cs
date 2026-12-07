using Deepbound.Loot;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static readonly Color Verdigris = new Color(0.36f, 0.58f, 0.5f), Bronze = new Color(0.55f, 0.4f, 0.24f), BlackIron = new Color(0.22f, 0.22f, 0.25f);

        public static void BuildCurio(Transform parent, Curio curio, float scale = 1f)
        {
            var root = MeshKit.Pivot(parent, "Curio", Vector3.zero);
            root.localScale = Vector3.one * scale;
            var glow = Curios.Color(curio);
            switch (curio)
            {
                case Curio.GraveLantern: BuildGraveLantern(root, glow); break;
                case Curio.DrownedBell: BuildDrownedBell(root); break;
                case Curio.SaintsFinger: BuildSaintsFinger(root, glow); break;
                case Curio.TallymansCoin: BuildTallyCoin(root, glow); break;
                case Curio.GraveWasps: BuildWaspJar(root, glow); break;
            }
        }

        private static void BuildGraveLantern(Transform root, Color glow)
        {
            var foot = MeshKit.Part(root, "Foot", MeshKit.Cylinder(0.09f, 0.08f, 0.035f, 8), Mat.Steel, new Vector3(0f, -0.13f, 0f));
            ArtLibrary.Tint(foot.GetComponent<Renderer>(), BlackIron);
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward;
                var bar = MeshKit.Part(root, "Bar" + i, MeshKit.Box(new Vector3(0.014f, 0.2f, 0.014f)), Mat.Steel, dir * 0.07f + Vector3.down * 0.01f);
                ArtLibrary.Tint(bar.GetComponent<Renderer>(), BlackIron);
            }
            var hood = MeshKit.Part(root, "Hood", MeshKit.Lathe("graveLanternHood", new[] { new Vector2(0.095f, 0f), new Vector2(0.075f, 0.04f), new Vector2(0.03f, 0.08f), new Vector2(0f, 0.09f) }, 8, false), Mat.Steel, new Vector3(0f, 0.09f, 0f));
            ArtLibrary.Tint(hood.GetComponent<Renderer>(), BlackIron);
            MeshKit.Part(root, "Bail", Ring(0.04f, 0.007f), Mat.Steel, new Vector3(0f, 0.21f, 0f), new Vector3(90f, 0f, 0f));
            var flame = MeshKit.Part(root, "Flame", MeshKit.Lathe("ghostFlame", new[] { new Vector2(0f, -0.05f), new Vector2(0.035f, -0.03f), new Vector2(0.03f, 0.02f), new Vector2(0f, 0.07f) }, 8), Mat.Glow, new Vector3(0f, -0.02f, 0f));
            ArtLibrary.SetGlow(flame.GetComponent<Renderer>(), glow * 1.8f);
            var skull = MeshKit.Part(root, "Wick", MeshKit.Ball(0.03f, 6, 4), Mat.Bone, new Vector3(0f, -0.085f, 0f), Vector3.zero, new Vector3(1f, 0.9f, 1.1f));
            ArtLibrary.Tint(skull.GetComponent<Renderer>(), new Color(0.85f, 0.8f, 0.68f));
        }

        private static void BuildDrownedBell(Transform root)
        {
            var bell = MeshKit.Part(root, "Bell", MeshKit.Lathe("drownedBell", new[] { new Vector2(0f, 0.13f), new Vector2(0.04f, 0.125f), new Vector2(0.06f, 0.08f), new Vector2(0.065f, 0f), new Vector2(0.09f, -0.07f), new Vector2(0.1f, -0.1f) }, 12, false), Mat.Gold, Vector3.zero);
            ArtLibrary.Tint(bell.GetComponent<Renderer>(), Color.Lerp(Bronze, Verdigris, 0.55f));
            MeshKit.Part(root, "Lip", Ring(0.098f, 0.008f), Mat.Gold, new Vector3(0f, -0.1f, 0f));
            MeshKit.Part(root, "Crown", Ring(0.03f, 0.009f), Mat.Gold, new Vector3(0f, 0.15f, 0f), new Vector3(90f, 0f, 0f));
            MeshKit.Part(root, "Clapper", MeshKit.Ball(0.025f, 6, 4), Mat.Steel, new Vector3(0f, -0.09f, 0f));
            var weed = new Color(0.2f, 0.42f, 0.24f);
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0f, i * 97f + 20f, 0f) * Vector3.forward;
                var strand = MeshKit.Part(root, "Weed" + i, MeshKit.Box(new Vector3(0.012f, 0.12f + i * 0.02f, 0.004f)), Mat.Cloth, dir * 0.085f + Vector3.down * (0.12f + i * 0.01f), Quaternion.LookRotation(dir).eulerAngles + new Vector3(-12f, 0f, 8f * (i - 1.5f)));
                ArtLibrary.Tint(strand.GetComponent<Renderer>(), weed * (0.8f + i * 0.1f));
            }
            for (int i = 0; i < 5; i++)
            {
                var dir = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward;
                var barnacle = MeshKit.Part(root, "Barnacle" + i, MeshKit.Cylinder(0.014f, 0.006f, 0.012f, 6), Mat.Bone, dir * 0.07f + Vector3.down * (0.03f + (i % 2) * 0.03f), Quaternion.LookRotation(dir).eulerAngles + new Vector3(90f, 0f, 0f));
                ArtLibrary.Tint(barnacle.GetComponent<Renderer>(), new Color(0.75f, 0.74f, 0.66f));
            }
        }

        private static void BuildSaintsFinger(Transform root, Color glow)
        {
            var bone = new Color(0.86f, 0.8f, 0.66f);
            var reliquary = MeshKit.Part(root, "Reliquary", MeshKit.Lathe("fingerReliquary", new[] { new Vector2(0.05f, -0.12f), new Vector2(0.055f, -0.1f), new Vector2(0.035f, -0.08f), new Vector2(0.03f, -0.02f), new Vector2(0.04f, 0f), new Vector2(0.036f, 0.01f) }, 10, false), Mat.Gold, Vector3.zero);
            ArtLibrary.Tint(reliquary.GetComponent<Renderer>(), new Color(0.85f, 0.66f, 0.3f));
            MeshKit.Part(root, "Band", Ring(0.034f, 0.006f), Mat.Gold, new Vector3(0f, -0.05f, 0f));
            var knuckle = MeshKit.Pivot(root, "Knuckle", new Vector3(0f, 0.01f, 0f));
            float[] lengths = { 0.07f, 0.055f, 0.04f };
            float[] bends = { 0f, 14f, 18f };
            var joint = knuckle;
            for (int i = 0; i < lengths.Length; i++)
            {
                joint = MeshKit.Pivot(joint, "Joint" + i, i == 0 ? Vector3.zero : Vector3.up * lengths[i - 1], new Vector3(bends[i], 0f, 0f));
                float r = 0.016f - i * 0.003f;
                var seg = MeshKit.Part(joint, "Phalanx" + i, MeshKit.Cylinder(r * 1.1f, r, lengths[i], 6), Mat.Bone, Vector3.up * lengths[i] * 0.5f);
                ArtLibrary.Tint(seg.GetComponent<Renderer>(), bone);
                var nub = MeshKit.Part(joint, "Nub" + i, MeshKit.Ball(r * 1.25f, 6, 4), Mat.Bone, Vector3.zero);
                ArtLibrary.Tint(nub.GetComponent<Renderer>(), bone * 0.92f);
            }
            var tip = MeshKit.Part(joint, "Halo", MeshKit.Ball(0.016f, 6, 4), Mat.Glow, Vector3.up * (lengths[2] + 0.01f));
            ArtLibrary.SetGlow(tip.GetComponent<Renderer>(), glow * 1.9f);
            var halo = MeshKit.Part(joint, "HaloRing", Ring(0.03f, 0.004f), Mat.Glow, Vector3.up * (lengths[2] + 0.035f));
            ArtLibrary.SetGlow(halo.GetComponent<Renderer>(), glow * 1.5f);
        }

        private static void BuildTallyCoin(Transform root, Color glow)
        {
            var coin = MeshKit.Pivot(root, "Coin", Vector3.zero, new Vector3(90f, 0f, 0f));
            var face = MeshKit.Part(coin, "Face", MeshKit.Cylinder(0.11f, 0.11f, 0.02f, 16), Mat.Gold, Vector3.zero);
            ArtLibrary.Tint(face.GetComponent<Renderer>(), new Color(0.55f, 0.5f, 0.38f));
            MeshKit.Part(coin, "Rim", Ring(0.105f, 0.012f), Mat.Gold, Vector3.zero);
            foreach (float side in new[] { 1f, -1f })
            {
                var eye = MeshKit.Part(coin, "Eye", MeshKit.Cylinder(0.03f, 0.03f, 0.006f, 10), Mat.Glow, new Vector3(0f, 0.012f * side, 0.01f));
                ArtLibrary.SetGlow(eye.GetComponent<Renderer>(), glow * 1.4f);
                MeshKit.Part(coin, "Pupil", MeshKit.Box(new Vector3(0.008f, 0.008f, 0.03f)), Mat.Dark, new Vector3(0f, 0.015f * side, 0.01f));
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    MeshKit.Part(coin, "Tally", MeshKit.Box(new Vector3(0.006f, 0.006f, 0.026f)), Mat.Dark, new Vector3(Mathf.Cos(a) * 0.075f, 0.011f * side, Mathf.Sin(a) * 0.075f), new Vector3(0f, -i * 45f, 0f));
                }
            }
        }

        private static void BuildWaspJar(Transform root, Color glow)
        {
            var jar = MeshKit.Part(root, "Jar", MeshKit.Lathe("waspJar", new[] { new Vector2(0f, -0.12f), new Vector2(0.07f, -0.115f), new Vector2(0.095f, -0.05f), new Vector2(0.09f, 0.04f), new Vector2(0.05f, 0.09f), new Vector2(0.045f, 0.12f) }, 12, false), Mat.Earthen, Vector3.zero);
            ArtLibrary.Tint(jar.GetComponent<Renderer>(), new Color(0.6f, 0.42f, 0.3f));
            var wax = MeshKit.Part(root, "Wax", MeshKit.Cylinder(0.05f, 0.045f, 0.03f, 10), Mat.Cloth, new Vector3(0f, 0.13f, 0f));
            ArtLibrary.Tint(wax.GetComponent<Renderer>(), new Color(0.55f, 0.12f, 0.1f));
            var cord = MeshKit.Part(root, "Cord", Ring(0.05f, 0.006f), Mat.Leather, new Vector3(0f, 0.1f, 0f));
            ArtLibrary.Tint(cord.GetComponent<Renderer>(), new Color(0.35f, 0.28f, 0.2f));
            for (int i = 0; i < 6; i++)
            {
                var dir = Quaternion.Euler(0f, i * 60f + 15f, 0f) * Vector3.forward;
                var hole = MeshKit.Part(root, "Hole" + i, MeshKit.Box(new Vector3(0.014f, 0.014f, 0.01f)), Mat.Glow, dir * 0.093f + Vector3.up * ((i % 3) * 0.035f - 0.04f), Quaternion.LookRotation(dir).eulerAngles);
                ArtLibrary.SetGlow(hole.GetComponent<Renderer>(), glow * 1.3f);
            }
            for (int i = 0; i < 3; i++)
            {
                var wasp = MeshKit.Part(root, "Wasp" + i, MeshKit.Ball(0.012f, 6, 4), Mat.Glow, Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.14f + Vector3.up * (0.05f + i * 0.03f), Vector3.zero, new Vector3(0.7f, 0.7f, 1.6f));
                ArtLibrary.SetGlow(wasp.GetComponent<Renderer>(), glow * 1.1f);
            }
        }

        public static void BuildKey(Transform parent, KeyKind kind, float scale = 1f)
        {
            var root = MeshKit.Pivot(parent, "Key", Vector3.zero);
            root.localScale = Vector3.one * scale;
            var tint = Curios.KeyColor(kind);
            string mat = kind == KeyKind.Bone ? Mat.Bone : kind == KeyKind.Gilded ? Mat.Gold : Mat.Steel;
            Color body = kind == KeyKind.Iron ? new Color(0.4f, 0.42f, 0.47f) : tint;

            var bow = MeshKit.Part(root, "Bow", Ring(0.045f, kind == KeyKind.Bone ? 0.014f : 0.01f), mat, new Vector3(0f, 0.17f, 0f), new Vector3(90f, 0f, 0f));
            ArtLibrary.Tint(bow.GetComponent<Renderer>(), body);
            var shaft = MeshKit.Part(root, "Shaft", MeshKit.Cylinder(0.013f, 0.011f, 0.24f, 6), mat, new Vector3(0f, 0.01f, 0f));
            ArtLibrary.Tint(shaft.GetComponent<Renderer>(), body);
            MeshKit.Part(root, "Collar", MeshKit.Cylinder(0.02f, 0.02f, 0.016f, 6), mat, new Vector3(0f, 0.115f, 0f));
            int teeth = kind == KeyKind.Gilded ? 3 : 2;
            for (int i = 0; i < teeth; i++)
            {
                var bit = MeshKit.Part(root, "Bit" + i, MeshKit.Box(new Vector3(0.04f - i * 0.008f, 0.022f, 0.012f)), mat, new Vector3(0.026f, -0.09f + i * 0.032f, 0f));
                ArtLibrary.Tint(bit.GetComponent<Renderer>(), body);
            }
            if (kind == KeyKind.Bone)
                for (int i = 0; i < 3; i++)
                    MeshKit.Part(root, "Knob" + i, MeshKit.Ball(0.016f, 6, 4), Mat.Bone, new Vector3(0f, -0.06f + i * 0.06f, 0f));
            var gem = MeshKit.Part(root, "Gem", MeshKit.Ball(kind == KeyKind.Gilded ? 0.022f : 0.014f, 6, 4), Mat.Glow, new Vector3(0f, 0.17f, 0f));
            ArtLibrary.SetGlow(gem.GetComponent<Renderer>(), tint * (kind == KeyKind.Gilded ? 1.8f : 1.2f));
        }

        public static Transform BuildCofferLock(Transform chest, KeyKind kind)
        {
            var root = MeshKit.Pivot(chest, "Lock" + kind, Vector3.zero);
            var tint = Curios.KeyColor(kind);
            Color chainTint = kind == KeyKind.Bone ? new Color(0.8f, 0.75f, 0.62f) : kind == KeyKind.Gilded ? new Color(0.85f, 0.66f, 0.28f) : new Color(0.35f, 0.36f, 0.4f);
            string mat = kind == KeyKind.Bone ? Mat.Bone : kind == KeyKind.Gilded ? Mat.Gold : Mat.Steel;
            foreach (float side in new[] { -1f, 1f })
            {
                var chain = MeshKit.Pivot(root, "Chain", Vector3.zero, new Vector3(0f, side * 28f, 0f));
                int n = 0;
                void Link(Vector3 at, bool vertical)
                {
                    var euler = vertical ? (n % 2 == 0 ? new Vector3(90f, 0f, 0f) : new Vector3(0f, 0f, 90f)) : (n % 2 == 0 ? Vector3.zero : new Vector3(0f, 0f, 90f));
                    var link = MeshKit.Part(chain, "Link" + n, Ring(0.036f, 0.011f), mat, at, euler);
                    ArtLibrary.Tint(link.GetComponent<Renderer>(), chainTint);
                    n++;
                }
                for (float z = -0.4f; z <= 0.401f; z += 0.068f) Link(new Vector3(0f, 0.87f, z), false);
                for (float y = 0.8f; y >= 0.3f; y -= 0.068f)
                {
                    Link(new Vector3(0f, y, 0.42f), true);
                    Link(new Vector3(0f, y, -0.42f), true);
                }
            }
            var padlock = MeshKit.Pivot(root, "Padlock", new Vector3(0f, 0.4f, 0.43f));
            var body = MeshKit.Part(padlock, "Body", MeshKit.Box(new Vector3(0.2f, 0.17f, 0.07f)), mat, Vector3.zero);
            ArtLibrary.Tint(body.GetComponent<Renderer>(), chainTint);
            var shackle = MeshKit.Part(padlock, "Shackle", Ring(0.065f, 0.014f), Mat.Steel, new Vector3(0f, 0.1f, 0f), new Vector3(90f, 0f, 0f));
            ArtLibrary.Tint(shackle.GetComponent<Renderer>(), BlackIron);
            var face = MeshKit.Part(padlock, "Sigil", MeshKit.Cylinder(0.045f, 0.045f, 0.012f, 10), Mat.Glow, new Vector3(0f, 0f, 0.038f), new Vector3(90f, 0f, 0f));
            ArtLibrary.SetGlow(face.GetComponent<Renderer>(), tint * 1.4f);
            MeshKit.Part(padlock, "Keyhole", MeshKit.Box(new Vector3(0.02f, 0.05f, 0.02f)), Mat.Dark, new Vector3(0f, -0.005f, 0.045f));
            if (kind == KeyKind.Bone)
            {
                var skull = MeshKit.Part(padlock, "Skull", MeshKit.Ball(0.045f, 8, 6), Mat.Bone, new Vector3(0f, 0.03f, 0.05f), Vector3.zero, new Vector3(1f, 0.9f, 0.7f));
                ArtLibrary.Tint(skull.GetComponent<Renderer>(), new Color(0.88f, 0.82f, 0.68f));
            }
            if (kind == KeyKind.Gilded)
                foreach (float x in new[] { -0.12f, 0.12f })
                    MeshKit.Part(padlock, "Wing", MeshKit.Box(new Vector3(0.06f, 0.12f, 0.02f)), Mat.Gold, new Vector3(x, 0.02f, 0.01f), new Vector3(0f, 0f, x > 0f ? -20f : 20f));
            return root;
        }
    }
}
