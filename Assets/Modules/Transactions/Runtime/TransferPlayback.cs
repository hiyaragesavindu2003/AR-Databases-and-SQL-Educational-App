using System;

namespace ARSQLExplorer.Transactions
{
    public sealed class TransferPlayback
    {
        public TransferTransaction Transaction { get; }
        public TransferScenario Scenario { get; }
        public bool Complete => Transaction.State == TransferState.Committed || Transaction.State == TransferState.RolledBack;

        public TransferPlayback(TransferTransaction transaction, TransferScenario scenario)
        {
            Transaction = transaction ?? throw new ArgumentNullException(nameof(transaction));
            if (transaction.State != TransferState.Ready)
                throw new ArgumentException("Playback needs a fresh transaction.", nameof(transaction));
            if (scenario != TransferScenario.Commit && scenario != TransferScenario.FailureAfterDebit)
                throw new ArgumentOutOfRangeException(nameof(scenario));
            Scenario = scenario;
        }

        public bool Next()
        {
            if (Complete) return false;
            switch (Transaction.State)
            {
                case TransferState.Ready: Transaction.Begin(); break;
                case TransferState.Active:
                    try { Transaction.Debit(); }
                    catch (InvalidOperationException) { Transaction.Rollback(); }
                    break;
                case TransferState.Debited:
                    if (Scenario == TransferScenario.FailureAfterDebit) Transaction.Rollback();
                    else Transaction.Credit();
                    break;
                case TransferState.Credited: Transaction.Commit(); break;
            }
            return true;
        }

        public void ShowAll() { while (Next()) { } }
        public void RestartDemo() { Transaction.RestartDemo(); }
    }
}
