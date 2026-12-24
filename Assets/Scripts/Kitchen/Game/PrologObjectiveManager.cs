using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Manages Prolog Chapter 0 ("Nekat di Sinarjaya") greeting dialogue from Pak Budi
    /// and the collapsible 5-step "Misi Aktif" pill HUD persisted in GameSaveData.prologStep.
    /// </summary>
    public class PrologObjectiveManager : MonoBehaviour
    {
        public static PrologObjectiveManager Instance { get; private set; }

        [Header("UI Toolkit Assets")]
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private PanelSettings panelSettingsAsset;
        [SerializeField] private VisualTreeAsset hudUxml;

        [Header("Behavior")]
        [SerializeField] private bool redirectFreshSaveToKosan = true;

        private VisualElement _root;
        private VisualElement _card;
        private Button _toggleBtn;
        private Label _badge;
        private Label _title;
        private Label _chevron;
        private Label _desc;
        private VisualElement _toast;
        private Label _toastText;

        private bool _isBuilt;
        private bool _isCollapsed;
        private bool _prologDialoguePlaying;
        private bool _redirectedToKosan;
        private bool _rentToastShownToday;
        private int _lastRentToastDay = -1;
        private float _toastTimer;
        private GameSessionManager _subscribedSession;

        private static readonly DialogueLine[] PakBudiPrologLines =
        {
            new DialogueLine(
                "PROLOG_01",
                "Pak Budi",
                "Pagi, Dit! Selamat datang di Kampung Sinarjaya. Kamar kos ini sudah beres—itu kasur buat istirahat biar energi pulih lagi.",
                useMatchaBadge: false),
            new DialogueLine(
                "PROLOG_02",
                "Pak Budi",
                "Kios kecilmu ada di jalan depan, dekat Warung Kelontong punya Bapak. Kalau butuh beras, telur, atau bahan harian, mampir aja ke situ.",
                useMatchaBadge: false),
            new DialogueLine(
                "PROLOG_03",
                "Pak Budi",
                "Cicilan modal awal Rp 2.000.000 santai aja, bisa dibayar lewat tab Bank di HP Warung. Bapak juga kasih modal tunai Rp 100.000 buat belanja pertama!",
                useMatchaBadge: false),
            new DialogueLine(
                "PROLOG_04",
                "Adit",
                "Siap, Pak Budi! Makasih banyak bantuannya. Ayo kita mulai usaha dari nol di Sinarjaya!",
                useMatchaBadge: true)
        };

        public static PrologObjectiveManager GetOrCreate()
        {
            if (Instance != null)
            {
                Instance.EnsureBuilt();
                return Instance;
            }

            PrologObjectiveManager existing = FindAnyObjectByType<PrologObjectiveManager>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                existing.EnsureBuilt();
                return existing;
            }

            GameObject prefab = Resources.Load<GameObject>("UI/PrologObjectiveHud");
            if (prefab != null)
            {
                GameObject inst = Instantiate(prefab);
                inst.name = "PrologObjectiveManager";
                PrologObjectiveManager mgr = inst.GetComponent<PrologObjectiveManager>();
                if (mgr != null)
                {
                    DontDestroyOnLoad(inst);
                    Instance = mgr;
                    mgr.EnsureBuilt();
                    return mgr;
                }
            }

            GameObject go = new GameObject("PrologObjectiveManager");
            DontDestroyOnLoad(go);
            PrologObjectiveManager created = go.AddComponent<PrologObjectiveManager>();
            Instance = created;
            created.EnsureBuilt();
            return created;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBoot()
        {
            if (Instance == null)
            {
                GetOrCreate();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureBuilt();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            TrySubscribeSession();
            RefreshObjectiveHud();
            StartCoroutine(EvaluateSceneEntryDelayed(SceneManager.GetActiveScene().name));
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                UnsubscribeSession();
                if (_toggleBtn != null)
                {
                    _toggleBtn.clicked -= HandleToggleCollapse;
                }
                Instance = null;
            }
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toast != null)
                {
                    _toast.RemoveFromClassList("prolog-toast--visible");
                }
            }
        }

        public void ConfigureAssets(PanelSettings settings, VisualTreeAsset uxml)
        {
            panelSettingsAsset = settings;
            hudUxml = uxml;
            _isBuilt = false;
            EnsureBuilt();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TrySubscribeSession();
            RefreshObjectiveHud();
            StartCoroutine(EvaluateSceneEntryDelayed(scene.name));
        }

        private IEnumerator EvaluateSceneEntryDelayed(string sceneName)
        {
            yield return new WaitForSecondsRealtime(0.45f);
            TrySubscribeSession();

            GameSessionManager session = GameSessionManager.Instance;
            if (session == null || session.CurrentData == null)
            {
                yield break;
            }

            // Fresh new save starting from index 0 (Kios) -> move smoothly to KosanPlayer first
            if (redirectFreshSaveToKosan &&
                !_redirectedToKosan &&
                session.IsNewGameSession &&
                session.CurrentData.prologStep == 0 &&
                !IsKosanScene(sceneName))
            {
                _redirectedToKosan = true;
                session.TransitionToScene("KosanPlayer", "InsideKosan");
                yield break;
            }

            // Wait for any fade transition to complete before greeting
            while (session.IsTransitioning)
            {
                yield return null;
            }

            // Trigger Pak Budi greeting when player is in Kosan at prologStep == 0
            if (session.CurrentData.prologStep == 0 && IsKosanScene(sceneName) && !_prologDialoguePlaying)
            {
                _prologDialoguePlaying = true;
                CozyDialogueUI.GetOrCreate().ShowSequence(PakBudiPrologLines, () =>
                {
                    _prologDialoguePlaying = false;
                    session.AdvancePrologStep(0);
                    ShowToast("Misi Baru: Keluar ke Kota & Masuk Kios!");
                    RefreshObjectiveHud();
                });
                yield break;
            }

            // Step 1 -> Entering Kios completes "Masuk ke Kios"
            if (session.CurrentData.prologStep == 1 && IsKiosScene(sceneName))
            {
                session.AdvancePrologStep(1);
                ShowToast("Langkah 1 Selesai! Rapikan Kios lewat Edit Mode.");
            }

            // Step 3 -> Check if player already has Beras & Telur in bag or storage
            if (session.CurrentData.prologStep == 3 && HasBerasAndTelur())
            {
                session.AdvancePrologStep(3);
                ShowToast("Bahan siap! Simpan stok & masak Nasi Goreng.");
            }

            // Step 5 -> Check if already served at least 1 customer today
            if (session.CurrentData.prologStep == 5 && session.CurrentData.dailyCustomersSatisfied >= 1)
            {
                CompleteProlog();
            }

            CheckWeeklyRentReminder();
            RefreshObjectiveHud();
        }

        public void NotifyEditModeUsed()
        {
            GameSessionManager session = GameSessionManager.Instance;
            if (session == null || session.CurrentData == null) return;
            if (session.CurrentData.prologStep == 2)
            {
                session.AdvancePrologStep(2);
                ShowToast("Mantap! Sekarang beli Beras & Telur di Warung Kelontong.");
            }
        }

        public void NotifyDishCooked(string recipeId)
        {
            GameSessionManager session = GameSessionManager.Instance;
            if (session == null || session.CurrentData == null) return;
            if (session.CurrentData.prologStep == 4)
            {
                session.AdvancePrologStep(4);
                ShowToast("Masakan matang! Buka Kios & layani pelanggan pertamamu.");
            }
        }

        public void NotifyCustomerServed()
        {
            GameSessionManager session = GameSessionManager.Instance;
            if (session == null || session.CurrentData == null) return;
            if (session.CurrentData.prologStep == 5)
            {
                CompleteProlog();
            }
        }

        private void CompleteProlog()
        {
            GameSessionManager session = GameSessionManager.Instance;
            if (session == null || session.CurrentData == null) return;
            session.AdvancePrologStep(5);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.upgradeChime);
            ShowToast("Prolog Selesai! Selamat berjualan di Sinarjaya!");
        }

        private void TrySubscribeSession()
        {
            GameSessionManager session = GameSessionManager.Instance;
            if (session == _subscribedSession) return;

            UnsubscribeSession();
            _subscribedSession = session;
            if (_subscribedSession != null)
            {
                _subscribedSession.OnSessionDataChanged += HandleSessionChanged;
                _subscribedSession.OnPrologStepChanged += HandlePrologStepChanged;
            }
        }

        private void UnsubscribeSession()
        {
            if (_subscribedSession != null)
            {
                _subscribedSession.OnSessionDataChanged -= HandleSessionChanged;
                _subscribedSession.OnPrologStepChanged -= HandlePrologStepChanged;
                _subscribedSession = null;
            }
        }

        private void HandleSessionChanged()
        {
            GameSessionManager session = GameSessionManager.Instance;
            if (session != null && session.CurrentData != null)
            {
                if (session.CurrentData.prologStep == 3 && HasBerasAndTelur())
                {
                    session.AdvancePrologStep(3);
                    ShowToast("Bahan siap! Simpan stok & masak Nasi Goreng.");
                }
                else if (session.CurrentData.prologStep == 5 && session.CurrentData.dailyCustomersSatisfied >= 1)
                {
                    CompleteProlog();
                }
                CheckWeeklyRentReminder();
            }
            RefreshObjectiveHud();
        }

        private void HandlePrologStepChanged(int newStep)
        {
            RefreshObjectiveHud();
        }

        private void CheckWeeklyRentReminder()
        {
            GameSessionManager session = GameSessionManager.Instance;
            if (session == null || session.CurrentData == null) return;
            if (session.CurrentData.prologStep < 1) return;

            int day = Mathf.Max(1, session.CurrentData.dayNumber);
            int due = Mathf.Max(1, session.CurrentData.nextRentDueDay);
            if (day >= due && (!_rentToastShownToday || _lastRentToastDay != day))
            {
                _rentToastShownToday = true;
                _lastRentToastDay = day;
                ShowToast($"Sewa Mingguan jatuh tempo! Bayar di HP > Bank.");
            }
        }

        private static bool HasBerasAndTelur()
        {
            return CountOwnedIngredient("beras_raw") > 0 && CountOwnedIngredient("telur_raw") > 0;
        }

        private static int CountOwnedIngredient(string ingredientId)
        {
            int total = 0;
            GameSessionManager session = GameSessionManager.Instance;
            if (session != null && session.CurrentData != null)
            {
                total += CountInList(session.CurrentData.shoppingBag, ingredientId);
                total += CountInList(session.CurrentData.pantryStock, ingredientId);
                total += CountInList(session.CurrentData.chillerStock, ingredientId);
            }

            KitchenStockManager stockMgr = FindAnyObjectByType<KitchenStockManager>();
            if (stockMgr != null)
            {
                var p = stockMgr.GetRawStockMap("pantry");
                if (p != null && p.TryGetValue(ingredientId, out int pq)) total += pq;
                var c = stockMgr.GetRawStockMap("chiller");
                if (c != null && c.TryGetValue(ingredientId, out int cq)) total += cq;
            }
            return total;
        }

        private static int CountInList(System.Collections.Generic.List<StockItemData> list, string id)
        {
            if (list == null) return 0;
            int sum = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && string.Equals(list[i].ingredientId, id, System.StringComparison.OrdinalIgnoreCase))
                {
                    sum += Mathf.Max(0, list[i].quantity);
                }
            }
            return sum;
        }

        public void RefreshObjectiveHud()
        {
            EnsureBuilt();
            if (_card == null) return;

            GameSessionManager session = GameSessionManager.Instance;
            int step = session != null && session.CurrentData != null ? session.CurrentData.prologStep : 6;
            bool shouldShow = step >= 1 && step <= 5;

            _card.EnableInClassList("obj-card--visible", shouldShow);
            if (!shouldShow) return;

            GetObjectiveText(step, out string title, out string desc);
            if (_badge != null) _badge.text = $"MISI {step}/5";
            if (_title != null) _title.text = title;
            if (_desc != null) _desc.text = desc;
            if (_chevron != null) _chevron.text = _isCollapsed ? "▼" : "▲";
            _card.EnableInClassList("obj-card--collapsed", _isCollapsed);
        }

        private static void GetObjectiveText(int step, out string title, out string desc)
        {
            switch (step)
            {
                case 1:
                    title = "Masuk ke Kios";
                    desc = "Keluar ke Kota lalu masuk lewat pintu Kios.";
                    break;
                case 2:
                    title = "Rapikan Kios";
                    desc = "Buka HP > Atur Dapur (Edit Mode) untuk merapikan meja.";
                    break;
                case 3:
                    title = "Belanja Bahan";
                    desc = "Beli Beras & Telur di Warung Kelontong.";
                    break;
                case 4:
                    title = "Masak Nasgor";
                    desc = "Simpan stok ke Chiller/Pantry & masak Nasi Goreng di Wok.";
                    break;
                case 5:
                    title = "Layani 1 Pelanggan";
                    desc = "Buka Kios dan sajikan pesanan pelanggan pertamamu!";
                    break;
                default:
                    title = "Prolog Selesai";
                    desc = string.Empty;
                    break;
            }
        }

        public void ShowToast(string message, float duration = 3.2f)
        {
            EnsureBuilt();
            if (_toast == null || _toastText == null || string.IsNullOrEmpty(message)) return;
            _toastText.text = message;
            _toast.AddToClassList("prolog-toast--visible");
            _toastTimer = Mathf.Max(1.5f, duration);
        }

        private void HandleToggleCollapse()
        {
            _isCollapsed = !_isCollapsed;
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.7f);
            RefreshObjectiveHud();
        }

        private static bool IsKosanScene(string name)
        {
            return !string.IsNullOrEmpty(name) && name.IndexOf("Kosan", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsKiosScene(string name)
        {
            return !string.IsNullOrEmpty(name) && name.IndexOf("Kios", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void EnsureBuilt()
        {
            if (_isBuilt && _card != null) return;

#if UNITY_EDITOR
            if (hudUxml == null)
            {
                hudUxml = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Toolkit/PrologObjectiveHud.uxml");
            }
            if (panelSettingsAsset == null)
            {
                panelSettingsAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/Toolkit/PrologObjectivePanelSettings.asset");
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

            uiDocument.sortingOrder = 120;

            _root = uiDocument.rootVisualElement;
            if (_root == null) return;

            if (_root.childCount == 0 && hudUxml != null)
            {
                hudUxml.CloneTree(_root);
            }

            _card = _root.Q<VisualElement>("ObjectiveCard");
            _toggleBtn = _root.Q<Button>("ObjectiveToggleBtn");
            _badge = _root.Q<Label>("ObjectiveBadge");
            _title = _root.Q<Label>("ObjectiveTitle");
            _chevron = _root.Q<Label>("ObjectiveChevron");
            _desc = _root.Q<Label>("ObjectiveDesc");
            _toast = _root.Q<VisualElement>("PrologToast");
            _toastText = _root.Q<Label>("PrologToastText");

            if (_toggleBtn != null)
            {
                _toggleBtn.focusable = false;
                _toggleBtn.clicked -= HandleToggleCollapse;
                _toggleBtn.clicked += HandleToggleCollapse;
            }

            _isBuilt = _card != null;
        }
    }
}
