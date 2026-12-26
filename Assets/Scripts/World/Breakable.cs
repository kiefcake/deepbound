using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    [RequireComponent(typeof(Health))]
    public partial class Breakable : NetworkBehaviour
    {
        public enum Kind : byte { Urn, PowderBarrel, RitualBrazier, SoulLantern, HealPylon, GreatUrn, OilJar, CrackedPillar, FireBowl, Crate, Cask, BoneHeap, Rubble, Masonry, WarBanner, GibbetChain, AlchemyBowl, WardBell, BilePod }

        public static bool Smashable(Kind k) => k == Kind.Urn || k == Kind.Crate || k == Kind.Cask || k == Kind.BoneHeap;

        public readonly NetworkVariable<Kind> Type = new NetworkVariable<Kind>();

        public const float GreatUrnHealth = 36f;
        [SerializeField] private NetworkObject lootPrefab;

        public const float BlastRadius = 3.8f, BlastDamage = 55f, FuseSeconds = 0.7f;
        private Health health;
        private bool broken;

        public void SetLootPrefab(NetworkObject prefab) => lootPrefab = prefab;

        private void Awake() => health = GetComponent<Health>();

        public static readonly System.Collections.Generic.List<Breakable> All = new System.Collections.Generic.List<Breakable>();
        public static readonly System.Collections.Generic.List<Breakable> Pylons = new System.Collections.Generic.List<Breakable>();
        public bool IsPylon => Type.Value == Kind.HealPylon;
        public Health Health => health;

        public readonly NetworkVariable<bool> Feeding = new NetworkVariable<bool>();

        public override void OnNetworkDespawn() { All.Remove(this); Pylons.Remove(this); base.OnNetworkDespawn(); }

        public override void OnDestroy()
        {
            All.Remove(this);
            Pylons.Remove(this);
            base.OnDestroy();
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            BuildVisual();
            if (Type.Value == Kind.HealPylon && !Pylons.Contains(this)) Pylons.Add(this);
            if (Type.Value == Kind.HealPylon && TryGetComponent<CapsuleCollider>(out var cap))
            {
                cap.radius = 0.55f; cap.height = 2.8f; cap.center = new Vector3(0f, 1.4f, 0f);
                health.InvalidateBody();
            }
            if (Type.Value == Kind.GreatUrn && TryGetComponent<CapsuleCollider>(out var gcap))
            {
                gcap.radius = 0.62f; gcap.height = 1.9f; gcap.center = new Vector3(0f, 0.95f, 0f);
                health.InvalidateBody();
            }
            if (Type.Value == Kind.CrackedPillar && TryGetComponent<CapsuleCollider>(out var pcap))
            {
                pcap.radius = 0.55f; pcap.height = 4.2f; pcap.center = new Vector3(0f, 2.1f, 0f);
                health.InvalidateBody();
            }
            if (Type.Value == Kind.FireBowl && TryGetComponent<CapsuleCollider>(out var fcap))
            {
                fcap.radius = 0.4f; fcap.height = 1.3f; fcap.center = new Vector3(0f, 0.65f, 0f);
                health.InvalidateBody();
            }
            if (Type.Value == Kind.GreatUrn || Type.Value == Kind.RitualBrazier || Type.Value == Kind.HealPylon || Type.Value == Kind.CrackedPillar) gameObject.AddComponent<HitWobble>();
            if (Type.Value == Kind.Rubble) SetUpRubble();
            if (Type.Value == Kind.Masonry) SetUpMasonry();
            if (Type.Value == Kind.WarBanner) SetUpWarBanner();
            if (Type.Value == Kind.GibbetChain) SetUpGibbet();
            if (Type.Value == Kind.AlchemyBowl) SetUpBowl();
            if (Type.Value == Kind.WardBell) SetUpWardBell();
            if (Type.Value == Kind.BilePod) SetUpBilePod();
            if (!IsServer) return;
            int players = Mathf.Max(1, NetworkManager.ConnectedClientsIds.Count);
            float tier = DungeonDirector.Tier(DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth : 0);
            health.ServerSetMax(Type.Value == Kind.Rubble ? RubbleMax(players, tier) : Type.Value == Kind.Masonry ? MasonryMax(players, tier) : Type.Value == Kind.WarBanner ? BannerMax(players, tier) : Type.Value == Kind.BilePod ? PodMax(players, tier) : Smashable(Type.Value) || Type.Value == Kind.OilJar ? 1f : Type.Value == Kind.FireBowl ? 12f : Type.Value == Kind.CrackedPillar ? PillarHealth + 30f * tier
                : Type.Value == Kind.GreatUrn ? GreatUrnHealth + 12f * tier : Type.Value == Kind.RitualBrazier ? 60f + 20f * tier
                : Type.Value == Kind.HealPylon ? (140f + 70f * tier) * (1f + 0.4f * (players - 1)) : 10f, refill: true);
            if (Type.Value == Kind.GibbetChain || Type.Value == Kind.AlchemyBowl || Type.Value == Kind.WardBell) health.ServerSetMax(1f, refill: true);
            health.Died += _ => ServerBreak();
            health.DamagedServer += (lost, by) => lastHitBy = by;

            if (Type.Value == Kind.HealPylon) health.DamagedServer += (lost, by) => stunnedUntil = Time.time + PylonHitPause;
        }

        public const float PylonHeal = 0.0035f, PylonHitPause = 4f, PylonRange = 26f;
        private float stunnedUntil;
        private Transform beam;
        private Renderer beamRenderer;
        private float nextPylonTick;

        private void Update()
        {
            if (Type.Value == Kind.WarBanner) { TickWarBanner(); return; }
            if (Type.Value == Kind.GibbetChain) { TickGibbet(); return; }
            if (Type.Value == Kind.AlchemyBowl) TickBowl();
            if (Type.Value == Kind.WardBell) { TickWardBell(); return; }
            if (Type.Value == Kind.BilePod) { TickBilePod(); return; }
            if (Type.Value != Kind.HealPylon || broken) return;
            var boss = Enemies.BossBrain.Active;

            bool feeding = IsServer ? boss != null && !boss.IsDead && !boss.Dormant
                && (boss.transform.position - transform.position).sqrMagnitude <= PylonRange * PylonRange
                && boss.Health.Fraction < 0.999f && Time.time >= stunnedUntil : Feeding.Value;
            if (IsServer && Feeding.Value != feeding) Feeding.Value = feeding;
            if (IsServer && feeding && Time.time >= nextPylonTick)
            {
                nextPylonTick = Time.time + 0.5f;
                boss.Health.ServerHeal(boss.Health.Max.Value * PylonHeal * 0.5f);
            }

            if (beam == null)
            {
                beam = MeshKit.Part(transform, "PylonBeam", MeshKit.Box(new Vector3(0.06f, 0.06f, 1f)), Mat.Glow, Vector3.zero).transform;
                beamRenderer = beam.GetComponent<Renderer>();
                beamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            beam.gameObject.SetActive(feeding);
            if (!feeding) return;
            var from = transform.position + Vector3.up * 2.4f;
            var to = boss.Health.Center;
            beam.position = (from + to) / 2f;
            beam.rotation = Quaternion.LookRotation(to - from);
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 6f);
            beam.localScale = new Vector3(pulse, pulse, Vector3.Distance(from, to));
            ArtLibrary.SetGlow(beamRenderer, new Color(0.5f, 1f, 0.55f) * (1.2f * pulse));
        }

        private ulong lastHitBy = ulong.MaxValue;
        public const float PillarHealth = 90f, PillarLength = 5.2f, PillarWidth = 1.7f, PillarWarn = 0.6f, DoorMouth = 3f;

        private Vector3 AwayFromHitter()
        {
            Vector3 dir = Vector3.zero;
            if (lastHitBy != ulong.MaxValue && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(lastHitBy, out var hitter))
                dir = transform.position - hitter.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            return dir.normalized;
        }

        private Vector3 ClearFall(Vector3 want)
        {
            var layout = DungeonDirector.Layout;
            var at = transform.position;
            var room = layout?.Rooms.Find(r => r.Contains(at));
            if (room == null) return want;
            var best = want;
            int fewest = int.MaxValue;
            for (int k = 0; k < 12; k++)
            {
                float turn = (k + 1) / 2 * 30f * (k % 2 == 0 ? 1f : -1f);
                var dir = Quaternion.Euler(0f, turn, 0f) * want;
                int blocked = 0;
                for (float t = 0.6f; t <= PillarLength; t += 0.6f)
                {
                    var p = at + dir * t;
                    if (!room.Contains(p, -0.6f) || DungeonLayout.NearDoor(room, p, DoorMouth)) blocked++;
                }
                if (blocked == 0) return dir;
                if (blocked < fewest) { fewest = blocked; best = dir; }
            }
            return best;
        }

        public Vector3 DebugClearFall(Vector3 want) => ClearFall(want);

        private void ServerBreak()
        {
            if (broken) return;
            broken = true;
            Progression.RunLog.Note("break", Type.Value + " by " + Combat.Health.NameOf(lastHitBy));
            if (Type.Value == Kind.OilJar)
            {
                bool fire = OilSlick.BurningAt(transform.position) || DungeonDirector.InMoltenLava(transform.position);
                DungeonDirector.Instance?.ServerSpawnOil(transform.position, fire, lastHitBy);
                OilJarFxRpc();
                NetworkObject.Despawn();
                return;
            }
            if (Type.Value == Kind.FireBowl)
            {
                var dir = AwayFromHitter();
                var at = transform.position + dir * 1.1f;
                DungeonDirector.Instance?.ServerSpawnOil(at, true, lastHitBy, coals: true);
                OilSlick.ServerIgniteAt(at, lastHitBy, OilSlick.Radius);
                FireBowlFxRpc(dir);
                NetworkObject.Despawn();
                return;
            }
            if (Type.Value == Kind.Rubble)
            {
                RubbleFallRpc();
                NetworkObject.Despawn();
                return;
            }
            if (ServerBreakWorkroom()) return;
            if (Type.Value == Kind.WarBanner)
            {
                ServerBreakWarBanner();
                return;
            }
            if (Type.Value == Kind.BilePod)
            {
                PodBurstRpc();
                NetworkObject.Despawn();
                return;
            }
            if (Type.Value == Kind.Masonry)
            {
                MasonryFallRpc();
                NetworkObject.Despawn();
                return;
            }
            if (Type.Value == Kind.CrackedPillar)
            {
                var dir = ClearFall(AwayFromHitter());
                PillarWarnRpc(dir);
                StartCoroutine(PillarCrash(dir));
                return;
            }
            if (Type.Value == Kind.HealPylon)
            {
                PylonFxRpc();
                NetworkObject.Despawn();
                return;
            }
            if (Type.Value == Kind.RitualBrazier)
            {
                RitualFxRpc();
                NetworkObject.Despawn();
                return;
            }
            if (Type.Value == Kind.SoulLantern)
            {
                var at = transform.position + Vector3.up;
                foreach (var ally in CombatQuery.Circle(at, 6f, Team.Players)) ally.ServerHeal(ally.Max.Value * 0.25f);
                foreach (var foe in CombatQuery.Circle(at, 6f, Team.Enemies))
                    if (foe.TryGetComponent<ICrowdControl>(out var cc)) cc.ServerStun(2.5f);
                SoulFxRpc();
                NetworkObject.Despawn();
                return;
            }
            if (Type.Value == Kind.GreatUrn)
            {
                float tier = DungeonDirector.Tier(DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth : 0);
                LootDrop.ServerSpawnFromTable(lootPrefab, LootTable.GreatUrn, transform.position + Vector3.up * 0.4f, 1f + 0.4f * tier, Enemies.Difficulty.FixedLootShare(Enemies.Difficulty.Party));
                BreakFxRpc();
                BreakFxRpc();
                NetworkObject.Despawn();
                return;
            }
            if (Smashable(Type.Value))
            {
                if (!DungeonDirector.InLobby && lootPrefab != null)
                    LootDrop.ServerSpawnFromTable(lootPrefab, LootTable.Urn, transform.position, Type.Value == Kind.Urn ? 1f : 0.7f, Enemies.Difficulty.FixedLootShare(Enemies.Difficulty.Party));
                if (Type.Value == Kind.Urn) BreakFxRpc(); else SplinterFxRpc();
                NetworkObject.Despawn();
            }
            else
            {
                FuseFxRpc();
                Invoke(nameof(Explode), FuseSeconds);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PylonFxRpc()
        {
            var at = transform.position + Vector3.up * 2.4f;
            Sfx.Play(Sound.Shatter, at, 1f, 0.6f);
            Vfx.Flash(at, new Color(0.5f, 1f, 0.55f), 5f, 8f, 0.4f);
            Vfx.Embers(at, 20, new Color(0.5f, 1f, 0.55f), 6f, 0.06f, 0.8f);
        }

        private void Explode()
        {
            var at = transform.position + Vector3.up * 0.5f;

            foreach (var h in CombatQuery.Circle(at, BlastRadius, Team.Enemies))
            {
                if (h == health) continue;
                h.Tag("Blast").ServerDamage(BlastDamage, at, NetworkObjectId);
                if (h.TryGetComponent<ICrowdControl>(out var cc))
                {
                    var push = h.transform.position - at;
                    push.y = 0f;
                    cc.ServerKnockback(push.normalized * 10f);
                }
            }
            foreach (var h in CombatQuery.Circle(at, BlastRadius, Team.Players))
            {
                h.ServerDamage(BlastDamage * 0.6f, at, NetworkObjectId);
                var push = h.transform.position - at;
                push.y = 0f;
                if (h.TryGetComponent<KnockbackReceiver>(out var k)) k.KnockbackRpc(push.normalized * 12f + Vector3.up * 5f);
            }
            OilSlick.ServerIgniteAt(at, NetworkObjectId, BlastRadius);
            CrumbleFloor.ServerBlast(at, BlastRadius);
            SideShrine.ServerBlast(at, BlastRadius);
            ExplodeFxRpc(at);
            NetworkObject.Despawn();
        }

        private System.Collections.IEnumerator PillarCrash(Vector3 dir)
        {
            yield return new WaitForSeconds(PillarWarn);
            var from = transform.position;
            float tier = DungeonDirector.Tier(DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth : 0);
            foreach (var h in Health.All.ToArray())
            {
                if (h == null || !h.IsAlive || h == health) continue;
                var d = h.transform.position - from;
                if (Mathf.Abs(d.y) > 2f) continue;
                float along = Vector3.Dot(new Vector3(d.x, 0f, d.z), dir);
                float side = Vector3.Cross(dir, new Vector3(d.x, 0f, d.z)).magnitude;
                if (along < -0.4f || along > PillarLength || side > PillarWidth / 2f + 0.35f) continue;
                if (h.Team == Team.Enemies)
                {
                    var boss = h.GetComponent<Enemies.BossBrain>();
                    float dmg = boss != null ? h.Max.Value * 0.05f : Mathf.Max(h.Max.Value * 0.6f, 40f + 15f * tier);
                    h.Tag("Falling pillar").ServerDamage(dmg, from, lastHitBy);
                    if (boss != null) boss.ServerAddStagger(0.25f);
                    else if (h.TryGetComponent<ICrowdControl>(out var cc)) cc.ServerStun(2f);
                }
                else if (h.Team == Team.Players)
                {
                    h.Tag("Falling pillar").ServerDamage(h.Max.Value * 0.3f + h.Defense * Health.DefenseWeight, from);
                    if (h.TryGetComponent<KnockbackReceiver>(out var k)) k.KnockbackRpc(Vector3.Cross(Vector3.up, dir) * (Vector3.Dot(h.transform.position - from, Vector3.Cross(Vector3.up, dir)) >= 0f ? 7f : -7f) + Vector3.up * 3f);
                }
                else if (h.Team == Team.Props && h.TryGetComponent<Breakable>(out var other) && other.Type.Value != Kind.CrackedPillar)
                    h.ServerDamage(999f, from, lastHitBy);
            }

            PillarRubbleRpc(dir);
            ServerRubble(dir);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PillarRubbleRpc(Vector3 dir)
        {
            var at = transform.position;
            foreach (Transform child in transform) if (child.name == "Column") child.gameObject.SetActive(false);
            if (TryGetComponent<CapsuleCollider>(out var cap)) cap.enabled = false;
            var fallen = new GameObject("FallenColumn").transform;
            fallen.SetParent(transform, false);
            fallen.rotation = Quaternion.LookRotation(dir);
            fallen.position = at;
            for (int i = 0; i < 4; i++)
            {
                var drum = MeshKit.Part(fallen, "Drum" + i, MeshKit.Cylinder(0.46f, 0.46f, 1.05f, 10), Mat.StoneWall,
                    new Vector3(Random.Range(-0.12f, 0.12f), 0.44f, 0.6f + i * 1.15f), new Vector3(90f, 0f, Random.Range(-8f, 8f)));
                drum.transform.localPosition += new Vector3(0f, 0f, -0.52f);
            }
            for (int i = 0; i < 8; i++)
                MeshKit.Part(fallen, "Chunk", MeshKit.Box(Vector3.one * Random.Range(0.18f, 0.4f)), Mat.StoneWall,
                    new Vector3(Random.Range(-1f, 1f), 0.12f, Random.Range(0f, PillarLength)), new Vector3(Random.Range(0f, 40f), Random.Range(0f, 360f), 0f));
            var col = fallen.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, PillarLength * 0.45f);
            col.size = new Vector3(0.95f, 0.9f, PillarLength * 0.85f);
            Sfx.Play(Sound.Slam, at + dir * 2f, 1f, 0.7f);
            Sfx.Play(Sound.BoneBreak, at + dir * 2f, 1f, 0.6f);
            for (int i = 0; i < 4; i++) Vfx.Smoke(at + dir * (i * 1.3f) + Vector3.up * 0.4f, 3, 0.8f, 2.4f);
            var local = Player.NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < 16f) local.AddShake(0.5f);
            UI.GameHud.ShowCombo(at + dir * 2.5f + Vector3.up * 1.5f, "CRUSHED", new Color(0.85f, 0.8f, 0.7f));
        }

        private void ServerRubble(Vector3 dir)
        {
            var obstacle = new GameObject("RubbleObstacle").AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.transform.SetParent(transform, false);
            obstacle.transform.rotation = Quaternion.LookRotation(dir);
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, 0.45f, PillarLength * 0.45f);
            obstacle.size = new Vector3(0.95f, 0.9f, PillarLength * 0.85f);
            obstacle.carving = true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PillarWarnRpc(Vector3 dir)
        {
            Telegraph.ShowLine(transform.position, dir, PillarLength, PillarWidth, PillarWarn, null, new Color(0.85f, 0.75f, 0.55f));
            Sfx.Play(Sound.Creak, transform.position + Vector3.up * 2f, 1f, 0.6f);
            Vfx.Smoke(transform.position + Vector3.up * 3.6f, 3, 0.4f, 1.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void OilJarFxRpc()
        {
            Sfx.Play(Sound.Shatter, transform.position + Vector3.up * 0.4f, 0.8f, 1.3f);
            Sfx.Play(Sound.Splash, transform.position, 0.6f, 0.7f);
            BoneBurst.Spawn(transform.position, 0.6f, false, Mat.Rubble);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FireBowlFxRpc(Vector3 dir)
        {
            var at = transform.position + Vector3.up * 0.8f;
            Sfx.Play(Sound.Block, at, 0.9f, 0.6f);
            Sfx.Play(Sound.Fire, at, 1f, 1f);
            Vfx.Embers(at, 24, new Color(1f, 0.55f, 0.2f), 5f, 0.06f, 1f);
            BoneBurst.Spawn(transform.position + dir * 0.6f, 0.8f, false, Mat.Steel);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SplinterFxRpc()
        {
            bool bones = Type.Value == Kind.BoneHeap;
            var at = transform.position + Vector3.up * 0.4f;
            Sfx.Play(bones ? Sound.Rattle : Sound.Creak, at, 0.9f, bones ? 1.2f : 1.5f);
            Sfx.Play(bones ? Sound.BoneBreak : Sound.Bash, at, 0.6f, 1.4f);
            if (bones) BoneBurst.Spawn(transform.position, 0.9f, false);
            else BoneBurst.Spawn(transform.position, 0.8f, false, Mat.Wood);
            Vfx.Embers(at, 6, bones ? new Color(0.8f, 0.78f, 0.7f) : new Color(0.45f, 0.32f, 0.2f), 3f, 0.06f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BreakFxRpc()
        {
            Sfx.Play(Sound.BoneBreak, transform.position + Vector3.up * 0.4f, 0.8f, 1.6f);
            BoneBurst.Spawn(transform.position, 0.8f, false, Mat.Rubble);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SoulFxRpc()
        {
            var soul = new Color(0.7f, 0.9f, 1f);
            var at = transform.position + Vector3.up * 1.5f;
            Sfx.Play(Sound.Revive, at, 1f, 1.2f);
            Sfx.Play(Sound.Shatter, at, 0.7f, 1.4f);
            Vfx.Flash(at, soul, 8f, 10f, 0.6f);
            Vfx.Ring(transform.position, 6f, soul, 0.5f);
            for (int i = 0; i < 18; i++) Vfx.Mote(transform.position + Random.insideUnitSphere * 1.5f, soul);
            Vfx.Embers(at, 16, soul, 4f, 0.05f, 1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RitualFxRpc()
        {
            var violet = new Color(0.7f, 0.3f, 1f);
            Sfx.Play(Sound.Shatter, transform.position + Vector3.up, 1f, 0.7f);
            Vfx.Flash(transform.position + Vector3.up * 1.2f, violet, 6f, 8f, 0.5f);
            Vfx.Embers(transform.position + Vector3.up * 1.1f, 20, violet, 5f, 0.06f, 0.8f);
            Vfx.Ring(transform.position, 2.5f, violet, 0.4f);
            BoneBurst.Spawn(transform.position + Vector3.up * 0.6f, 1f, false, Mat.Steel);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FuseFxRpc() => Sfx.Play(Sound.Fire, transform.position + Vector3.up, 0.8f, 1.8f);

        [Rpc(SendTo.ClientsAndHost)]
        private void ExplodeFxRpc(Vector3 at)
        {
            Sfx.Play(Sound.Slam, at, 1f, 0.9f);
            var fire = new Color(1f, 0.55f, 0.2f);
            Vfx.Flash(at + Vector3.up, fire, 12f, 12f, 0.7f);
            Vfx.Fireball(at, BlastRadius * 0.7f, fire);
            FxSprite.Scorch(at, BlastRadius * 0.7f);
            Vfx.Ring(at - Vector3.up * 0.5f, BlastRadius, fire, 0.4f);
            Vfx.Embers(at, 18, fire, 7f, 0.08f, 0.9f);
            Vfx.Smoke(at - Vector3.up * 0.4f, 5, 0.8f, 2.2f);
            var local = Player.NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < 14f) local.AddShake(0.4f);
            BoneBurst.Spawn(at, 1.2f, false, Mat.Wood);
        }

        private Transform Model(string slug, float height)
        {
            float yaw = (NetworkObjectId * 73) % 360;
            return ModelKit.Place(slug, transform, Vector3.zero, yaw, height);
        }

        private static void TintAll(Transform t, Color c)
        {
            foreach (var r in t.GetComponentsInChildren<Renderer>()) ArtLibrary.Tint(r, c);
        }

        private void PowderDressing(float r, float top)
        {
            var dress = MeshKit.Pivot(transform, "Powder", Vector3.zero);
            PropKit.Put(dress, "Warning", ItemKit.Tube(r * 1.015f, r * 1.015f, 0.16f, 14), Mat.Cloth, new Color(0.75f, 0.1f, 0.06f), new Vector3(0f, 0.34f, 0f));
            PropKit.Put(dress, "Mark", ItemKit.Tube(0.09f, 0.09f, 0.006f, 12), Mat.Cloth, new Color(0.08f, 0.06f, 0.05f), new Vector3(0f, 0.42f, r * 1.02f), new Vector3(90f, 0f, 0f));
            PropKit.Put(dress, "Mark", PropKit.Extrude("powderFlame", new[] { new Vector2(0f, 0.07f), new Vector2(0.035f, -0.01f), new Vector2(0f, -0.05f), new Vector2(-0.035f, -0.01f) }, 0.006f), Mat.Cloth, new Color(1f, 0.6f, 0.2f), new Vector3(0f, 0.42f, r * 1.03f), new Vector3(0f, 90f, 0f));
            PropKit.Put(dress, "Bung", ItemKit.Tube(0.035f, 0.03f, 0.03f, 8), Mat.Wood, PropKit.DarkOak, new Vector3(0.1f, top - 0.01f, 0f));
            var a = new Vector3(0.1f, top + 0.02f, 0f);
            var points = new[] { a, a + new Vector3(0.02f, 0.06f, 0.01f), a + new Vector3(0.07f, 0.1f, 0.03f), a + new Vector3(0.12f, 0.1f, 0.06f) };
            for (int i = 0; i < points.Length - 1; i++)
            {
                var d = points[i + 1] - points[i];
                PropKit.Put(dress, "Fuse", ItemKit.Tube(0.009f, 0.009f, d.magnitude, 6), Mat.Cloth, new Color(0.3f, 0.25f, 0.18f), points[i], Quaternion.FromToRotation(Vector3.up, d.normalized).eulerAngles);
            }
            MeshKit.MergeParts(dress);
            PropKit.Glow(transform, "Fuse", ItemKit.Orb(0.022f, 10, 6), new Color(1f, 0.5f, 0.1f) * 2f, points[3]);
        }

        private void BuildVisual()
        {
            uint pick = (uint)NetworkObjectId;
            switch (Type.Value)
            {
                case Kind.Rubble:
                    BuildRubble();
                    return;
                case Kind.Masonry:
                    BuildMasonry();
                    return;
                case Kind.WarBanner:
                    BuildWarBanner();
                    return;
                case Kind.GibbetChain:
                    BuildGibbet();
                    return;
                case Kind.AlchemyBowl:
                    BuildBowl();
                    return;
                case Kind.WardBell:
                    BuildWardBell();
                    return;
                case Kind.BilePod:
                    BuildBilePod();
                    break;
                case Kind.Crate:
                    if (Model(pick % 2 == 0 ? "wooden_crate_01" : "wooden_crate_02", 0.62f + (pick % 3) * 0.06f) != null) return;
                    break;
                case Kind.Cask:
                    if (Model("wine_barrel_01", 0.85f + (pick % 3) * 0.06f) != null) return;
                    break;
                case Kind.Urn:
                {
                    var urns = new[] { "ceramic_vase_01", "ceramic_vase_02", "ceramic_vase_04", "planter_pot_clay" };
                    var m = Model(urns[pick % 4], 0.95f + (pick % 3) * 0.12f);
                    if (m != null)
                    {
                        if (pick % 4 != 3) TintAll(m, new Color(0.78f, 0.56f, 0.42f));
                        return;
                    }
                    break;
                }
                case Kind.GreatUrn:
                {
                    var m = Model("antique_ceramic_vase_01", 1.7f);
                    if (m != null)
                    {
                        TintAll(m, new Color(0.55f, 0.38f, 0.32f));
                        return;
                    }
                    break;
                }
                case Kind.OilJar:
                {
                    var m = Model("ceramic_vase_03", 0.9f);
                    if (m != null)
                    {
                        TintAll(m, new Color(0.3f, 0.26f, 0.22f));
                        var fp = ModelKit.Footprint("ceramic_vase_03", 0.9f);
                        var stain = MeshKit.Part(transform, "Stain", MeshKit.Cylinder(0.55f, 0.55f, 0.008f, 12), Mat.Dark, new Vector3(0.1f, 0.01f, 0.1f));
                        ArtLibrary.Tint(stain.GetComponent<Renderer>(), new Color(0.05f, 0.04f, 0.03f));
                        var mark = MeshKit.Part(transform, "FlameMark", MeshKit.Box(new Vector3(0.11f, 0.14f, 0.01f)), Mat.Glow, new Vector3(0f, 0.42f, -fp.y * 0.5f - 0.005f));
                        ArtLibrary.SetGlow(mark.GetComponent<Renderer>(), new Color(1f, 0.45f, 0.1f) * 0.7f);
                        return;
                    }
                    break;
                }
                case Kind.PowderBarrel:
                {
                    var m = Model("wine_barrel_01", 1f);
                    if (m != null)
                    {
                        var fp = ModelKit.Footprint("wine_barrel_01", 1f);
                        float r = Mathf.Max(fp.x, fp.y) * 0.5f;
                        PowderDressing(r, 1f);
                        return;
                    }
                    break;
                }
            }
            if (Type.Value == Kind.Crate)
            {
                float s = 0.62f + (NetworkObjectId % 3) * 0.06f;
                var dark = new Color(0.32f, 0.22f, 0.13f);
                MeshKit.Part(transform, "Box", MeshKit.Box(Vector3.one * s), Mat.Wood, Vector3.up * s / 2f);
                foreach (var ax in new[] { Vector3.right, Vector3.forward })
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var face = ax * side * (s / 2f + 0.01f);
                        var rot = Quaternion.LookRotation(ax * side);
                        ArtLibrary.Tint(MeshKit.Part(transform, "Brace", MeshKit.Box(new Vector3(s * 1.3f, 0.07f, 0.025f)), Mat.Wood, face + Vector3.up * s / 2f, (rot * Quaternion.Euler(0f, 0f, 45f)).eulerAngles).GetComponent<Renderer>(), dark);
                        foreach (float y in new[] { 0.05f, s - 0.05f })
                            ArtLibrary.Tint(MeshKit.Part(transform, "Batten", MeshKit.Box(new Vector3(s + 0.02f, 0.07f, 0.03f)), Mat.Wood, face + Vector3.up * y, rot.eulerAngles).GetComponent<Renderer>(), dark);
                    }
                return;
            }
            if (Type.Value == Kind.Cask)
            {
                World.Props.StavedBarrel((mesh, mat, pos, yaw) => MeshKit.Part(transform, "Cask", mesh, mat, pos, new Vector3(0f, yaw, 0f)),
                    0.85f, 0.27f, 0.35f, new[] { 0.14f, 0.5f, 0.86f }, (int)NetworkObjectId);
                MeshKit.MergeParts(transform);
                return;
            }
            if (Type.Value == Kind.BoneHeap)
            {
                var rng = new System.Random((int)NetworkObjectId);
                var tones = new[] { new Color(0.82f, 0.77f, 0.66f), new Color(0.7f, 0.64f, 0.53f), new Color(0.6f, 0.55f, 0.45f) };
                var heap = MeshKit.Pivot(transform, "Heap", Vector3.zero);
                PropKit.Put(heap, "Dust", PropKit.Puddle(0.6f, (int)(NetworkObjectId % 50), 0.03f, 20), Mat.StoneWall, new Color(0.5f, 0.46f, 0.4f), Vector3.up * 0.004f);
                for (int i = 0; i < 16; i++)
                {
                    float a = (float)rng.NextDouble() * 360f, r = (float)rng.NextDouble() * 0.42f;
                    var at = Quaternion.Euler(0f, a, 0f) * Vector3.forward * r + Vector3.up * (0.04f + (0.42f - r) * 0.55f);
                    float len = 0.34f + (float)rng.NextDouble() * 0.26f;
                    PropKit.Put(heap, "Bone", PropKit.LongBone(len, 0.024f), Mat.Bone, tones[rng.Next(tones.Length)], at, new Vector3((float)rng.NextDouble() * 80f + 50f, (float)rng.NextDouble() * 360f, 0f));
                }
                for (int k = 0; k < 5; k++)
                    PropKit.Put(heap, "Rib", ItemKit.Torus(0.15f, 0.012f, 14, 5, 160f), Mat.Bone, tones[1], new Vector3(-0.22f + k * 0.05f, 0.14f, -0.12f), new Vector3(80f, 30f, 0f), new Vector3(1f, 1f, 1.4f));
                PropKit.Put(heap, "Pelvis", ItemKit.Torus(0.09f, 0.035f, 14, 6), Mat.Bone, tones[2], new Vector3(0.2f, 0.1f, -0.18f), new Vector3(60f, 20f, 0f), new Vector3(1.3f, 1f, 0.8f));
                PropKit.Skull(heap, "Skull", new Vector3(-0.2f, 0.09f, 0.18f), new Vector3(30f, -60f, 70f), 0.09f, tones[2]);
                PropKit.Skull(heap, "Skull", new Vector3(0.05f, 0.31f, 0.02f), new Vector3(-20f, 30f, 0f), 0.1f, tones[0]);
                MeshKit.MergeParts(heap);
                return;
            }
            if (Type.Value == Kind.SoulLantern)
            {
                var soul = new Color(0.7f, 0.9f, 1f);
                var iron = PropKit.DarkIron;
                var lamp = MeshKit.Pivot(transform, "Lantern", Vector3.zero);
                PropKit.Put(lamp, "Foot", MeshKit.Lathe("soulFoot", new[] { new Vector2(0f, 0f), new Vector2(0.26f, 0f), new Vector2(0.25f, 0.04f), new Vector2(0.16f, 0.07f), new Vector2(0.12f, 0.13f), new Vector2(0.07f, 0.16f), new Vector2(0f, 0.16f) }, 12, false), Mat.Steel, iron, Vector3.zero);
                PropKit.Put(lamp, "Post", PropKit.Bevel(new Vector3(0.07f, 1.56f, 0.07f), 0.016f), Mat.Steel, iron * 1.1f, Vector3.up * 0.93f, new Vector3(0f, 45f, 0f));
                foreach (float y in new[] { 0.5f, 1.2f }) PropKit.Put(lamp, "Collar", ItemKit.Tube(0.06f, 0.06f, 0.05f, 8), Mat.Steel, iron * 1.3f, Vector3.up * y);
                PropKit.Put(lamp, "CageBase", MeshKit.Lathe("soulPan", new[] { new Vector2(0f, -0.06f), new Vector2(0.08f, -0.05f), new Vector2(0.2f, 0f), new Vector2(0.22f, 0.04f), new Vector2(0f, 0.04f) }, 12, false), Mat.Steel, iron * 1.2f, Vector3.up * 1.7f);
                PropKit.Put(lamp, "CageTop", MeshKit.Lathe("soulHood", new[] { new Vector2(0f, 0f), new Vector2(0.23f, 0f), new Vector2(0.21f, 0.04f), new Vector2(0.12f, 0.14f), new Vector2(0.05f, 0.2f), new Vector2(0.04f, 0.26f), new Vector2(0f, 0.27f) }, 12, false), Mat.Steel, iron * 1.2f, Vector3.up * 2.15f);
                PropKit.Put(lamp, "Hook", ItemKit.Torus(0.05f, 0.012f, 12, 5), Mat.Steel, iron * 1.3f, Vector3.up * 2.46f, new Vector3(90f, 0f, 0f));
                for (int i = 0; i < 6; i++)
                {
                    var q = Quaternion.Euler(0f, i * 60f, 0f);
                    PropKit.Put(lamp, "Bar" + i, PropKit.Bevel(new Vector3(0.022f, 0.45f, 0.022f), 0.005f), Mat.Steel, iron * 1.15f, q * new Vector3(0f, 1.93f, 0.19f), q.eulerAngles);
                    PropKit.Put(lamp, "Scroll", ItemKit.Torus(0.035f, 0.008f, 10, 4, 240f), Mat.Steel, iron * 1.2f, q * new Vector3(0f, 2.19f, 0.21f), (q * Quaternion.Euler(0f, 90f, 90f)).eulerAngles);
                }
                foreach (float y in new[] { 1.76f, 2.1f }) PropKit.Put(lamp, "Band", ItemKit.Torus(0.195f, 0.012f, 24, 5), Mat.Steel, iron, Vector3.up * y);
                MeshKit.MergeParts(lamp);
                var orb = MeshKit.Part(transform, "Soul", ItemKit.Orb(0.1f, 14, 10), Mat.Glow, Vector3.up * 1.93f, Vector3.zero, new Vector3(1f, 1.25f, 1f));
                ArtLibrary.SetGlow(orb.GetComponent<Renderer>(), new Color(0.35f, 0.6f, 0.9f) * 0.9f);
                var wisp = MeshKit.Part(transform, "SoulWisp", ItemKit.Thorn(0.05f, 0.16f), Mat.Glow, Vector3.up * 2.02f, Vector3.zero);
                ArtLibrary.SetGlow(wisp.GetComponent<Renderer>(), new Color(0.55f, 0.8f, 1f) * 1.1f);
                var sl = new GameObject("SoulLight").AddComponent<Light>();
                sl.transform.SetParent(transform, false);
                sl.transform.localPosition = Vector3.up * 1.95f;
                sl.type = LightType.Point;
                sl.color = soul;
                sl.range = 6f;
                sl.intensity = 1.8f;
                sl.shadows = LightShadows.None;
                return;
            }
            if (Type.Value == Kind.RitualBrazier)
            {
                var violet = new Color(0.7f, 0.3f, 1f);
                var rite = MeshKit.Pivot(transform, "Rite", Vector3.zero);
                PropKit.Brazier(rite, 1.05f, 0.55f, 0.34f, 3, new Color(0.2f, 0.17f, 0.22f), Mat.Steel, 2);
                for (int i = 0; i < 3; i++)
                {
                    var q = Quaternion.Euler(0f, i * 120f + 60f, 0f);
                    PropKit.Skull(rite, "Skull", q * new Vector3(0f, 1.27f, 0.52f), (q * Quaternion.Euler(-10f, 0f, 0f)).eulerAngles, 0.075f, new Color(0.84f, 0.79f, 0.68f));
                    PropKit.Put(rite, "Femur", PropKit.LongBone(0.5f, 0.022f), Mat.Bone, new Color(0.78f, 0.72f, 0.6f), q * new Vector3(0.16f, 0.2f, 0.42f), (q * Quaternion.Euler(-8f, 0f, 18f)).eulerAngles);
                }
                PropKit.Coals(rite, Vector3.up * 1.15f, 0.42f, 10, 3);
                MeshKit.MergeParts(rite);
                var fire = MeshKit.Part(transform, "VioletFire", MeshKit.Lathe("ritualFlame", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.3f, 0.1f), new Vector2(0.25f, 0.45f), new Vector2(0.1f, 0.8f), new Vector2(0f, 1f),
                }, 8, false), Mat.Glow, new Vector3(0f, 1.2f, 0f));
                ArtLibrary.SetGlow(fire.GetComponent<Renderer>(), violet * 1.6f);
                fire.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var l = new GameObject("RitualLight").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.transform.localPosition = Vector3.up * 1.8f;
                l.type = LightType.Point;
                l.color = violet;
                l.range = 8f;
                l.intensity = 2.6f;
                l.shadows = LightShadows.None;
                return;
            }
            if (Type.Value == Kind.HealPylon)
            {
                var obelisk = MeshKit.Pivot(transform, "Pylon", Vector3.zero);
                var basalt = new Color(0.3f, 0.3f, 0.33f);
                PropKit.Block(obelisk, "Step", new Vector3(1.1f, 0.12f, 1.1f), Mat.StoneWall, basalt * 0.9f, Vector3.up * 0.06f, default, 0.025f);
                PropKit.Block(obelisk, "Step", new Vector3(0.88f, 0.12f, 0.88f), Mat.StoneWall, basalt, Vector3.up * 0.18f, default, 0.02f);
                PropKit.Put(obelisk, "Obelisk", MeshKit.Lathe("pylonShaft", new[] { new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.06f), new Vector2(0.44f, 0.1f), new Vector2(0.34f, 1.9f), new Vector2(0.38f, 1.94f), new Vector2(0.38f, 2f), new Vector2(0.15f, 2.22f), new Vector2(0f, 2.24f) }, 4),
                    Mat.Dark, Color.white, Vector3.up * 0.24f, new Vector3(0f, 45f, 0f));
                for (int i = 0; i < 4; i++)
                {
                    var q = Quaternion.Euler(0f, i * 90f + 45f, 0f);
                    PropKit.Put(obelisk, "Prong", ItemKit.Thorn(0.035f, 0.42f), Mat.Gold, PropKit.Brass * 0.8f, q * new Vector3(0f, 2.36f, 0.12f), (q * Quaternion.Euler(-18f, 0f, 0f)).eulerAngles);
                }
                PropKit.Put(obelisk, "Collar", ItemKit.Torus(0.16f, 0.025f, 20, 6), Mat.Gold, PropKit.Brass * 0.8f, Vector3.up * 2.42f);
                MeshKit.MergeParts(obelisk);
                var crystal = MeshKit.Part(transform, "PylonCrystal", ItemKit.Gem(0.17f, 0.75f, 6), Mat.Glow, Vector3.up * 2.62f);
                ArtLibrary.SetGlow(crystal.GetComponent<Renderer>(), new Color(0.5f, 1f, 0.55f) * 1.4f);
                for (int i = 0; i < 4; i++)
                {
                    var rune = MeshKit.Part(transform, "PylonRune", PropKit.Extrude("pylonRune", new[] { new Vector2(0f, 0.17f), new Vector2(0.07f, 0f), new Vector2(0f, -0.17f), new Vector2(-0.07f, 0f) }, 0.02f), Mat.Glow, Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 1.3f, 0.3f), new Vector3(0f, i * 90f + 90f, 0f));
                    ArtLibrary.SetGlow(rune.GetComponent<Renderer>(), new Color(0.5f, 1f, 0.55f) * 0.9f);
                }
                var pl = new GameObject("PylonLight").AddComponent<Light>();
                pl.transform.SetParent(transform, false);
                pl.transform.localPosition = Vector3.up * 2.6f;
                pl.type = LightType.Point;
                pl.color = new Color(0.5f, 1f, 0.55f);
                pl.range = 6f;
                pl.intensity = 2f;
                pl.shadows = LightShadows.None;
                return;
            }
            if (Type.Value == Kind.GreatUrn)
            {
                var jar = MeshKit.Pivot(transform, "Vase", Vector3.zero);
                jar.localScale = Vector3.one * 2.6f;
                var body = MeshKit.Part(jar, "Urn", MeshKit.Lathe("greatUrn", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.14f, 0f), new Vector2(0.2f, 0.06f), new Vector2(0.27f, 0.28f), new Vector2(0.25f, 0.5f),
                    new Vector2(0.14f, 0.62f), new Vector2(0.12f, 0.66f), new Vector2(0.15f, 0.7f), new Vector2(0f, 0.7f),
                }, 14, false), Mat.Rubble, Vector3.zero);
                ArtLibrary.Tint(body.GetComponent<Renderer>(), new Color(0.42f, 0.24f, 0.2f));
                var gilt = MeshKit.Part(jar, "Band", MeshKit.Cylinder(0.272f, 0.272f, 0.035f, 14), Mat.Gold, new Vector3(0f, 0.36f, 0f));
                ArtLibrary.Tint(gilt.GetComponent<Renderer>(), new Color(0.75f, 0.55f, 0.22f));
                var foot = MeshKit.Part(jar, "Foot", MeshKit.Cylinder(0.205f, 0.205f, 0.03f, 14), Mat.Gold, new Vector3(0f, 0.04f, 0f));
                ArtLibrary.Tint(foot.GetComponent<Renderer>(), new Color(0.6f, 0.44f, 0.18f));

                foreach (float s in new[] { -1f, 1f })
                {
                    var skull = MeshKit.Part(jar, "Skull", MeshKit.Ball(0.05f, 8, 6), Mat.Bone, new Vector3(0f, 0.46f, s * 0.215f), Vector3.zero, new Vector3(1f, 1f, 0.35f));
                    ArtLibrary.Tint(skull.GetComponent<Renderer>(), new Color(0.85f, 0.8f, 0.68f));
                }
                MeshKit.Part(jar, "Lid", MeshKit.Cylinder(0.16f, 0.12f, 0.05f, 12), Mat.Rubble, new Vector3(0f, 0.7f, 0f));
                var wax = MeshKit.Part(jar, "Seal", MeshKit.Ball(0.035f, 6, 4), Mat.Cloth, new Vector3(0f, 0.76f, 0f));
                ArtLibrary.Tint(wax.GetComponent<Renderer>(), new Color(0.5f, 0.06f, 0.05f));
                return;
            }
            if (Type.Value == Kind.OilJar)
            {
                var jar = MeshKit.Pivot(transform, "Vase", Vector3.zero);
                jar.localScale = Vector3.one * 1.5f;
                var body = MeshKit.Part(jar, "Jar", MeshKit.Lathe("oilJar", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.28f, 0.16f), new Vector2(0.27f, 0.34f),
                    new Vector2(0.1f, 0.5f), new Vector2(0.08f, 0.6f), new Vector2(0f, 0.6f),
                }, 12, false), Mat.Rubble, Vector3.zero);
                ArtLibrary.Tint(body.GetComponent<Renderer>(), new Color(0.2f, 0.17f, 0.13f));
                var cork = MeshKit.Part(jar, "Stopper", MeshKit.Cylinder(0.075f, 0.065f, 0.07f, 8), Mat.Wood, new Vector3(0f, 0.6f, 0f));
                ArtLibrary.Tint(cork.GetComponent<Renderer>(), new Color(0.55f, 0.4f, 0.25f));
                var drip = MeshKit.Part(jar, "Drip", MeshKit.Box(new Vector3(0.05f, 0.25f, 0.01f)), Mat.Glow, new Vector3(0.06f, 0.36f, 0.25f), new Vector3(-20f, 0f, 0f));
                ArtLibrary.SetGlow(drip.GetComponent<Renderer>(), new Color(0.6f, 0.45f, 0.15f) * 0.25f);
                var stain = MeshKit.Part(transform, "Stain", MeshKit.Cylinder(0.55f, 0.55f, 0.008f, 12), Mat.Dark, new Vector3(0.1f, 0.01f, 0.1f));
                ArtLibrary.Tint(stain.GetComponent<Renderer>(), new Color(0.05f, 0.04f, 0.03f));

                var mark = MeshKit.Part(jar, "FlameMark", MeshKit.Box(new Vector3(0.08f, 0.1f, 0.01f)), Mat.Glow, new Vector3(0f, 0.3f, -0.275f));
                ArtLibrary.SetGlow(mark.GetComponent<Renderer>(), new Color(1f, 0.45f, 0.1f) * 0.6f);
                return;
            }
            if (Type.Value == Kind.FireBowl)
            {
                var bowl = MeshKit.Pivot(transform, "Bowl", Vector3.zero);
                PropKit.Brazier(bowl, 0.9f, 0.44f, 0.28f, 3, PropKit.Iron, Mat.Steel, 4);
                PropKit.Coals(bowl, Vector3.up * 1.12f, 0.32f, 9, 11);
                MeshKit.MergeParts(bowl);
                var coals = MeshKit.Part(transform, "Coals", MeshKit.Cylinder(0.36f, 0.3f, 0.06f, 10), Mat.Glow, new Vector3(0f, 1.12f, 0f));
                ArtLibrary.SetGlow(coals.GetComponent<Renderer>(), new Color(1f, 0.35f, 0.08f) * 1.2f);
                Props.AddFlame(transform, new Vector3(0f, 1.2f, 0f), 0.55f, new Color(1f, 0.55f, 0.2f), 1.8f, 6f, false);
                return;
            }
            if (Type.Value == Kind.CrackedPillar)
            {
                var col = MeshKit.Pivot(transform, "Column", Vector3.zero);
                var stone = new Color(0.8f, 0.77f, 0.72f);
                PropKit.Block(col, "Base", new Vector3(1.1f, 0.22f, 1.1f), Mat.StoneWall, stone * 0.92f, new Vector3(0f, 0.11f, 0f), default, 0.03f);
                PropKit.Put(col, "Torus", ItemKit.Torus(0.47f, 0.06f, 28, 6), Mat.StoneWall, stone, new Vector3(0f, 0.28f, 0f));
                PropKit.Put(col, "Shaft", ItemKit.Tube(0.44f, 0.4f, 3.6f, 10), Mat.StoneWall, stone, new Vector3(0f, 0.3f, 0f));
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f;
                    PropKit.Put(col, "Flute", PropKit.Bevel(new Vector3(0.05f, 3.4f, 0.03f), 0.01f), Mat.StoneWall, stone * 0.68f, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 2.1f, 0.415f), new Vector3(0.36f, a, 0f));
                }
                PropKit.Put(col, "Echinus", MeshKit.Lathe("pillarEchinus", new[] { new Vector2(0f, 0f), new Vector2(0.41f, 0f), new Vector2(0.46f, 0.04f), new Vector2(0.44f, 0.08f), new Vector2(0.56f, 0.2f), new Vector2(0.62f, 0.26f), new Vector2(0f, 0.26f) }, 16, false), Mat.StoneWall, stone, new Vector3(0f, 3.9f, 0f));
                PropKit.Block(col, "Capital", new Vector3(1.04f, 0.2f, 1.04f), Mat.StoneWall, stone * 0.95f, new Vector3(0f, 4.26f, 0f), default, 0.03f);
                for (int i = 0; i < 6; i++)
                {
                    var crack = MeshKit.Part(col, "Crack", PropKit.Bevel(new Vector3(0.035f, 0.55f, 0.025f), 0.006f), Mat.Dark, new Vector3(0.02f * i, 0.8f + i * 0.5f, 0.425f), new Vector3(0f, 0f, i % 2 == 0 ? 18f : -16f));
                    ArtLibrary.Tint(crack.GetComponent<Renderer>(), new Color(0.05f, 0.04f, 0.04f));
                }
                for (int i = 0; i < 6; i++)
                    PropKit.Put(col, "Grit", PropKit.Rock(i), Mat.StoneWall, stone * 0.85f, new Vector3(Random.Range(-0.7f, 0.7f), 0.03f, Random.Range(-0.7f, 0.7f)), new Vector3(0f, Random.Range(0f, 90f), 0f), Vector3.one * Random.Range(0.1f, 0.2f));
                MeshKit.MergeParts(col);
                return;
            }
            if (Type.Value == Kind.Urn)
            {
                var vase = MeshKit.Pivot(transform, "Vase", Vector3.zero);
                vase.localScale = Vector3.one * 1.65f;
                var urn = MeshKit.Part(vase, "Urn", MeshKit.Lathe("urn", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.26f, 0.22f), new Vector2(0.24f, 0.45f),
                    new Vector2(0.12f, 0.6f), new Vector2(0.15f, 0.68f), new Vector2(0f, 0.68f),
                }, 12, false), Mat.Rubble, Vector3.zero);
                ArtLibrary.Tint(urn.GetComponent<Renderer>(), new Color(1.25f, 0.75f, 0.48f));
                var band = MeshKit.Part(vase, "Band", MeshKit.Cylinder(0.262f, 0.262f, 0.06f, 12), Mat.Cloth, new Vector3(0f, 0.3f, 0f));
                ArtLibrary.Tint(band.GetComponent<Renderer>(), new Color(0.35f, 0.12f, 0.08f));
                foreach (float s in new[] { -1f, 1f })
                    MeshKit.Part(vase, "Handle", MeshKit.Lathe("urnHandle", new[] { new Vector2(0.05f, -0.02f), new Vector2(0.065f, 0f), new Vector2(0.05f, 0.02f) }, 8, false, 200f),
                        Mat.Rubble, new Vector3(s * 0.2f, 0.52f, 0f), new Vector3(0f, s > 0 ? 0f : 180f, 90f), Vector3.one);
                MeshKit.Part(vase, "Lid", MeshKit.Cylinder(0.13f, 0.15f, 0.04f, 10), Mat.Rubble, new Vector3(0f, 0.7f, 0f));
            }
            else
            {
                MeshKit.Part(transform, "Barrel", MeshKit.Lathe("barrel", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.32f, 0f), new Vector2(0.4f, 0.3f), new Vector2(0.42f, 0.5f),
                    new Vector2(0.4f, 0.7f), new Vector2(0.32f, 1f), new Vector2(0f, 1f),
                }, 10), Mat.Wood, Vector3.zero);
                PowderDressing(0.42f, 1.01f);
            }
        }
    }
}
