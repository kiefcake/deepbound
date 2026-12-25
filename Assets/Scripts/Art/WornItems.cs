using System.Collections.Generic;
using Deepbound.Loot;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.Art
{
    public sealed class WornLoadout
    {
        public readonly Relic[] Relics = new Relic[Loot.Relics.MaxCarried];
        public int RelicCount;
        public Curio Curio;
        public byte Keys;
        public int Trinket;

        public void Add(Relic r)
        {
            if (RelicCount < Relics.Length) Relics[RelicCount++] = r;
        }

        public bool Same(WornLoadout o)
        {
            if (o.RelicCount != RelicCount || o.Curio != Curio || o.Keys != Keys || o.Trinket != Trinket) return false;
            for (int i = 0; i < RelicCount; i++) if (o.Relics[i] != Relics[i]) return false;
            return true;
        }

        public void CopyFrom(WornLoadout o)
        {
            RelicCount = o.RelicCount;
            System.Array.Copy(o.Relics, Relics, o.RelicCount);
            Curio = o.Curio;
            Keys = o.Keys;
            Trinket = o.Trinket;
        }
    }

    public struct WornCensus
    {
        public int Relics, Mythics, Prominent, Curios, Keys, Renderers, Shown, Triangles, Draws;
        public float Overlap, Reach;
        public string Worst;
    }

    public static class WornItems
    {
        public enum Kind { Relic, Curio, Keys }
        public enum Bone { Torso, Belt, Back }
        public enum Mount { Chain, Boss, Brooch, Tab, Ring, Frog, KeyRing }
        public enum Slot { Pendant, Crest, ClaspR, ClaspL, BeltR, BeltL, HarnessUR, HarnessUL, HarnessLR, HarnessLL, Curio, Keys }

        private readonly struct Def
        {
            public readonly float Yaw, Top, Size;
            public readonly Bone Bone;
            public readonly Mount Mount;

            public Def(float yaw, float top, float size, Bone bone, Mount mount)
            {
                Yaw = yaw; Top = top; Size = size; Bone = bone; Mount = mount;
            }
        }

        private const float StrapWidth = 0.036f, StrapThick = 0.006f, Lift = 0.006f, CullHeight = 0.035f, CrossingSize = 0.056f;
        private const int RelicBudget = 520, MythicBudget = 600, CurioBudget = 640, KeysBudget = 520, HarnessBudget = 800, PendantBudget = 380, CrossingBudget = 320;

        private static readonly Dictionary<string, WornTemplate> Templates = new Dictionary<string, WornTemplate>();
        private const float HarnessHighYaw = 44f, HarnessLowYaw = 40f, HarnessHigh = 0.55f, HarnessLow = 0.03f, SideYaw = 34f, KeysAside = -25f, Blocking = 0.06f;

        private static float HarnessY(float yawFromBack, bool upper)
        {
            float t = upper ? (HarnessHighYaw - yawFromBack) / (HarnessHighYaw + HarnessLowYaw) : (HarnessHighYaw + yawFromBack) / (HarnessHighYaw + HarnessLowYaw);
            return Mathf.Lerp(HarnessHigh, HarnessLow, t);
        }

        private static float CrossY => Mathf.Lerp(HarnessHigh, HarnessLow, HarnessHighYaw / (HarnessHighYaw + HarnessLowYaw));

        private static Def DefOf(Slot s) => s switch
        {
            Slot.Pendant => new Def(0f, 0.415f, 0.155f, Bone.Torso, Mount.Chain),
            Slot.Crest => new Def(180f, CrossY, 0.18f, Bone.Back, Mount.Boss),
            Slot.ClaspR => new Def(38f, 0.5f, 0.1f, Bone.Torso, Mount.Brooch),
            Slot.ClaspL => new Def(-38f, 0.5f, 0.1f, Bone.Torso, Mount.Brooch),
            Slot.BeltR => new Def(25f, 0f, 0.11f, Bone.Belt, Mount.Tab),
            Slot.BeltL => new Def(-25f, 0f, 0.11f, Bone.Belt, Mount.Tab),
            Slot.HarnessUR => new Def(180f - SideYaw, HarnessY(SideYaw, true), 0.11f, Bone.Back, Mount.Ring),
            Slot.HarnessUL => new Def(180f + SideYaw, HarnessY(SideYaw, true), 0.11f, Bone.Back, Mount.Ring),
            Slot.HarnessLR => new Def(180f - SideYaw, HarnessY(SideYaw, false), 0.11f, Bone.Back, Mount.Ring),
            Slot.HarnessLL => new Def(180f + SideYaw, HarnessY(SideYaw, false), 0.11f, Bone.Back, Mount.Ring),
            Slot.Curio => new Def(58f, 0f, 0.15f, Bone.Belt, Mount.Frog),
            _ => new Def(-58f, 0f, 0.1f, Bone.Belt, Mount.KeyRing),
        };

        private static readonly Slot[] MythicOrder = { Slot.Pendant, Slot.Crest, Slot.ClaspR, Slot.ClaspL, Slot.HarnessUR, Slot.HarnessUL, Slot.BeltR, Slot.BeltL, Slot.HarnessLR, Slot.HarnessLL };
        private static readonly Slot[] PlainOrder = { Slot.BeltR, Slot.BeltL, Slot.ClaspR, Slot.ClaspL, Slot.HarnessUR, Slot.HarnessUL, Slot.HarnessLR, Slot.HarnessLL, Slot.Pendant, Slot.Crest };

        public static bool Prominent(Slot s) => s == Slot.Pendant || s == Slot.Crest;

        public static void Dress(HumanoidRig rig, WornLoadout load, ShadowCastingMode shadows)
        {
            if (rig == null || rig.Torso == null) return;
            if (!rig.TryGetComponent<WornRack>(out var rack))
            {
                rack = rig.gameObject.AddComponent<WornRack>();
                rack.Capture(rig);
            }
            if (rack.Dressed && rack.Shadows == shadows && rack.Worn.Same(load)) return;
            rack.Clear();
            rack.Worn.CopyFrom(load);
            rack.Shadows = shadows;
            rack.Dressed = true;

            var trinketSlot = load.Trinket > 0 && load.Trinket <= TrinketArt.Count ? TrinketArt.SlotOf(load.Trinket) : (TrinketArt.Slot?)null;
            var free = new HashSet<Slot>(MythicOrder);
            if (trinketSlot == TrinketArt.Slot.Chest) free.Remove(Slot.Pendant);
            if (trinketSlot == TrinketArt.Slot.Back) free.Remove(Slot.Crest);
            if (trinketSlot == TrinketArt.Slot.Shoulder) free.Remove(Slot.ClaspL);
            bool keysAside = trinketSlot == TrinketArt.Slot.Belt;
            if (keysAside) free.Remove(Slot.BeltL);

            var blocked = new HashSet<Slot>();
            foreach (var s in free)
                if (Blocked(rack.Hull, DefOf(s))) blocked.Add(s);
            free.ExceptWith(blocked);
            var placed = new List<(Relic relic, Slot slot, bool mythic)>();
            var taken = new bool[load.RelicCount];
            for (int pass = 0; pass < 3; pass++)
            {
                if (pass == 2) free.UnionWith(blocked);
                for (int i = 0; i < load.RelicCount; i++)
                {
                    var r = load.Relics[i];
                    bool mythic = Relics.Rarity(r) == RelicRarity.Mythic;
                    if (taken[i] || (pass < 2 && mythic != (pass == 0))) continue;
                    foreach (var s in mythic ? MythicOrder : PlainOrder)
                        if (free.Remove(s)) { placed.Add((r, s, mythic)); taken[i] = true; break; }
                }
            }

            bool harness = false;
            foreach (var p in placed) if (DefOf(p.slot).Bone == Bone.Back) harness = true;
            if (harness) Harness(rack);
            if (harness && !placed.Exists(p => p.slot == Slot.Crest)) Crossing(rack);

            foreach (var p in placed)
            {
                var def = DefOf(p.slot);
                float size = def.Size * (Prominent(p.slot) ? (p.mythic ? 1f : 0.8f) : (p.mythic ? 1.1f : 1f));
                var relic = p.relic;
                Hang(rack, Kind.Relic, p.slot, def, size, p.mythic, Relics.GemColor(relic), (int)relic, m => RelicArt.Build(m, relic));
            }
            if (load.Curio != Curio.None)
            {
                var curio = load.Curio;
                Hang(rack, Kind.Curio, Slot.Curio, DefOf(Slot.Curio), DefOf(Slot.Curio).Size, false, Curios.Color(curio), (int)curio, m => CharacterArt.BuildCurio(m, curio));
            }
            if (load.Keys != 0)
            {
                var d = DefOf(Slot.Keys);
                if (keysAside) d = new Def(KeysAside, d.Top, d.Size, d.Bone, d.Mount);
                KeyRing(rack, d, load.Keys);
            }
            Finish(rack);
        }

        private static bool Blocked(WornHull hull, Def def)
        {
            if (def.Bone != Bone.Back || def.Mount == Mount.Boss) return false;
            float low = def.Top - def.Size, high = def.Top + 0.02f;
            return hull.Radius(def.Yaw, low, high, 8f) - Mathf.Min(hull.Radius(180f, low, high, 3f), hull.Radius(360f - def.Yaw, low, high, 8f)) > Blocking;
        }

        private static void Spec(Mount mount, out float above, out float drop, out float back, out float lift)
        {
            back = 0.003f;
            lift = Lift;
            switch (mount)
            {
                case Mount.Tab: above = 0.058f; drop = 0.018f; break;
                case Mount.Brooch: above = 0.018f; drop = 0.029f; break;
                case Mount.Ring: above = 0.014f; drop = 0.018f; lift += StrapThick; break;
                case Mount.Frog: above = 0.062f; drop = 0.026f; break;
                case Mount.Chain: above = 0.008f; drop = 0.016f; break;
                default: above = 0f; drop = 0f; lift += StrapThick + 0.004f; back = 0.012f; break;
            }
        }

        private static WornTemplate Bake(string key, int budget, System.Func<Transform, Transform, Vector2> build)
        {
            if (Templates.TryGetValue(key, out var t)) return t;
            var root = new GameObject("WornTemplate").transform;
            var keep = MeshKit.Pivot(root, "WornKeep", Vector3.zero);
            var dims = build(root, keep);
            WornKit.Temper(root);
            t = WornTemplate.From(root, key, budget, dims, keep);
            Object.DestroyImmediate(root.gameObject);
            Templates[key] = t;
            return t;
        }

        private static void Hang(WornRack rack, Kind kind, Slot slot, Def def, float size, bool mythic, Color gem, int id, System.Action<Transform> build)
        {
            Spec(def.Mount, out float above, out float drop, out float back, out float lift);
            int budget = mythic ? MythicBudget : kind == Kind.Curio ? CurioBudget : RelicBudget;
            var t = Bake(kind.ToString() + id + def.Mount + Mathf.RoundToInt(size * 1000f) + (mythic ? "m" : ""), budget, (root, keep) =>
            {
                var model = MeshKit.Pivot(root, "Model", Vector3.zero);
                build(model);
                var fit = WornKit.Fit(model, size, -drop, back);
                switch (def.Mount)
                {
                    case Mount.Tab: WornKit.Tab(root, above); WornKit.Bail(root, -0.015f, WornKit.Brass); break;
                    case Mount.Brooch: WornKit.Brooch(root, gem); WornKit.Bail(root, -0.026f, WornKit.Gilt); break;
                    case Mount.Ring: WornKit.Ring(root, above); WornKit.Bail(root, -0.015f, WornKit.Brass); break;
                    case Mount.Frog: WornKit.Frog(root, above); break;
                    case Mount.Chain: WornKit.Bail(root, -0.008f, WornKit.Gilt); break;
                    default: WornKit.Boss(root, new Vector3(0f, -fit.y * 0.5f, 0f), Mathf.Max(fit.x, fit.y) * 0.42f + 0.012f); break;
                }
                if (mythic) WornKit.Frame(keep, new Vector3(0f, -drop - fit.y * 0.5f, back - 0.001f), Mathf.Max(fit.x, fit.y) * 0.5f + 0.01f, def.Mount != Mount.Boss);
                return fit;
            });
            float top = def.Mount == Mount.Boss ? def.Top + t.Dims.y * 0.5f : def.Top;
            rack.Hull.Place(def.Yaw, top, above, t.Dims.y + drop, Mathf.Max(t.Dims.x, 0.04f), lift, out var at, out var rot);
            var frame = rack.Frame(def.Bone);
            var item = t.Instance(frame, "Worn" + kind + "_" + slot);
            item.localPosition = at;
            item.localRotation = rot;
            if (def.Mount == Mount.Chain) Pendant(rack, frame, item);
            Record(rack, item, t.Local, kind, slot, mythic);
        }

        private static void Pendant(WornRack rack, Transform frame, Transform item)
        {
            var fitting = MeshKit.Pivot(frame, "WornFitting", Vector3.zero);
            var bail = item.localPosition + item.localRotation * new Vector3(0f, 0.002f, 0.006f);
            foreach (float side in new[] { -1f, 1f })
            {
                var path = rack.Hull.Path(side * 52f, 0.565f, side * 9f, bail.y + 0.03f, 8, 0.004f);
                path.Add(bail);
                WornKit.Chain(fitting, path, 0.016f, WornKit.Gilt);
            }
            WornTemplate.Reduce(fitting, PendantBudget);
        }

        private static void Harness(WornRack rack)
        {
            var frame = rack.Frame(Bone.Back);
            if (rack.Harness == null)
            {
                var root = new GameObject("WornTemplate").transform;
                var hull = rack.Hull;
                foreach (float side in new[] { -1f, 1f })
                {
                    var path = hull.Path(180f + side * HarnessHighYaw, HarnessHigh, 180f - side * HarnessLowYaw, HarnessLow, 14, 0.003f, 6f);
                    WornKit.Strap(root, path, StrapWidth, StrapThick, WornKit.Leather);
                    WornKit.StrapEnd(root, path[0] + Vector3.Normalize(path[0] - path[1]) * 0.004f + Out(path[0]) * StrapThick * 0.5f, path[1] - path[0], StrapWidth);
                    int b = path.Count - 3;
                    WornKit.Buckle(root, path[b] + Out(path[b]) * StrapThick * 0.5f, path[b + 1] - path[b], StrapWidth);
                }
                rack.Harness = WornTemplate.From(root, "WornHarness", HarnessBudget, Vector2.zero);
                Object.DestroyImmediate(root.gameObject);
            }
            rack.Harness.Instance(frame, "WornFitting");
        }

        private static void Crossing(WornRack rack)
        {
            var def = DefOf(Slot.Crest);
            var t = Bake("WornCrossing", CrossingBudget, (root, _) =>
            {
                WornKit.Boss(root, new Vector3(0f, -CrossingSize * 0.5f, 0f), CrossingSize * 0.5f);
                return new Vector2(CrossingSize, CrossingSize);
            });
            Spec(Mount.Boss, out _, out _, out _, out float lift);
            rack.Hull.Place(def.Yaw, def.Top + CrossingSize * 0.5f, 0f, CrossingSize, CrossingSize, lift, out var at, out var rot);
            var item = t.Instance(rack.Frame(Bone.Back), "WornFitting");
            item.localPosition = at;
            item.localRotation = rot;
        }

        private static Vector3 Out(Vector3 p) => new Vector3(p.x, 0f, p.z).normalized;

        private static void KeyRing(WornRack rack, Def def, byte keys)
        {
            const float above = 0.05f, ringR = 0.019f;
            var t = Bake("Keys" + keys, KeysBudget, (root, _) =>
            {
                WornKit.Part(root, ItemKit.Slab(new Vector3(0.016f, above + 0.006f, 0.0045f)), Mat.Leather, WornKit.Leather, new Vector3(0f, above * 0.5f - 0.003f, 0.0023f), Quaternion.identity);
                WornKit.Rivet(root, new Vector3(0f, above * 0.6f, 0.005f), 0.0038f, WornKit.Brass);
                WornKit.Part(root, ItemKit.Slab(new Vector3(0.012f, 0.016f, 0.0035f)), Mat.Steel, WornKit.Iron * 1.5f, new Vector3(0f, -0.002f, 0.006f), Quaternion.identity);
                var ringAt = new Vector3(0f, -0.008f - ringR, 0.007f);
                WornKit.Part(root, ItemKit.Torus(ringR, 0.0022f, 32, 6), Mat.Steel, WornKit.Iron * 1.7f, ringAt, Quaternion.Euler(90f, 0f, 0f));
                var kinds = new List<KeyKind>();
                foreach (KeyKind k in System.Enum.GetValues(typeof(KeyKind))) if (k != KeyKind.None && (keys & Curios.Bit(k)) != 0) kinds.Add(k);
                float height = 0.008f + ringR * 2f;
                for (int i = 0; i < kinds.Count; i++)
                {
                    float a = kinds.Count == 1 ? 0f : Mathf.Lerp(-24f, 24f, i / (float)(kinds.Count - 1));
                    var q = Quaternion.Euler(0f, 0f, a);
                    var hang = MeshKit.Pivot(root, "Key", ringAt + q * new Vector3(0f, -ringR, 0.003f * (i - 1)), new Vector3(0f, 0f, a));
                    var model = MeshKit.Pivot(hang, "Model", Vector3.zero);
                    CharacterArt.BuildKey(model, kinds[i]);
                    var dims = WornKit.Fit(model, 0.1f, 0.014f, -0.004f);
                    height = Mathf.Max(height, 0.008f + ringR - (q * new Vector3(0f, -ringR - dims.y, 0f)).y);
                }
                return new Vector2(0.07f, height);
            });
            rack.Hull.Place(def.Yaw, def.Top, above, t.Dims.y, t.Dims.x, Lift, out var at, out var rot);
            var item = t.Instance(rack.Frame(def.Bone), "Worn" + Kind.Keys + "_" + Slot.Keys);
            item.localPosition = at;
            item.localRotation = rot;
            Record(rack, item, t.Local, Kind.Keys, Slot.Keys, false);
        }

        private static void Record(WornRack rack, Transform item, Bounds local, Kind kind, Slot slot, bool mythic)
        {
            var toTorso = Matrix4x4.TRS(item.localPosition, item.localRotation, Vector3.one);
            var rest = new Bounds(toTorso.MultiplyPoint3x4(local.center), Vector3.zero);
            for (int k = 0; k < 8; k++)
                rest.Encapsulate(toTorso.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f))));
            rack.Pieces.Add(new WornRack.Piece { Kind = kind, Slot = slot, Mythic = mythic, Rest = rest });
        }

        private static void Finish(WornRack rack)
        {
            var renderers = new List<Renderer>();
            foreach (var f in rack.Frames)
            {
                WornKit.Merge(f);
                foreach (var r in f.GetComponentsInChildren<Renderer>())
                {
                    if (rack.Shadows != ShadowCastingMode.On) r.shadowCastingMode = rack.Shadows;
                    renderers.Add(r);
                }
            }
            if (!rack.TryGetComponent<LODGroup>(out var lod)) lod = rack.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(CullHeight, renderers.ToArray()) });
            lod.RecalculateBounds();
        }

        public static WornCensus Census(HumanoidRig rig)
        {
            var c = new WornCensus();
            if (rig == null || !rig.TryGetComponent<WornRack>(out var rack)) return c;
            foreach (var p in rack.Pieces)
            {
                if (p.Kind == Kind.Relic) { c.Relics++; if (p.Mythic) { c.Mythics++; if (Prominent(p.Slot)) c.Prominent++; } }
                else if (p.Kind == Kind.Curio) c.Curios++;
                else c.Keys++;
                var centre = p.Rest.center;
                float radial = new Vector2(centre.x, centre.z).magnitude;
                c.Reach = Mathf.Max(c.Reach, radial - rack.Hull.Radius(Mathf.Atan2(centre.x, centre.z) * Mathf.Rad2Deg, p.Rest.min.y, p.Rest.max.y, 6f));
            }
            for (int i = 0; i < rack.Pieces.Count; i++)
                for (int j = i + 1; j < rack.Pieces.Count; j++)
                {
                    Bounds a = rack.Pieces[i].Rest, b = rack.Pieces[j].Rest;
                    var lo = Vector3.Max(a.min, b.min);
                    var hi = Vector3.Min(a.max, b.max);
                    if (hi.x <= lo.x || hi.y <= lo.y || hi.z <= lo.z) continue;
                    float shared = (hi.x - lo.x) * (hi.y - lo.y) * (hi.z - lo.z);
                    float smaller = Mathf.Min(a.size.x * a.size.y * a.size.z, b.size.x * b.size.y * b.size.z);
                    float o = shared / Mathf.Max(1e-7f, smaller);
                    if (o <= c.Overlap) continue;
                    c.Overlap = o;
                    c.Worst = rack.Pieces[i].Slot + "/" + rack.Pieces[j].Slot;
                }
            foreach (var f in rack.Frames)
            {
                if (f == null) continue;
                foreach (var r in f.GetComponentsInChildren<Renderer>())
                {
                    c.Renderers++;
                    if (r.enabled && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly) c.Shown++;
                    if (!r.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                    c.Triangles += WornLod.Triangles(mf.sharedMesh);
                    c.Draws += mf.sharedMesh.subMeshCount;
                }
            }
            return c;
        }
    }
}
