using System.Linq;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Classes;
using Deepbound.Combat;
using Deepbound.Core;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepbound.Player
{
    [RequireComponent(typeof(Health))]
    public class MageKit : NetworkBehaviour, IClassKit
    {
        public const float FireboltInterval = 0.42f, FireboltDamage = 23f, FireboltSpeed = 32f, FireboltMana = 0f;

        public const float FrostboltInterval = 0.95f, FrostboltDamage = 44f, FrostboltSpeed = 28f, FrostboltMana = 20f, ChillSeconds = 5f, FrostboltCooldown = 2.2f;

        public const float WaveCooldown = 8f, WaveMana = 18f, WaveLength = 8f, WaveArc = 70f, WaveSeconds = 0.5f, WaveDamage = 20f, WaveStun = 0.5f, WavePush = 7f;

        public const float WaveWetDamage = 1.6f, WaveWetStun = 1f;
        public const float MeteorCooldown = 14f, MeteorMana = 50f, MeteorDelay = 1.3f, MeteorRadius = 3.6f, MeteorDamage = 60f;
        public const float ShatterMultiplier = 1.75f, BrimAt = 0.8f, BrimDamage = 1.3f;

        public const float FireboltRange = 20f, FrostboltRange = 22f, MeteorAimRange = 24f;
        public float AttackRange => FireboltRange * (progress != null ? progress.RangeMultiplier : 1f);
        private float RangeMul => progress != null ? progress.RangeMultiplier : 1f;

        private float Shatter => ShatterMultiplier;

        public const float FlameInterval = 0.15f, FlameRange = 6f, FlameArc = 40f, FlameShare = 0.36f, IgniteAfter = 1.1f;
        public const float StormShare = 1.1f, ForkRange = 6f, ForkShare = 0.6f, StormAim = 9f;
        private readonly Dictionary<Health, float> inFlame = new Dictionary<Health, float>();
        private readonly Dictionary<Health, float> lastFlamed = new Dictionary<Health, float>();
        private float lastServerFlame;

        private Health health;
        private PlayerLife life;
        private FirstPersonMotor motor;
        private NetworkPlayer player;
        private PlayerProgress progress;

        public float Mana { get; private set; }
        private float nextCast, waveReadyAt, meteorReadyAt, frostReadyAt;
        private bool manaInitialised;
        public bool Brimming => Mana >= ManaMax * BrimAt;

        private struct PendingMeteor { public Vector3 At, From; public float When, Radius, Scale; public bool Mini; }
        private readonly List<PendingMeteor> meteors = new List<PendingMeteor>();
        private float lastServerBolt;

        private void Awake()
        {
            health = GetComponent<Health>();
            life = GetComponent<PlayerLife>();
            motor = GetComponent<FirstPersonMotor>();
            player = GetComponent<NetworkPlayer>();
            progress = GetComponent<PlayerProgress>();
        }

        private bool Active => progress.ClassId.Value == ClassId.Mage;
        private float ManaMax => progress.Value(StatType.MP);
        private float ManaRegen => (3f + progress.Value(StatType.WIS) * 0.15f) * progress.ManaRegenScale;

        public ClassId Class => ClassId.Mage;
        public string ResourceName => "Mana";
        public string ResourceHint => Brimming ? "Brimming: your next spell deals 30% more" : "Spells never fail  ·  refill above 80% to Brim";
        public bool ResourceHintTeaches => true;
        public Color ResourceColor => Flasks.ManaColor;
        public float Resource => Mana;
        public float ResourceMax => ManaMax;
        public void RestoreResource(float fraction) => Mana = Mathf.Min(ResourceMax, Mana + ResourceMax * fraction);
        public void ShaveCooldowns(float seconds) { waveReadyAt -= seconds; meteorReadyAt -= seconds; }

        private string PrimaryName => progress.HeirloomDrawn ? "Ember Orrery" : progress.OnPath(1) ? "Flame Stream" : progress.OnPath(2) ? "Chain Lightning" : "Firebolt";

        public void FillAbilities(List<AbilityView> into)
        {
            into.Add(new AbilityView { Key = "LMB", Name = PrimaryName, });
            into.Add(new AbilityView { Key = "RMB", Name = "Frostbolt", Active = Brimming, Remaining = frostReadyAt - Time.time, Cooldown = FrostboltCooldown * progress.AttackTimeMultiplier });
            into.Add(new AbilityView { Key = "Q", Name = "Tidal Wave", Remaining = waveReadyAt - Time.time, Cooldown = WaveCooldown * progress.CooldownFor(AbilitySlot.Q) });
            into.Add(new AbilityView { Key = "E", Name = "Meteor", Remaining = meteorReadyAt - Time.time, Cooldown = MeteorCooldown * progress.CooldownFor(AbilitySlot.E) });
        }

        private void Update()
        {
            if (IsServer) ResolveMeteors();
            if (!IsOwner || !Active) return;

            if (!manaInitialised) { Mana = ManaMax; manaInitialised = true; }
            Mana = Mathf.Min(ManaMax, Mana + ManaRegen * Time.deltaTime);
            motor.SpeedMultiplier = progress.SpeedMultiplier;
            motor.CanSprint = true;

            bool canAct = life.CanAct && motor.ActionsReady;
            if (!canAct || !progress.HeirloomDrawn) DouseOrrery();
            if (!canAct) return;
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            float rate = progress.AttackTimeMultiplier;

            bool orrery = progress.HeirloomDrawn && OrreryTick(rate);
            if (!orrery && UI.Binds.PrimaryHeld && Time.time >= nextCast && progress.OnPath(1))
            {
                nextCast = Time.time + FlameInterval * rate;
                if (Time.time - lastFlameAnim > 0.4f) { player.ViewModelCast(false); lastFlameAnim = Time.time; }
                FlameRpc(player.AimOrigin + player.AimForward * 0.5f, player.AimForward);
            }
            else if (!orrery && UI.Binds.PrimaryHeld && Time.time >= nextCast)
            {
                nextCast = Time.time + FireboltInterval * rate;
                player.ViewModelCast(false);
                BoltRpc(player.AimOrigin + player.AimForward * 0.6f, player.AimForward, false, false);
            }

            else if (UI.Binds.SecondaryHeld && Time.time >= nextCast && Time.time >= frostReadyAt)
            {
                bool brim = Spend(FrostboltMana);
                nextCast = Time.time + FrostboltInterval * rate;
                frostReadyAt = Time.time + FrostboltCooldown * rate;
                player.ViewModelCast(true);
                BoltRpc(player.AimOrigin + player.AimForward * 0.6f, player.AimForward, true, brim);
            }

            if (UI.Binds.Down(UI.Bind.AbilityQ) && Time.time >= waveReadyAt)
            {
                var dir = player.AimForward;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    bool brim = Spend(WaveMana);
                    waveReadyAt = Time.time + WaveCooldown * progress.CooldownFor(AbilitySlot.Q);
                    player.Gesture(RigAction.Thrust, 0.5f);
                    player.AddShake(0.1f);
                    WaveRpc(dir.normalized, brim);
                }
            }

            if (UI.Binds.Down(UI.Bind.AbilityE) && Time.time >= meteorReadyAt &&
                TryAimGround(out var spot))
            {
                bool brim = Spend(MeteorMana);
                meteorReadyAt = Time.time + MeteorCooldown * progress.CooldownFor(AbilitySlot.E);
                player.Gesture(RigAction.Summon, 0.7f);
                MeteorRpc(spot, brim);
            }
        }

        private bool Spend(float cost)
        {
            bool brim = Brimming;
            Mana = Mathf.Max(0f, Mana - cost);
            return brim;
        }

        public float ServerBrimScale(bool brim)
        {
            if (!brim) return 1f;
            BrimFxRpc();
            return BrimDamage;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BrimFxRpc()
        {
            var at = transform.position + Vector3.up * 1.3f + transform.forward * 0.5f;
            Vfx.Ring(transform.position + Vector3.up * 0.05f, 1.4f, Flasks.ManaColor, 0.35f);
            Vfx.Flash(at, Flasks.ManaColor, 1.4f, 4f, 0.25f);
            Sfx.Play(Sound.Relic, at, 0.45f, 1.3f);
        }

        private bool TryAimGround(out Vector3 spot) => player.TryAimFloor(MeteorAimRange * RangeMul, out spot);
        private float lastFlameAnim;

        [Rpc(SendTo.Server)]
        private void FlameRpc(Vector3 origin, Vector3 forward) => ServerFlame(origin, forward);

        public void ServerFlame(Vector3 origin, Vector3 forward)
        {
            if (!life.CanAct || Time.time - lastServerFlame < FlameInterval * 0.6f) return;
            lastServerFlame = Time.time;
            if (Vector3.Distance(origin, transform.position + Vector3.up * 1.6f) > 2.5f) origin = transform.position + Vector3.up * 1.6f;
            float att = progress.AttackMultiplier;
            ulong me = NetworkObjectId;
            float range = FlameRange * RangeMul;
            foreach (var h in CombatQuery.Arc(origin, forward, range, FlameArc, Team.Enemies))
            {
                if (!CombatQuery.ClearLine(origin, h)) continue;
                bool shatter = h.ServerConsumeChill();
                if (shatter) Combos.Popup(h, ComboKind.Shatter, progress);
                h.Tag(shatter ? "Flame shatter" : "Flame").ServerDamage(FireboltDamage * FlameShare * att * (shatter ? Shatter : 1f), transform.position, me);
                if (!h.IsAlive) continue;
                h.ServerScorch(2f, me);

                if (progress.Mastered(1))
                {
                    if (!lastFlamed.TryGetValue(h, out var last) || Time.time - last > 0.5f) inFlame[h] = Time.time;
                    lastFlamed[h] = Time.time;
                    if (Time.time - inFlame[h] >= IgniteAfter)
                    {
                        inFlame[h] = Time.time + 3f;
                        AbilityKit.Bleed(this, h, FireboltDamage * 0.8f * att, 3f, me, "Burning");
                        progress.AbilityTextRpc(h.Center + Vector3.up, "ABLAZE", PlayerProgress.FxKind.Fire);
                    }
                }
            }
            if (inFlame.Count > 40) { inFlame.Clear(); lastFlamed.Clear(); }
            FlameFxRpc(origin, forward, range);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FlameFxRpc(Vector3 origin, Vector3 forward, float range)
        {
            var c = new Color(1f, 0.5f, 0.15f);
            for (int i = 0; i < 3; i++)
            {
                var dir = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(-FlameArc * 0.4f, FlameArc * 0.4f), 0f) * forward;
                FxSprite.Billboard(i == 0 ? "flame_03" : "fire_01", origin + forward * 0.3f, dir * range * 2.2f, 0.45f, 0.25f, 1.4f, new Color(1f, 0.6f, 0.25f, 0.85f), 90f, 1.5f);
            }
            Vfx.Embers(origin + forward * range * 0.4f, 3, c, 4f, 0.06f, 0.4f);
            if (Time.time - lastFlameSound > 0.3f) { lastFlameSound = Time.time; Sfx.Play(Sound.Fire, origin + forward * 2f, 0.5f, 0.8f); }
            if (!IsOwner && Random.value < 0.3f) player.Rig?.Play(RigAction.Cast, 0.25f);
        }
        private float lastFlameSound;

        public void ServerStorm(Vector3 origin, Vector3 direction)
        {
            float att = progress.AttackMultiplier;
            ulong me = NetworkObjectId;
            float range = FireboltRange * RangeMul;
            StormCastFxRpc(origin, direction);
            var first = StormTarget(origin, direction, range, Team.Enemies);
            bool ray = Physics.Raycast(origin, direction, out var wall, range, ~0, QueryTriggerInteraction.Ignore);
            var struckProp = ray ? wall.collider.GetComponentInParent<Health>() : null;
            if (struckProp != null && (!struckProp.IsAlive || !CombatQuery.Matches(struckProp, Team.Enemies))) struckProp = null;
            if (struckProp != null && (first == null || wall.distance < Vector3.Distance(origin, first.Center))) first = struckProp;
            if (first == null) first = StormTarget(origin, direction, range, Team.Props);
            if (first == null)
            {
                progress.AbilityLinkRpc(origin, ray ? wall.point : origin + direction * range, PlayerProgress.FxKind.Storm);
                return;
            }
            bool master = progress.Mastered(2);
            var struck = new HashSet<Health>();
            var from = origin;
            var target = first;
            for (int i = 0; i <= (master ? 4 : 2) && target != null; i++)
            {
                struck.Add(target);
                bool shatter = target.ServerConsumeChill();
                if (shatter) Combos.Popup(target, ComboKind.Shatter, progress);
                (i == 0 ? target : target.Ticking()).Tag(i == 0 ? "Lightning" : "Fork").ServerDamage(FireboltDamage * att * (i == 0 ? StormShare : ForkShare) * (shatter ? Shatter : 1f), transform.position, me);
                if (master) AbilityKit.Stun(target, 0.15f);
                progress.AbilityLinkRpc(from, target.Center, PlayerProgress.FxKind.Storm);
                from = target.Center;
                target = AbilityKit.Nearest(target.transform.position, ForkRange, struck);
            }
            StormImpactFxRpc(first.Center);
        }

        public static readonly Color StormColor = new Color(0.7f, 0.85f, 1f);

        [Rpc(SendTo.ClientsAndHost)]
        private void StormCastFxRpc(Vector3 origin, Vector3 direction)
        {
            AbilityFx.Muzzle(player.FxHand, direction, StormColor, player.FxHandScale + 0.2f);
            Sfx.Play(Sound.Shatter, origin, 0.35f, 2f);
            if (!IsOwner) player.Rig?.Play(RigAction.Thrust, 0.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void StormImpactFxRpc(Vector3 at)
        {
            Vfx.Flash(at, StormColor, 3f, 4f, 0.12f);
            Vfx.Embers(at, 10, StormColor, 6f, 0.04f, 0.35f);
            FxSprite.Scorch(at, 0.35f);
            if (IsOwner) player.ConfirmHit(0.6f);
        }

        private static Health StormTarget(Vector3 origin, Vector3 direction, float range, Team team)
        {
            Health best = null;
            float bestAngle = StormAim;
            foreach (var h in Health.All)
            {
                if (h == null || h.Team != team || !h.IsAlive) continue;
                var to = h.Center - origin;
                if (to.magnitude > range) continue;
                float a = Vector3.Angle(direction, to);
                if (a < bestAngle && CombatQuery.ClearLine(origin, h)) { bestAngle = a; best = h; }
            }
            return best;
        }

        [Rpc(SendTo.Server)]
        private void BoltRpc(Vector3 origin, Vector3 direction, bool frost, bool brim)
        {
            if (!life.CanAct) return;
            if (Time.time - lastServerBolt < FireboltInterval * 0.5f) return;
            lastServerBolt = Time.time;
            ServerBolt(origin, direction, frost, brim);
        }

        public void ServerBolt(Vector3 origin, Vector3 direction, bool frost, bool brim = false)
        {
            if (Vector3.Distance(origin, transform.position + Vector3.up * 1.6f) > 2.5f) origin = transform.position + Vector3.up * 1.6f;

            float att = progress.AttackMultiplier;
            ulong me = NetworkObjectId;

            var casterPos = transform.position;
            if (frost)
            {
                att *= ServerBrimScale(brim);
                Arrows.ServerFire(origin, direction, 0f, Team.Enemies, me, FrostboltSpeed, h =>
                {
                    h.Tag("Frostbolt").ServerDamage(FrostboltDamage * att, casterPos, me);
                    h.ServerChill(ChillSeconds);
                    if (this != null) ImpactFxRpc(h.Center, true, false);
                }, false, FrostboltRange * RangeMul, 0f, end => World.DungeonDirector.Instance?.ServerFreezeWater(end, World.DungeonDirector.BoltIceRadius));
            }
            else if (progress.OnPath(2))
            {
                ServerStorm(origin, direction);
                return;
            }
            else
            {
                float shatterMul = Shatter;
                Arrows.ServerFire(origin, direction, 0f, Team.Enemies, me, FireboltSpeed, h =>
                {
                    bool shatter = h.ServerConsumeChill();
                    if (shatter && this != null) Combos.Popup(h, ComboKind.Shatter, progress);
                    h.Tag(shatter ? "Firebolt shatter" : "Firebolt").ServerDamage(FireboltDamage * att * (shatter ? shatterMul : 1f), casterPos, me);

                    if (this != null && soaked.TryGetValue(h, out var wetUntil) && Time.time < wetUntil)
                    {
                        soaked.Remove(h);
                        AbilityKit.Blast(h.Center, SteamRadius, FireboltDamage * att * SteamShare, me, "Steam", s => s.ServerScorch(3f, me));
                        progress.AbilityBurstRpc(h.Center, SteamRadius, PlayerProgress.FxKind.Water);
                        progress.AbilityTextRpc(h.Center + Vector3.up, "STEAM", PlayerProgress.FxKind.Frost);
                    }
                    if (this != null) ImpactFxRpc(h.Center, false, shatter);
                }, false, FireboltRange * RangeMul);
            }
            BoltFxRpc(origin, direction, frost);
        }

        [Rpc(SendTo.Server)]
        private void MeteorRpc(Vector3 spot, bool brim) => ServerMeteor(spot, brim);

        public void ServerMeteor(Vector3 spot, bool brim = false)
        {
            if (!life.CanAct || Vector3.Distance(spot, transform.position) > MeteorAimRange * RangeMul + 3f) return;
            spot = Vfx.Settle(spot);
            var from = transform.position;
            meteors.Add(new PendingMeteor { At = spot, From = from, When = Time.time + MeteorDelay, Radius = MeteorRadius, Scale = ServerBrimScale(brim) });
            Enemies.AiDanger.Mark(spot, MeteorRadius + 0.6f, MeteorDelay + 0.2f);

            bool twin = progress.A(AbilitySlot.E, 2);
            if (twin) meteors.Add(new PendingMeteor { At = spot, From = from, When = Time.time + MeteorDelay + 0.7f, Radius = MeteorRadius, Scale = 1f });
            MeteorWarnRpc(spot, twin);

            if (progress.A(AbilitySlot.E, 1)) progress.AbilityLaneRpc(Vfx.Floor(from), spot - from, Flat(spot - from).magnitude, 2f, MeteorDelay, PlayerProgress.FxKind.Fire);

            if (progress.B(AbilitySlot.E, 1))
                AbilityKit.Later(this, MeteorDelay - 0.45f, () =>
                {
                    foreach (var h in CombatQuery.Circle(spot, GravityRadius, Team.Enemies))
                        if (!AbilityKit.IsBoss(h)) AbilityKit.PullTo(h, spot, 1.1f);
                    progress.AbilityBurstRpc(spot, GravityRadius * 0.5f, PlayerProgress.FxKind.Shadow);
                });
        }

        [Rpc(SendTo.Server)]
        private void WaveRpc(Vector3 direction, bool brim) => ServerWave(direction, brim);

        public bool WaveWet
        {
            get
            {
                var layout = World.DungeonDirector.Layout;
                if (layout == null || World.DungeonDirector.InLobby) return false;
                return World.DungeonTheme.ForDepth(layout.Depth).WaterDepth > 0f || World.DungeonDirector.InWater(transform.position);
            }
        }

        public void ServerWave(Vector3 direction, bool brim = false)
        {
            if (!life.CanAct) return;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return;
            direction.Normalize();
            bool wet = WaveWet;
            float length = WaveLength * RangeMul;

            bool ring = progress.A(AbilitySlot.Q, 3);
            if (ring) length *= RingShare;
            WaveFxRpc(transform.position, direction, wet, length, ring);
            float scale = ServerBrimScale(brim);
            StartCoroutine(RollWave(transform.position, direction, wet, length, ring, true, scale));

            if (progress.B(AbilitySlot.Q, 2))
                AbilityKit.Later(this, SwellDelay, () =>
                {
                    if (!health.IsAlive) return;
                    WaveFxRpc(transform.position, direction, wet, length, ring);
                    StartCoroutine(RollWave(transform.position, direction, wet, length, ring, false, scale));
                });
        }

        public const float RingShare = 0.7f, SwellDelay = 0.6f, FloodSeconds = 5f, WhirlSeconds = 3f, WhirlRadius = 4.5f, SoakSeconds = 4f;
        public const float SteamRadius = 2.5f, SteamShare = 0.8f, GravityRadius = 7f, CraterSeconds = 5f, AftermathDelay = 2f;
        private readonly Dictionary<Health, float> soaked = new Dictionary<Health, float>();
        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward; }

        private System.Collections.IEnumerator Flood(Vector3 from, Vector3 dir, float length)
        {
            float end = Time.time + FloodSeconds;
            while (Time.time < end)
            {
                foreach (var h in AbilityKit.Lane(from, dir, length, 1.6f)) h.ServerChill(1.5f);
                yield return new WaitForSeconds(0.5f);
            }
        }

        private System.Collections.IEnumerator Whirl(Vector3 at)
        {
            progress.AbilityCircleRpc(at, WhirlRadius, WhirlSeconds, PlayerProgress.FxKind.Water);
            float end = Time.time + WhirlSeconds;
            while (Time.time < end)
            {
                foreach (var h in CombatQuery.Circle(at, WhirlRadius + 1f, Team.Enemies))
                    if (!AbilityKit.IsBoss(h)) AbilityKit.PullTo(h, at, 0.5f);
                progress.AbilityBurstRpc(at, 1.2f, PlayerProgress.FxKind.Water);
                yield return new WaitForSeconds(0.5f);
            }
            AbilityKit.Blast(at, WhirlRadius * 0.6f, WaveDamage * progress.AttackMultiplier, NetworkObjectId, "Whirlpool", h => AbilityKit.Stun(h, 1f));
            progress.AbilityBurstRpc(at, WhirlRadius, PlayerProgress.FxKind.Water);
        }

        private System.Collections.IEnumerator Crater(Vector3 at, float radius)
        {
            progress.AbilityCircleRpc(at, radius, CraterSeconds, PlayerProgress.FxKind.Fire);
            float end = Time.time + CraterSeconds;
            while (Time.time < end)
            {
                yield return new WaitForSeconds(0.5f);
                AbilityKit.Blast(at, radius, 9f * progress.AttackMultiplier * 0.5f, NetworkObjectId, "Molten Crater", h => h.ServerScorch(2f, NetworkObjectId));
                progress.AbilityBurstRpc(at + Random.insideUnitSphere * radius * 0.5f, 0.4f, PlayerProgress.FxKind.Fire);
            }
        }

        private void MiniMeteor(Vector3 at, float delay)
        {
            meteors.Add(new PendingMeteor { At = at, From = at, When = Time.time + delay, Radius = MeteorRadius * 0.5f, Scale = 0.45f, Mini = true });
            MiniWarnRpc(at, delay);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MiniWarnRpc(Vector3 at, float delay)
        {
            Telegraph.Show(at, MeteorRadius * 0.5f, delay, null, Telegraph.Friendly, keep: true);
            MeteorFall.Spawn(at, delay, (int)(at.x * 31f + at.z * 17f));
        }

        private System.Collections.IEnumerator RollWave(Vector3 from, Vector3 dir, bool wet, float length, bool ring, bool first, float scale)
        {
            float damage = WaveDamage * progress.AttackMultiplier * progress.Potency(AbilitySlot.Q) * scale * (wet ? WaveWetDamage : 1f);
            float stun = wet ? WaveWetStun : WaveStun;

            bool cold = progress.A(AbilitySlot.Q, 2);
            bool undertow = progress.A(AbilitySlot.Q, 1);
            bool soak = progress.B(AbilitySlot.Q, 4);
            var struck = new HashSet<Health>();
            float start = Time.time;
            ulong me = NetworkObjectId;
            while (true)
            {
                float k = Mathf.Clamp01((Time.time - start) / WaveSeconds);
                float front = Mathf.Max(1.5f, length * k);
                foreach (var h in CombatQuery.Arc(from + Vector3.up * 0.9f, dir, front, ring ? 360f : WaveArc, Team.Enemies))
                {
                    if (h == null || !h.IsAlive || !struck.Add(h)) continue;
                    h.Tag("Tidal Wave").ServerDamage(damage, from, me);
                    if (cold) h.ServerChill(ChillSeconds);
                    if (soak) soaked[h] = Time.time + SoakSeconds;
                    if (h.TryGetComponent<ICrowdControl>(out var cc))
                    {
                        cc.ServerStun(stun);
                        var away = ring ? Flat(h.transform.position - from) : dir;

                        cc.ServerKnockback((undertow ? -away * 0.75f : away) * WavePush * (wet ? 1.3f : 1f));
                    }
                }
                if (k >= 1f) break;
                yield return null;
            }

            if (progress.B(AbilitySlot.Q, 3) && struck.Count > 1)
            {
                float extra = damage * 0.25f * Mathf.Min(4, struck.Count - 1);
                foreach (var h in struck) if (h != null && h.IsAlive) h.Tag("Crushing Weight").ServerDamage(extra, from, me);
                progress.AbilityTextRpc(from + dir * (length * 0.5f) + Vector3.up * 2f, "CRUSHING x" + struck.Count, PlayerProgress.FxKind.Water);
            }
            if (!first) yield break;

            if (progress.B(AbilitySlot.Q, 1) && !ring)
            {
                progress.AbilityLaneRpc(Vfx.Floor(from), dir, length, 3.2f, FloodSeconds, PlayerProgress.FxKind.Water);
                StartCoroutine(Flood(from, dir, length));
            }

            if (progress.A(AbilitySlot.Q, 4)) StartCoroutine(Whirl(Vfx.Floor(ring ? from : from + dir * length * 0.85f)));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void WaveFxRpc(Vector3 from, Vector3 dir, bool wet, float length, bool ring)
        {
            if (ring) for (int i = 0; i < 4; i++) TidalWave.Spawn(from, Quaternion.Euler(0f, i * 90f, 0f) * dir, length, 90f, WaveSeconds, wet);
            else TidalWave.Spawn(from, dir, length, WaveArc, WaveSeconds, wet);
            Sfx.Play(Sound.Splash, from + Vector3.up, 1f, 0.75f);
            Sfx.Play(Sound.Splash, from + dir * (length * 0.5f) + Vector3.up, 0.8f, 0.6f);
            player.Act(RigAction.Thrust, 0.5f);
        }

        private void ResolveMeteors()
        {
            for (int i = meteors.Count - 1; i >= 0; i--)
            {
                if (Time.time < meteors[i].When) continue;
                var m = meteors[i];
                var at = m.At;
                meteors.RemoveAt(i);

                int shattered = 0;
                float potency = progress.Potency(AbilitySlot.E);
                bool frost = progress.B(AbilitySlot.E, 3) && !m.Mini;
                var killed = new List<Health>();
                foreach (var h in CombatQuery.Circle(at, m.Radius, Team.Enemies))
                {
                    bool shatter = h.ServerConsumeChill();
                    if (shatter)
                    {
                        shattered++;
                        Combos.Popup(h, ComboKind.Shatter, progress);
                    }
                    h.Tag(shatter ? "Meteor shatter" : m.Mini ? "Star" : "Meteor").ServerDamage(MeteorDamage * progress.AttackMultiplier * potency * m.Scale * (shatter ? Shatter : 1f), at + Vector3.up, NetworkObjectId);
                    if (!h.IsAlive) { killed.Add(h); continue; }

                    if (frost) { AbilityKit.Stun(h, 1.5f); h.ServerChill(ChillSeconds); }
                    else if (!shatter) h.ServerScorch(5f, NetworkObjectId);
                }
                MeteorImpactRpc(at, shattered > 0 || frost, m.Radius);
                if (frost) progress.AbilityBurstRpc(at, m.Radius, PlayerProgress.FxKind.Frost);
                if (!m.Mini)
                {
                    if (progress.A(AbilitySlot.E, 1))
                    {
                        var dir = Flat(at - m.From);
                        float len = Flat(at - m.From).magnitude;
                        len = new Vector2(at.x - m.From.x, at.z - m.From.z).magnitude;
                        foreach (var h in AbilityKit.Lane(m.From, dir, len, 1f)) { h.Tag("Comet Trail").ServerDamage(MeteorDamage * progress.AttackMultiplier * potency * 0.45f, m.From, NetworkObjectId); h.ServerScorch(4f, NetworkObjectId); }
                        for (int k = 1; k <= 4; k++) progress.AbilityBurstRpc(Vector3.Lerp(m.From, at, k / 5f), 0.8f, PlayerProgress.FxKind.Fire);
                    }

                    if (progress.B(AbilitySlot.E, 2)) StartCoroutine(Crater(at, m.Radius * 0.8f));

                    if (progress.A(AbilitySlot.E, 3))
                        for (int s = 0; s < 3; s++)
                        {
                            float ang = (s * 120f + Random.Range(-25f, 25f)) * Mathf.Deg2Rad;
                            MiniMeteor(Vfx.Floor(at + new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * Random.Range(3f, 5f)), 0.6f + s * 0.2f);
                        }

                    if (progress.A(AbilitySlot.E, 4))
                    {
                        var taken = new HashSet<Health>(killed);
                        for (int c = 0; c < Mathf.Min(3, killed.Count); c++)
                        {
                            var next = AbilityKit.Nearest(killed[c].transform.position, 10f, taken);
                            if (next == null) break;
                            taken.Add(next);
                            MiniMeteor(next.transform.position, 0.7f + c * 0.15f);
                        }
                    }

                    if (progress.B(AbilitySlot.E, 4))
                    {
                        float r2 = m.Radius * 1.5f;
                        progress.AbilityCircleRpc(at, r2, AftermathDelay, PlayerProgress.FxKind.Fire);
                        AbilityKit.Later(this, AftermathDelay, () =>
                        {
                            AbilityKit.Blast(at, r2, MeteorDamage * progress.AttackMultiplier * potency * 0.7f, NetworkObjectId, "Aftermath", h => h.ServerScorch(4f, NetworkObjectId));
                            MeteorImpactRpc(at, false, r2);
                        });
                    }
                }

                if (ClericKit.InConsecration(at))
                {
                    Health first = null;
                    foreach (var ally in CombatQuery.Circle(at, MeteorRadius + 1f, Team.Players))
                    {
                        ally.HealedBy(NetworkObjectId).ServerHeal(ally.Max.Value * 0.15f);
                        if (first == null) first = ally;
                    }
                    if (first != null) Combos.Popup(first, ComboKind.Hallowed, progress);
                }
            }
        }

        public const float OrreryKindle = 0.45f, OrreryRecover = 0.28f, OrreryShare = 1.1f, OrreryBurstShare = 0.45f, OrreryBurst = 1.5f;
        public const float OrreryCone = 34f, OrreryRange = 24f, OrrerySpeed = 24f, OrreryFan = 9f, OrrerySpread = 2.5f;

        private float kindleStart = -1f, lastServerOrrery = -10f;

        public int Kindled => kindleStart < 0f ? 0 : Mathf.Min(Heirlooms.OrreryEmbers, (int)((Time.time - kindleStart) / (OrreryKindle * progress.AttackTimeMultiplier)));

        private void DouseOrrery()
        {
            if (kindleStart < 0f) return;
            kindleStart = -1f;
            player.ViewModelCharges(0f);
        }

        private bool OrreryTick(float rate)
        {
            if (UI.Binds.PrimaryHeld && (kindleStart >= 0f || Time.time >= nextCast))
            {
                if (kindleStart < 0f) kindleStart = Time.time;
                player.ViewModelCharges(Kindled / (float)Heirlooms.OrreryEmbers);
                return true;
            }
            if (kindleStart < 0f) return false;
            int embers = Kindled;
            DouseOrrery();
            if (embers <= 0) return true;
            nextCast = Time.time + OrreryRecover * rate;
            player.ViewModelCast(false);
            OrreryRpc(player.AimOrigin + player.AimForward * 0.6f, player.AimForward, embers);
            return true;
        }

        [Rpc(SendTo.Server)]
        private void OrreryRpc(Vector3 origin, Vector3 direction, int embers) => ServerOrrery(origin, direction, embers);

        public void ServerOrrery(Vector3 origin, Vector3 direction, int embers)
        {
            if (!life.CanAct || !progress.HeirloomDrawn || Time.time - lastServerOrrery < OrreryKindle * 0.5f) return;
            lastServerOrrery = Time.time;
            if (Vector3.Distance(origin, transform.position + Vector3.up * 1.6f) > 2.5f) origin = transform.position + Vector3.up * 1.6f;
            embers = Mathf.Clamp(embers, 1, Heirlooms.OrreryEmbers);

            float att = progress.AttackMultiplier, range = OrreryRange * RangeMul;
            ulong me = NetworkObjectId;
            var casterPos = transform.position;
            var targets = Heirlooms.ConeTargets(origin, direction, range, OrreryCone, embers);
            var dirs = new Vector3[Heirlooms.OrreryEmbers];
            for (int i = 0; i < embers; i++)
            {
                float side = i - (embers - 1) * 0.5f;
                var dir = targets.Count > 0
                    ? Quaternion.AngleAxis(i >= targets.Count ? side * OrrerySpread : 0f, Vector3.up) * (targets[i % targets.Count].Center - origin).normalized
                    : Quaternion.AngleAxis(side * OrreryFan, Vector3.up) * direction;
                dirs[i] = dir;
                Arrows.ServerFire(origin, dir, 0f, Team.Enemies, me, OrrerySpeed,
                    h => h.Tag("Orrery ember").ServerDamage(FireboltDamage * OrreryShare * att, casterPos, me), false, range, 0f, end =>
                    {
                        if (this == null) return;
                        AbilityKit.Blast(end, OrreryBurst, FireboltDamage * OrreryBurstShare * att, me, "Ember burst");
                        progress.AbilityBurstRpc(end, OrreryBurst, PlayerProgress.FxKind.Fire);
                    });
            }
            OrreryFxRpc(origin, dirs[0], dirs[1], dirs[2], embers);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void OrreryFxRpc(Vector3 origin, Vector3 first, Vector3 second, Vector3 third, int embers)
        {
            float range = OrreryRange * RangeMul;
            for (int i = 0; i < embers; i++) Arrows.SpawnVisual(origin, i == 0 ? first : i == 1 ? second : third, ProjectileKind.Ember, OrrerySpeed, range);
            AbilityFx.Muzzle(player.FxHand, first, Heirlooms.Glow(ClassId.Mage), player.FxHandScale + 0.15f * embers);
            Sfx.Play(Sound.Fire, origin, 0.45f + 0.12f * embers, 1.3f);
            if (!IsOwner) player.Rig?.Play(RigAction.Thrust, 0.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BoltFxRpc(Vector3 origin, Vector3 direction, bool frost)
        {
            Arrows.SpawnVisual(origin, direction, frost ? ProjectileKind.Frostbolt : ProjectileKind.Firebolt, frost ? FrostboltSpeed : FireboltSpeed, (frost ? FrostboltRange : FireboltRange) * RangeMul);
            AbilityFx.Muzzle(player.FxHand, direction, frost ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.5f, 0.15f), player.FxHandScale + (frost ? 0.3f : 0f));
            Sfx.Play(frost ? Sound.Frost : Sound.Fire, origin, 0.55f);
            if (!IsOwner) player.Rig?.Play(RigAction.Thrust, 0.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ImpactFxRpc(Vector3 at, bool frost, bool shatter)
        {
            if (shatter) Sfx.Play(Sound.Shatter, at, 1f);
            else Sfx.Play(frost ? Sound.Frost : Sound.Hit, at, 0.6f, frost ? 1.4f : 1.1f);
            var fire = new Color(1f, 0.5f, 0.15f);
            var ice = new Color(0.55f, 0.85f, 1f);
            Vfx.Embers(at, frost ? 6 : 8, frost ? ice : fire, 4f, 0.05f, 0.5f);
            if (!frost) Vfx.Fireball(at, shatter ? 1.4f : 0.8f, fire);
            if (shatter) Vfx.Embers(at, 14, ice, 7f, 0.08f, 0.8f);

            if (shatter) ClassFx.ShatterBurst(at);
            else if (frost) ClassFx.Snowflake(at, 0.9f);
            if (frost) Vfx.IceSpikes(Vfx.Floor(at), shatter ? 1.4f : 0.7f, shatter ? 12 : 6);
            else FxSprite.Scorch(at, shatter ? 0.8f : 0.45f);
            if (IsOwner) player.ConfirmHit(shatter ? 1.5f : 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MeteorWarnRpc(Vector3 at, bool twin)
        {
            Telegraph.Show(at, MeteorRadius, MeteorDelay, null, Telegraph.Friendly, keep: true);
            player.Act(RigAction.Summon, 0.7f);
            Sfx.Play(Sound.Fire, at + Vector3.up * 8f, 0.9f, 0.5f);
            int seed = (int)(at.x * 13f + at.z * 7f + Time.time * 100f);
            MeteorFall.Spawn(at, MeteorDelay, seed);
            if (twin) MeteorFall.Spawn(at, MeteorDelay, seed + 1, 0.7f);

            if (IsOwner) Vfx.AbilityFlash(player.AimOrigin + player.AimForward * 0.6f, new Color(1f, 0.5f, 0.15f), 4f, 4f, 0.5f);

            ClassFx.MeteorRing(at, MeteorRadius, MeteorDelay);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MeteorImpactRpc(Vector3 at, bool shattered, float radius)
        {
            Sfx.Play(Sound.Slam, at, 1f, 0.8f);
            if (shattered) Sfx.Play(Sound.Shatter, at + Vector3.up, 1f);
            var local = NetworkPlayer.Local;
            if (local != null)
            {
                float d = Vector3.Distance(local.transform.position, at);
                if (d < 20f) local.AddShake(Mathf.Lerp(0.6f, 0.1f, d / 20f));
            }
            MeteorImpact.Spawn(at, radius, shattered);
            ClassFx.Cracks(at, radius * 0.9f, 8, shattered ? ClassFx.Ice : ClassFx.Fire, 4f);
            ClassFx.Rubble(Vfx.Floor(at), 8, 4f);
            if (shattered) ClassFx.ShatterBurst(at + Vector3.up);
        }
    }
}
