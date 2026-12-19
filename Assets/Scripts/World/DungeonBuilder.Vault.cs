using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static void DressPressureVault(DungeonLayout.Room room, DungeonLayout.RoomFrame f, MeshKit.Batcher b, Transform lights)
        {
            var coffer = room.FeatureSpots[0];
            var gold = new Color(0.8f, 0.65f, 0.3f);
            var rot = Quaternion.LookRotation(f.Back);
            for (int i = 1; i <= 2; i++)
            {
                var plate = room.FeatureSpots[i];
                var span = coffer - plate;
                span.y = 0f;
                float length = span.magnitude;
                var lane = Quaternion.LookRotation(span / Mathf.Max(0.01f, length));
                b.AddBox((plate + coffer) * 0.5f + Vector3.up * 0.012f, new Vector3(0.5f, 0.024f, length - 2.6f), Mat.Dark, lane);
                b.AddBox((plate + coffer) * 0.5f + Vector3.up * 0.026f, new Vector3(0.12f, 0.02f, length - 2.8f), Tinted(Mat.Steel, gold * 0.6f), lane);
                b.Add(MeshKit.Cylinder(1.7f, 1.7f, 0.02f, 20), Mat.Dark, Matrix4x4.Translate(plate + Vector3.up * 0.012f));
                foreach (float s in new[] { -1f, 1f })
                {
                    var post = plate + f.Back * s * 2.1f;
                    b.AddBox(post + Vector3.up * 1.1f, new Vector3(0.5f, 2.2f, 0.5f), Mat.StoneWall, rot);
                    b.AddBox(post + Vector3.up * 2.28f, new Vector3(0.62f, 0.16f, 0.62f), Tinted(Mat.Steel, gold * 0.5f), rot);
                }
            }
            b.Add(MeshKit.Cylinder(2.3f, 2.3f, 0.02f, 24), Mat.Dark, Matrix4x4.Translate(coffer + Vector3.up * 0.012f));
            var brazier = room.FeatureSpots[3];
            b.Add(MeshKit.Cylinder(1.1f, 1.1f, 0.02f, 16), Mat.Dark, Matrix4x4.Translate(brazier + Vector3.up * 0.012f));
            Props.Candelabra(lights, b, f.At(f.HalfAcross - 1.5f, -f.HalfBack + 2f), theme.TorchColor);
            Props.Candelabra(lights, b, f.At(-(f.HalfAcross - 1.5f), -f.HalfBack + 2f), theme.TorchColor);
            Props.Candelabra(lights, b, f.At(0f, f.HalfBack - 1.5f), theme.TorchColor);
        }
    }
}
