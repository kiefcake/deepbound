using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class Triptych : Interactable
    {
        public const int Slots = 3;
        public const float Linger = 1.7f;
        private const float AimReach = 4.2f, OpenAngle = 35f, FoldDelay = 0.25f, FoldSeconds = 0.6f, SinkAfter = 1f, BeaconHide = 3f, LampIntensity = 2.2f;
        private const int RelicBudget = 2900;
        private static readonly Dictionary<(Relic, int), Mesh> RelicLods = new Dictionary<(Relic, int), Mesh>();
        private static readonly float[] ClosedAngle = { 160f, -170f };
        private static readonly Color Gilt = new Color(1f, 0.78f, 0.32f), Ebony = new Color(0.16f, 0.11f, 0.09f), Velvet = new Color(0.42f, 0.06f, 0.08f),
            Stone = new Color(0.5f, 0.47f, 0.43f), Wax = new Color(0.92f, 0.88f, 0.75f), Ash = new Color(0.6f, 0.55f, 0.5f);

        public readonly NetworkVariable<int> Offer = new NetworkVariable<int>();
        public readonly NetworkVariable<sbyte> Taken = new NetworkVariable<sbyte>(-1);

        public override float Range => 2.4f;
        public bool Open => Taken.Value < 0;
        public int Aimed { get; private set; } = -1;
        public string OfferLine { get; private set; } = "";
        public Relic OfferAt(int slot) => (Relic)((Offer.Value >> (slot * 6)) & 63);

        private readonly Transform[] slots = new Transform[Slots];
        private readonly Vector3[] slotRest = new Vector3[Slots];
        private readonly Transform[] models = new Transform[Slots];
        private readonly SpriteGlow[] glows = new SpriteGlow[Slots];
        private readonly Transform[] wings = new Transform[2];
        private Transform built, beacon;
        private Light lamp;
        private int focusedFrame = -10, takenSlot = -1;
        private float takenAt = -1f, despawnAt = -1f;
        private Vector3 takeFrom;
        private ulong takerId;

        public void MarkFocused() => focusedFrame = Time.frameCount;

        public void ServerRoll()
        {
            var picks = new List<Relic>(Slots);
            for (int tries = 0; picks.Count < Slots && tries < 120; tries++)
            {
                var r = Relics.Random();
                if (!picks.Contains(r) && (tries >= 90 || SomeoneCanTake(r))) picks.Add(r);
            }
            for (int r = 0; picks.Count < Slots && r < Relics.Count; r++)
                if (!picks.Contains((Relic)r) && !Relics.NotRandom((Relic)r)) picks.Add((Relic)r);
            int packed = 0;
            for (int i = 0; i < Slots; i++) packed |= (int)picks[i] << (i * 6);
            Offer.Value = packed;
        }

        private static bool SomeoneCanTake(Relic r)
        {
            foreach (var life in PlayerLife.All)
                if (life != null && life.TryGetComponent<PlayerProgress>(out var p) && p.CanTakeRelic(r)) return true;
            return false;
        }

        public int BestFor(PlayerProgress who)
        {
            int best = -1;
            float bestScore = 0f;
            for (int i = 0; i < Slots; i++)
            {
                float score = Score(who, OfferAt(i));
                if (score > bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        private static float Score(PlayerProgress who, Relic r)
        {
            if (who == null || !who.CanTakeRelic(r)) return 0f;
            if (Relics.CompletesSynergy(who, r) >= 0) return 4f;
            if (who.HasRelic(r)) return 2f;
            return who.RelicCount < Relics.MaxCarried ? 3f : 1f;
        }

        public override string Prompt(PlayerProgress who)
        {
            if (!Open || who == null) return null;
            int slot = who.IsOwner && Aimed >= 0 ? Aimed : BestFor(who);
            if (slot < 0) return null;
            var r = OfferAt(slot);
            return who.CanTakeRelic(r) ? "Choose the " + Relics.Name(r) : "The " + Relics.Name(r) + " is already at full power";
        }

        protected override void ServerUse(PlayerProgress who) => ServerTake(who, BestFor(who));

        public override void LocalUse(NetworkObject user)
        {
            if (Aimed < 0) UseRpc(user);
            else TakeRpc(user, (byte)Aimed);
        }

        [Rpc(SendTo.Server)]
        private void TakeRpc(NetworkObjectReference user, byte slot)
        {
            if (!user.TryGet(out var obj) || !obj.TryGetComponent<PlayerProgress>(out var who)) return;
            if (Vector3.Distance(obj.transform.position, transform.position) > Range + 1f) return;
            ServerTake(who, slot);
        }

        public bool ServerTake(PlayerProgress who, int slot)
        {
            if (!IsServer || !Open || who == null || slot < 0 || slot >= Slots) return false;
            if (!who.ServerAddRelic(OfferAt(slot))) return false;
            Taken.Value = (sbyte)slot;
            despawnAt = Time.time + Linger;
            TakenFxRpc((byte)slot, who.NetworkObjectId);
            return true;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Build();
            if (Open) return;
            takenSlot = Taken.Value;
            takenAt = Time.time - Linger;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void TakenFxRpc(byte slot, ulong taker)
        {
            if (takenAt >= 0f || slot >= Slots) return;
            takenAt = Time.time;
            takenSlot = slot;
            takerId = taker;
            takeFrom = slots[slot] != null ? slots[slot].position : transform.position + Vector3.up * 0.6f;
            var r = OfferAt(slot);
            var color = Relics.GemColor(r);
            Sfx.Play(Sound.Relic, takeFrom, 0.9f, 1.1f);
            Sfx.Play(Sound.Shatter, transform.position + Vector3.up * 0.6f, 0.35f, 0.7f);
            Sfx.Play(Sound.Creak, transform.position + Vector3.up * 0.6f, 0.5f, 1.3f);
            Vfx.Flash(takeFrom, color, 3f, 3f, 0.25f);
            for (int i = 0; i < Slots; i++)
            {
                if (i == slot || slots[i] == null) continue;
                Vfx.Embers(slots[i].position, 10, Ash, 2.5f, 0.05f, 0.9f);
                Vfx.Smoke(slots[i].position, 2, 0.3f, 1.4f);
            }
            if (NetworkPlayer.Local != null && NetworkPlayer.Local.NetworkObjectId == taker)
                UI.GameHud.Pickup("relic" + (int)r, 1, " " + Relics.Name(r), color, Relics.Describe(r));
        }

        private void Update()
        {
            if (IsServer && despawnAt > 0f && Time.time >= despawnAt)
            {
                despawnAt = -1f;
                NetworkObject.Despawn();
                return;
            }
            if (built == null) return;
            UpdateAim();
            Animate();
        }

        private void UpdateAim()
        {
            Aimed = -1;
            var me = NetworkPlayer.Local;
            if (!Open || me == null) return;
            var eye = me.AimOrigin;
            if ((eye - transform.position).sqrMagnitude > AimReach * AimReach) return;
            var forward = me.AimForward;
            float best = float.MaxValue;
            for (int i = 0; i < Slots; i++)
            {
                if (slots[i] == null) continue;
                float angle = Vector3.Angle(forward, slots[i].position - eye);
                if (angle < best) { best = angle; Aimed = i; }
            }
        }

        private void Animate()
        {
            float t = Time.time;
            bool focused = Time.frameCount - focusedFrame <= 2;
            for (int i = 0; i < Slots; i++)
            {
                var slot = slots[i];
                if (slot == null || !slot.gameObject.activeSelf) continue;
                if (takenAt < 0f)
                {
                    bool lit = focused && i == Aimed;
                    slot.localScale = Vector3.one * Mathf.MoveTowards(slot.localScale.x, lit ? 1.22f : 1f, Time.deltaTime * 2.5f);
                    slot.localPosition = slotRest[i] + Vector3.up * Mathf.Sin(t * 1.7f + i * 2.1f) * 0.018f;
                    models[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(t * (lit ? 1.4f : 0.8f) + i * 2f) * (lit ? 40f : 22f), 0f);
                    if (glows[i] != null) glows[i].transform.localScale = Vector3.one * (lit ? 0.75f : 0.5f);
                    continue;
                }
                float age = t - takenAt;
                if (i == takenSlot)
                {
                    float f = Mathf.Clamp01(age / 0.4f);
                    slot.position = Vector3.Lerp(takeFrom, FlyTarget(), f * f);
                    slot.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.2f, f);
                    if (f >= 1f) slot.gameObject.SetActive(false);
                }
                else
                {
                    float f = Mathf.Clamp01(age / 0.5f);
                    slot.localScale = Vector3.one * (1f - f);
                    if (f >= 1f) slot.gameObject.SetActive(false);
                }
            }

            if (takenAt >= 0f)
            {
                float age = t - takenAt;
                float fold = Mathf.SmoothStep(0f, 1f, (age - FoldDelay) / FoldSeconds);
                for (int k = 0; k < wings.Length; k++)
                {
                    float open = k == 0 ? OpenAngle : -OpenAngle;
                    if (wings[k] != null) wings[k].localRotation = Quaternion.Euler(0f, Mathf.Lerp(open, ClosedAngle[k], fold), 0f);
                }
                float sink = Mathf.Clamp01((age - SinkAfter) / (Linger - SinkAfter));
                built.localPosition = Vector3.down * sink * sink * 1.1f;
                if (lamp != null) lamp.intensity = LampIntensity * (1f - fold);
            }

            if (beacon != null)
            {
                var cam = ViewCamera.Current;
                bool show = Open && cam != null && (cam.transform.position - transform.position).sqrMagnitude > BeaconHide * BeaconHide;
                if (beacon.gameObject.activeSelf != show) beacon.gameObject.SetActive(show);
            }
        }

        private Vector3 FlyTarget()
        {
            var spawns = NetworkManager != null ? NetworkManager.SpawnManager : null;
            if (spawns != null && spawns.SpawnedObjects.TryGetValue(takerId, out var obj) && obj != null) return obj.transform.position + Vector3.up * 1.1f;
            return takeFrom + Vector3.up;
        }

        private void Build()
        {
            OfferLine = Relics.Name(OfferAt(0)) + "  ·  " + Relics.Name(OfferAt(1)) + "  ·  " + Relics.Name(OfferAt(2));
            built = MeshKit.Pivot(transform, "Triptych", Vector3.zero);
            Solid(built, "Plinth", PropKit.Bevel(new Vector3(1f, 0.16f, 0.36f), 0.02f), Mat.Marble, Stone, new Vector3(0f, 0.08f, -0.04f));
            Solid(built, "PlinthFoot", PropKit.Bevel(new Vector3(1.04f, 0.04f, 0.4f), 0.012f), Mat.Marble, Stone * 0.9f, new Vector3(0f, 0.02f, -0.04f));
            PropKit.Moulding(built, "PlinthCap", new Vector3(0f, 0.13f, 0.12f), Quaternion.identity, 1.02f, 0.035f, 0.03f, Mat.Marble, Stone * 1.05f);
            Solid(built, "Slab", PropKit.Bevel(new Vector3(1.06f, 0.04f, 0.42f), 0.012f), Mat.Marble, Stone * 1.1f, new Vector3(0f, 0.18f, -0.04f));
            Solid(built, "Trim", PropKit.Bevel(new Vector3(1.07f, 0.016f, 0.016f), 0.004f), Mat.Gold, Gilt, new Vector3(0f, 0.19f, 0.17f));
            for (int i = 0; i < 5; i++) Solid(built, "TrimBoss", ItemKit.Orb(0.012f, 10, 6), Mat.Gold, Gilt * 1.1f, new Vector3(-0.4f + i * 0.2f, 0.19f, 0.18f));

            var centre = MeshKit.Pivot(built, "Centre", new Vector3(0f, 0.2f, -0.12f));
            Panel(centre, 0f, 0.36f, 0.7f);
            for (int k = 0; k < wings.Length; k++)
            {
                float side = k == 0 ? -1f : 1f;
                wings[k] = MeshKit.Pivot(built, "Wing" + k, new Vector3(side * 0.18f, 0.2f, -0.12f), new Vector3(0f, -side * OpenAngle, 0f));
                Panel(wings[k], side * 0.15f, 0.3f, 0.52f);
            }
            AddSlot(0, wings[0], new Vector3(-0.15f, 0.28f, 0.13f), 0.115f);
            AddSlot(1, centre, new Vector3(0f, 0.37f, 0.13f), 0.15f);
            AddSlot(2, wings[1], new Vector3(0.15f, 0.28f, 0.13f), 0.115f);

            var flame = MeshKit.Lathe("triptychFlame", new[] { new Vector2(0f, 0f), new Vector2(0.014f, 0.015f), new Vector2(0.01f, 0.035f), new Vector2(0f, 0.055f) }, 8);
            foreach (float side in new[] { -1f, 1f })
            {
                var at = new Vector3(side * 0.49f, 0.2f, 0.12f);
                Solid(built, "Stick", MeshKit.Lathe("tripStick", new[] { new Vector2(0f, 0f), new Vector2(0.04f, 0f), new Vector2(0.036f, 0.01f), new Vector2(0.012f, 0.025f), new Vector2(0.026f, 0.04f), new Vector2(0f, 0.04f) }, 10, false), Mat.Gold, Gilt, at);
                var top = PropKit.Candle(built, "Candle", at + Vector3.up * 0.04f, 0.08f, 0.022f, Wax, side > 0f ? 2 : 5);
                var wick = MeshKit.Part(built, "CandleFlame", flame, Mat.Glow, top);
                ArtLibrary.SetGlow(wick.GetComponent<Renderer>(), new Color(1f, 0.62f, 0.25f) * 1.8f);
                SpriteGlow.Attach(built, "flare_01", at + Vector3.up * 0.12f, 0.16f, new Color(1f, 0.7f, 0.35f, 0.6f), 0f, 0.05f);
            }

            lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(built, false);
            lamp.transform.localPosition = new Vector3(0f, 0.75f, 0.45f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.8f, 0.5f);
            lamp.range = 3.5f;
            lamp.intensity = LampIntensity;
            lamp.shadows = LightShadows.None;

            beacon = MeshKit.Pivot(built, "Beacon", Vector3.zero);
            var column = MeshKit.Part(beacon, "Column", MeshKit.Cylinder(0.55f, 0.25f, 7f, 12), Mat.Smoke, Vector3.zero);
            ArtLibrary.Tint(column.GetComponent<Renderer>(), new Color(1f, 0.85f, 0.5f, 0.1f));
            column.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            PropKit.Unify(built);
            PropKit.Unify(centre);
            foreach (var wing in wings) PropKit.Unify(wing);
            MeshKit.MergeParts(built);
        }

        private static void Flatten(Transform model)
        {
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
                if (r.transform.parent != model) r.transform.SetParent(model, true);
        }

        private static void Thin(Transform model, Relic relic)
        {
            var filters = model.GetComponentsInChildren<MeshFilter>();
            int total = 0;
            foreach (var f in filters) if (f.sharedMesh != null) total += WornLod.Triangles(f.sharedMesh);
            if (total <= RelicBudget) return;
            for (int k = 0; k < filters.Length; k++)
            {
                var f = filters[k];
                if (f.sharedMesh == null) continue;
                int tris = WornLod.Triangles(f.sharedMesh), share = Mathf.Max(8, tris * RelicBudget / total);
                if (tris <= share) continue;
                if (!RelicLods.TryGetValue((relic, k), out var lod) || lod == null)
                {
                    lod = WornLod.Simplify(f.sharedMesh, share);
                    lod.name = relic + "_lod" + k;
                    lod.RecalculateTangents();
                    RelicLods[(relic, k)] = lod;
                }
                if (f.TryGetComponent<MergedMesh>(out var owner) && owner.Mesh == f.sharedMesh)
                {
                    Destroy(owner.Mesh);
                    owner.Mesh = null;
                }
                f.sharedMesh = lod;
            }
        }

        private void AddSlot(int i, Transform panel, Vector3 at, float halo)
        {
            var relic = OfferAt(i);
            var c = Relics.GemColor(relic);
            Solid(panel, "Halo" + i, CharacterArt.Ring(halo, 0.006f), Mat.Gold, Gilt, new Vector3(at.x, at.y, 0.03f), new Vector3(90f, 0f, 0f));
            slots[i] = MeshKit.Pivot(panel, "Slot" + i, at);
            slotRest[i] = at;
            models[i] = RelicArt.Build(slots[i], relic, 1.3f);
            Thin(models[i], relic);
            Flatten(models[i]);
            glows[i] = SpriteGlow.Attach(slots[i], "flare_01", new Vector3(0f, 0f, -0.06f), 0.5f, new Color(c.r, c.g, c.b, 0.55f));
        }

        private static void Panel(Transform p, float x, float width, float height)
        {
            Solid(p, "Board", PropKit.Bevel(new Vector3(width, height, 0.04f), 0.008f), Mat.Wood, Ebony, new Vector3(x, height / 2f, 0f));
            Solid(p, "Velvet", PropKit.Bevel(new Vector3(width - 0.06f, height - 0.1f, 0.01f), 0.003f), Mat.Cloth, Velvet, new Vector3(x, height / 2f - 0.01f, 0.022f));
            Solid(p, "Bead", PropKit.Bevel(new Vector3(width - 0.05f, 0.008f, 0.012f), 0.002f), Mat.Gold, Gilt * 0.9f, new Vector3(x, height - 0.055f, 0.027f));
            var post = MeshKit.Lathe("tripPost", new[] { new Vector2(0f, 0f), new Vector2(0.02f, 0f), new Vector2(0.02f, 0.02f), new Vector2(0.013f, 0.04f), new Vector2(0.012f, 0.9f), new Vector2(0.018f, 0.94f), new Vector2(0.022f, 1f), new Vector2(0f, 1f) }, 8, false);
            foreach (float side in new[] { -1f, 1f })
                Solid(p, "Post", post, Mat.Gold, Gilt, new Vector3(x + side * (width / 2f - 0.015f), 0f, 0.012f), Vector3.zero, new Vector3(1f, height + 0.02f, 1f));
            Solid(p, "Sill", PropKit.Bevel(new Vector3(width + 0.02f, 0.03f, 0.06f), 0.008f), Mat.Gold, Gilt, new Vector3(x, 0.015f, 0.01f));

            float half = width / 2f, rise = width * 0.35f;
            float slant = Mathf.Sqrt(half * half + rise * rise), angle = Mathf.Atan2(rise, half) * Mathf.Rad2Deg;
            foreach (float side in new[] { -1f, 1f })
                Solid(p, "Gable", PropKit.Bevel(new Vector3(slant + 0.02f, 0.035f, 0.05f), 0.008f), Mat.Gold, Gilt, new Vector3(x + side * half / 2f, height + rise / 2f, 0.005f), new Vector3(0f, 0f, -side * angle));
            Solid(p, "Tympanum", MeshKit.Cylinder(1f, 1f, 0.04f, 3), Mat.Wood, Ebony, new Vector3(x, height + rise / 3f, 0.02f), new Vector3(-90f, 0f, 0f), new Vector3((width - 0.04f) / 1.732f, 1f, rise / 1.5f));
            Solid(p, "Finial", ItemKit.Orb(0.022f, 12, 8), Mat.Gold, Gilt, new Vector3(x, height + rise + 0.03f, 0f));
            Solid(p, "FinialSpike", ItemKit.Thorn(0.01f, 0.05f), Mat.Gold, Gilt, new Vector3(x, height + rise + 0.045f, 0f));
            foreach (float side in new[] { -1f, 1f })
                Solid(p, "Crocket", ItemKit.Orb(0.014f, 10, 6), Mat.Gold, Gilt, new Vector3(x + side * (half + 0.01f), height + 0.01f, 0.005f));
        }

        private static GameObject Solid(Transform p, string name, Mesh mesh, string mat, Color tint, Vector3 at, Vector3 euler = default, Vector3? size = null)
        {
            var part = MeshKit.Part(p, name, mesh, mat, at, euler, size);
            ArtLibrary.Tint(part.GetComponent<Renderer>(), tint);
            return part;
        }
    }
}
