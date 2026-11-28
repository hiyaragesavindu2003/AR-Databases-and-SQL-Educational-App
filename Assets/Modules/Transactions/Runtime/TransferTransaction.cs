using System;
using System.Collections.Generic;

namespace ARSQLExplorer.Transactions
{
    public enum TransferState { Ready, Active, Debited, Credited, Committed, RolledBack }
    public enum TransferScenario { Commit, FailureAfterDebit }

    public sealed class TransferLogEntry
    {
        public string Operation { get; }
        public decimal SourceBalance { get; }
        public decimal DestinationBalance { get; }
        internal TransferLogEntry(string operation, decimal source, decimal destination)
        { Operation = operation; SourceBalance = source; DestinationBalance = destination; }
    }

    // In-memory, single-transaction teaching model; not a persistent/concurrent database engine.
    public sealed class TransferTransaction
    {
        public decimal InitialSource { get; }
        public decimal InitialDestination { get; }
        public decimal Amount { get; }
        public decimal InitialTotal { get; }
        public decimal CommittedSource { get; private set; }
        public decimal CommittedDestination { get; private set; }
        public decimal WorkingSource { get; private set; }
        public decimal WorkingDestination { get; private set; }
        public TransferState State { get; private set; }
        public bool CanRollback => State == TransferState.Active || State == TransferState.Debited || State == TransferState.Credited;
        public IReadOnlyList<TransferLogEntry> Journal { get; }
        private readonly List<TransferLogEntry> journal = new List<TransferLogEntry>();

        public TransferTransaction(decimal source, decimal destination, decimal amount)
        {
            if (source < 0) throw new ArgumentOutOfRangeException(nameof(source));
            if (destination < 0) throw new ArgumentOutOfRangeException(nameof(destination));
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            // All subsequent balances must fit in the decimal monetary representation.
            InitialTotal = checked(source + destination);
            InitialSource = source;
            InitialDestination = destination;
            Amount = amount;
            Journal = journal.AsReadOnly();
            RestartDemo();
        }

        public void Begin()
        {
            Require(TransferState.Ready);
            State = TransferState.Active;
            Record("BEGIN");
        }

        public void Debit()
        {
            Require(TransferState.Active);
            if (WorkingSource < Amount) throw new InvalidOperationException("Insufficient source funds; rollback is required.");
            WorkingSource -= Amount;
            State = TransferState.Debited;
            Record("DEBIT");
        }

        public void Credit()
        {
            Require(TransferState.Debited);
            WorkingDestination += Amount;
            State = TransferState.Credited;
            Record("CREDIT");
        }

        public void Commit()
        {
            Require(TransferState.Credited);
            if (WorkingSource + WorkingDestination != InitialTotal)
                throw new InvalidOperationException("The completed transfer must preserve the total.");
            CommittedSource = WorkingSource;
            CommittedDestination = WorkingDestination;
            State = TransferState.Committed;
            Record("COMMIT");
        }

        public void Rollback()
        {
            if (!CanRollback) throw new InvalidOperationException("No active transaction to roll back.");
            WorkingSource = CommittedSource;
            WorkingDestination = CommittedDestination;
            State = TransferState.RolledBack;
            Record("ROLLBACK");
        }

        // Resetting the lesson reloads its fixtures; it is deliberately distinct from SQL ROLLBACK.
        public void RestartDemo()
        {
            CommittedSource = WorkingSource = InitialSource;
            CommittedDestination = WorkingDestination = InitialDestination;
            State = TransferState.Ready;
            journal.Clear();
        }

        private void Require(TransferState expected)
        {
            if (State != expected) throw new InvalidOperationException("Operation requires " + expected + ", current state is " + State + ".");
        }

        private void Record(string operation) => journal.Add(new TransferLogEntry(operation, WorkingSource, WorkingDestination));
    }
}
