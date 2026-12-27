using System;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>Bridge between Unity and the GameSession: builds it, feeds input, steps it.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameDirector : MonoBehaviour
    {
        [SerializeField] private GameDefinition definition;
        [SerializeField] private LineView[] lines;
        [SerializeField] private FreightStopView[] freightStops;
        [SerializeField] private InputAction throttle;
        [SerializeField] private InputAction brake;
        [SerializeField] private InputAction rewind;
        [SerializeField] private InputAction loadFirst;
        [SerializeField] private InputAction loadSecond;
        [SerializeField] private InputAction unload;

        private static bool s_startFresh;

        private DriveInput _input;
        private bool _playing;
        private int _seenWaiting = -1;

        public GameDefinition Definition => definition;
        public GameSession Session { get; private set; }

        /// <summary>The line the train stands or rides on, and whether it runs from B to A.</summary>
        public LineView CurrentLine { get; private set; }
        public LineView[] Lines => lines;
        public FreightStopView[] FreightStops => freightStops;
        public bool IsReversed { get; private set; }

        /// <summary>The last departure went back the way the train had come from.</summary>
        public bool TurnedAround { get; private set; }

        /// <summary>The game was read from the save file.</summary>
        public bool IsRestored { get; private set; }

        /// <summary>The player asked for a new game, so the start menu is not needed again.</summary>
        public bool IsFresh { get; private set; }
        public bool IsPaused { get; private set; }

        public event Action Departed;
        public event Action<GameSession.Arrival> Arrived;

        /// <summary>Something the station screens show has changed.</summary>
        public event Action Changed;

        private void Awake()
        {
            IsFresh = s_startFresh;
            s_startFresh = false;
            Language.Load(definition);
            SessionSetup setup = MakeSetup();
            SavedGame saved = IsFresh ? null : SaveFile.Read();
            IsRestored = GameSession.Fits(setup, saved);
            Session = new GameSession(setup, IsRestored ? saved : null);
            Session.Scheduler.Fired += _ => Changed?.Invoke();
            RailLine line = FirstOpenLine();
            CurrentLine = lines[line.Id];
            IsReversed = line.B == Session.Station;
            Session.Train.PlaceHead(0f);
        }

        private void OnDestroy() => Time.timeScale = 1f; // it outlives the scene

        private void OnApplicationQuit() => Save();

        /// <summary>The train waits at the start of a line that leaves from here.</summary>
        private RailLine FirstOpenLine()
        {
            foreach (RailLine line in Session.Graph.LinesAt(Session.Station))
                if (line.IsOpen) return line;
            throw new InvalidOperationException("No open line at " + Session.StationName(Session.Station) + ".");
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (!paused) _playing = true;
        }

        /// <summary>Loads the scene again. The old save stays until the new game writes its own.</summary>
        public static void StartNewGame()
        {
            s_startFresh = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void Save()
        {
            if (_playing && Session.CanSave) SaveFile.Write(Session.Save());
        }

        private void OnEnable()
        {
            throttle.Enable();
            brake.Enable();
            rewind.Enable();
            loadFirst.Enable();
            loadSecond.Enable();
            unload.Enable();
        }

        private void OnDisable()
        {
            throttle.Disable();
            brake.Disable();
            rewind.Disable();
            loadFirst.Disable();
            loadSecond.Disable();
            unload.Disable();
        }

        private void Update()
        {
            _input.Throttle = throttle.ReadValue<float>();
            _input.Brake = brake.IsPressed();
            _input.Rewind = rewind.IsPressed();
            _input.LoadProduct = loadFirst.IsPressed() ? 1 : loadSecond.IsPressed() ? 2 : 0;
            _input.Unload = unload.IsPressed();
        }

        private void FixedUpdate()
        {
            Session.Step(Time.fixedDeltaTime, _input);

            if (Session.Journey != null)
            {
                if (!Session.Journey.HasArrived) return;
                GameSession.Arrival arrival = Session.Arrive();
                if (_playing && Session.Defeat != Defeat.None) SaveFile.Delete();
                else Save();
                Arrived?.Invoke(arrival);
                NotifyChanged();
                return;
            }

            int waiting = Session.Platform.Waiting + Session.Vips.Waiting;
            if (waiting != _seenWaiting) NotifyChanged();
        }

        public void Depart(RailLine line)
        {
            Save();
            CurrentLine.Path.Sample(Session.Train.Head.Value.Distance, IsReversed, out _, out Vector3 before);
            IsReversed = line.B == Session.Station;
            CurrentLine = lines[line.Id];
            CurrentLine.Path.Sample(0f, IsReversed, out _, out Vector3 after);
            TurnedAround = Vector3.Dot(before, after) < 0f;
            Session.Depart(line);
            Departed?.Invoke();
        }

        /// <summary>Screens call this after they changed the session.</summary>
        public void NotifyChanged()
        {
            _seenWaiting = Session.Platform.Waiting + Session.Vips.Waiting;
            Changed?.Invoke();
        }

        private SessionSetup MakeSetup()
        {
            int canyon = -1;
            var railLines = new RailLine[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                railLines[i] = new RailLine(i, lines[i].StationA, lines[i].StationB, lines[i].Path.Length);
                if (lines[i].IsCanyon) canyon = i;
            }

            Good[] goods = MakeGoods();
            return new SessionSetup
            {
                StationNames = Array.ConvertAll(definition.Stations, s => s.DisplayName),
                Graph = new RailGraph(definition.Stations.Length, railLines),
                Goods = goods,
                StationWants = Array.ConvertAll(definition.Stations, s => Array.IndexOf(definition.Goods, s.Wanted)),
                Freight = Array.ConvertAll(freightStops, f =>
                    f.Definition.ToSpec(Array.IndexOf(lines, f.Line), f.At, definition.Goods, goods)),
                Locomotive = definition.Locomotive.ToSpec(),
                Cargo = definition.Cargo.ToSpec(),
                Armored = definition.Armored.ToSpec(),
                Passenger = definition.Passenger.ToSpec(),
                Waves = Array.ConvertAll(definition.Waves, w => w.ToSpec()),
                Spacing = definition.WagonSpacing,
                StartCargoWagons = definition.StartCargoWagons,
                StartGold = definition.StartGold,
                MarketStock = definition.MarketStock,
                MaxRobberies = definition.MaxRobberies,
                Seed = definition.Seed,
                CanyonLine = canyon,
                CanyonRows = definition.CanyonRows,
                CanyonTrackLimit = definition.CanyonTrackLimit
            };
        }

        private Good[] MakeGoods()
        {
            var goods = new Good[definition.Goods.Length];
            for (int i = 0; i < goods.Length; i++) goods[i] = definition.Goods[i].ToGood(i);
            return goods;
        }
    }
}
