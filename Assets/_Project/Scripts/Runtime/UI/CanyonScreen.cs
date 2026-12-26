using IronCaravan.Simulation;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>Track editor for the canyon puzzle, with undo and redo.</summary>
    public sealed class CanyonScreen : UIScreen
    {
        private readonly Button[] _cells;
        private readonly Label _status = Ui.Text("");
        private readonly Button _undo, _redo, _open;

        public CanyonScreen(GameUI ui) : base(ui, T("Canyon track"), true)
        {
            TrackGrid grid = ui.Session.Canyon.Grid;
            Root.Add(Ui.Text(T("Connect S to G. Click an empty cell to lay a rail, click a rail to lift it."), "note"));
            _cells = new Button[grid.CellCount];
            for (int y = 0; y < grid.Height; y++)
            {
                VisualElement row = Ui.Row();
                for (int x = 0; x < grid.Width; x++)
                {
                    int index = y * grid.Width + x;
                    _cells[index] = Ui.Button("", () => { UI.Session.Canyon.Toggle(index); Refresh(); });
                    _cells[index].AddToClassList("cell");
                    row.Add(_cells[index]);
                }
                Root.Add(row);
            }
            Root.Add(_status);
            _undo = Ui.Button(T("Undo (Ctrl+Z)"), OnUndo);
            _redo = Ui.Button(T("Redo (Ctrl+Y)"), OnRedo);
            _open = Ui.Button(T("Open the line"), OpenLine, "primary");
            Root.Add(Ui.Row(_undo, _redo));
            Root.Add(Ui.Row(_open, Ui.Button(T("Back"), UI.Back)));
        }

        public override void OnUndo() { UI.Session.Canyon.History.Undo(); Refresh(); }
        public override void OnRedo() { UI.Session.Canyon.History.Redo(); Refresh(); }

        public override void Refresh()
        {
            CanyonPuzzle puzzle = UI.Session.Canyon;
            for (int i = 0; i < _cells.Length; i++)
            {
                TrackCell cell = puzzle.Grid[i];
                _cells[i].text = cell == TrackCell.Start ? "S" : cell == TrackCell.Goal ? "G" : "";
                _cells[i].EnableInClassList("rock", cell == TrackCell.Rock);
                _cells[i].EnableInClassList("track", cell == TrackCell.Track);
                _cells[i].EnableInClassList("end", cell == TrackCell.Start || cell == TrackCell.Goal);
            }
            bool solved = puzzle.IsSolved();
            _status.text = T("{0} of {1} rails used.", puzzle.Grid.TrackCount, puzzle.Grid.TrackLimit) +
                           (solved ? " " + T("The track is connected.") : "");
            _undo.SetEnabled(puzzle.History.UndoCount > 0);
            _redo.SetEnabled(puzzle.History.RedoCount > 0);
            _open.SetEnabled(solved);
        }

        private void OpenLine()
        {
            if (!UI.Session.TryOpenCanyon()) return;
            UI.Back();
            UI.Director.NotifyChanged();
        }
    }
}
