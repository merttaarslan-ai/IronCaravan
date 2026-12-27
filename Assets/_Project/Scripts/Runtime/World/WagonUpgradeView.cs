using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>Shows the parts a wagon got in the workshop.</summary>
    public sealed class WagonUpgradeView : MonoBehaviour
    {
        [SerializeField, Tooltip("From level 2 on.")] private GameObject[] second;
        [SerializeField, Tooltip("On level 2 only: level 3 puts something else there.")] private GameObject[] onlySecond;
        [SerializeField, Tooltip("On level 3.")] private GameObject[] third;

        private Wagon _wagon;
        private int _shown;

        public Wagon Wagon => _wagon;

        public void Bind(Wagon wagon)
        {
            _wagon = wagon;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (_wagon == null || _wagon.Level == _shown) return;
            _shown = _wagon.Level;
            Show(second, _shown >= 2);
            Show(onlySecond, _shown == 2);
            Show(third, _shown >= 3);
        }

        private static void Show(GameObject[] parts, bool visible)
        {
            foreach (GameObject part in parts) part.SetActive(visible);
        }
    }
}
