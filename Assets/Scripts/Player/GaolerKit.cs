using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Classes;
using Deepbound.Combat;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Player
{
    [RequireComponent(typeof(Health))]
    public partial class GaolerKit : NetworkBehaviour, IClassKit
    {
        public const float LashWindup = 0.2f, LashRecovery = 0.46f, LashReach = 7f, LashArc = 55f, LashDamage = 16f;
        public const float LashTip = 1f, LashTipShare = 1.7f, LashTipSharePath = 2.3f, LashWeight = 0.8f;
        public const int CoilEvery = 3;
        public const float CoilRadius = 4.5f, CoilShare = 0.8f, CoilPull = 0.7f, CoilStun = 0.8f;
        public const float GrapnelWindup = 0.24f, GrapnelRecovery = 0.5f, GrapnelReach = 9f, GrapnelWidth = 0.8f, GrapnelDamage = 15f, GrapnelPull = 0.7f;
        public const float HookCooldown = 6f, HookMana = 20f, HookRange = 14f, HookDamage = 10f, HookStun = 0.8f, HookDistance = 3f;
        public const float ChainedSeconds = 5f, ManaMax = 100f, ManaRegen = 7f, ManaPerHit = 4f;

        public ClassId Class => ClassId.Gaoler;
        public string ResourceName => "Mana";
        public string ResourceHint => "Mana fuels the Hook, Shackle and Gallows";
        public bool ResourceHintTeaches => true;
        public Color ResourceColor => Flasks.ManaColor;
        public float Resource => Mana;
        public float ResourceMax => ManaMax;
        public float AttackRange => LashReach * (progress != null ? progress.RangeMultiplier : 1f);
        public float Mana { get; private set; } = ManaMax;

        private Health health;
        private PlayerLife life;
        private FirstPersonMotor motor;
        private NetworkPlayer player;
        private PlayerProgress progress;

        private float lashBusyUntil, lashStrikeAt, hookReadyAt, shackleReadyAt, gallowsReadyAt, lastServerLash = -10f, side = 1f;
        private bool lashPending;
        private int lashes;

        private static readonly Dictionary<Health, float> chained = new Dictionary<Health, float>();
        private static readonly List<Health> stale = new List<Health>();

        private bool Active => progress.ClassId.Value == ClassId.Gaoler;

        private void Awake()
        {
            health = GetComponent<Health>();
            life = GetComponent<PlayerLife>();
            motor = GetComponent<FirstPersonMotor>();
            player = GetComponent<NetworkPlayer>();
            progress = GetComponent<PlayerProgress>();
        }

        public static void MarkChained(Health h, float seconds)
        {
            if (h == null) return;
            if (chained.Count > 64) Prune();
            chained[h] = Mathf.Max(chained.TryGetValue(h, out var until) ? until : 0f, Time.time + seconds);
        }

        public static bool IsChained(Health h) => h != null && chained.TryGetValue(h, out var until) && Time.time < until;

        public static int ChainedNear(Vector3 at, float radius)
        {
            int n = 0;
            foreach (var kv in chained)
                if (kv.Key != null && Time.time < kv.Value && kv.Key.IsAlive && (kv.Key.transform.position - at).sqrMagnitude <= radius * radius) n++;
            return n;
        }

        private static void Prune()
        {
            stale.Clear();
            foreach (var kv in chained) if (kv.Key == null || Time.time >= kv.Value) stale.Add(kv.Key);
            foreach (var h in stale) chained.Remove(h);
        }

        public void RestoreResource(float fraction) => Mana = Mathf.Min(ManaMax, Mana + ManaMax * fraction);

        public void ShaveCooldowns(float seconds) { shackleReadyAt -= seconds; gallowsReadyAt -= seconds; }

        public void FillAbilities(List<AbilityView> into)
        {
            into.Add(new AbilityView { Key = "LMB", Name = progress.HeirloomDrawn ? "Grapnel" : "Chain Lash" });
            into.Add(new AbilityView { Key = "RMB", Name = "Hook", Remaining = hookReadyAt - Time.time, Cooldown = HookCooldown, Unaffordable = Mana < HookMana });
            into.Add(new AbilityView { Key = "Q", Name = "Shackle", Remaining = shackleReadyAt - Time.time, Cooldown = ShackleCooldown * progress.CooldownFor(AbilitySlot.Q), Unaffordable = Mana < ShackleMana });
            into.Add(new AbilityView { Key = "E", Name = "Gallows", Remaining = gallowsReadyAt - Time.time, Cooldown = GallowsCooldown * progress.CooldownFor(AbilitySlot.E), Unaffordable = Mana < GallowsMana });
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) Health.ServerAnyDamaged += ShareDamage;
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) Health.ServerAnyDamaged -= ShareDamage;
        }

        private void Update()
        {
            if (!IsOwner || !Active) return;
            Mana = Mathf.Min(ManaMax, Mana + ManaRegen * Time.deltaTime);
            motor.SpeedMultiplier = progress.SpeedMultiplier;
            motor.CanSprint = true;
            bool canAct = life.CanAct && motor.ActionsReady;
            bool grapnel = progress.HeirloomDrawn;

            if (canAct && UI.Binds.PrimaryHeld && Time.time >= lashBusyUntil && !lashPending)
            {
                side = -side;
                float windup = grapnel ? GrapnelWindup : LashWindup;
                float rest = (grapnel ? GrapnelRecovery : LashRecovery) * progress.AttackTimeMultiplier;
                lashPending = true;
                lashStrikeAt = Time.time + windup;
                lashBusyUntil = lashStrikeAt + rest;
                player.ViewModelSwing(windup, rest, side);
                player.MeleeSwing(windup, side, LashWeight);
                Sfx.Play(Sound.Swing, transform.position, 0.5f, 0.9f);
            }
            if (lashPending && Time.time >= lashStrikeAt)
            {
                lashPending = false;
                LashRpc(player.AimOrigin, player.AimForward, side);
            }

            if (canAct && UI.Binds.SecondaryDown && Time.time >= hookReadyAt && Mana >= HookMana)
            {
                var target = AbilityKit.Aimed(player.AimOrigin, player.AimForward, HookRange * progress.RangeMultiplier);
                if (target == null) NoTarget("No enemy in reach of the hook");
                else
                {
                    Mana -= HookMana;
                    hookReadyAt = Time.time + HookCooldown;
                    player.Gesture(RigAction.Hurl, 0.4f);
                    HookRpc(target.NetworkObjectId);
                }
            }

            if (canAct && UI.Binds.Down(UI.Bind.AbilityQ) && Time.time >= shackleReadyAt && Mana >= ShackleMana)
            {
                var target = AbilityKit.Aimed(player.AimOrigin, player.AimForward, ShackleRange * progress.RangeMultiplier);
                if (target == null) NoTarget("No enemy in reach of the chain");
                else if (PartnerFor(target) == null) NoTarget("Nothing near it to chain it to");
                else
                {
                    Mana -= ShackleMana;
                    shackleReadyAt = Time.time + ShackleCooldown * progress.CooldownFor(AbilitySlot.Q);
                    player.Gesture(RigAction.Lash, 0.45f);
                    ShackleRpc(target.NetworkObjectId);
                }
            }

            if (canAct && UI.Binds.Down(UI.Bind.AbilityE) && Time.time >= gallowsReadyAt && Mana >= GallowsMana)
            {
                if (!player.TryAimFloor(GallowsRange * progress.RangeMultiplier, out var spot)) NoTarget("No ground to plant the gallows");
                else
                {
                    Mana -= GallowsMana;
                    gallowsReadyAt = Time.time + GallowsCooldown * progress.CooldownFor(AbilitySlot.E);
                    player.Gesture(RigAction.Plant, 0.6f);
                    GallowsRpc(spot);
                }
            }
        }

        private static void NoTarget(string text) => UI.GameHud.Feed(text, new Color(0.8f, 0.75f, 0.7f));

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.001f ? v.normalized : Vector3.forward; }

        private static void Reel(Health h, Vector3 to)
        {
            if (h == null || !h.IsAlive) return;
            if (!(h.TryGetComponent<Enemies.EnemyBrain>(out var brain) && brain.ServerYank(to))) AbilityKit.PullTo(h, to, 0.8f);
        }

        [Rpc(SendTo.Owner)]
        private void AddManaRpc(float amount) => Mana = Mathf.Min(ManaMax, Mana + amount);

        [Rpc(SendTo.Owner)]
        private void ResetHookRpc() => hookReadyAt = 0f;

        [Rpc(SendTo.Server)]
        private void LashRpc(Vector3 origin, Vector3 forward, float lashSide) => ServerLash(origin, forward, lashSide);

        public void ServerLash(Vector3 origin, Vector3 forward, float lashSide)
        {
            bool grapnel = progress.HeirloomDrawn;
            if (!life.CanAct || Time.time - lastServerLash < (grapnel ? GrapnelWindup + GrapnelRecovery : LashWindup + LashRecovery) * 0.6f) return;
            lastServerLash = Time.time;
            var eye = transform.position + Vector3.up * 1.5f;
            if (Vector3.Distance(origin, eye) > 2f) origin = eye;
            var flat = Flat(forward);
            float reach = (grapnel ? GrapnelReach : LashReach) * progress.RangeMultiplier;
            float dmg = (grapnel ? GrapnelDamage : LashDamage) * progress.AttackMultiplier;
            ulong me = NetworkObjectId;
            float total = 0f;
            bool tipHit = false, coil = false;

            if (grapnel)
            {
                foreach (var h in AbilityKit.Lane(transform.position, flat, reach, GrapnelWidth))
                {
                    total += h.Tag("Bailiff's Grapnel").ServerDamage(dmg * Combos.TryShatter(h, progress), transform.position, me);
                    if (!AbilityKit.IsBoss(h)) AbilityKit.PullTo(h, transform.position + flat * 1.5f, GrapnelPull);
                    MarkChained(h, 2f);
                    tipHit = true;
                }
            }
            else
            {
                lashes++;
                coil = progress.OnPath(1) && lashes % CoilEvery == 0;
                if (coil)
                {
                    foreach (var h in CombatQuery.Circle(transform.position, CoilRadius, Team.Enemies))
                    {
                        total += h.Tag("Chain Coil").ServerDamage(dmg * CoilShare * Combos.TryShatter(h, progress), transform.position, me);
                        AbilityKit.PullTo(h, transform.position, CoilPull);
                        if (progress.Mastered(1)) AbilityKit.Stun(h, CoilStun);
                    }
                }
                else
                {
                    float tipShare = progress.OnPath(2) ? LashTipSharePath : LashTipShare;
                    foreach (var h in CombatQuery.Arc(origin, forward, reach, LashArc, Team.Enemies))
                    {
                        var to = h.Center - origin;
                        bool tip = Vector3.Dot(new Vector3(to.x, 0f, to.z), flat) >= reach - LashTip;
                        total += h.Tag(tip ? "Chain Lash tip" : "Chain Lash").ServerDamage(dmg * (tip ? tipShare : 1f) * Combos.TryShatter(h, progress), transform.position, me);
                        if (!tip) continue;
                        tipHit = true;
                        if (progress.OnPath(2)) MarkChained(h, 3f);
                    }
                }
            }
            if (total > 0f) AddManaRpc(ManaPerHit * (tipHit && progress.Mastered(2) ? 2.5f : 1f));
            LashFxRpc(origin, forward, reach, lashSide, tipHit, coil, grapnel);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LashFxRpc(Vector3 origin, Vector3 forward, float reach, float lashSide, bool tipHit, bool coil, bool grapnel)
        {
            if (coil)
            {
                AbilityFx.Burst(transform.position, CoilRadius, GaolerFx.Iron, 0.8f);
                Sfx.Play(Sound.Chain, transform.position, 0.8f, 0.8f);
                if (!IsOwner) player.Rig?.Play(RigAction.Swing, 0.35f);
                return;
            }
            var start = IsOwner ? player.FxHand : origin + Vector3.down * 0.3f;
            var flat = Flat(forward);
            var right = Vector3.Cross(Vector3.up, flat).normalized;
            var end = origin + forward * reach;
            var bow = grapnel ? Vector3.zero : right * lashSide * reach * 0.16f + Vector3.up * 0.2f;
            var last = start;
            const int segments = 8;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                var point = Vector3.Lerp(start, end, t) + bow * Mathf.Sin(t * Mathf.PI);
                AbilityFx.Streak(last, point, Color.Lerp(GaolerFx.Iron * 0.7f, GaolerFx.Spark, t), 0.55f - 0.25f * t, 0.22f);
                last = point;
            }
            AbilityFx.Burst(end, tipHit ? 0.7f : 0.4f, GaolerFx.Spark, tipHit ? 0.8f : 0.4f);
            Sfx.Play(Sound.Chain, end, tipHit ? 0.7f : 0.45f, grapnel ? 0.8f : 1.2f);
            if (IsOwner && tipHit) player.ConfirmMelee(0.7f);
            if (!IsOwner) player.Rig?.Play(grapnel ? RigAction.Thrust : RigAction.Lash, 0.35f);
        }

        [Rpc(SendTo.Server)]
        private void HookRpc(ulong targetId)
        {
            if (!life.CanAct || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetId, out var obj) || !obj.TryGetComponent<Health>(out var target) || !target.IsAlive) return;
            ServerHook(target);
        }

        public bool ServerHook(Health target)
        {
            if (Vector3.Distance(target.transform.position, transform.position) > HookRange * progress.RangeMultiplier + 2f) return false;
            var from = transform.position;
            var toMe = Flat(target.transform.position - from);
            var spot = from + toMe * HookDistance;
            float haulFor = Enemies.EnemyBrain.HaulSeconds(Vector3.Distance(target.transform.position, spot));
            bool dragged = target.TryGetComponent<Enemies.EnemyBrain>(out var brain) && brain.ServerYank(spot, ChainLink.ReachSeconds);
            target.Tag("Hook").ServerDamage(HookDamage * progress.AttackMultiplier, from, NetworkObjectId);
            AbilityKit.Stun(target, HookStun + (dragged ? haulFor + ChainLink.ReachSeconds : 0f));
            MarkChained(target, ChainedSeconds);
            HookFxRpc(from + Vector3.up * 1.3f, target.Center, target.NetworkObjectId, dragged ? haulFor : 0.2f);
            if (!dragged) DragMeRpc(target.transform.position - toMe * 2.2f);
            return true;
        }

        [Rpc(SendTo.Owner)]
        private void DragMeRpc(Vector3 to)
        {
            var flat = to - transform.position;
            flat.y = 0f;
            motor.AddImpulse(flat.normalized * Mathf.Sqrt(2f * 40f * Mathf.Max(1f, flat.magnitude)) + Vector3.up * 3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HookFxRpc(Vector3 from, Vector3 to, ulong targetId, float haulFor)
        {
            Sfx.Play(Sound.Chain, from, 0.9f, 1.1f);
            Sfx.Play(Sound.Hit, to, 0.8f, 0.9f);
            Transform toT = NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetId, out var obj) ? obj.transform : null;
            ChainLink.Spawn(from, to, ChainLink.ReachSeconds + haulFor + 0.1f, transform, toT);
            ClassFx.FlagHook(from, to);
            Vfx.HitImpact(to, from, 0.8f, GaolerFx.Spark, Mat.Steel);
            player.Act(RigAction.Hurl, 0.4f);
            AbilityKit.Later(this, 0.4f, () => player.Act(RigAction.Reel, Mathf.Max(0.4f, haulFor)));
        }
    }
}
