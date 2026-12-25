using Deepbound.Art;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class Pendulum : MonoBehaviour
    {
        public const float Period = 3.2f, MaxAngle = 58f, HitRadius = 1.35f;

        private Vector3 pivot, axis;
        private float arm;
        private int index;
        private DungeonLayout.Room room;
        private Transform swing;

        public static double Clock => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening ? NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;

        public static float Angle(int index, double time) => MaxAngle * Mathf.Sin((float)(time * 2.0 * Mathf.PI / Period) + index * 1.7f);

        public static float PeriodOf(DungeonLayout.Room room) => 2.6f + ((room.DecorSeed >> 4) % 7) * 0.2f;
        public static float PhaseOf(DungeonLayout.Room room, int index)
        {
            switch ((room.DecorSeed >> 8) % 3)
            {
                case 0: return index * 0.9f;
                case 1: return index * Mathf.PI;
                default:
                {
                    uint h = (uint)room.DecorSeed ^ (uint)(index * 2654435761u);
                    h ^= h >> 15; h *= 0x2c1b3c6d; h ^= h >> 12;
                    return (h & 1023) / 1023f * Mathf.PI * 2f;
                }
            }
        }
        public static float Angle(DungeonLayout.Room room, int index, double time) => MaxAngle * Mathf.Sin((float)(time * 2.0 * Mathf.PI / PeriodOf(room)) + PhaseOf(room, index));

        public static void Geometry(DungeonLayout.Room room, int index, out Vector3 pivot, out Vector3 axis, out float arm)
        {
            var spot = room.FeatureSpots[index];
            pivot = new Vector3(spot.x, room.Height - 0.8f, spot.z);

            axis = DungeonLayout.PendulumsAlongX(room) ? Vector3.right : Vector3.forward;
            arm = room.Height - 0.8f - 1.1f;
        }

        public static Vector3 BladeCenter(DungeonLayout.Room room, int index, double time)
        {
            Geometry(room, index, out var pivot, out var axis, out float arm);
            return pivot + Quaternion.AngleAxis(Angle(room, index, time), axis) * Vector3.down * arm;
        }

        public static Vector3 SwingDirection(DungeonLayout.Room room, int index, double time)
        {
            Geometry(room, index, out _, out var axis, out _);
            float a0 = Angle(room, index, time), a1 = Angle(room, index, time + 0.02);
            var across = Vector3.Cross(axis, Vector3.up).normalized;
            return across * Mathf.Sign(a1 - a0) * (axis == Vector3.right ? -1f : 1f);
        }

        public static void Build(Transform parent, DungeonLayout.Room room, int index)
        {
            Geometry(room, index, out var pivot, out var axis, out float arm);
            var go = new GameObject("Pendulum" + index);
            go.transform.SetParent(parent, false);
            go.transform.position = pivot;
            var p = go.AddComponent<Pendulum>();
            p.pivot = pivot;
            p.room = room;
            p.axis = axis;
            p.arm = arm;
            p.index = index;
            p.swing = MeshKit.Pivot(go.transform, "Swing", Vector3.zero);

            var across = Vector3.Cross(axis, Vector3.up).normalized;
            var iron = new Color(0.42f, 0.4f, 0.4f);
            var axle = Quaternion.LookRotation(axis, Vector3.up).eulerAngles;
            PropKit.Put(p.swing, "Hub", ItemKit.Tube(0.17f, 0.17f, 0.5f, 10), Mat.Steel, iron * 0.8f, -axis * 0.25f, Quaternion.FromToRotation(Vector3.up, axis).eulerAngles);
            foreach (float s in new[] { -0.27f, 0.23f })
                PropKit.Put(p.swing, "Flange", ItemKit.Tube(0.24f, 0.24f, 0.04f, 12), Mat.Steel, iron * 0.7f, axis * s, Quaternion.FromToRotation(Vector3.up, axis).eulerAngles);
            for (int k = 0; k < 6; k++)
            {
                var spoke = Quaternion.AngleAxis(k * 60f, axis) * Vector3.Cross(axis, Vector3.up).normalized;
                PropKit.RivetAt(p.swing, "Bolt", axis * 0.27f + spoke * 0.18f, axis, 0.025f, iron * 1.2f);
            }
            PropKit.Put(p.swing, "Rod", PropKit.Bevel(new Vector3(0.1f, arm - 0.3f, 0.1f), 0.02f), Mat.Steel, iron, Vector3.down * (arm - 0.3f) / 2f, axle);
            foreach (float y in new[] { 0.6f, arm * 0.5f })
                PropKit.Put(p.swing, "Band", PropKit.Bevel(new Vector3(0.15f, 0.08f, 0.15f), 0.015f), Mat.Steel, iron * 0.75f, Vector3.down * y, axle);
            PropKit.Put(p.swing, "Collar", PropKit.Bevel(new Vector3(0.3f, 0.34f, 0.18f), 0.03f), Mat.Steel, iron * 0.85f, Vector3.down * (arm - 0.45f), Quaternion.LookRotation(axis, Vector3.up).eulerAngles);
            foreach (float s in new[] { -1f, 1f })
                foreach (float y in new[] { -0.1f, 0.1f })
                    foreach (float x in new[] { -0.08f, 0.08f })
                        PropKit.RivetAt(p.swing, "CollarRivet", Vector3.down * (arm - 0.45f + y) + across * x + axis * s * 0.09f, axis * s, 0.022f, iron * 1.2f);
            const float radius = 1.57f, half = 44.5f;
            var hub = Vector3.down * (arm + 0.15f - radius);
            var plane = Quaternion.LookRotation(across, Vector3.up).eulerAngles;
            PropKit.Put(p.swing, "Blade", PropKit.Arc(radius - 0.14f, radius + 0.17f, 180f - half, 180f + half, 0.06f, 14), Mat.Steel, iron * 1.1f, hub, plane);
            PropKit.Put(p.swing, "Bevel", PropKit.Arc(radius + 0.16f, radius + 0.215f, 180f - half + 1f, 180f + half - 1f, 0.025f, 14), Mat.Steel, iron * 1.45f, hub, plane);
            foreach (float s in new[] { -1f, 1f })
                PropKit.Put(p.swing, "Spine", PropKit.Arc(radius - 0.14f, radius - 0.06f, 180f - half, 180f + half, 0.025f, 14), Mat.Steel, iron * 0.7f, hub + axis * s * 0.035f, plane);
            var edge = MeshKit.Part(p.swing, "Edge", PropKit.Arc(radius + 0.2f, radius + 0.222f, 180f - half + 2f, 180f + half - 2f, 0.02f, 14), Mat.Glow, hub, plane);
            ArtLibrary.SetGlow(edge.GetComponent<Renderer>(), new Color(1f, 0.35f, 0.2f) * 0.6f);
            edge.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MeshKit.MergeParts(p.swing);
        }

        private float lastWhoosh;

        private void Update()
        {
            double t = Clock;
            float a = room != null ? Angle(room, index, t) : Angle(index, t);
            swing.localRotation = Quaternion.AngleAxis(a, axis);

            if (Mathf.Abs(a) < 8f && Time.time - lastWhoosh > (room != null ? PeriodOf(room) : Period) * 0.4f)
            {
                lastWhoosh = Time.time;
                var cam = Art.ViewCamera.Current;
                if (cam != null && Vector3.Distance(cam.transform.position, pivot) < 22f)
                    Sfx.Play(Sound.Swing, pivot + Vector3.down * arm, 0.5f, 0.55f);
            }
        }
    }
}
