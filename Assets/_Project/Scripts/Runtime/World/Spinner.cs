using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>Turns a windmill's blades. Rests while nobody can see it.</summary>
    public sealed class Spinner : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 28f;

        private void Awake() => enabled = false;
        private void OnBecameVisible() => enabled = true;
        private void OnBecameInvisible() => enabled = false;

        private void Update() => transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
