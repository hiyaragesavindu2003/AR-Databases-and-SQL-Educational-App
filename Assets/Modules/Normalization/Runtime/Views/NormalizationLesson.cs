using System;
using UnityEngine;

namespace ARSQLExplorer.Normalization
{
    public enum NormalizationStage { FirstNormalForm, PartialDependency, SecondNormalForm, TransitiveDependency, ThirdNormalForm }

    [Serializable]
    public sealed class NormalizationStep
    {
        public NormalizationStage stage;
        public string title;
        [TextArea(2, 5)] public string explanation;
        [TextArea(2, 6)] public string sql;
        [Min(0)] public int highlightedLine;
    }

    [CreateAssetMenu(menuName = "AR SQL Explorer/Normalization Lesson")]
    public sealed class NormalizationLesson : ScriptableObject
    {
        public string lessonTitle;
        [TextArea(2, 4)] public string objectives;
        public NormalizationStep[] steps;
    }
}
