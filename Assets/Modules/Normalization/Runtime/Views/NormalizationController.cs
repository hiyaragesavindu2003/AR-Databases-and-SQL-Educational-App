using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARSQLExplorer.Normalization
{
    public sealed class NormalizationController : MonoBehaviour
    {
        [SerializeField] private NormalizationLesson lesson;
        [SerializeField] private Transform contentRoot;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Material cellMaterial;
        private Material textMaterial;
        private NormalizationResult normalized;
        private TextMeshProUGUI heading, sql, explanation, question, feedback;
        private Button next, final;
        private int step;
        private bool initialized;
        private readonly Color amber = new Color(1f, 0.7f, 0.25f);

        private void Start()
        {
            if (initialized) return;
            if (lesson == null || lesson.steps == null || lesson.steps.Length == 0 || contentRoot == null ||
                font == null || font.material == null || cellMaterial == null || cellMaterial.shader == null ||
                !cellMaterial.shader.isSupported || GetComponent<Canvas>() == null || GetComponent<CanvasScaler>() == null)
            {
                Debug.LogError("Normalization requires a lesson, content root, supported material, font and Canvas/Scaler.", this);
                enabled = false;
                return;
            }
            normalized = NormalizationCalculator.Decompose(NormalizationDemoData.Enrollments);
            // The project font has a dark face tint. A private copy preserves white headings without editing it.
            textMaterial = new Material(font.material);
            textMaterial.SetColor("_FaceColor", Color.white);
            BuildUI();
            initialized = true;
            ShowStep(0);
        }

        public void NextStep() { if (initialized) ShowStep(Mathf.Min(step + 1, lesson.steps.Length - 1)); }
        public void ShowFinal() { if (initialized) ShowStep(lesson.steps.Length - 1); }
        public void ResetLesson() { if (initialized) ShowStep(0); }

        private void ShowStep(int index)
        {
            step = index;
            var current = lesson.steps[step];
            foreach (Transform child in contentRoot)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            heading.text = lesson.lessonTitle + "  |  " + (step + 1) + "/" + lesson.steps.Length + "  " + current.title;
            explanation.text = current.explanation;
            var lines = current.sql.Split('\n');
            var code = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) code.Append('\n');
                if (i == current.highlightedLine) code.Append("<color=#FFE09A><b>");
                code.Append(lines[i]);
                if (i == current.highlightedLine) code.Append("</b></color>");
            }
            sql.text = code.ToString();
            bool partial = current.stage <= NormalizationStage.PartialDependency;
            question.text = partial ? "Quick check: which dependency repeats Amal's name?"
                : "Quick check: which dependency requires the Instructors table for 3NF?";
            feedback.text = "Choose a dependency below. Gold: key column; amber: examine these rows.";
            next.interactable = final.interactable = step < lesson.steps.Length - 1;

            if (current.stage <= NormalizationStage.PartialDependency) BuildFirst(current.stage);
            else BuildDecomposed(current.stage);
        }

        private void BuildFirst(NormalizationStage stage)
        {
            var data = new List<string[]>();
            foreach (var r in NormalizationDemoData.Enrollments)
                data.Add(new[] { Number(r.StudentId), r.StudentName, r.CourseId, r.CourseTitle,
                    r.InstructorId, r.InstructorName, Number(r.Score) });
            var table = Table("ENROLMENTS - 1NF (composite PK: Student_ID + Course_ID)", -8.4f, 2.5f,
                new[] { "Student_ID\n[PK part]", "Name", "Course_ID\n[PK part]", "Title", "Instructor_ID", "Instructor", "Score" },
                new[] { 2.2f, 2f, 2.2f, 3f, 2.6f, 3f, 1.8f }, data);
            if (stage == NormalizationStage.PartialDependency)
            {
                table.HighlightRow(0, amber);
                table.HighlightRow(1, amber);
            }
        }

        private void BuildDecomposed(NormalizationStage stage)
        {
            bool third = stage == NormalizationStage.ThirdNormalForm;
            var students = new List<string[]>();
            foreach (var r in normalized.Students) students.Add(new[] { Number(r.Id), r.Name });
            Table("STUDENTS", -9, 2.7f, new[] { "Student_ID\n[PK]", "Name" }, new[] { 2.2f, 2f }, students);
            var courses = new List<string[]>();
            foreach (var r in normalized.Courses)
            {
                string instructorName = null;
                foreach (var i in normalized.Instructors) if (i.Id == r.InstructorId) instructorName = i.Name;
                courses.Add(third ? new[] { r.Id, r.Title, r.InstructorId }
                    : new[] { r.Id, r.Title, r.InstructorId, instructorName });
            }
            var courseTable = Table(third ? "COURSES - 3NF" : "COURSES - 2NF", -3.5f, 2.7f,
                third ? new[] { "Course_ID\n[PK]", "Title", "Instructor_ID\n[FK]" }
                    : new[] { "Course_ID\n[PK]", "Title", "Instructor_ID", "Instructor" },
                third ? new[] { 2.2f, 3f, 2.6f } : new[] { 2.2f, 3f, 2.6f, 3f }, courses);
            if (stage == NormalizationStage.TransitiveDependency)
            {
                courseTable.HighlightRow(0, amber);
                courseTable.HighlightRow(1, amber);
            }
            var enrollments = new List<string[]>();
            foreach (var r in normalized.Enrollments)
                enrollments.Add(new[] { Number(r.StudentId), r.CourseId, Number(r.Score) });
            Table("ENROLMENTS (composite PK)", third ? -9 : -3.2f, -1.15f,
                new[] { "Student_ID\n[PK, FK]", "Course_ID\n[PK, FK]", "Score" }, new[] { 2.3f, 2.3f, 1.8f }, enrollments);
            if (!third) return;
            var instructors = new List<string[]>();
            foreach (var r in normalized.Instructors) instructors.Add(new[] { r.Id, r.Name });
            Table("INSTRUCTORS", 1, -1.15f, new[] { "Instructor_ID\n[PK]", "Instructor" }, new[] { 2.6f, 3f }, instructors);
        }

        private NormalizationTableView Table(string title, float x, float y, string[] headers,
            float[] widths, List<string[]> values)
        {
            var table = new GameObject(title).AddComponent<NormalizationTableView>();
            table.transform.SetParent(contentRoot, false);
            table.transform.localPosition = new Vector3(x, y, 0);
            table.Build(title, headers, widths, values, cellMaterial, font, textMaterial);
            return table;
        }

        private void Answer(bool partial)
        {
            bool expectsPartial = lesson.steps[step].stage <= NormalizationStage.PartialDependency;
            feedback.text = partial == expectsPartial
                ? "Correct. " + (partial ? "Name depends on only Student_ID, part of the composite key."
                    : "Instructor_ID determines Instructor; Courses should reference Instructors by ID.")
                : "Try again. " + (expectsPartial ? "Focus on the two enrolments belonging to Student 101."
                    : "Focus on Instructor I1 appearing in both C10 and C20.");
        }

        private void BuildUI()
        {
            GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var top = Panel("Lesson and SQL", new Vector2(0.5f, 1), 180);
            heading = Label(top, "Heading", 28, 24, -8, 1872, 40);
            Label(top, "Objectives", 22, 24, -50, 850, 120).text = lesson.objectives;
            sql = Label(top, "Highlighted SQL", 24, 900, -50, 990, 124);
            var bottom = Panel("Explanation and controls", new Vector2(0.5f, 0), 220);
            explanation = Label(bottom, "Explanation", 25, 24, -6, 1872, 76);
            next = MakeButton(bottom, "Next Step", 24, -90, 230, () => NextStep());
            final = MakeButton(bottom, "Show 3NF", 274, -90, 230, () => ShowFinal());
            MakeButton(bottom, "Reset", 524, -90, 230, () => ResetLesson());
            question = Label(bottom, "Question", 23, 790, -82, 1100, 34);
            MakeButton(bottom, "Student_ID -> Name (partial)", 790, -120, 530, () => Answer(true));
            MakeButton(bottom, "Instructor_ID -> Instructor (transitive)", 1340, -120, 556, () => Answer(false));
            feedback = Label(bottom, "Feedback", 23, 24, -180, 1872, 36);
        }

        private RectTransform Panel(string title, Vector2 anchor, float height)
        {
            var go = new GameObject(title, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, anchor.y);
            rect.anchorMax = new Vector2(1, anchor.y);
            rect.pivot = new Vector2(0.5f, anchor.y);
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
            Place(go.GetComponent<RectTransform>(), x, y, width, 52);
            go.GetComponent<Image>().color = new Color(0.12f, 0.3f, 0.45f);
            var button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.onClick.AddListener(action);
            var label = Label(go.transform, "Label", 23, 6, -4, width - 12, 44);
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

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
        private void OnDestroy() { if (textMaterial != null) Destroy(textMaterial); }
    }
}
