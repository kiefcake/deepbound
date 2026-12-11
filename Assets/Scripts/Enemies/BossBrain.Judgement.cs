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
        public const int LatticeMax = 8;

        private sealed class Lattice
        {
            public Vector3 Min;
            public int Cols, Rows;
            public float Cell, At, Damage;
            public ulong Empty;
        }

        private readonly List<Lattice> lattices = new List<Lattice>();

        public int PillarsResolved { get; private set; }

        protected int CastLattice(Vector3 roomCentre, Vector2 roomSize, float cell, float emptyShare, float cast, float tell, float dmg)
        {
            if (!IsServer || cell <= 0f) return 0;
            int cols = Mathf.Clamp(Mathf.FloorToInt(roomSize.x / cell), 1, LatticeMax), rows = Mathf.Clamp(Mathf.FloorToInt(roomSize.y / cell), 1, LatticeMax);
            int n = cols * rows;
            var min = roomCentre - new Vector3(cols * cell / 2f, 0f, rows * cell / 2f);
            ulong empty = 0;
            foreach (var p in Standing())
            {
                int pc = Mathf.Clamp(Mathf.FloorToInt((p.transform.position.x - min.x) / cell), 0, cols - 1);
                int pr = Mathf.Clamp(Mathf.FloorToInt((p.transform.position.z - min.z) / cell), 0, rows - 1);
                var near = new List<int>();
                bool covered = false;
                for (int dr = -1; dr <= 1; dr++)
                    for (int dc = -1; dc <= 1; dc++)
                    {
                        int c = pc + dc, r = pr + dr;
                        if (c < 0 || r < 0 || c >= cols || r >= rows) continue;
                        int i = r * cols + c;
                        if ((empty & (1UL << i)) != 0) covered = true;
                        near.Add(i);
                    }
                if (!covered) empty |= 1UL << near[Random.Range(0, near.Count)];
            }
            int want = Mathf.Clamp(Mathf.RoundToInt(n * emptyShare), 1, n);
            var order = new List<int>(n);
            for (int i = 0; i < n; i++) if ((empty & (1UL << i)) == 0) order.Add(i);
            int have = n - order.Count;
            while (have < want && order.Count > 0)
            {
                int k = Random.Range(0, order.Count);
                empty |= 1UL << order[k];
                order.RemoveAt(k);
                have++;
            }
            float seconds = cast + Tell(tell);
            if (cast > 0f)
            {
                castUntil = Time.time + cast;
                busyUntil = Mathf.Max(busyUntil, castUntil);
                PlayActionRpc(RigAction.Cast, cast);
            }
            lattices.Add(new Lattice { Min = min, Cols = cols, Rows = rows, Cell = cell, Empty = empty, At = Time.time + seconds, Damage = Hit(dmg) });
            LatticeRpc(min, (byte)cols, (byte)rows, cell, empty, seconds);
            return have;
        }

        private void TickLattices()
        {
            for (int k = lattices.Count - 1; k >= 0; k--)
            {
                var l = lattices[k];
                if (Time.time < l.At) continue;
                lattices.RemoveAt(k);
                int pillars = 0;
                for (int i = 0; i < l.Cols * l.Rows; i++) if ((l.Empty & (1UL << i)) == 0) pillars++;
                PillarsResolved += pillars;
                foreach (var p in Standing())
                {
                    var at = p.transform.position;
                    int c = Mathf.FloorToInt((at.x - l.Min.x) / l.Cell), r = Mathf.FloorToInt((at.z - l.Min.z) / l.Cell);
                    if (c < 0 || r < 0 || c >= l.Cols || r >= l.Rows || (l.Empty & (1UL << (r * l.Cols + c))) != 0) continue;
                    var centre = LatticeCentre(l.Min, l.Cols, l.Cell, r * l.Cols + c);
                    var d = at - centre;
                    d.y = 0f;
                    if (d.magnitude > l.Cell / 2f) continue;
                    p.Health.ServerDamage(l.Damage, centre + Vector3.up, NetworkObjectId);
                }
                LatticeFallsRpc(l.Min, (byte)l.Cols, (byte)l.Rows, l.Cell, l.Empty);
            }
        }

        private static Vector3 LatticeCentre(Vector3 min, int cols, float cell, int i) => min + new Vector3((i % cols + 0.5f) * cell, 0f, (i / cols + 0.5f) * cell);

        [Rpc(SendTo.ClientsAndHost)]
        private void LatticeRpc(Vector3 min, byte cols, byte rows, float cell, ulong emptyMask, float seconds)
        {
            for (int i = 0; i < cols * rows; i++)
            {
                var centre = LatticeCentre(min, cols, cell, i);
                if ((emptyMask & (1UL << i)) != 0) Telegraph.ShowSafe(centre, cell * 0.45f, seconds, null);
                else Telegraph.Show(centre, cell / 2f, seconds, null);
            }
            Gather(seconds, 1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LatticeFallsRpc(Vector3 min, byte cols, byte rows, float cell, ulong emptyMask)
        {
            var c = Rig != null ? Rig.GlowColor : new Color(1f, 0.85f, 0.5f);
            for (int i = 0; i < cols * rows; i++)
            {
                if ((emptyMask & (1UL << i)) != 0) continue;
                var centre = Vfx.Floor(LatticeCentre(min, cols, cell, i));
                Vfx.Embers(centre + Vector3.up * 0.4f, 4, c, 3f, 0.06f, 0.5f);
            }
            Sfx.Play(Sound.Slam, min + new Vector3(cols * cell / 2f, 0f, rows * cell / 2f), 1f, 0.8f);
        }

        public enum Decree : byte { BeStill, Begone }

        public const float DecreeWarning = 2.6f, StillSpeed = 1.5f, DecreeCast = 0.9f, DecreeHush = 1f;
        public static readonly Color DecreeColor = new Color(0.55f, 0.75f, 1f);

        private float decreeAt = -1f;
        private Decree decreeKind;

        public int DecreesCast { get; private set; }
        public int DecreesFallen { get; private set; }
        public int LastDecreeStruck { get; private set; }
        protected bool DecreePending => decreeAt > 0f;

        protected void CastDecree(Decree kind, float radius)
        {
            if (!IsServer) return;
            decreeKind = kind;
            float tell = Tell(DecreeWarning);
            decreeAt = Time.time + tell;
            castUntil = Time.time + DecreeCast;
            busyUntil = Mathf.Max(busyUntil, castUntil);
            DecreesCast++;
            if (kind == Decree.BeStill) HushPatterns(decreeAt - DecreeHush, decreeAt);
            PlayActionRpc(RigAction.Cast, DecreeCast);
            DecreeRpc((byte)kind, tell, radius);
            Taunt(kind == Decree.BeStill ? "KNEEL. Not one step in my presence." : "BEGONE from my sight!");
        }

        protected bool CancelDecree()
        {
            if (decreeAt <= 0f) return false;
            decreeAt = -1f;
            return true;
        }

        private void TickDecree()
        {
            if (decreeAt <= 0f || Time.time < decreeAt) return;
            decreeAt = -1f;
            int struck = 0;
            var eye = transform.position + Vector3.up * 2.6f;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                var v = p.ServerVelocity;
                v.y = 0f;
                bool guilty = decreeKind == Decree.BeStill ? v.magnitude > StillSpeed : CombatQuery.ClearLine(eye, p.Health);
                if (!guilty) continue;
                struck++;
                p.Health.ServerDamage(Hit(2f), eye, NetworkObjectId);
                DecreeStrikeRpc(p.transform.position);
            }
            DecreesFallen++;
            LastDecreeStruck = struck;
            DecreeFallsRpc(struck);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DecreeRpc(byte kind, float seconds, float radius)
        {
            if (kind == (byte)Decree.BeStill) UI.GameHud.ShowTitleCard("DECREE: BE STILL", "Stop moving before the crown falls", DecreeColor);
            else UI.GameHud.ShowTitleCard("DECREE: BEGONE", "Get out of his sight: behind a pillar", DecreeColor);
            Sfx.Play(Sound.Toll, transform.position + Vector3.up * 3f, 1f, 0.75f);
            Vfx.Ring(Vfx.Floor(transform.position) + Vector3.up * 0.05f, radius, DecreeColor, seconds);
            Gather(seconds, 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DecreeStrikeRpc(Vector3 at)
        {
            Vfx.Flash(at + Vector3.up * 2f, DecreeColor, 6f, 6f, 0.3f);
            for (int i = 0; i < 4; i++) Vfx.Fireball(at + Vector3.up * (0.4f + i * 0.8f), 0.8f - i * 0.12f, DecreeColor);
            Sfx.Play(Sound.Slam, at, 0.9f, 0.9f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DecreeFallsRpc(int struck) =>
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 4.6f, struck == 0 ? "THE DECREE IS OBEYED" : "DISOBEYED x" + struck, DecreeColor);
    }
}
