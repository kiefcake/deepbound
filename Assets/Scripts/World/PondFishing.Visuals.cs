using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Loot;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class PondFishing
    {
        private static readonly Color WaterGlint = new Color(0.75f, 0.88f, 1f, 0.7f);
        private const float CastFlight = 0.5f, LeapTime = 0.6f, HoverTime = 2.6f, Slots = 4f;

        private class Rig
        {
            public Transform Bob, Line, Rod;
            public double BiteAt;
            public float Until, CastAt, NextThrash;
            public bool Hooked, Splashed;
            public Vector3 Spot;
        }

        private class Leap
        {
            public Transform Root, Body;
            public ulong Client;
            public Vector3 From;
            public float Start;
        }

        private readonly Dictionary<ulong, Rig> rigs = new Dictionary<ulong, Rig>();
        private readonly List<Leap> leaps = new List<Leap>();

        private Rig RigOf(ulong client)
        {
            if (rigs.TryGetValue(client, out var rig)) return rig;
            rig = new Rig { Spot = Lobby.FloatSpot((int)(client % (ulong)Slots)) };
            var rodMesh = MeshKit.Box(new Vector3(0.025f, 0.025f, 1f));
            rig.Rod = MeshKit.Part(transform, "FishRod", rodMesh, Mat.Wood, Vector3.zero).transform;
            ArtLibrary.Tint(rig.Rod.GetComponent<Renderer>(), new Color(0.32f, 0.22f, 0.13f));
            rig.Line = MeshKit.Part(transform, "FishLine", MeshKit.Box(new Vector3(0.012f, 0.012f, 1f)), Mat.Cloth, Vector3.zero).transform;
            ArtLibrary.Tint(rig.Line.GetComponent<Renderer>(), new Color(0.85f, 0.85f, 0.8f));
            rig.Bob = MeshKit.Pivot(transform, "Float", Vector3.zero);
            var f = MeshKit.Part(rig.Bob, "FloatBall", MeshKit.Ball(0.06f, 6, 4), Mat.Cloth, Vector3.zero);
            ArtLibrary.Tint(f.GetComponent<Renderer>(), new Color(0.85f, 0.15f, 0.12f));
            var cap = MeshKit.Part(rig.Bob, "FloatCap", MeshKit.Ball(0.035f, 6, 4), Mat.Cloth, Vector3.up * 0.05f);
            ArtLibrary.Tint(cap.GetComponent<Renderer>(), new Color(0.95f, 0.93f, 0.86f));
            rig.Rod.gameObject.SetActive(false);
            rig.Line.gameObject.SetActive(false);
            rig.Bob.gameObject.SetActive(false);
            rigs[client] = rig;
            return rig;
        }

        private static Vector3 FloatWorld(Rig rig) => rig.Spot;

        private static Vector3 HandOf(ulong client, out Transform body)
        {
            body = null;
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.SpawnManager == null) return Lobby.DockSpot + Vector3.up * 1.2f;
            var obj = nm.SpawnManager.GetPlayerNetworkObject(client);
            if (obj == null) return Lobby.DockSpot + Vector3.up * 1.2f;
            body = obj.transform;
            return body.position + Vector3.up * 1.3f + body.forward * 0.45f;
        }

        private static void Stretch(Transform t, Vector3 a, Vector3 b)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) { t.gameObject.SetActive(false); return; }
            t.position = (a + b) * 0.5f;
            t.rotation = Quaternion.LookRotation(d / len);
            t.localScale = new Vector3(1f, 1f, len);
        }

        private void TickRigs()
        {
            foreach (var pair in rigs)
            {
                var rig = pair.Value;
                bool live = rig.Hooked || Time.time < rig.Until;
                rig.Rod.gameObject.SetActive(live);
                rig.Line.gameObject.SetActive(live);
                rig.Bob.gameObject.SetActive(live);
                if (!live) continue;
                var hand = HandOf(pair.Key, out var body);
                var toward = rig.Spot - hand;
                toward.y = 0f;
                var aim = (toward.normalized + Vector3.up * 0.85f).normalized;
                var tip = hand + aim * 1.7f;
                rig.Rod.position = hand + aim * 0.85f;
                rig.Rod.rotation = Quaternion.LookRotation(aim);
                rig.Rod.localScale = new Vector3(1f, 1f, 1.7f);

                float flight = Mathf.Clamp01((Time.time - rig.CastAt) / CastFlight);
                var floatAt = rig.Spot;
                float dip = 0f;
                if (rig.Hooked)
                {
                    floatAt += new Vector3(Mathf.Sin(Time.time * 17f + pair.Key), 0f, Mathf.Cos(Time.time * 13f)) * 0.12f;
                    dip = 0.07f + Mathf.Sin(Time.time * 34f) * 0.025f;
                    if (Time.time >= rig.NextThrash)
                    {
                        rig.NextThrash = Time.time + Random.Range(0.18f, 0.4f);
                        Vfx.Ring(rig.Spot, Random.Range(0.3f, 0.55f), WaterGlint, 0.4f);
                        Vfx.Embers(rig.Spot, 3, new Color(0.7f, 0.85f, 1f), 2f, 0.03f, 0.5f);
                    }
                }
                else
                {
                    float dt = (float)(Now - rig.BiteAt);
                    bool biting = dt >= 0f && dt <= Window;
                    float nibble = Mathf.Max(Nibble(dt + 1.6f), Nibble(dt + 0.75f));
                    dip = biting ? 0.12f + Mathf.Sin(Time.time * 38f) * 0.02f : nibble * 0.04f;
                    if (nibble > 0.9f && Time.frameCount % 8 == 0)
                    {
                        Sfx.Play(Sound.Splash, rig.Spot, 0.12f, 2.1f);
                        Vfx.Ring(rig.Spot, 0.25f, WaterGlint, 0.35f);
                    }
                    if (biting && !rig.Splashed)
                    {
                        rig.Splashed = true;
                        Sfx.Play(Sound.Splash, rig.Spot, 0.8f, 1.6f);
                        Vfx.Ring(rig.Spot, 0.7f, WaterGlint, 0.55f);
                        Vfx.Embers(rig.Spot, 8, new Color(0.7f, 0.85f, 1f), 2.2f, 0.035f, 0.5f);
                    }
                    else if (biting && Time.frameCount % 14 == 0) Vfx.Ring(rig.Spot, 0.4f, WaterGlint, 0.4f);
                }
                var bobAt = floatAt + Vector3.up * (Mathf.Sin(Time.time * 2f + pair.Key) * 0.01f - dip);
                if (flight < 1f) bobAt = Vector3.Lerp(tip, bobAt, flight) + Vector3.up * Mathf.Sin(flight * Mathf.PI) * 1.3f;
                rig.Bob.position = bobAt;
                Stretch(rig.Line, tip, bobAt + Vector3.up * 0.05f);
            }
        }

        private static float Nibble(float t) => t >= 0f && t <= 0.25f ? Mathf.Sin(t / 0.25f * Mathf.PI) : 0f;

        private void LaunchCatch(ulong client, int kind, float size, Vector3 from)
        {
            var leap = new Leap { Client = client, From = from, Start = Time.time };
            leap.Root = MeshKit.Pivot(transform, "Catch", from);
            leap.Body = BuildCatch(leap.Root, kind, size);
            leaps.Add(leap);
        }

        private void TickLeaps()
        {
            for (int i = leaps.Count - 1; i >= 0; i--)
            {
                var leap = leaps[i];
                float age = Time.time - leap.Start;
                if (age > LeapTime + HoverTime) { Destroy(leap.Root.gameObject); leaps.RemoveAt(i); continue; }
                HandOf(leap.Client, out var body);
                var hover = (body != null ? body.position + body.forward * 0.5f : transform.position) + Vector3.up * 2.3f;
                if (age < LeapTime)
                {
                    float k = age / LeapTime;
                    leap.Root.position = Vector3.Lerp(leap.From, hover, k * k * (3f - 2f * k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.2f;
                    leap.Root.rotation = Quaternion.Euler(Mathf.Sin(k * Mathf.PI) * 40f, k * 540f, Mathf.Sin(k * 14f) * 18f);
                }
                else
                {
                    float h = age - LeapTime;
                    float fade = Mathf.Clamp01((HoverTime - h) / 0.4f);
                    leap.Root.position = hover + Vector3.up * Mathf.Sin(h * 2.6f) * 0.06f;
                    leap.Root.rotation = Quaternion.Euler(Mathf.Sin(h * 5f) * 10f, h * 70f, Mathf.Sin(h * 9f) * 6f);
                    leap.Root.localScale = Vector3.one * Mathf.Max(0.01f, fade);
                }
            }
        }

        private static Transform BuildCatch(Transform root, int kind, float size)
        {
            var c = Catches[kind];
            float s = c.Size * size;
            var body = MeshKit.Pivot(root, "Body", Vector3.zero);
            switch (c.Shape)
            {
                case Shape.Fish:
                    var fish = MeshKit.Part(body, "Fish", MeshKit.Ball(0.1f, 8, 6), Mat.Cloth, Vector3.zero, default, new Vector3(0.45f, 1.5f, 0.75f) * s);
                    ArtLibrary.Tint(fish.GetComponent<Renderer>(), c.Tint);
                    var belly = MeshKit.Part(body, "Belly", MeshKit.Ball(0.1f, 8, 6), Mat.Cloth, new Vector3(0f, 0f, -0.02f * s), default, new Vector3(0.4f, 1.35f, 0.4f) * s);
                    ArtLibrary.Tint(belly.GetComponent<Renderer>(), Color.Lerp(c.Tint, Color.white, 0.55f));
                    var tail = MeshKit.Part(body, "Tail", MeshKit.Box(new Vector3(0.012f, 0.09f, 0.12f)), Mat.Cloth, new Vector3(0f, -0.17f * s, 0f), default, Vector3.one * s);
                    ArtLibrary.Tint(tail.GetComponent<Renderer>(), c.Tint * 0.8f);
                    var fin = MeshKit.Part(body, "Fin", MeshKit.Box(new Vector3(0.01f, 0.08f, 0.05f)), Mat.Cloth, new Vector3(0f, 0f, 0.07f * s), default, Vector3.one * s);
                    ArtLibrary.Tint(fin.GetComponent<Renderer>(), c.Tint * 0.7f);
                    foreach (float side in new[] { -1f, 1f })
                        MeshKit.Part(body, "Eye", MeshKit.Ball(0.012f, 5, 3), c.Rarity >= Rarity.Rare ? Mat.Glow : Mat.Dark, new Vector3(side * 0.04f * s, 0.1f * s, 0.03f * s));
                    break;
                case Shape.Coins:
                    LootDrop.BuildCoinPile(MeshKit.Pivot(body, "Purse", new Vector3(0f, -0.1f, 0f)), 20);
                    break;
                case Shape.Ember:
                    var stone = MeshKit.Part(body, "Stone", MeshKit.Ball(0.07f, 6, 4), Mat.Glow, Vector3.zero, new Vector3(20f, 30f, 0f), new Vector3(1f, 0.8f, 0.9f) * size);
                    ArtLibrary.SetGlow(stone.GetComponent<Renderer>(), c.Tint * 1.4f);
                    break;
                case Shape.Bottle:
                    var bottle = MeshKit.Part(body, "Bottle", MeshKit.Lathe("fishBottle", new[]
                    {
                        new Vector2(0f, -0.1f), new Vector2(0.06f, -0.09f), new Vector2(0.065f, 0f), new Vector2(0.03f, 0.05f), new Vector2(0.025f, 0.1f), new Vector2(0f, 0.105f),
                    }, 8), Mat.Glow, Vector3.zero);
                    ArtLibrary.SetGlow(bottle.GetComponent<Renderer>(), c.Tint);
                    break;
                case Shape.Pearl:
                    var pearl = MeshKit.Part(body, "Pearl", MeshKit.Ball(0.06f, 10, 8), Mat.Glow, Vector3.zero);
                    ArtLibrary.SetGlow(pearl.GetComponent<Renderer>(), c.Tint * 1.6f);
                    LootDrop.BuildGlint(body, new Vector3(0.04f, 0.04f, 0.04f)).localScale = Vector3.one;
                    break;
                default:
                    var lump = MeshKit.Part(body, "Junk", MeshKit.Box(new Vector3(0.1f, 0.16f, 0.06f)), Mat.Leather, Vector3.zero, new Vector3(10f, 25f, 15f), Vector3.one * c.Size);
                    ArtLibrary.Tint(lump.GetComponent<Renderer>(), c.Tint);
                    break;
            }
            return body;
        }

        private void Update()
        {
            TickReel();
            TickRigs();
            TickLeaps();
        }

        public override void OnNetworkDespawn()
        {
            foreach (var leap in leaps) if (leap.Root != null) Destroy(leap.Root.gameObject);
            leaps.Clear();
            base.OnNetworkDespawn();
        }
    }
}
