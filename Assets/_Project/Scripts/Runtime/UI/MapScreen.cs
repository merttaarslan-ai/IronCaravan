using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>Railway map: storms, the fastest route to a city and the most profitable trips.</summary>
    public sealed class MapScreen : UIScreen
    {
        private const float Width = 860f, Height = 500f, Margin = 90f;

        private static readonly CustomStyleProperty<Color> TrackColor = new CustomStyleProperty<Color>("--map-track"),
            StormColor = new CustomStyleProperty<Color>("--map-storm"), RouteColor = new CustomStyleProperty<Color>("--map-route");

        private readonly VisualElement _map = new VisualElement(), _details = Ui.Box("details");
        private Color _track = Color.black, _storm = Color.yellow, _chosen = Color.blue;
        private readonly Button[] _cities;
        private readonly Vector2[][] _tracks; // the real shape of every line, in map pixels
        private readonly RailLine[] _route;
        private readonly Label _best = Ui.Text("", "note");
        private readonly Button _depart;
        private int _destination = -1;
        private int _routeCount;
        private Vector2 _min, _max;

        public MapScreen(GameUI ui) : base(ui, T("Where to?"), true)
        {
            Root.AddToClassList("wide-board");
            StationDefinition[] stations = ui.Director.Definition.Stations;
            _route = new RailLine[stations.Length];
            _tracks = ProjectTracks(ui.Director.Lines);
            _cities = new Button[stations.Length];

            _map.AddToClassList("map");
            _map.generateVisualContent += DrawLines;
            _map.RegisterCallback<CustomStyleResolvedEvent>(ReadColors);
            for (int i = 0; i < stations.Length; i++)
            {
                int station = i;
                _cities[i] = Ui.Button(stations[i].DisplayName, () => { _destination = station; Refresh(); });
                _cities[i].AddToClassList("city");
                Vector2 at = ToMap(Turn(stations[i].MapPosition));
                _cities[i].style.left = at.x;
                _cities[i].style.top = at.y;
                _map.Add(_cities[i]);
            }
            for (int i = 0; i < ui.Director.FreightStops.Length; i++)
                _map.Add(StopMark(ui.Director.FreightStops[i], ui.Session.FreightStops[i]));
            Root.Add(_map);
            Root.Add(Ui.Box("legend", Legend("route", T("your route")), Legend("storm", T("salt storm, half speed")),
                Legend("closed", T("closed")), Legend("stop", T("loading stop"))));
            Root.Add(_details);
            Root.Add(_best);
            _depart = Ui.Button("", Depart, "primary");
            Root.Add(Ui.Row(_depart, Ui.Button(T("Back"), UI.Back, "quiet")));
        }

        private static VisualElement Legend(string kind, string text)
        {
            VisualElement sample = Ui.Box("sample");
            sample.AddToClassList(kind);
            return Ui.Box("legend-item", sample, Ui.Text(text, "small"));
        }

        private void ReadColors(CustomStyleResolvedEvent e)
        {
            if (e.customStyle.TryGetValue(TrackColor, out Color track)) _track = track;
            if (e.customStyle.TryGetValue(StormColor, out Color storm)) _storm = storm;
            if (e.customStyle.TryGetValue(RouteColor, out Color route)) _chosen = route;
            _map.MarkDirtyRepaint();
        }

        private VisualElement StopMark(FreightStopView view, FreightStop stop)
        {
            view.Line.Path.Sample(view.Line.Path.Length * view.At, false, out UnityEngine.Vector3 p, out _);
            Vector2 at = ToMap(Turn(new Vector2(p.x, p.z)));
            Label mark = Ui.Text(stop.MainProduct.Name, "freight");
            mark.style.left = at.x;
            mark.style.top = at.y;
            mark.pickingMode = PickingMode.Ignore;
            return mark;
        }

        public override Button GuideTarget(GuideStep step) => step == GuideStep.Depart && _depart.enabledSelf ? _depart : null;

        public override void Refresh()
        {
            GameSession s = UI.Session;
            if (_destination == s.Station) _destination = -1;
            if (_destination < 0) _destination = s.NextCity(); // a new player need not know the map
            _routeCount = _destination < 0 ? 0 : s.Planner.Fastest(s.Station, _destination, _route);

            for (int i = 0; i < _cities.Length; i++)
            {
                _cities[i].text = i == s.Station ? T("You are here") : s.StationName(i);
                _cities[i].EnableInClassList("selected", i == _destination);
                _cities[i].EnableInClassList("here", i == s.Station);
                _cities[i].EnableInClassList("end", s.IsConnected(i));
            }

            _details.Clear();
            if (_destination < 0) _details.Add(Ui.Text(T("Click the city you want to go to. Filled names are already connected.")));
            else if (_routeCount <= 0) _details.Add(Ui.Text(T("No open line leads there. Lay the canyon track first: the city before it has the plan.")));
            else DescribeRoute(s);
            _depart.SetEnabled(_routeCount > 0);
            _depart.text = _routeCount > 0 ? T("Depart for {0}", s.StationName(_route[0].OtherEnd(s.Station))) : T("Depart");
            _best.text = DescribeBestRoutes(s);
            _map.MarkDirtyRepaint();
        }

        /// <summary>What the player needs to know before leaving: the way, the stops and the price ahead.</summary>
        private void DescribeRoute(GameSession s)
        {
            string way = "";
            int at = s.Station;
            for (int i = 0; i < _routeCount; i++)
            {
                at = _route[i].OtherEnd(at);
                way += (i > 0 ? T(", then ") : "") + s.StationName(at);
            }
            Fact(T("The way"), way);
            foreach (FreightStop stop in s.FreightStops)
            {
                if (stop.Line != _route[0].Id) continue;
                string products = "";
                for (int p = 0; p < stop.ProductCount; p++)
                    products += (p > 0 ? T(" and ") : "") + Lower(stop.Product(p).Name);
                Fact(stop.Name, T("load {0}, unload {1}", products, Lower(stop.Wanted.Name)));
            }
            Good wanted = s.WantedAt(_destination);
            if (wanted != null) Fact(s.StationName(_destination), T("pays extra for {0}", Lower(wanted.Name)));
            if (s.Weather.IsStormy(_route[0].Id)) Fact(T("Weather"), T("salt storm, the train runs at half speed"));
        }

        private void Fact(string name, string text) =>
            _details.Add(Ui.Box("fact", Ui.Text(name, "strong"), Ui.Text(text, "grow")));

        private static string DescribeBestRoutes(GameSession s)
        {
            RouteOffer[] best = s.BestRoutes(5);
            string text = "";
            for (int i = 0; i < best.Length; i++) text += (i > 0 ? ", " : "") + s.StationName(best[i].Station);
            return T("Best places to sell goods from this market: {0}.", text);
        }

        private void Depart()
        {
            RailLine line = UI.Session.NextLineTo(_destination);
            if (line != null) UI.Director.Depart(line);
        }

        private void DrawLines(MeshGenerationContext context)
        {
            GameSession s = UI.Session;
            Painter2D painter = context.painter2D;
            for (int i = 0; i < s.Graph.LineCount; i++)
            {
                RailLine line = s.Graph.Line(i);
                bool onRoute = false;
                for (int r = 0; r < _routeCount; r++) onRoute |= _route[r] == line;
                if (onRoute) Stroke(painter, line, _chosen, 17f);
                bool storm = s.Weather.IsStormy(i);
                Stroke(painter, line, storm ? _storm : _track, 6f);
            }
        }

        private void Stroke(Painter2D painter, RailLine line, Color color, float width)
        {
            Vector2[] track = _tracks[line.Id];
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            for (int i = 1; i < track.Length; i++)
            {
                if (!line.IsOpen && i % 2 == 0) continue; // closed lines are dotted
                painter.MoveTo(track[i - 1]);
                painter.LineTo(track[i]);
            }
            painter.Stroke();
        }

        private Vector2[][] ProjectTracks(LineView[] lines)
        {
            const int pieces = 40;
            var tracks = new Vector2[lines.Length][];
            _min = Vector2.positiveInfinity;
            _max = Vector2.negativeInfinity;
            for (int i = 0; i < lines.Length; i++)
            {
                tracks[i] = new Vector2[pieces + 1];
                for (int p = 0; p <= pieces; p++)
                {
                    lines[i].Path.Sample(lines[i].Path.Length * p / pieces, false, out Vector3 at, out _);
                    tracks[i][p] = Turn(new Vector2(at.x, at.z));
                    _min = Vector2.Min(_min, tracks[i][p]);
                    _max = Vector2.Max(_max, tracks[i][p]);
                }
            }
            foreach (Vector2[] track in tracks)
                for (int p = 0; p < track.Length; p++) track[p] = ToMap(track[p]);
            return tracks;
        }

        /// <summary>Turned 45 degrees to match the camera.</summary>
        private static Vector2 Turn(Vector2 p) => new Vector2(p.x - p.y, -(p.x + p.y));

        private Vector2 ToMap(Vector2 turned) => new Vector2(
            Mathf.Lerp(Margin, Width - Margin, Mathf.InverseLerp(_min.x, _max.x, turned.x)),
            Mathf.Lerp(Margin * 0.5f, Height - Margin * 0.5f, Mathf.InverseLerp(_min.y, _max.y, turned.y)));
    }
}
