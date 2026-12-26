using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>The platform beside the standing train, with the passengers lined up in order.</summary>
    public sealed class PlatformView : MonoBehaviour
    {
        private const int MaxShown = 16;

        [SerializeField] private GameDirector director;
        [SerializeField] private Transform slab;
        [SerializeField] private MeshRenderer passengerPrefab;
        [SerializeField] private Material ordinary;
        [SerializeField] private Material vip;

        private readonly MeshRenderer[] _shown = new MeshRenderer[MaxShown];
        private ObjectPool<MeshRenderer> _pool;
        private int _count;

        private void Awake() => _pool = new ObjectPool<MeshRenderer>(passengerPrefab, transform, MaxShown);

        private void OnEnable()
        {
            director.Changed += Refresh;
            director.Departed += Hide;
        }

        private void OnDisable()
        {
            director.Changed -= Refresh;
            director.Departed -= Hide;
        }

        private void Start() => Refresh();

        private void Hide()
        {
            Clear();
            slab.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            if (director.Session.Journey != null) return;
            Clear();
            slab.gameObject.SetActive(true);
            float head = director.Session.Train.Head.Value.Distance;
            director.CurrentLine.Path.Sample(head - 10f, director.IsReversed, out Vector3 p, out Vector3 forward);
            transform.SetPositionAndRotation(p + Vector3.Cross(Vector3.up, forward) * 5f, Quaternion.LookRotation(forward));

            for (int i = 0; i < director.Session.Vips.Waiting; i++) Add(vip);
            PlatformQueue line = director.Session.Platform;
            for (int i = 0; i < line.Length; i++)
                if (!line[i].Cancelled) Add(ordinary);
        }

        private void Add(Material material)
        {
            if (_count == MaxShown) return;
            MeshRenderer view = _pool.Get();
            view.sharedMaterial = material;
            view.transform.localPosition = new Vector3(0f, 0.5f, 9f - _count * 1.3f);
            _shown[_count++] = view;
        }

        private void Clear()
        {
            while (_count > 0) _pool.Release(_shown[--_count]);
        }
    }
}
