using System;
using System.Collections.Generic;

namespace ARSQLExplorer.Indexing
{
    public sealed class IndexStudent
    {
        public int StudentId { get; }
        public string Name { get; }
        public IndexStudent(int studentId, string name) { StudentId = studentId; Name = name; }
    }

    public static class IndexDemoData
    {
        // Deliberately not sorted: creating an index does not reorder the base table here.
        public static IReadOnlyList<IndexStudent> Students { get; } = Array.AsReadOnly(new[] {
            new IndexStudent(104, "Saman"), new IndexStudent(101, "Amal"),
            new IndexStudent(108, "Tharindu"), new IndexStudent(102, "Nimal"),
            new IndexStudent(106, "Dilini"), new IndexStudent(103, "Kamal"),
            new IndexStudent(107, "Ishara"), new IndexStudent(105, "Sanduni")
        });
    }

    public sealed class IndexNode
    {
        public IndexStudent Student { get; }
        public int SourceRow { get; }
        public IndexNode Left { get; }
        public IndexNode Right { get; }
        internal IndexNode(IndexStudent student, int sourceRow, IndexNode left, IndexNode right)
        { Student = student; SourceRow = sourceRow; Left = left; Right = right; }
    }

    public sealed class IndexSearchTrace
    {
        public int Target { get; }
        public IReadOnlyList<int> ScanRows { get; }
        public IReadOnlyList<IndexNode> IndexNodes { get; }
        public IndexStudent Match { get; }
        internal IndexSearchTrace(int target, List<int> scan, List<IndexNode> nodes, IndexStudent match)
        { Target = target; ScanRows = scan.AsReadOnly(); IndexNodes = nodes.AsReadOnly(); Match = match; }
    }

    // A balanced binary search tree teaching model, NOT an implementation of a database B+ tree.
    // Unique Student_ID equality queries stop after the first match; no database or optimizer is run.
    public sealed class IndexSearchModel
    {
        public IReadOnlyList<IndexStudent> Students { get; }
        public IndexNode Root { get; }

        public IndexSearchModel(IReadOnlyList<IndexStudent> source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var copy = new List<IndexStudent>();
            var sorted = new List<int>();
            var keys = new HashSet<int>();
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i] == null || string.IsNullOrWhiteSpace(source[i].Name))
                    throw new ArgumentException("Each row needs a student and name.", nameof(source));
                if (!keys.Add(source[i].StudentId))
                    throw new ArgumentException("Student_ID is unique in this lesson.", nameof(source));
                copy.Add(source[i]);
                sorted.Add(i);
            }
            Students = copy.AsReadOnly();
            sorted.Sort((a, b) => copy[a].StudentId.CompareTo(copy[b].StudentId));
            Root = Build(sorted, 0, sorted.Count - 1);
        }

        private IndexNode Build(List<int> sorted, int low, int high)
        {
            if (low > high) return null;
            int middle = low + (high - low) / 2;
            int sourceRow = sorted[middle];
            return new IndexNode(Students[sourceRow], sourceRow,
                Build(sorted, low, middle - 1), Build(sorted, middle + 1, high));
        }

        public IndexSearchTrace Search(int target)
        {
            var scan = new List<int>();
            IndexStudent match = null;
            for (int i = 0; i < Students.Count; i++)
            {
                scan.Add(i);
                if (Students[i].StudentId != target) continue;
                match = Students[i];
                break;
            }
            var nodes = new List<IndexNode>();
            var node = Root;
            while (node != null)
            {
                nodes.Add(node);
                int comparison = target.CompareTo(node.Student.StudentId);
                if (comparison == 0) break;
                node = comparison < 0 ? node.Left : node.Right;
            }
            return new IndexSearchTrace(target, scan, nodes, match);
        }
    }
}
