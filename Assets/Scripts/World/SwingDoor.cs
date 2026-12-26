using Deepbound.Art;
using Deepbound.Combat;
using UnityEngine;

namespace Deepbound.World
{
    public class SwingDoor : MonoBehaviour
    {
        public enum Style : byte { Crypt, Bound, Royal, Infernal }

        private Transform left, right;
        private Vector3 closedL, closedR, inward;
        private float open, want, nextCheck, lastNear = -10f;
        private bool wasOpen;
        private const float Reach = 3.8f;

        public const float Clearance = 0.01f, Standoff = 0.14f;
        private const float Post = 0.18f, Head = 0.28f, Sill = 0.05f, Face = 0.045f, Thick = 0.09f;

        private struct Palette
        {
            public Color Wood, Iron, Trim, Accent;
            public string IronMat, TrimMat;
        }

        public static Style For(ThemeKit kit) => kit switch
        {
            ThemeKit.Drowned => Style.Bound,
            ThemeKit.Throne => Style.Royal,
            ThemeKit.Cathedral => Style.Infernal,
            _ => Style.Crypt,
        };

        private static Palette Colours(Style style) => style switch
        {
            Style.Bound => new Palette { Wood = new Color(0.5f, 0.47f, 0.4f), Iron = new Color(0.3f, 0.38f, 0.35f), Trim = new Color(0.4f, 0.38f, 0.33f), Accent = new Color(0.55f, 0.34f, 0.2f), IronMat = Mat.Steel, TrimMat = Mat.Wood },
            Style.Royal => new Palette { Wood = new Color(0.46f, 0.24f, 0.17f), Iron = PropKit.Brass * 0.85f, Trim = new Color(0.36f, 0.19f, 0.14f), Accent = PropKit.Brass, IronMat = Mat.Gold, TrimMat = Mat.Wood },
            Style.Infernal => new Palette { Wood = new Color(0.2f, 0.15f, 0.13f), Iron = new Color(0.2f, 0.18f, 0.18f), Trim = new Color(0.16f, 0.14f, 0.14f), Accent = new Color(1f, 0.38f, 0.16f), IronMat = Mat.Steel, TrimMat = Mat.Steel },
            _ => new Palette { Wood = PropKit.DarkOak * 1.2f, Iron = PropKit.DarkIron * 1.35f, Trim = PropKit.DarkOak * 0.95f, Accent = new Color(0.82f, 0.78f, 0.68f), IronMat = Mat.Steel, TrimMat = Mat.Wood },
        };

        public static void Build(Transform parent, Vector3 center, Vector3 tangent, Vector3 inward, float opening, float height, Style style, MeshKit.Batcher frames = null)
        {
            var root = new GameObject("Door").transform;
            root.SetParent(parent, false);
            root.position = center;
            var d = root.gameObject.AddComponent<SwingDoor>();
            d.inward = inward;
            d.closedL = tangent;
            d.closedR = -tangent;
            var pal = Colours(style);
            float hinge = opening / 2f - Post;
            float leafW = hinge - Clearance / 2f, leafH = height - Head - Sill - Clearance;
            d.left = Leaf(root, center - tangent * hinge + inward * Face, tangent, inward, leafW, leafH, true, style, pal);
            d.right = Leaf(root, center + tangent * hinge + inward * Face, -tangent, inward, leafW, leafH, false, style, pal);
            Frame(root, center, inward, opening, height, style, pal, frames);
        }

