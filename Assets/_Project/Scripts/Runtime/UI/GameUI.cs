using IronCaravan.Collections;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>Owns the HUD and the menu screens, and routes Back, undo and redo to them.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameUI : MonoBehaviour
    {
        [SerializeField] private GameDirector director;
        [SerializeField] private StyleSheet styles;
        [SerializeField] private InputAction back;

        private readonly UIScreenStack _screens = new UIScreenStack();
        private HudView _hud;
        private GuideArrow _guide;
        private StationScreen _station;
        private EndScreen _end;
        private StartScreen _start;
        private PauseScreen _pause;
        private PrologueScreen _prologue;
        private bool _winShown;
        private GameSession.Arrival _arrival;
        private UIScreen[] _all;
        private VisualElement _root, _fade;

        public GameDirector Director => director;
        public GameSession Session => director.Session;
        /// <summary>What the last trip brought and cost.</summary>
        public string ArrivalNote =>
            (_arrival.Fares > 0 ? T("Passengers paid {0} gold.", _arrival.Fares) : "") +
            (_arrival.LostWagons > 0 ? " " + T("The riders kept {0} of your wagons.", _arrival.LostWagons) : "");

        public UIScreen Map { get; private set; }
        public UIScreen Market { get; private set; }
        public UIScreen Workshop { get; private set; }
        public UIScreen Canyon { get; private set; }
        public UIScreen Standings { get; private set; }
        public UIScreen Settings { get; private set; }

        private void OnEnable()
        {
            back.Enable();
            director.Changed += Refresh;
            director.Departed += OnDeparted;
            director.Arrived += OnArrived;
        }

        private void OnDisable()
        {
            back.Disable();
            director.Changed -= Refresh;
            director.Departed -= OnDeparted;
            director.Arrived -= OnArrived;
        }

        private void OnDestroy() => _hud?.Dispose();

        private void Start()
        {
            VisualElement root = _root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(styles);
            root.AddToClassList("root");
            root.pickingMode = PickingMode.Ignore;

            Build();
            _winShown = Session.IsWon;
            Open(_station);
            if (!director.IsRestored) Open(_prologue);
            director.SetPaused(!director.IsFresh);
            if (!director.IsFresh) Open(_start);
            ShowStatus();
        }

        /// <summary>All pages in the language of the moment.</summary>
        private void Build()
        {
            VisualElement root = _root;
            _hud = new HudView(director, root, Pause);
            root.Add((_station = new StationScreen(this)).Root);
            root.Add((Map = new MapScreen(this)).Root);
            root.Add((Market = new MarketScreen(this)).Root);
            root.Add((Workshop = new WorkshopScreen(this)).Root);
            root.Add((Canyon = new CanyonScreen(this)).Root);
            root.Add((Standings = new StandingsScreen(this)).Root);
            root.Add((Settings = new SettingsScreen(this)).Root);
            root.Add((_prologue = new PrologueScreen(this)).Root);
            root.Add((_end = new EndScreen(this)).Root);
            root.Add((_start = new StartScreen(this)).Root);
            root.Add((_pause = new PauseScreen(this)).Root);
            root.Add(_guide = new GuideArrow(this, FindFirstObjectByType<TrainFollowView>()));
            _fade = new VisualElement { pickingMode = PickingMode.Ignore };
            _fade.AddToClassList("fade");
            root.Add(_fade);
            _all = new[] { _station, Map, Market, Workshop, Canyon, Standings, Settings, _prologue, _end, _start, _pause };
            ApplyMotion();
        }

        /// <summary>Texts are written once, when a page is built. So the pages are built again and the open ones opened again.</summary>
        public void SwitchLanguage()
        {
            Language.Choose(!Language.IsTurkish, director.Definition);
            _root.schedule.Execute(() => // after the click: it comes from a button that is about to go
            {
                var open = new ArrayStack<int>(_all.Length);
                for (; _screens.Top != null; _screens.Close()) open.Push(System.Array.IndexOf(_all, _screens.Top));
                _hud.Dispose();
                _root.Clear();
                Build();
                while (open.TryPop(out int page)) Open(_all[page]);
                ShowStatus();
            });
        }

        private void Update()
        {
            if (back.WasPressedThisFrame()) Back();
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.ctrlKey.isPressed && _screens.Top != null)
            {
                if (keyboard.zKey.wasPressedThisFrame) _screens.Top.OnUndo();
                if (keyboard.yKey.wasPressedThisFrame) _screens.Top.OnRedo();
            }
            _hud.SetVisible(!director.IsPaused && Session.Defeat == Defeat.None);
            _hud.RefreshDrive();
        }

        /// <summary>After the train and the camera have moved.</summary>
        private void LateUpdate() => _guide.Refresh(_screens.Top);

        public GuideStep GuideShown => _guide.Step;
        public VisualElement DockRow(int product) => _hud.DockRow(product);

        public void Open(UIScreen screen) => _screens.Push(screen);

        /// <summary>Esc: one screen back, and from the last one into the pause menu or out of it.</summary>
        public void Back()
        {
            if (_screens.Top == _pause) Resume();
            else if (_screens.Top != _start && !_screens.Back()) Pause();
        }

        public void Pause()
        {
            if (director.IsPaused || Session.Defeat != Defeat.None) return;
            director.SetPaused(true);
            Open(_pause);
        }

        /// <summary>Leaves the start menu or the pause menu.</summary>
        public void Resume()
        {
            if (!director.IsPaused) return;
            _screens.Close();
            director.SetPaused(false);
        }

        /// <summary>The director saves when the application closes.</summary>
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Refresh()
        {
            if (_hud == null) return; // before Start
            _screens.Top?.Refresh();
            ShowStatus();
        }

        /// <summary>The signs take the colour of the city the train stands in or is heading for.</summary>
        private void ShowStatus()
        {
            int city = Session.Journey?.Destination ?? Session.Station;
            for (int i = 0; i < Session.Graph.StationCount; i++) _root.EnableInClassList("city-" + i, i == city);
            _hud.RefreshStatus();
        }

        public void ApplyMotion() => _root.EnableInClassList("still", SettingsScreen.ReducedMotion);

        private void OnDeparted()
        {
            _screens.Clear();
            ShowStatus();
            if (!director.TurnedAround) return;
            // The train was turned in the yard: cover the jump, then let the picture come back.
            _fade.AddToClassList("covered");
            _fade.schedule.Execute(() => _fade.RemoveFromClassList("covered")).ExecuteLater(120);
        }

        private void OnArrived(GameSession.Arrival arrival)
        {
            _arrival = arrival;
            if (Session.Defeat != Defeat.None)
            {
                Open(_end); // alone on the stack: Back has nowhere to go
                return;
            }
            Open(_station);
            if (!Session.IsWon || _winShown) return;
            _winShown = true;
            Open(_end);
        }
    }
}
