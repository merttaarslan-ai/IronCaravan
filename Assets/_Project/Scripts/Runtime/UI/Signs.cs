using UnityEngine;
using UnityEngine.UIElements;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// An enamel sign on two posts. Whatever is added lands on the sign, or on the light sheet
    /// of it once there is one: long tables are easier to read there.
    /// </summary>
    public sealed class SignBoard : VisualElement
    {
        private readonly VisualElement _board = Ui.Sign("board");
        private VisualElement _content;

        public override VisualElement contentContainer => _content;

        public SignBoard()
        {
            AddToClassList("sign-board");
            hierarchy.Add(Ui.Box("post"));
            VisualElement right = Ui.Box("post");
            right.AddToClassList("right");
            hierarchy.Add(right);
            hierarchy.Add(_board);
            _content = _board;
        }

        public void AddSheet()
        {
            VisualElement sheet = Ui.Box("sheet");
            _board.Add(sheet);
            _content = sheet;
        }
    }

    /// <summary>A direction sign that is a button. The shape is drawn, the colours come from the style sheet.</summary>
    public class ArrowSign : Button
    {
        private const float Tip = 0.55f, Edge = 8f; // tip as a part of the height, line width in pixels

        private static readonly CustomStyleProperty<Color> FillColor = new CustomStyleProperty<Color>("--arrow-fill"),
            EdgeColor = new CustomStyleProperty<Color>("--arrow-edge"), RimColor = new CustomStyleProperty<Color>("--arrow-rim");

        private readonly Label _caption = Ui.Text("", "arrow-text"), _note = Ui.Text("", "arrow-note");
        private readonly bool _left;
        private Color _fill = Color.white, _edge = Color.black, _rim = Color.clear;

        public ArrowSign(string text, bool left, System.Action clicked = null) : base(clicked)
        {
            Caption = text;
            _left = left;
            AddToClassList("arrow-sign");
            AddToClassList(left ? "to-left" : "to-right");
            Add(_caption);
            Add(_note);
            Note = "";
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(ReadColors);
        }

        /// <summary>A label of its own: the drawn shape would cover the text of the button itself.</summary>
        public string Caption { get => _caption.text; set => _caption.text = value; }

        /// <summary>A short second line, for what the player should know before pressing.</summary>
        public string Note
        {
            set
            {
                _note.text = value;
                _note.Show(value != "");
                EnableInClassList("has-note", value != "");
            }
        }

        private void ReadColors(CustomStyleResolvedEvent e)
        {
            if (e.customStyle.TryGetValue(FillColor, out Color fill)) _fill = fill;
            if (e.customStyle.TryGetValue(EdgeColor, out Color edge)) _edge = edge;
            if (e.customStyle.TryGetValue(RimColor, out Color rim)) _rim = rim;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            painter.lineJoin = LineJoin.Round;
            Outline(painter, Edge * 0.5f);
            painter.fillColor = _fill;
            painter.Fill();
            painter.strokeColor = _edge;
            painter.lineWidth = Edge;
            painter.Stroke();
            Outline(painter, Edge * 2.4f);
            painter.strokeColor = _rim;
            painter.lineWidth = 4f;
            painter.Stroke();
        }

        private void Outline(Painter2D painter, float inset)
        {
            float w = layout.width, h = layout.height, tip = h * Tip;
            float X(float x) => _left ? w - x : x;
            painter.BeginPath();
            painter.MoveTo(new Vector2(X(inset), inset));
            painter.LineTo(new Vector2(X(w - tip - inset * 0.4f), inset));
            painter.LineTo(new Vector2(X(w - inset * 1.4f), h * 0.5f));
            painter.LineTo(new Vector2(X(w - tip - inset * 0.4f), h - inset));
            painter.LineTo(new Vector2(X(inset), h - inset));
            painter.ClosePath();
        }
    }

    /// <summary>One post with a name on top and direction signs below it.</summary>
    public abstract class SignpostScreen : UIScreen
    {
        private int _arrows;

        protected SignpostScreen(GameUI ui, string name, string titleClass) : base(ui)
        {
            Root.AddToClassList("signpost");
            Root.Add(Ui.Box("post"));
            Label title = Ui.Text(name, "title");
            title.AddToClassList(titleClass);
            Root.Add(Ui.Sign("name-sign", title));
        }

        protected T Hang<T>(T arrow, string className = null) where T : ArrowSign
        {
            arrow.AddToClassList("hang-" + _arrows++);
            if (className != null) arrow.AddToClassList(className);
            Root.Add(arrow);
            return arrow;
        }
    }
}
