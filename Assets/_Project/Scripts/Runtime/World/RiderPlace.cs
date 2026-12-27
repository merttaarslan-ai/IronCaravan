using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>Where a rider of the raid is in the world: next to the rails, on the ground.</summary>
    public static class RiderPlace
    {
        private const float AtTheWagon = 3f, InTheOpen = 8f; // metres from the rails
        private const float WadingDepth = 0.9f;
        private const float Around = 3f; // metres of rails that decide which way he faces

        private static readonly int s_ground = LayerMask.GetMask("Ground");
        private static readonly int s_water = LayerMask.GetMask("Water");

        public static void Of(in Bandit rider, GameDirector director, out Vector3 position, out Vector3 forward)
        {
            // Physics runs at 50 Hz; carry the rider on like the train, or he trembles next to it.
            Journey journey = director.Session.Journey;
            float ahead = journey == null || journey.IsRewinding ? 0f : Time.time - Time.fixedTime;
            float side = rider.SideOffset + rider.SideSpeed * ahead;
            float along = rider.Distance + rider.Speed * ahead;
            RailPath path = director.CurrentLine.Path;
            path.Sample(along, director.IsReversed, out Vector3 rails, out _);
            // The path is made of short straight pieces. Far from the rails each new angle would throw him sideways.
            path.Sample(along - Around, director.IsReversed, out Vector3 behind, out _);
            path.Sample(along + Around, director.IsReversed, out Vector3 before, out _);
            forward = (before - behind).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            position = rails + right * side;

            // At the wagon he rides as high as the train, further out he follows the hills and wades through rivers.
            float open = Mathf.InverseLerp(AtTheWagon, InTheOpen, Mathf.Abs(side));
            if (open > 0f && Physics.Raycast(position + Vector3.up * 60f, Vector3.down, out RaycastHit hit, 120f, s_ground | s_water))
            {
                float height = hit.point.y - ((1 << hit.collider.gameObject.layer & s_water) != 0 ? WadingDepth : 0f);
                position.y = Mathf.Lerp(rails.y, height, open);
            }

            if (rider.State == BanditState.Fleeing) forward = (right * Mathf.Sign(side) + forward * 0.4f).normalized;
            else if (rider.Speed < -1f) forward = -forward;
        }
    }
}
