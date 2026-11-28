using System.Collections.Generic;
using System.Globalization;
using ARSQLExplorer.SQLJoin;
using TMPro;
using UnityEngine;

namespace ARSQLExplorer.Transactions
{
    public sealed class TransactionVisualization : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Material cellMaterial;
        private Material textMaterial;
        private bool initialized;
        private static readonly Color Blue = new Color(0.3f, 0.6f, 1);
        private static readonly Color Green = new Color(0.3f, 0.85f, 0.4f);
        private static readonly Color Amber = new Color(1, 0.7f, 0.25f);

        public bool Initialize()
        {
            if (initialized) return true;
            if (font == null || font.material == null || cellMaterial == null ||
                cellMaterial.shader == null || !cellMaterial.shader.isSupported)
            {
                Debug.LogError("Transaction visualization requires an explicit font and supported material.", this);
                return false;
            }
            textMaterial = new Material(font.material);
            textMaterial.SetColor("_FaceColor", Color.white);
            initialized = true;
            return true;
        }

        public void Show(TransferTransaction transaction)
        {
            if (!Initialize()) return;
            // Rebuild on an explicit step only. Disable old objects immediately to avoid visible duplicates.
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            string[] headers = { "Account_ID\n[PK]", "Owner", "Balance" };
            float[] widths = { 2.4f, 2.2f, 3f };
            var committed = Table("COMMITTED ACCOUNTS", -10.2f, 2.5f, headers, widths,
                Accounts(transaction.CommittedSource, transaction.CommittedDestination));
            var pending = Table("TRANSACTION WORKING VIEW", 1, 2.5f, headers, widths,
                Accounts(transaction.WorkingSource, transaction.WorkingDestination));
            Label("Committed total: " + Money(transaction.CommittedSource + transaction.CommittedDestination),
                committed, new Vector3(3.8f, -2f, -0.1f), 7.6f, 0.65f, 3);
            Label(transaction.CanRollback ? "Pending changes - not yet committed" : "No active transaction",
                pending, new Vector3(3.8f, -2f, -0.1f), 7.6f, 0.65f, 3);
            var records = new List<string[]>();
            foreach (var entry in transaction.Journal)
                records.Add(new[] { entry.Operation, Money(entry.SourceBalance), Money(entry.DestinationBalance) });
            var log = Table("TEACHING JOURNAL (not a durable log)", -4.7f, -1,
                new[] { "Operation", "Account 1", "Account 2" }, new[] { 3.6f, 2.9f, 2.9f }, records, -1);
            for (int i = 0; i < 2; i++)
            {
                if (transaction.State == TransferState.Committed) Row(committed, i).Highlight(Green);
                if (transaction.CanRollback) Row(pending, i).Highlight(Blue);
                if (transaction.State == TransferState.RolledBack) Row(pending, i).Highlight(Amber);
            }
            if (transaction.State == TransferState.Debited) Row(pending, 0).Highlight(Amber);
            if (records.Count > 0) Row(log, records.Count - 1).Highlight(
                transaction.State == TransferState.Committed ? Green : transaction.State == TransferState.RolledBack ? Amber : Blue);
        }

        private Transform Table(string title, float x, float y, string[] headers, float[] widths,
            List<string[]> values, int primaryKey = 0)
        {
            var root = new GameObject(title).transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(x, y, 0);
            float width = 0;
            foreach (float w in widths) width += w;
            Label(title, root, new Vector3(width / 2, 0.75f, -0.1f), width, 0.6f, 3.2f);
            AddRow(root, headers, widths, 0, true, primaryKey);
            for (int i = 0; i < values.Count; i++) AddRow(root, values[i], widths, i + 1, false, primaryKey);
            return root;
        }

        private void AddRow(Transform parent, string[] values, float[] widths, int index, bool header, int key)
        {
            var row = new GameObject(header ? "Header" : "Row_" + index).AddComponent<JoinRowView>();
            row.transform.SetParent(parent, false);
            row.transform.localPosition = new Vector3(0, -index * 0.65f, 0);
            row.Build(values, widths, key, header, cellMaterial, font, textMaterial: textMaterial);
        }

        private static JoinRowView Row(Transform table, int index) => table.Find("Row_" + (index + 1)).GetComponent<JoinRowView>();

        private void Label(string text, Transform parent, Vector3 position, float width, float height, float size)
        {
            var label = new GameObject("Label", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            label.font = font;
            label.fontSharedMaterial = textMaterial;
            label.text = text;
            label.fontSize = size;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(width, height);
        }

        private static List<string[]> Accounts(decimal source, decimal destination) => new List<string[]> {
            new[] { "1", "Amal", Money(source) }, new[] { "2", "Nimal", Money(destination) } };

        private static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
        private void OnDestroy() { if (textMaterial != null) Destroy(textMaterial); }
    }
}
