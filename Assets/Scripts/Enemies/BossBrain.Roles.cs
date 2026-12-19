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
        public const float SpreadTell = 3.2f, SpreadTellMin = 2.3f, SoakTell = 4.2f, SoakTellMin = 3f, SoakRadius = 2.6f, SoakMiss = 0.75f;
        public const float TetherSeconds = 7f, TetherNearRange = 7f, TetherFarRange = 8f, TetherTick = 0.5f, TetherShare = 0.18f;
        public const float MoteSpeed = 2.1f, MoteReach = 1.3f, MoteArrive = 1.6f, MoteShare = 0.25f, RolePoolTick = 0.5f, PoolShare = 0.12f;

        private struct Mote { public int Id; public Vector3 From, To; public float Born, Length; }
        private struct Pool { public Vector3 At; public float Radius, Until, NextTick; public Ailment Kind; }
        private struct MarkView { public ulong Id; public float Until, Radius; public Color Tint; }
        private struct PoolView { public Vector3 At; public float Radius, Until; public Color Tint; }

        private RoleKind roleNow;
        private float roleAt, roleEnds, nextTetherTick;
        private BossTactics roleSpec;
        private readonly List<ulong> marked = new List<ulong>();
        private readonly List<Vector3> soakAt = new List<Vector3>();
        private ulong tetherA, tetherB;
        private readonly List<Mote> motes = new List<Mote>();
        private readonly List<Pool> pools = new List<Pool>();
        private int nextMoteId;
        private ulong debugTether = ulong.MaxValue;

        private readonly List<MarkView> markViews = new List<MarkView>();
        private readonly List<PoolView> poolViews = new List<PoolView>();
        private readonly Dictionary<int, Mote> moteViews = new Dictionary<int, Mote>();
        private ulong viewTetherA, viewTetherB;
        private bool viewTetherNear;
        private float viewTetherRange, viewTetherUntil, nextRoleFx;
        private Color viewTint;

        public int RolesCast { get; private set; }
        public int RolesResolved { get; private set; }
        public int RoleHits { get; private set; }
        public int SoaksHeld { get; private set; }
        public int TetherStrains { get; private set; }
        public int MotesAbsorbed { get; private set; }
        public int MotesArrived { get; private set; }
        public RoleKind RoleNow => roleNow;
        public IReadOnlyList<Vector3> SoakSpots => soakAt;

        public Vector3? MoteNow
        {
            get
            {
                if (motes.Count == 0) return null;
                var m = motes[0];
                return Vector3.Lerp(m.From, m.To, Mathf.Clamp01((Time.time - m.Born) * MoteSpeed / m.Length));
            }
        }

        public bool ServerDebugRole(RoleKind kind, ulong tetherToBoss = ulong.MaxValue)
        {
            if (!IsServer || roleNow != RoleKind.None) return false;
            debugTether = tetherToBoss;
            var t = Tactics;
            if (t.Role != kind)
            {
                t.Role = kind;
                t.RoleName = kind.ToString().ToUpperInvariant();
                t.RoleRadius = kind == RoleKind.Spread ? 3f : SoakRadius;
                t.RoleHit = 0.8f;
                t.RoleCount = 1;
                t.AilmentSeconds = 4f;
                t.PoolSeconds = 0f;
            }
            bool began = BeginRole(t);
            debugTether = ulong.MaxValue;
            return began;
        }

        private static Color TintOf(BossTactics t) => t.Tint.maxColorComponent > 0.01f ? t.Tint : new Color(1f, 0.4f, 0.2f);

        private bool BeginRole(BossTactics t)
        {
            float now = Time.time;
            roleSpec = t;
            var tint = TintOf(t);
            switch (t.Role)
            {
                case RoleKind.Spread:
                {
                    marked.Clear();
                    foreach (var p in Standing()) marked.Add(p.NetworkObjectId);
                    if (marked.Count == 0) return false;
                    float tell = Mathf.Max(SpreadTellMin, Tell(SpreadTell));
                    roleAt = now + tell;
                    roleEnds = roleAt;
                    MarkRpc(marked.ToArray(), t.RoleRadius, tell, tint, t.RoleName);
                    break;
                }
                case RoleKind.Soak:
                {
                    soakAt.Clear();
                    ArenaBounds(out var centre, out var size);
                    int count = StandingParty >= 2 ? Mathf.Max(1, t.RoleCount) : 1;
                    float reach = Mathf.Clamp(Mathf.Min(size.x, size.y) * 0.3f, 3f, 7f);
                    float start = Random.Range(0f, 360f);
                    for (int i = 0; i < count; i++)
                        soakAt.Add(World.DropSpots.Stand(centre, centre + Quaternion.Euler(0f, start + i * 360f / count, 0f) * Vector3.forward * reach, 0.35f, 2f));
                    float tell = Mathf.Max(SoakTellMin, Tell(SoakTell));
                    roleAt = now + tell;
                    roleEnds = roleAt;
                    SoakRpc(soakAt.ToArray(), SoakRadius, tell, (byte)SoakNeed, tint, t.RoleName);
                    break;
                }
                case RoleKind.TetherNear:
                case RoleKind.TetherFar:
                {
                    var party = new List<PlayerLife>(Standing());
                    if (party.Count == 0) return false;
                    int a = Random.Range(0, party.Count);
                    tetherA = party[a].NetworkObjectId;
                    if (debugTether != ulong.MaxValue)
                    {
                        tetherA = debugTether;
                        tetherB = NetworkObjectId;
                    }
                    else if (party.Count >= 2)
                    {
                        int b = (a + Random.Range(1, party.Count)) % party.Count;
                        tetherB = party[b].NetworkObjectId;
                    }
                    else tetherB = NetworkObjectId;
                    roleAt = now + 1f;
                    roleEnds = now + TetherSeconds;
                    nextTetherTick = roleAt;
                    TetherRpc(tetherA, tetherB, t.Role == RoleKind.TetherNear, TetherRange(t.Role), TetherSeconds, tint, t.RoleName);
                    break;
                }
                case RoleKind.Intercept:
                {
                    motes.Clear();
                    ArenaBounds(out var centre, out var size);
                    int count = 2 + StandingParty;
                    float rim = Mathf.Max(6f, Mathf.Min(size.x, size.y) * 0.5f - 1.5f);
                    float start = Random.Range(0f, 360f);
                    var home = transform.position;
                    for (int i = 0; i < count; i++)
                    {
                        var from = centre + Quaternion.Euler(0f, start + i * 360f / count, 0f) * Vector3.forward * rim;
                        from.y = home.y;
                        var m = new Mote { Id = ++nextMoteId, From = from, To = home, Born = now + 1f, Length = Mathf.Max(0.5f, Vector3.Distance(from, home)) };
                        motes.Add(m);
                        MoteRpc(m.Id, m.From, m.To, 1f, tint);
                    }
                    roleAt = now + 1f;
                    roleEnds = now + 1f + rim / MoteSpeed + 2f;
                    RoleCallRpc(t.RoleName, tint);
                    break;
                }
                default:
                    return false;
            }
            roleNow = t.Role;
            RolesCast++;
            PlayActionRpc(RolePose(t.Role), 0.9f);
            tacticsBusyUntil = Mathf.Max(tacticsBusyUntil, roleEnds + TacticsGap);
            Debug.Log("[Boss] " + DisplayName + " role " + t.Role + " (" + t.RoleName + ")");
            return true;
        }

        private int SoakNeed => Mathf.Clamp(StandingParty / Mathf.Max(1, soakAt.Count), 1, 2);

        private static RigAction RolePose(RoleKind kind) => kind switch
        {
            RoleKind.Spread => RigAction.Roar,
            RoleKind.Soak => RigAction.Stomp,
            RoleKind.Intercept => RigAction.Cast,
            _ => RigAction.Channel,
        };

        private static float TetherRange(RoleKind kind) => kind == RoleKind.TetherNear ? TetherNearRange : TetherFarRange;

        private void EndRole()
        {
            if (roleNow == RoleKind.None) return;
            roleNow = RoleKind.None;
            marked.Clear();
            soakAt.Clear();
            if (motes.Count > 0) foreach (var m in motes) MoteGoneRpc(m.Id, m.From, false);
            motes.Clear();
            RoleEndRpc();
        }

        private PlayerLife LifeOf(ulong id) =>
            NetworkManager != null && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no) && no != null && no.TryGetComponent<PlayerLife>(out var life) ? life : null;

        private void RoleStrike(Health v, float mult, Vector3 from, Ailment kind, float seconds)
        {
            if (v == null || !v.IsAlive) return;
            RoleHits++;
            v.Tag(DisplayName + ": " + roleSpec.RoleName).ServerDamage(Hit(mult), from + Vector3.up, NetworkObjectId);
            if (v.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerAfflict(kind, seconds);
        }

        private void TickRoles()
        {
            TickPools();
            if (roleNow == RoleKind.None) return;
            float now = Time.time;
            var t = roleSpec;
            switch (roleNow)
            {
                case RoleKind.Spread:
                    if (now < roleAt) return;
                    foreach (var id in marked)
                    {
                        var p = LifeOf(id);
                        if (p == null || !p.Targetable) continue;
                        var at = p.transform.position;
                        foreach (var v in CombatQuery.Circle(at, t.RoleRadius, Team.Players)) RoleStrike(v, t.RoleHit, at, t.RoleAilment, t.AilmentSeconds);
                        RoleBurstRpc(at, t.RoleRadius, TintOf(t), t.PoolSeconds);
                        if (t.PoolSeconds > 0f) pools.Add(new Pool { At = at, Radius = t.RoleRadius * 0.8f, Until = now + t.PoolSeconds, NextTick = now + RolePoolTick, Kind = t.RoleAilment });
                    }
                    RolesResolved++;
                    EndRole();
                    break;
                case RoleKind.Soak:
                {
                    if (now < roleAt) return;
                    int need = SoakNeed;
                    foreach (var at in soakAt)
                    {
                        var inside = new List<Health>();
                        foreach (var v in CombatQuery.Circle(at, SoakRadius, Team.Players))
                            if (v.TryGetComponent<PlayerLife>(out var pl) && pl.Targetable) inside.Add(v);
                        bool held = inside.Count >= need;
                        if (held)
                        {
                            SoaksHeld++;
                            foreach (var v in inside) RoleStrike(v, t.RoleHit / inside.Count, at, Ailment.None, 0f);
                        }
                        else
                            foreach (var p in Standing()) RoleStrike(p.Health, t.RoleHit * SoakMiss, at, t.RoleAilment, t.AilmentSeconds);
                        SoakResolveRpc(at, SoakRadius, held, TintOf(t));
                    }
                    RolesResolved++;
                    EndRole();
                    break;
                }
                case RoleKind.TetherNear:
                case RoleKind.TetherFar:
                {
                    var a = LifeOf(tetherA);
                    var b = tetherB == NetworkObjectId ? null : LifeOf(tetherB);
                    bool toBoss = tetherB == NetworkObjectId;
                    if (now >= roleEnds || a == null || !a.Targetable || (!toBoss && (b == null || !b.Targetable)))
                    {
                        RolesResolved++;
                        EndRole();
                        return;
                    }
                    if (now < nextTetherTick) return;
                    nextTetherTick = now + TetherTick;
                    var other = toBoss ? transform.position : b.transform.position;
                    var gap = a.transform.position - other;
                    gap.y = 0f;
                    float range = TetherRange(roleNow);
                    bool strained = roleNow == RoleKind.TetherNear ? gap.magnitude > range : gap.magnitude < range;
                    if (!strained) return;
                    TetherStrains++;
                    RoleStrike(a.Health, t.RoleHit * TetherShare, other, t.RoleAilment, Mathf.Min(2f, t.AilmentSeconds));
                    if (b != null) RoleStrike(b.Health, t.RoleHit * TetherShare, a.transform.position, t.RoleAilment, Mathf.Min(2f, t.AilmentSeconds));
                    TetherStrainRpc(a.transform.position, other, TintOf(t));
                    break;
                }
                case RoleKind.Intercept:
                {
                    for (int i = motes.Count - 1; i >= 0; i--)
                    {
                        var m = motes[i];
                        float k = Mathf.Clamp01((now - m.Born) * MoteSpeed / m.Length);
                        var at = Vector3.Lerp(m.From, m.To, k);
                        PlayerLife catcher = null;
                        foreach (var p in Standing())
                        {
                            var d = p.transform.position - at;
                            if (Mathf.Abs(d.y) < 2.2f && new Vector2(d.x, d.z).magnitude <= MoteReach) { catcher = p; break; }
                        }
                        if (catcher != null)
                        {
                            MotesAbsorbed++;
                            RoleStrike(catcher.Health, t.RoleHit * MoteShare, at, t.RoleAilment, t.AilmentSeconds * 0.5f);
                            motes.RemoveAt(i);
                            MoteGoneRpc(m.Id, at, true);
                            continue;
                        }
                        if (k < 1f && (at - m.To).sqrMagnitude > MoteArrive * MoteArrive) continue;
                        MotesArrived++;
                        motes.RemoveAt(i);
                        MoteGoneRpc(m.Id, at, false);
                        Empower();
                    }
                    if (motes.Count == 0 || now >= roleEnds)
                    {
                        RolesResolved++;
                        EndRole();
                    }
                    break;
                }
            }
        }

        private void TickPools()
        {
            if (pools.Count == 0) return;
            float now = Time.time;
            for (int i = pools.Count - 1; i >= 0; i--)
            {
                var p = pools[i];
                if (now >= p.Until) { pools.RemoveAt(i); continue; }
                if (now < p.NextTick) continue;
                p.NextTick = now + RolePoolTick;
                pools[i] = p;
                foreach (var v in CombatQuery.Circle(p.At, p.Radius, Team.Players))
                {
                    v.Tag(DisplayName + ": " + roleSpec.RoleName).Ticking().ServerDamage(Hit(PoolShare), p.At, NetworkObjectId);
                    if (v.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerAfflict(p.Kind, 2f);
                }
            }
        }

        private void TickRoleFx()
        {
            if (Time.time < nextRoleFx) return;
            nextRoleFx = Time.time + 0.1f;
            float now = Time.time;
            for (int i = markViews.Count - 1; i >= 0; i--)
            {
                var m = markViews[i];
                if (now >= m.Until) { markViews.RemoveAt(i); continue; }
                var p = LifeOf(m.Id);
                if (p == null) continue;
                if (Mathf.Repeat(now, 0.3f) < 0.1f) Vfx.Ring(p.transform.position + Vector3.up * 0.06f, m.Radius, m.Tint, 0.3f);
                Vfx.Mote(p.transform.position, m.Tint);
            }
            for (int i = poolViews.Count - 1; i >= 0; i--)
            {
                var pv = poolViews[i];
                if (now >= pv.Until) { poolViews.RemoveAt(i); continue; }
                if (Mathf.Repeat(now, 0.5f) < 0.1f) Vfx.Ring(pv.At + Vector3.up * 0.05f, pv.Radius, pv.Tint, 0.5f);
                Vfx.Mote(pv.At + Random.insideUnitSphere * pv.Radius * 0.6f, pv.Tint);
            }
            foreach (var m in moteViews.Values)
            {
                float k = Mathf.Clamp01((now - m.Born) * MoteSpeed / m.Length);
                if (now < m.Born) k = 0f;
                var at = Vector3.Lerp(m.From, m.To, k) + Vector3.up * (1.1f + Mathf.Sin(now * 4f + m.Id) * 0.15f);
                Vfx.Embers(at, 2, viewTint, 0.6f, 0.08f, 0.35f);
                Vfx.Speck(at, viewTint * 1.6f);
            }
            if (now < viewTetherUntil)
            {
                var a = LifeOf(viewTetherA);
                Vector3? bAt = viewTetherB == NetworkObjectId ? transform.position : LifeOf(viewTetherB)?.transform.position;
                if (a != null && bAt.HasValue)
                {
                    var from = a.transform.position + Vector3.up * 1.1f;
                    var to = bAt.Value + Vector3.up * 1.1f;
                    var flat = to - from;
                    flat.y = 0f;
                    bool strained = viewTetherNear ? flat.magnitude > viewTetherRange : flat.magnitude < viewTetherRange;
                    var c = strained ? new Color(1f, 0.15f, 0.05f) : new Color(1f, 0.85f, 0.45f);
                    int n = Mathf.Clamp(Mathf.CeilToInt(flat.magnitude / 0.6f), 3, 24);
                    for (int i = 0; i <= n; i++)
                    {
                        float k = i / (float)n;
                        Vfx.Speck(Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.35f, (strained ? c : viewTint) * 1.5f);
                    }
                }
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RoleCallRpc(string name, Color tint)
        {
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 5f, name, tint);
            Sfx.Play(Sound.Toll, transform.position + Vector3.up * 3f, 0.8f, 1.2f);
            Gather(1f, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MarkRpc(ulong[] ids, float radius, float seconds, Color tint, string name)
        {
            float until = Time.time + seconds;
            foreach (var id in ids) markViews.Add(new MarkView { Id = id, Until = until, Radius = radius, Tint = tint });
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 5f, name, tint);
            Sfx.Play(Sound.Toll, transform.position + Vector3.up * 3f, 0.8f, 1.4f);
            var me = NetworkPlayer.Local;
            if (me != null && System.Array.IndexOf(ids, me.NetworkObjectId) >= 0) Sfx.Play2D(Sound.Heartbeat, 0.8f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RoleBurstRpc(Vector3 at, float radius, Color tint, float poolSeconds)
        {
            Vfx.Ring(at + Vector3.up * 0.05f, radius, tint, 0.5f);
            Vfx.Embers(at + Vector3.up * 0.4f, 18, tint, 4f, 0.07f, 0.8f);
            Vfx.Flash(at + Vector3.up, tint, 3f, radius + 3f, 0.3f);
            Sfx.Play(Sound.Slam, at, 0.9f, 1.1f);
            if (poolSeconds > 0f) poolViews.Add(new PoolView { At = at, Radius = radius * 0.8f, Until = Time.time + poolSeconds, Tint = tint });
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SoakRpc(Vector3[] spots, float radius, float seconds, byte need, Color tint, string name)
        {
            foreach (var at in spots)
            {
                Telegraph.ShowSafe(at, radius, seconds, null);
                for (int i = 0; i < need; i++)
                {
                    float a = i * Mathf.PI * 2f / need;
                    Vfx.Embers(at + new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)) * 0.9f, 12, tint, 0.8f, 0.07f, seconds);
                }
                Vfx.Flash(at + Vector3.up * 2f, tint, 2f, radius + 3f, seconds);
            }
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 5f, name, tint);
            Sfx.Play(Sound.Toll, transform.position + Vector3.up * 3f, 0.9f, 0.9f);
            UI.Tips.OfferNow("soak", "A GOLD CIRCLE WITH LIGHTS must hold one player per light when it closes, or the whole party is struck.");
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SoakResolveRpc(Vector3 at, float radius, bool held, Color tint)
        {
            Vfx.Ring(at + Vector3.up * 0.05f, radius, held ? new Color(1f, 0.85f, 0.45f) : tint, 0.6f);
            Vfx.Embers(at + Vector3.up * 0.5f, held ? 14 : 30, held ? new Color(1f, 0.85f, 0.45f) : tint, held ? 2f : 6f, 0.07f, 0.9f);
            Sfx.Play(held ? Sound.Block : Sound.Slam, at, 1f, held ? 0.8f : 0.7f);
            if (!held) Sfx.Play2D(Sound.Slam, 0.5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void TetherRpc(ulong a, ulong b, bool near, float range, float seconds, Color tint, string name)
        {
            viewTetherA = a;
            viewTetherB = b;
            viewTetherNear = near;
            viewTetherRange = range;
            viewTetherUntil = Time.time + seconds;
            viewTint = tint;
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 5f, name, tint);
            Sfx.Play(Sound.Chain, transform.position + Vector3.up * 2f, 1f, near ? 0.8f : 1.2f);
            var me = NetworkPlayer.Local;
            if (me != null && (me.NetworkObjectId == a || me.NetworkObjectId == b))
            {
                Sfx.Play2D(Sound.Chain, 0.7f);
                UI.Tips.OfferNow(near ? "tethernear" : "tetherfar", near ? "A BOND JOINS YOU: stay close to the other end, or it tears at you both." : "A BOND JOINS YOU: keep apart from the other end, or it burns you both.");
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void TetherStrainRpc(Vector3 a, Vector3 b, Color tint)
        {
            var mid = (a + b) * 0.5f + Vector3.up * 1.2f;
            Vfx.Embers(mid, 8, tint, 2f, 0.06f, 0.4f);
            Sfx.Play(Sound.Chain, mid, 0.7f, 1.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MoteRpc(int id, Vector3 from, Vector3 to, float delay, Color tint)
        {
            viewTint = tint;
            moteViews[id] = new Mote { Id = id, From = from, To = to, Born = Time.time + delay, Length = Mathf.Max(0.5f, Vector3.Distance(from, to)) };
            Vfx.Ring(from + Vector3.up * 0.05f, 1f, tint, delay);
            Sfx.Play(Sound.Summon, from + Vector3.up, 0.6f, 1.3f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MoteGoneRpc(int id, Vector3 at, bool caught)
        {
            moteViews.Remove(id);
            var c = caught ? new Color(1f, 0.85f, 0.45f) : viewTint;
            Vfx.Embers(at + Vector3.up, caught ? 16 : 8, c, caught ? 3f : 1.5f, 0.06f, 0.6f);
            Sfx.Play(caught ? Sound.Shatter : Sound.Shade, at + Vector3.up, 0.8f, caught ? 1.2f : 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RoleEndRpc()
        {
            markViews.Clear();
            moteViews.Clear();
            viewTetherUntil = 0f;
        }
    }
}
