using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Classes;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Progression
{
    public partial class PlayerProgress
    {
        private const float AltBodyEye = 1.6f, AltOriginSlack = 2.5f;

        private NetworkPlayer weaponPlayer;
        private float altNextAt, altStrikeAt, lastServerAlt = -10f, altSide = 1f;
        private bool altPending;

        private void AltWeaponTick()
        {
            if (!AltWeaponDrawn)
            {
                altPending = false;
                return;
            }
            var def = Weapons.Get(EquippedId);
            if (def == null || (weaponPlayer == null && !TryGetComponent(out weaponPlayer))) return;
            float rate = AttackTimeMultiplier;
            if (!altPending && !Drawing && UI.Binds.RawPrimaryHeld && Time.time >= altNextAt)
            {
                altNextAt = Time.time + def.Interval * rate;
                altStrikeAt = Time.time + def.Windup * rate;
                altPending = true;
                altSide = -altSide;
                if (def.Melee)
                {
                    weaponPlayer.ViewModelSwing(def.Windup * rate, (def.Interval - def.Windup) * rate, altSide);
                    weaponPlayer.MeleeSwing(def.Windup * rate, altSide, def.Shape == WeaponShape.Slam ? 1.4f : 0.8f);
                }
                else weaponPlayer.ViewModelCast(false);
            }
            if (!altPending || Time.time < altStrikeAt) return;
            altPending = false;
            AltFireRpc(weaponPlayer.AimOrigin, weaponPlayer.AimForward);
        }

        [Rpc(SendTo.Server)]
        private void AltFireRpc(Vector3 origin, Vector3 aim) => ServerAltFire(origin, aim);

        public bool ServerAltFire(Vector3 origin, Vector3 aim)
        {
            var def = Weapons.Get(EquippedId);
            if (!IsServer || def == null || !AltWeaponDrawn || Time.time < serverDrawUntil || Time.time - lastServerAlt < def.Interval * 0.5f) return false;
            if (!TryGetComponent<PlayerLife>(out var life) || !life.CanAct) return false;
            lastServerAlt = Time.time;
            aim = aim.sqrMagnitude > 0.01f ? aim.normalized : transform.forward;
            var eye = transform.position + Vector3.up * AltBodyEye;
            if (Vector3.Distance(origin, eye) > AltOriginSlack) origin = eye;
            var flat = new Vector3(aim.x, 0f, aim.z);
            flat = flat.sqrMagnitude > 0.01f ? flat.normalized : transform.forward;

            float dmg = def.Damage * AttackMultiplier;
            float reach = ReachMultiplier;
            ulong me = NetworkObjectId;
            var from = transform.position;
            var ends = new List<Vector3>();
            int hits = 0;

            switch (def.Shape)
            {
                case WeaponShape.Wrap:
                    ends.Add(from);
                    foreach (var h in CombatQuery.Circle(from, def.Radius * reach, Team.Enemies)) hits += Strike(h, def, dmg, from, me);
                    break;
                case WeaponShape.Cleave:
                    ends.Add(from + flat * def.Range * reach);
                    var arc = CombatQuery.Arc(from, flat, def.Range * reach, def.Spread, Team.Enemies);
                    arc.Sort((a, b) => Vector3.Angle(flat, a.Center - from).CompareTo(Vector3.Angle(flat, b.Center - from)));
                    for (int i = 0; i < arc.Count && i < def.Count; i++) hits += Strike(arc[i], def, dmg, from, me);
                    break;
                case WeaponShape.Slam:
                    var slam = Vfx.Floor(from + flat * LandAt(from + Vector3.up, flat, def.Range * reach));
                    ends.Add(slam);
                    foreach (var h in CombatQuery.Circle(slam, def.Radius, Team.Enemies)) hits += Strike(h, def, dmg, from, me);
                    break;
                case WeaponShape.Thrust:
                    var tail = from + Vector3.up * 1f;
                    var tip = tail + flat * def.Range * reach;
                    ends.Add(tip);
                    foreach (var h in LineTargets(tail, tip, def.Radius, Team.Enemies, 99)) hits += Strike(h, def, dmg, from, me);
                    break;
                case WeaponShape.Bolt:
                case WeaponShape.Beam:
                    var stop = origin + aim * ClearLength(origin, aim, def.Range);
                    ends.Add(stop);
                    foreach (var h in LineTargets(origin, stop, def.Radius, Team.Enemies, def.Count)) hits += Strike(h, def, dmg, from, me);
                    if (def.Heal > 0f)
                        foreach (var ally in LineTargets(origin, stop, def.Radius, Team.Players, 99))
                            if (ally.gameObject != gameObject) ally.HealedBy(me).ServerHeal(def.Heal * AttackMultiplier);
                    break;
                case WeaponShape.Motes:
                    var motes = Heirlooms.ConeTargets(origin, aim, def.Range, def.Spread, def.Count);
                    foreach (var h in motes)
                    {
                        ends.Add(h.Center);
                        hits += Strike(h, def, dmg, from, me);
                    }
                    for (int i = motes.Count; i < def.Count; i++) ends.Add(origin + Quaternion.AngleAxis((i - (def.Count - 1) * 0.5f) * 14f, Vector3.up) * aim * 8f);
                    break;
                case WeaponShape.Lob:
                    var lob = Vfx.Floor(origin + aim * LandAt(origin, aim, ClearLength(origin, aim, def.Range)));
                    ends.Add(lob);
                    foreach (var h in CombatQuery.Circle(lob, def.Radius, Team.Enemies)) hits += Strike(h, def, dmg, from, me);
                    break;
                case WeaponShape.Fan:
                    for (int i = 0; i < def.Count; i++)
                    {
                        var dir = Quaternion.AngleAxis((i - (def.Count - 1) * 0.5f) * def.Spread, Vector3.up) * aim;
                        ends.Add(dir);
                        Arrows.ServerFire(origin, dir, 0f, Team.Enemies, me, def.Speed, h => Strike(h, def, dmg, from, me), false, def.Range);
                    }
                    break;
                case WeaponShape.Arrow:
                    ends.Add(aim);
                    Arrows.ServerFire(origin, aim, 0f, Team.Enemies, me, def.Speed, h => Strike(h, def, dmg, from, me), def.Count > 1, def.Range, def.Speed > 50f ? 0.8f : 2.5f);
                    break;
            }
            AltFxRpc((byte)def.Id, origin, ends.ToArray(), hits > 0);
            return true;
        }

        private static int Strike(Health h, WeaponDef def, float dmg, Vector3 from, ulong me)
        {
            h.Tag(def.Name).ServerDamage(dmg, from, me);
            if (def.Stagger > 0f && h.TryGetComponent<ICrowdControl>(out var cc)) cc.ServerStun(def.Stagger);
            return 1;
        }

        private static float ClearLength(Vector3 origin, Vector3 dir, float max)
        {
            float length = max;
            foreach (var hit in Physics.RaycastAll(origin, dir, max, ~(1 << 2), QueryTriggerInteraction.Ignore))
                if (hit.distance < length && hit.collider.GetComponentInParent<Health>() == null) length = hit.distance;
            return length;
        }

        private static float LandAt(Vector3 origin, Vector3 dir, float range)
        {
            var first = LineTargets(origin, origin + dir * range, 1.2f, Team.Enemies, 1);
            if (first.Count == 0) return range;
            return Mathf.Clamp(Vector3.Dot(first[0].Center - origin, dir), 1f, range);
        }

        private static List<Health> LineTargets(Vector3 a, Vector3 b, float width, Team team, int max)
        {
            var found = new List<(float along, Health h)>();
            var ab = b - a;
            float len2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
            foreach (var h in Health.All)
            {
                if (h == null || !h.IsAlive || !CombatQuery.Matches(h, team)) continue;
                float t = Mathf.Clamp01(Vector3.Dot(h.Center - a, ab) / len2);
                if (Vector3.Distance(h.Center, a + ab * t) <= width + h.BodyRadius) found.Add((t, h));
            }
            found.Sort((x, y) => x.along.CompareTo(y.along));
            var result = new List<Health>();
            for (int i = 0; i < found.Count && i < max; i++) result.Add(found[i].h);
            return result;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void AltFxRpc(byte id, Vector3 origin, Vector3[] ends, bool hit)
        {
            var def = Weapons.Get(id);
            if (def == null || ends.Length == 0 || !TryGetComponent<NetworkPlayer>(out var np)) return;
            var glow = def.Glow;
            var at = ends[0];
            var muzzle = np.FxHand;
            switch (def.Shape)
            {
                case WeaponShape.Wrap:
                    ClassFx.Shock(at, def.Radius * 1.1f, glow, 0.3f, 0.35f);
                    Vfx.Ring(at + Vector3.up * 0.2f, def.Radius, glow, 0.35f);
                    Sfx.Play(Sound.Swing, at, 0.8f, 0.7f);
                    break;
                case WeaponShape.Cleave:
                    for (int i = -2; i <= 2; i++)
                        Vfx.Embers(transform.position + Vector3.up * 1.2f + Quaternion.AngleAxis(i * def.Spread * 0.22f, Vector3.up) * (at - transform.position).normalized * def.Range * 0.8f, 3, glow, 2f, 0.07f, 0.3f);
                    Sfx.Play(Sound.Swing, at, 0.7f, 1.3f);
                    break;
                case WeaponShape.Slam:
                    ClassFx.FlagCrater(at, def.Radius, hit ? 1.2f : 0.8f);
                    ClassFx.Shock(at, def.Radius * 1.3f, glow, 0.3f, 0.4f);
                    Sfx.Play(Sound.Slam, at, 0.9f, 0.9f);
                    break;
                case WeaponShape.Thrust:
                    ClassFx.Tether(transform.position + Vector3.up, at, glow, 0.14f, 0.2f);
                    Vfx.Embers(at, 4, glow, 3f, 0.07f, 0.3f);
                    Sfx.Play(Sound.Swing, at, 0.7f, def.Range > 4f ? 0.6f : 1.5f);
                    break;
                case WeaponShape.Bolt:
                case WeaponShape.Beam:
                    ClassFx.Tether(muzzle, at, glow, def.Shape == WeaponShape.Beam ? 0.09f : 0.2f, def.Shape == WeaponShape.Beam ? 0.12f : 0.25f);
                    Vfx.Embers(at, 3, glow, 2.5f, 0.06f, 0.3f);
                    Sfx.Play(def.Shape == WeaponShape.Beam ? Sound.Fire : Sound.Relic, muzzle, 0.35f, def.Shape == WeaponShape.Beam ? 1.5f : 1.3f);
                    break;
                case WeaponShape.Motes:
                    foreach (var end in ends)
                    {
                        ClassFx.Tether(muzzle, end, glow, 0.1f, 0.3f);
                        Vfx.Embers(end, 3, glow, 2f, 0.07f, 0.35f);
                    }
                    Sfx.Play(Sound.Whisper, muzzle, 0.5f, 1.2f);
                    break;
                case WeaponShape.Lob:
                    ClassFx.Tether(muzzle, at, glow, 0.07f, 0.2f);
                    ClassFx.Shock(at, def.Radius * 1.2f, glow, 0.25f, 0.4f);
                    Vfx.Embers(at, 8, glow, 3f, 0.09f, 0.6f);
                    Sfx.Play(def.Class == Classes.ClassId.PlagueDoctor ? Sound.Splash : Sound.Chain, at, 0.7f, 1f);
                    break;
                case WeaponShape.Fan:
                    foreach (var dir in ends) Arrows.SpawnVisual(origin, dir, ProjectileKind.Knife, def.Speed, def.Range);
                    Sfx.Play(Sound.Swing, origin, 0.5f, 1.8f);
                    break;
                case WeaponShape.Arrow:
                    Arrows.SpawnVisual(origin, at, ProjectileKind.Arrow, def.Speed, def.Range, def.Speed > 50f ? 0.8f : 2.5f);
                    Sfx.Play(Sound.Bow, origin, def.Speed > 50f ? 0.9f : 0.45f, def.Speed > 50f ? 0.7f : 1.6f);
                    break;
            }
            if (IsOwner)
            {
                if (def.Melee) np.ConfirmMelee(hit ? (def.Shape == WeaponShape.Slam ? 1.4f : 0.9f) : 0.4f);
            }
            else if (np.Rig != null) np.Rig.Play(def.Shape == WeaponShape.Slam ? RigAction.Slam : def.Shape == WeaponShape.Thrust ? RigAction.Thrust : def.Melee ? RigAction.Swing : def.Shape == WeaponShape.Lob ? RigAction.Lob : def.Class == Classes.ClassId.Ranger ? RigAction.Draw : RigAction.Cast, 0.3f);
        }
    }
}
