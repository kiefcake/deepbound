using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Classes;
using Deepbound.Combat;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Player
{
    public partial class GaolerKit
    {
        public const float ShackleCooldown = 14f, ShackleMana = 25f, ShackleRange = 16f, ShackleLink = 8f, ShackleSeconds = 6f, ShackleShare = 0.5f;
        public const float ShackleSnap = 8f, ShackleSnapLong = 12f, SnapStun = 2.5f, SnapStunLong = 4f, SnapBurst = 40f, SnapRadius = 3f;
        public const float GallowsCooldown = 22f, GallowsMana = 30f, GallowsRange = 14f, GallowsRadius = 5f, GallowsRadiusWide = 7f, GallowsSeconds = 8f, GallowsSecondsLong = 14f;
        public const float GibbetDamage = 8f, DropDamage = 60f, YardHeal = 0.03f, VeilTaken = 0.8f, TurnkeyBonus = 1.2f;
        public const float OublietteRadius = 6f, OublietteDamage = 90f, OublietteStun = 3f, OublietteBossStun = 1f, OublietteDelay = 0.8f;

        private sealed class Shackle
        {
            public Health A, B;
            public float Until, Share;
        }

        private readonly List<Shackle> shackles = new List<Shackle>();
        private bool sharing;

        private Health PartnerFor(Health a) => AbilityKit.Nearest(a.transform.position, ShackleLink * progress.RangeMultiplier, new[] { a });

        private void ShareDamage(Health target, float dealt, ulong from)
        {
            if (sharing || dealt <= 0f || shackles.Count == 0) return;
            foreach (var s in shackles)
            {
                var other = s.A == target ? s.B : s.B == target ? s.A : null;
                if (other == null || !other.IsAlive || Time.time > s.Until) continue;
                sharing = true;
                other.Tag("Shackle").ServerDamage(dealt * s.Share, target.Center, from);
                sharing = false;
            }
        }

        [Rpc(SendTo.Server)]
        private void ShackleRpc(ulong targetId)
        {
            if (!life.CanAct || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetId, out var obj) || !obj.TryGetComponent<Health>(out var a) || !a.IsAlive) return;
            ServerShackle(a);
        }

        public bool ServerShackle(Health a)
        {
            if (a == null || !a.IsAlive || Vector3.Distance(a.transform.position, transform.position) > ShackleRange * progress.RangeMultiplier + 2f) return false;
            var b = PartnerFor(a);
            if (b == null) return false;
            float pot = progress.Potency(AbilitySlot.Q);
            float seconds = ShackleSeconds + (progress.B(AbilitySlot.Q, 2) ? 3f : 0f);
            var s = new Shackle { A = a, B = b, Until = Time.time + seconds, Share = progress.B(AbilitySlot.Q, 1) ? 1f : ShackleShare };
            shackles.Add(s);
            MarkChained(a, seconds);
            MarkChained(b, seconds);
            ulong me = NetworkObjectId;
            if (progress.A(AbilitySlot.Q, 1)) PullTogether(s);
            if (progress.A(AbilitySlot.Q, 2))
                foreach (var h in new[] { a, b }) AbilityKit.Bleed(this, h, 6f * progress.AttackMultiplier * pot, 4f, me, "Barbed Links");
            if (progress.B(AbilitySlot.Q, 3)) { AbilityKit.Stun(a, 1f); AbilityKit.Stun(b, 1f); }
            ShackleFxRpc(a.NetworkObjectId, b.NetworkObjectId, seconds);
            StartCoroutine(ShackleRoutine(s, pot));
            return true;
        }

        private static void PullTogether(Shackle s)
        {
            var mid = (s.A.transform.position + s.B.transform.position) * 0.5f;
            Reel(s.A, mid + Flat(s.A.transform.position - mid) * 0.8f);
            Reel(s.B, mid + Flat(s.B.transform.position - mid) * 0.8f);
        }

        private IEnumerator ShackleRoutine(Shackle s, float pot)
        {
            float snap = progress.B(AbilitySlot.Q, 2) ? ShackleSnapLong : ShackleSnap;
            float nextTighten = Time.time + 1.5f;
            bool broken = false;
            while (Time.time < s.Until)
            {
                if (s.A == null || s.B == null || !s.A.IsAlive || !s.B.IsAlive) { broken = true; break; }
                if (Vector3.Distance(Flat3(s.A.transform.position), Flat3(s.B.transform.position)) > snap)
                {
                    Snap(s, pot);
                    break;
                }
                if (progress.A(AbilitySlot.Q, 3) && Time.time >= nextTighten)
                {
                    nextTighten = Time.time + 1.5f;
                    PullTogether(s);
                    foreach (var h in new[] { s.A, s.B }) h.Tag("Tighten").ServerDamage(8f * progress.AttackMultiplier * pot, transform.position, NetworkObjectId);
                }
                yield return new WaitForSeconds(0.2f);
            }
            shackles.Remove(s);
            if (broken && progress.B(AbilitySlot.Q, 4))
            {
                AddManaRpc(20f);
                ResetHookRpc();
            }
        }

        private static Vector3 Flat3(Vector3 v) { v.y = 0f; return v; }

        private void Snap(Shackle s, float pot)
        {
            bool trap = progress.A(AbilitySlot.Q, 4);
            float stun = trap ? SnapStunLong : SnapStun;
            var at = (s.A.transform.position + s.B.transform.position) * 0.5f;
            foreach (var h in new[] { s.A, s.B })
            {
                AbilityKit.Stun(h, stun);
                if (trap) AbilityKit.Blast(h.transform.position, SnapRadius, SnapBurst * progress.AttackMultiplier * pot, NetworkObjectId, "Snap Trap");
            }
            SnapFxRpc(s.A.Center, s.B.Center, at);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShackleFxRpc(ulong aId, ulong bId, float seconds)
        {
            var spawned = NetworkManager.SpawnManager.SpawnedObjects;
            if (!spawned.TryGetValue(aId, out var a) || !spawned.TryGetValue(bId, out var b)) return;
            ChainLink.Spawn(a.transform.position + Vector3.up, b.transform.position + Vector3.up, seconds * 0.9f, a.transform, b.transform);
            Sfx.Play(Sound.Chain, a.transform.position, 0.9f, 0.9f);
            Sfx.Play(Sound.Chain, b.transform.position, 0.9f, 1.1f);
            AbilityFx.Burst(a.transform.position, 1f, GaolerFx.Iron, 0.5f);
            AbilityFx.Burst(b.transform.position, 1f, GaolerFx.Iron, 0.5f);
            player.Act(RigAction.Lash, 0.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SnapFxRpc(Vector3 a, Vector3 b, Vector3 at)
        {
            Sfx.Play(Sound.Shatter, at, 1f, 0.9f);
            Sfx.Play(Sound.Slam, at, 0.7f, 1.2f);
            AbilityFx.Burst(a, 1.5f, GaolerFx.Spark, 0.8f);
            AbilityFx.Burst(b, 1.5f, GaolerFx.Spark, 0.8f);
            if (IsOwner) player.ConfirmHit(1f);
        }

        [Rpc(SendTo.Server)]
        private void GallowsRpc(Vector3 at)
        {
            if (!life.CanAct) return;
            if (Vector3.Distance(at, transform.position) > GallowsRange * progress.RangeMultiplier + 2f) at = transform.position + transform.forward * 4f;
            ServerGallows(at);
        }

        public void ServerGallows(Vector3 at)
        {
            float pot = progress.Potency(AbilitySlot.E);
            float radius = progress.A(AbilitySlot.E, 1) ? GallowsRadiusWide : GallowsRadius;
            float seconds = progress.B(AbilitySlot.E, 3) ? GallowsSecondsLong : GallowsSeconds;
            var caught = new List<Health>();
            foreach (var h in CombatQuery.Circle(at, radius, Team.Enemies))
            {
                if (h == null || !h.IsAlive) continue;
                caught.Add(h);
                MarkChained(h, seconds);
                if (progress.A(AbilitySlot.E, 2)) AbilityKit.Stun(h, 1.5f);
                if (progress.A(AbilitySlot.E, 3)) Reel(h, at + Flat(h.transform.position - at) * 1.6f);
            }
            if (progress.B(AbilitySlot.E, 2)) AbilityKit.ServerDamageZone(at, radius, seconds, VeilTaken, null, "Iron Veil");
            var ids = new ulong[Mathf.Min(caught.Count, 8)];
            for (int i = 0; i < ids.Length; i++) ids[i] = caught[i].NetworkObjectId;
            progress.AbilityCircleRpc(at, radius, seconds, PlayerProgress.FxKind.Steel);
            GallowsFxRpc(at, radius, seconds, ids);
            StartCoroutine(GallowsRoutine(at, radius, seconds, pot, caught));
        }

        private IEnumerator GallowsRoutine(Vector3 at, float radius, float seconds, float pot, List<Health> caught)
        {
            float end = Time.time + seconds;
            float nextPulse = Time.time + 1f;
            ulong me = NetworkObjectId;
            while (Time.time < end)
            {
                yield return new WaitForSeconds(0.2f);
                foreach (var h in caught)
                {
                    if (h == null || !h.IsAlive) continue;
                    var off = Flat3(h.transform.position - at);
                    if (off.magnitude > radius + 0.3f) Reel(h, at + off.normalized * (radius - 0.6f));
                }
                if (Time.time < nextPulse) continue;
                nextPulse = Time.time + 1f;
                if (progress.B(AbilitySlot.E, 1))
                    AbilityKit.Blast(at, radius, GibbetDamage * progress.AttackMultiplier * pot, me, "Gibbet");
                if (progress.B(AbilitySlot.E, 4))
                    foreach (var ally in CombatQuery.Circle(at, radius, Team.Players)) ally.HealedBy(me).ServerHeal(ally.Max.Value * YardHeal);
            }
            if (progress.A(AbilitySlot.E, 4))
            {
                AbilityKit.Blast(at, radius, DropDamage * progress.AttackMultiplier * pot, me, "Hangman's Drop", h => AbilityKit.Stun(h, 1f));
                progress.AbilityBurstRpc(at, radius, PlayerProgress.FxKind.Steel);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GallowsFxRpc(Vector3 at, float radius, float seconds, ulong[] ids)
        {
            var top = GaolerFx.Post(at, seconds);
            Sfx.Play(Sound.Slam, at, 0.9f, 0.8f);
            Sfx.Play(Sound.Chain, at, 0.9f, 0.7f);
            AbilityFx.Burst(at, radius, GaolerFx.Iron, 0.9f);
            foreach (var id in ids)
                if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var obj))
                    ChainLink.Spawn(top, obj.transform.position + Vector3.up, seconds * 0.9f, null, obj.transform);
            if (IsOwner) player.AddShake(0.15f);
        }

        public void ServerOubliette(Vector3 at)
        {
            progress.AbilityCircleRpc(at, OublietteRadius, OublietteDelay, PlayerProgress.FxKind.Shadow);
            OublietteFxRpc(at, false);
            AbilityKit.Later(this, OublietteDelay, () =>
            {
                float dmg = OublietteDamage * progress.AttackMultiplier;
                foreach (var h in CombatQuery.Circle(at, OublietteRadius, Team.Enemies))
                {
                    if (h == null || !h.IsAlive) continue;
                    h.Tag("The Oubliette").ServerDamage(dmg, at, NetworkObjectId);
                    AbilityKit.Stun(h, AbilityKit.IsBoss(h) ? OublietteBossStun : OublietteStun);
                    MarkChained(h, 6f);
                }
                OublietteFxRpc(at, true);
            });
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void OublietteFxRpc(Vector3 at, bool landed)
        {
            if (!landed)
            {
                Sfx.Play(Sound.Toll, at, 0.9f, 0.6f);
                Vfx.Smoke(at, 6, OublietteRadius * 0.5f, 1.2f);
                return;
            }
            GaolerFx.Pit(at, OublietteRadius, OublietteStun);
            PitDrop.Open(at, OublietteRadius, OublietteStun, OublietteBossStun);
            Sfx.Play(Sound.Slam, at, 1f, 0.6f);
            Sfx.Play(Sound.Shatter, at, 0.8f, 0.7f);
            AbilityFx.Burst(at, OublietteRadius, GaolerFx.Spark, 1.2f);
            Vfx.Smoke(at, 10, OublietteRadius * 0.7f, 2f);
            if (IsOwner) { player.ConfirmHit(2f); player.AddShake(0.4f); }
        }
    }
}
