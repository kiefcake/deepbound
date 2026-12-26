using Deepbound.Art;
using Deepbound.Enemies;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.World
{
    public class Sarcophagus : NetworkBehaviour
    {
        private const float WakeRange = 4.5f;

        public readonly NetworkVariable<bool> Opened = new NetworkVariable<bool>();

        private static readonly System.Collections.Generic.List<Sarcophagus> All = new System.Collections.Generic.List<Sarcophagus>();

        private NetworkObject occupantPrefab;
        private int players = 1, depth, roomId = -1;
        private float wakeAt = -1f, rattleUntil;
        private Transform lid;
        private float open, openVel;

        public bool HasOccupant => occupantPrefab != null;

        public bool Scheduled => wakeAt >= 0f;

        public string DebugState()
        {
            string players = "";
            foreach (var p in PlayerLife.All)
                if (p != null) players += p.name + "@" + Vector3.Distance(p.transform.position, transform.position).ToString("F1") + (p.Targetable ? "" : "(untargetable)") + " ";
            return "enabled " + isActiveAndEnabled + ", last tick " + (Time.time - lastTick).ToString("F2") + "s ago, room " + roomId + ", players " + players.Trim();
        }
        private float lastTick = -99f;

        public void ServerLoad(NetworkObject prefab, int playerCount, int floorDepth, int room)
        {
            occupantPrefab = prefab;
            players = playerCount;
            depth = floorDepth;
            roomId = room;
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            BuildVisual();
        }

        public override void OnNetworkDespawn() => All.Remove(this);

        public override void OnDestroy()
        {
            All.Remove(this);
            base.OnDestroy();
        }

        private void WakeTheCrypt()
        {
            var rest = All.FindAll(s => s != null && s != this && s.roomId == roomId && !s.Opened.Value && s.wakeAt < 0f);
            rest.Sort((a, b) => Vector3.Distance(a.transform.position, transform.position).CompareTo(Vector3.Distance(b.transform.position, transform.position)));
            for (int i = 0; i < rest.Count; i++) rest[i].wakeAt = Time.time + 2.2f + (i / 2) * 2.6f;
        }

        private void Update()
        {
            Spring.Step(ref open, ref openVel, Opened.Value ? 1f : 0f, 40f, 7f, Time.deltaTime);
            if (lid != null)
            {
                lid.localPosition = new Vector3(0.7f * open, 0.9f - 0.6f * open, 0f);
                lid.localRotation = Quaternion.Euler(0f, 0f, -35f * open);
            }

            if (lid != null && Time.time < rattleUntil)
                lid.localPosition += new Vector3(Random.Range(-0.02f, 0.02f), Random.Range(0f, 0.03f), Random.Range(-0.02f, 0.02f));

            if (!IsServer || Opened.Value || occupantPrefab == null) return;
            lastTick = Time.time;
            if (wakeAt >= 0f)
            {
                if (Time.time >= wakeAt - 0.9f && rattleUntil < Time.time) { rattleUntil = wakeAt; RattleRpc(wakeAt - Time.time); }
                if (Time.time >= wakeAt) Wake();
                return;
            }
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                if (Vector3.Distance(p.transform.position, transform.position) > WakeRange) continue;
                Wake();
                WakeTheCrypt();
                return;
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RattleRpc(float seconds)
        {
            rattleUntil = Time.time + seconds;
            Sfx.Play(Sound.Rattle, transform.position + Vector3.up, 0.8f, 0.7f);
        }

        private void Wake()
        {
            Opened.Value = true;
            var at = transform.position + transform.forward * 1.3f;
            if (NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas)) at = hit.position;
            var obj = Instantiate(occupantPrefab, at, transform.rotation);
            obj.Spawn(destroyWithScene: true);
            var brain = obj.GetComponent<EnemyBrain>();
            brain.ServerScale(players, depth);
            brain.ServerAggroNearest();
            WakeFxRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void WakeFxRpc()
        {
            Sfx.Play(Sound.Slam, transform.position + Vector3.up, 0.7f, 1.4f);
            BoneBurst.Spawn(transform.position + Vector3.up * 0.4f, 0.7f, false, Mat.Rubble);
        }

        private void BuildVisual()
        {
            var visual = PropTemplates.Place("sarcophagus", BuildModel, transform, transform.position, transform.rotation).transform;
            lid = visual.Find("Lid");
        }

        private static GameObject BuildModel(Transform holder)
        {
            var root = MeshKit.Pivot(holder, "SarcophagusModel", Vector3.zero);
            var stone = new Color(0.74f, 0.72f, 0.68f);
            var dark = stone * 0.55f;
            PropKit.Block(root, "Plinth", new Vector3(2.36f, 0.12f, 1.11f), Mat.StoneWall, dark, new Vector3(0f, 0.06f, 0f), default, 0.02f);
            PropKit.Block(root, "Base", new Vector3(2.2f, 0.62f, 0.95f), Mat.StoneWall, stone, new Vector3(0f, 0.43f, 0f), default, 0.02f);
            PropKit.Block(root, "Cornice", new Vector3(2.27f, 0.07f, 1.02f), Mat.StoneWall, stone, new Vector3(0f, 0.765f, 0f), default, 0.02f);
            PropKit.Put(root, "Hollow", MeshKit.Box(new Vector3(2.02f, 0.01f, 0.78f)), Mat.Dark, PropKit.Soot, new Vector3(0f, 0.8f, 0f));
            foreach (float z in new[] { -1f, 1f })
            {
                var rot = Quaternion.Euler(0f, z > 0f ? 0f : 180f, 0f);
                PropKit.Moulding(root, "Skirt", new Vector3(0f, 0.12f, z * 0.44f), rot, 2.3f, 0.07f, 0.08f, Mat.StoneWall, dark);
                PropKit.Arcade(root, "Arcade", new Vector3(0f, 0.45f, z * 0.476f), rot, 5, 1.86f, 0.44f, Mat.StoneWall, stone, dark, stone);
            }
            foreach (float x in new[] { -1f, 1f })
            {
                var rot = Quaternion.Euler(0f, x * 90f, 0f);
                PropKit.Moulding(root, "Skirt", new Vector3(x * 1.06f, 0.12f, 0f), rot, 1.05f, 0.07f, 0.08f, Mat.StoneWall, dark);
                PropKit.Put(root, "Shield", PropKit.Extrude("tombShield", new[] { new Vector2(-0.17f, 0.2f), new Vector2(0.17f, 0.2f), new Vector2(0.16f, -0.02f), new Vector2(0.08f, -0.16f), new Vector2(0f, -0.21f), new Vector2(-0.08f, -0.16f), new Vector2(-0.16f, -0.02f) }, 0.04f),
                    Mat.StoneWall, stone, new Vector3(x * 1.11f, 0.45f, 0f), new Vector3(0f, 0f, 0f));
                PropKit.Block(root, "ShieldCross", new Vector3(0.05f, 0.05f, 0.28f), Mat.StoneWall, dark, new Vector3(x * 1.135f, 0.46f, 0f), default, 0.008f);
                PropKit.Block(root, "ShieldCross", new Vector3(0.05f, 0.3f, 0.05f), Mat.StoneWall, dark, new Vector3(x * 1.135f, 0.44f, 0f), default, 0.008f);
                foreach (float z in new[] { -1f, 1f })
                    PropKit.Block(root, "Pilaster", new Vector3(0.12f, 0.62f, 0.12f), Mat.StoneWall, stone, new Vector3(x * 1.08f, 0.43f, z * 0.455f), default, 0.02f);
            }

            var lid = MeshKit.Pivot(root, "Lid", new Vector3(0f, 0.9f, 0f));
            PropKit.Block(lid, "Slab", new Vector3(2.3f, 0.12f, 1.05f), Mat.StoneWall, stone, new Vector3(0f, -0.04f, 0f), default, 0.02f);
            PropKit.Put(lid, "Roof", PropKit.Extrude("tombRoof", new[] { new Vector2(-0.525f, 0f), new Vector2(0.525f, 0f), new Vector2(0.44f, 0.08f), new Vector2(-0.44f, 0.08f) }, 2.3f), Mat.StoneWall, stone, new Vector3(0f, 0.02f, 0f));
            var effigy = new Color(0.86f, 0.82f, 0.74f);
            PropKit.Block(lid, "Pillow", new Vector3(0.3f, 0.07f, 0.44f), Mat.StoneWall, effigy, new Vector3(-0.84f, 0.135f, 0f), new Vector3(0f, 0f, -4f), 0.025f);
            foreach (float z in new[] { -0.2f, 0.2f }) PropKit.Put(lid, "Tassel", ItemKit.Orb(0.025f, 10, 6), Mat.StoneWall, effigy, new Vector3(-0.98f, 0.13f, z));
            PropKit.Put(lid, "Head", ItemKit.Orb(0.11f, 14, 10), Mat.StoneWall, effigy, new Vector3(-0.8f, 0.26f, 0f), Vector3.zero, new Vector3(1.05f, 0.95f, 0.88f));
            PropKit.Put(lid, "Coif", ItemKit.Lathe("effigyCoif", new[] { new Vector2(0.125f, -0.06f), new Vector2(0.128f, 0.03f), new Vector2(0.1f, 0.09f), new Vector2(0.05f, 0.12f), new Vector2(0f, 0.125f) }, 10, true, 240f),
                Mat.StoneWall, effigy, new Vector3(-0.82f, 0.26f, 0f), new Vector3(0f, 0f, 90f));
            PropKit.Put(lid, "Body", ItemKit.Lathe("effigyBody", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.11f, 0.02f), new Vector2(0.14f, 0.2f), new Vector2(0.17f, 0.5f), new Vector2(0.2f, 0.8f), new Vector2(0.22f, 1.05f), new Vector2(0.2f, 1.25f), new Vector2(0.09f, 1.34f), new Vector2(0f, 1.36f),
            }, 10), Mat.StoneWall, effigy, new Vector3(0.68f, 0.13f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.55f, 1f, 1f));
            foreach (float z in new[] { -1f, 1f })
                PropKit.Put(lid, "Foot", ItemKit.Orb(0.06f, 10, 6), Mat.StoneWall, effigy, new Vector3(0.7f, 0.2f, z * 0.07f), Vector3.zero, new Vector3(0.7f, 1.6f, 0.9f));
            PropKit.Block(lid, "Hound", new Vector3(0.16f, 0.12f, 0.26f), Mat.StoneWall, effigy, new Vector3(0.88f, 0.16f, 0f), default, 0.03f);
            PropKit.Put(lid, "HoundHead", ItemKit.Orb(0.065f, 10, 6), Mat.StoneWall, effigy, new Vector3(0.9f, 0.24f, 0.1f), Vector3.zero, new Vector3(1f, 0.9f, 1.3f));
            PropKit.Block(lid, "Blade", new Vector3(0.82f, 0.016f, 0.05f), Mat.StoneWall, effigy, new Vector3(0.12f, 0.265f, 0f), default, 0.006f);
            PropKit.Block(lid, "Guard", new Vector3(0.04f, 0.03f, 0.22f), Mat.StoneWall, effigy, new Vector3(-0.32f, 0.27f, 0f), default, 0.008f);
            PropKit.Put(lid, "Pommel", ItemKit.Orb(0.03f, 10, 6), Mat.StoneWall, effigy, new Vector3(-0.46f, 0.27f, 0f));
            PropKit.Put(lid, "Hands", ItemKit.Orb(0.05f, 10, 8), Mat.StoneWall, effigy, new Vector3(-0.39f, 0.28f, 0f), Vector3.zero, new Vector3(1.5f, 0.7f, 1.2f));
            MeshKit.MergeParts(root);
            return root.gameObject;
        }
    }
}
