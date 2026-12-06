using Deepbound.Combat;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class ArenaGrave : MonoBehaviour
    {
        private const int Hands = 4, Fingers = 4;
        private const float Rise = 0.28f, Sink = 0.7f, LidFlight = 0.55f;
        private static readonly Color BoneTint = new Color(0.86f, 0.8f, 0.66f, 0.24f);
        private static readonly Color Soil = new Color(0.24f, 0.18f, 0.13f);
        private static readonly Color SoilDark = new Color(0.13f, 0.1f, 0.07f);
        private static readonly Color Bone = new Color(0.82f, 0.77f, 0.66f);

        private float warn, open, born, endAt;
        private Transform cracks, pit, lid, rim;
        private Transform[] arms, palms;
        private Transform[,] fingers;
        private float[] armPhase, armLean, armYaw;
        private bool burst, closing, lidLanded;
        private Vector3 lidFrom, lidTo;
        private float lidSpin;

        public static void Spawn(Transform parent, Vector3 at, float yaw, float warn, float open)
        {
            if (Application.isBatchMode || parent == null) return;
            var go = new GameObject("ArenaGrave");
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(Vfx.Floor(at), Quaternion.Euler(0f, yaw, 0f));
            var g = go.AddComponent<ArenaGrave>();
            g.warn = warn;
            g.open = open;
            g.born = Time.time;
            g.endAt = Time.time + warn + open;
            g.Build();
        }

        private void OnEnable() => DungeonDirector.ArenaShiftsEnded += CloseNow;
        private void OnDisable() => DungeonDirector.ArenaShiftsEnded -= CloseNow;
        private void CloseNow() => endAt = Mathf.Min(endAt, Time.time + Sink);

        private void Build()
        {
            float l = DungeonDirector.GraveLength, w = DungeonDirector.GraveWidth;
            var origin = transform.position - transform.forward * (l / 2f) + Vector3.up * 0.02f;
            Telegraph.ShowLine(origin, transform.forward, l, w, warn, this, BoneTint);

            var rng = new System.Random(GetInstanceID());
            float R() => (float)rng.NextDouble();

            cracks = MeshKit.Pivot(transform, "GraveCracks", Vector3.up * 0.015f);
            for (int s = 0; s < 4; s++)
            {
                bool longSide = s % 2 == 0;
                float span = longSide ? l : w;
                var centre = longSide ? new Vector3((s == 0 ? -1f : 1f) * w / 2f, 0f, 0f) : new Vector3(0f, 0f, (s == 1 ? -1f : 1f) * l / 2f);
                for (float t = -span / 2f; t < span / 2f; t += 0.42f)
                {
                    var along = longSide ? new Vector3(0f, 0f, t + 0.21f) : new Vector3(t + 0.21f, 0f, 0f);
                    var jag = new Vector3((R() - 0.5f) * 0.1f, 0f, (R() - 0.5f) * 0.1f);
                    var seg = MeshKit.Part(cracks, "Crack", MeshKit.Box(new Vector3(0.05f, 0.012f, 0.46f)), Mat.Dark, centre + along + jag, new Vector3(0f, (longSide ? 0f : 90f) + (R() - 0.5f) * 30f, 0f));
                    ArtLibrary.Tint(seg.GetComponent<Renderer>(), SoilDark * 0.4f);
                }
            }
            foreach (var r in cracks.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MeshKit.MergeParts(cracks);
            cracks.localScale = new Vector3(0.01f, 1f, 0.01f);

            pit = MeshKit.Pivot(transform, "GravePit", Vector3.zero);
            var hole = MeshKit.Part(pit, "Hole", MeshKit.Box(new Vector3(w - 0.12f, 0.02f, l - 0.12f)), Mat.Dark, Vector3.up * 0.012f);
            ArtLibrary.Tint(hole.GetComponent<Renderer>(), new Color(0.02f, 0.015f, 0.01f));
            var shadow = MeshKit.Part(pit, "HoleDepth", MeshKit.Box(new Vector3(w - 0.36f, 0.022f, l - 0.36f)), Mat.Dark, Vector3.up * 0.014f);
            ArtLibrary.Tint(shadow.GetComponent<Renderer>(), Color.black);
            pit.gameObject.SetActive(false);

            rim = MeshKit.Pivot(transform, "GraveRim", Vector3.zero);
            for (int s = 0; s < 4; s++)
            {
                bool longSide = s % 2 == 0;
                float sign = s < 2 ? -1f : 1f;
                var at = longSide ? new Vector3(sign * (w / 2f + 0.12f), 0.08f, 0f) : new Vector3(0f, 0.07f, sign * (l / 2f + 0.12f));
                var size = longSide ? new Vector3(0.34f, 0.2f, l + 0.3f) : new Vector3(w + 0.1f, 0.16f, 0.3f);
                var mound = MeshKit.Part(rim, "Mound", MeshKit.Box(size), Mat.Earthen, at, new Vector3((R() - 0.5f) * 8f, 0f, (R() - 0.5f) * 10f));
                ArtLibrary.Tint(mound.GetComponent<Renderer>(), Soil);
            }
            for (int i = 0; i < 9; i++)
            {
                float side = R() < 0.5f ? -1f : 1f, s = 0.1f + R() * 0.14f;
                var clod = MeshKit.Part(rim, "Clod", MeshKit.Box(new Vector3(s, s * 0.7f, s)), Mat.Earthen,
                    new Vector3(side * (w / 2f + 0.3f + R() * 0.4f), s * 0.3f, (R() - 0.5f) * l), new Vector3(R() * 30f, R() * 360f, R() * 30f));
                ArtLibrary.Tint(clod.GetComponent<Renderer>(), Color.Lerp(SoilDark, Soil, R()));
            }
            var skull = MeshKit.Part(rim, "Skull", MeshKit.Ball(0.13f, 8, 6), Mat.Bone, new Vector3(w / 2f + 0.35f, 0.1f, l * 0.3f), new Vector3(-20f, 40f, 10f), new Vector3(1f, 0.9f, 1.15f));
            ArtLibrary.Tint(skull.GetComponent<Renderer>(), Bone);
            MeshKit.MergeParts(rim);
            rim.localScale = new Vector3(1f, 0.01f, 1f);
            rim.gameObject.SetActive(false);

            lid = MeshKit.Pivot(transform, "GraveLid", Vector3.up * 0.06f);
            var slab = MeshKit.Part(lid, "Turf", MeshKit.Box(new Vector3(w - 0.1f, 0.12f, l - 0.1f)), Mat.Earthen, Vector3.zero);
            ArtLibrary.Tint(slab.GetComponent<Renderer>(), Soil * 1.15f);
            lid.gameObject.SetActive(false);
            lidFrom = lid.localPosition;
            float flip = R() < 0.5f ? -1f : 1f;
            lidTo = new Vector3(flip * (w + 0.9f), 0.1f, (R() - 0.5f) * 0.8f);
            lidSpin = flip * (150f + R() * 40f);

            arms = new Transform[Hands];
            palms = new Transform[Hands];
            fingers = new Transform[Hands, Fingers];
            armPhase = new float[Hands];
            armLean = new float[Hands];
            armYaw = new float[Hands];
            for (int i = 0; i < Hands; i++)
            {
                var at = new Vector3((R() - 0.5f) * (w - 0.5f), -1.3f, -l / 2f + 0.4f + (l - 0.8f) * (i + 0.5f) / Hands + (R() - 0.5f) * 0.2f);
                armPhase[i] = R() * 6f;
                armLean[i] = (R() - 0.5f) * 30f;
                armYaw[i] = R() * 360f;
                var arm = MeshKit.Pivot(transform, "GraveArm", at, new Vector3(armLean[i], armYaw[i], 0f));
                Tint(MeshKit.Part(arm, "Radius", MeshKit.Cylinder(0.045f, 0.035f, 0.95f, 6), Mat.Bone, new Vector3(0.03f, 0f, 0f)));
                Tint(MeshKit.Part(arm, "Ulna", MeshKit.Cylinder(0.04f, 0.03f, 0.95f, 6), Mat.Bone, new Vector3(-0.04f, 0f, 0.02f)));
                Tint(MeshKit.Part(arm, "Wrist", MeshKit.Ball(0.07f, 6, 4), Mat.Bone, new Vector3(0f, 0.96f, 0f)));
                var palm = MeshKit.Pivot(arm, "Palm", new Vector3(0f, 1f, 0f));
                Tint(MeshKit.Part(palm, "Metacarpals", MeshKit.Box(new Vector3(0.17f, 0.18f, 0.05f)), Mat.Bone, new Vector3(0f, 0.09f, 0f)));
                for (int f = 0; f < Fingers; f++)
                {
                    float x = -0.065f + f * 0.043f;
                    var finger = MeshKit.Pivot(palm, "Finger", new Vector3(x, 0.18f, 0f));
                    Tint(MeshKit.Part(finger, "Phalanx", MeshKit.Cylinder(0.016f, 0.013f, 0.11f, 5), Mat.Bone, Vector3.zero));
                    var tip = MeshKit.Pivot(finger, "Tip", new Vector3(0f, 0.11f, 0f));
                    Tint(MeshKit.Part(tip, "Claw", MeshKit.Cylinder(0.013f, 0.004f, 0.1f, 5), Mat.Bone, Vector3.zero));
                    fingers[i, f] = finger;
                }
                var thumb = MeshKit.Pivot(palm, "Thumb", new Vector3(-0.095f, 0.05f, 0.02f), new Vector3(0f, 0f, 40f));
                Tint(MeshKit.Part(thumb, "Phalanx", MeshKit.Cylinder(0.018f, 0.012f, 0.13f, 5), Mat.Bone, Vector3.zero));
                arm.gameObject.SetActive(false);
                arms[i] = arm;
                palms[i] = palm;
            }

            Sfx.Play(Sound.Creak, transform.position + Vector3.up, 0.7f, 0.5f);
            Sfx.Play(Sound.Rattle, transform.position + Vector3.up * 0.4f, 0.5f, 0.55f);
        }

        private static void Tint(GameObject part)
        {
            var r = part.GetComponent<Renderer>();
            ArtLibrary.Tint(r, Bone);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Update()
        {
            float t = Time.time - born;
            if (!burst)
            {
                float k = Mathf.Clamp01(t / (warn * 0.85f));
                cracks.localScale = new Vector3(k, 1f, k);
                if (Random.value < Time.deltaTime * 5f)
                    Vfx.Smoke(transform.position + transform.rotation * new Vector3((Random.value - 0.5f) * 1.4f, 0.1f, (Random.value - 0.5f) * 2.4f), 1, 0.3f, 0.9f);
                if (t >= warn) Burst();
                return;
            }

            float since = Time.time - (born + warn);
            if (!lidLanded)
            {
                float f = Mathf.Clamp01(since / LidFlight);
                lid.localPosition = Vector3.Lerp(lidFrom, lidTo, f) + Vector3.up * Mathf.Sin(f * Mathf.PI) * 1.1f;
                lid.localRotation = Quaternion.Euler(0f, 0f, lidSpin * f);
                if (f >= 1f) LandLid();
            }
            rim.localScale = new Vector3(1f, Mathf.Clamp01(since / 0.2f), 1f);

            float left = endAt - Time.time;
            if (!closing && left <= Sink) { closing = true; Sfx.Play(Sound.Rattle, transform.position + Vector3.up * 0.5f, 0.5f, 0.45f); }
            float up = closing ? Mathf.Clamp01(left / Sink) : Mathf.Clamp01(since / Rise);
            up = 1f - (1f - up) * (1f - up);
            for (int i = 0; i < Hands; i++)
            {
                var p = arms[i].localPosition;
                p.y = Mathf.Lerp(-1.3f, -0.15f + Mathf.Sin(Time.time * 1.7f + armPhase[i]) * 0.05f, up);
                arms[i].localPosition = p;
                arms[i].localRotation = Quaternion.Euler(armLean[i] + Mathf.Sin(Time.time * 2.3f + armPhase[i]) * 9f, armYaw[i], Mathf.Cos(Time.time * 1.9f + armPhase[i]) * 7f);
                palms[i].localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 3.1f + armPhase[i]) * 18f, 0f, 0f);
                float curl = 25f + 45f * (0.5f + 0.5f * Mathf.Sin(Time.time * 4.2f + armPhase[i] * 2f));
                for (int f = 0; f < Fingers; f++)
                {
                    fingers[i, f].localRotation = Quaternion.Euler(curl + f * 4f, 0f, 0f);
                    fingers[i, f].GetChild(1).localRotation = Quaternion.Euler(curl * 0.8f, 0f, 0f);
                }
            }
            if (closing) rim.localScale = new Vector3(1f, Mathf.Clamp01(left / Sink), 1f);
            if (left <= 0f) Destroy(gameObject);
        }

        private void Burst()
        {
            burst = true;
            cracks.gameObject.SetActive(false);
            pit.gameObject.SetActive(true);
            rim.gameObject.SetActive(true);
            lid.gameObject.SetActive(true);
            foreach (var a in arms) a.gameObject.SetActive(true);
            var at = transform.position + Vector3.up * 0.2f;
            Sfx.Play(Sound.Slam, at, 0.9f, 0.7f);
            Sfx.Play(Sound.BoneBreak, at, 0.8f, 0.6f);
            Sfx.Play(Sound.Rattle, at, 1f, 0.7f);
            Vfx.Smoke(at, 6, 1.1f, 1.8f);
            Vfx.Embers(at, 22, new Color(0.3f, 0.22f, 0.15f), 6f, 0.09f, 0.9f);
            BoneBurst.Spawn(at, 0.8f, false, Mat.Earthen);
            var local = NetworkPlayer.Local;
            if (local != null)
            {
                float d = Vector3.Distance(local.transform.position, at);
                if (d < 12f) local.AddShake(0.3f * (1f - d / 12f));
            }
        }

        private void LandLid()
        {
            lidLanded = true;
            Sfx.Play(Sound.Slam, lid.position, 0.5f, 1.1f);
            Vfx.Smoke(lid.position, 2, 0.6f, 1.2f);
            lid.localPosition = lidTo;
            lid.localRotation = Quaternion.Euler(0f, 0f, lidSpin);
            lid.SetParent(rim, true);
        }
    }
}
