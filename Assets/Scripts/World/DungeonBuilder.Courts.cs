using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private const float CloisterSpring = 2.7f, CloisterRise = 1.2f, CisternSpring = 2.3f, CisternRise = 1.7f, PylonSpring = 2.8f;
        private static readonly Color CoalFire = new Color(1f, 0.5f, 0.2f);

        // Rooms whose middle rises past a roofed walk: the shaft of light is theirs, and a kit's vault would hang inside it.
        private static bool OpenCourt(DungeonLayout.Room room) => room.Feature == RoomFeature.SunkenCourt || room.Feature == RoomFeature.Sinkhole;

        private static bool OwnShaft(DungeonLayout.Room room) => OpenCourt(room) || room.Feature == RoomFeature.Beggar || room.Feature == RoomFeature.Draught;

        // Arches between neighbours in `posts`, distances along `run` from `line`; a gap wider than `widest` stays open.
        private static void Arcade(MeshKit.Batcher b, Vector3 line, Vector3 run, List<float> posts, float half, float spring, float rise, float top, float deep, float widest = 7f)
        {
            var rot = Quaternion.LookRotation(run);
            posts.Sort();
            for (int i = 1; i < posts.Count; i++)
            {
                float width = posts[i] - posts[i - 1] - half * 2f;
                if (width < 0.5f || width > widest) continue;
                Spandrel(b, line + run * ((posts[i] + posts[i - 1]) / 2f), rot, width, spring, rise, top, deep);
            }
        }

        private static List<float> Mirrored(params float[] at)
        {
            var all = new List<float>();
            foreach (float t in at)
            {
                all.Add(t);
                all.Add(-t);
            }
            return all;
        }

        private static void RoofBeams(DungeonLayout.Room room, Rect open)
        {
            float y = room.Height - 0.35f;
            foreach (float s in new[] { -0.25f, 0.25f })
            {
                soft.AddBox(new Vector3(open.center.x + s * open.width, y, open.center.y), new Vector3(0.45f, 0.5f, open.height), Mat.Wood);
                soft.AddBox(new Vector3(open.center.x, y - 0.1f, open.center.y + s * open.height), new Vector3(open.width, 0.5f, 0.45f), Mat.Wood);
            }
        }

        private static void DressCloister(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var c = room.Center;
            float line = room.Low.width / 2f + DungeonLayout.CourtPier;
            foreach (float s in new[] { -1f, 1f })
                foreach (var run in new[] { Vector3.right, Vector3.forward })
                    Arcade(b, c + new Vector3(run.z, 0f, run.x) * (s * line), run, Mirrored(DungeonLayout.CloisterPiers[0], DungeonLayout.CloisterPiers[1], line), DungeonLayout.CourtPier, CloisterSpring, CloisterRise, DungeonLayout.CourtWalkHeight, 0.7f);
            RoofBeams(room, room.Low);
            var court = new Vector3(room.Low.center.x, -DungeonLayout.SunkenDepth, room.Low.center.y);
            LightShaft(lights, court, room.Height + DungeonLayout.SunkenDepth, 3f, theme.ShaftColor, b);
            PointGlow(lights, "CourtSky", court + Vector3.up * 8f, theme.ShaftColor, 15f, 4f);
        }

        private static void CisternVault(DungeonLayout.Room room, MeshKit.Batcher b)
        {
            foreach (var run in new[] { Vector3.right, Vector3.forward })
                foreach (float s in new[] { -1f, 1f })
                    foreach (float line in DungeonLayout.CisternLines)
                        Arcade(b, room.Center + new Vector3(run.z, 0f, run.x) * (s * line), run, Mirrored(DungeonLayout.CisternLines), DungeonLayout.CisternColumn * 0.8f, CisternSpring, CisternRise, room.Height, 0.55f);
        }

        private static void DressBladeGates(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            bool alongX = DungeonLayout.PendulumsAlongX(room);
            var run = alongX ? Vector3.right : Vector3.forward;
            var across = alongX ? Vector3.forward : Vector3.right;
            foreach (var m in room.Stonework)
            {
                if (m.Kind != DungeonLayout.MasonryKind.Overhead) continue;
                Spandrel(b, m.At, Quaternion.LookRotation(across), DungeonLayout.BladeGate * 2f, 2.3f, 1.5f, DungeonLayout.BladeGateHeight, 0.6f);
                var outward = run * Mathf.Sign(Vector3.Dot(m.At - room.Center, run));
                foreach (float s in new[] { -1f, 1f })
                    Props.WallTorch(lights, m.At + across * (s * (DungeonLayout.BladeGate + 1.1f)) + outward * 0.3f + Vector3.up * 2.4f, outward, false, new Color(1f, 0.35f, 0.2f));
            }
        }

        private static void DressCanyon(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var run = room.Balconies.Contains(0) ? Vector3.right : Vector3.forward;
            foreach (float s in new[] { -1f, 1f })
            {
                var at = room.Center + run * (s * 7.5f) + Vector3.up * 6.4f;
                Props.Chandelier(lights, b, at, CeilingAt(room, at) - at.y, theme.TorchColor);
            }
            foreach (int side in room.Balconies)
            {
                var d = DungeonLayout.Dir[side];
                var outward = new Vector3(d.x, 0f, d.y);
                var rail = room.Center + outward * ((run.x > 0f ? room.Size.y : room.Size.x) / 2f - DungeonLayout.BalconyDepth - 0.06f) + Vector3.up * (DungeonLayout.BalconyHeight - 0.1f);
                foreach (float t in new[] { -12f, -7f, 7f, 12f }) Props.Banner(lights, rail + run * t, -outward, theme.BrazierColor * 0.6f);
            }
        }

        private static void DressDeckFront(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var (deck, top) = room.Decks[0];
            bool alongX = deck.width >= deck.height;
            var run = alongX ? Vector3.right : Vector3.forward;
            var mid = new Vector3(deck.center.x, 0f, deck.center.y);
            var posts = new List<float>();
            var line = mid;
            foreach (var m in room.Stonework)
            {
                posts.Add(Vector3.Dot(m.At - mid, run));
                line = mid + Vector3.Project(m.At - mid, alongX ? Vector3.forward : Vector3.right);
            }
            var front = Vector3.Normalize(line - mid);
            foreach (var m in room.Stonework) Props.WallTorch(lights, m.At + front * DungeonLayout.DeckPier + Vector3.up * 2.1f, front, false, theme.TorchColor);
            float under = top - DungeonLayout.DeckThickness;
            Arcade(b, line, run, posts, DungeonLayout.DeckPier, under - 1.15f, 0.85f, under, 0.6f, 5.2f);
            foreach (float s in new[] { -1f, 1f })
                PointGlow(lights, "UnderDeck", mid + run * (s * (alongX ? deck.width : deck.height) * 0.3f) + Vector3.up * (under - 0.9f), CoalFire, 9f, 3.4f);
        }

        private static void DressSinkhole(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var pit = room.Hollow;
            var floor = new Vector3(pit.center.x, -SinkholeDepth, pit.center.y);
            LightShaft(lights, floor, room.Height + SinkholeDepth, 4f, theme.ShaftColor, b);
            PointGlow(lights, "CaveInSky", new Vector3(pit.center.x, 7f, pit.center.y), theme.ShaftColor, 15f, 4f);
            RoofBeams(room, pit);
            var rng = new System.Random(room.DecorSeed ^ 0x5147);
            float R(float a, float z) => Mathf.Lerp(a, z, (float)rng.NextDouble());
            for (int side = 0; side < 4; side++)
                for (float t = 0f; t < 1f; t += 0.09f)
                {
                    bool alongX = side % 2 == 0;
                    float x = alongX ? Mathf.Lerp(pit.xMin, pit.xMax, t) : side == 1 ? pit.xMax : pit.xMin;
                    float z = alongX ? (side == 0 ? pit.yMax : pit.yMin) : Mathf.Lerp(pit.yMin, pit.yMax, t);
                    var size = new Vector3(R(0.7f, 1.6f), R(0.4f, 1.1f), R(0.7f, 1.6f));
                    soft.AddBox(new Vector3(x, DungeonLayout.CourtWalkHeight + R(-0.1f, 0.7f), z), size, Mat.Rubble, Quaternion.Euler(R(-16f, 16f), R(0f, 90f), R(-16f, 16f)));
                }
        }

        private static void DressChasm(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var c = room.Center;
            float width = DungeonLayout.ChasmBridge + 0.5f;
            foreach (float s in new[] { -1f, 1f })
                foreach (var way in new[] { Vector3.right, Vector3.forward })
                {
                    float reach = (way.x > 0f ? room.Pit.width : room.Pit.height) / 2f + DungeonLayout.PylonHalf + 0.3f;
                    var gate = c + way * (s * reach);
                    Spandrel(b, gate, Quaternion.LookRotation(new Vector3(way.z, 0f, way.x)), width, PylonSpring, 1.1f, DungeonLayout.PylonHeight, 0.7f);
                    if (way.x > 0f) continue;
                    foreach (float e in new[] { -1f, 1f })
                        Props.Brazier(lights, gate + Vector3.right * (e * (width / 2f + DungeonLayout.PylonHalf)) + Vector3.up * DungeonLayout.PylonHeight, CoalFire, false);
                }
        }
    }
}
