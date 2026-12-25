using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class Chest : Interactable
    {
        [SerializeField] private NetworkObject lootPrefab;
        public readonly NetworkVariable<bool> Opened = new NetworkVariable<bool>();

        public readonly NetworkVariable<bool> Mimic = new NetworkVariable<bool>();
        public readonly NetworkVariable<byte> Lock = new NetworkVariable<byte>();
        public KeyKind LockKind => (KeyKind)Lock.Value;
        private Transform lockVisual;
        private float nextBreath, nextRattle;

        private Transform lid;
        private float breathUntil;
        private float lidAngle, lidVel, openedAt = -10f;
        private Renderer gleam;
        private Light gleamLight;

        public void SetLootPrefab(NetworkObject prefab) => lootPrefab = prefab;

        public override string Prompt(PlayerProgress who)
        {
            if (Opened.Value) return null;
            if (Lock.Value == 0) return "Open the chest";
            var name = Curios.KeyName(LockKind);
            return who != null && who.TryGetComponent<Flasks>(out var ring) && ring.HasKey(LockKind) ? "Unlock the coffer with the " + name : "Locked: needs a " + name;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            BuildVisual();
            Lock.OnValueChanged += (_, now) => ShowLock((KeyKind)now);
            ShowLock(LockKind);
        }

        private void ShowLock(KeyKind kind)
        {
            if (lockVisual != null)
            {
                Destroy(lockVisual.gameObject);
                lockVisual = null;
                var at = transform.position + transform.forward * 0.45f + Vector3.up * 0.45f;
                Sfx.Play(Sound.Chain, at, 0.9f, 0.8f);
                Vfx.Embers(at, 16, new Color(0.8f, 0.8f, 0.85f), 3f, 0.05f, 0.8f);
            }
            if (kind != KeyKind.None) lockVisual = CharacterArt.BuildCofferLock(transform, kind);
        }

        public void ServerSetLock(KeyKind kind) => Lock.Value = (byte)kind;

        protected override void ServerUse(PlayerProgress who)
        {
            if (Mimic.Value && DungeonDirector.Instance != null)
            {
                DungeonDirector.Instance.ServerSpringMimic(this, who.GetComponent<Health>());
                return;
            }
            var locked = LockKind;
            if (locked != KeyKind.None)
            {
                if (!who.TryGetComponent<Flasks>(out var ring) || !ring.ServerTakeKey(locked))
                {
                    RattleRpc();
                    return;
                }
                Lock.Value = 0;
                ServerHoard(locked);
            }
            Opened.Value = true;
            DungeonDirector.Instance?.QuestOnChest();
            Player.PetPerks.ServerChestOpened(transform.position);
            int depth = Mathf.Max(0, DungeonDirector.Instance != null ? DungeonDirector.Instance.Floor.Value.y : 0);
            LootDrop.ServerSpawnFromTable(lootPrefab, LootTable.Chest, transform.position + transform.forward * 1.1f, 1f + 0.5f * DungeonDirector.Tier(depth), Enemies.Difficulty.FixedLootShare(Enemies.Difficulty.Party));
            GearDrop.ServerSpawnForParty(transform.position + transform.forward * 1.6f, 0.4f, 0);
            OpenFxRpc();
        }

        private void ServerHoard(KeyKind kind)
        {
            var dd = DungeonDirector.Instance;
            if (dd == null) return;
            var front = transform.position + transform.forward * 1.3f + Vector3.up * 0.5f;
            Vector3 Spot(int i) => front + Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 0.7f;
            dd.ServerDropLoot(front, LootKind.Curio, (int)Curios.Random());
            if (kind >= KeyKind.Iron)
                for (int i = 0; i < Enemies.Difficulty.Party; i++) dd.ServerDropLoot(Spot(i), LootKind.Embers, Enemies.Difficulty.Embers(20));
            if (kind == KeyKind.Gilded)
            {
                dd.ServerDropLoot(Spot(4), LootKind.Heirloom, 1);
                dd.ServerOfferRelics(Spot(2), transform.position);
            }
            dd.ServerFeedAll("The " + Curios.KeyName(kind).ToLowerInvariant() + " turns; the coffer gives up its hoard", Curios.KeyColor(kind));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RattleRpc()
        {
            if (Time.time < nextRattle) return;
            nextRattle = Time.time + 0.6f;
            var at = transform.position + transform.forward * 0.45f + Vector3.up * 0.45f;
            Sfx.Play(Sound.Chain, at, 0.8f, 1.3f);
            Sfx.Play(Sound.Creak, at, 0.4f, 1.6f);
            if (lockVisual != null) lockVisual.localRotation = Quaternion.Euler(0f, Random.Range(-4f, 4f), 0f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void OpenFxRpc()
        {
            Sfx.Play(Sound.Chest, transform.position + Vector3.up * 0.8f, 0.9f, 0.9f);
            Sfx.Play(Sound.Creak, transform.position + Vector3.up * 0.8f, 0.5f, 1.1f);
            Sfx.Play(Sound.Coins, transform.position + Vector3.up, 1f, 0.8f);

            var gold = new Color(1f, 0.78f, 0.35f);
            var mouth = transform.position + Vector3.up * 0.7f;
            Vfx.Flash(mouth, gold, 4f, 5f, 0.5f);
            Vfx.Embers(mouth, 18, gold, 3.5f, 0.05f, 1.1f);
            openedAt = Time.time;
        }

        private void Update()
        {
            if (lid == null) return;

            float target = Opened.Value ? -110f : 0f;
            if (Mimic.Value && !Opened.Value)
            {
                if (Time.time >= nextBreath)
                {
                    nextBreath = Time.time + Random.Range(5f, 9f);
                    breathUntil = Time.time + 0.9f;
                    var cam = Art.ViewCamera.Current;
                    if (cam != null && Vector3.Distance(cam.transform.position, transform.position) < 12f)
                        Sfx.Play(Sound.Whisper, transform.position + Vector3.up * 0.6f, 0.5f, 0.45f);
                }
                if (Time.time < breathUntil) target = -9f * Mathf.Sin((breathUntil - Time.time) / 0.9f * Mathf.PI);
            }
            if (Opened.Value)
            {
                lidVel += ((target - lidAngle) * 140f - lidVel * 11f) * Time.deltaTime;
                lidAngle += lidVel * Time.deltaTime;
                if (lidAngle < -122f) { lidAngle = -122f; lidVel = Mathf.Abs(lidVel) * 0.35f; }
            }
            else lidAngle = Mathf.MoveTowards(lidAngle, target, Time.deltaTime * 260f);
            lid.localRotation = Quaternion.Euler(lidAngle, 0f, 0f);
            if (gleam != null)
            {
                float since = Time.time - openedAt;
                float k = Opened.Value ? (since < 1f ? 2f - since * 0.8f : 1.2f) : 1f + Mathf.Sin(Time.time * 2f) * 0.2f;
                gleamLight.intensity = 1.8f * k;
            }
        }

        private void BuildVisual()
        {
            var wood = PropKit.Oak;
            var iron = PropKit.DarkIron;
            var body = new Vector3(1.1f, 0.48f, 0.7f);
            var mid = new Vector3(0f, 0.36f, 0f);
            PropKit.BunFeet(transform, Vector3.zero, new Vector2(0.5f, 0.3f), 0.055f, iron);
            PropKit.Block(transform, "Plinth", new Vector3(1.16f, 0.06f, 0.76f), Mat.Wood, PropKit.DarkOak, new Vector3(0f, 0.08f, 0f), default, 0.014f);
            PropKit.Block(transform, "PlinthStep", new Vector3(1.13f, 0.025f, 0.73f), Mat.Wood, PropKit.DarkOak * 1.1f, new Vector3(0f, 0.122f, 0f), default, 0.008f);
            PropKit.PlankWalls(transform, mid, body, 3, wood, 3);
            PropKit.CornerGuards(transform, mid, body + new Vector3(0.012f, 0f, 0.012f), 0.075f, iron, 2);
            foreach (float x in new[] { -0.33f, 0.33f })
                foreach (float z in new[] { -1f, 1f })
                    PropKit.Strap(transform, "Band", new Vector3(x, 0.125f, z * 0.358f), new Vector3(x, 0.598f, z * 0.358f), new Vector3(0f, 0f, z), 0.07f, 0.012f, iron, 3);
            foreach (float x in new[] { -1f, 1f })
            {
                PropKit.Strap(transform, "SideBand", new Vector3(x * 0.558f, 0.47f, -0.27f), new Vector3(x * 0.558f, 0.47f, 0.27f), new Vector3(x, 0f, 0f), 0.06f, 0.01f, iron, 3);
                PropKit.RingPull(transform, "Handle", new Vector3(x * 0.566f, 0.5f, 0f), new Vector3(x, 0f, 0f), 0.075f, iron);
            }
            PropKit.LockPlate(transform, "Lock", new Vector3(0f, 0.47f, 0.362f), Vector3.forward, Vector3.up, 0.15f, PropKit.Brass);

            lid = MeshKit.Pivot(transform, "LidHinge", new Vector3(0f, 0.6f, -0.36f));
            PropKit.ArchLid(lid, 1.12f, 0.72f, 0.05f, 0.185f, wood, iron, new[] { -0.33f, 0.33f }, 5, 11);
            PropKit.Put(lid, "Hasp", PropKit.Bevel(new Vector3(0.065f, 0.13f, 0.012f), 0.004f), Mat.Gold, PropKit.Brass, new Vector3(0f, -0.035f, 0.734f));
            PropKit.Put(lid, "HaspLoop", ItemKit.Torus(0.022f, 0.006f, 12, 5), Mat.Gold, PropKit.Brass, new Vector3(0f, -0.085f, 0.742f), new Vector3(0f, 0f, 90f));
            PropKit.RivetRow(lid, "HaspRivet", new Vector3(0f, 0.02f, 0.74f), new Vector3(0f, -0.02f, 0.74f), Vector3.forward, 2, 0.009f, PropKit.Brass);
            foreach (float x in new[] { -0.33f, 0.33f })
                PropKit.StrapHinge(transform, "Hinge", new Vector3(x, 0.6f, -0.37f), Vector3.down, Vector3.back, 0.2f, 0.05f, iron);

            var hoard = MeshKit.Pivot(transform, "Hoard", new Vector3(0f, 0.575f, 0f));
            PropKit.Put(hoard, "Heap", MeshKit.Lathe("chestHeap", new[] { new Vector2(0f, 0.075f), new Vector2(0.25f, 0.06f), new Vector2(0.4f, 0.03f), new Vector2(0.46f, 0f), new Vector2(0f, 0f) }, 14, false),
                Mat.Gold, ItemKit.Gold * 0.85f, Vector3.zero, Vector3.zero, new Vector3(1.12f, 1f, 0.68f));
            var coin = MeshKit.Cylinder(0.032f, 0.032f, 0.006f, 8);
            var rng = new System.Random(5);
            for (int i = 0; i < 16; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble()) * 0.42f;
                var at = new Vector3(Mathf.Cos(a) * r * 1.1f, 0.072f * (1f - r / 0.46f) + 0.006f, Mathf.Sin(a) * r * 0.66f);
                PropKit.Put(hoard, "Coin", coin, Mat.Gold, ItemKit.Gold, at, new Vector3((float)rng.NextDouble() * 30f - 15f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 30f - 15f));
            }
            for (int i = 0; i < 5; i++) PropKit.Put(hoard, "Coin", coin, Mat.Gold, ItemKit.Gold * 0.95f, new Vector3(0.24f, 0.05f + i * 0.007f, -0.1f), new Vector3(0f, i * 31f, 0f));
            PropKit.Put(hoard, "Goblet", MeshKit.Lathe("chestGoblet", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.04f, 0f), new Vector2(0.035f, 0.01f), new Vector2(0.008f, 0.03f), new Vector2(0.008f, 0.07f), new Vector2(0.03f, 0.085f), new Vector2(0.045f, 0.13f), new Vector2(0.04f, 0.13f), new Vector2(0f, 0.095f),
            }, 12, false), Mat.Gold, ItemKit.Gold, new Vector3(-0.26f, 0.03f, 0.06f), new Vector3(0f, 30f, 62f));
            gleam = PropKit.Glow(hoard, "Gleam", ItemKit.Gem(0.03f, 0.03f, 8), new Color(1f, 0.25f, 0.2f) * 1.5f, new Vector3(0.08f, 0.078f, 0.05f), new Vector3(20f, 0f, 10f));
            PropKit.Glow(hoard, "Gem", ItemKit.Gem(0.024f, 0.024f, 8), new Color(0.3f, 0.75f, 1f) * 1.4f, new Vector3(-0.1f, 0.07f, -0.08f), new Vector3(-15f, 0f, 25f));
            MeshKit.MergeParts(transform);

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = new Vector3(0f, 1f, 0.3f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.75f, 0.35f);
            light.range = 3.5f;
            light.intensity = 1.8f;
            gleamLight = light;
        }
    }
}
