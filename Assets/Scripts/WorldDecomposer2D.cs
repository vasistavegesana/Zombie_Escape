using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// Samples the 2D world into weighted navigation cells. Solid scenery is
    /// impassable; cells near scenery remain walkable but receive a higher cost.
    /// </summary>
    public class WorldDecomposer2D : MonoBehaviour
    {
        [SerializeField] private Vector2 worldMin = new Vector2(-13f, -7f);
        [SerializeField] private Vector2 worldSize = new Vector2(26f, 14f);
        [SerializeField] private float nodeSize = 0.5f;
        [SerializeField] private float agentClearance = 0.38f;
        [SerializeField] private float edgePenalty = 4f;

        private float[,] terrainCosts;
        private int rows;
        private int columns;
        private bool rebuildRequested;

        public float NodeSize => nodeSize;
        public int Rows => rows;
        public int Columns => columns;

        public void Configure(Vector2 minimum, Vector2 size, float cellSize)
        {
            worldMin = minimum;
            worldSize = size;
            nodeSize = Mathf.Max(0.1f, cellSize);
            Rebuild();
        }

        /// <summary>Re-sample after creating, moving, or removing solid scenery.</summary>
        public void Rebuild()
        {
            rebuildRequested = false;
            Physics2D.SyncTransforms();
            columns = Mathf.Max(1, Mathf.FloorToInt(worldSize.x / nodeSize));
            rows = Mathf.Max(1, Mathf.FloorToInt(worldSize.y / nodeSize));
            terrainCosts = new float[rows, columns];

            // 2D equivalent of sampling downward: query the center of each cell.
            // Expanding the query by the agent's clearance keeps paths wide enough
            // for the zombie collider to pass through.
            Vector2 solidQuerySize = Vector2.one * Mathf.Max(0.05f, nodeSize - 0.04f + agentClearance);
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    Vector2 center = CellCenter(row, column);
                    terrainCosts[row, column] = HasSolidObstacle(center, solidQuerySize)
                        ? float.PositiveInfinity
                        : 0f;
                }
            }

            // Penalize cells close to obstacles so A* favors roomier routes while
            // still allowing a narrow route when it is the only viable one.
            float clearanceRadius = nodeSize * 2.5f;
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    if (float.IsPositiveInfinity(terrainCosts[row, column])) continue;

                    Vector2 center = CellCenter(row, column);
                    Collider2D[] nearby = Physics2D.OverlapCircleAll(center, clearanceRadius);
                    float penalty = 0f;
                    foreach (Collider2D collider in nearby)
                    {
                        if (!IsNavigationObstacle(collider)) continue;
                        Vector2 closest = collider.ClosestPoint(center);
                        float distance = Vector2.Distance(center, closest);
                        float proximity = Mathf.Clamp01(1f - distance / clearanceRadius);
                        penalty = Mathf.Max(penalty, proximity * edgePenalty);
                    }
                    terrainCosts[row, column] += penalty;
                }
            }
        }

        /// <summary>Queue a resample for LateUpdate, safe to call from physics callbacks.</summary>
        public void RequestRebuild()
        {
            rebuildRequested = true;
        }

        private void LateUpdate()
        {
            if (rebuildRequested) Rebuild();
        }

        public bool FindPath(Vector2 start, Vector2 goal, out List<Vector2> path, float clearanceWeight = 1f)
        {
            path = null;
            if (terrainCosts == null || rows == 0 || columns == 0) return false;

            if (!TryGetNearestWalkableCell(start, out Vector2Int startCell) ||
                !TryGetNearestWalkableCell(goal, out Vector2Int goalCell)) return false;

            float[,] gScore = new float[rows, columns];
            Vector2Int[,] parent = new Vector2Int[rows, columns];
            bool[,] closed = new bool[rows, columns];
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    gScore[row, column] = float.PositiveInfinity;
                    parent[row, column] = new Vector2Int(-1, -1);
                }
            }

            MinHeap open = new MinHeap();
            gScore[startCell.x, startCell.y] = 0f;
            open.Push(new SearchNode(startCell, 0f, Heuristic(startCell, goalCell)));

            while (open.Count > 0)
            {
                SearchNode current = open.Pop();
                Vector2Int cell = current.Cell;
                if (closed[cell.x, cell.y] || current.G > gScore[cell.x, cell.y]) continue;

                if (cell == goalCell)
                {
                    path = ReconstructPath(parent, startCell, goalCell);
                    return true;
                }

                closed[cell.x, cell.y] = true;
                for (int rowOffset = -1; rowOffset <= 1; rowOffset++)
                {
                    for (int columnOffset = -1; columnOffset <= 1; columnOffset++)
                    {
                        if (rowOffset == 0 && columnOffset == 0) continue;
                        int nextRow = cell.x + rowOffset;
                        int nextColumn = cell.y + columnOffset;
                        if (!IsWalkable(nextRow, nextColumn) || closed[nextRow, nextColumn]) continue;

                        bool diagonal = rowOffset != 0 && columnOffset != 0;
                        // Prevent diagonal movement through the corner of a wall.
                        if (diagonal && (!IsWalkable(cell.x + rowOffset, cell.y) ||
                                         !IsWalkable(cell.x, cell.y + columnOffset))) continue;

                        float stepCost = diagonal ? 14f : 10f;
                        float tentativeG = gScore[cell.x, cell.y] + stepCost +
                            terrainCosts[nextRow, nextColumn] * 10f * clearanceWeight;
                        if (tentativeG >= gScore[nextRow, nextColumn]) continue;

                        Vector2Int next = new Vector2Int(nextRow, nextColumn);
                        gScore[nextRow, nextColumn] = tentativeG;
                        parent[nextRow, nextColumn] = cell;
                        open.Push(new SearchNode(next, tentativeG, Heuristic(next, goalCell)));
                    }
                }
            }

            return false;
        }

        public Vector2 CellCenter(Vector2Int cell) => CellCenter(cell.x, cell.y);

        public Vector2Int GetCell(Vector2 position)
        {
            int column = Mathf.Clamp(Mathf.FloorToInt((position.x - worldMin.x) / nodeSize), 0, columns - 1);
            int row = Mathf.Clamp(Mathf.FloorToInt((position.y - worldMin.y) / nodeSize), 0, rows - 1);
            return new Vector2Int(row, column);
        }

        private Vector2 CellCenter(int row, int column)
        {
            return worldMin + new Vector2((column + 0.5f) * nodeSize, (row + 0.5f) * nodeSize);
        }

        private bool TryGetNearestWalkableCell(Vector2 position, out Vector2Int result)
        {
            int column = Mathf.Clamp(Mathf.FloorToInt((position.x - worldMin.x) / nodeSize), 0, columns - 1);
            int row = Mathf.Clamp(Mathf.FloorToInt((position.y - worldMin.y) / nodeSize), 0, rows - 1);
            if (IsWalkable(row, column))
            {
                result = new Vector2Int(row, column);
                return true;
            }

            int maxRadius = Mathf.Max(rows, columns);
            for (int radius = 1; radius <= maxRadius; radius++)
            {
                for (int r = row - radius; r <= row + radius; r++)
                {
                    for (int c = column - radius; c <= column + radius; c++)
                    {
                        if (Mathf.Abs(r - row) != radius && Mathf.Abs(c - column) != radius) continue;
                        if (!IsWalkable(r, c)) continue;
                        result = new Vector2Int(r, c);
                        return true;
                    }
                }
            }

            result = default;
            return false;
        }

        private bool IsWalkable(int row, int column)
        {
            return row >= 0 && row < rows && column >= 0 && column < columns &&
                   !float.IsPositiveInfinity(terrainCosts[row, column]);
        }

        private bool HasSolidObstacle(Vector2 center, Vector2 size)
        {
            foreach (Collider2D collider in Physics2D.OverlapBoxAll(center, size, 0f))
            {
                if (IsNavigationObstacle(collider)) return true;
            }
            return false;
        }

        internal static bool HasClearLine(Vector2 from, Vector2 to)
        {
            foreach (RaycastHit2D hit in Physics2D.LinecastAll(from, to))
                if (IsNavigationObstacle(hit.collider)) return false;
            return true;
        }

        private static bool IsNavigationObstacle(Collider2D collider)
        {
            if (collider == null || collider.isTrigger) return false;
            if (collider.GetComponentInParent<PlayerController2D>() != null ||
                collider.GetComponentInParent<ZombieController2D>() != null ||
                collider.GetComponentInParent<Pickup2D>() != null) return false;
            return true;
        }

        private float Heuristic(Vector2Int from, Vector2Int to)
        {
            int dx = Mathf.Abs(from.y - to.y);
            int dy = Mathf.Abs(from.x - to.x);
            int diagonal = Mathf.Min(dx, dy);
            int straight = Mathf.Max(dx, dy) - diagonal;
            // Octile distance stays admissible with 10/14 cardinal/diagonal costs.
            return diagonal * 14f + straight * 10f;
        }

        private List<Vector2> ReconstructPath(Vector2Int[,] parent, Vector2Int start, Vector2Int goal)
        {
            List<Vector2> reversed = new List<Vector2>();
            Vector2Int current = goal;
            reversed.Add(CellCenter(current));
            while (current != start)
            {
                current = parent[current.x, current.y];
                if (current.x < 0) return null;
                reversed.Add(CellCenter(current));
            }
            reversed.Reverse();
            return reversed;
        }

        private struct SearchNode
        {
            public Vector2Int Cell;
            public float G;
            public float H;
            public float F => G + H;

            public SearchNode(Vector2Int cell, float g, float h)
            {
                Cell = cell;
                G = g;
                H = h;
            }
        }

        private class MinHeap
        {
            private readonly List<SearchNode> items = new List<SearchNode>();
            public int Count => items.Count;

            public void Push(SearchNode node)
            {
                items.Add(node);
                int index = items.Count - 1;
                while (index > 0)
                {
                    int parentIndex = (index - 1) / 2;
                    if (Compare(items[parentIndex], items[index]) <= 0) break;
                    Swap(index, parentIndex);
                    index = parentIndex;
                }
            }

            public SearchNode Pop()
            {
                SearchNode best = items[0];
                int last = items.Count - 1;
                items[0] = items[last];
                items.RemoveAt(last);
                int index = 0;
                while (true)
                {
                    int left = index * 2 + 1;
                    int right = left + 1;
                    int smallest = index;
                    if (left < items.Count && Compare(items[left], items[smallest]) < 0) smallest = left;
                    if (right < items.Count && Compare(items[right], items[smallest]) < 0) smallest = right;
                    if (smallest == index) break;
                    Swap(index, smallest);
                    index = smallest;
                }
                return best;
            }

            private int Compare(SearchNode a, SearchNode b)
            {
                int f = a.F.CompareTo(b.F);
                return f != 0 ? f : a.H.CompareTo(b.H);
            }

            private void Swap(int a, int b)
            {
                SearchNode temporary = items[a];
                items[a] = items[b];
                items[b] = temporary;
            }
        }
    }
}
