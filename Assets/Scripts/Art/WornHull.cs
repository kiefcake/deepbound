using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public sealed class WornHull
    {
        public const float Row = 0.02f;
        private const float Bottom = -0.7f, Col = 5f, Spacing = 0.015f, Fallback = 0.12f;
        private const int Rows = 80, Cols = 72, MaxSplit = 48;

        private readonly float[] radius = new float[Rows * Cols];

        public bool BeltOnHips { get; private set; }

        public static Vector3 Out(float yaw) => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));

        public static WornHull Measure(HumanoidRig rig)
        {
            var hull = new WornHull();
            var torso = rig.Torso;
            var root = rig.Hips != null ? rig.Hips : torso;
            var skip = new HashSet<Transform>();
            foreach (var t in new[] { rig.Head, rig.ArmL, rig.ArmR }) if (t != null) skip.Add(t);
            var legs = new HashSet<Transform>();
            foreach (var t in new[] { rig.LegL, rig.LegR }) if (t != null) legs.Add(t);
            var toTorso = torso.worldToLocalMatrix;
            float torsoWaist = 0f, hipsWaist = 0f;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                if (mesh == null || !mesh.isReadable || !mf.TryGetComponent<MeshRenderer>(out var mr) || !mr.enabled) continue;
                if (!Source(mf.transform, root, torso, skip, legs, out bool fromTorso)) continue;
                var m = toTorso * mf.transform.localToWorldMatrix;
                mesh.GetVertices(verts);
                for (int i = 0; i < verts.Count; i++) verts[i] = m.MultiplyPoint3x4(verts[i]);
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                    mesh.GetTriangles(tris, s);
                    for (int i = 0; i + 2 < tris.Count; i += 3)
                    {
                        float waist = hull.Fill(verts[tris[i]], verts[tris[i + 1]], verts[tris[i + 2]]);
                        if (fromTorso) torsoWaist = Mathf.Max(torsoWaist, waist);
                        else hipsWaist = Mathf.Max(hipsWaist, waist);
                    }
                }
            }
            hull.BeltOnHips = rig.Hips != null && rig.Hips != torso && hipsWaist > 0f && hipsWaist >= torsoWaist - 0.005f;
            return hull;
        }

        private static bool Source(Transform t, Transform root, Transform torso, HashSet<Transform> skip, HashSet<Transform> legs, out bool fromTorso)
        {
            fromTorso = false;
            bool leg = false;
            for (var p = t; p != null && p != root; p = p.parent)
            {
                if (skip.Contains(p) || p.name == "Trinket" || p.name.StartsWith("Worn")) return false;
                if (legs.Contains(p)) leg = true;
                if (p == torso) fromTorso = true;
            }
            if (leg) fromTorso = false;
            return true;
        }

        private float Fill(Vector3 a, Vector3 b, Vector3 c)
        {
            float edge = Mathf.Max((b - a).magnitude, (c - a).magnitude, (c - b).magnitude);
            int n = Mathf.Clamp(Mathf.CeilToInt(edge / Spacing), 1, MaxSplit);
            float waist = 0f;
            var ab = (b - a) / n;
            var ac = (c - a) / n;
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= n - i; j++)
                {
                    var p = a + ab * i + ac * j;
                    float r = Mathf.Sqrt(p.x * p.x + p.z * p.z);
                    if (r < 0.0001f) continue;
                    int row = Mathf.FloorToInt((p.y - Bottom) / Row);
                    if (row < 0 || row >= Rows) continue;
                    int col = Mathf.FloorToInt((Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg + 360f) / Col) % Cols;
                    int k = row * Cols + col;
                    if (r > radius[k]) radius[k] = r;
                    if (p.y > -0.03f && p.y < 0.09f && p.z > 0f) waist = Mathf.Max(waist, r);
                }
            return waist;
        }

        public float Radius(float yaw, float y0, float y1, float half)
        {
            int r0 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(y0, y1) - Bottom) / Row), 0, Rows - 1);
            int r1 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Max(y0, y1) - Bottom) / Row), 0, Rows - 1);
            int c0 = Mathf.FloorToInt((yaw - half + 720f) / Col), c1 = Mathf.FloorToInt((yaw + half + 720f) / Col);
            float best = 0f;
            for (int row = r0; row <= r1; row++)
                for (int c = c0; c <= c1; c++)
                    best = Mathf.Max(best, radius[row * Cols + c % Cols]);
            return best > 0f ? best : Fallback;
        }

        public Vector3 Surface(float yaw, float y, float lift, float half = 4f) => Out(yaw) * (Radius(yaw, y - Row * 0.5f, y + Row * 0.5f, half) + lift) + Vector3.up * y;

        public List<Vector3> Path(float yaw0, float y0, float yaw1, float y1, int steps, float lift, float half = 4f)
        {
            var raw = new float[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float yaw = Mathf.Lerp(yaw0, yaw1, t), y = Mathf.Lerp(y0, y1, t);
                raw[i] = Radius(yaw, y - Row * 0.5f, y + Row * 0.5f, half);
            }
            var path = new List<Vector3>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float smooth = (raw[Mathf.Max(0, i - 1)] + raw[i] * 2f + raw[Mathf.Min(steps, i + 1)]) * 0.25f;
                path.Add(Out(Mathf.Lerp(yaw0, yaw1, t)) * (Mathf.Max(raw[i], smooth) + lift) + Vector3.up * Mathf.Lerp(y0, y1, t));
            }
            return path;
        }

        public void Place(float yaw, float top, float above, float height, float width, float lift, out Vector3 at, out Quaternion rot)
        {
            const int Samples = 8;
            float half = Mathf.Atan2(width * 0.5f, Radius(yaw, top - height, top, 3f)) * Mathf.Rad2Deg + 2f;
            var need = new float[Samples + 1];
            for (int k = 0; k <= Samples; k++)
            {
                float y = top + above - (height + above) * k / Samples;
                need[k] = Radius(yaw, y - Row * 0.5f, y + Row * 0.5f, half) + lift;
            }
            float rTop = 0f, rBot = 0f;
            for (int k = 0; k <= Samples; k++)
            {
                if (k <= Samples / 2) rTop = Mathf.Max(rTop, need[k]);
                if (k >= Samples / 2) rBot = Mathf.Max(rBot, need[k]);
            }
            float span = height + above;
            rBot = Mathf.Clamp(rBot, rTop - span * 0.3f, rTop + span * 0.55f);
            float push = 0f;
            for (int k = 0; k <= Samples; k++) push = Mathf.Max(push, need[k] - Mathf.Lerp(rTop, rBot, k / (float)Samples));
            rTop += push;
            rBot += push;
            var o = Out(yaw);
            float slope = (rBot - rTop) / span;
            at = o * (rTop + slope * above) + Vector3.up * top;
            var up = (o * -slope + Vector3.up).normalized;
            rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(o, up).normalized, up);
        }
    }
}
