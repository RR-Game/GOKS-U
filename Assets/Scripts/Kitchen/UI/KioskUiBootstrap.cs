using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Builds the new HUD pieces at runtime so scene setup does not need to be re-run
    /// (and inspector values are not reset to their defaults).
    /// </summary>
    public class KioskUiBootstrap : MonoBehaviour
    {
        private void Start()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGo = GameObject.Find("MobileControlsCanvas");
                if (canvasGo != null)
                {
                    canvas = canvasGo.GetComponent<Canvas>();
                }
            }

            if (canvas == null)
            {
                return;
            }

            PlayerCarryInteractor interactor = FindAnyObjectByType<PlayerCarryInteractor>();
            GameDayManager dayManager = FindAnyObjectByType<GameDayManager>();
            CustomerQueueManager queueManager = FindAnyObjectByType<CustomerQueueManager>();

            if (interactor == null || dayManager == null)
            {
                return;
            }

            PlayerVitals vitals = interactor.GetComponent<PlayerVitals>();
            if (vitals == null)
            {
                vitals = interactor.gameObject.AddComponent<PlayerVitals>();
            }

            float vitalsPanelY = -172f;
            Transform topHud = canvas.transform.Find("TopHudPanel");
            if (topHud is RectTransform topHudRect)
            {
                topHudRect.sizeDelta = new Vector2(topHudRect.sizeDelta.x, 80f);
                vitalsPanelY = -116f;
            }

            if (FindAnyObjectByType<PlayerVitalsUI>() == null)
            {
                PlayerVitalsUI.Create(canvas.transform, vitals, vitalsPanelY);
            }

            if (FindAnyObjectByType<PlayerHotbarUI>() == null)
            {
                PlayerHotbarUI.Create(canvas.transform, interactor, vitals);
            }

            if (FindAnyObjectByType<CarryItemFloatingLabel>() == null)
            {
                CarryItemFloatingLabel.Create(interactor);
            }

            if (FindAnyObjectByType<StoreControlUI>() == null)
            {
                StoreControlUI.Create(canvas.transform, dayManager);
            }

	        if (FindAnyObjectByType<KitchenDebugMenuUI>() == null)
	        {
		        KitchenDebugMenuUI.Create(canvas.transform);
	        }
	        if (FindAnyObjectByType<KitchenEditModeController>() == null)
	        {
		        KitchenEditModeController.Create(canvas.transform);
	        }
	        
            MenuProgressionManager menuProgression = FindAnyObjectByType<MenuProgressionManager>();
            if (menuProgression == null && queueManager != null)
            {
                menuProgression = dayManager.gameObject.AddComponent<MenuProgressionManager>();
                menuProgression.Configure(queueManager, queueManager.MenuRecipes);
            }

	        if (menuProgression != null && queueManager != null &&
		        FindAnyObjectByType<SmartphoneUI>() == null)
	        {
		        SmartphoneUI.Create(canvas.transform, menuProgression, queueManager);
	        }

	        RuntimeClockUI.Ensure(canvas.transform, dayManager);
            
        }
    }

    /// <summary>Installs the runtime HUD bootstrap for existing scenes without touching scene assets.</summary>
    public static class KioskRuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Object.FindAnyObjectByType<KioskUiBootstrap>() != null)
            {
                return;
            }

            GameObject canvasGo = GameObject.Find("MobileControlsCanvas");
            if (canvasGo == null || Object.FindAnyObjectByType<GameDayManager>() == null)
            {
                return;
            }

            canvasGo.AddComponent<KioskUiBootstrap>();
        }
    }
}
