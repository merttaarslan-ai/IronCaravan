using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IronCaravan.Runtime
{
    /// <summary>Shows the raid with pooled riders and turns clicks into shots.</summary>
    public sealed class BanditRaidView : MonoBehaviour
    {
        [SerializeField] private GameDirector director;
        [SerializeField] private TrainFollowView train;
        [SerializeField] private Camera view;
        [SerializeField] private BanditView banditPrefab;
        [SerializeField] private LineRenderer tracer;
        [SerializeField] private LayerMask banditLayer;
        [SerializeField] private InputAction fire;
        [SerializeField] private InputAction aim;
        [SerializeField, Min(0)] private float reloadSeconds = 0.4f;

        private readonly BanditView[] _active = new BanditView[BanditRaid.MaxBandits];
        private readonly RaycastHit[] _hits = new RaycastHit[BanditRaid.MaxBandits];
        private ObjectPool<BanditView> _pool;
        private float _readyAt;

        private void Awake()
        {
            _pool = new ObjectPool<BanditView>(banditPrefab, transform, BanditRaid.MaxBandits);
            tracer.enabled = false;
        }

        private void OnEnable() { fire.Enable(); aim.Enable(); }
        private void OnDisable() { fire.Disable(); aim.Disable(); }

        private void Update()
        {
            if (tracer.enabled && Time.time > _readyAt - reloadSeconds + 0.08f) tracer.enabled = false;
            Journey journey = director.Session.Journey;
            if (journey == null || director.IsPaused || Time.time < _readyAt || !fire.WasPressedThisFrame()) return;

            _readyAt = Time.time + reloadSeconds;
            Ray ray = view.ScreenPointToRay(aim.ReadValue<Vector2>());
            int count = Physics.RaycastNonAlloc(ray, _hits, 500f, banditLayer);
            Vector3 end = ray.GetPoint((1f - ray.origin.y) / ray.direction.y); // the ground under the cursor
            for (int i = 0; i < count; i++)
            {
                if (!_hits[i].collider.TryGetComponent(out BanditView bandit)) continue;
                if (!journey.Raid.Hit(bandit.Slot)) continue;
                end = bandit.transform.position + Vector3.up;
                break; // one bullet, one rider
            }
            tracer.SetPosition(0, train.Locomotive.position + Vector3.up * 3f);
            tracer.SetPosition(1, end);
            tracer.enabled = true;
        }

        private void LateUpdate()
        {
            Journey journey = director.Session.Journey;
            for (int i = 0; i < _active.Length; i++)
            {
                if (journey == null || journey.Raid[i].State == BanditState.Inactive)
                {
                    if (_active[i] == null) continue;
                    _pool.Release(_active[i]);
                    _active[i] = null;
                    continue;
                }

                bool isNew = _active[i] == null;
                if (isNew)
                {
                    _active[i] = _pool.Get();
                    _active[i].Slot = i;
                }
                ref readonly Bandit b = ref journey.Raid[i];
                RiderPlace.Of(b, director, out Vector3 position, out Vector3 forward);
                _active[i].Show(position, forward, b.State == BanditState.Fleeing ? 0f : b.CutProgress, isNew);
            }
        }
    }
}
