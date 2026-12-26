using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        public const float CharnelDepth = 0.1f, CharnelTop = 1.56f;
        private static readonly Color CorpseLight = new Color(0.55f, 0.95f, 0.55f);
        private static readonly string OldBone = Tinted(Mat.Bone, new Color(0.84f, 0.77f, 0.64f)), GraveBone = Tinted(Mat.Bone, new Color(0.62f, 0.55f, 0.45f));

        private static void CharnelBand(DungeonLayout.Room room, MeshKit.Batcher b)
        {
            if (!PlainWalls(room.Feature)) return;
            AlongWalls(room, 0f, CharnelTop + 0.14f, (mid, tangent, outward, len) => CharnelRun(b, mid, tangent, outward, len));
        }

        private static void CharnelRun(MeshKit.Batcher b, Vector3 face, Vector3 tangent, Vector3 outward, float len)
        {
            b.AddBox(face - outward * (CharnelDepth / 2f) + Vector3.up * (CharnelTop / 2f), Span(tangent, Snap(len), CharnelTop, CharnelDepth), Mat.Charnel);
            fine.AddBox(face - outward * (CharnelDepth / 2f + 0.03f) + Vector3.up * (CharnelTop + 0.06f), Span(tangent, Snap(len), 0.12f, CharnelDepth + 0.06f), Mat.StoneWall);
        }

        private static void OssuaryCeiling(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            if (!Vaulted(room)) return;
            var c = room.Center;
            float h = room.Height;
            bool xLong = room.Size.x >= room.Size.y;
            var run = xLong ? Vector3.right : Vector3.forward;
            var across = xLong ? Vector3.forward : Vector3.right;
            float span = xLong ? room.Size.x : room.Size.y, wide = xLong ? room.Size.y : room.Size.x;
            float rise = Mathf.Min(h * 0.3f, wide * 0.2f, 2.8f);
            float spring = h - rise - 0.12f;
            float lowest = SpringFloor(room);
            if (spring < lowest)
            {
                rise -= lowest - spring;
                spring = lowest;
            }
            if (rise < 0.6f) return;
            float half = wide / 2f, radius = (half * half + rise * rise) / (2f * rise), centreY = spring + rise - radius;
            float ArcY(float u) => centreY + Mathf.Sqrt(Mathf.Max(0f, radius * radius - u * u));
            int bays = Mathf.Max(2, Mathf.RoundToInt(span / 4.6f));
            float bay = span / bays;
            int sideA = SideFacing(across), sideB = SideFacing(-across);
            var anchors = new List<float>();
            float walls = room == hallNave ? DungeonLayout.AisleHeight : 0f;
            for (int i = 1; i < bays; i++)
            {
                float t = -span / 2f + i * bay;
                var mid = c + run * t;
                if (room == liftRoom && Mathf.Abs(Vector3.Dot(liftHole - mid, run)) < LiftHoleHalf + 0.6f) continue;
                bool shaft = false;
                foreach (var s in shaftHoles) if (Mathf.Abs(Vector3.Dot(new Vector3(s.x - mid.x, 0f, s.z - mid.z), run)) < s.y + 0.5f) shaft = true;
                if (shaft || !WallFree(room, sideA, t, 0.5f, walls, h) || !WallFree(room, sideB, t, 0.5f, walls, h)) continue;
                SegmentArch(soft, mid, across, wide, spring, rise, 0.56f, 0.44f, Mat.StoneWall, 13);
                foreach (float s in new[] { -1f, 1f })
                {
                    var foot = mid + across * s * half;
                    var inward = -across * s;
                    var face = Quaternion.LookRotation(inward);
                    fine.AddBox(foot + inward * 0.26f + Vector3.up * (spring - 0.22f), new Vector3(0.68f, 0.44f, 0.52f), Mat.StoneWall, face);
                    fine.AddBox(foot + inward * 0.18f + Vector3.up * (spring - 0.59f), new Vector3(0.5f, 0.3f, 0.36f), Mat.StoneWall, face);
                    Skull(fine, OldBone, foot + inward * 0.3f + Vector3.up * (spring - 1.12f), face * Quaternion.Euler(12f, 0f, 0f), 0.36f, 2);
                }
                var apex = mid + Vector3.up * (spring + rise);
                Femur(fine, OldBone, apex + Vector3.down * 0.06f - run * 0.36f - across * 0.36f, apex + Vector3.down * 0.06f + run * 0.36f + across * 0.36f);
                Femur(fine, OldBone, apex + Vector3.down * 0.08f - run * 0.36f + across * 0.36f, apex + Vector3.down * 0.08f + run * 0.36f - across * 0.36f, 90f);
                Skull(fine, OldBone, apex + Vector3.down * 0.15f - run * 0.17f, Quaternion.LookRotation(Vector3.down, run), 0.34f, 2);
                anchors.Add(t);
            }
            if (anchors.Count == 0) return;
            var arches = new List<float>(anchors);
            float crown = ArcY(0f) - 0.12f;
            foreach (float end in new[] { -1f, 1f })
            {
                if (!WallFree(room, SideFacing(run * end), 0f, 0.5f, crown - 0.8f, crown + 0.2f)) continue;
                var at = c + run * end * (span / 2f);
                Skull(fine, OldBone, at - run * end * 0.3f + Vector3.up * (crown - 0.42f), Quaternion.LookRotation(-run * end), 0.36f, 2);
                anchors.Add(end * (span / 2f - 0.3f));
            }
            anchors.Sort();
            for (int i = 0; i + 1 < anchors.Count; i++)
            {
                float gap = anchors[i + 1] - anchors[i];
                if (gap > bay * 1.6f) continue;
                float sag = Mathf.Min(1f, gap * 0.21f);
                Festoon(fine, GraveBone, c + run * anchors[i] + Vector3.up * crown, c + run * anchors[i + 1] + Vector3.up * crown, sag, rng);
                if (wide <= 13f) continue;
                foreach (float s in new[] { -1f, 1f })
                {
                    float u = s * wide * 0.27f;
                    float y = ArcY(u) - 0.1f;
                    Festoon(fine, GraveBone, c + run * anchors[i] + across * u + Vector3.up * y, c + run * anchors[i + 1] + across * u + Vector3.up * y, sag * 0.85f, rng, 0.13f);
                }
            }
            bool plain = room.Kind == RoomKind.Combat && room.Feature == RoomFeature.None && room.Size.x >= 16f && room.Size.y >= 16f;
            if (!plain || room == liftRoom || h < 6f) return;
            float pick = 0f, best = float.MaxValue;
            foreach (float t in arches)
            {
                float miss = Mathf.Abs(Mathf.Abs(t) - span / 4f);
                if (Mathf.Abs(t) < 4f || NearShaft(c + run * t, 1.6f) || miss >= best) continue;
                best = miss;
                pick = t;
            }
            if (best < float.MaxValue) BoneChandelier(c + run * pick + Vector3.up * (spring + rise - 0.05f), Mathf.Min(2.2f, spring + rise - 4.4f), rng);
        }

        private static void BoneChandelier(Vector3 top, float drop, System.Random rng)
        {
            if (drop < 0.6f) return;
            var hub = top + Vector3.down * drop;
            for (float y = 0f; y < drop - 0.05f; y += 0.22f)
                LinkBone(fine, GraveBone, top + Vector3.down * y, top + Vector3.down * Mathf.Min(drop - 0.05f, y + 0.22f));
            fine.Add(MeshKit.Cylinder(1f, 0.55f, 1f, 10), OldBone, Matrix4x4.TRS(hub + Vector3.down * 0.42f, Quaternion.identity, new Vector3(0.44f, 0.1f, 0.44f)));
            for (int k = 0; k < 6; k++)
            {
                var dir = Quaternion.Euler(0f, k * 60f, 0f) * Vector3.forward;
                Skull(fine, OldBone, hub + dir * 0.17f + Vector3.down * 0.34f, Quaternion.LookRotation(dir), 0.3f, 2);
            }
            for (int k = 0; k < 6; k++)
            {
                float a = k * 60f + 30f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                var root = hub + dir * 0.26f + Vector3.down * 0.3f;
                var tip = hub + dir * 1.18f + Vector3.down * 0.04f;
                Femur(fine, OldBone, root, tip, a);
                Skull(fine, OldBone, tip, Quaternion.LookRotation(dir), 0.18f, 1);
                Candle(fine, tip + Vector3.up * 0.17f, 0.12f + (float)rng.NextDouble() * 0.1f, 0.03f);
                var sag = (root + tip) / 2f;
                LinkBone(fine, GraveBone, sag + Vector3.down * 0.03f, sag + Vector3.down * 0.36f);
                LinkBone(fine, GraveBone, sag + Vector3.down * 0.36f, sag + Vector3.down * 0.62f);
            }
            for (float y = 0.45f; y < 1.1f; y += 0.2f)
                LinkBone(fine, GraveBone, hub + Vector3.down * y, hub + Vector3.down * (y + 0.2f));
            Skull(fine, OldBone, hub + Vector3.down * 1.36f, Quaternion.Euler(10f, (float)rng.NextDouble() * 360f, 0f), 0.24f, 2);
        }

        private static void OssuaryBay(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Vector3 foot, Vector3 inward, int index, System.Random rng)
        {
            var face = foot - inward * 0.17f;
            switch (index % 3)
            {
                case 0: Loculi(room, b, face, inward, rng); break;
                case 1: SkullAlcove(room, b, face, inward, rng); break;
                default: CharnelPilaster(room, b, face, inward); break;
            }
        }

        private static void Loculi(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 face, Vector3 inward, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            float top = Mathf.Min(room.Height - 1f, 3.4f);
            int rows = top >= 3f ? 3 : 2;
            const float half = 0.98f, deep = 0.38f, plinth = 0.42f;
            float cell = (top - plinth) / rows;
            var body = face + inward * (deep / 2f);
            b.AddBox(body + inward * 0.02f + Vector3.up * (plinth / 2f), new Vector3(half * 2f + 0.36f, plinth, deep + 0.04f), Mat.StoneWall, rot);
            foreach (float s in new[] { -1f, 1f })
                b.AddBox(body + tangent * s * (half + 0.09f) + Vector3.up * (top / 2f), new Vector3(0.18f, top, deep), Mat.StoneWall, rot);
            b.AddBox(body + Vector3.up * (plinth + (top - plinth) / 2f), new Vector3(0.12f, top - plinth, deep - 0.04f), Mat.StoneWall, rot);
            for (int r = 1; r <= rows; r++)
                b.AddBox(body + Vector3.up * (plinth + r * cell - 0.05f), new Vector3(half * 2f, 0.1f, deep), Mat.StoneWall, rot);
            fine.AddBox(body + inward * 0.05f + Vector3.up * (top + 0.08f), new Vector3(half * 2f + 0.56f, 0.16f, deep + 0.12f), Mat.StoneWall, rot);
            for (int r = 0; r < rows; r++)
                for (int k = -1; k <= 1; k += 2)
                {
                    float y0 = plinth + r * cell, tall = cell - 0.1f;
                    var floor = face + tangent * (k * half / 2f) + Vector3.up * y0;
                    fine.AddBox(floor + inward * (CharnelDepth + 0.012f) + Vector3.up * (tall / 2f), new Vector3(half - 0.1f, tall, 0.02f), Mat.Dark, rot);
                    switch (rng.Next(5))
                    {
                        case 0:
                        case 1:
                            Skull(fine, GraveBone, floor + inward * 0.25f + tangent * (R() - 0.5f) * 0.3f, rot * Quaternion.Euler(0f, (R() - 0.5f) * 50f, 0f), 0.2f, 1);
                            for (int f = 0; f < 2; f++)
                                Femur(fine, GraveBone, floor + inward * (0.15f + f * 0.06f) - tangent * 0.36f + Vector3.up * 0.03f, floor + inward * (0.13f + f * 0.07f) + tangent * 0.36f + Vector3.up * 0.03f, f * 40f);
                            break;
                        case 2:
                            fine.AddBox(floor + inward * (deep - 0.05f) + Vector3.up * (tall / 2f), new Vector3(half - 0.1f, tall - 0.02f, 0.06f), Mat.StoneWall, rot);
                            fine.AddBox(floor + inward * (deep - 0.015f) + Vector3.up * (tall / 2f), new Vector3(0.035f, tall * 0.55f, 0.012f), Mat.Dark, rot);
                            fine.AddBox(floor + inward * (deep - 0.015f) + Vector3.up * (tall * 0.6f), new Vector3((half - 0.1f) * 0.4f, 0.035f, 0.012f), Mat.Dark, rot);
                            break;
                        case 3:
                            Skull(fine, GraveBone, floor + inward * 0.24f + Vector3.up * 0.07f, rot * Quaternion.Euler(0f, (R() - 0.5f) * 60f, 90f), 0.2f, 1);
                            Candle(fine, floor + inward * 0.2f + tangent * 0.26f, 0.1f + R() * 0.1f, 0.028f);
                            break;
                    }
                }
        }

        private static void SkullAlcove(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 face, Vector3 inward, System.Random rng)
        {
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            const float r = 0.95f;
            float spring = Mathf.Min(2.4f, room.Height - r - 0.9f);
            if (spring < 1.75f)
            {
                CharnelPilaster(room, b, face, inward);
                return;
            }
            foreach (float s in new[] { -1f, 1f })
                b.AddBox(face + tangent * s * (r + 0.15f) + inward * 0.16f + Vector3.up * (spring / 2f), new Vector3(0.3f, spring, 0.32f), Mat.StoneWall, rot);
            SegmentArch(b, face + inward * 0.16f, tangent, r * 2f, spring, r, 0.32f, 0.3f, Mat.StoneWall, 10);
            var back = face + inward * (CharnelDepth + 0.012f);
            fine.AddBox(back + Vector3.up * ((spring + 0.9f) / 2f), new Vector3(r * 2f, spring - 0.9f, 0.02f), Mat.Dark, rot);
            for (int k = 0; k < 4; k++)
            {
                float y0 = k * r / 4f, y1 = (k + 1) * r / 4f, hw = Mathf.Sqrt(Mathf.Max(0f, r * r - Sq((y0 + y1) / 2f)));
                fine.AddBox(back + Vector3.up * (spring + (y0 + y1) / 2f), new Vector3(hw * 2f, y1 - y0, 0.02f), Mat.Dark, rot);
            }
            b.AddBox(face + inward * 0.17f + Vector3.up * 0.45f, new Vector3(r * 2f - 0.04f, 0.9f, 0.3f), Mat.Charnel, rot);
            b.AddBox(face + inward * 0.2f + Vector3.up * 0.94f, new Vector3(r * 2f + 0.1f, 0.08f, 0.4f), Mat.StoneWall, rot);
            int[] rows = { 4, 3, 2, 1 };
            for (int row = 0; row < rows.Length; row++)
                for (int k = 0; k < rows[row]; k++)
                {
                    float t = (k - (rows[row] - 1) / 2f) * 0.2f;
                    Skull(fine, OldBone, face + inward * (0.27f - row * 0.035f) + tangent * t + Vector3.up * (0.98f + row * 0.19f), rot * Quaternion.Euler(-4f, ((float)rng.NextDouble() - 0.5f) * 24f, 0f), 0.21f, 2);
                }
            for (int k = -4; k <= 4; k++)
            {
                float a = k * 20f * Mathf.Deg2Rad;
                var radial = tangent * Mathf.Sin(a) + Vector3.up * Mathf.Cos(a);
                Skull(fine, OldBone, face + inward * 0.33f + Vector3.up * spring + radial * (r + 0.1f), Quaternion.LookRotation(inward, radial), 0.16f, 0);
            }
            foreach (float s in new[] { -1f, 1f }) Candle(fine, face + inward * 0.26f + tangent * s * 0.74f + Vector3.up * 0.98f, s > 0f ? 0.22f : 0.15f, 0.032f);
        }

        private static void CharnelPilaster(DungeonLayout.Room room, MeshKit.Batcher b, Vector3 face, Vector3 inward)
        {
            var tangent = Vector3.Cross(Vector3.up, inward);
            var rot = Quaternion.LookRotation(inward);
            float h = room.Height;
            b.AddBox(face + inward * 0.22f + Vector3.up * (h / 2f), new Vector3(0.84f, h, 0.44f), Mat.Charnel, rot);
            b.AddBox(face + inward * 0.27f + Vector3.up * 0.2f, new Vector3(1.04f, 0.4f, 0.54f), Mat.StoneWall, rot);
            fine.AddBox(face + inward * 0.27f + Vector3.up * (h - 0.2f), new Vector3(1.04f, 0.4f, 0.54f), Mat.StoneWall, rot);
            for (float y = 1.25f; y < h - 0.8f; y += 2f)
                for (int k = -1; k <= 1; k++)
                    Skull(fine, OldBone, face + inward * 0.47f + tangent * (k * 0.25f) + Vector3.up * y, rot * Quaternion.Euler(0f, k * 12f, 0f), 0.27f, 1);
        }

        private static void OssuaryDoor(Vector3 front, Vector3 normal, Vector3 tangent, float roomHeight, MeshKit.Batcher b, System.Random rng)
        {
            var inward = -normal;
            var rot = Quaternion.LookRotation(inward);
            float door = DungeonLayout.CorridorWidth, ch = DungeonLayout.CorridorHeight;
            foreach (float s in new[] { -1f, 1f })
            {
                var jamb = front + tangent * s * (door / 2f + 0.36f);
                b.AddBox(jamb + inward * 0.13f + Vector3.up * (ch / 2f), new Vector3(0.6f, ch, 0.26f), Mat.Charnel, rot);
                b.AddBox(jamb + inward * 0.16f + Vector3.up * 0.18f, new Vector3(0.68f, 0.36f, 0.32f), Mat.StoneWall, rot);
                Skull(fine, OldBone, jamb + inward * 0.3f + Vector3.up * (ch - 0.62f), rot, 0.3f, 2);
            }
            float lintelTop = Mathf.Min(ch + 0.62f, roomHeight - 0.12f);
            if (lintelTop - ch > 0.25f)
            {
                b.AddBox(front + inward * 0.17f + Vector3.up * ((ch + lintelTop) / 2f), new Vector3(door + 1.36f, lintelTop - ch, 0.34f), Mat.StoneWall, rot);
                const int n = 13;
                for (int k = 0; k < n; k++)
                    Skull(fine, OldBone, front + inward * 0.38f + tangent * ((k - (n - 1) / 2f) * (door + 1f) / n) + Vector3.up * (ch + 0.1f), rot * Quaternion.Euler(-10f, ((float)rng.NextDouble() - 0.5f) * 14f, 0f), 0.19f, 0);
            }
            if (roomHeight - lintelTop < 1.35f) return;
            Femur(fine, OldBone, front + inward * 0.12f + tangent * 0.62f + Vector3.up * (lintelTop + 0.05f), front + inward * 0.12f - tangent * 0.62f + Vector3.up * (lintelTop + 1.05f));
            Femur(fine, OldBone, front + inward * 0.14f - tangent * 0.62f + Vector3.up * (lintelTop + 0.05f), front + inward * 0.14f + tangent * 0.62f + Vector3.up * (lintelTop + 1.05f), 90f);
            Skull(fine, OldBone, front + inward * 0.42f + Vector3.up * (lintelTop - 0.05f), rot * Quaternion.Euler(-8f, 0f, 0f), 0.62f, 2);
        }

        private static void OssuaryRib(Vector3 p, Vector3 axis, Vector3 side, float w, float h, MeshKit.Batcher dressing, System.Random rng)
        {
            const float rise = 0.85f;
            float spring = h - rise - 0.06f;
            var rot = Quaternion.LookRotation(axis);
            foreach (float s in new[] { -1f, 1f })
            {
                var foot = p + side * s * (w / 2f - 0.19f);
                dressing.AddBox(foot + Vector3.up * (spring / 2f), new Vector3(0.38f, spring, 0.44f), Mat.StoneWall, rot);
                fine.AddBox(foot + Vector3.up * (spring - 0.09f), new Vector3(0.5f, 0.18f, 0.56f), Mat.StoneWall, rot);
                fine.AddBox(foot + Vector3.up * 0.15f, new Vector3(0.48f, 0.3f, 0.54f), Mat.StoneWall, rot);
            }
            SegmentArch(soft, p, side, w, spring, rise, 0.44f, 0.34f, Mat.StoneWall, 9);
            float dir = rng.Next(2) == 0 ? 1f : -1f;
            Skull(fine, OldBone, p + axis * dir * 0.3f + Vector3.up * (spring + rise - 0.3f), Quaternion.LookRotation(axis * dir) * Quaternion.Euler(14f, 0f, 0f), 0.26f, 1);
        }

        private static void OssuaryClutter(Vector3 foot, Vector3 axis, Vector3 side, float s, float h, MeshKit.Batcher dressing, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var wallward = side * s;
            var face = Quaternion.LookRotation(-wallward);
            switch (rng.Next(6))
            {
                case 0:
                    dressing.AddBox(foot + wallward * 0.12f + Vector3.up * 0.06f, new Vector3(1.05f, 0.12f, 0.5f), Mat.StoneWall, face);
                    for (int row = 0; row < 4; row++)
                        for (int k = 0; k < 4 - row; k++)
                            Skull(fine, OldBone, foot + wallward * (0.14f + row * 0.04f) + axis * ((k - (3 - row) / 2f) * 0.21f) + Vector3.up * (0.12f + row * 0.19f), face * Quaternion.Euler(0f, (R() - 0.5f) * 24f, 0f), 0.21f, 1);
                    break;
                case 1:
                    for (int i = 0; i < 6; i++)
                    {
                        var a = foot + new Vector3((R() - 0.5f) * 0.9f, 0.04f, (R() - 0.5f) * 0.9f);
                        Femur(fine, GraveBone, a, a + Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward * (0.36f + R() * 0.12f) + Vector3.up * (R() * 0.12f), R() * 180f);
                    }
                    for (int i = 0; i < 2; i++)
                        Skull(fine, GraveBone, foot + new Vector3((R() - 0.5f) * 0.6f, 0.08f, (R() - 0.5f) * 0.6f), Quaternion.Euler(R() * 30f, R() * 360f, 70f + R() * 40f), 0.2f, 1);
                    break;
                case 2:
                    Skull(fine, OldBone, foot, face * Quaternion.Euler(0f, (R() - 0.5f) * 30f, 0f), 0.22f, 2);
                    Candle(fine, foot + Vector3.up * 0.2f - face * Vector3.forward * 0.015f, 0.16f, 0.032f);
                    for (int i = 0; i < 3; i++)
                    {
                        var at = foot + Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward * (0.26f + R() * 0.2f);
                        Candle(fine, at, 0.08f + R() * 0.18f, 0.03f);
                    }
                    break;
                case 3:
                    Props.Cobweb(lights, foot + wallward * 0.45f + Vector3.up * (h - 0.04f), -wallward, axis * (R() < 0.5f ? 1f : -1f), 0.8f + R() * 0.5f);
                    break;
                case 4:
                    var lean = face * Quaternion.Euler(-12f, (R() - 0.5f) * 8f, 0f);
                    dressing.AddBox(foot + wallward * 0.28f + Vector3.up * 0.73f, new Vector3(1.1f, 1.5f, 0.14f), Mat.StoneWall, lean);
                    var slabFront = foot + wallward * 0.28f + Vector3.up * 0.73f + lean * Vector3.forward * 0.075f;
                    fine.AddBox(slabFront + lean * Vector3.up * 0.1f, new Vector3(0.06f, 0.8f, 0.012f), Mat.Dark, lean);
                    fine.AddBox(slabFront + lean * Vector3.up * 0.3f, new Vector3(0.44f, 0.06f, 0.012f), Mat.Dark, lean);
                    break;
                default:
                    float size = 0.62f + R() * 0.2f;
                    Props.Crate(dressing, foot, size, R() * 90f);
                    Skull(fine, GraveBone, foot + Vector3.up * size, face * Quaternion.Euler(0f, (R() - 0.5f) * 40f, 0f), 0.2f, 1);
                    break;
            }
        }

        private static void OssuaryFloor(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            int bones = Mathf.RoundToInt(room.Size.x * room.Size.y / 60f);
            for (int i = 0; i < bones; i++)
            {
                if (!FloorSpot(room, rng, 1.2f, out var at)) continue;
                at.y += 0.035f;
                if (R() < 0.25f) Skull(fine, GraveBone, at + Vector3.up * 0.04f, Quaternion.Euler(R() * 20f, R() * 360f, 80f + R() * 20f), 0.2f, 1);
                else Femur(fine, GraveBone, at, at + Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward * (0.3f + R() * 0.16f), R() * 180f);
            }
            int mounds = 2 + rng.Next(3);
            for (int k = 0; k < mounds; k++)
            {
                int side = rng.Next(4);
                if (room.Balconies.Contains(side)) continue;
                WallFrame(room, side, out var face, out var tangent, out var outward);
                float len = Mathf.Abs(tangent.x) > 0.5f ? room.Size.x : room.Size.y;
                float t = (R() - 0.5f) * (len - 4f);
                if (!WallFree(room, side, t, 1.6f, 0f, 1f)) continue;
                var at = face + tangent * t - outward * 0.7f;
                if (DungeonLayout.InLowArea(room, at) || room.RaisedAt(at) > 0.05f) continue;
                soft.Add(MeshKit.Ball(1f, 9, 5), Mat.Flagstone, Matrix4x4.TRS(at, Quaternion.LookRotation(tangent), new Vector3(0.75f + R() * 0.3f, 0.26f, 1.4f + R() * 0.8f)));
                for (int j = 0; j < 3; j++)
                {
                    var root = at + tangent * ((R() - 0.5f) * 1.4f) - outward * (R() * 0.3f);
                    Femur(fine, GraveBone, root, root + (Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward * 0.3f + Vector3.up * 0.18f), R() * 180f);
                }
                Skull(fine, GraveBone, at - outward * 0.2f + Vector3.down * 0.02f, Quaternion.LookRotation(-outward) * Quaternion.Euler(-25f, (R() - 0.5f) * 60f, 0f), 0.22f, 1);
            }
        }

        private static void OssuaryArena(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, Vector3 back, Vector3 across, Vector3 wall, float width, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var c = room.Center;
            float h = room.Height;
            var inward = -back;
            var rot = Quaternion.LookRotation(inward);
            var throne = c + back * (room.Size.y / 2f - 2.5f);
            throne.y = c.y + room.RaisedAt(throne);
            float sy = Mathf.Min(h - 2.4f, 8f);
            var centre = wall + Vector3.up * sy;
            for (int k = 0; k < 18; k++)
            {
                float deg = k * 20f;
                if (deg > 225f && deg < 315f) continue;
                float a = deg * Mathf.Deg2Rad;
                var dir = across * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
                Femur(fine, OldBone, centre + dir * 1.55f + inward * 0.14f, centre + dir * (2.65f + (k % 2) * 0.8f) + inward * 0.14f, k * 37f);
            }
            Femur(fine, OldBone, centre - (across + Vector3.up) * 1.6f + inward * 0.32f, centre + (across + Vector3.up) * 1.6f + inward * 0.32f);
            Femur(fine, OldBone, centre + (across - Vector3.up) * 1.6f + inward * 0.36f, centre - (across - Vector3.up) * 1.6f + inward * 0.36f, 90f);
            Skull(fine, OldBone, centre + inward * 0.95f + Vector3.down * 1.25f, rot * Quaternion.Euler(10f, 0f, 0f), 2.3f, 2);
            foreach (float s in new[] { -1f, 1f })
            {
                var at = throne + across * s * 4.7f + inward * 0.4f;
                at.y = c.y + room.RaisedAt(at);
                b.AddBox(at + Vector3.up * 0.25f, new Vector3(2.6f, 0.5f, 2.2f), Mat.StoneWall, rot);
                b.AddBox(at + Vector3.up * 0.75f, new Vector3(1.9f, 0.5f, 1.6f), Mat.StoneWall, rot);
                int[] cols = { 4, 3, 2, 1 }, deep = { 3, 2, 1, 1 };
                for (int layer = 0; layer < cols.Length; layer++)
                    for (int i = 0; i < cols[layer]; i++)
                        for (int j = 0; j < deep[layer]; j++)
                        {
                            var p = at + across * ((i - (cols[layer] - 1) / 2f) * 0.36f) + inward * ((j - (deep[layer] - 1) / 2f) * 0.36f) + Vector3.up * (1f + layer * 0.27f);
                            Skull(fine, OldBone, p, rot * Quaternion.Euler(0f, (R() - 0.5f) * 80f, 0f), 0.3f, 2);
                        }
                Candle(fine, at + Vector3.up * 2.08f, 0.22f, 0.035f);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var face = wall + back * 0.05f + across * s * (width / 2f - 2.2f);
                CharnelPilaster(room, b, face, inward);
            }
            float anchorY = Mathf.Min(h - 1.6f, 8.5f);
            float depth = Mathf.Abs(back.x) > 0.5f ? room.Size.x : room.Size.y;
            foreach (float s in new[] { -1f, 1f })
            {
                int sideIdx = SideFacing(across * s);
                var wallMid = c + across * s * (width / 2f);
                var spots = new List<Vector3>();
                for (float t = -depth / 2f + 2.2f; t <= depth / 2f - 2.2f; t += 4.4f)
                {
                    float along = Vector3.Dot(back * t, Mathf.Abs(back.x) > 0.5f ? Vector3.right : Vector3.forward);
                    if (!WallFree(room, sideIdx, along, 0.4f, anchorY - 0.8f, anchorY + 0.3f)) continue;
                    var p = wallMid + back * t - across * s * 0.3f + Vector3.up * anchorY;
                    Skull(fine, OldBone, p + Vector3.down * 0.42f, Quaternion.LookRotation(-across * s), 0.36f, 2);
                    spots.Add(p);
                }
                for (int i = 0; i + 1 < spots.Count; i++) Festoon(fine, GraveBone, spots[i], spots[i + 1], 1.1f, rng, 0.17f);
            }
            for (int k = 0; k < 9; k++)
            {
                float a = Mathf.Lerp(-55f, 55f, k / 8f) * Mathf.Deg2Rad;
                var dir = inward * Mathf.Cos(a) + across * Mathf.Sin(a);
                var at = throne + dir * 4.4f;
                at.y = c.y + room.RaisedAt(at);
                Skull(fine, OldBone, at, Quaternion.LookRotation(dir), 0.22f, 1);
                Candle(fine, at + Vector3.up * 0.2f, 0.12f + R() * 0.12f, 0.032f);
            }
        }
    }
}
