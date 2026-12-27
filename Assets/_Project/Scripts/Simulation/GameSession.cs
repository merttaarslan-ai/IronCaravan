using System;
using IronCaravan.Collections;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Simulation
{
    public struct WagonSpec
    {
        public WagonKind Kind;
        public float Mass;
        public int Capacity;
        public int Price;

        /// <summary>Level 2, level 3 and so on. Null: this wagon cannot be upgraded.</summary>
        public WagonUpgrade[] Upgrades;
    }

    public struct WaveSpec
    {
        /// <summary>Where on the line it waits, 0 to 1. List the waves in this order.</summary>
        public float At;
        public int Riders;
        public int MinConnectedCities;
    }

    public sealed class SessionSetup
    {
        public string[] StationNames;
        public RailGraph Graph;
        public Good[] Goods;
        public WagonSpec Locomotive, Cargo, Armored, Passenger;
        public WaveSpec[] Waves = Array.Empty<WaveSpec>();
        public int StartCargoWagons = 1;
        public FreightSpec[] Freight = Array.Empty<FreightSpec>();

        /// <summary>Per city: the index of the good it pays extra for, or -1.</summary>
        public int[] StationWants;
        public float Spacing = 5f;
        public int StartGold = 300;

        /// <summary>Crates of each good a city has for sale. New ones come when the train is away.</summary>
        public int MarketStock = int.MaxValue;

        /// <summary>The robbery with this number ends the game.</summary>
        public int MaxRobberies = 3;
        public int Seed = 1887;

        /// <summary>Opens when the canyon puzzle is solved.</summary>
        public int CanyonLine;
        public string[] CanyonRows;
        public int CanyonTrackLimit;
    }

    public enum Defeat
    {
        None,
        /// <summary>No wagons left and not enough gold for a new one.</summary>
        Bankrupt,
        /// <summary>The riders got away with wagons too many times.</summary>
        Robbed
    }

    public readonly struct RouteOffer
    {
        public readonly int Station;
        public readonly float ProfitPerKm;
        public RouteOffer(int station, float profitPerKm) { Station = station; ProfitPerKm = profitPerKm; }
    }

    /// <summary>The whole game without Unity: station, journey, market and upgrade phases.</summary>
    public sealed partial class GameSession
    {
        private static readonly string[] PassengerNames =
            { "Alice", "Clara", "Edith", "Frank", "Grace", "Henry", "Louise", "Martin", "Rose", "Walter" };

        private readonly SessionSetup _setup;
        private readonly Random _random;
        private readonly int[,] _prices, _stock;
        private readonly bool[] _rigged;
        private readonly bool[] _connected;
        private readonly RailLine[] _routeBuffer;
        private float _nextPassengerAt;
        private int _nextPassengerId;
        private int _nextWagonId;

        public readonly RailGraph Graph;
        public readonly WeatherMap Weather;
        public readonly RoutePlanner Planner;
        public readonly TrainChain Train;
        public readonly PlatformQueue Platform = new PlatformQueue();
        public readonly VipLine Vips = new VipLine();
        public readonly TelegraphFeed Telegraph = new TelegraphFeed();
        public readonly EventScheduler Scheduler = new EventScheduler();
        public readonly CargoManifest Manifest = new CargoManifest();
        public readonly Leaderboard Leaderboard = new Leaderboard(10000, 1887);
        public readonly CanyonPuzzle Canyon;
        public readonly FreightStop[] FreightStops;
        public readonly FreightDock Dock;

        /// <summary>A new game, or a saved one that passed <see cref="Fits"/>.</summary>
        public GameSession(SessionSetup setup, SavedGame saved = null)
        {
            _setup = setup;
            _random = new Random(saved == null ? setup.Seed : setup.Seed + (int)(saved.Clock * 50f));
            Graph = setup.Graph;
            Weather = new WeatherMap(Graph.LineCount);
            Planner = new RoutePlanner(Graph, Weather);
            Gold = setup.StartGold;
            _prices = new int[Graph.StationCount, setup.Goods.Length];
            _stock = new int[Graph.StationCount, setup.Goods.Length];
            _rigged = new bool[Graph.StationCount];
            _connected = new bool[Graph.StationCount];
            _routeBuffer = new RailLine[Graph.StationCount];

            Train = new TrainChain(MakeWagon(setup.Locomotive, saved?.EngineLevel ?? 1), setup.Spacing);

            FreightStops = Array.ConvertAll(setup.Freight, spec => new FreightStop(spec, _random));
            Dock = new FreightDock(Train);

            Canyon = new CanyonPuzzle(new TrackGrid(setup.CanyonRows, setup.CanyonTrackLimit));
            Graph.Line(setup.CanyonLine).IsOpen = false;

            Scheduler.Fired += OnWorldEvent;
            if (saved == null) StartNew(); else Restore(saved);
            Leaderboard.Update(Gold);
            Telegraph.Send(T("Black Devotion is under steam. Reconnect all {0} cities.", Graph.StationCount));
        }

        private void StartNew()
        {
            for (int i = 0; i < _setup.StartCargoWagons; i++) Train.Insert(Train.Wagons.Tail, MakeWagon(_setup.Cargo));
            Train.Insert(Train.Wagons.Tail, MakeWagon(_setup.Passenger));
            for (int s = 0; s < Graph.StationCount; s++) RollPrices(s);
            ScheduleStorm();
            SchedulePriceRig();
            EnterStation(0);
        }

        public int Gold { get; private set; }
        public float Clock { get; private set; }
        public int Station { get; private set; }
        public Journey Journey { get; private set; }
        public MarketBoard Market { get; private set; }
        public int ConnectedCities { get; private set; }
        public bool IsWon => ConnectedCities == Graph.StationCount;

        /// <summary>Arrivals at a city with wagons still in the hands of the riders.</summary>
        public int Robberies { get; private set; }
        public int MaxRobberies => _setup.MaxRobberies;
        public Defeat Defeat { get; private set; }
        public string StationName(int station) => _setup.StationNames[station];
        public bool IsConnected(int station) => _connected[station];
        public bool IsRigged(int station) => _rigged[station];

        /// <summary>Call at a fixed 50 Hz.</summary>
        public void Step(float deltaTime, DriveInput input)
        {
            if (Defeat != Defeat.None) return;
            Clock += deltaTime;
            Scheduler.Tick(Clock);
            Telegraph.Tick(deltaTime);
            for (int i = 0; i < FreightStops.Length; i++) FreightStops[i].Tick(deltaTime);
            if (Journey != null)
            {
                Journey.NoNewRiders = IsQuiet(Journey.Line, Train.Head.Value.Distance);
                Journey.Step(deltaTime, input);
                if (Journey.IsRewinding) return;
                StepDock(deltaTime, input);
                WatchTheDriver();
            }
            else StepPlatform(deltaTime);
        }

        // ---------- Station ----------

        /// <summary>VIPs first, then the line. False when nobody waits or no seat is free.</summary>
        public bool TryBoard(out Passenger passenger)
        {
            passenger = null;
            Wagon seat = null, best = null; // the best seat is kept for a VIP as long as there is another
            for (var n = Train.Head; n != null; n = n.Next)
            {
                if (!n.Value.HasFreeSeat) continue;
                if (seat == null || n.Value.VipFare < seat.VipFare) seat = n.Value;
                if (best == null || n.Value.VipFare > best.VipFare) best = n.Value;
            }
            if (seat == null) return false;
            if (Vips.TryBoard(out passenger)) seat = best;
            else if (!Platform.TryBoard(out passenger)) return false;
            seat.Passengers++;
            seat.Fares += passenger.IsVip ? passenger.Fare * seat.VipFare : passenger.Fare;
            Learn(GuideStep.Board);
            return true;
        }

        private void StepPlatform(float deltaTime)
        {
            Platform.Tick(deltaTime);
            if (Clock < _nextPassengerAt || Platform.Waiting >= 10) return;
            AddPassenger();
            _nextPassengerAt = Clock + 2f + (float)_random.NextDouble() * 3f;
        }

        private void AddPassenger()
        {
            bool vip = _random.Next(8) == 0;
            string name = PassengerNames[_random.Next(PassengerNames.Length)];
            if (vip)
            {
                int rank = _random.Next(3); // 0 = governor
                string title = rank == 0 ? "Governor " : rank == 1 ? "Judge " : "Doctor ";
                Vips.Arrive(new Passenger(_nextPassengerId++, title + name, 90 - rank * 20, 0f, true), rank);
            }
            else
            {
                float patience = 20f + (float)_random.NextDouble() * 25f;
                Platform.Arrive(new Passenger(_nextPassengerId++, name, 15 + _random.Next(15), patience, false));
            }
        }

        // ---------- Market ----------

        /// <summary>Crates of a good for sale here. O(1).</summary>
        public int StockOf(Good good) => _stock[Station, good.Id];

        /// <summary>Crates that one click would buy: limited by the room of one wagon, the stock and the gold. O(wagons).</summary>
        public int CratesFor(Good good, int gold) => FindWagonFor(good, gold, out _);

        /// <summary>The wagon that takes most of it. Among equals one that is already in use, so an empty one stays free.</summary>
        private int FindWagonFor(Good good, int gold, out Wagon best)
        {
            best = null;
            int most = 0, limit = Math.Min(StockOf(good), gold / Market.PriceOf(good));
            for (var n = Train.Head; n != null; n = n.Next)
            {
                int units = Math.Min(n.Value.RoomFor(good), limit);
                if (units <= 0 || units < most || (units == most && (best.Units > 0 || n.Value.Units == 0))) continue;
                most = units;
                best = n.Value;
            }
            return most;
        }

        /// <summary>Fills one cargo wagon as far as room, stock and gold reach. Returns units bought.</summary>
        public int Buy(Good good)
        {
            int units = FindWagonFor(good, Gold, out Wagon wagon);
            if (units == 0) return 0;
            _stock[Station, good.Id] -= units;
            Gold -= units * Market.PriceOf(good);
            wagon.Load(good, units);
            Manifest.Add(good, units);
            _boughtHere = true;
            Learn(GuideStep.Buy);
            return units;
        }

        /// <summary>Greedy: best value per weight into every free hold.</summary>
        public int AutoLoad()
        {
            int total = 0;
            MarketRow[] rows = Market.BestValueFirst();
            for (int i = 0; i < rows.Length && rows[i].Value > 0f; i++)
                for (int units = Buy(rows[i].Good); units > 0; units = Buy(rows[i].Good)) total += units;
            return total;
        }

        public int SellAll()
        {
            int income = 0;
            for (var n = Train.Head; n != null; n = n.Next)
            {
                income += Sell(n.Value.Cargo, n.Value.Units) + Sell(n.Value.SecondCargo, n.Value.SecondUnits);
                n.Value.Unload();
            }
            if (income > 0) Learn(GuideStep.Sell);
            Gold += income;
            Manifest.Clear();
            Leaderboard.Update(Gold);
            return income;
        }

        private int Sell(Good good, int units)
        {
            if (units == 0) return 0;
            ref int stock = ref _stock[Station, good.Id]; // back on the shelf: a wrong click costs nothing
            stock += Math.Min(units, _setup.MarketStock - stock);
            return units * Market.PriceOf(good);
        }

        /// <summary>The most profitable destinations from here: heap-based partial sort.</summary>
        public RouteOffer[] BestRoutes(int count)
        {
            var offers = new RouteOffer[Graph.StationCount];
            int found = 0;
            for (int s = 0; s < Graph.StationCount; s++)
            {
                float cost = Planner.Cost(Station, s);
                if (s == Station || float.IsPositiveInfinity(cost)) continue;
                float best = 0f;
                for (int g = 0; g < _setup.Goods.Length; g++)
                    best = Math.Max(best, (float)(PriceAt(s, g) - PriceAt(Station, g)) / _setup.Goods[g].Weight);
                offers[found++] = new RouteOffer(s, best / cost * 1000f);
            }
            return TopK.Largest(offers, found, count, o => o.ProfitPerKm);
        }

        private int PriceAt(int station, int good) =>
            _rigged[station] ? _prices[station, good] / 2 : _prices[station, good];

        /// <summary>The good this city pays extra for, or null.</summary>
        public Good WantedAt(int station) =>
            _setup.StationWants == null || _setup.StationWants[station] < 0 ? null : _setup.Goods[_setup.StationWants[station]];

        private void RollPrices(int station)
        {
            Good wanted = WantedAt(station);
            for (int g = 0; g < _setup.Goods.Length; g++)
            {
                Good good = _setup.Goods[g];
                _stock[station, g] = _setup.MarketStock;
                double factor = good == wanted ? 1.3 + _random.NextDouble() * 0.4 : 0.6 + _random.NextDouble() * 0.8;
                _prices[station, g] = Math.Max(1, (int)(good.BasePrice * factor));
            }
        }

        private void RebuildManifest()
        {
            Manifest.Clear();
            for (var n = Train.Head; n != null; n = n.Next)
            {
                if (n.Value.Units > 0) Manifest.Add(n.Value.Cargo, n.Value.Units);
                if (n.Value.SecondUnits > 0) Manifest.Add(n.Value.SecondCargo, n.Value.SecondUnits);
            }
        }

        private void OpenMarket()
        {
            MarketColumn column = Market?.SortedBy ?? MarketColumn.Name;
            bool descending = Market?.Descending ?? false;
            var rows = new MarketRow[_setup.Goods.Length];
            for (int g = 0; g < rows.Length; g++) rows[g] = new MarketRow(_setup.Goods[g], PriceAt(Station, g));
            Market = new MarketBoard(rows);
            Market.SortBy(column, descending);
        }

        // ---------- Upgrade ----------

        public WagonSpec SpecOf(WagonKind kind) =>
            kind == WagonKind.Cargo ? _setup.Cargo
            : kind == WagonKind.Armored ? _setup.Armored
            : kind == WagonKind.Passenger ? _setup.Passenger : _setup.Locomotive;

        public bool TryBuyWagon(WagonKind kind, DLNode<Wagon> after)
        {
            WagonSpec spec = SpecOf(kind);
            if (kind == WagonKind.Locomotive || Train.IsFull || Gold < spec.Price) return false;
            Gold -= spec.Price;
            Train.Insert(after, MakeWagon(spec));
            return true;
        }

        /// <summary>False when the wagon is on its highest level.</summary>
        public bool HasUpgrade(Wagon wagon, out WagonUpgrade upgrade)
        {
            WagonUpgrade[] all = SpecOf(wagon.Kind).Upgrades;
            bool more = all != null && wagon.Level <= all.Length;
            upgrade = more ? all[wagon.Level - 1] : default;
            return more;
        }

        public bool TryUpgrade(Wagon wagon)
        {
            if (Journey != null || !HasUpgrade(wagon, out WagonUpgrade upgrade) || Gold < upgrade.Price) return false;
            Gold -= upgrade.Price;
            wagon.Upgrade(upgrade);
            return true;
        }

        public bool TryOpenCanyon()
        {
            RailLine line = Graph.Line(_setup.CanyonLine);
            if (line.IsOpen || !Canyon.IsSolved()) return false;
            line.IsOpen = true;
            Telegraph.Send(T("The canyon line is open."));
            return true;
        }

        private Wagon MakeWagon(WagonSpec spec, int level = 1)
        {
            var wagon = new Wagon(_nextWagonId++, spec.Kind, spec.Mass, spec.Capacity);
            for (int i = 0; spec.Upgrades != null && i < spec.Upgrades.Length && i < level - 1; i++) wagon.Upgrade(spec.Upgrades[i]);
            return wagon;
        }

        // ---------- World events ----------

        private void ScheduleStorm() => Scheduler.Schedule(
            new WorldEvent(WorldEventKind.StormStart, _random.Next(Graph.LineCount)),
            Clock + 15f + _random.Next(25));

        private void SchedulePriceRig() => Scheduler.Schedule(
            new WorldEvent(WorldEventKind.PriceRigStart, _random.Next(Graph.StationCount)),
            Clock + 40f + _random.Next(40));

        private void OnWorldEvent(WorldEvent e)
        {
            switch (e.Kind)
            {
                case WorldEventKind.StormStart:
                    Weather.SetStorm(e.Place, true);
                    RailLine line = Graph.Line(e.Place);
                    Telegraph.Send(T("Salt storm: {0} - {1}.", StationName(line.A), StationName(line.B)));
                    Scheduler.Schedule(new WorldEvent(WorldEventKind.StormEnd, e.Place), Clock + 45f);
                    break;
                case WorldEventKind.StormEnd:
                    Weather.SetStorm(e.Place, false);
                    ScheduleStorm();
                    break;
                case WorldEventKind.PriceRigStart:
                    _rigged[e.Place] = true;
                    Telegraph.Send(T("The Consortium halved prices in {0}.", StationName(e.Place)));
                    Scheduler.Schedule(new WorldEvent(WorldEventKind.PriceRigEnd, e.Place), Clock + 60f);
                    if (e.Place == Station) OpenMarket();
                    break;
                case WorldEventKind.PriceRigEnd:
                    _rigged[e.Place] = false;
                    SchedulePriceRig();
                    if (e.Place == Station) OpenMarket();
                    break;
            }
        }
    }
}
