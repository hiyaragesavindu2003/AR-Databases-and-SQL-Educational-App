using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARSQLExplorer.Indexing
{
    public sealed class IndexingController : MonoBehaviour
    {
        [SerializeField] private IndexingLesson lesson;
        [SerializeField] private IndexingVisualization visualization;
        [SerializeField] private TMP_FontAsset font;
        private IndexSearchModel model;
        private IndexPlayback playback;
        private Material textMaterial;
        private TextMeshProUGUI query, counters, explanation, answer;
        private Button next, all;
        private bool initialized;

        private void Start()
        {
            if (initialized) return;
            if (lesson == null || lesson.targets == null || lesson.targets.Length != 3 || visualization == null ||
                font == null || font.material == null || GetComponent<Canvas>() == null || GetComponent<CanvasScaler>() == null)
            {
                Debug.LogError("Indexing requires a lesson with three target IDs, visualization, font and Canvas/Scaler.", this);
                enabled = false;
                return;
            }
            model = new IndexSearchModel(IndexDemoData.Students);
            if (!visualization.Initialize(model)) { enabled = false; return; }
            textMaterial = new Material(font.material);
            textMaterial.SetColor("_FaceColor", Color.white);
            BuildUI();
            initialized = true;
            SelectTarget(lesson.targets[0]);
        }

        public void SelectTarget(int target)
        {
            if (!initialized) return;
            playback = new IndexPlayback(model.Search(target));
            answer.text = "Predict: which method checks fewer keys? Select an answer, then step through.";
            Refresh();
        }

        public void NextStep() { if (initialized) { playback.Next(); Refresh(); } }
        public void ShowAll() { if (initialized) { playback.ShowAll(); Refresh(); } }
        public void ResetSearch()
        {
            if (!initialized) return;
            playback.Reset();
            answer.text = "Predict again, then compare the counters. Reset keeps the selected ID.";
            Refresh();
        }

        private void Refresh()
        {
            var trace = playback.Trace;
            visualization.Show(playback);
            next.interactable = all.interactable = !playback.Complete;
            bool started = playback.ScanShown > 0 || playback.IndexShown > 0;
            bool fetching = playback.RowFetched || (playback.ScanComplete && trace.Match != null);
            string select = "SELECT Student_ID, Name FROM Students";
            string where = "WHERE Student_ID = " + trace.Target + ";";
            query.text = (fetching ? Highlight(select) : select) + "\n" + (fetching ? where : Highlight(where)) + "\n"
                + "-- " + (started ? "Access-path simulation: compare keys, then fetch the indexed row."
                    : "Prepared index: CREATE UNIQUE INDEX idx_student ON Students(Student_ID);");
            counters.text = "Scan: " + playback.ScanShown + " row/key comparisons   |   Index: " + playback.IndexShown
                + " key comparisons + " + (playback.RowFetched ? 1 : 0) + " base-row fetch";
            explanation.text = !started ? "Next Step advances each unfinished method by one operation. The tree stores keys and row pointers; names remain in the base table."
                : "SCAN: " + ScanExplanation() + "\nINDEX: " + IndexExplanation();
            if (playback.Complete) explanation.text += " Both access paths return " + (trace.Match == null ? "zero rows." : "the same student.");
        }

        private string ScanExplanation()
        {
            var trace = playback.Trace;
            if (playback.ScanShown == 0) return "waiting.";
            int index = trace.ScanRows[playback.ScanShown - 1];
            int key = model.Students[index].StudentId;
            if (key == trace.Target) return "row " + (index + 1) + " matches " + key + "; stop because Student_ID is unique.";
            return "row " + (index + 1) + " has " + key + ", not " + trace.Target + (playback.ScanComplete ? "; all rows checked, no match." : "; continue.");
        }

        private string IndexExplanation()
        {
            var trace = playback.Trace;
            if (playback.IndexShown == 0) return "waiting.";
            var node = trace.IndexNodes[playback.IndexShown - 1];
            if (playback.RowFetched) return "follow the matching pointer to base row " + (node.SourceRow + 1) + " to read Name.";
            int key = node.Student.StudentId;
            if (key == trace.Target) return "key " + key + " matches. Next operation: fetch base row " + (node.SourceRow + 1) + ".";
            string direction = trace.Target < key ? "left (smaller)" : "right (larger)";
            return "compare " + trace.Target + " with " + key + "; go " + direction
                + (playback.IndexComplete ? ". No child exists: not found." : ".");
        }

        private void Predict(int choice)
        {
            int comparison = playback.Trace.ScanRows.Count.CompareTo(playback.Trace.IndexNodes.Count);
            int correct = comparison > 0 ? 1 : comparison < 0 ? 0 : 2;
            answer.text = (choice == correct ? "Correct. " : "Try again. ")
                + "Compare key checks only; a matching index also needs one row fetch. Counts are not timings or page I/O.";
        }

        private void BuildUI()
        {
            GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var top = Panel("Lesson and SQL", true, 180);
            Label(top, "Title", 30, 24, -8, 1872, 40).text = lesson.title;
            Label(top, "Objectives", 23, 24, -56, 850, 116).text = lesson.objectives;
            query = Label(top, "SQL", 24, 900, -56, 990, 116);
            var bottom = Panel("Playback and comparison", false, 235);
            counters = Label(bottom, "Operation counts", 27, 24, -4, 1872, 34);
            explanation = Label(bottom, "Explanation", 23, 24, -42, 1872, 66);
            for (int i = 0; i < 3; i++)
            {
                int target = lesson.targets[i];
                MakeButton(bottom, "Find " + target, 24 + i * 180, -116, 164, () => SelectTarget(target));
            }
            next = MakeButton(bottom, "Next Step", 584, -116, 204, NextStep);
            all = MakeButton(bottom, "Show All", 804, -116, 204, ShowAll);
            MakeButton(bottom, "Reset", 1024, -116, 160, ResetSearch);
            MakeButton(bottom, "Scan fewer", 1204, -116, 204, () => Predict(0));
            MakeButton(bottom, "Index fewer", 1424, -116, 204, () => Predict(1));
            MakeButton(bottom, "Same checks", 1648, -116, 248, () => Predict(2));
            answer = Label(bottom, "Prediction feedback", 22, 24, -174, 1872, 26);
            Label(bottom, "Model limitations", 20, 24, -204, 1872, 28).text = lesson.caveat;
        }

        private RectTransform Panel(string title, bool top, float height)
        {
            var go = new GameObject(title, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, top ? 1 : 0);
            rect.anchorMax = new Vector2(1, top ? 1 : 0);
            rect.pivot = new Vector2(0.5f, top ? 1 : 0);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0, height);
            go.GetComponent<Image>().color = new Color(0.025f, 0.045f, 0.075f, 0.98f);
            return rect;
        }

        private TextMeshProUGUI Label(Transform parent, string title, float size, float x, float y, float w, float h)
        {
            var label = new GameObject(title, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(parent, false);
            Place(label.rectTransform, x, y, w, h);
            label.font = font;
            label.fontSharedMaterial = textMaterial;
            label.fontSize = size;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        private Button MakeButton(Transform parent, string title, float x, float y, float width, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), x, y, width, 48);
            go.GetComponent<Image>().color = new Color(0.12f, 0.3f, 0.45f);
            var button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.onClick.AddListener(action);
            var label = Label(go.transform, "Label", 23, 4, -2, width - 8, 44);
            label.text = title;
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static string Highlight(string text) => "<color=#FFE09A><b>" + text + "</b></color>";

        private void OnDestroy() { if (textMaterial != null) Destroy(textMaterial); }
    }
}
