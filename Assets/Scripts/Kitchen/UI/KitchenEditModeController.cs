using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Mode Pindah Barang (Edit Mode) ramah Android:
	/// - Tombol "ATUR DAPUR" hanya aktif saat toko tutup (!GameDayManager.IsStoreOpen).
	/// - Tap alat -> Tap tile lantai tujuan -> Putar 90° / Konfirmasi dengan preview Hijau/Merah.
	/// </summary>
	public class KitchenEditModeController : MonoBehaviour
	{
		[Header("Manual Canvas Wiring")]
		[SerializeField] private GameObject editBarRoot;
		[SerializeField] private Text editStatusText;
		[SerializeField] private Button rotateButton;
		[SerializeField] private Button confirmButton;
		[SerializeField] private Button cancelButton;
		[SerializeField] private Button doneButton;
		[SerializeField] private GameObject toastRoot;
		[SerializeField] private Text toastText;
		[SerializeField] private GameObject gameplayControlsRoot;

		private KitchenGridManager _grid;
		private GameDayManager _dayManager;
		private IsometricCameraFollow _camFollow;
		private IsometricCharacterController _playerController;
		private Camera _camera;

		private Button _enterEditButton;
		private Text _enterEditLabel;
		private GameObject _editBarRoot;
		private Text _editStatusText;
		private Button _confirmButton;

		private GameObject _toastRoot;
		private Text _toastText;
		private float _toastTimer;

		private bool _isEditing;
		private PlaceableEquipment _selected;
		private Vector2Int _previewOrigin;
		private int _previewRotSteps;
		private bool _previewValid;

		private GameObject _previewQuad;
		private Material _previewMat;
		private Plane _floorPlane = new Plane(Vector3.up, Vector3.zero);

		public static KitchenEditModeController Instance { get; private set; }
		public bool IsEditing => _isEditing;

		public static KitchenEditModeController Create(Transform canvas)
		{
			GameObject root = new GameObject("KitchenEditModeUI", typeof(RectTransform));
			root.transform.SetParent(canvas, false);
			RuntimeUiFactory.Stretch(root.GetComponent<RectTransform>());

			KitchenEditModeController ctrl = root.AddComponent<KitchenEditModeController>();
			ctrl.Build();
			return ctrl;
		}

		private void Awake()
		{
			Instance = this;
		}

		private void Start()
		{
			if (editBarRoot != null)
			{
				InitializeManualCanvas();
			}
		}

		private void InitializeManualCanvas()
		{
			_grid = FindAnyObjectByType<KitchenGridManager>();
			_dayManager = FindAnyObjectByType<GameDayManager>();
			_camFollow = FindAnyObjectByType<IsometricCameraFollow>();
			_playerController = FindAnyObjectByType<IsometricCharacterController>();
			_camera = Camera.main;

			_editBarRoot = editBarRoot;
			_editStatusText = editStatusText;
			_confirmButton = confirmButton;
			_toastRoot = toastRoot;
			_toastText = toastText;

			if (rotateButton != null) { rotateButton.onClick.RemoveAllListeners(); rotateButton.onClick.AddListener(RotateSelected); }
			if (confirmButton != null) { confirmButton.onClick.RemoveAllListeners(); confirmButton.onClick.AddListener(ConfirmMove); }
			if (cancelButton != null) { cancelButton.onClick.RemoveAllListeners(); cancelButton.onClick.AddListener(ClearSelection); }
			if (doneButton != null) { doneButton.onClick.RemoveAllListeners(); doneButton.onClick.AddListener(() => SetEditMode(false)); }

			BuildPreviewQuad();
			_editBarRoot.SetActive(false);
			if (_toastRoot != null) _toastRoot.SetActive(false);

			if (_dayManager != null) _dayManager.OnStateChanged += RefreshButtonState;
			RefreshButtonState();
		}

		private void Build()
		{
			_grid = FindAnyObjectByType<KitchenGridManager>();
			_dayManager = FindAnyObjectByType<GameDayManager>();
			_camFollow = FindAnyObjectByType<IsometricCameraFollow>();
			_playerController = FindAnyObjectByType<IsometricCharacterController>();
			_camera = Camera.main;

			// Tombol "ATUR DAPUR" di kanan atas (di bawah tombol HP TOKO)
			_enterEditButton = RuntimeUiFactory.CreateButton(
				transform, "EditModeBtn", "ATUR\nDAPUR", new Color(0.28f, 0.44f, 0.78f, 0.95f), out _enterEditLabel);
			RuntimeUiFactory.SetRect(
				_enterEditButton.GetComponent<RectTransform>(),
				new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
				new Vector2(-36f, -548f), new Vector2(140f, 84f));
			_enterEditLabel.fontSize = 19;
			_enterEditButton.onClick.AddListener(() => SetEditMode(true));

			// Panel Kontrol Bawah saat Edit Mode aktif
			Image bar = RuntimeUiFactory.CreateImage(transform, "EditBottomBar", new Color(0.07f, 0.09f, 0.13f, 0.94f), true);
			_editBarRoot = bar.gameObject;
			RuntimeUiFactory.SetRect(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(620f, 128f));

			_editStatusText = RuntimeUiFactory.CreateText(bar.transform, "EditStatus", "Tap alat yang ingin dipindahkan", 19, Color.white);
			RuntimeUiFactory.SetRect(_editStatusText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-20f, 34f));

			Button btnRotate = RuntimeUiFactory.CreateButton(bar.transform, "BtnRotate", "PUTAR 90°", new Color(0.24f, 0.56f, 0.82f), out _);
			RuntimeUiFactory.SetRect(btnRotate.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 14f), new Vector2(142f, 64f));
			btnRotate.onClick.AddListener(RotateSelected);

			_confirmButton = RuntimeUiFactory.CreateButton(bar.transform, "BtnConfirm", "KONFIRMASI", new Color(0.18f, 0.68f, 0.36f), out _);
			RuntimeUiFactory.SetRect(_confirmButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(170f, 14f), new Vector2(156f, 64f));
			_confirmButton.onClick.AddListener(ConfirmMove);

			Button btnCancel = RuntimeUiFactory.CreateButton(bar.transform, "BtnCancel", "BATAL", new Color(0.65f, 0.38f, 0.18f), out _);
			RuntimeUiFactory.SetRect(btnCancel.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(338f, 14f), new Vector2(124f, 64f));
			btnCancel.onClick.AddListener(ClearSelection);

			Button btnDone = RuntimeUiFactory.CreateButton(bar.transform, "BtnDone", "SELESAI", new Color(0.76f, 0.24f, 0.24f), out _);
			RuntimeUiFactory.SetRect(btnDone.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 14f), new Vector2(130f, 64f));
			btnDone.onClick.AddListener(() => SetEditMode(false));

			// Banner Toast Notifikasi (misal: "Ruang kurang! Geser alat di sebelah dulu")
			Image toast = RuntimeUiFactory.CreateImage(transform, "SpaceToast", new Color(0.82f, 0.22f, 0.18f, 0.95f));
			_toastRoot = toast.gameObject;
			RuntimeUiFactory.SetRect(toast.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(560f, 68f));
			_toastText = RuntimeUiFactory.CreateText(toast.transform, "ToastText", "", 20, Color.white);
			_toastRoot.SetActive(false);

			BuildPreviewQuad();
			_editBarRoot.SetActive(false);

			if (_dayManager != null) _dayManager.OnStateChanged += RefreshButtonState;
			RefreshButtonState();
		}

		private void OnDestroy()
		{
			if (_dayManager != null) _dayManager.OnStateChanged -= RefreshButtonState;
		}

		private void Update()
		{
			if (_toastTimer > 0f)
			{
				_toastTimer -= Time.deltaTime;
				if (_toastTimer <= 0f && _toastRoot != null) _toastRoot.SetActive(false);
			}

			if (!_isEditing) return;

			if (TryGetTapPosition(out Vector2 screenPos))
			{
				if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
				{
					return;
				}

				HandleWorldTap(screenPos);
			}
		}

		/// <summary>Dipanggil dari SmartphoneUI jika ruang upgrade tidak cukup.</summary>
		public void NotifyInsufficientSpaceAndEdit(PlaceableEquipment blockedEquipment)
		{
			ShowToast("Ruang kurang! Geser alat di sebelah dulu.");
			if (_dayManager == null || !_dayManager.IsStoreOpen)
			{
				SetEditMode(true);
				if (blockedEquipment != null) SelectEquipment(blockedEquipment);
			}
		}

		public void ShowToast(string message, float seconds = 3f)
		{
			if (_toastRoot == null || _toastText == null) return;
			_toastText.text = message;
			_toastRoot.SetActive(true);
			_toastTimer = seconds;
		}

		public void SetEditMode(bool active)
		{
			if (active && _dayManager != null && _dayManager.IsStoreOpen)
			{
				ShowToast("Tutup toko dulu untuk mengatur dapur!");
				return;
			}

			_isEditing = active;
			if (active)
			{
				PrologObjectiveManager.Instance?.NotifyEditModeUsed();
			}
			if (_editBarRoot != null) _editBarRoot.SetActive(active);
			if (_enterEditButton != null) _enterEditButton.gameObject.SetActive(!active);
			if (gameplayControlsRoot != null) gameplayControlsRoot.SetActive(!active);

			_grid?.SetGridVisible(active);
			_camFollow?.SetEditModeZoom(active, 1.35f);
			if (_playerController != null) _playerController.enabled = !active;

			if (!active) ClearSelection();
		}

		private void RefreshButtonState()
		{
			bool storeOpen = _dayManager != null && _dayManager.IsStoreOpen;
			if (storeOpen && _isEditing) SetEditMode(false);

			if (_enterEditButton != null)
			{
				_enterEditButton.interactable = !storeOpen;
				_enterEditLabel.text = storeOpen ? "TUTUP TOKO\nDULU" : "ATUR\nDAPUR";
			}
		}

		private void HandleWorldTap(Vector2 screenPos)
		{
			if (_camera == null) _camera = Camera.main;
			if (_camera == null || _grid == null) return;

			Ray ray = _camera.ScreenPointToRay(screenPos);

			// Jika belum memilih alat, cek apakah tap mengenai PlaceableEquipment
			if (Physics.Raycast(ray, out RaycastHit hit, 100f))
			{
				PlaceableEquipment eq = hit.collider.GetComponentInParent<PlaceableEquipment>();
				if (eq != null && _selected == null)
				{
					SelectEquipment(eq);
					return;
				}
			}

			// Jika sudah memilih alat, tap lantai untuk menentukan tile tujuan (snap presisi ke grid)
			if (_selected != null && _floorPlane.Raycast(ray, out float enter))
			{
				Vector3 hitPoint = ray.GetPoint(enter);
				Vector2Int size = _selected.GetSizeForLevel(_selected.CurrentLevel, _previewRotSteps);
				_previewOrigin = _grid.SnapWorldToGridOriginForSize(hitPoint, size);
				UpdatePreviewQuad();
			}
		}

		private void SelectEquipment(PlaceableEquipment eq)
		{
			_selected = eq;
			_previewOrigin = eq.GridOrigin;
			_previewRotSteps = eq.RotationSteps;
			UpdatePreviewQuad();
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.editPlace);
		}

		private void RotateSelected()
		{
			if (_selected == null) return;
			_previewRotSteps = (_previewRotSteps + 1) & 3;
			UpdatePreviewQuad();
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.editPlace);
		}

		private void ConfirmMove()
		{
			if (_selected == null || _grid == null) return;
			if (!_previewValid)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				return;
			}

			if (_grid.TryMove(_selected, _previewOrigin, _previewRotSteps))
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.editPlace);
				ShowToast($"{_selected.DisplayName} dipindahkan!", 1.8f);
				ClearSelection();
			}
			else
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
			}
		}

		private void ClearSelection()
		{
			_selected = null;
			if (_previewQuad != null) _previewQuad.SetActive(false);
			if (_editStatusText != null) _editStatusText.text = "Tap alat yang ingin dipindahkan";
			if (_confirmButton != null) _confirmButton.interactable = false;
		}

		private void BuildPreviewQuad()
		{
			_previewQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
			_previewQuad.name = "GridPlacementPreview";
			Destroy(_previewQuad.GetComponent<Collider>());
			_previewQuad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

			_previewMat = new Material(Shader.Find("Sprites/Default"));
			_previewQuad.GetComponent<MeshRenderer>().material = _previewMat;
			_previewQuad.SetActive(false);
		}

		private void UpdatePreviewQuad()
		{
			if (_selected == null || _grid == null) return;

			Vector2Int size = _selected.GetSizeForLevel(_selected.CurrentLevel, _previewRotSteps);
			_previewValid = _grid.CanPlace(_previewOrigin, size, ignore: _selected);

			Vector3 center = _grid.GridToWorldCenter(_previewOrigin, size);
			_previewQuad.transform.position = new Vector3(center.x, center.y + 0.04f, center.z);
			_previewQuad.transform.localScale = new Vector3(size.x * _grid.TileSize * 0.96f, size.y * _grid.TileSize * 0.96f, 1f);
			_previewMat.color = _previewValid
				? new Color(0.15f, 0.90f, 0.35f, 0.50f)  // Hijau: muat!
				: new Color(0.95f, 0.20f, 0.20f, 0.55f); // Merah: mentok/terhalang!
			_previewQuad.SetActive(true);

			_confirmButton.interactable = _previewValid;
			_editStatusText.text = _previewValid
				? $"{_selected.DisplayName} ({size.x}×{size.y}) — Tap lantai untuk snap, lalu KONFIRMASI"
				: $"{_selected.DisplayName} — Terhalang/di luar grid. Tap tile lain (akan snap otomatis).";
		}

		private static bool TryGetTapPosition(out Vector2 pos)
		{
#if ENABLE_INPUT_SYSTEM
			if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
			{
				pos = Touchscreen.current.primaryTouch.position.ReadValue();
				return true;
			}
			if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
			{
				pos = Mouse.current.position.ReadValue();
				return true;
			}
#elif ENABLE_LEGACY_INPUT_MANAGER
			if (Input.GetMouseButtonDown(0))
			{
			pos = Input.mousePosition;
			return true;
			}
#endif
			pos = Vector2.zero;
			return false;
		}
	}
}