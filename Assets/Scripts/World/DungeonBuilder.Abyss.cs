using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static readonly Color RiftBody = new Color(0.72f, 0.52f, 1f), RiftHeat = new Color(0.74f, 0.44f, 1f) * 1.5f,
            CrystalBody = new Color(0.42f, 0.25f, 0.78f), CrystalHeat = new Color(0.5f, 0.28f, 1f) * 0.85f, PortalLight = new Color(0.62f, 0.38f, 1f);
        private static readonly string Shard = Tinted(Mat.Obsidian, new Color(0.28f, 0.22f, 0.38f)), Bleached = Tinted(Mat.Bone, new Color(0.6f, 0.58f, 0.66f));

        private static Mesh StubMesh => MeshKit.Cylinder(1f, 0.35f, 1f, 5);

        private static Mesh SpikeMesh => MeshKit.Cylinder(1f, 0.02f, 1f, 5);

        private static Mesh PrismMesh => MeshKit.Cylinder(1f, 1f, 1f, 6);

        private static Mesh CapMesh => MeshKit.Cylinder(1f, 0.02f, 1f, 6);

        private static Mesh MenhirMesh => Compose("menhir", (MeshKit.Cylinder(1.414f, 0.9f, 1f, 4), Vector3.zero, new Vector3(0f, 45f, 0f), Vector3.one));

        private static Mesh ShardMesh => Compose("voidShard",
            (MeshKit.Cylinder(1f, 0.02f, 1f, 4), Vector3.zero, Vector3.zero, Vector3.one),
            (MeshKit.Cylinder(1f, 0.02f, 1f, 4), Vector3.zero, new Vector3(180f, 0f, 0f), new Vector3(1f, 0.5f, 1f)));

        private static void AbyssSkirt(DungeonLayout.Room room)
        {
            if (!PlainWalls(room.Feature)) return;
            AlongWalls(room, 0f, 0.8f, (mid, tangent, outward, len) => SkirtRun(mid, tangent, outward, len));
        }

        private static void SkirtRun(Vector3 face, Vector3 tangent, Vector3 outward, float len)
        {
            var rng = new System.Random(Mathf.RoundToInt(face.x * 13f + face.z * 7f + len * 31f));
            float R() => (float)rng.NextDouble();
            var rot = Quaternion.LookRotation(-outward);
            for (float t = -len / 2f + 0.3f; t < len / 2f - 0.3f; t += 0.55f + R() * 0.6f)
            {
                var size = new Vector3(0.5f + R() * 0.7f, 0.25f + R() * 0.45f, 0.35f + R() * 0.4f);
                Lump(soft, face + tangent * t + outward * (size.z * 0.05f) + Vector3.up * (size.y * 0.25f), size, Mat.StoneWall, rot * Quaternion.Euler((R() - 0.5f) * 20f, (R() - 0.5f) * 30f, (R() - 0.5f) * 20f));
            }
        }

        private static void Crystal(Vector3 root, Vector3 dir, float len, float r, bool lit)
        {
            var rot = Quaternion.FromToRotation(Vector3.up, dir);
            var body = Matrix4x4.TRS(root, rot, new Vector3(r, len * 0.78f, r));
            if (lit) Glow(PrismMesh, body, CrystalBody, CrystalHeat);
            else soft.Add(PrismMesh, Shard, body);
            Glow(CapMesh, Matrix4x4.TRS(root + dir * (len * 0.78f), rot, new Vector3(r, len * 0.22f, r)), CrystalBody, CrystalHeat);
        }

        private static void CrystalCluster(Vector3 centre, Vector3 lean, int count, float scale, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            for (int k = 0; k < count; k++)
            {
                var off = Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward * (R() * 0.35f * scale);
                var dir = (Vector3.up + lean * 0.5f + off.normalized * (0.25f + R() * 0.5f)).normalized;
                float len = (k == 0 ? 1f : 0.35f + R() * 0.55f) * scale;
                Crystal(centre + off + Vector3.down * 0.06f, dir, len, (0.07f + R() * 0.06f) * scale, k % 3 != 2);
            }
        }

        private static void FloatingShard(MeshKit.Batcher b, Vector3 at, float size, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            b.Add(ShardMesh, Shard, Matrix4x4.TRS(at, Quaternion.Euler(R() * 360f, R() * 360f, R() * 360f), new Vector3(size * 0.45f, size, size * 0.45f)));
        }

        private static void Rune(Vector3 at, Vector3 normal, Vector3 tangent, float size, System.Random rng)
        {
            var up = Vector3.Cross(tangent, normal).normalized;
            if (up.y < 0f) up = -up;
            GlowLine(at - up * (size * 0.5f), at + up * (size * 0.5f), 0.045f, normal, RiftBody, RiftHeat);
            switch (rng.Next(4))
            {
                case 0:
                    GlowLine(at + up * (size * 0.5f), at + tangent * (size * 0.35f) + up * (size * 0.15f), 0.04f, normal, RiftBody, RiftHeat);
                    break;
                case 1:
                    GlowLine(at - tangent * (size * 0.3f), at + tangent * (size * 0.3f) + up * (size * 0.25f), 0.04f, normal, RiftBody, RiftHeat);
                    break;
                case 2:
                    GlowLine(at + up * (size * 0.2f), at + tangent * (size * 0.3f) + up * (size * 0.45f), 0.04f, normal, RiftBody, RiftHeat);
                    GlowLine(at + up * (size * 0.2f), at - tangent * (size * 0.3f) + up * (size * 0.45f), 0.04f, normal, RiftBody, RiftHeat);
                    break;
                default:
                    GlowLine(at - (tangent + up) * (size * 0.3f), at + (tangent + up) * (size * 0.3f), 0.04f, normal, RiftBody, RiftHeat);
                    break;
            }
        }

        private static void GlowRing(Vector3 centre, Vector3 normal, Vector3 tangent, float radius, float width, int segs, Color body, Color heat)
        {
            var up = Vector3.Cross(normal, tangent);
            for (int k = 0; k < segs; k++)
            {
                float a0 = k * Mathf.PI * 2f / segs, a1 = (k + 1) * Mathf.PI * 2f / segs;
                GlowLine(centre + (tangent * Mathf.Cos(a0) + up * Mathf.Sin(a0)) * radius, centre + (tangent * Mathf.Cos(a1) + up * Mathf.Sin(a1)) * radius, width, normal, body, heat);
            }
        }

        private static Vector3 FloorRift(DungeonLayout.Room room, Vector3 start, Vector3 heading, int steps, float stepLen, float width, System.Random rng)
        {
            var p = start;
            var dir = heading;
            for (int s = 0; s < steps; s++)
            {
                dir = Quaternion.AngleAxis(((float)rng.NextDouble() - 0.5f) * 55f, Vector3.up) * dir;
                var next = p + dir * (stepLen * (0.6f + (float)rng.NextDouble() * 0.8f));
                if (!ClearFloor(room, next, 0f)) break;
                GlowLine(p, next, width * (1f - s / (float)(steps + 1) * 0.6f), Vector3.up, RiftBody, RiftHeat);
                p = next;
            }
            return p;
        }

        private static void AbyssCeiling(DungeonLayout.Room room, Transform lights, System.Random rng)
        {
            if (room.Height < 5f || room.Feature == RoomFeature.Stairwell || room.Feature == RoomFeature.Descent || room.Feature == RoomFeature.Undervault) return;
            float R() => (float)rng.NextDouble();
            var c = room.Center;
            float h = room.Height;
            var middle = Centrepieces.Of(room);
            float keepMiddle = middle == Centrepieces.Kind.None ? 0f : Centrepieces.Radius(middle) + 1f;
            int clusters = Mathf.Max(2, Mathf.RoundToInt(room.Size.x * room.Size.y / 70f));
            for (int i = 0; i < clusters; i++)
            {
                if (!FloorSpot(room, rng, 1.2f, out var at, keepMiddle) || NearShaft(at, 1.2f) || InLiftShaft(room, at, 1.5f)) continue;
                int n = 1 + rng.Next(4);
                for (int k = 0; k < n; k++)
                {
                    var p = at + new Vector3((R() - 0.5f) * 1.8f, 0f, (R() - 0.5f) * 1.8f);
                    if (NearShaft(p, 0.6f) || InLiftShaft(room, p, 1f)) continue;
                    float len = Mathf.Min(h - 3.4f, 0.7f + R() * 2.2f) * (k == 0 ? 1f : 0.55f + R() * 0.35f);
                    if (len < 0.4f) continue;
                    float r = 0.16f + len * 0.09f + R() * 0.08f;
                    var top = new Vector3(p.x, c.y + h + 0.05f, p.z);
                    var hang = Quaternion.Euler(180f + (R() - 0.5f) * 10f, R() * 72f, (R() - 0.5f) * 10f);
                    soft.Add(StubMesh, Mat.StoneWall, Matrix4x4.TRS(top, hang, new Vector3(r, len * 0.72f, r)));
                    var tip = Matrix4x4.TRS(top + hang * Vector3.up * (len * 0.72f), hang, new Vector3(r * 0.35f, len * 0.3f, r * 0.35f));
                    if (R() < 0.55f) Glow(SpikeMesh, tip, CrystalBody, CrystalHeat);
                    else soft.Add(SpikeMesh, Mat.StoneWall, tip);
                }
            }
            if (h < 7f) return;
            int rocks = Mathf.Min(4, 1 + rng.Next(Mathf.Max(1, Mathf.RoundToInt(room.Size.x * room.Size.y / 160f))));
            for (int i = 0; i < rocks; i++)
            {
                if (!FloorSpot(room, rng, 3f, out var at, keepMiddle) || NearShaft(at, 1.5f) || InLiftShaft(room, at, 2f)) continue;
                float size = 0.7f + R() * 0.9f;
                DriftStone(lights, new Vector3(at.x, c.y + h - 1.4f - R() * 1.6f, at.z), new Vector3(size * 1.3f, size, size * 1.1f), Mat.StoneWall, 0.18f + R() * 0.12f, 4f + R() * 6f, rng);
            }
        }

        private static void AbyssBay(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 foot, Vector3 inward, int index, System.Random rng)
        {
            var face = foot - inward * 0.17f;
            switch (index % 3)
            {
                case 0: RiftSeam(room, face, inward, rng); break;
                case 1: CrystalBay(b, face, inward, rng); break;
                default: VoidWindow(room, b, face, inward, rng); break;
            }
        }

        private static void RiftSeam(DungeonLayout.Room room, Vector3 face, Vector3 inward, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var tangent = Vector3.Cross(Vector3.up, inward);
            float top = Mathf.Min(room.Height - 0.8f, 4f);
            var pts = new System.Collections.Generic.List<Vector3> { face + inward * 0.012f + Vector3.up * 0.1f };
            var dir = Vector3.up;
            while (pts[pts.Count - 1].y - face.y < top && pts.Count < 16)
            {
                dir = Quaternion.AngleAxis((R() - 0.5f) * 40f, inward) * dir;
                if (dir.y < 0.6f) dir = (dir + Vector3.up).normalized;
                pts.Add(pts[pts.Count - 1] + dir * (0.35f + R() * 0.3f));
            }
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                float k = i / (float)(pts.Count - 1);
                float width = Mathf.Lerp(0.24f, 0.07f, k) * (0.8f + R() * 0.4f);
                GlowLine(pts[i], pts[i + 1], width, inward, RiftBody, RiftHeat);
                var seg = pts[i + 1] - pts[i];
                foreach (float s in new[] { -1f, 1f })
                {
                    var lip = (pts[i] + pts[i + 1]) / 2f + tangent * (s * (width / 2f + 0.12f + R() * 0.08f)) + inward * 0.06f;
                    Block(soft, lip, new Vector3(0.18f + R() * 0.14f, seg.magnitude + 0.08f, 0.12f + R() * 0.1f), Mat.StoneWall, Quaternion.LookRotation(inward, seg) * Quaternion.Euler(0f, s * (15f + R() * 20f), 0f));
                }
            }
            if (pts.Count >= 3)
                foreach (float s in new[] { -1f, 1f })
                    Crack(pts[1 + rng.Next(pts.Count - 2)], Vector3.up * 0.4f + tangent * s, inward, 3, 0.3f, 0.07f, RiftBody, RiftHeat, rng, 50f);
            for (int k = 0; k < 5; k++)
                FloatingShard(soft, pts[rng.Next(pts.Count)] + inward * (0.3f + R() * 0.9f) + tangent * ((R() - 0.5f) * 0.7f), 0.12f + R() * 0.16f, rng);
            var floor = face + inward * 0.4f;
            Glow(MeshKit.Cylinder(1f, 1f, 1f, 10), Matrix4x4.TRS(floor + Vector3.up * 0.01f, Quaternion.LookRotation(inward), new Vector3(0.5f, 0.012f, 0.35f)), CrystalBody, CrystalHeat);
            for (int k = 0; k < 4; k++)
                Lump(soft, floor + tangent * ((R() - 0.5f) * 1.4f) + inward * ((R() - 0.5f) * 0.4f) + Vector3.up * 0.06f, new Vector3(0.22f + R() * 0.2f, 0.14f + R() * 0.1f, 0.2f + R() * 0.2f), Mat.StoneWall, Quaternion.Euler(0f, R() * 360f, 0f));
        }

        private static void CrystalBay(MeshKit.Batcher b, Vector3 face, Vector3 inward, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            Block(b, face + inward * 0.45f + Vector3.up * 0.18f, new Vector3(1.6f, 0.36f, 0.9f), Mat.StoneWall, rot * Quaternion.Euler(0f, (R() - 0.5f) * 12f, 0f));
            Lump(soft, face + inward * 0.3f + tangent * 0.7f + Vector3.up * 0.3f, new Vector3(0.8f, 0.7f, 0.7f), Mat.StoneWall, rot);
            Lump(soft, face + inward * 0.25f - tangent * 0.8f + Vector3.up * 0.2f, new Vector3(0.7f, 0.5f, 0.6f), Mat.StoneWall, rot);
            CrystalCluster(face + inward * 0.5f + Vector3.up * 0.3f, inward, 7 + rng.Next(4), 2.1f, rng);
            CrystalCluster(face + inward * 0.35f + tangent * 0.85f + Vector3.up * 0.55f, inward + tangent * 0.6f, 3 + rng.Next(3), 1.1f, rng);
            CrystalCluster(face + inward * 0.3f - tangent * 0.9f + Vector3.up * 0.35f, inward - tangent * 0.6f, 3 + rng.Next(3), 0.9f, rng);
            for (int k = 0; k < 3; k++)
                CrystalCluster(face + inward * 0.06f + tangent * ((R() - 0.5f) * 1.6f) + Vector3.up * (1.6f + R() * 1.6f), inward * 2f, 2 + rng.Next(2), 0.5f, rng);
        }

        private static void VoidWindow(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 face, Vector3 inward, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            const float radius = 0.8f;
            var centre = face + Vector3.up * Mathf.Min(2.3f, room.Height - 1.6f);
            Lump(fine, centre + inward * 0.02f, new Vector3(radius * 2f, radius * 2f, 0.06f), Mat.Dark, rot);
            GlowRing(centre + inward * 0.05f, inward, tangent, radius, 0.07f, 20, RiftBody, RiftHeat);
            foreach (int arm in new[] { 0, 1 })
            {
                var prev = centre + inward * 0.045f;
                for (int k = 1; k <= 8; k++)
                {
                    float t = k / 8f, a = arm * Mathf.PI + t * Mathf.PI * 1.5f;
                    var pt = centre + inward * 0.045f + (tangent * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * (radius * 0.85f * t);
                    GlowLine(prev, pt, 0.02f + 0.04f * t, inward, CrystalBody, CrystalHeat);
                    prev = pt;
                }
            }
            for (int k = 0; k < 11; k++)
            {
                float deg = k * 360f / 11f + (R() - 0.5f) * 10f;
                var ray = rot * (Quaternion.Euler(0f, 0f, deg) * Vector3.up);
                float len = 0.35f + R() * 0.4f;
                Block(soft, centre + inward * (0.12f + R() * 0.08f) + ray * (radius + 0.12f + len * 0.4f), new Vector3(0.3f + R() * 0.2f, len, 0.26f + R() * 0.14f), Mat.StoneWall, rot * Quaternion.Euler(0f, 0f, deg) * Quaternion.Euler((R() - 0.5f) * 16f, 0f, (R() - 0.5f) * 12f));
            }
            Block(b, face + inward * 0.25f + Vector3.up * 0.35f, new Vector3(1.9f, 0.7f, 0.5f), Mat.StoneWall, rot);
            Skull(fine, Bleached, face + inward * 0.3f + Vector3.up * 0.7f + tangent * 0.45f, rot * Quaternion.Euler(0f, 180f + (R() - 0.5f) * 40f, 0f), 0.2f, 1);
            Femur(fine, Bleached, face + inward * 0.32f + Vector3.up * 0.72f - tangent * 0.6f, face + inward * 0.38f + Vector3.up * 0.72f - tangent * 0.05f, R() * 180f);
            for (int k = 0; k < 6; k++)
                Lump(fine, centre + inward * (0.3f + R() * 0.6f) + tangent * ((R() - 0.5f) * 1.2f) + Vector3.up * ((R() - 0.5f) * 1.2f), Vector3.one * (0.07f + R() * 0.1f), Mat.StoneWall, Quaternion.Euler(R() * 360f, R() * 360f, 0f));
        }

        private static void AbyssDoor(Vector3 front, Vector3 normal, Vector3 tangent, float roomHeight, MeshKit.Batcher b, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var inward = -normal;
            var rot = Quaternion.LookRotation(inward);
            float door = DungeonLayout.CorridorWidth, ch = DungeonLayout.CorridorHeight;
            float tall = Mathf.Min(roomHeight - 0.4f, ch - 0.1f);
            var tops = new Vector3[2];
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var foot = front + inward * 0.4f + tangent * (s * (door / 2f + 0.5f));
                float hgt = Snap(tall - R() * 0.5f);
                float away = Mathf.Sign(Vector3.Dot(Vector3.Cross(inward, Vector3.up), tangent)) * s;
                var lean = Quaternion.AngleAxis(away * (2f + R() * 3f), inward) * rot * Quaternion.Euler(0f, (R() - 0.5f) * 16f, 0f);
                b.Add(MenhirMesh, Mat.StoneWall, Matrix4x4.TRS(foot, lean, new Vector3(0.36f, hgt, 0.3f)));
                var axisUp = lean * Vector3.up;
                tops[i] = foot + axisUp * hgt;
                foreach (float y in new[] { 1.2f, 1.9f, 2.6f })
                    if (y < hgt - 0.4f) Rune(foot + axisUp * y + inward * (0.3f * (1f - 0.364f * y / hgt) + 0.012f), inward, tangent, 0.3f, rng);
            }
            float gap = 0.3f + R() * 0.25f;
            if (roomHeight < tall + gap + 0.75f) return;
            var lintel = front + inward * 0.4f + Vector3.up * (tall + gap + 0.3f);
            Block(soft, lintel, new Vector3(door + 2.2f, 0.6f, 0.62f), Mat.StoneWall, rot * Quaternion.Euler(0f, 0f, (R() - 0.5f) * 4f));
            GlowLine(lintel + Vector3.down * 0.31f - tangent * (door / 2f + 0.8f), lintel + Vector3.down * 0.31f + tangent * (door / 2f + 0.8f), 0.05f, Vector3.down, RiftBody, RiftHeat);
            foreach (var top in tops)
            {
                var under = new Vector3(top.x, lintel.y - 0.3f, top.z);
                GlowLine(top, under, 0.04f, inward, CrystalBody, CrystalHeat);
                for (int k = 0; k < 2; k++)
                    Lump(fine, Vector3.Lerp(top, under, 0.3f + k * 0.35f) + inward * ((R() - 0.5f) * 0.3f), Vector3.one * (0.06f + R() * 0.06f), Mat.StoneWall, Quaternion.Euler(R() * 360f, R() * 360f, 0f));
            }
        }

        private static void AbyssRib(Vector3 p, Vector3 axis, Vector3 side, float w, float h, MeshKit.Batcher dressing, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            float tall = 2.5f + R() * 0.8f;
            var tops = new Vector3[2];
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var foot = p + side * (s * (w / 2f - 0.32f));
                float toward = Mathf.Sign(Vector3.Dot(Vector3.Cross(axis, Vector3.up), -side * s));
                var lean = Quaternion.AngleAxis(toward * (5f + R() * 5f), axis) * Quaternion.LookRotation(-side * s) * Quaternion.Euler(0f, (R() - 0.5f) * 14f, 0f);
                float hgt = Snap(tall + (R() - 0.5f) * 0.4f);
                dressing.Add(MenhirMesh, Mat.StoneWall, Matrix4x4.TRS(foot, lean, new Vector3(0.34f, hgt, 0.26f)));
                tops[i] = foot + lean * Vector3.up * hgt;
                if (R() < 0.35f) Rune(foot + lean * Vector3.up * (1.3f + R() * 0.6f) - side * (s * 0.24f), -side * s, axis, 0.28f, rng);
            }
            if (R() < 0.3f) CrystalCluster(p + side * ((R() < 0.5f ? -1f : 1f) * (w / 2f - 0.75f)), Vector3.zero, 3 + rng.Next(3), 0.8f, rng);
            if (R() > 0.65f) return;
            var apex = p + Vector3.up * (h - 0.35f);
            foreach (var top in tops)
            {
                var from = top + Vector3.down * 0.15f;
                var to = Vector3.Lerp(from, apex, 0.62f + R() * 0.12f);
                var dir = to - from;
                var up = Vector3.Cross(dir, axis).normalized;
                if (up.y < 0f) up = -up;
                Block(soft, (from + to) / 2f, new Vector3(0.36f, 0.4f, dir.magnitude + 0.1f), Mat.StoneWall, Quaternion.LookRotation(dir, up));
            }
            Block(soft, apex + Vector3.down * 0.05f, new Vector3(0.5f, 0.55f, 0.42f), Mat.StoneWall, Quaternion.LookRotation(axis) * Quaternion.Euler(0f, 0f, (R() - 0.5f) * 20f));
            GlowLine(apex + Vector3.down * 0.34f - side * 0.18f, apex + Vector3.down * 0.34f + side * 0.18f, 0.05f, Vector3.down, RiftBody, RiftHeat);
        }

        private static void AbyssClutter(Vector3 foot, Vector3 axis, Vector3 side, float s, MeshKit.Batcher dressing, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var wallward = side * s;
            switch (rng.Next(6))
            {
                case 0:
                    CrystalCluster(foot + wallward * 0.2f, -wallward, 3 + rng.Next(3), 0.9f + R() * 0.5f, rng);
                    break;
                case 1:
                    Crack(foot - wallward * 0.5f + Vector3.up * 0.012f, axis * (R() < 0.5f ? 1f : -1f) - wallward * 0.4f, Vector3.up, 4 + rng.Next(3), 0.45f, 0.09f, RiftBody, RiftHeat, rng);
                    break;
                case 2:
                    Lump(fine, foot - wallward * 0.3f + Vector3.up * 0.005f, new Vector3(1.3f, 0.02f, 0.9f), Mat.Dark, Quaternion.Euler(0f, R() * 360f, 0f));
                    GlowRing(foot - wallward * 0.3f + Vector3.up * 0.016f, Vector3.up, axis, 0.4f, 0.035f, 14, CrystalBody, CrystalHeat);
                    break;
                case 3:
                    Lump(fine, foot + Vector3.up * 0.004f, new Vector3(1.1f, 0.012f, 0.8f), Mat.Dark, Quaternion.Euler(0f, R() * 360f, 0f));
                    Skull(fine, Bleached, foot + Vector3.up * 0.05f, Quaternion.Euler(R() * 30f, R() * 360f, 70f + R() * 30f), 0.22f, 1);
                    Femur(fine, Bleached, foot + axis * 0.2f + Vector3.up * 0.03f, foot + axis * 0.65f - wallward * 0.2f + Vector3.up * 0.04f, R() * 180f);
                    Femur(fine, Bleached, foot - axis * 0.15f + Vector3.up * 0.03f, foot - axis * 0.5f - wallward * 0.3f + Vector3.up * 0.03f, R() * 180f);
                    break;
                case 4:
                    for (int k = 0; k < 5 + rng.Next(4); k++)
                        Lump(fine, foot - wallward * 0.2f + new Vector3((R() - 0.5f) * 0.8f, 0.4f + R() * 1.4f, (R() - 0.5f) * 0.8f), Vector3.one * (0.08f + R() * 0.14f), Mat.StoneWall, Quaternion.Euler(R() * 360f, R() * 360f, 0f));
                    GlowRing(foot - wallward * 0.2f + Vector3.up * 0.014f, Vector3.up, axis, 0.45f, 0.03f, 14, RiftBody, RiftHeat);
                    break;
                default:
                    Block(dressing, foot + wallward * 0.1f + Vector3.up * 0.5f, new Vector3(0.6f, 1f, 0.45f), Mat.StoneWall, Quaternion.LookRotation(axis) * Quaternion.Euler((R() - 0.5f) * 10f, (R() - 0.5f) * 30f, (R() - 0.5f) * 10f));
                    Block(dressing, foot + wallward * 0.05f + axis * 0.9f + Vector3.up * 0.2f, new Vector3(0.45f, 0.4f, 1.1f), Mat.StoneWall, Quaternion.LookRotation(axis) * Quaternion.Euler(0f, (R() - 0.5f) * 16f, (R() - 0.5f) * 10f));
                    for (int k = 0; k < 3; k++)
                        Lump(soft, foot + axis * ((R() - 0.5f) * 1.2f) - wallward * (0.2f + R() * 0.3f) + Vector3.up * 0.06f, new Vector3(0.25f, 0.16f, 0.22f) * (0.8f + R() * 0.6f), Mat.StoneWall, Quaternion.Euler(0f, R() * 360f, 0f));
                    break;
            }
        }

        private static void AbyssFloor(DungeonLayout.Room room, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            int rifts = Mathf.Max(1, Mathf.RoundToInt(room.Size.x * room.Size.y / 110f));
            for (int i = 0; i < rifts; i++)
            {
                if (!FloorSpot(room, rng, 1.5f, out var at)) continue;
                at.y = room.Center.y + 0.012f;
                var heading = Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward;
                var end = FloorRift(room, at, heading, 4 + rng.Next(4), 0.6f, 0.12f, rng);
                FloorRift(room, at, -heading, 2 + rng.Next(3), 0.5f, 0.1f, rng);
                if (R() < 0.5f) FloorRift(room, Vector3.Lerp(at, end, 0.5f), Quaternion.Euler(0f, 70f, 0f) * heading, 3, 0.4f, 0.06f, rng);
                for (int k = 0; k < 3; k++)
                    Lump(fine, Vector3.Lerp(at, end, R()) + new Vector3((R() - 0.5f) * 0.4f, 0.25f + R() * 0.6f, (R() - 0.5f) * 0.4f), Vector3.one * (0.07f + R() * 0.1f), Mat.StoneWall, Quaternion.Euler(R() * 360f, R() * 360f, 0f));
            }
            int slabs = 1 + rng.Next(3);
            for (int i = 0; i < slabs; i++)
            {
                if (!FloorSpot(room, rng, 2f, out var at)) continue;
                Block(fine, at + Vector3.up * 0.12f, new Vector3(1.1f, 0.14f, 0.8f), Mat.Flagstone, Quaternion.Euler(12f + R() * 14f, R() * 360f, (R() - 0.5f) * 8f));
            }
        }

        private static void AbyssArena(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Vector3 back, Vector3 across, Vector3 wall, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var c = room.Center;
            float h = room.Height;
            var inward = -back;
            var rot = Quaternion.LookRotation(inward);
            float radius = Mathf.Min(3f, (h - 4.6f) / 2f);
            if (radius >= 1.5f)
            {
                var centre = wall + Vector3.up * Mathf.Min(h - radius - 1.4f, 6.4f);
                Lump(fine, centre + inward * 0.03f, new Vector3(radius * 2f, radius * 2f, 0.1f), Mat.Dark, rot);
                GlowRing(centre + inward * 0.09f, inward, across, radius, 0.14f, 36, RiftBody, RiftHeat);
                GlowRing(centre + inward * 0.08f, inward, across, radius * 0.93f, 0.05f, 36, CrystalBody, CrystalHeat);
                for (int arm = 0; arm < 3; arm++)
                {
                    var prev = centre + inward * 0.07f;
                    for (int k = 1; k <= 14; k++)
                    {
                        float t = k / 14f, a = arm * Mathf.PI * 2f / 3f + t * Mathf.PI * 1.6f;
                        var pt = centre + inward * 0.07f + (across * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * (radius * 0.88f * t);
                        GlowLine(prev, pt, 0.025f + 0.06f * t, inward, CrystalBody, CrystalHeat);
                        prev = pt;
                    }
                }
                for (int k = 0; k < 16; k++)
                {
                    float deg = k * 22.5f + (R() - 0.5f) * 8f;
                    var ray = rot * (Quaternion.Euler(0f, 0f, deg) * Vector3.up);
                    float len = 0.6f + R() * 0.7f;
                    Block(soft, centre + inward * (0.25f + R() * 0.2f) + ray * (radius + 0.25f + len * 0.35f), new Vector3(0.55f + R() * 0.3f, len, 0.5f + R() * 0.3f), Mat.StoneWall, rot * Quaternion.Euler(0f, 0f, deg) * Quaternion.Euler((R() - 0.5f) * 20f, 0f, (R() - 0.5f) * 15f));
                }
                for (int k = 0; k < 8; k++)
                {
                    float size = 0.35f + R() * 0.45f;
                    var home = centre + inward * (0.6f + R() * 0.9f);
                    var drift = DriftStone(lights, home, new Vector3(size, size * 1.6f, size), Mat.StoneWall, 0.08f, 12f + R() * 20f, rng).GetComponent<Drift>();
                    drift.Orbit = radius + 0.7f + R() * 1.1f;
                    drift.OrbitAxis = inward;
                    drift.OrbitPeriod = 18f + R() * 14f;
                    drift.Angle = k * 45f + R() * 20f;
                }
                var glow = new GameObject("PortalLight").AddComponent<Light>();
                glow.transform.SetParent(lights, false);
                glow.transform.position = centre + inward * 2.6f;
                glow.type = LightType.Point;
                glow.color = PortalLight;
                glow.range = 16f;
                glow.intensity = 1.6f;
                glow.shadows = LightShadows.None;
            }
            var throne = c + back * (room.Size.y / 2f - 2.5f);
            throne.y = c.y;
            foreach (float s in new[] { -1f, 1f })
            {
                var at = throne + across * (s * 3.4f) + inward * 0.6f;
                if (DungeonLayout.InLowArea(room, at) || InLiftShaft(room, at, 1f)) continue;
                at.y = c.y + room.RaisedAt(at);
                float hgt = Snap(4.2f + R() * 0.8f);
                var turn = rot * Quaternion.Euler(0f, -s * 14f, 0f);
                b.Add(MenhirMesh, Mat.StoneWall, Matrix4x4.TRS(at, turn, new Vector3(0.55f, hgt, 0.42f)));
                var front = turn * Vector3.forward;
                var side = turn * Vector3.right;
                foreach (float y in new[] { 1.4f, 2.2f, 3f, 3.8f })
                    if (y < hgt - 0.4f) Rune(at + Vector3.up * y + front * (0.42f * (1f - 0.364f * y / hgt) + 0.012f), front, side, 0.42f, rng);
            }
            for (int k = 0; k < 3; k++)
            {
                var start = throne + inward * 2f + across * ((k - 1) * 1.2f) + Vector3.up * 0.012f;
                if (ClearFloor(room, start, 0f)) FloorRift(room, start, Quaternion.Euler(0f, (k - 1) * 35f, 0f) * inward, 7, 0.8f, 0.14f, rng);
            }
        }
    }
}
