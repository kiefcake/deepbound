using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    // Dressing for the rooms whose shape is cut in DungeonLayout.Masonry.
    public static partial class DungeonBuilder
    {
        private static readonly Color CryptWax = new Color(0.9f, 0.75f, 0.5f), Violet = new Color(0.7f, 0.3f, 1f), MirrorGlow = new Color(0.6f, 0.35f, 1f), ForgeGlow = new Color(1f, 0.7f, 0.4f);

        private static Light PointGlow(Transform lights, string name, Vector3 at, Color color, float range, float intensity)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(lights, false);
            l.transform.position = at;
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        private static DungeonLayout.Room NaveOf(DungeonLayout.Room room)
        {
            bool runsX = DungeonLayout.HallRunsX(room);
            var nave = new DungeonLayout.Room
            {
                Id = room.Id, Kind = room.Kind, Feature = room.Feature, Center = room.Center, Height = room.Height, DecorSeed = room.DecorSeed,
                Size = runsX ? new Vector2(room.Size.x, DungeonLayout.NaveHalf * 2f) : new Vector2(DungeonLayout.NaveHalf * 2f, room.Size.y),
            };
            for (int side = 0; side < 4; side++) nave.Doors[side] = room.Doors[side] && (side == 1 || side == 3) == runsX;
            return nave;
        }

        private static System.Collections.Generic.List<float> HallPiers(float half)
        {
            var piers = new System.Collections.Generic.List<float>();
            for (float t = DungeonLayout.HallPierFirst; t < half; t += DungeonLayout.HallPierStep)
            {
                piers.Add(t);
                piers.Add(-t);
            }
            piers.Sort();
            return piers;
        }

        private static void DressGreatHall(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var c = room.Center;
            bool runsX = DungeonLayout.HallRunsX(room);
            var run = runsX ? Vector3.right : Vector3.forward;
            var across = runsX ? Vector3.forward : Vector3.right;
            var along = Quaternion.LookRotation(run);
            float half = (runsX ? room.Size.x : room.Size.y) / 2f, pier = DungeonLayout.HallPier;
            var piers = HallPiers(half);

            int seed = room.DecorSeed;
            foreach (float s in new[] { -1f, 1f })
            {
                var line = c + across * (s * (DungeonLayout.NaveHalf + pier));
                var face = c + across * (s * DungeonLayout.NaveHalf);
                void Arch(float from, float to) => Spandrel(b, line + run * ((from + to) / 2f), along, to - from, HallSpring, HallArchRise, DungeonLayout.AisleHeight, pier * 1.5f);
                Arch(-half, piers[0] - pier);
                for (int i = 1; i < piers.Count; i++) Arch(piers[i - 1] + pier, piers[i] - pier);
                Arch(piers[piers.Count - 1] + pier, half);

                if (theme.Kit != ThemeKit.Cathedral)
                    foreach (float t in new[] { -10.6f, 0f, 10.6f })
                        Props.StainedGlass(lights, b, face + run * t, -across * s, (DungeonLayout.AisleHeight + room.Height) * 0.48f, seed++);
                if (DrownedTheme) continue;
                foreach (float t in new[] { -8.4f, -4f, 4f, 8.4f })
                    Props.Banner(lights, face + run * t + Vector3.up * 8.9f - across * (s * 0.05f), -across * s, theme.BrazierColor * 0.6f);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var at = c + run * (s * 9f) + Vector3.up * 6.8f;
                Props.Chandelier(lights, b, at, CeilingAt(hallNave, at) - at.y, theme.TorchColor);
            }
        }

        private static void DressCrypt(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var c = room.Center;
            float edge = room.Size.x / 2f, pierAt = edge - DungeonLayout.CryptPierInset, pier = DungeonLayout.CryptPier;
            foreach (var axis in new[] { Vector3.right, Vector3.forward })
            {
                var side = new Vector3(axis.z, 0f, axis.x);
                foreach (float s in new[] { -1f, 1f })
                {
                    var line = c + side * (s * pierAt);
                    Spandrel(b, line, Quaternion.LookRotation(axis), (pierAt - pier) * 2f, CryptSpring, CryptArchRise, room.Height, 0.7f);
                    foreach (float e in new[] { -1f, 1f })
                    {
                        float from = pierAt + pier, to = edge - DungeonLayout.BayDivider;
                        soft.AddBox(line + axis * (e * (from + to) / 2f) + Vector3.up * (room.Height - 0.45f), Span(axis, to - from, 0.9f, 0.6f), Mat.StoneWall);
                    }
                }
            }

            Tomb(b, c);
            for (int i = 0; i < 6; i++)
            {
                var p = c + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * (room.Size.x - 6f);
                if (Occupancy.Take(Square(p, BonePileHalf, 0.25f, "BonePile"), PieceRule)) Props.BonePile(b, p, rng);
            }
            foreach (float s in new[] { -1f, 1f }) Props.Candles(lights, c + new Vector3(s * 1.75f, 0f, s * 0.3f), CryptWax);
            foreach (var (sx, sz) in new[] { (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f) })
                Props.Candles(lights, c + new Vector3(sx * (pierAt - pier - 0.45f), 0f, sz * (pierAt - pier * 0.2f)), CryptWax);
        }

        private static void Tomb(MeshKit.Batcher b, Vector3 c)
        {
            Occupancy.Put(new Props.Footprint { At = c, Half = new Vector2(1.3f + PiecePad, 0.7f + PiecePad), Height = 1.2f, What = "CryptAltar" });
            b.AddBox(c + Vector3.up * 0.1f, new Vector3(2.6f, 0.2f, 1.4f), Mat.StoneWall);
            b.AddBox(c + Vector3.up * 0.45f, new Vector3(2.2f, 0.5f, 1f), Mat.Marble);
            b.AddBox(c + Vector3.up * 0.76f, new Vector3(2.45f, 0.14f, 1.22f), Mat.Marble);
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 6; i++)
                    soft.AddBox(c + new Vector3(-1f + i * 0.4f, 0.45f, s * 0.52f), new Vector3(0.09f, 0.5f, 0.08f), Mat.Marble);

            float top = c.y + 0.83f;
            Vector3 P(float x, float y, float z) => new Vector3(c.x + x, top + y, c.z + z);
            soft.AddBox(P(-0.88f, 0.05f, 0f), new Vector3(0.36f, 0.12f, 0.5f), Mat.Marble);
            soft.Add(MeshKit.Ball(0.14f, 10, 8), Mat.Marble, Matrix4x4.TRS(P(-0.86f, 0.2f, 0f), Quaternion.identity, new Vector3(1.15f, 0.95f, 0.9f)));
            soft.Add(MeshKit.Ball(0.3f, 12, 8), Mat.Marble, Matrix4x4.TRS(P(-0.4f, 0.1f, 0f), Quaternion.identity, new Vector3(1.25f, 0.62f, 0.95f)));
            soft.Add(MeshKit.Ball(0.3f, 12, 8), Mat.Marble, Matrix4x4.TRS(P(0.3f, 0.06f, 0f), Quaternion.identity, new Vector3(2.1f, 0.5f, 0.8f)));
            foreach (float s in new[] { -1f, 1f })
            {
                soft.Add(MeshKit.Ball(0.08f, 8, 6), Mat.Marble, Matrix4x4.TRS(P(0.88f, 0.12f, s * 0.1f), Quaternion.identity, new Vector3(0.8f, 1.6f, 0.8f)));
                soft.Add(MeshKit.Cylinder(0.075f, 0.055f, 0.42f, 8), Mat.Marble, Matrix4x4.TRS(P(-0.55f, 0.16f, s * 0.26f), Quaternion.Euler(0f, s * 32f, 0f) * Quaternion.Euler(0f, 0f, -84f), Vector3.one));
            }
            soft.AddBox(P(0.12f, 0.29f, 0f), new Vector3(1.25f, 0.03f, 0.07f), Mat.Steel);
            soft.AddBox(P(-0.36f, 0.3f, 0f), new Vector3(0.05f, 0.05f, 0.34f), Mat.Gold);
            soft.AddBox(P(-0.5f, 0.3f, 0f), new Vector3(0.24f, 0.05f, 0.05f), Mat.Leather);
        }

        private static void DressRitual(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var c = room.Center;
            foreach (float r in new[] { DungeonLayout.RitualRing + 1f, 3.4f })
            {
                var ring = MeshKit.Part(lights, "RitualRing", MeshKit.Lathe("ritualRing", new[] { new Vector2(0.97f, 0f), new Vector2(1f, 0.01f), new Vector2(0.97f, 0.02f) }, 48, false),
                    Mat.Glow, c + Vector3.up * 0.02f, Vector3.zero, new Vector3(r, 1f, r));
                ArtLibrary.SetGlow(ring.GetComponent<Renderer>(), Violet * 0.9f);
                ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var spot in room.FeatureSpots)
            {
                var to = spot - c;
                var spoke = MeshKit.Part(lights, "RitualSpoke", MeshKit.Box(new Vector3(0.08f, 0.01f, to.magnitude)), Mat.Glow, c + to / 2f + Vector3.up * 0.02f, Quaternion.LookRotation(to).eulerAngles);
                ArtLibrary.SetGlow(spoke.GetComponent<Renderer>(), Violet * 0.7f);
                Props.Candles(lights, spot + Quaternion.Euler(0f, 90f, 0f) * to.normalized * 1.4f, new Color(0.8f, 0.5f, 1f));
            }

            float eighth = 22.5f * Mathf.Deg2Rad, reach = DungeonLayout.AmbulatoryRadius * Mathf.Cos(eighth), opening = DungeonLayout.AmbulatoryRadius * Mathf.Sin(eighth) * 2f - 0.9f;
            for (int k = 0; k < 8; k++)
            {
                var facing = Quaternion.Euler(0f, k * 45f, 0f);
                var mid = c + facing * Vector3.forward * reach;
                Spandrel(b, mid, facing * Quaternion.Euler(0f, 90f, 0f), opening, RotundaSpring, RotundaRise, RotundaTop, 0.6f);
                soft.AddBox(mid + Vector3.up * (RotundaTop + 0.1f), new Vector3(opening + 1.2f, 0.24f, 0.95f), Mat.StoneWall, facing);
            }

            b.AddBox(c + Vector3.up * 0.5f, new Vector3(1.8f, 1f, 1.1f), Mat.Dark);
            soft.AddBox(c + Vector3.up * 0.06f, new Vector3(2.3f, 0.14f, 1.6f), Mat.StoneWall);
            soft.AddBox(c + Vector3.up * 1.03f, new Vector3(2f, 0.1f, 1.3f), Mat.StoneWall);
            Skull(soft, Mat.Bone, c + Vector3.up * 1.08f, Quaternion.Euler(0f, 20f, 0f), 0.34f, 2);
            PointGlow(lights, "RitualGlow", c + Vector3.up * 1.6f, Violet, 12f, 3f).shadows = LightShadows.Soft;
        }

        private const float HoodFoot = 5.4f, GibbetSetback = 1f;

        private static void DressPyre(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var c = room.Center;
            PyreFire.Build(lights, room);
            PointGlow(lights, "PyreWarmth", c + Vector3.up * 3.6f, new Color(1f, 0.48f, 0.18f), 20f, 9f);
            soft.AddBox(c + Vector3.up * 0.011f, new Vector3(PyreFire.EruptRadius * 1.6f, 0.01f, PyreFire.EruptRadius * 1.6f), Mat.Dark, Quaternion.Euler(0f, 45f, 0f));
            soft.AddBox(c + Vector3.up * 0.012f, new Vector3(PyreFire.EruptRadius * 1.6f, 0.01f, PyreFire.EruptRadius * 1.6f), Mat.Dark);

            var iron = Tinted(Mat.Steel, PropKit.DarkIron);
            float flue = room.Height - HoodFoot;
            soft.Add(MeshKit.Lathe("pyreHood" + flue.ToString("F1"), new[]
            {
                new Vector2(0f, 2.7f), new Vector2(0.95f, 2.6f), new Vector2(3.05f, 0f), new Vector2(3.25f, 0f), new Vector2(3.25f, 0.4f), new Vector2(3.05f, 0.46f),
                new Vector2(1.15f, 2.6f), new Vector2(1.15f, 2.9f), new Vector2(1f, 3f), new Vector2(1f, flue),
            }, 14), iron, Matrix4x4.Translate(c + Vector3.up * HoodFoot));

            float cell = DungeonLayout.PyreArm;
            foreach (var (sx, sz) in new[] { (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f) })
            {
                var chainFoot = c + new Vector3(sx * 2.2f, HoodFoot + 0.4f, sz * 2.2f);
                var chainTop = c + new Vector3(sx * 4.4f, room.Height, sz * 4.4f);
                var chain = chainTop - chainFoot;
                soft.AddBox((chainFoot + chainTop) / 2f, new Vector3(0.09f, 0.09f, chain.magnitude), iron, Quaternion.LookRotation(chain));

                float deepX = (room.Size.x / 2f + cell) / 2f, deepZ = (room.Size.y / 2f + cell) / 2f, wall = cell + DungeonLayout.PyreCellWall;
                Spandrel(b, c + new Vector3(sx * deepX, 0f, sz * wall), Quaternion.Euler(0f, 90f, 0f), DungeonLayout.PyreCellDoor, 2.3f, 0.75f, DungeonLayout.PyreCellHeight, DungeonLayout.PyreCellWall * 2f);
                Spandrel(b, c + new Vector3(sx * wall, 0f, sz * deepZ), Quaternion.identity, DungeonLayout.PyreCellDoor, 2.3f, 0.75f, DungeonLayout.PyreCellHeight, DungeonLayout.PyreCellWall * 2f);

                var outward = new Vector3(sx, 0f, sz).normalized;
                var hang = c + new Vector3(sx * cell, 0f, sz * cell) - outward * GibbetSetback + Vector3.up * 4.1f;
                soft.AddBox(hang + outward * (GibbetSetback / 2f) + Vector3.up * 1.9f, new Vector3(0.14f, 0.16f, GibbetSetback + 0.5f), iron, Quaternion.LookRotation(outward));
                HangingCage(hang, iron);
            }
        }

        private static void HangingCage(Vector3 foot, string iron)
        {
            soft.AddBox(foot + Vector3.up * 1.66f, new Vector3(0.05f, 0.5f, 0.05f), iron);
            for (int i = 0; i < 8; i++)
                soft.AddBox(foot + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 0.4f + Vector3.up * 0.7f, new Vector3(0.045f, 1.4f, 0.045f), iron, Quaternion.Euler(0f, i * 45f, 0f));
            var hoop = MeshKit.Lathe("cageHoop", new[] { new Vector2(0.38f, 0f), new Vector2(0.45f, 0f), new Vector2(0.45f, 0.06f), new Vector2(0.38f, 0.06f), new Vector2(0.38f, 0f) }, 10);
            foreach (float y in new[] { 0f, 0.72f, 1.36f }) soft.Add(hoop, iron, Matrix4x4.Translate(foot + Vector3.up * y));
            soft.Add(MeshKit.Cylinder(0.4f, 0.4f, 0.03f, 10), iron, Matrix4x4.Translate(foot));
            soft.Add(MeshKit.Lathe("cageCrown", new[] { new Vector2(0.45f, 0f), new Vector2(0.12f, 0.2f), new Vector2(0f, 0.24f) }, 10), iron, Matrix4x4.Translate(foot + Vector3.up * 1.4f));
            Skull(soft, Mat.Bone, foot + new Vector3(0.08f, 0.05f, 0.04f), Quaternion.Euler(8f, 70f, 0f), 0.24f, 0);
        }

        private static void DressTerrace(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            for (int bank = 0; bank < room.Raised.Count; bank += DungeonLayout.TerraceTiers) DressBank(room, bank, b, lights);
            DressRoomCorners(room, b, rng);
        }

        private static void DressBank(DungeonLayout.Room room, int bank, MeshKit.Batcher b, Transform lights)
        {
            var c = room.Center;
            var first = room.Raised[bank].r;
            bool alongX = first.width >= first.height;
            var along = alongX ? Vector3.right : Vector3.forward;
            var front = alongX ? new Vector3(0f, 0f, Mathf.Sign(c.z - first.center.y)) : new Vector3(Mathf.Sign(c.x - first.center.x), 0f, 0f);
            float half = (alongX ? first.width : first.height) / 2f;
            const float deep = 0.4f, tall = 0.95f, merlon = 1.3f, pitch = 3.1f;
            for (int i = bank; i < bank + DungeonLayout.TerraceTiers; i++)
            {
                var (r, top) = room.Raised[i];
                var lip = new Vector3(r.center.x, top, r.center.y) + front * ((alongX ? r.height : r.width) / 2f);
                soft.AddBox(lip + front * 0.05f + Vector3.down * 0.1f, Span(along, half * 2f, 0.3f, 0.3f), Mat.Marble);
                soft.AddBox(lip + front * 0.04f + Vector3.down * (DungeonLayout.TierRise - 0.12f), Span(along, half * 2f, 0.24f, 0.2f), Mat.Marble);
                for (float t = -half + merlon / 2f + 0.2f; t < half - merlon / 2f; t += pitch)
                {
                    bool onStair = room.Ramps.Exists(o => Vector3.Dot(o.high - c, front) < 0f && Mathf.Abs(o.high.y - top) < 0.05f && Mathf.Abs(Vector3.Dot(o.high - c, along) - t) < o.w / 2f + merlon / 2f + 0.5f);
                    if (onStair) continue;
                    var at = lip - front * (deep / 2f) + along * t;
                    b.AddBox(at + Vector3.up * (tall / 2f), Span(along, merlon, tall, deep), Mat.StoneWall);
                    soft.AddBox(at + Vector3.up * (tall + 0.04f), Span(along, merlon + 0.12f, 0.12f, deep + 0.14f), Mat.StoneWall);
                }
                foreach (float s in new[] { -1f, 1f })
                    StandBrazier(lights, lip - front * 0.5f + along * (s * (DungeonLayout.TierStairWidth / 2f + 0.65f)), false);
            }

            int last = bank + DungeonLayout.TerraceTiers - 1, side = SideFacing(-front);
            var tread = room.Raised[last].r;
            float rise = room.Raised[last].h;
            var wall = new Vector3(tread.center.x, rise, tread.center.y) - front * ((alongX ? tread.height : tread.width) / 2f);
            foreach (float s in new[] { -1f, 1f })
            {
                if (WallFree(room, side, s * 4.6f, 1f, rise, rise + 4.4f)) Props.Banner(lights, wall + along * (s * 4.6f) + front * 0.05f + Vector3.up * 4.2f, front, theme.BrazierColor * 0.6f);
            }
            var idol = wall + front * 1.1f;
            if (WallFree(room, side, 0f, 1.4f, rise, rise + 3f) && ModelLod.Add(b, "gothic_statue", 3f, idol + Vector3.up * 0.3f, Quaternion.LookRotation(front).eulerAngles.y))
            {
                b.AddBox(idol + Vector3.up * 0.15f, new Vector3(1.6f, 0.3f, 1.6f), Mat.Marble);
                Occupancy.Add(idol, 1.1f);
            }
        }

        // By torchlight a gap is one more dark patch of wall: an arch and a candle on each side say which one is the way.
        private static void DressWarren(DungeonLayout.Room room, MeshKit.Batcher b)
        {
            const float wide = DungeonLayout.WarrenGap, thick = DungeonLayout.WarrenWall;
            // Plain marble burns white in the hand torch's light at arm's length.
            var jambStone = new Color(0.42f, 0.38f, 0.34f);
            foreach (var (at, along) in room.Gaps)
            {
                var rot = Quaternion.LookRotation(along);
                Spandrel(b, at, rot, wide, 2.3f, 1f, room.Height, thick * 2f);
                var through = new Vector3(along.z, 0f, along.x);
                foreach (float s in new[] { -1f, 1f })
                {
                    soft.AddBox(at + along * (s * (wide / 2f + 0.1f)) + Vector3.up * 1.15f, Span(along, 0.24f, 2.3f, thick * 2f + 0.14f), Mat.Marble, jambStone, Quaternion.identity);
                    var candle = at + along * (s * (wide / 2f + 0.3f)) + through * (s * (thick + 0.22f));
                    soft.Add(MeshKit.Cylinder(0.05f, 0.06f, 0.26f, 8), Mat.Bone, Matrix4x4.Translate(candle));
                    soft.AddBox(candle + Vector3.up * 0.32f, new Vector3(0.035f, 0.11f, 0.035f), Mat.Flame);
                }
            }
        }

        private static void DressRampart(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var gate = room.Stonework[0];
            var r = room.Raised[0].r;
            bool alongX = r.width >= r.height;
            var along = alongX ? Vector3.right : Vector3.forward;
            var front = alongX ? new Vector3(0f, 0f, Mathf.Sign(room.Center.z - gate.At.z)) : new Vector3(Mathf.Sign(room.Center.x - gate.At.x), 0f, 0f);
            float half = (alongX ? room.Size.x : room.Size.y) / 2f, wide = DungeonLayout.RampartWidth, top = DungeonLayout.RampartHeight;
            var line = gate.At + front * (wide / 2f - 0.2f) + Vector3.up * top;

            b.AddBox(line + Vector3.up * 0.25f, Span(along, half * 2f, 0.5f, 0.4f), Mat.StoneWall);
            for (float t = -half + 0.6f; t < half; t += 1.7f)
            {
                b.AddBox(line + along * t + Vector3.up * 0.85f, Span(along, 0.95f, 0.8f, 0.4f), Mat.StoneWall);
                soft.AddBox(line + along * t + Vector3.up * 1.29f, Span(along, 1.07f, 0.1f, 0.54f), Mat.StoneWall);
            }
            soft.AddBox(line + front * 0.3f + Vector3.down * 0.35f, Span(along, half * 2f, 0.22f, 0.2f), Mat.StoneWall);
            for (float t = -half + 0.6f; t < half; t += 0.85f)
                soft.AddBox(line + front * 0.3f + along * t + Vector3.down * 0.6f, Span(along, 0.26f, 0.34f, 0.2f), Mat.StoneWall);

            Spandrel(b, gate.At, Quaternion.LookRotation(along), DungeonLayout.GateHalf * 2f, 2.3f, 0.62f, DungeonLayout.GateHeight, wide);
            PointGlow(lights, "GateGlow", gate.At - front * (wide / 2f) + Vector3.up * 2f, new Color(1f, 0.56f, 0.24f), 9f, 5f);
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (float t in new[] { 4.6f, 10.4f })
                    Props.WallTorch(lights, line + front * 0.2f + along * (s * t) + Vector3.up * 0.3f, front, false, theme.TorchColor);
                PointGlow(lights, "WalkGlow", gate.At + along * (s * 7f) + Vector3.up * (top + 1.1f), new Color(1f, 0.56f, 0.24f), 9f, 4f);
            }
            for (int i = -5; i <= 5; i++)
                soft.AddBox(gate.At + along * (i * 0.36f) + Vector3.up * 2.86f, Span(along, 0.07f, 0.62f, 0.07f), Mat.Steel, PropKit.DarkIron);
            foreach (float s in new[] { -1f, 1f })
            {
                var jamb = gate.At + along * (s * (DungeonLayout.GateHalf + 0.55f)) + front * (wide / 2f);
                b.AddBox(jamb + front * 0.12f + Vector3.up * (top / 2f - 0.1f), Span(along, 0.8f, top - 0.2f, 0.4f), Mat.StoneWall);
                soft.AddBox(jamb + front * 0.12f + Vector3.up * 0.25f, Span(along, 1f, 0.5f, 0.58f), Mat.StoneWall);
                Props.WallTorch(lights, jamb + along * (s * 1.3f) + Vector3.up * 2.2f, front, false, theme.TorchColor);
                Props.WallTorch(lights, gate.At + along * (s * 8.4f) + front * (wide / 2f) + Vector3.up * 2.2f, front, false, theme.TorchColor);
                Props.Banner(lights, gate.At + along * (s * 5.6f) + front * (wide / 2f + 0.05f) + Vector3.up * (top - 0.75f), front, theme.BrazierColor * 0.6f);
                StandBrazier(lights, gate.At + front * (wide / 2f + 1.1f) + along * (s * (DungeonLayout.GateHalf + 0.9f)), false);
                StandBrazier(lights, gate.At - front * (wide / 2f - 0.8f) + along * (s * (DungeonLayout.GateHalf + 1.2f)) + Vector3.up * top, false);
            }
            DressRoom(room, b, lights, rng, pillars: false);
        }

        private static void DressProving(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            var c = room.Center;
            var sand = Tinted(Mat.Rubble, new Color(0.62f, 0.5f, 0.34f));
            soft.Add(MeshKit.Cylinder(DungeonLayout.ProvingRing - 0.1f, DungeonLayout.ProvingRing - 0.15f, 0.02f, 8), sand, Matrix4x4.TRS(c, Quaternion.Euler(0f, 22.5f, 0f), Vector3.one));
            float corner = DungeonLayout.ProvingRing / Mathf.Cos(22.5f * Mathf.Deg2Rad);
            for (int k = 0; k < 8; k++)
            {
                var post = c + Quaternion.Euler(0f, 22.5f + k * 45f, 0f) * Vector3.forward * corner;
                var rot = Quaternion.Euler(0f, 22.5f + k * 45f, 0f);
                b.AddBox(post + Vector3.up * 0.7f, new Vector3(0.6f, 1.4f, 0.6f), Mat.StoneWall, rot);
                soft.AddBox(post + Vector3.up * 1.45f, new Vector3(0.76f, 0.14f, 0.76f), Mat.StoneWall, rot);
                Skull(soft, Mat.Bone, post + Vector3.up * 1.52f, rot * Quaternion.Euler(0f, 180f, 0f), 0.28f, 2);
            }
            var lamp = c + Vector3.up * 5.4f;
            Props.Chandelier(lights, b, lamp, room.Height - 5.4f, new Color(1f, 0.6f, 0.3f));
            for (int side = 0; side < 4; side++)
            {
                WallFrame(room, side, out var face, out _, out var outward);
                if (WallFree(room, side, 0f, 0.8f, 0f, 6.4f)) Props.Banner(lights, face - outward * 0.05f + Vector3.up * 6.2f, -outward, new Color(0.42f, 0.08f, 0.06f));
            }
        }

        private const float MirrorTall = 4.6f, MirrorWide = 1.7f;

        private static void DressMirrorHall(DungeonLayout.Room room, Transform lights)
        {
            var frame = new DungeonLayout.RoomFrame(room);
            var glass = Tinted(Mat.Obsidian, new Color(0.34f, 0.26f, 0.5f));
            for (int side = 0; side < 4; side++)
            {
                WallFrame(room, side, out var face, out var tangent, out var outward);
                if (Mathf.Abs(Vector3.Dot(outward, frame.Back)) > 0.5f) continue;
                for (int i = -2; i <= 2; i++)
                {
                    float t = i * 3.6f;
                    if (!WallFree(room, side, t, MirrorWide / 2f + 0.25f, 0f, MirrorTall)) continue;
                    var at = face + tangent * t;
                    var rot = Quaternion.LookRotation(-outward);
                    var pane = new[] { new Vector2(-MirrorWide / 2f, 0.35f), new Vector2(MirrorWide / 2f, 0.35f), new Vector2(MirrorWide / 2f, MirrorTall - 1f), new Vector2(0f, MirrorTall), new Vector2(-MirrorWide / 2f, MirrorTall - 1f) };
                    soft.Add(PropKit.Extrude("mirrorPane", pane, 0.06f), glass, Matrix4x4.TRS(at - outward * 0.05f, Quaternion.LookRotation(tangent), Vector3.one));
                    for (int e = 0; e < pane.Length; e++)
                    {
                        Vector2 p = pane[e], q = pane[(e + 1) % pane.Length];
                        var from = at - outward * 0.09f + tangent * p.x + Vector3.up * p.y;
                        var to = at - outward * 0.09f + tangent * q.x + Vector3.up * q.y;
                        soft.AddBox((from + to) / 2f, new Vector3(0.16f, 0.14f, Vector3.Distance(from, to) + 0.14f), Mat.Gold, new Color(0.5f, 0.4f, 0.26f), Quaternion.LookRotation(to - from, -outward));
                        GlowLine(from - outward * 0.09f, to - outward * 0.09f, 0.03f, -outward, MirrorGlow * 0.5f, MirrorGlow * 0.8f);
                    }
                    soft.AddBox(at - outward * 0.16f + Vector3.up * 0.18f, Span(tangent, MirrorWide + 0.5f, 0.36f, 0.34f), Mat.StoneWall);
                    Skull(soft, Mat.Gold, at - outward * 0.2f + Vector3.up * (MirrorTall + 0.08f), rot, 0.3f, 1);
                }
            }
            fine.AddBox(room.Center + Vector3.up * 0.012f, Span(frame.Back, frame.HalfBack * 2f - 1f, 0.02f, 1.8f), Mat.Cloth, new Color(0.16f, 0.1f, 0.24f));
            foreach (float back in new[] { -5f, 1f, frame.HalfBack - 2.6f }) PointGlow(lights, "MirrorGlow", frame.At(0f, back) + Vector3.up * 3f, MirrorGlow, 9f, 3f);
        }

        private static void PoleArm(Vector3 foot, Vector3 facing, bool halberd)
        {
            var at = Matrix4x4.TRS(foot, Quaternion.LookRotation(facing), Vector3.one);
            float shaft = halberd ? 2.2f : 2.45f;
            soft.Add(MeshKit.Cylinder(0.026f, 0.022f, shaft, 6), Tinted(Mat.Wood, PropKit.DarkOak * 1.5f), at);
            soft.Add(MeshKit.Lathe("poleCollar", new[] { new Vector2(0.034f, 0f), new Vector2(0.045f, 0.05f), new Vector2(0.03f, 0.14f) }, 6), Mat.Gold, at * Matrix4x4.Translate(Vector3.up * (shaft - 0.12f)));
            soft.Add(MeshKit.Lathe("poleBlade", new[] { new Vector2(0.03f, 0f), new Vector2(0.085f, 0.1f), new Vector2(0.06f, 0.24f), new Vector2(0f, 0.46f) }, 4), Mat.Steel, at * Matrix4x4.TRS(Vector3.up * shaft, Quaternion.identity, new Vector3(1f, 1f, 0.35f)));
            if (!halberd) return;
            var axe = PropKit.Extrude("poleAxe", new[] { new Vector2(0.02f, -0.05f), new Vector2(0.3f, -0.2f), new Vector2(0.35f, 0.02f), new Vector2(0.28f, 0.2f), new Vector2(0.02f, 0.07f) }, 0.025f);
            soft.Add(axe, Mat.Steel, at * Matrix4x4.TRS(Vector3.up * (shaft - 0.2f), Quaternion.Euler(0f, 90f, 0f), Vector3.one));
            soft.Add(MeshKit.Cylinder(0.03f, 0.004f, 0.2f, 4), Mat.Steel, at * Matrix4x4.TRS(Vector3.up * (shaft - 0.2f), Quaternion.Euler(0f, 0f, 90f), Vector3.one));
        }

        private static void DressArmoury(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights)
        {
            const float standOff = 0.42f;
            int k = 0;
            foreach (var m in room.Stonework)
            {
                if (m.Kind != DungeonLayout.MasonryKind.Rack) continue;
                bool alongX = m.Half.x > m.Half.y;
                var along = alongX ? Vector3.right : Vector3.forward;
                var out0 = alongX ? Vector3.forward : Vector3.right;
                float length = Mathf.Max(m.Half.x, m.Half.y) * 2f, deep = Mathf.Min(m.Half.x, m.Half.y);
                foreach (float s in new[] { -1f, 1f })
                {
                    float gap = (length - 1f) / 4f;
                    for (int i = 0; i < 5; i++)
                        LeanArm(soft, m.At + out0 * (s * (deep * 0.4f + standOff)) + along * ((i - 2) * gap) + Vector3.up * 0.2f, k++ % 6, Quaternion.LookRotation(-out0 * s).eulerAngles.y);
                    for (int i = 0; i < 8; i++)
                        PoleArm(m.At + out0 * (s * deep * 0.72f) + along * ((i - 3.5f) * gap / 2f) + Vector3.up * 0.2f, out0 * s, (i + (s > 0f ? 1 : 0)) % 3 == 0);
                }
            }
            for (int side = 0; side < 4; side++)
            {
                WallFrame(room, side, out var face, out var tangent, out var outward);
                float half = WallLength(room, side) / 2f;
                for (float t = -half + 1.6f; t < half - 1.5f; t += 1.7f)
                {
                    if (!WallFree(room, side, t, 0.8f, 0f, 2.6f) || TorchNear(room, side, t, 0.9f) || BayNear(room, side, t, 1.4f)) continue;
                    var at = face + tangent * t;
                    soft.AddBox(at - outward * 0.05f + Vector3.up * 1.75f, Span(tangent, 1.2f, 0.12f, 0.1f), Mat.Wood, PropKit.DarkOak);
                    b.AddModel("kite_shield", 1f, Matrix4x4.TRS(at - outward * 0.14f + Vector3.up * 1.5f, Quaternion.LookRotation(-outward), Vector3.one));
                }
            }
            PointGlow(lights, "ForgeGlow", room.Center + Vector3.up * 3.6f, ForgeGlow, 11f, 3.2f);
        }
    }
}
