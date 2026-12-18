using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static class Lobby
    {
        public static readonly Vector3 Origin = new Vector3(0f, 300f, 0f);

        public const float Radius = 35f;

        public const float Spread = 1.35f;
        public static Vector3 S(float x, float y, float z) => new Vector3(x * Spread, y, z * Spread);
        private const float WallHeight = 9f, WallThick = 1.6f;

        public static readonly Vector3 BoardingCenter = Origin + S(0f, 0f, 18f);
        public const float BoardingRadius = 3.2f;

        public static readonly Vector3 MerchantSpot = Origin + S(-7.4f, 0f, -5f);
        public static readonly Vector3 AnvilSpot = Origin + S(-5.6f, 0f, 1.4f);
        public static readonly Vector3 AnvilFacing = Vector3.right;
        public const float GateBarrierHeight = 30f;
        public static readonly Vector3 TentCenter = Origin + new Vector3(14.4f, 0f, -19.3f);
        public const float TentRadius = 6f, TentWall = 3f;
        public static readonly Vector3 TentMouth = TentCenter + Vector3.left * TentRadius;
        public static readonly Vector3 DiceSpot = TentCenter + new Vector3(-2.3f, 0f, -2.1f);
        public static readonly Vector3 CofferSpot = TentCenter + new Vector3(-2.6f, 0f, 2.5f);
        public static readonly Vector3 TentFacing = Vector3.left;

        public static readonly Vector3 SlotSpot = TentCenter + new Vector3(4.3f, 0f, 0.4f);
        public static readonly Vector3 BlackjackSpot = TentCenter + new Vector3(0.9f, 0f, -3.2f);

        public static readonly Vector3 PokerSpot = TentCenter + new Vector3(1.3f, 0f, 3.1f);
        public static readonly Vector3 GongSpot = Origin + S(8.5f, 0f, 6f);

        public static readonly Vector3 TavernCenter = Origin + new Vector3(-14.6f, 0f, -19.3f);
        public const float TavernHalfX = 6f, TavernHalfZ = 5f, TavernWall = 3.6f;
        public static readonly Vector3 TavernKeepSpot = TavernCenter + new Vector3(-TavernHalfX + 2.1f, 0f, 0.8f);
        public static readonly Vector3 TavernBandSpot = TavernCenter + new Vector3(2.6f, 0f, -TavernHalfZ + 1.95f);
        public static bool InTavern(Vector3 p) => Mathf.Abs(p.x - TavernCenter.x) < TavernHalfX && Mathf.Abs(p.z - TavernCenter.z) < TavernHalfZ && Mathf.Abs(p.y - TavernCenter.y) < 4f;
        public static readonly Vector3 GongFacing = Vector3.left;

        public static readonly Vector3 ShrineSpot = Origin + S(15.5f, 0f, -4f);

        public static readonly Vector3 YardShift = new Vector3(-4.05f, 0f, 34.4f);

        public static readonly Vector3 YardSpot = Origin + S(-9.1f, 0f, -8.2f) + YardShift;

        public static readonly Vector3 RunewrightSpot = Origin + S(12.6f, 0f, 3.2f);

        public static Vector3 CarriageStall => CarriageAt + new Vector3(0f, 0f, 2.2f);

        public static readonly Vector3 CarriageAt = Origin + S(0f, 0f, 19.5f);

        public static Vector3 HobbSpot => AnvilSpot + Vector3.left * 0.95f;

        public static readonly (Breakable.Kind kind, Vector3 at)[] CampBreakables =
        {
            (Breakable.Kind.Crate, MerchantSpot + new Vector3(1.6f, 0f, 3.0f)),
            (Breakable.Kind.Cask, MerchantSpot + new Vector3(2.75f, 0f, 2.55f)),
            (Breakable.Kind.Crate, AnvilSpot + new Vector3(-2.7f, 0f, 3.1f)),
            (Breakable.Kind.Cask, TavernCenter + new Vector3(TavernHalfX + 0.9f, 0f, 2.0f)),
            (Breakable.Kind.Cask, TavernCenter + new Vector3(TavernHalfX + 0.9f, 0f, 2.85f)),
            (Breakable.Kind.Crate, TavernCenter + new Vector3(TavernHalfX + 1.0f, 0f, -2.4f)),
            (Breakable.Kind.Urn, ShrineSpot + new Vector3(-1.6f, 0f, -2.9f)),
            (Breakable.Kind.Urn, ShrineSpot + new Vector3(-2.1f, 0f, 2.9f)),
            (Breakable.Kind.Crate, YardSpot + new Vector3(1.4f, 0f, -2.6f)),
        };
        public static Vector3 AldricSpot => ShrineSpot + new Vector3(-0.75f, 0.12f, 1.3f);
        public static Vector3 VeySpot => TailorSpot + TailorFacing * 1.45f;

        public static (FolkId id, Vector3 at)[] FolkBodies => new[]
        {
            (FolkId.Silas, MerchantSpot),
            (FolkId.Hobb, HobbSpot),
            (FolkId.Aldric, AldricSpot),
            (FolkId.Vey, VeySpot),
            (FolkId.Corwin, CarriageAt + new Vector3(0f, 0.9f, 2.2f)),
            (FolkId.Bones, BlackjackSpot + Vector3.back * 1f),
            (FolkId.Brann, YardSpot),
            (FolkId.Ysolde, RunewrightSpot),
        };

        public static readonly Vector3 BountySpot = Origin + S(-5.7f, 0f, 17.2f);

        public static readonly Vector3 RecordsSpot = BountySpot + new Vector3(0f, 0f, -3.4f);
        public static readonly Vector3 BountyFacing = Vector3.right;

        public static readonly Vector3 WellSpot = Origin + S(0f, 0f, -8.4f);

        public static readonly Vector3 TallyStallSpot = Origin + S(-6.6f, 0f, 8.2f);
        public static readonly Vector3 TallyStallFacing = Vector3.right;

        public static readonly Vector3 KnifeSpot = YardSpot + new Vector3(1.8f, 0f, -5.8f);
        public static readonly Vector3 KnifeFacing = Vector3.back;

        public static readonly Vector3 BellSpot = ShrineSpot + new Vector3(4.6f, 0f, -5.1f);
        public static readonly Vector3 BellFacing = Vector3.left;

        public static readonly Vector3 WrestleSpot = TavernCenter + new Vector3(TavernHalfX + 3.2f, 0f, -3.6f);
        public static readonly Vector3 WrestleFacing = Vector3.right;

        public static Vector3 ForgeChimney { get; private set; }
        public static Vector3 TavernChimney { get; private set; }

        private static void BuildGreenery(Vector3 o, MeshKit.Batcher d, Transform root)
        {
            var amb = root.gameObject.AddComponent<Art.CampAmbience>();
            amb.Ground = o.y;
            amb.Gate = CarriageAt + new Vector3(0f, 0f, 6f);
            amb.Chimneys.Add(TavernChimney);
            amb.Chimneys.Add(ForgeChimney);
            var rng = new System.Random(7);

            foreach (var (x, z, k) in new[] { (8.2f, 16.2f, 1f), (19f, 1f, 0.9f) })
            {
                var at = o + S(x, -0.04f, z);
                amb.Crowns.Add(Tree(d, at, k, rng));
                amb.Glades.Add(at);
            }
        }

        private static Vector3 Tree(MeshKit.Batcher d, Vector3 at, float k, System.Random rng)
        {
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            string bark = Mat.Wood + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.24f, 0.17f, 0.12f));
            var spin = Quaternion.Euler(R(-3f, 3f), R(0f, 360f), R(-3f, 3f));
            var scale = Vector3.one * k;
            d.Add(MeshKit.Lathe("campTreeTrunk", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.62f, 0f), new Vector2(0.44f, 0.2f), new Vector2(0.33f, 0.7f), new Vector2(0.28f, 2f),
                new Vector2(0.22f, 3.1f), new Vector2(0.14f, 4f), new Vector2(0f, 4.15f),
            }, 9), bark, Matrix4x4.TRS(at, spin, scale));

            var root = MeshKit.Cylinder(0.17f, 0.04f, 1.3f, 5);
            for (int i = 0; i < 5; i++)
            {
                var yaw = Quaternion.Euler(0f, i * 72f + R(-18f, 18f), 0f);
                d.Add(root, bark, Matrix4x4.TRS(at + yaw * new Vector3(0f, 0.32f, 0.18f) * k, yaw * Quaternion.Euler(R(101f, 108f), 0f, 0f), scale));
            }

            var crown = at + Vector3.up * 4.2f * k;
            var limb = MeshKit.Cylinder(0.14f, 0.05f, 1f, 6);
            var twig = MeshKit.Cylinder(0.06f, 0.02f, 1f, 5);
            var greens = new[] { new Color(0.2f, 0.31f, 0.11f), new Color(0.27f, 0.36f, 0.13f), new Color(0.34f, 0.4f, 0.16f) };
            string Leaf(int shade) => Mat.Cloth + "#" + ColorUtility.ToHtmlStringRGB(greens[shade]);
            int limbs = 5;
            for (int i = 0; i < limbs; i++)
            {
                var yaw = Quaternion.Euler(0f, i * 360f / limbs + R(-20f, 20f), 0f);
                var rot = yaw * Quaternion.Euler(R(42f, 62f), 0f, 0f);
                float len = R(1.6f, 2.2f);
                var from = at + Vector3.up * R(2.3f, 3.4f) * k;
                d.Add(limb, bark, Matrix4x4.TRS(from, rot, new Vector3(1f, len, 1f) * k));
                var tip = from + rot * Vector3.up * len * k;
                var twigRot = rot * Quaternion.Euler(0f, 0f, R(-35f, 35f)) * Quaternion.Euler(-20f, 0f, 0f);
                d.Add(twig, bark, Matrix4x4.TRS(from + rot * Vector3.up * len * 0.6f * k, twigRot, new Vector3(1f, 0.9f, 1f) * k));
                d.Add(MeshKit.Ball(1f, 8, 6), Leaf(0), Matrix4x4.TRS(tip + Vector3.down * 0.25f * k, Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(1.25f, 0.8f, 1.15f) * R(0.85f, 1.05f) * k));
                d.Add(MeshKit.Ball(1f, 8, 6), Leaf(1), Matrix4x4.TRS(tip + (yaw * Vector3.forward * -0.45f + Vector3.up * 0.5f) * k, Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(1f, 0.75f, 1f) * R(0.75f, 0.95f) * k));
            }
            d.Add(MeshKit.Ball(1f, 8, 6), Leaf(1), Matrix4x4.TRS(crown + Vector3.up * 0.4f * k, Quaternion.identity, new Vector3(1.7f, 1f, 1.6f) * k));
            d.Add(MeshKit.Ball(1f, 8, 6), Leaf(2), Matrix4x4.TRS(crown + Vector3.up * 1.3f * k, Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(1.15f, 0.8f, 1.1f) * k));
            return crown;
        }

        public static readonly Vector3 OmenSpot = Origin + S(5.2f, 0f, 14.5f);

        public static readonly Vector3 TailorSpot = Origin + S(-14.6f, 0f, -4f);
        public static readonly Vector3 TailorFacing = Vector3.right;
        public static readonly Vector3 MannequinSpot = Origin + S(-11.4f, 0f, -0.9f);

        public static readonly Vector3[] TargetSpots =
        {
            Origin + S(15.5f, 0f, 11f),
            Origin + S(17.5f, 0f, 11.5f),
            Origin + S(19.5f, 0f, 10.5f),
        };
        public static readonly Vector3 RangeCenter = Origin + S(15f, 0f, 11f);

        public static readonly Vector3[] DummySpots =
        {
            Origin + S(-13f, 0f, -16f) + YardShift,
            Origin + S(-13f, 0f, -11f) + YardShift,
        };

        public static readonly Vector3 FirePit = Origin + S(0f, 0f, -14f);
        public const int FireLogCount = 6;
        public const float FireLogRadius = 3.8f;
        public static float FireLogAngle(int i) => (i * 60f + 30f) * Mathf.Deg2Rad;

        public static (Vector3 at, Vector3 face)[] LogSeats()
        {
            var seats = new (Vector3, Vector3)[FireLogCount * 2];
            for (int i = 0; i < FireLogCount; i++)
            {
                float a = FireLogAngle(i);
                var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var along = Vector3.Cross(Vector3.up, outward);
                for (int k = 0; k < 2; k++)
                    seats[i * 2 + k] = (FirePit + outward * (FireLogRadius + 0.12f) + along * (k == 0 ? -0.45f : 0.45f) + Vector3.up * 0.12f, -outward);
            }
            return seats;
        }

        public static Vector3 SpawnFor(ulong clientId)
        {
            float angle = clientId * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
            return Origin + S(0f, 0f, -14f) + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 2.6f + Vector3.up * 0.1f;
        }

        public static bool InBoardingCircle(Vector3 p)
        {
            var d = p - BoardingCenter;
            return Mathf.Abs(d.y) < 2f && new Vector2(d.x, d.z).magnitude <= BoardingRadius;
        }

        private static readonly Color Fire = new Color(1f, 0.6f, 0.3f);

        public static GameObject Build()
        {
            FolkRounds.Reset();
            Props.Recording = new List<Props.Footprint>();
            var root = new GameObject("Lobby (Castle Ravenhold)");
            var structure = new MeshKit.Batcher();
            var dressing = new MeshKit.Batcher();
            var lights = root.transform;
            var o = Origin;

            BuildGround(o, structure, dressing);
            BuildCurtainWall(o, structure, dressing, lights);
            BuildKeep(o, structure, dressing, lights);
            BuildGatehouse(o, structure, dressing, lights);
            BuildRoad(o, dressing, lights);
            BuildForestRoad(o, root.transform, lights);
            BuildCastleLife(o, dressing, lights);
            BuildPlaza(o, dressing, lights);
            BuildStalls(o, dressing, lights);
            BuildTent(lights, dressing);
            BuildTavern(structure, dressing, lights);
            BuildStationLamps(dressing, lights);
            BuildTallyStall(dressing, lights);
            BuildSigns(dressing, lights);
            BuildYard(o, dressing, lights);
            BuildShrineNook(dressing, lights);
            BuildRange(dressing, lights);
            BuildGreenery(o, dressing, root.transform);
            BuildSky(lights);

            var fire = o + S(0f, 0f, -14f);
            BuildHearthStones(dressing, fire);

            for (int i = 0; i < FireLogCount; i++)
            {
                float a = FireLogAngle(i);
                var p = fire + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * FireLogRadius;
                var along = Vector3.Cross(Vector3.up, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));

                dressing.Add(MeshKit.Cylinder(0.25f, 0.25f, 1.8f, 8), Mat.Wood, Matrix4x4.TRS(p - along * 0.9f + Vector3.up * 0.25f, Quaternion.Euler(0f, -a * Mathf.Rad2Deg - 90f, 90f), Vector3.one));
            }
            Props.Bonfire(lights, fire, new Color(1f, 0.55f, 0.25f));

            CarriageRide.Build(root.transform, CarriageAt, Vector3.forward);

            Props.Townsfolk(lights, HobbSpot, HobbSpot + Vector3.right * 4f, Props.Folk.Smith);
            Props.Townsfolk(lights, AldricSpot, ShrineSpot + new Vector3(-4f, 0f, -0.6f), Props.Folk.Priest);
            Props.Townsfolk(lights, VeySpot, VeySpot + TailorFacing * 4f, Props.Folk.Tailor);
            Props.Townsfolk(lights, YardSpot, YardSpot + Vector3.right * 4f, Props.Folk.Sergeant);
            Props.Townsfolk(lights, RunewrightSpot, RunewrightSpot + new Vector3(-4f, 0f, -1f), Props.Folk.Runewright);
            BuildRuneStones(dressing, lights);

            structure.Build(root.transform, "LobbyStructure", collide: true);
            Art.AmbientLife.Ravens(lights, Origin, Radius, WallHeight);
            dressing.Build(root.transform, "LobbyDressing", collide: true);
            root.AddComponent<UI.CampChatter>();
            root.AddComponent<CampMemory>();
            root.AddComponent<CampWeather>();
            ApplyCastleAtmosphere();
            Art.PropColliders.Add(root.transform);
            Footprints = Props.Recording;
            Props.Recording = null;
            return root;
        }

        public static IReadOnlyList<Props.Footprint> Footprints { get; private set; } = new List<Props.Footprint>();

        public const int HearthStoneCount = 14;
        public const float HearthRadius = 1.35f;

        private static void BuildHearthStones(MeshKit.Batcher d, Vector3 fire)
        {
            var stone = MeshKit.Ball(0.5f, 8, 6);
            for (int i = 0; i < HearthStoneCount; i++)
            {
                float yaw = i * 360f / HearthStoneCount + (i % 3) * 4f;
                var outward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                float width = 0.4f + (i % 3) * 0.04f, height = 0.22f + (i % 2) * 0.05f;
                var at = fire + outward * HearthRadius + Vector3.up * height * 0.42f;
                var rot = Quaternion.LookRotation(outward) * Quaternion.Euler((i % 2) * 6f - 3f, 0f, (i % 3) * 5f - 5f);
                d.Add(stone, Mat.Rubble, Matrix4x4.TRS(at, rot, new Vector3(width, height, 0.32f)));
            }
        }

        public static void ApplyCastleAtmosphere()
        {
            DungeonBuilder.ApplyAtmosphere();

            RenderSettings.ambientSkyColor = new Color(0.3f, 0.3f, 0.4f);
            RenderSettings.ambientEquatorColor = new Color(0.26f, 0.2f, 0.17f);
            RenderSettings.ambientGroundColor = new Color(0.13f, 0.1f, 0.08f);
            RenderSettings.fogColor = new Color(0.045f, 0.055f, 0.09f);
            RenderSettings.fogDensity = 0.0095f;
            foreach (var cam in Camera.allCameras) cam.backgroundColor = RenderSettings.fogColor;
        }

        private static void BuildGround(Vector3 o, MeshKit.Batcher s, MeshKit.Batcher d)
        {
            s.Add(MeshKit.Cylinder(Radius + 2f, Radius + 2f, 0.4f, 48), Mat.Flagstone, Matrix4x4.Translate(o + Vector3.down * 0.4f));
        }

        private static void BuildCurtainWall(Vector3 o, MeshKit.Batcher s, MeshKit.Batcher d, Transform lights)
        {
            const int segments = 40;
            float segLen = 2f * Mathf.PI * (Radius + WallThick / 2f) / segments * 1.04f;
            for (int i = 0; i < segments; i++)
            {
                float deg = i * 360f / segments;

                if (Mathf.Abs(Mathf.DeltaAngle(deg, 90f)) < 7f) continue;
                float a = deg * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var rot = Quaternion.LookRotation(dir);
                var mid = o + dir * (Radius + WallThick / 2f);
                s.AddBox(mid + Vector3.up * WallHeight / 2f, new Vector3(segLen, WallHeight, WallThick), Mat.StoneWall, rot);

                d.AddBox(mid - dir * (WallThick / 2f + 0.3f) + Vector3.up * (WallHeight - 0.9f), new Vector3(segLen, 0.3f, 0.6f), Mat.StoneWall, rot);
                if (i % 2 == 0) d.AddBox(mid + Vector3.up * (WallHeight + 0.55f), new Vector3(segLen * 0.55f, 1.1f, WallThick), Mat.StoneWall, rot);

                if (i % 4 == 2) d.AddBox(mid - dir * (WallThick / 2f + 0.5f) + Vector3.up * WallHeight * 0.35f, new Vector3(1f, WallHeight * 0.7f, 1f), Mat.StoneWall, rot);
            }

            var cone = MeshKit.Lathe("towerCone", new[] { new Vector2(0f, 0f), new Vector2(3.4f, 0f), new Vector2(0f, 6.5f) }, 12);
            for (int i = 0; i < 6; i++)
            {
                float deg = i * 60f;
                float a = deg * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var p = o + dir * (Radius + 0.6f);
                s.Add(MeshKit.Cylinder(2.8f, 2.6f, 15f, 14), Mat.StoneWall, Matrix4x4.Translate(p));
                d.Add(MeshKit.Cylinder(3.1f, 3.1f, 0.6f, 14), Mat.StoneWall, Matrix4x4.Translate(p + Vector3.up * 15f));
                d.Add(cone, Mat.Dark, Matrix4x4.Translate(p + Vector3.up * 15.6f));

                for (int k = 0; k < 2; k++)
                {
                    var w = p - dir * 2.65f + Vector3.up * (6f + k * 4.5f);
                    d.AddBox(w, new Vector3(0.3f, 1.2f, 0.12f), Mat.Flame, Quaternion.LookRotation(dir));
                }
                Props.WallTorch(lights, p - dir * 2.75f + Vector3.up * 3f, -dir, i % 3 == 0, Fire);
            }
        }

        private static void BuildKeep(Vector3 o, MeshKit.Batcher s, MeshKit.Batcher d, Transform lights)
        {
            var c = o + new Vector3(0f, 0f, -Radius + 3f);
            s.AddBox(c + new Vector3(0f, 9f, -2f), new Vector3(16f, 18f, 6f), Mat.StoneWall);
            s.AddBox(c + new Vector3(0f, 14f, -2f), new Vector3(10f, 10f, 5f), Mat.StoneWall);
            var spire = MeshKit.Lathe("keepSpire", new[] { new Vector2(0f, 0f), new Vector2(1.2f, 0f), new Vector2(0f, 9f) }, 8);
            foreach (float x in new[] { -7.5f, 7.5f })
            {
                s.Add(MeshKit.Cylinder(1.4f, 1.3f, 21f, 10), Mat.StoneWall, Matrix4x4.Translate(c + new Vector3(x, 0f, 0.6f)));
                d.Add(spire, Mat.Dark, Matrix4x4.Translate(c + new Vector3(x, 21f, 0.6f)));
            }
            d.Add(spire, Mat.Dark, Matrix4x4.TRS(c + new Vector3(0f, 19f, -2f), Quaternion.identity, new Vector3(1.6f, 1.4f, 1.6f)));

            d.AddBox(c + new Vector3(0f, 2.6f, 1.05f), new Vector3(3.6f, 5.2f, 0.2f), Mat.Wood);
            d.AddBox(c + new Vector3(0f, 2.6f, 1.15f), new Vector3(0.12f, 5.2f, 0.1f), Mat.Steel);
            d.AddBox(c + new Vector3(-1.4f, 6f, 1.1f), new Vector3(1.8f, 0.5f, 0.4f), Mat.StoneWall, Quaternion.Euler(0f, 0f, -35f));
            d.AddBox(c + new Vector3(1.4f, 6f, 1.1f), new Vector3(1.8f, 0.5f, 0.4f), Mat.StoneWall, Quaternion.Euler(0f, 0f, 35f));
            var rose = MeshKit.Part(lights, "RoseWindow", MeshKit.Cylinder(2.4f, 2.4f, 0.1f, 20), Mat.Glow, c + new Vector3(0f, 11f, 1.05f), new Vector3(90f, 0f, 0f));
            ArtLibrary.SetGlow(rose.GetComponent<Renderer>(), new Color(0.9f, 0.35f, 0.25f) * 1.3f);
            for (int i = 0; i < 8; i++)
                d.AddBox(c + new Vector3(0f, 11f, 1.12f), new Vector3(0.12f, 4.8f, 0.08f), Mat.StoneWall, Quaternion.Euler(0f, 0f, i * 22.5f));

            foreach (float x in new[] { -4.5f, 4.5f })
                d.AddBox(c + new Vector3(x, 8f, 1.05f), new Vector3(0.9f, 4f, 0.1f), Mat.Flame);
            var glow = new GameObject("RoseLight").AddComponent<Light>();
            glow.transform.SetParent(lights, false);
            glow.transform.position = c + new Vector3(0f, 10f, 4f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.45f, 0.35f);
            glow.range = 14f;
            glow.intensity = 2.2f;
            Props.Banner(lights, c + new Vector3(-4.5f, 4.5f, 1.1f), Vector3.forward, new Color(0.45f, 0.08f, 0.1f));
            Props.Banner(lights, c + new Vector3(4.5f, 4.5f, 1.1f), Vector3.forward, new Color(0.45f, 0.08f, 0.1f));
        }

        private static void BuildGatehouse(Vector3 o, MeshKit.Batcher s, MeshKit.Batcher d, Transform lights)
        {
            var g = o + new Vector3(0f, 0f, Radius + 0.8f);
            foreach (float x in new[] { -3.6f, 3.6f })
            {
                s.AddBox(g + new Vector3(x, 6f, 0f), new Vector3(2.4f, 12f, 3.6f), Mat.StoneWall);
                d.AddBox(g + new Vector3(x, 12.6f, 0f), new Vector3(2.8f, 1.2f, 4f), Mat.StoneWall);
            }
            s.AddBox(g + new Vector3(0f, 9.5f, 0f), new Vector3(4.8f, 5f, 3.6f), Mat.StoneWall);

            for (int i = -2; i <= 2; i++) d.AddBox(g + new Vector3(i * 0.9f, 6.6f, -1.2f), new Vector3(0.14f, 1.4f, 0.14f), Mat.Steel);

            d.AddBox(g + new Vector3(0f, 7.05f, 0f), new Vector3(4.8f, 0.1f, 3.6f), Mat.StoneWall);
            Props.WallTorch(lights, g + new Vector3(-2.3f, 3.2f, -1.85f), Vector3.back, true, Fire);
            Props.WallTorch(lights, g + new Vector3(2.3f, 3.2f, -1.85f), Vector3.back, false, Fire);
        }

        private static void BuildForestRoad(Vector3 o, Transform root, Transform lights)
        {
            var f = new MeshKit.Batcher();
            float gateZ = Radius + 2.6f;

            f.AddBox(o + new Vector3(0f, -0.05f, gateZ + 45f), new Vector3(110f, 0.1f, 92f), Mat.Rubble);
            f.AddBox(o + new Vector3(0f, -0.02f, gateZ + 40f), new Vector3(4.4f, 0.06f, 82f), Mat.Flagstone);
            var rng = new System.Random(4021);
            for (float z = gateZ + 1f; z < gateZ + 80f; z += 1.6f)
                foreach (float s in new[] { -1f, 1f })
                    f.AddBox(o + new Vector3(s * (2.3f + (float)rng.NextDouble() * 0.3f), 0.04f, z), new Vector3(0.5f, 0.1f + (float)rng.NextDouble() * 0.08f, 1.3f), Mat.Rubble,
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 20f - 10f, 0f));

            var trunk = MeshKit.Cylinder(0.22f, 0.14f, 1f, 6);
            var cone = MeshKit.Lathe("pineTier", new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f) }, 7);
            for (int i = 0; i < 260; i++)
            {
                float z = gateZ + 3f + (float)rng.NextDouble() * 85f;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float x = side * (4.2f + (float)System.Math.Pow(rng.NextDouble(), 0.7) * 48f);

                if (z < gateZ + 6f && Mathf.Abs(x) < 12f) continue;
                var p = o + new Vector3(x, 0f, z);
                float h = 6f + (float)rng.NextDouble() * 7f;
                f.Add(trunk, Mat.Wood, Matrix4x4.TRS(p, Quaternion.identity, new Vector3(1f, h * 0.45f, 1f)));
                if (rng.NextDouble() < 0.78)
                {
                    float w = 1.6f + (float)rng.NextDouble() * 1.2f;
                    for (int t = 0; t < 4; t++)
                        f.Add(cone, Mat.Dark, Matrix4x4.TRS(p + Vector3.up * (h * 0.22f + t * h * 0.19f), Quaternion.Euler(0f, t * 37f, 0f), new Vector3(w * (1f - t * 0.2f), h * 0.3f, w * (1f - t * 0.2f))));
                }
                else
                {
                    for (int k = 0; k < 4; k++)
                        f.Add(trunk, Mat.Wood, Matrix4x4.TRS(p + Vector3.up * (h * 0.3f + k * h * 0.12f), Quaternion.Euler((float)rng.NextDouble() * 40f + 30f, k * 90f + (float)rng.NextDouble() * 40f, 0f), new Vector3(0.45f, h * 0.18f, 0.45f)));
                }
            }

            foreach (float s in new[] { -1f, 1f })
            {
                var post = o + new Vector3(s * 3.1f, 0f, gateZ + 2.5f);
                f.AddBox(post + Vector3.up * 1.3f, new Vector3(0.16f, 2.6f, 0.16f), Mat.Wood);
                f.AddBox(post + new Vector3(-s * 0.3f, 2.5f, 0f), new Vector3(0.6f, 0.08f, 0.08f), Mat.Wood);
                Props.WallTorch(lights, post + new Vector3(-s * 0.55f, 2.2f, 0f), Vector3.back, false, Fire);
            }
            f.AddBox(o + new Vector3(3.4f, 0.5f, gateZ + 9f), new Vector3(0.5f, 1f, 0.3f), Mat.StoneWall, Quaternion.Euler(0f, 0f, 6f));
            f.AddBox(o + new Vector3(-3.6f, 1f, gateZ + 13f), new Vector3(0.12f, 2f, 0.12f), Mat.Wood, Quaternion.Euler(0f, 0f, -8f));
            f.AddBox(o + new Vector3(-3.5f, 1.8f, gateZ + 13f), new Vector3(1.1f, 0.25f, 0.06f), Mat.Wood, Quaternion.Euler(0f, 20f, -10f));
            f.Build(root, "ForestRoad", collide: false);

            var bar = new GameObject("GateBarrier");
            bar.transform.SetParent(root, false);
            bar.transform.position = o + new Vector3(0f, GateBarrierHeight / 2f, Radius + 2.3f);
            bar.AddComponent<BoxCollider>().size = new Vector3(8f, GateBarrierHeight, 0.6f);
        }

        private static void BuildPlaza(Vector3 o, MeshKit.Batcher d, Transform lights)
        {
            var lamp = new Color(1f, 0.72f, 0.4f);

            for (float z = -22f; z <= 24f; z += 9f)
                foreach (float s in new[] { -1f, 1f })
                {
                    var foot = o + new Vector3(s * 4.6f, 0f, z);
                    d.AddBox(foot + Vector3.up * 0.1f, new Vector3(0.4f, 0.2f, 0.4f), Mat.StoneWall);
                    d.AddBox(foot + Vector3.up * 1.6f, new Vector3(0.12f, 3f, 0.12f), Mat.Steel);
                    d.AddBox(foot + new Vector3(-s * 0.3f, 3.05f, 0f), new Vector3(0.65f, 0.08f, 0.08f), Mat.Steel);
                    var lanternAt = foot + new Vector3(-s * 0.55f, 2.7f, 0f);
                    d.AddBox(lanternAt, new Vector3(0.26f, 0.36f, 0.26f), Mat.Steel);
                    var glass = MeshKit.Part(lights, "LampGlass", MeshKit.Box(new Vector3(0.2f, 0.28f, 0.2f)), Mat.Glow, lanternAt);
                    ArtLibrary.SetGlow(glass.GetComponent<Renderer>(), lamp * 1.3f);
                    glass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var l = new GameObject("LampLight").AddComponent<Light>();
                    l.transform.SetParent(lights, false);
                    l.transform.position = lanternAt;
                    l.type = LightType.Point;
                    l.color = lamp;
                    l.range = 10f;
                    l.intensity = 2.2f;
                    l.shadows = LightShadows.None;
                }

            foreach (var (x, z, r) in new[] { (-18f, -16f, 3.2f), (18f, -15f, 2.8f), (-19f, -9f, 2.5f), (19f, 1f, 3f) })
            {
                var g = MeshKit.Part(lights, "Grass", MeshKit.Cylinder(r, r, 0.03f, 14), Mat.Cloth, o + S(x, 0.015f, z));
                ArtLibrary.Tint(g.GetComponent<Renderer>(), new Color(0.13f, 0.19f, 0.08f));
            }

            foreach (float s in new[] { -1f, 1f })
            {
                var pole = o + S(s * 6.2f, 0f, -6f);
                d.AddBox(pole + Vector3.up * 3f, new Vector3(0.14f, 6f, 0.14f), Mat.Wood);
                d.AddBox(pole + new Vector3(0f, 5.8f, 0.6f), new Vector3(0.08f, 0.08f, 1.3f), Mat.Wood);
                Props.Banner(lights, pole + new Vector3(0f, 5.7f, 0.65f), Vector3.right * s, s > 0 ? new Color(0.45f, 0.08f, 0.08f) : new Color(0.12f, 0.12f, 0.3f));
            }
        }

        private static void BuildCastleLife(Vector3 o, MeshKit.Batcher d, Transform lights)
        {
            for (int i = 0; i < 8; i++)
            {
                float deg = 22.5f + i * 45f;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, 90f)) < 20f) continue;
                float a = deg * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Props.WallTorch(lights, o + dir * (Radius - 0.05f) + Vector3.up * 3.4f, -dir, false, Fire);
                Props.Banner(lights, o + dir * (Radius - 0.05f) + Vector3.up * 7.6f, -dir, i % 2 == 0 ? new Color(0.45f, 0.08f, 0.08f) : new Color(0.12f, 0.12f, 0.3f));
            }

            var well = WellSpot;
            d.Add(MeshKit.Cylinder(1f, 1.05f, 0.85f, 16), Mat.StoneWall, Matrix4x4.Translate(well));
            d.Add(MeshKit.Cylinder(0.82f, 0.82f, 0.05f, 16), Mat.Dark, Matrix4x4.Translate(well + Vector3.up * 0.8f));
            foreach (float s in new[] { -0.9f, 0.9f }) d.AddBox(well + new Vector3(s, 1.4f, 0f), new Vector3(0.12f, 1.4f, 0.12f), Mat.Wood);
            d.AddBox(well + new Vector3(0f, 2.15f, 0f), new Vector3(2f, 0.12f, 0.12f), Mat.Wood);
            d.Add(MeshKit.Lathe("wellRoof", new[] { new Vector2(1.3f, 0f), new Vector2(0f, 0.8f) }, 4), Mat.Wood, Matrix4x4.TRS(well + Vector3.up * 2.2f, Quaternion.Euler(0f, 45f, 0f), Vector3.one));
            Props.WallTorch(lights, well + new Vector3(0.95f, 1.8f, 0f), Vector3.right, false, Fire);

            foreach (var (x, z, yaw) in new[] { (5.6f, 17.4f, 10f), (6f, 18.8f, -14f), (4.7f, 21.6f, 30f) })
            {
                var bale = MeshKit.Part(lights, "HayBale", MeshKit.Box(new Vector3(0.9f, 0.5f, 0.55f)), Mat.Cloth, o + S(x, 0.25f, z), new Vector3(0f, yaw, 0f));
                ArtLibrary.Tint(bale.GetComponent<Renderer>(), new Color(0.62f, 0.5f, 0.22f));
                foreach (float bx in new[] { -0.25f, 0.25f })
                {
                    MeshKit.Part(bale.transform, "Twine", MeshKit.Box(new Vector3(0.03f, 0.52f, 0.57f)), Mat.Leather, new Vector3(bx, 0f, 0f));
                }
            }
            Props.Barrel(d, o + S(4.2f, 0f, 15.6f));
            Props.Barrel(d, o + S(4.9f, 0f, 16.2f));
            d.AddBox(o + S(-4.2f, 0.4f, 22.5f), new Vector3(0.8f, 0.5f, 2.2f), Mat.Wood);

            var keep = o + new Vector3(0f, 0f, -Radius + 3f);
            foreach (var (x, y) in new[] { (-6.2f, 4.5f), (6.2f, 4.5f), (-6.2f, 12.5f), (6.2f, 12.5f), (-2.6f, 15.2f), (2.6f, 15.2f) })
                d.AddBox(keep + new Vector3(x, y, 1.06f), new Vector3(0.7f, 1.3f, 0.1f), Mat.Flame);

            foreach (float z in new[] { -6f, 2f, 10f })
            {
                var at = o + S(0f, 4.2f, z);
                foreach (float s in new[] { -1f, 1f }) d.AddBox(o + S(s * 4.1f, 2.3f, z), new Vector3(0.14f, 4.6f, 0.14f), Mat.Wood);

                for (int k = 0; k <= 8; k++)
                {
                    float u = k / 8f;
                    float sag = Mathf.Sin(u * Mathf.PI) * 0.45f;
                    var p = o + S(-4.1f + u * 8.2f, 4.6f - sag, z);
                    if (k < 8) d.AddBox(p + new Vector3(0.51f, -Mathf.Cos(u * Mathf.PI) * 0.09f, 0f), new Vector3(1.03f * Spread, 0.025f, 0.025f), Mat.Leather, Quaternion.Euler(0f, 0f, -Mathf.Cos(u * Mathf.PI) * 10f));
                    if (k > 0 && k < 8)
                    {
                        d.AddBox(p + Vector3.down * 0.12f, new Vector3(0.012f, 0.22f, 0.012f), Mat.Steel);
                        d.AddBox(p + Vector3.down * 0.3f, new Vector3(0.12f, 0.16f, 0.12f), Mat.Flame);
                    }
                }
                Props.WallTorch(lights, at, Vector3.back, false, new Color(1f, 0.75f, 0.4f));
            }
        }

        private static void BuildRoad(Vector3 o, MeshKit.Batcher d, Transform lights)
        {
            d.AddBox(o + S(0f, 0.02f, 3f), new Vector3(5.9f, 0.04f, 38f * Spread), Mat.Rubble);
            d.AddBox(o + S(-2.2f, 0.06f, 3f), new Vector3(0.3f, 0.12f, 38f * Spread), Mat.StoneWall);
            d.AddBox(o + S(2.2f, 0.06f, 3f), new Vector3(0.3f, 0.12f, 38f * Spread), Mat.StoneWall);
            for (float z = -9f; z <= 15f; z += 8f)
            {
                Props.Brazier(lights, o + S(-3.2f, 0f, z), Fire, false);
                Props.Brazier(lights, o + S(3.2f, 0f, z), Fire, z > 10f);
            }
        }

        private enum StallKind { Plain, Merchant, Smith }

        public const float AwningWidth = 3.84f, AwningThickness = 0.12f, AwningDepth = 3.2f;

        private static void Stall(Transform parent, MeshKit.Batcher d, Vector3 front, Vector3 facing, Color a, Color b, bool counter = true, StallKind kind = StallKind.Plain)
        {
            var rot = Quaternion.LookRotation(facing);
            var right = rot * Vector3.right;
            var back = -facing;
            var timber = new Color(0.26f, 0.17f, 0.1f);
            if (counter)
            {
                d.AddBox(front + Vector3.up * 0.5f, new Vector3(3.6f, 1f, 0.8f), Mat.Wood, rot);
                for (int k = -3; k <= 3; k++)
                    d.AddBox(front + right * (k * 0.5f) + facing * 0.41f + Vector3.up * 0.5f, new Vector3(0.05f, 0.96f, 0.03f), Mat.Wood, timber, rot);
                d.AddBox(front + Vector3.up * 1.02f, new Vector3(3.8f, 0.06f, 0.95f), Mat.Wood, rot);
                d.AddBox(front + Vector3.up * 1.06f, new Vector3(3.2f, 0.02f, 0.5f), Mat.Cloth, b * 0.9f, rot);
                d.AddBox(front + facing * 0.47f + Vector3.up * 0.86f, new Vector3(3.2f, 0.36f, 0.02f), Mat.Cloth, a * 0.9f, rot);
            }
            foreach (float sx in new[] { -1.8f, 1.8f })
                foreach (float sz in new[] { 0f, 2.4f })
                    d.AddBox(front + right * sx + back * sz + Vector3.up * 1.4f, new Vector3(0.16f, 2.8f, 0.16f), Mat.Wood);

            foreach (float sz in new[] { 0f, 2.4f })
                d.AddBox(front + back * sz + Vector3.up * 2.62f, new Vector3(3.8f, 0.14f, 0.14f), Mat.Wood, timber, rot);
            foreach (float sx in new[] { -1f, 1f })
                d.AddBox(front + right * (sx * 1.55f) + Vector3.up * 2.4f, new Vector3(0.5f, 0.08f, 0.08f), Mat.Wood, timber, rot * Quaternion.Euler(0f, 0f, sx * 40f));

            var tilt = rot * Quaternion.Euler(-14f, 0f, 0f);
            for (int i = 0; i < 6; i++)
            {
                var stripe = MeshKit.Part(parent, "Awning" + i, MeshKit.Box(new Vector3(0.64f, 0.05f, 3.2f)), Mat.Cloth,
                    front + right * (-1.6f + i * 0.64f) + back * 1.1f + Vector3.up * 2.95f, tilt.eulerAngles);
                ArtLibrary.Tint(stripe.GetComponent<Renderer>(), i % 2 == 0 ? a : b);
            }
            var awning = new GameObject("AwningSolid");
            awning.transform.SetParent(parent, false);
            awning.transform.SetPositionAndRotation(front + back * 1.1f + Vector3.up * 2.95f, tilt);
            awning.AddComponent<BoxCollider>().size = new Vector3(AwningWidth, AwningThickness, AwningDepth);

            var edge = front + back * 1.1f + Vector3.up * 2.95f + tilt * new Vector3(0f, -0.03f, 1.6f);
            for (int i = 0; i < 12; i++)
            {
                float x = -1.65f + i * 0.3f;
                d.AddBox(edge + right * x + Vector3.down * 0.13f, new Vector3(0.27f, 0.22f, 0.025f), Mat.Cloth, (i % 2 == 0 ? b : a) * 0.95f, rot);
                d.AddBox(edge + right * x + Vector3.down * 0.27f, new Vector3(0.14f, 0.07f, 0.025f), Mat.Cloth, (i % 2 == 0 ? b : a) * 0.95f, rot);
            }

            var lampAt = front + back * 0.15f + Vector3.up * 2.12f;
            d.AddBox(lampAt + Vector3.up * 0.3f, new Vector3(0.025f, 0.32f, 0.025f), Mat.Steel);
            d.AddBox(lampAt + Vector3.up * 0.13f, new Vector3(0.2f, 0.04f, 0.2f), Mat.Steel);
            d.AddBox(lampAt + Vector3.down * 0.13f, new Vector3(0.18f, 0.035f, 0.18f), Mat.Steel);
            var pane = MeshKit.Part(parent, "StallLantern", MeshKit.Box(new Vector3(0.13f, 0.21f, 0.13f)), Mat.Glow, lampAt);
            pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtLibrary.SetGlow(pane.GetComponent<Renderer>(), new Color(1f, 0.6f, 0.22f) * 0.75f);
            var lamp = new GameObject("StallLamp").AddComponent<Light>();
            lamp.transform.SetParent(parent, false);
            lamp.transform.position = lampAt + Vector3.down * 0.1f;
            lamp.type = LightType.Point;
            lamp.color = Fire;
            lamp.range = 7.5f;
            lamp.intensity = 2.6f;

            Props.Crate(d, front + right * 2.25f + facing * 0.15f, 0.55f, 12f);
            Props.Crate(d, front + right * 2.25f + facing * 0.15f + Vector3.up * 0.55f, 0.42f, -20f);
            d.Add(MeshKit.Ball(0.5f, 10, 8), Mat.Cloth, Matrix4x4.TRS(front - right * 2.2f + facing * 0.1f + Vector3.up * 0.3f, rot, new Vector3(0.42f, 0.6f, 0.38f)));
            d.Add(MeshKit.Ball(0.5f, 10, 8), Mat.Cloth, Matrix4x4.TRS(front - right * 2.45f + back * 0.35f + Vector3.up * 0.25f, rot * Quaternion.Euler(0f, 30f, 8f), new Vector3(0.38f, 0.5f, 0.36f)));

            if (kind == StallKind.Merchant) MerchantShelves(parent, d, front, rot, right, back, timber);
            else if (kind == StallKind.Smith) SmithToolWall(parent, d, front, rot, right, back, timber);
        }

        private static void MerchantShelves(Transform parent, MeshKit.Batcher d, Vector3 front, Quaternion rot, Vector3 right, Vector3 back, Color timber)
        {
            var wall = front + back * 2.32f;
            d.AddBox(wall + back * 0.12f + Vector3.up * 1.25f, new Vector3(3.45f, 2.3f, 0.05f), Mat.Wood, new Color(0.34f, 0.23f, 0.15f), rot);
            foreach (float sx in new[] { -1.62f, 1.62f })
                d.AddBox(wall + right * sx + Vector3.up * 1.1f, new Vector3(0.07f, 2.2f, 0.32f), Mat.Wood, timber, rot);
            var shelves = new[] { 0.62f, 1.12f, 1.62f };
            foreach (float y in shelves) d.AddBox(wall + Vector3.up * y, new Vector3(3.25f, 0.045f, 0.32f), Mat.Wood, timber, rot);

            var bottles = MeshKit.Pivot(parent, "MerchantBottles", Vector3.zero);
            var colours = new[] { new Color(0.95f, 0.15f, 0.15f), new Color(0.3f, 0.5f, 1f), new Color(0.35f, 0.9f, 0.4f), new Color(1f, 0.7f, 0.25f), new Color(0.65f, 0.4f, 1f) };
            var flask = MeshKit.Lathe("flask", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.08f, 0.02f), new Vector2(0.11f, 0.08f), new Vector2(0.1f, 0.15f),
                new Vector2(0.04f, 0.2f), new Vector2(0.035f, 0.28f), new Vector2(0f, 0.28f),
            }, 10);
            var rng = new System.Random(7);
            for (int sh = 0; sh < shelves.Length; sh++)
                for (int k = 0; k < 9; k++)
                {
                    if (rng.NextDouble() < 0.18) continue;
                    float x = -1.4f + k * 0.35f + (float)(rng.NextDouble() - 0.5) * 0.08f;
                    var at = wall + right * x + Vector3.up * (shelves[sh] + 0.025f);
                    var c = colours[(sh * 3 + k * 2 + rng.Next(2)) % colours.Length];
                    bool jar = rng.NextDouble() < 0.25;
                    var part = MeshKit.Part(bottles, "Bottle", jar ? MeshKit.Cylinder(0.075f, 0.075f, 0.14f, 8) : flask, Mat.Glow, at, default, jar ? Vector3.one : Vector3.one * 0.75f);
                    part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    ArtLibrary.SetGlow(part.GetComponent<Renderer>(), c * 0.55f);
                    if (jar) d.AddBox(at + Vector3.up * 0.155f, new Vector3(0.1f, 0.03f, 0.1f), Mat.Wood, timber);
                }
            MeshKit.MergeParts(bottles);

            foreach (float x in new[] { -1.35f, -1.05f, -0.75f, 0.75f, 1.05f, 1.35f })
            {
                var top = front + back * 0.1f + right * x + Vector3.up * 2.55f;
                d.AddBox(top + Vector3.down * 0.12f, new Vector3(0.012f, 0.24f, 0.012f), Mat.Cloth, new Color(0.5f, 0.42f, 0.3f));
                bool garlic = Mathf.Abs(x) > 1.2f;
                d.Add(MeshKit.Ball(0.5f, 6, 5), Mat.Cloth, Matrix4x4.TRS(top + Vector3.down * 0.36f, rot, garlic ? new Vector3(0.13f, 0.28f, 0.13f) : new Vector3(0.16f, 0.3f, 0.12f)));
            }
        }

        private static void SmithToolWall(Transform parent, MeshKit.Batcher d, Vector3 front, Quaternion rot, Vector3 right, Vector3 back, Color timber)
        {
            var wall = front + back * 2.36f - right * 0.95f;
            var iron = new Color(0.32f, 0.32f, 0.34f);
            d.AddBox(wall + back * 0.06f + Vector3.up * 1.55f, new Vector3(1.6f, 1.3f, 0.05f), Mat.Wood, new Color(0.3f, 0.2f, 0.13f), rot);
            d.AddBox(wall + back * 0.04f + Vector3.up * 0.9f, new Vector3(1.7f, 0.06f, 0.08f), Mat.Wood, timber, rot);
            for (int k = 0; k < 4; k++)
            {
                float x = -0.6f + k * 0.4f;
                var hook = wall + right * x + Vector3.up * 2.0f;
                if (k % 2 == 0)
                {
                    d.AddBox(hook + Vector3.down * 0.2f, new Vector3(0.035f, 0.38f, 0.035f), Mat.Wood, rot);
                    d.AddBox(hook + Vector3.down * 0.42f, new Vector3(0.16f, 0.07f, 0.08f), Mat.Steel, iron, rot);
                }
                else
                {
                    foreach (float j in new[] { -0.025f, 0.025f })
                        d.AddBox(hook + right * j + Vector3.down * 0.25f, new Vector3(0.02f, 0.5f, 0.02f), Mat.Steel, iron, rot * Quaternion.Euler(0f, 0f, j * 120f));
                }
            }

            for (int k = 0; k < 3; k++)
                d.Add(MeshKit.Cylinder(0.07f, 0.07f, 0.02f, 10), Mat.Steel, Matrix4x4.TRS(wall + right * (-0.45f + k * 0.45f) + Vector3.up * 1.3f, rot * Quaternion.Euler(90f, 0f, 0f), Vector3.one));

            d.AddBox(wall + Vector3.up * 0.42f, new Vector3(1.4f, 0.06f, 0.45f), Mat.Wood, timber, rot);
            foreach (float sx in new[] { -0.6f, 0.6f }) d.AddBox(wall + right * sx + Vector3.up * 0.2f, new Vector3(0.07f, 0.4f, 0.4f), Mat.Wood, timber, rot);
            for (int k = 0; k < 5; k++)
                d.AddBox(wall + right * (-0.4f + (k % 3) * 0.13f) + Vector3.up * (0.48f + (k / 3) * 0.05f), new Vector3(0.1f, 0.05f, 0.32f), Mat.Steel, iron * 1.1f, rot);

            var bracket = wall + right * 0.65f + Vector3.up * 1.95f + back * -0.12f;
            d.AddBox(bracket + Vector3.up * 0.12f, new Vector3(0.04f, 0.04f, 0.25f), Mat.Steel, rot);
            var wallLamp = MeshKit.Part(parent, "ToolWallLamp", MeshKit.Box(new Vector3(0.09f, 0.14f, 0.09f)), Mat.Glow, bracket);
            wallLamp.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtLibrary.SetGlow(wallLamp.GetComponent<Renderer>(), new Color(1f, 0.6f, 0.22f) * 0.6f);
            var wl = new GameObject("ToolWallLight").AddComponent<Light>();
            wl.transform.SetParent(parent, false);
            wl.transform.position = bracket - back * 0.5f;
            wl.type = LightType.Point;
            wl.color = Fire;
            wl.range = 3.2f;
            wl.intensity = 1.2f;
            var wheel = wall + right * 0.35f + Vector3.up * 0.72f;
            d.Add(MeshKit.Cylinder(0.24f, 0.24f, 0.08f, 14), Mat.StoneWall, Matrix4x4.TRS(wheel, rot * Quaternion.Euler(0f, 0f, 90f), Vector3.one));
            d.AddBox(wheel, new Vector3(0.3f, 0.03f, 0.03f), Mat.Steel, rot);
        }

        private static Vector3 HollowStack(MeshKit.Batcher b, Vector3 foot, Vector3 size)
        {
            const float wall = 0.16f, lip = 0.07f;
            float hx = size.x / 2f, hz = size.z / 2f, mid = foot.y + size.y / 2f, top = foot.y + size.y;
            b.AddBox(new Vector3(foot.x, mid, foot.z - hz + wall / 2f), new Vector3(size.x, size.y, wall), Mat.StoneWall);
            b.AddBox(new Vector3(foot.x, mid, foot.z + hz - wall / 2f), new Vector3(size.x, size.y, wall), Mat.StoneWall);
            b.AddBox(new Vector3(foot.x - hx + wall / 2f, mid, foot.z), new Vector3(wall, size.y, size.z - wall * 2f), Mat.StoneWall);
            b.AddBox(new Vector3(foot.x + hx - wall / 2f, mid, foot.z), new Vector3(wall, size.y, size.z - wall * 2f), Mat.StoneWall);
            var soot = new Color(0.03f, 0.025f, 0.02f);
            float ix = hx - wall - 0.01f, iz = hz - wall - 0.01f;
            b.AddBox(new Vector3(foot.x, top - 0.7f, foot.z), new Vector3(ix * 2f, 0.06f, iz * 2f), Mat.Dark, soot);
            b.AddBox(new Vector3(foot.x, top - 0.35f, foot.z - iz), new Vector3(ix * 2f, 0.7f, 0.02f), Mat.Dark, soot);
            b.AddBox(new Vector3(foot.x, top - 0.35f, foot.z + iz), new Vector3(ix * 2f, 0.7f, 0.02f), Mat.Dark, soot);
            b.AddBox(new Vector3(foot.x - ix, top - 0.35f, foot.z), new Vector3(0.02f, 0.7f, iz * 2f), Mat.Dark, soot);
            b.AddBox(new Vector3(foot.x + ix, top - 0.35f, foot.z), new Vector3(0.02f, 0.7f, iz * 2f), Mat.Dark, soot);
            b.AddBox(new Vector3(foot.x, top + lip / 2f, foot.z - hz - lip / 2f + wall), new Vector3(size.x + lip * 2f, lip, wall + lip), Mat.StoneWall);
            b.AddBox(new Vector3(foot.x, top + lip / 2f, foot.z + hz + lip / 2f - wall), new Vector3(size.x + lip * 2f, lip, wall + lip), Mat.StoneWall);
            b.AddBox(new Vector3(foot.x - hx - lip / 2f + wall, top + lip / 2f, foot.z), new Vector3(wall + lip, lip, size.z - wall * 2f), Mat.StoneWall);
            b.AddBox(new Vector3(foot.x + hx + lip / 2f - wall, top + lip / 2f, foot.z), new Vector3(wall + lip, lip, size.z - wall * 2f), Mat.StoneWall);
            return new Vector3(foot.x, top - 0.2f, foot.z);
        }

        private static void BuildTallyStall(MeshKit.Batcher d, Transform lights)
        {
            var front = TallyStallSpot;
            var facing = TallyStallFacing;
            var rot = Quaternion.LookRotation(facing);
            var right = rot * Vector3.right;
            var back = -facing;
            var timber = new Color(0.24f, 0.16f, 0.1f);
            var green = new Color(0.16f, 0.3f, 0.2f);
            var crimson = new Color(0.45f, 0.07f, 0.08f);

            d.AddBox(front + back * 0.35f + Vector3.up * 0.5f, new Vector3(2.2f, 1f, 0.7f), Mat.Wood, rot);
            d.AddBox(front + back * 0.35f + Vector3.up * 1.02f, new Vector3(2.35f, 0.06f, 0.82f), Mat.Wood, timber, rot);
            d.AddBox(front + back * 0.35f + Vector3.up * 1.06f, new Vector3(2f, 0.02f, 0.45f), Mat.Cloth, crimson, rot);
            d.AddBox(front + facing * 0.01f + Vector3.up * 0.8f, new Vector3(2f, 0.36f, 0.02f), Mat.Cloth, green, rot);
            for (int k = -2; k <= 2; k++)
                d.AddBox(front + right * (k * 0.42f) + facing * 0.025f + Vector3.up * 0.66f, new Vector3(0.05f, 0.05f, 0.02f), Mat.Gold, rot);

            foreach (float sx in new[] { -1.12f, 1.12f })
                foreach (float sz in new[] { 0f, 1.6f })
                    d.AddBox(front + right * sx + back * sz + Vector3.up * 1.25f, new Vector3(0.12f, 2.5f, 0.12f), Mat.Wood, timber);
            foreach (float sz in new[] { 0f, 1.6f })
                d.AddBox(front + back * sz + Vector3.up * 2.45f, new Vector3(2.4f, 0.1f, 0.1f), Mat.Wood, timber, rot);

            var board = front + back * 1.62f;
            d.AddBox(board + Vector3.up * 1.35f, new Vector3(2.2f, 1.5f, 0.05f), Mat.Wood, new Color(0.3f, 0.2f, 0.13f), rot);
            var chalk = new Color(0.82f, 0.82f, 0.76f);
            for (int g = 0; g < 4; g++)
            {
                var at = board + facing * 0.03f + right * (-0.75f + g * 0.5f) + Vector3.up * (1.75f - (g % 2) * 0.35f);
                for (int m = 0; m < 4; m++) d.AddBox(at + right * (-0.12f + m * 0.08f), new Vector3(0.018f, 0.24f, 0.01f), Mat.Bone, chalk, rot);
                d.AddBox(at, new Vector3(0.34f, 0.022f, 0.01f), Mat.Bone, chalk, rot * Quaternion.Euler(0f, 0f, 30f));
            }

            var tilt = rot * Quaternion.Euler(-16f, 0f, 0f);
            for (int i = 0; i < 4; i++)
            {
                var stripe = MeshKit.Part(lights, "TallyAwning" + i, MeshKit.Box(new Vector3(0.6f, 0.05f, 2.1f)), Mat.Cloth,
                    front + right * (-0.9f + i * 0.6f) + back * 0.75f + Vector3.up * 2.72f, tilt.eulerAngles);
                ArtLibrary.Tint(stripe.GetComponent<Renderer>(), i % 2 == 0 ? green : crimson);
            }
            var awning = new GameObject("TallyAwningSolid");
            awning.transform.SetParent(lights, false);
            awning.transform.SetPositionAndRotation(front + back * 0.75f + Vector3.up * 2.72f, tilt);
            awning.AddComponent<BoxCollider>().size = new Vector3(2.4f, 0.1f, 2.1f);
            var edge = front + back * 0.75f + Vector3.up * 2.72f + tilt * new Vector3(0f, -0.03f, 1.05f);
            for (int i = 0; i < 8; i++)
                d.AddBox(edge + right * (-1.05f + i * 0.3f) + Vector3.down * 0.12f, new Vector3(0.27f, 0.2f, 0.025f), Mat.Cloth, (i % 2 == 0 ? crimson : green) * 0.95f, rot);

            SignArt.Post(lights, d, front + right * 1.6f + facing * 0.3f, right, facing, "Tally Goods", SignArt.Icon.Scroll);
        }

        private static void BuildStalls(Vector3 o, MeshKit.Batcher d, Transform lights)
        {
            Stall(lights, d, MerchantSpot + Vector3.right * 1.45f, Vector3.right, new Color(0.55f, 0.12f, 0.12f), new Color(0.85f, 0.75f, 0.5f), counter: false, kind: StallKind.Merchant);
            Props.Merchant(lights, MerchantSpot, MerchantSpot + Vector3.right * 3f, d);

            Stall(lights, d, AnvilSpot + S(0.8f, 0f, 0f), Vector3.right, new Color(0.2f, 0.2f, 0.24f), new Color(0.6f, 0.35f, 0.15f), counter: false, kind: StallKind.Smith);
            var forge = AnvilSpot + S(-2.6f, 0f, -1.6f);
            d.AddBox(forge + Vector3.up * 0.7f, new Vector3(1.8f, 1.4f, 1.4f), Mat.StoneWall);
            d.AddBox(forge + Vector3.up * 1.42f, new Vector3(1.4f, 0.05f, 1f), Mat.Flame);
            ForgeChimney = HollowStack(d, forge + new Vector3(0f, 1.4f, -0.3f), new Vector3(0.8f, 4f, 0.8f));
            var forgeLight = new GameObject("ForgeGlow").AddComponent<Light>();
            forgeLight.transform.SetParent(lights, false);
            forgeLight.transform.position = forge + Vector3.up * 2f;
            forgeLight.type = LightType.Point;
            forgeLight.color = new Color(1f, 0.45f, 0.15f);
            forgeLight.range = 7f;
            forgeLight.intensity = 3f;

            d.AddBox(forge + new Vector3(0f, 2.15f, -0.1f), new Vector3(1.7f, 0.35f, 1.25f), Mat.StoneWall);
            d.AddBox(forge + new Vector3(0f, 2.48f, -0.2f), new Vector3(1.2f, 0.32f, 1.0f), Mat.StoneWall);
            d.AddBox(forge + new Vector3(0f, 1.0f, 0.69f), new Vector3(1.0f, 0.5f, 0.04f), Mat.Dark);
            var coals = MeshKit.Part(lights, "ForgeCoals", MeshKit.Ball(0.5f, 10, 6), Mat.Glow, forge + Vector3.up * 1.43f, default, new Vector3(1.0f, 0.18f, 0.7f));
            coals.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtLibrary.SetGlow(coals.GetComponent<Renderer>(), new Color(1f, 0.35f, 0.08f) * 1.1f);
            var bellows = forge + new Vector3(1.15f, 0.95f, 0f);
            d.Add(MeshKit.Ball(0.5f, 10, 6), Mat.Leather, Matrix4x4.TRS(bellows, Quaternion.Euler(0f, 0f, 20f), new Vector3(0.22f, 0.5f, 0.6f)));
            d.AddBox(bellows + new Vector3(0f, -0.26f, 0f), new Vector3(0.3f, 0.04f, 0.62f), Mat.Wood, Quaternion.Euler(0f, 0f, 20f));
            d.AddBox(bellows + new Vector3(-0.32f, 0.22f, 0f), new Vector3(0.4f, 0.06f, 0.06f), Mat.Steel, Quaternion.Euler(0f, 0f, 35f));
            var trough = forge + new Vector3(0.2f, 0f, 1.35f);
            d.AddBox(trough + Vector3.up * 0.3f, new Vector3(1.2f, 0.6f, 0.55f), Mat.StoneWall);
            d.AddBox(trough + Vector3.up * 0.58f, new Vector3(1.02f, 0.03f, 0.4f), Mat.Dark, new Color(0.08f, 0.1f, 0.12f));
            for (int k = 0; k < 2; k++) d.AddBox(trough + new Vector3(-0.3f + k * 0.18f, 0.63f, 0.18f), new Vector3(0.05f, 0.04f, 0.5f), Mat.Steel, Quaternion.Euler(0f, 70f + k * 12f, 0f));

            var gs = CampStations.GrindstoneSpot;
            var gWood = new Color(0.3f, 0.2f, 0.12f);
            foreach (float sx in new[] { -0.2f, 0.2f })
            {
                d.AddBox(gs + new Vector3(sx, 0.39f, 0.22f), new Vector3(0.07f, 0.82f, 0.07f), Mat.Wood, gWood, Quaternion.Euler(-15f, 0f, 0f));
                d.AddBox(gs + new Vector3(sx, 0.39f, -0.22f), new Vector3(0.07f, 0.82f, 0.07f), Mat.Wood, gWood, Quaternion.Euler(15f, 0f, 0f));
                d.AddBox(gs + new Vector3(sx, 0.78f, 0f), new Vector3(0.07f, 0.07f, 0.24f), Mat.Wood, gWood);
                d.AddBox(gs + new Vector3(sx, 0.2f, 0f), new Vector3(0.05f, 0.05f, 0.62f), Mat.Wood, gWood);
            }
            d.AddBox(gs + new Vector3(0f, 0.3f, 0f), new Vector3(0.3f, 0.14f, 0.5f), Mat.Wood);
            d.AddBox(gs + new Vector3(0f, 0.375f, 0f), new Vector3(0.24f, 0.01f, 0.44f), Mat.Dark, new Color(0.08f, 0.1f, 0.12f));
            d.AddBox(gs + new Vector3(0f, 0.78f, 0f), new Vector3(0.56f, 0.04f, 0.04f), Mat.Steel);
            d.AddBox(gs + new Vector3(0.29f, 0.7f, 0f), new Vector3(0.03f, 0.18f, 0.03f), Mat.Steel);
            d.AddBox(gs + new Vector3(0.36f, 0.62f, 0f), new Vector3(0.13f, 0.035f, 0.035f), Mat.Wood);
            d.AddBox(gs + new Vector3(0.05f, 0.05f, -0.42f), new Vector3(0.42f, 0.04f, 0.13f), Mat.Wood, gWood);
            var wheelPivot = MeshKit.Pivot(lights, "GrindWheel", gs + new Vector3(0f, 0.78f, 0f), new Vector3(0f, 0f, 90f));
            MeshKit.Part(wheelPivot, "Stone", MeshKit.Cylinder(0.32f, 0.32f, 0.1f, 16), Mat.StoneWall, Vector3.zero);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2f;
                var notch = MeshKit.Part(wheelPivot, "Notch" + k, MeshKit.Box(new Vector3(0.07f, 0.12f, 0.05f)), Mat.Wood, new Vector3(Mathf.Cos(a) * 0.27f, 0f, Mathf.Sin(a) * 0.27f), new Vector3(0f, -a * Mathf.Rad2Deg, 0f));
                ArtLibrary.Tint(notch.GetComponent<Renderer>(), new Color(0.2f, 0.14f, 0.09f));
            }
            var smithy = new GameObject("SmithyFx").AddComponent<SmithyFx>();
            smithy.transform.SetParent(lights, false);
            smithy.Init(wheelPivot, forgeLight, coals.GetComponent<Renderer>(), new Color(1f, 0.35f, 0.08f) * 1.1f);
            Props.Barrel(d, AnvilSpot + S(-1.2f, 0f, 1.8f));
            Props.WeaponRack(d, AnvilSpot + S(-3f, 0f, 1.6f), Quaternion.Euler(0f, 90f, 0f));

            var bs = BountySpot;
            foreach (float z in new[] { -1.5f, 1.5f })
                d.AddBox(bs + new Vector3(-0.1f, 1.3f, z), new Vector3(0.2f, 2.6f, 0.2f), Mat.Wood);
            d.AddBox(bs + new Vector3(-0.12f, 1.55f, 0f), new Vector3(0.1f, 1.3f, 3f), Mat.Wood);
            d.AddBox(bs + new Vector3(-0.1f, 2.7f, 0f), new Vector3(0.9f, 0.08f, 3.4f), Mat.Wood, Quaternion.Euler(0f, 0f, -12f));
            var sign = MeshKit.Part(lights, "BountySign", MeshKit.Box(new Vector3(0.06f, 0.3f, 1.4f)), Mat.Wood, bs + new Vector3(0.0f, 2.42f, 0f));
            ArtLibrary.Tint(sign.GetComponent<Renderer>(), new Color(0.55f, 0.18f, 0.12f));
            var bl = new GameObject("BountyLamp").AddComponent<Light>();
            bl.transform.SetParent(lights, false);
            bl.transform.position = bs + new Vector3(1.2f, 2.4f, 0f);
            bl.type = LightType.Point;
            bl.color = Fire;
            bl.range = 5f;
            bl.intensity = 1.5f;

            var rs = RecordsSpot;
            d.AddBox(rs + new Vector3(0f, 0.2f, 0f), new Vector3(0.7f, 0.4f, 1.5f), Mat.StoneWall);
            d.AddBox(rs + new Vector3(0f, 1.2f, 0f), new Vector3(0.22f, 1.7f, 1.2f), Mat.Marble, new Color(0.5f, 0.48f, 0.46f), Quaternion.identity);
            d.AddBox(rs + new Vector3(0f, 2.1f, 0f), new Vector3(0.3f, 0.12f, 1.32f), Mat.StoneWall);
            for (int ln = 0; ln < 5; ln++)
                d.AddBox(rs + new Vector3(0.115f, 1.75f - ln * 0.2f, 0f), new Vector3(0.01f, 0.05f, 0.8f - (ln % 2) * 0.2f), Mat.Gold);
            foreach (float z in new[] { -0.85f, 0.85f })
                Props.AddFlame(lights, rs + new Vector3(0.1f, 0.48f, z), 0.25f, Fire, 0f, 1f, false, light: false);

            Stall(lights, d, TailorSpot + TailorFacing * 2.4f, TailorFacing, new Color(0.3f, 0.08f, 0.32f), new Color(0.8f, 0.72f, 0.55f));
            BuildTailorShop(d, lights);
            d.AddBox(MannequinSpot + new Vector3(0f, 0.05f, 0f), new Vector3(0.9f, 0.1f, 0.9f), Mat.Wood);

            var g = GongSpot;
            foreach (float z in new[] { -1.5f, 1.5f })
                d.AddBox(g + new Vector3(0.3f, 1.8f, z), new Vector3(0.25f, 3.6f, 0.25f), Mat.Wood);
            d.AddBox(g + new Vector3(0.3f, 3.65f, 0f), new Vector3(0.3f, 0.3f, 3.6f), Mat.Wood);
            d.AddBox(g + new Vector3(-1.4f, 0.05f, 0f), new Vector3(1.6f, 0.1f, 2.4f), Mat.Rubble);

            d.AddBox(g + new Vector3(0.3f, 1.9f, 2.95f), new Vector3(0.14f, 3.8f, 0.14f), Mat.Wood);
            Props.Banner(lights, g + new Vector3(0.42f, 3.4f, 2.95f), Vector3.left, new Color(0.7f, 0.5f, 0.1f));
        }

        private static void LampPost(MeshKit.Batcher d, Transform lights, Vector3 foot, Vector3 arm, float range = 9f, float intensity = 2.6f)
        {
            arm.y = 0f; arm.Normalize();
            var lamp = new Color(1f, 0.72f, 0.4f);
            var rot = Quaternion.LookRotation(arm);
            d.AddBox(foot + Vector3.up * 0.1f, new Vector3(0.4f, 0.2f, 0.4f), Mat.StoneWall);
            d.AddBox(foot + Vector3.up * 1.55f, new Vector3(0.11f, 2.9f, 0.11f), Mat.Steel);
            d.AddBox(foot + arm * 0.3f + Vector3.up * 2.95f, new Vector3(0.07f, 0.07f, 0.66f), Mat.Steel, rot);
            var at = foot + arm * 0.55f + Vector3.up * 2.62f;
            d.AddBox(at + Vector3.up * 0.25f, new Vector3(0.03f, 0.18f, 0.03f), Mat.Steel);
            d.AddBox(at, new Vector3(0.26f, 0.34f, 0.26f), Mat.Steel);
            d.AddBox(at + Vector3.up * 0.2f, new Vector3(0.32f, 0.05f, 0.32f), Mat.Steel);
            var glass = MeshKit.Part(lights, "LampGlass", MeshKit.Box(new Vector3(0.2f, 0.27f, 0.2f)), Mat.Glow, at);
            ArtLibrary.SetGlow(glass.GetComponent<Renderer>(), lamp * 1.3f);
            glass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l = new GameObject("StationLamp").AddComponent<Light>();
            l.transform.SetParent(lights, false);
            l.transform.position = at;
            l.type = LightType.Point;
            l.color = lamp;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        private static void BuildSigns(MeshKit.Batcher d, Transform lights)
        {
            SignArt.Hang(lights, d, MerchantSpot + Vector3.right * 1.65f + Vector3.up * 2.75f, Vector3.right, "Merchant", SignArt.Icon.Potion);
            SignArt.Hang(lights, d, AnvilSpot + S(0.8f, 0f, 0f) + Vector3.right * 0.2f + Vector3.up * 2.75f, Vector3.right, "Smith", SignArt.Icon.Anvil);
            SignArt.Hang(lights, d, TailorSpot + TailorFacing * 2.6f + Vector3.up * 2.75f, TailorFacing, "Tailor", SignArt.Icon.Needle);
            SignArt.Post(lights, d, YardSpot + new Vector3(2.0f, 0f, 1.8f), Vector3.back, Vector3.right, "Drills", SignArt.Icon.Sword);
            var runeFront = new Vector3(-1f, 0f, -0.25f).normalized;
            var runeSide = Vector3.Cross(Vector3.up, runeFront);
            SignArt.Post(lights, d, RunewrightSpot + runeFront * 2.8f + runeSide * 1.7f, -runeSide, runeFront, "Runes", SignArt.Icon.Rune);
            SignArt.Post(lights, d, ShrineSpot + new Vector3(-2.4f, 0f, -2.5f), Vector3.forward, Vector3.left, "Shrine", SignArt.Icon.Candle);
            SignArt.Flat(lights, d, TavernCenter + new Vector3(TavernHalfX + 0.24f, 2.86f, 0f), Vector3.right, "Tavern", SignArt.Icon.Mug, 1.3f);
            SignArt.Hang(lights, d, TentMouth + new Vector3(-0.25f, TentWall + 0.06f, 0f), Vector3.left, "Games", SignArt.Icon.Dice);
            SignArt.Flat(lights, d, BountySpot + new Vector3(0.07f, 2.42f, 0f), BountyFacing, "Quests", SignArt.Icon.Scroll, 1.3f);
            SignArt.Flat(lights, d, GongSpot + new Vector3(0.3f, 4.02f, 0f), GongFacing, "Might", SignArt.Icon.Bell, 1.2f);
            SignArt.Flat(lights, d, Origin + S(10f, 0f, 11f) + new Vector3(-0.07f, 2.2f, -3.4f), Vector3.left, "Archery", SignArt.Icon.Target, 0.95f);
        }

        private static void BuildStationLamps(MeshKit.Batcher d, Transform lights)
        {
            foreach (float z in new[] { -1.65f, 1.65f })
                Props.WallTorch(lights, TavernCenter + new Vector3(TavernHalfX + 0.22f, 2.3f, z), Vector3.right, false, Fire);
            LampPost(d, lights, TailorSpot + new Vector3(1.6f, 0f, -2.6f), Vector3.up + Vector3.forward);
            LampPost(d, lights, YardSpot + new Vector3(2.2f, 0f, -1.5f), Vector3.left);
            LampPost(d, lights, GongSpot + new Vector3(-1.8f, 0f, 2.6f), Vector3.back);
            LampPost(d, lights, OmenSpot + new Vector3(1.6f, 0f, -1.4f), Vector3.left);
            LampPost(d, lights, RecordsSpot + new Vector3(-2.6f, 0f, -1.6f), Vector3.right, 8f, 1.6f);
            LampPost(d, lights, MannequinSpot + new Vector3(1.1f, 0f, -1.3f), Vector3.left, 9f, 3.4f);

            LampPost(d, lights, Origin + S(10f, 0f, 11f) + new Vector3(-0.7f, 0f, 4.4f), Vector3.right, 11f, 2.8f);
            LampPost(d, lights, Origin + S(17.5f, 0f, 6.2f), Vector3.forward, 10f, 2.6f);
            LampPost(d, lights, Origin + S(17.5f, 0f, 16f), Vector3.back, 10f, 2.6f);
            var wireA = Origin + S(17.5f, 0f, 6.2f) + Vector3.up * 3.0f; var wireB = Origin + S(17.5f, 0f, 16f) + Vector3.up * 3.0f;
            d.AddBox((wireA + wireB) / 2f, new Vector3(0.025f, 0.025f, Vector3.Distance(wireA, wireB)), Mat.Steel);
            for (int i = 1; i <= 3; i++)
            {
                var at = Vector3.Lerp(wireA, wireB, i / 4f) + Vector3.down * 0.35f;
                d.AddBox(at + Vector3.up * 0.18f, new Vector3(0.02f, 0.2f, 0.02f), Mat.Steel);
                d.AddBox(at, new Vector3(0.22f, 0.3f, 0.22f), Mat.Steel);
                var glass = MeshKit.Part(lights, "RangeLantern", MeshKit.Box(new Vector3(0.17f, 0.23f, 0.17f)), Mat.Glow, at);
                ArtLibrary.SetGlow(glass.GetComponent<Renderer>(), new Color(1f, 0.72f, 0.4f) * 1.3f);
                glass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var l = new GameObject("RangeLight").AddComponent<Light>();
                l.transform.SetParent(lights, false);
                l.transform.position = at;
                l.type = LightType.Point;
                l.color = new Color(1f, 0.72f, 0.4f);
                l.range = 10f;
                l.intensity = 3.4f;
                l.shadows = LightShadows.None;
            }
        }

        private static void BuildTent(Transform lights, MeshKit.Batcher d)
        {
            var c = TentCenter;
            var red = new Color(0.55f, 0.1f, 0.12f);
            var gold = new Color(0.8f, 0.62f, 0.25f);
            const int Panels = 18;
            const float Span = 270f, Roof = 3.4f;
            float step = Span / (Panels - 1);
            float panelWidth = 2f * TentRadius * Mathf.Tan(step * 0.5f * Mathf.Deg2Rad) + 0.08f;

            for (int i = 0; i < Panels; i++)
            {
                float a = (225f + i * step) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var panel = MeshKit.Part(lights, "TentWall" + i, MeshKit.Box(new Vector3(panelWidth, TentWall, 0.06f)), Mat.Cloth,
                    c + dir * TentRadius + Vector3.up * (TentWall / 2f), Quaternion.LookRotation(dir).eulerAngles);
                ArtLibrary.Tint(panel.GetComponent<Renderer>(), i % 2 == 0 ? red : gold);
                if (i % 3 == 0) d.AddBox(c + dir * (TentRadius - 0.08f) + Vector3.up * (TentWall / 2f), new Vector3(0.1f, TentWall, 0.1f), Mat.Wood);
            }
            foreach (float side in new[] { -1f, 1f })
                d.AddBox(TentMouth + new Vector3(0.05f, TentWall / 2f + 0.15f, side * 2.2f), new Vector3(0.14f, TentWall + 0.3f, 0.14f), Mat.Wood);
            d.AddBox(TentMouth + new Vector3(0.05f, TentWall + 0.2f, 0f), new Vector3(0.14f, 0.14f, 4.6f), Mat.Wood);

            float roofEdge = TentRadius + 0.4f;
            var roof = MeshKit.Part(lights, "TentRoof", MeshKit.Lathe("tentRoofWide", new[]
            {
                new Vector2(roofEdge, 0f), new Vector2(roofEdge * 0.48f, Roof * 0.55f), new Vector2(0f, Roof),
            }, 20), Mat.Cloth, c + Vector3.up * TentWall);
            ArtLibrary.Tint(roof.GetComponent<Renderer>(), red);
            roof.AddComponent<MeshCollider>().sharedMesh = roof.GetComponent<MeshFilter>().sharedMesh;

            var roofIn = MeshKit.Part(lights, "TentRoofInside", MeshKit.Lathe("tentRoofWideIn", new[]
            {
                new Vector2(0f, Roof - 0.02f), new Vector2(roofEdge * 0.48f, Roof * 0.55f - 0.02f), new Vector2(roofEdge, -0.02f),
            }, 20), Mat.Cloth, c + Vector3.up * TentWall);
            ArtLibrary.Tint(roofIn.GetComponent<Renderer>(), new Color(0.4f, 0.08f, 0.1f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var swag = MeshKit.Part(lights, "TentSwag" + i, MeshKit.Box(new Vector3(0.05f, 0.05f, TentRadius)), Mat.Cloth,
                    c + dir * (TentRadius * 0.5f) + Vector3.up * (TentWall + Roof * 0.5f - 0.1f), Quaternion.LookRotation(dir).eulerAngles + new Vector3(Mathf.Atan2(Roof, roofEdge) * Mathf.Rad2Deg, 0f, 0f));
                ArtLibrary.Tint(swag.GetComponent<Renderer>(), gold);
            }

            LampPost(d, lights, TentMouth + new Vector3(-1.1f, 0f, 3.4f), Vector3.right);
            LampPost(d, lights, TentMouth + new Vector3(-1.1f, 0f, -3.4f), Vector3.right);
            d.AddBox(c + Vector3.up * ((TentWall + Roof) / 2f), new Vector3(0.2f, TentWall + Roof, 0.2f), Mat.Wood);
            var pennant = MeshKit.Part(lights, "Pennant", MeshKit.Box(new Vector3(0.05f, 0.5f, 1.1f)), Mat.Cloth, c + new Vector3(0f, TentWall + Roof + 0.4f, 0.55f));
            ArtLibrary.Tint(pennant.GetComponent<Renderer>(), gold);
            var rug = MeshKit.Part(lights, "Rug", MeshKit.Cylinder(TentRadius - 0.9f, TentRadius - 0.9f, 0.03f, 24), Mat.Cloth, c + Vector3.up * 0.02f);
            ArtLibrary.Tint(rug.GetComponent<Renderer>(), new Color(0.3f, 0.08f, 0.15f));
            var rugRim = MeshKit.Part(lights, "RugRim", MeshKit.Cylinder(TentRadius - 0.7f, TentRadius - 0.7f, 0.02f, 24), Mat.Cloth, c + Vector3.up * 0.012f);
            ArtLibrary.Tint(rugRim.GetComponent<Renderer>(), gold * 0.7f);
            Props.Candles(lights, c + new Vector3(3.6f, 0f, -2.6f), Fire);
            Props.Candles(lights, c + new Vector3(3.4f, 0f, 3f), Fire);
            Props.Candles(lights, c + new Vector3(-1.2f, 0f, -4.6f), Fire);
            Props.Crate(d, c + new Vector3(2.2f, 0f, 6.8f), 1.2f, 12f);
            Props.Barrel(d, c + new Vector3(3.3f, 0f, 8.9f));
            foreach (var (at, range, power) in new[] { (c + Vector3.up * 3.6f, 10f, 2.6f), (c + new Vector3(2.6f, 2.8f, 0f), 6f, 1.2f) })
            {
                var lamp = new GameObject("TentLamp").AddComponent<Light>();
                lamp.transform.SetParent(lights, false);
                lamp.transform.position = at;
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, 0.65f, 0.35f);
                lamp.range = range;
                lamp.intensity = power;
            }
        }

        private static void BuildTavern(MeshKit.Batcher s, MeshKit.Batcher d, Transform lights)
        {
            var c = TavernCenter;
            float hx = TavernHalfX, hz = TavernHalfZ, wallH = TavernWall, t = 0.4f;
            var timber = new Color(0.22f, 0.15f, 0.1f);
            var plank = new Color(0.42f, 0.3f, 0.2f);

            d.AddBox(c + new Vector3(0f, 0.015f, 0f), new Vector3(hx * 2f, 0.03f, hz * 2f), Mat.Wood, plank);

            s.AddBox(c + new Vector3(-hx, wallH / 2f, 0f), new Vector3(t, wallH, hz * 2f + t), Mat.StoneWall);
            s.AddBox(c + new Vector3(0f, wallH / 2f, hz), new Vector3(hx * 2f + t, wallH, t), Mat.StoneWall);
            s.AddBox(c + new Vector3(0f, wallH / 2f, -hz), new Vector3(hx * 2f + t, wallH, t), Mat.StoneWall);
            float door = 1.1f, doorH = 2.5f;
            float side = hz - door;
            s.AddBox(c + new Vector3(hx, wallH / 2f, door + side / 2f), new Vector3(t, wallH, side + t), Mat.StoneWall);
            s.AddBox(c + new Vector3(hx, wallH / 2f, -door - side / 2f), new Vector3(t, wallH, side + t), Mat.StoneWall);
            s.AddBox(c + new Vector3(hx, doorH + (wallH - doorH) / 2f, 0f), new Vector3(t, wallH - doorH, door * 2f), Mat.StoneWall);

            foreach (float x in new[] { -hx, hx })
                foreach (float z in new[] { -hz, hz })
                    d.AddBox(c + new Vector3(x, wallH / 2f, z), new Vector3(t + 0.12f, wallH, t + 0.12f), Mat.Wood, timber);
            d.AddBox(c + new Vector3(0f, wallH + 0.1f, hz), new Vector3(hx * 2f + 0.6f, 0.2f, t + 0.1f), Mat.Wood, timber);
            d.AddBox(c + new Vector3(0f, wallH + 0.1f, -hz), new Vector3(hx * 2f + 0.6f, 0.2f, t + 0.1f), Mat.Wood, timber);
            d.AddBox(c + new Vector3(hx + 0.02f, doorH + 0.1f, 0f), new Vector3(t + 0.1f, 0.2f, door * 2f + 0.5f), Mat.Wood, timber);
            foreach (float z in new[] { -door - 0.1f, door + 0.1f }) d.AddBox(c + new Vector3(hx + 0.02f, doorH / 2f, z), new Vector3(t + 0.1f, doorH, 0.18f), Mat.Wood, timber);

            float rise = 1.9f, eave = hz + 0.5f;
            float slope = Mathf.Sqrt(eave * eave + rise * rise);
            float ang = Mathf.Atan2(rise, eave) * Mathf.Rad2Deg;
            var roof = new Color(0.25f, 0.17f, 0.12f);
            foreach (float sgn in new[] { -1f, 1f })
                s.AddBox(c + new Vector3(0f, wallH + 0.2f + rise / 2f, sgn * eave / 2f), new Vector3(hx * 2f + 0.9f, 0.16f, slope), Mat.Wood, roof, Quaternion.Euler(sgn * ang, 0f, 0f));
            d.AddBox(c + new Vector3(0f, wallH + 0.2f + rise + 0.05f, 0f), new Vector3(hx * 2f + 1f, 0.18f, 0.25f), Mat.Wood, timber);
            foreach (float x in new[] { -hx, hx })
                for (int i = 0; i < 4; i++)
                {
                    float y0 = wallH + i * rise / 4f, w = (eave * 2f) * (1f - (i + 0.5f) / 4f);
                    s.AddBox(c + new Vector3(x, y0 + rise / 8f + 0.1f, 0f), new Vector3(t, rise / 4f, w), Mat.StoneWall);
                }

            for (int i = -5; i <= 5; i += 2) d.AddBox(c + new Vector3(i * 1.1f, wallH - 0.15f, 0f), new Vector3(0.16f, 0.2f, hz * 2f), Mat.Wood, timber);
            foreach (float x in new[] { -2.2f, 2.2f })
            {
                d.AddBox(c + new Vector3(x, wallH / 2f, 0f), new Vector3(0.28f, wallH, 0.28f), Mat.Wood, timber);
                foreach (float z in new[] { -1f, 1f })
                    d.AddBox(c + new Vector3(x, wallH - 0.45f, z * 0.45f), new Vector3(0.16f, 0.16f, 1.1f), Mat.Wood, timber, Quaternion.Euler(z * 40f, 0f, 0f));
            }

            TavernChimney = HollowStack(s, c + new Vector3(0.6f, wallH - 0.1f, hz - 0.1f), new Vector3(1f, rise + 1.4f, 0.8f));

            var hearth = c + new Vector3(0.6f, 0f, hz - 0.45f);
            s.AddBox(hearth + new Vector3(-0.75f, 0.65f, 0f), new Vector3(0.3f, 1.3f, 0.7f), Mat.StoneWall);
            s.AddBox(hearth + new Vector3(0.75f, 0.65f, 0f), new Vector3(0.3f, 1.3f, 0.7f), Mat.StoneWall);
            s.AddBox(hearth + new Vector3(0f, 1.4f, 0f), new Vector3(1.9f, 0.3f, 0.8f), Mat.StoneWall);
            d.AddBox(hearth + new Vector3(0f, 0.05f, 0f), new Vector3(1.2f, 0.1f, 0.6f), Mat.Rubble);
            for (int i = 0; i < 3; i++) d.Add(MeshKit.Cylinder(0.06f, 0.06f, 0.7f, 6), Mat.Wood, Matrix4x4.TRS(hearth + new Vector3(0f, 0.15f, 0f), Quaternion.Euler(0f, i * 60f, 85f), Vector3.one));
            Props.Candles(lights, c + new Vector3(-hx + 0.5f, 0f, hz - 0.5f), Fire);
            var fire = MeshKit.Pivot(lights, "TavernFire", hearth + Vector3.up * 0.1f);
            Props.AddFlame(fire, Vector3.zero, 1.2f, new Color(1f, 0.55f, 0.25f), 4f, 8f, false);

            var bar = TavernKeepSpot + new Vector3(-0.4f, 0f, 0f);
            d.AddBox(bar + new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 1.1f, 3.4f), Mat.Wood, plank * 0.8f);
            d.AddBox(bar + new Vector3(0.05f, 1.12f, 0f), new Vector3(0.75f, 0.06f, 3.5f), Mat.Wood, timber);
            for (int i = 0; i < 5; i++)
            {
                var keg = c + new Vector3(-hx + 0.55f, 0.45f, -1.8f + i * 0.9f);

                d.Add(MeshKit.Cylinder(0.32f, 0.32f, 0.75f, 12), Mat.Wood, Matrix4x4.TRS(keg + new Vector3(0.375f, 0f, 0f), Quaternion.Euler(0f, 0f, 90f), Vector3.one));
                d.Add(MeshKit.Cylinder(0.33f, 0.33f, 0.05f, 12), Mat.Steel, Matrix4x4.TRS(keg + new Vector3(0.225f, 0f, 0f), Quaternion.Euler(0f, 0f, 90f), Vector3.one));
                d.Add(MeshKit.Cylinder(0.33f, 0.33f, 0.05f, 12), Mat.Steel, Matrix4x4.TRS(keg + new Vector3(-0.175f, 0f, 0f), Quaternion.Euler(0f, 0f, 90f), Vector3.one));
            }
            foreach (float y in new[] { 1.75f, 2.35f })
            {
                d.AddBox(c + new Vector3(-hx + 0.3f, y, 0f), new Vector3(0.3f, 0.05f, 4.6f), Mat.Wood, timber);
                for (int i = 0; i < 10; i++) d.Add(MeshKit.Cylinder(0.05f, 0.05f, 0.14f, 8), Mat.Wood, Matrix4x4.Translate(c + new Vector3(-hx + 0.3f, y + 0.1f, -2.05f + i * 0.45f)));
            }

            d.AddBox(TavernBandSpot + new Vector3(0f, 0.12f, -0.95f), new Vector3(3.2f, 0.25f, 1.6f), Mat.Wood, plank * 0.9f);
            foreach (var at in new[] { c + new Vector3(-0.6f, 0f, 2.6f), c + new Vector3(2.9f, 0f, 2.9f), c + new Vector3(-1.3f, 0f, -2.6f), c + new Vector3(0.7f, 0f, -0.9f), c + new Vector3(4.4f, 0f, -1.1f) })
            {
                if (!d.AddModel("round_wooden_table_01", 0.78f, at, at.x * 37f))
                {
                    d.Add(MeshKit.Cylinder(0.08f, 0.14f, 0.75f, 8), Mat.Wood, Matrix4x4.Translate(at));
                    d.Add(MeshKit.Cylinder(0.6f, 0.6f, 0.06f, 14), Mat.Wood, Matrix4x4.Translate(at + Vector3.up * 0.75f));
                }
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 120f * Mathf.Deg2Rad + 0.4f;
                    var stool = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.95f;
                    if (!d.AddModel(k == 1 ? "wooden_stool_02" : "wooden_stool_01", 0.47f, stool, k * 50f + at.z * 20f))
                        d.Add(MeshKit.Cylinder(0.18f, 0.16f, 0.45f, 8), Mat.Wood, Matrix4x4.Translate(stool));
                }
                if (!d.AddModel("brass_goblets", 0.16f, at + new Vector3(0.15f, 0.78f, 0.1f), at.x * 50f))
                    d.Add(MeshKit.Cylinder(0.05f, 0.05f, 0.13f, 8), Mat.Wood, Matrix4x4.Translate(at + new Vector3(0.15f, 0.78f, 0.1f)));

                d.Add(MeshKit.Cylinder(0.03f, 0.03f, 0.1f, 6), Mat.Bone, Matrix4x4.Translate(at + new Vector3(-0.2f, 0.78f, -0.1f)));
                var wick = MeshKit.Part(lights, "TableCandle", MeshKit.Ball(0.022f, 6, 4), Mat.Glow, at + new Vector3(-0.2f, 0.91f, -0.1f), default, new Vector3(1f, 1.6f, 1f));
                ArtLibrary.SetGlow(wick.GetComponent<Renderer>(), new Color(1f, 0.6f, 0.25f) * 2f);
            }

            foreach (float sgn in new[] { -1f, 1f })
                foreach (float x in new[] { -3.2f, 0.4f, 3.6f })
                {
                    var pane = MeshKit.Part(lights, "TavernWindow", MeshKit.Box(new Vector3(0.8f, 0.9f, 0.05f)), Mat.Glow, c + new Vector3(x, 1.9f, sgn * (hz + t / 2f + 0.01f)));
                    ArtLibrary.SetGlow(pane.GetComponent<Renderer>(), new Color(1f, 0.6f, 0.25f) * 1.3f);
                    d.AddBox(c + new Vector3(x, 1.9f, sgn * (hz + t / 2f + 0.03f)), new Vector3(0.06f, 0.95f, 0.04f), Mat.Wood, timber);
                    d.AddBox(c + new Vector3(x, 1.9f, sgn * (hz + t / 2f + 0.03f)), new Vector3(0.85f, 0.06f, 0.04f), Mat.Wood, timber);
                }
            Props.Chandelier(lights, d, c + new Vector3(0.9f, wallH + 0.3f, 1.6f), 0.9f, Fire);
            Props.Chandelier(lights, d, c + new Vector3(-0.9f, wallH + 0.3f, -1.8f), 0.8f, Fire);
            Props.Candles(lights, c + new Vector3(hx - 0.5f, 0f, -hz + 0.5f), Fire);
            Props.Barrel(d, c + new Vector3(hx - 0.8f, 0f, hz - 0.8f));
            Props.Crate(d, c + new Vector3(hx - 1.6f, 0f, hz - 2.1f), 0.7f, 17f);

            var hollis = Props.Townsfolk(lights, c + new Vector3(-2.4f, 0f, 2.45f), c + new Vector3(-hx + 1.4f, 0f, 2.3f), Props.Folk.Drinker);
            hollis.gameObject.AddComponent<TavernRegular>();
            var memorial = new GameObject("MemorialBoard").transform;
            memorial.SetParent(lights, false);
            memorial.position = c + new Vector3(-hx + 1.8f, 1.6f, -hz + t / 2f);
            memorial.rotation = Quaternion.LookRotation(Vector3.forward);
            memorial.gameObject.AddComponent<MemorialBoard>();
            var lamp = new GameObject("TavernLamp").AddComponent<Light>();
            lamp.transform.SetParent(lights, false);

            var lampAt = TavernKeepSpot + new Vector3(0.9f, 2.25f, 0f);
            lamp.transform.position = lampAt;
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.66f, 0.38f);
            lamp.range = 8f;
            lamp.intensity = 2.4f;
            var stageLamp = new GameObject("TavernStageLamp").AddComponent<Light>();
            stageLamp.transform.SetParent(lights, false);
            stageLamp.transform.position = TavernBandSpot + new Vector3(0f, 2.6f, 1.2f);
            stageLamp.type = LightType.Point;
            stageLamp.color = new Color(1f, 0.62f, 0.34f);
            stageLamp.range = 7f;
            stageLamp.intensity = 1.6f;
            d.AddBox(lampAt + new Vector3(0f, 0.45f, 0f), new Vector3(0.03f, 0.6f, 0.03f), Mat.Steel);
            d.AddBox(lampAt + new Vector3(0f, 0.12f, 0f), new Vector3(0.2f, 0.05f, 0.2f), Mat.Steel);
            d.AddBox(lampAt + new Vector3(0f, -0.14f, 0f), new Vector3(0.18f, 0.04f, 0.18f), Mat.Steel);
            var lampPane = MeshKit.Part(lights, "BarLantern", MeshKit.Box(new Vector3(0.13f, 0.2f, 0.13f)), Mat.Glow, lampAt);
            ArtLibrary.SetGlow(lampPane.GetComponent<Renderer>(), new Color(1f, 0.55f, 0.18f) * 0.8f);

            var signArm = c + new Vector3(hx + 0.6f, doorH + 0.5f, -door - 0.5f);
            d.AddBox(signArm, new Vector3(1.2f, 0.06f, 0.06f), Mat.Steel);
            d.AddBox(signArm + new Vector3(0.25f, -0.45f, 0f), new Vector3(0.06f, 0.7f, 0.9f), Mat.Wood, plank);

            for (int face2 = -1; face2 <= 1; face2 += 2)
            {
                var face = signArm + new Vector3(0.25f + face2 * 0.04f, -0.45f, 0f);
                var pane = MeshKit.Part(lights, "TavernSignLantern", MeshKit.Box(new Vector3(0.012f, 0.2f, 0.14f)), Mat.Glow, face + new Vector3(0f, -0.03f, 0f));
                ArtLibrary.SetGlow(pane.GetComponent<Renderer>(), new Color(1f, 0.55f, 0.15f) * 0.55f);
                var ink = new Color(0.08f, 0.06f, 0.05f);
                float o = face2 * 0.008f;
                d.AddBox(face + new Vector3(o, 0.1f, 0f), new Vector3(0.014f, 0.05f, 0.2f), Mat.Steel, ink);
                d.AddBox(face + new Vector3(o, 0.155f, 0f), new Vector3(0.014f, 0.06f, 0.05f), Mat.Steel, ink);
                d.AddBox(face + new Vector3(o, -0.15f, 0f), new Vector3(0.014f, 0.04f, 0.18f), Mat.Steel, ink);
                for (int b = -1; b <= 1; b++)
                    d.AddBox(face + new Vector3(o, -0.03f, b * 0.06f), new Vector3(0.014f, 0.2f, 0.016f), Mat.Steel, ink);
            }
            Props.WallTorch(lights, c + new Vector3(hx + t / 2f, 2.3f, door + 0.5f), Vector3.right, false, Fire);
        }

        private static void BuildYard(Vector3 o, MeshKit.Batcher d, Transform lights)
        {
            d.AddBox(o + YardShift + S(-13f, 0.02f, -13.5f), new Vector3(5f, 0.03f, 9f), Mat.Wood);
            for (float z = -17.5f; z <= -9.5f; z += 2f)
                d.AddBox(o + YardShift + S(-10.2f, 0.5f, z), new Vector3(0.14f, 1f, 0.14f), Mat.Wood);
            d.AddBox(o + YardShift + S(-10.2f, 0.85f, -13.5f), new Vector3(0.08f, 0.1f, 8f), Mat.Wood);
            Props.WeaponRack(d, o + YardShift + S(-15.8f, 0f, -13.5f), Quaternion.Euler(0f, 90f, 0f));

            d.AddBox(YardSpot + new Vector3(-0.9f, 0.25f, 0.8f), new Vector3(0.4f, 0.5f, 0.4f), Mat.Wood);
            d.Add(MeshKit.Cylinder(0.18f, 0.15f, 0.32f, 10), Mat.Wood, Matrix4x4.Translate(YardSpot + new Vector3(-0.9f, 0f, -0.8f)));
            for (int i = 0; i < 4; i++) d.AddBox(YardSpot + new Vector3(-1.05f, 0.6f, -0.3f + i * 0.18f), new Vector3(0.04f, 1.2f, 0.03f), Mat.Wood, Quaternion.Euler(0f, 0f, 10f));

            var post = YardSpot + new Vector3(0.45f, 0f, -1.7f);
            d.AddBox(post + Vector3.up * 1.2f, new Vector3(0.12f, 2.4f, 0.12f), Mat.Wood);
            d.AddBox(post + new Vector3(0f, 2.35f, 0.3f), new Vector3(0.06f, 0.06f, 0.6f), Mat.Wood);
            var yardLamp = post + new Vector3(0f, 2.05f, 0.55f);
            d.AddBox(yardLamp + Vector3.up * 0.13f, new Vector3(0.18f, 0.04f, 0.18f), Mat.Steel);
            d.AddBox(yardLamp + Vector3.down * 0.12f, new Vector3(0.16f, 0.03f, 0.16f), Mat.Steel);
            var yardPane = MeshKit.Part(lights, "YardLantern", MeshKit.Box(new Vector3(0.12f, 0.2f, 0.12f)), Mat.Glow, yardLamp);
            yardPane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtLibrary.SetGlow(yardPane.GetComponent<Renderer>(), new Color(1f, 0.6f, 0.22f) * 0.75f);
            var yl = new GameObject("YardLamp").AddComponent<Light>();
            yl.transform.SetParent(lights, false);
            yl.transform.position = yardLamp + Vector3.down * 0.1f;
            yl.type = LightType.Point;
            yl.color = Fire;
            yl.range = 6f;
            yl.intensity = 1.8f;
            var board = YardSpot + new Vector3(-1.15f, 0f, 1.65f);
            foreach (float z in new[] { -0.55f, 0.55f }) d.AddBox(board + new Vector3(0f, 0.75f, z), new Vector3(0.07f, 1.5f, 0.07f), Mat.Wood);
            d.AddBox(board + Vector3.up * 1.25f, new Vector3(0.04f, 0.7f, 1.2f), Mat.Dark, new Color(0.14f, 0.15f, 0.14f));
            d.AddBox(board + new Vector3(0.01f, 1.62f, 0f), new Vector3(0.05f, 0.05f, 1.26f), Mat.Wood);
            var chalk = new Color(0.82f, 0.82f, 0.76f);
            for (int row = 0; row < 4; row++)
            {
                float y = 1.48f - row * 0.15f;
                d.AddBox(board + new Vector3(0.025f, y, -0.38f), new Vector3(0.01f, 0.025f, 0.26f), Mat.Bone, chalk);
                int marks = 2 + (row * 3) % 5;
                for (int m = 0; m < marks; m++)
                {
                    bool gate = m == 4;
                    d.AddBox(board + new Vector3(0.025f, y, gate ? 0.15f : 0.02f + m * 0.07f), new Vector3(0.01f, 0.1f, 0.015f), Mat.Bone, chalk, gate ? Quaternion.Euler(60f, 0f, 0f) : (Quaternion?)null);
                }
            }
            var stand = YardSpot + new Vector3(-0.35f, 0f, 2.35f);
            d.AddBox(stand + Vector3.up * 0.04f, new Vector3(0.45f, 0.08f, 0.45f), Mat.Wood);
            d.AddBox(stand + Vector3.up * 0.75f, new Vector3(0.06f, 1.4f, 0.06f), Mat.Wood);
            d.AddBox(stand + Vector3.up * 1.35f, new Vector3(0.06f, 0.06f, 0.6f), Mat.Wood);
            d.Add(MeshKit.Cylinder(0.24f, 0.2f, 0.55f, 10), Mat.Cloth, Matrix4x4.TRS(stand + Vector3.up * 0.85f, Quaternion.identity, Vector3.one));
            d.Add(MeshKit.Cylinder(0.14f, 0.15f, 0.12f, 12), Mat.Steel, Matrix4x4.Translate(stand + Vector3.up * 1.48f));
            d.Add(MeshKit.Cylinder(0.22f, 0.22f, 0.02f, 14), Mat.Steel, Matrix4x4.Translate(stand + Vector3.up * 1.48f));
            Props.Brazier(lights, o + YardShift + S(-11f, 0f, -18.5f), Fire, false);
        }

        private static void BuildRuneStones(MeshKit.Batcher d, Transform lights)
        {
            var c = RunewrightSpot + new Vector3(0.8f, 0f, 0.2f);
            var glow = new Color(0.45f, 0.85f, 1f);

            var menhir = MeshKit.Lathe("menhir", new[]
            {
                new Vector2(0.42f, 0f), new Vector2(0.46f, 0.3f), new Vector2(0.4f, 1.4f), new Vector2(0.3f, 2.4f), new Vector2(0.12f, 2.8f), new Vector2(0f, 2.86f),
            }, 7);
            var tops = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                float a = (35f + i * 58f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var p = c + dir * 3.1f;
                float k = 0.85f + (i % 3) * 0.14f;
                var rot = Quaternion.LookRotation(-dir) * Quaternion.Euler(i % 2 == 0 ? 3f : -4f, 0f, i % 2 == 0 ? 2f : -3f);
                d.Add(menhir, Mat.StoneWall, Matrix4x4.TRS(p, rot, new Vector3(1f, k, 0.62f)));
                tops[i] = p + Vector3.up * 2.86f * k;
                for (int f = -1; f <= 1; f += 2)
                {
                    var rune = MeshKit.Part(lights, "StandingRune", MeshKit.Box(new Vector3(0.16f, 0.5f, 0.02f)), Mat.Glow, p + dir * (f * 0.27f) + Vector3.up * (1.5f * k), (rot * Quaternion.Euler(0f, f > 0 ? 180f : 0f, 0f)).eulerAngles);
                    ArtLibrary.SetGlow(rune.GetComponent<Renderer>(), glow * 1.25f);
                    var bar = MeshKit.Part(lights, "StandingRuneBar", MeshKit.Box(new Vector3(0.3f, 0.05f, 0.02f)), Mat.Glow, p + dir * (f * 0.27f) + Vector3.up * (1.62f * k), (rot * Quaternion.Euler(0f, f > 0 ? 180f : 0f, 25f)).eulerAngles);
                    ArtLibrary.SetGlow(bar.GetComponent<Renderer>(), glow * 1.1f);
                }
            }
            var lintelMid = (tops[1] + tops[2]) / 2f;
            d.AddBox(lintelMid + Vector3.up * 0.1f, new Vector3(0.5f, 0.38f, Vector3.Distance(tops[1], tops[2]) + 0.6f), Mat.StoneWall, Quaternion.LookRotation(tops[2] - tops[1]));

            var ring = MeshKit.Part(lights, "RuneRing", MeshKit.Lathe("runeRing", new[] { new Vector2(2.35f, 0f), new Vector2(2.45f, 0.01f), new Vector2(2.55f, 0f) }, 40, false), Mat.Glow, c + Vector3.up * 0.02f);
            ArtLibrary.SetGlow(ring.GetComponent<Renderer>(), glow * 0.7f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                var mark = MeshKit.Part(lights, "RingRune", MeshKit.Box(new Vector3(0.08f, 0.012f, 0.22f)), Mat.Glow, c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.1f + Vector3.up * 0.02f, new Vector3(0f, -i * 22.5f + (i % 2) * 30f, 0f));
                ArtLibrary.SetGlow(mark.GetComponent<Renderer>(), glow * 0.9f);
            }

            d.AddBox(RunewrightSpot + new Vector3(0.9f, 0.4f, -0.2f), new Vector3(0.3f, 0.8f, 0.3f), Mat.StoneWall);
            d.AddBox(RunewrightSpot + new Vector3(0.9f, 0.4f, 0.7f), new Vector3(0.3f, 0.8f, 0.3f), Mat.StoneWall);
            d.AddBox(RunewrightSpot + new Vector3(0.9f, 0.84f, 0.25f), new Vector3(0.75f, 0.08f, 1.3f), Mat.StoneWall);
            for (int i = 0; i < 5; i++)
            {
                var tile = MeshKit.Part(lights, "RuneTile", MeshKit.Box(new Vector3(0.1f, 0.02f, 0.13f)), Mat.Glow, RunewrightSpot + new Vector3(0.85f + (i % 2) * 0.15f, 0.9f, -0.15f + i * 0.2f), new Vector3(0f, i * 17f, 0f));
                ArtLibrary.SetGlow(tile.GetComponent<Renderer>(), glow * (0.7f + 0.15f * i));
            }
            Props.Candles(lights, RunewrightSpot + new Vector3(0.95f, 0.88f, 0.75f), new Color(0.6f, 0.85f, 1f));

            d.AddBox(RunewrightSpot + new Vector3(0.9f, 0.885f, 0.25f), new Vector3(0.6f, 0.01f, 1.1f), Mat.Cloth, new Color(0.12f, 0.18f, 0.3f));
            d.AddBox(RunewrightSpot + new Vector3(0.69f, 0.7f, 0.25f), new Vector3(0.02f, 0.36f, 1.0f), Mat.Cloth, new Color(0.12f, 0.18f, 0.3f));
            d.Add(MeshKit.Cylinder(0.035f, 0.035f, 0.32f, 8), Mat.Bone, Matrix4x4.TRS(RunewrightSpot + new Vector3(0.82f, 0.93f, 0.45f), Quaternion.Euler(0f, 0f, 90f), Vector3.one));
            d.Add(MeshKit.Cylinder(0.035f, 0.03f, 0.06f, 8), Mat.Dark, Matrix4x4.Translate(RunewrightSpot + new Vector3(1.05f, 0.89f, 0.5f)));
            var coldBrazier = RunewrightSpot + new Vector3(1.0f, 0f, 1.35f);
            d.Add(MeshKit.Cylinder(0.05f, 0.07f, 0.85f, 6), Mat.Steel, Matrix4x4.Translate(coldBrazier));
            d.Add(MeshKit.Lathe("coldBowl", new[] { new Vector2(0.05f, 0f), new Vector2(0.24f, 0.08f), new Vector2(0.27f, 0.16f), new Vector2(0f, 0.12f) }, 10), Mat.Steel, Matrix4x4.Translate(coldBrazier + Vector3.up * 0.85f));
            var coldFlame = MeshKit.Pivot(lights, "ColdFlame", coldBrazier + Vector3.up * 1.0f);
            Props.AddFlame(coldFlame, Vector3.zero, 0.55f, new Color(0.45f, 0.75f, 1f), 1.2f, 4f, false);
            var cordA = tops[4] + (c - tops[4]).normalized * 0.2f + Vector3.down * 0.7f;
            var cordB = tops[5] + (c - tops[5]).normalized * 0.2f + Vector3.down * 0.7f;
            for (int i = 0; i <= 6; i++)
            {
                float t = i / 6f;
                var at = Vector3.Lerp(cordA, cordB, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.35f);
                if (i < 6)
                {
                    var next = Vector3.Lerp(cordA, cordB, (i + 1) / 6f) + Vector3.down * (Mathf.Sin((i + 1) / 6f * Mathf.PI) * 0.35f);
                    d.AddBox((at + next) / 2f, new Vector3(0.015f, 0.015f, Vector3.Distance(at, next)), Mat.Cloth, new Color(0.35f, 0.3f, 0.25f), Quaternion.LookRotation(next - at));
                }
                if (i == 0 || i == 6) continue;
                var charm = MeshKit.Part(lights, "RuneCharm", MeshKit.Box(new Vector3(0.08f, 0.11f, 0.02f)), Mat.Glow, at + Vector3.down * 0.12f, new Vector3(0f, i * 31f, 0f));
                charm.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ArtLibrary.SetGlow(charm.GetComponent<Renderer>(), glow * 0.6f);
                d.AddBox(at + Vector3.down * 0.05f, new Vector3(0.008f, 0.1f, 0.008f), Mat.Cloth, new Color(0.35f, 0.3f, 0.25f));
            }
            var l = new GameObject("RuneLight").AddComponent<Light>();
            l.transform.SetParent(lights, false);
            l.transform.position = c + Vector3.up * 2.4f;
            l.type = LightType.Point;
            l.color = glow;
            l.intensity = 2.8f;
            l.range = 10f;

            var key = new GameObject("YsoldeLight").AddComponent<Light>();
            key.transform.SetParent(lights, false);
            key.transform.position = RunewrightSpot + new Vector3(-1.2f, 2.2f, -1.4f);
            key.type = LightType.Point;
            key.color = new Color(0.75f, 0.85f, 1f);
            key.intensity = 1.4f;
            key.range = 5f;
        }

        private static void BuildTailorShop(MeshKit.Batcher d, Transform lights)
        {
            var t = TailorSpot;
            var dyes = new[] { new Color(0.42f, 0.04f, 0.05f), new Color(0.05f, 0.07f, 0.18f), new Color(0.26f, 0.07f, 0.36f), new Color(0.82f, 0.79f, 0.7f), new Color(0.04f, 0.2f, 0.2f), new Color(0.5f, 0.36f, 0.08f) };

            float cx = t.x + 2.4f, top = t.y + 1.05f;

            void Bolt(int i, float z, float y)
            {
                var b = MeshKit.Part(lights, "ClothBolt" + i, MeshKit.Cylinder(0.1f, 0.1f, 0.62f, 10), Mat.Cloth, new Vector3(cx - 0.31f, top + y, t.z + z), new Vector3(0f, 0f, -90f));
                ArtLibrary.Tint(b.GetComponent<Renderer>(), dyes[i % dyes.Length]);
            }
            Bolt(0, -1.55f, 0.1f); Bolt(1, -1.33f, 0.1f); Bolt(2, -1.44f, 0.28f);
            Bolt(3, 1.38f, 0.1f); Bolt(4, 1.58f, 0.1f);

            d.AddBox(new Vector3(cx, top + 0.012f, t.z - 0.35f), new Vector3(0.22f, 0.02f, 0.05f), Mat.Steel, Quaternion.Euler(0f, 25f, 0f));
            d.AddBox(new Vector3(cx, top + 0.012f, t.z - 0.32f), new Vector3(0.22f, 0.02f, 0.05f), Mat.Steel, Quaternion.Euler(0f, -25f, 0f));
            var tape = MeshKit.Part(lights, "Tape", MeshKit.Cylinder(0.07f, 0.07f, 0.03f, 12), Mat.Cloth, new Vector3(cx + 0.05f, top, t.z + 0.3f));
            ArtLibrary.Tint(tape.GetComponent<Renderer>(), new Color(0.85f, 0.75f, 0.35f));
            var cushion = MeshKit.Part(lights, "Pincushion", MeshKit.Ball(0.07f, 8, 6), Mat.Cloth, new Vector3(cx - 0.1f, top + 0.05f, t.z + 0.65f));
            ArtLibrary.Tint(cushion.GetComponent<Renderer>(), new Color(0.6f, 0.08f, 0.1f));

            float rx = t.x + 0.45f;
            d.AddBox(new Vector3(rx, t.y + 0.2f, t.z), new Vector3(0.45f, 0.06f, 3.0f), Mat.Wood);
            d.AddBox(new Vector3(rx, t.y + 1.45f, t.z), new Vector3(0.08f, 0.06f, 3.0f), Mat.Wood);
            foreach (float z in new[] { -1.5f, 1.5f }) d.AddBox(new Vector3(rx, t.y + 0.75f, t.z + z), new Vector3(0.08f, 1.5f, 0.08f), Mat.Wood);
            for (int i = 0; i < 6; i++)
            {
                var b = MeshKit.Part(lights, "RackBolt" + i, MeshKit.Cylinder(0.1f, 0.1f, 1.05f + (i % 3) * 0.08f, 10), Mat.Cloth, new Vector3(rx, t.y + 0.23f, t.z - 1.2f + i * 0.48f));
                ArtLibrary.Tint(b.GetComponent<Renderer>(), dyes[(i + 2) % dyes.Length]);
            }

            float bx = t.x + 0.06f;
            d.AddBox(new Vector3(bx, t.y + 2.25f, t.z), new Vector3(0.06f, 0.06f, 3.4f), Mat.Wood);
            for (int i = 0; i < 5; i++)
            {
                var drape = MeshKit.Part(lights, "Drape" + i, MeshKit.Box(new Vector3(0.04f, 1.45f, 0.55f)), Mat.Cloth, new Vector3(bx, t.y + 1.5f, t.z - 1.3f + i * 0.65f));
                ArtLibrary.Tint(drape.GetComponent<Renderer>(), dyes[(i + 4) % dyes.Length] * 0.9f);
            }

            var mFoot = MirrorSpot;
            var mFace = MirrorFacing;
            var mRot = Quaternion.LookRotation(mFace);
            var mRight = mRot * Vector3.right;
            const float mw = 1.3f, mh = 2.2f, lift = 0.25f;
            var centre = mFoot + Vector3.up * (lift + mh / 2f);
            foreach (float s in new[] { -1f, 1f })
            {
                d.AddBox(centre + mRight * s * (mw / 2f + 0.07f) - mFace * 0.02f, new Vector3(0.12f, mh + 0.2f, 0.1f), Mat.Wood, mRot);
                d.AddBox(mFoot + mRight * s * (mw / 2f + 0.07f) + Vector3.up * 0.04f, new Vector3(0.16f, 0.08f, 0.7f), Mat.Wood, mRot);
            }
            d.AddBox(centre + Vector3.up * (mh / 2f + 0.07f) - mFace * 0.02f, new Vector3(mw + 0.3f, 0.12f, 0.1f), Mat.Wood, mRot);
            d.AddBox(centre - Vector3.up * (mh / 2f + 0.07f) - mFace * 0.02f, new Vector3(mw + 0.3f, 0.12f, 0.1f), Mat.Wood, mRot);
            d.AddBox(centre + Vector3.up * (mh / 2f + 0.17f) - mFace * 0.02f, new Vector3(0.5f, 0.12f, 0.08f), Mat.Gold, mRot);
            d.AddBox(centre - mFace * 0.06f, new Vector3(mw + 0.02f, mh + 0.02f, 0.03f), Mat.Dark, mRot);
            Art.Mirror.Build(lights, centre, mFace, new Vector2(mw, mh));

            d.AddBox(centre + Vector3.up * (mh / 2f + 0.25f) + mFace * 0.25f, new Vector3(0.05f, 0.05f, 0.5f), Mat.Steel, mRot);
            var lamp = MeshKit.Part(lights, "MirrorLantern", MeshKit.Box(new Vector3(0.16f, 0.22f, 0.16f)), Mat.Glow, centre + Vector3.up * (mh / 2f + 0.08f) + mFace * 0.5f);
            ArtLibrary.SetGlow(lamp.GetComponent<Renderer>(), new Color(1f, 0.72f, 0.4f) * 1.2f);
            lamp.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ml = new GameObject("MirrorLight").AddComponent<Light>();
            ml.transform.SetParent(lights, false);
            ml.transform.position = centre + Vector3.up * 0.9f + mFace * 1.6f;
            ml.type = LightType.Point;
            ml.color = new Color(1f, 0.78f, 0.52f);
            ml.range = 6f;
            ml.intensity = 2.4f;
            ml.shadows = LightShadows.None;
        }

        public static Vector3 MirrorSpot => TailorSpot + new Vector3(3.9f, 0f, -3.3f);
        public static Vector3 MirrorFacing => new Vector3(1f, 0f, 0.55f).normalized;

        private static void BuildShrineNook(MeshKit.Batcher d, Transform lights)
        {
            var s = ShrineSpot;
            d.AddBox(s + new Vector3(0.2f, 0.06f, 0f), new Vector3(3.4f, 0.12f, 3.2f), Mat.StoneWall);
            d.AddBox(s + new Vector3(-1.4f, 0.03f, 0f), new Vector3(0.6f, 0.06f, 3.2f), Mat.StoneWall);
            d.AddBox(s + new Vector3(2.2f, 2f, 0f), new Vector3(0.5f, 4f, 3.6f), Mat.StoneWall);
            d.AddBox(s + new Vector3(2.2f, 4.2f, 0f), new Vector3(0.7f, 0.4f, 4f), Mat.StoneWall);
            Props.Brazier(lights, s + new Vector3(-1.0f, 0f, 2.45f), Fire, false);
            Props.Brazier(lights, s + new Vector3(-0.8f, 0f, -1.9f), Fire, false);
            Props.Banner(lights, s + new Vector3(1.95f, 3.2f, 1.2f), Vector3.left, new Color(0.45f, 0.08f, 0.1f));
            Props.Banner(lights, s + new Vector3(1.95f, 3.2f, -1.2f), Vector3.left, new Color(0.45f, 0.08f, 0.1f));
        }

        private static void BuildRange(MeshKit.Batcher d, Transform lights)
        {
            foreach (var t in TargetSpots)
            {
                foreach (float side in new[] { -0.5f, 0.5f })
                    d.AddBox(t + new Vector3(side * RangeTarget.RailGauge, 0.03f, 0f), new Vector3(0.1f, 0.06f, RangeTarget.RailLength + 0.3f), Mat.Wood);
                foreach (float end in new[] { -0.5f, 0.5f })
                    d.AddBox(t + new Vector3(0f, 0.1f, end * (RangeTarget.RailLength + 0.3f)), new Vector3(RangeTarget.RailGauge + 0.3f, 0.2f, 0.12f), Mat.Wood);
            }

            var line = Origin + S(10f, 0f, 11f);
            d.AddBox(line + new Vector3(0f, 0.55f, 0f), new Vector3(0.1f, 0.1f, 6f), Mat.Wood);
            for (int i = -1; i <= 1; i++) d.AddBox(line + new Vector3(0f, 0.3f, i * 2.9f), new Vector3(0.12f, 0.6f, 0.12f), Mat.Wood);
            d.AddBox(line + new Vector3(0f, 1.2f, -3.4f), new Vector3(0.1f, 2.4f, 0.1f), Mat.Wood);
            d.AddBox(line + new Vector3(0f, 2.2f, -3.4f), new Vector3(0.08f, 0.5f, 1f), Mat.Wood);

            for (int i = 0; i < 5; i++)
                d.AddBox(Origin + S(21.2f, 0.45f, 7.5f + i * 1.6f), new Vector3(1f, 0.9f, 1.5f), Mat.Wood, Quaternion.Euler(0f, 12f * (i % 3), 0f));
            foreach (int i in new[] { 1, 3 })
                d.AddBox(Origin + S(21.2f, 1.35f, 7.5f + i * 1.6f), new Vector3(0.9f, 0.9f, 1.3f), Mat.Wood, Quaternion.Euler(0f, 12f * (i % 3) + 6f, 0f));
            Props.Brazier(lights, line + new Vector3(-0.8f, 0f, 3.6f), Fire, false);
        }

        private static void BuildSky(Transform lights)
        {
            var moonAt = Origin + S(28f, 42f, 50f);
            var moon = MeshKit.Part(lights, "Moon", MeshKit.Ball(4f, 16, 12), Mat.Glow, moonAt);
            ArtLibrary.SetGlow(moon.GetComponent<Renderer>(), new Color(0.9f, 0.9f, 1f) * 1.15f);
            moon.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var toCastle = (Origin + Vector3.up * 2f - moonAt).normalized;
            var face = Quaternion.LookRotation(toCastle);
            var mrng = new System.Random(11);
            for (int i = 0; i < 6; i++)
            {
                var off = face * new Vector3((float)mrng.NextDouble() * 4.4f - 2.2f, (float)mrng.NextDouble() * 4.4f - 2.2f, 0f);
                if (off.magnitude > 2.6f) off = off.normalized * 2.6f;
                var sea = MeshKit.Part(lights, "Mare", MeshKit.Ball(0.9f + (float)mrng.NextDouble() * 0.7f, 10, 8), Mat.Glow, moonAt + off + toCastle * (Mathf.Sqrt(Mathf.Max(0f, 16f - off.sqrMagnitude)) - 0.35f), face.eulerAngles, new Vector3(1f, 0.8f, 0.3f));
                ArtLibrary.SetGlow(sea.GetComponent<Renderer>(), new Color(0.7f, 0.73f, 0.84f) * 0.95f);
                sea.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            foreach (var (radius, alpha) in new[] { (5.6f, 0.05f), (7.6f, 0.035f), (10.5f, 0.022f) })
            {
                var halo = MeshKit.Part(lights, "MoonHalo", MeshKit.Ball(radius, 18, 12), Mat.Smoke, moonAt - toCastle * (radius - 3f));
                ArtLibrary.Tint(halo.GetComponent<Renderer>(), new Color(0.55f, 0.62f, 0.85f, alpha));
                halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var rng = new System.Random(7);
            var star = MeshKit.Box(Vector3.one * 0.22f);
            var stars = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < 120; i++)
            {
                float az = (float)rng.NextDouble() * Mathf.PI * 2f, el = 0.35f + (float)rng.NextDouble() * 1.1f;
                var dir = new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(az) * Mathf.Cos(el));
                var s = MeshKit.Part(lights, "Star", star, Mat.Glow, Origin + dir * 68f);
                s.transform.localScale = Vector3.one * (0.6f + (float)rng.NextDouble() * 0.9f);
                ArtLibrary.SetGlow(s.GetComponent<Renderer>(), new Color(0.8f, 0.85f, 1f) * (0.6f + (float)rng.NextDouble() * 0.9f));
                s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                stars.Add(s.GetComponent<Renderer>());
            }

            var clouds = new System.Collections.Generic.List<Transform>();
            var crng = new System.Random(5);
            for (int c = 0; c < 7; c++)
            {
                var cloud = MeshKit.Pivot(lights, "Cloud", Origin + Vector3.up * 46f);
                for (int k = 0; k < 4; k++)
                {
                    var puff = MeshKit.Part(cloud, "Puff", MeshKit.Ball(5f, 10, 6), Mat.Smoke,
                        new Vector3(k * 6f - 9f + (float)crng.NextDouble() * 3f, (float)crng.NextDouble() * 1.5f, (float)crng.NextDouble() * 4f - 2f), Vector3.zero,
                        new Vector3(1.6f + (float)crng.NextDouble(), 0.35f + (float)crng.NextDouble() * 0.2f, 1f));
                    ArtLibrary.Tint(puff.GetComponent<Renderer>(), new Color(0.12f, 0.12f, 0.17f, 0.38f));
                    puff.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                clouds.Add(cloud);
            }
            var sky = lights.gameObject.AddComponent<Art.NightSky>();
            sky.Stars = stars.ToArray();
            sky.Clouds = clouds.ToArray();
            sky.Center = Origin;
            var moonlight = new GameObject("Moonlight").AddComponent<Light>();
            moonlight.transform.SetParent(lights, false);
            moonlight.transform.position = Origin + S(0f, 40f, 10f);
            moonlight.type = LightType.Point;
            moonlight.color = new Color(0.55f, 0.65f, 1f);
            moonlight.range = 90f;
            moonlight.intensity = 0.5f;
            moonlight.shadows = LightShadows.None;
        }
    }
}
