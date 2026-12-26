using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public abstract partial class BossBrain
    {
        public const float VolleyGrace = 0.5f, WallReach = 0.5f, WallJump = 0.45f, WallInset = 0.5f, WallSpacing = 1f, WallHeight = 0.6f;

        private sealed class Wall
        {
            public Vector3 From, Dir, Right;
            public float Width, GapAt, GapWidth, Speed, Damage, Range, Start;
            public bool Jumpable;
            public SweptBand Band;
            public readonly HashSet<ulong> Struck = new HashSet<ulong>();
        }

        private readonly List<Wall> walls = new List<Wall>();
        private int nextVolleyId;
        private static readonly List<float> volleyAngles = new List<float>();

        public int WallsFired { get; private set; }
        public int WallHits { get; private set; }
        public int RingsFired { get; private set; }
        public float LastRingGap { get; private set; }

        protected virtual bool ArenaBounds(out Vector3 centre, out Vector2 size)
        {
            var room = World.DungeonDirector.Layout?.BossRoom;
            centre = room != null ? room.Center : transform.position;
            size = room != null ? room.Size : Vector2.zero;
            return room != null;
        }

        private System.Action<Health> VolleyHit(float dmg, Vector3 origin)
        {
            int id = 256 + (nextVolleyId++ & 0xffff);
            return h =>
            {
                if (h == null || !Graced(id, h, VolleyGrace)) return;
                h.ServerDamage(dmg, origin, NetworkObjectId);
                Sfx.Play(Sound.Hit, h.Center, 0.6f, 1.3f);
            };
        }

        protected void FireRing(Vector3 at, int count, float speed, float dmg, ProjectileKind kind, float gapCentre = 0f, float gapWidth = 0f, float range = 30f)
        {
            if (!IsServer || count <= 0) return;
            float baseYaw = Random.Range(0f, 360f / count);
            FireSpread(at, baseYaw, 360f, count, speed, dmg, kind, gapCentre, gapWidth, range);
            RingsFired++;
            LastRingGap = gapCentre;
        }

        protected void FireGappedRing(Vector3 at, int count, float speed, float dmg, ProjectileKind kind, float[] gaps, float gapWidth, float range = 30f)
        {
            if (!IsServer || count <= 0 || gaps == null || gaps.Length == 0) return;
            float baseYaw = Random.Range(0f, 360f / count);
            float scaled = dmg * PatternDamageScale;
            var hit = VolleyHit(scaled, at);
            GappedAngles(baseYaw, count, gaps, gapWidth, volleyAngles);
            foreach (float yaw in volleyAngles)
                Arrows.ServerFire(at, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, scaled, Team.Players, NetworkObjectId, speed, hit, false, range);
            GappedRpc(at, baseYaw, (byte)Mathf.Min(count, 255), speed, (byte)kind, range, gaps, gapWidth);
            RingsFired++;
            LastRingGap = gaps[0];
        }

        public static void GappedAngles(float baseYaw, int count, float[] gaps, float gapWidth, List<float> into)
        {
            into.Clear();
            for (int a = 0; a < count; a++)
            {
                float yaw = baseYaw + a * 360f / count;
                bool open = false;
                foreach (float g in gaps) if (Mathf.Abs(Mathf.DeltaAngle(yaw, g)) <= gapWidth / 2f) { open = true; break; }
                if (!open) into.Add(yaw);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GappedRpc(Vector3 at, float baseYaw, byte count, float speed, byte kind, float range, float[] gaps, float gapWidth)
        {
            GappedAngles(baseYaw, count, gaps, gapWidth, volleyAngles);
            foreach (float yaw in volleyAngles)
                Arrows.SpawnVisual(at, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, (ProjectileKind)kind, speed, range);
            Sfx.Play(Sound.Whisper, at, 0.6f, 1.2f);
        }

        protected void FireFan(Vector3 at, Vector3 dir, int count, float spread, float speed, float dmg, ProjectileKind kind, float range = 26f)
        {
            if (!IsServer || count <= 0) return;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
            FireSpread(at, YawOf(dir), Mathf.Min(spread, 359f), count, speed, dmg, kind, 0f, 0f, range);
        }

        private void FireSpread(Vector3 at, float baseYaw, float arc, int count, float speed, float dmg, ProjectileKind kind, float gapCentre, float gapWidth, float range)
        {
            float scaled = dmg * PatternDamageScale;
            var hit = VolleyHit(scaled, at);
            RingAngles(baseYaw, arc, count, gapCentre, gapWidth, volleyAngles);
            foreach (float yaw in volleyAngles)
                Arrows.ServerFire(at, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, scaled, Team.Players, NetworkObjectId, speed, hit, false, range);
            SpreadRpc(at, baseYaw, arc, (byte)Mathf.Min(count, 255), speed, (byte)kind, range, gapCentre, gapWidth);
        }

        protected void FireInwardRing(Vector3 centre, float radius, int count, float speed, float dmg, ProjectileKind kind, float gapCentre, float gapWidth, float stopRadius)
        {
            if (!IsServer || count <= 0) return;
            float range = Mathf.Max(0.5f, radius - stopRadius);
            float baseYaw = Random.Range(0f, 360f / count);
            float scaled = dmg * PatternDamageScale;
            var hit = VolleyHit(scaled, centre);
            RingAngles(baseYaw, 360f, count, gapCentre, gapWidth, volleyAngles);
            foreach (float yaw in volleyAngles)
            {
                var outward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Arrows.ServerFire(centre + outward * radius, -outward, scaled, Team.Players, NetworkObjectId, speed, hit, false, range);
            }
            InwardRpc(centre, radius, baseYaw, (byte)Mathf.Min(count, 255), speed, (byte)kind, range, gapCentre, gapWidth);
            RingsFired++;
            LastRingGap = gapCentre;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SpreadRpc(Vector3 at, float baseYaw, float arc, byte count, float speed, byte kind, float range, float gapCentre, float gapWidth)
        {
            RingAngles(baseYaw, arc, count, gapCentre, gapWidth, volleyAngles);
            foreach (float yaw in volleyAngles)
                Arrows.SpawnVisual(at, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, (ProjectileKind)kind, speed, range);
            Sfx.Play(Sound.Whisper, at, 0.6f, 1.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void InwardRpc(Vector3 centre, float radius, float baseYaw, byte count, float speed, byte kind, float range, float gapCentre, float gapWidth)
        {
            RingAngles(baseYaw, 360f, count, gapCentre, gapWidth, volleyAngles);
            foreach (float yaw in volleyAngles)
            {
                var outward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Arrows.SpawnVisual(centre + outward * radius, -outward, (ProjectileKind)kind, speed, range);
            }
            Sfx.Play(Sound.Whisper, centre + Vector3.up, 0.7f, 0.9f);
        }

        protected void FireWall(Vector3 from, Vector3 dir, float width, float gapAt, float gapWidth, float speed, float dmg, ProjectileKind kind, float range, float warn, bool jumpable = false)
        {
            if (!IsServer) return;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
            dir.Normalize();
            var right = Vector3.Cross(Vector3.up, dir);
            float lo = -width / 2f, hi = width / 2f;
            if (ArenaBounds(out var c, out var size))
            {
                Clip(from.x, right.x, c.x, size.x / 2f - WallInset, ref lo, ref hi);
                Clip(from.z, right.z, c.z, size.y / 2f - WallInset, ref lo, ref hi);
            }
            if (hi - lo < 0.1f) return;
            float mid = (lo + hi) / 2f;
            from += right * mid;
            width = hi - lo;
            gapAt -= mid;
            warn = Mathf.Max(0f, warn);
            walls.Add(new Wall
            {
                From = from, Dir = dir, Right = right, Width = width, GapAt = gapAt, GapWidth = gapWidth, Speed = speed,
                Damage = dmg * PatternDamageScale, Range = range, Start = Time.time + warn, Jumpable = jumpable,
            });
            WallsFired++;
            WallRpc(from, dir, width, gapAt, gapWidth, speed, range, (byte)kind, warn);
        }

        private static void Clip(float p, float r, float centre, float half, ref float lo, ref float hi)
        {
            if (Mathf.Abs(r) < 0.0001f) return;
            float a = (centre - half - p) / r, b = (centre + half - p) / r;
            lo = Mathf.Max(lo, Mathf.Min(a, b));
            hi = Mathf.Min(hi, Mathf.Max(a, b));
        }

        public void ServerDebugFireWall(Vector3 from, Vector3 dir, float speed, float range) => FireWall(from, dir, 6f, 0f, 0f, speed, 10f, ProjectileKind.Smite, range, 0f);

        private void TickWalls()
        {
            for (int i = walls.Count - 1; i >= 0; i--)
            {
                var w = walls[i];
                if (Time.time < w.Start) continue;
                w.Band.Advance(Mathf.Min((Time.time - w.Start) * w.Speed, w.Range));
                if (w.Band.Front >= w.Range) walls.RemoveAt(i);
                var front = w.From + w.Dir * w.Band.Front;
                foreach (var p in PlayerLife.All)
                {
                    if (p == null || !p.Targetable || !Reaches(p) || w.Struck.Contains(p.NetworkObjectId)) continue;
                    var rel = p.transform.position - front;
                    if (w.Jumpable && rel.y > WallJump) continue;
                    float lateral = Vector3.Dot(rel, w.Right);
                    if (!w.Band.Covers(Vector3.Dot(p.transform.position - w.From, w.Dir), WallReach) || Mathf.Abs(lateral) > w.Width / 2f + p.Health.BodyRadius) continue;
                    if (w.GapWidth > 0f && Mathf.Abs(lateral - w.GapAt) <= w.GapWidth / 2f) continue;
                    w.Struck.Add(p.NetworkObjectId);
                    WallHits++;
                    p.Health.ServerDamage(w.Damage, front + Vector3.up, NetworkObjectId);
                }
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void WallRpc(Vector3 from, Vector3 dir, float width, float gapAt, float gapWidth, float speed, float range, byte kind, float warn) =>
            StartCoroutine(WallVisual(from, dir, width, gapAt, gapWidth, speed, range, (ProjectileKind)kind, warn));

        private IEnumerator WallVisual(Vector3 from, Vector3 dir, float width, float gapAt, float gapWidth, float speed, float range, ProjectileKind kind, float warn)
        {
            var right = Vector3.Cross(Vector3.up, dir);
            float lo = -width / 2f, hi = width / 2f, gapLo = gapWidth > 0f ? gapAt - gapWidth / 2f : hi, gapHi = gapWidth > 0f ? gapAt + gapWidth / 2f : hi;
            if (warn > 0f)
            {
                if (gapLo - lo > 0.2f) Telegraph.ShowLine(from + right * lo, right, gapLo - lo, 0.8f, warn, null);
                if (hi - gapHi > 0.2f) Telegraph.ShowLine(from + right * gapHi, right, hi - gapHi, 0.8f, warn, null);
                if (gapWidth > 0f) Telegraph.ShowSafe(from + right * gapAt, gapWidth / 2f, warn, null);
                Sfx.Play(Sound.Creak, from + Vector3.up, 0.7f, 0.7f);
                yield return new WaitForSeconds(warn);
            }
            for (float l = lo + WallSpacing / 2f; l <= hi; l += WallSpacing)
            {
                if (l >= gapLo && l <= gapHi) continue;
                Arrows.SpawnVisual(from + right * l + Vector3.up * WallHeight, dir, kind, speed, range);
            }
            Sfx.Play(Sound.Whisper, from + Vector3.up, 0.9f, 0.8f);
        }
    }
}
