using System.Collections.Generic;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public static class AmbientLife
    {
        public static void Populate(Transform parent, DungeonLayout layout)
        {
            var rng = new System.Random(layout.Seed ^ 0x5a7);
            int rats = 0, bats = 0, echoes = 0;
            foreach (var room in layout.Rooms)
            {
                if (room.Kind == RoomKind.Boss) continue;
                var half = room.Size / 2f - new Vector2(0.9f, 0.9f);
                var rect = new Rect(room.Center.x - half.x, room.Center.z - half.y, half.x * 2f, half.y * 2f);
                if (room.Kind != RoomKind.Start && echoes < MaxEchoes && rng.NextDouble() < EchoChance)
                {
                    PlaceEcho(parent, room, rng, layout.Depth);
                    echoes++;
                }
                int n = rng.Next(0, 3);
                for (int i = 0; i < n && rats < 16; i++, rats++)
                {
                    var c = Critter.Make(parent, Critter.Kind.Rat, room.Center);
                    c.Bounds = rect;
                    c.Floor = room.Center.y + 0.01f;
                }

                int act = World.DungeonDirector.Act(layout.Depth);
                int leaks = act == 1 ? 3 : act == 0 ? 1 : 0;
                for (int i = 0; i < leaks; i++)
                {
                    var at = new Vector3(Mathf.Lerp(rect.xMin, rect.xMax, (float)rng.NextDouble()), room.Center.y + room.Height - 0.2f, Mathf.Lerp(rect.yMin, rect.yMax, (float)rng.NextDouble()));
                    var go = new GameObject("Drip");
                    go.transform.SetParent(parent, false);
                    go.transform.position = at;
                    go.AddComponent<Drip>().Floor = room.Center.y;
                }
                if (room.Height >= 7f && bats < 10)
                {
                    int b = 2 + rng.Next(0, 3);
                    for (int i = 0; i < b; i++, bats++)
                    {
                        var c = Critter.Make(parent, Critter.Kind.Bat, room.Center + Vector3.up * (room.Height - 1.5f));
                        c.Bounds = rect;
                        c.LoopHeight = room.Center.y + room.Height - 1.6f - (float)rng.NextDouble() * 1.2f;
                        c.LoopRadius = Mathf.Min(half.x, half.y) * (0.4f + (float)rng.NextDouble() * 0.4f);
                    }
                }
            }
        }

        public const int MaxEchoes = 5;
        public const float EchoChance = 0.45f;

        private static void PlaceEcho(Transform parent, DungeonLayout.Room room, System.Random rng, int depth)
        {
            int side = rng.Next(0, 4);
            var normal = side switch { 0 => Vector3.forward, 1 => Vector3.right, 2 => Vector3.back, _ => Vector3.left };
            var tangent = new Vector3(normal.z, 0f, -normal.x);
            float depthHalf = (side % 2 == 0 ? room.Size.y : room.Size.x) / 2f;
            float lengthHalf = (side % 2 == 0 ? room.Size.x : room.Size.y) / 2f;
            float along = (rng.NextDouble() < 0.5 ? -1f : 1f) * lengthHalf * (0.3f + 0.25f * (float)rng.NextDouble());
            var pose = (RoomEcho.Pose)rng.Next(0, 5);
            float inset = pose == RoomEcho.Pose.Slump ? 0.75f : 1.4f;
            var at = room.Center + normal * (depthHalf - inset) + tangent * along;
            var face = pose == RoomEcho.Pose.Pray ? normal : -normal;
            float yaw = Quaternion.LookRotation(face).eulerAngles.y + (float)(rng.NextDouble() - 0.5) * 30f;
            int act = World.DungeonDirector.Act(depth);
            var tint = act == 1 ? new Color(0.45f, 0.85f, 0.9f) : act == 3 ? new Color(0.95f, 0.85f, 0.6f) : act == 4 ? new Color(0.75f, 0.55f, 1f) : new Color(0.6f, 0.8f, 1f);
            RoomEcho.Make(parent, at, yaw, rng.Next(0, 5), pose, tint);
        }

        public static void Ravens(Transform parent, Vector3 origin, float wallRadius, float wallHeight)
        {
            var perches = new List<Vector3>();
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f + 0.13f;
                perches.Add(origin + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (wallRadius - 0.5f) + Vector3.up * wallHeight);
            }

            foreach (var g in new[] { new Vector3(0.3f, 0f, 2.6f), new Vector3(-0.4f, 0f, 8.8f), new Vector3(0.5f, 0f, -10.5f), new Vector3(-0.6f, 0f, -4.2f), new Vector3(1.1f, 0f, 11.5f) })
            {
                var p = origin + g;
                if (Physics.Raycast(p + Vector3.up * 5f, Vector3.down, out var hit, 10f, ~0, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
                if (Physics.CheckSphere(p + Vector3.up * 0.45f, 0.35f, ~0, QueryTriggerInteraction.Ignore)) continue;
                perches.Add(p);
            }
            var arr = perches.ToArray();
            int[] start = { 0, 3, 7, 10, 14, 16 };
            foreach (int s in start)
            {
                var c = Critter.Make(parent, Critter.Kind.Raven, arr[s % arr.Length]);
                c.Perches = arr;
            }
        }
    }
}
