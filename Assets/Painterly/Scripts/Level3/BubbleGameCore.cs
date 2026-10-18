using System;
using System.Collections.Generic;

namespace Echoes.Painterly.Level3
{
    public enum BubbleColor
    {
        None = 0,
        Blue = 1,
        Red = 2,
        Yellow = 3,
        Green = 4,
        Purple = 5
    }

    public struct GridPos : IEquatable<GridPos>
    {
        public int Row;
        public int Col;

        public GridPos(int row, int col)
        {
            Row = row;
            Col = col;
        }

        public bool Equals(GridPos other) => Row == other.Row && Col == other.Col;
        public override bool Equals(object obj) => obj is GridPos other && Equals(other);
        public override int GetHashCode() => (Row * 397) ^ Col;
        public override string ToString() => $"({Row}, {Col})";
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);
    }

    /// <summary>
    /// Pure C# Bubble Shooter core engine with zero UnityEngine dependency.
    /// Handles hex grid topology, match-3+ cluster detection, ceiling orphan detection,
    /// row pushing with parity preservation, and danger line penalties.
    /// </summary>
    public class BubbleGameCore
    {
        public const int DefaultEvenCols = 8;
        public const int DefaultOddCols = 7;
        public const int DefaultMaxRows = 14;
        public const int DefaultDangerRow = 11;

        private readonly int _evenCols;
        private readonly int _oddCols;
        private readonly int _maxRows;
        private readonly int _dangerRow;
        private readonly Random _random;

        // Grid storage: [row, col]
        private readonly BubbleColor[,] _grid;
        private int _topRowParity; // Toggled on row push to preserve horizontal offset parity

        public int MaxRows => _maxRows;
        public int DangerRow => _dangerRow;
        public int PoppedBubbleCount { get; private set; }
        public int TargetPopCount { get; set; }
        public bool IsDangerLineTriggered { get; private set; }

        public event Action<int> OnBubblesPopped;
        public event Action OnDangerPenalty;
        public event Action OnGameWon;

        public BubbleGameCore(
            int evenCols = DefaultEvenCols,
            int oddCols = DefaultOddCols,
            int maxRows = DefaultMaxRows,
            int dangerRow = DefaultDangerRow,
            int seed = 0)
        {
            _evenCols = evenCols;
            _oddCols = oddCols;
            _maxRows = maxRows;
            _dangerRow = dangerRow;
            _random = seed != 0 ? new Random(seed) : new Random(Guid.NewGuid().GetHashCode());
            _grid = new BubbleColor[_maxRows, Math.Max(_evenCols, _oddCols)];
            _topRowParity = 0;
        }

        /// <summary>
        /// Returns whether row is treated as even or odd in the hex offset pattern.
        /// </summary>
        public bool IsRowOffset(int row)
        {
            return (row + _topRowParity) % 2 != 0;
        }

        /// <summary>
        /// Returns number of valid columns for a given row.
        /// </summary>
        public int GetColumnCount(int row)
        {
            return IsRowOffset(row) ? _oddCols : _evenCols;
        }

        public bool IsValidPos(int row, int col)
        {
            if (row < 0 || row >= _maxRows) return false;
            int maxCol = GetColumnCount(row);
            return col >= 0 && col < maxCol;
        }

        public bool IsValidPos(GridPos pos) => IsValidPos(pos.Row, pos.Col);

        public BubbleColor GetBubble(int row, int col)
        {
            if (!IsValidPos(row, col)) return BubbleColor.None;
            return _grid[row, col];
        }

        public BubbleColor GetBubble(GridPos pos) => GetBubble(pos.Row, pos.Col);

        public void SetBubble(int row, int col, BubbleColor color)
        {
            if (IsValidPos(row, col))
            {
                _grid[row, col] = color;
            }
        }

        public void SetBubble(GridPos pos, BubbleColor color) => SetBubble(pos.Row, pos.Col, color);

        public int TotalBubblesRemaining
        {
            get
            {
                int count = 0;
                for (int r = 0; r < _maxRows; r++)
                {
                    int cols = GetColumnCount(r);
                    for (int c = 0; c < cols; c++)
                    {
                        if (_grid[r, c] != BubbleColor.None) count++;
                    }
                }
                return count;
            }
        }

        public bool IsWon
        {
            get
            {
                // Level completes ONLY when ALL bubbles on the board are cleared!
                return TotalBubblesRemaining == 0;
            }
        }

        /// <summary>
        /// Generates initial board with populated starting rows (3 rows = 50% more balls).
        /// </summary>
        public void InitializeBoard(int startingRows = 3)
        {
            ClearGrid();
            _topRowParity = 0;
            PoppedBubbleCount = 0;

            for (int r = 0; r < startingRows && r < _maxRows; r++)
            {
                int cols = GetColumnCount(r);
                for (int c = 0; c < cols; c++)
                {
                    _grid[r, c] = GetRandomColor();
                }
            }
        }

        public void ClearGrid()
        {
            for (int r = 0; r < _maxRows; r++)
            {
                int cols = Math.Max(_evenCols, _oddCols);
                for (int c = 0; c < cols; c++)
                {
                    _grid[r, c] = BubbleColor.None;
                }
            }
        }

        public BubbleColor GetRandomColor()
        {
            // Pick from 3 bright primary colors (Blue, Red, Yellow) for a streamlined, fun, and easy-to-complete puzzle
            return (BubbleColor)_random.Next(1, 4);
        }

        /// <summary>
        /// Gets active colors currently present on the board.
        /// </summary>
        public List<BubbleColor> GetColorsOnBoard()
        {
            var colors = new HashSet<BubbleColor>();
            for (int r = 0; r < _maxRows; r++)
            {
                int cols = GetColumnCount(r);
                for (int c = 0; c < cols; c++)
                {
                    BubbleColor col = _grid[r, c];
                    if (col != BubbleColor.None) colors.Add(col);
                }
            }
            return new List<BubbleColor>(colors);
        }

        /// <summary>
        /// Returns the 6 adjacent hex neighbors for a grid position.
        /// </summary>
        public List<GridPos> GetNeighbors(int row, int col)
        {
            var list = new List<GridPos>(6);
            if (!IsValidPos(row, col)) return list;

            bool isOffset = IsRowOffset(row);

            // Left and Right
            AddIfValid(list, row, col - 1);
            AddIfValid(list, row, col + 1);

            if (!isOffset) // Even row (not offset)
            {
                AddIfValid(list, row - 1, col - 1); // Top-left
                AddIfValid(list, row - 1, col);     // Top-right
                AddIfValid(list, row + 1, col - 1); // Bottom-left
                AddIfValid(list, row + 1, col);     // Bottom-right
            }
            else // Odd row (offset)
            {
                AddIfValid(list, row - 1, col);     // Top-left
                AddIfValid(list, row - 1, col + 1); // Top-right
                AddIfValid(list, row + 1, col);     // Bottom-left
                AddIfValid(list, row + 1, col + 1); // Bottom-right
            }

            return list;
        }

        public List<GridPos> GetNeighbors(GridPos pos) => GetNeighbors(pos.Row, pos.Col);

        private void AddIfValid(List<GridPos> list, int row, int col)
        {
            if (IsValidPos(row, col))
            {
                list.Add(new GridPos(row, col));
            }
        }

        /// <summary>
        /// Attempts to place a bubble at (row, col).
        /// If successful, checks for matches (>= 3 same color) and ceiling orphan bubbles.
        /// Returns true if placed.
        /// </summary>
        public bool TryPlaceBubble(
            int row,
            int col,
            BubbleColor color,
            out List<GridPos> matched,
            out List<GridPos> dropped)
        {
            matched = new List<GridPos>();
            dropped = new List<GridPos>();

            if (!IsValidPos(row, col) || color == BubbleColor.None) return false;
            if (_grid[row, col] != BubbleColor.None) return false;

            _grid[row, col] = color;

            // Find matching cluster
            var cluster = FindMatchingCluster(row, col, color);
            if (cluster.Count >= 3)
            {
                foreach (var pos in cluster)
                {
                    _grid[pos.Row, pos.Col] = BubbleColor.None;
                }
                matched.AddRange(cluster);
                PoppedBubbleCount += cluster.Count;

                // Bubbles in air without supporting ceiling connection fall and disappear!
                var orphans = FindOrphans();
                foreach (var pos in orphans)
                {
                    _grid[pos.Row, pos.Col] = BubbleColor.None;
                }
                dropped.AddRange(orphans);
                PoppedBubbleCount += orphans.Count;

                int totalPopped = cluster.Count + orphans.Count;
                OnBubblesPopped?.Invoke(totalPopped);
            }

            // Check danger line
            CheckDangerLine();

            if (IsWon)
            {
                OnGameWon?.Invoke();
            }

            return true;
        }

        /// <summary>
        /// Breadth-first search for connected bubbles of identical color.
        /// </summary>
        public List<GridPos> FindMatchingCluster(int startRow, int startCol, BubbleColor color)
        {
            var result = new List<GridPos>();
            if (!IsValidPos(startRow, startCol) || color == BubbleColor.None) return result;

            var visited = new bool[_maxRows, Math.Max(_evenCols, _oddCols)];
            var queue = new Queue<GridPos>();

            GridPos start = new GridPos(startRow, startCol);
            queue.Enqueue(start);
            visited[start.Row, start.Col] = true;

            while (queue.Count > 0)
            {
                GridPos curr = queue.Dequeue();
                if (_grid[curr.Row, curr.Col] == color)
                {
                    result.Add(curr);

                    foreach (GridPos n in GetNeighbors(curr))
                    {
                        if (!visited[n.Row, n.Col] && _grid[n.Row, n.Col] == color)
                        {
                            visited[n.Row, n.Col] = true;
                            queue.Enqueue(n);
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Finds all bubbles that are disconnected from the ceiling (row == 0).
        /// </summary>
        public List<GridPos> FindOrphans()
        {
            var connectedToCeiling = new bool[_maxRows, Math.Max(_evenCols, _oddCols)];
            var queue = new Queue<GridPos>();

            // Enqueue all bubbles currently occupying row 0
            int row0Cols = GetColumnCount(0);
            for (int c = 0; c < row0Cols; c++)
            {
                if (_grid[0, c] != BubbleColor.None)
                {
                    connectedToCeiling[0, c] = true;
                    queue.Enqueue(new GridPos(0, c));
                }
            }

            // Flood-fill connectivity from ceiling down
            while (queue.Count > 0)
            {
                GridPos curr = queue.Dequeue();
                foreach (GridPos n in GetNeighbors(curr))
                {
                    if (!connectedToCeiling[n.Row, n.Col] && _grid[n.Row, n.Col] != BubbleColor.None)
                    {
                        connectedToCeiling[n.Row, n.Col] = true;
                        queue.Enqueue(n);
                    }
                }
            }

            // Any non-empty cell not connected to ceiling is an orphan
            var orphans = new List<GridPos>();
            for (int r = 0; r < _maxRows; r++)
            {
                int cols = GetColumnCount(r);
                for (int c = 0; c < cols; c++)
                {
                    if (_grid[r, c] != BubbleColor.None && !connectedToCeiling[r, c])
                    {
                        orphans.Add(new GridPos(r, c));
                    }
                }
            }

            return orphans;
        }

        /// <summary>
        /// Pushes a new row down at the top (row 0), shifting all rows down by 1.
        /// </summary>
        public void PushRow(BubbleColor[] customRow = null)
        {
            // Shift rows down from bottom to top
            for (int r = _maxRows - 1; r > 0; r--)
            {
                int targetCols = GetColumnCount(r);
                int srcCols = GetColumnCount(r - 1);
                int copyCols = Math.Min(targetCols, srcCols);

                for (int c = 0; c < copyCols; c++)
                {
                    _grid[r, c] = _grid[r - 1, c];
                }
                for (int c = copyCols; c < targetCols; c++)
                {
                    _grid[r, c] = BubbleColor.None;
                }
            }

            // Toggle top parity so newly inserted row has correct alternating hex offset
            _topRowParity = 1 - _topRowParity;

            // Fill row 0 with new bubbles
            int newCols = GetColumnCount(0);
            for (int c = 0; c < newCols; c++)
            {
                if (customRow != null && c < customRow.Length)
                {
                    _grid[0, c] = customRow[c];
                }
                else
                {
                    _grid[0, c] = GetRandomColor();
                }
            }

            CheckDangerLine();
        }

        /// <summary>
        /// Checks if bubbles have reached or passed DangerRow.
        /// If reached, Ari takes damage, screen shakes, and the bottom 3 occupied rows are cleared.
        /// </summary>
        public bool CheckDangerLine()
        {
            bool breach = false;
            for (int r = _dangerRow; r < _maxRows; r++)
            {
                int cols = GetColumnCount(r);
                for (int c = 0; c < cols; c++)
                {
                    if (_grid[r, c] != BubbleColor.None)
                    {
                        breach = true;
                        break;
                    }
                }
                if (breach) break;
            }

            if (breach)
            {
                IsDangerLineTriggered = true;
                ClearBottomRows(3);
                OnDangerPenalty?.Invoke();
                return true;
            }

            IsDangerLineTriggered = false;
            return false;
        }

        /// <summary>
        /// Clears the bottom N rows of the grid (used on danger penalty to prevent instant fail).
        /// </summary>
        public void ClearBottomRows(int count = 3)
        {
            // Find highest row index with bubbles
            int lowestOccupiedRow = -1;
            for (int r = _maxRows - 1; r >= 0; r--)
            {
                int cols = GetColumnCount(r);
                for (int c = 0; c < cols; c++)
                {
                    if (_grid[r, c] != BubbleColor.None)
                    {
                        lowestOccupiedRow = r;
                        break;
                    }
                }
                if (lowestOccupiedRow != -1) break;
            }

            if (lowestOccupiedRow == -1) return;

            int startClear = Math.Max(0, lowestOccupiedRow - count + 1);
            for (int r = startClear; r <= lowestOccupiedRow && r < _maxRows; r++)
            {
                int cols = GetColumnCount(r);
                for (int c = 0; c < cols; c++)
                {
                    _grid[r, c] = BubbleColor.None;
                }
            }
        }
    }
}
