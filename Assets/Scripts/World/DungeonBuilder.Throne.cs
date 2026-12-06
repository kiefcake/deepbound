using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        public const float DadoDepth = 0.075f, DadoTop = 1.25f;
        private static readonly string Walnut = Tinted(Mat.Wood, new Color(0.36f, 0.22f, 0.13f)), DarkWalnut = Tinted(Mat.Wood, new Color(0.19f, 0.11f, 0.07f)), PaleWalnut = Tinted(Mat.Wood, new Color(0.47f, 0.31f, 0.19f)),
            Gilt = Tinted(Mat.Gold, new Color(0.88f, 0.7f, 0.38f)), Tarnish = Tinted(Mat.Gold, new Color(0.46f, 0.38f, 0.24f)),
            Velvet = Tinted(Mat.Cloth, new Color(0.46f, 0.05f, 0.08f)), DeepVelvet = Tinted(Mat.Cloth, new Color(0.22f, 0.03f, 0.05f)),
            Canvas = Tinted(Mat.Cloth, new Color(0.16f, 0.11f, 0.08f)), Glass = Tinted(Mat.Steel, new Color(0.62f, 0.68f, 0.74f)),
            Groove = Tinted(Mat.StoneWall, new Color(0.42f, 0.4f, 0.4f)), StatueStone = Tinted(Mat.Marble, new Color(0.8f, 0.78f, 0.74f));
        private static Vector3? fallenChandelier;

        private static void RoyalDado(DungeonLayout.Room room, MeshKit.Batcher b)
        {
            if (!PlainWalls(room.Feature)) return;
            AlongWalls(room, 0f, DadoTop + 0.1f, (mid, tangent, outward, len) => DadoRun(b, mid, tangent, outward, len));
            if (room.Height < 4.9f) return;
            float top = room.Height;
            AlongWalls(room, top - 0.5f, top, (mid, tangent, outward, len) =>
            {
                float l = Snap(len);
                fine.AddBox(mid - outward * 0.09f + Vector3.up * (top - 0.13f), Span(tangent, l, 0.26f, 0.18f), Mat.StoneWall);
                fine.AddBox(mid - outward * 0.05f + Vector3.up * (top - 0.33f), Span(tangent, l, 0.14f, 0.1f), Mat.StoneWall);
                fine.AddBox(mid - outward * 0.11f + Vector3.up * (top - 0.275f), Span(tangent, l, 0.03f, 0.02f), Gilt);
            });
        }

        private static void DadoRun(MeshKit.Batcher b, Vector3 face, Vector3 tangent, Vector3 outward, float len)
        {
            float l = Snap(len);
            b.AddBox(face - outward * (DadoDepth / 2f) + Vector3.up * (DadoTop / 2f), Span(tangent, l, DadoTop, DadoDepth), Walnut);
            fine.AddBox(face - outward * (DadoDepth / 2f + 0.015f) + Vector3.up * 0.09f, Span(tangent, l, 0.18f, DadoDepth + 0.03f), DarkWalnut);
            fine.AddBox(face - outward * (DadoDepth / 2f + 0.025f) + Vector3.up * (DadoTop + 0.03f), Span(tangent, l, 0.07f, DadoDepth + 0.05f), DarkWalnut);
            fine.AddBox(face - outward * (DadoDepth + 0.008f) + Vector3.up * (DadoTop - 0.06f), Span(tangent, l, 0.03f, 0.016f), Gilt);
            int panels = Mathf.Max(1, Mathf.RoundToInt(len / 1.3f));
            float panel = len / panels, field = Snap(panel - 0.26f);
            if (field < 0.2f) return;
            for (int i = 0; i < panels; i++)
                fine.AddBox(face + tangent * (-len / 2f + (i + 0.5f) * panel) - outward * (DadoDepth + 0.012f) + Vector3.up * (0.3f + (DadoTop - 0.42f) / 2f), Span(tangent, field, DadoTop - 0.42f, 0.024f), PaleWalnut);
        }

        private static void ThroneCeiling(DungeonLayout.Room room, Transform lights, System.Random rng)
        {
            fallenChandelier = null;
            if (!Vaulted(room)) return;
            float R() => (float)rng.NextDouble();
            var c = room.Center;
            float h = room.Height, top = c.y + h;
            int nx = Mathf.Max(2, Mathf.RoundToInt(room.Size.x / 3.4f)), nz = Mathf.Max(2, Mathf.RoundToInt(room.Size.y / 3.4f));
            float cx = room.Size.x / nx, cz = room.Size.y / nz, x0 = c.x - room.Size.x / 2f, z0 = c.z - room.Size.y / 2f;
            const float drop = 0.4f, wide = 0.3f;
            for (int j = 1; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    var mid = new Vector3(x0 + (i + 0.5f) * cx, top - drop / 2f, z0 + j * cz);
                    if (!RectOpen(room, mid, cx / 2f, wide / 2f, 0.15f)) soft.AddBox(mid, new Vector3(Snap(cx + wide), drop, wide), Walnut);
                }
            for (int i = 1; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var mid = new Vector3(x0 + i * cx, top - drop / 2f, z0 + (j + 0.5f) * cz);
                    if (!RectOpen(room, mid, wide / 2f, cz / 2f, 0.15f)) soft.AddBox(mid, new Vector3(wide, drop, Snap(cz + wide)), Walnut);
                }
            for (int i = 1; i < nx; i++)
                for (int j = 1; j < nz; j++)
                {
                    var p = new Vector3(x0 + i * cx, top - drop, z0 + j * cz);
                    if (RectOpen(room, p, 0.3f, 0.3f, 0.1f)) continue;
                    fine.Add(MeshKit.Cylinder(0.22f, 0.13f, 0.07f, 10), Gilt, Matrix4x4.TRS(p + Vector3.up * 0.01f, Quaternion.Euler(180f, 0f, 0f), Vector3.one));
                    fine.Add(MeshKit.Ball(0.08f, 8, 4), Gilt, Matrix4x4.TRS(p + Vector3.down * 0.07f, Quaternion.identity, Vector3.one));
                }
            var broken = new List<Vector3>();
            float ix = cx - wide - 0.4f, iz = cz - wide - 0.4f;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var cell = new Vector3(x0 + (i + 0.5f) * cx, top, z0 + (j + 0.5f) * cz);
                    if (RectOpen(room, cell, cx / 2f, cz / 2f, 0.1f)) continue;
                    if (R() < 0.08f && h >= 5.5f)
                    {
                        BrokenCoffer(cell, ix, iz, rng);
                        broken.Add(cell);
                        continue;
                    }
                    float y = top - 0.035f;
                    fine.AddBox(new Vector3(cell.x, y, cell.z - iz / 2f), new Vector3(Snap(ix), 0.07f, 0.06f), Gilt);
                    fine.AddBox(new Vector3(cell.x, y, cell.z + iz / 2f), new Vector3(Snap(ix), 0.07f, 0.06f), Gilt);
                    fine.AddBox(new Vector3(cell.x - ix / 2f, y, cell.z), new Vector3(0.06f, 0.07f, Snap(iz)), Gilt);
                    fine.AddBox(new Vector3(cell.x + ix / 2f, y, cell.z), new Vector3(0.06f, 0.07f, Snap(iz)), Gilt);
                    fine.Add(MeshKit.Cylinder(0.3f, 0.16f, 0.06f, 12), Gilt, Matrix4x4.TRS(cell + Vector3.up * 0.005f, Quaternion.Euler(180f, 0f, 0f), Vector3.one));
                    fine.Add(MeshKit.Ball(0.1f, 8, 4), DeepVelvet, Matrix4x4.TRS(cell + Vector3.down * 0.06f, Quaternion.identity, Vector3.one));
                }
            var kind = Centrepieces.Of(room);
            foreach (var cell in broken)
            {
                var floor = new Vector3(cell.x, c.y, cell.z);
                bool clearOfMiddle = kind == Centrepieces.Kind.None || new Vector2(floor.x - c.x, floor.z - c.z).magnitude > Centrepieces.Radius(kind) + 2f;
                if (fallenChandelier == null && h >= 6f && clearOfMiddle && ClearFloor(room, floor, 1.6f))
                {
                    fallenChandelier = floor;
                    continue;
                }
                if (!clearOfMiddle || !ClearFloor(room, floor, 0.6f)) continue;
                for (int k = 0; k < 4; k++)
                    Lump(soft, floor + new Vector3((R() - 0.5f) * 1.4f, 0.05f, (R() - 0.5f) * 1.4f), new Vector3(0.25f + R() * 0.35f, 0.14f + R() * 0.1f, 0.2f + R() * 0.3f), Mat.StoneWall, Quaternion.Euler(0f, R() * 180f, 0f));
                for (int k = 0; k < 3; k++)
                    fine.AddBox(floor + new Vector3((R() - 0.5f) * 1.6f, 0.03f, (R() - 0.5f) * 1.6f), new Vector3(0.1f, 0.05f, 0.7f + R() * 0.4f), DarkWalnut, Quaternion.Euler(0f, R() * 180f, (R() - 0.5f) * 10f));
            }
        }

        private static void BrokenCoffer(Vector3 cell, float ix, float iz, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            fine.AddBox(cell + Vector3.down * 0.012f, new Vector3(Snap(ix + 0.2f), 0.02f, Snap(iz + 0.2f)), Mat.Dark);
            for (int k = 0; k < 4; k++)
            {
                var edge = cell + new Vector3((R() - 0.5f) * ix, 0f, (R() - 0.5f) * iz);
                soft.AddBox(edge + Vector3.down * 0.45f, new Vector3(0.12f, 0.8f + R() * 0.5f, 0.06f), DarkWalnut, Quaternion.Euler((R() - 0.5f) * 40f, R() * 180f, (R() - 0.5f) * 40f));
            }
        }

        private static void FallenChandelier(Vector3 at, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var tilt = Quaternion.Euler(9f + R() * 6f, R() * 360f, (R() - 0.5f) * 8f);
            const int arms = 10;
            const float radius = 1.05f;
            for (int k = 0; k < arms; k++)
            {
                float a0 = k * Mathf.PI * 2f / arms, a1 = (k + 1) * Mathf.PI * 2f / arms;
                if (k == 3) continue;
                var p0 = at + tilt * new Vector3(Mathf.Cos(a0) * radius, 0.16f, Mathf.Sin(a0) * radius);
                var p1 = at + tilt * new Vector3(Mathf.Cos(a1) * radius, 0.16f, Mathf.Sin(a1) * radius);
                soft.AddBox((p0 + p1) / 2f, new Vector3(0.07f, 0.07f, (p1 - p0).magnitude + 0.03f), Tarnish, Quaternion.LookRotation(p1 - p0, tilt * Vector3.up));
                var arm = at + tilt * new Vector3(Mathf.Cos(a0) * (radius + 0.2f), 0.2f, Mathf.Sin(a0) * (radius + 0.2f));
                if (k % 2 == 0) fine.Add(MeshKit.Cylinder(0.06f, 0.035f, 0.08f, 6), Tarnish, Matrix4x4.TRS(arm, tilt, Vector3.one));
                if (R() < 0.4f) Candle(fine, arm + tilt * Vector3.up * 0.07f, 0.07f + R() * 0.06f, 0.028f);
                else fine.AddBox(at + new Vector3((R() - 0.5f) * 3f, 0.025f, (R() - 0.5f) * 3f), new Vector3(0.05f, 0.05f, 0.22f), Wax, Quaternion.Euler(0f, R() * 180f, 90f));
            }
            for (int k = 0; k < 5; k++)
            {
                var dir = tilt * (Quaternion.Euler(0f, k * 72f, 0f) * Vector3.forward);
                Block(soft, at + dir * (radius * 0.5f) + tilt * Vector3.up * 0.42f, new Vector3(0.05f, 0.05f, radius), Tarnish, Quaternion.LookRotation(dir * radius - tilt * Vector3.up * 0.5f));
            }
            soft.Add(MeshKit.Cylinder(0.22f, 0.1f, 0.5f, 8), Tarnish, Matrix4x4.TRS(at + tilt * Vector3.up * 0.2f, tilt, Vector3.one));
            fine.Add(MeshKit.Ball(0.13f, 8, 5), Gilt, Matrix4x4.TRS(at + tilt * Vector3.up * 0.75f, tilt, Vector3.one));
            for (int k = 0; k < 14; k++)
            {
                var p = at + Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward * (0.4f + R() * 2.2f) + Vector3.up * 0.02f;
                fine.AddBox(p, new Vector3(0.05f, 0.025f, 0.08f), Glass, Quaternion.Euler(0f, R() * 180f, 0f));
            }
            var chain = at + tilt * new Vector3(0f, 0.85f, 0f);
            for (int k = 0; k < 9; k++)
            {
                var next = chain + Quaternion.Euler(0f, k * 47f + R() * 30f, 0f) * Vector3.forward * 0.17f;
                next.y = at.y + 0.03f;
                fine.AddBox((chain + next) / 2f, new Vector3(0.045f, 0.03f, (next - chain).magnitude + 0.02f), Tarnish, Quaternion.LookRotation(next - chain + Vector3.up * 0.001f));
                chain = next;
            }
        }

        private static void ThroneBay(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Vector3 foot, Vector3 inward, int index, System.Random rng)
        {
            var face = foot - inward * 0.17f;
            switch (index % 3)
            {
                case 0: Portrait(room, b, face, inward, rng); break;
                case 1: RoyalPilaster(room, b, face, inward); break;
                default: MirrorConsole(room, b, face, inward, rng); break;
            }
        }

        private static void Portrait(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 face, Vector3 inward, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            const float w = 1.3f, hgt = 1.7f, fw = 0.13f;
            float y0 = Mathf.Min(1.95f, room.Height - hgt - 0.7f);
            if (y0 < 1.45f)
            {
                RoyalPilaster(room, b, face, inward);
                return;
            }
            var centre = face + Vector3.up * (y0 + hgt / 2f);
            fine.AddBox(centre + inward * 0.05f, new Vector3(w, hgt, 0.03f), Canvas, rot);
            fine.AddBox(centre + inward * 0.07f + Vector3.up * (hgt / 2f + fw / 2f), new Vector3(w + fw * 2f, fw, 0.1f), Gilt, rot);
            fine.AddBox(centre + inward * 0.07f - Vector3.up * (hgt / 2f + fw / 2f), new Vector3(w + fw * 2f, fw, 0.1f), Gilt, rot);
            foreach (float s in new[] { -1f, 1f })
            {
                fine.AddBox(centre + inward * 0.07f + tangent * s * (w / 2f + fw / 2f), new Vector3(fw, hgt, 0.1f), Gilt, rot);
                Lump(fine, centre + inward * 0.1f + tangent * s * (w / 2f + fw / 2f) + Vector3.up * (hgt / 2f + fw / 2f), new Vector3(0.2f, 0.2f, 0.08f), Gilt, rot);
            }
            Lump(fine, centre + inward * 0.09f + Vector3.up * (hgt / 2f + fw + 0.1f), new Vector3(0.42f, 0.26f, 0.1f), Gilt, rot);
            var paint = centre + inward * 0.068f;
            fine.AddBox(paint + Vector3.down * (hgt * 0.24f), new Vector3(w * 0.66f, hgt * 0.46f, 0.004f), Tinted(Mat.Cloth, new Color(0.32f, 0.06f, 0.07f)), rot);
            fine.AddBox(paint + Vector3.down * (hgt * 0.1f), new Vector3(w * 0.16f, hgt * 0.14f, 0.006f), Tinted(Mat.Cloth, new Color(0.7f, 0.66f, 0.58f)), rot);
            Lump(fine, paint + Vector3.up * (hgt * 0.12f), new Vector3(0.34f, 0.44f, 0.01f), Tinted(Mat.Cloth, new Color(0.56f, 0.43f, 0.33f)), rot);
            fine.AddBox(paint + Vector3.up * (hgt * 0.29f), new Vector3(0.3f, 0.1f, 0.008f), Tinted(Mat.Cloth, new Color(0.7f, 0.55f, 0.2f)), rot);
            foreach (float s in new[] { -1f, 1f })
                fine.AddBox(paint + inward * 0.005f + Vector3.up * (hgt * 0.12f), new Vector3(0.34f, 0.05f, 0.004f), Mat.Dark, rot * Quaternion.Euler(0f, 0f, s * 28f));
            for (int k = 0; k < 3; k++)
            {
                float lean = (R() < 0.5f ? 1f : -1f) * (10f + R() * 25f);
                var cut = paint + tangent * ((R() - 0.5f) * w * 0.45f) + Vector3.up * ((R() - 0.5f) * hgt * 0.35f);
                float len = hgt * (0.45f + R() * 0.3f);
                fine.AddBox(cut + inward * 0.004f, new Vector3(0.05f, len, 0.008f), Mat.Dark, rot * Quaternion.Euler(0f, 0f, lean));
                fine.AddBox(cut + inward * 0.05f + rot * (Quaternion.Euler(0f, 0f, lean) * Vector3.right) * 0.07f, new Vector3(0.12f, len * 0.7f, 0.006f), Canvas, rot * Quaternion.Euler(0f, 0f, lean) * Quaternion.Euler(0f, -35f, 0f));
            }
        }

        private static void RoyalPilaster(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 face, Vector3 inward)
        {
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            float top = Snap(room.Height - (room.Height >= 4.9f ? 0.82f : 0.4f));
            float shaft = top - 0.52f;
            b.AddBox(face + inward * 0.2f + Vector3.up * 0.2f, new Vector3(0.86f, 0.4f, 0.4f), Mat.StoneWall, rot);
            fine.AddBox(face + inward * 0.17f + Vector3.up * 0.46f, new Vector3(0.74f, 0.12f, 0.34f), Mat.StoneWall, rot);
            b.AddBox(face + inward * 0.13f + Vector3.up * (0.52f + shaft / 2f), new Vector3(0.64f, shaft, 0.26f), Mat.StoneWall, rot);
            for (int k = -2; k <= 2; k++)
                fine.AddBox(face + inward * 0.262f + tangent * (k * 0.11f) + Vector3.up * (0.52f + shaft / 2f), new Vector3(0.04f, shaft - 0.4f, 0.01f), Groove, rot);
            fine.AddBox(face + inward * 0.15f + Vector3.up * (top - 0.12f), new Vector3(0.7f, 0.2f, 0.3f), Gilt, rot);
            fine.AddBox(face + inward * 0.18f + Vector3.up * (top + 0.06f), new Vector3(0.84f, 0.12f, 0.36f), Gilt, rot);
            foreach (float s in new[] { -1f, 1f })
                fine.Add(MeshKit.Cylinder(0.08f, 0.08f, 0.32f, 8), Gilt, Matrix4x4.TRS(face + tangent * s * 0.34f + Vector3.up * (top - 0.04f), Quaternion.FromToRotation(Vector3.up, inward), Vector3.one));
        }

        private static void MirrorConsole(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 face, Vector3 inward, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            var desk = face + inward * 0.3f + Vector3.up * 0.86f;
            b.AddBox(desk, new Vector3(1.3f, 0.06f, 0.46f), DarkWalnut, rot);
            b.AddBox(desk + Vector3.down * 0.11f - inward * 0.02f, new Vector3(1.18f, 0.16f, 0.38f), Walnut, rot);
            fine.AddBox(desk + Vector3.down * 0.12f + inward * 0.172f, new Vector3(0.5f, 0.05f, 0.01f), Gilt, rot);
            foreach (float s in new[] { -1f, 1f })
            {
                fine.AddBox(face + inward * 0.44f + tangent * s * 0.52f + Vector3.up * 0.55f, new Vector3(0.07f, 0.44f, 0.07f), Gilt, rot * Quaternion.Euler(-10f, 0f, 0f));
                fine.AddBox(face + inward * 0.47f + tangent * s * 0.52f + Vector3.up * 0.17f, new Vector3(0.06f, 0.36f, 0.06f), Gilt, rot * Quaternion.Euler(14f, 0f, 0f));
                fine.Add(MeshKit.Ball(0.05f, 6, 4), Gilt, Matrix4x4.TRS(face + inward * 0.44f + tangent * s * 0.52f + Vector3.up * 0.02f, Quaternion.identity, Vector3.one));
            }
            float y0 = 1.22f, mh = Mathf.Min(1.5f, room.Height - y0 - 0.9f);
            if (mh < 0.8f) return;
            const float mw = 1f, fw = 0.1f;
            var centre = face + Vector3.up * (y0 + mh / 2f);
            fine.AddBox(centre + inward * 0.04f, new Vector3(mw, mh, 0.02f), Glass, rot);
            fine.AddBox(centre + inward * 0.055f + Vector3.up * (mh / 2f + fw / 2f), new Vector3(mw + fw * 2f, fw, 0.07f), Gilt, rot);
            fine.AddBox(centre + inward * 0.055f - Vector3.up * (mh / 2f + fw / 2f), new Vector3(mw + fw * 2f, fw, 0.07f), Gilt, rot);
            foreach (float s in new[] { -1f, 1f }) fine.AddBox(centre + inward * 0.055f + tangent * s * (mw / 2f + fw / 2f), new Vector3(fw, mh, 0.07f), Gilt, rot);
            Lump(fine, centre + inward * 0.08f + Vector3.up * (mh / 2f + fw + 0.12f), new Vector3(0.5f, 0.3f, 0.1f), Gilt, rot);
            fine.Add(MeshKit.Ball(0.07f, 6, 4), Gilt, Matrix4x4.TRS(centre + inward * 0.1f + Vector3.up * (mh / 2f + fw + 0.32f), Quaternion.identity, Vector3.one));
            var hit = centre + tangent * ((R() - 0.5f) * mw * 0.5f) + Vector3.up * ((R() - 0.2f) * mh * 0.3f) + inward * 0.052f;
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f + (R() - 0.5f) * 30f, len = 0.18f + R() * 0.42f;
                var dir = rot * (Quaternion.Euler(0f, 0f, a) * Vector3.up);
                fine.AddBox(hit + dir * (len / 2f), new Vector3(0.012f, len, 0.004f), Mat.Dark, rot * Quaternion.Euler(0f, 0f, a));
            }
            fine.AddBox(hit, new Vector3(0.13f, 0.1f, 0.006f), Mat.Dark, rot * Quaternion.Euler(0f, 0f, R() * 90f));
            for (int k = 0; k < 2; k++)
            {
                float ring = 0.12f + k * 0.12f;
                for (int q = 0; q < 6; q++)
                {
                    float a = q * 60f + R() * 40f;
                    var at = hit + rot * (Quaternion.Euler(0f, 0f, a) * Vector3.up) * ring;
                    fine.AddBox(at, new Vector3(0.1f + k * 0.05f, 0.01f, 0.004f), Mat.Dark, rot * Quaternion.Euler(0f, 0f, a));
                }
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var arm = centre + tangent * s * (mw / 2f + 0.22f) + Vector3.down * 0.15f;
                fine.AddBox(arm + inward * 0.12f, new Vector3(0.04f, 0.04f, 0.24f), Gilt, rot);
                fine.Add(MeshKit.Cylinder(0.05f, 0.07f, 0.04f, 8), Gilt, Matrix4x4.TRS(arm + inward * 0.24f, Quaternion.identity, Vector3.one));
                Candle(fine, arm + inward * 0.24f + Vector3.up * 0.04f, 0.1f + R() * 0.12f, 0.025f);
            }
            var top = desk + Vector3.up * 0.03f;
            Candelabrum(top + tangent * 0.38f, 0.42f, 0.16f, rng);
            Goblet(top - tangent * 0.2f + inward * 0.05f, R() * 360f, true);
            for (int k = 0; k < 5; k++)
                fine.AddBox(top + tangent * ((R() - 0.5f) * 1f) + inward * ((R() - 0.5f) * 0.3f) + Vector3.up * 0.005f, new Vector3(0.05f, 0.008f, 0.08f), Glass, Quaternion.Euler(0f, R() * 180f, 0f));
        }

        private static Mesh GobletMesh => MeshKit.Lathe("kitGoblet", new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0f), new Vector2(0.045f, 0.012f), new Vector2(0.01f, 0.025f), new Vector2(0.009f, 0.09f), new Vector2(0.04f, 0.11f), new Vector2(0.048f, 0.17f), new Vector2(0.042f, 0.17f), new Vector2(0f, 0.12f) }, 8);

        private static void Goblet(Vector3 at, float yaw, bool tipped)
        {
            var rot = tipped ? Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-80f, 0f, 0f) : Quaternion.Euler(0f, yaw, 0f);
            fine.Add(GobletMesh, Gilt, Matrix4x4.TRS(at + (tipped ? Vector3.up * 0.045f : Vector3.zero), rot, Vector3.one));
            if (tipped) fine.Add(MeshKit.Cylinder(0.12f, 0.1f, 0.004f, 10), DeepVelvet, Matrix4x4.TRS(at + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.2f, Quaternion.identity, new Vector3(1f, 1f, 1.4f)));
        }

        private static void Candelabrum(Vector3 at, float height, float span, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            fine.Add(MeshKit.Cylinder(0.09f, 0.03f, 0.05f, 8), Tarnish, Matrix4x4.TRS(at, Quaternion.identity, Vector3.one));
            fine.Add(MeshKit.Cylinder(0.018f, 0.014f, height, 6), Tarnish, Matrix4x4.TRS(at + Vector3.up * 0.04f, Quaternion.identity, Vector3.one));
            float yaw = R() * 180f;
            var across = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            fine.AddBox(at + Vector3.up * (height - 0.02f), new Vector3(span * 2f, 0.02f, 0.02f), Tarnish, Quaternion.Euler(0f, yaw, 0f));
            for (int k = -1; k <= 1; k++)
            {
                var cup = at + across * (k * span) + Vector3.up * (height + (k == 0 ? 0.08f : 0f));
                if (k == 0) fine.Add(MeshKit.Cylinder(0.014f, 0.014f, 0.09f, 6), Tarnish, Matrix4x4.TRS(cup + Vector3.down * 0.09f, Quaternion.identity, Vector3.one));
                fine.Add(MeshKit.Cylinder(0.025f, 0.035f, 0.025f, 8), Tarnish, Matrix4x4.TRS(cup, Quaternion.identity, Vector3.one));
                if (R() < 0.8f) Candle(fine, cup + Vector3.up * 0.025f, 0.07f + R() * 0.12f, 0.022f);
            }
        }

        private static void ThroneDoor(Vector3 front, Vector3 normal, Vector3 tangent, float roomHeight, MeshKit.Batcher b, System.Random rng)
        {
            var inward = -normal;
            var rot = Quaternion.LookRotation(inward);
            float door = DungeonLayout.CorridorWidth, ch = DungeonLayout.CorridorHeight;
            float colAlong = door / 2f + 0.5f;
            bool entablature = roomHeight >= ch + 0.95f;
            float shaftTop = entablature ? ch - 0.3f : Mathf.Min(ch - 0.3f, roomHeight - 0.6f);
            foreach (float s in new[] { -1f, 1f })
            {
                var col = front + tangent * s * colAlong + inward * 0.32f;
                b.AddBox(col + Vector3.up * 0.25f, new Vector3(0.74f, 0.5f, 0.68f), Mat.StoneWall, rot);
                fine.AddBox(col + Vector3.up * 0.56f, new Vector3(0.64f, 0.12f, 0.6f), Mat.StoneWall, rot);
                b.Add(MeshKit.Cylinder(0.27f, 0.23f, shaftTop - 0.62f, 12), Mat.StoneWall, Matrix4x4.TRS(col + Vector3.up * 0.62f, Quaternion.identity, Vector3.one));
                for (int k = 0; k < 6; k++)
                {
                    var dir = Quaternion.Euler(0f, k * 30f - 75f, 0f) * inward;
                    fine.AddBox(col + dir * 0.25f + Vector3.up * (0.62f + (shaftTop - 0.62f) / 2f), new Vector3(0.035f, shaftTop - 0.9f, 0.012f), Groove, Quaternion.LookRotation(dir));
                }
                fine.AddBox(col + Vector3.up * (shaftTop + 0.1f), new Vector3(0.62f, 0.2f, 0.62f), Gilt, rot);
                fine.AddBox(col + Vector3.up * (shaftTop + 0.25f), new Vector3(0.76f, 0.1f, 0.7f), Gilt, rot);
                foreach (float v in new[] { -1f, 1f })
                    fine.Add(MeshKit.Cylinder(0.07f, 0.07f, 0.5f, 8), Gilt, Matrix4x4.TRS(col + tangent * v * 0.3f - inward * 0.25f + Vector3.up * (shaftTop + 0.12f), Quaternion.FromToRotation(Vector3.up, inward), Vector3.one));
            }
            if (!entablature) return;
            float span = door + (0.5f + 0.42f) * 2f;
            float top = Mathf.Min(ch + 0.85f, roomHeight - 0.1f);
            b.AddBox(front + inward * 0.32f + Vector3.up * (ch + 0.15f), new Vector3(span, 0.3f, 0.66f), Mat.StoneWall, rot);
            fine.AddBox(front + inward * 0.3f + Vector3.up * (ch + 0.45f), new Vector3(span - 0.1f, 0.3f, 0.6f), Mat.StoneWall, rot);
            fine.AddBox(front + inward * 0.605f + Vector3.up * (ch + 0.45f), new Vector3(span - 0.4f, 0.06f, 0.012f), Gilt, rot);
            for (int k = -4; k <= 4; k++)
                fine.AddBox(front + inward * 0.61f + tangent * (k * span / 10f) + Vector3.up * (ch + 0.45f), new Vector3(0.14f, 0.2f, 0.02f), Gilt, rot);
            if (top - (ch + 0.6f) > 0.12f)
                fine.AddBox(front + inward * 0.38f + Vector3.up * ((ch + 0.6f + top) / 2f), new Vector3(span + 0.3f, top - (ch + 0.6f), 0.8f), Mat.StoneWall, rot);
            if (roomHeight < top + 1.6f) return;
            float pitch = 18f, half = span / 2f + 0.1f, rise = Mathf.Tan(pitch * Mathf.Deg2Rad) * half;
            foreach (float s in new[] { -1f, 1f })
            {
                float from = s * half, to = s * half * 0.32f;
                var p0 = front + inward * 0.4f + tangent * from + Vector3.up * top;
                var p1 = front + inward * 0.4f + tangent * to + Vector3.up * (top + rise * (1f - Mathf.Abs(to) / half));
                var dir = p1 - p0;
                Block(soft, (p0 + p1) / 2f + Vector3.up * 0.14f, new Vector3(0.7f, 0.28f, dir.magnitude), Mat.StoneWall, Quaternion.LookRotation(dir, Vector3.up));
                fine.AddBox(p1 + Vector3.up * 0.18f + inward * 0.1f, new Vector3(0.36f, 0.36f, 0.5f), Gilt, Quaternion.LookRotation(dir, Vector3.up));
            }
            var plinth = front + inward * 0.4f + Vector3.up * (top + 0.25f);
            fine.AddBox(plinth, new Vector3(0.5f, 0.5f, 0.5f), Mat.StoneWall, rot);
            Crown(fine, plinth + Vector3.up * 0.25f, rot * Quaternion.Euler(0f, 0f, 9f), 0.26f);
        }

        private static void Crown(MeshKit.Batcher b, Vector3 at, Quaternion rot, float size)
        {
            b.Add(MeshKit.Cylinder(1f, 1.08f, 0.55f, 12), Gilt, Matrix4x4.TRS(at, rot, Vector3.one * size));
            b.Add(MeshKit.Cylinder(0.94f, 1f, 0.57f, 12), Mat.Dark, Matrix4x4.TRS(at, rot, Vector3.one * size));
            for (int k = 0; k < 6; k++)
            {
                var dir = rot * (Quaternion.Euler(0f, k * 60f, 0f) * Vector3.forward);
                var root = at + dir * (size * 1.02f) + rot * Vector3.up * (size * 0.5f);
                b.Add(MeshKit.Cylinder(0.16f, 0.02f, 0.62f, 5), Gilt, Matrix4x4.TRS(root, rot, Vector3.one * size));
                b.Add(MeshKit.Ball(0.08f, 6, 4), Velvet, Matrix4x4.TRS(at + dir * (size * 1.09f) + rot * Vector3.up * (size * 0.28f), rot, Vector3.one * size * 1.4f));
            }
        }

        private static void ThroneRib(Vector3 p, Vector3 axis, Vector3 side, float w, float h, MeshKit.Batcher dressing, System.Random rng)
        {
            var rot = Quaternion.LookRotation(axis);
            foreach (float s in new[] { -1f, 1f })
            {
                var foot = p + side * s * (w / 2f);
                var inward = -side * s;
                var face = Quaternion.LookRotation(inward);
                dressing.AddBox(foot + inward * 0.11f + Vector3.up * (h / 2f), new Vector3(0.54f, h, 0.22f), Mat.StoneWall, face);
                fine.AddBox(foot + inward * 0.14f + Vector3.up * 0.16f, new Vector3(0.68f, 0.32f, 0.28f), Mat.StoneWall, face);
                for (int k = -1; k <= 1; k++)
                    fine.AddBox(foot + inward * 0.225f + axis * (k * 0.13f) + Vector3.up * (h / 2f - 0.2f), new Vector3(0.04f, h - 1.6f, 0.01f), Groove, face);
                fine.AddBox(foot + inward * 0.15f + Vector3.up * (h - 0.62f), new Vector3(0.66f, 0.16f, 0.3f), Gilt, face);
                Lump(fine, foot + inward * 0.26f + Vector3.up * (h - 0.8f), new Vector3(0.22f, 0.2f, 0.12f), Gilt, face);
            }
            soft.AddBox(p + Vector3.up * (h - 0.21f), new Vector3(w, 0.42f, 0.36f), Walnut, rot);
            fine.AddBox(p + Vector3.up * (h - 0.435f), new Vector3(w - 0.6f, 0.03f, 0.14f), Gilt, rot);
            if (rng.NextDouble() < 0.35) HangingLantern(p + Vector3.up * (h - 0.42f), 0.55f, rng);
        }

        private static void HangingLantern(Vector3 hook, float drop, System.Random rng)
        {
            for (float y = 0f; y < drop - 0.01f; y += 0.12f)
                fine.AddBox(hook + Vector3.down * (y + 0.06f), new Vector3(0.025f, 0.12f, (y / 0.12f) % 2f < 1f ? 0.05f : 0.015f), Tarnish, Quaternion.Euler(0f, (y / 0.12f) % 2f < 1f ? 0f : 90f, 0f));
            var body = hook + Vector3.down * (drop + 0.36f);
            fine.Add(MeshKit.Cylinder(0.14f, 0.02f, 0.14f, 6), Tarnish, Matrix4x4.TRS(body + Vector3.up * 0.32f, Quaternion.identity, Vector3.one));
            fine.Add(MeshKit.Cylinder(0.12f, 0.12f, 0.04f, 6), Tarnish, Matrix4x4.TRS(body, Quaternion.identity, Vector3.one));
            for (int k = 0; k < 6; k++)
            {
                var dir = Quaternion.Euler(0f, k * 60f + 30f, 0f) * Vector3.forward;
                fine.AddBox(body + dir * 0.115f + Vector3.up * 0.18f, new Vector3(0.02f, 0.3f, 0.02f), Tarnish, Quaternion.LookRotation(dir));
            }
            Candle(fine, body + Vector3.up * 0.04f, 0.08f + (float)rng.NextDouble() * 0.06f, 0.03f);
        }

        private static void ThroneClutter(Vector3 foot, Vector3 axis, Vector3 side, float s, float h, MeshKit.Batcher dressing, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var wallward = side * s;
            var face = Quaternion.LookRotation(-wallward);
            switch (rng.Next(6))
            {
                case 0: ToppledBust(dressing, foot, face, rng); break;
                case 1:
                    for (int k = 0; k < 3; k++)
                        Lump(soft, foot + axis * ((k - 1) * 0.45f) + wallward * (R() * 0.2f) + Vector3.up * 0.1f, new Vector3(0.7f + R() * 0.3f, 0.22f + R() * 0.12f, 0.5f + R() * 0.2f), k == 1 ? DeepVelvet : Velvet, Quaternion.Euler(0f, R() * 50f, (R() - 0.5f) * 20f));
                    fine.Add(MeshKit.Cylinder(0.025f, 0.025f, 1.8f, 6), Gilt, Matrix4x4.TRS(foot - axis * 0.9f + wallward * 0.25f + Vector3.up * 0.06f, Quaternion.FromToRotation(Vector3.up, axis) * Quaternion.Euler(0f, 0f, 4f), Vector3.one));
                    foreach (float e in new[] { -1f, 1f }) fine.Add(MeshKit.Ball(0.05f, 6, 4), Gilt, Matrix4x4.TRS(foot + axis * e * 0.92f + wallward * 0.25f + Vector3.up * 0.06f, Quaternion.identity, Vector3.one));
                    break;
                case 2: Chair(dressing, foot + wallward * 0.1f, face * Quaternion.Euler(0f, (R() - 0.5f) * 50f, 0f), R() < 0.55f); break;
                case 3:
                    Coins(foot, rng);
                    Goblet(foot + new Vector3((R() - 0.5f) * 0.6f, 0f, (R() - 0.5f) * 0.6f), R() * 360f, true);
                    break;
                case 4: Candelabrum(foot + wallward * 0.25f, 1.3f, 0.24f, rng); break;
                default:
                    Props.Cobweb(lights, foot + wallward * 0.45f + Vector3.up * (h - 0.04f), -wallward, axis * (R() < 0.5f ? 1f : -1f), 0.8f + R() * 0.5f);
                    break;
            }
        }

        private static void Piece(MeshKit.Batcher b, Matrix4x4 m, Vector3 local, Vector3 size, string mat, Vector3 euler = default) =>
            b.Add(MeshKit.Box(Snap(size)), mat, m * Matrix4x4.TRS(local, Quaternion.Euler(euler), Vector3.one));

        private static void Chair(MeshKit.Batcher b, Vector3 at, Quaternion rot, bool fallen)
        {
            var m = fallen ? Matrix4x4.TRS(at + Vector3.up * 0.27f, rot * Quaternion.Euler(0f, 0f, 90f), Vector3.one) : Matrix4x4.TRS(at, rot, Vector3.one);
            Piece(b, m, new Vector3(0f, 0.46f, 0f), new Vector3(0.52f, 0.06f, 0.5f), Walnut);
            Piece(fine, m, new Vector3(0f, 0.51f, 0.02f), new Vector3(0.46f, 0.05f, 0.42f), Velvet);
            foreach (float x in new[] { -0.22f, 0.22f })
                foreach (float z in new[] { -0.2f, 0.2f })
                    Piece(fine, m, new Vector3(x, 0.22f, z), new Vector3(0.05f, 0.44f, 0.05f), DarkWalnut);
            Piece(b, m, new Vector3(0f, 0.86f, -0.22f), new Vector3(0.5f, 0.7f, 0.06f), Walnut, new Vector3(-6f, 0f, 0f));
            Piece(fine, m, new Vector3(0f, 0.88f, -0.185f), new Vector3(0.36f, 0.5f, 0.02f), Velvet, new Vector3(-6f, 0f, 0f));
            Piece(fine, m, new Vector3(0f, 1.24f, -0.25f), new Vector3(0.56f, 0.06f, 0.08f), Gilt, new Vector3(-6f, 0f, 0f));
        }

        private static void ToppledBust(MeshKit.Batcher b, Vector3 at, Quaternion rot, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var m = Matrix4x4.TRS(at, rot * Quaternion.Euler(0f, 30f + R() * 60f, 0f), Vector3.one);
            Piece(b, m, new Vector3(0f, 0.21f, 0f), new Vector3(0.42f, 0.42f, 1.1f), StatueStone);
            Piece(fine, m, new Vector3(0f, 0.21f, 0.58f), new Vector3(0.52f, 0.5f, 0.08f), StatueStone);
            Piece(fine, m, new Vector3(0f, 0.21f, -0.58f), new Vector3(0.52f, 0.5f, 0.08f), StatueStone);
            var head = at + rot * new Vector3(0.6f + R() * 0.3f, 0.16f, 0.2f);
            var tilt = Quaternion.Euler(-70f + R() * 20f, R() * 360f, 0f);
            Lump(fine, head, new Vector3(0.62f, 0.32f, 0.36f), StatueStone, tilt);
            Lump(fine, head + tilt * new Vector3(0f, 0.22f, 0.02f), new Vector3(0.26f, 0.32f, 0.28f), StatueStone, tilt);
            Crown(fine, head + tilt * new Vector3(0f, 0.36f, 0f), tilt * Quaternion.Euler(14f, 0f, 0f), 0.1f);
            for (int k = 0; k < 4; k++)
                Lump(fine, at + new Vector3((R() - 0.5f) * 1.2f, 0.03f, (R() - 0.5f) * 1.2f), new Vector3(0.12f, 0.06f, 0.1f), StatueStone, Quaternion.Euler(0f, R() * 180f, 0f));
        }

        private static void Coins(Vector3 at, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var coin = MeshKit.Cylinder(0.03f, 0.03f, 0.008f, 8);
            for (int k = 0; k < 9; k++)
                fine.Add(coin, Gilt, Matrix4x4.TRS(at + new Vector3((R() - 0.5f) * 0.7f, 0.004f, (R() - 0.5f) * 0.7f), Quaternion.Euler((R() - 0.5f) * 10f, R() * 360f, 0f), Vector3.one));
            var stack = at + new Vector3((R() - 0.5f) * 0.3f, 0f, (R() - 0.5f) * 0.3f);
            for (int k = 0; k < 5; k++)
                fine.Add(coin, Gilt, Matrix4x4.TRS(stack + Vector3.up * (k * 0.0085f) + new Vector3((R() - 0.5f) * 0.008f, 0f, (R() - 0.5f) * 0.008f), Quaternion.Euler(0f, R() * 360f, 0f), Vector3.one));
        }

        private static void ThroneFloor(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            if (fallenChandelier.HasValue) FallenChandelier(fallenChandelier.Value, rng);
            fallenChandelier = null;
            Runner(room);
            int bits = Mathf.RoundToInt(room.Size.x * room.Size.y / 110f);
            for (int i = 0; i < bits; i++)
            {
                if (!FloorSpot(room, rng, 1.4f, out var at)) continue;
                switch (rng.Next(3))
                {
                    case 0: Coins(at, rng); break;
                    case 1: Goblet(at, R() * 360f, true); break;
                    default:
                        for (int k = 0; k < 5; k++)
                            Lump(fine, at + new Vector3((R() - 0.5f) * 0.8f, 0.025f, (R() - 0.5f) * 0.8f), new Vector3(0.14f, 0.05f, 0.1f), StatueStone, Quaternion.Euler(0f, R() * 180f, 0f));
                        break;
                }
            }
        }

        private static void Runner(DungeonLayout.Room room)
        {
            if (room.Kind == RoomKind.Boss || room.Special || room.Feature == RoomFeature.Gauntlet || room.Feature == RoomFeature.Pyre || room.Feature == RoomFeature.Library) return;
            for (int side = 0; side < 2; side++)
            {
                if (!room.Doors[side] || !room.Doors[side + 2]) continue;
                WallFrame(room, side, out var near, out _, out var outward);
                float length = Vector3.Distance(near, room.Center) * 2f;
                var along = -outward;
                var kind = Centrepieces.Of(room);
                float hole = kind == Centrepieces.Kind.None ? 0f : Centrepieces.Radius(kind) + 0.9f;
                var start = near + along * 0.35f;
                float t0 = 0f;
                for (float t = 0f; t <= length - 0.7f; t += 0.6f)
                {
                    var p = start + along * t;
                    bool blocked = DungeonLayout.InLowArea(room, p) || room.RaisedAt(p) > 0.05f || NearLift(room, p, 1.6f) ||
                        (DungeonLayout.PitFloor(room.Feature) && room.Hollow.Contains(new Vector2(p.x, p.z))) ||
                        (hole > 0f && new Vector2(p.x - room.Center.x, p.z - room.Center.z).magnitude < hole);
                    foreach (var f in room.FeatureSpots) if (new Vector2(f.x - p.x, f.z - p.z).magnitude < 1.4f) blocked = true;
                    if (blocked)
                    {
                        RunnerPiece(start + along * t0, start + along * (t - 0.6f));
                        t0 = t + 0.6f;
                    }
                }
                RunnerPiece(start + along * t0, start + along * (length - 0.7f));
                return;
            }
        }

        private static void RunnerPiece(Vector3 from, Vector3 to)
        {
            var dir = to - from;
            float len = Vector3.Dot(dir, dir.normalized);
            if (len < 1.2f) return;
            var rot = Quaternion.LookRotation(dir);
            var mid = (from + to) / 2f;
            fine.AddBox(mid + Vector3.up * 0.012f, new Vector3(2.4f, 0.02f, Snap(len)), Velvet, rot);
            foreach (float s in new[] { -1f, 1f })
                fine.AddBox(mid + rot * Vector3.right * (s * 1.05f) + Vector3.up * 0.024f, new Vector3(0.09f, 0.006f, Snap(len - 0.1f)), Gilt, rot);
            for (float t = -len / 2f + 0.9f; t < len / 2f - 0.6f; t += 1.6f)
                fine.AddBox(mid + rot * Vector3.forward * t + Vector3.up * 0.024f, new Vector3(0.3f, 0.006f, 0.3f), Gilt, rot * Quaternion.Euler(0f, 45f, 0f));
        }

        private static void ThroneArena(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Vector3 back, Vector3 across, Vector3 wall, float width, System.Random rng)
        {
            var c = room.Center;
            float h = room.Height;
            var inward = -back;
            var rot = Quaternion.LookRotation(inward);
            float depth = Mathf.Abs(back.x) > 0.5f ? room.Size.x : room.Size.y;
            var throne = c + back * (room.Size.y / 2f - 2.5f);
            throne.y = c.y + room.RaisedAt(throne);
            float stop = Vector3.Dot(throne - c, back) - 1.5f;
            float t0 = -depth / 2f + 0.4f, t1 = t0;
            for (float t = t0; t <= stop; t += 0.5f)
            {
                var p = c + back * t;
                if (DungeonLayout.InLowArea(room, p) || room.RaisedAt(p) > 0.05f) break;
                t1 = t;
            }
            if (t1 - t0 > 2f)
            {
                var mid = c + back * ((t0 + t1) / 2f);
                float len = t1 - t0;
                fine.AddBox(mid + Vector3.up * 0.014f, new Vector3(3.4f, 0.024f, Snap(len)), Velvet, rot);
                foreach (float s in new[] { -1f, 1f })
                {
                    fine.AddBox(mid + across * s * 1.5f + Vector3.up * 0.028f, new Vector3(0.14f, 0.006f, Snap(len - 0.1f)), Gilt, rot);
                    fine.AddBox(mid + across * s * 1.3f + Vector3.up * 0.028f, new Vector3(0.04f, 0.006f, Snap(len - 0.3f)), Gilt, rot);
                }
                for (float t = t0 + 1.2f; t < t1 - 0.8f; t += 2.2f)
                {
                    var at = c + back * t + Vector3.up * 0.028f;
                    fine.AddBox(at, new Vector3(0.5f, 0.006f, 0.5f), Gilt, rot * Quaternion.Euler(0f, 45f, 0f));
                    fine.AddBox(at + Vector3.up * 0.003f, new Vector3(0.3f, 0.006f, 0.3f), DeepVelvet, rot * Quaternion.Euler(0f, 45f, 0f));
                }
            }
            float tester = Mathf.Min(h - 2.6f, 6.6f);
            const float project = 3.7f, half = 2.7f;
            var canopy = wall + inward * (project / 2f) + Vector3.up * (tester + 0.3f);
            soft.AddBox(canopy, new Vector3(half * 2f, 0.6f, project), Velvet, rot);
            fine.AddBox(canopy + Vector3.up * 0.34f, new Vector3(half * 2f + 0.2f, 0.08f, project + 0.1f), Gilt, rot);
            fine.AddBox(wall + inward * project + Vector3.up * (tester - 0.02f), new Vector3(half * 2f + 0.06f, 0.08f, 0.08f), Gilt, rot);
            for (float a = -half + 0.15f; a <= half - 0.1f; a += 0.3f)
                fine.AddBox(wall + inward * (project + 0.02f) + across * a + Vector3.up * (tester - 0.16f), new Vector3(0.06f, 0.22f, 0.06f), Gilt, rot);
            foreach (float s in new[] { -1f, 1f })
                for (float d = 0.2f; d < project; d += 0.3f)
                    fine.AddBox(wall + inward * d + across * s * (half + 0.02f) + Vector3.up * (tester - 0.16f), new Vector3(0.06f, 0.22f, 0.06f), Gilt, rot);
            Crown(fine, wall + inward * (project - 0.4f) + Vector3.up * (tester + 0.62f), rot, 0.42f);
            soft.AddBox(wall + inward * 0.04f + Vector3.up * (tester / 2f), new Vector3(half * 2f - 0.2f, tester, 0.06f), DeepVelvet, rot);
            var sun = wall + inward * 0.09f + Vector3.up * Mathf.Min(tester - 1.5f, 4.8f);
            fine.Add(MeshKit.Cylinder(0.6f, 0.6f, 0.05f, 16), Gilt, Matrix4x4.TRS(sun, Quaternion.FromToRotation(Vector3.up, inward), Vector3.one));
            for (int k = 0; k < 16; k++)
            {
                float a = k * 22.5f;
                var dir = rot * (Quaternion.Euler(0f, 0f, a) * Vector3.up);
                fine.AddBox(sun + dir * (k % 2 == 0 ? 1.05f : 0.9f), new Vector3(0.09f, k % 2 == 0 ? 0.9f : 0.6f, 0.03f), Gilt, rot * Quaternion.Euler(0f, 0f, a));
            }
            Crown(fine, sun + inward * 0.06f + Vector3.down * 0.15f, rot * Quaternion.Euler(-90f, 0f, 0f), 0.3f);
            fine.AddBox(sun + inward * 0.08f + Vector3.up * 0.1f, new Vector3(0.08f, 1.4f, 0.02f), Mat.Dark, rot * Quaternion.Euler(0f, 0f, 24f));
            foreach (float s in new[] { -1f, 1f })
            {
                var drape = wall + inward * (project - 0.15f) + across * s * (half - 0.35f);
                float upper = tester - 1.9f;
                soft.AddBox(drape + Vector3.up * (1.9f + upper / 2f), new Vector3(0.75f, upper, 0.22f), Velvet, rot);
                for (int f = -1; f <= 1; f++)
                    fine.AddBox(drape + across * (f * 0.22f) + inward * 0.12f + Vector3.up * (1.9f + upper / 2f), new Vector3(0.06f, upper, 0.05f), DeepVelvet, rot);
                fine.AddBox(drape + Vector3.up * 1.9f + inward * 0.02f, new Vector3(0.55f, 0.12f, 0.3f), Gilt, rot);
                var flare = drape + across * s * 0.3f + Vector3.up * 0.95f;
                soft.AddBox(flare, new Vector3(1.05f, 1.9f, 0.24f), Velvet, rot * Quaternion.Euler(0f, 0f, -s * 9f));
                for (int f = -1; f <= 1; f++)
                    fine.AddBox(flare + rot * (Quaternion.Euler(0f, 0f, -s * 9f) * new Vector3(f * 0.3f, 0f, 0.13f)), new Vector3(0.07f, 1.86f, 0.05f), DeepVelvet, rot * Quaternion.Euler(0f, 0f, -s * 9f));
                foreach (float k in new[] { -1f, 1f })
                    fine.Add(MeshKit.Cylinder(0.04f, 0.02f, 0.35f, 6), Gilt, Matrix4x4.TRS(drape + inward * 0.18f + across * k * 0.12f + Vector3.up * 1.84f, Quaternion.Euler(180f, 0f, 0f), Vector3.one));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                int sideIdx = SideFacing(across * s);
                foreach (float f in new[] { -0.22f, 0.18f })
                {
                    float t = depth * f;
                    float along = Vector3.Dot(back * t, Mathf.Abs(back.x) > 0.5f ? Vector3.right : Vector3.forward);
                    if (!WallFree(room, sideIdx, along, 1.2f, 0f, 4.2f)) continue;
                    var at = c + across * s * (width / 2f - 1.25f) + back * t;
                    if (DungeonLayout.InLowArea(room, at) || room.RaisedAt(at) > 0.05f) continue;
                    HeadlessKing(b, at, Quaternion.LookRotation(-across * s), rng);
                }
            }
        }

        private static void HeadlessKing(MeshKit.Batcher b, Vector3 at, Quaternion rot, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var fwd = rot * Vector3.forward;
            var right = rot * Vector3.right;
            b.AddBox(at + Vector3.up * 0.55f, new Vector3(1.3f, 1.1f, 1.3f), StatueStone, rot);
            fine.AddBox(at + Vector3.up * 1.16f, new Vector3(1.46f, 0.12f, 1.46f), StatueStone, rot);
            fine.AddBox(at + Vector3.up * 0.06f, new Vector3(1.46f, 0.12f, 1.46f), StatueStone, rot);
            fine.AddBox(at + fwd * 0.656f + Vector3.up * 0.62f, new Vector3(0.8f, 0.36f, 0.012f), Groove, rot);
            var body = at + Vector3.up * 1.22f;
            b.Add(MeshKit.Cylinder(0.6f, 0.34f, 2f, 10), StatueStone, Matrix4x4.TRS(body, rot, Vector3.one));
            soft.AddBox(body - fwd * 0.3f + Vector3.up * 1.05f, new Vector3(1.05f, 2.1f, 0.12f), StatueStone, rot * Quaternion.Euler(-4f, 0f, 0f));
            fine.AddBox(body + Vector3.up * 2.08f, new Vector3(1.1f, 0.34f, 0.5f), StatueStone, rot);
            fine.Add(MeshKit.Cylinder(0.15f, 0.13f, 0.14f, 8), StatueStone, Matrix4x4.TRS(body + Vector3.up * 2.25f, rot, Vector3.one));
            Lump(fine, body + Vector3.up * 2.39f, new Vector3(0.3f, 0.06f, 0.28f), Groove, rot);
            foreach (float s in new[] { -1f, 1f })
            {
                var shoulder = body + Vector3.up * 2.05f + right * s * 0.48f;
                var hand = body + Vector3.up * 1.32f + fwd * 0.42f + right * s * 0.07f;
                var dir = hand - shoulder;
                fine.AddBox((shoulder + hand) / 2f, new Vector3(0.17f, 0.17f, dir.magnitude), StatueStone, Quaternion.LookRotation(dir));
            }
            var grip = body + Vector3.up * 1.32f + fwd * 0.48f;
            fine.Add(MeshKit.Ball(0.07f, 6, 4), StatueStone, Matrix4x4.TRS(grip + Vector3.up * 0.2f, Quaternion.identity, Vector3.one));
            fine.AddBox(grip + Vector3.up * 0.06f, new Vector3(0.05f, 0.26f, 0.05f), StatueStone, rot);
            fine.AddBox(grip - Vector3.up * 0.08f, new Vector3(0.5f, 0.06f, 0.07f), StatueStone, rot);
            fine.AddBox(grip - Vector3.up * 0.75f, new Vector3(0.12f, 1.3f, 0.035f), StatueStone, rot);
            var head = at + fwd * (1.05f + R() * 0.4f) + right * ((R() - 0.5f) * 0.9f) + Vector3.up * 0.18f;
            var tilt = Quaternion.Euler(-60f - R() * 30f, R() * 360f, 0f);
            Lump(b, head, new Vector3(0.36f, 0.42f, 0.38f), StatueStone, tilt);
            Crown(fine, head + tilt * new Vector3(0f, 0.17f, 0f), tilt, 0.17f);
            for (int k = 0; k < 5; k++)
                Lump(fine, at + fwd * (0.8f + R() * 0.6f) + right * ((R() - 0.5f) * 1.4f) + Vector3.up * 0.03f, new Vector3(0.14f, 0.07f, 0.12f), StatueStone, Quaternion.Euler(0f, R() * 180f, 0f));
        }
    }
}
