using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Dedicated Ojol pickup counter (separate from dine-in cashier/tables).
	/// Movable via KitchenEditModeController (attach PlaceableEquipment on same GameObject).
	/// Holds up to 3 cooked takeaway packages waiting 6–12 seconds for Ojol drivers to pick up.
	/// </summary>
	public class OjolPickupCounterStation : MonoBehaviour, IInteractable
	{
		public const int MaxSlots = 3;

		[Header("Counter References")]
		[SerializeField] private OjolOrderManager ojolManager;
		[SerializeField] private Transform[] packageSlotPoints;
		[SerializeField] private Transform driverStandPoint;
		[SerializeField] private GameObject highlightMarker;
		[SerializeField] private GameObject visualRoot;

		[Header("Bag Appearance")]
		[SerializeField] private Color bagPaperColor = new Color32(226, 198, 152, 255);
		[SerializeField] private Color bagStripeColor = new Color32(59, 138, 85, 255);

		private readonly OjolOrder[] _slotOrders = new OjolOrder[MaxSlots];
		private readonly KitchenItemInstance[] _slotDishes = new KitchenItemInstance[MaxSlots];
		private readonly GameObject[] _slotBagVisuals = new GameObject[MaxSlots];
		private bool _isOwned;

		public Transform DriverStandPoint => driverStandPoint != null ? driverStandPoint : transform;
		public bool IsOwned => _isOwned;

		private void Awake()
		{
			if (ojolManager == null) ojolManager = FindAnyObjectByType<OjolOrderManager>();
			EnsureDefaultSlotPoints();
		}

		private void OnEnable()
		{
			if (GameSessionManager.Instance != null)
			{
				GameSessionManager.Instance.OnSessionDataChanged += SyncVisibilityFromSession;
			}
			SyncVisibilityFromSession();
		}

		private void OnDisable()
		{
			if (GameSessionManager.Instance != null)
			{
				GameSessionManager.Instance.OnSessionDataChanged -= SyncVisibilityFromSession;
			}
		}

		private void Start()
		{
			SyncVisibilityFromSession();
		}

		public void SyncVisibilityFromSession()
		{
			bool owned = GameSessionManager.Instance != null && GameSessionManager.Instance.HasOjolCounter;
			_isOwned = owned;

			if (visualRoot != null)
			{
				visualRoot.SetActive(owned);
			}
			else
			{
				Renderer[] rends = GetComponentsInChildren<Renderer>(true);
				for (int i = 0; i < rends.Length; i++)
				{
					if (rends[i] != null && (highlightMarker == null || rends[i].gameObject != highlightMarker))
					{
						rends[i].enabled = owned;
					}
				}
			}

			Collider col = GetComponent<Collider>();
			if (col != null)
			{
				col.enabled = owned;
			}

			if (!owned && highlightMarker != null)
			{
				highlightMarker.SetActive(false);
			}
		}

		public bool CanInteract(PlayerCarryInteractor player)
		{
			if (!_isOwned) return false;
			if (player == null || !player.HasItem) return false;
			KitchenItemInstance held = player.HeldItem;
			if (held == null || held.State != KitchenItemState.Cooked || held.Recipe == null) return false;

			if (FindFreeSlot() < 0) return false;
			if (ojolManager == null) ojolManager = OjolOrderManager.Instance;
			return ojolManager != null && ojolManager.FindAcceptedOrderNeedingDish(held.Recipe) != null;
		}

		public string GetActionLabel(PlayerCarryInteractor player)
		{
			if (player != null && player.HasItem && player.HeldItem?.Recipe != null)
			{
				return $"TARUH OJOL\n{player.HeldItem.Recipe.DisplayName}";
			}
			return "COUNTER OJOL";
		}

		public void Interact(PlayerCarryInteractor player)
		{
			if (!CanInteract(player)) return;

			int freeSlot = FindFreeSlot();
			if (freeSlot < 0)
			{
				WorldFloatingText.Spawn(transform.position + Vector3.up * 1.4f, "Counter Ojol Penuh!", new Color32(200, 75, 49, 255));
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				return;
			}

			KitchenItemInstance dish = player.TakeHeldItem();
			if (dish == null) return;

			OjolOrder order = ojolManager.FindAcceptedOrderNeedingDish(dish.Recipe);
			if (order == null)
			{
				return;
			}

			_slotOrders[freeSlot] = order;
			_slotDishes[freeSlot] = dish;
			SpawnBagVisual(freeSlot);

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.itemPlace);
			WorldFloatingText.PunchScale(transform, 0.08f, 0.14f);
			WorldFloatingText.Spawn(
				GetSlotWorldPos(freeSlot) + Vector3.up * 0.55f,
				"Paket Ojol Siap!",
				new Color32(59, 138, 85, 255));

			ojolManager.MarkOrderReadyOnCounter(order, dish, this, freeSlot);
		}

		public void SetHighlighted(bool highlighted)
		{
			if (highlightMarker != null)
			{
				highlightMarker.SetActive(highlighted && _isOwned);
			}
		}

		public KitchenItemInstance ReleaseSlot(int slotIndex, OjolOrder expectedOrder)
		{
			if (slotIndex < 0 || slotIndex >= MaxSlots) return null;
			if (expectedOrder != null && _slotOrders[slotIndex] != expectedOrder)
			{
				// Fallback search
				for (int i = 0; i < MaxSlots; i++)
				{
					if (_slotOrders[i] == expectedOrder)
					{
						slotIndex = i;
						break;
					}
				}
			}

			KitchenItemInstance dish = _slotDishes[slotIndex];
			_slotOrders[slotIndex] = null;
			_slotDishes[slotIndex] = null;
			ClearBagVisual(slotIndex);
			return dish;
		}

		public void ClearOrderIfPresent(OjolOrder order)
		{
			if (order == null) return;
			for (int i = 0; i < MaxSlots; i++)
			{
				if (_slotOrders[i] == order)
				{
					_slotOrders[i] = null;
					_slotDishes[i] = null;
					ClearBagVisual(i);
				}
			}
		}

		public void ClearAllSlots()
		{
			for (int i = 0; i < MaxSlots; i++)
			{
				_slotOrders[i] = null;
				_slotDishes[i] = null;
				ClearBagVisual(i);
			}
		}

		public Vector3 GetDriverStandPosition(int slotIndex)
		{
			Vector3 basePos = DriverStandPoint.position;
			Vector3 offset = DriverStandPoint.right * ((slotIndex - 1) * 0.52f);
			return basePos + offset;
		}

		private int FindFreeSlot()
		{
			for (int i = 0; i < MaxSlots; i++)
			{
				if (_slotOrders[i] == null) return i;
			}
			return -1;
		}

		private Vector3 GetSlotWorldPos(int idx)
		{
			if (packageSlotPoints != null && idx >= 0 && idx < packageSlotPoints.Length && packageSlotPoints[idx] != null)
			{
				return packageSlotPoints[idx].position;
			}
			float localX = (idx - 1) * 0.34f;
			return transform.TransformPoint(new Vector3(localX, 0.96f, 0f));
		}

		private void SpawnBagVisual(int slotIndex)
		{
			ClearBagVisual(slotIndex);

			GameObject bagRoot = new GameObject($"OjolTakeawayBag_{slotIndex}");
			Transform parent = (packageSlotPoints != null && slotIndex < packageSlotPoints.Length && packageSlotPoints[slotIndex] != null)
				? packageSlotPoints[slotIndex]
				: transform;
			bagRoot.transform.SetParent(parent, false);
			bagRoot.transform.localPosition = parent == transform ? new Vector3((slotIndex - 1) * 0.34f, 0.96f, 0f) : Vector3.zero;
			bagRoot.transform.localRotation = Quaternion.identity;

			// Kraft paper bag body
			GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
			body.name = "PaperBag";
			body.transform.SetParent(bagRoot.transform, false);
			body.transform.localPosition = new Vector3(0f, 0.14f, 0f);
			body.transform.localScale = new Vector3(0.24f, 0.28f, 0.18f);
			Destroy(body.GetComponent<Collider>());
			Renderer bodyRend = body.GetComponent<Renderer>();
			if (bodyRend != null) bodyRend.material.color = bagPaperColor;

			// Green Ojol sticker band
			GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cube);
			band.name = "OjolStickerBand";
			band.transform.SetParent(bagRoot.transform, false);
			band.transform.localPosition = new Vector3(0f, 0.15f, 0f);
			band.transform.localScale = new Vector3(0.248f, 0.08f, 0.188f);
			Destroy(band.GetComponent<Collider>());
			Renderer bandRend = band.GetComponent<Renderer>();
			if (bandRend != null) bandRend.material.color = bagStripeColor;

			// Folded top flap
			GameObject flap = GameObject.CreatePrimitive(PrimitiveType.Cube);
			flap.name = "TopFlap";
			flap.transform.SetParent(bagRoot.transform, false);
			flap.transform.localPosition = new Vector3(0f, 0.295f, 0f);
			flap.transform.localScale = new Vector3(0.25f, 0.04f, 0.10f);
			Destroy(flap.GetComponent<Collider>());
			Renderer flapRend = flap.GetComponent<Renderer>();
			if (flapRend != null) flapRend.material.color = new Color32(204, 174, 126, 255);

			_slotBagVisuals[slotIndex] = bagRoot;
		}

		private void ClearBagVisual(int slotIndex)
		{
			if (_slotBagVisuals[slotIndex] != null)
			{
				Destroy(_slotBagVisuals[slotIndex]);
				_slotBagVisuals[slotIndex] = null;
			}
		}

		private void EnsureDefaultSlotPoints()
		{
			if (packageSlotPoints != null && packageSlotPoints.Length == MaxSlots) return;
			packageSlotPoints = new Transform[MaxSlots];
			for (int i = 0; i < MaxSlots; i++)
			{
				string slotName = $"BagSlot_{i}";
				Transform existing = transform.Find(slotName);
				if (existing == null)
				{
					GameObject go = new GameObject(slotName);
					go.transform.SetParent(transform, false);
					go.transform.localPosition = new Vector3((i - 1) * 0.34f, 0.96f, 0f);
					existing = go.transform;
				}
				packageSlotPoints[i] = existing;
			}
		}
	}
}
