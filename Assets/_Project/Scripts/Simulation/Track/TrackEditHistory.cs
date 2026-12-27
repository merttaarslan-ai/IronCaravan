using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public interface IEditorCommand
    {
        void Execute();
        void Undo();
    }

    /// <summary>Changes one cell and remembers what was there.</summary>
    public sealed class SetCellCommand : IEditorCommand
    {
        private readonly TrackGrid _grid;
        private readonly int _index;
        private readonly TrackCell _before, _after;

        public SetCellCommand(TrackGrid grid, int index, TrackCell after)
        {
            _grid = grid;
            _index = index;
            _before = grid[index];
            _after = after;
        }

        public void Execute() => _grid.Set(_index, _after);
        public void Undo() => _grid.Set(_index, _before);
    }

    /// <summary>Undo and redo on two stacks. Every operation is amortized O(1); Do also clears redo.</summary>
    public sealed class TrackEditHistory
    {
        private readonly ArrayStack<IEditorCommand> _undo = new ArrayStack<IEditorCommand>(64);
        private readonly ArrayStack<IEditorCommand> _redo = new ArrayStack<IEditorCommand>(64);

        public int UndoCount => _undo.Count;
        public int RedoCount => _redo.Count;

        public void Do(IEditorCommand command)
        {
            command.Execute();
            _undo.Push(command);
            _redo.Clear(); // a new branch began
        }

        public bool Undo()
        {
            if (!_undo.TryPop(out IEditorCommand command)) return false;
            command.Undo();
            _redo.Push(command);
            return true;
        }

        public bool Redo()
        {
            if (!_redo.TryPop(out IEditorCommand command)) return false;
            command.Execute();
            _undo.Push(command);
            return true;
        }
    }
}
