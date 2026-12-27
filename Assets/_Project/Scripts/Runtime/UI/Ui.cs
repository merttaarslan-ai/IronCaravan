using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace IronCaravan.Runtime
{
    /// <summary>Short helpers for building elements in code.</summary>
    public static class Ui
    {
        public static Label Text(string text, string className = null)
        {
            var label = new Label(text);
            if (className != null) label.AddToClassList(className);
            return label;
        }

        public static Button Button(string text, Action clicked, string className = null)
        {
            var button = new Button(clicked) { text = text };
            if (className != null) button.AddToClassList(className);
            return button;
        }

        public static VisualElement Box(string className, params VisualElement[] children)
        {
            var box = new VisualElement();
            box.AddToClassList(className);
            foreach (VisualElement child in children) box.Add(child);
            return box;
        }

        /// <summary>A piece of enamel in the colour of the city: ink edge, light line just inside it.</summary>
        public static VisualElement Sign(string className, params VisualElement[] children)
        {
            VisualElement sign = Box("sign");
            sign.AddToClassList(className);
            VisualElement rim = Box("rim");
            rim.pickingMode = PickingMode.Ignore;
            sign.Add(rim);
            foreach (VisualElement child in children) sign.Add(child);
            return sign;
        }

        public static VisualElement Row(params VisualElement[] children) => Box("row", children);

        /// <summary>A key on the keyboard and what it does.</summary>
        public static VisualElement Key(string key, string use) => Box("key", Text(key, "cap"), Text(use));

        /// <summary>A crate in the colour the good has in the world.</summary>
        public static VisualElement Swatch(Color color)
        {
            VisualElement swatch = Box("swatch");
            swatch.style.backgroundColor = color;
            return swatch;
        }

        public static void Show(this VisualElement element, bool visible) =>
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
