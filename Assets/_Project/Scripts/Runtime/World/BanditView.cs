using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>A rider model. Slot tells which bandit of the raid it shows.</summary>
    public sealed class BanditView : MonoBehaviour
    {
        private const float DegreesPerSecond = 360f;

        [SerializeField] private Transform cutBar;

        public int Slot { get; set; }

        /// <param name="isNew">Just rode in: face the way at once instead of turning.</param>
        public void Show(Vector3 position, Vector3 forward, float cutProgress, bool isNew)
        {
            Quaternion wanted = Quaternion.LookRotation(forward);
            transform.SetPositionAndRotation(position,
                isNew ? wanted : Quaternion.RotateTowards(transform.rotation, wanted, DegreesPerSecond * Time.deltaTime));
            cutBar.localScale = new Vector3(2.5f * cutProgress, 0.3f, 0.3f);
        }
    }
}
