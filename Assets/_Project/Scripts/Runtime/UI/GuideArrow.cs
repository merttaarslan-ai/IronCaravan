using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// The one big arrow. On a sign it points at the whole row from outside, so it covers nothing.
    /// In the world it comes from below and bends up to the thing.
    /// </summary>
    public sealed class GuideArrow : VisualElement
    {
        private const float Edge = 9f, Shadow = 11f, Nudge = 12f;
        private const float TagRoom = 322f, TicketRoom = 232f; // the ticket and the tag above it stay readable

        private static readonly Color Brass = new Color32(255, 203, 69, 255), Ink = new Color32(45, 36, 56, 255);

        private readonly GameUI _ui;
        private readonly GameDirector _director;
        private readonly Camera _camera;
        private readonly TrainFollowView _train;
        private readonly Label _words = Ui.Text("", "guide-words"), _key = Ui.Text("", "cap");
        private bool _bent, _visible = true;
        private VisualElement _marked;
        private string _shownWords, _shownKey;

        public GuideStep Step { get; private set; }

        public GuideArrow(GameUI ui, TrainFollowView train)
        {
            _ui = ui;
            _director = ui.Director;
            _camera = Camera.main;
            _train = train;
            AddToClassList("guide");
            pickingMode = _words.pickingMode = _key.pickingMode = PickingMode.Ignore; // clicks go to what lies below
            usageHints = UsageHints.DynamicTransform;
            Add(_words);
            Add(_key);
            generateVisualContent += Draw;
            SetVisible(false);
        }

        /// <summary>Runs every frame after the train has moved. Only the position changes all the time.</summary>
        public void Refresh(UIScreen page)
        {
            GameSession s = _ui.Session;
            Step = _director.IsPaused ? GuideStep.None : s.NextStep();
            VisualElement target = null;
            bool shown = Step != GuideStep.None && (s.Journey == null ? PointAtSign(page, out target) : page == null && PointOnTheWay(s));
            if (!shown) Step = GuideStep.None;
            Mark(shown ? target : null);
            SetVisible(shown);
        }

        private bool PointAtSign(UIScreen page, out VisualElement target)
        {
            target = page?.GuideTarget(Step);
            if (target == null || float.IsNaN(target.worldBound.width) || target.worldBound.width <= 0f) return false;
            Say(Step == GuideStep.Board ? T("Passengers first") : Step == GuideStep.Sell ? T("Sell your load")
                : Step == GuideStep.Buy ? T("Buy this") : T("Off you go"), null, false);
            MoveTo(new Vector2(page.Root.worldBound.xMin - 6f, target.worldBound.center.y), Vector2.right);
            return true;
        }

        private bool PointOnTheWay(GameSession s)
        {
            if (Step == GuideStep.Drive)
            {
                Say(T("Hold to drive"), "W", true);
                MoveTo(OnScreen(_train.Locomotive.position) + new Vector2(-20f, 62f), new Vector2(0.7f, -0.7f));
                return true;
            }
            if (Step == GuideStep.Load)
            {
                VisualElement row = _ui.DockRow(s.GuideProduct());
                if (row == null || !(row.worldBound.width > 0f)) return false;
                Say(T("Hold to load it"), (s.GuideProduct() + 1).ToString(), false);
                MoveTo(new Vector2(row.worldBound.xMin - 40f, row.worldBound.center.y), Vector2.right);
                return true;
            }
            if (Step == GuideStep.Shoot) return PointAtRider(s.Journey);
            _director.CurrentLine.Path.Sample(s.Dock.Distance, _director.IsReversed, out Vector3 place, out _);
            Vector2 stop = OnScreen(place) + new Vector2(0f, 52f);
            float width = parent.layout.width;
            if (stop.x > width - 60f || stop.x < 60f) // still out of sight: tell the player to get ready
            {
                bool right = stop.x > width - 60f;
                Say(T("Stop ahead"), null, !right);
                MoveTo(new Vector2(right ? width - 30f : 60f, Mathf.Clamp(stop.y, 330f, 620f)), Vector2.right);
                return true;
            }
            bool stands = s.Dock.State == DockState.Approaching && Mathf.Abs(s.Journey.Motor.Speed) < 0.5f;
            Say(stands ? T("A little further") : T("Stop here"), stands ? "W" : T("Space"), true);
            MoveTo(stop, new Vector2(0.7f, -0.7f));
            return true;
        }

        /// <summary>The first rider with room for the arrow beside him. The sign at the top warns of the others.</summary>
        private bool PointAtRider(Journey journey)
        {
            for (int i = 0; i < BanditRaid.MaxBandits; i++)
            {
                Bandit b = journey.Raid[i];
                if (b.State != BanditState.Chasing && b.State != BanditState.Cutting) continue;
                RiderPlace.Of(b, _director, out Vector3 place, out _);
                Vector2 at = OnScreen(place + Vector3.up * 1.5f);
                if (at.x < 400f || at.x > parent.layout.width || at.y < 200f || at.y > parent.layout.height - 200f) continue;
                Say(T("Click"), null, false);
                MoveTo(at - new Vector2(50f, 0f), Vector2.right);
                return true;
            }
            return false;
        }

        private Vector2 OnScreen(Vector3 world) => RuntimePanelUtils.CameraTransformWorldToPanel(panel, world, _camera);

        private void Say(string words, string key, bool bent)
        {
            if (_shownWords == words && _shownKey == key && _bent == bent) return;
            _shownWords = _words.text = words;
            _shownKey = key;
            _key.text = key ?? "";
            _key.Show(key != null);
            _bent = bent;
            EnableInClassList("bent", bent);
            MarkDirtyRepaint();
        }

        private void MoveTo(Vector2 tip, Vector2 direction)
        {
            if (!SettingsScreen.ReducedMotion) tip -= direction * (Nudge * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f)));
            Vector2 own = _bent ? new Vector2(layout.width - Shadow - 6f, 8f) : new Vector2(layout.width - Shadow, (layout.height - Shadow) * 0.5f);
            if (float.IsNaN(own.x)) return;
            float top = tip.y - own.y, lowest = parent.layout.height - layout.height - (_bent ? TagRoom : Step == GuideStep.Shoot ? TicketRoom : 8f);
            if (top > lowest) top = Mathf.Max(lowest, top - 70f); // never so far that it points at something else
            style.translate = new Translate(Mathf.Max(8f, tip.x - own.x), top);
        }

        private void Mark(VisualElement target)
        {
            if (target == _marked) return;
            _marked?.RemoveFromClassList("guided");
            _marked = target;
            _marked?.AddToClassList("guided");
        }

        private void SetVisible(bool visible)
        {
            if (visible == _visible) return;
            _visible = visible;
            style.visibility = visible ? Visibility.Visible : Visibility.Hidden; // keeps its size, so the first frame is right
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            painter.lineJoin = LineJoin.Round;
            Outline(painter, Shadow);
            painter.fillColor = painter.strokeColor = Ink;
            painter.lineWidth = Edge;
            painter.Fill();
            painter.Stroke();
            Outline(painter, 0f);
            painter.fillColor = Brass;
            painter.Fill();
            painter.Stroke();
        }

        private void Outline(Painter2D painter, float down)
        {
            float w = layout.width - Shadow - 6f, h = layout.height - Shadow;
            Vector2 At(float x, float y) => new Vector2(x + down * 0.55f, y + down);
            painter.BeginPath();
            if (!_bent)
            {
                float neck = w - 112f, side = h * 0.24f;
                painter.MoveTo(At(6f, side));
                painter.LineTo(At(neck, side));
                painter.LineTo(At(neck, 6f));
                painter.LineTo(At(w, h * 0.5f));
                painter.LineTo(At(neck, h - 6f));
                painter.LineTo(At(neck, h - side));
                painter.LineTo(At(6f, h - side));
            }
            else // measured from the tip, as in the approved drawing
            {
                painter.MoveTo(At(6f, 78f));
                painter.LineTo(At(w - 304f, 78f));
                painter.BezierCurveTo(At(w - 184f, 78f), At(w - 132f, 70f), At(w - 100f, 50f));
                painter.LineTo(At(w - 132f, 22f));
                painter.LineTo(At(w, 8f));
                painter.LineTo(At(w - 10f, 128f));
                painter.LineTo(At(w - 46f, 98f));
                painter.BezierCurveTo(At(w - 92f, 138f), At(w - 176f, 156f), At(w - 304f, 156f));
                painter.LineTo(At(6f, 156f));
            }
            painter.ClosePath();
        }
    }
}
