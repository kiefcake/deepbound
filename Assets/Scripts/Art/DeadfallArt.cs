using System.Collections.Generic;
using Deepbound.Combat;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Art
{
    public class DeadfallArt : MonoBehaviour
    {
        public const float HangDrop = 1.15f, ShakeDegrees = 3.5f, ShakeHz = 26f, CrashShake = 0.4f, CrashHeard = 14f;
        private const int Rocks = 7, Pebbles = 11;
        private static readonly Color RockTint = new Color(0.5f, 0.46f, 0.42f);
        private static readonly Color DustTint = new Color(0.55f, 0.5f, 0.44f);
        private static readonly List<DeadfallArt> All = new List<DeadfallArt>();

        private int index;
        private Transform load, net;
        private Transform[] rocks;
        private Vector3[] hung, rest;
        private float warnedAt = -1f, shakeFor, fallFor;
        private bool down;

        public static void Build(Transform parent, DungeonLayout.Deadfall d, int index)
        {
            var go = new GameObject("Deadfall" + index);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(d.At, Quaternion.LookRotation(d.Along));
            var art = go.AddComponent<DeadfallArt>();
            art.index = index;
            art.Make();
            All.Add(art);
            art.Apply(DungeonDirector.Instance != null ? DungeonDirector.Instance.DeadfallSprung.Value : 0UL);
        }

        public static void Warn(int index, float delay, float fall)
        {
            foreach (var a in All)
                if (a != null && a.index == index && !a.down) a.BeginWarn(delay, fall);
        }

        public static void Sprung(ulong mask)
        {
            foreach (var a in All) if (a != null) a.Apply(mask);
        }

        private void Apply(ulong mask)
        {
            if (down || warnedAt >= 0f || index >= 64 || (mask & (1UL << index)) == 0) return;
            Settle();
        }

        private void Make()
        {
            float h = DungeonLayout.CorridorHeight, half = DungeonLayout.CorridorWidth / 2f;
            var beam = MeshKit.Part(transform, "DeadfallBeam", MeshKit.Box(new Vector3(half * 2f, 0.22f, 0.26f)), Mat.Wood, new Vector3(0f, h - 0.12f, 0f));
            ArtLibrary.Tint(beam.GetComponent<Renderer>(), new Color(0.42f, 0.33f, 0.24f));
            foreach (float s in new[] { -1f, 1f })
                MeshKit.Part(transform, "DeadfallBracket", MeshKit.Box(new Vector3(0.12f, 0.5f, 0.3f)), Mat.Steel, new Vector3(s * (half - 0.08f), h - 0.35f, 0f));

            load = MeshKit.Pivot(transform, "DeadfallLoad", new Vector3(0f, h - HangDrop, 0f));
            net = MeshKit.Pivot(load, "DeadfallNet", Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 45f;
                MeshKit.Part(net, "NetHoop", MeshKit.Box(new Vector3(1.7f, 0.035f, 0.035f)), Mat.Cloth, new Vector3(0f, -0.25f, 0f), new Vector3(0f, a, 34f));
                MeshKit.Part(net, "NetStrand", MeshKit.Box(new Vector3(1.7f, 0.035f, 0.035f)), Mat.Cloth, new Vector3(0f, -0.25f, 0f), new Vector3(0f, a, -34f));
            }
            MeshKit.Part(net, "NetRim", Shapes.Hoop(0.05f), Mat.Cloth, new Vector3(0f, -0.7f, 0f), Vector3.zero, Vector3.one * 0.62f);
            for (int i = -2; i <= 2; i++)
            {
                float off = i * 0.22f, span = Mathf.Sqrt(Mathf.Max(0.04f, 0.62f * 0.62f - off * off)) * 2f;
                MeshKit.Part(net, "NetWeft", MeshKit.Box(new Vector3(span, 0.03f, 0.03f)), Mat.Cloth, new Vector3(0f, -0.74f, off));
                MeshKit.Part(net, "NetWarp", MeshKit.Box(new Vector3(0.03f, 0.03f, span)), Mat.Cloth, new Vector3(off, -0.74f, 0f));
            }
            foreach (float s in new[] { -1f, 1f })
                MeshKit.Part(net, "NetRope", MeshKit.Box(new Vector3(0.04f, HangDrop - 0.2f, 0.04f)), Mat.Cloth, new Vector3(s * 0.35f, (HangDrop - 0.2f) / 2f, 0f), new Vector3(0f, 0f, -s * 14f));
            foreach (var r in net.GetComponentsInChildren<Renderer>())
            {
                ArtLibrary.Tint(r, new Color(0.36f, 0.3f, 0.22f));
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var rng = new System.Random(index * 7919 + 31);
            rocks = new Transform[Rocks];
            hung = new Vector3[Rocks];
            rest = new Vector3[Rocks];
            for (int i = 0; i < Rocks; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0), r = i == 0 ? 0f : 0.25f + (float)rng.NextDouble() * 0.3f;
                float size = 0.32f + (float)rng.NextDouble() * 0.2f;
                hung[i] = new Vector3(Mathf.Cos(a) * r, -0.45f + (float)rng.NextDouble() * 0.3f, Mathf.Sin(a) * r);
                rest[i] = new Vector3(Mathf.Cos(a) * r * 2.6f, size * 0.42f - load.localPosition.y, Mathf.Sin(a) * r * 2.6f);
                var rock = MeshKit.Part(load, "DeadfallRock", MeshKit.Ball(size, 7, 5), Mat.Rubble, hung[i],
                    new Vector3(rng.Next(0, 360), rng.Next(0, 360), rng.Next(0, 360)), new Vector3(1f, 0.75f + (float)rng.NextDouble() * 0.3f, 0.9f));
                ArtLibrary.Tint(rock.GetComponent<Renderer>(), RockTint * (0.85f + (float)rng.NextDouble() * 0.3f));
                rocks[i] = rock.transform;
            }

            for (int i = 0; i < Pebbles; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0), r = (float)rng.NextDouble() * 0.9f;
                var pebble = MeshKit.Part(transform, "DeadfallPebble", MeshKit.Box(new Vector3(0.17f, 0.08f, 0.13f)), Mat.Rubble,
                    new Vector3(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r), new Vector3(0f, rng.Next(0, 360), 0f));
                ArtLibrary.Tint(pebble.GetComponent<Renderer>(), RockTint * 1.35f);
                pebble.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private void BeginWarn(float delay, float fall)
        {
            warnedAt = Time.time;
            shakeFor = Mathf.Max(0.05f, delay - fall);
            fallFor = fall;
            Telegraph.Show(Vfx.Floor(transform.position), DungeonDirector.DeadfallRadius, delay, this, Telegraph.Harm);
            Sfx.Play(Sound.Creak, load.position, 1f, 0.55f);
            Sfx.Play(Sound.Rattle, load.position, 0.6f, 0.6f);
            Vfx.Smoke(load.position + Vector3.down * 0.4f, 3, 0.5f, 1.2f);
        }

        private void Update()
        {
            if (down || warnedAt < 0f) return;
            float t = Time.time - warnedAt;
            if (t < shakeFor)
            {
                float k = t / shakeFor;
                load.localRotation = Quaternion.Euler(Mathf.Sin(t * ShakeHz) * ShakeDegrees * k, 0f, Mathf.Cos(t * ShakeHz * 0.8f) * ShakeDegrees * k);
                return;
            }
            float f = Mathf.Clamp01((t - shakeFor) / fallFor);
            net.gameObject.SetActive(false);
            load.localRotation = Quaternion.identity;
            float drop = f * f;
            for (int i = 0; i < rocks.Length; i++) rocks[i].localPosition = Vector3.Lerp(hung[i], rest[i], drop);
            if (f >= 1f) Crash();
        }

        private void Crash()
        {
            Settle();
            var at = Vfx.Floor(transform.position);
            Sfx.Play(Sound.Slam, at + Vector3.up, 1f, 0.6f);
            Sfx.Play(Sound.BoneBreak, at + Vector3.up, 0.7f, 0.5f);
            Vfx.Smoke(at + Vector3.up * 0.3f, 7, 1.6f, 2.6f);
            Vfx.Embers(at + Vector3.up * 0.2f, 16, DustTint, 5f, 0.07f, 0.8f);
            Vfx.Ring(at + Vector3.up * 0.05f, DungeonDirector.DeadfallRadius, DustTint, 0.5f);
            var local = NetworkPlayer.Local;
            if (local != null)
            {
                float d = Vector3.Distance(local.transform.position, at);
                if (d < CrashHeard) local.AddShake(CrashShake * (1f - d / CrashHeard));
            }
        }

        private void Settle()
        {
            down = true;
            net.gameObject.SetActive(false);
            load.localRotation = Quaternion.identity;
            for (int i = 0; i < rocks.Length; i++) rocks[i].localPosition = rest[i];
        }

        private void OnDestroy() => All.Remove(this);
    }
}