        private static void Frame(Transform root, Vector3 center, Vector3 inward, float opening, float height, Style style, Palette pal, MeshKit.Batcher frames)
        {
            const float back = 0.3f;
            float depth = back + Face, z = (Face - back) / 2f, inner = opening / 2f - Post;
            var frame = new GameObject("Frame").transform;
            frame.SetParent(root, true);
            frame.SetPositionAndRotation(center, Quaternion.LookRotation(inward));
            float headY = height - Head / 2f;
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * (opening / 2f - Post / 2f);
                PropKit.Block(frame, "Post", new Vector3(Post, height - Sill - Head, depth), pal.TrimMat, PropKit.Grain(pal.Trim, 0), new Vector3(x, Sill + (height - Sill - Head) / 2f, z), default, 0.03f);
                foreach (float y in new[] { 0.55f, 0.05f + (height - Head) * 0.5f, height - Head - 0.5f })
                    PropKit.Put(frame, "Pintle", MeshKit.Cylinder(0.026f, 0.026f, 0.05f, 6), Mat.Steel, PropKit.DarkIron, new Vector3(s * inner + s * 0.02f, y - 0.11f, Face - 0.005f));
            }
            PropKit.Block(frame, "Head", new Vector3(opening, Head, depth), pal.TrimMat, PropKit.Grain(pal.Trim, 0), new Vector3(0f, headY, z), default, 0.03f);
            PropKit.Block(frame, "Sill", new Vector3(opening - 0.02f, Sill, depth + 0.08f), Mat.StoneWall, new Color(0.62f, 0.6f, 0.57f), new Vector3(0f, Sill / 2f, z + 0.04f), default, 0.02f);
            switch (style)
            {
                case Style.Crypt:
                    foreach (float s in new[] { -1f, 1f })
                    {
                        float x = s * (opening / 2f - Post / 2f);
                        PropKit.Block(frame, "Plinth", new Vector3(Post + 0.03f, 0.42f, depth + 0.03f), Mat.StoneWall, new Color(0.6f, 0.58f, 0.55f), new Vector3(x + s * 0.015f, Sill + 0.21f, z - 0.015f), default, 0.025f);
                        PropKit.Put(frame, "Peg", PropKit.Stud(0.022f, 0.018f), Mat.Wood, pal.Trim * 0.8f, new Vector3(x, headY, Face), new Vector3(90f, 0f, 0f));
                    }
                    PropKit.Moulding(frame, "Drip", new Vector3(0f, height - 0.06f, Face), Quaternion.identity, opening, 0.05f, 0.06f, Mat.Wood, pal.Trim * 0.8f);
                    PropKit.Block(frame, "Boss", new Vector3(0.36f, Head - 0.04f, 0.05f), Mat.StoneWall, new Color(0.58f, 0.56f, 0.53f), new Vector3(0f, headY, Face + 0.02f), default, 0.012f);
                    PropKit.Skull(frame, "Skull", new Vector3(0f, headY + 0.01f, Face + 0.1f), new Vector3(8f, 0f, 0f), 0.1f, pal.Accent);
                    break;
                case Style.Bound:
                    foreach (float s in new[] { -1f, 1f })
                    {
                        float x = s * (opening / 2f - Post / 2f);
                        float ax = x + s * Post * 0.2f;
                        PropKit.Strap(frame, "Angle", new Vector3(ax, Sill, Face + 0.004f), new Vector3(ax, height - Head, Face + 0.004f), Vector3.forward, Post * 0.5f, 0.012f, pal.Iron, 0, pal.IronMat);
                        for (int k = 0; k < 7; k++)
                            PropKit.Put(frame, "Bolt", PropKit.Stud(0.02f, 0.016f), pal.IronMat, pal.Iron * 1.25f, new Vector3(ax, 0.3f + k * (height - Head - 0.6f) / 6f, Face + 0.01f), new Vector3(90f, 0f, 0f));
                    }
                    PropKit.Strap(frame, "HeadPlate", new Vector3(-opening / 2f + 0.04f, headY, Face + 0.004f), new Vector3(opening / 2f - 0.04f, headY, Face + 0.004f), Vector3.forward, Head * 0.7f, 0.014f, pal.Iron, 0, pal.IronMat);
                    var bolt = PropKit.Stud(0.03f, 0.022f, 0.45f);
                    for (int i = 0; i < 9; i++)
                        PropKit.Put(frame, "Bolt", bolt, pal.IronMat, pal.Iron * 1.25f, new Vector3(Mathf.Lerp(-opening / 2f + 0.15f, opening / 2f - 0.15f, i / 8f), headY, Face + 0.018f), new Vector3(90f, 0f, 0f));
                    PropKit.Block(frame, "SillPlate", new Vector3(opening - 0.04f, 0.012f, 0.12f), pal.IronMat, pal.Iron, new Vector3(0f, Sill + 0.006f, Face - 0.06f), default, 0.004f);
                    break;
                case Style.Royal:
                    foreach (float s in new[] { -1f, 1f })
                    {
                        float x = s * (opening / 2f - Post / 2f);
                        PropKit.Block(frame, "Plinth", new Vector3(Post + 0.04f, 0.3f, depth + 0.04f), Mat.Gold, pal.Accent * 0.8f, new Vector3(x + s * 0.02f, Sill + 0.15f, z - 0.02f), default, 0.02f);
                        PropKit.Block(frame, "Capital", new Vector3(Post + 0.05f, 0.08f, depth + 0.05f), Mat.Gold, pal.Accent * 0.8f, new Vector3(x + s * 0.025f, height - Head - 0.04f, z - 0.025f), default, 0.015f);
                        PropKit.Strap(frame, "Fillet", new Vector3(x + s * 0.045f, Sill + 0.3f, Face + 0.003f), new Vector3(x + s * 0.045f, height - Head - 0.08f, Face + 0.003f), Vector3.forward, 0.035f, 0.008f, pal.Accent * 0.8f, 0, Mat.Gold);
                    }
                    PropKit.Strap(frame, "Frieze", new Vector3(-opening / 2f + 0.2f, headY, Face + 0.003f), new Vector3(opening / 2f - 0.2f, headY, Face + 0.003f), Vector3.forward, 0.05f, 0.008f, pal.Accent * 0.8f, 0, Mat.Gold);
                    PropKit.Put(frame, "Crest", PropKit.Extrude("doorCrest", new[]
                    {
                        new Vector2(-0.3f, -0.12f), new Vector2(0.3f, -0.12f), new Vector2(0.26f, 0.02f), new Vector2(0.12f, 0.1f), new Vector2(0f, 0.13f), new Vector2(-0.12f, 0.1f), new Vector2(-0.26f, 0.02f),
                    }, 0.03f), Mat.Gold, pal.Accent, new Vector3(0f, headY, Face + 0.015f), new Vector3(0f, 90f, 0f));
                    PropKit.Glow(frame, "CrestGem", ItemKit.Gem(0.045f, 0.03f, 6), new Color(0.8f, 0.1f, 0.14f) * 0.7f, new Vector3(0f, headY + 0.01f, Face + 0.035f), new Vector3(90f, 0f, 0f));
                    break;
                case Style.Infernal:
                    foreach (float s in new[] { -1f, 1f })
                    {
                        float x = s * (opening / 2f - Post / 2f);
                        float ax = x + s * Post * 0.25f;
                        PropKit.Strap(frame, "Angle", new Vector3(ax, Sill, Face + 0.004f), new Vector3(ax, height - Head, Face + 0.004f), Vector3.forward, Post * 0.45f, 0.012f, pal.Iron * 1.25f, 0, pal.IronMat);
                        for (int k = 0; k < 6; k++)
                            PropKit.Put(frame, "Spike", PropKit.Stud(0.018f, 0.07f, 0.05f), pal.IronMat, pal.Iron * 1.25f, new Vector3(ax, 0.5f + k * (height - Head - 0.9f) / 5f, Face + 0.01f), new Vector3(90f, 0f, 0f));
                    }
                    var fang = PropKit.Stud(0.024f, 0.1f, 0.05f);
                    for (int i = 0; i < 11; i++)
                        PropKit.Put(frame, "Fang", fang, pal.IronMat, pal.Iron * 1.25f, new Vector3(Mathf.Lerp(-opening / 2f + 0.12f, opening / 2f - 0.12f, i / 10f), headY - 0.04f, Face + 0.005f), new Vector3(115f, 0f, 0f));
                    PropKit.Glow(frame, "Brand", PropKit.Extrude("doorBrand", new[]
                    {
                        new Vector2(0f, 0.11f), new Vector2(0.06f, 0f), new Vector2(0f, -0.11f), new Vector2(-0.06f, 0f),
                    }, 0.012f), pal.Accent * 0.8f, new Vector3(0f, headY, Face + 0.006f), new Vector3(0f, 90f, 0f));
                    break;
            }
            PropKit.Unify(frame);
            if (frames != null) PropKit.Bake(frame, frames);
            MeshKit.MergeParts(frame);
        }

