using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Represents a dining table with one or more reservable customer seats.
    /// </summary>
    public class DiningTable : MonoBehaviour
    {
        [SerializeField] private Transform[] seatPoints;

        private bool[] _occupied;

        private void Awake()
        {
            InitializeOccupancy();
        }

        public void Configure(Transform[] seats)
        {
            seatPoints = seats;
            InitializeOccupancy();
        }

        public bool TryReserveSeat(out Transform seat)
        {
            InitializeIfNeeded();

            if (seatPoints == null || _occupied == null)
            {
                seat = null;
                return false;
            }

            for (int i = 0; i < seatPoints.Length; i++)
            {
                if (seatPoints[i] != null && !_occupied[i])
                {
                    _occupied[i] = true;
                    seat = seatPoints[i];
                    return true;
                }
            }

            seat = null;
            return false;
        }

        public void ReleaseSeat(Transform seat)
        {
            if (seatPoints == null || _occupied == null)
            {
                return;
            }

            for (int i = 0; i < seatPoints.Length; i++)
            {
                if (seatPoints[i] == seat)
                {
                    _occupied[i] = false;
                    return;
                }
            }
        }

        /// <summary>Frees every seat, used when a day ends and customers are cleared.</summary>
        public void ResetOccupancy()
        {
            InitializeIfNeeded();
            if (_occupied == null)
            {
                return;
            }

            for (int i = 0; i < _occupied.Length; i++)
            {
                _occupied[i] = false;
            }
        }

        private void InitializeIfNeeded()
        {
            int seatCount = seatPoints != null ? seatPoints.Length : 0;
            if (_occupied == null || _occupied.Length != seatCount)
            {
                InitializeOccupancy();
            }
        }

        private void InitializeOccupancy()
        {
            int count = seatPoints != null ? seatPoints.Length : 0;
            _occupied = new bool[count];
        }
    }
}
