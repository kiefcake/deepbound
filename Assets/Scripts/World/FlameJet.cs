using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public class FlameJet : MonoBehaviour
    {
        public const float Period = 2.2f, Burn = 1.2f, Warn = 0.4f, HalfWidth = 0.75f;

        private int phase, index;
        private DungeonLayout.FlameTrap trap;
        private float chokeHeld;
        private Transform fire;
        private Transform[] tongues;
        private Light glow;
        private Renderer vents;
        private bool wasLit, wasWarn;

        public static bool Lit(int phase, double time) => Phase(phase, time) < Burn;
        public static bool Warning(int phase, double time) => Phase(phase, time) > Period - Warn;
        private static float Phase(int phase, double time) => (float)((time + phase * 1.37) % Period);

        public static void Build(Transform parent, DungeonLayout.FlameTrap trap, MeshKit.Batcher b, int index = -1)
        {
            var go = new GameObject("FlameJet");
            go.transform.SetParent(parent, false);
            go.transform.position = trap.At;
            var j = go.AddComponent<FlameJet>();
            j.phase = trap.Phase;
            j.index = index;
            j.trap = trap;

            string iron = Mat.Steel + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.3f, 0.28f, 0.27f));
            string soot = Mat.Dark + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.05f, 0.045f, 0.04f));
            string brass = Mat.Gold + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.6f, 0.44f, 0.24f));
            void Add(Mesh mesh, string mat, Vector3 at, Quaternion rot) => b.Add(mesh, mat, Matrix4x4.TRS(at, rot, Vector3.one));
            foreach (float s in new[] { -1f, 1f })
            {
                var rot = Quaternion.LookRotation(-trap.Across * s, Vector3.up);
                var c = trap.At + trap.Across * s * (DungeonLayout.CorridorWidth / 2f - 0.05f - DungeonBuilder.WallInset) + Vector3.up * 0.5f;
                Vector3 L(float x, float y, float z) => c + rot * new Vector3(x, y, z);
                Add(PropKit.Bevel(new Vector3(0.9f, 0.5f, 0.12f), 0.02f), iron, L(0f, 0f, 0f), rot);
                Add(PropKit.Bevel(new Vector3(1.02f, 0.07f, 0.22f), 0.015f), iron, L(0f, 0.28f, 0.05f), rot);
                Add(PropKit.Bevel(new Vector3(1.02f, 0.05f, 0.18f), 0.012f), iron, L(0f, -0.27f, 0.03f), rot);
                Add(MeshKit.Box(new Vector3(1.1f, 0.9f, 0.01f)), soot, L(0f, 0.75f, -0.055f), rot);
                for (int k = 0; k < 4; k++) Add(PropKit.Bevel(new Vector3(0.72f, 0.024f, 0.012f), 0.003f), soot, L(0f, 0.06f + k * 0.05f, 0.062f), rot);
                for (int k = -1; k <= 1; k++)
                {
                    Add(ItemKit.Tube(0.055f, 0.06f, 0.1f, 8), brass, L(k * 0.3f, -0.1f, 0.06f), rot * Quaternion.Euler(90f, 0f, 0f));
                    Add(MeshKit.Cylinder(0.038f, 0.038f, 0.005f, 8), soot, L(k * 0.3f, -0.1f, 0.162f), rot * Quaternion.Euler(90f, 0f, 0f));
                }
                foreach (float x in new[] { -0.4f, 0.4f })
                    foreach (float y in new[] { -0.18f, 0.18f })
                        Add(PropKit.Rivet(0.02f), iron, L(x, y, 0.06f), rot * Quaternion.Euler(90f, 0f, 0f));
            }
            var run = Vector3.Cross(trap.Across, Vector3.up).normalized;
            var grate = Quaternion.LookRotation(run, Vector3.up);
            for (int k = 0; k < 17; k++)
            {
                float t = (k / 16f - 0.5f) * (DungeonLayout.CorridorWidth - 0.5f);
                Add(PropKit.Bevel(new Vector3(0.05f, 0.03f, HalfWidth * 2f - 0.1f), 0.008f), iron, trap.At + trap.Across * t + Vector3.up * 0.045f, grate);
            }
            foreach (float s in new[] { -1f, 1f })
                Add(PropKit.Bevel(new Vector3(DungeonLayout.CorridorWidth - 0.4f, 0.04f, 0.07f), 0.01f), iron, trap.At + run * s * (HalfWidth - 0.03f) + Vector3.up * 0.05f, grate);
            j.vents = MeshKit.Part(go.transform, "VentGlow", MeshKit.Box(trap.Across.x != 0f ? new Vector3(DungeonLayout.CorridorWidth - 0.05f, 0.04f, HalfWidth * 2f) : new Vector3(HalfWidth * 2f, 0.04f, DungeonLayout.CorridorWidth - 0.05f)),
                Mat.Glow, Vector3.up * 0.02f).GetComponent<Renderer>();
            j.fire = MeshKit.Pivot(go.transform, "Fire", Vector3.zero);
            var rng = new System.Random(trap.Phase * 7919 + 3);
            var tongues = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < 9; i++)
            {
                float t = (i / 8f - 0.5f) * (DungeonLayout.CorridorWidth - 0.6f);
                var along = Vector3.Cross(trap.Across, Vector3.up) * (float)(rng.NextDouble() - 0.5) * 0.35f;
                var pivot = MeshKit.Pivot(j.fire, "Tongue" + i, trap.Across * t + along);
                float hgt = 0.9f + (float)rng.NextDouble() * 0.9f;
                var outer = MeshKit.Part(pivot, "Outer", MeshKit.Lathe("flame", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.07f, 0.05f), new Vector2(0.08f, 0.12f), new Vector2(0.04f, 0.24f), new Vector2(0f, 0.32f),
                }, 6, false), Mat.Glow, Vector3.zero, Vector3.zero, new Vector3(2.6f, hgt * 3.2f, 2.6f));
                ArtLibrary.SetGlow(outer.GetComponent<Renderer>(), new Color(1f, 0.32f, 0.06f) * 1.1f);
                outer.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var core = MeshKit.Part(pivot, "Core", MeshKit.Lathe("flameInner", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.04f, 0.04f), new Vector2(0.045f, 0.09f), new Vector2(0f, 0.18f),
                }, 6, false), Mat.Glow, Vector3.up * 0.02f, Vector3.zero, new Vector3(2.2f, hgt * 2.6f, 2.2f));
                ArtLibrary.SetGlow(core.GetComponent<Renderer>(), new Color(1f, 0.7f, 0.3f) * 1.6f);
                core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tongues.Add(pivot);
            }
            j.tongues = tongues.ToArray();
            j.glow = new GameObject("JetLight").AddComponent<Light>();
            j.glow.transform.SetParent(go.transform, false);
            j.glow.transform.localPosition = Vector3.up * 1.2f;
            j.glow.type = LightType.Point;
            j.glow.color = new Color(1f, 0.5f, 0.2f);
            j.glow.range = 7f;
            j.glow.shadows = LightShadows.None;
        }

        private void Update()
        {
            double t = Pendulum.Clock;

            bool choked = DungeonDirector.Instance != null && DungeonDirector.Instance.JetChoked(index);
            LocalChoke(choked);
            bool lit = !choked && Lit(phase, t), warn = !choked && Warning(phase, t);
            fire.gameObject.SetActive(lit);
            if (lit)
                for (int i = 0; i < tongues.Length; i++)
                    tongues[i].localScale = new Vector3(1f, 0.6f + 0.6f * Mathf.PerlinNoise(Time.time * 7f + i * 1.3f, phase), 1f);
            glow.intensity = lit ? 5f + Random.Range(-0.6f, 0.6f) : warn ? 1.2f : 0f;
            ArtLibrary.SetGlow(vents, choked ? new Color(0.06f, 0.05f, 0.05f) : lit ? new Color(0.9f, 0.25f, 0.05f) * 0.8f : warn ? new Color(1f, 0.3f, 0.1f) * (0.6f + 0.6f * Mathf.Sin(Time.time * 30f)) : new Color(0.3f, 0.08f, 0.02f));

            if (warn && !wasWarn) Sfx.Play(Sound.Creak, transform.position + Vector3.up, 0.45f, 1.6f);
            if (lit && !wasLit) Sfx.Play(Sound.Fire, transform.position + Vector3.up, 0.9f, 0.7f);
            wasWarn = warn;
            wasLit = lit;
        }

        private void LocalChoke(bool choked)
        {
            var me = Player.NetworkPlayer.Local;
            if (choked || me == null || index < 0 || DungeonDirector.Instance == null) { chokeHeld = 0f; return; }
            var prog = me.GetComponent<Progression.PlayerProgress>();
            bool beside = prog != null && prog.CanDisarm && DungeonDirector.BesideJet(trap, me.transform.position);
            if (!beside || !UI.Binds.Held(UI.Bind.Use) || UI.GameHud.MenuOpen) { chokeHeld = 0f; return; }
            chokeHeld += Time.deltaTime;
            UI.GameHud.ShowHold("Choking the vent...", chokeHeld / DungeonDirector.ChokeSeconds);
            if (chokeHeld >= DungeonDirector.ChokeSeconds)
            {
                chokeHeld = 0f;
                DungeonDirector.Instance.ChokeJetRpc(index, me.NetworkObject);
            }
        }
    }
}
