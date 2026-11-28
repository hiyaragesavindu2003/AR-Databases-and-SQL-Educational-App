using UnityEngine;

namespace ARSQLExplorer.Indexing
{
    [CreateAssetMenu(menuName = "AR SQL Explorer/Indexing Lesson")]
    public sealed class IndexingLesson : ScriptableObject
    {
        public string title;
        [TextArea(2, 5)] public string objectives;
        [TextArea(2, 5)] public string caveat;
        public int[] targets;
    }
}
