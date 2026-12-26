using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        private const float PiecePad = 0.06f, BayDepth = 0.6f, ThemedBayHalf = 1.3f, PlainBayHalf = 0.41f, PlainBayDepth = 0.54f;
        private const Occupancy.Rule PieceRule = Occupancy.Rule.Spots | Occupancy.Rule.Hubs;

        private enum Measured : byte { SetPiece, WallPiece, Theme, Extra, Prop }

        private static readonly Dictionary<long, Bounds> measured = new Dictionary<long, Bounds>();

        private static long MeasureKey(Measured kind, int a, int b, float ceiling) =>
            ((long)kind << 48) | ((long)(a & 0xffff) << 32) | ((long)(b & 0xffff) << 16) | (long)Mathf.Clamp(Mathf.RoundToInt(ceiling * 2f), 0, 0xffff);

        private static Bounds Measure(long key, System.Action<MeshKit.Batcher, Transform> build, float floor = 0f)
        {
            if (measured.TryGetValue(key, out var known)) return known;
            var bounds = MeshBounds(build, out bool any);
            if (!any) bounds = new Bounds(Vector3.up * (floor + 0.5f), Vector3.one);
            bounds.center -= Vector3.up * floor;
            bounds.Expand(new Vector3(PiecePad * 2f, 0f, PiecePad * 2f));
            measured[key] = bounds;
            return bounds;
        }

        private static Bounds MeshBounds(System.Action<MeshKit.Batcher, Transform> build, out bool any)
        {
            var root = new GameObject("Measure");
            root.SetActive(false);
            var batch = new MeshKit.Batcher();
            build(batch, root.transform);
            batch.Build(root.transform, "Measure", collide: false);
            var bounds = new Bounds();
            any = false;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var local = mf.sharedMesh.bounds;
                var m = mf.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var corner = local.center + Vector3.Scale(local.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f));
                    var w = m.MultiplyPoint3x4(corner);
                    if (any) bounds.Encapsulate(w);
                    else { bounds = new Bounds(w, Vector3.zero); any = true; }
                }
            }
            Object.Destroy(root);
            return bounds;
        }

        public static readonly List<(Props.Footprint Part, int Cluster)> Parts = new List<(Props.Footprint, int)>();

        private static void RecordModel(string slug, float height, Vector3 floor, float yaw)
        {
            var size = ModelKit.Footprint(slug, height);
            if (size.x > 0f) Parts.Add((new Props.Footprint { At = floor, Half = size / 2f, Yaw = yaw, Height = height, What = slug }, Occupancy.LastCluster));
        }

        private static void RecordBuilt(string what, Vector3 floor, float yaw, System.Action<MeshKit.Batcher> build)
        {
            var local = MeshBounds((mb, _) => build(mb), out bool any);
            if (!any) return;
            var face = Quaternion.Euler(0f, yaw, 0f);
            var centre = floor + face * new Vector3(local.center.x - floor.x, 0f, local.center.z - floor.z);
            centre.y = local.min.y;
            Parts.Add((new Props.Footprint { At = centre, Half = new Vector2(local.extents.x, local.extents.z), Yaw = yaw, Height = local.size.y, What = what }, Occupancy.LastCluster));
        }

        private static Props.Footprint Piece(Vector3 at, Quaternion face, Bounds local, string what)
        {
            var centre = at + face * new Vector3(local.center.x, 0f, local.center.z);
            centre.y = at.y + local.min.y;
            return new Props.Footprint { At = centre, Half = new Vector2(local.extents.x, local.extents.z), Yaw = face.eulerAngles.y, Height = local.size.y, What = what };
        }

        private static Props.Footprint Square(Vector3 floor, float half, float height, string what, float yaw = 0f) =>
            new Props.Footprint { At = floor, Half = new Vector2(half, half), Yaw = yaw, Height = height, What = what };

        private static bool Model(string slug, float height, Vector3 floor, float yaw, out Props.Footprint piece)
        {
            var size = ModelKit.Footprint(slug, height);
            piece = new Props.Footprint { At = floor, Half = size / 2f + Vector2.one * PiecePad, Yaw = yaw, Height = height, What = slug };
            return size.x > 0f;
        }

        private static bool TakeModel(string slug, float height, Vector3 floor, float yaw)
        {
            if (!Model(slug, height, floor, yaw, out var piece)) return false;
            if (Occupancy.Take(piece, PieceRule)) return true;
            if (Recording) HauntModel(slug, height, floor, yaw);
            return false;
        }

        public readonly struct Ghost
        {
            public readonly string What;
            public readonly Vector3 At;
            public readonly System.Action<MeshKit.Batcher, Transform> Build;
            public Ghost(string what, Vector3 at, System.Action<MeshKit.Batcher, Transform> build) { What = what; At = at; Build = build; }
        }

        public static readonly List<Ghost> Ghosts = new List<Ghost>();

        public static bool Recording;

        private static void HauntModel(string slug, float height, Vector3 floor, float yaw) =>
            Ghosts.Add(new Ghost(slug, floor, (gb, _) => gb.AddModel(slug, height, floor, yaw)));

        private static void HauntHeap(Vector3 p, float sx, float sz, int kind) =>
            Ghosts.Add(new Ghost(CornerHeap(p, sx, sz, kind)[0].What, p, (gb, _) => BuildHeap(gb, p, sx, sz, kind, new System.Random(kind))));

        private static void HauntWall(string what, Vector3 at, Vector3 inward, System.Action<MeshKit.Batcher, Transform, Vector3, Vector3> build) =>
            Ghosts.Add(new Ghost(what, at, (gb, gh) => build(gb, gh, at, inward)));

        private static System.Action<MeshKit.Batcher, Transform, Vector3, Vector3> SetPieceGhost(int kit, int pick, float ceiling) =>
            (gb, gh, at, inward) => SetPiece(kit, pick, gb, gh, at, Quaternion.LookRotation(inward), ceiling, new System.Random(kit * 7 + pick));

        private static System.Action<MeshKit.Batcher, Transform, Vector3, Vector3> ThemeGhost(int set, int variant, DungeonLayout.Room room) =>
            (gb, gh, at, inward) => ThemePiece(set, variant, gb, gh, at, inward, room, new System.Random(set * 5 + variant));

        private static Bounds SetPieceBounds(int kit, int pick, float ceiling) =>
            Measure(MeasureKey(Measured.SetPiece, kit, pick, ceiling), (b, h) => SetPiece(kit, pick, b, h, Vector3.zero, Quaternion.identity, ceiling, new System.Random(kit * 7 + pick)));

        private static Bounds WallPieceBounds(int kit, int pick, float ceiling) =>
            Measure(MeasureKey(Measured.WallPiece, kit, pick, ceiling), (b, h) => WallPiece(kit, pick, b, h, Vector3.zero, Quaternion.identity, ceiling, new System.Random(kit * 11 + pick)));

        private static void PutBay(DungeonLayout.Room room, Vector3 foot, Vector3 inward, bool themed)
        {
            var face = Quaternion.LookRotation(inward);
            float half = themed ? ThemedBayHalf : PlainBayHalf, depth = themed ? BayDepth : PlainBayDepth;
            var wall = foot - inward * 0.17f;
            Occupancy.Put(new Props.Footprint { At = wall + inward * (depth / 2f), Half = new Vector2(half, depth / 2f), Yaw = face.eulerAngles.y, Height = room.Height, What = "Bay" });
        }
    }
}
