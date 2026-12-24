using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Ordered sequence of modular QuestStepDefinition assets forming a story chapter.
    /// </summary>
    [CreateAssetMenu(menuName = "GOKS-U/Quests/Quest Chapter", fileName = "Chapter_New")]
    public class QuestChapterDefinition : ScriptableObject
    {
        [Header("Chapter Info")]
        public string chapterId;
        public string chapterTitle;

        [Header("Ordered Steps")]
        public List<QuestStepDefinition> steps = new List<QuestStepDefinition>();

        [Header("Progression")]
        public QuestChapterDefinition nextChapter;
    }
}
