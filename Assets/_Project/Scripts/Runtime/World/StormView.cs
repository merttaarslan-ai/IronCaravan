using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>Thickens the fog while the current line is in a salt storm.</summary>
    public sealed class StormView : MonoBehaviour
    {
        [SerializeField] private GameDirector director;
        [SerializeField] private float clearEnd = 900f;
        [SerializeField] private float stormEnd = 140f;

        private void Update()
        {
            var session = director.Session;
            bool storm = session.Journey != null && session.Weather.IsStormy(session.Journey.Line.Id);
            float target = storm ? stormEnd : clearEnd;
            RenderSettings.fogEndDistance = Mathf.MoveTowards(RenderSettings.fogEndDistance, target, 500f * Time.deltaTime);
        }
    }
}
