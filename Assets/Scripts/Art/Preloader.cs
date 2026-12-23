using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.Art
{
    public class Preloader : MonoBehaviour
    {
        private const float FrameBudgetMs = 6f;
        private const int PuffStock = 240;
        private static readonly Vector3 Stage = new Vector3(0f, -400f, 0f);

        public static bool Done { get; private set; }

        private Camera cam;
        private RenderTexture target;
        private Transform root;
        private readonly Stopwatch frame = new Stopwatch();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isBatchMode) { Done = true; return; }
            var go = new GameObject("Preloader");
            DontDestroyOnLoad(go);
            go.AddComponent<Preloader>();
        }

        private IEnumerator Start()
        {
            var total = Stopwatch.StartNew();
            root = new GameObject("PreloadStage").transform;
            root.SetParent(transform, false);
            root.position = Stage;
            BuildCamera();

            frame.Restart();
            int clips = 0;
            foreach (Sound s in System.Enum.GetValues(typeof(Sound)))
            {
                clips += Sfx.Preload(s);
                if (OverBudget()) { yield return null; frame.Restart(); }
            }

            var mats = new List<Material>(Resources.LoadAll<Material>("Materials"));
            mats.AddRange(Resources.LoadAll<Material>("Materials/Models"));
            yield return DrawMaterials(mats);

            int rigs = 0;
            foreach (CharacterArt.SkeletonKind kind in System.Enum.GetValues(typeof(CharacterArt.SkeletonKind)))
            {
                var holder = new GameObject("Rig_" + kind).transform;
                holder.SetParent(root, false);
                holder.localPosition = new Vector3(0f, 0f, 4f);
                CharacterArt.BuildSkeleton(holder, kind);
                rigs++;
                yield return null;
                Destroy(holder.gameObject);
            }

            Vfx.Prewarm(PuffStock, Stage);
            yield return null;

            Destroy(cam.gameObject);
            target.Release();
            Destroy(target);
            Destroy(root.gameObject);
            Done = true;
            UnityEngine.Debug.Log("[Preload] " + clips + " clips, " + mats.Count + " materials, " + rigs + " rigs, " + PuffStock + " puffs in " + total.ElapsedMilliseconds + " ms");
            Destroy(gameObject);
        }

        private bool OverBudget() => frame.Elapsed.TotalMilliseconds > FrameBudgetMs;

        private void BuildCamera()
        {
            target = new RenderTexture(128, 128, 24) { name = "PreloadTarget" };
            var go = new GameObject("PreloadCamera");
            go.transform.SetParent(root, false);
            go.transform.localPosition = Vector3.zero;
            cam = go.AddComponent<Camera>();
            cam.targetTexture = target;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f;
            cam.fieldOfView = 70f;
            cam.depth = -50f;

            var key = new GameObject("PreloadLight").AddComponent<Light>();
            key.transform.SetParent(root, false);
            key.transform.localPosition = new Vector3(0f, 2f, 2f);
            key.type = LightType.Point;
            key.range = 12f;
            key.intensity = 2f;
            key.shadows = LightShadows.Hard;
        }

        private IEnumerator DrawMaterials(List<Material> mats)
        {
            var quad = MeshKit.Box(new Vector3(0.4f, 0.4f, 0.4f));
            const int perRow = 12;
            var batch = new List<GameObject>();
            for (int i = 0; i < mats.Count; i++)
            {
                if (mats[i] == null) continue;
                var go = new GameObject("Warm_" + mats[i].name);
                go.transform.SetParent(root, false);
                go.transform.localPosition = new Vector3((i % perRow - perRow * 0.5f) * 0.45f, (i / perRow % 6 - 3f) * 0.45f, 6f);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mats[i];
                r.shadowCastingMode = ShadowCastingMode.On;
                batch.Add(go);
                if (batch.Count >= perRow * 6)
                {
                    yield return null;
                    yield return null;
                    foreach (var b in batch) Destroy(b);
                    batch.Clear();
                }
            }
            yield return null;
            yield return null;
            foreach (var b in batch) Destroy(b);
        }
    }
}
