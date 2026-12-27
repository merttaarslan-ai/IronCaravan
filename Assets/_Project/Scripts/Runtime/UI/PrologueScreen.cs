using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>One card before a new game: why Black Devotion leaves at all.</summary>
    public sealed class PrologueScreen : UIScreen
    {
        public PrologueScreen(GameUI ui) : base(ui, T("Telegraph"), true)
        {
            Root.AddToClassList("prologue");
            Root.Add(Ui.Text(T("The quake cut six cities apart."), "telling"));
            Root.Add(Ui.Text(T("Black Devotion will bring them back on the line."), "telling"));
            Root.Add(Ui.Button(T("Begin"), UI.Back, "primary"));
        }

        public override void Refresh() { }
    }
}
