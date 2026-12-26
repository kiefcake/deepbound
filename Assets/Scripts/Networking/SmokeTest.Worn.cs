using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deepbound.Art;
using Deepbound.Classes;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private static readonly Relic[] WornSet =
        {
            Relic.VampiricFang, Relic.GamblersBones, Relic.ThunderSigil, Relic.FrostCharm, Relic.DominoSkull, Relic.EchoStone, Relic.WintersTooth, Relic.BlackCandle,
        };

        private const int WornBudget = 8500, WornRenderers = 25;

        private const float TeammateWait = 10f;

        private static byte AllKeys => (byte)(Curios.Bit(KeyKind.Bone) | Curios.Bit(KeyKind.Iron) | Curios.Bit(KeyKind.Gilded));

        private static string Describe(WornCensus c) =>
            c.Relics + " relics (" + c.Mythics + " mythic, " + c.Prominent + " on chest or back), curio " + c.Curios + ", keys " + c.Keys + ", " + c.Renderers + " renderers (" + c.Shown + " shown, " + c.Draws + " draws), "
            + c.Triangles + " tris, overlap " + c.Overlap.ToString("F2") + (c.Worst != null ? " (" + c.Worst + ")" : "") + ", reach " + c.Reach.ToString("F3");

        private IEnumerator WornChecks(NetworkPlayer local)
        {
            var prog = local.GetComponent<PlayerProgress>();
            var pouch = local.GetComponent<Flasks>();
            if (prog == null || pouch == null) { Log("worn items", "no progress or pouch", false); yield break; }
            var kept = new List<(Relic relic, int tier)>();
            for (int i = 0; i < prog.RelicCount; i++) kept.Add((prog.RelicAt(i), prog.RelicTierAt(i)));
            byte curio = pouch.CurioSlot.Value, charges = pouch.CurioCharges.Value, keys = pouch.Keys.Value;
            foreach (var k in kept) prog.ServerDebugRemoveRelic(k.relic);
            pouch.CurioSlot.Value = 0;
            pouch.Keys.Value = 0;
            yield return null;
            yield return null;
            var bare = local.WornNow;

            foreach (var r in WornSet) prog.ServerAddRelic(r);
            pouch.CurioSlot.Value = (byte)Curio.GraveLantern;
            pouch.Keys.Value = AllKeys;
            yield return null;
            yield return null;
            var full = local.WornNow;
            var slot = local.TrinketCos.Value > 0 && local.TrinketCos.Value <= TrinketArt.Count ? TrinketArt.SlotOf(local.TrinketCos.Value) : (TrinketArt.Slot?)null;
            int prominent = slot == TrinketArt.Slot.Chest || slot == TrinketArt.Slot.Back ? 1 : 2;
            bool ownerHidden = full.Shown == 0 || NetworkPlayer.DebugShowSelf;

            var proxyLoad = new WornLoadout { Curio = Curio.GraveLantern, Keys = AllKeys, Trinket = local.TrinketCos.Value };
            foreach (var r in WornSet) proxyLoad.Add(r);
            var proxyRoot = new GameObject("WornProxy").transform;
            proxyRoot.position = new Vector3(5600f, -4000f, 40f);
            var proxyRig = NetworkPlayer.BuildBody(prog.ClassId.Value, proxyRoot, Color.grey, 0, 0, 0, local.TrinketCos.Value);
            MeshKit.MergeRig(proxyRig);
            WornItems.Dress(proxyRig, proxyLoad, NetworkPlayer.WornShadows(false, false));
            var proxy = WornItems.Census(proxyRig);
            bool culled = proxyRig.TryGetComponent<LODGroup>(out var lod) && lod.lodCount == 1;
            Destroy(proxyRoot.gameObject);
            bool proxyOk = proxy.Relics == WornSet.Length && proxy.Curios == 1 && proxy.Keys == 1 && proxy.Renderers > 0 && proxy.Shown == proxy.Renderers && culled;

            NetworkPlayer other = null;
            for (float t = 0f; t < TeammateWait && other == null; t += 0.1f)
            {
                other = FindObjectsByType<NetworkPlayer>(FindObjectsSortMode.None).FirstOrDefault(p => p != local && p.IsSpawned && p.Rig != null);
                if (other == null) yield return new WaitForSeconds(0.1f);
            }
            string remoteText = "no second player after " + TeammateWait.ToString("F0") + " s";
            bool remoteOk = false;
            if (other != null && other.TryGetComponent<PlayerProgress>(out var otherProg) && other.TryGetComponent<Flasks>(out var otherPouch))
            {
                var otherKept = new List<(Relic relic, int tier)>();
                for (int i = 0; i < otherProg.RelicCount; i++) otherKept.Add((otherProg.RelicAt(i), otherProg.RelicTierAt(i)));
                byte oc = otherPouch.CurioSlot.Value, och = otherPouch.CurioCharges.Value, ok = otherPouch.Keys.Value;
                foreach (var k in otherKept) otherProg.ServerDebugRemoveRelic(k.relic);
                foreach (var r in new[] { Relic.EchoStone, Relic.GamblersBones, Relic.FrostCharm }) otherProg.ServerAddRelic(r);
                otherPouch.CurioSlot.Value = (byte)Curio.MirrorShard;
                otherPouch.Keys.Value = Curios.Bit(KeyKind.Iron);
                yield return null;
                yield return null;
                var seen = other.WornNow;
                remoteOk = seen.Relics == 3 && seen.Mythics == 1 && seen.Curios == 1 && seen.Keys == 1 && seen.Shown == seen.Renderers && seen.Renderers > 0;
                remoteText = "client's player on the host " + Describe(seen);
                foreach (var r in new[] { Relic.EchoStone, Relic.GamblersBones, Relic.FrostCharm }) otherProg.ServerDebugRemoveRelic(r);
                foreach (var k in otherKept) otherProg.ServerAddRelic(k.relic, k.tier);
                otherPouch.CurioSlot.Value = oc;
                otherPouch.CurioCharges.Value = och;
                otherPouch.Keys.Value = ok;
            }

            foreach (var r in WornSet) prog.ServerDebugRemoveRelic(r);
            pouch.CurioSlot.Value = 0;
            pouch.Keys.Value = 0;
            yield return null;
            yield return null;
            var cleared = local.WornNow;
            foreach (var k in kept) prog.ServerAddRelic(k.relic, k.tier);
            pouch.CurioSlot.Value = curio;
            pouch.CurioCharges.Value = charges;
            pouch.Keys.Value = keys;

            bool fullOk = full.Relics == WornSet.Length && full.Mythics == 2 && full.Prominent == prominent && full.Curios == 1 && full.Keys == 1 && full.Renderers > 0 && full.Renderers <= WornRenderers
                && full.Triangles <= WornBudget && full.Overlap < 0.2f && full.Reach < 0.1f;
            bool gone = cleared.Relics + cleared.Curios + cleared.Keys == 0 && cleared.Renderers == 0;
            Log("worn items", "bare " + bare.Relics + "; carried " + Describe(full) + "; owner view hidden " + ownerHidden + "; proxy teammate " + Describe(proxy) + ", culled by distance " + culled + "; " + remoteText + "; cleared " + cleared.Renderers + " renderers",
                bare.Relics + bare.Curios + bare.Keys == 0 && fullOk && ownerHidden && proxyOk && remoteOk && gone);
        }

        private static WornLoadout GalleryLoadout(int index, int trinket)
        {
            var load = new WornLoadout { Trinket = trinket };
            var mythics = Relics.All.Where(MythicRelics.IsMythic).ToArray();
            var plain = Relics.All.Except(mythics).ToArray();
            for (int k = 0; k < 6; k++) load.Add(plain[(index * 6 + k * 7) % plain.Length]);
            load.Add(mythics[index * 2 % mythics.Length]);
            load.Add(mythics[(index * 2 + 1) % mythics.Length]);
            load.Curio = (Curio)(1 + index % Curios.Count);
            load.Keys = AllKeys;
            return load;
        }

        private static IEnumerator WornShots(string dir)
        {
            var stageAt = new Vector3(5600f, -4000f, 0f);
            var stage = new GameObject("WornStage").transform;
            var floor = new MeshKit.Batcher();
            floor.Add(MeshKit.Cylinder(4f, 4f, 0.2f, 32), Mat.Cloth + "#" + ColorUtility.ToHtmlStringRGB(new Color(0.16f, 0.15f, 0.15f)), Matrix4x4.Translate(stageAt + Vector3.down * 0.2f));
            floor.Build(stage, "StageFloor", collide: false);
            var cam = new GameObject("WornCam").AddComponent<Camera>();
            cam.transform.SetParent(stage, false);
            cam.depth = 50f;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.03f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.075f);
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            Light Lamp(Color c, bool shadows)
            {
                var l = new GameObject("WornLamp").AddComponent<Light>();
                l.transform.SetParent(stage, false);
                l.type = LightType.Point;
                l.color = c;
                l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
                return l;
            }
            var key = Lamp(new Color(1f, 0.9f, 0.78f), true);
            var fill = Lamp(new Color(0.62f, 0.7f, 1f), false);
            var rim = Lamp(new Color(1f, 0.86f, 0.7f), false);
            void Place(Light l, Vector3 at, Vector3 centre, float strength)
            {
                l.transform.position = at;
                float d = Vector3.Distance(at, centre);
                l.range = d * 2.5f;
                l.intensity = strength * d * d / 12f;
            }
            IEnumerator Frame(Bounds focus, string name, float yaw, float pitch)
            {
                float lit = Mathf.Max(0.45f, focus.extents.magnitude);
                var look = Quaternion.Euler(pitch, yaw, 0f);
                var flat = Quaternion.Euler(0f, yaw, 0f);
                var c = focus.center;
                Vector3 forward = look * Vector3.forward, right = look * Vector3.right, up = look * Vector3.up;
                float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanH = tanV * cam.aspect, dist = 0.3f;
                for (int k = 0; k < 8; k++)
                {
                    var o = Vector3.Scale(focus.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f));
                    float depth = Vector3.Dot(o, forward);
                    dist = Mathf.Max(dist, Mathf.Abs(Vector3.Dot(o, right)) / tanH - depth, Mathf.Abs(Vector3.Dot(o, up)) / tanV - depth);
                }
                cam.transform.SetPositionAndRotation(c - forward * dist * 1.08f, look);
                Place(key, c + flat * new Vector3(-lit * 2.2f, lit * 2.4f, -lit * 2.4f), c, 9f);
                Place(fill, c + flat * new Vector3(lit * 2.6f, lit * 0.6f, -lit * 2f), c, 3.5f);
                Place(rim, c + flat * new Vector3(lit, lit * 2.2f, lit * 2.6f), c, 7f);
                yield return null;
                yield return Shot(dir, name);
            }

            var classes = (ClassId[])System.Enum.GetValues(typeof(ClassId));
            var trinkets = new[] { 6, 23, 15, 19 };
            for (int i = 0; i < classes.Length + trinkets.Length; i++)
            {
                bool variant = i >= classes.Length;
                var cls = classes[variant ? (i - classes.Length) * 2 % classes.Length : i];
                int trinket = variant ? trinkets[i - classes.Length] : 0;
                var holder = new GameObject("Wearer").transform;
                holder.SetParent(stage, false);
                holder.position = stageAt;
                var rig = NetworkPlayer.BuildBody(cls, holder, new Color(0.45f, 0.12f, 0.1f), 0, 0, 0, trinket);
                MeshKit.MergeRig(rig);
                yield return new WaitForSeconds(0.2f);
                var hips = rig.Hips != null ? rig.Hips.position : stageAt + Vector3.up;
                var upper = new Bounds(hips + new Vector3(0f, 0.17f, 0f), new Vector3(0.66f, 0.8f, 0.66f));
                string nm = "P_" + (variant ? "t" + trinket + "_" : "") + cls;
                if (!variant) yield return Frame(upper, nm + "_0bare", 200f, 6f);
                var load = GalleryLoadout(i, trinket);
                WornItems.Dress(rig, load, ShadowCastingMode.On);
                yield return null;
                Debug.Log("[Gallery] worn " + nm + ": " + string.Join(", ", load.Relics.Take(load.RelicCount)) + ", " + load.Curio + "; " + Describe(WornItems.Census(rig)));
                if (!variant)
                {
                    var whole = new Bounds(stageAt + Vector3.up * 0.95f, new Vector3(0.9f, 1.95f, 0.9f));
                    yield return Frame(whole, nm + "_1full", 200f, 8f);
                }
                yield return Frame(upper, nm + "_2front", 200f, 6f);
                yield return Frame(upper, nm + "_3right", 255f, 4f);
                yield return Frame(upper, nm + "_4back", 20f, 8f);
                if (!variant) yield return Frame(upper, nm + "_5left", 115f, 4f);
                Destroy(holder.gameObject);
            }
            Destroy(stage.gameObject);
        }
    }
}
