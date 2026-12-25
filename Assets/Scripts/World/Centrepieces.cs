using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class Centrepieces
    {
        public enum Kind { None, Hearth, Bell, Columns, Statue, Well, Forge, Brimstone, Spires, Gibbet, Wreck, KelpBed, Shrine, Clam }

        public const int StatueBudget = 12000, RockSetBudget = 2400;

        public static bool Off;

        public static float Radius(Kind k) => k switch { Kind.Hearth => 1.2f, Kind.Bell => 2.1f, Kind.Columns => 3.6f, Kind.Statue => 2.4f, Kind.Well => 1.4f, Kind.Forge => 2.4f, Kind.Brimstone => 2.1f, Kind.Spires => 2f, Kind.Gibbet => 2.2f,
            Kind.Wreck => 3.8f, Kind.KelpBed => 3f, Kind.Shrine => 2.5f, Kind.Clam => 2.4f, _ => 0f };

        public static Kind Of(DungeonLayout.Room room)
        {
            if (Off || room == null || room.Kind != RoomKind.Combat || room.Size.x < 16f || room.Size.y < 16f) return Kind.None;
            var f = room.Feature;
            if (f != RoomFeature.None && f != RoomFeature.GreatHall && f != RoomFeature.Crypt && f != RoomFeature.Lightless && f != RoomFeature.Lavafield) return Kind.None;
            unchecked
            {
                int h = room.Id * 73856093 ^ Mathf.RoundToInt(room.Center.x * 7f) * 19349663 ^ Mathf.RoundToInt(room.Center.z * 13f) * 83492791;
                h = (h ^ (h >> 13)) * 1274126177;
                int roll = (h & 0x7fffffff) % 100;
                if (ThemedDepth) return Themed(room, roll);
                if (f == RoomFeature.Lavafield || roll < 22) return Kind.None;

                if (f == RoomFeature.Lightless) return Kind.Hearth;
                if (roll < 44) return Kind.Hearth;
                if (roll < 59) return Kind.Bell;
                if (roll < 74) return Kind.Columns;
                if (roll < 88) return Kind.Statue;
                return Kind.Well;
            }
        }

        public static void Build(DungeonLayout.Room room, Kind kind, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var c = room.Center;
            float yaw = (float)rng.NextDouble() * 360f;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            switch (kind)
            {
                case Kind.Forge: case Kind.Brimstone: case Kind.Spires: case Kind.Gibbet: case Kind.Wreck: case Kind.KelpBed: case Kind.Shrine: case Kind.Clam:
                    BuildThemed(room, kind, b, lights, rng, rot);
                    break;
                case Kind.Hearth:

                    for (int k = 0; k < 6; k++)
                    {
                        var q = rot * Quaternion.Euler(0f, k * 60f, 0f);
                        b.Add(PropKit.Bevel(new Vector3(1.32f, 0.14f, 0.46f), 0.03f), Mat.Flagstone, Matrix4x4.TRS(c + Vector3.up * 0.07f + q * Vector3.forward * 1.12f, q, Vector3.one));
                        b.Add(PropKit.Bevel(new Vector3(0.3f, 0.2f, 0.34f), 0.04f), Mat.StoneWall, Matrix4x4.TRS(c + Vector3.up * 0.12f + q * Quaternion.Euler(0f, 30f, 0f) * Vector3.forward * 1.3f, q * Quaternion.Euler(0f, 30f, 0f), Vector3.one));
                    }
                    b.Add(MeshKit.Cylinder(0.95f, 0.95f, 0.12f, 12), Mat.Flagstone, Matrix4x4.TRS(c, rot, Vector3.one));
                    b.Add(MeshKit.Cylinder(0.9f, 0.9f, 0.01f, 12), Mat.Dark, Matrix4x4.TRS(c + Vector3.up * 0.12f, rot, Vector3.one));
                    break;
                case Kind.Bell:
                    Bell(c, rot, b, lights, rng);
                    break;
                case Kind.Columns:
                {
                    var colBase = MeshKit.Lathe("ruinColumnBase", new[]
                    {
                        new Vector2(0f, 0f), new Vector2(0.62f, 0f), new Vector2(0.62f, 0.16f), new Vector2(0.56f, 0.2f), new Vector2(0.58f, 0.26f), new Vector2(0.5f, 0.32f), new Vector2(0.47f, 0.36f), new Vector2(0f, 0.36f),
                    }, 12, false);
                    var shaft = MeshKit.Lathe("ruinColumnShaft", new[] { new Vector2(0f, 0f), new Vector2(0.44f, 0f), new Vector2(0.43f, 0.5f), new Vector2(0.41f, 1f), new Vector2(0f, 1f) }, 12, false);
                    var flute = PropKit.Bevel(new Vector3(0.07f, 1f, 0.05f), 0.015f);
                    var drum = MeshKit.Lathe("ruinColumnDrum", new[] { new Vector2(0f, 0f), new Vector2(0.42f, 0f), new Vector2(0.43f, 0.04f), new Vector2(0.43f, 0.76f), new Vector2(0.42f, 0.8f), new Vector2(0f, 0.8f) }, 12, false);
                    for (int i = 0; i < 6; i++)
                    {
                        if (i == 1 || i == 4) { if (rng.NextDouble() < 0.5) continue; }
                        float a = yaw + i * 60f;
                        var p = c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 3.2f;
                        float hgt = 0.9f + (float)rng.NextDouble() * 1.9f;
                        var q = Quaternion.Euler(0f, a, 0f);
                        b.Add(PropKit.Bevel(new Vector3(1.3f, 0.14f, 1.3f), 0.03f), Mat.StoneWall, Matrix4x4.TRS(p + Vector3.up * 0.07f, q, Vector3.one));
                        b.Add(colBase, Mat.StoneWall, Matrix4x4.TRS(p + Vector3.up * 0.14f, q, Vector3.one));
                        float rise = Mathf.Max(0.3f, hgt - 0.5f);
                        b.Add(shaft, Mat.StoneWall, Matrix4x4.TRS(p + Vector3.up * 0.5f, q, new Vector3(1f, rise, 1f)));
                        for (int k = 0; k < 12; k++)
                        {
                            var fq = q * Quaternion.Euler(0f, k * 30f + 15f, 0f);
                            b.Add(flute, Mat.StoneWall, Matrix4x4.TRS(p + Vector3.up * (0.5f + rise * 0.48f) + fq * Vector3.forward * 0.42f, fq, new Vector3(1f, rise * 0.92f, 1f)));
                        }
                        for (int k = 0; k < 3; k++)
                        {
                            var jq = q * Quaternion.Euler(0f, k * 120f + (float)rng.NextDouble() * 40f, 0f);
                            b.Add(PropKit.Rock(rng.Next(12), 0.3f), Mat.StoneWall, Matrix4x4.TRS(p + Vector3.up * (0.5f + rise) + jq * Vector3.forward * 0.18f, jq, new Vector3(0.5f, 0.3f + (float)rng.NextDouble() * 0.3f, 0.45f)));
                        }
                        if (rng.NextDouble() < 0.4)
                        {
                            var fallAt = p + Quaternion.Euler(0f, a + 90f, 0f) * Vector3.forward * 0.9f + Vector3.up * 0.42f;
                            b.Add(drum, Mat.StoneWall, Matrix4x4.TRS(fallAt, Quaternion.Euler(0f, a, 90f), Vector3.one));
                            for (int k = 0; k < 4; k++)
                                b.Add(PropKit.Rock(rng.Next(12), 0.3f), Mat.StoneWall, Matrix4x4.TRS(fallAt + Quaternion.Euler(0f, a + k * 90f, 0f) * Vector3.forward * (0.7f + (float)rng.NextDouble() * 0.5f) + Vector3.down * 0.36f, Quaternion.Euler(0f, k * 70f, 0f), Vector3.one * (0.14f + (float)rng.NextDouble() * 0.12f)));
                        }
                    }
                    b.Add(PropKit.Bevel(new Vector3(1.8f, 0.7f, 0.9f), 0.04f), Mat.StoneWall, Matrix4x4.TRS(c + Vector3.up * 0.47f, rot, Vector3.one));
                    b.Add(PropKit.Bevel(new Vector3(2.0f, 0.12f, 1.05f), 0.03f), Mat.StoneWall, Matrix4x4.TRS(c + Vector3.up * 0.06f, rot, Vector3.one));
                    b.Add(PropKit.Bevel(new Vector3(2.04f, 0.1f, 1.08f), 0.025f), Mat.StoneWall, Matrix4x4.TRS(c + Vector3.up * 0.88f, rot, Vector3.one));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        for (int k = 0; k < 3; k++)
                            b.Add(PropKit.Bevel(new Vector3(0.44f, 0.42f, 0.04f), 0.012f), Mat.StoneWall, Matrix4x4.TRS(c + Vector3.up * 0.47f + rot * new Vector3(-0.56f + k * 0.56f, 0f, side * 0.46f), rot, Vector3.one));
                        b.Add(PropKit.Bevel(new Vector3(0.04f, 0.42f, 0.7f), 0.012f), Mat.StoneWall, Matrix4x4.TRS(c + Vector3.up * 0.47f + rot * new Vector3(side * 0.91f, 0f, 0f), rot, Vector3.one));
                    }
                    b.Add(PropKit.Bevel(new Vector3(1.5f, 0.012f, 0.5f), 0.004f), Mat.Cloth + "#4A1416", Matrix4x4.TRS(c + Vector3.up * 0.94f, rot, Vector3.one));
                    b.Add(PropKit.Bevel(new Vector3(0.5f, 0.3f, 0.012f), 0.004f), Mat.Cloth + "#4A1416", Matrix4x4.TRS(c + Vector3.up * 0.8f + rot * new Vector3(0f, 0f, 0.53f), rot, Vector3.one));
                    Props.Candles(lights, c + Vector3.up * 0.97f + rot * new Vector3(0.6f, 0f, 0f), new Color(1f, 0.72f, 0.4f));
                    Landmark(lights, c + Vector3.up * 2.8f, new Color(0.95f, 0.8f, 0.6f), 8.5f, 5f);
                    break;
                }
                case Kind.Statue:
                {
                    if (ModelKit.Has("gothic_statue"))
                    {
                        var fall = rot * Vector3.right;
                        var tilt = Quaternion.AngleAxis(74f, Vector3.Cross(Vector3.up, fall)) * Quaternion.LookRotation(rot * Vector3.forward);
                        if (ModelLod.Add(b, "gothic_statue", 5.4f, Matrix4x4.TRS(c - fall * 2.4f + Vector3.down * 0.35f, tilt, Vector3.one), StatueBudget))
                        {
                            Props.Rubble(b, c - fall * 2.6f + rot * new Vector3(0f, 0f, 0.9f), rng);
                            Props.Rubble(b, c + fall * 2.2f + rot * new Vector3(0f, 0f, -0.8f), rng);
                            ModelLod.Add(b, "rock_moss_set_01", 0.45f, c + rot * new Vector3(0.4f, 0f, -1.4f), (float)rng.NextDouble() * 360f, RockSetBudget);
                            StatueDressing(c, rot, fall, lights, rng);
                            Landmark(lights, c + Vector3.up * 3.2f + rot * new Vector3(0.6f, 0f, 1.6f), new Color(0.85f, 0.85f, 0.95f), 8.5f, 5f);
                            break;
                        }
                    }

                    var head = c + rot * new Vector3(-0.8f, 0f, 0f);
                    b.Add(MeshKit.Ball(1.15f, 12, 8), Mat.Marble, Matrix4x4.TRS(head + Vector3.up * 0.95f, rot * Quaternion.Euler(0f, 0f, 70f), new Vector3(1f, 1.15f, 1f)));
                    b.Add(MeshKit.Cylinder(1.2f, 1.05f, 0.9f, 12), Mat.Marble, Matrix4x4.TRS(head + Vector3.up * 1.0f + rot * new Vector3(-0.3f, 0f, 0f), rot * Quaternion.Euler(0f, 0f, 70f), Vector3.one));
                    b.AddBox(head + Vector3.up * 0.5f + rot * new Vector3(0.95f, 0f, 0f), new Vector3(0.12f, 0.22f, 1.1f), Mat.Dark, rot);
                    var sh = c + rot * new Vector3(1.4f, 0f, 0.6f);
                    b.AddBox(sh + Vector3.up * 0.7f, new Vector3(1.6f, 1.4f, 1.3f), Mat.Marble, rot * Quaternion.Euler(0f, 25f, 8f));
                    b.Add(MeshKit.Cylinder(0.45f, 0.4f, 1.6f, 10), Mat.Marble, Matrix4x4.TRS(sh + Vector3.up * 0.45f + rot * new Vector3(0.6f, 0f, -1.1f), rot * Quaternion.Euler(90f, 30f, 0f), Vector3.one));
                    Props.Rubble(b, c + rot * new Vector3(0.2f, 0f, -1.8f), rng);
                    Landmark(lights, c + Vector3.up * 3.2f + rot * new Vector3(0.6f, 0f, 1.6f), new Color(0.85f, 0.85f, 0.95f), 8.5f, 5f);
                    break;
                }
                case Kind.Well:
                    Well(c, rot, b, lights);
                    break;
            }
        }

        private static void Landmark(Transform lights, Vector3 at, Color color, float range, float intensity)
        {
            var l = new GameObject("LandmarkLight").AddComponent<Light>();
            l.transform.SetParent(lights, false);
            l.transform.position = at;
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }
    }
}
