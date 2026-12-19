using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static void DressFloodgate(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher b, Transform lights)
        {
            var rot = Quaternion.LookRotation(f.Back);
            var pool = room.FeatureSpots[1];
            var size = new Vector2(8.4f, 6f);
            var silt = new Color(0.16f, 0.13f, 0.1f);
            var stone = theme.StoneTint * 0.8f;
            b.AddBox(pool + Vector3.up * 0.012f, new Vector3(size.x, 0.02f, size.y), Mat.Dark, silt, rot);
            foreach (float s in new[] { -1f, 1f })
            {
                b.AddBox(pool + f.Across * s * (size.x / 2f + 0.15f) + Vector3.up * 0.18f, new Vector3(0.3f, 0.36f, size.y + 0.6f), Mat.StoneWall, stone, rot);
                b.AddBox(pool + f.Back * s * (size.y / 2f + 0.15f) + Vector3.up * 0.18f, new Vector3(size.x + 0.6f, 0.36f, 0.3f), Mat.StoneWall, stone, rot);
            }
            var skull = MeshKit.Ball(0.13f, 6, 4);
            for (int i = 3; i < room.FeatureSpots.Count; i++)
            {
                var at = room.FeatureSpots[i];
                b.AddBox(at + Vector3.up * 0.03f, new Vector3(1.8f, 0.03f, 1.8f), Mat.Dark, silt * 0.7f, Quaternion.Euler(0f, i * 37f, 0f));
                b.Add(skull, Mat.Bone, Matrix4x4.TRS(at + new Vector3(0.3f, 0.1f, -0.2f), Quaternion.Euler(0f, i * 53f, 20f), Vector3.one));
                b.AddBox(at + new Vector3(-0.3f, 0.06f, 0.3f), new Vector3(0.5f, 0.07f, 0.07f), Mat.Bone, Quaternion.Euler(0f, i * 29f, 0f));
            }
            b.AddBox(room.FeatureSpots[0] + Vector3.up * 0.015f, new Vector3(2.4f, 0.03f, 1.6f), Mat.Dark, silt, rot);
            FloodgatePool.Build(lights, pool, size, rot, room.Id, theme.WaterColor);
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.5f, f.HalfBack - 1.5f), theme.TorchColor);
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.5f), f.HalfBack - 1.5f), theme.TorchColor);
        }

        private static void DressGibbet(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher b, Transform lights)
        {
            var stain = new Color(0.2f, 0.06f, 0.05f);
            var skull = MeshKit.Ball(0.13f, 6, 4);
            for (int i = 0; i < room.FeatureSpots.Count; i++)
            {
                var at = room.FeatureSpots[i];
                b.Add(MeshKit.Cylinder(0.9f, 0.9f, 0.02f, 12), Tinted(Mat.Dark, stain), Matrix4x4.Translate(at + Vector3.up * 0.012f));
                b.AddBox(at + Vector3.up * (Breakable.GibbetCeiling - 0.04f), new Vector3(0.5f, 0.08f, 0.5f), Mat.Steel);
                b.Add(skull, Mat.Bone, Matrix4x4.TRS(at + new Vector3(0.8f, 0.1f, 0.4f), Quaternion.Euler(0f, i * 61f, 0f), Vector3.one));
                b.AddBox(at + new Vector3(-0.7f, 0.05f, 0.5f), new Vector3(0.55f, 0.07f, 0.07f), Mat.Bone, Quaternion.Euler(0f, i * 41f, 0f));
            }
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.5f, -f.HalfBack * 0.4f), theme.TorchColor);
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.5f), -f.HalfBack * 0.4f), theme.TorchColor);
            Props.Candelabra(lights, b, f.At(0f, f.HalfBack - 1.5f), theme.TorchColor);
        }

        private static void DressWorkshop(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher b, Transform lights)
        {
            var rot = Quaternion.LookRotation(f.Back);
            var bowl = room.FeatureSpots[0];
            b.Add(MeshKit.Cylinder(2.1f, 2.1f, 0.02f, 24), Mat.Bone, Matrix4x4.Translate(bowl + Vector3.up * 0.012f));
            b.Add(MeshKit.Cylinder(1.9f, 1.9f, 0.03f, 24), Mat.Dark, Matrix4x4.Translate(bowl + Vector3.up * 0.02f));
            var bench = f.At(0f, f.HalfBack - 0.9f);
            b.AddBox(bench + Vector3.up * 0.95f, new Vector3(6f, 0.12f, 1f), Mat.Wood, rot);
            foreach (float s in new[] { -2.7f, 2.7f })
                b.AddBox(bench + f.Across * s + Vector3.up * 0.47f, new Vector3(0.14f, 0.94f, 0.9f), Mat.Wood, rot);
            var rng = new System.Random(room.DecorSeed);
            for (int i = 0; i < 9; i++)
            {
                var colour = Color.HSVToRGB((float)rng.NextDouble(), 0.55f, 0.75f);
                float height = 0.2f + (float)rng.NextDouble() * 0.16f;
                var at = bench + f.Across * (-2.5f + i * 0.62f) + Vector3.up * (1.01f + height / 2f);
                b.Add(MeshKit.Cylinder(0.09f, 0.09f, height, 6), Tinted(Mat.Cloth, colour), Matrix4x4.Translate(at));
                b.Add(MeshKit.Cylinder(0.03f, 0.03f, 0.08f, 5), Mat.Wood, Matrix4x4.Translate(at + Vector3.up * (height / 2f + 0.04f)));
            }
            for (int shelf = 0; shelf < 2; shelf++)
                b.AddBox(f.At(0f, f.HalfBack - 0.25f) + Vector3.up * (1.6f + shelf * 0.6f), new Vector3(6f, 0.07f, 0.3f), Mat.Wood, rot);
            foreach (float s in new[] { -1f, 1f })
                b.AddBox(room.FeatureSpots[s < 0f ? 1 : 2] + f.Across * s * 1.2f + Vector3.up * 0.3f, new Vector3(0.5f, 0.6f, 0.5f), Mat.Wood, rot);
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.5f, -f.HalfBack * 0.3f), theme.TorchColor);
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.5f), -f.HalfBack * 0.3f), theme.TorchColor);
        }

        private static void DressKennel(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher structure, MeshKit.Batcher b, Transform lights)
        {
            var rot = Quaternion.LookRotation(f.Back);
            const float PenAcross = 3f, PenBack = 3.2f;
            var straw = new Color(0.5f, 0.42f, 0.22f);
            for (int k = 1; k <= 4; k++)
            {
                var pen = room.FeatureSpots[k];
                var inward = Vector3.Dot(room.Center - pen, f.Across) >= 0f ? f.Across : -f.Across;
                b.AddBox(pen + Vector3.up * 0.015f, new Vector3(PenAcross, 0.03f, PenBack), Mat.Cloth, straw, rot);
                foreach (float s in new[] { -1f, 1f })
                {
                    var edge = pen + f.Back * s * PenBack / 2f;
                    structure.AddBox(edge + Vector3.up * 0.2f, new Vector3(PenAcross, 0.1f, 0.1f), Mat.Steel, rot);
                    structure.AddBox(edge + Vector3.up * 2.25f, new Vector3(PenAcross, 0.1f, 0.1f), Mat.Steel, rot);
                    for (float u = -PenAcross / 2f + 0.1f; u <= PenAcross / 2f; u += 0.4f)
                        structure.AddBox(edge + inward * u + Vector3.up * 1.15f, new Vector3(0.07f, 2.3f, 0.07f), Mat.Steel, rot);
                }
                structure.AddBox(pen + inward * (PenAcross / 2f) + Vector3.up * 2.35f, new Vector3(0.12f, 0.1f, PenBack), Mat.Steel, rot);
                var ring = pen - inward * (PenAcross / 2f - 0.1f) + Vector3.up * 0.9f;
                b.AddBox(ring, new Vector3(0.14f, 0.14f, 0.14f), Mat.Steel, rot);
                b.AddBox(ring - inward * 0.35f - Vector3.up * 0.1f, new Vector3(0.7f, 0.05f, 0.05f), Mat.Steel, Quaternion.LookRotation(inward));
                b.AddBox(pen + f.Across * 0.3f + Vector3.up * 0.06f, new Vector3(0.5f, 0.07f, 0.07f), Mat.Bone, Quaternion.Euler(0f, k * 47f, 0f));
                KennelGate.Build(lights, pen + inward * (PenAcross / 2f) - f.Back * PenBack / 2f, f.Back, inward, PenBack, room.Id);
            }
            var lever = room.FeatureSpots[0];
            b.AddBox(lever + Vector3.up * 0.015f, new Vector3(1.6f, 0.03f, 1.6f), Mat.Dark, rot);
            var desk = f.At(0f, f.HalfBack - 0.8f);
            b.AddBox(desk + Vector3.up * 0.8f, new Vector3(2.6f, 0.12f, 0.9f), Mat.Wood, rot);
            foreach (float s in new[] { -1.1f, 1.1f })
                b.AddBox(desk + f.Across * s + Vector3.up * 0.4f, new Vector3(0.12f, 0.8f, 0.8f), Mat.Wood, rot);
            b.AddBox(room.FeatureSpots[5] + f.Across * 2.2f + Vector3.up * 0.25f, new Vector3(0.5f, 0.5f, 0.5f), Mat.Wood, rot);
            var red = new Color(1f, 0.4f, 0.25f);
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.5f, f.HalfBack - 1.5f), red);
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.5f), f.HalfBack - 1.5f), red);
        }
    }
}
