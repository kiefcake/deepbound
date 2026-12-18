using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.World
{
    public sealed class OssuaryMaze
    {
        public const float Apron = 5f, MaxCell = 2.7f, WallThickness = 0.45f, WallHeight = 2.6f;

        public readonly DungeonLayout.RoomFrame Frame;
        public readonly int Cols, Rows;
        public readonly float CellAcross, CellBack, BackStart;
        public readonly bool[,] OpenAcross, OpenBack;
        public readonly List<Vector2Int> Solution = new List<Vector2Int>();
        public Vector2Int Heart { get; private set; }

        public Vector2Int Start => new Vector2Int(Cols / 2, 0);
        public Vector3 HeartAt => CellCenter(Heart.x, Heart.y);

        public static OssuaryMaze Of(DungeonLayout.Room room) => new OssuaryMaze(room);

        private OssuaryMaze(DungeonLayout.Room room)
        {
            Frame = new DungeonLayout.RoomFrame(room);
            float width = Frame.HalfAcross * 2f;
            int cols = Mathf.Max(3, Mathf.FloorToInt(width / MaxCell));
            Cols = cols % 2 == 0 ? cols - 1 : cols;
            BackStart = -Frame.HalfBack + Apron;
            float depth = Frame.HalfBack - BackStart;
            Rows = Mathf.Max(2, Mathf.RoundToInt(depth / 3f));
            CellAcross = width / Cols;
            CellBack = depth / Rows;
            OpenAcross = new bool[Cols, Rows];
            OpenBack = new bool[Cols, Rows];
            Carve(new System.Random(room.DecorSeed ^ 0x05e7));
        }

        public Vector3 CellCenter(int c, int r) => Frame.At((c - (Cols - 1) / 2f) * CellAcross, BackStart + (r + 0.5f) * CellBack);

        public bool Open(Vector2Int a, Vector2Int b)
        {
            if (b.x == a.x + 1) return OpenAcross[a.x, a.y];
            if (b.x == a.x - 1) return OpenAcross[b.x, b.y];
            if (b.y == a.y + 1) return OpenBack[a.x, a.y];
            return OpenBack[b.x, b.y];
        }

        private void Link(Vector2Int a, Vector2Int b)
        {
            if (b.x == a.x + 1) OpenAcross[a.x, a.y] = true;
            else if (b.x == a.x - 1) OpenAcross[b.x, b.y] = true;
            else if (b.y == a.y + 1) OpenBack[a.x, a.y] = true;
            else OpenBack[b.x, b.y] = true;
        }

        private void Carve(System.Random rng)
        {
            var parent = new Dictionary<Vector2Int, Vector2Int>();
            var depthOf = new Dictionary<Vector2Int, int>();
            var stack = new Stack<Vector2Int>();
            var start = Start;
            depthOf[start] = 0;
            stack.Push(start);
            var steps = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            var options = new List<Vector2Int>(4);
            var deepest = start;
            while (stack.Count > 0)
            {
                var at = stack.Peek();
                options.Clear();
                foreach (var s in steps)
                {
                    var n = at + s;
                    if (n.x >= 0 && n.x < Cols && n.y >= 0 && n.y < Rows && !depthOf.ContainsKey(n)) options.Add(n);
                }
                if (options.Count == 0) { stack.Pop(); continue; }
                var next = options[rng.Next(options.Count)];
                Link(at, next);
                parent[next] = at;
                depthOf[next] = depthOf[at] + 1;
                if (depthOf[next] > depthOf[deepest]) deepest = next;
                stack.Push(next);
            }
            Heart = deepest;
            for (var c = deepest; ; c = parent[c])
            {
                Solution.Add(c);
                if (c == start) break;
            }
            Solution.Reverse();
        }
    }
}
