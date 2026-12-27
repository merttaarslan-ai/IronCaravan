using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>Starts over. Asks once more first, because the saved game is lost.</summary>
    public sealed class NewGameSign : ArrowSign
    {
        private bool _asked;

        public NewGameSign() : base(T("New game"), true) { clicked += OnClicked; }

        public void Reset()
        {
            _asked = false;
            Caption = T("New game");
            Note = "";
        }

        private void OnClicked()
        {
            if (_asked) { GameDirector.StartNewGame(); return; }
            _asked = true;
            Caption = T("Erase this game?");
            Note = T("Press again to start over");
        }
    }

    /// <summary>The first thing the player sees. The world behind it stands still.</summary>
    public sealed class StartScreen : SignpostScreen
    {
        private readonly ArrowSign _play;
        private readonly NewGameSign _newGame;

        public StartScreen(GameUI ui) : base(ui, "Iron\nCaravan", "game-name")
        {
            _play = Hang(new ArrowSign(T("Play"), false, UI.Resume), "play");
            _newGame = Hang(new NewGameSign());
            Hang(new ArrowSign(T("Settings"), false, () => UI.Open(UI.Settings)));
            Hang(new ArrowSign(T("Quit"), true, UI.Quit));
        }

        public override void Refresh()
        {
            GameSession s = UI.Session;
            bool restored = UI.Director.IsRestored;
            _play.Note = restored ? T("On from {0}, {1} gold", s.StationName(s.Station), s.Gold) : "";
            _newGame.Reset();
            _newGame.Show(restored);
        }
    }

    /// <summary>Esc during the game. Says what leaving now would cost.</summary>
    public sealed class PauseScreen : SignpostScreen
    {
        private readonly ArrowSign _quit;
        private readonly NewGameSign _newGame;

        public PauseScreen(GameUI ui) : base(ui, T("Paused"), "pause-name")
        {
            Hang(new ArrowSign(T("Resume"), false, UI.Resume), "play");
            _newGame = Hang(new NewGameSign());
            Hang(new ArrowSign(T("Settings"), false, () => UI.Open(UI.Settings)));
            Hang(new ArrowSign(T("Standings"), true, () => UI.Open(UI.Standings)));
            _quit = Hang(new ArrowSign(T("Quit"), false, UI.Quit));
        }

        public override void Refresh()
        {
            bool atStation = UI.Session.Journey == null;
            _quit.Caption = atStation ? T("Save and quit") : T("Quit");
            _quit.Note = atStation ? "" : T("This trip is not saved");
            _newGame.Reset();
        }
    }

    /// <summary>What the player may change. Remembered on this computer, not in the saved game.</summary>
    public sealed class SettingsScreen : UIScreen
    {
        private const string MotionKey = "ReducedMotion";

        private readonly Button _window, _motion, _language;

        public static bool ReducedMotion => PlayerPrefs.GetInt(MotionKey, 0) == 1;

        public SettingsScreen(GameUI ui) : base(ui, T("Settings"))
        {
            _window = Ui.Button("", () =>
            {
                Screen.fullScreen = !Screen.fullScreen;
                _window.text = Screen.fullScreen ? T("Window") : T("Full screen"); // takes effect at the end of the frame
            });
            _motion = Ui.Button("", () =>
            {
                PlayerPrefs.SetInt(MotionKey, ReducedMotion ? 0 : 1);
                UI.ApplyMotion();
                Refresh();
            });
            _language = Ui.Button("", UI.SwitchLanguage);
            Root.Add(Ui.Box("task", Ui.Box("grow", Ui.Text("Language / Dil", "strong"), Ui.Text(T("English or Turkish"), "small")), _language));
            Root.Add(Ui.Box("task", Ui.Box("grow", Ui.Text(T("Screen"), "strong"), Ui.Text(T("Fill the screen or play in a window"), "small")), _window));
            Root.Add(Ui.Box("task", Ui.Box("grow", Ui.Text(T("Motion"), "strong"), Ui.Text(T("Signs and numbers move or stand still"), "small")), _motion));
            Root.Add(Ui.Button(T("Back"), UI.Back, "wide"));
        }

        public override void Refresh()
        {
            _window.text = Screen.fullScreen ? T("Full screen") : T("Window");
            _language.text = Language.IsTurkish ? "Türkçe" : "English";
            _motion.text = ReducedMotion ? T("Off") : T("On");
        }
    }
}
