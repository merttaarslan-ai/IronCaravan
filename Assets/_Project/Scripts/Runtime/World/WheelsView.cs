using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// Rolls the wheels by the way the wagon really went. So they fit every speed, stand when it stands,
    /// turn back with the Time Compass and keep rolling on wagons that were cut off.
    /// </summary>
    public sealed class WheelsView : MonoBehaviour
    {
        /// <summary>Metres above the ground. The radius of a wheel is the height of its axle above it.</summary>
        public const float RailTop = 0.2f;

        private const float Crank = 0.3f; // from the axle to the pin of the rod
        private const float Jump = 3f;    // more in one frame is a new place, not a drive

        [SerializeField] private Transform[] axles;
        [SerializeField, Tooltip("Left, right. Moved by the first axle.")] private Transform[] rods;

        private float[] _angles, _degreesPerMetre;
        private Vector3[] _rodHomes;
        private Vector3 _last;

        private void Awake()
        {
            _angles = new float[axles.Length];
            _degreesPerMetre = System.Array.ConvertAll(axles, a => Mathf.Rad2Deg / (a.localPosition.y - RailTop));
            _rodHomes = System.Array.ConvertAll(rods, r => r.localPosition);
        }

        private void OnEnable() => _last = transform.position;

        /// <summary>After TrainFollowView has placed the wagon. O(axles), no allocation.</summary>
        private void LateUpdate()
        {
            Vector3 step = transform.position - _last;
            _last = transform.position;
            float way = step.sqrMagnitude > Jump * Jump ? 0f : Vector3.Dot(step, transform.forward);
            for (int i = 0; i < axles.Length; i++)
            {
                _angles[i] = Mathf.Repeat(_angles[i] + way * _degreesPerMetre[i], 360f);
                axles[i].localRotation = Quaternion.Euler(_angles[i], 0f, 0f);
            }
            for (int i = 0; i < rods.Length; i++) // the rod stays level, its pins go round
                rods[i].localPosition = _rodHomes[i] + Quaternion.Euler(_angles[0] + 90f * i, 0f, 0f) * (Vector3.down * Crank);
        }
    }
}
