using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static void DressLift(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher structure, MeshKit.Batcher b, Transform lights)
        {
            var rot = Quaternion.LookRotation(f.Back);
            var winch = room.FeatureSpots[0];
            var deck = room.FeatureSpots[1];
            var c = room.FeatureSpots[2];
            var oldBone = Tinted(Mat.Bone, new Color(0.8f, 0.73f, 0.6f));
            b.AddBox(deck + Vector3.up * 0.01f, new Vector3(3.9f, 0.02f, 3.9f), Mat.Dark, rot);
            foreach (float s in new[] { -1f, 1f })
                b.AddBox(deck + f.Across * s * 3.1f + Vector3.up * SideShrine.DeckBeam / 2f, new Vector3(0.36f, SideShrine.DeckBeam, 0.36f), Mat.Wood, rot);
            b.AddBox(deck + Vector3.up * (SideShrine.DeckBeam + 0.15f), new Vector3(6.8f, 0.3f, 0.42f), Mat.Wood, rot);
            b.AddBox(winch + Vector3.up * 0.015f, new Vector3(2.2f, 0.03f, 1.8f), Mat.Dark, rot);
            var skull = MeshKit.Ball(0.13f, 6, 4);
            var rng = new System.Random(room.DecorSeed);
            for (int i = 0; i < 7; i++)
            {
                var at = deck + f.Across * ((float)rng.NextDouble() - 0.5f) * 8f + f.Back * ((float)rng.NextDouble() - 0.5f) * 6f;
                if ((at - deck).sqrMagnitude < 4.5f) continue;
                b.Add(skull, oldBone, Matrix4x4.TRS(at + Vector3.up * 0.1f, Quaternion.Euler(0f, i * 53f, 18f), Vector3.one));
                b.AddBox(at + new Vector3(0.3f, 0.05f, -0.2f), new Vector3(0.55f, 0.07f, 0.07f), oldBone, Quaternion.Euler(0f, i * 31f, 0f));
            }
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.5f), -f.HalfBack * 0.3f), theme.TorchColor);
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.5f, f.HalfBack - 1.5f), theme.TorchColor);

            float w = DungeonLayout.LiftAlcove, h = DungeonLayout.LiftAlcoveHeight, full = w + WallThickness * 2f;
            structure.AddBox(c + Vector3.down * FloorThickness / 2f, new Vector3(full, FloorThickness, full), Mat.Flagstone);
            structure.AddBox(c + Vector3.up * (h + FloorThickness / 2f), new Vector3(full, FloorThickness, full), Mat.StoneWall);
            for (int k = 0; k < 4; k++)
            {
                var dir = DungeonLayout.Dir[k];
                var o = new Vector3(dir.x, 0f, dir.y);
                var perp = new Vector3(-o.z, 0f, o.x);
                structure.AddBox(c + o * (w / 2f + WallThickness / 2f) + Vector3.up * h / 2f, dir.y != 0 ? new Vector3(full, h, WallThickness) : new Vector3(WallThickness, h, full), Mat.StoneWall);
                var wallRot = Quaternion.LookRotation(o);
                b.AddBox(c + o * (w / 2f - 0.22f) + Vector3.up * 0.3f, new Vector3(w - 1.4f, 0.6f, 0.4f), oldBone, wallRot);
                for (int i = -2; i <= 2; i++)
                    for (int row = 0; row < 2; row++)
                        b.Add(skull, oldBone, Matrix4x4.TRS(c + o * (w / 2f - 0.12f) + perp * i * 1.1f + Vector3.up * (1.0f + row * 0.7f), Quaternion.Euler(0f, k * 90f + i * 11f, 0f), Vector3.one * 1.1f));
            }
            b.AddBox(c + Vector3.up * 0.06f, new Vector3(3f, 0.12f, 3f), Mat.Wood, rot);
            b.AddBox(c + Vector3.up * (h - 0.4f), new Vector3(0.14f, 0.8f, 0.14f), Mat.Steel);
            Props.WallTorch(lights, c + new Vector3(0f, 2.2f, -w / 2f + 0.15f), Vector3.forward, false, theme.TorchColor);
            Props.WallTorch(lights, c + new Vector3(0f, 2.2f, w / 2f - 0.15f), Vector3.back, false, theme.TorchColor);
        }

        private static void DressWardingBell(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher b, Transform lights)
        {
            var rot = Quaternion.LookRotation(f.Back);
            var bell = room.FeatureSpots[0];
            var rope = room.FeatureSpots[1];
            var ward = new Color(0.45f, 0.75f, 0.8f);
            b.Add(MeshKit.Cylinder(3.2f, 3.2f, 0.02f, 24), Mat.Steel, Matrix4x4.Translate(bell + Vector3.up * 0.012f));
            b.Add(MeshKit.Cylinder(3.0f, 3.0f, 0.03f, 24), Mat.Dark, Matrix4x4.Translate(bell + Vector3.up * 0.02f));
            for (int i = 0; i < 8; i++)
            {
                var spot = bell + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 3.5f;
                b.AddBox(spot + Vector3.up * 0.45f, new Vector3(0.3f, 0.9f, 0.22f), Tinted(Mat.StoneWall, ward * 0.8f), Quaternion.Euler(0f, i * 45f, 0f));
            }
            b.AddBox(rope + Vector3.up * 0.03f, new Vector3(1f, 0.06f, 1f), Mat.Dark, rot);
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.5f, -f.HalfBack * 0.4f), ward);
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.5f), -f.HalfBack * 0.4f), ward);
            Props.Candelabra(lights, b, f.At(0f, f.HalfBack - 1.5f), ward);
        }

        private static void DressScryingPool(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher b, Transform lights)
        {
            var basin = room.FeatureSpots[0];
            var water = new Color(0.5f, 0.8f, 0.9f);
            b.Add(MeshKit.Cylinder(3.2f, 3.2f, 0.02f, 24), Mat.Dark, Matrix4x4.Translate(basin + Vector3.up * 0.012f));
            b.Add(MeshKit.Cylinder(2.7f, 2.7f, 0.03f, 24), Mat.Flagstone, Matrix4x4.Translate(basin + Vector3.up * 0.02f));
            for (int i = 0; i < 4; i++)
            {
                var yaw = Quaternion.Euler(0f, i * 90f + 45f, 0f);
                var spot = basin + yaw * Vector3.forward * 3.6f;
                b.AddBox(spot + Vector3.up * 1.2f, new Vector3(0.55f, 2.4f, 0.5f), Mat.StoneWall, yaw * Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 3f : -3f)));
                Props.Candles(lights, basin + yaw * Vector3.forward * 1.9f, water);
            }
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.5f, -f.HalfBack * 0.4f), water);
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.5f), -f.HalfBack * 0.4f), water);
        }
    }
}
