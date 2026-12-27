using UnityEngine;
using UnityEngine.InputSystem;

namespace IronCaravan.Runtime
{
    /// <summary>Follows the locomotive from a fixed isometric angle. Scroll to zoom.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricCamera : MonoBehaviour
    {
        private const float Distance = 80f; // orthographic: only clipping, fog and shadows care

        [SerializeField] private GameDirector director;
        [SerializeField] private TrainFollowView train;
        [SerializeField] private InputAction zoom;
        [SerializeField, Min(1)] private float minSize = 12f;
        [SerializeField, Min(1)] private float maxSize = 45f;
        [SerializeField] private float lookAhead = 10f;
        [SerializeField] private float smoothTime = 0.35f;

        private Camera _camera;
        private Vector3 _velocity;
        private float _size;
        private float _look;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _size = _camera.orthographicSize;
        }

        private void OnEnable() => zoom.Enable();
        private void OnDisable() => zoom.Disable();

        private void Start() => transform.position = Goal();

        private void LateUpdate()
        {
            if (Time.deltaTime == 0f) return; // paused, and SmoothDamp divides by it
            _size = Mathf.Clamp(_size - Mathf.Clamp(zoom.ReadValue<float>(), -1f, 1f) * 3f, minSize, maxSize);
            _camera.orthographicSize = Mathf.Lerp(_camera.orthographicSize, _size, 8f * Time.deltaTime);
            float look = director.Session.Journey == null ? -12f : lookAhead;
            _look = Mathf.Lerp(_look, look, 2f * Time.deltaTime);
            transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref _velocity, smoothTime);
        }

        private Vector3 Goal()
        {
            Transform target = train.Locomotive;
            return target.position + target.forward * _look - transform.forward * Distance;
        }
    }
}
