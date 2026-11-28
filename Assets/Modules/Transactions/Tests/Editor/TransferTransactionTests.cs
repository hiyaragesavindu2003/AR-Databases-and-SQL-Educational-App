using System;
using System.Linq;
using NUnit.Framework;

namespace ARSQLExplorer.Transactions.Tests
{
    public sealed class TransferTransactionTests
    {
        private static TransferTransaction Demo() => new TransferTransaction(1000m, 500m, 200m);

        [Test]
        public void PendingUpdatesDoNotChangeTheCommittedState()
        {
            var t = Demo(); t.Begin(); t.Debit();
            Assert.That(t.WorkingSource, Is.EqualTo(800m));
            Assert.That(t.WorkingDestination, Is.EqualTo(500m));
            t.Credit();
            Assert.That(t.WorkingDestination, Is.EqualTo(700m));
            Assert.That(t.CommittedSource, Is.EqualTo(1000m));
            Assert.That(t.CommittedDestination, Is.EqualTo(500m));
        }

        [Test]
        public void CommitPublishesBothChangesAndPreservesTheTotal()
        {
            var t = Demo(); var p = new TransferPlayback(t, TransferScenario.Commit); p.ShowAll();
            Assert.That(t.State, Is.EqualTo(TransferState.Committed));
            Assert.That(t.CommittedSource, Is.EqualTo(800m));
            Assert.That(t.CommittedDestination, Is.EqualTo(700m));
            Assert.That(t.CommittedSource + t.CommittedDestination, Is.EqualTo(1500m));
            Assert.That(t.Journal.Select(e => e.Operation), Is.EqualTo(new[] { "BEGIN", "DEBIT", "CREDIT", "COMMIT" }));
            Assert.That(p.Next(), Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void RollbackRestoresBothBalancesFromEveryActiveStage(int updates)
        {
            var t = Demo(); t.Begin();
            if (updates > 0) t.Debit();
            if (updates > 1) t.Credit();
            t.Rollback();
            Assert.That(t.State, Is.EqualTo(TransferState.RolledBack));
            Assert.That(t.WorkingSource, Is.EqualTo(1000m));
            Assert.That(t.WorkingDestination, Is.EqualTo(500m));
            Assert.That(t.CommittedSource, Is.EqualTo(1000m));
            Assert.That(t.CommittedDestination, Is.EqualTo(500m));
            Assert.That(t.CanRollback, Is.False);
        }

        [Test]
        public void FailureAfterDebitRollsBackWithoutExecutingCredit()
        {
            var t = Demo(); var p = new TransferPlayback(t, TransferScenario.FailureAfterDebit);
            p.Next(); p.Next();
            Assert.That(t.State, Is.EqualTo(TransferState.Debited));
            p.Next();
            Assert.That(t.State, Is.EqualTo(TransferState.RolledBack));
            Assert.That(t.Journal.Select(e => e.Operation), Is.EqualTo(new[] { "BEGIN", "DEBIT", "ROLLBACK" }));
            Assert.That(t.CommittedSource + t.CommittedDestination, Is.EqualTo(1500m));
        }

        [Test]
        public void InvalidOrderAndDuplicateUpdatesCannotChangeBalances()
        {
            var t = Demo();
            Assert.Throws<InvalidOperationException>(() => t.Credit());
            Assert.Throws<InvalidOperationException>(() => t.Commit());
            Assert.Throws<InvalidOperationException>(() => t.Rollback());
            t.Begin(); Assert.Throws<InvalidOperationException>(() => t.Begin());
            t.Debit(); Assert.Throws<InvalidOperationException>(() => t.Debit());
            Assert.Throws<InvalidOperationException>(() => t.Commit());
            Assert.That(t.WorkingSource, Is.EqualTo(800m));
            Assert.That(t.CommittedSource, Is.EqualTo(1000m));
            t.Credit(); Assert.Throws<InvalidOperationException>(() => t.Credit());
            t.Commit(); Assert.Throws<InvalidOperationException>(() => t.Rollback());
            Assert.Throws<InvalidOperationException>(() => t.Commit());
            Assert.That(t.CommittedDestination, Is.EqualTo(700m));
        }

        [Test]
        public void InsufficientFundsCannotPublishAPartialTransfer()
        {
            var t = new TransferTransaction(50m, 500m, 200m);
            new TransferPlayback(t, TransferScenario.Commit).ShowAll();
            Assert.That(t.State, Is.EqualTo(TransferState.RolledBack));
            Assert.That(t.WorkingSource, Is.EqualTo(50m));
            Assert.That(t.CommittedDestination, Is.EqualTo(500m));
            Assert.That(t.Journal.Select(e => e.Operation), Is.EqualTo(new[] { "BEGIN", "ROLLBACK" }));
        }

        [Test]
        public void DecimalMoneyIsExactAndJournalEntriesAreSnapshots()
        {
            var t = new TransferTransaction(1.01m, 0.02m, 0.01m);
            var p = new TransferPlayback(t, TransferScenario.Commit); p.Next(); p.Next();
            var debit = t.Journal[1]; p.ShowAll();
            Assert.That(t.CommittedSource, Is.EqualTo(1.00m));
            Assert.That(t.CommittedDestination, Is.EqualTo(0.03m));
            Assert.That(debit.DestinationBalance, Is.EqualTo(0.02m));
        }

        [TestCase(TransferScenario.Commit)]
        [TestCase(TransferScenario.FailureAfterDebit)]
        public void RepeatedShowAllIsBoundedAndRestartReloadsTheFixture(TransferScenario scenario)
        {
            var t = Demo(); var p = new TransferPlayback(t, scenario); p.ShowAll();
            int count = t.Journal.Count; p.ShowAll();
            Assert.That(t.Journal.Count, Is.EqualTo(count));
            Assert.That(p.Next(), Is.False);
            p.RestartDemo();
            Assert.That(t.State, Is.EqualTo(TransferState.Ready));
            Assert.That(t.Journal, Is.Empty);
            Assert.That(t.CommittedSource, Is.EqualTo(1000m));
            Assert.That(p.Next(), Is.True);
        }

        [Test]
        public void InvalidConfigurationIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TransferTransaction(-1m, 0m, 1m));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TransferTransaction(0m, -1m, 1m));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TransferTransaction(1m, 0m, 0m));
            Assert.Throws<OverflowException>(() => new TransferTransaction(decimal.MaxValue, 1m, 1m));
            Assert.Throws<ArgumentNullException>(() => new TransferPlayback(null, TransferScenario.Commit));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TransferPlayback(Demo(), (TransferScenario)99));
            var t = Demo(); t.Begin();
            Assert.Throws<ArgumentException>(() => new TransferPlayback(t, TransferScenario.Commit));
        }
    }
}
