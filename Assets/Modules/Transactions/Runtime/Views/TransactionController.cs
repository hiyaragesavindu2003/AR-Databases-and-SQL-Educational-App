using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARSQLExplorer.Transactions
{
    public sealed class TransactionController : MonoBehaviour
    {
        [SerializeField] private TransactionLesson lesson;
        [SerializeField] private TransactionVisualization visualization;
        [SerializeField] private TMP_FontAsset font;
        private TransferPlayback playback;
        private Material textMaterial;
        private TextMeshProUGUI state, sql, explanation, feedback;
        private Button next, all, rollback;
        private bool initialized;

        private void Start()
        {
            if (initialized) return;
            if (lesson == null || visualization == null || font == null || font.material == null ||
                lesson.initialSource < 0 || lesson.initialDestination < 0 || lesson.amount <= 0 || lesson.amount > lesson.initialSource ||
                GetComponent<Canvas>() == null || GetComponent<CanvasScaler>() == null)
            {
                Debug.LogError("Transaction lesson needs valid balances/amount, visualization, font and Canvas/Scaler.", this);
                enabled = false;
                return;
            }
            if (!visualization.Initialize()) { enabled = false; return; }
            textMaterial = new Material(font.material);
            textMaterial.SetColor("_FaceColor", Color.white);
            BuildUI();
            initialized = true;
            SelectScenario(TransferScenario.Commit);
        }

        public void SelectScenario(TransferScenario scenario)
        {
            if (!initialized) return;
            playback = new TransferPlayback(new TransferTransaction(lesson.initialSource, lesson.initialDestination, lesson.amount), scenario);
            feedback.text = "Predict the final committed balances, then step through. Changing scenario reloads the sample data.";
            Refresh();
        }

        public void NextStep() { if (initialized) { playback.Next(); Refresh(); } }
        public void ShowAll() { if (initialized) { playback.ShowAll(); Refresh(); } }
        public void Rollback()
        {
            if (!initialized || !playback.Transaction.CanRollback) return;
            playback.Transaction.Rollback();
            feedback.text = "Manual ROLLBACK cancelled the pending changes. It cannot undo an already completed COMMIT.";
            Refresh();
        }
        public void RestartDemo()
        {
            if (!initialized) return;
            playback.RestartDemo();
            feedback.text = "Restart reloads the fixture. This is a demo control, not a SQL command that undoes COMMIT.";
            Refresh();
        }

        private void Refresh()
        {
            var t = playback.Transaction;
            visualization.Show(t);
            next.interactable = all.interactable = !playback.Complete;
            rollback.interactable = t.CanRollback;
            state.text = lesson.objectives + "\nState: " + t.State + " | Transfer: " + Money(t.Amount) + "\n" + lesson.caveat;
            string amount = Money(t.Amount);
            bool failure = playback.Scenario == TransferScenario.FailureAfterDebit;
            string[] lines = {
                "BEGIN TRANSACTION;",
                "UPDATE Accounts SET Balance = Balance - " + amount,
                "WHERE Account_ID = 1;",
                failure ? "-- Simulated failure: credit is not executed." : "UPDATE Accounts SET Balance = Balance + " + amount,
                failure ? "-- ROLLBACK cancels the pending debit." : "WHERE Account_ID = 2;",
                t.State == TransferState.RolledBack || failure ? "ROLLBACK;" : "COMMIT;"
            };
            int active = t.State == TransferState.Active ? 0 : t.State == TransferState.Debited ? 1
                : t.State == TransferState.Credited ? 3 : playback.Complete ? 5 : -1;
            var code = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) code.Append('\n');
                bool highlighted = i == active || ((active == 1 || active == 3) && i == active + 1);
                if (highlighted) code.Append("<color=#FFE09A><b>");
                code.Append(lines[i]);
                if (highlighted) code.Append("</b></color>");
            }
            sql.text = code.ToString();
            switch (t.State)
            {
                case TransferState.Ready: explanation.text = "Choose a scenario. BEGIN starts the working view; updates remain pending until COMMIT. The displayed SQL is illustrative and is not executed by a database."; break;
                case TransferState.Active: explanation.text = "BEGIN opened a transaction. Both working balances equal the committed values. ROLLBACK is available while this transaction remains active."; break;
                case TransferState.Debited: explanation.text = "The debit changed only Account 1 in the working view. Committed balances are unchanged. This partial transfer cannot COMMIT; next " + (failure ? "a simulated failure triggers ROLLBACK." : "credit Account 2, or choose ROLLBACK."); break;
                case TransferState.Credited: explanation.text = "Both pending updates are complete and their total is preserved. Next Step commits both together; ROLLBACK can still cancel both before COMMIT."; break;
                case TransferState.Committed: explanation.text = "COMMIT published both changes together: " + Money(t.CommittedSource) + " / " + Money(t.CommittedDestination) + ". ROLLBACK is now disabled. This in-memory model does not demonstrate real disk durability or crash recovery."; break;
                case TransferState.RolledBack: explanation.text = "ROLLBACK discarded pending changes and restored " + Money(t.CommittedSource) + " / " + Money(t.CommittedDestination) + ". The committed state never contained a partial transfer. The journal is a teaching trace, not a real write-ahead log."; break;
            }
        }

        private void Predict(bool original)
        {
            bool restored = playback.Scenario == TransferScenario.FailureAfterDebit || playback.Transaction.State == TransferState.RolledBack;
            feedback.text = original == restored ? "Correct. COMMIT keeps both updates; ROLLBACK leaves the original committed balances."
                : "Try again. Check whether the selected scenario ends in COMMIT or ROLLBACK.";
        }

        private void BuildUI()
        {
            GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var top = Panel("Lesson and SQL", true, 232);
            Label(top, "Title", 30, 24, -8, 1872, 40).text = lesson.title;
            state = Label(top, "Objectives and state", 23, 24, -54, 800, 172);
            sql = Label(top, "Highlighted SQL", 22, 860, -48, 1036, 178);
            var bottom = Panel("Playback and prediction", false, 235);
            explanation = Label(bottom, "Explanation", 23, 24, -4, 1872, 72);
            MakeButton(bottom, "Successful transfer", 24, -84, 280, () => SelectScenario(TransferScenario.Commit));
            MakeButton(bottom, "Failure after debit", 324, -84, 320, () => SelectScenario(TransferScenario.FailureAfterDebit));
            next = MakeButton(bottom, "Next Step", 664, -84, 200, NextStep);
            all = MakeButton(bottom, "Show All", 884, -84, 200, ShowAll);
            MakeButton(bottom, "Restart demo", 1104, -84, 240, RestartDemo);
            rollback = MakeButton(bottom, "ROLLBACK", 1364, -84, 260, Rollback);
            Label(bottom, "Prediction question", 23, 24, -148, 850, 38).text = "Predict the final committed pair (Account 1 / 2):";
            MakeButton(bottom, Pair(lesson.initialSource, lesson.initialDestination), 900, -144, 476, () => Predict(true));
            MakeButton(bottom, Pair((decimal)lesson.initialSource - lesson.amount, (decimal)lesson.initialDestination + lesson.amount), 1396, -144, 500, () => Predict(false));
            feedback = Label(bottom, "Feedback", 22, 24, -202, 1872, 30);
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

        private static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
        private static string Pair(decimal source, decimal destination) => Money(source) + " / " + Money(destination);
        private void OnDestroy() { if (textMaterial != null) Destroy(textMaterial); }
    }
}
