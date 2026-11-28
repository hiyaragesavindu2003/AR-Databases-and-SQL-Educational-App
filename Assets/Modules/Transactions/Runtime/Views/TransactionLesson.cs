using UnityEngine;

namespace ARSQLExplorer.Transactions
{
    [CreateAssetMenu(menuName = "AR SQL Explorer/Transaction Lesson")]
    public sealed class TransactionLesson : ScriptableObject
    {
        public string title;
        [TextArea(2, 5)] public string objectives;
        [TextArea(2, 5)] public string caveat;
        [Min(0)] public int initialSource = 1000;
        [Min(0)] public int initialDestination = 500;
        [Min(1)] public int amount = 200;
    }
}
