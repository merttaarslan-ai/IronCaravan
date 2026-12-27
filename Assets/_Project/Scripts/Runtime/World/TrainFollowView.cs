using System;
using IronCaravan.Collections;
using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>Puts every wagon model where the linked list says it is.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class TrainFollowView : MonoBehaviour
    {
        [SerializeField] private GameDirector director;

        private struct WagonView { public int Id; public Transform Model; }

        private WagonView[] _views = new WagonView[TrainChain.MaxWagons];
        private int _count;

        public Transform Locomotive { get; private set; }

        private void Start()
        {
            director.Arrived += RemoveLostWagons;
            LateUpdate();
        }

        private void OnDestroy()
        {
            if (director != null) director.Arrived -= RemoveLostWagons;
        }

        private void LateUpdate()
        {
            TrainChain train = director.Session.Train;
            Journey journey = director.Session.Journey;

            // Physics runs at 50 Hz; carry the train on between two steps so it does not stutter.
            float ahead = journey == null || journey.IsRewinding ? 0f : Time.time - Time.fixedTime;
            Place(train.Wagons, journey == null ? 0f : journey.Motor.Speed * ahead);
            Place(train.Detached, train.DetachedSpeed * ahead);
        }

        private void Place(DoublyLinkedList<Wagon> wagons, float offset)
        {
            RailPath path = director.CurrentLine.Path;
            for (var n = wagons.Head; n != null; n = n.Next)
            {
                Transform view = Find(n.Value.Id) ?? Create(n.Value);
                path.Sample(n.Value.Distance + offset, director.IsReversed, out Vector3 position, out Vector3 forward);
                view.SetPositionAndRotation(position, Quaternion.LookRotation(forward));
            }
        }

        /// <summary>O(n), and a train has ten vehicles at most.</summary>
        private Transform Find(int id)
        {
            for (int i = 0; i < _count; i++)
                if (_views[i].Id == id) return _views[i].Model;
            return null;
        }

        private Transform Create(Wagon wagon)
        {
            Transform view = Instantiate(director.Definition.WagonOf(wagon.Kind).Prefab, transform).transform;
            if (_count == _views.Length) Array.Resize(ref _views, _count * 2);
            _views[_count++] = new WagonView { Id = wagon.Id, Model = view };
            if (view.TryGetComponent(out WagonCargoView cargo)) cargo.Bind(wagon, director.Definition.Goods);
            if (view.TryGetComponent(out WagonUpgradeView upgrades)) upgrades.Bind(wagon);
            if (wagon.Kind == WagonKind.Locomotive) Locomotive = view;
            return view;
        }

        private void RemoveLostWagons(GameSession.Arrival arrival)
        {
            if (arrival.LostWagons == 0) return;
            for (int i = _count - 1; i >= 0; i--)
            {
                if (IsInTrain(_views[i].Id)) continue;
                Destroy(_views[i].Model.gameObject);
                _views[i] = _views[--_count]; // the last one fills the gap
                _views[_count] = default;
            }
        }

        private bool IsInTrain(int id)
        {
            for (var n = director.Session.Train.Head; n != null; n = n.Next)
                if (n.Value.Id == id) return true;
            return false;
        }
    }
}
