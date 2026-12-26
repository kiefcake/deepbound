using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        public const int WallPiecesPerKit = 6;
        private const float WallPieceHalf = 1.1f, WallPieceGap = 2.4f;

        public static readonly System.Collections.Generic.List<(Vector3 at, Vector3 inward)> WallPieceSpots = new System.Collections.Generic.List<(Vector3, Vector3)>();

        public static readonly string[][] WallPieceNames =
        {
            new[] { "Skull Niches", "Femur Rack", "Bone Sconce", "Epitaph Stone", "Hanging Manacles", "Charnel Frieze" },
            new[] { "Cork Net", "Barnacled Porthole", "Anchor Chain", "Coral Relief", "Ship's Wheel", "Lobster Pots" },
            new[] { "Tapestry", "Portrait", "Mounted Arms", "Antler Trophy", "Weapon Rack", "Gilded Mirror" },
            new[] { "Votive Shelf", "Memorial Tablet", "Stations Relief", "Wall Candelabrum", "Saint's Niche", "Rose Window" },
            new[] { "Wall of Eyes", "Crystal Vein", "Void Crack", "Rune Slab", "Sunken Delver", "Ammonite Fossil" },
            new[] { "Meat Hooks", "Wall Cage", "Hide Frames", "Horned Skull Shelf", "Brimstone Vent", "Branding Rack" },
        };

        private static readonly System.Action<Spot>[] WallPieceBuilders =
        {
            WallSkullNiches, WallFemurRack, WallBoneSconce, WallEpitaph, WallManacles, WallCharnelFrieze,
            WallCorkNet, WallPorthole, WallAnchorChain, WallCoralRelief, WallShipsWheel, WallLobsterPots,
            WallTapestry, WallPortrait, WallMountedArms, WallAntlers, WallWeaponRack, WallMirror,
            WallVotives, WallMemorial, WallStations, WallCandelabrum, WallSaintNiche, WallRoseWindow,
            WallEyes, WallCrystalVein, WallVoidCrack, WallRuneSlab, WallSunkenDelver, WallAmmonite,
            WallMeatHooks, WallCage, WallHideFrames, WallHornedSkulls, WallBrimstoneVent, WallBrandingRack,
        };

        public static void WallPiece(int kit, int index, MeshKit.Batcher b, Transform lights, Vector3 at, Quaternion face, float ceiling, System.Random rng, MeshKit.Batcher loose = null)
        {
            var glows = PieceHolder(lights);
            var s = new Spot(b, glows, at, face, ceiling, rng, loose);
            int i = Mathf.Clamp(kit, 0, SetPieceKits - 1) * WallPiecesPerKit + Mathf.Clamp(index, 0, WallPiecesPerKit - 1);
            WallPieceBuilders[i](s);
            MeshKit.MergeParts(glows);
        }

        private static void PlaceWallPieces(DungeonLayout.Room room, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            if (room.Feature == RoomFeature.Descent || room.Feature == RoomFeature.Stairwell || room.Height < 3.4f) return;
            int kit = SetPieceKit(theme), want = room.Kind == RoomKind.Start ? 1 : 1 + rng.Next(0, 3), used = 0;
            for (int tries = 0; tries < 14 && want > 0; tries++)
            {
                int side = rng.Next(4);
                if (room.Balconies.Contains(side)) continue;
                var runs = WallRuns(room, side, 0f, 3.2f, 0.9f);
                if (runs.Count == 0) continue;
                var (a, e) = runs[rng.Next(runs.Count)];
                float len = WallLength(room, side);
                a = Mathf.Max(a, -len / 2f + 1.3f) + WallPieceHalf;
                e = Mathf.Min(e, len / 2f - 1.3f) - WallPieceHalf;
                if (e < a) continue;
                float t = a + (float)rng.NextDouble() * (e - a);
                if (TorchNear(room, side, t, WallPieceHalf + 0.5f) || BayNear(room, side, t, WallPieceHalf + 1f)) continue;
                WallFrame(room, side, out var face, out var tangent, out var outward);
                var at = face + tangent * t - outward * 0.02f;
                var probe = at - outward * 0.8f;
                if (InLiftShaft(room, probe, 1f) || NearLift(room, probe, 1f) || OnDeckOrRamp(room, probe, 0.5f) || DungeonLayout.InLowArea(room, probe) || room.RaisedAt(probe) > 0.05f) continue;
                if (Crowded(room, probe)) continue;
                int pick = UnusedWallPiece(used, rng.Next(WallPiecesPerKit));
                if (pick < 0) return;
                var facing = Quaternion.LookRotation(-outward);
                if (!Occupancy.Take(Piece(at, facing, WallPieceBounds(kit, pick, room.Height), WallPieceNames[kit][pick]), PieceRule)) continue;
                used |= 1 << pick;
                WallPieceSpots.Add((probe, -outward));
                WallPiece(kit, pick, b, lights, at, facing, room.Height, rng, soft);
                Inscribe(kit, pick, at, -outward, rng);
                want--;
            }
        }

        private static bool Crowded(DungeonLayout.Room room, Vector3 p)
        {
            foreach (var f in room.FeatureSpots) if (Vector3.Distance(f, p) < 2f) return true;
            foreach (var (spot, _) in ThemeSpots) if (Vector3.Distance(spot, p) < WallPieceGap) return true;
            foreach (var (spot, _) in WallPieceSpots) if (Vector3.Distance(spot, p) < WallPieceGap + 0.6f) return true;
            return false;
        }

        private static int UnusedWallPiece(int used, int start)
        {
            for (int k = 0; k < WallPiecesPerKit; k++)
            {
                int pick = (start + k) % WallPiecesPerKit;
                if ((used & (1 << pick)) == 0) return pick;
            }
            return -1;
        }

        private static GameObject GlowAt(Spot s, Mesh mesh, Color glow, Vector3 local, Vector3 euler, Vector3 scale) =>
            Spot.GlowOn(s.Lights, mesh, glow, s.P(local.x, local.y, local.z), s.Q(euler.x, euler.y, euler.z).eulerAngles, scale);

        private static Mesh RingMesh(float radius, float thick, int sides = 12) =>
            MeshKit.Lathe("wallRing" + Mathf.RoundToInt(radius * 1000f) + "_" + Mathf.RoundToInt(thick * 1000f), new[]
            {
                new Vector2(radius - thick, -thick), new Vector2(radius + thick, -thick), new Vector2(radius + thick, thick), new Vector2(radius - thick, thick), new Vector2(radius - thick, -thick),
            }, sides, false);

        private static Mesh DiscMesh(float radius, float thick, int sides = 14) => MeshKit.Cylinder(radius, radius, thick, sides);

        private static Mesh WallSpikeMesh(float radius, float length, int sides = 5) =>
            MeshKit.Lathe("wallSpike" + Mathf.RoundToInt(radius * 1000f) + "_" + Mathf.RoundToInt(length * 1000f), new[] { new Vector2(radius, 0f), new Vector2(0f, length) }, sides);

        private static void Ring(Spot s, string mat, Vector3 at, float radius, float thick, Vector3 euler) =>
            s.Put(RingMesh(radius, thick), mat, at, euler, Vector3.one);

        private static void Disc(Spot s, string mat, Vector3 at, float radius, float thick, float sx = 1f, float sy = 1f) =>
            s.Put(DiscMesh(radius, thick), mat, at, new Vector3(90f, 0f, 0f), new Vector3(sx, 1f, sy));

        private static void Chain(Spot s, string mat, Vector3 a, Vector3 b, float sag, float link = 0.07f, float gauge = 0.12f)
        {
            float span = Vector3.Distance(a, b) + sag;
            int n = Mathf.Max(2, Mathf.CeilToInt(span / (link * 1.5f)));
            var prev = a;
            for (int k = 1; k <= n; k++)
            {
                float u = (float)k / n;
                var p = Vector3.Lerp(a, b, u) + Vector3.down * (4f * sag * u * (1f - u));
                var dir = p - prev;
                if (dir.sqrMagnitude > 0.00001f)
                {
                    var rot = Quaternion.LookRotation(dir.normalized, k % 2 == 0 ? Vector3.forward : Vector3.right);
                    s.PutLoose(RingMesh(link * 0.5f, link * gauge, 8), mat, (p + prev) * 0.5f, rot, new Vector3(1f, 1f, 1.5f));
                }
                prev = p;
            }
        }

        private static void Branch(Spot s, string mat, Vector3 at, Vector3 dir, float length, float radius, int depth, float spread)
        {
            var end = at + dir.normalized * length;
            s.Rod(mat, at, end, radius, 5);
            if (depth <= 0) return;
            float r = s.R(-1f, 1f);
            Branch(s, mat, end, Quaternion.Euler(0f, 0f, spread + r * 10f) * dir, length * 0.72f, radius * 0.72f, depth - 1, spread);
            Branch(s, mat, end, Quaternion.Euler(r * 12f, 0f, -spread * 0.8f) * dir, length * 0.66f, radius * 0.72f, depth - 1, spread);
        }
    }
}
