using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        public const int SetPieceKits = 6, SetPiecesPerKit = 6;
        private const double SetPieceChance = 0.5;
        private const float SetPieceMargin = 0.7f;

        public static readonly string[][] SetPieceNames =
        {
            new[] { "Bone Wheel", "Skull Pyramid", "Gibbet Cage", "Charnel Cart", "Ossuary Lectern", "Bone Throne" },
            new[] { "Fouled Anchor", "Barnacled Chest", "Wrecked Rowboat", "Net Rack", "Drowned Bell", "Kelp Saint" },
            new[] { "Armour Stand", "Banquet Table", "Silent Harp", "Celestial Globe", "Gilded Birdcage", "Tapestry Loom" },
            new[] { "Organ Pipes", "Confessional", "Reliquary Cabinet", "Pulpit", "Bell Frame", "Baptismal Font" },
            new[] { "Void Obelisk", "Hanging Runestones", "Grasping Growth", "Void Cocoons", "Hollow Gate", "Crystallised Delver" },
            new[] { "Chained Cauldron", "Iron Maiden", "Spiked Rack", "Brimstone Brazier", "Horned Altar", "Flayed Banner" },
        };

        private static readonly System.Action<Spot>[] SetPieceBuilders =
        {
            BoneWheel, SkullPyramid, GibbetCage, CharnelCart, OssuaryLectern, BoneThrone,
            FouledAnchor, BarnacledChest, WreckedRowboat, NetRack, DrownedBell, KelpSaint,
            ArmourStand, BanquetTable, SilentHarp, CelestialGlobe, GildedBirdcage, TapestryLoom,
            OrganPipes, Confessional, ReliquaryCabinet, Pulpit, BellFrame, BaptismalFont,
            VoidObelisk, HangingRunestones, GraspingGrowth, VoidCocoons, HollowGate, CrystallisedDelver,
            ChainedCauldron, IronMaiden, SpikedRack, BrimstoneBrazier, HornedAltar, FlayedBanner,
        };

        public static int SetPieceKit(DungeonTheme t) => t.Hell ? 5 : Mathf.Clamp(DepthOf(t), 0, 4);

        public static void SetPiece(int kit, int index, MeshKit.Batcher b, Transform lights, Vector3 at, Quaternion face, float ceiling, System.Random rng, MeshKit.Batcher loose = null)
        {
            var glows = PieceHolder(lights);
            var s = new Spot(b, glows, at, face, ceiling, rng, loose);
            int i = kit * SetPiecesPerKit + index;
            (i >= 0 && i < SetPieceBuilders.Length ? SetPieceBuilders[i] : FlayedBanner)(s);
            MeshKit.MergeParts(glows);
        }

        private static Transform PieceHolder(Transform lights)
        {
            var holder = new GameObject("PieceLights").transform;
            holder.SetParent(lights, false);
            return holder;
        }

        private readonly struct Spot
        {
            public readonly MeshKit.Batcher B, Loose;
            public readonly Transform Lights;
            public readonly Vector3 At;
            public readonly Quaternion Face;
            public readonly float Ceiling;
            public readonly System.Random Rng;

            public Spot(MeshKit.Batcher b, Transform lights, Vector3 at, Quaternion face, float ceiling, System.Random rng, MeshKit.Batcher loose = null)
            {
                B = b; Loose = loose ?? b; Lights = lights; At = at; Face = face; Ceiling = ceiling; Rng = rng;
            }

            public void PutLoose(Mesh mesh, string mat, Vector3 local, Quaternion rotation, Vector3 scale) =>
                Loose.Add(mesh, mat, Matrix4x4.TRS(At + Face * local, Face * rotation, scale));

            public void Line(string mat, Vector3 a, Vector3 b, float radius, int sides = 5)
            {
                var d = b - a;
                float len = d.magnitude;
                if (len < 0.001f) return;
                PutLoose(MeshKit.Cylinder(radius, radius, len, sides), mat, a, Quaternion.FromToRotation(Vector3.up, d / len), Vector3.one);
            }

            public Vector3 P(float x, float y, float z) => At + Face * new Vector3(x, y, z);
            public Quaternion Q(float x, float y, float z) => Face * Quaternion.Euler(x, y, z);
            public float R(float a, float b) => a + (float)Rng.NextDouble() * (b - a);

            public void Box(string mat, float x, float y, float z, float sx, float sy, float sz, float rx = 0f, float ry = 0f, float rz = 0f) =>
                B.Add(PropKit.Bevel(new Vector3(sx, sy, sz), Mathf.Clamp(Mathf.Min(sx, Mathf.Min(sy, sz)) * 0.18f, 0.003f, 0.02f)), mat, Matrix4x4.TRS(P(x, y, z), Q(rx, ry, rz), Vector3.one));

            public void Put(Mesh mesh, string mat, float x, float y, float z, float rx = 0f, float ry = 0f, float rz = 0f) =>
                B.Add(mesh, mat, Matrix4x4.TRS(P(x, y, z), Q(rx, ry, rz), Vector3.one));

            public void Put(Mesh mesh, string mat, Vector3 local, Vector3 euler, Vector3 scale) => Put(mesh, mat, local, Quaternion.Euler(euler), scale);

            public void Put(Mesh mesh, string mat, Vector3 local, Quaternion rotation, Vector3 scale) =>
                B.Add(mesh, mat, Matrix4x4.TRS(At + Face * local, Face * rotation, scale));

            public void Rod(string mat, Vector3 a, Vector3 b, float radius, int sides = 6)
            {
                var d = b - a;
                float len = d.magnitude;
                if (len < 0.001f) return;
                B.Add(MeshKit.Cylinder(radius, radius, len, sides), mat, Matrix4x4.TRS(P(a.x, a.y, a.z), Face * Quaternion.FromToRotation(Vector3.up, d / len), Vector3.one));
            }

            public GameObject Glow(Mesh mesh, Color glow, float x, float y, float z, Vector3 scale = default) =>
                GlowOn(Lights, mesh, glow, P(x, y, z), Face.eulerAngles, scale);

            public static GameObject GlowOn(Transform parent, Mesh mesh, Color glow, Vector3 local, Vector3 euler = default, Vector3 scale = default)
            {
                var go = MeshKit.Part(parent, "Glow", mesh, Mat.Glow, local, euler, scale == default ? Vector3.one : scale);
                var r = go.GetComponent<Renderer>();
                ArtLibrary.SetGlow(r, glow);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return go;
            }

            public void Fire(Vector3 local, float size, Color color, float intensity = 0f, float range = 1f) =>
                Props.AddFlame(Lights, P(local.x, local.y, local.z), size, color, intensity, range, false, intensity > 0f);

            public void Bone(Vector3 a, Vector3 b, float thick = 1f, string mat = null)
            {
                var d = b - a;
                float len = d.magnitude;
                if (len < 0.001f) return;
                B.Add(LongBone, mat ?? Tinted(Mat.Bone, Hue.OldBone), Matrix4x4.TRS(P(a.x, a.y, a.z), Face * Quaternion.FromToRotation(Vector3.up, d / len), new Vector3(thick, len / 0.48f, thick)));
            }

            public void SkullAt(Vector3 local, float yaw, float scale = 1f, float pitch = 0f)
            {
                var m = Matrix4x4.TRS(P(local.x, local.y, local.z), Q(pitch, yaw, 0f), Vector3.one * (scale * 0.3f)) * Matrix4x4.Translate(new Vector3(0f, -0.5f, 0f));
                B.Add(SkullMesh(2), Tinted(Mat.Bone, Hue.OldBone), m);
                B.Add(SkullHoles(2), Mat.Dark, m);
            }

            public void Candle(Vector3 local, float height = 0.12f, float radius = 0.025f)
            {
                Put(SetCandle, Tinted(Mat.Cloth, Dressing.Wax), local, Vector3.zero, new Vector3(radius / 0.025f, height / 0.12f, radius / 0.025f));
                Put(MeshKit.Cylinder(0.002f, 0.002f, 0.025f, 4), Mat.Dark, local + Vector3.up * height, Vector3.zero, Vector3.one);
                Glow(MeshKit.Ball(0.018f, 6, 4), Dressing.Fire, local.x, local.y + height + 0.03f, local.z, new Vector3(0.8f, 1.7f, 0.8f));
            }

            public Transform Hang(string name, float x, float y, float z)
            {
                var t = MeshKit.Pivot(Lights, name, P(x, y, z));
                t.rotation = Face;
                return t;
            }
        }

        private static class Hue
        {
            public static readonly Color OldBone = new Color(0.78f, 0.72f, 0.6f), Rust = new Color(0.52f, 0.36f, 0.26f), Iron = new Color(0.32f, 0.31f, 0.33f),
                Rotwood = new Color(0.34f, 0.26f, 0.19f), Kelp = new Color(0.16f, 0.3f, 0.18f), Gilt = new Color(1f, 0.82f, 0.45f),
                Velvet = new Color(0.42f, 0.07f, 0.1f), Ebony = new Color(0.16f, 0.12f, 0.1f), Void = new Color(0.55f, 0.25f, 1f), Ember = new Color(1f, 0.42f, 0.12f);
        }

        private static Mesh SetCandle => MeshKit.Lathe("setCandle", new[]
        {
            new Vector2(0f, 0f), new Vector2(0.03f, 0f), new Vector2(0.031f, 0.012f), new Vector2(0.026f, 0.03f), new Vector2(0.025f, 0.08f), new Vector2(0.028f, 0.1f),
            new Vector2(0.026f, 0.117f), new Vector2(0.02f, 0.12f), new Vector2(0.012f, 0.112f), new Vector2(0f, 0.11f),
        }, 8, false);

        private static Mesh LongBone => MeshKit.Lathe("setBone", new[]
        {
            new Vector2(0f, 0f), new Vector2(0.045f, 0.012f), new Vector2(0.05f, 0.04f), new Vector2(0.024f, 0.09f), new Vector2(0.021f, 0.24f),
            new Vector2(0.024f, 0.39f), new Vector2(0.05f, 0.44f), new Vector2(0.044f, 0.47f), new Vector2(0f, 0.48f),
        }, 6);
    }
}
