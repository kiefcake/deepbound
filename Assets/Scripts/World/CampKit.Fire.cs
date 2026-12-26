using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class CampKit
    {
        public static Torch Campfire(Transform parent, Vector3 floor, Color fire)
        {
            var root = MeshKit.Pivot(parent, "Bonfire", Vector3.zero);
            root.position = floor;
            var put = Into(root, "Part");
            put(PropKit.Puddle(1.12f, 4, 0.05f, 30), Mat.Rubble, new Color(0.3f, 0.28f, 0.27f), Vector3.up * 0.012f, Quaternion.identity);
            CoalBed(put, root, Vector3.up * 0.09f, new Vector2(0.5f, 0.5f), 54, 9);

            var log = MeshKit.Lathe("campFireLog", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.082f, 0.006f), new Vector2(0.092f, 0.03f), new Vector2(0.086f, 0.34f), new Vector2(0.09f, 0.6f), new Vector2(0.078f, 0.68f),
            }, 14, false);
            var burnt = MeshKit.Lathe("campFireLogBurnt", new[]
            {
                new Vector2(0.079f, 0.66f), new Vector2(0.081f, 0.7f), new Vector2(0.07f, 0.84f), new Vector2(0.074f, 0.93f), new Vector2(0.045f, 1.03f), new Vector2(0f, 1.06f),
            }, 14, false);
            var char0 = new Color(0.045f, 0.04f, 0.038f);
            void Log(Vector3 foot, Vector3 dir, float spin)
            {
                var turn = Quaternion.FromToRotation(Vector3.up, dir.normalized) * Quaternion.Euler(0f, spin, 0f);
                put(log, Mat.Wood, DarkOak, foot, turn);
                put(burnt, Mat.Dark, char0, foot, turn);
            }
            for (int i = 0; i < 6; i++)
            {
                var outward = Quaternion.Euler(0f, i * 60f + (i % 2) * 11f, 0f) * Vector3.forward;
                float rise = i % 2 == 0 ? 0.62f : 0.36f;
                Log(outward * 0.84f + Vector3.up * 0.05f, -outward + Vector3.up * rise, i * 47f);
            }

            var torch = Props.Fire(root, new Vector3(0f, 0.16f, 0f), 3.5f, fire, 15f, 18f, true, 6, 5);
            var hot = PropKit.Emissive(PropKit.FirePick(fire), 1.5f);
            var deep = PropKit.Emissive(Color.Lerp(PropKit.FirePick(fire), new Color(1f, 0.18f, 0.04f), 0.6f), 1.2f);
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 90f + 25f, size = 1.7f + (i % 3) * 0.35f;
                var side = MeshKit.Pivot(root, "SideFlame", Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.3f, 0.12f, 0f), new Vector3(0f, yaw, 8f));
                side.localScale = Vector3.one * size;
                PropKit.Glow(side, "Outer", PropKit.Tongue(0.3f, 0.06f, 0.12f, 0.55f, 11, 10, 0.1f), deep, Vector3.zero);
                PropKit.Glow(side, "Inner", PropKit.Tongue(0.17f, 0.04f, -0.05f, 0.7f, 9, 9), hot, new Vector3(0.012f, 0.004f, 0f));
                side.gameObject.AddComponent<FlameLick>();
            }
            MeshKit.MergeParts(root);
            return torch;
        }
    }
}
