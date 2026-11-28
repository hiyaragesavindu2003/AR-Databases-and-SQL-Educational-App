using System;
using System.Linq;
using NUnit.Framework;

namespace ARSQLExplorer.Indexing.Tests
{
    public sealed class IndexSearchTests
    {
        [TestCase(101, 2, 3)]
        [TestCase(107, 7, 3)]
        [TestCase(109, 8, 4)]
        public void SearchHasDeterministicComparisonCounts(int target, int scan, int index)
        {
            var model = new IndexSearchModel(IndexDemoData.Students);
            var trace = model.Search(target);
            Assert.That(trace.ScanRows.Count, Is.EqualTo(scan));
            Assert.That(trace.IndexNodes.Count, Is.EqualTo(index));
            if (target == 109) Assert.That(trace.Match, Is.Null);
            else Assert.That(trace.Match.StudentId, Is.EqualTo(target));
        }

        [Test]
        public void EveryIndexedMatchPointsToTheOriginalBaseRow()
        {
            var model = new IndexSearchModel(IndexDemoData.Students);
            for (int i = 0; i < model.Students.Count; i++)
            {
                var trace = model.Search(model.Students[i].StudentId);
                var leaf = trace.IndexNodes.Last();
                Assert.That(leaf.SourceRow, Is.EqualTo(i));
                Assert.That(leaf.Student, Is.SameAs(IndexDemoData.Students[i]));
                Assert.That(trace.Match, Is.SameAs(leaf.Student));
                Assert.That(trace.ScanRows.Last(), Is.EqualTo(i));
            }
        }

        [Test]
        public void IndexCreationKeepsPhysicalOrderAndSnapshotsTheInputList()
        {
            var input = IndexDemoData.Students.ToList();
            var model = new IndexSearchModel(input);
            input.Clear();
            Assert.That(model.Students.Select(r => r.StudentId), Is.EqualTo(new[] { 104, 101, 108, 102, 106, 103, 107, 105 }));
            Assert.That(model.Search(107).IndexNodes.Select(n => n.Student.StudentId), Is.EqualTo(new[] { 104, 106, 107 }));
        }

        [TestCase(100)]
        [TestCase(109)]
        public void MissingKeysNeverFetchARow(int target)
        {
            var playback = new IndexPlayback(new IndexSearchModel(IndexDemoData.Students).Search(target));
            while (playback.Next()) { }
            Assert.That(playback.Trace.Match, Is.Null);
            Assert.That(playback.RowFetched, Is.False);
            Assert.That(playback.ScanShown, Is.EqualTo(8));
        }

        [Test]
        public void MatchingIndexEntryIsFollowedByASeparateFetchAndResetIsSafe()
        {
            var playback = new IndexPlayback(new IndexSearchModel(IndexDemoData.Students).Search(107));
            for (int i = 0; i < 3; i++) playback.Next();
            Assert.That(playback.IndexShown, Is.EqualTo(3));
            Assert.That(playback.RowFetched, Is.False);
            playback.Next();
            Assert.That(playback.RowFetched, Is.True);
            playback.ShowAll();
            playback.ShowAll();
            Assert.That(playback.Complete, Is.True);
            Assert.That(playback.Next(), Is.False);
            Assert.That(playback.ScanShown, Is.EqualTo(7));
            playback.Reset();
            Assert.That(playback.ScanShown, Is.Zero);
            Assert.That(playback.IndexShown, Is.Zero);
            Assert.That(playback.RowFetched, Is.False);
            Assert.That(playback.Next(), Is.True);
        }

        [Test]
        public void EmptyTableAndExtremeKeysAreSafe()
        {
            var model = new IndexSearchModel(Array.Empty<IndexStudent>());
            var playback = new IndexPlayback(model.Search(1));
            Assert.That(model.Root, Is.Null);
            Assert.That(playback.Complete, Is.True);
            Assert.That(playback.Next(), Is.False);
            model = new IndexSearchModel(new[] { new IndexStudent(int.MinValue, "A"), new IndexStudent(int.MaxValue, "B") });
            Assert.That(model.Search(int.MaxValue).Match.Name, Is.EqualTo("B"));
        }

        [Test]
        public void InvalidInputIsRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new IndexSearchModel(null));
            Assert.Throws<ArgumentNullException>(() => new IndexPlayback(null));
            Assert.Throws<ArgumentException>(() => new IndexSearchModel(new IndexStudent[] { null }));
            Assert.Throws<ArgumentException>(() => new IndexSearchModel(new[] { new IndexStudent(1, " ") }));
            Assert.Throws<ArgumentException>(() => new IndexSearchModel(new[] { new IndexStudent(1, "A"), new IndexStudent(1, "B") }));
        }
    }
}
