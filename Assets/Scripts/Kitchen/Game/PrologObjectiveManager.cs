using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Modular Quest & Chapter Objective Manager driven by QuestChapterDefinition / QuestStepDefinition assets.
    /// Persists activeChapterId, activeStepIndex, and prologStep (backwards-compatible) in GameSaveData,
    /// rendering the compact collapsible Quest HUD pill without blocking tutorial popups.
    /// </summary>
    public class PrologObjectiveManager : MonoBehaviour
    {
        public const string DefaultChapterAssetPath = "Assets/Data/Quests/Chapter0_Prolog/Chapter0_Prolog.asset";

        public static PrologObjectiveManager Instance { get; private set; }

        [Header("UI Toolkit Assets")]
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private PanelSettings panelSettingsAsset;
        [SerializeField] private VisualTreeAsset hudUxml;

        [Header("Modular Quest Chapter")]
        [SerializeField] private QuestChapterDefinition activeChapterAsset;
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
        private QuestChapterDefinition _runtimeFallbackChapter;
        private SmartphoneUI _cachedPhone;
        private bool _wasOverlayBlocking;

        public QuestChapterDefinition ActiveChapter => ResolveActiveChapter();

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

            bool blocked = IsOverlayBlockingHud();
            if (blocked != _wasOverlayBlocking)
            {
                _wasOverlayBlocking = blocked;
                RefreshObjectiveHud();
            }
        }

        public void ConfigureAssets(PanelSettings settings, VisualTreeAsset uxml)
        {
            panelSettingsAsset = settings;
            hudUxml = uxml;
            _isBuilt = false;
            EnsureBuilt();
        }

        public void SetActiveChapterAsset(QuestChapterDefinition chapter)
        {
            activeChapterAsset = chapter;
            RefreshObjectiveHud();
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

            // Fresh new save starting outside Kosan -> redirect smoothly to KosanPlayer first
            if (redirectFreshSaveToKosan &&
                !_redirectedToKosan &&
                session.IsNewGameSession &&
                GetCurrentStepIndex(session.CurrentData) == 0 &&
                !IsKosanScene(sceneName))
            {
                _redirectedToKosan = true;
                session.TransitionToScene("KosanPlayer", "InsideKosan");
                yield break;
            }

            while (session.IsTransitioning)
            {
                yield return null;
            }

            QuestStepDefinition step = GetCurrentStep(out int idx, out QuestChapterDefinition chapter);
            if (step != null)
            {
                if (step.objectiveType == QuestObjectiveType.IntroDialogue && IsKosanScene(sceneName))
                {
                    KosanPrologActorController actor = FindAnyObjectByType<KosanPrologActorController>(FindObjectsInactive.Include);
                    if (actor == null && !_prologDialoguePlaying)
                    {
                        DialogueLine[] lines = (step.introDialogue != null && step.introDialogue.Length > 0)
                            ? step.introDialogue
                            : BuildDefaultPakBudiLines();
                        _prologDialoguePlaying = true;
                        CozyDialogueUI.GetOrCreate().ShowSequence(lines, () =>
                        {
                            _prologDialoguePlaying = false;
                            CompleteIntroDialogueStep();
                        });
                        yield break;
                    }
                }
                else if (step.objectiveType == QuestObjectiveType.EnterScene && MatchesScene(sceneName, step.targetParam))
                {
                    CompleteCurrentStep(chapter, idx, step);
                }
                else if (step.objectiveType == QuestObjectiveType.BuyIngredient && CheckIngredientTargetsOwned(step.targetParam))
                {
                    CompleteCurrentStep(chapter, idx, step);
                }
                else if (step.objectiveType == QuestObjectiveType.ServeCustomer &&
                         session.CurrentData.dailyCustomersSatisfied >= Mathf.Max(1, step.requiredCount))
                {
                    CompleteCurrentStep(chapter, idx, step);
                }
            }

            CheckWeeklyRentReminder();
            RefreshObjectiveHud();
        }

        // =====================================================================
        // Gameplay Objective Hooks
        // =====================================================================

        public void CompleteIntroDialogueStep()
        {
            QuestStepDefinition step = GetCurrentStep(out int idx, out QuestChapterDefinition chapter);
            if (step != null && step.objectiveType == QuestObjectiveType.IntroDialogue)
            {
                CompleteCurrentStep(chapter, idx, step);
            }
        }

        public void NotifySmartphoneOpened()
        {
            QuestStepDefinition step = GetCurrentStep(out int idx, out QuestChapterDefinition chapter);
            if (step != null && step.objectiveType == QuestObjectiveType.OpenSmartphone)
            {
                CompleteCurrentStep(chapter, idx, step);
            }
        }

        public void NotifyEditModeUsed()
        {
            QuestStepDefinition step = GetCurrentStep(out int idx, out QuestChapterDefinition chapter);
            if (step != null && step.objectiveType == QuestObjectiveType.EnterEditMode)
            {
                CompleteCurrentStep(chapter, idx, step);
            }
        }

        public void NotifyRiceCooked()
        {
            QuestStepDefinition step = GetCurrentStep(out int idx, out QuestChapterDefinition chapter);
            if (step != null && step.objectiveType == QuestObjectiveType.CookRice)
            {
                CompleteCurrentStep(chapter, idx, step);
            }
        }

        public void NotifyDishCooked(string recipeId)
        {
            QuestStepDefinition step = GetCurrentStep(out int idx, out QuestChapterDefinition chapter);
            if (step != null && step.objectiveType == QuestObjectiveType.CookRecipe)
            {
                if (string.IsNullOrWhiteSpace(step.targetParam) || MatchesRecipeId(recipeId, step.targetParam))
                {
                    CompleteCurrentStep(chapter, idx, step);
                }
            }
        }

        public void NotifyCustomerServed()
        {
            GameSessionManager session = GameSessionManager.Instance;
            if (session == null || session.CurrentData == null) return;

            QuestStepDefinition step = GetCurrentStep(out int idx, out QuestChapterDefinition chapter);
            if (step != null && step.objectiveType == QuestObjectiveType.ServeCustomer)
            {
                int req = Mathf.Max(1, step.requiredCount);
                int nextProg = Mathf.Max(0, session.CurrentData.activeStepProgress) + 1;
                if (nextProg >= req)
                {
                    CompleteCurrentStep(chapter, idx, step);
                }
                else
                {
                    session.SetQuestProgress(chapter.chapterId, idx, nextProg);
                    RefreshObjectiveHud();
                }
            }
        }

        private void CompleteCurrentStep(QuestChapterDefinition chapter, int stepIndex, QuestStepDefinition step)
        {
            GameSessionManager session = GameSessionManager.Instance;
            if (session == null || session.CurrentData == null || chapter == null || step == null) return;

            int currentIdx = GetCurrentStepIndex(session.CurrentData);
            if (currentIdx != stepIndex) return;

            if (step.rewardMoney > 0)
            {
                session.AddMoney(step.rewardMoney);
            }

            int totalSteps = chapter.steps != null ? chapter.steps.Count : 0;
            int nextIdx = stepIndex + 1;
            bool chapterFinished = nextIdx >= totalSteps;

            if (chapterFinished)
            {
                if (chapter.nextChapter != null && chapter.nextChapter.steps != null && chapter.nextChapter.steps.Count > 0)
                {
                    activeChapterAsset = chapter.nextChapter;
                    session.SetQuestProgress(chapter.nextChapter.chapterId, 0, 0, chapter.chapterId);
                }
                else
                {
                    session.SetQuestProgress(chapter.chapterId, nextIdx, 0, chapter.chapterId);
                }

                AudioManager.Instance?.PlaySfx(AudioManager.Instance.upgradeChime);
            }
            else
            {
                session.SetQuestProgress(chapter.chapterId, nextIdx, 0);
            }

            string toastMsg = !string.IsNullOrEmpty(step.completionToast)
                ? step.completionToast
                : (!chapterFinished && chapter.steps[nextIdx] != null
                    ? $"Misi Baru: {chapter.steps[nextIdx].questTitle}"
                    : "Prolog Selesai! Selamat berjualan di Sinarjaya!");

            ShowToast(toastMsg);
            RefreshObjectiveHud();

            if (!chapterFinished)
            {
                QuestStepDefinition nextStep = chapter.steps[nextIdx];
                if (nextStep != null)
                {
                    if (nextStep.objectiveType == QuestObjectiveType.EnterScene &&
                        MatchesScene(SceneManager.GetActiveScene().name, nextStep.targetParam))
                    {
                        CompleteCurrentStep(chapter, nextIdx, nextStep);
                    }
                    else if (nextStep.objectiveType == QuestObjectiveType.BuyIngredient &&
                             CheckIngredientTargetsOwned(nextStep.targetParam))
                    {
                        CompleteCurrentStep(chapter, nextIdx, nextStep);
                    }
                }
            }
        }

        // =====================================================================
        // Session Subscription & Passive Checks
        // =====================================================================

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
                QuestStepDefinition step = GetCurrentStep(out int idx, out QuestChapterDefinition chapter);
                if (step != null)
                {
                    if (step.objectiveType == QuestObjectiveType.BuyIngredient && CheckIngredientTargetsOwned(step.targetParam))
                    {
                        CompleteCurrentStep(chapter, idx, step);
                    }
                    else if (step.objectiveType == QuestObjectiveType.ServeCustomer &&
                             session.CurrentData.dailyCustomersSatisfied >= Mathf.Max(1, step.requiredCount))
                    {
                        CompleteCurrentStep(chapter, idx, step);
                    }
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
            if (GetCurrentStepIndex(session.CurrentData) < 1) return;

            int day = Mathf.Max(1, session.CurrentData.dayNumber);
            int due = Mathf.Max(1, session.CurrentData.nextRentDueDay);
            if (day >= due && (!_rentToastShownToday || _lastRentToastDay != day))
            {
                _rentToastShownToday = true;
                _lastRentToastDay = day;
                ShowToast("Sewa Mingguan jatuh tempo! Bayar di HP > Bank.");
            }
        }

        // =====================================================================
        // Quest HUD Rendering
        // =====================================================================

        public void RefreshObjectiveHud()
        {
            EnsureBuilt();
            if (_card == null) return;

            GameSessionManager session = GameSessionManager.Instance;
            if (session == null || session.CurrentData == null)
            {
                _card.EnableInClassList("obj-card--visible", false);
                return;
            }

            QuestStepDefinition step = GetCurrentStep(out int idx, out QuestChapterDefinition chapter);
            bool blocked = IsOverlayBlockingHud();
            bool shouldShow = !blocked && step != null && step.objectiveType != QuestObjectiveType.IntroDialogue;

            _card.EnableInClassList("obj-card--visible", shouldShow);
            if (!shouldShow) return;

            int displayTotal = 0;
            int displayCurrent = 0;
            if (chapter != null && chapter.steps != null)
            {
                for (int i = 0; i < chapter.steps.Count; i++)
                {
                    QuestStepDefinition s = chapter.steps[i];
                    if (s == null || s.objectiveType == QuestObjectiveType.IntroDialogue) continue;
                    displayTotal++;
                    if (i <= idx) displayCurrent++;
                }
            }

            if (_badge != null) _badge.text = $"MISI {Mathf.Max(1, displayCurrent)}/{Mathf.Max(1, displayTotal)}";
            if (_title != null) _title.text = step.questTitle;
            if (_desc != null)
            {
                int req = Mathf.Max(1, step.requiredCount);
                _desc.text = req > 1
                    ? $"{step.questDescription} ({Mathf.Min(session.CurrentData.activeStepProgress, req)}/{req})"
                    : step.questDescription;
            }
            if (_chevron != null) _chevron.text = _isCollapsed ? "▼" : "▲";
            _card.EnableInClassList("obj-card--collapsed", _isCollapsed);
        }

        public void ShowToast(string message, float duration = 3.2f)
        {
            EnsureBuilt();
            if (_toast == null || _toastText == null || string.IsNullOrEmpty(message)) return;
            _toastText.text = message;
            _toast.AddToClassList("prolog-toast--visible");
            _toastTimer = Mathf.Max(1.5f, duration);
        }

        private bool IsOverlayBlockingHud()
        {
            if (CozyDialogueUI.IsDialogueOpen) return true;
            if (_cachedPhone == null)
            {
                _cachedPhone = FindAnyObjectByType<SmartphoneUI>(FindObjectsInactive.Include);
            }
            return _cachedPhone != null && _cachedPhone.IsPhoneOpen;
        }

        private void HandleToggleCollapse()
        {
            _isCollapsed = !_isCollapsed;
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.7f);
            RefreshObjectiveHud();
        }

        // =====================================================================
        // Chapter & Condition Helpers
        // =====================================================================

        private QuestStepDefinition GetCurrentStep(out int stepIndex, out QuestChapterDefinition chapter)
        {
            chapter = ResolveActiveChapter();
            stepIndex = 0;
            GameSessionManager session = GameSessionManager.Instance;
            if (session == null || session.CurrentData == null || chapter == null || chapter.steps == null)
            {
                return null;
            }

            stepIndex = GetCurrentStepIndex(session.CurrentData);
            if (stepIndex < 0 || stepIndex >= chapter.steps.Count)
            {
                return null;
            }
            return chapter.steps[stepIndex];
        }

        private static int GetCurrentStepIndex(GameSaveData data)
        {
            if (data == null) return 0;
            return Mathf.Max(data.activeStepIndex, data.prologStep);
        }

        private QuestChapterDefinition ResolveActiveChapter()
        {
            GameSessionManager session = GameSessionManager.Instance;
            string savedChapterId = session != null && session.CurrentData != null
                ? session.CurrentData.activeChapterId
                : string.Empty;

            if (activeChapterAsset != null)
            {
                if (string.IsNullOrEmpty(savedChapterId) ||
                    string.Equals(activeChapterAsset.chapterId, savedChapterId, StringComparison.OrdinalIgnoreCase))
                {
                    return activeChapterAsset;
                }
                if (activeChapterAsset.nextChapter != null &&
                    string.Equals(activeChapterAsset.nextChapter.chapterId, savedChapterId, StringComparison.OrdinalIgnoreCase))
                {
                    activeChapterAsset = activeChapterAsset.nextChapter;
                    return activeChapterAsset;
                }
            }

#if UNITY_EDITOR
            if (activeChapterAsset == null)
            {
                activeChapterAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<QuestChapterDefinition>(DefaultChapterAssetPath);
                if (activeChapterAsset != null) return activeChapterAsset;
            }
#endif

            if (_runtimeFallbackChapter == null)
            {
                _runtimeFallbackChapter = BuildRuntimeFallbackChapter0();
            }
            return _runtimeFallbackChapter;
        }

        private static bool CheckIngredientTargetsOwned(string targetParam)
        {
            if (string.IsNullOrWhiteSpace(targetParam))
            {
                return CountOwnedIngredient("beras_raw") > 0 && CountOwnedIngredient("telur_raw") > 0;
            }

            string[] ids = targetParam.Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries);
            if (ids.Length == 0) return false;

            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i].Trim();
                if (!string.IsNullOrEmpty(id) && CountOwnedIngredient(id) <= 0)
                {
                    return false;
                }
            }
            return true;
        }

        private static int CountOwnedIngredient(string ingredientId)
        {
            int total = 0;
            GameSessionManager session = GameSessionManager.Instance;
            if (session != null && session.CurrentData != null)
            {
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

        private static int CountInList(List<StockItemData> list, string id)
        {
            if (list == null) return 0;
            int sum = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && string.Equals(list[i].ingredientId, id, StringComparison.OrdinalIgnoreCase))
                {
                    sum += Mathf.Max(0, list[i].quantity);
                }
            }
            return sum;
        }

        private static bool MatchesScene(string activeSceneName, string targetScene)
        {
            if (string.IsNullOrEmpty(activeSceneName) || string.IsNullOrEmpty(targetScene)) return false;
            return activeSceneName.IndexOf(targetScene.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool MatchesRecipeId(string actualRecipeId, string targetParam)
        {
            if (string.IsNullOrEmpty(actualRecipeId) || string.IsNullOrEmpty(targetParam)) return false;
            string normActual = NormalizeRecipeToken(actualRecipeId);
            string normTarget = NormalizeRecipeToken(targetParam);
            return string.Equals(normActual, normTarget, StringComparison.Ordinal);
        }

        private static string NormalizeRecipeToken(string raw)
        {
            string s = raw.Trim();
            if (s.StartsWith("Recipe_", StringComparison.OrdinalIgnoreCase))
            {
                s = s.Substring("Recipe_".Length);
            }
            return s.Replace("_", string.Empty).ToLowerInvariant();
        }

        private static bool IsKosanScene(string name)
        {
            return !string.IsNullOrEmpty(name) && name.IndexOf("Kosan", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static DialogueLine[] BuildDefaultPakBudiLines()
        {
            return new[]
            {
                new DialogueLine(
                    "PROLOG_01",
                    "Pak Budi",
                    "Nak, untuk sewa ruko dan kos total Rp 3.000.000 per bulan—Rp 2.000.000 untuk kios dan Rp 1.000.000 untuk kos ini. Biar ringan bayarnya mingguan ya (Rp 750.000/minggu), kamu bisa bayar melalui <color=#c94a38><b>menu Bank</b></color> yang ada di HP.",
                    useMatchaBadge: false),
                new DialogueLine(
                    "PROLOG_02",
                    "Adit",
                    "Baik Pak, terima kasih sudah membantu pindahan. Saya berharap merintis usaha di sini bisa mengubah hidup saya dan melunasi hutang orang tua saya.",
                    useMatchaBadge: true),
                new DialogueLine(
                    "PROLOG_03",
                    "Pak Budi",
                    "Sip, sekarang kamu bisa cek kiosnya ya. Saya tidak sabar lihat kamu jualan!",
                    useMatchaBadge: false)
            };
        }

        private static QuestChapterDefinition BuildRuntimeFallbackChapter0()
        {
            QuestChapterDefinition ch = ScriptableObject.CreateInstance<QuestChapterDefinition>();
            ch.chapterId = "Chapter0_Prolog";
            ch.chapterTitle = "Prolog";
            ch.steps = new List<QuestStepDefinition>
            {
                MakeFallbackStep("Step_00_DialogPakBudi", "Dialog Pak Budi", "Dengarkan penjelasan Pak Budi tentang sewa dan kios.", QuestObjectiveType.IntroDialogue, "", 1, "Misi Baru: Buka HP Warung!"),
                MakeFallbackStep("Step_01_BukaHP", "Buka HP Warung", "Tekan tombol HP untuk cek menu Bank & info warung.", QuestObjectiveType.OpenSmartphone, "", 1, "Misi Baru: Keluar dari kos ke Kota lalu masuk ke pintu Kios!"),
                MakeFallbackStep("Step_02_KeKios", "Cek Kios Barumu", "Keluar dari kos ke Kota lalu masuk ke pintu Kios.", QuestObjectiveType.EnterScene, "Kios", 1, "Bagus! Sekarang belanja Beras dan Telur di Warung Kelontong."),
                MakeFallbackStep("Step_03_BeliBahan", "Belanja Bahan Nasgor", "Beli Beras dan Telur di Warung Kelontong.", QuestObjectiveType.BuyIngredient, "beras_raw,telur_raw", 1, "Bahan siap! Kembali ke Kios, simpan Beras & masak Nasi."),
                MakeFallbackStep("Step_04_MasakNasi", "Masak Nasi Putih", "Simpan Beras lalu masak Nasi di Rice Cooker.", QuestObjectiveType.CookRice, "", 1, "Nasi matang! Gabungkan Nasi & Telur lalu masak di Wok."),
                MakeFallbackStep("Step_05_MasakNasgor", "Masak Nasi Goreng", "Gabungkan Nasi & Telur lalu masak di Wok.", QuestObjectiveType.CookRecipe, "Recipe_NasiGoreng", 1, "Nasi Goreng siap! Buka Kios dan layani pelanggan pertama."),
                MakeFallbackStep("Step_06_LayaniPelanggan", "Layani Pelanggan Pertama", "Buka Kios dan sajikan Nasi Goreng ke pelanggan.", QuestObjectiveType.ServeCustomer, "", 1, "Prolog Selesai! Selamat berjualan di Sinarjaya!")
            };
            return ch;
        }

        private static QuestStepDefinition MakeFallbackStep(
            string id,
            string title,
            string desc,
            QuestObjectiveType type,
            string param,
            int count,
            string toast)
        {
            QuestStepDefinition s = ScriptableObject.CreateInstance<QuestStepDefinition>();
            s.stepId = id;
            s.questTitle = title;
            s.questDescription = desc;
            s.objectiveType = type;
            s.targetParam = param;
            s.requiredCount = count;
            s.completionToast = toast;
            return s;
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
            _root.pickingMode = PickingMode.Ignore;

            if (_root.childCount == 0 && hudUxml != null)
            {
                hudUxml.CloneTree(_root);
            }

            VisualElement objRoot = _root.Q<VisualElement>("ObjectiveRoot");
            if (objRoot != null) objRoot.pickingMode = PickingMode.Ignore;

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
