#if UNITY_EDITOR
using System.IO;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace IsometricMobile.Editor
{
    internal static class IsometricKioskPrototypeSetupHelper
    {
        public static void ConfigureChillerAndPantry(ChillerStorageStation chiller, PantryStorageStation pantry, KitchenStockManager stockManager, ItemListPopupUI popup)
        {
            chiller?.SetPopup(popup);
            pantry?.SetPopup(popup);
            chiller?.SetStockManager(stockManager);
            pantry?.SetStockManager(stockManager);
        }
    }
}
#endif