using Deepbound.Classes;
using UnityEngine;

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

        private static readonly Color WeaponAsh = new Color(0.24f, 0.17f, 0.13f), WeaponIron = new Color(0.45f, 0.46f, 0.5f);

        private static void Shaft(Transform p, float from, float to, float radius, Color tint)
            => Tinted(p, "Shaft", MeshKit.Cylinder(radius, radius * 0.9f, to - from, 8), Mat.Wood, tint, new Vector3(0f, (from + to) * 0.5f, 0f));

        private static void Spikes(Transform p, Vector3 centre, float radius, int count, float length)
        {
            for (int i = 0; i < count; i++)
            {
                var dir = Quaternion.Euler(0f, i * 360f / count, i % 2 == 0 ? 35f : -35f) * Vector3.up;
                Tinted(p, "Spike" + i, MeshKit.Cylinder(0.014f, 0.002f, length, 5), Mat.Steel, WeaponIron, centre + dir * radius, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
            }
        }

        private static void Chain(Transform p, int links, Vector3 from, float step, float sway)
        {
            for (int i = 0; i < links; i++)
            {
                float u = (i + 0.5f) / links;
                var at = from + new Vector3(sway * Mathf.Sin(u * Mathf.PI * 0.5f), i * step, 0f);
                Tinted(p, "Link" + i, MeshKit.Box(new Vector3(0.07f, 0.09f, 0.028f)), Mat.Steel, WeaponIron, at, new Vector3(0f, i % 2 * 90f, sway * -120f * u));
            }
        }

        public static void BuildWeaponModel(Transform p, int id, float scale = 1f, WeaponMark mark = WeaponMark.None)
        {
            var root = MeshKit.Pivot(p, "WeaponModel", Vector3.zero);
            root.localScale = Vector3.one * scale;
            var def = Weapons.Get(id);
            var glow = def != null ? def.Glow : Weapons.Glow(id);
            int k = (id - Weapons.FirstId) % Weapons.PerClass;
            var cls = (ClassId)((id - Weapons.FirstId) / Weapons.PerClass);
            float tip = 0.9f, edge = 0.5f;

            switch (cls, k)
            {
                case (ClassId.Knight, 1):
                    Shaft(root, -0.2f, 0.45f, 0.026f, WeaponAsh);
                    for (int i = 0; i < 5; i++)
                        Tinted(root, "Link" + i, MeshKit.Box(new Vector3(0.035f, 0.05f, 0.012f)), Mat.Steel, WeaponIron, new Vector3(0f, 0.5f + i * 0.055f, 0f), new Vector3(0f, i % 2 * 90f, 0f));
                    Tinted(root, "Ball", MeshKit.Ball(0.1f, 8, 6), Mat.Steel, new Color(0.35f, 0.36f, 0.4f), new Vector3(0f, 0.86f, 0f));
                    Spikes(root, new Vector3(0f, 0.86f, 0f), 0.09f, 8, 0.07f);
                    tip = 0.95f; edge = 0.86f;
                    break;
                case (ClassId.Knight, 2):
                    Shaft(root, -0.3f, 1.1f, 0.022f, WeaponAsh);
                    Tinted(root, "Axe", MeshKit.Box(new Vector3(0.035f, 0.26f, 0.2f)), Mat.Steel, WeaponIron, new Vector3(0f, 0.92f, 0.11f), new Vector3(0f, 0f, 0f));
                    Tinted(root, "Spear", MeshKit.Cylinder(0.03f, 0.002f, 0.24f, 4), Mat.Steel, WeaponIron, new Vector3(0f, 1.2f, 0f));
                    Tinted(root, "Hook", MeshKit.Box(new Vector3(0.03f, 0.16f, 0.05f)), Mat.Steel, WeaponIron, new Vector3(0f, 0.9f, -0.07f));
                    tip = 1.3f; edge = 0.95f;
                    break;
                case (ClassId.Mage, 1):
                    Shaft(root, -0.25f, 0.6f, 0.016f, new Color(0.2f, 0.15f, 0.12f));
                    for (int i = 0; i < 3; i++) MeshKit.Part(root, "Band" + i, Ring(0.022f, 0.006f), Mat.Gold, new Vector3(0f, 0.2f + i * 0.14f, 0f), new Vector3(90f, 0f, 0f));
                    Lit(root, "Orb", MeshKit.Ball(0.055f, 8, 6), glow, new Vector3(0f, 0.68f, 0f));
                    tip = 0.75f; edge = 0.6f;
                    break;
                case (ClassId.Mage, 2):
                    Tinted(root, "Cover", MeshKit.Box(new Vector3(0.28f, 0.05f, 0.36f)), Mat.Leather, new Color(0.25f, 0.14f, 0.3f), new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0f, 0f));
                    Tinted(root, "Pages", MeshKit.Box(new Vector3(0.24f, 0.04f, 0.32f)), Mat.Cloth, new Color(0.85f, 0.8f, 0.65f), new Vector3(0f, 0.235f, 0f));
                    Lit(root, "Rune", MeshKit.Ball(0.04f, 8, 6), glow, new Vector3(0f, 0.27f, 0f));
                    for (int i = 0; i < 4; i++) Lit(root, "Mote" + i, MeshKit.Ball(0.018f, 6, 4), glow, new Vector3(Mathf.Cos(i * 1.57f) * 0.22f, 0.4f + i * 0.03f, Mathf.Sin(i * 1.57f) * 0.22f));
                    tip = 0.4f; edge = 0.25f;
                    break;
                case (ClassId.Cleric, 1):
                    Shaft(root, -0.2f, 0.65f, 0.028f, WeaponAsh);
                    Tinted(root, "Head", MeshKit.Box(new Vector3(0.3f, 0.17f, 0.17f)), Mat.Steel, new Color(0.7f, 0.66f, 0.5f), new Vector3(0f, 0.72f, 0f));
                    Lit(root, "Sun", MeshKit.Ball(0.06f, 8, 6), glow, new Vector3(0f, 0.72f, 0.09f));
                    Tinted(root, "Cap", MeshKit.Ball(0.04f, 6, 4), Mat.Gold, new Color(0.9f, 0.75f, 0.3f), new Vector3(0f, 0.84f, 0f));
                    tip = 0.85f; edge = 0.72f;
                    break;
                case (ClassId.Cleric, 2):
                    Shaft(root, -0.2f, 0.4f, 0.02f, WeaponAsh);
                    Tinted(root, "Cage", MeshKit.Cylinder(0.09f, 0.07f, 0.2f, 6), Mat.Gold, new Color(0.7f, 0.6f, 0.3f), new Vector3(0f, 0.52f, 0f));
                    Lit(root, "Flame", MeshKit.Ball(0.055f, 8, 6), glow, new Vector3(0f, 0.52f, 0f));
                    Tinted(root, "Hood", MeshKit.Cylinder(0.01f, 0.08f, 0.06f, 6), Mat.Gold, new Color(0.7f, 0.6f, 0.3f), new Vector3(0f, 0.65f, 0f));
                    tip = 0.75f; edge = 0.52f;
                    break;
                case (ClassId.Rogue, 1):
                    Tinted(root, "Grip", MeshKit.Cylinder(0.018f, 0.016f, 0.14f, 6), Mat.Leather, new Color(0.2f, 0.15f, 0.12f), new Vector3(0f, 0.02f, 0f));
                    Tinted(root, "Cup", MeshKit.Ball(0.07f, 8, 5), Mat.Gold, new Color(0.8f, 0.65f, 0.3f), new Vector3(0f, 0.12f, 0f), Vector3.zero, new Vector3(1f, 0.5f, 1f));
                    Tinted(root, "Blade", MeshKit.Cylinder(0.012f, 0.002f, 0.85f, 4), Mat.Steel, new Color(0.8f, 0.85f, 0.92f), new Vector3(0f, 0.57f, 0f));
                    tip = 1f; edge = 0.6f;
                    break;
                case (ClassId.Rogue, 2):
                    for (int i = -1; i <= 1; i++)
                    {
                        var kn = MeshKit.Pivot(root, "Knife" + i, new Vector3(i * 0.05f, 0.05f, i * 0.02f), new Vector3(0f, 0f, -i * 22f));
                        Tinted(kn, "Hilt", MeshKit.Cylinder(0.014f, 0.012f, 0.1f, 6), Mat.Leather, new Color(0.2f, 0.15f, 0.12f), Vector3.zero);
                        Tinted(kn, "Blade", MeshKit.Cylinder(0.018f, 0.002f, 0.22f, 4), Mat.Steel, new Color(0.8f, 0.85f, 0.92f), new Vector3(0f, 0.16f, 0f));
                    }
                    tip = 0.4f; edge = 0.2f;
                    break;
                case (ClassId.Ranger, 1):
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (i / 6f - 0.5f) * 2f;
                        Tinted(root, "Limb" + i, MeshKit.Box(new Vector3(0.026f, 0.17f, 0.026f)), Mat.Wood, new Color(0.35f, 0.24f, 0.14f), new Vector3(0f, 0.45f + a * 0.45f, -0.1f + a * a * 0.1f), new Vector3(a * 18f, 0f, 0f));
                    }
                    Tinted(root, "String", MeshKit.Box(new Vector3(0.006f, 0.92f, 0.006f)), Mat.Leather, new Color(0.85f, 0.82f, 0.7f), new Vector3(0f, 0.45f, -0.1f));
                    tip = 0.95f; edge = 0.45f;
                    break;
                case (ClassId.Ranger, 2):
                    Tinted(root, "Stock", MeshKit.Box(new Vector3(0.05f, 0.62f, 0.06f)), Mat.Wood, new Color(0.3f, 0.2f, 0.14f), new Vector3(0f, 0.3f, 0f));
                    Tinted(root, "Prod", MeshKit.Box(new Vector3(0.5f, 0.04f, 0.05f)), Mat.Steel, WeaponIron, new Vector3(0f, 0.55f, 0f));
                    Tinted(root, "String", MeshKit.Box(new Vector3(0.46f, 0.006f, 0.006f)), Mat.Leather, new Color(0.85f, 0.82f, 0.7f), new Vector3(0f, 0.46f, 0f));
                    Tinted(root, "Bolt", MeshKit.Cylinder(0.01f, 0.003f, 0.4f, 4), Mat.Steel, WeaponIron, new Vector3(0f, 0.6f, 0.035f));
                    tip = 0.85f; edge = 0.5f;
                    break;
                case (ClassId.Flagellant, 1):
                    Tinted(root, "Handle", MeshKit.Cylinder(0.024f, 0.022f, 0.3f, 6), Mat.Leather, new Color(0.22f, 0.14f, 0.12f), new Vector3(0f, 0.05f, 0f));
                    for (int i = 0; i < 9; i++)
                    {
                        var lash = MeshKit.Pivot(root, "Lash" + i, new Vector3(0f, 0.2f, 0f), new Vector3((i % 3 - 1) * 14f, i * 40f, (i / 3 - 1) * 14f));
                        Tinted(lash, "Cord", MeshKit.Box(new Vector3(0.012f, 0.4f, 0.012f)), Mat.Leather, new Color(0.3f, 0.1f, 0.1f), new Vector3(0f, 0.2f, 0f));
                        Tinted(lash, "Barb", MeshKit.Cylinder(0.014f, 0.002f, 0.05f, 4), Mat.Steel, WeaponIron, new Vector3(0f, 0.42f, 0f));
                    }
                    tip = 0.65f; edge = 0.4f;
                    break;
                case (ClassId.Flagellant, 2):
                    Tinted(root, "Handle", MeshKit.Cylinder(0.026f, 0.022f, 0.28f, 6), Mat.Leather, new Color(0.22f, 0.14f, 0.12f), new Vector3(0f, 0.02f, 0f));
                    Chain(root, 6, new Vector3(0f, 0.2f, 0f), 0.07f, -0.09f);
                    Tinted(root, "Hook", MeshKit.Cylinder(0.034f, 0.002f, 0.24f, 5), Mat.Steel, new Color(0.55f, 0.2f, 0.2f), new Vector3(-0.07f, 0.68f, 0f), new Vector3(0f, 0f, 24f));
                    Tinted(root, "Barb", MeshKit.Cylinder(0.024f, 0.002f, 0.14f, 5), Mat.Steel, new Color(0.55f, 0.2f, 0.2f), new Vector3(-0.02f, 0.6f, 0f), new Vector3(0f, 0f, -55f));
                    tip = 0.75f; edge = 0.55f;
                    break;
                case (ClassId.PlagueDoctor, 1):
                    Tinted(root, "Cane", MeshKit.Cylinder(0.022f, 0.016f, 0.9f, 6), Mat.Wood, new Color(0.32f, 0.3f, 0.18f), new Vector3(0f, 0.2f, 0f));
                    Tinted(root, "Knob", MeshKit.Ball(0.065f, 8, 6), Mat.Wood, new Color(0.3f, 0.34f, 0.16f), new Vector3(0f, 0.68f, 0f));
                    Lit(root, "Rot", MeshKit.Ball(0.03f, 6, 4), glow, new Vector3(0.03f, 0.7f, 0.05f));
                    tip = 0.75f; edge = 0.6f;
                    break;
                case (ClassId.Gaoler, 1):
                    Tinted(root, "Handle", MeshKit.Cylinder(0.024f, 0.022f, 0.3f, 6), Mat.Leather, new Color(0.22f, 0.14f, 0.12f), new Vector3(0f, 0.05f, 0f));
                    Chain(root, 7, new Vector3(0f, 0.2f, 0f), 0.075f, 0.1f);
                    Tinted(root, "Ball", MeshKit.Ball(0.13f, 9, 7), Mat.Steel, new Color(0.3f, 0.31f, 0.35f), new Vector3(0.1f, 0.74f, 0f));
                    Spikes(root, new Vector3(0.1f, 0.74f, 0f), 0.12f, 6, 0.07f);
                    Lit(root, "Brand", MeshKit.Ball(0.025f, 6, 4), glow, new Vector3(0.1f, 0.74f, 0.13f));
                    tip = 0.85f; edge = 0.74f;
                    break;
                case (ClassId.Gaoler, 2):
                    Shaft(root, -0.2f, 0.5f, 0.02f, WeaponAsh);
                    Tinted(root, "Collar", MeshKit.Cylinder(0.035f, 0.03f, 0.05f, 7), Mat.Steel, WeaponIron, new Vector3(0f, 0.52f, 0f));
                    for (int i = 0; i < 3; i++)
                    {
                        var prong = MeshKit.Pivot(root, "Prong" + i, new Vector3(0f, 0.54f, 0f), new Vector3(0f, i * 120f, 30f));
                        Tinted(prong, "Tine", MeshKit.Cylinder(0.02f, 0.002f, 0.24f, 5), Mat.Steel, WeaponIron, new Vector3(0f, 0.12f, 0f));
                    }
                    Lit(root, "Glint", MeshKit.Ball(0.02f, 6, 4), glow, new Vector3(0f, 0.56f, 0f));
                    tip = 0.8f; edge = 0.55f;
                    break;
                default:
                    Tinted(root, "Neck", MeshKit.Cylinder(0.03f, 0.03f, 0.1f, 8), Mat.Steel, new Color(0.6f, 0.65f, 0.7f), new Vector3(0f, 0.26f, 0f));
                    Tinted(root, "Glass", MeshKit.Ball(0.1f, 10, 8), Mat.Steel, new Color(0.55f, 0.7f, 0.65f), new Vector3(0f, 0.16f, 0f));
                    Lit(root, "Bile", MeshKit.Ball(0.085f, 8, 6), glow, new Vector3(0f, 0.15f, 0f));
                    Tinted(root, "Cork", MeshKit.Cylinder(0.03f, 0.025f, 0.05f, 6), Mat.Wood, WeaponAsh, new Vector3(0f, 0.34f, 0f));
                    tip = 0.4f; edge = 0.15f;
                    break;
            }
            MeshKit.Pivot(root, "TipMark", new Vector3(0f, tip, 0f));
            MeshKit.Pivot(root, "EdgeMark", new Vector3(0f, edge, 0f));
            if (mark == WeaponMark.None) return;
            var c = Weapons.MarkColor(mark) * 1.6f;
            for (int i = 0; i < 3; i++)
                Lit(root, "MarkBand" + i, Ring(0.03f + 0.006f * i, 0.005f), c, new Vector3(0f, Mathf.Lerp(edge * 0.4f, edge, i / 2f), 0f), new Vector3(90f, 0f, 0f));
            Lit(root, "MarkSpark", MeshKit.Ball(0.016f, 6, 4), c, new Vector3(0f, tip, 0f));
        }

        public static Transform BuildWeaponProp(int id, Transform grip, WeaponMark mark = WeaponMark.None)
        {
            var prop = MeshKit.Pivot(grip, "Heirloom", Vector3.zero);
            BuildWeaponModel(prop, id, 0.8f, mark);
            foreach (var r in prop.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return prop;
        }

        public static ViewModel BuildWeaponViewModel(int id, Transform camera, Color teamColor, WeaponMark mark = WeaponMark.None)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);

            Transform Gauntlet(string name, Vector3 pos, Vector3 euler)
            {
                var hand = MeshKit.Pivot(root, name, pos, euler);
                MeshKit.Part(hand, "Gauntlet", MeshKit.Ball(0.068f, 8, 6), Mat.Steel, Vector3.zero, Vector3.zero, new Vector3(1f, 0.85f, 1.25f));
                MeshKit.Part(hand, "Bracer", MeshKit.Cylinder(0.072f, 0.082f, 0.32f, 8), Mat.Steel, new Vector3(0f, -0.06f, -0.14f), new Vector3(-100f, 0f, 0f));
                var sleeve = MeshKit.Part(hand, "Sleeve", MeshKit.Cylinder(0.09f, 0.1f, 0.3f, 8), Mat.Cloth, new Vector3(0f, -0.11f, -0.38f), new Vector3(-100f, 0f, 0f));
                ArtLibrary.Tint(sleeve.GetComponent<Renderer>(), teamColor * 0.8f);
                return hand;
            }

            int k = (id - Weapons.FirstId) % Weapons.PerClass;
            var cls = (ClassId)((id - Weapons.FirstId) / Weapons.PerClass);
            bool upright = (cls == ClassId.Mage && k == 2) || (cls == ClassId.Cleric && k == 2) || (cls == ClassId.PlagueDoctor && k == 2);
            bool levelled = (cls == ClassId.Ranger && k == 2) || (cls == ClassId.Mage && k == 1);
            var main = Gauntlet("WeaponHand", new Vector3(0.4f, -0.52f, 0.62f), new Vector3(-30f, -14f, 10f));
            var haft = MeshKit.Pivot(main, "Haft", new Vector3(0f, 0.02f, 0.02f), upright ? new Vector3(15f, 0f, -10f) : levelled ? new Vector3(74f, 0f, -6f) : new Vector3(42f, 0f, -22f));
            BuildWeaponModel(haft, id, cls == ClassId.Knight && k == 2 ? 0.78f : 1f, mark);
            Gauntlet("BraceHand", new Vector3(0.16f, -0.56f, 0.52f), new Vector3(-30f, 6f, -20f));
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new ViewModel { Root = root, SwordPivot = main, ShieldPivot = root.Find("BraceHand"), TipR = haft.Find("WeaponModel/TipMark"), EdgeR = haft.Find("WeaponModel/EdgeMark") };
        }
    }
}
