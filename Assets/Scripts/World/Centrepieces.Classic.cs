using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class Centrepieces
    {
        private static readonly Color Bronze = new Color(0.62f, 0.46f, 0.26f), Verdigris = new Color(0.36f, 0.52f, 0.44f), OldOak = new Color(0.42f, 0.32f, 0.23f);

        private static void Bell(Vector3 c, Quaternion rot, MeshKit.Batcher b, Transform lights, System.Random rng)
        {
            var bell = MeshKit.Lathe("greatBellCast", new[]
            {
                new Vector2(0.01f, 2.32f), new Vector2(0.5f, 2.27f), new Vector2(0.78f, 2.1f), new Vector2(0.88f, 1.85f), new Vector2(0.93f, 1.5f), new Vector2(1.0f, 1.1f),
                new Vector2(1.15f, 0.75f), new Vector2(1.34f, 0.4f), new Vector2(1.5f, 0.2f), new Vector2(1.56f, 0.08f), new Vector2(1.55f, 0f), new Vector2(1.43f, 0.02f),
            }, 28, false);
            var lay = rot * Quaternion.Euler(0f, 0f, 90f);
            var at = c + Vector3.up * 1.3f + rot * new Vector3(-1.1f, 0f, 0f);
            var bellGo = new GameObject("GreatBell");
            bellGo.transform.SetParent(lights, false);
            bellGo.transform.SetPositionAndRotation(at, lay);
            bellGo.isStatic = true;
            var t = bellGo.transform;
            PropKit.Put(t, "Bronze", bell, Mat.Marble, Bronze, Vector3.zero);
            PropKit.Put(t, "Hollow", MeshKit.Lathe("greatBellCore", new[] { new Vector2(1.43f, 0.02f), new Vector2(1.4f, 0.12f), new Vector2(1.24f, 0.42f), new Vector2(1.0f, 0.8f), new Vector2(0.86f, 1.3f), new Vector2(0.78f, 1.8f), new Vector2(0.5f, 2.1f), new Vector2(0.01f, 2.18f) }, 28, false),
                Mat.Marble, new Color(0.26f, 0.18f, 0.11f), Vector3.zero);
            foreach (var (y, r, thick) in new[] { (0.3f, 1.4f, 0.03f), (0.48f, 1.27f, 0.022f), (1.68f, 0.92f, 0.02f), (1.98f, 0.86f, 0.02f) })
                PropKit.Put(t, "Band", ItemKit.Torus(r, thick, 36, 4), Mat.Marble, Bronze * 1.1f, Vector3.up * y);
            var boss = PropKit.Stud(0.035f, 0.025f, 0.5f);
            for (int i = 0; i < 18; i++)
            {
                float a = i * 20f;
                var n = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.14f, 1f).normalized;
                PropKit.Put(t, "Letter", boss, Mat.Marble, Bronze * (i % 3 == 0 ? 1.2f : 1.05f), Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 1.83f, 0.885f), Quaternion.FromToRotation(Vector3.up, n).eulerAngles, new Vector3(1f, 1f, i % 2 == 0 ? 1.6f : 0.8f));
            }
            for (int i = 0; i < 4; i++)
                PropKit.Put(t, "Canon", ItemKit.Torus(0.16f, 0.045f, 10, 4, 180f), Mat.Marble, Bronze * 0.95f, new Vector3(0f, 2.28f, 0f) + Quaternion.Euler(0f, i * 90f + 45f, 0f) * new Vector3(0f, 0f, 0.2f), new Vector3(0f, i * 90f + 45f, 90f));
            for (int i = 0; i < 12; i++)
            {
                float a = ((i / 3) * 97f + (i % 3) * 11f + 15f) * Mathf.Deg2Rad;
                float y = 1.02f - (i / 3) * 0.13f - (i % 3) * 0.045f, r = 1.0f + Mathf.Max(0f, 1.1f - y) * 0.43f;
                var n = new Vector3(Mathf.Sin(a), 0.43f, Mathf.Cos(a)).normalized;
                PropKit.Put(t, "Patina", PropKit.Puddle(0.1f + (i % 3) * 0.025f, i, 0.003f, 10), Mat.Marble, Color.Lerp(Bronze, Verdigris, 0.55f + (i % 3) * 0.12f),
                    new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r) + n * 0.002f, Quaternion.FromToRotation(Vector3.up, n).eulerAngles, new Vector3(1f, 1f, 1.5f));
            }
            PropKit.Block(t, "Headstock", new Vector3(0.36f, 0.32f, 1.5f), Mat.Wood, OldOak, new Vector3(0f, 2.62f, 0.45f), default, 0.03f);
            foreach (float z in new[] { -0.12f, 0.12f })
                PropKit.Strap(t, "Stirrup", new Vector3(0.19f, 2.3f, z), new Vector3(0.19f, 2.8f, z), Vector3.right, 0.08f, 0.012f, PropKit.DarkIron * 1.3f, 2);
            for (int k = 0; k < 4; k++)
                PropKit.Block(t, "Splinter", new Vector3(0.05f, 0.05f, 0.24f + k * 0.07f), Mat.Wood, OldOak * 1.15f, new Vector3((k - 1.5f) * 0.08f, 2.62f + (k % 2 - 0.5f) * 0.12f, -0.36f - k * 0.03f), new Vector3((k - 1.5f) * 9f, (k - 1.5f) * 12f, 0f), 0.008f);
            MeshKit.MergeParts(t);
            var hull = bellGo.AddComponent<MeshCollider>();
            hull.sharedMesh = bell;
            hull.convex = true;

            var d = Detail(lights, "BellArt", c, rot);
            var clapperFrom = new Vector3(-1.25f, 0.14f, 0.15f);
            var clapperTo = new Vector3(0.35f, 0.24f, 0.55f);
            var cd = clapperTo - clapperFrom;
            PropKit.Put(d, "Clapper", MeshKit.Lathe("bellClapper", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.12f, 0.02f), new Vector2(0.22f, 0.14f), new Vector2(0.2f, 0.3f), new Vector2(0.07f, 0.42f), new Vector2(0.055f, 1.3f), new Vector2(0.09f, 1.4f), new Vector2(0f, 1.48f),
            }, 10, false), Mat.Steel, PropKit.DarkIron * 1.3f, clapperTo, Quaternion.FromToRotation(Vector3.up, -cd.normalized).eulerAngles);
            PropKit.Put(d, "ClapperEye", ItemKit.Torus(0.1f, 0.03f, 10, 4), Mat.Steel, PropKit.DarkIron * 1.3f, clapperFrom - cd.normalized * 0.04f, Quaternion.FromToRotation(Vector3.up, Vector3.Cross(cd, Vector3.up).normalized).eulerAngles);

            var post = new Vector3(1.6f, 0f, 1.2f);
            b.Add(PropKit.Bevel(new Vector3(0.36f, 2.2f, 0.36f), 0.04f), Tinted(Mat.Wood, OldOak), Matrix4x4.TRS(c + rot * (post + Vector3.up * 1.1f), rot, Vector3.one));
            var beamAt = post + new Vector3(0.4f, 0.22f, -1.4f);
            var beamRot = Quaternion.Euler(0f, 18f, 6f);
            b.Add(PropKit.Bevel(new Vector3(0.32f, 0.32f, 3.2f), 0.04f), Tinted(Mat.Wood, OldOak * 0.92f), Matrix4x4.TRS(c + rot * beamAt, rot * beamRot, Vector3.one));
            var iron = PropKit.DarkIron * 1.35f;
            foreach (float y in new[] { 0.3f, 1.9f })
                PropKit.Strap(d, "PostBand", post + new Vector3(-0.19f, y, -0.18f), post + new Vector3(-0.19f, y, 0.18f), Vector3.left, 0.1f, 0.014f, iron, 2);
            PropKit.Block(d, "Plinth", new Vector3(0.6f, 0.22f, 0.6f), Mat.StoneWall, new Color(0.6f, 0.58f, 0.55f), post + Vector3.up * 0.11f, default, 0.03f);
            PropKit.Block(d, "Brace", new Vector3(0.16f, 1.0f, 0.16f), Mat.Wood, OldOak * 1.05f, post + new Vector3(-0.42f, 1.75f, 0f), new Vector3(0f, 0f, -40f), 0.02f);
            for (int k = 0; k < 5; k++)
                PropKit.Block(d, "Splinter", new Vector3(0.06f, 0.24f + (k % 3) * 0.08f, 0.06f), Mat.Wood, OldOak * 1.18f, post + new Vector3((k % 3 - 1) * 0.1f, 2.28f, (k / 3 - 0.5f) * 0.14f), new Vector3((k - 2f) * 7f, 0f, (k % 2 - 0.5f) * 16f), 0.01f);
            var beamEnd = beamAt + beamRot * new Vector3(0f, 0f, -1.6f);
            for (int k = 0; k < 5; k++)
                PropKit.Block(d, "Splinter", new Vector3(0.06f, 0.06f, 0.28f + (k % 3) * 0.1f), Mat.Wood, OldOak * 1.18f, beamEnd + beamRot * new Vector3((k % 3 - 1) * 0.1f, (k / 3 - 0.5f) * 0.14f, -0.12f), (beamRot * Quaternion.Euler((k - 2f) * 6f, (k % 2 - 0.5f) * 14f, 0f)).eulerAngles, 0.01f);
            foreach (float z in new[] { -0.9f, 0.6f })
                PropKit.Put(d, "Bolt", PropKit.Stud(0.03f, 0.025f), Mat.Steel, iron, beamAt + beamRot * new Vector3(0f, 0.16f, z));
            for (int k = 0; k < 3; k++)
                PropKit.Put(d, "Rope", ItemKit.Torus(0.24f - k * 0.02f, 0.03f, 16, 4), Mat.Cloth, new Color(0.55f, 0.46f, 0.3f) * (0.9f + k * 0.06f), post + new Vector3(-0.7f, 0.04f + k * 0.05f, -0.4f), new Vector3(0f, k * 20f, 0f));
            MeshKit.MergeParts(d);
            Props.Rubble(b, c + rot * new Vector3(0.6f, 0f, -1.6f), rng);
            Props.Candles(lights, c + rot * new Vector3(0.2f, 0f, 1.8f), new Color(1f, 0.72f, 0.4f));
            Landmark(lights, c + Vector3.up * 2.9f + rot * new Vector3(0.8f, 0f, 1.2f), new Color(1f, 0.78f, 0.5f), 8f, 5f);
        }

        private static void StatueDressing(Vector3 c, Quaternion rot, Vector3 fall, Transform lights, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var d = Detail(lights, "StatueArt", c, Quaternion.identity);
            var flag = new Color(0.62f, 0.6f, 0.57f);
            var marble = new Color(0.78f, 0.76f, 0.72f);
            for (int i = 0; i < 8; i++)
            {
                var q = rot * Quaternion.Euler(0f, i * 45f + 22.5f, 0f);
                bool heaved = i % 3 == 1;
                PropKit.Block(d, "Dais", new Vector3(1.2f, 0.1f, 0.62f), Mat.StoneWall, flag * (0.92f + (i % 2) * 0.08f), q * Vector3.forward * 1.72f + Vector3.up * (heaved ? 0.09f : 0.05f), (q * Quaternion.Euler(heaved ? 7f : 0f, (R() - 0.5f) * 6f, 0f)).eulerAngles, 0.02f);
                PropKit.Crack(d, "Crack", q * Vector3.forward * 1.5f + Vector3.up * 0.101f, 0.5f, i * 45f + 70f, i);
            }
            for (int i = 0; i < 7; i++)
            {
                float a = R() * Mathf.PI * 2f, r = 1.0f + R() * 1.3f;
                PropKit.Put(d, "Shard", PropKit.Rock(i + 2, 0.3f), Mat.Marble, marble * (0.9f + R() * 0.15f), new Vector3(Mathf.Cos(a) * r, 0.06f, Mathf.Sin(a) * r), new Vector3(R() * 40f, R() * 360f, 0f), new Vector3(0.32f, 0.14f, 0.24f) * (0.6f + R() * 0.9f));
            }
            var side = Vector3.Cross(Vector3.up, fall).normalized;
            var plaque = -fall * 1.3f + side * 1.65f;
            PropKit.Block(d, "Plaque", new Vector3(0.7f, 0.05f, 0.42f), Mat.Gold, Bronze * 0.7f, plaque + Vector3.up * 0.12f, (Quaternion.LookRotation(side) * Quaternion.Euler(-12f, 0f, 0f)).eulerAngles, 0.012f);
            for (int k = 0; k < 3; k++)
                PropKit.Put(d, "Inscription", PropKit.Decal, Mat.Dark, PropKit.Soot, plaque + Vector3.up * 0.148f + Quaternion.LookRotation(side) * new Vector3(0f, k * 0.022f - 0.02f, -0.1f + k * 0.1f), (Quaternion.LookRotation(side) * Quaternion.Euler(-12f, 0f, 0f)).eulerAngles, new Vector3(0.5f - k * 0.1f, 1f, 0.025f));
            PropKit.Block(d, "PlaqueStone", new Vector3(0.8f, 0.14f, 0.5f), Mat.StoneWall, flag, plaque + Vector3.up * 0.05f, Quaternion.LookRotation(side).eulerAngles, 0.02f);
            var wreath = plaque + side * 0.6f + fall * 0.3f;
            PropKit.Put(d, "Wreath", ItemKit.Torus(0.24f, 0.05f, 14, 4), Mat.Cloth, new Color(0.2f, 0.24f, 0.14f), wreath + Vector3.up * 0.05f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                PropKit.Put(d, "Leaf", PropKit.Rock(i, 0.2f), Mat.Cloth, new Color(0.24f, 0.28f, 0.15f) * (0.8f + (i % 3) * 0.12f), wreath + new Vector3(Mathf.Cos(a) * 0.24f, 0.08f, Mathf.Sin(a) * 0.24f), new Vector3(0f, i * 30f, 30f), new Vector3(0.12f, 0.03f, 0.06f));
            }
            Props.Candles(lights, c + (-fall * 1.1f - side * 1.7f), new Color(1f, 0.72f, 0.42f));
            MeshKit.MergeParts(d);
        }

        private static void Well(Vector3 c, Quaternion rot, MeshKit.Batcher b, Transform lights)
        {
            b.Add(MeshKit.Lathe("roomWell", new[] { new Vector2(1.3f, 0f), new Vector2(1.3f, 1.05f), new Vector2(1.0f, 1.05f), new Vector2(1.0f, 0.1f) }, 16, true), Tinted(Mat.StoneWall, new Color(0.22f, 0.21f, 0.2f)), Matrix4x4.TRS(c, rot, Vector3.one));
            b.Add(MeshKit.Cylinder(1.0f, 1.0f, 0.02f, 16), Mat.Dark, Matrix4x4.TRS(c + Vector3.up * 0.6f, Quaternion.identity, Vector3.one));
            var d = Detail(lights, "WellArt", c, rot);
            var stone = new Color(0.66f, 0.64f, 0.6f);
            for (int course = 0; course < 3; course++)
                for (int i = 0; i < 14; i++)
                {
                    float a = (i + (course % 2) * 0.5f) * 360f / 14f;
                    var q = Quaternion.Euler(0f, a, 0f);
                    PropKit.Block(d, "Ashlar", new Vector3(0.49f, 0.33f, 0.38f), Mat.StoneWall, stone * (0.86f + ((i * 7 + course * 3) % 5) * 0.05f), q * new Vector3(0f, 0.17f + course * 0.35f, 1.15f), q.eulerAngles, 0.03f);
                }
            for (int i = 0; i < 12; i++)
            {
                var q = Quaternion.Euler(0f, i * 30f + 8f, 0f);
                PropKit.Block(d, "Coping", new Vector3(0.62f, 0.12f, 0.52f), Mat.StoneWall, stone * (1.02f + (i % 3) * 0.04f), q * new Vector3(0f, 1.11f, 1.15f), q.eulerAngles, 0.03f);
            }
            PropKit.Glow(d, "Water", PropKit.Puddle(0.98f, 3, 0.004f, 20), new Color(0.16f, 0.3f, 0.5f) * 0.35f, Vector3.up * 0.625f);
            var oak = OldOak;
            var iron = PropKit.DarkIron * 1.35f;
            foreach (float s in new[] { -1f, 1f })
            {
                var foot = new Vector3(s * 1.15f, 1.17f, 0f);
                PropKit.Block(d, "Post", new Vector3(0.18f, 1.45f, 0.18f), Mat.Wood, PropKit.Grain(oak, s > 0 ? 2 : 5), foot + Vector3.up * 0.725f, default, 0.02f);
                foreach (float z in new[] { -1f, 1f })
                    PropKit.Bar(d, "Strut", foot + new Vector3(0f, 0.02f, z * 0.42f), foot + new Vector3(0f, 0.75f, z * 0.06f), 0.09f, Mat.Wood, oak * 0.9f);
                PropKit.Strap(d, "PostIron", foot + new Vector3(-s * 0.092f, 0.62f, -0.07f), foot + new Vector3(-s * 0.092f, 0.62f, 0.07f), new Vector3(-s, 0f, 0f), 0.06f, 0.01f, iron, 1);
            }
            PropKit.Block(d, "Ridge", new Vector3(2.8f, 0.14f, 0.14f), Mat.Wood, oak * 1.05f, new Vector3(0f, 2.66f, 0f), default, 0.02f);
            foreach (float s in new[] { -1f, 1f })
            {
                var roof = Quaternion.Euler(s * 38f, 0f, 0f);
                PropKit.Planks(d, "Shingle", new Vector3(0f, 2.66f, 0f) + roof * new Vector3(0f, 0.02f, s * 0.52f), new Vector2(2.8f, 1.1f), 0.035f, 5, false, roof * Quaternion.Euler(90f, 0f, 0f), oak * 0.85f, s > 0 ? 3 : 8, 0.012f);
            }
            var axle = new Vector3(0f, 1.95f, 0f);
            PropKit.Put(d, "Axle", MeshKit.Cylinder(0.04f, 0.04f, 2.5f, 8), Mat.Steel, iron, axle + Vector3.left * 1.25f, new Vector3(0f, 0f, -90f));
            PropKit.Put(d, "Drum", MeshKit.Cylinder(0.13f, 0.13f, 1.2f, 10), Mat.Wood, oak * 1.1f, axle + Vector3.left * 0.6f, new Vector3(0f, 0f, -90f));
            for (int k = 0; k < 6; k++)
                PropKit.Put(d, "Rope", ItemKit.Torus(0.15f, 0.022f, 12, 3), Mat.Cloth, new Color(0.55f, 0.46f, 0.3f), axle + new Vector3(-0.15f + k * 0.05f, 0f, 0f), new Vector3(0f, 0f, 90f));
            var crank = axle + Vector3.right * 1.25f;
            PropKit.Bar(d, "Crank", crank, crank + new Vector3(0f, -0.34f, 0f), 0.04f, Mat.Steel, iron);
            PropKit.Put(d, "Grip", MeshKit.Cylinder(0.03f, 0.03f, 0.15f, 8), Mat.Wood, oak * 1.2f, crank + new Vector3(0f, -0.34f, 0f), new Vector3(0f, 0f, -90f));
            var bucketAt = new Vector3(0.1f, 0.82f, 0f);
            PropKit.Bar(d, "Line", axle + new Vector3(0.1f, -0.15f, 0f), bucketAt + Vector3.up * 0.4f, 0.025f, Mat.Cloth, new Color(0.55f, 0.46f, 0.3f));
            var bucket = MeshKit.Lathe("wellBucket", new[] { new Vector2(0f, 0f), new Vector2(0.15f, 0f), new Vector2(0.18f, 0.3f), new Vector2(0.165f, 0.3f), new Vector2(0.135f, 0.03f), new Vector2(0f, 0.03f) }, 12);
            PropKit.Put(d, "Bucket", bucket, Mat.Wood, oak * 1.05f, bucketAt);
            foreach (float y in new[] { 0.06f, 0.25f }) PropKit.Put(d, "Hoop", ItemKit.Torus(0.155f + y * 0.1f, 0.01f, 12, 3), Mat.Steel, iron, bucketAt + Vector3.up * y);
            PropKit.Put(d, "Bail", ItemKit.Torus(0.17f, 0.008f, 10, 3, 180f), Mat.Steel, iron, bucketAt + Vector3.up * 0.3f, Quaternion.LookRotation(Vector3.right, Vector3.forward).eulerAngles);
            var spare = Quaternion.Euler(0f, 130f, 0f) * new Vector3(0f, 1.17f, 1.12f);
            PropKit.Put(d, "Bucket", bucket, Mat.Wood, oak * 0.95f, spare, new Vector3(0f, 0f, 8f));
            PropKit.Put(d, "Hoop", ItemKit.Torus(0.16f, 0.01f, 12, 3), Mat.Steel, iron, spare + Vector3.up * 0.08f, new Vector3(0f, 0f, 8f));
            MeshKit.MergeParts(d);
            Landmark(lights, c + Vector3.up * 0.5f, new Color(0.45f, 0.65f, 1f), 4.5f, 3f);
            Landmark(lights, c + Vector3.up * 2.9f, new Color(0.9f, 0.85f, 0.75f), 7f, 3.5f);
        }
    }
}