        private static Transform Leaf(Transform root, Vector3 hinge, Vector3 across, Vector3 inward, float leafW, float h, bool left, Style style, Palette pal)
        {
            var pivot = new GameObject(left ? "LeafL" : "LeafR").transform;
            pivot.SetParent(root, true);
            pivot.position = hinge;
            pivot.rotation = Quaternion.LookRotation(across);
            float room = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, across), inward));
            var front = new Vector3(room, 0f, 0f);
            float fx = 0f, bx = -room * Thick, mid = -room * Thick / 2f, y0 = Sill + Clearance / 2f, cy = y0 + h / 2f;
            int seed = left ? 2 : 9;
            PropKit.Put(pivot, "Core", MeshKit.Box(new Vector3(Thick * 0.6f, h - 0.02f, leafW - 0.04f)), Mat.Dark, PropKit.Soot, new Vector3(mid, cy, leafW / 2f));
            int planks = style == Style.Royal ? 0 : Mathf.Clamp(Mathf.RoundToInt(leafW / 0.42f), 3, 6);
            const float gap = 0.014f;
            if (planks > 0)
                PropKit.Planks(pivot, "Plank", new Vector3(mid, cy, leafW / 2f), new Vector2(leafW, h), Thick, planks, true, Quaternion.Euler(0f, 90f, 0f), pal.Wood, seed, gap);
            float pw = (leafW - gap * (planks - 1)) / Mathf.Max(1, planks);
            var hingeYs = new[] { y0 + 0.5f, y0 + h * 0.5f, y0 + h - 0.5f };
            var stud = PropKit.Stud(0.017f, 0.014f);
            switch (style)
            {
                case Style.Crypt:
                    foreach (float y in hingeYs) Hinge(pivot, y, fx, room, leafW * 0.78f, 0.12f, pal, false);
                    foreach (float y in new[] { y0 + 0.16f, y0 + h * 0.28f, y0 + h * 0.72f, y0 + h - 0.16f })
                        for (int i = 0; i < planks; i++)
                            PropKit.Put(pivot, "Stud", stud, pal.IronMat, pal.Iron * 1.25f, new Vector3(fx, y, pw / 2f + i * (pw + gap)), new Vector3(0f, 0f, -room * 90f));
                    Battens(pivot, bx, room, leafW, y0, h, pal, true);
                    break;
                case Style.Bound:
                    foreach (float y in new[] { y0 + 0.35f, y0 + h * 0.36f, y0 + h * 0.64f, y0 + h - 0.35f })
                        foreach (float face in new[] { fx, bx })
                        {
                            float n = face == fx ? room : -room;
                            PropKit.Strap(pivot, "Band", new Vector3(face + n * 0.007f, y, 0.02f), new Vector3(face + n * 0.007f, y, leafW - 0.02f), new Vector3(n, 0f, 0f), 0.15f, 0.014f, pal.Iron, 0, pal.IronMat);
                            for (int i = 0; i < 7; i++)
                                PropKit.Put(pivot, "Bolt", stud, pal.IronMat, pal.Iron * 1.25f, new Vector3(face + n * 0.014f, y, Mathf.Lerp(0.1f, leafW - 0.1f, i / 6f)), new Vector3(0f, 0f, -n * 90f));
                        }
                    foreach (float y in new[] { y0 + 0.35f, y0 + h * 0.36f, y0 + h * 0.64f, y0 + h - 0.35f })
                        PropKit.Put(pivot, "Knuckle", MeshKit.Cylinder(0.034f, 0.034f, 0.2f, 8), pal.IronMat, pal.Iron, new Vector3(0f, y - 0.1f, 0f));
                    PropKit.Strap(pivot, "Kick", new Vector3(fx + room * 0.006f, y0 + 0.02f, leafW / 2f), new Vector3(fx + room * 0.006f, y0 + 0.2f, leafW / 2f), front, leafW - 0.06f, 0.012f, pal.Iron, 0, pal.IronMat);
                    PropKit.Put(pivot, "Rust", PropKit.Puddle(0.5f, seed, 0.001f, 12), Mat.Steel, pal.Accent * 0.8f, new Vector3(fx + room * 0.001f, y0 + h * 0.36f - 0.17f, leafW * 0.42f), new Vector3(0f, 0f, -room * 90f), new Vector3(0.18f, 1f, 0.5f));
                    if (left) Grille(pivot, fx, room, leafW, y0 + h * 0.76f, pal);
                    break;
                case Style.Royal:
                    Panels(pivot, fx, bx, mid, room, leafW, y0, h, pal, seed);
                    foreach (float y in new[] { y0 + 0.26f * 0.7f, y0 + h - 0.13f }) Hinge(pivot, y, fx, room, leafW * 0.42f, 0.1f, pal, false);
                    break;
                case Style.Infernal:
                    for (int i = 0; i < planks - 1; i++)
                        PropKit.Glow(pivot, "Seam", MeshKit.Box(new Vector3(Thick * 0.72f, h - 0.3f, gap * 0.8f)), pal.Accent * 0.65f, new Vector3(mid, cy + (i % 2 - 0.5f) * 0.2f, (i + 1) * (pw + gap) - gap / 2f));
                    foreach (float y in hingeYs) Hinge(pivot, y, fx, room, leafW * 0.7f, 0.1f, pal, true);
                    var spike = PropKit.Stud(0.016f, 0.055f, 0.06f);
                    for (int k = 0; k < 2; k++)
                    {
                        var a = new Vector3(fx, y0 + (k == 0 ? 0.75f : h - 0.75f), 0.25f);
                        var b = new Vector3(fx, y0 + (k == 0 ? h - 0.75f : 0.75f), leafW - 0.2f);
                        PropKit.Strap(pivot, "Cross", a, b, front, 0.085f, 0.012f, pal.Iron * 1.25f, 0, pal.IronMat);
                        for (int i = 1; i < 8; i++)
                            PropKit.Put(pivot, "Spike", spike, pal.IronMat, pal.Iron * 1.25f, Vector3.Lerp(a, b, i / 8f) + front * 0.012f, new Vector3(0f, 0f, -room * 90f));
                    }
                    Battens(pivot, bx, room, leafW, y0, h, pal, false);
                    break;
            }
            float handleY = y0 + h * 0.47f, edge = leafW - 0.24f;
            if (left || style == Style.Bound)
                Knocker(pivot, new Vector3(fx, handleY, edge), room, style == Style.Royal ? 0.12f : 0.1f, style, pal);
            else
                PropKit.LockPlate(pivot, "Lock", new Vector3(fx + room * 0.007f, handleY - 0.05f, edge + 0.1f), front, Vector3.up, 0.13f, style == Style.Royal ? pal.Accent : pal.Iron * 1.25f, style == Style.Royal ? Mat.Gold : pal.IronMat, style == Style.Royal ? Mat.Gold : pal.IronMat);
            if (!left) PropKit.Strap(pivot, "Astragal", new Vector3(fx + room * 0.011f, y0 + 0.02f, leafW - 0.025f), new Vector3(fx + room * 0.011f, y0 + h - 0.02f, leafW - 0.025f), front, 0.05f, 0.022f, style == Style.Royal ? pal.Trim : pal.Wood, 0, Mat.Wood);
            PropKit.Unify(pivot);
            MeshKit.MergeParts(pivot);
            return pivot;
        }

        private static void Hinge(Transform p, float y, float x, float room, float length, float width, Palette pal, bool thorn)
        {
            var n = new Vector3(room, 0f, 0f);
            float face = x + room * 0.007f;
            PropKit.Strap(p, "Strap", new Vector3(face, y, 0.03f), new Vector3(face, y, length), n, width, 0.014f, pal.Iron, 0, pal.IronMat);
            var stud = PropKit.Stud(width * 0.15f, width * 0.12f);
            for (int i = 0; i < 4; i++)
                PropKit.Put(p, "Nail", stud, pal.IronMat, pal.Iron * 1.25f, new Vector3(face + room * 0.007f, y, Mathf.Lerp(0.14f, length - 0.1f, i / 3f)), new Vector3(0f, 0f, -room * 90f));
            var look = Quaternion.LookRotation(n, Vector3.up);
            if (Vector3.Dot(look * Vector3.right, Vector3.forward) < 0f) look = Quaternion.LookRotation(n, Vector3.down);
            float curl = width * (thorn ? 0.42f : 0.6f);
            foreach (bool m in new[] { false, true })
            {
                var mesh = PropKit.Scroll(width * 0.25f, curl, thorn ? 0.7f : 1.15f, width * 0.42f, 0.012f, m);
                var side = (look * (m ? Vector3.down : Vector3.up)) * width * 0.22f;
                PropKit.Put(p, "Scroll", mesh, pal.IronMat, pal.Iron, new Vector3(x, y, length - 0.02f) + side, look.eulerAngles);
            }
            PropKit.Put(p, "Knuckle", MeshKit.Cylinder(0.032f, 0.032f, width * 1.4f, 8), pal.IronMat, pal.Iron, new Vector3(0f, y - width * 0.7f, 0f));
        }

        private static void Battens(Transform p, float bx, float room, float leafW, float y0, float h, Palette pal, bool brace)
        {
            var back = new Vector3(-room, 0f, 0f);
            float bz = bx - room * 0.025f;
            var ys = new[] { y0 + 0.5f, y0 + h * 0.5f, y0 + h - 0.5f };
            foreach (float y in ys)
                PropKit.Block(p, "Ledge", new Vector3(0.05f, 0.2f, leafW - 0.16f), Mat.Wood, PropKit.Grain(pal.Wood, 1), new Vector3(bz, y, leafW / 2f), default, 0.012f);
            if (brace)
                for (int k = 0; k < 2; k++)
                {
                    var a = new Vector3(bz, ys[k] + 0.1f, 0.2f);
                    var b = new Vector3(bz, ys[k + 1] - 0.1f, leafW - 0.2f);
                    var d = b - a;
                    PropKit.Block(p, "Brace", new Vector3(0.045f, d.magnitude, 0.16f), Mat.Wood, PropKit.Grain(pal.Wood, 0), (a + b) / 2f, new Vector3(Mathf.Atan2(d.z, d.y) * Mathf.Rad2Deg, 0f, 0f), 0.01f);
                }
            var clinch = PropKit.Stud(0.014f, 0.01f);
            foreach (float y in ys)
                for (int i = 0; i < 4; i++)
                    PropKit.Put(p, "Clinch", clinch, pal.IronMat, pal.Iron, new Vector3(bz - room * 0.025f, y, Mathf.Lerp(0.2f, leafW - 0.2f, i / 3f)), new Vector3(0f, 0f, room * 90f));
        }

        private static void Panels(Transform p, float fx, float bx, float mid, float room, float leafW, float y0, float h, Palette pal, int seed)
        {
            const float stile = 0.26f, rail = 0.26f;
            float frameT = Thick;
            foreach (float z in new[] { stile / 2f, leafW - stile / 2f })
                PropKit.Block(p, "Stile", new Vector3(frameT, h, stile), Mat.Wood, PropKit.Grain(pal.Wood, 0), new Vector3(mid, y0 + h / 2f, z), default, 0.012f);
            var rails = new[] { y0 + rail * 0.7f, y0 + h * 0.4f, y0 + h - rail / 2f };
            foreach (float y in rails)
                PropKit.Block(p, "Rail", new Vector3(frameT, rail * (y == rails[0] ? 1.4f : 1f), leafW - stile * 2f), Mat.Wood, PropKit.Grain(pal.Wood, 1), new Vector3(mid, y, leafW / 2f), default, 0.012f);
            float pz = leafW - stile * 2f;
            var bays = new[] { (rails[0] + rail * 0.7f, rails[1] - rail / 2f), (rails[1] + rail / 2f, rails[2] - rail / 2f) };
            foreach (var (lo, hi) in bays)
            {
                float ph = hi - lo, py = (lo + hi) / 2f;
                PropKit.Block(p, "Panel", new Vector3(frameT * 0.55f, ph, pz), Mat.Wood, PropKit.Grain(pal.Wood, 0), new Vector3(mid, py, leafW / 2f), default, 0.01f);
                foreach (float face in new[] { fx, bx })
                {
                    float n = face == fx ? room : -room;
                    PropKit.Block(p, "Field", new Vector3(0.03f, ph - 0.22f, pz - 0.22f), Mat.Wood, PropKit.Grain(pal.Wood, 1), new Vector3(face - n * 0.02f, py, leafW / 2f), default, 0.014f);
                }
                foreach (float a in new[] { -1f, 1f })
                {
                    PropKit.Strap(p, "Bead", new Vector3(fx - room * 0.018f, py + a * (ph / 2f - 0.02f), stile + 0.02f), new Vector3(fx - room * 0.018f, py + a * (ph / 2f - 0.02f), leafW - stile - 0.02f), new Vector3(room, 0f, 0f), 0.025f, 0.012f, pal.Accent, 0, Mat.Gold);
                    PropKit.Strap(p, "Bead", new Vector3(fx - room * 0.018f, lo + 0.02f, leafW / 2f + a * (pz / 2f - 0.02f)), new Vector3(fx - room * 0.018f, hi - 0.02f, leafW / 2f + a * (pz / 2f - 0.02f)), new Vector3(room, 0f, 0f), 0.025f, 0.012f, pal.Accent, 0, Mat.Gold);
                }
            }
            var boss = PropKit.Stud(0.035f, 0.025f, 0.5f);
            foreach (float y in rails)
                foreach (float z in new[] { stile / 2f, leafW / 2f, leafW - stile / 2f })
                    PropKit.Put(p, "Boss", boss, Mat.Gold, pal.Accent, new Vector3(fx, y, z), new Vector3(0f, 0f, -room * 90f));
        }

        private static void Grille(Transform p, float fx, float room, float leafW, float y, Palette pal)
        {
            var n = new Vector3(room, 0f, 0f);
            float z = leafW * 0.5f, w = 0.42f, hh = 0.3f;
            PropKit.Put(p, "Hatch", MeshKit.Box(new Vector3(0.012f, hh, w)), Mat.Dark, PropKit.Soot, new Vector3(fx + room * 0.004f, y, z));
            foreach (float s in new[] { -1f, 1f })
            {
                PropKit.Strap(p, "HatchFrame", new Vector3(fx + room * 0.01f, y + s * hh / 2f, z - w / 2f - 0.03f), new Vector3(fx + room * 0.01f, y + s * hh / 2f, z + w / 2f + 0.03f), n, 0.05f, 0.02f, pal.Iron, 0, pal.IronMat);
                PropKit.Strap(p, "HatchFrame", new Vector3(fx + room * 0.01f, y - hh / 2f, z + s * w / 2f), new Vector3(fx + room * 0.01f, y + hh / 2f, z + s * w / 2f), n, 0.05f, 0.02f, pal.Iron, 0, pal.IronMat);
            }
            for (int i = 0; i < 3; i++)
                PropKit.Bar(p, "HatchBar", new Vector3(fx + room * 0.012f, y - hh / 2f, z + (i - 1) * w * 0.28f), new Vector3(fx + room * 0.012f, y + hh / 2f, z + (i - 1) * w * 0.28f), 0.022f, pal.IronMat, pal.Iron * 1.25f);
        }

        private static void Knocker(Transform p, Vector3 at, float room, float radius, Style style, Palette pal)
        {
            var n = new Vector3(room, 0f, 0f);
            var down = Vector3.down;
            string mat = style == Style.Royal ? Mat.Gold : pal.IronMat;
            var tint = style == Style.Royal ? pal.Accent : pal.Iron * 1.25f;
            var rot = Quaternion.LookRotation(n, Vector3.up);
            PropKit.Put(p, "Rose", MeshKit.Lathe("doorRose", new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.86f, 0.22f), new Vector2(0.42f, 0.42f), new Vector2(0.26f, 0.7f), new Vector2(0f, 0.74f) }, 10, false),
                mat, tint, at, Quaternion.FromToRotation(Vector3.up, n).eulerAngles, Vector3.one * radius * 0.6f);
            PropKit.Put(p, "Knocker", ItemKit.Torus(radius, radius * 0.12f, 16, 5), mat, tint, at + n * radius * 0.3f + down * radius * 0.95f, Quaternion.LookRotation(down, n).eulerAngles);
            PropKit.Put(p, "Staple", ItemKit.Torus(radius * 0.2f, radius * 0.07f, 8, 4), mat, tint * 0.9f, at + n * radius * 0.32f, Quaternion.LookRotation(down, Vector3.Cross(n, down)).eulerAngles);
            PropKit.Put(p, "Strike", PropKit.Stud(radius * 0.22f, radius * 0.16f, 0.5f), mat, tint * 1.1f, at + down * radius * 1.95f, (rot * Quaternion.Euler(90f, 0f, 0f)).eulerAngles);
            if (style != Style.Infernal) return;
            foreach (bool m in new[] { false, true })
            {
                var horn = PropKit.Scroll(radius * 0.4f, radius * 0.45f, 0.75f, radius * 0.2f, radius * 0.16f, m);
                var look = Quaternion.LookRotation(n, Vector3.up);
                var side = look * Vector3.right * (m ? -1f : 1f);
                PropKit.Put(p, "Horn", horn, mat, tint * 1.1f, at + n * 0.004f + side * radius * 0.35f + Vector3.up * radius * 0.2f, (look * Quaternion.Euler(0f, 0f, m ? 180f + 40f : -40f)).eulerAngles);
            }
        }

        private bool AnyoneNear()
        {
            var at = transform.position;
            foreach (var h in Health.All)
            {
                if (h == null || !h.IsAlive || (h.Team != Team.Players && h.Team != Team.Enemies)) continue;
                var d = h.transform.position - at; d.y = 0f;
                if (d.sqrMagnitude < Reach * Reach) return true;
            }
            return false;
        }

        private void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.15f;
                if (AnyoneNear()) lastNear = Time.time;
                want = Time.time - lastNear < 3f ? 1f : 0f;
            }

            open = Mathf.MoveTowards(open, want, Time.deltaTime * (want > open ? 3.2f : 0.9f));
            bool isOpen = open > 0.5f;
            if (isOpen != wasOpen)
            {
                wasOpen = isOpen;
                var cam = ViewCamera.Current;
                if (cam != null && (cam.transform.position - transform.position).sqrMagnitude < 20f * 20f)
                    Sfx.Play(isOpen ? Sound.Creak : Sound.Step, transform.position + Vector3.up * 1.5f, isOpen ? 0.35f : 0.5f, isOpen ? Random.Range(0.85f, 1.1f) : 0.55f);
            }
            float k = open * open * (3f - 2f * open);

            left.rotation = Quaternion.LookRotation(Vector3.Slerp(closedL, Quaternion.AngleAxis(Vector3.SignedAngle(closedL, inward, Vector3.up) * 1.05f, Vector3.up) * closedL, k));
            right.rotation = Quaternion.LookRotation(Vector3.Slerp(closedR, Quaternion.AngleAxis(Vector3.SignedAngle(closedR, inward, Vector3.up) * 1.05f, Vector3.up) * closedR, k));
        }
    }
}
