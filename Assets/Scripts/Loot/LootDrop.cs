using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Classes;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Loot
{
    public class LootDrop : NetworkBehaviour
    {
        private const float PickupRadius = 1.3f, MagnetRadius = 2.6f;

        private bool Magnetic => Kind.Value == LootKind.Gold || Kind.Value == LootKind.Embers;

        public bool IsMoney => Magnetic;

        private PlayerLife fetcher;
        private float fetchSince;

        public static bool PetCanReach(Vector3 owner, Vector3 pile)
        {
            if (Mathf.Abs(owner.y - pile.y) > 2.5f) return false;
            var eye = owner + Vector3.up * 0.6f;
            var spot = pile + Vector3.up * 0.35f;
            foreach (var hit in Physics.RaycastAll(eye, spot - eye, Vector3.Distance(eye, spot), ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<PlayerLife>() != null || hit.collider.GetComponentInParent<Combat.Health>() != null) continue;
                if (hit.collider.GetComponentInParent<LootDrop>() != null) continue;
                if ((hit.point - spot).sqrMagnitude > 0.09f) return false;
            }
            return true;
        }

        private PlayerLife PetFetcher()
        {
            if (World.DungeonDirector.InLobby) return null;
            PlayerLife best = null;
            float bestD = Legacy.KeenFetchRadius + 0.01f;
            foreach (var life in PlayerLife.All)
            {
                if (life == null || life.Downed.Value) continue;
                var np = life.GetComponent<Player.NetworkPlayer>();
                if (np == null || np.PetKind.Value == 0) continue;
                float dist = Vector3.Distance(life.transform.position, transform.position);
                if (dist >= bestD || dist >= Player.PetCompanion.FetchRadiusOf(np) || !PetCanReach(life.transform.position, transform.position)) continue;
                bestD = dist;
                best = life;
            }
            return best;
        }

        private static float MagnetOf(PlayerLife life) => Legacy.Has(life, Boon.Packrat) ? MagnetRadius * Legacy.PackratMagnet : MagnetRadius;

        private PlayerLife NearestCollector(out float reach)
        {
            PlayerLife best = null;
            float bestD = float.MaxValue;
            reach = MagnetRadius;
            foreach (var life in PlayerLife.All)
            {
                if (life == null || life.Downed.Value) continue;
                float d = Vector3.Distance(life.transform.position, transform.position);
                float r = MagnetOf(life);
                if (d < r && d < bestD) { bestD = d; best = life; reach = r; }
            }
            return best;
        }

        public static readonly List<LootDrop> All = new List<LootDrop>();

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            PickupVanish.Play(visual);
            visual = null;
        }

        public override void OnDestroy()
        {
            All.Remove(this);
            base.OnDestroy();
        }

        public readonly NetworkVariable<LootKind> Kind = new NetworkVariable<LootKind>();
        public readonly NetworkVariable<int> Amount = new NetworkVariable<int>(1);

        private Transform visual, glint;
        private float phase;
        private float pickupAllowedAt, bornAt;

        public Relic RelicId => Relics.IdOf(Amount.Value);
        public int RelicTier => Relics.TierOf(Amount.Value);

        public ulong SetDownBy = ulong.MaxValue;
        private bool setterLeft;
        public const float SetDownStepAway = 2.4f;
        private bool landed;
        private const float HopSeconds = 0.55f;

        public static void ServerSpawnFromTable(NetworkObject prefab, LootTable table, Vector3 at, float goldScale, float share = 1f)
        {
            var raw = new List<(LootKind, int)>();
            int times = Mathf.FloorToInt(share) + (Random.value < share - Mathf.Floor(share) ? 1 : 0);
            for (int t = 0; t < Mathf.Max(1, times); t++) table.Roll(raw, goldScale);
            var rolls = new List<(LootKind, int)>();
            int gold = 0, embers = 0;
            foreach (var r in raw)
            {
                if (r.Item1 == LootKind.Gold) gold += r.Item2;
                else if (r.Item1 == LootKind.Embers) embers += r.Item2;
                else rolls.Add(r);
            }
            gold = Enemies.Difficulty.Gold(Mathf.RoundToInt(gold * Enemies.Difficulty.CoinCut));
            if (gold > 0) rolls.Add((LootKind.Gold, gold));

            embers = Enemies.Difficulty.Embers(Mathf.RoundToInt(embers * World.DungeonDirector.OmenEmbers * World.DungeonDirector.EventEmbers * Enemies.Difficulty.CoinCut));
            if (embers > 0) rolls.Add((LootKind.Embers, embers));
            for (int i = 0; i < rolls.Count; i++)
            {
                float a = (i / (float)Mathf.Max(1, rolls.Count)) * Mathf.PI * 2f + Random.value;
                var pos = World.DropSpots.Settle(at, at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (rolls.Count > 1 ? 0.9f : 0f));
                if (rolls[i].Item1 == LootKind.Relic && World.DungeonDirector.Instance != null)
                {
                    World.DungeonDirector.Instance.ServerOfferRelics(pos, at);
                    continue;
                }
                var obj = Object.Instantiate(prefab, pos, Quaternion.identity);
                var drop = obj.GetComponent<LootDrop>();
                drop.Kind.Value = rolls[i].Item1;
                drop.Amount.Value = rolls[i].Item2;
                obj.Spawn(destroyWithScene: true);
            }
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            BuildVisual();
            Art.ArmoryKit.Bake(visual);
            phase = Random.value * 10f;
            bornAt = Time.time;

            pickupAllowedAt = Time.time + 0.35f;
        }

        private Transform relicColumn;

        private float lift, nextWaterCheck;
        private float Buoyancy()
        {
            if (Time.time >= nextWaterCheck)
            {
                nextWaterCheck = Time.time + 0.4f;
                var surface = World.DungeonDirector.WaterSurface(transform.position);
                lift = surface.HasValue ? Mathf.Max(0f, surface.Value + 0.22f - (transform.position.y + 0.35f)) : 0f;
            }
            return lift;
        }

        private void Update()
        {
            if (relicColumn != null)
            {
                var cam = Art.ViewCamera.Current;
                bool near = cam != null && new Vector2(cam.transform.position.x - transform.position.x, cam.transform.position.z - transform.position.z).sqrMagnitude < 2.2f * 2.2f;
                if (relicColumn.gameObject.activeSelf == near) relicColumn.gameObject.SetActive(!near);
            }
            if (visual != null)
            {
                phase += Time.deltaTime;
                visual.localPosition = new Vector3(0f, 0.35f + Mathf.Sin(phase * 2.2f) * 0.07f + Buoyancy(), 0f);
                visual.localRotation = Quaternion.Euler(0f, phase * 70f, 0f);
                if (glint != null) TickGlint(glint, phase, NetworkObjectId * 1.7f);

                float age = Time.time - bornAt;
                if (age < HopSeconds)
                {
                    float t = age / HopSeconds;
                    visual.localPosition += Vector3.up * (4f * 0.9f * t * (1f - t)) + new Vector3(0f, -0.3f * (1f - t), 0f);
                    visual.localRotation = Quaternion.Euler(0f, phase * 70f + t * 540f, 0f);
                    visual.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, Mathf.Sqrt(t));
                }
                else if (!landed)
                {
                    landed = true;
                    visual.localScale = Vector3.one;
                    Vfx.Ring(transform.position + Vector3.up * 0.04f, 0.35f, new Color(1f, 0.85f, 0.45f, 0.6f), 0.3f);
                }

                if (Magnetic && Time.time >= pickupAllowedAt)
                {
                    var near = NearestCollector(out float magnet);
                    if (near != null)
                    {
                        float k = 1f - Mathf.Clamp01(Vector3.Distance(near.transform.position, transform.position) / magnet);
                        visual.position = Vector3.Lerp(visual.position, near.transform.position + Vector3.up * 1f, 0.15f + 0.5f * k);
                    }
                }
            }

            if (!IsServer || Time.time < pickupAllowedAt) return;

            if (Magnetic)
            {
                var pf = PetFetcher();
                if (pf != fetcher) { fetcher = pf; fetchSince = Time.time; }
                if (fetcher != null && Time.time - fetchSince >= Player.PetCompanion.FetchDelay)
                {
                    routedTo = null;
                    if (TryApply(fetcher.GetComponent<PlayerProgress>()))
                    {
                        if (!crumbled) PickedUpRpc(routedTo != null ? routedTo.NetworkObjectId : fetcher.NetworkObjectId);
                        NetworkObject.Despawn();
                        return;
                    }
                }
            }

            foreach (var life in PlayerLife.All)
            {
                if (life == null || life.Downed.Value) continue;
                var d = life.transform.position - transform.position;
                d.y *= 0.5f;
                if (life.NetworkObjectId == SetDownBy && !setterLeft)
                {
                    if (d.magnitude > SetDownStepAway) setterLeft = true;
                    continue;
                }
                if (d.magnitude > (Magnetic ? MagnetOf(life) : PickupRadius)) continue;

                routedTo = null;
                if (TryApply(life.GetComponent<PlayerProgress>()))
                {
                    if (!crumbled) PickedUpRpc(routedTo != null ? routedTo.NetworkObjectId : life.NetworkObjectId);
                    NetworkObject.Despawn();
                    return;
                }
            }
        }

        private bool crumbled;
        private PlayerProgress routedTo;

        private const int FairShareGap = 3;

        private PlayerProgress FairShare(PlayerProgress finder, System.Func<PlayerProgress, int> wealth, System.Func<PlayerProgress, bool> canTake)
        {
            if (!World.DungeonDirector.ShareLoot) return finder;
            PlayerProgress best = finder;
            int low = wealth(finder) - FairShareGap + 1;
            foreach (var pl in PlayerLife.All)
                if (pl != null && pl.TryGetComponent<PlayerProgress>(out var other) && other != finder && other.Stats != null && canTake(other) && wealth(other) < low) { best = other; low = wealth(other); }
            if (best != finder) routedTo = best;
            return best;
        }

        private bool TryApply(PlayerProgress progress)
        {
            if (!ApplyPickup(progress)) return false;
            if (!crumbled) RunLog.Note("loot", LootInfo.Name(Kind.Value) + (Kind.Value == LootKind.Relic ? " " + Relics.Name(RelicId) : "") + " x" + Amount.Value, routedTo != null ? routedTo : progress);
            return true;
        }

        private bool ApplyPickup(PlayerProgress progress)
        {
            if (progress == null || progress.Stats == null) return false;
            var kind = Kind.Value;

            if (kind == LootKind.Gold)
            {
                int got = Mathf.RoundToInt(Amount.Value * progress.GoldMultiplier);
                progress.ServerRelicFired(Relic.GildedSkull);
                progress.ServerRelicFired(Relic.TallymansLedger);
                PlayerProgress.ServerShareGold(progress, got);
                if (!World.DungeonDirector.InLobby) World.DungeonDirector.Instance?.QuestOnGold(got);
                return true;
            }
            if (kind == LootKind.Relic)
            {
                var relic = RelicId;
                int keptTier = RelicTier;
                var fair = FairShare(progress, p => p.RelicWealth, p => p.CanTakeRelic(relic));
                if (fair != progress && fair.ServerAddRelic(relic, keptTier)) return true;
                routedTo = null;

                bool teammateNeeds = false;
                foreach (var pl in PlayerLife.All)
                    if (pl != null && pl.TryGetComponent<PlayerProgress>(out var other) && other != progress && !other.HasRelic(relic) && other.CanTakeRelic(relic)) teammateNeeds = true;
                if ((!progress.HasRelic(relic) || !teammateNeeds) && progress.ServerAddRelic(relic, keptTier)) return true;

                foreach (var pl in PlayerLife.All)
                    if (pl != null && pl.TryGetComponent<PlayerProgress>(out var other) && other.CanTakeRelic(relic)) return false;
                int embers = 15 + 10 * Mathf.Max(0, World.DungeonDirector.Layout != null ? World.DungeonDirector.Layout.Depth : 0);
                PlayerProgress.ServerShareEmbers(progress, embers);
                crumbled = true;
                World.DungeonDirector.Instance?.ServerFeedAll("A second " + Relics.Name(RelicId) + " crumbles into " + embers + " embers (you already carry one)", LootInfo.EmberColor);
                return true;
            }
            if (kind == LootKind.PotionHP || kind == LootKind.PotionMP)
            {
                var pouch = progress.GetComponent<Player.Flasks>();
                if (pouch == null) return false;
                var k = kind == LootKind.PotionHP ? Player.Flasks.Kind.Health : Player.Flasks.Kind.Mana;
                int fit = pouch.ServerAdd(k, Mathf.Max(1, Amount.Value));
                if (fit <= 0) return false;
                if (fit < Amount.Value) { Amount.Value -= fit; return false; }
                return true;
            }
            if (kind == LootKind.Sigil)
            {
                FairShare(progress, p => p.SigilWealth, p => true).ServerAddSigil();
                return true;
            }
            if (kind == LootKind.RareItem)
            {
                var pouchR = progress.GetComponent<Flasks>();
                return pouchR != null && pouchR.ServerGiveRare((Progression.RareItem)Amount.Value);
            }
            if (kind == LootKind.Bone || kind == LootKind.Cloth || kind == LootKind.Iron)
            {
                progress.ServerAddPart(PartOf(kind), Amount.Value);
                return true;
            }
            if (kind == LootKind.Curio)
                return progress.TryGetComponent<Flasks>(out var curioPouch) && curioPouch.ServerGiveCurio((Curio)Amount.Value);
            if (kind == LootKind.Key)
            {
                if (!progress.TryGetComponent<Flasks>(out var ring) || !ring.ServerGiveKey((KeyKind)Amount.Value)) return false;
                World.DungeonDirector.Instance?.ServerFeedAll(progress.name + " takes the " + Curios.KeyName((KeyKind)Amount.Value), Curios.KeyColor((KeyKind)Amount.Value));
                return true;
            }
            if (kind == LootKind.Heirloom)
            {
                ushort item = Amount.Value >= Weapons.FirstId ? (ushort)Amount.Value : Weapons.Roll(progress.ClassId.Value, World.DungeonDirector.Layout != null ? World.DungeonDirector.Layout.Depth : 0);
                if (!progress.ServerGiveWeapon(item)) return false;
                int weaponId = Weapons.IdOf(item);
                World.DungeonDirector.Instance?.ServerFeedAll(progress.name + " claims " + Weapons.Label(item), Weapons.Glow(weaponId));
                return true;
            }
            if (kind == LootKind.Embers)
            {
                PlayerProgress.ServerShareEmbers(progress, Mathf.RoundToInt(Amount.Value * (progress.Wears(GearId.LanternOfTheLost) ? 1.4f : 1f) * (progress.Blessed(Blessing.Fortune) ? 1.5f : 1f)));
                return true;
            }
            return false;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void PickedUpRpc(ulong playerObjectId)
        {
            if (NetworkPlayer.Local != null && NetworkPlayer.Local.NetworkObjectId == playerObjectId)
            {
                var k = Kind.Value;
                if (k == LootKind.Gold) UI.GameHud.Pickup("gold", Amount.Value, " gold", LootInfo.GoldColor);
                else if (k == LootKind.Embers) UI.GameHud.Pickup("embers", Amount.Value, " embers", LootInfo.EmberColor);
                else if (k == LootKind.Sigil) UI.GameHud.Pickup("sigil", 1, " Sigil", LootInfo.SigilColor);
                else if (IsPart(k)) UI.GameHud.Pickup("part" + (int)k, Amount.Value, " " + Crafting.PartName(PartOf(k)), Crafting.PartColor(PartOf(k)));
                else if (k == LootKind.Key) UI.GameHud.Pickup("key" + Amount.Value, 1, " " + Curios.KeyName((KeyKind)Amount.Value), Curios.KeyColor((KeyKind)Amount.Value), "Opens the coffer chained with the same lock on this floor.");
                else if (k == LootKind.Relic) UI.GameHud.Pickup("relic" + Amount.Value, 1, " " + Relics.Name(RelicId) + (RelicTier > 0 ? " " + (RelicTier == 1 ? "II" : "III") : ""), Relics.GemColor(RelicId), Relics.Describe(RelicId));
            }

            var at = transform.position + Vector3.up * 0.4f;
            if (Kind.Value == LootKind.Gold) Sfx.Play(Sound.Coins, at, 0.6f);
            else if (Kind.Value == LootKind.Embers) Sfx.Play(Sound.Fire, at, 0.45f, 1.6f);
            else if (Kind.Value == LootKind.Sigil) Sfx.Play(Sound.Relic, at, 0.8f, 1.3f);
            else if (Kind.Value == LootKind.Heirloom) Sfx.Play(Sound.Relic, at, 1f, 0.75f);
            else if (Kind.Value == LootKind.Key) Sfx.Play(Sound.Chain, at, 0.7f, 1.5f);
            else if (Kind.Value == LootKind.Curio) Sfx.Play(Sound.Relic, at, 0.9f, 1.1f);
            else if (Kind.Value == LootKind.PotionHP || Kind.Value == LootKind.PotionMP) Sfx.Play(Sound.Potion, at, 0.7f, 1.1f);
            else if (IsPart(Kind.Value)) Sfx.Play(Kind.Value == LootKind.Bone ? Sound.Rattle : Kind.Value == LootKind.Iron ? Sound.Chain : Sound.Gear, at, 0.45f, 1.3f);
        }

        public static bool IsPart(LootKind k) => k == LootKind.Bone || k == LootKind.Cloth || k == LootKind.Iron;
        public static Part PartOf(LootKind k) => k == LootKind.Bone ? Part.Bone : k == LootKind.Cloth ? Part.Cloth : Part.Iron;

        private void BuildVisual()
        {
            visual = MeshKit.Pivot(transform, "Visual", Vector3.up * 0.35f);

            if (Kind.Value == LootKind.Relic)
            {
                BuildRelicVisual(RelicId);
                return;
            }

            if (Kind.Value == LootKind.Gold)
            {
                BuildCoinPile(visual, Amount.Value);
                glint = BuildGlint(visual, new Vector3(0.03f, -0.17f, 0.02f));
                AddLight(new Color(1f, 0.75f, 0.3f), 1.2f);
                return;
            }

            if (Kind.Value == LootKind.PotionHP || Kind.Value == LootKind.PotionMP)
            {
                bool mana = Kind.Value == LootKind.PotionMP;
                var pc = mana ? new Color(0.3f, 0.5f, 1f) : new Color(0.95f, 0.2f, 0.2f);
                Art.ArmoryKit.Potion(visual, pc, mana);
                AddLight(pc, 1.6f);
                return;
            }

            if (Kind.Value == LootKind.RareItem)
            {
                var item = (Progression.RareItem)Amount.Value;
                var rc = Progression.RareItems.Color(item);
                if (Progression.RareItems.IsTome(item)) Art.ArmoryKit.Tome(visual, rc);
                else Art.ArmoryKit.Elixir(visual, rc);
                AddLight(rc, 2.4f);
                return;
            }

            if (Kind.Value == LootKind.Curio)
            {
                var curio = (Curio)Amount.Value;
                Art.CharacterArt.BuildCurio(visual, curio, 1.6f);
                AddLight(Curios.Color(curio), 2.4f);
                return;
            }

            if (Kind.Value == LootKind.Key)
            {
                var key = (KeyKind)Amount.Value;
                Art.CharacterArt.BuildKey(MeshKit.Pivot(visual, "Tilt", Vector3.zero, new Vector3(0f, 0f, 25f)), key, 1.5f);
                AddLight(Curios.KeyColor(key), 2f);
                return;
            }

            if (Kind.Value == LootKind.Heirloom && Amount.Value >= Weapons.FirstId)
            {
                int weaponId = Weapons.IdOf((ushort)Amount.Value);
                var tilt = MeshKit.Pivot(visual, "Tilt", Vector3.zero, new Vector3(0f, 0f, 80f));
                var mark = Weapons.MarkOf((ushort)Amount.Value);
                if (Weapons.Get(weaponId) != null) Art.CharacterArt.BuildWeaponModel(tilt, weaponId, 1.1f, mark);
                else Art.ArmoryKit.Casket(tilt, Heirlooms.CasketColor);
                AddLight(mark != WeaponMark.None ? Weapons.MarkColor(mark) : Weapons.Glow(weaponId), mark != WeaponMark.None ? 3.2f : 2.4f);
                return;
            }

            if (Kind.Value == LootKind.Heirloom)
            {
                Art.ArmoryKit.Casket(visual, Heirlooms.CasketColor);
                AddLight(Heirlooms.CasketColor, 2.6f);
                return;
            }

            if (Kind.Value == LootKind.Sigil)
            {
                Art.ArmoryKit.Tablet(visual, LootInfo.SigilColor);
                AddLight(LootInfo.SigilColor, 2.2f);
                return;
            }

            if (IsPart(Kind.Value))
            {
                if (Kind.Value == LootKind.Bone) Art.ArmoryKit.BoneScrap(visual);
                else if (Kind.Value == LootKind.Cloth) Art.ArmoryKit.ClothScrap(visual);
                else Art.ArmoryKit.IronScrap(visual);
                AddLight(Crafting.PartColor(PartOf(Kind.Value)), 0.8f);
                return;
            }

            if (Kind.Value == LootKind.Embers)
            {
                Art.ArmoryKit.EmberCluster(visual, Amount.Value, LootInfo.EmberColor);
                AddLight(LootInfo.EmberColor, 1.6f);
            }
        }

        public static void BuildCoinPile(Transform parent, int amount) => Art.ArmoryKit.CoinPile(parent, amount);

        public static Transform BuildGlint(Transform parent, Vector3 at)
        {
            var glint = MeshKit.Pivot(parent, "Glint", at);
            foreach (var size in new[] { new Vector3(0.16f, 0.012f, 0.004f), new Vector3(0.012f, 0.16f, 0.004f) })
            {
                var ray = MeshKit.Part(glint, "GlintRay", MeshKit.Box(size), Mat.Glow, Vector3.zero);
                var r = ray.GetComponent<Renderer>();
                ArtLibrary.SetGlow(r, new Color(1f, 0.92f, 0.6f) * 2.2f);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            glint.localScale = Vector3.zero;
            return glint;
        }

        public static void TickGlint(Transform glint, float time, float seed)
        {
            float flash = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 1.3f + seed)), 24f);
            glint.localScale = Vector3.one * flash;
            if (flash <= 0.001f) return;
            var cam = Art.ViewCamera.Current;
            if (cam != null) glint.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, time * 90f);
        }

        private void BuildRelicVisual(Relic relic)
        {
            var color = Relics.GemColor(relic);
            visual.localScale = Vector3.one * 1.7f;
            RelicArt.Build(visual, relic);

            var beam = MeshKit.Part(transform, "Beam", MeshKit.Cylinder(0.07f, 0.03f, 11f, 8), Mat.Glow, Vector3.zero);
            ArtLibrary.SetGlow(beam.GetComponent<Renderer>(), color * 1.4f);
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var column = MeshKit.Part(transform, "Column", MeshKit.Cylinder(0.45f, 0.2f, 7f, 12), Mat.Smoke, Vector3.zero);
            relicColumn = column.transform;
            ArtLibrary.Tint(column.GetComponent<Renderer>(), new Color(color.r, color.g, color.b, 0.14f));
            column.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var halo = MeshKit.Pivot(transform, "Halo", Vector3.up * 0.04f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                var dash = MeshKit.Part(halo, "HaloDash", MeshKit.Box(new Vector3(0.22f, 0.01f, 0.05f)), Mat.Glow, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.95f, new Vector3(0f, -i * 30f, 0f));
                ArtLibrary.SetGlow(dash.GetComponent<Renderer>(), color * 1.3f);
                dash.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            halo.gameObject.AddComponent<Art.Spin>().DegreesPerSecond = 40f;
            gameObject.AddComponent<Art.RelicSparks>().Color = color;
            AddLight(color, 6f);
        }

        private void AddLight(Color color, float intensity)
        {
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(visual, false);
            light.type = LightType.Point;
            light.color = color;
            light.range = 3f;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }
    }
}
