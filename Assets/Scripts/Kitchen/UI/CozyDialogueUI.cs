using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IsometricMobile.Kitchen
{
    [Serializable]
    public struct DialogueLine
    {
        public string LineId;
        public string Speaker;
        public string Text;
        public bool UseMatchaBadge;

        public DialogueLine(string lineId, string speaker, string text, bool useMatchaBadge = false)
        {
            LineId = lineId;
            Speaker = speaker;
            Text = text;
            UseMatchaBadge = useMatchaBadge;
        }
    }

    /// <summary>
    /// Reusable Cozy Pastel-Wood bottom dialogue box powered by UI Toolkit.
    /// Supports typewriter reveal, tap-to-skip/advance, and blocks virtual joystick while open.
    /// </summary>
    public class CozyDialogueUI : MonoBehaviour
    {
        public static CozyDialogueUI Instance { get; private set; }
        public static bool IsDialogueOpen => Instance != null && Instance.IsOpen;

        [Header("UI Toolkit Assets")]
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private PanelSettings panelSettingsAsset;
        [SerializeField] private VisualTreeAsset dialogueUxml;

        [Header("Typewriter")]
        [SerializeField, Range(15f, 120f)] private float charsPerSecond = 44f;

        private VisualElement _backdrop;
        private VisualElement _container;
        private VisualElement _speakerPill;
        private Label _speakerLabel;
        private Label _bodyLabel;
        private Label _continueHint;

        private readonly Queue<DialogueLine> _queue = new Queue<DialogueLine>();
        private readonly List<string> _revealSteps = new List<string>();
        private DialogueLine _currentLine;
        private string _fullText = string.Empty;
        private int _visibleChars;
        private float _typeAccumulator;
        private bool _isTyping;
        private bool _isOpen;
        private bool _isBuilt;
        private int _animToken;
        private float _openGuardTimer;
        private Action _onComplete;

        public bool IsOpen => _isOpen;

        public static CozyDialogueUI GetOrCreate()
        {
            if (Instance != null)
            {
                Instance.EnsureBuilt();
                return Instance;
            }

            CozyDialogueUI existing = FindAnyObjectByType<CozyDialogueUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                existing.EnsureBuilt();
                return existing;
            }

            GameObject prefab = Resources.Load<GameObject>("UI/CozyDialogue");
            if (prefab != null)
            {
                GameObject inst = Instantiate(prefab);
                inst.name = "CozyDialogueUI";
                CozyDialogueUI ui = inst.GetComponent<CozyDialogueUI>();
                if (ui != null)
                {
                    DontDestroyOnLoad(inst);
                    Instance = ui;
                    ui.EnsureBuilt();
                    return ui;
                }
            }

            GameObject go = new GameObject("CozyDialogueUI");
            DontDestroyOnLoad(go);
            CozyDialogueUI created = go.AddComponent<CozyDialogueUI>();
            Instance = created;
            created.EnsureBuilt();
            return created;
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
            HideImmediate();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ConfigureAssets(PanelSettings settings, VisualTreeAsset uxml)
        {
            panelSettingsAsset = settings;
            dialogueUxml = uxml;
            _isBuilt = false;
            EnsureBuilt();
        }

        public void ShowSequence(IReadOnlyList<DialogueLine> lines, Action onComplete = null)
        {
            if (uiDocument != null && !uiDocument.enabled)
            {
                uiDocument.enabled = true;
                _isBuilt = false;
            }
            EnsureBuilt();
            if (lines == null || lines.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            if (_backdrop == null)
            {
                Debug.LogWarning("[CozyDialogueUI] UXML CozyDialogue belum terhubung.");
                onComplete?.Invoke();
                return;
            }

            _queue.Clear();
            for (int i = 0; i < lines.Count; i++)
            {
                _queue.Enqueue(lines[i]);
            }

            _onComplete = onComplete;
            _isOpen = true;
            _openGuardTimer = 0.12f;
            _animToken++;
            int token = _animToken;

            _backdrop.AddToClassList("dlg-backdrop--visible");
            _backdrop.style.display = DisplayStyle.Flex;
            _backdrop.pickingMode = PickingMode.Position;

            if (_container != null)
            {
                _container.RemoveFromClassList("dlg-container--open");
                _container.schedule.Execute(() =>
                {
                    if (token == _animToken && _isOpen)
                    {
                        _container.AddToClassList("dlg-container--open");
                    }
                }).StartingIn(16);
            }

            AdvanceOrStartFirst();
        }

        private void Update()
        {
            if (!_isOpen) return;

            float dt = Time.unscaledDeltaTime;
            if (_openGuardTimer > 0f)
            {
                _openGuardTimer -= dt;
            }

            if (_isTyping)
            {
                _typeAccumulator += dt * charsPerSecond;
                int totalVisible = _revealSteps.Count;
                int target = Mathf.Min(totalVisible, Mathf.FloorToInt(_typeAccumulator));
                if (target != _visibleChars)
                {
                    _visibleChars = target;
                    if (_bodyLabel != null)
                    {
                        _bodyLabel.text = _visibleChars > 0 && _visibleChars <= _revealSteps.Count
                            ? _revealSteps[_visibleChars - 1]
                            : string.Empty;
                    }
                }

                if (_visibleChars >= totalVisible)
                {
                    if (_bodyLabel != null) _bodyLabel.text = _fullText;
                    FinishTypingCurrentLine();
                }
            }

            // PC shortcut (Space / Enter / E)
            bool advancePressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame ||
                 Keyboard.current.enterKey.wasPressedThisFrame ||
                 Keyboard.current.eKey.wasPressedThisFrame))
            {
                advancePressed = true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E))
            {
                advancePressed = true;
            }
#endif
            if (advancePressed && _openGuardTimer <= 0f)
            {
                HandleTapAdvance();
            }
        }

        public void HandleTapAdvance()
        {
            if (!_isOpen || _openGuardTimer > 0f) return;

            if (_isTyping)
            {
                _visibleChars = _revealSteps.Count;
                if (_bodyLabel != null) _bodyLabel.text = _fullText;
                FinishTypingCurrentLine();
                return;
            }

            AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.8f);
            AdvanceOrStartFirst();
        }

        private void AdvanceOrStartFirst()
        {
            if (_queue.Count == 0)
            {
                CloseDialogue();
                return;
            }

            _currentLine = _queue.Dequeue();
            _fullText = _currentLine.Text ?? string.Empty;
            BuildRichTextRevealSteps(_fullText, _revealSteps);
            _visibleChars = 0;
            _typeAccumulator = 0f;
            _isTyping = _revealSteps.Count > 0;

            if (_speakerLabel != null) _speakerLabel.text = _currentLine.Speaker ?? string.Empty;
            if (_speakerPill != null)
            {
                _speakerPill.EnableInClassList("dlg-speaker-pill--matcha", _currentLine.UseMatchaBadge);
            }
            if (_bodyLabel != null)
            {
                _bodyLabel.enableRichText = true;
                _bodyLabel.text = string.Empty;
            }
            if (_continueHint != null)
            {
                _continueHint.RemoveFromClassList("dlg-continue-hint--ready");
                _continueHint.text = _queue.Count > 0 ? "Ketuk untuk lanjut ▼" : "Ketuk untuk selesai ✓";
            }

            if (!_isTyping)
            {
                FinishTypingCurrentLine();
            }
        }

        private void FinishTypingCurrentLine()
        {
            _isTyping = false;
            if (_continueHint != null)
            {
                _continueHint.AddToClassList("dlg-continue-hint--ready");
            }
        }

        private void CloseDialogue()
        {
            Action callback = _onComplete;
            _onComplete = null;
            HideImmediate();
            callback?.Invoke();
        }

        public void HideImmediate()
        {
            _isOpen = false;
            _isTyping = false;
            _queue.Clear();
            _animToken++;

            if (_container != null) _container.RemoveFromClassList("dlg-container--open");
            if (_continueHint != null) _continueHint.RemoveFromClassList("dlg-continue-hint--ready");
            if (_backdrop != null)
            {
                _backdrop.RemoveFromClassList("dlg-backdrop--visible");
                _backdrop.style.display = DisplayStyle.None;
                _backdrop.pickingMode = PickingMode.Ignore;
            }
            if (uiDocument != null)
            {
                uiDocument.enabled = false;
            }
        }

        private void EnsureBuilt()
        {
            if (_isBuilt && _backdrop != null)
            {
                return;
            }

#if UNITY_EDITOR
            if (dialogueUxml == null)
            {
                dialogueUxml = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Toolkit/CozyDialogue.uxml");
            }
            if (panelSettingsAsset == null)
            {
                panelSettingsAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/Toolkit/CozyDialoguePanelSettings.asset");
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
            if (dialogueUxml != null && uiDocument.visualTreeAsset == null)
            {
                uiDocument.visualTreeAsset = dialogueUxml;
            }

            uiDocument.sortingOrder = 550;

            VisualElement root = uiDocument.rootVisualElement;
            if (root == null) return;

            if (root.childCount == 0 && dialogueUxml != null)
            {
                dialogueUxml.CloneTree(root);
            }

            _backdrop = root.Q<VisualElement>("DialogueBackdrop");
            _container = root.Q<VisualElement>("DialogueContainer");
            _speakerPill = root.Q<VisualElement>("SpeakerPill");
            _speakerLabel = root.Q<Label>("SpeakerLabel");
            _bodyLabel = root.Q<Label>("BodyLabel");
            if (_bodyLabel != null) _bodyLabel.enableRichText = true;
            _continueHint = root.Q<Label>("ContinueHint");

            if (_backdrop != null)
            {
                _backdrop.UnregisterCallback<PointerDownEvent>(OnBackdropPointerDown);
                _backdrop.RegisterCallback<PointerDownEvent>(OnBackdropPointerDown);
            }

            _isBuilt = _backdrop != null;
        }

        private void OnBackdropPointerDown(PointerDownEvent evt)
        {
            evt.StopPropagation();
            HandleTapAdvance();
        }

        private static void BuildRichTextRevealSteps(string fullText, List<string> steps)
        {
            steps.Clear();
            if (string.IsNullOrEmpty(fullText)) return;

            var openTagNames = new List<string>();
            var sbClosing = new System.Text.StringBuilder();
            int i = 0;
            int len = fullText.Length;

            while (i < len)
            {
                if (fullText[i] == '<')
                {
                    int closeIdx = fullText.IndexOf('>', i + 1);
                    if (closeIdx > i)
                    {
                        string tagContent = fullText.Substring(i + 1, closeIdx - i - 1).Trim();
                        if (tagContent.StartsWith("/"))
                        {
                            string closingName = tagContent.Substring(1).Trim().ToLowerInvariant();
                            for (int t = openTagNames.Count - 1; t >= 0; t--)
                            {
                                if (openTagNames[t] == closingName)
                                {
                                    openTagNames.RemoveAt(t);
                                    break;
                                }
                            }
                        }
                        else if (!tagContent.EndsWith("/"))
                        {
                            int eqIdx = tagContent.IndexOf('=');
                            int spIdx = tagContent.IndexOf(' ');
                            int cutIdx = tagContent.Length;
                            if (eqIdx >= 0) cutIdx = Mathf.Min(cutIdx, eqIdx);
                            if (spIdx >= 0) cutIdx = Mathf.Min(cutIdx, spIdx);
                            string tagName = tagContent.Substring(0, cutIdx).ToLowerInvariant();
                            if (!string.IsNullOrEmpty(tagName))
                            {
                                openTagNames.Add(tagName);
                            }
                        }

                        i = closeIdx + 1;
                        continue;
                    }
                }

                i++;
                if (openTagNames.Count == 0)
                {
                    steps.Add(fullText.Substring(0, i));
                }
                else
                {
                    sbClosing.Clear();
                    sbClosing.Append(fullText, 0, i);
                    for (int t = openTagNames.Count - 1; t >= 0; t--)
                    {
                        sbClosing.Append("</").Append(openTagNames[t]).Append('>');
                    }
                    steps.Add(sbClosing.ToString());
                }
            }

            if (steps.Count == 0)
            {
                steps.Add(fullText);
            }
        }
    }
}
