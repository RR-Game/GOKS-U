using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Lightweight URP-friendly visual entrance beacon for SceneTransitionStation:
	/// pulsing ground ring, bobbing diamond marker + billboard cozy name pill,
	/// open/closed tinting, and proximity highlight boost.
	/// </summary>
	[RequireComponent(typeof(SceneTransitionStation))]
	public class InteractableEntranceBeacon : MonoBehaviour
	{
		[Header("Layout & Tuning")]
		[SerializeField] private float ringSize = 2.4f;
		[SerializeField] private float markerHeight = 5.8f;
		[SerializeField] private bool autoHeightFromBuilding = true;
		[SerializeField] private float buildingRoofMargin = 0.9f;
		[SerializeField] private float forwardOffset = 1.0f;
		[SerializeField] private Sprite cozyPillSprite;
		[SerializeField] private Font labelFont;

		private SceneTransitionStation _station;
		private GameObject _beaconRoot;
		private Transform _ringTransform;
		private Transform _diamondTransform;
		private Transform _labelCanvasTransform;
		private Image _pillBorderImage;
		private Image _pillFillImage;
		private Text _pillText;

		private Material _ringMaterial;
		private Material _diamondMaterial;
		private Camera _mainCamera;

		private bool _isHighlighted;
		private float _highlightBlend;
		private float _baseGroundY;
		private float _effectiveMarkerHeight;
		private Vector3 _worldAnchorXZ;
		private string _lastLabel;
		private float _statusRefreshTimer;

		private static Texture2D _sharedRingTex;
		private static Mesh _sharedDiamondMesh;
		private static Mesh _sharedQuadMesh;

		private static readonly Color OpenRingColor = new Color(0.95f, 0.78f, 0.24f, 0.72f);
		private static readonly Color OpenMarkerColor = new Color(0.31f, 0.62f, 0.37f, 0.95f);
		private static readonly Color ClosedRingColor = new Color(0.82f, 0.35f, 0.33f, 0.38f);
		private static readonly Color ClosedMarkerColor = new Color(0.62f, 0.34f, 0.33f, 0.75f);

		private static readonly Color WoodDark = new Color32(82, 49, 27, 255);
		private static readonly Color CreamWarm = new Color32(255, 250, 240, 255);
		private static readonly Color WoodText = new Color32(70, 42, 22, 255);

#if UNITY_EDITOR
		private void OnValidate()
		{
			if (cozyPillSprite == null)
			{
				cozyPillSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_PillBar.png");
			}
		}
#endif

		private void Awake()
		{
			_station = GetComponent<SceneTransitionStation>();
			_mainCamera = Camera.main;
			BuildBeaconObjects();
		}

		private void OnEnable()
		{
			if (_beaconRoot != null)
			{
				_beaconRoot.SetActive(true);
				RefreshPositionAndStatus();
			}
		}

		private void OnDisable()
		{
			if (_beaconRoot != null)
			{
				_beaconRoot.SetActive(false);
			}
		}

		private void OnDestroy()
		{
			if (_beaconRoot != null) Destroy(_beaconRoot);
			if (_ringMaterial != null) Destroy(_ringMaterial);
			if (_diamondMaterial != null) Destroy(_diamondMaterial);
		}

		public void SetHighlighted(bool highlighted)
		{
			_isHighlighted = highlighted;
		}

		private void Update()
		{
			if (_beaconRoot == null) return;

			float dt = Time.deltaTime;
			float t = Time.time;

			_highlightBlend = Mathf.MoveTowards(_highlightBlend, _isHighlighted ? 1f : 0f, dt * 7f);

			_statusRefreshTimer -= dt;
			bool isOpen = _station == null || _station.IsCurrentlyOpenPublic;
			if (_statusRefreshTimer <= 0f)
			{
				_statusRefreshTimer = 0.4f;
				RefreshStatusLabel();
			}

			// 1. Ground ring gentle pulse + proximity scale/alpha boost
			float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.6f);
			float ringScale = ringSize * Mathf.Lerp(0.95f, 1.07f, pulse) * Mathf.Lerp(1f, 1.18f, _highlightBlend);
			if (_ringTransform != null)
			{
				_ringTransform.localScale = new Vector3(ringScale, ringScale, 1f);
			}

			if (_ringMaterial != null)
			{
				Color baseRing = isOpen ? OpenRingColor : ClosedRingColor;
				float alphaBoost = Mathf.Lerp(0.75f, 1.0f, pulse) + _highlightBlend * 0.22f;
				baseRing.a = Mathf.Clamp01(baseRing.a * alphaBoost);
				SetMaterialColor(_ringMaterial, baseRing);
			}

			// 2. Floating diamond bobbing + spin + proximity glow
			float bob = Mathf.Sin(t * 2.3f) * 0.14f;
			float markerY = _effectiveMarkerHeight > 0f ? _effectiveMarkerHeight : markerHeight;
			if (_diamondTransform != null)
			{
				_diamondTransform.localPosition = new Vector3(0f, markerY + bob, 0f);
				_diamondTransform.Rotate(Vector3.up, 55f * dt, Space.World);
				float dScale = Mathf.Lerp(0.48f, 0.60f, _highlightBlend);
				_diamondTransform.localScale = Vector3.one * dScale;
			}

			if (_diamondMaterial != null)
			{
				Color baseDiamond = isOpen ? OpenMarkerColor : ClosedMarkerColor;
				if (_highlightBlend > 0.01f)
				{
					baseDiamond = Color.Lerp(baseDiamond, Color.white, _highlightBlend * 0.25f);
				}
				SetMaterialColor(_diamondMaterial, baseDiamond);
			}

			// 3. Billboard pill slightly above diamond
			if (_labelCanvasTransform != null)
			{
				_labelCanvasTransform.localPosition = new Vector3(0f, markerY + 0.78f + bob * 0.6f, 0f);
				float pillScale = 0.0095f * Mathf.Lerp(1f, 1.12f, _highlightBlend);
				_labelCanvasTransform.localScale = Vector3.one * pillScale;
			}
		}

		private void LateUpdate()
		{
			if (_labelCanvasTransform == null) return;
			if (_mainCamera == null) _mainCamera = Camera.main;
			if (_mainCamera != null)
			{
				_labelCanvasTransform.rotation = _mainCamera.transform.rotation;
			}
		}

		private void BuildBeaconObjects()
		{
			ComputeAnchorPosition();

			_beaconRoot = new GameObject($"EntranceBeacon_{gameObject.name}");
			_beaconRoot.transform.position = new Vector3(_worldAnchorXZ.x, _baseGroundY, _worldAnchorXZ.z);

			// 1. Ground Pulse Ring
			GameObject ringGo = new GameObject("GroundRing");
			ringGo.transform.SetParent(_beaconRoot.transform, false);
			ringGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
			ringGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			ringGo.transform.localScale = new Vector3(ringSize, ringSize, 1f);
			_ringTransform = ringGo.transform;

			MeshFilter ringMf = ringGo.AddComponent<MeshFilter>();
			ringMf.sharedMesh = GetOrCreateQuadMesh();
			MeshRenderer ringMr = ringGo.AddComponent<MeshRenderer>();
			_ringMaterial = CreateUnlitTransparentMaterial(GetOrCreateRingTexture(), OpenRingColor);
			ringMr.sharedMaterial = _ringMaterial;
			ringMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			ringMr.receiveShadows = false;

			// 2. Bobbing Diamond Marker
			GameObject diamondGo = new GameObject("FloatingDiamond");
			diamondGo.transform.SetParent(_beaconRoot.transform, false);
			diamondGo.transform.localPosition = new Vector3(0f, markerHeight, 0f);
			diamondGo.transform.localScale = Vector3.one * 0.42f;
			_diamondTransform = diamondGo.transform;

			MeshFilter diaMf = diamondGo.AddComponent<MeshFilter>();
			diaMf.sharedMesh = GetOrCreateDiamondMesh();
			MeshRenderer diaMr = diamondGo.AddComponent<MeshRenderer>();
			_diamondMaterial = CreateUnlitTransparentMaterial(Texture2D.whiteTexture, OpenMarkerColor);
			diaMr.sharedMaterial = _diamondMaterial;
			diaMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			diaMr.receiveShadows = false;

			// 3. Cozy Billboard Place Name Pill
			BuildFloatingPillLabel(_beaconRoot.transform);
			RefreshPositionAndStatus();
		}

		private void BuildFloatingPillLabel(Transform parent)
		{
#if UNITY_EDITOR
			if (cozyPillSprite == null)
			{
				cozyPillSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_PillBar.png");
			}
#endif
			Sprite pillSpr = cozyPillSprite != null ? cozyPillSprite : RuntimeUiFactory.CozyPillSprite;
			Image.Type imgType = pillSpr != null && pillSpr.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;

			GameObject canvasGo = new GameObject("PlaceNamePill", typeof(RectTransform), typeof(Canvas));
			canvasGo.transform.SetParent(parent, false);
			canvasGo.transform.localPosition = new Vector3(0f, markerHeight + 0.68f, 0f);
			canvasGo.transform.localScale = Vector3.one * 0.0085f;
			_labelCanvasTransform = canvasGo.transform;

			Canvas canvas = canvasGo.GetComponent<Canvas>();
			canvas.renderMode = RenderMode.WorldSpace;
			canvas.sortingOrder = 20;

			RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
			canvasRt.sizeDelta = new Vector2(300f, 64f);

			GameObject borderGo = new GameObject("PillBorder", typeof(RectTransform), typeof(Image));
			borderGo.transform.SetParent(canvasGo.transform, false);
			_pillBorderImage = borderGo.GetComponent<Image>();
			_pillBorderImage.sprite = pillSpr;
			_pillBorderImage.type = imgType;
			_pillBorderImage.color = WoodDark;
			_pillBorderImage.raycastTarget = false;
			StretchRect(borderGo.GetComponent<RectTransform>(), 0f);

			GameObject fillGo = new GameObject("PillFill", typeof(RectTransform), typeof(Image));
			fillGo.transform.SetParent(borderGo.transform, false);
			_pillFillImage = fillGo.GetComponent<Image>();
			_pillFillImage.sprite = pillSpr;
			_pillFillImage.type = imgType;
			_pillFillImage.color = CreamWarm;
			_pillFillImage.raycastTarget = false;
			StretchRect(fillGo.GetComponent<RectTransform>(), 4f);

			GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
			textGo.transform.SetParent(fillGo.transform, false);
			_pillText = textGo.GetComponent<Text>();
			_pillText.font = labelFont != null ? labelFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			_pillText.fontSize = 26;
			_pillText.fontStyle = FontStyle.Bold;
			_pillText.color = WoodText;
			_pillText.alignment = TextAnchor.MiddleCenter;
			_pillText.horizontalOverflow = HorizontalWrapMode.Overflow;
			_pillText.raycastTarget = false;
			StretchRect(textGo.GetComponent<RectTransform>(), 8f);
		}

		private void RefreshPositionAndStatus()
		{
			ComputeAnchorPosition();
			if (_beaconRoot != null)
			{
				_beaconRoot.transform.position = new Vector3(_worldAnchorXZ.x, _baseGroundY, _worldAnchorXZ.z);
			}
			RefreshStatusLabel();
		}

		private void RefreshStatusLabel()
		{
			if (_pillText == null || _station == null) return;
			bool isOpen = _station.IsCurrentlyOpenPublic;
			string name = _station.PlaceDisplayName;
			string display = isOpen ? name : $"{name} (Tutup)";

			if (display != _lastLabel)
			{
				_lastLabel = display;
				_pillText.text = display;
			}

			if (_pillFillImage != null)
			{
				_pillFillImage.color = isOpen ? CreamWarm : new Color32(246, 224, 222, 255);
			}
		}

		private void ComputeAnchorPosition()
		{
			Collider col = GetComponent<Collider>();
			Vector3 doorCenter = col != null ? col.bounds.center : transform.position;

			// Majukan posisi marker ke depan pintu / arah trotoar agar lega dari kamera isometrik
			Vector3 fwdXZ = new Vector3(transform.forward.x, 0f, transform.forward.z);
			if (fwdXZ.sqrMagnitude > 0.001f)
			{
				fwdXZ.Normalize();
			}
			else
			{
				fwdXZ = Vector3.forward;
			}
			_worldAnchorXZ = doorCenter + fwdXZ * forwardOffset;

			RaycastHit[] hits = Physics.RaycastAll(new Vector3(_worldAnchorXZ.x, 2.5f, _worldAnchorXZ.z), Vector3.down, 4f);
			float bestY = 0f;
			bool foundGround = false;

			for (int i = 0; i < hits.Length; i++)
			{
				Collider hitCol = hits[i].collider;
				if (hitCol == null || hitCol.isTrigger || hitCol.transform == transform) continue;
				if (hits[i].point.y > 0.65f) continue;

				if (!foundGround || hits[i].point.y > bestY)
				{
					bestY = hits[i].point.y;
					foundGround = true;
				}
			}

			_baseGroundY = foundGround ? bestY : 0.29f;
			_effectiveMarkerHeight = ComputeSafeMarkerHeight(doorCenter);
		}

		private float ComputeSafeMarkerHeight(Vector3 doorCenter)
		{
			float h = Mathf.Max(5.8f, markerHeight);
			if (!autoHeightFromBuilding)
			{
				return h;
			}

			Renderer[] allRenderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
			float tallestTopY = 0f;
			for (int i = 0; i < allRenderers.Length; i++)
			{
				Renderer r = allRenderers[i];
				if (r == null || !r.enabled) continue;
				if (_beaconRoot != null && r.transform.IsChildOf(_beaconRoot.transform)) continue;

				string n = r.gameObject.name;
				if (n.StartsWith("Door_") || n.StartsWith("Road_") || n.StartsWith("Ground") || n.StartsWith("Plane"))
				{
					continue;
				}
				if (r.transform.parent != null && r.transform.parent.name.StartsWith("Door_"))
				{
					continue;
				}

				Bounds b = r.bounds;
				if (b.size.y < 1.8f || b.max.y < 2.5f || b.max.y > 22f) continue;

				float distXZSq = (new Vector2(b.ClosestPoint(doorCenter).x, b.ClosestPoint(doorCenter).z) -
					new Vector2(doorCenter.x, doorCenter.z)).sqrMagnitude;
				if (distXZSq <= 36f && b.max.y > tallestTopY)
				{
					tallestTopY = b.max.y;
				}
			}

			if (tallestTopY > 0f)
			{
				float neededRelHeight = (tallestTopY - _baseGroundY) + buildingRoofMargin;
				h = Mathf.Max(h, neededRelHeight);
			}

			return h;
		}

		private static Material CreateUnlitTransparentMaterial(Texture2D tex, Color color)
		{
			Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
			if (shader == null) shader = Shader.Find("Sprites/Default");

			Material mat = new Material(shader)
			{
				name = "EntranceBeaconMat",
				hideFlags = HideFlags.DontSave
			};

			if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
			if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
			if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
			if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
			if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
			if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
			SetMaterialColor(mat, color);
			mat.renderQueue = 3000;
			return mat;
		}

		private static void SetMaterialColor(Material mat, Color c)
		{
			if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
			if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
		}

		private static Texture2D GetOrCreateRingTexture()
		{
			if (_sharedRingTex != null) return _sharedRingTex;

			const int size = 64;
			_sharedRingTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
			{
				name = "EntranceBeacon_RingTex",
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Bilinear,
				hideFlags = HideFlags.HideAndDontSave
			};

			float half = (size - 1) * 0.5f;
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float dx = (x - half) / half;
					float dy = (y - half) / half;
					float dist = Mathf.Sqrt(dx * dx + dy * dy);

					float ringAlpha = Mathf.Exp(-Mathf.Pow((dist - 0.80f) / 0.11f, 2f));
					float centerGlow = dist < 0.72f ? Mathf.Lerp(0.24f, 0.06f, dist / 0.72f) : 0f;
					float alpha = dist > 0.98f ? 0f : Mathf.Clamp01(Mathf.Max(ringAlpha, centerGlow));
					_sharedRingTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
				}
			}

			_sharedRingTex.Apply(false, true);
			return _sharedRingTex;
		}

		private static Mesh GetOrCreateQuadMesh()
		{
			if (_sharedQuadMesh != null) return _sharedQuadMesh;
			_sharedQuadMesh = new Mesh { name = "EntranceBeacon_Quad", hideFlags = HideFlags.HideAndDontSave };
			_sharedQuadMesh.vertices = new[]
			{
				new Vector3(-0.5f, -0.5f, 0f),
				new Vector3(0.5f, -0.5f, 0f),
				new Vector3(0.5f, 0.5f, 0f),
				new Vector3(-0.5f, 0.5f, 0f)
			};
			_sharedQuadMesh.uv = new[]
			{
				new Vector2(0f, 0f),
				new Vector2(1f, 0f),
				new Vector2(1f, 1f),
				new Vector2(0f, 1f)
			};
			_sharedQuadMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
			_sharedQuadMesh.RecalculateNormals();
			return _sharedQuadMesh;
		}

		private static Mesh GetOrCreateDiamondMesh()
		{
			if (_sharedDiamondMesh != null) return _sharedDiamondMesh;
			_sharedDiamondMesh = new Mesh { name = "EntranceBeacon_Diamond", hideFlags = HideFlags.HideAndDontSave };

			Vector3 top = new Vector3(0f, 0.65f, 0f);
			Vector3 bot = new Vector3(0f, -0.65f, 0f);
			Vector3 n = new Vector3(0f, 0f, 0.42f);
			Vector3 e = new Vector3(0.42f, 0f, 0f);
			Vector3 s = new Vector3(0f, 0f, -0.42f);
			Vector3 w = new Vector3(-0.42f, 0f, 0f);

			_sharedDiamondMesh.vertices = new[] { top, bot, n, e, s, w };
			_sharedDiamondMesh.triangles = new[]
			{
				0, 3, 2,  0, 4, 3,  0, 5, 4,  0, 2, 5,
				1, 2, 3,  1, 3, 4,  1, 4, 5,  1, 5, 2
			};
			_sharedDiamondMesh.RecalculateNormals();
			return _sharedDiamondMesh;
		}

		private static void StretchRect(RectTransform rt, float padding)
		{
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			rt.offsetMin = new Vector2(padding, padding);
			rt.offsetMax = new Vector2(-padding, -padding);
		}
	}
}
