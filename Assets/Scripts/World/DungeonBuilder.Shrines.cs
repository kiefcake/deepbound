using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private const float HoardRadius = 1.1f;

        private static void DressCrucible(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var frame = new DungeonLayout.RoomFrame(room);
            var rot = Quaternion.LookRotation(frame.Back);
            float hearth = frame.HalfBack - DungeonLayout.HearthDeep, mouth = hearth - DungeonLayout.HearthDeep;
            const float lip = 0.35f;
            var span = Quaternion.LookRotation(frame.Across);
            Spandrel(b, frame.At(0f, mouth + lip), span, DungeonLayout.HearthHalf * 2f, 2.4f, 1.1f, DungeonLayout.HearthHeight, lip * 2f);
            var slope = PropKit.Extrude("hearthHood", new[] { new Vector2(-2.9f, 0f), new Vector2(2.9f, 0f), new Vector2(1.5f, 2.6f), new Vector2(-1.5f, 2.6f) }, 0.7f);
            soft.Add(slope, Mat.StoneWall, Matrix4x4.TRS(frame.At(0f, mouth - 0.3f) + Vector3.up * (DungeonLayout.HearthHeight + 0.3f), span, Vector3.one));
            soft.AddBox(frame.At(0f, mouth - 0.35f) + Vector3.up * (DungeonLayout.HearthHeight + 0.15f), new Vector3(6.2f, 0.34f, 0.9f), Mat.StoneWall, rot);
            var rng = new System.Random(room.DecorSeed ^ 0x2f0e);
            b.AddBox(frame.At(0f, hearth + 0.85f) + Vector3.up * 0.3f, new Vector3(3.5f, 0.6f, 1.4f), Mat.StoneWall, rot);
            MoltenBed(lights, frame.At(0f, hearth + 0.85f) + Vector3.up * 0.62f, 3.3f, 1.2f, rot, rng);
            foreach (var m in room.Stonework)
            {
                if (m.Kind != DungeonLayout.MasonryKind.Parapet) continue;
                float length = Mathf.Max(m.Half.x, m.Half.y) * 2f;
                MoltenBed(lights, m.At + Vector3.up * (m.High + 0.07f), DungeonLayout.GutterHalf * 1.5f, length - 0.4f, rot, rng);
                foreach (float s in new[] { -1f, 1f })
                    soft.AddBox(m.At + frame.Across * (s * (DungeonLayout.GutterHalf - 0.02f)) + Vector3.up * (m.High + 0.1f), new Vector3(0.16f, 0.2f, length), Mat.StoneWall, rot);
                PointGlow(lights, "GutterGlow", m.At + Vector3.up * 1.6f, CoalFire, 7f, 2.4f);
            }
            PointGlow(lights, "HearthGlow", frame.At(0f, mouth - 0.6f) + Vector3.up * 2f, CoalFire, 14f, 8f);
        }

        private static void MoltenBed(Transform lights, Vector3 at, float wide, float deep, Quaternion rot, System.Random rng)
        {
            float R(float a, float z) => Mathf.Lerp(a, z, (float)rng.NextDouble());
            var melt = MeshKit.Part(lights, "Melt", MeshKit.Box(new Vector3(wide, 0.04f, deep)), Mat.Glow, at, rot.eulerAngles).GetComponent<Renderer>();
            ArtLibrary.Tint(melt, LavaBody);
            ArtLibrary.SetGlow(melt, LavaHeat * 2.5f);
            melt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            int crusts = Mathf.RoundToInt(wide * deep * 5f);
            for (int i = 0; i < crusts; i++)
            {
                float size = R(0.12f, 0.42f);
                float x = Mathf.Max(0f, wide - size) / 2f, z = (deep - size) / 2f;
                soft.AddBox(at + rot * new Vector3(R(-x, x), 0.03f, R(-z, z)), new Vector3(size, R(0.04f, 0.1f), size * R(0.6f, 1.2f)), Mat.Rubble, Color.Lerp(new Color(0.08f, 0.04f, 0.03f), new Color(0.3f, 0.08f, 0.03f), R(0f, 1f)), rot * Quaternion.Euler(0f, R(-35f, 35f), 0f));
            }
        }

        private static void Hoard(MeshKit.Batcher b, Vector3 at, System.Random rng)
        {
            float R(float a, float z) => Mathf.Lerp(a, z, (float)rng.NextDouble());
            GoldHeap(b, at, 1.3f, R(0f, 360f));
            for (int i = 0; i < 6; i++)
            {
                float turn = i * 60f + R(-20f, 20f);
                GoldHeap(b, at + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * R(0.45f, 0.75f), R(0.55f, 0.9f), turn);
                var stack = at + Quaternion.Euler(0f, turn + 30f, 0f) * Vector3.forward * R(0.85f, 1.05f);
                soft.Add(MeshKit.Cylinder(0.07f, 0.07f, 1f, 8), Mat.Gold, Matrix4x4.TRS(stack, Quaternion.identity, new Vector3(1f, R(0.08f, 0.32f), 1f)));
            }
        }

        private static void GoldHeap(MeshKit.Batcher b, Vector3 at, float size, float turn) =>
            b.Add(MeshKit.Lathe("goldHeap", new[] { new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(0.3f, 0.3f), new Vector2(0f, 0.38f) }, 9), Mat.Gold, Matrix4x4.TRS(at, Quaternion.Euler(0f, turn, 0f), Vector3.one * size));

        private static void DressTreasury(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var frame = new DungeonLayout.RoomFrame(room);
            var rot = Quaternion.LookRotation(frame.Back);
            float R(float a, float z) => Mathf.Lerp(a, z, (float)rng.NextDouble());
            foreach (float s in new[] { -1f, 1f })
            {
                var leaf = rot * Quaternion.Euler(0f, s * 74f, 0f);
                IronBars(soft, frame.At(s * (DungeonLayout.VaultGate + 0.35f), DungeonLayout.VaultBars + 0.9f), leaf, 1.5f, DungeonLayout.VaultLintel - 0.1f);
                foreach (float depth in new[] { 3.2f, 5.6f, 7.8f })
                {
                    var heap = frame.At(s * R(5.4f, 5.9f), depth);
                    if (Occupancy.Free(heap, HoardRadius)) Hoard(b, heap, rng);
                    Occupancy.Add(heap, HoardRadius);
                }
            }
            for (int k = 0; k < 16; k++)
                soft.AddBox(frame.At(R(-4.5f, 4.5f), R(1.6f, 8f)) + Vector3.up * 0.02f, new Vector3(0.13f, 0.03f, 0.13f), Mat.Gold, Quaternion.Euler(0f, R(0f, 90f), 0f));
            var chest = frame.At(-5.8f, 1.9f);
            if (TakeModel("treasure_chest", 0.75f, chest, rot.eulerAngles.y + 90f)) b.AddModel("treasure_chest", 0.75f, chest, rot.eulerAngles.y + 90f);
            PointGlow(lights, "HoardGlow", frame.At(0f, 5f) + Vector3.up * 2.4f, new Color(1f, 0.72f, 0.32f), 12f, 9f);
        }

        private static void IronBars(MeshKit.Batcher b, Vector3 foot, Quaternion rot, float width, float height)
        {
            int bars = Mathf.Max(2, Mathf.RoundToInt(width / 0.32f));
            for (int i = 0; i <= bars; i++)
                b.AddBox(foot + rot * new Vector3((i / (float)bars - 0.5f) * width, height / 2f, 0f), new Vector3(0.06f, height, 0.06f), Mat.Steel, PropKit.DarkIron, rot);
            foreach (float y in new[] { 0.12f, height * 0.5f, height - 0.12f })
                b.AddBox(foot + rot * new Vector3(0f, y, 0f), new Vector3(width, 0.12f, 0.1f), Mat.Steel, PropKit.DarkIron, rot);
        }

        private static void DressBeggar(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var frame = new DungeonLayout.RoomFrame(room);
            var seat = room.FeatureSpots[0];
            LightShaft(lights, seat - frame.Back * 0.3f, room.Height, 1.7f, theme.ShaftColor, b);
            PointGlow(lights, "BeggarLight", seat - frame.Back * 1.2f + Vector3.up * 3f, Color.Lerp(theme.ShaftColor, Color.white, 0.4f), 12f, 7f);
            foreach (float s in new[] { -1f, 1f }) Props.Candles(lights, seat + frame.Across * (s * 1.9f), theme.TorchColor);
            int back = SideFacing(frame.Back);
            if (theme.Kit != ThemeKit.Cathedral && WallFree(room, back, 0f, 0.9f, 2.4f, 6.8f)) Props.StainedGlass(lights, b, frame.At(0f, frame.HalfBack), -frame.Back, 4.6f, room.DecorSeed);
            foreach (var m in room.Stonework)
            {
                if (m.Kind != DungeonLayout.MasonryKind.Column) continue;
                for (int i = 0; i < 3; i++)
                {
                    float a = (float)rng.NextDouble() * 360f, size = 0.3f + (float)rng.NextDouble() * 0.35f;
                    soft.AddBox(m.At + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.95f + Vector3.up * size * 0.3f, new Vector3(size * 1.4f, size * 0.7f, size), Mat.Rubble, Quaternion.Euler(0f, a, 12f));
                }
            }
            foreach (float s in new[] { -1f, 1f })
                foreach (float depth in new[] { -2.4f, 2.6f })
                {
                    var pew = frame.At(s * 2.7f, depth);
                    if (!Occupancy.Free(pew, 0.9f)) continue;
                    Occupancy.Add(pew, 0.9f);
                    BrokenPew(b, pew, Quaternion.LookRotation(frame.Across), rng);
                }
        }

        private static void DressTower(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            const float first = 3.2f, rise = 0.32f, turn = 13f, reach = 5.35f;
            var c = room.Center;
            var frame = new DungeonLayout.RoomFrame(room);
            float start = Quaternion.LookRotation(frame.Back).eulerAngles.y;
            for (int i = 0; first + i * rise < room.Height - 1f; i++)
            {
                var rot = Quaternion.Euler(0f, start + i * turn, 0f);
                soft.AddBox(c + rot * Vector3.forward * reach + Vector3.up * (first + i * rise), new Vector3(1.25f, 0.2f, 1.3f), Mat.StoneWall, rot);
            }
            foreach (var (radius, high) in new[] { (2.6f, 0.03f), (1.7f, 0.05f) })
                soft.Add(MeshKit.Cylinder(radius, radius + 0.05f, high, 16), Mat.Marble, Matrix4x4.Translate(c));
            var pale = new Color(0.75f, 0.55f, 1f);
            LightShaft(lights, c, room.Height, 1.6f, pale, b);
            PointGlow(lights, "TowerLow", c + Vector3.up * 2.6f, pale, 8f, 3f);
            PointGlow(lights, "TowerHigh", c + Vector3.up * 9.5f, pale, 9f, 2.6f);
        }
    }
}
