using UnityEngine;

namespace IsometricMobile.Kitchen.CounterProto
{
    public enum CounterStationType
    {
        RiceCooker,
        Wok,
        PrepRack,
        TrashBin,
        Customer,
        Ojol
    }

    /// <summary>
    /// Lightweight raycast tap target attached to each interactive station or customer
    /// in the standalone First-Person Counter prototype scene.
    /// </summary>
    public class CounterStationTarget : MonoBehaviour
    {
        public CounterStationType stationType;
        public int slotIndex;
        public CounterWokSlot wokSlot;
        public CounterCustomerEntry customerEntry;
    }
}
