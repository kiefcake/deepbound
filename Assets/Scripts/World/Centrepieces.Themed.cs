using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class Centrepieces
    {
        private static readonly Color Ember = new Color(1f, 0.38f, 0.08f), MoltenCore = new Color(0.36f, 0.07f, 0.005f), MoltenSkin = new Color(0.3f, 0.04f, 0.01f),
            Iron = new Color(0.22f, 0.19f, 0.18f), Soot = new Color(0.12f, 0.1f, 0.09f), Timber = new Color(0.36f, 0.3f, 0.24f), Kelp = new Color(0.16f, 0.34f, 0.15f),
            SeaMarble = new Color(0.5f, 0.6f, 0.56f), CoralRed = new Color(0.85f, 0.42f, 0.36f), CoralPale = new Color(0.9f, 0.72f, 0.55f), Pearl = new Color(0.75f, 0.9f, 1f),
            Sulphur = new Color(0.86f, 0.74f, 0.26f), BasaltTone = new Color(0.4f, 0.37f, 0.36f), Barnacle = new Color(0.72f, 0.7f, 0.64f), Nacre = new Color(0.92f, 0.84f, 0.86f);

        private static readonly Kind[] Abyss = { Kind.Forge, Kind.Brimstone, Kind.Spires, Kind.Gibbet };
        private static readonly Kind[] Island = { Kind.Spires, Kind.Gibbet, Kind.Brimstone };
        private static readonly Kind[] Sunken = { Kind.Wreck, Kind.KelpBed, Kind.Shrine, Kind.Clam };

        private static string Tinted(string mat, Color c) => mat + "#" + ColorUtility.ToHtmlStringRGB(c);

        private static Kind Themed(DungeonLayout.Room room, int roll)
        {
            int depth = DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth : 0;
            if (DungeonLayout.Molten(depth))
            {
                if (room.Feature == RoomFeature.Lavafield) return roll < 30 || room.Lava == LavaShape.River ? Kind.None : Island[roll % Island.Length];
                return roll < 15 ? Kind.None : Abyss[roll % Abyss.Length];
            }
            if (DungeonLayout.Flooded(depth) && room.Feature != RoomFeature.Lavafield) return roll < 15 ? Kind.None : Sunken[roll % Sunken.Length];
            return Kind.None;
        }

        private static bool ThemedDepth
        {
            get
            {
                int depth = DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth : 0;
                return DungeonLayout.Molten(depth) || DungeonLayout.Flooded(depth);
            }
        }

        private static Transform Detail(Transform lights, string name, Vector3 at, Quaternion rot)
        {
            var t = new GameObject(name).transform;
            t.SetParent(lights, false);
            t.SetPositionAndRotation(at, rot);
            return t;
        }

        private static void Molten(GameObject go)
        {
            var r = go.GetComponent<Renderer>();
            ArtLibrary.Tint(r, MoltenSkin);
            ArtLibrary.SetGlow(r, MoltenCore * 2.2f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void NoShadow(GameObject go) => go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        private static void Fissure(Transform p, Vector3 from, float yaw, float length, int seed, Color glow)
        {
            var at = from;
            float heading = yaw;
            for (int k = 0; k < 4; k++)
            {
                float seg = length / 4f;
                heading += ((seed * 29 + k * 13) % 9 - 4) * 9f;
                var dir = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                PropKit.Glow(p, "Fissure", PropKit.Decal, glow * (1f - k * 0.18f), at + dir * seg / 2f + Vector3.up * 0.006f, new Vector3(0f, heading, 0f), new Vector3(0.07f * (1f - k * 0.2f), 1f, seg + 0.05f));
                at += dir * seg;
            }
        }

        private static void Skeleton(Transform p, Vector3 at, float yaw, Color bone)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            PropKit.Skull(p, "Skull", at + q * new Vector3(0f, 0.14f, 0.3f), (q * Quaternion.Euler(-35f, 0f, 12f)).eulerAngles, 0.1f, bone);
            PropKit.Put(p, "Spine", PropKit.LongBone(0.42f, 0.018f), Mat.Bone, bone * 0.92f, at + q * new Vector3(0f, 0.04f, -0.16f), (q * Quaternion.Euler(70f, 0f, 0f)).eulerAngles);
            for (int i = 0; i < 4; i++)
                PropKit.Put(p, "Rib", ItemKit.Torus(0.11f - i * 0.008f, 0.009f, 10, 3, 200f), Mat.Bone, bone * 0.95f, at + q * new Vector3(0f, 0.1f, 0.1f - i * 0.07f), (q * Quaternion.Euler(70f, 0f, 0f) * Quaternion.Euler(0f, 170f, 0f)).eulerAngles);
            foreach (float s in new[] { -1f, 1f })
            {
                PropKit.Put(p, "Femur", PropKit.LongBone(0.4f, 0.02f), Mat.Bone, bone, at + q * new Vector3(s * 0.09f, 0.03f, -0.2f), (q * Quaternion.Euler(90f, s * 18f, 0f)).eulerAngles);
                PropKit.Put(p, "Arm", PropKit.LongBone(0.3f, 0.014f), Mat.Bone, bone * 0.96f, at + q * new Vector3(s * 0.17f, 0.03f, 0.16f), (q * Quaternion.Euler(80f, s * 150f, 0f)).eulerAngles);
            }
        }

        private static void Coral(Transform p, Vector3 foot, float height, int seed, Color tint)
        {
            var rng = new System.Random(seed);
            float R() => (float)rng.NextDouble();
            var lean = Quaternion.Euler((R() - 0.5f) * 20f, R() * 360f, (R() - 0.5f) * 20f);
            var trunkTop = foot + lean * Vector3.up * height * 0.45f;
            PropKit.Bar(p, "Coral", foot, trunkTop, height * 0.09f, Mat.Bone, tint * 0.85f);
            int arms = 3 + rng.Next(2);
            for (int i = 0; i < arms; i++)
            {
                var dir = lean * Quaternion.Euler(0f, i * 360f / arms + R() * 30f, 0f) * Quaternion.Euler(30f + R() * 25f, 0f, 0f) * Vector3.up;
                var tip = trunkTop + dir * height * (0.4f + R() * 0.25f);
                PropKit.Bar(p, "Coral", trunkTop, tip, height * 0.065f, Mat.Bone, tint * (0.9f + R() * 0.2f));
                var twig = tip + (dir + Vector3.up).normalized * height * 0.2f;
                PropKit.Bar(p, "Coral", tip, twig, height * 0.045f, Mat.Bone, tint * 1.05f);
                PropKit.Put(p, "CoralTip", ItemKit.Orb(1f, 6, 4), Mat.Bone, tint * 1.15f, twig, Vector3.zero, Vector3.one * height * 0.06f);
            }
        }

        private static void Barnacles(Transform p, Vector3 at, Vector3 normal, float spread, int count, int seed)
        {
            var rng = new System.Random(seed);
            var cup = MeshKit.Lathe("barnacle", new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.7f, 0.8f), new Vector2(0.35f, 0.9f), new Vector2(0.3f, 0.7f), new Vector2(0f, 0.65f) }, 6);
            var tangent = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var bi = Vector3.Cross(normal, tangent);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble()) * spread;
                float s = 0.025f + (float)rng.NextDouble() * 0.035f;
                PropKit.Put(p, "Barnacle", cup, Mat.Bone, Barnacle * (0.85f + (float)rng.NextDouble() * 0.25f), at + (tangent * Mathf.Cos(a) + bi * Mathf.Sin(a)) * r,
                    Quaternion.FromToRotation(Vector3.up, normal).eulerAngles, new Vector3(s, s * 1.2f, s));
            }
        }

        private static Vector2[] Star(int points, float outer, float inner)
        {
            var poly = new Vector2[points * 2];
            for (int i = 0; i < poly.Length; i++)
            {
                float a = i * Mathf.PI / points, r = i % 2 == 0 ? outer : inner;
                poly[i] = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r);
            }
            return poly;
        }

        private static void BuildThemed(DungeonLayout.Room room, Kind kind, MeshKit.Batcher b, Transform lights, System.Random rng, Quaternion rot)
        {
            var c = room.Center;
            switch (kind)
            {
                case Kind.Forge: Forge(c, rot, b, lights, rng); break;
                case Kind.Brimstone: Brimstone(c, rot, b, lights, rng); break;
                case Kind.Spires: Spires(c, rot, b, lights, rng); break;
                case Kind.Gibbet: Gibbet(c, rot, b, lights, rng); break;
                case Kind.Wreck: Wreck(c, rot, b, lights, rng); break;
                case Kind.KelpBed: KelpBed(room, rot, b, lights, rng); break;
                case Kind.Shrine: SeaShrine(c, rot, b, lights, rng); break;
                case Kind.Clam: Clam(c, rot, b, lights, rng); break;
            }
        }

        private static void Forge(Vector3 c, Quaternion rot, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            Matrix4x4 At(Vector3 local) => Matrix4x4.TRS(c + rot * local, rot, Vector3.one);
            b.Add(PropKit.Bevel(new Vector3(3.4f, 0.7f, 2.2f), 0.06f), Tinted(Mat.Basalt, BasaltTone), At(new Vector3(0f, 0.35f, 0f)));
            foreach (float s in new[] { -1f, 1f }) b.Add(PropKit.Bevel(new Vector3(0.24f, 3.8f, 0.24f), 0.03f), Tinted(Mat.Steel, Iron), At(new Vector3(1.1f, 1.9f, s * 1.6f)));
            b.Add(PropKit.Bevel(new Vector3(0.22f, 0.24f, 3.5f), 0.03f), Tinted(Mat.Steel, Iron), At(new Vector3(1.1f, 3.78f, 0f)));
            var d = Detail(lights, "ForgeArt", c, rot);
            var metal = Detail(lights, "ForgeMetal", c, rot);
            var stone = BasaltTone * 1.15f;
            var iron = Iron * 1.2f;
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    bool high = sx * sz > 0f;
                    PropKit.Block(d, "Quoin", new Vector3(0.44f, 0.36f, 0.44f), Mat.Basalt, stone, new Vector3(sx * 1.5f, high ? 0.54f : 0.18f, sz * 0.9f), default, 0.04f);
                    PropKit.Block(d, "Quoin", new Vector3(0.36f, 0.34f, 0.36f), Mat.Basalt, stone * 0.92f, new Vector3(sx * 1.54f, high ? 0.17f : 0.53f, sz * 0.94f), default, 0.04f);
                }
            for (int k = 0; k < 4; k++)
                foreach (float sz in new[] { -1f, 1f })
                    PropKit.Glow(d, "Seam", PropKit.Decal, Ember * (0.45f + (k % 3) * 0.15f), new Vector3(-1.1f + k * 0.72f + (sz > 0f ? 0f : 0.2f), 0.35f + (k % 2) * 0.01f, sz * 1.104f), new Vector3(sz * 90f, 0f, 0f), new Vector3(0.34f + (k % 3) * 0.12f, 1f, 0.022f));

            var stump = new Vector3(-0.7f, 0.7f, 0f);
            PropKit.Put(d, "Stump", MeshKit.Cylinder(0.3f, 0.27f, 0.42f, 10), Mat.Wood, Timber * 0.9f, stump);
            foreach (float y in new[] { 0.07f, 0.34f }) PropKit.Put(d, "StumpBand", ItemKit.Torus(0.297f - y * 0.07f, 0.012f, 16, 3), Mat.Steel, iron, stump + Vector3.up * y);
            var ab = stump + Vector3.up * 0.42f;
            PropKit.Put(d, "Anvil", PropKit.Extrude("forgeAnvil", new[]
            {
                new Vector2(-0.26f, 0f), new Vector2(0.26f, 0f), new Vector2(0.2f, 0.07f), new Vector2(0.1f, 0.12f), new Vector2(0.1f, 0.24f), new Vector2(0.22f, 0.3f), new Vector2(0.3f, 0.33f),
                new Vector2(0.3f, 0.42f), new Vector2(-0.34f, 0.42f), new Vector2(-0.34f, 0.34f), new Vector2(-0.16f, 0.27f), new Vector2(-0.1f, 0.24f), new Vector2(-0.1f, 0.12f), new Vector2(-0.2f, 0.07f),
            }, 0.3f), Mat.Steel, Iron * 1.3f, ab, new Vector3(0f, 90f, 0f));
            PropKit.Put(d, "Horn", MeshKit.Cylinder(0.1f, 0.012f, 0.42f, 8), Mat.Steel, Iron * 1.3f, ab + new Vector3(-0.33f, 0.37f, 0f), new Vector3(0f, 0f, 90f));
            PropKit.Block(d, "Face", new Vector3(0.6f, 0.012f, 0.28f), Mat.Steel, new Color(0.55f, 0.52f, 0.5f), ab + new Vector3(-0.02f, 0.425f, 0f), default, 0.004f);
            PropKit.Put(d, "Hardy", PropKit.Decal, Mat.Dark, Soot, ab + new Vector3(0.2f, 0.433f, 0f), default, new Vector3(0.04f, 1f, 0.04f));
            PropKit.Bar(d, "Haft", ab + new Vector3(-0.1f, 0.46f, 0.06f), ab + new Vector3(0.16f, 0.46f, 0.42f), 0.035f, Mat.Wood, Timber * 1.25f);
            PropKit.Block(d, "HammerHead", new Vector3(0.18f, 0.08f, 0.08f), Mat.Steel, Iron * 1.5f, ab + new Vector3(-0.12f, 0.475f, 0.03f), new Vector3(0f, -36f, 0f), 0.012f);
            foreach (float s in new[] { -1f, 1f })
                PropKit.Bar(d, "Tongs", stump + new Vector3(0.36f, 0.02f, 0.3f + s * 0.035f), stump + new Vector3(0.31f, 0.62f, 0.24f - s * 0.035f), 0.022f, Mat.Steel, iron);

            var trough = new Vector3(1.1f, 0.7f, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                PropKit.Block(d, "Trough", new Vector3(1.0f, 0.22f, 0.14f), Mat.Basalt, stone, trough + new Vector3(0f, 0.11f, s * 0.83f), default, 0.03f);
                PropKit.Block(d, "Trough", new Vector3(0.14f, 0.22f, 1.52f), Mat.Basalt, stone * 0.95f, trough + new Vector3(s * 0.43f, 0.11f, 0f), default, 0.03f);
            }
            Molten(PropKit.Put(metal, "Pool", PropKit.Puddle(0.5f, 4, 0.02f, 18), Mat.Glow, Color.white, trough + Vector3.up * 0.12f, default, new Vector3(0.72f, 1f, 1.45f)));
            for (int i = 0; i < 6; i++)
                PropKit.Put(d, "Crust", PropKit.Rock(i + 3, 0.3f), Mat.Rubble, new Color(0.09f, 0.06f, 0.05f), trough + new Vector3((R() - 0.5f) * 0.5f, 0.14f, (R() - 0.5f) * 1.2f), new Vector3(0f, R() * 360f, 0f), new Vector3(0.16f, 0.03f, 0.12f) * (0.7f + R() * 0.6f));

            var tilt = Quaternion.Euler(-28f, 0f, 0f);
            var pot = new Vector3(1.1f, 3.0f, 0.6f);
            PropKit.Put(d, "Crucible", MeshKit.Lathe("forgeCrucible", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.3f, 0.02f), new Vector2(0.42f, 0.25f), new Vector2(0.45f, 0.5f), new Vector2(0.5f, 0.56f), new Vector2(0.44f, 0.58f), new Vector2(0.38f, 0.5f), new Vector2(0f, 0.45f),
            }, 12, false), Mat.Steel, Soot * 1.5f, pot, tilt.eulerAngles);
            Molten(PropKit.Put(metal, "Melt", PropKit.Puddle(0.37f, 6, 0.02f, 14), Mat.Glow, Color.white, pot + tilt * new Vector3(0f, 0.49f, 0f), tilt.eulerAngles));
            var spout = pot + tilt * new Vector3(0f, 0.57f, -0.5f);
            float drop = spout.y - (trough.y + 0.12f);
            Molten(PropKit.Put(metal, "Pour", MeshKit.Cylinder(0.075f, 0.04f, drop, 8), Mat.Glow, Color.white, new Vector3(spout.x, trough.y + 0.12f, spout.z - 0.03f)));
            foreach (float s in new[] { -1f, 1f })
            {
                var ear = pot + tilt * new Vector3(s * 0.47f, 0.5f, 0f);
                PropKit.Put(d, "Trunnion", MeshKit.Cylinder(0.05f, 0.05f, 0.08f, 8), Mat.Steel, iron, ear, (tilt * Quaternion.Euler(0f, 0f, -s * 90f)).eulerAngles);
                PropKit.Links(d, "Chain", ear + Vector3.up * 0.06f, new Vector3(1.1f + s * 0.12f, 3.65f, 0.6f), 0.09f, iron);
                PropKit.Block(d, "FootPlate", new Vector3(0.5f, 0.06f, 0.5f), Mat.Steel, Iron * 0.9f, new Vector3(1.1f, 0.03f, s * 1.6f), default, 0.012f);
                foreach (float fx in new[] { -1f, 1f })
                    foreach (float fz in new[] { -1f, 1f })
                        PropKit.Put(d, "Bolt", PropKit.Stud(0.025f, 0.02f), Mat.Steel, Iron * 1.3f, new Vector3(1.1f + fx * 0.18f, 0.06f, s * 1.6f + fz * 0.18f));
                PropKit.Twist(d, "Knee", new Vector3(1.1f, 2.95f, s * 1.48f), new Vector3(1.1f, 3.66f, s * 0.8f), 0.06f, Mat.Steel, iron, 1.5f);
                foreach (float fx in new[] { -1f, 1f })
                    PropKit.Block(d, "Gusset", new Vector3(0.02f, 0.34f, 0.34f), Mat.Steel, iron * 1.1f, new Vector3(1.1f + fx * 0.13f, 3.6f, s * 1.48f), default, 0.005f);
            }

            var bellows = new Vector3(-1.3f, 0.7f, 0.68f);
            var bq = Quaternion.Euler(0f, -35f, 0f);
            PropKit.Block(d, "Board", new Vector3(0.36f, 0.04f, 0.62f), Mat.Wood, Timber, bellows + Vector3.up * 0.02f, bq.eulerAngles, 0.01f);
            PropKit.Block(d, "Board", new Vector3(0.36f, 0.04f, 0.62f), Mat.Wood, Timber * 1.1f, bellows + Vector3.up * 0.2f + bq * new Vector3(0f, 0f, 0.03f), (bq * Quaternion.Euler(-9f, 0f, 0f)).eulerAngles, 0.01f);
            PropKit.Put(d, "Hide", ItemKit.Orb(1f, 10, 6), Mat.Leather, new Color(0.3f, 0.2f, 0.14f), bellows + Vector3.up * 0.11f + bq * new Vector3(0f, 0f, 0.04f), bq.eulerAngles, new Vector3(0.17f, 0.085f, 0.3f));
            PropKit.Put(d, "Nozzle", MeshKit.Cylinder(0.05f, 0.025f, 0.32f, 8), Mat.Steel, iron, bellows + Vector3.up * 0.1f + bq * new Vector3(0f, 0f, -0.28f), (bq * Quaternion.Euler(-90f, 0f, 0f)).eulerAngles);
            PropKit.Bar(d, "Handle", bellows + Vector3.up * 0.23f + bq * new Vector3(0f, 0f, 0.3f), bellows + Vector3.up * 0.28f + bq * new Vector3(0f, 0f, 0.6f), 0.035f, Mat.Wood, Timber * 1.2f);

            var pit = new Vector3(-1.2f, 0.7f, -0.55f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                PropKit.Put(d, "PitStone", PropKit.Rock(i), Mat.Basalt, stone * (0.9f + (i % 3) * 0.08f), pit + new Vector3(Mathf.Cos(a) * 0.34f, 0.06f, Mathf.Sin(a) * 0.3f), new Vector3(0f, i * 40f, 0f), new Vector3(0.2f, 0.14f, 0.17f));
            }
            PropKit.Put(d, "Ash", PropKit.Puddle(0.3f, 2, 0.04f, 12), Mat.Rubble, new Color(0.13f, 0.12f, 0.11f), pit);
            PropKit.Coals(metal, pit + Vector3.up * 0.03f, 0.24f, 11, 5, Ember);

            var ingot = PropKit.Extrude("forgeIngot", new[] { new Vector2(-0.17f, 0f), new Vector2(0.17f, 0f), new Vector2(0.14f, 0.08f), new Vector2(-0.14f, 0.08f) }, 0.12f);
            for (int layer = 0; layer < 3; layer++)
                for (int k = 0; k < 3 - layer; k++)
                {
                    float off = (k - (2 - layer) / 2f) * 0.15f;
                    var at = new Vector3(-1.95f, layer * 0.08f, -1.3f) + (layer % 2 == 0 ? new Vector3(off, 0f, 0f) : new Vector3(0f, 0f, off));
                    PropKit.Put(d, "Ingot", ingot, Mat.Steel, new Color(0.42f, 0.38f, 0.36f) * (0.9f + k * 0.06f), at, new Vector3(0f, layer % 2 == 0 ? 0f : 90f, 0f));
                }
            MeshKit.MergeParts(metal);
            MeshKit.MergeParts(d);
            Landmark(lights, c + rot * new Vector3(1.1f, 1.9f, 0f), Ember, 8f, 3.5f);
        }

        private static void Brimstone(Vector3 c, Quaternion rot, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            b.Add(MeshKit.Lathe("brimCrater", new[]
            {
                new Vector2(0f, 0.12f), new Vector2(0.55f, 0.15f), new Vector2(0.78f, 0.36f), new Vector2(0.98f, 0.44f), new Vector2(1.22f, 0.34f), new Vector2(1.5f, 0.12f), new Vector2(1.7f, 0f),
            }, 14), Tinted(Mat.Rubble, Sulphur * 0.62f), Matrix4x4.TRS(c, rot, Vector3.one));
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f + R() * 0.3f;
                float r = 1.55f + R() * 0.3f;
                float s = 0.45f + R() * 0.4f;
                b.Add(PropKit.Rock(i, 0.28f), Tinted(Mat.Basalt, BasaltTone * (0.85f + R() * 0.3f)), Matrix4x4.TRS(c + new Vector3(Mathf.Cos(a) * r, s * 0.25f, Mathf.Sin(a) * r), Quaternion.Euler(R() * 30f, R() * 360f, R() * 30f), new Vector3(2.4f, 1.5f + R() * 0.8f, 1.9f) * s));
            }
            var d = Detail(lights, "BrimstoneArt", c, rot);
            var vent = Detail(lights, "BrimstoneVent", c, rot);
            var crystal = PropKit.Shard(0.05f, 0.24f, 5);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f + R() * 0.25f, r = 0.8f + R() * 0.3f;
                var at = new Vector3(Mathf.Cos(a) * r, 0.36f + Mathf.Max(0f, 0.08f - Mathf.Abs(r - 0.98f) * 0.3f), Mathf.Sin(a) * r);
                int n = 2 + i % 3;
                for (int k = 0; k < n; k++)
                    PropKit.Put(d, "Crystal", crystal, Mat.Bone, Sulphur * (0.9f + R() * 0.25f), at + new Vector3((R() - 0.5f) * 0.12f, 0f, (R() - 0.5f) * 0.12f),
                        new Vector3((R() - 0.5f) * 70f, R() * 360f, (R() - 0.5f) * 70f), Vector3.one * (0.6f + R() * 0.9f));
                PropKit.Put(d, "Crust", PropKit.Rock(i + 5, 0.3f), Mat.Rubble, Sulphur * 0.85f, at, new Vector3(0f, R() * 360f, 0f), new Vector3(0.22f, 0.05f, 0.18f));
            }
            Molten(PropKit.Put(vent, "Vent", PropKit.Puddle(0.62f, 3, 0.06f, 18), Mat.Glow, Color.white, Vector3.up * 0.13f));
            for (int i = 0; i < 7; i++)
            {
                float a = R() * Mathf.PI * 2f, r = R() * 0.42f;
                PropKit.Put(d, "Slag", PropKit.Rock(i + 2, 0.35f), Mat.Rubble, new Color(0.08f, 0.06f, 0.05f), new Vector3(Mathf.Cos(a) * r, 0.17f, Mathf.Sin(a) * r), new Vector3(0f, R() * 360f, 0f), new Vector3(0.22f, 0.05f, 0.17f) * (0.6f + R() * 0.7f));
            }
            var chimney = MeshKit.Lathe("brimChimney", new[] { new Vector2(0f, 0f), new Vector2(0.26f, 0f), new Vector2(0.15f, 0.55f), new Vector2(0.11f, 0.9f), new Vector2(0.14f, 1f), new Vector2(0.07f, 1f), new Vector2(0.05f, 0.8f) }, 9);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 40f) * Mathf.Deg2Rad;
                var foot = new Vector3(Mathf.Cos(a) * 1.22f, 0.3f, Mathf.Sin(a) * 1.22f);
                float h = 0.45f + i * 0.15f;
                PropKit.Put(d, "Fumarole", chimney, Mat.Basalt, Color.Lerp(BasaltTone, Sulphur, 0.35f), foot, new Vector3(0f, R() * 360f, 0f), new Vector3(1f, h, 1f));
                PropKit.Glow(vent, "Throat", PropKit.Puddle(0.06f, i, 0.01f, 8), Ember * 0.9f, foot + Vector3.up * h * 0.82f);
            }
            for (int i = 0; i < 6; i++)
            {
                float yaw = i * 60f + R() * 25f;
                Fissure(vent, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 1.6f, yaw, 0.8f + R() * 0.9f, i + 3, Ember * 0.7f);
            }
            MeshKit.MergeParts(vent);
            MeshKit.MergeParts(d);
            Landmark(lights, c + Vector3.up * 1.1f, Ember, 7f, 3f);
        }

        private static void Spires(Vector3 c, Quaternion rot, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var d = Detail(lights, "SpireArt", c, Quaternion.identity);
            var glow = Detail(lights, "SpireCore", c, Quaternion.identity);
            int n = 5 + rng.Next(3);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f + R() * 0.5f;
                float r = i == 0 ? 0.2f : 0.75f + R() * 1.0f;
                float h = i == 0 ? 4.2f + R() * 1.5f : 1.2f + R() * 2.6f;
                float w = i == 0 ? 0.55f : 0.22f + R() * 0.25f;
                var at = new Vector3(Mathf.Cos(a) * r, -0.12f, Mathf.Sin(a) * r);
                var lean = Quaternion.Euler((R() - 0.5f) * 30f, R() * 360f, (R() - 0.5f) * 30f);
                b.Add(PropKit.Shard(w, h, 6, 0.62f + R() * 0.2f), Mat.Obsidian, Matrix4x4.TRS(c + at, lean, Vector3.one));
                for (int k = 0; k < 3; k++)
                {
                    float ka = k * 120f + R() * 50f;
                    var spoke = Quaternion.Euler(0f, ka, 0f) * Vector3.forward;
                    var tiltK = Quaternion.FromToRotation(Vector3.up, (Vector3.up * 1.6f + spoke).normalized) * Quaternion.Euler(0f, R() * 360f, 0f);
                    PropKit.Put(d, "Splinter", PropKit.Shard(w * 0.34f, h * (0.18f + R() * 0.16f), 5), Mat.Obsidian, Color.white * (0.85f + R() * 0.3f), at + spoke * w * 0.95f + Vector3.up * 0.06f, tiltK.eulerAngles);
                }
                if (i < 3)
                    PropKit.Glow(glow, "Vein", PropKit.Shard(w * 0.22f, h * 0.5f, 4), MoltenCore * 2.4f, at + lean * new Vector3(0f, h * 0.12f, w * 0.85f), (lean * Quaternion.Euler(6f, 0f, 0f)).eulerAngles);
                for (int k = 0; k < 4; k++)
                {
                    float ka = R() * Mathf.PI * 2f;
                    PropKit.Put(d, "Scree", PropKit.Rock(i * 4 + k), Mat.Basalt, BasaltTone * (0.8f + R() * 0.3f), at + new Vector3(Mathf.Cos(ka), 0f, Mathf.Sin(ka)) * (w + 0.25f + R() * 0.3f) + Vector3.up * 0.16f,
                        new Vector3(R() * 40f, R() * 360f, 0f), new Vector3(0.24f, 0.13f, 0.2f) * (0.6f + R() * 0.8f));
                }
            }
            var core = rot * new Vector3(1.05f, 0.42f, -0.35f);
            PropKit.Glow(glow, "Core", ItemKit.Gem(0.3f, 0.3f, 7), MoltenCore * 3f, core, new Vector3(12f, 30f, 8f));
            for (int k = 0; k < 6; k++)
            {
                var dir = Quaternion.Euler(0f, k * 60f + 15f, 0f);
                PropKit.Put(d, "Cradle", PropKit.Shard(0.09f, 0.7f + (k % 3) * 0.15f, 5), Mat.Obsidian, Color.white, core + dir * new Vector3(0f, -0.42f, 0.4f), (dir * Quaternion.Euler(-24f, 0f, 0f)).eulerAngles);
            }
            for (int i = 0; i < 4; i++) Fissure(glow, new Vector3(core.x, 0f, core.z) + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.45f, i * 90f + 20f, 0.9f + R() * 0.6f, i + 7, MoltenCore * 2.2f);
            MeshKit.MergeParts(glow);
            MeshKit.MergeParts(d);
            Landmark(lights, c + core + Vector3.up * 0.4f, Ember, 6.5f, 2.4f);
        }

        private static void Gibbet(Vector3 c, Quaternion rot, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            Matrix4x4 At(Vector3 local) => Matrix4x4.TRS(c + rot * local, rot, Vector3.one);
            var postAt = new Vector3(-0.6f, 0f, 0f);
            var hang = postAt + new Vector3(2f, 0f, 0f);
            b.Add(PropKit.Bevel(new Vector3(1.1f, 0.5f, 1.1f), 0.05f), Tinted(Mat.Basalt, BasaltTone), At(postAt + Vector3.up * 0.25f));
            b.Add(PropKit.Bevel(new Vector3(0.28f, 5.2f, 0.28f), 0.03f), Tinted(Mat.Steel, Iron), At(postAt + Vector3.up * 2.6f));
            b.Add(MeshKit.Lathe("gibbetPit", new[] { new Vector2(0f, 0.08f), new Vector2(0.66f, 0.08f), new Vector2(0.78f, 0.16f), new Vector2(0.94f, 0.14f), new Vector2(1f, 0f) }, 12), Tinted(Mat.Basalt, BasaltTone), At(hang));
            var d = Detail(lights, "GibbetArt", c, rot);
            var coals = Detail(lights, "GibbetCoals", c, rot);
            var iron = Iron * 1.25f;
            PropKit.Block(d, "Step", new Vector3(1.4f, 0.16f, 1.4f), Mat.Basalt, BasaltTone * 0.9f, postAt + Vector3.up * 0.08f, new Vector3(0f, 12f, 0f), 0.04f);
            foreach (float y in new[] { 0.62f, 2.4f, 4.6f })
            {
                PropKit.Block(d, "Band", new Vector3(0.34f, 0.08f, 0.34f), Mat.Steel, iron * 1.1f, postAt + Vector3.up * y, default, 0.01f);
                foreach (float s in new[] { -1f, 1f })
                    PropKit.Put(d, "Bolt", PropKit.Stud(0.02f, 0.02f), Mat.Steel, iron * 1.3f, postAt + new Vector3(s * 0.17f, y, 0f), new Vector3(0f, 0f, -s * 90f));
            }
            PropKit.Block(d, "Arm", new Vector3(2.6f, 0.22f, 0.22f), Mat.Steel, iron, postAt + new Vector3(1.15f, 5.05f, 0f), default, 0.03f);
            PropKit.Put(d, "Cap", PropKit.Stud(0.2f, 0.18f, 0.25f), Mat.Steel, iron, postAt + Vector3.up * 5.2f);
            PropKit.Twist(d, "Brace", postAt + new Vector3(0.12f, 3.7f, 0f), postAt + new Vector3(1.3f, 4.94f, 0f), 0.07f, Mat.Steel, iron, 2f);
            PropKit.Put(d, "Scroll", PropKit.Scroll(0.05f, 0.16f, 1.1f, 0.06f, 0.05f, true), Mat.Steel, iron, postAt + new Vector3(0.15f, 4.93f, -0.025f), Vector3.zero);
            PropKit.Put(d, "Hook", ItemKit.Torus(0.07f, 0.02f, 10, 4), Mat.Steel, iron * 1.2f, hang + Vector3.up * 4.86f, new Vector3(90f, 0f, 0f));
            var cage = hang + Vector3.up * 2.2f;
            var crown = cage + Vector3.up * 1.62f;
            PropKit.Links(d, "Chain", hang + Vector3.up * 4.8f, crown + Vector3.up * 0.06f, 0.12f, iron);
            var ring = ItemKit.Torus(0.5f, 0.025f, 16, 4);
            PropKit.Put(d, "Hoop", ring, Mat.Steel, iron, cage);
            PropKit.Put(d, "Hoop", ring, Mat.Steel, iron, cage + Vector3.up * 0.75f, Vector3.zero, Vector3.one * 1.06f);
            PropKit.Put(d, "Hoop", ring, Mat.Steel, iron, cage + Vector3.up * 1.25f, Vector3.zero, Vector3.one * 0.92f);
            PropKit.Put(d, "Floor", MeshKit.Cylinder(0.5f, 0.5f, 0.04f, 12), Mat.Steel, iron * 0.8f, cage - Vector3.up * 0.02f);
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                PropKit.Bar(d, "Bar", cage + o * 0.5f, cage + o * 0.53f + Vector3.up * 0.75f, 0.028f, Mat.Steel, iron * 1.05f);
                PropKit.Bar(d, "Bar", cage + o * 0.53f + Vector3.up * 0.75f, cage + o * 0.46f + Vector3.up * 1.25f, 0.028f, Mat.Steel, iron * 1.05f);
                if (i % 2 == 0) PropKit.Bar(d, "Dome", cage + o * 0.46f + Vector3.up * 1.25f, crown, 0.03f, Mat.Steel, iron);
            }
            PropKit.Put(d, "Crown", ItemKit.Torus(0.06f, 0.02f, 10, 4), Mat.Steel, iron * 1.2f, crown + Vector3.up * 0.04f, new Vector3(90f, 0f, 0f));
            Skeleton(d, cage + Vector3.up * 0.02f, 30f, new Color(0.78f, 0.72f, 0.6f));
            PropKit.Put(d, "Ash", PropKit.Puddle(0.7f, 9, 0.05f, 16), Mat.Rubble, new Color(0.12f, 0.11f, 0.1f), hang + Vector3.up * 0.08f);
            PropKit.Coals(coals, hang + Vector3.up * 0.1f, 0.55f, 15, 3, Ember);
            for (int i = 0; i < 4; i++)
                PropKit.Put(d, "Bone", PropKit.LongBone(0.3f + R() * 0.12f, 0.016f), Mat.Bone, new Color(0.7f, 0.64f, 0.54f), hang + new Vector3((R() - 0.5f) * 1.5f, 0.2f, (R() - 0.5f) * 1.5f), new Vector3(90f, R() * 360f, 0f));
            MeshKit.MergeParts(coals);
            MeshKit.MergeParts(d);
            Landmark(lights, c + rot * (hang + Vector3.up * 0.8f), Ember, 6f, 2.4f);
        }

        private static void Wreck(Vector3 c, Quaternion rot, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var keel = rot * Vector3.forward;
            var beam = rot * Vector3.right;
            var timber = Tinted(Mat.Wood, Timber);
            var heel = Quaternion.Euler(0f, 0f, 12f);
            const float halfLength = 3.3f, sheer = 2.4f, maxBeam = 1.6f;
            float Beam(float z) => maxBeam * Mathf.Sqrt(Mathf.Max(0f, 1f - z * z / (halfLength * halfLength)));
            float Rise(float z) { float t = z * z / (halfLength * halfLength); return 0.82f + 0.28f * t; }
            Vector3 Hull(float z, float a, float side) => heel * new Vector3(side * Mathf.Sin(a) * Beam(z), 0.25f + 0.2f * Mathf.Pow(z / halfLength, 4f) + (1f - Mathf.Cos(a)) * sheer * Rise(z), z);
            Vector3 Out(float z, float a, float side) => heel * new Vector3(side * sheer * Mathf.Sin(a), -Beam(z) * Mathf.Cos(a), 0f).normalized;
            Matrix4x4 World(Vector3 local, Quaternion q) => Matrix4x4.TRS(c + rot * local, rot * q, Vector3.one);
            b.Add(PropKit.Bevel(new Vector3(0.3f, 0.3f, halfLength * 2f), 0.04f), timber, World(heel * new Vector3(0f, 0.15f, 0f), heel));
            var d = Detail(lights, "WreckArt", c, rot);
            var rope = new Color(0.34f, 0.3f, 0.22f);
            var rust = new Color(0.26f, 0.22f, 0.2f);
            for (int i = 0; i < 6; i++)
            {
                float z = -2.6f + i * 1.04f;
                for (int seg = 0; seg < 4; seg++)
                {
                    float a0 = seg / 4f * Mathf.PI * 0.5f, a1 = (seg + 1) / 4f * Mathf.PI * 0.5f;
                    foreach (float s in new[] { -1f, 1f })
                    {
                        if (s > 0f && i % 2 == 1 && seg >= 2) continue;
                        var p0 = Hull(z, a0, s);
                        var p1 = Hull(z, a1, s);
                        b.Add(PropKit.Bevel(new Vector3(0.16f, 0.2f, (p1 - p0).magnitude + 0.05f), 0.03f), Tinted(Mat.Wood, Timber * (0.85f + (seg % 2) * 0.12f)), World((p0 + p1) / 2f, Quaternion.LookRotation(p1 - p0, Vector3.forward)));
                    }
                }
                if (i % 2 == 1)
                {
                    var stub = Hull(z, Mathf.PI * 0.25f, 1f);
                    var up = (Hull(z, Mathf.PI * 0.3f, 1f) - stub).normalized;
                    for (int k = 0; k < 3; k++)
                        PropKit.Put(d, "Splinter", PropKit.Shard(0.03f, 0.18f + k * 0.07f, 4, 0.5f), Mat.Wood, Timber * 1.15f, stub + new Vector3((k - 1) * 0.04f, 0f, (k - 1) * 0.035f),
                            (Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler((k - 1) * 14f, k * 40f, 0f)).eulerAngles);
                }
                NoShadow(PropKit.Put(d, "Weed", PropKit.Frond(0.9f + R() * 0.6f, 0.12f, i), Mat.Cloth, Kelp * (0.8f + R() * 0.4f), Hull(z, Mathf.PI * 0.5f, -1f), new Vector3(180f, R() * 180f, 0f)));
            }
            const int stations = 7;
            const float zStart = -halfLength + 0.25f, zStep = (halfLength * 2f - 0.5f) / stations;
            for (int k = 0; k < 8; k++)
            {
                float a0 = 0.1f + k * 0.18f, a1 = a0 + 0.2f;
                foreach (float s in new[] { -1f, 1f })
                {
                    int run = -1;
                    for (int j = 0; j <= stations; j++)
                    {
                        bool holed = j < stations && (s > 0f ? k >= 4 && j >= 2 && j <= 4 || k == 7 && j >= 1 && j <= 5 : k == 7 && (j == 1 || j == 5));
                        if (j < stations && !holed) { if (run < 0) run = j; continue; }
                        if (run < 0) continue;
                        float z0 = zStart + run * zStep, z1 = zStart + j * zStep;
                        int side = (int)s, from = run, segs = (j - run) * 2;
                        var strake = PropKit.Surface($"wreckStrake{k}_{side}_{from}_{j}", (u, v) =>
                        {
                            float z = Mathf.Lerp(z0, z1, u), a = Mathf.Lerp(a0, a1, side > 0 ? v : 1f - v);
                            return Hull(z, a, side) + Out(z, a, side) * (0.095f + (1f - (a - a0) / (a1 - a0)) * 0.025f);
                        }, segs, 1, true);
                        b.Add(strake, Tinted(Mat.Wood, PropKit.Grain(Timber, k * 7 + from) * (0.8f + (k % 2) * 0.12f)), World(Vector3.zero, Quaternion.identity));
                        run = -1;
                    }
                }
            }
            var bow = heel * new Vector3(0f, 0.2f, halfLength);
            PropKit.Bar(d, "Stem", bow, bow + heel * new Vector3(0f, 2.9f, 0.55f), 0.22f, Mat.Wood, Timber * 0.95f);
            PropKit.Bar(d, "Stem", bow + heel * new Vector3(0f, 2.9f, 0.55f), bow + heel * new Vector3(0f, 3.25f, 0.95f), 0.16f, Mat.Wood, Timber * 0.9f);
            var stern = heel * new Vector3(0f, 0.2f, -halfLength);
            PropKit.Bar(d, "Sternpost", stern, stern + heel * new Vector3(0f, 2.85f, -0.4f), 0.22f, Mat.Wood, Timber * 0.9f);
            var mastFoot = new Vector3(0f, 0.3f, 0.6f);
            var mastRot = Quaternion.Euler(52f, 0f, 14f);
            var mastDir = mastRot * Vector3.up;
            b.Add(MeshKit.Cylinder(0.16f, 0.12f, 5.5f, 8), timber, Matrix4x4.TRS(c + rot * mastFoot, rot * mastRot, Vector3.one));
            foreach (float t in new[] { 0.2f, 0.55f, 0.85f })
                PropKit.Put(d, "MastHoop", ItemKit.Torus(0.158f - t * 0.04f, 0.018f, 12, 4), Mat.Steel, rust, mastFoot + mastDir * 5.5f * t, mastRot.eulerAngles);
            var yardMid = mastFoot + mastDir * 4.2f;
            var yardRot = mastRot * Quaternion.Euler(0f, 0f, 90f);
            var yardDir = yardRot * Vector3.up;
            PropKit.Put(d, "Yard", MeshKit.Cylinder(0.07f, 0.05f, 2.6f, 8), Mat.Wood, Timber, yardMid - yardDir * 1.3f, yardRot.eulerAngles);
            NoShadow(PropKit.Put(d, "Sail", PropKit.Sail(2.3f, 1.9f, 0.25f, 3), Mat.Cloth, new Color(0.5f, 0.47f, 0.4f), yardMid - mastDir * 0.05f, mastRot.eulerAngles));
            foreach (float s in new[] { -1f, 1f })
                PropKit.Bar(d, "Rigging", yardMid + yardDir * s * 1.25f, new Vector3(s * 1.25f, 0.5f, 0.4f + s * 1.1f), 0.018f, Mat.Cloth, rope);
            PropKit.Bar(d, "Rigging", mastFoot + mastDir * 5.4f, new Vector3(0f, 2.0f, 3.0f), 0.02f, Mat.Cloth, rope);
            var anchor = new Vector3(1.75f, 0.05f, -1.4f);
            var aq = Quaternion.Euler(0f, 35f, 0f) * Quaternion.Euler(0f, 0f, 90f);
            PropKit.Block(d, "Shank", new Vector3(0.09f, 1.5f, 0.09f), Mat.Steel, rust, anchor, aq.eulerAngles, 0.02f);
            PropKit.Put(d, "Flukes", PropKit.Arc(0.46f, 0.55f, 125f, 235f, 0.08f, 8), Mat.Steel, rust, anchor + aq * new Vector3(0f, -0.25f, 0f), aq.eulerAngles);
            PropKit.Block(d, "Stock", new Vector3(0.08f, 0.08f, 0.9f), Mat.Wood, Timber * 0.8f, anchor + aq * new Vector3(0f, 0.64f, 0f), aq.eulerAngles, 0.015f);
            PropKit.Put(d, "Ring", ItemKit.Torus(0.09f, 0.018f, 12, 4), Mat.Steel, rust, anchor + aq * new Vector3(0f, 0.82f, 0f), (aq * Quaternion.Euler(0f, 0f, 90f)).eulerAngles);
            PropKit.Links(d, "Cable", anchor + aq * new Vector3(0f, 0.9f, 0f) + Vector3.up * 0.02f, new Vector3(0.45f, 0.08f, -2.3f), 0.13f, rust);
            Barnacles(d, Hull(-1.5f, 0.35f, -1f) + Out(-1.5f, 0.35f, -1f) * 0.11f, Out(-1.5f, 0.35f, -1f), 0.5f, 12, 2);
            Barnacles(d, Hull(1.2f, 0.4f, 1f) + Out(1.2f, 0.4f, 1f) * 0.11f, Out(1.2f, 0.4f, 1f), 0.5f, 12, 5);
            Barnacles(d, anchor + new Vector3(0f, 0.05f, 0f), Vector3.up, 0.35f, 8, 9);
            for (int i = 0; i < 3; i++)
                Coral(d, new Vector3(1.15f + R() * 0.5f, 0f, -2.6f + i * 2.2f), 0.5f + R() * 0.3f, i + 4, i % 2 == 0 ? CoralPale : CoralRed);
            Props.Crate(b, c + keel * -1.8f + beam * 0.4f, 0.7f, R() * 40f);
            MeshKit.MergeParts(d);
            Landmark(lights, c + Vector3.up * 3f, new Color(0.45f, 0.75f, 0.7f), 9f, 2.6f);
        }

        private static void KelpBed(DungeonLayout.Room room, Quaternion rot, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var c = room.Center;
            var d = Detail(lights, "KelpArt", c, Quaternion.identity);
            var star = PropKit.Extrude("seaStar", Star(5, 0.11f, 0.04f), 0.025f);
            for (int i = 0; i < 6; i++)
            {
                float a = R() * Mathf.PI * 2f, r = R() * 2.6f;
                float s = 0.4f + R() * 0.5f;
                var at = new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r);
                b.Add(PropKit.Rock(i + 1, 0.25f), Tinted(Mat.Rubble, new Color(0.3f, 0.36f, 0.32f) * (0.85f + R() * 0.3f)), Matrix4x4.TRS(c + at, Quaternion.Euler(R() * 20f, R() * 360f, 0f), new Vector3(2.6f, 1.3f, 2f) * s));
                Barnacles(d, at + Vector3.up * s * 0.6f, Vector3.up, s * 0.5f, 6, i);
                if (i % 2 == 0) PropKit.Put(d, "Star", star, Mat.Bone, CoralRed * 0.9f, at + new Vector3(0f, s * 0.66f, 0f), new Vector3(0f, R() * 360f, 90f));
            }
            for (int i = 0; i < 16; i++)
            {
                float a = R() * Mathf.PI * 2f, r = 0.4f + R() * 2.6f;
                var foot = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                float len = Mathf.Min(room.Height - 0.6f, 2.5f + R() * 3.5f);
                var strand = new GameObject("Kelp").transform;
                strand.SetParent(lights, false);
                strand.SetPositionAndRotation(foot, Quaternion.Euler(0f, R() * 360f, (R() - 0.5f) * 8f));
                var tone = Kelp * (0.75f + R() * 0.5f);
                NoShadow(PropKit.Put(strand, "Stipe", PropKit.Frond(len, 0.2f, i), Mat.Cloth, tone, Vector3.zero));
                for (int leaf = 0; leaf < 4; leaf++)
                {
                    float y = len * (0.22f + leaf * 0.18f);
                    NoShadow(PropKit.Put(strand, "Blade", PropKit.Frond(0.55f + leaf * 0.06f, 0.14f, i + leaf * 3), Mat.Cloth, tone * 1.12f, new Vector3(0.02f, y, 0f), new Vector3(0f, leaf * 95f, -48f)));
                    PropKit.Put(strand, "Bladder", ItemKit.Orb(0.035f, 6, 4), Mat.Cloth, new Color(0.45f, 0.42f, 0.2f), new Vector3(0.02f, y, 0f), Vector3.zero, new Vector3(1f, 1.3f, 1f));
                }
                MeshKit.MergeParts(strand);
                strand.gameObject.AddComponent<BannerSway>();
                PropKit.Put(d, "Holdfast", PropKit.Rock(i % 12, 0.35f), Mat.Cloth, Kelp * 0.55f, foot - c + Vector3.up * 0.03f, new Vector3(0f, R() * 360f, 0f), new Vector3(0.2f, 0.09f, 0.18f));
            }
            var shell = PropKit.Shell(0.09f, 0.05f, 7, 0.01f, false);
            for (int i = 0; i < 5; i++)
            {
                float a = R() * Mathf.PI * 2f, r = 0.6f + R() * 2.2f;
                PropKit.Put(d, "Shell", shell, Mat.Bone, CoralPale * (0.9f + R() * 0.2f), new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), new Vector3(0f, R() * 360f, 0f));
            }
            MeshKit.MergeParts(d);
            Landmark(lights, c + Vector3.up * 2.5f, new Color(0.35f, 0.8f, 0.6f), 8f, 2.2f);
        }

        private static void SeaShrine(Vector3 c, Quaternion rot, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var marble = Tinted(Mat.Marble, SeaMarble);
            b.Add(MeshKit.Lathe("seaDais", new[]
            {
                new Vector2(2.42f, 0f), new Vector2(2.42f, 0.2f), new Vector2(2.36f, 0.25f), new Vector2(1.88f, 0.27f), new Vector2(1.88f, 0.46f), new Vector2(1.83f, 0.5f),
                new Vector2(1.33f, 0.52f), new Vector2(1.33f, 0.71f), new Vector2(1.28f, 0.75f), new Vector2(0f, 0.75f),
            }, 24), marble, Matrix4x4.TRS(c, rot, Vector3.one));
            var foot = new Vector3(0f, 0.75f, 0f);
            b.Add(MeshKit.Lathe("seaGoddess", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(0.62f, 0.08f), new Vector2(0.5f, 0.35f), new Vector2(0.4f, 0.8f), new Vector2(0.3f, 1.2f), new Vector2(0.26f, 1.35f),
                new Vector2(0.33f, 1.55f), new Vector2(0.4f, 1.78f), new Vector2(0.36f, 1.92f), new Vector2(0.16f, 2.02f), new Vector2(0.1f, 2.08f), new Vector2(0f, 2.1f),
            }, 14), marble, Matrix4x4.TRS(c + rot * foot, rot, Vector3.one));
            var d = Detail(lights, "SeaShrineArt", c, rot);
            PropKit.Put(d, "Head", ItemKit.Orb(0.17f, 12, 8), Mat.Marble, SeaMarble * 1.05f, foot + new Vector3(0f, 2.24f, 0.03f), Vector3.zero, new Vector3(0.9f, 1.1f, 1f));
            PropKit.Put(d, "Veil", MeshKit.Lathe("seaVeilShell", new[]
            {
                new Vector2(0.42f, -0.3f), new Vector2(0.34f, -0.16f), new Vector2(0.26f, -0.07f), new Vector2(0.205f, 0.02f), new Vector2(0.19f, 0.12f), new Vector2(0.185f, 0.22f),
                new Vector2(0.17f, 0.3f), new Vector2(0.13f, 0.365f), new Vector2(0.07f, 0.398f), new Vector2(0f, 0.408f), new Vector2(0f, 0.385f), new Vector2(0.11f, 0.355f),
                new Vector2(0.155f, 0.29f), new Vector2(0.168f, 0.2f), new Vector2(0.172f, 0.12f), new Vector2(0.185f, 0.03f), new Vector2(0.24f, -0.06f), new Vector2(0.32f, -0.15f), new Vector2(0.39f, -0.28f),
            }, 14, false, 250f),
                Mat.Marble, SeaMarble * 0.95f, foot + new Vector3(0f, 2.06f, 0f), new Vector3(0f, 55f, 0f));
            for (int k = 0; k < 5; k++)
            {
                float a = (145f + k * 17.5f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                PropKit.Bar(d, "VeilFold", foot + new Vector3(0f, 2.06f + 0.16f - (k % 2) * 0.05f, 0f) + dir * 0.19f, foot + new Vector3(0f, 2.06f - 0.29f, 0f) + dir * (0.415f + (k % 2) * 0.01f), 0.022f - (k % 2) * 0.006f, Mat.Marble, SeaMarble * 0.9f);
            }
            for (int k = 0; k < 8; k++)
            {
                float a = (k * 45f + 10f) * Mathf.Deg2Rad;
                PropKit.Block(d, "Fold", new Vector3(0.05f, 0.95f, 0.05f), Mat.Marble, SeaMarble * 0.9f, foot + new Vector3(Mathf.Sin(a) * 0.47f, 0.52f, Mathf.Cos(a) * 0.47f), new Vector3(Mathf.Cos(a) * -9f, 0f, Mathf.Sin(a) * 9f), 0.02f);
            }
            var bronze = new Color(0.5f, 0.55f, 0.36f);
            var shoulderR = foot + new Vector3(0.36f, 1.8f, 0f);
            var elbowR = shoulderR + new Vector3(0.16f, -0.36f, 0.08f);
            var handR = elbowR + new Vector3(0.05f, 0.1f, 0.3f);
            PropKit.Bar(d, "Arm", shoulderR, elbowR, 0.13f, Mat.Marble, SeaMarble);
            PropKit.Bar(d, "Arm", elbowR, handR, 0.11f, Mat.Marble, SeaMarble);
            PropKit.Put(d, "Hand", ItemKit.Orb(0.07f, 8, 6), Mat.Marble, SeaMarble, handR);
            PropKit.Put(d, "Bowl", MeshKit.Lathe("seaBowl", new[] { new Vector2(0f, 0f), new Vector2(0.08f, 0.01f), new Vector2(0.2f, 0.08f), new Vector2(0.24f, 0.12f), new Vector2(0.2f, 0.11f), new Vector2(0f, 0.05f) }, 12, false), Mat.Gold, bronze, handR + Vector3.up * 0.05f);
            PropKit.Glow(d, "BowlLight", ItemKit.Orb(0.06f, 8, 6), Pearl * 0.7f, handR + Vector3.up * 0.13f);
            var shoulderL = foot + new Vector3(-0.36f, 1.8f, 0f);
            var elbowL = shoulderL + new Vector3(-0.12f, -0.32f, 0.08f);
            var handL = elbowL + new Vector3(-0.1f, 0.24f, 0.14f);
            PropKit.Bar(d, "Arm", shoulderL, elbowL, 0.13f, Mat.Marble, SeaMarble);
            PropKit.Bar(d, "Arm", elbowL, handL, 0.11f, Mat.Marble, SeaMarble);
            PropKit.Put(d, "Hand", ItemKit.Orb(0.07f, 8, 6), Mat.Marble, SeaMarble, handL);
            var butt = new Vector3(handL.x, 0.75f, handL.z);
            var head = new Vector3(handL.x, handL.y + 1.5f, handL.z);
            PropKit.Bar(d, "Shaft", butt, head, 0.05f, Mat.Gold, bronze);
            PropKit.Block(d, "Cross", new Vector3(0.5f, 0.05f, 0.05f), Mat.Gold, bronze, head, default, 0.012f);
            foreach (float s in new[] { -1f, 0f, 1f })
            {
                var tine = head + new Vector3(s * 0.22f, 0f, 0f);
                PropKit.Put(d, "Tine", PropKit.Shard(0.028f, s == 0f ? 0.5f : 0.38f, 4, 0.75f), Mat.Gold, bronze * 1.1f, tine, new Vector3(0f, 45f, -s * 6f));
                if (s != 0f) PropKit.Put(d, "Barb", PropKit.Stud(0.018f, 0.08f, 0.05f), Mat.Gold, bronze, tine + new Vector3(s * 0.01f, 0.28f, 0f), new Vector3(0f, 0f, s * 150f));
            }
            Barnacles(d, foot + new Vector3(0.3f, 0.25f, 0.42f), new Vector3(0.4f, 0f, 1f).normalized, 0.22f, 12, 4);
            Barnacles(d, new Vector3(-1.6f, 0.5f, 0.6f), Vector3.up, 0.3f, 8, 8);
            NoShadow(PropKit.Put(d, "Drape", PropKit.Frond(1.3f, 0.16f, 6), Mat.Cloth, Kelp, shoulderL + new Vector3(0.05f, 0.1f, 0.06f), new Vector3(180f, 20f, 0f)));
            for (int i = 0; i < 3; i++)
                Coral(d, new Vector3(Mathf.Cos(i * 2.1f + 0.5f) * 2.1f, 0.25f, Mathf.Sin(i * 2.1f + 0.5f) * 2.1f), 0.45f + i * 0.08f, i + 9, i % 2 == 0 ? CoralRed : CoralPale);
            var offering = PropKit.Shell(0.12f, 0.06f, 7, 0.012f, false);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f + R();
                var at = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.5f + Vector3.up * 0.5f;
                if (i % 2 == 0) { Props.Candles(lights, at, new Color(0.5f, 0.95f, 0.85f)); continue; }
                var local = Quaternion.Inverse(rot) * (at - c);
                PropKit.Put(d, "Offering", offering, Mat.Bone, CoralPale, local, new Vector3(0f, R() * 360f, 0f));
                PropKit.Glow(d, "Pearl", ItemKit.Orb(0.035f, 8, 6), Pearl * 0.5f, local + Vector3.up * 0.07f);
            }
            MeshKit.MergeParts(d);
            Landmark(lights, c + Vector3.up * 3.5f, new Color(0.4f, 0.85f, 0.75f), 9f, 3f);
        }

        private static void Clam(Vector3 c, Quaternion rot, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var shellTone = new Color(0.72f, 0.68f, 0.62f);
            var outer = PropKit.Shell(1.2f, 0.42f, 9, 0.17f, false);
            var inner = PropKit.Shell(1.2f, 0.42f, 9, 0.17f, true);
            b.Add(outer, Tinted(Mat.Marble, shellTone), Matrix4x4.TRS(c + Vector3.up * 0.42f, rot * Quaternion.Euler(180f, 0f, 0f), Vector3.one));
            var d = Detail(lights, "ClamArt", c, rot);
            var glow = Detail(lights, "ClamPearl", c, rot);
            var hinge = new Vector3(0f, 0.42f, -1.15f);
            var open = Quaternion.Euler(-48f, 0f, 0f);
            var valve = hinge + open * new Vector3(0f, 0f, 1.15f);
            PropKit.Put(d, "Valve", outer, Mat.Marble, shellTone * 1.04f, valve, open.eulerAngles);
            PropKit.Put(d, "Nacre", inner, Mat.Marble, Nacre, valve, open.eulerAngles);
            PropKit.Put(d, "Bed", PropKit.Puddle(1.12f, 4, 0.05f, 24), Mat.Marble, Nacre * 0.9f, new Vector3(0f, 0.37f, 0f), Vector3.zero, new Vector3(1.22f, 1f, 0.95f));
            PropKit.Put(d, "Mantle", ItemKit.Torus(1f, 0.08f, 28, 5), Mat.Leather, new Color(0.2f, 0.42f, 0.5f), new Vector3(0f, 0.42f, 0f), Vector3.zero, new Vector3(1.22f, 0.7f, 1f));
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                PropKit.Glow(glow, "Spot", ItemKit.Orb(0.03f, 6, 4), new Color(0.3f, 0.85f, 1f) * 0.6f, new Vector3(Mathf.Cos(a) * 1.22f * 1.06f, 0.47f, Mathf.Sin(a) * 1.06f));
            }
            Barnacles(d, new Vector3(0.95f, 0.25f, 0.3f), new Vector3(1f, -0.3f, 0f).normalized, 0.35f, 12, 6);
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f + R() * 0.3f;
                float r = 1.85f + R() * 0.4f;
                Coral(d, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), 0.5f + R() * 0.7f, i + 20, R() < 0.5f ? CoralRed : CoralPale);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 30f) * Mathf.Deg2Rad;
                PropKit.Put(d, "Brain", PropKit.Rock(i + 6, 0.12f), Mat.Bone, new Color(0.8f, 0.62f, 0.5f), new Vector3(Mathf.Cos(a) * 1.75f, 0.1f, Mathf.Sin(a) * 1.75f), new Vector3(0f, i * 50f, 0f), new Vector3(0.42f, 0.28f, 0.38f));
            }
            PropKit.Glow(glow, "Pearl", ItemKit.Orb(0.3f, 14, 10), Pearl * 0.6f, Vector3.up * 0.72f);
            MeshKit.MergeParts(glow);
            MeshKit.MergeParts(d);
            Landmark(lights, c + Vector3.up * 1.2f, Pearl, 6f, 2.2f);
        }
    }
}
