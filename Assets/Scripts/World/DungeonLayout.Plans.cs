using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.World
{
    public enum LayoutPlan : byte { Catacomb, Cisterns, Procession, Cruciform, Fracture }

    public partial class DungeonLayout
    {
        public LayoutPlan Plan;
        public Room Crossing;
        public Room Antechamber;
        public int Loops;

        private readonly struct PlanRules
        {
            public readonly int Straight, Turn, LoopCount, LoopRooms, ExtraSides, MinSize, MaxSize, MinHeight, MaxHeight;

            public PlanRules(int straight, int turn, int loops, int loopRooms, int extraSides, int minSize, int maxSize, int minHeight, int maxHeight)
            {
                Straight = straight;
                Turn = turn;
                LoopCount = loops;
                LoopRooms = loopRooms;
                ExtraSides = extraSides;
                MinSize = minSize;
                MaxSize = maxSize;
                MinHeight = minHeight;
                MaxHeight = maxHeight;
            }
        }

        public static LayoutPlan PlanFor(int depth) =>
            DungeonDirector.InPit ? LayoutPlan.Fracture : (LayoutPlan)Mathf.Clamp(DungeonDirector.Act(depth), 0, 4);

        private static PlanRules RulesFor(LayoutPlan plan) => plan switch
        {
            LayoutPlan.Catacomb => new PlanRules(1, 2, 1, 3, 1, 16, 26, 6, 7),
            LayoutPlan.Cisterns => new PlanRules(3, 1, 1, 3, 0, 18, 32, 6, 8),
            LayoutPlan.Procession => new PlanRules(14, 1, 0, 0, 1, 22, 32, 7, 9),
            LayoutPlan.Cruciform => new PlanRules(60, 1, 0, 0, 0, 20, 30, 8, 10),
            _ => new PlanRules(1, 2, 2, 2, 0, 14, 34, 6, 9),
        };

        private static int DirTo(Vector2Int from, Vector2Int to)
        {
            var d = to - from;
            for (int i = 0; i < 4; i++) if (Dir[i] == d) return i;
            return -1;
        }

        private static bool OpenCell(Dictionary<Vector2Int, Room> occupied, Vector2Int cell, Vector2Int boss) =>
            !occupied.ContainsKey(cell) && cell != boss && !IsNeighbour(cell, boss);

        private static int AddLoops(DungeonLayout layout, Dictionary<Vector2Int, Room> occupied, List<Room> main, List<Room> hosts, PlanRules rules, System.Random rng)
        {
            int made = 0;
            var boss = layout.BossRoom.Cell;
            for (int tries = 0; tries < 40 && made < rules.LoopCount && main.Count >= 5; tries++)
            {
                int i = 1 + rng.Next(main.Count - 4);
                int j = Mathf.Min(i + 2 + rng.Next(3), main.Count - 2);
                if (j - i < 2) continue;
                var path = Detour(occupied, main[i].Cell, main[j].Cell, boss, rules.LoopRooms, rng);
                if (path == null) continue;
                var previous = main[i];
                foreach (var step in path)
                {
                    var room = AddRoom(layout, occupied, step, RoomKind.Combat, rng, rules);
                    Connect(layout, previous, room, DirTo(previous.Cell, step));
                    hosts.Add(room);
                    previous = room;
                }
                Connect(layout, previous, main[j], DirTo(previous.Cell, main[j].Cell));
                made++;
            }
            return made;
        }

        private static List<Vector2Int> Detour(Dictionary<Vector2Int, Room> occupied, Vector2Int from, Vector2Int to, Vector2Int boss, int maxRooms, System.Random rng)
        {
            var order = new List<int> { 0, 1, 2, 3 };
            for (int k = order.Count - 1; k > 0; k--)
            {
                int s = rng.Next(k + 1);
                (order[k], order[s]) = (order[s], order[k]);
            }
            var back = new Dictionary<Vector2Int, Vector2Int>();
            var steps = new Dictionary<Vector2Int, int>();
            var queue = new Queue<Vector2Int>();
            foreach (int d in order)
            {
                var c = from + Dir[d];
                if (!OpenCell(occupied, c, boss)) continue;
                steps[c] = 1;
                back[c] = from;
                queue.Enqueue(c);
            }
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (IsNeighbour(c, to))
                {
                    var path = new List<Vector2Int>();
                    for (var p = c; p != from; p = back[p]) path.Insert(0, p);
                    return path;
                }
                if (steps[c] >= maxRooms) continue;
                foreach (int d in order)
                {
                    var n = c + Dir[d];
                    if (!OpenCell(occupied, n, boss) || steps.ContainsKey(n)) continue;
                    steps[n] = steps[c] + 1;
                    back[n] = c;
                    queue.Enqueue(n);
                }
            }
            return null;
        }

        private static int AddTransepts(DungeonLayout layout, Dictionary<Vector2Int, Room> occupied, List<Room> main, List<int> inDir, List<Room> hosts, PlanRules rules, System.Random rng)
        {
            int c = main.Count / 2;
            if (c < 2 || c > main.Count - 3) return 0;
            var crossing = main[c];
            layout.Crossing = crossing;
            var boss = layout.BossRoom.Cell;
            int chapels = 0;
            foreach (int turn in new[] { 1, 3 })
            {
                int d = (inDir[c] + turn) % 4;
                var armCell = crossing.Cell + Dir[d];
                if (!OpenCell(occupied, armCell, boss)) continue;
                var arm = AddRoom(layout, occupied, armCell, RoomKind.Combat, rng, rules);
                Connect(layout, crossing, arm, d);
                hosts.Add(arm);
                var chapelCell = armCell + Dir[d];
                if (!OpenCell(occupied, chapelCell, boss)) continue;
                Connect(layout, arm, AddRoom(layout, occupied, chapelCell, RoomKind.Side, rng, rules), d);
                chapels++;
            }
            return chapels;
        }

        private static int AddWings(DungeonLayout layout, Dictionary<Vector2Int, Room> occupied, List<Room> main, List<int> inDir, int wanted, System.Random rng, PlanRules rules)
        {
            var boss = layout.BossRoom.Cell;
            var order = new List<int>();
            for (int i = 1; i < main.Count - 1; i++) order.Add(i);
            for (int k = order.Count - 1; k > 0; k--)
            {
                int s = rng.Next(k + 1);
                (order[k], order[s]) = (order[s], order[k]);
            }
            int added = 0;
            foreach (int i in order)
            {
                if (wanted - added < 2) break;
                int left = (inDir[i] + 1) % 4, right = (inDir[i] + 3) % 4;
                var host = main[i];
                if (host.Doors[left] || host.Doors[right]) continue;
                var a = host.Cell + Dir[left];
                var b = host.Cell + Dir[right];
                if (!OpenCell(occupied, a, boss) || !OpenCell(occupied, b, boss)) continue;
                Connect(layout, host, AddRoom(layout, occupied, a, RoomKind.Side, rng, rules), left);
                Connect(layout, host, AddRoom(layout, occupied, b, RoomKind.Side, rng, rules), right);
                added += 2;
            }
            return added;
        }

        public bool HasLoop()
        {
            int rooms = 0, links = 0;
            foreach (var r in Rooms) if (!r.Under && r.AnnexHost == null) rooms++;
            foreach (var l in Links) if (!Rooms[l.A].Under && !Rooms[l.B].Under && Rooms[l.A].AnnexHost == null && Rooms[l.B].AnnexHost == null) links++;
            return links >= rooms;
        }

        public bool AllReachable()
        {
            var seen = new HashSet<int> { 0 };
            var queue = new Queue<int>();
            queue.Enqueue(0);
            while (queue.Count > 0)
            {
                int at = queue.Dequeue();
                foreach (var l in Links)
                {
                    int other = l.A == at ? l.B : l.B == at ? l.A : -1;
                    if (other >= 0 && seen.Add(other)) queue.Enqueue(other);
                }
            }
            foreach (var r in Rooms) if (r.AnnexHost == null && !r.Under && !seen.Contains(r.Id)) return false;
            return true;
        }

        public int DoorCount(Room r)
        {
            int n = 0;
            for (int s = 0; s < 4; s++) if (r.Doors[s]) n++;
            return n;
        }
    }
}
