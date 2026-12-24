using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Menjaga 1 GameObject Player tetap hidup lintas scene (DontDestroyOnLoad)
	/// dan otomatis menyambungkan ulang kamera, joystick, serta HUD setiap pindah scene.
	/// </summary>
	public class PersistentPlayer : MonoBehaviour
	{
		public static PersistentPlayer Instance { get; private set; }

		private IsometricCharacterController _controller;
		private PlayerCarryInteractor _interactor;
		private PlayerVitals _vitals;

		private void Awake()
		{
			// Jika sudah ada Player persisten dari scene sebelumnya, hapus duplikat bawaan scene baru
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}

			Instance = this;
			transform.SetParent(null); // DontDestroyOnLoad hanya bekerja di root object
			DontDestroyOnLoad(gameObject);

			_controller = GetComponent<IsometricCharacterController>();
			_interactor = GetComponent<PlayerCarryInteractor>();
			_vitals = GetComponent<PlayerVitals>();

			SceneManager.sceneLoaded += OnSceneLoaded;
		}

		private void OnDestroy()
		{
			if (Instance == this)
			{
				SceneManager.sceneLoaded -= OnSceneLoaded;
				Instance = null;
			}
		}

		private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			// Lepas kunci masak & target interaksi lama sebelum scene baru aktif
			if (_controller != null) _controller.SetCookingLock(false);
			if (_interactor != null) _interactor.ResetTargetFocus();

			StartCoroutine(RebindSceneReferencesNextFrame());
		}

		private IEnumerator RebindSceneReferencesNextFrame()
		{
			// Tunggu 1 frame agar Bootstrap HUD & kamera scene baru selesai Start()
			yield return null;
			RebindSceneReferences();
		}

		public void RebindSceneReferences()
		{
			// 1) Sambungkan ulang Joystick & Kamera utama ke Player
			if (_controller != null)
			{
				MobileVirtualJoystick joystick = FindAnyObjectByType<MobileVirtualJoystick>();
				Transform camTr = Camera.main != null ? Camera.main.transform : null;
				_controller.ConfigureReferences(joystick, camTr);
			}

			// 2) Sambungkan ulang Kamera Follow (otomatis hormati setting still-camera di interior kecil)
			IsometricCameraFollow camFollow = FindAnyObjectByType<IsometricCameraFollow>();
			if (camFollow != null)
			{
				camFollow.TryAutoSetTarget(transform);
			}

			// 2b) Pastikan MobileControlsCanvas aktif (jika ada di Kios)
			Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			for (int i = 0; i < canvases.Length; i++)
			{
				if (canvases[i] != null && canvases[i].name == "MobileControlsCanvas" && !canvases[i].gameObject.activeSelf)
				{
					canvases[i].gameObject.SetActive(true);
				}
			}

			// 3) Sambungkan ulang KitchenHudUI (tombol Aksi & status tangan di Kios)
			KitchenHudUI kitchenHud = FindAnyObjectByType<KitchenHudUI>(FindObjectsInactive.Include);
			if (kitchenHud != null && _interactor != null)
			{
				kitchenHud.RebindPlayer(_interactor);
			}

			// 3b) Sambungkan ulang PlayerHotbarUI (item yang dibawa & tombol Makan)
			PlayerHotbarUI hotbarUi = FindAnyObjectByType<PlayerHotbarUI>(FindObjectsInactive.Include);
			if (hotbarUi != null && _interactor != null)
			{
				hotbarUi.RebindPlayer(_interactor, _vitals);
			}

			// 4) Segarkan referensi GameDayManager & HUD Vitals untuk PlayerVitals
			if (_vitals != null)
			{
				_vitals.RefreshDayManager();
			}

			PlayerVitalsUI vitalsUi = FindAnyObjectByType<PlayerVitalsUI>(FindObjectsInactive.Include);
			if (vitalsUi != null)
			{
				vitalsUi.RebindVitals(_vitals);
			}

			TownHudBootstrap townHud = FindAnyObjectByType<TownHudBootstrap>(FindObjectsInactive.Include);
			if (townHud != null)
			{
				townHud.EnsurePlayerControlsBuilt(_interactor);
				townHud.RebindVitals(_vitals);
			}
		}
	}
}