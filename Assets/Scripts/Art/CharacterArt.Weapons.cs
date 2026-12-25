using Deepbound.Classes;
using UnityEngine;
using A = Deepbound.Art.ArmoryKit;
using I = Deepbound.Art.ItemKit;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        private static GameObject Tinted(Transform parent, string name, Mesh mesh, string material, Color tint, Vector3 pos, Vector3 euler = default, Vector3? scale = null)
        {
            var part = MeshKit.Part(parent, name, mesh, material, pos, euler, scale);
            ArtLibrary.Tint(part.GetComponent<Renderer>(), tint);
            return part;
        }

        private static GameObject Lit(Transform parent, string name, Mesh mesh, Color glow, Vector3 pos, Vector3 euler = default, Vector3? scale = null)
        {
            var part = MeshKit.Part(parent, name, mesh, Mat.Glow, pos, euler, scale);
            ArtLibrary.SetGlow(part.GetComponent<Renderer>(), glow * 1.6f);
            return part;
        }

        private readonly struct Forge
        {
            public readonly Transform R;
            public readonly Color Steel, Fit, Glow;
            public readonly int Rarity;

            public Forge(Transform r, Color steel, Color fit, Color glow, int rarity)
            {
                R = r; Steel = steel; Fit = fit; Glow = glow; Rarity = rarity;
            }
        }

        private readonly struct Hold
        {
            public readonly float Tip, Edge, MarkFrom, MarkTo, Girth;

            public Hold(float tip, float edge, float markFrom, float markTo, float girth)
            {
                Tip = tip; Edge = edge; MarkFrom = markFrom; MarkTo = markTo; Girth = girth;
            }
        }

        private static Vector3 Facing(Vector3 reach, Vector3 height) => Quaternion.LookRotation(Vector3.Cross(height, reach), reach).eulerAngles;

        private static Vector3 Toward(Vector3 dir) => Quaternion.FromToRotation(Vector3.up, dir.normalized).eulerAngles;

        private static int RarityHeld(Transform t)
        {
            var progress = t.GetComponentInParent<Progression.PlayerProgress>();
            return progress != null ? Weapons.RarityOf(progress.EquippedItem.Value) : 0;
        }

        public static void BuildWeaponModel(Transform p, int id, float scale = 1f, WeaponMark mark = WeaponMark.None, int rarity = 0)
        {
            var root = MeshKit.Pivot(p, "WeaponModel", Vector3.zero);
            root.localScale = Vector3.one * scale;
            var def = Weapons.Get(id);
            var f = new Forge(root, A.SteelOf(rarity), A.Fittings(rarity), def != null ? def.Glow : Weapons.Glow(id), rarity);
            int k = (id - Weapons.FirstId) % Weapons.PerClass;
            var cls = (ClassId)((id - Weapons.FirstId) / Weapons.PerClass);
            var hold = (cls, k) switch
            {
                (ClassId.Knight, 1) => Flail(f),
                (ClassId.Knight, 2) => Halberd(f),
                (ClassId.Mage, 1) => CinderRod(f),
                (ClassId.Mage, 2) => Grimoire(f),
                (ClassId.Cleric, 1) => Sunhammer(f),
                (ClassId.Cleric, 2) => VotiveLamp(f),
                (ClassId.Rogue, 1) => Rapier(f),
                (ClassId.Rogue, 2) => Knives(f),
                (ClassId.Ranger, 1) => Shortbow(f),
                (ClassId.Ranger, 2) => Crossbow(f),
                (ClassId.Flagellant, 1) => CatONine(f),
                (ClassId.Flagellant, 2) => HookChain(f),
                (ClassId.PlagueDoctor, 1) => RotwoodCane(f),
                (ClassId.Gaoler, 1) => BallAndChain(f),
                (ClassId.Gaoler, 2) => GibbetHook(f),
                _ => BileFlask(f),
            };
            MeshKit.Pivot(root, "TipMark", new Vector3(0f, hold.Tip, 0f));
            MeshKit.Pivot(root, "EdgeMark", new Vector3(0f, hold.Edge, 0f));
            A.MarkAdorn(root, mark, hold.MarkFrom, hold.MarkTo, hold.Girth, hold.Tip);
            MeshKit.MergeParts(root);
        }

        private static float GripOf(ClassId cls, int k) => (cls, k) switch
        {
            (ClassId.Knight, _) => 0.025f,
            (ClassId.Mage, 1) => 0.019f,
            (ClassId.Cleric, _) => 0.024f,
            (ClassId.Rogue, _) => 0.016f,
            (ClassId.Ranger, 1) => 0.021f,
            (ClassId.Ranger, 2) => 0.03f,
            (ClassId.PlagueDoctor, 2) => 0.023f,
            (ClassId.Gaoler, _) => 0.025f,
            _ => 0.022f,
        };

        private static Hold Flail(Forge f)
        {
            var r = f.R;
            A.Wrap(r, "Grip", -0.2f, 0.04f, 0.024f, A.Hide, A.Cord);
            A.Pommel(r, "Pommel", -0.225f, 0.032f, f.Fit);
            A.Put(r, "Haft", I.Tube(0.026f, 0.023f, 0.4f, 10), Mat.Wood, A.Ash, new Vector3(0f, 0.04f, 0f));
            A.Band(r, "Collar", 0.06f, 0.028f, 0.022f, f.Fit, 6);
            A.Engrave(r, "Engrave", 0.2f, 0.026f, f.Rarity, f.Fit);
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward;
                A.Put(r, "Langet" + i, I.Slab(new Vector3(0.012f, 0.16f, 0.006f)), Mat.Steel, A.Iron, dir * 0.025f + Vector3.up * 0.36f, new Vector3(0f, i * 90f, 0f));
                I.Rivets(r, "LangetRivet" + i, dir * 0.029f + Vector3.up * 0.3f, dir, 0.0001f, 1, 0.0045f, f.Fit);
            }
            A.Put(r, "Cap", I.Lathe("flailCap", new[] { new Vector2(0.03f, 0f), new Vector2(0.033f, 0.03f), new Vector2(0.024f, 0.05f), new Vector2(0.012f, 0.06f) }, 10), Mat.Steel, f.Steel, new Vector3(0f, 0.42f, 0f));
            A.Put(r, "Eye", I.Torus(0.016f, 0.005f, 20, 6), Mat.Steel, f.Steel, new Vector3(0f, 0.495f, 0f), new Vector3(90f, 0f, 0f));
            I.Chain(r, "Link", new Vector3(0f, 0.51f, 0f), new Vector3(0.02f, 0.76f, 0f), 0.042f, f.Steel * 0.9f);
            var ball = new Vector3(0.02f, 0.86f, 0f);
            A.Put(r, "Ball", I.Orb(0.095f, 20, 14), Mat.Steel, ArmoryKit.DarkIron * 1.4f, ball);
            A.Put(r, "Girdle", I.Torus(0.096f, 0.009f, 32, 8), Mat.Steel, f.Steel, ball);
            A.Put(r, "Meridian", I.Torus(0.096f, 0.007f, 32, 8), Mat.Steel, f.Steel, ball, new Vector3(90f, 0f, 0f));
            A.Put(r, "Shackle", I.Torus(0.018f, 0.006f, 18, 6), Mat.Steel, f.Steel, ball + Vector3.up * 0.1f, new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 12; i++)
            {
                float phi = Mathf.Acos(1f - 2f * (i + 0.5f) / 12f), th = i * 2.4f;
                var dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                if (dir.y > 0.85f) continue;
                A.Put(r, "Spike" + i, I.Thorn(0.02f, 0.075f), Mat.Steel, f.Steel * 1.05f, ball + dir * 0.088f, Toward(dir));
            }
            I.Rivets(r, "GirdleRivet", ball, Vector3.up, 0.099f, 8, 0.006f, f.Fit, 0.2f);
            A.Gem(r, "Gem", new Vector3(0f, 0.2f, 0.027f), Vector3.zero, 0.011f, f.Rarity, f.Fit);
            return new Hold(0.95f, 0.86f, 0.12f, 0.34f, 0.026f);
        }

        private static Hold Halberd(Forge f)
        {
            var r = f.R;
            A.Put(r, "Haft", I.Tube(0.024f, 0.021f, 1.36f, 10), Mat.Wood, A.Ash, new Vector3(0f, -0.3f, 0f));
            A.Wrap(r, "GripLow", -0.24f, -0.04f, 0.025f, A.Hide, A.Cord);
            A.Wrap(r, "GripHigh", 0.36f, 0.52f, 0.024f, A.Hide, A.Cord);
            A.Band(r, "BandLow", -0.03f, 0.026f, 0.02f, f.Fit, 4);
            A.Band(r, "BandHigh", 0.53f, 0.025f, 0.02f, f.Fit, 4);
            A.Engrave(r, "Engrave", 0.62f, 0.023f, f.Rarity, f.Fit);
            A.Put(r, "Ferrule", I.Tube(0.027f, 0.024f, 0.06f, 10), Mat.Steel, f.Steel, new Vector3(0f, -0.33f, 0f));
            A.Put(r, "ButtSpike", I.Thorn(0.022f, 0.08f), Mat.Steel, f.Steel, new Vector3(0f, -0.33f, 0f), new Vector3(180f, 0f, 0f));
            foreach (float s in new[] { -1f, 1f })
            {
                A.Put(r, "Langet", I.Slab(new Vector3(0.006f, 0.24f, 0.014f)), Mat.Steel, f.Steel * 0.9f, new Vector3(s * 0.024f, 0.76f, 0f));
                for (int i = 0; i < 3; i++) A.Put(r, "LangetRivet", I.Orb(0.0048f, 10, 6), Mat.Gold, f.Fit, new Vector3(s * 0.028f, 0.68f + i * 0.07f, 0f));
            }
            A.Put(r, "Socket", I.Lathe("halberdSocket", new[] { new Vector2(0.028f, 0f), new Vector2(0.032f, 0.02f), new Vector2(0.03f, 0.16f), new Vector2(0.034f, 0.19f), new Vector2(0.02f, 0.22f) }, 10), Mat.Steel, f.Steel, new Vector3(0f, 0.84f, 0f));
            A.Put(r, "Axe", A.AxeBlade(0.2f, 0.05f, 0.15f, 0.05f, 0.009f), Mat.Steel, f.Steel, new Vector3(0f, 0.94f, 0.024f), Facing(Vector3.forward, Vector3.up));
            A.Put(r, "AxeEdge", I.Tube(0.0022f, 0.0022f, 0.27f, 6), Mat.Steel, f.Steel * 1.25f, new Vector3(0f, 0.8f, 0.222f), new Vector3(-8f, 0f, 0f));
            var fluke = A.Curve(new Vector3(0f, 0.98f, -0.02f), new Vector3(0f, 0.97f, -0.13f), new Vector3(0f, 0.87f, -0.19f), 9);
            A.Put(r, "Fluke", A.Sweep("halberdFluke", fluke, 0.02f, 0.0015f, 6, 0.35f, true, 90f), Mat.Steel, f.Steel, Vector3.zero);
            A.Put(r, "Spear", A.Blade(0.26f, 0.026f, 0.008f, 0f, 0.4f, 0.82f), Mat.Steel, f.Steel, new Vector3(0f, 1.05f, 0f));
            A.Put(r, "SpearCollar", I.Torus(0.022f, 0.006f, 22, 6), Mat.Gold, f.Fit, new Vector3(0f, 1.05f, 0f));
            A.Put(r, "Tassel", I.Torus(0.028f, 0.004f, 22, 6), Mat.Cloth, new Color(0.5f, 0.1f, 0.08f), new Vector3(0f, 0.83f, 0f));
            I.Tassel(r, "Plume", new Vector3(0f, 0.83f, -0.03f), 0.12f, new Color(0.55f, 0.1f, 0.08f), f.Fit);
            A.Gem(r, "Gem", new Vector3(0f, 0.92f, -0.034f), new Vector3(0f, 180f, 0f), 0.011f, f.Rarity, f.Fit);
            return new Hold(1.3f, 0.95f, 0.56f, 0.8f, 0.024f);
        }

        private static Hold CinderRod(Forge f)
        {
            var r = f.R;
            var char0 = new Color(0.13f, 0.09f, 0.08f);
            A.Put(r, "Shaft", I.Lathe("cinderShaft", new[] { new Vector2(0.017f, -0.24f), new Vector2(0.019f, 0.02f), new Vector2(0.016f, 0.2f), new Vector2(0.019f, 0.3f), new Vector2(0.015f, 0.45f), new Vector2(0.018f, 0.56f) }, 10), Mat.Wood, char0, Vector3.zero);
            A.Wrap(r, "Grip", -0.2f, 0.03f, 0.02f, new Color(0.22f, 0.1f, 0.08f), new Color(0.5f, 0.3f, 0.2f));
            A.Pommel(r, "Pommel", -0.245f, 0.024f, f.Fit, true);
            A.Band(r, "BandLow", 0.045f, 0.021f, 0.016f, f.Fit);
            A.Band(r, "BandHigh", 0.55f, 0.021f, 0.018f, f.Fit, 4);
            var helix = new Vector3[41];
            for (int i = 0; i < helix.Length; i++)
            {
                float t = i / 40f, a = t * 4f * Mathf.PI * 2f;
                helix[i] = new Vector3(Mathf.Cos(a) * 0.019f, Mathf.Lerp(0.08f, 0.52f, t), Mathf.Sin(a) * 0.019f);
            }
            A.Put(r, "Spiral", A.Sweep("cinderSpiral", helix, 0.0035f, 0.0035f, 6), Mat.Gold, f.Fit, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.7f;
                A.Glow(r, "Crack" + i, I.Slab(new Vector3(0.0025f, 0.03f, 0.0025f)), A.Hot(f.Glow, 1.3f), new Vector3(Mathf.Cos(a) * 0.0185f, 0.15f + i * 0.06f, Mathf.Sin(a) * 0.0185f), new Vector3(0f, -a * Mathf.Rad2Deg, i % 2 == 0 ? 12f : -12f));
            }
            for (int i = 0; i < 4; i++)
            {
                var claw = MeshKit.Pivot(r, "Claw" + i, new Vector3(0f, 0.56f, 0f), new Vector3(0f, i * 90f + 45f, 0f));
                var path = A.Curve(new Vector3(0.012f, 0f, 0f), new Vector3(0.06f, 0.07f, 0f), new Vector3(0.008f, 0.15f, 0f), 9);
                A.Put(claw, "Prong", A.Sweep("cinderClaw", path, 0.0055f, 0.002f, 7, 1f, true), Mat.Steel, A.DarkIron * 1.6f, Vector3.zero);
            }
            A.Lantern(r, "Crystal", I.Gem(0.026f, 0.1f, 7), I.Gem(0.026f, 0.1f, 7), f.Glow, new Vector3(0f, 0.64f, 0f), default, 0.5f);
            A.Gem(r, "Gem", new Vector3(0f, 0.045f, 0.021f), Vector3.zero, 0.008f, f.Rarity, f.Fit);
            return new Hold(0.75f, 0.6f, 0.1f, 0.5f, 0.02f);
        }

        private static Hold Grimoire(Forge f)
        {
            var r = f.R;
            var hide = new Color(0.26f, 0.13f, 0.3f);
            var vellum = new Color(0.86f, 0.8f, 0.64f);
            var book = MeshKit.Pivot(r, "Book", new Vector3(0f, 0.17f, 0f));
            foreach (float s in new[] { -1f, 1f })
            {
                var half = MeshKit.Pivot(book, "Half", new Vector3(s * 0.006f, 0f, 0f), new Vector3(0f, 0f, s * -9f));
                A.Put(half, "Cover", I.Slab(new Vector3(0.152f, 0.012f, 0.34f)), Mat.Leather, hide, new Vector3(s * 0.078f, 0f, 0f));
                A.Put(half, "Pages", I.Slab(new Vector3(0.14f, 0.028f, 0.318f)), Mat.Cloth, vellum, new Vector3(s * 0.074f, 0.019f, 0f));
                for (int i = 0; i < 3; i++)
                    A.Put(half, "Leaf" + i, I.Slab(new Vector3(0.0025f, 0.022f, 0.32f)), Mat.Cloth, vellum * (0.78f + i * 0.06f), new Vector3(s * (0.144f - i * 0.001f), 0.012f + i * 0.007f, 0f));
                foreach (float z in new[] { -1f, 1f })
                {
                    A.Put(half, "Corner", I.Slab(new Vector3(0.034f, 0.016f, 0.034f)), Mat.Gold, f.Fit, new Vector3(s * 0.14f, 0f, z * 0.158f));
                    A.Put(half, "Stud", I.Orb(0.006f, 10, 6), Mat.Gold, f.Fit * 1.1f, new Vector3(s * 0.13f, -0.009f, z * 0.148f));
                }
                A.Put(half, "Ribbon", I.Slab(new Vector3(0.012f, 0.002f, 0.2f)), Mat.Cloth, new Color(0.6f, 0.08f, 0.08f), new Vector3(s * 0.03f, 0.034f, -0.06f), new Vector3(0f, s * 6f, 0f));
            }
            A.Put(book, "Spine", I.Tube(0.016f, 0.016f, 0.344f, 10), Mat.Leather, hide * 0.8f, new Vector3(0f, -0.006f, -0.172f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 4; i++) A.Put(book, "SpineBand" + i, I.Torus(0.017f, 0.004f, 18, 6), Mat.Leather, hide * 0.65f, new Vector3(0f, -0.006f, -0.12f + i * 0.08f), new Vector3(90f, 0f, 0f));
            var sigil = MeshKit.Pivot(book, "Sigil", new Vector3(0.075f, 0.036f, 0f), new Vector3(0f, 0f, -9f));
            A.Glow(sigil, "Ring", I.Torus(0.045f, 0.0022f, 32, 6), A.Hot(f.Glow, 1.3f), Vector3.zero);
            A.Glow(sigil, "InnerRing", I.Torus(0.028f, 0.0016f, 28, 6), A.Hot(f.Glow, 1.1f), Vector3.zero);
            for (int i = 0; i < 3; i++) A.Glow(sigil, "Stroke" + i, I.Slab(new Vector3(0.003f, 0.0015f, 0.07f)), A.Hot(f.Glow, 1.2f), Vector3.zero, new Vector3(0f, i * 60f, 0f));
            for (int i = 0; i < 5; i++)
            {
                var line = new Vector3(-0.075f, 0.036f, -0.11f + i * 0.045f);
                A.Put(book, "Script" + i, I.Slab(new Vector3(0.09f, 0.0015f, 0.004f)), Mat.Dark, new Color(0.25f, 0.18f, 0.16f), line, new Vector3(0f, 0f, 9f));
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                var at = new Vector3(Mathf.Cos(a) * 0.2f, 0.36f + i * 0.03f, Mathf.Sin(a) * 0.2f);
                A.Glow(r, "Mote" + i, I.Orb(0.016f, 14, 10), A.Hot(f.Glow, 0.85f), at);
                A.Put(r, "MoteCage" + i, I.Torus(0.022f, 0.0018f, 20, 6), Mat.Gold, f.Fit, at, new Vector3(60f, i * 45f, 0f));
            }
            A.Gem(r, "Gem", new Vector3(0.12f, 0.155f, 0f), new Vector3(90f, 0f, 0f), 0.012f, f.Rarity, f.Fit);
            return new Hold(0.4f, 0.25f, 0.04f, 0.15f, 0.02f);
        }

        private static Hold Sunhammer(Forge f)
        {
            var r = f.R;
            var paleSteel = Color.Lerp(f.Steel, new Color(0.9f, 0.82f, 0.6f), 0.35f);
            var gilt = Color.Lerp(f.Fit, ItemKit.Gold, 0.5f);
            A.Put(r, "Haft", I.Tube(0.025f, 0.022f, 0.86f, 10), Mat.Wood, new Color(0.5f, 0.38f, 0.26f), new Vector3(0f, -0.2f, 0f));
            A.Wrap(r, "Grip", -0.18f, 0.06f, 0.026f, new Color(0.85f, 0.8f, 0.7f), gilt, 10f);
            A.Pommel(r, "Pommel", -0.215f, 0.032f, gilt);
            A.Band(r, "BandLow", 0.075f, 0.027f, 0.02f, gilt, 4);
            A.Band(r, "BandHigh", 0.58f, 0.025f, 0.022f, gilt, 4);
            A.Engrave(r, "Engrave", 0.32f, 0.024f, f.Rarity, gilt);
            foreach (float s in new[] { -1f, 1f }) A.Put(r, "Langet", I.Slab(new Vector3(0.006f, 0.1f, 0.016f)), Mat.Gold, gilt, new Vector3(s * 0.024f, 0.62f, 0f));
            var head = MeshKit.Pivot(r, "Head", new Vector3(0f, 0.72f, 0f), new Vector3(0f, 0f, 90f));
            A.Put(head, "Block", I.Lathe("sunHead", new[] { new Vector2(0.001f, -0.15f), new Vector2(0.06f, -0.15f), new Vector2(0.068f, -0.14f), new Vector2(0.07f, -0.1f), new Vector2(0.06f, -0.06f), new Vector2(0.056f, 0f), new Vector2(0.06f, 0.06f), new Vector2(0.07f, 0.1f), new Vector2(0.068f, 0.14f), new Vector2(0.06f, 0.15f), new Vector2(0.001f, 0.15f) }, 10), Mat.Steel, paleSteel, Vector3.zero);
            foreach (float y in new[] { -0.12f, 0.12f }) A.Put(head, "Rim", I.Torus(0.07f, 0.007f, 32, 8), Mat.Gold, gilt, new Vector3(0f, y, 0f));
            foreach (float y in new[] { -0.152f, 0.152f }) A.Put(head, "Face", I.Cabochon(0.05f, 0.012f), Mat.Steel, paleSteel * 1.1f, new Vector3(0f, y, 0f), new Vector3(y > 0f ? 0f : 180f, 0f, 0f));
            var sun = MeshKit.Pivot(r, "Sun", new Vector3(0f, 0.72f, 0.06f), new Vector3(90f, 0f, 0f));
            A.Put(sun, "Disc", I.Cabochon(0.042f, 0.012f), Mat.Gold, gilt, Vector3.zero);
            A.Glow(sun, "Core", I.Cabochon(0.022f, 0.012f), A.Hot(f.Glow, 1.5f), Vector3.up * 0.008f);
            for (int i = 0; i < 12; i++)
            {
                var dir = Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward;
                A.Put(sun, "Ray" + i, I.Thorn(0.008f, i % 2 == 0 ? 0.05f : 0.03f), Mat.Gold, gilt, dir * 0.04f + Vector3.up * 0.002f, Toward(dir));
            }
            A.Put(r, "Finial", I.Lathe("sunFinial", new[] { new Vector2(0.02f, 0f), new Vector2(0.024f, 0.012f), new Vector2(0.012f, 0.03f), new Vector2(0.016f, 0.045f), new Vector2(0.004f, 0.08f) }, 10), Mat.Gold, gilt, new Vector3(0f, 0.785f, 0f));
            A.Put(r, "FinialOrb", I.Orb(0.012f, 14, 10), Mat.Gold, gilt * 1.1f, new Vector3(0f, 0.835f, 0f));
            A.Gem(r, "Gem", new Vector3(0f, 0.72f, -0.06f), new Vector3(0f, 180f, 0f), 0.014f, f.Rarity, gilt);
            return new Hold(0.85f, 0.72f, 0.36f, 0.6f, 0.025f);
        }

        private static Hold VotiveLamp(Forge f)
        {
            var r = f.R;
            var gilt = Color.Lerp(f.Fit, ItemKit.Gold, 0.5f);
            A.Put(r, "Handle", I.Tube(0.02f, 0.018f, 0.62f, 10), Mat.Wood, new Color(0.45f, 0.33f, 0.22f), new Vector3(0f, -0.2f, 0f));
            A.Wrap(r, "Grip", -0.17f, 0.06f, 0.021f, new Color(0.85f, 0.8f, 0.7f), gilt, 10f);
            A.Pommel(r, "Pommel", -0.215f, 0.026f, gilt);
            A.Band(r, "Band", 0.08f, 0.022f, 0.018f, gilt, 4);
            A.Engrave(r, "Engrave", 0.26f, 0.019f, f.Rarity, gilt);
            A.Put(r, "Base", I.Lathe("lampBase", new[] { new Vector2(0.02f, 0f), new Vector2(0.03f, 0.02f), new Vector2(0.075f, 0.04f), new Vector2(0.08f, 0.055f), new Vector2(0.07f, 0.065f) }, 12), Mat.Gold, gilt, new Vector3(0f, 0.38f, 0f));
            for (int i = 0; i < 6; i++)
            {
                var dir = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                var bar = new[] { dir * 0.068f + Vector3.up * 0.44f, dir * 0.08f + Vector3.up * 0.52f, dir * 0.062f + Vector3.up * 0.6f };
                A.Put(r, "Bar" + i, A.Sweep("lampBar", A.Curve(bar[0], bar[1] * 1.05f, bar[2], 7), 0.0045f, 0.004f, 7), Mat.Gold, gilt, Vector3.zero, new Vector3(0f, 0f, 0f));
                A.Put(r, "Rivet" + i, I.Orb(0.006f, 10, 6), Mat.Gold, gilt * 1.1f, dir * 0.075f + Vector3.up * 0.445f);
            }
            A.Put(r, "Glass", I.Lathe("lampGlass", new[] { new Vector2(0.001f, 0.44f), new Vector2(0.062f, 0.445f), new Vector2(0.072f, 0.52f), new Vector2(0.056f, 0.6f), new Vector2(0.001f, 0.605f) }, 12), Mat.Smoke, new Color(1f, 0.9f, 0.65f, 0.28f), Vector3.zero);
            A.Put(r, "Candle", I.Tube(0.018f, 0.016f, 0.07f, 12), Mat.Cloth, new Color(0.95f, 0.9f, 0.78f), new Vector3(0f, 0.445f, 0f));
            A.Put(r, "Drip", I.Orb(0.02f, 12, 8), Mat.Cloth, new Color(0.95f, 0.9f, 0.78f), new Vector3(0f, 0.51f, 0f), Vector3.zero, new Vector3(1.1f, 0.4f, 1.1f));
            A.Glow(r, "Flame", I.Lathe("lampFlame", new[] { new Vector2(0.001f, 0f), new Vector2(0.012f, 0.012f), new Vector2(0.01f, 0.03f), new Vector2(0.001f, 0.055f) }, 10), A.Hot(f.Glow, 1.8f), new Vector3(0f, 0.515f, 0f));
            A.Put(r, "Roof", I.Lathe("lampRoof", new[] { new Vector2(0.07f, 0f), new Vector2(0.074f, 0.012f), new Vector2(0.05f, 0.04f), new Vector2(0.02f, 0.07f), new Vector2(0.012f, 0.1f), new Vector2(0.004f, 0.12f) }, 12), Mat.Gold, gilt, new Vector3(0f, 0.6f, 0f));
            A.Put(r, "CrossV", I.Slab(new Vector3(0.008f, 0.06f, 0.008f)), Mat.Gold, gilt * 1.1f, new Vector3(0f, 0.745f, 0f));
            A.Put(r, "CrossH", I.Slab(new Vector3(0.034f, 0.008f, 0.008f)), Mat.Gold, gilt * 1.1f, new Vector3(0f, 0.755f, 0f));
            A.Put(r, "Ring", I.Torus(0.016f, 0.0035f, 18, 6), Mat.Gold, gilt, new Vector3(0f, 0.7f, 0f), new Vector3(90f, 0f, 0f));
            A.Gem(r, "Gem", new Vector3(0f, 0.41f, 0.078f), new Vector3(-20f, 0f, 0f), 0.01f, f.Rarity, gilt);
            return new Hold(0.75f, 0.52f, 0.1f, 0.34f, 0.02f);
        }

        private static Hold Rapier(Forge f)
        {
            var r = f.R;
            A.Wrap(r, "Grip", -0.1f, 0.075f, 0.016f, new Color(0.12f, 0.1f, 0.1f), f.Fit * 0.9f, 22f);
            A.Pommel(r, "Pommel", -0.122f, 0.026f, f.Fit);
            A.Put(r, "Cup", I.Lathe("rapierCup", new[] { new Vector2(0.012f, 0f), new Vector2(0.04f, 0.008f), new Vector2(0.058f, 0.025f), new Vector2(0.064f, 0.045f), new Vector2(0.062f, 0.05f) }, 14), Mat.Gold, f.Fit, new Vector3(0f, 0.075f, 0f));
            A.Put(r, "CupRim", I.Torus(0.062f, 0.0045f, 32, 6), Mat.Gold, f.Fit * 1.1f, new Vector3(0f, 0.125f, 0f));
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f * Mathf.Deg2Rad;
                A.Put(r, "Pierce" + i, I.Orb(0.0055f, 10, 6), Mat.Dark, new Color(0.05f, 0.04f, 0.04f), new Vector3(Mathf.Cos(a) * 0.05f, 0.098f, Mathf.Sin(a) * 0.05f), Vector3.zero, new Vector3(1f, 0.6f, 1f));
            }
            A.Guard(r, "Quillon", 0.13f, 0.24f, 0.009f, f.Fit, 18f);
            var bow = A.Curve(new Vector3(0.006f, 0.12f, 0.058f), new Vector3(0.012f, 0.01f, 0.11f), new Vector3(0f, -0.1f, 0.03f), 10);
            A.Put(r, "KnuckleBow", A.Sweep("rapierBow", bow, 0.005f, 0.0042f, 7), Mat.Gold, f.Fit, Vector3.zero);
            foreach (float s in new[] { -1f, 1f }) A.Put(r, "SideRing", I.Torus(0.026f, 0.0035f, 22, 6), Mat.Gold, f.Fit, new Vector3(s * 0.03f, 0.14f, 0f), new Vector3(0f, 0f, 90f));
            A.Put(r, "Ricasso", I.Slab(new Vector3(0.022f, 0.05f, 0.008f)), Mat.Steel, f.Steel, new Vector3(0f, 0.16f, 0f));
            A.Put(r, "Blade", A.Blade(0.82f, 0.012f, 0.0045f, 0.7f, 0.14f, 0.55f), Mat.Steel, f.Steel * 1.1f, new Vector3(0f, 0.18f, 0f));
            A.Gem(r, "Gem", new Vector3(0f, 0.132f, 0.012f), Vector3.zero, 0.007f, f.Rarity, f.Fit);
            return new Hold(1f, 0.6f, 0.19f, 0.42f, 0.011f);
        }

        private static Hold Knives(Forge f)
        {
            var r = f.R;
            for (int i = -1; i <= 1; i++)
            {
                var kn = MeshKit.Pivot(r, "Knife" + i, new Vector3(i * 0.05f, 0.05f, i * 0.02f), new Vector3(0f, 0f, -i * 22f));
                A.Wrap(kn, "Grip", -0.05f, 0.045f, 0.011f, new Color(0.12f, 0.1f, 0.1f), new Color(0.45f, 0.4f, 0.36f), 18f);
                A.Put(kn, "Ring", I.Torus(0.015f, 0.0035f, 20, 6), Mat.Steel, f.Steel, new Vector3(0f, -0.066f, 0f), new Vector3(90f, 0f, 0f));
                A.Put(kn, "Guard", I.Slab(new Vector3(0.046f, 0.008f, 0.014f)), Mat.Gold, f.Fit, new Vector3(0f, 0.05f, 0f));
                foreach (float s in new[] { -1f, 1f }) A.Put(kn, "GuardEnd", I.Orb(0.006f, 10, 6), Mat.Gold, f.Fit, new Vector3(s * 0.025f, 0.05f, 0f));
                A.Put(kn, "Blade", A.Blade(0.2f, 0.017f, 0.0035f, 0f, 0.34f, 0.72f), Mat.Steel, f.Steel * 1.1f, new Vector3(0f, 0.054f, 0f));
                if (i == 0) A.Gem(kn, "Gem", new Vector3(0f, 0.05f, 0.008f), Vector3.zero, 0.006f, f.Rarity, f.Fit);
            }
            return new Hold(0.4f, 0.2f, 0.0f, 0.09f, 0.013f);
        }

        private static Hold Shortbow(Forge f)
        {
            var r = f.R;
            var yew = new Color(0.42f, 0.27f, 0.15f);
            var riser = A.Curve(new Vector3(0f, -0.13f, 0f), new Vector3(0f, 0f, 0.03f), new Vector3(0f, 0.13f, 0f), 9);
            A.Put(r, "Riser", A.Sweep("bowRiser", riser, 0.021f, 0.019f, 10, 0.8f), Mat.Wood, yew * 0.8f, Vector3.zero);
            A.Wrap(r, "Grip", -0.055f, 0.05f, 0.022f, A.Hide, A.Cord, 18f);
            A.Put(r, "Shelf", I.Slab(new Vector3(0.012f, 0.018f, 0.03f)), Mat.Bone, A.Bone, new Vector3(0.012f, 0.06f, 0.01f));
            foreach (float s in new[] { -1f, 1f })
            {
                var limb = A.Curve(new Vector3(0f, s * 0.12f, 0.002f), new Vector3(0f, s * 0.34f, -0.13f), new Vector3(0f, s * 0.45f, -0.03f), 12);
                A.Put(r, "Limb", A.Sweep("bowLimb" + s, limb, 0.0085f, 0.0045f, 8, 2.4f), Mat.Wood, yew, Vector3.zero);
                A.Put(r, "Throat", I.Torus(0.019f, 0.004f, 20, 6), Mat.Leather, A.Cord, new Vector3(0f, s * 0.13f, 0.002f));
                var end = limb[limb.Length - 1];
                var dir = (end - limb[limb.Length - 2]).normalized;
                A.Put(r, "Horn", I.Thorn(0.0085f, 0.045f), Mat.Bone, A.Bone, end, Toward(dir));
                A.Put(r, "Nock", I.Torus(0.008f, 0.0025f, 16, 6), Mat.Gold, f.Fit, end + dir * 0.006f);
            }
            A.Rod(r, "String", new Vector3(0f, -0.455f, -0.028f), new Vector3(0f, 0.455f, -0.028f), 0.0016f, 0.0016f, Mat.Cloth, new Color(0.88f, 0.84f, 0.72f));
            A.Put(r, "Serving", I.Tube(0.0028f, 0.0028f, 0.06f, 8), Mat.Cloth, new Color(0.3f, 0.22f, 0.16f), new Vector3(0f, -0.03f, -0.028f));
            A.Gem(r, "Gem", new Vector3(0f, 0.09f, 0.02f), Vector3.zero, 0.009f, f.Rarity, f.Fit);
            A.Engrave(r, "Engrave", -0.08f, 0.019f, f.Rarity, f.Fit);
            return new Hold(0.45f, 0.1f, -0.11f, 0.11f, 0.022f);
        }

        private static Hold Crossbow(Forge f)
        {
            var r = f.R;
            var wood = new Color(0.33f, 0.21f, 0.13f);
            A.Put(r, "Tiller", I.Slab(new Vector3(0.05f, 0.56f, 0.056f)), Mat.Wood, wood, new Vector3(0f, 0.3f, 0f));
            A.Put(r, "Butt", I.Slab(new Vector3(0.058f, 0.2f, 0.09f)), Mat.Wood, wood * 0.85f, new Vector3(0f, -0.02f, 0.015f), new Vector3(-12f, 0f, 0f));
            A.Put(r, "ButtPlate", I.Slab(new Vector3(0.062f, 0.014f, 0.094f)), Mat.Steel, f.Steel, new Vector3(0f, -0.12f, 0.036f), new Vector3(-12f, 0f, 0f));
            A.Put(r, "Rail", I.Slab(new Vector3(0.018f, 0.44f, 0.008f)), Mat.Bone, A.Bone, new Vector3(0f, 0.36f, -0.031f));
            foreach (float y in new[] { 0.14f, 0.46f })
            {
                A.Put(r, "Strap", I.Slab(new Vector3(0.056f, 0.022f, 0.062f)), Mat.Steel, A.DarkIron * 1.5f, new Vector3(0f, y, 0f));
                ItemKit.Rivets(r, "StrapRivet", new Vector3(0f, y, 0f), Vector3.up, 0.03f, 4, 0.0045f, f.Fit, 0.78f);
            }
            A.Put(r, "Nose", I.Slab(new Vector3(0.07f, 0.06f, 0.07f)), Mat.Steel, f.Steel, new Vector3(0f, 0.585f, 0f));
            var prod = A.Curve(new Vector3(-0.27f, 0.5f, 0f), new Vector3(0f, 0.66f, 0f), new Vector3(0.27f, 0.5f, 0f), 14);
            A.Put(r, "Prod", A.Sweep("crossProd", prod, 0.013f, 0.013f, 8, 0.5f, true, 90f), Mat.Steel, f.Steel, Vector3.zero);
            foreach (float s in new[] { -1f, 1f })
            {
                var tip = new Vector3(s * 0.27f, 0.5f, 0f);
                A.Put(r, "ProdCap", I.Orb(0.012f, 12, 8), Mat.Gold, f.Fit, tip);
                A.Rod(r, "String", tip + new Vector3(0f, 0f, -0.012f), new Vector3(0f, 0.36f, -0.036f), 0.0018f, 0.0018f, Mat.Cloth, new Color(0.88f, 0.84f, 0.72f));
                A.Put(r, "Lashing", I.Torus(0.02f, 0.004f, 18, 6), Mat.Leather, A.Cord, new Vector3(s * 0.05f, 0.575f, 0f), new Vector3(0f, 0f, 90f));
            }
            A.Put(r, "Nut", I.Orb(0.012f, 12, 8), Mat.Bone, A.Bone, new Vector3(0f, 0.36f, -0.034f));
            var stirrup = A.Arc(0.045f, 0f, 180f, 10);
            for (int i = 0; i < stirrup.Length; i++) stirrup[i] = new Vector3(stirrup[i].x, 0.62f + stirrup[i].z, 0f);
            A.Put(r, "Stirrup", A.Sweep("crossStirrup", stirrup, 0.006f, 0.006f, 7), Mat.Steel, A.DarkIron * 1.6f, Vector3.zero);
            var lever = A.Curve(new Vector3(0f, 0.3f, 0.03f), new Vector3(0f, 0.16f, 0.075f), new Vector3(0f, 0.04f, 0.05f), 9);
            A.Put(r, "Trigger", A.Sweep("crossTrigger", lever, 0.0065f, 0.005f, 7, 0.6f, true), Mat.Steel, A.DarkIron * 1.6f, Vector3.zero);
            A.Rod(r, "Bolt", new Vector3(0f, 0.37f, -0.04f), new Vector3(0f, 0.6f, -0.04f), 0.0055f, 0.0055f, Mat.Wood, new Color(0.55f, 0.42f, 0.28f));
            A.Put(r, "BoltHead", A.Blade(0.05f, 0.009f, 0.0045f, 0f, 0.6f, 0.9f), Mat.Steel, f.Steel, new Vector3(0f, 0.6f, -0.04f));
            foreach (float a in new[] { -40f, 40f }) A.Put(r, "Vane", I.Slab(new Vector3(0.0015f, 0.05f, 0.016f)), Mat.Cloth, new Color(0.75f, 0.2f, 0.15f), new Vector3(0f, 0.4f, -0.046f), new Vector3(0f, a, 0f));
            A.Put(r, "Crank", I.Torus(0.03f, 0.005f, 22, 6), Mat.Steel, f.Steel, new Vector3(0.034f, 0.06f, 0f), new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 4; i++) A.Put(r, "Spoke" + i, I.Slab(new Vector3(0.004f, 0.056f, 0.004f)), Mat.Steel, f.Steel, new Vector3(0.034f, 0.06f, 0f), new Vector3(i * 45f, 0f, 0f));
            A.Gem(r, "Gem", new Vector3(0f, 0.585f, 0.036f), Vector3.zero, 0.012f, f.Rarity, f.Fit);
            return new Hold(0.85f, 0.5f, 0.2f, 0.42f, 0.04f);
        }

        private static Hold CatONine(Forge f)
        {
            var r = f.R;
            var lash = new Color(0.32f, 0.1f, 0.09f);
            A.Put(r, "Handle", I.Lathe("catHandle", new[] { new Vector2(0.02f, -0.1f), new Vector2(0.023f, -0.06f), new Vector2(0.021f, 0.05f), new Vector2(0.024f, 0.15f), new Vector2(0.02f, 0.18f) }, 10), Mat.Bone, new Color(0.72f, 0.64f, 0.52f), Vector3.zero);
            A.Wrap(r, "Grip", -0.07f, 0.11f, 0.023f, new Color(0.35f, 0.08f, 0.07f), new Color(0.55f, 0.15f, 0.12f), 18f);
            A.Pommel(r, "Pommel", -0.12f, 0.026f, f.Fit, true);
            A.Band(r, "Collar", 0.18f, 0.024f, 0.022f, f.Fit, 6);
            A.Engrave(r, "Engrave", 0.13f, 0.024f, f.Rarity, f.Fit);
            for (int i = 0; i < 9; i++)
            {
                float yaw = i * 40f, spread = 0.07f + (i % 3) * 0.035f;
                var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var start = new Vector3(0f, 0.19f, 0f) + dir * 0.008f;
                var path = A.Curve(start, start + Vector3.up * 0.2f + dir * spread, start + Vector3.up * (0.36f - (i % 2) * 0.05f) + dir * (spread * 2.2f), 9);
                A.Put(r, "Lash" + i, A.Sweep("catLash" + i, path, 0.0052f, 0.0036f, 6), Mat.Leather, i % 2 == 0 ? lash : lash * 1.2f, Vector3.zero);
                foreach (int k in new[] { 3, 6 }) A.Put(r, "Knot" + i + "_" + k, I.Orb(0.0085f, 10, 8), Mat.Leather, lash * 0.9f, path[k]);
                var end = path[path.Length - 1];
                A.Put(r, "Barb" + i, I.Thorn(0.007f, 0.026f), Mat.Steel, f.Steel, end, Toward(end - path[path.Length - 2]));
            }
            A.Gem(r, "Gem", new Vector3(0f, 0.18f, 0.025f), Vector3.zero, 0.008f, f.Rarity, f.Fit);
            return new Hold(0.65f, 0.4f, -0.05f, 0.16f, 0.024f);
        }

        private static Hold HookChain(Forge f)
        {
            var r = f.R;
            var rust = Color.Lerp(f.Steel, new Color(0.5f, 0.24f, 0.18f), 0.45f);
            A.Put(r, "Handle", I.Tube(0.024f, 0.022f, 0.28f, 10), Mat.Wood, A.DarkWood, new Vector3(0f, -0.13f, 0f));
            A.Wrap(r, "Grip", -0.11f, 0.11f, 0.025f, new Color(0.3f, 0.12f, 0.1f), A.Cord, 18f);
            A.Pommel(r, "Pommel", -0.14f, 0.028f, f.Fit);
            A.Put(r, "Cap", I.Lathe("hookCap", new[] { new Vector2(0.026f, 0f), new Vector2(0.03f, 0.02f), new Vector2(0.02f, 0.04f), new Vector2(0.01f, 0.05f) }, 10), Mat.Steel, rust, new Vector3(0f, 0.14f, 0f));
            A.Put(r, "Eye", I.Torus(0.014f, 0.0045f, 18, 6), Mat.Steel, rust, new Vector3(0f, 0.2f, 0f), new Vector3(90f, 0f, 0f));
            I.Chain(r, "Link", new Vector3(0f, 0.215f, 0f), new Vector3(-0.07f, 0.58f, 0f), 0.04f, rust);
            var hook = MeshKit.Pivot(r, "Hook", new Vector3(-0.07f, 0.6f, 0f), new Vector3(0f, 0f, -8f));
            var path = new System.Collections.Generic.List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(0f, 0.06f, 0f), new Vector3(0f, 0.12f, 0f) };
            foreach (var p in A.Arc(0.048f, 180f, 0f, 9)) path.Add(new Vector3(0.048f + p.x, 0.12f + p.z, 0f));
            path.Add(new Vector3(0.096f, 0.08f, 0f));
            path.Add(new Vector3(0.094f, 0.05f, 0f));
            A.Put(hook, "Bend", A.Sweep("hookBend", path.ToArray(), 0.015f, 0.003f, 8, 0.75f, true, 90f), Mat.Steel, rust, Vector3.zero);
            A.Put(hook, "Ring", I.Torus(0.016f, 0.005f, 18, 6), Mat.Steel, rust, new Vector3(0f, -0.012f, 0f), new Vector3(90f, 0f, 0f));
            A.Put(hook, "Barb", I.Thorn(0.008f, 0.035f), Mat.Steel, rust, new Vector3(0.093f, 0.065f, 0f), new Vector3(0f, 0f, -150f));
            foreach (float y in new[] { 0.05f, 0.09f }) A.Put(hook, "BackBarb", I.Thorn(0.007f, 0.026f), Mat.Steel, rust, new Vector3(-0.012f, y, 0f), new Vector3(0f, 0f, 120f));
            A.Glow(hook, "Blood", I.Orb(0.006f, 10, 6), new Color(0.75f, 0.06f, 0.05f) * 0.9f, new Vector3(0.094f, 0.043f, 0f), Vector3.zero, new Vector3(1f, 1.6f, 1f));
            A.Gem(r, "Gem", new Vector3(0f, 0.15f, 0.028f), Vector3.zero, 0.009f, f.Rarity, f.Fit);
            return new Hold(0.75f, 0.55f, -0.06f, 0.12f, 0.025f);
        }

        private static Hold RotwoodCane(Forge f)
        {
            var r = f.R;
            var rot = new Color(0.3f, 0.28f, 0.17f);
            var cane = new Vector3[16];
            for (int i = 0; i < cane.Length; i++)
            {
                float t = i / 15f, y = Mathf.Lerp(-0.26f, 0.58f, t);
                float wob = Mathf.Clamp01((Mathf.Abs(y - 0.01f) - 0.08f) / 0.1f);
                cane[i] = new Vector3(Mathf.Sin(t * 13f) * 0.012f * wob, y, Mathf.Cos(t * 9f) * 0.01f * wob);
            }
            A.Put(r, "Cane", A.Sweep("rotCane", cane, 0.02f, 0.016f, 9), Mat.Wood, rot, Vector3.zero);
            A.Wrap(r, "Grip", -0.07f, 0.09f, 0.021f, new Color(0.14f, 0.12f, 0.1f), new Color(0.32f, 0.36f, 0.2f), 16f);
            foreach (int i in new[] { 3, 10, 12 }) A.Put(r, "Knot" + i, I.Orb(0.016f, 12, 8), Mat.Wood, rot * 0.8f, cane[i] + new Vector3(0.012f, 0f, 0.006f), Vector3.zero, new Vector3(1f, 1.4f, 1f));
            for (int i = 0; i < 3; i++)
            {
                var at = cane[4 + i * 3];
                float a = i * 130f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                A.Put(r, "Fungus" + i, I.Lathe("rotFungus", new[] { new Vector2(0.001f, 0f), new Vector2(0.03f, 0.002f), new Vector2(0.034f, 0.008f), new Vector2(0.02f, 0.014f), new Vector2(0.001f, 0.016f) }, 10), Mat.Cloth, new Color(0.62f, 0.6f, 0.38f), at + dir * 0.015f, new Vector3(0f, a, 0f), new Vector3(1f, 1f, 0.6f));
                A.Glow(r, "Spore" + i, I.Orb(0.005f, 10, 6), A.Hot(f.Glow, 1.2f), at + dir * 0.03f + Vector3.up * 0.012f);
            }
            A.Put(r, "Ferrule", I.Tube(0.019f, 0.016f, 0.05f, 10), Mat.Steel, A.DarkIron * 1.6f, new Vector3(cane[0].x, -0.29f, cane[0].z));
            var top = cane[cane.Length - 1];
            A.Put(r, "Cup", I.Lathe("rotCup", new[] { new Vector2(0.016f, 0f), new Vector2(0.03f, 0.02f), new Vector2(0.036f, 0.035f), new Vector2(0.032f, 0.04f) }, 12), Mat.Gold, f.Fit, top);
            A.Glow(r, "Vial", I.Orb(0.03f, 16, 12), A.Hot(f.Glow, 0.9f), top + Vector3.up * 0.07f, Vector3.zero, new Vector3(1f, 1.15f, 1f));
            for (int i = 0; i < 4; i++)
            {
                var claw = MeshKit.Pivot(r, "Cage" + i, top, new Vector3(0f, i * 90f + 45f, 0f));
                A.Put(claw, "Bar", A.Sweep("rotCage", A.Curve(new Vector3(0.032f, 0.035f, 0f), new Vector3(0.05f, 0.075f, 0f), new Vector3(0.006f, 0.115f, 0f), 8), 0.0035f, 0.003f, 6), Mat.Gold, f.Fit, Vector3.zero);
            }
            A.Put(r, "Finial", I.Orb(0.01f, 12, 8), Mat.Gold, f.Fit * 1.1f, top + Vector3.up * 0.118f);
            A.Gem(r, "Gem", top + new Vector3(0f, 0.025f, 0.034f), Vector3.zero, 0.008f, f.Rarity, f.Fit);
            return new Hold(0.75f, 0.6f, 0.12f, 0.4f, 0.019f);
        }

        private static Hold BileFlask(Forge f)
        {
            var r = f.R;
            A.Put(r, "Glass", I.Lathe("bileGlass", new[] { new Vector2(0.001f, -0.27f), new Vector2(0.05f, -0.262f), new Vector2(0.085f, -0.225f), new Vector2(0.094f, -0.17f), new Vector2(0.08f, -0.1f), new Vector2(0.04f, -0.06f), new Vector2(0.024f, -0.03f), new Vector2(0.022f, 0.05f), new Vector2(0.027f, 0.058f) }, 14), Mat.Smoke, new Color(0.75f, 0.95f, 0.8f, 0.3f), Vector3.zero);
            A.Glow(r, "Bile", I.Lathe("bileFill", new[] { new Vector2(0.001f, -0.262f), new Vector2(0.045f, -0.255f), new Vector2(0.078f, -0.222f), new Vector2(0.086f, -0.17f), new Vector2(0.08f, -0.135f), new Vector2(0.001f, -0.135f) }, 14), A.Hot(f.Glow, 0.95f), Vector3.zero);
            for (int i = 0; i < 4; i++) A.Glow(r, "Bubble" + i, I.Orb(0.007f + i * 0.002f, 10, 6), A.Hot(f.Glow, 1.3f), new Vector3(Mathf.Cos(i * 2.2f) * 0.04f, -0.2f + i * 0.015f, Mathf.Sin(i * 2.2f) * 0.04f));
            A.Put(r, "Label", I.Slab(new Vector3(0.07f, 0.05f, 0.004f)), Mat.Cloth, new Color(0.8f, 0.74f, 0.58f), new Vector3(0f, -0.18f, 0.092f), new Vector3(0f, 0f, 4f));
            A.Put(r, "LabelMark", I.Slab(new Vector3(0.035f, 0.006f, 0.002f)), Mat.Dark, new Color(0.25f, 0.1f, 0.08f), new Vector3(0f, -0.175f, 0.095f), new Vector3(0f, 0f, 40f));
            A.Put(r, "LabelMark2", I.Slab(new Vector3(0.035f, 0.006f, 0.002f)), Mat.Dark, new Color(0.25f, 0.1f, 0.08f), new Vector3(0f, -0.175f, 0.095f), new Vector3(0f, 0f, -40f));
            foreach (float y in new[] { -0.035f, 0.0f, 0.035f }) A.Put(r, "NeckBand", I.Torus(0.024f, 0.0035f, 20, 6), Mat.Gold, f.Fit, new Vector3(0f, y, 0f));
            A.Put(r, "Cork", I.Tube(0.021f, 0.024f, 0.04f, 10), Mat.Wood, new Color(0.62f, 0.46f, 0.3f), new Vector3(0f, 0.05f, 0f));
            A.Put(r, "Wax", I.Lathe("bileWax", new[] { new Vector2(0.03f, 0f), new Vector2(0.031f, 0.012f), new Vector2(0.02f, 0.022f), new Vector2(0.001f, 0.026f) }, 12), Mat.Cloth, new Color(0.5f, 0.06f, 0.05f), new Vector3(0f, 0.07f, 0f));
            for (int i = 0; i < 3; i++) A.Put(r, "WaxDrip" + i, I.Orb(0.007f, 10, 6), Mat.Cloth, new Color(0.5f, 0.06f, 0.05f), new Vector3(Mathf.Cos(i * 2.1f) * 0.028f, 0.064f - i * 0.006f, Mathf.Sin(i * 2.1f) * 0.028f), Vector3.zero, new Vector3(1f, 2f, 1f));
            var bale = A.Arc(0.03f, 0f, 180f, 10);
            for (int i = 0; i < bale.Length; i++) bale[i] = new Vector3(bale[i].x, 0.06f + bale[i].z * 0.9f, 0f);
            A.Put(r, "Bale", A.Sweep("bileBale", bale, 0.0025f, 0.0025f, 6), Mat.Gold, f.Fit, Vector3.zero);
            var sling = A.Curve(new Vector3(0.024f, 0.01f, 0f), new Vector3(0.09f, -0.06f, 0.04f), new Vector3(0.05f, -0.1f, 0.07f), 9);
            A.Put(r, "Sling", A.Sweep("bileSling", sling, 0.004f, 0.004f, 6), Mat.Leather, A.Cord, Vector3.zero);
            A.Gem(r, "Gem", new Vector3(0f, 0.0f, 0.026f), Vector3.zero, 0.007f, f.Rarity, f.Fit);
            return new Hold(0.1f, -0.13f, -0.05f, 0.04f, 0.025f);
        }

        private static Hold BallAndChain(Forge f)
        {
            var r = f.R;
            var iron = A.DarkIron * 1.3f;
            A.Put(r, "Handle", I.Tube(0.026f, 0.024f, 0.3f, 10), Mat.Wood, A.DarkWood, new Vector3(0f, -0.12f, 0f));
            A.Wrap(r, "Grip", -0.1f, 0.12f, 0.027f, A.Hide, A.Cord, 16f);
            A.Pommel(r, "Pommel", -0.135f, 0.032f, f.Fit);
            A.Put(r, "Cap", I.Lathe("ballCap", new[] { new Vector2(0.03f, 0f), new Vector2(0.034f, 0.025f), new Vector2(0.024f, 0.045f), new Vector2(0.012f, 0.055f) }, 10), Mat.Steel, f.Steel, new Vector3(0f, 0.17f, 0f));
            A.Put(r, "Eye", I.Torus(0.017f, 0.005f, 18, 6), Mat.Steel, f.Steel, new Vector3(0f, 0.24f, 0f), new Vector3(90f, 0f, 0f));
            I.Chain(r, "Link", new Vector3(0f, 0.255f, 0f), new Vector3(0.09f, 0.6f, 0f), 0.05f, f.Steel * 0.85f);
            var ball = new Vector3(0.1f, 0.74f, 0f);
            A.Put(r, "Ball", I.Orb(0.125f, 22, 16), Mat.Steel, iron, ball);
            A.Put(r, "Shackle", I.Torus(0.024f, 0.007f, 20, 6), Mat.Steel, f.Steel, ball + new Vector3(-0.01f, -0.135f, 0f), new Vector3(0f, 0f, 90f));
            foreach (var e in new[] { Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0f, 0f, 90f) })
                A.Put(r, "Strap", I.Torus(0.126f, 0.01f, 36, 8), Mat.Steel, f.Steel * 0.9f, ball, e);
            I.Rivets(r, "StrapRivet", ball, Vector3.up, 0.131f, 8, 0.008f, f.Fit, 0.39f);
            for (int i = 0; i < 8; i++)
            {
                float phi = Mathf.Acos(1f - 2f * (i + 0.5f) / 8f), th = i * 2.4f + 0.4f;
                var dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                if (dir.y < -0.8f) continue;
                A.Put(r, "Spike" + i, I.Thorn(0.026f, 0.085f), Mat.Steel, f.Steel, ball + dir * 0.115f, Toward(dir));
            }
            A.Put(r, "Plate", I.Cabochon(0.042f, 0.01f), Mat.Steel, f.Steel, ball + new Vector3(0f, 0f, 0.122f), new Vector3(90f, 0f, 0f));
            A.Glow(r, "Brand", I.Cabochon(0.024f, 0.012f), A.Hot(f.Glow, 1.4f), ball + new Vector3(0f, 0f, 0.13f), new Vector3(90f, 0f, 0f));
            A.Gem(r, "Gem", new Vector3(0f, 0.19f, 0.03f), Vector3.zero, 0.009f, f.Rarity, f.Fit);
            A.Engrave(r, "Engrave", 0.15f, 0.025f, f.Rarity, f.Fit);
            return new Hold(0.85f, 0.74f, -0.08f, 0.13f, 0.027f);
        }

        private static Hold GibbetHook(Forge f)
        {
            var r = f.R;
            A.Put(r, "Shaft", I.Tube(0.021f, 0.019f, 0.72f, 10), Mat.Wood, A.DarkWood, new Vector3(0f, -0.2f, 0f));
            A.Wrap(r, "Grip", -0.18f, 0.05f, 0.022f, A.Hide, A.Cord, 16f);
            A.Pommel(r, "Pommel", -0.215f, 0.028f, f.Fit, true);
            A.Band(r, "BandLow", 0.065f, 0.023f, 0.018f, f.Fit, 4);
            A.Band(r, "BandHigh", 0.4f, 0.022f, 0.02f, f.Fit, 4);
            A.Engrave(r, "Engrave", 0.25f, 0.021f, f.Rarity, f.Fit);
            A.Put(r, "Collar", I.Lathe("gibbetCollar", new[] { new Vector2(0.022f, 0f), new Vector2(0.036f, 0.02f), new Vector2(0.038f, 0.05f), new Vector2(0.026f, 0.07f) }, 12), Mat.Steel, f.Steel, new Vector3(0f, 0.48f, 0f));
            I.Rivets(r, "CollarRivet", new Vector3(0f, 0.515f, 0f), Vector3.up, 0.039f, 6, 0.005f, f.Fit);
            var tine = new System.Collections.Generic.List<Vector3>();
            tine.AddRange(A.Curve(new Vector3(0.015f, 0f, 0f), new Vector3(0.07f, 0.08f, 0f), new Vector3(0.09f, 0.2f, 0f), 8));
            foreach (var p in A.Arc(0.03f, 0f, 200f, 8)) tine.Add(new Vector3(0.06f + p.x, 0.2f + p.z, 0f));
            tine.RemoveAt(8);
            for (int i = 0; i < 3; i++)
            {
                var prong = MeshKit.Pivot(r, "Prong" + i, new Vector3(0f, 0.53f, 0f), new Vector3(0f, i * 120f, 0f));
                A.Put(prong, "Tine", A.Sweep("gibbetTine", tine.ToArray(), 0.012f, 0.0025f, 7, 0.8f, true, 90f), Mat.Steel, f.Steel, Vector3.zero);
                A.Put(prong, "Barb", I.Thorn(0.006f, 0.024f), Mat.Steel, f.Steel, new Vector3(0.05f, 0.08f, 0f), new Vector3(0f, 0f, -40f));
            }
            A.Put(r, "Spike", A.Blade(0.2f, 0.016f, 0.007f, 0f, 0.45f, 0.85f), Mat.Steel, f.Steel, new Vector3(0f, 0.55f, 0f));
            A.Glow(r, "Glint", I.Orb(0.008f, 12, 8), A.Hot(f.Glow, 1.4f), new Vector3(0f, 0.52f, 0.04f));
            A.Gem(r, "Gem", new Vector3(0f, 0.065f, 0.025f), Vector3.zero, 0.008f, f.Rarity, f.Fit);
            return new Hold(0.8f, 0.55f, 0.12f, 0.38f, 0.021f);
        }

        public static Transform BuildWeaponProp(int id, Transform grip, WeaponMark mark = WeaponMark.None)
        {
            var prop = MeshKit.Pivot(grip, "Heirloom", Vector3.zero);
            BuildWeaponModel(prop, id, 0.8f, mark, RarityHeld(grip));
            foreach (var r in prop.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return prop;
        }

        private static HandStyle HandOf(ClassId cls) => cls switch
        {
            ClassId.Knight or ClassId.Gaoler => HandStyle.Plate,
            ClassId.Mage or ClassId.Cleric => HandStyle.Robe,
            ClassId.Flagellant => HandStyle.Bare,
            _ => HandStyle.Glove,
        };

        private static Color SleeveOf(ClassId cls, Color team) => cls switch
        {
            ClassId.Mage => Color.Lerp(team, new Color(0.13f, 0.1f, 0.18f), 0.78f),
            ClassId.Cleric => new Color(0.88f, 0.85f, 0.78f),
            ClassId.Rogue => new Color(0.2f, 0.18f, 0.18f),
            ClassId.Ranger => new Color(0.3f, 0.32f, 0.22f),
            ClassId.PlagueDoctor => new Color(0.16f, 0.14f, 0.12f),
            _ => team * 0.8f,
        };

        public static ViewModel BuildWeaponViewModel(int id, Transform camera, Color teamColor, WeaponMark mark = WeaponMark.None)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            int k = (id - Weapons.FirstId) % Weapons.PerClass;
            var cls = (ClassId)((id - Weapons.FirstId) / Weapons.PerClass);
            var style = HandOf(cls);
            var sleeve = SleeveOf(cls, teamColor);
            var trim = cls == ClassId.Cleric || cls == ClassId.PlagueDoctor ? ArmoryKit.Brass : Color.Lerp(teamColor, ArmoryKit.Brass, 0.5f);
            bool upright = (cls == ClassId.Mage && k == 2) || (cls == ClassId.Cleric && k == 2) || (cls == ClassId.PlagueDoctor && k == 2) || (cls == ClassId.Ranger && k == 1);
            bool levelled = (cls == ClassId.Ranger && k == 2) || (cls == ClassId.Mage && k == 1);
            float scale = cls == ClassId.Knight && k == 2 ? 0.78f : 1f;
            var main = MeshKit.Pivot(root, "WeaponHand", new Vector3(0.32f, -0.37f, 0.6f), new Vector3(-30f, -14f, 10f));
            ArmoryKit.Forearm(main, style, sleeve, trim);
            var haft = MeshKit.Pivot(main, "Haft", new Vector3(0f, 0.02f, 0.02f), upright ? new Vector3(15f, 0f, -10f) : levelled ? new Vector3(74f, 0f, -6f) : new Vector3(42f, 0f, -22f));
            BuildWeaponModel(haft, id, scale, mark, RarityHeld(camera));
            if (cls == ClassId.Mage && k == 2) ArmoryKit.Palm(haft, style);
            else ArmoryKit.Fist(haft, style, GripOf(cls, k) * scale);
            var brace = MeshKit.Pivot(root, "BraceHand", new Vector3(0.1f, -0.45f, 0.5f), new Vector3(-30f, 6f, -20f));
            ArmoryKit.Forearm(brace, style, sleeve, trim);
            ArmoryKit.Fist(MeshKit.Pivot(brace, "Clench", new Vector3(0f, 0.02f, 0.02f), new Vector3(42f, 0f, -22f)), style, 0.006f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new ViewModel { Root = root, SwordPivot = main, ShieldPivot = brace, TipR = haft.Find("WeaponModel/TipMark"), EdgeR = haft.Find("WeaponModel/EdgeMark") };
        }
    }
}
