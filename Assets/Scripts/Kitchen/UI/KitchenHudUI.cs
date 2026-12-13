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

        private CustomerQueueManager _subscribedQueue;
        private PlayerCarryInteractor _subscribedInteractor;

        private void OnEnable()
        {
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

            if (interactButton == null || interactButtonText == null || playerInteractor == null)
            {
                return;
            }

            string prompt = playerInteractor.CurrentPrompt;
            bool canAct = !string.IsNullOrEmpty(prompt);
            interactButton.interactable = canAct;
            interactButtonText.text = canAct ? prompt : "AKSI";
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
