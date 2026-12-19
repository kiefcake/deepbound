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
        public const float GimmickLead = 2.2f, GimmickLeadMin = 1.6f, QuadrantBeat = 1.8f, QuadrantRadius = 16f, LaneWidth = 3.2f, LaneBeat = 1.5f;
        public const float WallStep = 1.6f, WallSafeHalf = 2.2f, TileCell = 4.4f, TileShare = 0.45f, TileStep = 0.9f, TileShow = 1.8f;
        public const int QuadrantBeats = 4, LaneBeats = 5, WallSteps = 3, TileWaves = 4;

        protected enum ZoneShape : byte { Circle, Cone, Rect }

        private struct Zone
        {
            public float ShowAt, At;
            public ZoneShape Shape;
            public Vector3 A, Dir;
            public float Size, Width, Angle;
            public bool Shown, Safe;
        }

        private readonly List<Zone> zones = new List<Zone>();
        private BossTactics zoneSpec;
        private float zonesEnd;

        public int GimmicksCast { get; private set; }
        public int ZonesResolved { get; private set; }
        public int ZoneHits { get; private set; }
        public GimmickKind LastGimmick { get; private set; }
        public bool GimmickRunning => zones.Count > 0;

        public bool ServerDebugGimmick(GimmickKind kind)
        {
            if (!IsServer || zones.Count > 0) return false;
            var t = Tactics;
            if (t.Gimmick != kind)
            {
                t.Gimmick = kind;
                t.GimmickName = kind.ToString().ToUpperInvariant();
                t.GimmickHit = 0.8f;
                t.GimmickAilment = Ailment.None;
            }
            return BeginGimmick(t);
        }

        public bool ServerDebugZoneSafe(Vector3 at)
        {
            foreach (var z in zones) if (!z.Safe && ZoneHolds(z, at)) return false;
            return true;
        }

        public float NextZoneAt
        {
            get
            {
                float best = float.MaxValue;
                foreach (var z in zones) if (!z.Safe && z.At < best) best = z.At;
                return best;
            }
        }

        protected bool ZonesActive => zones.Count > 0;

        protected bool CastZones(string name, Color tint, float hit, Ailment ailment, RigAction pose, float lead, System.Action<float, float> build)
        {
            if (!IsServer || IsDead || zones.Count > 0 || Dashing || target == null || !agent.enabled || !agent.isOnNavMesh) return false;
            zoneSpec = new BossTactics { GimmickName = name, GimmickHit = hit, GimmickAilment = ailment, Tint = tint };
            float show = Time.time, hold = Tell(lead), start = show + hold;
            build(show, start);
            if (zones.Count == 0) return false;
            zonesEnd = 0f;
            foreach (var z in zones) zonesEnd = Mathf.Max(zonesEnd, z.At);
            castUntil = zonesEnd + 0.3f;
            busyUntil = Mathf.Max(busyUntil, castUntil);
            agent.isStopped = true;
            FaceTargetNow();
            HoldArenaShifts(zonesEnd - show + 1f);
            HushPatterns(show, zonesEnd);
            tacticsBusyUntil = Mathf.Max(tacticsBusyUntil, zonesEnd + TacticsGap);
            PlayHeldRpc(pose, 0.7f, 0.5f, Mathf.Max(0f, hold - 0.2f));
            GimmickCallRpc(name, tint);
            return true;
        }

        private bool BeginGimmick(BossTactics t)
        {
            ArenaBounds(out var centre, out var size);
            if (size.x < 8f || size.y < 8f) size = new Vector2(Mathf.Max(size.x, 22f), Mathf.Max(size.y, 22f));
            centre.y = transform.position.y;
            zones.Clear();
            zoneSpec = t;
            float start = Time.time + Mathf.Max(GimmickLeadMin, Tell(GimmickLead));
            switch (t.Gimmick)
            {
                case GimmickKind.Quadrants: Quadrants(start); break;
                case GimmickKind.Lanes: Lanes(centre, size, start); break;
                case GimmickKind.ClosingWalls: Walls(centre, size, start); break;
                case GimmickKind.TileSequence: Tiles(centre, size, start); break;
                default: return false;
            }
            if (zones.Count == 0) return false;
            zonesEnd = 0f;
            foreach (var z in zones) zonesEnd = Mathf.Max(zonesEnd, z.At);
            GimmicksCast++;
            LastGimmick = t.Gimmick;
            castUntil = zonesEnd + 0.3f;
            busyUntil = Mathf.Max(busyUntil, castUntil);
            agent.isStopped = true;
            HoldArenaShifts(zonesEnd - Time.time + 1f);
            HushPatterns(Time.time, zonesEnd);
            tacticsBusyUntil = Mathf.Max(tacticsBusyUntil, zonesEnd + TacticsGap);
            PlayHeldRpc(RigAction.Channel, 1f, 0.3f, Mathf.Max(0f, zonesEnd - Time.time - 1f));
            GimmickCallRpc(t.GimmickName, TintOf(t));
            Debug.Log("[Boss] " + DisplayName + " gimmick " + t.Gimmick + " (" + t.GimmickName + ")");
            return true;
        }

        protected void AddZone(float showAt, float at, ZoneShape shape, Vector3 a, Vector3 dir, float size, float width = 0f, float angle = 0f, bool safe = false) =>
            zones.Add(new Zone { ShowAt = showAt, At = at, Shape = shape, A = a, Dir = dir, Size = size, Width = width, Angle = angle, Safe = safe });

        private void Quadrants(float start)
        {
            var apex = transform.position;
            float yaw0 = Random.Range(0f, 90f);
            int safe = Random.Range(0, 4), turn = Random.value < 0.5f ? 1 : 3;
            float lead = start - Time.time;
            for (int beat = 0; beat < QuadrantBeats; beat++)
            {
                float at = start + beat * QuadrantBeat, show = beat == 0 ? at - lead : at - QuadrantBeat;
                int s = (safe + turn * beat) % 4;
                for (int q = 0; q < 4; q++)
                    AddZone(show, at, ZoneShape.Cone, apex, Quaternion.Euler(0f, yaw0 + q * 90f, 0f) * Vector3.forward, QuadrantRadius, 0f, 90f, q == s);
            }
        }

        private void Lanes(Vector3 centre, Vector2 size, float start)
        {
            bool alongZ = Random.value < 0.5f;
            var along = alongZ ? Vector3.forward : Vector3.right;
            var across = alongZ ? Vector3.right : Vector3.forward;
            float hAlong = (alongZ ? size.y : size.x) / 2f, hAcross = (alongZ ? size.x : size.y) / 2f;
            int lanes = Mathf.Max(3, Mathf.FloorToInt(hAcross * 2f / LaneWidth));
            float width = hAcross * 2f / lanes;
            int shift = Random.Range(0, 3), dir = Random.value < 0.5f ? 1 : 2;
            float lead = start - Time.time;
            for (int beat = 0; beat < LaneBeats; beat++)
            {
                float at = start + beat * LaneBeat, show = beat == 0 ? at - lead : at - LaneBeat;
                for (int j = 0; j < lanes; j++)
                {
                    if ((j + shift + dir * beat) % 3 != 0) continue;
                    var origin = centre + across * (-hAcross + (j + 0.5f) * width) - along * hAlong;
                    AddZone(show, at, ZoneShape.Rect, origin, along, hAlong * 2f, width);
                }
            }
        }

        private void Walls(Vector3 centre, Vector2 size, float start)
        {
            bool closeX = Random.value < 0.5f;
            var along = closeX ? Vector3.forward : Vector3.right;
            var across = closeX ? Vector3.right : Vector3.forward;
            float hAlong = (closeX ? size.y : size.x) / 2f, hAcross = (closeX ? size.x : size.y) / 2f;
            float reach = Mathf.Max(1f, hAcross - WallSafeHalf);
            float lead = start - Time.time;
            for (int step = 1; step <= WallSteps; step++)
            {
                float at = start + (step - 1) * WallStep, show = step == 1 ? at - lead : at - WallStep;
                float band = reach * step / WallSteps;
                for (int side = -1; side <= 1; side += 2)
                {
                    var origin = centre + across * side * (hAcross - band / 2f) - along * hAlong;
                    AddZone(show, at, ZoneShape.Rect, origin, along, hAlong * 2f, band);
                }
                if (step == WallSteps)
                    for (float z = -hAlong + WallSafeHalf; z <= hAlong - WallSafeHalf + 0.01f; z += WallSafeHalf * 2f)
                        AddZone(show, at, ZoneShape.Circle, centre + along * z, along, WallSafeHalf, 0f, 0f, true);
            }
            float last = start + WallSteps * WallStep;
            AddZone(last - WallStep, last, ZoneShape.Rect, centre - along * hAlong, along, hAlong * 2f, WallSafeHalf * 2f);
        }

        private void Tiles(Vector3 centre, Vector2 size, float start)
        {
            int nx = Mathf.Max(3, Mathf.FloorToInt(size.x / TileCell)), nz = Mathf.Max(3, Mathf.FloorToInt(size.y / TileCell));
            float cx = size.x / nx, cz = size.y / nz;
            var cells = new List<Vector3>();
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                    cells.Add(centre + new Vector3(-size.x / 2f + (x + 0.5f) * cx, 0f, -size.y / 2f + (z + 0.5f) * cz));
            float radius = Mathf.Min(cx, cz) * 0.5f;
            var last = new HashSet<int>();
            float lead = start - Time.time;
            for (int wave = 0; wave < TileWaves; wave++)
            {
                float at = start + wave * TileStep, show = wave == 0 ? at - lead : at - Mathf.Max(TileShow, TileStep);
                var now = new HashSet<int>();
                var pool = new List<int>();
                for (int i = 0; i < cells.Count; i++) if (!last.Contains(i)) pool.Add(i);
                int take = Mathf.Max(1, Mathf.RoundToInt(cells.Count * TileShare));
                for (int n = 0; n < take && pool.Count > 0; n++)
                {
                    int pick = Random.Range(0, pool.Count);
                    now.Add(pool[pick]);
                    pool.RemoveAt(pick);
                }
                foreach (int i in now) AddZone(show, at, ZoneShape.Circle, cells[i], Vector3.forward, radius);
                last = now;
            }
        }

        private static bool ZoneHolds(Zone z, Vector3 p)
        {
            var d = p - z.A;
            d.y = 0f;
            switch (z.Shape)
            {
                case ZoneShape.Cone:
                    return d.magnitude <= z.Size && (d.sqrMagnitude < 0.01f || Vector3.Angle(z.Dir, d) <= z.Angle / 2f);
                case ZoneShape.Rect:
                    float along = Vector3.Dot(d, z.Dir);
                    return along >= 0f && along <= z.Size && (d - z.Dir * along).magnitude <= z.Width / 2f;
                default:
                    return d.magnitude <= z.Size;
            }
        }

        private void TickZones()
        {
            if (zones.Count == 0) return;
            float now = Time.time;
            var t = zoneSpec;
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i];
                if (!z.Shown && now >= z.ShowAt)
                {
                    z.Shown = true;
                    zones[i] = z;
                    ZoneRpc((byte)z.Shape, z.Safe, z.A, z.Dir, z.Size, z.Width, z.Angle, Mathf.Max(0.2f, z.At - now));
                }
                if (now < z.At) continue;
                if (z.Safe && UnsafeStillAt(z.At, i)) continue;
                zones.RemoveAt(i);
                if (z.Safe) continue;
                ZonesResolved++;
                foreach (var p in Standing())
                {
                    if (!ZoneHolds(z, p.transform.position) || Mathf.Abs(p.transform.position.y - z.A.y) > 2.5f || Sheltered(z.At, p.transform.position)) continue;
                    ZoneHits++;
                    p.Health.Tag(DisplayName + ": " + t.GimmickName).ServerDamage(Hit(t.GimmickHit), p.transform.position + Vector3.up, NetworkObjectId);
                    if (p.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerAfflict(t.GimmickAilment, 3f);
                }
                ZoneFxRpc((byte)z.Shape, z.A, z.Dir, z.Size, z.Width, TintOf(t));
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void GimmickCallRpc(string name, Color tint)
        {
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 5f, name, tint);
            Sfx.Play(Sound.Toll, transform.position + Vector3.up * 3f, 1f, 0.7f);
            Vfx.Ring(Vfx.Floor(transform.position) + Vector3.up * 0.05f, 4f, tint, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ZoneRpc(byte shape, bool safe, Vector3 a, Vector3 dir, float size, float width, float angle, float seconds)
        {
            switch ((ZoneShape)shape)
            {
                case ZoneShape.Cone:
                    if (safe) Telegraph.ShowSafeCone(a, dir, angle, size, seconds, null);
                    else Telegraph.ShowCone(a, dir, angle, size, seconds, null);
                    break;
                case ZoneShape.Rect:
                    Telegraph.ShowLine(a, dir, size, width, seconds, null, safe ? Telegraph.Safe : (Color?)null);
                    break;
                default:
                    if (safe) Telegraph.ShowSafe(a, size, seconds, null);
                    else Telegraph.Show(a, size, seconds, null);
                    break;
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ZoneFxRpc(byte shape, Vector3 a, Vector3 dir, float size, float width, Color tint)
        {
            switch ((ZoneShape)shape)
            {
                case ZoneShape.Rect:
                    for (float d = 1f; d < size; d += 2.5f) Vfx.Embers(a + dir * d + Vector3.up * 0.4f, 3, tint, 2.5f, 0.06f, 0.5f);
                    Sfx.Play(Sound.Slam, a + dir * (size * 0.5f), 0.8f, 0.9f);
                    break;
                case ZoneShape.Cone:
                    var mid = a + dir * (size * 0.5f);
                    Vfx.Embers(mid + Vector3.up * 0.4f, 14, tint, 4f, 0.07f, 0.6f);
                    Sfx.Play(Sound.Slam, mid, 0.8f, 0.8f);
                    break;
                default:
                    Vfx.Ring(a + Vector3.up * 0.05f, size, tint, 0.4f);
                    Vfx.Embers(a + Vector3.up * 0.4f, 6, tint, 3f, 0.06f, 0.5f);
                    Sfx.Play(Sound.Slam, a, 0.5f, 1.1f);
                    break;
            }
        }
    }
}
