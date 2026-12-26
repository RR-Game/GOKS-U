using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen.CounterProto
{
    /// <summary>
    /// Standalone MonoBehaviour (own file matching class name so Unity serializes scene references cleanly).
    /// Represents one customer or Ojol standing slot at the counter window.
    /// </summary>
    public class CounterCustomerEntry : MonoBehaviour
    {
        public bool isOjol;
        public int windowSlotIndex;
        public RecipeDefinition orderedRecipe;
        public float maxPatience = 55f;
        public float patienceRemaining = 55f;
        public bool isActive;
        public bool isLeavingHappy;

        public GameObject bubbleRoot;
        public Image bubbleBg;
        public Text orderText;
        public Image patienceFill;
        public Transform visualRoot;

        public float baseLocalY;
        public float leaveTimer;
        public Camera cachedCam;

        public void SetHighlight(bool match)
        {
            if (bubbleBg == null) return;
            bubbleBg.color = match
                ? new Color32(226, 250, 218, 252)
                : (isOjol ? new Color32(236, 248, 232, 248) : new Color32(253, 246, 231, 248));
        }

        private void LateUpdate()
        {
            if (bubbleRoot != null && bubbleRoot.activeSelf)
            {
                if (cachedCam == null) cachedCam = Camera.main;
                if (cachedCam != null)
                {
                    bubbleRoot.transform.rotation = cachedCam.transform.rotation;
                }
            }
        }
    }
}
