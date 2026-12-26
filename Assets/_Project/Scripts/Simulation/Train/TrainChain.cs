using System;
using System.Collections.Generic;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>
    /// The caravan as a doubly linked list. The head is always the locomotive.
    /// Insert, move one place, recouple: O(1) on the list. Follow, cut, turn around: O(n). Auto-arrange: O(n log n).
    /// </summary>
    public sealed class TrainChain
    {
        /// <summary>With the locomotive. A longer train would not fit on the straight track of a station.</summary>
        public const int MaxWagons = 10;

        private const float DetachedFriction = 3f;
        private static readonly IComparer<Wagon> HeaviestFirst = new MassDescending();

        public readonly DoublyLinkedList<Wagon> Wagons = new DoublyLinkedList<Wagon>();

        /// <summary>Wagons that broke off and are still on the line.</summary>
        public readonly DoublyLinkedList<Wagon> Detached = new DoublyLinkedList<Wagon>();

        public readonly float Spacing;
        public float DetachedSpeed;

        public TrainChain(Wagon locomotive, float spacing)
        {
            Spacing = spacing;
            Wagons.AddLast(locomotive);
        }

        public DLNode<Wagon> Head => Wagons.Head;
        public bool IsBroken => Detached.Count > 0;
        public bool IsFull => Wagons.Count + Detached.Count >= MaxWagons;

        public DLNode<Wagon> Insert(DLNode<Wagon> after, Wagon wagon)
        {
            if (IsFull) throw new InvalidOperationException("The train is full.");
            var node = Wagons.InsertAfter(after, wagon);
            Follow();
            return node;
        }

        public void PlaceHead(float distance)
        {
            Head.Value.Distance = distance;
            Follow();
        }

        /// <summary>Each wagon takes its place behind the one ahead, through the Prev link.</summary>
        public void Follow()
        {
            for (var n = Head.Next; n != null; n = n.Next)
                n.Value.Distance = n.Prev.Value.Distance - Spacing;
        }

        /// <summary>Cuts the coupling in front of a wagon. The locomotive cannot be cut off.</summary>
        public bool CutBefore(DLNode<Wagon> node, float speed)
        {
            if (node?.Prev == null || IsBroken) return false;
            Detached.Concat(Wagons.SplitAfter(node.Prev));
            DetachedSpeed = speed;
            return true;
        }

        public void RollDetached(float deltaTime)
        {
            if (!IsBroken || DetachedSpeed <= 0f) return;
            DetachedSpeed = Math.Max(0f, DetachedSpeed - DetachedFriction * deltaTime);
            for (var n = Detached.Head; n != null; n = n.Next)
                n.Value.Distance += DetachedSpeed * deltaTime;
        }

        /// <summary>Joins the broken part again once the tail backs into it.</summary>
        public bool TryRecouple()
        {
            if (!IsBroken) return false;
            float gap = Wagons.Tail.Value.Distance - Detached.Head.Value.Distance;
            if (gap > Spacing + 0.01f) return false;
            Wagons.Concat(Detached);
            DetachedSpeed = 0f;
            Follow();
            return true;
        }

        public bool CanMoveForward(DLNode<Wagon> node) => node?.Prev != null && node.Prev != Head;
        public bool CanMoveBack(DLNode<Wagon> node) => node != null && node != Head && node.Next != null;

        /// <summary>One place closer to the locomotive, which itself always stays in front.</summary>
        public bool MoveForward(DLNode<Wagon> node) => CanMoveForward(node) && Swap(node.Prev);

        public bool MoveBack(DLNode<Wagon> node) => CanMoveBack(node) && Swap(node);

        private bool Swap(DLNode<Wagon> front)
        {
            Wagons.SwapWithNext(front);
            Follow();
            return true;
        }

        /// <summary>Turntable: the wagon order flips, the locomotive stays in front.</summary>
        public void TurnAround()
        {
            var wagons = Wagons.SplitAfter(Head);
            wagons.Reverse();
            Wagons.Concat(wagons);
            Follow();
        }

        /// <summary>Shunting yard: heaviest wagons go next to the locomotive.</summary>
        public void AutoArrange()
        {
            var wagons = Wagons.SplitAfter(Head);
            LinkedMergeSort.Run(wagons, HeaviestFirst);
            Wagons.Concat(wagons);
            Follow();
        }

        public float TotalMass()
        {
            float mass = 0f;
            for (var n = Head; n != null; n = n.Next) mass += n.Value.Mass;
            return mass;
        }

        /// <summary>1 when heavy wagons are in front, down to 0.75 when the order is all wrong.</summary>
        public float Balance()
        {
            int pairs = 0, wrong = 0;
            for (var n = Head.Next; n != null && n.Next != null; n = n.Next)
            {
                pairs++;
                if (n.Value.Mass < n.Next.Value.Mass) wrong++;
            }
            return pairs == 0 ? 1f : 1f - 0.25f * wrong / pairs;
        }

        private sealed class MassDescending : IComparer<Wagon>
        {
            public int Compare(Wagon a, Wagon b) => b.Mass.CompareTo(a.Mass);
        }
    }
}
