using UnityEngine;
using UnityEngine.Splines;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// A spline baked into evenly spaced points, so finding a spot by distance is O(1) with no
    /// garbage. Beyond both ends the track runs on straight.
    /// </summary>
    public sealed class RailPath
    {
        private const float TargetStep = 0.5f;

        private readonly Vector3[] _points;
        private readonly float _step;

        public readonly float Length;

        public RailPath(Spline spline, Transform space)
        {
            int fine = Mathf.Max(16, Mathf.CeilToInt(spline.GetLength() / TargetStep) * 4);
            var raw = new Vector3[fine + 1];
            for (int i = 0; i <= fine; i++)
                raw[i] = space.TransformPoint(spline.EvaluatePosition((float)i / fine));
            for (int i = 1; i <= fine; i++) Length += Vector3.Distance(raw[i - 1], raw[i]);

            int count = Mathf.CeilToInt(Length / TargetStep);
            _step = Length / count;
            _points = new Vector3[count + 1];
            int segment = 0;
            float walked = 0f;
            for (int i = 0; i <= count; i++)
            {
                float target = i * _step;
                float size = Vector3.Distance(raw[segment], raw[segment + 1]);
                while (walked + size < target && segment < fine - 1)
                {
                    walked += size;
                    segment++;
                    size = Vector3.Distance(raw[segment], raw[segment + 1]);
                }
                _points[i] = Vector3.LerpUnclamped(raw[segment], raw[segment + 1], (target - walked) / size);
            }
        }

        public void Sample(float distance, bool reversed, out Vector3 position, out Vector3 forward)
        {
            float d = reversed ? Length - distance : distance;
            int i = Mathf.Clamp(Mathf.FloorToInt(d / _step), 0, _points.Length - 2);
            Vector3 a = _points[i], b = _points[i + 1];
            position = Vector3.LerpUnclamped(a, b, d / _step - i);
            forward = (b - a).normalized;
            if (reversed) forward = -forward;
        }
    }
}
