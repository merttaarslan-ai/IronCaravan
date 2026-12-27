using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// Crates on a cargo wagon: as many as the wagon is full, in the colour of the good.
    /// A second good lies behind the divider.
    /// </summary>
    public sealed class WagonCargoView : MonoBehaviour
    {
        private const int LowSides = 12;

        [SerializeField, Tooltip("Eight at the bottom from back to front, four in the middle on top, then the four corners for high sides.")]
        private MeshRenderer[] crates;

        private Wagon _wagon;
        private GoodDefinition[] _goods;
        private int _shownUnits = -1, _shownSecond, _shownLevel;
        private Good _shownGood;

        public void Bind(Wagon wagon, GoodDefinition[] goods)
        {
            _wagon = wagon;
            _goods = goods;
        }

        private void LateUpdate()
        {
            if (_wagon == null || (_wagon.Units == _shownUnits && _wagon.Cargo == _shownGood &&
                                   _wagon.SecondUnits == _shownSecond && _wagon.Level == _shownLevel)) return;
            _shownUnits = _wagon.Units;
            _shownGood = _wagon.Cargo;
            _shownSecond = _wagon.SecondUnits;
            _shownLevel = _wagon.Level;

            int most = _shownLevel >= 3 ? crates.Length : LowSides;
            int first = CratesOf(_shownGood, _shownUnits, most), second = CratesOf(_wagon.SecondCargo, _shownSecond, most);
            for (int i = 0; i < crates.Length; i++)
            {
                bool behind = _shownSecond > 0 && (i < 8 ? i < 4 : i % 4 < 2);
                bool visible = i < most && (behind ? second-- : first--) > 0;
                crates[i].enabled = visible;
                if (visible) crates[i].sharedMaterial = _goods[(behind ? _wagon.SecondCargo : _shownGood).Id].CrateMaterial;
            }
        }

        private int CratesOf(Good good, int units, int most) =>
            units == 0 ? 0 : Mathf.CeilToInt((float)units * good.Weight / _wagon.Capacity * most);
    }
}
