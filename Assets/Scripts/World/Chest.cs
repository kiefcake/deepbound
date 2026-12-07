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
                for (int i = 0; i < Enemies.Difficulty.Party; i++) dd.ServerDropLoot(Spot(i), LootKind.Ingot, 1);
            if (kind == KeyKind.Gilded)
            {
                dd.ServerDropLoot(Spot(4), LootKind.Heirloom, 1);
                dd.ServerDropLoot(Spot(2) + Vector3.up * 0.2f, LootKind.Relic, (int)Relics.Random());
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
            var iron = Mat.Steel;
            MeshKit.Part(transform, "Body", MeshKit.Box(new Vector3(1.1f, 0.56f, 0.7f)), Mat.Wood, new Vector3(0f, 0.32f, 0f));

            MeshKit.Part(transform, "Base", MeshKit.Box(new Vector3(1.16f, 0.06f, 0.76f)), Mat.Wood, new Vector3(0f, 0.07f, 0f));
            foreach (float x in new[] { -0.5f, 0.5f })
                foreach (float z in new[] { -0.3f, 0.3f })
                    MeshKit.Part(transform, "Foot", MeshKit.Box(new Vector3(0.12f, 0.06f, 0.12f)), iron, new Vector3(x, 0.03f, z));

            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.36f : 0.36f;
                MeshKit.Part(transform, "Band" + i, MeshKit.Box(new Vector3(0.08f, 0.58f, 0.72f)), Mat.Gold, new Vector3(x, 0.33f, 0f));
                for (int k = 0; k < 3; k++)
                    MeshKit.Part(transform, "Stud", MeshKit.Ball(0.018f, 6, 4), Mat.Gold, new Vector3(x, 0.14f + k * 0.17f, 0.365f));
            }
            foreach (float x in new[] { -0.54f, 0.54f })
                foreach (float z in new[] { -0.34f, 0.34f })
                    MeshKit.Part(transform, "Bracket", MeshKit.Box(new Vector3(0.05f, 0.58f, 0.05f)), iron, new Vector3(x, 0.33f, z));

            foreach (float x in new[] { -0.56f, 0.56f })
                MeshKit.Part(transform, "Handle", MeshKit.Cylinder(0.07f, 0.07f, 0.02f, 10), iron, new Vector3(x, 0.4f, 0f), new Vector3(0f, 0f, 90f), new Vector3(1f, 1f, 0.35f));

            lid = MeshKit.Pivot(transform, "LidHinge", new Vector3(0f, 0.6f, -0.35f));
            MeshKit.Part(lid, "Lid", MeshKit.Box(new Vector3(1.12f, 0.12f, 0.72f)), Mat.Wood, new Vector3(0f, 0.06f, 0.35f));
            MeshKit.Part(lid, "LidMid", MeshKit.Box(new Vector3(1.1f, 0.08f, 0.58f)), Mat.Wood, new Vector3(0f, 0.15f, 0.35f));
            MeshKit.Part(lid, "LidTop", MeshKit.Box(new Vector3(1.08f, 0.05f, 0.38f)), Mat.Wood, new Vector3(0f, 0.21f, 0.35f));
            foreach (float x in new[] { -0.36f, 0.36f })
            {
                MeshKit.Part(lid, "LidBand", MeshKit.Box(new Vector3(0.085f, 0.13f, 0.74f)), Mat.Gold, new Vector3(x, 0.06f, 0.35f));
                MeshKit.Part(lid, "LidBandMid", MeshKit.Box(new Vector3(0.085f, 0.09f, 0.6f)), Mat.Gold, new Vector3(x, 0.15f, 0.35f));
                MeshKit.Part(lid, "LidBandTop", MeshKit.Box(new Vector3(0.085f, 0.06f, 0.4f)), Mat.Gold, new Vector3(x, 0.21f, 0.35f));
            }
            MeshKit.Part(lid, "LidLip", MeshKit.Box(new Vector3(1.14f, 0.05f, 0.06f)), iron, new Vector3(0f, 0.02f, 0.71f));
            MeshKit.Part(lid, "Hasp", MeshKit.Box(new Vector3(0.1f, 0.14f, 0.03f)), Mat.Gold, new Vector3(0f, -0.04f, 0.73f));
            MeshKit.Part(transform, "Lock", MeshKit.Box(new Vector3(0.16f, 0.16f, 0.05f)), Mat.Gold, new Vector3(0f, 0.48f, 0.37f));
            MeshKit.Part(transform, "Keyhole", MeshKit.Box(new Vector3(0.025f, 0.06f, 0.02f)), Mat.Dark, new Vector3(0f, 0.47f, 0.4f));

            var glow = MeshKit.Part(transform, "Gleam", MeshKit.Box(new Vector3(0.95f, 0.02f, 0.55f)), Mat.Glow, new Vector3(0f, 0.6f, 0f));
            ArtLibrary.SetGlow(glow.GetComponent<Renderer>(), new Color(1f, 0.75f, 0.3f) * 1.5f);
            gleam = glow.GetComponent<Renderer>();

            for (int i = 0; i < 9; i++)
                MeshKit.Part(transform, "Coin", MeshKit.Cylinder(0.05f, 0.05f, 0.012f, 8), Mat.Gold,
                    new Vector3(-0.3f + (i % 5) * 0.15f, 0.6f + (i % 2) * 0.012f, -0.12f + (i / 5) * 0.2f), new Vector3(8f * (i % 3 - 1), i * 40f, 6f * (i % 2)));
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
