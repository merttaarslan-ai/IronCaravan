using UnityEngine;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// The ticket of the trip: ink for the way covered, dots for the way to go, and a hole for every
    /// place behind the train. Rewinding fills the hole again. Runs every frame without allocating:
    /// the numbers it shows are written once, before the first trip.
    /// </summary>
    public sealed class TripTicket : VisualElement
    {
        private const float Line = 8f, Shadow = 10f, Notch = 30f, StubLeft = 210f, StubRight = 210f;

        private const int LowestSpeed = -200, Speeds = 600, Distances = 1200;
        private static readonly string[] SpeedText = Numbers(LowestSpeed, Speeds, ""), KmText = Numbers(0, Distances, " km");

        private static readonly CustomStyleProperty<Color> PaperColor = new CustomStyleProperty<Color>("--ticket-paper"),
            InkColor = new CustomStyleProperty<Color>("--ticket-ink");

        private readonly Label _speed = Ui.Text("0", "ticket-number"), _km = Ui.Text("", "km");
        private readonly VisualElement _track = Ui.Box("ticket-track"), _covered = Ui.Box("covered-way"), _runner = Ui.Box("runner");
        private readonly VisualElement _charge = Ui.Box("charge-fill"), _rewind;
        private readonly Hole _from = new Hole(), _stop = new Hole(), _to = new Hole();
        private Color _paper = Color.yellow, _ink = Color.black;
        private float _stopAt, _shownProgress = -1f, _shownWidth, _shownCharge = -1f;
        private int _shownSpeed, _shownKm = -1;
        private bool _hasStop, _rewinding;

        private sealed class Hole : VisualElement
        {
            public readonly Label Name = Ui.Text("", "hole-name");
            private bool _punched;

            public Hole()
            {
                AddToClassList("hole");
                Add(Ui.Box("chad"));
                Add(Name);
            }

            public bool Punched
            {
                get => _punched;
                set
                {
                    if (value == _punched) return;
                    _punched = value;
                    EnableInClassList("punched", value);
                }
            }
        }

        public TripTicket()
        {
            AddToClassList("ticket");
            Add(Ui.Box("stub", _speed, Ui.Text(T("km/h"), "ticket-small")));
            _rewind = Ui.Box("stub", Ui.Text("R", "ticket-number"), Ui.Text(T("rewind"), "ticket-small"), Ui.Box("charge", _charge));
            _rewind.AddToClassList("right");
            Add(_rewind);

            _stop.Name.AddToClassList("stop");
            _to.style.left = Length.Percent(100f);
            _runner.usageHints = _covered.usageHints = UsageHints.DynamicTransform;
            _runner.Add(Ui.Box("runner-train"));
            _runner.Add(Ui.Box("km-tag", Ui.Box("km-tip"), _km));
            foreach (VisualElement part in new[] { _covered, _from, _stop, _to, _runner }) _track.Add(part);
            Add(_track);
            _from.Punched = true;

            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(ReadColors);
        }

        /// <summary>Called once when the train leaves. A trip without a stop has <paramref name="stop"/> null.</summary>
        public void Begin(string from, string to, string stop, float stopAt)
        {
            _from.Name.text = from;
            _to.Name.text = to;
            _stop.Punched = _to.Punched = false;
            _hasStop = stop != null;
            _stop.Show(_hasStop);
            if (_hasStop)
            {
                _stop.Name.text = stop;
                _stopAt = stopAt;
                _stop.style.left = Length.Percent(stopAt * 100f);
            }
            _shownProgress = -1f;
            _shownKm = -1;
        }

        public void Refresh(float progress, float length, int speed, float charge, bool rewinding)
        {
            float width = _track.layout.width;
            if (width > 0f && (Mathf.Abs(progress - _shownProgress) > 0.0003f || width != _shownWidth))
            {
                _shownProgress = progress;
                _shownWidth = width;
                _runner.style.translate = new Translate(width * progress, 0f);
                _covered.style.scale = new Scale(new Vector2(progress, 1f));
            }
            _stop.Punched = _hasStop && progress > _stopAt;
            _to.Punched = progress >= 1f;

            int km = (int)(progress * length); // one metre of the model world is one kilometre on the ticket
            if (km != _shownKm)
            {
                _shownKm = km;
                _km.text = KmText[Mathf.Clamp(km, 0, Distances - 1)];
            }
            if (speed != _shownSpeed)
            {
                _shownSpeed = speed;
                _speed.text = SpeedText[Mathf.Clamp(speed - LowestSpeed, 0, Speeds - 1)];
            }
            if (Mathf.Abs(charge - _shownCharge) > 0.005f)
            {
                _shownCharge = charge;
                _charge.style.width = Length.Percent(charge * 100f);
            }
            if (rewinding == _rewinding) return;
            _rewinding = rewinding;
            _rewind.EnableInClassList("active", rewinding);
        }

        /// <summary>O(count) once, so that showing a number later is one array read.</summary>
        private static string[] Numbers(int first, int count, string unit)
        {
            var text = new string[count];
            for (int i = 0; i < count; i++) text[i] = first + i + unit;
            return text;
        }

        private void ReadColors(CustomStyleResolvedEvent e)
        {
            if (e.customStyle.TryGetValue(PaperColor, out Color paper)) _paper = paper;
            if (e.customStyle.TryGetValue(InkColor, out Color ink)) _ink = ink;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            float w = layout.width, h = layout.height - Shadow;
            painter.lineJoin = LineJoin.Round;
            painter.lineWidth = Line;
            painter.strokeColor = _ink;
            painter.fillColor = _ink;
            Outline(painter, w, h, Shadow);
            painter.Fill();
            painter.Stroke();
            painter.fillColor = _paper;
            Outline(painter, w, h, 0f);
            painter.Fill();
            painter.Stroke();

            painter.lineWidth = 6f;
            painter.BeginPath();
            for (float y = 12f; y < h - 16f; y += 25f)
            {
                painter.MoveTo(new Vector2(StubLeft, y));
                painter.LineTo(new Vector2(StubLeft, y + 14f));
                painter.MoveTo(new Vector2(w - StubRight, y));
                painter.LineTo(new Vector2(w - StubRight, y + 14f));
            }
            painter.Stroke();

            painter.fillColor = _ink;
            Rect track = _track.layout;
            painter.BeginPath();
            for (float x = track.xMin; x <= track.xMax; x += 17f)
            {
                painter.MoveTo(new Vector2(x + 3.5f, track.yMin));
                painter.Arc(new Vector2(x, track.yMin), 3.5f, 0f, 360f);
                painter.ClosePath();
            }
            painter.Fill();
        }

        private static void Outline(Painter2D painter, float w, float h, float down)
        {
            const float e = Line * 0.5f;
            float middle = h * 0.5f + down;
            painter.BeginPath();
            painter.MoveTo(new Vector2(e, e + down));
            painter.LineTo(new Vector2(w - e, e + down));
            painter.LineTo(new Vector2(w - e, middle - Notch));
            painter.Arc(new Vector2(w - e, middle), Notch, 270f, 90f, ArcDirection.CounterClockwise);
            painter.LineTo(new Vector2(w - e, h - e + down));
            painter.LineTo(new Vector2(e, h - e + down));
            painter.LineTo(new Vector2(e, middle + Notch));
            painter.Arc(new Vector2(e, middle), Notch, 90f, 270f, ArcDirection.CounterClockwise);
            painter.ClosePath();
        }
    }
}
