using System;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Simulation
{
    /// <summary>One trip: where to, departure, the freight stop on the way, the quiet stretches, arrival.</summary>
    public sealed partial class GameSession
    {
        private const float QuietAroundStop = 90f, QuietBeforeCity = 60f;

        private bool _stopAnnounced;

        /// <summary>
        /// The nearest city that is not connected yet, or -1. When only the canyon is left: the city
        /// where its track begins. O(stations) searches.
        /// </summary>
        public int NextCity()
        {
            int nearest = -1;
            float least = float.PositiveInfinity;
            for (int s = 0; s < Graph.StationCount; s++)
            {
                if (_connected[s]) continue;
                float cost = Planner.Cost(Station, s);
                if (cost >= least) continue;
                least = cost;
                nearest = s;
            }
            if (nearest >= 0 || IsWon) return nearest;
            RailLine canyon = Graph.Line(_setup.CanyonLine);
            int start = _connected[canyon.A] ? canyon.A : canyon.B;
            return start == Station ? -1 : start;
        }

        /// <summary>Every city but the one behind the canyon is connected.</summary>
        public bool OnlyCanyonLeft => ConnectedCities == Graph.StationCount - 1 && !Graph.Line(_setup.CanyonLine).IsOpen;

        /// <summary>First line of the route, or null when there is no way.</summary>
        public RailLine NextLineTo(int destination) =>
            Planner.Fastest(Station, destination, _routeBuffer) > 0 ? _routeBuffer[0] : null;

        public void Depart(RailLine line)
        {
            if (Journey != null) throw new InvalidOperationException("Already on the way.");
            if (Defeat != Defeat.None) throw new InvalidOperationException("The game is over.");
            if (!line.IsOpen || (line.A != Station && line.B != Station))
                throw new ArgumentException("This line does not leave from here.");

            var raid = new BanditRaid(_random);
            foreach (WaveSpec wave in _setup.Waves)
                if (ConnectedCities >= wave.MinConnectedCities)
                    raid.AddWave(new BanditWave(AwayFromStop(line, line.Length * wave.At), wave.Riders));
            raid.WaveStarted += () => Telegraph.Send(T("Riders closing in!"));
            raid.CouplingCut += () => Telegraph.Send(T("Coupling cut! Back up to recouple, or turn back time."));

            Journey = new Journey(line, line.OtherEnd(Station), Train, Weather, raid);
            Journey.Recoupled += () => Telegraph.Send(T("Wagons recoupled."));
            FreightStop stop = Array.Find(FreightStops, f => f.Line == line.Id);
            if (stop == null) Dock.Enter(null, 0f);
            else Dock.Enter(stop, line.Length * (line.A == Station ? stop.At : 1f - stop.At));
            _boughtHere = false;
            Learn(GuideStep.Depart);
            _stopAnnounced = false;
            Platform.Clear();
            Vips.Clear();
        }

        public readonly struct Arrival
        {
            public readonly int Fares, LostWagons;
            public Arrival(int fares, int lostWagons) { Fares = fares; LostWagons = lostWagons; }
        }

        /// <summary>Ends the trip: passengers pay, and wagons left on the line are gone.</summary>
        public Arrival Arrive()
        {
            if (Journey == null || !Journey.HasArrived) throw new InvalidOperationException("Not there yet.");
            int station = Journey.Destination;
            Journey = null;

            int lost = Train.Detached.Count;
            Train.Detached.Clear();

            int fares = 0;
            for (var n = Train.Head; n != null; n = n.Next)
            {
                fares += n.Value.Fares;
                n.Value.Fares = 0;
                n.Value.Passengers = 0;
            }
            RebuildManifest();
            Gold += fares;
            // The city ahead keeps the prices the map promised. Everywhere else they move on.
            for (int s = 0; s < Graph.StationCount; s++)
                if (s != station) RollPrices(s);
            EnterStation(station);
            Leaderboard.Update(Gold);
            if (lost > 0)
            {
                Robberies++;
                Telegraph.Send(T("Robbed of {0} wagon(s). Robbery {1} of {2}.", lost, Robberies, MaxRobberies));
            }
            Defeat = FindDefeat();
            return new Arrival(fares, lost);
        }

        /// <summary>A won game cannot be lost any more: the player may keep trading.</summary>
        private Defeat FindDefeat()
        {
            if (IsWon) return Defeat.None;
            if (Robberies >= MaxRobberies) return Defeat.Robbed;
            int cheapest = Math.Min(_setup.Cargo.Price, _setup.Passenger.Price);
            return Train.Wagons.Count == 1 && Gold < cheapest ? Defeat.Bankrupt : Defeat.None;
        }

        private void EnterStation(int station)
        {
            Station = station;
            if (!_connected[station])
            {
                _connected[station] = true;
                ConnectedCities++;
                Telegraph.Send(T("{0} is connected. {1} of {2}.", StationName(station), ConnectedCities, Graph.StationCount));
                if (IsWon) Telegraph.Send(T("Every city is back on the line!"));
            }
            OpenMarket();
            for (int i = 0; i < 4; i++) AddPassenger();
            _nextPassengerAt = Clock + 2f;
        }

        private void StepDock(float deltaTime, DriveInput input)
        {
            int change = Dock.Step(deltaTime, input, Journey.Motor.Speed, Gold);
            if (change != 0)
            {
                Gold += change;
                RebuildManifest();
            }
            if (_stopAnnounced || Dock.State != DockState.Approaching) return;
            _stopAnnounced = true;
            Telegraph.Send(T("{0} ahead. Brake to load {1}.", Dock.Stop.Name, Phrases.Lower(Dock.Stop.MainProduct.Name)));
        }

        /// <summary>Metres from here to the freight stop of a line, or -1. O(stops).</summary>
        private float StopOn(RailLine line)
        {
            foreach (FreightStop stop in FreightStops)
                if (stop.Line == line.Id) return line.Length * (line.A == Station ? stop.At : 1f - stop.At);
            return -1f;
        }

        /// <summary>A wave that would come while the player loads comes a little earlier or later instead.</summary>
        private float AwayFromStop(RailLine line, float at)
        {
            float stop = StopOn(line);
            if (stop < 0f || Math.Abs(at - stop) >= QuietAroundStop + 5f) return at;
            return at <= stop ? stop - QuietAroundStop - 5f : stop + QuietAroundStop + 5f;
        }

        /// <summary>Riders leave the train alone at the freight stop and at the end of the line.</summary>
        private bool IsQuiet(RailLine line, float head)
        {
            float stop = StopOn(line);
            return head > line.Length - QuietBeforeCity || (stop >= 0f && Math.Abs(head - stop) < QuietAroundStop);
        }
    }
}
