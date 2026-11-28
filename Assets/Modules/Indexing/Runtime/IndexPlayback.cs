using System;

namespace ARSQLExplorer.Indexing
{
    public sealed class IndexPlayback
    {
        public IndexSearchTrace Trace { get; }
        public int ScanShown { get; private set; }
        public int IndexShown { get; private set; }
        public bool RowFetched { get; private set; }
        public bool ScanComplete => ScanShown == Trace.ScanRows.Count;
        public bool IndexComplete => IndexShown == Trace.IndexNodes.Count && (Trace.Match == null || RowFetched);
        public bool Complete => ScanComplete && IndexComplete;

        public IndexPlayback(IndexSearchTrace trace)
        { Trace = trace ?? throw new ArgumentNullException(nameof(trace)); }

        public bool Next()
        {
            if (Complete) return false;
            if (!ScanComplete) ScanShown++;
            // Fetch follows the matching index comparison in a distinct teaching step.
            if (IndexShown < Trace.IndexNodes.Count) IndexShown++;
            else if (Trace.Match != null) RowFetched = true;
            return true;
        }

        public void ShowAll()
        { ScanShown = Trace.ScanRows.Count; IndexShown = Trace.IndexNodes.Count; RowFetched = Trace.Match != null; }

        public void Reset() { ScanShown = IndexShown = 0; RowFetched = false; }
    }
}
