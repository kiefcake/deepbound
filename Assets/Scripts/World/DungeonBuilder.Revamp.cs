using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private static readonly Color Weed = new Color(0.12f, 0.25f, 0.13f), Barnacle = new Color(0.62f, 0.64f, 0.56f), WetStain = new Color(0.05f, 0.09f, 0.08f);

        private static void Revamp(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            if (room.Kind == RoomKind.Boss || room.Under) return;
            var rng = new System.Random(room.DecorSeed ^ 0x4e11);
            if (theme.Hell) Hellish(room, b, lights, rng);
            else if (theme.WaterDepth > 0f) Drowned(room, b, lights, rng);
        }

        private static void Hellish(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            if (room.Feature != RoomFeature.Lavafield)
            {
                int cracks = 3 + rng.Next(3);
                for (int i = 0; i < cracks; i++)
                {
                    var at = room.Center + new Vector3((R() - 0.5f) * room.Size.x * 0.75f, 0f, (R() - 0.5f) * room.Size.y * 0.75f);
                    if (DungeonLayout.InLowArea(room, at) || room.RaisedAt(at) > 0.05f || DungeonLayout.PitFloor(room.Feature) && room.Pit.Contains(new Vector2(at.x, at.z))) continue;
                    FloorCrack(lights, at, R() * 180f, rng);
                }
                WallSpikes(room, b, rng);
            }
            for (int i = 0; i < 2; i++)
            {
                var top = room.Center + new Vector3((R() - 0.5f) * room.Size.x * 0.6f, room.Height, (R() - 0.5f) * room.Size.y * 0.6f);
                HangChain(b, top, 1.6f + R() * 2.4f, rng);
            }
            for (int i = 0; i < 2; i++)
                if (ThemeWallSpot(room, rng, 1.1f, out var at, out var inward))
                {
                    if (i == 0) Props.Brazier(lights, at + inward * 0.4f, Hellfire, false);
                    else Props.BonePile(b, at + inward * 0.5f, rng);
                }
            if (room.Kind == RoomKind.Combat && room.Feature == RoomFeature.None && R() < 0.5f) Sigil(lights, room.Center + Vector3.up * 0.02f, Mathf.Min(room.Size.x, room.Size.y) * 0.18f);
        }

        private static void FloorCrack(Transform lights, Vector3 at, float yaw, System.Random rng)
        {
            var root = new GameObject("LavaCrack").transform;
            root.SetParent(lights, false);
            root.position = at + Vector3.up * 0.015f;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var p = Vector3.zero;
            float heading = 0f;
            for (int s = 0; s < 5; s++)
            {
                heading += ((float)rng.NextDouble() - 0.5f) * 70f;
                float len = 0.5f + (float)rng.NextDouble() * 0.7f;
                var dir = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                var seg = MeshKit.Part(root, "Crack", MeshKit.Box(new Vector3(0.05f, 0.01f, len)), Mat.Glow, p + dir * len / 2f, new Vector3(0f, heading, 0f));
                ArtLibrary.Tint(seg.GetComponent<Renderer>(), LavaBody);
                ArtLibrary.SetGlow(seg.GetComponent<Renderer>(), LavaHeat);
                seg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                p += dir * len;
            }
            MeshKit.MergeParts(root);
        }

        private static void Sigil(Transform lights, Vector3 at, float radius)
        {
            var root = new GameObject("HellSigil").transform;
            root.SetParent(lights, false);
            root.position = at;
            var ring = MeshKit.Lathe("hellSigilRing", new[] { new Vector2(0.94f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0.01f), new Vector2(0.94f, 0.01f) }, 40, false);
            foreach (float k in new[] { 1f, 0.78f })
            {
                var r = MeshKit.Part(root, "Ring", ring, Mat.Glow, Vector3.zero, Vector3.zero, new Vector3(radius * k, 1f, radius * k));
                ArtLibrary.SetGlow(r.GetComponent<Renderer>(), Hellfire * 0.6f);
            }
            for (int i = 0; i < 5; i++)
            {
                float a0 = i * 144f;
                var a = Quaternion.Euler(0f, a0, 0f) * Vector3.forward * radius * 0.78f;
                var e = Quaternion.Euler(0f, a0 + 144f, 0f) * Vector3.forward * radius * 0.78f;
                var line = MeshKit.Part(root, "Star", MeshKit.Box(new Vector3(0.05f, 0.01f, Vector3.Distance(a, e))), Mat.Glow, (a + e) / 2f, Quaternion.LookRotation(e - a).eulerAngles);
                ArtLibrary.SetGlow(line.GetComponent<Renderer>(), Hellfire * 0.6f);
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MeshKit.MergeParts(root);
        }

        private static void Drowned(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            for (int side = 0; side < 4; side++)
            {
                var d = DungeonLayout.Dir[side];
                var outward = new Vector3(d.x, 0f, d.y);
                bool alongX = side == 0 || side == 2;
                float len = alongX ? room.Size.x : room.Size.y, half = (alongX ? room.Size.y : room.Size.x) / 2f;
                var tangent = alongX ? Vector3.right : Vector3.forward;
                for (float t = -len / 2f + 0.8f; t < len / 2f - 0.8f; t += 0.9f + R() * 1.6f)
                {
                    if (room.Doors[side] && Mathf.Abs(t) < DungeonLayout.CorridorWidth / 2f + 0.6f) continue;
                    var wall = room.Center + outward * (half - 0.04f) + tangent * t;
                    float stain = 1.2f + R() * 2.2f;
                    b.AddBox(wall + Vector3.up * (room.Height - stain / 2f - 0.2f), alongX ? new Vector3(0.3f + R() * 0.5f, stain, 0.02f) : new Vector3(0.02f, stain, 0.3f + R() * 0.5f), Mat.Rubble, WetStain);
                    if (R() < 0.55f)
                        for (int k = 0; k < 3 + rng.Next(4); k++)
                        {
                            var at = wall - outward * 0.06f + tangent * ((R() - 0.5f) * 0.6f) + Vector3.up * (theme.WaterDepth + 0.1f + R() * 0.7f);
                            b.Add(MeshKit.Ball(0.05f + R() * 0.05f, 5, 4), Mat.Bone, Matrix4x4.TRS(at, Quaternion.identity, new Vector3(1f, 0.7f, 1f)));
                        }
                    if (R() < 0.3f) Seaweed(lights, wall - outward * 0.08f + Vector3.up * (room.Height - 0.3f), rng);
                }
            }
            for (int i = 0; i < 2 + rng.Next(2); i++)
            {
                var top = room.Center + new Vector3((R() - 0.5f) * room.Size.x * 0.7f, room.Height - 0.02f, (R() - 0.5f) * room.Size.y * 0.7f);
                Seaweed(lights, top, rng);
            }
            if (room.Kind != RoomKind.Start && ThemeWallSpot(room, rng, 0.3f, out var spot, out var inward))
            {
                var spout = spot + Vector3.up * Mathf.Min(room.Height - 1f, 3.2f);
                b.Add(MeshKit.Cylinder(0.3f, 0.3f, 0.5f, 8), Mat.StoneWall, Matrix4x4.TRS(spout, Quaternion.LookRotation(Vector3.up, inward) * Quaternion.Euler(90f, 0f, 0f), Vector3.one));
                float fallHeight = spout.y - theme.WaterDepth;
                var fall = MeshKit.Part(lights, "Spill", MeshKit.Box(new Vector3(0.5f, fallHeight, 0.12f)), Mat.Water, spout + inward * 0.45f + Vector3.down * fallHeight / 2f, Quaternion.LookRotation(inward).eulerAngles);
                fall.AddComponent<WaterFlow>().Falling = true;
                ArtLibrary.Tint(fall.GetComponent<Renderer>(), new Color(0.35f, 0.55f, 0.6f, 0.6f));
                fall.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var foam = MeshKit.Part(lights, "Foam", MeshKit.Cylinder(0.7f, 0.9f, 0.04f, 12), Mat.Water, new Vector3(spout.x, theme.WaterDepth + 0.02f, spout.z) + inward * 0.5f);
                ArtLibrary.Tint(foam.GetComponent<Renderer>(), new Color(0.75f, 0.85f, 0.85f, 0.5f));
                foam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                foam.AddComponent<WaterFlow>();
            }
        }

        private static void Seaweed(Transform lights, Vector3 top, System.Random rng)
        {
            int strands = 2 + rng.Next(3);
            for (int i = 0; i < strands; i++)
            {
                float len = 0.8f + (float)rng.NextDouble() * 1.6f;
                var at = top + new Vector3(((float)rng.NextDouble() - 0.5f) * 0.5f, -len / 2f, ((float)rng.NextDouble() - 0.5f) * 0.5f);
                var strand = MeshKit.Part(lights, "Weed", MeshKit.Box(new Vector3(0.07f, len, 0.012f)), Mat.Cloth, at, new Vector3(0f, (float)rng.NextDouble() * 180f, ((float)rng.NextDouble() - 0.5f) * 10f));
                ArtLibrary.Tint(strand.GetComponent<Renderer>(), Weed * (0.8f + (float)rng.NextDouble() * 0.4f));
                strand.AddComponent<BannerSway>();
            }
        }
    }
}
