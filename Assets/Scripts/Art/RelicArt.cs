using Deepbound.Loot;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class RelicArt
    {
        private static readonly Color Ivory = new Color(0.9f, 0.86f, 0.74f), Iron = new Color(0.3f, 0.3f, 0.33f), Brass = new Color(0.78f, 0.6f, 0.3f),
            Ebony = new Color(0.16f, 0.12f, 0.1f), Parchment = new Color(0.86f, 0.8f, 0.64f), Gilt = new Color(1f, 0.78f, 0.32f), Blood = new Color(0.8f, 0.08f, 0.1f);

        public static Transform Build(Transform parent, Relic relic, float scale = 1f)
        {
            var root = MeshKit.Pivot(parent, "Relic", Vector3.zero);
            root.localScale = Vector3.one * scale;
            var c = Relics.GemColor(relic);
            switch (relic)
            {
                case Relic.VampiricFang: VampiricFang(root, c); break;
                case Relic.ThunderSigil: ThunderIdol(root, c); break;
                case Relic.BerserkersBrand: BrandingIron(root, c); break;
                case Relic.BoneWard: BoneWard(root, c); break;
                case Relic.PhoenixFeather: PhoenixFeather(root); break;
                case Relic.GildedSkull: GildedSkull(root, c); break;
                case Relic.FrostCharm: FrostShard(root, c); break;
                case Relic.EchoStone: EchoStone(root, c); break;
                case Relic.GhostLantern: GhostLantern(root, c); break;
                case Relic.ThornedMail: BriarCrown(root, c); break;
                case Relic.HeartOfTheDeep: HeartOfTheDeep(root, c); break;
                case Relic.BloodPact: BloodPact(root, c); break;
                case Relic.ExecutionersCoin: ExecutionersCoin(root); break;
                case Relic.WraithChain: WraithChain(root, c); break;
                case Relic.WarlordsHorn: WarlordsHorn(root, c); break;
                case Relic.WintersTooth: WintersTooth(root, c); break;
                case Relic.IronPsalter: IronPsalter(root, c); break;
                case Relic.LongShadow: LongShadow(root, c); break;
                case Relic.PilgrimsPurse: PilgrimsPurse(root); break;
                case Relic.RootbreakerCharm: RootbreakerKnot(root, c); break;
                case Relic.TallymansLedger: TallymansLedger(root, c); break;
                case Relic.LamplightersOil: LamplightersOil(root, c); break;
                case Relic.ChoristersBell: ChoristersBell(root, c); break;
                case Relic.BannerOfTheFallen: BannerOfTheFallen(root, c); break;
                case Relic.SharedVow: SharedVow(root, c); break;
                case Relic.RallyingBell: RallyingBell(root, c); break;
                case Relic.WhettedFang: WhettedFang(root, c); break;
                case Relic.ConvergentStar: ConvergentStar(root, c); break;
                case Relic.PlagueCenser: PlagueCenser(root, c); break;
                case Relic.CinderCrown: CinderCrown(root, c); break;
                case Relic.DuelistsRibbon: DuelistsRibbon(root, c); break;
                case Relic.HoundsCollar: HoundsCollar(root, c); break;
                case Relic.BlackCandle: BlackCandle(root, c); break;
                case Relic.SaintsVial: SaintsVial(root, c); break;
                case Relic.Stormglass: Stormglass(root, c); break;
                case Relic.MisersTooth: MisersTooth(root, c); break;
                case Relic.QuickdrawTassel: QuickdrawTassel(root, c); break;
                case Relic.WellspringCup: WellspringCup(root, c); break;
                case Relic.DancersTether: DancersTether(root, c); break;
                case Relic.LifelineRope: LifelineRope(root, c); break;
                case Relic.HangmansHook: HangmansHook(root, c); break;
                case Relic.RegicidePin: RegicidePin(root, c); break;
                case Relic.TrophyHook: TrophyHook(root, c); break;
                case Relic.BombersBandolier: BombersBandolier(root, c); break;
                case Relic.MagpiesRing: MagpiesRing(root, c); break;
                case Relic.BondLocket: BondLocket(root, c); break;
                case Relic.GamblersBones: GamblersBones(root, c); break;
                case Relic.HourglassOfRuin: HourglassOfRuin(root, c); break;
                case Relic.DominoSkull: DominoSkull(root, c); break;
                case Relic.WispLantern: WispLantern(root, c); break;
                case Relic.MartyrsThorns: MartyrsThorns(root, c); break;
                case Relic.LodestoneHeart: LodestoneHeart(root, c); break;
                default: FrostShard(root, c); break;
            }
            Adorn(root, relic, c);
            MeshKit.MergeParts(root);
            return root;
        }

        private static GameObject Solid(Transform p, string name, Mesh mesh, string mat, Color tint, Vector3 at, Vector3 euler = default, Vector3? size = null)
        {
            var part = MeshKit.Part(p, name, mesh, mat, at, euler, size);
            ArtLibrary.Tint(part.GetComponent<Renderer>(), tint);
            return part;
        }

        private static GameObject Lit(Transform p, string name, Mesh mesh, Color glow, Vector3 at, Vector3 euler = default, Vector3? size = null)
        {
            var part = MeshKit.Part(p, name, mesh, Mat.Glow, at, euler, size);
            ArtLibrary.SetGlow(part.GetComponent<Renderer>(), glow);
            return part;
        }

        private static Mesh Ring(float radius, float thickness) => ItemKit.Torus(radius, thickness);

        private static Vector3 Along(Vector3 dir) => Quaternion.FromToRotation(Vector3.up, dir).eulerAngles;

        private static Mesh Flame => ItemKit.Lathe("relicFlame", new[] { new Vector2(0f, -0.02f), new Vector2(0.016f, 0f), new Vector2(0.012f, 0.025f), new Vector2(0f, 0.05f) }, 8);

        private static void Fang(Transform start, float[] lengths, float[] radii, float bend, Color tint, Vector3 flatten)
        {
            var joint = start;
            for (int i = 0; i < lengths.Length; i++)
            {
                if (i > 0) joint = MeshKit.Pivot(joint, "Joint" + i, Vector3.up * lengths[i - 1], new Vector3(-bend, 0f, 0f));
                float top = i + 1 < radii.Length ? radii[i + 1] : 0.002f;
                Solid(joint, "Tooth" + i, ItemKit.Tube(radii[i], top, lengths[i], 8), Mat.Bone, tint, Vector3.zero, Vector3.zero, flatten);
            }
        }

        private static void VampiricFang(Transform root, Color c)
        {
            Solid(root, "Cap", ItemKit.Tube(0.036f, 0.03f, 0.032f, 10), Mat.Gold, Brass, new Vector3(0f, 0.1f, 0f));
            Solid(root, "Wire", Ring(0.035f, 0.004f), Mat.Gold, Gilt, new Vector3(0f, 0.108f, 0f));
            Solid(root, "Loop", Ring(0.022f, 0.006f), Mat.Leather, new Color(0.3f, 0.18f, 0.12f), new Vector3(0f, 0.155f, 0f), new Vector3(90f, 0f, 0f));
            var fang = MeshKit.Pivot(root, "Fang", new Vector3(0f, 0.1f, 0f), new Vector3(180f, 0f, 0f));
            Fang(fang, new[] { 0.075f, 0.07f, 0.065f }, new[] { 0.03f, 0.022f, 0.013f }, 16f, Ivory, Vector3.one);
            Lit(root, "Drop", ItemKit.Orb(0.012f), c * 1.7f, new Vector3(0f, -0.125f, 0.058f), Vector3.zero, new Vector3(0.8f, 1.3f, 0.8f));
        }

        private static void ThunderIdol(Transform root, Color c)
        {
            var stone = new Color(0.45f, 0.47f, 0.52f);
            Solid(root, "Plinth", ItemKit.Slab(new Vector3(0.13f, 0.03f, 0.09f)), Mat.Marble, stone * 0.8f, new Vector3(0f, -0.13f, 0f));
            Solid(root, "Body", ItemKit.Slab(new Vector3(0.1f, 0.13f, 0.07f)), Mat.Marble, stone, new Vector3(0f, -0.05f, 0f));
            Solid(root, "Head", ItemKit.Slab(new Vector3(0.11f, 0.075f, 0.08f)), Mat.Marble, stone * 1.05f, new Vector3(0f, 0.05f, 0f));
            Solid(root, "Brow", ItemKit.Slab(new Vector3(0.12f, 0.018f, 0.085f)), Mat.Marble, stone * 0.85f, new Vector3(0f, 0.075f, 0.003f));
            Solid(root, "Mouth", ItemKit.Slab(new Vector3(0.05f, 0.008f, 0.01f)), Mat.Dark, Color.black, new Vector3(0f, 0.03f, 0.041f));
            foreach (float side in new[] { -1f, 1f })
            {
                Lit(root, "Eye", ItemKit.Slab(new Vector3(0.025f, 0.008f, 0.01f)), c * 2f, new Vector3(side * 0.024f, 0.055f, 0.041f));
                Solid(root, "Horn", ItemKit.Tube(0.014f, 0.002f, 0.07f, 6), Mat.Bone, Ivory, new Vector3(side * 0.05f, 0.085f, 0f), new Vector3(0f, 0f, -side * 35f));
                Solid(root, "Arm", ItemKit.Slab(new Vector3(0.022f, 0.07f, 0.03f)), Mat.Marble, stone * 0.9f, new Vector3(side * 0.062f, -0.05f, 0.01f), new Vector3(0f, 0f, side * 8f));
            }
            Lit(root, "Bolt0", ItemKit.Slab(new Vector3(0.012f, 0.04f, 0.008f)), c * 2f, new Vector3(0.008f, -0.02f, 0.037f), new Vector3(0f, 0f, -25f));
            Lit(root, "Bolt1", ItemKit.Slab(new Vector3(0.03f, 0.01f, 0.008f)), c * 2f, new Vector3(0f, -0.042f, 0.037f), new Vector3(0f, 0f, -20f));
            Lit(root, "Bolt2", ItemKit.Slab(new Vector3(0.012f, 0.045f, 0.008f)), c * 2f, new Vector3(-0.008f, -0.07f, 0.037f), new Vector3(0f, 0f, -25f));
        }

        private static void BrandingIron(Transform root, Color c)
        {
            var brand = MeshKit.Pivot(root, "Brand", Vector3.zero, new Vector3(0f, 0f, 25f));
            Solid(brand, "Haft", ItemKit.Tube(0.011f, 0.011f, 0.24f, 6), Mat.Steel, Iron * 0.8f, new Vector3(0f, -0.1f, 0f));
            Solid(brand, "Grip", ItemKit.Tube(0.02f, 0.02f, 0.07f, 8), Mat.Wood, Ebony * 1.6f, new Vector3(0f, 0.08f, 0f));
            Solid(brand, "Pommel", ItemKit.Orb(0.022f), Mat.Steel, Iron, new Vector3(0f, 0.155f, 0f));
            Lit(brand, "Neck", ItemKit.Tube(0.012f, 0.011f, 0.03f, 6), c * 1.2f, new Vector3(0f, -0.105f, 0f));
            Lit(brand, "Glyph", Ring(0.04f, 0.008f), c * 1.8f, new Vector3(0f, -0.145f, 0f), new Vector3(90f, 0f, 0f));
            Lit(brand, "GlyphA", ItemKit.Slab(new Vector3(0.012f, 0.07f, 0.012f)), c * 1.8f, new Vector3(0f, -0.145f, 0f), new Vector3(0f, 0f, 45f));
            Lit(brand, "GlyphB", ItemKit.Slab(new Vector3(0.012f, 0.07f, 0.012f)), c * 1.8f, new Vector3(0f, -0.145f, 0f), new Vector3(0f, 0f, -45f));
        }

        private static void BoneWard(Transform root, Color c)
        {
            var ward = MeshKit.Pivot(root, "Ward", Vector3.zero, new Vector3(90f, 0f, 0f));
            Solid(ward, "Frame", Ring(0.085f, 0.011f), Mat.Bone, Ivory, Vector3.zero);
            Lit(ward, "Stone", ItemKit.Orb(0.034f), c * 1.4f, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Solid(ward, "Bone" + i, ItemKit.Tube(0.007f, 0.007f, 0.034f, 5), Mat.Bone, Ivory * 0.95f, dir * 0.04f, Along(dir));
                Solid(ward, "Knob" + i, ItemKit.Orb(0.01f), Mat.Bone, Ivory, dir * 0.04f);
                Solid(ward, "Knub" + i, ItemKit.Orb(0.01f), Mat.Bone, Ivory, dir * 0.074f);
            }
            Solid(root, "Cord", Ring(0.02f, 0.004f), Mat.Leather, new Color(0.3f, 0.2f, 0.12f), new Vector3(0f, 0.115f, 0f), new Vector3(90f, 0f, 0f));
        }

        private static void PhoenixFeather(Transform root)
        {
            var feather = MeshKit.Pivot(root, "Feather", new Vector3(0f, -0.14f, 0f), new Vector3(0f, 0f, -18f));
            Solid(feather, "Quill", ItemKit.Tube(0.006f, 0.002f, 0.29f, 5), Mat.Bone, new Color(0.95f, 0.85f, 0.6f), Vector3.zero);
            var root0 = new Color(1f, 0.78f, 0.32f);
            var tip = new Color(1f, 0.32f, 0.08f);
            for (int i = 0; i < 9; i++)
            {
                float y = 0.05f + i * 0.026f;
                float len = 0.02f + 0.06f * Mathf.Sin(Mathf.PI * (i + 1) / 10f);
                var color = Color.Lerp(root0, tip, i / 8f) * 1.3f;
                foreach (float side in new[] { -1f, 1f })
                {
                    float a = 28f * Mathf.Deg2Rad;
                    Lit(feather, "Vane", ItemKit.Orb(0.5f), color, new Vector3(side * len * 0.5f * Mathf.Cos(a), y + len * 0.5f * Mathf.Sin(a), 0f), new Vector3(0f, 0f, side * 28f), new Vector3(len * 1.1f, 0.03f, 0.006f));
                }
            }
            Lit(feather, "Flame", Flame, tip * 1.8f, new Vector3(0f, 0.29f, 0f), Vector3.zero, Vector3.one * 1.2f);
        }

        private static void GildedSkull(Transform root, Color c)
        {
            Solid(root, "Cranium", ItemKit.Orb(0.07f), Mat.Gold, Gilt, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(1f, 0.92f, 1.08f));
            Solid(root, "Cheeks", ItemKit.Slab(new Vector3(0.1f, 0.04f, 0.07f)), Mat.Gold, Gilt * 0.95f, new Vector3(0f, -0.035f, 0.02f));
            Solid(root, "Jaw", ItemKit.Slab(new Vector3(0.075f, 0.025f, 0.06f)), Mat.Gold, Gilt * 0.9f, new Vector3(0f, -0.07f, 0.025f));
            Solid(root, "Teeth", ItemKit.Slab(new Vector3(0.06f, 0.012f, 0.012f)), Mat.Bone, Ivory, new Vector3(0f, -0.055f, 0.055f));
            Solid(root, "Nose", ItemKit.Slab(new Vector3(0.015f, 0.02f, 0.01f)), Mat.Dark, Color.black, new Vector3(0f, -0.025f, 0.066f), new Vector3(0f, 0f, 45f));
            Solid(root, "Circlet", Ring(0.068f, 0.007f), Mat.Gold, Gilt * 1.1f, new Vector3(0f, 0.04f, 0f));
            foreach (float side in new[] { -1f, 1f })
            {
                Solid(root, "Socket", ItemKit.Orb(0.02f), Mat.Dark, Color.black, new Vector3(side * 0.027f, 0f, 0.058f));
                Lit(root, "EyeGem", ItemKit.Orb(0.01f), c * 1.6f, new Vector3(side * 0.027f, 0f, 0.068f));
            }
        }

        private static Mesh Crystal => ItemKit.Lathe("relicCrystal", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0f), new Vector2(0.03f, 0.14f), new Vector2(0f, 0.2f) }, 6);

        private static void FrostShard(Transform root, Color c)
        {
            Solid(root, "Rock", ItemKit.Orb(0.05f), Mat.Basalt, new Color(0.3f, 0.32f, 0.36f), new Vector3(0f, -0.12f, 0f), Vector3.zero, new Vector3(1.3f, 0.5f, 1.1f));
            Lit(root, "Spire", Crystal, c * 1.1f, new Vector3(0f, -0.13f, 0f));
            var spikes = new[] { (new Vector3(0.035f, -0.12f, 0.01f), new Vector3(10f, 0f, -28f), 0.7f), (new Vector3(-0.03f, -0.12f, 0.015f), new Vector3(-8f, 0f, 24f), 0.65f),
                (new Vector3(0.01f, -0.12f, -0.03f), new Vector3(-30f, 0f, -6f), 0.55f), (new Vector3(-0.012f, -0.12f, 0.035f), new Vector3(32f, 0f, 10f), 0.5f) };
            foreach (var (at, euler, size) in spikes) Lit(root, "Shard", Crystal, c * 0.95f, at, euler, Vector3.one * size);
        }

        private static void EchoStone(Transform root, Color c)
        {
            Solid(root, "Stone", ItemKit.Orb(0.075f), Mat.Marble, new Color(0.32f, 0.28f, 0.4f), Vector3.zero, Vector3.zero, new Vector3(1f, 0.6f, 0.82f));
            Lit(root, "Rune", Ring(0.03f, 0.005f), c * 1.6f, new Vector3(0f, 0.043f, 0f));
            Lit(root, "RuneDot", ItemKit.Orb(0.01f), c * 1.6f, new Vector3(0f, 0.045f, 0f));
            for (int i = 0; i < 3; i++)
                Lit(root, "Echo" + i, Ring(0.1f + i * 0.03f, 0.004f), c * (1.2f - 0.25f * i), new Vector3(0f, -0.02f + i * 0.035f, 0f), new Vector3(8f * i - 8f, 0f, 6f * i));
        }

        private static void GhostLantern(Transform root, Color c)
        {
            var brass = Brass * 0.8f;
            Solid(root, "Foot", ItemKit.Tube(0.05f, 0.045f, 0.025f, 10), Mat.Gold, brass, new Vector3(0f, -0.13f, 0f));
            Solid(root, "Neck", ItemKit.Tube(0.03f, 0.035f, 0.02f, 10), Mat.Gold, brass, new Vector3(0f, -0.105f, 0f));
            Solid(root, "Globe", ItemKit.Orb(0.07f), Mat.Smoke, new Color(c.r, c.g, c.b, 0.35f), new Vector3(0f, -0.02f, 0f));
            Solid(root, "StrapA", Ring(0.071f, 0.004f), Mat.Gold, brass, new Vector3(0f, -0.02f, 0f), new Vector3(90f, 0f, 0f));
            Solid(root, "StrapB", Ring(0.071f, 0.004f), Mat.Gold, brass, new Vector3(0f, -0.02f, 0f), new Vector3(90f, 90f, 0f));
            Lit(root, "Wisp", Flame, c * 1.8f, new Vector3(0f, -0.06f, 0f), Vector3.zero, Vector3.one * 1.3f);
            foreach (float side in new[] { -1f, 1f })
                Solid(root, "WispEye", ItemKit.Orb(0.006f), Mat.Dark, Color.black, new Vector3(side * 0.008f, -0.035f, 0.018f));
            Solid(root, "Cap", ItemKit.Lathe("ghostLanternCap", new[] { new Vector2(0.045f, 0f), new Vector2(0.035f, 0.02f), new Vector2(0f, 0.03f) }, 10), Mat.Gold, brass, new Vector3(0f, 0.045f, 0f));
            Solid(root, "Handle", Ring(0.03f, 0.005f), Mat.Gold, brass, new Vector3(0f, 0.105f, 0f), new Vector3(90f, 0f, 0f));
        }

        private static void BriarCrown(Transform root, Color c)
        {
            var wood = new Color(0.22f, 0.16f, 0.1f);
            var crown = MeshKit.Pivot(root, "Crown", Vector3.zero, new Vector3(20f, 0f, 0f));
            Solid(crown, "Briar", Ring(0.075f, 0.013f), Mat.Wood, wood, Vector3.zero);
            Solid(crown, "Briar2", Ring(0.07f, 0.009f), Mat.Wood, wood * 1.2f, new Vector3(0f, 0.018f, 0f), new Vector3(0f, 40f, 0f));
            for (int i = 0; i < 12; i++)
            {
                float a = (i * 30f + (i % 2) * 12f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Solid(crown, "Thorn" + i, ItemKit.Tube(0.008f, 0f, 0.045f, 5), Mat.Bone, new Color(0.5f, 0.42f, 0.3f), dir * 0.08f + Vector3.up * (i % 2 == 0 ? 0.01f : -0.005f), Along((dir + Vector3.up * 0.9f).normalized));
                if (i % 4 != 0) continue;
                Lit(crown, "Bud" + i, ItemKit.Orb(0.013f), c * 1.5f, dir * 0.074f + Vector3.up * 0.022f);
                Solid(crown, "Leaf" + i, ItemKit.Slab(new Vector3(0.03f, 0.004f, 0.016f)), Mat.Cloth, new Color(0.25f, 0.4f, 0.18f), dir * 0.088f + Vector3.up * 0.012f, new Vector3(0f, -i * 30f, 20f));
            }
        }

        private static void HeartOfTheDeep(Transform root, Color c)
        {
            Lit(root, "Heart", ItemKit.Orb(0.065f), c * 1.1f, new Vector3(0f, -0.01f, 0f), new Vector3(0f, 0f, 12f), new Vector3(1f, 1.2f, 0.85f));
            Lit(root, "Apex", ItemKit.Tube(0.045f, 0f, 0.06f, 8), c * 1.1f, new Vector3(0.005f, -0.04f, 0f), new Vector3(0f, 0f, 168f), new Vector3(1f, 1f, 0.85f));
            var vein = new Color(0.15f, 0.2f, 0.35f);
            Solid(root, "Aorta", ItemKit.Tube(0.018f, 0.016f, 0.06f, 8), Mat.Leather, vein, new Vector3(-0.015f, 0.06f, 0f), new Vector3(0f, 0f, -15f));
            Solid(root, "Vessel", ItemKit.Tube(0.013f, 0.011f, 0.05f, 8), Mat.Leather, vein * 1.2f, new Vector3(0.022f, 0.055f, 0f), new Vector3(0f, 0f, 20f));
            Solid(root, "Band", Ring(0.07f, 0.006f), Mat.Steel, Iron, new Vector3(0f, -0.01f, 0f), new Vector3(0f, 0f, 75f));
            Solid(root, "BandB", Ring(0.066f, 0.006f), Mat.Steel, Iron, new Vector3(0f, 0.01f, 0f), new Vector3(80f, 0f, 0f));
            for (int i = 0; i < 3; i++)
            {
                var dir = Quaternion.Euler(30f - i * 25f, i * 110f + 30f, 0f) * Vector3.forward;
                Solid(root, "Barnacle" + i, ItemKit.Tube(0.012f, 0.005f, 0.012f, 6), Mat.Bone, new Color(0.75f, 0.74f, 0.66f), dir * 0.062f + Vector3.down * 0.01f, Along(dir));
            }
        }

        private static void BloodPact(Transform root, Color c)
        {
            var scroll = MeshKit.Pivot(root, "Scroll", new Vector3(0f, -0.03f, 0f), new Vector3(0f, 0f, 100f));
            Solid(scroll, "Roll", ItemKit.Tube(0.035f, 0.035f, 0.2f, 10), Mat.Cloth, Parchment, new Vector3(0f, -0.1f, 0f));
            Solid(scroll, "KnobA", ItemKit.Tube(0.015f, 0.015f, 0.025f, 8), Mat.Wood, Ebony, new Vector3(0f, -0.125f, 0f));
            Solid(scroll, "KnobB", ItemKit.Tube(0.015f, 0.015f, 0.025f, 8), Mat.Wood, Ebony, new Vector3(0f, 0.1f, 0f));
            Solid(scroll, "Ribbon", Ring(0.037f, 0.005f), Mat.Cloth, new Color(0.5f, 0.05f, 0.08f), Vector3.zero);
            Lit(scroll, "Seal", ItemKit.Tube(0.022f, 0.022f, 0.008f, 10), new Color(c.r * 2f, 0.02f, c.b * 1.4f), new Vector3(0f, 0f, 0.036f), new Vector3(90f, 0f, 0f));
            var dagger = MeshKit.Pivot(root, "Dagger", new Vector3(0.02f, 0.02f, 0.02f), new Vector3(0f, 0f, -30f));
            Solid(dagger, "Blade", ItemKit.Slab(new Vector3(0.014f, 0.15f, 0.004f)), Mat.Steel, new Color(0.75f, 0.75f, 0.8f), new Vector3(0f, -0.04f, 0f));
            Solid(dagger, "Hilt", ItemKit.Slab(new Vector3(0.05f, 0.01f, 0.012f)), Mat.Gold, Brass, new Vector3(0f, 0.04f, 0f));
            Solid(dagger, "Grip", ItemKit.Tube(0.008f, 0.008f, 0.045f, 6), Mat.Leather, Ebony * 1.5f, new Vector3(0f, 0.045f, 0f));
            Lit(dagger, "Bleed", ItemKit.Orb(0.009f), Blood * 1.6f, new Vector3(0f, -0.12f, 0f), Vector3.zero, new Vector3(0.8f, 1.4f, 0.8f));
        }

        private static void ExecutionersCoin(Transform root)
        {
            var coin = MeshKit.Pivot(root, "Coin", Vector3.zero, new Vector3(90f, 0f, 0f));
            var silver = new Color(0.62f, 0.6f, 0.56f);
            Solid(coin, "Face", ItemKit.Tube(0.1f, 0.1f, 0.018f, 18), Mat.Steel, silver, new Vector3(0f, -0.009f, 0f));
            Solid(coin, "Rim", Ring(0.097f, 0.01f), Mat.Steel, silver * 0.8f, Vector3.zero);
            foreach (float side in new[] { -1f, 1f })
            {
                float y = 0.011f * side;
                Solid(coin, "Haft", ItemKit.Slab(new Vector3(0.012f, 0.004f, 0.13f)), Mat.Wood, Ebony * 1.8f, new Vector3(0f, y, 0.01f));
                Solid(coin, "AxeHead", ItemKit.Slab(new Vector3(0.06f, 0.004f, 0.05f)), Mat.Steel, silver * 0.55f, new Vector3(0.03f, y, -0.03f));
                Lit(coin, "Edge", ItemKit.Slab(new Vector3(0.008f, 0.005f, 0.056f)), Blood * 1.5f, new Vector3(0.062f, y * 1.05f, -0.03f));
            }
        }

        private static void WraithChain(Transform root, Color c)
        {
            for (int i = 0; i < 5; i++)
                Lit(root, "Link" + i, Ring(0.026f, 0.007f), c * 0.9f, new Vector3(0f, 0.12f - i * 0.058f, 0f), i % 2 == 0 ? new Vector3(90f, 0f, 0f) : new Vector3(90f, 90f, 0f), new Vector3(1f, 1f, 1.5f));
            Solid(root, "Shackle", Ring(0.042f, 0.009f), Mat.Steel, Iron, new Vector3(0f, -0.17f, 0f), new Vector3(90f, 90f, 0f));
            for (int i = 0; i < 3; i++)
                Lit(root, "Wisp" + i, ItemKit.Orb(0.012f), c * 1.3f, new Vector3(i == 1 ? -0.05f : 0.045f, 0.08f - i * 0.09f, 0.02f * i), Vector3.zero, new Vector3(0.6f, 1.6f, 0.6f));
        }

        private static void WarlordsHorn(Transform root, Color c)
        {
            var horn = MeshKit.Pivot(root, "Horn", new Vector3(-0.07f, -0.12f, 0f), new Vector3(0f, 0f, -70f));
            Solid(horn, "Mouthpiece", ItemKit.Tube(0.009f, 0.012f, 0.02f, 8), Mat.Gold, Brass, new Vector3(0f, -0.02f, 0f));
            var joint = horn;
            var bone = new Color(0.75f, 0.62f, 0.45f);
            for (int i = 0; i < 6; i++)
            {
                float r0 = 0.012f + i * 0.0065f;
                Solid(joint, "Horn" + i, ItemKit.Tube(r0, r0 + 0.0065f, 0.048f, 10), Mat.Bone, Color.Lerp(bone, bone * 0.55f, i / 5f), Vector3.zero);
                if (i == 1 || i == 4) Solid(joint, "Band" + i, Ring(r0 + 0.006f, 0.005f), Mat.Gold, Brass, Vector3.up * 0.024f);
                joint = MeshKit.Pivot(joint, "Bend" + i, Vector3.up * 0.048f, new Vector3(0f, 0f, 16f));
            }
            Solid(joint, "Rim", Ring(0.05f, 0.006f), Mat.Gold, Brass, Vector3.zero);
            Lit(joint, "Roar", ItemKit.Tube(0.045f, 0.045f, 0.004f, 12), c * 1.3f, new Vector3(0f, -0.002f, 0f));
        }

        private static void WintersTooth(Transform root, Color c)
        {
            Lit(root, "Crown", ItemKit.Lathe("wintersTooth", new[] { new Vector2(0f, -0.15f), new Vector2(0.025f, -0.1f), new Vector2(0.045f, -0.02f), new Vector2(0.05f, 0.03f), new Vector2(0.045f, 0.06f), new Vector2(0f, 0.065f) }, 8), c * 0.9f, Vector3.zero);
            foreach (float side in new[] { -1f, 1f })
                Lit(root, "Root", ItemKit.Tube(0.02f, 0.008f, 0.07f, 6), c * 0.7f, new Vector3(side * 0.022f, 0.055f, 0f), new Vector3(0f, 0f, -side * 12f));
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward;
                Lit(root, "Rime" + i, ItemKit.Tube(0.008f, 0f, 0.04f, 5), c * 1.2f, dir * 0.042f + Vector3.down * 0.01f, Along((dir + Vector3.down * 0.4f).normalized));
            }
            Solid(root, "Wrap", Ring(0.05f, 0.008f), Mat.Leather, new Color(0.35f, 0.25f, 0.18f), new Vector3(0f, 0.035f, 0f));
            Solid(root, "Cord", Ring(0.02f, 0.004f), Mat.Leather, new Color(0.35f, 0.25f, 0.18f), new Vector3(0f, 0.15f, 0f), new Vector3(90f, 0f, 0f));
        }

        private static void IronPsalter(Transform root, Color c)
        {
            var book = MeshKit.Pivot(root, "Book", Vector3.zero, new Vector3(0f, -20f, 0f));
            Solid(book, "Pages", ItemKit.Slab(new Vector3(0.15f, 0.2f, 0.035f)), Mat.Cloth, Parchment, Vector3.zero);
            Solid(book, "Front", ItemKit.Slab(new Vector3(0.165f, 0.215f, 0.012f)), Mat.Steel, Iron * 1.1f, new Vector3(0f, 0f, 0.023f));
            Solid(book, "Back", ItemKit.Slab(new Vector3(0.165f, 0.215f, 0.012f)), Mat.Steel, Iron * 1.1f, new Vector3(0f, 0f, -0.023f));
            Solid(book, "Spine", ItemKit.Slab(new Vector3(0.014f, 0.215f, 0.058f)), Mat.Steel, Iron * 0.9f, new Vector3(-0.082f, 0f, 0f));
            Solid(book, "Clasp", ItemKit.Slab(new Vector3(0.03f, 0.025f, 0.065f)), Mat.Steel, Iron * 0.8f, new Vector3(0.085f, 0f, 0f));
            for (int i = 0; i < 4; i++)
                Solid(book, "Boss" + i, ItemKit.Orb(0.012f), Mat.Steel, Iron * 1.3f, new Vector3(i % 2 == 0 ? -0.065f : 0.065f, i < 2 ? 0.09f : -0.09f, 0.03f));
            Lit(book, "CrossV", ItemKit.Slab(new Vector3(0.014f, 0.11f, 0.006f)), c * 1.4f, new Vector3(0.005f, 0.01f, 0.031f));
            Lit(book, "CrossH", ItemKit.Slab(new Vector3(0.07f, 0.014f, 0.006f)), c * 1.4f, new Vector3(0.005f, 0.035f, 0.031f));
        }

        private static void LongShadow(Transform root, Color c)
        {
            var blade = MeshKit.Pivot(root, "Stiletto", Vector3.zero, new Vector3(0f, 0f, -30f));
            Solid(blade, "Blade", ItemKit.Lathe("longShadowBlade", new[] { new Vector2(0f, -0.17f), new Vector2(0.012f, -0.11f), new Vector2(0.016f, 0.02f), new Vector2(0.012f, 0.035f), new Vector2(0f, 0.037f) }, 4), Mat.Obsidian, new Color(0.15f, 0.12f, 0.2f), Vector3.zero);
            Lit(blade, "Fuller", ItemKit.Slab(new Vector3(0.004f, 0.14f, 0.034f)), c * 1.6f, new Vector3(0f, -0.06f, 0f));
            Solid(blade, "Guard", ItemKit.Slab(new Vector3(0.07f, 0.012f, 0.018f)), Mat.Steel, Iron * 0.7f, new Vector3(0f, 0.04f, 0f));
            Solid(blade, "Grip", ItemKit.Tube(0.01f, 0.01f, 0.07f, 6), Mat.Leather, new Color(0.12f, 0.1f, 0.14f), new Vector3(0f, 0.046f, 0f));
            Lit(blade, "Pommel", ItemKit.Orb(0.014f), c * 1.4f, new Vector3(0f, 0.125f, 0f));
            Solid(root, "Shade", ItemKit.Slab(new Vector3(0.05f, 0.34f, 0.004f)), Mat.Smoke, new Color(0.15f, 0.1f, 0.25f, 0.45f), new Vector3(0.035f, -0.05f, -0.03f), new Vector3(0f, 0f, -30f));
        }

        private static void PilgrimsPurse(Transform root)
        {
            var leather = new Color(0.45f, 0.3f, 0.18f);
            Solid(root, "Pouch", ItemKit.Orb(0.07f), Mat.Leather, leather, new Vector3(0f, -0.04f, 0f), Vector3.zero, new Vector3(1f, 0.95f, 0.85f));
            Solid(root, "Neck", ItemKit.Tube(0.04f, 0.03f, 0.04f, 10), Mat.Leather, leather * 0.9f, new Vector3(0f, 0.02f, 0f));
            Solid(root, "Ruffle", ItemKit.Tube(0.035f, 0.05f, 0.025f, 10), Mat.Leather, leather * 1.05f, new Vector3(0f, 0.055f, 0f));
            Solid(root, "Draw", Ring(0.036f, 0.005f), Mat.Cloth, new Color(0.75f, 0.65f, 0.45f), new Vector3(0f, 0.04f, 0f));
            foreach (float side in new[] { -1f, 1f })
            {
                Solid(root, "String", ItemKit.Slab(new Vector3(0.004f, 0.06f, 0.004f)), Mat.Cloth, new Color(0.75f, 0.65f, 0.45f), new Vector3(side * 0.03f, 0.01f, 0.03f), new Vector3(0f, 0f, side * 10f));
                Solid(root, "Bead", ItemKit.Orb(0.008f), Mat.Wood, Ebony * 2f, new Vector3(side * 0.035f, -0.02f, 0.03f));
            }
            var shell = MeshKit.Pivot(root, "Shell", new Vector3(0f, -0.07f, 0.058f), new Vector3(-12f, 0f, 0f));
            var cream = new Color(0.95f, 0.9f, 0.8f);
            for (int i = -2; i <= 2; i++)
            {
                float a = i * 14f * Mathf.Deg2Rad;
                Solid(shell, "Rib", ItemKit.Slab(new Vector3(0.012f, 0.055f, 0.006f)), Mat.Bone, cream, new Vector3(Mathf.Sin(a) * 0.0275f, Mathf.Cos(a) * 0.0275f, 0f), new Vector3(0f, 0f, -i * 14f));
            }
            Solid(shell, "Hinge", ItemKit.Slab(new Vector3(0.025f, 0.008f, 0.008f)), Mat.Bone, cream * 0.9f, Vector3.zero);
            Lit(root, "Coin", ItemKit.Tube(0.022f, 0.022f, 0.005f, 12), Gilt * 1.2f, new Vector3(0.012f, 0.07f, 0.01f), new Vector3(70f, 0f, 20f));
        }

        private static void RootbreakerKnot(Transform root, Color c)
        {
            var wood = new Color(0.33f, 0.22f, 0.12f);
            for (int i = 0; i < 3; i++)
                Solid(root, "Loop" + i, Ring(0.06f, 0.012f), Mat.Wood, wood * (0.9f + i * 0.1f), Vector3.zero, new Vector3(90f, i * 60f, 0f));
            Lit(root, "Seed", ItemKit.Orb(0.025f), c * 1.5f, Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                var dir = Quaternion.Euler(0f, i * 120f + 20f, 0f) * Vector3.forward;
                Solid(root, "Tendril" + i, ItemKit.Tube(0.007f, 0.002f, 0.09f, 5), Mat.Wood, wood * 0.8f, dir * 0.035f + Vector3.down * 0.05f, Along((Vector3.down + dir * 0.35f).normalized));
            }
            Solid(root, "Snapped", ItemKit.Lathe("rootbreakerBand", Circle(0.072f, 0.006f), 14, false, 250f), Mat.Steel, Iron, new Vector3(0f, 0.005f, 0f), new Vector3(0f, 30f, 0f));
        }

        private static Vector2[] Circle(float radius, float thickness)
        {
            var profile = new Vector2[9];
            for (int i = 0; i < profile.Length; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                profile[i] = new Vector2(radius + Mathf.Cos(a) * thickness, Mathf.Sin(a) * thickness);
            }
            return profile;
        }

        private static void TallymansLedger(Transform root, Color c)
        {
            var book = MeshKit.Pivot(root, "Ledger", Vector3.zero, new Vector3(0f, 25f, 0f));
            Solid(book, "Cover", ItemKit.Slab(new Vector3(0.13f, 0.21f, 0.045f)), Mat.Leather, new Color(0.16f, 0.28f, 0.2f), Vector3.zero);
            Solid(book, "Leaves", ItemKit.Slab(new Vector3(0.125f, 0.2f, 0.038f)), Mat.Cloth, Parchment, new Vector3(0.006f, 0f, 0f));
            for (int i = -1; i <= 1; i++)
                Solid(book, "SpineBand", ItemKit.Slab(new Vector3(0.012f, 0.008f, 0.05f)), Mat.Gold, Brass, new Vector3(-0.066f, i * 0.06f, 0f));
            Lit(book, "Eye", ItemKit.Orb(0.018f), c * 1.5f, new Vector3(0f, 0.02f, 0.023f), Vector3.zero, new Vector3(1.6f, 0.7f, 0.3f));
            Solid(book, "Pupil", ItemKit.Orb(0.008f), Mat.Dark, Color.black, new Vector3(0f, 0.02f, 0.027f));
            Solid(book, "Ribbon", ItemKit.Slab(new Vector3(0.012f, 0.07f, 0.002f)), Mat.Cloth, new Color(0.6f, 0.1f, 0.1f), new Vector3(0.02f, -0.13f, 0f));
            Solid(root, "Quill", ItemKit.Tube(0.004f, 0.002f, 0.22f, 5), Mat.Bone, Ivory, new Vector3(0.06f, -0.08f, 0.03f), new Vector3(0f, 0f, -20f));
            Solid(root, "Vane", ItemKit.Slab(new Vector3(0.025f, 0.1f, 0.003f)), Mat.Cloth, new Color(0.95f, 0.95f, 0.9f), new Vector3(0.115f, 0.07f, 0.03f), new Vector3(0f, 0f, -20f));
        }

        private static void LamplightersOil(Transform root, Color c)
        {
            Solid(root, "Can", ItemKit.Lathe("oilCan", new[] { new Vector2(0f, -0.1f), new Vector2(0.06f, -0.1f), new Vector2(0.065f, -0.08f), new Vector2(0.065f, 0f), new Vector2(0.05f, 0.03f), new Vector2(0.02f, 0.05f), new Vector2(0f, 0.055f) }, 12), Mat.Gold, Brass * 0.85f, Vector3.zero);
            Solid(root, "Cap", ItemKit.Tube(0.018f, 0.016f, 0.025f, 8), Mat.Gold, Brass, new Vector3(0f, 0.05f, 0f));
            Solid(root, "Spout", ItemKit.Tube(0.012f, 0.004f, 0.13f, 6), Mat.Gold, Brass, new Vector3(0.04f, 0f, 0f), new Vector3(0f, 0f, -55f));
            Solid(root, "Handle", Ring(0.04f, 0.006f), Mat.Gold, Brass * 0.8f, new Vector3(-0.065f, -0.02f, 0f), new Vector3(90f, 0f, 0f));
            Lit(root, "Drip", ItemKit.Orb(0.011f), c * 1.6f, new Vector3(0.15f, 0.055f, 0f), Vector3.zero, new Vector3(0.8f, 1.3f, 0.8f));
            Lit(root, "Wick", Flame, c * 1.8f, new Vector3(0.148f, 0.085f, 0f), Vector3.zero, Vector3.one * 0.8f);
        }

        private static void ChoristersBell(Transform root, Color c)
        {
            var gold = new Color(0.92f, 0.75f, 0.35f);
            Solid(root, "Bell", ItemKit.Lathe("handBell", new[] { new Vector2(0f, 0.04f), new Vector2(0.03f, 0.038f), new Vector2(0.045f, 0f), new Vector2(0.05f, -0.05f), new Vector2(0.07f, -0.1f), new Vector2(0.072f, -0.11f) }, 12, false), Mat.Gold, gold, Vector3.zero);
            Solid(root, "Lip", Ring(0.07f, 0.006f), Mat.Gold, gold, new Vector3(0f, -0.108f, 0f));
            Solid(root, "Clapper", ItemKit.Orb(0.016f), Mat.Steel, Iron, new Vector3(0f, -0.095f, 0f));
            Solid(root, "Handle", ItemKit.Tube(0.014f, 0.012f, 0.08f, 8), Mat.Wood, new Color(0.45f, 0.28f, 0.16f), new Vector3(0f, 0.04f, 0f));
            Solid(root, "Knob", ItemKit.Orb(0.02f), Mat.Wood, new Color(0.4f, 0.25f, 0.14f), new Vector3(0f, 0.125f, 0f));
            Lit(root, "Hymn", Ring(0.073f, 0.004f), c * 1.4f, new Vector3(0f, -0.115f, 0f));
            foreach (var (at, tilt) in new[] { (new Vector3(0.095f, 0.03f, 0f), -12f), (new Vector3(-0.09f, -0.01f, 0f), 10f) })
            {
                var note = MeshKit.Pivot(root, "Note", at, new Vector3(0f, 0f, tilt));
                Lit(note, "Head", ItemKit.Orb(0.012f), c * 1.5f, Vector3.zero, Vector3.zero, new Vector3(1.3f, 1f, 0.6f));
                Lit(note, "Stem", ItemKit.Slab(new Vector3(0.004f, 0.04f, 0.004f)), c * 1.5f, new Vector3(0.012f, 0.02f, 0f));
            }
        }

        private static void BannerOfTheFallen(Transform root, Color c)
        {
            var wood = new Color(0.3f, 0.2f, 0.12f);
            Solid(root, "Pole", ItemKit.Tube(0.007f, 0.007f, 0.3f, 6), Mat.Wood, wood, new Vector3(0f, -0.16f, 0f));
            Solid(root, "Bar", ItemKit.Tube(0.006f, 0.006f, 0.13f, 6), Mat.Wood, wood, new Vector3(0.065f, 0.12f, 0f), new Vector3(0f, 0f, 90f));
            var cloth = c * 0.8f;
            Solid(root, "Cloth", ItemKit.Slab(new Vector3(0.12f, 0.115f, 0.006f)), Mat.Cloth, cloth, new Vector3(0f, 0.0575f, 0.008f));
            foreach (float side in new[] { -1f, 1f })
                Solid(root, "Tail", ItemKit.Slab(new Vector3(0.058f, 0.06f, 0.006f)), Mat.Cloth, cloth * 0.92f, new Vector3(side * 0.031f, -0.028f, 0.008f), new Vector3(0f, 0f, side * 12f));
            Lit(root, "Skull", ItemKit.Orb(0.018f), new Color(1f, 0.85f, 0.6f) * 1.2f, new Vector3(0f, 0.065f, 0.013f), Vector3.zero, new Vector3(1f, 1.1f, 0.4f));
            foreach (float side in new[] { -1f, 1f })
                Solid(root, "SkullEye", ItemKit.Orb(0.005f), Mat.Dark, Color.black, new Vector3(side * 0.007f, 0.068f, 0.02f));
            Solid(root, "Finial", ItemKit.Orb(0.014f), Mat.Gold, Gilt, new Vector3(0f, 0.15f, 0f));
            Solid(root, "Spear", ItemKit.Tube(0.01f, 0f, 0.035f, 4), Mat.Steel, new Color(0.7f, 0.7f, 0.75f), new Vector3(0f, 0.16f, 0f));
        }

        private static void SharedVow(Transform root, Color c)
        {
            var pair = MeshKit.Pivot(root, "Vow", Vector3.zero, new Vector3(20f, 30f, 0f));
            Solid(pair, "RingA", Ring(0.055f, 0.011f), Mat.Gold, Gilt, new Vector3(-0.03f, 0f, 0f), new Vector3(90f, 0f, 0f));
            Solid(pair, "RingB", Ring(0.055f, 0.011f), Mat.Steel, new Color(0.85f, 0.87f, 0.9f), new Vector3(0.03f, 0f, 0f));
            Lit(pair, "GemA", ItemKit.Orb(0.014f), c * 1.5f, new Vector3(-0.03f, 0.066f, 0f));
            Lit(pair, "GemB", ItemKit.Orb(0.014f), c * 1.5f, new Vector3(0.096f, 0f, 0f));
        }

        private static void RallyingBell(Transform root, Color c)
        {
            var wood = new Color(0.38f, 0.24f, 0.14f);
            foreach (float side in new[] { -1f, 1f })
            {
                Solid(root, "Post", ItemKit.Slab(new Vector3(0.02f, 0.24f, 0.02f)), Mat.Wood, wood, new Vector3(side * 0.085f, -0.02f, 0f));
                Solid(root, "Foot", ItemKit.Slab(new Vector3(0.03f, 0.015f, 0.08f)), Mat.Wood, wood * 0.8f, new Vector3(side * 0.085f, -0.14f, 0f));
            }
            Solid(root, "Beam", ItemKit.Slab(new Vector3(0.21f, 0.025f, 0.03f)), Mat.Wood, wood * 0.9f, new Vector3(0f, 0.105f, 0f));
            Solid(root, "Bell", ItemKit.Lathe("rallyBell", new[] { new Vector2(0f, 0f), new Vector2(0.02f, -0.002f), new Vector2(0.035f, -0.02f), new Vector2(0.042f, -0.06f), new Vector2(0.06f, -0.1f), new Vector2(0.062f, -0.11f) }, 12, false), Mat.Gold, new Color(0.72f, 0.5f, 0.28f), new Vector3(0f, 0.09f, 0f));
            Solid(root, "Hanger", Ring(0.012f, 0.004f), Mat.Steel, Iron, new Vector3(0f, 0.095f, 0f), new Vector3(90f, 0f, 0f));
            Solid(root, "Ribbon", ItemKit.Slab(new Vector3(0.015f, 0.08f, 0.003f)), Mat.Cloth, new Color(0.75f, 0.12f, 0.1f), new Vector3(0.1f, 0.06f, 0.016f), new Vector3(0f, 0f, 8f));
            Lit(root, "Peal", Ring(0.064f, 0.004f), c * 1.3f, new Vector3(0f, -0.023f, 0f));
        }

        private static void WhettedFang(Transform root, Color c)
        {
            var knife = MeshKit.Pivot(root, "Knife", new Vector3(0.02f, 0.02f, 0f), new Vector3(0f, 0f, -40f));
            Solid(knife, "Grip", ItemKit.Tube(0.014f, 0.013f, 0.08f, 8), Mat.Leather, new Color(0.3f, 0.2f, 0.12f), new Vector3(0f, -0.12f, 0f));
            for (int i = 0; i < 3; i++) Solid(knife, "Wrap" + i, Ring(0.015f, 0.003f), Mat.Cloth, new Color(0.55f, 0.45f, 0.3f), new Vector3(0f, -0.105f + i * 0.025f, 0f));
            Solid(knife, "Guard", ItemKit.Slab(new Vector3(0.05f, 0.012f, 0.02f)), Mat.Bone, Ivory, new Vector3(0f, -0.04f, 0f));
            var blade = MeshKit.Pivot(knife, "Blade", new Vector3(0f, -0.035f, 0f));
            Fang(blade, new[] { 0.07f, 0.065f, 0.06f }, new[] { 0.016f, 0.012f, 0.008f }, -10f, new Color(0.95f, 0.93f, 0.88f), new Vector3(1f, 1f, 0.55f));
            for (int i = 0; i < 3; i++)
                Lit(root, "Spark" + i, ItemKit.Orb(0.006f), c * 1.6f, new Vector3(-0.03f - i * 0.02f, 0.08f + i * 0.025f, 0.01f));
        }

        private static void ConvergentStar(Transform root, Color c)
        {
            Lit(root, "Core", ItemKit.Orb(0.03f), c * 1.8f, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                bool longRay = i % 2 == 0;
                Lit(root, "Ray" + i, ItemKit.Tube(longRay ? 0.016f : 0.012f, 0f, longRay ? 0.12f : 0.07f, 4), c * (longRay ? 1.5f : 1.2f), Vector3.zero, new Vector3(0f, 0f, -i * 45f));
            }
            Solid(root, "Orbit", Ring(0.085f, 0.004f), Mat.Gold, Gilt, Vector3.zero, new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 22.5f) * Mathf.Deg2Rad;
                Lit(root, "Mote" + i, ItemKit.Orb(0.008f), c * 1.4f, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.13f);
            }
        }

        private static void PlagueCenser(Transform root, Color c)
        {
            var iron = new Color(0.28f, 0.27f, 0.24f);
            Solid(root, "Body", ItemKit.Orb(0.06f), Mat.Steel, iron, new Vector3(0f, -0.03f, 0f), Vector3.zero, new Vector3(1f, 1.05f, 1f));
            Solid(root, "Beak", ItemKit.Tube(0.032f, 0f, 0.11f, 8), Mat.Leather, new Color(0.3f, 0.22f, 0.15f), new Vector3(0f, -0.035f, 0.045f), new Vector3(105f, 0f, 0f));
            foreach (float side in new[] { -1f, 1f })
            {
                Lit(root, "Lens", ItemKit.Tube(0.018f, 0.018f, 0.006f, 10), c * 1.6f, new Vector3(side * 0.028f, -0.005f, 0.05f), new Vector3(90f, 0f, 0f));
                Solid(root, "LensRim", Ring(0.019f, 0.004f), Mat.Gold, Brass, new Vector3(side * 0.028f, -0.005f, 0.054f), new Vector3(90f, 0f, 0f));
            }
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward;
                Lit(root, "Vent" + i, ItemKit.Slab(new Vector3(0.012f, 0.025f, 0.008f)), c * 1.2f, dir * 0.058f + Vector3.down * 0.05f, Quaternion.LookRotation(dir).eulerAngles);
            }
            Solid(root, "Lid", ItemKit.Tube(0.03f, 0.012f, 0.03f, 8), Mat.Steel, iron * 1.1f, new Vector3(0f, 0.025f, 0f));
            Solid(root, "Chain", ItemKit.Slab(new Vector3(0.004f, 0.09f, 0.004f)), Mat.Steel, iron, new Vector3(0f, 0.1f, 0f));
            Solid(root, "Bail", Ring(0.018f, 0.004f), Mat.Steel, iron, new Vector3(0f, 0.15f, 0f), new Vector3(90f, 0f, 0f));
            var fume = new Color(c.r, c.g, c.b, 0.4f);
            Solid(root, "Fume0", ItemKit.Orb(0.02f), Mat.Smoke, fume, new Vector3(0.012f, 0.075f, 0f));
            Solid(root, "Fume1", ItemKit.Orb(0.025f), Mat.Smoke, fume, new Vector3(-0.014f, 0.1f, 0.01f));
            Solid(root, "Fume2", ItemKit.Orb(0.03f), Mat.Smoke, fume, new Vector3(0.008f, 0.13f, 0f));
        }

        private static void CinderCrown(Transform root, Color c)
        {
            var black = new Color(0.12f, 0.1f, 0.09f);
            var crown = MeshKit.Pivot(root, "Crown", new Vector3(0f, -0.05f, 0f), new Vector3(14f, 0f, 0f));
            Solid(crown, "Band", ItemKit.Lathe("cinderBand", new[] { new Vector2(0.068f, 0f), new Vector2(0.074f, 0.004f), new Vector2(0.074f, 0.042f), new Vector2(0.068f, 0.046f), new Vector2(0.064f, 0.042f), new Vector2(0.064f, 0.004f), new Vector2(0.068f, 0f) }, 16), Mat.Steel, black, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Solid(crown, "Point" + i, ItemKit.Tube(0.018f, 0f, 0.07f, 4), Mat.Steel, black, dir * 0.069f + Vector3.up * 0.045f, new Vector3(0f, 45f - i * 60f, 0f));
                Lit(crown, "Ember" + i, ItemKit.Orb(0.009f), c * 1.8f, dir * 0.069f + Vector3.up * 0.11f);
                Lit(crown, "Crack" + i, ItemKit.Slab(new Vector3(0.004f, 0.03f, 0.003f)), c * 1.5f, dir * 0.075f + Vector3.up * 0.022f, Quaternion.LookRotation(dir).eulerAngles + new Vector3(0f, 0f, i * 23f - 50f));
            }
            Lit(crown, "Heart", ItemKit.Orb(0.012f), c * 1.6f, new Vector3(0f, 0.022f, 0.076f));
        }

        private static void DuelistsRibbon(Transform root, Color c)
        {
            var blade = MeshKit.Pivot(root, "Rapier", new Vector3(0f, -0.02f, 0f), new Vector3(0f, 0f, 20f));
            Solid(blade, "Blade", ItemKit.Tube(0.006f, 0.002f, 0.22f, 4), Mat.Steel, new Color(0.85f, 0.85f, 0.9f), new Vector3(0f, 0.02f, 0f));
            Solid(blade, "Cup", ItemKit.Orb(0.03f), Mat.Gold, Gilt, Vector3.zero, Vector3.zero, new Vector3(1f, 0.45f, 1f));
            Solid(blade, "Grip", ItemKit.Tube(0.009f, 0.009f, 0.06f, 6), Mat.Leather, Ebony * 1.6f, new Vector3(0f, -0.065f, 0f));
            Solid(blade, "Pommel", ItemKit.Orb(0.012f), Mat.Gold, Gilt, new Vector3(0f, -0.1f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float y = 0.06f - i * 0.03f;
                Solid(root, "Ribbon" + i, ItemKit.Orb(0.5f), Mat.Cloth, c, new Vector3(0.035f + 0.012f * Mathf.Sin(i * 1.7f), y, 0.01f), new Vector3(0f, 25f * Mathf.Sin(i * 1.3f), -30f + i * 12f), new Vector3(0.06f, 0.03f, 0.006f));
            }
            Lit(root, "Knot", ItemKit.Orb(0.011f), c * 1.4f, new Vector3(0.01f, 0.085f, 0.012f));
        }

        private static void HoundsCollar(Transform root, Color c)
        {
            var collar = MeshKit.Pivot(root, "Collar", Vector3.zero, new Vector3(70f, 0f, 0f));
            Solid(collar, "Band", Ring(0.075f, 0.014f), Mat.Leather, c * 0.8f, Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 1.8f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Solid(collar, "Stud" + i, ItemKit.Tube(0.01f, 0f, 0.025f, 4), Mat.Steel, Iron * 1.6f, dir * 0.088f, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
            }
            Solid(collar, "Buckle", ItemKit.Slab(new Vector3(0.03f, 0.03f, 0.008f)), Mat.Gold, Brass, new Vector3(0f, 0f, -0.08f));
            Solid(root, "Tag", ItemKit.Tube(0.022f, 0.022f, 0.005f, 10), Mat.Gold, Brass, new Vector3(0f, -0.1f, 0.03f), new Vector3(90f, 0f, 0f));
            Lit(root, "Mark", ItemKit.Slab(new Vector3(0.012f, 0.012f, 0.003f)), Blood * 1.4f, new Vector3(0f, -0.1f, 0.034f), new Vector3(0f, 0f, 45f));
        }

        private static void BlackCandle(Transform root, Color c)
        {
            var wax = new Color(0.1f, 0.08f, 0.1f);
            Solid(root, "Dish", ItemKit.Tube(0.06f, 0.05f, 0.015f, 14), Mat.Steel, Iron, new Vector3(0f, -0.1f, 0f));
            Solid(root, "Wax", ItemKit.Tube(0.028f, 0.025f, 0.14f, 10), Mat.Dark, wax, new Vector3(0f, -0.02f, 0f));
            for (int i = 0; i < 3; i++)
                Solid(root, "Drip" + i, ItemKit.Orb(0.01f), Mat.Dark, wax * 1.2f, new Vector3(Mathf.Cos(i * 2.1f) * 0.027f, 0.02f - i * 0.03f, Mathf.Sin(i * 2.1f) * 0.027f), Vector3.zero, new Vector3(1f, 2.2f, 1f));
            Solid(root, "Wick", ItemKit.Slab(new Vector3(0.004f, 0.02f, 0.004f)), Mat.Dark, Ebony, new Vector3(0f, 0.06f, 0f));
            Lit(root, "Flame", Flame, c * 1.8f, new Vector3(0f, 0.09f, 0f), Vector3.zero, new Vector3(1.2f, 1.4f, 1.2f));
            Solid(root, "Handle", Ring(0.022f, 0.005f), Mat.Steel, Iron, new Vector3(0.065f, -0.095f, 0f), new Vector3(0f, 0f, 90f));
        }

        private static void SaintsVial(Transform root, Color c)
        {
            Lit(root, "Water", ItemKit.Orb(0.04f), c * 1.1f, new Vector3(0f, -0.05f, 0f), Vector3.zero, new Vector3(1f, 1.1f, 1f));
            Solid(root, "Glass", ItemKit.Lathe("saintVial", new[] { new Vector2(0f, -0.1f), new Vector2(0.045f, -0.08f), new Vector2(0.05f, -0.04f), new Vector2(0.02f, 0.02f), new Vector2(0.014f, 0.07f), new Vector2(0.018f, 0.075f) }, 12), Mat.Marble, new Color(0.85f, 0.9f, 0.95f), Vector3.zero, Vector3.zero, new Vector3(1.03f, 1f, 1.03f));
            Solid(root, "Cork", ItemKit.Tube(0.014f, 0.017f, 0.025f, 8), Mat.Wood, new Color(0.6f, 0.45f, 0.3f), new Vector3(0f, 0.085f, 0f));
            Solid(root, "Cross", ItemKit.Slab(new Vector3(0.006f, 0.04f, 0.004f)), Mat.Gold, Gilt, new Vector3(0f, -0.04f, 0.052f));
            Solid(root, "CrossBar", ItemKit.Slab(new Vector3(0.026f, 0.006f, 0.004f)), Mat.Gold, Gilt, new Vector3(0f, -0.03f, 0.052f));
            Solid(root, "Cord", Ring(0.018f, 0.004f), Mat.Cloth, Parchment, new Vector3(0f, 0.06f, 0f), new Vector3(90f, 0f, 0f));
        }

        private static void Stormglass(Transform root, Color c)
        {
            Solid(root, "Base", ItemKit.Tube(0.05f, 0.045f, 0.025f, 12), Mat.Wood, Ebony * 2f, new Vector3(0f, -0.11f, 0f));
            Solid(root, "Cap", ItemKit.Tube(0.035f, 0.04f, 0.02f, 12), Mat.Gold, Brass, new Vector3(0f, 0.1f, 0f));
            Solid(root, "Tube", ItemKit.Tube(0.035f, 0.035f, 0.19f, 12), Mat.Marble, new Color(0.75f, 0.85f, 0.95f), new Vector3(0f, -0.005f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float y = -0.08f + i * 0.045f;
                Lit(root, "Bolt" + i, ItemKit.Slab(new Vector3(0.006f, 0.04f, 0.004f)), c * (1.2f + 0.2f * i), new Vector3(0.008f * (i % 2 == 0 ? 1f : -1f), y, 0.038f), new Vector3(0f, 0f, i % 2 == 0 ? 30f : -30f));
            }
            foreach (float side in new[] { -1f, 1f })
                Solid(root, "Post" + side, ItemKit.Tube(0.005f, 0.005f, 0.2f, 4), Mat.Gold, Brass, new Vector3(side * 0.045f, -0.005f, 0f));
        }

        private static void MisersTooth(Transform root, Color c)
        {
            var tooth = MeshKit.Pivot(root, "Tooth", new Vector3(0f, 0.03f, 0f), new Vector3(180f, 0f, 8f));
            Fang(tooth, new[] { 0.05f, 0.045f, 0.035f }, new[] { 0.024f, 0.02f, 0.012f }, 8f, Ivory, new Vector3(1f, 1f, 0.8f));
            Solid(root, "Cap", ItemKit.Orb(0.026f), Mat.Gold, Gilt, new Vector3(0f, 0.035f, 0f), Vector3.zero, new Vector3(1f, 0.6f, 0.85f));
            Solid(root, "Loop", Ring(0.014f, 0.004f), Mat.Gold, Gilt, new Vector3(0f, 0.065f, 0f));
            for (int i = 0; i < 3; i++)
                Lit(root, "Coin" + i, ItemKit.Tube(0.018f, 0.018f, 0.004f, 10), c * 1.1f, new Vector3(-0.05f + i * 0.012f, -0.1f + i * 0.006f, 0.02f), new Vector3(80f, 0f, i * 20f));
        }

        private static void QuickdrawTassel(Transform root, Color c)
        {
            Solid(root, "Loop", Ring(0.025f, 0.005f), Mat.Leather, new Color(0.3f, 0.18f, 0.12f), new Vector3(0f, 0.135f, 0f), new Vector3(90f, 0f, 0f));
            Solid(root, "Collar", ItemKit.Tube(0.02f, 0.03f, 0.03f, 10), Mat.Gold, Brass, new Vector3(0f, 0.095f, 0f));
            Solid(root, "Bead", ItemKit.Orb(0.03f), Mat.Gold, Gilt, new Vector3(0f, 0.06f, 0f));
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a) * 0.22f, -1f, Mathf.Sin(a) * 0.22f).normalized;
                var start = new Vector3(Mathf.Cos(a) * 0.016f, 0.04f, Mathf.Sin(a) * 0.016f);
                Solid(root, "Strand" + i, ItemKit.Tube(0.005f, 0.003f, 0.13f, 8), Mat.Cloth, Color.Lerp(c, Blood, 0.3f * (i % 3)), start + dir * 0.065f, Along(dir));
            }
            Lit(root, "Gem", ItemKit.Orb(0.01f), c * 1.7f, new Vector3(0f, 0.06f, 0.03f));
        }

        private static void WellspringCup(Transform root, Color c)
        {
            Solid(root, "Foot", ItemKit.Tube(0.05f, 0.04f, 0.015f, 12), Mat.Gold, Brass, new Vector3(0f, -0.125f, 0f));
            Solid(root, "Stem", ItemKit.Tube(0.01f, 0.012f, 0.09f, 8), Mat.Gold, Gilt, new Vector3(0f, -0.08f, 0f));
            Solid(root, "Knop", ItemKit.Orb(0.02f), Mat.Gold, Gilt, new Vector3(0f, -0.08f, 0f));
            Solid(root, "Bowl", ItemKit.Lathe("wellspringBowl", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0.005f), new Vector2(0.062f, 0.04f), new Vector2(0.07f, 0.085f), new Vector2(0.064f, 0.085f), new Vector2(0.055f, 0.045f), new Vector2(0.028f, 0.012f), new Vector2(0f, 0.01f) }, 14), Mat.Gold, Gilt, new Vector3(0f, -0.04f, 0f));
            Lit(root, "Water", ItemKit.Tube(0.054f, 0.054f, 0.004f, 14), c * 1.3f, new Vector3(0f, 0.03f, 0f));
            Lit(root, "Band", Ring(0.067f, 0.004f), c * 1.5f, new Vector3(0f, 0.02f, 0f));
            Lit(root, "Spring", ItemKit.Orb(0.014f), c * 1.8f, new Vector3(0f, 0.065f, 0f), Vector3.zero, new Vector3(1f, 1.7f, 1f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad + 0.6f;
                Lit(root, "Drop" + i, ItemKit.Orb(0.006f), c * 1.6f, new Vector3(Mathf.Cos(a) * 0.03f, 0.09f + 0.015f * (i % 2), Mathf.Sin(a) * 0.03f));
            }
        }

        private static void DancersTether(Transform root, Color c)
        {
            var anklet = MeshKit.Pivot(root, "Anklet", new Vector3(0f, 0.03f, 0f), new Vector3(70f, 0f, 0f));
            Solid(anklet, "Band", Ring(0.075f, 0.008f), Mat.Gold, Gilt, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                if (i % 2 == 0) Solid(anklet, "Bell" + i, ItemKit.Orb(0.013f), Mat.Gold, Brass, dir * 0.075f + Vector3.down * 0.012f);
                else Lit(anklet, "Bead" + i, ItemKit.Orb(0.01f), c * 1.4f, dir * 0.075f);
            }
            for (int i = 0; i < 3; i++)
                Solid(root, "Link" + i, Ring(0.013f, 0.003f), Mat.Steel, Iron * 1.6f, new Vector3(0f, -0.06f - i * 0.024f, 0f), new Vector3(0f, i % 2 * 90f, 90f));
            Lit(root, "Charm", ItemKit.Orb(0.017f), c * 1.6f, new Vector3(0f, -0.15f, 0f), Vector3.zero, new Vector3(1f, 1.3f, 1f));
            Solid(root, "Ribbon", ItemKit.Slab(new Vector3(0.02f, 0.11f, 0.003f)), Mat.Cloth, c * 0.8f, new Vector3(0.05f, -0.09f, 0.02f), new Vector3(0f, 0f, -12f));
        }

        private static void LifelineRope(Transform root, Color c)
        {
            var rope = new Color(0.72f, 0.58f, 0.36f);
            var coil = MeshKit.Pivot(root, "Coil", new Vector3(0f, -0.01f, 0f), new Vector3(62f, 0f, 0f));
            for (int i = 0; i < 4; i++)
                Solid(coil, "Turn" + i, Ring(0.075f - 0.004f * i, 0.012f), Mat.Cloth, rope * (1f - 0.06f * i), new Vector3(0f, -0.04f + i * 0.026f, 0f));
            Solid(coil, "Wrap", ItemKit.Tube(0.083f, 0.083f, 0.03f, 14), Mat.Leather, new Color(0.3f, 0.18f, 0.12f), new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(1f, 1f, 0.12f));
            Solid(root, "Tail", ItemKit.Tube(0.01f, 0.007f, 0.11f, 6), Mat.Cloth, rope, new Vector3(0.07f, -0.1f, 0.02f), new Vector3(0f, 0f, 18f));
            Solid(root, "Knot", ItemKit.Orb(0.014f), Mat.Cloth, rope * 0.9f, new Vector3(0.082f, -0.153f, 0.02f));
            Solid(root, "Clip", Ring(0.026f, 0.005f), Mat.Steel, Iron * 1.7f, new Vector3(-0.07f, 0.09f, 0.02f), new Vector3(90f, 0f, 0f), new Vector3(1f, 1f, 1.4f));
            Lit(root, "Gate", ItemKit.Orb(0.009f), c * 1.7f, new Vector3(-0.07f, 0.11f, 0.02f));
        }

        private static void HangmansHook(Transform root, Color c)
        {
            Solid(root, "Eye", Ring(0.024f, 0.006f), Mat.Steel, Iron * 1.5f, new Vector3(0f, 0.14f, 0f), new Vector3(90f, 0f, 0f));
            Solid(root, "Shank", ItemKit.Tube(0.013f, 0.011f, 0.17f, 6), Mat.Steel, Iron * 1.3f, new Vector3(0f, 0.04f, 0f));
            Lit(root, "Rune", Ring(0.015f, 0.003f), c * 1.6f, new Vector3(0f, 0.07f, 0f));
            const float radius = 0.05f;
            for (int i = 0; i < 6; i++)
            {
                float mid = 195f + i * 30f;
                float rad = mid * Mathf.Deg2Rad;
                var at = new Vector3(radius + radius * Mathf.Cos(rad), -0.045f + radius * Mathf.Sin(rad), 0f);
                Solid(root, "Bend" + i, ItemKit.Tube(0.011f - 0.0012f * i, 0.011f - 0.0012f * (i + 1), 0.028f, 6), Mat.Steel, Iron * 1.3f, at, new Vector3(0f, 0f, mid));
            }
            Solid(root, "Barb", ItemKit.Tube(0.005f, 0f, 0.04f, 6), Mat.Steel, Iron * 1.8f, new Vector3(0.1f, -0.025f, 0f));
        }

        private static void RegicidePin(Transform root, Color c)
        {
            Solid(root, "Needle", ItemKit.Tube(0.004f, 0.0015f, 0.2f, 6), Mat.Steel, Iron * 2f, new Vector3(0f, -0.06f, 0f));
            Solid(root, "Guard", Ring(0.022f, 0.004f), Mat.Gold, Brass, new Vector3(0f, 0.035f, 0f));
            Solid(root, "Collar", ItemKit.Tube(0.018f, 0.03f, 0.03f, 10), Mat.Gold, Brass, new Vector3(0f, 0.06f, 0f));
            Solid(root, "Band", ItemKit.Tube(0.036f, 0.04f, 0.03f, 12), Mat.Gold, Gilt, new Vector3(0f, 0.09f, 0f));
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                var rim = new Vector3(Mathf.Cos(a) * 0.036f, 0.105f, Mathf.Sin(a) * 0.036f);
                Solid(root, "Point" + i, ItemKit.Tube(0.011f, 0f, 0.045f, 4), Mat.Gold, Gilt, rim + Vector3.up * 0.022f);
                Lit(root, "Pearl" + i, ItemKit.Orb(0.006f), c * 1.6f, rim + Vector3.up * 0.048f);
            }
            Lit(root, "Gem", ItemKit.Orb(0.015f), c * 1.7f, new Vector3(0f, 0.09f, 0.04f));
        }

        private static void GamblersBones(Transform root, Color c)
        {
            var bone = new Color(0.93f, 0.89f, 0.78f);
            var dice = new[] { (new Vector3(-0.02f, -0.06f, 0.02f), new Vector3(8f, 25f, 4f)), (new Vector3(0.055f, -0.055f, -0.01f), new Vector3(35f, 60f, 18f)), (new Vector3(0.015f, 0.0f, 0.0f), new Vector3(-20f, 10f, 40f)) };
            for (int i = 0; i < dice.Length; i++)
            {
                var die = MeshKit.Pivot(root, "Die" + i, dice[i].Item1, dice[i].Item2);
                Solid(die, "Cube", ItemKit.Slab(Vector3.one * 0.052f), Mat.Bone, bone * (0.95f + 0.03f * i), Vector3.zero);
                int[] counts = { 1, 6, 2, 5, 3, 4 };
                var normals = new[] { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
                for (int f = 0; f < 6; f++)
                {
                    var n = normals[f];
                    var u = Vector3.Cross(n, Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up).normalized;
                    var v = Vector3.Cross(n, u);
                    foreach (var p in Pips(counts[f]))
                    {
                        var at = n * 0.0262f + (u * p.x + v * p.y) * 0.013f;
                        if (f == 0) Lit(die, "Pip", ItemKit.Orb(0.0055f), c * 1.7f, at);
                        else Solid(die, "Pip", ItemKit.Orb(0.005f), Mat.Dark, new Color(0.08f, 0.05f, 0.05f), at);
                    }
                }
            }
        }

        private static Vector2[] Pips(int n) => n switch
        {
            1 => new[] { Vector2.zero },
            2 => new[] { new Vector2(-1f, -1f), new Vector2(1f, 1f) },
            3 => new[] { new Vector2(-1f, -1f), Vector2.zero, new Vector2(1f, 1f) },
            4 => new[] { new Vector2(-1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f) },
            5 => new[] { new Vector2(-1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), Vector2.zero },
            _ => new[] { new Vector2(-1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, 0f), new Vector2(1f, 0f) },
        };

        private static void HourglassOfRuin(Transform root, Color c)
        {
            var wood = new Color(0.22f, 0.12f, 0.08f);
            foreach (float y in new[] { -0.11f, 0.11f })
            {
                float s = Mathf.Sign(y);
                Solid(root, "Cap" + y, ItemKit.Lathe("hourCap", new[] { new Vector2(0f, 0f), new Vector2(0.072f, 0f), new Vector2(0.076f, 0.008f), new Vector2(0.07f, 0.014f), new Vector2(0.074f, 0.02f), new Vector2(0f, 0.02f) }, 14), Mat.Wood, wood, new Vector3(0f, y - (s > 0 ? 0f : 0.02f), 0f));
                Solid(root, "Finial" + y, ItemKit.Orb(0.014f), Mat.Gold, Gilt, new Vector3(0f, y + s * 0.03f, 0f));
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                var at = new Vector3(Mathf.Cos(a) * 0.058f, 0f, Mathf.Sin(a) * 0.058f);
                Solid(root, "Post" + i, ItemKit.Lathe("hourPost", new[] { new Vector2(0f, -0.1f), new Vector2(0.006f, -0.1f), new Vector2(0.009f, -0.08f), new Vector2(0.005f, -0.04f), new Vector2(0.009f, 0f), new Vector2(0.005f, 0.04f), new Vector2(0.009f, 0.08f), new Vector2(0.006f, 0.1f), new Vector2(0f, 0.1f) }, 10), Mat.Gold, Brass, at);
            }
            Solid(root, "Glass", ItemKit.Lathe("hourGlass", new[] { new Vector2(0f, -0.1f), new Vector2(0.046f, -0.098f), new Vector2(0.05f, -0.07f), new Vector2(0.03f, -0.02f), new Vector2(0.006f, 0f), new Vector2(0.03f, 0.02f), new Vector2(0.05f, 0.07f), new Vector2(0.046f, 0.098f), new Vector2(0f, 0.1f) }, 14), Mat.Smoke, new Color(0.8f, 0.85f, 1f, 0.28f), Vector3.zero);
            Lit(root, "SandTop", ItemKit.Lathe("hourSandTop", new[] { new Vector2(0f, 0.015f), new Vector2(0.025f, 0.03f), new Vector2(0.04f, 0.06f), new Vector2(0f, 0.06f) }, 12), c * 1.2f, Vector3.zero);
            Lit(root, "SandBottom", ItemKit.Lathe("hourSandBottom", new[] { new Vector2(0f, -0.098f), new Vector2(0.045f, -0.096f), new Vector2(0.044f, -0.075f), new Vector2(0f, -0.045f) }, 12), c * 1.5f, Vector3.zero);
        }

        private static void DominoSkull(Transform root, Color c)
        {
            var bone = new Color(0.88f, 0.84f, 0.72f);
            Solid(root, "Cranium", ItemKit.Orb(0.068f), Mat.Bone, bone, new Vector3(0f, 0.025f, -0.005f), Vector3.zero, new Vector3(0.92f, 0.95f, 1.1f));
            Solid(root, "Face", ItemKit.Slab(new Vector3(0.09f, 0.06f, 0.06f)), Mat.Bone, bone * 0.96f, new Vector3(0f, -0.012f, 0.03f));
            Solid(root, "Brow", ItemKit.Slab(new Vector3(0.098f, 0.016f, 0.03f)), Mat.Bone, bone, new Vector3(0f, 0.022f, 0.052f));
            foreach (float side in new[] { -1f, 1f })
            {
                Solid(root, "Socket", ItemKit.Orb(0.017f), Mat.Dark, new Color(0.04f, 0.03f, 0.03f), new Vector3(side * 0.023f, 0.006f, 0.058f), Vector3.zero, new Vector3(1.1f, 1f, 0.6f));
                Lit(root, "Eye", ItemKit.Orb(0.007f), new Color(1f, 0.45f, 0.2f) * 2f, new Vector3(side * 0.023f, 0.006f, 0.066f));
                Solid(root, "Cheek", ItemKit.Orb(0.016f), Mat.Bone, bone * 0.93f, new Vector3(side * 0.04f, -0.018f, 0.045f), Vector3.zero, new Vector3(0.8f, 0.7f, 1.2f));
            }
            Solid(root, "Nose", ItemKit.Gem(0.009f, 0.02f, 3), Mat.Dark, Color.black, new Vector3(0f, -0.012f, 0.06f), new Vector3(180f, 0f, 0f));
            Solid(root, "Jaw", ItemKit.Slab(new Vector3(0.07f, 0.022f, 0.05f)), Mat.Bone, bone * 0.9f, new Vector3(0f, -0.055f, 0.03f), new Vector3(10f, 0f, 0f));
            for (int i = 0; i < 6; i++)
                Lit(root, "Crack" + i, ItemKit.Slab(new Vector3(0.003f, 0.022f, 0.003f)), new Color(1f, 0.45f, 0.2f) * 1.6f, new Vector3(0.012f + Mathf.Sin(i * 1.7f) * 0.012f, 0.085f - i * 0.012f, 0.03f + i * 0.004f), new Vector3(-20f, 0f, (i % 2 == 0 ? 30f : -25f)));
            for (int i = 0; i < 5; i++)
            {
                var tile = MeshKit.Pivot(root, "Domino" + i, new Vector3(-0.1f + i * 0.02f, -0.07f + i * 0.004f, -0.02f - i * 0.012f), new Vector3(0f, 25f, -8f - i * 16f));
                Solid(tile, "Body", ItemKit.Slab(new Vector3(0.03f, 0.058f, 0.01f)), Mat.Bone, new Color(0.08f, 0.07f, 0.07f), new Vector3(0f, 0.029f, 0f));
                Solid(tile, "Bar", ItemKit.Slab(new Vector3(0.022f, 0.002f, 0.002f)), Mat.Gold, Gilt, new Vector3(0f, 0.029f, 0.0055f));
                for (int k = 0; k < 1 + i % 3; k++) Solid(tile, "Pip" + k, ItemKit.Orb(0.003f), Mat.Bone, Ivory, new Vector3(-0.007f + k * 0.007f, 0.044f, 0.0055f));
            }
        }

        private static void WispLantern(Transform root, Color c)
        {
            var iron = new Color(0.28f, 0.29f, 0.33f);
            Solid(root, "Base", ItemKit.Lathe("wispBase", new[] { new Vector2(0f, 0f), new Vector2(0.058f, 0f), new Vector2(0.06f, 0.008f), new Vector2(0.052f, 0.014f), new Vector2(0.05f, 0.022f), new Vector2(0f, 0.022f) }, 16), Mat.Steel, iron, new Vector3(0f, -0.09f, 0f));
            Solid(root, "Hood", ItemKit.Lathe("wispHood", new[] { new Vector2(0f, 0.05f), new Vector2(0.012f, 0.05f), new Vector2(0.02f, 0.032f), new Vector2(0.044f, 0.012f), new Vector2(0.055f, 0f), new Vector2(0f, 0f) }, 16), Mat.Steel, iron, new Vector3(0f, 0.068f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                var at = new Vector3(Mathf.Cos(a) * 0.048f, -0.01f, Mathf.Sin(a) * 0.048f);
                Solid(root, "Bar" + i, ItemKit.Lathe("wispBar", new[] { new Vector2(0f, -0.07f), new Vector2(0.004f, -0.07f), new Vector2(0.0055f, -0.04f), new Vector2(0.0035f, 0f), new Vector2(0.0055f, 0.04f), new Vector2(0.004f, 0.078f), new Vector2(0f, 0.078f) }, 8), Mat.Steel, iron * 1.3f, at);
            }
            Solid(root, "Glass", ItemKit.Tube(0.044f, 0.044f, 0.14f, 16), Mat.Smoke, new Color(c.r, c.g, c.b, 0.22f), new Vector3(0f, -0.075f, 0f));
            Lit(root, "Wisp", ItemKit.Orb(0.022f), Color.Lerp(c, Color.white, 0.3f) * 2f, new Vector3(0f, 0f, 0f), Vector3.zero, new Vector3(1f, 1.3f, 1f));
            Lit(root, "WispTail", ItemKit.Thorn(0.014f, 0.05f), c * 1.5f, new Vector3(0f, 0.012f, 0f), new Vector3(15f, 0f, 10f));
            for (int i = 0; i < 4; i++)
                Lit(root, "Mote" + i, ItemKit.Orb(0.004f), c * 1.8f, new Vector3(Mathf.Cos(i * 1.57f + 0.5f) * 0.03f, -0.04f + i * 0.025f, Mathf.Sin(i * 1.57f + 0.5f) * 0.03f));
            Solid(root, "Ring", Ring(0.02f, 0.004f), Mat.Steel, iron * 1.4f, new Vector3(0f, 0.125f, 0f), new Vector3(90f, 0f, 0f));
        }

        private static void MartyrsThorns(Transform root, Color c)
        {
            var wood = new Color(0.27f, 0.17f, 0.1f);
            var crown = MeshKit.Pivot(root, "Crown", Vector3.zero, new Vector3(18f, 0f, 0f));
            for (int s = 0; s < 3; s++)
                Solid(crown, "Vine" + s, Ring(0.072f + s * 0.003f, 0.0075f - s * 0.001f), Mat.Wood, wood * (1f + s * 0.12f), new Vector3(0f, s * 0.008f - 0.008f, 0f), new Vector3(Mathf.Sin(s * 2.1f) * 6f, s * 50f, Mathf.Cos(s * 2.1f) * 6f));
            for (int i = 0; i < 16; i++)
            {
                float a = (i * 22.5f + (i % 2) * 7f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), i % 2 == 0 ? 0.55f : -0.15f, Mathf.Sin(a)).normalized;
                Solid(crown, "Thorn" + i, ItemKit.Thorn(0.006f, i % 2 == 0 ? 0.04f : 0.026f), Mat.Bone, new Color(0.62f, 0.52f, 0.38f), new Vector3(Mathf.Cos(a) * 0.076f, 0f, Mathf.Sin(a) * 0.076f), Along(dir));
                if (i % 4 == 0) Lit(crown, "Drop" + i, ItemKit.Orb(0.0055f), c * 1.7f, new Vector3(Mathf.Cos(a) * 0.08f, -0.012f, Mathf.Sin(a) * 0.08f), Vector3.zero, new Vector3(1f, 1.6f, 1f));
            }
            Lit(root, "Heart", ItemKit.Orb(0.02f), c * 1.4f, new Vector3(0f, -0.02f, 0f), Vector3.zero, new Vector3(1f, 1.2f, 0.9f));
        }

        private static void LodestoneHeart(Transform root, Color c)
        {
            var stone = new Color(0.32f, 0.3f, 0.36f);
            Solid(root, "Stone", ItemKit.Gem(0.062f, 0.15f, 7), Mat.Basalt, stone, new Vector3(0f, 0.005f, 0f), new Vector3(180f, 20f, 8f));
            Solid(root, "Lobe", ItemKit.Gem(0.045f, 0.1f, 6), Mat.Basalt, stone * 1.1f, new Vector3(0.028f, 0.02f, 0.01f), new Vector3(170f, 50f, -20f));
            for (int i = 0; i < 5; i++)
                Lit(root, "Vein" + i, ItemKit.Slab(new Vector3(0.0035f, 0.06f, 0.0035f)), c * 1.8f, new Vector3(-0.03f + i * 0.015f, 0.0f + Mathf.Sin(i) * 0.015f, 0.045f), new Vector3(-15f, 0f, i * 22f - 45f));
            Lit(root, "Core", ItemKit.Orb(0.02f), c * 1.5f, new Vector3(0f, 0.01f, 0.04f));
        }

        private static void TrophyHook(Transform root, Color c)
        {
            Solid(root, "Plaque", ItemKit.Slab(new Vector3(0.16f, 0.2f, 0.02f)), Mat.Wood, Ebony * 2.2f, new Vector3(0f, -0.01f, -0.025f));
            Solid(root, "Trim", ItemKit.Slab(new Vector3(0.17f, 0.012f, 0.024f)), Mat.Gold, Brass, new Vector3(0f, 0.095f, -0.025f));
            Solid(root, "Brow", ItemKit.Slab(new Vector3(0.08f, 0.05f, 0.03f)), Mat.Bone, Ivory, new Vector3(0f, 0.02f, 0f));
            foreach (float side in new[] { -1f, 1f })
            {
                var horn = MeshKit.Pivot(root, "Horn", new Vector3(side * 0.03f, 0.04f, 0f), new Vector3(0f, 0f, -side * 40f));
                Fang(horn, new[] { 0.06f, 0.055f, 0.05f }, new[] { 0.022f, 0.016f, 0.01f }, 14f, Ivory, Vector3.one);
                Lit(root, "Eye", ItemKit.Orb(0.007f), c * 1.8f, new Vector3(side * 0.02f, 0.02f, 0.017f));
            }
            Solid(root, "Peg", ItemKit.Tube(0.008f, 0.008f, 0.05f, 6), Mat.Steel, Iron * 1.5f, new Vector3(0f, -0.085f, 0.0f), new Vector3(90f, 0f, 0f));
            Lit(root, "Brand", Ring(0.018f, 0.003f), c * 1.5f, new Vector3(0f, -0.03f, 0.0f), new Vector3(90f, 0f, 0f));
        }

        private static void BombersBandolier(Transform root, Color c)
        {
            var leather = new Color(0.4f, 0.27f, 0.17f);
            var strap = MeshKit.Pivot(root, "Strap", Vector3.zero, new Vector3(0f, 0f, -32f));
            Solid(strap, "Belt", ItemKit.Slab(new Vector3(0.05f, 0.3f, 0.012f)), Mat.Leather, leather, Vector3.zero);
            Solid(strap, "Buckle", ItemKit.Slab(new Vector3(0.04f, 0.022f, 0.016f)), Mat.Gold, Brass, new Vector3(0f, 0.13f, 0.002f));
            for (int i = 0; i < 3; i++)
            {
                float y = -0.09f + i * 0.075f;
                Solid(strap, "Loop" + i, ItemKit.Slab(new Vector3(0.056f, 0.012f, 0.02f)), Mat.Leather, leather * 0.7f, new Vector3(0f, y + 0.02f, 0.004f));
                Solid(strap, "Flask" + i, ItemKit.Orb(0.026f), Mat.Marble, new Color(0.35f, 0.3f, 0.28f), new Vector3(0f, y, 0.03f));
                Solid(strap, "Neck" + i, ItemKit.Tube(0.01f, 0.012f, 0.03f, 6), Mat.Marble, new Color(0.35f, 0.3f, 0.28f), new Vector3(0f, y + 0.032f, 0.03f));
                Lit(strap, "Fuse" + i, ItemKit.Orb(0.007f), c * 1.8f, new Vector3(0f, y + 0.052f, 0.03f));
            }
        }

        private static void MagpiesRing(Transform root, Color c)
        {
            var black = new Color(0.07f, 0.07f, 0.1f);
            Solid(root, "Band", Ring(0.045f, 0.008f), Mat.Gold, Gilt, new Vector3(0f, -0.06f, 0f), new Vector3(90f, 0f, 0f));
            Solid(root, "Body", ItemKit.Orb(0.03f), Mat.Dark, black, new Vector3(0f, 0.005f, 0f), Vector3.zero, new Vector3(0.9f, 0.85f, 1.6f));
            Solid(root, "Wing", ItemKit.Orb(0.022f), Mat.Marble, new Color(0.9f, 0.92f, 0.95f), new Vector3(0f, 0.008f, -0.005f), Vector3.zero, new Vector3(1.5f, 0.5f, 1.4f));
            Solid(root, "Head", ItemKit.Orb(0.02f), Mat.Dark, black, new Vector3(0f, 0.03f, 0.04f));
            Solid(root, "Beak", ItemKit.Tube(0.008f, 0f, 0.03f, 4), Mat.Dark, black * 2f, new Vector3(0f, 0.028f, 0.068f), new Vector3(90f, 0f, 0f));
            Solid(root, "Tail", ItemKit.Slab(new Vector3(0.022f, 0.006f, 0.08f)), Mat.Dark, c * 0.5f, new Vector3(0f, 0.0f, -0.08f), new Vector3(-14f, 0f, 0f));
            Lit(root, "Eye", ItemKit.Orb(0.005f), c * 1.8f, new Vector3(0.012f, 0.036f, 0.056f));
            Solid(root, "KeyBow", Ring(0.014f, 0.003f), Mat.Gold, Gilt, new Vector3(0.085f, -0.02f, 0f), new Vector3(90f, 0f, 0f));
            Solid(root, "KeyShaft", ItemKit.Tube(0.004f, 0.004f, 0.08f, 6), Mat.Gold, Gilt, new Vector3(0.085f, -0.075f, 0f));
            Solid(root, "KeyBit", ItemKit.Slab(new Vector3(0.022f, 0.01f, 0.006f)), Mat.Gold, Gilt, new Vector3(0.096f, -0.105f, 0f));
        }

        private static void BondLocket(Transform root, Color c)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                var at = new Vector3(side * 0.058f, -0.03f, 0f);
                Solid(root, "Locket", ItemKit.Tube(0.04f, 0.04f, 0.014f, 14), Mat.Gold, Gilt, at, new Vector3(90f, 0f, 0f));
                Solid(root, "Rim", Ring(0.04f, 0.004f), Mat.Gold, Brass, at + new Vector3(0f, 0f, 0.002f), new Vector3(90f, 0f, 0f));
                Lit(root, "Heart", ItemKit.Orb(0.014f), c * 1.6f, at + new Vector3(0f, 0f, 0.009f), Vector3.zero, new Vector3(1f, 1f, 0.4f));
                Solid(root, "Bail", Ring(0.01f, 0.003f), Mat.Gold, Brass, at + new Vector3(0f, 0.044f, 0f), new Vector3(0f, 90f, 0f));
            }
            Solid(root, "Chain", Ring(0.075f, 0.003f), Mat.Steel, Iron * 1.7f, new Vector3(0f, 0.02f, 0f), new Vector3(90f, 0f, 0f), new Vector3(1f, 1f, 0.7f));
            Solid(root, "Link", Ring(0.02f, 0.004f), Mat.Gold, Brass, new Vector3(0f, -0.03f, 0f), new Vector3(90f, 0f, 0f));
            Lit(root, "Knot", ItemKit.Orb(0.011f), c * 1.8f, new Vector3(0f, -0.03f, 0.004f));
        }
    }
}
