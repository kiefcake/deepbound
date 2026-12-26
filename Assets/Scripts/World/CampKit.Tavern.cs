using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class CampKit
    {
        private const float BarTop = 1.15f, BarFace = 0.3f, ShelfDepth = -1.37f, ShelfLip = -1.245f;
        // One tint for every bottle: a second colour is a second renderer.
        private static readonly Color BottleGreen = new Color(0.2f, 0.34f, 0.2f);

        // bar is the foot of the counter: +x faces the buyer, +z runs to the buyer's right. Shelf heights are the board tops.
        public static void TavernBar(MeshKit.Batcher d, Vector3 bar, float lowShelf, float highShelf, Color panel, Color timber)
        {
            var goods = IntoDecor(d);
            Sink put = (mesh, material, tint, at, rotation) => goods(mesh, material, tint, bar + at, rotation);
            BarFront(put, panel, timber);
            BarTopGoods(put, timber);
            KegRack(put, timber);
            foreach (float y in new[] { lowShelf, highShelf }) ShelfFrame(put, y, timber);

            // Marta's head hides the low shelf round 0, and the bishop's mitre is kept on the high one from 0.05 to 0.75.
            foreach (float z in new[] { -2.72f, -2.36f }) SmallCask(put, new Vector3(ShelfDepth, lowShelf, z), 0.12f, 0.23f, false);
            for (int i = 0; i < 3; i++) StoneJug(put, new Vector3(ShelfDepth, lowShelf, -1.92f + i * 0.24f), i == 1 ? 0.86f : 1f, 60f - i * 50f, false);
            for (int i = 0; i < 4; i++) Bottle(put, new Vector3(ShelfDepth + (i % 2) * 0.03f, lowShelf, -1.02f + i * 0.14f), i % 3 == 0 ? 1f : 0.88f, i * 40f, false);
            for (int i = 0; i < 4; i++) Tankard(put, new Vector3(ShelfDepth + (i % 2) * 0.03f, lowShelf, 0.42f + i * 0.17f), 70f + i * 25f, false);
            StoneJug(put, new Vector3(ShelfDepth, lowShelf, 1.26f), 1f, 20f, false);

            for (int i = 0; i < 3; i++) Bottle(put, new Vector3(ShelfDepth + (i % 2) * 0.03f, highShelf, -2.86f + i * 0.15f), i == 1 ? 1f : 0.88f, i * 50f, false);
            StoneJug(put, new Vector3(ShelfDepth, highShelf, -2.24f), 1f, -30f, false);
            SmallCask(put, new Vector3(ShelfDepth, highShelf, -1.78f), 0.13f, 0.23f, false);
            for (int i = 0; i < 4; i++) Tankard(put, new Vector3(ShelfDepth + (i % 2) * 0.03f, highShelf, -1.36f + i * 0.17f), 110f - i * 30f, false);
            foreach (float z in new[] { -0.46f, -0.31f }) Bottle(put, new Vector3(ShelfDepth, highShelf, z), z < -0.4f ? 1f : 0.88f, z * 200f, false);
            StoneJug(put, new Vector3(ShelfDepth, highShelf, 0.95f), 0.86f, 45f, false);
            foreach (float z in new[] { 1.18f, 1.33f }) Bottle(put, new Vector3(ShelfDepth, highShelf, z), z < 1.2f ? 0.88f : 1f, z * 90f, false);
        }

        private static void BarFront(Sink put, Color panel, Color timber)
        {
            var straight = Quaternion.identity;
            put(PropKit.Bevel(new Vector3(0.06f, 0.14f, 3.46f), 0.016f), Mat.Wood, timber, new Vector3(BarFace + 0.02f, 0.07f, 0f), straight);
            put(PropKit.Bevel(new Vector3(0.06f, 0.1f, 3.46f), 0.016f), Mat.Wood, timber, new Vector3(BarFace + 0.02f, 1.04f, 0f), straight);
            put(PropKit.Bevel(new Vector3(0.05f, 0.09f, 3.56f), 0.02f), Mat.Wood, timber, new Vector3(BarFace + 0.13f, BarTop - 0.035f, 0f), straight);
            const int bays = 5;
            const float bay = 3.32f / bays;
            for (int i = 0; i <= bays; i++)
            {
                float z = -1.66f + i * bay;
                put(PropKit.Bevel(new Vector3(0.05f, 0.86f, 0.1f), 0.012f), Mat.Wood, timber, new Vector3(BarFace + 0.015f, 0.565f, z), straight);
                put(PropKit.Extrude("tavernCorbel", new[] { new Vector2(0f, 0f), new Vector2(0.1f, 0f), new Vector2(0.1f, -0.035f), new Vector2(0.045f, -0.08f), new Vector2(0.02f, -0.17f), new Vector2(0f, -0.17f) }, 0.07f), Mat.Wood, timber,
                    new Vector3(BarFace + 0.02f, 1.09f, z), Quaternion.Euler(0f, 90f, 0f));
                if (i == bays) break;
                float mid = z + bay * 0.5f;
                put(PropKit.Bevel(new Vector3(0.024f, 0.72f, bay - 0.2f), 0.007f), Mat.Wood, panel, new Vector3(BarFace + 0.006f, 0.565f, mid), straight);
                put(PropKit.Bevel(new Vector3(0.03f, 0.54f, bay - 0.34f), 0.009f), Mat.Wood, panel, new Vector3(BarFace + 0.018f, 0.565f, mid), straight);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                put(PropKit.Bevel(new Vector3(0.6f, 0.14f, 0.05f), 0.014f), Mat.Wood, timber, new Vector3(0f, 0.07f, s * 1.71f), straight);
                put(PropKit.Bevel(new Vector3(0.6f, 0.1f, 0.05f), 0.014f), Mat.Wood, timber, new Vector3(0f, 1.04f, s * 1.71f), straight);
                foreach (float x in new[] { -0.25f, 0.27f })
                    put(PropKit.Bevel(new Vector3(0.1f, 0.86f, 0.04f), 0.012f), Mat.Wood, timber, new Vector3(x, 0.565f, s * 1.705f), straight);
            }
            put(MeshKit.Lathe("tavernFootRail", new[] { new Vector2(0f, -1.6f), new Vector2(0.034f, -1.6f), new Vector2(0.034f, -1.57f), new Vector2(0.022f, -1.56f), new Vector2(0.022f, 1.56f), new Vector2(0.034f, 1.57f), new Vector2(0.034f, 1.6f), new Vector2(0f, 1.6f) }, 12, false),
                Mat.Steel, Iron, new Vector3(BarFace + 0.15f, 0.2f, 0f), Quaternion.Euler(90f, 0f, 0f));
            for (int i = 0; i < 4; i++)
                Rod(put, new Vector3(BarFace + 0.02f, 0.14f, -1.33f + i * 0.887f), new Vector3(BarFace + 0.15f, 0.19f, -1.33f + i * 0.887f), 0.026f, Mat.Steel, Iron);
        }

        private static void BarTopGoods(Sink put, Color timber)
        {
            const float at = -1.3f, axis = BarTop + 0.27f;
            foreach (float x in new[] { -0.11f, 0.13f })
                put(PropKit.Extrude("tavernCradle", new[] { new Vector2(-0.18f, 0f), new Vector2(0.18f, 0f), new Vector2(0.18f, 0.16f), new Vector2(0.13f, 0.16f), new Vector2(0.07f, 0.11f), new Vector2(-0.07f, 0.11f), new Vector2(-0.13f, 0.16f), new Vector2(-0.18f, 0.16f) }, 0.045f),
                    Mat.Wood, timber, new Vector3(x, BarTop, at), Quaternion.identity);
            Cask(put, new Vector3(0.01f, axis, at), 0.17f, 0.42f, true);
            Spigot(put, new Vector3(0.215f, axis - 0.085f, at));

            Tankard(put, new Vector3(0.3f, BarTop, at), -60f, true);
            Tankard(put, new Vector3(0.02f, BarTop, -0.86f), 35f, true);
            Tankard(put, new Vector3(0.14f, BarTop, -0.7f), 110f, true);
            Tankard(put, new Vector3(0.1f, BarTop, 0.36f), -20f, true);
            StoneJug(put, new Vector3(-0.08f, BarTop, 0.62f), 1f, 65f, true);
            Bottle(put, new Vector3(0.06f, BarTop, 0.8f), 1f, 30f, true);
            MeadHorn(put, new Vector3(0.12f, BarTop, -0.22f), timber);
        }

        // Marta stands at 0 along the wall, so the fifth keg rides on the first two instead of filling that gap.
        public static readonly Vector3[] Kegs =
        {
            new Vector3(-1.15f, 0.45f, -2.6f), new Vector3(-1.15f, 0.45f, -1.7f), new Vector3(-1.15f, 0.45f, -0.8f), new Vector3(-1.15f, 0.45f, 1f), new Vector3(-1.15f, 0.905f, -2.15f),
        };

        private static void KegRack(Sink put, Color timber)
        {
            foreach (float x in new[] { -1.37f, -0.93f })
            {
                foreach (var (from, to) in new[] { (-3.1f, -0.36f), (0.54f, 1.46f) })
                    put(PropKit.Bevel(new Vector3(0.09f, 0.13f, to - from), 0.014f), Mat.Wood, timber, new Vector3(x, 0.075f, (from + to) * 0.5f), Quaternion.identity);
                foreach (float z in new[] { -2.98f, -2.15f, -1.25f, -0.48f, 0.66f, 1.34f })
                    put(PropKit.Extrude("tavernChock", new[] { new Vector2(-0.1f, 0f), new Vector2(0.1f, 0f), new Vector2(0.03f, 0.1f), new Vector2(-0.03f, 0.1f) }, 0.08f), Mat.Wood, timber, new Vector3(x, 0.135f, z), Quaternion.identity);
            }
            foreach (var keg in Kegs)
            {
                var face = keg + Vector3.right * 0.375f;
                put(PropKit.Arc(0.285f, 0.335f, 0f, 360f, 0.05f, 14), Mat.Steel, Iron, face + Vector3.right * 0.005f, Quaternion.identity);
                // The counter hides the taps of the others.
                if (keg.z < -2f) Spigot(put, face + Vector3.down * 0.19f);
            }
        }

        private static void ShelfFrame(Sink put, float top, Color timber)
        {
            put(PropKit.Bevel(new Vector3(0.022f, 0.075f, 4.62f), 0.007f), Mat.Wood, timber, new Vector3(ShelfLip, top - 0.022f, -0.8f), Quaternion.identity);
            for (int i = 0; i < 5; i++)
            {
                float z = -2.9f + i * 1.05f;
                put(PropKit.Bevel(new Vector3(0.04f, 0.26f, 0.06f), 0.01f), Mat.Wood, timber, new Vector3(-1.48f, top - 0.18f, z), Quaternion.identity);
                Rod(put, new Vector3(-1.47f, top - 0.27f, z), new Vector3(-1.29f, top - 0.06f, z), 0.04f, Mat.Wood, timber);
            }
        }

        // A hoop round +y. Two metres away, on the shelves, its outer face is all that shows.
        private static void Hoop(Sink put, Vector3 at, Quaternion lie, float radius, float width, int sides, bool near)
        {
            if (near) put(PropKit.Arc(radius - 0.005f, radius + 0.004f, 0f, 360f, width, sides), Mat.Steel, Iron, at, lie * Quaternion.Euler(0f, 0f, 90f));
            else put(MeshKit.Lathe("tavernHoop" + radius.ToString("F4") + width.ToString("F4"), new[] { new Vector2(radius + 0.003f, -width * 0.5f), new Vector2(radius + 0.003f, width * 0.5f) }, sides, false), Mat.Steel, Iron, at, lie);
        }

        // Lies along x with its tapped head towards the buyer.
        private static void Cask(Sink put, Vector3 centre, float radius, float length, bool near)
        {
            var lie = Quaternion.Euler(0f, 0f, -90f);
            float h = length * 0.5f, r = radius;
            int sides = near ? 20 : 12;
            var body = near
                ? new[]
                {
                    new Vector2(0f, -h), new Vector2(r * 0.84f, -h), new Vector2(r * 0.94f, -h * 0.5f), new Vector2(r, 0f), new Vector2(r * 0.94f, h * 0.5f), new Vector2(r * 0.84f, h),
                    new Vector2(r * 0.78f, h), new Vector2(r * 0.76f, h - 0.02f), new Vector2(0f, h - 0.02f),
                }
                : new[] { new Vector2(r * 0.84f, -h), new Vector2(r, 0f), new Vector2(r * 0.84f, h), new Vector2(r * 0.76f, h - 0.012f), new Vector2(0f, h - 0.012f) };
            put(MeshKit.Lathe("tavernCask" + r.ToString("F2") + length.ToString("F2"), body, sides, false), Mat.Wood, Color.white, centre, lie);
            foreach (float t in new[] { -0.8f, -0.38f, 0.38f, 0.8f })
                Hoop(put, centre + Vector3.right * h * t, lie, r * (near ? Mathf.Abs(t) > 0.5f ? 0.885f : 0.965f : Mathf.Lerp(1f, 0.84f, Mathf.Abs(t))), length * 0.055f, sides, near);
        }

        private static void SmallCask(Sink put, Vector3 foot, float radius, float length, bool near) => Cask(put, foot + Vector3.up * (radius + 0.004f), radius, length, near);

        private static void Spigot(Sink put, Vector3 at)
        {
            put(MeshKit.Lathe("tavernSpigot", new[] { new Vector2(0f, -0.03f), new Vector2(0.024f, -0.03f), new Vector2(0.024f, 0f), new Vector2(0.014f, 0.006f), new Vector2(0.014f, 0.09f), new Vector2(0.02f, 0.094f), new Vector2(0.02f, 0.108f), new Vector2(0f, 0.11f) }, 10, false),
                Mat.Steel, Iron, at, Quaternion.Euler(0f, 0f, -90f));
            put(MeshKit.Cylinder(0.009f, 0.012f, 0.045f, 8), Mat.Steel, Iron, at + new Vector3(0.085f, -0.05f, 0f), Quaternion.identity);
            put(MeshKit.Cylinder(0.007f, 0.007f, 0.04f, 8), Mat.Steel, Iron, at + new Vector3(0.055f, 0.008f, 0f), Quaternion.identity);
            put(PropKit.Bevel(new Vector3(0.014f, 0.014f, 0.07f), 0.004f), Mat.Steel, Iron, at + new Vector3(0.055f, 0.052f, 0f), Quaternion.identity);
        }

        private static void Tankard(Sink put, Vector3 foot, float yaw, bool near)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            int sides = near ? 14 : 10;
            put(MeshKit.Lathe("tavernTankard", new[] { new Vector2(0.056f, 0f), new Vector2(0.046f, 0.13f), new Vector2(0.039f, 0.13f), new Vector2(0.041f, 0.1f), new Vector2(0f, 0.098f) }, sides, false), Mat.Wood, Color.white, foot, turn);
            Hoop(put, foot + Vector3.up * 0.024f, turn, 0.0545f, 0.014f, sides, near);
            Hoop(put, foot + Vector3.up * 0.104f, turn, 0.0485f, 0.014f, sides, near);
            Handle(put, 0.034f, 0.0075f, Mat.Wood, foot + Vector3.up * 0.066f + turn * Vector3.right * 0.047f, turn, near);
        }

        // The half ring stands upright, its open side against the body.
        private static void Handle(Sink put, float radius, float thick, string material, Vector3 at, Quaternion turn, bool near) =>
            put(ItemKit.Torus(radius, thick, near ? 10 : 6, near ? 6 : 4, 180f), material, Color.white, at, turn * Quaternion.Euler(90f, 0f, 0f));

        private static void StoneJug(Sink put, Vector3 foot, float size, float yaw, bool near)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            string key = size.ToString("F2");
            var body = near
                ? Scaled(size, (0.056f, 0f), (0.062f, 0.01f), (0.084f, 0.06f), (0.088f, 0.1f), (0.074f, 0.15f), (0.042f, 0.185f), (0.032f, 0.205f), (0.032f, 0.232f), (0.04f, 0.24f), (0.038f, 0.25f), (0.024f, 0.25f))
                : Scaled(size, (0.056f, 0f), (0.084f, 0.06f), (0.086f, 0.11f), (0.042f, 0.185f), (0.032f, 0.225f), (0.04f, 0.24f), (0.024f, 0.25f));
            put(MeshKit.Lathe("tavernJug" + key, body, near ? 20 : 12, false), Mat.Bone, Color.white, foot, turn);
            put(MeshKit.Lathe("tavernJugCork" + key, Scaled(size, (0.024f, 0.235f), (0.026f, 0.272f), (0f, 0.274f)), near ? 12 : 8, false), Mat.Wood, Color.white, foot, turn);
            Handle(put, 0.036f * size, 0.008f * size, Mat.Bone, foot + turn * new Vector3(0.036f, 0.196f, 0f) * size, turn, near);
        }

        private static void Bottle(Sink put, Vector3 foot, float size, float yaw, bool near)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            string key = size.ToString("F2");
            var body = near
                ? Scaled(size, (0.04f, 0f), (0.046f, 0.008f), (0.046f, 0.15f), (0.04f, 0.175f), (0.02f, 0.205f), (0.0165f, 0.225f), (0.0165f, 0.27f), (0.0215f, 0.274f), (0.0215f, 0.286f), (0.014f, 0.288f))
                : Scaled(size, (0.046f, 0f), (0.046f, 0.15f), (0.02f, 0.205f), (0.0165f, 0.27f), (0.0215f, 0.274f), (0.0215f, 0.288f));
            put(MeshKit.Lathe("tavernBottle" + key, body, near ? 18 : 10, false), Mat.Steel, BottleGreen, foot, turn);
            put(MeshKit.Lathe("tavernBottleCork" + key, near ? Scaled(size, (0.0135f, 0.28f), (0.015f, 0.306f), (0f, 0.308f)) : Scaled(size, (0.0215f, 0.288f), (0.015f, 0.306f), (0f, 0.308f)), near ? 10 : 6, false), Mat.Wood, Color.white, foot, turn);
            float label = (near ? 0.0468f : 0.0475f) * size;
            put(MeshKit.Lathe("tavernLabel" + key + near, new[] { new Vector2(label, 0f), new Vector2(label, 0.07f * size) }, near ? 8 : 4, false, 120f), Mat.Bone, Color.white, foot + Vector3.up * 0.05f * size, turn * Quaternion.Euler(0f, 30f, 0f));
        }

        private static void MeadHorn(Sink put, Vector3 foot, Color timber)
        {
            const float bend = 0.15f;
            // Quarter-and-a-bit turn in the plane facing the buyer: the tip points along -z, the mouth opens upward.
            Vector3 Spine(float t)
            {
                float a = Mathf.Lerp(-100f, 20f, t) * Mathf.Deg2Rad;
                return new Vector3(0f, bend * (1f - Mathf.Cos(a)), bend * Mathf.Sin(a));
            }
            var mesh = PropKit.Surface("campMeadHorn", (u, v) =>
            {
                float a = Mathf.Lerp(-100f, 20f, 1f - v) * Mathf.Deg2Rad, turn = u * Mathf.PI * 2f;
                float r = Mathf.Lerp(0.006f, 0.042f, Mathf.Pow(v, 0.8f));
                var outward = new Vector3(0f, -Mathf.Cos(a), Mathf.Sin(a));
                return Spine(1f - v) + outward * Mathf.Cos(turn) * r + Vector3.right * Mathf.Sin(turn) * r;
            }, 10, 8, true);
            var lift = foot + Vector3.up * 0.075f;
            put(mesh, Mat.Bone, Color.white, lift, Quaternion.identity);
            put(PropKit.Bevel(new Vector3(0.12f, 0.018f, 0.16f), 0.006f), Mat.Wood, timber, foot + Vector3.up * 0.009f, Quaternion.identity);
            foreach (float s in new[] { -1f, 1f })
                foreach (float z in new[] { -0.05f, 0.05f })
                    Rod(put, foot + new Vector3(s * 0.045f, 0.012f, z), foot + new Vector3(s * 0.028f, 0.075f, z), 0.012f, Mat.Wood, timber);
        }
    }
}
