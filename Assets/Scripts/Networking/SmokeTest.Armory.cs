using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deepbound.Classes;
using Deepbound.Enemies;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private static readonly ClassId[] ArmoryClasses =
            { ClassId.Knight, ClassId.Mage, ClassId.Cleric, ClassId.Rogue, ClassId.Ranger, ClassId.Flagellant, ClassId.PlagueDoctor, ClassId.Gaoler };

        private IEnumerator ArmoryShots(string dir, NetworkPlayer local, FirstPersonMotor motor, DungeonDirector dd)
        {
            dd.ServerDebugStartFloor(1);
            yield return new WaitForSeconds(4f);
            foreach (var foe in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(f => f != null && f.IsSpawned && !f.IsDead)) foe.ServerStun(900f);
            var life = local.GetComponent<PlayerLife>();
            life.VeiledUntil = Time.time + 900f;
            var origin = new Vector3(4100f, 0f, -260f);
            var stage = new GameObject("ArmoryStage").transform;
            stage.position = origin;
            var floorGo = Art.MeshKit.Part(stage, "ArmoryStageStructure", Art.MeshKit.Box(new Vector3(14f, 1f, 14f)), Art.Mat.Flagstone, new Vector3(0f, -0.5f, 0f));
            floorGo.AddComponent<BoxCollider>();
            var cloth = Art.MeshKit.Part(stage, "Backdrop", Art.MeshKit.Box(new Vector3(8f, 4f, 0.05f)), Art.Mat.Cloth, new Vector3(0f, 2f, 1.6f));
            Art.ArtLibrary.Tint(cloth.GetComponent<Renderer>(), new Color(0.2f, 0.08f, 0.09f));

            void Lamp(Vector3 at, Color c, float intensity, float range, bool shadows)
            {
                var l = new GameObject("ArmoryLamp").AddComponent<Light>();
                l.transform.SetParent(stage, false);
                l.transform.localPosition = at;
                l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
                l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            }
            Lamp(new Vector3(-1.2f, 2.4f, -1.4f), new Color(1f, 0.88f, 0.72f), 2.6f, 6f, true);
            Lamp(new Vector3(1.6f, 1.6f, -1.2f), new Color(0.6f, 0.7f, 1f), 1.2f, 5f, false);
            Lamp(new Vector3(0.3f, 2.2f, 1.2f), new Color(1f, 0.78f, 0.55f), 1.4f, 3f, false);

            var cam = new GameObject("ArmoryCam").AddComponent<Camera>();
            cam.depth = 50f;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.03f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.05f);
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.enabled = false;

            motor.Teleport(origin + new Vector3(0f, 0.1f, -6f), Quaternion.identity);
            yield return new WaitForSeconds(0.6f);

            IEnumerator Frame(Transform root, string name, float topFraction = 1f, float yaw = 0f, float pitch = 8f)
            {
                var rends = root.GetComponentsInChildren<Renderer>();
                if (rends.Length == 0) yield break;
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                if (topFraction < 1f)
                {
                    var min = b.min; min.y = b.max.y - b.size.y * topFraction;
                    b.SetMinMax(min, b.max);
                }
                var dirTo = Quaternion.Euler(pitch, yaw, 0f) * Vector3.back;
                var look = Quaternion.LookRotation(-dirTo);
                Vector3 right = look * Vector3.right, up = look * Vector3.up;
                float sx = 0f, sy = 0f, sz = 0f;
                for (int c = 0; c < 8; c++)
                {
                    var corner = Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f));
                    sx = Mathf.Max(sx, Mathf.Abs(Vector3.Dot(corner, right)));
                    sy = Mathf.Max(sy, Mathf.Abs(Vector3.Dot(corner, up)));
                    sz = Mathf.Max(sz, Mathf.Abs(Vector3.Dot(corner, dirTo)));
                }
                float half = Mathf.Max(sy, sx / cam.aspect) * 1.12f;
                float dist = half / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) + sz;
                cam.transform.SetPositionAndRotation(b.center + dirTo * dist, look);
                cam.enabled = true;
                yield return new WaitForSeconds(0.25f);
                yield return Shot(dir, name);
                cam.enabled = false;
            }

            Transform Row(string name, float y = 0.05f)
            {
                var row = new GameObject(name).transform;
                row.SetParent(stage, false);
                row.localPosition = new Vector3(0f, y, 0f);
                return row;
            }

            foreach (var cls in ArmoryClasses)
            {
                var row = Row("Rack" + cls);
                for (int k = 1; k <= 2; k++)
                {
                    var slot = Art.MeshKit.Pivot(row, "Slot" + k, new Vector3((k - 1.5f) * 0.55f, 0.15f, 0f), new Vector3(0f, 90f, 0f));
                    Art.CharacterArt.BuildWeaponModel(slot, Weapons.FirstId + (int)cls * Weapons.PerClass + k, 1f, WeaponMark.None, 2);
                }
                string n = "W_rack_" + cls.ToString().ToLowerInvariant();
                yield return null;
                for (int k = 1; k <= 2; k++) Debug.Log($"[Gallery] model {n}_{k} {ModelStats(row.Find("Slot" + k))}");
                yield return Frame(row, n);
                yield return Frame(row, n + "_head", 0.45f, 25f);
                Destroy(row.gameObject);
            }

            foreach (var cls in ArmoryClasses)
            {
                var row = Row("Heir" + cls, 1f);
                var grip = Art.MeshKit.Pivot(row, "Grip", Vector3.zero, new Vector3(-90f, 0f, 0f));
                if (Art.CharacterArt.BuildHeirloomProp(cls, grip, row, new Color(0.55f, 0.15f, 0.12f)) == null) { Destroy(row.gameObject); continue; }
                yield return null;
                Debug.Log($"[Gallery] model W_heirloom_{cls.ToString().ToLowerInvariant()} {ModelStats(row)}");
                yield return Frame(row, "W_heirloom_" + cls.ToString().ToLowerInvariant(), 1f, 35f);
                Destroy(row.gameObject);
            }

            foreach (var cls in ArmoryClasses)
            {
                string n = "W_body_" + cls.ToString().ToLowerInvariant();
                for (int path = 0; path <= PathTriads.Path; path++)
                {
                    var row = Row("Body" + cls + path, 0f);
                    row.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    Art.CharacterArt.PathOverride = path;
                    var rig = NetworkPlayer.BuildBody(cls, row, new Color(0.55f, 0.15f, 0.12f), 0);
                    Art.CharacterArt.PathOverride = -1;
                    yield return null;
                    string pn = n + "_p" + path;
                    Debug.Log($"[Gallery] tris {pn} {WeaponTris(row)}");
                    yield return Frame(row, pn, 1f, 35f);
                    row.localRotation = Quaternion.identity;
                    yield return Frame(row, pn + "_back", 0.75f, 20f, 14f);
                    row.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    var main = rig.ArmR.Find("Grip");
                    if (main == null) main = rig.ArmL.Find("BowGrip");
                    if (main != null)
                    {
                        yield return Frame(main, pn + "_main", 1f, 75f);
                        yield return Frame(main, pn + "_main_top", 1f, 20f, 50f);
                    }
                    yield return Frame(rig.ArmL, pn + "_off", 1f, -45f);
                    var pulse = rig.GetComponent<Art.WeaponPulse>();
                    pulse.enabled = false;
                    rig.Play(Art.RigAction.Channel, 8f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Frame(main != null ? main : row, pn + "_pose", 1f, 75f);
                    pulse.enabled = true;
                    yield return new WaitForSeconds(0.1f);
                    yield return Frame(main != null ? main : row, pn + "_cast", 1f, 75f);
                    Destroy(row.gameObject);
                }
            }

            {
                var row = Row("Halo", 1f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f;
                    var arm = Art.MeshKit.Pivot(row, "HaloBlade" + i, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.03f, 0.42f), new Vector3(0f, a, -25f));
                    Art.ArmoryKit.HaloBlade(arm, new Color(0.82f, 0.62f, 0.25f), new Color(0.72f, 1.25f, 1.6f));
                }
                yield return Frame(row, "W_halo", 1f, 30f, 25f);
                yield return Frame(row.Find("HaloBlade0"), "W_halo_blade", 1f, 90f);
                Destroy(row.gameObject);
            }

            foreach (var (cls, k) in new[] { (ClassId.Knight, 1), (ClassId.Rogue, 1), (ClassId.Ranger, 2) })
            {
                var row = Row("Marks" + cls);
                for (int m = 0; m < 4; m++)
                {
                    var slot = Art.MeshKit.Pivot(row, "Mark" + m, new Vector3((m - 1.5f) * 0.42f, 0.15f, 0f), new Vector3(0f, 90f, 0f));
                    Art.CharacterArt.BuildWeaponModel(slot, Weapons.FirstId + (int)cls * Weapons.PerClass + k, 1f, (WeaponMark)m, 3);
                }
                yield return Frame(row, "W_marks_" + cls.ToString().ToLowerInvariant());
                Destroy(row.gameObject);
            }

            foreach (var (cls, k) in new[] { (ClassId.Knight, 2), (ClassId.Mage, 1) })
            {
                var row = Row("Rarity" + cls);
                for (int r = 0; r < Weapons.RarityCount; r++)
                {
                    var slot = Art.MeshKit.Pivot(row, "Rarity" + r, new Vector3((r - 1.5f) * 0.42f, 0.15f, 0f), new Vector3(0f, 90f, 0f));
                    Art.CharacterArt.BuildWeaponModel(slot, Weapons.FirstId + (int)cls * Weapons.PerClass + k, 1f, WeaponMark.None, r);
                }
                yield return Frame(row, "W_rarity_" + cls.ToString().ToLowerInvariant());
                Destroy(row.gameObject);
            }

            int petKinds = System.Enum.GetValues(typeof(PetCompanion.Kind)).Length;
            for (int s = 0; s * 3 < petKinds - 1; s++)
            {
                var row = Row("Pets" + s);
                for (int i = 0; i < 3; i++)
                {
                    int kind = s * 3 + i + 1;
                    if (kind >= petKinds) break;
                    var pet = PetCompanion.Model((PetCompanion.Kind)kind);
                    pet.SetParent(row, false);
                    pet.localPosition = new Vector3((i - 1f) * 0.75f, 0f, 0f);
                    pet.localRotation = Quaternion.Euler(0f, 205f, 0f);
                    pet.localScale = Vector3.one * PetCompanion.Size;
                    Debug.Log($"[Gallery] model W_pet_{(PetCompanion.Kind)kind} {ModelStats(pet)}");
                }
                yield return Frame(row, "W_pets_" + s.ToString("00"), 1f, 10f);
                Destroy(row.gameObject);
            }

            var drops = new List<NetworkBehaviour>();
            void Drop(int i, LootKind kind, int amount)
            {
                var d = dd.ServerDropLootGet(origin + new Vector3((i % 5 - 2f) * 0.75f, 0.05f, (i / 5) * -0.8f), kind, amount, settle: false, fixedSum: true);
                if (d != null) drops.Add(d);
            }
            Drop(0, LootKind.Gold, 6); Drop(1, LootKind.Gold, 18); Drop(2, LootKind.Gold, 45); Drop(3, LootKind.Embers, 4); Drop(4, LootKind.Embers, 20);
            Drop(5, LootKind.PotionHP, 1); Drop(6, LootKind.PotionMP, 1); Drop(7, LootKind.Sigil, 1); Drop(8, LootKind.Heirloom, 1); Drop(9, LootKind.Bone, 1);
            Drop(10, LootKind.Cloth, 1); Drop(11, LootKind.Iron, 1);
            Drop(12, LootKind.Heirloom, Weapons.Pack(Weapons.FirstId + (int)ClassId.Knight * Weapons.PerClass + 2, 1));
            Drop(13, LootKind.Heirloom, Weapons.WithMark(Weapons.Pack(Weapons.FirstId + (int)ClassId.Rogue * Weapons.PerClass + 1, 3), WeaponMark.Ravenous));
            Drop(14, LootKind.RareItem, 1);
            ulong me = NetworkManager.Singleton.LocalClientId;
            var armor = GearDrop.ServerSpawn(new GearItem(GearId.OssuaryPlate, 1, 1), me, origin + new Vector3(-1f, 0.05f, -2.4f));
            var charm = GearDrop.ServerSpawn(new GearItem(GearId.Bloodstone, 2, 1), me, origin + new Vector3(0f, 0.05f, -2.4f));
            var legend = GearDrop.ServerSpawn(new GearItem(GearId.WardensBulwark, 3, 1), me, origin + new Vector3(1f, 0.05f, -2.4f));
            drops.AddRange(new NetworkBehaviour[] { armor, charm, legend }.Where(g => g != null));
            yield return new WaitForSeconds(1.5f);
            for (int i = 0; i < drops.Count; i++) if (drops[i] != null) Debug.Log($"[Gallery] model W_drop_{i:00}_{drops[i].GetType().Name} {ModelStats(drops[i].transform)}");
            IEnumerator FrameDrops(IEnumerable<NetworkBehaviour> picked, string name)
            {
                var list = picked.Where(d => d != null).ToList();
                if (list.Count == 0) yield break;
                var b = new Bounds(list[0].transform.position + Vector3.up * 0.4f, Vector3.zero);
                foreach (var d in list) foreach (var r in d.GetComponentsInChildren<Renderer>()) if (r.bounds.size.y < 2f) b.Encapsulate(r.bounds);
                float half = Mathf.Max(b.extents.y, b.extents.x / cam.aspect) * 1.2f;
                float dist = half / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) + b.extents.z;
                var dirTo = Quaternion.Euler(22f, 0f, 0f) * Vector3.back;
                cam.transform.SetPositionAndRotation(b.center + dirTo * dist, Quaternion.LookRotation(-dirTo));
                cam.enabled = true;
                yield return new WaitForSeconds(0.25f);
                yield return Shot(dir, name);
                cam.enabled = false;
            }
            yield return FrameDrops(drops, "W_loot_all");
            for (int g = 0; g < 4; g++) yield return FrameDrops(g < 3 ? drops.Skip(g * 5).Take(5) : drops.Skip(15), "W_loot_" + g);
            foreach (var d in drops) if (d != null && d.IsSpawned) d.NetworkObject.Despawn();
            Destroy(cam.gameObject);

            var qp = local.GetComponent<PlayerProgress>();
            var classWas = qp.ClassId.Value;
            NetworkPlayer.DebugShowHands = true;
            motor.Teleport(origin + new Vector3(0f, 0.1f, -0.6f), Quaternion.identity);
            motor.SetPitch(6f);
            foreach (var cls in ArmoryClasses)
            {
                qp.ClassId.Value = cls;
                qp.ServerResetWeapons();
                yield return new WaitForSeconds(0.8f);
                yield return RebuildVisuals(local);
                string n = "W_vm_" + cls.ToString().ToLowerInvariant();
                yield return Shot(dir, n + "_base");
                for (int p = 1; p <= 3; p++)
                {
                    qp.WeaponPath.Value = (byte)p;
                    yield return RebuildVisuals(local);
                    yield return Shot(dir, n + "_path" + p);
                }
                qp.WeaponPath.Value = 0;
                for (int k = 0; k <= 2; k++)
                {
                    qp.ServerResetWeapons();
                    int id = k == 0 ? Weapons.HeirloomId(cls) : Weapons.FirstId + (int)cls * Weapons.PerClass + k;
                    if (id == 0 || !qp.ServerGiveWeapon(Weapons.Pack(id, 2))) continue;
                    qp.ServerEquip(1);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot(dir, n + k);
                }
            }
            qp.ServerResetWeapons();
            qp.ClassId.Value = classWas;
            NetworkPlayer.DebugShowHands = false;
            motor.SetPitch(0f);
            life.VeiledUntil = 0f;
            Destroy(stage.gameObject);
            dd.ServerDebugCamp();
            yield return new WaitForSeconds(3f);
        }

        private static string WeaponTris(Transform root)
        {
            int tris = 0;
            var parts = new Dictionary<string, int>();
            var renderers = new List<Renderer>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || !Art.WeaponPulse.OnWeapon(mf.transform, root)) continue;
                int n = MeshTris(mf.sharedMesh);
                tris += n;
                string key = System.Text.RegularExpressions.Regex.Replace(mf.name, "[0-9]+$", "");
                parts.TryGetValue(key, out int had);
                parts[key] = had + n;
                if (mf.TryGetComponent<Renderer>(out var r)) renderers.Add(r);
            }
            return tris + " " + RendererStats(renderers) + " " + string.Join(" ", parts.OrderByDescending(kv => kv.Value).Take(8).Select(kv => kv.Key + "=" + kv.Value));
        }

        private static string ModelStats(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>().Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToList();
            int tris = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh != null) tris += MeshTris(mf.sharedMesh);
            return tris + " " + RendererStats(renderers);
        }

        private static int MeshTris(Mesh mesh)
        {
            long n = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) n += mesh.GetIndexCount(i);
            return (int)(n / 3);
        }

        private static string RendererStats(List<Renderer> renderers) =>
            "renderers=" + renderers.Count + " materials=" + renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().Count();

        private static IEnumerator RebuildVisuals(NetworkPlayer local)
        {
            byte dye = local.CloakDye.Value;
            local.CloakDye.Value = (byte)(dye == 0 ? 1 : 0);
            yield return null;
            local.CloakDye.Value = dye;
            yield return new WaitForSeconds(0.8f);
        }
    }
}
