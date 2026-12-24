using System;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    public enum QuestObjectiveType
    {
        IntroDialogue,
        OpenSmartphone,
        EnterScene,
        BuyIngredient,
        CookRice,
        CookRecipe,
        ServeCustomer,
        EnterEditMode,
        Custom
    }

    /// <summary>
    /// Modular ScriptableObject definition for a single quest step in a chapter.
    /// Displayed as a compact pill in the Quest HUD (never a blocking tutorial popup).
    /// </summary>
    [CreateAssetMenu(menuName = "GOKS-U/Quests/Quest Step", fileName = "Step_New")]
    public class QuestStepDefinition : ScriptableObject
    {
        [Header("Identity & HUD")]
        public string stepId;
        public string questTitle;
        [TextArea(2, 4)]
        public string questDescription;

        [Header("Objective Condition")]
        public QuestObjectiveType objectiveType = QuestObjectiveType.Custom;
        [Tooltip("Target parameter such as scene name ('Kios'), ingredient IDs ('beras_raw,telur_raw'), or recipe ID ('Recipe_NasiGoreng').")]
        public string targetParam;
        [Min(1)]
        public int requiredCount = 1;

        [Header("Completion Rewards & Feedback")]
        [Min(0)]
        public int rewardMoney = 0;
        public string completionToast;

        [Header("Optional Intro Dialogue")]
        public DialogueLine[] introDialogue = Array.Empty<DialogueLine>();
    }
}
