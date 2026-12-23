using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private const float LineupSpacing = 2.4f;

        private IEnumerator LineupShots(string dir)
        {
            var stage = new GameObject("LineupStage").transform;
            stage.position = new Vector3(0f, 600f, 0f);
            var floor = MeshKit.Part(stage, "Floor", MeshKit.Box(new Vector3(40f, 0.2f, 20f)), Mat.Dark, new Vector3(0f, -0.1f, 0f));
            ArtLibrary.Tint(floor.GetComponent<Renderer>(), new Color(0.32f, 0.3f, 0.28f));
            var back = MeshKit.Part(stage, "Backdrop", MeshKit.Box(new Vector3(40f, 12f, 0.2f)), Mat.Dark, new Vector3(0f, 6f, -3f));
            ArtLibrary.Tint(back.GetComponent<Renderer>(), new Color(0.2f, 0.2f, 0.22f));

            Light AddLight(string name, Vector3 at, float intensity, Color color, float range)
            {
                var l = new GameObject(name).AddComponent<Light>();
                l.transform.SetParent(stage, false);
                l.transform.localPosition = at;
                l.type = LightType.Point;
                l.range = range;
                l.intensity = intensity;
                l.color = color;
                l.shadows = LightShadows.Soft;
                return l;
            }

            var key = AddLight("Key", new Vector3(3f, 4.5f, 5f), 4f, new Color(1f, 0.93f, 0.82f), 22f);
            var fill = AddLight("Fill", new Vector3(-5f, 2.5f, 4f), 1.6f, new Color(0.7f, 0.78f, 1f), 18f);
            fill.shadows = LightShadows.None;
            var rim = AddLight("Rim", new Vector3(0f, 4f, -2.5f), 2.5f, new Color(0.9f, 0.85f, 1f), 14f);
            rim.shadows = LightShadows.None;

            var cam = new GameObject("LineupCam").AddComponent<Camera>();
            cam.depth = 60f;
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.09f);
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;

            var cl = System.Environment.GetCommandLineArgs();
            int only = System.Array.IndexOf(cl, "-linekinds");
            var wanted = only >= 0 && only + 1 < cl.Length ? new HashSet<string>(cl[only + 1].Split(',')) : null;
            var kinds = new List<CharacterArt.SkeletonKind>();
            foreach (CharacterArt.SkeletonKind k in System.Enum.GetValues(typeof(CharacterArt.SkeletonKind)))
                if (k != CharacterArt.SkeletonKind.Warrior && (wanted == null || wanted.Contains(k.ToString()))) kinds.Add(k);

            for (int start = 0; start < kinds.Count; start += 3)
            {
                var row = new List<CharacterArt.SkeletonKind> { CharacterArt.SkeletonKind.Warrior };
                for (int i = start; i < Mathf.Min(start + 3, kinds.Count); i++) row.Add(kinds[i]);
                var models = new List<GameObject>();
                float width = (row.Count - 1) * LineupSpacing;
                float tallest = 2f;
                for (int i = 0; i < row.Count; i++)
                {
                    var holder = new GameObject("Model_" + row[i]);
                    holder.transform.SetParent(stage, false);
                    holder.transform.localPosition = new Vector3(-width / 2f + i * LineupSpacing, 0f, 0f);
                    CharacterArt.BuildSkeleton(holder.transform, row[i]).Gait = HumanoidRig.GaitFor(row[i]);
                    foreach (var r in holder.GetComponentsInChildren<Renderer>())
                        if (!(r is ParticleSystemRenderer)) tallest = Mathf.Max(tallest, r.bounds.max.y - stage.position.y);
                    models.Add(holder);
                }
                string label = string.Join("_", row.ConvertAll(k => k.ToString()).ToArray(), 1, row.Count - 1);
                float dist = Mathf.Max(width * 1.35f, tallest * 2.4f) + 2f;
                var focus = stage.position + Vector3.up * tallest * 0.5f;
                var from = focus + Vector3.forward * dist + Vector3.up * 0.6f;
                foreach (var (yaw, tag) in new[] { (0f, "front"), (35f, "quarter"), (90f, "side") })
                {
                    foreach (var m in models) m.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(focus - from));
                    cam.enabled = true;
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot(dir, "lineup_" + label + "_" + tag);
                }
                cam.enabled = false;
                foreach (var m in models) Object.Destroy(m);
                yield return null;
            }

            RenderSettings.fog = fog;
            Object.Destroy(cam.gameObject);
            Object.Destroy(stage.gameObject);
        }
    }
}
