using Deepbound.Art;
using Deepbound.Enemies;
using Deepbound.Player;
using UnityEngine;

namespace Deepbound.Combat
{
    public partial class Arrows
    {
        private const float SeekAfter = 1f;

        public static void ServerFireShot(in PatternShot shot, float damage, ulong shooter, System.Action<Health> onHit, Health quarry = null)
        {
            Instance.live.Add(new Arrow
            {
                Position = shot.Origin, Velocity = shot.Direction.normalized * shot.Speed, Range = shot.Range, Turn = shot.Turn, Quarry = quarry,
                Damage = damage, Targets = Team.Players, Shooter = shooter, ServerSide = true, OnHit = onHit,
            });
        }

        // The shooter's side is passed in, not guessed from the nearest body: pattern shots often start metres from their caster.
        public static void ShowShot(in PatternShot shot, ProjectileKind kind, Health quarry = null)
        {
            var visual = PatternShotArt.Take(kind);
            visual.SetPositionAndRotation(shot.Origin, Quaternion.LookRotation(shot.Direction));
            Instance.live.Add(new Arrow
            {
                Position = shot.Origin, Velocity = shot.Direction.normalized * shot.Speed, Range = shot.Range, Turn = shot.Turn, Quarry = quarry,
                Kind = kind, Visual = visual, Quiet = true, ShooterKnown = true, ShooterTeam = Team.Enemies,
            });
        }

        private static void Steer(ref Arrow a, float dt)
        {
            if (a.Travelled < SeekAfter || a.Quarry == null || !PlayerLife.CanTarget(a.Quarry)) return;
            a.Velocity = Vector3.RotateTowards(a.Velocity, a.Quarry.Center - a.Position, a.Turn * Mathf.Deg2Rad * dt, 0f);
            if (a.Visual != null) a.Visual.rotation = Quaternion.LookRotation(a.Velocity);
        }

        private static void Retire(ref Arrow a)
        {
            if (a.Visual == null) return;
            if (PatternShotArt.Draws(a.Kind)) PatternShotArt.Return(a.Kind, a.Visual);
            else Destroy(a.Visual.gameObject);
            a.Visual = null;
        }
    }
}
