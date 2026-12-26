using Deepbound.Art;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private const float HallSpring = 3f, HallArchRise = 1.75f, CryptSpring = 2.9f, CryptArchRise = 1.35f, RotundaSpring = 4.4f, RotundaRise = 1.7f, RotundaTop = 6.7f;

        // The upper nave of a great hall as a room of its own, so a ceiling spans the nave and not the aisles.
        private static DungeonLayout.Room hallNave;

        private static void BuildMasonry(DungeonLayout.Room room, MeshKit.Batcher b)
        {
            foreach (var m in room.Stonework)
            {
                var rot = Quaternion.Euler(0f, m.Yaw, 0f);
                float tall = m.High - m.Low;
                var size = new Vector3(m.Half.x * 2f, tall, m.Half.y * 2f);
                var mid = m.At + Vector3.up * (m.Low + tall / 2f);
                switch (m.Kind)
                {
                    case DungeonLayout.MasonryKind.Column:
                        BuildColumn(m, b, room.Feature == RoomFeature.Ritual ? RotundaSpring : room.Feature == RoomFeature.Cistern ? CisternSpring : 0f);
                        break;
                    case DungeonLayout.MasonryKind.Grille:
                        IronBars(b, m.At, m.Half.x > m.Half.y ? rot : rot * Quaternion.Euler(0f, 90f, 0f), Mathf.Max(m.Half.x, m.Half.y) * 2f, m.High);
                        break;
                    case DungeonLayout.MasonryKind.Corner:
                        BuildCorner(room, m, b);
                        break;
                    case DungeonLayout.MasonryKind.Rack:
                        BuildRack(m, b);
                        break;
                    case DungeonLayout.MasonryKind.Parapet:
                        b.AddBox(mid, size, Mat.StoneWall, rot);
                        Course(m, 0f, 0.22f, 0.07f);
                        Course(m, m.High - 0.12f, 0.16f, 0.09f);
                        break;
                    case DungeonLayout.MasonryKind.Overhead:
                        b.AddBox(mid, size, Mat.StoneWall, rot);
                        if (tall > 1f) Course(m, m.Low + 0.1f, 0.3f, 0.12f);
                        break;
                    case DungeonLayout.MasonryKind.Pier:
                        b.AddBox(mid, size, Mat.StoneWall, rot);
                        Course(m, 0f, 0.42f, 0.14f);
                        Course(m, 0.42f, 0.1f, 0.08f);
                        float cap = PierSpring(room, m);
                        Course(m, cap - 0.24f, 0.14f, 0.08f);
                        Course(m, cap - 0.1f, 0.18f, 0.15f);
                        break;
                    default:
                        b.AddBox(mid, size, Mat.StoneWall, rot);
                        Course(m, 0f, 0.3f, 0.07f);
                        break;
                }
            }
        }

        private static float PierSpring(DungeonLayout.Room room, DungeonLayout.Masonry m) => room.Feature switch
        {
            RoomFeature.GreatHall => HallSpring,
            RoomFeature.Crypt => CryptSpring,
            RoomFeature.SunkenCourt => CloisterSpring,
            RoomFeature.Chasm => PylonSpring,
            RoomFeature.Mezzanine => m.High - 1.15f,
            _ => m.High - 0.4f,
        };

        private static void MarkHollows(DungeonLayout layout, Transform root)
        {
            const float below = 0.3f, crust = 0.4f;
            int solid = NavMesh.GetAreaFromName("Not Walkable");
            var parent = new GameObject("Hollows").transform;
            parent.SetParent(root, false);
            foreach (var room in layout.Rooms)
                foreach (var m in DungeonLayout.Hollows(room))
                {
                    var go = new GameObject("Hollow");
                    go.transform.SetParent(parent, false);
                    go.transform.localRotation = Quaternion.Euler(0f, m.Yaw, 0f);
                    float top = m.High - crust;
                    go.transform.localPosition = m.At + Vector3.up * (room.Center.y + (top - below) / 2f);
                    var volume = go.AddComponent<NavMeshModifierVolume>();
                    volume.center = Vector3.zero;
                    volume.size = new Vector3(m.Half.x * 2f, top + below, m.Half.y * 2f);
                    volume.area = solid;
                }
        }

        private static void Course(DungeonLayout.Masonry m, float y, float height, float grow) =>
            soft.AddBox(m.At + Vector3.up * (y + height / 2f), new Vector3((m.Half.x + grow) * 2f, height, (m.Half.y + grow) * 2f), Mat.StoneWall, Quaternion.Euler(0f, m.Yaw, 0f));

        private static void BuildColumn(DungeonLayout.Masonry m, MeshKit.Batcher b, float capital)
        {
            var rot = Quaternion.Euler(0f, m.Yaw, 0f);
            float r = m.Half.x;
            var base0 = m.At + Vector3.up * m.Low;
            b.Add(MeshKit.Cylinder(r * 0.86f, r * 0.8f, m.High - m.Low, 12), Mat.StoneWall, Matrix4x4.TRS(base0, rot, Vector3.one));
            var foot = MeshKit.Lathe("masonryFoot" + r.ToString("F2"), new[]
            {
                new Vector2(r * 1.25f, 0f), new Vector2(r * 1.25f, 0.3f), new Vector2(r * 1.08f, 0.38f), new Vector2(r * 1.12f, 0.48f), new Vector2(r * 0.84f, 0.62f),
            }, 12);
            soft.Add(foot, Mat.StoneWall, Matrix4x4.TRS(base0, rot, Vector3.one));
            if (capital > 0f) soft.Add(foot, Mat.StoneWall, Matrix4x4.TRS(m.At + Vector3.up * capital, rot * Quaternion.Euler(180f, 0f, 0f), Vector3.one));
            else soft.AddBox(m.At + Vector3.up * (m.High - 0.05f), new Vector3(r * 1.1f, 0.5f, r * 1.3f), Mat.StoneWall, rot * Quaternion.Euler(14f, 30f, 11f));
        }

        private static void BuildCorner(DungeonLayout.Room room, DungeonLayout.Masonry m, MeshKit.Batcher b)
        {
            const float skin = 0.3f;
            var toCorner = m.At - room.Center;
            toCorner = new Vector3(Mathf.Sign(toCorner.x), 0f, Mathf.Sign(toCorner.z)).normalized;
            var face = m.At - toCorner * m.Half.y + Vector3.up * (m.High / 2f);
            var rot = Quaternion.LookRotation(toCorner);
            b.AddBox(face + toCorner * (skin / 2f), new Vector3(m.Half.x * 2f, m.High, skin), Mat.StoneWall, rot);
            var wedge = PropKit.Extrude("cornerWedge" + m.Half.x.ToString("F2"), new[] { new Vector2(-m.Half.x, 0f), new Vector2(m.Half.x, 0f), new Vector2(0f, m.Half.x) }, m.High);
            b.Add(wedge, Mat.StoneWall, Matrix4x4.TRS(face + toCorner * 0.02f, Quaternion.LookRotation(rot * Vector3.right, toCorner), Vector3.one));
            soft.AddBox(face - toCorner * 0.04f + Vector3.up * (0.15f - m.High / 2f), new Vector3(m.Half.x * 2f, 0.3f, 0.1f), Mat.StoneWall, rot);
        }

        private static void BuildRack(DungeonLayout.Masonry m, MeshKit.Batcher b)
        {
            bool alongX = m.Half.x > m.Half.y;
            float length = Mathf.Max(m.Half.x, m.Half.y) * 2f, deep = Mathf.Min(m.Half.x, m.Half.y) * 2f;
            var rot = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
            Vector3 P(float x, float y, float z) => m.At + rot * new Vector3(x, y, z);
            b.AddBox(P(0f, m.High / 2f, 0f), new Vector3(length - 0.1f, m.High - 0.1f, deep * 0.4f), Mat.Wood, PropKit.DarkOak * 1.2f, rot);
            int posts = 4;
            for (int i = 0; i < posts; i++)
                b.AddBox(P((i / (posts - 1f) - 0.5f) * (length - 0.2f), m.High / 2f + 0.1f, 0f), new Vector3(0.2f, m.High + 0.2f, deep * 0.62f), Mat.Wood, PropKit.DarkOak, rot);
            b.AddBox(P(0f, 0.1f, 0f), new Vector3(length, 0.2f, deep), Mat.Wood, PropKit.DarkOak, rot);
            b.AddBox(P(0f, m.High - 0.05f, 0f), new Vector3(length, 0.1f, deep * 0.8f), Mat.Wood, PropKit.DarkOak, rot);
            foreach (float s in new[] { -1f, 1f })
                foreach (float y in new[] { 0.62f, 1.28f })
                    soft.AddBox(P(0f, y, s * deep * 0.24f), new Vector3(length - 0.1f, 0.07f, 0.05f), Mat.Steel, PropKit.DarkIron, rot);
        }

        // Solid stone above a pointed opening, up to `top`. The opening runs along the rotation's forward axis.
        private static void Spandrel(MeshKit.Batcher b, Vector3 floor, Quaternion rot, float width, float spring, float rise, float top, float deep, bool moulded = true)
        {
            const int slices = 12;
            string key = "spandrel" + width.ToString("F2") + "_" + spring.ToString("F2") + "_" + rise.ToString("F2") + "_" + top.ToString("F2") + "_" + deep.ToString("F2");
            var parts = new (Mesh, Vector3, Vector3, Vector3)[slices];
            Vector2 At(int i)
            {
                float u = Mathf.Sin((i / (float)slices - 0.5f) * Mathf.PI);
                return new Vector2(u * width / 2f, spring + rise * PointedRise(Mathf.Abs(u)));
            }
            for (int i = 0; i < slices; i++)
            {
                Vector2 a = At(i), c = At(i + 1);
                parts[i] = (PropKit.Extrude(key + "_" + i, new[] { a, c, new Vector2(c.x, top), new Vector2(a.x, top) }, deep), Vector3.zero, Vector3.zero, Vector3.one);
            }
            b.Add(Compose(key, parts), Mat.StoneWall, Matrix4x4.TRS(floor, rot, Vector3.one));
            if (moulded) PointedArch(soft, floor, rot * Vector3.forward, width, spring, rise, deep + 0.16f, 0.16f, Mat.StoneWall);
        }
    }
}
