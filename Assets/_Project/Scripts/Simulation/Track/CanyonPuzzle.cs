using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>Connect S to G with a limited number of rails. The check is a BFS: O(cells).</summary>
    public sealed class CanyonPuzzle
    {
        public readonly TrackGrid Grid;
        public readonly TrackEditHistory History = new TrackEditHistory();

        public CanyonPuzzle(TrackGrid grid) { Grid = grid; }

        /// <summary>Lays a rail on an empty cell, lifts it from a laid one.</summary>
        public bool Toggle(int index)
        {
            TrackCell target;
            if (Grid.CanLay(index)) target = TrackCell.Track;
            else if (Grid.CanClear(index)) target = TrackCell.Empty;
            else return false;
            History.Do(new SetCellCommand(Grid, index, target));
            return true;
        }

        public bool IsSolved()
        {
            var visited = new bool[Grid.CellCount];
            var open = new RingQueue<int>(16);
            visited[Grid.StartIndex] = true;
            open.Enqueue(Grid.StartIndex);
            while (open.TryDequeue(out int cell))
            {
                if (cell == Grid.GoalIndex) return true;
                for (int side = 0; side < 4; side++)
                {
                    int next = Grid.Neighbour(cell, side);
                    if (next < 0 || visited[next]) continue;
                    if (Grid[next] != TrackCell.Track && Grid[next] != TrackCell.Goal) continue;
                    visited[next] = true;
                    open.Enqueue(next);
                }
            }
            return false;
        }
    }
}
