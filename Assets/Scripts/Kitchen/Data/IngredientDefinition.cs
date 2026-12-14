using UnityEngine;

namespace IsometricMobile.Kitchen
{
    public enum IngredientStorageType
    {
        Chiller,
        Pantry
    }

    /// <summary>
    /// ScriptableObject definition for a raw kitchen ingredient with spoilage parameters.
    /// </summary>
    [CreateAssetMenu(menuName = "Isometric Kitchen/Ingredient Definition", fileName = "Ing_New")]
    public class IngredientDefinition : ScriptableObject
    {
        [SerializeField] private string ingredientId = "nasi_raw";
        [SerializeField] private string displayName = "Bahan Nasi";
        [SerializeField] private IngredientStorageType storageType = IngredientStorageType.Chiller;
        [SerializeField] private Color visualColor = new Color(0.95f, 0.90f, 0.70f);
        [SerializeField, Range(10f, 100f)] private float maxFreshness = 100f;
        [SerializeField, Min(0f)] private float baseDecayPerSecond = 0.25f;

        public string IngredientId => ingredientId;
        public string DisplayName => displayName;
        public IngredientStorageType StorageType => storageType;
        public string PreferredContainerId => storageType == IngredientStorageType.Chiller ? "chiller" : "pantry";
        public Color VisualColor => visualColor;
        public float MaxFreshness => maxFreshness;
	    public float BaseDecayPerSecond => baseDecayPerSecond;
	    [Header("3D Visual (Opsional)")]
	    [SerializeField] private GameObject itemPrefab;

	    [Header("UI Icon (Opsional)")]
	    [SerializeField] private Sprite icon;

	    public GameObject ItemPrefab => itemPrefab;
	    public Sprite Icon => icon;

        /// <summary>Assigns storage type (Chiller vs Pantry) from editor setup tools.</summary>
        public void SetStorageType(IngredientStorageType type)
        {
            storageType = type;
        }

        /// <summary>Assigns 3D prefab and UI icon from editor auto-assign tools.</summary>
        public void SetVisuals(GameObject prefab, Sprite itemIcon)
        {
            itemPrefab = prefab;
            icon = itemIcon;
        }

        /// <summary>Configures fields programmatically for editor setup tools.</summary>
        public void Configure(string id, string label, Color color, float decayPerSec = 0.25f)
        {
            ingredientId = id;
            displayName = label;
            visualColor = color;
            maxFreshness = 100f;
            baseDecayPerSecond = decayPerSec;
        }
    }
}
