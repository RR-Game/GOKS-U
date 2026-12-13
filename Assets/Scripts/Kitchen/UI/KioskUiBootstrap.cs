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

			MenuProgressionManager menuProgression = FindAnyObjectByType<MenuProgressionManager>();
			if (menuProgression == null && queueManager != null)
			{
				menuProgression = dayManager.gameObject.AddComponent<MenuProgressionManager>();
				menuProgression.Configure(queueManager, queueManager.MenuRecipes);
			}

			// Jika Canvas manual sudah terpasang di scene, jangan instantiate UI kode lagi.
			if (FindAnyObjectByType<SmartphoneUI>() != null)
			{
				if (FindAnyObjectByType<KitchenDebugMenuUI>() == null)
				{
					KitchenDebugMenuUI.Create(canvas.transform);
				}
				return;
			}

			EnsureVirtualJoystick(canvas.transform, interactor);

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

			if (menuProgression != null && queueManager != null &&
				FindAnyObjectByType<SmartphoneUI>() == null)
			{
				SmartphoneUI.Create(canvas.transform, menuProgression, queueManager);
				if (menuProgression != null && FindAnyObjectByType<MenuPriceUI>() == null)
				{
					MenuPriceUI.Create(canvas.transform, menuProgression);
				}
			}

			RuntimeClockUI.Ensure(canvas.transform, dayManager);
		}

		private static void EnsureVirtualJoystick(Transform canvasTransform, PlayerCarryInteractor interactor)
		{
			MobileVirtualJoystick existing = FindAnyObjectByType<MobileVirtualJoystick>();
			IsometricCharacterController controller = interactor != null
				? interactor.GetComponent<IsometricCharacterController>()
				: FindAnyObjectByType<IsometricCharacterController>();

			if (existing != null)
			{
				if (controller != null && Camera.main != null)
				{
					controller.ConfigureReferences(existing, Camera.main.transform);
				}
				return;
			}

			// 1. Area sentuh kiri-bawah layar (transparan, raycastTarget = true)
			Image touchZone = RuntimeUiFactory.CreateImage(
				canvasTransform,
				"JoystickTouchZone",
				new Color(0f, 0f, 0f, 0f),
				raycastTarget: true);
			RuntimeUiFactory.SetRect(
				touchZone.rectTransform,
				new Vector2(0f, 0f),
				new Vector2(0.2f, 0.35f),
				new Vector2(0f, 0f),
				Vector2.zero,
				Vector2.zero);
			touchZone.rectTransform.offsetMin = Vector2.zero;
			touchZone.rectTransform.offsetMax = Vector2.zero;

			// 2. Lingkaran luar (Background)
			Sprite circleSprite = CreateCircleSprite(128);
			Image bg = RuntimeUiFactory.CreateImage(
				touchZone.transform,
				"JoystickBackground",
				new Color(1f, 1f, 1f, 0.25f),
				raycastTarget: false);
			bg.sprite = circleSprite;
			RuntimeUiFactory.SetRect(
				bg.rectTransform,
				new Vector2(0f, 0f),
				new Vector2(0f, 0f),
				new Vector2(0.5f, 0.5f),
				new Vector2(180f, 180f),
				new Vector2(210f, 210f));

			// 3. Lingkaran dalam (Handle / Knob)
			Image handle = RuntimeUiFactory.CreateImage(
				bg.transform,
				"JoystickHandle",
				new Color(1f, 1f, 1f, 0.72f),
				raycastTarget: false);
			handle.sprite = circleSprite;
			RuntimeUiFactory.SetRect(
				handle.rectTransform,
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				new Vector2(0.5f, 0.5f),
				Vector2.zero,
				new Vector2(96f, 96f));

			// 4. Pasang komponen MobileVirtualJoystick & sambungkan ke Player
			MobileVirtualJoystick joystick = touchZone.gameObject.AddComponent<MobileVirtualJoystick>();
			joystick.ConfigureReferences(bg.rectTransform, handle.rectTransform, floating: true);

			if (controller != null)
			{
				Transform cam = Camera.main != null ? Camera.main.transform : null;
				controller.ConfigureReferences(joystick, cam);
			}
		}

		private static Sprite CreateCircleSprite(int size)
		{
			Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
			float r = size * 0.5f;
			float rSq = r * r;
			Color32 clear = new Color32(255, 255, 255, 0);
			Color32 white = new Color32(255, 255, 255, 255);
			Color32[] pixels = new Color32[size * size];

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float dx = x - r + 0.5f;
					float dy = y - r + 0.5f;
					pixels[y * size + x] = (dx * dx + dy * dy <= rSq) ? white : clear;
				}
			}

			tex.SetPixels32(pixels);
			tex.Apply();
			return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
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