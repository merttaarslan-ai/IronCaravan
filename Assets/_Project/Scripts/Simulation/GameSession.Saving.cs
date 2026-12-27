using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>
    /// Saving and restoring. Only at a station: there are no riders, no broken train and no
    /// Time Compass to store. Waiting passengers are not kept, a restored platform fills up again.
    /// Both ways O(stations x goods + wagons + events log events).
    /// </summary>
    public sealed partial class GameSession
    {
        public bool CanSave => Journey == null && Defeat == Defeat.None;

        public SavedGame Save()
        {
            if (!CanSave) throw new InvalidOperationException("The game can only be saved at a station.");
            int goods = _setup.Goods.Length;
            var saved = new SavedGame
            {
                Version = SavedGame.CurrentVersion,
                Gold = Gold,
                Station = Station,
                Robberies = Robberies,
                EngineLevel = Train.Head.Value.Level,
                Clock = Clock,
                CanyonOpen = Graph.Line(_setup.CanyonLine).IsOpen,
                CanyonTracks = new int[Canyon.Grid.TrackCount],
                Connected = (bool[])_connected.Clone(),
                Rigged = (bool[])_rigged.Clone(),
                Stormy = new bool[Graph.LineCount],
                Prices = new int[Graph.StationCount * goods],
                Stock = new int[Graph.StationCount * goods],
                Wagons = new SavedGame.SavedWagon[Train.Wagons.Count - 1],
                Events = Array.ConvertAll(Scheduler.Waiting(), e =>
                    new SavedGame.SavedEvent { Kind = e.Event.Kind, Place = e.Event.Place, Time = e.Time }),
                Stops = Array.ConvertAll(FreightStops, stop => new SavedGame.SavedStop { Waiting = stop.Save() }),
                BoughtHere = _boughtHere,
                Learned = _learned
            };
            for (int i = 0, t = 0; i < Canyon.Grid.CellCount; i++)
                if (Canyon.Grid[i] == TrackCell.Track) saved.CanyonTracks[t++] = i;
            for (int l = 0; l < saved.Stormy.Length; l++) saved.Stormy[l] = Weather.IsStormy(l);
            for (int p = 0; p < saved.Prices.Length; p++)
            {
                saved.Prices[p] = _prices[p / goods, p % goods];
                saved.Stock[p] = _stock[p / goods, p % goods];
            }
            int w = 0;
            for (DLNode<Wagon> n = Train.Head.Next; n != null; n = n.Next)
                saved.Wagons[w++] = new SavedGame.SavedWagon
                {
                    Kind = n.Value.Kind,
                    Good = n.Value.Units > 0 ? n.Value.Cargo.Id : -1,
                    Units = n.Value.Units,
                    Passengers = n.Value.Passengers,
                    Fares = n.Value.Fares,
                    Level = n.Value.Level,
                    SecondGood = n.Value.SecondUnits > 0 ? n.Value.SecondCargo.Id : -1,
                    SecondUnits = n.Value.SecondUnits
                };
            return saved;
        }

        /// <summary>False for a file from another version or a game with other cities, goods or lines.</summary>
        public static bool Fits(SessionSetup setup, SavedGame saved)
        {
            int stations = setup.Graph.StationCount, goods = setup.Goods.Length;
            if (saved == null || saved.Version != SavedGame.CurrentVersion) return false;
            if (saved.Station < 0 || saved.Station >= stations) return false;
            if (saved.Connected?.Length != stations || saved.Rigged?.Length != stations) return false;
            if (saved.Stormy?.Length != setup.Graph.LineCount || saved.Prices?.Length != stations * goods) return false;
            if (saved.CanyonTracks == null || saved.Events == null || saved.Stops?.Length != setup.Freight.Length) return false;
            if (saved.Wagons == null || saved.Wagons.Length >= TrainChain.MaxWagons) return false;
            foreach (SavedGame.SavedWagon wagon in saved.Wagons)
                if (wagon.Good >= goods || wagon.SecondGood >= goods) return false;
            for (int i = 0; i < saved.Stops.Length; i++)
                if (saved.Stops[i].Waiting?.Length != setup.Freight[i].Products.Length) return false;
            return true;
        }

        private void Restore(SavedGame saved)
        {
            Gold = saved.Gold;
            _learned = saved.Learned;
            _boughtHere = saved.BoughtHere;
            Robberies = saved.Robberies;
            Clock = saved.Clock;
            Graph.Line(_setup.CanyonLine).IsOpen = saved.CanyonOpen;
            foreach (int cell in saved.CanyonTracks) Canyon.Grid.Set(cell, TrackCell.Track);
            for (int l = 0; l < saved.Stormy.Length; l++) Weather.SetStorm(l, saved.Stormy[l]);
            for (int p = 0; p < saved.Prices.Length; p++)
            {
                _prices[p / _setup.Goods.Length, p % _setup.Goods.Length] = saved.Prices[p];
                _stock[p / _setup.Goods.Length, p % _setup.Goods.Length] =
                    saved.Stock?.Length == saved.Prices.Length ? saved.Stock[p] : _setup.MarketStock;
            }
            for (int s = 0; s < _connected.Length; s++)
            {
                _rigged[s] = saved.Rigged[s];
                _connected[s] = saved.Connected[s];
                if (_connected[s]) ConnectedCities++;
            }
            foreach (SavedGame.SavedWagon w in saved.Wagons)
            {
                Wagon wagon = MakeWagon(SpecOf(w.Kind), w.Level);
                if (w.Units > 0) wagon.Load(_setup.Goods[w.Good], w.Units);
                if (w.SecondUnits > 0) wagon.Load(_setup.Goods[w.SecondGood], w.SecondUnits);
                wagon.Passengers = w.Passengers;
                wagon.Fares = w.Fares;
                Train.Insert(Train.Wagons.Tail, wagon);
            }
            foreach (SavedGame.SavedEvent e in saved.Events) Scheduler.Schedule(new WorldEvent(e.Kind, e.Place), e.Time);
            for (int i = 0; i < FreightStops.Length; i++) FreightStops[i].Restore(saved.Stops[i].Waiting);
            RebuildManifest();
            EnterStation(saved.Station);
        }
    }
}
