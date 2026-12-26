using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Opsi 1 ("Nota Dapur & Papan Kayu") UI Toolkit overlay for Kios:
    /// 1) Top-center hanging paper Order Ticket Rail (Dine-In cream tickets + Ojol green-striped tickets).
    /// 2) Right-side slide-in Incoming Ojol Notification card with 12s timer and TERIMA/TOLAK buttons.
    /// Respects Screen.safeArea and keeps root pickingMode=Ignore so 3D/HUD taps are never blocked.
    /// </summary>
    public class OrderTicketHudUI : MonoBehaviour
    {
        public static OrderTicketHudUI Instance { get; private set; }

        [Header("UI Toolkit Assets")]
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private PanelSettings panelSettingsAsset;
        [SerializeField] private VisualTreeAsset hudUxml;

        private VisualElement _root;
        private VisualElement _railWrap;
        private VisualElement _ticketContainer;

        private VisualElement _notifCard;
        private Label _notifCode;
        private VisualElement _notifIcon;
        private Label _notifDish;
        private Label _notifNet;
        private VisualElement _notifTimerFill;
        private Button _notifAcceptBtn;
        private Button _notifRejectBtn;

        private OjolOrderManager _ojolMgr;
        private CustomerQueueManager _queueMgr;
        private SmartphoneUI _smartphoneUi;
        private PlayerCarryInteractor _playerInteractor;
        private int _shownPendingOrderId = -1;
        private float _refreshTimer;
        private Rect _lastSafeArea;
        private bool _isBuilt;

        private readonly List<VisualElement> _ticketElements = new List<VisualElement>(6);
        private readonly HashSet<string> _seenTicketKeys = new HashSet<string>();
        private readonly HashSet<string> _currentTicketKeys = new HashSet<string>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureBuilt();
        }

        private void OnEnable()
        {
            ResolveManagers();
            if (_ojolMgr != null) _ojolMgr.OnOrdersChanged += RefreshAll;
        }

        private void OnDisable()
        {
            if (_ojolMgr != null) _ojolMgr.OnOrdersChanged -= RefreshAll;
        }

        private void OnDestroy()
        {
            if (_notifAcceptBtn != null) _notifAcceptBtn.clicked -= HandleAcceptClicked;
            if (_notifRejectBtn != null) _notifRejectBtn.clicked -= HandleRejectClicked;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            ResolveManagers();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            RefreshAll();
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            _queueMgr = null;
            _smartphoneUi = null;
            _playerInteractor = null;
            _seenTicketKeys.Clear();
            ResolveManagers();
            RefreshAll();
        }

        private void Update()
        {
            if (!_isBuilt) return;
            ApplySafeAreaIfNeeded();

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.25f;
                RefreshAll();
            }
        }

        private void ResolveManagers()
        {
            if (_ojolMgr == null)
            {
                _ojolMgr = OjolOrderManager.Instance ?? FindAnyObjectByType<OjolOrderManager>();
                if (_ojolMgr != null)
                {
                    _ojolMgr.OnOrdersChanged -= RefreshAll;
                    _ojolMgr.OnOrdersChanged += RefreshAll;
                }
            }
            if (_queueMgr == null)
            {
                _queueMgr = CustomerQueueManager.ActiveInstance ?? FindAnyObjectByType<CustomerQueueManager>();
            }
            if (_smartphoneUi == null)
            {
                _smartphoneUi = FindAnyObjectByType<SmartphoneUI>();
            }
            if (_playerInteractor == null)
            {
                _playerInteractor = FindAnyObjectByType<PlayerCarryInteractor>();
            }
        }

        public void RefreshAll()
        {
            EnsureBuilt();
            if (!_isBuilt) return;

            bool hideForModal = (_smartphoneUi != null && _smartphoneUi.IsPhoneOpen)
                || CozyDialogueUI.IsDialogueOpen;

            RefreshTicketRail(hideForModal);
            RefreshIncomingNotif(hideForModal);
        }

        private void RefreshTicketRail(bool hideForModal)
        {
            if (_railWrap == null || _ticketContainer == null) return;

            if (hideForModal)
            {
                _railWrap.RemoveFromClassList("ticket-rail-wrap--visible");
                return;
            }

            _ticketContainer.Clear();
            _ticketElements.Clear();
            _currentTicketKeys.Clear();

            RecipeDefinition heldCookedRecipe = (_playerInteractor != null && _playerInteractor.HasItem &&
                                                 _playerInteractor.HeldItem.State == KitchenItemState.Cooked)
                ? _playerInteractor.HeldItem.Recipe
                : null;

            int totalShown = 0;

            // 1) Dine-In active orders
            IReadOnlyList<CustomerAgent> queue = _queueMgr != null ? _queueMgr.ActiveQueue : null;
            if (queue != null)
            {
                for (int i = 0; i < queue.Count && totalShown < 5; i++)
                {
                    CustomerAgent c = queue[i];
                    if (c == null || c.RequestedRecipe == null) continue;
                    if (c.State != CustomerState.WaitingInQueue || !c.HasPlacedOrder) continue;

                    string tag = c.RemainingQuantity > 1 ? $"A{i + 1} · x{c.RemainingQuantity}" : $"A{i + 1}";
                    string key = $"D_{c.GetInstanceID()}_{c.RequestedRecipe.RecipeId}";
                    float ratio = Mathf.Clamp01(c.PatienceRatio);
                    bool isMatch = heldCookedRecipe != null && heldCookedRecipe == c.RequestedRecipe;
                    AddTicket(
                        key: key,
                        isOjol: false,
                        tag: tag,
                        recipe: c.RequestedRecipe,
                        statusLabel: null,
                        ratio: ratio,
                        isMatchHighlight: isMatch,
                        index: totalShown);
                    totalShown++;
                }
            }

            // 2) Accepted / Cooking / Waiting Ojol orders
            IReadOnlyList<OjolOrder> orders = _ojolMgr != null ? _ojolMgr.ActiveOrders : null;
            if (orders != null)
            {
                for (int i = 0; i < orders.Count && totalShown < 6; i++)
                {
                    OjolOrder o = orders[i];
                    if (o == null || o.Recipe == null || o.Status == OjolOrderStatus.Pending) continue;

                    string status = o.Status == OjolOrderStatus.Accepted
                        ? "Masak"
                        : (o.Status == OjolOrderStatus.WaitingForDriver ? "Tunggu" : "OTW");
                    string key = $"O_{o.OrderId}";
                    float ratio = o.MaxTime > 0.05f ? Mathf.Clamp01(o.TimeRemaining / o.MaxTime) : 1f;
                    bool isMatch = heldCookedRecipe != null && heldCookedRecipe == o.Recipe;
                    AddTicket(
                        key: key,
                        isOjol: true,
                        tag: "OJOL",
                        recipe: o.Recipe,
                        statusLabel: status,
                        ratio: ratio,
                        isMatchHighlight: isMatch,
                        index: totalShown);
                    totalShown++;
                }
            }

            _seenTicketKeys.Clear();
            foreach (string k in _currentTicketKeys) _seenTicketKeys.Add(k);

            _railWrap.EnableInClassList("ticket-rail-wrap--visible", totalShown > 0);
        }

        private void AddTicket(string key, bool isOjol, string tag, RecipeDefinition recipe, string statusLabel, float ratio, bool isMatchHighlight, int index)
        {
            bool isNew = !_seenTicketKeys.Contains(key);
            _currentTicketKeys.Add(key);

            VisualElement card = new VisualElement();
            card.pickingMode = PickingMode.Ignore;
            card.AddToClassList("nota-ticket");
            card.AddToClassList((index % 2 == 0) ? "nota-ticket--tilt-l" : "nota-ticket--tilt-r");
            if (isOjol) card.AddToClassList("nota-ticket--ojol");
            if (isMatchHighlight) card.AddToClassList("nota-ticket--match");

            // Pop-in animation for newly arrived tickets
            if (isNew)
            {
                card.AddToClassList("nota-ticket--pop-init");
                card.schedule.Execute(() => card.RemoveFromClassList("nota-ticket--pop-init")).StartingIn(16);
            }

            VisualElement pin = new VisualElement();
            pin.pickingMode = PickingMode.Ignore;
            pin.AddToClassList("nota-pin");
            card.Add(pin);

            Label tagLbl = new Label(tag);
            tagLbl.pickingMode = PickingMode.Ignore;
            tagLbl.AddToClassList("nota-tag");
            if (isOjol) tagLbl.AddToClassList("nota-tag--ojol");
            card.Add(tagLbl);

            VisualElement icon = new VisualElement();
            icon.pickingMode = PickingMode.Ignore;
            icon.AddToClassList("nota-icon");
            if (recipe.Icon != null)
            {
                icon.style.backgroundImage = new StyleBackground(recipe.Icon);
            }
            else
            {
                icon.style.backgroundColor = recipe.DishColor;
            }
            card.Add(icon);

            Label dishLbl = new Label(recipe.DisplayName);
            dishLbl.pickingMode = PickingMode.Ignore;
            dishLbl.AddToClassList("nota-dish");
            card.Add(dishLbl);

            // Row of small ingredient icons (PlateUp! style)
            if (recipe.RequiredIngredients != null && recipe.RequiredIngredients.Count > 0)
            {
                VisualElement ingRow = new VisualElement();
                ingRow.pickingMode = PickingMode.Ignore;
                ingRow.AddToClassList("nota-ing-row");
                for (int i = 0; i < recipe.RequiredIngredients.Count && i < 4; i++)
                {
                    IngredientDefinition ingDef = recipe.RequiredIngredients[i].Ingredient;
                    if (ingDef == null || ingDef.Icon == null) continue;
                    VisualElement ingIcon = new VisualElement();
                    ingIcon.pickingMode = PickingMode.Ignore;
                    ingIcon.AddToClassList("nota-ing-icon");
                    ingIcon.style.backgroundImage = new StyleBackground(ingDef.Icon);
                    ingRow.Add(ingIcon);
                }
                card.Add(ingRow);
            }

            if (!string.IsNullOrEmpty(statusLabel))
            {
                Label stLbl = new Label(statusLabel);
                stLbl.pickingMode = PickingMode.Ignore;
                stLbl.AddToClassList("nota-status");
                card.Add(stLbl);
            }

            VisualElement track = new VisualElement();
            track.pickingMode = PickingMode.Ignore;
            track.AddToClassList("nota-bar-track");

            VisualElement fill = new VisualElement();
            fill.pickingMode = PickingMode.Ignore;
            fill.AddToClassList("nota-bar-fill");
            if (ratio <= 0.28f) fill.AddToClassList("nota-bar-fill--low");
            else if (ratio <= 0.55f) fill.AddToClassList("nota-bar-fill--warn");
            fill.style.width = new Length(Mathf.Clamp(ratio * 100f, 4f, 100f), LengthUnit.Percent);

            track.Add(fill);
            card.Add(track);

            _ticketContainer.Add(card);
            _ticketElements.Add(card);
        }

        private void RefreshIncomingNotif(bool hideForModal)
        {
            if (_notifCard == null) return;

            OjolOrder pending = (!hideForModal && _ojolMgr != null) ? _ojolMgr.CurrentPendingOrder : null;
            if (pending == null || pending.Recipe == null)
            {
                _shownPendingOrderId = -1;
                _notifCard.RemoveFromClassList("ojol-notif-card--open");
                _notifCard.RemoveFromClassList("ojol-notif-card--visible");
                return;
            }

            _shownPendingOrderId = pending.OrderId;
            if (_notifCode != null) _notifCode.text = $"#OJ-{pending.OrderId}";
            if (_notifDish != null) _notifDish.text = pending.Recipe.DisplayName;
            if (_notifNet != null) _notifNet.text = $"Terima Bersih: Rp {pending.NetPay:N0}";

            if (_notifIcon != null)
            {
                if (pending.Recipe.Icon != null)
                {
                    _notifIcon.style.backgroundImage = new StyleBackground(pending.Recipe.Icon);
                    _notifIcon.style.backgroundColor = Color.clear;
                }
                else
                {
                    _notifIcon.style.backgroundImage = StyleKeyword.None;
                    _notifIcon.style.backgroundColor = pending.Recipe.DishColor;
                }
            }

            if (_notifTimerFill != null)
            {
                float ratio = pending.MaxTime > 0.05f ? Mathf.Clamp01(pending.TimeRemaining / pending.MaxTime) : 0f;
                _notifTimerFill.style.width = new Length(ratio * 100f, LengthUnit.Percent);
                _notifTimerFill.style.backgroundColor = (Color)(ratio < 0.30f
                    ? new Color32(200, 75, 49, 255)
                    : new Color32(232, 168, 56, 255));
            }

            if (!_notifCard.ClassListContains("ojol-notif-card--visible"))
            {
                _notifCard.AddToClassList("ojol-notif-card--visible");
                _notifCard.schedule.Execute(() =>
                {
                    if (_shownPendingOrderId == pending.OrderId)
                    {
                        _notifCard.AddToClassList("ojol-notif-card--open");
                    }
                }).StartingIn(16);
            }
            else
            {
                _notifCard.AddToClassList("ojol-notif-card--open");
            }
        }

        private void HandleAcceptClicked()
        {
            if (_ojolMgr != null && _shownPendingOrderId >= 0)
            {
                _ojolMgr.AcceptOrder(_shownPendingOrderId);
                RefreshAll();
            }
        }

        private void HandleRejectClicked()
        {
            if (_ojolMgr != null && _shownPendingOrderId >= 0)
            {
                _ojolMgr.RejectOrder(_shownPendingOrderId);
                RefreshAll();
            }
        }

        private void ApplySafeAreaIfNeeded()
        {
            Rect sa = Screen.safeArea;
            if (sa == _lastSafeArea || _root == null || Screen.width <= 0 || Screen.height <= 0) return;
            _lastSafeArea = sa;

            float topInset = Mathf.Max(0f, (Screen.height - sa.yMax) / Screen.height * 832f);
            float leftInset = Mathf.Max(0f, sa.xMin / Screen.width * 1480f);
            float rightInset = Mathf.Max(0f, (Screen.width - sa.xMax) / Screen.width * 1480f);
            if (_railWrap != null)
            {
                _railWrap.style.top = 186f + topInset;
                _railWrap.style.left = 24f + leftInset;
            }
            if (_notifCard != null)
            {
                _notifCard.style.top = 118f + topInset;
                _notifCard.style.right = 24f + rightInset;
            }
        }

        private void EnsureBuilt()
        {
            if (_isBuilt && _ticketContainer != null) return;

#if UNITY_EDITOR
            if (hudUxml == null)
            {
                hudUxml = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Toolkit/OrderTicketHud.uxml");
            }
            if (panelSettingsAsset == null)
            {
                panelSettingsAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/Toolkit/OrderTicketPanelSettings.asset");
                if (panelSettingsAsset == null)
                {
                    panelSettingsAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/Toolkit/SmartphoneWarungPanelSettings.asset");
                }
            }
#endif

            if (uiDocument == null)
            {
                uiDocument = GetComponent<UIDocument>();
                if (uiDocument == null) uiDocument = gameObject.AddComponent<UIDocument>();
            }
            if (panelSettingsAsset != null && uiDocument.panelSettings == null)
            {
                uiDocument.panelSettings = panelSettingsAsset;
            }
            if (hudUxml != null && uiDocument.visualTreeAsset == null)
            {
                uiDocument.visualTreeAsset = hudUxml;
            }

            uiDocument.sortingOrder = 95;

            _root = uiDocument.rootVisualElement;
            if (_root == null) return;

            if (_root.childCount == 0 && hudUxml != null)
            {
                hudUxml.CloneTree(_root);
            }

            _railWrap = _root.Q<VisualElement>("TicketRailWrap");
            _ticketContainer = _root.Q<VisualElement>("TicketListContainer");
            _notifCard = _root.Q<VisualElement>("OjolNotifCard");
            _notifCode = _root.Q<Label>("NotifOrderCode");
            _notifIcon = _root.Q<VisualElement>("NotifDishIcon");
            _notifDish = _root.Q<Label>("NotifDishName");
            _notifNet = _root.Q<Label>("NotifNetPay");
            _notifTimerFill = _root.Q<VisualElement>("NotifTimerFill");
            _notifAcceptBtn = _root.Q<Button>("NotifAcceptBtn");
            _notifRejectBtn = _root.Q<Button>("NotifRejectBtn");

            if (_notifAcceptBtn != null)
            {
                _notifAcceptBtn.focusable = false;
                _notifAcceptBtn.clicked -= HandleAcceptClicked;
                _notifAcceptBtn.clicked += HandleAcceptClicked;
            }
            if (_notifRejectBtn != null)
            {
                _notifRejectBtn.focusable = false;
                _notifRejectBtn.clicked -= HandleRejectClicked;
                _notifRejectBtn.clicked += HandleRejectClicked;
            }

            _isBuilt = _ticketContainer != null && _notifCard != null;
        }
    }
}
