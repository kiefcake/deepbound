using System.Collections.Generic;
using Deepbound.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.Art
{
    // Pattern shots come by the dozen, so each is one or two unlit meshes with no light or trail, and is reused when it lands.
    public static class PatternShotArt
    {
        private const float BladeSpin = 720f;
        private static readonly Dictionary<ProjectileKind, Stack<Transform>> Pool = new Dictionary<ProjectileKind, Stack<Transform>>();

        public static int Built { get; private set; }

        public static bool Draws(ProjectileKind kind) => kind >= ProjectileKind.Hail && kind <= ProjectileKind.Skim;

        public static Transform Take(ProjectileKind kind)
        {
            if (Pool.TryGetValue(kind, out var idle))
                while (idle.Count > 0)
                {
                    var shot = idle.Pop();
                    if (shot == null) continue;
                    shot.localScale = Vector3.one;
                    shot.gameObject.SetActive(true);
                    return shot;
                }
            Built++;
            return Build(kind);
        }

        public static void Return(ProjectileKind kind, Transform shot)
        {
            if (shot == null) return;
            shot.gameObject.SetActive(false);
            if (!Pool.TryGetValue(kind, out var idle)) Pool[kind] = idle = new Stack<Transform>();
            idle.Push(shot);
        }

        private static Transform Build(ProjectileKind kind)
        {
            var root = new GameObject(kind.ToString()).transform;
            var red = Arrows.HostileColor(kind);
            Lit(root, Shape(kind), red * 0.8f);
            if (kind == ProjectileKind.Seeker)
                MeshKit.Part(root, "Sockets", Sockets(), Mat.Dark, Vector3.zero).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            else if (kind == ProjectileKind.Skim) root.GetChild(0).gameObject.AddComponent<Spin>().DegreesPerSecond = BladeSpin;
            return root;
        }

        private static void Lit(Transform root, Mesh mesh, Color glow) => BeastKit.Lit(root, "Shot", mesh, glow, Vector3.zero);

        private static Mesh Shape(ProjectileKind kind) => kind switch
        {
            ProjectileKind.Hail => Caltrop(),
            ProjectileKind.Keen => Crescent(),
            ProjectileKind.Seeker => Skull(),
            ProjectileKind.Needle => Spike(),
            ProjectileKind.Bile => Glob(),
            _ => Blade(),
        };

        private static Mesh Caltrop()
        {
            var spar = BeastKit.Egg(new Vector3(0.075f, 0.075f, 0.27f), 4, 2);
            return BeastKit.Combine("patternHail", (spar, Matrix4x4.Rotate(Quaternion.Euler(20f, 15f, 0f))),
                (spar, Matrix4x4.Rotate(Quaternion.Euler(15f, 100f, 0f))), (spar, Matrix4x4.Rotate(Quaternion.Euler(80f, 40f, 0f))));
        }

        private static Mesh Crescent()
        {
            const int steps = 9;
            var outline = new Vector2[steps * 2];
            for (int i = 0; i < steps; i++)
            {
                float a = Mathf.Lerp(-80f, 80f, i / (steps - 1f)) * Mathf.Deg2Rad, thick = 0.02f + 0.13f * Mathf.Cos(a);
                outline[i] = new Vector2(Mathf.Sin(a) * 0.42f, Mathf.Cos(a) * 0.42f - 0.25f);
                outline[steps * 2 - 1 - i] = new Vector2(Mathf.Sin(a) * 0.4f, Mathf.Cos(a) * 0.42f - 0.25f - thick);
            }
            return BeastKit.Combine("patternKeen", (BeastKit.Extrude("patternKeenFlat", outline, 0.07f, 0.02f), Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f))));
        }

        private static Mesh Skull() => BeastKit.Combine("patternSeeker",
            (BeastKit.Egg(new Vector3(0.17f, 0.18f, 0.2f), 10, 7), Matrix4x4.Translate(new Vector3(0f, 0.06f, 0f))),
            (MeshKit.Box(new Vector3(0.17f, 0.1f, 0.14f)), Matrix4x4.TRS(new Vector3(0f, -0.13f, 0.1f), Quaternion.Euler(18f, 0f, 0f), Vector3.one)),
            (BeastKit.Horn(0.34f, 0.05f, 60f, 0f, 0), Matrix4x4.TRS(new Vector3(0.12f, 0.14f, -0.04f), Quaternion.Euler(-60f, 25f, 0f), Vector3.one)),
            (BeastKit.Horn(0.34f, 0.05f, 60f, 0f, 0), Matrix4x4.TRS(new Vector3(-0.12f, 0.14f, -0.04f), Quaternion.Euler(-60f, -25f, 0f), Vector3.one)));

        private static Mesh Sockets()
        {
            var hole = BeastKit.Egg(new Vector3(0.05f, 0.055f, 0.04f), 8, 5);
            return BeastKit.Combine("patternSeekerEyes", (hole, Matrix4x4.Translate(new Vector3(0.075f, 0.07f, 0.17f))), (hole, Matrix4x4.Translate(new Vector3(-0.075f, 0.07f, 0.17f))),
                (MeshKit.Box(new Vector3(0.13f, 0.02f, 0.03f)), Matrix4x4.TRS(new Vector3(0f, -0.1f, 0.17f), Quaternion.Euler(18f, 0f, 0f), Vector3.one)));
        }

        private static Mesh Spike() => BeastKit.Combine("patternNeedle",
            (MeshKit.Lathe("patternNeedleRod", new[] { new Vector2(0f, -0.55f), new Vector2(0.035f, -0.35f), new Vector2(0.03f, 0.1f), new Vector2(0f, 0.55f) }, 5), Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f))),
            (ItemKit.Torus(0.075f, 0.018f, 10, 4), Matrix4x4.TRS(new Vector3(0f, 0f, -0.35f), Quaternion.Euler(90f, 0f, 0f), Vector3.one)));

        private static Mesh Glob()
        {
            var drop = BeastKit.Blob("patternBileDrop", new Vector3(0.17f, 0.17f, 0.17f), 9, 7, p => p.z < 0f ? new Vector3(p.x * (1f + p.z * 3f), p.y * (1f + p.z * 3f), p.z * 1.9f) : p);
            return BeastKit.Combine("patternBile", (drop, Matrix4x4.identity),
                (drop, Matrix4x4.TRS(new Vector3(0.1f, -0.1f, -0.26f), Quaternion.identity, Vector3.one * 0.45f)),
                (drop, Matrix4x4.TRS(new Vector3(-0.09f, 0.05f, -0.36f), Quaternion.identity, Vector3.one * 0.32f)));
        }

        private static Mesh Blade()
        {
            const int points = 4;
            var outline = new Vector2[points * 3];
            for (int i = 0; i < points; i++)
            {
                float a = i * 360f / points;
                outline[i * 3] = Turn(a, 0.12f);
                outline[i * 3 + 1] = Turn(a + 38f, 0.4f);
                outline[i * 3 + 2] = Turn(a + 62f, 0.17f);
            }
            return BeastKit.Combine("patternSkim", (BeastKit.Extrude("patternSkimFlat", outline, 0.05f, 0.018f), Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f))));
        }

        private static Vector2 Turn(float degrees, float radius) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * radius;
    }
}
