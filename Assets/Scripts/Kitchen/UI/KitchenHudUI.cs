using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Updates the mobile HUD: money, queue/order status, carried item freshness,
    /// and the contextual Interact button label.
    /// </summary>
    public class KitchenHudUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CustomerQueueManager queueManager;
        [SerializeField] private PlayerCarryInteractor playerInteractor;

        [Header("HUD Texts")]
        [SerializeField] private Text statsText;
        [SerializeField] private Text handText;
        [SerializeField] private Button interactButton;
        [SerializeField] private Text interactButtonText;

        [Header("Contextual Action UI")]
        [SerializeField] private GameObject interactPromptRoot;
        [SerializeField] private Text interactPromptText;
        [SerializeField] private Image interactIconImage;
        [SerializeField] private CanvasGroup interactCanvasGroup;
        [SerializeField] private Sprite defaultActionIcon;
        [SerializeField] private Sprite cookActionIcon;
        [SerializeField] private Sprite coinActionIcon;
        [SerializeField] private Sprite doorActionIcon;

        private CustomerQueueManager _subscribedQueue;
        private PlayerCarryInteractor _subscribedInteractor;
        private bool _lastCanAct;
        private Vector3 _targetButtonScale = Vector3.one * 0.94f;

        private void OnEnable()
        {
            if (interactButton != null && playerInteractor != null)
            {
                interactButton.onClick.RemoveAllListeners();
                interactButton.onClick.AddListener(playerInteractor.TryInteract);
            }

            SubscribeToSources();
            RefreshStats();
            RefreshInteraction();
        }

        private void OnDisable()
        {
            UnsubscribeFromSources();
        }

        private void SubscribeToSources()
        {
            if (_subscribedQueue != queueManager)
            {
                if (_subscribedQueue != null)
                {
                    _subscribedQueue.OnStatsChanged -= RefreshStats;
                }

                if (queueManager != null)
                {
                    queueManager.OnStatsChanged += RefreshStats;
                }

                _subscribedQueue = queueManager;
            }

            if (_subscribedInteractor != playerInteractor)
            {
                if (_subscribedInteractor != null)
                {
                    _subscribedInteractor.OnInteractionStateChanged -= RefreshInteraction;
                }

                if (playerInteractor != null)
                {
                    playerInteractor.OnInteractionStateChanged += RefreshInteraction;
                }

                _subscribedInteractor = playerInteractor;
            }
        }

        private void UnsubscribeFromSources()
        {
            if (_subscribedQueue != null)
            {
                _subscribedQueue.OnStatsChanged -= RefreshStats;
                _subscribedQueue = null;
            }

            if (_subscribedInteractor != null)
            {
                _subscribedInteractor.OnInteractionStateChanged -= RefreshInteraction;
                _subscribedInteractor = null;
            }
        }

        private void Update()
        {
            if (interactButton != null)
            {
                Transform btnTr = interactButton.transform;
                if ((btnTr.localScale - _targetButtonScale).sqrMagnitude > 0.0001f)
                {
                    btnTr.localScale = Vector3.Lerp(btnTr.localScale, _targetButtonScale, Time.unscaledDeltaTime * 14f);
                }
            }
        }

        public void Configure(
            CustomerQueueManager manager,
            PlayerCarryInteractor interactor,
            Text stats,
            Text hand,
            Button actBtn,
            Text actLabel)
        {
            queueManager = manager;
            playerInteractor = interactor;
            statsText = stats;
            handText = hand;
            interactButton = actBtn;
            interactButtonText = actLabel;

            if (handText != null)
            {
                handText.gameObject.SetActive(false);
            }

            if (interactButton != null && playerInteractor != null)
            {
                interactButton.onClick.RemoveAllListeners();
                interactButton.onClick.AddListener(playerInteractor.TryInteract);
            }

            SubscribeToSources();
            RefreshStats();
            RefreshInteraction();
        }
        
	    /// <summary>Menyambungkan ulang HUD Kios & tombol Aksi ke PersistentPlayer saat kembali ke Kios.</summary>
	    public void RebindPlayer(PlayerCarryInteractor interactor)
	    {
		    if (interactor == null) return;
		    playerInteractor = interactor;

		    if (interactButton != null)
		    {
			    interactButton.onClick.RemoveAllListeners();
			    interactButton.onClick.AddListener(playerInteractor.TryInteract);
		    }

		    SubscribeToSources();
		    RefreshInteraction();
	    }

        private void RefreshStats()
        {
            if (statsText == null || queueManager == null)
            {
                return;
            }

            statsText.text = $"Rp. {queueManager.Money:N0}";
        }

        private void RefreshInteraction()
        {
            RefreshHandText();

            if (interactButton == null || playerInteractor == null)
            {
                return;
            }

            string prompt = playerInteractor.CurrentPrompt;
            bool canAct = !string.IsNullOrEmpty(prompt);
            interactButton.interactable = canAct;

            if (interactCanvasGroup != null)
            {
                interactCanvasGroup.alpha = canAct ? 1f : 0.45f;
            }

            if (canAct && !_lastCanAct)
            {
                interactButton.transform.localScale = Vector3.one * 1.12f;
            }
            _lastCanAct = canAct;
            _targetButtonScale = Vector3.one * (canAct ? 1f : 0.94f);

            if (interactButtonText != null)
            {
                interactButtonText.text = canAct ? prompt : string.Empty;
                interactButtonText.gameObject.SetActive(false);
            }

            if (interactPromptRoot != null)
            {
                interactPromptRoot.SetActive(canAct);
                if (canAct && interactPromptText != null)
                {
                    interactPromptText.text = FormatSingleLinePrompt(prompt);
                }
            }

            UpdateContextualIcon(canAct);
        }

        private void UpdateContextualIcon(bool canAct)
        {
            if (interactIconImage == null)
            {
                return;
            }

            Sprite chosen = defaultActionIcon;
            if (canAct && playerInteractor != null)
            {
                IInteractable target = playerInteractor.CurrentTarget;
                if (target is WokCookingStation || target is RiceCookerStation)
                {
                    chosen = cookActionIcon != null ? cookActionIcon : defaultActionIcon;
                }
                else if (target is CashierCounterStation || target is ShopCounterStation)
                {
                    chosen = coinActionIcon != null ? coinActionIcon : defaultActionIcon;
                }
                else if (target is SceneTransitionStation)
                {
                    chosen = doorActionIcon != null ? doorActionIcon : defaultActionIcon;
                }
            }

            if (chosen != null)
            {
                interactIconImage.sprite = chosen;
                interactIconImage.color = chosen == coinActionIcon
                    ? Color.white
                    : new Color32(255, 250, 240, 255);
            }
        }

        private static string FormatSingleLinePrompt(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                return string.Empty;
            }

            string clean = prompt.Replace('\r', ' ').Replace('\n', ' ').Trim();
            while (clean.Contains("  "))
            {
                clean = clean.Replace("  ", " ");
            }
            return clean;
        }

        private void RefreshHandText()
        {
            if (handText != null && handText.gameObject.activeSelf)
            {
                handText.gameObject.SetActive(false);
            }
        }
    }
}
