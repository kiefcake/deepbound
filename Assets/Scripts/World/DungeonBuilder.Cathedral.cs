using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        public const float PlinthDepth = 0.12f, PlinthTop = 0.5f;
        private static readonly Color[] GlassColours = { new Color(0.72f, 0.07f, 0.06f), new Color(0.92f, 0.45f, 0.1f), new Color(0.14f, 0.2f, 0.62f), new Color(0.38f, 0.1f, 0.45f), new Color(0.78f, 0.62f, 0.22f) };
        private static readonly string Lead = Tinted(Mat.Steel, new Color(0.16f, 0.16f, 0.18f)), Bronze = Tinted(Mat.Gold, new Color(0.42f, 0.3f, 0.18f)), SaintStone = Tinted(Mat.Marble, new Color(0.5f, 0.48f, 0.46f)),
            Soot = Tinted(Mat.StoneWall, new Color(0.3f, 0.29f, 0.29f)), AltarCloth = Tinted(Mat.Cloth, new Color(0.26f, 0.05f, 0.12f)), Parchment = Tinted(Mat.Cloth, new Color(0.72f, 0.64f, 0.48f)),
            PewWood = Tinted(Mat.Wood, new Color(0.24f, 0.16f, 0.11f)), Ashes = Tinted(Mat.Rubble, new Color(0.16f, 0.15f, 0.14f));
        private static DungeonLayout.Room vaultRoom;
        private static Vector3 vaultRun, vaultAcross;
        private static float vaultSpan, vaultWide, vaultSpring, vaultRise;
        private static int vaultBays;

        private static Mesh BellMesh => MeshKit.Lathe("kitBell", new[] { new Vector2(0f, 0.03f), new Vector2(0.5f, 0f), new Vector2(0.47f, 0.1f), new Vector2(0.36f, 0.3f), new Vector2(0.31f, 0.65f), new Vector2(0.27f, 0.86f), new Vector2(0.16f, 0.97f), new Vector2(0f, 1f) }, 12);

        private static Mesh CenserMesh => MeshKit.Lathe("kitCenser", new[] { new Vector2(0f, 0f), new Vector2(0.08f, 0.01f), new Vector2(0.13f, 0.07f), new Vector2(0.12f, 0.17f), new Vector2(0.1f, 0.2f), new Vector2(0.06f, 0.3f), new Vector2(0.02f, 0.36f), new Vector2(0f, 0.37f) }, 8);

        private static void PlinthCourse(DungeonLayout.Room room, MeshKit.Batcher b)
        {
            if (!PlainWalls(room.Feature)) return;
            AlongWalls(room, 0f, PlinthTop + 0.1f, (mid, tangent, outward, len) => PlinthRun(b, mid, tangent, outward, len));
        }

        private static void PlinthRun(MeshKit.Batcher b, Vector3 face, Vector3 tangent, Vector3 outward, float len)
        {
            float l = Snap(len);
            b.AddBox(face - outward * (PlinthDepth / 2f) + Vector3.up * (PlinthTop / 2f), Span(tangent, l, PlinthTop, PlinthDepth), Mat.StoneWall);
            fine.AddBox(face - outward * PlinthDepth + Vector3.up * PlinthTop, Span(tangent, l, 0.1f, 0.1f), Mat.StoneWall, Quaternion.AngleAxis(45f, tangent));
            fine.AddBox(face - outward * (PlinthDepth + 0.02f) + Vector3.up * 0.07f, Span(tangent, l, 0.14f, 0.06f), Mat.StoneWall);
        }

        private static float PointedHalf(float y, float rise, float half)
        {
            if (y <= 0f) return half;
            if (y >= rise) return 0f;
            float lo = 0f, hi = 1f;
            for (int k = 0; k < 14; k++)
            {
                float m = (lo + hi) / 2f;
                if (PointedRise(m) > y / rise) lo = m;
                else hi = m;
            }
            return lo * half;
        }

        private static void PointedPanel(Vector3 floor, Vector3 inward, Vector3 tangent, float half, float spring, float rise, float depth, string mat, int slices = 5)
        {
            var rot = Quaternion.LookRotation(inward);
            for (int s = 0; s < slices; s++)
            {
                float y = (s + 0.5f) / slices * rise, hw = PointedHalf(y, rise, half);
                if (hw < 0.02f) continue;
                fine.AddBox(floor + Vector3.up * (spring + y), new Vector3(Snap(hw * 2f), Snap(rise / slices + 0.01f), depth), mat, rot);
            }
        }

        private static void CathedralCeiling(DungeonLayout.Room room, MeshKit.Batcher b, System.Random rng)
        {
            vaultRoom = null;
            if (!Vaulted(room)) return;
            var c = room.Center;
            float h = room.Height;
            bool xLong = room.Size.x >= room.Size.y;
            if (room.Kind == RoomKind.Boss)
                for (int s = 0; s < 4; s++)
                    if (room.Doors[s]) xLong = DungeonLayout.Dir[s].x != 0;
            var run = xLong ? Vector3.right : Vector3.forward;
            var across = xLong ? Vector3.forward : Vector3.right;
            float span = xLong ? room.Size.x : room.Size.y, wide = xLong ? room.Size.y : room.Size.x;
            float spring = Mathf.Max(h * 0.55f, 4.9f, SpringFloor(room)), rise = h - 0.15f - spring;
            int bays = Mathf.Max(1, 2 * Mathf.RoundToInt((span / 5f - 1f) / 2f) + 1);
            float bay = span / bays, a = bay / 2f, half = wide / 2f;
            if (h < 7f || rise < 1.6f)
            {
                FlatRibs(room, run, across, span, wide, bays);
                return;
            }
            vaultRoom = room;
            vaultRun = run;
            vaultAcross = across;
            vaultSpan = span;
            vaultWide = wide;
            vaultSpring = spring;
            vaultRise = rise;
            vaultBays = bays;
            System.Func<Vector3, bool> hole = p => NearShaft(p, 0.2f) || InLiftShaft(room, p, 0.15f);
            for (int i = 0; i < bays; i++)
            {
                var mid = c + run * (-span / 2f + (i + 0.5f) * bay);
                var web = VaultWeb(mid, run, across, a, half, spring, rise, 14, hole);
                transientMeshes.Add(web);
                fine.Add(web, Mat.StoneWall, Matrix4x4.identity);
                foreach (float d in new[] { -1f, 1f })
                {
                    var diag = (run * a + across * (d * half)).normalized;
                    RibAlong(fine, s => { float u = -1f + 2f * s; return mid + run * (u * a) + across * (d * u * half) + Vector3.up * (spring + rise * PointedRise(Mathf.Abs(u))); }, 16, Vector3.Cross(Vector3.up, diag), 0.22f, 0.22f, Mat.StoneWall, hole);
                    float v = d * (half - 0.12f);
                    RibAlong(fine, s => { float u = -1f + 2f * s; return mid + run * (u * a) + across * v + Vector3.up * (spring + rise * PointedRise(Mathf.Abs(u))); }, 12, across, 0.18f, 0.2f, Mat.StoneWall, hole);
                }
                var crown = mid + Vector3.up * (spring + rise);
                if (!RectOpen(room, crown, a, 0.15f, 0.2f)) fine.AddBox(crown + Vector3.down * 0.09f, Span(run, Snap(bay), 0.18f, 0.2f), Mat.StoneWall);
                if (!hole(crown))
                {
                    fine.Add(MeshKit.Ball(0.3f, 10, 6), Bronze, Matrix4x4.TRS(crown + Vector3.down * 0.16f, Quaternion.identity, new Vector3(1f, 0.55f, 1f)));
                    for (int k = 0; k < 4; k++)
                    {
                        var leaf = Quaternion.Euler(0f, 45f + k * 90f, 0f) * Vector3.forward;
                        Lump(fine, crown + Vector3.down * 0.13f + leaf * 0.32f, new Vector3(0.18f, 0.08f, 0.34f), Bronze, Quaternion.LookRotation(leaf));
                    }
                }
            }
            for (int i = 0; i <= bays; i++)
            {
                bool end = i == 0 || i == bays;
                float t = -span / 2f + i * bay + (i == 0 ? 0.12f : i == bays ? -0.12f : 0f);
                var line = c + run * t;
                RibAlong(fine, s => { float v = -1f + 2f * s; return line + across * (v * half) + Vector3.up * (spring + rise * PointedRise(Mathf.Abs(v))); }, 16, run, end ? 0.2f : 0.32f, end ? 0.2f : 0.3f, Mat.StoneWall, hole);
            }
            AlongWalls(room, spring - 0.2f, spring + 0.05f, (m, tangent, outward, len) => fine.AddBox(m - outward * 0.07f + Vector3.up * (spring - 0.08f), Span(tangent, Snap(len), 0.14f, 0.14f), Mat.StoneWall), 1.25f, 99f);
            for (int i = 1; i < bays; i++)
            {
                float t = -span / 2f + i * bay;
                foreach (float sgn in new[] { -1f, 1f })
                {
                    int side = SideFacing(across * sgn);
                    var foot = c + run * t + across * (sgn * half);
                    var inward = -across * sgn;
                    if (room.Balconies.Contains(side)) continue;
                    var probe = foot + inward * 0.5f;
                    bool footing = !DungeonLayout.InLowArea(room, probe) && room.RaisedAt(probe) < 0.05f && !OnDeckOrRamp(room, probe, 0.3f);
                    if (footing && WallFree(room, side, t, 0.5f, 0f, spring) && !TorchNear(room, side, t, 0.8f) && !BayNear(room, side, t, 1.8f)) VaultShaft(b, foot, inward, spring);
                    else if (!BayNear(room, side, t, 1.4f) && WallFree(room, side, t, 0.4f, spring - 1.3f, spring)) Corbel(foot, inward, spring - 0.05f);
                }
            }
            if (rise >= 2.6f)
                for (int i = 0; i < bays; i++)
                {
                    float t = -span / 2f + (i + 0.5f) * bay;
                    float w = Mathf.Min(1f, bay * 0.22f), head = w * 0.9f, bottom = spring + 0.3f;
                    float straight = Mathf.Min(spring + rise * PointedRise((w / 2f + 0.25f) / a) - 0.3f, spring + rise - 0.45f - head) - bottom;
                    if (straight < 0.6f) continue;
                    foreach (float sgn in new[] { -1f, 1f })
                    {
                        int side = SideFacing(across * sgn);
                        if (room.Balconies.Contains(side) || room.Doors[side] && Mathf.Abs(t) < DungeonLayout.CorridorWidth / 2f + 1.3f || !WallFree(room, side, t, w / 2f + 0.3f, bottom, bottom + straight + head)) continue;
                        Lancet(c + run * t + across * (sgn * half), -across * sgn, bottom, w, straight, head, rng);
                    }
                }
            bool hall = room.Feature == RoomFeature.GreatHall || room.Feature == RoomFeature.Belfry || Centrepieces.Of(room) == Centrepieces.Kind.Bell;
            if (h >= 9f && bays >= 3 && !hall)
                foreach (int i in new[] { 0, bays - 1 })
                {
                    var crown = c + run * (-span / 2f + (i + 0.5f) * bay) + Vector3.up * (spring + rise);
                    if (hole(crown) || NearShaft(crown, 2f) || NearLift(room, crown, 2.5f) || new Vector2(crown.x - c.x, crown.z - c.z).magnitude < 4f) continue;
                    Corona(crown + Vector3.down * 0.2f, c.y + Mathf.Max(4.6f, spring - 0.4f), rng);
                }
        }

        private static float CeilingAt(DungeonLayout.Room room, Vector3 p)
        {
            if (room != vaultRoom) return room.Center.y + room.Height;
            var d = p - room.Center;
            float bay = vaultSpan / vaultBays, t = Vector3.Dot(d, vaultRun) + vaultSpan / 2f;
            int i = Mathf.Clamp(Mathf.FloorToInt(t / bay), 0, vaultBays - 1);
            float u = (t - (i + 0.5f) * bay) / (bay / 2f), v = Vector3.Dot(d, vaultAcross) / (vaultWide / 2f);
            return room.Center.y + vaultSpring + vaultRise * Mathf.Max(PointedRise(Mathf.Abs(u)), PointedRise(Mathf.Abs(v)));
        }

        private static float PillarHeight(DungeonLayout.Room room, Vector3 at) => Snap(CeilingAt(room, at) - room.Center.y);

        private static Mesh VaultWeb(Vector3 mid, Vector3 run, Vector3 across, float a, float half, float spring, float rise, int n, System.Func<Vector3, bool> hole)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float Coord(int i) => -1f + 2f * i / n;
            Vector3 At(float u, float v) => mid + run * (u * a) + across * (v * half) + Vector3.up * (spring + rise * Mathf.Max(PointedRise(Mathf.Abs(u)), PointedRise(Mathf.Abs(v))));
            Vector3 Normal(float u, float v, bool byU)
            {
                const float e = 0.004f;
                float t = byU ? u : v, scale = byU ? a : half;
                float slope = (PointedRise(Mathf.Abs(Mathf.Clamp(t + e, -1f, 1f))) - PointedRise(Mathf.Abs(Mathf.Clamp(t - e, -1f, 1f)))) * rise / (2f * e * scale);
                return ((byU ? run : across) * slope - Vector3.up).normalized;
            }
            void Tri((float u, float v) p, (float u, float v) q, (float u, float v) r)
            {
                Vector3 A = At(p.u, p.v), B = At(q.u, q.v), C = At(r.u, r.v);
                var centroid = (A + B + C) / 3f;
                if (hole(centroid)) return;
                var flat = Vector3.Cross(B - A, C - A);
                if (flat.y > 0f)
                {
                    (q, r) = (r, q);
                    (B, C) = (C, B);
                    flat = -flat;
                }
                flat.Normalize();
                float cu = (p.u + q.u + r.u) / 3f, cv = (p.v + q.v + r.v) / 3f;
                bool byU = Mathf.Abs(cu) < Mathf.Abs(cv);
                int start = verts.Count;
                void Corner((float u, float v) k, Vector3 pos)
                {
                    verts.Add(pos);
                    normals.Add(Normal(k.u, k.v, byU));
                    if (Mathf.Abs(flat.y) > 0.55f) uvs.Add(new Vector2(pos.x, pos.z) * MeshKit.UvPerMetre);
                    else if (Mathf.Abs(Vector3.Dot(flat, run)) >= Mathf.Abs(Vector3.Dot(flat, across))) uvs.Add(new Vector2(Vector3.Dot(pos, across), pos.y) * MeshKit.UvPerMetre);
                    else uvs.Add(new Vector2(Vector3.Dot(pos, run), pos.y) * MeshKit.UvPerMetre);
                }
                Corner(p, A);
                Corner(q, B);
                Corner(r, C);
                tris.Add(start);
                tris.Add(start + 1);
                tris.Add(start + 2);
            }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    var p00 = (Coord(i), Coord(j));
                    var p10 = (Coord(i + 1), Coord(j));
                    var p01 = (Coord(i), Coord(j + 1));
                    var p11 = (Coord(i + 1), Coord(j + 1));
                    if (i + j == n - 1)
                    {
                        Tri(p00, p10, p01);
                        Tri(p10, p11, p01);
                    }
                    else
                    {
                        Tri(p00, p10, p11);
                        Tri(p00, p11, p01);
                    }
                }
            var mesh = new Mesh { name = "VaultWeb" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void FlatRibs(DungeonLayout.Room room, Vector3 run, Vector3 across, float span, float wide, int bays)
        {
            var c = room.Center;
            float h = room.Height, bay = span / bays;
            for (int i = 1; i < bays; i++)
            {
                float t = -span / 2f + i * bay;
                var line = c + run * t + Vector3.up * (h - 0.22f);
                if (RectOpen(room, line, Mathf.Abs(across.x) * wide / 2f + Mathf.Abs(run.x) * 0.2f, Mathf.Abs(across.z) * wide / 2f + Mathf.Abs(run.z) * 0.2f, 0.1f)) continue;
                soft.AddBox(line, Span(across, Snap(wide), 0.44f, 0.36f), Mat.StoneWall);
                foreach (float sgn in new[] { -1f, 1f })
                {
                    int side = SideFacing(across * sgn);
                    if (room.Balconies.Contains(side) || !WallFree(room, side, t, 0.4f, h - 1.4f, h)) continue;
                    Corbel(c + run * t + across * (sgn * wide / 2f), -across * sgn, h - 0.44f);
                }
            }
        }

        private static void VaultShaft(MeshKit.Batcher b, Vector3 foot, Vector3 inward, float spring)
        {
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            float top = spring - 0.3f, length = top - PlinthTop;
            b.AddBox(foot + inward * 0.2f + Vector3.up * (PlinthTop + 0.12f), new Vector3(0.66f, 0.24f, 0.4f), Mat.StoneWall, rot);
            b.Add(MeshKit.Cylinder(0.14f, 0.13f, 1f, 8), Mat.StoneWall, Matrix4x4.TRS(foot + inward * 0.2f + Vector3.up * PlinthTop, Quaternion.identity, new Vector3(1f, length, 1f)));
            foreach (float s in new[] { -1f, 1f })
                fine.Add(MeshKit.Cylinder(0.09f, 0.085f, 1f, 6), Mat.StoneWall, Matrix4x4.TRS(foot + inward * 0.11f + tangent * s * 0.21f + Vector3.up * PlinthTop, Quaternion.identity, new Vector3(1f, length, 1f)));
            fine.AddBox(foot + inward * 0.17f + Vector3.up * (top + 0.1f), new Vector3(0.66f, 0.2f, 0.4f), Mat.StoneWall, rot);
            fine.AddBox(foot + inward * 0.19f + Vector3.up * (top + 0.24f), new Vector3(0.74f, 0.08f, 0.46f), Mat.StoneWall, rot);
            for (int k = -1; k <= 1; k++)
                Lump(fine, foot + inward * 0.34f + tangent * (k * 0.2f) + Vector3.up * (top + 0.08f), new Vector3(0.16f, 0.16f, 0.1f), Mat.StoneWall, rot * Quaternion.Euler(-20f, 0f, 0f));
        }

        private static void Corbel(Vector3 foot, Vector3 inward, float top)
        {
            var rot = Quaternion.LookRotation(inward);
            fine.AddBox(foot + inward * 0.22f + Vector3.up * (top - 0.1f), new Vector3(0.5f, 0.2f, 0.44f), Mat.StoneWall, rot);
            fine.AddBox(foot + inward * 0.16f + Vector3.up * (top - 0.32f), new Vector3(0.38f, 0.24f, 0.32f), Mat.StoneWall, rot);
            var head = foot + inward * 0.2f + Vector3.up * (top - 0.58f);
            Lump(fine, head, new Vector3(0.26f, 0.3f, 0.24f), Mat.StoneWall, rot);
            foreach (float s in new[] { -1f, 1f })
                fine.AddBox(head + inward * 0.11f + rot * Vector3.right * (s * 0.06f) + Vector3.up * 0.04f, new Vector3(0.05f, 0.035f, 0.02f), Mat.Dark, rot);
            fine.AddBox(head + inward * 0.11f + Vector3.down * 0.07f, new Vector3(0.09f, 0.05f, 0.02f), Mat.Dark, rot);
        }

        private static void Lancet(Vector3 face, Vector3 inward, float bottom, float width, float straight, float head, System.Random rng)
        {
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            var plane = face + inward * 0.03f;
            int cols = width > 0.75f ? 3 : 2, rows = Mathf.Max(2, Mathf.RoundToInt(straight / 0.42f));
            float pw = width / cols, ph = straight / rows;
            for (int r = 0; r < rows; r++)
                for (int k = 0; k < cols; k++)
                {
                    var col = GlassColours[rng.Next(GlassColours.Length)];
                    var at = plane + tangent * (-width / 2f + (k + 0.5f) * pw) + Vector3.up * (bottom + (r + 0.5f) * ph);
                    Glow(MeshKit.Box(Vector3.one), Matrix4x4.TRS(at, rot, new Vector3(pw, ph, 0.02f)), col, col * 0.85f);
                }
            const int slices = 4;
            for (int s = 0; s < slices; s++)
            {
                float y = (s + 0.5f) / slices * head, hw = PointedHalf(y, head, width / 2f);
                var col = GlassColours[rng.Next(GlassColours.Length)];
                Glow(MeshKit.Box(Vector3.one), Matrix4x4.TRS(plane + Vector3.up * (bottom + straight + y), rot, new Vector3(hw * 2f, head / slices + 0.01f, 0.02f)), col, col * 0.85f);
            }
            for (int k = 1; k < cols; k++)
                fine.AddBox(plane + inward * 0.012f + tangent * (-width / 2f + k * pw) + Vector3.up * (bottom + straight / 2f), new Vector3(0.025f, Snap(straight), 0.012f), Lead, rot);
            for (int r = 1; r <= rows; r++)
                fine.AddBox(plane + inward * 0.012f + Vector3.up * (bottom + r * ph), new Vector3(Snap(width), 0.025f, 0.012f), Lead, rot);
            foreach (float s in new[] { -1f, 1f })
                fine.AddBox(face + inward * 0.08f + tangent * s * (width / 2f + 0.07f) + Vector3.up * (bottom + straight / 2f), new Vector3(0.14f, Snap(straight), 0.16f), Mat.StoneWall, rot);
            PointedArch(fine, face + inward * 0.08f, tangent, width, bottom + straight, head, 0.16f, 0.13f, Mat.StoneWall, 5);
            fine.AddBox(face + inward * 0.12f + Vector3.up * (bottom - 0.05f), new Vector3(Snap(width + 0.36f), 0.1f, 0.24f), Mat.StoneWall, rot);
        }

        private static void CathedralBay(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 foot, Vector3 inward, int index, System.Random rng)
        {
            var face = foot - inward * 0.17f;
            switch (index % 3)
            {
                case 0: LancetPair(room, b, face, inward, rng); break;
                case 1: SaintNiche(room, b, face, inward, rng); break;
                default: WallTomb(room, b, face, inward); break;
            }
        }

        private static void LancetPair(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 face, Vector3 inward, System.Random rng)
        {
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            const float w = 0.6f, gap = 0.34f, bottom = 1.35f, head = 0.6f;
            float straight = Mathf.Min(2.1f, room.Height - bottom - head - 1.1f);
            if (straight < 1f)
            {
                SaintNiche(room, b, face, inward, rng);
                return;
            }
            foreach (float s in new[] { -1f, 1f })
                Lancet(face + tangent * s * (w / 2f + gap / 2f), inward, bottom, w, straight, head, rng);
            float top = bottom + straight;
            PointedArch(fine, face + inward * 0.17f, tangent, w * 2f + gap + 0.5f, top, head + 0.45f, 0.08f, 0.1f, Mat.StoneWall, 6);
            fine.AddBox(face + inward * 0.14f + Vector3.up * (bottom - 0.12f), new Vector3(w * 2f + gap + 0.6f, 0.12f, 0.3f), Mat.StoneWall, rot);
            foreach (float s in new[] { -1f, 1f })
                Lump(fine, face + inward * 0.2f + tangent * s * (w + gap / 2f + 0.3f) + Vector3.up * (top - 0.05f), new Vector3(0.18f, 0.2f, 0.16f), Mat.StoneWall, rot);
            var oculus = face + inward * 0.03f + Vector3.up * (top + head + 0.2f);
            var col = GlassColours[rng.Next(GlassColours.Length)];
            Glow(MeshKit.Ball(0.5f, 10, 4), Matrix4x4.TRS(oculus, rot, new Vector3(0.3f, 0.3f, 0.03f)), col, col * 0.85f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f;
                fine.AddBox(oculus + inward * 0.04f + rot * (Quaternion.Euler(0f, 0f, a) * Vector3.up) * 0.19f, new Vector3(0.12f, 0.07f, 0.08f), Mat.StoneWall, rot * Quaternion.Euler(0f, 0f, a));
            }
        }

        private static void SaintNiche(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 face, Vector3 inward, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            const float hw = 0.62f, shelf = 0.95f, rise = 0.8f;
            float spring = Mathf.Min(3.05f, room.Height - rise - 0.7f);
            if (spring < 2.4f) return;
            b.AddBox(face + inward * 0.22f + Vector3.up * (shelf - 0.08f), new Vector3(1.4f, 0.16f, 0.44f), Mat.StoneWall, rot);
            fine.AddBox(face + inward * 0.14f + Vector3.up * (shelf - 0.34f), new Vector3(0.7f, 0.36f, 0.28f), Mat.StoneWall, rot);
            fine.AddBox(face + inward * 0.08f + Vector3.up * (shelf - 0.62f), new Vector3(0.36f, 0.2f, 0.16f), Mat.StoneWall, rot);
            fine.AddBox(face + inward * 0.012f + Vector3.up * ((shelf + spring) / 2f), new Vector3(hw * 2f, Snap(spring - shelf), 0.02f), Soot, rot);
            PointedPanel(face + inward * 0.012f, inward, tangent, hw, spring, rise, 0.02f, Soot);
            foreach (float s in new[] { -1f, 1f })
            {
                fine.Add(MeshKit.Cylinder(0.07f, 0.06f, 1f, 6), Mat.StoneWall, Matrix4x4.TRS(face + inward * 0.1f + tangent * s * (hw + 0.07f) + Vector3.up * shelf, Quaternion.identity, new Vector3(1f, spring - shelf, 1f)));
                fine.AddBox(face + inward * 0.1f + tangent * s * (hw + 0.07f) + Vector3.up * (spring - 0.04f), new Vector3(0.2f, 0.1f, 0.2f), Mat.StoneWall, rot);
            }
            PointedArch(fine, face + inward * 0.1f, tangent, hw * 2f, spring, rise, 0.2f, 0.14f, Mat.StoneWall, 5);
            fine.Add(MeshKit.Cylinder(0.08f, 0.01f, 0.45f, 4), Mat.StoneWall, Matrix4x4.TRS(face + inward * 0.12f + Vector3.up * (spring + rise + 0.1f), Quaternion.identity, Vector3.one));
            Saint(b, face + inward * 0.24f + Vector3.up * shelf, rot, Mathf.Min(1.8f, spring + rise * 0.5f - shelf - 0.1f));
            foreach (float x in new[] { -0.52f, -0.4f, -0.27f, 0.3f, 0.44f, 0.55f })
            {
                if (R() < 0.25f) continue;
                Candle(fine, face + inward * (0.34f + R() * 0.07f) + tangent * x + Vector3.up * shelf, 0.06f + R() * 0.16f, 0.024f);
            }
            for (int k = 0; k < 3; k++)
                Block(fine, face + inward * 0.446f + tangent * ((R() - 0.5f) * 1.1f) + Vector3.up * (shelf - 0.14f), new Vector3(0.025f, 0.1f + R() * 0.14f, 0.012f), Wax, rot);
        }

        private static void Saint(MeshKit.Batcher b, Vector3 at, Quaternion rot, float height)
        {
            float k = height / 1.8f;
            var fwd = rot * Vector3.forward;
            var right = rot * Vector3.right;
            b.Add(MeshKit.Cylinder(0.3f, 0.2f, 1.25f, 10), SaintStone, Matrix4x4.TRS(at, rot, Vector3.one * k));
            Lump(fine, at + Vector3.up * (1.3f * k), new Vector3(0.5f, 0.36f, 0.34f) * k, SaintStone, rot);
            Lump(fine, at + Vector3.up * (1.58f * k) - fwd * (0.04f * k), new Vector3(0.3f, 0.36f, 0.3f) * k, SaintStone, rot * Quaternion.Euler(10f, 0f, 0f));
            Lump(fine, at + Vector3.up * (1.55f * k) + fwd * (0.05f * k), new Vector3(0.2f, 0.25f, 0.22f) * k, SaintStone, rot * Quaternion.Euler(18f, 0f, 0f));
            Lump(fine, at + Vector3.up * (1.12f * k) + fwd * (0.2f * k), new Vector3(0.17f, 0.15f, 0.13f) * k, SaintStone, rot);
            fine.Add(BellMesh, Bronze, Matrix4x4.TRS(at + Vector3.up * (0.9f * k) + fwd * (0.25f * k), rot, Vector3.one * (0.17f * k)));
            for (int f = -1; f <= 1; f++)
                fine.AddBox(at + fwd * (0.21f * k) + right * (f * 0.09f * k) + Vector3.up * (0.5f * k), new Vector3(0.04f, 0.9f, 0.04f) * k, SaintStone, rot * Quaternion.Euler(-6f, 0f, 0f));
        }

        private static void WallTomb(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 face, Vector3 inward)
        {
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            const float len = 2.3f, deep = 0.95f, tall = 0.9f;
            var chest = face + inward * (deep / 2f + 0.02f);
            b.AddBox(chest + Vector3.up * (tall / 2f), new Vector3(len, tall, deep), Mat.StoneWall, rot);
            fine.AddBox(chest + Vector3.up * (tall + 0.06f), new Vector3(len + 0.14f, 0.12f, deep + 0.12f), Mat.StoneWall, rot);
            fine.AddBox(chest + Vector3.up * 0.06f, new Vector3(len + 0.1f, 0.12f, deep + 0.08f), Mat.StoneWall, rot);
            for (int k = -1; k <= 1; k++)
            {
                var panel = chest + inward * (deep / 2f + 0.006f) + tangent * (k * 0.72f) + Vector3.up * (tall * 0.5f);
                fine.AddBox(panel, new Vector3(0.56f, 0.48f, 0.012f), Soot, rot);
                fine.AddBox(panel + inward * 0.008f, new Vector3(0.22f, 0.22f, 0.012f), Mat.StoneWall, rot * Quaternion.Euler(0f, 0f, 45f));
            }
            var lie = Quaternion.LookRotation(tangent);
            var bed = chest + Vector3.up * (tall + 0.12f);
            fine.AddBox(bed - tangent * 0.82f + Vector3.up * 0.06f, new Vector3(0.42f, 0.12f, 0.3f), SaintStone, lie);
            Lump(fine, bed - tangent * 0.8f + Vector3.up * 0.2f, new Vector3(0.22f, 0.2f, 0.26f), SaintStone, lie);
            fine.AddBox(bed + tangent * 0.05f + Vector3.up * 0.13f, new Vector3(0.44f, 0.26f, 1.3f), SaintStone, lie);
            Lump(fine, bed - tangent * 0.25f + Vector3.up * 0.3f, new Vector3(0.14f, 0.12f, 0.16f), SaintStone, lie);
            fine.AddBox(bed + tangent * 0.15f + Vector3.up * 0.28f, new Vector3(0.05f, 0.03f, 1f), SaintStone, lie);
            fine.AddBox(bed - tangent * 0.3f + Vector3.up * 0.28f, new Vector3(0.28f, 0.04f, 0.05f), SaintStone, lie);
            Lump(fine, bed + tangent * 0.85f + Vector3.up * 0.14f, new Vector3(0.3f, 0.26f, 0.36f), SaintStone, lie);
            Lump(fine, bed + tangent * 0.95f + Vector3.up * 0.3f, new Vector3(0.14f, 0.14f, 0.16f), SaintStone, lie);
            const float rise = 1.1f;
            float spring = Mathf.Min(2.45f, room.Height - rise - 0.6f);
            if (spring < 2.1f) return;
            fine.AddBox(face + inward * 0.012f + Vector3.up * ((tall + 0.12f + spring) / 2f), new Vector3(len - 0.1f, Snap(spring - tall - 0.12f), 0.02f), Soot, rot);
            PointedPanel(face + inward * 0.012f, inward, tangent, len / 2f - 0.05f, spring, rise, 0.02f, Soot);
            PointedArch(fine, face + inward * 0.14f, tangent, len, spring, rise, 0.26f, 0.2f, Mat.StoneWall, 6);
            foreach (float s in new[] { -1f, 1f })
            {
                var pin = face + inward * 0.16f + tangent * s * (len / 2f + 0.1f);
                fine.AddBox(pin + Vector3.up * ((tall + spring + 0.5f) / 2f), new Vector3(0.18f, Snap(spring + 0.5f - tall), 0.2f), Mat.StoneWall, rot);
                fine.Add(MeshKit.Cylinder(0.1f, 0.01f, 0.5f, 4), Mat.StoneWall, Matrix4x4.TRS(pin + Vector3.up * (spring + 0.5f), Quaternion.identity, Vector3.one));
                foreach (float f in new[] { 0.35f, 0.7f })
                    Lump(fine, face + inward * 0.2f + tangent * s * (len / 2f * f) + Vector3.up * (spring + rise * PointedRise(f) + 0.24f), new Vector3(0.12f, 0.1f, 0.12f), Mat.StoneWall, rot);
            }
            fine.Add(MeshKit.Cylinder(0.09f, 0.01f, 0.5f, 4), Mat.StoneWall, Matrix4x4.TRS(face + inward * 0.16f + Vector3.up * (spring + rise + 0.12f), Quaternion.identity, Vector3.one));
        }

        private static void CathedralDoor(Vector3 front, Vector3 normal, Vector3 tangent, float roomHeight, MeshKit.Batcher b)
        {
            var inward = -normal;
            var rot = Quaternion.LookRotation(inward);
            float door = DungeonLayout.CorridorWidth, ch = DungeonLayout.CorridorHeight;
            if (roomHeight < ch + 2.3f)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    var jamb = front + tangent * s * (door / 2f + 0.22f) + inward * 0.14f;
                    b.AddBox(jamb + Vector3.up * 0.25f, new Vector3(0.4f, 0.5f, 0.4f), Mat.StoneWall, rot);
                    b.Add(MeshKit.Cylinder(0.12f, 0.11f, ch - 0.65f, 8), Mat.StoneWall, Matrix4x4.TRS(jamb + Vector3.up * 0.5f, Quaternion.identity, Vector3.one));
                    fine.AddBox(jamb + Vector3.up * (ch - 0.08f), new Vector3(0.36f, 0.16f, 0.36f), Mat.StoneWall, rot);
                }
                float lintel = Mathf.Min(ch + 0.42f, roomHeight - 0.08f);
                if (lintel - ch < 0.2f) return;
                Block(b, front + inward * 0.17f + Vector3.up * ((ch + lintel) / 2f), new Vector3(door + 1.1f, lintel - ch, 0.34f), Mat.StoneWall, rot);
                foreach (float s in new[] { -1f, 1f })
                    Lump(fine, front + inward * 0.36f + tangent * s * (door / 2f + 0.48f) + Vector3.up * (ch - 0.12f), new Vector3(0.22f, 0.26f, 0.2f), Mat.StoneWall, rot);
                return;
            }
            float[] riseOf = { 1.25f, 1.55f, 1.85f };
            for (int k = 0; k < 3; k++)
            {
                float hw = door / 2f + 0.2f + k * 0.3f, proud = 0.13f + k * 0.15f;
                foreach (float s in new[] { -1f, 1f })
                {
                    var col = front + tangent * s * (hw + 0.11f) + inward * proud;
                    b.AddBox(col + Vector3.up * 0.25f, new Vector3(0.3f, 0.5f, 0.3f), Mat.StoneWall, rot);
                    b.Add(MeshKit.Cylinder(0.1f, 0.09f, ch - 0.65f, 8), Mat.StoneWall, Matrix4x4.TRS(col + Vector3.up * 0.5f, Quaternion.identity, Vector3.one));
                    fine.AddBox(col + Vector3.up * (ch - 0.08f), new Vector3(0.3f, 0.16f, 0.3f), Mat.StoneWall, rot);
                }
                PointedArch(soft, front + inward * proud, tangent, hw * 2f, ch, riseOf[k], 0.28f, 0.22f, Mat.StoneWall, 7);
            }
            float inner = door / 2f + 0.2f;
            b.AddBox(front + inward * 0.08f + Vector3.up * (ch + 0.14f), new Vector3(inner * 2f, 0.28f, 0.16f), Mat.StoneWall, rot);
            for (int s = 0; s < 6; s++)
            {
                float y0 = 0.28f + s * (riseOf[0] - 0.28f) / 6f, y1 = 0.28f + (s + 1) * (riseOf[0] - 0.28f) / 6f;
                float hw = PointedHalf((y0 + y1) / 2f, riseOf[0], inner);
                fine.AddBox(front + inward * 0.05f + Vector3.up * (ch + (y0 + y1) / 2f), new Vector3(Snap(hw * 2f), Snap(y1 - y0 + 0.01f), 0.1f), Soot, rot);
            }
            fine.Add(BellMesh, Bronze, Matrix4x4.TRS(front + inward * 0.12f + Vector3.up * (ch + 0.36f), Quaternion.identity, Vector3.one * 0.62f));
            fine.AddBox(front + inward * 0.33f + Vector3.up * (ch + 0.58f), new Vector3(0.03f, 0.3f, 0.02f), Mat.Dark, rot * Quaternion.Euler(0f, 0f, 15f));
            float apex = ch + riseOf[2] + 0.95f;
            if (roomHeight < apex + 0.35f) return;
            float foot = door / 2f + 0.2f + 2f * 0.3f + 0.35f;
            foreach (float s in new[] { -1f, 1f })
            {
                var p0 = front + inward * 0.5f + tangent * s * foot + Vector3.up * (ch + 0.25f);
                var p1 = front + inward * 0.5f + Vector3.up * apex;
                var dir = p1 - p0;
                var up = Vector3.Cross(dir, tangent).normalized;
                if (up.y < 0f) up = -up;
                Block(soft, (p0 + p1) / 2f, new Vector3(0.26f, 0.22f, dir.magnitude + 0.1f), Mat.StoneWall, Quaternion.LookRotation(dir, up));
                for (float f = 0.2f; f < 0.95f; f += 0.22f)
                    Lump(fine, Vector3.Lerp(p0, p1, f) + up * 0.16f, new Vector3(0.14f, 0.12f, 0.14f), Mat.StoneWall, Quaternion.LookRotation(dir, up));
            }
            fine.Add(MeshKit.Cylinder(0.12f, 0.02f, 0.6f, 4), Mat.StoneWall, Matrix4x4.TRS(front + inward * 0.5f + Vector3.up * (apex + 0.05f), Quaternion.identity, Vector3.one));
            fine.Add(MeshKit.Ball(0.07f, 6, 4), Bronze, Matrix4x4.TRS(front + inward * 0.5f + Vector3.up * (apex + 0.66f), Quaternion.identity, Vector3.one));
        }

        private static void CathedralRib(Vector3 p, Vector3 side, float w, float h, MeshKit.Batcher dressing, System.Random rng)
        {
            const float rise = 1.05f;
            float spring = h - rise - 0.08f;
            foreach (float s in new[] { -1f, 1f })
            {
                var foot = p + side * s * (w / 2f - 0.17f);
                dressing.AddBox(foot + Vector3.up * 0.25f, new Vector3(0.42f, 0.5f, 0.42f), Mat.StoneWall);
                dressing.Add(MeshKit.Cylinder(0.15f, 0.13f, spring - 0.62f, 8), Mat.StoneWall, Matrix4x4.TRS(foot + Vector3.up * 0.5f, Quaternion.identity, Vector3.one));
                fine.AddBox(foot + Vector3.up * (spring - 0.06f), new Vector3(0.44f, 0.16f, 0.44f), Mat.StoneWall);
            }
            PointedArch(fine, p, side, w - 0.1f, spring, rise, 0.3f, 0.24f, Mat.StoneWall, 6);
            if (rng.NextDouble() < 0.3) Censer(p + Vector3.up * (spring + rise), 0.5f + (float)rng.NextDouble() * 0.4f, rng);
        }

        private static void Chain(MeshKit.Batcher b, Vector3 from, Vector3 to, string mat)
        {
            var dir = to - from;
            float len = dir.magnitude;
            if (len < 0.05f) return;
            var rot = Quaternion.FromToRotation(Vector3.up, dir / len);
            int links = Mathf.Max(1, Mathf.RoundToInt(len / 0.11f));
            for (int k = 0; k < links; k++)
                b.AddBox(from + dir * ((k + 0.5f) / links), k % 2 == 0 ? new Vector3(0.05f, 0.13f, 0.018f) : new Vector3(0.018f, 0.13f, 0.05f), mat, rot);
        }

        private static void Censer(Vector3 hook, float drop, System.Random rng)
        {
            var body = hook + Vector3.down * (drop + 0.37f);
            foreach (int k in new[] { 0, 1, 2 })
            {
                var rim = body + Quaternion.Euler(0f, k * 120f, 0f) * Vector3.forward * 0.11f + Vector3.up * 0.2f;
                Chain(fine, hook + Vector3.down * (drop - 0.35f), rim, Bronze);
            }
            Chain(fine, hook, hook + Vector3.down * (drop - 0.35f), Bronze);
            fine.Add(CenserMesh, Bronze, Matrix4x4.TRS(body, Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 0f), Vector3.one));
            fine.Add(MeshKit.Ball(0.05f, 6, 4), Mat.Flame, Matrix4x4.TRS(body + Vector3.up * 0.34f, Quaternion.identity, Vector3.one));
        }

        private static void Corona(Vector3 hook, float ringY, System.Random rng)
        {
            const int segs = 16;
            const float r = 1.5f;
            var centre = new Vector3(hook.x, ringY, hook.z);
            for (int k = 0; k < segs; k++)
            {
                float a0 = k * Mathf.PI * 2f / segs, a1 = (k + 1) * Mathf.PI * 2f / segs;
                var p0 = centre + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r;
                var p1 = centre + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r;
                fine.AddBox((p0 + p1) / 2f, new Vector3(0.08f, 0.14f, (p1 - p0).magnitude + 0.02f), Lead, Quaternion.LookRotation(p1 - p0));
                if (k % 2 == 0) fine.Add(MeshKit.Cylinder(0.05f, 0.005f, 0.24f, 4), Lead, Matrix4x4.TRS(p0 + Vector3.up * 0.07f, Quaternion.identity, Vector3.one));
                else Candle(fine, p0 + Vector3.up * 0.07f, 0.12f + (float)rng.NextDouble() * 0.1f, 0.03f);
            }
            var hub = centre + Vector3.up * 1.3f;
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2f;
                Chain(fine, centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r, hub, Lead);
            }
            fine.Add(MeshKit.Ball(0.12f, 8, 5), Lead, Matrix4x4.TRS(hub, Quaternion.identity, Vector3.one));
            Chain(fine, hub, hook, Lead);
        }

        private static void CathedralClutter(Vector3 foot, Vector3 axis, Vector3 side, float s, float h, MeshKit.Batcher dressing, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var wallward = side * s;
            var face = Quaternion.LookRotation(-wallward);
            switch (rng.Next(6))
            {
                case 0: BrokenPew(dressing, foot + wallward * 0.15f, Quaternion.LookRotation(axis * (R() < 0.5f ? 1f : -1f)), rng); break;
                case 1: CandleCluster(foot + wallward * 0.2f, rng, 7 + rng.Next(5)); break;
                case 2:
                    float yaw = R() * 360f;
                    fine.Add(CenserMesh, Bronze, Matrix4x4.TRS(foot + Vector3.up * 0.13f, Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(80f, 0f, 0f), Vector3.one));
                    Lump(soft, foot + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.42f + Vector3.up * 0.01f, new Vector3(0.55f, 0.05f, 0.45f), Ashes, Quaternion.Euler(0f, yaw, 0f));
                    Chain(fine, foot + Quaternion.Euler(0f, yaw, 0f) * Vector3.back * 0.15f + Vector3.up * 0.02f, foot + Quaternion.Euler(0f, yaw + 30f, 0f) * Vector3.back * 0.9f + Vector3.up * 0.02f, Bronze);
                    break;
                case 3:
                    fine.AddBox(foot + Vector3.up * 0.05f, new Vector3(0.34f, 0.1f, 0.46f), PewWood, Quaternion.Euler(0f, R() * 360f, 0f));
                    for (int k = 0; k < 7; k++)
                        fine.AddBox(foot + new Vector3((R() - 0.5f) * 1.2f, 0.004f, (R() - 0.5f) * 1.2f), new Vector3(0.18f, 0.004f, 0.24f), Parchment, Quaternion.Euler((R() - 0.5f) * 8f, R() * 360f, 0f));
                    break;
                case 4:
                    var lean = foot + wallward * 0.28f;
                    Skull(fine, GraveBone, lean + Vector3.up * 0.62f, face * Quaternion.Euler(30f, (R() - 0.5f) * 30f, 0f), 0.22f, 1);
                    Lump(soft, lean + Vector3.up * 0.3f, new Vector3(0.6f, 0.62f, 0.45f), Tinted(Mat.Cloth, new Color(0.18f, 0.15f, 0.13f)), face * Quaternion.Euler(-12f, 0f, 0f));
                    Femur(fine, GraveBone, lean - wallward * 0.35f + Vector3.up * 0.05f + axis * 0.2f, lean - wallward * 0.7f + Vector3.up * 0.04f + axis * 0.32f);
                    Femur(fine, GraveBone, lean - wallward * 0.35f + Vector3.up * 0.05f - axis * 0.2f, lean - wallward * 0.72f + Vector3.up * 0.04f - axis * 0.1f, 90f);
                    break;
                default:
                    Props.Cobweb(lights, foot + wallward * 0.45f + Vector3.up * (h - 0.04f), -wallward, axis * (R() < 0.5f ? 1f : -1f), 0.8f + R() * 0.5f);
                    break;
            }
        }

        private static void BrokenPew(MeshKit.Batcher b, Vector3 at, Quaternion rot, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            bool tipped = R() < 0.5f;
            var m = tipped ? Matrix4x4.TRS(at + Vector3.up * 0.25f, rot * Quaternion.Euler(0f, 0f, 82f), Vector3.one) : Matrix4x4.TRS(at, rot, Vector3.one);
            Piece(b, m, new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.06f, 1.5f), PewWood);
            Piece(fine, m, new Vector3(-0.2f, 0.82f, 0f), new Vector3(0.05f, 0.7f, 1.5f), PewWood, new Vector3(0f, 0f, -8f));
            Piece(b, m, new Vector3(0f, 0.45f, 0.76f), new Vector3(0.46f, 0.9f, 0.06f), PewWood);
            Piece(fine, m, new Vector3(0f, 0.22f, -0.6f), new Vector3(0.36f, 0.44f, 0.05f), PewWood, new Vector3(0f, 0f, 14f));
            for (int k = 0; k < 3; k++)
                Block(fine, at + rot * new Vector3((R() - 0.5f) * 0.8f, 0.02f, -0.9f - R() * 0.6f), new Vector3(0.06f, 0.04f, 0.4f + R() * 0.4f), PewWood, rot * Quaternion.Euler(0f, R() * 60f - 30f, 0f));
        }

        private static void CandleCluster(Vector3 at, System.Random rng, int count)
        {
            float R() => (float)rng.NextDouble();
            fine.Add(MeshKit.Cylinder(0.36f, 0.32f, 0.012f, 10), Wax, Matrix4x4.TRS(at, Quaternion.identity, new Vector3(1f, 1f, 0.8f)));
            for (int k = 0; k < count; k++)
            {
                var p = at + Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward * (R() * 0.3f) + Vector3.up * 0.01f;
                Candle(fine, p, 0.06f + R() * 0.3f, 0.025f + R() * 0.015f);
            }
        }

        private static void CathedralFloor(DungeonLayout.Room room, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var axis = room.Size.x >= room.Size.y ? Vector3.right : Vector3.forward;
            int slabs = Mathf.RoundToInt(room.Size.x * room.Size.y / 75f);
            for (int i = 0; i < slabs; i++)
                if (FloorSpot(room, rng, 2f, out var at)) LedgerStone(at, axis, rng);
            int clusters = 1 + rng.Next(3);
            for (int i = 0; i < clusters; i++)
            {
                int side = rng.Next(4);
                if (room.Balconies.Contains(side)) continue;
                WallFrame(room, side, out var face, out var tangent, out var outward);
                float len = Mathf.Abs(tangent.x) > 0.5f ? room.Size.x : room.Size.y;
                float t = (R() - 0.5f) * (len - 4f);
                if (!WallFree(room, side, t, 1f, 0f, 1f) || TorchNear(room, side, t, 0.6f) || BayNear(room, side, t, 1.4f)) continue;
                var at = face + tangent * t - outward * (PlinthDepth + 0.4f);
                if (ClearFloor(room, at, 0.3f)) CandleCluster(at, rng, 7 + rng.Next(6));
            }
        }

        private static void LedgerStone(Vector3 at, Vector3 axis, System.Random rng)
        {
            var rot = Quaternion.LookRotation(axis);
            fine.AddBox(at + Vector3.up * 0.006f, new Vector3(1f, 0.012f, 2f), Soot, rot);
            foreach (float s in new[] { -1f, 1f })
            {
                fine.AddBox(at + rot * new Vector3(s * 0.43f, 0.013f, 0f), new Vector3(0.03f, 0.004f, 1.84f), Bronze, rot);
                fine.AddBox(at + rot * new Vector3(0f, 0.013f, s * 0.9f), new Vector3(0.86f, 0.004f, 0.03f), Bronze, rot);
            }
            for (int r = 0; r < 4; r++)
                fine.AddBox(at + rot * new Vector3(0f, 0.013f, 0.5f - r * 0.16f), new Vector3(r % 2 == 0 ? 0.6f : 0.44f, 0.004f, 0.035f), Mat.Dark, rot);
            fine.AddBox(at + rot * new Vector3(0f, 0.013f, -0.42f), new Vector3(0.3f, 0.004f, 0.3f), Bronze, rot * Quaternion.Euler(0f, 45f, 0f));
            if (rng.NextDouble() < 0.3) fine.AddBox(at + rot * new Vector3(0.1f, 0.014f, 0.1f), new Vector3(0.02f, 0.004f, 1.3f), Mat.Dark, rot * Quaternion.Euler(0f, 18f, 0f));
        }

        private static void CathedralArena(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Vector3 back, Vector3 across, Vector3 wall, float width, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var c = room.Center;
            float h = room.Height;
            var inward = -back;
            var rot = Quaternion.LookRotation(inward);
            bool vaulted = room == vaultRoom;
            float lo = vaulted ? vaultSpring + 0.12f : 3.8f, hi = vaulted ? vaultSpring + vaultRise * 0.94f - 0.15f : h - 0.5f;
            float frame = Mathf.Min(2.9f, (hi - lo) / 2f);
            if (frame >= 1.2f)
            {
                var centre = wall + Vector3.up * (hi - frame);
                RoseWindow(centre, inward, Snap(frame - 0.3f));
                var glow = new GameObject("RoseLight").AddComponent<Light>();
                glow.transform.SetParent(lights, false);
                glow.transform.position = centre + inward * 2.5f + Vector3.down * 1.2f;
                glow.type = LightType.Point;
                glow.color = new Color(1f, 0.45f, 0.3f);
                glow.range = 14f;
                glow.intensity = 1.4f;
                glow.shadows = LightShadows.None;
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var at = wall + inward * 0.62f + across * s * Mathf.Min(5.2f, width / 2f - 2.6f);
                at.y = c.y + room.RaisedAt(at);
                SideAltar(b, at, rot, rng);
            }
            for (int i = 0; i < 4; i++)
            {
                var p = c + new Vector3((R() - 0.5f) * room.Size.x * 0.7f, 0f, (R() - 0.5f) * room.Size.y * 0.7f);
                if (NearLift(room, p, 2.5f) || NearShaft(p, 1f)) continue;
                float top = CeilingAt(room, p);
                Censer(new Vector3(p.x, top - 0.05f, p.z), Mathf.Max(1.2f, top - c.y - 5.2f), rng);
            }
        }

        private static void RoseWindow(Vector3 centre, Vector3 inward, float radius)
        {
            var rot = Quaternion.LookRotation(inward);
            Vector3 Radial(float deg) => rot * (Quaternion.Euler(0f, 0f, deg) * Vector3.up);
            const int petals = 12;
            float[] bands = { 0.42f, 0.66f, 0.88f };
            for (int k = 0; k < petals; k++)
            {
                float deg = k * 360f / petals + 15f;
                for (int bnd = 0; bnd < bands.Length; bnd++)
                {
                    float r0 = bnd == 0 ? 0.34f : (bands[bnd - 1] + bands[bnd]) / 2f, r1 = bnd == bands.Length - 1 ? 1f : (bands[bnd] + bands[bnd + 1]) / 2f;
                    float rm = (r0 + r1) / 2f * radius, tall = (r1 - r0) * radius - 0.06f, wide = 2f * rm * Mathf.Sin(Mathf.PI / petals) - 0.1f;
                    var col = GlassColours[(k + bnd * 2 + (k % 2) * 3) % GlassColours.Length];
                    Glow(MeshKit.Box(Vector3.one), Matrix4x4.TRS(centre + inward * 0.03f + Radial(deg) * rm, rot * Quaternion.Euler(0f, 0f, deg), new Vector3(wide, tall, 0.02f)), col, col * 0.9f);
                }
            }
            var heart = GlassColours[4];
            Glow(MeshKit.Ball(0.5f, 12, 4), Matrix4x4.TRS(centre + inward * 0.03f, rot, new Vector3(radius * 0.62f, radius * 0.62f, 0.03f)), heart, heart * 0.9f);
            for (int k = 0; k < 28; k++)
            {
                float deg = k * 360f / 28f;
                fine.AddBox(centre + inward * 0.12f + Radial(deg) * (radius + 0.14f), new Vector3(2f * (radius + 0.14f) * Mathf.Sin(Mathf.PI / 28f) + 0.04f, 0.3f, 0.3f), Mat.StoneWall, rot * Quaternion.Euler(0f, 0f, deg));
            }
            for (int k = 0; k < 12; k++)
            {
                float deg = k * 30f;
                fine.AddBox(centre + inward * 0.1f + Radial(deg) * (radius * 0.33f), new Vector3(2f * radius * 0.33f * Mathf.Sin(Mathf.PI / 12f) + 0.03f, 0.12f, 0.18f), Mat.StoneWall, rot * Quaternion.Euler(0f, 0f, deg));
                fine.AddBox(centre + inward * 0.09f + Radial(deg) * (radius * 0.66f), new Vector3(0.1f, radius * 0.66f, 0.16f), Mat.StoneWall, rot * Quaternion.Euler(0f, 0f, deg));
            }
            for (int bnd = 0; bnd < 2; bnd++)
            {
                float ring = (bnd == 0 ? 0.54f : 0.77f) * radius;
                for (int k = 0; k < 24; k++)
                {
                    float deg = k * 15f;
                    fine.AddBox(centre + inward * 0.08f + Radial(deg) * ring, new Vector3(2f * ring * Mathf.Sin(Mathf.PI / 24f) + 0.02f, 0.06f, 0.1f), Lead, rot * Quaternion.Euler(0f, 0f, deg));
                }
            }
        }

        private static void SideAltar(MeshKit.Batcher b, Vector3 at, Quaternion rot, System.Random rng)
        {
            var fwd = rot * Vector3.forward;
            var right = rot * Vector3.right;
            b.AddBox(at + Vector3.up * 0.5f, new Vector3(2f, 1f, 0.9f), Mat.StoneWall, rot);
            fine.AddBox(at + Vector3.up * 1.06f, new Vector3(2.2f, 0.12f, 1.05f), Mat.StoneWall, rot);
            fine.AddBox(at + Vector3.up * 1.13f, new Vector3(2.24f, 0.02f, 1.08f), AltarCloth, rot);
            fine.AddBox(at + fwd * 0.535f + Vector3.up * 0.82f, new Vector3(1.6f, 0.6f, 0.02f), AltarCloth, rot);
            fine.AddBox(at + fwd * 0.545f + Vector3.up * 0.53f, new Vector3(1.6f, 0.04f, 0.02f), Bronze, rot);
            foreach (float s in new[] { -1f, 1f })
            {
                var stick = at + right * s * 0.75f + fwd * 0.1f + Vector3.up * 1.14f;
                fine.Add(MeshKit.Cylinder(0.08f, 0.03f, 0.06f, 8), Bronze, Matrix4x4.TRS(stick, Quaternion.identity, Vector3.one));
                fine.Add(MeshKit.Cylinder(0.025f, 0.02f, 0.5f, 6), Bronze, Matrix4x4.TRS(stick + Vector3.up * 0.05f, Quaternion.identity, Vector3.one));
                Candle(fine, stick + Vector3.up * 0.55f, 0.2f + (float)rng.NextDouble() * 0.1f, 0.03f);
            }
            fine.Add(BellMesh, Bronze, Matrix4x4.TRS(at + fwd * 0.05f + Vector3.up * 1.14f, Quaternion.identity, Vector3.one * 0.3f));
            var screen = at - fwd * 0.52f;
            b.AddBox(screen + Vector3.up * 2.4f, new Vector3(2f, 2.6f, 0.2f), Mat.StoneWall, rot);
            for (int k = -1; k <= 1; k++)
            {
                var niche = screen + fwd * 0.11f + right * (k * 0.62f);
                fine.AddBox(niche + Vector3.up * 2.05f, new Vector3(0.44f, 1.1f, 0.02f), Soot, rot);
                PointedPanel(niche, fwd, right, 0.22f, 2.6f, 0.4f, 0.02f, Soot, 3);
                PointedArch(fine, niche + fwd * 0.04f, right, 0.44f, 2.6f, 0.4f, 0.08f, 0.07f, Mat.StoneWall, 4);
                Saint(fine, niche + fwd * 0.08f + Vector3.up * 1.5f, rot, k == 0 ? 0.95f : 0.8f);
            }
            foreach (float s in new[] { -1f, 1f })
                fine.Add(MeshKit.Cylinder(0.1f, 0.01f, 0.7f, 4), Mat.StoneWall, Matrix4x4.TRS(screen + right * s * 0.9f + Vector3.up * 3.7f, Quaternion.identity, Vector3.one));
            fine.Add(MeshKit.Cylinder(0.12f, 0.01f, 0.9f, 4), Mat.StoneWall, Matrix4x4.TRS(screen + Vector3.up * 3.7f, Quaternion.identity, Vector3.one));
        }
    }
}
