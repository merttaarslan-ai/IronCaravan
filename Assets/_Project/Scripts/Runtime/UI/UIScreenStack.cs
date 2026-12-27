using IronCaravan.Collections;
using IronCaravan.Simulation;
using UnityEngine.UIElements;

namespace IronCaravan.Runtime
{
    /// <summary>One menu page. Build the elements once, fill them in Refresh.</summary>
    public abstract class UIScreen
    {
        protected readonly GameUI UI;
        public readonly VisualElement Root;

        /// <summary>An empty page, for screens that are not a sign board.</summary>
        protected UIScreen(GameUI ui) : this(ui, new VisualElement()) { }

        /// <summary>A sign board. With a sheet, everything below the title stands on a light ground.</summary>
        protected UIScreen(GameUI ui, string title, bool sheet = false) : this(ui, new SignBoard())
        {
            Root.Add(Ui.Text(title, "title"));
            if (sheet) ((SignBoard)Root).AddSheet();
            Root.EnableInClassList("with-sheet", sheet);
        }

        private UIScreen(GameUI ui, VisualElement root)
        {
            UI = ui;
            Root = root;
            Root.AddToClassList("screen");
            Root.style.display = DisplayStyle.None;
        }

        public abstract void Refresh();
        /// <summary>The button of this page that does the step, or null.</summary>
        public virtual Button GuideTarget(GuideStep step) => null;
        public virtual void OnUndo() { }
        public virtual void OnRedo() { }
    }

    /// <summary>Back always returns to the previous screen. Push, Back: O(1).</summary>
    public sealed class UIScreenStack
    {
        private readonly ArrayStack<UIScreen> _screens = new ArrayStack<UIScreen>(8);

        public UIScreen Top => _screens.TryPeek(out UIScreen top) ? top : null;

        public void Push(UIScreen screen)
        {
            SetVisible(Top, false);
            _screens.Push(screen);
            screen.Refresh();
            SetVisible(screen, true);
        }

        /// <summary>The first screen stays: there is nothing behind it.</summary>
        public bool Back()
        {
            if (_screens.Count < 2) return false;
            Close();
            return true;
        }

        /// <summary>Takes the top screen away, even the last one: on the way there is none.</summary>
        public void Close()
        {
            if (!_screens.TryPop(out UIScreen closed)) return;
            SetVisible(closed, false);
            Top?.Refresh();
            SetVisible(Top, true);
        }

        public void Clear()
        {
            SetVisible(Top, false);
            _screens.Clear();
        }

        private static void SetVisible(UIScreen screen, bool visible)
        {
            if (screen == null) return;
            screen.Root.Show(visible);
            // The class comes a moment later, so the style sheet can move the screen into place.
            screen.Root.RemoveFromClassList("in");
            if (visible) screen.Root.schedule.Execute(() => screen.Root.AddToClassList("in")).ExecuteLater(16);
        }
    }
}
